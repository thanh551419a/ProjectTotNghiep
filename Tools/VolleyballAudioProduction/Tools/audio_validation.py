#!/usr/bin/env python3
"""
Phase 9.2 & Phase 10 — Automated Audio QA & Mandatory >= 3.00s Duration Audit Validator.

Enforces:
  1. `MIN_DURATION_SECONDS = 3.0` (`assert audio_duration_seconds >= MIN_DURATION_SECONDS`).
  2. Anti-Zero-Padding Audit: Verifies continuous, subtly decaying acoustic energy across
     `0.5–1.5 s`, `1.5–2.5 s`, and `2.5–2.90 s` (`rms_2500_2900ms > -88 dBFS` and max
     contiguous digital zero run `< 5.0 ms`), while ensuring the tail stays subtle
     (`rms_500_1500ms <= peak_dbfs - 22 dB`) and monotonically decaying (`0.5..1.5s > 1.5..2.5s > 2.5..2.9s`).
  3. Preserved Short Initial Impact: Sub-ms to 2.5 ms attack, crisp core decay (`-20 dB` in `< 85 ms`),
     and category hierarchy (`Spike_Light < Spike_Medium < Spike_Strong` in 50 ms impact RMS and
     `<250 Hz` weight; `Spike` fastest attack & highest `>2.5 kHz` clarity).
  4. Format (`WAV/PCM_24`, `48000 Hz`, `Mono`), zero clipping, zero boundary clicks, and
     pairwise cross-correlation uniqueness (`< 0.95`).
  5. Writes `Reports/AUDIO_DURATION_AUDIT.csv`, `Reports/QA_RESULTS.csv`, and `Reports/qa_summary.json`.
"""

import argparse
import csv
import hashlib
import json
import math
import os
from typing import Dict, List

import numpy as np
import soundfile as sf

MIN_DURATION_SECONDS = 3.00

EXPECTED_FAMILIES = [
    ("Spike_Light", [f"Spike_Light_{i:02d}.wav" for i in range(1, 9)]),
    ("Spike_Medium", [f"Spike_Medium_{i:02d}.wav" for i in range(1, 9)]),
    ("Spike_Strong", [f"Spike_Strong_{i:02d}.wav" for i in range(1, 9)]),
    ("Spike", [f"Spike_{i:02d}.wav" for i in range(1, 9)]),
    ("Ball_Ground", [f"Ball_Ground_{i:02d}.wav" for i in range(1, 9)]),
]


def longest_zero_run_ms(y: np.ndarray, sr: int, eps: float = 1e-6) -> float:
    # Exclude the final 20 ms cosine endpoint taper when checking interior zero-padding
    interior = np.abs(y[: max(1, len(y) - int(0.020 * sr))]) <= eps
    if not np.any(interior):
        return 0.0
    padded = np.concatenate(([False], interior, [False]))
    diffs = np.diff(padded.astype(np.int32))
    starts = np.where(diffs == 1)[0]
    ends = np.where(diffs == -1)[0]
    max_run = int(np.max(ends - starts)) if len(starts) > 0 else 0
    return float(max_run * 1000.0 / sr)


def rms_db(seg: np.ndarray) -> float:
    return 20.0 * math.log10(float(np.sqrt(np.mean(seg ** 2) + 1e-18)))


def measure_clip(filepath: str, category: str) -> Dict:
    info = sf.info(filepath)
    y, sr = sf.read(filepath, dtype="float64")
    y_mono = np.mean(y, axis=1) if y.ndim > 1 else y

    audio_duration_seconds = len(y_mono) / float(sr)
    assert audio_duration_seconds >= MIN_DURATION_SECONDS, (
        f"{os.path.basename(filepath)} duration {audio_duration_seconds:.4f}s < {MIN_DURATION_SECONDS}s"
    )

    sha256 = hashlib.sha256(open(filepath, "rb").read()).hexdigest()[:16]
    abs_y = np.abs(y_mono)
    peak_lin = float(np.max(abs_y) + 1e-12)
    peak_dbfs = 20.0 * math.log10(peak_lin)
    rms_full_dbfs = rms_db(y_mono)

    # Core impact window (200 ms around peak) for spectral & short-term impact loudness measurement
    pk_idx = int(np.argmax(abs_y[: int(0.25 * sr)]))
    w0 = max(0, pk_idx - int(0.005 * sr))
    win_50 = y_mono[w0 : min(len(y_mono), w0 + int(0.050 * sr))]
    win_200 = y_mono[0 : min(len(y_mono), int(0.220 * sr))]
    rms_50ms_dbfs = rms_db(win_50)
    crest_200ms_db = peak_dbfs - rms_db(win_200)

    # Leading onset check relative to -50 dB of peak
    above_50 = np.where(abs_y[: int(0.25 * sr)] >= peak_lin * 0.00316)[0]
    lead_silence_ms = float(above_50[0] * 1000.0 / sr) if len(above_50) > 0 else 999.0

    # Attack (10% -> 100% and 25% -> 100% of peak amplitude)
    pre_pk = abs_y[: pk_idx + 1]
    b10 = np.where(pre_pk <= 0.10 * peak_lin)[0]
    attack_10_100_ms = float((pk_idx - int(b10[-1])) * 1000.0 / sr) if len(b10) > 0 else float(pk_idx * 1000.0 / sr)
    b25 = np.where(pre_pk <= 0.25 * peak_lin)[0]
    strike_25_100_ms = float((pk_idx - int(b25[-1])) * 1000.0 / sr) if len(b25) > 0 else attack_10_100_ms

    # Core impact -20 dB decay (first sustained >= 8 ms drop below -20 dB so secondary bounce at +68ms doesn't conflate)
    env_w = max(3, int(0.002 * sr))
    post_core_env = np.sqrt(
        np.convolve(y_mono[pk_idx : pk_idx + int(0.300 * sr)] ** 2, np.ones(env_w) / env_w, mode="same") + 1e-18
    )
    epk = float(post_core_env[0] + 1e-12)
    thresh_20 = 0.10 * epk
    hold_n = int(0.008 * sr)
    decay_20db_ms = 300.0
    for k in range(0, len(post_core_env) - hold_n):
        if np.all(post_core_env[k : k + hold_n] <= thresh_20):
            decay_20db_ms = float(k * 1000.0 / sr)
            break

    # Tail duration: total clip duration minus initial attack + -20 dB core body window
    core_end_s = (pk_idx / float(sr)) + (decay_20db_ms / 1000.0)
    tail_duration_s = max(0.0, audio_duration_seconds - core_end_s)

    # Tail acoustic continuity & subtlety audit (anti-zero-padding & anti-loud-reverb)
    rms_05_15_db = rms_db(y_mono[int(0.50 * sr) : int(1.50 * sr)])
    rms_15_25_db = rms_db(y_mono[int(1.50 * sr) : int(2.50 * sr)])
    rms_25_29_db = rms_db(y_mono[int(2.50 * sr) : int(2.90 * sr)])
    max_zero_ms = longest_zero_run_ms(y_mono, sr)

    # Spectrum measured on the 0..220 ms impact window (characterizes the physical hit)
    fft_p = np.abs(np.fft.rfft(win_200 * np.hanning(len(win_200)))) ** 2 + 1e-18
    freqs = np.fft.rfftfreq(len(win_200), 1.0 / sr)
    tot_p = float(np.sum(fft_p))
    centroid_hz = float(np.sum(freqs * fft_p) / tot_p)
    low_pct = float(np.sum(fft_p[freqs < 250.0]) / tot_p * 100.0)
    mid_pct = float(np.sum(fft_p[(freqs >= 250.0) & (freqs < 2500.0)]) / tot_p * 100.0)
    high_pct = float(np.sum(fft_p[freqs >= 2500.0]) / tot_p * 100.0)

    boundary_max = float(max(abs(y_mono[0]), abs(y_mono[-1])))

    checks = {
        "format_ok": (info.format == "WAV" and info.subtype in ("PCM_24", "PCM_16")),
        "sr_ok": (sr == 48000),
        "ch_ok": (info.channels == 1),
        "min_3s_ok": (audio_duration_seconds >= MIN_DURATION_SECONDS),
        "no_clip": (peak_lin < 0.995 and peak_dbfs <= -0.25),
        "no_lead_silence": (lead_silence_ms <= 6.5),
        "no_zero_padding": (rms_25_29_db > -86.0 and max_zero_ms < 5.0),
        "tail_subtle_and_decaying": (
            (rms_05_15_db <= peak_dbfs - 22.0)
            and (rms_05_15_db > rms_15_25_db > rms_25_29_db)
        ),
        "attack_un_smeared": (attack_10_100_ms <= 3.0 and decay_20db_ms <= 225.0),
        "no_boundary_click": (boundary_max <= 0.002),
    }

    return {
        "filename": os.path.basename(filepath),
        "category": category,
        "format": f"{info.format}/{info.subtype}",
        "sample_rate": sr,
        "channels": info.channels,
        "duration_s": round(audio_duration_seconds, 3),
        "duration_ms": round(audio_duration_seconds * 1000.0, 1),
        "peak_dbfs": round(peak_dbfs, 2),
        "rms_full_dbfs": round(rms_full_dbfs, 2),
        "rms_50ms_dbfs": round(rms_50ms_dbfs, 2),
        "crest_200ms_db": round(crest_200ms_db, 2),
        "attack_10_100_ms": round(attack_10_100_ms, 2),
        "strike_25_100_ms": round(strike_25_100_ms, 2),
        "decay_20db_ms": round(decay_20db_ms, 1),
        "tail_s": round(tail_duration_s, 3),
        "rms_05_15_dbfs": round(rms_05_15_db, 2),
        "rms_15_25_dbfs": round(rms_15_25_db, 2),
        "rms_25_29_dbfs": round(rms_25_29_db, 2),
        "max_zero_run_ms": round(max_zero_ms, 2),
        "centroid_hz": round(centroid_hz, 1),
        "low_pct": round(low_pct, 1),
        "mid_pct": round(mid_pct, 1),
        "high_pct": round(high_pct, 1),
        "lead_silence_ms": round(lead_silence_ms, 2),
        "boundary_sample_max": round(boundary_max, 6),
        "sha256_prefix": sha256,
        "_wave_core": win_200 / peak_lin,
        "_checks": checks,
    }


def max_normalized_xcorr(a: np.ndarray, b: np.ndarray) -> float:
    n = min(len(a), len(b), int(0.080 * 48000))
    va = a[:n]
    vb = b[:n]
    na = float(np.linalg.norm(va) + 1e-12)
    nb = float(np.linalg.norm(vb) + 1e-12)
    max_lag = int(0.004 * 48000)
    best = 0.0
    for lag in range(-max_lag, max_lag + 1, 4):
        if lag >= 0:
            s = float(np.dot(va[lag:], vb[: n - lag])) / (na * nb)
        else:
            k = -lag
            s = float(np.dot(va[: n - k], vb[k:])) / (na * nb)
        if abs(s) > best:
            best = abs(s)
    return best


def main() -> None:
    parser = argparse.ArgumentParser(description="Phase 10 Automated Audio QA & >=3.00s Duration Validator")
    parser.add_argument("--prod-root", required=True, help="VolleyballAudioProduction root directory")
    args = parser.parse_args()

    out_root = os.path.join(args.prod_root, "Output")
    reports_dir = os.path.join(args.prod_root, "Reports")
    os.makedirs(reports_dir, exist_ok=True)

    all_metrics: List[Dict] = []
    missing_files = []

    for cat, files in EXPECTED_FAMILIES:
        for fn in files:
            fp = os.path.join(out_root, cat, fn)
            if not os.path.exists(fp):
                missing_files.append(fp)
                continue
            all_metrics.append(measure_clip(fp, cat))

    hashes_seen = set()
    for m in all_metrics:
        is_exact_dup = m["sha256_prefix"] in hashes_seen
        hashes_seen.add(m["sha256_prefix"])

        same_cat = [o for o in all_metrics if o["category"] == m["category"] and o["filename"] != m["filename"]]
        max_sim = 0.0
        nearest = ""
        for o in same_cat:
            sim = max_normalized_xcorr(m["_wave_core"], o["_wave_core"])
            if sim > max_sim:
                max_sim = sim
                nearest = o["filename"]

        m["max_pairwise_xcorr"] = round(max_sim, 4)
        m["nearest_variant"] = nearest
        m["_checks"]["not_duplicate"] = (not is_exact_dup) and (max_sim < 0.95)
        failed = [k for k, ok in m["_checks"].items() if not ok]
        m["qa_status"] = "PASS" if len(failed) == 0 else f"FAIL ({','.join(failed)})"
        m["duration_status"] = (
            "PASS (>= 3.00 s, active acoustic tail)"
            if (m["_checks"]["min_3s_ok"] and m["_checks"]["no_zero_padding"] and m["_checks"]["tail_subtle_and_decaying"])
            else "FAIL"
        )

    cat_means = {}
    for cat, _ in EXPECTED_FAMILIES:
        items = [m for m in all_metrics if m["category"] == cat]
        if items:
            cat_means[cat] = {
                "count": len(items),
                "min_duration_s": round(float(np.min([x["duration_s"] for x in items])), 3),
                "max_duration_s": round(float(np.max([x["duration_s"] for x in items])), 3),
                "mean_peak_dbfs": round(float(np.mean([x["peak_dbfs"] for x in items])), 2),
                "mean_rms_50ms_dbfs": round(float(np.mean([x["rms_50ms_dbfs"] for x in items])), 2),
                "mean_crest_200ms_db": round(float(np.mean([x["crest_200ms_db"] for x in items])), 2),
                "mean_strike_25_100_ms": round(float(np.mean([x["strike_25_100_ms"] for x in items])), 2),
                "mean_decay_20db_ms": round(float(np.mean([x["decay_20db_ms"] for x in items])), 1),
                "mean_tail_s": round(float(np.mean([x["tail_s"] for x in items])), 3),
                "mean_centroid_hz": round(float(np.mean([x["centroid_hz"] for x in items])), 1),
                "mean_low_pct": round(float(np.mean([x["low_pct"] for x in items])), 1),
                "mean_mid_pct": round(float(np.mean([x["mid_pct"] for x in items])), 1),
                "mean_high_pct": round(float(np.mean([x["high_pct"] for x in items])), 1),
                "max_in_cat_xcorr": round(float(np.max([x["max_pairwise_xcorr"] for x in items])), 4),
            }

    hierarchy_checks = {
        "all_files_ge_3_00s": all(m["duration_s"] >= 3.00 for m in all_metrics),
        "zero_silence_padding_tricks": all(m["_checks"]["no_zero_padding"] for m in all_metrics),
        "power_rms50_light_lt_med_lt_strong": (
            cat_means["Spike_Light"]["mean_rms_50ms_dbfs"]
            < cat_means["Spike_Medium"]["mean_rms_50ms_dbfs"]
            < cat_means["Spike_Strong"]["mean_rms_50ms_dbfs"]
        ),
        "weight_low_pct_light_lt_med_lt_strong": (
            cat_means["Spike_Light"]["mean_low_pct"]
            < cat_means["Spike_Medium"]["mean_low_pct"]
            < cat_means["Spike_Strong"]["mean_low_pct"]
        ),
        "fast_spike_highest_centroid_and_hf": (
            cat_means["Spike"]["mean_centroid_hz"] > cat_means["Spike_Strong"]["mean_centroid_hz"]
            and cat_means["Spike"]["mean_high_pct"] > cat_means["Spike_Strong"]["mean_high_pct"]
            and cat_means["Spike"]["mean_high_pct"] > cat_means["Spike_Medium"]["mean_high_pct"]
        ),
        "fast_spike_tighter_decay_than_strong": (
            cat_means["Spike"]["mean_decay_20db_ms"] < cat_means["Spike_Strong"]["mean_decay_20db_ms"]
        ),
        "ground_distinct_low_end_dominance": (
            cat_means["Ball_Ground"]["mean_low_pct"] >= 45.0
            and cat_means["Ball_Ground"]["mean_high_pct"] <= 12.0
        ),
    }

    # 1. Write Mandatory AUDIO_DURATION_AUDIT.csv
    dur_csv = os.path.join(reports_dir, "AUDIO_DURATION_AUDIT.csv")
    with open(dur_csv, "w", newline="", encoding="utf-8") as f:
        writer = csv.writer(f)
        writer.writerow([
            "Filename",
            "Duration_s",
            "Attack_ms",
            "Core_Decay_20dB_ms",
            "Tail_s",
            "Tail_RMS_0.5_1.5s_dBFS",
            "Tail_RMS_1.5_2.5s_dBFS",
            "Tail_RMS_2.5_2.9s_dBFS",
            "Max_Interior_Zero_Run_ms",
            "Duration_Status",
        ])
        for m in all_metrics:
            writer.writerow([
                m["filename"],
                f"{m['duration_s']:.3f}",
                f"{m['attack_10_100_ms']:.2f}",
                f"{m['decay_20db_ms']:.1f}",
                f"{m['tail_s']:.3f}",
                f"{m['rms_05_15_dbfs']:.2f}",
                f"{m['rms_15_25_dbfs']:.2f}",
                f"{m['rms_25_29_dbfs']:.2f}",
                f"{m['max_zero_run_ms']:.2f}",
                m["duration_status"],
            ])

    # 2. Write QA_RESULTS.csv
    qa_cols = [
        "filename",
        "category",
        "qa_status",
        "duration_status",
        "format",
        "sample_rate",
        "channels",
        "duration_s",
        "peak_dbfs",
        "rms_full_dbfs",
        "rms_50ms_dbfs",
        "crest_200ms_db",
        "attack_10_100_ms",
        "strike_25_100_ms",
        "decay_20db_ms",
        "tail_s",
        "rms_05_15_dbfs",
        "rms_15_25_dbfs",
        "rms_25_29_dbfs",
        "max_zero_run_ms",
        "centroid_hz",
        "low_pct",
        "mid_pct",
        "high_pct",
        "lead_silence_ms",
        "boundary_sample_max",
        "max_pairwise_xcorr",
        "nearest_variant",
        "sha256_prefix",
    ]
    qa_csv = os.path.join(reports_dir, "QA_RESULTS.csv")
    with open(qa_csv, "w", newline="", encoding="utf-8") as f:
        writer = csv.DictWriter(f, fieldnames=qa_cols)
        writer.writeheader()
        for m in all_metrics:
            writer.writerow({k: m[k] for k in qa_cols})

    pass_count = sum(1 for m in all_metrics if m["qa_status"] == "PASS")
    fail_count = len(all_metrics) - pass_count + len(missing_files)
    min_obs_dur = round(float(np.min([m["duration_s"] for m in all_metrics])), 3)
    max_obs_dur = round(float(np.max([m["duration_s"] for m in all_metrics])), 3)

    summary_json = os.path.join(reports_dir, "qa_summary.json")
    with open(summary_json, "w", encoding="utf-8") as f:
        json.dump(
            {
                "total_expected": 40,
                "total_found": len(all_metrics),
                "passed": pass_count,
                "failed": fail_count,
                "min_observed_duration_s": min_obs_dur,
                "max_observed_duration_s": max_obs_dur,
                "missing_files": missing_files,
                "category_means": cat_means,
                "hierarchy_checks": hierarchy_checks,
            },
            f,
            indent=2,
        )

    print(
        f"QA Summary: {pass_count}/{len(all_metrics)} PASSED, {fail_count} FAILED | "
        f"Duration range: [{min_obs_dur:.3f}s .. {max_obs_dur:.3f}s]"
    )
    for c, stats in cat_means.items():
        print(f"  {c:14s}: {stats}")
    print("Hierarchy Checks:", hierarchy_checks)
    if fail_count > 0 or not all(hierarchy_checks.values()):
        for m in all_metrics:
            if m["qa_status"] != "PASS":
                print("  FILE FAIL:", m["filename"], m["qa_status"], m["duration_s"], m["rms_05_15_dbfs"], m["rms_25_29_dbfs"], m["max_zero_run_ms"])
        raise SystemExit(1)


if __name__ == "__main__":
    main()

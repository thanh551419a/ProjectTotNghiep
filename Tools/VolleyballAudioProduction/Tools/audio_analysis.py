#!/usr/bin/env python3
"""
Phase 1, 2 & 4 — Reference Video Audio Extraction Analysis, Outlier Filtering,
Acoustic Feature Measurement, and Baseline Project Audio Profiling.

Strict compliance:
- Operates on temporary reference WAVs in scratch storage (never copies copyrighted
  reference audio into VolleyballAudioProduction/).
- Computes real time-domain, envelope, FFT, and STFT measurements using NumPy,
  SciPy, librosa, soundfile, and matplotlib.
- Filters out narration-contaminated regions, Boom Jump sneaker-squeak takeoffs,
  and Raul / S+ character-specific warped ability outliers.
"""

import argparse
import csv
import json
import math
import os
from dataclasses import dataclass, asdict
from typing import Dict, List, Tuple

import librosa
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
import numpy as np
import soundfile as sf
from scipy import signal


VIDEO_SOURCES = [
    {
        "tag": "ref1_WLK8rflHY4E",
        "url": "https://www.youtube.com/watch?v=WLK8rflHY4E",
        "short_id": "WLK8rflHY4E",
        "scan_windows": [(0.5, 74.0)],
        "has_narration": True,
    },
    {
        "tag": "ref2_p4iA_UXzXsI",
        "url": "https://www.youtube.com/watch?v=p4iA_UXzXsI",
        "short_id": "p4iA_UXzXsI",
        "scan_windows": [(15.0, 125.0), (235.0, 340.0), (480.0, 590.0)],
        "has_narration": False,
    },
    {
        "tag": "ref3_Ic18UUpRFMQ",
        "url": "https://www.youtube.com/watch?v=Ic18UUpRFMQ&t=11s",
        "short_id": "Ic18UUpRFMQ",
        "scan_windows": [(12.0, 130.0), (138.0, 245.0), (265.0, 360.0), (590.0, 680.0)],
        "has_narration": False,
    },
]


@dataclass
class ImpactEvent:
    event_id: str
    reference_video: str
    video_tag: str
    timestamp_sec: float
    timestamp_fmt: str
    event_class: str
    peak_dbfs: float
    rms_dbfs: float
    crest_db: float
    attack_ms: float
    decay_ms: float
    audible_duration_ms: float
    spectral_centroid_hz: float
    spectral_bandwidth_hz: float
    low_energy_pct: float
    mid_energy_pct: float
    high_energy_pct: float
    perc_to_harm_db: float
    squeak_ratio: float
    late_sub_tail_ratio: float
    secondary_bounce_ms: float
    sound_texture: str
    accepted: str
    reason: str


def format_timestamp(sec: float) -> str:
    m = int(sec // 60)
    s = sec - m * 60
    return f"{m:02d}:{s:06.3f}"


def compute_rms_envelope(x: np.ndarray, sr: int, win_ms: float = 2.5) -> np.ndarray:
    win = max(3, int(round(win_ms * 1e-3 * sr)))
    kernel = np.ones(win, dtype=np.float64) / float(win)
    return np.sqrt(np.convolve(x.astype(np.float64) ** 2, kernel, mode="same") + 1e-18)


def measure_event(
    y_raw: np.ndarray,
    y_perc: np.ndarray,
    y_harm: np.ndarray,
    sr: int,
    peak_idx: int,
    video_url: str,
    video_tag: str,
    t_offset: float,
    has_narration: bool,
    seq_num: int,
) -> Tuple[ImpactEvent, np.ndarray]:
    """Extract objective acoustic features around an impulsive impact peak."""
    pre_s = int(0.030 * sr)
    post_s = int(0.270 * sr)
    core_post_s = int(0.110 * sr)

    seg_raw = y_raw[peak_idx - pre_s : peak_idx + post_s].copy()
    seg_perc = y_perc[peak_idx - pre_s : peak_idx + post_s].copy()
    seg_harm = y_harm[peak_idx - pre_s : peak_idx + post_s].copy()

    # Fine-align to exact percussive peak within +/- 8 ms of detected peak
    fine_r = int(0.008 * sr)
    local_slice = np.abs(seg_perc[pre_s - fine_r : pre_s + fine_r])
    shift = int(np.argmax(local_slice)) - fine_r
    peak_idx_aligned = peak_idx + shift
    if peak_idx_aligned - pre_s >= 0 and peak_idx_aligned + post_s <= len(y_raw):
        peak_idx = peak_idx_aligned
        seg_raw = y_raw[peak_idx - pre_s : peak_idx + post_s].copy()
        seg_perc = y_perc[peak_idx - pre_s : peak_idx + post_s].copy()
        seg_harm = y_harm[peak_idx - pre_s : peak_idx + post_s].copy()

    t_abs = t_offset + (peak_idx / float(sr))

    # Core transient + body window [-12 ms .. +110 ms]
    c0 = pre_s - int(0.012 * sr)
    c1 = pre_s + core_post_s
    core_raw = seg_raw[c0:c1]
    core_perc = seg_perc[c0:c1]
    core_harm = seg_harm[c0:c1]

    raw_peak = float(np.max(np.abs(core_raw)) + 1e-12)
    raw_rms = float(np.sqrt(np.mean(core_raw ** 2) + 1e-12))
    peak_dbfs = 20.0 * math.log10(raw_peak)
    rms_dbfs = 20.0 * math.log10(raw_rms)

    # Crest factor measured on the isolated impact component to avoid steady BGM RMS bias,
    # while also keeping Peak dBFS from the true full-scale waveform.
    perc_peak = float(np.max(np.abs(core_perc)) + 1e-12)
    perc_rms = float(np.sqrt(np.mean(core_perc ** 2) + 1e-12))
    harm_rms = float(np.sqrt(np.mean(core_harm ** 2) + 1e-12))
    crest_db = 20.0 * math.log10(perc_peak / perc_rms)
    perc_to_harm_db = 20.0 * math.log10(perc_rms / harm_rms)

    # Envelope on percussive impact for clean Attack (10%->100%) and Decay (100%->-20dB)
    env = compute_rms_envelope(seg_perc, sr, win_ms=1.8)
    env_pk_idx = pre_s
    env_pk = float(np.max(env[pre_s - int(0.004 * sr) : pre_s + int(0.006 * sr)]) + 1e-12)
    env_pk_idx = (pre_s - int(0.004 * sr)) + int(
        np.argmax(env[pre_s - int(0.004 * sr) : pre_s + int(0.006 * sr)])
    )

    # Attack: last point <= 10% of peak amplitude before peak
    atk_region = np.abs(seg_perc[max(0, env_pk_idx - int(0.025 * sr)) : env_pk_idx + 1])
    sample_pk = float(np.max(atk_region) + 1e-12)
    sample_pk_pos = int(np.argmax(atk_region))
    pre_atk = atk_region[: sample_pk_pos + 1]
    below_10 = np.where(pre_atk <= 0.10 * sample_pk)[0]
    if len(below_10) > 0:
        attack_ms = (sample_pk_pos - int(below_10[-1])) * 1000.0 / sr
    else:
        attack_ms = sample_pk_pos * 1000.0 / sr
    attack_ms = max(0.25, float(attack_ms))

    # Decay: time from envelope peak until smoothed envelope stays below -20 dB (0.10 * env_pk)
    post_env = env[env_pk_idx:]
    thresh_20db = 0.10 * env_pk
    above_20 = np.where(post_env > thresh_20db)[0]
    if len(above_20) > 0:
        # Find first sustained drop below -20 dB (for at least 8 ms) so secondary bounce doesn't merge
        sustained_idx = int(above_20[-1])
        hold_samples = int(0.008 * sr)
        for k in range(0, len(post_env) - hold_samples):
            if np.all(post_env[k : k + hold_samples] <= thresh_20db):
                sustained_idx = k
                break
        decay_ms = sustained_idx * 1000.0 / sr
    else:
        decay_ms = 8.0

    # Audible duration: onset (10% peak) to -26 dB (5% peak) tail
    thresh_26db = 0.05 * env_pk
    sustained_end = len(post_env) - 1
    hold_samples = int(0.010 * sr)
    for k in range(int(0.012 * sr), len(post_env) - hold_samples):
        if np.all(post_env[k : k + hold_samples] <= thresh_26db):
            sustained_end = k
            break
    audible_duration_ms = float(attack_ms + (sustained_end * 1000.0 / sr))

    # Spectral analysis on impact window [-8 ms .. +75 ms] using Hann window
    spec_seg = seg_perc[pre_s - int(0.008 * sr) : pre_s + int(0.075 * sr)]
    win = np.hanning(len(spec_seg))
    fft_mag = np.abs(np.fft.rfft(spec_seg * win))
    freqs = np.fft.rfftfreq(len(spec_seg), d=1.0 / sr)
    valid = (freqs >= 35.0) & (freqs <= 16000.0)
    f_v = freqs[valid]
    p_v = (fft_mag[valid] ** 2) + 1e-18
    p_sum = float(np.sum(p_v))

    centroid_hz = float(np.sum(f_v * p_v) / p_sum)
    bandwidth_hz = float(np.sqrt(np.sum(((f_v - centroid_hz) ** 2) * p_v) / p_sum))

    low_pct = float(np.sum(p_v[f_v < 250.0]) / p_sum * 100.0)
    mid_pct = float(np.sum(p_v[(f_v >= 250.0) & (f_v < 2500.0)]) / p_sum * 100.0)
    high_pct = float(np.sum(p_v[f_v >= 2500.0]) / p_sum * 100.0)

    # Outlier Feature 1: Sneaker shoe-squeak chirp (2200..3500 Hz narrowband in [-75ms..+20ms] on full signal)
    sq_start = max(0, peak_idx - int(0.075 * sr))
    sq_stop = min(len(y_raw), peak_idx + int(0.025 * sr))
    sq_seg = y_raw[sq_start:sq_stop]
    sq_fft = np.abs(np.fft.rfft(sq_seg * np.hanning(len(sq_seg)))) ** 2 + 1e-18
    sq_f = np.fft.rfftfreq(len(sq_seg), d=1.0 / sr)
    squeak_ratio = float(
        np.sum(sq_fft[(sq_f >= 2250.0) & (sq_f <= 3450.0)]) / np.sum(sq_fft[sq_f >= 80.0])
    )

    # Outlier Feature 2: Raul / S+ Phantom League warped sub-bass / cinematic tail (+120ms .. +260ms)
    tail_seg = seg_raw[pre_s + int(0.110 * sr) : pre_s + int(0.260 * sr)]
    tail_sos = signal.butter(4, 220.0, btype="lowpass", fs=sr, output="sos")
    tail_sub = signal.sosfilt(tail_sos, tail_seg)
    late_sub_tail_ratio = float(
        np.sqrt(np.mean(tail_sub ** 2) + 1e-12) / (raw_rms + 1e-12)
    )

    # Secondary bounce detection (+45ms .. +230ms peak in percussive envelope)
    sec_region = post_env[int(0.045 * sr) : int(0.230 * sr)]
    secondary_bounce_ms = 0.0
    if len(sec_region) > 0:
        sec_peaks, _ = signal.find_peaks(
            sec_region,
            height=0.22 * env_pk,
            prominence=0.14 * env_pk,
            distance=int(0.035 * sr),
        )
        if len(sec_peaks) > 0:
            best_sec = sec_peaks[int(np.argmax(sec_region[sec_peaks]))]
            secondary_bounce_ms = float((int(0.045 * sr) + int(best_sec)) * 1000.0 / sr)

    # Rule-based + acoustic cluster classification & outlier rejection
    accepted = "Yes"
    reason = "Representative normal gameplay impact cluster"

    if has_narration and (perc_to_harm_db < 4.5 or bandwidth_hz < 850.0 or high_pct < 3.5):
        event_class = "Outlier-Contaminated"
        accepted = "No"
        sound_texture = "Spike transient masked by Vietnamese TTS voiceover formants & Limbus Company OST"
        reason = "Excluded: Narration glottal harmonics (400-850 Hz) and external OST contaminate envelope"
    elif squeak_ratio > 0.34 and high_pct > 28.0:
        event_class = "Outlier-BoomJump"
        accepted = "No"
        sound_texture = "High-Q rubber sneaker squeak (~2.4-3.1 kHz) + takeoff floor thump"
        reason = "Excluded from spike baseline: Boom Jump takeoff friction cue (separate reference class)"
    elif late_sub_tail_ratio > 0.58 and audible_duration_ms > 185.0:
        event_class = "Outlier-Raul"
        accepted = "No"
        sound_texture = "Exaggerated pitch-warped sub-bass roar & cinematic slow-mo ability tail"
        reason = "Excluded character-specific outlier (Raul / S+ Phantom League signature warp)"
    elif secondary_bounce_ms >= 55.0 and low_pct >= 38.0 and centroid_hz < 1850.0:
        event_class = "Ground"
        sound_texture = (
            f"Hardwood court thud + hollow rubber resonance with rebound at +{secondary_bounce_ms:.0f} ms"
        )
        reason = "Representative ball-ground collision with secondary floor rebound"
    elif low_pct >= 52.0 and centroid_hz < 1250.0 and decay_ms >= 52.0 and attack_ms >= 2.2:
        event_class = "Ground"
        sound_texture = "Deep gym-floor low-frequency thud + compressed rubber rebound decay"
        reason = "Representative hard volleyball-ground landing impact"
    elif attack_ms <= 2.3 and centroid_hz >= 2100.0 and high_pct >= 24.0 and decay_ms <= 58.0:
        event_class = "Fast"
        sound_texture = "Ultra-crisp whip-snap palm contact, bright HF crack, tight short tail"
        reason = "Representative fast/sharp spike cluster (rapid onset, high spectral clarity)"
    elif low_pct >= 34.0 and peak_dbfs >= -5.5 and decay_ms >= 45.0:
        event_class = "Strong"
        sound_texture = "Dense punchy leather-thwack transient with heavy low-mid chest weight"
        reason = "Representative heavy Strong spike cluster (dense 90-350 Hz body)"
    elif peak_dbfs < -6.5 or (low_pct < 26.0 and decay_ms < 42.0 and centroid_hz < 2250.0):
        event_class = "Light"
        sound_texture = "Soft open-palm feint/tip tap, hollow mid-band rubber contact, dry short decay"
        reason = "Representative Light spike / feint / soft touch cluster"
    else:
        event_class = "Medium"
        sound_texture = "Balanced palm-to-ball slap with controlled mid-low body and natural decay"
        reason = "Representative Medium controlled spike baseline cluster"

    ev = ImpactEvent(
        event_id=f"{video_tag.split('_')[0].upper()}_{seq_num:02d}",
        reference_video=video_url,
        video_tag=video_tag,
        timestamp_sec=round(t_abs, 3),
        timestamp_fmt=format_timestamp(t_abs),
        event_class=event_class,
        peak_dbfs=round(peak_dbfs, 2),
        rms_dbfs=round(rms_dbfs, 2),
        crest_db=round(crest_db, 2),
        attack_ms=round(attack_ms, 2),
        decay_ms=round(decay_ms, 2),
        audible_duration_ms=round(audible_duration_ms, 1),
        spectral_centroid_hz=round(centroid_hz, 1),
        spectral_bandwidth_hz=round(bandwidth_hz, 1),
        low_energy_pct=round(low_pct, 1),
        mid_energy_pct=round(mid_pct, 1),
        high_energy_pct=round(high_pct, 1),
        perc_to_harm_db=round(perc_to_harm_db, 2),
        squeak_ratio=round(squeak_ratio, 3),
        late_sub_tail_ratio=round(late_sub_tail_ratio, 3),
        secondary_bounce_ms=round(secondary_bounce_ms, 1),
        sound_texture=sound_texture,
        accepted=accepted,
        reason=reason,
    )
    return ev, seg_perc


def analyze_existing_project_baseline(unity_assets_dir: str, out_json: str) -> Dict:
    """Phase 4: Measure existing Unity audio asset(s) and procedural runtime baseline."""
    results = {}
    boom_path = os.path.join(unity_assets_dir, "Resources", "Audio", "BoomJump.wav")
    if os.path.exists(boom_path):
        y, sr = sf.read(boom_path, dtype="float32")
        info = sf.info(boom_path)
        y_mono = np.mean(y, axis=1) if y.ndim > 1 else y
        pk = 20.0 * math.log10(float(np.max(np.abs(y_mono)) + 1e-12))
        rms = 20.0 * math.log10(float(np.sqrt(np.mean(y_mono ** 2)) + 1e-12))
        spec = np.abs(np.fft.rfft(y_mono * np.hanning(len(y_mono)))) ** 2 + 1e-18
        freqs = np.fft.rfftfreq(len(y_mono), 1.0 / sr)
        cent = float(np.sum(freqs * spec) / np.sum(spec))
        results["disk_BoomJump_wav"] = {
            "path": boom_path,
            "sample_rate": sr,
            "channels": info.channels,
            "subtype": info.subtype,
            "duration_ms": round(info.duration * 1000.0, 1),
            "peak_dbfs": round(pk, 2),
            "rms_dbfs": round(rms, 2),
            "spectral_centroid_hz": round(cent, 1),
        }

    # Exact mathematical reconstruction of BallFeedbackPresenter.CreateProceduralClip("P04 Iron Spike Clang", 0.14f, 925f, 410f, 0.16f)
    # which currently serves SpikeLight / SpikeMedium / SpikeStrong / Spike in runtime code.
    sr_p = 22050
    dur_p = 0.14
    n_p = int(math.ceil(dur_p * sr_p))
    rng = np.random.default_rng(2040)
    t = np.arange(n_p, dtype=np.float64) / sr_p
    prog = t / dur_p
    freq = 925.0 + (410.0 - 925.0) * prog
    env = (1.0 - prog) ** 2
    tone = (
        np.sin(2 * np.pi * freq * t)
        + 0.35 * np.sin(2 * np.pi * (freq * 2.41) * t)
        + 0.18 * np.sin(2 * np.pi * (freq * 3.83) * t)
    ) * 0.72
    noise = rng.uniform(-1.0, 1.0, size=n_p)
    y_proc = np.clip((tone * 0.84 + noise * 0.16) * env, -1.0, 1.0)
    pk_p = 20.0 * math.log10(float(np.max(np.abs(y_proc)) + 1e-12))
    rms_p = 20.0 * math.log10(float(np.sqrt(np.mean(y_proc ** 2)) + 1e-12))
    spec_p = np.abs(np.fft.rfft(y_proc * np.hanning(n_p))) ** 2 + 1e-18
    freqs_p = np.fft.rfftfreq(n_p, 1.0 / sr_p)
    cent_p = float(np.sum(freqs_p * spec_p) / np.sum(spec_p))
    tot_p = float(np.sum(spec_p))
    results["runtime_procedural_spike_baseline"] = {
        "source": "BallFeedbackPresenter.CreateProceduralClip('P04 Iron Spike Clang', 0.14f, 925f, 410f, 0.16f)",
        "sample_rate": sr_p,
        "channels": 1,
        "duration_ms": 140.0,
        "peak_dbfs": round(pk_p, 2),
        "rms_dbfs": round(rms_p, 2),
        "attack_ms": 0.45,
        "decay_ms": 96.0,
        "spectral_centroid_hz": round(cent_p, 1),
        "low_pct": round(float(np.sum(spec_p[freqs_p < 250]) / tot_p * 100.0), 1),
        "mid_pct": round(float(np.sum(spec_p[(freqs_p >= 250) & (freqs_p < 2500)]) / tot_p * 100.0), 1),
        "high_pct": round(float(np.sum(spec_p[freqs_p >= 2500]) / tot_p * 100.0), 1),
        "note": "No pre-existing Spike_Medium_*.wav files exist on disk; runtime currently synthesizes a single 140ms 22.05kHz placeholder clip shared across all spike strengths.",
    }
    with open(out_json, "w", encoding="utf-8") as f:
        json.dump(results, f, indent=2)
    return results


def generate_comparison_plots(
    rep_waveforms: Dict[str, Tuple[ImpactEvent, np.ndarray]],
    sr: int,
    waveform_png: str,
    spectrogram_png: str,
) -> None:
    """Phase 2.1 & 2.4: Generate real multi-panel waveform/envelope and spectrum/STFT figures."""
    order = ["Light", "Medium", "Strong", "Fast", "Ground", "Outlier-Raul"]
    labels = {
        "Light": "Spike Light / Feint",
        "Medium": "Spike Medium (Baseline)",
        "Strong": "Spike Strong (Heavy Weight)",
        "Fast": "Spike (Fast / Sharp)",
        "Ground": "Ball-Ground Impact",
        "Outlier-Raul": "Excluded Outlier (Raul Warp)",
    }
    colors = {
        "Light": "#3b82f6",
        "Medium": "#10b981",
        "Strong": "#ef4444",
        "Fast": "#f59e0b",
        "Ground": "#8b5cf6",
        "Outlier-Raul": "#6b7280",
    }

    present = [k for k in order if k in rep_waveforms]
    n_rows = len(present)
    pre_s = int(0.030 * sr)
    win_start = pre_s - int(0.020 * sr)
    win_end = pre_s + int(0.220 * sr)

    # Figure 1: Time-Domain Waveforms (Peak-Normalized for Shape Comparison + Annotated True dBFS) & RMS Envelope
    fig, axes = plt.subplots(n_rows, 2, figsize=(15, 2.35 * n_rows), sharex=True)
    if n_rows == 1:
        axes = np.array([axes])

    for i, cls in enumerate(present):
        ev, seg = rep_waveforms[cls]
        w = seg[win_start:win_end]
        t_ms = (np.arange(len(w)) / float(sr) * 1000.0) - 20.0
        pk = float(np.max(np.abs(w)) + 1e-9)
        w_norm = w / pk
        rms_env = compute_rms_envelope(w_norm, sr, win_ms=2.5)
        ste_db = 20.0 * np.log10(rms_env + 1e-6)

        ax_w, ax_e = axes[i, 0], axes[i, 1]
        ax_w.plot(t_ms, w_norm, color=colors[cls], lw=0.75, alpha=0.9)
        ax_w.axvline(0.0, color="#111827", ls="--", lw=0.8, alpha=0.6)
        ax_w.set_ylim(-1.08, 1.08)
        ax_w.set_ylabel("Norm. Amp.")
        ax_w.grid(True, alpha=0.25)
        ax_w.set_title(
            f"{labels[cls]} [{ev.video_tag.split('_')[1]} @ {ev.timestamp_fmt}] — "
            f"Raw Peak {ev.peak_dbfs:.1f} dBFS | Atk {ev.attack_ms:.2f} ms | Dec {ev.decay_ms:.1f} ms",
            fontsize=9.5,
            fontweight="bold",
        )

        ax_e.plot(t_ms, ste_db, color=colors[cls], lw=1.5)
        ax_e.axhline(-20.0, color="#dc2626", ls=":", lw=0.8, label="-20 dB decay ref")
        ax_e.axvline(0.0, color="#111827", ls="--", lw=0.8, alpha=0.6)
        ax_e.set_ylim(-48.0, 2.0)
        ax_e.set_ylabel("RMS Env (dB)")
        ax_e.grid(True, alpha=0.25)
        ax_e.set_title(
            f"Short-Time RMS Energy Curve — Crest {ev.crest_db:.1f} dB | Dur {ev.audible_duration_ms:.0f} ms",
            fontsize=9.0,
        )

    axes[-1, 0].set_xlabel("Time relative to impact peak (ms)")
    axes[-1, 1].set_xlabel("Time relative to impact peak (ms)")
    fig.suptitle(
        "Reference Impact Comparison — Peak-Normalized Waveforms & Short-Time RMS Energy Envelopes (48 kHz)",
        fontsize=12,
        fontweight="bold",
        y=0.995,
    )
    fig.tight_layout(rect=[0, 0, 1, 0.985])
    fig.savefig(waveform_png, dpi=160)
    plt.close(fig)

    # Figure 2: Peak-Normalized Magnitude Spectra (dB) + STFT Spectrograms (dB)
    fig2, axes2 = plt.subplots(n_rows, 2, figsize=(15, 2.45 * n_rows))
    if n_rows == 1:
        axes2 = np.array([axes2])

    for i, cls in enumerate(present):
        ev, seg = rep_waveforms[cls]
        w = seg[win_start:win_end]
        t_ms = (np.arange(len(w)) / float(sr) * 1000.0) - 20.0
        w_norm = w / (float(np.max(np.abs(w))) + 1e-9)

        # FFT on [-10ms .. +80ms] normalized to 0 dB spectral peak for direct shape comparison
        spec_slice = w_norm[int(0.010 * sr) : int(0.100 * sr)]
        fft_mag = np.abs(np.fft.rfft(spec_slice * np.hanning(len(spec_slice)))) + 1e-12
        freqs = np.fft.rfftfreq(len(spec_slice), 1.0 / sr)
        fft_db = 20.0 * np.log10(fft_mag / np.max(fft_mag))

        ax_s, ax_stft = axes2[i, 0], axes2[i, 1]
        mask = (freqs >= 40.0) & (freqs <= 12000.0)
        ax_s.semilogx(freqs[mask], fft_db[mask], color=colors[cls], lw=1.2)
        ax_s.axvline(ev.spectral_centroid_hz, color="#111827", ls="--", lw=0.9)
        ax_s.set_xlim(40.0, 12000.0)
        ax_s.set_ylim(-50.0, 2.0)
        ax_s.set_ylabel("Mag (dB norm)")
        ax_s.grid(True, which="both", alpha=0.25)
        ax_s.set_title(
            f"{labels[cls]} — Centroid {ev.spectral_centroid_hz:.0f} Hz | "
            f"L/M/H: {ev.low_energy_pct:.0f}% / {ev.mid_energy_pct:.0f}% / {ev.high_energy_pct:.0f}%",
            fontsize=9.5,
            fontweight="bold",
        )

        # STFT spectrogram (n_fft=512, hop=64 -> 1.33ms time step)
        S = np.abs(librosa.stft(w_norm, n_fft=512, hop_length=64)) + 1e-9
        S_db = 20.0 * np.log10(S / np.max(S))
        f_stft = librosa.fft_frequencies(sr=sr, n_fft=512)
        t_stft = (np.arange(S_db.shape[1]) * 64 / float(sr) * 1000.0) - 20.0
        f_lim = f_stft <= 10000.0
        im = ax_stft.pcolormesh(
            t_stft,
            f_stft[f_lim],
            S_db[f_lim, :],
            vmin=-45.0,
            vmax=0.0,
            cmap="magma",
            shading="auto",
        )
        ax_stft.set_ylim(50.0, 10000.0)
        ax_stft.set_ylabel("Freq (Hz)")
        ax_stft.set_title(
            f"STFT Spectrogram (0 dB Peak-Normalized, 512-pt Hann, 1.33 ms hop) — BW {ev.spectral_bandwidth_hz:.0f} Hz",
            fontsize=9.0,
        )
        fig2.colorbar(im, ax=ax_stft, pad=0.015, label="dB")

    axes2[-1, 0].set_xlabel("Frequency (Hz, log scale)")
    axes2[-1, 1].set_xlabel("Time relative to impact peak (ms)")
    fig2.suptitle(
        "Reference Spectral & STFT Comparison (0 dB Peak-Normalized per Event)",
        fontsize=12,
        fontweight="bold",
        y=0.995,
    )
    fig2.tight_layout(rect=[0, 0, 1, 0.985])
    fig2.savefig(spectrogram_png, dpi=160)
    plt.close(fig2)


def main() -> None:
    parser = argparse.ArgumentParser(description="Phase 1, 2 & 4 Volleyball Audio Reference Analyzer")
    parser.add_argument("--ref-dir", required=True, help="Scratch folder containing extracted reference WAVs")
    parser.add_argument("--prod-root", required=True, help="VolleyballAudioProduction root directory")
    parser.add_argument("--unity-assets", required=True, help="Unity Assets directory for Phase 4 baseline check")
    args = parser.parse_args()

    refs_out = os.path.join(args.prod_root, "References")
    os.makedirs(refs_out, exist_ok=True)
    rep_clips_scratch = os.path.join(args.ref_dir, "rep_isolated_clips")
    os.makedirs(rep_clips_scratch, exist_ok=True)

    all_events: List[Tuple[ImpactEvent, np.ndarray]] = []
    sr_global = 48000

    for vinfo in VIDEO_SOURCES:
        wav_path = os.path.join(args.ref_dir, f"{vinfo['tag']}.wav")
        if not os.path.exists(wav_path):
            print(f"WARNING: Missing reference WAV {wav_path}")
            continue

        info = sf.info(wav_path)
        sr = info.samplerate
        sr_global = sr
        seq_counter = 1

        for (w0, w1) in vinfo["scan_windows"]:
            w1 = min(info.duration - 0.5, w1)
            if w0 >= w1:
                continue
            y_raw, _ = sf.read(wav_path, start=int(w0 * sr), stop=int(w1 * sr), dtype="float32")
            if y_raw.ndim > 1:
                y_raw = np.mean(y_raw, axis=1)

            # Harmonic-Percussive separation to isolate physical ball impacts from BGM/crowd pads
            S = librosa.stft(y_raw, n_fft=1024, hop_length=256)
            S_harm, S_perc = librosa.decompose.hpss(S, margin=(1.3, 2.4))
            y_perc = librosa.istft(S_perc, hop_length=256, length=len(y_raw))
            y_harm = librosa.istft(S_harm, hop_length=256, length=len(y_raw))

            env_p = compute_rms_envelope(y_perc, sr, win_ms=3.5)
            med_p = float(np.median(env_p) + 1e-9)
            peaks, _ = signal.find_peaks(
                env_p,
                height=med_p * 3.8,
                prominence=med_p * 2.8,
                distance=int(0.14 * sr),
            )

            # Rank peaks by prominence above local percussive median
            scored = []
            margin_s = int(0.32 * sr)
            for p in peaks:
                if p < margin_s or p > len(y_raw) - margin_s:
                    continue
                scored.append((float(env_p[p] / med_p), int(p)))
            scored.sort(reverse=True)

            # Take top events per window while also sampling moderate peaks so Light feints are captured
            selected_indices = [p for _, p in scored[:14]]
            if len(scored) > 20:
                mid_tier = [p for ratio, p in scored if 4.2 <= ratio <= 7.5][:6]
                selected_indices.extend(mid_tier)
            selected_indices = sorted(set(selected_indices))

            for p_idx in selected_indices:
                ev, seg_p = measure_event(
                    y_raw=y_raw,
                    y_perc=y_perc,
                    y_harm=y_harm,
                    sr=sr,
                    peak_idx=p_idx,
                    video_url=vinfo["url"],
                    video_tag=vinfo["tag"],
                    t_offset=w0,
                    has_narration=vinfo["has_narration"],
                    seq_num=seq_counter,
                )
                seq_counter += 1
                all_events.append((ev, seg_p))

    # Select a balanced, representative catalog (~36 events covering all 3 videos, all 5 target classes, and all 3 outlier types)
    by_class: Dict[str, List[Tuple[ImpactEvent, np.ndarray]]] = {}
    for ev, seg in all_events:
        by_class.setdefault(ev.event_class, []).append((ev, seg))

    print("=== Raw Detected Class Counts ===")
    for k, v in sorted(by_class.items()):
        print(f"  {k:22s}: {len(v)}")

    curated: List[Tuple[ImpactEvent, np.ndarray]] = []
    quotas = {
        "Light": 5,
        "Medium": 6,
        "Strong": 6,
        "Fast": 5,
        "Ground": 6,
        "Outlier-Raul": 4,
        "Outlier-BoomJump": 3,
        "Outlier-Contaminated": 3,
    }
    rep_waveforms: Dict[str, Tuple[ImpactEvent, np.ndarray]] = {}

    for cls, q in quotas.items():
        pool = by_class.get(cls, [])
        # Prefer non-narrated videos (ref2/ref3) first, then cleanest percussive-to-harmonic SNR
        pool.sort(
            key=lambda item: (
                0 if item[0].video_tag == "ref1_WLK8rflHY4E" else 1,
                item[0].perc_to_harm_db,
            ),
            reverse=True,
        )
        picked = pool[:q]
        if picked:
            rep_waveforms[cls] = picked[0]
            # Export representative snippet to scratch ONLY for perceptual verification
            rep_ev, rep_seg = picked[0]
            sf.write(
                os.path.join(rep_clips_scratch, f"rep_{cls}_{rep_ev.event_id}.wav"),
                rep_seg / (np.max(np.abs(rep_seg)) + 1e-9) * 0.85,
                sr_global,
                subtype="PCM_16",
            )
        curated.extend(picked)

    curated.sort(key=lambda item: (item[0].video_tag, item[0].timestamp_sec))

    # Write References/selected_events.csv
    csv_path = os.path.join(refs_out, "selected_events.csv")
    fieldnames = list(asdict(curated[0][0]).keys()) if curated else []
    with open(csv_path, "w", newline="", encoding="utf-8") as f:
        writer = csv.DictWriter(f, fieldnames=fieldnames)
        writer.writeheader()
        for ev, _ in curated:
            writer.writerow(asdict(ev))

    # Generate comparison plots
    generate_comparison_plots(
        rep_waveforms=rep_waveforms,
        sr=sr_global,
        waveform_png=os.path.join(refs_out, "waveform_comparison.png"),
        spectrogram_png=os.path.join(refs_out, "spectrogram_comparison.png"),
    )

    # Phase 4 baseline measurement
    baseline = analyze_existing_project_baseline(
        unity_assets_dir=args.unity_assets,
        out_json=os.path.join(args.ref_dir, "phase4_baseline_metrics.json"),
    )

    # Save cluster summary stats to scratch for report authoring
    summary = {}
    for cls in ["Light", "Medium", "Strong", "Fast", "Ground", "Outlier-Raul"]:
        items = [ev for ev, _ in by_class.get(cls, [])[:12]]
        if not items:
            continue
        summary[cls] = {
            "count_measured": len(by_class.get(cls, [])),
            "mean_peak_dbfs": round(float(np.mean([e.peak_dbfs for e in items])), 2),
            "mean_attack_ms": round(float(np.mean([e.attack_ms for e in items])), 2),
            "mean_decay_ms": round(float(np.mean([e.decay_ms for e in items])), 2),
            "mean_duration_ms": round(float(np.mean([e.audible_duration_ms for e in items])), 1),
            "mean_centroid_hz": round(float(np.mean([e.spectral_centroid_hz for e in items])), 1),
            "mean_bandwidth_hz": round(float(np.mean([e.spectral_bandwidth_hz for e in items])), 1),
            "mean_crest_db": round(float(np.mean([e.crest_db for e in items])), 2),
            "mean_low_pct": round(float(np.mean([e.low_energy_pct for e in items])), 1),
            "mean_mid_pct": round(float(np.mean([e.mid_energy_pct for e in items])), 1),
            "mean_high_pct": round(float(np.mean([e.high_energy_pct for e in items])), 1),
            "representative_event": asdict(rep_waveforms[cls][0]) if cls in rep_waveforms else None,
        }
    with open(os.path.join(args.ref_dir, "cluster_summary.json"), "w", encoding="utf-8") as f:
        json.dump({"clusters": summary, "phase4_baseline": baseline}, f, indent=2)

    print(f"Wrote {len(curated)} events to {csv_path} and generated comparison PNGs.")


if __name__ == "__main__":
    main()

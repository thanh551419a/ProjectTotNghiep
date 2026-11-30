#!/usr/bin/env python3
"""
Phases 5, 6, 7, 8 & 9 — Deterministic Layered Volleyball Audio Generator (>= 3.00s Spec).

Architecture per clip:
  Short Attack (0.05–2.0 ms) -> Physical Impact Body (5–180 ms) ->
  Category-Tailored Layer D Acoustic Tail (excited directly by the CC0 impact signal) ->
  Smooth Cosine End (>= 3.00 s total duration; target range 3.04–3.48 s).

Strict guarantees:
  - Initial impact transient and body are NEVER time-stretched or slowed down.
  - Zero arbitrary digital zero-padding: Layer D excites damped volleyball cavity modes
    plus a deterministic velvet-sequence indoor gymnasium diffuse room IR and subtle
    filtered air dissipation derived from verified CC0 stems, decaying smoothly across
    the entire 3.04–3.48 s duration.
  - Zero artificial repeated hits (secondary floor rebound appears ONLY on Ball_Ground_03
    and Ball_Ground_08 where physically intended).
"""

import argparse
import csv
import math
import os
import shutil
from typing import Dict, List, Tuple

import numpy as np
import soundfile as sf
from scipy import signal

SR = 48000
MIN_DURATION_SECONDS = 3.00


VERIFIED_CC0_STEMS = {
    "VBALL_FULL_1": {
        "stem_file": "FS_499389_H1.wav",
        "orig_file": "05_Volleyball-01.wav (Hit 1)",
        "url": "https://freesound.org/people/16GStepankovaS/sounds/499389/",
        "creator": "16GStepankovaS",
        "license": "CC0 1.0 Universal (Public Domain)",
        "role": "Primary full-bodied volleyball hand-to-ball strike",
    },
    "VBALL_BAL_2": {
        "stem_file": "FS_499389_H2.wav",
        "orig_file": "05_Volleyball-01.wav (Hit 2)",
        "url": "https://freesound.org/people/16GStepankovaS/sounds/499389/",
        "creator": "16GStepankovaS",
        "license": "CC0 1.0 Universal (Public Domain)",
        "role": "Balanced mid-focused volleyball palm strike",
    },
    "VBALL_SHARP_3": {
        "stem_file": "FS_499389_H3.wav",
        "orig_file": "05_Volleyball-01.wav (Hit 3)",
        "url": "https://freesound.org/people/16GStepankovaS/sounds/499389/",
        "creator": "16GStepankovaS",
        "license": "CC0 1.0 Universal (Public Domain)",
        "role": "Bright high-velocity volleyball slap strike",
    },
    "VBALL_THUMP_1": {
        "stem_file": "FS_497968_H1.wav",
        "orig_file": "09_Volleyball outdoor hit-2.wav (Hit 1)",
        "url": "https://freesound.org/people/16HPanskaResatko_Matej/sounds/497968/",
        "creator": "16HPanskaResatko_Matej",
        "license": "CC0 1.0 Universal (Public Domain)",
        "role": "Dry low-frequency volleyball bladder body thump",
    },
    "VBALL_THUMP_2": {
        "stem_file": "FS_497968_H2.wav",
        "orig_file": "09_Volleyball outdoor hit-2.wav (Hit 2)",
        "url": "https://freesound.org/people/16HPanskaResatko_Matej/sounds/497968/",
        "creator": "16HPanskaResatko_Matej",
        "license": "CC0 1.0 Universal (Public Domain)",
        "role": "Alternate low-mid volleyball bladder resonance",
    },
    "PALM_LIGHT_1": {
        "stem_file": "FS_741624_H1.wav",
        "orig_file": "Slaps - Light slaps in echoey room - Hi5s (Hit 1)",
        "url": "https://freesound.org/people/GoatsheadCastle/sounds/741624/",
        "creator": "GoatsheadCastle",
        "license": "CC0 1.0 Universal (Public Domain)",
        "role": "Soft open-palm skin contact for feints and medium hits",
    },
    "PALM_LIGHT_2": {
        "stem_file": "FS_741624_H2.wav",
        "orig_file": "Slaps - Light slaps in echoey room - Hi5s (Hit 2)",
        "url": "https://freesound.org/people/GoatsheadCastle/sounds/741624/",
        "creator": "GoatsheadCastle",
        "license": "CC0 1.0 Universal (Public Domain)",
        "role": "Crisp bright open-finger slap transient",
    },
    "PALM_LIGHT_3": {
        "stem_file": "FS_741624_H3.wav",
        "orig_file": "Slaps - Light slaps in echoey room - Hi5s (Hit 3)",
        "url": "https://freesound.org/people/GoatsheadCastle/sounds/741624/",
        "creator": "GoatsheadCastle",
        "license": "CC0 1.0 Universal (Public Domain)",
        "role": "Rounder mid-focused finger/palm contact",
    },
    "SLAP_CRACK_1": {
        "stem_file": "FS_784848_H1.wav",
        "orig_file": "Slaps (Hit 1)",
        "url": "https://freesound.org/people/rocdonald/sounds/784848/",
        "creator": "rocdonald",
        "license": "CC0 1.0 Universal (Public Domain)",
        "role": "High-clarity sharp hand-crack transient",
    },
    "CLAP_SNAP": {
        "stem_file": "FS_478657.wav",
        "orig_file": "clap.wav",
        "url": "https://freesound.org/people/xUMR/sounds/478657/",
        "creator": "xUMR",
        "license": "CC0 1.0 Universal (Public Domain)",
        "role": "Ultra-fast broadband skin snap transient (tightly gated)",
    },
    "TIP_TAP": {
        "stem_file": "FS_418556.wav",
        "orig_file": "Ping pong hit.WAV",
        "url": "https://freesound.org/people/14FPanskaBubik_Lukas/sounds/418556/",
        "creator": "14FPanskaBubik_Lukas",
        "license": "CC0 1.0 Universal (Public Domain)",
        "role": "Subtle dry hollow tip transient accent",
    },
    "CUP_THUD": {
        "stem_file": "FS_658247_H3.wav",
        "orig_file": "Catching apple.wav (Hit 3)",
        "url": "https://freesound.org/people/SVArings/sounds/658247/",
        "creator": "SVArings",
        "license": "CC0 1.0 Universal (Public Domain)",
        "role": "Dense cupped-hand organic impact body",
    },
    "PUNCH_HEAVY": {
        "stem_file": "OGA_37HITS.wav",
        "orig_file": "37 hits/punches (hit.mp3.ogg)",
        "url": "https://opengameart.org/content/37-hitspunches",
        "creator": "Independent.nu / qubodup",
        "license": "CC0 1.0 Universal (Public Domain)",
        "role": "Heavy low-frequency physical punch weight layer",
    },
    "WHIP_AIR_SNAP": {
        "stem_file": "FS_734667_H1.wav",
        "orig_file": "Whip - flexible leather rod (Hit 1)",
        "url": "https://freesound.org/people/Vrymaa/sounds/734667/",
        "creator": "Vrymaa",
        "license": "CC0 1.0 Universal (Public Domain)",
        "role": "Fast flexible-rod air cut and crisp transient snap",
    },
    "SWISH_FAST_4": {
        "stem_file": "OGA_SWISH_4.wav",
        "orig_file": "swish-4.wav (Swishes Sound Pack)",
        "url": "https://opengameart.org/content/swishes-sound-pack",
        "creator": "artisticdude",
        "license": "CC0 1.0 Universal (Public Domain)",
        "role": "Short controlled arm-swing air motion",
    },
    "SWISH_DEEP_6": {
        "stem_file": "OGA_SWISH_6.wav",
        "orig_file": "swish-6.wav (Swishes Sound Pack)",
        "url": "https://opengameart.org/content/swishes-sound-pack",
        "creator": "artisticdude",
        "license": "CC0 1.0 Universal (Public Domain)",
        "role": "Heavier arm-swing whoosh for power spikes",
    },
    "COURT_BOUNCE_1": {
        "stem_file": "FS_708443_H1.wav",
        "orig_file": "SFXBasketball Indoor courts (Hit 1)",
        "url": "https://freesound.org/people/Nolosoelite/sounds/708443/",
        "creator": "Nolosoelite",
        "license": "CC0 1.0 Universal (Public Domain)",
        "role": "Indoor hardwood court ball impact thud and rubber ring",
    },
    "BALL_BOUNCE_2": {
        "stem_file": "FS_711497_H2.wav",
        "orig_file": "bouncing basketball (Hit 2)",
        "url": "https://freesound.org/people/Saarvs/sounds/711497/",
        "creator": "Saarvs",
        "license": "CC0 1.0 Universal (Public Domain)",
        "role": "Clean rubber-ball floor bounce",
    },
    "BALL_BOUNCE_3": {
        "stem_file": "FS_786016_H1.wav",
        "orig_file": "Bouncing Basketball (Hit 1)",
        "url": "https://freesound.org/people/skaradsheh28/sounds/786016/",
        "creator": "skaradsheh28",
        "license": "CC0 1.0 Universal (Public Domain)",
        "role": "Deep floor compression thud for heavy ground landings",
    },
}


# ---------------- DSP Primitives ----------------

def db_to_lin(db: float) -> float:
    return 10.0 ** (db / 20.0)


def pitch_resample(x: np.ndarray, semitones: float) -> np.ndarray:
    if abs(semitones) < 1e-4:
        return x.copy()
    ratio = 2.0 ** (semitones / 12.0)
    new_len = max(16, int(round(len(x) / ratio)))
    t_old = np.linspace(0.0, 1.0, len(x), endpoint=False)
    t_new = np.linspace(0.0, 1.0, new_len, endpoint=False)
    return np.interp(t_new, t_old, x).astype(np.float64)


def biquad_peaking(x: np.ndarray, freq_hz: float, gain_db: float, q: float = 1.1) -> np.ndarray:
    if abs(gain_db) < 0.05:
        return x
    A = 10.0 ** (gain_db / 40.0)
    w0 = 2.0 * math.pi * freq_hz / SR
    alpha = math.sin(w0) / (2.0 * q)
    b0 = 1.0 + alpha * A
    b1 = -2.0 * math.cos(w0)
    b2 = 1.0 - alpha * A
    a0 = 1.0 + alpha / A
    a1 = -2.0 * math.cos(w0)
    a2 = 1.0 - alpha / A
    b = np.array([b0 / a0, b1 / a0, b2 / a0], dtype=np.float64)
    a = np.array([1.0, a1 / a0, a2 / a0], dtype=np.float64)
    return signal.lfilter(b, a, x)


def biquad_highshelf(x: np.ndarray, freq_hz: float, gain_db: float, q: float = 0.707) -> np.ndarray:
    if abs(gain_db) < 0.05:
        return x
    A = 10.0 ** (gain_db / 40.0)
    w0 = 2.0 * math.pi * freq_hz / SR
    cos_w0 = math.cos(w0)
    alpha = math.sin(w0) / (2.0 * q)
    two_sqrtA_alpha = 2.0 * math.sqrt(A) * alpha
    b0 = A * ((A + 1.0) + (A - 1.0) * cos_w0 + two_sqrtA_alpha)
    b1 = -2.0 * A * ((A - 1.0) + (A + 1.0) * cos_w0)
    b2 = A * ((A + 1.0) + (A - 1.0) * cos_w0 - two_sqrtA_alpha)
    a0 = (A + 1.0) - (A - 1.0) * cos_w0 + two_sqrtA_alpha
    a1 = 2.0 * ((A - 1.0) - (A + 1.0) * cos_w0)
    a2 = (A + 1.0) - (A - 1.0) * cos_w0 - two_sqrtA_alpha
    b = np.array([b0 / a0, b1 / a0, b2 / a0], dtype=np.float64)
    a = np.array([1.0, a1 / a0, a2 / a0], dtype=np.float64)
    return signal.lfilter(b, a, x)


def butter_hp(x: np.ndarray, cutoff_hz: float, order: int = 2) -> np.ndarray:
    if cutoff_hz <= 15.0:
        return x
    sos = signal.butter(order, cutoff_hz, btype="highpass", fs=SR, output="sos")
    return signal.sosfilt(sos, x)


def butter_lp(x: np.ndarray, cutoff_hz: float, order: int = 2) -> np.ndarray:
    if cutoff_hz >= 22000.0:
        return x
    sos = signal.butter(order, cutoff_hz, btype="lowpass", fs=SR, output="sos")
    return signal.sosfilt(sos, x)


def align_to_onset(x: np.ndarray, pre_ms: float = 0.5) -> Tuple[np.ndarray, int]:
    pk_search = x[: min(len(x), int(0.090 * SR))]
    pk_idx = int(np.argmax(np.abs(pk_search)))
    pk_val = float(np.abs(x[pk_idx]) + 1e-12)
    pre_slice = np.abs(x[: pk_idx + 1])
    below = np.where(pre_slice <= 0.08 * pk_val)[0]
    onset_idx = int(below[-1]) if len(below) > 0 else max(0, pk_idx - int(0.001 * SR))
    keep_pre = int(round(pre_ms * 1e-3 * SR))
    start = max(0, onset_idx - keep_pre)
    trimmed = x[start:].copy()
    fade_in = min(len(trimmed) // 4, max(4, keep_pre))
    trimmed[:fade_in] *= np.linspace(0.0, 1.0, fade_in)
    return trimmed, (pk_idx - start)


def shape_core_impact(
    x: np.ndarray,
    attack_soften_ms: float,
    transient_boost_db: float,
    transient_win_ms: float,
    decay_tau_ms: float,
    max_len_ms: float,
) -> np.ndarray:
    """Shape ONLY the short primary impact (0..max_len_ms) without slowing attack."""
    max_n = min(len(x), int(round(max_len_ms * 1e-3 * SR)))
    y = x[:max_n].copy()
    n = len(y)
    t_ms = np.arange(n, dtype=np.float64) * 1000.0 / SR

    if attack_soften_ms > 0.05:
        atk_n = min(n, int(round(attack_soften_ms * 1e-3 * SR)))
        if atk_n > 2:
            curve = 0.5 * (1.0 - np.cos(np.pi * np.arange(atk_n) / float(atk_n)))
            y[:atk_n] *= curve

    if abs(transient_boost_db) > 0.05:
        tr_gain = db_to_lin(transient_boost_db) - 1.0
        tr_env = np.exp(-t_ms / max(0.8, transient_win_ms))
        y *= 1.0 + tr_gain * tr_env

    tail_t = np.maximum(0.0, t_ms - 5.0)
    y *= np.exp(-tail_t / max(8.0, decay_tau_ms))

    fade_out_n = min(n // 3, int(0.008 * SR))
    if fade_out_n > 4:
        y[-fade_out_n:] *= 0.5 * (1.0 + np.cos(np.pi * np.arange(fade_out_n) / float(fade_out_n)))
    return y


def mix_at_offset(canvas: np.ndarray, layer: np.ndarray, offset_ms: float, gain_db: float) -> np.ndarray:
    start = max(0, int(round(offset_ms * 1e-3 * SR)))
    scaled = layer * db_to_lin(gain_db)
    needed = start + len(scaled)
    if needed > len(canvas):
        canvas = np.pad(canvas, (0, needed - len(canvas)))
    canvas[start : start + len(scaled)] += scaled
    return canvas


def synthesize_layer_d_physical_tail(
    core_impact: np.ndarray,
    air_stem: np.ndarray,
    category: str,
    variant_idx: int,
    target_duration_s: float,
    tail_cfg: Dict,
) -> np.ndarray:
    """
    Layer D — Category-Tailored Physical Acoustic Tail (>= 3.00s compliance without
    smearing initial attack, without loud hall reverb, and without zero-padding).

    Components excited directly by `core_impact`:
      1. Damped Volleyball Bladder / Court Structural Modes (resonating 0.03..1.4s):
         Narrowband 2nd-order IIR resonators excited by the real CC0 strike waveform.
      2. Subtle Indoor Gymnasium Diffuse Room Decay (0.02..target_duration_s):
         Sparse velvet-noise reflection sequence (smooth frequency-dependent air absorption
         where HF damps faster than low-mids, just like a real wood-floor sports gym)
         convolved via FFT with the real CC0 core impact!
      3. Micro-level Ball-Flight Laminar Air Dissipation:
         Looped/tiled real CC0 `air_stem` texture filtered and exponentially damped from
         -46 dB down to -76 dB so natural acoustic air floor continues smoothly to final fade.
    """
    total_n = int(round(target_duration_s * SR))
    rng = np.random.default_rng(7000 + variant_idx * 37 + sum(ord(c) for c in category))
    t = np.arange(total_n, dtype=np.float64) / float(SR)

    # Normalize excitation copy for predictable tail energy scaling
    exc_pk = float(np.max(np.abs(core_impact)) + 1e-12)
    exc = core_impact / exc_pk
    exc_padded = np.zeros(total_n, dtype=np.float64)
    exc_padded[: min(total_n, len(exc))] = exc[: min(total_n, len(exc))]

    # 1. Physical Modal Resonance (volleyball internal cavity + court floor/net sympathy)
    modal_sum = np.zeros(total_n, dtype=np.float64)
    for (f_mode, r_pole, m_gain_db) in tail_cfg["modes"]:
        # 2nd-order damped resonator poles at r_pole * exp(+/- j w0)
        w0 = 2.0 * math.pi * f_mode / SR
        a1 = -2.0 * r_pole * math.cos(w0)
        a2 = r_pole * r_pole
        # Normalize resonator peak gain so m_gain_db is true relative modal amplitude
        norm_b = (1.0 - r_pole) * math.sqrt(1.0 + r_pole * r_pole - 2.0 * r_pole * math.cos(2.0 * w0) + 1e-12)
        b_m = np.array([norm_b, 0.0, -norm_b * 0.5], dtype=np.float64)
        a_m = np.array([1.0, a1, a2], dtype=np.float64)
        res = signal.lfilter(b_m, a_m, exc_padded)
        modal_sum += res * db_to_lin(m_gain_db)

    # 2. Subtle Indoor Gymnasium Diffuse IR convolved with the actual CC0 core impact
    # Pre-delay keeps the initial 0..predelay_ms transient 100% dry & razor-sharp!
    predelay_s = tail_cfg["predelay_ms"] * 1e-3
    rt60_low = tail_cfg["rt60_s"]
    rt60_high = tail_cfg["rt60_s"] * 0.52

    ir_len = total_n
    ir = np.zeros(ir_len, dtype=np.float64)
    # Velvet-noise sparse reflection pulses (~1400 pulses/sec -> smooth flutter-free diffuse field)
    grid = max(8, int(SR / 1450))
    start_p = int(round(predelay_s * SR))
    for g_start in range(start_p, ir_len - grid, grid):
        pos = g_start + int(rng.integers(0, grid))
        sign = 1.0 if rng.random() >= 0.5 else -1.0
        ir[pos] = sign

    # Split velvet IR into warm gym body (<900 Hz) and air sheen (>900 Hz) with natural faster HF air absorption
    ir_low = butter_lp(ir, 900.0, order=2) * np.exp(-6.9078 * np.maximum(0.0, t - predelay_s) / rt60_low)
    ir_high = butter_hp(ir, 900.0, order=2) * np.exp(-6.9078 * np.maximum(0.0, t - predelay_s) / rt60_high)
    ir_combined = butter_hp(ir_low + ir_high * 0.55, tail_cfg["tail_hp_hz"], order=2)
    ir_combined = butter_lp(ir_combined, tail_cfg["tail_lp_hz"], order=2)

    # Smooth 12 ms attack build on the diffuse reflection field so there is zero slapback echo step
    build_n = int(0.012 * SR)
    if start_p + build_n < ir_len:
        ir_combined[start_p : start_p + build_n] *= np.linspace(0.0, 1.0, build_n)

    diffuse = signal.fftconvolve(exc, ir_combined)[:total_n]
    diff_pk = float(np.max(np.abs(diffuse)) + 1e-12)
    diffuse = (diffuse / diff_pk) * db_to_lin(tail_cfg["diffuse_level_db"])

    # 3. Ultra-subtle continuous CC0 air-motion dissipation floor (prevents dead digital zeros in 2.0..3.4s)
    # Constructed by overlapping Hann-windowed grains from the verified CC0 `air_stem`!
    air_bed = np.zeros(total_n, dtype=np.float64)
    grain = air_stem.copy()
    if len(grain) > int(0.04 * SR):
        g_win = np.hanning(len(grain))
        grain_w = grain * g_win
        hop = max(int(0.018 * SR), len(grain) // 3)
        cursor = int(0.015 * SR)
        step_i = 0
        while cursor < total_n:
            # Alternate slight pitch/polarity per grain so there is zero periodic loop artifact
            g_cur = grain_w if (step_i % 2 == 0) else -grain_w[::-1]
            end_c = min(total_n, cursor + len(g_cur))
            air_bed[cursor:end_c] += g_cur[: end_c - cursor]
            cursor += hop
            step_i += 1
    air_bed = butter_hp(air_bed, tail_cfg["tail_hp_hz"], order=2)
    air_bed = butter_lp(air_bed, min(3200.0, tail_cfg["tail_lp_hz"]), order=2)
    air_pk = float(np.max(np.abs(air_bed)) + 1e-12)
    # Exponential decay from air_level_db down by ~27 dB across target_duration_s (subtle yet > -82 dBFS at 2.9s!)
    air_env = np.exp(-3.05 * t / target_duration_s)
    air_env[: int(0.015 * SR)] *= np.linspace(0.0, 1.0, int(0.015 * SR))
    air_bed = (air_bed / air_pk) * db_to_lin(tail_cfg["air_level_db"]) * air_env

    tail_total = modal_sum + diffuse + air_bed

    # Combine dry core impact (at full 0 dB reference) + subtle Layer D physical tail
    out = exc_padded + tail_total

    # Smooth 95 ms cosine fade-out at the very end of the >= 3.00s clip so end sample == 0.000000
    end_fade_n = int(0.095 * SR)
    out[-end_fade_n:] *= 0.5 * (1.0 + np.cos(np.pi * np.arange(end_fade_n) / float(end_fade_n)))
    return out


def finalize_3s_master(
    x: np.ndarray,
    target_duration_s: float,
    target_peak_dbfs: float,
    soft_sat_drive: float = 1.0,
) -> np.ndarray:
    """
    Finalize >= 3.00s master:
      - Trim any leading silence before the onset while guaranteeing final length >= target_duration_s.
      - Apply gentle soft-knee cohesion only to peak region (leaving quiet tail linear & un-boosted!).
      - Scale to exact target_peak_dbfs.
    """
    y = x - float(np.mean(x[: int(0.5 * SR)]))
    pk = float(np.max(np.abs(y)) + 1e-12)
    y = y / pk

    if soft_sat_drive > 1.01:
        # Soft-knee tanh is virtually linear (slope ~ drive) for small signals (< -30 dB),
        # gently rounding only the top transient/body peaks without distorting the quiet tail!
        y = np.tanh(y * soft_sat_drive) / math.tanh(soft_sat_drive)

    # Trim leading silence up to -46 dB of peak (keeping 0.30 ms pre-onset guard)
    pk2 = float(np.max(np.abs(y)) + 1e-12)
    above_lead = np.where(np.abs(y[: int(0.15 * SR)]) >= pk2 * 0.005)[0]
    if len(above_lead) > 0:
        s0 = max(0, int(above_lead[0]) - int(0.00030 * SR))
        if s0 > 0:
            y = y[s0:]

    req_n = int(math.ceil(target_duration_s * SR))
    assert req_n >= int(MIN_DURATION_SECONDS * SR), "Target duration below 3.00s!"
    if len(y) > req_n:
        y = y[:req_n].copy()

    # Ensure clean micro fade-in (6 samples) and smooth 80 ms cosine tail end
    y[:6] *= np.linspace(0.0, 1.0, 6)
    end_fade = int(0.080 * SR)
    y[-end_fade:] *= 0.5 * (1.0 + np.cos(np.pi * np.arange(end_fade) / float(end_fade)))
    y[0] = 0.0
    y[-1] = 0.0

    final_pk = float(np.max(np.abs(y)) + 1e-12)
    target_lin = min(0.975, db_to_lin(target_peak_dbfs))
    y = (y / final_pk) * target_lin

    actual_dur = len(y) / float(SR)
    assert actual_dur >= MIN_DURATION_SECONDS, f"Rendered clip {actual_dur:.4f}s < 3.00s!"
    return y.astype(np.float32)


def build_recipes() -> List[Dict]:
    recipes = []

    # =========================================================================
    # CATEGORY A — SPIKE LIGHT (Feint / Tip / Deceptive Soft Contact, >= 3.00s)
    # =========================================================================
    light_specs = [
        # (idx, c_stem, c_st, cg, b_stem, b_st, bg, boff, hp, lp, eqf, eqg, asoft, trdb, tau, maxm, dur_s, pkdb, desc)
        (1, "PALM_LIGHT_1",  0.0,  0.0, "VBALL_BAL_2",   0.5, -5.5, 1.2, 195, 5600,  880,  2.0, 0.4,  0.0, 22.0,  88, 3.08, -6.0, "Reference-balanced soft open-palm feint contact"),
        (2, "PALM_LIGHT_2",  0.8,  0.0, "VBALL_BAL_2",   1.2, -6.5, 0.8, 210, 6500, 1450,  2.5, 0.0,  1.8, 19.0,  80, 3.05, -5.5, "Sharper finger-tip transient (+1.8 dB 3ms onset, +0.8 st)"),
        (3, "PALM_LIGHT_3", -1.2,  0.0, "VBALL_FULL_1", -0.5, -5.0, 2.0, 175, 4400,  720,  2.2, 1.6, -1.2, 26.0,  98, 3.18, -6.6, "Softer/rounder cushioned palm roll (1.6 ms softened onset, 4.4 kHz LP)"),
        (4, "VBALL_BAL_2",  -0.6,  0.0, "VBALL_THUMP_2", 1.5, -7.5, 1.5, 165, 5000,  540,  2.8, 0.6,  0.0, 28.0, 106, 3.22, -5.8, "Slightly fuller hollow rubber body (+2.8 dB @ 540 Hz, still bass-light)"),
        (5, "PALM_LIGHT_2",  1.6,  0.0, "TIP_TAP",       0.5, -7.0, 0.5, 230, 7400, 1950,  3.0, 0.0,  1.2, 18.0,  76, 3.06, -5.6, "Brighter deceptive knuckle/finger tap (+3.0 dB @ 1.95 kHz, +1.6 st)"),
        (6, "PALM_LIGHT_3",  0.9,  0.0, "VBALL_BAL_2",   1.4, -5.8, 0.8, 210, 5800, 1050,  1.8, 0.2,  0.5, 18.5,  82, 3.04, -6.3, "Driest initial contact decay (18.5 ms core tau into -37 dB light air tail)"),
        (7, "TIP_TAP",      -1.8, -1.5, "PALM_LIGHT_3",  0.0,  0.0, 1.0, 190, 5200, 1180,  2.4, 0.5,  0.6, 21.0,  86, 3.12, -6.1, "Alternate hollow tap contact texture (pitched TIP_TAP + PALM_LIGHT_3)"),
        (8, "VBALL_SHARP_3",-1.5, -2.0, "PALM_LIGHT_1", -0.8, -1.0, 1.8, 185, 5400,  940,  1.8, 0.8,  0.0, 24.0,  94, 3.16, -5.9, "Dual-palm layered feint with +1.8 ms micro-staggered contact"),
    ]
    for s in light_specs:
        idx, cs, c_st, cg, bs, b_st, bg, boff, hp, lp, eqf, eqg, asoft, trdb, tau, maxm, durs, pkdb, desc = s
        # Pre-render extra margin so post-trim length hits exact durs >= 3.04s
        recipes.append({
            "category": "Spike_Light",
            "variant_idx": idx,
            "filename": f"Spike_Light_{idx:02d}.wav",
            "layers": [
                {"stem": cs, "semitones": c_st, "gain_db": cg, "offset_ms": 0.0, "hp_hz": hp, "lp_hz": lp, "max_ms": maxm},
                {"stem": bs, "semitones": b_st, "gain_db": bg, "offset_ms": boff, "hp_hz": hp, "lp_hz": lp - 800, "max_ms": maxm},
            ],
            "air_tail_stem": "SWISH_FAST_4",
            "tail_cfg": {
                "predelay_ms": 18.0 + idx * 1.2,
                "rt60_s": 2.95 + (idx % 3) * 0.12,
                "diffuse_level_db": -35.5 - (1.5 if idx == 6 else 0.0),
                "air_level_db": -40.5,
                "tail_hp_hz": 270.0,
                "tail_lp_hz": 3600.0,
                "modes": [
                    (465.0 + idx * 9.0, 0.99935, -33.0),
                    (740.0 + idx * 11.0, 0.99920, -35.0),
                ],
            },
            "master_hp_hz": hp,
            "master_lp_hz": lp,
            "eq_bands": [(eqf, eqg, 1.15), (120.0, -5.0, 0.9)],
            "high_shelf_db": -1.5 if idx == 3 else (1.5 if idx == 5 else 0.0),
            "attack_soften_ms": asoft,
            "transient_boost_db": trdb,
            "transient_win_ms": 3.0,
            "decay_tau_ms": tau,
            "max_len_ms": maxm,
            "target_duration_s": durs,
            "target_peak_dbfs": pkdb,
            "soft_sat": 1.0,
            "base_sources": f"{cs} + {bs} + SWISH_FAST_4 (Layer D subtle air)",
            "attack_note": f"{'Softened +' + str(asoft) + ' ms' if asoft > 0 else '0.3 ms crisp onset'}; transient {trdb:+.1f} dB",
            "pitch_eq_note": f"Pitch {c_st:+.1f}/{b_st:+.1f} st; HP {hp} Hz; {eqg:+.1f} dB @ {eqf} Hz; -5.0 dB @ 120 Hz",
            "body_note": f"{bs} @ {bg:+.1f} dB (+{boff:.1f} ms), bass-trimmed feint body",
            "decay_note": f"Core tau {tau:.1f} ms -> -35.5 dB HP270Hz light shell/court air decay",
            "duration_note": f"{durs:.2f} s (short {maxm} ms feint + {durs - maxm/1000.0:.2f} s subtle feather-light court air tail)",
            "variation_note": desc,
        })

    # =========================================================================
    # CATEGORY B — SPIKE MEDIUM (Standard Controlled Spike, >= 3.00s)
    # =========================================================================
    med_specs = [
        (1, "VBALL_BAL_2",   0.0, "VBALL_THUMP_1",  0.0, -4.5, 1.5, None,           -99, 85,  210,  2.2, 1050,  1.8, 0.0,  0.8, 38.0, 142, 3.16, -2.8, "Reference-balanced controlled spike anchored to 900-1350 Hz baseline"),
        (2, "VBALL_SHARP_3",-0.4, "VBALL_THUMP_1",  0.4, -5.0, 1.0, None,           -99, 90,  220,  1.8, 2200,  2.6, 0.0,  2.4, 34.0, 132, 3.12, -2.4, "Sharper palm transient (+2.4 dB 3.5ms front, VBALL_SHARP_3 contact)"),
        (3, "VBALL_FULL_1", -0.8, "PALM_LIGHT_3",  -0.5, -3.5, 1.8, None,           -99, 80,  195,  2.4, 2800, -2.2, 0.9, -0.8, 42.0, 152, 3.26, -3.2, "Rounder open-palm contact (+0.9 ms onset curve, -2.2 dB @ 2.8 kHz)"),
        (4, "VBALL_BAL_2",  -0.5, "CUP_THUD",      -0.4, -2.2, 1.2, None,           -99, 75,  185,  3.6,  850,  1.5, 0.2,  0.5, 44.0, 158, 3.30, -2.6, "More mid-low volleyball body (CUP_THUD -2.2 dB, +3.6 dB @ 185 Hz)"),
        (5, "VBALL_BAL_2",   1.2, "PALM_LIGHT_2",   0.8, -3.2, 0.6, None,           -99, 95,  230,  1.2, 2650,  3.2, 0.0,  1.5, 35.0, 134, 3.14, -2.5, "Brighter upper-mid slap (+1.2 st, +3.2 dB @ 2.65 kHz)"),
        (6, "VBALL_BAL_2",   0.5, "VBALL_THUMP_2",  0.8, -5.0, 1.0, None,           -99, 95,  215,  2.0, 1200,  2.0, 0.0,  1.0, 25.0, 108, 3.08, -2.9, "Drier initial contact decay (core tau shortened to 25 ms into recessed -34 dB tail)"),
        (7, "PALM_LIGHT_1",  0.2, "VBALL_FULL_1",   0.3, -1.2, 1.4, None,           -99, 85,  205,  2.4, 1450,  2.4, 0.0,  1.2, 37.0, 140, 3.20, -2.7, "Alternate palm-first contact texture (PALM_LIGHT_1 leading VBALL_FULL_1)"),
        (8, "VBALL_FULL_1",  0.4, "VBALL_THUMP_2", -0.3, -3.8, 1.6, "SWISH_FAST_4", -15.5, 82, 200, 2.5, 1650,  2.0, 0.0,  1.4, 39.0, 148, 3.24, -2.5, "Alternate 3-layer blend with subtle -15.5 dB arm-swing air layer"),
    ]
    for s in med_specs:
        idx, cs, cst, bs, bst, bg, boff, ws, wg, hp, f1, g1, f2, g2, asoft, trdb, tau, maxm, durs, pkdb, desc = s
        layers = [
            {"stem": cs, "semitones": cst, "gain_db": 0.0, "offset_ms": 3.5 if ws else 0.0, "hp_hz": hp, "lp_hz": 12000, "max_ms": maxm},
            {"stem": bs, "semitones": bst, "gain_db": bg,  "offset_ms": (3.5 if ws else 0.0) + boff, "hp_hz": hp, "lp_hz": 4500, "max_ms": maxm},
        ]
        src_str = f"{cs} + {bs}" + (f" + {ws}" if ws else "") + " + SWISH_FAST_4 (Layer D court air)"
        if ws:
            layers.append({"stem": ws, "semitones": 2.0, "gain_db": wg, "offset_ms": 0.0, "hp_hz": 280, "lp_hz": 6500, "max_ms": 48})
        recipes.append({
            "category": "Spike_Medium",
            "variant_idx": idx,
            "filename": f"Spike_Medium_{idx:02d}.wav",
            "layers": layers,
            "air_tail_stem": "SWISH_FAST_4",
            "tail_cfg": {
                "predelay_ms": 20.0 + idx * 1.1,
                "rt60_s": 3.15 + (idx % 3) * 0.14,
                "diffuse_level_db": -31.5 - (2.2 if idx == 6 else 0.0),
                "air_level_db": -42.5,
                "tail_hp_hz": 165.0,
                "tail_lp_hz": 4200.0,
                "modes": [
                    (238.0 + idx * 5.0, 0.99945, -30.0),
                    (490.0 + idx * 8.0, 0.99935, -32.0),
                ],
            },
            "master_hp_hz": hp,
            "master_lp_hz": 13500,
            "eq_bands": [(f1, g1, 1.05), (f2, g2, 1.15)],
            "high_shelf_db": 1.2 if idx == 5 else 0.0,
            "attack_soften_ms": asoft,
            "transient_boost_db": trdb,
            "transient_win_ms": 3.5,
            "decay_tau_ms": tau,
            "max_len_ms": maxm,
            "target_duration_s": durs,
            "target_peak_dbfs": pkdb,
            "soft_sat": 1.12,
            "base_sources": src_str,
            "attack_note": f"{'Lead air 3.5 ms + ' if ws else ''}{'softened ' + str(asoft) + ' ms' if asoft > 0 else '0.3 ms palm attack'}; transient {trdb:+.1f} dB",
            "pitch_eq_note": f"Pitch {cst:+.1f}/{bst:+.1f} st; HP {hp} Hz; {g1:+.1f} dB @ {f1} Hz, {g2:+.1f} dB @ {f2} Hz",
            "body_note": f"{bs} @ {bg:+.1f} dB (+{boff:.1f} ms){'; whoosh ' + str(wg) + ' dB' if ws else ''}",
            "decay_note": f"Core tau {tau:.0f} ms -> -31.5 dB controlled bladder/court decay",
            "duration_note": f"{durs:.2f} s ({maxm} ms core strike + {durs - maxm/1000.0:.2f} s controlled bladder & gym tail)",
            "variation_note": desc,
        })

    # =========================================================================
    # CATEGORY C — SPIKE STRONG (Heavy Power Spike, >= 3.00s)
    # =========================================================================
    strong_specs = [
        (1, "VBALL_FULL_1",  -0.3, "VBALL_THUMP_1", -0.3, -2.5, "PUNCH_HEAVY", -0.8, -5.0, "SWISH_DEEP_6", -13.0, 140, 3.4, 2150,  3.2, 2.4, 58.0, 190, 3.34, -0.9, 1.24, "Reference-balanced heavy power spike with dense 140 Hz weight & leather slap"),
        (2, "SLAP_CRACK_1",  -0.3, "VBALL_FULL_1",  -0.5, -1.5, "PUNCH_HEAVY", -0.6, -4.8, "SWISH_FAST_4", -13.5, 145, 3.2, 2450,  3.5, 3.2, 54.0, 180, 3.28, -0.7, 1.26, "Sharper heavy leather crack (+3.2 dB transient, SLAP_CRACK_1 + PUNCH_HEAVY)"),
        (3, "VBALL_FULL_1",  -1.0, "CUP_THUD",      -0.8, -1.8, "VBALL_THUMP_2",-0.8,-3.2, "SWISH_DEEP_6", -14.0, 125, 3.8, 1750,  2.0, 1.4, 64.0, 205, 3.42, -1.2, 1.22, "Deeper cushioned heavy thud (-1.0 st, +3.8 dB @ 125 Hz, warm palm body)"),
        (4, "VBALL_FULL_1",  -0.6, "PUNCH_HEAVY",   -1.0, -2.4, "VBALL_THUMP_1",-1.0,-2.8, "SWISH_DEEP_6", -12.5, 120, 4.4, 1950,  2.8, 2.0, 68.0, 215, 3.48, -0.6, 1.28, "Maximum chest-thump physical mass (PUNCH_HEAVY -2.4 dB + +4.4 dB @ 120 Hz)"),
        (5, "VBALL_SHARP_3", -0.2, "VBALL_THUMP_1",  0.0, -2.2, "CUP_THUD",    -0.4, -3.2, "SWISH_FAST_4", -13.0, 150, 3.2, 2750,  3.6, 2.6, 52.0, 178, 3.26, -0.8, 1.24, "Brighter aggressive power slam (+3.6 dB @ 2.75 kHz over 150 Hz low body)"),
        (6, "VBALL_FULL_1",  -0.2, "PUNCH_HEAVY",   -0.4, -3.5, "VBALL_THUMP_2",-0.3,-3.8, "SWISH_FAST_4", -14.5, 142, 3.4, 2050,  2.8, 2.4, 44.0, 154, 3.18, -1.0, 1.25, "Tighter initial punch decay (core tau shortened to 44 ms into warm low-mid tail)"),
        (7, "CUP_THUD",      -0.4, "VBALL_SHARP_3", -0.3, -1.2, "VBALL_THUMP_1",-1.0,-2.6, "WHIP_AIR_SNAP",-13.5, 132, 3.6, 2250,  3.0, 2.4, 60.0, 196, 3.36, -0.9, 1.24, "Cupped-palm heavy impact texture (CUP_THUD + VBALL_SHARP_3 + WHIP_AIR_SNAP)"),
        (8, "VBALL_SHARP_3", -0.8, "PUNCH_HEAVY",   -0.8, -3.0, "CUP_THUD",    -0.6, -2.8, "SWISH_DEEP_6", -12.0, 130, 3.8, 2300,  3.2, 2.8, 62.0, 200, 3.40, -0.7, 1.26, "Full 4-layer tournament power smash (+3.8 dB @ 130 Hz, +3.2 dB @ 2.3 kHz)"),
    ]
    for s in strong_specs:
        idx, cs, cst, b1, b1st, b1g, b2, b2st, b2g, ws, wg, lf, ldb, mf, mdb, trdb, tau, maxm, durs, pkdb, sat, desc = s
        lead_ms = 5.0
        layers = [
            {"stem": ws, "semitones": 1.2,  "gain_db": wg,  "offset_ms": 0.0,           "hp_hz": 200, "lp_hz": 6500,  "max_ms": 58},
            {"stem": cs, "semitones": cst,  "gain_db": 0.0, "offset_ms": lead_ms,       "hp_hz": 55,  "lp_hz": 14500, "max_ms": maxm},
            {"stem": b1, "semitones": b1st, "gain_db": b1g, "offset_ms": lead_ms + 1.0, "hp_hz": 45,  "lp_hz": 3200,  "max_ms": maxm},
            {"stem": b2, "semitones": b2st, "gain_db": b2g, "offset_ms": lead_ms + 2.2, "hp_hz": 42,  "lp_hz": 600,   "max_ms": maxm},
        ]
        recipes.append({
            "category": "Spike_Strong",
            "variant_idx": idx,
            "filename": f"Spike_Strong_{idx:02d}.wav",
            "layers": layers,
            "air_tail_stem": "SWISH_DEEP_6",
            "tail_cfg": {
                "predelay_ms": 22.0 + idx * 1.2,
                "rt60_s": 3.40 + (idx % 3) * 0.15,
                "diffuse_level_db": -27.5 - (1.8 if idx == 6 else 0.0),
                "air_level_db": -39.5,
                "tail_hp_hz": 72.0,
                "tail_lp_hz": 3400.0,
                "modes": [
                    (118.0 + idx * 4.0, 0.99958, -26.5),
                    (226.0 + idx * 6.0, 0.99950, -27.5),
                    (455.0 + idx * 9.0, 0.99935, -31.0),
                ],
            },
            "master_hp_hz": 42,
            "master_lp_hz": 14500,
            "eq_bands": [(lf, ldb, 0.95), (mf, mdb, 1.10)],
            "high_shelf_db": 1.6,
            "attack_soften_ms": 0.3 if idx == 3 else 0.0,
            "transient_boost_db": trdb,
            "transient_win_ms": 4.2,
            "decay_tau_ms": tau,
            "max_len_ms": maxm,
            "target_duration_s": durs,
            "target_peak_dbfs": pkdb,
            "soft_sat": sat,
            "base_sources": f"{cs} + {b1} + {b2} + {ws}",
            "attack_note": f"5.0 ms controlled swing lead into +0.0 ms strike; transient {trdb:+.1f} dB",
            "pitch_eq_note": f"Pitch {cst:+.1f}/{b1st:+.1f}/{b2st:+.1f} st; {ldb:+.1f} dB @ {lf} Hz; {mdb:+.1f} dB @ {mf} Hz; +1.6 dB shelf",
            "body_note": f"Heavy dual body ({b1} {b1g:+.1f} dB + {b2} LP600Hz {b2g:+.1f} dB), tanh sat {sat:.2f}x",
            "decay_note": f"Core tau {tau:.0f} ms -> fuller -27.5 dB 118/226 Hz gym & bladder resonance",
            "duration_note": f"{durs:.2f} s ({maxm} ms heavy punch + {durs - maxm/1000.0:.2f} s fuller low-mid court & shell resonance)",
            "variation_note": desc,
        })

    # =========================================================================
    # CATEGORY D — SPIKE (Fast, Razor-Sharp, Clean Lightning Strike, >= 3.00s)
    # 30-38 ms Haas pre-delay gap + steep -36.5 dB recessed high-passed tail keeps
    # the initial sub-ms strike 100% razor-sharp & completely un-smeared!
    # =========================================================================
    fast_specs = [
        (1, "SLAP_CRACK_1",  0.8, "VBALL_SHARP_3", 1.2, -1.5, "VBALL_BAL_2",  1.0, -5.5, "WHIP_AIR_SNAP", -9.5, 4.0, 155, 3800, 3.6, 2.8, 3.8, 20.0,  94, 3.10, -1.2, "Reference-balanced lightning-fast spike (sub-ms snap, tight 20ms core)"),
        (2, "CLAP_SNAP",     1.2, "SLAP_CRACK_1",  1.5, -1.0, "VBALL_SHARP_3",1.4, -4.5, "WHIP_AIR_SNAP", -9.0, 3.0, 175, 4400, 4.2, 3.4, 4.6, 17.5,  84, 3.06, -0.9, "Maximum razor-sharp transient (+4.6 dB 2.4ms crack, CLAP_SNAP + SLAP_CRACK_1)"),
        (3, "VBALL_SHARP_3", 0.6, "PALM_LIGHT_2",  1.0, -1.8, "VBALL_BAL_2",  0.5, -4.2, "SWISH_FAST_4", -11.5, 4.5, 140, 3100, 2.8, 1.8, 3.0, 23.0, 102, 3.16, -1.6, "Clean slightly rounder fast strike (VBALL_SHARP_3 lead, smooth 3.1 kHz snap)"),
        (4, "SLAP_CRACK_1",  0.4, "VBALL_SHARP_3", 0.6, -1.2, "CUP_THUD",     1.2, -4.0, "WHIP_AIR_SNAP",-10.0, 4.0, 130, 3500, 3.2, 2.2, 3.6, 24.0, 106, 3.20, -1.1, "Tight mid-punch fast spike (CUP_THUD -4.0 dB tight body, HP 130 Hz)"),
        (5, "CLAP_SNAP",     1.8, "WHIP_AIR_SNAP", 1.6, -1.2, "VBALL_SHARP_3",1.8, -4.0, None,            -99,  0.0, 190, 5200, 4.5, 3.8, 4.2, 18.0,  82, 3.08, -1.0, "Zero-pre-lead instant bright crack (+1.8 st, +4.5 dB @ 5.2 kHz, +3.8 dB shelf)"),
        (6, "SLAP_CRACK_1",  1.2, "CLAP_SNAP",     0.8, -2.0, "VBALL_BAL_2",  1.5, -6.5, "WHIP_AIR_SNAP",-10.5, 2.8, 180, 4100, 3.5, 2.6, 4.0, 13.5,  72, 3.04, -1.4, "Ultra-dry initial snap (13.5 ms core tau + 36 ms dry gap before -38 dB air wake)"),
        (7, "WHIP_AIR_SNAP", 1.0, "PALM_LIGHT_2",  1.4, -1.0, "VBALL_SHARP_3",0.8, -3.2, None,            -99,  0.0, 160, 3600, 3.8, 2.5, 3.8, 19.5,  90, 3.12, -1.3, "Whip-leather palm contact texture (WHIP_AIR_SNAP primary + PALM_LIGHT_2)"),
        (8, "SLAP_CRACK_1",  1.0, "TIP_TAP",       1.5, -4.5, "VBALL_SHARP_3",1.0, -2.5, "SWISH_FAST_4", -10.5, 4.5, 165, 4600, 3.9, 3.0, 4.1, 21.0,  96, 3.18, -1.1, "4-stem precision velocity strike (SLAP_CRACK_1 + TIP_TAP + VBALL_SHARP_3 + SWISH)"),
    ]
    for s in fast_specs:
        idx, c1, c1st, c2, c2st, c2g, bs, bst, bg, ws, wg, pre_ms, hp, hff, hfdb, hsdb, trdb, tau, maxm, durs, pkdb, desc = s
        layers = []
        src_list = [c1, c2, bs]
        if ws and pre_ms > 0.0:
            layers.append({"stem": ws, "semitones": 3.0, "gain_db": wg, "offset_ms": 0.0, "hp_hz": 450, "lp_hz": 11000, "max_ms": 32})
            src_list.append(ws)
        elif not ws:
            src_list.append("SWISH_FAST_4 (Layer D laminar wake)")
        layers.extend([
            {"stem": c1, "semitones": c1st, "gain_db": 0.0, "offset_ms": pre_ms,       "hp_hz": hp, "lp_hz": 18000, "max_ms": 42 if c1 == "CLAP_SNAP" else maxm},
            {"stem": c2, "semitones": c2st, "gain_db": c2g, "offset_ms": pre_ms + 0.4, "hp_hz": hp, "lp_hz": 16000, "max_ms": maxm},
            {"stem": bs, "semitones": bst,  "gain_db": bg,  "offset_ms": pre_ms + 0.8, "hp_hz": hp, "lp_hz": 6000,  "max_ms": maxm},
        ])
        recipes.append({
            "category": "Spike",
            "variant_idx": idx,
            "filename": f"Spike_{idx:02d}.wav",
            "layers": layers,
            "air_tail_stem": "SWISH_FAST_4",
            "tail_cfg": {
                "predelay_ms": 30.0 + idx * 1.2,
                "rt60_s": 2.90 + (idx % 3) * 0.12,
                "diffuse_level_db": -36.5 - (1.8 if idx == 6 else 0.0),
                "air_level_db": -43.5,
                "tail_hp_hz": 340.0,
                "tail_lp_hz": 5800.0,
                "modes": [
                    (580.0 + idx * 12.0, 0.99925, -35.0),
                    (1180.0 + idx * 18.0, 0.99910, -37.0),
                ],
            },
            "master_hp_hz": hp,
            "master_lp_hz": 18000,
            "eq_bands": [(hff, hfdb, 1.1), (160.0, -3.5, 1.0)],
            "high_shelf_db": hsdb,
            "attack_soften_ms": 0.0,
            "transient_boost_db": trdb,
            "transient_win_ms": 2.4,
            "decay_tau_ms": tau,
            "max_len_ms": maxm,
            "target_duration_s": durs,
            "target_peak_dbfs": pkdb,
            "soft_sat": 1.08,
            "base_sources": " + ".join(src_list),
            "attack_note": f"{f'{pre_ms:.1f} ms micro-whoosh -> ' if pre_ms > 0 else '0.0 ms immediate '}sub-ms crack; transient {trdb:+.1f} dB",
            "pitch_eq_note": f"Pitch {c1st:+.1f}/{c2st:+.1f} st; HP {hp} Hz; {hfdb:+.1f} dB @ {hff} Hz; shelf {hsdb:+.1f} dB; -3.5 dB @ 160 Hz",
            "body_note": f"Lean tight body ({bs} {bg:+.1f} dB), zero sub-bass bloat",
            "decay_note": f"Dry {tau:.1f} ms core + 31 ms Haas gap -> -36.5 dB un-smeared air wake",
            "duration_note": f"{durs:.2f} s ({maxm} ms razor-dry snap + {durs - maxm/1000.0:.2f} s recessed laminar court air tail)",
            "variation_note": desc,
        })

    # =========================================================================
    # PHASE 8 — BALL_GROUND (Separate Volleyball-Floor Collision Family, >= 3.00s)
    # =========================================================================
    ground_specs = [
        (1, "COURT_BOUNCE_1",  0.2, "VBALL_FULL_1",  -1.0, -4.5,  0.0, -99, 115, 3.2, 620, 2.4, 5200, 1.4, 48.0, 175, 3.22, -2.2, "Balanced hardwood court volleyball landing (115 Hz floor + 620 Hz rubber ring)"),
        (2, "BALL_BOUNCE_3",   0.5, "COURT_BOUNCE_1", 0.4, -2.0,  0.0, -99,  98, 4.4, 540, 2.0, 5600, 2.2, 56.0, 195, 3.36, -1.2, "Hard spike floor slam (BALL_BOUNCE_3 deep 98 Hz floor compression + court slap)"),
        (3, "BALL_BOUNCE_3",  -0.4, "VBALL_THUMP_1", -0.5, -2.5, 74.0,-11.5, 92, 4.8, 510, 1.8, 4800, 1.8, 60.0, 225, 3.44, -1.0, "Heavy spike floor impact with natural +74 ms secondary rubber micro-rebound"),
        (4, "COURT_BOUNCE_1",  0.8, "BALL_BOUNCE_2",  0.6, -2.5,  0.0, -99, 130, 2.6, 690, 2.8, 5800, 1.5, 42.0, 160, 3.20, -2.8, "Crisp indoor court mid-velocity landing (+4.3 dB @ 690 Hz hollow shell)"),
        (5, "BALL_BOUNCE_2",   1.0, "VBALL_BAL_2",   -0.8, -5.0,  0.0, -99, 140, 2.2, 760, 3.0, 6200, 1.6, 36.0, 142, 3.15, -3.2, "Brighter hollow rubber bounce (+1.0 st, +4.5 dB @ 760 Hz)"),
        (6, "BALL_BOUNCE_2",   0.4, "VBALL_THUMP_2",  0.5, -4.0,  0.0, -99, 135, 2.0, 640, 1.8, 4600, 1.0, 27.0, 118, 3.08, -3.8, "Dry single rally bounce (tight 27 ms core into subtle sub-floor decay)"),
        (7, "BALL_BOUNCE_2",   1.6, "COURT_BOUNCE_1", 1.4, -4.0,  0.0, -99, 160, 1.2, 720, 2.2, 4400, 0.6, 24.0, 108, 3.06, -5.2, "Light secondary post-impact bounce (-5.2 dBFS peak, gentle court ring)"),
        (8, "COURT_BOUNCE_1",  0.6, "BALL_BOUNCE_2",  1.2, -3.5, 68.0, -9.5, 125, 2.8, 660, 2.4, 5000, 1.2, 44.0, 210, 3.38, -2.5, "Natural double-rebound court roll (+68 ms secondary bounce @ -9.5 dB)"),
    ]
    for s in ground_specs:
        idx, g1, g1st, rs, rst, rg, rdel, rgain, lf, ldb, rf, rdb, lp, trdb, tau, maxm, durs, pkdb, desc = s
        layers = [
            {"stem": g1, "semitones": g1st, "gain_db": 0.0, "offset_ms": 0.0, "hp_hz": 45, "lp_hz": lp + 1800, "max_ms": maxm},
            {"stem": rs, "semitones": rst,  "gain_db": rg + 1.5, "offset_ms": 1.0, "hp_hz": 85, "lp_hz": 2400, "max_ms": maxm},
        ]
        if rdel > 0.0:
            layers.append({"stem": g1, "semitones": g1st + 1.8, "gain_db": rgain, "offset_ms": rdel, "hp_hz": 90, "lp_hz": 3600, "max_ms": 95})
        recipes.append({
            "category": "Ball_Ground",
            "variant_idx": idx,
            "filename": f"Ball_Ground_{idx:02d}.wav",
            "layers": layers,
            "air_tail_stem": "SWISH_DEEP_6",
            "tail_cfg": {
                "predelay_ms": 16.0 + idx * 1.1,
                "rt60_s": 3.25 + (idx % 3) * 0.14,
                "diffuse_level_db": -29.5 if idx in (2, 3) else (-34.5 if idx in (6, 7) else -31.5),
                "air_level_db": -42.0,
                "tail_hp_hz": 68.0,
                "tail_lp_hz": 2800.0,
                "modes": [
                    (112.0 + idx * 4.0, 0.99955, -28.0),
                    (595.0 + idx * 14.0, 0.99942, -29.5),
                ],
            },
            "master_hp_hz": 45,
            "master_lp_hz": lp + 1800,
            "eq_bands": [(lf, ldb - 0.8, 1.0), (rf, rdb + 1.5, 1.25)],
            "high_shelf_db": 0.0,
            "attack_soften_ms": 0.5 if idx == 7 else 0.0,
            "transient_boost_db": trdb,
            "transient_win_ms": 3.5,
            "decay_tau_ms": tau,
            "max_len_ms": maxm,
            "target_duration_s": durs,
            "target_peak_dbfs": pkdb,
            "soft_sat": 1.18 if idx in (2, 3) else 1.05,
            "base_sources": f"{g1} + {rs} (LP 2.4 kHz shell)" + (f" + {g1} (+{rdel:.0f} ms rebound)" if rdel > 0 else "") + " + SWISH_DEEP_6 (sub-floor air)",
            "attack_note": f"Floor contact transient {trdb:+.1f} dB" + (", +0.5 ms soft roll" if idx == 7 else ""),
            "pitch_eq_note": f"Pitch {g1st:+.1f}/{rst:+.1f} st; {ldb - 0.8:+.1f} dB @ {lf} Hz, {rdb + 1.5:+.1f} dB @ {rf} Hz; LP {lp + 1800} Hz",
            "body_note": f"Floor thud {g1} + {rs} @ {rg + 1.5:+.1f} dB rubber resonance (no hand slap)",
            "decay_note": f"Core tau {tau:.0f} ms" + (f" + +{rdel:.0f} ms rebound" if rdel > 0 else "") + " -> sub-floor & shell ring decay",
            "duration_note": f"{durs:.2f} s ({maxm} ms floor impact + {durs - maxm/1000.0:.2f} s hardwood court & rubber shell decay)",
            "variation_note": desc,
        })

    return recipes


def write_source_docs(prod_root: str, stem_usage: Dict[str, List[str]]) -> None:
    sources_dir = os.path.join(prod_root, "Sources")
    os.makedirs(sources_dir, exist_ok=True)

    manifest_csv = os.path.join(sources_dir, "source_manifest.csv")
    with open(manifest_csv, "w", newline="", encoding="utf-8") as f:
        writer = csv.writer(f)
        writer.writerow([
            "stem_id",
            "original_filename",
            "local_stem_file",
            "source_url",
            "creator",
            "license",
            "attribution_requirement",
            "commercial_redistribution_permitted",
            "modification_permitted",
            "acoustic_role",
            "derived_outputs_using_source",
        ])
        for sid, meta in VERIFIED_CC0_STEMS.items():
            outputs = ", ".join(stem_usage.get(sid, []))
            writer.writerow([
                sid,
                meta["orig_file"],
                f"Sources/Stems/{meta['stem_file']}",
                meta["url"],
                meta["creator"],
                meta["license"],
                "None (CC0 1.0 Public Domain Waiver)",
                "Yes",
                "Yes",
                meta["role"],
                outputs,
            ])

    licenses_md = os.path.join(sources_dir, "LICENSES.md")
    lines = [
        "# Source Audio Licensing & Provenance Manifest",
        "",
        "## License Verification Summary",
        "- **100% of production source stems** used to construct the 32 Spike clips and 8 Ball_Ground clips (`>= 3.00 s` each) are released under **CC0 1.0 Universal (Public Domain Dedication)** (`https://creativecommons.org/publicdomain/zero/1.0/`).",
        "- Every source page on Freesound.org and OpenGameArt.org was programmatically and manually verified to carry the `creativecommons.org/publicdomain/zero/1.0/` license tag.",
        "- **Commercial redistribution:** Permitted without restriction.",
        "- **Modification / derivative layering:** Permitted without restriction.",
        "- **Mandatory attribution:** None legally required under CC0 1.0; full creator credits and source URLs are preserved below for provenance transparency.",
        "- **Zero reference-video audio reuse:** No samples from the three YouTube reference videos (`WLK8rflHY4E`, `p4iA_UXzXsI`, `Ic18UUpRFMQ`) were copied into any output file.",
        "",
        "## Perceptually Rejected Candidate Sources (Excluded Prior to Mixing)",
        "- `FS_637932` (*volleyball players training in big gym*, CC0): Excluded after multimodal listening caught high-frequency sneaker squeaks and reverberant hall chatter.",
        "- `FS_377331` (*basketball in park.wav*, CC0): Excluded after multimodal listening caught faint outdoor background speech behind the ball bounce.",
        "",
        "## Verified CC0 1.0 Source Stems Used in Production",
        "",
        "| Stem ID | Original Recording | Creator | Verified Source URL | License | Used In |",
        "|---|---|---|---|---|---|",
    ]
    for sid, meta in VERIFIED_CC0_STEMS.items():
        used = ", ".join(stem_usage.get(sid, []))
        lines.append(
            f"| `{sid}` | {meta['orig_file']} | `{meta['creator']}` | {meta['url']} | {meta['license']} | {used} |"
        )
    with open(licenses_md, "w", encoding="utf-8") as f:
        f.write("\n".join(lines) + "\n")


def main() -> None:
    parser = argparse.ArgumentParser(description="Deterministic Layered Volleyball Audio Generator (>= 3.00s)")
    parser.add_argument("--prod-root", required=True, help="VolleyballAudioProduction root directory")
    parser.add_argument("--clean-stems-src", default="", help="Optional scratch clean_48k_hits directory")
    args = parser.parse_args()

    stems_dir = os.path.join(args.prod_root, "Sources", "Stems")
    os.makedirs(stems_dir, exist_ok=True)

    if args.clean_stems_src and os.path.isdir(args.clean_stems_src):
        for meta in VERIFIED_CC0_STEMS.values():
            src_f = os.path.join(args.clean_stems_src, meta["stem_file"])
            dst_f = os.path.join(stems_dir, meta["stem_file"])
            if os.path.exists(src_f):
                shutil.copy2(src_f, dst_f)

    loaded_stems: Dict[str, np.ndarray] = {}
    for sid, meta in VERIFIED_CC0_STEMS.items():
        p = os.path.join(stems_dir, meta["stem_file"])
        if not os.path.exists(p):
            raise FileNotFoundError(f"Missing verified CC0 stem: {p}")
        y, sr = sf.read(p, dtype="float64")
        if y.ndim > 1:
            y = np.mean(y, axis=1)
        if sr != SR:
            g = math.gcd(sr, SR)
            y = signal.resample_poly(y, SR // g, sr // g)
        y, _ = align_to_onset(y, pre_ms=0.5)
        loaded_stems[sid] = y

    recipes = build_recipes()
    stem_usage: Dict[str, List[str]] = {}
    variation_rows = []

    for rec in recipes:
        cat = rec["category"]
        fn = rec["filename"]
        out_dir = os.path.join(args.prod_root, "Output", cat)
        os.makedirs(out_dir, exist_ok=True)

        canvas = np.zeros(int(0.35 * SR), dtype=np.float64)
        for lyr in rec["layers"]:
            sid = lyr["stem"]
            stem_usage.setdefault(sid, [])
            if fn not in stem_usage[sid]:
                stem_usage[sid].append(fn)

            s_wave = pitch_resample(loaded_stems[sid], lyr["semitones"])
            max_l = int(round(lyr["max_ms"] * 1e-3 * SR))
            if len(s_wave) > max_l:
                s_wave = s_wave[:max_l].copy()
                f_n = min(len(s_wave) // 4, int(0.006 * SR))
                if f_n > 2:
                    s_wave[-f_n:] *= np.linspace(1.0, 1.0 * 0.0, f_n)
            s_wave = butter_hp(s_wave, lyr["hp_hz"], order=2)
            s_wave = butter_lp(s_wave, lyr["lp_hz"], order=2)
            canvas = mix_at_offset(canvas, s_wave, lyr["offset_ms"], lyr["gain_db"])

        air_sid = rec["air_tail_stem"]
        stem_usage.setdefault(air_sid, [])
        if fn not in stem_usage[air_sid]:
            stem_usage[air_sid].append(fn)

        # Master filtering & EQ on the short physical core impact
        y_core = butter_hp(canvas, rec["master_hp_hz"], order=2)
        y_core = butter_lp(y_core, rec["master_lp_hz"], order=2)
        for (freq_hz, gain_db, q_val) in rec["eq_bands"]:
            y_core = biquad_peaking(y_core, freq_hz, gain_db, q=q_val)
        if abs(rec["high_shelf_db"]) > 0.05:
            y_core = biquad_highshelf(y_core, 3400.0, rec["high_shelf_db"])

        has_rebound = any(l["offset_ms"] >= 50.0 for l in rec["layers"])
        if has_rebound:
            y_core = y_core[: int(round(rec["max_len_ms"] * 1e-3 * SR))].copy()
            fade_n = int(0.010 * SR)
            y_core[-fade_n:] *= 0.5 * (1.0 + np.cos(np.pi * np.arange(fade_n) / float(fade_n)))
        else:
            y_core = shape_core_impact(
                y_core,
                attack_soften_ms=rec["attack_soften_ms"],
                transient_boost_db=rec["transient_boost_db"],
                transient_win_ms=rec["transient_win_ms"],
                decay_tau_ms=rec["decay_tau_ms"],
                max_len_ms=rec["max_len_ms"],
            )

        # Extend via Layer D physical modal + indoor court diffuse + air dissipation (+0.03s buffer before trim)
        y_with_tail = synthesize_layer_d_physical_tail(
            core_impact=y_core,
            air_stem=loaded_stems[air_sid],
            category=cat,
            variant_idx=rec["variant_idx"],
            target_duration_s=rec["target_duration_s"] + 0.030,
            tail_cfg=rec["tail_cfg"],
        )

        y_final = finalize_3s_master(
            y_with_tail,
            target_duration_s=rec["target_duration_s"],
            target_peak_dbfs=rec["target_peak_dbfs"],
            soft_sat_drive=rec["soft_sat"],
        )

        out_path = os.path.join(out_dir, fn)
        sf.write(out_path, y_final, SR, subtype="PCM_24")

        actual_s = len(y_final) / float(SR)
        assert actual_s >= MIN_DURATION_SECONDS

        variation_rows.append({
            "Filename": fn,
            "Sources": rec["base_sources"],
            "Attack": rec["attack_note"],
            "Pitch_EQ": rec["pitch_eq_note"],
            "Body": rec["body_note"],
            "Decay": rec["decay_note"],
            "Duration": rec["duration_note"],
            "Variation": rec["variation_note"],
        })

    write_source_docs(args.prod_root, stem_usage)

    reports_dir = os.path.join(args.prod_root, "Reports")
    os.makedirs(reports_dir, exist_ok=True)
    var_csv = os.path.join(reports_dir, "VARIATION_MATRIX.csv")
    with open(var_csv, "w", newline="", encoding="utf-8") as f:
        writer = csv.DictWriter(f, fieldnames=list(variation_rows[0].keys()))
        writer.writeheader()
        writer.writerows(variation_rows)

    print(f"Rendered {len(variation_rows)} WAV assets (all >= 3.00 s, 48 kHz, 24-bit PCM, Mono) and wrote {var_csv}.")


if __name__ == "__main__":
    main()

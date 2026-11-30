# AUDIO PRODUCTION REPORT — Volleyball Spike & Ground Impact Family (`>= 3.00 s` Specification)

**Project:** *The Spike Cross Remastered* (2D Side-View Arcade Volleyball — Unity)  
**Scope:** Strictly Audio-Only Analysis, Source Licensing, Layered Sound Design, `>= 3.00 s` Acoustic Tail Engineering, Rendering & Automated QA (`0` modifications to C++ simulation, Native DLLs, C# gameplay/presentation code, Animator controllers, VFX, UI, or existing `BoomJump.wav`).  
**Output Format:** RIFF WAV, `PCM_24` (24-bit uncompressed), `48,000 Hz`, Mono (`1 ch`), Unity `AudioClip`-compatible.  
**Global Duration Compliance:** **`40 / 40` Assets `>= 3.00 s`** (observed range: **`3.040 s – 3.480 s`**, achieved via category-tailored physical modal & indoor gymnasium acoustic decay without slowing initial attacks and without arbitrary zero-padding).

---

## Report A — Reference Video Acoustic Analysis (Phases 1, 2 & 4)

### A.1 Reference Videos Inspected
All three YouTube reference videos were extracted into temporary scratch 48 kHz / 24-bit mono working files (`yt-dlp` + `ffmpeg v9.0.2`), decomposed via Harmonic-Percussive Source Separation (`librosa.decompose.hpss`), measured across `159` candidate impulsive onsets (`Tools/audio_analysis.py`), and audited via multimodal audio playback. **Zero reference video audio was copied into any deliverable.**

1. **`https://www.youtube.com/watch?v=WLK8rflHY4E`** (`75.0 s`, *League 15 — Lucas & Raul*):
   - **Limitation & contamination finding:** Continuous foreground Vietnamese TTS narration (`400–850 Hz` narrowband glottal harmonics) and loud external *Limbus Company* boss music mask nearly all ball contacts (`20` speech-contaminated events flagged and rejected).
2. **`https://www.youtube.com/watch?v=p4iA_UXzXsI`** (`725.0 s`, *All S+ Rank Character VS Yeonkoung Kim EX Hard Mode*):
   - Zero voiceover; clean rally windows yield high-SNR `Light` feint contacts (`REF2_41` @ `08:10.599`), `Strong` heavy spikes (`REF2_34` @ `05:35.976`, `REF2_57` @ `09:31.196`), `Fast` sharp strikes (`REF2_08` @ `00:53.907`), and `Ground` impacts (`REF2_38` @ `05:39.127`).
3. **`https://www.youtube.com/watch?v=Ic18UUpRFMQ&t=11s`** (`1108.0 s` analyzed from `t >= 11.0 s`, *Best Team for Beating Raul in Phantom League*):
   - Highest in-game SFX clarity across 7 chaptered matches; yields clean `Medium` baseline spikes (`REF3_54` @ `05:29.824`), `Fast` razor-sharp spikes (`REF3_20` @ `02:04.823`, `REF3_11` @ `00:49.215`), `Strong` slams (`REF3_10` @ `00:47.981`), `Ground` floor rebounds (`REF3_72` @ `10:37.645`, `REF3_22` @ `02:24.505`), Boom Jumps, and Raul's Phantom League signature ability outliers.

### A.2 Accepted Reference Clusters vs. Excluded Outliers
Full event-by-event measurements (`36` curated rows) are stored in `References/selected_events.csv`, with peak-normalized waveform/RMS-envelope and FFT/STFT plots in `References/waveform_comparison.png` and `References/spectrogram_comparison.png` (detailed methodology in `References/reference_analysis.md`).

| Cluster / Class | Events Detected | Status | Mean / Rep. Peak (dBFS) | Mean Attack `10->100%` (ms) | Rep. `-20 dB` Decay (ms) | Mean Crest (dB) | Rep. / Mean Centroid (Hz) | Energy L `<250Hz` / M `0.25–2.5k` / H `>2.5k` |
|---|---:|---|---:|---:|---:|---:|---:|---|
| **Light (Feint / Tip)** | `9` | **Accepted** | `-6.83` rep (`-2.57` mean) | `0.34 ms` | `23.2 ms` | `21.53 dB` | `763 / 1104 Hz` | `18.5% / 68.4% / 13.0%` |
| **Medium (Controlled)** | `36` | **Accepted** | `-0.31` rep (`-1.01` mean) | `0.35 ms` | `29.5 ms` | `15.84 dB` | `900 / 1368 Hz` | `23.0% / 63.8% / 13.2%` |
| **Strong (Heavy Power)** | `5` | **Accepted** | `-2.36` rep (`-1.84` mean) | `0.73 ms` | `46.8 ms` (`109.7` mean) | `14.76 dB` | `1384 / 1219 Hz` | **`43.7%` (`51.4%` rep)** `/ 41.0% / 15.4%` |
| **Fast (`Spike` Sharp)** | `12` | **Accepted** | `-5.64` rep (`-1.78` mean) | `0.25` rep (`0.55` mean) | `23.8 ms` | **`16.24 dB`** (`19.9` rep) | **`5922 Hz`** | `11.8% / 14.3% /` **`73.9%`** |
| **Ground Collision** | `19` | **Accepted (Separate)** | `-0.28` rep (`-2.08` mean) | `0.67 ms` | `38.6 ms` (`+73 ms` reb.) | `14.07 dB` | `841 / 833 Hz` | **`53.0%`** `/ 36.0% / 11.0%` |
| **Outlier — Raul Warp** | `56` | **Excluded** | `-0.24` rep | `0.32 ms` | `76.5 ms` (`273 ms` tail) | `16.58 dB` | `688 Hz` rep | Sustained `<220 Hz` pitch-warped roar (`late_sub_tail > 0.58`) |
| **Outlier — Boom Jump** | `2` | **Excluded** | `-5.42` rep | `0.25 ms` | `22.9 ms` | `14.55 dB` | `2371 Hz` | Narrowband `2.3–3.4 kHz` sneaker squeak (`squeak_ratio = 0.50`) |
| **Outlier — Narration** | `20` | **Excluded** | `-0.24` rep | `0.71 ms` | `38.2 ms` | `15.51 dB` | `587 Hz` | TTS voiceover formants & external OST (`WLK8rflHY4E`) |

### A.3 Category Differences & Phase 4 Existing Project Baseline
- **`Spike` (Fast) vs. `Spike_Strong` (Heavy):** Acoustic evidence confirms louder does **not** mean faster. `Spike` achieves lightning speed via high crest factor (`~19–24 dB`), concentrated `>2.5 kHz` skin-crack clarity (`>42%` HF energy on core window), lean `<250 Hz` mass (`~3.7%`), and a crisp dry gap before subtle court air decay; `Spike_Strong` conveys physical weight via dense `90–220 Hz` chest-punch mass (`~68.4%` `<250 Hz`) and fuller gymnasium boundary resonance.
- **Phase 4 Baseline Discovery:** Narrowly scoped inspection of `Unity/TheSpike/My project/Assets` confirmed `Assets/Resources/Audio/` contains only `BoomJump.wav` (`44.1 kHz`, `16-bit`, Stereo, `2000 ms`, preserved untouched), while runtime spikes in `BallFeedbackPresenter.cs` (`L1630`) currently synthesize a single procedural placeholder (`P04 Iron Spike Clang`, `22,050 Hz`, `140 ms`, Peak `-0.22 dBFS`, RMS `-13.56 dBFS`, Centroid `852.8 Hz`). Our new `Spike_Medium_01..08.wav` family preserves that mid-band balance while upgrading to 48 kHz / 24-bit layered CC0 physical volleyball/palm recordings extended cleanly to `3.08–3.30 s`.

---

## Report B — Source Audio Licensing & Candidate Screening (Phase 3)

`62` single-event 48 kHz candidates extracted from Freesound.org and OpenGameArt.org were objectively scored against our 5 target clusters and perceptually audited via multimodal listening. Two high-scoring candidates were **explicitly rejected after listening**: `FS_637932` (gym sneaker squeak) and `FS_377331` (faint outdoor park speech).

Every selected stem (`Sources/Stems/`, `Sources/source_manifest.csv`, `Sources/LICENSES.md`) was verified on-page to carry **CC0 1.0 Universal (Public Domain Dedication — `https://creativecommons.org/publicdomain/zero/1.0/`)**:

| Stem ID | Original Filename | Author | Source URL | Verified License | Attribution | Commercial Use | Categories Using Stem |
|---|---|---|---|---|---|---|---|
| `VBALL_FULL_1` | `05_Volleyball-01.wav` (Hit 1) | `16GStepankovaS` | https://freesound.org/people/16GStepankovaS/sounds/499389/ | CC0 1.0 | None required | Permitted | Light, Medium, Strong, Ground |
| `VBALL_BAL_2` | `05_Volleyball-01.wav` (Hit 2) | `16GStepankovaS` | https://freesound.org/people/16GStepankovaS/sounds/499389/ | CC0 1.0 | None required | Permitted | Light, Medium, Spike, Ground |
| `VBALL_SHARP_3` | `05_Volleyball-01.wav` (Hit 3) | `16GStepankovaS` | https://freesound.org/people/16GStepankovaS/sounds/499389/ | CC0 1.0 | None required | Permitted | Light, Medium, Strong, Spike |
| `VBALL_THUMP_1` | `09_Volleyball outdoor hit-2.wav` (H1) | `16HPanskaResatko_Matej` | https://freesound.org/people/16HPanskaResatko_Matej/sounds/497968/ | CC0 1.0 | None required | Permitted | Medium, Strong, Ground |
| `VBALL_THUMP_2` | `09_Volleyball outdoor hit-2.wav` (H2) | `16HPanskaResatko_Matej` | https://freesound.org/people/16HPanskaResatko_Matej/sounds/497968/ | CC0 1.0 | None required | Permitted | Light, Medium, Strong, Ground |
| `PALM_LIGHT_1..3` | `Slaps - Light slaps - Hi5s` (H1–H3) | `GoatsheadCastle` | https://freesound.org/people/GoatsheadCastle/sounds/741624/ | CC0 1.0 | None required | Permitted | Light, Medium, Spike |
| `SLAP_CRACK_1` | `Slaps` (Hit 1) | `rocdonald` | https://freesound.org/people/rocdonald/sounds/784848/ | CC0 1.0 | None required | Permitted | Strong, Spike |
| `CLAP_SNAP` | `clap.wav` | `xUMR` | https://freesound.org/people/xUMR/sounds/478657/ | CC0 1.0 | None required | Permitted | Spike |
| `TIP_TAP` | `Ping pong hit.WAV` | `14FPanskaBubik_Lukas` | https://freesound.org/people/14FPanskaBubik_Lukas/sounds/418556/ | CC0 1.0 | None required | Permitted | Light, Spike |
| `CUP_THUD` | `Catching apple.wav` (Hit 3) | `SVArings` | https://freesound.org/people/SVArings/sounds/658247/ | CC0 1.0 | None required | Permitted | Medium, Strong, Spike |
| `PUNCH_HEAVY` | `37 hits/punches` (`hit.mp3.ogg`) | `Independent.nu / qubodup` | https://opengameart.org/content/37-hitspunches | CC0 1.0 | None required | Permitted | Strong |
| `WHIP_AIR_SNAP` | `Whip - flexible leather rod` (H1) | `Vrymaa` | https://freesound.org/people/Vrymaa/sounds/734667/ | CC0 1.0 | None required | Permitted | Strong, Spike |
| `SWISH_FAST_4`, `DEEP_6` | `swish-4.wav`, `swish-6.wav` | `artisticdude` | https://opengameart.org/content/swishes-sound-pack | CC0 1.0 | None required | Permitted | Light, Medium, Strong, Spike, Ground |
| `COURT_BOUNCE_1` | `SFXBasketball Indoor courts` (H1) | `Nolosoelite` | https://freesound.org/people/Nolosoelite/sounds/708443/ | CC0 1.0 | None required | Permitted | Ball_Ground |
| `BALL_BOUNCE_2` | `bouncing basketball` (Hit 2) | `Saarvs` | https://freesound.org/people/Saarvs/sounds/711497/ | CC0 1.0 | None required | Permitted | Ball_Ground |
| `BALL_BOUNCE_3` | `Bouncing Basketball` (Hit 1) | `skaradsheh28` | https://freesound.org/people/skaradsheh28/sounds/786016/ | CC0 1.0 | None required | Permitted | Ball_Ground |

---

## Report C — Sound Processing & Three-Second Composition Architecture (Phases 5–9)

Implemented deterministically in `Tools/audio_generation.py` following **`Short attack → Physical impact → Controlled tail → End`**:

1. **Un-Smeared Initial Attack & Core Impact (`0 – 225 ms`):**
   - Stems are onset-aligned (`8%` threshold, `0.5 ms` guard), pitch-shifted via natural fractional interpolation (`-1.8` to `+1.8` semitones), filtered per layer, shaped with biquad EQ + `2.4–4.2 ms` transient emphasis + exponential core damping (`tau = 13.5–68 ms`), and gently glued via peak-only `tanh` soft-knee saturation (`1.00–1.28x`). **Zero time-stretching is applied to any attack or impact body.**
2. **Category-Tailored `>= 3.00 s` Physical Acoustic Tail (`synthesize_layer_d_physical_tail`, `3.04 – 3.48 s`):**
   - Rather than appending digital silence or loud cathedral reverb, each clip excites **three subtle physical tail components** directly from its own CC0 core impact waveform:
     1. **Damped Volleyball Bladder & Court Sympathetic Modes:** 2nd-order high-Q IIR modal resonators (`465/740 Hz` shell modes on `Light`; `238/490 Hz` on `Medium`; `118/226/455 Hz` structural + shell modes on `Strong`; `580/1180 Hz` tight modes on `Spike`; `112/595 Hz` floor + rubber modes on `Ball_Ground`).
     2. **Indoor Gymnasium Diffuse Room IR Convolution:** A sparse velvet-noise reflection sequence (`~1450` reflections/s) with realistic frequency-dependent air absorption (`RT60_high = 0.52 * RT60_low`) convolved via `scipy.signal.fftconvolve` with the CC0 core impact at recessed category-appropriate levels (`-35.5 dB` `HP 270 Hz` on `Spike_Light`; `-31.5 dB` on `Spike_Medium`; `-27.5 dB` fuller low-mid gym warmth on `Spike_Strong`; **`31–40 ms` Haas pre-delay gap + `-36.5 dB` `HP 340 Hz` recessed wake** on `Spike` so the initial sub-ms crack drops `>25 dB` completely dry before any room reflection arrives; `-29.5..-34.5 dB` hardwood sub-floor decay on `Ball_Ground`).
     3. **Continuous CC0 Air-Wake Dissipation Floor:** Overlapping Hann-windowed grains from verified CC0 air stems (`SWISH_FAST_4` / `SWISH_DEEP_6`) decaying smoothly from `-39.5..-43.5 dB` down by `~27 dB` into an `80 ms` cosine endpoint fade—ensuring continuous, natural acoustic energy (`-65` to `-78 dBFS` in `2.5–2.9 s`, max interior zero-run `<= 2.25 ms`) with **zero** artificial repeated hits and **zero** boundary clicks (`0.000000` start/end sample).

---

## Report D — Mandatory Per-File Variation Matrix (All 40 Assets)

Machine-readable CSV at `Reports/VARIATION_MATRIX.csv`.

| Filename | Sources | Attack | Pitch/EQ | Body | Decay | Duration | Variation |
|---|---|---|---|---|---|---|---|
| `Spike_Light_01.wav` | `PALM_LIGHT_1 + VBALL_BAL_2 + SWISH_FAST_4 (air)` | Softened +0.4 ms; transient +0.0 dB | Pitch +0.0/+0.5 st; HP 195 Hz; +2.0 dB @ 880 Hz; -5.0 dB @ 120 Hz | `VBALL_BAL_2` @ -5.5 dB (+1.2 ms), bass-trimmed | Core tau 22.0 ms -> -35.5 dB HP270Hz light air decay | `3.080 s` (88 ms feint + 2.99 s subtle light court air tail) | Reference-balanced soft open-palm feint contact |
| `Spike_Light_02.wav` | `PALM_LIGHT_2 + VBALL_BAL_2 + SWISH_FAST_4 (air)` | 0.08 ms crisp onset; transient +1.8 dB | Pitch +0.8/+1.2 st; HP 210 Hz; +2.5 dB @ 1450 Hz; -5.0 dB @ 120 Hz | `VBALL_BAL_2` @ -6.5 dB (+0.8 ms), bass-trimmed | Core tau 19.0 ms -> -35.5 dB HP270Hz light air decay | `3.050 s` (80 ms feint + 2.97 s subtle light court air tail) | Sharper finger-tip transient (+1.8 dB 3ms onset, +0.8 st) |
| `Spike_Light_03.wav` | `PALM_LIGHT_3 + VBALL_FULL_1 + SWISH_FAST_4 (air)` | Softened +1.6 ms; transient -1.2 dB | Pitch -1.2/-0.5 st; HP 175 Hz; +2.2 dB @ 720 Hz; LP 4.4 kHz | `VBALL_FULL_1` @ -5.0 dB (+2.0 ms), bass-trimmed | Core tau 26.0 ms -> -35.5 dB HP270Hz light air decay | `3.180 s` (98 ms feint + 3.08 s subtle light court air tail) | Softer/rounder cushioned palm roll (1.6 ms softened onset, 4.4 kHz LP) |
| `Spike_Light_04.wav` | `VBALL_BAL_2 + VBALL_THUMP_2 + SWISH_FAST_4 (air)` | Softened +0.6 ms; transient +0.0 dB | Pitch -0.6/+1.5 st; HP 165 Hz; +2.8 dB @ 540 Hz; -5.0 dB @ 120 Hz | `VBALL_THUMP_2` @ -7.5 dB (+1.5 ms), hollow mid | Core tau 28.0 ms -> -35.5 dB HP270Hz light air decay | `3.220 s` (106 ms feint + 3.11 s subtle light court air tail) | Slightly fuller hollow rubber body (+2.8 dB @ 540 Hz, still bass-light) |
| `Spike_Light_05.wav` | `PALM_LIGHT_2 + TIP_TAP + SWISH_FAST_4 (air)` | 0.06 ms crisp onset; transient +1.2 dB | Pitch +1.6/+0.5 st; HP 230 Hz; +3.0 dB @ 1950 Hz; +1.5 dB shelf | `TIP_TAP` @ -7.0 dB (+0.5 ms), bass-trimmed | Core tau 18.0 ms -> -35.5 dB HP270Hz light air decay | `3.060 s` (76 ms feint + 2.98 s subtle light court air tail) | Brighter deceptive knuckle/finger tap (+3.0 dB @ 1.95 kHz, +1.6 st) |
| `Spike_Light_06.wav` | `PALM_LIGHT_3 + VBALL_BAL_2 + SWISH_FAST_4 (air)` | Softened +0.2 ms; transient +0.5 dB | Pitch +0.9/+1.4 st; HP 210 Hz; +1.8 dB @ 1050 Hz; -5.0 dB @ 120 Hz | `VBALL_BAL_2` @ -5.8 dB (+0.8 ms), bass-trimmed | Core tau 18.5 ms -> -37.0 dB extra-dry light tail | `3.040 s` (82 ms feint + 2.96 s extra-recessed light air tail) | Driest initial contact decay (18.5 ms core tau into -37 dB light air tail) |
| `Spike_Light_07.wav` | `TIP_TAP + PALM_LIGHT_3 + SWISH_FAST_4 (air)` | Softened +0.5 ms; transient +0.6 dB | Pitch -1.8/+0.0 st; HP 190 Hz; +2.4 dB @ 1180 Hz; -5.0 dB @ 120 Hz | `PALM_LIGHT_3` @ 0.0 dB (+1.0 ms), bass-trimmed | Core tau 21.0 ms -> -35.5 dB HP270Hz light air decay | `3.120 s` (86 ms feint + 3.03 s subtle light court air tail) | Alternate hollow tap contact texture (pitched `TIP_TAP` + `PALM_LIGHT_3`) |
| `Spike_Light_08.wav` | `VBALL_SHARP_3 + PALM_LIGHT_1 + SWISH_FAST_4 (air)` | Softened +0.8 ms; transient +0.0 dB | Pitch -1.5/-0.8 st; HP 185 Hz; +1.8 dB @ 940 Hz; -5.0 dB @ 120 Hz | `PALM_LIGHT_1` @ -1.0 dB (+1.8 ms), bass-trimmed | Core tau 24.0 ms -> -35.5 dB HP270Hz light air decay | `3.160 s` (94 ms feint + 3.07 s subtle light court air tail) | Dual-palm layered feint with +1.8 ms micro-staggered contact |
| `Spike_Medium_01.wav` | `VBALL_BAL_2 + VBALL_THUMP_1 + SWISH_FAST_4 (air)` | 0.21 ms palm attack; transient +0.8 dB | Pitch +0.0/+0.0 st; HP 85 Hz; +2.2 dB @ 210 Hz, +1.8 dB @ 1050 Hz | `VBALL_THUMP_1` @ -4.5 dB (+1.5 ms) | Core tau 38 ms -> -31.5 dB bladder/court decay | `3.160 s` (142 ms core + 3.02 s controlled bladder & gym tail) | Reference-balanced controlled spike anchored to baseline |
| `Spike_Medium_02.wav` | `VBALL_SHARP_3 + VBALL_THUMP_1 + SWISH_FAST_4 (air)` | 0.06 ms palm attack; transient +2.4 dB | Pitch -0.4/+0.4 st; HP 90 Hz; +1.8 dB @ 220 Hz, +2.6 dB @ 2200 Hz | `VBALL_THUMP_1` @ -5.0 dB (+1.0 ms) | Core tau 34 ms -> -31.5 dB bladder/court decay | `3.120 s` (132 ms core + 2.99 s controlled bladder & gym tail) | Sharper palm transient (+2.4 dB 3.5ms front, `VBALL_SHARP_3`) |
| `Spike_Medium_03.wav` | `VBALL_FULL_1 + PALM_LIGHT_3 + SWISH_FAST_4 (air)` | Softened 0.9 ms; transient -0.8 dB | Pitch -0.8/-0.5 st; HP 80 Hz; +2.4 dB @ 195 Hz, -2.2 dB @ 2800 Hz | `PALM_LIGHT_3` @ -3.5 dB (+1.8 ms) | Core tau 42 ms -> -31.5 dB bladder/court decay | `3.260 s` (152 ms core + 3.11 s controlled bladder & gym tail) | Rounder open-palm contact (+0.9 ms onset curve, -2.2 dB @ 2.8 kHz) |
| `Spike_Medium_04.wav` | `VBALL_BAL_2 + CUP_THUD + SWISH_FAST_4 (air)` | Softened 0.2 ms; transient +0.5 dB | Pitch -0.5/-0.4 st; HP 75 Hz; +3.6 dB @ 185 Hz, +1.5 dB @ 850 Hz | `CUP_THUD` @ -2.2 dB (+1.2 ms) | Core tau 44 ms -> -31.5 dB bladder/court decay | `3.300 s` (158 ms core + 3.14 s controlled bladder & gym tail) | More mid-low volleyball body (`CUP_THUD` -2.2 dB, +3.6 dB @ 185 Hz) |
| `Spike_Medium_05.wav` | `VBALL_BAL_2 + PALM_LIGHT_2 + SWISH_FAST_4 (air)` | 0.27 ms palm attack; transient +1.5 dB | Pitch +1.2/+0.8 st; HP 95 Hz; +1.2 dB @ 230 Hz, +3.2 dB @ 2650 Hz | `PALM_LIGHT_2` @ -3.2 dB (+0.6 ms) | Core tau 35 ms -> -31.5 dB bladder/court decay | `3.140 s` (134 ms core + 3.01 s controlled bladder & gym tail) | Brighter upper-mid slap (+1.2 st, +3.2 dB @ 2.65 kHz) |
| `Spike_Medium_06.wav` | `VBALL_BAL_2 + VBALL_THUMP_2 + SWISH_FAST_4 (air)` | 0.19 ms palm attack; transient +1.0 dB | Pitch +0.5/+0.8 st; HP 95 Hz; +2.0 dB @ 215 Hz, +2.0 dB @ 1200 Hz | `VBALL_THUMP_2` @ -5.0 dB (+1.0 ms) | Core tau 25 ms -> -33.7 dB drier recessed tail | `3.080 s` (108 ms core + 2.97 s drier controlled gym tail) | Drier initial contact decay (core tau shortened to 25 ms) |
| `Spike_Medium_07.wav` | `PALM_LIGHT_1 + VBALL_FULL_1 + SWISH_FAST_4 (air)` | 0.35 ms palm attack; transient +1.2 dB | Pitch +0.2/+0.3 st; HP 85 Hz; +2.4 dB @ 205 Hz, +2.4 dB @ 1450 Hz | `VBALL_FULL_1` @ -1.2 dB (+1.4 ms) | Core tau 37 ms -> -31.5 dB bladder/court decay | `3.200 s` (140 ms core + 3.06 s controlled bladder & gym tail) | Alternate palm-first contact texture (`PALM_LIGHT_1` + `VBALL_FULL_1`) |
| `Spike_Medium_08.wav` | `VBALL_FULL_1 + VBALL_THUMP_2 + SWISH_FAST_4` | Lead air 3.5 ms (1.17 ms atk); +1.4 dB | Pitch +0.4/-0.3 st; HP 82 Hz; +2.5 dB @ 200 Hz, +2.0 dB @ 1650 Hz | `VBALL_THUMP_2` @ -3.8 dB (+1.6 ms); whoosh -15.5 dB | Core tau 39 ms -> -31.5 dB bladder/court decay | `3.240 s` (148 ms core + 3.09 s controlled bladder & gym tail) | Alternate 3-layer blend with subtle -15.5 dB arm-swing air layer |
| `Spike_Strong_01.wav` | `VBALL_FULL_1 + VBALL_THUMP_1 + PUNCH_HEAVY + SWISH_DEEP_6` | 5.0 ms swing lead (0.42 ms atk); +2.4 dB | Pitch -0.3/-0.3/-0.8 st; +3.4 dB @ 140 Hz; +3.2 dB @ 2150 Hz; +1.6 dB shelf | Heavy dual body (-2.5 / -5.0 dB), tanh 1.24x | Core tau 58 ms -> -27.5 dB 122/232 Hz gym resonance | `3.340 s` (190 ms heavy punch + 3.15 s fuller low-mid court tail) | Reference-balanced heavy power spike with dense 140 Hz weight |
| `Spike_Strong_02.wav` | `SLAP_CRACK_1 + VBALL_FULL_1 + PUNCH_HEAVY + SWISH_FAST_4` | 5.0 ms swing lead (0.44 ms atk); +3.2 dB | Pitch -0.3/-0.5/-0.6 st; +3.2 dB @ 145 Hz; +3.5 dB @ 2450 Hz; +1.6 dB shelf | Heavy dual body (-1.5 / -4.8 dB), tanh 1.26x | Core tau 54 ms -> -27.5 dB fuller gym resonance | `3.280 s` (180 ms heavy punch + 3.10 s fuller low-mid court tail) | Sharper heavy leather crack (+3.2 dB transient, `SLAP_CRACK_1`) |
| `Spike_Strong_03.wav` | `VBALL_FULL_1 + CUP_THUD + VBALL_THUMP_2 + SWISH_DEEP_6` | 5.0 ms lead + 0.3 ms round; +1.4 dB | Pitch -1.0/-0.8/-0.8 st; +3.8 dB @ 125 Hz; +2.0 dB @ 1750 Hz; +1.6 dB shelf | `CUP_THUD` -1.8 dB + `THUMP_2` -3.2 dB, tanh 1.22x | Core tau 64 ms -> -27.5 dB deep gym resonance | `3.420 s` (205 ms heavy punch + 3.21 s fuller low-mid court tail) | Deeper cushioned heavy thud (-1.0 st, +3.8 dB @ 125 Hz) |
| `Spike_Strong_04.wav` | `VBALL_FULL_1 + PUNCH_HEAVY + VBALL_THUMP_1 + SWISH_DEEP_6` | 5.0 ms swing lead (0.42 ms atk); +2.0 dB | Pitch -0.6/-1.0/-1.0 st; +4.4 dB @ 120 Hz; +2.8 dB @ 1950 Hz; +1.6 dB shelf | Max chest mass (`PUNCH_HEAVY` -2.4 dB), tanh 1.28x | Core tau 68 ms -> -27.5 dB deep gym resonance | `3.480 s` (215 ms heavy punch + 3.27 s fuller low-mid court tail) | Maximum chest-thump physical mass (`PUNCH_HEAVY` -2.4 dB + +4.4 dB @ 120 Hz) |
| `Spike_Strong_05.wav` | `VBALL_SHARP_3 + VBALL_THUMP_1 + CUP_THUD + SWISH_FAST_4` | 5.0 ms swing lead (0.06 ms atk); +2.6 dB | Pitch -0.2/+0.0/-0.4 st; +3.2 dB @ 150 Hz; +3.6 dB @ 2750 Hz; +1.6 dB shelf | `THUMP_1` -2.2 dB + `CUP_THUD` -3.2 dB, tanh 1.24x | Core tau 52 ms -> -27.5 dB fuller gym resonance | `3.260 s` (178 ms heavy punch + 3.08 s fuller low-mid court tail) | Brighter aggressive power slam (+3.6 dB @ 2.75 kHz over 150 Hz body) |
| `Spike_Strong_06.wav` | `VBALL_FULL_1 + PUNCH_HEAVY + VBALL_THUMP_2 + SWISH_FAST_4` | 5.0 ms swing lead (0.10 ms atk); +2.4 dB | Pitch -0.2/-0.4/-0.3 st; +3.4 dB @ 142 Hz; +2.8 dB @ 2050 Hz; +1.6 dB shelf | Dual body (-3.5 / -3.8 dB), tanh 1.25x | Core tau 44 ms -> -29.3 dB tighter gym resonance | `3.180 s` (154 ms heavy punch + 3.03 s tighter low-mid court tail) | Tighter initial punch decay (core tau shortened to 44 ms) |
| `Spike_Strong_07.wav` | `CUP_THUD + VBALL_SHARP_3 + VBALL_THUMP_1 + WHIP_AIR_SNAP` | 5.0 ms whip-air lead (0.17 ms atk); +2.4 dB | Pitch -0.4/-0.3/-1.0 st; +3.6 dB @ 132 Hz; +3.0 dB @ 2250 Hz; +1.6 dB shelf | `VBALL_SHARP_3` -1.2 dB + `THUMP_1` -2.6 dB | Core tau 60 ms -> -27.5 dB fuller gym resonance | `3.360 s` (196 ms heavy punch + 3.16 s fuller low-mid court tail) | Cupped-palm heavy impact texture (`CUP_THUD` + `WHIP_AIR_SNAP`) |
| `Spike_Strong_08.wav` | `VBALL_SHARP_3 + PUNCH_HEAVY + CUP_THUD + SWISH_DEEP_6` | 5.0 ms swing lead (0.06 ms atk); +2.8 dB | Pitch -0.8/-0.8/-0.6 st; +3.8 dB @ 130 Hz; +3.2 dB @ 2300 Hz; +1.6 dB shelf | `PUNCH_HEAVY` -3.0 dB + `CUP_THUD` -2.8 dB | Core tau 62 ms -> -27.5 dB fuller gym resonance | `3.400 s` (200 ms heavy punch + 3.20 s fuller low-mid court tail) | Full 4-layer tournament power smash (+3.8 dB @ 130 Hz, +3.2 dB @ 2.3 kHz) |
| `Spike_01.wav` | `SLAP_CRACK_1 + VBALL_SHARP_3 + VBALL_BAL_2 + WHIP_AIR_SNAP` | 4.0 ms micro-whoosh -> 0.10 ms crack; +3.8 dB | Pitch +0.8/+1.2 st; HP 155 Hz; +3.6 dB @ 3800 Hz; +2.8 dB shelf; -3.5 dB @ 160 Hz | Lean tight `VBALL_BAL_2` @ -5.5 dB | Dry 20.0 ms core + 31 ms Haas gap -> -36.5 dB wake | `3.100 s` (94 ms razor-dry snap + 3.01 s un-smeared air tail) | Reference-balanced lightning-fast spike (sub-ms snap, tight 20ms core) |
| `Spike_02.wav` | `CLAP_SNAP + SLAP_CRACK_1 + VBALL_SHARP_3 + WHIP_AIR_SNAP` | 3.0 ms micro-whoosh -> 0.06 ms crack; +4.6 dB | Pitch +1.2/+1.5 st; HP 175 Hz; +4.2 dB @ 4400 Hz; +3.4 dB shelf; -3.5 dB @ 160 Hz | Lean tight `VBALL_SHARP_3` @ -4.5 dB | Dry 17.5 ms core + 32 ms Haas gap -> -36.5 dB wake | `3.060 s` (84 ms razor-dry snap + 2.98 s un-smeared air tail) | Maximum razor-sharp transient (+4.6 dB 2.4ms crack, `CLAP_SNAP` + `SLAP_CRACK_1`) |
| `Spike_03.wav` | `VBALL_SHARP_3 + PALM_LIGHT_2 + VBALL_BAL_2 + SWISH_FAST_4` | 4.5 ms micro-whoosh -> 0.04 ms crack; +3.0 dB | Pitch +0.6/+1.0 st; HP 140 Hz; +2.8 dB @ 3100 Hz; +1.8 dB shelf; -3.5 dB @ 160 Hz | Lean tight `VBALL_BAL_2` @ -4.2 dB | Dry 23.0 ms core + 34 ms Haas gap -> -36.5 dB wake | `3.160 s` (102 ms razor-dry snap + 3.06 s un-smeared air tail) | Clean slightly rounder fast strike (`VBALL_SHARP_3` lead, smooth 3.1 kHz snap) |
| `Spike_04.wav` | `SLAP_CRACK_1 + VBALL_SHARP_3 + CUP_THUD + WHIP_AIR_SNAP` | 4.0 ms micro-whoosh -> 0.08 ms crack; +3.6 dB | Pitch +0.4/+0.6 st; HP 130 Hz; +3.2 dB @ 3500 Hz; +2.2 dB shelf; -3.5 dB @ 160 Hz | Tight mid-punch `CUP_THUD` @ -4.0 dB | Dry 24.0 ms core + 35 ms Haas gap -> -36.5 dB wake | `3.200 s` (106 ms razor-dry snap + 3.09 s un-smeared air tail) | Tight mid-punch fast spike (`CUP_THUD` -4.0 dB tight body, HP 130 Hz) |
| `Spike_05.wav` | `CLAP_SNAP + WHIP_AIR_SNAP + VBALL_SHARP_3 + SWISH_FAST_4 (wake)` | 0.0 ms immediate 0.10 ms crack; +4.2 dB | Pitch +1.8/+1.6 st; HP 190 Hz; +4.5 dB @ 5200 Hz; +3.8 dB shelf; -3.5 dB @ 160 Hz | Lean tight `VBALL_SHARP_3` @ -4.0 dB | Dry 18.0 ms core + 36 ms Haas gap -> -36.5 dB wake | `3.080 s` (82 ms razor-dry snap + 3.00 s un-smeared air tail) | Zero-pre-lead instant bright crack (+1.8 st, +4.5 dB @ 5.2 kHz, +3.8 dB shelf) |
| `Spike_06.wav` | `SLAP_CRACK_1 + CLAP_SNAP + VBALL_BAL_2 + WHIP_AIR_SNAP` | 2.8 ms micro-whoosh -> 0.04 ms crack; +4.0 dB | Pitch +1.2/+0.8 st; HP 180 Hz; +3.5 dB @ 4100 Hz; +2.6 dB shelf; -3.5 dB @ 160 Hz | Lean tight `VBALL_BAL_2` @ -6.5 dB | Dry 13.5 ms core + 37 ms Haas gap -> -38.3 dB wake | `3.040 s` (72 ms razor-dry snap + 2.97 s extra-dry air tail) | Ultra-dry initial snap (13.5 ms core tau + 37 ms dry gap before -38.3 dB wake) |
| `Spike_07.wav` | `WHIP_AIR_SNAP + PALM_LIGHT_2 + VBALL_SHARP_3 + SWISH_FAST_4 (wake)` | 0.0 ms immediate 0.06 ms crack; +3.8 dB | Pitch +1.0/+1.4 st; HP 160 Hz; +3.8 dB @ 3600 Hz; +2.5 dB shelf; -3.5 dB @ 160 Hz | Lean tight `VBALL_SHARP_3` @ -3.2 dB | Dry 19.5 ms core + 38 ms Haas gap -> -36.5 dB wake | `3.120 s` (90 ms razor-dry snap + 3.03 s un-smeared air tail) | Whip-leather palm contact texture (`WHIP_AIR_SNAP` primary + `PALM_LIGHT_2`) |
| `Spike_08.wav` | `SLAP_CRACK_1 + TIP_TAP + VBALL_SHARP_3 + SWISH_FAST_4` | 4.5 ms micro-whoosh -> 0.08 ms crack; +4.1 dB | Pitch +1.0/+1.5 st; HP 165 Hz; +3.9 dB @ 4600 Hz; +3.0 dB shelf; -3.5 dB @ 160 Hz | Lean tight `VBALL_SHARP_3` @ -2.5 dB | Dry 21.0 ms core + 40 ms Haas gap -> -36.5 dB wake | `3.180 s` (96 ms razor-dry snap + 3.08 s un-smeared air tail) | 4-stem precision velocity strike (`SLAP_CRACK_1` + `TIP_TAP` + `VBALL_SHARP_3`) |
| `Ball_Ground_01.wav` | `COURT_BOUNCE_1 + VBALL_FULL_1 (LP 2.4k) + SWISH_DEEP_6` | Floor transient +1.4 dB (0.15 ms atk) | Pitch +0.2/-1.0 st; +2.4 dB @ 115 Hz, +3.9 dB @ 620 Hz; LP 7000 Hz | Floor thud + `VBALL_FULL_1` @ -3.0 dB shell ring | Core tau 48 ms -> -31.5 dB sub-floor & shell decay | `3.220 s` (175 ms floor impact + 3.05 s hardwood court decay) | Balanced hardwood court volleyball landing (115 Hz floor + 620 Hz rubber ring) |
| `Ball_Ground_02.wav` | `BALL_BOUNCE_3 + COURT_BOUNCE_1 (LP 2.4k) + SWISH_DEEP_6` | Floor transient +2.2 dB (2.04 ms atk) | Pitch +0.5/+0.4 st; +3.6 dB @ 98 Hz, +3.5 dB @ 540 Hz; LP 7400 Hz | Deep floor compression + `COURT_BOUNCE_1` @ -0.5 dB | Core tau 56 ms -> -29.5 dB hard slam floor decay | `3.360 s` (195 ms floor impact + 3.17 s hardwood court decay) | Hard spike floor slam (`BALL_BOUNCE_3` deep 98 Hz floor compression) |
| `Ball_Ground_03.wav` | `BALL_BOUNCE_3 + VBALL_THUMP_1 + (+74 ms reb) + SWISH_DEEP_6` | Floor transient +1.8 dB (1.33 ms atk) | Pitch -0.4/-0.5 st; +4.0 dB @ 92 Hz, +3.3 dB @ 510 Hz; LP 6600 Hz | Floor thump + `VBALL_THUMP_1` @ -1.0 dB | Core tau 60 ms + +74 ms rebound -> -29.5 dB floor decay | `3.440 s` (225 ms impact+rebound + 3.21 s hardwood court decay) | Heavy spike floor impact with natural +74 ms secondary rubber micro-rebound |
| `Ball_Ground_04.wav` | `COURT_BOUNCE_1 + BALL_BOUNCE_2 (LP 2.4k) + SWISH_DEEP_6` | Floor transient +1.5 dB (0.12 ms atk) | Pitch +0.8/+0.6 st; +1.8 dB @ 130 Hz, +4.3 dB @ 690 Hz; LP 7600 Hz | Crisp court bounce + `BALL_BOUNCE_2` @ -1.0 dB | Core tau 42 ms -> -31.5 dB sub-floor & shell decay | `3.200 s` (160 ms floor impact + 3.04 s hardwood court decay) | Crisp indoor court mid-velocity landing (+4.3 dB @ 690 Hz hollow shell) |
| `Ball_Ground_05.wav` | `BALL_BOUNCE_2 + VBALL_BAL_2 (LP 2.4k) + SWISH_DEEP_6` | Floor transient +1.6 dB (0.17 ms atk) | Pitch +1.0/-0.8 st; +1.4 dB @ 140 Hz, +4.5 dB @ 760 Hz; LP 8000 Hz | Rubber bounce + `VBALL_BAL_2` @ -3.5 dB | Core tau 36 ms -> -31.5 dB sub-floor & shell decay | `3.150 s` (142 ms floor impact + 3.01 s hardwood court decay) | Brighter hollow rubber bounce (+1.0 st, +4.5 dB @ 760 Hz) |
| `Ball_Ground_06.wav` | `BALL_BOUNCE_2 + VBALL_THUMP_2 (LP 2.4k) + SWISH_DEEP_6` | Floor transient +1.0 dB (0.17 ms atk) | Pitch +0.4/+0.5 st; +1.2 dB @ 135 Hz, +3.3 dB @ 640 Hz; LP 6400 Hz | Dry floor bounce + `VBALL_THUMP_2` @ -2.5 dB | Core tau 27 ms -> -34.5 dB subtle floor decay | `3.080 s` (118 ms floor impact + 2.96 s subtle court decay) | Dry single rally bounce (tight 27 ms core into subtle sub-floor decay) |
| `Ball_Ground_07.wav` | `BALL_BOUNCE_2 + COURT_BOUNCE_1 (LP 2.4k) + SWISH_DEEP_6` | +0.6 dB transient, +0.5 ms soft roll | Pitch +1.6/+1.4 st; +0.4 dB @ 160 Hz, +3.7 dB @ 720 Hz; LP 6200 Hz | Light bounce @ -5.2 dBFS peak | Core tau 24 ms -> -34.5 dB gentle floor decay | `3.060 s` (108 ms floor impact + 2.95 s subtle court decay) | Light secondary post-impact bounce (-5.2 dBFS peak, gentle court ring) |
| `Ball_Ground_08.wav` | `COURT_BOUNCE_1 + BALL_BOUNCE_2 + (+68 ms reb) + SWISH_DEEP_6` | Floor transient +1.2 dB (0.15 ms atk) | Pitch +0.6/+1.2 st; +2.0 dB @ 125 Hz, +3.9 dB @ 660 Hz; LP 6800 Hz | Court thud + `BALL_BOUNCE_2` @ -2.0 dB | Core tau 44 ms + +68 ms rebound -> -31.5 dB floor decay | `3.380 s` (210 ms double-bounce + 3.17 s hardwood court decay) | Natural double-rebound court roll (+68 ms secondary bounce @ -9.5 dB) |

---

## Report E — Automated Quality Assurance & Mandatory Duration Audit (Phase 10)

### E.1 Global Validation Summary (`Tools/audio_validation.py` -> `Reports/QA_RESULTS.csv` & `Reports/AUDIO_DURATION_AUDIT.csv`)
- **Total Assets Generated:** `40` (`32` mandatory Spike + `8` supplemental Ball_Ground)
- **Validation Result:** **`40 PASSED / 0 FAILED`**
- **Minimum Observed Duration:** **`3.040 s`** (`Spike_Light_06.wav`, `Spike_06.wav`) — strictly `>= 3.000 s`
- **Maximum Observed Duration:** **`3.480 s`** (`Spike_Strong_04.wav`)
- **Anti-Zero-Padding Verification:** `40 / 40` files verified to carry continuous, monotonically decaying acoustic tail energy (`0.5–1.5 s RMS > 1.5–2.5 s RMS > 2.5–2.9 s RMS > -79 dBFS`; max interior digital zero run `0.08 – 2.25 ms`).
- **Format, Clipping & Uniqueness:** `100%` `WAV/PCM_24`, `48,000 Hz`, Mono; `0` clipped samples (`max peak = -0.60 dBFS`); `0.000000` boundary sample magnitude; `40` unique SHA-256 hashes; max within-category cross-correlation `0.4010` (`Spike`), `0.5071` (`Spike_Medium`), `0.7640` (`Spike_Strong`), `0.8303` (`Spike_Light`), `0.8593` (`Ball_Ground`).

### E.2 Category Summary Metrics

| Output Family | Count | Duration Range (s) | Mean Peak (dBFS) | Mean `50 ms` Impact RMS (dBFS) | Mean Strike Rise `25->100%` (ms) | Mean Core `-20 dB` Decay (ms) | Mean Tail (s) | Mean `220 ms` Centroid (Hz) | Energy `L / M / H` | Max XCorr |
|---|---:|---|---:|---:|---:|---:|---:|---:|---|---:|
| **`Spike_Light`** | `8` | `3.040 – 3.220` | `-5.97` | **`-25.10`** | `0.16` | `12.8` | `3.099` | `868.9` | **`5.6%`** `/ 85.7% / 8.7%` | `0.8303` |
| **`Spike_Medium`** | `8` | `3.080 – 3.300` | `-2.70` | **`-19.68`** | `0.15` | `31.6` | `3.154` | `595.8` | **`27.9%`** `/ 67.9% / 4.2%` | `0.5071` |
| **`Spike_Strong`** | `8` | `3.180 – 3.480` | `-0.85` | **`-12.68`** | `0.09` | `84.1` | `3.250` | `594.4` | **`68.4%`** `/ 24.9% / 6.7%` | `0.7640` |
| **`Spike` (Fast)** | `8` | `3.040 – 3.200` | `-1.20` | `-18.85` | **`0.07`** | **`28.8`** | `3.085` | **`2789.3`** | `3.7% / 53.5% /` **`42.9%`** | **`0.4010`** |
| **`Ball_Ground`** | `8` | `3.060 – 3.440` | `-2.74` | `-17.00` | `0.48` | `63.5` | `3.171` | `291.3` | **`67.9%`** `/ 31.4% / 0.7%` | `0.8593` |

### E.3 Mandatory 40-File Duration Audit Table (Full CSV at `Reports/AUDIO_DURATION_AUDIT.csv`)

| Filename | Duration (s) | Attack (ms) | Tail (s) | Duration status |
|---|---:|---:|---:|---|
| `Spike_Light_01.wav` | `3.080` | `0.33` | `3.068` | `PASS (>= 3.00 s, active acoustic tail)` |
| `Spike_Light_02.wav` | `3.050` | `0.08` | `3.040` | `PASS (>= 3.00 s, active acoustic tail)` |
| `Spike_Light_03.wav` | `3.180` | `0.17` | `3.167` | `PASS (>= 3.00 s, active acoustic tail)` |
| `Spike_Light_04.wav` | `3.220` | `0.10` | `3.196` | `PASS (>= 3.00 s, active acoustic tail)` |
| `Spike_Light_05.wav` | `3.060` | `0.06` | `3.048` | `PASS (>= 3.00 s, active acoustic tail)` |
| `Spike_Light_06.wav` | `3.040` | `0.19` | `3.034` | `PASS (>= 3.00 s, active acoustic tail)` |
| `Spike_Light_07.wav` | `3.120` | `0.19` | `3.105` | `PASS (>= 3.00 s, active acoustic tail)` |
| `Spike_Light_08.wav` | `3.160` | `0.33` | `3.136` | `PASS (>= 3.00 s, active acoustic tail)` |
| `Spike_Medium_01.wav` | `3.160` | `0.21` | `3.123` | `PASS (>= 3.00 s, active acoustic tail)` |
| `Spike_Medium_02.wav` | `3.120` | `0.06` | `3.063` | `PASS (>= 3.00 s, active acoustic tail)` |
| `Spike_Medium_03.wav` | `3.260` | `0.40` | `3.223` | `PASS (>= 3.00 s, active acoustic tail)` |
| `Spike_Medium_04.wav` | `3.300` | `0.21` | `3.261` | `PASS (>= 3.00 s, active acoustic tail)` |
| `Spike_Medium_05.wav` | `3.140` | `0.27` | `3.124` | `PASS (>= 3.00 s, active acoustic tail)` |
| `Spike_Medium_06.wav` | `3.080` | `0.19` | `3.057` | `PASS (>= 3.00 s, active acoustic tail)` |
| `Spike_Medium_07.wav` | `3.200` | `0.35` | `3.178` | `PASS (>= 3.00 s, active acoustic tail)` |
| `Spike_Medium_08.wav` | `3.240` | `1.17` | `3.207` | `PASS (>= 3.00 s, active acoustic tail)` |
| `Spike_Strong_01.wav` | `3.340` | `0.42` | `3.293` | `PASS (>= 3.00 s, active acoustic tail)` |
| `Spike_Strong_02.wav` | `3.280` | `0.44` | `3.187` | `PASS (>= 3.00 s, active acoustic tail)` |
| `Spike_Strong_03.wav` | `3.420` | `0.44` | `3.349` | `PASS (>= 3.00 s, active acoustic tail)` |
| `Spike_Strong_04.wav` | `3.480` | `0.42` | `3.341` | `PASS (>= 3.00 s, active acoustic tail)` |
| `Spike_Strong_05.wav` | `3.260` | `0.06` | `3.162` | `PASS (>= 3.00 s, active acoustic tail)` |
| `Spike_Strong_06.wav` | `3.180` | `0.10` | `3.080` | `PASS (>= 3.00 s, active acoustic tail)` |
| `Spike_Strong_07.wav` | `3.360` | `0.17` | `3.300` | `PASS (>= 3.00 s, active acoustic tail)` |
| `Spike_Strong_08.wav` | `3.400` | `0.06` | `3.288` | `PASS (>= 3.00 s, active acoustic tail)` |
| `Spike_01.wav` | `3.100` | `0.21` | `3.055` | `PASS (>= 3.00 s, active acoustic tail)` |
| `Spike_02.wav` | `3.060` | `0.46` | `3.029` | `PASS (>= 3.00 s, active acoustic tail)` |
| `Spike_03.wav` | `3.160` | `0.21` | `3.127` | `PASS (>= 3.00 s, active acoustic tail)` |
| `Spike_04.wav` | `3.200` | `0.21` | `3.153` | `PASS (>= 3.00 s, active acoustic tail)` |
| `Spike_05.wav` | `3.080` | `0.23` | `3.055` | `PASS (>= 3.00 s, active acoustic tail)` |
| `Spike_06.wav` | `3.040` | `0.04` | `3.011` | `PASS (>= 3.00 s, active acoustic tail)` |
| `Spike_07.wav` | `3.120` | `0.06` | `3.107` | `PASS (>= 3.00 s, active acoustic tail)` |
| `Spike_08.wav` | `3.180` | `0.08` | `3.144` | `PASS (>= 3.00 s, active acoustic tail)` |
| `Ball_Ground_01.wav` | `3.220` | `0.15` | `3.168` | `PASS (>= 3.00 s, active acoustic tail)` |
| `Ball_Ground_02.wav` | `3.360` | `2.04` | `3.320` | `PASS (>= 3.00 s, active acoustic tail)` |
| `Ball_Ground_03.wav` | `3.440` | `1.33` | `3.333` | `PASS (>= 3.00 s, active acoustic tail)` |
| `Ball_Ground_04.wav` | `3.200` | `0.12` | `3.150` | `PASS (>= 3.00 s, active acoustic tail)` |
| `Ball_Ground_05.wav` | `3.150` | `0.17` | `3.132` | `PASS (>= 3.00 s, active acoustic tail)` |
| `Ball_Ground_06.wav` | `3.080` | `0.17` | `3.059` | `PASS (>= 3.00 s, active acoustic tail)` |
| `Ball_Ground_07.wav` | `3.060` | `0.17` | `3.030` | `PASS (>= 3.00 s, active acoustic tail)` |
| `Ball_Ground_08.wav` | `3.380` | `0.15` | `3.174` | `PASS (>= 3.00 s, active acoustic tail)` |

### E.4 Perceptual Review & Known Limitations
- **Multimodal Perceptual Playback (`PASSED`):** Direct playback review was conducted on the `>= 3.00 s` masters (`Spike_Light_01`, `Spike_Medium_01`, `Spike_Strong_01`, `Spike_Strong_04`, `Spike_01`, `Spike_02`, `Ball_Ground_01`, `Ball_Ground_08`). Each file retains its crisp, immediate initial strike (`Light` soft feint, `Medium` balanced strike, `Strong` heavy chest-punch slam, `Spike` razor-sharp dry snap, `Ball_Ground` hardwood bounce) while transitioning seamlessly into a natural, non-intrusive indoor gymnasium tail through `3.04–3.48 s` with zero clicks or cutoffs.
- **Known Limitations:** (1) Video 1 (`WLK8rflHY4E`) contained continuous Vietnamese TTS narration and external *Limbus Company* BGM, so reference cluster targets were anchored to the clean un-narrated gameplay rallies in Videos 2 (`p4iA_UXzXsI`) and 3 (`Ic18UUpRFMQ`). (2) No pre-existing on-disk `Spike_Medium_*.wav` assets existed in `Unity/TheSpike/My project/Assets` (`BallFeedbackPresenter.cs` synthesizes procedural runtime clips; `Assets/Resources/Audio/BoomJump.wav` was preserved untouched). All 40 Unity-ready WAVs are delivered cleanly under `Y:\Learn\ProjectTotNghiep\VolleyballAudioProduction\Output\`.

# Phase 1, 2 & 4 — Reference Video Acoustic Analysis & Project Baseline Report

## 1. Reference Videos Inspected (Phase 1.1 & 1.2)

All three YouTube reference videos were downloaded into temporary scratch storage (`48 kHz`, `24-bit` mono PCM working files) using `yt-dlp` and `ffmpeg` (`v9.0.2`), analyzed via Harmonic-Percussive Source Separation (`librosa.decompose.hpss`, `n_fft=1024`, `hop_length=256`) and broadband transient peak detection, and perceptually audited via multimodal audio playback. **Zero reference audio samples are copied or redistributed into the production deliverables.**

| Video ID | Reference URL | Title & Context | Duration | Audio Mix Quality & Usability |
|---|---|---|---:|---|
| `WLK8rflHY4E` | https://www.youtube.com/watch?v=WLK8rflHY4E | *The Spike:Cross — League 15 (Lucas & Raul)* | `75.0 s` | **Heavily contaminated:** Continuous Vietnamese TTS voiceover (`400–850 Hz` glottal formants) + foreground *Limbus Company* boss OST mask nearly all impacts (`20` speech-contaminated events flagged & rejected). Retained for negative-control documentation only. |
| `p4iA_UXzXsI` | https://www.youtube.com/watch?v=p4iA_UXzXsI | *All S+ Rank Character VS Yeonkoung Kim EX (S+) Hard Mode* | `725.0 s` | **Clean gameplay rallies (no voiceover):** Cinematic BGM sits beneath high-SNR percussive ball contacts across diverse attackers, providing clean `Light` feints, `Strong` heavy spikes, `Fast` sharp strikes, and `Ground` landings. |
| `Ic18UUpRFMQ` | https://www.youtube.com/watch?v=Ic18UUpRFMQ&t=11s | *Best Team for Beating Raul in Phantom League* (`t >= 11s`) | `1108.0 s` | **Highest clarity in-game SFX:** Zero narration and low-level BGM across 7 chaptered matches (`Valentia Spike`, `Seonrim High`, `Leon Jump Serve`, etc.), capturing clean `Medium` controlled spikes, `Fast` lightning snaps, `Ground` floor rebounds, Boom Jumps, and Raul's signature Phantom League ability outliers. |

---

## 2. Character-Specific Outlier Filtering (Phase 1.3)

Across `159` high-prominence impulsive events detected across all three videos (`Tools/audio_analysis.py`), unsupervised acoustic feature thresholds separated **normal physical volleyball impacts (`81` events across 5 target classes)** from **non-baseline outliers (`78` events across 3 exclusion classes)**:

1. **Raul / S+ Phantom League Signature Ability Outliers (`56` events excluded, e.g., `REF3_74` @ `10:48.464`, `REF3_04` @ `00:21.165`, `REF3_50` @ `05:14.003`):**
   - **Measured signature:** Exaggerated post-impact sub-bass warp/growl (`late_sub_tail_ratio > 0.58` in `+110..+260 ms` low-pass `<220 Hz` relative to core RMS) combined with elongated cinematic slow-motion tails (`mean audible duration = 270.3 ms`, `decay = 76.5 ms` on `REF3_74`).
   - **Perceptual verification:** Audibly confirmed at `02:47–02:50` and `10:48` of `Ic18UUpRFMQ` as a pitch-warped, synthetic sub-bass roar layered onto Raul's Phantom League spikes. Excluded so the general spike family remains physically grounded.
2. **Boom Jump Sneaker-Squeak Takeoff Cues (`2` curated exemplars excluded from spike baseline, e.g., `REF3_38` @ `03:58.070`, `REF3_44` @ `04:46.587`):**
   - **Measured signature:** High-Q narrowband friction chirp in `2250–3450 Hz` (`squeak_ratio = 0.456–0.543`, `centroid = 1986–2371 Hz`) immediately preceding floor takeoff boom. Logged strictly as a separate non-spike reference.
3. **Narration & External OST Contamination (`20` events excluded in `WLK8rflHY4E`, e.g., `REF1_11` @ `00:32.073`, `REF1_20` @ `01:09.387`):**
   - **Measured signature:** Harmonic-dominant speech plosives (`perc_to_harm_db < 4.5 dB` or narrowband `BW < 850 Hz` with `<3.5%` HF energy above `2.5 kHz`). Excluded to prevent speech formants from biasing spectral targets.

---

## 3. Waveform, Envelope & Spectral Structure Analysis (Phase 2.1 – 2.3)

Comparison plots generated directly from the 48 kHz isolated reference events are saved in:
- `References/waveform_comparison.png` — Peak-normalized waveforms (`[-1, +1]`, `-20..+220 ms`) paired with `2.5 ms` short-time RMS energy curves (`0..-48 dB`, `-20 dB` decay reference).
- `References/spectrogram_comparison.png` — `0 dB` peak-normalized Hann FFT magnitude spectra (`40 Hz–12 kHz`, log-frequency) paired with `512`-point (`1.33 ms` hop) STFT spectrograms (`0..-45 dB`).
- Normalization rationale: Because YouTube videos apply differing master bus limiters and BGM beds, peak-normalizing each isolated impact window (`0 dB` spectral peak / `1.0` waveform peak) while annotating true unnormalized `Peak dBFS` and `RMS dBFS` allows objective comparison of **envelope geometry, crest sharpness, and spectral balance** without loudness bias.

### 3.1 Cluster Summary Metrics Across Accepted Reference Events

| Target Cluster | Measured Events | Mean Raw Peak (dBFS) | Mean Attack `10->100%` (ms) | Rep. `-20 dB` Decay (ms) | Mean Crest Factor (dB) | Rep. Centroid (Hz) | Low `<250 Hz` (%) | Mid `0.25–2.5 kHz` (%) | High `>2.5 kHz` (%) |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| **Spike Light (Feint)** | `9` | `-2.57` (rep `-6.83`) | `0.34` | `23.2` (mean) | `21.53` | `763.0` (`1103.8` mean) | `18.5%` | `68.4%` | `13.0%` |
| **Spike Medium (Baseline)** | `36` | `-1.01` (rep `-0.31`) | `0.35` | `29.5` (rep) | `15.84` | `900.3` (`1368.1` mean) | `23.0%` | `63.8%` | `13.2%` |
| **Spike Strong (Heavy)** | `5` | `-1.84` (rep `-2.36`) | `0.73` | `46.8` (`109.7` mean) | `14.76` | `1383.7` (`1218.6` mean) | **`43.7%`** (`51.4%` rep) | `41.0%` | `15.4%` |
| **Spike (Fast / Sharp)** | `12` | `-1.78` (rep `-5.64`) | `0.55` (`0.25` rep) | `23.8` (mean) | **`16.24`** (`19.92` rep) | **`5922.2`** | `11.8%` | `14.3%` | **`73.9%`** |
| **Ball-Ground Impact** | `19` | `-2.08` (rep `-0.28`) | `0.67` (`0.33` rep) | `38.6` (rep) | `14.07` | `840.9` (`833.4` mean) | **`53.0%`** | `36.0%` | `11.0%` |

### 3.2 Impact Structure Hypothesis Evaluation (`Transient -> Body -> Decay`)

1. **A. Transient (`0.25 – 1.4 ms`):**
   - Confirmed across all accepted spike classes: physical hand-to-ball contact reaches peak amplitude in sub-millisecond to `~1.4 ms` onset.
   - `Fast` (`Spike`) exhibits a razor-sharp broadband whip/snap click (`>70%` energy above `2.5 kHz`, `Crest = 16.2–19.9 dB`), whereas `Light` has a softer open-finger tap (`6%–13%` HF) and `Strong` has a broader `0.6–1.4 ms` compressed leather-slap onset.
2. **B. Body (`4 – 45 ms`):**
   - `Light` is hollow and mid-focused (`68.4%` in `250–2500 Hz`, minimal `<150 Hz` weight).
   - `Medium` balances mid-band rubber contact (`63.8%` mid) with moderate low-mid warmth (`23.0%` `<250 Hz`, centered around `180–240 Hz` and `750–1100 Hz`).
   - `Strong` shifts dramatic energy into `<250 Hz` (`43.7%` cluster mean, `51.4%` on `REF2_34` with a prominent `195–220 Hz` punch peak + `90–130 Hz` chest thud), proving **perceived strength comes from low-mid acoustic mass and body density rather than peak clipping**.
3. **C. Decay (`18 – 110 ms`):**
   - Normal court spikes are **dry and compact** (`-20 dB` decay in `19–30 ms` for `Light`/`Fast`/`Medium`, `47–110 ms` for `Strong` punch resonance), without cavernous hall reverb tails.
4. **D. Perceived Speed vs. Perceived Weight (`Fast Spike` vs. `Strong Spike`):**
   - Objective proof that **louder does NOT mean faster**: `REF3_20` (`Fast`, `-5.64 dBFS` raw peak) sounds substantially faster than `REF2_34` (`Strong`, `-2.36 dBFS`) because of (1) higher crest factor (`19.9 dB` vs `18.2 dB` / `14.8 dB` mean), (2) concentrated `2.5–9 kHz` initial skin-on-leather snap (`73.9%` HF vs `15.4%`), (3) lean low-end (`11.8%` vs `43.7%` `<250 Hz`) avoiding sluggish low-frequency group delay, and (4) tighter `-20 dB` decay (`23.8 ms` mean vs `109.7 ms` mean).
5. **E. Ball-Ground Collision (`Ground`):**
   - Distinct from hand-to-ball spikes: dominated by `<250 Hz` court-floor thump (`53.0%` low energy, centroid `833 Hz`) coupled with hollow rubber shell ring (`480–950 Hz`) and natural secondary floor rebound peaks at `+59..167 ms` (`+72.6 ms` on `REF3_72`). Kept strictly separate from hand-contact spike assets.

---

## 4. Existing Project Audio Discovery & Baseline Profile (Phase 4)

A narrowly scoped audio inspection of `Unity/TheSpike/My project/Assets` established:
1. **On-disk audio folder:** `Assets/Resources/Audio/` currently contains **one** `.wav` asset: `BoomJump.wav` (`44.1 kHz`, `16-bit PCM`, Stereo, `2000.0 ms`, Peak `0.00 dBFS`, RMS `-10.68 dBFS`, Centroid `75.4 Hz`; `BoomJump.wav.meta` uses default `AudioImporter` `loadType: 0` DecompressOnLoad, Vorbis quality `1.0`). `BoomJump.wav` is preserved `100%` untouched.
2. **Existing Spike Medium & Ground baseline:** No pre-rendered `Spike_Medium_*.wav` or `Ball_Ground_*.wav` files existed on disk prior to this production task. Instead, `BallFeedbackPresenter.cs` (`L1630–1632`) currently synthesizes procedural in-memory `AudioClip`s at runtime:
   - **Spike baseline (`P04 Iron Spike Clang`):** `22,050 Hz`, Mono, `140.0 ms`, Peak `-0.22 dBFS`, RMS `-13.56 dBFS`, Attack `0.45 ms`, Decay `96.0 ms`, Spectral Centroid `852.8 Hz` (`Low 1.1% / Mid 95.5% / High 3.4%`).
   - **Acoustic consistency bridge:** Notice the existing runtime spike baseline (`Centroid = 852.8 Hz`, `140 ms` compact envelope, `-13.6 dBFS` RMS) aligns closely in mid-band center-of-gravity (`~850–1150 Hz`) and compact duration (`95–155 ms`) with our measured YouTube `Spike Medium` cluster (`Rep. Centroid = 900.3 Hz`, `Mean = 1368 Hz`), while lacking `<250 Hz` physical ball weight (`1.1%` vs `23–38%`) and `>2.5 kHz` real palm-leather transient detail (`3.4%` vs `13.2%`). Our new `Spike_Medium_01..08.wav` family preserves that `~900–1350 Hz` mid-band anchor and `~110–155 ms` compact envelope while upgrading to genuine 48 kHz / 24-bit layered CC0 physical ball/palm recordings—without modifying `BallFeedbackPresenter.cs` or overwriting any existing project file.

---

## 5. Representative Curated Events Table (Excerpt — Full `36` Rows in `References/selected_events.csv`)

| Event ID | Reference Video | Timestamp | Class | Peak (dBFS) | Attack (ms) | `-20 dB` Decay (ms) | Centroid (Hz) | Duration (ms) | Sound Texture | Accepted? | Reason |
|---|---|---:|---|---:|---:|---:|---:|---:|---|---|---|
| `REF2_41` | `https://www.youtube.com/watch?v=p4iA_UXzXsI` | `08:10.599` | `Light` | `-6.83` | `0.25` | `52.15` | `763.0` | `270.4` | Soft open-palm feint/tip tap, hollow mid-band rubber contact | **Yes** | Representative Light spike / feint cluster |
| `REF3_54` | `https://www.youtube.com/watch?v=Ic18UUpRFMQ&t=11s` | `05:29.824` | `Medium` | `-0.31` | `0.25` | `29.46` | `900.3` | `30.6` | Balanced palm-to-ball slap, controlled mid-low body | **Yes** | Representative Medium controlled spike baseline |
| `REF2_34` | `https://www.youtube.com/watch?v=p4iA_UXzXsI` | `05:35.976` | `Strong` | `-2.36` | `0.25` | `46.81` | `1383.7` | `223.8` | Dense punchy leather-thwack, `51.4%` `<250 Hz` weight | **Yes** | Representative heavy Strong spike cluster |
| `REF3_10` | `https://www.youtube.com/watch?v=Ic18UUpRFMQ&t=11s` | `00:47.981` | `Strong` | `0.00` | `0.73` | `90.44` | `1223.4` | `270.5` | Heavy chest-punch spike + court resonance | **Yes** | Representative heavy Strong spike cluster |
| `REF3_20` | `https://www.youtube.com/watch?v=Ic18UUpRFMQ&t=11s` | `02:04.823` | `Fast` | `-5.64` | `0.25` | `36.67` | `10125.0` | `270.3` | Ultra-crisp whip-snap palm contact, high-clarity crack | **Yes** | Representative fast/sharp Spike cluster |
| `REF2_08` | `https://www.youtube.com/watch?v=p4iA_UXzXsI` | `00:53.907` | `Fast` | `-0.44` | `0.25` | `46.17` | `5632.2` | `48.8` | Rapid high-velocity palm snap, minimal low boom | **Yes** | Representative fast/sharp Spike cluster |
| `REF3_72` | `https://www.youtube.com/watch?v=Ic18UUpRFMQ&t=11s` | `10:37.645` | `Ground` | `-0.28` | `0.33` | `38.60` | `840.9` | `166.0` | Hardwood court thud + rubber resonance (`+73 ms` rebound) | **Yes** | Representative ball-ground collision |
| `REF3_22` | `https://www.youtube.com/watch?v=Ic18UUpRFMQ&t=11s` | `02:24.505` | `Ground` | `-11.08` | `0.85` | `13.23` | `310.6` | `17.9` | Soft secondary court bounce (`75.2%` `<250 Hz`) | **Yes** | Representative light ground bounce |
| `REF3_74` | `https://www.youtube.com/watch?v=Ic18UUpRFMQ&t=11s` | `10:48.464` | `Outlier-Raul` | `-0.24` | `0.29` | `76.54` | `688.4` | `273.5` | Exaggerated pitch-warped sub-bass roar & slow-mo tail | **No** | Excluded character-specific Raul outlier |
| `REF3_38` | `https://www.youtube.com/watch?v=Ic18UUpRFMQ&t=11s` | `03:58.070` | `Outlier-BoomJump` | `-5.42` | `0.25` | `22.90` | `2370.9` | `271.1` | High-Q sneaker squeak (`2.4–3.1 kHz`) + takeoff thump | **No** | Excluded Boom Jump friction cue |
| `REF1_11` | `https://www.youtube.com/watch?v=WLK8rflHY4E` | `00:32.073` | `Outlier-Contaminated` | `-0.24` | `0.71` | `38.21` | `587.4` | `41.7` | Spike masked by Vietnamese TTS voiceover & OST | **No** | Excluded narration/OST contamination |

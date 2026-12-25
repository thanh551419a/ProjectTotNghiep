# Technical & Architectural Audit — Project 1: Volley Ace 2D / The Spike Cross Remastered (`ProjectTotNghiep`)

- **Audit Role:** Senior Game Programmer (C++ / C# / Unity / Engine Architecture) & Technical Auditor
- **Workspace Path:** `Y:\Learn\ProjectTotNghiep`
- **Audited Repositories & Branches:**
  - `core-os-lib`: `core-os-lib` (`HEAD`), `Code` (`29` pre-refactor hand-written commits, `2026-06-01` → `2026-09-18`), `main` (`27` commits), `remotes/origin/feat/dong` (`Lại Duy Đông` ML branch)
  - `presentation layer`: `Unity` (`HEAD`), `Code` (initial Unity integration `2026-09-10`)
  - Root workspace & sub-repos: `main`, `AI`, `Document`
- **Shipped / Packaged Builds Verified on Disk:**
  - Windows x64 Standalone (`Release/PC/VolleyAce2D.exe` + `SpikeCrossCore.dll`, plus C++20 `axmol-client` `SpikeAxmolClient.exe`)
  - Android ARM64 IL2CPP (`GooglePlayReleasePreparation/.../*.aab` & `*.apk`, package `com.volleyace.sports2d`, `libSpikeCrossCore.so`)
  - Headless Native CLI Runners (`MatchRunner`, `ReplayRunner`, `P02InputContractTest`, `.NET` `UnityDecoderHarness`)

---

## 1. Product Scope & Objective

**Volley Ace 2D** (*The Spike Cross Remastered*) is a 2D side-view competitive volleyball action game inspired by *The Spike*, engineered around a strict **Engine-Agnostic Deterministic Simulation Core** in C++20 paired with a **Unity 6 Cross-Platform Presentation & Meta-Game Client**, a **Private HTTPS/MongoDB Match-Telemetry Pipeline**, and an **Imitation-Learning (`DAgger` + Random Forest) Bot Subsystem**.

Unlike standard student Unity projects where physics, rules, UI, and input are coupled inside `MonoBehaviour.Update()` scripts, this project enforces a hard binary boundary:
1. **Gameplay Simulation Library (`core-os-lib`, C++20):** Owns 100% of game state, ECS storage, character kinematics, analytical parabolic ball trajectories, swept net/floor collision, volleyball rules, stamina/guard-break mechanics, rule-based AI, and embedded Random Forest inference. It compiles without any Unity, OpenGL, or OS windowing headers.
2. **Game Engine Client (`presentation layer`, Unity 6000.5.8f1 C#):** Acts strictly as an input adapter, C-ABI snapshot reader, 2D renderer/animator/VFX/audio presenter, 12-scene meta-progression shell (Tutorial, 8-stage PvE Campaign, staked PvP Arena simulation, Exhibition, Gacha, Team/Upgrade/Fusion), and 3-sink telemetry dispatcher.

---

## 2. Evolution Across Branches (`Code` vs `core-os-lib`) — Forensic Authorship Proof

A critical auditor check is distinguishing **what the candidate personally architected** versus **what teammates or AI coding assistants contributed later**.

### 2.1. Branch `Code` (`2026-06-01` → `2026-09-18`, Commit `e09bfa2`)
Inspection of the `29` commits on `Code` (100% authored by `thanh551419a` in Vietnamese before the November multi-agent refactor) proves that **Cao Minh Thành originally built the game inside Axmol Engine (C++20 fork of Cocos2d-x)** and personally designed the core architecture:
- **Sparse-Set ECS & Storage Split (`53a1e78`, `7425d29`):** Created `ComponentPool<T>`, persistent `ComponentStorage`, and ephemeral per-tick `IntentStorage` (`CharacterIntent`, `BallIntent`, `VelocityIntent`).
- **Two-Stage Intent Architecture (`1e8e531`):** Refactored raw input into `{ moveX, FinalIntent }` decoupled from physical state mutation.
- **Analytical Parabolic Volleyball Physics (`767b948`, `15f47d9`, `22b6cab`):** Hand-wrote `TrajectoryMath`, `TrajectoryUpdate`, `UpdateTrajectoryFromIntent`, `UpdateTrajectoryByCollision`, and `RallyStateUtils` for `Serve`, `Bump`, `Set`, and `Spike`.
- **Rule & System Separation (`9a22c00`, `7579920`):** Extracted `GameRuleEvaluationSystem` (`touchCount <= 3`, `stateFrame` rally lifecycle, court bounds), `FramePreparationSystem`, `JumpStartSystem`, `VelocityIntentSystem`, and `AIInputSystem` (`21ee1af`).
- **Data-Driven JSON Config (`dc8645e`) & Early Unity Bridge (`5e89138`, `a0b939b` on `2026-09-10`):** Integrated `RapidJson` (`CharacterStats.json`), CSV match logging (`e3d7d44`), and the first `SimulationDataTable` reader in Unity.

### 2.2. Branch `core-os-lib` (`2026-11` → `2026-12`)
During the graduation-thesis integration phase, the Axmol-coupled `AppDelegate`/`MainScene` wrapper was stripped out of `core-os-lib`, turning `core-os-lib` into a **zero-engine C++20 shared/static library** (`SimulationRuntime` + `SpikeNativeApi`) simultaneously powering:
1. **Unity 6000.5.8f1** (`SpikeCrossCore.dll` on Windows x64, `libSpikeCrossCore.so` on Android ARM64),
2. **Axmol Desktop Client** (`axmol-client/SpikeAxmolClient.exe`), and
3. **Headless C++ CLI Tools** (`MatchRunner` for 827× real-time ML data generation & `ReplayRunner` for deterministic verification).

---

## 3. Core Subsystems & Technical Deep-Dive

### 3.1. Custom Sparse-Set ECS & 16-Step (`4–6–6`) Data-Driven Pipeline
- **Storage Design:** `ComponentPool<T>` maps dense `EntityId` (`0..7`: 6 court slots `0..5` supporting 1v1 active and 3v3 layout, `6 = NET`, `7 = BALL`) using contiguous `std::vector<T>` data arrays and index lookup tables ($O(1)$ lookup/insert, cache-friendly iteration, zero pointer chasing, zero dynamic heap allocation during gameplay ticks).
- **Persistent vs Ephemeral Memory:**
  - `ComponentStorage` (15 pools): Holds authoritative cross-frame state (`PositionComponent`, `SizeComponent`, `BallTrajectoryComponent`, `JumpUpFrameComponent`, `CharacterActionStateComponent`, `MatchGameplayComponent`, `StaminaComponent`, etc.).
  - `IntentStorage` (3 pools): Cleared at Step 1 of every physics tick (`CharacterIntent`, `VelocityIntent`, `WorldImpactIntent`).
- **Linear 16-Step Pipeline inside `SimulationRuntime::Update(FIXED_DT)`:**
  - **Pre-Tick Gates:** Match-finished short-circuit (`SCORE_TO_WIN`) and Full-World Slow-Motion gate (`SLOW_MO_SPEED_DIVISOR`, latching button edges while freezing `_physicsTick` on non-physics display frames).
  - **Block 1 — Input & Intent Generation (Steps 1–4):** `IntentStorage::clear()` → `FramePreparationSystem` (serve formation & ball-in-hand lock when `stateFrame == 0`) → `PlayerInputSystem` / `AIInputSystem` / `AITrainingInputSystem` (maps `Input` + `button_mapping.json` + cooldowns + `>= 80%` jump-apex spike gate + 2-phase hold-`Bump` Attack Serve into `CharacterIntent`).
  - **Block 2 — Kinematics, Trajectory & Net Pre-Solve (Steps 5–10):** `UpdateCharacterActionStateSystem` (cooldown timers) → `JumpStartSystem` (stat-scaled `jumpUpTime` & world impact) → `GetPositionData(cache[8])` → `UpdateTrajectoryFromIntent` (AABB strike test, parabolic `(a, b, c, speed)` solver, stamina/guard-break shank, slow-mo trigger) → `UpdateTrajectoryByCollision` (net Top/Side reflection) → `VelocityIntentSystem` (2-phase nonlinear jump curve + `0.10s` apex hang).
  - **Block 3 — State Commit & Rule Evaluation (Steps 11–16):** `ApplyJump` → `ApplyHorizontal` (court/net boundary clamps, 9m jump-serve rule, `750ms` Slide commitment) → `ApplyVertical` → `ApplyBallTrajectory` (sole writer of `ballPos`, swept thin-net segment clamp, 2-stage parabolic floor bounce) → `GameRuleEvaluationSystem` (`> 3` touches, in/out floor scoring, serve rotation, slow-mo cancel) → `_physicsTick++`.
- **Honest Architectural Critique (Already Identified in Code Review):** While entity positions strictly obey the deferred Block-3 commit pattern, `UpdateTrajectoryFromIntent` (Step 8) mutates `BallTrajectoryComponent`, `touchCount`, `CharacterActionStateComponent` cooldowns, and `StaminaComponent` directly in Block 2 before `UpdateTrajectoryByCollision` (Step 9) reads them. In interviews, framing the pipeline as a **Domain-Phased Deterministic ECS Pipeline** (rather than claiming pure functional immutability in Block 2) is 100% accurate and defensible.

### 3.2. Deterministic Simulation, Fixed Timestep & Headless Replay
- **Fixed Step:** `FIXED_DT = 1.0f / 60.0f` (`16.6667 ms`). Unity accumulates `Time.unscaledDeltaTime` (clamped at `maxStepsPerFrame = 8` to prevent spiral-of-death) and advances `StepSimulation`.
- **Render/Slow-Mo Decoupling:** `_frameNumber` increments on every `Step` call, whereas `_physicsTick` increments **only** when physics actually advances. Telemetry (`PveLogServerSink`) deduplicates by `_physicsTick`, guaranteeing zero duplicate frames during 1/6 or 1/10 slow-motion or victory freeze.
- **Bit-Exact Determinism:** Verified across 5 independent headless runs (`SHA-256` identical state trace) because simulation logic avoids `UnityEngine.Random`, variable `deltaTime`, and multi-threaded race conditions, using explicit `Sim_SeedRandom(uint32_t)`.

### 3.3. Gameplay Physics & Swept Thin-Net Collision Math
- **Analytical Parabolic Solver (`y = a*x^2 + b*x + c`):** Instead of Euler-integrating gravity impulses (which drift across frame rates and make exact target-landing AI/UX hard), ball flight is parameterized analytically by curvature `a`, slope `b`, apex/intercept `c`, and horizontal `speed = finalV0 * 0.04f`. `CalculateB` clamps `c >= ballPos.y` *after* applying `decreaseC` to prevent `sqrt` domain `NaN` errors.
- **Swept Segment vs Thin Net Handshake (`[1337.2, 1374.0]` px):** A high-speed spike (`> 120 km/h`) can cross the `36.8 px`-wide net in a single `1/60s` step (tunneling) or hit an upper-corner ambiguity. `ApplyBallTrajectory` computes the swept `[enterX, exitX]` interval against the net AABB and clamps the ball `±0.05 px` inside the hit face so `UpdateTrajectoryByCollision` (`overlapTop <= overlapSide`) deterministically resolves net-cord roll-overs vs side rebounds with zero corner deadlocks.
- **2-Stage Ground Bounce:** Stage 1 (`|speed| > 48.0f`) raises `c` proportionally; Stage 2 (`|speed| <= 48.0f`) decays `c` and `speed` smoothly into rolling until `stateFrame` resets the rally.

### 3.4. C++ Native Library & C-ABI Zero-GC Interoperability
- **Export Contract (`SpikeNativeApi.h`):** `extern "C"` C-ABI exporting 30+ lifecycle, stepping, config, live-tuning (`Sim_GetAttackServeConfigPtr`), controller-routing (`Sim_SetSideControllerModes`), and ML model hot-swap (`Sim_LoadSideAiModelBytes`) functions.
- **Binary Layout Locks (`#pragma pack(push, 4)` + 12 C++ `static_assert`s + C# `[StructLayout(LayoutKind.Sequential, Pack = 4)]`):**
  - `NativeInput`: **`36 bytes`** (movement + 12 action buttons + edge flags).
  - `NativeSimEntityData`: **`156 bytes`** (transform, velocity, flags, plus a `20-byte` type-discriminated union at `+124..+143`: `SimBallTrajectoryData` for `BALL` vs `SimCharacterPresentationData { animId, cooldownAction, cooldownRemainMs, cooldownDurationMs }` for characters).
  - `NativeSimData`: **`4,772 bytes`** (`8 × 156 B` active entities + match score/rally header + full debug mirror of all 15 ECS pools).
- **Zero-GC Unity Integration & Windows NTFS Shadow-Copy Hot-Reload:**
  - `SimulationDataTable` double-buffers `NativeSimData` (`current` / `previous`) as value-type structs across `P/Invoke` (`0 B` managed heap allocation per tick).
  - On Windows Editor, `SpikeNativeBridge.cs` detects updated `SpikeCrossCore.dll` timestamps, copies it to `Temp/SpikeNativeHotReload/SpikeCrossCore_hot_<ticks>_<seq>.dll`, and dynamically rebinds function pointers via Win32 `LoadLibrary`/`GetProcAddress`, eliminating Unity Editor restarts when iterating on C++!
  - Standalone `.NET` `UnityDecoderHarness` compiles the shared C# struct files outside Unity (`#if UNITY_5_3_OR_NEWER` guards) and validates `19/19` byte-offset invariants directly against the native binary.

### 3.5. Android Deployment, Telemetry (3 Sinks) & AI Runtime Integration
- **Android IL2CPP ARM64 Engineering:** Cross-compiled `libSpikeCrossCore.so` via Android NDK CMake; solved Android APK `jar:file://` `StreamingAssets` extraction into `persistentDataPath` so C++ `fopen`/`ifstream` can load JSON configs (`CharacterStats.json`, `button_mapping.json`) on physical phones; shipped signed Google Play `.aab` (`com.volleyace.sports2d`).
- **Three-Sink Client Telemetry:** Decoupled gameplay telemetry routing concurrently to:
  1. **Private VPS (`PveLogServerSink.cs`):** Batched `Start / Action (<= 1000 physics-deduped frames) / End` HTTPS JSON envelopes with local disk spool & exponential backoff retry.
  2. **Enterprise OpenUPM SDK (`com.trackinglog.sdk` v1.4.1):** Session/level lifecycle, 10 pipe-delimited `InvariantCulture` gameplay events, and 42 on-demand result metrics via `SetLevelResultProvider` (`0 B` per-frame dictionary allocation).
  3. **Enterprise Firebase Analytics (`DebugOnly` / `Production`):** 22 GA4-compliant meta/progression events isolated from personal Firestore/Auth.
- **Embedded C++ Random Forest Runtime (`AITrainingInputSystem.cpp` + `MlFeaturesV1.cpp`):** Evaluates 21 court-mirrored features through a flat binary decision-tree forest (`DefaultCompactForest.h` or runtime-loaded `SRF1`/`SPKM` `.srf`/`.bin`/Base64 models with in-engine Golden Test verification `<= 1e-4` error before atomic swap), supporting per-side runtime switching (`Player` / `BotRule` / `BotTrain`).

---

## 4. Verified Performance, Testing & Engineering Metrics

| Metric | Verified Value | Source / Verification Method |
| :--- | :--- | :--- |
| Native C++ Core Step Time | **`1.134 µs / tick`** (~`881,593 ticks/s`) | Release x64 micro-benchmark (`BAO_CAO_MERGED.md`, `MatchRunner`) |
| Full Match Headless Throughput (Bot vs Bot) | **`~49,605 ticks/s`** (**`827×` real-time** 60 Hz) | `MatchRunner` CLI benchmark |
| Determinism Verification | **`100%` bit-exact (`SHA-256` match across 5 runs)** | `MatchRunner` / `ReplayRunner` |
| Per-Tick Managed GC Allocation (Unity Bridge) | **`0 Bytes / tick`** | Value-type `Pack=4` `P/Invoke` + double-buffered `SimulationDataTable` |
| C-ABI Binary Contract Checks | **`12` C++ `static_assert`s + `19/19` `.NET` `UnityDecoderHarness` checks** | `SpikeNativeData.h`, `Tools/UnityDecoderHarness` (`69/69` fields across `15` pools) |
| Unity Automated Log-Only Acceptance Assertions | **`448 / 448 PASS` (`0 FAIL`)** | `P02`–`P05` automated test suites |
| Supported Build Targets | **Windows x64 (`.exe`), Android ARM64 (`.apk`/`.aab`), Axmol C++ (`.exe`), Linux/Win CLI** | Verified build artifacts on disk |

---

## 5. Strict Team & AI Contribution Boundary (Auditor Mandate)

| Subsystem | Primary Author | Candidate (`Cao Minh Thành`) Ownership Level | CV Rule |
| :--- | :--- | :--- | :--- |
| **C++20 Sparse-Set ECS, Intent/Component Split, Parabolic & Swept-Net Physics, Rule Engine, Rule-Based AI** | **Cao Minh Thành** (`29` pre-AI commits on `Code` + `core-os-lib`) | **100% Core Architect & Primary Implementer** | **MUST FEATURE PROMINENTLY** |
| **C-ABI Contract (`36B/156B/4772B`), P/Invoke Double-Buffer Bridge, Android NDK `.so` + `StreamingAssets` Pipeline, Axmol Client** | **Cao Minh Thành** (with AI agent acceleration on hot-reload & harness tests) | **Primary Owner (Must be ready to explain `#pragma pack(4)`, union offsets & `LoadLibrary` on whiteboard)** | **INCLUDE (High Recruiter Value)** |
| **Unity 6 12-Scene Client, Camera/VFX/Audio, Meta Economy, 3-Sink Client Telemetry Integration, Play Store AAB Packaging** | **Cao Minh Thành** (heavily accelerated by Codex/Antigravity agents in Nov–Dec 2026) | **Product Owner, Integrator & Gameplay Tuner** | **INCLUDE selectively (Focus on architecture, zero-GC bridge, pooling & telemetry integration; do NOT over-claim manual authorship of procedural audio synthesis math if AI wrote it)** |
| **C++ Runtime RF Evaluator (`AITrainingInputSystem`, `SRF1`/`SPKM` binary loader & Golden-Test verifier)** | **Lại Duy Đông** (ML model/features) + **Cao Minh Thành** (runtime side-switcher & `.srf`/Base64 hot-swap integration) | **Co-Integrator (Runtime C++/Unity side)** | **INCLUDE ONLY as "Integrated C++ runtime inference loader for teammate's trained Random Forest model"** |
| **Java 17 `LogApiServer` (`:8443`), MongoDB `8.0.38` Schema & Ubuntu VPS Administration** | **Chu Quang Vũ (`B22DCCN911`)** | **Client-side consumer (`PveLogServerSink.cs`) & VPS ops user only** | **DO NOT CLAIM SERVER IMPLEMENTATION** |
| **Python `spike_ai` `scikit-learn` Random Forest, `DAgger` Loop, 4-Tier Bot Training & Player Skill Classifier** | **Lại Duy Đông (`B22DCCN216`)** | **Provided C++ `MatchRunner` simulation core for training** | **DO NOT CLAIM PYTHON ML TRAINING PIPELINE** |

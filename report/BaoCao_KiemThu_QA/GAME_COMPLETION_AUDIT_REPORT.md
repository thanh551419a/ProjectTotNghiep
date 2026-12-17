# GAME COMPLETION AUDIT REPORT
**Project:** The Spike Cross Remastered (`ProjectTotNghiep`)  
**Audit Date:** 2026-12-06  
**Audit Mode:** Strictly Read-Only (0 source, asset, scene, prefab, config, or Git modifications; non-destructive C++, `.NET`, and live Unity Editor log-only test execution only)  
**Remaining Window:** < 3 Calendar Days to Indie Release Candidate  

---

## 1. Executive Summary

**The Spike Cross Remastered** is an architecturally disciplined 2D volleyball game built on an engine-independent **C++20 ECS deterministic simulation library** (`core-os-lib/Source/`) paired with a **Unity 6 (`6000.5.8f1` URP 2D) cross-platform presentation client** (`presentation layer/TheSpike/My project/`). It already implements a full 8-scene player journey (`MainMenu`, `PvECampaign`, `PvPArena`, `ShopScouting`, `PlayerManagement`, `PlayerUpgrade`, `InventoryVault`, and Gameplay `New Scene.unity`), JSON progression/settings persistence, 18 catalog athletes across 13 rarity tiers, 8 PvE stages, 6 simulated PvP wager rivals, a 60 Hz deterministic volleyball physics engine, Cinemachine dual-VCam framing, 8-channel polyphonic procedural audio, and a multi-tier automated test infrastructure.

However, live runtime verification via Unity Editor (`unityMCP`) and deep code inspection across both layers revealed **hard release blockers, active exploits, failing acceptance suites, and major player-facing polish gaps** that prevent shipping in its current state:

1. **Active Release Blockers & Exploits (P0):**
   - **Live In-Game Cheat Menu in Release Builds:** `ActionButtonLayoutController.cs:1472-1600` spawns the `⚡ RAM STATS` editor top-left in **all builds** (no `#if UNITY_EDITOR || DEVELOPMENT_BUILD`), letting players live-edit Player and Opponent `ATK/JMP/SPD/DEF` (`20..300`) directly in C++ RAM during staked PvP and PvE matches.
   - **Staked PvP Infinite-Retry Exploit:** Pressing `R` (`SpikeSimulationManager.cs:1210-1215`) or Pause -> `RESTART` (`SpikeGameplayHudPresenter.cs:661-670`) during a staked PvP match resets the score to `0-0` for free without forfeiting the escrowed Diamonds, while `← HOME` forfeits Diamonds with zero confirmation warning.
   - **Broken Build Script:** `Assets/Editor/GameBuilder.cs:12,24,72,163` hardcodes `New Scene.unity` only, **dropping all 7 Meta scenes** from scripted builds, and hardcodes local `y:\Learn\...` paths.
   - **Live Unity QA Failures & Scene Errors:** Running `Spike/Run Full QA Acceptance Suite (P02-P05)` in Unity Editor returned **`FAIL` (`totalFailed=5` in full suite; individual failures in `P02` [1], `P03` [3E/4P], `P04` [3E/3P]; `P05` passed `66/66`)**, plus **2 Missing Script errors on `MainMenu.unity/SpikeNightTicketCanvas`** and a **PlayMode URP `Renderer2D` RenderPass mismatch error**.
   - **Broken FTUE Auto-Trigger & Dev Copy:** `SpikeSimulationManager.cs:790-794` aborts tutorial auto-open whenever `SpikeMetaSession.IsMetaMatchActive == true` (which is **always true** when launching from `MainMenu`), leaving new players with zero onboarding; Step 7 (`line 161`) also contains Vietnamese developer text (*"...để dễ test"*) inside an English UI and spotlights non-existent BGM/SFX buttons.
   - **Release Metadata & Hygiene:** `ProjectSettings.asset` has `companyName: DefaultCompany`, Standalone ID `com.DefaultCompany.2D-URP`, zero app icons, default Unity splash, unguarded `F1`/`F2` diagnostics (`SimSnapshotDiagnosticsOverlay.cs:18-39`), stray `Assets/Plugins/x86_64/SpikeCrossCore.dll.locked_old`, 13 `_Recovery` scenes, and a `5440x2720` background texture (`15.49 MB`, exceeding 4096 mobile GPU limits).
2. **High-Impact Player Experience & Game Feel Deficiencies (P1):**
   - **Touch Players Never Get Slow-Mo Spikes:** C++ `TrajectoryUpdate.cpp:48-58` triggers slow-motion zoom **only** on `ActionState::Spike` (`JumpSpike`, keyboard `Space`), **never** on `SpikeLight`/`SpikeMedium`/`SpikeStrong` (the primary Touch HUD `DedicatedSpike` button).
   - **Broken `"SET / SRV"` Button & Dead `useTouchControls` Toggle:** UI Button 3 says `"SET / SRV"` (`P02ActionButtonBootstrap.cs:604`), yet maps only to `serve` (does nothing mid-rally); the Settings `"TOUCH + KEYS / KEYS ONLY"` toggle (`SpikeSettingsService.cs:18`) is never read by any gameplay script.
   - **Audio Thinness:** Only 1 disk `.wav` (`BoomJump.wav`); **0% pitch variation** across all SFX; `Serve`, `Set`, `NetHit`, `Land`, `Slide`, `Toss`, `Whistle`, `Score`, `UI Hover`, and `Popup` are completely silent; audio does not pause when the game is paused.
   - **Animation Clipping & Controller Debt:** `KnightJumping.anim` (`1.00s`) gets clipped at frame 11–12 by `JUMP_UP_TIME = 0.45s`; `KnightToss.anim` plays 33 frames straight through instead of holding frame 12 while charging; `KnightBump` lacks an `AnyState` transition; `KnightAnim.controller` has orphan/duplicate states.
   - **Meta UI Art Flatness:** All 18 athletes and 14 opponents render identical hardcoded hero/rival sprites on `MainMenu`, `PvE`, `PvP`, and `ShopScouting`.

With focused execution over `< 3` calendar days (prioritizing P0 release blockers first, then P1 sensory/feel wins), the game can move from its current **67 / 100** to an estimated **83–87 / 100 (Strong Indie Release Candidate)**.

---

## 2. Overall Completion Score

| Category | Score | Max | Assessment Rationale |
|---|---:|---:|---|
| Core Gameplay and Functional Completeness | 15 | 20 | Deterministic 60 Hz C++ ECS core (`SimulationNativeTest`, `SimulationArchTest`, `SimSnapshotCoverageTest [68/68]`, `UnityDecoderHarness [19/19]` all PASS). Penalized for dead `"SET / SRV"` mid-rally button, Exhibition auto-reset hiding victory, unimplemented Block/Double-Touch/Net-Fault rules, and `P02` Slide/rally test failures. |
| Game Feel and Player Feedback | 9 | 15 | Strong foundation (Cinemachine zoom, 48-dot serve preview, sonic floor ring, speed-proportional tilt, hand starburst, BoomJump rings/afterimages). Heavily penalized because Touch `SpikeLight/Medium/Strong` never trigger slow-mo zoom, zero tier escalation in shake/particles/SFX, `DedicatedSpike` fires on PointerUp latency, and live `P03`/`P04` camera/trail/km/h regressions exist. |
| Animation Quality | 6 | 10 | `Tossing.png` (33 sprites) & `Jumping.png` (26 sprites) imported cleanly (`0` CS errors), crisp centroid flip alignment. Penalized for `KnightJumping` (`1.0s`) clipping at `0.45s`, `KnightToss` lacking hold-12 behavior, `KnightBump` missing `AnyState` transition, orphan/duplicate controller states, and missing `Victory`/`Defeat`/`Block`/`Landing` animations. |
| Sound Effects, Music and Audio | 5 | 10 | 8-channel polyphonic SFX + 11 procedural Meta UI SFX + real-time `SpikeSettingsService` sync work cleanly. Penalized for only 1 real audio asset (`BoomJump.wav`), 0% pitch variation, silent `Serve`/`Set`/`NetHit`/`Slide`/`Land`/`Whistle`/`Score`/`Hover`, no AudioMixer/limiter, audio continuing during Pause, and `arenaBgmClip` loop-seam click risk. |
| Visual Effects and Presentation | 7 | 10 | Cohesive Night Ticket art direction, clean URP 2D court, sim-unit trail, 48-dot arc, cartoon starbursts. Penalized for near-identical gold hues across spike tiers, duplicate BoomJump floor rings, Vietnamese `OnGUI` `km/h` popup (`18 GUI.Label` calls), no landing/slide dust, no net ripple, no score celebration VFX, and hardcoded single character sprites across Meta menus. |
| UI/UX and Menu Polish | 7 | 10 | Polished 7-scene Meta UI with `NightTicketButtonFX`, `MetaModalEntranceAnimator`, `SpikeSceneSlideTransition`, `MetaSafeAreaFitter`, and `P05` `66/66 PASS`. Penalized for broken `Escape`/Back handling on scene-local modals, missing MainMenu Exit dialog, missing modal close animations, mixed EN/VI strings, uncalled `ShowAccountLevelUpModal`, and `MainMenu` Missing Scripts. |
| Game Flow and Progression | 7 | 10 | Full 8-scene loop, 18 characters, 8 PvE stages, 6 PvP rivals, upgrade/breakthrough/fusion economy. Penalized heavily for PvP `R`/Restart infinite-retry exploit, unconfirmed PvP Home forfeit, FTUE tutorial auto-open disabled in real play (`IsMetaMatchActive`), `v1` save migration bug, and silent wipe on corrupt JSON. |
| Performance and Stability | 8 | 10 | 60 Hz fixed timestep, IL2CPP ARM64, incremental GC, shadow-copy DLL hot-reload. Penalized for live URP `Renderer2D` PlayMode error, `Environment.GetEnvironmentVariable` & `BuildTraceSummary()` running at 60 Hz, `ReadPixels` first-frame hitches, `5440x2720` background texture, and unverified on-device Android profiling. |
| Release Readiness | 1 | 5 | Hard blockers: live `⚡ RAM STATS` cheat menu, unguarded `F1`/`F2` overlay, `DefaultCompany` / `com.DefaultCompany.2D-URP`, missing app icons, `GameBuilder.cs` dropping all 7 Meta scenes, stray `.dll.locked_old`, missing SIL OFL 1.1 font notices, and 5 failing QA acceptance assertions. |
| **Total (Provisional — Pending Android Hardware Check)** | **65** | **100** | **Functional game with strong engineering core, blocked from release by P0 hygiene/exploits/QA regressions and held back by sensory/UX polish gaps.** |

- **Score Interpretation:** `60–74` — Functional game requiring significant completion and polish.
- **Assessment Confidence:** **HIGH-MEDIUM** (High on static code, C++ native tests, `.NET` harness, and live Unity Editor `P02`–`P05` runs; Medium/Provisional only for physical Android device thermal/frame-pacing and human Game-Feel subjective tuning).
- **Important Unverified Areas:** Physical Android `arm64-v8a` `.apk` install/60 FPS profiling, touch ergonomics across 20:9 notched phones & 4:3 tablets, and end-to-end human playthrough of all 8 PvE stages.
- **Primary Factors Reducing the Score:** (1) P0 release blockers (`⚡ RAM STATS`, PvP Restart exploit, `GameBuilder.cs`, `DefaultCompany`/icons, `MainMenu` missing scripts, live `P02`/`P03`/`P04` test failures), (2) Disabled FTUE + EN/VI language leaks, (3) Silent core volleyball SFX & Touch spikes missing slow-mo zoom, (4) `KnightJumping`/`KnightToss`/`KnightAnim.controller` animation issues.
- **Estimated Post-3-Day Potential:** **83–87 / 100** (Strong Indie Release Candidate, pending human Play Mode + Android APK verification).

---

## 3. Project Architecture and Current Scope

- **Core Architecture (Verified from Codebase):**
  `UI / Keyboard / AI -> NativeSimInput (36B) -> CharacterIntent -> C++20 ECS Systems (60 Hz) -> Authoritative Components/State -> NativeSimData (4772B, 4×156B Entities) -> SimulationDataTable (SoA Double Buffer) -> Unity Micro-Consumers`
- **Technology Stack:**
  - **Authoritative Simulation:** C++20 (`core-os-lib/Source/`), CMake + MSVC (`build_win64/Release/SpikeCrossCore.dll`, SHA256 `47DB6740...785A9D7C`) and Ninja + Unity NDK (`build_android_arm64/libSpikeCrossCore.so`, SHA256 `C217B148...`).
  - **Presentation Client:** Unity `6000.5.8f1`, URP 2D (`UniversalRP.asset` + `Renderer2D.asset`), Cinemachine `3.1.6`, TextMeshPro, uGUI + legacy IMGUI (`OnGUI` overlays).
  - **Target Platforms:** Windows `x86_64` Standalone and Android `arm64-v8a` (IL2CPP, Min SDK 26, Target SDK Auto `0`).
- **Entry Points & Scene Flow (`ProjectSettings/EditorBuildSettings.asset:7-31`):**
  - `0: Assets/Scenes/MainMenu.unity` (Entry) -> `1: PvECampaign.unity`, `2: PvPArena.unity`, `3: ShopScouting.unity`, `4: PlayerManagement.unity`, `5: PlayerUpgrade.unity`, `6: InventoryVault.unity` (routed via `SpikeSceneRouter` + `SpikeSceneSlideTransition`) -> `7: Assets/Resources/New Scene.unity` (Gameplay via `SpikeMetaSession.LaunchMatch`).
- **Intended Scope:** Standalone offline 1v1 volleyball indie game with rich single-player meta-progression (8 PvE stages, 6 simulated PvP wager rivals, 18 athletes, 13 rarities, Breakthrough `+5`, `3->1` Stone Fusion). 3v3 ECS slots (`1,2,4,5`) and online server hooks exist as architectural headroom, not active gameplay scope.
- **Architectural Boundaries (Non-Negotiable):**
  - `core-os-lib/Source/**` is authoritative for physics, hit legality, cooldowns, trajectories, and scores, and is **write-locked without an explicit Owner `ALLOW` token**.
  - C-ABI byte sizes (`36B` input, `156B` entity, `4772B` data, `#pragma pack(4)`) must remain invariant.
  - Files linked into standalone `.NET` `UnityDecoderHarness` (`SpikeNativeBridge.cs`, `SimulationDataTable.cs`) must guard all `UnityEngine` APIs inside `#if UNITY_5_3_OR_NEWER`.
  - Only `SimulationEntityReader` writes entity world Transforms.

---

## 4. Project Discovery and Audit Coverage

| System / Area | Files / Artifacts Verified | Method | Confidence |
|---|---|---|---|
| **C++20 Simulation & Rules** | `SimulationRuntime.cpp`, `GameRuleEvaluationSystem.cpp`, `AIInputSystem.cpp`, `PlayerInputSystem.cpp`, `UpdateTrajectoryFromIntent.cpp`, `FramePreparationSystem.cpp`, `ApplyIntentToComponent.h`, `TrajectoryUpdate.cpp`, `TrajectoryConfig.h`, `SystemConf.h`, `MatchRuleConfig.h`, `SpikeNativeApi.cpp` | Direct Read + Live Binary Runs | HIGH |
| **C++ & `.NET` Test Suites** | `SimulationNativeTest.exe`, `SimulationArchTest.exe`, `SimSnapshotCoverageTest.exe`, `P02InputContractTest.exe`, `UnityDecoderHarness` | Live Execution | HIGH |
| **Unity Bridge, Input & HUD** | `SpikeNativeBridge.cs`, `SimulationDataTable.cs`, `SimulationEntityReader.cs`, `SpikeSimulationManager.cs`, `SpikeInputAdapter.cs`, `P02ActionButtonBootstrap.cs`, `ActionButtonLayoutController.cs`, `SimSnapshotDiagnosticsOverlay.cs`, `UIButtonTest.cs` | Direct Read + Live `P02` Run | HIGH |
| **Meta Scenes, Economy & Save** | All 7 Meta Presenters, `SpikeMetaDataService.cs`, `SpikeMetaSession.cs`, `SpikeSettingsService.cs`, `SpikeSceneRouter.cs`, `SpikeSharedModalsPresenter.cs`, `SpikeTopHudBarView.cs`, `SpikeGameplayHudPresenter.cs`, `SpikeMatchResultOverlay.cs`, `SpikeMetaVisualFactory.cs`, `NightTicketButtonFX.cs`, `MetaModalEntranceAnimator.cs`, `SpikeSceneSlideTransition.cs`, `base_data.json`, `meta_config.json`, `settings_config.json`, `button_mapping.json` | Direct Read + Live `P05` Run (`66/66 PASS`) | HIGH |
| **Animation, Audio, VFX & Camera** | `CharacterAnimationBinder.cs`, `CharacterDirectionConsumer.cs`, `KnightAnim.controller`, all 12 `.anim` clips, `BallFeedbackPresenter.cs`, `SpikeMetaAudioController.cs`, `CameraFollow.cs`, `CourtLineRenderer.cs`, `BallShadowView.cs`, `BoomJump.wav` | Direct Read + Live `P03`/`P04` Runs | HIGH |
| **Build, Platform & Licensing** | `ProjectSettings/*.asset`, `Assets/Settings/*.asset`, `GameBuilder.cs`, `Packages/manifest.json`, `Assets/Plugins/`, `fini_font_*.ttf` binary headers, `Assets/_Recovery/` | Direct Read + AssetDatabase Check | HIGH |
| **On-Device Android & Visual Play** | Physical Android `.apk` FPS/thermal/touch test; visual game-feel check | **Not Run (No Device / Zero-Screenshot Policy)** | LOW (Verification Gap) |

---

## 5. Existing Feature Inventory

| Feature | Status | Polish | Evidence & Notes |
|---|---|---|---|
| C++20 60 Hz Volleyball Physics, Net Sweep & 2-Stage Bounce | `VERIFIED_WORKING` | Good | `SimulationNativeTest`/`ArchTest`/`SnapshotCoverage [68/68]`/`UnityDecoderHarness [19/19]` PASS |
| 2-Phase Attack Serve (Hold-Bump Hover -> `9.20m` Toss) | `VERIFIED_WORKING` | Needs Polish | C++ probe PASS (`1001.0 px = 9.20m`); `KnightToss` plays 33f straight without hold-12; no toss SFX |
| 3-Tier Spikes (`Light`/`Medium`/`Strong`) + Hold-Drag Switcher | `VERIFIED_WORKING` | Needs Polish | `SpikeInputAdapter.cs:673-845`; PointerUp tap latency; **no slow-mo zoom** (`TrajectoryUpdate.cpp:48-58`); identical SFX & burst |
| Slide (`Action_9` / `E` -> Native ID `10`) | `BROKEN` (Edit Test) | Needs Polish | Works in gameplay, but `P02InputAcceptanceTests.cs:452` FAILS; missing slide SFX/dust; omitted from tutorial |
| Mid-Rally `Set` Action (`SET / SRV` Button) | `BROKEN` / `PARTIAL` | Poor | C++ `Set` exists (`UpdateTrajectoryFromIntent.cpp:239`), but `button_mapping.json:5` maps `button_4 -> serve` only; button is dead mid-rally |
| Blocking Mechanic (`SimIntent.Block = 7`) | `MISSING` | N/A | Enum placeholder only (`FinalIntent.h:9`); no C++ logic, button, animation, or AI support |
| 1v1 Bot AI (Serve, Jump-Intercept, Random Tiered Spike, Bump) | `VERIFIED_WORKING` | Needs Polish | `AIInputSystem.cpp:93,193-233`; no Block/Slide/AttackServe; `opponentClass` (`WS`/`MB`/`Se`) is cosmetic only |
| 3v3 Teammate & Multi-Opponent Gameplay | `UNINTEGRATED` | N/A | ECS slots `1,2,4,5` exist; `FramePreparationSystem.cpp:107` & `AIInputSystem.cpp:93` hardcode 1v1 (`PLAYER` vs `OPPONENT_1`) |
| Match Victory & Exhibition Auto-Reset | `BROKEN` (Exhibition) | Fair | Meta mode settles cleanly at `11` pts; Exhibition resets silently to `0-0` before Unity reads `match.finished` (`SpikeSimulationManager.cs:1038`) |
| Cinemachine Dual-VCam, Slow-Mo Zoom & `25 px` Toss Ceiling | `BROKEN` (QA Regressions) | Good | `CameraFollow.cs`; live `P03` failed 4 PlayMode / 3 EditMode checks (slow-mo exit step `1.10m > 0.55m`, tracking, look-ahead) |
| Ball Trail, Starburst, Sonic Ring, Tilt & `km/h` HUD | `BROKEN` (QA Regressions) | Needs Polish | `BallFeedbackPresenter.cs`; live `P04` failed 3 Edit / 3 Play checks (trail cap `0.81s vs 0.95s`, tier preserve, `km/h` `0.00 vs 53.31`); Vietnamese labels |
| Character Animation (`KnightAnim.controller` + `Binder`) | `PARTIAL` | Needs Polish | `Tossing.png` (33) & `Jumping.png` (26) imported; `KnightJumping` clipped at `0.45s`; `KnightBump` no `AnyState`; dead `AirborneState` params |
| 8-Scene Meta Progression, Economy & Gacha | `VERIFIED_WORKING` | Needs Polish | `P05MetaProgressionAcceptanceTests` **`66/66 PASS`**; PvP Restart exploit; `v1` migration bug; hardcoded single athlete/rival sprites; missing scripts on `MainMenu` |
| JSON Save & Settings Persistence | `PARTIAL` | Fair | `SpikeMetaDataService.cs` & `SpikeSettingsService.cs`; corrupt JSON silently wiped (no `.bak`/atomic write); `useTouchControls` unread in gameplay |
| Interactive Spotlight FTUE Tutorial | `BROKEN` (Auto-Open) | Poor | Never auto-opens from `MainMenu` (`IsMetaMatchActive` guard at `SpikeSimulationManager.cs:790`); Vietnamese dev text (`"để dễ test"`); broken Step 7 spotlight; IMGUI styling |
| Gameplay & Meta Procedural Audio | `VERIFIED_WORKING` | Poor | 1 disk `.wav`, 0% pitch variation, 10 silent gameplay events, audio not paused on Pause |
| Build Automation (`GameBuilder.cs`) & Release Settings | `BROKEN` | Poor | `GameBuilder.cs` drops all 7 Meta scenes; `DefaultCompany`, missing icons, `⚡ RAM STATS` cheat panel, `F1`/`F2` overlay |

---

## 6. Existing Asset and Integration Inventory

| Category | Assets on Disk | Integration Status | Issues / Debt |
|---|---|---|---|
| **Scenes** | 8 build scenes (`MainMenu`..`New Scene.unity`) + `SampleScene.unity`, `URP2DSceneTemplate.unity`, 13 `_Recovery/0*.unity` (`1.51 MB`) | 8 active in `EditorBuildSettings.asset`; **only 1** in `GameBuilder.cs` | `MainMenu/SpikeNightTicketCanvas` has **2 Missing Scripts**; 15 unused/recovery scenes cluttering repo |
| **Native Binaries** | `Assets/Plugins/x86_64/SpikeCrossCore.dll`, `Assets/Plugins/Android/libs/arm64-v8a/libSpikeCrossCore.so`, `SpikeCrossCore.dll.locked_old` (`283 KB` + `.meta`) | Active `.dll` & `.so` match latest build hashes (`47DB6740...` / `C217B148...`) | Stray `.dll.locked_old` + `.meta` inside `Plugins/x86_64/` |
| **Audio** | 1 file: `Assets/Resources/Audio/BoomJump.wav` (`44.1kHz` stereo 16-bit, `2.00s`, `352.8 KB`) | Active (`BallFeedbackPresenter.cs:2557`) | Zero `.mp3`/`.ogg`; all other 15 clips & 2 BGMs are procedural waveforms; no provenance license doc |
| **Animations & Sprites** | 3 controllers, 12 `.anim`, 13 PNG sheets in `Assets/Animation/Sprites/`; `Fall.png` (13f) & `Slide.png` (18f) in `Assets/Resources/Stickman/` | `KnightAnim.controller` active; `Tossing.png` (33) & `Jumping.png` (26) imported cleanly | `KnightJump.anim`, `BumpAnimator.controller`, `SpikeAnimator.controller` unused; `Slide.png` duplicates `KnightSlide.anim`; `KnightJumping` state orphaned |
| **Art, Backgrounds & Meta Sprites** | `volleyball-full-court-no-lines-5440x2720.png` + `5681b906-*.png` (`15.49 MB`); `Assets/Resources/NightTicketSprites/` (`fini_*`); `Assets/Photo/` (4 unused PNGs) | Active in Court & Meta scenes | `5440x2720` exceeds 4096 mobile GPU limit (~59 MB RGBA32); Meta screens hardcode 1 hero & 1 rival sprite for all 18/14 characters |
| **Fonts & Materials** | `fini_font_regular.ttf` & `fini_font_semibold.ttf` (renamed **Inter**, SIL OFL 1.1), `LiberationSans.ttf` (SIL OFL 1.1), `UnlitVertexColor.mat` | Active via `CrispUiText` & `BallFeedbackPresenter` | Missing mandatory SIL OFL 1.1 copyright/license text files; 0 custom VFX shaders |
| **Packages (`manifest.json`)** | Unity 6 URP, Cinemachine `3.1.6`, InputSystem `1.20.0`, TMP | Active | Bloat/prerelease packages included: `com.unity.ai.assistant@2.19.0-pre.2`, `purchasing`, `analytics`, `visualscripting`, `xr.legacyinputhelpers`, `unity-mcp` |

---

## 7. Detailed Quality Audit

### 7.1 Core Gameplay
- **Observed Strengths:** Tight 60 Hz deterministic physics, 3-touch rally rules, `80%` jump-apex spike gating, 2-phase Attack Serve (`9.20m` apex with fixed hand hover), 3 spike trajectories + JumpSpike, autonomous 2-phase Slide, and 1v1 jump-intercept AI scaling via 4 numeric stats (`atk/def/spd/jump`).
- **Critical Defects & Gaps:**
  1. **Exhibition Auto-Reset Hides Victory (`SpikeSimulationManager.cs:1038`, `SpikeNativeApi.cpp:66-70`):** `Sim_CheckAndResetMatch()` executes before `Get_data()`, resetting score `15 -> 0-0` on the tick after scoring so Unity never observes `match.finished == true`.
  2. **Dead `"SET / SRV"` Button Mid-Rally (`P02ActionButtonBootstrap.cs:604`, `button_mapping.json:5`):** Labeled `"SET / SRV"` but wired solely to `"serve"`, leaving players pressing a dead button during live rallies (`Set` exists in C++ at `UpdateTrajectoryFromIntent.cpp:239` but is unreachable).
  3. **Input Latency Asymmetry (`SpikeInputAdapter.cs:805-808`):** Touch `DedicatedSpike` fires on **PointerUp** (`< 0.22s`), adding ~60–140ms release latency on timing-critical spikes compared to instant KeyDown (`Z`/`X`/`C`).
  4. **Unimplemented Rules & Cosmetic Classes:** `ENABLE_DOUBLE_TOUCH`, `ENABLE_NET_FAULT`, `MAX_TOUCH_PER_CHARACTER` (`MatchRuleConfig.h:5,9,10`) are never evaluated in C++; `FinalIntent::Block` has zero logic; `opponentClass` (`WS`/`MB`/`Se`) does not change AI behavior; `P02InputContractTest.exe` still logs `[BLOCKED]` on natural-rally spike acceptance.

### 7.2 Game Feel and Juice
- **Observed Strengths:** `1/6x` slow-mo (`SLOW_MO_DURATION_MS = 1000`, 60 frames), Cinemachine zoom (`3.10m`), 48-dot serve preview, speed-proportional ground tilt (up to `20°`), cartoon hand starburst, flight sonic rings, `BoomJump` rings/afterimages, `km/h + m` spike popup.
- **High-Impact Deficiencies:**
  1. **Touch Spikes Never Trigger Slow-Mo (`TrajectoryUpdate.cpp:48-58`):** Slow-mo activates ONLY for `ActionState::Spike` (`JumpSpike`), completely skipping `SpikeLight`/`SpikeMedium`/`SpikeStrong`. Mobile players miss the game's signature dramatic climax! *(Fixing requires Owner C++ `ALLOW` or presentation-side spike-tier feedback.)*
  2. **Zero Tier Escalation Across `SpikeLight / Medium / Strong`:** All 3 tiers trigger identical SFX (`spikeClip`), identical particle count (`6`), identical hand starburst, identical flight ring, and identical horizontal shake (`0.14m`), differing only in near-identical gold trail hues and laser width (`0.085/0.135/0.195`).
  3. **No Presentation Hitstop, Landing Dust, Net Ripple, or Squash-and-Stretch:** Heavy contacts lack a 2–3 frame crisp impact freeze; landings snap silently into idle; net hits have zero visual/audio tremor.

### 7.3 Animation
- **Confirmed Bugs & Deficiencies:**
  1. **`KnightJumping.anim` Severe Clipping (`CharacterAnimationBinder.cs:1083-1086,1320-1334`):** Clip is `26` frames @ `26 FPS` (`1.00s`), while C++ `JUMP_UP_TIME = 0.45s` switches `SimAnimId` to `Fall` at ~frame 11–12, clipping frames 12–25 on every normal jump.
  2. **`KnightToss.anim` Straight-Through Playback (`CharacterAnimationBinder.cs:1066-1070`):** Plays all 33 frames (`1.269s`, `loop=0`) continuously while `Bump` is held instead of holding frame 12 (toss-ready) and playing frames 13–32 on release.
  3. **`KnightAnim.controller` Structural Debt:** Orphan `KnightJumping` state (L245–272, 0 incoming transitions), duplicate muted `KnightIdle 0` (L717–744), empty `BlendTree` (L3–17), missing `AnyState` & jump-exit transitions on `KnightBump (50)`, `0.02–0.05s` blend lag on stepped 2D sprites, and dead `AirborneState`/`IsFalling` parameters written every frame (`CharacterAnimationBinder.cs:637-659`).
  4. **Redundant Dual Slide Playback:** `CharacterAnimationBinder.LateUpdate` (`L1303-1318`) manually overrides `Slide.png` on top of `KnightSlide.anim`.
  5. **Missing Animation Assets:** `Block`, `Set`, `Victory`, `Defeat`, `Landing` recovery.

### 7.4 Sound Effects and Audio Feedback
- **Observed Facts:** Only **1 disk audio file** (`BoomJump.wav`, 2.00s stereo); 3 procedural gameplay SFX (`spikeClip`, `bumpClip`, `groundClip`) + 11 procedural Meta UI SFX (`Tap`, `Primary`, `Back`, `SlideWhoosh`, `UpgradeCommit`, `Breakthrough`, `GachaNew`, `GachaDuplicate`, `Error`, `Victory`, `Defeat`). Both controllers use 8-channel `AudioSource` pools and sync cleanly with `SpikeSettingsService`.
- **Deficiencies:**
  - **0% Pitch Randomization** anywhere (`pitch = 1.0f` hardcoded at `BallFeedbackPresenter.cs:4676-4710` and `SpikeMetaAudioController.cs:693`) -> rapid repetition fatigue.
  - **Silent Gameplay Events:** `Serve`, `Set`, `NetHit`, `Land`, `Slide`, `Toss`, `PointScored`, `Whistle`, `Move`, `Block`, and standalone Exhibition `Victory`/`Defeat`.
  - **Silent UI Events:** Desktop `Hover` (`NightTicketButtonFX.OnPointerEnter`), `PopupOpen`/`Close` (`MetaModalEntranceAnimator`), and all in-game IMGUI/Action buttons.
  - **Mixing & Pause Bugs:** No `AudioMixer`, no BGM ducking, no master limiter (`BoomJump` up to `1.5f` + `groundClip` + BGM clipping risk); audio is **never paused** when the match is paused (`SpikeSimulationManager.cs:616-666`).

### 7.5 Music and Ambience
- `cachedLobbyBgmClip` (`21.33s` Fmaj9 lo-fi Rhodes) has proper wrap-around LP warmup; `arenaBgmClip` (`12.63s` 152 BPM E-minor synth-rock) lacks loop warmup/crossfade, risking an audible seam click every 12.6s. Arena feels empty without crowd ambience or point-scored crowd swells.

### 7.6 Visual Effects
- **Strengths:** Sim-unit ribbon trail, 48-dot arc preview, cartoon starburst (`9`-lobe + `8`-puff), flight sonic ring, ground impact particles + Boom Ring, height-scaled `BallShadowView`.
- **Deficiencies:** Duplicate BoomJump floor rings (`CharacterAnimationBinder` + `BallFeedbackPresenter` both emit on takeoff); `Spike` `km/h + m` popup uses `18 GUI.Label` calls in `OnGUI` with **Vietnamese text (`Tốc Độ` / `Điểm chạm bóng`)**; live `P04` failures on trail time cap (`0.81s vs 0.95s`), mid-air tier persistence, and `km/h` formula; missing landing/slide dust, net ripple, and point/victory confetti.

### 7.7 Camera and Screen Presentation
- **Strengths:** Ground-locked framing calibrated to `9.20m + 25 px` (`baseHalfHeight = 5.798m`), smooth `0.80x -> 1.00x` toss zoom expansion, off-screen `P03_OffScreenBallArrow`, high-speed spike S-curve pan, 16:9 & 20:9 fit cleanly inside `48m × 24m` background.
- **Deficiencies:** Live `P03` PlayMode failures on slow-mo expiry step (`1.0997m > 0.55m`), floor-impact termination step (`0.8793m > 0.55m`), PlayMode horizontal tracking (`dx=0.00m`), and look-ahead/shake count; 4:3 tablets (`15.5m` visible width < `18m` court) clip far sidelines until panning; fixed `0.14m` horizontal shake across all hit strengths.

### 7.8 UI/UX and Visual Design
- **Strengths:** Cohesive Night Ticket aesthetic across 7 Meta scenes + uGUI gameplay HUD, `CrispUiText` pixel-snapped Inter font, `MetaSafeAreaFitter` + `MetaAdaptiveCanvasScaler` (`1920x1080`).
- **Deficiencies:**
  1. **Severe Art Reuse:** `MainMenuScenePresenter:182`, `PvECampaignScenePresenter:376`, `PvPArenaScenePresenter:211,234`, and `ShopScoutingScenePresenter:258` hardcode single sprites (`fini_hero_spotlight`, `fini_rival_cinnabar`, `fini_featured_bust`) so all 18 athletes and 14 rivals look identical.
  2. **Palette & Copy Drift:** 3 conflicting rarity color schemes (`ResolveRarityColor` vs `ResolveAthletePoolRarityColor` vs unused `base_data.json:colorHex`); mixed EN/VI strings (Vietnamese fusion errors in `SpikeMetaDataService.cs:1009-1055`, Vietnamese `OnGUI` `km/h` HUD & tutorial); legacy `"GEMS"` vs `"DIAMONDS"`; `PlayerUpgrade` stone pill displays `MB · S` / `Se · A` even though all stones are `"WS - <RARITY>"`.
  3. **Broken Modal Back-Navigation & Empty States:** `Escape`/Android Back leaves the scene instead of closing local modals (`PvECampaign`, `ShopScouting`, `PlayerUpgrade`); Settings `CloseX` saves while `Escape` discards; `MainMenu` has no Exit confirmation; `InventoryVault` filters leave non-matching slots clickable at `alpha 0.28` with zero empty-state text; `PlayerUpgrade` single-step preview (`line 315`) always prices from `ATK` even when inspecting `DEF/SPD/JMP`.

### 7.9 UI Animation and Menu Polish
- **Existing Reusable FX:** `SpikeSceneSlideTransition` (`0.22s/0.24s` shutter wipe), `MetaModalEntranceAnimator` (`175ms` EaseOutCubic scale `0.94->1.0`, `slideY -28->0`, `alpha 0->1`), `NightTicketButtonFX` (hover `1.014x`, press `0.974x`, ripple, foil sweep, reticle), `CoLotteryRollRival` (9-step decelerating dice roll).
- **Missing UI Animations (Recommended Reusable Preset Specs — Starting Points for Tuning):**

| Preset | Trigger | Target Element | Properties | Duration | Easing | Interruption | Final State |
|---|---|---|---|---|---|---|---|
| `ModalExit` | Close/Back button | Modal `CanvasGroup` + `RectTransform` | `alpha: 1->0`, `scale: 1.0->0.95`, `anchoredY: 0->-16` | `130ms` | EaseInQuad | Cancel & snap open if reopened | `SetActive(false)`, reset scale/pos |
| `CurrencyRollUp` | Currency delta (`Gold`/`EXP`/`◆`) | `SpikeTopHudBarView` counter text + delta badge | Interpolate int value; badge `scale 0.8->1.12->1.0`, `alpha 1->0` | `350ms` roll / `600ms` badge | EaseOutCubic | Re-target from current displayed value | Exact authoritative balance |
| `StarStampReveal` | PvE Victory modal shown | `1★`, `2★`, `3★` star icons (sequential) | Stagger `180ms`; `scale 2.1->0.92->1.0`, `rotZ -18°->0°`, `alpha 0->1` | `260ms` each | EaseOutBack | Snap all earned stars visible on tap | Earned stars lit, unearned dimmed |
| `GachaCardReveal` | `×1` / `×10` pull overlay open | Scout card rects + rarity flash overlay | Stagger `70ms` (`×10`); `scaleX 0->1` flip + rarity glow pulse (`S/A` gold/green flash) | `240ms` flip / `300ms` flash | EaseOutBack | Tap-to-skip snaps all cards open | All pulled cards face-up & interactive |
| `ScorePunch` | Score increments in match | Scoring team digit `RectTransform` | `scale 1.0->1.32->1.0` + color flash | `240ms` | EaseOutBack | Restart punch from `1.05` on rapid score | `scale = 1.0`, base color |

### 7.10 Game Flow & 7.11 Progression, Economy & Persistence
- **Verified Working (`P05` `66/66 PASS`):** Full loop `MainMenu -> PvE/PvP -> Match -> Result -> Rewards -> Upgrade/Shop/Vault -> Replay`; `SpikeMetaSession.MatchSettled` prevents duplicate reward payout on the same match; all purchase/upgrade/fusion bounds reject negative/over-cap values.
- **Critical Defects:**
  1. **PvP Stake Infinite-Retry Exploit (`SpikeSimulationManager.cs:1210-1215`, `SpikeGameplayHudPresenter.cs:661-670`):** `R` and Pause -> `RESTART` reset staked PvP matches to `0-0` for free!
  2. **Unconfirmed PvP Forfeit & Crash Escrow Leak:** Pause -> `HOME` silently forfeits escrowed Diamonds with no warning; mid-PvP crash leaves `activePvpEscrowDiamonds` stranded and silently overwritten on next PvP entry (`SpikeMetaDataService.cs:257-351,1609-1630`).
  3. **Save Data Safety & `v1` Migration Bug (`SpikeMetaDataService.cs:194,308,422`):** Direct `File.WriteAllText` (non-atomic) + silent wipe of corrupted JSON (no `.bak`); line `308` checks `!isLegacySave` instead of `isLegacySave`, wiping `v1` spent stat points on upgrade.
  4. **Unused/Disconnected Meta Features:** `ShowAccountLevelUpModal` (`SpikeSharedModalsPresenter.cs:401`) is never called; `TryConvertExcessMaterial` (`SpikeMetaDataService.cs:926`) has no UI button; `prevRivalBtn` and `nextRivalBtn` both route to random dice (`SpikeNightTicketSceneBuilder.cs:1211`); `PvPArena` lacks a `"VS AI"` clarifier; no gacha pity system.

### 7.12 First-Time User Experience (FTUE)
- **BROKEN in Production Flow:** `SpikeSimulationManager.cs:790-794` returns early when `SpikeMetaSession.IsMetaMatchActive == true`, so **no new player entering from `MainMenu` ever sees the tutorial automatically**. No `hasCompletedTutorial` flag is persisted. Even when manually opened via `?`, it renders in clashing IMGUI, mixes Vietnamese text (`"...để dễ test"`) into an English game, spotlights deleted BGM/SFX buttons (`line 2396`), and omits `Slide`, match win rules (`11 pts`, `3 touches`, `1★/2★/3★`), and Meta progression guidance.

### 7.13 Performance and Stability
- **Measured / Observed:** `TimeManager.asset` locked at exact `60 Hz`; `vSyncCount=0`, `HDR=0`, `MSAA=1`, `SRPBatcher=1`, `IL2CPP ARM64`, incremental GC; `UnityDecoderHarness` `19/19 PASS`; Unity Editor PlayMode surfaced a live **URP `Renderer2D` RenderPass mismatch (`1274x675` vs `353x628` + `EndRenderPass: Not inside a Renderpass`)** and **2 Missing Scripts on `MainMenu/SpikeNightTicketCanvas`**.
- **Static Performance Risks:**
  1. `SpikeSimulationManager.StepOnce()` (`60 Hz`): allocates `inputAdapter.BuildTraceSummary()` (`L1033`) and calls `Environment.GetEnvironmentVariable("SPIKE_INPUT_TRACE")` (`L1103`) **every tick** even when tracing is disabled.
  2. `SimulationEntityReader.GetReadableTexturePixels()` (`L561-593`): synchronous GPU `Blit` + `ReadPixels` stall once per non-readable animation sprite sheet on first play.
  3. `volleyball-full-court-no-lines-5440x2720.png` (`15.49 MB`, `5440x2720`): exceeds `4096` max texture size on older mobile GPUs (~59 MB uncompressed RGBA32).
  4. `Renderer2D.asset`: `m_UseNativeRenderPass: 0`, `m_DefaultMaterialType: 0` (Lit2D default); `BallFeedbackPresenter.OnGUI()` draws `18 GUI.Label` calls per pass during spike popups; `SpikeSimulationManager.OnGUI()` draws live world indicators every frame.

### 7.14 Release Readiness
- **Hard Release Blockers (8 confirmed):** (1) Live `⚡ RAM STATS` cheat panel, (2) Unguarded `F1`/`F2` diagnostics overlay, (3) PvP `R`/Restart exploit, (4) `GameBuilder.cs` dropping all 7 Meta scenes, (5) `DefaultCompany` / `com.DefaultCompany.2D-URP` / missing icons / Unity splash, (6) Live `P02`/`P03`/`P04` QA failures (`totalFailed=5`), (7) `MainMenu` 2× Missing Scripts + PlayMode URP RenderPass error, (8) Stray `SpikeCrossCore.dll.locked_old` + missing SIL OFL 1.1 font notices + disabled FTUE with `"để dễ test"` dev text.

---

## 8. Player Action Feedback Matrix

| Event / Action | Char Anim | Obj/Ball Anim | SFX | VFX | Camera | UI | Haptic | Gameplay State | Verdict |
|---|---|---|---|---|---|---|---|---|---|
| **Pre-Serve Toss (Hold Bump)** | `KnightToss` (33f, no hold-12) | Fixed hand hover | **MISSING** | 48-dot arc | Smooth `0.80x->1.00x` | None | None | `PrepareAttackServe` | Add toss SFX + hold-12 split |
| **Normal Serve** | `KnightServe` | Parabolic arc | **MISSING** | Trail | `1.00x` | `0ms` CD | None | `Alive` | Add serve slap SFX |
| **Jump Takeoff** | `KnightJumping` (**clipped @ 0.45s**) | — | `BoomJump.wav` (fixed pitch) | **Duplicate** floor rings + afterimages | — | None | None | Airborne ascent | Speed clip to `52 FPS`; dedupe rings; pitch jitter |
| **Landing** | Snap to Idle/Run | — | **MISSING** | **MISSING** | — | — | None | Grounded | Add land thump SFX + dust puff |
| **Bump / Receive** | `KnightBump` (no `AnyState`) | Arc | `bumpClip` (fixed pitch) | Trail | `0.80x` prep zoom | `300ms` CD | None | `touchCount++` | Add `AnyState` trans + pitch jitter |
| **Set (`SET / SRV` mid-rally)** | **MISSING** | **Dead button** | **MISSING** | **MISSING** | — | Misleading label | None | **No-op** | Rename button `"SERVE"` or wire `Set` |
| **Spike Light / Med / Strong** | `KnightSpike*` | High-speed arc | **Identical** `spikeClip` | Near-identical gold trail; **same burst/rings** | **NO slow-mo**; **same 0.14m shake** | `km/h` (**VI text**, `P04` fail) | None | `450ms` CD | **Tier SFX/shake/burst; fix EN text & `P04`; evaluate slow-mo** |
| **JumpSpike (`Space`)** | `KnightSpike` | Downward power arc | `spikeClip` | Trail + starburst | `1/6x` slow-mo zoom (`P03` exit fail) | `km/h` | None | `450ms` CD | Fix `P03` slow-mo exit step |
| **Slide / Dive** | `KnightSlide` + redundant `Slide.png` | Bump arc on hit | **MISSING** | **MISSING** | — | `750ms` CD (`P02` fail) | None | 2-phase slide | Fix `P02:452`; add skid SFX + dust |
| **Ball-Net Impact** | — | Swept bounce | **MISSING** | **MISSING** | — | — | None | Rebound | Add net rattle SFX + net ripple |
| **Ball-Ground Impact** | — | 2-stage bounce | `groundClip` | 1 Boom Ring + particles | Speed-scaled tilt (≤20°) + shake | — | None | `stateFrame > 0` | Strong |
| **Point Scored** | — | Dead-ball reset | **MISSING** | Point burst | Impact shake | Static score update | None | `score++` | Add whistle/cheer SFX + score punch |
| **Match Victory / Defeat** | **MISSING** | Frozen / **Exhibition reset bug** | Meta UI only | **MISSING** | — | Result modal (no star anim) | None | `MatchSettled` | Fix Exhibition reset; add star stamp + confetti |
| **Meta Button Tap / Hover** | — | — | `Tap`/`Primary`; **Hover MISSING** | `NightTicketButtonFX` | — | Scale/ripple | None | Navigation | Add subtle hover SFX (desktop) |
| **Popup Open / Close** | — | — | **MISSING** | Entrance anim only (**0ms close**) | — | **Escape bug** on local modals | None | Modal stack | Add close fade + popup whoosh + Escape routing |
| **Gacha `×1`/`×10` Pull** | — | — | `GachaNew`/`Dup` | **Instant snap** | — | Static card grid | None | Inventory update | Add staggered card flip + S/A rarity flash |
| **Upgrade / Breakthrough / Fusion** | — | — | `Upgrade`/`BT` | Static bar snap | — | **VI fusion errors** | None | Save write | Localize EN; add bar tween + fusion pulse |

---

## 9. Cross-System Consistency Findings

1. **Touch Spike vs C++ Slow-Mo Disconnect (`SpikeInputAdapter.cs` vs `TrajectoryUpdate.cpp:48-58`):** Unity promotes `SpikeLight/Medium/Strong` via the primary `DedicatedSpike` touch button, while C++ only triggers `1/6x` slow-mo zoom on `ActionState::Spike` (`JumpSpike`). Touch players never see the flagship slow-mo camera zoom.
2. **Jump Physics (`0.45s`) vs `KnightJumping.anim` (`1.00s`):** C++ transitions `Jumping -> Fall` at `0.45s`, cutting off frames 12–25 of `KnightJumping.anim` every jump.
3. **Hold-Bump Charge (`60t = 1.0s`) vs `KnightToss.anim` (`33f = 1.27s`):** Animation completes its throw motion while the ball is still pinned at the hover point in C++.
4. **Exhibition Victory (`Step 9`) vs `Sim_CheckAndResetMatch` (`Step 0 next tick`):** `SpikeSimulationManager.StepOnce()` resets Exhibition matches on score `15` one tick before Unity reads `match.finished`.
5. **Settings UI (`useTouchControls`) vs Gameplay Input (`SpikeInputAdapter.cs`):** Persisted in `settings_config.json` and exposed in Settings modal, but never consumed by `SpikeInputAdapter` or `P02ActionButtonBootstrap`.
6. **Pause State (`Time.timeScale = 0`) vs Audio Engine:** Simulation, Animator, and ball trail freeze cleanly, while BGM and SFX continue playing unpaused.
7. **Scene-Local Modals vs `SpikeSceneRouter` Back Stack:** `Escape` bypasses local modals (`PvECampaign`, `ShopScouting`, `PlayerUpgrade`), navigating away while leaving modal state behind.
8. **uGUI Meta/Gameplay HUD vs Legacy IMGUI (`SpikeSimulationManager.OnGUI` & `BallFeedbackPresenter.OnGUI`):** Mixed rendering pipelines, conflicting English/Vietnamese languages, and broken Step 7 spotlight pointing to deleted BGM/SFX buttons.

---

## 10. Critical Bugs and Release Blockers

| ID | Classification | Description | Evidence | Confidence |
|---|---|---|---|---|
| **CB-01** | Release Blocker / Security | Live `⚡ RAM STATS` cheat panel (`ATK/JMP/SPD/DEF 20..300`) always spawned in Release builds | `ActionButtonLayoutController.cs:1472-1600` | HIGH |
| **CB-02** | Critical Bug / Exploit | Pressing `R` or Pause -> `RESTART` during staked PvP resets score `0-0` for free (infinite free retries for `2x` Diamonds); Pause -> `HOME` forfeits Diamonds with zero warning | `SpikeSimulationManager.cs:1210-1215`, `SpikeGameplayHudPresenter.cs:661-670` | HIGH |
| **CB-03** | Release Blocker | Live Unity QA failures (`totalFailed=5` in Full QA): `P02:452` (Slide), `P03:599,731,1066,1159,1376` (Camera slow-mo exit/tracking), `P04:431,488,566,1419,1432,1574` (Trail/tier/`km/h`) | Live `unityMCP` execution of `P02`–`P04` | HIGH |
| **CB-04** | Release Blocker | `GameBuilder.cs` hardcodes `New Scene.unity` only (drops all 7 Meta scenes) + local `y:\` paths | `Assets/Editor/GameBuilder.cs:12,24,72,163` | HIGH |
| **CB-05** | Release Blocker | `MainMenu.unity` (`SpikeNightTicketCanvas`) has **2 Missing Scripts** + PlayMode URP `Renderer2D` RenderPass mismatch error | Live Unity Console (`unityMCP`) | HIGH |
| **CB-06** | Release Blocker | `ProjectSettings.asset` has `DefaultCompany`, Standalone ID `com.DefaultCompany.2D-URP`, 0 app icons, Unity splash; unguarded `F1`/`F2` diagnostics; stray `SpikeCrossCore.dll.locked_old`; missing SIL OFL 1.1 notices | `ProjectSettings.asset:15,20,42,174,305`, `SimSnapshotDiagnosticsOverlay.cs:18-39`, `Assets/Plugins/x86_64/` | HIGH |
| **CB-07** | Critical Bug / FTUE | Tutorial never auto-opens when launching from `MainMenu` (`IsMetaMatchActive` guard); contains Vietnamese dev copy (`"để dễ test"`) & spotlights deleted buttons | `SpikeSimulationManager.cs:161,790-794,2396` | HIGH |
| **CB-08** | Critical Bug | Save corruption silently wipes `player_data.json` (no `.bak`/atomic write); `v1` save migration check `!isLegacySave` inverted; mid-PvP crash leaks escrow | `SpikeMetaDataService.cs:194,308,422,1609-1630` | HIGH |
| **CB-09** | Critical Bug | Exhibition match silently resets to `0-0` on score 15 before Unity displays victory (`Sim_CheckAndResetMatch` runs pre-`Get_data`) | `SpikeSimulationManager.cs:1038`, `SpikeNativeApi.cpp:66-70` | HIGH |

---

## 11. Missing and Incomplete Features

- **Dead / Unwired Controls:** `useTouchControls` Settings toggle unread in gameplay; `"SET / SRV"` button dead mid-rally; `ShowAccountLevelUpModal` never invoked; `TryConvertExcessMaterial` has no UI entry point; `prevRivalBtn`/`nextRivalBtn` both wired to random dice.
- **Missing Audio:** `Serve`, `Set`, `NetHit`, `Land`, `Slide`, `Toss`, `Whistle`, `PointScored`, `UI Hover`, `Popup`, and pause-audio sync.
- **Missing Animation:** `KnightToss` hold-frame-12 split, `Block`/`Victory`/`Defeat`/`Landing` states.
- **Missing VFX:** Landing/slide dust, net ripple, score/victory celebration confetti, presentation hitstop.
- **Missing UX Flows:** `MainMenu` Exit confirmation, PvP forfeit confirmation, `InventoryVault` filter empty-state copy, modal exit animations, gacha pull reveal sequence.

---

## 12. Game Polish Opportunities

1. **Audio Vibrancy & Zero-Fatigue Mixing:** Add `±5–7%` pitch jitter across all SFX, synthesize 7 missing volleyball SFX, add loop crossfade to `arenaBgmClip`, pause audio on Pause, and balance gains to prevent clipping.
2. **Tiered Spike Sensory Escalation:** Differentiate `SpikeLight / Medium / Strong` across trail hue (Cool Cyan -> Gold -> Fiery Crimson), starburst size, camera shake (`0.08 / 0.14 / 0.22m`), and SFX pitch/gain (`1.12 / 1.00 / 0.86`).
3. **Character Identity Across Meta Screens:** Replace hardcoded hero/rival cutouts on `MainMenu`, `PvE`, `PvP`, and `ShopScouting` with character-specific pose/tint/jersey/badge bindings so unlocking an S-rank athlete visually transforms the lobby!
4. **Gacha & Reward Celebration Juice:** Add staggered card flip + rarity flash on `×1`/`×10` scouting, sequential `1★ -> 2★ -> 3★` stamp-in on PvE victory, and scoreboard pulse on point scored.
5. **Performance Polish:** Remove per-tick `Environment.GetEnvironmentVariable` & `BuildTraceSummary()` allocations, enable `Read/Write` (or precompute metrics) on sprite sheets to eliminate `ReadPixels` hitches, and downscale the `5440x2720` background to `4096x2048` with ASTC compression on Android.

---

## 13. High-Impact Quick Wins (Top 5)

1. **`T-07` — Add Missing Core Gameplay SFX + Pitch Jitter + Pause Audio Sync** (`BallFeedbackPresenter.cs`, `SpikeSimulationManager.cs`, ~3h impl, 0 external assets, massive perceptual upgrade).
2. **`T-08` — Fix `KnightJumping` Clipping (`52 FPS`), `KnightBump` `AnyState` Transition & Clean `KnightAnim.controller`** (~1.5h impl, immediately makes jumping and bumping crisp and responsive).
3. **`T-09` — Tiered Spike Visual/Shake/SFX Differentiation + Dedupe BoomJump Rings + English `km/h` HUD** (~2h impl, makes `SpikeLight/Medium/Strong` feel unmistakably distinct and removes VI text leak).
4. **`T-01` & `T-02` — Remove `⚡ RAM STATS` Cheat, Lock PvP `R`/Restart Exploit, Guard `F1`/`F2`, Add PvP Forfeit Confirm** (~2h impl, closes all critical release exploits immediately).
5. **`T-06` — Fix FTUE Auto-Open on First Stage 01, Localize EN, Fix Step 7 Spotlight & Add `Slide`/Rules** (~2.5h impl, transforms first-5-minute player comprehension).

---

## 14. Complete Prioritized Implementation Backlog

*(Every task is self-contained for independent AI execution. Effort separates Implementation [I], Asset prep [A], and Verification [V]. Impact scales: `1` minimal -> `5` transformative.)*

---

### `T-01` — Strip Release Cheat/Debug Surfaces & Fix PvP Restart/Forfeit Exploits
- **Category:** Gameplay / Security / Release | **Priority:** `P0` | **Current Status:** `BROKEN`
- **Observed Problem:** `⚡ RAM STATS` cheat panel and `F1`/`F2` diagnostics run in Release builds; `R` key and Pause -> `RESTART` reset staked PvP matches to `0-0` for free; Pause -> `HOME` forfeits Diamonds without confirmation.
- **Evidence:** `ActionButtonLayoutController.cs:1472-1600`, `SimSnapshotDiagnosticsOverlay.cs:18-39`, `SpikeSimulationManager.cs:1210-1215`, `SpikeGameplayHudPresenter.cs:661-670`.
- **Player Impact:** `5/5` | **Sensory Impact:** `2/5` — Prevents trivial Diamond farming exploits, accidental forfeit frustration, and developer cheat UI exposure.
- **Recommended Improvement:** Gate `⚡ RAM STATS`, `SimSnapshotDiagnosticsOverlay`, and `R` hotkey behind `#if UNITY_EDITOR || DEVELOPMENT_BUILD`; disable `RESTART` button during staked PvP; show a confirmation dialog warning of Diamond forfeit on Pause -> `HOME` during PvP.
- **Suggested Implementation Strategy:** Wrap RAM panel creation in `ActionButtonLayoutController.cs` and `Update()`/`OnGUI()` in `SimSnapshotDiagnosticsOverlay.cs` with `#if UNITY_EDITOR || DEVELOPMENT_BUILD`; in `SpikeGameplayHudPresenter.cs` hide/disable `Restart` when `SpikeMetaSession.IsPvP` and route `Home` through `SpikeSharedModalsPresenter` confirm dialog.
- **Relevant Files and Systems:** `Assets/Scripts/Simulation/ActionButtonLayoutController.cs`, `SimSnapshotDiagnosticsOverlay.cs`, `SpikeSimulationManager.cs`, `Assets/Scripts/UI/Meta/SpikeGameplayHudPresenter.cs`, `SpikeSharedModalsPresenter.cs`.
- **Required Assets:** None. | **Suggested Parameters:** Confirm text: `"Leave match? Your staked Diamonds will be forfeited."`
- **Architecture Constraints:** Zero C++ changes; keep `P02`/`P05` Editor tests passing under `UNITY_EDITOR`.
- **Dependencies:** None. | **Estimated Effort:** I: `1.5h`, A: `0h`, V: `0.5h` (Confidence: `HIGH`). | **Technical Risk:** Low.
- **Recommended Agent Specialization:** `spike_contract_engineer` + `spike_presentation_a`
- **Acceptance Criteria:** Release compile (`!UNITY_EDITOR && !DEVELOPMENT_BUILD`) has no RAM Stats UI, no `F1`/`F2`, no `R` reset; staked PvP disables Restart and confirms before forfeiting on Home.
- **Verification Procedure:** 4-config Roslyn compile (`UNITY_ANDROID` + `UNITY_STANDALONE_WIN` Release) + `P02`/`P05` Unity tests.

### `T-02` — Fix Live `P02`, `P03`, and `P04` Acceptance Test Regressions & Exhibition Auto-Reset
- **Category:** QA / Gameplay / Camera / VFX | **Priority:** `P0` | **Current Status:** `BROKEN` (`totalFailed=5` in live Full QA)
- **Observed Problem:** Live Unity Editor QA failed: `P02:452` (Slide cooldown/trace), `P03:599,731,1066,1159,1376` (Slow-mo exit step `1.10m > 0.55m`, PlayMode horizontal tracking `dx=0.00m`, look-ahead/shake), `P04:431,488,566,1419,1432,1574` (Trail cap `0.81s vs 0.95s`, mid-air tier preserve, `km/h` `0.00 vs 53.31`), plus Exhibition match silent reset on score 15 (`SpikeSimulationManager.cs:1038`).
- **Evidence:** Live `unityMCP` execution of `Spike/Run Full QA Acceptance Suite (P02-P05)`.
- **Player Impact:** `5/5` | **Sensory Impact:** `4/5` — Fixes visible camera snaps exiting slow-mo, broken spike speed readout (`0 km/h`), and missing Exhibition victory screen.
- **Recommended Improvement:** Diagnose and fix each failing regression cleanly in `SpikeInputAdapter.cs` (Slide), `CameraFollow.cs` (slow-mo re-attach step clamp <= `0.55m` & PlayMode tracking), `BallFeedbackPresenter.cs` (trail time cap & 2-tick `km/h`), and defer `Sim_CheckAndResetMatch` in `SpikeSimulationManager.cs` until the player confirms Play Again.
- **Suggested Implementation Strategy:** Inspect failing assertions in `P02InputAcceptanceTests.cs:452`, `P03AnimationCameraAcceptanceTests.cs:599-1376`, and `P04BallFeedbackAcceptanceTests.cs:431-1574` before editing; do NOT weaken valid assertions unless a test encodes an explicitly superseded constant (e.g., verify whether `P04:431` `0.95s` or `P04:566` `55.0..55.6` reflects stale test expectations vs real code bug).
- **Relevant Files and Systems:** `SpikeInputAdapter.cs`, `CameraFollow.cs`, `BallFeedbackPresenter.cs`, `SpikeSimulationManager.cs`, `Assets/Editor/P02/P03/P04*AcceptanceTests.cs`.
- **Required Assets:** None. | **Suggested Parameters:** Slow-mo exit max camera step `<= 0.55m/frame`.
- **Architecture Constraints:** Zero C++ edits; preserve `9.20m` toss + `25 px` ceiling math.
- **Dependencies:** None. | **Estimated Effort:** I: `3.5h`, A: `0h`, V: `1.5h` (Confidence: `MEDIUM`). | **Technical Risk:** Medium.
- **Recommended Agent Specialization:** `spike_presentation_a` + `spike_presentation_b` + `spike_qa_release`
- **Acceptance Criteria:** `Spike/Run Full QA Acceptance Suite (P02-P05)` reports **`totalFailed=0`** with `0` Console errors; Exhibition match displays Victory/Play Again instead of auto-resetting.
- **Verification Procedure:** Run `Spike/Run Full QA Acceptance Suite (P02-P05)` via `unityMCP` (`editor.lock`).

### `T-03` — Fix `MainMenu` Missing Scripts, URP RenderPass Error & `GameBuilder.cs` Scene List
- **Category:** QA / Build / Stability | **Priority:** `P0` | **Current Status:** `BROKEN`
- **Observed Problem:** `MainMenu.unity/SpikeNightTicketCanvas` logs 2 Missing Script errors on load; PlayMode logs URP `Renderer2D` viewport mismatch (`1274x675 vs 353x628` + `EndRenderPass`); `GameBuilder.cs` builds ONLY `New Scene.unity`, dropping all 7 Meta scenes and hardcoding `y:\` paths.
- **Evidence:** Live Unity Console (`unityMCP`); `Assets/Editor/GameBuilder.cs:12,24,72,163`.
- **Player Impact:** `5/5` | **Sensory Impact:** `3/5` — Prevents broken release builds that boot without menus and eliminates startup/rendering Console errors.
- **Recommended Improvement:** Remove the 2 missing script components on `MainMenu.unity/SpikeNightTicketCanvas`, resolve the URP Overlay Camera / Canvas render target mismatch, and update `GameBuilder.cs` to read `EditorBuildSettings.scenes` dynamically and use relative project paths.
- **Suggested Implementation Strategy:** Inspect `MainMenu.unity` `SpikeNightTicketCanvas` components via `unityMCP` `manage_gameobject`/`manage_components`; inspect URP Overlay Camera stack in `New Scene.unity` / `MainMenu.unity`; refactor `GameBuilder.cs` to use `EditorBuildSettingsScene.GetActiveSceneList(EditorBuildSettings.scenes)` and `Application.dataPath`.
- **Relevant Files and Systems:** `Assets/Scenes/MainMenu.unity`, `Assets/Resources/New Scene.unity`, `Assets/Editor/GameBuilder.cs`, `Assets/Settings/Renderer2D.asset`.
- **Required Assets:** None. | **Suggested Parameters:** N/A.
- **Architecture Constraints:** Preserve all 8 build scenes in `EditorBuildSettings.asset`.
- **Dependencies:** None. | **Estimated Effort:** I: `2h`, A: `0h`, V: `1h` (Confidence: `HIGH`). | **Technical Risk:** Low-Medium.
- **Recommended Agent Specialization:** `spike_presentation_a` + `spike_qa_release`
- **Acceptance Criteria:** `0` Missing Script errors on `MainMenu` load; `0` URP `EndRenderPass` errors in PlayMode; `GameBuilder` packages all 8 scenes cleanly for Windows & Android.
- **Verification Procedure:** Open `MainMenu.unity` -> Play -> inspect `read_console` (`0` errors) + dry-run build.

### `T-04` — Fix Release Metadata, App Icon, Stray Plugins, `_Recovery` Cleanup & OFL Font Licenses
- **Category:** Release / Production | **Priority:** `P0` | **Current Status:** `MISSING` / `BROKEN`
- **Observed Problem:** `companyName: DefaultCompany`, Standalone ID `com.DefaultCompany.2D-URP`, 0 app icons, Unity splash enabled, stray `SpikeCrossCore.dll.locked_old`, 13 `_Recovery` scenes, `5440x2720` background texture (>4096 GPU cap), missing SIL OFL 1.1 notices for Inter (`fini_font_*`) and LiberationSans, prerelease packages in `manifest.json`.
- **Evidence:** `ProjectSettings/ProjectSettings.asset:15,20,42,174,305`; `Assets/Plugins/x86_64/`; `Assets/_Recovery/`; `Assets/Art/Background/`; `Packages/manifest.json`.
- **Player Impact:** `4/5` | **Sensory Impact:** `3/5` — Ensures valid Play Store/Windows install identity, prevents mobile GPU texture OOM/fallback, and resolves font licensing compliance.
- **Recommended Improvement:** Set final company name & Standalone ID, assign 512×512 app icon, delete `SpikeCrossCore.dll.locked_old` (+ `.meta`) and `Assets/_Recovery/`, cap background texture `maxTextureSize: 4096` (Android `2048` ASTC), add `THIRD_PARTY_LICENSES.txt` with SIL OFL 1.1 notices, and verify Android Target SDK >= 34/35.
- **Suggested Implementation Strategy:** Update `ProjectSettings.asset` and texture `.meta` import settings; delete stray backups; add license notice text in `Assets/StreamingAssets/` or Settings Credits modal.
- **Relevant Files and Systems:** `ProjectSettings/ProjectSettings.asset`, `Assets/Plugins/x86_64/SpikeCrossCore.dll.locked_old`, `Assets/_Recovery/`, `Assets/Art/Background/volleyball-full-court-no-lines-5440x2720.png.meta`, `Packages/manifest.json`.
- **Required Assets:** 512×512 PNG app icon (can be adapted from existing title/ball artwork; needs Owner approval).
- **Suggested Parameters:** Android `maxTextureSize = 2048` (ASTC 6x6), Standalone `4096`.
- **Architecture Constraints:** Do not remove active `SpikeCrossCore.dll` or `libSpikeCrossCore.so`.
- **Dependencies:** Owner provides final company name & icon approval. | **Estimated Effort:** I: `1h`, A: `0.5h`, V: `1h` (Confidence: `HIGH`). | **Technical Risk:** Low.
- **Recommended Agent Specialization:** `spike_qa_release`
- **Acceptance Criteria:** Zero placeholder strings in `ProjectSettings.asset`; app icon set; `0` `.locked_old` or `_Recovery` files; texture `<= 4096`; OFL notices present.
- **Verification Procedure:** Inspect `ProjectSettings.asset`, `Assets/Plugins/`, and run Windows/Android build check.

### `T-05` — Harden Save Persistence (Atomic Write, `.bak` Recovery, `v1` Migration & Escrow Recovery)
- **Category:** Persistence / Stability | **Priority:** `P0` | **Current Status:** `BROKEN` / `PARTIAL`
- **Observed Problem:** `SpikeMetaDataService.cs` writes JSON non-atomically (`File.WriteAllText`, L422), silently wipes corrupt `player_data.json` with no `.bak` (L194), has an inverted `!isLegacySave` check on `v1` migration (L308), and leaks `activePvpEscrowDiamonds` after mid-PvP crashes (L1609-1630).
- **Evidence:** `Assets/Scripts/Meta/SpikeMetaDataService.cs:194,257-351,422,1609-1630`.
- **Player Impact:** `5/5` | **Sensory Impact:** `1/5` — Prevents catastrophic player save loss and lost Diamonds on crash.
- **Recommended Improvement:** Write to `player_data.json.tmp` then copy previous save to `.bak` and atomically replace; on load failure, try `.bak` before resetting; fix line `308` (`if (isLegacySave)`); on startup with `activePvpEscrowDiamonds > 0`, refund or display clear recovery notice and clear escrow.
- **Suggested Implementation Strategy:** Implement `AtomicSaveJson()` helper in `SpikeMetaDataService.cs` (and reuse in `SpikeSettingsService.cs`); add unit tests in `P05MetaProgressionAcceptanceTests.cs` for corrupt primary + valid `.bak` and `v1` stat migration.
- **Relevant Files and Systems:** `Assets/Scripts/Meta/SpikeMetaDataService.cs`, `SpikeSettingsService.cs`, `Assets/Editor/P05MetaProgressionAcceptanceTests.cs`.
- **Required Assets:** None. | **Suggested Parameters:** Backup filename `player_data.json.bak`.
- **Architecture Constraints:** Keep `PlayerSaveData` JSON schema backward compatible.
- **Dependencies:** None. | **Estimated Effort:** I: `1.5h`, A: `0h`, V: `0.5h` (Confidence: `HIGH`). | **Technical Risk:** Low.
- **Recommended Agent Specialization:** `spike_contract_engineer`
- **Acceptance Criteria:** Corrupt primary falls back to `.bak`; `v1` save preserves spent stat points; stranded PvP escrow is handled cleanly; `P05` passes `0 FAIL`.
- **Verification Procedure:** Run `P05MetaProgressionAcceptanceTests` with new corruption/migration cases.

### `T-06` — Fix FTUE Tutorial Auto-Trigger, English Localization, Step 7 Spotlight & `Slide`/Rules Coverage
- **Category:** UI/UX / FTUE | **Priority:** `P0` | **Current Status:** `BROKEN`
- **Observed Problem:** `ScheduleStartOfGameTutorialIfEligible()` aborts whenever `SpikeMetaSession.IsMetaMatchActive == true` (`L790-794`), so real players never see the tutorial; Step 7 (`L161`) has Vietnamese dev copy (*"...để dễ test"*) and spotlights deleted BGM/SFX buttons (`L2396`); `Slide` and match rules are omitted; `SpikeMetaDataService.cs:1009-1055` returns Vietnamese fusion errors.
- **Evidence:** `SpikeSimulationManager.cs:95-162,790-794,2194-2415`, `SpikeMetaDataService.cs:1009-1055`.
- **Player Impact:** `5/5` | **Sensory Impact:** `4/5` — First-time players immediately understand Attack Serve, `80%` jump-spike, 3-tier hold-drag, `Slide`, and `11`-point win rules without dev-text jarring.
- **Recommended Improvement:** Add `bool hasCompletedTutorial` to `PlayerSaveData`; auto-open tutorial once on first-ever PvE Stage 01 launch; translate all tutorial steps & fusion errors to crisp English (removing `"để dễ test"`); fix Step 7 to spotlight the actual uGUI Pause/Settings button (`❚❚`); add a `Slide` (`E` / Slide button) step and concise match rules (`First to 11 • Max 3 touches • 3★ = 11-0`).
- **Suggested Implementation Strategy:** Update `PlayerSaveData` + `SpikeSimulationManager.ScheduleStartOfGameTutorialIfEligible()`; update tutorial step array and `ActionButtonLayoutController` spotlight target for Pause/Slide; localize `SpikeMetaDataService.cs:1009-1055`.
- **Relevant Files and Systems:** `SpikeSimulationManager.cs`, `ActionButtonLayoutController.cs`, `SpikeMetaDataService.cs`, `SpikeGameplayHudPresenter.cs`.
- **Required Assets:** None. | **Suggested Parameters:** 7 concise English steps (≤2 lines each) + `Skip Tutorial` button.
- **Architecture Constraints:** Zero C++ changes; keep `P02`/`P05` automated tests unblocked (skip auto-open when automated test harness is active).
- **Dependencies:** `T-05`. | **Estimated Effort:** I: `2.5h`, A: `0h`, V: `1h` (Confidence: `HIGH`). | **Technical Risk:** Low.
- **Recommended Agent Specialization:** `spike_presentation_a`
- **Acceptance Criteria:** Fresh save entering PvE Stage 01 auto-opens English tutorial once; persists `hasCompletedTutorial=true` on finish/skip; Step 7 highlights valid uGUI rect; `0` Vietnamese strings remain in gameplay/meta UI.
- **Verification Procedure:** Delete local save -> launch from `MainMenu` -> enter Stage 01 -> complete tutorial -> replay Stage 01 (confirm no re-open) + `P05` pass.

### `T-07` — Add 7 Missing Procedural Gameplay SFX, Pitch Variation, BGM Seam Fix & Pause Audio Sync
- **Category:** Audio | **Priority:** `P1` | **Current Status:** `MISSING` / `NEEDS_POLISH`
- **Observed Problem:** `Serve`, `Set`, `NetHit`, `Land`, `Slide`, `Toss`, `Whistle`, `PointScored`, `UI Hover`, and `Popup` are silent; 0% pitch variation causes repetition fatigue; `arenaBgmClip` lacks loop crossfade; audio does not pause when the game is paused; gain stacking risks clipping.
- **Evidence:** `BallFeedbackPresenter.cs:1765-1837,2342-2407,2544-2828,4676-4710`, `SpikeMetaAudioController.cs:606,693`, `SpikeSimulationManager.cs:616-666`.
- **Player Impact:** `5/5` | **Sensory Impact:** `5/5` — Single biggest sensory jump toward an indie-quality feel.
- **Recommended Improvement:** Synthesize procedural `AudioClip`s for Serve slap, Toss pop, Net rattle, Landing thump, Slide floor skid, Referee whistle, and Point cheer/chime in `BallFeedbackPresenter`; add `±5%` pitch jitter in `PlayPolyphonicSfx` and `SpikeMetaAudioController`; add `50ms` cosine crossfade to `arenaBgmClip`; lower/pause arena BGM & SFX on Pause; cap per-channel gain <= `0.95f` to prevent clipping; wire subtle `Hover` tick in `NightTicketButtonFX` and `Popup` whoosh in `MetaModalEntranceAnimator`.
- **Suggested Implementation Strategy:** Extend `CreatePlaceholderClips()` in `BallFeedbackPresenter.cs`; detect landing (`wasAirborne && !isAirborne`), slide entry (`SimAnimId.Slide`), toss entry (`SimAnimId.Toss`), serve (`Ball.lastAct == Serve`), net bounce (ball X near `1370` + `vx` sign flip), and score delta cleanly from `SimulationDataTable`; pause/resume `AudioSource`s via `SpikeSimulationManager` pause event.
- **Relevant Files and Systems:** `BallFeedbackPresenter.cs`, `SpikeMetaAudioController.cs`, `SpikeSimulationManager.cs`, `NightTicketButtonFX.cs`, `MetaModalEntranceAnimator.cs`.
- **Required Assets:** None (100% procedural, zero licensing risk).
- **Suggested Parameters:** Pitch jitter `0.95..1.05`; Spike pitch by tier (`Light 1.12 / Med 1.00 / Strong 0.86`); Whistle `2900–3250 Hz` dual-tone trill `0.32s`; Net rattle band-passed noise `0.16s`; Slide skid `0.24s`; Land thump `95->45 Hz` `0.09s`; Hover tick `18ms` @ `0.15` gain.
- **Architecture Constraints:** Presentation-only; zero C++ changes; zero per-frame allocations; destroy created `AudioClip`s in `OnDestroy`.
- **Dependencies:** `T-02`. | **Estimated Effort:** I: `3h`, A: `0h`, V: `1h` (Confidence: `HIGH`). | **Technical Risk:** Low.
- **Recommended Agent Specialization:** `spike_presentation_b`
- **Acceptance Criteria:** All 7 gameplay SFX + hover/popup SFX play cleanly with pitch jitter; audio pauses/resumes with Pause; no audible BGM seam click; `P04` passes `0 FAIL`.
- **Verification Procedure:** `P04BallFeedbackAcceptanceTests` + Owner Game-Feel test across rally, net hit, slide, point, pause, and menus.

### `T-08` — Fix `KnightJumping` Clipping (`52 FPS`), `KnightBump` `AnyState` & Clean `KnightAnim.controller`
- **Category:** Animation | **Priority:** `P1` | **Current Status:** `NEEDS_POLISH` / `BROKEN`
- **Observed Problem:** `KnightJumping.anim` (`1.00s`) clips frames 12–25 when `JUMP_UP_TIME = 0.45s` switches to `Fall`; `KnightBump (50)` has no `AnyState` or direct jump exit transition; `KnightAnim.controller` contains orphan `KnightJumping` state, muted `KnightIdle 0`, empty `BlendTree`, and `0.02–0.05s` blend lag; dead `AirborneState`/`IsFalling` params written every frame; redundant `Slide.png` override.
- **Evidence:** `CharacterAnimationBinder.cs:120-124,637-659,1083-1086,1303-1334`, `KnightAnim.controller:3-17,245-272,717-744,927,1128`, `KnightJumping.anim`.
- **Player Impact:** `4/5` | **Sensory Impact:** `5/5` — Eliminates stiff/clipped jump animations and sluggish bump transitions.
- **Recommended Improvement:** Set `KnightJumping.anim` `m_SampleRate = 52` (`0.50s` total so the full jump arc plays before apex); add `AnyState -> KnightBump (State == 50)` and `KnightBump -> InAir (State == 30)` with `0.00s` instant 2D sprite transition duration; remove orphan/duplicate states & dead `AirborneState`/`IsFalling` parameter calls; remove redundant `Slide.png` override (let `KnightSlide.anim` drive Slide).
- **Suggested Implementation Strategy:** Edit `KnightJumping.anim`, `KnightAnim.controller`, and `CharacterAnimationBinder.cs`; keep `State` int contract (`30=Jumping`, `50=Bump`, `100=Toss`, etc.) identical.
- **Relevant Files and Systems:** `Assets/Animation/Sprites/KnightJumping.anim`, `KnightAnim.controller`, `Assets/Presentation/Character/CharacterAnimationBinder.cs`.
- **Required Assets:** None. | **Suggested Parameters:** `KnightJumping.m_SampleRate = 52`, `m_TransitionDuration = 0.0f` for stepped sprite transitions.
- **Architecture Constraints:** Zero C++ changes; keep `P03` sprite count (`26`) and hash assertions intact.
- **Dependencies:** `T-02`. | **Estimated Effort:** I: `1.5h`, A: `0h`, V: `0.5h` (Confidence: `HIGH`). | **Technical Risk:** Low-Medium.
- **Recommended Agent Specialization:** `spike_presentation_a`
- **Acceptance Criteria:** Full 26-frame jump plays smoothly within `0.50s`; Bump triggers instantaneously from Run/Toss/Slide; `0` orphan states or missing Animator parameter warnings; `P03` passes.
- **Verification Procedure:** `P03AnimationCameraAcceptanceTests` + Owner Game-Feel test.

### `T-09` — Tiered Spike Visual/Shake Escalation, Dedupe BoomJump Rings & Localize `km/h` HUD
- **Category:** Game Feel / VFX | **Priority:** `P1` | **Current Status:** `NEEDS_POLISH`
- **Observed Problem:** `SpikeLight/Medium/Strong` look and feel nearly identical (same yellow-gold hues, same 6 particles, same starburst, same `0.14m` shake); BoomJump spawns duplicate rings from both `CharacterAnimationBinder` and `BallFeedbackPresenter`; `BallFeedbackPresenter.OnGUI()` draws Vietnamese labels (`Tốc Độ` / `Điểm chạm bóng`) via 18 `GUI.Label` calls.
- **Evidence:** `BallFeedbackPresenter.cs:143-145,1734-1744,1831-1842,2008-2011,2084,2887-2927,4171-4272`, `CharacterAnimationBinder.cs:56-70`, `CameraFollow.cs:59-62`.
- **Player Impact:** `4/5` | **Sensory Impact:** `5/5` — Makes choosing `Light` (feint), `Medium` (standard), vs `Strong` (power slam) visually and viscerally rewarding.
- **Recommended Improvement:** Give distinct color/intensity tiers (`Light`: crisp cyan-white, `0.07m` shake, 0.7x burst; `Medium`: gold-amber, `0.14m` shake, 1.0x burst; `Strong`: fiery orange-crimson, `0.22m` shake, 1.45x burst + 2nd flight sonic ring + brief `35ms` presentation hitstop flash); remove duplicate `BallFeedbackPresenter` BoomJump ring (keep `CharacterAnimationBinder` rings+afterimages); change `km/h` HUD copy to English (`SPEED` / `CONTACT`) and reduce outline calls or use uGUI text.
- **Suggested Implementation Strategy:** Pass active `SpikeTier` (`1/2/3`) into `TriggerStrikeHandExplosionAndFlightRings` and `CameraFollow.TriggerImpactShake(float scale)`; keep `BallFeedbackPresenter` `BoomJump.wav` audio trigger while suppressing its duplicate ring.
- **Relevant Files and Systems:** `BallFeedbackPresenter.cs`, `CameraFollow.cs`, `CharacterAnimationBinder.cs`.
- **Required Assets:** None. | **Suggested Parameters:** Shake `0.07 / 0.14 / 0.22m`; Burst scale `0.7 / 1.0 / 1.45x`; Colors: Light `#67E8F9`, Med `#FBBF24`, Strong `#FF4D2E`.
- **Architecture Constraints:** Presentation-only; preserve `P04` test hooks.
- **Dependencies:** `T-02`, `T-07`. | **Estimated Effort:** I: `2h`, A: `0h`, V: `0.5h` (Confidence: `HIGH`). | **Technical Risk:** Low.
- **Recommended Agent Specialization:** `spike_presentation_b` + `spike_presentation_a`
- **Acceptance Criteria:** Distinct color/burst/shake escalation across `Light`/`Medium`/`Strong`; single clean BoomJump ring set; English `SPEED` / `CONTACT` labels; `P03`/`P04` pass.
- **Verification Procedure:** `P03` + `P04` + Owner Game-Feel test.

### `T-10` — Fix Dead `"SET / SRV"` Button Label & Wire `useTouchControls` Settings Toggle
- **Category:** Gameplay / UI | **Priority:** `P1` | **Current Status:** `BROKEN` / `UNINTEGRATED`
- **Observed Problem:** UI Button 3 says `"SET / SRV"` (`P02ActionButtonBootstrap.cs:604`) while only firing `serve` (dead mid-rally); Settings `"TOUCH + KEYS / KEYS ONLY"` (`SpikeSettingsService.cs:18`) is never read by any gameplay script.
- **Evidence:** `P02ActionButtonBootstrap.cs:604`, `button_mapping.json:5`, `SpikeSettingsService.cs:18`, `SpikeInputAdapter.cs:95,1096-1101`.
- **Player Impact:** `4/5` | **Sensory Impact:** `3/5` — Eliminates a broken Setting toggle and stops players from tapping a non-functional `"SET"` button mid-rally.
- **Recommended Improvement:** Relabel Button 3 honestly to `"SERVE"` (or dim it when `stateFrame != Reset` so its availability is unmistakable); subscribe `P02ActionButtonBootstrap` / `ActionButtonLayoutController` to `SpikeSettingsService.OnSettingsChanged` so `"KEYS ONLY"` hides the touch action buttons & movement slider cleanly on desktop.
- **Suggested Implementation Strategy:** Update label & Reset-state alpha cue in `P02ActionButtonBootstrap.cs`; toggle touch HUD canvas group alpha/interactable based on `SpikeSettingsService.Instance.UseTouchControls` (default `true` on mobile, honored on desktop).
- **Relevant Files and Systems:** `P02ActionButtonBootstrap.cs`, `ActionButtonLayoutController.cs`, `SpikeSettingsService.cs`, `SpikeInputAdapter.cs`.
- **Required Assets:** None. | **Suggested Parameters:** Non-Reset Serve button alpha `0.35f`.
- **Architecture Constraints:** Keep `P02` touch injection tests working (default `useTouchControls = true`).
- **Dependencies:** `T-02`. | **Estimated Effort:** I: `1.5h`, A: `0h`, V: `0.5h` (Confidence: `HIGH`). | **Technical Risk:** Low.
- **Recommended Agent Specialization:** `spike_contract_engineer`
- **Acceptance Criteria:** Toggling `"KEYS ONLY"` in Settings hides touch controls in `New Scene.unity`; Serve button clearly reflects serve-only state; `P02`/`P05` pass.
- **Verification Procedure:** Toggle setting in `MainMenu` -> enter match -> verify HUD visibility + `P02`/`P05`.

### `T-11` — Fix Meta Back/Escape Navigation, MainMenu Exit Confirm, Settings `CloseX` & Upgrade/Vault UX
- **Category:** UI/UX | **Priority:** `P1` | **Current Status:** `NEEDS_POLISH` / `BROKEN`
- **Observed Problem:** `Escape`/Android Back navigates away from `PvECampaign`, `ShopScouting`, and `PlayerUpgrade` instead of closing open local modals; `MainMenu` has no Exit confirmation; Settings `CloseX` saves while `Escape` discards; `InventoryVault` filters show clickable faded slots with no empty-state text; `PlayerUpgrade` stone pill displays wrong class prefix & prices single-step from `ATK`; `ShowAccountLevelUpModal` is never called.
- **Evidence:** `SpikeSceneRouter.cs:130-136`, `PvECampaignScenePresenter.cs`, `ShopScoutingScenePresenter.cs`, `PlayerUpgradeScenePresenter.cs:315,352`, `InventoryVaultScenePresenter.cs`, `SpikeSharedModalsPresenter.cs:175-181,401`.
- **Player Impact:** `4/5` | **Sensory Impact:** `3/5` — Fixes jarring navigation bugs on Android Back & desktop `Esc`, removes misleading upgrade/stone UI, and celebrates account level-ups.
- **Recommended Improvement:** Register an `Action` / `Func<bool> TryCloseLocalModal` hook on `SpikeSceneRouter` so `Escape` closes local modals first; add Exit Game confirm modal on `MainMenu` Back press; make Settings `CloseX` discard unsaved edits (matching `Escape`); add empty-state labels in `InventoryVault` and disable click on filtered-out slots; fix `PlayerUpgrade` stone label to `"WS · <RARITY>"` and price preview to the selected stat; call `ShowAccountLevelUpModal` when `SettleActiveMatch` increases account level; add `"VS AI"` subtitle on `PvPArena`.
- **Suggested Implementation Strategy:** Lightweight modal-close interface (`ISceneLocalModalHandler`) checked by `SpikeSceneRouter.Update()` before `GoBack()`.
- **Relevant Files and Systems:** `SpikeSceneRouter.cs`, `MainMenuScenePresenter.cs`, `PvECampaignScenePresenter.cs`, `PvPArenaScenePresenter.cs`, `ShopScoutingScenePresenter.cs`, `PlayerUpgradeScenePresenter.cs`, `InventoryVaultScenePresenter.cs`, `SpikeSharedModalsPresenter.cs`.
- **Required Assets:** None. | **Suggested Parameters:** Empty-state copy: `"No matching stones owned."` / `"Need 3 stones of the same tier to fuse."`
- **Architecture Constraints:** Keep `P05MetaProgressionAcceptanceTests` (`66/66`) passing.
- **Dependencies:** None. | **Estimated Effort:** I: `2.5h`, A: `0h`, V: `1h` (Confidence: `HIGH`). | **Technical Risk:** Low.
- **Recommended Agent Specialization:** `spike_presentation_a`
- **Acceptance Criteria:** `Escape` closes every local modal before navigating back; `MainMenu` `Escape` prompts Exit confirm; Settings `CloseX` discards; `PlayerUpgrade` & `InventoryVault` labels/filters accurate; account level-up modal triggers; `P05` passes `66/66`.
- **Verification Procedure:** `P05MetaProgressionAcceptanceTests` + manual Escape/Back walkthrough across all 7 scenes.

### `T-12` — Scoreboard Pulse, Match Victory Celebration, Sequential Star Stamps & Gacha Reveal Polish
- **Category:** UI Animation / VFX | **Priority:** `P1` | **Current Status:** `PARTIAL`
- **Observed Problem:** Score increments, PvE `1★/2★/3★` result display, currency changes, modal closes, and `×1`/`×10` gacha pulls snap instantaneously (`0ms`), making progression and wins feel flat.
- **Evidence:** `SpikeGameplayHudPresenter.cs`, `ShopScoutingScenePresenter.cs`, `SpikeTopHudBarView.cs`, `MetaModalEntranceAnimator.cs`.
- **Player Impact:** `4/5` | **Sensory Impact:** `5/5` — High perceived indie production value at low cost using reusable coroutine presets.
- **Recommended Improvement:** Implement the 5 reusable UI animation presets specified in Section `7.9` (`ModalExit`, `CurrencyRollUp`, `StarStampReveal`, `GachaCardReveal` with tap-to-skip, `ScorePunch`) plus a pooled 40-particle court confetti burst on match victory.
- **Suggested Implementation Strategy:** Add a single lightweight helper `NightTicketUiMotion.cs` (using `Time.unscaledDeltaTime`, zero GC) shared across `SpikeGameplayHudPresenter`, `ShopScoutingScenePresenter`, `SpikeTopHudBarView`, and `MetaModalEntranceAnimator`.
- **Relevant Files and Systems:** `MetaModalEntranceAnimator.cs`, `SpikeGameplayHudPresenter.cs`, `ShopScoutingScenePresenter.cs`, `SpikeTopHudBarView.cs`, `BallFeedbackPresenter.cs`.
- **Required Assets:** None. | **Suggested Parameters:** See Section `7.9` table (`130ms` modal exit, `180ms` star stagger, `70ms` 10x card stagger, `240ms` score punch).
- **Architecture Constraints:** Must use `unscaledDeltaTime` (works during `Time.timeScale = 0`); tap-to-skip ensures zero pacing friction; keep `P05` passing.
- **Dependencies:** `T-07`, `T-11`. | **Estimated Effort:** I: `3h`, A: `0h`, V: `1h` (Confidence: `HIGH`). | **Technical Risk:** Low.
- **Recommended Agent Specialization:** `spike_presentation_a`
- **Acceptance Criteria:** Smooth unscaled animations on score, stars, gacha reveals, currency deltas, and modal closes; tap-to-skip works; `0` GC spikes; `P05` passes.
- **Verification Procedure:** Play Mode walkthrough of match win + `×10` pull + `P05`.

### `T-13` — Enable Slow-Mo Zoom on `SpikeStrong` (and/or `SpikeMedium`) in C++ *(Requires Owner `ALLOW`)*
- **Category:** Game Feel / Gameplay | **Priority:** `P2` *(P1 if Owner grants C++ `ALLOW`)* | **Current Status:** `PARTIAL`
- **Observed Problem:** `TrajectoryUpdate.cpp:48-58` triggers `1/6x` slow-mo zoom ONLY on `ActionState::Spike` (`JumpSpike`), so Touch players using `SpikeLight/Medium/Strong` never trigger slow-mo.
- **Evidence:** `core-os-lib/Source/Utils/TrajectoryUpdate.cpp:48-58`.
- **Player Impact:** `5/5` | **Sensory Impact:** `5/5` — Restores the game's signature slow-motion zoom climax for mobile/touch players.
- **Recommended Improvement:** Trigger slow-mo on `ActionState::SpikeStrong` (and optionally `SpikeMedium` above contact speed threshold) in `TrajectoryUpdate.cpp`, rebuild `SpikeCrossCore.dll` + `libSpikeCrossCore.so`, and hot-swap both plugins.
- **Suggested Implementation Strategy:** Add `ActionState::SpikeStrong` to the slow-mo condition in `TryApplyTrajectory` (`TrajectoryUpdate.cpp:48-58`), keeping `SLOW_MO_CHANCE_PERCENT` and floor-clear intact; add a `P02InputContractTest.cpp` check.
- **Relevant Files and Systems:** `core-os-lib/Source/Utils/TrajectoryUpdate.cpp`, `core-os-lib/Source/Simulation/P02InputContractTest.cpp`, `Assets/Plugins/x86_64/SpikeCrossCore.dll`, `Assets/Plugins/Android/libs/arm64-v8a/libSpikeCrossCore.so`.
- **Required Assets:** None. | **Suggested Parameters:** Trigger on `Spike` and `SpikeStrong` (`100%` or configurable in `SystemConf.h`).
- **Architecture Constraints:** **Requires explicit Owner `ALLOW` token** for `core-os-lib/Source/**`; ABI `36B/156B/4772B` unchanged; rebuild BOTH Win64 `.dll` and Android `arm64-v8a` `.so`.
- **Dependencies:** Owner `ALLOW`, `T-02`. | **Estimated Effort:** I: `1h`, A: `0h`, V: `1h` (Confidence: `HIGH`). | **Technical Risk:** Medium (native rebuild + `P03`/`P04` check).
- **Recommended Agent Specialization:** `spike_cpp_guardian` + `spike_qa_release`
- **Acceptance Criteria:** Airborne `SpikeStrong` triggers slow-mo zoom cleanly on Touch & Keyboard; C++ tests + `UnityDecoderHarness` + `P02`–`P04` pass `0 FAIL`.
- **Verification Procedure:** Native tests + `UnityDecoderHarness` + `P03`/`P04` + Owner Game-Feel test.

### `T-14` — Split `KnightToss` into Hold-Frame-12 Charge + Release Follow-Through
- **Category:** Animation | **Priority:** `P2` | **Current Status:** `PARTIAL`
- **Observed Problem:** `KnightToss.anim` plays all 33 frames continuously while `Bump` is held, desynchronizing arm throw from ball release.
- **Evidence:** `Assets/Animation/Sprites/KnightToss.anim` (`33` frames @ `26 FPS`, `loop=0`), `CharacterAnimationBinder.cs:1066-1070`.
- **Player Impact:** `3/5` | **Sensory Impact:** `4/5` — Keeps hand visually aligned with the hovering ball until release.
- **Recommended Improvement:** Split `Tossing.png` into `KnightTossHold.anim` (frames `0..12`, clamps on frame 12 while `SimAnimId.Toss` active) and `KnightTossRelease.anim` (frames `13..32` one-shot when `Toss` exits on release).
- **Suggested Implementation Strategy:** Create 2 `.anim` slices from existing `Tossing.png` (`33` sprites already imported), wire `KnightTossHold -> KnightTossRelease -> OnTheGround` in `KnightAnim.controller`.
- **Relevant Files and Systems:** `Assets/Animation/Sprites/Tossing.png`, `KnightAnim.controller`, `CharacterAnimationBinder.cs`.
- **Required Assets:** Existing `Tossing.png`. | **Suggested Parameters:** Hold `26 FPS` (`0.46s` to frame 12, then clamp), Release `30 FPS` (`0.67s`).
- **Architecture Constraints:** Zero C++ changes.
- **Dependencies:** `T-08`. | **Estimated Effort:** I: `1.5h`, A: `0.5h`, V: `0.5h` (Confidence: `HIGH`). | **Technical Risk:** Low.
- **Recommended Agent Specialization:** `spike_presentation_a`
- **Acceptance Criteria:** Character holds frame 12 for any `Bump` hold duration (`0.2s..2.0s`) and plays frames `13..32` on release; `P03` passes.
- **Verification Procedure:** `P03` + Owner Game-Feel test.

### `T-15` — Landing/Slide Dust VFX, Net Ripple & Per-Character Meta Portrait Differentiation
- **Category:** VFX / Visual Polish | **Priority:** `P2` | **Current Status:** `MISSING` / `NEEDS_POLISH`
- **Observed Problem:** Landings, slides, and net impacts have zero visual effects; `MainMenu`, `PvE`, `PvP`, and `ShopScouting` show identical hardcoded hero/rival sprites regardless of athlete/boss.
- **Evidence:** `CharacterAnimationBinder.cs:56-70`, `CourtLineRenderer.cs`, `MainMenuScenePresenter.cs:182`, `PvECampaignScenePresenter.cs:376`, `PvPArenaScenePresenter.cs:211,234`, `ShopScoutingScenePresenter.cs:258`.
- **Player Impact:** `3/5` | **Sensory Impact:** `4/5` — Adds tactile court/net feedback and makes unlocking/fighting different athletes visually distinct.
- **Recommended Improvement:** Add pooled floor dust puffs on landing/slide and a `0.18s` damped horizontal net ripple on net contact; bind rarity-tinted rim/jersey accent + class emblem + alternate pose mapping (`idle/jump/serve/spike`) per character ID across Meta screens.
- **Suggested Implementation Strategy:** Reuse `BoomJumpVfxPool` pattern for dust; add damped sine wave vertex offset in `CourtLineRenderer` net renderer; add a pure presentation lookup table `CharacterVisualProfile` in `SpikeMetaVisualFactory.cs`.
- **Relevant Files and Systems:** `CharacterAnimationBinder.cs`, `CourtLineRenderer.cs`, `SpikeMetaVisualFactory.cs`, `MainMenuScenePresenter.cs`, `PvECampaignScenePresenter.cs`, `PvPArenaScenePresenter.cs`.
- **Required Assets:** Existing sprites/poses (0 new external art required). | **Suggested Parameters:** Dust `8` puffs `0.28s`; Net ripple `0.07m` amp, `22 Hz`, `0.18s` decay.
- **Architecture Constraints:** Zero C++ changes; zero GC in `Update`.
- **Dependencies:** `T-07`, `T-09`. | **Estimated Effort:** I: `3h`, A: `0h`, V: `0.5h` (Confidence: `MEDIUM-HIGH`). | **Technical Risk:** Low.
- **Recommended Agent Specialization:** `spike_presentation_a` + `spike_presentation_b`
- **Acceptance Criteria:** Dust triggers on land/slide; net visibly ripples on net hit; switching athletes/stages visually changes lobby/dossier appearance; `P03`–`P05` pass.
- **Verification Procedure:** `P03`/`P04`/`P05` + Play Mode walkthrough.

### `T-16` — Eliminate 60 Hz Hot-Path Allocations & `ReadPixels` First-Frame Hitches
- **Category:** Performance | **Priority:** `P2` | **Current Status:** `NEEDS_POLISH`
- **Observed Problem:** `SpikeSimulationManager.StepOnce()` calls `BuildTraceSummary()` (`L1033`) and `Environment.GetEnvironmentVariable("SPIKE_INPUT_TRACE")` (`L1103`) every 60 Hz tick; `SimulationEntityReader.GetReadableTexturePixels()` (`L561-593`) triggers synchronous GPU `Blit`+`ReadPixels` stalls once per sprite sheet on first play; `Renderer2D.asset` has `m_UseNativeRenderPass: 0`.
- **Evidence:** `SpikeSimulationManager.cs:1033,1103,1153`, `SimulationEntityReader.cs:561-593`, `Assets/Settings/Renderer2D.asset:28`.
- **Player Impact:** `3/5` | **Sensory Impact:** `3/5` — Eliminates micro-stutters on first jump/spike/slide and reduces mobile CPU/GC overhead.
- **Recommended Improvement:** Cache `SPIKE_INPUT_TRACE` once in `Awake()` and skip `BuildTraceSummary()` when `!showInputTraceHud && !traceEnvEnabled`; pre-warm or enable `Read/Write` on small character sprite sheets (or precompute opaque bounds in EditMode) to eliminate runtime `ReadPixels` stalls; enable `m_UseNativeRenderPass: 1` on Android if supported cleanly.
- **Suggested Implementation Strategy:** Cache env flag at startup; guard `PushInspectorAttackServeConfigToCppRamIfChanged()` inside `#if UNITY_EDITOR`; pre-warm `SimulationEntityReader` sprite metric cache on match start during transition fade.
- **Relevant Files and Systems:** `SpikeSimulationManager.cs`, `SimulationEntityReader.cs`, `Assets/Settings/Renderer2D.asset`.
- **Required Assets:** None. | **Suggested Parameters:** N/A.
- **Architecture Constraints:** Preserve `SimulationEntityReader` centroid alignment accuracy (`P03`).
- **Dependencies:** `T-02`. | **Estimated Effort:** I: `1.5h`, A: `0h`, V: `0.5h` (Confidence: `HIGH`). | **Technical Risk:** Low.
- **Recommended Agent Specialization:** `spike_contract_engineer` + `spike_presentation_a`
- **Acceptance Criteria:** `0` `GetEnvironmentVariable` calls in `StepOnce()`; `0` mid-rally `ReadPixels` stalls; `P02`–`P04` pass.
- **Verification Procedure:** Code check + Unity Profiler / `P03` verification.

---

## 15. Three-Day Execution Roadmap

**Capacity Assumption:** 1 Owner + AI coding agents, ~6–8 productive hours/day (18–24 real hours total, NOT 72 hours), reserving ~30% of each day for Unity Editor QA runs, human Game-Feel review, and platform builds.

### Day 1 — Clear All P0 Release Blockers & Broken Tests (~7.5h)
- **Parallel Batch 1A (Security & Persistence — no overlapping files):**
  - `T-01` (`spike_contract_engineer` + `spike_presentation_a`: strip `⚡ RAM STATS`, `F1`/`F2`, lock PvP `R`/Restart, add PvP Home forfeit confirm)
  - `T-05` (`spike_contract_engineer` after `T-01` or separate: atomic `.bak` save + `v1` migration + escrow recovery)
  - `T-03` (`spike_presentation_a`: fix `MainMenu` 2× Missing Scripts, URP RenderPass error, `GameBuilder.cs` 8-scene list)
- **Sequential Core Fix:**
  - `T-02` (`spike_presentation_a` + `spike_presentation_b` + `spike_qa_release`: fix live `P02:452`, `P03` slow-mo exit/tracking, `P04` trail/tier/`km/h`, Exhibition victory reset)
- **Parallel Batch 1B (Metadata & FTUE):**
  - `T-04` (`spike_qa_release` + Owner icon/company sign-off: `ProjectSettings.asset`, delete `.locked_old` & `_Recovery`, `4096/2048` texture cap, OFL notices)
  - `T-06` (`spike_presentation_a`: fix FTUE auto-open on Stage 01, English copy, fix Step 7 spotlight, add `Slide` & rules)
- **Day 1 Gate (`spike_qa_release`):** `Spike/Run Full QA Acceptance Suite (P02-P05)` = **`0 FAIL`**, `0` Console errors.

### Day 2 — High-Impact Sensory, Animation & UX Polish (~7.5h)
- **Parallel Batch 2A (Audio & Animation — zero file overlap):**
  - `T-07` (`spike_presentation_b`: 7 missing gameplay SFX + pitch jitter + BGM seam fix + pause audio sync + hover/popup SFX)
  - `T-08` (`spike_presentation_a`: `KnightJumping` `52 FPS`, `KnightBump` `AnyState`, clean `KnightAnim.controller`, dedupe Slide)
- **Parallel Batch 2B (Controls, VFX & Meta UX):**
  - `T-09` (`spike_presentation_b` + `spike_presentation_a`: tiered spike visuals/shake, dedupe BoomJump rings, English `SPEED/CONTACT` HUD)
  - `T-10` (`spike_contract_engineer`: relabel `"SERVE"`, wire `useTouchControls`)
  - `T-11` (`spike_presentation_a`: `Escape`/Back local modal routing, MainMenu Exit confirm, Settings `CloseX`, Upgrade/Vault fixes, `ShowAccountLevelUpModal`)
- **Optional Day 2 Afternoon (if Owner grants C++ `ALLOW`):**
  - `T-13` (`spike_cpp_guardian` + `spike_qa_release`: enable slow-mo zoom on `SpikeStrong`, rebuild `.dll` + `.so`)
- **Day 2 Gate:** `spike_unity_guardian` (`APPROVED`) + `P02`–`P05` (`0 FAIL`) + **Owner Game-Feel Session**.

### Day 3 — UI Juice, Final Polish & Full Platform Verification (~6.5h)
- **Morning (Recommended Polish):**
  - `T-12` (`spike_presentation_a`: `NightTicketUiMotion` — modal exit, currency roll-up, sequential star stamps, gacha card flip, score punch)
  - `T-16` (`spike_contract_engineer`: cache env var, pre-warm `ReadPixels` cache)
  - *(Stretch only if ahead of schedule: `T-14` `KnightToss` hold-12 split, `T-15` dust/net ripple/meta portraits)*
- **Afternoon (Mandatory Release Verification — DO NOT SKIP):**
  - Run full C++ suites (`P02InputContractTest`, `SimulationArchTest`, `SimSnapshotCoverageTest`, `SimulationNativeTest`), `.NET` `UnityDecoderHarness`, and Unity Editor `Full QA Suite (P02-P05)` = **`0 FAIL`**.
  - Build **Windows `x86_64`** and **Android `arm64-v8a` `.apk`** via fixed `GameBuilder.cs`.
  - Complete end-to-end human playthrough on Windows + physical Android phone (Fresh Launch -> Tutorial -> PvE Stage 01 -> Upgrade -> Gacha `×1`/`×10` -> PvP Stake -> Pause/Resume -> Quit/Relaunch Save check).
  - Clean Git commit & release tag across `workspace-root`, `core-os-lib`, and `Unity`.

### Scope Tiers
1. **Minimum Viable Completion Scope (Fallback if time is tight — ~1.5 days):** `T-01`, `T-02`, `T-03`, `T-04`, `T-05`, `T-06`, `T-07`, `T-08`.
2. **Recommended Completion Scope (Realistic 2.5–3 days):** Minimum + `T-09`, `T-10`, `T-11`, `T-12`, `T-13` *(if `ALLOW` granted)*, `T-16`.
3. **Stretch Goals:** `T-14`, `T-15`.

---

## 16. AI Agent Assignment and Dependencies

| Agent | Assigned Tasks | Shared File / Merge Conflict Watch |
|---|---|---|
| `spike_contract_engineer` | `T-01` (part), `T-05`, `T-10`, `T-16` (part) | `SpikeSimulationManager.cs`, `ActionButtonLayoutController.cs`, `SpikeMetaDataService.cs` — run sequentially against `spike_presentation_a` on `SpikeSimulationManager.cs` |
| `spike_presentation_a` | `T-01` (HUD), `T-02` (`P03`/Exhibition), `T-03`, `T-06`, `T-08`, `T-09` (Camera), `T-11`, `T-12`, `T-14`, `T-15` (Meta/Net) | `KnightAnim.controller` (`T-08` before `T-14`), `CameraFollow.cs` (`T-02` before `T-09`), `SpikeSimulationManager.cs` |
| `spike_presentation_b` | `T-02` (`P04`), `T-07`, `T-09` (VFX), `T-15` (Dust) | `BallFeedbackPresenter.cs` — run `T-02` -> `T-07` -> `T-09` sequentially on this file |
| `spike_cpp_guardian` | `T-13` *(ONLY with explicit Owner `ALLOW`)* | `core-os-lib/Source/Utils/TrajectoryUpdate.cpp` (write-locked otherwise) |
| `spike_unity_guardian` | Read-only diff audit after Day 1 & Day 2 | None (read-only) |
| `spike_qa_release` | `T-02` (verification), `T-04`, Day 1/2/3 `Full QA` + Builds | Exclusive `editor.lock` holder |

---

## 17. Deferred Improvements (Post-Release Backlog — P3)

1. **Full 3v3 Teammate & Multi-Opponent AI** (`AIInputSystem.cpp` & `FramePreparationSystem.cpp` currently 1v1; requires major C++ AI coordination work).
2. **Player & AI Blocking Mechanic + Double-Touch / Net-Fault Enforcement** (requires C++ `ALLOW`, new `Block` sprite sheet/clip, new HUD control, and balance testing).
3. **Class-Specific AI Personalities (`WS` / `MB` / `Se`) & AI Attack Serve / Slide** (C++ AI behavior expansion).
4. **Dedicated `Victory`, `Defeat`, `Landing`, and Per-Athlete Custom Sprite Sheets** (external 2D art production).
5. **Custom Licensed OST & Studio Foley Audio Pack** (procedural audio + `BoomJump.wav` cover initial indie launch).
6. **Gacha Pity Counter, PvP ELO Ladder & Online Server Integration** (separate Server/Meta expansion milestone).
7. **Legacy Input Manager -> Full Unity New Input System Migration** (`activeInputHandler: 2` works for release; full migration can follow post-launch).
8. **Deleting Unused Legacy Runtime Meta Views** (`SpikeMainMenuController`, `SpikeMetaArenaViews`, `SpikeMetaRosterViews`, `SpikeMetaInventoryView`, `SpikeMatchResultOverlay` ~6k LOC) once confirmed zero test dependencies.

---

## 18. Final Release Verification Checklist

- [ ] **Security & Exploits:** `⚡ RAM STATS` hidden in Release; `F1`/`F2` disabled in Release; `R` reset disabled in Release; Pause -> `RESTART` locked in staked PvP; Pause -> `HOME` confirms Diamond forfeit.
- [ ] **Metadata & Assets:** Real `companyName` & Standalone ID; 512×512 app icon assigned; `SpikeCrossCore.dll.locked_old` & `Assets/_Recovery/` deleted; background texture `<= 4096` (Android `2048` ASTC); SIL OFL 1.1 notices bundled.
- [ ] **Scene & Rendering Integrity:** `0` Missing Scripts on `MainMenu.unity/SpikeNightTicketCanvas`; `0` URP `Renderer2D` `EndRenderPass` errors in PlayMode; `GameBuilder.cs` includes all 8 scenes.
- [ ] **Automated QA (`0 FAIL`):**
  - [ ] C++ `SimulationNativeTest`, `SimulationArchTest`, `SimSnapshotCoverageTest (68/68)`, `P02InputContractTest` = `0 FAIL`.
  - [ ] `.NET` `UnityDecoderHarness` = `19/19 PASS`, `0` failures.
  - [ ] Unity Editor `Spike/Run Full QA Acceptance Suite (P02-P05)` = **`totalFailed=0`**, `0` Console errors.
- [ ] **Persistence & FTUE:** Fresh save auto-opens English tutorial on Stage 01 (with `Slide` & rules) and persists completion; corrupt save recovers from `.bak`; `useTouchControls` toggle works.
- [ ] **Audio & Game Feel:** All 7 new gameplay SFX + pitch jitter + pause audio sync verified; `KnightJumping` completes cleanly; tiered spikes feel distinct; Owner Game-Feel sign-off recorded.
- [ ] **Target Platform Builds:** Windows `x86_64` and Android `arm64-v8a` `.apk` launch cleanly into `MainMenu`, run at steady 60 FPS, fit notched 20:9 & 16:9 safe areas, and persist saves across restart.

---

## 19. Evidence, Limitations and Uncertainties

- **Direct Runtime Evidence Collected in This Audit:**
  - C++ Native Binaries (`build_win64/Release/`): `SimulationNativeTest.exe` (PASS), `SimulationArchTest.exe` (PASS), `SimSnapshotCoverageTest.exe` (`68/68`, `0` fail), `P02InputContractTest.exe` (exit `0`, natural-rally spike fixture `BLOCKED`).
  - `.NET` `UnityDecoderHarness`: Exit `0`, `19/19` sections PASS, `0` failures (`20` runtime snapshot `validationWarnings` in `scenario_A_*`, `27` CS0649/0169 & `4` CS0414 build warnings).
  - Live Unity Editor (`unityMCP`, `editor.lock` acquired & released, 0 files modified): `AssetDatabase` confirmed `Tossing.png` (`33` sprites) & `Jumping.png` (`26` sprites), `0` C# compiler errors; `Data Table Pipeline` (`5/5 PASS`), `P05 Meta Progression` (`66/66 PASS`), `P02` (`1` Edit fail), `P03` (`3` Edit / `4` Play fails), `P04` (`3` Edit / `3` Play fails), `Full QA Suite` (`totalFailed=5`); Console surfaced 2× Missing Scripts on `MainMenu/SpikeNightTicketCanvas` and PlayMode URP `Renderer2D` RenderPass mismatch.
- **Audit Limitations & Uncertainties:**
  1. **No Physical Android Device Profiling:** Thermal throttling, 60 FPS frame pacing, touch ergonomics, and actual `5440x2720` texture memory impact on mid-range Android phones were assessed statically and remain a **Verification Gap**.
  2. **Zero-Screenshot Policy (`AGENTS.md` §4.4):** Visual aesthetics, layout proportions, and animation fluidity were audited via serialized scene/prefab/controller/code inspection rather than running-game screenshots.
  3. **Audio Provenance Unknown:** `BoomJump.wav` and several sprite/background PNGs have no license metadata on disk; Owner must confirm rights before commercial store publication.
  4. **Unverified `P02`–`P04` Failure Root Causes:** Several `P03`/`P04` failures (e.g., `P04:431` trail cap `0.81s vs 0.95s` or `P04:566` `km/h` `53.46 vs 55.0..55.6`) may be stale test expectations from recent `9.20m`/Pythagorean changes rather than runtime regressions—`T-02` must distinguish test drift from genuine bugs before fixing.

---

## 20. Final Release Readiness Verdict

**Verdict: NOT RELEASE-READY — CONDITIONAL RELEASE CANDIDATE AFTER DAY 1–2 P0/P1 EXECUTION**

The Spike Cross Remastered already has an **unusually strong engineering backbone** (deterministic C++20 ECS, clean 8-scene Meta loop passing `66/66` `P05` tests, responsive UI animations, and dual-platform native binaries). However, **it must not be released today** due to 9 confirmed P0 issues—most notably the live `⚡ RAM STATS` cheat panel, the staked-PvP infinite-retry exploit, `GameBuilder.cs` dropping all 7 Meta scenes, live `P02`/`P03`/`P04` QA failures (`totalFailed=5`), `MainMenu` missing scripts, disabled FTUE with Vietnamese dev text, and placeholder `DefaultCompany` / missing app icon metadata.

Executing the **Minimum Viable Completion Scope (`T-01`–`T-08`)** in Days 1–1.5 removes every release blocker and fixes the largest audio/animation deficiencies; adding the **Recommended Polish (`T-09`–`T-13`, `T-16`)** on Days 2–3 will bring the project to a genuinely polished, shippable indie release standard.

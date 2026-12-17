# MASTER PROJECT DOCUMENTATION — THE SPIKE CROSS REMASTERED (`ProjectTotNghiep`)
**Version:** `2.3.0` | **Last Updated:** `2026-11-25`

> **WARNING — RESTRICTED MASTER DOCUMENT (`docs/AgentPackets/_master/MASTER_PROJECT_DOCS.md`):**
> - **Sole Writer:** `spike_discovery_analyst`
> - **FORBIDDEN READERS:** `Main Orchestrator` and all Coding, Guardian & QA SubAgents (`spike_presentation_a`, `spike_presentation_b`, `spike_contract_engineer`, `spike_unity_guardian`, `spike_cpp_guardian`, `spike_qa_release`) are **STRICTLY FORBIDDEN** from reading this file!
> - Each SubAgent MUST read ONLY its own isolated `< 75`-line slice inside `docs/AgentPackets/<agent_name>/AGENT_DOC.md`.
> - For Mode A New-Session Onboarding, read the root `.md` suite indexed in [AI_START_HERE.md](file:///y:/Learn/ProjectTotNghiep/AI_START_HERE.md).

---

## 1. SYSTEM ARCHITECTURE, BENCHMARK & SOURCE OF TRUTH INVARIANT
- **Engine-Independent Runtime + Cross-Platform Client:** Headless C++20 ECS Volleyball Simulation Runtime (`10,000` concurrent matches in `5s` @ `200+ ticks/s` = `>2M steps/sec` in `~400 MB RAM` / `~20% CPU`) + Unity 6 (`6000.5.8f1` URP) Client (`SpikeCrossCore.dll` on Windows `x86_64` + `libSpikeCrossCore.so` `arm64-v8a` at `60 FPS` inside Android `.apk`).
- **Authoritative Pipeline:**
  `UI/Keyboard Input -> SpikeInputAdapter (36B + InputTraceItem[10]) -> SpikeNativeBridge.Get_data(input) -> C++ Intent -> 16-Step C++ ECS Systems -> C++ Authoritative Components/State -> C-ABI Snapshot (NativeSimData 4772B) -> SimulationDataTable (OnSnapshotCommitted) -> Unity Micro-Consumers`
- **Source of Truth Lock & Rollback Journal:**
  - `core-os-lib/Source/` is 100% write-locked unless the Owner grants an explicit per-task `ALLOW` token.
  - Any temporary debug file I/O (e.g., rally-scoped `ballPos.csv`) must be logged in `report/TEMP_DEBUG_RESTORE_JOURNAL.md`, promoted to a permanent regression test in `P02InputContractTest.cpp`, and **100% reverted** from C++/DLL.
  - Intentional Phase-1 choices (`Bot.atk = 20` slow float trajectory for `Spike` testing, separate `ballPositionPool` for `1-to-1` character archetype alignment, `DEFAULT_MATCH = 0`, 3v3 slots `1,2,4,5`) must **never** be misdiagnosed as bugs.

---

## 2. ACTIVE TECHNICAL CONTRACTS (`v2.3.0` — `2026-11-25`)

### 2.1 C++ Native Simulation, Config, Trajectory, Net Handshake & ABI (`spike_cpp_guardian` Scope)
- **ABI Byte Layout (`#pragma pack(4)` in `SimulationApi.h` / `SpikeNativeBridge.cs`):**
  - `sizeof(Input / NativeSimInput) == 36` (`buttonCount` + `buttonIds[8]`, IDs `1..8` + `9=JumpSpike`).
  - `sizeof(SimEntityData / NativeSimEntity) == 156`: `+40 isGrounded(2B)`, `+42 airborneState(2B)`, `+88 size` (`BallSize = 28.8x28.8 px` = `0.36m`), `+100 actionState` (carries `Ball.lastAct` on `ENTITY_BALL = 7`), `+108 characterIntent` (carries `shouldZoomInCamera` on `ENTITY_BALL = 7`), **`+124..+143` `20B` Union** (`SimBallTrajectoryData` on `BALL` vs `SimCharacterPresentationData { animId [SimAnimId], cooldownAction, cooldownRemainMs, cooldownDurationMs, reserved }` on Characters).
  - `sizeof(data / NativeSimData) == 4772`: `+16 entities[4]` (`{0:PLAYER, 3:OPPONENT_1, 7:BALL, 6:NET}`), `+640 matchState`, `+668 rallyState` (`+673 slowMoFramesRemaining`, `+674 spikeContactHeight`), `+676 formattedJson[4096]`.
  - Aux exports: `Sim_CheckAndResetMatch`, `Sim_Get/Set/ResetCharacterStats`, **`Sim_GetAttackServeConfigPtr()`** (live C++ RAM pointer `&SystemConfig::g_attackServeConfig` to `24B` `SimAttackServeConfig`), `Sim_GetSlowMoFramesRemaining`, `Sim_GetLastSpikeContactHeight`, plus API v2 JSON/schema.
- **Jump `80%` Gate, 3-Step Dynamic Cooldowns & 2-Phase Hold-`Bump` Attack Serve (`SystemConf.h`, `PlayerInputSystem.cpp`, `UpdateTrajectoryFromIntent.cpp`):**
  - `JUMP_UP_TIME = 0.45f`, `MIN_SPIKE_HEIGHT_RATIO = 0.80f`; airborne strikes require `>= 80%` jump ascent and call `CancelJumpAscentOnStrike` on ball contact.
  - Cooldowns: `jumpTime = BASE_JUMP_TIME_UP * (jump / BASE_JUMP_STAT) -> cooldownMs -> remainTime` (`Serve = 0ms`, `Bump = 300ms` **only on ball contact**, airborne `Spike*` only on ball contact).
  - 2-Phase Attack Serve (outside cooldown gate when `stateFrame == 0 && servingTeam == LEFT`): Hold `Bump` -> `PrepareAttackServe (13)` (`NormalizeAttackServeA` scales `|a| >= 0.1f` by `0.001f`, clamping at `3x` Set spread `-0.0008889f` & `4.30m` apex `609 px`); Release `Bump` -> `LaunchAttackServe (14)` (`tossV0 = 85`, `stateFrame = -1`, `touchCount = 0`, `lastAct = Bump`, allowing airborne jump-serve past `LEFT_9M = 650` and clamping back to `650` if landing with `touchCount == 0`).
- **Swept Net Upper-Corner Handshake, `1/6` Slow-Motion & 2-Stage Bounce (`AABB.h`, `ApplyIntentToComponent.h`, `SimulationRuntime.cpp`):**
  - Single-Commit `Apply`: `AABBHelper::GetCollisionFace` uses minimum penetration (`overlapTop <= overlapSide`) paired with `ApplyBallTrajectory` swept `[enterX, exitX]` vs `[1337.2, 1374.0]` clamping (`±0.05 px` inside net AABB), preventing upper-corner net deadlocks.
  - Slow-Mo (`30 frames = 500ms`, `1/6` world frame-gating) triggers ONLY on valid `Spike` contact while `stateFrame == -1` and clears immediately (`TriggerSlowMotion(0)`) on floor impact (`SLOW_MO_SCORE_CHANCE_PERCENT = 0`).
  - 2-Stage Parabolic Bounce (`k = 48.0f`, `BOUNCE_C_MULTIPLIER = 120.0f`, `retainRatio = 0.55f`) + Zero-Lag Reset at `stateFrame == 0` (`lastAct` preserved across `stateFrame > 0` bounces and reset to `None` only at `stateFrame == 0`).

### 2.2 Unity Contract, Hot-Reload Bridge & Input Layer (`spike_contract_engineer` Scope)
- **`SpikeNativeBridge.cs`:** Enforces `36B / 156B / 4772B` ABI, **Shadow-Copy Native DLL Hot-Reload** (`Temp/SpikeNativeHotReload/SpikeCrossCore_hot_<ticks>_<seq>.dll` via `LoadLibrary`/`GetProcAddress`/`FreeLibrary`), live RAM `Sim_GetAttackServeConfigPtr` read/write/restore, `Sim_Get/SetCharacterStats` (`PLAYER=300/80/300/300`, `OPPONENT_1=20/85/85/90`), and `#if UNITY_5_3_OR_NEWER` guards for standalone `UnityDecoderHarness`.
- **`SimulationDataTable.cs` & `SimulationEntityReader.cs`:** Double-buffered snapshot store unpacking `GetEntityAnim`, `TryGetEntityCooldown`, `Ball.lastAct`, `Ball.shouldZoomInCamera` (`stateFrame == 0 -> true`), `SlowMoFramesRemaining`, `SpikeContactHeight`, and full `ballTrajectory` even in `Reset`. `SimulationEntityReader` (`[100]`, `#if UNITY_5_3_OR_NEWER`) is the sole writer of `Transform.position` & `Transform.localScale`.
- **`SpikeInputAdapter.cs`, `UIButtonTest.cs`, `P02ActionButtonBootstrap.cs`, `ActionButtonLayoutController.cs`:** `"Bump"` hold/release; `"Spike Medium"` default `DedicatedSpike` hold-drag (`>= 0.22s/0.25s`) mode switcher (switches `SpikeLight/Medium/Strong` without firing on drag-release + direct `Action_5..7` taps); context `Jump (5) / JumpSpike (9)`; `55%..260%` scalable movement slider in `⚙ CUSTOM UI`; `⚡ RAM STATS`; and zero-alloc `InputTraceItem[10]` (`Pressed` vs `Hold`).

### 2.3 Unity Presentation A: `SimAnimId`, Cinemachine + `lastAct` Camera, Pause & `[INPUT_TRACE]` HUD (`spike_presentation_a` Scope)
- **`CharacterAnimationBinder.cs` (`[-50]`):** Strictly `anim`-blindness compliant — consumes ONLY `GetEntityAnim`, `TryGetEntityCooldown`, and `SlowMoFramesRemaining` (`Animator.speed = 1/6` in slow-mo, `0` on pause).
- **`CameraFollow.cs` (`[200]`):** `com.unity.cinemachine@3.1.6` Dual-VCam (`4.95m <-> 3.10m` `0.40s` slow-mo zoom, terminated immediately on `stateFrame > 0`), **2-State `Ball.lastAct` Prep Zoom (`0.80x = 3.96m` on `Reset/LaunchAttackServe/Bump/Set` vs `1.00x = 4.95m` on `Serve/Spike*`, preserved across `stateFrame > 0` bounces)**, and High-Speed Spike Smoothing (`0.16s` spiker hold + `0.32s` S-curve).
- **`SpikeSimulationManager.cs` (`[-100]`):** Immediate `60 Hz` start (`showPreMatchStartScreen = false`), Two-Layer Pause (`Time.timeScale = 0f`), scoreboard HUD, and top-left `INPUT TRACE` HUD + `[INPUT_TRACE] tick=...` Console log (`PRESSED` vs coalesced `HOLD`, `0 B` idle GC).

### 2.4 Unity Presentation B: Sim-Unit Ribbon Trail, 48-Dot Attack Serve Preview + RAM Ptr, Sonic Waves, Tilt, Spike HUD & Polyphonic Audio (`spike_presentation_b` Scope)
- **`BallFeedbackPresenter.cs` (`[32000]`):** Sim-unit ribbon trail (`trailBaseWidth=6.40 px`, `trailBaseSpeed=160 v0`, `trailSpeedMultiplier=1.0`, `PausedTrailLifetimeExtension=3600s`); 48-dot White-with-Black-Outline Attack Serve preview (`P04_AttackServeTrajectoryRoot`, 129-point 2D arc-length sampler, `2.4 dots/s` apex flow) + Live C++ RAM Inspector tuning (`Sim_GetAttackServeConfigPtr`); 100% 3x 3-wave sonic floor rings (`0.66m..9.75m`) + `15%` (`13.5°`) Z-tilt (excluding `ENTITY_BALL`); horizontal side-by-side Spike `km/h` & `m` HUD (`0%->80%->100%` rise/scale); 8-channel polyphonic non-interrupting `sfxPolyphonicPool` (`BoomJump.wav` `1.5s + 0.5s` cosine tail) + Arena BGM.

### 2.5 Guardian & Log-Only QA (`spike_unity_guardian` & `spike_qa_release` Scope)
- **Guardian:** Enforces 5 Clean Architecture invariants + upper-layer `anim`-only blindness + `#if UNITY_5_3_OR_NEWER` standalone harness compatibility.
- **QA (`editor.lock`):** Verifies NTFS `.dll` + `.so` sync, `0` `CS*` errors, `P02InputContractTest` (`455+`), `UnityDecoderHarness` (`19/19`), and `P02 / P03 / P04` menu suites (`0 FAIL`, zero screenshots/video).

---

## 3. FOLDER PARTITIONING MAP (`<= 75` LINES PER SUBAGENT)
1. `docs/AgentPackets/spike_cpp_guardian/AGENT_DOC.md`
2. `docs/AgentPackets/spike_contract_engineer/AGENT_DOC.md`
3. `docs/AgentPackets/spike_presentation_a/AGENT_DOC.md`
4. `docs/AgentPackets/spike_presentation_b/AGENT_DOC.md`
5. `docs/AgentPackets/spike_unity_guardian/AGENT_DOC.md`
6. `docs/AgentPackets/spike_qa_release/AGENT_DOC.md`
## 2026-12-10 focused Android tutorial / PvE court discovery
- `Assets/Resources/MetaData/base_data.json` and `Assets/StreamingAssets/base_data.json` match SHA256 `e6044f107ba10ec7e15d2373aabc0567677aa3b7146be1a5ad19327441d4142a` (752 lines). Stage number 1 (`stage_tut_01`) selects `TutorialStage1` at lines 406-428; stage number 4 is `stage_01` at lines 480-500 and has no `sceneName`.
- `Assets/Scripts/Meta/SpikeMetaSession.cs` (547 lines; SHA256 `1b526bbadedc49e100f38de67d43df0998c3a7977788ffe08572977a235e2fca`) defaults non-tutorial PvE to `GameplayStage` in `ConfigurePvEMatch` lines 241-268; `LoadGameplayScene` resolves and loads it at 505-517.
- `ProjectSettings/EditorBuildSettings.asset` (46 lines; SHA256 `a4fbd108ee0d174930247848077665b47376b8c76a31110e29de42ce43212691`) enables `GameplayStage` and `TutorialStage1..3`. Scene YAML contains one `SpikeSimulationManager` in each; only tutorial scenes add `SpikeInteractiveTutorialDirector`.
- `Assets/Scripts/Simulation/SpikeSimulationManager.cs` (3291 lines; SHA256 `6974262da3c94b0d14b8ac3119d57574e3ca1a8ebf3d7c84c16a96b98a5909f5`) loads Android StreamingAssets via UnityWebRequest and calls native `Sim_Initialize` at 516-638. `Assets/Scripts/Native/SpikeNativeBridge.cs` (2233 lines; SHA256 `68956e5f5b29f94575c8fce8a2be9c3c0c2b8d70c2ef6a90f509cea61c81904b`) routes non-Editor native calls through DllImport at 1048-1065.
- `Assets/Plugins/Android/libs/arm64-v8a/libSpikeCrossCore.so` SHA256 `f6b0e3694219bb4a1bc7850c2343c9445e07acd6bceb41715eece72f001c15fc` is AArch64 and exports `Sim_Initialize`, `Get_data`, and tutorial functions; its plugin importer enables Android ARM64. No APK or Android Player log was found in workspace; `adb` unavailable on PATH. Native crash vs managed failure cannot be distinguished yet.
- Invariant: `Input -> SpikeInputAdapter -> Get_data(input) -> C++ Intent -> C++ Systems -> C++ State -> NativeSimData -> SimulationDataTable -> Unity Presenters -> Unity View`; do not work around a court-start fault in upper-layer state. QA needs a device Player log and stage 1 / stage 4 repro before code correction is accepted.

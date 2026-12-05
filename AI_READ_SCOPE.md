# AI_READ_SCOPE — Complete Technical Blueprint & Codebase Map (`v2.3.0`)

**Project:** `ProjectTotNghiep` — **The Spike Cross Remastered** | **Version:** `2.3.0` | **Last Updated:** `2026-11-25`

> **READING POLICY (`Mode A` vs. `Mode B`):**
> - **Mode A (New Session Onboarding / Architecture Study):** Read this entire document in **1 single `read_file` call** alongside the canonical `.md` suite listed in [AI_START_HERE.md](file:///y:/Learn/ProjectTotNghiep/AI_START_HERE.md). Do **NOT** crawl `core-os-lib/Source/**`, `presentation layer/**`, or `report/report_*.md` during onboarding.
> - **Mode B (Department Task Execution per `AGENTS.md`):** `Main Orchestrator` reads **ONLY** `AGENTS.md` + `docs/AgentPackets/pkt_manifest.json`; SubAgents read **ONLY** their own `docs/AgentPackets/<agent>/AGENT_DOC.md` + assigned source files.

---

## Contents Index

- `§1. Project Context, Benchmark & 3-Person Team Topology`
- `§2. Complete C-ABI Byte Map (Pack = 4: 36B / 156B / 4772B & Exports)`
- `§3. Complete C++ Source Directory, Pipeline & Formula Map (core-os-lib/Source/)`
- `§4. Intentional Design Choices & Conscious Phase-1 Tech Debt (DO NOT MISDIAGNOSE)`
- `§5. Complete Unity Lightweight ECS / SoA Data-Table & Micro-Consumer Map`
- `§6. Task-to-Source Navigation & Log-Only QA Suites`
- `§7. Strict Ignore-By-Default Exclusions & Deleted Legacy Ghost Paths`

---

## 1. Project Context, Benchmark & 3-Person Team Topology

### 1.1 Engine-Independent Simulation Runtime + Cross-Platform Unity 6 Client
- **Core Architecture:** Deterministic fixed-tick (`60 Hz`, `dt = 1/60s`) C++20 ECS Volleyball Simulation Runtime (`core-os-lib/Source/`) driving a pure presentation & input-forwarding client in **Unity 6 (`6000.5.8f1` URP)** (`presentation layer/TheSpike/My project/`).
- **Unidirectional Authority Invariant:**
  ```text
  UI / Keyboard / AI -> NativeSimInput (36B) -> CharacterIntent -> C++ ECS Systems -> Authoritative Components/State -> NativeSimData (4772B) -> SimulationDataTable -> Unity Micro-Consumers
  ```
- **Verified Headless Performance Benchmark:**
  - Simulates **`10,000` concurrent matches for `5s` at `200+ ticks/s` (`> 2,000,000` simulation steps/sec)** in **`~400 MB RAM`** and **`~20% CPU`** with zero rendering dependencies (`SimMath::Vec2` / `SimMath::Size` under `SIM_BUILD_DLL`).
- **Cross-Platform Production Binaries:**
  - **Windows `x86_64`:** `SpikeCrossCore.dll` -> `presentation layer/TheSpike/My project/Assets/Plugins/x86_64/SpikeCrossCore.dll` (dynamically hot-reloaded in Editor via shadow-copying to `Temp/SpikeNativeHotReload/`).
  - **Android `arm64-v8a`:** `libSpikeCrossCore.so` -> `presentation layer/TheSpike/My project/Assets/Plugins/Android/libs/arm64-v8a/libSpikeCrossCore.so` (packaged inside Android `.apk` running at deterministic `60 FPS` for Store release).
  - **Ecosystem Boundaries:** 3-level AI opponent model injecting `CharacterIntent` + Firebase client telemetry boundary.
- **Active Gameplay Scope:** 1v1 rally on `ChunkConfig::DEFAULT_MATCH = 0` exporting 4 active entities (`0 = PLAYER`, `3 = OPPONENT_1`, `7 = BALL`, `6 = NET`) while keeping 6 character slots (`0..5`) pre-allocated in ECS pools.

### 1.2 Fault-Tolerant 3-Person Team Topology
| Track | Owner / Module | Boundary Contract | Fault-Tolerance Guarantee |
|---|---|---|---|
| **1. Core + Client** | **Project Owner** (`core-os-lib/Source/` + `Unity/.../Assets/`) | C++20 ECS Core + `36B/156B/4772B` C-ABI + Unity 6 Client | **100% standalone shippable** on Windows & Android (with built-in C++ `AIInputSystem`) even if Server or ML-AI tracks are delayed. |
| **2. Server** | Multiplayer Track | `Client Input -> Frame Queue -> C++ Sim -> Snapshot Queue -> Client` | Thin authoritative network transport wrapping the exact same headless C++ runtime (`core-os-lib/README.md §10–§11`). |
| **3. AI** | ML / Policy Track (`AI/`) | `Observation / Rally CSV -> 3-Level Policy -> CharacterIntent` | Plugs into the exact same `CharacterIntent` boundary (`core-os-lib/README.md §15–§16`); never mutates ECS state directly. |

---

## 2. Complete C-ABI Byte Map (`#pragma pack(4)` / `Pack = 4`)

Enforced at compile time by 11 `static_assert` locks in `core-os-lib/Source/Simulation/SimulationApi.h` and at runtime startup by `NativeAbiLayout.Validate()` in `SpikeNativeBridge.cs`.

### 2.1 `Input` / `NativeSimInput` — **`36 Bytes`**
| Byte Offset | C++ / C# Field | Type | Contract & Button ID Mapping |
|---|---|---|---|
| `+0..+3` | `buttonCount` | `uint32` | Number of active button IDs in `buttonIds` (`0..8`). |
| `+4..+35` | `buttonIds[8]` (`btn0..btn7`) | `uint32[8]` | Configured IDs `1..8` from `Assets/StreamingAssets/button_mapping.json`: `1=left`, `2=right`, `3=bump`, `4=serve`, `5=jump_only`, `6=spikelight`, `7=spikemedium`, `8=spikestrong`, plus `9=JumpSpike` (context-sensitive airborne upgrade). |

### 2.2 `SimEntityData` / `NativeSimEntity` — **`156 Bytes`**
| Byte Offset | Field | Size | Semantics & Overloaded Per-Entity Slots |
|---|---|---|---|
| `+0..+3` | `entityId` | `4B` (`uint32`) | `0 = PLAYER`, `3 = OPPONENT_1`, `7 = BALL`, `6 = NET`. |
| `+4..+35` | `roleName[32]` | `32B` (`char[32]`) | Fixed ASCII role (`"PLAYER"`, `"OPPONENT_1"`, `"BALL"`, `"NET"`). |
| `+36..+39` | `team` | `4B` (`int32`) | `0 = LEFT`, `1 = RIGHT`, `2 = NONE`. |
| `+40..+41` | `isGrounded` | `2B` (`int16`) | `1` when `pos.y <= MIN_Y (265.0f)`, else `0`. |
| `+42..+43` | `airborneState` | `2B` (`int16`) | Airborne phase (`0=Grounded`, ascending/descending indicator). |
| `+44..+47` | `facingDirection` | `4B` (`int32`) | `+1` right, `-1` left. |
| `+48..+79` | `flags` (`SimComponentFlags`) | `32B` (`int32[8]`) | Presence flags (`hasPosition`, `hasSize`, `hasJumpFrame`, `hasActionState`, `hasCharacterIntent`, `hasVelocityIntent`, `hasBallTrajectory`, `hasBallGameplayState`). |
| `+80..+87` | `position` (`SimVec2`) | `8B` (`2x float`) | Bottom-left AABB in Sim `px` (`80 px = 1m`, floor `MIN_Y = 265.0`, net center `NET_X = 1370.0`). |
| `+88..+95` | `size` (`SimVec2`) | `8B` (`2x float`) | AABB size in Sim `px`: Player `40x160` (`0.50x2.00m`), Opponent `40x120` (`0.50x1.50m`), Ball `28.8x28.8` (`0.36x0.36m`), Net `8x224` (`0.10x2.80m` @ `(1366, 265)`). |
| `+96..+99` | `jumpFrame` | `4B` (`int32`) | Remaining upward jump frames (`jumpUpFramePool`). |
| `+100..+107` | `actionState` | `8B` (`int32 + float`) | On Characters: `{ status, remainTimeMs }`. **On `ENTITY_BALL (7)`: `actionState.actionState` carries `BallGamePlayState.lastAct` (`ActionState`)!** |
| `+108..+115` | `characterIntent` | `8B` (`float + int32`) | On Characters: `{ moveX, finalIntent }` (`PrepareAttackServe = 13`, `LaunchAttackServe = 14`). **On `ENTITY_BALL (7)`: `characterIntent.finalIntent` carries `shouldZoomInCamera` (`0` or `1`)!** |
| `+116..+123` | `velocityIntent` | `8B` (`2x float`) | `{ vx, vy }` (`vy = -9.81` when airborne). |
| `+124..+143` | **`20B` Union (`ballTrajectory` \| `characterPresentation`)** | `20B` | **On `BALL` (`hasBallTrajectory != 0`):** `SimBallTrajectoryData { int32 type, float speed, float a, float b, float c }`.<br>**On Characters (`hasBallTrajectory == 0`):** `SimCharacterPresentationData { +124 int32 animId (SimAnimId), +128 int32 cooldownAction, +132 float cooldownRemainMs, +136 float cooldownDurationMs, +140 int32 reserved }`.<br>`SimAnimId`: `None=0, Idle=10, Move=20, JumpUp=30, Fall=31, Spike=40, Bump=50, SpikeLight=60, SpikeMedium=70, SpikeStrong=80, Serve=90`. |
| `+144..+155` | `ballGameplayState` | `12B` | `{ +144 float landingX, +148 int32 stateFrame (0=Reset, -1=Alive, >0=PostPointBounce), +152 int32 collisionState }`. |

### 2.3 `data` / `NativeSimData` — **`4772 Bytes`**
| Byte Offset | Field | Size | Description |
|---|---|---|---|
| `+0..+3` | `status` | `4B` (`int32`) | `0` = valid snapshot. |
| `+4..+11` | `tick` | `8B` (`uint64`) | Authoritative executed simulation tick counter. |
| `+12..+15` | `entityCount` | `4B` (`int32`) | Always `4` in 1v1 mode. |
| `+16..+639` | `entities[4]` | `624B` (`4 x 156B`) | Fixed slot order: `[0]=PLAYER (0)`, `[1]=OPPONENT_1 (3)`, `[2]=BALL (7)`, `[3]=NET (6)`. |
| `+640..+667` | `matchState` | `28B` | `{ leftScore, rightScore, servingTeam, leftServingEntity, rightServingEntity, finished, matchWinner }`. |
| `+668..+675` | `rallyState` | `8B` | `+668 uint32 lastTouch` (`8=NONE`), `+672 uint8 touchCount`, **`+673 uint8 slowMoFramesRemaining`**, **`+674 uint16 spikeContactHeight`** (Sim `px` quantized / paired with `Sim_GetLastSpikeContactHeight()`). |
| `+676..+4771` | `formattedJson[4096]` | `4096B` | Embedded diagnostic text buffer (`676 + 4096 = 4772B`). |

### 2.4 Exported C-ABI Functions (`SimulationApi.h` & `SpikeNativeApi.h`)
- **Primary 60 Hz Unity Loop:** `Sim_Initialize(configJsonPath)`, `Sim_CheckAndResetMatch()` (auto-resets at `15` pts in Unity), `Get_data(Input)` (maps buttons -> `SetInput` -> `Update(1/60)` -> returns `4772B` `data`), `Sim_Reset()`, `Sim_Shutdown()`.
- **Live RAM & Stat Tuning:** `Sim_GetCharacterStats`, `Sim_SetCharacterStats`, `Sim_ResetCharacterStats`, **`Sim_GetAttackServeConfigPtr()`** (returns live RAM pointer `&SystemConfig::g_attackServeConfig` to `24B` `SimAttackServeConfig { baseA, maxA, baseC, maxC, totalStep, tossV0 }`), `Sim_GetSlowMoFramesRemaining()`, `Sim_GetLastSpikeContactHeight()`, `Sim_SeedRandom(seed)`.
- **API v2 Full-World JSON & Schema (`THE_SPIKE_NATIVE_API.md`):** `Sim_GetApiVersion()`, `Sim_GetSnapshotSchemaVersion()`, `Sim_GetSnapshotJson(...)`, `Sim_GetSchemaJson(...)`, `Sim_GetLastError(...)`, `Sim_SetDiagnostics(...)`, `Sim_RequestDiagnosticSnapshot(...)`, `Sim_SetLegacyLogEnabled(...)`.

---

## 3. Complete C++ Source Directory, Pipeline & Formula Map (`core-os-lib/Source/`)

### 3.1 Directory & Module Inventory
- **`Config/` & `Constants/` & `SimMath/`:**
  - `Config/System/SystemConf.h`: **Single source of truth for all C++ gameplay constants** (`PIXELS_PER_METER = 80.0f`, `MIN_Y = 265.0f`, `TICK_RATE = 60.0f`, `JUMP_UP_TIME = 0.45f`, `MIN_SPIKE_HEIGHT_RATIO = 0.80f`, `SLOW_MO_*`, `BOUNCE_*`, `SimAttackServeConfig` & `NormalizeAttackServeA`, `ShouldZoomInCameraForBallAction`).
  - `Config/ECS/ChunkConfig.h`: `DEFAULT_MATCH = 0`, `CHARACTER_PER_MATCH = 6`, `MAX_MATCH = 300`.
  - `Config/Match/MatchEntityConfig.h`, `MatchObjectConfig.h` (`BallSize = 28.8x28.8 px` [`0.36m`], `NETPOSITION = (1366, 265)`, `NETSIZE = (8, 224)`, `NET_X = 1370`, `LEFT_9M = 650`, `RIGHT_9M = 2090`), `MatchRuleConfig.h` (`SCORE_TO_WIN = 15`, `MAX_TOUCH_PER_TEAM = 3`, `ENABLE_BOT = true`), `TrajectoryConfig.h`, `TrajectoryData.h`.
  - `Constants/BallGameplayConstants.h`: `Alive = -1`, `Reset = 0`, `FrameFlyUntilReset` (`stateFrame > 0` post-point bounce window), `DECREASE_C_*`.
  - `SimMath/Vec2.h`, `Size.h`, `AxmolInterop.h`: Engine-independent math types compiled when `SIM_BUILD_DLL` is defined.
- **`ECSCore/` & `Gameplay/` & `Input/`:**
  - `ECSCore/ComponentPools/ComponentPool.h`: Sparse-set pool (`sparse[10000]` + packed `denseEntities` / `denseComponents`).
  - `ECSCore/ComponentStorage/ComponentStorage.h/.cpp`: Owns all **9 authoritative pools** (`characterPositionPool`, `characterSizePool`, `ballPositionPool`, `jumpUpFramePool`, `ballTrajectoryPool`, `characterActionStatePool`, `ballGameplayStatePool`, `matchStatePool`, `rallyStatePool`) plus runtime slow-mo/contact/camera fields and character stats (`PLAYER` init `300/80/300/300`, `OPPONENT_1` init `20/85/85/90`).
  - `ECSCore/IntentStorage/IntentStorage.h`: Per-tick transient pools (`characterIntentPool`, `velocityIntentPool`, `ballIntentPool`).
  - `ECSCore/States/ActionState.h` & `Gameplay/FinalIntent.h`: `ActionState` (`0..9` + dynamic cooldown ratios) and `FinalIntent` (`0..11` + `PrepareAttackServe = 13`, `LaunchAttackServe = 14`).
  - `Input/InputMapping.h/.cpp`: Loads nested (`core-os-lib/Source/Data/InputMapping.json`) or flat (`StreamingAssets/button_mapping.json`) action bindings. *(Warning: `Initialize(nullptr)` falls back to `SimulationDllTest/button_mapping.json` which only maps 4 buttons; always pass the 8-button `StreamingAssets/button_mapping.json` path for P02+).*
- **`System/` & `Utils/` (Active 16-Step `SimulationRuntime::Update` Pipeline):**
  - **Step `0` & `0b` (`SimulationRuntime.cpp`):** Step `0` freezes at `SCORE_TO_WIN = 15`; Step `0b` gates **Full-World `1/6` Slow-Motion** (`(remaining % 6) != 0` returns early, freezing the entire world on 5 of 6 ticks; `30 frames = 500ms` triggered in `TryApplyTrajectory` ONLY when `Spike` hits `withinRange == true` while `stateFrame == -1`, and cleared immediately to `0` on floor impact).
  - **Steps `1–6`:** `IntentStorage::clear` -> `FramePreparationSystem` (formation at post-point start; attach ball & init base Attack Serve parabola on `stateFrame == 0`) -> `PlayerInputSystem` (grounded vs airborne `>= 80%` jump-height gate + 2-phase Hold-`Bump` `PrepareAttackServe` / Release-`Bump` `LaunchAttackServe` outside cooldown block) -> `AIInputSystem` (`OPPONENT_1`) -> `UpdateCharacterActionStateSystem` (`remainTime -= dt*1000`) -> `JumpStartSystem`.
  - **Steps `7–10`:** `GetPositionData` (`cache[8]`) -> `UpdateTrajectoryFromIntent` (`TrajectoryUpdate.cpp` + `TrajectoryMath.cpp` + `RallyStateUtils.cpp`: `speed = finalV0 * 0.04f`, `NaN`-safe `CalculateC` before `y` clamp, `ballRadius` subtracted in `DetectPlayerBall`, 3-step dynamic cooldown `jumpTime = baseTime*(jump/baseJump) -> cooldownMs -> remainTime`, `Bump` cooldown on ball-contact only, `Serve` `0ms` cooldown, `CancelJumpAscentOnStrike`) -> `UpdateTrajectoryByCollision` (`AABB.h` net collision) -> `VelocityIntentSystem` (`vy = -9.81`).
  - **Steps `11–16` (`ApplyIntentToComponent.h` & `GameRuleEvaluationSystem.cpp`):** `ApplyJumpFrames` -> `ApplyHorizontalMovement` (includes **9m Airborne Jump-Serve Rule**: while `stateFrame == Alive && touchCount == 0`, server may jump past `LEFT_9M = 650` in mid-air to spike, setting `touchCount = 1`, else landing with `touchCount == 0` clamps `x` back to `650`) -> `ApplyVerticalVelocity` -> `ApplyBallTrajectory` (**Swept `[enterX, exitX]` Net Clamp** + **2-Stage Parabolic Ground Bounce** [`impactSpeed > k=48`: `c` rises via `(impactSpeed/k)*120`, `speed *= 0.55`; `impactSpeed <= k`: `c` & `speed` decay by `0.55` until rolling] + **Zero-Lag Reset** at `stateFrame == 0`) -> `GameRuleEvaluationSystem` (awards point, preserves `lastAct` during `stateFrame > 0` bounce, clears slow-mo) -> `_frameNumber++`.
- **`Simulation/` (ABI, Diagnostics & 5 C++ Test Executables in `core-os-lib/Source/Simulation/CMakeLists.txt`):**
  - `SimulationRuntime.*`, `SimulationApi.*`, `SpikeNativeApi.*`, `Diagnostics/SimDiagnostics.*`, `SimSchema.h`, `SimSnapshotJson.*`.
  - Test targets: `P02InputContractTest` (`455+` assertions incl. net corner traps, Attack Serve, `SimAnimId`), `SimulationArchTest`, `SimulationNativeTest`, `SimSnapshotCoverageTest` (`67/67` checkpoints, compile-time field-count `static_assert`s), `SimDiagRunner`, plus `.NET` `Tools/UnityDecoderHarness`.

---

## 4. Intentional Design Choices & Conscious Phase-1 Tech Debt (DO NOT MISDIAGNOSE)

Future AI sessions **must NEVER misreport** the following intentional architectural choices as bugs or refactor them unprompted (`core-os-lib/README.md §2, §18, §20`):

1. **`1-to-1` Character Archetype Pool Alignment (`ballPositionPool` Separate from `characterPositionPool`):**
   - `ComponentStorage` deliberately separates `ballPositionPool` (`key 7`) from `characterPositionPool` (`keys 0..5`) so all per-character pools (`characterPositionPool`, `characterSizePool`, `jumpUpFramePool`, `characterActionStatePool`) share identical `0..5` dense archetype indices.
2. **Pre-Built 3v3 & Future-Phase Scaffolding:**
   - Idle entities `1, 2` (`TEAMMATE_1/2`) and `4, 5` (`OPPONENT_2/3`), active side-out rotation (`0->1->2->0` & `3->4->5->3`), `MAX_TOUCH_PER_CHARACTER` / `ENABLE_DOUBLE_TOUCH`, `Feint/Block/Slide` enums, `Player2InputSystem` (Axmol 2P keyboard), `BallIntent`, `TrajectoryBoost`, and `DEFAULT_MATCH = 0` match-keyed pools are intentional hooks for Phase 2–4.
3. **Intentional `Bot.atk = 20` Low-Speed Float Trajectory (`OPPONENT_1` `AttackPower = 20.0f` vs `PLAYER` `300.0f`):**
   - Deliberately set by the Owner so the Bot floats high, slow balls over the net for immediate in-game `Spike` testing without building artificial ball-launcher scaffolding. **Keep `Bot.atk = 20` 100% untouched unless the Owner asks to change it.**
4. **Single-Commit `Apply` Phase Ordering & Swept Net Upper-Corner Handshake:**
   - `UpdateTrajectoryByCollision` runs *before* `ApplyBallTrajectory` by design so **ONLY** `ApplyBallTrajectory` mutates `PositionComponent`. To prevent upper-corner net deadlocks (`y ∈ [474.6, 489.0)`), `AABBHelper::GetCollisionFace` (`AABB.h`) uses minimum penetration (`overlapTop <= overlapSide`) and `ApplyIntentToComponent.h` evaluates swept `[enterX, exitX]` against `[1337.2, 1374.0]`, snapping `Top` vs `Side` contacts inside the net AABB (`±0.05 px`) so `UpdateTrajectoryByCollision` is guaranteed to see `CheckAABB == true` on the very next tick.
5. **Rally-Scoped Data Isolation & Fail-Fast Rollback Debugging (`report/TEMP_DEBUG_RESTORE_JOURNAL.md`):**
   - `std::rand()` during `stateFrame > 0` occurs in post-point dead time and `AIInputSystem` is a baseline `CharacterIntent` producer; replay runners and ML datasets slice strictly by Rally (`stateFrame -> 0`) at the data layer rather than mutating C++ core code.
   - If temporary C++ debug instrumentation (e.g., `ballPos.csv`) is ever authorized by an Owner `ALLOW` token to isolate a rally bug, log every touch in `report/TEMP_DEBUG_RESTORE_JOURNAL.md`, convert the isolated rally into a permanent unit test in `P02InputContractTest.cpp`, and **100% revert** all temporary DLL file I/O before closing the task.
6. **Sprite Transparent Padding vs. C++ Hitbox Ratio (`Knight-Idle-Sheet.png`):**
   - C++ hitboxes (`2.00m` player vs `0.36m` ball = `18.9%`) match reference proportions, whereas the `64x64` Knight sprite has `45.3%` transparent vertical padding (`35/64 px` visible body = `1.094m` visible height). Account for sprite padding before proposing hitbox changes.
7. **Deferred Phase-1 Tech Debt (Do NOT Refactor Until Phase 2 Multi-Chunk / Final AI Training):**
   - `TestTrajectory` `AttackPower` process singleton (`TrajectoryTestConfig.h`), right-court angle mirroring in `DetectPlayerBall`, `Set` `(a=-8, v0=3)` placeholder values, linear `-9.81 px/tick` fall velocity, `MIN_X_RIGHT` / bottom-left ball anchor asymmetry, missing `&` on `IntentStorage::GetVelocityIntentPool()`, and uncompiled legacy `StateStorage` / `Storage` / `SimulationApiTest.cpp`.

---

## 5. Complete Unity Lightweight ECS / SoA Data-Table & Micro-Consumer Map (`presentation layer/TheSpike/My project/Assets/`)

Active Scene: `Assets/Resources/New Scene.unity` | Packages: `com.unity.render-pipelines.universal@17.6.0`, `com.unity.cinemachine@3.1.6`, `com.unity.inputsystem@1.20.0`, `com.unity.ugui@2.5.0`.

### 5.1 Deterministic `[DefaultExecutionOrder]` Pipeline
| Order | Script (`Assets/...`) | Single Responsibility & Active Contracts |
|---|---|---|
| **`[-100]`** | `Scripts/Simulation/SpikeSimulationManager.cs` | Native init (`showPreMatchStartScreen = false`, `matchStarted = true` immediate `60 Hz` `FixedUpdate`), `StepOnce()` (`Sim_CheckAndResetMatch` + `Get_data`), commits `SimulationDataTable` (`OnSnapshotCommitted` + `SyncToCharacterStateTable`), **Two-Layer Pause** (`Time.timeScale = 0f` when `isPaused \|\| UIButtonInputTest.IsLayoutEditMode`), scoreboard `OnGUI`, and **Top-Left `INPUT TRACE` HUD + `[INPUT_TRACE] tick=...` Console Log** (`PRESSED` vs in-place coalesced `HOLD`, `0 B` idle GC). |
| **`[-50]`** | `Presentation/Character/CharacterAnimationBinder.cs`<br>`Scripts/Simulation/CourtLineRenderer.cs` | **Binder:** Strictly `anim`-blindness compliant — reads **ONLY** `GetEntityAnim(id)`, `TryGetEntityCooldown(id)`, and `SlowMoFramesRemaining` (`Animator.speed = 1/6` in slow-mo, `0` on pause/5-of-6 frozen ticks).<br>**CourtLineRenderer:** `5440x2720` `ArenaBackground` (`Sort=-300`), 3 floor quads, 10 2.5D trapezoid `LineRenderer`s (`perspectiveTaper = 0.065f`). |
| **`[0]`** | `Presentation/State/CharacterDirectionConsumer.cs`<br>`Scripts/Simulation/NetView.cs` | Updates `SpriteRenderer.flipX` from `CharacterStateTable` (wired by `CharacterAnimationController.Awake()`); `NetView` renders `ENTITY_NET (6)` + `FrontBluePost`. |
| **`[100]`** | `Scripts/Simulation/SimulationEntityReader.cs` | **SOLE authorized writer of `Transform.position` & `Transform.localScale`** (`80 px = 1m`). Runs Two-Phase sync (`OnSnapshotCommitted` in `FixedUpdate` + `LateUpdate` sprite foot-anchor alignment). Wraps Unity feedback/path refs in `#if UNITY_5_3_OR_NEWER` for standalone `UnityDecoderHarness`. |
| **`[110]`** | `Scripts/Simulation/BallShadowView.cs` | Projects ground shadow under `ENTITY_BALL (7)` along `MIN_Y`. |
| **`[200]`** | `Scripts/Camera/CameraFollow.cs` | **1. Cinemachine `3.1.6` Dual-VCam:** `CM_CourtVCam` (`Priority=10, 4.95m`) <-> `CM_BallZoomVCam` (`Priority=20` for `0.40s` slow-mo spike zoom, `3.10m`, immediately reset to `Priority=5` on ground hit `stateFrame > 0`).<br>**2. `Ball.lastAct` Prep Zoom:** Smoothly zooms `-20%` (`0.80x = 3.96m`) on `Reset`, `LaunchAttackServe`, `Bump`, `Set` and returns to `1.00x` (`4.95m`) on `Serve`, `Spike*` (preserving `lastAct` zoom across `stateFrame > 0` post-ground bounces until `stateFrame == 0`).<br>**3. High-Speed Spike Smoothing:** `0.16s` spiker follow-through hold + `0.32s` cubic S-curve pan (`11.5 m/s` cap). |
| **`[32000]`** | `Scripts/Feedback/BallFeedbackPresenter.cs` | **1. Sim-Unit Ribbon Trail:** `[SerializeField]` in C++ Sim units (`trailBaseWidth=6.40 px`, `trailBaseSpeed=160 v0`, `trailSpeedMultiplier=1.0`, `minimumTrailSpeed=0.50`), rectangular corners (`numCap/Corner=0`), `PausedTrailLifetimeExtension=3600s`, active across `stateFrame != 0`.<br>**2. 48-Dot Attack Serve Preview + Live C++ RAM Tuning:** Sibling `P04_AttackServeTrajectoryRoot`, white-with-black-outline dots sampled via 129-point 2D arc-length sampler (`2.4 dots/s` apex flow), live Inspector sync with `Sim_GetAttackServeConfigPtr()`.<br>**3. Ground Impact & Tilt:** 100% spawn of 3x 3-wave sinusoidal sonic rings (`P04_GroundSonicWave_0..2`, `0.66m..9.75m`) + `15%` (`13.5°`) Z-tilt on camera & scene objects (excluding `ENTITY_BALL`).<br>**4. Spike HUD & 8-Ch Polyphonic Audio:** Side-by-side `km/h` + `m` contact-height HUD (`0%->80%->100%` rise/scale) + 8-channel non-interrupting `sfxPolyphonicPool` (`BoomJump.wav` `1.5s + 0.5s` raised-cosine decay) + Arena BGM. |

### 5.2 Native Bridge, Input Controls & Dormant Script Audit
- **Shadow-Copy Native DLL Hot-Reload (`Assets/Scripts/Native/SpikeNativeBridge.cs`):** Replaces static `[DllImport]` on Windows Editor with `LoadLibrary` / `GetProcAddress` / `FreeLibrary` over `Temp/SpikeNativeHotReload/SpikeCrossCore_hot_<ticks>_<seq>.dll` whenever `Assets/Plugins/x86_64/SpikeCrossCore.dll` changes on disk (paired with NTFS `Move-Item SpikeCrossCore.dll SpikeCrossCore.dll.locked_old -Force` deploy rule; guarded by `#if UNITY_5_3_OR_NEWER` for `UnityDecoderHarness`).
- **Input Adapter, Action Buttons & HUD Editors (`SpikeInputAdapter.cs`, `UIButtonTest.cs`, `P02ActionButtonBootstrap.cs`, `ActionButtonLayoutController.cs`):**
  - `"Bump"` (`UiBump = 2` -> native `3`, continuous hold/release enabled for 2-phase Attack Serve).
  - `"Spike Medium"` default `DedicatedSpike` button: quick tap fires selected strength; hold (`>= 0.22s/0.25s`) + radial drag **switches active mode** (`SpikeLight` / `SpikeMedium` / `SpikeStrong`) on release without firing a premature spike; direct taps on `Action_5..Action_7` also pulse native IDs `6..8`.
  - Context-sensitive `UiJump` (`Jump=5` grounded -> `JumpSpike=9` airborne), C++-driven `Radial360` cooldown overlays (`Serve` = `0ms`, `Bump` = ball-contact only, `Spike*` = dynamic C++ cooldown), `2 BTN <-> Capsule Slider` (`55%..260%` scalable in `⚙ CUSTOM UI`), `⚡ RAM STATS` (`Sim_SetCharacterStats`), and zero-alloc `InputTraceItem[10]` (`Pressed` vs `Hold`).
- **Dormant / Bypassed Scene Scripts (Do NOT Activate Dual Writers):**
  - `Assets/GameInput/UIInputHandler.cs`: Attached on `UIHandler` with `useAuthoritativeSimulation = true` (immediately returns; all `Debug.Log`s commented out — never set `false`).
  - `Assets/Bootstrap/PresentationBootstrap.cs` & `SimulationStateAdapter.cs`: Dormant; `SimulationDataTable.SyncToCharacterStateTable` is the sole writer to `CharacterStateTable`.
  - `CharacterAnimationEndHandler.cs`, `UIInputTable.cs`, `SimplePlayerMovement.cs`, `BallFlyDemo.cs`, `InitObject.cs`, `NetworkClient.cs`: Unattached legacy prototypes.

---

## 6. Task-to-Source Navigation & Log-Only QA Suites

| Task Domain | Authoritative Files (`spike_*` Owner) | Verification Suite (`0 FAIL` Gate) |
|---|---|---|
| **C++ Trajectory, Net Collision, Bounce, Slow-Mo, Attack Serve, Jump/Cooldown** | `core-os-lib/Source/Config/System/SystemConf.h`, `MatchObjectConfig.h`, `System/PlayerInputSystem.cpp`, `System/Trajectory/UpdateTrajectoryFromIntent.cpp`, `TrajectoryUpdate.cpp`, `TrajectoryMath.cpp`, `UpdateTrajectoryByCollision.cpp`, `Utils/AABB.h`, `Utils/ApplyIntentToComponent.h`, `Simulation/SimulationApi.*`, `SimulationRuntime.*` (`spike_cpp_guardian` — requires Owner `ALLOW` to edit) | `P02InputContractTest.exe` (`455+` checks), `SimulationArchTest.exe`, `SimulationNativeTest.exe`, `SimSnapshotCoverageTest.exe` (`67/67`), `SimDiagRunner.exe` |
| **ABI Marshalling, Hot-Reload, `SimulationDataTable`, Transforms, Input & UI Layout** | `Assets/Scripts/Native/SpikeNativeBridge.cs`, `Assets/Table/SimulationDataTable.cs`, `Assets/Scripts/Simulation/SimulationEntityReader.cs`, `SpikeInputAdapter.cs`, `P02ActionButtonBootstrap.cs`, `ActionButtonLayoutController.cs`, `Assets/GameInput/UIButtonTest.cs` (`spike_contract_engineer`) | `UnityDecoderHarness` (`19/19` sections, `5/5` tests), Unity Menu `"Spike/Run P02 Input Acceptance Tests"` |
| **Animator, Court/Net, Cinemachine Dual-VCam, `lastAct` Zoom, Pause & `[INPUT_TRACE]` HUD** | `Assets/Presentation/Character/CharacterAnimationBinder.cs`, `Assets/Scripts/Camera/CameraFollow.cs`, `Assets/Scripts/Simulation/SpikeSimulationManager.cs`, `CourtLineRenderer.cs`, `NetView.cs`, `Assets/Resources/Knight/KnightAnim.controller` (`spike_presentation_a`) | Unity Menu `"Spike/Run P03 Animation and Camera Acceptance Tests"` |
| **Sim-Unit Ribbon Trail, 48-Dot Attack Serve Preview + RAM Tuning, Sonic Waves, Tilt, Spike HUD & Polyphonic Audio** | `Assets/Scripts/Feedback/BallFeedbackPresenter.cs`, `Assets/Scripts/Simulation/BallShadowView.cs` (`spike_presentation_b`) | Unity Menu `"Spike/Run P04 Ball Feedback Acceptance Tests"` |

---

## 7. Strict Ignore-By-Default Exclusions & Deleted Legacy Ghost Paths

1. **Never Crawl or Search By Default:**
   - **Unity Caches & Artifacts:** `presentation layer/TheSpike/My project/Library/**`, `Temp/**`, `Logs/**`, `Obj/**`, `.utmp/**`, `UserSettings/**`, `Assets/_Recovery/**`, `Builds/**`, `Release/**`, `presentation layer/TheSpike/My/**`.
   - **C++ Build Trees:** `core-os-lib/build*/**`, `core-os-lib/Source/Simulation/build*/**`, `build_win/**`, `build_android_arm64/**`, `core-os-lib/out/**`, `core-os-lib/proj.*/**`, `core-os-lib/.vs/**`.
   - **External / Archive / Thesis Folders:** `Env/**` (Axmol engine), `Pycharm/**` (~1 GB), `RapidJson/**`, `AI/.venv/**`, `Backups/**`, `AI_Install_Backups/**`, `Tài liệu/**`, root `Assets/**`, `presentation layer/TheSpike/ASSETS/**` (*Pixel Adventure 1*), `**/.git/**`.
   - **Historical Session Reports:** `report/report_*.md` (80+ session logs — **skip completely during onboarding**; inspect a specific report only if explicitly investigating historical changes).
2. **Deleted Legacy Ghost Paths (Do NOT Probe — Verified Absent on Disk):**
   - `THE_SPIKE_CROSS_LIBRARY_TASKS.md`, `THE_SPIKE_CROSS_LIBRARY_FINAL_REPORT.md`, `THE_SPIKE_BUILD_AND_INTEGRATION.md`, `P04_BALL_FEEDBACK_HANDOFF.md`, and the old `scratch/**` Unity project clones no longer exist on disk (even if listed in stale IDE recent-tab metadata).

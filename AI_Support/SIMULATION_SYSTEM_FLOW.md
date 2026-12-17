# SIMULATION_SYSTEM_FLOW — The Spike C++ Simulation (`v2.3.0`, Code-Grounded)

**Version:** `2.3.0` | **Last Updated:** `2026-11-25` | **Source Root:** `core-os-lib/Source`
**Companion Blueprints:** [AI_START_HERE.md](file:///y:/Learn/ProjectTotNghiep/AI_START_HERE.md) | [core-os-lib/README.md](file:///y:/Learn/ProjectTotNghiep/core-os-lib/README.md) | [AI_READ_SCOPE.md](file:///y:/Learn/ProjectTotNghiep/AI_READ_SCOPE.md)

---

## 1. Runtimes & Entrypoints Driving the Simulation

| Entrypoint / Runtime | File | Used By | Active Contract (`v2.3.0`) |
|---|---|---|---|
| **`Get_data(Input)` C-ABI** | [SimulationApi.cpp](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.cpp) | **Primary 60 Hz Unity Client** (`SpikeCrossCore.dll` / `libSpikeCrossCore.so`), `P02InputContractTest`, `SimulationArchTest` | **ACTIVE primary Unity C-ABI entrypoint** (compiled in `core-os-lib/Source/Simulation/CMakeLists.txt`). Translates `36B` `Input` button IDs (`1..8` + `9=JumpSpike`) via `InputMapping` -> `SetInput` -> `SimulationRuntime::Update(1/60)` -> packs `4772B` `data` (`4x 156B` entities `{0,3,7,6}`, `20B` Trajectory\|CharPresentation union, `slowMo@673`, `spikeContactHeight@674`). Also exports `Sim_GetAttackServeConfigPtr()` and `Sim_Get/Set/ResetCharacterStats`. |
| **`SimulationRuntime` + `SpikeNativeApi`** | [SimulationRuntime.cpp](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationRuntime.cpp) & [SpikeNativeApi.cpp](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SpikeNativeApi.cpp) | `Get_data`, `Sim_CheckAndResetMatch`, `SimDiagRunner`, `SimSnapshotCoverageTest`, `UnityDecoderHarness` | Headless singleton coordinator owning `ComponentStorage`, `IntentStorage`, `CharacterStatStorage`, lifecycle (`Sim_Initialize`, `Sim_Reset`, `Sim_Shutdown`), and API v2 JSON snapshots (`Sim_GetSnapshotJson`). |
| **`MainScene` (Axmol)** | [MainScene.cpp](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/System/MainScene.cpp) | Standalone C++ Axmol desktop app (`MyGame`) | Rapid desktop visual/CSV harness (`GenerateIntent`, `TestTrajectorySystem`, `RectSystem`). |

Both live runtimes own one `ComponentStorage`, one `IntentStorage`, and one `CharacterStatStorage`. (`StateStorage` and `Storage` in `ECSCore/` are uncompiled legacy classes — all state pools live directly in `ComponentStorage`).

---

## 2. Lifecycle & Hot-Reload Sync

```mermaid
flowchart TD
  A["Sim_Initialize(button_mapping.json)"] --> B["InputMapping::LoadFromFile (8 buttons)"]
  B --> C["ComponentStorage::InitComponent -> InitState (PLAYER=300, BOT_ATK=20)"]
  C --> D["IntentStorage::clear"]
  D --> E["Construct ECS Systems"]
  E --> F{"Per 60 Hz Tick: Sim_CheckAndResetMatch + Get_data(Input)"}
  F --> F
  F --> G["Sim_Reset: storage.Reset + InitComponent, intents clear, TestTrajectory::Reset, tick=0"]
  G --> F
  F --> H["Sim_Shutdown: systems destroyed, storage.Reset, intents clear"]
```

- `Initialize` is idempotent (`_initialized` guard). Passing `nullptr` falls back to `SimulationDllTest/button_mapping.json` (4 buttons only); Unity and P02+ tests pass the 8-button `StreamingAssets/button_mapping.json`.
- Live tuning pointers (`Sim_GetAttackServeConfigPtr() -> &SystemConfig::g_attackServeConfig`) and character stat overrides (`Sim_SetCharacterStats`) take effect immediately in C++ RAM and are re-applied by `SpikeNativeBridge` across shadow-copy DLL hot-reloads.

---

## 3. Exact Per-Tick Execution Order (`SimulationRuntime::Update(float dt)`)

Fixed tick rate: `SystemConfig::TICK_RATE = 60.0f` (`dt = 1/60s`). Positions integrate deterministically in Sim `px/tick` (`80 px = 1m`, `MIN_Y = 265.0`, `NET_X = 1370.0`); `dt * 1000.0f` (`16.667 ms`) drives action cooldowns.

| Step | System / Phase | Source File | Reads | Writes & `v2.3.0` Mechanics |
|---|---|---|---|---|
| **0** | **`VictoryCheck`** | `SimulationRuntime.cpp` | `matchStatePool[0]` | If `leftScore >= 15` or `rightScore >= 15`: sets `finished = true`, `matchWinner`, `_lastUpdateFrozenByVictory = true`, and **returns early** (`_frameNumber` does not advance). *(In Unity, `Sim_CheckAndResetMatch()` resets finished matches to `0-0` before Step 0 freezes).* |
| **0b** | **`SlowMotionFrameGate`** | `SimulationRuntime.cpp` | `_slowMoFramesRemaining` (`SLOW_MO_SPEED_DIVISOR = 6`) | **Full-World `1/6` Slow-Motion (`Way A`):** While `remaining > 0`, decrements counter; on **5 out of every 6 ticks** (`(remaining % 6) != 0`), **returns early** before Step 1, freezing all characters, ball, and timers synchronously. Cleared immediately (`TriggerSlowMotion(0)`) upon ground impact (`SLOW_MO_SCORE_CHANCE_PERCENT = 0`). |
| **1** | **`IntentStorage.clear`** | `IntentStorage.h` | – | Clears `characterIntentPool`, `ballIntentPool`, `velocityIntentPool` (`_intentsProducedByTick = tick`). |
| **2** | **`FramePreparationSystem`** | `FramePreparationSystem.cpp` | `stateFrame`, `matchStatePool[0]`, char pos/size | Start of post-point window: resets 6 characters to formation, clears `characterActionStatePool`, sets server x (`330` or `2410`). At `stateFrame == 0` (`Reset`): attaches ball to server, initializes base Attack Serve parabola `(baseA, b, baseC, speed=0)` + `landingX`, and resets `lastAct = None` (`shouldZoomInCamera = true`). |
| **3** | **`PlayerInputSystem`** | `PlayerInputSystem.cpp` | `SimInputFrame`, `InputMapping`, `remainTime`, `pos[0].y`, `jumpUpTime`, `stateFrame`, `servingTeam` | **1. Pre-Serve 2-Phase Attack Serve (outside cooldown gate):** When `stateFrame == 0 && servingTeam == LEFT`, holding `Bump` latches `g_prepareAttackServeArmed` and emits `FinalIntent::PrepareAttackServe (13)`; releasing `Bump` emits `FinalIntent::LaunchAttackServe (14)`.<br>**2. Grounded vs Airborne `80%` Gate:** Grounded (`isGrounded && remainTime <= 0`) accepts `Jump`, `Bump`, `Set`, `Serve`, `SpikeLight/Medium/Strong`. Airborne (`!isGrounded && remainTime <= 0 && jumpAscent >= 80%` of `JUMP_UP_TIME = 0.45s`) accepts `Spike` (`JumpSpike`), `Serve`, and `SpikeLight/Medium/Strong`. |
| **4** | **`AIInputSystem`** | `AIInputSystem.cpp` | `OPPONENT_1 (3)` state, ball pos/traj/`landingX`, `matchState`, `rallyState` | Baseline `CharacterIntent` producer for `OPPONENT_1` (`Serve` in Reset; moves toward `landingX` and selects attack intent in Alive). Intentional `Bot.atk = 20` produces high slow floaters for `Spike` testing. |
| **5** | **`UpdateCharacterActionStateSystem`** | `UpdateCharacterActionStateSystem.cpp` | `characterActionStatePool[0..5]` | `remainTime = max(0, remainTime - dt * 1000.0f)`; resets `status = ActionState::None` when `remainTime == 0`. |
| **6** | **`JumpStartSystem`** | `JumpStartSystem.cpp` | `characterIntentPool`, `pos.y`, jumping stat | On `FinalIntent::Jump` while grounded (`y == 265`): computes dynamic `jumpTime = BASE_JUMP_TIME_UP * (jump / BASE_JUMP_STAT)` (`JUMP_UP_TIME = 0.45s`) and initializes `jumpUpFramePool[e]`. |
| **7** | **`GetPositionData`** | `Utils/GetData.h` | `characterPositionPool`, `characterSizePool`, `ballPositionPool`, net config | Rebuilds per-tick `static ObjectData cache[8]` (`BallSize = 28.8x28.8 px`). |
| **8** | **`UpdateTrajectoryFromIntent`** | `UpdateTrajectoryFromIntent.cpp`, `TrajectoryUpdate.cpp`, `TrajectoryMath.cpp`, `RallyStateUtils.cpp` | `characterIntentPool`, `cache[8]`, `ballGameplayState`, `matchState`, `SimAttackServeConfig` | • **`PrepareAttackServe (13)`:** Normalizes `a` (`NormalizeAttackServeA`: `|a| >= 0.1f -> *0.001f`), increments `(a, c)` via `(max - base) / totalStep` up to `3x` Set spread (`-0.0008889`) & `4.30m` apex (`609 px`), keeps `speed = 0`, `stateFrame = 0`, updates `landingX`.<br>• **`LaunchAttackServe (14)`:** Sets `v0 = tossV0 (85.0 -> speed = 3.40 px/tick)`, `stateFrame = Alive (-1)`, **`touchCount = 0`**, `lastAct = Bump` (`shouldZoomInCamera = true`).<br>• **Hits (`Serve`, `Bump`, `Set`, `Spike*`):** Subtracts `ballRadius` in `DetectPlayerBall`; computes `speed = finalV0 * 0.04f` and `NaN`-safe `CalculateC` (applies `decreaseC` *before* clamping `c >= ballPos.y`); applies **3-step dynamic cooldown** (`jumpTime -> cooldownMs -> remainTime`, `Serve = 0ms`, `Bump` = `300ms` **only on ball contact**, `Spike*` = on ball contact in air + `CancelJumpAscentOnStrike`); records `spikeContactHeight`, `lastAct`, `shouldZoomInCamera`, and triggers `30`-frame slow-mo on `Spike` contact. |
| **9** | **`UpdateTrajectoryByCollision`** | `UpdateTrajectoryByCollision.cpp`, `Utils/AABB.h` | `ballTrajectoryPool`, `ballPositionPool`, `cache[6]` (Net), `cache[7]` (Ball) | **Single-Commit Ordering:** Runs *before* Step 14 (`ApplyBallTrajectory`) so only Step 14 mutates `PositionComponent`. Uses minimum-penetration face check (`AABBHelper::GetCollisionFace`: `Top` iff `overlapTop <= overlapSide`, else `Side`) to reflect `speed` / recompute bounce parabola and `landingX`. |
| **10** | **`VelocityIntentSystem`** | `VelocityIntentSystem.cpp` | `cache[0..5].pos.y` | Emits `VelocityIntent { vx = 0, vy = -9.81 }` for airborne characters (`y > 265`). |
| **11** | **`ApplyJumpFrames`** | `Utils/ApplyIntentToComponent.h` | `jumpUpFramePool` | Applies upward jump impulse and decrements remaining jump frames/time. |
| **12** | **`ApplyHorizontalMovement`** | `Utils/ApplyIntentToComponent.h` | `characterIntentPool`, `pos`, `stateFrame`, `servingTeam`, `touchCount` | Moves `pos.x` (airborne scaled) and clamps to court/serve bounds. **9m Airborne Jump-Serve Rule:** While `stateFrame == Alive && touchCount == 0`, server may cross `LEFT_9M (650)` **in mid-air (`y > 265`)** up to `1326` to spike the toss (`touchCount -> 1`); landing with `touchCount == 0` clamps `x` back to `650`. |
| **13** | **`ApplyVerticalVelocity`** | `Utils/ApplyIntentToComponent.h` | `velocityIntentPool`, `stateFrame`, `touchCount` | `pos.y = max(265, pos.y + vy)`; enforces ground-landing clamp back to `LEFT_9M (650)` if server whiffed an Attack Serve toss (`touchCount == 0`). |
| **14** | **`ApplyBallTrajectory`** | `Utils/ApplyIntentToComponent.h` | `ballGameplayState`, `ballTrajectory`, `ballPos`, net config | • **Zero-Lag Reset (`stateFrame == 0`):** Immediately keeps `speed = 0` (preserving Attack Serve preview `(a, b, c, landingX)`) and returns.<br>• **Swept Net Upper-Corner Handshake:** Checks swept `[enterX, exitX]` against `[minNetBallX=1337.2, maxNetBallX=1374.0]`. `Top` (`oldPos.y >= 489 && yAtEnter >= 489`) clamps inside `[1337.25, 1373.95]` at `y = 489`; `Side` snaps to `1337.25` / `1373.95` with `y <= 488.8`, guaranteeing `CheckAABB == true` in Step 9 on the next tick (zero upper-corner deadlocks).<br>• **2-Stage Post-Ground-Impact Parabolic Bounce (`stateFrame > 0`):** Decrements `stateFrame--`; on floor contact (`y <= 265`), clears slow-mo and bounces with `retainRatio = 0.55f`: **Stage 1 (`|speed| > k=48`)** raises `c = max(c, 265) + (|speed|/48)*120`; **Stage 2 (`|speed| <= 48`)** decays `c = 265 + (c - 265)*0.55` until rolling; when `stateFrame` hits `0`, zeroes `a=b=c=speed=landingX=0` and resets `lastAct = None`. |
| **15** | **`GameRuleEvaluationSystem`** | `GameRuleEvaluationSystem.cpp` | `stateFrame`, `ballPos`, `rallyState`, `matchState` | Acts when `stateFrame == -1`: on `touchCount > 3` or `ball.y <= 265`, scores point (`650..1370` vs `1370..2090`), rotates server, resets `RallyState`, clears slow-mo (`TriggerSlowMotion(0)`), **preserves `lastAct`** across `stateFrame > 0` bounce, and starts post-point `stateFrame` countdown (`FrameFlyUntilReset`). |
| **16** | **`TickAdvance`** | `SimulationRuntime.cpp` | – | Increments `_frameNumber++`, `_stateVersion++`, and flushes optional `SimDiagnostics` records. |

---

## 4. Divergences Between Axmol Desktop & Native DLL Runtime (Intentional)

| Topic | `MainScene` (Axmol Desktop) | `SimulationRuntime` (`SpikeCrossCore` DLL / `.so`) |
|---|---|---|
| Score reaches 15 | Resets storage & starts new CSV log | Step 0 sets `finished = true` & freezes (`Sim_CheckAndResetMatch` resets in Unity) |
| `TestTrajectorySystem` (`M`/`N`) | Active keyboard trajectory tuner | Omitted (replaced by live C++ RAM pointer `Sim_GetAttackServeConfigPtr` & `Sim_SetCharacterStats`) |
| `Player2InputSystem` | Optional 2P keyboard when `ENABLE_BOT=false` | Compiled in `SIM_SOURCES`, uninvoked in 1v1 bot mode |
| File I/O (`ballPos.csv`) | Optional desktop CSV log | **Disabled (`nullptr`) in production DLL/SO** (never leave CSV file writes enabled in `SpikeCrossCore`) |

---

## 5. Verification Suites (`0 FAIL` Gate)

- `P02InputContractTest.exe` (`455+` assertions: `Get_data` ABI, `80%` jump gate, 3-step dynamic cooldown, 2-phase Attack Serve + RAM pointer, `SimAnimId` union, `lastAct` zoom flags, and 6 net upper-corner collision traps).
- `SimulationArchTest.exe` & `SimulationNativeTest.exe` (`11/11` native lifecycle & net face penetration checks).
- `SimSnapshotCoverageTest.exe` (`67/67` bit-exact schema checkpoints, `0` unaccounted fields) & `SimDiagRunner.exe` + `.NET` `UnityDecoderHarness` (`19/19` sections, `898k+` leaves validated, `0` NaN ticks).

# ISOLATED AGENT DOC: `spike_cpp_guardian` (`v2.3.0`)
**Folder Lock:** `docs/AgentPackets/spike_cpp_guardian/AGENT_DOC.md` | **Updated:** `2026-11-25`

## 1. STRICT FOLDER & FILE READ-LOCK
- **Documentation Lock:** Read ONLY this file (`docs/AgentPackets/spike_cpp_guardian/AGENT_DOC.md`) and assigned C++ files below. NEVER read `docs/AgentPackets/_master/MASTER_PROJECT_DOCS.md`, other agent folders, or run `rg`/`grep`/`find`/`Get-ChildItem`/`git status`/`dumpbin`.
- **100% Source-of-Truth Write-Lock:** NEVER modify `core-os-lib/Source/**` unless the Owner explicitly grants an `ALLOW` token for this exact task. When the Owner asks *"đề xuất cách làm trước"* / *"kiểm tra trước"*, perform a 100% Read-Only Diagnosis first.
- **Allowed C++ Inspection / `ALLOW`-Scoped Files (`Y:\Learn\ProjectTotNghiep\core-os-lib\Source\...`):**
  - `Config/System/SystemConf.h`, `Config/Match/MatchObjectConfig.h`, `Config/Match/TrajectoryConfig.h`, `Constants/BallGameplayConstants.h`
  - `ECSCore/ComponentStorage/ComponentStorage.h/.cpp`, `ECSCore/States/ActionState.h`, `Gameplay/FinalIntent.h`
  - `System/PlayerInputSystem.cpp`, `AIInputSystem.cpp`, `FramePreparationSystem.cpp`, `JumpStartSystem.cpp`, `GameRuleEvaluationSystem.cpp`
  - `System/Trajectory/TrajectoryUpdate.cpp`, `TrajectoryMath.cpp`, `RallyStateUtils.cpp`, `UpdateTrajectoryFromIntent.cpp`, `UpdateTrajectoryByCollision.cpp`
  - `Utils/AABB.h`, `Utils/ApplyIntentToComponent.h`
  - `Simulation/SimulationApi.h/.cpp`, `SpikeNativeApi.h/.cpp`, `SimulationRuntime.h/.cpp`, `Diagnostics/SimSchema.h`, `P02InputContractTest.cpp`, `SimulationArchTest.cpp`

## 2. ACTIVE C++ TECHNICAL CONTRACTS & INTENTIONAL DESIGN CHOICES (`v2.3.0`)
1. **C-ABI Byte Locks (`#pragma pack(4)`, 11 `static_assert`s in `SimulationApi.h`):**
   - `sizeof(Input) == 36B`, `sizeof(SimEntityData) == 156B` (`+124..+143` `20B` union: `SimBallTrajectoryData` on `BALL` vs `SimCharacterPresentationData { animId [SimAnimId], cooldownAction, cooldownRemainMs, cooldownDurationMs, reserved }` on Characters; `BALL` `+100` carries `lastAct`, `+108` carries `shouldZoomInCamera`), `sizeof(data) == 4772B` (`+673 slowMoFramesRemaining`, `+674 spikeContactHeight`).
   - Live RAM & Stat Exports: `Get_data`, `Sim_CheckAndResetMatch`, `Sim_GetAttackServeConfigPtr()` (`&SystemConfig::g_attackServeConfig`, `24B` `{ baseA, maxA, baseC, maxC, totalStep=60, tossV0=85 }`), `Sim_Get/Set/ResetCharacterStats`. *(If adding ECS fields, also update `Diagnostics/SimSchema.h` to pass `SimSnapshotCoverageTest`!).*
2. **Jump `80%` Gate, Dynamic Cooldowns & 2-Phase Hold-`Bump` Attack Serve (`SystemConf.h`, `PlayerInputSystem.cpp`, `UpdateTrajectoryFromIntent.cpp`):**
   - `BallSize = 28.8x28.8 px` (`0.36m`), `ballRadius` subtracted in `DetectPlayerBall`. `JUMP_UP_TIME = 0.45f`, `MIN_SPIKE_HEIGHT_RATIO = 0.80f`; airborne strikes require `>= 80%` ascent and call `CancelJumpAscentOnStrike` on ball hit.
   - 3-Step Dynamic Cooldown: `jumpTime = BASE_JUMP_TIME_UP * (jump / BASE_JUMP_STAT) -> cooldownMs -> remainTime` (`Serve = 0ms`, `Bump = 300ms` **on ball contact only**, airborne `Spike*` on ball contact only).
   - 2-Phase Attack Serve (outside cooldown block when `stateFrame == 0 && servingTeam == LEFT`): Hold `Bump` -> `PrepareAttackServe (13)` (`NormalizeAttackServeA` scales `|a| >= 0.1f` by `0.001f`, clamping at `3x` Set spread `-0.0008889f` & `4.30m` apex `609 px`); Release `Bump` -> `LaunchAttackServe (14)` (`stateFrame = -1`, **`touchCount = 0`**, `lastAct = Bump`, allowing airborne jump-serve past `LEFT_9M = 650` and clamping back to `650` on floor landing if `touchCount == 0`).
3. **Swept Net Upper-Corner Handshake, `1/6` Slow-Mo & 2-Stage Bounce (`AABB.h`, `ApplyIntentToComponent.h`, `TrajectoryUpdate.cpp`):**
   - **Single-Commit `Apply` + Net Handshake:** Step 9 (`UpdateTrajectoryByCollision`) runs before Step 14 (`ApplyBallTrajectory`). `AABBHelper::GetCollisionFace` checks `overlapTop <= overlapSide`, and `ApplyBallTrajectory` evaluates swept `[enterX, exitX]` vs `[1337.2, 1374.0]`, clamping `Top` (`y=489`) and snapping `Side` (`1337.25`/`1373.95`, `y <= 488.8`) inside the net AABB so Step 9 always sees `CheckAABB == true` (zero upper-corner deadlocks).
   - **Trajectory & Bounce:** `traj->speed = finalV0 * 0.04f`; apply `decreaseC` *before* clamping `c >= ballPos.y` (`NaN`-safe `CalculateB`). 2-Stage Ground Bounce (`k=48`, `BOUNCE_C_MULTIPLIER=120`, `retainRatio=0.55`) + Zero-Lag Reset at `stateFrame == 0` (`lastAct` preserved across `stateFrame > 0` bounces, reset to `None` only at `stateFrame == 0`).
   - **Slow-Mo (`1/6` speed, `30` frames):** Triggers ONLY on `Spike` contact while `stateFrame == -1`; cleared immediately (`TriggerSlowMotion(0)`) on floor impact (`SLOW_MO_SCORE_CHANCE_PERCENT = 0`).
4. **Intentional Design Choices, Rollback Journal & Dual Binary Deploy:**
   - **DO NOT MISDIAGNOSE:** `OPPONENT_1` `AttackPower = 20.0f` (`PLAYER = 300`) is deliberate for slow-ball `Spike` testing; separate `ballPositionPool` preserves `1-to-1` character archetype indices; `DEFAULT_MATCH = 0` & 3v3 slots `1,2,4,5` are intentional.
   - **Fail-Fast Rollback Rule:** Any temporary debug I/O (`ballPos.csv`) must be tracked in `report/TEMP_DEBUG_RESTORE_JOURNAL.md`, turned into a test in `P02InputContractTest.cpp`, and 100% removed from C++/DLL.
   - **Dual Build & NTFS Hot-Swap:** Whenever C++ is modified under `ALLOW`, rebuild **both** Windows `SpikeCrossCore.dll` (rename locked `Assets/Plugins/x86_64/SpikeCrossCore.dll` to `.locked_old` first, then copy) **and** Android `arm64-v8a` `libSpikeCrossCore.so` (`Assets/Plugins/Android/libs/arm64-v8a/libSpikeCrossCore.so`).

## 3. DELIVERABLE FORMAT (`<= 10` LINES)
- `Verdict`: `NO_CPP_CHANGE_REQUIRED` | `READ_DIAGNOSIS_COMPLETE` | `APPROVED` | `REJECTED`
- `Evidence`: Exact `file:line` citation + `P02InputContractTest` / `.dll` & `.so` SHA256 if built
- `Notes`: Root cause, math verification, or ABI check result
## 2026-12-10 Android binary triage
- `Y:\Learn\ProjectTotNghiep\presentation layer\TheSpike\My project\Assets\Plugins\Android\libs\arm64-v8a\libSpikeCrossCore.so` (binary, SHA256 `f6b0e3694219bb4a1bc7850c2343c9445e07acd6bceb41715eece72f001c15fc`) is AArch64 and exports `Sim_Initialize`, `Get_data`, and tutorial calls. Verify crash signal and deployed binary identity from device logs before C++ diagnosis. `core-os-lib/Source/**` remains read-only absent Owner ALLOW.

# Temporary Debug Modification Journal (MUST RESTORE AFTER BUG FIX)

- **Created At:** `2026-11-25 04:06:00 +07:00`
- **Updated At:** `2026-11-25 04:47:30 +07:00`
- **Owner Authorization:** Explicit `ALLOW` granted in turn `2026-11-25T04:05:29+07:00`
- **Mandatory Post-Fix Action:** **AUTOMATICALLY RESTORE `AIInputSystem::update()` (re-enable Bot) and remove/disable temporary `PlayerTestInputSystem` debug hooks in `SimulationRuntime.h`, `SimulationRuntime.cpp`, and `CMakeLists.txt` once the ball bug fix is verified!**

## Active Temporary Modifications in `MyGame/Source/` (Exact Files & Verified Line Numbers)
1. `MyGame/Source/Simulation/SimulationRuntime.h`:
   - Line 11: Added `#include "../System/PlayerTestInputSystem.h"`.
   - Lines 61–64 (`// [TEMP_DEBUG_DISABLE_BOT_START]..[TEMP_DEBUG_DISABLE_BOT_END]`): Added `MutableComponentStorage()` and `GetPlayerTestInputSystem()` accessors.
   - Lines 84–86 (`// [TEMP_DEBUG_DISABLE_BOT_START]..[TEMP_DEBUG_DISABLE_BOT_END]`): Added `std::unique_ptr<PlayerTestInputSystem> _playerTestInputSystem;` member.
2. `MyGame/Source/Simulation/SimulationRuntime.cpp`:
   - Lines 152–154 (`// [TEMP_DEBUG_DISABLE_BOT_START]..[TEMP_DEBUG_DISABLE_BOT_END]`): Instantiated `_playerTestInputSystem` in `SimulationRuntime::Initialize()`.
   - Lines 192–195 (`// [TEMP_DEBUG_DISABLE_BOT_START]..[TEMP_DEBUG_DISABLE_BOT_END]`): Reset `_playerTestInputSystem->ResetRallyState()` in `SimulationRuntime::Reset()`.
   - Lines 353–366 (`// [TEMP_DEBUG_DISABLE_BOT_START]..[TEMP_DEBUG_DISABLE_BOT_END]`): Routed `_playerTestInputSystem->update(dt)` when active and commented out `_aiInputSystem->update()` in `_useLegacyPipeline`.
   - Lines 399–413 (`// [TEMP_DEBUG_DISABLE_BOT_START]..[TEMP_DEBUG_DISABLE_BOT_END]`): Routed `_playerTestInputSystem->update(dt)` when active and commented out `_aiInputSystem->update()` in main `SimulationRuntime::Update()` pipeline.
   - Lines 574–576 (`// [TEMP_DEBUG_DISABLE_BOT_START]..[TEMP_DEBUG_DISABLE_BOT_END]`): Reset `_playerTestInputSystem.reset()` in `SimulationRuntime::Shutdown()`.
3. `MyGame/Source/System/PlayerTestInputSystem.h` (lines 1–74) & `MyGame/Source/System/PlayerTestInputSystem.cpp` (lines 1–235):
   - Created standalone deterministic per-rally input replay system (`O(1)` `_playerInputs[rallyTick]` lookup feeding `PlayerInputSystem` for `PLAYER (0)` + deterministic `OPPONENT_1 (3)` court positioning and scheduled `BOT_ACTION` execution with zero `std::rand()`).
4. `MyGame/Source/Simulation/Tools/RallyBugReplayRunner.cpp` (lines 1–303) & `MyGame/Source/Simulation/CMakeLists.txt`:
   - `CMakeLists.txt` line 22: Added `${CMAKE_CURRENT_SOURCE_DIR}/../System/PlayerTestInputSystem.cpp` to `SIM_SOURCES`.
   - `CMakeLists.txt` lines 109–115 (`# [TEMP_DEBUG_DISABLE_BOT]`): Added `RallyBugReplayRunner` executable target to run sliced rallies (`#0..#7`) with `Player.atk = 300.0f`, `Opponent_1.atk = 20.0f` and write `y:\Learn\ProjectTotNghiep\ballPos.csv` (`tick,a,b,c,v0,posX,posY,stateBall`).
5. **Gameplay Math Untouched:** `ApplyIntentToComponent.h`, `TrajectoryUpdate.cpp`, `TrajectoryMath.cpp`, `UpdateTrajectoryByCollision.cpp`, `UpdateTrajectoryFromIntent.cpp`, and `SystemConf.h` were NOT modified (100% intact for review before fix).

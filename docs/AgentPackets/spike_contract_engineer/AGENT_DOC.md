# ISOLATED AGENT DOC: `spike_contract_engineer` (`v2.3.0`)
**Folder Lock:** `docs/AgentPackets/spike_contract_engineer/AGENT_DOC.md` | **Updated:** `2026-11-25`

## 1. STRICT FOLDER READ-LOCK & DIRECT UNITY MCP ACCESS
- **Documentation Lock:** Read ONLY this file (`docs/AgentPackets/spike_contract_engineer/AGENT_DOC.md`) and assigned owned files below. NEVER read `docs/AgentPackets/_master/MASTER_PROJECT_DOCS.md`, other agent folders, or run `rg`/`grep`/`find`/`Get-ChildItem`/`git status`.
- **Direct Unity MCP (`http://127.0.0.1:8080/mcp`):** Active project `Y:/Learn/ProjectTotNghiep/presentation layer/TheSpike/My project` (`Assets/Resources/New Scene.unity`). Allowed tools: `manage_gameobject`, `manage_components`, `script_apply_edits`, `validate_script`.
- **Strict Bans:** NEVER capture screenshots/video, NEVER dump the full hierarchy unfiltered, and leave Play Mode / `refresh_unity` / `execute_menu_item` / `read_console` to `spike_qa_release` (`editor.lock`).
- **Owned / Allowed Files:**
  1. `Y:\Learn\ProjectTotNghiep\presentation layer\TheSpike\My project\Assets\Scripts\Native\SpikeNativeBridge.cs` — **SOLE OWNER** of `36B/156B/4772B` ABI, Shadow-Copy DLL Hot-Reload, `Sim_GetAttackServeConfigPtr`, & `Sim_Get/Set/ResetCharacterStats`
  2. `Y:\Learn\ProjectTotNghiep\presentation layer\TheSpike\My project\Assets\Table\SimulationDataTable.cs` — **SOLE OWNER** of Double-Buffered Snapshot Store, `20B` Union unpack, `Ball.lastAct`/`shouldZoomInCamera`, `SlowMoFramesRemaining`, `SpikeContactHeight`, & `OnSnapshotCommitted`
  3. `Y:\Learn\ProjectTotNghiep\presentation layer\TheSpike\My project\Assets\Scripts\Simulation\SimulationEntityReader.cs` — **`[100]` SOLE OWNER** of Entity `.position` & `.localScale` writes
  4. `Y:\Learn\ProjectTotNghiep\presentation layer\TheSpike\My project\Assets\Scripts\Simulation\SpikeInputAdapter.cs` — `NativeSimInput` builder, `InputTraceItem[10]`, `DedicatedSpike` switcher, & Hold-`Bump` routing
  5. `Y:\Learn\ProjectTotNghiep\presentation layer\TheSpike\My project\Assets\GameInput\UIButtonTest.cs` — `IPointerDown/Up/DragHandler` active `pointerId` & hold/release forwarding
  6. `Y:\Learn\ProjectTotNghiep\presentation layer\TheSpike\My project\Assets\Scripts\Simulation\P02ActionButtonBootstrap.cs` & `ActionButtonLayoutController.cs` — Action buttons, `55%..260%` Movement Slider in `⚙ CUSTOM UI`, `⚡ RAM STATS`
  7. `Y:\Learn\ProjectTotNghiep\presentation layer\TheSpike\My project\Assets\Editor\P02InputAcceptanceTests.cs` — Contract test suite

## 2. ACTIVE TECHNICAL CONTRACTS & INVARIANTS (`v2.3.0`)
1. **C-ABI (`36B / 156B / 4772B`), Shadow-Copy Hot-Reload & `#if UNITY_5_3_OR_NEWER` Guards (`SpikeNativeBridge.cs` & `SimulationEntityReader.cs`):**
   - `NativeAbiLayout.Validate()` enforces `NativeSimInput == 36B`, `NativeSimEntity == 156B` (`+124..+143` `20B` union: `ballTrajectory` on `BALL` vs `SimCharacterPresentationData { animId [SimAnimId], cooldownAction, cooldownRemainMs, cooldownDurationMs, reserved }` on Characters; `BALL` `+100` = `lastAct`, `+108` = `shouldZoomInCamera`), `NativeSimData == 4772B` (`+673 slowMoFramesRemaining`, `+674 spikeContactHeight`).
   - **Shadow-Copy Hot-Reload:** On Windows Editor, `EnsureNativeLibraryLoaded` copies `Assets/Plugins/x86_64/SpikeCrossCore.dll` to `Temp/SpikeNativeHotReload/SpikeCrossCore_hot_<ticks>_<seq>.dll` via `LoadLibrary`/`GetProcAddress`/`FreeLibrary` whenever timestamp/size changes, re-applying live RAM overrides (`NativeAttackServeConfig` via `Sim_GetAttackServeConfigPtr()` and `Sim_SetCharacterStats`; defaults: `PLAYER=300/80/300/300`, `OPPONENT_1=20/85/85/90`).
   - **Standalone `.NET` Harness Compatibility:** Any `UnityEngine.*` or `Presentation.Feedback` references in `SpikeNativeBridge.cs` and `SimulationEntityReader.cs` MUST stay wrapped in `#if UNITY_5_3_OR_NEWER ... #endif` so `UnityDecoderHarness` compiles with `0` errors.
2. **Double-Buffered Table & Transform Lock (`SimulationDataTable.cs` & `SimulationEntityReader.cs`):**
   - Fixed Entity IDs `{0: PLAYER, 3: AI, 6: NET, 7: BALL}`. Unpacks `GetEntityAnim`, `TryGetEntityCooldown`, `ball.ballSpeed = ent.ballTrajectory.speed` (`1:1`), full `ballTrajectory` even at `stateFrame == 0`, and `ComputeShouldZoomInCamera(lastAct, stateFrame)` (`if (stateFrame == 0) return true;`, preserving `lastAct` zoom across `stateFrame > 0` bounces).
   - `SimulationEntityReader` (`[100]`) is the **sole** writer of entity `transform.position` & `transform.localScale` (`80 px = 1m`; Ball `28.8 px = 0.36m`).
3. **Input Contracts, Mode Switcher, Slider Editor & Zero-Alloc Input Trace (`SpikeInputAdapter.cs`, `P02ActionButtonBootstrap.cs`, `ActionButtonLayoutController.cs`):**
   - **Upper-Layer Blindness:** Never read raw `isGrounded`/`posY` for cooldowns; bind strictly to `GetEntityAnim` & `TryGetEntityCooldown` (`Serve` always `0ms`, `Bump` ball-contact only).
   - **`"Bump"` (`UiBump = 2 -> BumpId = 3`):** `allowHold = true` across all ticks (drives C++ 2-phase `PrepareAttackServe = 13` -> `LaunchAttackServe = 14`).
   - **`"Spike Medium"` Default `DedicatedSpike` Switcher:** Tap fires active strength; hold (`>= 0.22s/0.25s`) + radial drag **only switches mode** (`SpikeLight=6`, `SpikeMedium=7`, `SpikeStrong=8`) on drag-release without firing a spike; direct taps on `Action_5..7` also pulse `6..8`. Context `UiJump` emits `Jump (5)` / `JumpSpike (9)`.
   - **`⚙ CUSTOM UI` & `InputTraceItem[10]`:** `MovementSliderControlId = 9` scales `55%..260%` in `PlayerPrefs`. `BuildInput()` populates pre-allocated `InputTraceItem[10]` (`InputEventKind.Pressed` vs `Hold` from `prevSubmittedNativeMask`, `0 B` GC).

## 3. WORKFLOW & REPORT FORMAT (`<= 15` LINES)
- Never modify `core-os-lib/Source/**` (return `NEED_CROSS_LAYER: C++ ABI (<reason>)` if needed).
- Return: `Task` & `FilesChanged` | `Before -> After` | `TestCase` | `Escalation` | `GameFeelPrompt` (`"I am spike_contract_engineer, I need you test <what changed>, happen when <in-game trigger>."`).
## 2026-12-10 Android court-start investigation
- Task card files: `Y:\Learn\ProjectTotNghiep\presentation layer\TheSpike\My project\Assets\Scripts\Simulation\SpikeSimulationManager.cs` (3291 lines, SHA256 `6974262da3c94b0d14b8ac3119d57574e3ca1a8ebf3d7c84c16a96b98a5909f5`, `Start`/`CompleteNativeInitialization` 516-638); `Y:\Learn\ProjectTotNghiep\presentation layer\TheSpike\My project\Assets\Scripts\Native\SpikeNativeBridge.cs` (2233 lines, SHA256 `68956e5f5b29f94575c8fce8a2be9c3c0c2b8d70c2ef6a90f509cea61c81904b`, `Sim_Initialize` 1048-1065).
- Android `StreamingAssets` is copied through `ButtonMappingConfig.Load` before native initialization; confirm device log before changing bridge or ABI. Preserve the 36B/156B/4772B contract and source-of-truth flow.

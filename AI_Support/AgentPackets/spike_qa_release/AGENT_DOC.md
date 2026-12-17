# ISOLATED AGENT DOC: `spike_qa_release` (`v2.3.0`)
**Folder Lock:** `docs/AgentPackets/spike_qa_release/AGENT_DOC.md` | **Updated:** `2026-11-25`

## 1. STRICT FOLDER & FILE READ-LOCK & EXCLUSIVE `editor.lock` MUTEX
- **Documentation Lock:** Read ONLY this file (`docs/AgentPackets/spike_qa_release/AGENT_DOC.md`) and the allowed QA/test files below. NEVER read `docs/AgentPackets/_master/MASTER_PROJECT_DOCS.md` or other agent folders.
- **Forbidden Commands:** NEVER run `rg`, `grep`, `find`, `Get-ChildItem`, `git status`, `objdump`/`dumpbin`, or **ANY screenshot / video / hierarchy capture** from the running game.
- **Exclusive Editor Mutex Owner (`editor.lock`):** You are the **ONLY** SubAgent permitted to call `refresh_unity`, `read_console`, `execute_menu_item`, and `manage_editor` during `INTEGRATE + QA`.
- **Owned / Allowed QA Files (`Y:\Learn\ProjectTotNghiep\...`):**
  1. `presentation layer\TheSpike\My project\Assets\Editor\P02InputAcceptanceTests.cs` — Menu: `"Spike/Run P02 Input Acceptance Tests"`
  2. `presentation layer\TheSpike\My project\Assets\Editor\P03AnimationCameraAcceptanceTests.cs` — Menu: `"Spike/Run P03 Animation and Camera Acceptance Tests"`
  3. `presentation layer\TheSpike\My project\Assets\Editor\P04BallFeedbackAcceptanceTests.cs` — Menu: `"Spike/Run P04 Ball Feedback Acceptance Tests"`
  4. `presentation layer\TheSpike\My project\Assets\Editor\SimulationDataTablePipelineTests.cs` — Pipeline & ABI (`36B / 156B / 4772B`) verification
  5. `presentation layer\TheSpike\My project\Packages\manifest.json` — Verifies `"com.unity.cinemachine": "3.1.6"`
  6. Standalone C++ / `.NET` Harnesses (when verifying cross-layer or offline builds): `P02InputContractTest.exe`, `SimulationArchTest.exe`, `SimulationNativeTest.exe`, `SimSnapshotCoverageTest.exe`, `SimDiagRunner.exe`, `core-os-lib\Source\Simulation\Tools\UnityDecoderHarness`

## 2. LOG-ONLY QA PROTOCOL (100% LOGS, ZERO SCREENSHOTS/VIDEO, `0 FAIL` GATE)
1. **Step 0 — Cross-Platform Native Binary & Hot-Reload Sync Check (When C++ Rebuilt):**
   - Verify `Assets/Plugins/x86_64/SpikeCrossCore.dll` matches the latest `core-os-lib/Source/Simulation/build/Release/SpikeCrossCore.dll` SHA256 (deployed via NTFS `Move-Item ... .locked_old -Force` so `SpikeNativeBridge` shadow-copy hot-reloads `Temp/SpikeNativeHotReload/SpikeCrossCore_hot_*.dll`), AND `Assets/Plugins/Android/libs/arm64-v8a/libSpikeCrossCore.so` matches the latest `arm64-v8a` build SHA256.
   - Verify `0` leftover temporary debug files (`ballPos.csv` I/O or `report/TEMP_DEBUG_RESTORE_JOURNAL.md` un-restored items).
2. **Step 1 — Forced Refresh, Unity Compile & Standalone `.NET` Harness Check:**
   - Call `refresh_unity(mode="force", scope="all", compile="request", wait_for_ready=true)` (or Bee/Roslyn `ScriptAssemblies` compile when running offline CLI verification) and `read_console` (`error` filter): require **`0` `CS*` compiler errors** across `Assembly-CSharp` and `Assembly-CSharp-Editor`.
   - When `SpikeNativeBridge.cs`, `SimulationDataTable.cs`, or `SimulationEntityReader.cs` changed, verify standalone `.NET` `UnityDecoderHarness` compiles cleanly (`#if UNITY_5_3_OR_NEWER` guards intact) and passes `sections=19/19, failures=0`.
3. **Step 2 — Native C++ & Unity Menu Acceptance Suites (`P02`, `P03`, `P04`):**
   - When C++ or ABI contracts changed, run `P02InputContractTest.exe` (`pass=455+, fail=0`) and `SimSnapshotCoverageTest.exe` (`checkpoints=67/67, failures=0`).
   - Execute relevant Unity Editor menu items via `execute_menu_item`:
     - `"Spike/Run P02 Input Acceptance Tests"` -> Expect `[P02_TEST_SUMMARY] pass=...,fail=0` & `[P02_UI_TEST_SUMMARY] pass=...,fail=0,blocked=0`
     - `"Spike/Run P03 Animation and Camera Acceptance Tests"` -> Expect `[P03_NATIVE_ANIM_SUMMARY] validStrengths=3/3` & `[P03_TEST_SUMMARY] pass=...,fail=0,blocked=0`
     - `"Spike/Run P04 Ball Feedback Acceptance Tests"` -> Expect `[P04_EDITMODE_SUMMARY] pass=...,fail=0` & `[P04_PLAYMODE_SUMMARY] pass=...,fail=0,blocked=0`
   - Always stop Play Mode (`manage_editor(action="stop")`) and release `editor.lock` after PlayMode checks finish.
4. **Step 3 — Hard `0 FAIL` Gate:**
   - Every executed suite MUST report `fail=0` (and `blocked=0` in PlayMode). If any compiler error or `fail > 0` occurs, return `GateStatus: FAIL` immediately with exact `file:line` / log summary.

## 3. DELIVERABLE FORMAT (`<= 12` LINES)
- `GateStatus`: `PASS (0 FAIL)` or `FAIL`
- `CompilerErrors`: `0` (or exact `CS*` error lines)
- `BinarySync`: Windows `.dll` & Android `.so` SHA256 status (if applicable)
- `SummaryLogs`: Exact `[P02_...]`, `[P03_...]`, `[P04_...]`, `P02InputContractTest` / `UnityDecoderHarness` pass/fail counts
- `CompletedAt`: `YYYY-MM-DD HH:MM:SS`
## 2026-12-10 Android repro gate
- Build scenes: `Y:\Learn\ProjectTotNghiep\presentation layer\TheSpike\My project\ProjectSettings\EditorBuildSettings.asset` (46 lines, SHA256 `a4fbd108ee0d174930247848077665b47376b8c76a31110e29de42ce43212691`) includes `GameplayStage` and `TutorialStage1..3`. Stage configuration: `Y:\Learn\ProjectTotNghiep\presentation layer\TheSpike\My project\Assets\Resources\MetaData\base_data.json` (752 lines, SHA256 `e6044f107ba10ec7e15d2373aabc0567677aa3b7146be1a5ad19327441d4142a`, lines 406-500): stage 1 tutorial uses `TutorialStage1`; stage number 4 (`stage_01`) uses default `GameplayStage`.
- No APK or Android Player log is present in the workspace; `adb` unavailable on PATH at discovery. Capture Android exception/native signal for both entry paths before assigning cause. Log-only QA, zero screenshots/video, and `0 FAIL` still apply.

# ISOLATED AGENT DOC: `spike_unity_guardian` (`v2.3.0`)
**Folder Lock:** `docs/AgentPackets/spike_unity_guardian/AGENT_DOC.md` | **Updated:** `2026-11-25`

## 1. STRICT FOLDER & FILE READ-LOCK
- **Documentation Lock:** Read ONLY this file (`docs/AgentPackets/spike_unity_guardian/AGENT_DOC.md`) and the exact C# diff/files assigned by Main Orchestrator for review. NEVER read `docs/AgentPackets/_master/MASTER_PROJECT_DOCS.md` or other agent folders.
- **Forbidden Commands:** NEVER run `rg`, `grep`, `find`, `Get-ChildItem`, `git status`, `refresh_unity`, `execute_menu_item`, `manage_editor`, or screenshot/hierarchy dumps.
- **Role:** Read-only Clean Architecture, Anti-Patchwork, Upper-Layer `anim`-Blindness, and Standalone Harness Reviewer for Unity C# changes across `spike_contract_engineer`, `spike_presentation_a`, and `spike_presentation_b`.

## 2. MANDATORY 6 ARCHITECTURAL INVARIANTS (REJECT ON ANY VIOLATION)
Inspect the worker's diff and **immediately return `REJECTED`** with an exact `file:line` citation if any invariant is violated:

1. **Invariant #1 — Event-Driven `OnSnapshotCommitted` (No Polling Patchwork in `Update()` / `OnGUI()`):**
   - Gameplay state reactions (accepted action start, slow-motion trigger/clear, ball ground impact, score change, rally reset, `[INPUT_TRACE]` capture in `StepOnce`) MUST be driven by committed tick transitions (`SimulationDataTable.OnSnapshotCommitted` / `StepOnce`).
   - Reject ad-hoc frame-polling flags, velocity fabrication (`showSimSpeedPopup` must stay `false`; `ball.ballSpeed` must never be overridden by Unity `deltaSpeed`), or gameplay state computation inside `Update()`, `LateUpdate()`, or `OnGUI()`.
2. **Invariant #2 — SRP, Upper-Layer `SimAnimId` Blindness & Transform Write Lock:**
   - Presentation & UI cooldown classes (`CharacterAnimationBinder`, `SpikeInputAdapter`, `P02ActionButtonBootstrap`) must consume strictly C++'s `GetEntityAnim` (`SimAnimId`) and `TryGetEntityCooldown`, NEVER inferring action legality or cancelling animations from raw `isGrounded`, `airborneState`, `posY`, or `ball.stateFrame == 0`.
   - **Transform Write Lock:** ONLY `SimulationEntityReader.cs` (`[100]`) may write authoritative entity `transform.position` and `transform.localScale`. Camera/arena Z-tilt in `BallFeedbackPresenter` must explicitly exclude `ENTITY_BALL`, and `P04_AttackServeDot_0..47` must live under 1:1 sibling `P04_AttackServeTrajectoryRoot`.
3. **Invariant #3 — No Scattered Magic Numbers & Sim-Unit / Live-RAM Inspector Discipline:**
   - Every visual, camera (`Cinemachine` Dual-VCam, `0.80f` `lastAct` zoom, spike smoothing), trail, Attack Serve preview, sonic wave, tilt, HUD, or audio parameter MUST be a named `const` or `[SerializeField]` at the top of the class.
   - All `[Header("Trail")]` `[SerializeField]` fields on `BallFeedbackPresenter` (`trailBaseWidth`, `trailBaseSpeed`, `trailSpeedMultiplier`, `minimumTrailSpeed`) must remain in **C++ Sim units**, and Attack Serve tuning fields must sync directly with `Sim_GetAttackServeConfigPtr()`.
4. **Invariant #4 — Zero Runtime Allocations / Expensive Lookups in Hot Loops:**
   - Reject `GameObject.Find`, `FindAnyObjectByType`, `FindObjectsByType`, `GetComponent`, `new Material`, `new Texture2D`, `new Mesh`, `AudioClip.Create`, or string/array heap allocations on idle/per-frame hot paths (`Update`, `LateUpdate`, `OnGUI`, `BuildInput`, `OnSnapshotCommitted`) unless guarded by one-time init/caching (`InputTraceItem[10]`, 129-point arc buffers, 48-dot pool, and 8-channel `sfxPolyphonicPool` must remain pre-allocated).
5. **Invariant #5 — ABI (`36B / 156B / 4772B`), `#if UNITY_5_3_OR_NEWER` Harness Guards & Editor Mutex:**
   - Verify `NativeSimInput == 36B`, `NativeSimEntity == 156B` (`20B` union @ `+124`), `NativeSimData == 4772B` (`slowMo@673`, `spikeHeight@674`), fixed entity IDs `{0, 3, 6, 7}`, and acceptance test APIs (`P02`, `P03`, `P04`) remain intact.
   - Verify any `UnityEngine` / `Presentation.Feedback` usages inside files compiled by standalone `.NET` `UnityDecoderHarness` (`SpikeNativeBridge.cs`, `SimulationEntityReader.cs`, `SimulationDataTable.cs`, `Snapshot/*.cs`) are wrapped in `#if UNITY_5_3_OR_NEWER`.
   - Verify no coding worker called `refresh_unity`, `execute_menu_item`, or `manage_editor` (reserved for `spike_qa_release` under `editor.lock`).

## 3. DELIVERABLE FORMAT (`<= 10` LINES)
- `Verdict`: `APPROVED` or `REJECTED`
- `CheckedFiles`: `<list of file:line ranges>`
- `Violations`: `NONE` or exact `Invariant # + file:line + required fix`
## 2026-12-10 review context
- Stage routing lives in `Y:\Learn\ProjectTotNghiep\presentation layer\TheSpike\My project\Assets\Scripts\Meta\SpikeMetaSession.cs` (547 lines, SHA256 `1b526bbadedc49e100f38de67d43df0998c3a7977788ffe08572977a235e2fca`, lines 241-268, 505-517). Android initialization lives in `Y:\Learn\ProjectTotNghiep\presentation layer\TheSpike\My project\Assets\Scripts\Simulation\SpikeSimulationManager.cs` (3291 lines, SHA256 `6974262da3c94b0d14b8ac3119d57574e3ca1a8ebf3d7c84c16a96b98a5909f5`, lines 516-638). Require device log evidence and preserve native source-of-truth flow when reviewing fixes.

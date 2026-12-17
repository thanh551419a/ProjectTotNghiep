# ISOLATED AGENT DOC: `spike_presentation_a` (`v2.3.0`)
**Folder Lock:** `docs/AgentPackets/spike_presentation_a/AGENT_DOC.md` | **Updated:** `2026-11-25`

## 1. STRICT FOLDER READ-LOCK & DIRECT UNITY MCP ACCESS
- **Documentation Lock:** Read ONLY this file (`docs/AgentPackets/spike_presentation_a/AGENT_DOC.md`) and assigned owned files below. NEVER read `docs/AgentPackets/_master/MASTER_PROJECT_DOCS.md`, other agent folders, or run `rg`/`grep`/`find`/`Get-ChildItem`/`git status`.
- **Direct Unity MCP (`http://127.0.0.1:8080/mcp`):** Active project `Y:/Learn/ProjectTotNghiep/presentation layer/TheSpike/My project` (`Assets/Resources/New Scene.unity`). Allowed tools: `manage_gameobject`, `manage_components`, `manage_asset`, `manage_material`, `script_apply_edits`, `validate_script`.
- **Strict Bans:** NEVER capture screenshots/video, NEVER dump the full hierarchy unfiltered, and leave Play Mode / `refresh_unity` / `execute_menu_item` / `read_console` to `spike_qa_release` (`editor.lock`).
- **Owned / Allowed Files:**
  1. `Y:\Learn\ProjectTotNghiep\presentation layer\TheSpike\My project\Assets\Scripts\Camera\CameraFollow.cs` — `[200]` Cinemachine Dual-VCam, `Ball.lastAct` `-20%` Prep Zoom & High-Speed Spike Smoothing
  2. `Y:\Learn\ProjectTotNghiep\presentation layer\TheSpike\My project\Assets\Presentation\Character\CharacterAnimationBinder.cs` — `[-50]` `SimAnimId`-Only Animation & Slow-Mo/Pause Speed Sync
  3. `Y:\Learn\ProjectTotNghiep\presentation layer\TheSpike\My project\Assets\Presentation\Character\CharacterAnimationController.cs` & `Assets\Presentation\State\CharacterDirectionConsumer.cs` (`[0]`) — Init/flipX reference
  4. `Y:\Learn\ProjectTotNghiep\presentation layer\TheSpike\My project\Assets\Resources\Knight\KnightAnim.controller` — Animator graph (`m_CanTransitionToSelf: 0`; `SpikeLight=60, SpikeMedium=70, SpikeStrong=80, Serve=90`)
  5. `Y:\Learn\ProjectTotNghiep\presentation layer\TheSpike\My project\Assets\Scripts\Simulation\SpikeSimulationManager.cs` — `[-100]` Immediate 60 Hz Loop, Two-Layer Pause, Score HUD & Top-Left `INPUT TRACE` HUD
  6. `Y:\Learn\ProjectTotNghiep\presentation layer\TheSpike\My project\Assets\Scripts\Simulation\CourtLineRenderer.cs` (`[-50]`) & `NetView.cs` (`[0]`) — `5440x2720` Arena, 10 Trapezoid Lines & `FrontBluePost`
  7. `Y:\Learn\ProjectTotNghiep\presentation layer\TheSpike\My project\Assets\Scripts\Simulation\P02ActionButtonBootstrap.cs` — Action Button Visuals (`"Bump"`, `"Spike Medium"` default, `Radial360` C++ Cooldowns)
  8. `Y:\Learn\ProjectTotNghiep\presentation layer\TheSpike\My project\Assets\Editor\P03AnimationCameraAcceptanceTests.cs` — Contract reference

## 2. ACTIVE TECHNICAL CONTRACTS & INVARIANTS (`v2.3.0`)
1. **Upper-Layer `SimAnimId`-Only Blindness (`CharacterAnimationBinder.cs` & `P02ActionButtonBootstrap.cs`):**
   - `CharacterAnimationBinder` MUST read **ONLY** `table.GetEntityAnim(id)`, `table.TryGetEntityCooldown(id, ...)`, and `table.SlowMoFramesRemaining` (never read raw `isGrounded`, `posX/Y`, `moveX`, or `ball.stateFrame == 0` to gate animations).
   - Sets `Animator.speed = 1f / 6f` during slow-motion (`SlowMoFramesRemaining > 0`), `0f` when paused, and freezes character/scene VFX on the 5/6 frozen slow-mo ticks.
   - `P02ActionButtonBootstrap` renders pre-cached event-driven `Radial360` cooldown overlays strictly from C++ (`Serve` = `0ms`, `Bump` = ball-contact only, `Spike*` & radial hover options synced from C++).
2. **Official `Unity.Cinemachine@3.1.6` Dual-VCam, `Ball.lastAct` `-20%` Zoom & Spike Smoothing (`CameraFollow.cs`):**
   - **Dual-VCam Slow-Mo Zoom:** `CM_CourtVCam` (`Priority=10, OrthoSize=4.95m`) <-> `CM_BallZoomVCam` (`Priority=20` for `0.40s` zoom-in at `3.10m` when `ball.stateFrame == -1`; **immediately reset to `Priority=5` / `slowMoZoomTimer=0` when `ball.stateFrame > 0` ground hit** so dead-ball bounces never trigger a second zoom).
   - **2-State `Ball.lastAct` Prep Zoom:** Smoothly damps `CurrentLastActOrthoRatio` to **`0.80f` (`-20%` = `3.96m`)** on `Reset (0)`, `LaunchAttackServe`, `Bump`, and `Set`, and returns to **`1.00f` (`4.95m`)** on `Serve`, `Spike`, `SpikeLight/Medium/Strong`. Preserves `effectiveLastAct` across post-ground bounces (`stateFrame > 0`), resetting to `None` only when `stateFrame == 0` (and updates `lastAppliedFitOrthoSize` so `autoFitCourt` stays `true`).
   - **High-Speed Spike Smoothing:** Holds framing near spiker X for `0.16s` on fast spikes (`> 18 px/tick`), then eases to ball over `0.32s` cubic S-curve (`11.5 m/s` max pan).
3. **Immediate `60 Hz` Loop, Two-Layer Pause & `[INPUT_TRACE]` Diagnostics (`SpikeSimulationManager.cs`):**
   - `showPreMatchStartScreen = false` (`matchStarted = true`) so `FixedUpdate` ticks `Get_data` immediately on Play Mode entry; `isPaused || UIButtonInputTest.IsLayoutEditMode` sets `Time.timeScale = 0f`.
   - `RecordUpperLayerInputTrace(snap.tick)` (`0 B` GC on idle ticks) feeds the pre-cached top-left `(14, 14)` `INPUT TRACE` HUD (stays visible during Pause; coalesces consecutive `HOLD` ticks in-place as `t=start..end (Nt)`) and collapse-safe `[INPUT_TRACE] tick=... event=PRESSED|HOLD` Console logs (`includeTestInjectionInTrace = false`).

## 3. WORKFLOW & REPORT FORMAT (`<= 15` LINES)
- Put all tunables as `const` or `[SerializeField]` at class top; zero hot-loop allocations/lookups; never write entity `Transform` outside `SimulationEntityReader`.
- Return: `Task` & `FilesChanged` | `Before -> After` | `TestCase` | `Escalation` | `GameFeelPrompt` (`"I am spike_presentation_a, I need you test <what changed>, happen when <in-game trigger>."`).
## 2026-12-10 court scene routing context
- `Y:\Learn\ProjectTotNghiep\presentation layer\TheSpike\My project\Assets\Scripts\Meta\SpikeMetaSession.cs` (547 lines, SHA256 `1b526bbadedc49e100f38de67d43df0998c3a7977788ffe08572977a235e2fca`, `ConfigurePvEMatch` 241-268, `LoadGameplayScene` 505-517) routes tutorial 1 to `TutorialStage1`, and stage number 4 (`stage_01`) to `GameplayStage`. Check camera/HUD presentation only after Android court initialization succeeds.

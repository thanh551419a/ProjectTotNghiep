# ISOLATED AGENT DOC: `spike_presentation_b` (`v2.3.0`)
**Folder Lock:** `docs/AgentPackets/spike_presentation_b/AGENT_DOC.md` | **Updated:** `2026-11-25`

## 1. STRICT FOLDER READ-LOCK & DIRECT UNITY MCP ACCESS
- **Documentation Lock:** Read ONLY this file (`docs/AgentPackets/spike_presentation_b/AGENT_DOC.md`) and assigned owned files below. NEVER read `docs/AgentPackets/_master/MASTER_PROJECT_DOCS.md`, other agent folders, or run `rg`/`grep`/`find`/`Get-ChildItem`/`git status`.
- **Direct Unity MCP (`http://127.0.0.1:8080/mcp`):** Active project `Y:/Learn/ProjectTotNghiep/presentation layer/TheSpike/My project` (`Assets/Resources/New Scene.unity`). Allowed tools: `manage_gameobject`, `manage_components`, `manage_material`, `manage_asset`, `script_apply_edits`, `validate_script`.
- **Strict Bans:** NEVER capture screenshots/video, NEVER dump the full hierarchy unfiltered, and leave Play Mode / `refresh_unity` / `execute_menu_item` / `read_console` to `spike_qa_release` (`editor.lock`).
- **Owned / Allowed Files:**
  1. `Y:\Learn\ProjectTotNghiep\presentation layer\TheSpike\My project\Assets\Scripts\Feedback\BallFeedbackPresenter.cs` — **`[32000]` PRIMARY EDIT TARGET** (Iron Sphere Sprite, Sim-Unit Ribbon Trail, 48-Dot Attack Serve Preview + C++ RAM Tuning, Sonic Floor Waves, `15%` Tilt, Spike `km/h + m` HUD, 8-Ch Polyphonic SFX & Arena BGM)
  2. `Y:\Learn\ProjectTotNghiep\presentation layer\TheSpike\My project\Assets\Scripts\Simulation\BallShadowView.cs` — `[110]` Ball Ground Shadow
  3. `Y:\Learn\ProjectTotNghiep\presentation layer\TheSpike\My project\Assets\Scripts\Simulation\SimulationEntityReader.cs` — Read-only ball scaling reference (`0.36m` = `28.8 px`)
  4. `Y:\Learn\ProjectTotNghiep\presentation layer\TheSpike\My project\Assets\Editor\P04BallFeedbackAcceptanceTests.cs` — Contract test suite

## 2. ACTIVE TECHNICAL CONTRACTS & FORMULAS (`BallFeedbackPresenter.cs`, `v2.3.0`)
1. **Sim-Unit-First Rectangular Ribbon Trail & Persistence (`[Header("Trail")]`):**
   - All `[SerializeField]` trail fields are entered in **C++ Sim units**: `trailBaseWidth = 6.40f` (Sim `px` -> `/ 80f = 0.08m`), `trailBaseSpeed = 160.0f` (C++ `v0` -> `* 0.04f = 6.40 px/tick`), `trailSpeedMultiplier = 1.0f`, `minimumTrailSpeed = 0.50f` (`slowTrailWidth`/`fastTrailWidth` are NOT `[SerializeField]`; `showSimSpeedPopup = false`).
   - Uses `rawSimSpeed = Mathf.Abs(ball.ballSpeed)` directly from C++; rectangular corners (`numCapVertices = 0`, `numCornerVertices = 0`, `Constant(1f)`, `whiteTexture`); active whenever `ball.stateFrame != 0`; extends `trail.time` to `PausedTrailLifetimeExtension (3600f)` during slow-mo/pause until `serveOrReset`; `1.15m` jump-clear applies ONLY when `stateFrame == 0 || previousBall.stateFrame == 0`.
2. **48-Dot Attack Serve Trajectory Preview & Live C++ RAM Tuning (`Sim_GetAttackServeConfigPtr`):**
   - Pre-allocates 48 white-with-black-outline circle sprites (`P04_AttackServeDot_0..47`, `0.28f` outline) under a **1:1 scale sibling root `P04_AttackServeTrajectoryRoot`** (`sortingOrder >= 60, z = -0.5f`) so `ENTITY_BALL` scaling never shrinks them.
   - Active while `ball.stateFrame == 0 && trajA < -0.00001f` and (`player.finalIntent == 13` or holding `Bump`). Uses a zero-alloc **129-point 2D Parabolic Arc-Length Sampler** (`arcSampleSimX/Y/CumulativeLen`, uniform $\Delta s = \text{spacing}$) from ball center (`+size*0.5`) to `landingX`, scrolling left-to-right at `2.4 dots/s` when at max apex (`c >= maxC`).
   - `[Header("Attack Serve Trajectory Preview (Live C++ RAM Tuning)")]` (`attackServeBaseA, MaxA, BaseC, MaxC, TotalStep, TossV0` + `cppRamPointerAddress`) syncs directly with C++ RAM via `SpikeNativeBridge.TryRead/WriteAttackServeConfigFromRam` in `Start` & `OnValidate` and preserves tuned values across Play Mode restarts.
3. **100% 3x 3-Wave Sonic Ground Impact, `15%` (`13.5°`) Arena Tilt, Side-by-Side Spike HUD & 8-Ch Polyphonic Audio:**
   - Every `EmitGroundImpact` spawns 3 staggered sinusoidal sonic rings (`P04_GroundSonicWave_0..2`, `0.66m -> 9.75m`) and tilts `Camera.main` + `cachedTiltableTransforms` (**excluding `ENTITY_BALL`**) by `15%` (`13.5°`) around Z.
   - **Spike Speed & Height HUD:** Horizontal side-by-side blocks below top scoreboard (`km/h` `"Tốc Độ"` left + `m` `"Điểm chạm bóng"` right from `spikeContactHeight`, white w/ 8-way black outline), animating `0.0->0.1s` (`0%->80%` scale, `+22->+5 px`), `0.1->0.3s` (`80%->100%`, `+5->0 px`), `0.3->2.0s` hold, `2.0->2.35s` fade.
   - **8-Channel Polyphonic SFX:** Pre-allocated `sfxPolyphonicPool` (`SfxPolyphonyChannelCount = 8`, never calling `Stop()` on sibling sounds) + `BoomJump.wav` (`1.50s` core + `0.50s` raised-cosine decay tail).
4. **Hard Public API Invariants (`P04BallFeedbackAcceptanceTests.cs`):**
   - Preserve `GroundImpactEventCount`, `GroundImpactSoundCount`, `SpikeSoundCount`, `BumpSoundCount`, `SpikeSoundCountFor`, `BumpSoundCountFor`, `TrailClearCount`, `LastGroundImpactTick`, `LastImpactWorldPosition`, `Trail`, `ImpactParticles`, `AudioSource`, `HasBoundTable`, `ProceduralAudioReady`, `SpikeVolume`, `BumpVolume`, `GroundImpactVolume`, `IsGroundImpactTransition`, `IsSameSideFourthTouch`, `IsAcceptedActionStart`.

## 3. WORKFLOW & REPORT FORMAT (`<= 15` LINES)
- Put all tunables as `const` or `[SerializeField]` at class top; cache `Texture2D`/`Material`/`AudioClip`/pools in init only (`0 B` hot-loop GC).
- Return: `Task` & `FilesChanged` | `Before -> After` | `TestCase` | `Escalation` | `GameFeelPrompt` (`"I am spike_presentation_b, I need you test <what changed>, happen when <in-game trigger>."`).

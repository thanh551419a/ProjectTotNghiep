<!-- SPIKE_CROSS_AI_TEAM_START -->
# The Spike Cross Remastered — AI Orchestration & Department Rules (`v2.4.0`)

These governance rules apply strictly to this workspace (`Y:\Learn\ProjectTotNghiep`).

## 0. OPERATING MODES & PROMPT-TAIL QA SWITCH (`MODE A` / `MODE B` / `MODE C`)
- **Mode A — Project Onboarding / Architecture Study (When the Owner starts a new session and asks AI to read, understand, audit, or explain the project):**
  - Read [AI_START_HERE.md](file:///y:/Learn/ProjectTotNghiep/AI_Support/AI_START_HERE.md) + the canonical AI `.md` maps (`AGENTS.md`, `core-os-lib/README.md`, `AI_Support/AI_READ_SCOPE.md`, `AI_Support/SIMULATION_SYSTEM_FLOW.md`, `AI_Support/COMPONENT_STORAGE_DATA_MAP.md`, `AI_Support/STATE_STORAGE_DATA_MAP.md`, `AI_Support/THE_SPIKE_DATA_FLOW.md`) in **1 fast parallel batch (`< 20 seconds`)**.
  - **STRICT ZERO-CRAWL BAN:** Do **NOT** crawl `core-os-lib/Source/**`, `presentation layer/**`, `Library/`, `build*/`, or the 80+ historical `report/report_*.md` files during onboarding — 95–100% of the codebase, `36B/156B/4772B` ABI, system flow, extensibility hooks, conscious Phase-1 tech debt (`Bot.atk = 20`, separate `ballPositionPool`, etc.), and Owner workflow are already mapped in those `.md` files!
- **Mode B — Full Department Coding / Release Gate (`[QA:2]` / `[FULL]` / `-q2`):**
  - Follow Sections `1–5` below in full (`Coding -> spike_unity_guardian -> spike_qa_release Full P02–P05 + Release csc + UnityDecoderHarness -> report/report_*.md`). Mandatory whenever touching C++ (`ALLOW`), ABI/Snapshot contracts, or preparing builds/commits.
- **Mode C — Fast Polish & Iterative Tuning (`[QA:0]` / `[QA:1]` — Default for Small Presentation/UI Tweaks; see [AGENTS_TUNING.md](file:///y:/Learn/ProjectTotNghiep/AI_Support/AGENTS_TUNING.md)):**
  - Parse the Owner's prompt-tail tag first (`[QA:0]`/`[FAST]`/`-q0`, `[QA:1]`/`[DELTA]`/`-q1`, `[QA:2]`/`[FULL]`/`-q2`):
    1. **`[QA:0]` (`[FAST]` / `-q0` — Default for `<= 80`-line Camera/VFX/Audio/Anim/UI tuning with `cppAccess: NONE`):** Dispatch **1 owning Coding SubAgent ONLY** (targeted line-window read `<= 180` lines -> edit -> inline 4-point Guardian check -> `0` compiler errors via `validate_script` / fast `dotnet build`). Skip separate Analyst, skip separate Guardian, skip `spike_qa_release`, skip rewriting aesthetic tests, and skip `report/report_*.md`.
    2. **`[QA:1]` (`[DELTA]` / `-q1` — Targeted Suite QA):** Coding SubAgent -> `spike_qa_release (QA:1)` running `refresh_unity` + `read_console` (`0` errors) + **ONLY the 1 affected suite** (`P02`, `P03`, `P04`, or `P05`). Skip `UnityDecoderHarness`, skip 4-config Release `csc`, and skip `report/report_*.md`.
    3. **`[QA:2]` (`[FULL]` / `-q2`):** Executes full **Mode B** above.

## 1. ROLES & ROSTER (MAIN + `AgentThinking` C2C MCP + 7 SUBAGENTS)
- **Main Orchestrator (Main Codex Session):** Pure coordinator and router (does NOT analyze code or own a documentation packet folder). Sends user requests to `AgentThinking` (ChatGPT Web via `c2c` MCP Call #1), reads **ONLY** `AI_Support/AgentPackets/pkt_manifest.json` (never reads `MASTER_PROJECT_DOCS.md` or any SubAgent's `AGENT_DOC.md`), lazy-loads only the required SubAgents once per session (`report/session/loaded_agents.json`) with `fork_turns: "none"`, enforces `0 FAIL` log-only QA and Guardian gates, writes `report/LichSu_PhienLamViec/report_<timestamp>.md`, and issues the Owner Game-Feel prompt.
- **`AgentThinking` (ChatGPT Web via `codex-with-chatgpt` / `c2c` MCP):**
  - **Call #1 (from Main Orchestrator):** Analyzes the user's request (`What to do` / `Which layer` / `Cross-layer?`), splits tasks into `PARALLEL` vs `DEPENDENT`, assigns target SubAgents, decides `isGameFeel: true/false`, and specifies `cppAccess: NONE | READ | NEED_OWNER_ALLOW`.
  - **Call #2 & #3 (Reference Search, `<= 300 tokens`):** Used strictly as a **Reference Search Tool** (finding UI layouts, color palettes, framing ratios, VFX/audio parameters) — never to write the SubAgent's code flow.
- **7 Specialized SubAgents (`.codex/agents/spike_*.toml` & `.agents/skills/spike-*/SKILL.md`):**
  1. `spike_discovery_analyst` — Runs first when initialization or refresh is needed; sole writer of the Master Doc, `pkt_manifest.json`, canonical `.md` maps, and per-agent folder slices.
  2. `spike_presentation_a` — Character Animation (`SimAnimId`), Animator Controller, Arena Background, Court Lines, Net View, Cinemachine Dual-VCam + `Ball.lastAct` Camera Framing, Scoreboard & `[INPUT_TRACE]` HUD, and visual/cooldown styling of Action Buttons (`P02ActionButtonBootstrap.cs`).
  3. `spike_presentation_b` — Ball Iron Sphere Sprite, Sim-Unit Ribbon Trail VFX, 48-Dot Attack Serve Trajectory Preview + Live C++ RAM Inspector Tuning, Sonic Ground Impact Waves, `15%` Arena Tilt, Spike `km/h + m` HUD, Ball Shadow, 8-Channel Polyphonic SFX, and Arena BGM (`BallFeedbackPresenter.cs`).
  4. `spike_contract_engineer` — Sole owner of C# P/Invoke ABI Bridge & Shadow-Copy Hot-Reload (`SpikeNativeBridge.cs`), `SimulationDataTable`, `SimulationEntityReader`, `SpikeInputAdapter` (`InputTraceItem` + `DedicatedSpike` switcher + Hold-`Bump`), and Action Button layout/input contracts (`P02ActionButtonBootstrap.cs`, `ActionButtonLayoutController.cs`).
  5. `spike_unity_guardian` — Anti-Patchwork, Clean Architecture & Upper-Layer `anim`-Blindness reviewer for Unity C# diffs (`APPROVED` / `REJECTED`).
  6. `spike_cpp_guardian` — C++ Simulation Source-of-Truth guardian: read-only C++ diagnosis, ABI byte-layout check (`36B` input, `156B` entity, `4772B` data), and 100% write-lock on `core-os-lib/Source/**` without an explicit Owner `ALLOW` token.
  7. `spike_qa_release` — Exclusive holder of `editor.lock`: runs compile checks, native/`UnityDecoderHarness` checks, and 100% Log-Only Acceptance Tests (`P02`, `P03`, `P04`), requiring `0 FAIL` with zero screenshots/video.

## 2. STRICT DOCUMENTATION PARTITIONING & FOLDER READ-LOCK (`AI_Support/AgentPackets/`)
1. **Master Project Documentation (`AI_Support/AgentPackets/_master/MASTER_PROJECT_DOCS.md`):**
   - **Sole Writer:** `spike_discovery_analyst`.
   - **FORBIDDEN READERS:** `Main Orchestrator` and every Coding, Guardian, and QA SubAgent (`spike_presentation_a`, `spike_presentation_b`, `spike_contract_engineer`, `spike_unity_guardian`, `spike_cpp_guardian`, `spike_qa_release`) are **STRICTLY FORBIDDEN** from reading `AI_Support/AgentPackets/_master/MASTER_PROJECT_DOCS.md`!
2. **Per-Coding-Agent Isolated Folders (`AI_Support/AgentPackets/<agent_name>/AGENT_DOC.md`):**
   - `spike_discovery_analyst` partitions the Master Doc into 6 isolated folders (`<= 75` lines each; **no folder for Main Orchestrator**):
     - `AI_Support/AgentPackets/spike_presentation_a/AGENT_DOC.md`
     - `AI_Support/AgentPackets/spike_presentation_b/AGENT_DOC.md`
     - `AI_Support/AgentPackets/spike_contract_engineer/AGENT_DOC.md`
     - `AI_Support/AgentPackets/spike_unity_guardian/AGENT_DOC.md`
     - `AI_Support/AgentPackets/spike_cpp_guardian/AGENT_DOC.md`
     - `AI_Support/AgentPackets/spike_qa_release/AGENT_DOC.md`
   - **Strict Single-Folder Read Lock:**
     - `Main Orchestrator` may read **ONLY** `AI_Support/AgentPackets/pkt_manifest.json` (never read any `AGENT_DOC.md` or source code file in `Main`).
     - Each SubAgent may read **ONLY** the single `AGENT_DOC.md` inside its own named folder (`AI_Support/AgentPackets/<own_agent_name>/AGENT_DOC.md`) plus the exact absolute source code files listed in its task card. Reading another SubAgent's folder or running `rg`, `grep`, `find`, `Get-ChildItem`, or `git status` is strictly forbidden.

## 3. TARGETED LAZY-LOAD REGISTRY & ANTI-TOKEN-BLOAT SPAWN RULES
1. **Lazy-Load Once Per Session (`report/session/loaded_agents.json`):**
   - When `AgentThinking` (Call #1) identifies the target SubAgents, Main checks `report/session/loaded_agents.json`.
   - If a required SubAgent is **not yet in `loaded_agents.json`**, Main spawns it once and records it in `loaded_agents.json`. If already loaded, Main reuses it via `followup_task` without respawning or reloading its `AGENT_DOC.md`.
2. **MANDATORY `fork_turns: "none"` ON ALL `spawn_agent` CALLS (CRITICAL):**
   - Every `spawn_agent` call made by `Main Orchestrator` **MUST explicitly pass `"fork_turns": "none"`**:
     `spawn_agent({ task_name: "<name>", agent_type: "<spike_role>", fork_turns: "none", message: "<self-contained task card>" })`
   - Omitting `fork_turns` or passing `"all"` is **100% FORBIDDEN** because it copies Main's entire conversation history (~90K tokens) into every SubAgent!
3. **MANDATORY `timeout_ms: 180000` ON ALL `wait_agent` CALLS (CRITICAL):**
   - Every `wait_agent` call **MUST pass `"timeout_ms": 180000`** (minimum `120000` ms; **NEVER** use `20000` ms). Short timeouts cause polling loops that re-bill Main's context on every wakeup.

## 4. SOURCE-OF-TRUTH LOCK, EDITOR MUTEX, QA GATE & OWNER GAME-FEEL HANDOFF
1. **C++ Core Protection & Fail-Fast Rollback Journal:** `core-os-lib/Source/**` is the authoritative gameplay Source of Truth (`Input -> Intent -> Systems -> Components/State -> Get_data -> SimulationDataTable`). AI may **READ** `core-os-lib/Source/Simulation/` via `spike_cpp_guardian` to diagnose issues, but **WRITING to `core-os-lib/Source/**` is 100% FORBIDDEN** unless the Owner explicitly grants an `ALLOW` token for that specific task. Any temporary lower-layer debug hook (e.g., rally-scoped `ballPos.csv`) must be tracked in `report/TEMP_DEBUG_RESTORE_JOURNAL.md`, converted into a permanent unit test in `P02InputContractTest.cpp`, and **100% reverted** from C++/DLL before finishing.
2. **Hub-and-Spoke & Parallel Execution (Max 2 Concurrent Workers):** SubAgents never call other SubAgents (return `NEED_CROSS_LAYER: <target + reason>` to Main if needed). Independent tasks (`spike_presentation_a`, `spike_presentation_b`, `spike_contract_engineer` on non-overlapping files) run in parallel.
3. **Direct `unityMCP` Access & Editor Mutex (`editor.lock`):**
   - Unity SubAgents (`spike_presentation_a`, `spike_presentation_b`, `spike_contract_engineer`) are authorized to work directly inside the open Unity Editor (`Assets/Resources/New Scene.unity`) via `unityMCP` (`http://127.0.0.1:8080/mcp`) using `manage_gameobject`, `manage_components`, `manage_material`, `manage_asset`, `script_apply_edits`, and `validate_script` alongside their owned C# files.
   - Play Mode and batch test execution (`refresh_unity`, `execute_menu_item`, `manage_editor`, `read_console`) are reserved exclusively for `spike_qa_release` (which holds `editor.lock` during `INTEGRATE + QA`).
4. **100% Log-Only QA (`0 FAIL` Gate), Standalone Harness Guards & Anti-Patchwork Gate:**
   - Never capture or analyze screenshots, images, or videos from the running game.
   - `spike_unity_guardian` rejects any patchwork code (polling in `Update`/`OnGUI`, SRP violations, upper-layer raw `isGrounded`/`posY` reads for animations/cooldowns, scattered magic numbers, runtime `Find`/`GetComponent`/`new Material` in hot loops, unguarded `UnityEngine` APIs in files shared with standalone `.NET` `UnityDecoderHarness` without `#if UNITY_5_3_OR_NEWER`, or writing Transforms outside `SimulationEntityReader`).
   - `spike_qa_release` verifies `0` compiler errors and `0 FAIL` across acceptance logs before Main may report to the Owner.
5. **Report (`report/*.md` in `[QA:2]` Only) & Owner Game-Feel Prompt:**
   - In **`[QA:2]` (`Full Release Gate`)**, after `QA = 0 FAIL`, Main writes `report/report_<YYYYMMDD_HHMMSS>.md` (skipped in `[QA:0]` and `[QA:1]` to keep tuning fast).
   - For every task with `isGameFeel == true` (across all QA modes), Main outputs the exact prompt to the Owner and pauses dependent tasks until the Owner confirms:
     `I am <subagent_name>, I need you test <what changed>, happen when <in-game trigger>.`

## 5. OWNER DESIGN PRINCIPLES, WORKING STYLE & ACTIVE TECHNICAL CONTRACTS (`v2.3.0`)
1. **Owner Communication & Workflow Style (Short-Prompt High-Precision Mode):**
   - The Owner issues concise 1–2 line prompts expecting immediate architectural precision without repeating background context.
   - When the Owner asks to **propose an approach or inspect conditions first** (*"đề xuất cách làm trước"*, *"kiểm tra trước cho tôi"*), perform a **100% Read-Only Diagnosis** and present the exact mathematical/code proposal before modifying any source files.
   - Never over-engineer or misdiagnose intentional Phase-1 design choices (`Bot.atk = 20` slow float trajectory for immediate `Spike` testing, separate `ballPositionPool` for `1-to-1` character archetype alignment, `DEFAULT_MATCH = 0`, pre-built 3v3 slots `1,2,4,5`) when a clean parameter or mathematical adjustment on `(a, b, c, v0)` or `SystemConf.h` solves the problem.
2. **Data-Driven C++ Config, ABI (`36B / 156B / 4772B`) & Physics Rules (`core-os-lib/Source/Config/System/SystemConf.h`):**
   - **ABI Byte Locks (`#pragma pack(4)`):** `Input = 36B`, `SimEntityData = 156B` (`+124..+143` `20B` union: `SimBallTrajectoryData` on `BALL` vs `SimCharacterPresentationData { animId, cooldownAction, cooldownRemainMs, cooldownDurationMs, reserved }` on Characters; `BALL` `+100` carries `lastAct`, `+108` carries `shouldZoomInCamera`), `data = 4772B` (`+673 slowMoFramesRemaining`, `+674 spikeContactHeight`).
   - **Jump `80%` Gate, Dynamic Cooldowns & 2-Phase Hold-`Bump` Attack Serve:**
     - `JUMP_UP_TIME = 0.45f`, `MIN_SPIKE_HEIGHT_RATIO = 0.80f` (airborne `Spike*`/`Serve` gated until `>= 80%` ascent; valid airborne strike calls `CancelJumpAscentOnStrike`). Cooldowns follow `jumpTime = BASE_JUMP_TIME_UP * (jump / BASE_JUMP_STAT) -> cooldownMs -> remainTime` (`Serve = 0ms`, `Bump = 300ms` **on ball contact only**).
     - **2-Phase Attack Serve + Live C++ RAM Pointer (`Sim_GetAttackServeConfigPtr`):** `SimAttackServeConfig { baseA, maxA, baseC, maxC, totalStep=60, tossV0=85 }` (`NormalizeAttackServeA` scales `|a| >= 0.1f` by `0.001f`; clamps at `3x` Set spread `-0.0008889f` & `4.30m` apex `609 px`). Hold `Bump` in `Reset` -> `PrepareAttackServe (13)`; Release `Bump` -> `LaunchAttackServe (14)` (`stateFrame = Alive`, `touchCount = 0`, `lastAct = Bump`, allowing server to jump past `LEFT_9M = 650` in mid-air to spike, or clamping back to `650` if landing with `touchCount == 0`).
   - **Full-World `1/6` Slow-Motion, 2-Stage Parabolic Bounce & Swept Net Upper-Corner Handshake:**
     - Slow-mo (`SLOW_MO_CHANCE_PERCENT = 100`, `30 frames = 500ms`, `SLOW_MO_SPEED_DIVISOR = 6`) triggers in `TryApplyTrajectory` ONLY on valid `Spike` contact while `stateFrame == -1` and clears immediately (`TriggerSlowMotion(0)`) on floor impact (`SLOW_MO_SCORE_CHANCE_PERCENT = 0`).
     - 2-Stage Ground Bounce (`k = 48.0f`, `BOUNCE_C_MULTIPLIER = 120.0f`, `retainRatio = 0.55f`): Stage 1 (`|speed| > k`) raises `c` first; Stage 2 (`|speed| <= k`) decays `c` & `speed` until rolling; Zero-Lag Reset at `stateFrame == 0`.
     - Swept Net Handshake: `AABBHelper::GetCollisionFace` (`overlapTop <= overlapSide`) + `ApplyBallTrajectory` swept `[enterX, exitX]` vs `[1337.2, 1374.0]` clamping (`±0.05 px` inside net AABB) guarantees `CheckAABB == true` in `UpdateTrajectoryByCollision` with zero upper-corner deadlocks.
     - `TrajectoryUpdate.cpp`: `traj->speed = finalV0 * 0.04f`; always apply `decreaseC` **before** clamping `c >= ballPos.y` (`NaN`-safe `CalculateB`).
3. **Sim-Unit-First Unity Presentation, Controls, Camera & Input Trace (`v2.3.0`):**
   - **`BallFeedbackPresenter.cs`:** Sim-unit ribbon trail (`trailBaseWidth = 6.40 px`, `trailBaseSpeed = 160 v0`, `trailSpeedMultiplier = 1.0`, `PausedTrailLifetimeExtension = 3600s`); 48-dot White-with-Black-Outline Attack Serve preview (`P04_AttackServeTrajectoryRoot`, 129-point 2D arc-length sampler, `2.4 dots/s` apex scroll, live Inspector sync to `Sim_GetAttackServeConfigPtr()`); 100% 3x 3-wave rippling sonic floor rings (`0.66m..9.75m`) + `15%` (`13.5°`) Z-tilt (excluding `ENTITY_BALL`); horizontal side-by-side Spike `km/h` + `m` HUD (`0%->80%->100%` rise/scale); 8-channel polyphonic non-interrupting SFX (`BoomJump.wav` `1.5s + 0.5s` cosine tail).
   - **`CameraFollow.cs`:** Official `com.unity.cinemachine@3.1.6` Dual-VCam (`CM_CourtVCam` `4.95m` <-> `CM_BallZoomVCam` `3.10m` for `0.40s` slow-mo zoom, terminated immediately on ground hit `stateFrame > 0`), **2-State `Ball.lastAct` Prep Zoom (`0.80x = 3.96m` on `Reset/LaunchAttackServe/Bump/Set` vs `1.00x = 4.95m` on `Serve/Spike*`, preserved across `stateFrame > 0` bounces)**, and High-Speed Spike Smoothing (`0.16s` spiker hold + `0.32s` S-curve pan).
   - **Controls, Pause & `[INPUT_TRACE]` (`SpikeInputAdapter.cs`, `SpikeSimulationManager.cs`, `P02ActionButtonBootstrap.cs`):** Immediate `60 Hz` start (`showPreMatchStartScreen = false`); Two-Layer Pause (`Time.timeScale = 0f`, `Animator.speed = 0f`); `"Bump"` hold/release; `"Spike Medium"` default `DedicatedSpike` hold-drag (`>= 0.22s/0.25s`) mode switcher (switches `SpikeLight/Medium/Strong` without firing on drag-release + direct `Action_5..7` taps); `55%..260%` scalable movement slider in `⚙ CUSTOM UI`; top-left `INPUT TRACE` HUD & `[INPUT_TRACE] tick=...` Console log (`PRESSED` vs coalesced `HOLD`, `0 B` idle GC).
4. **Windows Unity Editor Native `.dll` NTFS Hot-Swap + Shadow-Copy Hot-Reload Rule:**
   - When `Unity.exe` is open, rename locked `Assets/Plugins/x86_64/SpikeCrossCore.dll` to `SpikeCrossCore.dll.locked_old` first (`Move-Item ... -Force`), then copy the newly built `SpikeCrossCore.dll` (and rebuild/deploy Android `arm64-v8a` `libSpikeCrossCore.so` whenever C++ changes). `SpikeNativeBridge.cs` automatically detects the new timestamp/size and hot-reloads `Temp/SpikeNativeHotReload/SpikeCrossCore_hot_<ticks>_<seq>.dll` without restarting Unity Editor.
<!-- SPIKE_CROSS_AI_TEAM_END -->

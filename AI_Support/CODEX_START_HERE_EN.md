# CODEX QUICK START — THE SPIKE CROSS REMASTERED (`v2.4.0`)

**Updated:** `2026-12-07` | **Version:** `2.4.0`

## 0. Operating Modes & Prompt-Tail QA Switch (`Mode A` / `Mode B` / `Mode C`)
- **Mode A — Architecture Onboarding (When the Owner starts a new session and asks AI to read/understand/explain the project):**
  - Read [AI_START_HERE.md](file:///y:/Learn/ProjectTotNghiep/AI_START_HERE.md) + the canonical root `.md` maps (`AGENTS.md`, `core-os-lib/README.md`, `AI_READ_SCOPE.md`, `SIMULATION_SYSTEM_FLOW.md`, `COMPONENT_STORAGE_DATA_MAP.md`, `STATE_STORAGE_DATA_MAP.md`, `THE_SPIKE_DATA_FLOW.md`) in **1 parallel turn (`< 20s`)**.
  - **DO NOT** crawl `core-os-lib/Source/**`, `presentation layer/**`, `Library/`, `build*/`, or `report/report_*.md` during onboarding!
- **Mode B — Full Department Release Gate (`[QA:2]` / `[FULL]` / `-q2`):**
  - `Main Orchestrator` reads **ONLY** [AGENTS.md](file:///y:/Learn/ProjectTotNghiep/AGENTS.md) and [pkt_manifest.json](file:///y:/Learn/ProjectTotNghiep/docs/AgentPackets/pkt_manifest.json). Never run `rg`, `grep`, `find`, or `Get-ChildItem`, and **NEVER** read `MASTER_PROJECT_DOCS.md` or any SubAgent's `AGENT_DOC.md` inside `Main Orchestrator`.
- **Mode C — Fast Polish & Iterative Tuning (`[QA:0]` / `[QA:1]` — see [AGENTS_TUNING.md](file:///y:/Learn/ProjectTotNghiep/AGENTS_TUNING.md)):**
  - **`[QA:0]` (`[FAST]` / `-q0`, default for small Presentation/Camera/VFX/Audio/UI tuning):** Dispatch **1 Coding SubAgent ONLY** -> targeted line-window edit -> inline Guardian self-check -> `validate_script` / fast compile (`0` errors). Skip separate Guardian, skip `spike_qa_release`, skip aesthetic test rewrites, skip `report_*.md`.
  - **`[QA:1]` (`[DELTA]` / `-q1`):** Coding SubAgent -> `spike_qa_release (QA:1)` running `refresh_unity` + **ONLY the 1 affected suite** (`P02`/`P03`/`P04`/`P05`). Skip `UnityDecoderHarness`, 4-config Release `csc`, and `report_*.md`.

## 1. Documentation & Folder Read-Lock (`docs/AgentPackets/`)
1. **Master Project Documentation (Restricted):**
   - `docs/AgentPackets/_master/MASTER_PROJECT_DOCS.md` is written **exclusively** by `spike_discovery_analyst`.
   - **`Main Orchestrator` and all Coding, Guardian, and QA SubAgents are STRICTLY FORBIDDEN from reading `docs/AgentPackets/_master/MASTER_PROJECT_DOCS.md`.**
2. **Per-Coding-Agent Isolated Folders (`<= 75` lines each; No Folder for Main Orchestrator):**
   - `Main Orchestrator` reads **ONLY** `docs/AgentPackets/pkt_manifest.json`.
   - Every SubAgent reads **ONLY** its own `AGENT_DOC.md` inside its dedicated folder:
     - `spike_presentation_a` -> `docs/AgentPackets/spike_presentation_a/AGENT_DOC.md`
     - `spike_presentation_b` -> `docs/AgentPackets/spike_presentation_b/AGENT_DOC.md`
     - `spike_contract_engineer` -> `docs/AgentPackets/spike_contract_engineer/AGENT_DOC.md`
     - `spike_unity_guardian` -> `docs/AgentPackets/spike_unity_guardian/AGENT_DOC.md`
     - `spike_cpp_guardian` -> `docs/AgentPackets/spike_cpp_guardian/AGENT_DOC.md`
     - `spike_qa_release` -> `docs/AgentPackets/spike_qa_release/AGENT_DOC.md`

## 2. Anti-Token-Bloat Spawn & Wait Rules (MANDATORY)
1. **Always pass `fork_turns: "none"` in `spawn_agent`:**
   - Every `spawn_agent` call MUST pass `"fork_turns": "none"` (`spawn_agent({ task_name, agent_type, fork_turns: "none", message })`) so SubAgents never inherit Main's conversation history.
2. **Always pass `timeout_ms: 180000` in `wait_agent`:**
   - Every `wait_agent` call MUST pass `"timeout_ms": 180000` (3 minutes; never `20000` ms) to avoid 20-second polling wakeups.

## 3. Execution Flow (Every Task Session)
1. **Proposal-First Check:** If the Owner asks to inspect or propose first (*"đề xuất cách làm trước"*, *"kiểm tra trước cho tôi"*), run a **100% Read-Only Diagnosis** and present the math/code plan before any source edit.
2. **Discovery Check:** If `AI_Support/AgentPackets/_master/MASTER_PROJECT_DOCS.md` and all 6 `AI_Support/AgentPackets/<agent>/AGENT_DOC.md` folders already exist at `v2.3.0`, skip discovery; otherwise run `spike_discovery_analyst` first.
3. **`AgentThinking` Call #1 (`$codex-with-chatgpt`):** Main runs a single `c2c doctor` check and sends the Owner's request to `AgentThinking` (or immediately uses the manifest-validated fallback if no ChatGPT Web conversation is bound — never retry unavailable browser tools).
4. **Targeted Lazy-Load (`report/session/loaded_agents.json`):** Main spawns ONLY the required SubAgents with `fork_turns: "none"` and records them in `loaded_agents.json`. Reuse already-loaded agents via `followup_task`.
5. **Parallel Work & Direct `unityMCP`:** Non-overlapping Coding SubAgents (`spike_presentation_a`, `spike_presentation_b`, `spike_contract_engineer`) work in parallel via `unityMCP` (`manage_gameobject`, `manage_components`, `manage_material`, `manage_asset`, `script_apply_edits`, `validate_script`) and return a `<= 15`-line report.
6. **Guardian + Log-Only QA Gate (`0 FAIL`):**
   - Run `Tools/scripts/ai_guard_and_report.ps1 -Action core_guard` (`0` unauthorized changes in `core-os-lib/Source/**`; if `ALLOW` was granted, rebuild both Windows `.dll` via NTFS hot-swap + Android `arm64-v8a` `.so`).
   - Verify Unity Clean Architecture, `#if UNITY_5_3_OR_NEWER` harness guards, and `anim`-only blindness via `spike_unity_guardian` (`fork_turns: "none"`).
   - `spike_qa_release` (`fork_turns: "none"`) acquires `editor.lock`, verifies `0` compiler errors, runs `P02InputContractTest` / `UnityDecoderHarness` / `P02`–`P04` menu tests via Console logs only (zero screenshots/video).
7. **Report (`report/LichSu_PhienLamViec/report_<timestamp>.md`) & Owner Game-Feel Gate:**
   - Main writes `report/LichSu_PhienLamViec/report_<YYYYMMDD_HHMMSS>.md` and outputs for `isGameFeel == true`:
     `I am <subagent_name>, I need you test <what changed>, happen when <in-game trigger>.`

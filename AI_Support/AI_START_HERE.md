# AI_START_HERE — Fast 1-Turn Onboarding & Routing Index (`v2.3.0`)

**Project:** `ProjectTotNghiep` — **The Spike Cross Remastered** | **Updated:** `2026-11-25` | **Version:** `2.3.0`

This entrypoint lets any brand-new AI session reach **95–100% architectural and contract mastery in `< 20 seconds` (1 parallel read turn)** with **ZERO source-tree crawling** and **ZERO historical report scanning**.

---

## 1. Choose Your Operating Mode Immediately

### Mode A — Project Onboarding / Architecture Study / Read-Only Consultation
Use **Mode A** when the Owner starts a new session and asks you to *read, understand, explain, audit, or propose a design* for the project:
1. **Read ONLY these 8 canonical Markdown files in ONE parallel batch:**
   - [AI_START_HERE.md](file:///y:/Learn/ProjectTotNghiep/AI_Support/AI_START_HERE.md) — This index & operating mode router.
   - [AGENTS.md](file:///y:/Learn/ProjectTotNghiep/AGENTS.md) — Supreme governance, C++ Source-of-Truth lock, Owner workflow, and active tuning rules.
   - [core-os-lib/README.md](file:///y:/Learn/ProjectTotNghiep/core-os-lib/README.md) — Foundational C++ simulation philosophy, chunk model, and prototype vs. bug rules.
   - [AI_READ_SCOPE.md](file:///y:/Learn/ProjectTotNghiep/AI_Support/AI_READ_SCOPE.md) — **Complete `v2.3.0` Technical Blueprint** (C-ABI byte map, C++ file/system map, conscious Phase-1 tech debt, Unity ExecutionOrder & SoA table map, ignore list).
   - [SIMULATION_SYSTEM_FLOW.md](file:///y:/Learn/ProjectTotNghiep/AI_Support/SIMULATION_SYSTEM_FLOW.md) — Exact 16-step `SimulationRuntime::Update` tick pipeline, slow-mo gate, 2-phase Attack Serve, swept net collision, and 2-stage ground bounce.
   - [COMPONENT_STORAGE_DATA_MAP.md](file:///y:/Learn/ProjectTotNghiep/AI_Support/COMPONENT_STORAGE_DATA_MAP.md) — Field-by-field ECS `ComponentStorage` (9 pools), `IntentStorage` (3 pools), `1-to-1` archetype layout, and `20B` ABI union.
   - [STATE_STORAGE_DATA_MAP.md](file:///y:/Learn/ProjectTotNghiep/AI_Support/STATE_STORAGE_DATA_MAP.md) — Match/Rally/Ball state machines (`stateFrame`, `lastAct`, `shouldZoomInCamera`, cooldowns, formation).
   - [THE_SPIKE_DATA_FLOW.md](file:///y:/Learn/ProjectTotNghiep/AI_Support/THE_SPIKE_DATA_FLOW.md) — End-to-end `UI -> Get_data(36B) -> C++ ECS -> 4772B Snapshot -> Unity Micro-Consumers` flow.
   *(Optional: read [THE_SPIKE_NATIVE_API.md](file:///y:/Learn/ProjectTotNghiep/AI_Support/THE_SPIKE_NATIVE_API.md) only if working on API v2 JSON snapshots, `SimSchema.h`, or `UnityDecoderHarness`.)*
2. **STRICT ZERO-CRAWL RULE DURING ONBOARDING:**
   - **DO NOT** run `rg`, `grep`, `find`, or `Get-ChildItem` across `core-os-lib/Source/**` or `presentation layer/**`.
   - **DO NOT** read `Library/`, `Temp/`, `core-os-lib/build*/`, `ThirdParty/`, `Release/`, `Tài liệu/`, or the 130+ historical `report/LichSu_PhienLamViec/report_*.md` files. Everything settled across those sessions is already distilled into the 8 files above.

### Mode B — Multi-Agent Coding / QA Task Execution (`AGENTS.md` Department Protocol)
Use **Mode B** when executing implementation, bug-fix, or QA tasks under the multi-agent department rules:
- **Main Orchestrator:** Reads **ONLY** [AGENTS.md](file:///y:/Learn/ProjectTotNghiep/AGENTS.md) + [pkt_manifest.json](file:///y:/Learn/ProjectTotNghiep/AI_Support/AgentPackets/pkt_manifest.json). Never reads `MASTER_PROJECT_DOCS.md`, never reads any SubAgent's `AGENT_DOC.md`, and never scans source files directly.
- **Lazy-Loaded SubAgents (`fork_turns: "none"`, `timeout_ms: 180000`):** Each SubAgent (`spike_presentation_a`, `spike_presentation_b`, `spike_contract_engineer`, `spike_unity_guardian`, `spike_cpp_guardian`, `spike_qa_release`) reads **ONLY** its own isolated `< 75`-line slice at `AI_Support/AgentPackets/<agent_name>/AGENT_DOC.md` plus the exact owned source files in its task card.

---

## 2. Executive Snapshot of the System (`v2.3.0`)

- **Core Identity:** Engine-independent **C++20 ECS Volleyball Simulation Runtime** (`core-os-lib/Source/`) paired with a **Unity 6 (`6000.5.8f1` URP) Cross-Platform Presentation Client** (`presentation layer/TheSpike/My project/`).
- **Verified Throughput Benchmark:** Headless C++ core simulates **`10,000` concurrent matches for `5s` at `200+ ticks/s` (`> 2,000,000` simulation steps/sec) in `~400 MB RAM` and `~20% CPU`**.
- **Cross-Platform Store Binaries:** Identical C++ simulation source (`SpikeSimObjects` in `core-os-lib/Source/Simulation/CMakeLists.txt`) compiles to `SpikeCrossCore.dll` (Windows `x86_64`) and `libSpikeCrossCore.so` (Android `arm64-v8a`, packaged inside `.apk` running at deterministic `60 FPS`), with a 3-level AI opponent model feeding `CharacterIntent` and Firebase telemetry boundaries.
- **3-Person Fault-Tolerant Team Topology:**
  1. **Core / Client (Owner):** C++20 ECS Core + C-ABI + Unity 6 Client — **100% standalone shippable** offline/PvE game without waiting on external modules.
  2. **Server:** Authoritative frame-pipelined multiplayer wrapper (`Input -> Sim -> Snapshot`).
  3. **AI:** 3-level opponent policy (`Observation / Rally CSV -> Policy -> CharacterIntent`).
- **Unidirectional Authority Invariant:**
  `UI / Keyboard / AI -> Input (36B) -> CharacterIntent -> C++ ECS Systems (60 Hz) -> Authoritative Components/State -> NativeSimData (4772B, 4x 156B Entities) -> SimulationDataTable -> Unity Micro-Consumers`
  Unity **never** computes gameplay physics, trajectories, hit legality, cooldown truth, or scores.

---

## 3. Canonical Documentation Suite Map

| File | Scope & Role | Reader Policy |
|---|---|---|
| [AI_START_HERE.md](file:///y:/Learn/ProjectTotNghiep/AI_START_HERE.md) | 1-turn onboarding index & Mode A / Mode B router | Onboarding AI (Mode A) |
| [AGENTS.md](file:///y:/Learn/ProjectTotNghiep/AGENTS.md) | Department rules, C++ write-lock, Owner style & active tuning rules | All sessions |
| [CODEX_START_HERE_EN.md](file:///y:/Learn/ProjectTotNghiep/CODEX_START_HERE_EN.md) | Compact Mode B orchestrator quick-start & spawn/wait gates | Main Orchestrator |
| [core-os-lib/README.md](file:///y:/Learn/ProjectTotNghiep/core-os-lib/README.md) | Owner's handwritten C++ simulation design & chunk lifecycle philosophy | Onboarding AI (Do NOT edit) |
| [AI_READ_SCOPE.md](file:///y:/Learn/ProjectTotNghiep/AI_READ_SCOPE.md) | Complete `v2.3.0` C-ABI byte map, C++ & Unity file maps, conscious tech debt | Onboarding AI / Targeted lookup |
| [SIMULATION_SYSTEM_FLOW.md](file:///y:/Learn/ProjectTotNghiep/SIMULATION_SYSTEM_FLOW.md) | `Get_data` C-ABI lifecycle & 16-step `SimulationRuntime::Update` order | Onboarding AI / C++ trace |
| [COMPONENT_STORAGE_DATA_MAP.md](file:///y:/Learn/ProjectTotNghiep/COMPONENT_STORAGE_DATA_MAP.md) | Exhaustive ECS pool & `IntentStorage` field inventory (`80 px = 1m`) | Onboarding AI / Data lookup |
| [STATE_STORAGE_DATA_MAP.md](file:///y:/Learn/ProjectTotNghiep/STATE_STORAGE_DATA_MAP.md) | `BallGamePlayState`, `MatchState`, `RallyState` & action transitions | Onboarding AI / State lookup |
| [THE_SPIKE_DATA_FLOW.md](file:///y:/Learn/ProjectTotNghiep/THE_SPIKE_DATA_FLOW.md) | Visual C++ <-> Unity ExecutionOrder & data-table pipeline diagram | Onboarding AI |
| [THE_SPIKE_NATIVE_API.md](file:///y:/Learn/ProjectTotNghiep/THE_SPIKE_NATIVE_API.md) | Native API v2 JSON snapshot (`Sim_GetSnapshotJson`) & schema contract | Conditional (JSON / Diagnostics) |
| [pkt_manifest.json](file:///y:/Learn/ProjectTotNghiep/docs/AgentPackets/pkt_manifest.json) | Machine-readable agent ownership & active `v2.3.0` technical contracts | Main Orchestrator (Mode B) |
| `docs/AgentPackets/<agent>/AGENT_DOC.md` | 6 isolated `< 75`-line per-department packets (`_master` is writer-only) | Respective SubAgent only |

---

## 4. Critical Rules Every New Session Must Respect First

1. **Owner Workflow (Short-Prompt High-Precision Mode):** When the Owner says *"đề xuất cách làm trước"* or *"kiểm tra trước cho tôi"*, perform a **100% Read-Only Diagnosis** and present the exact math/code proposal before editing any file.
2. **100% C++ Core Write-Lock:** `core-os-lib/Source/**` is write-locked unless the Owner explicitly grants an `ALLOW` token for that specific task.
3. **Never Misdiagnose Intentional Phase-1 Choices as Bugs:** `Bot.atk = 20` (slow float ball for immediate `Spike` testing), separate `ballPositionPool` (`1-to-1` character archetype alignment), `DEFAULT_MATCH = 0`, `TestTrajectory`, and pre-built 3v3 slots (`1, 2, 4, 5`) are **deliberate** — see `AI_READ_SCOPE.md §4` before flagging anything!
4. **Zero-Screenshot `0 FAIL` QA & Game-Feel Handoff:** Never capture screenshots/videos from the running game; verify via compiler + log-only acceptance suites (`P02`, `P03`, `P04`, `UnityDecoderHarness`, `P02InputContractTest`) and emit the mandatory Owner Game-Feel prompt when `isGameFeel == true`.

---

## 5. Quick Reference Cheat-Sheet (Coordinates, ABI & QA)

- **World & Court Geometry (`80 px = 1.00 m`):**
  - Floor `MIN_Y = 265.0 px` (`0.00 m` in Unity Y); Net center `NET_X = 1370.0 px` (`0.00 m` in Unity X; Net AABB `(1366, 265)` size `8x224 px` = `0.10x2.80 m`).
  - Court bounds: `LEFT_9M = 650`, `LEFT_3M = 1130`, `RIGHT_3M = 1610`, `RIGHT_9M = 2090`; Player `40x160 px` (`0.50x2.00 m`), Opponent `40x120 px` (`0.50x1.50 m`), Ball `28.8x28.8 px` (`0.36x0.36 m`).
  - Unity conversion (`CourtGeometry`): `xUnity = (xSim - 1370) / 80`, `yUnity = (ySim - 265) / 80`.
- **C-ABI Locks (`#pragma pack(4)`):**
  - `Input / NativeSimInput = 36B` | `SimEntityData / NativeSimEntity = 156B` (`+124..+143` `20B` Trajectory\|CharPresentation union; `BALL +100=lastAct, +108=shouldZoomInCamera`) | `data / NativeSimData = 4772B` (`+673 slowMoFramesRemaining`, `+674 spikeContactHeight`).
- **Hot-Swap & Cross-Platform Build Rule:**
  - Windows `x86_64`: Rename locked `Assets/Plugins/x86_64/SpikeCrossCore.dll` -> `.locked_old`, copy new `.dll`; `SpikeNativeBridge` auto-loads `Temp/SpikeNativeHotReload/SpikeCrossCore_hot_*.dll`.
  - Android `arm64-v8a`: Rebuild & deploy `Assets/Plugins/Android/libs/arm64-v8a/libSpikeCrossCore.so` alongside `.dll` on every `ALLOW`-authorized C++ change.
- **Zero-Screenshot `0 FAIL` Verification Suites:**
  - C++ / `.NET`: `P02InputContractTest.exe` (`455+`), `SimulationArchTest.exe`, `SimulationNativeTest.exe`, `SimSnapshotCoverageTest.exe` (`67/67`), `SimDiagRunner.exe` + `UnityDecoderHarness` (`19/19`).
  - Unity Editor Menus (`editor.lock`): `"Spike/Run P02 Input Acceptance Tests"`, `"Spike/Run P03 Animation and Camera Acceptance Tests"`, `"Spike/Run P04 Ball Feedback Acceptance Tests"`.

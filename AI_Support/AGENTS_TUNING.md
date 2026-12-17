# The Spike Cross Remastered — Fast Polish & Tuning Edition (`AGENTS_TUNING.md` — `v2.4.0`)

This document defines **Mode C — Fast Polish & Tuning Workflow** with **Prompt-Tail QA Mode Selection** for `Y:\Learn\ProjectTotNghiep`. Use this workflow during iterative game-feel, camera, animation, audio, VFX, and UI tuning so micro-edits complete in **30–60 seconds** instead of 10–20 minutes while keeping C++ authority and ABI safety 100% intact.

---

## 1. Prompt-Tail QA Mode Switch (Owner Control)

The Owner controls verification depth by placing a short tag at the **end of the prompt**:

| Prompt-Tail Tag (Aliases) | Mode Name | Exact Agent & QA Pipeline | Target Latency | When to Use |
|---|---|---|---|---|
| **`[QA:0]`** \| `[FAST]` \| `-q0` | **Compile-Only Tuning** | **1 Coding Agent ONLY.**<br>• Skip Read-Only Analyst subagent (unless Owner asks *"phân tích / đề xuất trước"*).<br>• Skip separate `spike_unity_guardian` subagent (Coding Agent performs built-in 4-point Guardian self-check).<br>• Skip `spike_qa_release` subagent.<br>• Verify **`0` compiler errors only** (`unityMCP.validate_script` if Editor open, else 1 fast `dotnet build Assembly-CSharp.csproj`).<br>• **Skip** rewriting `P02`–`P05` feel tests & **skip** writing `report/report_*.md`. | **~30 – 60s** | Rapid iteration on camera framing/zoom, VFX colors/scales, animation speed, audio volume/pitch, UI layout/polish. |
| **`[QA:1]`** \| `[DELTA]` \| `-q1` | **Targeted Delta QA** | **1 Coding Agent -> `spike_qa_release (QA:1)`.**<br>• Skip separate Read-Only Analyst & skip separate Guardian on `<= 2`-file edits.<br>• Coding Agent updates only directly affected assertions if a contract changed.<br>• `spike_qa_release` runs `refresh_unity` + `read_console` (`0` errors) + **ONLY the 1 affected suite** (`Input -> P02`, `Anim/Camera -> P03`, `Ball/VFX/SFX -> P04`, `Meta/UI/Save -> P05`).<br>• **Skip** `UnityDecoderHarness`, **skip** 4-config Release `csc`, **skip** `report/report_*.md`. | **~1.5 – 2.5m** | Medium logic/state changes inside a single presentation or UI subsystem after visual tuning settles. |
| **`[QA:2]`** \| `[FULL]` \| `-q2` | **Full Release Gate** | **Full `Mode B` Pipeline (`Coding -> Guardian -> Full QA -> Report`).**<br>• Independent `spike_unity_guardian` diff review (`APPROVED`).<br>• `spike_qa_release (QA:2)` runs `Full QA (P02–P05)` (`totalFailed=0`), 4-config Release `csc` (`Android` + `Win64`), `UnityDecoderHarness` (`19/19`), and C++ suites (if `ALLOW` granted).<br>• Writes `report/report_<YYYYMMDD_HHMMSS>.md`. | **~6 – 10m** | C++ (`ALLOW`) / ABI / Save schema changes, milestone sign-off, pre-`git push`, or pre-`.exe`/`.apk` build. |

### Default Rule When No Tag Is Appended
- **Single-subsystem Presentation / Camera / Animation / VFX / Audio / UI tuning (`<= 80` lines, `cppAccess: NONE`):** Defaults automatically to **`[QA:0]`** (Fast Tuning).
- **Cross-layer contract (`SpikeNativeBridge.cs`, `SimulationDataTable.cs`), Save/Economy (`SpikeMetaDataService.cs`), or multi-department changes (`>= 3` subsystems):** Auto-elevates minimum floor to **`[QA:1]`** unless `[QA:2]` is requested.
- **Authorized C++ Core edits (`ALLOW` granted on `core-os-lib/Source/**`):** Always requires **`[QA:2]`** (rebuild both Windows `.dll` + Android `arm64-v8a` `.so` + C++ & Harness verification).

---

## 2. Anti-Latency Rules for Coding Agents in Tuning Mode (`[QA:0]` & `[QA:1]`)

1. **Zero Whole-File Reads on Large Scripts (Mandatory Line-Window Rule):**
   - Never read full multi-thousand-line files (`BallFeedbackPresenter.cs` ~7.3k lines, `CameraFollow.cs` ~3.2k lines, `SpikeSimulationManager.cs` ~2.9k lines).
   - Locate exact method lines via symbol index or targeted `read_file(StartLine, EndLine)` (`<= 180` lines per read) around the target function only.
2. **Inline 4-Point Guardian Self-Check (Replaces Separate Guardian Turn in `[QA:0]`/`[QA:1]`):**
   Before finishing an edit, the Coding Agent verifies inline:
   - [ ] `core-os-lib/Source/**` untouched (unless explicit Owner `ALLOW`).
   - [ ] `0 B` steady-state heap allocation and `0` `Find*`/`GetComponent` calls inside `Update`/`LateUpdate`/`OnSnapshotCommitted`.
   - [ ] `0` Entity `Transform` writes outside `SimulationEntityReader.cs`, and `0` raw character `posY`/`isGrounded` reads in upper animation/UI layers.
   - [ ] `#if UNITY_5_3_OR_NEWER` preserved in files shared with `UnityDecoderHarness`.
3. **Stop Writing Brittle Aesthetic Assertions:**
   - Do **not** lock subjective tuning numbers (exact ortho ratios, RGB colors, shake amplitudes, clip volumes, tween durations) into `P03`/`P04`/`P05`. Test **invariants** only (`finite floats`, `0 exceptions`, `step <= maxStep`, `0 GC`, `authoritative state sync`).
4. **Concise Response + Game-Feel Prompt Only (`<= 12` lines):**
   - In `[QA:0]` and `[QA:1]`, reply directly in chat with clickable `[File.cs](file:///...#Lxx-Lyy)` links + compile/delta status + the 1-line Owner Game-Feel prompt (`I am <agent>, I need you test <change>, happen when <trigger>.`). Do **not** create `report/report_*.md`.

---

## 3. Quick Copy-Paste Examples for the Owner

- **Instant visual/camera/VFX tweak (`~45s`):**
  > `giảm thời gian zoom camera từ 0.22s xuống 0.14s khi bóng bay [QA:0]`
- **Subsystem logic fix with single-suite check (`~2m`):**
  > `sửa lại điều kiện ngắt animation Toss khi người chơi bấm nhảy sớm [QA:1]`
- **Pre-push / milestone lock (`~8m`):**
  > `kiểm tra tổng thể toàn bộ các thay đổi vừa tinh chỉnh để chuẩn bị push git [QA:2]`

---
name: spike-fast-tuning
description: Fast Polish & Iterative Game-Feel Tuning workflow (Mode C) using Prompt-Tail QA switches ([QA:0] / [QA:1] / [QA:2] or -q0 / -q1 / -q2). Activate on presentation, camera, VFX, audio, animation, or UI tuning requests, or whenever the user appends a [QA:*] / [FAST|DELTA|FULL] / -q* tag.
---

# Spike Fast Polish & Tuning Mode (`Mode C` — `v2.4.0`)

Follow `y:\Learn\ProjectTotNghiep\AGENTS_TUNING.md` whenever handling iterative adjustments or when a Prompt-Tail QA tag is present:

1. **Parse Prompt-Tail QA Switch First:**
   - **`[QA:0]` / `[FAST]` / `-q0`** *(Default for Presentation / Camera / VFX / Audio / Animation / UI micro-edits `<= 80` lines with `cppAccess: NONE`)*:
     - Dispatch **1 owning Coding Agent only** (skip read-only analyst subagent unless Owner asks to propose/analyze first; skip separate `spike_unity_guardian`; skip `spike_qa_release`).
     - Coding Agent reads ONLY the target line window (`<= 180` lines), applies the edit, runs inline 4-point Guardian check (`0` C++ writes, `0 B` hot-loop GC, `0` Transform writes outside `SimulationEntityReader`, `#if UNITY_5_3_OR_NEWER` intact), and verifies **`0` compiler errors** (`unityMCP.validate_script` or single `dotnet build Assembly-CSharp.csproj`).
     - Do **NOT** rewrite aesthetic unit tests in `P03`/`P04` and do **NOT** create `report/report_*.md`.
   - **`[QA:1]` / `[DELTA]` / `-q1`** *(Targeted Subsystem QA)*:
     - Coding Agent -> `spike_qa_release` in **`QA:1` mode**: run `refresh_unity` + `read_console` (`0` errors) + **ONLY the single affected suite** (`P02` Input, `P03` Anim/Camera, `P04` Ball/VFX/Audio, or `P05` Meta/UI/Save). Skip `UnityDecoderHarness`, skip 4-config Release `csc`, skip `report/report_*.md`.
   - **`[QA:2]` / `[FULL]` / `-q2`** *(Full Release Gate — mandatory for C++ `ALLOW` edits or pre-commit/build sign-off)*:
     - Full `Coding -> spike_unity_guardian -> spike_qa_release (Full P02–P05 + 4-config Release csc + UnityDecoderHarness) -> report/report_<timestamp>.md`.
2. **Preserve Core Locks Unconditionally:** `core-os-lib/Source/**` remains 100% write-locked without explicit Owner `ALLOW`; C-ABI (`36B / 156B / 4772B`) and zero-screenshot rules apply in all modes.

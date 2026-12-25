# Comparative Engineering Assessment — Student Project vs Industry Readiness

## 1. Cross-Project Architectural DNA

Auditing **Volley Ace 2D (`ProjectTotNghiep`)** and **Contrast** side by side reveals a consistent, highly distinctive engineering signature that separates this portfolio from typical university Unity projects:

| Engineering Dimension | Typical Student / Fresher Unity Portfolio | Observed in `Volley Ace 2D` + `Contrast` |
| :--- | :--- | :--- |
| **Physics & Collision** | Default `Rigidbody2D` + `BoxCollider2D` + magic forces in `Update()` | **Zero reliance on black-box Unity physics:** Custom analytical parabolic solver + swept thin-net AABB in C++20 (`Volley Ace 2D`); custom axis-separated AABB + `<50%` MTV escape push-out + Y/X ordered moving-carrier resolver in C# (`Contrast`). |
| **Engine Coupling** | Game rules, UI, audio, and physics tangled inside `MonoBehaviour`s | **Hard Simulation / Presentation Separation:** Engine-agnostic C++20 Sparse-Set ECS library consumed simultaneously by Unity 6, Axmol C++, and CLI runners (`Volley Ace 2D`); headless `.NET` CLI-testable static resolvers (`Contrast`). |
| **Memory & Interop** | Frequent per-frame `new List`, LINQ, `GetComponent`, string GC spikes | **Explicit Binary & Zero-GC Discipline:** `#pragma pack(4)` `36B / 156B / 4772B` C-ABI snapshot with `12` `static_assert`s, `20B` union packing, value-type double buffering (`0 B/tick` GC), and `SetLevelResultProvider` lazy snapshots. |
| **Verification & Tooling** | Manual Play-Mode clicking only; zero automated tests | **Standalone CLI Harnesses & Automated Suites:** `.NET` `UnityDecoderHarness` (`19/19` ABI checks), `MatchRunner` (`827×` real-time deterministic `SHA-256`), `448/448` Unity log-only assertions (`Volley Ace 2D`), `91` `.NET` CLI tests + in-game Level Editor (`Contrast`). |
| **Shipping & Live Ops** | Runs only inside Unity Editor on developer's PC | **Multi-Platform & Production Telemetry:** Windows `.exe`, Android ARM64 IL2CPP `.apk`/`.aab` (`StreamingAssets` NDK pipeline, Google Play packaging), Unity 6 ↔ Unity 2019.4 LTS backport (`UnityCompat`), and 3-sink telemetry (`HTTPS/MongoDB`, OpenUPM `TrackingLogSDK`, `Firebase Analytics`). |

---

## 2. Initial Role-Eligibility Signal (Pre-Interview Baseline)

*(Final verdict in Phase 4 depends on the candidate's Phase 3 answers regarding solo live-coding fluency vs AI assistance and formal internship/work history.)*

1. **Fresher / Strong Entry-Level Junior Gameplay Programmer (C++ / C#):** **HIGH EVIDENCE.** Both projects center on deterministic 2D gameplay math, custom AABB collision/kinematics, feel/assist tuning, and clean state/intent pipelines.
2. **Fresher / Junior Unity Developer (C#):** **HIGH EVIDENCE.** Proven shipping pipeline across Unity 6 & Unity 2019.4 LTS, programmatic uGUI, custom runtime Level Editor tooling, IL2CPP Android NDK native plugins, zero-GC P/Invoke, and multi-sink analytics SDK integration.
3. **Fresher / Junior C++ Game Developer:** **MODERATE-TO-HIGH EVIDENCE.** `core-os-lib` (`Code` branch + current C++20 core + `axmol-client`) demonstrates genuine C++20 ECS, memory-layout (`pack(4)`, unions, contiguous pools), CMake/NDK cross-compilation, and `1.134 µs/tick` performance. Must verify deep C++ trivia readiness (RAII, move semantics, vtables, cache alignment, UB) in Phase 3.
4. **C# Game Developer (General / Tooling & Gameplay Logic):** **HIGH EVIDENCE.** Strong value-type design, custom geometry/trajectory/sanitizer modules, and standalone `.NET` test harnesses.
5. **Junior Systems Programmer (Engine / Native Interop):** **CONDITIONAL (Fresher Systems / Engine-Tools Track).** Strong evidence on C-ABI boundary design, Win32 `LoadLibrary` hot-reload, binary format parsing (`SRF1`/`SPKM`), and deterministic fixed-step runtime; however, lacks low-level GPU/rendering pipeline (Vulkan/DX12/custom shaders), custom lock-free job systems, or custom memory allocators typically expected of a mid/pure Engine Systems Programmer.

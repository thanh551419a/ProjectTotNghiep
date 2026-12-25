# Technical & Architectural Audit — Project 2: Contrast (`Y:\Contrast\My project` & `Sperush_Contrast`)

- **Audit Role:** Senior Game Programmer (C# / Unity / Physics & Tooling) & Technical Auditor
- **Workspace Paths:**
  - Main Unity 6 Repository: `Y:\Contrast\My project` (`origin: https://github.com/thanh551419a/Contrast.git`, `main` branch, `12` commits `2026-10-02` → `2026-11-17`)
  - Unity 2019.4 LTS + Enterprise Telemetry Branch: `Y:\Contrast\My project\Sperush_Contrast` (`Unity2019` branch, commits up to `a4b86d0` on `2026-12-22`)
  - Academic Physics Report: `Y:\Bao_cao_CONTRAST_da_sua.docx` (*Báo cáo Dự án Game Vật Lý: CONTRAST — Trò chơi Giải đố Nền tảng Dựa trên Giao thoa Sóng Ánh sáng & Thí nghiệm Vân tròn Newton*)
  - HTML5 Reference Prototype & Shipped Binaries: `CONTRAST_3_LEVELS_Newton_Fixed_Windowed.html`, `Release/window/Game.exe`, `Release/Android/Game.apk`, `Y:\Game\Contrast2019.exe`

---

## 1. Product Scope & Objective

**Contrast** is a 2D optical-physics puzzle platformer and interactive laboratory simulation developed around **Wave Phase Interference** and **Newton's Rings Optical Experiment** (*Thí nghiệm Vật lý 2 — Bài 1: Giao thoa ánh sáng*).

Players control a chromatic character (`Black = 0`, `White = 1`) navigating static and parametrically moving optical platforms (`Black`, `White`, `Universal = 255`):
- **Chromatic Phase-Inversion Mechanic:** Platforms whose logical color matches the player ($C_{\text{platform}} == C_{\text{player}}$, constructive/in-phase state) become **intangible (pass-through)**, while contrasting platforms ($C_{\text{platform}} \neq C_{\text{player}}$ or `Universal`) act as **solid colliders**. Switching color mid-air or inside overlapping volumes creates non-trivial spatial-timing puzzles and crush/escape edge cases.
- **Interactive Newton's Rings Finale (`EasyNewtonFinaleController`):** Upon reaching the level's optical chamber, gameplay transitions into an orbital fringe-measurement puzzle simulating a plano-convex lens ($R = 855\text{ mm}$) over a flat glass plate, where players dock onto dark interference rings ($K - O - I - K'$), read panme measurements ($B, b$), and compute monochromatic light wavelength $\lambda = \frac{B \cdot b}{(k - i)R}$ (`400–720 nm`).
- **Built-In Runtime Level Editor:** A complete in-game authoring suite allowing designers/students to create, resize, color, animate (linear/circular trajectories), sanitize, playtest in-memory, and import/export JSON levels without opening the Unity Editor.

---

## 2. Verification of "Pure C# Architecture" & Engine Dependency Boundary

*(Addressing Audit Requirement: "Xác minh kiến trúc C# thuần. Xác định mức độ phụ thuộc vào framework hoặc engine. Tìm các subsystem được tự triển khai.")*

### 2.1. Exact Engine Dependency Truth (No Exaggeration)
- **Is `Contrast` a zero-engine standalone C# application (like MonoGame/SDL/Console)?** **No.** `Contrast` is a **Unity 2D project** (developed on `Unity 6000.5.8f1` URP 2D and backported to `Unity 2019.4.40f1 LTS` C# 7.3). Even its standalone `.NET 10.0` CLI test runner (`Tests/ContrastTests/ContrastTests.csproj`) links `UnityEngine.CoreModule.dll` and `UnityEngine.JSONSerializeModule.dll` so pure static resolvers can use `UnityEngine.Vector2`, `Rect`, `Mathf`, and `JsonUtility`.
- **HOWEVER — Why its C# architecture is genuinely remarkable:** Inside Unity, `Contrast` **deliberately disables and bypasses Unity's built-in `Physics2D` solver, `Animator` state machines (in v1 core), Inspector-wired Canvas prefabs, and Editor-only Gizmos**, replacing them with **custom, deterministic, headless-testable C# subsystems**.
- **CV Wording Rule:** Never write *"Built a pure C# game without a game engine"* (an interviewer checking the repo will immediately see Unity `.meta` files and `MonoBehaviour`s). Instead, write: **"Engineered a custom zero-`Physics2D` deterministic AABB collision, overlap-escape, and parametric trajectory engine in C# inside Unity (Unity 6 & Unity 2019.4 LTS), decoupling core geometric resolvers into headless `.NET` CLI-testable static modules."** — This is 100% factual and *more* impressive to a Unity/Gameplay Lead.

### 2.2. Exact Dependency Layer Breakdown (`46` Production C# Scripts)
1. **Strictly Zero-`UnityEngine` Pure C# Domain Layer (`7` files + `2` near-pure files):**
   - `LogicalColor.cs` (`Black=0, White=1, Universal=255`), `GameState.cs`, `PlayerState.cs`, `Config.cs`, `GameplayEntryContext.cs`, `IPlatformInputAdapter.cs`, `TrajectoryHandleKind.cs`.
   - `ColorClassifier.cs` (pure RGB luminance $L = 0.2126R + 0.7152G + 0.0722B$ thresholded at $0.5$, with 1 `UnityEngine.Color` overload) and `LevelSource.cs`.
2. **Headless-Testable Pure Static Math & Physics Resolvers (Depend ONLY on `Vector2`/`Rect`/`Mathf`, Zero `MonoBehaviour`/Scene Dependency):**
   - `MovementGeometry.cs` (immutable `Aabb` value type with `FromCenterSize`, `Translated`, `Overlaps`, `OverlapWidth`, `OverlapHeight`).
   - `PlayerCollisionResolver.cs` (axis-separated X/Y sweep, grounded ceiling-crush prevention, one-way/solid resolution).
   - `PlayerOverlapResolver.cs` (post-color-switch overlap classification: `< 50%` overlap ratio triggers minimum-translation-vector escape push-out along the shallowest axis; `>= 50%` overlap triggers deterministic `HardStuck` crush death).
   - `PlayerMovementResolver.cs` (orchestrates platform delta → rider carry `ResolveCarrier` → overlap escape → player velocity X/Y sweep).
   - `Trajectory.cs` (analytical `Line` and `Circle`/Arc evaluators supporting `Loop`, multi-bounce `PingPong`, `Once`, and `SpatialBounds` clamping while enforcing zero AABB rotation).
   - `LevelDataSanitizer.cs` (raw JSON key inspection, schema repair, NaN/bounds sanitization, auto camera-boundary synthesis).
3. **Cross-Version Engine Compatibility Abstraction (`UnityCompat.cs`):**
   - Abstracts breaking APIs across **6 years of Unity versions (`Unity 2019.4 LTS` C# 7.3 ↔ `Unity 6000.5`)**: `FindFirstObject<T>`, `LegacyRuntime.ttf` vs `Arial.ttf` fallback, Legacy Input Manager vs `UnityEngine.InputSystem` pixel-delta normalization, and `linearVelocity` handling.

---

## 3. Self-Implemented Subsystems & Solved Engineering Problems

1. **Chromatic Phase-Swap Overlap & Moving-Platform Rider Carry (`PlayerMovementResolver` / `PlayerOverlapResolver`):**
   - *Problem:* In Unity `Physics2D`, toggling `Collider2D.enabled` while an entity is partially inside a moving platform causes non-deterministic `Depenetration` launches or tunneling jitter.Furthermore, riding an oscillating circular/diagonal platform causes horizontal slip or vertical stutter depending on whether the platform moves up or down.
   - *Solution:* Disabled `Rigidbody2D.simulated` (`false`) and wrote an explicit 2-order `ResolveCarrier` step: when a carrier platform moves **upward (`delta.y > 0`)**, vertical carry resolves **Y-first then X** (lifting the player cleanly without side-clipping); when moving **downward (`delta.y <= 0`)**, it resolves **X-first then Y** (maintaining ground contact without free-fall micro-bounces). Partial overlaps on color-toggle compute exact penetration ratios (`overlapArea / playerArea`) against a `0.50f` crush threshold.
2. **Analytical Parametric Trajectory System (`Trajectory.cs`):**
   - Evaluates position $P(t)$ as a pure function of elapsed level time $t$ (no accumulated floating-point velocity drift), including closed-form multi-period `PingPong` reflection when `speed * dt` exceeds segment length and `SpatialBounds` AABB clamping.
3. **Full Runtime In-Game Level Editor (`LevelEditorController`, `EditorInteraction/*`, `LevelRepository`):**
   - Built an interactive CAD-like 2D editor in runtime uGUI/world-space: Middle-Mouse viewport pan/zoom, 4-edge AABB drag-resize handles with minimum-size clamping, interactive trajectory origin/end/radius/angle gizmo handles, 2-click timed confirm-delete (`3s` window), working-copy isolation (`GameplayEntryContext`) so pressing `TEST PLAY` and returning to the editor restores exact unsaved edits without phantom objects.
4. **100% Programmatic UI Architecture (`ProgrammaticUI.cs` + 9 UI Builders):**
   - Zero fragile Unity `.prefab` Canvas merge conflicts; every HUD, Pause Menu, Level Selector, Editor Inspector, Interference Quiz Card, and Result Card is constructed deterministically in C# code with crisp pixel-perfect scaling across `Unity 6` and `Unity 2019.4`.
5. **Dual-Tier Automated Test Architecture (`91` `.NET` CLI Tests + `58` Unity Batchmode Tests + Telemetry Harness):**
   - `Tests/ContrastTests` runs **91 deterministic tests in `< 2 seconds`** via `dotnet run` (no Unity Editor startup required!), covering trajectory math, JSON sanitizer edge cases, carrier jitter, overlap crush, and Newton fringe capture parity against the HTML5 specification.
   - `Sperush_Contrast` adds an enterprise telemetry adapter (`ContrastTelemetryObserver` → OpenUPM `com.trackinglog.sdk` v1.4.0) plus a mock-HTTP forensic compliance audit suite (`Contrast_Logging_Audit`).

---

## 4. Honest Architectural Weaknesses (Senior Code Auditor Critique)

To maintain credibility with senior interviewers, the candidate must acknowledge two real structural trade-offs present in `Contrast`:
1. **Controller "God-Class" Growth:** While the low-level math/physics resolvers (`MovementGeometry`, `PlayerCollisionResolver`, `Trajectory`) are textbook-clean, cohesive static modules (`100–280` lines each), higher-level orchestration accumulated into large monolithic controllers during rapid feature iteration: `LevelEditorController.cs` (~`83 KB`), `EasyNewtonFinaleController.cs` (~`72 KB`), and `GameManager.cs` (~`60 KB`). If asked *"What would you refactor in Contrast?"*, answering *"Decompose `LevelEditorController` and `EasyNewtonFinaleController` into a Command-pattern Undo/Redo stack and explicit finite-state sub-controllers"* will score high engineering maturity points.
2. **AI-Assisted Iteration Footprint (`Nov–Dec 2026`):** Repo artifacts (`.agents/skills/contrast-*`, `.codex/`, `Reports/Antigravity/`) show AI coding agents were used during November–December polish, backporting, and telemetry auditing, after the October core gameplay commits (`90f5818`, `ac429d2`). Only subsystems the candidate can explain equation-by-equation and code live should be claimed as personal core strengths.

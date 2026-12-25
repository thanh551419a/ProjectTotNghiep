# Phase 3 — High-Value Candidate Interview Questionnaire (24 Questions)

> **Purpose:** Ensure 100% factual accuracy, zero fabricated claims, and crystal-clear separation between **your personal whiteboard-defensible engineering**, **CDIT/enterprise internship or coursework context**, and **AI-assisted scaffolding** before generating your official CVs (Phase 5) and Recruitment Package (Phase 6).
> *(Facts already verified from your workspace — Name `Cao Minh Thành`, PTIT `D22` IT1, `thanh551419a@gmail.com`, `github.com/thanh551419a`, and the 3-member thesis split with Vũ & Đông — are NOT asked again.)*

---

## Group A — Contact Info, Academic Standing & External Links (4 Questions)
1. **CV Contact Header:** What **phone number**, **professional email** (keep `thanh551419a@gmail.com` or use another?), **LinkedIn URL**, and **District/City** (e.g., *Ha Dong, Hanoi*) should appear on your CV?
2. **Education Details & Honours:** What is your expected **graduation month/year**, current **GPA** (on 4.0 scale — include on CV or omit?), and do you have any **scholarships, competitive programming/ICPC awards, game jams, or academic prizes**?
3. **Google Play & Public Repo Status:** What is the exact current status of **Volley Ace 2D** (`com.volleyace.sports2d`) on Google Play Console (*Internal Testing / Closed Testing 14-day track / In Review / Live Public Store URL*)? And which GitHub repositories (`core-os-lib`, `ProjectTotNghiep`, `Contrast`) are — or will be made — **public** for recruiters to inspect?
4. **Portfolio / Gameplay Demo Video:** Do you already have (or plan to record) a **60–90s gameplay + architecture showcase video** (YouTube / Google Drive link) for *Volley Ace 2D* and *Contrast* that we can link in the CV header?

---

## Group B — Work / Internship Experience & Relationship to CDIT / `Sperush` (4 Questions)
5. **CDIT / Bigame / `Sperush` Context (Crucial Recruiter Question!):** Both *Volley Ace 2D* (Privacy Policy: *Institute of Information and Communications Technology CDIT*, 96A Trần Phú; OpenUPM `com.trackinglog.sdk`) and *Contrast* (`Sperush_Contrast` backport to Unity 2019.4 LTS, `bigame.ezwork.vn/logs`, `FormLog_Contrast / B1Quang`) connect to **CDIT / Bigame / `Sperush`**.
   - Are/were you an **Intern / Collaborator / Trainee Game Developer at CDIT (Viện Công nghệ Thông tin và Truyền thông CDIT - PTIT)** or a partner game studio?
   - If YES: What was your **exact title, start–end dates, mentor/team structure, and official responsibilities**? (Having real CDIT R&D / Game Lab internship experience moves your CV significantly closer to **Junior**!)
6. **Authorship of `com.trackinglog.sdk` (`github.com/Sperush/TrackingLogSDK`):** Who is `Sperush`? Did a mentor/colleague author `TrackingLogSDK` while you integrated and audited it in *Contrast* and *Volley Ace 2D*, OR did you co-author/maintain parts of the SDK yourself?
7. **Other Work / Freelance / Teaching Experience:** Have you had any other software/game internships, freelance gigs, TA/club roles (e.g., PTIT Game Club / IT Club), or commercial projects outside these two?
8. **Context of `Contrast`:** Was *Contrast* originally built for a **CDIT serious-game / virtual physics lab project** (*Game Vật Lý Quang - Bài 1 Vân tròn Newton*), a university course project, or a solo project — and did anyone else work on *Contrast* with you (e.g., the HTML5 prototype `CONTRAST_3_LEVELS_Newton_Fixed_Windowed.html`, art, or level design)?

---

## Group C — Target Roles, Market Strategy & Availability (4 Questions)
9. **Role Priority Ranking:** Rank your top 3 desired roles from highest to lowest priority:
   - `(1)` Unity / C# Game Developer (Mobile / Cross-Platform)
   - `(2)` Gameplay Programmer (C++ / C# Math, Physics & Mechanics)
   - `(3)` C++ Game Developer (Native Core / Cocos2d-x / Axmol / Unreal entry)
   - `(4)` Junior Systems / Engine-Tools Programmer
10. **Work Arrangement & Relocation:** Are you targeting **Hanoi onsite/hybrid** primarily, open to **relocating to Ho Chi Minh City / Da Nang**, and/or applying to **remote international studios**? When is your **earliest full-time start date** (and can you work full-time immediately)?
11. **Target Studio Tier & Compensation:** Do you have target Vietnamese/global studios in mind (e.g., *Amanotes, VNGGames, ABI, Onesoft/ Falcon, Gear Inc, Gameloft, Virtuos, Sparx*, indie studios)?
12. **English Proficiency:** What is your real-world English level for **(a) reading technical docs**, **(b) writing code/PRs**, and **(c) live spoken technical interviews in English**? Do you hold any certificate (*TOEIC / IELTS / VSTEP*)?

---

## Group D — Personal Ownership vs AI Assistance in `Volley Ace 2D` (4 Questions)
13. **C++ Core (`core-os-lib` & Axmol Origin):** Git history (`Code` branch, June–Sept 2026) shows you hand-wrote `ComponentPool<T>`, `ComponentStorage` vs `IntentStorage`, parabolic trajectory math, `GameRuleEvaluationSystem`, and `AIInputSystem` originally inside **Axmol Engine** before moving presentation to Unity. Can you confirm **why** you chose to build an engine-agnostic C++ ECS instead of coding directly in Unity C#, and how comfortable you are explaining `ComponentPool<T>` & the 16-step pipeline on a whiteboard without notes?
14. **C-ABI & Native Hot-Reload Fluency:** On a scale of `1–5` (where `5` = can write `#pragma pack(4)` structs, explain alignment/padding, union byte offsets `+124..+143`, and C# `[StructLayout(LayoutKind.Sequential, Pack = 4)]` `DllImport` from memory; `3` = understand the concept & flow, used AI for Win32 `LoadLibrary` shadow-copy boilerplate), where do you rate yourself on **(a) C-ABI struct marshaling** and **(b) Windows Shadow-Copy DLL Hot-Reload**?
15. **Unity 6 Client Subsystems Ownership:** In `presentation layer` (12 scenes, `SimulationDataTable`, `CameraFollow` Cinemachine Dual-VCam, `BallFeedbackPresenter` procedural VFX/8-ch SFX, Gacha/Meta JSON save, 3-Sink Telemetry, Android `StreamingAssets` extractor):
   - Which Unity C# subsystems did **you personally design/debug closely** and feel 100% confident defending in a technical deep-dive?
   - Which parts were **mostly AI-generated polish** (e.g., procedural WAV synthesis or UI animations) that we should keep high-level on the CV so interviewers don't grill you on obscure formulas?
16. **C++ ML Runtime (`AITrainingInputSystem`):** Confirm your exact touchpoint with Đông's AI subsystem: you designed the C++ `MatchRunner` environment, side-controller routing (`Player` / `BotRule` / `BotTrain`), and Unity/C++ model hot-loading, while Đông owned feature design (`21` features), Python `DAgger` training, and binary tree export — correct?

---

## Group E — Personal Ownership vs AI Assistance in `Contrast` (4 Questions)
17. **Custom AABB, Overlap Escape & Carrier Physics (`Contrast`):** How comfortable (`1–5`) are you explaining on a whiteboard:
   - Why Unity `Physics2D` was disabled (`Rigidbody2D.simulated = false`),
   - How `< 50%` overlap MTV push-out vs `>= 50%` `HardStuck` crush works (`PlayerOverlapResolver`), and
   - Why `ResolveCarrier` resolves `Y-first` when a platform moves up vs `X-first` when moving down?
18. **Parametric Trajectory, Runtime Level Editor & `.NET` Test Harness (`Contrast`):** Between **(a) `Trajectory.cs` (`Line`/`Circle`/`PingPong`)**, **(b) the in-game `LevelEditorController` & `LevelDataSanitizer`**, **(c) `EasyNewtonFinaleController` optical math**, and **(d) the `91`-test `.NET` CLI harness + `Contrast_Logging_Audit`**, which ones did you personally drive/architect versus delegate heavily to AI agents?
19. **Unity 6 → Unity 2019.4 LTS Backport (`UnityCompat`):** Why did `Contrast` need to be backported from Unity 6 to **Unity 2019.4.40f1 LTS** (was Unity 2019.4 required by CDIT's platform/WebGL/build pipeline?), and did you personally troubleshoot the C# 7.3 / Input Manager / `LegacyRuntime.ttf` / UI EventSystem differences?
20. **Other Game Engines / Languages:** Beyond **C++20, C#, Unity (2019.4 & Unity 6), and Axmol (Cocos2d-x C++ fork)**, have you used any other engines/tools (*Unreal Engine, Godot, SDL2/SFML, OpenGL/Shaders, Git/CMake/Python/SQL/Linux VPS*) at a level worth listing in `Technical Skills`?

---

## Group F — Deep Problem-Solving Stories & Live-Coding Readiness (4 Questions)
21. **Hardest Bug #1 (`Volley Ace 2D`):** Which single technical bug in *Volley Ace 2D* are you proudest of diagnosing and fixing yourself? *(For example: thin-net high-speed ball tunneling/upper-corner deadlock; `CalculateB` `sqrt` `NaN` crash when `c < ballPos.y`; slow-motion `_physicsTick` duplicate telemetry frames; Android APK `StreamingAssets` JSON load failure / `level9` preload crash; or C-ABI struct offset mismatch?)* Give 2–3 sentences on how you found and fixed it.
22. **Hardest Bug #2 (`Contrast`):** Which single bug or design challenge in *Contrast* do you remember best and want to use as an interview story? *(For example: player getting crushed/launched when toggling Black/White inside a platform; moving circular platform rider jitter; Unity 2019.4 mouse-delta discrepancy; or `float32` Unix timestamp precision loss turning a `4.5s` pause into `0s` in telemetry?)*
23. **Live Coding & C++/C# Fundamentals Self-Assessment:** In a closed-book 45-minute technical test (no AI allowed), rate your current confidence (`1–5`) on:
   - **Data Structures & Algorithms** (Arrays, HashMaps, BFS/DFS, Binary Search, 2D Geometry/AABB — LeetCode Easy/Medium)
   - **C++ Fundamentals** (Pointers/References, Stack vs Heap, RAII/Smart Pointers, Move Semantics, `virtual`/vtable, struct alignment/padding, `std::vector` reallocation)
   - **C# & Unity Internals** (`struct` vs `class`, Boxing/GC allocation, `delegate`/`event`, `Update` vs `FixedUpdate` vs `LateUpdate`, Draw Calls/Batching, `ScriptableObject`, Object Pooling)
24. **Red Lines (Anything You Do NOT Want on Your CV):** Is there any topic, tool, or subsystem across either project that you explicitly **do NOT want mentioned** on your CV because you prefer not to be questioned on it during interviews?

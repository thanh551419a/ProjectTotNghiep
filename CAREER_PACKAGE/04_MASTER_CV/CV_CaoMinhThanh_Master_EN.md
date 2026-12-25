# CAO MINH THANH
**C++ & Gameplay Programmer | Game Systems & Simulation Developer**

Ha Dong, Hanoi, Vietnam | [+84 XXX XXX XXX] | [thanh551419a@gmail.com](mailto:thanh551419a@gmail.com) | [github.com/thanh551419a](https://github.com/thanh551419a) | [Google Play: Volley Ace 2D](https://play.google.com/store/apps/details?id=com.volleyace.sports2d&hl=vi) | linkedin.com/in/cao-minh-thanh

## PROFESSIONAL SUMMARY
C++ and Gameplay Programmer with practical R&D experience as a Game Developer Collaborator at CDIT (PTIT) and a published title live on Google Play Store (Volley Ace 2D). Specialized in data-oriented gameplay architecture (custom C++20 Sparse-Set ECS), deterministic fixed-timestep simulation (1.134 us/tick), analytical 2D physics, custom AABB collision resolvers, and clean OOP module design across C++ (Axmol/Cocos2d-x, Native Plugins) and C# (Unity). Strong foundation in Data Structures, Algorithms, and multi-language software development.

## TECHNICAL SKILLS
- **Programming Languages:** C++ (C++17/C++20), C#, Python, Java, SQL
- **Gameplay & Architecture:** Sparse-Set ECS, Object-Oriented Programming (OOP), Deterministic Fixed-Timestep Simulation, Analytical Kinematics, Custom 2D AABB Collision, Cross-Language C-ABI Contracts
- **Engines & Frameworks:** Axmol Engine (C++20 Cocos2d-x fork), Unity (Unity 6, Unity 2019.4 LTS)
- **Databases, Build & Tools:** MongoDB, SQL, CMake, Android NDK (ARM64 .so / Windows x64 .dll), Git, Automated CLI Test Harnesses

## SELECTED PROJECTS
### Volley Ace 2D (The Spike Cross Remastered) — Engine-Agnostic C++20 Simulation Core & Released Mobile Game
*Core C++ Gameplay Architect | Live on Google Play Store & GitHub* | [Google Play Store (Live)](https://play.google.com/store/apps/details?id=com.volleyace.sports2d&hl=vi) | [GitHub Repository](https://github.com/thanh551419a)
- Architected and hand-implemented an engine-agnostic C++20 Sparse-Set ECS (ComponentPool<T>), strictly separating persistent ComponentStorage (15 pools) from per-tick ephemeral IntentStorage (3 pools) for O(1) component lookup and contiguous memory iteration.
- Designed a deterministic 16-step fixed-timestep gameplay loop (FIXED_DT = 1/60 s) achieving 1.134 us/tick native step latency (~49,605 ticks/s, 827x real-time headless match throughput) with bit-exact state reproducibility.
- Engineered an analytical parabolic ball trajectory solver (y = ax^2 + bx + c) covering Serve, Bump, Set, 3-mode Spike, 2-phase Attack Serve, stamina guard-break physics, and 2-stage ground bounce decay, originally built in Axmol C++ before decoupling into a standalone native library.
- Diagnosed and resolved a high-speed net-collision deadlock (infinite velocity sign-flip reflection inside thin net AABB bounds) by engineering swept segment-entry clamping and deterministic Top/Side overlap face push-out.
- Implemented a rule-based volleyball AI (parabolic landing prediction, court defense positioning, 3-touch set-to-spike coordination) and decoupled physics ticks from render frames during slow-motion to prevent duplicate telemetry records.
- Supervised OOP client integration and validated flat extern "C" C-ABI snapshot contracts (4,772-byte snapshot, 0 B/tick managed GC allocation) across Windows (.dll) and Android NDK ARM64 (.so) to ship Volley Ace 2D on Google Play Store with 3-sink telemetry (HTTPS/MongoDB, TrackingLogSDK, Firebase Analytics).

### Contrast — 2D Chromatic Phase-Inversion & Optical Physics Simulation Game (CDIT Project)
*Core Game Programmer (with Game Designer) | C#, Custom AABB Physics, Unity 6 & Unity 2019.4 LTS* | [GitHub: thanh551419a/Contrast](https://github.com/thanh551419a/Contrast)
- Engineered a custom deterministic 2D AABB collision and movement engine in C# (disabling Unity Physics2D) to implement chromatic phase-inversion mechanics where matching-color platforms become pass-through and contrasting platforms act as solid colliders.
- Built a post-phase-swap overlap resolver classifying penetration ratios (< 50% shallow-axis minimum-translation-vector escape push-out vs >= 50% deterministic crush state) and direction-ordered moving-platform rider carry (Y-first rising, X-first descending) to eliminate platform slip.
- Designed modular OOP system architecture separating pure geometric/trajectory resolvers (Line, Circle/Arc, multi-bounce PingPong), JSON level sanitization, runtime level editing workflows, and an interactive Newton's Rings optical interference simulation (lambda = B * b / ((k - i) * R)).
- Maintained primary codebase, integrated enterprise OpenUPM TrackingLogSDK telemetry, and resolved C# 7.3 / Input / UI compatibility to backport the game from Unity 6 to Unity 2019.4 LTS, verified by 91 standalone .NET CLI automated tests.

## EDUCATION
- **Posts and Telecommunications Institute of Technology (PTIT), Hanoi** — Major: Information Technology | English Certificate: TOEIC 555

## ADDITIONAL EXPERIENCE
### Game Developer Collaborator — Institute of Information and Communications Technology (CDIT, PTIT) (*Hanoi, Vietnam*)
- Develop interactive physics-simulation games gamifying university laboratory experiments in collaboration with Game Designers.
- Serve as primary code maintainer for gameplay logic, cross-version Unity 2019.4 LTS / Unity 6 compatibility, and enterprise TrackingLogSDK telemetry compliance.

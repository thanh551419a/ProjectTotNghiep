# CAO MINH THANH
**Game Programmer (C++ / C# | Gameplay, Physics & Systems Architecture)**

Ha Dong, Hanoi, Vietnam | [+84 XXX XXX XXX] | [thanh551419a@gmail.com](mailto:thanh551419a@gmail.com) | [github.com/thanh551419a](https://github.com/thanh551419a) | [Google Play: Volley Ace 2D](https://play.google.com/store/apps/details?id=com.volleyace.sports2d&hl=vi) | linkedin.com/in/cao-minh-thanh

## PROFESSIONAL SUMMARY
Game Programmer combining strong C++ systems fundamentals (custom Sparse-Set ECS, deterministic 60 Hz simulation) and modular C# OOP gameplay architecture, backed by practical experience at CDIT (PTIT) and a live Android release on Google Play Store (Volley Ace 2D). Experienced in building custom 2D kinematics and AABB collision solvers from scratch, cross-platform native plugin deployment (.dll/.so), enterprise telemetry integration, and automated CLI verification.

## TECHNICAL SKILLS
- **Languages:** C++ (C++17/C++20), C#, Python, Java, SQL
- **Core Engineering:** Data Structures & Algorithms, Sparse-Set ECS, OOP Design, Deterministic Simulation, Analytical 2D Physics & Custom AABB Collision, C-ABI Interop
- **Engines, DB & Tools:** Axmol / Cocos2d-x, Unity (Unity 6 & 2019.4 LTS), MongoDB, CMake, Android NDK, TrackingLogSDK, Firebase Analytics, Git

## SELECTED PROJECTS
### Volley Ace 2D — Deterministic C++20 Simulation Core & Cross-Platform Mobile Game
*Core Gameplay & Systems Architect | C++20, Axmol, C#, Unity 6, Android NDK* | [Google Play Store (Live)](https://play.google.com/store/apps/details?id=com.volleyace.sports2d&hl=vi) | [GitHub](https://github.com/thanh551419a)
- Built an engine-agnostic C++20 Sparse-Set ECS (ComponentPool<T>) separating persistent ComponentStorage (15 pools) from per-tick IntentStorage (3 pools), running a 16-step deterministic loop at 1.134 us/tick (827x real-time headless speed).
- Solved analytical parabolic ball kinematics (y = ax^2 + bx + c), 2-stage floor bounce, rule evaluation, and rule-based AI, and fixed a high-speed thin-net infinite reflection bug via swept segment clamping and Top/Side face push-out.
- Supervised OOP client architecture and validated flat C-ABI snapshot contracts (4,772 B, 0 B/tick GC) across Windows (.dll), Android ARM64 (.so), and Axmol C++ clients, publishing Volley Ace 2D live on Google Play Store with 3-sink telemetry.

### Contrast — 2D Chromatic Phase-Inversion & Optical Physics Game (CDIT Project)
*Core Game Programmer (with Game Designer) | C#, Custom AABB Physics, Unity 6 & 2019.4 LTS* | [GitHub: Contrast](https://github.com/thanh551419a/Contrast)
- Implemented a custom deterministic 2D AABB collision and overlap-escape engine in C# (replacing Unity Physics2D) to support chromatic pass-through/solid switching, < 50% MTV push-out vs >= 50% crush detection, and slip-free moving-platform carry.
- Architected OOP modules for analytical Line/Circle trajectories, runtime level JSON sanitization/editing, and interactive Newton's Rings interference simulation, backed by 91 standalone .NET CLI automated tests.
- Maintained primary source code at CDIT, integrating OpenUPM TrackingLogSDK telemetry and backporting C# 7.3 / Input / UI compatibility from Unity 6 to Unity 2019.4 LTS.

## EDUCATION
- **Posts and Telecommunications Institute of Technology (PTIT), Hanoi** — Major: Information Technology | English: TOEIC 555

## ADDITIONAL EXPERIENCE
### Game Developer Collaborator — CDIT (Institute of Information & Communications Technology, PTIT) (*Hanoi*)
- Develop core gameplay systems, cross-version Unity 6 / 2019.4 LTS compatibility, and enterprise telemetry integration for educational physics games alongside a Game Designer.

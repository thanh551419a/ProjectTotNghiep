# CAO MINH THANH
**C# & Unity Gameplay Programmer (OOP Architecture & Custom Physics)**

Ha Dong, Hanoi, Vietnam | [+84 XXX XXX XXX] | [thanh551419a@gmail.com](mailto:thanh551419a@gmail.com) | [github.com/thanh551419a](https://github.com/thanh551419a) | [Google Play: Volley Ace 2D](https://play.google.com/store/apps/details?id=com.volleyace.sports2d&hl=vi) | linkedin.com/in/cao-minh-thanh

## PROFESSIONAL SUMMARY
Gameplay-focused C# and C++ Developer with practical production experience as a Game Developer Collaborator at CDIT (PTIT) and a released mobile game on Google Play Store (Volley Ace 2D). Focused on clean OOP gameplay architecture, custom deterministic 2D AABB physics, native C++ plugin (.dll/.so) integration, cross-version Unity compatibility (Unity 6 & Unity 2019.4 LTS), and enterprise telemetry SDK integration backed by automated CLI testing.

## TECHNICAL SKILLS
- **Languages:** C#, C++ (C++17/C++20), Python, Java, SQL
- **Gameplay & Architecture:** Object-Oriented Programming (OOP), Custom 2D AABB Collision & Kinematics, Sparse-Set ECS, Deterministic Fixed-Timestep Logic, JSON Data Sanitization
- **Engines, SDKs & Tools:** Unity (Unity 6, Unity 2019.4 LTS, Native P/Invoke Bridge), Axmol, TrackingLogSDK, Firebase Analytics, MongoDB, Android APK/AAB Release, Git

## SELECTED PROJECTS
### Contrast — 2D Chromatic Puzzle & Optical Physics Simulation Game (CDIT Project)
*Core Game Programmer (with Game Designer) | C#, Unity 6 & Unity 2019.4 LTS, Custom AABB Physics* | [GitHub: thanh551419a/Contrast](https://github.com/thanh551419a/Contrast)
- Engineered a custom deterministic 2D AABB movement and collision engine in C# (bypassing Unity Physics2D) to deliver exact chromatic phase-inversion mechanics (pass-through on matching color vs solid collision on contrasting color).
- Solved mid-overlap color-switching and moving-platform edge cases via a custom penetration resolver (< 50% shallow-axis MTV push-out vs >= 50% crush state) and axis-ordered carrier momentum transfer (Y-first rising, X-first descending).
- Designed modular OOP boundaries decoupling analytical Line/Circle trajectories, runtime level editing workflows, JSON schema repair/sanitization, and interactive Newton's Rings optical interference simulation into headless-testable C# modules.
- Served as primary codebase maintainer to integrate OpenUPM TrackingLogSDK telemetry and resolve C# 7.3, Input, and UI compatibility across Unity 6 and Unity 2019.4 LTS, validated by 91 standalone .NET CLI tests.

### Volley Ace 2D — Cross-Platform 2D Volleyball Game Live on Google Play Store
*Gameplay Simulation Architect & Lead Integrator | C++20 Native Plugin, C#, Unity 6, Android AAB* | [Google Play Store (Live)](https://play.google.com/store/apps/details?id=com.volleyace.sports2d&hl=vi) | [GitHub](https://github.com/thanh551419a)
- Designed and implemented the authoritative 60 Hz gameplay core (Sparse-Set ECS, analytical parabolic ball physics, swept net-collision fix, volleyball rule evaluation, and rule-based bot AI) running at 1.134 us/tick.
- Supervised OOP presentation architecture in Unity and validated zero-allocation snapshot data transfer (4,772-byte flat C-ABI contract, 0 B/tick managed GC) from Windows (.dll) and Android ARM64 (.so) native plugins.
- Configured Android NDK builds, StreamingAssets-to-persistentDataPath JSON extraction, 3-sink telemetry routing (HTTPS/MongoDB, TrackingLogSDK, Firebase Analytics), and Google Play Store production AAB release.

## EDUCATION
- **Posts and Telecommunications Institute of Technology (PTIT), Hanoi** — Major: Information Technology | English: TOEIC 555

## ADDITIONAL EXPERIENCE
### Game Developer Collaborator — CDIT (Institute of Information & Communications Technology, PTIT) (*Hanoi*)
- Collaborate with Game Designers to build educational physics games in Unity C#, maintaining core codebase stability across Unity 2019.4 LTS / Unity 6 and integrating enterprise telemetry pipelines.

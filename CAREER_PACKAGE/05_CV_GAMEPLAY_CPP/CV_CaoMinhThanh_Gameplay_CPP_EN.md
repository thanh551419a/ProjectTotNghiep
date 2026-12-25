# CAO MINH THANH
**Gameplay & C++ Game Programmer**

Ha Dong, Hanoi, Vietnam | [+84 XXX XXX XXX] | [thanh551419a@gmail.com](mailto:thanh551419a@gmail.com) | [github.com/thanh551419a](https://github.com/thanh551419a) | [Google Play: Volley Ace 2D](https://play.google.com/store/apps/details?id=com.volleyace.sports2d&hl=vi) | linkedin.com/in/cao-minh-thanh

## PROFESSIONAL SUMMARY
C++ Gameplay Programmer with hands-on R&D experience at CDIT (PTIT) and a published Android game on Google Play Store (Volley Ace 2D). Proven ability to build engine-agnostic C++20 gameplay cores from scratch—including Sparse-Set ECS storage, 1.134 us/tick deterministic fixed-timestep loops, analytical 2D ball/platform kinematics, and custom AABB collision solvers—originally developed on Axmol (Cocos2d-x C++) and deployed natively across Windows (.dll) and Android ARM64 (.so).

## TECHNICAL SKILLS
- **Languages:** C++ (C++17/C++20), C#, Python, Java, SQL
- **Gameplay & Systems:** Sparse-Set ECS, Deterministic Fixed-Timestep Simulation, Analytical 2D Physics & Parabolic Kinematics, Custom AABB & Swept Collision, OOP Architecture, C-ABI Native Plugins
- **Engines, DB & Tools:** Axmol / Cocos2d-x (C++), Unity (Native Plugin Host), CMake, Android NDK, MongoDB, Git, CLI Test Harnesses

## SELECTED PROJECTS
### Volley Ace 2D — Engine-Agnostic C++20 ECS Gameplay Core & Released Android Game
*C++ Core & Gameplay Architect | C++20, Axmol, CMake, Android NDK, C-ABI* | [Google Play Store](https://play.google.com/store/apps/details?id=com.volleyace.sports2d&hl=vi) | [GitHub](https://github.com/thanh551419a)
- Designed and hand-coded a zero-engine C++20 Sparse-Set ECS (ComponentPool<T>), decoupling persistent ComponentStorage (15 pools) from per-tick IntentStorage (3 pools) for cache-friendly O(1) iteration and zero per-tick heap allocations.
- Built a deterministic 16-step fixed-timestep simulation pipeline (1/60 s) executing at 1.134 us/tick (~49,605 ticks/s, 827x real-time headless match speed) with bit-exact state reproducibility across Windows, Android ARM64, and Axmol C++ clients.
- Implemented analytical parabolic ball trajectories (y = ax^2 + bx + c) for Serve, Bump, Set, 3-mode Spike, 2-phase Attack Serve, and 2-stage ground bounce, alongside a rule-based AI predicting landing coordinates and 3-touch team plays.
- Eliminated a high-speed net-collision deadlock (infinite velocity sign-flip oscillation inside thin net AABB bounds) via swept segment-entry position clamping and Top/Side overlap face arbitration.
- Validated flat extern "C" C-ABI snapshot contracts (4,772 B snapshot, 0 B/tick GC) to integrate the native C++ core (.dll/.so) into a cross-platform mobile client live on Google Play Store.

### Contrast — Custom 2D Collision & Optical Physics Puzzle Game (CDIT Project)
*Core Gameplay Programmer | C#, Custom Zero-Physics2D AABB Engine, OOP Architecture* | [GitHub: Contrast](https://github.com/thanh551419a/Contrast)
- Bypassed built-in engine physics to write a deterministic 2D AABB movement and collision solver from scratch for chromatic phase-inversion platforming (matching-color pass-through vs contrasting-color solid geometry).
- Engineered post-phase-swap overlap resolution (< 50% penetration shallow-axis MTV push-out vs >= 50% deterministic crush) and direction-ordered moving-platform carrier resolution (Y-first rising, X-first descending) preventing rider slip.
- Architected clean OOP boundaries across analytical Line/Circle trajectories, Newton's Rings optical interference gameplay (lambda = B * b / ((k - i) * R)), and 91 standalone CLI automated tests.

## EDUCATION
- **Posts and Telecommunications Institute of Technology (PTIT), Hanoi** — Major: Information Technology | English: TOEIC 555

## ADDITIONAL EXPERIENCE
### Game Developer Collaborator — CDIT (Institute of Information & Communications Technology, PTIT) (*Hanoi*)
- Programmed core gameplay physics, maintained cross-version engine compatibility (Unity 6 / 2019.4 LTS), and integrated enterprise TrackingLogSDK telemetry for university physics-lab simulation games alongside a Game Designer.

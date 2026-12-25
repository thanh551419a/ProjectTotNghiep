# Hi, I'm Cao Minh Thành — C++ & Gameplay Programmer

Game Programmer based in **Hanoi, Vietnam**, focused on **engine-agnostic C++20 gameplay architecture**, **deterministic 2D simulation & custom AABB physics**, and **modular OOP design**. Currently a **Game Developer Collaborator at CDIT (PTIT)** with a published mobile game live on **Google Play Store**.

- **Google Play Store (Live):** [Volley Ace 2D (`com.volleyace.sports2d`)](https://play.google.com/store/apps/details?id=com.volleyace.sports2d&hl=vi)
- **Email:** [thanh551419a@gmail.com](mailto:thanh551419a@gmail.com)
- **Education:** Information Technology @ **PTIT (Hanoi)** | TOEIC 555

---

### Core Technical Stack

- **Languages:** C++ (C++17 / C++20), C#, Python, Java, SQL
- **Gameplay & Systems:** Custom Sparse-Set ECS (`ComponentPool<T>`), Deterministic Fixed-Timestep Simulation (`60 Hz`), Analytical 2D Kinematics, Custom AABB & Swept Collision Solvers, OOP Architecture, C-ABI Native Interop
- **Engines, Databases & Build:** Axmol Engine (C++20 Cocos2d-x fork), Unity (`Unity 6` & `Unity 2019.4 LTS`), MongoDB, CMake, Android NDK (`arm64-v8a` `.so` / Windows `x64` `.dll`), Git

---

### Featured Projects

#### 1. Volley Ace 2D (*The Spike Cross Remastered*) — [Google Play Store](https://play.google.com/store/apps/details?id=com.volleyace.sports2d&hl=vi)
> **Engine-Agnostic C++20 Deterministic Volleyball Simulation Core & Cross-Platform Game**
- Hand-built a **Sparse-Set ECS** separating persistent `ComponentStorage` (15 pools) from per-tick `IntentStorage` (3 pools) with $O(1)$ lookup and contiguous array iteration.
- Executes a **16-step deterministic fixed-timestep pipeline** at **`1.134 µs/tick`** (~`49,605 ticks/s`, **`827×` real-time** headless simulation) with bit-exact state reproducibility.
- Solved analytical parabolic ball trajectories ($y = ax^2 + bx + c$), swept thin-net reflection clamping, 2-stage ground bounce, rule evaluation, and rule-based AI; originally built in **Axmol C++** and compiled natively to Windows `.dll` and Android ARM64 `.so`.

#### 2. [Contrast](https://github.com/thanh551419a/Contrast) — CDIT Optical Physics Gamification Project
> **2D Chromatic Phase-Inversion Platformer & Interactive Newton's Rings Simulation**
- Engineered a **custom zero-`Physics2D` deterministic AABB movement & collision solver** in C# supporting chromatic pass-through/solid platform toggling, `< 50%` shallow-axis MTV overlap escape vs `>= 50%` crush detection, and axis-ordered moving-platform carry.
- Designed modular OOP systems for parametric `Line`/`Circle` trajectories, JSON level sanitization, and interactive *Newton's Rings* interference measurement ($\lambda = \frac{B \cdot b}{(k - i)R}$), maintained across **Unity 6** & **Unity 2019.4 LTS** with **91 standalone `.NET` CLI tests**.

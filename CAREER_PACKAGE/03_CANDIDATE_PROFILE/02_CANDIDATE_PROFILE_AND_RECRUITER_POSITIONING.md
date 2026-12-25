# Phase 3 & Phase 4 — Verified Candidate Profile & Honest Recruiter Positioning

## 1. Consolidated Candidate Ground Truth (Post-Interview)

| Dimension | Confirmed Fact / Boundary |
| :--- | :--- |
| **Candidate** | **Cao Minh Thành** · Ha Dong, Hanoi, Vietnam · `thanh551419a@gmail.com` · `https://github.com/thanh551419a` |
| **Education** | **Posts and Telecommunications Institute of Technology (PTIT / Học viện Công nghệ Bưu chính Viễn thông)** — Major in Information Technology *(Per candidate instruction: omit GPA, omit expected graduation date, omit awards)*. |
| **English** | **TOEIC 555** (Solid technical documentation reading & written code/API comprehension). |
| **Real Work Experience** | **Game Developer Collaborator (Cộng tác viên Phát triển Game)** at **CDIT — Institute of Information and Communications Technology (Viện Công nghệ Thông tin và Truyền thông CDIT, PTIT)**.<br>• Core Game Programmer on **Contrast** (gamifying university optical physics experiments — *Newton's Rings & Wave Interference*); worked alongside a dedicated Game Designer.<br>• Primary source-code maintainer/developer integrating enterprise telemetry (`Sperush` / `com.trackinglog.sdk`) and resolving cross-version Unity 6 ↔ Unity 2019.4 LTS compatibility. |
| **Shipped Commercial / Live Store Proof** | **Volley Ace 2D** — Officially released and live on **Google Play Store**:<br>`https://play.google.com/store/apps/details?id=com.volleyace.sports2d&hl=vi` |
| **Public GitHub Proof** | Public repositories opened under `https://github.com/thanh551419a` (`core-os-lib`, `ProjectTotNghiep`, `Contrast`). |
| **Candidate's True Core Strengths (Self-Rated & Code-Verified)** | • **C++ Core & Architecture (`8/10`, Confidence `5/5` on ECS):** Personally designed and hand-wrote `ComponentPool<T>` (Sparse-Set ECS), `ComponentStorage` vs `IntentStorage` separation, 16-step deterministic gameplay loop, analytical parabolic ball physics, rule engine, rule-based AI, and the 4-hour swept/clamped net-reflection oscillation fix (originally built in **Axmol / Cocos2d-x C++** before decoupling into an engine-agnostic native library).<br>• **Data Structures & Algorithms (`8/10`):** Strong closed-book problem-solving readiness for studio live-coding tests.<br>• **Custom 2D Physics & OOP System Design (`Contrast`):** Personally built the zero-`Physics2D` deterministic AABB collision, chromatic phase-inversion, and overlap push-out physics; architected OOP class boundaries across modules.<br>• **Broad Polyglot Foundation:** C++, C#, Python, Java, SQL, MongoDB, CMake, Android NDK, Git. |
| **Strict Red Lines (DO NOT Over-Claim on CV)** | 1. **Unity UI / VFX / Audio / Cinemachine Internals (`6/10`, AI-implemented):** Candidate supervised OOP boundaries and verified data flow, while AI generated Unity presentation scripts. **Rule:** Never claim deep Unity rendering, shader, Animator internals, procedural WAV math, or Cinemachine tuning.<br>2. **Low-Level C-ABI Packing / Win32 Hot-Reload Boilerplate:** AI wrote `#pragma pack(4)` offsets and `LoadLibrary` shadow-copy boilerplate; candidate verified data integrity and invocation logic. **Rule:** Describe C-ABI at the architectural contract & validation level, not Win32 dynamic-loader tricks.<br>3. **Teammate Subsystems:** Zero claims on Java 17 `LogApiServer` (Chu Quang Vũ) or Python `DAgger` / Random Forest / `AITrainingInputSystem` (Lại Duy Đông). |

---

## 2. Phase 4 — Objective Technical Recruiter Assessment

### 2.1. Role Suitability & Priority Ranking (Evidence-Based)

*(Aligned with both forensic code evidence and your preference placing Unity/C# last)*

| Rank | Target Role | Eligibility Verdict | Recruiter Rationale |
| :---: | :--- | :--- | :--- |
| **#1** | **C++ Game Developer** *(Cocos2d-x / Axmol / Native Core / Porting / Cross-Platform C++)* | **STRONG FIT (Top Priority)** | Very few recent graduates in Hanoi have hand-written a working C++20 Sparse-Set ECS, analytical physics solver, and native `.dll`/`.so` library originally running on Axmol/Cocos2d-x, backed by `8/10` C++ & `8/10` DSA scores. Studios like **Gameloft Hanoi**, **Gear Inc**, **Virtuos / Sparx\***, and C++/Cocos teams will immediately value this. |
| **#2** | **Gameplay Programmer (C++ / Engine-Agnostic Math & Physics)** | **STRONG FIT (Top Priority)** | Across *both* projects, you refused black-box physics and solved real gameplay math problems yourself: parabolic ball trajectories, 4-hour continuous net-reflection deadlock fix, chromatic AABB phase-swap collision, and `<50%` overlap MTV push-out. This is the exact mindset Gameplay Leads hire for. |
| **#3** | **Fresher / Entry-Level Systems & Simulation Programmer** | **GOOD FIT (Fresher / Entry Tier)** | Strong fit for simulation, deterministic logic, native plugin integration, and data-oriented ECS roles. Not yet eligible for *Rendering / Graphics / Low-Level Engine Systems* (no DirectX/Vulkan/HLSL/custom allocator track record), so frame exclusively around **Gameplay Systems & Deterministic Simulation Architecture**. |
| **#4** | **C# / Unity Gameplay Developer** *(OOP & Custom Physics focus — Backup Track)* | **VIABLE BACKUP (Requires Careful Framing)** | Even though Unity internals are `6/10`, most Hanoi mobile studios (*Falcon, ABI, Onesoft, Bravestars, iKame*) hire Unity C# devs. By framing Version B around **C# OOP Architecture, Custom AABB Gameplay Physics, CDIT Serious-Game Experience, and a Live Google Play Release** (while omitting flashy Unity UI/VFX claims), you remain competitive without walking into Unity Editor trivia traps. |

---

### 2.2. Level Verdict: **Fresher vs Junior?**

- **Honest Market Verdict:** **High-Tier Fresher to Entry-Level Junior (`0.5 – 1 year` equivalent)**.
- **Where to apply as `Junior`:** C++ Gameplay / Native Core / Serious-Game Developer roles where **CDIT Collaborator experience + Live Google Play title (`Volley Ace 2D`) + C++20 ECS + `8/10` DSA/C++** put you ahead of candidates with 6–12 months of basic UI scripting.
- **Where to apply as `Fresher`:** Pure **Unity Developer** roles at big mobile publishers (because a strict Junior Unity interview expects `8/10` fluency on Unity `Animator`, Addressables, uGUI batching/rebuild, Profiler frame debugging, and ScriptableObject pipelines, where your current self-rating is `6/10`) and AAA **C++ Engine/Porting** studios (*Gameloft / Virtuos* Trainee/Fresher C++ tracks).

---

### 2.3. Competitive Advantages (Why Your CV Passes Screening)
1. **A Live Google Play Game URL (`com.volleyace.sports2d`):** 90%+ of student CVs link only unplayable GitHub repos. Recruiters click Play Store links first.
2. **Real Institutional R&D Experience at CDIT:** Being a **Game Developer Collaborator at CDIT** building an educational physics simulation game (*Contrast*) with enterprise telemetry (`TrackingLogSDK`) proves you have worked with a real Game Designer, external SDK specs, and legacy engine constraints (`Unity 2019.4 LTS`).
3. **Genuine C++ Data-Oriented Design (`Sparse-Set ECS`) + Custom Physics:** Hand-building `ComponentPool<T>` and separation of `IntentStorage` vs `ComponentStorage` is rare at entry level and signals strong software engineering fundamentals.
4. **`8/10` DSA + `8/10` C++ Test Readiness:** Major C++ studios in Hanoi filter heavily via timed C++/DSA tests (hackerrank/codility/paper test) before the first interview — your strongest test skill matches their hardest gate.

---

### 2.4. Rejection Risks & Claims Removed to Protect You in Interviews

| Risk / Dangerous Claim | Why It Could Fail You in an Interview | How We Neutralized It in Your CVs |
| :--- | :--- | :--- |
| **Over-claiming Unity UI, Cinemachine, Procedural Audio, or VFX** | A Senior Unity Dev will ask *"How does uGUI Canvas dirty-flag batching work?"* or *"Explain your procedural WAV synthesis math"* — instant red flag if AI wrote it (`6/10` Unity rating). | Stripped all Unity VFX/Audio/Cinemachine claims from CVs. Framed Unity strictly as a **thin cross-platform presentation host** consuming your C++ core or running your custom C# AABB physics. |
| **Over-claiming Win32 `LoadLibrary` Hot-Reload or exact `pack(4)` union offsets** | If a Systems Lead asks you to write `GetProcAddress` delegate marshaling or compute struct padding bytes for a union on paper and AI wrote that part, credibility drops. | Framed C-ABI honestly as **"flat `extern "C"` snapshot interface & cross-language data contract validation"** rather than claiming custom Win32 dynamic-linker engineering. |
| **Claiming Teammates' ML (`DAgger`/RF) or Backend (`Java LogApiServer`)** | Interviewers probe *"Why 100 trees? How did DAgger beta decay?"* or *"How did you configure Java TLS thread pools?"* | Completely excluded ML training and Java server claims; credited team boundaries cleanly while highlighting your `827×` real-time headless C++ simulation throughput. |
| **TOEIC 555 at International-Only Spoken-English Studios** | Foreign studios conducting 100% spoken-English technical rounds may hesitate on 555 TOEIC if highlighted poorly. | Listed honestly under Languages/Certifications for Vietnamese/Hanoi studios (where 555 TOEIC exceeds PTIT graduation standards and proves solid doc-reading), and prepared crisp 30s/60s/120s English spoken scripts in `10_INTERVIEW_PREPARATION/`. |

---

### 2.5. Must-Prepare Technical Topics Before First Interview (7-Day Focus)
1. **C++ Memory & STL Internals (Lock in your `8/10` → `9.5/10`):**
   - `std::vector` growth/reallocation invalidating pointers (and why `ComponentPool<T>` uses integer indices/EntityIds instead of raw pointers!).
   - Struct memory alignment & padding rules (why `char a; int b; char c;` is `12 bytes` instead of `6 bytes`, and what `#pragma pack(4)` changes) — takes 15 minutes to master and makes your C-ABI bridge 100% bulletproof!
   - `virtual` destructor, vtable/vptr cost vs ECS contiguous array iteration (Data-Oriented Design cache locality `L1/L2` cache lines).
   - RAII, Rule of 3/5, lvalue vs rvalue references (`std::move`).
2. **Your Two Signature Physics Stories (Draw on Whiteboard):**
   - **Story 1 (`Volley Ace 2D` — The 4-Hour Net Stuck Bug):** Explain step-by-step why naively flipping `vx = -vx` on AABB overlap leaves the ball still overlapping the net on `tick + 1`, flipping `-vx` back to `+vx` forever — and how pushing/clamping position outside the collision face + swept entry check guarantees single-reflection exit.
   - **Story 2 (`Contrast` — Chromatic AABB Overlap & Carrier Order):** Draw two overlapping rectangles after switching Black → White, compute `overlapX` vs `overlapY`, show `< 50%` area shallow-axis MTV push-out vs `>= 50%` crush death, and explain rising (`Y` then `X`) vs falling (`X` then `Y`) moving platforms.
3. **30-Minute Unity Survival Kit (For Hybrid/General Studios):**
   - Review just the 5 essential Unity basics: `Awake` → `OnEnable` → `Start` → `FixedUpdate` (fixed physics step) → `Update` → `LateUpdate` (camera); `struct` (stack/inline, no GC) vs `class` (heap, GC); Object Pooling vs `Instantiate/Destroy`; and how `[DllImport("SpikeCrossCore")]` loads `.dll` on Windows and `libSpikeCrossCore.so` on Android IL2CPP.

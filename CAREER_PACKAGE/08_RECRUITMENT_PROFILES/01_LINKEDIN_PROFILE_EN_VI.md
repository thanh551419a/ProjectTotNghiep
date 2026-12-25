# LinkedIn Profile Package (English & Vietnamese)

---

## 1. LinkedIn Headline Options (Max 220 chars — Pick Option A for C++/Gameplay Priority)

- **Option A (Recommended — C++ & Gameplay Focus):**
  `C++ & Gameplay Programmer | Custom ECS, Deterministic 2D Physics & OOP Architecture | Published "Volley Ace 2D" on Google Play | Game Dev Collaborator @ CDIT (PTIT)`
- **Option B (Balanced C++ / C# Game Programmer — Hanoi Studios):**
  `Game Programmer (C++ / C#) | Sparse-Set ECS & Custom 2D Collision Physics | Live Android Title on Google Play | Game Developer Collaborator @ CDIT`

---

## 2. LinkedIn "About" Section

### English Version
```text
I am a Gameplay and C++ Game Programmer based in Hanoi with hands-on production experience as a Game Developer Collaborator at CDIT (PTIT) and a published 2D sports action title live on Google Play Store (Volley Ace 2D).

My engineering focus is building deterministic gameplay logic, custom 2D physics, and clean data/OOP architectures from the ground up rather than relying blindly on black-box engine defaults:

• Engine-Agnostic C++20 Simulation: Designed and hand-implemented a custom Sparse-Set ECS (ComponentPool<T>) separating persistent state storage from per-tick intent storage, running a 16-step deterministic 60 Hz gameplay loop at 1.134 µs/tick (827x real-time headless simulation speed) across Windows (.dll), Android ARM64 (.so), and Axmol/Cocos2d-x C++.
• Custom 2D Kinematics & Collision Math: Built analytical parabolic ball trajectory solvers, swept thin-net collision resolution, and a zero-Physics2D C# AABB movement/overlap engine supporting chromatic phase-inversion mechanics and moving-platform carrier resolution.
• Production & Live-Ops Delivery: Experienced in collaborating with Game Designers at CDIT, maintaining cross-version Unity 6 / Unity 2019.4 LTS codebases, integrating enterprise telemetry SDKs (TrackingLogSDK, Firebase Analytics, HTTPS/MongoDB), and shipping production Android App Bundles (.aab) to Google Play.

Core Stack: C++ (C++17/20), C#, Data Structures & Algorithms, Sparse-Set ECS, OOP, Axmol / Cocos2d-x, Unity, Python, Java, SQL, MongoDB, CMake, Android NDK, Git.

Google Play (Volley Ace 2D): https://play.google.com/store/apps/details?id=com.volleyace.sports2d&hl=vi
GitHub: https://github.com/thanh551419a
Email: thanh551419a@gmail.com
```

### Bản Tiếng Việt (Dành cho HR Việt Nam)
```text
Mình là Lập trình viên C++ & Gameplay tại Hà Nội, hiện đang là Cộng tác viên Phát triển Game tại Viện CDIT (PTIT) và đã phát hành chính thức tựa game hành động thể thao 2D Volley Ace 2D trên Google Play Store.

Định hướng kỹ thuật cốt lõi của mình là nắm chắc cấu trúc dữ liệu, toán vật lý 2D và kiến trúc phần mềm (ECS & OOP) để tự chủ xây dựng lõi gameplay tất định thay vì phụ thuộc hoàn toàn vào vật lý hộp đen có sẵn của Engine:

• Lõi mô phỏng C++20 độc lập Engine: Tự thiết kế Sparse-Set ECS (ComponentPool<T>) tách biệt vùng lưu trữ trạng thái (ComponentStorage) và ý định theo nhịp (IntentStorage), vận hành vòng lặp 60 Hz tất định 16 bước với tốc độ 1.134 µs/tick (nhanh gấp 827 lần thời gian thực ở chế độ headless), biên dịch đa nền tảng Windows (.dll), Android ARM64 (.so) và Axmol/Cocos2d-x.
• Toán động học & Va chạm AABB 2D tự xây: Giải bài toán quỹ đạo parabol giải tích, chống kẹt phản xạ trên lưới mỏng và tự cài đặt bộ giải va chạm AABB/thoát chồng lấn 2D bằng C# cho cơ chế đảo pha màu trong dự án Contrast tại Viện CDIT.
• Thực chiến sản phẩm: Phối hợp trực tiếp cùng Game Designer, xử lý tương thích ngược Unity 6 về Unity 2019.4 LTS, tích hợp telemetry đa đầu nhận (TrackingLogSDK, Firebase, HTTPS/MongoDB) và phát hành game lên Google Play.

Google Play (Volley Ace 2D): https://play.google.com/store/apps/details?id=com.volleyace.sports2d&hl=vi
GitHub: https://github.com/thanh551419a
Liên hệ: thanh551419a@gmail.com
```

---

## 3. LinkedIn "Experience" Entry

- **Title:** `Game Developer Collaborator`
- **Company:** `CDIT — Institute of Information and Communications Technology (PTIT)`
- **Location:** `Hanoi, Vietnam`
- **Description:**
  - Programmed core 2D gameplay mechanics and custom deterministic AABB collision systems in C# for **Contrast**, an educational puzzle-platformer gamifying university optical physics experiments (*Wave Interference & Newton's Rings*), working directly alongside a Game Designer.
  - Served as primary codebase maintainer for cross-version engine compatibility (**Unity 6** to **Unity 2019.4 LTS**, C# 7.3) and integrated enterprise **TrackingLogSDK** behavioral telemetry validated by 91 automated `.NET` CLI tests.

---

## 4. LinkedIn "Projects" Entries

### Project 1: Volley Ace 2D — Engine-Agnostic C++20 Simulation Core & Released Android Game
- **URL:** `https://play.google.com/store/apps/details?id=com.volleyace.sports2d&hl=vi`
- **Description:**
  - Built a zero-engine C++20 Sparse-Set ECS (`ComponentPool<T>`) separating `ComponentStorage` (15 pools) from `IntentStorage` (3 pools), running a 16-step deterministic 60 Hz simulation at `1.134 µs/tick` (`827×` real-time headless speed).
  - Engineered analytical parabolic ball physics ($y = ax^2 + bx + c$), swept thin-net reflection clamping, volleyball rule evaluation, and rule-based bot AI; originally prototyped in Axmol C++ and compiled via CMake/NDK to Windows `.dll` and Android ARM64 `.so`.
  - Validated flat `extern "C"` C-ABI snapshot contracts (`4,772` bytes, `0 B/tick` managed GC) with a Unity presentation client and 3-sink telemetry, shipping live on Google Play Store.

### Project 2: Contrast — 2D Chromatic Phase-Inversion & Optical Physics Game (CDIT)
- **URL:** `https://github.com/thanh551419a/Contrast`
- **Description:**
  - Replaced Unity `Physics2D` with a custom deterministic C# AABB movement and overlap-escape engine supporting chromatic pass-through/solid platform switching (`< 50%` MTV push-out vs `>= 50%` crush state) and slip-free moving-platform carrier resolution.
  - Architected modular OOP systems for parametric `Line`/`Circle` trajectories, JSON level sanitization/runtime editing, and interactive *Newton's Rings* wavelength measurement ($\lambda = \frac{B \cdot b}{(k - i)R}$), backed by 91 standalone `.NET` CLI tests.

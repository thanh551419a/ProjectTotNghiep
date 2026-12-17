# 18 — RELEASE QA TEST PLAN & REGRESSION CHECKLIST (PHASE 8)

Tài liệu này phân biệt rạch ròi giữa **(A) Các bài kiểm thử tự động đã thực thi và có bằng chứng PASS trong workspace hiện tại** và **(B) Các bài kiểm thử bắt buộc phải thực thi trên bản `.aab` Release và thiết bị Android thật** sau khi hoàn thành bảo vệ đồ án tốt nghiệp.

---

## Phần A — Các Kiểm thử Đã Thực thi & Xác minh (`EXECUTED & VERIFIED`)

Các hạng mục dưới đây đã được chạy trực tiếp trên mã nguồn và artifact hiện tại, đạt **`0 FAIL`**:

| Mã Test | Hạng mục Kiểm thử | Công cụ / Binary Kiểm chứng | Kết quả Thực tế |
|---|---|---|---|
| `EXEC-01` | **C++20 Input Contract, Cooldown, Jump 80% Gate, 2-Phase Attack Serve, Spike Assist & Bump Assist** | `Release/build_core_tests/Release/P02InputContractTest.exe` | **`PASS (0 FAIL)`** — Xác minh toàn bộ hợp đồng đầu vào, khóa di chuyển ngang khi Spike Assist trên không, giữ nguyên 100% đỉnh nhảy và vị trí đỡ bóng `Bump Assist`. |
| `EXEC-02` | **C ABI Layout (`36B` Input, `156B` Entity, `4772B` Snapshot) & Snapshot Coverage** | `Release/build_core_tests/Release/SimSnapshotCoverageTest.exe` | **`PASS (69 checkpoints, 0 failures)`** — Khớp tuyệt đối kích thước byte và offset C++ <-> C#. |
| `EXEC-03` | **Fixed `1/60 s` Logic Timestep & Tách riêng RNG Slow-Motion (`Sim_GetPhysicsTick`)** | Kiểm toán mã nguồn `SimulationRuntime.cpp`, `TrajectoryUpdate.cpp` & bài test C++ | **`PASS`** — Logic vật lý chạy cố định `1/60 s` độc lập tốc độ thực thi; `PhysicsTick` không tăng ở frame đóng băng slow-motion. |
| `EXEC-04` | **Toàn vẹn Tham chiếu Script trên `12` Unity Scenes & `4` Prefabs** | Trình quét GUID YAML trên `3,698` MonoBehaviour instances | **`PASS (0 missing scripts)`** |
| `EXEC-05` | **Kiểm toán Manifest, Chữ ký, ZIP Alignment & `16 KB` ELF trên `13` tệp `.so` của APK hiện tại** | `aapt2`, `apksigner`, `zipalign`, `llvm-readelf` (SDK `36.0.0` / NDK `r27c`) | **`EXECUTED`** — Phát hiện chính xác `12/13` `.so` đạt `0x4000`, `libSpikeCrossCore.so` bị `0x1000`, quyền `BILLING` thừa, chữ ký `Android Debug` và rò rỉ `pve_log_config.local.json`. |

---

## Phần B — Kế hoạch Kiểm thử Hồi quy C++ Core (Bắt buộc chạy ngay sau khi Build lại `libSpikeCrossCore.so` `16 KB`)

> **Trạng thái hiện tại: `PLANNED (CHƯA CHẠY TRÊN NHÁNH RELEASE)`** — Phải đạt `100% PASS` sau khi thêm cờ linker `-Wl,-z,max-page-size=16384` trên nhánh `release/google-play`.

- [ ] **`CORE-01` — C ABI Byte-Size & Offset Lock:** Chạy `SimSnapshotCoverageTest` và `UnityDecoderHarness` xác nhận `sizeof(Input) == 36`, `sizeof(SimEntityData) == 156`, `sizeof(data) == 4772`, `0` sai lệch endianness/alignment giữa Windows `x86_64` và Android `arm64-v8a`.
- [ ] **`CORE-02` — Deterministic Replay (`60 Hz` vs Headless):** Chạy cùng một chuỗi input và random seed với `Sim_SetSlowMotionEnabled(1)` và `Sim_SetSlowMotionEnabled(0)` -> xác nhận `Sim_GetPhysicsTick()`, vị trí bóng, vị trí nhân vật và quyết định của AI Bot trùng khớp `100%` ở mọi tick vật lý.
- [ ] **`CORE-03` — Fixed Timestep & Cooldown Accuracy:** Chạy `P02InputContractTest` kiểm tra chính xác thời gian hồi chiêu `Bump (300ms khi chạm bóng)`, `Slide`, `Serve (0ms)` và khôi phục tốc độ di chuyển sau khóa hành động.
- [ ] **`CORE-04` — Ball Trajectory, Swept Net Handshake & 2-Stage Ground Bounce:** Xác nhận quỹ đạo parabol `(a, b, c, v0)`, không kẹt góc trên lưới `[1337.2, 1374.0]`, nảy bóng 2 giai đoạn và reset `stateFrame == 0` không trễ.
- [ ] **`CORE-05` — Character Movement, Buff Speed (Hold-`Bump`) & AI Bot Behavior:** Xác nhận tốc độ di chuyển cơ bản, suy giảm theo thể lực, tăng tốc cứu bóng khi giữ `Bump` trước cú đập mạnh và phản xạ đỡ/chuyền/đập của AI Bot.
- [ ] **`CORE-06` — ELF `16 KB` Alignment Readback:** Chạy `llvm-readelf -l libSpikeCrossCore.so` xác nhận mọi `LOAD` segment đều có `Align = 0x4000`.

---

## Phần C — Checklist QA Bản Release `.aab` trên Thiết bị Android Thật & Máy ảo `16 KB`

> **Trạng thái hiện tại: `PLANNED (CHƯA THỰC THI TRÊN BẢN AAB)`** — Cài đặt từ `.aab` qua `bundletool install-apks` lên thiết bị thật để kiểm tra.

### 1. Cài đặt Sạch, Khởi động & Định danh (`Install & First Launch`)
- [ ] **`AND-01` — Clean Installation:** Gỡ hoàn toàn mọi bản APK cũ (Package Name cũ & mới), cài đặt từ `.aab` qua `bundletool`. Kiểm tra tên hiển thị dưới icon đúng `[GAME_NAME]`, icon Adaptive hiển thị sắc nét không bị viền trắng/cắt chữ.
- [ ] **`AND-02` — First Launch (Online):** Mở game lần đầu khi có Wi-Fi/4G. Kiểm tra splash screen mượt, vào thẳng `MainMenu` trong `< 4 giây`, không hiện bất kỳ popup xin quyền nguy hiểm nào của hệ điều hành.
- [ ] **`AND-03` — Firebase Init & Anonymous Auth:** Kiểm tra logcat (trên bản test nội bộ) hoặc bảng Firestore `users/{uid}` xác nhận tạo thành công `user_id` ẩn danh duy nhất, lưu cache vào `firebase_identity.json` và giữ nguyên cùng một `user_id` ở các lần mở lại tiếp theo.
- [ ] **`AND-04` — Privacy Policy & Account/Data Deletion UI (`P0-05`):** Mở Settings -> kiểm tra hiển thị mã `User ID`, bấm nút **Privacy Policy** mở đúng trang HTTPS công khai, bấm thử quy trình **Delete Account & Data** xóa sạch dữ liệu và tạo lại trạng thái mới sạch sẽ.

### 2. Điều kiện Mạng Khắc nghiệt & Khả năng Chịu lỗi (`Network Resilience`)
- [ ] **`NET-01` — Offline First Launch (Chế độ Máy bay từ lần mở đầu tiên):** Xóa dữ liệu ứng dụng, bật Airplane Mode, mở game và chơi trọn vẹn Tutorial + 1 trận PvE. Xác nhận **không treo màn hình chờ Firebase**, không văng exception chưa bắt, tiến trình lưu cục bộ đầy đủ.
- [ ] **`NET-02` — Backend Server Unavailable (VPS tắt / hết hạn / chặn cổng `8443`):** Chơi hết 1 trận đấu khi endpoint log server không phản hồi. Xác nhận kết thúc trận, trao thưởng Vàng/EXP/Sao diễn ra tức thì `0 ms` độ trễ UI; tệp spool trong `pending_match_logs/` không phình quá giới hạn `60` tệp.
- [ ] **`NET-03` — Slow Network & Network Switching (Chuyển Wi-Fi <-> 4G giữa trận):** Rút Wi-Fi chuyển sang 4G ngay khi đang ở điểm `14 - 13` rồi kết thúc trận. Xác nhận không giật khung hình `60 FPS`, các gói `Start / Action / End` tự động flush bù mà không trùng lặp dữ liệu.
- [ ] **`NET-04` — AI Model / Remote Asset Fallback:** Xác nhận Bot C++ cục bộ hoạt động độc lập `100%` không phụ thuộc tải model qua mạng (và nếu tương lai bật tải model từ xa thì khi tải lỗi phải tự động fallback về Bot mặc định trong `< 1s`).

### 3. Toàn bộ Chức năng Gameplay & Meta Scenes (`Functional Walkthrough`)
- [ ] **`FUNC-01` — Tutorial Loading (`TutorialStage1..3`):** Chơi liền mạch qua cả 3 màn hướng dẫn; kiểm tra khóa nút phụ giúp tập trung vào đúng kỹ năng đang học, nút di chuyển luôn hoạt động, chuyển màn nhanh không kẹt fade.
- [ ] **`FUNC-02` — Scene Transitions & Back Navigation:** Chuyển qua lại liên tục 20 lần giữa `MainMenu` <-> `PvECampaign` <-> `PvPArena` <-> `ShopScouting` <-> `PlayerManagement` <-> `PlayerUpgrade` <-> `InventoryVault`. Xác nhận hiệu ứng chuyển cảnh dịu mắt, nút Back không bị stack chồng lặp scene.
- [ ] **`FUNC-03` — PvE Campaign & Match Completion:** Vào màn 1 đến màn 3, thắng trận, kiểm tra cộng đúng Sao, Vàng, EXP và `+1` Kim cương lần đầu đạt 3 sao; kiểm tra nút Chơi tiếp màn sau chạy đúng hiệu ứng vào trận.
- [ ] **`FUNC-04` — PvP Arena Matchmaking & Escrow:** Chọn mức phí Kim cương, bấm `PLAY`, kiểm tra hiệu ứng nền tối + cuộn dọc khung chân dung kèm tiếng tích tắc cơ học -> lộ diện AI Rival -> màn hình `VS` -> vào trận -> thắng nhận `2x` thưởng, hoặc thoát giữa trận bị xử thua trừ đúng khoản tạm giữ không phát sinh đúp Kim cương.
- [ ] **`FUNC-05` — Shop Scouting (`x1` & `x10`):** Mở bảng tỉ lệ rơi (`D-`..`S`), quay `x1` và `x10`, kiểm tra trừ đúng Kim cương và cầu thủ mới xuất hiện ngay trong `PlayerManagement` / mảnh ghép vào `InventoryVault`.
- [ ] **`FUNC-06` — Character Management & Upgrade:** Đổi cầu thủ ra sân chính, nâng cấp `ATK / DEF / SPD / JMP` kiểm tra trừ đúng Vàng & EXP theo hệ số từng chỉ số, hiển thị màu cam Breakthrough và `MAX/<max>`, kiểm tra nút giảm chỉ số hoạt động đúng thiết kế.
- [ ] **`FUNC-07` — Gameplay Visuals & New Court Background:** Kiểm tra ảnh nền sân đấu mới hiển thị sắc nét trên màn hình tỉ lệ `16:9`, `19.5:9` và `20:9` (camera đục lỗ / tai thỏ), không lộ mép đen khi sân nghiêng `15%`, song ngữ Việt/Anh không lỗi dấu tiếng Việt.

### 4. Vòng đời Hệ điều hành, Bộ nhớ, Ổn định & Thiết bị `16 KB` (`OS Lifecycle & Compatibility`)
- [ ] **`SYS-01` — Pause / Resume & Cuộc gọi đến:** Đang trong pha bóng trên không -> bấm nút Home ẩn ứng dụng 60 giây + khóa màn hình -> mở lại game. Xác nhận âm thanh BGM/SFX không bị rè/mất tiếng, vệt bóng `TrailRenderer` không bị đứt gãy dị dạng, kết nối C++ Core không crash.
- [ ] **`SYS-02` — Force Termination & Save Persistence:** Nâng cấp cầu thủ và thắng 1 trận PvE -> vuốt đóng hẳn ứng dụng khỏi đa nhiệm ngay lập tức -> mở lại kiểm tra `player_data.json` và `settings_config.json` không bị hỏng JSON (zero save corruption).
- [ ] **`SYS-03` — Memory, Thermal, Crash & ANR (`30 phút` liên tục):** Chơi liên tiếp 10 trận đấu trên thiết bị tầm trung (RAM `4 GB`–`6 GB`). Theo dõi Android Studio Profiler / `adb shell dumpsys meminfo`: RAM ổn định không rò rỉ tăng dần qua từng lần đổi scene, **`0` Native Crash (`SIGSEGV`/`SIGABRT`)**, **`0` ANR (`Input dispatching timed out > 5s`)**.
- [ ] **`SYS-04` — Kiểm thử Bắt buộc trên Môi trường `16 KB Page Size`:**
  - Khởi tạo **Android Emulator (Android 15/16 System Image — `ARM64` hoặc `x86_64` với nhân `16 KB Page Size` trong Android Studio SDK Manager)** hoặc thiết bị thật Pixel 8/9 bật tùy chọn nhà phát triển **`Boot with 16KB page size`**.
  - Kiểm tra `adb shell getconf PAGE_SIZE` trả về **`16384`**.
  - Cài đặt bản `.aab` qua `bundletool` và chơi trọn vẹn 2 trận bóng chuyền -> xác nhận `dlopen("libSpikeCrossCore.so")` nạp thành công `100%` không lỗi căn lề ELF!

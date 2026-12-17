# BÁO CÁO KIỂM THỬ HỆ THỐNG GHÉP TRẬN PVP & TRÌNH DIỄN TRƯỚC TRẬN DÙNG CHUNG (KHÔNG DÙNG ẢNH CHỤP)

## 1. Phương pháp & Môi trường kiểm thử
- **Công cụ thực thi:** Tương tác trực tiếp với Unity Editor `6000.5.8f1` đang mở thông qua `unityMCP` kết hợp hạ tầng `UiUxRegressionHarness` (`SceneSuite` + `PreMatchSuite`) và `P05MetaProgressionAcceptanceTests`.
- **Nguyên tắc kiểm chứng:** 100% kiểm tra trạng thái runtime, cây `RectTransform`, `CanvasGroup`, `RectMask2D`, tương tác click qua `EventSystem` raycast, bộ đếm sự kiện âm thanh, trạng thái `AsyncOperation` và đọc ngược chỉ số nhân vật từ bộ nhớ C++ qua `SpikeNativeBridge.TryGetCharacterStats`. **Không chụp ảnh màn hình, không phân tích dữ liệu ảnh.**
- **Bảo toàn dữ liệu người chơi:** Toàn bộ quá trình chạy tự động sao lưu và khôi phục nguyên trạng `player_data.json` và `settings.json` qua `BackupIsolatedPlayerSave()` / `RestoreIsolatedPlayerSave()`.

## 2. Tổng hợp kết quả kiểm thử

| Bộ kiểm thử | Tổng số Assertion | PASS | FAIL | BLOCKED | NOT TESTED | REQUIRES VISUAL REVIEW |
|---|---:|---:|---:|---:|---:|---:|
| **Pre-Match E2E & Responsive Suite (`PM-*`)** | 26 | **26** | 0 | 0 | 1 | 3 |
| **P05 Deterministic Acceptance Suite (`M01..M14`)** | 60 | **60** | 0 | 0 | 0 | 0 |
| **Existing UI/UX Meta SceneSuite (`MM/PVE/PVP/SHP`)** | 20 | **20** | 0 | 0 | 0 | 0 |
| **Tổng cộng** | **106** | **106** | **0** | **0** | **1** | **3** |

*(Chi tiết dữ liệu JSON đầy đủ được lưu tại `PVP_PVE_PREMATCH_REGRESSION_RESULTS.json`.)*

## 3. Kết quả chi tiết các nhóm Assertion mới (`26 / 26 PASS`)

### 3.1. Vòng đời ứng viên, Kinh tế & Cuộn dọc Slot-Reel PvP (`PM-PVP-01..10`)
- **`PM-PVP-01` (PASS):** Vào `PvPArena` sinh đúng `4` ứng viên độc lập cho 4 mốc cược (`3, 5, 8, 10 ◆`) với `OVR` và chỉ số nhân theo mốc cược.
- **`PM-PVP-02` (PASS):** Nút xúc xắc thủ công `Btn_RollRivalDice` bị ẩn hoàn toàn (`activeInHierarchy = false, interactable = false`); `0` đối tượng `Text` đang hiển thị làm lộ tên đối thủ trước khi bấm `Play`.
- **`PM-PVP-03` (PASS):** Chuyển đổi qua lại các mốc cược (`3 → 5 → 8 → 5 ◆`) giữ nguyên `batchEpoch` và `generationId`, không sinh lại ứng viên.
- **`PM-PVP-04` (PASS):** Khi số dư Kim Cương không đủ (`2 < 5 ◆`), hệ thống chặn vào trận, mở hộp thoại cảnh báo và giữ nguyên số dư (`diamonds = 2, escrow = 0`).
- **`PM-PVP-05` (PASS):** Bấm `Play` ở mốc `5 ◆` khóa chặt mốc cược, trừ ký quỹ đúng 1 lần (`100 → 95 ◆`, `escrow = 5 ◆`) và vô hiệu hóa mọi thao tác bấm `Play` lặp hoặc đổi mốc cược trong suốt chuỗi trình diễn.
- **`PM-PVP-06` (PASS):** Trong suốt pha `SlotReelSpinning`: `RectMask2D` hoạt động, **`0` thành phần `Text` tồn tại trong dải cuộn `ReelStripContent`**, bảng `Reveal` ẩn hoàn toàn, độ lệch vị trí khung chọn trung tâm `= 0.000 px`, chiều cuộn đơn điệu từ trên xuống dưới (`topToBot = true`), và nút `Skip` bị khóa hoàn toàn ở PvP (`noSkip = true`).
- **`PM-PVP-07` (PASS):** Thời lượng cuộn thực tế đạt `1.92s` (khớp mục tiêu `~2.0s`), ô avatar đối thủ đã khóa dừng trùng tâm khung chọn với độ lệch dọc **`centerDeltaY = 0.00 px`**, ghi nhận đúng `18` lần cắt ranh giới ô, phát `18` xung âm thanh lẫy cơ khí `SlotReelTick` và đúng **`1`** âm thanh chốt dừng `SlotReelStop`.
- **`PM-PVP-08` (PASS):** Pha `RivalReveal` chỉ mở sau khi cuộn đã dừng hẳn, hiển thị khớp 100% chân dung, tên, hạng hiếm, `OVR` và 4 chỉ số `ATK/DEF/SPD/JMP` của ứng viên đã khóa.
- **`PM-PVP-09` (PASS):** Sau khi vào `GameplayStage`, đối thủ trong `SpikeMetaSession` và 4 chỉ số thực tế đọc từ C++ (`SpikeNativeBridge.TryGetCharacterStats`) khớp tuyệt đối với ứng viên đã mở (`(176, 161, 174, 174) == (176, 161, 174, 174)`), cảnh được kích hoạt đúng `1` lần và toàn bộ lớp phủ trình diễn đã được dọn sạch (`coords = 1`, Canvas tắt).
- **`PM-PVP-10` (PASS):** Khi kết thúc trận và quay lại `PvPArena`, hệ thống tự sinh lô ứng viên mới (`newEpoch > prevEpoch`) và không lặp lại ngay tổ hợp đối thủ vừa tiêu thụ ở mốc `5 ◆`.

### 3.2. Luồng trình diễn PvE & Tính năng Skip độc quyền (`PM-PVE-01..08`)
- **`PM-PVE-01..04` (PASS):** Chọn màn PvE sử dụng trực tiếp Boss cố định của màn (`stage_01: ROOKIE BLOCKER`), không đi qua `SlotReelSpinning`, hiển thị nút `BỎ QUA ››`, trình diễn đầy đủ `OpponentReveal → VersusIntro → Loading → SceneTransition → GameplayStage` và nạp đúng chỉ số Boss `(25, 75, 80, 95)` vào C++.
- **`PM-PVE-05..08` (PASS):** Bấm `Skip` (kể cả bấm dồn 3 lần liên tiếp ở `OpponentReveal` hoặc bấm ở `VersusIntro`) hoạt động luỹ đẳng (`clickCount = 3`, `transCount = 1`, `actCount = 1`), bỏ qua ngay hoạt ảnh tùy chọn để vào `Loading` nhưng **không thể bỏ qua điều kiện sẵn sàng thật của `LoadSceneAsync`** (giữ an toàn ở `82.6%` với `0` lần kích hoạt cho đến khi cổng sẵn sàng mở).

### 3.3. Thành phần dùng chung, Cổng tải trận & Đa tỉ lệ màn hình (`PM-SHR-01..03`, `PM-RESP-*`)
- **`PM-SHR-01` (PASS):** `VersusIntro` lấy màu từ `SpikeMetaVisualFactory.ResolveRarityColor`; khi 2 nhân vật cùng hạng hiếm vẫn giữ nguyên màu gốc nhưng phân tách độ sáng hai bên `ΔLuminance = 0.095 >= 0.04`; tia sét chéo kích hoạt đầy đủ và `0 px²` chồng lấn giữa các bảng tên và huy hiệu `VS`.
- **`PM-SHR-02` (PASS):** Thanh tiến trình `Loading` tăng mượt và dừng ở ngưỡng `82.7%` khi cảnh chưa sẵn sàng kích hoạt (`maxPreReady = 82.7% < 100%`), chỉ lên `100%` sau khi cảnh thật đã nạp xong.
- **`PM-SHR-03` (PASS):** Trạng thái tắt tiếng (`sfxMuted`) được tôn trọng; `0` lỗi hay ngoại lệ runtime trong toàn bộ chuỗi kiểm thử.
- **`PM-RESP-16:9_FHD`, `16:10_WUXGA`, `4:3_Tablet`, `19.5:9_Mobile`, `20:9_MobileCutout` (`5 / 5 PASS`):** Khung chọn trung tâm căn giữa chính xác, không tràn chữ, độ tương phản tên nhân vật đạt `17.8:1` (`>= 7.0:1`), `0 px²` chồng lấn ngoài ý muốn và tuân thủ vùng an toàn tai thỏ `MetaSafeAreaFitter`.

## 4. Các hạng mục chưa kiểm thử vật lý & Cần người dùng duyệt cảm quan cuối
- **`NOT TESTED` (1 hạng mục):** Chưa kiểm thử trực tiếp trên thiết bị điện thoại Android vật lý (mới kiểm chứng thông qua mô phỏng độ phân giải `19.5:9`, `20:9` và `MetaSafeAreaFitter` trong Unity Editor).
- **`REQUIRES VISUAL REVIEW` (3 hạng mục cảm quan cần con người đánh giá):**
  1. Cảm nhận độ mượt thẩm mỹ và nhịp nhấn dừng của cuộn dọc Slot-Reel (`2.0s`).
  2. Cảm nhận thẩm mỹ thị giác của hiệu ứng tia sét chéo anime, chớp sáng ngắn và bố cục đối đầu trong `VersusIntro`.
  3. Cảm nhận âm sắc thực tế của tiếng lạch cạch cơ khí `SlotReelTick`, tiếng chốt dừng `SlotReelStop` và âm thanh va chạm `VersusImpactHit` trên thiết bị phát âm thanh của người chơi.
- **Vấn đề tồn đọng / Hồi quy mới:** **0** (không còn lỗi biên dịch hay hồi quy chức năng nào).

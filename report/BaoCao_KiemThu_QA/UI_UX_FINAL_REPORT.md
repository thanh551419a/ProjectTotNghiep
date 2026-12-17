# THE SPIKE CROSS REMASTERED — BÁO CÁO NGHIỆM THU UI/UX & HỒI QUY CUỐI CÙNG (`UI_UX_FINAL_REPORT.md`)

**Dự án:** The Spike Cross Remastered (`Unity 6000.5.8f1` URP — Target: PC & Android)  
**Tài liệu tham chiếu gốc:** `UI_UX_AUDIT_REPORT.md` · `UI_UX_SCENE_SCORES.md` · `UI_UX_IMPROVEMENT_BACKLOG.md`  
**Tệp dữ liệu kiểm thử máy đọc:** `UI_UX_REGRESSION_RESULTS.json`  
**Chế độ kiểm chứng:** Trực tiếp trên Unity Editor runtime qua `Unity MCP` bằng hình học `RectTransform`/`GetWorldCorners()`, `TextGenerator`, độ tương phản WCAG và tương tác con trỏ `EventSystem`/`GraphicRaycaster` (**`0` ảnh chụp màn hình · `0` dữ liệu hình ảnh · `0` subagent**).

---

## 1. Tổng Quan Kết Quả Giải Quyết Backlog (`26` Vấn Đề + `8` Hạng Mục `KEEP AS IS`)

- **Đã khắc phục hoàn toàn & xác minh `PASS` (`21/26` mã lỗi — bao gồm `100%` lỗi `P0`):**
  - **Nhóm `P0` (`2/2` hoàn tất):** `UI-001` (xóa hoàn toàn chồng lấn nút `"▶ RESUME"` trong `PauseCard` trên cả 5 scene sân đấu), `UI-002` (ẩn & khóa công cụ cheat `⚡ RAM STATS` khỏi `GameplayStage` và `TutorialStage1..3`, cô lập trong sandbox `New Scene` kèm nâng tương phản lên `21.00:1`).
  - **Nhóm `P1` (`6/8` hoàn tất toàn phần + `1` hoàn tất một phần):** `UI-003` (xóa lỗi cắt chữ CTA Tiếng Việt `"CHIẾN DỊCH"` & `"ĐẤU TRƯỜNG"` trên `MainMenu`), `UI-004` (thống nhất bảng màu Hạng `A = #C96842` trên cả 3 hàm resolver và đổi toàn bộ khung thẻ Gacha/Pool/Stage/Boss sang viền rỗng 9-slice), `UI-005` (dời hộp thoại Huấn luyện viên lên nửa trên sân đấu với `0 px²` chồng lấn nút cảm ứng và tự động làm mờ/khôi phục nút khi vào bài tập), `UI-006` (hiển thị Huy hiệu Hạng + `LV · OVR` + thanh cuộn `6px` trên lưới `PlayerManagement`), `UI-007` (căn đối xứng 3 nút đáy cách nhau `20.7px` ở màn Kết quả & nới nút `PvPForfeitConfirm`), `UI-008` (khóa biên `SubMeta` ở `MainMenu` và `P2Meta` ở `PvPArena` đạt `0 px²` đè icon/xúc xắc), `UI-009 Part B` (khôi phục sự kiện click quay xúc xắc & đổi giao diện nút tối màu).
  - **Nhóm `P2` (`9/11` hoàn tất toàn phần + `1` hoàn tất một phần):** `UI-011` (`0` khung dây `DebugHitboxRect` trên sân người chơi), `UI-012` (đồng bộ `CrispUiText` trong `SettingsModal` & nâng tương phản `RESET SAVE` lên `5.40:1`), `UI-013` (chuẩn hóa tay kéo Slider âm lượng vuông `28.0x28.0px`, tỷ lệ `1.00:1`), `UI-014` (dịch đầy đủ Tiếng Việt cho `SettingsModal`, `ConfirmModal` `"THOÁT TRÒ CHƠI?"` và `TutorialStage1..3`), `UI-015` (thêm nhãn phụ `DockMicroLabel` `13pt` + hiệu ứng nhấn trên `TopHudBar` & hiển thị đích lùi thực tế `"PLAYERS"` trên nút Back), `UI-016` (định dạng `:N0` có dấu phẩy cho kim cương, thêm `"…"` vào `ShortName`, nâng tương phản `RightTeamLabel` lên `6.13:1`), `UI-017` (ẩn vòng `bioPoolRing` trùng lặp và hiện `BioRarityBadge` + `OVR 100 → 102` trực tiếp khi cộng điểm ở `PlayerUpgrade`), `UI-018` (tự chọn đá ghép được khi mở `InventoryVault`, ẩn công thức giả ở bậc `S`, bỏ tiền tố kỹ thuật `[WS - *]`), `UI-019` (đồng bộ font `fini_font_semibold` cho nút sân đấu & bù `SafeArea` cho checklist Tutorial), `UI-021 Parts A/B/C` (tăng `SkipPhaseBtn` lên `176x54px`, thêm gợi ý hướng kéo `SPIKE` ở Màn 2 và tín hiệu `80%` đỉnh nhảy ở Màn 3).
  - **Nhóm `P3` (`4/5` hoàn tất):** `UI-022` (cân chỉnh cỡ ký tự kim cương `<size=75%>◆</size>`), `UI-023` (tách thanh đối đầu `H2H` khỏi nhãn trung tâm ở `PvPArena`), `UI-024` (thêm hộp gợi ý chiến thuật `CoachTacticalTipBox` trên `DefeatCard`), `UI-026` (thêm viền kép & nền vàng ấm nhẹ cho vùng mục tiêu sàn Tutorial).
- **Hoãn có chủ đích theo Quy tắc Bảo vệ Kiến trúc & Thiết kế (`5` mục/phần mục):** `UI-009 Part A`, `UI-010`, `UI-020`, `UI-021 Part D`, `UI-025` (chi tiết tại Mục 5).
- **Bảo tồn `KEEP AS IS`:** Giữ nguyên `100%` toàn bộ `KEEP-01` .. `KEEP-08` và vượt qua trọn vẹn `60/60` kiểm thử hợp đồng `P05` (`M01..M14`).

---

## 2. Bảng Đối Chiếu Số Đo Trước & Sau Khi Khắc Phục (`VERIFIED`)

| Hạng mục kiểm chứng | Trước khi sửa (*Baseline Audit*) | Sau khi sửa (*Verified Runtime*) | Mã Assertion |
|---|---|---|---|
| Va chạm `PauseCard/Btn_Resume` vs `Row_SpikeAssist` / `Row_Language` | `351x24px` (`8,424 px²`) & `139x22px` (`3,058 px²`); chặn click Resume | **`0 px²` (`ov = 0, 0, 0`)**; raycast click `Btn_Resume` hoạt động `100%` | `GP-04`, `GP-05`, `NS-02` |
| Trạng thái công cụ dev `⚡ RAM STATS` ở `GameplayStage` & `TutorialStage1..3` | Hiển thị công khai (`182x56`), cho phép sửa RAM giữa trận cược/chiến dịch | **`hidden = True`, `blocked = True`**; cô lập ở `New Scene` (tương phản `2.02:1 -> 21.00:1`) | `GP-01`, `NS-01`, `TutorialStage1..3-02` |
| Nhãn CTA Tiếng Việt trên `MainMenu` (`Btn_PlayPvETicket` & `Btn_PlayPvPArena`) | Hộp `172px` & `106px`, cắt chữ thành `"▶ CHIẾN D"` & `"ĐẤU TI"` | Hộp **`246px`** (`"CHIẾN DỊCH"`, `fit=True`) & **`180px`** (`"ĐẤU TRƯỜNG"`, `fit=True`) | `MM-01`, `MM-02` |
| Tương phản thẻ Gacha `10×` & `PoolModal` (`ShopScouting`) + màu Hạng `A` | Tương phản **`1.97:1`** (`10×`) & **`1.42:1`** (`PoolModal`); lệch màu `#C96842` vs `#52C97A` | Viền rỗng `hollow=True`, tương phản **`17.32:1`** (tên) & **`5.25:1`** (chỉ số phụ); `100%` Hạng `A = #C96842` | `SHP-01..04`, `PVE-01..02` |
| Va chạm hộp thoại Huấn luyện viên vs cụm nút điều khiển (`TutorialStage1..3`) | Đè 5 nút (`126,874 px²`), `AdvanceDialogueBtn` đè `JUMP` (`94x36px`) | **`0 px²`**; làm mờ nút `alpha=0.25, blocksRaycasts=false` khi thoại & khôi phục `1.0` khi tập | `TutorialStage1..3-01,04` |
| Thông tin thẻ cầu thủ trên lưới `PlayerManagement` (`OwnedRosterScrollGrid`) | Không có Hạng, không có `OVR`, không có `Scrollbar` | Huy hiệu Hạng + `'LV.31 · OVR 192'` (`ov=0 px²`, tương phản **`11.61:1`**) + `Scrollbar` `6px` | `PM-01..03` |
| Khoảng cách 3 nút đáy `DefeatCard` / `PvPSettlement` & nút `PvPForfeitConfirm` | Chồng mép `-14.0px` (`8x39px` overlap); nút Forfeit `0px` padding & lặp tiêu đề | Khoảng hở đối xứng **`20.7px` / `20.7px`** (`ov = 0 px²`); nút Forfeit `316x68` (`fit 281/288px`) | `GP-06..08` |
| Tràn chữ `HeroPill/SubMeta` (`MainMenu`) & `P2Meta` (`PvPArena`) | Đè lên `Chevron` (`513/408px`) và đè lên `Btn_RollRivalDice` (`215px` tràn) | **`fit = True`, `ov = 0 px²`** ở cả hai scene; click `Btn_RollRivalDice` quay mượt (`rolling=True`) | `MM-03`, `PVP-01,02` |
| Tỷ lệ khung hình tay kéo `Slider` âm lượng (`SettingsModal` & `PauseCard`) | Méo dọc hình bầu dục `28x66px` (`0.42:1`) do `Slider.UpdateVisuals()` | Khóa chuẩn hình vuông **`28.0x28.0px` (`aspect = 1.00:1`)** | `MM-06`, `GP-05` |
| Tương phản chữ cảnh báo đỏ (`RESET SAVE`, `RightTeamLabel`, `DEFEAT`) | `#CE4E3E` đạt `3.75:1` (`Settings`) và `4.24:1` (`Scoreboard`) — dưới ngưỡng `4.5:1` | Nâng lên `#F06A5B` đạt **`5.40:1`** (`Settings`) và **`6.13:1`** (`Scoreboard`) | `MM-07`, `GP-03` |
| Khung dây debug `DebugHitboxRect` & font nút điều khiển sân đấu | `2` khung dây active; nút hành động dùng `LegacyRuntime.ttf` | **`0` khung dây active** trên scene người chơi; đồng bộ font **`fini_font_semibold`** | `GP-02,03`, `TutorialStage1..3-02` |
| Trạng thái `PlayerUpgrade` (`BioHeaderPlaque`) & `InventoryVault` | Lặp 2 vòng Pool lệch số, ẩn `OVR`; mở Kho đá vào hạng `S` kèm công thức giả `100%` | Ẩn vòng lặp trái, hiện `'LV.01 · OVR 100 → 102'`; tự chọn đá `D-`, hạng `S` báo `'HIGHEST TIER (MAX)'` | `UPG-01..03`, `INV-01,02` |

---

## 3. Bảng Điểm UI/UX Cập Nhật Theo Thang 100 Điểm (Tuân Thủ Kỷ Luật Bằng Chứng Mục 13)

### Quy tắc phân loại bằng chứng áp dụng nghiêm ngặt
- **`VERIFIED`:** Đã xác nhận trực tiếp bằng phép đo hình học runtime, kiểm tra thuộc tính component hoặc tương tác con trỏ `EventSystem` trong phiên kiểm thử hồi quy.
- **`BASELINE`:** Kế thừa nguyên vẹn từ đợt kiểm định thị giác gốc (`UI_UX_SCENE_SCORES.md`).
- **`INFERRED`:** Suy luận có cơ sở cấu trúc từ presenter/prefab dùng chung nhưng không mở riêng biến thể tỷ lệ màn hình trên từng scene.
- **`NOT TESTED`:** Chưa kiểm chứng trên thiết bị phần cứng Android vật lý (do đó hạng mục *Responsive Layout `/5`* bị khóa trần tối đa ở **`4/5`** cho các scene đã qua mô phỏng đa tỷ lệ Editor và giữ **`3/5`** cho các scene còn lại).
- **`REQUIRES VISUAL REVIEW`:** Có thay đổi phần tử hiển thị nhưng theo đúng quy tắc **không dùng ảnh chụp màn hình**, điểm **`Visual Aesthetics (/15)` tuyệt đối KHÔNG được cộng tăng ở bất kỳ scene nào** (giữ nguyên `100%` điểm gốc `12.0/15` toàn sản phẩm cho tới khi con người duyệt thị giác lần cuối).

| # | Scene (`Build Index`) | Phân cấp (`/15`) | Bố cục (`/15`) | Thẩm mỹ (`/15` · *Giữ Baseline*) | Nhất quán (`/10`) | Tương phản (`/10`) | Chữ đọc (`/10`) | Usability (`/10`) | Responsive (`/5` · *Trần 4*) | Motion (`/5`) | Feedback (`/5`) | **Điểm gốc** | **Điểm mới (`/100`)** | Phân loại bằng chứng chính |
|---:|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---|
| 01 | `MainMenu` (`0`) | 13 | **14** | 14 | **9** | **9** | **9** | **8** | **4** | 5 | 4 | 78 | **89** *(+11)* | `VERIFIED` (`MM-01..09` + `16:9`/`16:10`), Thẩm mỹ `BASELINE` |
| 02 | `PvECampaign` (`1`) | 13 | 13 | 12 | **9** | **9** | 9 | 8 | 3 | 4 | 4 | 81 | **84** *(+3)* | `VERIFIED` (`PVE-01..03`), Viền Boss `REQUIRES VISUAL REVIEW` |
| 03 | `PvPArena` (`2`) | 13 | **13** | 13 | **9** | **9** | **9** | **7** | 3 | 4 | 4 | 76 | **84** *(+8)* | `VERIFIED` (`PVP-01..04`), Nút Xúc xắc tối `REQUIRES VISUAL REVIEW` |
| 04 | `ShopScouting` (`3`) | **13** | **13** | 10 | **9** | **9** | **9** | 8 | 3 | 4 | 4 | 70 | **82** *(+12)* | `VERIFIED` (`SHP-01..04`), Khung thẻ Gacha `REQUIRES VISUAL REVIEW` |
| 05 | `PlayerManagement` (`4`) | **13** | **13** | 11 | **9** | **9** | **9** | **8** | **4** | 4 | 4 | 72 | **84** *(+12)* | `VERIFIED` (`PM-01..03` + `4:3_Tablet`), Thẻ roster `REQUIRES VISUAL REVIEW` |
| 06 | `PlayerUpgrade` (`5`) | **14** | 13 | 13 | **9** | 8 | 9 | **9** | 3 | 4 | 4 | 80 | **86** *(+6)* | `VERIFIED` (`UPG-01..03`), Thẻ Bio trái `REQUIRES VISUAL REVIEW` |
| 07 | `InventoryVault` (`6`) | **13** | 13 | 13 | **9** | 8 | **9** | **8** | 3 | 4 | 4 | 78 | **84** *(+6)* | `VERIFIED` (`INV-01..02`), Thẩm mỹ `BASELINE` |
| 08 | `GameplayStage` (`8`) | **13** | **13** | 12 | **8** | **9** | **9** | **8** | **4** | 5 | 4 | 69 | **85** *(+16)* | `VERIFIED` (`GP-01..08` + `19.5:9`), `DefeatCard` `REQUIRES VISUAL REVIEW` |
| 09 | `New Scene` (`7`) | **12** | **12** | 12 | **7** | **9** | **8** | **7** | 3 | 5 | 4 | 69 | **79** *(+10)* | `VERIFIED` (`NS-01..02`), Cô lập làm Sandbox phát triển (`UI-020` Hoãn) |
| 10 | `TutorialStage1` (`9`) | **13** | **13** | 11 | **8** | **9** | **9** | **8** | **4** | 4 | 4 | 68 | **83** *(+15)* | `VERIFIED` (`TutorialStage1-01..04` + `20:9_Cutout`), Thoại & Vòng sàn `REQUIRES VISUAL REVIEW` |
| 11 | `TutorialStage2` (`10`) | **13** | **13** | 11 | **8** | **9** | **9** | **8** | 3 | 4 | 4 | 68 | **82** *(+14)* | `VERIFIED` (`TutorialStage2-01..04`), `SafeArea` `INFERRED`, `REQUIRES VISUAL REVIEW` |
| 12 | `TutorialStage3` (`11`) | **13** | **13** | 11 | **8** | **9** | **9** | **8** | 3 | 5 | 4 | 69 | **83** *(+14)* | `VERIFIED` (`TutorialStage3-01..04`), `SafeArea` `INFERRED`, `REQUIRES VISUAL REVIEW` |
| — | **Trung bình toàn sản phẩm** | **13.0** | **13.0** | **12.0** *(+0.0)* | **8.5** | **8.8** | **8.9** | **7.9** | **3.3** | **4.4** | **4.0** | **73.2** | **83.8** *(+10.6)* | **11 scene thương mại đạt trung bình `84.2/100` (`0` lỗi `P0`/`P1` tồn đọng)** |

---

## 4. Độ Phủ Kiểm Thử Hồi Quy Tự Động (`UI_UX_REGRESSION_RESULTS.json`)

1. **Kiểm thử Play Mode trên `12/12` Scene (`61/61` Assertions — `100% PASS`, `0 FAIL`, `0 BLOCKED`):**
   - Kiểm chứng cả đối tượng serialized lẫn UI sinh động lúc runtime (`Row_SpikeAssist`, `Row_Language`, `CardRarityBadge`, `OvrMetaStrip`, `BioOvrBadgeText`, `CoachTacticalTipBox`, `ForfeitConfirmCard`, `10×` Gacha cards, `RuntimeSpikeDirectionalHintPill`).
   - Tương tác con trỏ thật qua `EventSystem.RaycastAll` + `ExecuteEvents` (`pointerDown` / `pointerUp` / `pointerClick`) cho mở/đóng `SettingsModal`, đổi ngôn ngữ `VI -> EN`, mở `OppDetailsModal`, bấm xúc xắc `Btn_RollRivalDice`, chọn mức cược `8 ◆`, quay Gacha `10×` + kiểm tra khóa nút khi đang lật thẻ, chọn thẻ cầu thủ sang `PlayerUpgrade`, bấm `+` xem trước `OVR`, bấm `Pause` -> `Resume`, và bấm `AdvanceDialogueBtn` -> `SkipSpotlightBtn` trên cả 3 màn Tutorial.
2. **Kiểm thử Bố cục Thích ứng Đa Tỷ lệ & Vùng An Toàn (`5` cấu hình — `11/11 PASS`, `0 FAIL`):**
   - `16:9_FHD` (`1920x1080` — `MainMenu`): `outOfBounds = 0` (`PASS`).
   - `16:10_WUXGA` (`1920x1200` — `MainMenu`): `outOfBounds = 0` (`PASS`).
   - `4:3_Tablet` (`1440x1080` — `PlayerManagement`): `outOfBounds = 0` (`PASS`).
   - `19.5:9_Mobile` (`2340x1080` — `GameplayStage`): `outOfBounds = 0` (`PASS`).
   - `20:9_MobileCutout` (`2400x1080` + mô phỏng tai thỏ `108px` trái/phải, `42px` đáy — `TutorialStage1`): `outOfBounds = 0`, vùng an toàn hiệu lực `effSafe = (117, 42, 2166x1038)` (`PASS`).
3. **Kiểm thử Hợp đồng Hệ thống Hiện hữu `P05` (`M01..M14` — `60/60 PASS`, `0` Hồi quy mới):**
   - Toàn bộ hợp đồng kinh tế, lưu trữ JSON, khôi phục `.bak`, cược escrow PvP, âm thanh BGM/SFX 11 kênh, chuyển cảnh `SpikeSceneSlideTransition` (`M08`), ưu tiên phím `ESC` (`M12b`) và màu ánh kim `S-Rank` (`M13b`) đạt **`60/60 PASS`**.
   - Dữ liệu người chơi thật trong `Application.persistentDataPath` được sao lưu trước khi test và khôi phục nguyên trạng `100%` (`RestoreOK`).

---

## 5. Danh Mục Khuyến Nghị Được Hoãn Có Chủ Đích (*Deferred Recommendations*)

Theo đúng Quy tắc Mục 3 & Mục 4 (không tự ý thay đổi thiết kế cơ chế game, hành vi matchmaking, điều khiển gameplay, thứ tự Build Index hay kiến trúc hệ thống Input lớn):

1. **`UI-009` (Phần A — Thêm cặp nút `< / >` chọn đối thủ thủ công ở `PvPArena`):** Hoãn vì làm thay đổi cơ chế bắt cặp quay số ngẫu nhiên (*lottery dice matchmaking*) thành chọn đối thủ cố định để cày kim cương cược. *(Phần B — giao diện tối và sửa lỗi click nút xúc xắc đã hoàn tất).*
2. **`UI-010` (Chuyển đổi `StandaloneInputModule` -> `InputSystemUIInputModule` và xây dựng đồ thị điều hướng bàn phím/tay cầm trên 12 scene):** Hoãn cho bản cập nhật chuyên biệt PC/Controller vì liên quan đến kiến trúc Input Module xuyên 12 scene `.unity`.
3. **`UI-020` (Loại bỏ `Assets/Resources/New Scene.unity` khỏi `EditorBuildSettings.scenes`):** Hoãn vì gỡ Build Index `7` làm dịch chuyển toàn bộ Build Index `8..11` và phá vỡ bài kiểm thử hợp đồng `P05 M14`. *(Các lỗ hổng rò rỉ sang bản người chơi đã được khóa bằng `UI-001`, `UI-002`, `UI-011`).*
4. **`UI-021` (Phần D — Thay vùng nhận chạm hình vuông của 5 nút gameplay bằng bộ lọc hình tròn `ICanvasRaycastFilter`):** Hoãn để không làm thay đổi diện tích phản hồi ngón cái của hệ điều khiển chiến đấu `60 Hz` hiện hành. *(Các phần A, B, C về kích thước nút `SkipPhaseBtn`, gợi ý vuốt Màn 2 và nhịp nhảy `80%` Màn 3 đã hoàn tất).*
5. **`UI-025` (Sửa `jerseyNumber = 0` / `#00` của `K. SHINJI` trong `StreamingAssets/base_data.json`):** Hoãn để tuân thủ tuyệt đối lệnh cấm chỉnh sửa dữ liệu gốc cầu thủ & kinh tế.

---

## 6. Danh Mục Cần Con Người Duyệt Thị Giác Lần Cuối (`REQUIRES VISUAL REVIEW`)

Do quá trình sửa lỗi và kiểm thử tuân thủ nghiêm ngặt quy tắc **không chụp và không phân tích ảnh màn hình**, Project Owner nên dành ~5 phút lướt mắt trực tiếp trong Game View đối với 6 chi tiết thẩm mỹ sau trước khi đóng gói bản build:
1. **`ShopScouting` (`10× Reveal` & `PoolModal`) và `PvECampaign` (`oppSquareBorder`):** Kiểm tra độ dày thị giác của viền rỗng 9-slice `panel_border` quanh thẻ cầu thủ và ảnh chân dung Boss.
2. **`TutorialStage1..3` (`CoachDialogueCard` & `FloorTargetRing`):** Kiểm tra cảm quan vị trí hộp thoại Huấn luyện viên ở nửa trên sân (`anchorY = 0.655..0.865`), nhãn hướng kéo `SPIKE` (Màn 2), vòng sáng xanh ngọc `80%` đỉnh nhảy (Màn 3) và viền kép vùng mục tiêu dưới mặt sàn.
3. **`PlayerManagement` (`OwnedRosterScrollGrid`):** Kiểm tra độ hài hòa thẩm mỹ của huy hiệu Hạng góc trên trái, dải `LV · OVR` và thanh cuộn dọc `6px`.
4. **`PlayerUpgrade` (`BioHeaderPlaque`):** Kiểm tra bố cục trực quan sau khi ẩn `bioPoolRing` bên trái và thay bằng `BioRarityBadge` + `LV · OVR cur → proj`.
5. **`PvPArena` (`Btn_RollRivalDice` & `H2H Tug Bars`):** Kiểm tra thẩm mỹ nút xúc xắc nền than tối và khe tách thanh chỉ số hai bên nhãn `ATK/DEF/SPD/JMP`.
6. **`GameplayStage` (`Panel_PvEDefeat/DefeatCard`):** Kiểm tra cân đối khoảng thở của hộp gợi ý chiến thuật `CoachTacticalTipBox`.

---

## 7. Giới Hạn Kiểm Thử Thiết Bị Vật Lý Android (`NOT TESTED`)

Phiên xác minh đa tỷ lệ (`16:9`, `16:10`, `4:3`, `19.5:9`, `20:9` + `SafeArea` mô phỏng) được thực thi trong **Unity Editor Game View** trên Windows. Trước khi phát hành chính thức lên Google Play / APK, cần chạy một lượt smoke test trên **1–2 điện thoại Android vật lý** để xác nhận 3 yếu tố phần cứng mà Editor không thể thay thế:
1. Cảm giác bấm đồng thời đa điểm (*multi-touch chord*: ngón trái vuốt `MovementHorizontalSlider` trong khi ngón phải giữ-kéo `DedicatedSpike`) và xung đột cử chỉ vuốt cạnh đáy/cạnh bên của hệ điều hành Android.
2. Giá trị `Screen.safeArea` trả về từ firmware OEM thực tế trên màn hình camera đục lỗ lệch góc hoặc màn hình cong thác nước.
3. Độ rõ chữ cỡ nhỏ (`13–16pt` trên `DockMicroLabel` và nhãn phụ thẻ cầu thủ) trên màn hình điện thoại kích thước thực `6.1" – 6.7"`.

---

## 8. Đánh Giá Mức Độ Sẵn Sàng Phát Hành (*Release Readiness Assessment*)

- **Trạng thái hiện tại:** **SẴN SÀNG CHO BẢN RELEASE CANDIDATE (`RC`) TRÊN ANDROID / CHUẨN BỊ PHÁT HÀNH (ĐIỂM TRUNG BÌNH `83.8/100` — `84.2/100` TRÊN 11 SCENE NGƯỜI CHƠI, TIẾN SÁT NGƯỠNG `85+` KHI HOÀN TẤT DUYỆT THỊ GIÁC `Visual Aesthetics`).**
- **Cơ sở kết luận:**
  1. **`0` Lỗi Chặn Phát Hành (`P0`) & `0` Lỗi Đọc/Bố Cục Nghiêm Trọng (`P1`):** Toàn bộ nút bị che khuất (`▶ RESUME`), công cụ gian lận RAM (`⚡ RAM STATS`), khung dây debug (`DebugHitboxRect`), lỗi cắt chữ Tiếng Việt trang chủ, lỗi nền thẻ Gacha mù chữ (`1.42:1 -> 17.32:1`) và lỗi hộp thoại Tutorial đè nút điều khiển đã được triệt tiêu `100%` với `0 FAIL` qua `61` kiểm thử scene và `60` kiểm thử hợp đồng `P05`.
  2. **Điều kiện chốt phát hành thương mại (`Go-Live Gate`):**
     - **Cho Android / Mobile + PC Chuột-Bàn phím cơ bản:** Chỉ cần hoàn tất bước duyệt mắt `5 phút` cho 6 mục `REQUIRES VISUAL REVIEW` (Mục 6), kiểm thử cảm ứng nhanh trên 1 máy Android thật (Mục 7), và bỏ tick `Assets/Resources/New Scene.unity` khỏi bản build thương mại cuối cùng nếu không mở chế độ Sandbox cho người chơi (`UI-020`).
     - **Cho bản PC / Steam hỗ trợ Tay cầm toàn diện:** Triển khai bổ sung hạng mục kiến trúc đã hoãn `UI-010` (`InputSystemUIInputModule` + điều hướng D-Pad/Bàn phím xuyên menu).

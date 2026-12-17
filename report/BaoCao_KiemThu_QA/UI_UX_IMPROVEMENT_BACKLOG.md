# THE SPIKE CROSS REMASTERED — BACKLOG CẢI TIẾN UI/UX ƯU TIÊN (`UI_UX_IMPROVEMENT_BACKLOG.md`)

**Dự án:** The Spike Cross Remastered (`Unity 6000.5.8f1` URP — PC & Android)  
**Trạng thái:** `AUDIT-ONLY` — Danh mục đề xuất kỹ thuật dành cho Project Owner phê duyệt trước khi phát hành (chưa thực thi bất kỳ thay đổi nào vào mã nguồn hoặc scene).

---

## 1. Quy Ước Phân Loại & Tổng Quan Backlog

### 1.1 Hệ phân loại bắt buộc
- **`P0` — Lỗi chặn chức năng / Toàn vẹn sản phẩm (*Functional / Release Integrity Blocker*):** Ngăn cản thao tác cốt lõi hoặc làm lộ công cụ gian lận/debug nghiêm trọng trong bản phát hành.
- **`P1` — Lỗi nghiêm trọng về khả năng sử dụng hoặc khả năng đọc (*Major Usability / Readability Problem*):** Cắt mất chữ CTA chính, chồng lấn vùng bấm cảm ứng, tương phản chữ tụt dưới `2.0:1`, hoặc thiếu thông tin cốt lõi để ra quyết định.
- **`P2` — Bất nhất thị giác rõ rệt hoặc điểm yếu trình bày (*Noticeable Visual Inconsistency / Presentation Weakness*):** Lệch hệ font/component giữa các hàng, méo tỷ lệ sprite, nhãn điều hướng sai ngữ cảnh, hoặc thiếu hỗ trợ bàn phím/tay cầm.
- **`P3` — Cơ hội đánh bóng thẩm mỹ nhỏ (*Minor Aesthetic Polish Opportunity*):** Tinh chỉnh vi mô về khoảng đệm, chuyển động phản hồi nhẹ hoặc dọn dẹp tài nguyên thừa.
- **Nhãn quyết định thực thi:** `MUST FIX` (Bắt buộc sửa trước khi phát hành) · `SHOULD FIX` (Nên sửa để nâng tầm chất lượng `85+`) · `OPTIONAL` (Tùy chọn sau phát hành) · `KEEP AS IS` (Giữ nguyên thiết kế đã thành công).

### 1.2 Thống kê tổng hợp (`26` Hạng mục vấn đề + `8` Hạng mục `KEEP AS IS`)
| Mức ưu tiên | Số lượng | Phân loại hành động | Trọng tâm |
|---|---:|---|---|
| **`P0`** | **2** | `2 MUST FIX` | Nút `"▶ RESUME"` bị che kín trong menu `PAUSED`; lộ nút cheat `⚡ RAM STATS` trong trận PvE/PvP/Tutorial. |
| **`P1`** | **8** | `7 MUST FIX`, `1 SHOULD FIX` | Cắt chữ CTA Tiếng Việt ở `MainMenu`; lỗi sprite `Border` tô đặc thẻ Gacha (`1.4:1–1.97:1`) & xung đột bảng màu Hạng; đè hộp thoại Tutorial lên nút `JUMP`/`BUMP`; thiếu Hạng/`OVR` trên thẻ `PlayerManagement`; dính mép nút ở modal Kết quả; tràn chữ `HeroPill` & `PvPArena`. |
| **`P2`** | **11** | `2 MUST FIX`, `9 SHOULD FIX` | Lộ khung dây `DebugHitboxRect` trên cầu thủ; trộn 3 kiểu UI trong `SettingsModal`; méo tay kéo Slider; thiếu nhãn 4 icon `TopHudBar`; lặp vòng Pool ở `PlayerUpgrade`; công thức giả `MAX TIER` ở `InventoryVault`; thiếu dịch `VI` cho Tutorial/Modal; thiếu `SafeArea` trên `Canvas` nút bấm; tắt điều hướng phím/tay cầm PC. |
| **`P3`** | **5** | `5 OPTIONAL` | Số áo `#00` của `K. SHINJI`; thanh so sánh H2H chạy xuyên sau nhãn `PvPArena`; ký tự Unicode `◆` quá khổ; khoảng trống rỗng trên `DefeatCard`; viền mờ vùng đón bóng sàn Tutorial. |

---

## 2. Danh Sách "Quick Wins" — Tác Động Thị Giác & UX Cao, Công Sức Thấp (`<= 30 Phút / Mục`)

Đây là **9 hạng mục mang lại bước nhảy chất lượng rõ rệt nhất với chi phí sửa code/scene tối thiểu** mà không cần thay đổi cấu trúc layout gốc:

| Thứ tự | Mã lỗi | Mức độ | Tóm tắt thay đổi nhanh | Thời gian ước tính | Tác động tức thì |
|---:|---|---|---|---|---|
| 1 | **`UI-001`** | `P0 · MUST FIX` | Đồng bộ neo dọc `anchorMin/Max.y = 1f` (hoặc dùng offset từ đỉnh `PauseCard`) cho `Row_SpikeAssist` và `Row_Language` trong `SpikeGameplayHudPresenter.cs`. | ~20 phút | Giải cứu hoàn toàn nút chính `"▶ RESUME"` khỏi bị đè chết trong mọi trận đấu. |
| 2 | **`UI-002`** | `P0 · MUST FIX` | Bọc nút `RamStatsToggleButton` và `RamStatsEditorPanel` bằng điều kiện chỉ bật trong Editor / Sandbox tập luyện (ẩn khỏi PvE, PvP, Tutorial). | ~15 phút | Chặn lỗ hổng tự chỉnh `ATK/JMP/SPD = 300` ngay giữa trận đấu xếp hạng/chiến dịch. |
| 3 | **`UI-003`** | `P1 · MUST FIX` | Nới rộng `RectTransform` của `PlayLabel` (`Btn_PlayPvETicket`) và `PvPTitle` (`Btn_PlayPvPArena`) + bật `resizeTextForBestFit (28..52)`. | ~15 phút | Xóa sạch lỗi cắt chữ `"▶ CHIẾN D"` và `"ĐẤU TI"` ngay trên trang chủ Tiếng Việt. |
| 4 | **`UI-004`** | `P1 · MUST FIX` | Đổi sprite `Border` của thẻ Gacha/Pool/Boss sang khung rỗng 9-slice `2px` và trỏ `ResolveAthletePoolRarityColor` về chung `ResolveRarityColor`. | ~30 phút | Phục hồi tương phản chữ từ `1.42:1` lên `> 10:1` và thống nhất 100% màu Hạng toàn game. |
| 5 | **`UI-011`** | `P2 · MUST FIX` | Đặt `showDebugHitboxRect = false` mặc định cho thực thể cầu thủ/đối thủ trong `GameplayStage` và `TutorialStage1..3`. | ~10 phút | Xóa ngay khung dây debug xanh cyan/đỏ cam khỏi nhân vật khi thi đấu. |
| 6 | **`UI-007`** | `P1 · MUST FIX` | Chia đều bề rộng 3 nút đáy (`256x70`, cách nhau `24px`) trên `DefeatCard`, `PvPSettlementCard`, và nới nút đỏ `PvPForfeitConfirm` lên `316x68` (padding chữ `16px`). | ~20 phút | Chấm dứt lỗi 2 nút đáy dính liền viền `0px` và chữ chạm mép nút. |
| 7 | **`UI-005`** | `P1 · MUST FIX` | Chuyển `BottomDialogueBox` của `TutorialOverlayCanvas` lên nửa trên sân (`anchorY = 0.68`, dưới bảng điểm) khi đang thoại. | ~20 phút | Chấm dứt hoàn toàn việc hộp thoại cắt đôi nút `SPIKE M` và đè hitbox nút `JUMP`. |
| 8 | **`UI-013`** | `P2 · SHOULD FIX` | Bật `preserveAspect = true` và đặt `sizeDelta = (28, 28)` cho `Handle` của thanh trượt `BGM` / `SFX` ở `SettingsModal` & `PauseCard`. | ~10 phút | Xóa bỏ hình tay kéo trắng bị bẹp dài như quả trứng. |
| 9 | **`UI-016`** | `P2 · SHOULD FIX` | Bổ sung định dạng `.ToString("N0")` cho số dư kim cương ở `ShopScouting` (`998,529`) và `PvPSettlement` (`998,532`), thêm `"…"` vào `ShortName`. | ~15 phút | Đồng bộ chuẩn mực trình bày con số và tên đội trên toàn sản phẩm. |

---

## 3. Chi Tiết Toàn Bộ Hạng Mục Vấn Đề (`UI-001` -> `UI-026`)

---

### NHÓM `P0` — LỖI CHẶN CHỨC NĂNG & TOÀN VẸN PHÁT HÀNH (`2` MỤC)

#### `UI-001` — Nút chính `"▶ RESUME"` trong menu Tạm dừng bị chôn lấp hoàn toàn dưới hai hàng `SPIKE ASSIST` & `LANGUAGE`
- **Scene bị ảnh hưởng:** `GameplayStage`, `New Scene`, `TutorialStage1`, `TutorialStage2`, `TutorialStage3` (toàn bộ 5 scene sân đấu).
- **GameObject / UI Component:** `SpikeGameplayHudCanvas/Panel_PauseMenu/PauseCard` -> `Btn_Resume`, `Row_SpikeAssist`, `Row_Language` (`Assets/Scripts/UI/Meta/SpikeGameplayHudPresenter.cs`).
- **Hành vi / Giao diện hiện tại:** Khi bấm nút Tạm dừng (`❚❚`), hai hàng cài đặt được chèn động lúc runtime là `Row_SpikeAssist` và `Row_Language` nằm đè trực tiếp lên mặt nút `"▶ RESUME"`, che khuất gần như hoàn toàn chữ `"▶ RESUME"` thành một vệt bóng mờ bên dưới và chiếm luôn vùng nhận click chuột/cảm ứng.
- **Bằng chứng xác thực:** Ảnh `Evidence/08_GameplayStage/02_GameplayStage_PauseModal.png` và log đo va chạm runtime `08_GameplayStage_PauseModal_Settled.txt` (dòng 46–70):
  - `PauseCard/Btn_Resume`: `refSize=624x66`, `anc=(0.00, 1.00)-(1.00, 1.00)` (`anchorMidY = 1.00 >= 0.80f`).
  - `PauseCard/Row_SpikeAssist`: `refSize=656x46`, `anc=(0.00, 0.50)-(1.00, 0.50)`.
  - `Row_Language/Btn_LanguageToggle`: `refSize=264x46`, `anc=(1.00, 0.50)-(1.00, 0.50)`.
  - Va chạm đo được: `'PauseCard/Btn_Resume' vs 'PauseCard/Row_SpikeAssist' area = 351x24px`; `'Row_Language/Btn_LanguageToggle' vs 'PauseCard/Btn_Resume' area = 139x22px`; `'Row_Language/Btn_LanguageToggle' vs 'PauseCard/Row_SpikeAssist' area = 148x9px`.
  - Nguyên nhân gốc trong code (`SpikeGameplayHudPresenter.cs` dòng `1678–1686`): hàm giãn chiều cao `PauseCard` bỏ qua không dịch chuyển các phần tử có `anchorMidY >= 0.80f` (`isTopAnchored`), trong khi các hàng chèn thêm lại neo ở `anchorY = 0.5f`, dẫn tới lệch hệ quy chiếu tọa độ dọc khi thẻ `PauseCard` cao thêm.
- **Nguyên lý thiết kế bị vi phạm:** ISO 9241-110 (*Controllability*), Nielsen #1 & #3 (*User control and freedom — Clear emergency exit/resume*), Fitts's Law (vùng bấm không chồng lấn).
- **Tác động tới chất lượng thị giác & UX:** Người chơi trên điện thoại không nhìn thấy và không thể bấm nút `"▶ RESUME"` trong bảng Tạm dừng để quay lại trận đấu (buộc phải mò bấm icon `▶` nhỏ ở góc phải trên cùng). Nhìn trực quan bảng `PAUSED` bị vỡ layout nghiêm trọng.
- **Khuyến nghị sửa đổi chính xác:** Neo `Row_SpikeAssist` và `Row_Language` theo cùng chuẩn neo đỉnh `anchorMin = (0f, 1f)`, `anchorMax = (1f, 1f)`, `pivot = (0.5f, 1f)` giống hệt `Slider_PauseSFX` và các nút `Btn_Resume..Btn_ExitMainMenu`; sau đó xếp tọa độ `anchoredPosition.y` tuần tự từ trên xuống và cộng thêm đúng tổng chiều cao phần chèn (`+112px`) vào `PauseCard.sizeDelta.y` đồng thời đẩy nhóm 5 nút hành động (`Btn_Resume` trở xuống) lùi xuống `-112px`.
- **Thông số đề xuất:**
  - `Row_SpikeAssist`: `anc=(0,1)-(1,1)`, `pivot=(0.5,1)`, `height=48px`, đặt dưới `Slider_PauseSFX` cách `14px`.
  - `Row_Language`: `anc=(0,1)-(1,1)`, `pivot=(0.5,1)`, `height=48px`, đặt dưới `Row_SpikeAssist` cách `10px`.
  - Khoảng cách từ đáy `Row_Language` tới đỉnh `Btn_Resume`: `18px`; khoảng cách giữa các nút `Btn_Resume` .. `Btn_ExitMainMenu`: `10px`; lề đáy `PauseCard`: `28px`.
- **Kết quả cải thiện kỳ vọng:** Nút vàng `"▶ RESUME"` hiện rõ 100%, tách bạch hoàn toàn khỏi cụm cài đặt âm thanh/hỗ trợ phía trên, đạt `0` pixel chồng lấn hitbox.
- **Độ phức tạp triển khai:** Thấp (~20–30 phút).
- **Mức ưu tiên & Phân loại:** **`P0` · `MUST FIX`**.

---

#### `UI-002` — Công cụ dev `⚡ RAM STATS` (`IN-RAM CHARACTER STATS EDITOR`) hiển thị công khai trong trận PvE, PvP và Tutorial
- **Scene bị ảnh hưởng:** `GameplayStage`, `New Scene`, `TutorialStage1`, `TutorialStage2`, `TutorialStage3`.
- **GameObject / UI Component:** `Canvas/SpikeActionButtons/RamStatsToggleButton` & `RamStatsEditorPanel` (khởi tạo bởi `P02ActionButtonBootstrap.cs`).
- **Hành vi / Giao diện hiện tại:** Nút `⚡ RAM STATS` (`182x56`) luôn ghim ở góc trên bên trái màn hình trong mọi trận đấu Chiến dịch PvE, Đấu trường đặt cược kim cương PvP và cả 3 màn Hướng dẫn tân thủ. Người chơi bấm vào có thể kéo thanh trượt `ATK / JMP / SPD / DEF` của mình lên `300` hoặc giảm chỉ số đối thủ ngay trong RAM C++ (`Sim_SetCharacterStats`). Ngoài ra nút `⚙ CUSTOM UI` nằm ngay bên cạnh dù trong menu `PAUSED` đã có sẵn nút `⚙ CUSTOM HUD`.
- **Bằng chứng xác thực:** Ảnh `Evidence/08_GameplayStage/01_GameplayStage_ActiveHud_PvE.png`, `Evidence/09_NewScene/02_NewScene_RamStatsEditorOpen.png`, `Evidence/10_TutorialStage1/03_TutorialStage1_ActiveDrill.png`; probe `08_GameplayStage_ActiveHud.txt` & `09_NewScene_RamStats.txt` (ngoài ra chữ trắng trên nút xanh `"PLAYER (ID 0)"` và `"✕ RAM STATS"` chỉ đạt tương phản **`2.02:1`**).
- **Nguyên lý thiết kế bị vi phạm:** Game Economy & Competitive Integrity, Nielsen #8 (*Aesthetic and minimalist design — loại bỏ công cụ kỹ thuật nội bộ khỏi giao diện người chơi*), WCAG Contrast (`2.02:1 < 4.5:1`).
- **Tác động tới chất lượng thị giác & UX:** Phá vỡ toàn bộ cân bằng tiến trình nâng cấp cầu thủ (`PlayerUpgrade`), hệ thống cược kim cương `PvPArena` và làm giao diện thi đấu trông như bản build kỹ thuật chưa hoàn thiện.
- **Khuyến nghị sửa đổi chính xác:**
  1. Ẩn hoàn toàn `RamStatsToggleButton` và `RamStatsEditorPanel` trong các chế độ người chơi (`PvE`, `PvP`, `Tutorial`), chỉ cho phép xuất hiện khi chạy trong `UNITY_EDITOR` / `DEVELOPMENT_BUILD` **VÀ** đang ở scene thử nghiệm `New Scene` (hoặc bật cờ `[SerializeField] bool enableDevRamStatsToolbar = false`).
  2. Ẩn nút `LayoutEditToggleButton` (`⚙ CUSTOM UI`) khỏi góc trên trái trong lúc đang đánh bóng sống ở `PvE`/`PvP`/`Tutorial` vì người chơi đã có lối vào chính quy `PAUSED -> ⚙ CUSTOM HUD` (giúp dọn sạch hoàn toàn góc trên trái sân đấu và không đè sát bảng nhiệm vụ Tutorial).
  3. Trong chế độ Dev khi bật `RamStatsEditorPanel`, đổi màu chữ trên nút đang active nền xanh lá sáng (`#4ADE80`) từ `#FFFFFF` sang `#151615` để nâng tương phản từ `2.02:1` lên `> 10.5:1`.
- **Thông số đề xuất:** `showTopLeftDevToolbarInProduction = false`; màu chữ trạng thái active trên nền xanh: `#151615FF`.
- **Kết quả cải thiện kỳ vọng:** Bảo vệ tuyệt đối tính toàn vẹn của chế độ Chiến dịch và Đấu trường, đồng thời giải phóng góc trên trái màn hình thi đấu sạch sẽ như một bản game thương mại.
- **Độ phức tạp triển khai:** Thấp (~15–20 phút).
- **Mức ưu tiên & Phân loại:** **`P0` · `MUST FIX`**.

---

### NHÓM `P1` — LỖI NGHIÊM TRỌNG VỀ KHẢ NĂNG ĐỌC, BỐ CỤC & KHẢ NĂNG SỬ DỤNG (`8` MỤC)

#### `UI-003` — Cắt cụt và tràn chữ nghiêm trọng trên 2 nút CTA chính của `MainMenu` ở chế độ Tiếng Việt (`VI`)
- **Scene bị ảnh hưởng:** `MainMenu`.
- **GameObject / UI Component:** `MainMenuCanvas/SafeArea/Btn_PlayPvETicket/PlayLabel` và `Btn_PlayPvPArena/PvPTitle`.
- **Hành vi / Giao diện hiện tại:** Khi người chơi chuyển ngôn ngữ sang Tiếng Việt (`VI`), nhãn nút chính bên phải `"▶ CHIẾN DỊCH"` bị hộp chữ hẹp cắt mất đuôi thành **`"▶ CHIẾN D"`**, còn nút bên trái `"ĐẤU TRƯỜNG"` bị cắt và tràn sát mép phải thành **`"ĐẤU TI"`**.
- **Bằng chứng xác thực:** Ảnh `Evidence/01_MainMenu/04_MainMenu_Default_VI.png` và log runtime `01_MainMenu_VI.txt`:
  - `Btn_PlayPvETicket`: kích thước nút rất rộng `456x146`, nhưng hộp chữ con `PlayLabel` bị khóa cứng chỉ rộng **`172x99`** với `fontSize = 52`, `resizeTextForBestFit = false`.
  - `Btn_PlayPvPArena`: kích thước nút `284x146`, nhưng hộp chữ con `PvPTitle` chỉ rộng **`106x99`** với `fontSize = 42`, `resizeTextForBestFit = false`.
- **Nguyên lý thiết kế bị vi phạm:** XAG 102 (*Text Legibility & Localization Expansion*), Gestalt Containment, ISO 9241-110 (*Self-Descriptiveness*).
- **Tác động tới chất lượng thị giác & UX:** Hai nút quan trọng nhất trên màn hình đầu tiên của trò chơi bị vỡ chữ ngay trước mắt người chơi Việt Nam, gây ấn tượng sản phẩm lỗi ngay từ giây đầu tiên.
- **Khuyến nghị sửa đổi chính xác:** Chuyển `PlayLabel` và `PvPTitle` sang neo giãn ngang theo chiều rộng nút cha (`anchorMin.x = 0f`, `anchorMax.x = 1f`), chừa padding trái/phải hợp lý cho icon/huy hiệu, và bật `resizeTextForBestFit = true`.
- **Thông số đề xuất:**
  - `Btn_PlayPvETicket/PlayLabel`: `anchorMin=(0, 0.32)`, `anchorMax=(1, 0.92)`, `offsetMin=(28, 0)`, `offsetMax=(-28, 0)` (bề rộng khả dụng tăng từ `172px` lên **`400px`**), `resizeTextForBestFit=true`, `minSize=32`, `maxSize=50`.
  - `Btn_PlayPvPArena/PvPTitle`: `anchorMin=(0, 0.34)`, `anchorMax=(1, 0.92)`, `offsetMin=(20, 0)`, `offsetMax=(-20, 0)` (bề rộng khả dụng tăng từ `106px` lên **`244px`**), `resizeTextForBestFit=true`, `minSize=26`, `maxSize=40`.
- **Kết quả cải thiện kỳ vọng:** Cả hai chuỗi `"▶ CHIẾN DỊCH"` và `"ĐẤU TRƯỜNG"` hiển thị trọn vẹn 100% trên 1 dòng cân đối ở cả `EN` lẫn `VI`.
- **Độ phức tạp triển khai:** Thấp (~15 phút).
- **Mức ưu tiên & Phân loại:** **`P1` · `MUST FIX`**.

---

#### `UI-004` — Xung đột 2 bảng màu Độ hiếm (`Rarity`) toàn cục & Lỗi sprite `Border` đặc ruột làm tụt tương phản thẻ Gacha xuống `1.42:1`
- **Scene bị ảnh hưởng:** `ShopScouting`, `PlayerManagement`, `PvECampaign`, `InventoryVault` (ảnh hưởng xuyên suốt 4 scene Meta cốt lõi).
- **GameObject / UI Component:** `SpikeMetaVisualFactory.cs` (`ResolveRarityColor`, `ResolveAthletePoolRarityColor`, `ResolveHighRarityGachaFeedback`) + các `Image` đóng vai trò `Border` trên `ShopScouting` (`tenPullCards`, `poolCards`, `featuredThumbs`) và `PvECampaign` (`oppSquareBorder`).
- **Hành vi / Giao diện hiện tại:**
  1. **Xung đột ngữ nghĩa màu sắc:** Tồn tại 2 bảng màu độ hiếm trái ngược nhau trong cùng codebase:
     - `ResolveRarityColor`: Hạng **`A` = Đồng đỏ `#C96842`**, Hạng **`C` = Xanh ngọc `#5C967A`**.
     - `ResolveAthletePoolRarityColor` & `ResolveHighRarityGachaFeedback`: Hạng **`A` = Xanh lục tươi `#52C97A`**, Hạng **`C` = Trắng `#F6F5F0`**.
     - Hệ quả: Người chơi thấy màu Xanh lá là hạng `A` ở `PlayerManagement`, nhưng sang `InventoryVault` và `PvECampaign` màu Xanh lá lại là hạng `C`! Thậm chí ngay trên cùng thẻ `H. REN` ở màn quay `10×` (`ShopScouting`), góc thẻ gắn huy hiệu `[A]` màu Đồng đỏ nhưng nền thẻ lại phát sáng màu Xanh lá!
  2. **Lỗi sprite `Border` đặc ruột:** Các đối tượng `Border` trên thẻ `10× Reveal`, `PoolModal` và chân dung Boss `PvECampaign` sử dụng sprite trắng đặc (`solid fill`) thay vì khung viền rỗng. Khi gán `alpha = 0.26..0.86`, nó phủ bệt một lớp màu sáng đè lên toàn bộ mặt thẻ, phá hỏng độ tương phản của chữ trắng/xanh bên trên.
- **Bằng chứng xác thực:**
  - Ảnh `Evidence/04_ShopScouting/05_ShopScouting_TenReveal_5x2.png` + `04_ShopScouting_TenReveal.txt`: chữ trắng `#FCFAF5` của tên `H. REN` trên nền thẻ xanh `#54CF89` chỉ đạt tương phản **`1.97:1`**.
  - Ảnh `Evidence/04_ShopScouting/03_ShopScouting_PoolModal.png` + `04_ShopScouting_PoolModal.txt`: thẻ đang chọn `RYUJI ACE` phủ nền vàng sáng khiến dòng chữ xanh lá `"WS #01 · OWNED"` tụt tương phản xuống **`~1.42:1`** (không thể đọc nổi).
  - Ảnh `Evidence/02_PvECampaign/01_PvECampaign_Default_EN.png`, `Evidence/05_PlayerManagement/01_PlayerManagement_TopGrid.png`, `Evidence/07_InventoryVault/01_InventoryVault_AllStones.png`.
- **Nguyên lý thiết kế bị vi phạm:** Nielsen #4 (*Consistency and Standards*), WCAG AA Contrast (`>= 4.5:1`), XAG 101 & 104, Color Semantics.
- **Tác động tới chất lượng thị giác & UX:** Phá vỡ nhận thức về giá trị vật phẩm (yếu tố sống còn của game có Gacha & Nâng cấp), đồng thời làm chữ tên cầu thủ ở khoảnh khắc mở thẻ hạng cao trở nên chói lóa, không đọc được.
- **Khuyến nghị sửa đổi chính xác:**
  1. Thống nhất **1 bảng màu độ hiếm duy nhất** trong `SpikeMetaVisualFactory` cho mọi cầu thủ, thẻ Gacha, Boss và Đá đột phá (cho `ResolveAthletePoolRarityColor` và `ResolveHighRarityGachaFeedback` gọi trực tiếp về bảng chuẩn):
     - `S`: Vàng Hoàng kim `#F0B64C`
     - `A+` / `A`: Tím Thạch anh `#A86BF0` / Đỏ Cam Thể thao `#E06B48` *(hoặc giữ Đồng Đỏ `#D97248`, tách biệt hoàn toàn khỏi Xanh lá)*
     - `B+` / `B`: Xanh Lam Điện `#4EA3E8`
     - `C+` / `C`: Xanh Ngọc Lục `#52B788`
     - `D+` / `D` / `D-`: Xám Thép `#8C96A6`
  2. Thay sprite của tất cả thành phần `Border` trên `tenPullCards`, `poolCards`, `featuredThumbs` và `oppSquareBorder` sang sprite khung rỗng 9-slice dày `2px` (sinh thủ tục 1 lần bằng `Texture2D` `16x16` có ruột trong suốt `alpha=0`, viền ngoài `2px` trắng), giữ nền ruột thẻ luôn ở màu tối `#14171F` (`alpha >= 0.94`).
- **Thông số đề xuất:** Khung 9-slice procedural `16x16px`, border thickness `2px`, `border = (4,4,4,4)`, `Image.Type.Sliced`; nền ruột thẻ cố định `#14171FFF`.
- **Kết quả cải thiện kỳ vọng:** Độ tương phản tên cầu thủ trên thẻ `10×` và `PoolModal` tăng vọt từ `1.42:1–1.97:1` lên **`10.2:1–17.8:1`**; thẻ hạng `S`/`A` có viền kim loại sắc sảo đúng chất *Night Ticket*, chấm dứt 100% nhầm lẫn màu hạng giữa các màn hình.
- **Độ phức tạp triển khai:** Thấp – Trung bình (~30–45 phút).
- **Mức ưu tiên & Phân loại:** **`P1` · `MUST FIX`**.

---

#### `UI-005` — Hộp thoại Huấn luyện viên ở 3 màn Tutorial đè trực tiếp lên cụm nút điều khiển và chồng hitbox nút `"Continue ▸"` lên nút `JUMP` / `BUMP`
- **Scene bị ảnh hưởng:** `TutorialStage1`, `TutorialStage2`, `TutorialStage3`.
- **GameObject / UI Component:** `TutorialOverlayCanvas/1_CoachDialogueOverlay/BottomDialogueBox` (`1920x302`) và `AdvanceDialogueBtn` (`236x64`) vs `Canvas/SpikeActionButtons` (`Action_4` `JUMP`, `Bump`, `Action_9` `SLIDE`, `DedicatedSpike`, `MovementHorizontalSlider`).
- **Hành vi / Giao diện hiện tại:** Khi hiển thị lời giảng của Huấn luyện viên, dải hộp thoại trong mờ đặt suốt chiều ngang đáy màn hình nằm chồng trực tiếp lên các nút điều khiển đang sáng rõ bên dưới. Đường viền vàng cạnh trên hộp thoại cắt ngang chính giữa mặt nút `SPIKE M`, trong khi nút `"Continue ▸"` nằm đè trực tiếp lên vùng nút `JUMP` và `BUMP`.
- **Bằng chứng xác thực:** Ảnh `Evidence/10_TutorialStage1/01_TutorialStage1_IntroAndHud.png`, `Evidence/11_TutorialStage2/01_TutorialStage2_IntroAndHud.png`, `Evidence/12_TutorialStage3/01_TutorialStage3_IntroAndHud.png` và log đo va chạm `10_TutorialStage1_Intro.txt`:
  - `OVERLAP: 'SpikeActionButtons/Action_4' vs 'BottomDialogueBox/AdvanceDialogueBtn' area = 94x36px`
  - `OVERLAP: 'Canvas/Bump' vs 'BottomDialogueBox/AdvanceDialogueBtn' area = 28x36px`.
- **Nguyên lý thiết kế bị vi phạm:** Gestalt Figure-Ground, Fitts's Law (tránh chồng vùng cảm ứng gây kích hoạt nhầm hành động khi đóng thoại), Nielsen #8.
- **Tác động tới chất lượng thị giác & UX:** Chữ hướng dẫn bị rối mắt do hình icon người nhảy/đỡ bóng xuyên qua nền hộp thoại; người chơi chạm `"Continue ▸"` rất dễ chạm nhầm hoặc trượt tay kích hoạt nút `JUMP` ngay khoảnh khắc hộp thoại vừa tắt.
- **Khuyến nghị sửa đổi chính xác:**
  1. Dời `BottomDialogueBox` thành thẻ hộp thoại trung tâm-trên (`CoachDialogueCard`), đặt ngay bên dưới bảng tỷ số (`ScoreboardHUD`), hoàn toàn phía trên lưới và không chạm vào bất kỳ nút điều khiển nào ở 1/3 đáy màn hình.
  2. Trong khi hộp thoại đang mở, gắn `CanvasGroup` lên `SpikeActionButtons` hạ `alpha = 0.25f` và `blocksRaycasts = false` (chỉ bật sáng lại `alpha = 1.0f` cho đúng nút được học khi bắt đầu đếm ngược spotlight).
- **Thông số đề xuất:** `CoachDialogueCard`: `anchorMin = (0.5f, 1f)`, `anchorMax = (0.5f, 1f)`, `pivot = (0.5f, 1f)`, `anchoredPosition = (0f, -118f)`, `sizeDelta = (1180f, 210f)`, nền `#0E1117F2` (`95%` alpha).
- **Kết quả cải thiện kỳ vọng:** Khung thoại sạch tuyệt đối `100%` không vướng nút bấm, `0` pixel chồng lấn hitbox, đồng thời tân thủ vẫn nhìn thấy toàn cảnh sân bóng bên dưới.
- **Độ phức tạp triển khai:** Thấp (~25 phút trong `SpikeInteractiveTutorialDirector.cs`).
- **Mức ưu tiên & Phân loại:** **`P1` · `MUST FIX`**.

---

#### `UI-006` — Thẻ cầu thủ trong lưới `PlayerManagement` bị thiếu hoàn toàn Hạng (`Rarity`), Cấp độ (`Level`) và Tổng chỉ số (`OVR`)
- **Scene bị ảnh hưởng:** `PlayerManagement`.
- **GameObject / UI Component:** Các ô thẻ cầu thủ trong `RosterScrollView/Viewport/Content` (`PlayerManagementScenePresenter.cs`).
- **Hành vi / Giao diện hiện tại:** Lưới 18 cầu thủ chỉ hiển thị hình bóng đầu stickman đen giống nhau (`14/18` thẻ), tên cầu thủ và con số hạn mức điểm nâng cấp `0/240` hoặc `0/160`. Không có bất kỳ thẻ nào hiển thị Hạng (`S..D-`), Vị trí (`WS/MB/SE`), Cấp độ hay chỉ số sức mạnh tổng `OVR` (`card.rarityBadge.background` chưa được bind và `subTagText`/`ovrText` bị tắt). Ngoài ra `RosterScrollView` không có thanh cuộn `Scrollbar`.
- **Bằng chứng xác thực:** Ảnh `Evidence/05_PlayerManagement/01_PlayerManagement_TopGrid.png`, `02_PlayerManagement_ScrolledBottom.png` và log `05_PlayerManagement_Top.txt`.
- **Nguyên lý thiết kế bị vi phạm:** Nielsen #6 (*Recognition rather than recall*), ISO 9241-110 (*Suitability for the Task*), XAG 104 (không chỉ dùng vòng màu mảnh để phân biệt hạng).
- **Tác động tới chất lượng thị giác & UX:** Người chơi buộc phải bấm mò từng thẻ một trong 18 thẻ rồi liếc sang cột trái mới biết cầu thủ nào hạng `S`/`A` hay có `OVR` cao hơn; lưới thẻ trông trống trải và lặp lại.
- **Khuyến nghị sửa đổi chính xác:**
  1. Kích hoạt và bind trên mỗi thẻ roster: Huy hiệu chữ Hạng (`S`, `A+`, `A`, `B`...) ở góc trên trái, nhãn vị trí + số áo (`WS #01`) dưới tên, và con số **`OVR 192`** nổi bật thay cho vị trí nổi nhất của chuỗi `0/240` (đưa `PTS 0/240` thành nhãn phụ nhỏ hơn hoặc thanh tiến độ mảnh dưới đáy thẻ).
  2. Bổ sung thanh `Scrollbar` dọc rộng `6px` bên phải `RosterScrollView` và nút sắp xếp nhanh (`Sort: OVR ▼ | Rarity ▼`).
- **Thông số đề xuất:** Huy hiệu Hạng góc trên trái: `44x28px`, chữ `CrispUiText` `20px`; nhãn `OVR`: `22px` màu vàng sáng `#F0B64C` (hoặc trắng `#FCFAF5`); `Scrollbar` width `6px`, handle `#F0B64C99`.
- **Kết quả cải thiện kỳ vọng:** Người chơi quét mắt trong `< 2 giây` là nhận diện ngay đội hình mạnh nhất, phân biệt rõ từng vận động viên và biết vị trí cuộn hiện tại.
- **Độ phức tạp triển khai:** Trung bình (~1–1.5 giờ).
- **Mức ưu tiên & Phân loại:** **`P1` · `MUST FIX`**.

---

#### `UI-007` — Hai nút hành động đáy dính liền mép (`0px` gap) ở màn `PvEDefeat` & `PvPSettlement`, và chữ tràn sát viền nút đỏ ở `PvPForfeitConfirm`
- **Scene bị ảnh hưởng:** `GameplayStage` (các panel kết quả trận đấu & xác nhận bỏ cuộc).
- **GameObject / UI Component:** `Panel_PvEDefeat/DefeatCard` (`Btn_Mid`, `Btn_Right`), `Panel_PvPSettlement/SettlementCard` (`Btn_Mid`, `Btn_Right`), và `Panel_PvpForfeitConfirm/ForfeitConfirmCard/Btn_ConfirmForfeitLeave`.
- **Hành vi / Giao diện hiện tại:**
  1. Trên cả `DefeatCard` (`"UPGRADE"` + `"RETRY"`) lẫn `SettlementCard` (`"ARENA LOBBY"` + `"REMATCH (3 ◆)"`), nút giữa (`Btn_Mid`, `280x70`, neo `0.5`) và nút phải (`Btn_Right`, `290x70`, neo `1.0`) bị tính toán kích thước quá rộng so với nửa phải của thẻ, khiến hai cạnh nút **dính chặt và đè viền lên nhau (`8x39px`)**, không còn khe hở phân tách, trong khi nút trái (`Btn_Left`, `260x70`) lại có khoảng hở bên phải.
  2. Trên `ForfeitConfirmCard`, dòng chữ `"FORFEIT & LEAVE"` (`size=26`) dài bằng đúng bề ngang nút đỏ `292x68`, chạm sát sạt cả viền trái lẫn viền phải (`0px` lề trong), và nội dung body lặp lại câu tiêu đề `"Forfeit Match?"`.
- **Bằng chứng xác thực:** Ảnh `Evidence/08_GameplayStage/05_GameplayStage_PvPForfeitConfirm.png`, `06_GameplayStage_PvPSettlementResult.png`, `07_GameplayStage_PvEDefeatResult.png`; probe `08_GameplayStage_PvEDefeat.txt` (dòng 49: `OVERLAP: 'DefeatCard/Btn_Right' vs 'DefeatCard/Btn_Mid' area=8x39px`) và `08_GameplayStage_PvPSettlement.txt`.
- **Nguyên lý thiết kế bị vi phạm:** Gestalt Proximity, Touch Target Separation (`>= 12–16px` gap), Visual Padding.
- **Tác động tới chất lượng thị giác & UX:** Dễ bấm nhầm giữa `"UPGRADE"` / `"RETRY"` hoặc `"ARENA LOBBY"` / `"REMATCH (3 ◆)"` (gây tốn kim cương ngoài ý muốn!), đồng thời làm màn hình tổng kết trận đấu mất cân xứng rõ rệt.
- **Khuyến nghị sửa đổi chính xác:**
  1. Đặt 3 nút đáy (`Btn_Left`, `Btn_Mid`, `Btn_Right`) trên cả 3 bảng kết quả (`PvEVictory`, `PvEDefeat`, `PvPSettlement`) có cùng chiều rộng đồng nhất **`258x70`** với khoảng hở đối xứng **`22px`** giữa các nút (hoặc gắn `HorizontalLayoutGroup` với `spacing = 22`, `padding = 36` hai bên).
  2. Trong `EnsurePvpForfeitConfirmInlineModal` (`SpikeGameplayHudPresenter.cs` dòng `2127–2143`), tăng bề rộng thẻ xác nhận từ `640` lên `680`, tăng `Btn_ConfirmForfeitLeave` lên `316x68` kèm `offsetMin=(16, 6)`, `offsetMax=(-16, -6)` trên nhãn chữ + `resizeTextForBestFit (20..25)`, và bỏ dòng chữ lặp `"Forfeit Match?"` ở đầu `PvpForfeitWarningMessage`.
- **Thông số đề xuất:** 3 nút đáy: `width = 258px`, `height = 70px`, `spacing = 22px`; `ForfeitConfirmCard`: `sizeDelta = (680, 340)`, nút xác nhận `316x68`, chữ `padding = 16px`.
- **Kết quả cải thiện kỳ vọng:** Ba nút tổng kết trận đấu tách rời sắc nét, đối xứng hoàn hảo và loại bỏ nguy cơ bấm nhầm nút tốn kim cương `REMATCH`.
- **Độ phức tạp triển khai:** Thấp (~20 phút).
- **Mức ưu tiên & Phân loại:** **`P1` · `MUST FIX`**.

---

#### `UI-008` — Dòng thông tin `SubMeta` tràn đè lên mũi tên `›` ở `MainMenu` và `P2Meta` đè lên nút Xúc xắc ở `PvPArena`
- **Scene bị ảnh hưởng:** `MainMenu` và `PvPArena`.
- **GameObject / UI Component:**
  1. `MainMenu`: `Btn_EquippedHeroPill/SubMeta` vs `Btn_EquippedHeroPill/Chevron`.
  2. `PvPArena`: `P2RivalCard/P2Meta` vs `P2RivalCard/Btn_RollRivalDice`.
- **Hành vi / Giao diện hiện tại:**
  1. Ở `MainMenu`, dòng chữ `"WS • WING SPIKER · #01 · LV.31 · OVR 192"` trên thẻ cầu thủ góc dưới trái kéo dài đè thẳng lên ký hiệu mũi tên vàng `›` và thò ra sát mép phải khung thẻ.
  2. Ở `PvPArena`, dòng thông tin vị trí/hạng của đối thủ `P2Meta` căn phải (`UpperRight`) với `horizontalOverflow = Overflow` tràn ngược sang bên trái, vẽ chữ đè trực tiếp lên mặt nút xúc xắc trắng `Btn_RollRivalDice`.
- **Bằng chứng xác thực:** Ảnh `Evidence/01_MainMenu/01_MainMenu_Default.png`, `04_MainMenu_Default_VI.png`, `Evidence/03_PvPArena/01_PvPArena_Default_EN.png`; probe `01_MainMenu.txt` & `03_PvPArena_EN.txt`.
- **Nguyên lý thiết kế bị vi phạm:** Gestalt Containment & Alignment, XAG 102 (*No Overlapping Text and Icons*).
- **Tác động tới chất lượng thị giác & UX:** Tạo điểm nhiễu thị giác ngay trên thẻ thông tin nhân vật chính ở Trang chủ và thẻ Đối thủ ở Đấu trường, giảm độ dễ đọc và cảm giác hoàn thiện.
- **Khuyến nghị sửa đổi chính xác:**
  1. Trên `Btn_EquippedHeroPill`: Rút gọn chuỗi meta về dạng súc tích `"WS · #01 · LV.31 · OVR 192"` (vì `"WS"` đã thể hiện vị trí, hoặc tăng chiều rộng `Btn_EquippedHeroPill` từ `584` lên `636px`), khóa `SubMeta.offsetMax.x = -52f` (trước mũi tên `›`) và bật `resizeTextForBestFit (15..20)`.
  2. Trên `P2RivalCard/P2Meta`: Khóa `horizontalOverflow = HorizontalWrapMode.Wrap` (hoặc `bestFit 15..21`) và đặt biên trái `offsetMin.x` cách mép phải của `Btn_RollRivalDice` tối thiểu `16px` (`offsetMin.x = 88f`).
- **Thông số đề xuất:** `SubMeta.offsetMax.x = -52f`; `P2Meta.offsetMin.x = 88f`, `resizeTextForBestFit = true (15..20)`.
- **Kết quả cải thiện kỳ vọng:** Toàn bộ nhãn thông tin nằm gọn trong biên an toàn, tách biệt rõ khỏi mũi tên điều hướng và nút xúc xắc.
- **Độ phức tạp triển khai:** Thấp (~20 phút).
- **Mức ưu tiên & Phân loại:** **`P1` · `MUST FIX`**.

---

#### `UI-009` — `PvPArena` thiếu nút duyệt đối thủ thủ công `< / >`, ép người chơi bấm Xúc xắc ngẫu nhiên liên tục
- **Scene bị ảnh hưởng:** `PvPArena`.
- **GameObject / UI Component:** `P2RivalCard` / `Btn_RollRivalDice` (`PvPArenaScenePresenter.cs`).
- **Hành vi / Giao diện hiện tại:** Hệ thống có danh sách cố định 6 đối thủ PvP với chỉ số khác nhau, nhưng trên giao diện chỉ có duy nhất một nút xúc xắc quay ngẫu nhiên (`Btn_RollRivalDice`). Không có nút mũi tên `<` / `>` để người chơi chuyển tiến/lùi chọn đúng đối thủ mong muốn.
- **Bằng chứng xác thực:** Ảnh `Evidence/03_PvPArena/01_PvPArena_Default_EN.png` và cây điều khiển active trong `03_PvPArena_EN.txt`.
- **Nguyên lý thiết kế bị vi phạm:** ISO 9241-110 (*Controllability*), Nielsen #3 (*User control and freedom*) & #7 (*Flexibility and efficiency of use*).
- **Tác động tới chất lượng thị giác & UX:** Gây ức chế thao tác không cần thiết khi người chơi muốn chọn đối thủ vừa sức với mức cược nhưng cứ bấm xúc xắc lại nhảy ngẫu nhiên qua người khác.
- **Khuyến nghị sửa đổi chính xác:** Bổ sung cặp nút `<` (`Prev Rival`) và `>` (`Next Rival`) kích thước `52x52px` hai bên tiêu đề đối thủ (hoặc cạnh nút xúc xắc `🎲`) kèm bộ đếm nhỏ `"2 / 6"`, giữ nút xúc xắc cho ai thích chọn ngẫu nhiên. Đồng thời đổi nền nút xúc xắc trắng tinh sang nền than `#1A1D24` viền vàng `#F0B64C` để hòa hợp với bảng màu tối.
- **Thông số đề xuất:** Hai nút `Btn_PrevRival`, `Btn_NextRival` `52x52px`, nền `#1A1D24`, viền `#F0B64C80`, chữ `CrispUiText` `24px`.
- **Kết quả cải thiện kỳ vọng:** Người chơi kiểm soát hoàn toàn việc chọn đối thủ chỉ trong 1–2 cú chạm, giao diện thẻ đối thủ đồng bộ thẩm mỹ 100%.
- **Độ phức tạp triển khai:** Thấp – Trung bình (~40 phút).
- **Mức ưu tiên & Phân loại:** **`P1` · `MUST FIX`**.

---

#### `UI-010` — Tắt hoàn toàn điều hướng Bàn phím & Tay cầm (`Navigation.Mode.None`) trên bản PC và tách đôi 2 hệ Input Module
- **Scene bị ảnh hưởng:** Toàn bộ 12 scene người chơi (`MainMenu` .. `TutorialStage3`).
- **GameObject / UI Component:** `EventSystem` (`StandaloneInputModule` ở 7 scene Meta vs `InputSystemUIInputModule` ở 5 scene Sân đấu) + thuộc tính `Selectable.navigation` trên hầu hết `Button` (`SpikeMetaVisualFactory.cs`).
- **Hành vi / Giao diện hiện tại:** Trong khi gameplay trên sân hỗ trợ chơi bằng bàn phím rất mượt, gần như 100% các nút UI trên toàn bộ 12 scene đều bị đặt cứng `Navigation.Mode = None` và `EventSystem.currentSelectedGameObject = null`. Ngoài ra 7 scene Meta dùng `StandaloneInputModule` cũ còn 5 scene Sân đấu lại dùng `InputSystemUIInputModule` mới.
- **Bằng chứng xác thực:** Toàn bộ 26 tệp probe runtime (`01_MainMenu.txt` .. `12_TutorialStage3_Intro.txt`): `currentSelected=null` và cờ `[NAV:None]` trên mọi nút CTA, thẻ ải, nút nâng cấp và nút modal.
- **Nguyên lý thiết kế bị vi phạm:** Xbox Accessibility Guidelines (**XAG 107 — Full Keyboard & Controller Navigation**), Game Accessibility Guidelines (Intermediate Motor), Nielsen #7 (*Flexibility and efficiency of use* cho nền tảng PC).
- **Tác động tới chất lượng thị giác & UX:** Trên PC, người chơi không thể dùng phím Mũi tên / `WASD` / `Tab` / `Enter` hay D-Pad tay cầm để duyệt menu, chọn ải, bấm `RETRY` / `NEXT STAGE` sau trận mà buộc phải buông bàn phím cầm chuột bấm từng nút.
- **Khuyến nghị sửa đổi chính xác:**
  1. Đồng bộ toàn bộ 12 scene sang `InputSystemUIInputModule` (hoặc cấu hình chung 1 prefab `EventSystem`).
  2. Trong `SpikeMetaVisualFactory.CreateStyledButton` và các nút serialized, giữ `Navigation.Mode.Automatic`, vẽ khung viền sáng vàng rõ nét (`2px`) khi `OnSelect` (chỉ hiện khi nguồn input gần nhất là bàn phím/tay cầm), và tự động gọi `EventSystem.current.SetSelectedGameObject(defaultPrimaryBtn)` khi mở mỗi scene hoặc mở modal (`PauseCard -> Btn_Resume`, `VictoryCard -> Btn_Right`, `ConfirmModal -> Btn_Cancel`).
- **Thông số đề xuất:** `Navigation.Mode.Automatic`; viền Focus bàn phím/gamepad: `#F0B64CFF` dày `2.5px`; phím tắt PC gợi ý nhanh: `Enter / Space` = Confirm/Primary CTA, `Esc` = Back/Pause.
- **Kết quả cải thiện kỳ vọng:** Nâng trải nghiệm bản PC và người dùng tay cầm lên chuẩn game thể thao đa nền tảng chuyên nghiệp.
- **Độ phức tạp triển khai:** Trung bình (~2.5–3 giờ cho toàn bộ 12 scene).
- **Mức ưu tiên & Phân loại:** **`P1` · `SHOULD FIX`** *(Bắt buộc cho bản phát hành PC/Steam; khuyến nghị cao cho bản đa nền tảng PC + Android)*.

---

### NHÓM `P2` — BẤT NHẤT THỊ GIÁC, KỸ THUẬT UI & BẢN ĐỊA HÓA (`11` MỤC)

#### `UI-011` — Khung dây debug `DebugHitboxRect` (xanh cyan / đỏ cam) hiển thị trực tiếp trên người cầu thủ khi thi đấu
- **Scene bị ảnh hưởng:** `GameplayStage`, `New Scene`, `TutorialStage1`, `TutorialStage2`, `TutorialStage3`.
- **GameObject / UI Component:** `SimulationEntityReader` (`showDebugHitboxRect = true` -> tạo `LineRenderer` con `DebugHitboxRect` ở `sortingOrder = 600`) trên thực thể `PLAYER` và `OPPONENT_1`.
- **Hành vi / Giao diện hiện tại:** Một hình chữ nhật viền xanh ngọc sáng (`#00F2BF`) luôn vẽ bao quanh người cầu thủ trong suốt mọi trận đấu PvE, PvP và Tutorial (ở Tutorial còn hiện thêm cả khung đỏ cam `#FF5926` quanh đối thủ máy).
- **Bằng chứng xác thực:** Ảnh `Evidence/08_GameplayStage/01_GameplayStage_ActiveHud_PvE.png`, `Evidence/10_TutorialStage1/02_TutorialStage1_SpotlightCountdown.png` và mã nguồn `Assets/Scripts/Simulation/SimulationEntityReader.cs` (dòng `61–70`, `138`: `[SerializeField] private bool showDebugHitboxRect`).
- **Nguyên lý thiết kế bị vi phạm:** Aesthetic Integrity & Immersion (không để lộ gizmo vật lý kỹ thuật lên lớp hiển thị nghệ thuật).
- **Tác động tới chất lượng thị giác & UX:** Làm giảm tính thẩm mỹ của hoạt ảnh stickman và tạo cảm giác sản phẩm đang ở chế độ gỡ lỗi kỹ thuật.
- **Khuyến nghị sửa đổi chính xác:** Chuyển giá trị serialized của `showDebugHitboxRect` về `false` trên các thực thể nhân vật trong `GameplayStage.unity`, `TutorialStage1..3.unity` (hoặc chặn bằng `#if !UNITY_EDITOR` nếu không bật cờ chẩn đoán).
- **Thông số đề xuất:** `showDebugHitboxRect = false` mặc định trên mọi scene phát hành.
- **Kết quả cải thiện kỳ vọng:** Nhân vật stickman hiển thị sạch sẽ, hòa quyện hoàn toàn với mặt sân và hiệu ứng bóng.
- **Độ phức tạp triển khai:** Thấp (~10 phút).
- **Mức ưu tiên & Phân loại:** **`P2` · `MUST FIX`**.

---

#### `UI-012` — `SettingsModal` trộn lẫn 3 phong cách điều khiển và 2 hệ chữ khác nhau trên 3 hàng liên tiếp (`INPUT`, `SPIKE ASSIST`, `LANGUAGE`)
- **Scene bị ảnh hưởng:** `MainMenu` (và mọi scene Meta mở hộp thoại `SettingsModal` dùng chung qua `SpikeSharedModalsPresenter`).
- **GameObject / UI Component:** `SpikeSharedModalsCanvas/Panel_SettingsModal/SettingsCard` (`Row_Input`, `Row_SpikeAssist`, `Row_Language` trong `SpikeSharedModalsPresenter.cs`).
- **Hành vi / Giao diện hiện tại:** Ba hàng cài đặt xếp ngay sát nhau nhưng mỗi hàng một kiểu:
  1. Hàng `INPUT`: nhãn `CrispUiText` `28px` không khung nền, đi với 2 nút phân đoạn `TOUCH / SLIDER`.
  2. Hàng `SPIKE ASSIST`: bọc trong một hộp xám chữ nhật riêng, nhãn dùng `UnityEngine.UI.Text` thường `20px` `FontStyle.Bold` (*faux-bold*), dùng ô checkbox vuông vàng bên phải.
  3. Hàng `LANGUAGE`: bọc hộp xám riêng, nhãn `Text` thường `20px` `FontStyle.Bold`, dùng 1 nút đơn `ENGLISH (EN)` đổi chữ khi bấm.
  Ngoài ra nút `"RESET SAVE"` dùng chữ đỏ `#CE4E3E` trên nền tối chỉ đạt độ tương phản **`3.75:1`** (dưới chuẩn `4.5:1` WCAG AA).
- **Bằng chứng xác thực:** Ảnh `Evidence/01_MainMenu/02_MainMenu_SettingsModal_EN.png`, `03_MainMenu_SettingsModal_VI.png` và log `01_MainMenu_Settings_EN.txt`.
- **Nguyên lý thiết kế bị vi phạm:** Gestalt Similarity, Nielsen #4 (*Consistency and Standards*), WCAG AA Contrast (`3.75:1 < 4.5:1`).
- **Tác động tới chất lượng thị giác & UX:** Tạo cảm giác giao diện bị "vá thêm" (*patchwork*) qua nhiều đợt code khác nhau, chữ cỡ `18–20px` in đậm giả kém sắc nét hơn hẳn chữ `CrispUiText` `26–28px` ngay phía trên.
- **Khuyến nghị sửa đổi chính xác:** Thiết kế đồng bộ cả 3 hàng `INPUT`, `SPIKE ASSIST`, `LANGUAGE` theo cùng khuôn mẫu của hàng `INPUT`: nhãn bên trái dùng `CrispUiText` `26px` (`FontStyle.Normal` trên `fini_font_semibold`, màu `#DCE1E8`), bên phải dùng cặp nút phân đoạn 2 trạng thái (`[ SLIDER | 2-BTN ]`, `[ ON | OFF ]`, `[ EN | TIẾNG VIỆT ]`) cao `48px`. Đồng thời nâng màu chữ `"RESET SAVE"` từ `#CE4E3E` lên `#F06A5B` (đạt tương phản **`5.35:1`**).
- **Thông số đề xuất:** Chiều cao mỗi hàng: `58px`, khoảng cách hàng: `14px`; font nhãn trái: `CrispUiText` `26px`; segmented pills bên phải: `2 x 136x46px`; màu chữ cảnh báo đỏ: `#F06A5BFF`.
- **Kết quả cải thiện kỳ vọng:** Bảng Cài đặt trở nên gọn gàng, sắc nét và chuyên nghiệp đồng nhất từ trên xuống dưới.
- **Độ phức tạp triển khai:** Trung bình (~1 giờ).
- **Mức ưu tiên & Phân loại:** **`P2` · `SHOULD FIX`**.

---

#### `UI-013` — Tay kéo (`Handle`) của thanh trượt `BGM` và `SFX` bị biến dạng kéo dài thành hình bầu dục méo
- **Scene bị ảnh hưởng:** `MainMenu` (`SettingsModal`) và toàn bộ 5 scene Sân đấu (`PauseCard`).
- **GameObject / UI Component:** `Slider_BGM/Slider/Handle Slide Area/Handle` và `Slider_SFX/Slider/Handle Slide Area/Handle` (`SettingsModal` & `PauseCard`).
- **Hành vi / Giao diện hiện tại:** Hình tròn trắng của nút kéo âm lượng bị kéo giãn theo chiều dọc của `Handle Slide Area`, biến thành hình quả trứng/bầu dục dài mất cân đối và tràn cao gấp đôi thanh rãnh trượt.
- **Bằng chứng xác thực:** Ảnh `Evidence/01_MainMenu/02_MainMenu_SettingsModal_EN.png` và `Evidence/08_GameplayStage/02_GameplayStage_PauseModal.png`.
- **Nguyên lý thiết kế bị vi phạm:** Visual Proportion & Component Geometry.
- **Tác động tới chất lượng thị giác & UX:** Chi tiết nhỏ nhưng đập vào mắt ngay khi mở Cài đặt hoặc Tạm dừng, làm giảm cảm giác trau chuốt kỹ thuật.
- **Khuyến nghị sửa đổi chính xác:** Đặt `anchorMin = (0.5f, 0.5f)` (hoặc giữ anchor X động của `Slider` với `anchorMin.y = 0.5f`, `anchorMax.y = 0.5f`) và khóa kích thước vuông `sizeDelta = (28f, 28f)` kèm `Image.preserveAspect = true` cho `Handle` của cả 4 thanh trượt âm lượng.
- **Thông số đề xuất:** `Handle`: `anchorMin.y = 0.5f`, `anchorMax.y = 0.5f`, `sizeDelta = (28f, 28f)`, `preserveAspect = true`.
- **Kết quả cải thiện kỳ vọng:** Nút kéo âm lượng tròn trịa sắc nét đúng chuẩn thiết kế.
- **Độ phức tạp triển khai:** Thấp (~10 phút).
- **Mức ưu tiên & Phân loại:** **`P2` · `SHOULD FIX`**.

---

#### `UI-014` — Thiếu dịch Tiếng Việt (`VI`) ở tiêu đề/hộp thoại hệ thống (`SETTINGS`, `EXIT GAME?`, `INPUT`) và toàn bộ 3 màn Tutorial
- **Scene bị ảnh hưởng:** `MainMenu` (và các scene dùng `SpikeSharedModalsPresenter`) + `TutorialStage1`, `TutorialStage2`, `TutorialStage3`.
- **GameObject / UI Component:** `SpikeLocalization.cs`, `SpikeSharedModalsPresenter.cs` (`SettingsCard`, `ConfirmCard`), `SpikeInteractiveTutorialDirector.cs`.
- **Hành vi / Giao diện hiện tại:** Khi người chơi chọn ngôn ngữ `TIẾNG VIỆT (VI)`:
  1. Trong `SettingsModal`, một nửa nhãn đã dịch (`"ÂM NHẠC"`, `"HIỆU ỨNG"`, `"HỖ TRỢ ĐẬP BÓNG"`, `"NGÔN NGỮ"`), nhưng tiêu đề **`"SETTINGS"`**, hàng **`"INPUT"`** (`"TOUCH"`), nút **`"ON"`** và toàn bộ hộp thoại thoát game (**`"EXIT GAME?"` / `"Quit to desktop?"` / `"CANCEL"` / `"EXIT"`**) vẫn giữ nguyên tiếng Anh!
  2. Toàn bộ lời thoại Huấn luyện viên, danh sách nhiệm vụ (`"Basic Bump receive"`, `"Hit Spike Light"`, `"Net Jump Spike"`), nút `"Continue ▸"`, `"Skip ▸"` và dòng nhắc sửa sai ở 3 màn Tutorial vẫn hiển thị 100% tiếng Anh.
- **Bằng chứng xác thực:** Ảnh `Evidence/01_MainMenu/03_MainMenu_SettingsModal_VI.png`, `05_MainMenu_ExitConfirmModal.png` và kiểm tra mã nguồn `SpikeInteractiveTutorialDirector.cs` / `SpikeSharedModalsPresenter.cs`.
- **Nguyên lý thiết kế bị vi phạm:** Nielsen #4 (*Consistency — Language Uniformity*) & #2 (*Match between system and the real world*).
- **Tác động tới chất lượng thị giác & UX:** Giao diện nửa Anh nửa Việt trên cùng một bảng hộp thoại gây cảm giác bản dịch chưa hoàn thành; người chơi Việt Nam mới vào game không đọc hiểu trọn vẹn hướng dẫn tân thủ.
- **Khuyến nghị sửa đổi chính xác:** Đưa toàn bộ chuỗi tĩnh còn sót trong `SpikeSharedModalsPresenter` và toàn bộ kịch bản 3 bài học trong `SpikeInteractiveTutorialDirector` qua hàm `SpikeLocalization.Tr(vi, en)` và đăng ký sự kiện `SpikeLocalization.OnLanguageChanged` để cập nhật tức thì khi đổi ngôn ngữ.
- **Thông số đề xuất:** Ví dụ bản dịch gọn: `"SETTINGS"` -> `"CÀI ĐẶT"`, `"INPUT"` -> `"ĐIỀU KHIỂN"` (`"THANH TRƯỢT"` / `"2 NÚT"`), `"EXIT GAME?"` -> `"THOÁT TRÒ CHƠI?"` (`"HỦY"` / `"THOÁT"`), `"Continue ▸"` -> `"Tiếp tục ▸"`, `"Skip ▸"` -> `"Bỏ qua ▸"`.
- **Kết quả cải thiện kỳ vọng:** Hỗ trợ song ngữ Việt – Anh trọn vẹn 100% không còn chuỗi sót.
- **Độ phức tạp triển khai:** Trung bình (~1.5 giờ).
- **Mức ưu tiên & Phân loại:** **`P2` · `MUST FIX`**.

---

#### `UI-015` — Cụm 4 icon điều hướng trung tâm trên `TopHudBar` thiếu nhãn chữ nhận diện, chật badge `99+` và thiếu hiệu ứng tương tác
- **Scene bị ảnh hưởng:** `MainMenu`, `PvECampaign`, `PvPArena`, `ShopScouting`, `PlayerManagement`, `PlayerUpgrade`, `InventoryVault` (7 scene Meta).
- **GameObject / UI Component:** `TopHudBar/CenterNavDock` (`Btn_NavPlayers`, `Btn_NavUpgrade`, `Btn_NavShop`, `Btn_NavInventory` — `SpikeTopHudBarView.cs`).
- **Hành vi / Giao diện hiện tại:** Bốn nút chuyển nhanh giữa các tính năng cốt lõi (`68x56`) chỉ hiển thị icon hình học tối giản không kèm chữ hay tooltip, không gắn `NightTicketButtonFX` (`fx=False`), và huy hiệu đỏ thông báo `99+` (`42x22` với chữ `16px`) nằm sát chật trong góc nút. Ngoài ra trên các màn con (`PlayerUpgrade`, `PvECampaign`...), nút góc trái luôn ghi cứng `"← HOME"` dù hàm `GoBack()` đôi khi quay về màn trung gian trước đó (`PlayerManagement`).
- **Bằng chứng xác thực:** Ảnh `Evidence/01_MainMenu/01_MainMenu_Default.png`, `Evidence/06_PlayerUpgrade/01_PlayerUpgrade_Default.png` và log `01_MainMenu.txt`.
- **Nguyên lý thiết kế bị vi phạm:** Nielsen #6 (*Recognition rather than recall*), Nielsen #4 (*Accurate navigation labels*).
- **Tác động tới chất lượng thị giác & UX:** Người chơi mới khó phân biệt nhanh đâu là nút *Quản lý cầu thủ* vs *Nâng cấp* vs *Chiêu mộ* vs *Kho đá* nếu chưa bấm thử từng nút; nút `"← HOME"` gây bất ngờ khi bấm vào lại quay về màn `PLAYERS`.
- **Khuyến nghị sửa đổi chính xác:**
  1. Mở rộng nhẹ mỗi ô tab trên `CenterNavDock` từ `68x56` lên **`108x60`** để đặt icon `24x24` ở trên và nhãn phụ `CrispUiText` `13px` ở dưới (`ROSTER` / `UPGRADE` / `SCOUT` / `VAULT` — Tiếng Việt: `ĐỘI HÌNH` / `NÂNG CẤP` / `CHIÊU MỘ` / `KHO ĐÁ`), gắn thêm `NightTicketButtonFX` nhẹ và dịch tâm badge `99+` nhô nhẹ ra góc ngoài `(4, 4)` với khung pill bo tròn `46x24`.
  2. Đổi nhãn nút góc trên trái ở các scene con thành `"← BACK"` / `"← QUAY LẠI"` (hoặc chỉ hiện `"← HOME"` khi ngăn xếp lùi dẫn thẳng về `MainMenu`).
- **Thông số đề xuất:** Ô dock `108x60px`, spacing `10px` (tổng bề ngang dock `462px`, vẫn nằm gọn thoải mái ở khoảng trống giữa `TopHudBar`); nhãn tab `13px`.
- **Kết quả cải thiện kỳ vọng:** Hệ thống điều hướng Meta trở nên tự giải thích (*self-descriptive*) ngay từ lần mở game đầu tiên.
- **Độ phức tạp triển khai:** Trung bình (~1 giờ).
- **Mức ưu tiên & Phân loại:** **`P2` · `SHOULD FIX`**.

---

#### `UI-016` — Bất nhất định dạng con số tiền tệ (`995.1K` vs `998,540` vs `998529`) và cắt ngang tên đối thủ `ShortName` không có dấu `"…"`
- **Scene bị ảnh hưởng:** Toàn bộ 7 scene Meta + `GameplayStage`.
- **GameObject / UI Component:** `SpikeTopHudBarView.cs`, `ShopScoutingScenePresenter.cs`, `SpikeGameplayHudPresenter.cs` (`PvPSettlement` & hàm `ShortName` cho `RightTeamLabel`).
- **Hành vi / Giao diện hiện tại:**
  1. Ngay trên cùng thanh `TopHudBar`, Vàng được rút gọn thành `"995.1K"`, EXP bên cạnh lại in đầy đủ có dấu phẩy `"998,540"`, nhưng khi vào màn kết quả quay Gacha `10×` hoặc tổng kết `PvPSettlement`, số dư Kim cương lại in số nguyên thô không dấu phân cách (**`"998529"`**, **`"998532"`**).
  2. Trên bảng tỷ số `GameplayStage`, hàm `ShortName` cắt cứng chuỗi dài hơn 12 ký tự mà không thêm `"…"`, biến tên Boss `"ROOKIE BLOCKER"` thành **`"ROOKIE BLOCK"`** trông như lỗi thiếu chữ. Đồng thời màu đỏ `#CE4E3E` của tên đội phải chỉ đạt tương phản `4.24:1`.
- **Bằng chứng xác thực:** Ảnh `Evidence/01_MainMenu/01_MainMenu_Default.png`, `Evidence/04_ShopScouting/05_ShopScouting_TenReveal_5x2.png`, `Evidence/08_GameplayStage/01_GameplayStage_ActiveHud_PvE.png`, `06_GameplayStage_PvPSettlementResult.png`.
- **Nguyên lý thiết kế bị vi phạm:** Nielsen #4 (*Consistency in Data Formatting*), XAG 101 & 102.
- **Tác động tới chất lượng thị giác & UX:** Số lớn `6–7` chữ số không có dấu phẩy rất khó đọc lướt để kiểm chứng giao dịch trừ tiền; tên Boss bị cắt cụt làm giảm độ chuyên nghiệp.
- **Khuyến nghị sửa đổi chính xác:**
  1. Tạo 1 hàm tiện ích duy nhất `SpikeMetaFormat.FormatCurrency(long value, bool compactOverMillion = true)`: mọi số `< 1,000,000` định dạng chuẩn `"N0"` (`998,529`); chỉ rút gọn `1.25M` khi `>= 1,000,000`, áp dụng đồng bộ cho cả `TopHudBar`, `ShopScouting` và `PvPSettlement`.
  2. Trên `ScoreboardHUD`, nới chiều rộng `LeftTeamLabel` / `RightTeamLabel` từ `156px` lên `184px` (đồng thời đẩy chấm vàng giao bóng `leftServeBadge` cách mép chữ `8px` để không dính vào chữ `'E'` của `"RYUJI ACE"`), bật `resizeTextForBestFit (18..25)` với ngưỡng cắt `18` ký tự kèm `"…"`, và nâng màu đỏ tên đội phải từ `#CE4E3E` lên `#F06A5B` (`5.35:1`).
- **Thông số đề xuất:** `TeamLabel` box `184x50`, `bestFit 18..25`, `RightTeamLabel.color = #F06A5BFF`, `serveDotGap = 8px`.
- **Kết quả cải thiện kỳ vọng:** Mọi con số tài nguyên và tên tuyển thủ trên bảng điểm hiển thị đồng bộ, rõ ràng, không còn dính chấm giao bóng hay cụt chữ.
- **Độ phức tạp triển khai:** Thấp (~20 phút).
- **Mức ưu tiên & Phân loại:** **`P2` · `SHOULD FIX`**.

---

#### `UI-017` — `PlayerUpgrade` vẽ lặp lại 2 lần đồng hồ Pool `0/110` (một cái bị đơ không cập nhật khi cộng nháp) trong khi ẩn mất `OVR` & Hạng
- **Scene bị ảnh hưởng:** `PlayerUpgrade`.
- **GameObject / UI Component:** `BioHeaderPlaque/bioPoolRing` & `bioOvrBadgeText` vs `UpgradeWorkspace/headerPoolRing` (`PlayerUpgradeScenePresenter.cs`).
- **Hành vi / Giao diện hiện tại:** Khung thông tin cầu thủ bên trái (`BioHeaderPlaque`) vẽ một vòng tròn hạn mức nâng cấp `0/110` (`bioPoolRing`), và ngay bên phải khung nâng cấp lại vẽ thêm một vòng `0/110` thứ hai (`headerPoolRing`). Khi người chơi bấm `+10` cộng điểm nháp, vòng bên phải nhảy lên `"40/110"` nhưng vòng bên trái vẫn đứng im ở `"0/110"`, trong khi ô `bioOvrBadgeText` bên trái bị gán chuỗi rỗng `""` nên màn hình nâng cấp không hề cho thấy tổng `OVR` tăng từ bao nhiêu lên bao nhiêu!
- **Bằng chứng xác thực:** Ảnh `Evidence/06_PlayerUpgrade/01_PlayerUpgrade_Default.png` và `02_PlayerUpgrade_PendingStepsPreview.png`.
- **Nguyên lý thiết kế bị vi phạm:** Nielsen #1 (*Visibility of system status — Single authoritative state indicator*), Information Architecture.
- **Tác động tới chất lượng thị giác & UX:** Hai đồng hồ cùng tên trên một màn hình báo hai số khác nhau gây hoang mang; đồng thời người chơi thiếu phản hồi tổng hợp quan trọng nhất khi nâng cấp là mức tăng `OVR` tổng.
- **Khuyến nghị sửa đổi chính xác:** Ẩn/bỏ vòng `bioPoolRing` trùng lặp ở thẻ bên trái (giữ `headerPoolRing` bên phải làm đồng hồ Pool duy nhất), và dùng vị trí đó trong `BioHeaderPlaque` để hiển thị Huy hiệu Hạng (`[S]`) cùng chỉ số **`OVR 142`** (khi có điểm cộng nháp thì hiển thị **`OVR 142 → 152`** màu vàng `#F0B64C`).
- **Thông số đề xuất:** `bioPoolRing.SetActive(false)`; `bioOvrBadgeText`: `CrispUiText` `28px`, hiển thị `"OVR {current}"` hoặc `"OVR {current} <color=#F0B64C>→ {projected}</color>"`.
- **Kết quả cải thiện kỳ vọng:** Xóa sạch mâu thuẫn trạng thái khi cộng nháp và bổ sung động lực nâng cấp rõ ràng qua con số `OVR` tăng trực tiếp.
- **Độ phức tạp triển khai:** Thấp (~25 phút).
- **Mức ưu tiên & Phân loại:** **`P2` · `SHOULD FIX`**.

---

#### `UI-018` — `InventoryVault` mở mặc định vào đá hạng `S` (không ghép được) kèm sơ đồ giả `"3× S -> 100% -> MAX S"` và lộ tiền tố kỹ thuật `[WS - *]`
- **Scene bị ảnh hưởng:** `InventoryVault`, `ShopScouting` (`SingleReveal`), `PlayerUpgrade` (`BreakthroughModal`).
- **GameObject / UI Component:** `InventoryVaultScenePresenter.cs` (logic chọn mặc định & panel công thức phải) + tên hiển thị nguyên liệu đá đột phá.
- **Hành vi / Giao diện hiện tại:**
  1. Khi mở Kho đá (`InventoryVault`), ô đầu tiên được tự động chọn là đá hạng `S`. Dù hạng `S` là bậc cao nhất không thể ghép thêm (nút dưới hiện `MAX TIER` bị khóa), khung bàn ghép bên phải vẫn hiển thị 3 ô nguyên liệu `"3× S"` dẫn qua mũi tên `"100% ▶"` tới `"MAX S"`.
  2. Tên đá đột phá ở cả Kho đá, màn trùng thẻ Gacha và modal Đột phá đều gắn cứng tiền tố vị trí **`"[WS - D]"` / `"[WS - S]"`**, kể cả khi đá đó là nguyên liệu dùng chung hoặc vừa rơi ra từ một cầu thủ chuyền hai (`Se`).
- **Bằng chứng xác thực:** Ảnh `Evidence/07_InventoryVault/01_InventoryVault_AllStones.png`, `03_InventoryVault_AfterFusionFeedback.png`, `Evidence/04_ShopScouting/04_ShopScouting_SingleReveal.png`, `Evidence/06_PlayerUpgrade/03_PlayerUpgrade_BreakthroughModal.png`.
- **Nguyên lý thiết kế bị vi phạm:** ISO 9241-110 (*Self-Descriptiveness*), Nielsen #2 (*Match between system and real world — tránh lộ mã định danh nội bộ*).
- **Tác động tới chất lượng thị giác & UX:** Người chơi tưởng nhầm mình bị lỗi không ghép được đá `S` dù thấy công thức `100%`, và hiểu lầm đá `[WS - D]` chỉ dùng được cho vị trí Chủ công (`WS`) chứ không dùng được cho Chắn giữa (`MB`) hay Chuyền hai (`SE`).
- **Khuyến nghị sửa đổi chính xác:**
  1. Khi vào `InventoryVault`, ưu tiên tự động chọn bậc đá thấp nhất đang có `count >= 3` (có thể ghép ngay); nếu không có bậc nào `>= 3`, chọn bậc đá thấp nhất đang sở hữu `count > 0` (chỉ chọn `S` nếu người chơi tự bấm vào).
  2. Khi người chơi bấm chọn đá `S`, ẩn 3 ô công thức `3× -> 100%` và hiển thị thẻ huy hiệu vinh danh `"RANK S — MAXIMUM TIER (Used directly for S-Rank Athlete Breakthrough)"`.
  3. Chuẩn hóa tên hiển thị của đá đột phá thành `"RANK {tier} BREAKTHROUGH STONE"` / `"ĐÁ ĐỘT PHÁ HẠNG {tier}"` (bỏ tiền tố cứng `[WS - ]`).
- **Thông số đề xuất:** Hàm chọn mặc định `ResolveInitialSelectedStoneIndex()`: duyệt từ `D -> A+` tìm `count >= 3`, fallback `count > 0`, fallback `D`.
- **Kết quả cải thiện kỳ vọng:** Người chơi mở Kho đá là có thể bấm ghép ngay lập tức với thông tin công thức và phạm vi sử dụng chính xác 100%.
- **Độ phức tạp triển khai:** Thấp – Trung bình (~35 phút).
- **Mức ưu tiên & Phân loại:** **`P2` · `SHOULD FIX`**.

---

#### `UI-019` — Trộn lẫn 2 họ font (`LegacyRuntime` vs `fini_font_semibold`) và lệch cấu hình `CanvasScaler` / thiếu `MetaSafeAreaFitter` trên các `Canvas` Sân đấu & Tutorial
- **Scene bị ảnh hưởng:** `GameplayStage`, `New Scene`, `TutorialStage1`, `TutorialStage2`, `TutorialStage3`.
- **GameObject / UI Component:** `Canvas` (`order=10`, `match=0.50`, `safeFitters=0`), `SpikeGameplayHudCanvas` (`order=120`, `match=1.00`, `safeFitters=1`), và `TutorialOverlayCanvas` (`order=140`, `match=0.50`, `safeFitters=0`).
- **Hành vi / Giao diện hiện tại:**
  1. Trên cùng một màn hình thi đấu, bảng điểm và modal trên `SpikeGameplayHudCanvas` dùng `CrispUiText` với font thể thao `fini_font_semibold` và `matchWidthOrHeight = 1.00` kèm `MetaSafeAreaFitter`, trong khi cụm nút bấm hành động (`JUMP`, `BUMP`, `SERVE`, `SLIDE`, `SPIKE M`) trên `Canvas` lại dùng `Text` mặc định với font hệ thống `LegacyRuntime.ttf`, `matchWidthOrHeight = 0.50` và **không có `MetaSafeAreaFitter`**.
  2. Ở 3 màn Tutorial, `TutorialOverlayCanvas` cũng không có `MetaSafeAreaFitter` và dùng `Text` thường thay vì `CrispUiText`.
- **Bằng chứng xác thực:** Probe runtime `08_GameplayStage_ActiveHud.txt` (dòng 5–6, 13–23) và `10_TutorialStage1_Drill.txt` (dòng 5–7).
- **Nguyên lý thiết kế bị vi phạm:** Technical UI Architecture Consistency, Mobile Safe-Area Compliance, Typography Cohesion.
- **Tác động tới chất lượng thị giác & UX:** Trên điện thoại màn hình siêu dài `20:9` / `21:9` có tai thỏ hoặc camera đục lỗ, bảng tỷ số tự động thụt vào vùng an toàn nhưng thanh trượt di chuyển bên trái (`Canvas`) và bảng nhiệm vụ Tutorial (`TutorialOverlayCanvas`) không có `MetaSafeAreaFitter` nên có nguy cơ lấn sát vào vùng tai thỏ/mép cong màn hình; đồng thời hai lớp Canvas co giãn với tỷ lệ toán học khác nhau (`match=0.50` vs `1.00`).
- **Khuyến nghị sửa đổi chính xác:**
  1. Gán font `fini_font_semibold` (ưu tiên qua `CrispUiText`) cho nhãn của toàn bộ nút điều khiển trong `P02ActionButtonBootstrap` và văn bản trên `TutorialOverlayCanvas`.
  2. Gắn container `MetaSafeAreaFitter` bọc ngoài `SpikeActionButtons` trên `Canvas` và bọc ngoài nội dung của `TutorialOverlayCanvas`, đồng thời thống nhất chiến lược `CanvasScaler` (hoặc gắn `MetaAdaptiveCanvasScaler` cho cả 3 Canvas).
- **Thông số đề xuất:** Font thống nhất toàn game: `fini_font_semibold`; mọi overlay HUD tương tác đều nằm dưới 1 `RectTransform` gắn `MetaSafeAreaFitter`.
- **Kết quả cải thiện kỳ vọng:** Toàn bộ HUD thi đấu đồng nhất một ngôn ngữ chữ thể thao sắc nét và co giãn an toàn tuyệt đối trên mọi màn hình điện thoại tai thỏ.
- **Độ phức tạp triển khai:** Trung bình (~1.5 giờ).
- **Mức ưu tiên & Phân loại:** **`P2` · `SHOULD FIX`**.

---

#### `UI-020` — Trùng lặp hai scene sân đấu `GameplayStage.unity` và `Assets/Resources/New Scene.unity` trong danh sách Build phát hành
- **Scene bị ảnh hưởng:** `New Scene` (`Build Index 7`) và `GameplayStage` (`Build Index 8`).
- **GameObject / UI Component:** Cấu hình `EditorBuildSettings` và luồng điều hướng Exhibition / Sandbox.
- **Hành vi / Giao diện hiện tại:** Cả `Assets/Resources/New Scene.unity` lẫn `Assets/Scenes/GameplayStage.unity` đều đang được bật (`enabled = true`) trong `Build Settings` với 95% cây GameObject sân đấu và HUD giống nhau.
- **Bằng chứng xác thực:** Kiểm kê `EditorBuildSettings.scenes` (`index 7` vs `index 8`) và so sánh probe `08_GameplayStage_ActiveHud.txt` vs `09_NewScene_Default.txt`.
- **Nguyên lý thiết kế bị vi phạm:** Single Source of Truth (tránh phân mảnh bảo trì UI giữa 2 tệp `.unity` song song).
- **Tác động tới chất lượng thị giác & UX:** Tăng dung lượng gói cài `.apk`/PC và rất dễ gây lỗi sửa UI ở `GameplayStage` nhưng quên cập nhật ở `New Scene` (hoặc ngược lại).
- **Khuyến nghị sửa đổi chính xác:** Xác nhận rõ vai trò của `New Scene.unity`: nếu mọi trận đấu của người chơi đều đi qua `GameplayStage.unity` và `New Scene.unity` chỉ phục vụ bộ test tự động Editor (`P02/P03/P04`), hãy giữ `New Scene.unity` trong dự án cho Editor Test nhưng bỏ tick khỏi `Build Settings` bản build thương mại (hoặc trích xuất phần HUD sân đấu thành 1 Prefab dùng chung cho cả 2 scene).
- **Thông số đề xuất:** Đóng gói cụm `SpikeGameplayHudCanvas` thành Prefab dùng chung nếu cần giữ cả 2 scene.
- **Kết quả cải thiện kỳ vọng:** Đảm bảo mọi bản vá UI sân đấu luôn đồng bộ 100% không bao giờ lệch giữa các chế độ.
- **Độ phức tạp triển khai:** Trung bình (~1 giờ).
- **Mức ưu tiên & Phân loại:** **`P2` · `SHOULD FIX`**.

---

#### `UI-021` — Thiếu ký hiệu dẫn hướng trực quan cho thao tác ẩn "Giữ-kéo đổi lực đập" (`TutorialStage2`) và ngưỡng nhảy `>= 80%` (`TutorialStage3`), nút `Skip ▸` hơi nhỏ
- **Scene bị ảnh hưởng:** `TutorialStage1`, `TutorialStage2`, `TutorialStage3` (và cụm `DedicatedSpike` trên sân).
- **GameObject / UI Component:** `TutorialOverlayCanvas/2_LeftObjectiveChecklist/SkipPhaseBtn` (`156x42`), `DedicatedSpike` (`165x165`), `SpikeInteractiveTutorialDirector.cs`.
- **Hành vi / Giao diện hiện tại:**
  1. Nút `Skip ▸` chỉ cao `42px` trên độ phân giải tham chiếu `1080p` (tương đương `~23px` trên cửa sổ `607p`, nhỏ hơn chuẩn chạm thoải mái `48px+`).
  2. Ở `TutorialStage2`, người mới được yêu cầu chuyển sang `Spike Light` bằng thao tác nhấn giữ `>= 0.22s` rồi vuốt trên nút `SPIKE M`, nhưng trước khi nhấn giữ không có hình mũi tên gợi ý vuốt về hướng nào là `Light / Medium / Strong`.
  3. Ở `TutorialStage3`, cú đập trên không bị khóa cho tới khi đạt `>= 80%` độ cao nhảy (`MIN_SPIKE_HEIGHT_RATIO = 0.80f`), nhưng không có tín hiệu nháy nhẹ báo thời điểm "mở khóa đập" ở đỉnh nhảy cho người mới tập căn nhịp.
  4. Bounding-box vuông của `DedicatedSpike` chồng nhẹ góc (`24x24px`, `58x4px`) lên `JUMP`, `BUMP`, `SERVE` và nằm đè lên vị trí cột lưới xanh ở trạng thái mặc định.
- **Bằng chứng xác thực:** Ảnh `Evidence/11_TutorialStage2/02_TutorialStage2_ActiveDrill.png`, `Evidence/12_TutorialStage3/02_TutorialStage3_SpotlightOverlay.png` và probe `10_TutorialStage1_Drill.txt` (dòng 42, 45–47).
- **Nguyên lý thiết kế bị vi phạm:** Norman's Signifiers, Fitts's Law (`SkipPhaseBtn` height), Nielsen #1 (*Visibility of system status*).
- **Tác động tới chất lượng thị giác & UX:** Tăng độ dốc học tập (*learning curve*) ở 2 kỹ năng quan trọng nhất của game (đổi lực đập và căn đỉnh nhảy đập bóng).
- **Khuyến nghị sửa đổi chính xác:**
  1. Tăng kích thước `SkipPhaseBtn` từ `156x42` lên **`176x54`**.
  2. Trong `TutorialStage2`, vẽ một vòng cung gợi ý 3 hướng (`↖ L · ↑ M · ↗ S`) mờ cạnh nút `SPIKE M` kèm mũi tên động hướng về `L`.
  3. Trong `TutorialStage3` (hoặc khi bật `SPIKE ASSIST`), kích hoạt một vòng sáng flash nhanh quanh nút `SPIKE`/`JUMP` ngay frame nhân vật vừa vượt ngưỡng `80%` độ cao nhảy; đồng thời bật kiểm tra bán kính tròn (`raycast circle check` hoặc `alphaHitTestMinimumThreshold = 0.1f`) trên ảnh đĩa tròn để triệt tiêu hoàn toàn vùng chồng góc vuông `24x24px` giữa các nút tròn!
- **Thông số đề xuất:** `SkipPhaseBtn`: `176x54px`; đĩa nút tròn: kiểm tra khoảng cách tâm `Vector2.Distance(localPt, center) <= radius` trong `ICanvasRaycastFilter` (loại bỏ 100% va chạm ở 4 góc vuông trống của ảnh nút tròn mà không cần dời vị trí cụm nút quen tay!).
- **Kết quả cải thiện kỳ vọng:** Cụm 5 nút tròn bấm cực chuẩn không bao giờ dính góc vuông, đồng thời tân thủ nắm bắt ngay cơ chế vuốt đổi lực đập và nhịp đập đỉnh nhảy.
- **Độ phức tạp triển khai:** Trung bình (~1.5–2 giờ).
- **Mức ưu tiên & Phân loại:** **`P2` · `SHOULD FIX`**.

---

### NHÓM `P3` — ĐÁNH BÓNG THẨM MỸ VI MÔ (`5` MỤC `OPTIONAL`)

#### `UI-022` — Ký tự kim cương Unicode `◆` bị phình to quá khổ so với cỡ chữ trên các nút CTA (`PvPArena`, `MainMenu`, `GameplayStage`)
- **Scene bị ảnh hưởng:** `MainMenu`, `PvPArena`, `ShopScouting`, `GameplayStage` (`PvPSettlement` & `PvEVictory`).
- **GameObject / UI Component:** Các nhãn nút chứa ký tự `◆` như `"FIGHT (3 ◆)"`, `"REMATCH (3 ◆)"`, `"STAKE TIERS: 3 / 10 / 25 ◆"`.
- **Hành vi / Giao diện hiện tại:** Trong font `fini_font_semibold`, glyph Unicode `◆` có bounding box lớn hơn nhiều so với chữ cái viết hoa, khiến viên kim cương đen/vàng trông thô và lệch hẳn so với icon sprite kim cương tinh xảo `fini_icon_diamond` trên thanh `TopHudBar`.
- **Bằng chứng xác thực:** Ảnh `Evidence/03_PvPArena/01_PvPArena_Default_EN.png` và `Evidence/08_GameplayStage/06_GameplayStage_PvPSettlementResult.png`.
- **Nguyên lý thiết kế bị vi phạm:** Iconography Consistency & Typographic Rhythm.
- **Tác động tới chất lượng thị giác & UX:** Làm giảm nhẹ độ tinh tế của các nút liên quan tới tiền tệ cao cấp (Kim cương).
- **Khuyến nghị sửa đổi chính xác:** Bọc ký tự `◆` trong thẻ Rich Text `<size=72%>◆</size>` (sửa trong 2 phút) hoặc đặt một `Image` con dùng sprite `fini_icon_diamond` `22x22px` cạnh nhãn số lượng.
- **Thông số đề xuất:** Rich text nhanh: `<size=72%>◆</size>` (ví dụ: `36px` chữ -> `26px` glyph `◆`).
- **Kết quả cải thiện kỳ vọng:** Ký hiệu kim cương cân đối hài hòa với dòng chữ CTA trên mọi màn hình.
- **Độ phức tạp triển khai:** Thấp (~10 phút với `<size=72%>`).
- **Mức ưu tiên & Phân loại:** **`P3` · `OPTIONAL`**.

---

#### `UI-023` — Thanh kéo co chỉ số đối đầu (`H2H Tug Bars`) ở `PvPArena` chạy xuyên qua phía sau tấm bảng nhãn trung tâm
- **Scene bị ảnh hưởng:** `PvPArena`.
- **GameObject / UI Component:** Cụm 4 thanh so sánh chỉ số trung tâm `ATK / DEF / SPD / JMP` (`PvPArenaScenePresenter.cs`).
- **Hành vi / Giao diện hiện tại:** Thanh màu đối đầu chạy liên tục từ trái sang phải băng qua phía sau hộp nhãn chữ `ATK / DEF / SPD / JMP` đặt đè ở giữa; khi hai bên chênh lệch nhiều, phần màu của bên yếu hơn chỉ lấp ló một mẩu rất mảnh sát cạnh hộp nhãn trông như lỗi vẽ thừa pixel.
- **Bằng chứng xác thực:** Ảnh `Evidence/03_PvPArena/01_PvPArena_Default_EN.png`.
- **Nguyên lý thiết kế bị vi phạm:** Gestalt Clean Geometry & Visual Precision.
- **Tác động tới chất lượng thị giác & UX:** Chi tiết thẩm mỹ nhỏ gây cảm giác thanh biểu đồ chưa được cắt biên gọn gàng.
- **Khuyến nghị sửa đổi chính xác:** Chia mỗi hàng chỉ số thành 2 thanh độc lập tỏa ra hai phía từ mép ngoài của hộp nhãn trung tâm (`LeftBar` mọc từ mép trái nhãn sang trái theo tỷ lệ `p1 / maxStat`, `RightBar` mọc từ mép phải nhãn sang phải theo tỷ lệ `p2 / maxStat`).
- **Thông số đề xuất:** Hộp nhãn giữa rộng `84px`; `LeftBar` pivot `(1f, 0.5f)` neo cách tâm `-48px`; `RightBar` pivot `(0f, 0.5f)` neo cách tâm `+48px`.
- **Kết quả cải thiện kỳ vọng:** Biểu đồ đối đầu 4 chỉ số cân xứng, sắc nét như đồ họa truyền hình thể thao chuyên nghiệp.
- **Độ phức tạp triển khai:** Thấp (~25 phút).
- **Mức ưu tiên & Phân loại:** **`P3` · `OPTIONAL`**.

---

#### `UI-024` — Thẻ kết quả thua `DefeatCard` để trống một khoảng đen lớn (`~180px`) ở giữa thẻ
- **Scene bị ảnh hưởng:** `GameplayStage` (`Panel_PvEDefeat`).
- **GameObject / UI Component:** `SpikeGameplayHudCanvas/Panel_PvEDefeat/DefeatCard`.
- **Hành vi / Giao diện hiện tại:** `DefeatCard` giữ khung chiều cao lớn tương tự thẻ Chiến thắng nhưng không có 3 hàng phần thưởng và thanh EXP tài khoản, để lại một vùng đen trống rỗng cao khoảng `180px` giữa hàng 3 ngôi sao rỗng `☆ ☆ ☆` và hàng nút đáy (`MAIN MENU / UPGRADE / RETRY`).
- **Bằng chứng xác thực:** Ảnh `Evidence/08_GameplayStage/07_GameplayStage_PvEDefeatResult.png`.
- **Nguyên lý thiết kế bị vi phạm:** Gestalt Balance & Whitespace Proportion (khoảng trống bị động do ẩn phần tử khác với khoảng thở chủ đích).
- **Tác động tới chất lượng thị giác & UX:** Khiến bảng thông báo Thua trông trống trải, thiếu điểm tựa thông tin gợi ý cải thiện cho người chơi.
- **Khuyến nghị sửa đổi chính xác:** Thu gọn chiều cao `DefeatCard.sizeDelta.y` xuống khoảng `380–410px` **HOẶC** đặt một dòng gợi ý huấn luyện hữu ích ngay vào khoảng trống đó (ví dụ: `"GỢI Ý: Nâng cấp JMP & ATK hoặc giữ nút ĐỠ để tung Giao bóng tấn công!"` kèm so sánh `OVR Bạn vs OVR Boss`).
- **Thông số đề xuất:** `DefeatCard.sizeDelta = (896f, 400f)` (hoặc giữ chiều cao và thêm `CoachTipBox` cao `88px` nền `#14171F`).
- **Kết quả cải thiện kỳ vọng:** Bảng kết quả Thua cân đối chặt chẽ và điều hướng tự nhiên người chơi sang nút vàng `UPGRADE` / `RETRY`.
- **Độ phức tạp triển khai:** Thấp (~20 phút).
- **Mức ưu tiên & Phân loại:** **`P3` · `OPTIONAL`**.

---

#### `UI-025` — Vận động viên `K. SHINJI` hiển thị số áo `#00` trong dữ liệu cầu thủ
- **Scene bị ảnh hưởng:** `PlayerManagement`, `PvPArena`, `ShopScouting`.
- **GameObject / UI Component:** Dữ liệu cơ sở `AthleteBaseData` (`K. SHINJI` jersey number) hiển thị trên `PlayerManagement` & `PvPArena`.
- **Hành vi / Giao diện hiện tại:** Khi chọn hoặc quay trúng vận động viên `K. SHINJI`, số áo hiển thị là `#00` (trong bóng chuyền thi đấu tiêu chuẩn số áo hợp lệ thường từ `#01` đến `#99`, hoặc `#00` dễ bị người chơi nhìn nhầm là dữ liệu chưa khởi tạo `0`).
- **Bằng chứng xác thực:** Ảnh `Evidence/05_PlayerManagement/02_PlayerManagement_ScrolledBottom.png` và dữ liệu roster runtime.
- **Nguyên lý thiết kế bị vi phạm:** Domain Authenticity (Match between system and real-world volleyball).
- **Tác động tới chất lượng thị giác & UX:** Chi tiết nhỏ dễ bị tưởng nhầm là placeholder `00`.
- **Khuyến nghị sửa đổi chính xác:** Gán số áo từ `#01..#18` không trùng nhau cho 18 vận động viên (ví dụ `#18` cho `K. SHINJI`).
- **Thông số đề xuất:** `jerseyNumber = 18`.
- **Kết quả cải thiện kỳ vọng:** Chi tiết hồ sơ cầu thủ chân thực hơn với môn bóng chuyền.
- **Độ phức tạp triển khai:** Thấp (~5 phút).
- **Mức ưu tiên & Phân loại:** **`P3` · `OPTIONAL`**.

---

#### `UI-026` — Hình chữ nhật vùng gợi ý đứng trên sàn ở 3 màn Tutorial thiếu đường viền định hình
- **Scene bị ảnh hưởng:** `TutorialStage1`, `TutorialStage2`, `TutorialStage3`.
- **GameObject / UI Component:** Sprite/Quad vùng sáng mờ trên mặt sàn sân đấu trong `SpikeInteractiveTutorialDirector`.
- **Hành vi / Giao diện hiện tại:** Vùng mục tiêu di chuyển trên mặt sân hiển thị dưới dạng một hình chữ nhật trắng đục mờ phẳng không có viền, cắt ngang qua vạch trắng sân đấu và cột lưới nhìn giống một vệt lóa sáng ngẫu nhiên hơn là một vùng khu vực chiến thuật trên sàn.
- **Bằng chứng xác thực:** Ảnh `Evidence/10_TutorialStage1/02_TutorialStage1_SpotlightCountdown.png`, `Evidence/11_TutorialStage2/02_TutorialStage2_ActiveDrill.png`, `Evidence/12_TutorialStage3/02_TutorialStage3_SpotlightOverlay.png`.
- **Nguyên lý thiết kế bị vi phạm:** Figure-Ground & Perspective Integration.
- **Tác động tới chất lượng thị giác & UX:** Giảm nhẹ độ rõ ràng và chiều sâu phối cảnh 2.5D của mặt sân gỗ trong màn hướng dẫn.
- **Khuyến nghị sửa đổi chính xác:** Giảm độ đục phần ruột vùng sàn xuống `alpha = 0.06f`, chuyển sang tông vàng ấm `#F0B64C` và vẽ hai vạch giới hạn trái–phải sáng rõ trên mặt sàn trùng góc phối cảnh với vạch sân (`CourtLineRenderer`).
- **Thông số đề xuất:** Fill `#F0B64C10`, hai biên dọc trên sàn `#F0B64CCC` rộng `0.06m`.
- **Kết quả cải thiện kỳ vọng:** Khu vực đón bóng/giậm nhảy hòa nhập tự nhiên vào mặt sân phối cảnh 2.5D.
- **Độ phức tạp triển khai:** Thấp (~25 phút).
- **Mức ưu tiên & Phân loại:** **`P3` · `OPTIONAL`**.

---

## 4. Danh Mục Bảo Tồn Thiết Kế Thành Công (`KEEP AS IS` — Tuyệt Đối Không Đập Đi Làm Lại)

Theo đúng nguyên tắc tôn trọng bản sắc sản phẩm hiện hữu, **8 quyết định thiết kế và kỹ thuật sau đây đang hoạt động rất hiệu quả và cần được giữ nguyên (`KEEP AS IS`)**:

1. **`KEEP-01` — Ngôn ngữ mỹ thuật *"Night Ticket"* (Obsidian `#0E1014` + Vàng thể thao `#F0B64C` + Ánh đèn sân khấu):** Tạo được cá tính riêng biệt, sang trọng và tôn nổi hoàn hảo hình bóng nhân vật stickman đen mà không rơi vào bẫy giao diện mobile lòe loẹt hay dashboard văn phòng.
2. **`KEEP-02` — Kiến trúc chữ `CrispUiText` raster 1:1 theo mật độ điểm ảnh gốc:** Giải quyết triệt để bệnh nhòe chữ của Unity uGUI `Text` mà không cần gánh chi phí chuyển đổi toàn bộ dự án sang TextMeshPro ngay sát ngày phát hành.
3. **`KEEP-03` — Hệ phản hồi nút cơ học `NightTicketButtonFX` & `PremiumButtonPerimeterGraphic`:** Gờ nổi đáy 3D, sóng chạm (*ripple*) và tia sáng chạy viền trên CTA chính mang lại cảm giác bấm cao cấp, dứt khoát.
4. **`KEEP-04` — Chuyển cảnh lưỡi cắt chéo 13° `SpikeSceneSlideTransition` & Modal `MetaModalEntranceAnimator` (`175ms`/`120ms`):** Thời lượng cực chuẩn cho game hành động thể thao — nhanh, khỏe khoắn, không gây chờ đợi.
5. **`KEEP-05` — Hệ thống Game-Feel Sân đấu (`BallFeedbackPresenter` + `CameraFollow` Cinemachine Dual-VCam):** Slow-mo `1/6` khi đập bóng, zoom cận `3.10m`, prep-zoom `0.80x` theo `Ball.lastAct`, 3 đợt sóng xung kích sàn, nghiêng sân `15%`, quỹ đạo giao bóng 48 chấm và HUD tốc độ `km/h + m` đạt đẳng cấp rất cao.
6. **`KEEP-06` — Nút `DedicatedSpike` giữ-kéo đổi 3 lực đập & Trình tùy biến HUD `⚙ CUSTOM UI`:** Giải pháp UX thông minh giúp gói gọn 3 lực đập (`Light/Medium/Strong`) vào 1 nút ngón cái mà không bị cướp cò khi đổi chế độ, đi kèm khả năng tự kéo/phóng nút `55%..260%`.
7. **`KEEP-07` — Mô hình cộng điểm nháp (`Pending Preview + Confirm/Reset`) ở `PlayerUpgrade`:** Phòng chống lỗi tiêu nhầm tài nguyên rất chuẩn mực.
8. **`KEEP-08` — Thuật toán bù tai thỏ đối xứng `MetaSafeAreaFitter` & `MetaAdaptiveCanvasScaler` trên 7 scene Meta:** Nền tảng toán học co giãn tốt, chỉ cần mở rộng áp dụng nốt sang 2 Canvas còn thiếu ở nhóm Sân đấu/Tutorial (`UI-019`).

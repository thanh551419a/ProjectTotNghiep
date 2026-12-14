# THE SPIKE CROSS REMASTERED — BÁO CÁO KIỂM ĐỊNH CHẤT LƯỢNG UI/UX CUỐI CÙNG TRƯỚC PHÁT HÀNH (`UI_UX_AUDIT_REPORT.md`)

**Dự án:** The Spike Cross Remastered (`Unity 6000.5.8f1` URP · Nền tảng mục tiêu: **PC & Android**)  
**Vai trò kiểm định:** Senior Game UI/UX Designer · Art Director · Unity UI Engineer · Game UI/UX QA Specialist  
**Chế độ thực thi:** **`AUDIT-ONLY`** *(100% chỉ kiểm định độc lập — không chỉnh sửa mã nguồn, scene, prefab, material, layout hay logic simulation/gameplay)*  
**Tài liệu bàn giao đi kèm:**
- Bảng điểm chi tiết 100 điểm theo 10 tiêu chí cho từng scene: `UI_UX_SCENE_SCORES.md`
- Backlog kỹ thuật ưu tiên `P0–P3` & danh sách Quick Wins: `UI_UX_IMPROVEMENT_BACKLOG.md`
- Thư mục bằng chứng ảnh chụp `Play Mode` thực tế (`39` ảnh theo 12 scene): `Evidence/`

---

## 1. Kiểm Kê Đầy Đủ Toàn Bộ Scene Trong Dự Án (*Complete Scene Inventory*)

Thông qua truy vấn trực tiếp tài nguyên dự án và `EditorBuildSettings` qua `Unity MCP`, toàn bộ dự án có **`18` tệp `.unity`**, được phân loại chính xác thành **`12` Scene hướng tới người chơi (*Player-Facing Build Scenes*)** và **`6` Scene kỹ thuật / bản sao khôi phục không hướng tới người chơi**:

### 1.1 Danh sách 12 Scene Người Chơi (Đã kiểm định 100% trong `Play Mode`)
| Thứ tự | Build Index | Tên Scene | Đường dẫn Asset | Nhóm chức năng |
|---:|---:|---|---|---|
| 01 | `0` | **`MainMenu`** | `Assets/Scenes/MainMenu.unity` | Sảnh chính, sân khấu nhân vật, lối vào PvE/PvP, Cài đặt, Thoát game |
| 02 | `1` | **`PvECampaign`** | `Assets/Scenes/PvECampaign.unity` | Chiến dịch 10 ải, hồ sơ Boss, điều kiện 3 sao & phần thưởng |
| 03 | `2` | **`PvPArena`** | `Assets/Scenes/PvPArena.unity` | Đấu trường đối kháng 1v1, so sánh chỉ số H2H, đặt cược Kim cương (`3/10/25`) |
| 04 | `3` | **`ShopScouting`** | `Assets/Scenes/ShopScouting.unity` | Chiêu mộ vận động viên Gacha (`1×` / `10×`), bảng xác suất `Odds`, danh sách `Pool (18)` |
| 05 | `4` | **`PlayerManagement`** | `Assets/Scenes/PlayerManagement.unity` | Quản lý đội hình 18 vận động viên, lọc vị trí `ALL/WS/MB/SE`, trang bị ra sân |
| 06 | `5` | **`PlayerUpgrade`** | `Assets/Scenes/PlayerUpgrade.unity` | Huấn luyện cộng điểm `ATK/DEF/SPD/JMP` theo bước nháp & Đột phá trần cấp độ |
| 07 | `6` | **`InventoryVault`** | `Assets/Scenes/InventoryVault.unity` | Kho đá đột phá 8 bậc (`D..S`) & Bàn ghép đá *Stone Alchemy* (`FUSE 1×` / `FUSE MAX`) |
| 08 | `8` | **`GameplayStage`** | `Assets/Scenes/GameplayStage.unity` | Sân thi đấu chính thức dùng chung cho PvE & PvP, HUD điều khiển, Pause, Tổng kết trận |
| 09 | `7` | **`New Scene`** | `Assets/Resources/New Scene.unity` | Sân đấu Giao hữu / Sandbox thử nghiệm trực tiếp (`YOU vs CPU` + `IN-RAM STATS EDITOR`) |
| 10 | `9` | **`TutorialStage1`** | `Assets/Scenes/TutorialStage1.unity` | Hướng dẫn tân thủ Bài 1: Di chuyển vào vị trí & Đỡ bóng cơ bản (`Bump`) |
| 11 | `10` | **`TutorialStage2`** | `Assets/Scenes/TutorialStage2.unity` | Hướng dẫn tân thủ Bài 2: Giữ-kéo đổi chế độ đập bóng (`Spike Light / Mode Switcher`) |
| 12 | `11` | **`TutorialStage3`** | `Assets/Scenes/TutorialStage3.unity` | Hướng dẫn tân thủ Bài 3: Nhảy đập bóng trên lưới & Giao bóng tấn công |

### 1.2 Danh sách 6 Scene Không Hướng Tới Người Chơi (Đã xác minh & loại trừ khỏi thang chấm điểm)
- `Assets/Scenes/SampleScene.unity` *(Scene mặc định trống khi tạo project Unity, không bật trong Build Settings)*
- `Assets/Settings/Scenes/URP2DSceneTemplate.unity` *(Template nội bộ của gói URP 2D)*
- `Assets/_Recovery/0.unity`, `0 (1).unity`, `0 (2).unity`, `0 (3).unity` *(Bản lưu khôi phục tự động tạm thời của Unity Editor)*

---

## 2. Phương Pháp Luận Đánh Giá (*Evaluation Methodology*)

Cuộc kiểm định kết hợp **3 tầng bằng chứng độc lập** để tránh thiên kiến đánh giá chỉ qua ảnh tĩnh hoặc chỉ đọc code:

1. **Tương tác thời gian thực trong `Play Mode` qua `Unity MCP` (`mcp-for-unity-server v3.4.15`):**
   - Duyệt trực tiếp qua tất cả `12/12` scene người chơi, kích hoạt các hộp thoại con (`SettingsModal` ở cả Tiếng Anh `EN` và Tiếng Việt `VI`, `ExitConfirmModal`, `BossDetailsModal`, trạng thái ải bị khóa, `OddsModal`, `PoolModal`, quay Gacha `1×` và `10×`, cộng điểm nháp `+10` & `BreakthroughModal`, lọc & ghép đá `InventoryVault`, tạm dừng trận đấu `PAUSED`, chế độ chỉnh nút `⚙ CUSTOM UI`, `⚡ RAM STATS`, xác nhận bỏ cuộc `PvPForfeitConfirm`, tổng kết `PvEVictory`, `PvEDefeat`, `PvPSettlement`, và các pha Thoại / Spotlight / Thực hành của `TutorialStage1..3`).
   - Sao lưu toàn bộ dữ liệu người chơi tại `AppData/LocalLow/SpikeCrossStudio/The Spike Cross/` trước khi thao tác và khôi phục nguyên vẹn 100% sau khi kết thúc `Play Mode`.
2. **Đo đạc kỹ thuật định lượng trên cây UI sống (*Live Runtime UI Telemetry Probe*):**
   - Thực thi trình dò C# chỉ đọc ngay trong RAM để đo từng `Canvas`, `CanvasScaler`, `MetaSafeAreaFitter`, `EventSystem`, `Navigation.Mode`, họ font (`CrispUiText` vs `UnityEngine.UI.Text` vs `TMP`), kích thước hộp `RectTransform`, tỷ lệ độ tương phản màu chữ/nền theo công thức độ chói tương đối **WCAG 2.1**, kích thước vùng chạm cảm ứng và **diện tích chồng lấn pixel thực tế giữa các nút tương tác**.
3. **Đối chiếu chuẩn mực thiết kế quốc tế trong bối cảnh game thể thao đối kháng tối giản:**
   - **Tương tác & Khả năng sử dụng:** *ISO 9241-110:2020* (Tính tự mô tả, Khả năng kiểm soát, Phù hợp tác vụ, Chống lỗi) và *10 Nguyên lý Usability của Jakob Nielsen*.
   - **Thiết kế thị giác:** *Nguyên lý Gestalt* (Tách nền Figure-Ground, Gần gũi Proximity, Đồng dạng Similarity), Phân cấp thị giác, Cân bằng – Tỷ lệ, Khoảng trắng, Lý thuyết màu sắc và Phân cấp chữ.
   - **Tiếp cận chuyên biệt cho Game:** Tham chiếu *Xbox Accessibility Guidelines (XAG 101, 102, 104, 107)* và *Game Accessibility Guidelines* (phù hợp với một tựa game thể thao stickman tối giản trên PC & Android; không áp đặt thẩm mỹ dashboard doanh nghiệp và không tuyên bố chứng nhận hợp chuẩn pháp lý).

---

## 3. Tổng Hợp Điểm Số Từng Scene & Bảng Tóm Tắt Bắt Buộc (*Scene-by-Scene Scores*)

Điểm trung bình toàn sản phẩm qua 12 scene đạt **`73.2 / 100`** (Nhóm 7 scene Meta đạt trung bình **`76.4 / 100`**; Nhóm 5 scene Sân đấu & Tutorial đạt trung bình **`68.6 / 100`**).

| Scene | Score | Visual Quality | Usability | Main Problems | Recommended Changes | Priority |
|---|---:|---|---|---|---|---|
| **`MainMenu`** | **78/100** | Cao (*Night Ticket* rất có gu, trừ lỗi cắt chữ `VI` & méo slider) | Khá (vào trận nhanh; thiếu nhãn 4 icon đỉnh & tắt phím PC) | 1) Cắt chữ CTA Tiếng Việt: `"▶ CHIẾN D"`, `"ĐẤU TI"` (`UI-003`)<br>2) `SubMeta` tràn đè mũi tên `›` (`UI-008`)<br>3) `SettingsModal` trộn 3 kiểu UI, méo tay kéo slider, sót chữ `EN` khi chọn `VI` (`UI-012..014`) | Nới hộp chữ CTA theo chiều rộng nút + bật `bestFit`; khóa biên `SubMeta`; chuẩn hóa 3 hàng `SettingsModal` về `CrispUiText` `26px`; khóa vuông `Handle` `28x28`; dịch đủ `VI`. | **P1 · MUST FIX** |
| **`PvECampaign`** | **81/100** | Tốt (bố cục 2 cột sạch; ô chân dung Boss bị phủ màn màu đục) | Tốt (tiến trình 10 ải, sao & điều kiện mở khóa rất rõ) | 1) `oppSquareBorder` dùng sprite đặc phủ màu đục lên hình Boss (`UI-004`)<br>2) Màu hạng `A`/`C` mâu thuẫn với màn Đội hình (`UI-004`)<br>3) Tắt điều hướng phím lên/xuống (`UI-010`) | Đổi `oppSquareBorder` sang sprite khung rỗng 9-slice `2px`; đồng bộ bảng màu Hạng toàn cục; bật điều hướng phím dọc danh sách ải. | **P1 · MUST FIX** |
| **`PvPArena`** | **76/100** | Khá – Tốt (không khí đối đầu xanh–đỏ mạnh mẽ) | Trung bình – Khá (ép bấm xúc xắc ngẫu nhiên để đổi đối thủ) | 1) `P2Meta` tràn sang trái đè trực tiếp lên nút xúc xắc `Btn_RollRivalDice` (`UI-008`)<br>2) Thiếu nút `< / >` chọn 6 đối thủ thủ công (`UI-009`)<br>3) Thanh H2H lộ mẩu thừa sau nhãn giữa (`UI-023`) | Khóa biên trái `P2Meta` cách nút xúc xắc `16px`; thêm cặp nút `< / >` duyệt đối thủ & đổi nền tối cho nút xúc xắc; tách đôi thanh kéo co H2H từ mép nhãn. | **P1 · MUST FIX** |
| **`ShopScouting`** | **70/100** | Trung bình (banner chính đẹp nhưng màn mở thẻ `10×` & `Pool` bị hỏng nền thẻ) | Khá (minh bạch `Odds %`, `Pool (18)`, có `PULL AGAIN`) | 1) Sprite `Border` đặc ruột tô xanh/vàng bệt cả mặt thẻ làm tương phản chữ rơi xuống **`1.42:1 – 1.97:1`** (`UI-004`)<br>2) Cùng thẻ `H. REN` mang huy hiệu `[A]` đồng đỏ nhưng nền xanh lá (`UI-004`)<br>3) Số kim cương in thô `"998529"` (`UI-016`) | Thay sprite `Border` của `tenPullCards`/`poolCards` sang khung viền rỗng `2px` trên nền tối `#14171F`; hợp nhất bảng màu Hạng; định dạng số dư `"N0"`. | **P1 · MUST FIX** |
| **`PlayerManagement`** | **72/100** | Trung bình (14/18 thẻ giống hệt hình đầu đen, thiếu huy hiệu) | Trung bình (phải bấm mò từng thẻ để biết Hạng và `OVR`) | 1) Toàn bộ 18 thẻ lưới thiếu Hạng (`S..D-`), Cấp độ và `OVR` (`UI-006`)<br>2) Màu vòng hạng `A` (Xanh lá) / `C` (Trắng) ngược với Kho đá (`UI-004`)<br>3) `ScrollRect` thiếu `Scrollbar`, số áo `#00` (`UI-006`, `UI-025`) | Bật huy hiệu Hạng + nhãn `OVR` + vị trí trên mỗi thẻ lưới; thêm `Scrollbar` dọc & bộ sắp xếp `OVR`; đồng bộ bảng màu Hạng. | **P1 · MUST FIX** |
| **`PlayerUpgrade`** | **80/100** | Tốt (thanh cộng điểm nháp màu vàng trực quan, sạch sẽ) | Khá – Tốt (cơ chế cộng nháp + `CONFIRM/RESET` chống bấm nhầm tốt) | 1) Vẽ lặp 2 vòng Pool `0/110` (`bioPoolRing` đứng yên khi `headerPoolRing` nhảy lên `40/110`) trong khi bỏ trống `OVR` (`UI-017`)<br>2) Nút góc trái ghi cứng `"← HOME"` dù lùi về `PLAYERS` (`UI-015`) | Bỏ vòng `bioPoolRing` trùng ở thẻ trái, thay bằng Huy hiệu Hạng & `OVR` dự kiến (`142 → 152`); đổi nhãn nút lùi thành `"← BACK"` / `"← QUAY LẠI"`. | **P2 · SHOULD FIX** |
| **`InventoryVault`** | **78/100** | Tốt (thẻ đá nền tối viền mảnh đúng chuẩn, bố cục thoáng) | Khá (có lọc `CRAFTABLE` và `FUSE MAX` tiện lợi) | 1) Mở màn hình mặc định chọn đá `S` kèm sơ đồ giả `"3× S -> 100% -> MAX S"` mâu thuẫn với nút khóa `MAX TIER` (`UI-018`)<br>2) Lộ tiền tố cứng `[WS - D]` & lệch màu hạng với màn Đội hình (`UI-004`, `UI-018`) | Mặc định chọn bậc đá thấp nhất có `>= 3` viên; ẩn công thức `3×` khi xem đá `S`; bỏ tiền tố `[WS - ]` trên đá đột phá dùng chung. | **P2 · SHOULD FIX** |
| **`GameplayStage`** | **69/100** | Khá (sân đấu & VFX bóng rất đẹp, bị trừ bởi khung dây hitbox xanh & nút dev) | Yếu ở Menu Pause (`P0` mất nút Resume & lộ nút cheat RAM); Tốt ở điều khiển bóng | 1) **`P0`:** Hàng `SPIKE ASSIST` & `LANGUAGE` đè kín nút `"▶ RESUME"` (`351x24px`) trong `PauseCard` (`UI-001`)<br>2) **`P0`:** Lộ nút cheat `⚡ RAM STATS` trong trận PvE/PvP (`UI-002`)<br>3) Dính liền mép 2 nút đáy (`0px` gap) ở `PvEDefeat` & `PvPSettlement`, chữ sát mép ở `ForfeitConfirm` (`UI-007`)<br>4) Lộ `DebugHitboxRect` xanh cyan (`UI-011`) | Đồng bộ neo đỉnh `anchorY=1` cho các hàng trong `PauseCard`; khóa `⚡ RAM STATS` khỏi bản người chơi; chia đều 3 nút đáy `258x70` cách nhau `22px`; tắt `showDebugHitboxRect`; bọc `MetaSafeAreaFitter` cho `Canvas` nút bấm. | **P0 · MUST FIX** |
| **`New Scene`** | **69/100** | Khá (giống `GameplayStage`, kèm panel chỉnh RAM kiểu công cụ nội bộ) | Trung bình (dính chung lỗi che nút `"▶ RESUME"` ở `PauseCard`) | 1) Dính lỗi `PauseCard` che nút `"▶ RESUME"` (`UI-001`)<br>2) Chữ trắng trên nút xanh `"PLAYER (ID 0)"` trong panel RAM chỉ đạt **`2.02:1`** (`UI-002`)<br>3) Trùng lặp 95% scene với `GameplayStage` trong Build Settings (`UI-020`) | Sửa `SpikeGameplayHudPresenter` dùng chung; đổi chữ active trên nền xanh sang `#151615`; bỏ tick `New Scene` khỏi Build Settings thương mại (hoặc tách thành chế độ Tập luyện rõ ràng). | **P0 · MUST FIX** |
| **`TutorialStage1`** | **68/100** | Trung bình – Khá (vòng vàng & bóng ma đẹp; rối ở pha thoại mở đầu & lộ 2 khung hitbox) | Trung bình (nút `Continue ▸` đè thẳng lên nút `JUMP` / `BUMP`) | 1) `BottomDialogueBox` cắt ngang nút `SPIKE M` & nút `Continue ▸` đè hitbox nút `JUMP` (`94x36px`) (`UI-005`)<br>2) Dính lỗi `PauseCard` (`UI-001`), lộ `⚡ RAM STATS` (`UI-002`) & 2 khung hitbox xanh/đỏ (`UI-011`)<br>3) Chưa dịch Tiếng Việt (`UI-014`) | Dời hộp thoại Huấn luyện viên lên nửa trên sân (`y = -118px` dưới bảng điểm) & làm mờ nút dưới khi thoại; tắt `DebugHitboxRect`; dịch đủ kịch bản Tiếng Việt. | **P0/P1 · MUST FIX** |
| **`TutorialStage2`** | **68/100** | Trung bình – Khá (tương tự Bài 1) | Trung bình (thiếu mũi tên chỉ hướng vuốt khi dạy giữ-kéo nút `SPIKE`) | 1) Đè hộp thoại lên cụm nút điều khiển & chồng hitbox `Continue ▸` lên `JUMP` (`UI-005`)<br>2) Dính lỗi `PauseCard` (`UI-001`), lộ `⚡ RAM STATS` (`UI-002`), lộ hitbox (`UI-011`)<br>3) Thiếu sơ đồ hướng kéo `L / M / S` & chưa dịch `VI` (`UI-014`, `UI-021`) | Dời hộp thoại lên trên; thêm hình cung gợi ý hướng kéo `Light / Medium / Strong` cạnh `SPIKE M`; tăng cỡ nút `Skip ▸` lên `176x54`; bổ sung Tiếng Việt. | **P0/P1 · MUST FIX** |
| **`TutorialStage3`** | **69/100** | Khá (quỹ đạo giao bóng 48 chấm & cú đập slow-mo đẹp; trừ lỗi đè thoại & hitbox) | Trung bình (quy tắc khóa đập `< 80%` độ cao nhảy chưa có tín hiệu thị giác cho tân thủ) | 1) Đè hộp thoại lên cụm nút điều khiển (`UI-005`)<br>2) Dính lỗi `PauseCard` (`UI-001`), lộ `⚡ RAM STATS` (`UI-002`), lộ hitbox (`UI-011`)<br>3) Thiếu tín hiệu nháy đỉnh nhảy `80%` & chưa dịch `VI` (`UI-014`, `UI-021`) | Dời hộp thoại lên trên; thêm hiệu ứng nháy viền nút `SPIKE` khi đạt ngưỡng nhảy `>= 80%`; tắt `DebugHitboxRect` & bổ sung Tiếng Việt. | **P0/P1 · MUST FIX** |

*(Chi tiết chấm điểm từng hạng mục `/15`, `/10`, `/5` của cả 12 scene xem tại `UI_UX_SCENE_SCORES.md`).*

---

## 4. Danh Mục Ảnh Chụp Màn Hình & Bằng Chứng Thực Tế (*Screenshots & Supporting Evidence*)

Toàn bộ **`39` ảnh chụp màn hình thực tế từ Game View trong `Play Mode`** đã được tổ chức ngăn nắp theo đúng từng scene bên trong thư mục `Evidence/`:

- **`Evidence/01_MainMenu/` (`5` ảnh):**
  - `01_MainMenu_Default.png` — Giao diện chính Tiếng Anh (`SubMeta` chạm mũi tên `›`).
  - `02_MainMenu_SettingsModal_EN.png` — Hộp thoại Cài đặt `EN` (3 kiểu hàng khác nhau, tay kéo slider méo bầu dục, `RESET SAVE` tương phản thấp `3.75:1`).
  - `03_MainMenu_SettingsModal_VI.png` — Hộp thoại Cài đặt `VI` (tiêu đề `"SETTINGS"`, `"INPUT"`, `"ON"` chưa được dịch).
  - `04_MainMenu_Default_VI.png` — **Bằng chứng lỗi `P1`:** nút chính bị cắt thành `"ĐẤU TI"` và `"▶ CHIẾN D"`.
  - `05_MainMenu_ExitConfirmModal.png` — Hộp thoại `"EXIT GAME?"` giữ nguyên tiếng Anh khi đang ở chế độ Tiếng Việt.
- **`Evidence/02_PvECampaign/` (`3` ảnh):**
  - `01_PvECampaign_Default_EN.png` — Bố cục danh sách 10 ải & hồ sơ Boss (lớp phủ màu đục trên `oppSquareBorder`).
  - `02_PvECampaign_BossDetailsModal.png` — Hộp thoại chi tiết chỉ số và phần thưởng Boss.
  - `03_PvECampaign_LockedStageDossier.png` — Trạng thái xem trước ải khóa `"CLEAR STAGE 08 FIRST"` + nút `LOCKED`.
- **`Evidence/03_PvPArena/` (`1` ảnh):**
  - `01_PvPArena_Default_EN.png` — **Bằng chứng lỗi `P1`:** chữ `P2Meta` tràn đè lên nút xúc xắc trắng, thiếu nút `< / >` chọn đối thủ, glyph `◆` quá cỡ, thanh H2H lấp ló sau nhãn giữa.
- **`Evidence/04_ShopScouting/` (`5` ảnh):**
  - `01_ShopScouting_Default.png` — Sân khấu chiêu mộ chính (`1×` / `10×`).
  - `02_ShopScouting_OddsModal.png` — Bảng công khai tỷ lệ rơi từng bậc hạng.
  - `03_ShopScouting_PoolModal.png` — **Bằng chứng lỗi `P1`:** thẻ đang chọn phủ vàng đặc làm chữ xanh `"WS #01 · OWNED"` tụt tương phản còn `~1.42:1`.
  - `04_ShopScouting_SingleReveal.png` — Kết quả quay `1×` (lộ tiền tố cứng `[WS - D]` trên đá quy đổi trùng).
  - `05_ShopScouting_TenReveal_5x2.png` — **Bằng chứng lỗi `P1`:** thẻ `H. REN` phủ nền xanh bạc hà đặc (`1.97:1` với chữ trắng) ngay dưới huy hiệu `[A]` màu đồng đỏ; số kim cương in thô `"998529"`.
- **`Evidence/05_PlayerManagement/` (`2` ảnh):**
  - `01_PlayerManagement_TopGrid.png` — **Bằng chứng lỗi `P1`:** 18 thẻ thiếu hoàn toàn Hạng, Cấp độ, `OVR`; vòng hạng `A` màu xanh lá mâu thuẫn với Kho đá.
  - `02_PlayerManagement_ScrolledBottom.png` — Cuộn cuối danh sách (thiếu `Scrollbar`, lộ số áo `#00`).
- **`Evidence/06_PlayerUpgrade/` (`3` ảnh):**
  - `01_PlayerUpgrade_Default.png` — Hai vòng `0/110` lặp lại ở cả khung trái lẫn khung phải, mất nhãn `OVR`, nút góc trái ghi cứng `"← HOME"`.
  - `02_PlayerUpgrade_PendingStepsPreview.png` — Cộng nháp `+10`: thanh vàng đẹp mắt nhưng vòng trái đứng im `0/110` trong khi vòng phải báo `40/110`.
  - `03_PlayerUpgrade_BreakthroughModal.png` — Hộp thoại Đột phá trần cấp độ (lộ nhãn `[WS - S]`).
- **`Evidence/07_InventoryVault/` (`3` ảnh):**
  - `01_InventoryVault_AllStones.png` — Mở mặc định vào đá `S` kèm sơ đồ giả `"3× S -> 100% -> MAX S"` dưới nút khóa `MAX TIER`.
  - `02_InventoryVault_CraftableAndFuseReady.png` — Bộ lọc `CRAFTABLE` và trạng thái sẵn sàng ghép.
  - `03_InventoryVault_AfterFusionFeedback.png` — Thông báo kết quả sau khi thực hiện ghép đá (`[WS - C]`).
- **`Evidence/08_GameplayStage/` (`7` ảnh):**
  - `01_GameplayStage_ActiveHud_PvE.png` — HUD trận đấu PvE (lộ `⚙ CUSTOM UI`, `⚡ RAM STATS`, khung `DebugHitboxRect` xanh cyan, chấm giao bóng chạm chữ `'E'`).
  - `02_GameplayStage_PauseModal.png` — **Bằng chứng lỗi `P0`:** hàng `SPIKE ASSIST` & `LANGUAGE` đè kín mít nút `"▶ RESUME"`; tay kéo slider méo hình bầu dục.
  - `03_GameplayStage_CustomLayoutEditMode.png` — Chế độ kéo thả & phóng to/thu nhỏ nút `⚙ CUSTOM UI`.
  - `04_GameplayStage_PvEVictoryResult.png` — Bảng tổng kết Chiến thắng PvE.
  - `05_GameplayStage_PvPForfeitConfirm.png` — Hộp thoại xác nhận bỏ cuộc PvP (chữ `"FORFEIT & LEAVE"` chạm sát 2 mép nút đỏ, lặp câu `"Forfeit Match?"`).
  - `06_GameplayStage_PvPSettlementResult.png` — **Bằng chứng lỗi `P1`:** nút `"ARENA LOBBY"` và `"REMATCH (3 ◆)"` dính liền viền `0px`; số dư `"998532"` không dấu phẩy.
  - `07_GameplayStage_PvEDefeatResult.png` — **Bằng chứng lỗi `P1`:** nút `"UPGRADE"` và `"RETRY"` dính liền viền `0px`; khoảng trống đen lớn ở giữa thẻ.
- **`Evidence/09_NewScene/` (`2` ảnh):**
  - `01_NewScene_DefaultHud.png` — Giao diện sân Exhibition/Sandbox mặc định.
  - `02_NewScene_RamStatsEditorOpen.png` — **Bằng chứng lỗi `P0/P2`:** bảng `⚡ IN-RAM CHARACTER STATS EDITOR` chỉnh trực tiếp chỉ số lên `300`, chữ trắng trên nền xanh đạt tương phản thấp `2.02:1`.
- **`Evidence/10_TutorialStage1/` (`3` ảnh):** `01_TutorialStage1_IntroAndHud.png` (**lỗi `P1`** hộp thoại đè nút & cắt đôi `SPIKE M`), `02_TutorialStage1_SpotlightCountdown.png`, `03_TutorialStage1_ActiveDrill.png`.
- **`Evidence/11_TutorialStage2/` (`2` ảnh):** `01_TutorialStage2_IntroAndHud.png`, `02_TutorialStage2_ActiveDrill.png`.
- **`Evidence/12_TutorialStage3/` (`3` ảnh):** `01_TutorialStage3_IntroAndHud.png`, `02_TutorialStage3_SpotlightOverlay.png`, `03_TutorialStage3_ActiveDrill.png`.

---

## 5. Các Điểm Mạnh Thị Giác & Kỹ Thuật Hiện Hữu Cần Bảo Tồn (*Existing Visual Strengths — `KEEP AS IS`*)

Sản phẩm **đã sở hữu một nền tảng thẩm mỹ và kỹ thuật rất đáng giá**, hoàn toàn không cần và không nên thiết kế lại từ đầu:

1. **Bản sắc nghệ thuật *"Night Ticket"* khác biệt và chín muồi:** Sự kết hợp giữa nền than Obsidian (`#0E1014`), ánh đèn spotlight ấm trên mặt sân, bụi phấn dưới chân nhân vật, số áo khổ lớn in chìm và sắc Vàng thể thao tiết chế (`#F0B64C` / `#E5A93C`) tạo ra không khí bóng chuyền đỉnh cao ban đêm rất cuốn hút, biến sự đơn giản của nhân vật stickman thành lựa chọn phong cách chủ đích thay vì điểm yếu đồ họa.
2. **Giải pháp `CrispUiText` khử nhòe chữ xuất sắc ở độ phân giải gốc:** Dù dự án không dùng TextMeshPro (`0` TMP components), lớp kế thừa `CrispUiText` tự động nhân cỡ raster của font động `fini_font_semibold` theo `scaleFactor` thực tế của màn hình, căn tọa độ pixel nguyên và triệt tiêu in đậm giả, giúp chữ sắc nét vượt trội so với uGUI mặc định.
3. **Chất lượng Chuyển động & Phản hồi lực (*Motion & Game Feel*) vượt tầm:**
   - Ở Meta: Nút bấm `NightTicketButtonFX` có gờ đáy 3D, độ lún cơ học, gợn sóng chạm và viền sáng `PremiumButtonPerimeterGraphic`; chuyển cảnh lưỡi cắt chéo 13° `SpikeSceneSlideTransition` và hiệu ứng mở modal `175ms` rất gọn, khỏe, không rườm rà.
   - Ở Sân đấu: Sự phối hợp giữa simulation C++ `60 Hz` với Slow-motion `1/6`, Cinemachine Dual-VCam zoom `4.95m <-> 3.10m`, camera prep-zoom `0.80x` theo trạng thái `Ball.lastAct`, 3 vòng sóng xung kích mặt sàn, nghiêng sân `15%`, quỹ đạo giao bóng 48 chấm và âm thanh đa luồng 8 kênh mang lại cảm giác đập bóng cực kỳ đầm tay.
4. **Sáng tạo UX phù hợp điều khiển cảm ứng thể thao:** Cơ chế giữ-kéo (`>= 0.22s`) trên nút `DedicatedSpike` để chuyển giữa 3 lực đập (`Light / Medium / Strong`) mà không cướp cò phát đập, kết hợp trình chỉnh bố cục `⚙ CUSTOM UI` và mô hình cộng điểm nháp có nút `RESET` ở màn nâng cấp là những điểm sáng UX rất thực tế.

---

## 6. Tổng Hợp Các Vấn Đề UI/UX Đã Phát Hiện (*Identified UI/UX Issues*)

Để đảm bảo tính khách quan tuyệt đối, báo cáo tách bạch rõ **Lỗi khả năng sử dụng / khả năng đọc khách quan (*Objective Usability & Readability Defects*)** khỏi **Cơ hội tinh chỉnh thẩm mỹ chủ quan (*Subjective Aesthetic Polish*)**:

### 6.1 Nhóm Lỗi Khách Quan Bắt Buộc Xử Lý (`P0` & `P1` — Đo đạc được bằng va chạm pixel & tỷ lệ tương phản)
1. **[`P0` · `UI-001`] Liệt nút `"▶ RESUME"` trong menu `PAUSED` trên cả 5 scene sân đấu:** Hai hàng runtime `Row_SpikeAssist` và `Row_Language` (`anchorY=0.5`) chồng trực tiếp lên `Btn_Resume` (`anchorY=1.0`) với diện tích va chạm `351x24px`, che kín chữ và chặn thao tác bấm Tiếp tục trận đấu.
2. **[`P0` · `UI-002`] Lộ công cụ gian lận `⚡ RAM STATS` trong các chế độ chơi chính thức:** Nút mở bảng chỉnh trực tiếp chỉ số C++ RAM lên `300` xuất hiện công khai ngay góc trên trái ở cả Chiến dịch PvE, Đấu trường PvP và Tutorial.
3. **[`P1` · `UI-003`] Cắt mất chữ trên 2 nút vào chơi chính ở `MainMenu` bản Tiếng Việt:** Hộp chữ con quá hẹp (`172px` trên nút rộng `456px` và `106px` trên nút rộng `284px`, tắt `bestFit`) cắt `"▶ CHIẾN DỊCH"` thành `"▶ CHIẾN D"` và `"ĐẤU TRƯỜNG"` thành `"ĐẤU TI"`.
4. **[`P1` · `UI-004`] Lỗi sprite `Border` đặc ruột & Xung đột 2 bảng màu Độ hiếm toàn cục:** Thẻ mở Gacha `10×` và `PoolModal` dùng sprite đặc cho thành phần `Border`, phủ màu xanh/vàng bệt lên mặt thẻ làm tương phản chữ rơi xuống **`1.42:1 – 1.97:1`**; đồng thời hạng `A` và `C` đổi màu ngược nhau giữa `PlayerManagement` (Xanh lá = `A`) và `InventoryVault`/`PvECampaign` (Xanh lá = `C`, Đồng đỏ = `A`).
5. **[`P1` · `UI-005`] Đè hộp thoại Huấn luyện viên lên nút gameplay trong 3 màn Tutorial:** `BottomDialogueBox` cắt ngang nút `SPIKE M` và nút `"Continue ▸"` chồng hitbox trực tiếp lên nút `JUMP` (`94x36px`) và `BUMP` (`28x36px`).
6. **[`P1` · `UI-006`] Mù thông tin trên lưới thẻ `PlayerManagement`:** 18 thẻ cầu thủ không hiển thị Hạng, Cấp độ hay `OVR`, buộc người chơi phải bấm dò từng thẻ một.
7. **[`P1` · `UI-007`, `UI-008`, `UI-009`] Va chạm mép nút, tràn chữ & thiếu điều khiển chọn đối thủ:** Hai nút đáy dính liền `0px` ở `PvEDefeat` & `PvPSettlement`; chữ chạm sát mép nút đỏ `PvPForfeitConfirm`; `SubMeta` đè mũi tên `›` ở `MainMenu`; `P2Meta` đè nút xúc xắc và thiếu nút `< / >` chọn đối thủ ở `PvPArena`.
8. **[`P1` · `UI-010`] Khóa điều hướng bàn phím/tay cầm trên PC:** Toàn bộ `Button` đặt `Navigation.Mode.None`, ngăn người chơi PC dùng phím mũi tên / `Enter` để điều hướng menu và bảng kết quả.

### 6.2 Nhóm Bất Nhất Kỹ Thuật & Bản Địa Hóa (`P2`)
- Lộ khung dây `DebugHitboxRect` xanh cyan/đỏ cam quanh nhân vật trong trận chính thức (`UI-011`).
- `SettingsModal` trộn 3 kiểu thiết kế hàng khác nhau + chữ đỏ `RESET SAVE` đạt tương phản thấp `3.75:1` (`UI-012`); tay kéo `Slider` âm lượng bị kéo méo hình bầu dục (`UI-013`).
- Chưa dịch Tiếng Việt cho tiêu đề `"SETTINGS"`, `"INPUT"`, hộp thoại `"EXIT GAME?"` và toàn bộ 3 màn Tutorial (`UI-014`).
- 4 icon điều hướng trung tâm `TopHudBar` thiếu nhãn chữ, nút lùi ghi cứng `"← HOME"` sai ngữ cảnh (`UI-015`).
- Định dạng tiền tệ thiếu đồng bộ (`995.1K` vs `998,540` vs `998529`) và cắt ngang tên đối thủ `12` ký tự không có `"…"` (`UI-016`).
- Vòng `bioPoolRing` lặp lại và đứng đơ khi cộng nháp ở `PlayerUpgrade` (`UI-017`); `InventoryVault` mở mặc định vào đá `S` với công thức giả và tiền tố cứng `[WS - *]` (`UI-018`).
- Trộn 2 họ font (`LegacyRuntime` vs `fini_font_semibold`) và thiếu `MetaSafeAreaFitter` trên `Canvas` nút bấm & `TutorialOverlayCanvas` (`UI-019`); trùng lặp 2 scene sân đấu trong Build Settings (`UI-020`); nút `Skip ▸` nhỏ và thiếu mũi tên hướng kéo / tín hiệu đỉnh nhảy `80%` ở Tutorial (`UI-021`).

### 6.3 Nhóm Tinh Chỉnh Thẩm Mỹ Chủ Quan / Nhẹ (`P3 · OPTIONAL`)
- Thu nhỏ glyph kim cương Unicode `◆` bằng `<size=72%>` (`UI-022`), tách thanh kéo co H2H khỏi lưng hộp nhãn giữa ở `PvPArena` (`UI-023`), thu gọn khoảng đen rỗng hoặc thêm mẹo chiến thuật trên `DefeatCard` (`UI-024`), đổi số áo `#00` của `K. SHINJI` sang `#18` (`UI-025`), và kẻ viền phối cảnh cho vùng đón bóng trên sàn Tutorial (`UI-026`).

---

## 7. Kiểm Định Tính Nhất Quán Liên Scene (*Cross-Scene Consistency Audit*)

Đánh giá tổng thể 12 scene như một sản phẩm hoàn chỉnh qua **12 chiều nhất quán bắt buộc**:

| Chiều đánh giá | Mức độ nhất quán | Phân tích đối chiếu xuyên suốt 12 Scene |
|---|---|---|
| **1. Bảng màu (*Color Palette*)** | **Trung bình (Có xung đột nghiêm trọng ở màu Hạng)** | Nền chủ đạo Obsidian `#0E1014` và màu nhấn CTA Vàng `#F0B64C` rất thống nhất. Tuy nhiên **bảng màu ngữ nghĩa theo Hạng (`Rarity`) bị chia làm 2 hệ đối đầu nhau**: `PlayerManagement` & nền thẻ `ShopScouting` dùng Xanh lá cho hạng `A`, Trắng cho `C`; trong khi `InventoryVault`, `PvECampaign` và huy hiệu góc thẻ `ShopScouting` lại dùng Đồng đỏ cho hạng `A`, Xanh ngọc cho `C`. |
| **2. Typography** | **Khá ở Meta · Lệch ở Sân đấu & Modal** | 7 scene Meta dùng đồng bộ `CrispUiText` + `fini_font_semibold`. Ngược lại, các hàng chèn runtime trong `SettingsModal`/`PauseCard` dùng `Text` thường `FontStyle.Bold` (*faux-bold*), và toàn bộ nút hành động trên sân đấu (`Canvas`) lại dùng font mặc định `LegacyRuntime.ttf`. |
| **3. Diện mạo Nút bấm (*Button Appearance*)** | **Khá – Tốt** | Nút CTA chính/phụ ở Meta và modal kết quả tuân thủ tốt phong cách hình chữ nhật sắc cạnh có gờ đáy 3D. Ngoại lệ lạc tông gồm: nút xúc xắc trắng tinh ở `PvPArena`, các nút hộp xám phẳng chèn runtime ở `SettingsModal`/`PauseCard`, và cụm thanh công cụ dev góc trái sân đấu. |
| **4. Diện mạo Bảng khung (*Panel Appearance*)** | **Tốt** | Các thẻ hồ sơ, khung nâng cấp và hộp thoại modal (`96%` alpha nền tối + đường viền mảnh `Hairline` hoặc Vàng/Đỏ theo ngữ cảnh) giữ ngôn ngữ hình học đồng nhất từ đầu tới cuối. |
| **5. Hệ thống Icon (*Iconography*)** | **Trung bình – Khá** | Icon tài nguyên trên `TopHudBar` và hình vẽ động tác bóng chuyền trên 5 nút tròn sân đấu rõ nét, hợp phong cách. Điểm lệch là việc dùng ký tự chữ Unicode `◆` phình to trên nút CTA thay vì sprite `fini_icon_diamond`, và 4 icon trên dock đỉnh quá trừu tượng khi đứng một mình không kèm nhãn chữ. |
| **6. Kiểu Đường viền (*Border Styles*)** | **Bất nhất kỹ thuật cục bộ** | Đa số thẻ dùng viền mảnh `1–2px` sắc sảo (`InventoryVault`, `MainMenu`), nhưng `ShopScouting` (`tenPullCards`, `poolCards`, `featuredThumbs`) và `PvECampaign` (`oppSquareBorder`) lại trỏ nhầm thành phần `Border` vào sprite đặc ruột gây phủ bệt màu lên toàn bộ thẻ. |
| **7. Khoảng cách & Căn lề (*Spacing*)** | **Khá ở lưới chính · Lỗi ở các thẻ neo tay** | Các lưới thẻ (`PvECampaign`, `InventoryVault`, `PlayerUpgrade`) chia nhịp khoảng cách tốt (`12–24px`). Các lỗi dính mép `0px` hoặc đè chữ đều xuất phát từ những chỗ tính toán `anchoredPosition` / `sizeDelta` thủ công không co giãn theo nội dung (`PauseCard`, `DefeatCard`, `SettlementCard`, `HeroPill`, `P2Meta`). |
| **8. Mô thức Điều hướng (*Navigation Patterns*)** | **Trung bình** | Thanh `TopHudBar` cố định trên 7 scene Meta giúp chuyển trang nhanh, nhưng nút góc trái luôn ghi cứng `"← HOME"` bất kể hàm `GoBack()` đưa về đâu; toàn bộ 12 scene tắt điều hướng bàn phím/tay cầm, và chia đôi 2 loại Input Module (`StandaloneInputModule` ở Meta vs `InputSystemUIInputModule` ở Sân đấu). |
| **9. Trạng thái Chọn & Khóa (*Selected / Disabled*)** | **Tốt** | Trạng thái Selected (khung sáng vàng trên hàng ải, chip mức cược, thẻ cầu thủ) và Disabled (hạ độ đục + đổi nhãn `LOCKED` / `MAX TIER`) nhất quán, dễ nhận biết; ngoại trừ thẻ đang chọn trong `PoolModal` bị tô đặc vàng làm chìm chữ xanh bên trong. |
| **10. Phong cách Hoạt ảnh (*Animation Styles*)** | **Rất tốt** | Toàn bộ chuyển cảnh (`SpikeSceneSlideTransition`), đóng/mở hộp thoại (`MetaModalEntranceAnimator` `175ms`/`120ms`) và nhấn nút đều dùng hàm nội suy nhanh, dứt khoát, không tạo rác bộ nhớ (`zero-GC`), hoàn toàn ăn khớp nhịp độ game thể thao. |
| **11. Mật độ Thị giác (*Visual Density*)** | **Tốt (trừ pha thoại Tutorial)** | Tỷ lệ thông tin / khoảng thở ở `MainMenu`, `PvECampaign`, `PlayerUpgrade` và `InventoryVault` rất cân bằng. Riêng pha mở đầu của `TutorialStage1..3` bị quá tải mật độ ở 1/3 đáy màn hình do chồng lớp hộp thoại lên cụm nút điều khiển. |
| **12. Định hướng Nghệ thuật Tổng thể (*Overall Art Direction*)** | **Có bản sắc rõ rệt & Nhất quán cốt lõi** | **Kết luận quan trọng:** Trò chơi **ĐÃ CÓ** một bản sắc thị giác thống nhất, dễ nhận diện và phù hợp tuyệt đối với dòng game thể thao stickman cạnh tranh. Các bất nhất hiện tại là **lỗi hoàn thiện kỹ thuật cục bộ**, hoàn toàn **KHÔNG** cần đập bỏ để xây hệ thống thiết kế mới. |

---

## 8. Tổng Hợp Khuyến Nghị Cải Tiến Cụ Thể (*Specific Improvement Recommendations*)

Mọi khuyến nghị đều tuân thủ nguyên tắc **can thiệp tối thiểu – hiệu quả tối đa trên đúng layout hiện hữu**:

1. **Sửa hệ tọa độ dọc của `PauseCard` (`SpikeGameplayHudPresenter.cs` — `UI-001`):** Đổi `Row_SpikeAssist` và `Row_Language` sang neo đỉnh `anc=(0,1)-(1,1)`, `pivot=(0.5,1)`, xếp tuần tự dưới `Slider_PauseSFX`, cộng thêm `+112px` chiều cao `PauseCard` và dịch toàn bộ khối 5 nút từ `Btn_Resume` xuống `-112px`.
2. **Đóng cổng các lớp Debug & Cheat khỏi bản người chơi (`UI-002`, `UI-011`, `UI-020`):** Ẩn `RamStatsToggleButton` / `RamStatsEditorPanel` và nút `⚙ CUSTOM UI` góc trái khỏi màn hình thi đấu sống (người chơi vẫn mở được `⚙ CUSTOM HUD` từ menu `PAUSED`); đặt `showDebugHitboxRect = false` trên thực thể cầu thủ; bỏ tick `New Scene.unity` khỏi danh sách scene build thương mại nếu đã dùng `GameplayStage.unity` làm sân chính.
3. **Chuẩn hóa 1 Bảng màu Hạng & 1 Sprite Khung viền Rỗng 9-slice (`SpikeMetaVisualFactory.cs` — `UI-004`):** Trỏ mọi hàm lấy màu độ hiếm về một bảng duy nhất (`S` Vàng `#F0B64C`, `A` Đỏ cam/Tím, `B` Xanh lam `#4EA3E8`, `C` Xanh ngọc `#52B788`, `D` Xám thép `#8C96A6`) và thay sprite đặc của các đối tượng `Border` trên thẻ Gacha/Pool/Boss bằng sprite khung rỗng `2px`, trả nền ruột thẻ về `#14171F`.
4. **Nới biên hộp chữ đa ngôn ngữ & căn lại khoảng hở 3 nút đáy (`UI-003`, `UI-007`, `UI-008`):** Neo giãn `PlayLabel` (`400px`) và `PvPTitle` (`244px`) kèm `resizeTextForBestFit` trên `MainMenu`; khóa `SubMeta.offsetMax.x = -52` và `P2Meta.offsetMin.x = 88`; đặt 3 nút đáy của mọi bảng Kết quả trận đấu về kích thước đồng nhất `258x70` cách nhau `22px`.
5. **Tách tầng Hộp thoại Tutorial & bổ sung Ký hiệu dẫn hướng tân thủ (`UI-005`, `UI-021`):** Đưa thẻ thoại Huấn luyện viên lên vùng sân phía trên (`anchoredPosition = (0, -118)` dưới bảng điểm) và hạ `CanvasGroup.alpha = 0.25` cho cụm nút dưới khi đang đọc thoại; thêm mũi tên chỉ hướng kéo `L/M/S` ở Bài 2, hiệu ứng nháy đỉnh nhảy `80%` ở Bài 3, lọc tia bấm hình tròn cho 5 nút đĩa và nâng nút `Skip ▸` lên `176x54`.
6. **Hoàn thiện Kiến trúc Thông tin Đội hình, Nâng cấp & Kho đá (`UI-006`, `UI-009`, `UI-015`, `UI-017`, `UI-018`):** Hiển thị Huy hiệu Hạng + `OVR` trên 18 thẻ `PlayerManagement` kèm `Scrollbar`; thêm nút `< / >` chọn đối thủ ở `PvPArena`; thay vòng `bioPoolRing` trùng lặp ở `PlayerUpgrade` bằng `OVR` dự kiến; mặc định chọn đá ghép được ở `InventoryVault` và bỏ tiền tố cứng `[WS - ]`; thêm nhãn phụ `13px` dưới 4 icon `TopHudBar` và đổi `"← HOME"` thành `"← BACK"` / `"← QUAY LẠI"`.
7. **Đồng bộ Kỹ thuật UI, Bản địa hóa `VI` & Điều hướng PC (`UI-010`, `UI-012..014`, `UI-016`, `UI-019`):** Chuẩn hóa 3 hàng trong `SettingsModal` về `CrispUiText` `26px`, khóa vuông `Handle` `28x28`, nâng màu chữ cảnh báo đỏ lên `#F06A5B` (`>= 5.3:1`), dịch 100% chuỗi `VI` còn sót ở Modal/Tutorial, bọc `MetaSafeAreaFitter` + font `fini_font_semibold` cho `Canvas` nút bấm, và mở `Navigation.Mode.Automatic` kèm focus mặc định cho bản PC.

*(Thông số kỹ thuật chi tiết từng mục xem tại `UI_UX_IMPROVEMENT_BACKLOG.md`).*

---

## 9. Lộ Trình Triển Khai Backlog Theo Giai Đoạn (*Prioritized Improvement Backlog*)

Để tối ưu tiến độ phát hành, `26` hạng mục trong `UI_UX_IMPROVEMENT_BACKLOG.md` được chia thành **3 đợt triển khai ngắn gọn**:

### Đợt 1 — Chặn Lỗi Phát Hành (`MUST FIX` — `P0` & `P1` Cốt Lõi · Ước tính `~3.5 – 4.5 giờ`)
- **`UI-001` (`P0`):** Sửa neo dọc `PauseCard` giải cứu nút `"▶ RESUME"`.
- **`UI-002` (`P0`) & `UI-011` (`P2`):** Khóa công cụ `⚡ RAM STATS` và tắt khung dây `DebugHitboxRect` trong bản người chơi.
- **`UI-003` (`P1`):** Sửa hộp chữ cắt cụt `"▶ CHIẾN D"` / `"ĐẤU TI"` trên `MainMenu` Tiếng Việt.
- **`UI-004` (`P1`):** Đổi sprite `Border` thẻ Gacha/Pool/Boss sang khung rỗng `2px` và hợp nhất bảng màu Hạng toàn cục.
- **`UI-005` (`P1`):** Dời hộp thoại Huấn luyện viên ở `TutorialStage1..3` lên nửa trên sân đấu.
- **`UI-006` (`P1`):** Bật hiển thị Hạng, Vị trí & `OVR` + `Scrollbar` trên lưới 18 thẻ `PlayerManagement`.
- **`UI-007`, `UI-008`, `UI-009` (`P1`):** Căn đều 3 nút đáy bảng Kết quả trận đấu (`22px` gap), khóa tràn chữ `HeroPill` / `P2Meta` và thêm nút `< / >` chọn đối thủ ở `PvPArena`.
- **`UI-014` (`P2 · MUST FIX`):** Dịch dứt điểm 100% chuỗi Tiếng Việt còn sót ở `SettingsModal`, `ExitConfirmModal` và 3 màn `Tutorial`.

### Đợt 2 — Đồng Bộ Hệ Thống & Chuẩn Hóa Kỹ Thuật (`SHOULD FIX` · Ước tính `~4 – 5 giờ`)
- **`UI-012`, `UI-013`, `UI-016`:** Đồng bộ 3 hàng `SettingsModal`, khóa tròn `Handle` slider âm lượng, nâng độ tương phản chữ đỏ `#F06A5B`, chuẩn hóa định dạng tiền tệ `"N0"` và thêm dấu `"…"` cho `ShortName`.
- **`UI-015`, `UI-017`, `UI-018`:** Thêm nhãn chữ `13px` cho 4 icon `TopHudBar`, sửa nhãn `"← BACK"`, thay vòng `bioPoolRing` trùng lặp bằng `OVR` ở `PlayerUpgrade`, sửa trạng thái chọn mặc định & tên đá ở `InventoryVault`.
- **`UI-019`, `UI-020`, `UI-021`:** Gắn `MetaSafeAreaFitter` + font `fini_font_semibold` cho `Canvas` nút bấm & Tutorial, dọn trùng lặp `New Scene` trong Build Settings, thêm ký hiệu hướng kéo `SPIKE` & nháy ngưỡng nhảy `80%` + raycast hình tròn cho 5 nút đĩa.

### Đợt 3 — Hỗ Trợ Bàn Phím/Tay Cầm PC Toàn Diện & Đánh Bóng Vi Mô (`SHOULD FIX` / `OPTIONAL` · Ước tính `~3 – 4 giờ`)
- **`UI-010` (`P1 · SHOULD FIX` cho bản PC):** Đồng bộ `InputSystemUIInputModule`, bật `Navigation.Mode.Automatic` và gán nút focus mặc định trên cả 12 scene.
- **`UI-022` .. `UI-026` (`P3 · OPTIONAL`):** Tinh chỉnh cỡ glyph `<size=72%>◆</size>`, tách thanh kéo co H2H `PvPArena`, thu gọn/thêm mẹo trên `DefeatCard`, sửa số áo `#00` của `K. SHINJI` và kẻ biên vùng sàn Tutorial.

---

## 10. Đánh Giá Tổng Thể Chất Lượng Thị Giác (*Overall Visual Quality Assessment*)

Ở góc độ Giám đốc Nghệ thuật (*Art Direction*), **The Spike Cross Remastered có nền tảng thẩm mỹ vượt trội so với mặt bằng các dự án indie/đồ án game thể thao cùng quy mô**:
- Đội ngũ phát triển đã tránh được hai cái bẫy phổ biến nhất: không biến giao diện thành trang quản trị web khô cứng, cũng không nhồi nhét hiệu ứng neon/gradient cầu vồng rối mắt. Phong cách *"Night Ticket"* tối giản, góc cạnh với chất liệu than đen – vàng kim loại phối hợp cực kỳ ăn ý với chuyển động mượt và dứt khoát của nhân vật stickman trên sân gỗ ấm.
- Tuy nhiên, điểm trung bình hiện dừng ở **`73.2 / 100`** vì chất lượng hoàn thiện giữa các lớp chưa đồng đều: phần khung gốc (*baseline layout*) và hiệu ứng sân đấu đạt mức **`85–90` điểm**, nhưng các tính năng bổ sung về sau (như hàng `SPIKE ASSIST` / `LANGUAGE` chèn bằng code vào `SettingsModal` & `PauseCard`, lớp phủ màu thẻ Gacha, hộp thoại Tutorial và bản dịch Tiếng Việt) lại được ghép vào chưa khớp hệ neo/hệ chữ, cộng thêm việc để quên các cờ debug (`showDebugHitboxRect`, `⚡ RAM STATS`) trên màn hình người chơi.
- Tin rất vui là **100% các điểm trừ nặng nhất đều là lỗi tham số/neo/sprite cục bộ có thể sửa sạch trong vài giờ**, không có bất kỳ lỗi kiến trúc nào buộc phải vẽ lại giao diện.

---

## 11. Đánh Giá Mức Độ Sẵn Sàng Phát Hành (*Release Readiness Assessment*)

### Kết luận chính thức: **CHƯA SẴN SÀNG PHÁT HÀNH NGAY (`NOT YET RELEASE READY` — `73.2 / 100`, dưới ngưỡng chuẩn `85–89`)**

**Lý do chặn phát hành (*Release Blockers*):**
1. Không thể xuất xưởng một bản game thương mại khi người chơi bấm Tạm dừng trận đấu mà **nút `"▶ RESUME"` bị hai hàng cài đặt đè kín không thể nhìn hay bấm được (`UI-001`)**.
2. Không thể phát hành chế độ Chiến dịch và Đấu trường đặt cược Kim cương khi **nút cheat `⚡ RAM STATS` vẫn nằm ngay góc trên trái màn hình (`UI-002`)** cùng khung dây debug hitbox xanh cyan quanh người cầu thủ (`UI-011`).
3. Không thể ra mắt người chơi Việt Nam khi **hai nút lớn nhất ở màn hình Trang chủ bị cắt chữ thành `"ĐẤU TI"` và `"▶ CHIẾN D"` (`UI-003`)** và toàn bộ phần Hướng dẫn tân thủ chưa được dịch (`UI-014`).
4. Không thể để khoảnh khắc mở Gacha `10×` — tính năng tạo cảm xúc thu hút nhất của vòng lặp Meta — bị lỗi phủ màu xanh/vàng đặc làm **mù chữ tên cầu thủ ở mức tương phản `1.42:1 – 1.97:1` (`UI-004`)**.

**Điều kiện mở khóa trạng thái `RELEASE READY (86–89 / 100)`:**
- Ngay sau khi hoàn tất **Đợt 1 (`11` mục `MUST FIX`, tốn khoảng `~4 giờ` làm việc)** và nhóm tinh chỉnh nhanh của **Đợt 2 (`~4 giờ`)**, điểm số thực tế của toàn bộ 12 scene sẽ đồng loạt vượt qua ngưỡng **`86–89 / 100` (*Release Ready*)** mà vẫn bảo toàn nguyên vẹn 100% bố cục và bản sắc nghệ thuật hiện có.

---

## 12. Giới Hạn Kiểm Thử & Các Tiêu Chí Chưa Được Kiểm Chứng Phần Cứng (*Testing Limitations & Unverified Criteria*)

Theo quy tắc minh bạch tuyệt đối của cuộc kiểm định (không chấm điểm khống cho các hạng mục chưa xác minh trực tiếp):

1. **Màn hình vật lý đa tỷ lệ & Tai thỏ phần cứng (*Physical Multi-Aspect / Cutout Hardware*):** Toàn bộ phiên kiểm định runtime được thực thi trên cửa sổ Game View của Unity Editor ở tỷ lệ `16:9` (`1088x612` / `1079x607`, `Screen.safeArea` bằng toàn màn hình). Dù thuật toán `MetaAdaptiveCanvasScaler` và `MetaSafeAreaFitter` đã được đọc kiểm chứng logic toán học, việc hiển thị thực tế trên điện thoại `20:9` / `21:9` có camera đục lỗ, góc bo sâu và máy tính bảng `4:3` **chưa được đo trên thiết bị phần cứng thật** (do đó mọi scene đều bị khóa trần `3/5` ở mục *Responsive Layout*).
2. **Công thái học cảm ứng đa ngón tay trên thiết bị Android thật (*Physical Multi-Touch Ergonomics*):** Các thao tác nhấn giữ – vuốt radial trên nút `DedicatedSpike` đồng thời với ngón cái trái kéo thanh di chuyển `MovementHorizontalSlider` được kiểm chứng qua sự kiện UI/Input trong Editor, chưa đo cảm giác với kích thước ngón cái thật trên màn hình kính `6.1"–6.7"` ở tốc độ `60 FPS` mobile.
3. **Thiết bị Tay cầm vật lý (*Physical Gamepad HID*):** Việc thiếu điều hướng tay cầm đã được chứng minh trực tiếp ở tầng kiến trúc (`Navigation.Mode.None` & `currentSelectedGameObject == null`), tuy nhiên chưa cắm thử tay cầm Xbox/PlayStation vật lý để kiểm tra mapping nút trong pha bóng sống.
4. **Biến thể Kết quả Thua PvP & Popup Lên cấp Tài khoản toàn cục:** Bảng `PvPSettlement` đã được kiểm chứng trực tiếp ở nhánh Thắng (`06_GameplayStage_PvPSettlementResult.png`) và nhánh Xác nhận bỏ cuộc (`05_GameplayStage_PvPForfeitConfirm.png`); nhánh hiển thị chuỗi chữ khi Thua PvP và hiệu ứng nổ popup `Account Level-Up` khi quay về sảnh mới được đối chiếu qua mã nguồn `SpikeGameplayHudPresenter.cs` & `SpikeSharedModalsPresenter.cs` chứ chưa kích hoạt trực tiếp qua chuỗi cày EXP dài trong phiên audit không can thiệp dữ liệu.
5. **Âm lượng loa ngoài di động (*Mobile Speaker Mastering*):** Độ cân bằng âm lượng tương đối giữa 8 kênh SFX đập bóng (`BoomJump.wav`), nhạc nền sân đấu và tiếng click UI mới được kiểm tra thông số mixer/slider, chưa đo độ rè/nén dải động trên loa ngoài điện thoại thật.

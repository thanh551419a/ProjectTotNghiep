# 07 — COURT & META BACKGROUND REPLACEMENT SPECIFICATION

Tài liệu này cung cấp thông số kỹ thuật chính xác tuyệt đối từ mã nguồn (`CourtGeometry.cs`, `CourtLineRenderer.cs`, `GameplayStageBackgroundController.cs`) và các tệp `.meta` / `.unity` để họa sĩ và lập trình viên thay thế ảnh nền sân thi đấu **mà không làm lệch 1 pixel tọa độ sân, không phải sửa Scene YAML và không ảnh hưởng tới gameplay**.

---

## 1. Kiểm toán Hiện trạng Hai Tệp Ảnh Nền Sân Thi Đấu

Hiện tại trong dự án có **2 tệp ảnh nền sân đấu giống hệt nhau từng byte** (`13,494,967 bytes`, `SHA-256: 739E6C02A0031E532F06342F131A4123D364B076A90CE41C44C5D3910DFC91C3`):

| Thuộc tính kiểm tra | Tệp 1 (`Assets/Art/Background/...`) | Tệp 2 (`Assets/Resources/Background/...`) |
|---|---|---|
| **Đường dẫn đầy đủ** | `Assets/Art/Background/volleyball-full-court-no-lines-5440x2720.png` | `Assets/Resources/Background/volleyball-full-court-no-lines-5440x2720.png` |
| **Unity GUID (`.meta`)** | `d82f4a7190c24e18b35291a87e4106bc` | `e93f5b8201d34f29c46302b98f5217cd` |
| **Độ phân giải thực tế** | `5440 x 2720 px` (Tỉ lệ khung hình `2 : 1`, `24-bit RGB`) | `5440 x 2720 px` (Tỉ lệ khung hình `2 : 1`, `24-bit RGB`) |
| **Texture Type / Sprite Mode** | Sprite (`2D and UI`), `spriteMode: 1` (Single) | Sprite (`2D and UI`), `spriteMode: 1` (Single) |
| **Pixels Per Unit (`PPU`)** | `160` (`spritePixelsToUnits: 160`) | `160` (`spritePixelsToUnits: 160`) |
| **Pivot** | Center `(0.5, 0.5)` (`alignment: 0`) | Center `(0.5, 0.5)` (`alignment: 0`) |
| **MipMaps** | `enableMipMap: 1` (Bật) | `enableMipMap: 1` (Bật) |
| **Compression (Default / PC)** | `maxTextureSize: 4096`, Normal Quality (`textureCompression: 1`) | `maxTextureSize: 8192`, Normal Quality (`textureCompression: 1`) |
| **Compression (Android Override)** | `overridden: 1`, `maxTextureSize: 2048`, `textureFormat: 50` (`ASTC 6x6`) | `overridden: 0` (`maxTextureSize: 2048` mặc định Auto `ASTC`) |
| **Nơi tham chiếu trực tiếp** | 1. Trường `CourtLineRenderer.arenaBackgroundSprite` trong `New Scene.unity`, `GameplayStage.unity`, `TutorialStage1..3.unity`<br>2. Hằng số Editor `CourtLineRenderer.BackgroundAssetPath` (`L35`) | 1. Object `StageBackground` (`SpriteRenderer.m_Sprite` & `GameplayStageBackgroundController.defaultBackgroundSprite`) trong `GameplayStage.unity` và `TutorialStage1..3.unity`<br>2. `Resources.Load<Sprite>("Background/volleyball-full-court-no-lines-5440x2720")` (`CourtLineRenderer.cs:L36`, `GameplayStageBackgroundController.cs:L15`) |

---

## 2. Hệ Tọa độ Thế giới (World Space) & Quan hệ với `CourtLineRenderer`

### 2.1. Quy đổi Tọa độ Mô phỏng C++ sang Unity World (`CourtGeometry.cs`)
- **Tỉ lệ quy đổi:** `1.00 m = 80.0 sim px` (`SimPixelsToMeters = 1 / 80 = 0.0125`).
- **Gốc tọa độ Unity `(0, 0)`:** Chân cột lưới ở tâm sân (`NetCenterX = 1370 sim px`, `GroundY = 265 sim px`).
- **Mặt sân thi đấu chuẩn (`18m = 9m trái + 9m phải`):**
  - Ranh giới cuối sân trái (`Left9m`): `worldX = -9.00 m` (vùng tự do trái kéo tới `-11.25 m` / mép khung vật lý `-17.00 m`).
  - Vạch 3m trái (`Left3m`): `worldX = -3.00 m`.
  - Lưới giữa sân (`Net`): `worldX = 0.00 m`, chiều cao đỉnh lưới `worldY = +2.80 m`.
  - Vạch 3m phải (`Right3m`): `worldX = +3.00 m`.
  - Ranh giới cuối sân phải (`Right9m`): `worldX = +9.00 m` (vùng tự do phải kéo tới `+11.25 m` / `+17.00 m`).
- **Dải sàn hình thang phối cảnh 2.5D do `CourtLineRenderer` tự vẽ đè lên trên Background:**
  - `CourtLineRenderer` (`sortingOrder = -190..-100`) tự động dựng lưới hình thang mặt sân (sàn cam trong sân + viền sàn ngoài sân + toàn bộ vạch trắng 9m, 3m, biên dọc, cột lưới).
  - Bề dày theo trục `Y` của dải sàn thi đấu trên màn hình (`CourtBandHalfDepth = 1.35 m`):
    - **Mép biên dọc phía xa (sát chân tường khán đài):** `worldY = +1.35 m`
    - **Trục tâm chân nhân vật & bóng chạm đất:** `worldY = 0.00 m`
    - **Mép biên dọc phía gần camera:** `worldY = -1.35 m`

### 2.2. Kích thước & Vị trí Chính xác của Tấm Ảnh Nền (`48.0 m x 24.0 m`)
Cả `CourtLineRenderer.FitBackgroundSprite(...)` và `GameplayStageBackgroundController.FitRendererToArena48x24(...)` đều tự động co giãn tấm ảnh nền về đúng một khung hình chữ nhật cố định trong World Space:

- **Chiều rộng World (`TargetWidth`):** **`48.00 m`** -> trải từ `worldX = -24.00 m` đến `worldX = +24.00 m` (Tâm `centerX = 0.00 m`).
- **Chiều cao World (`TargetHeight`):** **`24.00 m`** -> đáy ảnh đặt tại `BackgroundBottomWorldY = -7.30 m`, đỉnh ảnh vươn tới `worldY = +16.70 m` (Tâm `centerY = +4.70 m`).
- **Thứ tự lớp vẽ (`SortingOrder`):** `-210` (`SortFreeZone - 10`), nằm dưới toàn bộ mặt sàn hình thang, vạch kẻ sân, bóng đổ, nhân vật và bóng.
- **Hệ số phóng tự nhiên từ `5440x2720 @ PPU 160`:** Kích thước gốc của sprite là `34.0 m x 17.0 m`, được script tự động nhân scale đồng dạng `48 / 34 = 1.4117647` trên cả hai trục `X` và `Y` -> **không bao giờ bị méo tỉ lệ nếu ảnh giữ đúng tỉ lệ `2 : 1`!**

---

## 3. Quy chuẩn Thiết kế Ảnh Nền Sân Đấu Thay thế dành cho Họa sĩ (Art Spec)

Để ảnh nền mới khớp hoàn hảo với mặt sân hình thang 2.5D, bóng đổ và camera zoom (`3.10 m` đến `4.95 m` orthographic half-height) mà không cần chạm vào một dòng code nào:

1. **Kích thước xuất file:** **`5440 x 2720 px`** (hoặc `4096 x 2048 px` đúng tỉ lệ **`2 : 1`**; khuyến nghị giữ nguyên **`5440 x 2720 px`**, định dạng **PNG 24-bit RGB không kênh Alpha** để nén `ASTC 6x6` tối ưu nhất).
2. **Vị trí Đường Chân Trời (Chân Tường / Ranh giới Khán đài — Mặt sàn) TRONG ẢNH `5440 x 2720`:**
   Công thức ánh xạ từ `worldY` sang tọa độ pixel `Y_from_top` (tính từ mép trên cùng của ảnh `2720 px` xuống):
   $$\text{NormalizedFromBottom}(y) = \frac{y - (-7.30)}{24.00}, \quad Y_{\text{from\_top}} = 2720 \times \left(1 - \frac{y + 7.30}{24.00}\right)$$
   - **Đỉnh ảnh (`Y = 0 px`):** tương ứng `worldY = +16.70 m` (trần nhà thi đấu / bầu trời / dàn đèn cao).
   - **Đỉnh cột lưới (`worldY = +2.80 m`):** nằm tại `Y = 1,575 px` tính từ đỉnh ảnh (`57.9%` từ trên xuống).
   - **ĐƯỜNG CHÂN TƯỜNG / MÉP SÀN PHÍA XA (`worldY = +1.35 m`..`+1.65 m`):** phải đặt trong khoảng **`Y = 1,706 px` đến `1,740 px` tính từ đỉnh ảnh** (tức khoảng **`62.7% – 64.0%` tính từ mép trên xuống**, hay **`36.0% – 37.3%` tính từ đáy ảnh lên**)!
     - Từ `Y = 0 px` đến `~1,720 px`: Vẽ kiến trúc khán đài, tường chắn, cửa nhà thi đấu, cửa sổ/ánh sáng môi trường.
     - Từ `Y = ~1,720 px` đến `2,720 px` (đáy ảnh): Vẽ **mặt sàn nhà thi đấu đồng nhất, sạch sẽ** (vùng tự do bao quanh sân chính).
   - **Trục tâm chân nhân vật (`worldY = 0.00 m`):** nằm tại `Y = 1,893 px` tính từ đỉnh ảnh (`30.4%` từ đáy lên).
   - **Mép biên gần của sân hình thang (`worldY = -1.35 m`):** nằm tại `Y = 2,046 px` tính từ đỉnh ảnh (`24.8%` từ đáy lên).
3. **QUY TẮC CẤM TUYỆT ĐỐI TRÊN ẢNH NỀN SÂN ĐẤU:**
   - **KHÔNG vẽ sẵn vạch kẻ sân bóng chuyền màu trắng, không vẽ lưới, không vẽ cột lưới, không vẽ logo giải đấu có bản quyền trên mặt sàn** — vì `CourtLineRenderer` sẽ tự động vẽ mặt sân trong, các đường biên 9m/3m và cột lưới theo phối cảnh 2.5D ở lớp phía trên!
   - **KHÔNG dùng chi tiết sọc nhuyễn tần số cao hoặc độ tương phản gắt ở vùng trung tâm (`Y = 1,450..2,050 px`)** để bóng sắt và nhân vật luôn nổi bật rõ ràng khi đập bóng tốc độ cao.

---

## 4. Quy trình Thay thế An toàn Tuyệt đối (Zero Scene Change)

Thực hiện trên nhánh `release/google-play` theo đúng 3 bước sau:

1. **Ghi đè trực tiếp nội dung tệp PNG giữ nguyên tên tệp và giữ nguyên tệp `.meta` (`GUID` không đổi):**
   - Copy tệp PNG `5440x2720` mới đè vào `Assets/Art/Background/volleyball-full-court-no-lines-5440x2720.png` (**giữ nguyên** `.meta` có `GUID: d82f4a7190c24e18b35291a87e4106bc`).
   - Copy cùng tệp PNG `5440x2720` mới đó đè vào `Assets/Resources/Background/volleyball-full-court-no-lines-5440x2720.png` (**giữ nguyên** `.meta` có `GUID: e93f5b8201d34f29c46302b98f5217cd`).
2. **Đồng bộ cấu hình nén Android trong tệp `.meta` thứ hai (`P2` tối ưu RAM/APK):**
   - Trong `Assets/Resources/Background/volleyball-full-court-no-lines-5440x2720.png.meta`, bật `overridden: 1`, `maxTextureSize: 2048`, `textureFormat: 50` (`ASTC 6x6`) giống hệt tệp thứ nhất.
   - *(Tùy chọn nâng cao `P2` nếu muốn giảm thêm ~`2–3 MB` dung lượng AAB: có thể cho `CourtLineRenderer.arenaBackgroundSprite` trỏ chung về GUID `e93f5b8201d34f29c46302b98f5217cd` trong `Assets/Resources/Background/` và xóa bản trùng trong `Assets/Art/Background/`, nhưng chỉ làm khi cần tối ưu dung lượng; cách ghi đè cả 2 file ở Bước 1 có rủi ro `0.0%` vì không chạm vào bất kỳ Scene nào).*
3. **Kiểm tra nhanh trong Unity:**
   - Mở `GameplayStage.unity` và `TutorialStage1.unity` ở chế độ `1920x1080` (`16:9`) và `2400x1080` (`20:9` màn hình điện thoại dài): xác nhận đường chân tường nằm ngay phía trên biên dọc xa (`worldY = +1.35 m`) và không hở viền đen ở hai biên trái/phải khi camera lia hoặc nghiêng sân `15%` (`13.5°`) lúc đập bóng.

---

## 5. Danh mục Các Ảnh Nền Khác trong Hệ thống Meta UI

Nếu chủ dự án muốn thay đồng bộ hoặc kiểm tra bản quyền các ảnh nền menu ngoài sân đấu, toàn bộ 7 màn hình Meta UI hiện nạp ảnh `1920 x 1080 px` (`16:9`, `PPU = 100`) qua `SpikeMetaVisualFactory.cs` từ `Assets/Resources/NightTicketSprites/`:

| Scene | Tệp Ảnh Nền Hiện tại (`Assets/Resources/NightTicketSprites/`) | Độ phân giải | Unity GUID |
|---|---|---|---|
| `MainMenu.unity` | `fini_arena_night_spotlight.png` | `1920 x 1080` | `f3a7dffe17f8d8a4084a29f7a552b328` |
| `PvECampaign.unity` | `fini_arena_pve_obsidian.png` | `1920 x 1080` | `325dd825310a9e84b94400dabf2908a0` |
| `PvPArena.unity` | `fini_arena_pvp_duel.png` | `1920 x 1080` | `f73f71f017770b84aa2dfb10e86a60ce` |
| `ShopScouting.unity` | `fini_arena_scouting_spotlight.png` | `1920 x 1080` | `e64a6ce1c1431144e807348d27f2ed82` |
| `PlayerManagement.unity` | `fini_arena_players_obsidian.png` | `1920 x 1080` | `4e759b04c0083c7418bcf264a2690ea7` |
| `PlayerUpgrade.unity` | `fini_arena_upgrade_spotlight.png` | `1920 x 1080` | `f9fc513e85c19e7498ceee6f72e17697` |
| `InventoryVault.unity` | `fini_arena_bag_obsidian.png` | `1920 x 1080` | `4286ec9ad585f9a44a855821da09e559` |

*(Ngoài ra còn có 5 ảnh nền cũ không còn gắn vào flow chính nhưng đang nằm trong `Assets/Resources/` và `Assets/Art/`: `Assets/Resources/arena_gym.png`, `Assets/Resources/arena_stadium.png`, `Assets/Resources/MetaUI/court_arena_1920.jpg`, `Assets/Resources/MetaUI/alt_arena_bg.jpg`, `Assets/Art/Background/5681b906-cfc6-40dd-9653-080f49cf078a.png`. Các tệp nằm trong `Assets/Resources/` vẫn bị Unity đóng gói vào APK/AAB dù không gọi tới — nên dọn khỏi `Assets/Resources/` ở nhánh `release/google-play` nếu nguồn gốc là `UNKNOWN`).*

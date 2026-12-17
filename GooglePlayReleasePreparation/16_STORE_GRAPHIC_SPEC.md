# 16 — GOOGLE PLAY STORE GRAPHIC & TRAILER SPECIFICATION (PHASE 7)

> **NGUYÊN TẮC BẮT BUỘC CỦA GOOGLE PLAY:**
> - **KHÔNG tạo ảnh chụp màn hình giả (mockup dựng ngoài game)** cho khu vực Phone Screenshots. Mọi ảnh chụp màn hình phải được chụp trực tiếp từ bản build thực tế sau khi đã hoàn tất **đổi tên thương hiệu `[GAME_NAME]`** (`06_BRANDING_REPLACEMENT_PLAN.md`) và **thay ảnh nền sân thi đấu mới** (`07_BACKGROUND_REPLACEMENT_SPEC.md`).
> - Tài liệu này đặc tả chính xác quy cách sản xuất cho từng tệp đồ họa cửa hàng; **chưa chụp ảnh trong giai đoạn Read-Only hiện tại**.

---

## 1. Application Icon (`512 x 512 px`)

- **Tên tệp bàn giao:** `store_icon_512x512.png`
- **Kích thước & Định dạng:** `512 x 512 px`, **32-bit PNG** (không làm bo góc sẵn, không gắn huy hiệu chữ *"New"*, *"Free"*, *"2026"* hay *"Remastered"* — Google Play tự động cắt mặt nạ bo góc và cấm chữ khuyến mãi trên icon).
- **Dung lượng tối đa:** `<= 1,024 KB`.
- **Vùng an toàn (Safe Zone):** Đặt biểu tượng chính gọn trong vòng tròn đường kính `384 px` ở tâm (`75%` diện tích) để không bị cắt mất chi tiết trên cả Google Play Store lẫn Android Adaptive Icon.
- **Định hướng thiết kế:** Biểu tượng quả bóng chuyền sắt/ánh kim năng động đang bốc vệt sáng tốc độ trên nền tối sang trọng (đồng bộ bảng màu Night Ticket vàng hổ phách / xanh biển sân mới), **khác biệt hoàn toàn** về bố cục và màu sắc với icon của tựa game *The Spike Cross* trên thị trường.

---

## 2. Feature Graphic (`1024 x 500 px`)

- **Tên tệp bàn giao:** `store_feature_graphic_1024x500.png`
- **Kích thước & Định dạng:** `1024 x 500 px`, **24-bit PNG hoặc JPEG** (không trong suốt / no alpha).
- **Bố cục đề xuất:**
  - Nửa trái (`45%`): Logo chữ chính thức của **`[GAME_NAME]`** rõ nét trên nền sân vận động mới ánh đèn tương phản cao, tránh đặt chữ sát mép `60 px` xung quanh.
  - Nửa phải (`55%`): Tư thế nhân vật bật nhảy trên lưới thực hiện cú đập bóng với dải vệt bóng tốc độ cao.
  - **Không** chèn các câu khẩu hiệu gây hiểu lầm, xếp hạng cửa hàng hoặc biểu tượng thương hiệu chưa được cấp phép.

---

## 3. Bộ 8 Ảnh Chụp Màn Hình Điện Thoại (`1920 x 1080 px` — Landscape `16:9`)

Google Play yêu cầu tối thiểu `2` ảnh (và tối thiểu `4` ảnh `16:9` độ phân giải `>= 1080p` kèm video để đủ điều kiện xuất hiện trong các kệ đề xuất Game nổi bật). Dưới đây là đặc tả chi tiết **8 ảnh chụp thực tế** bao phủ trọn vẹn vòng lặp gameplay của dự án:

| STT | Tên File | Kích thước | Unity Scene | Trạng thái Gameplay Cần Chụp | Bố cục & Thành phần Cần Hiển thị | Thành phần Cần Ẩn / Tránh | Điều kiện Trung thực Trải nghiệm |
|---:|---|---|---|---|---|---|---|
| **01** | `ss_01_gameplay_spike_impact.png` | `1920x1080` | `Assets/Scenes/GameplayStage.unity` | Pha cầu thủ bên trái bật nhảy đạt đỉnh (`>= 80%`) vừa vung tay đập bóng (`SpikeStrong`) qua lưới ở chế độ slow-motion zoom camera (`3.10m`). | Nhân vật đang ở frame đập bóng trên không, bóng kèm dải ribbon trail tốc độ + HUD tốc độ đập `km/h` & độ cao `m`, sân nền mới, bảng tỉ số và thanh thể lực rõ nét. | Ẩn hoàn toàn bảng Debug `[INPUT_TRACE]` góc trái trên (nếu có cờ debug), không để màn Pause, không để con trỏ chuột PC hay khung Unity Editor. | Chụp trực tiếp trong Play Mode / bản build Android thật với chỉ số nhân vật hợp lệ trong game, không chỉnh sửa phóng đại hiệu ứng ngoài engine. |
| **02** | `ss_02_gameplay_attack_serve_arc.png` | `1920x1080` | `Assets/Scenes/GameplayStage.unity` | Đầu pha bóng khi người chơi giữ nút `Bump` ở trạng thái `PrepareAttackServe` hiển thị đường cong dự báo quỹ đạo tung bóng `48` chấm trắng viền đen. | Cầu thủ đứng sau vạch `9m` trái, đường chấm parabol hướng lên cao rõ ràng, cụm nút điều khiển cảm ứng bên phải và thanh kéo di chuyển bên trái hiển thị đầy đủ, sạch sẽ. | Tránh chụp lúc màn hình đang phủ lớp chuyển cảnh tối mờ hoặc thông báo kết thúc điểm trước đó chưa tắt hẳn. | Giữ nguyên HUD nút bấm cảm ứng thực tế để người chơi thấy rõ giao diện điều khiển thật trên di động. |
| **03** | `ss_03_gameplay_sonic_defense_rally.png` | `1920x1080` | `Assets/Scenes/GameplayStage.unity` | Khoảnh khắc bóng đập sàn tạo vòng sóng chấn động (`3` vòng sonic rings) hoặc pha trượt cứu bóng (`Slide` / `Bump`) kịch tính giữa 2 bên sân ở góc máy rộng (`4.95m`). | Toàn cảnh mặt sân hình thang 2.5D trên nền sân đấu mới đã thay thế, cả hai nhân vật trái/phải, lưới giữa sân, bảng điểm đang ở thế giằng co (ví dụ `8 - 7`). | Không dùng ảnh sân cũ `volleyball-full-court-no-lines` trước khi thay bản quyền; không để text lỗi font. | Phản ánh đúng góc camera rộng `CM_CourtVCam` khi bóng bay tốc độ cao trên sân. |
| **04** | `ss_04_pve_campaign_stages.png` | `1920x1080` | `Assets/Scenes/PvECampaign.unity` | Màn hình bản đồ / danh sách màn chơi Chiến dịch PvE khi đã vượt qua một số ải đầu đạt `2–3` sao và đang chọn một màn thử thách kế tiếp. | Danh sách các Stage PvE, đánh giá sao, thông tin chỉ số đối thủ màn chơi, phần thưởng Vàng/EXP/Kim cương và thanh tài nguyên phía trên. | Không dùng file save test gian lận `999.9K` / `999,999` Vàng – Kim cương! Phải dùng dữ liệu tài nguyên hợp lý của người chơi bình thường (ví dụ `1,250` Vàng, `14` Kim cương). | Tránh gây hiểu lầm cho người chơi rằng mới vào game được tặng sẵn 1 triệu Kim cương. |
| **05** | `ss_05_pvp_arena_versus_reveal.png` | `1920x1080` | `Assets/Scenes/PvPArena.unity` | Màn hình Đấu trường Thách đấu AI Rival (trạng thái đối thủ bí ẩn `UNKNOWN RIVAL` trước khi quay hoặc màn giới thiệu `VS` anime sau khi quay lộ diện AI Rival). | Khung so sánh `VS` đối xứng giữa cầu thủ của người chơi và AI Rival, các mức phí thách đấu Kim cương (`3 / 5 / 8 / 10`), nhãn rõ ràng đối đầu `AI RIVAL`. | Không để số dư test `998,510` Kim cương; đảm bảo nhãn UI đã đổi từ `"WAGER"` sang thuật ngữ giải đấu thể thao nếu áp dụng `P1-06`. | Thể hiện minh bạch đây là chế độ thách đấu đối thủ máy AI Rival, không làm người xem nhầm là phòng chờ ghép trận online. |
| **06** | `ss_06_shop_scouting_rates.png` | `1920x1080` | `Assets/Scenes/ShopScouting.unity` | Màn hình Tuyển mộ Cầu thủ (`ShopScouting`) hoặc kết quả mở gói chiêu mộ `x10` xuất hiện cầu thủ hạng `A` / `S`. | Thẻ nhân vật mới nhận được kèm hạng phẩm chất (`B`, `A`, `S`), nút chiêu mộ bằng Kim cương và nút/bảng xem tỉ lệ rơi minh bạch. | Không hiển thị bất kỳ giá tiền thật (`VNĐ`, `USD`) nào vì game không bán IAP. | Minh chứng rõ cơ chế mở khóa nhân vật bằng Kim cương kiếm được trong game. |
| **07** | `ss_07_player_upgrade_progression.png` | `1920x1080` | `Assets/Scenes/PlayerUpgrade.unity` *(hoặc `PlayerManagement.unity`)* | Màn hình Nâng cấp Cầu thủ với các thanh chỉ số `ATK`, `DEF`, `SPD`, `JMP`, màu đột phá (Breakthrough cam) và chi phí Vàng + EXP cho từng cấp nâng. | Chân dung cầu thủ đang chọn, 4 thanh tiến độ chỉ số, nút tăng/giảm chỉ số và bảng chi phí tài nguyên rõ ràng, dễ đọc trên màn hình điện thoại. | Không để giá trị chỉ số vượt ngưỡng hợp lệ của `base_data.json`; không dùng số dư tài nguyên `999K` debug. | Phản ánh chính xác hệ thống tùy biến & nâng cấp 4 chỉ số thực tế. |
| **08** | `ss_08_tutorial_and_custom_hud.png` | `1920x1080` | `Assets/Scenes/TutorialStage3.unity` *(hoặc hộp thoại `CUSTOM UI` trong `GameplayStage.unity`)* | Bài hướng dẫn tương tác dạy kỹ năng bật nhảy đập bóng (làm nổi bật nút kỹ năng cần bấm) hoặc giao diện tùy chỉnh kích thước/vị trí nút cảm ứng. | Hộp hướng dẫn chữ lớn rõ nét trên di động, nhân vật và bóng trong tình huống thực hành trực quan. | Không chụp lúc hộp thoại đang chuyển hiệu ứng dở dang (alpha mờ). | Cho người chơi mới thấy game dễ tiếp cận và hỗ trợ tùy biến điều khiển di động tối đa. |

*(Lưu ý đa ngôn ngữ: Khuyến nghị chụp 2 bộ gồm `8` ảnh giao diện Tiếng Việt cho trang cửa hàng `vi-VN` và `8` ảnh giao diện Tiếng Anh cho trang cửa hàng mặc định `en-US`).*

---

## 4. Kịch bản Video Gameplay Trailer (`25 giây` — `1920 x 1080 @ 60 FPS`, Tùy chọn)

Nếu doanh nghiệp đăng kèm video YouTube (Unlisted hoặc Public, tắt quảng cáo kiếm tiền trên video trailer theo quy định của Google Play):

| Mốc thời gian | Cảnh quay thực tế trong Engine | Nội dung truyền tải |
|---|---|---|
| `00:00 – 00:04` | `GameplayStage.unity` | Pha tung bóng Attack Serve 2 pha với đường dẫn 48 chấm -> bật nhảy qua vạch 9m đập bóng mở màn tốc độ cao. |
| `00:04 – 00:10` | `GameplayStage.unity` | Pha đôi công nhanh: trượt cứu bóng (`Slide`) sát mặt sàn -> chuyền hai kiến tạo (`Set`) -> nhảy đập bóng slow-motion zoom cận cảnh + sóng chấn động mặt sân. |
| `00:10 – 00:15` | `PvECampaign.unity` -> `PvPArena.unity` | Cắt nhanh qua bản đồ vượt ải 3 sao PvE và màn quay lộ diện đối thủ `VS` trong Đấu trường AI Rival. |
| `00:15 – 00:21` | `ShopScouting.unity` -> `PlayerUpgrade.unity` | Khoảnh khắc tuyển mộ mở ra cầu thủ hạng `S` và nâng cấp 4 thanh chỉ số `ATK / DEF / SPD / JMP`. |
| `00:21 – 00:25` | `GameplayStage.unity` -> End Card `[GAME_NAME]` | Cú đập kết liễu điểm Match Point kèm hiển thị vận tốc `km/h` -> Logo chính thức **`[GAME_NAME]`** (không chèn nút giả *"Download Now"* nhấp nháy). |

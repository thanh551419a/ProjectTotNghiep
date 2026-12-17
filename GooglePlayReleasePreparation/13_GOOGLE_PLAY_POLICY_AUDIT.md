# 13 — GOOGLE PLAY POLICY AUDIT (PHASE 5)

Tài liệu này đối chiếu từng cơ chế gameplay, kinh tế ảo, thu thập dữ liệu và cấu hình kỹ thuật thực tế của dự án với **Google Play Developer Program Policies (2026)**.

---

## 1. Bảng Tổng hợp Tuân thủ theo Từng Nhóm Chính sách Google Play

| Chính sách Google Play | Hiện trạng Thực tế trong Mã nguồn | Mức Rủi ro / Kết luận | Hành động Bắt buộc |
|---|---|---|---|
| **Intellectual Property (Sở hữu trí tuệ)** | Tên `"The Spike Cross"`, `"SpikeCrossStudio"`, package `"com.projecttotnghiep.thespikecross"` trùng thương hiệu game đã phát hành trên Google Play; 2 ảnh nền sân đấu + một số sprite/SFX có nguồn gốc `UNKNOWN`. | **BLOCKER (`P0-04`, `P0-06`)** | Đổi toàn bộ tên hiển thị, Package Name, Icon và thay ảnh nền sân đấu + xác nhận bản quyền tài nguyên theo `06`, `07`, `08`. |
| **Impersonation (Mạo danh)** | Dùng cụm `"THE SPIKE CROSS REMASTERED"` ở `MainMenuScenePresenter.cs:L113-L114` dễ khiến người dùng hiểu nhầm đây là bản làm lại chính thức của *The Spike Cross*. | **BLOCKER (`P0-04`)** | Đổi sang thương hiệu độc lập `[GAME_NAME]`, xóa từ `"REMASTERED"` gắn với tên cũ, thiết kế Icon `512x512` riêng biệt. |
| **Misleading Metadata (Siêu dữ liệu gây hiểu lầm)** | Chế độ `PvPArena` thực chất là đấu đơn `1v1` với đối thủ máy (`"WAGER DUEL • VS AI RIVAL"` tại `PvPArenaScenePresenter.cs:L137`), không phải đấu mạng thời gian thực giữa 2 người chơi thật. Ngoài ra Manifest có quyền `BILLING` dù không bán IAP. | **HIGH (`P1-01`, `P1-05`)** | 1. Store Listing phải mô tả trung thực là **Đấu trường Thách đấu AI Rival**, tuyệt đối không quảng cáo là "Online Real-time Multiplayer PvP".<br>2. Gỡ `com.unity.purchasing` để xóa nhãn "In-app purchases" giả trên Store. |
| **Broken / Minimum Functionality** | `12` Scene đầy đủ vòng lặp gameplay bóng chuyền `60 Hz`, 3 màn Tutorial, chiến dịch PvE, Đấu trường AI, Chiêu mộ, Nâng cấp, Kho đồ, ngôn ngữ VI/EN; `0` missing scripts. | **PASS** *(Cần khóa lỗi hết chứng chỉ VPS để không văng lỗi mạng ngầm)* | Đảm bảo khi ngoại tuyến hoặc VPS tắt, game vẫn chơi mượt 100% không hiện popup lỗi chặn màn hình (hiện code đã chạy bất đồng bộ nền, không chặn UI). |
| **User Data & Privacy Policy** | Tự động thu thập `user_id` ẩn danh, `deviceModel`, `OS`, `AD_ID` và nhật ký thao tác trận đấu gửi về Firebase & VPS ngay khi mở app; chưa có link Privacy Policy trong game. | **BLOCKER (`P0-05`)** | Đăng tải Privacy Policy công khai qua HTTPS (`11`/`12`) + gắn link mở Privacy Policy ngay trong màn hình Settings / lần mở đầu tiên. |
| **Account & Data Deletion** | Tạo tài khoản `FirebaseAuth` ẩn danh bền vững kèm bản ghi `users/{uid}` & `matches/*` trên server nhưng chưa có chức năng xóa tài khoản/dữ liệu trong app và qua web. | **BLOCKER (`P0-05`)** | Thêm nút **"Delete Account & Data"** trong Settings + cung cấp URL biểu mẫu yêu cầu xóa dữ liệu theo `User ID` trên Play Console. |
| **Data Safety Accuracy** | Thu thập Location ước lượng (qua IP của Analytics), User ID, App Interactions, Diagnostics, Device/Ad IDs. | **HIGH (`P1-02`)** | Khai báo chính xác từng trường theo `10_DATA_SAFETY_ANSWERS.md` (không được chọn *No Data Collected*). |
| **Advertising & `AD_ID`** | Không gắn SDK hiển thị quảng cáo, nhưng `firebase-analytics` tự kéo quyền `com.google.android.gms.permission.AD_ID`. | **HIGH (`P1-02`)** | Khai báo sử dụng `AD_ID` cho mục đích `Analytics` trên Play Console (hoặc gỡ quyền `AD_ID` khỏi Manifest nếu không cần). |
| **Google Play Billing** | **Không có bất kỳ giao dịch tiền thật nào** trong toàn bộ mã nguồn; Kim cương & Vàng 100% kiếm miễn phí khi chơi. Tuy nhiên gói `com.unity.purchasing@4.15.1` đang bị cài thừa. | **HIGH (`P1-01`)** | Gỡ `com.unity.purchasing` và `Assets/Resources/BillingMode.json` để tránh bị bot kiểm duyệt hiểu nhầm có cổng thanh toán ẩn. |
| **Virtual Currency & Cash-Out** | Ba đơn vị tài nguyên ảo: **Gold (Vàng)**, **Diamonds (Kim cương)**, **EXP**. Không thể nạp bằng tiền thật, không thể chuyển nhượng giữa người chơi, **không thể rút hoặc quy đổi ra tiền mặt/vật phẩm giá trị thực**. | **PASS** | Giữ nguyên mô hình kinh tế khép kín một chiều trong game. |
| **Randomized Virtual Items (Gacha)** | `ShopScouting` dùng `1` hoặc `10` Kim cương kiếm miễn phí để chiêu mộ nhân vật, và **đã hiển thị công khai bảng xác suất rơi từng bậc (`D- 14.0%` .. `S 2.0%`)** tại `ShopScoutingScenePresenter.cs:L396`. | **PASS** | Đạt chuẩn công bố tỉ lệ Gacha của Google Play (ngay cả khi sau này doanh nghiệp mở bán IAP Kim cương, bảng tỉ lệ này cũng đã sẵn sàng). |
| **Gambling, Real-Money Games & Simulated Gambling** | `PvPArena` cho phép chọn mức đặt `3 / 5 / 8 / 10` Kim cương kiếm miễn phí để nhận thưởng `2x` (`POT 6..20`) khi thắng AI Rival, kèm hiệu ứng cuộn dọc chọn avatar đối thủ (`vertical avatar slot-reel`). | **MEDIUM-HIGH (`P1-06`)** | Không vi phạm chính sách Cờ bạc tiền thật (vì 0 nạp tiền thật & 0 đổi thưởng), **NHƯNG** từ ngữ `"WAGER"` / `"CƯỢC"` + vòng quay kiểu slot có thể làm bảng phân loại độ tuổi **IARC** xếp vào nhóm *Simulated Gambling* (`18+` tại Hàn Quốc / một số khu vực). Khuyến nghị đổi nhãn UI từ `"WAGER"` / `"POT"` sang **`"ENTRY FEE"` / `"PRIZE POOL"` (`"PHÍ THÁCH ĐẤU"` / `"THƯỞNG THẮNG"`)**! |
| **Target Audience & Families Policy** | Game thu thập `AD_ID` & telemetry, có hệ thống Gacha và Đấu trường phí thách đấu. | **MANDATORY CONFIG (`P1-07`)** | Chọn nhóm tuổi mục tiêu **`13–15`, `16–17`, `18+`**; **TUYỆT ĐỐI KHÔNG** chọn dưới `13` tuổi và không tham gia *Designed for Families*. |
| **Content Rating (IARC)** | Thể thao bóng chuyền 2D nhân vật stickman; không máu me, không bạo lực thực tế, không ngôn từ thô tục, không chat người chơi, không mua hàng tiền thật. | **PASS (Dự kiến `3+` / `7+` hoặc `12+` IARC)** | Trả lời trung thực bảng câu hỏi IARC trên Play Console (sau khi đổi nhãn `"WAGER"` thành `"ENTRY FEE"` của thi đấu thể thao). |
| **App Access (Kiểm duyệt viên)** | Toàn bộ màn hình vào thẳng không cần tài khoản/mật khẩu (Firebase tự đăng nhập ẩn danh nền; ngoại tuyến vẫn chơi đủ mọi chế độ). | **PASS** | Khai báo *"All functionality in my app is available without any access restrictions"* và đính kèm ghi chú tại `17_REVIEWER_INSTRUCTIONS.md`. |
| **Vietnam Publishing (`147/2024/NĐ-CP`)** | Phân phối tại lãnh thổ Việt Nam qua pháp nhân doanh nghiệp có kết nối máy chủ doanh nghiệp (`G2`). | **LEGAL REQUIREMENT** | Doanh nghiệp thực hiện thủ tục giấy phép/thông báo phát hành `G2`, dán nhãn độ tuổi và dòng cảnh báo `180 phút/ngày` theo `19_VIETNAM_PUBLISHING_CHECKLIST.md`. |

---

## 2. Phân tích Chuyên sâu 4 Cơ chế Nhạy cảm trong Dự án

### 2.1. Đấu trường `PvPArena` dùng AI mô phỏng đối thủ & Cơ chế đặt Kim cương
- **Sự thật trong mã nguồn (`PvPArenaScenePresenter.cs`):**
  - Khi người chơi vào `PvPArena`, hệ thống sinh trước 4 ứng viên đối thủ AI độc lập cho 4 mức Kim cương (`3`, `5`, `8`, `10`).
  - Khi bấm `PLAY`, Kim cương được tạm giữ (`escrow` trong `player_data.json`), màn hình chạy hiệu ứng cuộn dọc danh sách chân dung đối thủ để lộ diện AI Rival rồi vào trận bóng chuyền kỹ năng `1v1`. Thắng nhận `2x` Kim cương, thua mất số Kim cương phí vào trận.
- **Đánh giá Chính sách:**
  1. **Đây là thi đấu kỹ năng thể thao (Skill-based Sports Match), không phải trò chơi sòng bạc may rủi**, và Kim cương hoàn toàn kiếm miễn phí từ vượt ải PvE (`+1` Kim cương mỗi màn 3 sao đầu tiên) và lên cấp tài khoản (`+1` Kim cương mỗi cấp).
  2. **Hai rủi ro cần tránh tuyệt đối:**
     - **Rủi ro 1 (Misleading Claims):** Không được gọi chế độ này là *"Đấu PvP Online thời gian thực với người chơi toàn cầu"* trên Store Listing. Trong `14_STORE_LISTING_VI.md` và `15_STORE_LISTING_EN.md`, chế độ này được mô tả chính xác là **Đấu trường Thách đấu Đối thủ AI (Arena Duel vs Tactical AI Rivals)**.
     - **Rủi ro 2 (IARC Simulated Gambling Trigger — `P1-06`):** Việc dùng từ khóa tiếng Anh `"WAGER DUEL"` và `"POT"` trên UI dễ khiến kiểm duyệt viên hoặc bảng câu hỏi IARC đánh dấu *Simulated Gambling*. Trên nhánh `release/google-play`, chỉ cần đổi chuỗi hiển thị sang thuật ngữ giải đấu thể thao chuẩn: **`"ARENA DUEL • VS AI RIVAL"`**, **`"ENTRY"` (`"PHÍ VÀO SÂN"`)** và **`"REWARD"` (`"THƯỞNG CHIẾN THẮNG"`)** mà không cần sửa bất kỳ dòng logic kinh tế nào.

### 2.2. Hệ thống Gacha (`ShopScouting`) và Kim cương
- **Sự thật trong mã nguồn (`ShopScoutingScenePresenter.cs`):**
  - Tuyển trạch viên (`Scout x1 = 1 Diamond`, `Scout x10 = 10 Diamonds`).
  - Giao diện đã niêm yết rõ ràng xác suất từng hạng nhân vật: `D- (14.0%)`, `D (13.0%)`, `D+ (12.0%)`, `C- (11.0%)`, `C (10.0%)`, `C+ (9.0%)`, `B- (7.5%)`, `B (6.5%)`, `B+ (5.5%)`, `A- (4.0%)`, `A (3.0%)`, `A+ (2.5%)`, `S (2.0%)` (tổng đúng `100.0%`).
  - Nhân vật trùng lặp tự động chuyển thành mảnh ghép / tài nguyên trong kho (`InventoryVault`), không thể bán hay trao đổi ra ngoài.
- **Kết luận:** **Hoàn toàn tuân thủ** chính sách *Payments / Randomized Virtual Items* của Google Play.

### 2.3. Thu thập Nhật ký Gameplay phục vụ Huấn luyện AI (`AI Training Telemetry`)
- **Đánh giá Chính sách:** Google Play cho phép nhà phát triển thu thập nhật ký tương tác trong trò chơi (*App interactions*) để phân tích và huấn luyện AI nội bộ của trò chơi, **với điều kiện**:
  1. Dữ liệu không thu thập lén thông tin nhạy cảm ngoài phạm vi trò chơi.
  2. Được công bố minh bạch trong **Privacy Policy** (đã soạn rõ tại Mục 1.2 & Mục 2.3 của `11_PRIVACY_POLICY_VI.md` và `12_PRIVACY_POLICY_EN.md`) và khai báo mục `App activity -> App interactions` trong **Data Safety** (`10_DATA_SAFETY_ANSWERS.md`).
  3. Truyền qua kênh mã hóa an toàn **không lộ khóa ghi máy chủ (`X-API-Key`) trong gói cài đặt công khai** (`P0-03`).

### 2.4. Đăng nhập Ẩn danh (`Firebase Anonymous Authentication`) & Quyền Xóa Dữ liệu
- Theo hướng dẫn *Google Play App Account Deletion Requirements*, nếu ứng dụng tạo một định danh tài khoản lưu trên máy chủ (kể cả tài khoản tạo tự động không cần mật khẩu mà lưu dữ liệu gắn với `user_id` trên Cloud Firestore / MongoDB), nhà phát triển nên cung cấp cả nút xóa dữ liệu/tài khoản ngay trong ứng dụng lẫn đường dẫn web hướng dẫn/yêu cầu xóa dữ liệu theo `User ID`. Giải pháp tối thiểu đã được đặc tả đầy đủ tại `P0-05` trong `21_RELEASE_BLOCKERS.md`.

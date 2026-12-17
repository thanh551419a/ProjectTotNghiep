# 23 — USER & PUBLISHER CONFIRMATIONS REQUIRED BEFORE IMPLEMENTATION

Trước khi chuyển sang giai đoạn thực thi mã nguồn trên nhánh `release/google-play` (sau lễ bảo vệ đồ án tốt nghiệp 8 ngày tới), bạn và doanh nghiệp sở hữu tài khoản Google Play Console Organization cần chốt và cung cấp các thông tin dưới đây:

---

## Nhóm A — Thương hiệu, Định danh & Tài nguyên Đồ họa (Bạn cung cấp)

1. **Tên Thương mại Chính thức (`[GAME_NAME]`):**
   - Tên hiển thị trên Google Play Store (tối đa `30` ký tự) và tên ngắn hiển thị dưới icon màn hình chính điện thoại.
   - Dòng phụ đề (Subtitle) thay cho `"REMASTERED • NIGHT TICKET EDITION"` trên `MainMenu` (ví dụ: `"VOLLEYBALL ARENA EDITION"`).
2. **Android Package Name Mới (`[NEW_PACKAGE_NAME]`):**
   - Định dạng chuẩn viết thường `com.<ten_cong_ty>.<ten_game>` (ví dụ: `com.publisherstudio.volleyarena`). *Lưu ý: Một khi đã tải `.aab` đầu tiên lên Google Play Console, Package Name này là vĩnh viễn không thể thay đổi.*
3. **Bộ Tài nguyên Thay thế Bản quyền (`P0-06`):**
   - [ ] Tệp ảnh nền sân đấu mới kích thước **`5440 x 2720 px`** (`24-bit PNG`, không vẽ sẵn vạch kẻ sân, đường chân tường nằm quanh `Y ≈ 1,720 px` từ đỉnh ảnh theo đúng `07_BACKGROUND_REPLACEMENT_SPEC.md`).
   - [ ] Icon ứng dụng mới kích thước **`512 x 512 px`** (và lớp Foreground/Background nếu dùng Adaptive Icon) + Feature Graphic **`1024 x 500 px`** theo `16_STORE_GRAPHIC_SPEC.md`.
   - [ ] Xác nhận nguồn gốc/quyền sử dụng thương mại đối với:
     - `7` ảnh nền Meta UI `1920x1080` và bộ icon/pose trong `Assets/Resources/NightTicketSprites/*.png`.
     - Bộ sprite sheet nhân vật stickman trong `Assets/Animation/Sprites/*.png` và `Assets/Resources/Stickman/*.png`.
     - Tệp âm thanh `Assets/Resources/Audio/BoomJump.wav` (giữ nguyên nếu có giấy phép CC0/Royalty-Free, hoặc xác nhận để thay bằng file âm thanh tổng hợp mới).
     - Cho phép xóa 4 ảnh nền legacy không sử dụng đang nằm trong `Assets/Resources/` (`arena_gym.png`, `arena_stadium.png`, `MetaUI/court_arena_1920.jpg`, `MetaUI/alt_arena_bg.jpg`).

---

## Nhóm B — Quyết định Kỹ thuật & Chính sách Trong Game (Bạn xác nhận `Có / Không`)

4. **Đổi nhãn chữ UI trong `PvPArena` để tránh nhãn *Simulated Gambling `18+`* (`P1-06`):**
   - Xác nhận đổi nhãn hiển thị từ `"WAGER DUEL"` / `"WAGER"` / `"POT"` sang thuật ngữ giải đấu thể thao **`"ARENA DUEL"` / `"ENTRY FEE"` (`"PHÍ THÁCH ĐẤU"`) / `"PRIZE"` (`"THƯỞNG THẮNG"`)** (giữ nguyên 100% logic & số lượng Kim cương)? -> *(Khuyến nghị: **Đồng ý**)*.
5. **Chính sách đối với Kênh Gửi Log về VPS `103.77.208.216:8443` trên Bản Thương mại (`P0-03`, `P1-03`):**
   - **Lựa chọn 1 (Khuyến nghị cho bản v1.0 trên Store):** Tắt kênh gửi về VPS trên bản thương mại Google Play (chỉ giữ thu thập qua Google Firebase Analytics & Cloud Firestore có bảo mật theo UID), giúp loại bỏ hoàn toàn rủi ro lộ API key và lỗi hết hạn chứng chỉ tự ký trên IP cứng.
   - **Lựa chọn 2:** Giữ thu thập về VPS nhưng doanh nghiệp cấp tên miền HTTPS có chứng chỉ CA công cộng hợp lệ và nâng cấp API Server xác thực bằng Firebase ID Token thay cho `X-API-Key` tĩnh.
6. **Quyền `com.google.android.gms.permission.AD_ID` của Firebase Analytics (`P1-02`):**
   - **Lựa chọn 1 (Khuyến nghị):** Giữ nguyên mặc định của Firebase Analytics, đặt độ tuổi mục tiêu của game trên Play Console là **`13+`** và khai báo *Uses Advertising ID for Analytics*.
   - **Lựa chọn 2:** Xóa quyền `AD_ID` khỏi `AndroidManifest.xml` bằng `tools:node="remove"`.

---

## Nhóm C — Pháp nhân, Firebase & Hạ tầng Doanh nghiệp (Doanh nghiệp cung cấp)

7. **Thông tin Pháp nhân điền vào Privacy Policy & Store Listing (`11`, `12`, `14`, `15`):**
   - Tên pháp nhân đầy đủ (`[COMPANY_LEGAL_NAME]`) và Tên hiển thị Nhà phát triển (`[PUBLISHER_NAME]`).
   - Địa chỉ trụ sở đăng ký (`[COMPANY_REGISTERED_ADDRESS]`).
   - Email hỗ trợ khách hàng (`[SUPPORT_CONTACT_EMAIL]`) và Email liên hệ quyền riêng tư (`[PRIVACY_CONTACT_EMAIL]`).
   - Website chính thức (`[COMPANY_WEBSITE_URL]`).
   - Thời hạn lưu trữ dữ liệu telemetry cam kết trong Privacy Policy (`[RETENTION_PERIOD]`, ví dụ `24 tháng`).
8. **Hai Đường dẫn HTTPS Công khai Bắt buộc (`P0-05`):**
   - **`[PRIVACY_POLICY_HTTPS_URL]`**: Nơi đăng tải chính thức Chính sách Quyền riêng tư.
   - **`[DATA_DELETION_REQUEST_URL]`**: Trang biểu mẫu web để người dùng gửi yêu cầu xóa dữ liệu theo `User ID`.
9. **Dự án Firebase & Quản lý Upload Keystore (`04`, `06`):**
   - Tệp `google-services.json` xuất từ dự án Firebase chính thức của doanh nghiệp cho `[NEW_PACKAGE_NAME]`.
   - Xác nhận ai là người khởi tạo **Upload Keystore (`.jks`)** (Developer tạo ngoài Git rồi bàn giao bản sao lưu niêm phong cho Doanh nghiệp, hay Doanh nghiệp cấp sẵn).
10. **Phạm vi Quốc gia Phát hành Đợt 1 (`19_VIETNAM_PUBLISHING_CHECKLIST.md`):**
    - Xác nhận đợt phát hành đầu tiên có mở phân phối tại quốc gia **Việt Nam** ngay hay phát hành quốc tế trước trong khi doanh nghiệp hoàn tất Giấy xác nhận thông báo phát hành `G2` theo Nghị định `147/2024/NĐ-CP`.

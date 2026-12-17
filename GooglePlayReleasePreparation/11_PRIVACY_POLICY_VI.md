# CHÍNH SÁCH QUYỀN RIÊNG TƯ — [GAME_NAME] (BẢN DỰ THẢO)

- **Ngày có hiệu lực:** `[EFFECTIVE_DATE_DD_MM_YYYY]`
- **Cập nhật lần cuối:** `[LAST_UPDATED_DD_MM_YYYY]`
- **Đơn vị phát hành / Chủ sở hữu dữ liệu:** `[COMPANY_LEGAL_NAME]`
- **Địa chỉ trụ sở:** `[COMPANY_REGISTERED_ADDRESS]`
- **Email liên hệ về quyền riêng tư:** `[PRIVACY_CONTACT_EMAIL]`
- **Trang yêu cầu xóa dữ liệu:** `[DATA_DELETION_REQUEST_URL]`

Chính sách Quyền riêng tư này giải thích cách **`[COMPANY_LEGAL_NAME]`** ("chúng tôi") thu thập, sử dụng, lưu trữ và bảo vệ thông tin khi bạn tải xuống, cài đặt và trải nghiệm trò chơi di động **`[GAME_NAME]`** ("Trò chơi").

---

## 1. Dữ liệu Chúng tôi Thu thập

Trò chơi **không** yêu cầu bạn đăng ký tài khoản bằng tên thật, địa chỉ email, số điện thoại, danh bạ, ảnh cá nhân hay vị trí GPS chính xác. Khi bạn sử dụng Trò chơi, hệ thống chỉ thu thập tự động các nhóm dữ liệu kỹ thuật và dữ liệu lối chơi sau:

### 1.1. Mã định danh ẩn danh và thông tin thiết bị
- **Mã người dùng ẩn danh (`User ID`):** Khi mở Trò chơi lần đầu, dịch vụ *Firebase Anonymous Authentication* tự động tạo một mã định danh ngẫu nhiên (không gắn với danh tính cá nhân ngoài đời thực của bạn) để phân biệt phiên dữ liệu giữa các thiết bị.
- **Mã định danh thiết bị & phân tích:** Mã phiên cài đặt ứng dụng (*Firebase App-Instance ID*) và Mã quảng cáo của Google (*Google Advertising ID / `AD_ID`*, tuân theo cài đặt quyền riêng tư trên thiết bị Android của bạn).
- **Thông tin kỹ thuật của thiết bị:** Dòng máy (*device model*), phiên bản hệ điều hành Android, ngôn ngữ hệ thống, nền tảng vận hành, phiên bản ứng dụng và vị trí địa lý ước lượng ở cấp quốc gia/khu vực được suy luận tự động từ địa chỉ IP kết nối mạng.

### 1.2. Dữ liệu hoạt động và nhật ký trận đấu (Gameplay Telemetry)
- **Sự kiện điều hướng và phiên chơi:** Thời điểm mở ứng dụng, thời lượng phiên chơi, màn hình giao diện đang truy cập, thời điểm bắt đầu và kết thúc trận đấu.
- **Nhật ký trận đấu bóng chuyền:** Mã trận đấu (`match_id`), chỉ số nhân vật trong trận (`ATK`, `DEF`, `SPD`, `JMP`), chuỗi thao tác điều khiển theo khung hình vật lý trong trận đấu (di chuyển trái/phải và các kỹ năng đỡ bóng, chuyền bóng, giao bóng, nhảy, đập bóng, trượt cứu bóng của người chơi và Bot AI), cùng tỉ số kết thúc trận đấu.

### 1.3. Dữ liệu tiến trình lưu cục bộ trên thiết bị
- Tiến trình chơi đơn của bạn — bao gồm tiền tệ ảo trong game (Vàng, Kim cương, Kinh nghiệm), danh sách nhân vật mở khóa, cấp độ nâng cấp, sao vượt ải chiến dịch và cài đặt âm thanh/nút bấm — được lưu trữ trực tiếp trong bộ nhớ nội bộ riêng tư của Trò chơi trên thiết bị của bạn.

---

## 2. Mục đích Sử dụng Dữ liệu

Chúng tôi xử lý các dữ liệu nêu trên cho các mục đích hợp pháp sau:
1. **Vận hành và duy trì Trò chơi:** Khởi tạo phiên định danh ẩn danh và đảm bảo các tính năng cốt lõi hoạt động ổn định trên nhiều dòng thiết bị Android.
2. **Phân tích kỹ thuật và cân bằng lối chơi:** Thống kê tần suất hoàn thành màn chơi, tỉ lệ thắng/thua và phát hiện các bất thường kỹ thuật để cải thiện trải nghiệm người chơi.
3. **Nghiên cứu và huấn luyện Trí tuệ Nhân tạo (AI Bot):** Nhật ký thao tác trận đấu ẩn danh (`Start`, `Action`, `End`) được sử dụng ở phía máy chủ để huấn luyện và nâng cao chất lượng phản xạ chiến thuật của đối thủ máy (AI Bot) trong các phiên bản cập nhật.

---

## 3. Dịch vụ Hạ tầng và Chia sẻ Dữ liệu

Chúng tôi **không bán** hoặc trao đổi dữ liệu của bạn cho bất kỳ bên thứ ba môi giới dữ liệu hay mạng quảng cáo ngoài nào. Dữ liệu chỉ được xử lý trên:
- **Google Firebase (Google LLC):** Cung cấp hạ tầng xác thực ẩn danh (*Firebase Authentication*), cơ sở dữ liệu đám mây (*Cloud Firestore*) và thống kê sử dụng (*Google Analytics for Firebase*). Bạn có thể tham khảo chính sách của Google tại: https://policies.google.com/privacy
- **Hệ thống Máy chủ Nhật ký Trận đấu của `[COMPANY_LEGAL_NAME]`:** Lưu trữ nhật ký thao tác trận đấu ẩn danh để phục vụ phân tích kỹ thuật và huấn luyện AI Bot nội bộ.

Chúng tôi chỉ tiết lộ dữ liệu khi có yêu cầu pháp lý bắt buộc từ cơ quan nhà nước có thẩm quyền theo quy định của pháp luật.

---

## 4. Bảo mật và Lưu trữ Dữ liệu

- **Mã hóa khi truyền tải:** Toàn bộ dữ liệu truyền từ thiết bị của bạn tới Google Firebase và máy chủ của chúng tôi đều được mã hóa qua giao thức bảo mật **HTTPS / TLS**.
- **Thời gian lưu trữ:** Dữ liệu gắn với mã `User ID` ẩn danh được lưu trữ trong suốt thời gian bạn còn sử dụng Trò chơi hoặc tối đa **`[RETENTION_PERIOD_E.G._24_MONTHS]`** kể từ lần hoạt động cuối cùng, trừ khi bạn gửi yêu cầu xóa sớm hơn. Sau thời hạn này, dữ liệu sẽ được xóa hoặc tổng hợp ẩn danh hoàn toàn.

---

## 5. Quyền của Người dùng và Cơ chế Xóa Tài khoản / Dữ liệu

Bạn có toàn quyền kiểm soát dữ liệu gắn với thiết bị của mình:
1. **Xóa trực tiếp trong Trò chơi:** Mở mục **Cài đặt (Settings) -> Quyền riêng tư / Xóa dữ liệu tài khoản** `[CONFIRM_IN_APP_MENU_PATH]` để xóa vĩnh viễn tài khoản định danh ẩn danh (`User ID`), hồ sơ thiết bị, nhật ký trận đấu liên quan và toàn bộ dữ liệu lưu cục bộ.
2. **Yêu cầu xóa dữ liệu qua Web / Email (ngay cả khi đã gỡ cài đặt Trò chơi):** Truy cập biểu mẫu tại **`[DATA_DELETION_REQUEST_URL]`** hoặc gửi email tới **`[PRIVACY_CONTACT_EMAIL]`** kèm theo mã `User ID` hiển thị trong mục Cài đặt của bạn. Chúng tôi sẽ xác nhận và hoàn tất xóa dữ liệu trên máy chủ trong vòng **`[DELETION_SLA_E.G._30_DAYS]`** ngày làm việc.
3. **Đặt lại hoặc tắt Mã quảng cáo (`Advertising ID`):** Bạn có thể xóa hoặc đặt lại Mã quảng cáo bất kỳ lúc nào trong phần **Cài đặt của Android -> Google -> Quyền riêng tư & bảo mật -> Quảng cáo**.

---

## 6. Quyền Riêng tư của Trẻ em

Trò chơi được thiết kế dành cho đối tượng người chơi từ **`[MINIMUM_AGE_E.G._13]` tuổi trở lên** và không chủ đích thu thập thông tin định danh cá nhân của trẻ em dưới 13 tuổi (hoặc độ tuổi tối thiểu theo quy định pháp luật tại quốc gia sở tại). Nếu phụ huynh hoặc người giám hộ phát hiện trẻ em gửi thông tin cho chúng tôi, vui lòng liên hệ **`[PRIVACY_CONTACT_EMAIL]`** để chúng tôi xóa bỏ kịp thời.

---

## 7. Thay đổi Chính sách và Thông tin Liên hệ

Chúng tôi có thể cập nhật Chính sách Quyền riêng tư này khi bổ sung tính năng mới hoặc theo yêu cầu pháp luật. Phiên bản mới nhất sẽ luôn được công bố tại địa chỉ URL chính thức của chính sách này kèm ngày cập nhật.

Mọi câu hỏi hoặc yêu cầu liên quan đến quyền riêng tư, vui lòng liên hệ:
- **Đơn vị:** `[COMPANY_LEGAL_NAME]`
- **Email:** `[PRIVACY_CONTACT_EMAIL]`
- **Website:** `[COMPANY_WEBSITE_URL]`

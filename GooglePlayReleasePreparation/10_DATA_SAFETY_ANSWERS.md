# 10 — GOOGLE PLAY CONSOLE DATA SAFETY & ADVERTISING ID ANSWERS (DRAFT)

> **HƯỚNG DẪN SỬ DỤNG:**
> Bộ câu trả lời dưới đây được đối chiếu trực tiếp từ mã nguồn thực tế (`FirebaseTelemetryService.cs`, `FirebaseMatchLogReporter.cs`, `PveLogServerSink.cs` và bộ SDK `Firebase Auth / Analytics / Firestore 14.2.0`) theo đúng cấu trúc biểu mẫu **App content -> Data safety** và **App content -> Advertising ID** trên Google Play Console.
> - **TUYỆT ĐỐI KHÔNG** chọn *"No, my app does not collect or share any of the required user data types"*, vì trình quét tự động của Google Play phát hiện `libFirebaseCppAnalytics.so`, `libFirebaseCppAuth.so`, `libFirebaseCppFirestore.so` và quyền `AD_ID` sẽ từ chối bản nộp ngay lập tức nếu khai báo sai.
> - Các mục đánh dấu `[CONFIRM_AFTER_P0_05]` giả định nhóm đã triển khai cơ chế **Yêu cầu xóa tài khoản/dữ liệu (`Account & Data Deletion`)** theo `P0-05` trước khi bấm gửi duyệt.

---

## Phần 1 — Biểu mẫu `Advertising ID` (App Content -> Advertising ID)

*(Áp dụng nếu giữ nguyên cấu hình `Firebase Analytics 24.0.0` hiện tại có quyền `com.google.android.gms.permission.AD_ID`)*

1. **Does your app use Advertising ID?**
   - Trả lời: **`Yes`**
2. **Why does your app need to use Advertising ID? (Select all that apply)**
   - `[x]` **App functionality** *(Không tích nếu chỉ dùng cho phân tích; chỉ tích mục bên dưới)* -> Khuyến nghị chuẩn cho Firebase Analytics không chạy quảng cáo:
   - `[x]` **Analytics** *(BẮT BUỘC TÍCH)*
   - `[ ]` Advertising or marketing *(KHÔNG TÍCH — trừ khi doanh nghiệp chạy chiến dịch Google Ads App Campaigns gắn với Firebase Analytics; nếu doanh nghiệp có chạy UA Ads thì tích thêm mục này)*
   - `[ ]` Fraud prevention, security, and compliance
   - `[ ]` Personalization
   - `[ ]` Account management

*(Lưu ý: Nếu ở nhánh `release/google-play` nhóm chọn gỡ hoàn toàn quyền `AD_ID` bằng `tools:node="remove"`, thì đổi câu 1 thành **`No`**).*

---

## Phần 2 — Câu hỏi Tổng quan `Data Safety` (Overview Questions)

| Câu hỏi trên Google Play Console | Câu trả lời | Căn cứ Kỹ thuật |
|---|---|---|
| **Does your app collect or share any of the required user data types?** | **`Yes`** | Ứng dụng truyền `user_id` ẩn danh, thông tin thiết bị (`deviceModel`, `OS`), sự kiện Analytics, `AD_ID` và nhật ký thao tác trận đấu về Firebase & VPS Server. |
| **Is all of the user data collected by your app encrypted in transit?** | **`Yes`** | Mọi kết nối tới Firebase và VPS Log Server đều sử dụng HTTPS / TLS (`targetSdkVersion 36` chặn HTTP cleartext mặc định). |
| **Which of the following methods of account creation does your app support?** | *(Xem ghi chú bên dưới)* | Game tự động khởi tạo phiên định danh ẩn danh qua `FirebaseAuth.SignInAnonymouslyAsync()` (không dùng Username/Password, không dùng OAuth Google/Facebook). Nếu Play Console yêu cầu khai báo vì có lưu hồ sơ gắn với UID trên server, chọn phương thức tương ứng hoặc cung cấp URL xóa dữ liệu. |
| **Do you provide a way for users to request that their data is deleted?** | **`Yes`** `[CONFIRM_AFTER_P0_05]` | Sau khi triển khai `P0-05`, điền **Delete account / data URL** trỏ tới trang hướng dẫn & biểu mẫu yêu cầu xóa dữ liệu theo `User ID` trên website của doanh nghiệp. |

---

## Phần 3 — Danh sách Các Loại Dữ liệu Cụ thể Cần Tích Chọn (Data Types)

Chỉ tích chọn **4 nhóm dữ liệu thực sự được thu thập** dưới đây (tất cả các nhóm khác như *Name, Email, Phone, Precise Location, Photos, Contacts, Audio, Financial Info, Health, Messages* đều để **KHÔNG TÍCH**):

| Category (Nhóm) | Data Type (Loại dữ liệu cụ thể) | Collected? | Shared? | Ephemeral? | Required or Optional? | Purposes (Mục đích sử dụng) |
|---|---|---|---|---|---|---|
| **1. Location** | **Approximate location** *(Vị trí gần đúng — do Firebase Analytics tự suy luận vùng/quốc gia từ địa chỉ IP)* | **`Yes`** | **`No`** | `No` | **Required** *(tự động khi kết nối)* | `Analytics` |
| **2. Personal info** | **User IDs** *(Mã `user_id` ẩn danh do Firebase Anonymous Auth cấp / `dev_<hex>` cục bộ)* | **`Yes`** | **`No`** | `No` | **Required** | `App functionality`, `Analytics` |
| **3. App activity** | **App interactions** *(Lượt chuyển màn hình `screen_view`, bắt đầu/kết thúc trận, thao tác điều khiển trong trận `Start/Action/End`)* | **`Yes`** | **`No`** | `No` | **Required** | `App functionality`, `Analytics` *(bao gồm cải thiện chất lượng gameplay & huấn luyện AI Bot)* |
| **3. App activity** | **Other actions** *(Điểm số trận đấu `score`, chỉ số nhân vật trong trận `atk/def/speed/jump` gửi trong gói `Start/End`)* | **`Yes`** | **`No`** | `No` | **Required** | `App functionality`, `Analytics` |
| **4. App info and performance** | **Diagnostics** *(Thời gian phiên chạy, phiên bản ứng dụng, phiên bản Unity, trạng thái hoạt động)* | **`Yes`** | **`No`** | `No` | **Required** | `Analytics`, `App functionality` |
| **5. Device or other IDs** | **Device or other IDs** *(Firebase App-Instance ID, Google Advertising ID `AD_ID`, mã model thiết bị `SystemInfo.deviceModel` & hệ điều hành `operatingSystem`)* | **`Yes`** | **`No`** | `No` | **Required** | `Analytics`, `App functionality` |

*(Ghi chú về Crash logs: Hiện tại game **chưa** cài `Firebase Crashlytics`, nên mục **Crash logs** để trống — trừ khi sau này nhóm thêm Crashlytics thì tích thêm `App info and performance -> Crash logs -> Collected: Yes, Shared: No, Purpose: Analytics`).*

---

## Phần 4 — Giải thích Lý do Khai báo `Shared = No`

Theo định nghĩa chính thức của **Google Play Data Safety**:
- Việc truyền dữ liệu từ ứng dụng tới **Nhà cung cấp dịch vụ (Service Providers)** xử lý dữ liệu thay mặt cho Nhà phát triển theo hợp đồng (như **Google Firebase / Google Cloud Firestore / Google Analytics for Firebase** ở chế độ tắt chia sẻ dữ liệu thương mại chéo, và máy chủ VPS MongoDB thuộc quyền quản lý trực tiếp của nhóm phát triển/doanh nghiệp) **được tính là `Collected = Yes`, `Shared = No`**.
- Doanh nghiệp cần kiểm tra trong **Firebase Console -> Project Settings -> Integrations / Data Sharing** để đảm bảo không bật chuyển tiếp dữ liệu cá nhân cho bên thứ ba ngoài phạm vi phân tích nội bộ (hoặc nếu doanh nghiệp liên kết Google Ads để chạy quảng cáo tiếp thị lại, cần chuyển mục `Device or other IDs` & `App interactions` sang `Shared = Yes` với mục đích `Advertising or marketing`).

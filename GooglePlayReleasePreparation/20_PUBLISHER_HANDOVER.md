# 20 — PUBLISHER HANDOVER PACKAGE (GOOGLE PLAY CONSOLE ORGANIZATION)

Tài liệu này tổng hợp **những công việc và quyết định thuộc thẩm quyền riêng của Pháp nhân Doanh nghiệp** sở hữu tài khoản **Google Play Console Organization** (tài khoản đã xác minh danh tính tổ chức / D-U-N-S và từng phát hành ứng dụng).

---

## 1. Trách nhiệm Pháp nhân & Cấu hình Tài khoản Organization

1. **Kiểm tra Trạng thái Xác minh Tài khoản Tổ chức (Google Play Developer Verification):**
   - Đảm bảo hồ sơ pháp nhân Organization trên Play Console đang ở trạng thái **Verified** (tên pháp nhân, địa chỉ công khai, số điện thoại xác minh và email hỗ trợ hiển thị trên Google Play Store đều còn hiệu lực).
2. **Tạo Ứng dụng Mới trên Google Play Console:**
   - Default language: `English (United States) – en-US` (kèm bản dịch `Vietnamese – vi-VN`).
   - App or game: **`Game`** | Free or paid: **`Free`** *(lưu ý: ứng dụng đã chọn `Free` trên Google Play sẽ không thể đổi sang `Paid` sau khi xuất bản)*.
   - **Play App Signing:** Chọn **Google-generated App Signing key** và tải chứng chỉ **App signing key certificate (`SHA-1` & `SHA-256`)** gửi lại cho Developer để khai báo vào Firebase Console (`04_KEYSTORE_AND_SIGNING_GUIDE.md`).

---

## 2. Hạ tầng Web & Đám mây Doanh nghiệp Cần Cung cấp

Trước khi Developer chạy giai đoạn xuất bản `.aab` cuối cùng, doanh nghiệp cần cung cấp **5 đầu mục hạ tầng** sau:

| STT | Đầu mục Hạ tầng | Yêu cầu Cụ thể | Dùng tại Tài liệu |
|---:|---|---|---|
| 1 | **URL Chính sách Quyền riêng tư (`HTTPS`)** | Đăng tải nội dung đã duyệt từ `11_PRIVACY_POLICY_VI.md` và `12_PRIVACY_POLICY_EN.md` lên tên miền chính thức của công ty (ví dụ `https://<company-domain>/privacy/<game-slug>`), không chặn bot Google, không dùng file PDF tải về hay Google Docs tạm. | Play Console -> *Privacy policy* & nút mở trong Settings của Game (`P0-05`) |
| 2 | **URL Yêu cầu Xóa Tài khoản / Dữ liệu (`HTTPS`)** | Trang web/biểu mẫu trên tên miền công ty cho phép người chơi nhập `User ID` (hiển thị trong Settings của game) để yêu cầu xóa toàn bộ dữ liệu máy chủ mà không cần cài lại ứng dụng. | Play Console -> *Data safety -> Delete account/data URL* (`P0-05`) |
| 3 | **Tệp `app-ads.txt` (Chỉ khi sau này gắn quảng cáo)** | Phiên bản v1.0 hiện **không** gắn quảng cáo nên chưa bắt buộc; tuy nhiên đảm bảo Website URL khai báo trên Store Listing là tên miền thuộc sở hữu chính thức của doanh nghiệp. | Play Console -> *Store settings* |
| 4 | **Quyền Sở hữu Dự án Firebase Chính thức** | Khuyến nghị tạo 1 dự án Firebase mới trên tài khoản Google Workspace của doanh nghiệp (thay vì dùng project cá nhân `the-spike-99bb9` thời làm đồ án), đăng ký Package Name mới, bật **Anonymous Auth**, **Cloud Firestore** (với Security Rules chặn đọc/ghi chéo `request.auth.uid`), **Google Analytics**, và xuất tệp `google-services.json` gửi cho Developer. | `06_BRANDING_REPLACEMENT_PLAN.md` |
| 5 | **Quyết định về Máy chủ VPS Thu thập Log AI (`pve-log-server`)** | Chọn **1 trong 2 phương án**:<br>• **Phương án A (Đơn giản & An toàn nhất cho bản v1.0 Store):** Tắt kênh gửi song song về VPS `103.77.208.216:8443` trên bản thương mại (chỉ giữ Firebase Analytics + Firestore có bảo vệ bằng Firebase Auth UID).<br>• **Phương án B (Giữ thu thập về VPS):** Cấp tên miền HTTPS có chứng chỉ CA hợp lệ (Let's Encrypt / Cloudflare) thay cho IP thô tự ký và xác thực bằng Firebase ID Token thay cho `X-API-Key` tĩnh trong APK. | `P0-03`, `P1-03` |

---

## 3. Hồ sơ Khai báo Mục `App Content` trên Google Play Console

Doanh nghiệp sử dụng trực tiếp các tài liệu trong bộ hồ sơ này để hoàn tất 10 mục khai báo bắt buộc trên Play Console:

1. **Privacy policy:** Điền URL chính thức đã đăng từ `11_PRIVACY_POLICY_VI.md` / `12_PRIVACY_POLICY_EN.md`.
2. **App access:** Chọn *"All functionality in my app is available without any access restrictions"* + tham chiếu `17_REVIEWER_INSTRUCTIONS.md`.
3. **Ads:** Chọn **`No, my app does not contain ads`** (game hoàn toàn không hiển thị quảng cáo).
4. **Content ratings (IARC):** Điền bảng câu hỏi IARC cho danh mục **Game / Sports**:
   - Không bạo lực máu me, không tình dục, không ngôn từ thô tục, không chất kích thích.
   - Không tương tác trực tuyến/chat/chia sẻ vị trí giữa những người chơi.
   - Không mua vật phẩm bằng tiền thật (No real-money purchases), không đổi thưởng tiền thật.
5. **Target audience and content:** Chọn nhóm tuổi **`13–15`, `16–17`, `18 and over`**. Tuyệt đối **KHÔNG** chọn dưới `13` tuổi; trả lời **`No`** với câu hỏi *"Could your store listing unintentionally appeal to children?"*.
6. **News apps / COVID-19 / Health / Financial features / Government apps:** Chọn **`No` / None** cho tất cả.
7. **Data safety:** Nhập chính xác từng ô theo `10_DATA_SAFETY_ANSWERS.md`.
8. **Advertising ID:** Chọn **`Yes` -> `Analytics`** theo Phần 1 của `10_DATA_SAFETY_ANSWERS.md` (trừ khi đã gỡ quyền `AD_ID` khỏi Manifest).

---

## 4. Lộ trình Phát hành Khuyến nghị trên Tài khoản Organization

Mặc dù tài khoản **Organization** (khác với tài khoản Personal mới lập sau 11/2023) **không bị bắt buộc** điều kiện `12–20 testers trong 14 ngày`, quy trình chuẩn an toàn vẫn là **3 bước**:

1. **Bước 1 — `Internal Testing` (1–2 ngày):**
   - Tải lên `<app-release>.aab` + `*.symbols.zip`.
   - Kiểm tra báo cáo tự động **Pre-launch report** và xác nhận huy hiệu **`16 KB page size: Supported`** màu xanh trên Play Console.
   - Cài đặt trực tiếp từ link Google Play Internal Testing xuống 2–3 máy Android thật để test luồng Play App Signing cuối cùng.
2. **Bước 2 — Chọn Quốc gia / Vùng lãnh thổ (`Countries / Regions`):**
   - Chỉ bật **`Vietnam`** khi doanh nghiệp đã hoàn tất hồ sơ pháp lý theo `19_VIETNAM_PUBLISHING_CHECKLIST.md` (`Nghị định 147/2024/NĐ-CP`).
3. **Bước 3 — `Production` (Staged Rollout `20% -> 50% -> 100%`):**
   - Gửi duyệt bản Production với tỉ lệ mở dần (`Staged rollout 20%`) để theo dõi chỉ số **Android Vitals (Crash rate `< 1.09%`, ANR rate `< 0.47%`)** trong 48 giờ đầu trước khi nâng lên `100%`.

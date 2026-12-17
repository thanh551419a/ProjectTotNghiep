# 09 — PRIVACY & END-TO-END DATA FLOW AUDIT (PHASE 4)

Tài liệu này mô tả chính xác **100% luồng dữ liệu thực tế** đang vận hành trong mã nguồn C# (`Assets/Scripts/Telemetry/`, `Assets/Scripts/Meta/Data/`) và cấu hình SDK gốc (`Firebase 14.2.0`), làm căn cứ pháp lý và kỹ thuật cho **Google Play Data Safety** (`10_DATA_SAFETY_ANSWERS.md`) và **Privacy Policy** (`11_PRIVACY_POLICY_VI.md`, `12_PRIVACY_POLICY_EN.md`).

---

## 1. Sơ đồ Kiến trúc Luồng Dữ liệu Thực tế

```mermaid
flowchart LR
    subgraph Device["Thiết bị Người chơi (Android Client)"]
        Sim["C++20 Core (60 Hz PhysicsTick)"]
        Save["Local JSON & PlayerPrefs\n(player_data.json, settings_config.json)"]
        FBService["FirebaseTelemetryService.cs"]
        FBReporter["FirebaseMatchLogReporter.cs\n(Spool: pending_match_logs/)"]
        PveSink["PveLogServerSink.cs\n(Spool: pending_pve_server_logs/)"]
    end

    subgraph GoogleCloud["Google Firebase (the-spike-99bb9)"]
        FBAuth["Firebase Anonymous Auth\n(Cấp Server UID duy nhất)"]
        FBAnalytics["Firebase Analytics\n(Events + AD_ID + App Instance ID)"]
        Firestore["Cloud Firestore\nusers/{uid} & matches/{match_doc}"]
    end

    subgraph EnterpriseVPS["Backend Log Server (VPS 103.77.208.216:8443)"]
        JavaAPI["HTTPS LogApiServer\nPOST /api/v1/logs (TLS SHA-256 Pin)"]
        Mongo["MongoDB (pve_logs)\nmatch.<user_id>.<match_id>"]
        AITrain["Offline AI Training Pipeline\n(Decision Tree / Random Forest / DAgger)"]
    end

    Sim -->|"PhysicsTick, Stats, Actions, Score"| FBReporter
    FBService <-->|"HTTPS/TLS"| FBAuth
    FBService -->|"HTTPS/TLS"| FBAnalytics
    FBService -->|"HTTPS/TLS"| Firestore
    FBReporter -->|"HTTPS/TLS (Flush mỗi 1000 event frames + End)"| Firestore
    FBReporter -->|"Fan-out cùng gói Start / Action / End"| PveSink
    PveSink -->|"HTTPS/TLS + X-API-Key"| JavaAPI
    JavaAPI --> Mongo
    Mongo -->|"Trích xuất offline"| AITrain
```

---

## 2. Kiểm kê Chi tiết Từng Thành phần Dữ liệu Thu thập & Truyền tải

### 2.1. Định danh Người dùng (`user_id` & `match_id`)
- **Firebase Anonymous Authentication (`FirebaseTelemetryService.cs:L229-L277`):**
  - Ngay khi khởi động game (`[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]`), client tự động gọi `auth.SignInAnonymouslyAsync()` mà không yêu cầu người chơi nhập tên, email, số điện thoại hay tài khoản mạng xã hội.
  - Máy chủ Firebase cấp một chuỗi định danh ngẫu nhiên bền vững `user_id` (`FirebaseUser.UserId`, khớp `^[A-Za-z0-9_-]{1,64}$`).
  - Client lưu đệm `user_id` tại `Application.persistentDataPath/firebase_identity.json` và `PlayerPrefs["spike.firebase.cached_server_uid"]`.
  - Trường hợp ngoại tuyến quá `10s` khi gửi log sang VPS (`PveLogServerSink.cs:L440-L472`), client sinh mã định danh thiết bị cục bộ tạm thời `dev_<24_hex>` lưu tại `persistentDataPath/pve_local_identity.json`.
- **Mã trận đấu (`match_id` — `FirebaseMatchLogReporter.cs:L458-L473`):**
  - Sinh phía client mỗi khi bắt đầu trận: `<sanitized_user_id>_<yyyyddMM>_<HHmmssfff>` (giới hạn `<= 64` ký tự).

### 2.2. Thông tin Thiết bị & Chẩn đoán gửi lên Cloud Firestore (`users/{user_id}`)
Tại `FirebaseTelemetryService.cs:L304-L372` (`UpsertFirestoreUserDocumentAsync`), các trường sau **rời khỏi thiết bị** và ghi vào collection `users/{user_id}` trên Cloud Firestore:
- `user_id`: UID ẩn danh do Firebase Auth cấp.
- `platform`: `Application.platform` (ví dụ `Android`).
- `app_version`: `Application.version` (`1.0`).
- `unity_version`: `Application.unityVersion` (`6000.5.8f1`).
- `device_model`: `SystemInfo.deviceModel` (hãng và mã model điện thoại, ví dụ `Samsung SM-S918B`).
- `operating_system`: `SystemInfo.operatingSystem` (phiên bản Android & kernel).
- `system_language`: `Application.systemLanguage` (ngôn ngữ máy).
- `created_at_utc`, `last_active_utc`: Dấu thời gian hoạt động.
- `last_scene`: Tên Scene hiện tại người chơi đang mở.

### 2.3. Sự kiện Hành vi & Quảng cáo Định danh (`Firebase Analytics`)
Tại `FirebaseTelemetryService.cs:L221, L279-L410` và SDK `com.google.firebase:firebase-analytics:24.0.0`:
- **Sự kiện ứng dụng chủ động gửi:**
  - `login` (method: `anonymous`), `SetUserId(user_id)`, User Properties (`app_platform`, `app_version`).
  - `screen_view` mỗi khi chuyển Scene (`MainMenu`, `PvECampaign`, `PvPArena`, `ShopScouting`, `GameplayStage`, ...).
  - `match_start` (`match_id`, `match_mode`, `scene_name`, `stage_id`).
  - `match_end` (`match_id`, `match_mode`, `player_score`, `bot_score`, `outcome`).
- **Dữ liệu SDK Firebase Analytics tự động thu thập theo tài liệu chính thức của Google:**
  - **App-instance ID** và **Google Advertising ID (`com.google.android.gms.permission.AD_ID`)** (nếu không bị gỡ quyền trong Manifest và người dùng chưa xóa Ad ID trong cài đặt Android).
  - Thông tin phiên sử dụng (thời lượng mở ứng dụng, lần mở đầu tiên, cập nhật ứng dụng).
  - Vị trí địa lý ước lượng mức quốc gia/thành phố suy ra từ địa chỉ IP kết nối (game **không** xin quyền GPS `ACCESS_FINE_LOCATION` hay `ACCESS_COARSE_LOCATION`).

### 2.4. Nhật ký Gameplay Từng Khung hình Vật lý (`Start`, `Action`, `End` Packets)
Tại `FirebaseMatchLogReporter.cs` và `PveLogServerSink.cs`, dữ liệu trận đấu được gửi đồng thời tới **Cloud Firestore (`matches/{doc_id}`)** và **Backend VPS (`POST https://103.77.208.216:8443/api/v1/logs` -> MongoDB `pve_logs`, collection `match.<user_id>.<match_id>`)**:
1. **`Start` Packet:** `user_id`, `match_id`, chỉ số 4 thuộc tính `{atk, def, speed, jump}` của `Player` và `Bot` (kèm siêu dữ liệu `mode`, `scene_name`, `stage_id`, `started_at_utc` bên phía Firestore).
2. **`Action` Packet (Event-only Frame Batching):**
   - Chỉ ghi nhận các khung hình vật lý (`PhysicsTick` `60 Hz`, loại bỏ hoàn toàn các tick đóng băng slow-motion) mà tại đó `Player` hoặc `Bot` có thao tác di chuyển (`Left` / `Right`) hoặc hành động kỹ năng (`Jump`, `Bump`, `Set`, `Serve`, `PrepareAttackServe`, `LaunchAttackServe`, `SpikeLight`, `SpikeMedium`, `SpikeStrong`, `Slide`, ...).
   - Đóng gói tối đa `1,000` frames mỗi batch (`< 1 MB`), gửi liên tục trong trận và xả phần dư cùng gói `End`.
   - Nếu mất mạng, dữ liệu được lưu tạm trong `persistentDataPath/pending_match_logs/` và `persistentDataPath/pending_pve_server_logs/` (tối đa `60` tệp chờ retry tự động).
3. **`End` Packet:** `user_id`, `match_id`, tỉ số cuối cùng `Player.score`, `Bot.score` (kèm `end_reason` bên Firestore).

### 2.5. Huấn luyện Mô hình AI & Phân phối Mô hình AI
- **Huấn luyện AI (Offline Server-Side):** Các bản ghi `Start / Action / End` trong MongoDB (`pve_logs`) được trích xuất ngoại tuyến phục vụ nghiên cứu và huấn luyện mô hình học máy bắt chước hành vi thi đấu bóng chuyền (Decision Tree / Random Forest / DAgger). Dữ liệu này hoàn toàn là thao tác nút bấm và chỉ số nhân vật trong trận, không chứa tên thật, giọng nói, hình ảnh hay danh bạ của người chơi.
- **Phân phối Mô hình AI (Hiện trạng Runtime):** Trong mã nguồn nhánh phát hành hiện tại, **chưa có luồng tải mô hình AI động từ Server về thiết bị**; Bot trong trận đang chạy trực tiếp bằng thuật toán C++ tất định bên trong `libSpikeCrossCore.so`.
- **Crash Logs:** Dự án hiện **không** tích hợp `Firebase Crashlytics` (chỉ có thông tin chẩn đoán crash/ANR cơ bản do hệ điều hành Android / Google Play Services tự thu thập cho Google Play Console Vitals).

### 2.6. Dữ liệu Lưu trữ Thuần Cục bộ (Không Rời Khỏi Thiết bị)
Lưu tại `Application.persistentDataPath` và `PlayerPrefs`:
- `player_data.json`: Vàng, Kim cương, Điểm kinh nghiệm, danh sách nhân vật mở khóa, cấp độ nâng cấp, sao vượt ải PvE, lịch sử chiêu mộ Gacha, trạng thái đặt cọc trận PvP đang dở.
- `settings_config.json` & `PlayerPrefs`: Âm lượng BGM/SFX, ngôn ngữ `VI/EN`, bật/tắt Spike Assist, vị trí/kích thước tùy chỉnh các nút bấm cảm ứng trên màn hình.

---

## 3. Đánh giá Tuân thủ Mã hóa, Chia sẻ, Lưu trữ, Đồng ý & Xóa Dữ liệu

| Tiêu chí Chính sách Google Play | Hiện trạng Thực tế trong Codebase | Đánh giá & Hành động Cần thiết |
|---|---|---|
| **Mã hóa khi truyền (Encryption in Transit)** | 100% lưu lượng rời thiết bị đều đi qua **HTTPS / TLS** (Firebase SDK dùng Google TLS; `PveLogServerSink` dùng `https://...:8443` với `PinnedSha256CertificateHandler`; Android `targetSdk 36` chặn mặc định HTTP cleartext). | **ĐẠT (`YES`)** *(Lưu ý `P1-03`: cần chuyển VPS sang domain TLS CA chuẩn và bỏ file local API key trước khi phát hành).* |
| **Chia sẻ dữ liệu cho bên thứ ba (Data Sharing)** | Dữ liệu chỉ truyền về hạ tầng của chính đơn vị vận hành ứng dụng (Google Firebase đóng vai trò **Service Provider** xử lý dữ liệu theo ủy quyền và VPS MongoDB nội bộ). Không bán dữ liệu, không gắn SDK mạng quảng cáo bên thứ ba. | **KHÔNG CHIA SẺ (`No data shared with third parties`)** theo định nghĩa Data Safety của Google Play. |
| **Thời gian lưu trữ (Retention Period)** | Mã nguồn client và tài liệu server hiện **chưa quy định tự động xóa (TTL)** trên Firestore `users`/`matches` và MongoDB `pve_logs`. | **CẦN DOANH NGHIỆP XÁC NHẬN** thời hạn lưu trữ chính thức (ví dụ: lưu trong thời gian tài khoản hoạt động hoặc ẩn danh hóa sau `12–24` tháng) để ghi vào Privacy Policy. |
| **Cơ chế Đồng ý của Người dùng (Consent) & Liên kết Privacy Policy** | `FirebaseTelemetryService` tự động khởi chạy ngay tại `RuntimeInitializeOnLoadMethod(AfterSceneLoad)` trước khi hiển thị bất kỳ thông báo nào; màn hình Settings chưa có nút mở **Privacy Policy**. | **THIẾU (`P0-05`):** Bắt buộc bổ sung nút mở URL Privacy Policy trong Settings / màn hình chào mừng lần đầu. |
| **Yêu cầu Xóa Tài khoản & Xóa Dữ liệu (`Account & Data Deletion`)** | Mặc dù đăng nhập ẩn danh, ứng dụng vẫn tạo `FirebaseAuth` account (`UID`) và gắn hồ sơ + lịch sử trận đấu trên máy chủ (`Firestore` & `MongoDB`). Hiện **chưa có** nút xóa tài khoản/dữ liệu trong game và **chưa có** biểu mẫu web yêu cầu xóa dữ liệu từ bên ngoài ứng dụng. | **VI PHẠM BLOCKING (`P0-05`):**<br>1. Bổ sung mục **"Hiển thị User ID & Xóa Tài khoản / Dữ liệu"** trong Settings (xóa doc Firestore/VPS + gọi `FirebaseAuth.CurrentUser.DeleteAsync()` + xóa save cục bộ).<br>2. Cung cấp **URL biểu mẫu Web công khai** của doanh nghiệp để người chơi đã gỡ game có thể yêu cầu xóa dữ liệu theo `User ID` (hoặc khai báo rõ quy trình trên Play Console). |
| **Trẻ em & Độ tuổi Mục tiêu (`Target Audience & Families Policy`)** | Game thu thập `AD_ID` qua Firebase Analytics và truyền telemetry liên tục, đồng thời có cơ chế Gacha + cược Kim cương ảo trong Đấu trường. | **KHÔNG ĐĂNG KÝ CHƯƠNG TRÌNH FAMILIES / TRẺ EM DƯỚI 13 TUỔI.** Đặt `Target Audience` trên Play Console từ **`13–15`, `16–17`, `18+` trở lên** (tuyệt đối không tích các nhóm tuổi dưới `13`). |

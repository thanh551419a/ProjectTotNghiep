# 11 — PRODUCTION CONFIGURATION, LIVE DEBUGGER & FIREBASE DEBUGVIEW GUIDE

> **QUY TẮC BẢO MẬT:** Không ghi bất kỳ khóa API, Bearer Token hay thông tin mật khẩu thật vào kho Git. Tài liệu này hướng dẫn quy trình chuyển từ chế độ `Development / DebugOnly` sang `Production` khi nhận bộ thông số chính thức từ doanh nghiệp.

---

## 1. Bảng Cấu hình `TrackingLogConfig.asset` (`Assets/Resources/TrackingLogConfig.asset`)

Tạo bằng công cụ chính thức **`Window > Tracking Log SDK > Open or Create Config (ScriptableObject)`**:

| Trường Cấu hình (`TrackingConfigAsset`) | Giá trị Giai đoạn Development (Phase 2) | Giá trị Giai đoạn Production (Khi Doanh nghiệp Bàn giao) |
|---|---|---|
| `EndpointUrl` | Để nguyên mặc định SDK (không gọi vì HTTP tắt) | **`[COMPANY_TRACKING_ENDPOINT_URL]`** |
| `ApiKey` | `""` (Rỗng) | Nạp lúc build CI / cấu hình Release (không commit vào Git công khai) |
| `ApiKeyHeader` | `"X-API-Key"` | `"X-API-Key"` *(hoặc theo chuẩn backend doanh nghiệp)* |
| `BearerToken` | `""` (Rỗng) | `""` *(hoặc điền nếu doanh nghiệp dùng Bearer Auth thay API Key)* |
| `RequestTimeoutSeconds` | `10` | `10` |
| `GameId` | `""` (Đợi doanh nghiệp cấp) | **`[COMPANY_ASSIGNED_GAME_ID]`** |
| `GameVersion` | `""` (Tự động lấy `Application.version`) | `""` (Tự động đồng bộ `PlayerSettings.bundleVersion`) |
| `BuildId` | `""` (Đợi quy ước doanh nghiệp) | **`[RELEASE_BUILD_ID]`** (ví dụ `vc1_prod`) |
| `Type` | `0` | Theo hướng dẫn doanh nghiệp (`0` mặc định) |
| `Collection` | `""` (Để trống để dùng `SessionCollection`/`LevelCollection`) | Điền nếu doanh nghiệp yêu cầu gom chung 1 collection |
| `SessionAction` / `SessionCollection` | `"session_track"` / `"session_track"` | `"session_track"` / `"session_track"` |
| `LevelAction` / `LevelCollection` | `"level_track"` / `"level_track"` | `"level_track"` / `"level_track"` |
| `IncludeCollectionField` | `true` | `true` |
| `IncludeActionField` | `true` | `true` |
| `IncludeUserField` | `true` | `true` |
| `PayloadFormat` | `Flat` (`0`) | `Flat` (`0`) |
| `AutoGenerateAnonymousUserId` | `true` | `true` |
| `InProgressIntervalSeconds` | `5` | `5` |
| `InProgressDeltaEventsOnly` | `true` | `true` |
| `AutoStartSession` | `true` | `true` |
| `AutoPauseOnFocusLost` | `true` | `true` |
| `AutoLogPauseEvents` | `false` *(Adapter tự ghi `pause`/`resume` chuẩn định dạng)* | `false` |
| `PersistAttemptCounts` | `true` | `true` |
| `MaxQueueSize` / `MaxRetryCount` / `InitialRetryDelaySeconds` | `500` / `5` / `2` | `500` / `5` / `2` |
| `EnableOfflinePersistence` | `true` | `true` |
| `EnableHttpTransport` | **`false`** *(Chặn tuyệt đối gửi HTTP khi dev)* | **`true`** |
| `EnableConsoleTransport` | **`true`** | **`false`** *(Tắt log Console trên bản Store)* |
| `EnableFileTransport` | `false` | `false` |
| `KeepRecentHistoryCount` | `100` | `20` *(hoặc `0` trên bản Store)* |

---

## 2. Cấu hình Firebase Doanh nghiệp (`FirebaseAnalyticsConfig`) & Đăng ký GA4 Custom Definitions

### 2.1. Quy trình Nhận & Thay `google-services.json` Doanh nghiệp
1. Nhận tệp `google-services.json` chính thức từ Firebase Project của doanh nghiệp (đã khớp `package_name` thương mại mới và đã thêm `SHA-1` / `SHA-256` của Upload Key + Google Play App Signing).
2. Ghi đè vào `Assets/google-services.json` (và để plugin Firebase Editor tái sinh `Assets/Plugins/Android/FirebaseApp.androidlib/res/values/google-services.xml`; xóa tệp cũ `Assets/StreamingAssets/google-services-desktop.json`).
3. Chuyển `FirebaseAnalyticsConfig.Mode` từ `DebugOnly` sang **`Production`**.

### 2.2. Danh sách Custom Dimensions & Custom Metrics Cần Đăng ký trên Google Analytics 4 (Firebase Console -> Custom definitions)

Để xem được biểu đồ phân rã trên bảng điều khiển GA4 của doanh nghiệp, Admin Firebase đăng ký các trường sau ở phạm vi **Event-scoped**:

- **Custom Dimensions (`Event scope`):**
  1. `level_type` (`tutorial`, `pve_campaign`, `pvp_arena`, `exhibition`)
  2. `action_type` (`win`, `lose`, `quit_level`, `quit_app`)
  3. `char_id` (Mã cầu thủ ra sân / được nâng cấp)
  4. `rarity` (Bậc hiếm `D-` .. `S`)
  5. `highest_rarity` (Bậc hiếm cao nhất trong lượt quay Gacha)
  6. `stat_type` (`atk`, `def`, `spd`, `jmp`)
  7. `direction` (`up`, `down`)
  8. `phase_id` (Mã bước Tutorial `T1_A` .. `T3_B`)
  9. `fail_reason` (Mã lỗi khi trượt bước Tutorial)
  10. `rival_id` (Mã đối thủ AI trong Đấu trường)
  11. `source_material_key` (Mã đá đột phá đem ghép `3 -> 1`)
  12. `target_rarity` (Bậc đá đột phá sau khi ghép)
  13. `language` (`vi`, `en`)
- **Custom Metrics (`Event scope`):**
  1. `attempt_id` (Standard)
  2. `player_score` (Standard)
  3. `bot_score` (Standard)
  4. `stars_earned` (Standard)
  5. `duration_sec` (Seconds)
  6. `max_spike_kmh` (Standard)
  7. `stake_diamonds` (Currency/Standard)
  8. `diamonds_delta` (Standard)
  9. `pull_count` (Standard)
  10. `stones_spent` (Standard)

---

## 3. Hướng dẫn Kiểm tra `Tracking Log SDK Live Debugger` (Trong Unity Editor)

1. Mở Unity Editor (`6000.5.8f1`), chọn trên thanh menu: **`Window > Tracking Log SDK > Live Debugger`**.
2. Bấm **Play** từ `MainMenu.unity`:
   - Kiểm tra phần Header của cửa sổ Live Debugger hiển thị `Initialized: True`, `Session Active: True`, `User ID: player_xxxxxxxx` và bản ghi đầu tiên `session_track` (`action_name = "start"`).
3. Vào 1 trận `PvECampaign` (`Stage 04` -> `level_id = "stage_01"`):
   - Ngay khi vào sân: xuất hiện bản ghi `level_track` (`action_name = "start"`, `attempt_id = 1`, `events = []`, `result = {}`).
   - Sau mỗi `5 giây` thực chơi: xuất hiện bản ghi `level_track` (`action_name = "in_progress"`), bấm chọn dòng log để xem JSON chi tiết và bấm **Copy JSON** để đối chiếu đủ **42 trường `result`** và các sự kiện `match_setup`, `serve_execute`, `spike_execute`, `rally_point` dạng pipe `|`.
   - Mở bảng **Pause** trong `6 giây`: xác nhận trong lúc Pause **không có** gói `in_progress` nào bắn ra; khi bấm **Resume**, gói kế tiếp chứa `pause` (`menu`) và `resume` (`6.xxx`) với `duration` không bị cộng thời gian nghỉ.

---

## 4. Hướng dẫn Kiểm tra `Firebase DebugView` trên Thiết bị Android Thật

1. Ở giai đoạn chưa có `google-services.json` doanh nghiệp (`Mode = DebugOnly`):
   - Mở Unity Console hoặc chạy `adb logcat -s Unity` và lọc chuỗi `[FirebaseEnterprise][DebugOnly]` để kiểm tra toàn bộ 22 sự kiện cùng kiểu dữ liệu từng tham số.
2. Ở giai đoạn đã nạp `google-services.json` doanh nghiệp và bật `Mode = Production`:
   - Kết nối điện thoại Android qua USB và bật chế độ DebugView cho đúng Package Name mới của doanh nghiệp:
     ```powershell
     adb shell setprop debug.firebase.analytics.app <NEW_ENTERPRISE_PACKAGE_NAME>
     ```
   - Mở **Firebase Console Doanh nghiệp -> Analytics -> DebugView**, chọn thiết bị đang kết nối để theo dõi trực tiếp luồng 22 sự kiện hiển thị theo thời gian thực.
   - Sau khi kiểm thử xong, tắt chế độ debug trên thiết bị bằng lệnh:
     ```powershell
     adb shell setprop debug.firebase.analytics.app .none.
     ```

---

## 5. Danh sách Thông tin Cần Doanh nghiệp Cung cấp Trước Khi Lên `Production`

1. **`GameId`** chính thức trên hệ thống Tracking Server doanh nghiệp.
2. **`EndpointUrl`** Production và phương thức xác thực (**`ApiKey` / `ApiKeyHeader`** hoặc **`BearerToken`**).
3. Quy ước **`BuildId`**, **`Type`** (`0` hoặc `1`), và xác nhận có dùng **`Collection` override** hay giữ mặc định `session_track` / `level_track`.
4. Xác nhận nguồn **`User ID`** (dùng `AutoGenerateAnonymousUserId` `player_<8hex>` của SDK hay nhận từ module đăng nhập của công ty).
5. Tệp **`google-services.json`** của dự án Firebase doanh nghiệp khớp với Package Name phát hành trên Google Play.

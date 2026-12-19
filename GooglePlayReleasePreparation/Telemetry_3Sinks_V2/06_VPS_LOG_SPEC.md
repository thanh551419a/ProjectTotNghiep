# 06 — PRIVATE VPS MONGODB TELEMETRY SPECIFICATION (SINK 1 PRESERVATION)

Tài liệu này quy định hợp đồng bất biến của **Đầu 1 — Private VPS (`com.pvelogserver.LogApiServer` -> MongoDB `pve_logs`)** phục vụ huấn luyện mô hình học máy AI Bot (Decision Tree / Random Forest / DAgger) và tái hiện trận đấu xác định `1:1` (`Deterministic Replay`).

---

## 1. Nguyên tắc Bảo toàn Tuyệt đối ở Phase 5 & Phase 7

1. **Giữ nguyên 100% Wire Format & Cài đặt Server Hiện tại:**
   - Không sửa đổi mã nguồn Java trên VPS, giữ nguyên cấu trúc collection `match.<user_id>.<match_id>` và cơ chế `upsert` idempotent theo `_id` (`Start` -> `_id = -1`; mỗi frame `Action` -> `_id = Frame`; `End` -> `_id = Long.MAX_VALUE`).
2. **Tách Hoàn toàn Khỏi Firebase Cá nhân:**
   - Trước đây `PveLogServerSink` được gọi bên trong `FirebaseMatchLogReporter.cs` và chờ `FirebaseTelemetryService` cấp Firebase UID tối đa `10s`.
   - Trong kiến trúc V2.0, `MatchTrackingCollector.cs` đảm nhận trực tiếp việc đọc `SimulationDataTable.OnSnapshotCommitted` và chuyển các lô frame `PhysicsTick` thẳng xuống `PveLogServerSink.cs` mà **không cần bất kỳ thư viện `Firebase.Auth` hay `Firebase.Firestore` nào**.
3. **Bật / Tắt Độc lập & Chặn Lộ Khóa Bí mật Khi Lên Google Play:**
   - Có cờ cấu hình độc lập `enablePrivateVpsLogging` (tách rời hoàn toàn khỏi `TrackingLogSDK` và `FirebaseAnalyticsService`).
   - **Quy tắc Bảo mật Bắt buộc trước khi build `.aab` Google Play:** Tệp `Assets/StreamingAssets/pve_log_config.local.json` chứa khóa thật chỉ dùng cho bản test cục bộ trong Editor/APK nội bộ; pre-build check của bản phát hành Google Play sẽ chặn build nếu phát hiện tệp `*.local.json` nằm trong `Assets/StreamingAssets/`.

---

## 2. Quy tắc Trích xuất Khung hình Vật lý (`PhysicsTick` Deduplication)

Nguồn sự thật thời gian duy nhất cho trường `Frame`: **`Sim_GetPhysicsTick()`** từ tầng C++ Core (`SimulationDataTable.CurrentPhysicsTick`):

1. **Chống nhân bản khi Slow-Motion (`SLOW_MO_SPEED_DIVISOR = 10`):**
   - Trong `9/10` tick hiển thị bị đóng băng slow-motion, `CurrentTick` vẫn tăng nhưng `CurrentPhysicsTick` giữ nguyên không đổi.
   - Bộ thu thập kiểm tra `if (physicsTick == 0 || physicsTick == lastObservedPhysicsTick) return;` -> đảm bảo **không bao giờ ghi trùng 1 frame vật lý hai lần**.
2. **Chống nhân bản khi Victory Freeze / Pause:**
   - Khi tạm dừng (`Time.timeScale == 0f`) hoặc sau khi trận đấu đã chốt kết quả (`matchCompletedAndSealed == true`), `CurrentPhysicsTick` dừng tăng -> không sinh frame thừa.
3. **Bỏ qua Frame Đứng Yên Hoàn Toàn (Sparse Event-Only Frames):**
   - Chỉ đẩy frame vào ngăn xếp khi ít nhất một bên có di chuyển hoặc hành động:
     `Player.Move != "None" || Player.Action != "None" || Bot.Move != "None" || Bot.Action != "None"`.
   - Công thức chỉ số frame trong trận: `Frame = (long)(physicsTick - matchBasePhysicsTick)` (`>= 0`, tăng nghiêm ngặt).

---

## 3. Ba Loại Gói Tin JSON (`Start` / `Action` / `End`)

- **Giới hạn cứng của Server:** Body HTTP POST `<= 1,048,576 bytes` (`1 MB`, client cắt an toàn ở `960,000 bytes`), mảng `Data` của gói `Action` chứa từ `1` đến tối đa **`1,000` frames không trùng nhau**, `user_id` và `match_id` khớp regex `^[A-Za-z0-9_-]{1,64}$`.
- **Hàng đợi Offline (`Spool`):** Lưu tuần tự tại `{Application.persistentDataPath}/pending_pve_server_logs/pve_<ydm>_<time>_s<seq>_<kind>.json`, tự động gửi lại theo thứ tự FIFO với exponential backoff khi có mạng; các gói lỗi schema `4xx` (trừ `408/429`) được chuyển sang `quarantine_pve_server_logs/` để không làm nghẽn hàng đợi.

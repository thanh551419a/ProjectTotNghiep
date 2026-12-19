# TELEMETRY THREE-SINK ARCHITECTURE V2.0 — MASTER INDEX

- **Dự án:** `Y:\Learn\ProjectTotNghiep` (Game Bóng Chuyền 2D — C++20 Core + Unity `6000.5.8f1`)
- **Phiên bản đặc tả:** `v2.0.0` (Nâng cấp từ baseline v1 sau khi kiểm toán trực tiếp mã nguồn `com.trackinglog.sdk@1.4.1`)
- **Trạng thái hiện tại:** **Hoàn tất Phase 0 (Read-Only Audit) & Phase 1 (Telemetry Specification V2)**. Mã nguồn game đang được giữ nguyên `100%` (Freeze bảo vệ đồ án tốt nghiệp) và chờ Owner phê duyệt trước khi thực thi Phase 2–9.

---

## 1. Các Điểm Cập nhật Trọng yếu từ Baseline V1 lên V2.0

1. **Đối chiếu trực tiếp mã nguồn `com.trackinglog.sdk` phiên bản `1.4.1` (`Sperush/TrackingLogSDK` commit `edf83b1`):**
   - Khóa trường số lần thử màn chơi trong SDK `1.4.1` là **`attempt_id`** (có chữ `t`, tại `TrackingPayloadBuilder.cs:L67`), không sửa mã nguồn SDK về `attemp_id`.
   - Khóa `is_game` đã được SDK `1.4.1` chính thức loại bỏ khỏi `level_track` (commit `edf83b1`) -> không tự chèn `is_game`.
   - Sử dụng **`PayloadFormat.Flat`** (`TrackingConfig.PayloadFormat = PayloadFormat.Flat`), SDK tự sinh `collection`, `action`, `user`, `session_id`, `user_id`, `timestamp`, `game_version`, `build_id`, `platform`, `browser`, `device_model`, `os_version`, `type`.
   - `LevelTracker.Start()` và `LevelTracker.End()` tự động reset `_resultProvider = null` (`LevelTracker.cs:L53, L230`) -> bắt buộc đăng ký lại `TrackingLog.SetLevelResultProvider(...)` ngay sau mỗi lệnh `StartLevel` / `RetryLevel` / `RetryCurrentLevel`.
   - API đọc User ID thực tế của SDK `1.4.1` là **`TrackingLog.Engine.Metadata.UserId`** (lớp tĩnh `TrackingLog` chỉ có `SetUserId`, `SessionId`, `Engine`, không có getter `TrackingLog.UserId`).
2. **Tách biệt hoàn toàn Firebase Cá nhân (`the-spike-99bb9`) và Chuẩn bị Firebase Doanh nghiệp (22 Events GA4):**
   - Lộ trình gỡ bỏ phụ thuộc vào **Firebase Anonymous Auth** và **Cloud Firestore (`users`, `matches`)** cá nhân, tách bộ gom frame vật lý `60 Hz` thành `MatchTrackingCollector` độc lập để VPS MongoDB hoạt động không cần Firebase.
   - Thiết kế `FirebaseAnalyticsService` với 3 chế độ `Disabled | DebugOnly (Mặc định) | Production`, kèm khóa chặn auto-init gốc trên Android Manifest khi chưa nhận `google-services.json` doanh nghiệp.
   - Mở rộng từ 14 lên **22 sự kiện Firebase Analytics** bao phủ đầy đủ `material_fusion` (`TryFuseStoneTierUp`), `arena_entry`, `arena_result`, `tutorial_step_failed`, `tutorial_skip`, `level_retry`, `match_summary`, `account_level_up`.
3. **Chuẩn hóa 42 Trường `result` của `level_track` (Zero Per-Frame Allocation):**
   - Đóng băng từ điển **42 trường `result`** chia thành 11 nhóm nghiệp vụ, chỉ cập nhật khi SDK gọi callback `SetLevelResultProvider` (mỗi `5s`) hoặc khi kết thúc màn đấu.

---

## 2. Danh mục Tài liệu trong `Telemetry_3Sinks_V2/`

| STT | Tên Tệp | Nội dung Chính |
|---:|---|---|
| 00 | `00_README.md` | Tổng quan kiến trúc V2.0, các điểm nâng cấp từ V1 và danh mục hồ sơ |
| 01 | `01_ARCHITECTURE.md` | Kiến trúc chi tiết 3 Sinks, sơ đồ class `Assets/Scripts/Network/`, luồng User Identity, bộ nhớ & hiệu năng `0 GC` |
| 02 | `02_COMPANY_SDK_LOG_SPEC.csv` | Đặc tả toàn bộ cấu trúc Flat Payload của `TrackingLogSDK 1.4.1` (`Metadata`, `session_track`, `level_track`) |
| 03 | `03_COMPANY_SDK_EVENT_DICTIONARY.csv` | Từ điển 10 sự kiện `TrackLevelEvent(eventName, pipeValue)` chuẩn 12 cột bắt buộc |
| 04 | `04_COMPANY_SDK_RESULT_DICTIONARY.csv` | Từ điển 42 trường trong đối tượng `result` (`SetLevelResultProvider` & `finalResult`) |
| 05 | `05_FIREBASE_EVENT_DICTIONARY.csv` | Từ điển 22 sự kiện Firebase Analytics doanh nghiệp + Custom Dimensions/Metrics GA4 chuẩn 12 cột |
| 06 | `06_VPS_LOG_SPEC.md` | Đặc tả bảo toàn Đầu 1 Private VPS MongoDB (`Start / Action 1000 frames / End`, `Sim_GetPhysicsTick` dedup) |
| 07 | `07_EVENT_ROUTING_MATRIX.csv` | Ma trận phân luồng sự kiện qua 3 đầu nhận (`VPS`, `Company SDK`, `Enterprise Firebase`) |
| 08 | `08_IMPLEMENTATION_HOOK_MAPPING.csv` | Ánh xạ chính xác từng sự kiện tới File C#, Method, Dòng mã nguồn và Cơ chế chống trùng lặp |
| 09 | `09_JSON_PAYLOAD_EXAMPLES.md` | Bộ JSON mẫu thực tế của cả 3 đầu nhận (Flat SDK `session_track`/`level_track`, Firebase Debug log, VPS packets) |
| 10 | `10_QA_TEST_MATRIX.csv` | Ma trận 35 kịch bản kiểm thử QA (`TC-01` .. `TC-35`) và tiêu chí nghiệm thu |
| 11 | `11_PRODUCTION_CONFIGURATION.md` | Hướng dẫn cấu hình `TrackingLogConfig.asset`, `google-services.json`, VPS config và kiểm tra Live Debugger / DebugView |
| 12 | `12_FIREBASE_MIGRATION_PLAN.md` | Kế hoạch tách bỏ Firebase cá nhân (`Auth` + `Firestore`), cô lập queue cũ và chuyển giao sang Firebase doanh nghiệp |
| 13 | `Telemetry_3Sinks_V2.xlsx` | Sổ làm việc Excel 12 Sheets tích hợp toàn bộ đặc tả phục vụ bàn giao cho team Data/SDK/QA của doanh nghiệp |

*(Tất cả tài liệu tuân thủ nghiêm ngặt quy tắc **Zero Secrets**: không chứa bất kỳ API Key, Bearer Token hay thông tin xác thực thật nào).*

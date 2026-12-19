# 12 — PERSONAL FIREBASE REMOVAL & ENTERPRISE MIGRATION PLAN (PHASE 5)

Tài liệu này mô tả chi tiết kế hoạch gỡ bỏ hoàn toàn sự phụ thuộc vào dự án Firebase cá nhân thời làm đồ án (`project_id = the-spike-99bb9`) mà **không làm mất dữ liệu lịch sử trên console cá nhân, không làm hỏng file save cục bộ của người chơi và không làm gián đoạn kênh VPS thu thập dữ liệu AI**.

---

## 1. Kiểm toán Các Điểm Phụ thuộc Firebase Cá nhân Hiện Tại

| Tệp Hiện tại | Phụ thuộc Firebase Cá nhân Đang Dùng | Quyết định ở Phase 5 |
|---|---|---|
| `Assets/Scripts/Network/FirebaseTelemetryService.cs` | 1. `FirebaseAuth.DefaultInstance.SignInAnonymouslyAsync()` (`L247`)<br>2. `FirebaseFirestore.DefaultInstance.Collection("users").Document(uid).SetAsync(...)` (`L327`)<br>3. `FirebaseAnalytics.LogEvent("login" / "screen_view" / "match_start" / "match_end")` (`L282-L410`)<br>4. Lưu `persistentDataPath/firebase_identity.json` & `PlayerPrefs["spike.firebase.cached_server_uid"]` | **NGỪNG SỬ DỤNG HOÀN TOÀN (`DEPRECATE`).**<br>• Thay phần định danh bằng `TrackingIdentity.cs` (dựa trên Company UID / `TrackingLogSDK`).<br>• Thay phần Analytics bằng `FirebaseAnalyticsService.cs` (22 sự kiện chuẩn doanh nghiệp, mặc định `DebugOnly`).<br>• Bỏ hẳn việc ghi collection `users` lên Cloud Firestore. |
| `Assets/Scripts/Network/FirebaseMatchLogReporter.cs` | 1. Đọc `SimulationDataTable.OnSnapshotCommitted` theo `CurrentPhysicsTick`<br>2. Lưu spool Firestore `persistentDataPath/pending_match_logs/*.json`<br>3. Ghi `FirebaseFirestore.DefaultInstance.Collection("matches").Document(docId)` (`L772`)<br>4. Gọi `pveLogSink.SpoolMatchBatch(...)` gửi song song sang VPS | **TÁCH & NGỪNG GHI FIRESTORE.**<br>• Chuyển nguyên vẹn thuật toán đọc `CurrentPhysicsTick` & chặn trùng slow-motion sang `MatchTrackingCollector.cs` (thuần C#/Unity, `0` dòng `using Firebase.*`).<br>• **Đóng băng / bỏ qua thư mục `pending_match_logs/` cũ**: Tuyệt đối không đẩy hàng đợi Firestore cũ sang dự án Firebase của doanh nghiệp! |
| `Assets/Scripts/Network/PveLog/PveLogServerSink.cs` | Không import namespace `Firebase.*`, nhưng có hằng số `FirebaseUidGraceWaitSeconds = 10.0f` chờ chuỗi `knownUserId` truyền từ ngoài vào | **GIỮ NGUYÊN & ĐỘC LẬP HÓA.**<br>• Nhận trực tiếp `userId` ngay lập tức từ `TrackingIdentity.CurrentUserId` (hoặc `pve_local_identity.json` độc lập), bỏ độ trễ chờ `10s` của Firebase Auth cũ.<br>• Giữ nguyên `100%` hàng đợi `pending_pve_server_logs/`. |
| `Assets/Plugins/Android/FirebaseApp.androidlib/` & `Assets/google-services.json` | Đang chứa cấu hình trỏ tới `the-spike-99bb9` (`com.projecttotnghiep.thespikecross`) | **CHẶN AUTO-INIT TRONG GIAI ĐOẠN DEV.**<br>• Bổ sung `<meta-data android:name="firebase_analytics_collection_enabled" android:value="false" />` vào Android Manifest để native SDK trên Android không tự gửi gói `first_open` / `session_start` ngầm về `the-spike-99bb9` trước khi Unity chạy.<br>• Chỉ bật `FirebaseAnalytics.SetAnalyticsCollectionEnabled(true)` bằng code khi `Mode == Production` sau khi đã thay `google-services.json` chính thức của doanh nghiệp. |

---

## 2. Chiến lược Quản lý Gói SDK Firebase trong Project

- **Giữ lại:** `Firebase.App` và `Firebase.Analytics` (`14.2.0`) để `FirebaseAnalyticsService.cs` biên dịch sẵn sàng cho chế độ `Production` của doanh nghiệp.
- **Không gọi tới (và có thể gỡ AAR/SO ở nhánh `release/google-play` nếu doanh nghiệp xác nhận không dùng Auth/Firestore):** `Firebase.Auth` và `Firebase.Firestore`. Việc ngừng gọi 2 module này trong mã C# ngay ở Phase 5 đảm bảo `0` kết nối Auth/Firestore phát sinh; khi đóng gói `.aab` cuối cùng, nếu doanh nghiệp chỉ dùng Analytics thì gỡ thêm `FirebaseAuthDependencies.xml` & `FirebaseFirestoreDependencies.xml` sẽ giúp giảm thêm **~`8.2 MB`** dung lượng native `.so` (`libFirebaseCppFirestore.so` `6.06 MB` + `libFirebaseCppAuth.so` `2.17 MB`), trong khi toàn bộ `.so` còn lại của Firebase vẫn đạt chuẩn `16 KB` (`0x4000`).

---

## 3. Bảo toàn Dữ liệu Hiện có (Zero Destructive Side-Effects)

1. **Firebase Console cá nhân (`the-spike-99bb9`):** Không can thiệp, không xóa bất kỳ tài liệu nào đã thu thập phục vụ báo cáo đồ án tốt nghiệp.
2. **Local Player Save (`player_data.json`, `settings_config.json`, `PlayerPrefs` HUD):** Giữ nguyên `100%`, không chạm tới dữ liệu tiến trình người chơi.
3. **VPS Offline Queue (`pending_pve_server_logs/`):** Giữ nguyên định dạng tệp spool để các gói đang chờ (nếu có) vẫn tiếp tục gửi lên VPS bình thường.
4. **Legacy Firestore Queue (`pending_match_logs/`):** Không đọc, không gửi lên dự án mới, tránh tuyệt đối hiện tượng nhiễm chéo dữ liệu thử nghiệm cũ sang môi trường Production của doanh nghiệp.

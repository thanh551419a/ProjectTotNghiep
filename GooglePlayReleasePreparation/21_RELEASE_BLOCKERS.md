# 21 — RELEASE BLOCKERS & ISSUE CLASSIFICATION (`P0` – `P3`)

Toàn bộ các vấn đề được phát hiện qua kiểm toán mã nguồn và tệp nhị phân thực tế được phân loại nghiêm ngặt thành 4 cấp độ (`P0`, `P1`, `P2`, `P3`), kèm đầy đủ 9 trường bắt buộc để phục vụ xử lý trên nhánh `release/google-play` sau khi hoàn thành bảo vệ đồ án.

---

## PHẦN 1 — `P0` BLOCKERS (Chặn phát hành trực tiếp, gây từ chối trên Play Console, vi phạm chính sách hoặc crash thiết bị `16 KB`)

### `P0-01` — Thư viện `libSpikeCrossCore.so` chưa căn lề trang bộ nhớ `16 KB` (`LOAD Align = 0x1000`)
- **ID:** `P0-01`
- **Mức ưu tiên:** `P0`
- **Mô tả:** `12/13` thư viện `.so` trong APK đã đạt `LOAD Align = 0x4000` (`16 KB`), nhưng `libSpikeCrossCore.so` chỉ có `LOAD Align = 0x1000` (`4 KB`). Thiết bị Android 15/16+ cấu hình trang nhớ `16 KB` sẽ từ chối `dlopen("SpikeCrossCore")` gây crash ngay khi vào trận và bị Google Play chặn tải lên cho ứng dụng nhắm tới API 35/36.
- **Bằng chứng:** Kết quả chạy `llvm-readelf -l` trên `lib/arm64-v8a/libSpikeCrossCore.so` trong `Release/Android/TheSpikeCross-v1.0-arm64.apk` và `Assets/Plugins/Android/libs/arm64-v8a/libSpikeCrossCore.so` cho thấy cả 3 segment `LOAD` đều có `Align = 0x1000`; `core-os-lib/Source/Simulation/CMakeLists.txt` thiếu cờ `-Wl,-z,max-page-size=16384`.
- **File liên quan:**
  - `core-os-lib/Source/Simulation/CMakeLists.txt`
  - `presentation layer/TheSpike/My project/Assets/Plugins/Android/libs/arm64-v8a/libSpikeCrossCore.so`
- **Phương án xử lý tối thiểu:** Thêm `if(ANDROID) target_link_options(SpikeCrossCore PRIVATE "-Wl,-z,max-page-size=16384") endif()` vào `CMakeLists.txt`, biên dịch lại bằng NDK `r27c` và copy đè `.so` mới vào `Assets/Plugins/Android/libs/arm64-v8a/`.
- **Khả năng ảnh hưởng gameplay:** **Không (`0%`)** — chỉ thay đổi căn lề segment trong header ELF, không thay đổi bất kỳ lệnh thực thi, phép tính vật lý hay layout C ABI (`36B / 156B / 4772B`).
- **Phương pháp kiểm chứng:** Chạy `llvm-readelf -l libSpikeCrossCore.so` xác nhận mọi `LOAD` segment đều báo `0x4000`, đồng thời chạy `P02InputContractTest` + `SimSnapshotCoverageTest` (`0 FAIL`) và mở thử trên Android 15/16 `16 KB` Emulator (`getconf PAGE_SIZE == 16384`).
- **Yêu cầu rollback nếu cần:** `git checkout -- core-os-lib/Source/Simulation/CMakeLists.txt` và khôi phục bản backup `libSpikeCrossCore.so` từ tag `v1.0-thesis-defense`.

---

### `P0-02` — Chưa xuất định dạng Android App Bundle (`.aab`) và đang ký bằng khóa `Android Debug`
- **ID:** `P0-02`
- **Mức ưu tiên:** `P0`
- **Mô tả:** Google Play bắt buộc tải lên tệp `.aab` ký bằng Upload Keystore riêng. Hiện tại dự án chỉ có `BuildAndroidApk()` (`buildAppBundle = false`) và tắt Custom Keystore (`androidUseCustomKeystore: 0`), khiến bản build ký bằng `CN=Android Debug, O=Android, C=US`.
- **Bằng chứng:** `ProjectSettings/ProjectSettings.asset:L277-L290` (`androidUseCustomKeystore: 0`), `Assets/Editor/GameBuilder.cs:L319` (`EditorUserBuildSettings.buildAppBundle = false`), và `apksigner verify --print-certs` trên `TheSpikeCross-v1.0-arm64.apk`.
- **File liên quan:**
  - `presentation layer/TheSpike/My project/Assets/Editor/GameBuilder.cs`
  - `presentation layer/TheSpike/My project/ProjectSettings/ProjectSettings.asset`
- **Phương án xử lý tối thiểu:** Tạo Upload Keystore RSA 4096-bit nằm ngoài thư mục Git (`04_KEYSTORE_AND_SIGNING_GUIDE.md`), bổ sung hàm `GameBuilder.BuildAndroidAab()` đọc thông tin keystore từ biến môi trường RAM (`ANDROID_KEYSTORE_*`), bật `buildAppBundle = true` và xuất tệp `.aab` Release.
- **Khả năng ảnh hưởng gameplay:** **Không (`0%`)**.
- **Phương pháp kiểm chứng:** Chạy `jarsigner -verify -verbose -certs` trên `.aab` xác nhận chứng chỉ không phải `Android Debug`, dùng `bundletool build-apks` sinh APK và kiểm tra `zipalign -c -P 16 -v 4` + `apksigner verify` đạt chuẩn v2/v3.
- **Yêu cầu rollback nếu cần:** Giữ nguyên hàm `BuildAndroidApk()` cũ song song với `BuildAndroidAab()`; xóa cấu hình tạm trong `ProjectSettings.asset` nếu cần quay về build APK debug nội bộ.

---

### `P0-03` — Lộ tệp khóa bí mật `pve_log_config.local.json` (`X-API-Key` của VPS) bên trong gói cài đặt Android
- **ID:** `P0-03`
- **Mức ưu tiên:** `P0`
- **Mô tả:** Tệp `Assets/StreamingAssets/pve_log_config.local.json` chứa `apiKey` thật của máy chủ `https://103.77.208.216:8443/api/v1/logs`. Dù tệp này không bị đẩy lên Git nhờ `.gitignore`, Unity vẫn đóng gói nguyên văn mọi tệp trong `Assets/StreamingAssets/` vào bên trong APK/AAB, làm lộ khóa ghi cơ sở dữ liệu MongoDB cho bất kỳ ai giải nén ứng dụng trên Google Play.
- **Bằng chứng:** Kiểm tra danh mục ZIP của `Release/Android/TheSpikeCross-v1.0-arm64.apk` xác nhận sự tồn tại của `assets/pve_log_config.local.json`; đối chiếu `Assets/Scripts/Telemetry/PveLogServerConfig.cs:L15, L78-L115`.
- **File liên quan:**
  - `presentation layer/TheSpike/My project/Assets/StreamingAssets/pve_log_config.local.json`
  - `presentation layer/TheSpike/My project/Assets/Scripts/Telemetry/PveLogServerConfig.cs`
  - `presentation layer/TheSpike/My project/Assets/Scripts/Telemetry/PveLogServerSink.cs`
- **Phương án xử lý tối thiểu:**
  1. Xóa/di chuyển `pve_log_config.local.json` ra khỏi `Assets/StreamingAssets/` trước khi build Release (và thêm kiểm tra chặn build trong `GameBuilder.BuildAndroidAab()` nếu phát hiện `*.local.json` trong `StreamingAssets`).
  2. Xoay vòng (rotate) lại `GAME_API_KEY` mới trên VPS vì khóa cũ đã từng nằm trong bản APK thử nghiệm.
  3. Với bản Google Play: tắt `PveLogServerSink` mặc định (`enabled = false`) hoặc đổi sang xác thực bằng Firebase Auth ID Token qua domain HTTPS chuẩn (`P1-03`).
- **Khả năng ảnh hưởng gameplay:** **Không (`0%`)** — `PveLogServerSink` chạy bất đồng bộ nền và khi tắt sẽ không thực hiện lời gọi mạng thừa.
- **Phương pháp kiểm chứng:** Giải nén kiểm tra danh sách file của `.aab` (`tools/verify_android_release.ps1`) xác nhận **`0` tệp `*local*.json` và `0` chuỗi khóa bí mật** trong `base/assets/`.
- **Yêu cầu rollback nếu cần:** Đặt lại tệp `pve_log_config.local.json` chỉ trên máy dev cục bộ khi chạy thử nghiệm nội bộ trong Editor (`#if UNITY_EDITOR`).

---

### `P0-04` — Xung đột Tên thương hiệu / Package Name với IP *The Spike Cross* và Hook Tự động Ghi đè trong `GameBuilder.cs`
- **ID:** `P0-04`
- **Mức ưu tiên:** `P0`
- **Mô tả:** Tên `"The Spike Cross"`, `"THE SPIKE CROSS REMASTERED"`, `"SpikeCrossStudio"`, icon hiện tại và Package Name `"com.projecttotnghiep.thespikecross"` trùng với thương hiệu thương mại đã có trên Google Play. Đồng thời `GameBuilder.cs` có `[InitializeOnLoadMethod]` tự động ép lại `companyName` và `applicationIdentifier` cũ mỗi khi mở Unity.
- **Bằng chứng:** `ProjectSettings/ProjectSettings.asset:L15-L16, L173-L174`; `Assets/Editor/GameBuilder.cs:L14-L16, L20-L72`; `Assets/Scripts/Meta/Scenes/MainMenuScenePresenter.cs:L113-L114`; `Assets/google-services.json` (`package_name`).
- **File liên quan:**
  - `presentation layer/TheSpike/My project/Assets/Editor/GameBuilder.cs`
  - `presentation layer/TheSpike/My project/ProjectSettings/ProjectSettings.asset`
  - `presentation layer/TheSpike/My project/Assets/Scripts/Meta/Scenes/MainMenuScenePresenter.cs`
  - `presentation layer/TheSpike/My project/Assets/google-services.json`
  - `presentation layer/TheSpike/My project/Assets/Plugins/Android/FirebaseApp.androidlib/res/values/google-services.xml`
- **Phương án xử lý tối thiểu:** Thực hiện đúng quy trình Nhóm 1 & Nhóm 2 tại `06_BRANDING_REPLACEMENT_PLAN.md`: cập nhật hằng số trong `GameBuilder.cs` trước tiên -> cập nhật `productName`, `companyName`, `applicationIdentifier`, Adaptive Icon trong `ProjectSettings.asset` -> cập nhật tiêu đề `MainMenuScenePresenter.cs` -> nạp `google-services.json` mới khớp Package Name mới.
- **Khả năng ảnh hưởng gameplay:** **Không (`0%`)** — không đổi bất kỳ namespace, class MonoBehaviour hay thư viện native nào.
- **Phương pháp kiểm chứng:** Chạy `aapt2 dump badging` trên APK sinh từ `.aab` xác nhận `package: name='<new.package.name>'` và `application-label:'<NEW_GAME_NAME>'`; kiểm tra Firebase khởi tạo thành công trên thiết bị thật.
- **Yêu cầu rollback nếu cần:** Chuyển về nhánh bảo vệ đồ án `workspace-root` (tag `v1.0-thesis-defense`).

---

### `P0-05` — Thiếu Liên kết Privacy Policy Trong Game và Thiếu Cơ chế Xóa Tài khoản / Dữ liệu (`Account & Data Deletion`)
- **ID:** `P0-05`
- **Mức ưu tiên:** `P0`
- **Mô tả:** Ứng dụng tự động tạo tài khoản ẩn danh `FirebaseAuth` (`user_id`) và lưu trữ thông tin thiết bị + nhật ký trận đấu trên Cloud Firestore (`users/{uid}`, `matches/*`) và VPS MongoDB, nhưng chưa có nút mở Privacy Policy trong game, chưa hiển thị `User ID` cho người dùng tra cứu và chưa có cơ chế xóa tài khoản/dữ liệu cả trong game lẫn qua liên kết Web.
- **Bằng chứng:** Kiểm tra `Assets/Scripts/Telemetry/FirebaseTelemetryService.cs:L229-L372`, `FirebaseMatchLogReporter.cs`, và giao diện Settings hiện tại không có bất kỳ lời gọi `Application.OpenURL(privacyUrl)` hay `FirebaseAuth.CurrentUser.DeleteAsync()`.
- **File liên quan:**
  - `presentation layer/TheSpike/My project/Assets/Scripts/Telemetry/FirebaseTelemetryService.cs`
  - `presentation layer/TheSpike/My project/Assets/Scripts/Meta/UI/` *(hộp thoại Settings dùng chung)*
- **Phương án xử lý tối thiểu:**
  1. Trong hộp thoại Settings, thêm dòng hiển thị `User ID` (nút Copy), nút **`Privacy Policy`** (`Application.OpenURL` mở URL HTTPS chính thức của doanh nghiệp), và nút **`Delete Account & Data`** (có hộp xác nhận 2 bước: xóa/đánh dấu xóa doc `users/{uid}` trên Firestore, gọi `auth.CurrentUser.DeleteAsync()`, xóa `persistentDataPath/*.json` + `PlayerPrefs`, và khởi tạo lại trạng thái mới).
  2. Doanh nghiệp đăng tải trang Privacy Policy (`11`/`12`) và trang biểu mẫu Web yêu cầu xóa dữ liệu theo `User ID` để điền vào mục Data Safety trên Google Play Console.
- **Khả năng ảnh hưởng gameplay:** **Không (`0%`)** — chỉ thêm nút trong hộp thoại Settings ngoài trận đấu.
- **Phương pháp kiểm chứng:** Mở Settings trên thiết bị Android -> bấm mở link Privacy Policy thành công -> bấm `Delete Account & Data` xác nhận UID cũ bị xóa trên Firebase Auth / Firestore và tiến trình cục bộ reset sạch sẽ không crash.
- **Yêu cầu rollback nếu cần:** Revert commit UI Settings & helper xóa tài khoản trên nhánh `release/google-play`.

---

### `P0-06` — Thay thế 2 Ảnh Nền Sân Thi Đấu `5440x2720` và Xác minh Bản quyền Tài nguyên `UNKNOWN`
- **ID:** `P0-06`
- **Mức ưu tiên:** `P0`
- **Mô tả:** Hai tệp ảnh nền sân đấu `volleyball-full-court-no-lines-5440x2720.png` và một số tài nguyên đồ họa/âm thanh (`BoomJump.wav`, `NightTicketSprites/*.png`, sprite sheets) chưa có chứng từ bản quyền thương mại trong repo (`UNKNOWN`).
- **Bằng chứng:** Kiểm kê chi tiết tại `07_BACKGROUND_REPLACEMENT_SPEC.md` và `08_ASSET_LICENSE_INVENTORY.csv`.
- **File liên quan:**
  - `presentation layer/TheSpike/My project/Assets/Art/Background/volleyball-full-court-no-lines-5440x2720.png`
  - `presentation layer/TheSpike/My project/Assets/Resources/Background/volleyball-full-court-no-lines-5440x2720.png`
  - `presentation layer/TheSpike/My project/Assets/Resources/Audio/BoomJump.wav`
  - Các ảnh legacy thừa trong `Assets/Resources/` (`arena_gym.png`, `arena_stadium.png`, `MetaUI/*.jpg`)
- **Phương án xử lý tối thiểu:** Ghi đè trực tiếp 2 tệp `volleyball-full-court-no-lines-5440x2720.png` bằng ảnh nền mới thuộc sở hữu thương mại đúng chuẩn `5440x2720` (đường chân tường tại `Y ≈ 1,720 px` từ đỉnh, không kẻ sẵn vạch sân, giữ nguyên `.meta` GUID); xóa 4 ảnh nền legacy không dùng trong `Assets/Resources/`; xác nhận bằng văn bản quyền sở hữu bộ sprite & `BoomJump.wav` (hoặc thay `BoomJump.wav` bằng file âm thanh tự tổng hợp/CC0).
- **Khả năng ảnh hưởng gameplay:** **Không (`0%`)** — giữ nguyên `5440x2720`, `PPU = 160`, `Pivot = (0.5, 0.5)` và `GUID` giúp tọa độ sân `48m x 24m` bất biến tuyệt đối.
- **Phương pháp kiểm chứng:** Mở `GameplayStage.unity` và `TutorialStage1..3.unity` kiểm tra khớp đường biên dọc xa `worldY = +1.35 m` và kiểm tra lại `08_ASSET_LICENSE_INVENTORY.csv` không còn mục `UNKNOWN` nào đóng gói trong build.
- **Yêu cầu rollback nếu cần:** Khôi phục tệp PNG/WAV gốc từ Git trên nhánh `release/google-play`.

---

## PHẦN 2 — `P1` HIGH-PRIORITY ISSUES (Rủi ro cao bị từ chối duyệt, sai nhãn cửa hàng hoặc lỗi vận hành — Cần xử lý trước khi gửi duyệt)

### `P1-01` — Quyền thừa `com.android.vending.BILLING` và `ProxyBillingActivity` do gói `com.unity.purchasing` không sử dụng
- **ID:** `P1-01`
- **Mức ưu tiên:** `P1`
- **Mô tả:** Game không có tính năng mua hàng tiền thật, nhưng `com.unity.purchasing@4.15.1` đang cài trong `Packages/manifest.json` kèm `Assets/Resources/BillingMode.json`, tự động chèn quyền `com.android.vending.BILLING` vào APK. Điều này làm Google Play hiển thị nhãn *"Contains in-app purchases"* sai sự thật và kích hoạt luồng kiểm duyệt chính sách thanh toán.
- **Bằng chứng:** `Packages/manifest.json` (`"com.unity.purchasing": "4.15.1"`), `Assets/Resources/BillingMode.json`, và `aapt2 dump badging` trên `TheSpikeCross-v1.0-arm64.apk`.
- **File liên quan:**
  - `presentation layer/TheSpike/My project/Packages/manifest.json`
  - `presentation layer/TheSpike/My project/Packages/packages-lock.json`
  - `presentation layer/TheSpike/My project/Assets/Resources/BillingMode.json`
- **Phương án xử lý tối thiểu:** Xóa dòng `"com.unity.purchasing": "4.15.1"` khỏi `Packages/manifest.json` và xóa `Assets/Resources/BillingMode.json` (+ `.meta`).
- **Khả năng ảnh hưởng gameplay:** **Không (`0%`)** — không có script nào trong `Assets/Scripts/` tham chiếu tới `UnityEngine.Purchasing`.
- **Phương pháp kiểm chứng:** Build `.aab` và chạy `aapt2 dump permissions` trên universal APK xác nhận không còn `com.android.vending.BILLING`.
- **Yêu cầu rollback nếu cần:** `git checkout -- Packages/manifest.json Packages/packages-lock.json Assets/Resources/BillingMode.json*`.

---

### `P1-02` — Quyền `com.google.android.gms.permission.AD_ID` cần đồng bộ Khai báo Play Console hoặc Gỡ bỏ
- **ID:** `P1-02`
- **Mức ưu tiên:** `P1`
- **Mô tả:** `firebase-analytics:24.0.0` tự động chèn quyền `AD_ID`. Nếu nộp `.aab` chứa quyền này mà trên Play Console chọn *"Does not use Advertising ID"* (hoặc chọn đối tượng dưới 13 tuổi), bản build sẽ bị chặn tự động ngay lập tức.
- **Bằng chứng:** `aapt2 dump permissions` trên `TheSpikeCross-v1.0-arm64.apk` xuất hiện `com.google.android.gms.permission.AD_ID`.
- **File liên quan:**
  -Merged `AndroidManifest.xml` (sinh từ `Assets/Plugins/Android/mainTemplate.gradle` — `firebase-analytics:24.0.0`).
- **Phương án xử lý tối thiểu:** Chốt với doanh nghiệp: giữ nguyên để dùng cho Firebase Analytics và khai báo `Yes -> Analytics` theo `10_DATA_SAFETY_ANSWERS.md` (kết hợp đặt độ tuổi `13+`), **HOẶC** thêm `tools:node="remove"` đối với quyền `AD_ID` trong `Assets/Plugins/Android/AndroidManifest.xml` nếu không muốn thu thập Advertising ID.
- **Khả năng ảnh hưởng gameplay:** **Không (`0%`)**.
- **Phương pháp kiểm chứng:** Đối chiếu đầu ra `aapt2 dump permissions` khớp `100%` với câu trả lời mục *Advertising ID* trên Google Play Console.
- **Yêu cầu rollback nếu cần:** Xóa thẻ `tools:node="remove"` trong `AndroidManifest.xml` (nếu áp dụng phương án gỡ).

---

### `P1-03` — Kết nối VPS dùng Địa chỉ IP Cứng `103.77.208.216:8443` và Ghim Chứng chỉ Tự ký (`Self-Signed TLS Pin`)
- **ID:** `P1-03`
- **Mức ưu tiên:** `P1`
- **Mô tả:** `PveLogServerConfig.cs` đang trỏ cứng tới IP `https://103.77.208.216:8443/api/v1/logs` và ghim cứng mã băm SHA-256 của chứng chỉ tự ký. Trong môi trường sản xuất thương mại, nếu VPS đổi IP hoặc chứng chỉ tự ký hết hạn, mọi bản cài đặt trên máy người chơi sẽ lỗi TLS hàng loạt; đồng thời thiếu xác thực theo người dùng dễ bị giả mạo dữ liệu huấn luyện AI.
- **Bằng chứng:** `Assets/Scripts/Telemetry/PveLogServerConfig.cs:L21-L23`, `PinnedSha256CertificateHandler.cs`.
- **File liên quan:**
  - `presentation layer/TheSpike/My project/Assets/Scripts/Telemetry/PveLogServerConfig.cs`
  - `presentation layer/TheSpike/My project/Assets/Scripts/Telemetry/PveLogServerSink.cs`
- **Phương án xử lý tối thiểu:** Đặt mặc định `enabled = false` cho `PveLogServerSink` trên bản Google Play v1.0 (dùng Cloud Firestore làm kho thu thập chính), **hoặc** cấu hình reverse-proxy Nginx/Caddy trên tên miền HTTPS chuẩn có chứng chỉ CA hợp lệ và xác thực bằng `FirebaseAuth` ID Token.
- **Khả năng ảnh hưởng gameplay:** **Không (`0%`)**.
- **Phương pháp kiểm chứng:** Chạy thử nghiệm kết nối mạng và kiểm tra Console / Logcat không có lỗi TLS handshake lặp lại liên tục.
- **Yêu cầu rollback nếu cần:** Khôi phục cấu hình endpoint trong `PveLogServerConfig.cs`.

---

### `P1-04` — Chưa bật Xuất Tệp Native Debug Symbols (`*.symbols.zip`) cho Play Console
- **ID:** `P1-04`
- **Mức ưu tiên:** `P1`
- **Mô tả:** Ứng dụng chạy `IL2CPP` + thư viện C++20 `libSpikeCrossCore.so`. Nếu không xuất và tải kèm `*.symbols.zip` lên Play Console, Google Play Console sẽ cảnh báo thiếu bảng ký hiệu gốc và mọi báo cáo Crash/ANR trên thiết bị người dùng thực sẽ chỉ hiện địa chỉ bộ nhớ vô nghĩa, không thể debug.
- **Bằng chứng:** `ProjectSettings/ProjectSettings.asset` và `Assets/Editor/GameBuilder.cs:L309-L361` chưa thiết lập `EditorUserBuildSettings.androidCreateSymbols`.
- **File liên quan:**
  - `presentation layer/TheSpike/My project/Assets/Editor/GameBuilder.cs`
- **Phương án xử lý tối thiểu:** Trong `GameBuilder.BuildAndroidAab()`, đặt `EditorUserBuildSettings.androidCreateSymbols = AndroidCreateSymbols.Public;` (giữ bản `libSpikeCrossCore.so` có debug info trong `Assets/Plugins/Android/libs/arm64-v8a/` để Unity tự strip vào `.aab` và đóng gói symbols vào `.zip`).
- **Khả năng ảnh hưởng gameplay:** **Không (`0%`)** — kích thước `.aab` tải về của người chơi không tăng vì bảng ký hiệu nằm ở tệp `.zip` tách rời.
- **Phương pháp kiểm chứng:** Kiểm tra thư mục `Release/Android/` sau khi build xuất hiện tệp `*.symbols.zip` chứa `arm64-v8a/libil2cpp.dbg.so` (hoặc `.sym.so`) và `libSpikeCrossCore.so`.
- **Yêu cầu rollback nếu cần:** Đặt `EditorUserBuildSettings.androidCreateSymbols = AndroidCreateSymbols.Disabled;`.

---

### `P1-05` — Chưa Thiết lập Firestore Security Rules Chặt chẽ cho Sản xuất Thương mại
- **ID:** `P1-05`
- **Mức ưu tiên:** `P1`
- **Mô tả:** Client ghi trực tiếp từ thiết bị lên Cloud Firestore vào `users/{user_id}` và `matches/{match_doc}`. Nếu Firestore trên project mới để chế độ Test Mode mở hoàn toàn (`allow read, write: if true;`), người ngoài có thể đọc hoặc xóa toàn bộ cơ sở dữ liệu người chơi; ngược lại nếu hết hạn 30 ngày Test Mode, mọi client sẽ bị chặn ghi `PERMISSION_DENIED`.
- **Bằng chứng:** `FirebaseTelemetryService.cs:L310` (`db.Collection("users").Document(uid)`) và `FirebaseMatchLogReporter.cs:L772` (`db.Collection("matches").Document(docId)`).
- **File liên quan:**
  - Cấu hình **Cloud Firestore -> Rules** trên Firebase Console của dự án mới (không cần sửa code C#!).
- **Phương án xử lý tối thiểu:** Thiết lập Firestore Security Rules chỉ cho phép người dùng đã đăng nhập (`request.auth != null`), chỉ được ghi/cập nhật tài liệu `users/{uid}` khi `request.auth.uid == uid`, chỉ được tạo/cập nhật `matches/{docId}` khi `request.resource.data.user_id == request.auth.uid`, và **chặn hoàn toàn quyền `read` danh sách (`list`) từ phía client** (`allow read: if false;` trên `matches`).
- **Khả năng ảnh hưởng gameplay:** **Không (`0%`)**.
- **Phương pháp kiểm chứng:** Dùng Rules Playground trên Firebase Console xác nhận client chỉ ghi được đúng `uid` của mình và không thể đọc dữ liệu của người chơi khác.
- **Yêu cầu rollback nếu cần:** Khôi phục phiên bản Rules trước đó trong lịch sử phiên bản của Firebase Console.

---

### `P1-06` — Thuật ngữ `"WAGER"` / `"POT"` / `"CƯỢC"` trong `PvPArena` dễ kích hoạt Nhãn *Simulated Gambling* (`18+`) trên IARC
- **ID:** `P1-06`
- **Mức ưu tiên:** `P1`
- **Mô tả:** Chế độ `PvPArena` thực chất là thi đấu kỹ năng bóng chuyền `1v1` với AI Rival có đóng phí Kim cương vào sân để nhận thưởng thắng trận, nhưng nhãn UI hiện tại dùng từ `"WAGER DUEL • VS AI RIVAL"` và `"POT"` (`PvPArenaScenePresenter.cs:L137`, v.v.). Thuật ngữ cá cược (`Wager` / `Pot` / `Cược`) kết hợp hoạt ảnh cuộn chọn đối thủ có thể làm kiểm duyệt viên hoặc hệ thống IARC phân loại game vào nhóm *Simulated Gambling*, đẩy giới hạn tuổi lên `18+` hoặc hạn chế phân phối tại một số quốc gia (như Hàn Quốc).
- **Bằng chứng:** `Assets/Scripts/Meta/Scenes/PvPArenaScenePresenter.cs:L137` và chuỗi song ngữ liên quan.
- **File liên quan:**
  - `presentation layer/TheSpike/My project/Assets/Scripts/Meta/Scenes/PvPArenaScenePresenter.cs`
- **Phương án xử lý tối thiểu:** Chỉ đổi nhãn chữ hiển thị trên UI từ `"WAGER DUEL"` -> **`"ARENA DUEL"` (`"ĐẤU TRƯỜNG THÁCH ĐẤU"`)**, từ `"WAGER"` / `"CƯỢC"` -> **`"ENTRY FEE"` (`"PHÍ THÁCH ĐẤU"`)**, và từ `"POT"` -> **`"PRIZE"` (`"THƯỞNG THẮNG"`)**. Giữ nguyên 100% logic và con số Kim cương.
- **Khả năng ảnh hưởng gameplay:** **Không (`0%`)** — chỉ đổi chuỗi text hiển thị.
- **Phương pháp kiểm chứng:** Mở `PvPArena.unity` ở cả hai chế độ ngôn ngữ EN và VI kiểm tra không còn từ `"WAGER"`, `"BET"`, `"GAMBLE"`, `"CÁ CƯỢC"`.
- **Yêu cầu rollback nếu cần:** `git checkout -- Assets/Scripts/Meta/Scenes/PvPArenaScenePresenter.cs`.

---

### `P1-07` — Ràng buộc Cấu hình `Target Audience >= 13+` và Hồ sơ Pháp lý Việt Nam (`NĐ 147/2024/NĐ-CP`)
- **ID:** `P1-07`
- **Mức ưu tiên:** `P1`
- **Mô tả:** Nếu cấu hình nhầm đối tượng dưới 13 tuổi trên Play Console khi ứng dụng đang truyền Firebase Analytics `AD_ID`, ứng dụng sẽ bị từ chối theo *Families Policy*. Đồng thời nếu bật phát hành tại quốc gia Việt Nam mà chưa có Giấy xác nhận thông báo phát hành `G2` + cảnh báo `180 phút/ngày`, ứng dụng có rủi ro pháp lý nội địa.
- **Bằng chứng:** Phân tích tại `13_GOOGLE_PLAY_POLICY_AUDIT.md` và `19_VIETNAM_PUBLISHING_CHECKLIST.md`.
- **File liên quan:**
  - Cấu hình **Google Play Console -> Target audience / Countries** và màn hình khởi động (nếu phát hành tại VN).
- **Phương án xử lý tối thiểu:** Đặt `Target Audience = 13+` (`13–15, 16–17, 18+`) trên Play Console; nếu phát hành tại Việt Nam thì hiển thị dòng *"Chơi quá 180 phút một ngày sẽ ảnh hưởng xấu đến sức khỏe"* + nhãn độ tuổi và hoàn tất thủ tục `G2` qua doanh nghiệp phát hành.
- **Khả năng ảnh hưởng gameplay:** **Không (`0%`)**.
- **Phương pháp kiểm chứng:** Kiểm tra trang tóm tắt *App content* trên Google Play Console trước khi bấm gửi xét duyệt.
- **Yêu cầu rollback nếu cần:** Điều chỉnh phạm vi quốc gia phân phối trên Play Console.

---

## PHẦN 3 — `P2` QUALITY IMPROVEMENTS (Tối ưu hóa chất lượng bản Release sau lễ bảo vệ)

### `P2-01` — Khóa tường minh `AndroidTargetSdkVersion = 36` và đổi `InstallLocation` về `Auto`
- **ID:** `P2-01` | **Mức ưu tiên:** `P2`
- **Mô tả:** `AndroidTargetSdkVersion` đang để `0` (Automatic) trong khi thư mục SDK của Unity đã có bản preview `android-37.0`; `AndroidPreferredInstallLocation` đang để `preferExternal (1)` không tối ưu cho ứng dụng có thư viện C++ `.so`.
- **Bằng chứng:** `ProjectSettings/ProjectSettings.asset:L182-L183`.
- **File liên quan:** `ProjectSettings/ProjectSettings.asset`, `Assets/Editor/GameBuilder.cs`.
- **Phương án xử lý tối thiểu:** Đặt `PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36` và `preferredInstallLocation = AndroidPreferredInstallLocation.Auto`.
- **Khả năng ảnh hưởng gameplay:** **Không (`0%`)**.
- **Phương pháp kiểm chứng:** `aapt2 dump badging` xác nhận `targetSdkVersion:'36'` và `installLocation` về `auto (0)`.
- **Yêu cầu rollback nếu cần:** Khôi phục 2 dòng trong `ProjectSettings.asset`.

---

### `P2-02` — Loại bỏ các tệp JSON không dùng trên Android khỏi `Assets/StreamingAssets/` và trùng lặp texture nền
- **ID:** `P2-02` | **Mức ưu tiên:** `P2`
- **Mô tả:** `Assets/StreamingAssets/google-services-desktop.json` và `server_log_config.json` không cần thiết trên Android nhưng vẫn bị đóng gói vào APK/AAB; hai ảnh sân bóng `5440x2720` mang 2 GUID riêng làm tốn gấp đôi dung lượng texture sân đấu (~`2–3 MB`).
- **Bằng chứng:** Danh sách tệp trong `Release/Android/TheSpikeCross-v1.0-arm64.apk` và `07_BACKGROUND_REPLACEMENT_SPEC.md`.
- **File liên quan:** `Assets/StreamingAssets/google-services-desktop.json`, `Assets/StreamingAssets/server_log_config.json`, `Assets/Resources/Background/volleyball-full-court-no-lines-5440x2720.png.meta`.
- **Phương án xử lý tối thiểu:** Loại trừ `server_log_config.json` / `google-services-desktop.json` khi build Android và bật override nén `ASTC 6x6` `maxTextureSize: 2048` đồng bộ cho `Resources/Background/...png.meta`.
- **Khả năng ảnh hưởng gameplay:** **Không (`0%`)**.
- **Phương pháp kiểm chứng:** Kiểm tra nội dung `.aab` gọn sạch và dung lượng giảm.
- **Yêu cầu rollback nếu cần:** `git checkout -- Assets/StreamingAssets/ Assets/Resources/Background/*.meta`.

---

### `P2-03` — Kiểm tra ẩn hoàn toàn HUD Debug `[INPUT_TRACE]` trên bản Release thương mại
- **ID:** `P2-03` | **Mức ưu tiên:** `P2`
- **Mô tả:** Dự án có hệ thống HUD & Console log `[INPUT_TRACE]` phục vụ kiểm thử đồ án. Trên bản thương mại Google Play cần đảm bảo cờ hiển thị debug overlay luôn tắt mặc định và không tiêu tốn I/O ghi log `Debug.Log` mỗi lần bấm nút trên máy người chơi.
- **Bằng chứng:** `Assets/Scripts/SpikeInputAdapter.cs` & `ScoreboardHudController.cs` (theo kiến trúc `[INPUT_TRACE]`).
- **File liên quan:** `Assets/Scripts/SpikeInputAdapter.cs`.
- **Phương án xử lý tối thiểu:** Bọc lệnh xuất `Debug.Log("[INPUT_TRACE]...")` hoặc HUD trace dưới `#if UNITY_EDITOR || DEVELOPMENT_BUILD` (hoặc đặt cờ mặc định `false` khi `!Debug.isDebugBuild`).
- **Khả năng ảnh hưởng gameplay:** **Không (`0%`)** — chỉ giảm overhead chuỗi log trên thiết bị thật.
- **Phương pháp kiểm chứng:** Chơi 1 trận trên bản `.aab` Release xác nhận góc trái trên không hiện chữ trace kỹ thuật và `adb logcat` sạch sẽ.
- **Yêu cầu rollback nếu cần:** Revert điều kiện `#if` trong `SpikeInputAdapter.cs`.

---

## PHẦN 4 — `P3` OPTIONAL HOUSEKEEPING (Tùy chọn, không bắt buộc cho đợt phát hành hiện tại)

### `P3-01` — Dọn thư mục bộ cài thô `Assets/Sdk/firebase_unity_sdk/*.unitypackage` (~`745 MB`) và các package không dùng
- **ID:** `P3-01` | **Mức ưu tiên:** `P3`
- **Mô tả:** `12` tệp `.unitypackage` cài đặt gốc của Firebase (`~745 MB`) đang nằm trong `Assets/Sdk/firebase_unity_sdk/`, cùng với các package chưa dùng trong runtime như `com.unity.analytics` (`3.8.2`) và `com.unity.ai.inference` (`2.6.1`). Chúng không gây lỗi bản build nhưng làm chậm thời gian mở project.
- **Bằng chứng:** `Assets/Sdk/firebase_unity_sdk/` và `Packages/manifest.json`.
- **File liên quan:** `Assets/Sdk/firebase_unity_sdk/*.unitypackage`, `Packages/manifest.json`.
- **Phương án xử lý tối thiểu:** Di chuyển thư mục lưu trữ `.unitypackage` ra ngoài `Assets/` (ví dụ `ThirdParty/Installers/`) ở giai đoạn bảo trì sau phát hành.
- **Khả năng ảnh hưởng gameplay:** **Không (`0%`)**.
- **Phương pháp kiểm chứng:** Mở lại Unity Editor kiểm tra `0` lỗi compile.
- **Yêu cầu rollback nếu cần:** Đưa lại thư mục nếu cần cài thêm module Firebase mới.

---

### `P3-02` — Tích hợp `Firebase Crashlytics` & `Firebase App Check (Play Integrity)` cho các bản cập nhật sau `v1.1+`
- **ID:** `P3-02` | **Mức ưu tiên:** `P3`
- **Mô tả:** Bổ sung Crashlytics giúp thu thập báo cáo lỗi thời gian thực chi tiết hơn Android Vitals, và Play Integrity App Check giúp chống giả mạo client ghi dữ liệu rác lên Firestore. Không bắt buộc cho đợt nộp `v1.0`.
- **Bằng chứng:** `Assets/Firebase/Editor/` hiện mới cài `App`, `Auth`, `Analytics`, `Firestore`.
- **File liên quan:** `Assets/Firebase/`, `10_DATA_SAFETY_ANSWERS.md` (cần tích thêm *Crash logs* nếu sau này cài Crashlytics).
- **Phương án xử lý tối thiểu:** Để dành cho bản cập nhật `v1.1` sau khi game đã lên Store ổn định.
- **Khả năng ảnh hưởng gameplay:** **Không (`0%`)**.
- **Phương pháp kiểm chứng:** Gửi crash test trên môi trường staging của `v1.1`.
- **Yêu cầu rollback nếu cần:** Không áp dụng ở giai đoạn `v1.0`.

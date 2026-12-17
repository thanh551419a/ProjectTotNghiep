# 01 — PROJECT AUDIT (PHASE 1 TECHNICAL BASELINE)

Tài liệu này ghi nhận kết quả kiểm toán trực tiếp mã nguồn, cấu hình Unity, chuỗi công cụ biên dịch Android và bản build hiện có trong workspace `Y:\Learn\ProjectTotNghiep` tại thời điểm `2026-12-18`. Mọi thông số đều trích xuất từ tệp thực tế, không suy đoán.

---

## 1. Cấu trúc Kho mã nguồn (Git Repositories & Working Tree)

Dự án gồm **2 kho Git lồng nhau** (cùng trỏ tới một remote repository nhưng quản lý 2 nhánh độc lập):

| Thành phần | Đường dẫn | Remote URL | Branch hiện tại | HEAD Commit Hash | Trạng thái Working Tree |
|---|---|---|---|---|---|
| **Workspace Root & Unity Project** | `Y:\Learn\ProjectTotNghiep` | `https://github.com/thanh551419a/ProjectTotNghiep.git` | `workspace-root` | `166ef936ea0986b67f6bd7c15aad8bf3af35587c` (`chore: reorganize workspace docs...`) | **Dirty** (có thay đổi chưa commit ở tài liệu và `BallFeedbackPresenter.cs`, `libSpikeCrossCore.so`, `SpikeCrossCore.dll`) |
| **C++20 Simulation Core** | `Y:\Learn\ProjectTotNghiep\core-os-lib` | `https://github.com/thanh551419a/ProjectTotNghiep.git` | `core-os-lib` | `f12c9bd46fe924bd036a040c3abbdbe36f417382` (`feat(core): add fixed 60Hz logic timestep...`) | **Dirty** (`6` file C++ đã chỉnh sửa chưa commit cho Spike/Bump Assist, được bảo toàn nguyên trạng) |

- **Các nhánh từ xa liên quan đã xác minh (`core-os-lib`):** `origin/core-os-lib`, `origin/feat/dong` (nhánh mã nguồn huấn luyện/tích hợp ML Decision Tree / Random Forest), `origin/AI`, `origin/unity-presentation`, `origin/workspace-root`.

---

## 2. Phiên bản Engine & Chuỗi công cụ Android (Toolchain)

| Hạng mục | Giá trị xác minh | Bằng chứng / Đường dẫn |
|---|---|---|
| **Unity Editor Version** | `6000.5.8f1 (5cb7df797b7d)` | `presentation layer/TheSpike/My project/ProjectSettings/ProjectVersion.txt:L1-L2` |
| **Android PlaybackEngine** | `C:\Program Files\Unity\Hub\Editor\6000.5.8f1\Editor\Data\PlaybackEngines\AndroidPlayer` | Thư mục cài đặt Unity Hub thực tế trên máy build |
| **Android SDK Platforms** | `android-34`, `android-36`, `android-37.0` | `.../AndroidPlayer/SDK/platforms/` |
| **Android SDK Build-Tools** | `36.0.0` (`aapt2`, `apksigner`, `zipalign`) | `.../AndroidPlayer/SDK/build-tools/36.0.0/` |
| **Android NDK** | `r27c` (`Pkg.Revision = 27.2.12479018`) | `.../AndroidPlayer/NDK/source.properties` & `Release/build_android_arm64/CMakeCache.txt` |
| **Gradle** | `9.1.0` | `.../AndroidPlayer/Tools/gradle/lib/gradle-core-api-9.1.0.jar` |
| **Android Gradle Plugin (AGP)** | `9.0.0` | `.../AndroidPlayer/Tools/GradleTemplates/baseProjectTemplate.gradle` (`com.android.tools.build:gradle:9.0.0`) |
| **Java Target Compatibility** | `JavaVersion.VERSION_17` (OpenJDK đi kèm Unity) | `Assets/Plugins/Android/mainTemplate.gradle:L84-L86` |
| **CMake (Native Core Build)** | CMake + Ninja (`CMAKE_BUILD_TYPE=Release`, `c++_static`, `C++20`) | `core-os-lib/Source/Simulation/CMakeLists.txt:L1-L82` & `Release/build_android_arm64/CMakeCache.txt` |

---

## 3. Cấu hình Định danh & Biên dịch Android (`PlayerSettings`)

Trích xuất từ `presentation layer/TheSpike/My project/ProjectSettings/ProjectSettings.asset` và đối chiếu với `aapt2 dump badging` trên APK đã xuất (`Release/Android/TheSpikeCross-v1.0-arm64.apk`):

| Thông số | Giá trị trong `ProjectSettings.asset` | Giá trị thực tế trong APK đã build | Vị trí bằng chứng |
|---|---|---|---|
| **Company Name** | `SpikeCrossStudio` | — | `ProjectSettings.asset:L15` |
| **Product Name** | `The Spike Cross` | `application-label:'The Spike Cross'` | `ProjectSettings.asset:L16`, `aapt2 dump badging` |
| **Package Name (Application ID)** | `com.projecttotnghiep.thespikecross` | `package: name='com.projecttotnghiep.thespikecross'` | `ProjectSettings.asset:L173-L174` |
| **Bundle Version (`versionName`)** | `1.0` | `versionName='1.0'` | `ProjectSettings.asset:L151` |
| **Android Version Code** | `1` | `versionCode='1'` | `ProjectSettings.asset:L180` |
| **Minimum SDK Version** | `26` (Android 8.0 Oreo) | `sdkVersion:'26'` | `ProjectSettings.asset:L181` |
| **Target SDK Version** | `0` (Automatic — chọn cao nhất ổn định) | `targetSdkVersion:'36'`, `compileSdkVersion='36'` | `ProjectSettings.asset:L182`, `aapt2 dump badging` |
| **Scripting Backend** | `1` (`IL2CPP`) | `libil2cpp.so` hiện diện trong APK | `ProjectSettings.asset:L710` |
| **Target Architectures** | `2` (`ARM64` / `arm64-v8a` duy nhất) | `native-code: 'arm64-v8a'` | `ProjectSettings.asset:L274` |
| **Strip Engine Code** | `1` (Enabled) | Enabled | `ProjectSettings.asset:L187` |
| **Screen Orientation** | `4` (`AutoRotation`: chỉ `LandscapeRight` + `LandscapeLeft`) | `screenOrientation=6` (`sensorLandscape`) | `ProjectSettings.asset:L59-L64` |
| **Preferred Install Location** | `1` (`preferExternal`) | `android:installLocation=2` (`preferExternal`) | `ProjectSettings.asset:L183` |
| **Internet Access** | `1` (`Require`) | `android.permission.INTERNET` | `ProjectSettings.asset:L276` |
| **Custom Keystore** | `0` (Disabled; `AndroidKeystoreName: ""`) | Ký bằng `CN=Android Debug, O=Android, C=US` | `ProjectSettings.asset:L277-L290`, `apksigner` |

---

## 4. Danh sách Scene Đưa vào Bản Build (`EditorBuildSettings.asset`)

Toàn bộ **12/12 Scene** đang bật (`enabled: 1`) trong `ProjectSettings/EditorBuildSettings.asset`:

| Build Index | Đường dẫn Scene | Vai trò trong Game |
|---:|---|---|
| `0` | `Assets/Scenes/MainMenu.unity` | Màn hình chính (Night Ticket Hub, chọn chế độ, cài đặt) |
| `1` | `Assets/Scenes/PvECampaign.unity` | Chọn màn chơi chiến dịch PvE theo sao |
| `2` | `Assets/Scenes/PvPArena.unity` | Đấu trường thách đấu đối thủ AI với cơ chế quay slot ẩn & đặt cược Kim cương ảo |
| `3` | `Assets/Scenes/ShopScouting.unity` | Chiêu mộ nhân vật (Gacha `x1` / `x10`, bảng tỉ lệ rơi `D-` đến `S`) |
| `4` | `Assets/Scenes/PlayerManagement.unity` | Quản lý đội hình nhân vật |
| `5` | `Assets/Scenes/PlayerUpgrade.unity` | Nâng cấp/giảm chỉ số (`ATK`, `DEF`, `SPD`, `JMP`) và Breakthrough |
| `6` | `Assets/Scenes/InventoryVault.unity` | Kho vật phẩm và mảnh ghép |
| `7` | `Assets/Resources/New Scene.unity` | Sân đấu Exhibition / Fallback Scene gốc |
| `8` | `Assets/Scenes/GameplayStage.unity` | Sân thi đấu chính thức cho PvE & PvP Arena |
| `9` | `Assets/Scenes/TutorialStage1.unity` | Màn hướng dẫn tương tác 1 (Di chuyển & Đỡ bóng `Bump`) |
| `10` | `Assets/Scenes/TutorialStage2.unity` | Màn hướng dẫn tương tác 2 (Chuyền bóng `Set` & Giao bóng) |
| `11` | `Assets/Scenes/TutorialStage3.unity` | Màn hướng dẫn tương tác 3 (Nhảy đập bóng `Spike`) |

- **Kiểm tra tham chiếu Script:** Quét tự động toàn bộ `3,698` `MonoBehaviour` instances trên cả `12` Scene và `4` Prefab cho kết quả **`0` missing script GUID**.

---

## 5. Android Manifest, Gradle Templates & Quyền Ứng dụng (Merged Permissions)

### 5.1. Các tệp cấu hình Gradle & Manifest trong `Assets/Plugins/Android/`
1. `Assets/Plugins/Android/mainTemplate.gradle`:
   - EDM4U (`ExternalDependencyManager`) đã inject kho Maven nội bộ `Assets/GeneratedLocalRepo/Firebase/m2repository` và 7 gói AAR/JAR của Firebase `14.2.0`.
   - Cấu hình `ndkPath`, `compileSdk`, `minSdk`, `targetSdk`, `abiFilters` qua biến template chuẩn của Unity 6.
2. `Assets/Plugins/Android/settingsTemplate.gradle` & `Assets/Plugins/Android/gradleTemplate.properties`:
   - Bật `android.useAndroidX=true`, `unityStreamingAssets`, tối ưu JVM heap `-Xmx4096M`.
3. `Assets/Plugins/Android/FirebaseApp.androidlib/`:
   - Chứa `AndroidManifest.xml` tối giản (`package="com.google.firebase.app.unity"`) và `res/values/google-services.xml` sinh tự động từ `Assets/google-services.json`.

### 5.2. Danh sách Android Permissions thực tế sau Manifest Merger
Trích xuất bằng `aapt2 dump badging Release/Android/TheSpikeCross-v1.0-arm64.apk`:

| Android Permission | Nguồn sinh ra | Đánh giá cho bản Release |
|---|---|---|
| `android.permission.INTERNET` | Unity `PlayerSettings` + Firebase + HTTPS Sink | **Hợp lệ & Bắt buộc** |
| `android.permission.ACCESS_NETWORK_STATE` | Firebase SDK / Unity Networking | **Hợp lệ & Bắt buộc** |
| `com.android.vending.BILLING` | Package `com.unity.purchasing@4.15.1` + `Assets/Resources/BillingMode.json` | **DƯ THỪA (`P1`)** — Game không bán IAP tiền thật; quyền này khiến Google Play gắn nhãn "In-app purchases" sai thực tế |
| `com.google.android.gms.permission.AD_ID` | `com.google.firebase:firebase-analytics:24.0.0` | **CẦN KHAI BÁO HOẶC GỠ (`P1`)** — Bắt buộc khai báo "Uses Advertising ID for Analytics" trên Play Console, hoặc xóa quyền bằng `tools:node="remove"` nếu không dùng |
| `android.permission.ACCESS_ADSERVICES_AD_ID` | `play-services-measurement-api` (Firebase Analytics) | Đi kèm Privacy Sandbox AdServices của Firebase Analytics |
| `android.permission.ACCESS_ADSERVICES_ATTRIBUTION` | `play-services-measurement-api` (Firebase Analytics) | Đi kèm Attribution API của Firebase Analytics |
| `android.permission.WAKE_LOCK` | Firebase Common / Measurement background worker | Chuẩn hệ thống Firebase |
| `com.google.android.finsky.permission.BIND_GET_INSTALL_REFERRER_SERVICE` | Firebase Analytics Play Install Referrer | Chuẩn hệ thống Firebase Analytics |
| `com.google.android.providers.gsf.permission.READ_GSERVICES` | Google Play Services Base | Chuẩn hệ thống Google Play Services |
| `com.projecttotnghiep.thespikecross.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION` | AndroidX Core (`targetSdk >= 33`) | Chuẩn bảo mật Android 13+ |

---

## 6. Third-Party SDKs, Native Libraries & Tích hợp Backend

### 6.1. Unity Packages (`Packages/manifest.json`)
- **Đang sử dụng thực tế trong Runtime:**
  - `com.unity.cinemachine: 3.1.6` (Dual-VCam điều khiển camera sân đấu `CameraFollow.cs`).
  - `com.unity.inputsystem: 1.19.0` + Legacy Input (`activeInputHandler: 2` — Both).
  - `com.unity.ugui: 2.0.0` (Canvas UI & TextMeshPro).
- **Gói không dùng trong Runtime hoặc chỉ phục vụ Editor (nên dọn ở nhánh Release hoặc lưu ý tác động):**
  - `com.unity.purchasing: 4.15.1` (**Không có bất kỳ script nào trong `Assets/Scripts/` gọi `UnityEngine.Purchasing`**, nhưng tự động chèn `com.android.vending.BILLING` và `ProxyBillingActivity` vào APK!).
  - `com.unity.analytics: 3.8.2` (Legacy Unity Services Analytics, không được gọi bởi mã game).
  - `com.unity.ai.inference: 2.6.1` (Sentis/Inference package chưa được gọi trong runtime hiện tại).
  - `com.unity.ai.assistant: 2.19.0-pre.2`, `com.coplaydev.unity-mcp` (Chỉ chạy trong Editor).
- **Tệp cài đặt SDK thô nằm thừa trong `Assets/Sdk/`:**
  - `Assets/Sdk/firebase_unity_sdk/*.unitypackage` gồm `12` tệp `.unitypackage` nặng tổng cộng **~`745 MB`**. Chúng không bị đóng gói vào APK, nhưng làm phình AssetDatabase và kho lưu trữ.

### 6.2. Native Libraries (`13` thư viện `.so` trong `lib/arm64-v8a/`)
1. **Lõi mô phỏng C++20 riêng của dự án:**
   - `Assets/Plugins/Android/libs/arm64-v8a/libSpikeCrossCore.so` (`6,631,528 B` trên đĩa chứa debug symbols; sau khi Unity strip còn `1,259,952 B` uncompressed trong APK). Biên dịch từ `core-os-lib/Source/Simulation/CMakeLists.txt` (`ANDROID_ABI=arm64-v8a`, `ANDROID_PLATFORM=android-24`, `ANDROID_STL=c++_static`).
   - Bản Windows Editor: `Assets/Plugins/x86_64/SpikeCrossCore.dll` (gọi qua P/Invoke C-ABI tại `Assets/Scripts/Native/SpikeNativeBridge.cs`).
2. **Unity Engine & IL2CPP Runtime (`7` thư viện):**
   - `libunity.so`, `libil2cpp.so`, `libmain.so`, `libgame.so` (GameActivity), `libswappywrapper.so` (Frame Pacing), `libc++_shared.so`, `lib_burst_generated.so`.
3. **Firebase C++ / Android Native Wrappers (`5` thư viện):**
   - `libFirebaseCppApp-14_2_0.so`, `libFirebaseCppAuth.so`, `libFirebaseCppAnalytics.so`, `libFirebaseCppFirestore.so`, `libdatastore_shared_counter.so`.

### 6.3. Tích hợp Firebase & Máy chủ Backend (`Assets/Scripts/Telemetry/`)
1. **Firebase Project (`Assets/google-services.json`):**
   - `project_id`: `the-spike-99bb9` | `project_number`: `162479715134`
   - `mobilesdk_app_id`: `1:162479715134:android:d22dc52ee66a1aa514b26f`
   - `package_name`: `com.projecttotnghiep.thespikecross` (`oauth_client: []` — chưa đăng ký SHA-1/SHA-256 chứng chỉ ký Release).
   - Các dịch vụ đang chạy: **Anonymous Authentication**, **Google Analytics for Firebase**, **Cloud Firestore** (`users/{uid}` và `matches/{match_doc}`).
2. **Backend Log Server (`pve-log-server` trên VPS):**
   - Triển khai tại `Assets/Scripts/Telemetry/PveLogServerConfig.cs`, `PveLogServerSink.cs`, `PinnedSha256CertificateHandler.cs`.
   - Gửi song song các gói JSON `Start`, `Action` (tối đa `1000` frames/gói, `< 1 MB`), `End` qua `POST https://103.77.208.216:8443/api/v1/logs` kèm header `X-API-Key` và ghim chứng chỉ tự ký SHA-256 (`PinnedSha256CertificateHandler`).
   - **CẢNH BÁO BẢO MẬT NGHIÊM TRỌNG (`P0-03`):** Tệp `Assets/StreamingAssets/pve_log_config.local.json` chứa khóa `apiKey` thật đang bị đóng gói trực tiếp vào `Release/Android/TheSpikeCross-v1.0-arm64.apk` (`assets/pve_log_config.local.json`).
3. **Client Log cũ không hoạt động:**
   - `Assets/Scripts/Telemetry/MatchRallyLogClient.cs` (`enableServerLogging = false`, endpoint placeholder `https://your-vps-domain.com`) và `Assets/StreamingAssets/server_log_config.json` (`enabled: false`).

---

## 7. Các Editor Script Ghi đè Cấu hình Build (Build Override Hooks)

Đã kiểm tra toàn bộ `18` tệp trong `Assets/Editor/` và xác định **2 script can thiệp trực tiếp vào quá trình cấu hình & build Android**:

1. **`Assets/Editor/GameBuilder.cs` (`[InitializeOnLoadMethod]` — RỦI RO GHI ĐÈ CẤU HÌNH `P0-04`):**
   - Tại `L20-L72`, phương thức `RegisterBrandingSyncOnLoad()` gắn vào `EditorApplication.delayCall` mỗi khi mở Unity Editor hoặc reload domain, tự động gọi `SyncGraduationBrandingSettings()` để **ép buộc**:
     - `PlayerSettings.companyName = "SpikeCrossStudio"` (`L14, L36-L40`)
     - `PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.projecttotnghiep.thespikecross")` (`L15, L42-L54`)
     - Gán lại icon `Assets/Resources/NightTicketSprites/fini_icon_volleyball.png` nếu slot icon trống (`L16, L57-L65`).
   - Tại `L309-L361`, `BuildAndroidApk()` ép cứng `EditorUserBuildSettings.buildAppBundle = false;` (`L319`), xuất file `.apk` với `BuildOptions.None` và chưa có hàm `BuildAndroidAab()`.
   - **Hệ quả:** Nếu chỉ sửa `Company Name` hoặc `Package Name` trong giao diện `Project Settings` mà không cập nhật hằng số trong `GameBuilder.cs`, Unity sẽ tự động ghi đè lại giá trị cũ ngay lần compile kế tiếp!
2. **`Assets/Editor/AndroidGradleUriSpaceFixer.cs` (`[InitializeOnLoad]`, `IPreprocessBuildWithReport`, `IPostGenerateGradleAndroidProject` — GIỮ NGUYÊN):**
   - Tự động mã hóa khoảng trắng thành `%20` cho đường dẫn `file:///.../presentation%20layer/TheSpike/My%20project/Assets/GeneratedLocalRepo/Firebase/m2repository` trong `mainTemplate.gradle` và project Gradle xuất ra. Script này khắc phục lỗi `Cannot convert URI ... to a file` của Gradle 9 trên đường dẫn chứa dấu cách và hoàn toàn an toàn cho bản Release.

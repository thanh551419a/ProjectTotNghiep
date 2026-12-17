# 02 — ANDROID RELEASE READINESS (PHASE 2 ASSESSMENT & REMEDIATION)

Tài liệu này đối chiếu trạng thái kỹ thuật hiện tại của dự án và artifact `Release/Android/TheSpikeCross-v1.0-arm64.apk` (`74,230,584 bytes` ≈ `70.79 MB`) với các yêu cầu kỹ thuật bắt buộc của **Google Play Console (2026)**.

---

## 1. Bảng Tổng hợp Trạng thái Sẵn sàng Kỹ thuật

| Hạng mục kiểm tra | Yêu cầu của Google Play | Kết quả thực tế | Trạng thái | Mức ưu tiên |
|---|---|---|---|---|
| **Android App Bundle (`.aab`)** | Bắt buộc tải lên `.aab` cho ứng dụng mới | Chưa có tệp `.aab` trong workspace; `GameBuilder.cs:L319` đang đặt `buildAppBundle = false` | **NOT VERIFIED / FAIL** | **P0** |
| **Target API Level** | Tối thiểu **API 35** (hiện tại) và **API 36 (Android 16)** từ `31/08/2026` | APK đã build đạt `targetSdkVersion = 36`, `compileSdkVersion = 36` (`minSdkVersion = 26`) | **PASS** *(cần khóa cố định `36` thay vì `Automatic = 0`)* | P2 |
| **ARM64 Compatibility** | Bắt buộc hỗ trợ `arm64-v8a` | `AndroidTargetArchitectures = 2` (`arm64-v8a`), toàn bộ 13 `.so` là ELF 64-bit ARM aarch64 | **PASS** | — |
| **16 KB Memory Page Size (ELF)** | Mọi thư viện `.so` 64-bit phải có `LOAD` segment alignment `>= 0x4000` (`16 KB`) | `12/13` `.so` đạt `0x4000`; **`libSpikeCrossCore.so` bị `0x1000` (`4 KB`)** | **FAIL** | **P0** |
| **ZIP Alignment (`4B` & `16KB`)** | `zipalign` hợp lệ; trong AAB các `.so` không nén phải căn lề `16 KB` | APK hiện tại vượt `zipalign -c -v 4` & `-P 16`, nhưng `.so` đang nén (`extractNativeLibs="true"`). Kiểm tra trên `.aab` chưa thực hiện | **NOT VERIFIED ON AAB** | **P0** |
| **Release Signing** | Ký bằng Upload Keystore riêng (không dùng Debug key) | APK đang ký bằng `CN=Android Debug, O=Android, C=US` (`androidUseCustomKeystore = 0`) | **FAIL** | **P0** |
| **Development Build & Script Debugging** | Tắt hoàn toàn `android:debuggable` và Script Debugging | `BuildOptions.None`; Manifest không có cờ `android:debuggable="true"` | **PASS** | — |
| **Cleartext Traffic (HTTP)** | Tắt HTTP không mã hóa (`usesCleartextTraffic=false`) | Không khai báo `usesCleartextTraffic` -> mặc định `false` trên `targetSdkVersion >= 28` | **PASS** | — |
| **HTTPS & Chứng chỉ TLS** | Mọi kết nối mạng dùng HTTPS tin cậy, không lộ khóa bí mật | Firebase dùng TLS chuẩn; VPS `103.77.208.216:8443` dùng HTTPS tự ký (ghim SHA-256) **nhưng làm lộ `X-API-Key` trong `StreamingAssets`** | **FAIL** | **P0 / P1** |
| **Android Permissions tối giản** | Chỉ xin quyền thực sự sử dụng | Dư quyền `com.android.vending.BILLING` (do gói IAP thừa); có `AD_ID` cần khai báo hoặc gỡ | **FAIL** | **P1** |
| **Native Debug Symbols (`.zip`)** | Khuyến nghị cao / bắt buộc để giải mã Crash & ANR IL2CPP/C++ trên Play Console | Chưa bật xuất `symbols.zip` (`AndroidCreateSymbols` đang tắt) | **WARN** | **P1** |
| **Application Size** | Base module AAB `<= 200 MB` | APK `arm64-v8a` chỉ nặng `70.79 MB` (rất gọn, nằm sâu dưới ngưỡng `200 MB`) | **PASS** | P2 *(tối ưu ảnh trùng)* |
| **Missing Scripts / References** | Không có MonoBehaviour gãy GUID | Quét `12` Scenes + `4` Prefabs (`3,698` components): **`0` missing scripts** | **PASS** | — |
| **Manifest Merger** | Không xung đột Activity/Provider/Permission | Merge thành công `UnityGameActivity` + `FirebaseInitProvider` + `GoogleApiActivity` | **PASS** *(trừ `ProxyBillingActivity` thừa)* | P1 |
| **Build Settings & Scene List** | Đủ scene, đúng scene khởi đầu `index 0` | `12` scenes đều bật, `[0] = Assets/Scenes/MainMenu.unity` | **PASS** | — |

---

## 2. Phân tích Chi tiết các Kiểm tra Phụ thuộc AAB (`NOT VERIFIED`)

Do workspace hiện chưa có bản build `.aab` (và nguyên tắc kiểm toán Read-Only cấm chạy build ghi đè cấu hình dự án đang đóng băng), các hạng mục sau được đánh dấu **`NOT VERIFIED`** và phải chạy kiểm chứng ngay khi xuất `.aab` trên nhánh `release/google-play`:

1. **Cấu trúc Base Module `base/manifest/AndroidManifest.xml` và `BundleConfig.pb`** bên trong tệp `.aab`.
2. **Kiểm tra `bundletool build-apks --mode=universal` / split APKs:** Xác nhận khi AGP `9.0.0` đóng gói `.aab` với `extractNativeLibs="false"` (uncompressed `.so`), toàn bộ `13` tệp `.so` trong split `base-arm64_v8a.apk` đều nằm tại offset chia hết cho `16384` (`zipalign -c -P 16 -v 4`).
3. **Tệp `*-symbols.zip`** chứa bảng ký hiệu `libil2cpp.dbg.so`, `libunity.sym.so` và `libSpikeCrossCore.so` chưa strip để tải lên Play Console.

---

## 3. Phân tích Kích thước Ứng dụng (`70.79 MB` APK)

Phân rã dung lượng bên trong `Release/Android/TheSpikeCross-v1.0-arm64.apk`:

- **Thư mục `lib/arm64-v8a/` (`13` thư viện `.so`):** ~`68.1 MB` trước nén (~`28–32 MB` sau nén Deflate trong APK), lớn nhất là `libil2cpp.so` (`33.34 MB`), `libunity.so` (`19.99 MB`), `libFirebaseCppFirestore.so` (`6.06 MB`), `libFirebaseCppApp-14_2_0.so` (`4.20 MB`), `libFirebaseCppAuth.so` (`2.17 MB`), `libSpikeCrossCore.so` (`1.26 MB`).
- **Tài nguyên Unity (`assets/bin/Data/`):** ~`38 MB` (sprites, backgrounds, font, `BoomJump.wav`, metadata IL2CPP).
- **Lãng phí dung lượng đã phát hiện (`P2`):**
  1. Hai tệp ảnh sân đấu `5440x2720` (`Assets/Art/Background/volleyball-full-court-no-lines-5440x2720.png` và `Assets/Resources/Background/volleyball-full-court-no-lines-5440x2720.png`) giống hệt nhau từng byte nhưng mang **2 GUID khác nhau**, khiến Unity nén và đóng gói texture `2048x1024` hai lần vào build.
  2. Các tệp không cần thiết trên Android nằm trong `Assets/StreamingAssets/`:
     - `pve_log_config.local.json` (**BẮT BUỘC XÓA KHỎI BUILD — `P0-03`** vì chứa API key thật).
     - `google-services-desktop.json` (bản sinh cho Editor Desktop của Firebase, không cần đóng gói lên thiết bị Android — `P2`).
     - `server_log_config.json` (cấu hình cũ `enabled: false` của `MatchRallyLogClient` không còn sử dụng — `P2`).

---

## 4. Hướng dẫn Khắc phục Riêng cho Từng Vấn đề Kỹ thuật

### 4.1. Khắc phục thiếu bản build `.aab` & Native Debug Symbols (`P0-02` / `P1-04`)
- **Vị trí sửa (trên nhánh `release/google-play`):** `Assets/Editor/GameBuilder.cs`.
- **Cách khắc phục:**
  - Bổ sung phương thức `BuildAndroidAab()` thiết lập:
    - `EditorUserBuildSettings.buildAppBundle = true;`
    - `EditorUserBuildSettings.androidCreateSymbols = AndroidCreateSymbols.Public;` (hoặc `Debugging` để tạo gói `.zip` symbol tải lên Play Console).
    - `BuildOptions.None` (tuyệt đối không bật `BuildOptions.Development` hoặc `AllowDebugging`).
  - Xem quy trình chi tiết tại `05_AAB_BUILD_GUIDE.md`.

### 4.2. Khắc phục lỗi `16 KB` Memory Page Size trên `libSpikeCrossCore.so` (`P0-01`)
- **Vị trí sửa:** `core-os-lib/Source/Simulation/CMakeLists.txt`.
- **Cách khắc phục:** Thêm cờ liên kết ELF `16 KB` cho target Android:
  ```cmake
  if(ANDROID)
      target_link_options(SpikeCrossCore PRIVATE "-Wl,-z,max-page-size=16384")
  endif()
  ```
- Biên dịch lại `libSpikeCrossCore.so` bằng NDK `r27c` và kiểm tra `llvm-readelf -l` xác nhận mọi `LOAD` segment đều có `Align = 0x4000`. Xem chi tiết tại `03_NATIVE_16KB_AUDIT.md`.

### 4.3. Khắc phục quyền thừa `com.android.vending.BILLING` và `ProxyBillingActivity` (`P1-01`)
- **Nguyên nhân:** `Packages/manifest.json` khai báo `"com.unity.purchasing": "4.15.1"` và `Assets/Resources/BillingMode.json` tồn tại, dù mã nguồn game hoàn toàn không có tính năng mua hàng trong ứng dụng (IAP).
- **Cách khắc phục tối thiểu (0 ảnh hưởng gameplay):**
  1. Gỡ dòng `"com.unity.purchasing": "4.15.1"` khỏi `presentation layer/TheSpike/My project/Packages/manifest.json`.
  2. Xóa `Assets/Resources/BillingMode.json` (và `.meta`).
  3. Kiểm tra lại bằng `aapt2 dump permissions` đảm bảo `com.android.vending.BILLING` biến mất hoàn toàn.

### 4.4. Xử lý quyền `com.google.android.gms.permission.AD_ID` (`P1-02`)
- **Nguyên nhân:** `firebase-analytics:24.0.0` tự động merge quyền `AD_ID` vào Manifest.
- **Hai phương án lựa chọn (chốt tại `23_USER_CONFIRMATIONS.md`):**
  - **Phương án A ( Giữ nguyên mặc định Firebase Analytics — Khuyến nghị cho game đối tượng `13+`):** Giữ quyền `AD_ID`, và khi nộp trên Play Console chọn **"Yes, my app uses Advertising ID -> App functionality / Analytics"** (không hiển thị quảng cáo).
  - **Phương án B (Không thu thập Advertising ID tuyệt đối):** Tạo `Assets/Plugins/Android/AndroidManifest.xml` với thẻ `<uses-permission android:name="com.google.android.gms.permission.AD_ID" tools:node="remove"/>` và tắt thu thập Ad ID trong metadata Firebase.

### 4.5. Khắc phục rò rỉ `pve_log_config.local.json` và rủi ro IP HTTPS tự ký (`P0-03` / `P1-03`)
- **Cách khắc phục bắt buộc trước khi xuất `.aab` thương mại:**
  1. Di chuyển `pve_log_config.local.json` ra ngoài `Assets/StreamingAssets/` khi chạy bản build Store (ví dụ: loại trừ bằng `IPreprocessBuildWithReport` hoặc chỉ nạp cấu hình dev trong `#if UNITY_EDITOR || DEVELOPMENT_BUILD`).
  2. Nếu doanh nghiệp vẫn muốn thu thập log trận đấu lên VPS trong bản Production trên Google Play:
     - Chuyển endpoint từ địa chỉ IP thô `https://103.77.208.216:8443` + chứng chỉ tự ký sang **tên miền HTTPS chính thức dùng chứng chỉ CA công cộng (Let's Encrypt / Cloudflare TLS)** (tránh đứt kết nối vĩnh viễn khi chứng chỉ tự ký hết hạn hoặc đổi IP VPS).
     - Thay cơ chế dùng chung 1 `X-API-Key` tĩnh trên client bằng việc xác thực **Firebase ID Token (`Authorization: Bearer <firebase_id_token>`)** từ `FirebaseAuth.CurrentUser.TokenAsync(false)` hoặc tắt hẳn kênh VPS `PveLogServerSink` ở bản Store đầu tiên (chỉ giữ Firestore với Firestore Security Rules chặt theo `request.auth.uid == resource.data.user_id`).

### 4.6. Khóa cố định `Target SDK Version = 36` và `Install Location = Auto` (`P2-01`)
- **Nguyên nhân:** Trong `ProjectSettings.asset`, `AndroidTargetSdkVersion` đang để `0` (Automatic), trong khi thư mục `SDK/platforms/` của Unity `6000.5.8f1` đã có sẵn thư mục preview `android-37.0`. Để tránh Unity tự động nhảy lên API 37 beta trong các bản cập nhật sau, nên đặt tường minh `PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36` và đổi `AndroidPreferredInstallLocation` từ `preferExternal (1)` về `Auto (0)` hoặc `ForceInternal (2)` để tránh lỗi nạp thư viện native `.so` trên thẻ nhớ ngoài đời cũ.

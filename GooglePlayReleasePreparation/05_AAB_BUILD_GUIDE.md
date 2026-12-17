# 05 — ANDROID APP BUNDLE (`.aab`) RELEASE BUILD & VERIFICATION GUIDE

> **LƯU Ý ĐÓNG BĂNG:** Quy trình trong tài liệu này chỉ được thực thi **sau khi kết thúc bảo vệ đồ án tốt nghiệp**, trên nhánh tách biệt `release/google-play`.

---

## 1. Điều kiện Tiên quyết Trước khi Xuất `.aab`

Trước khi chạy lệnh build `.aab`, toàn bộ các hạng mục `P0` và `P1` sau phải hoàn tất trên nhánh `release/google-play`:
1. `libSpikeCrossCore.so` đã được biên dịch lại với `-Wl,-z,max-page-size=16384` và đạt `LOAD Align = 0x4000` (`03_NATIVE_16KB_AUDIT.md`).
2. `GameBuilder.cs`, `ProjectSettings.asset`, và `Assets/google-services.json` đã cập nhật sang **Tên thương hiệu mới**, **Tên công ty mới** và **Package Name mới** (`06_BRANDING_REPLACEMENT_PLAN.md`).
3. Hai tệp ảnh sân bóng `volleyball-full-court-no-lines-5440x2720.png` (và các tài nguyên `UNKNOWN` nếu có) đã được thay thế hợp lệ (`07_BACKGROUND_REPLACEMENT_SPEC.md`).
4. Tệp `Assets/StreamingAssets/pve_log_config.local.json` đã được đưa ra khỏi dữ liệu đóng gói (`P0-03`).
5. Package thừa `com.unity.purchasing` và `Assets/Resources/BillingMode.json` đã được gỡ bỏ (`P1-01`).
6. Upload Keystore thật đã được khởi tạo bên ngoài thư mục Git (`04_KEYSTORE_AND_SIGNING_GUIDE.md`).

---

## 2. Cấu hình Build Chuẩn cho Google Play Production

Bảng cấu hình bắt buộc cho phương thức `GameBuilder.BuildAndroidAab()` trên Unity `6000.5.8f1`:

| Thiết lập Unity | Giá trị bắt buộc | Giải thích kỹ thuật |
|---|---|---|
| `EditorUserBuildSettings.buildAppBundle` | `true` | Xuất định dạng `.aab` thay vì `.apk` |
| `EditorUserBuildSettings.androidCreateSymbols` | `AndroidCreateSymbols.Public` *(hoặc `Debugging`)* | Xuất tệp `*-symbols.zip` đi kèm để giải mã stack trace C++ / IL2CPP trên Google Play Console |
| `BuildPlayerOptions.options` | `BuildOptions.None` | Tắt `Development Build`, tắt `Script Debugging`, tắt `Autoconnect Profiler` |
| `PlayerSettings.SetScriptingBackend(Android)` | `ScriptingImplementation.IL2CPP` | Đã bật sẵn (`1`) |
| `PlayerSettings.Android.targetArchitectures` | `AndroidArchitecture.ARM64` | Đã bật sẵn (`2` — `arm64-v8a`) |
| `PlayerSettings.Android.minSdkVersion` | `AndroidSdkVersions.AndroidApiLevel26` | Android 8.0+ |
| `PlayerSettings.Android.targetSdkVersion` | `(AndroidSdkVersions)36` | Khóa tường minh API 36 (Android 16), không để `Automatic (0)` |
| `PlayerSettings.Android.preferredInstallLocation` | `AndroidPreferredInstallLocation.Auto` | Đổi từ `PreferExternal` về `Auto` |
| `PlayerSettings.Android.bundleVersionCode` | Tăng tuyến tính (`1`, `2`, `3`, ...) | Mỗi bản `.aab` tải lên bất kỳ track nào của Play Console phải có `versionCode` lớn hơn mọi bản trước đó |
| `PlayerSettings.stripEngineCode` | `true` | Giảm kích thước `libunity.so` / `libil2cpp.so` |

---

## 3. Quy trình Build `.aab` Từng bước (Command-Line / Batchmode)

### Bước 1 — Nạp biến môi trường Upload Keystore trong phiên PowerShell (không ghi ra đĩa)
```powershell
$env:ANDROID_KEYSTORE_PATH = "C:\Users\thanh\.android-release-keys\volleyball_upload_key.jks"
$env:ANDROID_KEYALIAS_NAME = "upload"

$ksSecure = Read-Host "Nhap Keystore Password" -AsSecureString
$env:ANDROID_KEYSTORE_PASS = [Runtime.InteropServices.Marshal]::PtrToStringAuto(
    [Runtime.InteropServices.Marshal]::SecureStringToBSTR($ksSecure)
)

$kaSecure = Read-Host "Nhap Key Alias Password" -AsSecureString
$env:ANDROID_KEYALIAS_PASS = [Runtime.InteropServices.Marshal]::PtrToStringAuto(
    [Runtime.InteropServices.Marshal]::SecureStringToBSTR($kaSecure)
)
```

### Bước 2 — Chạy Unity Batchmode Build (Đóng Unity Editor trước khi chạy batchmode)
```powershell
$unity = "C:\Program Files\Unity\Hub\Editor\6000.5.8f1\Editor\Unity.exe"
$project = "Y:\Learn\ProjectTotNghiep\presentation layer\TheSpike\My project"
$logFile = "Y:\Learn\ProjectTotNghiep\Release\Android\aab_build.log"

& $unity -quit -batchmode -nographics `
  -projectPath $project `
  -buildTarget Android `
  -executeMethod GameBuilder.BuildAndroidAab `
  -logFile $logFile
```
*(Ghi chú: Hook `Assets/Editor/AndroidGradleUriSpaceFixer.cs` sẽ tự động kích hoạt trong `IPreprocessBuildWithReport` và `IPostGenerateGradleAndroidProject` để xử lý khoảng trắng trong đường dẫn `presentation layer/TheSpike/My project`).*

### Bước 3 — Xóa biến môi trường nhạy cảm khỏi phiên PowerShell ngay sau khi build xong
```powershell
Remove-Item Env:\ANDROID_KEYSTORE_PASS -ErrorAction SilentlyContinue
Remove-Item Env:\ANDROID_KEYALIAS_PASS -ErrorAction SilentlyContinue
```

### Kết quả Đầu ra Mong đợi trong `Y:\Learn\ProjectTotNghiep\Release\Android\`
1. `<new-brand>-v1.0.0-vc1.aab` (~`65–72 MB`) — Tệp tải lên Google Play Console.
2. `<new-brand>-v1.0.0-vc1-1.0.0-v1.symbols.zip` (hoặc `*.symbols.zip`) — Bảng ký hiệu native tải lên mục **Native debug symbols** của bản phát hành trên Google Play Console.

---

## 4. Quy trình Kiểm chứng `.aab` Toàn diện Trước khi Gửi Doanh nghiệp

Chạy script tự động `GooglePlayReleasePreparation\tools\verify_android_release.ps1` hoặc thực hiện 5 phép kiểm tra độc lập sau:

### Kiểm tra 1 — Cấu trúc bên trong `.aab` & Không rò rỉ tệp bí mật
`.aab` là một tệp nén chuẩn ZIP. Liệt kê nội dung để xác nhận:
- **CÓ** `base/manifest/AndroidManifest.xml`, `base/dex/classes.dex`, `base/lib/arm64-v8a/libSpikeCrossCore.so`, `base/lib/arm64-v8a/libil2cpp.so`.
- **TUYỆT ĐỐI KHÔNG CÓ** `base/assets/pve_log_config.local.json`, không có `.keystore` / `.jks`.

### Kiểm tra 2 — Xác nhận `16 KB` ELF Alignment trên mọi tệp `.so` bên trong `.aab`
Giải nén tạm `base/lib/arm64-v8a/*.so` và chạy `llvm-readelf -l`:
- Tất cả `13/13` tệp `.so` phải có mọi dòng `LOAD` đạt `Align = 0x4000`.

### Kiểm tra 3 — Xác nhận Chữ ký Upload Keystore (Không phải `Android Debug`)
Chạy `jarsigner -verify -verbose -certs` trên `.aab`:
- Trả về `jar verified.` và chứng chỉ ký thuộc Upload Keystore thật.

### Kiểm tra 4 — Sinh APK thử nghiệm bằng `bundletool` & Kiểm tra `16 KB` ZIP Alignment + Cài đặt Thiết bị Thật
Tải `bundletool-all.jar` chính thức của Google từ GitHub `google/bundletool` và chạy:
```powershell
$java = "C:\Program Files\Unity\Hub\Editor\6000.5.8f1\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin\java.exe"
$zipalign = "C:\Program Files\Unity\Hub\Editor\6000.5.8f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\build-tools\36.0.0\zipalign.exe"
$aapt2 = "C:\Program Files\Unity\Hub\Editor\6000.5.8f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\build-tools\36.0.0\aapt2.exe"

& $java -jar bundletool-all.jar build-apks `
  --bundle="Release\Android\<app-release>.aab" `
  --output="Release\Android\test_bundle.apks" `
  --mode=universal `
  --ks="$env:ANDROID_KEYSTORE_PATH" `
  --ks-key-alias="upload"
```
Giải nén `universal.apk` từ `test_bundle.apks`, sau đó:
1. Chạy `& $zipalign -c -P 16 -v 4 universal.apk` -> Bắt buộc báo **`Verification successful`**.
2. Chạy `& $aapt2 dump badging universal.apk`:
   - Kiểm tra `package: name='<new.package.name>' versionCode='1' versionName='1.0.0'`.
   - Kiểm tra `targetSdkVersion:'36'`.
   - Kiểm tra **KHÔNG CÒN** `uses-permission: name='com.android.vending.BILLING'`.
3. Cài đặt lên điện thoại Android ARM64 thật qua `bundletool install-apks --apks=test_bundle.apks` và chạy toàn bộ danh mục kiểm thử tại `18_RELEASE_QA_CHECKLIST.md`.

### Kiểm tra 5 — Tải thử lên Track `Internal Testing` của Google Play Console
- Không bao giờ đẩy thẳng bản `.aab` đầu tiên lên `Production`.
- Tải `.aab` + `*.symbols.zip` lên **Internal Testing** trước để trình kiểm tra tự động của Google Play xác nhận:
  - `16 KB` page size badge = **Supports 16 KB page sizes**.
  - Pre-launch Report (Firebase Test Lab tự động của Play Console) chạy qua tối thiểu 5–10 thiết bị thật = **`0` crashes, `0` ANRs, `0` security vulnerabilities**.

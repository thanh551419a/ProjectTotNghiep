# 04 — KEYSTORE, PLAY APP SIGNING & FIREBASE CERTIFICATE GUIDE

> **CẢNH BÁO BẢO MẬT BẮT BUỘC:**
> - **KHÔNG** tạo hoặc lưu tệp `.keystore` / `.jks` thật bên trong cây thư mục Git của dự án (`Y:\Learn\ProjectTotNghiep`).
> - **KHÔNG** sử dụng tệp `ThirdParty/Env/tools/ci/axmol-ci.jks` có sẵn trong thư mục công cụ bên thứ ba — đây là khóa CI công khai của mã nguồn mở Axmol, Google Play sẽ từ chối hoặc khóa ứng dụng nếu dùng khóa công khai.
> - **KHÔNG** ghi mật khẩu keystore (`keystorePass`, `keyaliasPass`) vào `ProjectSettings.asset`, `GameBuilder.cs` hay bất kỳ file Markdown/JSON nào được đẩy lên Git.

---

## 1. Hiện trạng Ký số (Signing Audit)

- Trong `ProjectSettings/ProjectSettings.asset` (`L277-L290`):
  - `androidUseCustomKeystore: 0`
  - `AndroidKeystoreName: ""`
  - `AndroidKeyaliasName: ""`
- Kiểm tra trực tiếp trên `Release/Android/TheSpikeCross-v1.0-arm64.apk` bằng `apksigner verify --verbose --print-certs`:
  - `Signer #1 certificate DN: CN=Android Debug, O=Android, C=US`
  - `SHA-256 digest: d2da89e44fde149c2e3720d79748b5f33ac5c75319e4aa298ce65edc66925c06`
  - Kết luận: **Đang dùng khóa Android Debug mặc định (`P0-02`)** — Google Play Console từ chối 100% các bản tải lên ký bằng khóa Debug.

---

## 2. Mô hình Ký số Chuẩn cho Tài khoản Google Play Console Organization

Khi phát hành ứng dụng mới (`.aab`) trên Google Play Console, **Play App Signing** là bắt buộc và gồm **2 cặp khóa tách biệt**:

1. **App Signing Key (Khóa ký phát hành cuối — do Google Play quản lý trên HSM của Google):**
   - Khi tạo ứng dụng mới trên tài khoản Google Play Console Organization, chọn **"Use Google-generated key"** (khuyến nghị mặc định của Google).
   - Google lưu giữ khóa này an toàn để ký các split APKs phân phối tới người chơi.
2. **Upload Key (Khóa tải lên — do Developer hoặc Doanh nghiệp tạo và giữ bí mật):**
   - Dùng để ký tệp `.aab` xuất ra từ Unity trước khi tải lên Play Console.
   - Nếu chẳng may thất lạc Upload Key trong tương lai, chủ tài khoản Organization vẫn có thể yêu cầu Google Play Console **reset Upload Key** mà không làm mất quyền cập nhật ứng dụng!

### Ai nên tạo và giữ Upload Keystore?
- **Phương án 1 (Doanh nghiệp tự giữ khóa):** Kỹ thuật viên của doanh nghiệp tạo `.jks` và ký lại hoặc cấp biến môi trường CI để xuất `.aab`.
- **Phương án 2 (Developer tạo Upload Keystore và bàn giao bản sao lưu niêm phong cho Doanh nghiệp):** Phù hợp nhất khi Developer trực tiếp xuất bản `.aab` hoàn chỉnh từ Unity `6000.5.8f1`. Keystore và mật khẩu phải được lưu trong trình quản lý mật khẩu (Bitwarden / 1Password) của cả chủ dự án và doanh nghiệp, đặt ngoài thư mục Git (ví dụ: `D:\SecureKeys\<new-brand>-upload.jks`).

---

## 3. Lệnh Tạo Upload Keystore Chuẩn (RSA 4096-bit / PKCS#12)

Sử dụng công cụ `keytool` từ OpenJDK 17 đi kèm Unity `6000.5.8f1` (thực hiện ngoài thư mục Git sau khi đã chốt tên pháp nhân và thương hiệu mới):

```powershell
$keytool = "C:\Program Files\Unity\Hub\Editor\6000.5.8f1\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin\keytool.exe"
$keystoreDir = "C:\Users\thanh\.android-release-keys"
New-Item -ItemType Directory -Force -Path $keystoreDir | Out-Null

& $keytool -genkeypair `
  -v `
  -storetype PKCS12 `
  -keystore "$keystoreDir\volleyball_upload_key.jks" `
  -alias "upload" `
  -keyalg RSA `
  -keysize 4096 `
  -validity 10000
```

- Khi được hỏi thông tin Distinguished Name (`DN`), nhập thông tin chính thức của **Pháp nhân Doanh nghiệp (Organization)** sẽ đứng tên phát hành:
  - `CN` / `OU`: Bộ phận phát triển Game
  - `O`: Tên pháp nhân công ty trên Google Play Console
  - `L`, `ST`, `C`: Thành phố, Tỉnh/Thành, Mã quốc gia (`VN`)
- Ghi chú: Google Play yêu cầu thời hạn hiệu lực chứng chỉ tối thiểu sau ngày `22/10/2033` (`-validity 10000` tương đương ~27.3 năm, đạt chuẩn 100%).

---

## 4. Cấu hình Unity Ký `.aab` qua Biến Môi trường (Zero Secrets in Git)

Không lưu đường dẫn cứng hay mật khẩu vào `ProjectSettings.asset`. Thay vào đó, trên nhánh `release/google-play`, cấu hình `GameBuilder.BuildAndroidAab()` đọc từ **biến môi trường của phiên làm việc (process environment variables)**:

| Biến môi trường | Ý nghĩa | Ví dụ (chỉ nạp trên RAM phiên PowerShell) |
|---|---|---|
| `ANDROID_KEYSTORE_PATH` | Đường dẫn tuyệt đối tới tệp `.jks` nằm ngoài Git | `C:\Users\thanh\.android-release-keys\volleyball_upload_key.jks` |
| `ANDROID_KEYSTORE_PASS` | Mật khẩu mở keystore | *(Nhập lúc build qua `Read-Host -AsSecureString`, không lưu script)* |
| `ANDROID_KEYALIAS_NAME` | Tên alias trong keystore | `upload` |
| `ANDROID_KEYALIAS_PASS` | Mật khẩu của alias | *(Nhập lúc build, không lưu script)* |

### Luồng nạp khóa an toàn trong `GameBuilder.BuildAndroidAab()` (chỉ trên RAM lúc build):
1. Kiểm tra đủ 4 biến môi trường; nếu thiếu bất kỳ biến nào -> **dừng build ngay lập tức (`BuildFailedException`)**, không bao giờ tự fallback về `Android Debug` key cho bản `.aab` Release!
2. Gán:
   ```csharp
   PlayerSettings.Android.useCustomKeystore = true;
   PlayerSettings.Android.keystoreName = keystorePath;
   PlayerSettings.Android.keystorePass = keystorePass;
   PlayerSettings.Android.keyaliasName = keyAlias;
   PlayerSettings.Android.keyaliasPass = keyAliasPass;
   ```
3. Ngay trong khối `finally` sau `BuildPipeline.BuildPlayer(...)`, xóa trắng `keystorePass = ""`, `keyaliasPass = ""` và nếu build thất bại/xong trong chế độ batch thì không ghi `keystoreName` bẩn vào Git.

---

## 5. Đăng ký Chứng chỉ SHA-1 & SHA-256 lên Firebase Console (Bắt buộc)

Trong tệp `Assets/google-services.json` hiện tại, mảng `"oauth_client": []` đang rỗng. Khi phát hành qua Google Play App Signing, có **2 bộ vân tay chứng chỉ (`SHA-1` và `SHA-256`)** cần thêm vào **Firebase Console -> Project Settings -> Your Apps (Android App với Package Name mới)**:

1. **Vân tay của Upload Keystore:**
   Lấy bằng lệnh:
   ```powershell
   & $keytool -list -v -keystore "$keystoreDir\volleyball_upload_key.jks" -alias "upload"
   ```
   *(Phục vụ kiểm thử bản build cục bộ cài trực tiếp qua `bundletool` trước khi lên Store).*
2. **Vân tay của Google Play App Signing Certificate:**
   Lấy từ **Google Play Console -> App -> Test and release -> Setup -> App signing -> App signing key certificate (`SHA-1` & `SHA-256`)**.
   *(Bắt buộc phải thêm cặp SHA-1 / SHA-256 này vào Firebase Console rồi tải lại `google-services.json` mới — hoặc đảm bảo Firebase nhận diện đúng chứng chỉ cuối của Google Play khi dùng Firebase Auth / App Check / Google Play Services).*

---

## 6. Kiểm chứng Chữ ký sau khi Xuất `.aab`

1. **Kiểm tra chữ ký trên tệp `.aab` bằng `jarsigner`:**
   ```powershell
   $jarsigner = "C:\Program Files\Unity\Hub\Editor\6000.5.8f1\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin\jarsigner.exe"
   & $jarsigner -verify -verbose -certs "Release\Android\<app-release>.aab"
   ```
   - Tiêu chí `PASS`: Xuất hiện `jar verified.` và Subject DN là tên pháp nhân/upload key mới, **tuyệt đối không chứa `CN=Android Debug`**.
2. **Kiểm tra chữ ký v2/v3 trên APK sinh thử từ `bundletool` bằng `apksigner`:**
   ```powershell
   $apksigner = "C:\Program Files\Unity\Hub\Editor\6000.5.8f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\build-tools\36.0.0\apksigner.bat"
   & $apksigner verify --verbose --print-certs "Release\Android\universal_test.apk"
   ```
   - Tiêu chí `PASS`: `Verified using v2 scheme (APK Signature Scheme v2): true` và `Verified using v3 scheme (APK Signature Scheme v3): true`.

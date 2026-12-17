# GOOGLE PLAY RELEASE PREPARATION — MASTER INDEX & EXECUTIVE OVERVIEW

- **Workspace:** `Y:\Learn\ProjectTotNghiep`
- **Audit Date:** `2026-12-18` (Asia/Ho_Chi_Minh, `UTC+07:00`)
- **Audit Mode:** `100% READ-ONLY AUDIT & DOCUMENTATION` (Zero modifications to C++ Core, C ABI, ECS, Unity Scenes, Prefabs, ProjectSettings, Firebase, Backend Server, or Git state)
- **Target Store Account Type:** Google Play Console **Organization** account (previously verified with live apps)
- **Thesis Defense Freeze Window:** **ACTIVE** (Defense in 8 days — working tree & gameplay baseline strictly preserved)

---

## 1. Executive Release Readiness Verdict

> **TRẠNG THÁI HIỆN TẠI: `NOT READY — BLOCKED BY P0 & P1 ISSUES`**
>
> Gameplay, kiến trúc mô phỏng C++20 (`60 Hz`), C ABI (`36B / 156B / 4772B`), 12 Unity Scenes (`0` missing scripts trên `3,698` MonoBehaviour instances) và Target API Level (`targetSdkVersion = 36`, đáp ứng hạn chót `31/08/2026` của Google Play) đã hoàn thiện tốt.
> Tuy nhiên, bản build hiện tại **chưa thể nộp lên Google Play** cho đến khi xử lý dứt điểm **6 vấn đề P0** và **7 vấn đề P1** trên một nhánh phát hành độc lập (`release/google-play`) **sau khi kết thúc bảo vệ đồ án tốt nghiệp**.

### Tóm tắt nhanh các rào cản bắt buộc (`P0`)
1. **`P0-01` — ELF `16 KB` Memory Page Size trên `libSpikeCrossCore.so` (`FAIL`):** `12/13` thư viện `.so` (`libunity.so`, `libil2cpp.so`, `libFirebaseCpp*.so`, ...) đã đạt `LOAD Align = 0x4000` (`16 KB`), riêng `libSpikeCrossCore.so` đang có `LOAD Align = 0x1000` (`4 KB`) do `CMakeLists.txt` thiếu cờ linker `-Wl,-z,max-page-size=16384`. Google Play yêu cầu bắt buộc tương thích `16 KB` đối với ứng dụng nhắm tới API 35+ trên thiết bị 64-bit.
2. **`P0-02` — Chưa có Android App Bundle (`.aab`) và đang ký bằng `Android Debug` Keystore (`FAIL`):** Bản build hiện có `Release/Android/TheSpikeCross-v1.0-arm64.apk` là `.apk` ký bằng chứng chỉ `CN=Android Debug, O=Android, C=US`. Google Play bắt buộc định dạng `.aab` ký bằng **Production / Upload Keystore** riêng.
3. **`P0-03` — Lộ khóa bí mật VPS `X-API-Key` bên trong `Assets/StreamingAssets/pve_log_config.local.json` (`FAIL`):** Dù tệp này đã được `.gitignore`, Unity vẫn đóng gói toàn bộ `Assets/StreamingAssets/` vào trong APK/AAB (`assets/pve_log_config.local.json`), làm lộ API key ghi trực tiếp vào máy chủ MongoDB (`https://103.77.208.216:8443/api/v1/logs`).
4. **`P0-04` — Xung đột Thương hiệu / Sở hữu trí tuệ (IP & Impersonation) & Script tự động ghi đè (`FAIL`):** Tên hiển thị `"The Spike Cross"`, công ty `"SpikeCrossStudio"`, và `applicationIdentifier = "com.projecttotnghiep.thespikecross"` trùng trực tiếp với thương hiệu game thương mại *The Spike Cross* đang lưu hành trên Google Play. Đặc biệt, script `Assets/Editor/GameBuilder.cs` có hook `[InitializeOnLoadMethod]` tự động ghi đè lại tên công ty và Package Name cũ mỗi khi mở Unity Editor.
5. **`P0-05` — Thiếu Chính sách Quyền riêng tư (Privacy Policy URL + In-App Link) và Cơ chế Xóa Tài khoản / Dữ liệu (`Account & Data Deletion`) (`FAIL`):** Game tự động gọi `FirebaseAuth.SignInAnonymouslyAsync()` tạo `user_id` định danh bền vững và lưu hồ sơ thiết bị + nhật ký trận đấu lên **Cloud Firestore** (`users/{uid}`, `matches/*`) cùng **VPS MongoDB** (`match.<uid>.*`), nhưng chưa có liên kết Privacy Policy trong game, chưa có nút xóa tài khoản/dữ liệu trong game và chưa có trang web yêu cầu xóa dữ liệu theo Chính sách Dữ liệu Người dùng của Google Play.
6. **`P0-06` — Nguồn gốc bản quyền (`UNKNOWN`) của ảnh sân thi đấu, sprite/UI và âm thanh `BoomJump.wav`:** Cần thay thế 2 tệp sân bóng `volleyball-full-court-no-lines-5440x2720.png` theo đúng thông số kỹ thuật tại `07_BACKGROUND_REPLACEMENT_SPEC.md` và xác nhận quyền sử dụng thương mại cho toàn bộ tài nguyên đồ họa/âm thanh có trạng thái `UNKNOWN` trong `08_ASSET_LICENSE_INVENTORY.csv`.

---

## 2. Danh mục 25 Hồ sơ Kỹ thuật & Pháp lý trong Bộ Tài liệu

| STT | Tệp tài liệu | Mục đích & Nội dung chính | Đối tượng sử dụng |
|---:|---|---|---|
| 00 | `00_README.md` | Tổng quan kết quả kiểm toán, danh mục hồ sơ và lộ trình thực hiện sau bảo vệ | Developer, Doanh nghiệp, AI Agent |
| 01 | `01_PROJECT_AUDIT.md` | Kiểm toán toàn diện Phase 1: Git, Unity `6000.5.8f1`, SDK/NDK/Gradle/AGP, PlayerSettings, Manifest, SDKs, Build hooks | Developer, AI Agent |
| 02 | `02_ANDROID_RELEASE_READINESS.md` | Đánh giá sẵn sàng Google Play Phase 2: AAB, API 36, ARM64, quyền Manifest (`BILLING`, `AD_ID`), HTTPS, kích thước, hướng dẫn sửa từng mục | Developer, AI Agent |
| 03 | `03_NATIVE_16KB_AUDIT.md` | Kiểm toán chi tiết `llvm-readelf` trên toàn bộ `13` thư viện `.so` ARM64, phân tích lỗi `0x1000` của `libSpikeCrossCore.so` và bản vá CMake | Developer, AI Agent |
| 04 | `04_KEYSTORE_AND_SIGNING_GUIDE.md` | Quy trình tạo Upload Keystore cho Play App Signing (Organization), cấu hình biến môi trường ngoài Git và đăng ký SHA-1/SHA-256 trên Firebase | Developer, Doanh nghiệp |
| 05 | `05_AAB_BUILD_GUIDE.md` | Quy trình build `.aab` chuẩn Release, xuất Native Debug Symbols `.zip`, kiểm tra `bundletool`, `apksigner`, `zipalign` | Developer, AI Agent |
| 06 | `06_BRANDING_REPLACEMENT_PLAN.md` | Kế hoạch đổi thương hiệu 4 phân nhóm: UI hiển thị, cấu hình Android/Firebase/`GameBuilder.cs`, mã nội bộ giữ nguyên, tài nguyên cần xác minh | Developer, Designer, AI Agent |
| 07 | `07_BACKGROUND_REPLACEMENT_SPEC.md` | Đặc tả kỹ thuật thay ảnh nền sân đấu `5440x2720` (`48m x 24m`, đường chân trời `y = +1.35m` / `63.96%`, không vẽ sẵn vạch sân) và 7 nền Meta UI | Designer, Developer, AI Agent |
| 08 | `08_ASSET_LICENSE_INVENTORY.csv` | Bảng kiểm kê bản quyền toàn bộ tài nguyên (Font `OFL-1.1`, Audio, Background, NightTicket UI, Stickman Sprites, SDKs) | Developer, Doanh nghiệp, Pháp chế |
| 09 | `09_PRIVACY_DATA_FLOW.md` | Sơ đồ và kiểm toán luồng dữ liệu thực tế: Local Save, Firebase Auth/Analytics/Firestore, VPS HTTPS MongoDB, `AD_ID`, lưu trữ & xóa dữ liệu | Developer, Pháp chế |
| 10 | `10_DATA_SAFETY_ANSWERS.md` | Bộ câu trả lời khai báo biểu mẫu **Google Play Data Safety** & **Advertising ID** khớp 100% với hành vi mã nguồn | Doanh nghiệp, Developer |
| 11 | `11_PRIVACY_POLICY_VI.md` | Bản dự thảo Chính sách Quyền riêng tư tiếng Việt khớp thực tế thu thập dữ liệu của game | Doanh nghiệp, Pháp chế |
| 12 | `12_PRIVACY_POLICY_EN.md` | Bản dự thảo Chính sách Quyền riêng tư tiếng Anh để đăng tải URL công khai trên Google Play Console | Doanh nghiệp, Pháp chế |
| 13 | `13_GOOGLE_PLAY_POLICY_AUDIT.md` | Kiểm toán Chính sách Google Play: IP, Quyền riêng tư, Xóa tài khoản, Gacha (`ShopScouting`), Đấu trường cược kim cương (`PvPArena` vs AI), Độ tuổi `13+` | Doanh nghiệp, Developer |
| 14 | `14_STORE_LISTING_VI.md` | Nội dung trang cửa hàng Google Play tiếng Việt (`[GAME_NAME]`), đã kiểm đếm chính xác giới hạn `<= 80` / `<= 4000` / `<= 500` ký tự | Marketing, Doanh nghiệp |
| 15 | `15_STORE_LISTING_EN.md` | Nội dung trang cửa hàng Google Play tiếng Anh (`[GAME_NAME]`), đã kiểm đếm chính xác giới hạn `<= 80` / `<= 4000` / `<= 500` ký tự | Marketing, Doanh nghiệp |
| 16 | `16_STORE_GRAPHIC_SPEC.md` | Quy cách thiết kế Icon `512x512`, Feature Graphic `1024x500`, bộ `8` ảnh chụp màn hình `1920x1080` và kịch bản video `25s` | Designer, Marketing |
| 17 | `17_REVIEWER_INSTRUCTIONS.md` | Hướng dẫn App Access gửi đội ngũ kiểm duyệt Google Play (tự động đăng nhập ẩn danh, không cần tài khoản, giải thích PvP vs AI Bot) | Doanh nghiệp |
| 18 | `18_RELEASE_QA_CHECKLIST.md` | Danh mục QA Phát hành: phân tách rõ **kiểm thử đã thực thi** và **kiểm thử bắt buộc thực hiện** trên bản `.aab` / thiết bị `16 KB` | QA, Developer |
| 19 | `19_VIETNAM_PUBLISHING_CHECKLIST.md` | Hồ sơ pháp lý phát hành game tại Việt Nam theo **Nghị định `147/2024/NĐ-CP`** (phân loại kỹ thuật `G2`, dán nhãn độ tuổi, cảnh báo `180 phút`) | Doanh nghiệp, Pháp chế |
| 20 | `20_PUBLISHER_HANDOVER.md` | Tài liệu bàn giao dành riêng cho pháp nhân chủ sở hữu tài khoản Google Play Console Organization | Doanh nghiệp |
| 21 | `21_RELEASE_BLOCKERS.md` | Bảng phân loại toàn bộ vấn đề `P0 / P1 / P2 / P3` kèm bằng chứng, file liên quan, cách sửa tối thiểu, kiểm chứng và rollback | Developer, AI Agent |
| 22 | `22_AI_CODING_IMPLEMENTATION_PROMPT.md` | Prompt bàn giao khép kín để AI Coding Agent thực thi toàn bộ bản vá `P0/P1` trên nhánh `release/google-play` sau lễ bảo vệ | Developer, AI Coding Agent |
| 23 | `23_USER_CONFIRMATIONS.md` | Danh sách câu hỏi và thông tin thương mại/hạ tầng cần chủ dự án chốt trước khi chạy giai đoạn sửa mã nguồn | Chủ dự án |
| 24 | `24_OFFICIAL_REFERENCES.md` | Danh mục tài liệu chính thức từ Google Play, Android Developers, Firebase, Unity 6 và Nghị định `147/2024/NĐ-CP` | Toàn bộ nhóm |

*(Kèm công cụ kiểm tra độc lập chỉ đọc tại `GooglePlayReleasePreparation/tools/verify_android_release.ps1` phục vụ kiểm tra tự động ELF `16 KB`, chữ ký số, rò rỉ secret và độ dài Store Listing).*

---

## 3. Quy tắc Đóng băng Bảo vệ Đồ án & Lộ trình Thực thi An toàn

1. **Trong 8 ngày trước và trong lễ bảo vệ đồ án tốt nghiệp:**
   - **KHÔNG** chạy `22_AI_CODING_IMPLEMENTATION_PROMPT.md` trên nhánh đang dùng để bảo vệ (`workspace-root` / `core-os-lib`).
   - Có thể thực hiện song song các công việc **phi mã nguồn**: chốt tên thương mại mới `[GAME_NAME]`, chốt Package Name mới, vẽ ảnh nền sân bóng mới theo `07_BACKGROUND_REPLACEMENT_SPEC.md`, thiết kế bộ ảnh cửa hàng theo `16_STORE_GRAPHIC_SPEC.md`, đăng tải trang Privacy Policy + biểu mẫu yêu cầu xóa dữ liệu lên tên miền của doanh nghiệp.
2. **Ngay sau khi bảo vệ đồ án hoàn tất:**
   - Commit & gắn tag lưu trữ trạng thái bảo vệ đồ án (`git tag v1.0-thesis-defense`).
   - Tạo nhánh độc lập `release/google-play` ở cả repo gốc và `core-os-lib`.
   - Điền các giá trị đã chốt trong `23_USER_CONFIRMATIONS.md` và giao `22_AI_CODING_IMPLEMENTATION_PROMPT.md` cho AI Coding Agent xử lý lần lượt `P0` -> `P1` -> build `.aab` -> chạy `tools/verify_android_release.ps1`.
   - Bàn giao `.aab` + `symbols.zip` + bộ hồ sơ `10`, `11/12`, `14/15`, `16`, `17`, `19`, `20` cho doanh nghiệp tải lên kênh **Internal Testing -> Closed Testing -> Production** trên Google Play Console.

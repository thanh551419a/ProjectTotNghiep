# 06 — BRANDING & COPYRIGHT REPLACEMENT PLAN (PHASE 3)

Dự án hiện đang mang bộ nhận diện phục vụ đồ án học thuật (**`The Spike Cross`**, **`THE SPIKE CROSS REMASTERED`**, **`SpikeCrossStudio`**, **`com.projecttotnghiep.thespikecross`**). Để phát hành thương mại độc lập trên Google Play mà không vi phạm **Chính sách Sở hữu Trí tuệ (Intellectual Property)** và **Chính sách Mạo danh (Impersonation)** đối với tựa game *The Spike Cross* của SUNCYAN / DAERISOFT, tài liệu này phân tách chính xác **4 nhóm vị trí nhận diện** trong codebase.

> **NGUYÊN TẮC BẤT DI BẤT DỊCH:**
> **KHÔNG** đổi tên hàng loạt namespace C# (`TheSpike.Presentation.*`), class (`SpikeSimulationManager`, `SpikeNativeBridge`, ...), hàm C ABI (`Sim_*`), hay tên nhị phân native (`libSpikeCrossCore.so` / `SpikeCrossCore.dll`). Các định danh này nằm khuất hoàn toàn bên trong nhị phân biên dịch, không hiển thị tới người chơi hay Google Play Store, và việc giữ nguyên chúng bảo vệ `100%` độ ổn định của gameplay và C ABI.

---

## Nhóm 1 — Nội dung Hiển thị Trực tiếp với Người chơi (BẮT BUỘC ĐỔI)

Toàn bộ các chuỗi văn bản, tiêu đề màn hình, logo, splash screen và icon hiển thị trên giao diện người dùng và màn hình thiết bị Android:

| Vị trí Tệp & Dòng | Giá trị Hiện tại | Yêu cầu Thay thế |
|---|---|---|
| `ProjectSettings/ProjectSettings.asset:L16` | `productName: The Spike Cross` | Đổi sang `[GAME_NAME]` (tên hiển thị dưới icon ứng dụng trên màn hình chính Android) |
| `ProjectSettings/ProjectSettings.asset:L15` | `companyName: SpikeCrossStudio` | Đổi sang tên pháp nhân / thương hiệu studio của doanh nghiệp phát hành (`[PUBLISHER_NAME]`) |
| `ProjectSettings/ProjectSettings.asset:L196-L240` & `L370-L430` | Application Icon & Adaptive Icon đang trỏ tới `Assets/Resources/NightTicketSprites/fini_icon_volleyball.png` (`GUID: d8a784624ef9c9942a840c559f479100`) | Thay bằng bộ **Adaptive Icon** thương hiệu mới (`Foreground 432x432` + `Background 432x432` + Legacy `512x512`) |
| `ProjectSettings/ProjectSettings.asset:L445-L490` | Splash Screen (`m_ShowUnityLogo: 1`, `m_SplashScreenLogo` rỗng) | Giữ logo Unity (nếu bản Unity Personal) hoặc thêm logo thương hiệu mới `[PUBLISHER_LOGO]` |
| `Assets/Scripts/Meta/Scenes/MainMenuScenePresenter.cs:L113-L114` | Header Title: `"THE SPIKE CROSS"` + Subtitle: `SpikeLocalization.Pick("REMASTERED • NIGHT TICKET EDITION", "BẢN LÀM LẠI • NIGHT TICKET")` | Đổi `"THE SPIKE CROSS"` sang `"[GAME_NAME_UPPER]"` và bỏ từ `"REMASTERED"` (tránh hàm ý bản làm lại của một IP có sẵn; ví dụ: `"[SUBTITLE / EDITION]"`) |
| `Assets/Scripts/Meta/UI/SharedMatchEntryOverlayController.cs:L217` *(và tiêu đề Loading Overlay nếu có)* | Kiểm tra tiêu đề phụ trên màn hình VS / Loading Overlay | Đảm bảo hiển thị `[GAME_NAME]` hoặc tiêu đề trung lập `"MATCH ARENA"` |
| `Assets/Scripts/Gameplay/ScoreboardHudController.cs` & `P02ActionButtonBootstrap.cs` | Các tiêu đề bảng điểm / màn tạm dừng | Hiện đang dùng nhãn trung lập (`"PAUSE"`, `"YOU"`, `"BOT"`, tên màn PvE/PvP) — chỉ kiểm tra rà lại không có chữ `"THE SPIKE CROSS"` |
| `Assets/Resources/BaseData/base_data.json` | Tên 18 nhân vật (`RYUJI ACE`, `K. SHINJI`, `Y. ITO`, `T. HARU`, ...) và tên các màn PvE (`Stage 1..10`) | Đã rà soát: **Không chứa** tên nhân vật độc quyền của game gốc (như *Siwoo*, *Nishikawa*, *Oasis*, *Lucas*). Tên hiện tại là họ tên Nhật Bản phổ thông, an toàn để giữ hoặc đổi theo cốt truyện mới |

---

## Nhóm 2 — Cấu hình Định danh Android, Build Script & Firebase (BẮT BUỘC ĐỒNG BỘ)

Đây là nhóm cấu hình kỹ thuật định danh ứng dụng với hệ điều hành Android, Google Play Console và Firebase. **Nếu đổi thiếu 1 trong 3 mắt xích dưới đây, build sẽ bị ghi đè ngược hoặc mất kết nối Firebase!**

| STT | Tệp Cấu hình | Giá trị Hiện tại | Thao tác Bắt buộc trên Nhánh `release/google-play` |
|---:|---|---|---|
| 1 | **`Assets/Editor/GameBuilder.cs:L14-L16` & `L20-L72`** | `TargetCompanyName = "SpikeCrossStudio"`<br>`TargetApplicationIdentifier = "com.projecttotnghiep.thespikecross"`<br>`DefaultAppIconAssetPath = "Assets/Resources/NightTicketSprites/fini_icon_volleyball.png"` | **SỬA ĐẦU TIÊN!** Cập nhật 3 hằng số này sang `[PUBLISHER_COMPANY_ID]`, `[NEW_PACKAGE_NAME]` (ví dụ `com.<company>.<gamename>`), và đường dẫn Icon mới. Nếu không sửa `GameBuilder.cs` trước, hàm `[InitializeOnLoadMethod]` của nó sẽ tự động reset mọi thay đổi trong `ProjectSettings.asset`! |
| 2 | **`ProjectSettings/ProjectSettings.asset:L173-L174`** | `Android: com.projecttotnghiep.thespikecross`<br>`Standalone: com.projecttotnghiep.thespikecross` | Sau khi cập nhật `GameBuilder.cs`, đồng bộ `applicationIdentifier` sang `[NEW_PACKAGE_NAME]` (chữ thường, chuẩn reverse-domain, tuyệt đối không chứa cụm `thespikecross` hoặc `projecttotnghiep`). |
| 3 | **`Assets/google-services.json` & `Assets/Plugins/Android/FirebaseApp.androidlib/res/values/google-services.xml`** | `project_id: "the-spike-99bb9"`<br>`package_name: "com.projecttotnghiep.thespikecross"` | Trên **Firebase Console** (khuyến nghị tạo mới 1 Firebase Project thuộc quyền sở hữu của tài khoản Google doanh nghiệp, hoặc thêm Android App mới vào project chính thức):<br>1. Đăng ký Android App với đúng `[NEW_PACKAGE_NAME]`.<br>2. Nhập vân tay `SHA-1` & `SHA-256` của Upload Keystore + Play App Signing.<br>3. Bật **Authentication -> Sign-in method -> Anonymous**, **Cloud Firestore** (kèm Security Rules), và **Google Analytics**.<br>4. Tải `google-services.json` mới ghi đè vào `Assets/google-services.json` để Firebase Editor plugin tự động tái sinh `FirebaseApp.androidlib/res/values/google-services.xml` (và xóa tệp cũ `Assets/StreamingAssets/google-services-desktop.json` khỏi bản đóng gói). |

---

## Nhóm 3 — Tên Kỹ thuật Nội bộ KHÔNG CẦN & KHÔNG NÊN Thay đổi

Các thành phần dưới đây **không xuất hiện** trước mắt người chơi và **không bị quét vi phạm thương hiệu** trên Google Play. Giữ nguyên 100% để tránh gãy serialization Unity YAML, P/Invoke và tài liệu đồ án:

1. **Thư viện Native C++ & C ABI:**
   - Tên thư viện `libSpikeCrossCore.so` (`Android`) và `SpikeCrossCore.dll` (`Windows Editor`).
   - Toàn bộ chữ ký hàm `Sim_*` trong `SimulationApi.h` và hằng số `DllName = "SpikeCrossCore"` trong `SpikeNativeBridge.cs`.
2. **Namespaces, Tên Lớp & Tên File Script C#:**
   - `TheSpike.Presentation.*`, `SpikeSimulationManager`, `SpikeInputAdapter`, `SpikeSceneRouter`, `SpikeSaveDataManager`, `SpikeLocalization`, `SpikeMetaVisualFactory`, ...
   - **Lý do cực kỳ quan trọng:** Đổi tên class MonoBehaviour hoặc di chuyển GUID script sẽ làm hỏng liên kết `m_Script` trong `12` Unity Scenes (`3,698` MonoBehaviour instances)!
3. **Khóa Lưu trữ Cục bộ (`PlayerPrefs` & Tên tệp JSON trong `Application.persistentDataPath`):**
   - `player_data.json`, `settings_config.json`, `firebase_identity.json`, các khóa `spike.hud.*`, `spike.firebase.*` — chỉ nằm trong thư mục sandbox riêng tư `/data/data/<new.package.name>/files/`.

---

## Nhóm 4 — Tài nguyên Chưa Xác minh Nguồn Cấp phép (`UNKNOWN` Provenance)

Chi tiết từng tệp được lập bảng đầy đủ trong `08_ASSET_LICENSE_INVENTORY.csv`. Tóm tắt các nhóm cần chủ dự án / họa sĩ xác nhận hoặc thay thế trước khi phát hành thương mại:

1. **Sân thi đấu chính (`P0-06` — Đã có kế hoạch thay thế của Chủ dự án):**
   - `Assets/Art/Background/volleyball-full-court-no-lines-5440x2720.png`
   - `Assets/Resources/Background/volleyball-full-court-no-lines-5440x2720.png`
   - Thực hiện thay thế theo đúng thông số tại `07_BACKGROUND_REPLACEMENT_SPEC.md`.
2. **7 Ảnh nền Meta UI & Bộ Icon `NightTicketSprites` (`Assets/Resources/NightTicketSprites/*.png`):**
   - Nguồn gốc giấy phép chưa có tệp chứng từ đi kèm trong repo (`UNKNOWN`). Nếu do nhóm tự vẽ hoặc tạo bằng công cụ AI có gói bản quyền thương mại (Commercial License), cần lưu hồ sơ xác nhận của tác giả/gói thuê bao; nếu lấy từ nguồn bên thứ ba chưa rõ giấy phép, cần thay bằng tranh tự sản xuất.
3. **Bộ Sprite Sheet Nhân vật Stickman (`Assets/Animation/Sprites/*.png`, `Assets/Resources/Stickman/*.png`):**
   - Thiết kế bóng đen stickman tối giản (không trùng trang phục/khuôn mặt nhân vật có bản quyền), cần chủ dự án xác nhận quyền sở hữu gốc (`Self-authored / Commissioned`).
4. **Hiệu ứng Âm thanh Duy nhất dạng File (`Assets/Resources/Audio/BoomJump.wav`):**
   - Toàn bộ các SFX va chạm bóng, còi, tiếng quay slot và nhạc nền BGM đều được **tổng hợp bằng thuật toán sóng âm C# tại runtime** (`BallFeedbackPresenter.cs`, `SpikeMetaAudioController.cs` -> `100%` thuộc sở hữu mã nguồn dự án). Riêng tệp `BoomJump.wav` chưa rõ nguồn tải (`UNKNOWN`) — cần xác nhận giấy phép Royalty-Free/CC0 hoặc thay bằng một file `.wav` tự tổng hợp/CC0 tương đương (`1.5s–2.0s`).
5. **Font chữ (`ĐÃ XÁC MINH HỢP LỆ — PASS`):**
   - `Assets/Resources/NightTicketFonts/fini_font_regular.ttf` & `fini_font_semibold.ttf` (họ font **Inter**) và `LiberationSans.ttf` đều được cấp phép theo **SIL Open Font License 1.1 (`OFL-1.1`)**, cho phép sử dụng thương mại miễn phí trong game di động và đã có sẵn tệp ghi nhận bản quyền tại `Assets/Resources/NightTicketFonts/THIRD_PARTY_LICENSES.txt`.

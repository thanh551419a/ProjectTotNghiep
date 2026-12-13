# TÓM TẮT NỘI DUNG ĐỒ ÁN

Đồ án **“Xây dựng game bóng chuyền 2D tích hợp bot AI học từ hành vi người chơi”** tập trung thiết kế và xây dựng một hệ thống trò chơi bóng chuyền đối kháng hai chiều đa nền tảng (Windows `x86_64` và Android `arm64-v8a`), kết hợp kiến trúc tách rời giữa **Lõi mô phỏng** viết bằng C++20 và **Tầng trình diễn** trên Unity 6, đồng thời thiết lập các giao diện dữ liệu để kết nối với phân hệ máy chủ thu thập nhật ký trận đấu và phân hệ huấn luyện đối thủ tự động (Bot AI).

Về mặt kiến trúc phần mềm của phân hệ Game, toàn bộ trạng thái vật lý, quỹ đạo bóng, xét va chạm lưới, cơ chế thể lực, hồi chiêu động và luật tính điểm được đặt trong thư viện gốc `SpikeCrossCore` theo Kiến trúc Thực thể – Thành phần – Hệ thống (ECS) sử dụng cấu trúc lưu trữ `ComponentPool` dạng tập thưa (`sparse-set`), vận hành ở tần số Nhịp mô phỏng cố định `60 Hz` (`16,67 ms` mỗi nhịp). Tầng trình diễn Unity 6 không tính toán vật lý hay luật chơi mà giao tiếp với lõi C++20 qua Hợp đồng giao diện nhị phân C (`C-ABI`) đóng gói `#pragma pack(4)` với kích thước cố định được kiểm chứng lúc biên dịch (`36 B` đầu vào `Input`, `156 B` cho mỗi thực thể `SimEntityData` kèm vùng `union` trình diễn `20 B`, và `4772 B` cho toàn bộ Bản chụp trạng thái `NativeSimData`). Trên nền lõi mô phỏng này, ứng dụng khách Unity 6 triển khai đầy đủ 12 cảnh (`Scene`), bao gồm sảnh chính, 11 màn chiến dịch PvE (3 màn hướng dẫn tương tác từng bước và 8 màn đấu đối thủ máy), đấu trường đặt cược PvP cục bộ với 6 đối thủ, tuyển mộ nhân vật theo 13 bậc hiếm (`D-` đến `S`), quản lý đội hình, nâng cấp chỉ số, nâng bậc giới hạn và ghép đá `3 -> 1`.

Về mặt tích hợp hệ thống, báo cáo phân tích và đối chiếu giao thức thu thập nhật ký thao tác trận đấu theo hợp đồng ba gói tin JSON (`Start`, `Action`, `End`) giữa ứng dụng khách Unity và dịch vụ máy chủ Java 17 / MongoDB 8.0.38, so sánh hai phương án truyền tải Raw TCP cổng `9000` và HTTPS REST API cho bản phát hành di động, đồng thời đánh giá mức độ sẵn sàng tích hợp mô hình rừng ngẫu nhiên (`Random Forest` `100` cây từ nhánh nghiên cứu `feat/dong`) thông qua ranh giới `CharacterIntent` và giao diện nạp mô hình động qua `C-ABI`. Các bộ kiểm thử hợp đồng ở tầng C++ (`SimulationNativeTest`, `SimulationArchTest`, `P02InputContractTest`, `SimSnapshotCoverageTest`), trình giải mã độc lập `.NET` (`UnityDecoderHarness`) và các bộ kiểm thử chấp nhận phía Unity (`P02`–`P05`) được xây dựng để kiểm chứng tính nhất quán của dữ liệu qua biên ngôn ngữ.

**Từ khóa:** Kiến trúc ECS, mô phỏng tất định C++20, giao diện nhị phân C-ABI, trò chơi bóng chuyền 2D Unity.

---

# DANH MỤC KÍ HIỆU VÀ CHỮ VIẾT TẮT

| Kí hiệu / Viết tắt | Tiếng Anh / Nguyên gốc | Nghĩa tiếng Việt trong báo cáo |
|---|---|---|
| AABB | Axis-Aligned Bounding Box | Hộp giới hạn va chạm song song trục tọa độ |
| ABI / C-ABI | C Application Binary Interface | Hợp đồng giao diện nhị phân chuẩn ngôn ngữ C |
| ACK | Acknowledgement | Tín hiệu xác nhận đã tiếp nhận gói tin |
| AI | Artificial Intelligence | Trí tuệ nhân tạo |
| API | Application Programming Interface | Giao diện lập trình ứng dụng |
| APK | Android Package Kit | Định dạng gói cài đặt ứng dụng trên hệ điều hành Android |
| BGM | Background Music | Nhạc nền trong trò chơi |
| BSON | Binary JSON | Định dạng tuần tự hóa tài liệu nhị phân của MongoDB |
| DAgger | Dataset Aggregation | Thuật toán tập hợp dữ liệu lặp trong học bắt chước |
| DLL | Dynamic-Link Library | Thư viện liên kết động trên hệ điều hành Windows |
| ECS | Entity–Component–System | Kiến trúc Thực thể – Thành phần – Hệ thống |
| GDD | Game Design Document | Tài liệu thiết kế trò chơi |
| HUD | Heads-Up Display | Giao diện hiển thị thông tin trực tiếp trong trận đấu |
| HTTPS | Hypertext Transfer Protocol Secure | Giao thức truyền tải siêu văn bản bảo mật qua TLS |
| IL2CPP | Intermediate Language To C++ | Công nghệ biên dịch mã trung gian C# sang C++ gốc của Unity |
| JSON | JavaScript Object Notation | Định dạng trao đổi dữ liệu văn bản có cấu trúc |
| MB / Se / WS | Middle Blocker / Setter / Wing Spiker | Phụ công chắn bóng / Chuyền hai / Chủ công biên |
| OVR | Overall Rating | Chỉ số đánh giá tổng hợp của cầu thủ |
| P/Invoke | Platform Invocation Services | Cơ chế gọi hàm thư viện gốc từ mã quản lý C# (.NET/Unity) |
| PvE | Player versus Environment | Chế độ người chơi thi đấu theo màn với đối thủ máy |
| PvP | Player versus Player (Local Wager Mode) | Chế độ đấu trường đối kháng đặt cược (hiện đấu với AI Rival) |
| SFX | Sound Effects | Hiệu ứng âm thanh tương tác |
| SoA | Structure of Arrays | Tổ chức dữ liệu dạng cấu trúc các mảng song song |
| TCP | Transmission Control Protocol | Giao thức điều khiển truyền vận hướng kết nối |
| TLS | Transport Layer Security | Giao thức bảo mật tầng giao vận |
| uGUI | Unity GUI | Hệ thống giao diện người dùng dựa trên Canvas của Unity |
| URP | Universal Render Pipeline | Đường ống dựng hình đa nền tảng của Unity |
| UUID | Universally Unique Identifier | Định danh duy nhất toàn cục |
| VFX | Visual Effects | Hiệu ứng hình ảnh phản hồi trong trận đấu |
| VPS | Virtual Private Server | Máy chủ riêng ảo triển khai dịch vụ thu thập dữ liệu |

---

# MỞ ĐẦU

## 1. Lý do chọn đề tài

Trò chơi thể thao đối kháng hai chiều (2D), tiêu biểu là bộ môn bóng chuyền có nhịp độ pha bóng ngắn và yêu cầu canh thời điểm chạm bóng theo từng phần mười giây, đặt ra đồng thời ba bài toán kỹ thuật gắn kết chặt chẽ: xử lý cơ học va chạm ổn định không phụ thuộc tốc độ dựng hình, thiết kế đối thủ tự động (Bot AI) có hành vi phối hợp gần với người chơi thật, và tổ chức hạ tầng thu thập dữ liệu trận đấu phục vụ cải thiện chất lượng Bot sau khi phát hành. Trong quy trình phát triển trò chơi phổ thông trên công cụ đồ họa, logic vật lý, xét luật và điều khiển nhân vật thường được viết trực tiếp trong các lớp kịch bản gắn chặt với vòng đời đối tượng hiển thị của cảnh (`MonoBehaviour` trên `Scene`). Cách tổ chức nguyên khối này thuận lợi ở giai đoạn thử nghiệm ban đầu nhưng gây khó khăn khi mở rộng: kết quả quỹ đạo dễ chịu ảnh hưởng của biến thiên tốc độ khung hình trên thiết bị di động, chi phí khởi tạo bộ dựng hình cản trở việc chạy mô phỏng tốc độ cao không giao diện để huấn luyện học máy, và cùng một tập luật thi đấu khó dùng chung giữa bản chạy máy tính, bản di động cùng trình tái tạo dữ liệu phía máy chủ.

Ở khía cạnh xây dựng đối thủ máy, một bộ điều khiển thuần quy tắc (*rule-based*) tuy giữ được hành vi hợp lệ theo luật sân bãi nhưng thường lặp lại cùng một mẫu phản ứng trước các quỹ đạo bóng quen thuộc. Hướng tiếp cận học bắt chước (*Imitation Learning / Behavior Cloning*) kết hợp thu thập dữ liệu có chuyên gia hiệu chỉnh (*DAgger*) và mô hình cây quyết định / rừng ngẫu nhiên (*Decision Tree / Random Forest*) cho phép Bot học phân phối lựa chọn hành động (`Bump`, `Set`, `Jump`, `SpikeLight`, `SpikeMedium`, `SpikeStrong`) từ dữ liệu trận đấu thực `[1], [2]`. Tuy nhiên, hướng tiếp cận học từ dữ liệu đòi hỏi kiến trúc phần mềm của trò chơi phải cung cấp hai nền tảng kỹ thuật rõ ràng: một môi trường mô phỏng không đầu (*headless simulation*) có tính tất định để sinh và tái tạo dữ liệu trạng thái với tốc độ lớn, cùng một giao thức ghi nhận nhật ký thao tác từ máy người chơi gửi về máy chủ lưu trữ tập trung với dung lượng gọn và khả năng chịu lỗi mạng.

Xuất phát từ các yêu cầu thực tế đó, đề tài **“Xây dựng game bóng chuyền 2D tích hợp bot AI học từ hành vi người chơi”** được thực hiện theo kiến trúc phân tách trách nhiệm nghiêm ngặt: toàn bộ logic mô phỏng trận đấu được xây dựng thành thư viện C++20 độc lập theo Kiến trúc Thực thể – Thành phần – Hệ thống (ECS) chạy ở Nhịp mô phỏng cố định `60 Hz` (`16,67 ms`/nhịp), trong khi Unity 6 đảm nhiệm vai trò Tầng trình diễn đa nền tảng, hệ thống tiến trình người chơi ngoài trận đấu và cầu nối mạng, liên kết với lõi C++20 qua Hợp đồng giao diện nhị phân C (`C-ABI`). Cách thiết kế này cho phép phần trò chơi vận hành độc lập trên Windows và Android ngay cả khi không có kết nối mạng, đồng thời tạo ranh giới kỹ thuật rõ ràng để kết nối với máy chủ thu thập nhật ký trận đấu và tích hợp mô hình AI vào hệ thống điều khiển đối thủ `AIInputSystem`.

## 2. Mục tiêu, phạm vi và phương pháp thực hiện

### 2.1. Mục tiêu của đồ án

Đồ án đặt ra bốn mục tiêu kỹ thuật cụ thể, phân định rõ phần xây dựng trực tiếp trong phân hệ Game và phần thiết kế giao diện liên kết toàn hệ thống:

1. **Xây dựng Lõi mô phỏng bóng chuyền 2D tất định bằng C++20:** Thiết kế hệ thống lưu trữ thành phần dạng `sparse-set` (`ComponentPool<T>`, `ComponentStorage`, `IntentStorage`) và chu trình cập nhật `16` bước ở tần số `60 Hz`, giải quyết trọn vẹn các cơ học đặc thù của trò chơi gồm: quỹ đạo bóng parabol giải tích, xét va chạm lưới kèm cơ chế kẹp quét ngang chống kẹt góc trên của lưới, động học nhảy hai pha có ngưỡng mở khóa đập bóng trên không `80%`, giao bóng tấn công hai giai đoạn giữ–thả, cơ chế thể lực và đỡ văng bóng (`Shank`), kỹ năng bay người cứu bóng (`Slide`), chuyển động chậm toàn cục `1/10` khi đập bóng trúng đích và nảy bóng hai giai đoạn sau khi ghi điểm.
2. **Thiết kế Hợp đồng giao diện nhị phân C (`C-ABI`) và Tầng trình diễn đa nền tảng trên Unity 6:** Khóa chặt bố cục bộ nhớ `#pragma pack(4)` giữa C++20 và C# (`36 B` đầu vào, `156 B` mỗi thực thể, `4772 B` bản chụp), xây dựng cơ chế nạp lại nóng thư viện gốc bằng bản sao bóng (*Shadow-Copy Hot-Reload*) trong Unity Editor, bảng công bố trạng thái hai bộ đệm `SimulationDataTable` và chuỗi bộ tiêu thụ hiển thị theo thứ tự xác định (`[DefaultExecutionOrder]`), cùng đầy đủ `12` cảnh giao diện sản phẩm hỗ trợ song ngữ Việt – Anh và đóng gói cho Windows `x86_64` lẫn Android `arm64-v8a` (IL2CPP).
3. **Chuẩn hóa giao thức thu thập nhật ký Client – Server:** Kiểm toán và đối chiếu triển khai mạng phía C# với kiến trúc máy chủ thu thập nhật ký trận đấu (Java 17, MongoDB 8.0.38) theo hợp đồng ba gói tin JSON (`Start`, `Action`, `End`), đánh giá định tính và kỹ thuật giữa Raw TCP và HTTPS API để xác lập phương án truyền tải phù hợp cho bản phát hành đầu tiên.
4. **Đánh giá và thiết kế kiến trúc tích hợp mô hình AI học hành vi:** Phân tích nhánh mã nguồn AI (`feat/dong`), làm rõ bản chất cấu trúc dữ liệu mô hình `Random Forest` so với vector đặc trưng trạng thái, kiểm tra độ tương thích vật lý giữa môi trường huấn luyện và lõi mô phỏng hiện hành, từ đó thiết kế luồng phân phối và nạp nóng mô hình `Server -> Unity -> C-ABI -> C++ AIInputSystem` không làm thay đổi logic mô phỏng.

### 2.2. Phạm vi thực hiện và phân định trạng thái hệ thống

Để bảo đảm tính trung thực học thuật, báo cáo phân biệt rõ ba mức trạng thái của các thành phần trong dự án tại thời điểm tổng hợp:

- **Các thành phần đã triển khai và kiểm chứng trong mã nguồn nhánh chính:** Lõi mô phỏng C++20 ECS (`core-os-lib/Source/`), thư viện gốc `SpikeCrossCore.dll` (Windows `x86_64`) và `libSpikeCrossCore.so` (Android `arm64-v8a`), cầu nối `SpikeNativeBridge`, bộ điều khiển Bot quy tắc cơ sở trong `AIInputSystem`, toàn bộ `12` cảnh Unity 6 (gồm `3` màn hướng dẫn tương tác, chiến dịch PvE `11` màn, đấu trường PvP cục bộ đặt cược với AI Rival, tuyển mộ Gacha `18` cầu thủ / `13` bậc hiếm, nâng cấp, nâng bậc giới hạn, ghép đá `3 -> 1`, lưu trữ cục bộ có tệp dự phòng `.bak`, âm thanh đa kênh, hiệu ứng bóng và cấu hình vạch sân nạp lúc chạy), cùng hệ thống kiểm thử tự động C++ và Unity (`P02`–`P05`, `UnityDecoderHarness`).
- **Các thành phần đã có nguyên mẫu riêng hoặc đang phát triển chờ đồng bộ hợp đồng:** Lớp gửi nhật ký HTTP `MatchRallyLogClient.cs` phía Unity (hiện đang tắt mặc định trong `server_log_config.json` và dùng lược đồ thử nghiệm theo pha bóng), dịch vụ máy chủ thu thập nhật ký trên VPS được mô tả trong tài liệu báo cáo nhánh Server (`BaoCaoDoAn.md`, hiện còn các bảng kết quả kiểm thử thực tế chờ nhóm Server điền số đo), và nhánh nghiên cứu AI `feat/dong` (đã huấn luyện và nhúng tĩnh mô hình `Random Forest` `100` cây chạy trên phiên bản vật lý cũ tháng 10/2026 của môi trường Axmol).
- **Các thành phần thuộc kiến trúc tích hợp đề xuất cho giai đoạn hợp nhất:** Bộ điều hợp gửi gói `Start / Action / End` qua HTTPS API kèm tự sinh `match_id` và cơ chế thử lại (*retry*), trình tái tạo dữ liệu huấn luyện không đầu đọc chuỗi thao tác JSON từ Server trên lõi C++20 mới, định dạng tệp mô hình nhị phân phẳng `.srf` và cổng `C-ABI` `Sim_LoadAiModelFromMemory` để cập nhật mô hình từ Server xuống Unity/C++ ở thời gian chạy.

### 2.3. Phương pháp thực hiện

Đồ án áp dụng phương pháp kỹ nghệ phần mềm hướng hợp đồng dữ liệu (*contract-first engineering*) kết hợp đối chiếu thực nghiệm trên mã nguồn:
- Tách rời mô hình miền vật lý khỏi công cụ dựng hình bằng các cấu trúc C phẳng (`POD structs`) được kiểm tra kích thước bằng `static_assert` ở thời điểm biên dịch C++ và kiểm tra đối xứng bằng `Marshal.SizeOf` khi khởi động C#.
- Thiết kế các hệ thống con theo nguyên tắc một điểm ghi duy nhất cho mỗi nhóm trạng thái (*Single-Writer Invariant*): trong C++, chỉ pha `ApplyIntentToComponent` cập nhật vị trí thực thể và bóng; trong Unity, chỉ `SimulationEntityReader` cập nhật `Transform` của thực thể từ `SimulationDataTable`.
- Mô hình hóa kiến trúc, luồng điều hướng, cấu trúc lớp ECS, chu trình nhịp `60 Hz`, máy trạng thái và trình tự tích hợp Client – Server – AI bằng bộ biểu đồ chuẩn UML 2.5 trên công cụ Visual Paradigm.
- Kiểm chứng logic mô phỏng và giao diện tích hợp thông qua các bộ kiểm thử tự động dựa trên nhật ký trạng thái (*log-only acceptance tests*), tách bạch rõ những bất biến đã được khóa bằng mã kiểm thử với những chỉ số vận hành thực tế cần đo đạc bổ sung trên thiết bị vật lý và máy chủ VPS.

## 3. Bố cục báo cáo

Nội dung chính của báo cáo được tổ chức thành 5 chương theo cấu trúc đề cương đồ án tốt nghiệp của nhóm, kèm phần Mở đầu, Kết luận và Phụ lục:

- **Chương 1 — Tổng quan đề tài:** Giới thiệu bài toán, mục tiêu sản phẩm, giới thiệu hệ thống màn hình và chức năng thực tế của trò chơi *The Spike Cross Remastered* dưới góc nhìn người chơi, khảo sát các giải pháp liên quan và trình bày kiến trúc tổng thể ba phân hệ cùng phân công công việc trong nhóm.
- **Chương 2 — Cơ sở lý thuyết và công nghệ:** Trình bày nền tảng kiến trúc ECS tập thưa, mô hình toán học của quỹ đạo bóng parabol và xét va chạm hộp biên AABB quét ngang, cơ chế liên kết thư viện gốc C++20 với Unity 6 qua `C-ABI`, cơ sở truyền thông mạng TCP/HTTPS và lưu trữ tài liệu BSON trên MongoDB, đồng thời giữ nguyên khung đề mục cơ sở lý thuyết AI để hợp nhất với thành viên phụ trách nhánh AI.
- **Chương 3 — Phân tích yêu cầu hệ thống:** Phân tích tài liệu thiết kế trò chơi (GDD), yêu cầu chức năng và phi chức năng của phần Game, giữ nguyên cấu trúc ca sử dụng hiện có, mô tả luồng điều hướng cảnh và lưu tiến trình; tổng hợp yêu cầu thu thập và chống trùng nhật ký của phần Server từ tài liệu đã kiểm toán; phân tích chi tiết hợp đồng giao tiếp giữa ba phân hệ `Game – Server – AI`, đối chiếu Raw TCP với HTTPS API và đánh giá mức độ sẵn sàng tích hợp.
- **Chương 4 — Thiết kế và xây dựng hệ thống:** Trình bày chi tiết thiết kế lõi mô phỏng C++20 ECS, chu trình thực thi `16` bước ở `60 Hz`, các cơ học hành động – vật lý – thể lực – luật thi đấu, hệ thống tiến trình Meta và `3` màn hướng dẫn tương tác, giao diện người dùng, âm thanh – hiệu ứng, cơ chế lưu trữ cục bộ an toàn, cầu nối `C-ABI` kèm nạp nóng DLL, quy trình đóng gói đa nền tảng, tổng hợp kiến trúc Server và thiết kế cổng nạp mô hình `Random Forest` vào `AIInputSystem`.
- **Chương 5 — Kiểm thử và đánh giá:** Trình bày môi trường, kịch bản và hiện trạng kiểm thử phân tầng của phần Game, khung kịch bản kiểm thử tiếp nhận – chống trùng – phục hồi của phần Server, khung đề mục thực nghiệm phần AI và đánh giá tổng hợp toàn hệ thống kèm các giới hạn kỹ thuật cần xác nhận trước khi nộp bản cuối.

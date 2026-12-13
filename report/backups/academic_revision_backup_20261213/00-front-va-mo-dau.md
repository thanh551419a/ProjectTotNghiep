# TÓM TẮT NỘI DUNG ĐỒ ÁN

Đồ án **“Xây dựng game bóng chuyền 2D tích hợp bot AI học từ hành vi người chơi”** thiết kế và xây dựng trò chơi bóng chuyền đối kháng hai chiều đa nền tảng (*The Spike Cross Remastered* trên Windows `x86_64` và Android `arm64-v8a`). Hệ thống tách rời hoàn toàn **Lõi mô phỏng** viết bằng C++20 khỏi **Tầng trình diễn** trên Unity 6, đồng thời thiết lập hợp đồng dữ liệu kết nối với phân hệ máy chủ thu thập nhật ký trận đấu và phân hệ huấn luyện đối thủ tự động (Bot AI).

Ở phân hệ Game, toàn bộ động học nhảy hai pha, quỹ đạo bóng parabol giải tích, va chạm lưới quét ngang, thể lực, hồi chiêu động và luật tính điểm được đặt trong thư viện gốc `SpikeCrossCore`. Lõi mô phỏng tổ chức dữ liệu theo Kiến trúc Thực thể – Thành phần – Hệ thống (ECS) tập thưa (`ComponentPool<T>`), tách kho ý định (`IntentStorage`) khỏi kho trạng thái có thẩm quyền (`ComponentStorage`) và chạy ở tần số cố định `60 Hz` (`16,67 ms`/nhịp). Ứng dụng Unity 6 giao tiếp với lõi C++20 qua Hợp đồng giao diện nhị phân C (`C-ABI`, `#pragma pack(4)`) kích thước `36 B` đầu vào, `156 B` thực thể và `4772 B` bản chụp, triển khai `12` cảnh song ngữ Việt – Anh gồm sảnh chính, `3` màn hướng dẫn tương tác cấp `3` sao, chiến dịch PvE `11` màn, đấu cược PvP cục bộ `6` đối thủ, Gacha `18` cầu thủ / `13` bậc hiếm, nâng cấp, nâng bậc `+1..+5` và ghép đá `3 -> 1`.

Ở ranh giới liên phân hệ, đồ án kiểm toán mã mạng C# đối chiếu với thiết kế máy chủ Java 17 / MongoDB 8.0.38 theo hợp đồng ba gói JSON (`Start`, `Action`, `End`), đề xuất HTTPS REST API cổng `443` gom lô theo pha bóng cho bản phát hành di động. Đồng thời, đồ án phân tích mô hình `Random Forest` (`100` cây, `21` đặc trưng, `9` lớp) trên nhánh `feat/dong`, chỉ ra `7` thay đổi vật lý trên nhánh chính đòi hỏi huấn luyện lại và thiết kế định dạng nhị phân `.srf` nạp qua `Sim_LoadAiModelFromMemory`.

Phân hệ Game được kiểm chứng bằng `static_assert`, bốn bộ kiểm thử C++20 gốc, `UnityDecoderHarness`, bộ kiểm thử Unity `P02`–`P05` và cơ chế nạp mặt sân JSON lúc chạy khắc phục lỗi hỏng cảnh `level9` trên Android IL2CPP. Hiện tại bản chính chạy ổn định với Bot quy tắc cơ sở trong `AIInputSystem`; bộ gửi nhật ký C# đang tắt chờ đồng bộ HTTPS, còn bảng đo tải VPS và thực nghiệm huấn luyện lại AI thuộc phần hợp nhất của hai thành viên cùng nhóm.

**Từ khóa:** Kiến trúc ECS, mô phỏng tất định C++20, giao diện nhị phân C-ABI, Unity 6, bóng chuyền 2D, học bắt chước.

---

# PHÂN CÔNG CÔNG VIỆC

Đồ án do nhóm ba sinh viên Khoa Công nghệ Thông tin, Học viện Công nghệ Bưu chính Viễn thông thực hiện. Quyển báo cáo này trình bày tổng thể kiến trúc ba phân hệ của đề tài, trong đó đi sâu toàn bộ thiết kế – cài đặt – kiểm thử của **Phân hệ Game và giao diện tích hợp biên hệ thống**, tổng hợp có kiểm chứng phần thiết kế Server từ tài liệu nhánh và giữ nguyên khung đề mục phần AI chuyên sâu để hợp nhất nhóm. Bảng dưới đây phân định phần việc phụ trách chính của từng thành viên.

| Phân hệ | Phụ trách | Nội dung công việc thực hiện chính | Phạm vi trong quyển báo cáo |
|---|---|---|---|
| **1. Game Client, Lõi C++20 & Biên tích hợp** | `[MISSING: họ tên & MSSV SV1]` | Lõi C++20 ECS `60 Hz` (`core-os-lib`), hợp đồng `C-ABI` (`36B/156B/4772B`), nạp nóng DLL, Bot quy tắc; `12` cảnh Unity 6 (`3` màn hướng dẫn, PvE, PvP cược, Gacha, nâng cấp/ghép đá, song ngữ `VI/EN`, Cinemachine, VFX/SFX, mặt sân JSON trên Android IL2CPP); kiểm thử `P02`–`P05`; kiểm toán Client–Server–AI và `10` biểu đồ Visual Paradigm. | Trình bày chi tiết xuyên suốt `Mở đầu`, `Chương 1–5`, `Kết luận`, `Phụ lục A`. |
| **2. Server thu thập nhật ký trận đấu** | `[MISSING: họ tên & MSSV SV2]` | Dịch vụ Java 17 tiếp nhận gói `Start / Action / End`, mô hình dữ liệu và chỉ mục chống trùng `(match_id, frame)` trên MongoDB 8.0.38, ghi dự phòng `.jsonl` (`SpoolWriter`, `PendingImportJob`), REST API chỉ đọc `X-API-Key` và triển khai `systemd` trên VPS Ubuntu 24.04. | Tổng hợp từ báo cáo nhánh Server đã kiểm toán; giữ nhãn `[MISSING]` ở ô số đo `T01`–`T18`. |
| **3. Huấn luyện và mô hình Bot AI** | `[MISSING: họ tên & MSSV SV3]` | Vector đặc trưng đối xứng (`MlFeaturesV1/V2`), `DatasetLogger`; đường ống Python huấn luyện `Decision Tree` / `Random Forest`, vòng học `DAgger` với chuyên gia quy tắc trên `MatchRunner`, mặt nạ an toàn và thực nghiệm trên nhánh `feat/dong`. | Giữ nguyên đề mục trống (`2.3`, `3.3`, `4.3.1–4/6–7`, `5.3`, `Kết luận 3`, `Phụ lục C`) để ghép; mô tả cổng tích hợp tại `3.4.1`, `4.3.5`. |

---

# DANH MỤC KÍ HIỆU VÀ CHỮ VIẾT TẮT

## 1. Danh mục các từ viết tắt

| Viết tắt | Thuật ngữ tiếng Anh | Nghĩa tiếng Việt trong báo cáo |
|---|---|---|
| AABB | Axis-Aligned Bounding Box | Hộp giới hạn va chạm song song trục tọa độ |
| ABI / C-ABI | C Application Binary Interface | Hợp đồng giao diện nhị phân chuẩn ngôn ngữ C |
| ACK | Acknowledgement | Bản tin xác nhận đã tiếp nhận gói dữ liệu |
| AI | Artificial Intelligence | Trí tuệ nhân tạo |
| API | Application Programming Interface | Giao diện lập trình ứng dụng |
| APK | Android Package Kit | Gói cài đặt ứng dụng trên hệ điều hành Android |
| BGM | Background Music | Nhạc nền trong trò chơi |
| BSON | Binary JSON | Định dạng tài liệu nhị phân của hệ quản trị MongoDB |
| DAgger | Dataset Aggregation | Thuật toán tập hợp dữ liệu lặp trong học bắt chước |
| DLL | Dynamic-Link Library | Thư viện liên kết động trên hệ điều hành Windows |
| ECS | Entity–Component–System | Kiến trúc Thực thể – Thành phần – Hệ thống |
| FR / NFR | Functional / Non-Functional Requirement | Yêu cầu chức năng / Yêu cầu phi chức năng |
| GC | Garbage Collection | Cơ chế thu gom bộ nhớ tự động của môi trường C# |
| GDD | Game Design Document | Tài liệu thiết kế trò chơi |
| HUD | Heads-Up Display | Giao diện hiển thị thông số trực tiếp trong trận đấu |
| HTTPS | Hypertext Transfer Protocol Secure | Giao thức truyền siêu văn bản bảo mật qua TLS |
| IL2CPP | Intermediate Language To C++ | Công nghệ biên dịch mã trung gian C# sang C++ gốc của Unity |
| JSON | JavaScript Object Notation | Định dạng trao đổi dữ liệu văn bản có cấu trúc |
| JSONL | JSON Lines | Định dạng tệp nhật ký lưu mỗi bản ghi JSON trên một dòng |
| MB / Se / WS | Middle Blocker / Setter / Wing Spiker | Phụ công chắn bóng / Chuyền hai / Chủ công biên |
| OVR | Overall Rating | Chỉ số đánh giá tổng hợp của vận động viên |
| P/Invoke | Platform Invocation Services | Cơ chế gọi hàm thư viện gốc từ mã quản lý C# (.NET/Unity) |
| POD | Plain Old Data | Cấu trúc dữ liệu phẳng tương thích bố cục bộ nhớ C |
| PvE | Player versus Environment | Chế độ người chơi vượt ải thi đấu với đối thủ máy |
| PvP | Player versus Player (Local Wager Arena) | Chế độ đấu trường đặt cược đối kháng (hiện đấu với AI Rival) |
| REST | Representational State Transfer | Kiểu kiến trúc giao diện dịch vụ web dựa trên tài nguyên |
| SFX | Sound Effects | Hiệu ứng âm thanh tương tác trong trận đấu |
| TCP | Transmission Control Protocol | Giao thức điều khiển giao vận hướng kết nối |
| TLS | Transport Layer Security | Giao thức bảo mật tầng giao vận |
| UC | Use Case | Ca sử dụng trong đặc tả yêu cầu hệ thống |
| uGUI | Unity GUI | Hệ thống giao diện người dùng dựa trên Canvas của Unity |
| UML | Unified Modeling Language | Ngôn ngữ mô hình hóa thống nhất (phiên bản 2.5) |
| URP | Universal Render Pipeline | Đường ống dựng hình đa nền tảng của Unity |
| UUID | Universally Unique Identifier | Mã định danh duy nhất phổ quát |
| VFX | Visual Effects | Hiệu ứng hình ảnh phản hồi trong trận đấu |
| VPS | Virtual Private Server | Máy chủ ảo riêng triển khai dịch vụ thu thập dữ liệu |

## 2. Danh mục các ký hiệu toán học và đơn vị mô phỏng chính

| Ký hiệu | Ý nghĩa kỹ thuật | Giá trị / Vị trí định nghĩa |
|---|---|---|
| $\Delta t$ | Chu kỳ thời gian cố định của một Nhịp mô phỏng (`Tick`) | $\Delta t = 1/60\text{ s} \approx 16,67\text{ ms}$ (Chương 2, Mục 2.1.1) |
| $\text{px}, \text{m}$ | Đơn vị chiều dài nội bộ của lõi mô phỏng và mét trong thế giới Unity | $80\text{ px} = 1,00\text{ m}$ (`PIXELS_PER_METER = 80.0f`) |
| $(a, b, c)$ | Bộ ba tham số của phương trình quỹ đạo bóng parabol $y(x) = a(x+b)^2 + c$ | Công thức `(2.1)`, `(2.2)` (Chương 2, Mục 2.1.2) |
| $v_x$ (`speed`) | Bước dịch chuyển ngang của bóng trong một nhịp mô phỏng (`px/tick`) | `speed = finalV0 * 0.04f` (Chương 2 & Chương 4) |
| $y_{\min}$ (`MIN_Y`) | Tung độ mặt sàn thi đấu trong hệ tọa độ mô phỏng C++20 | $y_{\min} = 265,0\text{ px}$ (Chương 2, Mục 2.1.2) |
| $x_{\text{net}}$ (`NET_X`) | Hoành độ tâm lưới chia đôi hai phần sân trái và phải | $x_{\text{net}} = 1370,0\text{ px}$; biên `9 m` tại `650,0` và `2090,0 px` |
| $x_{\text{land}}$ | Hoành độ điểm bóng chạm sàn dự kiến giải trực tiếp từ phương trình parabol | Công thức `(2.3)` (Chương 2, Mục 2.1.2) |

---

# MỞ ĐẦU

## 1. Lý do chọn đề tài

Trò chơi thể thao đối kháng hai chiều (2D), tiêu biểu là bộ môn bóng chuyền có nhịp pha bóng nhanh và cửa sổ chạm bóng chỉ kéo dài vài phần mười giây, đòi hỏi sự phối hợp chính xác giữa cơ học vật lý, phản hồi điều khiển và hành vi của đối thủ máy. Trong cách phát triển trò chơi phổ thông trên các công cụ dựng hình như Unity, logic di chuyển, tính quỹ đạo bóng, xét va chạm lưới và chấm điểm thường được viết trực tiếp bên trong các lớp kịch bản gắn với khung hình hiển thị (`MonoBehaviour`). Cách tổ chức nguyên khối này giúp dựng nguyên mẫu nhanh nhưng bộc lộ ba hạn chế lớn khi phát triển thành sản phẩm hoàn chỉnh có tích hợp học máy. Thứ nhất, biến thiên tốc độ khung hình trên thiết bị di động dễ làm lệch kết quả va chạm và độ cao điểm chạm bóng. Thứ hai, việc gắn chặt luật chơi vào bộ dựng hình khiến hệ thống không thể chạy mô phỏng tốc độ cao không giao diện (*headless simulation*) để sinh dữ liệu hay đánh giá hàng loạt trận đấu. Thứ ba, cùng một tập quy tắc vật lý rất khó dùng chung nhất quán giữa bản máy tính, bản di động Android và công cụ tái tạo dữ liệu phía máy chủ.

Ở khía cạnh xây dựng đối thủ tự động (Bot AI), bộ điều khiển thuần quy tắc (*rule-based*) giữ được tính tuân thủ luật sân bãi nhưng dễ lặp lại cùng một khuôn mẫu phản ứng trước các đường bóng quen thuộc. Hướng tiếp cận học bắt chước (*Imitation Learning / Behavior Cloning*) kết hợp thu thập dữ liệu có chuyên gia hiệu chỉnh (*DAgger*) và mô hình cây quyết định / rừng ngẫu nhiên (*Decision Tree / Random Forest*) cho phép Bot học phân phối lựa chọn hành động (`Bump`, `Set`, `Jump`, `SpikeLight`, `SpikeMedium`, `SpikeStrong`, `Slide`) từ dữ liệu thi đấu `[1], [2]`. Tuy nhiên, để áp dụng hướng tiếp cận này vào một trò chơi di động thực tế, hệ thống cần đồng thời hai nền tảng phần mềm: một lõi mô phỏng tất định tách rời khỏi đồ họa để tái tạo chính xác vector trạng thái theo từng nhịp, và một giao thức thu thập nhật ký thao tác gọn nhẹ, chống trùng lặp từ thiết bị người chơi gửi về máy chủ tập trung.

Nhìn từ góc độ Công nghệ phần mềm, đây là bài toán thiết kế kiến trúc phân tách trách nhiệm theo hợp đồng dữ liệu tường minh giữa mô phỏng thời gian thực, trình diễn đa nền tảng, dịch vụ thu thập dữ liệu và đường ống học máy. Xuất phát từ yêu cầu đó, nhóm thực hiện đề tài **“Xây dựng game bóng chuyền 2D tích hợp bot AI học từ hành vi người chơi”** với sản phẩm trung tâm là trò chơi *The Spike Cross Remastered*. Toàn bộ vật lý và luật bóng chuyền được đóng gói thành thư viện C++20 ECS độc lập chạy ở Nhịp mô phỏng cố định `60 Hz`, giao tiếp với ứng dụng khách Unity 6 qua Hợp đồng giao diện nhị phân C (`C-ABI`), đồng thời mở hai ranh giới dữ liệu chuẩn hóa để kết nối với máy chủ thu thập nhật ký trận đấu và nạp mô hình cho hệ thống điều khiển đối thủ `AIInputSystem`.

## 2. Mục tiêu của đồ án

### 2.1. Mục tiêu tổng quát và các mục tiêu cụ thể

Đồ án hướng tới xây dựng hoàn chỉnh phân hệ trò chơi bóng chuyền 2D đa nền tảng có lõi mô phỏng C++20 tách biệt, đồng thời chuẩn hóa các giao diện dữ liệu và đánh giá mức độ sẵn sàng tích hợp đầu-cuối giữa ba phân hệ `Game Client – Log Server – AI Training`. Bốn mục tiêu kỹ thuật cụ thể được đặt ra gồm:

- **Mục tiêu 1 (`MT1` — Lõi mô phỏng bóng chuyền 2D tất định C++20 ECS):** Thiết kế kho thành phần dạng tập thưa (`ComponentPool<T>`, `ComponentStorage`, `IntentStorage`) và chu trình thực thi `16` bước ở tần số cố định `60 Hz` (`16,67 ms`/nhịp), không phụ thuộc thư viện đồ họa. Giải quyết đầy đủ các cơ học chuyên biệt của trò chơi gồm: quỹ đạo bóng parabol giải tích chống lỗi `NaN`, xét va chạm lưới quét ngang chống kẹt góc trên, nhảy hai pha có treo đỉnh `0,10 s` và ngưỡng mở khóa đập bóng `80%`, giao bóng tấn công hai giai đoạn giữ–thả, cơ chế thể lực (`Stamina`) và đỡ văng bóng (`Shank`), bay người cứu bóng (`Slide`), chuyển động chậm toàn cục `1/10` khi đập bóng sống và nảy sàn hai giai đoạn sau khi ghi điểm.
- **Mục tiêu 2 (`MT2` — Hợp đồng nhị phân `C-ABI` và ứng dụng Unity 6 đa nền tảng):** Khóa cứng bố cục bộ nhớ `#pragma pack(4)` giữa C++20 và C# (`36 B` đầu vào, `156 B` mỗi thực thể, `4772 B` bản chụp) không phát sinh cấp phát bộ nhớ thu gom rác mỗi nhịp, hỗ trợ nạp nóng bản sao bóng DLL ngay trong Unity Editor. Xây dựng trọn vẹn `12` cảnh sản phẩm hỗ trợ song ngữ Việt – Anh (gồm `3` màn hướng dẫn tương tác, chiến dịch PvE `11` màn, đấu trường đặt cược PvP `6` đối thủ, hệ thống Gacha – nâng cấp – nâng bậc – ghép đá `3 -> 1`, điều khiển cảm ứng tùy biến, máy quay kép Cinemachine, âm thanh `8` kênh) và đóng gói ổn định cho Windows `x86_64` cùng Android `arm64-v8a` (IL2CPP).
- **Mục tiêu 3 (`MT3` — Chuẩn hóa và kiểm toán giao thức thu thập nhật ký Client – Server):** Đối chiếu thực chứng mã nguồn mạng phía C# với tài liệu thiết kế máy chủ thu thập nhật ký (Java 17, MongoDB 8.0.38) theo hợp đồng ba gói tin JSON (`Start`, `Action`, `End`); phân tích so sánh giữa Raw TCP cổng `9000` và HTTPS REST API cổng `443` để xác lập phương án truyền tải an toàn, chịu lỗi mạng cho bản phát hành di động đầu tiên.
- **Mục tiêu 4 (`MT4` — Đánh giá tương thích và thiết kế cổng tích hợp mô hình AI):** Phân tích nhánh nghiên cứu AI (`feat/dong`), xác định rõ bản chất dữ liệu mô hình `Random Forest` (`100` cây) so với vector đặc trưng trạng thái, kiểm tra độ tương thích vật lý giữa môi trường huấn luyện cũ và lõi C++20 hiện hành, từ đó thiết kế định dạng mô hình nhị phân phẳng `.srf` và giao diện nạp mô hình động `Server -> Unity -> C-ABI -> AIInputSystem` không làm thay đổi logic mô phỏng.

### 2.2. Liên kết truy vết mục tiêu sang thiết kế và kiểm thử

Mỗi mục tiêu trên được gắn trực tiếp với đặc tả yêu cầu ở Chương 3, thiết kế cài đặt ở Chương 4 và được đối chiếu bằng chứng hoàn thành tại Chương 5 (`Bảng 5.1` và `Bảng 5.4`). Mọi thông số kỹ thuật định lượng nêu trong báo cáo đều được đăng ký nguồn truy vết tới tệp mã nguồn hoặc tài liệu nhánh tương ứng trong sổ số liệu `evidence/claims.csv`.

## 3. Đối tượng và phạm vi thực hiện

**Đối tượng nghiên cứu và xây dựng** của đồ án gồm hai phần: (1) kiến trúc phần mềm trò chơi đối kháng thời gian thực tách biệt lõi mô phỏng C++20 ECS với tầng trình diễn Unity 6 qua `C-ABI`; và (2) cơ chế giao tiếp dữ liệu giữa ứng dụng trò chơi với dịch vụ thu thập nhật ký trận đấu và mô hình Bot AI học bắt chước.

Để bảo đảm tính minh bạch học thuật, **phạm vi của hệ thống** tại thời điểm hoàn thành quyển báo cáo được phân định rõ thành ba nhóm:

- **Các thành phần đã triển khai hoàn chỉnh và kiểm chứng trên nhánh chính (`HEAD`):** Thư viện lõi mô phỏng C++20 ECS, bản biên dịch gốc `SpikeCrossCore.dll` (Windows `x86_64`) và `libSpikeCrossCore.so` (Android `arm64-v8a`), cầu nối `SpikeNativeBridge` kèm nạp nóng DLL, bộ điều khiển Bot quy tắc cơ sở trong `AIInputSystem`, toàn bộ `12` cảnh Unity 6, cơ chế lưu hồ sơ nguyên tử `.tmp`/`.bak`, cấu hình mặt sân nạp từ JSON lúc chạy khắc phục lỗi hỏng cảnh trên Android IL2CPP, cùng bốn bộ kiểm thử C++ gốc, `UnityDecoderHarness` và các bộ kiểm thử chấp nhận Unity (`P02`–`P05`).
- **Các thành phần đã có nguyên mẫu/nhánh riêng đang chờ đồng bộ hợp đồng:** Lớp gửi nhật ký HTTP bất đồng bộ `MatchRallyLogClient.cs` phía Unity (mặc định đang tắt trong `server_log_config.json` và dùng lược đồ thử nghiệm theo pha bóng), dịch vụ máy chủ Java 17 / MongoDB 8.0.38 trong báo cáo nhánh Server (`BaoCaoDoAn.md`, hiện còn các ô số đo thực tế trên VPS chờ thành viên Server điền), và mô hình `Random Forest` `100` cây trên nhánh `feat/dong` (đã huấn luyện và chạy suy luận C++ trên bộ thông số vật lý cũ tháng 10/2026).
- **Các nội dung nằm ngoài phạm vi của đồ án hiện tại:**
  - Chưa triển khai thi đấu ghép trận đồng bộ thời gian thực giữa hai người chơi qua mạng Internet (*online multiplayer netcode*); cảnh `PvPArena` hiện là chế độ đấu trường đặt cược cục bộ với `6` đối thủ máy phân tầng chỉ số.
  - Chưa mở khóa điều khiển đội hình `3v3` trên sân; trận đấu hiện vận hành thể thức `1v1` (`PLAYER` đấu `OPPONENT_1`), trong khi các khe thực thể `1, 2, 4, 5` được cấp phát sẵn trong kho dữ liệu cho hướng mở rộng.
  - Không kết nối cổng thanh toán tiền thật (toàn bộ Vàng, Kim cương và chiêu mộ Gacha là kinh tế nội bộ lưu cục bộ) và không thực hiện huấn luyện mô hình học máy trực tiếp trên thiết bị di động của người chơi.

## 4. Phương pháp thực hiện

Đồ án được triển khai theo quy trình kỹ nghệ phần mềm hướng hợp đồng dữ liệu (*contract-first engineering*) gồm năm bước tuần tự:

1. **Khảo sát cơ chế nghiệp vụ và phân tách biên mô phỏng:** Phân tích đặc thù cơ học bóng chuyền 2D để tách toàn bộ trạng thái vật lý và luật thi đấu ra khỏi vòng đời đối tượng hiển thị của Unity, thiết lập bất biến một điểm ghi (*Single-Writer Invariant*) và phân tách `Intent – State` ở tần số cố định `60 Hz`.
2. **Đặc tả hợp đồng nhị phân và hợp đồng thông điệp liên phân hệ:** Định nghĩa các cấu trúc C phẳng (`POD`) khóa cứng kích thước bằng `static_assert` lúc biên dịch C++ đối xứng với `Marshal.SizeOf` phía C#, đồng thời xác lập lược đồ ba gói JSON mục tiêu (`Start`, `Action`, `End`) và giao diện `CharacterIntent` làm ranh giới phát triển song song cho ba thành viên.
3. **Mô hình hóa kiến trúc và luồng xử lý bằng UML 2.5:** Thiết kế bộ biểu đồ triển khai, biểu đồ lớp ECS, biểu đồ hoạt động chu trình `16` bước và cơ học bóng, biểu đồ trạng thái pha bóng và biểu đồ tuần tự `C-ABI` / `Server` / `AI` trên công cụ Visual Paradigm (bảo toàn nguyên trạng biểu đồ ca sử dụng tổng quát `UCTQ` của nhóm).
4. **Cài đặt đa nền tảng và xử lý tương thích nhị phân di động:** Phát triển thư viện C++20 dùng chung cho MSVC (`x86_64`) và Android NDK (`arm64-v8a`), xây dựng `12` cảnh Unity 6 và tái cấu trúc dữ liệu lưới mặt sân `2.5D` sang cấu hình JSON nạp lúc chạy để đảm bảo tính ổn định trên trình biên dịch IL2CPP.
5. **Kiểm thử tự động phân tầng và kiểm toán chéo tài liệu – mã nguồn:** Thực hiện kiểm thử dựa trên nhật ký trạng thái (*log-only QA*) từ tầng C++ gốc, trình giải mã `.NET` độc lập đến các bộ kiểm thử Unity `P02`–`P05`, đồng thời đối chiếu trực tiếp mã nguồn C# với nhánh `feat/dong` và báo cáo nhánh Server để nhận diện sớm các điểm lệch trước khi hợp nhất.

## 5. Sản phẩm của đồ án

Các sản phẩm và hiện vật bàn giao thuộc phạm vi thực hiện của tác giả gồm:

- **Thư viện Lõi mô phỏng C++20 ECS và gói nhị phân đa nền tảng:** Mã nguồn `core-os-lib/Source/` cùng thư viện biên dịch `SpikeCrossCore.dll` (Windows `x86_64`) và `libSpikeCrossCore.so` (Android `arm64-v8a`).
- **Ứng dụng trò chơi *The Spike Cross Remastered* trên Unity 6:** Dự án hoàn chỉnh gồm `12` cảnh giao diện và thi đấu, hệ thống tiến trình Meta lưu trữ nguyên tử, `3` màn hướng dẫn tương tác, hỗ trợ song ngữ Việt – Anh và bản đóng gói thực thi cho Windows cùng tệp cài đặt `.apk` cho Android.
- **Hệ thống kiểm thử tự động 4 tầng:** Bốn chương trình kiểm thử gốc C++ (`SimulationNativeTest`, `SimulationArchTest`, `P02InputContractTest`, `SimSnapshotCoverageTest`), công cụ `UnityDecoderHarness` và các bộ kiểm thử chấp nhận Unity (`P02`–`P05`).
- **Bộ hồ sơ thiết kế và kiểm toán tích hợp:** Tệp dự án Visual Paradigm có thể chỉnh sửa (`DATN_SpikeCross.vpp`) kèm `10` biểu đồ kỹ thuật độ phân giải cao, báo cáo kiểm toán giao thức Client – Server, báo cáo đánh giá mức độ sẵn sàng tích hợp AI và quyển báo cáo đồ án tốt nghiệp định dạng Microsoft Word (`.docx`).

## 6. Bố cục của đồ án

Ngoài phần Mở đầu, Kết luận, Tài liệu tham khảo và Phụ lục, nội dung chính của báo cáo gồm năm chương:

- **Chương 1 — Tổng quan đề tài:** Trình bày bối cảnh bài toán, mục tiêu sản phẩm, giới thiệu hoàn chỉnh `12` cảnh giao diện và tính năng của trò chơi dưới góc nhìn người chơi, khảo sát các giải pháp liên quan và định hình kiến trúc tổng thể ba phân hệ.
- **Chương 2 — Cơ sở lý thuyết và công nghệ:** Trình bày nền tảng kiến trúc ECS tập thưa, mô hình toán học quỹ đạo parabol giải tích và va chạm hộp biên AABB quét ngang, cơ chế liên kết C++20 – Unity 6 qua `C-ABI`, cơ sở truyền thông TCP/HTTPS – MongoDB của phần Server và giữ nguyên khung đề mục lý thuyết của phần AI.
- **Chương 3 — Phân tích yêu cầu hệ thống:** Phân tích tài liệu thiết kế trò chơi (GDD), yêu cầu chức năng/phi chức năng, đặc tả ca sử dụng và luồng điều hướng `12` cảnh của phần Game; tổng hợp có kiểm toán yêu cầu thu thập – chống trùng nhật ký của phần Server; phân tích chi tiết hợp đồng giao tiếp `Game – Server – AI`, so sánh Raw TCP với HTTPS API và xác lập điều kiện chấp nhận tích hợp.
- **Chương 4 — Thiết kế và xây dựng hệ thống:** Trình bày thiết kế chi tiết và kết quả cài đặt Lõi mô phỏng C++20 ECS `16` bước, cơ học hành động – vật lý – thể lực – luật thi đấu, hệ thống tiến trình Meta, điều khiển – máy quay – hiệu ứng, lưu trữ JSON lúc chạy, cầu nối `C-ABI` và đóng gói đa nền tảng; đồng thời tổng hợp kiến trúc Server và thiết kế cổng nạp mô hình nhị phân `.srf` vào `AIInputSystem`.
- **Chương 5 — Kiểm thử và đánh giá:** Trình bày môi trường, kịch bản và hiện trạng kiểm thử phân tầng của phần Game, khung `18` kịch bản kiểm thử `T01`–`T18` của phần Server, khung đề mục thực nghiệm phần AI và đánh giá tổng hợp mức độ đạt mục tiêu cùng các hạn chế kỹ thuật.

**Quy ước trình bày trong báo cáo:** Trong toàn bộ quyển báo cáo, thuật ngữ *“nhóm”* chỉ nhóm ba sinh viên thực hiện đề tài; các tính năng được gắn nhãn rõ theo ba trạng thái *“đã triển khai”* (có mã nguồn và đường chạy kiểm chứng trên nhánh chính), *“đang phát triển / nguyên mẫu”* (đã có trên nhánh riêng hoặc đang tắt chờ đồng bộ hợp đồng) và *“kiến trúc đề xuất”* (thiết kế giao diện cho bước hợp nhất tiếp theo). Ký hiệu `[MISSING: ...]` đánh dấu trung thực các thông tin hành chính hoặc ô số liệu đo thực tế đang chờ thành viên phụ trách nhánh tương ứng bổ sung. Các tên lớp, tên hàm, trường JSON và hằng số cấu hình (`SimulationRuntime`, `ComponentStorage`, `Get_data`, `NativeSimData`, `CharacterIntent`) được giữ nguyên dạng tiếng Anh như trong mã nguồn để bảo đảm tính chính xác khi đối chiếu kỹ thuật.

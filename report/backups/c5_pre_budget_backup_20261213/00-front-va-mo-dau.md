# TÓM TẮT NỘI DUNG ĐỒ ÁN

Đồ án **“Xây dựng game bóng chuyền 2D tích hợp bot AI học từ hành vi người chơi”** nghiên cứu thiết kế và phát triển trò chơi bóng chuyền đối kháng hai chiều đa nền tảng (*The Spike Cross Remastered* trên Windows và Android). Kiến trúc hệ thống tách biệt hoàn toàn lõi mô phỏng trận đấu viết bằng C++20 khỏi tầng trình diễn đồ họa trên Unity 6, đồng thời xây dựng các giao diện trao đổi dữ liệu với phân hệ máy chủ thu thập nhật ký trận đấu và phân hệ huấn luyện đối thủ tự động (Bot AI).

Ở phân hệ trò chơi, toàn bộ quy tắc chuyển động, quỹ đạo bóng parabol giải tích, xử lý va chạm lưới, cơ chế thể lực và luật tính điểm được đóng gói trong thư viện C++20 theo kiến trúc Thực thể – Thành phần – Hệ thống (ECS), vận hành ở nhịp thời gian cố định 60 Hz. Ứng dụng Unity 6 giao tiếp với lõi mô phỏng qua giao diện nhị phân C (C-ABI) có kích thước bản ghi cố định để hiển thị hình ảnh, âm thanh, điều khiển cảm ứng và quản lý 12 màn hình chức năng song ngữ Việt – Anh, bao gồm chuỗi màn hướng dẫn tương tác, chiến dịch PvE, đấu trường đặt cược với đối thủ máy, tuyển mộ và phát triển cầu thủ.

Ở góc độ tích hợp hệ thống, đồ án đối chiếu giao thức thu thập nhật ký trận đấu theo ba loại bản tin JSON (khởi tạo trận, chuỗi thao tác theo nhịp và kết thúc trận) giữa ứng dụng khách và dịch vụ máy chủ Java / MongoDB, đề xuất phương án truyền tải qua HTTPS REST API cho bản phát hành di động, đồng thời đánh giá khả năng tích hợp mô hình rừng ngẫu nhiên (Random Forest) từ nhánh nghiên cứu AI vào hệ thống điều khiển đối thủ mà không làm thay đổi logic mô phỏng. Phân hệ trò chơi đã được kiểm chứng thông qua các bộ kiểm thử tự động ở cả tầng C++ và Unity, đóng gói hoạt động ổn định trên máy tính và thiết bị Android; phần đồng bộ cổng gửi nhật ký trực tuyến, số liệu đo tải máy chủ thực tế và huấn luyện lại mô hình AI trên thông số vật lý mới được xác định rõ là phạm vi hợp nhất tiếp theo của nhóm.

**Từ khóa:** Kiến trúc ECS, mô phỏng tất định, giao diện nhị phân C-ABI, Unity, trò chơi bóng chuyền 2D, học bắt chước.

---

# PHÂN CÔNG CÔNG VIỆC

Đồ án do nhóm ba sinh viên Khoa Công nghệ Thông tin, Học viện Công nghệ Bưu chính Viễn thông thực hiện. Quyển báo cáo này trình bày kiến trúc tổng thể của ba phân hệ, trong đó đi sâu toàn bộ quá trình phân tích, thiết kế, xây dựng và kiểm thử **Phân hệ Game cùng giao diện tích hợp liên phân hệ**, tổng hợp có kiểm chứng thiết kế của phân hệ Server từ tài liệu nhánh và giữ nguyên khung đề mục chuyên sâu của phân hệ AI để hợp nhất báo cáo nhóm.

| Phân hệ | Phụ trách | Nội dung công việc chính | Phạm vi trong quyển báo cáo |
|---|---|---|---|
| **1. Phân hệ Game & Tích hợp biên hệ thống** | `[MISSING: họ tên & MSSV SV1]` | Thiết kế và xây dựng lõi mô phỏng C++20 ECS 60 Hz, cầu nối nhị phân C-ABI, Bot quy tắc cơ sở; phát triển ứng dụng Unity 6 đa nền tảng (12 màn hình, 3 màn hướng dẫn tương tác, tiến trình nhân vật, điều khiển, máy quay, hiệu ứng âm thanh – hình ảnh); đóng gói Windows/Android, kiểm thử tự động, kiểm toán giao thức tích hợp và thiết kế bộ biểu đồ kỹ thuật. | Trình bày đầy đủ tại Mở đầu, Chương 1–5, Kết luận và Phụ lục A. |
| **2. Phân hệ Server thu thập nhật ký** | `[MISSING: họ tên & MSSV SV2]` | Thiết kế dịch vụ Java 17 tiếp nhận nhật ký thao tác trận đấu, thiết kế cơ sở dữ liệu và chỉ mục chống trùng trên MongoDB, cơ chế ghi dự phòng trên đĩa khi gián đoạn, API truy vấn dữ liệu cho nhánh AI và triển khai trên máy chủ ảo Ubuntu. | Tổng hợp từ báo cáo kỹ thuật nhánh Server đã rà soát; giữ nhãn chờ bổ sung tại các ô số đo thực tế trên máy chủ. |
| **3. Phân hệ Huấn luyện Bot AI** | `[MISSING: họ tên & MSSV SV3]` | Thiết kế bộ đặc trưng trạng thái, xây dựng quy trình tiền xử lý và huấn luyện mô hình cây quyết định / rừng ngẫu nhiên kết hợp học bắt chước có chuyên gia hiệu chỉnh (DAgger), thiết kế bộ lọc hành động an toàn và thực nghiệm đánh giá Bot. | Giữ nguyên cấu trúc đề mục phần AI (2.3, 3.3, 4.3, 5.3, Phụ lục C) để ghép nội dung; phân tích giao diện tích hợp với Game tại Mục 3.4.1 và 4.3.5. |

---

# DANH MỤC KÍ HIỆU VÀ CHỮ VIẾT TẮT

## 1. Danh mục các từ viết tắt

| Viết tắt | Thuật ngữ tiếng Anh | Nghĩa tiếng Việt |
|---|---|---|
| AABB | Axis-Aligned Bounding Box | Hộp giới hạn va chạm song song trục tọa độ |
| ABI / C-ABI | C Application Binary Interface | Giao diện nhị phân ứng dụng chuẩn ngôn ngữ C |
| ACK | Acknowledgement | Bản tin xác nhận đã tiếp nhận dữ liệu |
| AI | Artificial Intelligence | Trí tuệ nhân tạo |
| API | Application Programming Interface | Giao diện lập trình ứng dụng |
| APK | Android Package Kit | Gói cài đặt ứng dụng trên hệ điều hành Android |
| BGM / SFX | Background Music / Sound Effects | Nhạc nền / Hiệu ứng âm thanh trong trò chơi |
| BSON | Binary JSON | Định dạng lưu trữ tài liệu nhị phân của MongoDB |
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
| MB / Se / WS | Middle Blocker / Setter / Wing Spiker | Phụ công chắn bóng / Chuyền hai / Chủ công biên |
| OVR | Overall Rating | Chỉ số đánh giá tổng hợp của cầu thủ |
| P/Invoke | Platform Invocation Services | Cơ chế gọi hàm thư viện gốc từ mã quản lý C# |
| PvE | Player versus Environment | Chế độ vượt màn thi đấu với đối thủ máy |
| PvP | Player versus Player (Wager Arena) | Chế độ đấu trường đặt cược đối kháng (hiện đấu với AI Rival) |
| REST | Representational State Transfer | Kiểu kiến trúc dịch vụ web dựa trên tài nguyên |
| TCP | Transmission Control Protocol | Giao thức điều khiển giao vận hướng kết nối |
| TLS | Transport Layer Security | Giao thức bảo mật tầng giao vận |
| UC | Use Case | Ca sử dụng trong đặc tả yêu cầu hệ thống |
| UML | Unified Modeling Language | Ngôn ngữ mô hình hóa thống nhất |
| URP | Universal Render Pipeline | Đường ống dựng hình đa nền tảng của Unity |
| UUID | Universally Unique Identifier | Mã định danh duy nhất phổ quát |
| VFX | Visual Effects | Hiệu ứng hình ảnh phản hồi trong trận đấu |
| VPS | Virtual Private Server | Máy chủ ảo riêng triển khai dịch vụ thu thập dữ liệu |

## 2. Danh mục các ký hiệu toán học và đơn vị mô phỏng

| Ký hiệu | Ý nghĩa | Quy ước trong hệ thống |
|---|---|---|
| $\Delta t$ | Chu kỳ thời gian cố định của một nhịp mô phỏng | $\Delta t = 1/60\text{ s} \approx 16,67\text{ ms}$ (60 Hz) |
| $\text{px}, \text{m}$ | Đơn vị chiều dài nội bộ của mô phỏng và đơn vị mét hiển thị | $80\text{ px} = 1,00\text{ m}$ |
| $(a, b, c)$ | Tham số độ mở và tọa độ đỉnh của quỹ đạo parabol $y(x) = a(x+b)^2 + c$ | Công thức (2.1), (2.2) tại Chương 2 |
| $v_x$ | Bước dịch chuyển ngang của bóng trong một nhịp mô phỏng | Đơn vị $\text{px/nhịp}$ |
| $y_{\min}, x_{\text{net}}$ | Tung độ mặt sàn thi đấu và hoành độ tâm lưới | $y_{\min} = 265,0\text{ px}$; $x_{\text{net}} = 1370,0\text{ px}$ |
| $x_{\text{land}}$ | Hoành độ điểm bóng chạm sàn dự kiến tính từ phương trình parabol | Công thức (2.3) tại Chương 2 |

---

# MỞ ĐẦU

## 1. Lý do chọn đề tài

Trò chơi thể thao đối kháng hai chiều như bóng chuyền có nhịp độ pha bóng diễn ra nhanh, đòi hỏi sự phối hợp chặt chẽ giữa mô phỏng vật lý chính xác, độ nhạy của thao tác điều khiển và hành vi hợp lý của đối thủ máy. Khi xây dựng các trò chơi dạng này trực tiếp trên công cụ đồ họa theo hướng gắn liền logic vật lý, xét va chạm và luật tính điểm vào vòng lặp khung hình hiển thị, hệ thống thường gặp ba hạn chế kỹ thuật. Thứ nhất, sự biến thiên tốc độ khung hình trên các thiết bị di động khác nhau dễ dẫn đến sai lệch kết quả va chạm và thời điểm chạm bóng. Thứ hai, sự phụ thuộc vào bộ dựng hình cản trở việc chạy mô phỏng tốc độ cao không giao diện để kiểm thử tự động hoặc sinh dữ liệu huấn luyện học máy. Thứ ba, việc dùng chung một bộ quy tắc thi đấu nhất quán giữa bản máy tính, bản di động và công cụ tái tạo dữ liệu phía máy chủ trở nên phức tạp.

Bên cạnh đó, trong thiết kế đối thủ tự động (Bot AI), cách lập trình thuần quy tắc đảm bảo tuân thủ luật sân bãi nhưng dễ bộc lộ hành vi lặp lại trước các tình huống bóng quen thuộc. Hướng tiếp cận học bắt chước từ dữ liệu hành vi người chơi kết hợp thuật toán tập hợp dữ liệu lặp (DAgger) và mô hình rừng ngẫu nhiên (Random Forest) giúp tạo ra lối chơi đa dạng hơn với chi phí suy luận nhỏ [1], [2]. Tuy nhiên, hướng đi này đòi hỏi phần mềm trò chơi phải có một lõi mô phỏng tất định để tái tạo chính xác trạng thái trận đấu và một kênh thu thập nhật ký thao tác gọn nhẹ, tin cậy từ thiết bị người chơi về máy chủ.

Từ bài toán thực tế trên, nhóm lựa chọn thực hiện đề tài **“Xây dựng game bóng chuyền 2D tích hợp bot AI học từ hành vi người chơi”** với sản phẩm trung tâm là trò chơi *The Spike Cross Remastered*. Giải pháp cốt lõi của đồ án là phân tách rạch ròi hệ thống thành ba phân hệ giao tiếp qua hợp đồng dữ liệu: lõi mô phỏng C++20 độc lập công cụ đồ họa kết nối với tầng trình diễn Unity 6 đa nền tảng, dịch vụ máy chủ thu thập nhật ký trận đấu và hệ thống huấn luyện mô hình Bot AI.

## 2. Mục tiêu của đồ án

### 2.1. Mục tiêu tổng quát và các mục tiêu cụ thể

Đồ án hướng tới xây dựng hoàn chỉnh sản phẩm trò chơi bóng chuyền 2D đa nền tảng dựa trên lõi mô phỏng C++20 tách biệt, đồng thời chuẩn hóa giao thức dữ liệu và kiến trúc tích hợp với phân hệ máy chủ và phân hệ AI. Bốn mục tiêu cụ thể được đặt ra gồm:

- **Mục tiêu 1 (MT1 — Xây dựng lõi mô phỏng bóng chuyền 2D tất định):** Thiết kế và hiện thực hóa thư viện mô phỏng C++20 theo kiến trúc ECS vận hành ở nhịp cố định 60 Hz, không phụ thuộc công cụ đồ họa, giải quyết trọn vẹn các cơ học quỹ đạo bóng parabol, va chạm lưới, nhảy hai pha, giao bóng tấn công, thể lực phòng thủ, trượt cứu bóng và luật thi đấu bóng chuyền.
- **Mục tiêu 2 (MT2 — Thiết kế cầu nối nhị phân và ứng dụng Unity 6 đa nền tảng):** Xây dựng giao diện truyền trạng thái nhị phân kích thước cố định giữa C++20 và C#, phát triển hoàn chỉnh hệ thống 12 màn hình chức năng song ngữ Việt – Anh (bao gồm hướng dẫn tương tác, chiến dịch PvE, đấu trường đặt cược, tuyển mộ và nâng cấp cầu thủ, điều khiển cảm ứng tùy biến, máy quay và âm thanh – hiệu ứng) đóng gói cho Windows và Android.
- **Mục tiêu 3 (MT3 — Chuẩn hóa giao thức thu thập nhật ký Client – Server):** Kiểm toán và đối chiếu triển khai truyền nhận phía ứng dụng khách với thiết kế máy chủ thu thập nhật ký theo hợp đồng ba bản tin JSON (`Start`, `Action`, `End`), từ đó đánh giá và lựa chọn giao thức mạng phù hợp cho bản phát hành di động đầu tiên.
- **Mục tiêu 4 (MT4 — Đánh giá tương thích và thiết kế cơ chế tích hợp mô hình AI):** Phân tích sự tương thích giữa mô hình Random Forest trên nhánh nghiên cứu AI với lõi mô phỏng hiện hành, xác định các điều kiện đồng bộ dữ liệu vật lý và thiết kế cơ chế nạp mô hình nhị phân từ máy chủ vào hệ thống điều khiển đối thủ mà không sửa đổi logic mô phỏng.

### 2.2. Liên kết truy vết mục tiêu sang thiết kế và kiểm thử

Mỗi mục tiêu trên được cụ thể hóa thành các yêu cầu hệ thống ở Chương 3, giải quyết bằng các quyết định kiến trúc ở Chương 4 và được đánh giá đối chiếu kết quả đạt được ở Chương 5 (Bảng 5.1 và Bảng 5.4).

## 3. Đối tượng và phạm vi thực hiện

**Đối tượng nghiên cứu** của đồ án là kiến trúc trò chơi đối kháng thời gian thực tách rời lõi mô phỏng C++20 khỏi công cụ dựng hình Unity 6, cùng các hợp đồng trao đổi dữ liệu phục vụ thu thập nhật ký hành vi và tích hợp mô hình Bot học bắt chước.

**Phạm vi thực hiện** tại thời điểm hoàn thành báo cáo được phân định minh bạch theo ba nhóm:

- **Phần đã triển khai hoàn chỉnh trên nhánh sản phẩm chính:** Thư viện lõi mô phỏng C++20 ECS, gói thư viện gốc cho Windows và Android, cầu nối dữ liệu C++ – C#, bộ điều khiển đối thủ theo quy tắc cơ sở, toàn bộ 12 màn hình trò chơi trên Unity 6, cơ chế lưu trữ tiến trình cục bộ an toàn và các bộ kiểm thử tự động phân tầng.
- **Phần đã có nguyên mẫu riêng đang chờ đồng bộ hợp đồng tích hợp:** Thành phần gửi nhật ký HTTP bất đồng bộ phía Unity (hiện đang tắt mặc định trong cấu hình), dịch vụ máy chủ Java / MongoDB theo tài liệu nhánh Server (chờ bổ sung số liệu đo tải thực tế trên VPS) và mô hình Random Forest trên nhánh nghiên cứu AI (đã huấn luyện trên bộ thông số vật lý phiên bản trước).
- **Phần nằm ngoài phạm vi của đồ án:** Không xây dựng chế độ ghép trận đối kháng trực tuyến thời gian thực giữa hai người chơi qua Internet (chế độ PvP hiện tại là đấu trường đặt cược cục bộ với đối thủ máy); chưa kích hoạt điều khiển đội hình 3 đấu 3 trên sân (trận đấu hiện chạy thể thức 1 đấu 1); không tích hợp thanh toán tiền thật và không huấn luyện mô hình trực tiếp trên thiết bị di động.

## 4. Phương pháp thực hiện

Đồ án được thực hiện theo phương pháp phát triển phần mềm hướng hợp đồng dữ liệu gồm năm bước:

1. **Phân tách miền mô phỏng và miền trình diễn:** Tách toàn bộ trạng thái vật lý và luật tính điểm ra khỏi đối tượng hiển thị của Unity, áp dụng chu trình cập nhật một chiều ở nhịp thời gian cố định 60 Hz.
2. **Thiết kế hợp đồng giao diện trước khi ghép nối:** Khóa kích thước các cấu trúc trao đổi nhị phân C-ABI lúc biên dịch để kết nối C++ với C#, đồng thời thống nhất lược đồ JSON ba loại gói tin nhật ký và giao diện ý định hành động của nhân vật làm ranh giới làm việc giữa ba thành viên.
3. **Mô hình hóa kiến trúc bằng UML:** Sử dụng công cụ Visual Paradigm để thiết kế hệ thống biểu đồ triển khai, biểu đồ lớp, biểu đồ hoạt động, biểu đồ trạng thái và biểu đồ tuần tự phản ánh đúng kiến trúc hệ thống.
4. **Xây dựng và đóng gói đa nền tảng:** Biên dịch chung một nguồn mã mô phỏng C++20 cho Windows và Android (IL2CPP), kết hợp chuẩn hóa dữ liệu cấu hình trò chơi dưới dạng JSON nạp lúc chạy để đảm bảo tính ổn định trên thiết bị di động.
5. **Kiểm thử phân tầng và rà soát chéo liên phân hệ:** Kết hợp kiểm thử đơn vị C++, kiểm thử giải mã liên ngôn ngữ, kiểm thử tích hợp trên Unity và đối chiếu chéo mã nguồn với tài liệu nhánh Server, nhánh AI để nhận diện sớm các điểm lệch hợp đồng.

## 5. Sản phẩm của đồ án

Các sản phẩm bàn giao trong phạm vi trách nhiệm của tác giả gồm:

- Thư viện lõi mô phỏng bóng chuyền 2D viết bằng C++20 cùng tệp nhị phân biên dịch cho Windows (`x86_64`) và Android (`arm64-v8a`).
- Ứng dụng trò chơi *The Spike Cross Remastered* trên Unity 6 hoàn chỉnh 12 màn hình chức năng, hỗ trợ song ngữ Việt – Anh, đóng gói chạy độc lập trên máy tính Windows và tệp cài đặt APK cho Android.
- Hệ thống kiểm thử tự động bốn tầng cho lõi mô phỏng, cầu nối nhị phân và giao diện tiến trình người chơi.
- Dự án thiết kế Visual Paradigm kèm 10 biểu đồ kỹ thuật, báo cáo kiểm toán giao thức Client – Server, báo cáo đánh giá khả năng tích hợp AI và quyển báo cáo đồ án tốt nghiệp.

## 6. Bố cục của đồ án

Ngoài phần Mở đầu, Kết luận, Tài liệu tham khảo và Phụ lục, nội dung chính của báo cáo được tổ chức thành năm chương:

- **Chương 1 — Tổng quan đề tài:** Giới thiệu bối cảnh bài toán, phạm vi sản phẩm, hệ thống màn hình chức năng từ góc nhìn người chơi, khảo sát các giải pháp liên quan và trình bày kiến trúc tổng thể ba phân hệ.
- **Chương 2 — Cơ sở lý thuyết và công nghệ:** Trình bày cơ sở kiến trúc ECS, mô hình toán học quỹ đạo parabol và va chạm hộp biên AABB, cơ chế liên kết thư viện gốc C++ với Unity, cùng nền tảng truyền thông mạng và cơ sở dữ liệu tài liệu MongoDB.
- **Chương 3 — Phân tích yêu cầu hệ thống:** Xác lập thiết kế gameplay cốt lõi, yêu cầu chức năng và phi chức năng, đặc tả ca sử dụng, luồng điều hướng màn hình, yêu cầu thu thập – chống trùng nhật ký trên máy chủ và phân tích chi tiết các giao diện kết nối Game – Server – AI.
- **Chương 4 — Thiết kế và xây dựng hệ thống:** Trình bày các quyết định kiến trúc và thiết kế của lõi mô phỏng C++20, cơ học vật lý – luật chơi, hệ thống tiến trình nhân vật, giao diện – điều khiển – hiệu ứng trên Unity 6, cơ chế lưu trữ và cầu nối C-ABI, tổng hợp thiết kế Server và kiến trúc nạp mô hình AI động.
- **Chương 5 — Kiểm thử và đánh giá:** Trình bày phương pháp, kịch bản và kết quả kiểm thử của phần Game, khung kịch bản kiểm thử của phần Server, khung thực nghiệm phần AI và đánh giá tổng thể mức độ hoàn thành mục tiêu cùng hạn chế của hệ thống.

**Quy ước trình bày:** Trong báo cáo, từ *“nhóm”* chỉ ba sinh viên thực hiện đề tài; các hạng mục kỹ thuật được phân biệt rõ giữa ba trạng thái *đã triển khai*, *đang phát triển / nguyên mẫu* và *kiến trúc đề xuất*. Các nhãn `[MISSING: ...]` đánh dấu trung thực thông tin hành chính hoặc ô số liệu thực nghiệm chờ thành viên phụ trách nhánh tương ứng bổ sung trước khi nộp bản cuối.

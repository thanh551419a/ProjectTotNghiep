# TÓM TẮT NỘI DUNG ĐỒ ÁN

Đồ án **“Xây dựng game bóng chuyền 2D tích hợp bot AI học từ hành vi người chơi”** nghiên cứu thiết kế và phát triển trò chơi bóng chuyền đối kháng hai chiều đa nền tảng (*The Spike Cross Remastered* trên Windows và Android). Trọng tâm kỹ thuật của đồ án là tách biệt hoàn toàn lõi mô phỏng trận đấu tất định viết bằng C++20 khỏi tầng trình diễn đồ họa trên Unity 6, đồng thời thiết lập các hợp đồng trao đổi dữ liệu với phân hệ máy chủ thu thập nhật ký thao tác và phân hệ huấn luyện đối thủ tự động (Bot AI).

Ở phân hệ trò chơi, toàn bộ quy tắc động học nhân vật, quỹ đạo bóng parabol giải tích, phát hiện va chạm lưới mỏng bằng đoạn quét liên tục, cơ chế thể lực và luật bóng chuyền được xây dựng trong thư viện C++20 theo kiến trúc Thực thể – Thành phần – Hệ thống (ECS) vận hành ở nhịp thời gian cố định 60 Hz. Tầng trình diễn Unity 6 kết nối với lõi mô phỏng thông qua giao diện nhị phân C (C-ABI) có kích thước bản ghi cố định để điều khiển cảm ứng, hiển thị hoạt ảnh, máy quay, hiệu ứng nghe nhìn và quản lý 12 màn hình chức năng song ngữ Việt – Anh.

Ở ranh giới liên phân hệ, đồ án đối chiếu hợp đồng ba bản tin nhật ký JSON (`Start`, `Action`, `End`) giữa ứng dụng khách và dịch vụ máy chủ Java / MongoDB, đề xuất truyền tải qua HTTPS REST API cho môi trường di động, đồng thời thiết kế kiến trúc nạp động mô hình rừng ngẫu nhiên (Random Forest) vào hệ thống điều khiển đối thủ mà không làm thay đổi quy tắc mô phỏng. Phân hệ trò chơi đã vượt qua các bộ kiểm thử tự động đa tầng và đóng gói hoàn chỉnh trên máy tính cùng thiết bị Android; phần đồng bộ cổng gửi nhật ký trực tuyến, số liệu đo tải máy chủ và huấn luyện lại mô hình AI trên bộ thông số vật lý mới được xác định rõ cho giai đoạn hợp nhất nhóm.

**Từ khóa:** Kiến trúc ECS, mô phỏng tất định, giao diện nhị phân C-ABI, Unity, trò chơi bóng chuyền 2D, học bắt chước.

---

# PHÂN CÔNG CÔNG VIỆC

Đồ án do nhóm ba sinh viên Khoa Công nghệ Thông tin, Học viện Công nghệ Bưu chính Viễn thông thực hiện. Quyển báo cáo này trình bày kiến trúc tổng thể của đề tài, trong đó đi sâu phân tích, thiết kế, xây dựng và kiểm thử **Phân hệ Game cùng giao diện tích hợp liên phân hệ**, tổng hợp có kiểm chứng thiết kế của phân hệ Server và giữ nguyên khung đề mục chuyên sâu của phân hệ AI để hợp nhất báo cáo nhóm.

| Phân hệ | Phụ trách | Nội dung công việc chính | Phạm vi trong quyển báo cáo |
|---|---|---|---|
| **1. Phân hệ Game & Tích hợp biên hệ thống** | `[MISSING: họ tên & MSSV SV1]` | Thiết kế và xây dựng lõi mô phỏng C++20 ECS 60 Hz, thuật toán vật lý – va chạm – luật đấu, cầu nối nhị phân C-ABI, Bot quy tắc cơ sở; phát triển tầng trình diễn Unity 6 đa nền tảng (12 màn hình, tiến trình nhân vật, điều khiển, máy quay, âm thanh – hình ảnh); đóng gói Windows/Android, kiểm thử tự động và thiết kế giao diện tích hợp Server – AI. | Trình bày đầy đủ tại Mở đầu, Chương 1–5, Kết luận và Phụ lục A. |
| **2. Phân hệ Server thu thập nhật ký** | `[MISSING: họ tên & MSSV SV2]` | Thiết kế dịch vụ Java 17 tiếp nhận nhật ký thao tác trận đấu, mô hình dữ liệu và chỉ mục chống trùng trên MongoDB, cơ chế ghi dự phòng khi gián đoạn, API truy vấn dữ liệu cho hệ thống AI và triển khai trên máy chủ ảo Ubuntu. | Tổng hợp từ báo cáo kỹ thuật nhánh Server đã rà soát; giữ nhãn chờ bổ sung tại các ô số đo thực tế trên máy chủ. |
| **3. Phân hệ Huấn luyện Bot AI** | `[MISSING: họ tên & MSSV SV3]` | Thiết kế bộ đặc trưng trạng thái, xây dựng quy trình huấn luyện mô hình cây quyết định / rừng ngẫu nhiên kết hợp học bắt chước có chuyên gia hiệu chỉnh (DAgger), bộ lọc hành động an toàn và thực nghiệm đánh giá Bot. | Giữ nguyên cấu trúc đề mục phần AI (2.3, 3.3, 4.3, 5.3, Phụ lục C) để ghép nội dung; phân tích giao diện tích hợp với Game tại Mục 3.4.1 và 4.3.5. |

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
| PvE / PvP | Player vs Environment / Player vs Player | Chế độ vượt màn chiến dịch / Đấu trường đối kháng đặt cược |
| REST | Representational State Transfer | Kiểu kiến trúc dịch vụ web dựa trên tài nguyên |
| TCP / TLS | Transmission Control Protocol / Transport Layer Security | Giao thức điều khiển giao vận / Bảo mật tầng giao vận |
| UC / UML | Use Case / Unified Modeling Language | Ca sử dụng / Ngôn ngữ mô hình hóa thống nhất |
| URP | Universal Render Pipeline | Đường ống dựng hình đa nền tảng của Unity |
| VPS | Virtual Private Server | Máy chủ ảo riêng triển khai dịch vụ thu thập dữ liệu |

## 2. Danh mục các ký hiệu toán học và đơn vị mô phỏng

| Ký hiệu | Ý nghĩa | Quy ước trong hệ thống |
|---|---|---|
| $\Delta t$ | Chu kỳ thời gian cố định của một nhịp mô phỏng | $\Delta t = 1/60\text{ s} \approx 16,67\text{ ms}$ (60 Hz) |
| $s_{\text{px}}$ | Hệ số quy đổi chiều dài mô phỏng sang mét thực tế | $s_{\text{px}} = 80\text{ px/m}$ |
| $(a, b, c)$ | Độ mở và tham số đỉnh của quỹ đạo parabol $y(x) = a(x+b)^2 + c$ | Công thức (2.2), (2.3) tại Chương 2 |
| $v_x$ | Bước dịch chuyển ngang của bóng trong một nhịp mô phỏng | Đơn vị $\text{px/nhịp}$ |
| $y_{\min}, x_{\text{net}}$ | Tung độ mặt sàn thi đấu và hoành độ tâm lưới | $y_{\min} = 265,0\text{ px}$; $x_{\text{net}} = 1370,0\text{ px}$ |
| $x_{\text{land}}$ | Hoành độ điểm bóng chạm sàn giải tích | Công thức (2.4) tại Chương 2 |
| $J, T_{\text{up}}(J)$ | Chỉ số bật nhảy của cầu thủ và thời gian pha bay lên | Công thức (4.1) tại Chương 4 |

---

# MỞ ĐẦU

## 1. Lý do chọn đề tài

Trò chơi thể thao đối kháng hai chiều như bóng chuyền đòi hỏi sự kết hợp chặt chẽ giữa mô phỏng vật lý chính xác, phản hồi điều khiển nhạy trên màn hình cảm ứng và hành vi hợp lý của đối thủ máy. Cách tiếp cận phổ biến khi phát triển trò chơi nhỏ là gắn trực tiếp logic vật lý, xét va chạm và luật tính điểm vào các đối tượng hiển thị của công cụ đồ họa. Tuy nhiên, kiến trúc gắn chặt này bộc lộ ba hạn chế căn bản: kết quả va chạm dễ sai lệch khi tốc độ khung hình biến thiên giữa các thiết bị di động; trò chơi không thể chạy ở chế độ không giao diện (*headless*) để kiểm thử tự động tốc độ cao hoặc tái tạo dữ liệu huấn luyện học máy; và việc thay thế thuật toán điều khiển đối thủ dễ kéo theo sửa đổi dây chuyền lên mã nguồn gameplay.

Đối với bài toán xây dựng đối thủ tự động (Bot AI), phương pháp lập trình thuần quy tắc phản ứng ổn định nhưng dễ lặp lại khuôn mẫu đơn điệu, trong khi phương pháp học bắt chước từ hành vi người chơi bằng mô hình rừng ngẫu nhiên (*Random Forest*) kết hợp tập hợp dữ liệu lặp (*DAgger*) mang lại lối đánh tự nhiên hơn với chi phí suy luận rất nhỏ [1], [2]. Để khai thác hướng tiếp cận này trên thiết bị di động, hệ thống trò chơi bắt buộc phải có một lõi mô phỏng tất định nhằm tái tạo chính xác trạng thái pha bóng từ chuỗi thao tác gọn nhẹ thu thập qua mạng.

Xuất phát từ yêu cầu kỹ thuật trên, nhóm thực hiện đề tài **“Xây dựng game bóng chuyền 2D tích hợp bot AI học từ hành vi người chơi”** với sản phẩm *The Spike Cross Remastered*, lấy kiến trúc tách rời lõi mô phỏng C++20 khỏi tầng trình diễn Unity 6 làm nền tảng trung tâm.

## 2. Mục tiêu của đồ án

### 2.1. Mục tiêu tổng quát và các mục tiêu cụ thể

Đồ án hướng tới xây dựng hoàn chỉnh trò chơi bóng chuyền 2D đa nền tảng dựa trên lõi mô phỏng C++20 tất định độc lập đồ họa, đồng thời thiết lập giao thức thu thập dữ liệu và cổng tích hợp mô hình học máy giữa ba phân hệ. Bốn mục tiêu cụ thể gồm:

- **Mục tiêu 1 (MT1):** Thiết kế và xây dựng thư viện lõi mô phỏng bóng chuyền 2D tất định bằng C++20 theo kiến trúc ECS ở nhịp cố định 60 Hz, giải quyết đầy đủ động học cầu thủ, quỹ đạo bóng giải tích, va chạm lưới mỏng, luật thi đấu và khả năng tái diễn không giao diện.
- **Mục tiêu 2 (MT2):** Xây dựng cầu nối nhị phân C-ABI không phát sinh rác bộ nhớ và tầng trình diễn tương tác trên Unity 6 hỗ trợ song ngữ Việt – Anh, đóng gói hoàn chỉnh cho Windows và Android.
- **Mục tiêu 3 (MT3):** Đối chiếu hợp đồng nhật ký trận đấu ba bản tin JSON (`Start`, `Action`, `End`) giữa ứng dụng khách và dịch vụ máy chủ, từ đó xác lập giao thức truyền thông phù hợp cho bản phát hành di động.
- **Mục tiêu 4 (MT4):** Đánh giá tính tương thích dữ liệu vật lý và thiết kế kiến trúc nạp động mô hình Random Forest vào hệ thống điều khiển đối thủ của lõi C++20 mà không làm thay đổi logic mô phỏng.

### 2.2. Liên kết truy vết mục tiêu sang thiết kế và kiểm thử

Bốn mục tiêu `MT1`–`MT4` được cụ thể hóa thành hệ thống yêu cầu tại Chương 3, hiện thực hóa bằng các quyết định kiến trúc – thuật toán tại Chương 4 và đối chiếu nghiệm thu định lượng tại Chương 5 (Bảng 5.1 và Bảng 5.4).

## 3. Đối tượng và phạm vi thực hiện

**Đối tượng nghiên cứu** là kiến trúc mô phỏng trò chơi thời gian thực tách biệt khỏi bộ dựng hình, các thuật toán cơ học – va chạm bóng chuyền hai chiều và các hợp đồng dữ liệu phục vụ tái tạo trạng thái huấn luyện Bot học bắt chước.

**Phạm vi thực hiện** tại thời điểm hoàn thành báo cáo được phân định rõ theo ba mức độ:
- **Đã triển khai hoàn chỉnh:** Thư viện mô phỏng C++20 ECS, cầu nối C-ABI, Bot quy tắc cơ sở, toàn bộ 12 màn hình chức năng trên Unity 6, cơ chế lưu trữ cục bộ an toàn, gói thực thi Windows/Android và hệ thống kiểm thử tự động.
- **Đã có nguyên mẫu chờ đồng bộ hợp nhất:** Khung gửi nhật ký bất đồng bộ phía Unity, dịch vụ máy chủ Java / MongoDB (chờ bổ sung số đo thực tế trên VPS) và mô hình Random Forest của nhánh AI (chờ huấn luyện lại trên bộ thông số vật lý mới).
- **Ngoài phạm vi đề tài:** Ghép trận đối kháng trực tuyến nhiều người chơi qua Internet, điều khiển đội hình 3 đấu 3 đồng thời trên sân (hiện vận hành thể thức 1 đấu 1 trên cấu trúc 6 khe dự phòng) và huấn luyện mô hình trực tiếp trên điện thoại.

## 4. Phương pháp thực hiện

Đồ án áp dụng phương pháp phát triển phần mềm hướng hợp đồng dữ liệu: (1) cô lập toàn bộ trạng thái vật lý và luật thi đấu vào thư viện C++20 không phụ thuộc công cụ dựng hình; (2) khóa cứng giao diện nhị phân C-ABI ở thời điểm biên dịch và thống nhất lược đồ JSON làm biên giao tiếp giữa ba thành viên; (3) mô hình hóa kiến trúc bằng bộ biểu đồ UML trên Visual Paradigm; và (4) kiểm chứng phân tầng từ đơn vị C++, giải mã liên ngôn ngữ đến tích hợp đóng gói trên Windows và Android.

## 5. Sản phẩm của đồ án

Sản phẩm bàn giao trong phạm vi phụ trách của tác giả gồm: thư viện lõi mô phỏng C++20 biên dịch cho Windows (`x86_64`) và Android (`arm64-v8a`); ứng dụng *The Spike Cross Remastered* trên Unity 6 đóng gói chạy độc lập trên máy tính và tệp APK Android; bộ kiểm thử tự động bốn tầng; dự án biểu đồ kỹ thuật Visual Paradigm và quyển báo cáo đồ án tốt nghiệp.

## 6. Bố cục của đồ án

Ngoài phần Mở đầu, Kết luận, Tài liệu tham khảo và Phụ lục, báo cáo gồm năm chương: **Chương 1** giới thiệu tổng quan bài toán, sản phẩm và kiến trúc ba phân hệ; **Chương 2** trình bày cơ sở lý thuyết ECS, mô hình toán học vật lý – va chạm, liên kết C-ABI và nền tảng máy chủ; **Chương 3** phân tích yêu cầu hệ thống và các hợp đồng kết nối `Game – Server – AI`; **Chương 4** trình bày trọng tâm thiết kế kiến trúc, thuật toán lõi mô phỏng C++20, tầng trình diễn Unity 6, cầu nối C-ABI, dịch vụ Server và cổng nạp mô hình AI; **Chương 5** trình bày kết quả kiểm thử và đánh giá mức độ hoàn thành mục tiêu. Các nhãn `[MISSING: ...]` đánh dấu trung thực thông tin hành chính hoặc ô số liệu chờ thành viên nhánh tương ứng bổ sung khi hợp nhất.

# ĐỒ ÁN TỐT NGHIỆP ĐẠI HỌC

**HỌC VIỆN CÔNG NGHỆ BƯU CHÍNH VIỄN THÔNG**  
**KHOA CÔNG NGHỆ THÔNG TIN 1**

---

**ĐỀ TÀI:**  
**NGHIÊN CỨU VÀ XÂY DỰNG THƯ VIỆN MÔ PHỎNG GAMEPLAY CHO GAME BÓNG CHUYỀN TRÊN NỀN TẢNG UNITY**

*(Tên tiếng Anh đối ứng nếu Khoa yêu cầu trang phụ bìa tiếng Anh: Research and Development of a Gameplay Simulation Library for a Volleyball Game on the Unity Platform)*

- **Giảng viên hướng dẫn:** TS. Đặng Ngọc Hùng (*Dr. Hung N. Dang*)
- **Sinh viên thực hiện:**
  - Cao Minh Thành — MSSV: `B22DCCN789` — Lớp: `[MISSING: mã lớp chính thức của Cao Minh Thành từ cổng đào tạo PTIT]`
  - Chu Quang Vũ — MSSV: `B22DCCN911` — Lớp: `[MISSING: mã lớp chính thức của Chu Quang Vũ từ cổng đào tạo PTIT]`
  - Lại Duy Đông — MSSV: `B22DCCN216` — Lớp: `[MISSING: mã lớp chính thức của Lại Duy Đông từ cổng đào tạo PTIT]`
- **Khóa:** D22 · **Hệ:** Đại học chính quy · **Ngành:** Công nghệ thông tin
- **Địa điểm và năm:** HÀ NỘI – 2026

*(Ghi chú thể thức: Bản khung xương học thuật này được trình bày dựa trên hồ sơ cộng đồng cho Học viện Công nghệ Bưu chính Viễn thông tại `.thesis/profile.md`, không phải quy định chính thức của Học viện; mọi quy định riêng của Khoa Công nghệ Thông tin 1 hoặc giảng viên hướng dẫn sẽ ghi đè hồ sơ này.)*

---

# NHẬN XÉT CỦA GIẢNG VIÊN HƯỚNG DẪN

Điểm: ………………… (Bằng chữ: ………………………………………………)

Hà Nội, ngày …… tháng …… năm 2026  
**GIẢNG VIÊN HƯỚNG DẪN**  
*(Ký và ghi rõ họ tên)*

---

# NHẬN XÉT CỦA GIẢNG VIÊN PHẢN BIỆN

Điểm: ………………… (Bằng chữ: ………………………………………………)

Hà Nội, ngày …… tháng …… năm 2026  
**GIẢNG VIÊN PHẢN BIỆN**  
*(Ký và ghi rõ họ tên)*

---

# BẢN CAM ĐOAN

Nhóm chúng em xin cam đoan đồ án tốt nghiệp **“Nghiên cứu và xây dựng thư viện mô phỏng gameplay cho game bóng chuyền trên nền tảng Unity”** là kết quả nghiên cứu, thiết kế và triển khai thực tế của nhóm dưới sự hướng dẫn của giảng viên hướng dẫn TS. Đặng Ngọc Hùng.

Toàn bộ mã nguồn, kiến trúc hệ thống, biểu đồ kỹ thuật và kết quả kiểm chứng trình bày trong báo cáo được tổng hợp trung thực từ kho mã và nhật ký thí nghiệm của nhóm. Hạng mục nào chưa thực hiện hoặc chưa có biên bản đo đạc được ghi rõ trạng thái thực tế, không trình bày như kết quả đã hoàn thành. Các tài liệu, thuật toán và công nghệ của tác giả khác đều được trích dẫn nguồn. Việc sử dụng công cụ trí tuệ nhân tạo được khai báo đầy đủ tại mục *“Khai báo sử dụng công cụ trí tuệ nhân tạo”* ngay sau Bản cam đoan. Nhóm chịu trách nhiệm về tính chính xác của toàn bộ nội dung đồ án.

Nếu có bất kỳ vi phạm nào về tính trung thực học thuật, nhóm chúng em xin chịu trách nhiệm và chấp nhận các hình thức xử lý theo quy định của Học viện.

Hà Nội, ngày …… tháng …… năm 2026  
**NHÓM SINH VIÊN THỰC HIỆN**  
*(Ký và ghi rõ họ tên)*

---

# KHAI BÁO SỬ DỤNG CÔNG CỤ TRÍ TUỆ NHÂN TẠO

Nhóm thực hiện khai báo minh bạch các công cụ trí tuệ nhân tạo (AI) đã sử dụng trong quá trình phát triển mã nguồn, chạy kiểm thử và biên tập báo cáo. Bảng Khai báo AI dưới đây liệt kê công cụ, phạm vi sử dụng và phương thức kiểm chứng lại của nhóm; nhật ký chi tiết theo từng phiên làm việc được lưu tại `docs/ai-log.md` (kho mã phần Game) và `WORKLOG.md` (kho mã phần AI).

*Bảng 0.1. Khai báo phạm vi sử dụng công cụ trí tuệ nhân tạo và quy trình kiểm chứng của nhóm*

| Công cụ (nhà cung cấp, mô hình) | Mục đích sử dụng cụ thể | Phần liên quan trong đồ án | Phương thức nhóm kiểm tra và xác nhận lại |
|---|---|---|---|
| Claude, mô hình Claude Opus 4.5 / 5.5 (Anthropic) | Hỗ trợ viết script huấn luyện, đánh giá và sinh người chơi giả lập; chạy công cụ tự chơi `MatchRunner` và chụp minh họa tốc độ lập lịch; vẽ sơ đồ phần AI trên Visual Paradigm; biên tập văn bản phần AI và hỗ trợ định dạng khi ghép quyển `C6` | Mục `2.3`, `3.3`, `4.3`, `5.3`, `Phụ lục C`; các hình chụp và sơ đồ phần AI | Lại Duy Đông đọc rà lại toàn bộ, đối chiếu từng con số với `reports/experiments.md`, thư mục `models` và chạy bộ kiểm thử `pytest` (`163` bài kiểm thử) của kho mã AI |
| OpenAI Codex (tác tử lập trình) | Hỗ trợ sửa lỗi tầng trình diễn, viết mã `BotProfile`, chạy bộ kiểm thử tự động phần Game ngày `06/12/2026` và soạn thảo bản nháp kỹ thuật đầu tiên của phần Game (`10/12/2026`) | Mã nguồn C++/Unity, `BotProfile`; bản thảo kỹ thuật sơ bộ phần Game và `Phụ lục A` | Cao Minh Thành đối chiếu trực tiếp với mã nguồn C++20/C#, tệp báo cáo kiểm thử và kiểm tra hồi quy log trùng từng byte trên cùng hạt giống |
| Google Antigravity (môi trường lập trình có tác tử) | Kiểm toán hợp đồng liên phân hệ, xuất sơ đồ Visual Paradigm phần Game, chụp ảnh màn hình runtime trên Unity Editor (`13/12/2026`), lập kế hoạch `docs/plan.md`, `docs/decisions.md` và biên soạn bản báo cáo khung xương học thuật này (`16/12/2026`) | Mở đầu, Chương `1`–`5`, Kết luận, `Phụ lục A`–`C`, `evidence/claims.csv`, `docs/plan.md` | `[MISSING: cả 3 thành viên tự ghi nội dung đã đọc, đối chiếu và chỉnh sửa sau khi hợp nhất bản khung xương với bản C6]` |

**Phép thử và phép đo do công cụ thực thi.** Đợt chạy bộ kiểm thử tự động phần Game ngày `06/12/2026` (`Bảng 5.1`), lượt tự học minh họa, lượt đo `MatchRunner` `20` trận và phép thử chạy ở `TICK_RATE = 60` và `1.000` được tác tử kích hoạt trên máy tính của nhóm và lưu nhật ký thô trong kho dự án. Các phép thử nhóm tự chạy lại khi nghiệm thu cuối cùng cần được cập nhật rõ tại đầu Chương 5 trước khi nộp.

**Phần không sử dụng công cụ AI.** Toàn bộ hình vẽ nhân vật, mặt sân và bối cảnh trong trò chơi do nhóm tự vẽ; dữ liệu trận đấu người chơi thật do thành viên và người thử nghiệm trực tiếp chơi; quyết định kiến trúc tách thư viện mô phỏng C++20, lựa chọn mô hình `core v2` cùng mã nguồn và thiết kế gốc của phân hệ Server do các thành viên trực tiếp thực hiện.

**Cam kết trách nhiệm.** Công cụ AI không phải tác giả của đồ án. Nhóm sinh viên đã đọc, kiểm tra chéo với mã nguồn và dữ liệu gốc, đồng thời chịu hoàn toàn trách nhiệm học thuật về mọi nội dung, số liệu và trích dẫn trong báo cáo.

---

# LỜI CẢM ƠN

Trước hết, nhóm chúng em xin gửi lời cảm ơn chân thành tới thầy TS. Đặng Ngọc Hùng, giảng viên hướng dẫn, đã trực tiếp định hướng và đồng hành cùng nhóm trong suốt quá trình thực hiện đồ án tốt nghiệp. Những góp ý cụ thể của thầy qua từng giai đoạn đã giúp nhóm xác định đúng trọng tâm nghiên cứu của thư viện mô phỏng độc lập, chuẩn hóa hợp đồng dữ liệu giữa các phân hệ và giữ tính trung thực khoa học trong từng nhận định của quyển báo cáo.

Chúng em xin trân trọng cảm ơn quý thầy cô Khoa Công nghệ Thông tin 1, Học viện Công nghệ Bưu chính Viễn thông đã tận tình giảng dạy và trang bị cho chúng em nền tảng kiến thức cốt lõi về lập trình hệ thống, cấu trúc dữ liệu, cơ sở dữ liệu, mạng máy tính và học máy. Đây là cơ sở thiết yếu để nhóm xây dựng một hệ thống kết hợp giữa thư viện mô phỏng C++20, nền tảng Unity đa thiết bị, dịch vụ thu thập dữ liệu trên máy chủ và quy trình huấn luyện Bot AI.

Đồ án là kết quả phối hợp của ba thành viên phụ trách ba mảng kỹ thuật gắn kết quanh thư viện mô phỏng trung tâm. Nhóm cũng xin gửi lời cảm ơn tới gia đình và bạn bè đã luôn động viên, tạo điều kiện thuận lợi để các thành viên hoàn thành công việc. Do giới hạn về thời gian và kinh nghiệm thực tế, báo cáo không tránh khỏi những thiếu sót; nhóm chúng em kính mong nhận được ý kiến đóng góp của quý thầy cô trong Hội đồng chấm đồ án.

Hà Nội, ngày …… tháng …… năm 2026  
**NHÓM SINH VIÊN THỰC HIỆN**  
*(Ký và ghi rõ họ tên)*

---

# TÓM TẮT NỘI DUNG ĐỒ ÁN

Đồ án **“Nghiên cứu và xây dựng thư viện mô phỏng gameplay cho game bóng chuyền trên nền tảng Unity”** tập trung nghiên cứu, thiết kế và hiện thực hóa một thư viện mô phỏng gameplay (`Simulation Runtime`) viết bằng C++20 hoàn toàn độc lập với tầng trình diễn của game engine. Thư viện được biên dịch thành mã gốc để Unity 6 liên kết trực tiếp qua giao diện nhị phân C (`C-ABI`), đồng thời đóng vai trò nền tảng tính toán chung cho kiểm thử tự động không giao diện (*headless*), thu thập – tái diễn nhật ký trận đấu và huấn luyện đối thủ tự động (Bot AI).

Ở phân hệ thư viện mô phỏng và trò chơi, toàn bộ động học nhảy hai pha, quỹ đạo bóng parabol giải tích, phát hiện va chạm lưới mỏng bằng đoạn quét liên tục, cơ chế thể lực – trượt cứu bóng và luật bóng chuyền được tổ chức theo kiến trúc Thực thể – Thành phần – Hệ thống (`ECS`) tập thưa với bước thời gian mô phỏng cố định `FIXED_DT = 1/60 s`, tách biệt khỏi tần số lập lịch `TICK_RATE` và tốc độ khung hình `FPS`. Tầng trình diễn Unity 6 gồm `12` cảnh song ngữ Việt – Anh giao tiếp với lõi C++20 qua bản ghi phẳng `36 B / 156 B / 4.772 B` không phát sinh thu gom rác mỗi nhịp, đóng gói cùng thư viện gốc `libSpikeCrossCore.so` thành một tệp `.apk` Android duy nhất (`63,79 MiB`) và bản thực thi Windows. Các bộ kiểm thử tự động ngày `06/12/2026` đạt `0` ca thất bại; tốc độ dựng hình trên Unity Editor đạt `60,05 FPS` trên `180` khung đo (`[MISSING: bổ sung số đo FPS trên điện thoại Android vật lý sau khi đo thực tế]`).

Hai phân hệ Server và AI khai thác trực tiếp tính tất định và khả năng chạy không giao diện của thư viện mô phỏng. Phân hệ Server (Java 17, MongoDB) tiếp nhận, chống trùng theo `(match_id, frame)`, lưu dự phòng và cung cấp API truy xuất chuỗi bản tin thao tác gọn nhẹ (`Start`, `Action`, `End`), định hướng đồng bộ qua `HTTPS REST API` (`[MISSING: cập nhật kết quả chạy thực tế bộ kịch bản T01–T18 và lần chạy tích hợp đầu-cuối qua ServerGame HTTPS]`). Phân hệ AI sử dụng công cụ `MatchRunner` chạy trực tiếp lõi C++20 ở tốc độ khoảng `49.600` nhịp/giây trên một tiến trình để kết hợp học bắt chước bằng rừng ngẫu nhiên (`Random Forest`) với thuật toán `DAgger` và mặt nạ an toàn vật lý: trên dữ liệu người chơi thật giai đoạn đầu, mô hình hành động đạt `Macro-F1 = 0,352` trên `12` trận (mốc đa số `0,127`) và `0,141` khi chấm theo chính sách trong trận trên `30` trận; sau khi huấn luyện lại trên thư viện C++20 mới, mô hình `core v2` thắng Bot quy tắc `600 – 4` điểm qua `40` trận, mở rộng thành ba mức độ khó `Easy / Medium / Hard` và mô hình xếp mức năng lực đạt `Macro-F1 = 0,851` trên `300` người chơi giả lập.

**Từ khóa:** Simulation Runtime, kiến trúc ECS, giao diện nhị phân C-ABI, học bắt chước.

*(Lưu ý khi xuất bản song ngữ: Bản dịch Abstract tiếng Anh chỉ được dịch đối ứng trực tiếp từ Tóm tắt tiếng Việt này sau khi nhóm đã điền xong các số đo còn thiếu và tự kiểm tra lại từng mệnh đề.)*

---

# PHÂN CÔNG CÔNG VIỆC

Đồ án do nhóm ba sinh viên Khoa Công nghệ Thông tin 1, Học viện Công nghệ Bưu chính Viễn thông thực hiện. Bảng 0.2 quy định ranh giới hiện vật kỹ thuật và các mục báo cáo do từng thành viên trực tiếp chịu trách nhiệm ký xác nhận trong `docs/sign-off.md`; các phần Mở đầu, Chương 1, hợp đồng liên phân hệ (`3.4`, `4.4`, `5.4`) và Kết luận thuộc trách nhiệm rà soát chung của cả nhóm.

*Bảng 0.2. Phân công nhiệm vụ kỹ thuật và phạm vi biên soạn báo cáo của nhóm sinh viên*

| Thành viên thực hiện | Phân hệ kỹ thuật phụ trách | Nội dung công việc chính | Phạm vi mục trong báo cáo |
|---|---|---|---|
| **Cao Minh Thành** (`B22DCCN789`) | Thư viện mô phỏng C++20 (`Simulation Runtime`), Game, Unity 6 và tích hợp biên Client | Nghiên cứu tách lõi C++20 ECS khỏi tầng dựng hình; thiết kế thuật toán vật lý – va chạm – luật đấu, hợp đồng `C-ABI`, Bot quy tắc cơ sở; xây dựng `12` cảnh Unity 6, bộ gửi nhật ký kép phía Client, đóng gói Windows/Android APK và kiểm thử tự động | Mục `2.1`, `3.1`, `4.1`, `5.1` và `Phụ lục A`; đồng tác giả Mở đầu, Chương `1`, `3.4`, `4.4`, `5.4`, Kết luận |
| **Chu Quang Vũ** (`B22DCCN911`) | Phân hệ Server, cơ sở dữ liệu và thu thập nhật ký trận đấu | Thiết kế dịch vụ tiếp nhận nhật ký thao tác `Start / Action / End`, mô hình lưu trữ và chỉ mục chống trùng trên MongoDB, cơ chế ghi dự phòng `SpoolWriter`, API truy xuất cho AI, triển khai VPS Ubuntu và thực thi kiểm thử `T01`–`T18` | Mục `2.2`, `3.2`, `4.2`, `5.2` và `Phụ lục B`; đồng tác giả các mục tích hợp chung |
| **Lại Duy Đông** (`B22DCCN216`) | Phân hệ AI, tập dữ liệu, huấn luyện và đánh giá mô hình | Xây dựng lược đồ dữ liệu và pipeline tiền xử lý; huấn luyện `Random Forest` học từ người chơi và vòng tự học `DAgger` trên `MatchRunner` không đầu; thiết kế Bot lai, xuất tệp `.bin` có `Golden Test`, xây dựng 3 mức độ khó và mô hình đánh giá năng lực | Mục `2.3`, `3.3`, `4.3`, `5.3` và `Phụ lục C`; đồng tác giả các mục tích hợp chung |

---

# DANH MỤC KÍ HIỆU VÀ CHỮ VIẾT TẮT

## 1. Danh mục các từ viết tắt

*Bảng 0.3. Danh mục các chữ viết tắt sử dụng trong báo cáo*

| Viết tắt | Thuật ngữ tiếng Anh | Nghĩa tiếng Việt |
|---|---|---|
| `AABB` | Axis-Aligned Bounding Box | Hộp giới hạn va chạm song song trục tọa độ |
| `ACK` | Acknowledgement | Bản tin xác nhận đã tiếp nhận dữ liệu |
| `AI` | Artificial Intelligence | Trí tuệ nhân tạo |
| `API` | Application Programming Interface | Giao diện lập trình ứng dụng |
| `APK` | Android Package Kit | Gói cài đặt ứng dụng trên hệ điều hành Android |
| `BC` | Behavior Cloning | Học nhân bản hành vi (học bắt chước có giám sát) |
| `C-ABI` | C Application Binary Interface | Giao diện nhị phân ứng dụng chuẩn ngôn ngữ C |
| `DAgger` | Dataset Aggregation | Thuật toán tập hợp dữ liệu lặp có chuyên gia hiệu chỉnh |
| `DLL` | Dynamic-Link Library | Thư viện liên kết động trên hệ điều hành Windows |
| `ECS` | Entity–Component–System | Kiến trúc Thực thể – Thành phần – Hệ thống |
| `FPS` | Frames Per Second | Số khung hình hiển thị mỗi giây của tầng trình diễn |
| `FR / NFR` | Functional / Non-Functional Requirement | Yêu cầu chức năng / Yêu cầu phi chức năng |
| `GC` | Garbage Collection | Cơ chế thu gom bộ nhớ tự động của môi trường C# |
| `HTTPS` | Hypertext Transfer Protocol Secure | Giao thức truyền siêu văn bản bảo mật qua `TLS` |
| `IL2CPP` | Intermediate Language To C++ | Trình biên dịch mã trung gian C# sang C++ gốc của Unity |
| `JSON` | JavaScript Object Notation | Định dạng trao đổi dữ liệu văn bản có cấu trúc |
| `P/Invoke` | Platform Invocation Services | Cơ chế gọi hàm mã gốc từ môi trường quản lý C# |
| `PvE / PvP` | Player vs Environment / Player vs Player | Chế độ vượt màn chiến dịch / Chế độ đấu trường đối kháng |
| `REST` | Representational State Transfer | Kiểu kiến trúc giao diện dịch vụ web dựa trên tài nguyên |
| `TCP / TLS` | Transmission Control Protocol / Transport Layer Security | Giao thức điều khiển giao vận / Bảo mật tầng giao vận |
| `URP` | Universal Render Pipeline | Đường ống dựng hình đa nền tảng của Unity |
| `VPS` | Virtual Private Server | Máy chủ ảo riêng triển khai dịch vụ thu thập nhật ký |

## 2. Danh mục các ký hiệu toán học và đại lượng mô phỏng

*Bảng 0.4. Danh mục ký hiệu toán học và thông số chuẩn của thư viện mô phỏng*

| Ký hiệu | Ý nghĩa kỹ thuật | Giá trị / Quy ước trong hệ thống |
|---|---|---|
| $\Delta t$ (`FIXED_DT`) | Bước thời gian cố định của thuật toán mô phỏng | $\Delta t = 1/60\text{ s} \approx 16,67\text{ ms}$ thời gian mô phỏng |
| `TICK_RATE` | Số lần thực thi vòng lặp mô phỏng trong `1 s` thời gian thực | `60 Hz` khi chơi thời gian thực; tăng tốc tự do ở chế độ `Headless` |
| $s_{\text{px}}$ | Hệ số quy đổi đơn vị độ dài mô phỏng sang mét thực tế | $s_{\text{px}} = 80\text{ px/m}$ |
| $y_{\min}, x_{\text{net}}$ | Tung độ mặt sàn thi đấu và hoành độ tâm lưới | $y_{\min} = 265,0\text{ px}$; $x_{\text{net}} = 1370,0\text{ px}$ |
| $(a, b, c), v_x$ | Tham số quỹ đạo parabol $y(x) = a(x+b)^2 + c$ và bước tiến ngang | $a < 0$; $v_x$ tính bằng $\text{px/nhịp}$ |
| $x_{\text{land}}$ | Hoành độ điểm bóng chạm sàn dự kiến giải tích | Tính đóng trong $O(1)$ từ nghiệm giao cắt $y(x) = y_{\min}$ |
| $J, T_{\text{up}}(J)$ | Chỉ số bật nhảy của cầu thủ và thời gian pha bay lên | $J_{\text{base}} = 170 \Rightarrow T_{\text{up}} = 0,45\text{ s}$; $T_{\text{hang}} = 0,10\text{ s}$ |
| $r_S, P_{\text{shank}}(r_S)$ | Tỷ lệ thể lực còn lại và xác suất vỡ thể lực đỡ văng bóng | Kích hoạt khi $r_S < 0,65$ (`65%`) |

---

# MỞ ĐẦU

## 1. Lý do chọn đề tài

Trong phát triển trò chơi thể thao thời gian thực trên nền tảng Unity như bóng chuyền hai chiều, cách tiếp cận phổ biến là đặt trực tiếp logic chuyển động, xét va chạm và luật tính điểm vào các lớp kịch bản gắn với đối tượng cảnh (`MonoBehaviour`) hoặc bộ giải vật lý đa năng của engine. Mặc dù thuận tiện ở giai đoạn tạo mẫu nhanh, kiến trúc gắn chặt gameplay vào tầng dựng hình bộc lộ ba rào cản kỹ thuật rõ rệt khi mở rộng quy mô hệ thống: (1) kết quả va chạm và quỹ đạo dễ nhạy cảm với biến thiên tốc độ khung hình (`FPS`) giữa các thiết bị di động, đồng thời chịu chi phí thu gom rác bộ nhớ (`GC`) của môi trường quản lý; (2) logic trận đấu không thể tách riêng để chạy ở chế độ không giao diện (*headless*) với tốc độ gấp hàng trăm lần thời gian thực nhằm kiểm thử tự động, tái diễn nhật ký trận đấu hoặc sinh dữ liệu huấn luyện trí tuệ nhân tạo (`AI`); và (3) mọi thay đổi về bộ điều khiển đối thủ hay nguồn phát lại dữ liệu đều có nguy cơ can thiệp trực tiếp vào trạng thái vật lý của trò chơi.

Bài toán trên đòi hỏi một hướng tiếp cận kiến trúc khác: tách toàn bộ quy tắc vật lý, cơ học nhân vật và luật bóng chuyền thành một **thư viện mô phỏng gameplay độc lập (`Simulation Runtime`)** viết bằng C++, chỉ giao tiếp với Unity qua hợp đồng nhị phân chặt chẽ. Khi thư viện mô phỏng giữ vai trò nguồn trạng thái có thẩm quyền duy nhất (*authoritative state*), cùng một mã nguồn C++ có thể vừa điều khiển trò chơi trên Windows và Android trong một gói `.apk` duy nhất, vừa biên dịch thành công cụ dòng lệnh không giao diện để tái tạo trận đấu từ nhật ký thao tác gọn nhẹ thu thập qua máy chủ và huấn luyện các mô hình học bắt chước (`Behavior Cloning`, `Random Forest`) kết hợp thuật toán `DAgger` [1], [2].

Xuất phát từ định hướng đó, nhóm thực hiện đề tài **“Nghiên cứu và xây dựng thư viện mô phỏng gameplay cho game bóng chuyền trên nền tảng Unity”**, lấy thư viện mô phỏng C++20 `SpikeCrossCore` (`core-os-lib`) làm hạt nhân kiến trúc kết nối ứng dụng Unity 6, hệ thống máy chủ thu thập dữ liệu trận đấu và hệ thống huấn luyện Bot AI.

## 2. Mục tiêu và câu hỏi nghiên cứu

### 2.1. Mục tiêu tổng quát và các mục tiêu cụ thể

Mục tiêu tổng quát của đồ án là nghiên cứu, thiết kế và xây dựng một thư viện mô phỏng gameplay bóng chuyền độc lập bằng C++20 có tính tất định, tích hợp trực tiếp vào Unity 6 để đóng gói sản phẩm đa nền tảng, đồng thời chứng minh khả năng tái sử dụng thư viện này làm nền tảng thu thập – tái diễn dữ liệu trận đấu qua Server và phát triển Bot AI đa mức độ. Bốn mục tiêu cụ thể được giữ thống nhất theo mã `MT1`–`MT4`:

- **`MT1` — Nghiên cứu và xây dựng thư viện mô phỏng gameplay độc lập, tích hợp với Unity và đóng gói sản phẩm:** Xây dựng thư viện C++20 theo kiến trúc `ECS` tập thưa với bước thời gian thuật toán cố định `FIXED_DT = 1/60 s`, độc lập với tần số lập lịch `TICK_RATE` và tầng đồ họa; kết nối với ứng dụng Unity 6 (`12` cảnh song ngữ Việt – Anh) qua giao diện `C-ABI` kích thước cố định (`36 B / 156 B / 4.772 B`) không sinh rác bộ nhớ mỗi nhịp; triển khai và đóng gói trên Windows (`x86_64`) cùng một tệp `.apk` duy nhất trên Android (`arm64-v8a`), hướng tới mục tiêu thiết kế `60 FPS`.
- **`MT2` — Xây dựng hệ thống thu thập, lưu trữ, quản lý và cung cấp dữ liệu gameplay:** Xây dựng dịch vụ máy chủ tiếp nhận ba loại bản tin thao tác trận đấu (`Start`, `Action`, `End`), kiểm tra toàn vẹn thứ tự khung hình, chống trùng lặp theo khóa `(match_id, frame)` trên MongoDB, tự phục hồi dữ liệu qua tệp dự phòng khi cơ sở dữ liệu gián đoạn, xử lý đồng thời ở mốc kiểm thử tham chiếu nội bộ `20` kết nối và cung cấp `REST API` chỉ đọc có xác thực cho phân hệ AI.
- **`MT3` — Nghiên cứu và phát triển bot AI khai thác dữ liệu và môi trường mô phỏng:** Khai thác dữ liệu trận đấu và công cụ mô phỏng không giao diện `MatchRunner` để nghiên cứu học bắt chước hành vi người chơi bằng `Random Forest` (so sánh với đối chứng dự đoán lớp đa số bằng `Macro-F1`), kết hợp chuyên gia quy tắc theo `DAgger` và mặt nạ an toàn vật lý khi chuyển lên lõi mô phỏng mới, xây dựng ba mức độ khó `Easy / Medium / Hard` và mô hình đánh giá năng lực người chơi.
- **`MT4` — Tích hợp, kiểm chứng và đánh giá hệ thống tổng thể:** Kiểm chứng hợp đồng dữ liệu và khả năng tái diễn tất định giữa các phân hệ theo luồng mục tiêu `Unity → HTTPS API → Server → MongoDB → API truy xuất → Headless Replay → Dataset → AI Training → Model → Simulation Runtime`, đối chiếu suy luận Python – C++ qua `20` mẫu `Golden Test` (sai số không quá $10^{-5}$) và đánh giá tổng thể các giới hạn của hệ thống.

### 2.2. Câu hỏi nghiên cứu và liên kết truy vết

Để định hướng phương pháp thiết kế và thực nghiệm, đồ án đặt ra bốn câu hỏi nghiên cứu tương ứng trực tiếp với `MT1`–`MT4`:

1. **`CHNC1` (Tách biệt Runtime và giao tiếp nhị phân):** Kiến trúc dữ liệu và giao diện nhị phân `C-ABI` cần được tổ chức như thế nào để tách hoàn toàn mô phỏng gameplay C++20 khỏi Unity mà vẫn đảm bảo `0 B` cấp phát `GC` mỗi nhịp và đóng gói gọn trong một tệp `.apk` duy nhất?
2. **`CHNC2` (Tính tất định và bất biến bước thời gian):** Việc tách bước thời gian mô phỏng cố định `FIXED_DT = 1/60 s` khỏi tần số lập lịch `TICK_RATE` bảo đảm tính bất biến của quỹ đạo, thời gian hồi chiêu và kết quả trận đấu như thế nào khi tăng tốc thực thi ở chế độ `Headless`?
3. **`CHNC3` (Hiệu quả nhật ký thao tác và tái diễn không đầu):** Phương pháp chỉ thu thập bản tin thao tác (`Start`, `Action`, `End`) rồi tái diễn trên thư viện C++20 giảm chi phí truyền tải – lưu trữ ra sao so với ghi bản chụp trạng thái đầy đủ (`4.772 B/nhịp`), và cần những điều kiện đồng bộ nào để tái tạo khớp trận đấu?
4. **`CHNC4` (Tái sử dụng Runtime cho chu trình Bot AI):** Môi trường mô phỏng C++20 không giao diện và ranh giới `CharacterIntent` hỗ trợ kết hợp học từ người chơi với `DAgger`, phân tầng độ khó và suy luận trực tiếp trong C++ như thế nào khi thông số vật lý của trò chơi thay đổi?

Mỗi mục tiêu và câu hỏi nghiên cứu trên được ánh xạ xuyên suốt sang hệ thống yêu cầu tại Chương 3, thiết kế – cài đặt tại Chương 4 và bảng đối chiếu nghiệm thu định lượng tại cuối Chương 5 (`Bảng 5.4`).

## 3. Đối tượng và phạm vi nghiên cứu

**Đối tượng nghiên cứu** trọng tâm là kiến trúc thư viện mô phỏng gameplay thời gian thực độc lập engine (`Simulation Runtime`), các mô hình toán học động học – quỹ đạo – va chạm hai chiều, giao diện nhị phân `C-ABI` giữa C++20 và Unity C#, cơ chế lưu trữ lũy đẳng nhật ký thao tác và quy trình huấn luyện – suy luận Bot AI dạng rừng cây quyết định trên chính thư viện mô phỏng đó.

**Phạm vi thực hiện** bao gồm: (1) mô phỏng và trình diễn thi đấu bóng chuyền đối kháng `1` đấu `1` trên cấu trúc dữ liệu `6` khe thực thể dự phòng cho `3` đấu `3`, đóng gói trên Windows và Android; (2) thu thập bất đồng bộ nhật ký trận đấu phục vụ nghiên cứu AI (không vận hành mô phỏng trận đấu trực tuyến thời gian thực trên Server và không ghép trận nhiều người chơi qua mạng); và (3) huấn luyện ngoại tuyến mô hình `Random Forest` + `DAgger`, trong đó định hướng sản phẩm dùng Bot quy tắc cho chế độ Chiến dịch `PvE` và dùng mô hình AI suy luận trong C++ cho chế độ `PvP` đối đầu máy.

## 4. Phương pháp nghiên cứu và thực nghiệm

Đồ án kết hợp bốn phương pháp kỹ nghệ và thực nghiệm kiểm chứng:

1. **Thiết kế hướng dữ liệu và hợp đồng biên (*Data-Oriented & Contract-First Design*):** Tổ chức trạng thái mô phỏng trong các kho tập thưa liên tiếp (`Sparse-Set ECS`) [3], áp đặt luồng một chiều `Input → Intent → Systems → Authoritative State` và khóa bố cục byte `C-ABI` ngay từ thời điểm biên dịch bằng `static_assert`.
2. **Mô hình hóa giải tích có kiểm soát:** Thay thế bộ giải vật lý vật rắn tổng quát bằng hệ phương trình parabol giải tích và đoạn quét liên tục qua lưới mỏng nhằm đạt tính tất định, chi phí tính toán thấp và khả năng dự báo điểm rơi $O(1)$.
3. **Kiểm thử tự động đa tầng không phụ thuộc giao diện:** Kiểm chứng lần lượt từ đơn vị C++20, độ phủ lược đồ bản chụp, bộ giải mã `.NET` độc lập, kiểm thử chấp nhận `P02`–`P05` trong Unity đến kịch bản kiểm thử chịu lỗi máy chủ và `20` mẫu `Golden Test` đối chiếu Python – C++.
4. **Thực nghiệm học máy có đối chứng và tách biệt hạt giống:** So sánh mô hình học từ người chơi với đối chứng đa số theo kiểm định chéo chia theo trận; tách riêng ba bộ hạt giống (*đo*, *xác nhận*, *để dành*) khi đánh giá đối kháng trong `MatchRunner` và ghi nhận đầy đủ cả các kết quả âm.

## 5. Đóng góp và sản phẩm của đồ án

Hệ thống sản phẩm bàn giao gồm: (1) mã nguồn và thư viện nhị phân `SpikeCrossCore.dll` (`x86_64`) / `libSpikeCrossCore.so` (`arm64-v8a`); (2) ứng dụng trò chơi *The Spike Cross Remastered* trên Unity 6 kèm gói `.apk` Android; (3) dịch vụ máy chủ thu thập nhật ký Java 17 + MongoDB và API truy xuất; (4) đường ống huấn luyện Python `spike_ai`, công cụ `MatchRunner` không đầu cùng các tệp mô hình `.bin` của ba mức Bot; và (5) bộ biểu đồ kiến trúc Visual Paradigm cùng hồ sơ kiểm chứng.

`[MISSING: nhận định chính thức của nhóm tổng kết các đóng góp kỹ thuật cốt lõi của đồ án sau khi hoàn tất nghiệm thu tích hợp cuối — xem câu hỏi gợi ý ở cuối báo cáo]`

## 6. Bố cục của báo cáo

Ngoài phần Mở đầu, Kết luận, Tài liệu tham khảo và Phụ lục (`Phụ lục A, B, C`), nội dung chính của báo cáo được tổ chức thành năm chương giữ đồng bộ với cấu trúc hợp nhất của nhóm:

- **Chương 1 — Tổng quan đề tài:** Giới thiệu sản phẩm ứng dụng trên Unity, nguồn gốc tài nguyên, khảo sát so sánh các kiến trúc mô phỏng – thu thập dữ liệu – Bot AI liên quan và xác lập kiến trúc tổng thể xoay quanh thư viện mô phỏng C++20.
- **Chương 2 — Cơ sở lý thuyết và công nghệ:** Trình bày mô hình `ECS` tập thưa, nguyên lý tách `FIXED_DT` khỏi `TICK_RATE`, toán học quỹ đạo – va chạm quét, cơ chế `C-ABI`, giao thức truyền tải – lưu trữ lũy đẳng và lý thuyết học bắt chước / `Random Forest` / `DAgger`.
- **Chương 3 — Phân tích yêu cầu hệ thống:** Xác định tác nhân, ca sử dụng, yêu cầu chức năng – phi chức năng và các hợp đồng dữ liệu liên phân hệ (`C-ABI`, gói `Start/Action/End`, `CharacterIntent`).
- **Chương 4 — Thiết kế và xây dựng hệ thống:** Trình bày quá trình tách lõi mô phỏng khỏi Axmol sang C++20 độc lập, các thuật toán cơ học – vật lý cốt lõi, cầu nối Unity 6 và đóng gói APK, kiến trúc máy chủ thu thập nhật ký, quy trình huấn luyện AI hai giai đoạn và hiện trạng tích hợp.
- **Chương 5 — Kiểm thử và đánh giá:** Trình bày phương pháp, môi trường và kết quả kiểm chứng thực nghiệm trên từng phân hệ, truy vết đối chiếu với `MT1`–`MT4` và phân tích các yếu tố đe dọa độ tin cậy (*Threats to Validity*).

---

# CHƯƠNG 1. TỔNG QUAN ĐỀ TÀI

Chương 1 đặt bối cảnh ứng dụng của trò chơi bóng chuyền đối kháng hai chiều *The Spike Cross Remastered*, làm rõ nguồn gốc tài nguyên độc lập của sản phẩm, khảo sát có tiêu chí các giải pháp kiến trúc mô phỏng gameplay và xác lập mô hình tổng thể ba phân hệ đặt trên nền thư viện mô phỏng C++20.

## 1.1. Giới thiệu sản phẩm ứng dụng *The Spike Cross Remastered*

### 1.1.1. Bối cảnh bài toán và vai trò của thư viện mô phỏng trung tâm

Trò chơi bóng chuyền đối kháng hai chiều đòi hỏi người chơi thực hiện chuỗi phán đoán và thao tác chính xác trong vài giây của mỗi pha bóng: đọc điểm rơi, cân nhắc giữa đỡ bước một (tiêu hao thể lực) với trượt cứu bóng sát sàn, canh thời điểm bật nhảy và chọn hướng đập bóng trên không. Để vừa mang lại phản hồi điều khiển mượt ở nhịp `60 Hz` trên thiết bị cảm ứng, vừa cho phép kiểm thử thuật toán tự động và chạy hàng chục nghìn bước mô phỏng mỗi giây phục vụ huấn luyện AI, sản phẩm không đặt logic gameplay trong Unity mà xây dựng một thư viện mô phỏng C++20 tất định làm hạt nhân duy nhất, còn Unity 6 đảm nhận toàn bộ phần trình diễn và tiến trình người chơi ngoài trận.

### 1.1.2. Phạm vi tính năng của trò chơi trên nền tảng Unity

Trên nền thư viện mô phỏng C++20, ứng dụng Unity 6 triển khai trọn vẹn trải nghiệm thi đấu `1` đấu `1` trên sân phối cảnh `2,5D` (đồng thời dự phòng `6` khe thực thể nhân vật trong bộ nhớ `ECS` cho lộ trình `3` đấu `3`), bao gồm: (1) hệ thống kỹ thuật phát bóng thường, giao bóng tấn công hai pha, đỡ bước một gắn với thể lực, chuyền dựng, trượt cứu bóng hai pha, nhảy hai pha có treo đỉnh và ba mức lực đập bóng; (2) lộ trình `11` màn Chiến dịch `PvE` (mở đầu bằng `3` màn Hướng dẫn tương tác nhập môn), chế độ Đấu trường đặt cược với `6` đối thủ phân hạng và chế độ đấu tự do; cùng (3) hệ thống quản lý `18` cầu thủ thuộc `13` bậc hiếm, chiêu mộ, nâng cấp chỉ số, ghép đá nâng bậc, tùy chỉnh bố cục nút cảm ứng và chuyển đổi tức thời ngôn ngữ Việt – Anh.

### 1.1.3. Tổng quan hệ thống 12 màn hình chức năng

Ứng dụng hoàn chỉnh gồm `12` cảnh màn hình liên kết thành bốn cụm trải nghiệm người dùng: cụm Sảnh chính và cài đặt hệ thống; cụm Chiến dịch `PvE`, sân Hướng dẫn tương tác và Đấu trường; cụm Tuyển mộ, Quản lý đội hình, Nâng cấp và Kho ghép đá nâng bậc; cùng cụm Thi đấu trên sân và bảng quyết toán cuối trận. Toàn bộ ảnh chụp màn hình thời gian chạy thực tế của bốn cụm giao diện này được trình bày trực quan qua chuỗi `Hình 1.1` đến `Hình 1.4` khi hợp nhất với bản báo cáo chi tiết.

*(Vị trí hợp nhất `Hình 1.1` – `Hình 1.4` từ Mục `1.1.3` bản `C6`: bốn hình tổ hợp giao diện Sảnh chính, Chiến dịch/Đấu trường, Quản lý/Nâng cấp cầu thủ và Sân thi đấu `2,5D`.)*

Các giao diện trên `Hình 1.1` đến `Hình 1.4` cho thấy tầng trình diễn Unity 6 đảm nhận trọn vẹn công tác điều hướng ngoài trận, quản lý kinh tế tiến trình và phản hồi thị giác trong trận, trong khi mọi thông số vận tốc đập, độ cao chạm bóng, thanh thể lực và kết quả điểm số hiển thị trên màn hình đều được đọc một chiều từ bản chụp của thư viện mô phỏng C++20.

### 1.1.4. Nguồn gốc ý tưởng và giấy phép tài nguyên sản phẩm

*The Spike Cross Remastered* là sản phẩm học thuật do nhóm tự thiết kế kiến trúc và tự lập trình hoàn toàn, lấy cảm hứng về thể loại bóng chuyền đối kháng hai chiều từ tựa game thương mại *The Spike Cross*; nhóm không sao chép hay trích xuất bất kỳ mã nguồn, hình ảnh hoặc âm thanh nào của sản phẩm thương mại. Từ *“Remastered”* phản ánh quá trình nhóm tái kiến trúc phiên bản nguyên mẫu đầu tiên (vốn viết gắn với khung C++ Axmol) thành thư viện mô phỏng C++20 độc lập tích hợp lên nền tảng Unity 6. Nguồn gốc và giấy phép của toàn bộ tài nguyên trong bản đóng gói được kiểm kê tại `Bảng 1.1`.

*Bảng 1.1. Kiểm kê nguồn gốc và giấy phép các nhóm tài nguyên trong sản phẩm*

| Nhóm tài nguyên | Nguồn gốc tạo lập | Giấy phép áp dụng |
|---|---|---|
| Hình vẽ nhân vật, hoạt ảnh, mặt sân, phông nền, biểu tượng | Do nhóm thực hiện tự vẽ và đóng gói | Thuộc nhóm thực hiện đồ án |
| Hiệu ứng âm thanh đập bóng, chạm sàn, còi và nhạc nền | Nhóm tổng hợp bằng mã nguồn và phối từ mẫu âm thanh công cộng trên Freesound.org, OpenGameArt.org (danh mục đường dẫn lưu tại `Sources/LICENSES.md`) | `CC0 1.0` (miền công cộng, không yêu cầu ghi công) |
| Phông chữ giao diện `Inter` và `Liberation Sans` | Bản phân phối chính thức của nhà phát triển phông chữ | `SIL Open Font License 1.1` (đính kèm `THIRD_PARTY_LICENSES.txt` trong bản dựng) |
| Biểu trưng Học viện trên trang bìa | Trang thông tin điện tử của Học viện | Thuộc bản quyền Học viện Công nghệ Bưu chính Viễn thông |

Bảng 1.1 xác nhận toàn bộ tài nguyên hình ảnh, âm thanh và phông chữ đóng gói trong tệp thực thi Windows và `.apk` Android đều có nguồn gốc rõ ràng và tuân thủ điều khoản cấp phép tương ứng.

## 1.2. Khảo sát và so sánh các hướng tiếp cận liên quan

### 1.2.1. So sánh các hướng kiến trúc mô phỏng gameplay cho game thể thao 2D

Khi xây dựng trò chơi thể thao có yêu cầu kiểm thử tự động và tích hợp học máy trên Unity, có ba hướng tổ chức tầng mô phỏng chính. `Bảng 1.2` đối sánh trực tiếp ba hướng kiến trúc này trên năm tiêu chí kỹ thuật cốt lõi của đề tài.

*Bảng 1.2. So sánh các hướng kiến trúc mô phỏng gameplay trên nền tảng game engine*

| Tiêu chí kỹ thuật | Gắn trực tiếp gameplay vào kịch bản engine (`MonoBehaviour`) | Dùng bộ giải vật lý vật rắn đa năng của engine (`Box2D` / `PhysX`) | Tách thư viện mô phỏng C++20 độc lập + giải tích tất định (`Đồ án lựa chọn`) |
|---|---|---|---|
| **Tính tất định và tái lập** | Thấp nếu phụ thuộc vòng lặp khung hình; khó tách khỏi vòng đời đối tượng cảnh | Khó đảm bảo khớp từng bit giữa các kiến trúc CPU và phiên bản engine | Cao: hàm chuyển trạng thái thuần trên `FIXED_DT = 1/60 s`, khớp mã băm khi cùng hạt giống |
| **Khả năng chạy `Headless` tăng tốc** | Bị ràng buộc vào runtime của Unity, tốn bộ nhớ và thời gian khởi tạo cảnh | Phải kéo theo toàn bộ ngữ cảnh vật lý của engine khi chạy hàng loạt | Biên dịch trực tiếp thành tệp thực thi C++ nhẹ, chạy hàng chục nghìn nhịp/giây không cần Unity |
| **Dự báo điểm rơi và kiểm soát cảm giác đánh** | Phải tự viết lại công thức rời rạc trong C# | Phải mô phỏng thử nhiều bước tương lai để ước lượng điểm rơi | Tính đóng hoành độ chạm sàn $x_{\text{land}}$ trong $O(1)$ ngay khi bóng rời tay |
| **Chi phí bộ nhớ và `GC` mỗi nhịp** | Dễ phát sinh cấp phát đối tượng quản lý trên heap C# | Phát sinh chi phí đồng bộ giữa thế giới vật lý và `Transform` | Truyền bản ghi phẳng `C-ABI` kích thước cố định, `0 B` cấp phát `GC` mỗi nhịp |
| **Độ phức tạp triển khai đa nền tảng** | Đơn giản nhất (chỉ biên dịch C#) | Đơn giản (có sẵn trong engine) | Cao hơn: phải quản lý biên dịch chéo `.dll` / `.so` và khóa căn chỉnh byte `C-ABI` |

Sự đánh đổi trên `Bảng 1.2` lý giải quyết định kiến trúc trung tâm của đồ án: chấp nhận chi phí kỹ nghệ ban đầu để xây dựng cầu nối `C-ABI` và biên dịch đa nền tảng nhằm đổi lấy một `Simulation Runtime` độc lập, vừa kiểm soát chính xác cơ học bóng chuyền vừa mở đường cho tái diễn dữ liệu và huấn luyện AI tốc độ cao.

### 1.2.2. Giải pháp thu thập và tái tạo dữ liệu trận đấu

Để thu thập dữ liệu gameplay từ thiết bị người chơi về máy chủ phục vụ phân tích và huấn luyện AI, việc gửi toàn bộ bản chụp trạng thái (`4.772 B` mỗi nhịp ở `60 Hz`, tương đương trên `23,8 MB` cho một trận `5.000` nhịp) gây lãng phí lớn về băng thông di động và dung lượng cơ sở dữ liệu. Ngược lại, nhờ thư viện mô phỏng C++20 có tính tất định, hệ thống chỉ cần ghi và truyền chuỗi bản tin thao tác gọn nhẹ (`Start` chứa chỉ số đầu trận, `Action` chứa thao tác thay đổi theo nhịp, `End` chứa điểm số cuối trận), sau đó dùng chính thư viện C++20 ở chế độ `Headless` để tái diễn và khôi phục đầy đủ chuỗi trạng thái phục vụ trích xuất đặc trưng.

### 1.2.3. Phương pháp xây dựng Bot AI khai thác thư viện mô phỏng

Trong ngân sách thời gian `16,67 ms` của một nhịp thời gian thực trên thiết bị di động, Bot thuần quy tắc phản ứng nhanh nhưng dễ bị người chơi bắt bài, trong khi mạng nơ-ron sâu hoặc học tăng cường sâu đòi hỏi hàng triệu bước thử sai kèm thư viện suy luận nặng. Hướng tiếp cận kết hợp rừng ngẫu nhiên (`Random Forest`) [9] với thuật toán tập hợp dữ liệu lặp `DAgger` [2] và lớp mặt nạ an toàn vật lý cho phép tận dụng trực tiếp tốc độ chạy `Headless` của thư viện C++20 để tự chơi sinh dữ liệu, đồng thời xuất mô hình thành cấu trúc bảng nút phẳng suy luận ngay trong C++ mà không cần thư viện ngoài.

## 1.3. Kiến trúc tổng thể hệ thống và sản phẩm bàn giao

### 1.3.1. Mô hình liên kết ba phân hệ quanh thư viện mô phỏng C++20

Toàn bộ hệ thống được tổ chức thành ba phân hệ liên kết lỏng thông qua các hợp đồng dữ liệu xác định xoay quanh thư viện mô phỏng `SpikeCrossCore` như minh họa tại `Hình 1.5`.

*(Vị trí hợp nhất `Hình 1.5` từ Mục `1.3.1` bản `C6`: Biểu đồ triển khai kiến trúc tổng thể ba phân hệ Game Client, Log Server và AI Training System.)*

Theo kiến trúc trên `Hình 1.5`, thư viện mô phỏng C++20 xuất hiện ở cả hai đầu của vòng đời dữ liệu: trên thiết bị người chơi (Windows / Android), thư viện chạy nhúng bên trong ứng dụng Unity 6 qua `C-ABI` để vận hành trận đấu và phát sinh nhật ký thao tác gửi về Server lưu vào MongoDB; trên môi trường nghiên cứu AI, chính thư viện C++20 này được biên dịch ở chế độ `Headless` để tái diễn nhật ký, chạy tự chơi `MatchRunner`, huấn luyện các cấu hình Bot `Random Forest` và xuất tệp mô hình nhị phân nạp ngược về bộ điều khiển `AIInputSystem` của lõi C++.

### 1.3.2. Ranh giới chịu lỗi độc lập và hiện vật bàn giao

Thiết kế hợp đồng biên cứng (`C-ABI`, lược đồ JSON `Start / Action / End` và tệp mô hình nhị phân kèm `Golden Test`) bảo đảm tính chịu lỗi độc lập giữa ba phân hệ: ứng dụng Unity + thư viện C++20 luôn vận hành hoàn chỉnh ngoại tuyến với Bot tích hợp sẵn ngay cả khi không có kết nối tới máy chủ thu thập nhật ký hoặc chưa nạp tệp mô hình ngoại vi mới. Phạm vi phân chia hiện vật giữa ba thành viên thực hiện tuân thủ đúng `Bảng 0.2`.

## 1.4. Kết luận chương 1

Chương 1 đã làm rõ bối cảnh bài toán, xác nhận tính minh bạch về bản quyền tài nguyên của sản phẩm *The Spike Cross Remastered*, chỉ ra ưu thế của kiến trúc tách rời `Simulation Runtime` C++20 so với mô hình gắn chặt vào game engine và định hình vòng khép kín giữa Game, Server và AI. Chương 2 tiếp theo trình bày các cơ sở lý thuyết và toán học làm nền tảng cho kiến trúc này.

---

# CHƯƠNG 2. CƠ SỞ LÝ THUYẾT VÀ CÔNG NGHỆ

Chương 2 hệ thống hóa các cơ sở lý thuyết trực tiếp phục vụ thiết kế ở Chương 3 và Chương 4, tập trung vào mô hình chuyển trạng thái tất định trên `ECS` tập thưa, sự phân tách giữa bước thời gian thuật toán và tần số lập lịch, mô hình hình học quỹ đạo – va chạm quét, cơ chế liên kết `C-ABI`, nguyên lý truyền nhận – lưu trữ lũy đẳng và thuật toán học bắt chước với `Random Forest` / `DAgger`. *(Các diễn giải lý thuyết mở rộng về công nghệ thành phần sẽ được ghép bổ sung từ Chương 2 bản `C6` trong giai đoạn hợp nhất.)*

## 2.1. Cơ sở lý thuyết thư viện mô phỏng và kết nối Unity

### 2.1.1. Kiến trúc ECS tập thưa và sự phân tách `FIXED_DT`, `TICK_RATE`, `FPS`

Kiến trúc Thực thể – Thành phần – Hệ thống (`ECS`) tách định danh thực thể $e \in \mathbb{N}$, dữ liệu thuần (`Component`) và hàm biến đổi phi trạng thái (`System`). Việc lưu trữ mỗi loại thành phần bằng cấu trúc tập thưa (*Sparse-Set*) [3] gồm mảng chỉ mục `sparse[e]` ánh xạ sang hai mảng đặc liên tiếp `denseEntities` và `denseComponents` cho phép tra cứu, thêm và xóa hoán đổi cuối (*swap-back*) trong thời gian $O(1)$, đồng thời giữ dữ liệu nằm liền kề trên bộ nhớ đệm CPU khi duyệt tuần tự hoặc khi chia theo đơn vị phân mảnh trận đấu (`Chunk`).

Để thư viện mô phỏng hoạt động nhất quán cả trong trò chơi thời gian thực lẫn trong môi trường huấn luyện không giao diện, đồ án phân biệt rạch ròi ba khái niệm thời gian thường bị đồng nhất trong lập trình game truyền thống:

- **Bước thời gian mô phỏng cố định (`FIXED_DT`, ký hiệu $\Delta t$):** Là hằng số toán học của thuật toán chuyển trạng thái vật lý và luật gameplay, luôn cố định bằng $\Delta t = 1/60\text{ s}$ ($\approx 16,67\text{ ms}$ thời gian mô phỏng). Mọi lượng giảm hồi chiêu, vận tốc bay mỗi bước và động học nhảy đều chỉ tính theo $\Delta t$.
- **Tần số lập lịch vòng lặp (`TICK_RATE`):** Là số lần chương trình bên ngoài gọi hàm tiến bước của thư viện trong một giây thời gian thực. Ở chế độ chơi chuẩn, bộ điều phối lập lịch `60` bước/giây để khớp thời gian thực; ở chế độ kiểm thử hoặc tự chơi `Headless`, vòng lặp được gọi liên tiếp không chờ đồng hồ, đẩy `TICK_RATE` lên hàng chục nghìn bước/giây mà không làm thay đổi một phép tính nào bên trong mỗi bước $\Delta t$.
- **Tốc độ khung hình hiển thị (`FPS`):** Là số lần tầng trình diễn Unity vẽ cảnh lên màn hình trong một giây thực, hoàn toàn độc lập với trạng thái có thẩm quyền của lõi C++.

Khi kết hợp với nguyên lý tách kho Ý định tạm thời $I_t$ khỏi kho Trạng thái bền vững $S_t$ và hạt giống ngẫu nhiên tường minh $\sigma$, hàm chuyển trạng thái của thư viện là một ánh xạ tất định:

$$S_{t+1} = F(S_t, I_t, \Delta t, \sigma), \quad \Delta t \equiv \frac{1}{60}\text{ s} \tag{2.1}$$

Theo công thức (2.1), với cùng trạng thái đầu $S_0$, cùng hạt giống $\sigma$ và cùng chuỗi ý định $\{I_0, \dots, I_{N-1}\}$, quỹ đạo trạng thái $\{S_1, \dots, S_N\}$ hoàn toàn bất biến trước mọi thay đổi của `TICK_RATE` hay `FPS`.

### 2.1.2. Mô hình quỹ đạo parabol giải tích và phát hiện va chạm đoạn quét liên tục

Trong mặt phẳng sân hai chiều $(x, y)$ với mặt sàn nằm ngang tại $y = y_{\min}$, quỹ đạo bay tự do của quả bóng được biểu diễn bằng hàm parabol giải tích theo hoành độ kết hợp bước dịch ngang đều mỗi nhịp:

$$y(x) = a(x + b)^2 + c, \quad x_{t+1} = x_t + v_x \quad (a < 0) \tag{2.2}$$

Khi quả bóng được đánh đi từ tọa độ $(x_0, y_0)$ với độ mở $a < 0$ và tung độ đỉnh $c \ge y_0$, tham số dịch trục $b$ và hoành độ chạm sàn dự kiến $x_{\text{land}}$ (tại $y = y_{\min} \le c$) được giải đóng trong thời gian $O(1)$:

$$b = -x_0 \pm \sqrt{\frac{y_0 - c}{a}}, \quad x_{\text{land}} = -b + \operatorname{sgn}(v_x)\sqrt{\frac{y_{\min} - c}{a}} \tag{2.3}$$

Để phát hiện va chạm với vật cản mỏng như tấm lưới giữa sân (rộng $8\text{ px}$, trong khi bước nhảy ngang $|v_x|$ của cú đập mạnh có thể vượt quá tổng bề rộng lưới và đường kính bóng $28,8\text{ px}$), phép kiểm tra giao cắt hộp biên tĩnh `AABB` rời rạc giữa hai nhịp sẽ gặp lỗi xuyên hầm (*tunneling*). Do đó, mô hình toán học phải xét giao cắt giữa đoạn quét ngang liên tục $[\min(x_t, x_{t+1}), \max(x_t, x_{t+1})]$ với dải biên mở rộng của lưới, nội suy tung độ bóng tại mép vào và phân tách phản xạ băng đỉnh với mặt bên theo độ xuyên lấp cực tiểu trên hai trục.

### 2.1.3. Quá trình tách khỏi Axmol và cơ chế liên kết nhị phân `C-ABI` với Unity

Ở giai đoạn khởi đầu, nguyên mẫu mô phỏng được phát triển kèm khung C++ Axmol để quan sát trực quan nhanh; sang giai đoạn xây dựng thư viện độc lập, toàn bộ kiểu hình học phụ thuộc Axmol được thay thế bằng lớp toán học nội bộ nhẹ `SimMath` dưới cờ biên dịch `SIM_BUILD_DLL`. Để nối thư viện C++20 này vào môi trường quản lý bộ nhớ C# của Unity 6 mà không chịu chi phí tuần tự hóa văn bản hay mã hóa tên hàm C++ (*name mangling*), đồ án sử dụng giao diện nhị phân chuẩn C (`C-ABI`) với liên kết `extern "C"` và các bản ghi phẳng (*blittable structs*) căn chỉnh `#pragma pack(4)` [4], cho phép dịch vụ `P/Invoke` sao chép nguyên khối bộ nhớ qua biên ngôn ngữ với `0` cấp phát trên vùng thu gom rác (`GC`).

## 2.2. Cơ sở lý thuyết hệ thống thu thập và lưu trữ dữ liệu trận đấu

### 2.2.1. Truyền thông nhật ký trận đấu qua mạng: từ Raw TCP đến HTTPS REST API

Phân hệ Server trong đề tài không thực thi mô phỏng trận đấu trực tuyến mà tiếp nhận bất đồng bộ các lô nhật ký thao tác từ thiết bị người chơi để tập trung dữ liệu cho nghiên cứu AI (`Hình 2.1`). Ở tầng giao vận, giao thức hướng kết nối `TCP` [5] bảo đảm truyền tin cậy và đúng thứ tự luồng byte; khi xây dựng giao thức ứng dụng trực tiếp trên `Socket` thô, bên gửi phải đóng khung bản tin bằng tiền tố độ dài `4 byte` *big-endian* để tách ranh giới chuỗi `JSON`. Tuy nhiên, đối với ứng dụng phát hành trên thiết bị di động Android hoạt động qua nhiều môi trường mạng và chính sách chặn lưu lượng không mã hóa, kiến trúc dịch vụ `HTTPS REST API` [6] trên nền `TLS` giải quyết đồng thời bài toán mã hóa đường truyền, xác thực bằng khóa tiêu đề (`X-API-Key`), ghim chứng chỉ máy chủ (`SHA-256 certificate pinning`) và tương thích tự nhiên với ngăn xếp mạng bất đồng bộ của Unity.

*(Vị trí hợp nhất `Hình 2.1` và `Bảng 2.1` từ Mục `2.2.1` bản `C6`: Mô hình Client – Server thu thập nhật ký trận đấu.)*

Mô hình trên `Hình 2.1` tách biệt hoàn toàn quyền ghi nhật ký từ máy khách trò chơi với quyền truy vấn chỉ đọc (`GET`) từ hệ thống huấn luyện AI, ngăn người chơi truy cập trực tiếp vào cơ sở dữ liệu.

### 2.2.2. Xử lý đồng thời, tính lũy đẳng và phục hồi dữ liệu khi sự cố

Để tiếp nhận nhiều máy khách gửi dữ liệu đồng thời trên máy chủ tài nguyên hạn chế mà không tạo chi phí cấp phát luồng không giới hạn, mô hình nhóm luồng cố định (*thread pool*) giới hạn số tác vụ xử lý song song. Vì mạng di động có thể mất gói xác nhận (`ACK`) khiến máy khách gửi lặp lại cùng một lô thao tác theo ngữ nghĩa phân phối *ít nhất một lần* (*at-least-once*), tầng lưu trữ phải thỏa mãn tính lũy đẳng (*idempotency*): mọi bản ghi mang khóa định danh duy nhất `(match_id, frame)` để thao tác ghi lặp cho kết quả giống hệt một lần ghi duy nhất. Khi cơ sở dữ liệu tạm ngừng phản hồi, cơ chế ghi đệm tuần tự ra tệp dự phòng trên đĩa (*spooling*) kết hợp tiến trình nền nhập lại định kỳ giúp bảo toàn dữ liệu đã tiếp nhận.

### 2.2.3. Cơ sở dữ liệu hướng tài liệu MongoDB và môi trường VPS Linux

Cơ sở dữ liệu hướng tài liệu MongoDB lưu trữ trực tiếp cấu trúc `BSON` tương đồng với bản tin `JSON` từ trò chơi, hỗ trợ chỉ mục duy nhất đơn trường và ghép trường (`unique compound index`) [7] để cưỡng bức chống trùng ngay ở tầng lưu trữ mà không cần giao dịch đa bảng phức tạp, đồng thời hỗ trợ phân trang nhanh theo thứ tự khung hình cho nhánh AI trên môi trường máy chủ ảo Ubuntu Linux (`systemd`).

## 2.3. Cơ sở lý thuyết học bắt chước và mô hình Bot AI

### 2.3.1. Học bắt chước, chuẩn hóa đối xứng không gian và rò rỉ nhãn thời gian

Học nhân bản hành vi (`Behavior Cloning`, `BC`) [1] học ánh xạ có giám sát $\pi(s_t) \approx a_t^*$ từ các cặp trạng thái – hành động của tác nhân mẫu trên lưới thời gian rời rạc $\Delta t = 1/60\text{ s}$. Nhờ tính đối xứng hình học của sân bóng chuyền qua tâm lưới $x_{\text{net}} = 1370,0\text{ px}$, phép biến đổi lật tọa độ ngang $x' = 2x_{\text{net}} - x$ và đảo dấu vận tốc ngang giúp biểu diễn cả sân trái lẫn sân phải trong cùng một hệ quy chiếu của Bot. Một yêu cầu phương pháp luận then chốt trên chuỗi thời gian mô phỏng là tránh rò rỉ nhãn (*temporal label leakage*): nếu bộ ghi nhật ký xuất trạng thái sau khi hành động của nhịp $k$ đã làm thay đổi tham số quỹ đạo bóng, nhãn hành động $a_k$ bắt buộc phải được ghép lùi với trạng thái quyết định $s_{k-1}$.

### 2.3.2. Rừng ngẫu nhiên (`Random Forest`) và thuật toán `DAgger`

Rừng ngẫu nhiên (`Random Forest`) [8], [9] tập hợp dự đoán xác suất của $K$ cây quyết định độc lập ($K = 100$, độ sâu tối đa `14`), cho phép xuất toàn bộ mô hình từ `scikit-learn` [10] sang bảng nút so sánh ngưỡng C++ thuần có thời gian suy luận cỡ micro-giây và hoàn toàn tất định. Tuy nhiên, `BC` thuần túy chịu hiện tượng lệch phân phối (*distribution shift*): khi Bot tự điều khiển và đi chệch khỏi quỹ đạo mẫu vài nhịp, sai số tích lũy nhanh chóng làm hỏng pha bóng. Thuật toán `DAgger` (*Dataset Aggregation*) [2] khắc phục bằng cách cho chính sách hiện hành tự trải nghiệm trong môi trường mô phỏng, thu lại các trạng thái thực tế phát sinh và nhờ một chuyên gia (người chơi can thiệp hoặc chuyên gia quy tắc giải tích) gán nhãn hành động tối ưu để gộp vào tập huấn luyện qua nhiều vòng lặp (`Hình 2.2`).

*(Vị trí hợp nhất `Hình 2.2` từ Mục `2.3.3` bản `C6`: Chu trình học bắt chước có chuyên gia hiệu chỉnh DAgger trên môi trường mô phỏng.)*

Chu trình trên `Hình 2.2` đặc biệt phát huy hiệu quả khi kết hợp với thư viện mô phỏng C++20 không giao diện, cho phép tự động hóa hàng chục trận tự chơi và đánh giá trong vài phút.

### 2.3.3. Phương pháp đánh giá chính sách điều khiển và phân loại năng lực người chơi

Do nhãn `None` (không phát hành động đánh) chiếm đa số áp đảo trong chuỗi khung hình `60 Hz`, chất lượng phân loại ngoại tuyến phải được đo bằng `Macro-F1` với phép chia tập nghiêm ngặt theo định danh trận hoặc người chơi. Hơn nữa, vì Bot thực chiến kết hợp ngưỡng xác suất, lấy mẫu có nhiệt độ và mặt nạ an toàn vật lý, mọi mô hình đều phải được đánh giá qua hai cấp cao hơn là chấm theo đúng hàm chính sách (`eval_policy`) và thi đấu đối kháng trực tiếp trên ba bộ hạt giống tách biệt (*đo*, *xác nhận*, *để dành*). Bài toán xếp người chơi vào ba mức độ khó `Easy < Medium < Hard` được mô hình hóa thành bài toán phân loại thứ tự dựa trên vector chỉ số kỹ năng trích xuất từ một trận xếp hạng, đánh giá bằng `Macro-F1` và tỷ lệ xếp lệch hai mức.

## 2.4. Kết luận chương 2

Chương 2 đã xác lập cơ sở toán học và công nghệ cho cả bốn mục tiêu đề tài: hàm chuyển trạng thái `ECS` tất định tách `FIXED_DT` khỏi `TICK_RATE`, quỹ đạo parabol – va chạm quét, cầu nối `C-ABI` không sinh `GC`, lưu trữ nhật ký lũy đẳng và học bắt chước `Random Forest` + `DAgger`. Chương 3 vận dụng trực tiếp nền tảng này để đặc tả yêu cầu hệ thống và các hợp đồng liên phân hệ.

---

# CHƯƠNG 3. PHÂN TÍCH YÊU CẦU HỆ THỐNG

Chương 3 đặc tả hệ thống tác nhân, ca sử dụng (giữ nguyên toàn bộ biểu đồ Use Case đã thống nhất trong bản `C6`), các yêu cầu chức năng – phi chức năng cho từng phân hệ và các hợp đồng giao tiếp biên xoay quanh thư viện mô phỏng C++20.

## 3.1. Phân tích yêu cầu Thư viện mô phỏng và Phân hệ Game (`MT1`)

Thư viện mô phỏng C++20 và ứng dụng Unity 6 trực tiếp thực hiện `MT1`, đồng thời cung cấp nguồn sinh nhật ký thao tác cho Server (`MT2`), môi trường thực thi không giao diện cho quá trình huấn luyện AI (`MT3`) và điểm tiếp nhận mô hình điều khiển đối thủ (`MT4`).

### 3.1.1. Quy tắc nghiệp vụ gameplay và vòng lặp tiến trình sản phẩm

Không gian sân đấu hai chiều quy chiếu theo tỷ lệ $80\text{ px} = 1,00\text{ m}$ (mỗi nửa sân rộng $9,00\text{ m}$ tương ứng dải $[650,0;\ 1370,0]$ và $[1370,0;\ 2090,0]\text{ px}$, mặt sàn tại $y_{\min} = 265,0\text{ px}$, đỉnh lưới cao $2,80\text{ m}$). Mỗi pha bóng tuân thủ luật tối đa `3` chạm mỗi bên và kết thúc trận ở mốc `11` điểm (Chiến dịch `PvE`, Đấu trường) hoặc `15` điểm (Đấu tự do và `MatchRunner`). Vòng lặp ngoài trận trên Unity quản lý lộ trình `11` màn `PvE` (`3` màn hướng dẫn đầu tiên), `6` đối thủ Đấu trường đặt cược `3`–`10` Kim cương và hệ thống phát triển `18` cầu thủ thuộc `13` bậc hiếm.

### 3.1.2. Tác nhân, yêu cầu chức năng và yêu cầu phi chức năng của Runtime & Game

Hai tác nhân tương tác trực tiếp với thư viện mô phỏng ở mỗi nhịp là *Người chơi* và *Bot AI đối thủ* (thông qua cùng một dạng bản ghi `CharacterIntent`); tác nhân hệ thống bên ngoài là *Dịch vụ máy chủ thu thập nhật ký*. Các yêu cầu cốt lõi của thư viện mô phỏng và ứng dụng Unity được tổng hợp tại `Bảng 3.1`.

*Bảng 3.1. Tổng hợp yêu cầu chức năng và phi chức năng của Thư viện mô phỏng và ứng dụng Unity*

| Mã yêu cầu | Nhóm yêu cầu | Đặc tả yêu cầu và cơ sở kỹ thuật | Liên kết mục tiêu |
|---|---|---|---|
| `FR-G01` | Cơ học & Vật lý lõi | Mô phỏng di chuyển, nhảy 2 pha (ngưỡng đập `80%`, treo đỉnh `0,10 s`), giao bóng tấn công 2 pha, đỡ/chuyền/đập 3 mức lực, trượt `750 ms`, thể lực, parabol bóng, va chạm lưới quét và luật `3` chạm trên bước thời gian `FIXED_DT = 1/60 s`. | `MT1` |
| `FR-G02` | Chế độ `Headless` & Tái diễn | Biên dịch và thực thi độc lập không cần Unity; hỗ trợ đặt hạt giống ngẫu nhiên, tắt chuyển động chậm thị giác và tái diễn lại trạng thái trận đấu từ chuỗi đầu vào. | `MT1`, `MT3`, `MT4` |
| `FR-G03` | Chế độ chơi & Tiến trình | Cung cấp `12` cảnh Unity gồm `3` màn hướng dẫn tương tác, chiến dịch `PvE` `11` màn, đấu trường `6` đối thủ, đấu tự do, tuyển mộ – nâng cấp `18` cầu thủ và song ngữ Việt – Anh. | `MT1` |
| `FR-G04` | Xuất nhật ký thao tác | Trích xuất bất đồng bộ các bản tin `Start`, `Action`, `End` kèm lưu đệm cục bộ mà không làm nghẽn vòng lặp mô phỏng. | `MT2`, `MT4` |
| `NFR-G01` | Bất biến `FIXED_DT` trước `TICK_RATE` | Thay đổi tần số lập lịch `TICK_RATE` (từ `60` bước/giây lên hàng chục nghìn bước/giây) không làm thay đổi quỹ đạo, thời gian hồi chiêu hay kết quả mô phỏng. | `MT1` (`CHNC2`) |
| `NFR-G02` | Hợp đồng `C-ABI` không `GC` | Giao tiếp C++20 ↔ C# bằng bản ghi phẳng `36 B / 156 B / 4.772 B` kiểm chứng tĩnh, phát sinh `0 B` cấp phát `GC` mỗi nhịp; mục tiêu trình diễn thời gian thực `60 FPS`. | `MT1` (`CHNC1`) |
| `NFR-G03` | An toàn lưu trữ & Đóng gói | Lưu hồ sơ nguyên tử có tệp dự phòng `.bak`; đóng gói thực thi trên Windows (`x86_64`) và một tệp `.apk` duy nhất trên Android (`arm64-v8a IL2CPP`). | `MT1` |

Các yêu cầu phi chức năng `NFR-G01` và `NFR-G02` trên `Bảng 3.1` là điều kiện tiên quyết để thư viện mô phỏng vừa đạt độ nhạy `60 FPS` khi gắn với Unity, vừa chạy tăng tốc chính xác trong `MatchRunner` của phân hệ AI.

### 3.1.3. Hệ thống ca sử dụng và luồng điều hướng ứng dụng

Hệ thống ca sử dụng tổng quát (`UCTQ`, gồm các nhóm ca thực hành hướng dẫn `UC-G01`, thi đấu `UC-G02`, tuyển mộ `UC-G03`, quản lý – nâng cấp đội hình `UC-G04` và tùy chỉnh điều khiển – ngôn ngữ `UC-G05`) cùng biểu đồ hoạt động điều hướng `12` cảnh (`Hình 3.1`) được giữ nguyên theo hồ sơ thiết kế trong bản `C6`.

*(Vị trí hợp nhất `Bảng 3.2` đặc tả `UC-G01..UC-G05` và `Hình 3.1` từ Mục `3.1.3`–`3.1.4` bản `C6`.)*

Luồng điều hướng trên `Hình 3.1` đảm bảo mọi thay đổi chỉ số cầu thủ ở tầng ngoài trận đều được kiểm tra toàn vẹn trước khi truyền xuống kho chỉ số `CharacterStatStorage` của thư viện C++20 khi bắt đầu trận đấu.

## 3.2. Phân tích yêu cầu Phân hệ Server thu thập dữ liệu (`MT2`)

Phân hệ Server thực hiện `MT2`: đóng vai trò kho thu gom, kiểm định toàn vẹn và phân phối nhật ký thao tác gameplay từ nhiều thiết bị người chơi cho hệ thống huấn luyện AI, không tham gia tính toán vật lý thời gian thực.

### 3.2.1. Lược đồ ba bản tin nhật ký trận đấu và danh mục yêu cầu Server

Mỗi trận đấu được biểu diễn bằng ba loại bản tin `JSON` mang phong bì định danh chung `(TypeMsg, user_id, match_id)`: gói `Start` (`1` gói đầu trận ghi bốn chỉ số `atk, def, speed, jump` của `Player` và `Bot`), chuỗi gói `Action` (mảng các khung hình ghi số thứ tự `Frame` cùng cặp `Action, Move` của hai bên) và gói `End` (`1` gói cuối trận ghi điểm số `score` hai bên). Các yêu cầu chức năng (`FR-S1`–`FR-S10`: tiếp nhận đồng thời, kiểm tra cú pháp/miền giá trị, lưu MongoDB, chịu gói đến đảo thứ tự, chống trùng, lưu tệp dự phòng khi MongoDB gián đoạn, cung cấp `REST API` chỉ đọc có khóa `X-API-Key`) và phi chức năng (`NFR-S1`–`NFR-S5`: mốc tham chiếu thử nghiệm nội bộ `20` kết nối đồng thời, giới hạn kích thước gói bảo vệ `2 GB RAM` trên VPS Ubuntu `24.04` có ổ đĩa `27,7 GB`) được giữ đồng bộ theo đặc tả của nhánh Server.

*(Vị trí hợp nhất `Bảng 3.3`, `Bảng 3.4` và `Bảng 3.5` từ Mục `3.2.1` bản `C6`, đồng thời cập nhật phạm vi giao thức tiếp nhận theo định hướng HTTPS ở Mục `3.4.2`.)*

### 3.2.2. Ca sử dụng tiếp nhận, phục hồi và truy xuất dữ liệu

Ba tác nhân của phân hệ Server gồm *Game Client* (tải lên nhật ký), *Hệ thống AI* (truy vấn danh sách trận `GET /api/v1/matches` và chi tiết khung hình `GET /api/v1/matches/{user_id}/{match_id}`) và *Quản trị viên*. Biểu đồ ca sử dụng phần Server (`Hình 3.2`), đặc tả luồng xử lý gói `Action` và danh mục điểm cuối `API` được kế thừa nguyên vẹn từ bản `C6`.

*(Vị trí hợp nhất `Hình 3.2`, `Bảng 3.6` và `Bảng 3.7` từ Mục `3.2.2` bản `C6`.)*

### 3.2.3. Yêu cầu toàn vẹn thứ tự khung hình và chống trùng lũy đẳng

Do một trận đấu phát sinh nhiều gói `Action` mang cùng `match_id`, hệ thống áp dụng khóa chống trùng phân biệt theo loại gói: khóa đơn `match_id` (ghi đè lũy đẳng theo kiểu *upsert*) cho gói `Start` và `End`, và khóa ghép duy nhất `(match_id, Frame)` ở tầng chỉ mục MongoDB cho từng khung hình trong gói `Action`. Thiết kế này bảo đảm ngay cả khi gói tin đến đảo thứ tự hoặc máy khách gửi lặp lại toàn bộ lô khi rớt mạng, mỗi khung hình chỉ xuất hiện đúng một lần và các trận bỏ dở được đánh dấu trạng thái rõ ràng để nhánh AI lọc bỏ.

## 3.3. Phân tích yêu cầu Phân hệ Bot AI (`MT3`)

Phân hệ AI thực hiện `MT3`: khai thác nhật ký trận đấu và thư viện mô phỏng C++20 không giao diện để huấn luyện các mô hình điều khiển đối thủ tự động cùng mô hình đánh giá năng lực người chơi.

### 3.3.1. Ca sử dụng, đầu vào – đầu ra và phạm vi điều khiển của Bot

Biểu đồ ca sử dụng tổng quan phần AI (`Hình 3.3` với ba tác nhân *AI Developer*, *Player*, *Simulation Core*) và biểu đồ ngữ cảnh điều khiển (`Hình 3.4`) xác định ranh giới bất biến: tại mỗi nhịp mô phỏng, Bot chỉ đọc vector `21` đặc trưng chuẩn hóa đối xứng qua lưới từ `ComponentStorage` và xuất một bản ghi `CharacterIntent` thuộc `9` lớp hành động `{Bump, Jump, None, Serve, Set, Spike, SpikeLight, SpikeMedium, SpikeStrong}`. Mô hình học máy quyết định thời điểm ra tay, loại kỹ thuật và quyết định nhảy sau chuyền dựng; bộ quy tắc hình học đảm nhận di chuyển ngang tới điểm rơi dự kiến $x_{\text{land}}$, canh khung nhảy theo động học vật lý và lọc bỏ hành động phạm luật. Khi không nạp được tệp mô hình, hệ thống bắt buộc tự quay lui an toàn về Bot quy tắc sẵn có.

*(Vị trí hợp nhất `Hình 3.3` và `Hình 3.4` từ Mục `3.3`–`3.3.1` bản `C6`.)*

### 3.3.2. Bảy yêu cầu chất lượng đối với dữ liệu huấn luyện và quy trình kiểm định mô hình

Từ thực tế xử lý các thế hệ nhật ký trận đấu, đường ống dữ liệu áp đặt bảy yêu cầu kiểm tra tự động: (1) dựng đủ chuỗi khung hình liên tục; (2) chứa đầy đủ tham số quỹ đạo parabol và điểm rơi của bóng; (3) quản lý chặt phiên bản lược đồ (`schema_version`); (4) dịch lùi nhãn `1` khung hình (`label_shift = 1`) để khử rò rỉ nhãn; (5) gắn thẻ định danh bộ điều khiển (*người chơi*, *Bot quy tắc*, *Bot ML*, *chuyên gia*) để phân tách rõ nguồn dữ liệu; (6) tách bạch dữ liệu người chơi thật với dữ liệu sinh bằng script; và (7) tái lập từng byte theo hạt giống (`seed`). Quy trình sáu bước từ thu thập nhật ký đến kiểm chứng `Golden Test` (`20` mẫu, sai số $\le 10^{-5}$) và đấu đối kháng trên bộ hạt giống xác nhận (`Hình 3.5`) đảm bảo không có mô hình nào được đưa vào trò chơi chỉ dựa trên điểm số ngoại tuyến.

*(Vị trí hợp nhất `Hình 3.5` từ Mục `3.3.3` bản `C6`.)*

## 3.4. Phân tích hợp đồng kết nối liên phân hệ (`MT4`)

### 3.4.1. Hợp đồng tái diễn không đầu và tích hợp mô hình giữa Runtime C++20 và AI

Giữa thư viện mô phỏng C++20 và phân hệ AI tồn tại hai hợp đồng đối xứng: ở chiều xuất dữ liệu, nhờ quan hệ chuyển trạng thái tất định (2.1), công cụ tái diễn không giao diện chỉ cần nạp bốn chỉ số từ gói `Start` (cùng cấu hình `multiplierReality`, hạt giống ngẫu nhiên và phiên bản lõi) rồi phát lại chuỗi thao tác trong gói `Action` để tái tạo đầy đủ các cột đặc trưng trạng thái mà không cần truyền bản chụp vật lý qua mạng; ở chiều nạp mô hình, dữ liệu truyền vào `AIInputSystem` là bảng nút phân nhánh và xác suất lá của rừng `100` cây quyết định (không phải mạng nơ-ron hay vector nhúng), thực thi suy luận trực tiếp trong không gian C++.

### 3.4.2. Tiến hóa kênh truyền nhật ký `Game → Server → AI` và định hướng chuẩn hóa HTTPS

Quá trình phát triển kênh thu thập dữ liệu trận đấu giữa ứng dụng trò chơi, máy chủ lưu trữ và hệ thống AI đi qua ba trạng thái kỹ thuật cần được phân định rạch ròi (`Hình 3.6` và `Bảng 3.2` khung xương — tương ứng `Bảng 3.9`, `3.10` bản `C6`):

1. **Dịch vụ Server `Raw TCP` cổng `9000` giai đoạn đầu:** Đóng khung bản tin bằng tiền tố độ dài `4 byte` *big-endian* kèm chuỗi `JSON` không mã hóa, kết hợp `REST API` chỉ đọc qua `HTTPS` cổng `8443` cho nhánh AI.
2. **Kênh thu thập thực tế qua Firebase Firestore trên bản `.apk` Android:** Bộ ghi nhật ký sự kiện trên Unity (`FirebaseMatchLogReporter`) đã thu thập trọn vẹn các bản tin `Start`, `Action` (chỉ ghi các khung hình phát sinh thao tác khác `None`, gom lô tối đa `1.000` khung sự kiện) và `End` từ các trận đấu trên điện thoại, cho phép xuất `JSON` phục vụ kiểm chứng tái diễn không đầu ngoại tuyến.
3. **Định hướng tích hợp hiện hành qua `ServerGame HTTPS REST API`:** Phía Unity C# đã xây dựng bộ gửi song hành `PveLogServerSink` lưu đệm gói xuống đĩa cục bộ (`pending_pve_server_logs/`), đính kèm khóa `X-API-Key` và ghim chứng chỉ `SHA-256` để đẩy ba gói `Start / Action / End` (giới hạn `1.048.576 B`/gói) qua `HTTPS` về dịch vụ Server – MongoDB, khắc phục hạn chế thiếu mã hóa `TLS` và nguy cơ bị chặn cổng lạ trên mạng di động của `Raw TCP` cổng `9000`.

*(Vị trí hợp nhất `Hình 3.6`, `Bảng 3.9` và `Bảng 3.10` từ Mục `3.4.2` bản `C6`, cập nhật theo ba trạng thái kênh truyền trên.)*

### 3.4.3. Điều kiện chấp nhận tích hợp tại bốn ranh giới hệ thống

*Bảng 3.2. Ma trận hợp đồng và điều kiện chấp nhận kỹ thuật tại bốn ranh giới liên phân hệ*

| Ranh giới tích hợp | Hợp đồng dữ liệu biên | Điều kiện chấp nhận kỹ thuật |
|---|---|---|
| **1. Lõi C++20 ↔ Unity 6** | Bản ghi phẳng `C-ABI` `36 B / 156 B / 4.772 B` (`#pragma pack(4)`) | `0` lỗi `static_assert`; `0 B` cấp phát `GC`/nhịp; vượt qua kiểm thử giải mã `.NET` và `P02`–`P05`. |
| **2. Unity 6 → Log Server** | Ba gói `JSON` (`Start`, `Action`, `End`) qua `HTTPS REST API` + spool đĩa | Mất mạng không gây khựng vòng lặp `60 Hz`; gửi lặp không tạo bản ghi trùng trên MongoDB; giữ đúng thứ tự `Frame`. |
| **3. Log Server → Hệ thống AI** | `HTTPS GET /api/v1/matches...` (`X-API-Key`) + `Headless Replay` | Tái tạo khớp chuỗi trạng thái và điểm số trận đấu khi khớp phiên bản lõi, cấu hình và hạt giống. |
| **4. Mô hình AI → Lõi C++20** | Tệp nhị phân rừng cây (`SPKM` `.bin` / `.srf`) + `CharacterIntent` | Khớp `20` mẫu `Golden Test` Python – C++ (sai số $\le 10^{-5}$); suy luận gọn trong nhịp `16,67 ms`; tự quay lui về Bot quy tắc khi tệp lỗi. |

Bốn điều kiện chấp nhận trong `Bảng 3.2` đóng vai trò thước đo chuẩn để kiểm chứng mức độ hoàn thành của `MT4` tại Chương 5.

## 3.5. Kết luận chương 3

Chương 3 đã thiết lập hệ thống yêu cầu có mã định danh cho từng phân hệ, làm rõ yêu cầu bất biến của `FIXED_DT` trước `TICK_RATE` và chuẩn hóa bốn hợp đồng ranh giới nối kết thư viện mô phỏng C++20 với Unity, Server và AI. Chương 4 trình bày chi tiết kiến trúc và thuật toán hiện thực hóa các yêu cầu này.

---

# CHƯƠNG 4. THIẾT KẾ VÀ XÂY DỰNG HỆ THỐNG

Chương 4 trình bày thiết kế kiến trúc, các mô hình toán học – thuật toán trọng tâm và kết quả cài đặt của ba phân hệ cùng cơ chế tích hợp đầu-cuối. *(Các bảng thông số chi tiết, mã giả thuật toán `4.1`–`4.3` và sơ đồ UML chi tiết sẽ được hợp nhất đầy đủ từ Chương 4 bản `C6`.)*

## 4.1. Thiết kế và xây dựng Thư viện mô phỏng C++20 và Ứng dụng Unity 6 (`MT1`)

### 4.1.1. Kiến trúc thư viện mô phỏng `SpikeCrossCore` và chu trình 16 bước tất định

Thư viện mô phỏng `SpikeCrossCore` (`core-os-lib/Source/`) được tách hoàn toàn khỏi Axmol và Unity bằng cách cô lập toàn bộ dữ liệu trận đấu vào ba tầng lưu trữ theo tần suất biến đổi (`Hình 4.1`): kho chỉ số tĩnh `CharacterStatStorage`, kho trạng thái có thẩm quyền `ComponentStorage` (tổ chức bằng các `ComponentPool<T>` tập thưa, tách riêng `ballPositionPool` khỏi các pool nhân vật `0..5` để giữ căn chỉnh chỉ mục đặc `1-1` trên đơn vị phân mảnh `Chunk`), và kho ý định theo nhịp `IntentStorage` (luôn xóa sạch ở đầu mỗi nhịp). Mọi nguồn điều khiển từ người chơi, Bot quy tắc, mô hình `Random Forest` hay trình tái diễn đều tuân thủ kỷ luật một điểm ghi (*Single-Commit Discipline*): chỉ được phát sinh `CharacterIntent`, không được sửa trực tiếp tọa độ hay điểm số.

*(Vị trí hợp nhất `Hình 4.1`, `Hình 4.2` và `Thuật toán 4.1` từ Mục `4.1.1` bản `C6`: Biểu đồ lớp `ECS` và chu trình `16` bước hệ thống.)*

Mỗi lần hàm tiến bước của `SimulationRuntime` được gọi, hệ thống thực thi tuần tự `16` bước cố định với hằng số $\Delta t = 1/60\text{ s}$ (`Hình 4.2`). Khi một cú đập hợp lệ kích hoạt hiệu ứng nhấn mạnh khoảnh khắc chạm bóng (`167 ms`, hệ số chia nhịp $D_{\text{slow}} = 10$), thay vì thu nhỏ $\Delta t$ làm lệch bước tích phân parabol, cổng chuyển động chậm ở đầu chu trình đóng băng đồng bộ toàn thế giới trên `9/10` nhịp đồng hồ (và có thể tắt hoàn toàn qua `Sim_SetSlowMotionEnabled(0)` khi chạy tái diễn hoặc huấn luyện `Headless` để khớp `1-1` với số nhịp vật lý).

### 4.1.2. Thiết kế các mô hình cơ học, vật lý giải tích và luật thi đấu cốt lõi

Bốn bài toán cơ học – vật lý đặc thù của bóng chuyền hai chiều được giải quyết trực tiếp trong thư viện C++20 (`Hình 4.3` – `Hình 4.5`):

1. **Động học nhảy hai pha phi tuyến từng khúc, cổng đập bóng `80%` và giao bóng tấn công hai pha:** Thời gian bay lên $T_{\text{up}}(J) = 0,45 \cdot \max(J, 100)/170\text{ s}$ và độ cao cực đại (tới `4,00 m` ở $J = 200$) được chia tại điểm gãy `(70% thời gian, 80% độ cao)` kết hợp khoảng treo đỉnh $T_{\text{hang}} = 0,10\text{ s}$. Ngưỡng cho phép đập bóng trên không đặt trùng điểm gãy `80%` độ cao và hồi chiêu nhảy đặt bằng `315 ms` (`70%` của `450 ms`), tạo cửa sổ thời gian đập bóng tường minh $W_{\text{hit}}(J) = 0,60\,T_{\text{up}}(J) + 0,10\text{ s}$ và cắt xung lực bay lên ngay khi chạm bóng. Ở trạng thái chuẩn bị phát bóng (`stateFrame = 0`), thao tác giữ – nhả phím đỡ bóng nội suy tuyến tính cung tung bóng `PrepareAttackServe → LaunchAttackServe` qua `[MISSING: thống nhất giá trị totalStep ở phiên bản chốt — SystemConf.h hiện tại đặt 54 nhịp (0,90 s, tossV0 = 46,5), bản C6 mục 4.1.2 ghi 60 nhịp (1,00 s)]`, cho phép người giao bật nhảy qua vạch `9 m` (`x = 650,0 px`) trên không để đập bóng nhưng tự động kẹp lùi về `650,0 px` nếu tiếp đất mà chưa chạm bóng (`touchCount = 0`).
2. **Đánh đổi chiến thuật giữa thể lực phòng thủ và trượt cứu bóng hai pha:** Động tác đỡ bóng `Bump` chỉ kích hoạt hồi chiêu `300 ms` khi thực sự chạm bóng. Đỡ cú đánh của đối phương có vận tốc $|V_{\text{km/h}}|$ làm tiêu hao thể lực $\Delta S = 20 \cdot |V_{\text{km/h}}| / 120$ trên bể tối đa $\max(\text{DEF}, 50)$, kéo giảm tuyến tính tốc độ chạy về tối thiểu `0,65` lần và sức bật về `0,75` lần; khi tỷ lệ thể lực còn lại $r_S < 0,65$ (`65%`), xác suất vỡ thể lực làm bóng văng lỗi ra biên tăng theo $P_{\text{shank}}(r_S) = 1 - r_S/0,65$. Ngược lại, kỹ thuật trượt cứu bóng `Slide` kéo dài `750 ms` (`60%` thời gian đầu lao ngang ở tốc độ `1,65` lần kèm hộp va chạm xoay ngang, `40%` cuối hồi tư thế) không tốn thể lực và miễn nhiễm đỡ văng.
3. **Khởi tạo parabol an toàn số học, bắt tay quét lưới mỏng và nảy sàn hai giai đoạn:** Lõi tính toán luôn áp dụng hệ số hạ đỉnh `decreaseC` trước khi kẹp trần dưới $c \ge y_0$, đảm bảo biểu thức dưới căn trong (2.3) không bao giờ âm (triệt tiêu lỗi `NaN`). Trước tấm lưới mỏng `8 x 224 px`, bước tích hợp kiểm tra đoạn quét ngang liên tục và neo tọa độ bóng lùi $\varepsilon = 0,05\text{ px}$ vào trong hộp biên lưới để bắt tay chắc chắn với hệ thống phân loại mặt xuyên lấp cực tiểu ở nhịp kế tiếp. Sau khi bóng chạm sàn ghi điểm, bóng nảy tự nhiên theo hai giai đoạn với ngưỡng vận tốc $k = 57,6\text{ px/nhịp}$, hệ số nâng đỉnh $120,0\text{ px}$ và tỷ lệ giữ vận tốc `0,55`.
4. **Máy trạng thái pha bóng `stateFrame` và tính tương thích `Headless`:** Ba trạng thái `Reset (0)`, `Alive (-1)` và `PostPointBounce (>0)` điều phối chặt chẽ luật `3` chạm, tính điểm trong/ngoài biên và xoay quyền giao bóng mà không phụ thuộc bất kỳ đối tượng thời gian chạy nào của Unity.

*(Vị trí hợp nhất `Bảng 4.1`, `Hình 4.3`–`Hình 4.5` và `Thuật toán 4.2`, `4.3` từ Mục `4.1.2` bản `C6`.)*

### 4.1.3. Thiết kế cầu nối `C-ABI`, tầng trình diễn Unity 6 và đóng gói một tệp APK duy nhất

Tầng trình diễn Unity 6 (`12` cảnh màn hình hướng dữ liệu cấu hình `JSON`, lưu hồ sơ cục bộ nguyên tử `.tmp → .bak → main`, điều khiển cảm ứng ngữ cảnh giữ `0,22 s` vuốt chọn lực đập, máy quay kép Cinemachine theo `Ball.lastAct` và âm thanh tổng hợp đa kênh — `Hình 4.6`) kết nối với thư viện `SpikeCrossCore` qua hợp đồng `C-ABI` hai bộ đệm (`Hình 4.7` và `Bảng 4.1` khung xương).

*(Vị trí hợp nhất `Bảng 4.2`, `Hình 4.6`, `Hình 4.7` và `Bảng 4.3` từ Mục `4.1.3`–`4.1.5` bản `C6`.)*

*Bảng 4.1. Cấu trúc hợp đồng nhị phân `C-ABI` (`#pragma pack(4)`) giữa Unity 6 và thư viện `SpikeCrossCore`*

| Cấu trúc giao tiếp | Kích thước khóa cứng | Chiều truyền | Vai trò kiến trúc và đặc tính bộ nhớ |
|---|---|---|---|
| `Input` (`NativeSimInput`) | `36 B` | Unity C# → C++20 | Truyền số lượng và mảng tối đa `8` mã nút bấm kích hoạt; truyền theo giá trị, `0` cấp phát động. |
| `SimEntityData` | `156 B` | Nằm trong bản chụp | Trạng thái hộp biên, hướng nhìn và vùng `union 20 B` đa hình (tham số parabol cho bóng; hoặc `animId`, hồi chiêu, `%` thể lực cho nhân vật). |
| `data` (`NativeSimData`) | `4.772 B` | C++20 → Unity C# | Trạng thái `4` thực thể hoạt động trên sân, tỷ số, số chạm, đếm lùi slow-mo và độ cao điểm đập; hoán đổi hai bộ đệm tại `SimulationDataTable`, `0 B` `GC`/nhịp. |

Cùng một mã nguồn C++20 trong `core-os-lib/Source/` được biên dịch bằng MSVC thành `SpikeCrossCore.dll` cho Windows (`x86_64`, hỗ trợ nạp nóng qua bản sao bóng trên Unity Editor) và biên dịch chéo bằng Android NDK thành `libSpikeCrossCore.so` (`1.179.992 B`), đóng gói trực tiếp cùng mã `IL2CPP` và dữ liệu hình học mặt sân `JSON` vào một tệp cài đặt duy nhất `TheSpikeCross-v1.0-arm64.apk` (`66.889.244 B`, tức `63,79 MiB`). Ngoài ra, phía Unity C# đã cài đặt bộ ghi nhật ký trận đấu luồng kép (`FirebaseMatchLogReporter` + `PveLogServerSink`) tự động gom các khung hình có sự kiện khác `None` thành các gói `Start / Action / End` lưu đệm xuống đĩa và đẩy bất đồng bộ qua `HTTPS`.

## 4.2. Thiết kế và xây dựng Phân hệ Server thu thập nhật ký (`MT2`)

### 4.2.1. Kiến trúc dịch vụ tiếp nhận, lưu trữ MongoDB và cơ chế chịu lỗi

Dịch vụ máy chủ viết bằng Java 17 (đóng gói Maven thành `pve-log-server-jar-with-dependencies.jar`, vận hành dưới `systemd` trên VPS Ubuntu `24.04` cấu hình `2 GB RAM`, ổ đĩa `27,7 GB`, MongoDB `8.0`) được tách thành các thành phần rõ trách nhiệm: tầng tiếp nhận kết nối và kiểm định gói tin (`ClientHandler`), tầng ghi lũy đẳng vào hai tập hợp tài liệu `matches` và `frames` có chỉ mục duy nhất `match_id` và `(match_id, frame)` với `ordered = false` (`MatchRepository`), bộ ghi tệp dự phòng định dạng JSON Lines khi MongoDB tạm ngưng (`SpoolWriter` trả mã `OK_PENDING`) kèm tiến trình nền nhập lại định kỳ (`PendingImportJob`), và máy chủ `HTTPS REST API` chỉ đọc ở cổng `8443` xác thực bằng `X-API-Key` phục vụ phân hệ AI (`ApiServer`).

*(Vị trí hợp nhất `Bảng 4.4`–`4.7` và `Hình 4.8` từ Mục `4.2.1`–`4.2.5` bản `C6`.)*

### 4.2.2. Chuyển đổi giao thức tiếp nhận từ Raw TCP sang `ServerGame HTTPS`

Trong giai đoạn phát triển ban đầu của nhánh Server, tầng tiếp nhận sử dụng `SocketServer` mở cổng `TCP 9000` (tiền tố độ dài `4 byte` + `JSON`, giới hạn `10 MiB`, nhóm luồng mẫu `20` kết nối đồng thời). Để đồng bộ với bản đóng gói di động Android và bộ gửi `PveLogServerSink` phía Unity (vốn gửi `HTTPS POST` tới đường dẫn `/api/v1/logs` và kiểm tra `/api/v1/health` ở cổng `8443` với giới hạn thân gói `1.048.576 B`, kèm khóa `X-API-Key` và ghim chứng chỉ `SHA-256` trên `<VPS_HOST>:8443`), kiến trúc tích hợp hiện tại thống nhất hội tụ cổng tiếp nhận về `HTTPS REST API` mà vẫn giữ nguyên toàn bộ logic kiểm định lược đồ, chống trùng MongoDB và ghi tệp dự phòng phía sau. `[MISSING: xác minh và cập nhật chính xác cấu hình endpoint HTTPS tiếp nhận cuối cùng đang mở trên VPS (đường dẫn, cổng, giới hạn kích thước gói và cơ chế khóa xác thực) từ kho mã ServerGame của Chu Quang Vũ trước khi chốt Mục 4.2]`.

## 4.3. Thiết kế và xây dựng Phân hệ Bot AI khai thác Simulation Runtime (`MT3`)

### 4.3.1. Lược đồ nhật ký, trích xuất 21 đặc trưng đối xứng và đường ống huấn luyện `spike_ai`

Bộ ghi `DatasetLogger` gắn ngay trong chu trình nhịp của thư viện C++20 phát triển qua các lược đồ `v0` (`7` cột sự kiện), `v1` (`36` cột mỗi nhịp trích xuất `21` đặc trưng chuẩn hóa lật sân qua $x_{\text{net}} = 1370,0\text{ px}$) và `v3` (`53` cột bổ sung chỉ số, thể lực, pha nhảy của lõi mới, có bộ chuyển đổi ngược về `v1`). Đường ống Python `spike_ai` (kiểm bảo bằng `163` bài kiểm thử `pytest`) thực hiện kiểm tra lược đồ, dịch lùi nhãn `1` khung hình (`label_shift = 1`), lấy mẫu cửa sổ $\pm 20$ khung quanh điểm chạm bóng kèm trọng số nguồn điều khiển, chia tập bằng hàm băm theo trận/người chơi và huấn luyện `Random Forest` (`100` cây, độ sâu tối đa `14`), tự động ghi mọi lần thử (kể cả kết quả âm) vào `reports/experiments.md`.

*(Vị trí hợp nhất `Hình 4.9`–`4.11` và `Bảng 4.8` từ Mục `4.3.1`–`4.3.2` bản `C6`.)*

### 4.3.2. Công cụ mô phỏng không giao diện `MatchRunner`, chuyên gia quy tắc và vòng tự học `DAgger`

Nhờ thư viện `core-os-lib` hoàn toàn độc lập đồ họa, công cụ `MatchRunner` biên dịch trực tiếp `SimulationRuntime` thành trình chạy dòng lệnh không cửa sổ (tắt chuyển động chậm, cố định hạt giống từng trận và hỗ trợ xếp nhiều phân mảnh trận `Chunk` chạy chung trong một vòng lặp đơn luồng hoặc đa tiến trình — `Hình 4.17`, `Hình 4.18`). Trên nền `MatchRunner`, mô-đun `selfplay.py` vận hành vòng lặp `DAgger` tự động với chuyên gia quy tắc `ExpertDecide` (`Hình 4.12`, `Hình 4.13`), và chỉ chấp nhận nâng cấp mô hình khi thắng mô hình hiện hành trên cả bộ hạt giống đo lẫn bộ hạt giống xác nhận độc lập. Quá trình này được thực hiện trọn vẹn qua hai giai đoạn: giai đoạn 1 trên bản Axmol (đạt tới mô hình `v10`) và giai đoạn 2 huấn luyện lại hoàn toàn trên lõi `core-os-lib` mới (đạt mô hình `core v2` với tham số đa dạng hóa đập ngay `mlQuickSpike = 0,5`).

*(Vị trí hợp nhất `Hình 4.12`, `4.13`, `4.17`–`4.20` từ Mục `4.3.3` và `4.3.7` bản `C6`.)*

### 4.3.3. Thiết kế Bot lai, xuất nhị phân có `Golden Test`, ba mức độ khó và mô hình đánh giá người chơi

Bên trong `AIInputSystem` của C++, Bot vận hành theo kiến trúc lai (`Hình 4.14`, `Bảng 4.9` bản `C6`): kích hoạt hành động khi $1 - P(\text{None}) > 0,3$, lấy mẫu có nhiệt độ $T = 3$, dùng mô phỏng động học của chính lõi C++ để chọn nhịp nhảy trong cửa sổ `[18, 25]` khung trước điểm chạm và lọc qua mặt nạ an toàn `safeSpikeMask` (kiểm tra bóng qua lưới sạch và rơi trong sân). Mô-đun `export_cpp.py` xuất rừng cây sang định dạng nhị phân `SPKM` (`.bin`, dung lượng `6,2 MB` với `core v2`) nhúng kèm tên đặc trưng và `20` mẫu `Golden Test`; lớp C++ `ModelFile` tự động kiểm tra sai số $\le 10^{-5}$ trước khi kích hoạt (`Hình 4.15`, cùng kiến trúc mở rộng nạp qua biên `C-ABI` bằng tệp phẳng `.srf` ~`3,4 MB` trên `Hình 4.16`).

Để phục vụ nhiều trình độ người chơi trên lõi mới, hệ thống xây dựng ba mức đối thủ tách biệt cả về mô hình lẫn hồ sơ phản xạ `BotProfile` (`Easy`: học từ Bot quy tắc kèm giới hạn phản xạ; `Medium`: học trộn Bot quy tắc và chuyên gia nới lỏng `1:1`; `Hard`: mô hình `core v2`), đồng thời huấn luyện mô hình hồi quy logistic đa lớp trên `18` chỉ số kỹ năng rút ra từ một trận xếp hạng với Bot `Medium` để gợi ý mức độ khó phù hợp.

*(Vị trí hợp nhất `Hình 4.14`–`4.16` và `Bảng 4.9`–`4.11` từ Mục `4.3.4`–`4.3.6` bản `C6`.)*

## 4.4. Tích hợp liên phân hệ và kịch bản vận hành sản phẩm (`MT4`)

### 4.4.1. Kiến trúc và hiện trạng kết nối bốn ranh giới liên phân hệ

Theo định hướng kiến trúc sản phẩm thống nhất của đề tài, bốn ranh giới tích hợp vận hành theo phân vai rõ ràng: (1) Unity 6 liên kết trực tiếp với `SpikeCrossCore` qua `C-ABI` trên cả Windows và gói `.apk` Android duy nhất; (2) chế độ Chiến dịch `PvE` sử dụng Bot quy tắc trong C++ để giữ nhịp độ khó theo thiết kế màn chơi, còn chế độ `PvP` đối đầu máy hướng tới sử dụng mô hình `Random Forest` suy luận ngay trong C++ và lựa chọn mức độ khó theo năng lực người chơi; (3) bộ ghi nhật ký phía Unity đẩy các gói `Start / Action / End` qua `HTTPS` về `ServerGame` lưu vào MongoDB (song hành với kênh Firebase đã thu thập trên `.apk`); và (4) hệ thống AI truy xuất nhật ký qua `HTTPS REST API` cổng `8443` để tái diễn không đầu bằng thư viện C++20 và tạo tập dữ liệu huấn luyện.

Tại thời điểm lập bản khung xương này, cần tách bạch minh bạch các phần đã xác nhận trong mã nguồn với các mắt xích cần kiểm tra xác thực trước khi nộp chính thức:

- **Ranh giới C++20 ↔ Unity 6 và thu thập qua Firebase / Mock HTTPS:** Đã tích hợp hoàn chỉnh trên Windows và Android `.apk`; đã thu được nhật ký trận đấu thực tế qua Firebase để tái diễn không đầu, và đã kiểm thử bộ gửi `HTTPS` phía khách với máy chủ giả lập (*mock server*, ngày `15/12/2026`).
- **Ranh giới mô hình AI trong bản đóng gói Unity / Android APK cuối:** Đã chạy hoàn chỉnh cơ chế nạp tệp `.bin` (`core v2` và `3` mức Bot) trong bản `SpikeMerged` trên Windows; `[MISSING: kiểm tra và ghi rõ phiên bản mô hình, đường dẫn nạp tệp, các hàm C-ABI chọn mức Bot/nạp model và hành vi thực tế trong bản đóng gói Unity Android APK cuối cùng trước khi khẳng định đã tích hợp hoàn tất lên APK]`.
- **Chu trình tự động đầu-cuối qua `ServerGame` HTTPS thật:** `[MISSING: bổ sung biên bản chạy thực tế liên thông một trận từ Unity → HTTPS ServerGame trên VPS → MongoDB → API truy xuất → Headless Replay → Dataset AI, gồm ngày chạy, match_id và số bản ghi xác nhận]`.

### 4.4.2. Kịch bản trình diễn hệ thống

Kịch bản trình diễn thực tế đi qua hai luồng bổ trợ: (1) trên điện thoại Android và máy tính Windows, vận hành ứng dụng từ sảnh chính song ngữ, chiêu mộ – nâng cấp cầu thủ, vượt màn hướng dẫn tương tác, thi đấu với đầy đủ cơ học nhảy hai pha – thể lực – trượt cứu bóng và xác nhận lưu hồ sơ bền vững; (2) trên máy tính nghiên cứu, trình diễn `Simulation Runtime` chạy tự chơi không giao diện ở tốc độ cao bằng `MatchRunner`, kiểm tra nhanh sự tách biệt `TICK_RATE` (`60` so với `1.000`) và minh họa quy trình thu nhận nhật ký – tái diễn – nạp mô hình.

## 4.5. Kết luận chương 4

Chương 4 đã trình bày cách thức hiện thực hóa thư viện mô phỏng C++20 độc lập cùng bốn mô hình thuật toán vật lý – cơ học cốt lõi, cầu nối `C-ABI` đóng gói một tệp `.apk` duy nhất với Unity 6, kiến trúc dịch vụ thu thập nhật ký MongoDB/HTTPS và hệ thống huấn luyện – suy luận Bot AI hai giai đoạn. Chương 5 tiếp theo trình bày phương pháp và kết quả kiểm chứng định lượng cho từng thiết kế trên.

---

# CHƯƠNG 5. KIỂM THỬ VÀ ĐÁNH GIÁ

Chương 5 trình bày phương pháp thực nghiệm, điều kiện đo và kết quả kiểm chứng theo từng mục tiêu `MT1`–`MT4`, đồng thời phân tích thẳng thắn các kết quả âm và các nguy cơ ảnh hưởng đến độ tin cậy.

**Ghi nhận phương pháp thực thi kiểm thử và giới hạn dùng chung:** Các bộ kiểm thử tự động phần Game ngày `06/12/2026` (`Bảng 5.1`) và các lượt chụp tốc độ `MatchRunner` / `TICK_RATE` được kích hoạt thông qua công cụ tác tử trên máy tính phát triển của nhóm với đầu ra thô lưu trong kho dự án; các thực nghiệm huấn luyện và đánh giá mô hình AI được ghi tự động vào nhật ký `reports/experiments.md` của kho mã AI (`[MISSING: nhóm ghi bổ sung những phép thử nào đã được thành viên trực tiếp chạy lại độc lập trên phiên bản nộp cuối]`). Mọi phép đo hiệu năng chỉ có giá trị trong phạm vi cấu hình phần cứng và hệ điều hành được nêu tại từng mục; kết quả đo trên máy tính không được dùng để suy diễn sang thiết bị di động Android.

## 5.1. Kiểm thử Thư viện mô phỏng C++20 và Phân hệ Game (`MT1`)

### 5.1.1. Chiến lược kiểm thử tự động bốn tầng không phụ thuộc giao diện

Nhờ tách rời `Simulation Runtime` khỏi Unity, hệ thống được kiểm chứng tự động từ thấp lên cao qua bốn tầng: (1) kiểm tra tĩnh bố cục byte `C-ABI` lúc biên dịch bằng `static_assert` trên cả MSVC (`x86_64`) và Android NDK (`arm64-v8a`); (2) bốn bộ kiểm thử đơn vị và kiến trúc C++20 chạy độc lập ngoài Unity (`SimulationNativeTest`, `SimulationArchTest`, `P02InputContractTest`, `SimSnapshotCoverageTest`); (3) trình kiểm chứng giải mã liên ngôn ngữ `.NET` độc lập (`UnityDecoderHarness`); và (4) bốn bộ kiểm thử chấp nhận tích hợp trong Unity (`P02`–`P05`) cùng kiểm tra nhị phân gói `.apk`.

### 5.1.2. Kiểm chứng tính đúng đắn vật lý, tính tất định và bất biến `FIXED_DT` trước `TICK_RATE`

Kết quả kiểm chứng ở tầng thư viện mô phỏng C++20 và giải mã `.NET` xác nhận các tính chất cốt lõi sau:

- **Độ phủ lược đồ, không phát sinh `NaN` và tính tất định theo hạt giống:** Trình giải mã `.NET` độc lập (`U01_managed_decoder_contract.json`) vượt qua `19/19` phân vùng kiểm tra trên `9.600` bản chụp với `1.499.936` giá trị lá đối chiếu hai chiều C++20 ↔ C#, ghi nhận `0` giá trị `NaN` hoặc `Inf`, kiểm tra đặt lại trạng thái (`T01`) khớp từng byte với trạng thái khởi tạo và hai lần chạy lặp kịch bản `2.400` nhịp cho cùng mã băm `SHA-256`. Đối với bộ kiểm thử độ phủ lược đồ `SimSnapshotCoverageTest`, `[MISSING: thống nhất con số của đúng commit nộp cuối — bản C6 ghi 68/68 điểm kiểm tra ngày 06/12/2026, còn tệp report/BaoCao_KiemThu_QA/Diagnostics/coverage_report.json hiện có ghi 69 điểm kiểm tra trên 15 pool với 0 kiểu bỏ sót]`.
- **Cơ học nhảy hai pha, cổng đập `80%`, thể lực và `6` bẫy va chạm góc lưới:** Bộ `P02InputContractTest` xác nhận lệnh đập dưới `80%` độ cao nhảy bị từ chối, lệnh trong vùng `[80%, 100%]` được chấp nhận và cắt xung lực bay lên, hồi chiêu `Bump` chỉ bật `300 ms` khi chạm bóng thực, và cả `6` kịch bản bắn bóng tốc độ cao vào băng đỉnh/cạnh bên của lưới mỏng `8 x 224 px` đều không xuyên lưới hay kẹt góc (`[MISSING: trích số lượng phép khẳng định chính xác và ngày/commit chạy lại của P02InputContractTest thay cho cách viết ước lượng]`).
- **Tính bất biến của `FIXED_DT = 1/60 s` khi thay đổi `TICK_RATE`:** Trên bản chạy máy tính có giao diện (`Hình 4.20` bản `C6`), khi nâng `SPIKE_TICK_RATE` từ `60` lên `1.000`, trò chơi tăng tốc độ hoàn thành trận gấp `16,7` lần thời gian thực trong khi bước mô phỏng vật lý vẫn giữ nguyên `FIXED_DT = 1/60 s`; ở chế độ không cửa sổ `MatchRunner`, một tiến trình đơn chạy `20` trận đạt tốc độ khoảng `49.600` nhịp/giây (nhanh gấp `827` lần thời gian thực). `[MISSING: bổ sung biên bản đối chiếu mã băm trạng thái khẳng định cùng chuỗi đầu vào và cùng seed cho kết quả trùng khít giữa lần chạy ở TICK_RATE = 60 và lần chạy không giới hạn tốc độ ở chế độ Headless, kèm cấu hình CPU/RAM máy đo]`.

### 5.1.3. Kiểm thử tầng trình diễn Unity 6 và hiệu năng đóng gói đa nền tảng

Tổng hợp kết quả bốn tầng kiểm thử của phân hệ Game được trình bày tại `Bảng 5.1`.

*Bảng 5.1. Tổng hợp kết quả kiểm thử tự động của Thư viện mô phỏng C++20 và Ứng dụng Unity 6*

| Tầng kiểm thử | Bộ công cụ thực thi | Phạm vi bất biến kiểm chứng | Kết quả ghi nhận |
|---|---|---|---|
| **1. Khóa biên dịch `C-ABI`** | `12` lệnh `static_assert` (MSVC & Android NDK) | Kích thước và độ lệch byte của `Input` (`36 B`), `SimEntityData` (`156 B`, `union 20 B`), `data` (`4.772 B`). | Biên dịch đạt trên cả `.dll` (`x86_64`) và `.so` (`arm64-v8a`, `1.179.992 B`). |
| **2. Đơn vị & Kiến trúc C++20** | `SimulationNativeTest`, `SimulationArchTest`, `P02InputContractTest`, `SimSnapshotCoverageTest` | Kho tập thưa, kỷ luật một điểm ghi, nhảy `80%`, giao bóng, thể lực, `6` bẫy lưới mỏng, độ phủ bản chụp và tất định `T01`–`T03`. | Các bộ kiểm thử kết thúc với mã thoát `0`; độ phủ bản chụp `[MISSING: chốt 68/68 hoặc 69/69 theo commit cuối]`. |
| **3. Giải mã liên ngôn ngữ** | `UnityDecoderHarness` (`.NET` độc lập ngoài Unity) | Đối chiếu hai chiều C++20 ↔ C# qua `19` phân vùng, `9.600` bản chụp, `1.499.936` giá trị lá và kiểm thử đột biến lược đồ. | `19/19` phân vùng đạt, `0` lỗi lệch trường, `0` giá trị `NaN/Inf`, khớp `SHA-256` lặp lại. |
| **4. Chấp nhận Unity & Đóng gói** | Bộ kiểm thử `P02`–`P05`, `DataTable`; đóng gói Windows & `TheSpikeCross-v1.0-arm64.apk` | Ánh xạ điều khiển (`P02`), hoạt ảnh (`P03`), máy quay – âm thanh – vệt bóng (`P04`), `12` cảnh tiến trình – song ngữ – `.bak` (`P05`). | `P02: 45/45`, `P03: 227/227`, `P04: 93/93`, `P05: 75/75`, `DataTable: 5/5` đạt (`0` thất bại, ngày `06/12/2026`); gói `.apk` nặng `63,79 MiB`. |

Về hiệu năng thời gian chạy từ `Bảng 5.1`, trên môi trường **Unity Editor (Windows)**, phiên quan sát `180` khung hình liên tục đạt trung bình `60,05 FPS` với `0` lần thu gom rác `GC`, đáp ứng mục tiêu thiết kế `60 FPS` trên máy tính. Đối với thiết bị di động, `[MISSING: bổ sung bảng số liệu đo thực tế trên điện thoại Android vật lý gồm tên thiết bị, FPS trung bình/dao động, mức chiếm dụng RAM, thời gian khởi tạo thư viện native và thời gian chuyển cảnh]`.

## 5.2. Kiểm thử Phân hệ Server thu thập dữ liệu (`MT2`)

### 5.2.1. Bộ công cụ, kịch bản kiểm thử `T01`–`T18` và mốc tham chiếu nội bộ

Để kiểm chứng các tiêu chí ưu tiên của `MT2` (tính đầy đủ của trận đấu, thứ tự `Frame`, chống trùng lặp, khả năng truy xuất `API` cho AI, xử lý đồng thời và phục hồi sau gián đoạn), phân hệ Server xây dựng hai trình khách kiểm thử (`SendLogTestClient`, `ConcurrentLoadTest`) cùng `18` kịch bản `T01`–`T18` chia làm ba nhóm: kiểm định cú pháp và biên kích thước gói (`T01`–`T09`), đối chiếu toàn vẹn dữ liệu lưu trữ (`T10`), và kiểm thử gửi trùng, chịu tải ở mốc tham chiếu thử nghiệm nội bộ `20` kết nối đồng thời cùng cơ chế tự phục hồi `SpoolWriter` / `PendingImportJob` khi MongoDB hoặc tiến trình dịch vụ tạm dừng (`T11`–`T18`).

### 5.2.2. Kết quả kiểm thử Mock HTTPS phía khách và vị trí bổ sung kết quả VPS thực tế

Ở phía máy khách Unity, trong đợt kiểm thử tích hợp ngày `15/12/2026`, bộ gửi `HTTPS` đã được thử nghiệm với máy chủ giả lập (*mock server*), ghi nhận `4` phản hồi `HTTP 200` liên tiếp và bảo toàn đúng thứ tự `45` khung hình sự kiện (`[MISSING: đính kèm đường dẫn tệp nhật ký kiểm thử mock HTTPS ngày 15/12/2026 vào thư mục minh chứng]`). Kết quả này mới xác nhận logic đóng gói và tuần tự hóa ở phía khách trong phạm vi giả lập.

Đối với dịch vụ Server triển khai trên máy chủ ảo Ubuntu `24.04` + MongoDB `8.0`, `[MISSING: bổ sung bảng kết quả chạy thực tế các kịch bản T01–T18 từ lần chạy thật của Chu Quang Vũ (ngày chạy, cấu hình VPS, mã phản hồi thực tế, số bản ghi MongoDB và thời gian phục hồi spool); kịch bản nào không thực thi kịp trước khi nộp sẽ được loại khỏi bảng kết quả và ghi rõ vào mục hạn chế]`.

## 5.3. Thực nghiệm Phân hệ Bot AI trên Simulation Runtime (`MT3`)

### 5.3.1. Phân loại bốn nguồn dữ liệu và thiết lập thực nghiệm tái lập

Để đảm bảo tính minh bạch khi diễn giải kết quả học máy, thực nghiệm phân hệ AI phân biệt rạch ròi bốn nguồn dữ liệu có bản chất khác nhau: (1) *dữ liệu người chơi thật* (`Log v0` gồm `101` trận với `241.542` khung hình thiếu tham số quỹ đạo bóng; `Log v1` gồm khoảng `30` trận người chơi thật và `3` trận `DAgger` thủ công trên bản Axmol); (2) *dữ liệu tổng hợp sinh bằng script* (`298/338` tệp trong `Log v1`, chỉ dùng để kiểm chứng đường ống); (3) *dữ liệu nhãn từ chuyên gia quy tắc* trong các vòng `DAgger`; và (4) *dữ liệu tự chơi* sinh bởi `MatchRunner` (`50` trận mỗi vòng tự học, cùng `1.200` người chơi giả lập với `15.600` trận dùng để đánh giá `3` mức độ khó và mô hình xếp mức). Mọi phép đo đối kháng đều tách riêng bộ hạt giống *đo*, *xác nhận* và *để dành*.

*(Vị trí hợp nhất `Bảng 5.2` và `Bảng 5.3` từ Mục `5.3.1`–`5.3.2` bản `C6`.)*

Thực nghiệm ngoại tuyến trên `Log v1` cũng ghi nhận một phát hiện chẩn đoán quan trọng: khi chưa dịch lùi nhãn `1` khung hình, `Macro-F1` hành động đạt mức cao giả tạo `0,782` do rò rỉ tham số quỹ đạo vừa đánh; sau khi sửa ghép lùi `1` khung hình (`label_shift = 1`), mô hình trung thực đạt `0,438`. Đồng thời, toàn bộ tệp mô hình xuất sang C++ đều vượt qua `20` mẫu `Golden Test` với sai số xác suất không vượt quá $10^{-5}$ giữa `scikit-learn` và `ModelFile` C++.

### 5.3.2. Kết quả học bắt chước từ dữ liệu người chơi thật (Giai đoạn 1 — Axmol)

`Bảng 5.2` tổng hợp các kết quả định lượng thu được trực tiếp trên dữ liệu người chơi thật.

*Bảng 5.2. Tổng hợp kết quả học bắt chước trên các tập dữ liệu người chơi thật (Giai đoạn 1)*

| Tập dữ liệu người chơi thật | Phương thức đánh giá | Kết quả của mô hình `Random Forest` | Mốc đối chứng so sánh |
|---|---|---|---|
| `Log v0` (`101` trận, `241.542` frame, thiếu tham số bóng) | Kiểm định chéo theo trận (`Macro-F1`) | Di chuyển: `0,638`; Hành động: `0,258` | Mô hình đa số: di chuyển `0,297`; hành động tương đương đa số |
| `12` trận chơi thật, lược đồ `v1` (`21.383` frame quanh điểm chạm) | Kiểm định chéo `4` phần theo trận (`Macro-F1`) | Hành động: `0,352`; Di chuyển: `0,637` | Mô hình đa số: hành động `0,127` (tăng gấp ~`2,8` lần); di chuyển `0,310` |
| `30` trận chơi thật (lược đồ `v1`) | Chấm theo đúng hàm ra quyết định trong game (`eval_policy`) | `Macro-F1 = 0,141` | Chọn lớp xác suất lớn nhất (`argmax`) theo cửa sổ: `0,108` |
| `DAgger` thủ công (`3` trận, người chơi can thiệp điều khiển) | Tỷ lệ bắt đúng thời điểm hành động trong $\pm 3$ frame trên trận để riêng | Động tác `Set` tăng từ `4,8%` lên `26,7%`; `Jump` giữ ở `15,4%` | Cùng mô hình trước khi bổ sung dữ liệu `DAgger` thủ công |

Số liệu tại `Bảng 5.2` chứng minh mô hình có học được quy luật chọn hành động từ người chơi thật (`Macro-F1 = 0,352` vượt rõ rệt mốc đa số `0,127`) và tạo phân bố cú đập đa dạng hơn cách chọn `argmax` cứng nhắc, nhưng điểm chính sách toàn trận trên `30` trận thật vẫn ở mức thấp (`0,141`) do bốn nguyên nhân: quy mô mẫu người thật nhỏ, lớp `None` chiếm khoảng `97%` số khung hình, yêu cầu canh thời điểm chính xác tới từng khung hình và hiện tượng lệch phân phối khi Bot tự điều khiển.

### 5.3.3. Kết quả huấn luyện lại trên Simulation Runtime C++20 mới, các kết quả âm và 3 mức độ khó (Giai đoạn 2)

Khi chuyển từ bản Axmol sang thư viện mô phỏng `core-os-lib` mới (thay đổi cao độ sàn, động học nhảy hai pha, thể lực và giao bóng tấn công), mô hình cũ `v10` (vốn đạt `80,3%` điểm thắng trên Axmol) suy giảm mạnh khi đưa sang lõi mới với chỉ số ngẫu nhiên (`334 – 260` qua `30` trận), khẳng định tính bắt buộc của việc huấn luyện lại trên đúng môi trường vật lý mới:

- **Hiệu quả huấn luyện lại `core v1` – `core v4` và ghi nhận kết quả âm:** Sau khi huấn luyện lại bằng `DAgger` trên `MatchRunner` của lõi mới, `core v1` thắng `450 – 0` trong cùng điều kiện `30` trận chỉ số ngẫu nhiên; sang `core v2` (tự chơi với mô hình tốt nhất hiện hành), Bot thắng mô hình thế hệ trước ở cả hai chiều đổi sân và đạt tỷ số tổng `600 – 4` trước Bot quy tắc qua `40` trận (với `mlQuickSpike = 0,5` đạt entropy chuỗi chạm `2,60 bit`). Quá trình nghiên cứu cũng ghi nhận rõ các kết quả âm có giá trị phương pháp luận: tự bắt chước lại pha mình thắng không vượt mốc xuất phát; `24` vòng huấn luyện liên tục khi chưa có mặt nạ `safeSpikeMask` bị nghẽn dưới `70%` điểm trong khi bổ sung mặt nạ an toàn vật lý giúp tăng ngay khoảng `25` điểm phần trăm; và các biến thể `core v3`, `core v4` không học được chiến thuật đập một chạm ngẫu nhiên vì biến chiến thuật ẩn không quan sát được từ `21` đặc trưng tức thời.
- **Đánh giá ba mức độ khó `Easy / Medium / Hard` và mô hình xếp mức người chơi:** `Bảng 5.3` tổng hợp kết quả đánh giá trên tập người chơi giả lập (`1.200` người chơi, `15.600` trận; chia `900` người huấn luyện và `300` người kiểm tra độc lập).

*Bảng 5.3. Kết quả phân tầng độ khó ba mức Bot và mô hình đánh giá năng lực trên người chơi giả lập*

| Hạng mục thực nghiệm trên lõi C++20 mới | Thiết lập đo kiểm | Kết quả định lượng chính | Giới hạn diễn giải |
|---|---|---|---|
| **Mức `Easy`** (`easy_bc_v1` + `easy_weak`) | `1.200` người chơi giả lập (`4` trận/người tới `15` điểm); `50` trận gặp Bot quy tắc | Người chơi giả lập giành `66,4%` điểm trung bình; chỉ giành `30,8%` điểm trước Bot quy tắc | Chênh lệch độ khó đến từ cả mô hình lẫn tham số hạn chế phản xạ trong `BotProfile`. |
| **Mức `Medium`** (`medium_bc_v1` + `medium`) | Cùng tập `1.200` người chơi giả lập; `50` trận thống kê lối chơi | Người chơi giả lập giành `44,2%` điểm trung bình; thực hiện phối hợp `Set → Jump → Spike` ở `19,8%` lượt bóng | Khoảng cách `Medium – Hard` hẹp hơn `Easy – Medium`. |
| **Mức `Hard`** (`core v2` vòng `1`) | Cùng tập `1.200` người chơi giả lập; `40` trận gặp Bot quy tắc | Người chơi giả lập chỉ giành `22,7%` điểm trung bình; thắng Bot quy tắc `600 – 4` (`> 70%` tổng điểm) | Chưa tổ chức đấu vòng tròn trực tiếp giữa các Bot để tính hệ số Elo. |
| **Mô hình xếp mức người chơi** (Hồi quy logistic đa lớp, `18` chỉ số) | Huấn luyện trên `900` người, kiểm tra độc lập trên `300` người chơi giả lập | `Macro-F1 = 0,851` trên tập kiểm tra (vượt mốc tham chiếu `0,80`), tỷ lệ xếp lệch hai mức bằng `0%` | Đo trên người chơi giả lập; **không** dùng để khẳng định đã đánh giá chính xác người chơi thật. |

*(Vị trí hợp nhất `Bảng 5.5`–`5.9` chi tiết từ Mục `5.3.4`–`5.3.6` bản `C6`; lưu ý `[MISSING: xác nhận từ lịch sử kho mã AI thời điểm đặt hai mốc tham chiếu "> 70% tổng điểm" và "Macro-F1 >= 0,80" — nếu mốc được chọn sau khi quan sát kết quả sơ bộ thì ghi chú rõ là mốc đánh giá hậu nghiệm (post hoc)]`.)*

## 5.4. Đánh giá tổng hợp, tích hợp đầu-cuối và các yếu tố đe dọa độ tin cậy (`MT4`)

### 5.4.1. Kiểm chứng tái diễn dữ liệu, định lượng `Action-Log` và bảng truy vết `MT1`–`MT4`

Ở khía cạnh khai thác thư viện mô phỏng cho vòng đời dữ liệu (`CHNC3` và `MT4`):

1. **Tái diễn không đầu từ nhật ký trận đấu thu trên `.apk`:** Nhóm đã thu thập các bản tin `Start`, `Action`, `End` từ trận đấu thực tế trên gói `.apk` qua Firebase, xuất `JSON` và chạy tái diễn trong môi trường `Headless` của thư viện C++20, ghi nhận khớp trên các trận đã kiểm thử (`[MISSING: bổ sung số lượng trận cụ thể, cấu hình chỉ số/reality, hạt giống seed và tệp log đối chiếu trước khi công bố tỷ lệ khớp cụ thể]`).
2. **Định lượng hiệu quả truyền tải của `Action-Log` so với `Full Snapshot`:** Với kích thước bản chụp nhị phân `4.772 B/nhịp`, một trận đấu `5.000` nhịp đòi hỏi khoảng `23,86 MB` nếu ghi toàn bộ trạng thái mỗi nhịp, trong khi bản ghi thao tác chỉ lưu các khung hình có sự kiện khác `None` (`[MISSING: bổ sung dung lượng trung bình đo thực tế trên tập tệp JSON trận đấu đã thu để tính tỷ lệ tiết kiệm băng thông thực nghiệm]`).
3. **Nghiệm thu chuỗi tích hợp tự động đầu-cuối và trạng thái AI trên `.apk`:** `[MISSING: cập nhật kết quả kịch bản nghiệm thu tự động đầu-cuối Unity → HTTPS ServerGame → MongoDB → API truy xuất → Headless Replay → AI và kết quả xác minh thực tế mô hình AI / 3 mức Bot trên bản đóng gói APK cuối]`.

Toàn bộ chuỗi truy vết từ mục tiêu, yêu cầu đến bằng chứng thực nghiệm của đồ án được tổng hợp tại `Bảng 5.4`.

*Bảng 5.4. Ma trận truy vết tổng hợp bốn mục tiêu nghiên cứu `MT1`–`MT4`*

| Mục tiêu | Yêu cầu đối ứng (Chương 3) | Phép kiểm chứng / Thực nghiệm (Chương 5) | Kết quả định lượng đã có minh chứng | Hạng mục chờ bổ sung & Mức đáp ứng |
|---|---|---|---|---|
| **`MT1`** (Simulation Runtime, Unity & Đóng gói) | `FR-G01`–`FR-G03`, `NFR-G01`–`NFR-G03` (`Bảng 3.1`) | Bốn tầng kiểm thử C++20, `.NET`, Unity `P02`–`P05`, đóng gói `.dll` / `.apk` (`Bảng 5.1`) | `12` `static_assert` đạt; `.NET` `19/19` mục (`1.499.936` giá trị lá, `0` lỗi); `P02`–`P05` đạt `0` thất bại; Editor `60,05 FPS / 180 frames`; `1` tệp `.apk` `63,79 MiB` | `[MISSING: đo FPS/RAM trên Android vật lý, log bất biến TICK_RATE & nhận định mức đạt của nhóm]` |
| **`MT2`** (Hệ thống Server thu thập dữ liệu) | Yêu cầu `FR-S1`–`FR-S10`, `NFR-S1`–`NFR-S5` (Mục `3.2`) | Kiểm thử mock HTTPS phía khách (`15/12/2026`) và bộ `18` kịch bản `T01`–`T18` (Mục `5.2`) | Dịch vụ Java 17 + MongoDB + `HTTPS API` cổng `8443` đã triển khai VPS; mock HTTPS khách đạt `4` gói `HTTP 200`, khớp `45` frame | `[MISSING: kết quả chạy thật T01–T18 trên VPS, cấu hình HTTPS tiếp nhận cuối & nhận định mức đạt của nhóm]` |
| **`MT3`** (Bot AI khai thác dữ liệu & Runtime) | Yêu cầu Bot lai, `7` quy tắc dữ liệu, `3` mức độ khó (Mục `3.3`) | Đánh giá `BC` người thật, `DAgger` trên `MatchRunner` (`49.600` nhịp/s), `1.200` người giả lập (`Bảng 5.2`, `5.3`) | Người thật (`12` trận): `Macro-F1 = 0,352` (đa số `0,127`), `30` trận `eval_policy = 0,141`; lõi mới `core v2` thắng `600 – 4` (`40` trận); `3` mức `66,4% / 44,2% / 22,7%`; xếp mức `Macro-F1 = 0,851` | `[MISSING: kiểm tra nhãn post hoc cho các mốc tham chiếu & nhận định mức đạt của nhóm]` |
| **`MT4`** (Tích hợp liên phân hệ tổng thể) | Bốn hợp đồng ranh giới (`Bảng 3.2`) | `20` mẫu `Golden Test` Python–C++, tái diễn log Firebase, kịch bản đầu-cuối (Mục `4.4.1`, `5.4.1`) | Bản `SpikeMerged` Windows nạp `.bin` khớp `20` mẫu `Golden Test` ($\le 10^{-5}$); đã thu log `.apk` qua Firebase và tái diễn khớp các trận thử | `[MISSING: hồ sơ seed/số trận tái diễn, 1 lần chạy tự động E2E qua ServerGame HTTPS, xác minh model trong APK cuối & nhận định mức đạt của nhóm]` |

### 5.4.2. Hạn chế và các yếu tố đe dọa độ tin cậy (*Threats to Validity*)

Kết quả của đồ án cần được đặt trong sáu giới hạn thực tế sau:

1. **Quy mô dữ liệu người chơi thật còn hạn chế:** Tập dữ liệu người chơi thật mới gồm `101` trận `Log v0` và khoảng `30` trận `Log v1` ở giai đoạn Axmol (chủ yếu từ ít người chơi); trên lõi C++20 mới chưa thu thập tập dữ liệu người chơi lớn nên sức mạnh của `core v2` đến chủ yếu từ chuyên gia quy tắc và vòng tự học `DAgger`.
2. **Khoảng cách giữa người chơi giả lập và người chơi thật:** Ba mức độ khó `Easy / Medium / Hard` và mô hình xếp mức năng lực (`Macro-F1 = 0,851`) mới được đánh giá trên tác nhân giả lập có quy luật nhiễu tham số hóa, chưa được kiểm định mù với người chơi thật trên bản di động.
3. **Biến ẩn chiến thuật trong biểu diễn không trạng thái:** Vector `21` đặc trưng tức thời chưa quan sát được ý đồ chiến thuật dài hạn theo từng lượt bóng (như tỷ lệ chủ động đập một chạm ở `core v3`, `core v4`), đồng thời chênh lệch độ khó của `Easy` và `Medium` là hiệu ứng gộp của cả mô hình lẫn `BotProfile`.
4. **Điều kiện tất định qua các pha có xác suất và đa kiến trúc vi xử lý:** Các phép kiểm chứng khớp mã băm `SHA-256` được thực hiện trên cùng kiến trúc CPU với hạt giống cố định; để tái diễn tuyệt đối các trận có pha vỡ thể lực `P_shank` từ thiết bị người chơi, bản tin `Start` bắt buộc phải đính kèm hạt giống ngẫu nhiên khởi tạo và phiên bản thư viện gốc.
5. **Phạm vi tải và an toàn vận hành máy chủ:** Mốc `20` kết nối đồng thời là mốc kiểm thử tham chiếu nội bộ trên một máy chủ ảo `2 GB RAM` chạy đơn nút MongoDB (chưa có *replica set*), sử dụng chứng chỉ tự ký ghim `SHA-256` cho giai đoạn thử nghiệm thay vì hạ tầng phân tán thương mại.
6. **Các mắt xích kiểm chứng thực nghiệm đang hoàn thiện bước cuối:** Bao gồm biên bản kết quả thực tế của `T01`–`T18` trên Server, số đo `FPS` trên thiết bị Android vật lý, xác thực hành vi mô hình AI trên gói `.apk` cuối và lần chạy tự động xuyên suốt qua `ServerGame` HTTPS.

## 5.5. Kết luận chương 5

Chương 5 đã tổng hợp hệ thống bằng chứng định lượng trên bốn tầng kiểm thử của thư viện mô phỏng C++20 – Unity 6, trạng thái kiểm thử của phân hệ Server, kết quả thực nghiệm hai giai đoạn của phân hệ Bot AI và ma trận truy vết `MT1`–`MT4` kèm phân tích sáu nhóm giới hạn độ tin cậy. Đây là cơ sở trực tiếp để rút ra kết luận của đồ án.

---

# KẾT LUẬN VÀ HƯỚNG PHÁT TRIỂN

*(Theo quy định liêm chính học thuật của quy trình viết đồ án, phần đánh giá mức độ hoàn thành và kết luận cuối cùng thuộc quyền lập luận của nhóm tác giả dựa trên số liệu thực tế sau khi hợp nhất và điền xong các phép đo ở Chương 5. Dưới đây là khung đối chiếu sự kiện theo đúng bốn mục tiêu `MT1`–`MT4` để nhóm hoàn thiện nhận định cuối cùng.)*

## 1. Tổng hợp kết quả theo mục tiêu `MT1` (Thư viện mô phỏng gameplay, Unity và đóng gói)

- Về mặt kiến trúc và hiện vật: Đã tách rời và xây dựng thư viện mô phỏng C++20 `SpikeCrossCore` theo mô hình `ECS` tập thưa với bước thời gian thuật toán cố định `FIXED_DT = 1/60 s` độc lập khỏi `TICK_RATE` và `FPS`, hiện thực hóa các thuật toán nhảy hai pha gắn với ngưỡng đập `80%`, thể lực – trượt cứu bóng, parabol giải tích không sinh `NaN` và bắt tay đoạn quét liên tục qua lưới mỏng; kết nối với ứng dụng Unity 6 (`12` cảnh song ngữ Việt – Anh) qua giao diện `C-ABI` `36 B / 156 B / 4.772 B` không phát sinh `GC` mỗi nhịp, đóng gói trên Windows và một tệp `.apk` Android duy nhất (`63,79 MiB`).
- Về mặt kiểm chứng (xem Mục `5.1`, `Bảng 5.1`): Đạt `19/19` phân vùng giải mã `.NET` (`1.499.936` giá trị lá, `0` lỗi), `0` ca thất bại trên các bộ kiểm thử Unity `P02`–`P05` và `60,05 FPS` trên Unity Editor (`180` khung hình); còn chờ bổ sung số đo trên thiết bị Android vật lý và biên bản đối chiếu mã băm bất biến `TICK_RATE`.

## 2. Tổng hợp kết quả theo mục tiêu `MT2` (Hệ thống thu thập, lưu trữ và cung cấp dữ liệu gameplay)

- Về mặt kiến trúc và hiện vật: Đã xây dựng dịch vụ máy chủ Java 17 kết hợp MongoDB `8.0` trên VPS Ubuntu `24.04` xử lý ba loại bản tin `Start`, `Action`, `End` với chỉ mục chống trùng `(match_id, frame)`, ghi dự phòng `SpoolWriter` khi cơ sở dữ liệu gián đoạn và mở `HTTPS REST API` chỉ đọc cổng `8443` cho nhánh AI; phía Unity đã triển khai bộ ghi kép đẩy dữ liệu lên Firebase trên bản `.apk` thực tế và bộ gửi `HTTPS` có lưu đệm cục bộ (`4` phản hồi `HTTP 200`, đúng thứ tự `45` frame trên máy chủ giả lập ngày `15/12/2026`).
- Về mặt kiểm chứng (xem Mục `5.2`): Cần hoàn tất chạy và ghi nhận kết quả thực tế cho bộ kịch bản `T01`–`T18` cùng xác minh cấu hình tiếp nhận `HTTPS` cuối cùng trên VPS.

## 3. Tổng hợp kết quả theo mục tiêu `MT3` (Bot AI khai thác dữ liệu và môi trường mô phỏng)

- Về mặt kiến trúc và thực nghiệm (xem Mục `5.3`, `Bảng 5.2`, `Bảng 5.3`): Đã chứng minh khả năng tái sử dụng trực tiếp thư viện mô phỏng C++20 ở chế độ `Headless` (`MatchRunner`, ~`49.600` nhịp/giây trên một tiến trình) để vận hành trọn chu trình huấn luyện và đánh giá Bot lai (`Random Forest` `100` cây + điều hướng vật lý + mặt nạ an toàn `safeSpikeMask`). Trên dữ liệu người chơi thật giai đoạn 1, mô hình hành động đạt `Macro-F1 = 0,352` trên `12` trận (mốc đa số `0,127`) và `0,141` theo chính sách toàn trận trên `30` trận; ở giai đoạn 2, mô hình đã được huấn luyện lại trên lõi C++20 mới đạt `core v2` thắng Bot quy tắc `600 – 4` (`40` trận), mở rộng thành ba mức `Easy / Medium / Hard` (`66,4% / 44,2% / 22,7%` điểm của người chơi giả lập) và mô hình xếp mức hồi quy logistic đạt `Macro-F1 = 0,851` trên `300` người chơi giả lập.

## 4. Tổng hợp kết quả theo mục tiêu `MT4`, kết luận của nhóm và hướng phát triển

- Về tích hợp liên phân hệ (xem Mục `4.4.1`, `5.4.1`, `Bảng 5.4`): Đã kiểm chứng khớp `20` mẫu `Golden Test` Python – C++ ($\le 10^{-5}$) khi nạp tệp `.bin` trên bản `SpikeMerged` Windows và tái diễn không đầu từ dữ liệu trận đấu `.apk` thu qua Firebase; cần bổ sung biên bản nghiệm thu tự động đầu-cuối qua `ServerGame` HTTPS và xác minh thực tế cơ chế vận hành mô hình AI trên bản `.apk` cuối.
- `[MISSING: nhận định kết luận chính thức của cả nhóm đánh giá mức độ đạt được của MT1–MT4, trả lời tóm lược CHNC1–CHNC4 từ các sự kiện trên sau khi điền đủ phép đo cuối — xem câu hỏi gợi ý ở cuối báo cáo]`
- **Hướng phát triển tiếp theo:** (1) Khép kín vòng lặp thu thập dữ liệu người chơi thật quy mô lớn hơn trên lõi C++20 mới qua kênh `HTTPS` đã ẩn danh và có sự đồng thuận của người dùng để huấn luyện lại mô hình học hành vi người chơi và hiệu chỉnh mô hình xếp mức trên người thật; (2) kích hoạt nạp động tệp mô hình phẳng qua `C-ABI` trên bản di động Android cho chế độ `PvP` đối đầu Bot; (3) mở rộng sang thể thức `3` đấu `3` chuyên môn hóa vị trí trên `6` khe thực thể `ECS` đã dự phòng và nghiên cứu mô hình có trạng thái cho các chiến thuật dài hạn; (4) khai thác tính tất định và bản chụp gọn nhẹ của `Simulation Runtime` để phát triển chế độ đối kháng trực tuyến qua mạng theo mô hình đồng bộ đầu vào (*Rollback / Server-Authoritative Netcode*).

---

# TÀI LIỆU THAM KHẢO

[1] D. A. Pomerleau, "Efficient Training of Artificial Neural Networks for Autonomous Navigation," *Neural Computation*, vol. 3, no. 1, pp. 88–97, 1991.

[2] S. Ross, G. J. Gordon, and D. Bagnell, "A Reduction of Imitation Learning and Structured Prediction to No-Regret Online Learning," in *Proceedings of the Fourteenth International Conference on Artificial Intelligence and Statistics (AISTATS)*, PMLR, vol. 15, pp. 627–635, 2011.

[3] P. Briggs and L. Torczon, "An Efficient Representation for Sparse Sets," *ACM Letters on Programming Languages and Systems (LOPLAS)*, vol. 2, no. 1–4, pp. 59–69, 1993.

[4] Microsoft Corporation, "Platform Invoke (P/Invoke) and Type Marshaling — .NET Documentation," *Microsoft Learn*. Địa chỉ truy cập: https://learn.microsoft.com/en-us/dotnet/standard/native-interop/pinvoke (`[MISSING: xác nhận tháng/năm nhóm truy cập tài liệu]`).

[5] W. Eddy (Ed.), "Transmission Control Protocol (TCP)," *Internet Engineering Task Force (IETF)*, RFC 9293, Aug. 2022. Địa chỉ truy cập: https://www.rfc-editor.org/rfc/rfc9293 (`[MISSING: xác nhận tháng/năm nhóm truy cập tài liệu]`).

[6] R. Fielding, M. Nottingham, and J. Reschke (Eds.), "HTTP Semantics," *Internet Engineering Task Force (IETF)*, RFC 9110, Jun. 2022. Địa chỉ truy cập: https://www.rfc-editor.org/rfc/rfc9110 (`[MISSING: xác nhận tháng/năm nhóm truy cập tài liệu]`).

[7] MongoDB, Inc., "Unique and Compound Indexes — MongoDB Manual 8.0," *MongoDB Documentation*. Địa chỉ truy cập: https://www.mongodb.com/docs/v8.0/core/indexes/ (`[MISSING: xác nhận tháng/năm nhóm truy cập tài liệu]`).

[8] L. Breiman, J. H. Friedman, R. A. Olshen, and C. J. Stone, *Classification and Regression Trees*. Monterey, CA: Wadsworth, 1984.

[9] L. Breiman, "Random Forests," *Machine Learning*, vol. 45, no. 1, pp. 5–32, 2001.

[10] F. Pedregosa et al., "Scikit-learn: Machine Learning in Python," *Journal of Machine Learning Research*, vol. 12, pp. 2825–2830, 2011.

---

# PHỤ LỤC

## Phụ lục A. Đặc tả kỹ thuật Thư viện mô phỏng C++20, Hợp đồng `C-ABI` và Hồ sơ tái lập phần Game

### A.1. Quy cách bố cục bộ nhớ của Hợp đồng giao diện nhị phân C (`C-ABI`)

Các cấu trúc trao đổi giữa C++20 và Unity C# trong `core-os-lib/Source/Simulation/SimulationApi.h` sử dụng `#pragma pack(push, 4)` và được khóa bằng `12` lệnh `static_assert`:

- **`Input` (`36 B`, độ lệch `+0..+35`):** `uint32_t buttonCount` (`+0..+3`) và mảng `uint32_t buttonIds[8]` (`+4..+35`).
- **`SimEntityData` (`156 B` mỗi thực thể):** Định danh, tên vai trò, phe sân, trạng thái chạm đất/trên không, hướng nhìn, `8` cờ thành phần (`+0..+79`); tọa độ `position` và kích thước `size` (`+80..+95`); `jumpFrame`, `actionState` (trên bóng mang `lastAct`), `characterIntent` (trên bóng mang `shouldZoomInCamera`) và `velocityIntent` (`+96..+123`); vùng **`union 20 B` tại `+124..+143`** (`SimBallTrajectoryComponentData` cho bóng hoặc `SimCharacterPresentationData { animId, cooldownAction, cooldownRemainMs, cooldownDurationMs, staminaPercent }` cho nhân vật); và `ballGameplayState` tại `+144..+155`.
- **`data` / `NativeSimData` (`4.772 B`):** `status` (`4 B`), `tick` (`8 B`), `entityCount = 4` (`4 B`), mảng `entities[4]` (`624 B`), `matchState` (`28 B`), `rallyState` (`8 B`, chứa `slowMoFramesRemaining` và `spikeContactHeight`) và vùng đệm chẩn đoán `formattedJson[4096]`.

### A.2. Nguyên mẫu các hàm `extern "C"` chính xác theo mã nguồn hiện hành

*(Lưu ý khi hợp nhất với bản `C6`: cần cập nhật lại Phụ lục `A.2` của `C6` theo đúng chữ ký hàm thực tế trong `SimulationApi.h` và `SpikeNativeApi.h` dưới đây.)*

- Vòng đời & bước mô phỏng `60 Hz`: `bool Sim_Initialize(const char* configJsonPath)`, `int32_t Sim_CheckAndResetMatch()`, `data Get_data(Input inputSend)`, `void Sim_Update(float dt)`, `void Sim_Reset()`, `void Sim_Shutdown()`.
- Quản lý chỉ số, thể lực, hướng dẫn & tất định: `int32_t Sim_GetCharacterStats(...)`, `int32_t Sim_SetCharacterStats(uint32_t entityId, float attack, float defense, float speed, float jump)`, `int32_t Sim_SetCharacterStaminaPercent(...)`, `void Sim_SetMultiplierReality(float value)`, `void Sim_SetSlowMotionEnabled(int32_t enabled)`, `void Sim_SeedRandom(uint32_t seed)`, `uint64_t Sim_GetPhysicsTick(void)`, `Sim_GetAttackServeConfigPtr()`, cùng nhóm hàm `Sim_SetTutorialMode(...)`.
- Giao diện bản chụp đầy đủ `API v2` phục vụ kiểm thử: `Sim_GetApiVersion()`, `Sim_GetSnapshotSchemaVersion()`, `Sim_GetSnapshotJson(...)`, `Sim_GetSchemaJson(...)`, `Sim_SetDiagnostics(...)`.

### A.3. Danh mục 12 cảnh Unity, khung tệp `.srf` và hồ sơ tái lập kiểm thử phần Game

*(Vị trí hợp nhất các bảng chi tiết `A.3`, `A.4`, `A.5` và trích lục đầu ra kiểm thử `A.6` từ bản `C6`, kèm bổ sung mã commit chốt, phiên bản MSVC / Android NDK / Unity `6000.5.8f1` và lệnh chạy tái lập.)*

## Phụ lục B. Đặc tả gói tin, cấu hình triển khai và hồ sơ tái lập phần Server

### B.1. Cấu trúc ba bản tin `JSON` (`Start`, `Action`, `End`) và chỉ mục MongoDB

*(Vị trí hợp nhất mẫu gói tin `B.1`, chỉ mục `mongosh` `B.3` và tệp dịch vụ `systemd` `B.4` từ bản `C6`, sau khi đã đồng bộ danh mục mã hành động `Action` giữa Client và Server.)*

### B.2. Cấu hình dịch vụ (đã che thông tin nhạy cảm) và lệnh tái lập kiểm thử `T01`–`T18`

Mọi thông tin địa chỉ máy chủ nội bộ, mật khẩu keystore/MongoDB và khóa xác thực trong `application.properties`, `pve_log_config` và lệnh `curl` minh họa tại Phụ lục B bắt buộc phải được thay bằng ký hiệu giữ chỗ `<VPS_HOST>`, `<DB_PASSWORD>`, `<KEYSTORE_PASSWORD>`, `<API_KEY>`. `[MISSING: bổ sung mã commit kho mã ServerGame và lệnh tái lập 18 kịch bản T01–T18 sau khi Chu Quang Vũ thực thi xong]`.

## Phụ lục C. Cấu hình huấn luyện, kết quả chi tiết và hồ sơ tái lập phần AI

### C.1. Siêu tham số `Random Forest`, cấu hình `selfplay_core_v2.yaml` và `BotProfile`

*(Vị trí hợp nhất thông số cấu hình chi tiết của ba mức `Easy / Medium / Hard`, `18` chỉ số đánh giá kỹ năng và bảng kết quả từng vòng tự học từ Phụ lục C bản `C6`.)*

### C.2. Bộ hạt giống (`seed`) và lệnh dòng lệnh tái lập thực nghiệm AI

Ghi nhận đầy đủ mã commit của kho `ProjectTotNghiep-AI` và nhánh `SpikeMerged`, phiên bản Python `3.11` / `scikit-learn`, các dải hạt giống cố định (ví dụ dải đo `3400000`, xác nhận `3500000`, đối đầu `3600000`, hạt giống chia tập người chơi giả lập `1214`) và lệnh chạy `pytest`, `spike_ai.selfplay`, `run_headless.bat` để hội đồng có thể kiểm tra tái lập độc lập.

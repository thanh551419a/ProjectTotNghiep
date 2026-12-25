# CAO MINH THÀNH
**Lập trình viên C++ & Gameplay | Phát triển Hệ thống Mô phỏng & Vật lý Game**

Hà Đông, Hà Nội | [+84 XXX XXX XXX] | [thanh551419a@gmail.com](mailto:thanh551419a@gmail.com) | [github.com/thanh551419a](https://github.com/thanh551419a) | [Google Play: Volley Ace 2D](https://play.google.com/store/apps/details?id=com.volleyace.sports2d&hl=vi) | linkedin.com/in/cao-minh-thanh

## TÓM TẮT CHUYÊN MÔN
Lập trình viên C++ và Gameplay có kinh nghiệm thực tế ở vai trò Cộng tác viên Phát triển Game tại Viện CDIT (PTIT) và đã phát hành sản phẩm chính thức trên Google Play Store (Volley Ace 2D). Thế mạnh trọng tâm gồm thiết kế kiến trúc hướng dữ liệu (tự xây dựng Sparse-Set ECS bằng C++20), mô phỏng tất định bước thời gian cố định (1.134 us/tick), giải tích vật lý 2D, tự cài đặt bộ giải va chạm AABB và thiết kế kiến trúc OOP rõ ràng trên C++ (Axmol/Cocos2d-x, Native Plugin) lẫn C# (Unity). Nền tảng vững về Cấu trúc dữ liệu & Giải thuật (DSA) và phát triển phần mềm đa ngôn ngữ.

## KỸ NĂNG KỸ THUẬT
- **Ngôn ngữ lập trình:** C++ (C++17/C++20), C#, Python, Java, SQL
- **Gameplay & Kiến trúc:** Sparse-Set ECS, Lập trình hướng đối tượng (OOP), Mô phỏng tất định Fixed-Timestep, Động học giải tích 2D, Tự cài đặt va chạm AABB, Giao tiếp nhị phân C-ABI
- **Game Engine & Thư viện:** Axmol Engine (nhánh C++20 của Cocos2d-x), Unity (Unity 6, Unity 2019.4 LTS)
- **CSDL, Build & Công cụ:** MongoDB, SQL, CMake, Android NDK (ARM64 .so / Windows x64 .dll), Git, Kiểm thử tự động CLI

## DỰ ÁN TIÊU BIỂU
### Volley Ace 2D (The Spike Cross Remastered) — Lõi Mô phỏng C++20 Độc lập Engine & Game Phát hành Google Play
*Kiến trúc sư Lõi C++ & Gameplay | Đã phát hành trên Google Play Store & GitHub* | [Google Play Store (Đã phát hành)](https://play.google.com/store/apps/details?id=com.volleyace.sports2d&hl=vi) | [GitHub Repository](https://github.com/thanh551419a)
- Trực tiếp thiết kế và cài đặt hệ thống Sparse-Set ECS bằng C++20 (ComponentPool<T>), tách biệt vùng lưu trữ trạng thái bền vững ComponentStorage (15 pool) với vùng ý định theo nhịp IntentStorage (3 pool), đạt truy xuất O(1) trên mảng bộ nhớ liền kề.
- Xây dựng vòng lặp mô phỏng tất định 16 bước (FIXED_DT = 1/60 s) độc lập hoàn toàn với Engine hiển thị, đạt độ trễ 1.134 us/tick (~49.605 ticks/s, nhanh gấp 827 lần thời gian thực ở chế độ headless) và tái lập trạng thái chính xác từng bit.
- Thiết kế bộ giải quỹ đạo bóng parabol giải tích (y = ax^2 + bx + c) cho giao bóng, đệm, chuyền hai, 3 chế độ đập bóng, nhảy phát bóng tấn công 2 pha, cơ chế vỡ phòng thủ (guard-break) và nảy sàn 2 giai đoạn; khởi nguồn từ Axmol C++ trước khi đóng gói thành thư viện gốc độc lập.
- Trực tiếp truy vết và xử lý triệt để lỗi kẹt bóng dao động vô hạn trên lưới (do đảo dấu vận tốc liên tục khi AABB bóng còn chồng lấn lưới mỏng) bằng thuật toán kẹp đoạn quét ngang và đẩy thoát theo mặt va chạm Top/Side.
- Xây dựng AI bóng chuyền dựa trên luật (dự đoán điểm rơi parabol, chọn vị trí thủ, phối hợp 3 chạm) và tách bộ đếm nhịp vật lý (_physicsTick) khỏi khung hình hiển thị khi Slow-Motion nhằm chống ghi trùng dữ liệu nhật ký.
- Giám sát kiến trúc OOP tầng hiển thị, kiểm chứng hợp đồng dữ liệu C-ABI (snapshot 4.772 byte, 0 B/tick cấp phát GC) biên dịch ra Windows (.dll) và Android NDK ARM64 (.so), phát hành chính thức lên Google Play Store kèm hệ thống log 3 đầu nhận (HTTPS/MongoDB, TrackingLogSDK, Firebase Analytics).

### Contrast — Game Giải đố Đảo pha Màu sắc & Mô phỏng Quang học Vật lý (Dự án Viện CDIT)
*Lập trình viên Game Chính (phối hợp cùng Game Designer) | C#, Custom AABB Physics, Unity 6 & 2019.4 LTS* | [GitHub: thanh551419a/Contrast](https://github.com/thanh551419a/Contrast)
- Tự xây dựng bộ giải chuyển động và va chạm AABB 2D tất định bằng C# (tắt hoàn toàn Physics2D của Unity) để kiểm soát cơ chế đảo pha màu: xuyên qua bệ cùng màu và va chạm rắn với bệ khác màu.
- Cài đặt thuật toán phân loại chồng lấn sau khi đổi màu (< 50% diện tích tự đẩy thoát theo trục nông nhất MTV; >= 50% kích hoạt trạng thái kẹt crush tất định) và thứ tự kéo nhân vật trên bệ di động (ưu tiên trục Y khi đi lên, trục X khi đi xuống) giúp triệt tiêu hiện tượng trượt bệ.
- Thiết kế toàn bộ kiến trúc phân tầng OOP cho hệ quỹ đạo tham số (Line, Circle/Arc, PingPong), bộ chuẩn hóa JSON màn chơi, công cụ chỉnh sửa màn chơi runtime và buồng mô phỏng thí nghiệm Vân tròn Newton (lambda = B * b / ((k - i) * R)).
- Đảm nhiệm vai trò bảo trì mã nguồn chính, tích hợp gói telemetry doanh nghiệp TrackingLogSDK và trực tiếp xử lý tương thích C# 7.3 / Input / UI khi chuyển đổi dự án từ Unity 6 về Unity 2019.4 LTS, kiểm chứng qua 91 bài test CLI .NET tự động.

## HỌC VẤN
- **Học viện Công nghệ Bưu chính Viễn thông (PTIT), Hà Nội** — Ngành: Công nghệ thông tin | Chứng chỉ Tiếng Anh: TOEIC 555

## KINH NGHIỆM LÀM VIỆC & CỘNG TÁC
### Cộng tác viên Phát triển Game — Viện Công nghệ Thông tin và Truyền thông CDIT (PTIT) (*Hà Nội, Việt Nam*)
- Phát triển mã nguồn cho dự án game hóa các bài thực hành thí nghiệm Vật lý đại học, làm việc trực tiếp cùng Game Designer.
- Chịu trách nhiệm bảo trì mã nguồn chính, đảm bảo tương thích đa phiên bản Unity (Unity 6 / Unity 2019.4 LTS) và tích hợp hệ thống thu thập dữ liệu hành vi TrackingLogSDK.

# CAO MINH THÀNH
**Lập trình viên C++ & Gameplay (Gameplay / C++ Game Programmer)**

Hà Đông, Hà Nội | [+84 XXX XXX XXX] | [thanh551419a@gmail.com](mailto:thanh551419a@gmail.com) | [github.com/thanh551419a](https://github.com/thanh551419a) | [Google Play: Volley Ace 2D](https://play.google.com/store/apps/details?id=com.volleyace.sports2d&hl=vi) | linkedin.com/in/cao-minh-thanh

## TÓM TẮT CHUYÊN MÔN
Lập trình viên C++ & Gameplay có kinh nghiệm cộng tác phát triển game tại Viện CDIT (PTIT) và đã phát hành sản phẩm trên Google Play Store (Volley Ace 2D). Trực tiếp thiết kế và xây dựng từ đầu lõi gameplay C++20 độc lập Engine gồm Sparse-Set ECS, vòng lặp mô phỏng tất định 1.134 us/tick, động học giải tích 2D và bộ giải va chạm AABB tự cài đặt; khởi nguồn trên Axmol (Cocos2d-x C++) và đóng gói thư viện gốc chạy đa nền tảng Windows (.dll) và Android ARM64 (.so).

## KỸ NĂNG KỸ THUẬT
- **Ngôn ngữ:** C++ (C++17/C++20), C#, Python, Java, SQL
- **Gameplay & Hệ thống:** Sparse-Set ECS, Mô phỏng tất định Fixed-Timestep, Vật lý & Quỹ đạo giải tích 2D, Tự cài đặt va chạm AABB & Swept Collision, Kiến trúc OOP, C-ABI Native Plugin
- **Engine, CSDL & Công cụ:** Axmol / Cocos2d-x (C++), Unity (Native Plugin Host), CMake, Android NDK, MongoDB, Git, Kiểm thử tự động CLI

## DỰ ÁN TIÊU BIỂU
### Volley Ace 2D — Lõi Gameplay C++20 ECS Độc lập Engine & Game Bóng chuyền trên Google Play
*Kiến trúc sư Lõi C++ & Gameplay | C++20, Axmol, CMake, Android NDK, C-ABI* | [Google Play Store](https://play.google.com/store/apps/details?id=com.volleyace.sports2d&hl=vi) | [GitHub](https://github.com/thanh551419a)
- Tự tay thiết kế và cài đặt hệ thống Sparse-Set ECS bằng C++20 (ComponentPool<T>), tách biệt ComponentStorage (15 pool bền vững) và IntentStorage (3 pool theo nhịp), tối ưu duyệt mảng liền kề O(1) không cấp phát heap trong vòng lặp.
- Xây dựng pipeline mô phỏng tất định 16 bước (1/60 s) đạt tốc độ 1.134 us/tick (~49.605 ticks/s, gấp 827 lần thời gian thực ở chế độ headless), chạy đồng nhất trên cả client Axmol C++, Windows và Android ARM64.
- Cài đặt bộ giải quỹ đạo bóng parabol giải tích (y = ax^2 + bx + c) cho giao bóng, đệm, chuyền, 3 chế độ đập, nhảy phát bóng 2 pha, nảy sàn 2 giai đoạn và AI dựa trên luật dự đoán điểm rơi phối hợp 3 chạm.
- Truy vết và xử lý triệt để lỗi bóng kẹt dao động vô hạn ở lưới (do đảo dấu vận tốc liên tục khi AABB còn chồng lấn lưới mỏng) bằng thuật toán kẹp đoạn quét ngang và phân xử mặt va chạm Top/Side.
- Kiểm chứng hợp đồng dữ liệu C-ABI phẳng (snapshot 4.772 byte, 0 B/tick GC) tích hợp thư viện C++ (.dll/.so) lên tầng hiển thị để phát hành chính thức trên Google Play Store.

### Contrast — Game Giải đố Va chạm Pha Màu sắc & Mô phỏng Quang học (Dự án Viện CDIT)
*Lập trình viên Gameplay Chính | C#, Custom Zero-Physics2D AABB, Kiến trúc OOP* | [GitHub: Contrast](https://github.com/thanh551419a/Contrast)
- Tắt vật lý có sẵn của Engine để tự xây dựng bộ giải chuyển động và va chạm AABB 2D tất định cho cơ chế đảo pha màu (xuyên qua bệ cùng màu, va chạm rắn với bệ khác màu).
- Cài đặt bộ giải thoát chồng lấn khi đổi màu (< 50% đẩy thoát theo trục nông nhất MTV; >= 50% xử lý kẹt crush) và thứ tự kéo nhân vật trên bệ di chuyển (Y trước khi đi lên, X trước khi đi xuống) chống trượt bệ.
- Thiết kế kiến trúc OOP cho hệ quỹ đạo tham số Line/Circle, mô phỏng thí nghiệm Vân tròn Newton (lambda = B * b / ((k - i) * R)) và 91 bài kiểm thử tự động CLI.

## HỌC VẤN
- **Học viện Công nghệ Bưu chính Viễn thông (PTIT), Hà Nội** — Ngành: Công nghệ thông tin | Tiếng Anh: TOEIC 555

## KINH NGHIỆM CỘNG TÁC
### Cộng tác viên Phát triển Game — Viện Công nghệ Thông tin và Truyền thông CDIT (PTIT) (*Hà Nội*)
- Lập trình lõi gameplay vật lý, bảo trì mã nguồn chính tương thích Unity 6 / Unity 2019.4 LTS và tích hợp TrackingLogSDK cho dự án game hóa bài thực hành Vật lý cùng Game Designer.

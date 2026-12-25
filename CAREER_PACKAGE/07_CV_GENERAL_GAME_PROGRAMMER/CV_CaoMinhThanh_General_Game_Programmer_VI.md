# CAO MINH THÀNH
**Lập trình viên Game (C++ / C# | Gameplay, Vật lý 2D & Kiến trúc Hệ thống)**

Hà Đông, Hà Nội | [+84 XXX XXX XXX] | [thanh551419a@gmail.com](mailto:thanh551419a@gmail.com) | [github.com/thanh551419a](https://github.com/thanh551419a) | [Google Play: Volley Ace 2D](https://play.google.com/store/apps/details?id=com.volleyace.sports2d&hl=vi) | linkedin.com/in/cao-minh-thanh

## TÓM TẮT CHUYÊN MÔN
Lập trình viên Game kết hợp nền tảng C++ hệ thống vững chắc (tự xây Sparse-Set ECS, mô phỏng tất định 60 Hz) và tư duy thiết kế kiến trúc OOP trên C#, có kinh nghiệm thực tế tại Viện CDIT (PTIT) cùng sản phẩm đã phát hành trên Google Play Store (Volley Ace 2D). Có năng lực tự cài đặt động học và va chạm AABB 2D không phụ thuộc vật lý có sẵn của Engine, triển khai thư viện gốc đa nền tảng (.dll/.so), tích hợp telemetry doanh nghiệp và kiểm thử tự động CLI.

## KỸ NĂNG KỸ THUẬT
- **Ngôn ngữ:** C++ (C++17/C++20), C#, Python, Java, SQL
- **Nền tảng Kỹ thuật:** Cấu trúc dữ liệu & Giải thuật (DSA), Sparse-Set ECS, Thiết kế OOP, Mô phỏng tất định, Vật lý giải tích 2D & Tự cài đặt va chạm AABB, Giao tiếp C-ABI
- **Engine, CSDL & Công cụ:** Axmol / Cocos2d-x, Unity (Unity 6 & 2019.4 LTS), MongoDB, CMake, Android NDK, TrackingLogSDK, Firebase Analytics, Git

## DỰ ÁN TIÊU BIỂU
### Volley Ace 2D — Lõi Mô phỏng C++20 Tất định & Game Bóng chuyền Đa nền tảng
*Kiến trúc sư Lõi Gameplay & Hệ thống | C++20, Axmol, C#, Unity 6, Android NDK* | [Google Play Store (Đã phát hành)](https://play.google.com/store/apps/details?id=com.volleyace.sports2d&hl=vi) | [GitHub](https://github.com/thanh551419a)
- Tự xây dựng hệ thống Sparse-Set ECS bằng C++20 (ComponentPool<T>) tách biệt ComponentStorage (15 pool) và IntentStorage (3 pool), vận hành vòng lặp tất định 16 bước đạt 1.134 us/tick (nhanh gấp 827 lần thời gian thực khi chạy headless).
- Giải bài toán quỹ đạo bóng parabol giải tích (y = ax^2 + bx + c), nảy sàn 2 giai đoạn, xét luật, AI theo luật và xử lý dứt điểm lỗi bóng kẹt phản xạ liên tục trên lưới bằng thuật toán kẹp đoạn quét ngang và đẩy thoát mặt Top/Side.
- Giám sát kiến trúc OOP tầng hiển thị và kiểm chứng hợp đồng snapshot C-ABI (4.772 byte, 0 B/tick GC) trên Windows (.dll), Android ARM64 (.so) và Axmol C++, phát hành chính thức lên Google Play Store kèm telemetry 3 đầu nhận.

### Contrast — Game Giải đố Đảo pha Màu sắc & Mô phỏng Vật lý Quang học (Dự án Viện CDIT)
*Lập trình viên Game Chính (làm cùng Game Designer) | C#, Custom AABB Physics, Unity 6 & 2019.4 LTS* | [GitHub: Contrast](https://github.com/thanh551419a/Contrast)
- Tự cài đặt bộ giải va chạm và thoát chồng lấn AABB 2D tất định bằng C# (thay thế Physics2D của Unity) cho cơ chế xuyên/chặn theo pha màu, đẩy thoát MTV khi chồng lấn < 50%, xử lý kẹt >= 50% và kéo nhân vật không trượt trên bệ di động.
- Thiết kế kiến trúc OOP cho hệ quỹ đạo tham số Line/Circle, chuẩn hóa/chỉnh sửa JSON màn chơi runtime và mô phỏng thí nghiệm Vân tròn Newton, kiểm chứng bằng 91 bài test CLI .NET tự động.
- Bảo trì mã nguồn chính tại Viện CDIT, tích hợp OpenUPM TrackingLogSDK và trực tiếp sửa lỗi tương thích C# 7.3 / Input / UI từ Unity 6 về Unity 2019.4 LTS.

## HỌC VẤN
- **Học viện Công nghệ Bưu chính Viễn thông (PTIT), Hà Nội** — Ngành: Công nghệ thông tin | Tiếng Anh: TOEIC 555

## KINH NGHIỆM CỘNG TÁC
### Cộng tác viên Phát triển Game — Viện Công nghệ Thông tin và Truyền thông CDIT (PTIT) (*Hà Nội*)
- Phát triển lõi hệ thống gameplay, đảm bảo tương thích đa phiên bản Unity 6 / 2019.4 LTS và tích hợp telemetry cho dự án game hóa thí nghiệm Vật lý cùng Game Designer.

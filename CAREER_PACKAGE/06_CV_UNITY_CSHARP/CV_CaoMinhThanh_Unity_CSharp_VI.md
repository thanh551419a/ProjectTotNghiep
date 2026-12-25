# CAO MINH THÀNH
**Lập trình viên C# & Unity Gameplay (Kiến trúc OOP & Vật lý 2D)**

Hà Đông, Hà Nội | [+84 XXX XXX XXX] | [thanh551419a@gmail.com](mailto:thanh551419a@gmail.com) | [github.com/thanh551419a](https://github.com/thanh551419a) | [Google Play: Volley Ace 2D](https://play.google.com/store/apps/details?id=com.volleyace.sports2d&hl=vi) | linkedin.com/in/cao-minh-thanh

## TÓM TẮT CHUYÊN MÔN
Lập trình viên Gameplay C# và C++ có kinh nghiệm thực tế ở vai trò Cộng tác viên Phát triển Game tại Viện CDIT (PTIT) và đã phát hành game mobile trên Google Play Store (Volley Ace 2D). Tập trung vào thiết kế kiến trúc OOP rõ ràng, tự cài đặt vật lý va chạm AABB 2D tất định, tích hợp thư viện gốc C++ (.dll/.so) vào Unity, xử lý tương thích đa phiên bản (Unity 6 & Unity 2019.4 LTS) và tích hợp SDK thu thập dữ liệu doanh nghiệp.

## KỸ NĂNG KỸ THUẬT
- **Ngôn ngữ:** C#, C++ (C++17/C++20), Python, Java, SQL
- **Gameplay & Kiến trúc:** Lập trình hướng đối tượng (OOP), Tự cài đặt va chạm AABB & Động học 2D, Sparse-Set ECS, Mô phỏng Fixed-Timestep, Chuẩn hóa dữ liệu JSON
- **Engine, SDK & Công cụ:** Unity (Unity 6, Unity 2019.4 LTS, P/Invoke Native Plugin), Axmol, TrackingLogSDK, Firebase Analytics, MongoDB, Phát hành Android APK/AAB, Git

## DỰ ÁN TIÊU BIỂU
### Contrast — Game Giải đố Pha Màu sắc & Mô phỏng Quang học Vật lý (Dự án Viện CDIT)
*Lập trình viên Game Chính (làm cùng Game Designer) | C#, Unity 6 & 2019.4 LTS, Custom AABB* | [GitHub: thanh551419a/Contrast](https://github.com/thanh551419a/Contrast)
- Tự cài đặt bộ giải chuyển động và va chạm AABB 2D tất định bằng C# (thay thế hoàn toàn Physics2D của Unity) để kiểm soát chính xác cơ chế đảo pha màu (xuyên qua bệ cùng màu, chặn rắn trên bệ khác màu).
- Giải quyết bài toán đổi màu khi đang chồng lấn và đứng trên bệ di động bằng thuật toán phân ngưỡng diện tích (< 50% tự đẩy thoát MTV theo trục nông nhất; >= 50% xử lý kẹt crush) và kéo nhân vật theo hướng di chuyển của bệ (Y trước khi lên, X trước khi xuống).
- Thiết kế kiến trúc phân lớp OOP tách biệt các module quỹ đạo tham số Line/Circle, luồng chỉnh sửa màn chơi runtime, bộ sửa lỗi JSON và mô phỏng thí nghiệm Vân tròn Newton để kiểm thử độc lập qua 91 bài test CLI .NET.
- Đảm nhiệm bảo trì mã nguồn chính, tích hợp gói OpenUPM TrackingLogSDK và trực tiếp sửa lỗi tương thích C# 7.3, Input, UI khi hạ phiên bản từ Unity 6 về Unity 2019.4 LTS.

### Volley Ace 2D — Game Bóng chuyền 2D Đa nền tảng Đã Phát hành trên Google Play Store
*Kiến trúc sư Lõi Mô phỏng & Tích hợp Hệ thống | C++20 Native Plugin, C#, Unity 6, Android AAB* | [Google Play Store](https://play.google.com/store/apps/details?id=com.volleyace.sports2d&hl=vi) | [GitHub](https://github.com/thanh551419a)
- Trực tiếp xây dựng lõi mô phỏng gameplay 60 Hz (Sparse-Set ECS, quỹ đạo bóng parabol giải tích, xử lý dứt điểm lỗi bóng kẹt phản xạ trên lưới, xét luật bóng chuyền và AI theo luật) đạt độ trễ 1.134 us/tick.
- Giám sát thiết kế OOP tầng hiển thị trên Unity, kiểm chứng luồng truyền snapshot nhị phân (4.772 byte, 0 B/tick cấp phát GC) từ thư viện gốc Windows (.dll) và Android ARM64 (.so).
- Triển khai đóng gói Android NDK, giải nén cấu hình JSON từ StreamingAssets, tích hợp hệ thống telemetry 3 đầu nhận (HTTPS/MongoDB, TrackingLogSDK, Firebase Analytics) và phát hành bản AAB lên Google Play Store.

## HỌC VẤN
- **Học viện Công nghệ Bưu chính Viễn thông (PTIT), Hà Nội** — Ngành: Công nghệ thông tin | Tiếng Anh: TOEIC 555

## KINH NGHIỆM CỘNG TÁC
### Cộng tác viên Phát triển Game — Viện Công nghệ Thông tin và Truyền thông CDIT (PTIT) (*Hà Nội*)
- Phối hợp cùng Game Designer phát triển các trò chơi mô phỏng thí nghiệm Vật lý trên Unity C#, bảo trì mã nguồn đa phiên bản Unity 2019.4 LTS / Unity 6 và tích hợp SDK telemetry doanh nghiệp.

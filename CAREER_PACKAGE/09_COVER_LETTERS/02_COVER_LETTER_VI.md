# Thư Ứng Tuyển (Cover Letter) — Tiếng Việt (C++ / Gameplay Programmer)

**Cao Minh Thành**  
Hà Đông, Hà Nội  
Email: thanh551419a@gmail.com | SĐT: [+84 XXX XXX XXX]  
GitHub: https://github.com/thanh551419a  
Google Play (Đã phát hành): https://play.google.com/store/apps/details?id=com.volleyace.sports2d&hl=vi  

Kính gửi Bộ phận Tuyển dụng & Đội ngũ Kỹ thuật **[Tên Công ty / Studio]**,

Tôi viết thư này để ứng tuyển vị trí **[Lập trình viên C++ Game / Gameplay Programmer / Fresher-Junior Game Developer]** làm việc tại khu vực Hà Nội. Hiện tôi đang theo học ngành Công nghệ thông tin tại Học viện Công nghệ Bưu chính Viễn thông (PTIT), tham gia phát triển game với vai trò Cộng tác viên tại Viện CDIT, đồng thời đã phát hành chính thức tựa game bóng chuyền 2D **Volley Ace 2D** trên Google Play Store.

Điểm khác biệt trong quá trình làm dự án của tôi là ưu tiên tự chủ hoàn toàn phần lõi tính toán gameplay, vật lý 2D và cấu trúc dữ liệu:

1. **Thiết kế lõi mô phỏng C++20 độc lập Engine (*Volley Ace 2D*):** Khởi đầu từ **Axmol Engine (nhánh C++20 của Cocos2d-x)**, tôi tự thiết kế kiến trúc **Sparse-Set ECS (`ComponentPool<T>`)** tách biệt vùng trạng thái bền vững (`ComponentStorage` — 15 pool) và vùng ý định theo nhịp (`IntentStorage` — 3 pool). Vòng lặp mô phỏng tất định 16 bước (60 Hz) đạt độ trễ **1.134 µs/tick** (nhanh gấp 827 lần thời gian thực khi chạy headless). Tôi trực tiếp giải bài toán quỹ đạo bóng parabol giải tích, AI theo luật, xử lý dứt điểm lỗi bóng kẹt phản xạ vô hạn trên lưới mỏng và biên dịch thư viện gốc (`.dll` / Android NDK `.so`) để đưa game lên Google Play Store.
2. **Tự xây vật lý AABB 2D & Làm việc trong quy trình thực tế tại Viện CDIT (*Contrast*):** Phối hợp trực tiếp cùng Game Designer trong dự án game hóa bài thực hành Vật lý quang học (*Vân tròn Newton*), tôi chủ động tắt vật lý hộp đen của Engine để tự viết bộ giải va chạm AABB 2D, xử lý thoát chồng lấn khi đảo pha màu (`< 50%` đẩy thoát MTV, `>= 50%` kẹt crush) và chống trượt trên bệ di động; đồng thời bảo trì mã nguồn chính tương thích cả Unity 6 lẫn Unity 2019.4 LTS và tích hợp gói telemetry doanh nghiệp `TrackingLogSDK`.

Thế mạnh lớn nhất mà tôi tự tin bảo vệ trong các bài kiểm tra đầu vào là **nền tảng C++, Cấu trúc dữ liệu & Giải thuật (DSA), tư duy hướng đối tượng (OOP) và toán vật lý Gameplay 2D**. Tôi rất mong có cơ hội thực hiện bài test kỹ thuật và trao đổi trực tiếp cùng Quý Công ty tại Hà Nội.

Trân trọng cảm ơn Quý Công ty đã dành thời gian xem xét hồ sơ!

Trân trọng,  
**Cao Minh Thành**

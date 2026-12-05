# Thuật ngữ / Terms

Mỗi khái niệm một cách gọi, dùng thống nhất trong văn bản, bảng và nhãn hình. Thêm dòng khi đặt tên cho một khái niệm mới; sinh viên quyết định tên dùng.
One name per concept, used the same way in the text, tables and figure labels. Add a row when a new concept is named; the student decides which name to use.

*(Ghi chú: Các dòng dưới đây là đề xuất ban đầu rút từ mã nguồn dự án để 3 thành viên giữ thống nhất; nhóm có thể sửa lại tên gọi tiếng Việt muốn dùng trước khi viết chương đầu tiên.)*

| Dùng / Use | Không dùng / Avoid | Nghĩa, ghi chú / Meaning, note |
|---|---|---|
| Lõi mô phỏng (Simulation Runtime) | Engine vật lý, Game Core chung chung | Thư viện C++20 độc lập engine (`core-os-lib/Source/`) thực thi mô phỏng trận đấu theo nhịp cố định |
| Kiến trúc Thực thể – Thành phần – Hệ thống (ECS) | Mô hình hướng đối tượng lai | Kiến trúc tách dữ liệu (`ComponentPool` dạng sparse-set) khỏi hành vi xử lý (`System`) |
| Ý định hành động (`Intent` / `CharacterIntent`) | Lệnh điều khiển trực tiếp | Tầng trung gian biểu diễn hành động mong muốn từ người chơi, AI hoặc bản phát lại trước khi hệ thống kiểm tra tính hợp lệ |
| Trạng thái có thẩm quyền (Authoritative State) | Trạng thái thật, State chuẩn | Trạng thái trận đấu/thực thể do lõi mô phỏng hoặc máy chủ quyết định duy nhất |
| Phân mảnh trận đấu (`Chunk`) | Phòng chơi (Room) khi nói về bộ nhớ ECS | Đơn vị dữ liệu cục bộ của một trận đấu độc lập trong `ComponentStorage` |
| Hợp đồng giao diện nhị phân C (`C-ABI`) | Cầu nối DLL chung chung | Giao diện `extern "C"` đóng gói `#pragma pack(4)` (`36B` đầu vào, `156B` thực thể, `4772B` bản chụp) |
| Bản chụp trạng thái (`Snapshot`) | Gói tin hình ảnh | Cấu trúc dữ liệu trạng thái xuất từ lõi C++ sang Unity (`NativeSimData`) hoặc JSON (`SimSnapshot`) |
| Tầng trình diễn (Presentation Layer) | Tầng giao diện UI đơn thuần | Ứng dụng khách Unity 6 chỉ nhận bản chụp trạng thái để hiển thị hình ảnh, âm thanh, camera và thu thập đầu vào |
| Pha bóng (`Rally`) | Hiệp đấu, Lượt đánh | Chuỗi chạm bóng liên tiếp từ lúc giao bóng (`stateFrame = -1`) đến khi bóng chạm sàn hoặc phạm lỗi |
| Nhịp mô phỏng (`Tick`) | Khung hình render (`Frame`) | Một bước cập nhật xác định của lõi mô phỏng ở tần số cố định `60 Hz` (`dt = 1/60 s`) |
| Tái diễn tất định từ nhật ký thao tác (Deterministic Action-Log Replay) | Gửi log rút gọn chung chung | Cơ chế chỉ gửi chuỗi thao tác người chơi về máy chủ VPS, sau đó chạy lại trên lõi C++20 không đầu để tái tạo 100% trạng thái và đặc trưng huấn luyện AI |
| Hệ thống hậu phương luồng kép (Dual-Stream Backend) | Server lưu log đơn thuần | Kiến trúc tách luồng thống kê hành vi người dùng (Firebase) và luồng lưu trữ tài khoản kèm nhật ký thao tác trận đấu (VPS tự thuê), hợp nhất trên Dashboard quản trị |

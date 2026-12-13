# Quy ước hình / Figure conventions

Quy ước chung cho mọi hình trong đồ án, đặt trước khi vẽ hình đầu tiên và áp dụng thống nhất cho toàn bộ sơ đồ kỹ thuật và khung giữ chỗ ảnh chụp màn hình sản phẩm.

| Mục / Item | Quy ước / Convention |
|---|---|
| Công cụ cho từng loại hình / Tool for each kind of figure | Sơ đồ kiến trúc, luồng xử lý, UML (Deployment, Activity, Class, Sequence, State Machine): **Visual Paradigm** qua MCP (`DATN_SpikeCross.vpp`), xuất ảnh PNG độ phân giải cao (`scale = 2`). Ảnh giao diện sản phẩm và hiệu ứng gameplay: **Ảnh chụp Game View thời gian chạy thực tế (`1920 × 1080`, Play Mode)** thu thập trực tiếp từ dự án Unity 6 qua `unityMCP` và ghép thành hình tổng hợp có nhãn phụ Tiếng Việt `(a)–(d)`. Biểu đồ Ca sử dụng (Use Case `UCTQ`): giữ nguyên hiện trạng, không vẽ mới hoặc chỉnh sửa. |
| Tệp dự án nguồn / Editable project file | `docs/diagrams/DATN_SpikeCross.vpp` (đồng bộ với `C:\Users\thanh\Documents\VPProjects\DATN.vpp`) |
| Phông, cỡ chữ khi in / Font, printed text size | Trong sơ đồ Visual Paradigm: `Arial 11–12 pt`; chính văn Word: `Times New Roman 13 pt` (khổ A4, lề trái 3,0 cm, phải 2,0 cm, trên 2,5 cm, dưới 3,0 cm theo profile PTIT) |
| Độ rộng khi in / Printed widths | Tối đa `15,5–16,0 cm` (vừa vùng in `16,0 cm` của trang A4) |
| Màu và nghĩa của từng màu / Each color and its meaning | Xanh dương nhạt (`#EAF2FB` / viền `#1E4E79`): Tầng trình diễn & Meta Unity C# đã triển khai; Xanh lá nhạt (`#E8F5E9` / viền `#1B5E20`): Lõi mô phỏng C++20 ECS đã triển khai; Vàng kem (`#FFF8E1` / viền `#8D6E00`): Phân hệ Server / Trạng thái trung gian; Tím nhạt (`#F3E5F5` / viền `#6A1B9A`, nét đứt cho luồng đề xuất): Phân hệ AI Training & Giao diện tích hợp đề xuất; Đỏ nhạt (`#FFEBEE` / viền `#B71C1C`): Trạng thái khóa / lỗi / kết thúc. |
| Ký hiệu / Notation | Giữ nguyên tên lớp, hàm, hằng số và kiểu dữ liệu gốc trong mã nguồn (`SimulationRuntime`, `ComponentStorage`, `Get_data`, `NativeSimData`); nhãn giải thích và tiêu đề bằng tiếng Việt; quy đổi tọa độ `80 px = 1,00 m`, mặt sàn `MIN_Y = 265,0 px`, tâm lưới `NET_X = 1370,0 px`. |
| Tên loại hình trong chú thích / Name of each kind in captions | `Hình <chương>.<số>. <Tên hình>` đặt căn giữa bên dưới hình; `Bảng <chương>.<số>. <Tên bảng>` đặt bên trên bảng. |
| Nơi để tệp ảnh xuất / Exported image directory | Biểu đồ kỹ thuật: `docs/diagrams/BD01_*.png` .. `BD10_*.png`; Ảnh chụp màn hình gốc `1920 × 1080`: `docs/screenshots/raw/SC01_*.png` .. `SC17_*.png`; Hình ghép chèn vào báo cáo: `docs/screenshots/composites/FIG01_*.png` .. `FIG05_*.png` (chi tiết tại `docs/screenshots/SCREENSHOT_MANIFEST.md`). |

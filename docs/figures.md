# Quy ước hình / Figure conventions

Quy ước chung cho mọi hình trong đồ án, kế thừa thống nhất từ bộ biểu đồ và hình chụp đã xây dựng trong bản báo cáo `C6` để phục vụ giai đoạn hợp nhất.

| Mục / Item | Quy ước / Convention |
|---|---|
| Công cụ cho từng loại hình / Tool for each kind of figure | Sơ đồ kiến trúc, luồng xử lý, UML (biểu đồ triển khai, biểu đồ hoạt động, biểu đồ lớp, biểu đồ tuần tự, biểu đồ trạng thái, biểu đồ thành phần): **Visual Paradigm** (`Tài liệu/SoDo_Va_HoSo_DoAn/diagrams/DATN_SpikeCross.vpp`), xuất PNG độ phân giải cao (`scale = 2`). Ảnh giao diện sản phẩm: ảnh chụp runtime `1920 × 1080` từ Unity 6 ghép thành hình tổ hợp có nhãn phụ `(a)–(d)`. Biểu đồ ca sử dụng (`UCTQ`, `Hình 3.2`, `Hình 3.3`): giữ nguyên hiện trạng từ bản `C6`. |
| Phông, cỡ chữ khi in / Font, printed text size | Trong sơ đồ kỹ thuật: `Arial 10–12 pt` (không nhỏ hơn `8 pt`); chính văn báo cáo: `Times New Roman 13 pt` trên khổ A4 (lề trái `3,0 cm`, phải `2,0 cm`, trên `2,5 cm`, dưới `3,0 cm` theo profile cộng đồng PTIT). |
| Độ rộng khi in / Printed widths | Tối đa `15,5–16,0 cm` (vừa khít vùng in ngang `16,0 cm` của trang A4). |
| Màu và nghĩa của từng màu / Each color and its meaning | Xanh dương nhạt (`#EAF2FB` / viền `#1E4E79`): Tầng trình diễn Unity 6 C#; Xanh lá nhạt (`#E8F5E9` / viền `#1B5E20`): Thư viện mô phỏng C++20 ECS; Vàng kem (`#FFF8E1` / viền `#8D6E00`): Phân hệ Server thu thập nhật ký; Tím nhạt (`#F3E5F5` / viền `#6A1B9A`, nét đứt cho luồng đề xuất/đang đồng bộ): Phân hệ huấn luyện AI & luồng phân phối mô hình; Đỏ nhạt (`#FFEBEE` / viền `#B71C1C`): Trạng thái khóa / lỗi / kết thúc. |
| Ký hiệu / Notation | Giữ nguyên định danh lớp, hàm, hằng số gốc trong mã nguồn (`SimulationRuntime`, `ComponentStorage`, `Get_data`, `NativeSimData`, `CharacterIntent`); chú giải bằng tiếng Việt theo `docs/terms.md`; ẩn địa chỉ IP nội bộ và khóa bí mật bằng `<VPS_HOST>`, `<API_KEY>`. |
| Tên loại hình trong chú thích / Name of each kind in captions | Dùng thống nhất: `Biểu đồ triển khai`, `Biểu đồ hoạt động`, `Biểu đồ lớp`, `Biểu đồ tuần tự`, `Biểu đồ trạng thái`, `Biểu đồ thành phần`, `Biểu đồ ca sử dụng`. Chú thích hình `Hình <chương>.<số>. <Tên hình>` đặt dưới hình; chú thích bảng `Bảng <chương>.<số>. <Tên bảng>` đặt trên bảng. |
| Vị trí tệp nguồn và ảnh xuất / Source and output paths | Biểu đồ gốc: `Tài liệu/SoDo_Va_HoSo_DoAn/diagrams/` (`BD01`–`BD10`); Ảnh chụp giao diện: `Tài liệu/SoDo_Va_HoSo_DoAn/screenshots/composites/` (`FIG01`–`FIG05`) và bộ hình phần Server/AI trong `report/BaoCao_DoAn/C6_BAO_CAO_DO_AN_TOT_NGHIEP_SPIKE_CROSS 1.docx`. |

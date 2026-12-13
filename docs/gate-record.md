## Kết quả máy kiểm / Script findings

<!-- script-findings:start -->
Ngày chạy: 2026-12-13 · Commit: 169f04c9 · Trường: Học viện Công nghệ Bưu chính Viễn thông (PTIT)
Gate đã chạy: structure

Kết quả máy chỉ là ứng viên để đọc lại, không phải kết luận. / Script findings are candidates, not verdicts.

Tổng: 0 (cao 0, vừa 0, thấp 0)

### Bố cục / Structure: 0
<!-- script-findings:end -->


## Biên bản rà soát học thuật 5 cổng (Tự kiểm cùng phiên — Same-Session Self-Check)

- **Ngày rà soát:** `2026-12-13`
- **Hình thức rà soát:** Tự kiểm cùng phiên (`Same-session self-check` theo Quy tắc 7 của `bachelor-thesis-review`; khuyến nghị chạy thêm một phiên độc lập sau khi hợp nhất phần viết của thành viên AI và số đo VPS của thành viên Server).
- **Phạm vi đã rà:** `thesis/00-front-va-mo-dau.md` .. `thesis/05-chuong-5-kiem-thu-ket-luan-phu-luc.md`, tệp xuất bản `BAO_CAO_DO_AN_TOT_NGHIEP_SPIKE_CROSS.docx`, `evidence/claims.csv` (`67` dòng), `docs/diagrams/DATN_SpikeCross.vpp` (`BD01`–`BD10` + `UCTQ` giữ nguyên).

| Gate | Mức độ | Vị trí | Phát hiện & Trạng thái xử lý | Quyết định của sinh viên (để trống cho tác giả) |
|---|---|---|---|---|
| Gate 1 (Honesty) | High (Chủ đích trung thực) | `Bảng 1.1`, `Bảng 5.1`, `Bảng 5.2`, `Bảng 5.3` | Còn `22` ô đánh dấu `[MISSING: ...]` (gồm `3` ô họ tên/MSSV thành viên nhóm, `1` ghi chú nhật ký FPS trên điện thoại vật lý nếu hội đồng yêu cầu, và `18` ô kết quả chạy thực tế `T01`–`T18` vốn đang để `[điền]` trong `BaoCaoDoAn.md`). Giữ nguyên đánh dấu để không tự bịa số liệu. | |
| Gate 1 (Honesty) | Medium | `evidence/claims.csv:2..68` | Toàn bộ `67` thông số kỹ thuật đã gắn đúng tệp nguồn tồn tại trên đĩa (`0` lỗi đường dẫn), cột `verified` được để trống đúng quy định để sinh viên tự kiểm tra và ghi ngày xác nhận. | |
| Gate 2 (Logic) | Info / Đạt | Mở đầu `2.1` $\rightarrow$ Chương `3, 4, 5` $\rightarrow$ Kết luận | Bốn mục tiêu đề tài đều có phương pháp ở Chương 2–4, bằng chứng kiểm chứng ở Chương 5 và đối chiếu khép kín tại `Bảng 5.4`; phân biệt nhất quán tính năng đã triển khai, nguyên mẫu đang đồng bộ và kiến trúc đề xuất (`.srf`, HTTPS). | |
| Gate 3 (Structure) | Đạt (`0` cảnh báo) | Toàn bộ `6` tệp nguồn & `.docx` | `0` lỗi cấu trúc; mọi mục chia tiểu mục đều có `>= 2` tiểu mục; giữ nguyên `100%` nội dung ca sử dụng (`UCTQ`) và các đề mục trống chờ hợp nhất của thành viên AI (`2.3`, `3.3`, `4.3.1..4/6..7`, `5.3`, `Kết luận 3`, `Phụ lục C`). | |
| Gate 4 (Format) | Đạt (`0` cảnh báo) | `BAO_CAO_DO_AN_TOT_NGHIEP_SPIKE_CROSS.docx` | Khổ A4 (`21,0 x 29,7 cm`), lề PTIT (`T=2,5; B=3,0; L=3,0; R=2,0 cm`), `Times New Roman 13 pt`, giãn dòng `1,3`; `10` khung giữ chỗ ảnh chụp màn hình để trống hoàn toàn (`Hình 1.1..1.10`), `10` biểu đồ Visual Paradigm độ phân giải cao (`Hình 1.11`, `3.1`, `4.1..4.8`), `17` bảng đánh số theo chương, `0` mã Markdown/LaTeX thô sót lại. | |
| Gate 5 (Style) | Đạt (`0` cảnh báo cao/vừa) | Toàn bộ văn bản | Đã loại bỏ toàn bộ từ tâng bốc/khẩu ngữ (`0` lỗi hype/chat/slop), dùng thống nhất bảng thuật ngữ `docs/terms.md` và tên gọi biểu đồ (`biểu đồ triển khai`, `biểu đồ hoạt động`, `biểu đồ lớp`, `biểu đồ tuần tự`, `biểu đồ trạng thái`, `biểu đồ ca sử dụng`). | |

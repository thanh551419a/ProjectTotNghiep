# DANH SÁCH CÁC VẤN ĐỀ CẦN CHỦ SỞ HỮU QUYẾT ĐỊNH (`08_PENDING_USER_DECISIONS.md`)

Tài liệu này theo dõi trạng thái toàn bộ các quyết định của Chủ sở hữu sau khi hoàn tất hợp nhất 3 nguồn báo cáo (`MASTER`, `AI_NEW`, `SERVER_NEW`).

---

## I. CÁC HẠNG MỤC ĐÃ ĐƯỢC CHỦ SỞ HỮU XÁC NHẬN VÀ ĐỒNG BỘ XONG (`RESOLVED`)

Theo xác nhận trực tiếp của Chủ sở hữu (*"đã chạy VPS và phương thức gửi là HTTPS"* $\rightarrow$ *"sửa cho tôi"*), **`5` hạng mục dưới đây (`29` vị trí văn bản/bảng)** đã được cập nhật đồng bộ vào `THESIS_MERGE_OUTPUT/merged/BAO_CAO_MERGED.md` và `BAO_CAO_MERGED.docx` (`166` trang):

1. **`DEC-C01` [ĐÃ XỬ LÝ] — Đồng bộ Nội dung chung với kiến trúc `HTTPS POST /api/v1/logs` cổng `8443`, mô hình `match.<user_id>.<match_id>` trên MongoDB `8.0.38`, cơ chế `HTTP 503` và kết quả kiểm thử `T01`–`T17` trên VPS Ubuntu `24.04` (`SERVER_NEW`):**
   - Đã cập nhật tại `TÓM TẮT NỘI DUNG ĐỒ ÁN`, `PHÂN CÔNG CÔNG VIỆC`, `MỞ ĐẦU` (`MT2`, `Phạm vi`), `Bảng 1.3`, `Mục 3.4.2 (Bảng 3.9)`, `Mục 3.4.3 (Bảng 3.11)`, `Mục 4.4.1 (Ranh giới 3 & 4)`, `Mục 5.4.1 & Bảng 5.16 (MT2, MT4)`, `Mục 5.4.2 (Hạn chế #1 & #2)`, `Mục 5.5` và `KẾT LUẬN VÀ HƯỚNG PHÁT TRIỂN` (`Mục 2`, `Mục 4`, `Hướng phát triển #1`).
2. **`DEC-C02` [ĐÃ XỬ LÝ] — Đồng bộ Nội dung chung với kết quả thực nghiệm AI mới ngày `15/12/2026` (`AI_NEW`):**
   - Đã cập nhật tỷ lệ điểm người chơi giả lập sau cân bằng `Easy / Medium / Hard` (`79,1% / 68,2% / 22,8%`), mức thứ tư `Bot Expert` (`81,7%`–`83,9%`), kiểm chứng `20` trận Firebase qua `ReplayRunner` và kết quả mô hình xếp mức `Random Forest` (`Macro-F1 = 0,699`, lệch hai mức `0,33%`, giảm từ `0,851` trước cân bằng) tại `TÓM TẮT`, `PHÂN CÔNG`, `MỞ ĐẦU`, `Bảng 1.3`, `4.4.1`, `5.4.1 & Bảng 5.16`, `5.4.2` và `KẾT LUẬN Mục 3 & 4`.
3. **`DEC-H01` [ĐÃ XỬ LÝ] — Đồng bộ hai thông số cũ còn sót trong Mục `3.2.1` (`Bảng 3.4` và `Bảng 3.5`):**
   - Đã sửa `FR-S3` thành *"Frame là số nguyên không âm"* (khớp `Packet.java: frame < 0` và đoạn văn dẫn) và `NFR-S2` thành *"(hiện 1 MB)"* (khớp `MAX_BODY = 1_048_576` trong `LogApiServer.java` và toàn bộ Chương 3–5).
4. **`DEC-M01` [ĐÃ XỬ LÝ] — Đồng bộ chữ `"kênh HTTPS"` tại Mục `5.3.3` và cột trạng thái Server tại `Phụ lục A.3 — Bảng A.2`:**
   - Đã sửa *"kênh TCP tới máy chủ Java ở mục 4.2"* $\rightarrow$ *"kênh HTTPS tới máy chủ Java ở mục 4.2"* tại `5.3.3`, và cập nhật cột 4 của `Bảng A.2` (`Slide, Serve, SpikeLight/Medium/Strong, PrepareAttackServe, LaunchAttackServe`) sang trạng thái `"Đã hỗ trợ"` theo `ServerGame @ 7bd60ce`.
5. **`DEC-L01` [ĐÃ XỬ LÝ] — Bổ sung khoảng trắng sau dấu chấm tại Mục `2.1.3` (`.Do` $\rightarrow$ `. Do`).**
6. **`DEC-TERM` [ĐÃ XỬ LÝ] — Đồng nhất toàn bộ `12` nhóm thuật ngữ phần Game sang thuật ngữ tiếng Anh chuyên ngành (`103` vị trí) và bổ sung bảng giải nghĩa `29` chữ viết tắt + `21` thuật ngữ tiếng Anh chuyên ngành ở đầu báo cáo (`DANH MỤC KÍ HIỆU, CHỮ VIẾT TẮT VÀ THUẬT NGỮ TIẾNG ANH`):**
   - Chi tiết đối chiếu và kiểm chứng `0` từ đồng nghĩa cũ còn sót tại `review/09_GAME_TERMINOLOGY_AUDIT.md` và `docs/terms.md`.

---

## II. CÁC VẤN ĐỀ CÒN LẠI CẦN THÀNH VIÊN / CHỦ SỞ HỮU XỬ LÝ TRƯỚC KHI NỘP BẢN CUỐI (`OPEN`)

Các mục dưới đây liên quan đến **kết quả log thực nghiệm của thành viên Server**, **hình vẽ gốc**, **thông tin hành chính/xác nhận cá nhân `[MISSING]`** hoặc **chuẩn hóa từ vựng phần Game** (AI tuyệt đối không tự bịa log hay tự điền chữ ký xác nhận thay sinh viên):

### 1. Mức `CRITICAL` / `HIGH` (Bắt buộc rà soát trước khi in nộp Hội đồng)

- **`DEC-C03` [CRITICAL] — Dán lại đúng chuỗi JSON phản hồi thực tế của kịch bản `T08` và vế `404` của `T12` trong `Bảng 5.3` (Mục `5.2.1`):**
  - Dòng **`T08`** (*"Frame lặp trong cùng gói; gói quá 1000 frame"*) hiện vẫn đang giữ nguyên chuỗi Chu Quang Vũ dán nhầm từ trường hợp mảng rỗng (`"Data cua goi Action phai la mang frame, khong rong"`), chưa khớp thông báo thật của `Packet.java` (`"Frame bi lap trong cung goi: ..."` và `"Qua 1000 frame trong mot goi"`).
  - Dòng **`T12`** (*"Gửi GET tới endpoint nhận log; gọi đường dẫn không tồn tại"* $\rightarrow$ `405; 404`) hiện mới dán phản hồi `405`, thiếu phản hồi `404` (`"Khong tim thay duong dan"`).
  - **Hành động:** Nhờ Chu Quang Vũ chạy lại `2` lệnh `curl` này trên VPS và gửi chuỗi JSON thực tế để thay vào `Bảng 5.3`.
- **`DEC-H02` [HIGH] — Sửa chữ `cổng 84430` $\rightarrow$ `cổng 8443` và tắt nền lưới trên ảnh `Hình 4.8` (`merged/assets/srv_image4.png`, Mục `4.2.1`):**
  - Khối trung tâm trong ảnh đang gõ thừa số `0` (`cổng 84430`, vượt giới hạn cổng `65535`). Chỉ cần xuất lại đúng tệp `srv_image4.png` rồi biên dịch lại `.docx`.
- **`DEC-H03` [HIGH] — Điền các trường thông tin hành chính và xác nhận cá nhân còn gắn thẻ `[MISSING]` + ký `docs/sign-off.md`:**
  1. **Mã lớp chính thức** của Chu Quang Vũ (`B22DCCN911`) và Lại Duy Đông (`B22DCCN216`) trên Bìa chính & Bìa phụ.
  2. **Tên phiên bản model Claude chính xác** (`Claude Opus 4.5 / 4.6`, kiểm tra lại chuỗi `"Opus 5.5"` trong bản AI của Đông) và câu xác nhận tự đọc/chạy lại phép thử của Vũ & Đông tại `KHAI BÁO SỬ DỤNG AI`, đầu `Chương 5`, cùng cột cuối `docs/ai-log.md`.
  3. **Tháng/năm truy cập** cho `4` tài liệu trực tuyến `[4]`–`[7]` ở `TÀI LIỆU THAM KHẢO` và **`2` đoạn nhận định đóng góp / tổng kết của tập thể nhóm** ở `Mở đầu Mục 5` và `Kết luận Mục 4`.

### 2. Mức `MEDIUM` / `LOW` (Tinh chỉnh hoàn thiện tùy chọn)

- **`DEC-M02` [MEDIUM] — Ba điểm nhỏ trong phần Server (`Bảng 3.7` bổ sung chữ *"mảng các frame thao tác"*; `Phụ lục B.4/B.5/B.7` đồng bộ cờ `-Xmx512m` & xóa chữ lặp `Packet`; `Phụ lục B.3` ẩn nốt tiền tố UID trong `match_id` nếu cần).**
- **`DEC-M03` & `DEC-L02..L04` [LOW] — Rút gọn giao thoa nhẹ giữa `Bảng 2.2` và `Bảng 3.10`; bỏ câu chú thích phạm vi nội bộ trong ngoặc ở giữa `4.3.5`; tách tham chiếu `Hình 4.22` / `Hình 4.23` ở mục Khai báo AI.**

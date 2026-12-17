# GIAI ĐOẠN 1 — XÁC ĐỊNH NGUỒN TÀI LIỆU VÀ BẢN ĐỒ ÁNH XẠ NỘI DUNG (`01_SOURCE_MAPPING.md`)

## 1. Xác định đường dẫn thực tế và kiểm chứng nội dung ba nguồn tài liệu

Quá trình tìm kiếm trong workspace và kiểm chứng nội dung thực tế (đối chiếu cấu trúc đoạn văn, ô bảng, mã băm SHA-256 của tệp nén và toàn bộ tệp ảnh nhúng, không chỉ dựa vào tên tệp hoặc thời gian chỉnh sửa) xác định ba nguồn tài liệu chuẩn như sau:

| Ký hiệu nguồn | Đường dẫn tuyệt đối trong Workspace | Dung lượng | SHA-256 (16 ký tự đầu) | Xác minh nội dung thực tế |
|---|---|---:|---|---|
| **`MASTER`** | `y:/Learn/ProjectTotNghiep/report/BaoCao_DoAn/C11_BAO_CAO_DO_AN_TOT_NGHIEP_SPIKE_CROSS.docx` | `12,409,832 B` | `ede41b100436e630` | Quyển báo cáo tổng hợp chính do Chủ sở hữu chỉnh sửa (`981` đoạn văn, `76` bảng Word, `37` tệp ảnh nhúng trùng khít `100%` SHA-256 với `report/BaoCao_DoAn/c8_assets/`). Đối chiếu mức ký tự giữa `C11.docx` và `C11.md` phát hiện **14 chỉnh sửa trực tiếp trên Word** của Chủ sở hữu (chuẩn hóa thuật ngữ *Re-simulation* / *Headless Re-simulation* / *Replay*, bổ sung lập luận thiết kế parabol dạng đỉnh ở Mục `2.1.2`, sửa căn thức Công thức `(2.4)`, mở rộng mô tả `SimMath` / `SIM_BUILD_DLL` ở Mục `2.1.3`, cập nhật mô tả `FR-S6` và tiêu đề `3.2.3`). Toàn bộ `14` chỉnh sửa này đã được đồng bộ `100%` (`0` dòng sai lệch) vào bản nền chuẩn trước khi so sánh và merge. |
| **`AI_NEW`** | `y:/Learn/ProjectTotNghiep/Tài liệu/Tài liệu phần AI và Server/AI.zip` *(giải nén: `C6_MD_Assets/`)* | `23,057,760 B` | `d219e4b25fb35cc4` | Quyển báo cáo đầy đủ trên máy local của thành viên phụ trách AI (Lại Duy Đông), đặt tên thư mục gốc là `C6_MD_Assets/`. Gồm `10` tệp Markdown phân rã (`00_FRONT_MATTER.md` → `09_PHỤ_LỤC.md`), `C6_FULL.md`, `README.md` và `43` ảnh (`assets/media/image1.png`..`image43.png`). Kiểm tra đối chiếu dòng xác nhận nội dung ghép của `00`..`09` **trùng khớp 100%** với `C6_FULL.md` → tuân thủ Mục 13, chỉ đọc các tệp phân rã `00`..`09`, không đọc `C6_FULL.md`. |
| **`SERVER_NEW`** | `y:/Learn/ProjectTotNghiep/Tài liệu/Tài liệu phần AI và Server/Server.zip` *(giải nén: `Server_MD_Assets/`)* | `442,168 B` | `eae56a131a295cd0` | Bản báo cáo riêng của thành viên phụ trách Server (Chu Quang Vũ), trích xuất từ `BaoCaoDoAn(3).docx` theo `README.md`. Gồm `5` tệp Markdown phân rã (`02_CHUONG_2_SERVER.md` → `06_PHU_LUC_B.md`), `Server_FULL.md`, `README.md` và `7` ảnh (`assets/media/image1.png`..`image7.png`). Kiểm tra đối chiếu dòng xác nhận nội dung ghép `02`..`06` **trùng khớp 100%** với `Server_FULL.md` → chỉ đọc các tệp phân rã `02`..`06`, không đọc `Server_FULL.md`. |

### Nhận diện lịch sử phân nhánh giữa ba tài liệu

- **`MASTER` (`C11.docx`)**: Là nhánh mới nhất của phần **Game**, **Kiến trúc tổng thể** và **Nội dung chung** (đã qua các đợt chuẩn hóa `C7 → C8 → C9 → C10 → C11` và chỉnh sửa tay của Chủ sở hữu), trong khi phần **Server** vẫn giữ kiến trúc `Raw TCP :9000` giai đoạn đầu và phần **AI** là bản tóm lược từ đợt `C8`–`C11`.

- **`AI_NEW` (`AI.zip`)**: Được tách nhánh từ một bản báo cáo nhóm sớm hơn (tương đương nhánh `C6`/`C7` trước khi phần Game nâng cấp lên `C8`–`C11`, thể hiện qua phần Server trong `AI_NEW` vẫn là bản `TCP :9000` kèm `6` ảnh chụp mã lệnh `image38.png`..`image43.png` ở `Phụ lục B`), nhưng chứa **bản viết chi tiết đầy đủ và cập nhật của thành viên AI** cho các mục `2.3`, `3.3`, `4.3`, `5.3`, `Phụ lục C`, cùng các chỉnh sửa riêng của thành viên AI trên phần Game và phần chung.

- **`SERVER_NEW` (`Server.zip` / `BaoCaoDoAn(3).docx`)**: Chứa **bản viết mới nhất của thành viên Server** theo kiến trúc thực tế trong kho mã `ServerGame @ 7bd60ce` (`HTTPS REST API :8443`, `match.<user_id>.<match_id>` trên `pve_logs`, kiểm thử `T01`–`T17`). Lưu ý hai tệp `03_CHUONG_3_SERVER.md` (dòng `161`–`170`) và `05_CHUONG_5_SERVER.md` (dòng `165`–`174`) có đính kèm đoạn ngắn thuộc mục chung `3.4.2` và `Kết luận (Mục 2)` — hai đoạn này thuộc phạm vi **Nội dung chung**, do đó không tự động ghi đè lên `MASTER` mà được đưa vào `08_PENDING_USER_DECISIONS.md`.

---

## 2. Cấu trúc Chương – Mục – Tiểu mục và Bản đồ Ánh xạ Quyền sở hữu

### 2.1. Bảng ánh xạ tổng thể giữa `MASTER`, `AI_NEW` và `SERVER_NEW`

| Phần / Chương – Mục | `MASTER` (`C11.docx`) | `AI_NEW` (`AI.zip`) | `SERVER_NEW` (`Server.zip`) | Sở hữu | Nguồn ưu tiên | Quyền thao tác |
|---|---|---|---|---|---|---|
| Bìa chính & Bìa phụ | Phần đầu (`[[COVER_START]]`, `[[INNER_COVER_START]]`) | `00_FRONT_MATTER.md` (L1–110) | — | `SHARED` | `MASTER` | Chỉ review & so sánh (`04`) |
| Lời cam đoan | `# LỜI CAM ĐOAN` | `00_FRONT_MATTER.md` (L112–135) | — | `SHARED` | `MASTER` | Chỉ review & so sánh (`04`) |
| Khai báo sử dụng công cụ AI | `# KHAI BÁO SỬ DỤNG CÔNG CỤ TRÍ TUỆ NHÂN TẠO` | `00_FRONT_MATTER.md` (L137–176) | — | `SHARED` | `MASTER` | Chỉ review & so sánh (`04`) |
| Lời cảm ơn | `# LỜI CẢM ƠN` | `00_FRONT_MATTER.md` (L178–193) | — | `SHARED` | `MASTER` | Chỉ review & so sánh (`04`) |
| Tóm tắt đồ án (Việt – Anh) | `# TÓM TẮT NỘI DUNG ĐỒ ÁN` | `00_FRONT_MATTER.md` (L195–218) | — | `SHARED` | `MASTER` | Chỉ review & so sánh (`04`) |
| Mục lục, Danh mục hình, Danh mục bảng | `# MỤC LỤC`, `# DANH MỤC HÌNH ẢNH`, `# DANH MỤC BẢNG BIỂU` | `00_FRONT_MATTER.md` (L220–544) | — | `INDEX` | Sau merge | **Cập nhật tự động ở Giai đoạn 7** |
| Danh mục kí hiệu & chữ viết tắt | `# DANH MỤC KÍ HIỆU VÀ CHỮ VIẾT TẮT` | `00_FRONT_MATTER.md` (L546–621) | — | `SHARED` | `MASTER` | Chỉ review & so sánh (`04`) |
| Mở đầu (`1`..`6`) | `# MỞ ĐẦU` (`## 1`..`## 6`, có `2.1` & `2.2`) | `01_MỞ_ĐẦU.md` (`## 1`..`## 6`, có `2.1` & `2.2`) | — | `SHARED` | `MASTER` | Chỉ review & so sánh (`04`, chỉ cập nhật số bảng tham chiếu ở GĐ 7) |
| Chương 1 — `1.1` Giới thiệu game (`1.1.1`..`1.1.4`) | `## 1.1` (`1.1.1`..`1.1.4`) | `02_CHƯƠNG_1...md` → `## 1.1` (`1.1.1`..`1.1.4`) | — | `GAME` | `MASTER` | Chỉ review & so sánh (`03`) |
| Chương 1 — `1.2.1` Cơ chế gameplay bóng chuyền | `### 1.2.1` | `02_CHƯƠNG_1...md` → `### 1.2.1` | — | `GAME` | `MASTER` | Chỉ review & so sánh (`03`) |
| Chương 1 — `1.2.2` Giải pháp lưu trữ dữ liệu trận đấu | `### 1.2.2` | `02_CHƯƠNG_1...md` → `### 1.2.2` | — | `SHARED` | `MASTER` | Chỉ review & so sánh (`04`) |
| Chương 1 — `1.2.3` Phương pháp xây dựng Bot AI | `### 1.2.3` | `02_CHƯƠNG_1...md` → `### 1.2.3` | — | `SHARED` | `MASTER` | Chỉ review & so sánh (`04`) |
| Chương 1 — `1.3` Định hướng kiến trúc & Phân công (`1.3.1`, `1.3.2`) + `1.4` Kết luận chương | `## 1.3` (`1.3.1`, `1.3.2`), `## 1.4` | `02_CHƯƠNG_1...md` → `## 1.3` (`1.3.1`, `1.3.2`), `## 1.4` | — | `OVERALL_ARCH` + `SHARED` | `MASTER` | Chỉ review & so sánh (`04`) |
| Chương 2 — `2.1` Cơ sở xây dựng Game (`2.1.1`..`2.1.3`) | `## 2.1` (`2.1.1`..`2.1.3`) | `03_CHƯƠNG_2...md` → `## 2.1` (`2.1.1`..`2.1.3`) | — | `GAME` | `MASTER` | Chỉ review & so sánh (`03`) |
| Chương 2 — `2.2` Cơ sở xây dựng Server (`2.2.1`..`2.2.3`) | `## 2.2` (`2.2.1`..`2.2.3` — TCP cũ) | `03_CHƯƠNG_2...md` → `## 2.2` *(bản cũ, bỏ qua)* | `02_CHUONG_2_SERVER.md` → `2.2` (`2.2.1`..`2.2.3` — TCP & HTTPS) | **`SERVER`** | **`SERVER_NEW`** | **ĐƯỢC MERGE** |
| Chương 2 — `2.3` Cơ sở xây dựng AI (`2.3.1`..`2.3.4`) | `## 2.3` (`2.3.1`..`2.3.4`) | `03_CHƯƠNG_2...md` → `## 2.3` (`2.3.1`..`2.3.4`) | — | **`AI`** | **`AI_NEW`** | **ĐƯỢC MERGE** |
| Chương 2 — `2.4` Kết luận chương | `## 2.4` | `03_CHƯƠNG_2...md` → `## 2.4` | — | `SHARED` | `MASTER` | Chỉ review & so sánh (`04`) |
| Chương 3 — `3.1` Phân tích yêu cầu phần Game (`3.1.1`..`3.1.4`) | `## 3.1` (`3.1.1`..`3.1.4`) | `04_CHƯƠNG_3...md` → `## 3.1` (`3.1.1`..`3.1.4`) | — | `GAME` | `MASTER` | Chỉ review & so sánh (`03`) |
| Chương 3 — `3.2` Phân tích yêu cầu phần Server (`3.2.1`..`3.2.3`) | `## 3.2` (`3.2.1`..`3.2.3`) | `04_CHƯƠNG_3...md` → `## 3.2` *(bản cũ, bỏ qua)* | `03_CHUONG_3_SERVER.md` (L3–160) → `3.2` (`3.2.1`..`3.2.3`) | **`SERVER`** | **`SERVER_NEW`** | **ĐƯỢC MERGE** |
| Chương 3 — `3.3` Phân tích yêu cầu phần AI (`3.3.1`..`3.3.3`) | `## 3.3` (`3.3.1`..`3.3.3`) | `04_CHƯƠNG_3...md` (L223–288) → `## 3.3` (dẫn nhập + UC tổng quan AI + `3.3.1`..`3.3.3`) | — | **`AI`** | **`AI_NEW`** | **ĐƯỢC MERGE** |
| Chương 3 — `3.4` Yêu cầu kết nối liên phân hệ (`3.4.1`..`3.4.3`) & `3.5` Kết luận chương | `## 3.4` (`3.4.1`..`3.4.3`), `## 3.5` | `04_CHƯƠNG_3...md` → `## 3.4`, `## 3.5` | `03_CHUONG_3_SERVER.md` (L161–170) có đoạn `3.4 / 3.4.2` | `SHARED` | `MASTER` | Chỉ review & so sánh (`02`, `04`, ghi vào `08`) |
| Chương 4 — `4.1` Thiết kế & xây dựng phần Game (`4.1.1`..`4.1.6`) | `## 4.1` (`4.1.1`..`4.1.6`) | `05_CHƯƠNG_4...md` → `## 4.1` (`4.1.1`..`4.1.6`) | — | `GAME` | `MASTER` | Chỉ review & so sánh (`03`) |
| Chương 4 — `4.2` Thiết kế & xây dựng phần Server (`4.2.1`..`4.2.5`) | `## 4.2` (`4.2.1`..`4.2.5`) | `05_CHƯƠNG_4...md` → `## 4.2` *(bản cũ, bỏ qua)* | `04_CHUONG_4_SERVER.md` → `4.2` (`4.2.1`..`4.2.5`) | **`SERVER`** | **`SERVER_NEW`** | **ĐƯỢC MERGE** |
| Chương 4 — `4.3` Thiết kế & xây dựng phần AI (`4.3.1`..`4.3.7`) | `## 4.3` (`4.3.1`..`4.3.7`) | `05_CHƯƠNG_4...md` (L451–686) → `## 4.3` (`4.3.1`..`4.3.7`) | — | **`AI`** | **`AI_NEW`** | **ĐƯỢC MERGE** |
| Chương 4 — `4.4` Tích hợp & trình diễn (`4.4.1`, `4.4.2`) & `4.5` Kết luận chương | `## 4.4` (`4.4.1`, `4.4.2`), `## 4.5` | `05_CHƯƠNG_4...md` → `## 4.4`, `## 4.5` | — | `SHARED` | `MASTER` | Chỉ review & so sánh (`04`, ghi vào `08`) |
| Chương 5 — `5.1` Kiểm thử phần Game (`5.1.1`..`5.1.4`) | `## 5.1` (`5.1.1`..`5.1.4`) | `06_CHƯƠNG_5...md` → `## 5.1` (`5.1.1`..`5.1.4`) | — | `GAME` | `MASTER` | Chỉ review & so sánh (`03`) |
| Chương 5 — `5.2` Kiểm thử phần Server (`5.2.1`..`5.2.3`) | `## 5.2` (`5.2.1`..`5.2.3`) | `06_CHƯƠNG_5...md` → `## 5.2` *(bản cũ, bỏ qua)* | `05_CHUONG_5_SERVER.md` (L3–164) → `5.2` (`5.2.1`..`5.2.3`) | **`SERVER`** | **`SERVER_NEW`** | **ĐƯỢC MERGE** |
| Chương 5 — `5.3` Thực nghiệm phần AI (`5.3.1`..`5.3.7`) | `## 5.3` (`5.3.1`..`5.3.7`) | `06_CHƯƠNG_5...md` (L79–298) → `## 5.3` (`5.3.1`..`5.3.7`) | — | **`AI`** | **`AI_NEW`** | **ĐƯỢC MERGE** |
| Chương 5 — `5.4` Đánh giá chung (`5.4.1`, `5.4.2`) & `5.5` Kết luận chương | `## 5.4` (`5.4.1`, `5.4.2`), `## 5.5` | `06_CHƯƠNG_5...md` → `## 5.4`, `## 5.5` | — | `SHARED` | `MASTER` | Chỉ review & so sánh (`04`, ghi vào `08`) |
| Kết luận và Hướng phát triển (`1`..`4`) | `# KẾT LUẬN VÀ HƯỚNG PHÁT TRIỂN` (`## 1`..`## 4`) | `07_KẾT_LUẬN...md` (`## 1`..`## 4`) | `05_CHUONG_5_SERVER.md` (L165–174) có mục `2. Kết quả phần Server` | `SHARED` | `MASTER` | Chỉ review & so sánh (`02`, `04`, ghi vào `08`) |
| Tài liệu tham khảo (`[1]`–`[10]`) | `# TÀI LIỆU THAM KHẢO` (`10` mục) | `08_TÀI_LIỆU_THAM_KHẢO.md` (`10` mục y hệt) | — | `SHARED` | `MASTER` | Trùng khớp `10/10` tài liệu; giữ nguyên `MASTER` |
| Phụ lục A — Phần Game (`A.1`..`A.6`) | `## Phụ lục A` (`A.1`..`A.6`) | `09_PHỤ_LỤC.md` → `## Phụ lục A` (`A.1`..`A.6`) | — | `GAME` | `MASTER` | Chỉ review & so sánh (`03`) |
| Phụ lục B — Phần Server (`B.1`..`B.7`) | `## Phụ lục B` (`B.1`..`B.7` — TCP cũ) | `09_PHỤ_LỤC.md` → `## Phụ lục B` *(bản cũ, bỏ qua)* | `06_PHU_LUC_B.md` → `PHỤ LỤC B` (`B.1`..`B.7` — HTTPS mới) | **`SERVER`** | **`SERVER_NEW`** | **ĐƯỢC MERGE** |
| Phụ lục C — Phần AI (`C.1`..`C.3`) | `## Phụ lục C` (`C.1`..`C.3`) | `09_PHỤ_LỤC.md` (L155–193) → `## Phụ lục C` (`C.1`..`C.3`) | — | **`AI`** | **`AI_NEW`** | **ĐƯỢC MERGE** |

### 2.2. Danh sách tiêu đề chi tiết của từng tài liệu

#### (a) Cấu trúc `MASTER` (`140` tiêu đề)

- `L31`: `# NHẬN XÉT CỦA GIẢNG VIÊN HƯỚNG DẪN`
- `L45`: `# NHẬN XÉT CỦA GIẢNG VIÊN PHẢN BIỆN`
- `L59`: `# BẢN CAM ĐOAN`
- `L75`: `# KHAI BÁO SỬ DỤNG AI (CÔNG CỤ TRÍ TUỆ NHÂN TẠO)`
- `L93`: `# LỜI CẢM ƠN`
- `L113`: `# TÓM TẮT NỘI DUNG ĐỒ ÁN`
- `L129`: `# PHÂN CÔNG CÔNG VIỆC`
- `L143`: `# DANH MỤC KÍ HIỆU VÀ CHỮ VIẾT TẮT`
- `L145`: `## 1. Danh mục các từ viết tắt`
- `L177`: `## 2. Danh mục các ký hiệu toán học và đơn vị mô phỏng`
- `L193`: `# MỞ ĐẦU`
- `L195`: `## 1. Lý do chọn đề tài`
- `L209`: `## 2. Mục tiêu và câu hỏi nghiên cứu`
- `L211`: `### 2.1. Mục tiêu tổng quát và các mục tiêu cụ thể`
- `L222`: `### 2.2. Câu hỏi nghiên cứu và liên kết truy vết`
- `L233`: `## 3. Đối tượng và phạm vi thực hiện`
- `L243`: `## 4. Phương pháp nghiên cứu và thực hiện`
- `L247`: `## 5. Đóng góp và sản phẩm của đồ án`
- `L253`: `## 6. Bố cục của đồ án`
- `L259`: `# CHƯƠNG 1. TỔNG QUAN ĐỀ TÀI`
- `L263`: `## 1.1. Giới thiệu sản phẩm ứng dụng *The Spike Cross Remastered*`
- `L265`: `### 1.1.1. Bối cảnh bài toán và nhu cầu tách rời thư viện mô phỏng`
- `L279`: `### 1.1.2. Mục tiêu và phạm vi tính năng của sản phẩm`
- `L289`: `### 1.1.3. Hệ thống 12 màn hình chức năng của ứng dụng trên Unity 6`
- `L327`: `### 1.1.4. Nguồn gốc ý tưởng và giấy phép tài nguyên của sản phẩm`
- `L343`: `## 1.2. Khảo sát và so sánh các giải pháp liên quan`
- `L345`: `### 1.2.1. Các hướng kiến trúc mô phỏng gameplay và cơ chế bóng chuyền 2D`
- `L363`: `### 1.2.2. Giải pháp thu thập và lưu trữ dữ liệu trận đấu phục vụ AI`
- `L371`: `### 1.2.3. Các phương pháp xây dựng Bot AI khai thác thư viện mô phỏng`
- `L379`: `## 1.3. Định hướng kiến trúc hệ thống và phân công bàn giao`
- `L381`: `### 1.3.1. Kiến trúc ba phân hệ xoay quanh Simulation Runtime C++20`
- `L390`: `### 1.3.2. Phân chia công việc và hiện vật bàn giao`
- `L404`: `## 1.4. Kết luận chương 1`
- `L412`: `# CHƯƠNG 2. CƠ SỞ LÝ THUYẾT VÀ CÔNG NGHỆ`
- `L416`: `## 2.1. Cơ sở xây dựng Thư viện mô phỏng và kết nối Unity`
- `L418`: `### 2.1.1. Kiến trúc ECS tập thưa và nguyên lý tách `FIXED_DT`, `TICK_RATE`, `FPS``
- `L440`: `### 2.1.2. Quỹ đạo parabol giải tích, va chạm đoạn quét và luật bóng chuyền`
- `L470`: `### 2.1.3. Chuyển đổi từ nguyên mẫu Axmol sang thư viện C++20 độc lập và cầu nối `C-ABI``
- `L478`: `## 2.2. Cơ sở xây dựng Phân hệ Server thu thập dữ liệu`
- `L482`: `### 2.2.1. Mô hình Client – Server và các giao thức truyền nhật ký (`TCP` và `HTTPS`)`
- `L507`: `### 2.2.2. Xử lý đồng thời, tính lũy đẳng và phục hồi dữ liệu khi sự cố`
- `L515`: `### 2.2.3. Java 17, MongoDB và môi trường triển khai VPS Linux`
- `L544`: `## 2.3. Cơ sở xây dựng Phân hệ Bot AI`
- `L546`: `### 2.3.1. Học bắt chước, biểu diễn trạng thái đối xứng và khử rò rỉ nhãn thời gian`
- `L562`: `### 2.3.2. Rừng ngẫu nhiên (`Random Forest`) và các mô hình đối chứng`
- `L574`: `### 2.3.3. Thuật toán `DAgger` và học từ chuyên gia quy tắc trên môi trường mô phỏng`
- `L583`: `### 2.3.4. Hệ thống độ đo đánh giá mô hình, chính sách điều khiển và năng lực người chơi`
- `L597`: `## 2.4. Kết luận chương 2`
- `L605`: `# CHƯƠNG 3. PHÂN TÍCH YÊU CẦU HỆ THỐNG`
- `L609`: `## 3.1. Phân tích yêu cầu Thư viện mô phỏng và Phân hệ Game (`MT1`)`
- `L613`: `### 3.1.1. Tài liệu thiết kế trò chơi (GDD) và quy tắc không gian mô phỏng`
- `L624`: `### 3.1.2. Tác nhân và danh mục yêu cầu chức năng, phi chức năng`
- `L645`: `### 3.1.3. Phân vùng ca sử dụng tổng quát và đặc tả các ca sử dụng cốt lõi`
- `L659`: `### 3.1.4. Luồng điều hướng 12 cảnh, quản lý nhân vật và lưu tiến trình`
- `L668`: `## 3.2. Phân tích yêu cầu Phân hệ Server (`MT2`)`
- `L672`: `### 3.2.1. Yêu cầu thu thập và quản lý nhật ký trận đấu`
- `L715`: `### 3.2.2. Ca sử dụng tiếp nhận, lưu trữ, phục hồi và truy xuất dữ liệu`
- `L747`: `### 3.2.3. Yêu cầu toàn vẹn dữ liệu và cơ chế chống ghi trùng`
- `L759`: `## 3.3. Phân tích yêu cầu Phân hệ Bot AI (`MT3`)`
- `L770`: `### 3.3.1. Đầu vào, đầu ra và phạm vi điều khiển của Bot trong chu trình mô phỏng`
- `L785`: `### 3.3.2. Bảy yêu cầu chất lượng đối với dữ liệu và nhãn hành động`
- `L797`: `### 3.3.3. Quy trình sáu bước huấn luyện, kiểm định và tích hợp mô hình`
- `L806`: `## 3.4. Yêu cầu kết nối và hợp đồng liên phân hệ (`MT4`)`
- `L808`: `### 3.4.1. Hợp đồng dữ liệu và suy luận giữa Simulation Runtime C++20 và Phân hệ AI`
- `L817`: `### 3.4.2. Tiến hóa luồng dữ liệu `Game → Server → AI` và chuẩn hóa giao thức HTTPS`
- `L845`: `### 3.4.3. Điều kiện chấp nhận tại bốn ranh giới tích hợp`
- `L858`: `## 3.5. Kết luận chương 3`
- `L867`: `# CHƯƠNG 4. THIẾT KẾ VÀ XÂY DỰNG HỆ THỐNG`
- `L873`: `## 4.1. Thiết kế và xây dựng Thư viện mô phỏng C++20 và Ứng dụng Unity 6 (`MT1`)`
- `L877`: `### 4.1.1. Kiến trúc thư viện mô phỏng `SpikeCrossCore` và tổ chức kho ECS tập thưa`
- `L936`: `### 4.1.2. Thiết kế xử lý hành động, vật lý giải tích và luật thi đấu`
- `L1061`: `### 4.1.3. Thiết kế nhân vật, đội hình và lưu trữ tiến trình người chơi`
- `L1076`: `### 4.1.4. Thiết kế giao diện, điều khiển cảm ứng và hiệu ứng phản hồi`
- `L1085`: `### 4.1.5. Thiết kế hợp đồng nhị phân `C-ABI`, bảng hai bộ đệm và bộ ghi nhật ký kép`
- `L1104`: `### 4.1.6. Kết quả xây dựng và đóng gói một tệp APK duy nhất`
- `L1110`: `## 4.2. Thiết kế và xây dựng Phân hệ Server (`MT2`)`
- `L1114`: `### 4.2.1. Kiến trúc dịch vụ Server và giao thức tiếp nhận nhật ký`
- `L1161`: `### 4.2.2. Thiết kế cơ sở dữ liệu MongoDB và mô hình hai tập hợp tài liệu`
- `L1170`: `### 4.2.3. Xử lý tiếp nhận, chèn lô không thứ tự và tính lại tổng khung hình`
- `L1174`: `### 4.2.4. Cơ chế chống trùng và tự động phục hồi khi MongoDB gián đoạn`
- `L1185`: `### 4.2.5. Triển khai trên VPS Ubuntu 24.04 và đồng bộ điểm cuối tiếp nhận HTTPS`
- `L1202`: `## 4.3. Thiết kế và xây dựng Phân hệ Bot AI (`MT3`)`
- `L1213`: `### 4.3.1. Thiết kế tập dữ liệu, 21 đặc trưng đối xứng và nhãn hành động`
- `L1238`: `### 4.3.2. Đường ống tiền xử lý và huấn luyện tái lập `spike_ai``
- `L1247`: `### 4.3.3. Xây dựng chuyên gia quy tắc và vòng tự học `DAgger` trên lõi mới`
- `L1263`: `### 4.3.4. Thiết kế Bot lai và hệ thống mặt nạ kiểm tra an toàn vật lý`
- `L1284`: `### 4.3.5. Xuất tệp mô hình nhị phân có `Golden Test` và kiến trúc tích hợp `C-ABI``
- `L1302`: `### 4.3.6. Xây dựng ba mức Bot `Easy, Medium, Hard` và mô hình đánh giá người chơi`
- `L1330`: `### 4.3.7. Công cụ tự chơi `MatchRunner`, xử lý đa phân mảnh `Chunk` và tăng tốc `TICK_RATE``
- `L1362`: `## 4.4. Tích hợp liên phân hệ và trình diễn hệ thống (`MT4`)`
- `L1364`: `### 4.4.1. Hiện trạng kết nối tại bốn ranh giới liên phân hệ`
- `L1373`: `### 4.4.2. Môi trường chạy và kịch bản trình diễn liên hoàn`
- `L1377`: `## 4.5. Kết luận chương 4`
- `L1385`: `# CHƯƠNG 5. KIỂM THỬ VÀ ĐÁNH GIÁ`
- `L1391`: `## 5.1. Kiểm thử Thư viện mô phỏng C++20 và Phân hệ Game (`MT1`)`
- `L1393`: `### 5.1.1. Môi trường và kiến trúc kiểm thử tự động bốn tầng`
- `L1397`: `### 5.1.2. Kiểm chứng hiệu năng bước mô phỏng, tính tất định và tính đúng đắn vật lý`
- `L1416`: `### 5.1.3. Kiểm thử giao diện Unity 6, dữ liệu tiến trình và đóng gói đa nền tảng`
- `L1420`: `### 5.1.4. Tổng hợp kết quả và mức độ đáp ứng yêu cầu phần Game`
- `L1437`: `## 5.2. Kiểm thử Phân hệ Server (`MT2`)`
- `L1439`: `### 5.2.1. Công cụ và danh mục 18 kịch bản kiểm thử đã thiết kế`
- `L1451`: `### 5.2.2. Kết quả kiểm thử Mock HTTPS phía khách và hiện trạng thực thi trên VPS`
- `L1461`: `### 5.2.3. Đánh giá mức độ đáp ứng hiện tại của Phân hệ Server`
- `L1465`: `## 5.3. Thực nghiệm Phân hệ Bot AI (`MT3`)`
- `L1471`: `### 5.3.1. Phân loại nguồn dữ liệu, đối thủ và thiết lập thực nghiệm`
- `L1487`: `### 5.3.2. Đánh giá ngoại tuyến, phát hiện rò rỉ nhãn và đối chiếu `Golden Test` Python – C++`
- `L1507`: `### 5.3.3. Kết quả học bắt chước từ dữ liệu người chơi thật`
- `L1525`: `### 5.3.4. Đánh giá Bot qua Giai đoạn 1 (Axmol) và Giai đoạn 2 (Simulation Runtime C++20 mới)`
- `L1557`: `### 5.3.5. Phân tích các kết quả âm và cân bằng độ đa dạng lối chơi`
- `L1572`: `### 5.3.6. Đánh giá ba mức độ khó `Easy, Medium, Hard` và mô hình xếp mức năng lực`
- `L1600`: `### 5.3.7. Tính tái lập và biên độ dao động thống kê`
- `L1606`: `## 5.4. Đánh giá chung, tích hợp đầu-cuối và các yếu tố đe dọa độ tin cậy (`MT4`)`
- `L1608`: `### 5.4.1. Kết quả tích hợp liên phân hệ và ma trận truy vết `MT1`–`MT4``
- `L1625`: `### 5.4.2. Hạn chế và các yếu tố ảnh hưởng đến độ tin cậy (*Threats to Validity*)`
- `L1637`: `## 5.5. Kết luận chương 5`
- `L1643`: `# KẾT LUẬN VÀ HƯỚNG PHÁT TRIỂN`
- `L1645`: `## 1. Kết quả đạt được theo mục tiêu `MT1`: Thư viện mô phỏng gameplay, Unity và đóng gói`
- `L1653`: `## 2. Kết quả đạt được theo mục tiêu `MT2`: Hệ thống thu thập, lưu trữ và cung cấp dữ liệu gameplay`
- `L1659`: `## 3. Kết quả đạt được theo mục tiêu `MT3`: Bot AI khai thác dữ liệu và môi trường mô phỏng`
- `L1667`: `## 4. Kết quả theo mục tiêu `MT4`, nhận định chung và hướng phát triển`
- `L1682`: `# TÀI LIỆU THAM KHẢO`
- `L1706`: `# PHỤ LỤC`
- `L1708`: `## Phụ lục A. Tài liệu kỹ thuật và kiểm thử Thư viện mô phỏng C++20 – Phần Game`
- `L1710`: `### A.1. Quy cách bố cục bộ nhớ của Hợp đồng giao diện nhị phân C (`C-ABI`)`
- `L1725`: `### A.2. Danh mục nguyên mẫu các hàm `extern "C"` chính của thư viện `SpikeCrossCore``
- `L1733`: `### A.3. Bảng ánh xạ mã hành động mô phỏng (`FinalIntent`) và đối chiếu danh mục Server`
- `L1756`: `### A.4. Quy cách khung tệp nhị phân phẳng (`.srf`) đề xuất cho nạp động qua `C-ABI``
- `L1760`: `### A.5. Danh mục 12 cảnh màn hình trong cấu hình đóng gói Unity 6`
- `L1779`: `### A.6. Trích lục kết quả kiểm thử tự động phần Game`
- `L1804`: `## Phụ lục B. Giao thức, dữ liệu và cấu hình triển khai Phân hệ Server`
- `L1806`: `### B.1. Mẫu cấu trúc ba loại bản tin `JSON` (`Start, Action, End`)`
- `L1854`: `### B.2. Quy cách đóng khung giao thức truyền tải`
- `L1859`: `### B.3. Lệnh khởi tạo chỉ mục duy nhất trên MongoDB (`mongosh`)`
- `L1871`: `### B.4. Tệp cấu hình dịch vụ nền `systemd` trên Ubuntu 24.04`
- `L1894`: `### B.5. Tệp cấu hình mẫu `application.properties` (đã che thông tin nhạy cảm)`
- `L1921`: `### B.6. Ví dụ lệnh truy xuất `HTTPS REST API` dành cho Phân hệ AI`
- `L1933`: `### B.7. Tập lệnh kiểm tra vận hành sau triển khai trên VPS`
- `L1942`: `## Phụ lục C. Cấu hình huấn luyện và lệnh tái lập thực nghiệm Phân hệ AI`
- `L1944`: `### C.1. Tập lệnh tái lập đầy đủ các thực nghiệm chính của Phân hệ AI`
- `L1961`: `### C.2. Quy ước dải hạt giống (`seed`) bảo đảm tính tái lập thực nghiệm`

#### (b) Cấu trúc `AI_NEW` (`128` tiêu đề trong `01`..`09`)

- `01_MỞ_ĐẦU.md:L1`: `# MỞ ĐẦU`
- `01_MỞ_ĐẦU.md:L3`: `## 1. Lý do chọn đề tài`
- `01_MỞ_ĐẦU.md:L11`: `## 2. Mục tiêu của đồ án`
- `01_MỞ_ĐẦU.md:L13`: `### 2.1. Mục tiêu tổng quát và các mục tiêu cụ thể`
- `01_MỞ_ĐẦU.md:L25`: `### 2.2. Liên kết truy vết mục tiêu sang thiết kế và kiểm thử`
- `01_MỞ_ĐẦU.md:L29`: `## 3. Đối tượng và phạm vi thực hiện`
- `01_MỞ_ĐẦU.md:L41`: `## 4. Phương pháp thực hiện`
- `01_MỞ_ĐẦU.md:L45`: `## 5. Sản phẩm của đồ án`
- `01_MỞ_ĐẦU.md:L49`: `## 6. Bố cục của đồ án`
- `02_CHƯƠNG_1_TỔNG_QUAN_ĐỀ_TÀI.md:L1`: `# CHƯƠNG 1. TỔNG QUAN ĐỀ TÀI`
- `02_CHƯƠNG_1_TỔNG_QUAN_ĐỀ_TÀI.md:L5`: `## 1.1. Giới thiệu game The Spike Cross Remaster`
- `02_CHƯƠNG_1_TỔNG_QUAN_ĐỀ_TÀI.md:L7`: `### 1.1.1. Bối cảnh và lý do lựa chọn đề tài`
- `02_CHƯƠNG_1_TỔNG_QUAN_ĐỀ_TÀI.md:L13`: `### 1.1.2. Mục tiêu và phạm vi của sản phẩm`
- `02_CHƯƠNG_1_TỔNG_QUAN_ĐỀ_TÀI.md:L23`: `### 1.1.3. Giới thiệu sản phẩm hoàn thiện và hệ thống màn hình trong trò chơi`
- `02_CHƯƠNG_1_TỔNG_QUAN_ĐỀ_TÀI.md:L51`: `### 1.1.4. Nguồn gốc ý tưởng và tài nguyên của sản phẩm`
- `02_CHƯƠNG_1_TỔNG_QUAN_ĐỀ_TÀI.md:L69`: `## 1.2. Khảo sát các giải pháp liên quan`
- `02_CHƯƠNG_1_TỔNG_QUAN_ĐỀ_TÀI.md:L71`: `### 1.2.1. Game bóng chuyền và các cơ chế gameplay`
- `02_CHƯƠNG_1_TỔNG_QUAN_ĐỀ_TÀI.md:L77`: `### 1.2.2. Giải pháp lưu trữ dữ liệu trận đấu`
- `02_CHƯƠNG_1_TỔNG_QUAN_ĐỀ_TÀI.md:L81`: `### 1.2.3. Các phương pháp xây dựng bot trong game`
- `02_CHƯƠNG_1_TỔNG_QUAN_ĐỀ_TÀI.md:L85`: `## 1.3. Định hướng xây dựng hệ thống`
- `02_CHƯƠNG_1_TỔNG_QUAN_ĐỀ_TÀI.md:L87`: `### 1.3.1. Phạm vi phần Game, phần Server và phần AI`
- `02_CHƯƠNG_1_TỔNG_QUAN_ĐỀ_TÀI.md:L97`: `### 1.3.2. Phân chia công việc và sản phẩm bàn giao`
- `02_CHƯƠNG_1_TỔNG_QUAN_ĐỀ_TÀI.md:L113`: `## 1.4. Kết luận chương`
- `03_CHƯƠNG_2_CƠ_SỞ_LÝ_THUYẾT_VÀ_CÔNG_NGHỆ.md:L1`: `# CHƯƠNG 2. CƠ SỞ LÝ THUYẾT VÀ CÔNG NGHỆ`
- `03_CHƯƠNG_2_CƠ_SỞ_LÝ_THUYẾT_VÀ_CÔNG_NGHỆ.md:L5`: `## 2.1. Cơ sở xây dựng Game`
- `03_CHƯƠNG_2_CƠ_SỞ_LÝ_THUYẾT_VÀ_CÔNG_NGHỆ.md:L7`: `### 2.1.1. Kiến trúc ECS và mô phỏng gameplay`
- `03_CHƯƠNG_2_CƠ_SỞ_LÝ_THUYẾT_VÀ_CÔNG_NGHỆ.md:L19`: `### 2.1.2. Quỹ đạo, va chạm và luật bóng chuyền`
- `03_CHƯƠNG_2_CƠ_SỞ_LÝ_THUYẾT_VÀ_CÔNG_NGHỆ.md:L39`: `### 2.1.3. Axmol, Unity và kết nối với lõi C++`
- `03_CHƯƠNG_2_CƠ_SỞ_LÝ_THUYẾT_VÀ_CÔNG_NGHỆ.md:L45`: `## 2.2. Cơ sở xây dựng Server`
- `03_CHƯƠNG_2_CƠ_SỞ_LÝ_THUYẾT_VÀ_CÔNG_NGHỆ.md:L49`: `### 2.2.1. Mô hình client - server và giao thức TCP`
- `03_CHƯƠNG_2_CƠ_SỞ_LÝ_THUYẾT_VÀ_CÔNG_NGHỆ.md:L97`: `### 2.2.2. Xử lý đồng thời và tính tin cậy của dữ liệu`
- `03_CHƯƠNG_2_CƠ_SỞ_LÝ_THUYẾT_VÀ_CÔNG_NGHỆ.md:L125`: `### 2.2.3. Java, MongoDB và môi trường triển khai`
- `03_CHƯƠNG_2_CƠ_SỞ_LÝ_THUYẾT_VÀ_CÔNG_NGHỆ.md:L177`: `## 2.3. Cơ sở xây dựng AI`
- `03_CHƯƠNG_2_CƠ_SỞ_LÝ_THUYẾT_VÀ_CÔNG_NGHỆ.md:L181`: `### 2.3.1. Học bắt chước và biểu diễn trạng thái - hành động`
- `03_CHƯƠNG_2_CƠ_SỞ_LÝ_THUYẾT_VÀ_CÔNG_NGHỆ.md:L195`: `### 2.3.2. Random Forest và các mô hình đối chứng`
- `03_CHƯƠNG_2_CƠ_SỞ_LÝ_THUYẾT_VÀ_CÔNG_NGHỆ.md:L205`: `### 2.3.3. DAgger và học từ chuyên gia quy tắc`
- `03_CHƯƠNG_2_CƠ_SỞ_LÝ_THUYẾT_VÀ_CÔNG_NGHỆ.md:L221`: `### 2.3.4. Đánh giá mô hình và chính sách điều khiển`
- `03_CHƯƠNG_2_CƠ_SỞ_LÝ_THUYẾT_VÀ_CÔNG_NGHỆ.md:L241`: `## 2.4. Kết luận chương`
- `04_CHƯƠNG_3_PHÂN_TÍCH_YÊU_CẦU_HỆ_THỐNG.md:L1`: `# CHƯƠNG 3. PHÂN TÍCH YÊU CẦU HỆ THỐNG`
- `04_CHƯƠNG_3_PHÂN_TÍCH_YÊU_CẦU_HỆ_THỐNG.md:L5`: `## 3.1. Phân tích phần Game`
- `04_CHƯƠNG_3_PHÂN_TÍCH_YÊU_CẦU_HỆ_THỐNG.md:L9`: `### 3.1.1. Tài liệu thiết kế trò chơi (GDD)`
- `04_CHƯƠNG_3_PHÂN_TÍCH_YÊU_CẦU_HỆ_THỐNG.md:L19`: `### 3.1.2. Tác nhân và yêu cầu chức năng, phi chức năng`
- `04_CHƯƠNG_3_PHÂN_TÍCH_YÊU_CẦU_HỆ_THỐNG.md:L51`: `### 3.1.3. Biểu đồ ca sử dụng và đặc tả chức năng`
- `04_CHƯƠNG_3_PHÂN_TÍCH_YÊU_CẦU_HỆ_THỐNG.md:L71`: `### 3.1.4. Luồng chơi trận, quản lý nhân vật và lưu tiến trình`
- `04_CHƯƠNG_3_PHÂN_TÍCH_YÊU_CẦU_HỆ_THỐNG.md:L81`: `## 3.2. Phân tích phần Server`
- `04_CHƯƠNG_3_PHÂN_TÍCH_YÊU_CẦU_HỆ_THỐNG.md:L85`: `### 3.2.1. Yêu cầu thu thập và quản lý log trận đấu`
- `04_CHƯƠNG_3_PHÂN_TÍCH_YÊU_CẦU_HỆ_THỐNG.md:L147`: `### 3.2.2. Usecase sử dụng tiếp nhận, lưu trữ và phục hồi dữ liệu`
- `04_CHƯƠNG_3_PHÂN_TÍCH_YÊU_CẦU_HỆ_THỐNG.md:L197`: `### 3.2.3. Yêu cầu toàn vẹn dữ liệu và xử lý gửi trùng`
- `04_CHƯƠNG_3_PHÂN_TÍCH_YÊU_CẦU_HỆ_THỐNG.md:L223`: `## 3.3. Phân tích phần AI`
- `04_CHƯƠNG_3_PHÂN_TÍCH_YÊU_CẦU_HỆ_THỐNG.md:L235`: `### 3.3.1. Đầu vào, đầu ra và phạm vi điều khiển của bot`
- `04_CHƯƠNG_3_PHÂN_TÍCH_YÊU_CẦU_HỆ_THỐNG.md:L259`: `### 3.3.2. Yêu cầu đối với dữ liệu và nhãn hành động`
- `04_CHƯƠNG_3_PHÂN_TÍCH_YÊU_CẦU_HỆ_THỐNG.md:L277`: `### 3.3.3. Quy trình huấn luyện, tích hợp và đánh giá bot`
- `04_CHƯƠNG_3_PHÂN_TÍCH_YÊU_CẦU_HỆ_THỐNG.md:L289`: `## 3.4. Yêu cầu kết nối giữa các phân hệ`
- `04_CHƯƠNG_3_PHÂN_TÍCH_YÊU_CẦU_HỆ_THỐNG.md:L291`: `### 3.4.1. Dữ liệu và hành động trao đổi giữa Game - AI`
- `04_CHƯƠNG_3_PHÂN_TÍCH_YÊU_CẦU_HỆ_THỐNG.md:L303`: `### 3.4.2. Luồng dữ liệu Game - Server và Server - AI`
- `04_CHƯƠNG_3_PHÂN_TÍCH_YÊU_CẦU_HỆ_THỐNG.md:L345`: `### 3.4.3. Điều kiện chấp nhận và phạm vi tích hợp`
- `04_CHƯƠNG_3_PHÂN_TÍCH_YÊU_CẦU_HỆ_THỐNG.md:L363`: `## 3.5. Kết luận chương`
- `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L1`: `# CHƯƠNG 4. THIẾT KẾ VÀ XÂY DỰNG HỆ THỐNG`
- `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L5`: `## 4.1. Thiết kế và xây dựng phần Game`
- `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L9`: `### 4.1.1. Kiến trúc lõi mô phỏng và tổ chức các thành phần`
- `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L79`: `### 4.1.2. Thiết kế xử lý hành động, vật lý và luật thi đấu`
- `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L227`: `### 4.1.3. Thiết kế nhân vật, đội hình và tiến trình người chơi`
- `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L247`: `### 4.1.4. Thiết kế giao diện, điều khiển và hiệu ứng phản hồi`
- `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L263`: `### 4.1.5. Thiết kế lưu trữ dữ liệu và kết nối C++ - Unity`
- `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L291`: `### 4.1.6. Kết quả xây dựng và đóng gói trò chơi`
- `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L297`: `## 4.2. Thiết kế và xây dựng phần Server`
- `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L301`: `### 4.2.1. Kiến trúc server và giao thức truyền log`
- `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L367`: `### 4.2.2. Thiết kế cơ sở dữ liệu MongoDB và mô hình tài liệu`
- `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L381`: `### 4.2.3. Xử lý tiếp nhận, lưu tệp JSON và ghi MongoDB`
- `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L403`: `### 4.2.4. Chống trùng và phục hồi khi cơ sở dữ liệu gián đoạn`
- `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L413`: `### 4.2.5. Cài đặt, cấu hình và triển khai trên VPS`
- `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L451`: `## 4.3. Thiết kế và xây dựng phần AI`
- `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L459`: `### 4.3.1. Thiết kế tập dữ liệu, đặc trưng và nhãn hành động`
- `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L491`: `### 4.3.2. Xây dựng pipeline tiền xử lý và huấn luyện`
- `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L509`: `### 4.3.3. Xây dựng chuyên gia quy tắc và vòng học bắt chước`
- `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L539`: `### 4.3.4. Thiết kế bot lai và các luật kiểm tra an toàn`
- `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L575`: `### 4.3.5. Xuất và tích hợp mô hình vào game C++`
- `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L607`: `### 4.3.6. Huấn luyện ba mức bot Easy, Medium, Hard và model đánh giá người chơi`
- `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L657`: `### 4.3.7. Xây dựng công cụ tự chơi và đánh giá đối đầu`
- `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L687`: `## 4.4. Tích hợp và trình diễn hệ thống`
- `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L689`: `### 4.4.1. Kết quả kết nối giữa các phân hệ`
- `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L693`: `### 4.4.2. Môi trường chạy và kịch bản trình diễn`
- `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L697`: `## 4.5. Kết luận chương`
- `06_CHƯƠNG_5_KIỂM_THỬ_VÀ_ĐÁNH_GIÁ.md:L1`: `# CHƯƠNG 5. KIỂM THỬ VÀ ĐÁNH GIÁ`
- `06_CHƯƠNG_5_KIỂM_THỬ_VÀ_ĐÁNH_GIÁ.md:L5`: `## 5.1. Kiểm thử phần Game`
- `06_CHƯƠNG_5_KIỂM_THỬ_VÀ_ĐÁNH_GIÁ.md:L9`: `### 5.1.1. Môi trường và kịch bản kiểm thử`
- `06_CHƯƠNG_5_KIỂM_THỬ_VÀ_ĐÁNH_GIÁ.md:L21`: `### 5.1.2. Kiểm thử gameplay và tính đúng của mô phỏng`
- `06_CHƯƠNG_5_KIỂM_THỬ_VÀ_ĐÁNH_GIÁ.md:L33`: `### 5.1.3. Kiểm thử giao diện và dữ liệu người chơi`
- `06_CHƯƠNG_5_KIỂM_THỬ_VÀ_ĐÁNH_GIÁ.md:L45`: `### 5.1.4. Kết quả và mức độ đáp ứng yêu cầu Game`
- `06_CHƯƠNG_5_KIỂM_THỬ_VÀ_ĐÁNH_GIÁ.md:L65`: `## 5.2. Kiểm thử phần Server`
- `06_CHƯƠNG_5_KIỂM_THỬ_VÀ_ĐÁNH_GIÁ.md:L67`: `### 5.2.1. Công cụ và kịch bản kiểm thử đã chuẩn bị`
- `06_CHƯƠNG_5_KIỂM_THỬ_VÀ_ĐÁNH_GIÁ.md:L71`: `### 5.2.2. Trạng thái thực hiện kiểm thử`
- `06_CHƯƠNG_5_KIỂM_THỬ_VÀ_ĐÁNH_GIÁ.md:L75`: `### 5.2.3. Mức độ đáp ứng yêu cầu Server`
- `06_CHƯƠNG_5_KIỂM_THỬ_VÀ_ĐÁNH_GIÁ.md:L79`: `## 5.3. Thực nghiệm phần AI`
- `06_CHƯƠNG_5_KIỂM_THỬ_VÀ_ĐÁNH_GIÁ.md:L83`: `### 5.3.1. Dữ liệu, đối thủ và thiết lập thực nghiệm`
- `06_CHƯƠNG_5_KIỂM_THỬ_VÀ_ĐÁNH_GIÁ.md:L111`: `### 5.3.2. Đánh giá offline và đối chiếu suy luận Python - C++`
- `06_CHƯƠNG_5_KIỂM_THỬ_VÀ_ĐÁNH_GIÁ.md:L139`: `### 5.3.3. Kết quả học từ dữ liệu người chơi`
- `06_CHƯƠNG_5_KIỂM_THỬ_VÀ_ĐÁNH_GIÁ.md:L167`: `### 5.3.4. Đánh giá bot trên bản Axmol và lõi mô phỏng mới`
- `06_CHƯƠNG_5_KIỂM_THỬ_VÀ_ĐÁNH_GIÁ.md:L209`: `### 5.3.5. So sánh các phương án huấn luyện và cấu hình hành vi`
- `06_CHƯƠNG_5_KIỂM_THỬ_VÀ_ĐÁNH_GIÁ.md:L229`: `### 5.3.6. Đánh giá ba mức bot và model đánh giá người chơi`
- `06_CHƯƠNG_5_KIỂM_THỬ_VÀ_ĐÁNH_GIÁ.md:L277`: `### 5.3.7. Phân tích kết quả, sai lệch và khả năng tái lập`
- `06_CHƯƠNG_5_KIỂM_THỬ_VÀ_ĐÁNH_GIÁ.md:L299`: `## 5.4. Đánh giá chung`
- `06_CHƯƠNG_5_KIỂM_THỬ_VÀ_ĐÁNH_GIÁ.md:L301`: `### 5.4.1. Kết quả tích hợp và đối chiếu mục tiêu đề tài`
- `06_CHƯƠNG_5_KIỂM_THỬ_VÀ_ĐÁNH_GIÁ.md:L319`: `### 5.4.2. Hạn chế và các yếu tố ảnh hưởng đến độ tin cậy`
- `06_CHƯƠNG_5_KIỂM_THỬ_VÀ_ĐÁNH_GIÁ.md:L337`: `## 5.5. Kết luận chương`
- `07_KẾT_LUẬN_VÀ_HƯỚNG_PHÁT_TRIỂN.md:L1`: `# KẾT LUẬN VÀ HƯỚNG PHÁT TRIỂN`
- `07_KẾT_LUẬN_VÀ_HƯỚNG_PHÁT_TRIỂN.md:L3`: `## 1. Kết quả theo mục tiêu MT1: lõi mô phỏng và trò chơi`
- `07_KẾT_LUẬN_VÀ_HƯỚNG_PHÁT_TRIỂN.md:L7`: `## 2. Kết quả theo mục tiêu MT2: thu thập nhật ký`
- `07_KẾT_LUẬN_VÀ_HƯỚNG_PHÁT_TRIỂN.md:L15`: `## 3. Kết quả theo mục tiêu MT3: bot học từ dữ liệu`
- `07_KẾT_LUẬN_VÀ_HƯỚNG_PHÁT_TRIỂN.md:L31`: `## 4. Kết quả theo mục tiêu MT4: tích hợp, hạn chế và hướng phát triển`
- `08_TÀI_LIỆU_THAM_KHẢO.md:L1`: `# TÀI LIỆU THAM KHẢO`
- `09_PHỤ_LỤC.md:L1`: `# PHỤ LỤC`
- `09_PHỤ_LỤC.md:L3`: `## Phụ lục A. Tài liệu kỹ thuật và kiểm thử phần Game`
- `09_PHỤ_LỤC.md:L5`: `### A.1. Quy cách bố cục bộ nhớ của Hợp đồng giao diện nhị phân C (C-ABI)`
- `09_PHỤ_LỤC.md:L25`: `### A.2. Danh mục các hàm giao diện extern \"C\" chính của thư viện SpikeCrossCore`
- `09_PHỤ_LỤC.md:L37`: `### A.3. Bảng ánh xạ mã hành động mô phỏng (SimActionType)`
- `09_PHỤ_LỤC.md:L59`: `### A.4. Quy cách khung tệp nhị phân phẳng (.srf) đề xuất cho mô hình Random Forest`
- `09_PHỤ_LỤC.md:L63`: `### A.5. Danh mục 12 cảnh màn hình trong cấu hình đóng gói sản phẩm Unity 6`
- `09_PHỤ_LỤC.md:L89`: `### A.6. Trích kết quả kiểm thử tự động ngày 06/12/2026`
- `09_PHỤ_LỤC.md:L111`: `## Phụ lục B. Giao thức, dữ liệu và triển khai phần Server`
- `09_PHỤ_LỤC.md:L113`: `### B.1. Cấu trúc gói tin JSON`
- `09_PHỤ_LỤC.md:L121`: `### B.2. Giao thức`
- `09_PHỤ_LỤC.md:L125`: `### B.3. Khởi tạo chỉ mục MongoDB (mongosh)`
- `09_PHỤ_LỤC.md:L129`: `### B.4. Tệp dịch vụ systemd`
- `09_PHỤ_LỤC.md:L133`: `### B.5. Tệp cấu hình mẫu (che mật khẩu và khóa)`
- `09_PHỤ_LỤC.md:L137`: `### B.6. Ví dụ gọi API`
- `09_PHỤ_LỤC.md:L145`: `### B.7. Lệnh kiểm tra sau triển khai`
- `09_PHỤ_LỤC.md:L155`: `## Phụ lục C. Cấu hình và kết quả thực nghiệm phần AI`

#### (c) Cấu trúc `SERVER_NEW` (`33` tiêu đề trong `02`..`06`)

- `02_CHUONG_2_SERVER.md:L1`: `CHƯƠNG 2. CƠ SỞ LÝ THUYẾT VÀ CÔNG NGHỆ`
- `02_CHUONG_2_SERVER.md:L3`: `2.2. Cơ sở xây dựng Server`
- `02_CHUONG_2_SERVER.md:L7`: `2.2.1. Mô hình client - server, giao thức TCP và HTTPS`
- `02_CHUONG_2_SERVER.md:L83`: `2.2.2. Xử lý đồng thời và tính tin cậy của dữ liệu`
- `02_CHUONG_2_SERVER.md:L111`: `2.2.3. Java, MongoDB và môi trường triển khai`
- `03_CHUONG_3_SERVER.md:L1`: `CHƯƠNG 3. PHÂN TÍCH YÊU CẦU HỆ THỐNG`
- `03_CHUONG_3_SERVER.md:L3`: `3.2. Phân tích phần Server`
- `03_CHUONG_3_SERVER.md:L5`: `3.2.1. Yêu cầu thu thập và quản lý log trận đấu`
- `03_CHUONG_3_SERVER.md:L73`: `3.2.2. Ca sử dụng tiếp nhận, lưu trữ và phục hồi dữ liệu.`
- `03_CHUONG_3_SERVER.md:L133`: `3.2.3. Yêu cầu toàn vẹn dữ liệu và xử lý gửi trùng`
- `03_CHUONG_3_SERVER.md:L161`: `3.4. Yêu cầu kết nối giữa các phân hệ`
- `03_CHUONG_3_SERVER.md:L163`: `3.4.2. Luồng dữ liệu Game - Server và Server -- AI`
- `04_CHUONG_4_SERVER.md:L1`: `CHƯƠNG 4. THIẾT KẾ VÀ XÂY DỰNG HỆ THỐNG`
- `04_CHUONG_4_SERVER.md:L3`: `4.2. Thiết kế và xây dựng phần Server`
- `04_CHUONG_4_SERVER.md:L5`: `4.2.1. Kiến trúc server và giao thức truyền log`
- `04_CHUONG_4_SERVER.md:L57`: `4.2.2. Thiết kế lưu trữ MongoDB: mỗi trận một collection`
- `04_CHUONG_4_SERVER.md:L81`: `4.2.3. Xử lý tiếp nhận, kiểm tra gói tin và ghi MongoDB`
- `04_CHUONG_4_SERVER.md:L95`: `4.2.4. Chống trùng và phục hồi khi cơ sở dữ liệu gián đoạn`
- `04_CHUONG_4_SERVER.md:L105`: `4.2.5. Cài đặt, cấu hình và triển khai trên VPS`
- `05_CHUONG_5_SERVER.md:L1`: `CHƯƠNG 5. KIỂM THỬ VÀ ĐÁNH GIÁ`
- `05_CHUONG_5_SERVER.md:L3`: `5.2. Kiểm thử phần Server`
- `05_CHUONG_5_SERVER.md:L5`: `5.2.1. Kiểm thử tiếp nhận và tính toàn vẹn log`
- `05_CHUONG_5_SERVER.md:L67`: `5.2.2. Kiểm thử gửi trùng, đồng thời và phục hồi dữ liệu`
- `05_CHUONG_5_SERVER.md:L117`: `5.2.3. Kết quả và mức độ đáp ứng yêu cầu Server`
- `05_CHUONG_5_SERVER.md:L165`: `KẾT LUẬN VÀ HƯỚNG PHÁT TRIỂN`
- `06_PHU_LUC_B.md:L1`: `PHỤ LỤC B. GIAO THỨC, DỮ LIỆU VÀ TRIỂN KHAI PHẦN SERVER`
- `06_PHU_LUC_B.md:L3`: `B.1. Cấu trúc gói tin JSON`
- `06_PHU_LUC_B.md:L75`: `B.2. Giao thức truyền dữ liệu`
- `06_PHU_LUC_B.md:L79`: `B.3. Tài liệu trong collection của một trận.`
- `06_PHU_LUC_B.md:L219`: `B.4. Tệp dịch vụ systemd`
- `06_PHU_LUC_B.md:L253`: `B.5. Tệp cấu hình mẫu`
- `06_PHU_LUC_B.md:L273`: `B.6. Ví dụ gọi API`
- `06_PHU_LUC_B.md:L295`: `B.7. Kiểm tra triển khai và mã nguồn`

---

## 3. Kiểm kê Hình ảnh, Bảng biểu, Công thức, Tài liệu tham khảo và Phụ lục

### 3.1. Danh mục Hình ảnh và đối chiếu tệp Assets

#### (a) `MASTER` (`36` hình nội dung + `1` ảnh quốc huy/logo PTIT = `37` tệp ảnh trong `c8_assets/`)

| Dòng | Chú thích hình trong `MASTER` | Tệp ảnh | Kích thước (`px`) | SHA-256 (16 ký tự) |
|---:|---|---|---|---|
| `296` | Hình 1.1. Giao diện Sảnh chính hiển thị cầu thủ đại diện, thanh tài nguyên và hộp thoại cài đặt ngôn ngữ Việt – Anh. | `image2.png` | `1850x559` | `cbe76308c13dee0b` |
| `305` | Hình 1.2. Giao diện lựa chọn màn chơi Chiến dịch PvE, sân Hướng dẫn tương tác và Đấu trường PvP đặt cược Kim cương. | `image3.png` | `1850x1119` | `d6d0a730fc4996b6` |
| `314` | Hình 1.3. Giao diện Tuyển mộ cầu thủ, Quản lý đội hình, Nâng cấp chỉ số và Kho ghép đá nâng bậc. | `image4.png` | `1850x1119` | `3ac92a34d905ca64` |
| `323` | Hình 1.4. Giao diện thi đấu thực tế trên sân 2,5D, cụm điều khiển cảm ứng ngữ cảnh và bảng quyết toán cuối trận. | `image5.png` | `1850x1119` | `9cf7db37dcccba8e` |
| `386` | Hình 1.5. Biểu đồ triển khai kiến trúc tổng thể ba phân hệ Game Client, Log Server và AI Training System. | `image6.png` | `1600x680` | `50a9bc88aabfe472` |
| `489` | Hình 2.1. Biểu đồ thành phần mô hình Client – Server thu thập và phân phối nhật ký trận đấu. | `image7.png` | `1600x540` | `9bceebcef64126a9` |
| `579` | Hình 2.2. Biểu đồ hoạt động quy trình học bắt chước kết hợp chuyên gia hiệu chỉnh (DAgger). | `image8.png` | `1600x560` | `6d5ec5de61900cc0` |
| `664` | Hình 3.1. Biểu đồ hoạt động điều hướng 12 cảnh và luồng thực thi tổng thể của trò chơi. | `image9.png` | `1600x920` | `9ea558b251ffda15` |
| `722` | Hình 3.2. Biểu đồ ca sử dụng của phân hệ Server thu thập và cung cấp nhật ký trận đấu. | `image10.png` | `1143x666` | `ad2b4e494e07859d` |
| `766` | Hình 3.3. Biểu đồ ca sử dụng tổng quan của phân hệ AI. | `image11.png` | `2576x1532` | `d06bb1416af20b7b` |
| `777` | Hình 3.4. Biểu đồ hoạt động ngữ cảnh đầu vào – đầu ra và phạm vi điều khiển của Bot AI. | `image12.png` | `1600x620` | `3acb49d1e77cd939` |
| `802` | Hình 3.5. Biểu đồ hoạt động quy trình huấn luyện, tích hợp và đánh giá Bot AI. | `image13.png` | `1600x620` | `d62c8571ad523e8e` |
| `822` | Hình 3.6. Biểu đồ tuần tự luồng trao đổi dữ liệu nhật ký và mô hình giữa ba phân hệ Game – Server – AI. | `image14.png` | `1600x560` | `7751eaa6091f5300` |
| `896` | Hình 4.1. Biểu đồ lớp kiến trúc ECS, kho thành phần tập thưa ComponentStorage và kho ý định IntentStorage. | `image15.png` | `1600x820` | `212c16475f62765a` |
| `911` | Hình 4.2. Biểu đồ hoạt động chu trình một nhịp mô phỏng (FIXED_DT = 1/60 s) và thứ tự thực thi 16 bước hệ thống ECS. | `image16.png` | `1600x880` | `810f66d33631dafe` |
| `991` | Hình 4.3. Biểu đồ hoạt động xử lý đầu vào, hành động, thể lực và di chuyển nhân vật. | `image17.png` | `1600x840` | `fb583a0b4e156d0b` |
| `1026` | Hình 4.4. Biểu đồ hoạt động tính toán quỹ đạo bóng parabol, xét va chạm lưới quét ngang, nảy sàn hai giai đoạn và chấm điểm. | `image18.png` | `1600x800` | `c6cae69497da7b6d` |
| `1057` | Hình 4.5. Biểu đồ trạng thái vòng đời trận đấu và pha bóng trong thư viện mô phỏng. | `image19.png` | `1600x760` | `f3d2ab6b3db0ee61` |
| `1081` | Hình 4.6. Phản hồi thị giác trực tiếp trên sân (vệt đuôi bóng, sóng chấn động sàn, thông số vận tốc – độ cao chạm, nút ngữ cảnh SPIKE) và hộp thoại Tạm dừng. | `image20.png` | `1850x559` | `f08b937da97ee41c` |
| `1090` | Hình 4.7. Biểu đồ tuần tự giao tiếp qua Hợp đồng giao diện nhị phân C (C-ABI) và cập nhật Tầng trình diễn Unity 6. | `image21.png` | `1600x580` | `58adb4721bbc3c2c` |
| `1132` | Hình 4.8. Biểu đồ thành phần kiến trúc phần mềm của dịch vụ Server thu thập nhật ký. | `image22.png` | `1600x650` | `bf1b280402c360c4` |
| `1149` | Hình 4.9. Biểu đồ tuần tự xử lý một gói tin Action tại dịch vụ Server. | `image23.png` | `1600x620` | `be5f0efb5cf5d0ba` |
| `1166` | Hình 4.10. Biểu đồ lớp cấu trúc tài liệu hai tập hợp matches và frames trong cơ sở dữ liệu MongoDB. | `image24.png` | `1600x520` | `6bfe77eb3fa67bd8` |
| `1181` | Hình 4.11. Biểu đồ hoạt động ghi tệp dự phòng SpoolWriter và tác vụ tự động phục hồi PendingImportJob. | `image25.png` | `1600x580` | `65cf5c4cd5ea9848` |
| `1209` | Hình 4.12. Biểu đồ thành phần phân hệ AI và các hợp đồng dữ liệu với thư viện mô phỏng. | `image26.png` | `1600x580` | `3e1b37d75888a253` |
| `1234` | Hình 4.13. Đoạn trích nhật ký trận đấu thực tế (lược đồ v3, 53 cột) và phân bố nhãn hành động của Bot AI trong trận. | `image27.png` | `1031x411` | `9f15e1ac72fdb887` |
| `1243` | Hình 4.14. Biểu đồ hoạt động đường ống tiền xử lý dữ liệu và huấn luyện mô hình spike_ai. | `image28.png` | `1600x560` | `97ce4b17bb164ec3` |
| `1254` | Hình 4.15. Biểu đồ hoạt động một vòng tự học DAgger có chuyên gia quy tắc trên MatchRunner. | `image29.png` | `1600x620` | `56c14ccb9deef4ea` |
| `1259` | Hình 4.16. Kết xuất dòng lệnh khi thực thi một vòng tự học selfplay_core_v2 trên thư viện mô phỏng mới. | `image30.png` | `1213x376` | `a88d69848eaa7443` |
| `1270` | Hình 4.17. Biểu đồ hoạt động ra quyết định của Bot lai tại mỗi nhịp mô phỏng. | `image31.png` | `1600x620` | `5e2565255e14c34f` |
| `1291` | Hình 4.18. Biểu đồ tuần tự xuất mô hình sang tệp nhị phân .bin và nạp vào AIInputSystem lúc chạy. | `image32.png` | `1600x580` | `567f6cc8862d7cbc` |
| `1298` | Hình 4.19. Biểu đồ tuần tự kiến trúc phân phối mô hình Random Forest nhị phân và tích hợp vào AIInputSystem qua C-ABI. | `image33.png` | `1600x560` | `efd8208d3671d357` |
| `1339` | Hình 4.20. Biểu đồ triển khai công cụ tự chơi không giao diện MatchRunner chạy song song. | `image34.png` | `1600x600` | `2a8786bc9ed7a89f` |
| `1344` | Hình 4.21. Kết xuất dòng lệnh khi chạy 20 trận bằng MatchRunner trên thư viện mô phỏng C++20 mới (~49.600 nhịp/giây). | `image35.png` | `806x363` | `34102d9855416c11` |
| `1351` | Hình 4.22. Cửa sổ trình xem gỡ lỗi C++ độc lập (SpikeMerged) ở chế độ hai Bot tự đấu nhau (SPIKE_BOT_VS_BOT = 1). | `image36.png` | `1918x1084` | `1c78878e806761ea` |
| `1358` | Hình 4.23. Nhật ký tốc độ thực thi khi lập lịch ở SPIKE_TICK_RATE = 60 (a) và SPIKE_TICK_RATE = 1000 (b) trên cùng FIXED_DT = 1/60 s. | `image37.png` | `799x605` | `9651ed768ff3c8b9` |

#### (b) `AI_NEW` (`33` chú thích hình trong chính văn; tổng `43` tệp ảnh gồm `image1` logo, `image36`+`image37` chung `Hình 4.20`, `3` ảnh không chú thích ở `4.2` cũ và `6` ảnh chụp ở `Phụ lục B` cũ)

| Tệp nguồn : Dòng | Chú thích hình trong `AI_NEW` | Tệp ảnh `AI_NEW` | Kích thước (`px`) | SHA-256 | Đối chiếu với `MASTER` |
|---|---|---|---|---|---|
| `02_CHƯƠNG_1_TỔNG_QUAN_ĐỀ_TÀI.md:L31` | Hình 1.1. Giao diện Sảnh chính hiển thị cầu thủ đại diện, thanh tài nguyên và hộp thoại cài đặt hệ thống song ngữ Việt -- Anh. | `image2.png` | `3900x1178` | `4b280da09f3dd8cb` | Khác mã băm / Ảnh riêng nhánh `AI_NEW` |
| `02_CHƯƠNG_1_TỔNG_QUAN_ĐỀ_TÀI.md:L37` | Hình 1.2. Giao diện lựa chọn màn chơi Chiến dịch PvE, sân Hướng dẫn tương tác và Đấu trường đặt cược Kim cương. | `image3.png` | `3900x2360` | `19ff2771acf7c0ee` | Khác mã băm / Ảnh riêng nhánh `AI_NEW` |
| `02_CHƯƠNG_1_TỔNG_QUAN_ĐỀ_TÀI.md:L43` | Hình 1.3. Giao diện Tuyển mộ cầu thủ, Quản lý đội hình, Nâng cấp chỉ số và Kho ghép đá nâng bậc. | `image4.png` | `3900x2360` | `7f9615ee3aa5106d` | Khác mã băm / Ảnh riêng nhánh `AI_NEW` |
| `02_CHƯƠNG_1_TỔNG_QUAN_ĐỀ_TÀI.md:L49` | Hình 1.4. Giao diện thi đấu thực tế trên sân 2,5D, cụm điều khiển cảm ứng ngữ cảnh và bảng quyết toán cuối trận. | `image5.png` | `3900x2360` | `ae3dffb4912a5e10` | Khác mã băm / Ảnh riêng nhánh `AI_NEW` |
| `02_CHƯƠNG_1_TỔNG_QUAN_ĐỀ_TÀI.md:L93` | Hình 1.5. Biểu đồ triển khai kiến trúc tổng thể ba phân hệ Game Client, Log & Model Server và AI Training System. | `image6.png` | `4332x1176` | `22fd614f9fb5d0db` | Khác mã băm / Ảnh riêng nhánh `AI_NEW` |
| `03_CHƯƠNG_2_CƠ_SỞ_LÝ_THUYẾT_VÀ_CÔNG_NGHỆ.md:L65` | Hình 2.1. Mô hình client - server của hệ thống | `image7.png` | `1077x459` | `3eeca9bbc4948913` | Khác mã băm / Ảnh riêng nhánh `AI_NEW` |
| `03_CHƯƠNG_2_CƠ_SỞ_LÝ_THUYẾT_VÀ_CÔNG_NGHỆ.md:L211` | Hình 2.2. Mô hình học bắt chước có chuyên gia hiệu chỉnh (DAgger) áp dụng cho bot bóng chuyền. | `image8.png` | `704x2464` | `2e84558dbe2de61a` | Khác mã băm / Ảnh riêng nhánh `AI_NEW` |
| `04_CHƯƠNG_3_PHÂN_TÍCH_YÊU_CẦU_HỆ_THỐNG.md:L77` | Hình 3.1. Biểu đồ hoạt động điều hướng 12 cảnh và luồng thực thi tổng thể của trò chơi. | `image9.png` | `2710x1816` | `0c64b7d50bbcd358` | Khác mã băm / Ảnh riêng nhánh `AI_NEW` |
| `04_CHƯƠNG_3_PHÂN_TÍCH_YÊU_CẦU_HỆ_THỐNG.md:L153` | Hình 3.2. Biểu đồ Usecase phần Server | `image10.png` | `1143x666` | `ad2b4e494e07859d` | Trùng `100%` `image10.png` |
| `04_CHƯƠNG_3_PHÂN_TÍCH_YÊU_CẦU_HỆ_THỐNG.md:L233` | Hình 3.3. Biểu đồ ca sử dụng tổng quan của phân hệ AI. | `image11.png` | `2576x1532` | `d06bb1416af20b7b` | Trùng `100%` `image11.png` |
| `04_CHƯƠNG_3_PHÂN_TÍCH_YÊU_CẦU_HỆ_THỐNG.md:L241` | Hình 3.4. Biểu đồ ngữ cảnh đầu vào -- đầu ra và phạm vi điều khiển của bot AI. | `image12.png` | `1670x2756` | `6101308e17919f65` | Khác mã băm / Ảnh riêng nhánh `AI_NEW` |
| `04_CHƯƠNG_3_PHÂN_TÍCH_YÊU_CẦU_HỆ_THỐNG.md:L283` | Hình 3.5. Biểu đồ hoạt động quy trình huấn luyện, tích hợp và đánh giá bot. | `image13.png` | `1244x2448` | `cf29d6966a570926` | Khác mã băm / Ảnh riêng nhánh `AI_NEW` |
| `04_CHƯƠNG_3_PHÂN_TÍCH_YÊU_CẦU_HỆ_THỐNG.md:L307` | Hình 3.6. Luồng dữ liệu Game - Server - AI | `image14.png` | `865x696` | `a07663a58811d20f` | Khác mã băm / Ảnh riêng nhánh `AI_NEW` |
| `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L25` | Hình 4.1. Biểu đồ lớp kiến trúc ECS, kho thành phần tập thưa ComponentStorage và kho ý định IntentStorage. | `image15.png` | `2664x1466` | `df92b044d116915e` | Khác mã băm / Ảnh riêng nhánh `AI_NEW` |
| `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L47` | Hình 4.2. Biểu đồ hoạt động chu trình Nhịp mô phỏng 60 Hz và thứ tự thực thi 16 bước hệ thống ECS. | `image16.png` | `2394x1904` | `c6ccf465d15ed714` | Khác mã băm / Ảnh riêng nhánh `AI_NEW` |
| `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L133` | Hình 4.3. Biểu đồ hoạt động xử lý đầu vào, hành động, thể lực và di chuyển nhân vật. | `image17.png` | `2272x2104` | `6d7a3a37ec407f20` | Khác mã băm / Ảnh riêng nhánh `AI_NEW` |
| `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L176` | Hình 4.4. Biểu đồ hoạt động tính toán quỹ đạo bóng parabol, xét va chạm lưới quét ngang, nảy sàn hai giai đoạn và chấm điểm. | `image18.png` | `2088x1758` | `23c443fa47ad4afc` | Khác mã băm / Ảnh riêng nhánh `AI_NEW` |
| `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L223` | Hình 4.5. Biểu đồ trạng thái vòng đời trận đấu và pha bóng trong lõi mô phỏng. | `image19.png` | `2468x1550` | `c807cb9b62c3b8fc` | Khác mã băm / Ảnh riêng nhánh `AI_NEW` |
| `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L261` | Hình 4.6. Phản hồi thị giác trực tiếp trên sân (vệt đuôi bóng, sóng chấn động sàn, thông số vận tốc -- độ cao chạm, nút ngữ cảnh SPIKE) và hộp thoại Tạm dừng. | `image20.png` | `3900x1178` | `9d30edae6ba8e79e` | Khác mã băm / Ảnh riêng nhánh `AI_NEW` |
| `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L269` | Hình 4.7. Biểu đồ tuần tự giao tiếp qua Hợp đồng giao diện nhị phân C (C-ABI) và cập nhật Tầng trình diễn Unity 6. | `image21.png` | `3772x1182` | `e9893b4b2738d038` | Khác mã băm / Ảnh riêng nhánh `AI_NEW` |
| `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L347` | Hình 4.8. Biểu đồ tuần tự xử lý một gói Action | `image23.png` | `793x502` | `c5dfd24492db25d4` | Khác mã băm / Ảnh riêng nhánh `AI_NEW` |
| `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L457` | Hình 4.9. Biểu đồ thành phần phân hệ AI và các hợp đồng dữ liệu với lõi mô phỏng. | `image26.png` | `1284x2424` | `04afcba4b4eb4231` | Khác mã băm / Ảnh riêng nhánh `AI_NEW` |
| `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L489` | Hình 4.10. Một đoạn log trận đấu thực tế (lược đồ v3) và phân bố nhãn hành động của bot ML trong trận. | `image27.png` | `1031x411` | `9f15e1ac72fdb887` | Trùng `100%` `image27.png` |
| `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L497` | Hình 4.11. Biểu đồ hoạt động pipeline tiền xử lý dữ liệu và huấn luyện mô hình. | `image28.png` | `2586x2742` | `0d7feb68edecb07c` | Khác mã băm / Ảnh riêng nhánh `AI_NEW` |
| `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L527` | Hình 4.12. Biểu đồ hoạt động một vòng tự học có chuyên gia quy tắc trên MatchRunner. | `image29.png` | `1418x2898` | `81f364a37f1bed72` | Khác mã băm / Ảnh riêng nhánh `AI_NEW` |
| `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L537` | Hình 4.13. Cửa sổ lệnh khi chạy một vòng tự học selfplay_core_v2 trên lõi mô phỏng mới. | `image30.png` | `1213x376` | `a88d69848eaa7443` | Trùng `100%` `image30.png` |
| `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L545` | Hình 4.14. Biểu đồ hoạt động ra quyết định của bot lai tại mỗi nhịp mô phỏng. | `image31.png` | `1164x2988` | `7a05fffb0bcc9d1b` | Khác mã băm / Ảnh riêng nhánh `AI_NEW` |
| `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L585` | Hình 4.15. Biểu đồ tuần tự xuất mô hình sang tệp .bin và nạp vào AIInputSystem lúc chạy. | `image32.png` | `2190x1362` | `d18dc96e1f25cfb9` | Khác mã băm / Ảnh riêng nhánh `AI_NEW` |
| `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L597` | Hình 4.16. Biểu đồ tuần tự kiến trúc phân phối mô hình Random Forest nhị phân và tích hợp vào AIInputSystem qua C-ABI. | `image33.png` | `3412x1002` | `b96e5d93e8cf7842` | Khác mã băm / Ảnh riêng nhánh `AI_NEW` |
| `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L663` | Hình 4.17. Biểu đồ triển khai công cụ tự chơi MatchRunner chạy song song. | `image34.png` | `1624x1652` | `6b5b9f45a6a54c8f` | Khác mã băm / Ảnh riêng nhánh `AI_NEW` |
| `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L671` | Hình 4.18. Cửa sổ lệnh khi chạy 20 trận bằng MatchRunner trên lõi mô phỏng mới. | `image35.png` | `806x363` | `34102d9855416c11` | Trùng `100%` `image35.png` |
| `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L681` | Hình 4.19. Cửa sổ game khi hai bot đấu nhau (SPIKE_BOT_VS_BOT=1). | `image36.png` | `1918x1084` | `1c78878e806761ea` | Trùng `100%` `image36.png` |
| `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L685` | Hình 4.20. Nhật ký tốc độ khi chạy game ở SPIKE_TICK_RATE = 60 (a) và SPIKE_TICK_RATE = 1000 (b). | `image36.png` + `image37.png` | `799x605` | `9651ed768ff3c8b9` | Trùng `100%` `MASTER image36.png` & `image37.png` (gộp chung 1 chú thích `(a)`, `(b)`) |

#### (c) `SERVER_NEW` (`7` hình = `7` tệp ảnh mới trong `Server_MD_Assets/assets/media/`)

| Tệp nguồn : Dòng | Chú thích hình trong `SERVER_NEW` | Tệp ảnh `SERVER_NEW` | Kích thước (`px`) | SHA-256 | Phạm vi merge |
|---|---|---|---|---|---|
| `02_CHUONG_2_SERVER.md:L21` | Hình 2.1. Mô hình client - server của hệ thống | `image1.png` | `1029x472` | `14c80177b6ae7a0a` | **Thuộc phần Server → ĐƯỢC MERGE** |
| `03_CHUONG_3_SERVER.md:L77` | Hình 3.1. Biểu đồ ca sử dụng phần Server | `image2.png` | `1363x987` | `88e4555121f0ede3` | **Thuộc phần Server → ĐƯỢC MERGE** |
| `03_CHUONG_3_SERVER.md:L165` | Hình 3.2. Luồng dữ liệu Game - Server -- AI | `image3.png` | `874x706` | `af484309a70f8c3c` | **Thuộc mục chung `3.4.2` → KHÔNG tự động merge (chuyển sang `08_PENDING_USER_DECISIONS.md`)** |
| `04_CHUONG_4_SERVER.md:L23` | Hình 4.1. Kiến trúc phần Server. | `image4.png` | `906x538` | `bb08086a5cce2412` | **Thuộc phần Server → ĐƯỢC MERGE** |
| `04_CHUONG_4_SERVER.md:L51` | Hình 4.2. Biểu đồ tuần tự xử lý một gói Action | `image5.png` | `697x738` | `d38bb0260682fca0` | **Thuộc phần Server → ĐƯỢC MERGE** |
| `04_CHUONG_4_SERVER.md:L77` | Hình 4.3. Mô hình dữ liệu MongoDB | `image6.png` | `1297x621` | `728d33b1ab8f001b` | **Thuộc phần Server → ĐƯỢC MERGE** |
| `04_CHUONG_4_SERVER.md:L101` | Hình 4.4. Luồng phục hồi khi cơ sở dữ liệu gián đoạn | `image7.png` | `942x250` | `4c5cb150ac856b92` | **Thuộc phần Server → ĐƯỢC MERGE** |

### 3.2. Kiểm kê Bảng biểu (`43` bảng có đánh số ở `MASTER`, `37` bảng ở `AI_NEW`, `19` bảng ở `SERVER_NEW`)

#### (a) Danh sách bảng trong `MASTER` (`43` bảng)

- `L331`: Bảng 1.1. Nguồn gốc và giấy phép các nhóm tài nguyên trong sản phẩm
- `L351`: Bảng 1.2. So sánh các hướng kiến trúc mô phỏng gameplay trên nền tảng game engine
- `L394`: Bảng 1.3. Phân chia phạm vi công việc và hiện vật bàn giao giữa các thành viên trong nhóm
- `L493`: Bảng 2.1. Đặc điểm của giao thức TCP và ý nghĩa đối với truyền dữ liệu huấn luyện
- `L521`: Bảng 2.2. Lý do lựa chọn hệ quản trị cơ sở dữ liệu hướng tài liệu MongoDB
- `L534`: Bảng 2.3. Cấu hình môi trường máy chủ ảo (VPS) triển khai dịch vụ
- `L630`: Bảng 3.1. Danh mục yêu cầu chức năng và phi chức năng của Thư viện mô phỏng và ứng dụng Unity
- `L649`: Bảng 3.2. Đặc tả các ca sử dụng cốt lõi của phân hệ Game
- `L678`: Bảng 3.3. Đặc tả ba loại bản tin nhật ký trận đấu gửi về máy chủ
- `L690`: Bảng 3.4. Danh mục yêu cầu chức năng của phân hệ Server
- `L705`: Bảng 3.5. Danh mục yêu cầu phi chức năng của phân hệ Server
- `L728`: Bảng 3.6. Đặc tả ca sử dụng UC2 – Tiếp nhận và lưu trữ gói Action
- `L738`: Bảng 3.7. Danh mục các điểm cuối HTTPS REST API chỉ đọc phục vụ phân hệ AI
- `L751`: Bảng 3.8. Quy tắc khóa chống trùng lũy đẳng theo từng loại bản tin
- `L826`: Bảng 3.9. Đối chiếu hợp đồng dữ liệu mục tiêu, tiến hóa phía Unity C# và thiết kế nhánh Server
- `L837`: Bảng 3.10. Đối sánh giao thức Raw TCP cổng 9000 và HTTPS REST API cho thu thập nhật ký di động
- `L849`: Bảng 3.11. Ma trận hợp đồng dữ liệu và điều kiện chấp nhận kỹ thuật tại bốn ranh giới liên phân hệ
- `L956`: Bảng 4.1. Phân tích động học nhảy hai pha và cửa sổ thời gian đập bóng hợp lệ theo chỉ số bật nhảy
- `L1067`: Bảng 4.2. Tổng hợp thiết kế hệ thống cầu thủ, kinh tế nâng cấp và chế độ chơi
- `L1094`: Bảng 4.3. Tóm tắt kiến trúc hợp đồng dữ liệu nhị phân C-ABI giữa Unity 6 và thư viện C++20
- `L1118`: Bảng 4.4. Các thành phần phần mềm của dịch vụ Server thu thập nhật ký
- `L1138`: Bảng 4.5. Danh mục mã phản hồi của dịch vụ Server
- `L1153`: Bảng 4.6. So sánh hai mô hình duy trì kết nối khi gửi nhật ký qua TCP
- `L1191`: Bảng 4.7. Các tham số cấu hình chính trong tệp application.properties của dịch vụ Server
- `L1219`: Bảng 4.8. Danh sách 21 đặc trưng trạng thái đầu vào của mô hình (lược đồ v1)
- `L1274`: Bảng 4.9. Các luật kiểm tra an toàn vật lý và tham số điều khiển chính của Bot lai
- `L1308`: Bảng 4.10. Cấu hình ba mức độ khó của Bot AI đã cài đặt trên thư viện mô phỏng mới
- `L1320`: Bảng 4.11. Danh mục 18 chỉ số kỹ năng làm đầu vào cho mô hình đánh giá năng lực người chơi
- `L1401`: Bảng 5.1. Hiệu năng bước mô phỏng C++20, cầu nối C-ABI và độ bền 100.000 nhịp (Windows x86_64 Release)
- `L1424`: Bảng 5.2. Tổng hợp bốn tầng kiểm thử tự động và hiện trạng kiểm chứng của phân hệ Game
- `L1443`: Bảng 5.3. Danh mục 18 kịch bản kiểm thử T01–T18 của phân hệ Server và hiện trạng thực thi
- `L1475`: Bảng 5.4. Dữ liệu, đối thủ và thiết lập thực nghiệm của phân hệ AI
- `L1491`: Bảng 5.5. Kết quả đánh giá ngoại tuyến (Macro-F1, kiểm định chéo theo trận)
- `L1511`: Bảng 5.6. Dữ liệu người chơi thật và kết quả học bắt chước từ dữ liệu này
- `L1529`: Bảng 5.7. Các mốc cải tiến Bot AI ở giai đoạn 1 (bản Axmol)
- `L1544`: Bảng 5.8. Kết quả các lượt tự học huấn luyện lại ở giai đoạn 2 (lõi C++20 core-os-lib)
- `L1563`: Bảng 5.9. Tổng hợp so sánh các phương án huấn luyện và kết quả âm đã ghi nhận
- `L1576`: Bảng 5.10. Độ khó của ba mức Bot Easy, Medium, Hard đo trên 1.200 người chơi giả lập
- `L1586`: Bảng 5.11. Kết quả so sánh ba mô hình đánh giá năng lực trên 300 người chơi giả lập kiểm tra
- `L1616`: Bảng 5.12. Ma trận truy vết tổng hợp mục tiêu, yêu cầu, phép kiểm chứng và kết quả của MT1–MT4
- `L1714`: Bảng A.1. Quy cách độ lệch byte của các cấu trúc Hợp đồng giao diện nhị phân C-ABI
- `L1737`: Bảng A.2. Bảng ánh xạ 14 mã ý định hành động FinalIntent (0..13) của lõi C++20 và trạng thái đồng bộ Server
- `L1764`: Bảng A.3. Danh mục 12 cảnh màn hình kích hoạt trong cấu hình đóng gói EditorBuildSettings.asset

#### (b) Danh sách bảng trong `AI_NEW` (`37` bảng)

- `02_CHƯƠNG_1_TỔNG_QUAN_ĐỀ_TÀI.md:L55`: Bảng 1.1. Nguồn và giấy phép tài nguyên trong sản phẩm
- `02_CHƯƠNG_1_TỔNG_QUAN_ĐỀ_TÀI.md:L101`: Bảng 1.2. Phân chia phạm vi công việc và hiện vật bàn giao giữa các thành viên trong nhóm
- `03_CHƯƠNG_2_CƠ_SỞ_LÝ_THUYẾT_VÀ_CÔNG_NGHỆ.md:L71`: Bảng 2.1. Đặc điểm của TCP và ý nghĩa với hệ thống
- `03_CHƯƠNG_2_CƠ_SỞ_LÝ_THUYẾT_VÀ_CÔNG_NGHỆ.md:L135`: Bảng 2.2. Lý do chọn MongoDB
- `03_CHƯƠNG_2_CƠ_SỞ_LÝ_THUYẾT_VÀ_CÔNG_NGHỆ.md:L159`: Bảng 2.3. Cấu hình môi trường triển khai
- `04_CHƯƠNG_3_PHÂN_TÍCH_YÊU_CẦU_HỆ_THỐNG.md:L23`: Bảng 3.1. Danh mục yêu cầu chức năng và phi chức năng của phân hệ Game
- `04_CHƯƠNG_3_PHÂN_TÍCH_YÊU_CẦU_HỆ_THỐNG.md:L55`: Bảng 3.2. Đặc tả các ca sử dụng cốt lõi của phân hệ Game
- `04_CHƯƠNG_3_PHÂN_TÍCH_YÊU_CẦU_HỆ_THỐNG.md:L89`: Bảng 3.3. Các loại gói tin game gửi về server
- `04_CHƯƠNG_3_PHÂN_TÍCH_YÊU_CẦU_HỆ_THỐNG.md:L103`: Bảng 3.4. Yêu cầu chức năng của Server
- `04_CHƯƠNG_3_PHÂN_TÍCH_YÊU_CẦU_HỆ_THỐNG.md:L129`: Bảng 3.5. Yêu cầu phi chức năng của Server
- `04_CHƯƠNG_3_PHÂN_TÍCH_YÊU_CẦU_HỆ_THỐNG.md:L155`: Bảng 3.6. Đặc tả ca sử dụng UC2 -- Gửi gói Action
- `04_CHƯƠNG_3_PHÂN_TÍCH_YÊU_CẦU_HỆ_THỐNG.md:L185`: Bảng 3.7. Các endpoint API chỉ đọc cho nhóm AI
- `04_CHƯƠNG_3_PHÂN_TÍCH_YÊU_CẦU_HỆ_THỐNG.md:L201`: Bảng 3.8. Khóa chống trùng theo loại gói
- `04_CHƯƠNG_3_PHÂN_TÍCH_YÊU_CẦU_HỆ_THỐNG.md:L313`: Bảng 3.9. Đối chiếu hợp đồng dữ liệu mục tiêu, hiện trạng phía Unity C# và thiết kế nhánh Server
- `04_CHƯƠNG_3_PHÂN_TÍCH_YÊU_CẦU_HỆ_THỐNG.md:L331`: Bảng 3.10. So sánh Raw TCP và HTTPS REST API cho bài toán gửi nhật ký trận đấu từ thiết bị di động
- `04_CHƯƠNG_3_PHÂN_TÍCH_YÊU_CẦU_HỆ_THỐNG.md:L349`: Bảng 3.11. Đánh giá mức độ sẵn sàng và điều kiện chấp nhận tích hợp giữa ba phân hệ
- `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L103`: Bảng 4.1. Phân tích động học nhảy hai pha và cửa sổ thời gian đập bóng hợp lệ theo chỉ số bật nhảy
- `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L231`: Bảng 4.2. Tổng hợp thiết kế hệ thống cầu thủ, kinh tế nâng cấp và chế độ chơi
- `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L273`: Bảng 4.3. Tóm tắt kiến trúc hợp đồng dữ liệu nhị phân C-ABI giữa Unity 6 và lõi C++20
- `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L303`: Bảng 4.4. Các thành phần của Server
- `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L329`: Bảng 4.5. Mã phản hồi của Server
- `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L351`: Bảng 4.6. So sánh mô hình kết nối
- `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L417`: Bảng 4.7. Các tham số cấu hình chính (tệp application.properties)
- `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L465`: Bảng 4.8. Danh sách 21 đặc trưng trạng thái đầu vào của mô hình (lược đồ v1)
- `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L559`: Bảng 4.9. Các luật kiểm tra an toàn và tham số chính của bot lai
- `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L613`: Bảng 4.10. Ba mức bot đã cài đặt trên lõi mô phỏng mới
- `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md:L637`: Bảng 4.11. 18 chỉ số kỹ năng làm đầu vào của model đánh giá người chơi
- `06_CHƯƠNG_5_KIỂM_THỬ_VÀ_ĐÁNH_GIÁ.md:L49`: Bảng 5.1. Tổng hợp các tầng kiểm thử và hiện trạng kiểm chứng của phân hệ Game
- `06_CHƯƠNG_5_KIỂM_THỬ_VÀ_ĐÁNH_GIÁ.md:L87`: Bảng 5.2. Dữ liệu, đối thủ và thiết lập thực nghiệm của phân hệ AI
- `06_CHƯƠNG_5_KIỂM_THỬ_VÀ_ĐÁNH_GIÁ.md:L115`: Bảng 5.3. Kết quả đánh giá offline (macro-F1, kiểm định chéo theo trận)
- `06_CHƯƠNG_5_KIỂM_THỬ_VÀ_ĐÁNH_GIÁ.md:L143`: Bảng 5.4. Dữ liệu người chơi thật và kết quả học từ dữ liệu này
- `06_CHƯƠNG_5_KIỂM_THỬ_VÀ_ĐÁNH_GIÁ.md:L171`: Bảng 5.5. Các mốc cải tiến bot ML trên bản Axmol
- `06_CHƯƠNG_5_KIỂM_THỬ_VÀ_ĐÁNH_GIÁ.md:L193`: Bảng 5.6. Kết quả các lượt tự học trên lõi mô phỏng core-os-lib
- `06_CHƯƠNG_5_KIỂM_THỬ_VÀ_ĐÁNH_GIÁ.md:L213`: Bảng 5.7. So sánh các phương án huấn luyện và cấu hình hành vi đã thử
- `06_CHƯƠNG_5_KIỂM_THỬ_VÀ_ĐÁNH_GIÁ.md:L237`: Bảng 5.8. Độ khó của ba mức bot đo bằng người chơi giả lập
- `06_CHƯƠNG_5_KIỂM_THỬ_VÀ_ĐÁNH_GIÁ.md:L261`: Bảng 5.9. Kết quả model đánh giá người chơi trên người chơi giả lập
- `06_CHƯƠNG_5_KIỂM_THỬ_VÀ_ĐÁNH_GIÁ.md:L305`: Bảng 5.10. Truy vết mục tiêu, yêu cầu, kiểm thử và kết quả của bốn mục tiêu

#### (c) Danh sách bảng trong `SERVER_NEW` (`19` bảng)

- `02_CHUONG_2_SERVER.md:L29`: Bảng 2.1. Đặc điểm của TCP và cơ chế
- `02_CHUONG_2_SERVER.md:L57`: Bảng 2.2. So sánh Raw TCP và HTTPS đối với nhu cầu của hệ thống
- `02_CHUONG_2_SERVER.md:L121`: Bảng 2.3. Lý do chọn MongoDB
- `02_CHUONG_2_SERVER.md:L145`: Bảng 2.4. Cấu hình môi trường triển khai
- `03_CHUONG_3_SERVER.md:L11`: Bảng 3.1. Các loại gói tin game gửi về server
- `03_CHUONG_3_SERVER.md:L25`: Bảng 3.2. Yêu cầu chức năng của Server
- `03_CHUONG_3_SERVER.md:L51`: Bảng 3.3. Yêu cầu phi chức năng của Server
- `03_CHUONG_3_SERVER.md:L81`: Bảng 3.4. Đặc tả ca sử dụng UC2 -- Gửi gói Action
- `03_CHUONG_3_SERVER.md:L117`: Bảng 3.5. Các endpoint API chỉ đọc cho nhóm AI
- `03_CHUONG_3_SERVER.md:L137`: Bảng 3.6. Khóa chống trùng theo loại gói
- `04_CHUONG_4_SERVER.md:L7`: Bảng 4.1. Các thành phần của Server
- `04_CHUONG_4_SERVER.md:L29`: Bảng 4.2. Mã phản hồi của Server
- `04_CHUONG_4_SERVER.md:L61`: Bảng 4.3. Các loại tài liệu trong collection của một trận
- `04_CHUONG_4_SERVER.md:L109`: Bảng 4.4. Các tham số cấu hình chính (tệp application.properties)
- `05_CHUONG_5_SERVER.md:L13`: Bảng 5.1. Kịch bản kiểm thử tiếp nhận và toàn vẹn
- `05_CHUONG_5_SERVER.md:L69`: Bảng 5.2. Kịch bản kiểm thử gửi trùng, đồng thời, phục hồi
- `05_CHUONG_5_SERVER.md:L95`: Bảng 5.3. Kết quả ba lần chạy kịch bản T15 (20 client đồng thời)
- `05_CHUONG_5_SERVER.md:L119`: Bảng 5.4. Đối chiếu kết quả với yêu cầu Server
- `05_CHUONG_5_SERVER.md:L147`: Bảng 5.5. Truy vết mục tiêu Server

### 3.3. Kiểm kê Công thức toán học có đánh số

- **`MASTER` (`13` công thức có đánh số)**:
  - Chương 2: `(2.1)`–`(2.5)` ở Mục `2.1` (Game) và `(2.6)`–`(2.8)` ở Mục `2.3` (AI).
  - Chương 4: `(4.1)`–`(4.5)` ở Mục `4.1.2` (Game).

- **`AI_NEW` (`10` công thức đánh số đoạn in nghiêng)**:
  - Chương 2: `(2.1)`–`(2.5)` ở Mục `2.1` (Game); **lưu ý ở Mục `2.3` của `AI_NEW`, các biểu thức Random Forest, `F1 / macro-F1` và `tỷ lệ điểm thắng` được viết nội dòng văn bản, không đánh số `(2.6)`–`(2.8)`**.
  - Chương 4: `(4.1)`–`(4.5)` ở Mục `4.1.2` (Game).

- **`SERVER_NEW`**: `0` công thức đánh số riêng (các chỉ số `T15` và quy tắc `_id` trình bày trong bảng và khối mã).

### 3.4. Kiểm kê Tài liệu tham khảo và Phụ lục

- **Tài liệu tham khảo**: Cả `MASTER` và `AI_NEW` đều có **đúng `10` tài liệu tham khảo `[1]`–`[10]` trùng khít 100% về thứ tự và công trình trích dẫn** (`[1]` Pomerleau 1991, `[2]` Ross et al. 2011, `[3]` Briggs & Torczon 1993, `[4]` Microsoft P/Invoke, `[5]` IETF RFC 9293 TCP, `[6]` IETF RFC 9110 HTTP, `[7]` MongoDB 8.0 Unique Indexes, `[8]` Breiman et al. CART 1984, `[9]` Breiman Random Forests 2001, `[10]` Pedregosa et al. Scikit-learn 2011). `SERVER_NEW` không kèm danh mục tài liệu tham khảo riêng.

- **Phụ lục**:
  - `Phụ lục A` (`A.1`–`A.6`, thuộc phần Game): Giữ nguyên `100%` từ `MASTER`.
  - `Phụ lục B` (`B.1`–`B.7`, thuộc phần Server): Được thay thế bằng `06_PHU_LUC_B.md` từ `SERVER_NEW`.
  - `Phụ lục C` (`C.1`–`C.3`, thuộc phần AI): Được thay thế bằng phần `Phụ lục C` trong `09_PHỤ_LỤC.md` (dòng `155`–`193`) từ `AI_NEW`.

# NHẬT KÝ THAY ĐỔI KỸ THUẬT VÀ HỢP NHẤT (`07_CHANGELOG.md`)

Tài liệu này ghi nhận đầy đủ toàn bộ các thao tác hợp nhất nội dung (Giai đoạn 6), chuẩn hóa chỉ mục – tham chiếu chéo – tài nguyên (Giai đoạn 7) và đợt đồng bộ Nội dung chung theo xác nhận của Chủ sở hữu để tạo ra `THESIS_MERGE_OUTPUT/merged/BAO_CAO_MERGED.md` và `BAO_CAO_MERGED.docx` (`166` trang) từ tài liệu gốc `MASTER` (`report/BaoCao_DoAn/C11_BAO_CAO_DO_AN_TOT_NGHIEP_SPIKE_CROSS.docx`).

---

## 1. Đồng bộ bảo toàn 100% tài liệu gốc `MASTER` trước khi hợp nhất

- Đối chiếu tự động từng đoạn văn và từng ô bảng của `C11_BAO_CAO_DO_AN_TOT_NGHIEP_SPIKE_CROSS.docx` với `C11_BAO_CAO_DO_AN_TOT_NGHIEP_SPIKE_CROSS.md` phát hiện và bảo toàn trọn vẹn **`14` chỉnh sửa trực tiếp trên Word của Chủ sở hữu** (`Re-simulation` / `Headless Re-simulation` / `Replay` tại Tóm tắt, Mở đầu, `1.2.2`, `1.3.1`, `3.4.1`; đoạn lập luận thiết kế parabol dạng đỉnh $(a, b, c)$ tại `2.1.2`; căn thức Công thức `(2.4)`; đoạn mở rộng `SimMath` / `SIM_BUILD_DLL` tại `2.1.3`), đạt `0` dòng sai lệch trước khi ghép phần AI và Server mới.
- **Không ghi đè bất kỳ tệp gốc nào** (`C11.docx`, `C11.md`, `C11.pdf`, `AI.zip`, `Server.zip` và toàn bộ mã nguồn dự án được giữ nguyên `100%`).

---

## 2. Các khối nội dung đã hợp nhất ở Giai đoạn 6 (`10` khối AI & Server)

### 2.1. Phân hệ Server (Nguồn: `Tài liệu/Tài liệu phần AI và Server/Server.zip` $\rightarrow$ `Server_MD_Assets/`)
1. **Mục `2.2` (`2.2.1`–`2.2.3`)**: Thay thế Mục `2.2` cũ của `MASTER` bằng `02_CHUONG_2_SERVER.md` (`L3–162`), bổ sung mô hình `TCP + HTTPS`, `Bảng 2.2` (So sánh Raw TCP và HTTPS), cơ chế `upsert` theo `_id` + `HTTP 503` và bộ thư viện Java 17 / MongoDB `8.0.38`.
2. **Mục `3.2` (`3.2.1`–`3.2.3`)**: Thay thế Mục `3.2` cũ của `MASTER` bằng `03_CHUONG_3_SERVER.md` (`L3–160`), cập nhật `FR-S1`–`FR-S10`, `NFR-S1`–`NFR-S5`, biểu đồ Use Case mới, đặc tả `UC2`, `3` endpoint `HTTPS :8443` và quy tắc `_id = -1 / Frame / Long.MAX_VALUE`.
3. **Mục `4.2` (`4.2.1`–`4.2.5`)**: Thay thế Mục `4.2` cũ của `MASTER` bằng `04_CHUONG_4_SERVER.md` (`L3–142`), cập nhật kiến trúc `5` lớp (`Main, Config, Packet, LogStore, LogApiServer`), `7` mã trạng thái HTTP, mô hình `match.<user_id>.<match_id>` trên database `pve_logs`, luồng phục hồi qua `HTTP 503` và cấu hình triển khai VPS Ubuntu `24.04`.
4. **Mục `5.2` (`5.2.1`–`5.2.3`)**: Thay thế Mục `5.2` cũ của `MASTER` bằng `05_CHUONG_5_SERVER.md` (`L3–164`), đưa kết quả kiểm thử thực tế `T01`–`T17` trên VPS (`commit 7bd60ce`), kết quả `3` lần chạy tải `T15` (`10.140` yêu cầu `HTTP 200`), thông số RAM/CPU thực đo, dung lượng `1.001 KB / 5.000 frame` và hai bảng đối chiếu yêu cầu / mục tiêu Server.
5. **`Phụ lục B` (`B.1`–`B.7`)**: Thay thế `Phụ lục B` cũ của `MASTER` bằng `06_PHU_LUC_B.md` (`L1–301`), bao gồm mẫu `3` gói JSON, giao thức `POST /api/v1/logs`, `3` tài liệu BSON trích xuất thực tế từ MongoDB ngày `15/12/2026`, tệp `pve-log-server.service`, `application.properties`, lệnh `curl` và thông tin kho mã `zChvux/ServerGame @ 7bd60ce`.

### 2.2. Phân hệ AI (Nguồn: `Tài liệu/Tài liệu phần AI và Server/AI.zip` $\rightarrow$ `C6_MD_Assets/`)
1. **Mục `2.3` (`2.3.1`–`2.3.4`)**: Thay thế Mục `2.3` cũ của `MASTER` bằng `03_CHƯƠNG_2_CƠ_SỞ_LÝ_THUYẾT_VÀ_CÔNG_NGHỆ.md` (`L177–239`).
2. **Mục `3.3` (`3.3.1`–`3.3.3`)**: Thay thế Mục `3.3` cũ của `MASTER` bằng `04_CHƯƠNG_3_PHÂN_TÍCH_YÊU_CẦU_HỆ_THỐNG.md` (`L223–288`).
3. **Mục `4.3` (`4.3.1`–`4.3.7`)**: Thay thế Mục `4.3` cũ của `MASTER` bằng `05_CHƯƠNG_4_THIẾT_KẾ_VÀ_XÂY_DỰNG_HỆ_THỐNG.md` (`L451–686`), bao gồm cập nhật cân bằng `Easy / Medium` ngày `15/12/2026`, `Bot Expert`, tập `sim_players_v2` và cơ chế đa phân mảnh `Chunk` trên `MatchRunner`.
4. **Mục `5.3` (`5.3.1`–`5.3.7`)**: Thay thế Mục `5.3` cũ của `MASTER` bằng `06_CHƯƠNG_5_KIỂM_THỬ_VÀ_ĐÁNH_GIÁ.md` (`L79–298`), bao gồm thực nghiệm `20` trận Firebase + `ReplayRunner`, kết quả `3` mức Bot sau cân bằng, `Bot Expert`, phân tích `1.920` trận hành vi / `960` trận đa dạng cú đánh và kết quả `Random Forest` đánh giá người chơi (`Macro-F1 = 0,699`).
5. **`Phụ lục C` (`C.1`)**: Thay thế `Phụ lục C` cũ của `MASTER` bằng `09_PHỤ_LỤC.md` (`L155–193`) gồm đầy đủ `18` lệnh tái lập thực nghiệm.

---

## 3. Quy hoạch và ánh xạ 38 tệp Assets (`THESIS_MERGE_OUTPUT/merged/assets/`)

- **Từ `MASTER` (`report/BaoCao_DoAn/c8_assets/`, `15` tệp giữ nguyên tên gốc)**: `image1.png` (biểu trưng bìa), `image2.png`..`image6.png` (`Hình 1.1`..`1.5`), `image9.png` (`Hình 3.1`), `image14.png` (`Hình 3.6`), `image15.png`..`image21.png` (`Hình 4.1`..`4.7`).
- **Từ `SERVER_NEW` (`Server_MD_Assets/assets/media/`, `7` tệp gắn tiền tố `srv_`)**: `srv_image1.png` (`Hình 2.1`), `srv_image2.png` (`Hình 3.2`), `srv_image3.png` (bản lưu đối chiếu), `srv_image4.png`..`srv_image7.png` (`Hình 4.8`..`4.11`).
- **Từ `AI_NEW` (`C6_MD_Assets/assets/media/`, `16` tệp gắn tiền tố `ai_`)**: `ai_image8.png` (`Hình 2.2`), `ai_image11.png`..`ai_image13.png` (`Hình 3.3`..`3.5`), `ai_image26.png`..`ai_image37.png` (`Hình 4.12`..`4.23`).

---

## 4. Các cập nhật chỉ mục kỹ thuật (Giai đoạn 7)

1. **Đánh số lại liên tục Hình ảnh (`36` hình) và Bảng biểu (`48` bảng đánh số)**:
   - Chương 3: `Hình 3.1` (Game), `Hình 3.2` (Server), `Hình 3.3`..`3.5` (AI), `Hình 3.6` (Chung); `Bảng 3.1`..`3.2` (Game), `Bảng 3.3`..`3.8` (Server), `Bảng 3.9`..`3.11` (Chung).
   - Chương 4: `Hình 4.1`..`4.7` (Game), `Hình 4.8`..`4.11` (Server), `Hình 4.12`..`4.23` (AI); `Bảng 4.1`..`4.3` (Game), `Bảng 4.4`..`4.7` (Server), `Bảng 4.8`..`4.11` (AI).
   - Chương 5: `Bảng 5.1`..`5.2` (Game), `Bảng 5.3`..`5.7` (Server), `Bảng 5.8`..`5.15` (AI), `Bảng 5.16` (Chung).
2. **Cập nhật `7` tham chiếu chỉ số bảng trong Phần Chung**: `Bảng 5.12` $\rightarrow$ `Bảng 5.16`; `Bảng 5.3` $\rightarrow$ `Bảng 5.3`–`5.7`; `Bảng 5.5`–`5.11` $\rightarrow$ `Bảng 5.9`–`5.15`.
3. **Chuẩn hóa định dạng Markdown & Word**: Chuyển `31` bảng Pandoc sang bảng Markdown chuẩn có `tblHeader` lặp đầu trang và `keep_with_next`; thống nhất vị trí chú thích hình dưới ảnh và chú thích bảng trên bảng.

---

## 5. Đợt cập nhật đồng bộ Nội dung chung theo xác nhận của Chủ sở hữu (`29` vị trí)

Sau khi hoàn tất kiểm tra Giai đoạn 8 ban đầu (đã lưu bản sao trước đồng bộ tại `scratch/backup_pre_sync/BAO_CAO_MERGED_presync.*`), theo xác nhận trực tiếp của Chủ sở hữu (*"đã chạy VPS và phương thức gửi là HTTPS"* $\rightarrow$ *"sửa cho tôi"*), các cập nhật đồng bộ sau đã được áp dụng:
1. **Đồng bộ kiến trúc & thực nghiệm `SERVER_NEW` (`DEC-C01`) và `AI_NEW` (`DEC-C02`) vào Nội dung chung**:
   - Cập nhật `TÓM TẮT NỘI DUNG ĐỒ ÁN`, `PHÂN CÔNG CÔNG VIỆC`, `MỞ ĐẦU` (`MT2`, `MT3`, `Phạm vi`, `Sản phẩm`), `Bảng 1.3`, `Mục 3.4.2 (Bảng 3.9)`, `Mục 3.4.3 (Bảng 3.11)`, `Mục 4.4.1 (Ranh giới 2, 3, 4)`, `Mục 5.4.1`, `Bảng 5.16`, `Mục 5.4.2`, `Mục 5.5` và `KẾT LUẬN VÀ HƯỚNG PHÁT TRIỂN` (`Mục 2, 3, 4`, `Hướng phát triển #1`).
2. **Sửa `4` lỗi thông số/chính tả nhỏ đã được xác minh mã nguồn (`DEC-H01`, `DEC-M01`, `DEC-L01`)**:
   - `Mục 2.1.3`: thêm khoảng trắng `.Do` $\rightarrow$ `. Do`.
   - `Mục 3.2.1`: `FR-S3` (`Frame là số nguyên không âm`), `NFR-S2` (`hiện 1 MB`).
   - `Mục 5.3.3`: *"kênh TCP tới máy chủ Java ở mục 4.2"* $\rightarrow$ *"kênh HTTPS tới máy chủ Java ở mục 4.2"*.
   - `Phụ lục A.3 (Bảng A.2)`: cập nhật cột trạng thái hỗ trợ của Server cho các nhãn hành động `Slide, Serve, SpikeLight/Medium/Strong, PrepareAttackServe, LaunchAttackServe` theo `Packet.java @ 7bd60ce`.
3. **Biên dịch lại `BAO_CAO_MERGED.docx` và cập nhật trường tự động trên Microsoft Word (`Repaginate` + `Fields.Update` `2` lượt)**: hoàn tất Mục lục / Danh mục hình / Danh mục bảng tự động, `0` lỗi tham chiếu.

---

## 6. Đợt chuẩn hóa toàn bộ từ vựng phần Game sang thuật ngữ tiếng Anh chuyên ngành + Bảng giải nghĩa đầu báo cáo

Theo chỉ thị của Chủ sở hữu (*"dùng từ tiếng anh thay thế toàn bộ, và thêm phần viết tắt giải nghĩa ở đầu báo cáo là được"*, đã lưu bản sao tại `scratch/backup_pre_en_terms/`):
1. **Nâng cấp chương đầu báo cáo thành `DANH MỤC KÍ HIỆU, CHỮ VIẾT TẮT VÀ THUẬT NGỮ TIẾNG ANH`**: gồm `3` bảng (`29` chữ viết tắt, `21` thuật ngữ tiếng Anh chuyên ngành sử dụng thống nhất, `9` dòng ký hiệu toán học & đơn vị mô phỏng).
2. **Thực thi `103` cập nhật đồng nhất thuật ngữ trên `12` nhóm khái niệm phần Game & Nội dung chung (`T01`–`T12`)**: thống nhất dùng `Re-simulation` / `Headless Re-simulation`, `Headless`, `AABB`, `Frame`, `ComponentPool` (`Sparse-Set`), `Gacha` (`ShopScouting`), `Guard-Break Shank`, `Attack Serve` / `Serve`, `Slow-Motion`, `Simulation Runtime` C++20, `12 Scene`, `DedicatedSpike` / `Bump / Set / Spike / Slide`, `` `data` / `NativeSimData` `` và thống nhất `18 cầu thủ` (`0` biến thể đồng nghĩa tiếng Việt cũ còn sót, bảo toàn `100%` tên đề tài chính thức và không can thiệp phần riêng của AI/Server).

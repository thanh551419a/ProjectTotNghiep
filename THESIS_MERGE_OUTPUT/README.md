# GÓI BÀN GIAO RÀ SOÁT, SO SÁNH VÀ HỢP NHẤT BÁO CÁO ĐỒ ÁN TỐT NGHIỆP (`THESIS_MERGE_OUTPUT`)

Thư mục này chứa toàn bộ sản phẩm của quy trình **8 giai đoạn rà soát, đối chiếu, hợp nhất có kiểm soát phân quyền**, đồng bộ Nội dung chung theo xác nhận của Chủ sở hữu và kiểm toán đồng nhất từ vựng phần Game giữa ba phiên bản báo cáo đồ án tốt nghiệp:
- **`MASTER`**: `report/BaoCao_DoAn/C11_BAO_CAO_DO_AN_TOT_NGHIEP_SPIKE_CROSS.docx` (bản gốc duy nhất để hợp nhất, đã bảo toàn đầy đủ cả 14 chỉnh sửa trực tiếp trên Word của Chủ sở hữu).
- **`AI_NEW`**: `Tài liệu/Tài liệu phần AI và Server/AI.zip` (`C6_MD_Assets/` — bản mới của thành viên phụ trách AI Lại Duy Đông).
- **`SERVER_NEW`**: `Tài liệu/Tài liệu phần AI và Server/Server.zip` (`Server_MD_Assets/`, xuất từ `BaoCaoDoAn(3).docx` — bản mới của thành viên phụ trách Server Chu Quang Vũ).

Toàn bộ tài liệu gốc và mã nguồn dự án được giữ nguyên `100%` (kiểm chứng trùng mã băm `SHA-256`).

---

## 1. Cấu trúc thư mục bàn giao

```text
THESIS_MERGE_OUTPUT/
├── review/
│   ├── 01_SOURCE_MAPPING.md              # GĐ 1: Xác minh 3 nguồn, phân quyền sở hữu & ánh xạ mục/hình/bảng/công thức
│   ├── 02_AI_SERVER_REVIEW.md            # GĐ 2: Đối chiếu & phân loại chi tiết thay đổi phần AI và phần Server
│   ├── 03_GAME_COMPARISON.md             # GĐ 3: So sánh phần Game giữa MASTER và AI_NEW (11 tiêu chí, bảng 7 cột)
│   ├── 04_SHARED_CONTENT_COMPARISON.md   # GĐ 4: So sánh 15 hạng mục Nội dung chung & phát hiện thông tin lỗi thời
│   ├── 05_MERGE_PLAN.md                  # GĐ 5: Kế hoạch merge chi tiết từng khối, quy hoạch 38 assets & đánh số lại
│   ├── 06_FINAL_REVIEW.md                # GĐ 8: Kiểm định chất lượng cuối cùng sau merge & đồng bộ (166 trang)
│   ├── 07_CHANGELOG.md                   # GĐ 7–8: Nhật ký đầy đủ các khối đã merge, đánh số lại & 29 điểm đồng bộ
│   ├── 08_PENDING_USER_DECISIONS.md      # Trạng thái các quyết định đã xử lý (RESOLVED) và còn mở (OPEN)
│   └── 09_GAME_TERMINOLOGY_AUDIT.md      # Kiểm toán lần cuối 12 nhóm từ vựng trùng nghĩa & 5 cặp khác nghĩa phần Game
├── merged/
│   ├── BAO_CAO_MERGED.docx               # Quyển báo cáo Word hoàn chỉnh (166 trang A4, đã cập nhật TOC/LOF/LOT)
│   ├── BAO_CAO_MERGED.md                 # Nguồn Markdown chuẩn hóa tương ứng 1-1 với BAO_CAO_MERGED.docx
│   └── assets/                           # 38 tệp ảnh PNG không xung đột tên (15 MASTER + 7 srv_* + 16 ai_*)
└── README.md                             # Tài liệu hướng dẫn tổng quan gói bàn giao
```

---

## 2. Tóm tắt trạng thái hiện tại của `BAO_CAO_MERGED.docx` (`166` trang)

- **Phần Game (`1.1, 1.2.1, 2.1, 3.1, 4.1, 5.1, Phụ lục A`) & Bảng giải nghĩa đầu báo cáo**: Bảo toàn `100%` nội dung học thuật và số liệu từ `MASTER`, đồng thời theo chỉ thị của Chủ sở hữu đã chuẩn hóa đồng loạt `12` nhóm khái niệm dễ trôi từ (`103` vị trí) sang **thuật ngữ tiếng Anh chuyên ngành thống nhất** (`Re-simulation / Headless Re-simulation`, `Headless`, `AABB`, `Frame`, `ComponentPool / Sparse-Set`, `Gacha`, `Guard-Break Shank`, `Attack Serve / Serve`, `Slow-Motion`, `Simulation Runtime`, `12 Scene`, `DedicatedSpike`) kèm chương **`DANH MỤC KÍ HIỆU, CHỮ VIẾT TẮT VÀ THUẬT NGỮ TIẾNG ANH`** (`29` chữ viết tắt + `21` thuật ngữ tiếng Anh chuyên ngành + `9` dòng ký hiệu) ở đầu báo cáo (`review/09_GAME_TERMINOLOGY_AUDIT.md`).
- **Phần Server (`2.2, 3.2, 4.2, 5.2, Phụ lục B`) & Phần AI (`2.3, 3.3, 4.3, 5.3, Phụ lục C`)**: Đã hợp nhất trọn vẹn từ `SERVER_NEW` và `AI_NEW`, đồng thời sửa `FR-S3` (`không âm`), `NFR-S2` (`1 MB`) và `5.3.3` (`kênh HTTPS`).
- **Nội dung chung (`Tóm tắt`, `Phân công`, `Mở đầu`, `Bảng 1.3`, `3.4.2`, `3.4.3`, `4.4.1`, `5.4.1`, `Bảng 5.16`, `5.4.2`, `5.5`, `Kết luận`)**: Đã được cập nhật đồng bộ `100%` với kiến trúc `HTTPS POST /api/v1/logs` cổng `8443` + kết quả `T01`–`T17` trên VPS Ubuntu `24.04` của Server và kết quả thực nghiệm cân bằng `Easy/Medium` + `Bot Expert` + `Random Forest Macro-F1 = 0,699` ngày `15/12/2026` của AI.
- **Chỉ mục toàn quyển**: `36` hình (`Hình 1.1`..`Hình 4.23`), `48` bảng đánh số (`Bảng 1.1`..`Bảng 5.16`, `Bảng A.1`..`Bảng A.3`), `226` dòng tự động trong Mục lục / Danh mục hình / Danh mục bảng, `0` lỗi tham chiếu chéo.

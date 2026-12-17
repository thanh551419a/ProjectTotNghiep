# GIAI ĐOẠN 8 — KIỂM TRA CHẤT LƯỢNG CUỐI CÙNG SAU MERGE & ĐỒNG BỘ (`06_FINAL_REVIEW.md`)

Tài liệu này ghi nhận kết quả kiểm tra chất lượng cuối cùng đối với gói tài liệu hợp nhất tại `THESIS_MERGE_OUTPUT/merged/BAO_CAO_MERGED.md` và `BAO_CAO_MERGED.docx` (`166` trang A4, biên dịch trên nền quy cách Học viện Công nghệ Bưu chính Viễn thông – Khoa CNTT 1) sau khi hoàn tất hợp nhất Giai đoạn 6–7 và đồng bộ Nội dung chung theo xác nhận của Chủ sở hữu, tuân thủ quy tắc của hai skill `bachelor-thesis-writing` và `bachelor-thesis-review` (tự kiểm định trong phiên làm việc – *self-check*, không thay thế đánh giá hay phê duyệt của Giảng viên hướng dẫn và Hội đồng).

---

## 1. Bảng kiểm định tự động 10 tiêu chí bắt buộc

| STT | Tiêu chí kiểm định | Phương pháp kiểm chứng tự động | Kết quả thực đo |
|---:|---|---|---|
| **1** | **Không mất nội dung phần Game** | So sánh đối xứng ký tự trên cả `7` phân vùng phần Game (`1.1`, `1.2.1`, `2.1`, `3.1`, `4.1`, `5.1`, `Phụ lục A`) với bản gốc `MASTER` (`C11.docx`). | **`5/7` phân vùng trùng khít `100,00%` từng ký tự**; `2` phân vùng còn lại chỉ chứa đúng `2` cập nhật đã được Chủ sở hữu duyệt (`1` dấu cách `. Do` tại `2.1.3` và cột trạng thái hỗ trợ của Server mới tại `Bảng A.2`). `0` câu chữ hay số liệu phần Game bị mất. |
| **2** | **Kiểm soát chặt mọi cập nhật ở Nội dung chung** | Đối chiếu `unified_diff` trước và sau đợt đồng bộ được Chủ sở hữu phê duyệt (`scratch/backup_pre_sync/` vs `BAO_CAO_MERGED.md`). | **`100%` thay đổi nằm đúng trong `29` vị trí đồng bộ đã được Chủ sở hữu xác nhận** (`DEC-C01`, `DEC-C02`, `DEC-H01`, `DEC-M01`, `DEC-L01`), đã ghi đầy đủ tại `07_CHANGELOG.md` Mục 5. |
| **3** | **Phần AI và Server cập nhật đúng nguồn** | Kiểm chứng đối chiếu `5` khối AI (`2.3, 3.3, 4.3, 5.3, Phụ lục C`) với `AI.zip` và `5` khối Server (`2.2, 3.2, 4.2, 5.2, Phụ lục B`) với `Server.zip`. | **Đúng nguồn `100%`** (`31/31` bảng, `22` hình mới AI+Server và toàn bộ khối JSON/cấu hình/tập lệnh `Phụ lục B, C` được bảo toàn; chỉ sửa `3` lỗi chữ nhỏ đã xác minh code là `FR-S3 không âm`, `NFR-S2 1 MB` và `5.3.3 kênh HTTPS`). |
| **4** | **Không trùng chương, mục, hình ảnh hoặc bảng biểu ngoài chủ ý** | Quét tần suất (`Counter`) trên toàn bộ tiêu đề `# / ## / ###` (`142` tiêu đề cấp mục lục), chú thích `*Hình X.Y.*` (`36` hình) và `*Bảng X.Y.*` (`48` bảng đánh số). | **`0` tiêu đề chương/mục trùng, `0` số hình trùng, `0` số bảng trùng.** Đánh số liên tục chặt chẽ trong từng chương. |
| **5** | **Không có đường dẫn assets bị lỗi** | Kiểm tra tồn tại tệp vật lý cho toàn bộ `37` liên kết `![](assets/...)` trong `BAO_CAO_MERGED.md` và kiểm kê `word/media/` trong `BAO_CAO_MERGED.docx`. | **`0` đường dẫn lỗi.** `37/37` liên kết trong Markdown trỏ tới tệp PNG hợp lệ trong `merged/assets/`; `37/37` ảnh nhúng đầy đủ trong `word/media/`. |
| **6** | **Không có tham chiếu chéo bị lỗi** | Quét đối chiếu mọi tham chiếu `Hình X.Y`, `Bảng X.Y`, `Mục X.Y(.Z)`, `Phụ lục A/B/C`, `Công thức (X.Y)` và trích dẫn `[1]`–`[10]` với tập đích thực tế; quét chuỗi lỗi trường Word (`Error!`, `Lỗi!`). | **`0` tham chiếu hình/bảng/mục/phụ lục/công thức/trích dẫn lỗi, `0` chuỗi lỗi trường Word.** |
| **7** | **Không có số liệu bị tự ý sửa hoặc tự bịa** | Kiểm tra bảo toàn số liệu thực nghiệm và đăng ký vào `evidence/claims.csv` (để trống cột `verified` theo Rule 5). | **Bảo toàn `100%` số liệu thực nghiệm gốc.** Lỗi dán nhầm chuỗi thông báo JSON ở dòng `T08` và thiếu vế `404` ở `T12` trong `Bảng 5.3` không bị tự bịa thay thế mà giữ nguyên để thành viên Server chạy lại `curl` xác nhận (`DEC-C03`). |
| **8** | **Không có nội dung kỹ thuật do AI tự tạo không có nguồn** | Rà soát toàn bộ đoạn văn trong `BAO_CAO_MERGED.md`. | **`0` đoạn văn kỹ thuật hay số liệu tự tạo.** `100%` nội dung văn bản và số liệu đều có nguồn từ `MASTER`, `AI_NEW`, `SERVER_NEW` và mã nguồn dự án. |
| **9** | **Không có mâu thuẫn bị che giấu** | Đối chiếu toàn bộ các vấn đề còn mở trong `08_PENDING_USER_DECISIONS.md` và báo cáo từ vựng `09_GAME_TERMINOLOGY_AUDIT.md`. | **Minh bạch `100%`:** Mâu thuẫn xuyên chương giữa phần Chung và AI/Server mới đã được giải quyết; các điểm còn chờ thành viên (`T08/T12`, `Hình 4.8 cổng 84430`, các thẻ `[MISSING]` hành chính) và `12` nhóm từ vựng phần Game được liệt kê tường minh. |
| **10** | **Tài liệu Word cuối cùng mở và sử dụng bình thường; tệp gốc an toàn** | Mở `BAO_CAO_MERGED.docx` bằng Microsoft Word 16.0 COM, chạy `Repaginate` + `Fields.Update` `2` lượt, lưu và đọc lại bằng `python-docx`; kiểm tra lại mã băm `SHA-256` của `4` tệp gốc. | **`BAO_CAO_MERGED.docx` (`166` trang, `1.084` đoạn văn, `79` bảng Word, `226` dòng tự động trong Mục lục + Danh mục hình + Danh mục bảng) mở và lưu sạch `0` lỗi.** Cả `4` tệp gốc (`C11.docx`, `C11.md`, `AI.zip`, `Server.zip`) giữ nguyên `100%` mã băm `SHA-256` ban đầu. |

---

## 2. Tóm tắt các hạng mục còn mở trước khi in nộp chính thức (`self-check`)

1. **Cổng 1 & 2 (Trung thực biên bản & Nhất quán hình vẽ):**
   - Nhờ Chu Quang Vũ chạy lại `curl` dán đúng thông báo lỗi thực tế của kịch bản `T08` và vế `404` của `T12` vào `Bảng 5.3` (`DEC-C03`), đồng thời xuất lại ảnh `Hình 4.8` (`srv_image4.png`) sửa `cổng 84430` $\rightarrow$ `cổng 8443` (`DEC-H02`).
   - Điền nốt các thẻ `[MISSING]` hành chính (mã lớp của Vũ và Đông trên bìa, xác nhận cá nhân ở Khai báo AI & đầu Chương 5, tháng/năm truy cập `[4]`–`[7]`, hai đoạn nhận định chung của nhóm) và tự ký `docs/sign-off.md` (`DEC-H03`).
2. **Cổng 5 (Đồng nhất thuật ngữ phần Game — ĐÃ XỬ LÝ):**
   - Toàn bộ `12` nhóm từ vựng đồng nghĩa trong phần Game & Nội dung chung (`103` vị trí) đã được chuẩn hóa sang thuật ngữ tiếng Anh chuyên ngành thống nhất kèm bảng giải nghĩa `29` chữ viết tắt + `21` thuật ngữ chuyên ngành ở đầu báo cáo (`review/09_GAME_TERMINOLOGY_AUDIT.md` & `docs/terms.md`, kiểm chứng tự động `0` biến thể đồng nghĩa cũ còn sót).

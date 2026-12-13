# BÁO CÁO RÀ SOÁT HỌC THUẬT ĐỒ ÁN TỐT NGHIỆP (`bachelor-thesis-review`)

- **Đề tài:** Xây dựng game bóng chuyền 2D tích hợp bot AI học từ hành vi người chơi
- **Đơn vị / Hồ sơ định dạng:** Học viện Công nghệ Bưu chính Viễn thông (PTIT) — Khoa Công nghệ Thông tin (`.thesis/profile.json`)
- **Tài liệu được rà soát:**
  - Bộ tệp nguồn Markdown: `thesis/00-front-va-mo-dau.md` đến `thesis/05-chuong-5-kiem-thu-ket-luan-phu-luc.md`
  - Tài liệu Microsoft Word chính thức: `BAO_CAO_DO_AN_TOT_NGHIEP_SPIKE_CROSS.docx` (`114` tiêu đề mục, `20` hình gồm `10` khung giữ chỗ ảnh giao diện trống và `10` biểu đồ kỹ thuật Visual Paradigm, `17` bảng dữ liệu)
  - Sổ truy vết số liệu: `evidence/claims.csv` (`67` thông số định lượng) và biên bản máy kiểm `docs/gate-record.md`
- **Chế độ rà soát:** Tự kiểm cùng phiên (*Same-session self-check* theo Quy tắc 7 của kỹ năng `bachelor-thesis-review`; cột xác nhận của sinh viên trong `evidence/claims.csv`, `docs/ai-log.md`, `docs/gate-record.md` và tệp `docs/sign-off.md` được giữ trống nguyên vẹn cho tác giả).

---

## 1. Tổng hợp kết quả kiểm tra qua 5 cổng (`Gate 1` – `Gate 5`)

Quá trình rà soát được thực hiện qua hai vòng chạy công cụ `check_thesis.py` kết hợp kiểm tra chéo thủ công đối với mã nguồn C++20 (`HEAD`), dự án Unity 6, nhánh `origin/feat/dong` và tài liệu báo cáo nhánh Server (`BaoCaoDoAn.md`):

| Cổng rà soát | Kết quả vòng 1 (trước hiệu chỉnh) | Kết quả vòng cuối (sau hiệu chỉnh) | Đánh giá chuyên môn |
|---|---|---|---|
| **Gate 1 — Trung thực học thuật (`Honesty`)** | `5` lỗi đường dẫn nhánh từ xa `origin/feat/dong:...` trong `claims.csv`; lệch tham số giới hạn khung gói Server (`1 MB` vs `10 MiB` trong `BaoCaoDoAn.md`). | **`0` lỗi đường dẫn nguồn** trên toàn bộ `67` dòng `claims.csv`; đồng bộ chính xác `10 MiB`, mã phản hồi `OK/DUPLICATE/OK_PENDING/ERR_SIZE/ERR_FORMAT` và bảng `T01`–`T18` theo `BaoCaoDoAn.md`. Còn `22` nhãn `[MISSING]` chủ đích trung thực. | **Đạt yêu cầu trung thực:** Không có số liệu bịa đặt, không có trích dẫn giả, phân tách minh bạch giữa phần đã chạy thực tế và phần chờ hợp nhất. |
| **Gate 2 — Logic & Lập luận (`Logic`)** | `0` cảnh báo mức cao/vừa; có các từ khẳng định tuyệt đối mức thấp ở mô tả bất biến biên dịch. | **`0` cảnh báo mức cao, `0` cảnh báo mức vừa.** Mọi mệnh đề bất biến (`static_assert`, chỉ mục duy nhất MongoDB) đều nêu rõ phạm vi kỹ thuật áp dụng. | **Đạt:** Chuỗi lập luận khép kín từ bài toán $\rightarrow$ mục tiêu $\rightarrow$ thiết kế $\rightarrow$ kiểm chứng $\rightarrow$ kết luận. |
| **Gate 3 — Bố cục & Cấu trúc (`Structure`)** | `10` cảnh báo mức cao do dòng `[[SCREENSHOT_PLACEHOLDER]]` chưa tách dòng chú thích `*Hình 1.x...*` riêng; `1` cảnh báo mức vừa ở lời dẫn `Bảng 5.1`. | **`0` cảnh báo (`0 high, 0 medium, 0 low`).** Toàn bộ `20` hình và `17` bảng đều được giới thiệu trong chính văn trước khi xuất hiện và đánh số liên tục theo từng chương. | **Đạt tuyệt đối:** Đúng khung đề cương nhóm, bảo toàn `100%` ca sử dụng hiện có (`UCTQ`) và giữ nguyên các đề mục trống của phần AI. |
| **Gate 4 — Trình bày & Định dạng (`Format`)** | `1` biểu thức căn thức lồng nhau `(2.3)` và `5` ký hiệu mũi tên LaTeX bên trong chữ đậm trong bản dựng `.docx` đầu tiên. | **`0` cảnh báo định dạng; `0` mã Markdown/LaTeX thô sót lại** trong cả `712` đoạn văn và `35` khung/bảng của tệp `.docx`. | **Đạt tuyệt đối:** Chuẩn khổ A4 PTIT, trường `TOC` động, đánh số trang La Mã phần đầu và Ả Rập từ `MỞ ĐẦU`, `10` ảnh PNG `scale=2` sắc nét không chồng chữ. |
| **Gate 5 — Văn phong học thuật (`Style`)** | `8` cảnh báo mức vừa do từ tâng bốc/trùng danh sách hype (`hoàn hảo`, `toàn diện`, `tối ưu`, và thuật ngữ `đột phá` trùng từ khóa hype); mật độ dấu gạch dài ở Chương 2. | **`0` cảnh báo mức cao, `0` cảnh báo mức vừa.** Đã chuẩn hóa *Breakthrough* thành `nâng bậc giới hạn` / `Đá nâng bậc` khớp `docs/terms.md` và loại bỏ toàn bộ từ sáo rỗng. | **Đạt:** Văn phong học thuật tiếng Việt khách quan, không dùng đại từ ngôi thứ nhất trong các chương kỹ thuật, giữ nguyên định danh mã nguồn gốc. |

---

## 2. Kiểm tra chuỗi khép kín Mục tiêu – Phương pháp – Hiện vật – Kết luận (`Gate 2`)

| Mục tiêu tại Mở đầu (`Mục 2.1`) | Thiết kế & Phương pháp (Chương 2, 3, 4) | Bằng chứng & Kiểm thử (Chương 5) | Kết luận đối ứng (`Kết luận & Bảng 5.4`) | Đánh giá độ khớp |
|---|---|---|---|---|
| **MT1:** Lõi mô phỏng bóng chuyền 2D tất định C++20 ECS `60 Hz` | `ComponentPool<T>` tập thưa (`Hình 4.1`), chu trình `16` bước `60 Hz` (`Hình 4.2`), parabol giải tích `(2.1)–(2.3)`, va chạm lưới quét ngang (`Hình 4.4`), nhảy `2` pha ngưỡng `80%`, `Stamina/Shank`, `Slide`, chuyển động chậm `1/10` (`Bảng 4.1`, `Hình 4.3`, `Hình 4.5`). | `SimulationNativeTest`, `SimulationArchTest`, `P02InputContractTest`, `SimSnapshotCoverageTest` (`Mục 5.1.1–5.1.2`, `Bảng 5.1`). | `Kết luận — Mục 1 (ý 1)` tổng kết đúng phạm vi lõi C++20 đã hoàn thành, không tuyên bố vượt quá thể thức `1v1` đang bật. | **Khớp chặt chẽ** |
| **MT2:** Hợp đồng `C-ABI` không rác bộ nhớ & Tầng trình diễn đa nền tảng Unity 6 | Bố cục `#pragma pack(4)` `36 B / 156 B / 4772 B` (`Bảng 4.3`), nạp nóng bản sao bóng, `SimulationDataTable` hai bộ đệm (`Hình 4.6`), `12` cảnh sản phẩm (`Hình 1.1..1.10`, `Hình 3.1`, `Bảng 4.2`, `Bảng 4.4`), cấu hình mặt sân JSON lúc chạy khắc phục lỗi `level9` trên Android IL2CPP. | `static_assert` trong `SimulationApi.h`, `UnityDecoderHarness`, các bộ kiểm thử Unity `P02`–`P05` và kiểm tra nhị phân `level8..level11` trong gói APK (`Mục 5.1.3–5.1.4`). | `Kết luận — Mục 1 (ý 2, 3)` phản ánh trung thực kết quả đóng gói Windows `x86_64` và Android `arm64-v8a`. | **Khớp chặt chẽ** |
| **MT3:** Chuẩn hóa giao thức thu thập nhật ký Client – Server (`Start/Action/End`) | Đối chiếu ba gói JSON mục tiêu với `MatchRallyLogClient.cs`, `NetworkClient.cs` và `BaoCaoDoAn.md` (`Bảng 3.3–3.5`, `Hình 4.7`, `Bảng 4.5`); phân tích `6` nhóm tiêu chí Raw TCP vs HTTPS (`Bảng 3.6`). | Khung `18` ca kiểm thử `T01`–`T18` (`Bảng 5.2`, `Bảng 5.3`) giữ trung thực nhãn `[MISSING]` cho các ô số đo VPS chờ nhánh Server điền. | `Kết luận — Mục 1 (ý 4)` & `Mục 2` nêu rõ trạng thái đã chốt hợp đồng & kiến trúc, đang chờ đồng bộ bộ gửi HTTPS và số đo VPS. | **Khớp & trung thực** |
| **MT4:** Đánh giá và thiết kế kiến trúc tích hợp mô hình AI học hành vi | Phân biệt `4` thực thể dữ liệu (vector đặc trưng, vector xác suất, tham số rừng cây `Random Forest`, không có `embedding vector`), chỉ ra `7` thay đổi vật lý giữa `feat/dong` và `HEAD` (`Mục 3.4.1`), thiết kế định dạng `.srf` và cổng `Sim_LoadAiModelFromMemory` có `GoldenTest` + quay lui Bot quy tắc (`Mục 4.3.5`, `Hình 4.8`). | Điều kiện chấp nhận tích hợp tại `Bảng 3.7` và phân tích giới hạn độ lệch vật lý `+115 px` tại `Mục 5.4.2`; giữ trống `Mục 5.3` cho thực nghiệm của thành viên AI. | `Kết luận — Mục 1 (ý 4)` & `Mục 4 (ý 1)` xác định rõ yêu cầu bắt buộc phải huấn luyện lại trên lõi `HEAD` trước khi kích hoạt mô hình học máy. | **Khớp & trung thực** |

---

## 3. Dự báo câu hỏi phản biện sắc bén nhất của Hội đồng và hướng trả lời chuẩn bị sẵn

- **Phản biện trọng tâm từ Hội đồng chấm đồ án:**
  > *"Tên đề tài là 'Xây dựng game bóng chuyền 2D tích hợp bot AI học từ hành vi người chơi', nhưng hiện tại bản đóng gói chính đang chạy Bot quy tắc cơ sở, bộ gửi log C# đang tắt và mô hình Random Forest trên nhánh `feat/dong` chưa ghép vào nhánh chính. Vậy đóng góp thực chất của phần kiến trúc Game cho bài toán tích hợp AI nằm ở đâu, và điều gì chứng minh việc ghép mô hình sau khi huấn luyện lại sẽ không làm vỡ kiến trúc hiện tại?"*
- **Điểm tựa bằng chứng đã được chuẩn bị sẵn trong báo cáo để trả lời thuyết phục:**
  1. **Tách rời hoàn toàn Lõi mô phỏng C++20 tất định khỏi Unity (`Mục 4.1.1`):** Nhờ không đặt vật lý trong `MonoBehaviour`, cùng một mã nguồn C++20 vừa chạy thời gian thực `60 Hz` trên điện thoại Android qua `C-ABI`, vừa biên dịch được thành trình chạy không giao diện (*Headless Replay*) để tái tạo hàng chục nghìn khung hình đặc trưng huấn luyện mỗi giây từ nhật ký thao tác gọn nhẹ (`Start/Action/End`) mà không cần truyền bản chụp `4772 B`/nhịp qua mạng.
  2. **Cô lập ranh giới quyết định qua `CharacterIntent` và `Action Masking` (`Mục 3.4.1`, `Hình 4.1`, `Hình 4.8`):** Mọi hệ thống vật lý, thể lực và luật chơi phía sau bước `3` của chu trình `16` bước hoàn toàn không biết lệnh điều khiển đến từ người chơi, Bot quy tắc hay `Random Forest`. Bộ suy luận cây quyết định C++ thuần đã được kiểm chứng thực tế trên `feat/dong` (duyệt `100` cây tốn `< 0,05 ms`/nhịp), và cổng nhị phân phẳng `.srf` qua `Sim_LoadAiModelFromMemory` kèm `20` mẫu `GoldenTest` + quay lui về Bot quy tắc đảm bảo chỉ thay thế phần chọn hành động bên trong `AIInputSystem`.
  3. **Phát hiện sớm sai lệch miền phân phối vật lý (`7` điểm khác biệt tại `Mục 3.4.1` & `5.4.2`):** Việc kiểm toán phát hiện dịch chuyển mặt sàn `MIN_Y` từ `150 px` lên `265 px` cùng cơ chế `Stamina/Slide/AttackServe` ngăn chặn lỗi ghép mù một mô hình huấn luyện trên miền tọa độ cũ vào trò chơi mới — thể hiện tư duy kỹ nghệ kiểm chứng dữ liệu nghiêm túc.

---

## 4. Các hạng mục đã tự động hiệu chỉnh trong quá trình rà soát

1. Đồng bộ chính xác các thông số kỹ thuật từ tài liệu gốc `BaoCaoDoAn.md` sang Chương 3, Chương 4, Chương 5 và Phụ lục B (giới hạn gói `10 MiB`, bộ `5` mã phản hồi `OK / DUPLICATE / OK_PENDING / ERR_SIZE / ERR_FORMAT`, tên gói triển khai `pve-log-server-jar-with-dependencies.jar`, tệp cấu hình `application.properties`, cấu hình nhóm luồng `maxConcurrentClients + 5` và đúng danh mục `18` ca kiểm thử `T01`–`T18`).
2. Bổ sung đầy đủ dòng chú thích `*Hình 1.1.*` .. `*Hình 1.10.*` tách riêng ngay dưới `10` khung giữ chỗ ảnh chụp màn hình sản phẩm, đưa cảnh báo cấu trúc (`Gate 3`) và trình bày (`Gate 4`) về `0`.
3. Xử lý bộ chuyển đổi công thức toán học lồng nhau và ký hiệu mũi tên trong trình biên dịch `.docx` (`build_thesis_docx.py`), đảm bảo `0` ký tự LaTeX hay Markdown thô còn sót trong tệp Word bàn giao.
4. Chuẩn hóa thuật ngữ tiếng Việt xuyên suốt theo `docs/terms.md` và loại bỏ toàn bộ `8` vị trí từ ngữ dễ bị xem là tâng bốc (`Gate 5 = 0` cảnh báo cao/vừa).

---

## 5. Các việc tác giả (sinh viên) cần tự thực hiện trước khi nộp bản cuối cùng

1. Điền họ tên, mã số sinh viên, lớp và tên giảng viên hướng dẫn vào trang bìa phụ và `Bảng 1.1`.
2. Chụp và dán `10` ảnh màn hình thực tế của trò chơi vào `10` khung giữ chỗ trống đã định dạng sẵn kích thước tại Chương 1 (`Hình 1.1` đến `Hình 1.10`), sau đó nhấn `Ctrl + A` $\rightarrow$ `F9` trong Microsoft Word để cập nhật số trang động của Mục lục.
3. Hợp nhất nội dung các mục AI chuyên sâu (`2.3`, `3.3`, `4.3.1–4.3.4`, `4.3.6–4.3.7`, `5.3`, `Kết luận 3`, `Phụ lục C`) từ thành viên phụ trách AI và điền số liệu chạy thực tế cho `T01`–`T18` từ thành viên phụ trách Server.
4. Tự kiểm tra lại các dòng trong `evidence/claims.csv`, `docs/ai-log.md`, `docs/gate-record.md` và trực tiếp ký xác nhận vào `docs/sign-off.md` trước khi nộp quyển.

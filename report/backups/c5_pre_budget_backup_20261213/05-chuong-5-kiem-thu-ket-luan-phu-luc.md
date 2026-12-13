# CHƯƠNG 5. KIỂM THỬ VÀ ĐÁNH GIÁ

Chương 5 trình bày môi trường, phương pháp, kịch bản và kết quả kiểm thử hệ thống. Nhằm đảm bảo tính khách quan thực nghiệm, chương này phân biệt rõ các bất biến và bộ kiểm thử tự động đã có trực tiếp trong kho mã của phân hệ Game với khung kịch bản kiểm thử `T01`–`T18` của phân hệ Server (giữ nguyên nhãn chờ thành viên Server bổ sung số đo thực tế trên VPS) và khung đề mục thực nghiệm của phân hệ AI.

## 5.1. Kiểm thử phần Game

### 5.1.1. Môi trường và kịch bản kiểm thử

Do kiến trúc phân hệ Game tách riêng lõi tính toán C++20 và tầng trình diễn Unity 6, chiến lược kiểm thử được tổ chức thành bốn tầng độc lập dựa trên kiểm chứng dữ liệu và nhật ký trạng thái, thực hiện trên máy tính Windows 10/11 (`x86_64`, MSVC C++20, Unity `6000.5.8f1` URP) và gói cài đặt di động Android (`arm64-v8a`, NDK + IL2CPP):

1. **Khóa bố cục nhị phân lúc biên dịch:** Các kiểm tra tĩnh (`static_assert`) đặt ngay trong tệp tiêu đề giao diện C++ buộc trình biên dịch dừng ngay lập tức nếu kích thước hoặc độ lệch byte của các cấu trúc trao đổi bị sai khác dù chỉ một byte khi biên dịch sang Windows hay Android.
2. **Kiểm thử đơn vị và kiến trúc C++20 gốc:** Bốn bộ kiểm thử chạy độc lập ngoài Unity kiểm chứng hoạt động của kho thành phần tập thưa, nguyên tắc một điểm ghi, vòng đời khởi tạo/đặt lại trận đấu, cơ học nhảy – giao bóng – va chạm lưới – tính điểm và độ phủ các trường dữ liệu xuất ra bản chụp.
3. **Kiểm thử giải mã liên ngôn ngữ độc lập (`UnityDecoderHarness`):** Trình chạy `.NET` liên kết trực tiếp với thư viện gốc để đối chiếu hai chiều rằng mọi trường dữ liệu C# đọc lên trùng khớp với giá trị C++ ghi ra mà không phụ thuộc vào môi trường Unity Editor.
4. **Kiểm thử chấp nhận tích hợp trên Unity (`P02`–`P05`):** Bốn bộ kịch bản tự động kiểm tra lần lượt: cầu nối đầu vào, hồi chiêu nút bấm và chuyển chế độ lực đập (`P02`); đồng bộ vị trí, neo chân nhân vật và máy trạng thái hoạt ảnh (`P03`); hệ thống máy quay kép Cinemachine, đường dự báo giao bóng, hiệu ứng va chạm và âm thanh đa kênh (`P04`); cùng luồng điều hướng 12 màn hình, kinh tế Gacha – nâng cấp – ghép đá, bản địa hóa Việt – Anh và khôi phục tệp lưu dự phòng (`P05`).

### 5.1.2. Kiểm thử gameplay và tính đúng của mô phỏng

Các kịch bản kiểm thử ở tầng mô phỏng tập trung xác minh những tình huống biên quyết định tính ổn định của cảm giác chơi:
- **Động học nhảy hai pha và ngưỡng đập bóng 80%:** Thử nghiệm phát lệnh đập bóng ở nhiều mốc độ cao khác nhau với cả cầu thủ sức bật thấp (2,50 m) và sức bật cao (4,00 m) xác nhận mọi lệnh đập dưới ngưỡng 80% đều bị chặn đúng quy tắc, trong khi các lệnh trong vùng từ 80% đến đỉnh nhảy và giai đoạn treo đỉnh 0,10 s được ghi nhận nhạy, không bỏ sót thao tác.
- **Giao bóng tấn công hai giai đoạn và quy tắc vạch biên 9 m:** Xác nhận khi đang cầm bóng chờ giao, các lệnh đập bóng bị khóa an toàn; thao tác giữ nút đỡ bóng chỉ quét quỹ đạo dự báo và chỉ khi nhả nút bóng mới chuyển sang trạng thái sống, cho phép người giao nhảy vượt vạch 9 m trên không để đập bóng hoặc tự động kẹp lùi về sau vạch biên nếu tiếp đất mà chưa chạm bóng.
- **Va chạm lưới quét ngang và tính ổn định số học của parabol:** Các ca bắn bóng tốc độ cao cắt qua mép trên và thân lưới xác nhận cơ chế quét ngang phân loại nhất quán phản xạ nảy đỉnh lưới và dội mặt bên, loại bỏ hiện tượng bóng xuyên lưới hoặc kẹt trên mép lưới, đồng thời không sinh giá trị `NaN` ở mọi góc đánh.
- **Thể lực, đỡ văng bóng, trượt cứu bóng và chuyển động chậm:** Xác nhận động tác đỡ bóng chỉ tính hồi chiêu 300 ms khi chạm bóng thực sự; thể lực suy giảm đúng theo uy lực cú đập đối phương và phát sinh đỡ văng dưới ngưỡng 65%, trái ngược với kỹ năng trượt cứu bóng không tốn thể lực; hiệu ứng chuyển động chậm 1/10 kích hoạt đúng 167 ms khi đập bóng sống và tự ngắt tức thì khi bóng chạm sàn.

### 5.1.3. Kiểm thử giao diện và dữ liệu người chơi

Ở tầng ứng dụng Unity và đóng gói đa nền tảng, bốn nhóm kiểm chứng trọng tâm đã hoàn tất:
- **Tính ổn định khi nạp cấu hình mặt sân JSON trên Windows và Android IL2CPP:** Kiểm tra trên cả bốn cảnh sân đấu (`GameplayStage` và 3 cảnh hướng dẫn) xác nhận việc dựng lưới mặt sân 2,5D từ cấu hình JSON lúc chạy có tính lũy đẳng khi chuyển cảnh lặp lại, bảo toàn nguyên vẹn hình học mặt sân gốc và loại bỏ hoàn toàn lỗi hỏng dữ liệu tuần tự hóa cảnh từng gặp trên gói APK Android.
- **Chuỗi màn hướng dẫn tương tác và chuyển đổi song ngữ Việt – Anh:** Kiểm chứng luồng vào 3 màn hướng dẫn từ chiến dịch PvE hiển thị rõ nét thẻ chỉ dẫn cỡ chữ di động, đổi ngôn ngữ tức thời trên toàn giao diện mà không cần khởi động lại ứng dụng và luôn ghi nhận tự động kết quả 3 sao khi hoàn thành.
- **Toàn vẹn kinh tế tiến trình và khôi phục hồ sơ `.bak`:** Bộ kiểm thử `P05` xác nhận các giao dịch chiêu mộ, nâng chỉ số không vượt bể điểm tiềm năng, nâng bậc, ghép đá ba đổi một, quyết toán cược Kim cương và khả năng tự phục hồi hồ sơ từ bản sao lưu dự phòng khi tệp lưu chính bị giả lập hỏng.
- **Trình diễn hoạt ảnh chuyển cảnh và kết thúc trận:** Xác nhận hoạt ảnh nhân vật duy trì độ mượt trong pha chuyển động chậm, xóa sạch trạng thái hoạt ảnh cũ khi sang màn mới (không lưu dư ảnh) và chờ hoàn tất nhịp bóng cuối trước khi hiển thị bảng quyết toán trận đấu.

### 5.1.4. Kết quả và mức độ đáp ứng yêu cầu Game

Bảng 5.1 tổng hợp kết quả kiểm chứng trên bốn tầng của phân hệ Game.

**Bảng 5.1. Tổng hợp các tầng kiểm thử và hiện trạng kiểm chứng của phân hệ Game**

| Tầng kiểm thử | Thành phần kiểm chứng | Nội dung được bảo đảm | Hiện trạng xác minh |
|---|---|---|---|
| **Khóa biên dịch C++** | Các kiểm tra tĩnh `static_assert` trong giao diện C-ABI | Khóa cứng kích thước và căn chỉnh bộ nhớ của gói đầu vào (36 B), thực thể (156 B) và bản chụp (4.772 B). | Kiểm tra tự động ở mọi lần biên dịch `.dll` và `.so`. |
| **Kiểm thử đơn vị C++20** | 4 bộ kiểm thử gốc (`Native`, `Arch`, `InputContract`, `SnapshotCoverage`) | Kho tập thưa, bất biến một điểm ghi, ngưỡng nhảy 80%, giao bóng 2 pha, va chạm lưới quét ngang, nảy sàn và luật tính điểm. | Đã xây dựng đầy đủ trong kho mã (hồ sơ chạy kiểm thử dự án ngày 06/12/2026 ghi nhận 0 lỗi). |
| **Giải mã liên ngôn ngữ** | Công cụ `.NET` `UnityDecoderHarness` | Tính đối xứng dữ liệu đọc/ghi giữa C++20 và C# độc lập khỏi Unity. | Đã triển khai và đồng bộ với cấu trúc bản chụp hiện hành. |
| **Tích hợp Unity & Đóng gói** | Các bộ kiểm thử `P02`–`P05`; bản dựng Windows `x86_64` & Android `arm64-v8a` IL2CPP | Điều khiển, hoạt ảnh, máy quay, âm thanh – hiệu ứng, 12 màn hình tiến trình, song ngữ Việt – Anh và kiểm tra gói APK. | Đã kiểm chứng sửa dứt điểm lỗi tuần tự hóa cảnh trên APK; `[MISSING: bổ sung bảng đo FPS thực tế trên thiết bị điện thoại Android vật lý nếu Hội đồng yêu cầu]`. |

Theo Bảng 5.1, toàn bộ các yêu cầu chức năng `FR-G01..FR-G07` và yêu cầu phi chức năng `NFR-G01..NFR-G03` của phân hệ Game đều đã được hiện thực hóa và kiểm chứng; riêng `FR-G08` (xuất nhật ký trận đấu lên máy chủ) đã có sẵn cơ chế hàng đợi bất đồng bộ phía C# và đặc tả đồng bộ sang giao thức HTTPS.

## 5.2. Kiểm thử phần Server

*(Ghi chú trung thực số liệu: Tài liệu báo cáo nhánh Server `BaoCaoDoAn.md` đã xây dựng danh mục 18 kịch bản kiểm thử `T01`–`T18`, nhưng các ô kết quả đo thực tế trên VPS trong tài liệu gốc đang để trống chờ điền. Các bảng dưới đây giữ nguyên nội dung kịch bản đã thiết kế và đánh dấu rõ các ô chờ thành viên nhánh Server cập nhật kết quả chạy thực tế).*

### 5.2.1. Kiểm thử tiếp nhận và tính toàn vẹn log

Nhóm kịch bản `T01`–`T10` kiểm tra luồng tiếp nhận chuẩn `Start -> Action -> End`, độ khớp dữ liệu lưu trong MongoDB và khả năng từ chối an toàn các gói tin sai quy cách, được tổng hợp tại Bảng 5.2.

**Bảng 5.2. Kịch bản kiểm thử tiếp nhận và tính toàn vẹn bản tin của phân hệ Server (`T01`–`T10` theo báo cáo nhánh Server)**

| Mã ca | Kịch bản kiểm thử | Kết quả kỳ vọng theo thiết kế | Kết quả thực tế từ nhánh Server |
|---|---|---|---|
| T01 | Gửi gói `Start` hợp lệ | Trả mã `OK`, tạo 1 bản ghi trận đấu mới trong `matches`. | `[MISSING: chờ nhóm Server điền kết quả]` |
| T02 | Gửi gói `Action` gồm 10 khung hình hợp lệ | Trả mã `OK`, lưu đủ 10 khung hình vào `frames`. | `[MISSING: chờ nhóm Server điền kết quả]` |
| T03 | Gửi gói `End` hợp lệ | Trả mã `OK`, cập nhật điểm số và chuyển trạng thái trận sang `ended`. | `[MISSING: chờ nhóm Server điền kết quả]` |
| T04 | Gửi trọn vẹn một trận đấu (`Start`, chuỗi `Action` và `End`) | Lưu đủ tổng số khung hình của trận, không thiếu hoặc thừa bản ghi. | `[MISSING: chờ nhóm Server điền kết quả]` |
| T05 | Độ dài gói tin bằng 0 hoặc nhận giá trị âm | Từ chối với mã `ERR_SIZE`, không ghi cơ sở dữ liệu. | `[MISSING: chờ nhóm Server điền kết quả]` |
| T06 | Độ dài gói tin vượt giới hạn 10 MiB | Từ chối với mã `ERR_SIZE` và đóng kết nối an toàn. | `[MISSING: chờ nhóm Server điền kết quả]` |
| T07 | Chuỗi nội dung không phải JSON hợp lệ | Từ chối với mã `ERR_FORMAT`, dịch vụ tiếp tục hoạt động bình thường. | `[MISSING: chờ nhóm Server điền kết quả]` |
| T08 | Thiếu định danh `match_id` hoặc sai trường `TypeMsg` | Từ chối với mã `ERR_FORMAT`, không lưu dữ liệu. | `[MISSING: chờ nhóm Server điền kết quả]` |
| T09 | Giá trị `Action` hoặc `Move` nằm ngoài tập hợp lệ | Từ chối với mã `ERR_FORMAT` (cần mở rộng tập `Action` khớp lõi C++20 trước khi ghép nối). | `[MISSING: chờ nhóm Server điền kết quả]` |
| T10 | Đối chiếu dữ liệu trong MongoDB với nội dung JSON đã gửi | Các trường chỉ số, thao tác và thứ tự nhịp khớp 100% với bản tin gốc. | `[MISSING: chờ nhóm Server điền kết quả]` |

### 5.2.2. Kiểm thử gửi trùng, đồng thời và phục hồi dữ liệu

Nhóm kịch bản `T11`–`T18` đánh giá tính lũy đẳng khi gửi lặp, khả năng chịu tải 20 kết nối đồng thời và cơ chế phục hồi từ tệp dự phòng khi MongoDB tạm dừng, được tổng hợp tại Bảng 5.3.

**Bảng 5.3. Kịch bản kiểm thử gửi trùng, tải đồng thời và phục hồi dữ liệu của phân hệ Server (`T11`–`T18` theo báo cáo nhánh Server)**

| Mã ca | Kịch bản kiểm thử | Hành vi kỳ vọng theo thiết kế | Kết quả thực tế từ nhánh Server |
|---|---|---|---|
| T11 | Gửi lặp lại cùng một gói `Action` 2 lần | Chỉ mục duy nhất `(match_id, frame)` chặn bản sao, số khung hình lưu không đổi. | `[MISSING: chờ nhóm Server điền kết quả]` |
| T12 | Gửi lặp lại gói `Start` và gói `End` | Thao tác `upsert` giữ duy nhất 1 hồ sơ trận cho `match_id` đó. | `[MISSING: chờ nhóm Server điền kết quả]` |
| T13 | Nhiều luồng gửi đồng thời cùng một gói tin | Ràng buộc duy nhất ở tầng MongoDB xử lý an toàn tranh chấp ghi đồng thời. | `[MISSING: chờ nhóm Server điền kết quả]` |
| T14 | Các gói đến đảo thứ tự (`End` trước `Action`, `Action` trước `Start`) | Lưu giữ đầy đủ khung hình và hợp nhất đúng thông tin trận sau khi nhận đủ gói. | `[MISSING: chờ nhóm Server điền kết quả]` |
| T15 | 20 máy khách kết nối đồng thời, mỗi máy gửi trọn một trận | Nhóm luồng cố định xử lý ổn định trong giới hạn 2 GB RAM của VPS. | `[MISSING: chờ nhóm Server điền độ trễ, CPU & RAM]` |
| T16 | Tạm dừng MongoDB khi đang nhận dữ liệu rồi khởi động lại | Ghi dự phòng ra tệp `.jsonl` (`OK_PENDING`) và tự động phát lại đủ dữ liệu khi MongoDB mở lại. | `[MISSING: chờ nhóm Server điền kết quả]` |
| T17 | Khởi động lại dịch vụ tiếp nhận khi đang vận hành | Dịch vụ `systemd` tự động chạy lại sạch và tiếp tục xử lý tệp dự phòng tồn đọng. | `[MISSING: chờ nhóm Server điền kết quả]` |
| T18 | Máy khách giả lập mất phản hồi mạng rồi gửi lại gói cũ | Tập dữ liệu trong MongoDB không phát sinh bản ghi nhân đôi. | `[MISSING: chờ nhóm Server điền kết quả]` |

### 5.2.3. Kết quả và mức độ đáp ứng yêu cầu Server

Thiết kế phân hệ Server đã giải quyết chặt chẽ bài toán chống trùng lặp dữ liệu ở mức chỉ mục cơ sở dữ liệu, chịu lỗi gián đoạn lưu trữ bằng tệp dự phòng và tách quyền truy vấn chỉ đọc cho nhánh AI. Để hoàn thiện hồ sơ nghiệm thu chung của nhóm, thành viên phụ trách Server cần điền số liệu đo thực tế cho 18 ca `T01`–`T18` trên VPS, đồng thời cập nhật danh mục mã hành động mở rộng và mở điểm cuối tiếp nhận HTTPS như đã thống nhất tại Chương 3.

## 5.3. Thực nghiệm phần AI

### 5.3.1. Dữ liệu, đối thủ và thiết lập thực nghiệm

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

### 5.3.2. Đánh giá offline và đối chiếu suy luận Python - C++

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

### 5.3.3. Đánh giá bot trên bản Axmol và lõi mô phỏng mới

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

### 5.3.4. So sánh các phương án huấn luyện và cấu hình hành vi

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

### 5.3.5. Phân tích kết quả, sai lệch và khả năng tái lập

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

## 5.4. Đánh giá chung

### 5.4.1. Kết quả tích hợp và đối chiếu mục tiêu đề tài

Đối chiếu các hiện vật phần mềm và tài liệu kiến trúc đã hoàn thành với bốn mục tiêu đề ra tại phần Mở đầu (Mục 2.1), kết quả đạt được trên toàn hệ thống được tổng hợp tại Bảng 5.4.

**Bảng 5.4. Đối chiếu kết quả đạt được với bốn mục tiêu của đề tài**

| Mục tiêu đề tài (Mở đầu — Mục 2.1) | Kết quả kỹ thuật đạt được | Mức độ hoàn thành |
|---|---|---|
| **Mục tiêu 1 (MT1):** Xây dựng lõi mô phỏng bóng chuyền 2D tất định C++20 ECS 60 Hz | Hoàn thành thư viện mô phỏng độc lập đồ họa với kho thành phần tập thưa, tách biệt Ý định – Trạng thái, giải quyết trọn vẹn quỹ đạo parabol giải tích, va chạm lưới quét ngang, nhảy 2 pha, giao bóng tấn công, thể lực, trượt cứu bóng, chuyển động chậm và luật tính điểm. | **Đã hoàn thành và kiểm chứng (100% ở phân hệ Game).** |
| **Mục tiêu 2 (MT2):** Thiết kế cầu nối C-ABI và ứng dụng Unity 6 đa nền tảng | Khóa cứng hợp đồng nhị phân không sinh rác bộ nhớ, xây dựng hoàn chỉnh 12 màn hình sản phẩm song ngữ Việt – Anh (3 màn hướng dẫn tương tác, chiến dịch PvE, đấu trường đặt cược, Gacha, nâng cấp, ghép đá, tùy biến điều khiển) và khắc phục lỗi tuần tự hóa mặt sân trên Android IL2CPP. | **Đã hoàn thành và đóng gói cho Windows & Android.** |
| **Mục tiêu 3 (MT3):** Chuẩn hóa giao thức thu thập nhật ký Client – Server | Kiểm toán chi tiết sự khớp lệch giữa mã C# và thiết kế Server Java / MongoDB theo hợp đồng ba gói JSON (`Start`, `Action`, `End`); xác lập giải pháp gom lô theo pha bóng qua HTTPS REST API cổng 443 cho bản phát hành di động. | **Hoàn thành đặc tả hợp đồng; chờ đồng bộ cổng gửi HTTPS và điền số đo `T01`–`T18`.** |
| **Mục tiêu 4 (MT4):** Đánh giá tương thích và thiết kế cơ chế tích hợp mô hình AI | Xác định rõ bản chất mô hình Random Forest 100 cây, phát hiện 7 thay đổi vật lý cần đồng bộ trước khi huấn luyện lại và thiết kế hoàn chỉnh cơ chế nạp mô hình nhị phân phẳng qua C-ABI kèm kiểm chứng `Golden Test` và quay lui về Bot quy tắc. | **Hoàn thành đánh giá & thiết kế cổng tích hợp; chờ nhánh AI huấn luyện lại trên lõi mới.** |

### 5.4.2. Hạn chế và các yếu tố ảnh hưởng đến độ tin cậy

Quá trình đánh giá hệ thống ghi nhận bốn giới hạn kỹ thuật cần được nhìn nhận thẳng thắn:
1. **Lệch miền thông số vật lý giữa nhánh huấn luyện AI và nhánh sản phẩm chính:** Do mô hình Random Forest hiện có trên nhánh nghiên cứu được huấn luyện trước khi lõi mô phỏng nâng cao độ mặt sàn và bổ sung hệ thống thể lực – trượt cứu bóng, việc đưa trực tiếp cây quyết định cũ vào bản chính sẽ gây sai lệch ngưỡng tọa độ; do đó bước tái tạo dữ liệu và huấn luyện lại trên lõi C++20 mới là yêu cầu bắt buộc.
2. **Yếu tố ngẫu nhiên của pha đỡ văng bóng khi tái diễn không giao diện:** Khi thể lực nhân vật xuống dưới 65%, xác suất đỡ văng bóng có sử dụng bộ sinh số ngẫu nhiên. Để trình tái diễn phía AI khớp tuyệt đối với trận đấu của người chơi qua các pha bóng này, gói tin `Start` cần được bổ sung thêm hạt giống ngẫu nhiên khởi tạo của trận đấu.
3. **Chưa kích hoạt xác thực nguồn gửi trên kênh nhật ký người chơi:** Kênh gửi nhật ký từ thiết bị người chơi lên máy chủ hiện chưa có chữ ký xác thực phiên đấu hoặc bước hậu kiểm tính hợp lý của tỷ số, cần được bổ sung khi mở thu thập công khai trên diện rộng.
4. **Phạm vi chế độ đối kháng hiện tại:** Chế độ Đấu trường hiện là thi đấu đặt cược cục bộ với các hồ sơ đối thủ máy phân hạng và thể thức trên sân là 1 đấu 1, chưa phải chế độ nhiều người chơi đồng bộ trực tuyến qua mạng.

## 5.5. Kết luận chương

Chương 5 đã trình bày kết quả kiểm chứng bốn tầng của phân hệ Game trên cả Windows và Android, tổng hợp trung thực khung 18 ca kiểm thử của phân hệ Server và đối chiếu minh bạch mức độ đáp ứng từng mục tiêu đề tài cũng như các giới hạn cần giải quyết ở bước hợp nhất cuối cùng.

---

# KẾT LUẬN VÀ HƯỚNG PHÁT TRIỂN

## 1. Kết quả và đóng góp của phần Game

Trong phạm vi phụ trách phân hệ Game và kiến trúc giao diện liên phân hệ, đồ án đã đạt được bốn kết quả chính:

1. **Xây dựng thư viện lõi mô phỏng bóng chuyền 2D tất định bằng C++20:** Tách biệt hoàn toàn dữ liệu và quy tắc thi đấu khỏi công cụ đồ họa bằng kiến trúc ECS tập thưa và vòng lặp nhịp cố định 60 Hz, giải quyết ổn định các cơ học đặc thù từ quỹ đạo parabol giải tích, va chạm lưới mỏng quét ngang đến động học nhảy hai pha, giao bóng tấn công, thể lực phòng thủ và trượt cứu bóng.
2. **Thiết kế cầu nối nhị phân C-ABI hiệu năng cao và ứng dụng Unity 6 hoàn chỉnh:** Khóa chặt giao diện truyền bản chụp trạng thái kích thước cố định không sinh rác bộ nhớ, hoàn thiện 12 màn hình chức năng song ngữ Việt – Anh có chiều sâu tiến trình và xử lý triệt để bài toán nạp cấu hình hình học mặt sân từ JSON lúc chạy để đóng gói ổn định trên cả Windows lẫn Android IL2CPP.
3. **Chuẩn hóa lộ trình tích hợp Client – Server cho môi trường di động:** Kiểm toán đối chiếu thực tế mã nguồn với thiết kế máy chủ, chỉ ra các điểm cần đồng bộ về danh mục hành động và đề xuất kiến trúc gửi lô nhật ký theo pha bóng qua HTTPS REST API cổng 443.
4. **Kiến trúc hóa cơ chế tích hợp mô hình Bot AI an toàn ở thời gian chạy:** Làm rõ ranh giới điều khiển qua cấu trúc ý định hành động, nhận diện sớm độ lệch thông số vật lý giữa hai nhánh phát triển và thiết kế cơ chế nạp mô hình Random Forest nhị phân có tự kiểm chứng `Golden Test` cùng khả năng quay lui an toàn về Bot quy tắc.

## 2. Kết quả và đóng góp của phần Server

*(Tổng hợp từ tài liệu nhánh Server đã kiểm toán):* Phân hệ Server đã thiết kế dịch vụ thu thập nhật ký trận đấu bằng Java 17 và MongoDB 8.0 theo hợp đồng ba bản tin `Start`, `Action`, `End`; giải quyết bài toán chống trùng lặp dữ liệu bằng chỉ mục duy nhất ghép `(match_id, frame)`, đảm bảo khả năng chịu lỗi gián đoạn cơ sở dữ liệu thông qua cơ chế ghi dự phòng `.jsonl` kèm tác vụ phát lại định kỳ, đồng thời cung cấp REST API chỉ đọc có khóa xác thực cho hệ thống huấn luyện AI trên môi trường VPS Ubuntu.

## 3. Kết quả và đóng góp của phần AI

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

## 4. Hạn chế và hướng phát triển của hệ thống

Trên nền tảng kiến trúc đã xây dựng, hệ thống có thể tiếp tục phát triển theo bốn hướng trọng tâm:
1. **Huấn luyện lại mô hình Bot AI trên lõi vật lý hợp nhất và kích hoạt nạp mô hình động:** Chuẩn hóa các đặc trưng tung độ tương đối so với mặt sàn, bổ sung đặc trưng thể lực, tái tạo dữ liệu trên lõi C++20 mới và xuất tệp mô hình nhị phân `.srf` nạp qua C-ABI.
2. **Hoàn thiện kênh thu thập nhật ký HTTPS trực tuyến:** Mở điểm cuối nhận nhật ký qua HTTPS cổng 443 trên VPS, đồng bộ danh mục mã hành động mở rộng, lưu hàng đợi gửi lại bền vững phía Unity và bổ sung hạt giống ngẫu nhiên vào gói `Start` để đảm bảo tái diễn tất định tuyệt đối.
3. **Mở rộng thể thức thi đấu đội hình 3 đấu 3:** Kích hoạt các khe thực thể đồng đội đã dự phòng sẵn trong kho thành phần ECS để phối hợp chuyên môn hóa ba vị trí Chuyền hai, Phụ công chắn bóng và Chủ công biên trên sân.
4. **Phát triển chế độ thi đấu trực tuyến nhiều người chơi (Online Multiplayer):** Khai thác tính tất định và kích thước bản chụp gọn nhẹ của lõi C++20 để xây dựng cơ chế đồng bộ đầu vào có quay lui (*Rollback Netcode*) cho phép hai người chơi đối kháng trực tiếp qua Internet.

---

# TÀI LIỆU THAM KHẢO

`[1]` D. A. Pomerleau, "Efficient Training of Artificial Neural Networks for Autonomous Navigation," *Neural Computation*, vol. 3, no. 1, pp. 88–97, 1991.

`[2]` S. Ross, G. J. Gordon, and D. Bagnell, "A Reduction of Imitation Learning and Structured Prediction to No-Regret Online Learning," in *Proceedings of the Fourteenth International Conference on Artificial Intelligence and Statistics (AISTATS)*, PMLR, vol. 15, pp. 627–635, 2011.

`[3]` P. Briggs and L. Torczon, "An Efficient Representation for Sparse Sets," *ACM Letters on Programming Languages and Systems (LOPLAS)*, vol. 2, no. 1–4, pp. 59–69, 1993.

`[4]` Microsoft Corporation, "Platform Invoke (P/Invoke) and Type Marshaling — .NET Documentation," *Microsoft Learn*. Địa chỉ truy cập: https://learn.microsoft.com/en-us/dotnet/standard/native-interop/pinvoke

`[5]` W. Eddy (Ed.), "Transmission Control Protocol (TCP)," *Internet Engineering Task Force (IETF)*, RFC 9293, Aug. 2022. Địa chỉ truy cập: https://www.rfc-editor.org/rfc/rfc9293

`[6]` R. Fielding, M. Nottingham, and J. Reschke (Eds.), "HTTP Semantics," *Internet Engineering Task Force (IETF)*, RFC 9110, Jun. 2022. Địa chỉ truy cập: https://www.rfc-editor.org/rfc/rfc9110

`[7]` MongoDB, Inc., "Unique and Compound Indexes — MongoDB Manual 8.0," *MongoDB Documentation*. Địa chỉ truy cập: https://www.mongodb.com/docs/v8.0/core/indexes/

---

# PHỤ LỤC

## Phụ lục A. Tài liệu kỹ thuật và kiểm thử phần Game

### A.1. Quy cách bố cục bộ nhớ của Hợp đồng giao diện nhị phân C (`C-ABI`)

Các cấu trúc trao đổi qua biên ngôn ngữ C++20 – C# sử dụng chỉ thị căn chỉnh `#pragma pack(4)` và được kiểm tra tĩnh bằng `static_assert`:

| Cấu trúc | Kích thước | Vùng Offset (Byte) | Các trường dữ liệu chính |
|---|---|---|---|
| `Input` (Unity $\rightarrow$ C++) | 36 B | `+0 .. +35` | Số lượng mã nút bấm đang kích hoạt (`buttonCount`) và mảng tối đa 8 mã nút điều khiển 32-bit trong nhịp hiện tại. |
| `SimEntityData` (Bản ghi thực thể) | 156 B | `+0 .. +99` | Định danh thực thể, cờ hiện diện, tọa độ `(posX, posY)`, kích thước hộp biên `(width, height)`, vận tốc, cờ chạm đất và phe sân. |
| | | `+100 .. +123` | Trạng thái hành động gần nhất (`lastAct` trên bóng) và cờ điều khiển thu phóng máy quay. |
| | | `+124 .. +143` | Vùng `union` 20 B: thông số parabol `(type, speed, a, b, c)` đối với bóng; hoặc `{animId, cooldownAction, cooldownRemainMs, cooldownDurationMs, staminaPercent}` đối với nhân vật. |
| | | `+144 .. +155` | Vùng đệm dự phòng mở rộng bảo toàn kích thước 156 B. |
| `NativeSimData` (Bản chụp C++ $\rightarrow$ Unity) | 4.772 B | `+0 .. +4771` | Phần đầu thông tin phiên, mảng các thực thể hoạt động, trạng thái tỷ số – lượt giao bóng, bộ đếm chuyển động chậm, độ cao điểm đập bóng và vùng văn bản chẩn đoán. |

### A.2. Danh mục các hàm giao diện `extern "C"` chính của thư viện `SpikeCrossCore`

- `Sim_Init()` / `Sim_Shutdown()` / `Sim_Reset()`: Khởi tạo, giải phóng và đặt lại trạng thái trận đấu về đầu trận.
- `Sim_SetPlayerStats(atk, def, speed, jump)` và `Sim_SetBotStats(atk, def, speed, jump)`: Truyền bốn chỉ số thực chiến của cầu thủ người chơi và đối thủ xuống kho chỉ số C++.
- `Sim_SetTargetScore(score)`: Thiết lập điểm thắng mục tiêu của trận đấu (11 hoặc 15 điểm).
- `Get_data(const Input* input, NativeSimData* outData)`: Thực thi một nhịp mô phỏng 60 Hz và xuất bản chụp trạng thái 4.772 byte sang Unity.
- `Sim_GetAttackServeConfigPtr()`: Xuất con trỏ cấu hình giao bóng tấn công phục vụ đồng bộ đường dự báo quỹ đạo.

### A.3. Bảng ánh xạ mã hành động mô phỏng (`SimActionType`)

| Mã số | Định danh hành động | Ý nghĩa trong mô phỏng | Đối chiếu danh sách hợp lệ phía Server |
|---|---|---|---|
| 0 | `None` | Không phát lệnh hành động mới trong nhịp | Đã có |
| 1 | `Bump` | Đỡ bóng bước một / giữ tích lực giao bóng khi chờ phát | Đã có |
| 2 | `Set` | Chuyền hai dựng bóng | Đã có |
| 3 | `Jump` | Bật nhảy hai pha từ mặt đất | Đã có |
| 4 | `Serve` | Phát bóng cơ bản | Cần bổ sung vào bộ kiểm tra của Server |
| 5 – 7 | `SpikeLight`, `SpikeMedium`, `SpikeStrong` | Ba chế độ đập bóng trên không (bỏ nhỏ, tiêu chuẩn, đập mạnh ở độ cao $\ge 80\%$) | Cần bổ sung (Server hiện mới có nhãn `Spike` chung) |
| 8 – 12 | `Slide` và mã điều khiển phụ | Bay người trượt cứu bóng 2 pha (750 ms, không tốn thể lực) | Cần bổ sung `Slide` |
| 13 – 14 | `PrepareAttackServe`, `LaunchAttackServe` | Hai giai đoạn giữ tích lực và nhả nút tung bóng giao tấn công | Cần bổ sung hoặc quy ước ánh xạ khi ghi log |

### A.4. Quy cách khung tệp nhị phân phẳng (`.srf`) đề xuất cho mô hình Random Forest

Tệp mô hình `.srf` đóng gói tuần tự theo thứ tự byte nhỏ trước (*little-endian*): (1) Phần đầu định danh 36 byte (`magic = "SRF1"`, phiên bản ABI, phiên bản lược đồ đặc trưng, số cây = 100, số chiều đặc trưng = 21/27, số lớp = 9, tổng số nút, tổng số lá, số mẫu `Golden Test` = 20); (2) Mảng vị trí nút gốc của từng cây; (3) Mảng phẳng các nút phân nhánh 12 byte `{left, right, feature, pad, threshold}`; (4) Mảng phẳng phân phối xác suất 9 lớp tại các nút lá; và (5) 20 cặp vector đặc trưng – xác suất chuẩn phục vụ tự kiểm chứng thông qua hàm đề xuất `Sim_LoadAiModelFromMemory(const uint8_t* data, int32_t byteLen)`.

## Phụ lục B. Giao thức, dữ liệu và triển khai phần Server

### B.1. Hợp đồng ba bản tin JSON mục tiêu (`Start`, `Action`, `End`)

**1. Bản tin khởi tạo trận đấu (`Start`):**

```json
{
    "TypeMsg": "Start",
    "user_id": "1235",
    "match_id": "0987654321",
    "Data": {
        "Player": { "atk": 10, "def": 5, "speed": 3, "jump": 2 },
        "Bot":    { "atk": 10, "def": 5, "speed": 3, "jump": 2 }
    }
}
```

**2. Bản tin lô thao tác theo nhịp (`Action`, với `Move` nhận giá trị `None`, `Left`, `Right`):**

```json
{
    "TypeMsg": "Action",
    "user_id": "1235",
    "match_id": "0987654321",
    "Data": [
        {
            "Frame": 1,
            "Player": { "Action": "Bump", "Move": "None" },
            "Bot":    { "Action": "Bump", "Move": "None" }
        },
        {
            "Frame": 2,
            "Player": { "Action": "Jump", "Move": "Left" },
            "Bot":    { "Action": "Set",  "Move": "Right" }
        }
    ]
}
```

**3. Bản tin kết thúc trận đấu (`End`):**

```json
{
    "TypeMsg": "End",
    "user_id": "1235",
    "match_id": "0987654321",
    "Data": {
        "Player": { "score": 10 },
        "Bot":    { "score": 5 }
    }
}
```

### B.2. Cấu hình chỉ mục MongoDB 8.0 (theo tài liệu nhánh Server)

```javascript
db.matches.createIndex({ match_id: 1 }, { unique: true });
db.matches.createIndex({ created_at: -1 });
db.matches.createIndex({ status: 1 });
db.frames.createIndex({ match_id: 1, frame: 1 }, { unique: true });
```

### B.3. Các tham số cấu hình dịch vụ Server (`application.properties`)

- `server.port` (mặc định `9000`), `server.maxConcurrentClients` (mẫu `20`): Cổng TCP và giới hạn số máy khách đồng thời của nhóm luồng tiếp nhận.
- `mongo.uri`, `mongo.database`: Thông tin kết nối tới dịch vụ MongoDB nội bộ (`127.0.0.1:27017`).
- `import.retry.enabled`, `initialDelaySeconds`, `intervalSeconds`, `minAgeSeconds`: Chu kỳ quét và ngưỡng tuổi tệp an toàn của tác vụ phát lại dữ liệu dự phòng `.jsonl`.
- `api.port`, `api.keys`, `api.maxPageSize`, `api.tls.keystore`: Cấu hình cổng, khóa xác thực `X-API-Key` (tối thiểu 16 ký tự), kích thước trang truy vấn và chứng chỉ TLS PKCS12 của dịch vụ API.

## Phụ lục C. Cấu hình và kết quả thực nghiệm phần AI

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

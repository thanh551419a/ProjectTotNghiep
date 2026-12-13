# CHƯƠNG 5. KIỂM THỬ VÀ ĐÁNH GIÁ

Chương 5 trình bày phương pháp kiểm thử phân tầng, các kịch bản đánh giá thực nghiệm và kết quả xác minh tính đúng đắn của hệ thống. Để bảo đảm tính trung thực khoa học, chương này tách bạch rõ kết quả kiểm thử tự động đã thực thi trên phân hệ Game với khung kịch bản `T01`–`T18` của phân hệ Server (giữ nhãn chờ thành viên Server điền số đo thực tế trên VPS) và khung đề mục thực nghiệm của phân hệ AI.

## 5.1. Kiểm thử phần Game

### 5.1.1. Môi trường và kịch bản kiểm thử

Nhờ kiến trúc phân tách rạch ròi lõi mô phỏng C++20 khỏi công cụ đồ họa Unity 6, toàn bộ quy tắc vật lý, va chạm và hợp đồng nhị phân có thể được kiểm thử tự động bằng dữ liệu định lượng mà không cần thao tác thủ công qua giao diện. Hệ thống kiểm thử được thực thi trên Windows 10/11 (`x86_64`, MSVC C++20, Unity 6 URP) và gói cài đặt Android (`arm64-v8a`, Android NDK + IL2CPP) theo bốn tầng độc lập từ thấp lên cao:

1. **Tầng khóa bố cục nhị phân lúc biên dịch:** Hệ thống kiểm tra tĩnh (`static_assert`) kiểm chứng kích thước và độ lệch byte của các cấu trúc giao tiếp C-ABI ngay khi biên dịch thư viện gốc cho cả kiến trúc 64-bit máy tính và ARM64 di động.
2. **Tầng kiểm thử đơn vị và bất biến kiến trúc C++20:** Bốn bộ kiểm thử thực thi độc lập ngoài Unity kiểm chứng trực tiếp kho thành phần tập thưa, bất biến một điểm ghi trạng thái, vòng đời khởi tạo – đặt lại trận đấu, toàn bộ cơ học nhảy – giao bóng – va chạm lưới – tính điểm và độ phủ bit-chính-xác của bản chụp trạng thái.
3. **Tầng đối chiếu giải mã liên ngôn ngữ (`.NET` độc lập):** Trình kiểm chứng liên kết trực tiếp mã giải mã C# với thư viện gốc C++ để chạy hàng nghìn nhịp mô phỏng liên tục, đối chiếu hai chiều mọi trường giá trị đọc/ghi và phát hiện sớm bất kỳ giá trị bất thường (`NaN`, `Inf`) nào mà không phụ thuộc Unity Editor.
4. **Tầng kiểm thử tích hợp trên Unity (`P02`–`P05`) và kiểm chứng bản dựng đóng gói:** Bốn bộ kịch bản tự động kiểm tra luồng ánh xạ đầu vào – hồi chiêu (`P02`), đồng bộ vị trí – hoạt ảnh nhân vật (`P03`), máy quay kép – đường dự báo – hiệu ứng âm thanh hình ảnh (`P04`) và luồng 12 màn hình – kinh tế tiến trình – song ngữ Việt/Anh – khôi phục tệp lưu dự phòng (`P05`), kết hợp kiểm tra trực tiếp gói thực thi Windows và gói APK Android.

### 5.1.2. Kiểm thử gameplay và tính đúng của mô phỏng

Các bộ kiểm thử ở tầng lõi mô phỏng C++20 tập trung xác minh định lượng bốn nhóm thuật toán và bất biến vật lý trọng yếu đã thiết kế ở Chương 4:

- **Tính tất định, độ phủ trạng thái và bất biến không phát sinh `NaN`:** Bộ kiểm thử độ phủ bản chụp xác nhận toàn bộ 67/67 điểm kiểm tra lược đồ trong `ComponentStorage`, `CharacterStatStorage` và `IntentStorage` được xuất đầy đủ, không bỏ sót trường trạng thái nào. Trình kiểm chứng chẩn đoán kết hợp bộ giải mã `.NET` thực thi chuỗi kịch bản pha bóng đa dạng qua 19 phân vùng kiểm tra với hơn 898.000 giá trị lá được đối chiếu hai chiều C++ $\leftrightarrow$ C#, ghi nhận **0 nhịp phát sinh giá trị `NaN` hoặc `Inf`** ở mọi góc đánh và mọi mức chỉ số tấn công.
- **Động học nhảy hai pha, ngưỡng đập bóng 80% và giao bóng tấn công hai giai đoạn:** Bộ kiểm thử hợp đồng đầu vào (hơn 455 phép khẳng định tự động) phát lệnh đập bóng quét qua từng nhịp độ cao từ lúc rời sàn đến lúc tiếp đất trên cả cấu hình sức bật thấp ($J = 100$) và sức bật cao ($J = 200$). Kết quả xác nhận 100% lệnh đập dưới ngưỡng $80\%$ độ cao cực đại đều bị từ chối đúng luật, mọi lệnh đập trong cửa sổ hợp lệ $[80\%, 100\%]$ (bao gồm 6 nhịp treo đỉnh) đều được chấp nhận nhạy và hủy đúng xung lực bay lên còn dư. Ở pha phát bóng, các phép thử xác nhận lệnh đập bị khóa an toàn khi `stateFrame = 0`, quá trình giữ – nhả phím đỡ bóng nội suy đúng 60 bước quỹ đạo tung bóng và quy tắc vạch biên 9 m cho phép nhảy đập trên không nhưng kẹp chính xác cầu thủ về `x = 650` nếu tiếp đất khi chưa chạm bóng (`touchCount = 0`).
- **Giao thức bắt tay quét lưới mỏng trước 6 bẫy va chạm góc trên:** Sáu kịch bản bắn bóng tốc độ cao nhắm trực tiếp vào mép băng trên, cạnh bên và góc giao cắt của tấm lưới rộng $0,10\text{ m}$ (từ cả hai chiều sân trái và sân phải) đều vượt qua 100% phép thử: không có trường hợp bóng xuyên qua lưới trong một nhịp rời rạc, không xảy ra hiện tượng kẹt bóng lặp tại góc đỉnh lưới, và phép phân loại mặt xuyên lấp cực tiểu tách bạch nhất quán quỹ đạo nảy vồng qua băng trên với quỹ đạo dội ngược lại sân nhà.
- **Cơ chế thể lực, trượt cứu bóng, nảy sàn hai giai đoạn và chuyển động chậm:** Kết quả chạy thử xác nhận động tác đỡ bóng trượt ở xa bóng giữ thời gian hồi chiêu bằng `0 ms` (chỉ kích hoạt `300 ms` khi chạm bóng thực), lượng hao hụt thể lực tuân thủ đúng tỷ lệ vận tốc bóng (4.3), trượt cứu bóng hai pha (`750 ms`) bảo toàn nguyên vẹn thể lực, cổng chuyển động chậm $1/10$ đóng băng đồng bộ thế giới trong đúng 10 nhịp đồng hồ khi đập trúng bóng sống và tự hủy tức thời ở nhịp bóng chạm sàn trước khi bước vào 50 nhịp nảy hai giai đoạn.

### 5.1.3. Kiểm thử giao diện và dữ liệu người chơi

Ở tầng trình diễn Unity 6 và bản dựng đa nền tảng, bốn nhóm kiểm chứng thực tế đã được xác nhận:
- **Khởi tạo mặt sân 2,5D từ JSON trên Windows và Android IL2CPP:** Kiểm tra nạp lặp lại nhiều lần bốn cảnh sân đấu (`GameplayStage` và ba cảnh hướng dẫn) trên cả bản biên dịch Windows IL2CPP và tệp cài đặt APK Android ARM64 xác nhận lưới mặt sân được tái tạo lũy đẳng, không nhân bản đối tượng, giữ đúng hình học gốc và khắc phục triệt để lỗi hỏng dữ liệu tuần tự hóa cảnh khi nạp trên thiết bị di động.
- **Luồng hướng dẫn nhập môn, điều khiển cảm ứng và bản địa hóa Việt – Anh:** Ba màn hướng dẫn mở trực tiếp từ lộ trình PvE hiển thị rõ ràng thẻ chỉ dẫn cỡ chữ di động, tự động ghi nhận kết quả 3 sao khi hoàn thành; thao tác giữ – vuốt trên nút đập chuyển mượt ba mức lực đánh mà không gây cướp cò; và thao tác chuyển đổi ngôn ngữ Việt $\leftrightarrow$ Anh cập nhật tức thời trên toàn giao diện.
- **Toàn vẹn giao dịch tiến trình và tự phục hồi hồ sơ `.bak`:** Bộ kiểm thử `P05` xác nhận chính xác logic trừ tài nguyên, quy đổi cầu thủ trùng khi chiêu mộ, kiểm tra trần bể điểm tiềm năng khi nâng cấp, ghép đá ba đổi một, quyết toán cược Kim cương và khả năng tự khôi phục hồ sơ người chơi từ bản `.bak` khi tệp lưu chính bị giả lập lỗi cú pháp.
- **Đồng bộ trình diễn khi chuyển động chậm và chuyển màn:** Hoạt ảnh nhân vật duy trì chuyển động mượt trên dòng thời gian thị giác riêng trong pha làm chậm thế giới, xóa sạch trạng thái hoạt ảnh cũ khi sang màn mới và chờ hoàn tất nhịp bóng cuối trước khi mở bảng quyết toán.

### 5.1.4. Kết quả và mức độ đáp ứng yêu cầu Game

Tổng hợp kết quả xác minh trên bốn tầng kiểm thử của phân hệ Game được trình bày tại Bảng 5.1.

**Bảng 5.1. Tổng hợp các tầng kiểm thử và hiện trạng kiểm chứng của phân hệ Game**

| Tầng kiểm thử | Công cụ / Bộ kiểm thử | Phạm vi bất biến được xác minh | Kết quả kiểm chứng |
|---|---|---|---|
| **Khóa biên dịch C-ABI** | Kiểm tra tĩnh `static_assert` (MSVC & Android NDK) | Kích thước và căn chỉnh bộ nhớ của `Input` (36 B), `SimEntityData` (156 B), `NativeSimData` (4.772 B). | Đạt 100% ở mọi cấu hình biên dịch `.dll` và `.so`. |
| **Đơn vị & Kiến trúc C++20** | 4 bộ kiểm thử gốc (`Arch`, `Native`, `InputContract`, `SnapshotCoverage`) | Kho tập thưa, bất biến một điểm ghi, 455+ khẳng định nhảy 80% / giao bóng / thể lực, 6 bẫy quét lưới mỏng và 67/67 điểm phủ bản chụp. | Đạt 0 lỗi thất bại (`0 FAIL`) theo hồ sơ kiểm thử dự án. |
| **Giải mã liên ngôn ngữ** | Trình chạy `.NET` độc lập (`UnityDecoderHarness`) | Đối xứng dữ liệu C++20 $\leftrightarrow$ C# qua 19 phân vùng (898.000+ giá trị lá) ngoài Unity. | Đạt 19/19 phân vùng, 0 giá trị `NaN`/`Inf`, 0 cấp phát GC mỗi nhịp. |
| **Tích hợp Unity & Đóng gói** | Bộ kiểm thử `P02`–`P05`; bản dựng Windows `x86_64` & Android `arm64-v8a` APK | Điều khiển, hoạt ảnh, máy quay, hiệu ứng, 12 màn hình tiến trình, song ngữ Việt – Anh, khôi phục `.bak` và nạp mặt sân JSON trên IL2CPP. | Đạt toàn bộ `FR-G01..07` và `NFR-G01..03`; `[MISSING: bảng đo FPS trên thiết bị Android vật lý nếu Hội đồng yêu cầu]`. |

## 5.2. Kiểm thử phần Server

*(Ghi chú trung thực số liệu: Báo cáo nhánh Server đã thiết kế 18 kịch bản kiểm thử `T01`–`T18` nhưng chưa điền số đo chạy thực tế trên VPS. Hai bảng dưới đây tổng hợp đầy đủ kịch bản thiết kế và giữ nhãn chờ thành viên Server bổ sung kết quả thực nghiệm).*

### 5.2.1. Kiểm thử tiếp nhận và tính toàn vẹn log

Mười kịch bản `T01`–`T10` kiểm tra luồng tiếp nhận hợp lệ `Start -> Action -> End` và cơ chế từ chối bản tin sai quy cách được tổng hợp tại Bảng 5.2.

**Bảng 5.2. Kịch bản kiểm thử tiếp nhận và tính toàn vẹn bản tin của phân hệ Server (`T01`–`T10` theo báo cáo nhánh Server)**

| Mã ca | Kịch bản kiểm thử | Kết quả kỳ vọng theo thiết kế | Kết quả thực tế từ nhánh Server |
|---|---|---|---|
| T01 | Gửi gói `Start` hợp lệ | Trả mã `OK`, tạo 1 hồ sơ trận mới trong `matches`. | `[MISSING: chờ nhóm Server điền kết quả]` |
| T02 | Gửi gói `Action` gồm 10 khung hình hợp lệ | Trả mã `OK`, lưu đủ 10 khung hình vào `frames`. | `[MISSING: chờ nhóm Server điền kết quả]` |
| T03 | Gửi gói `End` hợp lệ | Trả mã `OK`, chốt tỷ số và chuyển trạng thái sang `ended`. | `[MISSING: chờ nhóm Server điền kết quả]` |
| T04 | Gửi trọn vẹn một trận (`Start`, chuỗi `Action`, `End`) | Lưu khớp tổng số khung hình của trận, không thiếu/thừa bản ghi. | `[MISSING: chờ nhóm Server điền kết quả]` |
| T05 – T06 | Độ dài gói tin $\le 0$ hoặc vượt ngưỡng 10 MiB | Từ chối với mã `ERR_SIZE` và đóng kết nối an toàn. | `[MISSING: chờ nhóm Server điền kết quả]` |
| T07 – T08 | Nội dung sai cú pháp JSON, thiếu `match_id` hoặc sai `TypeMsg` | Từ chối với mã `ERR_FORMAT`, dịch vụ không bị gián đoạn. | `[MISSING: chờ nhóm Server điền kết quả]` |
| T09 | Giá trị `Action` hoặc `Move` nằm ngoài danh mục hợp lệ | Từ chối `ERR_FORMAT` (cần mở rộng danh mục `Action` trước khi ghép nối). | `[MISSING: chờ nhóm Server điền kết quả]` |
| T10 | Đối chiếu bản ghi MongoDB với bản tin JSON đã gửi | Toàn bộ chỉ số, thao tác và thứ tự nhịp khớp 100% bản gốc. | `[MISSING: chờ nhóm Server điền kết quả]` |

### 5.2.2. Kiểm thử gửi trùng, đồng thời và phục hồi dữ liệu

Tám kịch bản `T11`–`T18` đánh giá tính lũy đẳng chống trùng, tải đồng thời và cơ chế phục hồi từ tệp `.jsonl` được tổng hợp tại Bảng 5.3.

**Bảng 5.3. Kịch bản kiểm thử gửi trùng, tải đồng thời và phục hồi dữ liệu của phân hệ Server (`T11`–`T18` theo báo cáo nhánh Server)**

| Mã ca | Kịch bản kiểm thử | Hành vi kỳ vọng theo thiết kế | Kết quả thực tế từ nhánh Server |
|---|---|---|---|
| T11 – T12 | Gửi lặp cùng một gói `Action`, `Start` hoặc `End` | Chỉ mục duy nhất `(match_id, frame)` và `upsert` giữ không nhân đôi bản ghi. | `[MISSING: chờ nhóm Server điền kết quả]` |
| T13 | Nhiều luồng gửi đồng thời cùng một gói tin | Ràng buộc duy nhất của MongoDB xử lý an toàn tranh chấp ghi đồng thời. | `[MISSING: chờ nhóm Server điền kết quả]` |
| T14 | Các gói đến đảo thứ tự (`End` hoặc `Action` tới trước `Start`) | Lưu giữ đủ khung hình và hợp nhất đúng hồ sơ trận sau khi nhận đủ gói. | `[MISSING: chờ nhóm Server điền kết quả]` |
| T15 | 20 máy khách kết nối đồng thời gửi trọn trận đấu | Nhóm luồng cố định vận hành ổn định trong trần 2 GB RAM của VPS. | `[MISSING: chờ nhóm Server điền độ trễ, CPU & RAM]` |
| T16 – T17 | Tạm dừng MongoDB hoặc khởi động lại dịch vụ tiếp nhận | Ghi dự phòng `.jsonl` (`OK_PENDING`) và tự động phát lại đủ dữ liệu khi phục hồi. | `[MISSING: chờ nhóm Server điền kết quả]` |
| T18 | Máy khách giả lập mất phản hồi mạng rồi phát lại gói cũ | Kho dữ liệu MongoDB không phát sinh khung hình trùng lặp. | `[MISSING: chờ nhóm Server điền kết quả]` |

### 5.2.3. Kết quả và mức độ đáp ứng yêu cầu Server

Về mặt kiến trúc, thiết kế phân hệ Server đã đảm bảo tính lũy đẳng chống trùng ở cấp chỉ mục cơ sở dữ liệu và khả năng chịu lỗi gián đoạn lưu trữ. Khi hợp nhất bản cuối, thành viên phụ trách Server cần bổ sung số đo thực tế cho các ca `T01`–`T18`, mở rộng danh mục mã hành động và kích hoạt điểm cuối nhận `POST` qua HTTPS như đã thống nhất ở Chương 3.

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

Kết quả thực hiện đối chiếu trực tiếp với bốn mục tiêu đề ra tại phần Mở đầu (Mục 2.1) được tổng hợp trong Bảng 5.4.

**Bảng 5.4. Đối chiếu kết quả đạt được với bốn mục tiêu của đề tài**

| Mục tiêu đề tài | Kết quả kỹ thuật đạt được | Mức độ hoàn thành |
|---|---|---|
| **MT1:** Lõi mô phỏng bóng chuyền 2D tất định C++20 ECS 60 Hz | Hoàn thành thư viện mô phỏng độc lập đồ họa với kho tập thưa, tách biệt Ý định – Trạng thái, thuật toán nhảy 2 pha, thể lực, parabol không lỗi `NaN`, bắt tay quét lưới mỏng và tái diễn không đầu. | **Hoàn thành 100% và vượt qua kiểm thử định lượng.** |
| **MT2:** Cầu nối C-ABI và ứng dụng Unity 6 đa nền tảng | Khóa cứng hợp đồng nhị phân 0 B GC/nhịp; hoàn thiện 12 màn hình song ngữ Việt – Anh, tiến trình nhân vật, điều khiển cảm ứng và nạp mặt sân JSON ổn định trên Windows & Android IL2CPP. | **Hoàn thành và đóng gói thực thi đa nền tảng.** |
| **MT3:** Chuẩn hóa giao thức thu thập nhật ký Client – Server | Đối chiếu chi tiết hợp đồng ba gói JSON (`Start`, `Action`, `End`) giữa C# và Server Java / MongoDB; xác lập kiến trúc gom lô theo pha bóng qua HTTPS REST API cổng 443. | **Hoàn thành đặc tả; chờ đồng bộ cổng HTTPS và số đo `T01`–`T18`.** |
| **MT4:** Đánh giá tương thích và thiết kế tích hợp mô hình AI | Làm rõ bản chất mô hình Random Forest 100 cây, chỉ ra các thông số vật lý cần đồng bộ trước khi huấn luyện lại và thiết kế cổng C-ABI nạp tệp `.srf` có tự kiểm chứng `Golden Test`. | **Hoàn thành thiết kế cổng tích hợp; chờ huấn luyện lại trên lõi mới.** |

### 5.4.2. Hạn chế và các yếu tố ảnh hưởng đến độ tin cậy

Hệ thống hiện còn bốn giới hạn kỹ thuật cần lưu ý trong lộ trình hợp nhất tiếp theo: (1) mô hình Random Forest nguyên mẫu cần được tái tạo dữ liệu và huấn luyện lại trên bộ thông số mặt sàn và thể lực hiện hành của lõi C++20; (2) bản tin `Start` cần đính kèm hạt giống ngẫu nhiên khởi tạo để trình tái diễn không đầu khớp tuyệt đối qua các pha xác suất đỡ văng bóng; (3) kênh gửi nhật ký từ máy khách cần bổ sung cơ chế xác thực phiên trước khi mở công khai; và (4) chế độ Đấu trường hiện vận hành đối kháng 1 đấu 1 cục bộ với đối thủ máy phân hạng, chưa phải ghép trận trực tuyến nhiều người chơi.

## 5.5. Kết luận chương

Chương 5 đã xác nhận bằng thực nghiệm tính đúng đắn, tính tất định và độ ổn định đa nền tảng của phân hệ Game qua bốn tầng kiểm thử tự động, đồng thời trình bày trung thực trạng thái kiểm thử của phân hệ Server và mức độ hoàn thành bốn mục tiêu đề tài.

---

# KẾT LUẬN VÀ HƯỚNG PHÁT TRIỂN

## 1. Kết quả và đóng góp của phần Game

Đồ án đã giải quyết trọn vẹn bài toán kiến trúc và xây dựng sản phẩm của phân hệ Game cùng các giao diện tích hợp liên phân hệ, thể hiện qua bốn đóng góp kỹ thuật chính:
1. **Kiến trúc và thuật toán lõi mô phỏng C++20 tất định:** Xây dựng thư viện mô phỏng bóng chuyền 2D hoàn toàn độc lập với công cụ dựng hình trên nền ECS tập thưa 60 Hz, đề xuất và kiểm chứng hiệu quả các mô hình động học nhảy hai pha gắn với ngưỡng đập 80%, đánh đổi thể lực – trượt cứu bóng, quỹ đạo parabol giải tích an toàn số học và giao thức bắt tay đoạn quét liên tục chống xuyên lưới mỏng.
2. **Tầng trình diễn tương tác Unity 6 và cầu nối C-ABI đa nền tảng:** Thiết kế giao diện nhị phân hai bộ đệm không phát sinh rác bộ nhớ mỗi nhịp, phát triển hoàn chỉnh 12 màn hình chức năng song ngữ Việt – Anh và giải quyết triệt để độ ổn định đóng gói trên Windows cùng Android ARM64 IL2CPP.
3. **Chuẩn hóa kiến trúc truyền nhật ký hành vi cho thiết bị di động:** Xác lập hợp đồng dữ liệu ba gói JSON gom lô theo pha bóng qua HTTPS REST API cổng 443 kết hợp tầng lưu trữ lũy đẳng của nhánh Server.
4. **Thiết kế cổng tích hợp mô hình học máy an toàn thời gian chạy:** Cô lập bộ suy luận AI sau ranh giới ý định hành động và mặt nạ vật lý, đồng thời thiết kế định dạng mô hình nhị phân phẳng có tự kiểm chứng `Golden Test` và cơ chế quay lui tự động.

## 2. Kết quả và đóng góp của phần Server

*(Tổng hợp từ báo cáo nhánh Server):* Đã xây dựng kiến trúc dịch vụ Java 17 và mô hình cơ sở dữ liệu MongoDB 8.0 tiếp nhận nhật ký `Start`, `Action`, `End`, đảm bảo chống trùng lũy đẳng bằng chỉ mục ghép `(match_id, frame)`, chịu lỗi gián đoạn lưu trữ bằng cơ chế ghi dự phòng `.jsonl` và cung cấp REST API chỉ đọc có khóa xác thực cho hệ thống huấn luyện AI trên môi trường VPS Linux.

## 3. Kết quả và đóng góp của phần AI

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

## 4. Hạn chế và hướng phát triển của hệ thống

Trong giai đoạn tiếp theo, nhóm định hướng phát triển hệ thống theo bốn bước: (1) tái tạo tập dữ liệu trên lõi C++20 hiện hành để huấn luyện lại mô hình Random Forest và kích hoạt nạp động tệp `.srf` qua C-ABI; (2) mở điểm cuối tiếp nhận HTTPS cổng 443 kèm lưu hàng đợi bền vững phía Unity và hạt giống ngẫu nhiên trong gói `Start`; (3) kích hoạt 4 khe thực thể đồng đội đã dự phòng trong kho ECS để mở rộng lên thể thức bóng chuyền 3 đấu 3 chuyên môn hóa vị trí; và (4) tận dụng tính tất định cùng kích thước bản chụp gọn nhẹ của lõi C++20 để phát triển chế độ đối kháng trực tuyến qua mạng theo cơ chế đồng bộ đầu vào có quay lui (*Rollback Netcode*).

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

### A.5. Danh mục 12 cảnh màn hình trong cấu hình đóng gói sản phẩm Unity 6

| Chỉ số Build | Định danh cảnh | Nhóm chức năng | Vai trò trong sản phẩm |
|---:|---|---|---|
| 0 | `MainMenu` | Sảnh & Điều hướng | Khởi tạo phiên, hiển thị cầu thủ đại diện, tài nguyên và cài đặt chung. |
| 1 | `PvECampaign` | Tiến trình chiến dịch | Bản đồ 11 màn PvE (3 màn hướng dẫn + 8 màn đấu đối thủ máy) và mốc sao. |
| 2 | `PvPArena` | Đấu trường đặt cược | Chọn 6 đối thủ máy phân hạng và thiết lập mức cược Kim cương. |
| 3 | `ShopScouting` | Kinh tế & Tuyển mộ | Chiêu mộ vận động viên 1 lượt và 10 lượt theo 13 bậc hiếm. |
| 4 | `PlayerManagement` | Quản lý đội hình | Danh sách cầu thủ sở hữu, chọn nhân vật ra sân và quản lý thẻ trùng. |
| 5 | `PlayerUpgrade` | Phát triển cầu thủ | Phân bổ Vàng, EXP nâng 4 chỉ số cơ bản và nâng bậc giới hạn (+1..+5). |
| 6 | `InventoryVault` | Kho vật phẩm | Quản lý 13 hạng đá nâng bậc và bàn chế tác ghép đá ba đổi một. |
| 7 | `New Scene` | Đấu tự do & Kiểm thử | Sân đấu tiêu chuẩn 15 điểm và cảnh neo cho các bộ kiểm thử tự động. |
| 8 | `GameplayStage` | Sân thi đấu chính | Cảnh thi đấu dùng chung cho Chiến dịch PvE và Đấu trường đặt cược. |
| 9 – 11 | `TutorialStage1..3` | Hướng dẫn tương tác | Ba cảnh sân huấn luyện trực quan đầu lộ trình PvE (tự động cấp 3 sao). |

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
            "Bot":    { "Action": "Bump", "Move" : "None" }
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

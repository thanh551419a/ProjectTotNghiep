# CHƯƠNG 3. PHÂN TÍCH YÊU CẦU HỆ THỐNG

Chương 3 phân tích các yêu cầu chức năng, phi chức năng và hợp đồng trao đổi dữ liệu của hệ thống, tách bạch rõ phần đặc tả bài toán với giải pháp cài đặt ở Chương 4. Nội dung chương bao gồm đặc tả thiết kế trò chơi và luồng nghiệp vụ của phân hệ Game, tổng hợp yêu cầu toàn vẹn dữ liệu của phân hệ Server, giữ nguyên khung đề mục của phân hệ AI và xác lập các hợp đồng tích hợp `Game – Server – AI`.

## 3.1. Phân tích phần Game

### 3.1.1. Tài liệu thiết kế trò chơi (GDD)

*The Spike Cross Remastered* là trò chơi bóng chuyền đối kháng hai chiều nhìn ngang sân kết hợp mặt sàn phối cảnh 2,5D, vận hành trên hai vòng lặp nghiệp vụ bổ trợ lẫn nhau:

1. **Vòng lặp thi đấu chiến thuật trong trận:** Mỗi pha bóng khởi đầu từ trạng thái chuẩn bị giao bóng (phát bóng tiêu chuẩn hoặc giao bóng tấn công hai giai đoạn), chuyển sang trạng thái bóng sống tuân thủ luật tối đa 3 chạm mỗi bên (đỡ bước một, chuyền dựng bóng, bật nhảy đập bóng ba mức lực hoặc trượt cứu bóng sát sàn) và kết thúc khi bóng chạm mặt sàn hoặc vi phạm số chạm tối đa. Không gian sân sử dụng tỷ lệ quy chiếu 80 đơn vị mô phỏng tương ứng 1,00 m thực tế (mỗi nửa sân dài 9,00 m, đỉnh lưới cao 2,80 m). Trận đấu kết thúc khi một bên chạm mốc điểm thắng mục tiêu (11 điểm ở chế độ chiến dịch và đấu cược, hoặc 15 điểm ở chế độ đấu tự do).
2. **Vòng lặp phát triển đội hình ngoài trận:** Hoàn thành chuỗi 11 màn Chiến dịch PvE (3 màn hướng dẫn nhập môn cấp tự động 3 sao và 8 màn đấu đối thủ máy tăng dần độ khó) hoặc thắng cược tại Đấu trường mang lại Vàng, Kim cương, điểm kinh nghiệm (EXP) và Đá nâng bậc. Người chơi sử dụng tài nguyên để chiêu mộ cầu thủ mới từ 18 vận động viên thuộc 13 bậc hiếm (D- đến S), chọn cầu thủ ra sân, nâng cấp bốn chỉ số cơ bản, nâng bậc giới hạn (+1 đến +5) và ghép đá theo tỷ lệ ba đổi một.

Hệ thống điều khiển hướng tới thao tác hai ngón cái trên màn hình cảm ứng ngang đồng thời tương thích bàn phím máy tính: cụm trái điều khiển di chuyển ngang; cụm phải gồm các nút hành động đổi vai trò theo ngữ cảnh dưới đất hoặc trên không, hỗ trợ giữ – kéo để chọn lực đập và cho phép tùy biến bố cục nút bấm.

### 3.1.2. Tác nhân và yêu cầu chức năng, phi chức năng

Phân hệ Game phục vụ hai tác nhân trực tiếp trong trận đấu là **Người chơi** (điều khiển cầu thủ sân trái và quản lý tiến trình đội hình) và **Đối thủ tự động — Bot AI** (điều khiển cầu thủ sân phải ở mỗi nhịp mô phỏng), cùng một tác nhân hệ thống ngoài tùy chọn là **Dịch vụ máy chủ thu thập nhật ký** (nhận nhật ký thao tác khi có mạng mà không ảnh hưởng tới chế độ ngoại tuyến). Các yêu cầu chức năng (`FR-G*`) và phi chức năng (`NFR-G*`) được tổng hợp tại Bảng 3.1.

**Bảng 3.1. Danh mục yêu cầu chức năng và phi chức năng của phân hệ Game**

| Mã | Nhóm yêu cầu | Đặc tả yêu cầu hệ thống | Trạng thái |
|---|---|---|---|
| FR-G01 | Cơ học cầu thủ | Mô phỏng di chuyển, nhảy hai pha, giao bóng hai giai đoạn, đỡ/chuyền/đập bóng, trượt cứu bóng và cơ chế thể lực ở nhịp 60 Hz. | Đã triển khai |
| FR-G02 | Vật lý bóng & luật | Mô phỏng quỹ đạo bóng giải tích, phản xạ va chạm đỉnh và thân lưới, nảy sàn sau ghi điểm, xét điểm trong/ngoài biên và luật 3 chạm. | Đã triển khai |
| FR-G03 | Hướng dẫn tân thủ | Tích hợp 3 màn hướng dẫn tương tác trực tiếp ở đầu chiến dịch PvE, hướng dẫn theo từng bước thao tác và tự động cấp 3 sao khi hoàn thành. | Đã triển khai |
| FR-G04 | Chế độ thi đấu | Hỗ trợ chiến dịch PvE 11 màn lưu mốc sao, đấu trường đặt cược Kim cương với 6 đối thủ máy và chế độ đấu tự do. | Đã triển khai |
| FR-G05 | Đội hình & nâng cấp | Quản lý 18 cầu thủ (3 vị trí WS, MB, Se; 13 bậc hiếm), chọn cầu thủ ra sân, nâng 4 chỉ số trong bể điểm, nâng bậc +1..+5 và ghép đá 3 đổi 1. | Đã triển khai |
| FR-G06 | Tuyển mộ (Gacha) | Chiêu mộ 1 lượt và 10 lượt theo trọng số bậc hiếm, tự động quy đổi cầu thủ quay trùng sang đá nâng bậc hoặc tài nguyên. | Đã triển khai |
| FR-G07 | Giao diện & bản địa hóa | Hỗ trợ chuyển đổi tức thời ngôn ngữ Việt – Anh, điều chỉnh âm lượng, tạm dừng trận đấu và kéo thả tùy biến bố cục phím cảm ứng. | Đã triển khai |
| FR-G08 | Xuất nhật ký trận đấu | Thu gom thao tác theo nhịp và gửi bất đồng bộ về máy chủ mà không gây trễ vòng lặp mô phỏng. | Nguyên mẫu (chờ đồng bộ cổng gửi) |
| NFR-G01 | Tính tất định & tách tầng | Lõi mô phỏng C++20 độc lập hoàn toàn với bộ dựng hình; cùng đầu vào và cấu hình phải cho chuỗi trạng thái đồng nhất khi tái diễn không đầu. | Đã triển khai |
| NFR-G02 | Hiệu năng biên ngôn ngữ | Giao tiếp C++ – C# ở tần số 60 Hz dùng cấu trúc kích thước cố định, không phát sinh cấp phát bộ nhớ thu gom rác (GC) mỗi khung hình. | Đã triển khai |
| NFR-G03 | Bền vững & đa nền tảng | Lưu hồ sơ cục bộ an toàn trước sự cố ngắt nguồn; đóng gói chạy ổn định trên Windows (`x86_64`) và Android (`arm64-v8a` IL2CPP). | Đã triển khai |

### 3.1.3. Biểu đồ ca sử dụng và đặc tả chức năng

Hệ thống ca sử dụng tổng quát giữ nguyên theo biểu đồ `UCTQ` đã phê duyệt trong hồ sơ thiết kế Visual Paradigm của nhóm, bao quát các phân vùng chọn chế độ chơi, thi đấu trên sân, quản lý – nâng cấp nhân vật, tuyển mộ và cài đặt hệ thống. Đặc tả năm ca sử dụng cốt lõi của phân hệ Game được trình bày gọn tại Bảng 3.2.

**Bảng 3.2. Đặc tả các ca sử dụng cốt lõi của phân hệ Game**

| Mã UC | Tên ca sử dụng | Tác nhân | Tiền điều kiện | Luồng sự kiện chính | Hậu điều kiện |
|---|---|---|---|---|---|
| UC-G01 | Thực hành hướng dẫn nhập môn | Người chơi | Hồ sơ đã nạp; chọn màn 1–3 tại Chiến dịch PvE. | Hiển thị chỉ dẫn theo ngôn ngữ hiện hành, mở khóa tuần tự từng kỹ thuật mục tiêu và xác nhận đủ số thao tác hợp lệ từ lõi mô phỏng. | Ghi nhận hoàn thành 3 sao, mở khóa màn kế tiếp và lưu hồ sơ. |
| UC-G02 | Thi đấu PvE hoặc đấu cược PvP | Người chơi, Bot AI | Có cầu thủ ra sân; đủ Kim cương nếu đặt cược. | Khởi tạo trận với chỉ số hai bên; lặp chu trình 60 Hz kết hợp thao tác người chơi và Bot AI để mô phỏng pha bóng tới khi đạt điểm thắng. | Hiển thị bảng tổng kết, cộng thưởng hoặc quyết toán cược và lưu tiến trình. |
| UC-G03 | Tuyển mộ cầu thủ (Gacha) | Người chơi | Số dư đủ gói 1 lượt hoặc 10 lượt. | Khấu trừ Kim cương, rút ngẫu nhiên có trọng số theo 13 bậc hiếm, mở khóa cầu thủ mới hoặc quy đổi thẻ trùng sang đá nâng bậc. | Cập nhật danh sách sở hữu, kho đá và số dư tài nguyên. |
| UC-G04 | Quản lý đội hình, nâng cấp & ghép đá | Người chơi | Sở hữu cầu thủ hoặc đá nâng bậc trong kho. | Chọn cầu thủ ra sân; dùng Vàng + EXP tăng 4 chỉ số trong trần bể điểm; dùng đá nâng bậc mở mốc +1..+5 hoặc ghép 3 đá bậc thấp thành 1 đá bậc trên. | Chỉ số thực chiến mới được lưu bền vững cho các trận kế tiếp. |
| UC-G05 | Tùy chỉnh điều khiển & cài đặt | Người chơi | Mở Cài đặt tại sảnh hoặc Tạm dừng trong trận. | Đổi ngôn ngữ Việt / Anh, chỉnh âm lượng, bật/tắt hỗ trợ nhảy đón bóng hoặc kéo thả vị trí và tỷ lệ kích thước cụm nút cảm ứng. | Áp dụng tức thời cấu hình giao diện và lưu cho phiên sau. |

### 3.1.4. Luồng chơi trận, quản lý nhân vật và lưu tiến trình

Luồng điều hướng giữa 12 cảnh màn hình và vòng đời phiên ứng dụng được mô hình hóa trên Hình 3.1.

![Hình 3.1. Biểu đồ hoạt động điều hướng 12 cảnh và luồng thực thi tổng thể của trò chơi.](../docs/diagrams/BD02_DieuHuongScene_VaLuongThucThiGame.png)

*Hình 3.1. Biểu đồ hoạt động điều hướng 12 cảnh và luồng thực thi tổng thể của trò chơi.*

Theo Hình 3.1, ứng dụng tách rõ ba chặng vận hành: (1) **khởi tạo phiên** tại sảnh chính để nạp danh mục cấu hình tĩnh và tự động phục hồi hồ sơ người chơi từ bản dự phòng nếu tệp chính bị hỏng; (2) **quản lý tiến trình ngoài trận** kiểm duyệt tập trung mọi thay đổi đội hình, tài nguyên trước khi ghi lưu xuống bộ nhớ thiết bị; và (3) **chặng thi đấu** truyền gói ngữ cảnh chỉ số hai cầu thủ sang cảnh sân đấu hoặc sân hướng dẫn, vận hành lõi mô phỏng tới khi kết thúc trận rồi quay về đúng màn hình xuất phát để quyết toán phần thưởng.

## 3.2. Phân tích phần Server

*(Ghi chú phạm vi: Nội dung mục 3.2 tổng hợp có đối chiếu từ tài liệu báo cáo nhánh Server và hợp đồng dữ liệu mục tiêu của nhóm).*

### 3.2.1. Yêu cầu thu thập và quản lý log trận đấu

Phân hệ Server tiếp nhận tập trung nhật ký thao tác trận đấu từ ứng dụng khách để cung cấp dữ liệu cho hệ thống huấn luyện AI mà không tham gia vào vòng lặp thời gian thực của trận đấu. Vòng đời dữ liệu mỗi trận gồm ba loại bản tin JSON (mẫu đầy đủ tại Phụ lục B.1): `Start` (khai báo `user_id`, `match_id` và bốn chỉ số của hai bên), `Action` (mảng khung hình thao tác gồm `Action` và `Move` của cả người chơi lẫn Bot) và `End` (tỷ số kết thúc trận). Các ràng buộc kiểm tra đầu vào được tổng hợp tại Bảng 3.3.

**Bảng 3.3. Ràng buộc dữ liệu bản tin của phân hệ Server và ghi chú đối chiếu với phân hệ Game**

| Hạng mục | Trường bắt buộc | Quy tắc kiểm tra phía Server | Ghi chú đối chiếu với phân hệ Game |
|---|---|---|---|
| **Khung bản tin** | Kích thước & mã hóa | Dung lượng trong khoảng $(0, 10\text{ MiB}]$; chuỗi JSON UTF-8 hợp lệ. | Đủ chứa trọn lô thao tác của pha bóng dài hoặc cả trận đấu. |
| **Định danh chung** | `TypeMsg`, `user_id`, `match_id` | Chuỗi khác rỗng; `TypeMsg` thuộc `{Start, Action, End}`. | Tương thích trực tiếp với lược đồ mục tiêu. |
| **Gói `Start`** | `Player`, `Bot` (`atk, def, speed, jump`) | Bốn chỉ số mỗi bên là số nguyên không âm. | Khớp với bộ bốn chỉ số thực chiến của lõi C++20. |
| **Gói `Action`** | `Data[]` gồm `{Frame, Player, Bot}` | `Frame > 0`; `Move` thuộc `{None, Left, Right}`; tập `Action` hiện khai báo 5 nhãn cơ bản. | Cần mở rộng danh sách `Action` hợp lệ phía Server để bao phủ phát bóng, ba mức lực đập và trượt cứu bóng (Phụ lục A.3). |
| **Gói `End`** | `Player.score`, `Bot.score` | Số nguyên không âm; chuyển trạng thái trận sang `ended`. | Khớp với hợp đồng kết thúc trận đấu. |

### 3.2.2. Ca sử dụng tiếp nhận, lưu trữ và phục hồi dữ liệu

Phân hệ Server giao tiếp với hai tác nhân ngoài là **Game Client** và **Hệ thống huấn luyện AI**, cùng bộ lập lịch phục hồi nội bộ. Các chức năng tiếp nhận và điểm cuối truy vấn được tóm tắt tại Bảng 3.4.

**Bảng 3.4. Đặc tả các chức năng tiếp nhận, phục hồi và giao diện truy vấn của phân hệ Server**

| Mã | Chức năng / Điểm cuối | Tác nhân | Quy trình xử lý chính |
|---|---|---|---|
| UC-S01 | Tiếp nhận và kiểm duyệt gói tin | Game Client | Kiểm tra kích thước và lược đồ JSON; trả mã xác nhận (`OK`, `DUPLICATE`, `OK_PENDING`) hoặc mã từ chối (`ERR_SIZE`, `ERR_FORMAT`). |
| UC-S02 | Lưu trữ hồ sơ trận và khung hình | Dịch vụ tiếp nhận | Cập nhật lũy đẳng (`upsert`) thông tin trận theo `match_id`, chèn lô khung hình `Action` vào MongoDB và chốt tỷ số khi nhận gói `End`. |
| UC-S03 | Ghi dự phòng khi gián đoạn DB | Dịch vụ tiếp nhận | Khi MongoDB tạm ngừng phản hồi, ghi nối tiếp nguyên vẹn gói tin xuống tệp dòng JSON trên đĩa và trả mã `OK_PENDING`. |
| UC-S04 | Phát lại tệp dự phòng & dọn trận treo | Bộ lập lịch nền | Quét định kỳ các tệp dự phòng đã đóng để nhập lại vào MongoDB; chuyển các trận thiếu gói `End` quá hạn sang trạng thái `abandoned`. |
| API-S01..03 | `GET /api/v1/health`, `/matches`, `/frames` | Giám sát, Hệ thống AI | Kiểm tra sức khỏe dịch vụ và cấp quyền đọc phân trang danh sách trận `ended` cùng chuỗi khung hình theo khóa xác thực `X-API-Key`. |

### 3.2.3. Yêu cầu toàn vẹn dữ liệu và xử lý gửi trùng

Để bảo đảm chất lượng tập dữ liệu học máy trên mạng di động không ổn định, phân hệ Server phải thỏa mãn bốn yêu cầu toàn vẹn: (1) **chống trùng ở cấp cơ sở dữ liệu** theo khóa `match_id` cho trận đấu và khóa ghép `(match_id, frame)` cho từng khung hình; (2) **chịu trùng lặp một phần trong lô** để vẫn lưu các khung hình mới khi máy khách gửi lại gói `Action`; (3) **chấp nhận gói đến lệch thứ tự** (`Action` hoặc `End` tới trước `Start`) và hợp nhất đủ thông tin sau đó; và (4) **phân tách trạng thái trận** (`started`, `ended`, `abandoned`) giúp quy trình huấn luyện chỉ lấy các trận hoàn chỉnh.

## 3.3. Phân tích phần AI

### 3.3.1. Đầu vào, đầu ra và phạm vi điều khiển của bot

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

### 3.3.2. Yêu cầu đối với dữ liệu và nhãn hành động

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

### 3.3.3. Quy trình huấn luyện, tích hợp và đánh giá bot

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

## 3.4. Yêu cầu kết nối giữa các phân hệ

### 3.4.1. Dữ liệu và hành động trao đổi giữa Game - AI

Kiến trúc lõi mô phỏng C++20 đóng vai trò nền tảng trực tiếp cho quy trình huấn luyện và vận hành Bot AI thông qua cơ chế **tái tạo trận đấu không giao diện (*Headless Match Reconstruction*)** và **ranh giới ý định điều khiển**. Phân tích đối chiếu giữa lõi mô phỏng hiện hành và hệ thống huấn luyện AI xác lập bốn yêu cầu kỹ thuật cốt lõi:

1. **Tái tạo tập dữ liệu đặc trưng từ nhật ký thao tác tối giản:** Bản tin `Action` thu thập từ người chơi không chứa tọa độ bóng, vận tốc hay thời gian hồi chiêu mà chỉ chứa chuỗi thao tác rời rạc `(Action, Move)` theo từng nhịp. Nhờ lõi C++20 hoàn toàn độc lập với Unity và tuân thủ quan hệ chuyển trạng thái tất định (2.1), hệ thống huấn luyện có thể biên dịch lõi mô phỏng thành công cụ dòng lệnh không đầu: nạp bốn chỉ số từ gói `Start`, phát lại tuần tự chuỗi thao tác của từng nhịp và trích xuất vector đặc trưng trạng thái đầy đủ tại mọi thời điểm mà không tốn băng thông truyền tải trạng thái từ điện thoại người chơi.
2. **Bản chất dữ liệu mô hình và sự phân biệt với vector đặc trưng:** Mô hình học máy được sử dụng là **rừng ngẫu nhiên (Random Forest)** gồm 100 cây quyết định phân loại 9 lớp hành động, không phải mạng nơ-ron sâu và **không sử dụng vector nhúng (*embedding vector*)**. Ở thời điểm suy luận, lõi C++ trích xuất một vector đặc trưng số thực kích thước cố định (21 hoặc 27 chiều biểu diễn vị trí tương đối, vận tốc bóng, điểm rơi giải tích $x_{\text{land}}$, số chạm và trạng thái hồi chiêu); còn dữ liệu mô hình truyền từ máy chủ xuống ứng dụng thực chất là cấu trúc cây phân nhánh (chỉ số đặc trưng so sánh, ngưỡng chia) cùng phân phối xác suất lớp tại các nút lá.
3. **Cô lập mô hình học máy sau ranh giới ý định và mặt nạ vật lý:** Mô hình chỉ quyết định *lựa chọn kỹ thuật chạm bóng*, phối hợp với bộ điều hướng hình học đón điểm rơi và lớp **mặt nạ an toàn vật lý** để sinh ra cấu trúc *ý định hành động* đồng nhất với người chơi. Nhờ thiết kế này, việc thay thế hoặc cập nhật mô hình AI không can thiệp vào bất kỳ quy tắc vật lý, va chạm hay chấm điểm nào của lõi mô phỏng. Ngoài ra, thay vì xuất mô hình thành mã nguồn C++ tĩnh dung lượng lớn (~20 MB), dữ liệu rừng cây cần được tuần tự hóa thành định dạng nhị phân phẳng gọn nhẹ (~3,4 MB chưa nén) để nạp động ở thời gian chạy.
4. **Yêu cầu đồng bộ miền vật lý và hạt giống ngẫu nhiên khi tái diễn:** Do lõi mô phỏng sản phẩm đã nâng cấp cao độ mặt sàn (từ 150 lên 265 đơn vị), hệ số vận tốc đập, động học nhảy hai pha và bổ sung cơ chế thể lực – trượt cứu bóng so với phiên bản môi trường dùng huấn luyện nguyên mẫu AI ban đầu, các ngưỡng chia tọa độ trong cây quyết định cũ không còn khớp miền giá trị. Đồng thời, cơ chế xác suất đỡ văng bóng khi thể lực xuống thấp cần được cố định bằng một hạt giống ngẫu nhiên (*random seed*) truyền kèm đầu trận để quá trình tái diễn không giao diện khớp tuyệt đối với trận đấu gốc trước khi huấn luyện lại mô hình.

### 3.4.2. Luồng dữ liệu Game - Server và Server - AI

Kết quả đối chiếu giữa hợp đồng ba bản tin JSON mục tiêu (`Start`, `Action`, `End`), hiện trạng phía ứng dụng Unity và thiết kế nhánh Server được tổng hợp tại Bảng 3.5.

**Bảng 3.5. Đối chiếu hợp đồng dữ liệu mục tiêu, hiện trạng phía Unity C# và thiết kế nhánh Server**

| Hạng mục đối chiếu | Hợp đồng mục tiêu | Hiện trạng ứng dụng khách | Thiết kế nhánh Server | Yêu cầu đồng bộ khi hợp nhất |
|---|---|---|---|---|
| **Giao thức truyền tải** | JSON trên kênh truyền tin cậy | Có sẵn khung gửi HTTP `POST` bất đồng bộ (đang tắt mặc định). | Tiếp nhận qua Raw TCP cổng 9000 (tiền tố 4 byte); cổng HTTP chỉ mở `GET` cho AI. | Thống nhất hội tụ về một giao thức chung giữa Client và cổng tiếp nhận Server. |
| **Lược đồ & Gom lô** | Ba gói `Start`, `Action` (mảng khung), `End` | Đang gom lô theo từng pha bóng và mới ghi thao tác người chơi. | Hỗ trợ đúng 3 gói và chèn lô MongoDB, nhưng đang ví dụ lô nhỏ 10 khung/kết nối. | Chuẩn hóa C# xuất đủ thao tác hai bên theo đúng 3 gói; giữ gom lô theo pha bóng (10–25 gói/trận). |
| **Tập nhãn `Action`** | Toàn bộ hành động hợp lệ trên sân | Quản lý đủ 15 mã hành động của lõi C++20. | Mới cho phép 5 chuỗi hành động cơ bản. | Mở rộng bộ kiểm tra của Server khớp bảng mã hành động tại Phụ lục A.3. |
| **Quản lý `match_id`** | Định danh duy nhất mỗi trận | Client tự sinh mã định danh duy nhất ngay đầu trận. | Lược đồ nhận từ Client nhưng thuyết minh còn chỗ ghi Server sinh mã. | Thống nhất quy tắc Client tự sinh `match_id` (UUID) để ghi đệm an toàn khi mạng trễ. |
| **Xác nhận & Thử lại** | Không mất và không nhân đôi khung | Hàng đợi bộ nhớ RAM 32 gói, chưa lưu đĩa khi thoát ứng dụng. | Trả mã xác nhận rõ ràng và chống trùng lũy đẳng trên MongoDB. | Bổ sung lưu hàng đợi chờ gửi xuống bộ nhớ thiết bị kèm thử lại có giãn cách phía Unity. |

Để chọn giao thức phù hợp cho bản phát hành đầu tiên trên điện thoại, Bảng 3.6 đối sánh trực tiếp phương án **Raw TCP cổng 9000** với **HTTPS REST API cổng 443**.

**Bảng 3.6. So sánh Raw TCP và HTTPS REST API cho bài toán gửi nhật ký trận đấu từ thiết bị di động**

| Tiêu chí | Raw TCP + Tiền tố 4 byte (Cổng 9000) | HTTPS REST API (Cổng chuẩn 443) |
|---|---|---|
| **Hiệu năng gom lô** | Tiêu đề 4 byte rất nhỏ, nhưng với tần suất gửi 10–25 giây/lần theo pha bóng thì mức tiết kiệm băng thông không đáng kể. | Hỗ trợ nén `gzip` và tái sử dụng kết nối (*Keep-Alive*), giúp dung lượng truyền thực tế của mảng JSON nhỏ hơn văn bản thô. |
| **Độ phức tạp & Tin cậy** | Phải tự quản lý luồng socket, ghép mảnh byte và phát hiện đứt kết nối ngầm khi chuyển mạng di động. | Tận dụng trực tiếp `UnityWebRequest` bất đồng bộ có quản lý thời gian chờ và mã trạng thái HTTP chuẩn. |
| **Bảo mật & Triển khai Android** | Truyền văn bản thuần dễ bị giả mạo nhật ký; cổng phi chuẩn 9000 dễ bị chặn bởi tường lửa Wi-Fi công cộng. | Mã hóa TLS toàn trình, đi qua cổng 443 tương thích mọi mạng di động và đáp ứng mặc định chính sách bảo mật của Android. |

Từ Bảng 3.6, đồ án đề xuất sử dụng **HTTPS REST API (cổng 443)** làm giao thức chính thức cho bản phát hành đầu tiên, giữ nguyên lược đồ ba gói JSON (`Start`, `Action`, `End`) và tận dụng nguyên vẹn tầng kiểm duyệt, lưu trữ chống trùng MongoDB của nhánh Server phía sau tầng Reverse Proxy TLS.

### 3.4.3. Điều kiện chấp nhận và phạm vi tích hợp

Các điều kiện chấp nhận kỹ thuật tại bốn ranh giới tích hợp của hệ thống được xác lập trong Bảng 3.7.

**Bảng 3.7. Đánh giá mức độ sẵn sàng và điều kiện chấp nhận tích hợp giữa ba phân hệ**

| Ranh giới tích hợp | Hiện vật đã sẵn sàng | Hạng mục cần đồng bộ tiếp theo | Điều kiện chấp nhận kỹ thuật |
|---|---|---|---|
| **Lõi C++20 $\leftrightarrow$ Unity 6** | Cầu nối C-ABI cố định, bảng trạng thái hai bộ đệm, trình giải mã kiểm chứng và 12 màn hình. | Xuất thêm mã hành động tức thời của Bot sang C# khi bật ghi nhật ký hai bên. | Không phát sinh cấp phát GC mỗi nhịp; vượt qua toàn bộ bộ kiểm thử hợp đồng. |
| **Unity 6 $\rightarrow$ Server** | Khung gửi HTTP bất đồng bộ phía C#; kho chống trùng MongoDB và ghi dự phòng phía Server. | Chuẩn hóa bộ xuất 3 gói JSON, mở rộng danh mục `Action` và mở điểm cuối `POST` HTTPS. | Gián đoạn mạng không gây khựng nhịp 60 Hz; gửi lặp gói không sinh bản ghi trùng. |
| **Server $\rightarrow$ Huấn luyện AI** | API truy vấn chỉ đọc có khóa `X-API-Key`; lõi C++20 độc lập đồ họa biên dịch được không đầu. | Đồng bộ thông số vật lý mới sang môi trường huấn luyện và gắn hạt giống ngẫu nhiên đầu trận. | Quỹ đạo bóng và vị trí nhân vật khi tái diễn không đầu khớp với trận đấu gốc. |
| **Mô hình AI $\rightarrow$ Lõi C++20** | Bộ suy luận Random Forest C++ thuần, mặt nạ vật lý và mẫu đối chiếu `Golden Test`. | Trình xuất tệp nhị phân `.srf` và cổng C-ABI nạp mô hình kèm quay lui về Bot quy tắc. | Khớp 100% mẫu `Golden Test` Python – C++; suy luận $< 0,2\text{ ms/nhịp}$; tự quay lui khi tệp lỗi. |

## 3.5. Kết luận chương

Chương 3 đã xác lập đầy đủ tập yêu cầu chức năng, phi chức năng, ca sử dụng của phân hệ Game, tổng hợp yêu cầu toàn vẹn dữ liệu của phân hệ Server và định nghĩa chặt chẽ các hợp đồng kết nối `Game – Server – AI` từ tái tạo trận đấu không giao diện đến lựa chọn giao thức HTTPS trên thiết bị di động. Các yêu cầu này là đầu vào trực tiếp để thiết kế kiến trúc và thuật toán hệ thống tại Chương 4.

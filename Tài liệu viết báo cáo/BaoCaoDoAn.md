# CHƯƠNG 2. CƠ SỞ LÝ THUYẾT VÀ CÔNG NGHỆ

## 2.2. Cơ sở xây dựng Server

Trong hệ thống, phần Server không tham gia mô phỏng trận đấu mà đóng vai trò thu thập, lưu trữ và cung cấp dữ liệu thao tác do phần Game sinh ra, làm đầu vào cho quá trình huấn luyện bot AI. Mục này trình bày các cơ sở lý thuyết và công nghệ làm nền tảng cho việc thiết kế phần Server.

### 2.2.1. Mô hình client - server và giao thức TCP

#### a) Mô hình client - server

Mô hình client - server là mô hình phân tán trong đó hệ thống được chia thành hai vai trò. Client là bên chủ động gửi yêu cầu. Server là bên lắng nghe, tiếp nhận, xử lý yêu cầu và trả phản hồi. Một server có thể phục vụ nhiều client cùng lúc, dữ liệu được tập trung tại một nơi nên thuận tiện cho việc quản lý và khai thác.

Trong đề tài, mỗi bản game chạy trên máy người chơi là một client. Trong và sau trận đấu, game đóng gói dữ liệu thao tác thành các gói JSON và gửi về server. Server là nơi duy nhất ghi dữ liệu vào cơ sở dữ liệu. Cách tổ chức này có ba lợi ích:

Dữ liệu từ nhiều máy được gom về một nơi, giúp phần AI có tập dữ liệu đủ lớn và đa dạng.

Game không truy cập trực tiếp vào cơ sở dữ liệu, nên thông tin đăng nhập cơ sở dữ liệu không nằm trong bản game phát hành, giảm rủi ro bảo mật.

Logic kiểm tra, chống trùng và phục hồi lỗi đặt tại server, có thể sửa đổi mà không cần cập nhật lại game.

Hình 2.1. Mô hình client - server của hệ thống

![](assets/BaoCaoDoAn/BaoCaoDoAn_image_0001.png)

#### b) Giao thức TCP

Để truyền dữ liệu giữa hai phía, hệ thống dùng giao thức TCP (Transmission Control Protocol) ở tầng giao vận. TCP có các đặc điểm phù hợp với bài toán truyền dữ liệu huấn luyện:

Bảng 2.1. Đặc điểm của TCP và ý nghĩa với hệ thống

| Đặc điểm | Ý nghĩa với hệ thống |
| --- | --- |
| Hướng kết nối | Hệ điều hành tự thực hiện bắt tay ba bước (SYN, SYN-ACK, ACK) trước khi trao đổi dữ liệu |
| Truyền tin cậy | Mỗi segment được đánh số và xác nhận; segment mất sẽ được truyền lại |
| Đảm bảo thứ tự | Dữ liệu trong một kết nối đến nơi theo đúng thứ tự gửi |
| Kiểm soát luồng và tắc nghẽn | Tránh bên gửi làm quá tải bên nhận hoặc mạng |
| Truyền theo dòng byte | Không có ranh giới bản tin sẵn có |

So với UDP, TCP chậm hơn và tốn tài nguyên hơn, nhưng UDP không bảo đảm gói tin đến nơi hoặc đúng thứ tự. Dữ liệu thao tác là dữ liệu huấn luyện, nếu thiếu hoặc sai thứ tự sẽ làm lệch kết quả học. Mặt khác, yêu cầu về độ trễ ở đây thấp vì dữ liệu không cần đồng bộ thời gian thực với trận đấu. Do đó TCP là lựa chọn phù hợp.

#### c) Ranh giới bản tin

Vì TCP là luồng byte, một lần gửi của client có thể bị tách ra hoặc gộp lại ở bên nhận. Giao thức tầng ứng dụng vì vậy phải tự xác định ranh giới của mỗi bản tin, thường bằng ký tự kết thúc dòng, tiền tố độ dài hoặc độ dài cố định. Hệ thống dùng cách tiền tố độ dài: 4 byte đầu cho biết số byte của nội dung JSON theo sau, nhờ đó server biết chính xác phải đọc bao nhiêu byte.

#### d) Socket

Socket là giao diện lập trình cho phép chương trình gửi và nhận dữ liệu qua mạng. Phía server thực hiện tuần tự: tạo socket lắng nghe ở một cổng, chấp nhận kết nối từ client, đọc dữ liệu, xử lý, trả phản hồi và đóng hoặc giữ kết nối. Trong Java, các thao tác này được cung cấp bởi ServerSocket và Socket trong gói java.net.

### 2.2.2. Xử lý đồng thời và tính tin cậy của dữ liệu

#### a) Xử lý đồng thời

Khi nhiều client cùng gửi dữ liệu, server phải xử lý song song, nếu không một client chậm sẽ chặn các client còn lại. Hai hướng phổ biến:

Mỗi kết nối một luồng: đơn giản nhưng tốn bộ nhớ và chi phí chuyển ngữ cảnh khi số kết nối lớn.

Nhóm luồng (thread pool): dùng số luồng cố định để xử lý các kết nối trong hàng đợi, giới hạn mức tiêu thụ tài nguyên. Java cung cấp ExecutorService cho mô hình này.

Ngoài ra còn có mô hình I/O không chặn (NIO, Netty) mở rộng tốt hơn nhưng phức tạp hơn và không cần thiết với quy mô của đề tài.

Xử lý đồng thời kéo theo vấn đề truy cập dữ liệu dùng chung: hai luồng cùng ghi một bản ghi sẽ gây xung đột (race condition). Có thể xử lý bằng khóa (synchronized, ReentrantLock), hàng đợi an toàn luồng hoặc dựa vào ràng buộc của cơ sở dữ liệu.

#### b) Tính tin cậy và toàn vẹn dữ liệu

Tính tin cậy gồm ba khía cạnh:

Không mất dữ liệu: gói đã được server xác nhận thì không được biến mất, kể cả khi cơ sở dữ liệu gặp sự cố. Giải pháp là lưu tạm gói vào tệp trên đĩa khi cơ sở dữ liệu lỗi và nhập lại sau.

Không trùng dữ liệu: TCP chỉ bảo đảm tin cậy trong phạm vi một kết nối. Nếu client không nhận được phản hồi (do mạng lỗi hoặc server chậm) thì sẽ gửi lại, nên cùng một gói có thể đến server nhiều lần. Hệ thống do đó hoạt động theo ngữ nghĩa phân phối "ít nhất một lần" (at-least-once). Để kết quả lưu trữ vẫn như "đúng một lần", server cần thiết kế idempotent: mỗi dữ liệu mang một khóa nhận dạng duy nhất và server bỏ qua dữ liệu đã tồn tại.

Dữ liệu đúng và đầy đủ: server kiểm tra cú pháp, các trường bắt buộc, kiểu và miền giá trị trước khi lưu.

#### c) Phục hồi khi sự cố

Khi cơ sở dữ liệu gián đoạn, server không nên làm mất hoặc từ chối dữ liệu. Hướng tiếp cận phổ biến là lưu đệm dữ liệu vào tệp bền vững rồi định kỳ thử nhập lại. Nhờ tính idempotent ở trên, việc nhập lại không gây trùng.

### 2.2.3. Java, MongoDB và môi trường triển khai

#### a) Ngôn ngữ Java

Server được xây dựng bằng Java 17 và quản lý bằng Apache Maven. Java có thư viện chuẩn mạnh về socket và đa luồng (java.net, java.util.concurrent), chạy trên máy ảo JVM ổn định trên Linux và có sẵn máy chủ HTTP (com.sun.net.httpserver) để dựng API mà không cần framework nặng.

#### b) MongoDB

MongoDB là hệ quản trị cơ sở dữ liệu NoSQL hướng tài liệu. Dữ liệu được lưu dưới dạng tài liệu BSON (dạng nhị phân của JSON) trong các collection thay vì các bảng có lược đồ cố định.

Bảng 2.2. Lý do chọn MongoDB

| Yêu cầu của hệ thống | Lý do MongoDB phù hợp |
| --- | --- |
| Dữ liệu từ game là JSON | Tài liệu BSON gần như tương ứng trực tiếp với JSON, không cần ánh xạ qua nhiều bảng |
| Cấu trúc dữ liệu có thể thay đổi khi game cập nhật | Lược đồ linh hoạt, thêm trường không cần sửa cấu trúc |
| Chống trùng theo khóa nhận dạng | Chỉ mục duy nhất (unique index) từ chối tài liệu trùng khóa |
| Nhóm AI cần lọc, phân trang dữ liệu | Hỗ trợ truy vấn, chỉ mục và công cụ quản trị trực quan MongoDB Compass |

Một lưu ý: MongoDB bảo đảm tính nguyên tử ở mức một tài liệu, còn transaction nhiều tài liệu cần chạy replica set. Vì vậy thiết kế của hệ thống dựa vào chỉ mục duy nhất và thao tác ghi idempotent thay vì transaction.

#### c) Trình điều khiển và công cụ

Server dùng MongoDB Java Driver để thao tác với cơ sở dữ liệu. Trong quá trình phát triển, nhóm dùng MongoDB Compass để xem và kiểm tra dữ liệu.

#### d) Môi trường triển khai trên VPS

VPS (Virtual Private Server) là máy chủ ảo có địa chỉ IP công khai và hoạt động liên tục, cho phép nhiều máy game ở nhiều nơi gửi dữ liệu về cùng một server.

Bảng 2.3. Cấu hình môi trường triển khai

| Thông số | Giá trị |
| --- | --- |
| Hệ điều hành | Ubuntu 24.04 |
| Tài nguyên | 2 vCPU, 2 GB RAM, ổ đĩa 27,7 GB |
| Hệ quản trị cơ sở dữ liệu | MongoDB 8.0.38 |
| Môi trường chạy | Java 17 |
| Cổng nhận log | 9000 (TCP) |

Các yếu tố cần xét khi triển khai: tường lửa chỉ mở cổng cần thiết và không mở cổng 27017 của MongoDB ra Internet; bật xác thực cho MongoDB; chạy dịch vụ nền bằng systemd để tự khởi động lại; dùng tài khoản hệ thống có quyền tối thiểu. Do RAM chỉ 2 GB nên cần giới hạn bộ nhớ cache của MongoDB và bộ nhớ heap của Java để hai tiến trình không tranh nhau tài nguyên.

# CHƯƠNG 3. PHÂN TÍCH YÊU CẦU HỆ THỐNG

## 3.2. Phân tích phần Server

### 3.2.1. Yêu cầu thu thập và quản lý log trận đấu

Bot AI học từ hành vi người chơi nên cần lượng lớn dữ liệu thao tác. Mỗi trận phát sinh ba loại gói tin JSON, đều có các trường TypeMsg, user_id, match_id.

Bảng 3.1. Các loại gói tin game gửi về server

| Gói | Thời điểm | Nội dung Data | Số lượng mỗi trận |
| --- | --- | --- | --- |
| Start | Đầu trận | Chỉ số atk, def, speed, jump của Player và Bot | 1 |
| Action | Trong trận | Mảng khoảng 10 frame; mỗi frame có Frame, Player và Bot với Action, Move | khoảng 500 |
| End | Cuối trận | score của Player và Bot | 1 |

Trong đó Action nhận giá trị Jump, Bump, Set, Spike, Serve [và None nếu có], Move nhận None, Left, Right. Một trận khoảng 5000 frame, tức khoảng 502 gói. Mẫu gói tin đầy đủ nằm ở Phụ lục B.

Bảng 3.2. Yêu cầu chức năng của Server

| Mã | Yêu cầu |
| --- | --- |
| FR-S1 | Nhận kết nối TCP (cổng 9000) từ nhiều client game đồng thời |
| FR-S2 | Đọc gói theo giao thức độ dài + nội dung, phân loại theo TypeMsg |
| FR-S3 | Kiểm tra kích thước, cú pháp JSON, trường bắt buộc, giá trị Action/Move, Frame là số nguyên dương |
| FR-S4 | Lưu thông tin trận (Start, End) và từng frame (Action) vào MongoDB |
| FR-S5 | Chấp nhận gói đến không đúng thứ tự |
| FR-S6 | Không lưu trùng khi client gửi lại gói |
| FR-S7 | Không mất gói đã nhận khi MongoDB gián đoạn và tự nhập lại sau |
| FR-S8 | Phản hồi cho client theo từng gói |
| FR-S9 | Cung cấp API chỉ đọc để nhóm AI liệt kê trận, xem chi tiết và lấy frame theo trang |
| FR-S10 | API yêu cầu xác thực bằng API key |

Bảng 3.3. Yêu cầu phi chức năng của Server

| Mã | Yêu cầu |
| --- | --- |
| NFR-S1 | Xử lý đồng thời nhiều client (cấu hình mẫu tối đa 20) |
| NFR-S2 | Giới hạn kích thước một gói để tránh cạn bộ nhớ (hiện 10 MiB) |
| NFR-S3 | Chạy liên tục trên VPS 2 GB RAM, tự khởi động lại khi lỗi |
| NFR-S4 | Bảo mật: API key, truy vấn tham số hóa, không công khai cổng cơ sở dữ liệu |
| NFR-S5 | Dung lượng lưu trữ phù hợp ổ đĩa 27,7 GB |

Ước lượng dung lượng. Một frame JSON khoảng 110 byte, một trận 5000 frame khoảng 0,55 MB dữ liệu thô, khi lưu vào MongoDB kèm chỉ mục khoảng 1–1,5 MB. Nếu dành khoảng 10 GB cho dữ liệu thì lưu được khoảng 7 000–10 000 trận. Đây là số ước tính, đối chiếu với số đo thực tế ở mục 5.2 [điền số đo thật bằng db.stats()].

### 3.2.2. Usecase sử dụng tiếp nhận, lưu trữ và phục hồi dữ liệu

Các tác nhân gồm Game client (gửi dữ liệu), Nhóm AI (đọc dữ liệu qua API) và Quản trị viên (vận hành server, xem cơ sở dữ liệu)

Hình 3.1. Biểu đồ Usecase phần Server

![](assets/BaoCaoDoAn/BaoCaoDoAn_image_0002.png)

Bảng 3.4. Đặc tả ca sử dụng UC2 – Gửi gói Action

| Mục | Nội dung |
| --- | --- |
| Tác nhân | Game client |
| Tiền điều kiện | Trận đang diễn ra; client biết địa chỉ VPS và cổng 9000 |
| Luồng chính | 1. Client gửi 4 byte độ dài rồi nội dung JSON.<br>2. Server kiểm tra độ dài và đọc đủ dữ liệu.<br>3. Server phân tích JSON, xác định TypeMsg = Action, kiểm tra từng frame.<br>4. Server ghi các frame vào MongoDB và cập nhật thông tin trận.<br>5. Server trả phản hồi OK |
| Luồng thay thế | 2a. Độ dài sai: trả ERR_SIZE.<br>3a. JSON sai, thiếu trường hoặc giá trị lạ: trả ERR_FORMAT, không lưu. 4a. Frame đã tồn tại: bỏ qua frame trùng, trả DUPLICATE nếu toàn bộ frame đều trùng (UC4).<br>4b. MongoDB lỗi: lưu gói vào hàng đợi dự phòng, trả OK_PENDING (UC5) |
| Hậu điều kiện | Mỗi frame của trận chỉ được lưu đúng một lần |

Ca sử dụng UC1 và UC3 tương tự, khác ở bước 4: Start tạo hoặc cập nhật bản ghi trận với chỉ số hai bên; End cập nhật điểm số và trạng thái kết thúc.

Bảng 3.5. Các endpoint API chỉ đọc cho nhóm AI

| Endpoint | Chức năng |
| --- | --- |
| GET /api/v1/health | Kiểm tra dịch vụ, không cần khóa |
| GET /api/v1/matches?from=&to=&status=&limit=&offset= | Liệt kê trận, lọc theo thời gian và trạng thái, phân trang |
| GET /api/v1/matches/{match_id} | Thông tin trận: chỉ số, điểm số, số frame, trạng thái |
| GET /api/v1/matches/{match_id}/frames?from_frame=&limit= | Lấy frame theo trang (một trận khoảng 5000 frame nên không trả một lần) |

Các endpoint trừ health yêu cầu header X-API-Key.

### 3.2.3. Yêu cầu toàn vẹn dữ liệu và xử lý gửi trùng

Game có thể gửi lại gói khi không nhận được phản hồi, trong khi server có thể đã lưu gói đầu tiên. Nếu không xử lý, tập dữ liệu huấn luyện bị nhân đôi và làm lệch mô hình. Vì mỗi trận có nhiều gói cùng match_id, không thể dùng match_id làm khóa chống trùng cho mọi loại gói.

Bảng 3.6. Khóa chống trùng theo loại gói

| Loại gói | Khóa chống trùng | Hành vi khi gửi lại |
| --- | --- | --- |
| Start | match_id | Ghi đè cùng nội dung, không tạo bản ghi mới |
| Action | (match_id, Frame) | Frame đã có bị bỏ qua, frame mới vẫn được lưu |
| End | match_id | Ghi đè cùng nội dung |

Các yêu cầu toàn vẹn khác:

Ràng buộc duy nhất phải đặt ở chỉ mục duy nhất của MongoDB, không chỉ kiểm tra trong mã Java, vì kiểm tra trong mã không an toàn khi xử lý đồng thời.

Gói đến không đúng thứ tự (End trước Action, Action trước Start) vẫn phải được lưu; bản ghi trận được tạo theo kiểu upsert ở mọi loại gói.

Trận không có gói End (người chơi thoát, mất mạng) phải nhận biết được để nhóm AI lọc bỏ, bằng trường trạng thái trận (started, ended, abandoned).

Chỉ lưu gói đã qua kiểm tra; match_id và user_id phải là chuỗi không rỗng, độ dài giới hạn, ký tự an toàn.

## 3.4. Yêu cầu kết nối giữa các phân hệ

### 3.4.2. Luồng dữ liệu Game - Server và Server – AI

Hình 3.2. Luồng dữ liệu Game - Server - AI

![](assets/BaoCaoDoAn/BaoCaoDoAn_image_0003.png)

Luồng ghi (Game → Server, TCP cổng 9000) và luồng đọc (AI → Server, HTTP) tách biệt về cổng và quyền. Mỗi trận gửi khoảng 502 gói (1 Start, khoảng 500 Action, 1 End). API chỉ cho phép phương thức GET, nên khi nhóm AI truy cập dữ liệu qua API thì không thể thay đổi hay xóa dữ liệu đã lưu. Nhóm AI lấy chuỗi frame của từng trận để tạo các cặp trạng thái - hành động phục vụ huấn luyện.

# CHƯƠNG 4. THIẾT KẾ VÀ XÂY DỰNG HỆ THỐNG

## 4.2. Thiết kế và xây dựng phần Server

### 4.2.1. Kiến trúc server và giao thức truyền log

Bảng 4.1. Các thành phần của Server

| Thành phần | Vai trò |
| --- | --- |
| Main | Điểm vào; khởi động tác vụ nền, API và socket server |
| SocketServer | Mở ServerSocket ở cổng 9000, giao mỗi kết nối cho thread pool cố định (maxConcurrentClients + 5 luồng, mẫu là 25) |
| ClientHandler | Đọc gói, kiểm tra, phân nhánh theo TypeMsg, trả phản hồi |
| MatchRepository | Ghi thông tin trận và frame vào MongoDB |
| SpoolWriter | Ghi gói vào tệp dự phòng khi MongoDB lỗi |
| PendingImportJob | Định kỳ phát lại các gói dự phòng vào MongoDB |
| ApiServer, ApiQueries | API đọc cho nhóm AI |
| DbConfig | Đọc cấu hình từ application.properties |

![](assets/BaoCaoDoAn/BaoCaoDoAn_image_0004.png)

Giao thức truyền log. Mỗi gói gồm 4 byte đầu là số nguyên big-endian cho biết độ dài nội dung, tiếp theo là nội dung JSON mã hóa UTF-8 đúng bằng số byte đó. Server từ chối nếu độ dài nhỏ hơn hoặc bằng 0 hoặc lớn hơn 10 MiB, sau đó xử lý và trả một dòng phản hồi.

Bảng 4.2. Mã phản hồi của Server

| Mã | Ý nghĩa |
| --- | --- |
| OK | Đã lưu |
| DUPLICATE | Gói hoặc các frame đã tồn tại, không lưu thêm |
| OK_PENDING | Đã nhận, cơ sở dữ liệu tạm lỗi, sẽ nhập sau |
| ERR_SIZE | Độ dài gói không hợp lệ |
| ERR_FORMAT | Sai cú pháp hoặc nội dung |

Hình 4.2. Biểu đồ tuần tự xử lý một gói Action

![](assets/BaoCaoDoAn/BaoCaoDoAn_image_0005.png)

Mô hình kết nối. Game gửi mỗi gói qua một kết nối riêng [xác nhận với nhóm Game], tức khoảng 502 kết nối cho mỗi trận. Bảng so sánh hai mô hình:

Bảng 4.3. So sánh mô hình kết nối

| Tiêu chí | Một kết nối cho mỗi gói | Một kết nối giữ cả trận |
| --- | --- | --- |
| Chi phí | Bắt tay ba bước mỗi gói | Chỉ bắt tay một lần |
| Thread pool | Luồng được giải phóng ngay sau mỗi gói | Một luồng bị giữ suốt trận |
| Phục hồi | Mất kết nối chỉ ảnh hưởng một gói | Phải mở lại kết nối |
| Độ phức tạp | Đơn giản | Server phải lặp đọc nhiều gói |

Với tải của đề tài (vài chục client, mỗi gói khoảng 1,2 KB), mô hình mỗi gói một kết nối đủ dùng và đơn giản hơn.

### 4.2.2. Thiết kế cơ sở dữ liệu MongoDB và mô hình tài liệu

Cơ sở dữ liệu dùng hai collection: matches lưu thông tin mỗi trận và frames lưu từng frame thao tác.

![](assets/BaoCaoDoAn/BaoCaoDoAn_image_0006.png)

Chỉ mục:

matches: match_id (duy nhất), created_at (giảm dần), status.

frames: (match_id, frame) (duy nhất), đồng thời phục vụ truy vấn theo trận và theo thứ tự frame.

Lý do tách hai collection: mỗi frame là một tài liệu nhỏ nên không chạm giới hạn 16 MB mỗi tài liệu của MongoDB dù trận dài; chống trùng theo frame được bảo đảm tự nhiên nhờ chỉ mục duy nhất; API phân trang và lọc theo hành động thuận tiện. Đổi lại, một trận tạo khoảng 5000 tài liệu nên mỗi gói Action (10 frame) phải được ghi theo lô để giữ hiệu năng.

### 4.2.3. Xử lý tiếp nhận, lưu tệp JSON và ghi MongoDB

ClientHandler xử lý mỗi kết nối theo các bước:

Đọc 4 byte độ dài, kiểm tra 0 < độ dài ≤ giới hạn.

Đọc đủ nội dung bằng vòng lặp readFully (vì TCP có thể trả dữ liệu từng phần) và giải mã UTF-8.

Phân tích JSON, kiểm tra TypeMsg, user_id, match_id và cấu trúc Data theo từng loại gói.

Gọi MatchRepository theo nhánh:

Start: tạo hoặc cập nhật bản ghi trận (upsert theo match_id) với chỉ số hai bên.

Action: chèn lô các frame (ordered = false), lỗi trùng khóa được coi là frame đã tồn tại; sau đó cập nhật thông tin trận (upsert để chịu được gói đến trước Start).

End: cập nhật điểm số, đặt trạng thái ended.

Trả phản hồi theo kết quả và đóng kết nối.

Mỗi kết nối chạy trong một luồng của thread pool, các luồng không dùng chung trạng thái cần khóa, còn tính duy nhất do MongoDB bảo đảm. Số frame của trận được tính lại khi nhận gói End để chính xác ngay cả khi có gói gửi lại [xác nhận cách cài đặt]. Thread pool hiện chỉ giới hạn số luồng chứ không từ chối kết nối vượt mức, kết nối dư xếp hàng chờ; đây là một hạn chế nêu ở mục 5.4.

### 4.2.4. Chống trùng và phục hồi khi cơ sở dữ liệu gián đoạn

Chống trùng. Lớp bảo đảm cuối cùng là chỉ mục duy nhất của MongoDB. Khi gói Action được gửi lại, các frame đã tồn tại gây lỗi trùng khóa, còn các frame mới trong cùng gói vẫn được lưu nhờ ordered = false. Kết quả: gửi một gói bao nhiêu lần, dữ liệu lưu vẫn như gửi một lần (tính idempotent).

Phục hồi khi MongoDB gián đoạn dựa trên tác vụ nền PendingImportJob:

![](assets/BaoCaoDoAn/BaoCaoDoAn_image_0007.png)

Thiết kế chỉ ghi tệp dự phòng khi MongoDB lỗi thay vì ghi tệp riêng cho mọi gói, vì mỗi trận có khoảng 502 gói nên ghi một tệp cho mỗi gói là quá tốn kém. Tệp dự phòng dùng định dạng JSON Lines (mỗi gói một dòng) để ghi nối tiếp nhanh. Tham số minAgeSeconds tránh việc tác vụ đọc phải tệp đang ghi dở.

### 4.2.5. Cài đặt, cấu hình và triển khai trên VPS

Build. Lệnh mvn clean package tạo tệp pve-log-server-jar-with-dependencies.jar (Java 17, lớp chính com.pvelogserver.Main, đóng gói bằng Maven Assembly Plugin).

Bảng 4.4. Các tham số cấu hình chính (tệp application.properties)

| Tham số | Ý nghĩa |
| --- | --- |
| server.port | Cổng TCP nhận log (9000) |
| server.maxConcurrentClients | Số client đồng thời tối đa (mẫu 20) |
| mongo.uri, mongo.database | Kết nối MongoDB [tên khóa thực tế] |
| import.retry.enabled, initialDelaySeconds, intervalSeconds, minAgeSeconds | Tác vụ phát lại dữ liệu dự phòng |
| api.keys, api.port, api.bindAddress, api.maxPageSize, api.threads | Cấu hình API (API tắt nếu không có khóa hợp lệ dài từ 16 ký tự) |
| api.tls.keystore, api.tls.keystorePassword | Bật HTTPS bằng keystore PKCS12 |

Các bước triển khai trên Ubuntu 24.04:

Cài Java 17 và MongoDB 8.0.38, bật xác thực, tạo người dùng chuyên dụng cho cơ sở dữ liệu của dự án.

Giới hạn bộ nhớ: khoảng 0,5 GB cache cho MongoDB và -Xmx512m cho Java.

Tạo tài khoản hệ thống riêng cho dịch vụ, chép tệp JAR và cấu hình vào /opt/pve-log-server.

Cài tệp pve-log-server.service với Restart=always rồi chạy systemctl enable --now.

Cấu hình tường lửa: mở cổng 9000 và cổng API, chặn cổng 27017 từ bên ngoài.

Kiểm tra bằng GET /api/v1/health và xem dữ liệu bằng MongoDB Compass.

Về bảo mật, dịch vụ chạy bằng tài khoản riêng thay vì root; mật khẩu và khóa API được đặt trong tệp cấu hình ngoài JAR với quyền truy cập hạn chế; nên bật HTTPS cho API vì HTTP truyền API key không mã hóa.

# CHƯƠNG 5. KIỂM THỬ VÀ ĐÁNH GIÁ

## 5.2. Kiểm thử phần Server

### 5.2.1. Kiểm thử tiếp nhận và tính toàn vẹn log

Môi trường kiểm thử: [ghi cấu hình máy chạy client, mạng, phiên bản server, MongoDB 8.0.38, VPS 2 vCPU/2 GB]. Client kiểm thử gửi đủ ba loại gói theo giao thức độ dài + JSON.

Bảng 5.1. Kịch bản kiểm thử tiếp nhận và toàn vẹn

| Mã | Kịch bản | Kết quả mong đợi | Kết quả thực tế |
| --- | --- | --- | --- |
| T01 | Gửi gói Start hợp lệ | OK, có 1 bản ghi trận | [điền] |
| T02 | Gửi gói Action 10 frame hợp lệ | OK, có 10 frame | [điền] |
| T03 | Gửi gói End hợp lệ | OK, trạng thái ended, có điểm số | [điền] |
| T04 | Gửi trọn một trận (Start + 500 Action + End) | Đủ 5000 frame, không thiếu hay thừa | [điền] |
| T05 | Độ dài gói bằng 0 hoặc âm | ERR_SIZE, không lưu | [điền] |
| T06 | Độ dài gói vượt giới hạn | ERR_SIZE, đóng kết nối | [điền] |
| T07 | JSON sai cú pháp | ERR_FORMAT, không lưu | [điền] |
| T08 | Thiếu match_id hoặc TypeMsg lạ | ERR_FORMAT | [điền] |
| T09 | Action hoặc Move ngoài danh sách hợp lệ | ERR_FORMAT | [điền] |
| T10 | So khớp dữ liệu trong MongoDB với JSON đã gửi | Khớp 100% | [điền] |

### 5.2.2. Kiểm thử gửi trùng, đồng thời và phục hồi dữ liệu

Bảng 5.2. Kịch bản kiểm thử gửi trùng, đồng thời, phục hồi

| Mã | Kịch bản |
| --- | --- |
| T11 | Gửi lại cùng gói Action 2 lần |
| T12 | Gửi lại gói Start và End |
| T13 | Gửi đồng thời cùng một gói từ nhiều luồng |
| T14 | Gói đến đảo thứ tự (End trước Action, Action trước Start) |
| T15 | 20 client đồng thời, mỗi client gửi một trận đầy đủ |
| T16 | Tắt MongoDB khi đang nhận, gửi một số gói rồi bật lại |
| T17 | Khởi động lại dịch vụ khi đang chạy |
| T18 | Client mô phỏng mất phản hồi rồi gửi lại |

Các số liệu đo kèm theo: tổng số gói gửi và nhận, số frame lưu, số frame trùng bị bỏ qua, thời gian xử lý trung bình mỗi gói, thời gian ghi trọn một trận, mức sử dụng RAM và CPU của VPS khi tải 20 client [điền số đo thật].

### 5.2.3. Kết quả và mức độ đáp ứng yêu cầu Server

Bảng 5.3. Đối chiếu kết quả với yêu cầu Server

| Yêu cầu | Kiểm thử liên quan | Mức đáp ứng | Ghi chú |
| --- | --- | --- | --- |
| FR-S1, FR-S2 | T01–T04 | [Đạt / Một phần / Chưa] |  |
| FR-S3 | T05–T09 |  |  |
| FR-S4, FR-S5 | T04, T10, T14 |  |  |
| FR-S6 | T11–T13, T18 |  |  |
| FR-S7 | T16, T17 |  |  |
| FR-S8 | T01–T09 |  |  |
| FR-S9, FR-S10 | Kiểm thử API: có/không có khóa, phân trang, trận không tồn tại |  |  |
| NFR-S1 | T15 |  |  |

KẾT LUẬN VÀ HƯỚNG PHÁT TRIỂN

2. Kết quả và đóng góp của phần Server

Phần Server xây dựng hệ thống tiếp nhận và quản lý dữ liệu thao tác giữa phần Game và phần AI. Server nhận ba loại gói JSON (Start, Action, End) qua TCP theo giao thức độ dài + nội dung, kiểm tra tính hợp lệ rồi lưu vào MongoDB triển khai trên VPS Ubuntu 24.04. Thiết kế dùng chỉ mục duy nhất (match_id, frame) để xử lý gói gửi lại, cơ chế lưu dự phòng và phát lại để không mất dữ liệu khi cơ sở dữ liệu gián đoạn, cùng API chỉ đọc có xác thực để nhóm AI lấy dữ liệu theo trang. [Thêm 1–2 câu số liệu thật từ mục 5.2: số trận đã thu thập, tỷ lệ thành công khi 20 client đồng thời, kết quả kiểm thử phục hồi.]

Hạn chế: cổng nhận log chưa có xác thực và mã hóa TLS; thread pool không từ chối kết nối vượt mức; hệ thống chạy trên một VPS và một nút MongoDB nên chưa có sao chép dữ liệu; chưa có bộ kiểm thử tự động [điều chỉnh theo trạng thái cuối cùng].

Hướng phát triển: bổ sung TLS và xác thực cho cổng nhận log, sao lưu định kỳ hoặc dùng replica set, giới hạn tốc độ theo client, thêm API thống kê chất lượng dữ liệu cho nhóm AI.

PHỤ LỤC B. GIAO THỨC, DỮ LIỆU VÀ TRIỂN KHAI PHẦN SERVER

B.1. Cấu trúc gói tin JSON

![](assets/BaoCaoDoAn/BaoCaoDoAn_image_0008.png)

![](assets/BaoCaoDoAn/BaoCaoDoAn_image_0009.png)

![](assets/BaoCaoDoAn/BaoCaoDoAn_image_0010.png)

B.2. Giao thức. 4 byte độ dài (big-endian) rồi nội dung JSON UTF-8; giới hạn 10 MiB; mã phản hồi xem Bảng 4.2.

B.3. Khởi tạo chỉ mục MongoDB (mongosh)

![](assets/BaoCaoDoAn/BaoCaoDoAn_image_0011.png)

B.4. Tệp dịch vụ systemd

![](assets/BaoCaoDoAn/BaoCaoDoAn_image_0012.png)

B.5. Tệp cấu hình mẫu (che mật khẩu và khóa)

![](assets/BaoCaoDoAn/BaoCaoDoAn_image_0013.png)

B.6. Ví dụ gọi API

curl http://<địa_chỉ_server>:<cổng_API>/api/v1/health

curl -H "X-API-Key: ********" "http://<địa_chỉ_server>:<cổng_API>/api/v1/matches?limit=20"

curl -H "X-API-Key: ********" "http://<địa_chỉ_server>:<cổng_API>/api/v1/matches/0987654321/frames?from_frame=1&limit=500"

B.7. Lệnh kiểm tra sau triển khai: systemctl status pve-log-server, ss -lntp | grep 9000, ufw status, journalctl -u pve-log-server -n 50.

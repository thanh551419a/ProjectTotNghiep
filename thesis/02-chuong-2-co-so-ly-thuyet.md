# CHƯƠNG 2. CƠ SỞ LÝ THUYẾT VÀ CÔNG NGHỆ

Chương 2 trình bày các cơ sở lý thuyết và mô hình toán học làm nền tảng cho các quyết định thiết kế của hệ thống, bao gồm: kiến trúc Thực thể – Thành phần – Hệ thống (ECS) và tính tất định của mô phỏng bước thời gian cố định; mô hình hình học quỹ đạo parabol giải tích và phát hiện va chạm hộp biên hai chiều; cơ chế giao tiếp mã gốc qua giao diện nhị phân C (C-ABI); cùng nền tảng truyền thông mạng và cơ sở dữ liệu hướng tài liệu của phân hệ Server.

## 2.1. Cơ sở xây dựng Game

### 2.1.1. Kiến trúc ECS và mô phỏng gameplay

Trong mô hình lập trình trò chơi hướng đối tượng kế thừa truyền thống, dữ liệu trạng thái (tọa độ, vận tốc, hộp va chạm) và phương thức xử lý thường gắn chung trong từng đối tượng thực thể. Khi các thực thể tương tác chéo phức tạp trong mỗi khung hình, cách tổ chức này gây phân mảnh bộ nhớ động, tạo thứ tự cập nhật phụ thuộc ngầm giữa các đối tượng và làm phức tạp hóa việc tuần tự hóa toàn bộ trạng thái thế giới để chạy mô phỏng không giao diện [3].

Kiến trúc Thực thể – Thành phần – Hệ thống (*Entity–Component–System*, ECS) khắc phục hạn chế trên bằng nguyên lý thiết kế hướng dữ liệu gồm ba phần tử tách biệt: **Thực thể (Entity)** chỉ là mã định danh số nguyên không âm $e \in \mathbb{N}$; **Thành phần (Component)** là các bản ghi dữ liệu thuần biểu diễn từng lát cắt thuộc tính vật lý hoặc trạng thái luật đấu; và **Hệ thống (System)** là các hàm biến đổi không giữ trạng thái riêng, thực thi theo một thứ tự cố định trên tập thành phần liên quan. Để đạt đồng thời chi phí truy cập ngẫu nhiên theo định danh thực thể $O(1)$ và tốc độ duyệt tuần tự liền mạch trên bộ nhớ đệm CPU, mỗi kho thành phần được tổ chức theo cấu trúc **tập thưa (*Sparse-Set*)** [3] gồm mảng ánh xạ thưa `sparse[e]` trỏ sang vị trí phần tử trong hai mảng đặc liên tiếp `denseEntities` và `denseComponents`; thao tác xóa một thực thể chỉ cần hoán đổi phần tử cuối mảng đặc vào vị trí vừa xóa (*swap-back*) trong thời gian $O(1)$.

Để bảo đảm **tính tất định (*determinism*)** của mô phỏng, kiến trúc ECS được kết hợp với nguyên lý **tách biệt Ý định (*Intent*) khỏi Trạng thái bền vững (*State*)** và **vòng lặp bước thời gian cố định** $\Delta t = 1/60\text{ s}$. Gọi $S_t$ là tập toàn bộ các kho thành phần trạng thái tại nhịp $t$ và $I_t$ là tập ý định điều khiển thu nhận từ người chơi và đối thủ tự động ở đầu nhịp $t$ (với $I_t$ bị xóa sạch sau mỗi nhịp), quá trình chuyển trạng thái của thế giới mô phỏng là một hàm thuần tất định:

$$S_{t+1} = \mathcal{F}(S_t, I_t, \Delta t) \tag{2.1}$$

Theo quan hệ (2.1), khi cố định trạng thái khởi tạo $S_0$ và đưa vào cùng một chuỗi ý định $\{I_0, I_1, \dots, I_{N-1}\}$, hệ thống luôn sinh ra cùng một quỹ đạo trạng thái $\{S_1, S_2, \dots, S_N\}$ bất kể chạy kèm giao diện đồ họa trên điện thoại hay chạy ở chế độ không đầu tốc độ cao trên máy tính huấn luyện AI.

### 2.1.2. Quỹ đạo, va chạm và luật bóng chuyền

Trong mô phỏng bóng chuyền hai chiều trên mặt phẳng $(x, y)$ (gốc tọa độ đặt ở góc dưới bên trái, trục $+x$ hướng sang phải, trục $+y$ hướng lên trên, mặt sàn nằm ngang tại $y = y_{\min}$), phương pháp tích phân vận tốc – gia tốc rời rạc Euler dễ tích lũy sai số dấu phẩy động theo thời gian và đòi hỏi phải lặp thử nhiều bước tương lai mới ước lượng được vị trí bóng rơi. Thay vào đó, đường bay tự do của quả bóng được mô hình hóa trực tiếp bằng **hàm parabol giải tích theo hoành độ** kết hợp bước tiến ngang tuyến tính mỗi nhịp:

$$y(x) = a(x + b)^2 + c, \qquad x_{t+1} = x_t + v_x \quad (a < 0) \tag{2.2}$$

trong đó $a < 0$ biểu diễn độ cong mở xuống của cung bóng, $(-b, c)$ là tọa độ đỉnh cực đại và $v_x$ là vận tốc ngang tính theo đơn vị mô phỏng trên mỗi nhịp ($\operatorname{sgn}(v_x) = +1$ khi bay sang phải, $-1$ khi bay sang trái). Khi một cú chạm bóng hợp lệ tại tọa độ $(x_0, y_0)$ xác lập bộ tham số độ cong $a < 0$ và tung độ đỉnh $c \ge y_0$, tham số dịch trục $b$ được giải trực tiếp từ điều kiện đường cong đi qua $(x_0, y_0)$:

$$b = -x_0 \pm \sqrt{\frac{y_0 - c}{a}} \tag{2.3}$$

trong đó dấu của căn thức được chọn theo pha bay lên đến đỉnh hay chúi thẳng xuống từ điểm đánh. Đặc biệt, nghiệm giao cắt giữa nhánh đi xuống của parabol (2.2) với mặt phẳng sàn $y = y_{\min}$ ($y_{\min} \le c$) cho công thức đóng tính tức thời hoành độ điểm rơi dự kiến $x_{\text{land}}$ trong thời gian $O(1)$:

$$x_{\text{land}} = -b + \operatorname{sgn}(v_x)\sqrt{\frac{y_{\min} - c}{a}} \tag{2.4}$$

Về phát hiện va chạm hình học, mỗi đối tượng được bao bởi một hộp giới hạn song song trục tọa độ (**AABB**) xác định bởi góc dưới bên trái $(x, y)$ và kích thước $(w, h)$. Hai hộp biên $A(x_A, y_A, w_A, h_A)$ và $B(x_B, y_B, w_B, h_B)$ giao nhau khi và chỉ khi các khoảng chiếu của chúng chồng lấp đồng thời trên cả hai trục:

$$(x_A < x_B + w_B) \;\land\; (x_A + w_A > x_B) \;\land\; (y_A < y_B + h_B) \;\land\; (y_A + h_A > y_B) \tag{2.5}$$

Tuy nhiên, khi vận tốc ngang $|v_x|$ của một cú đập mạnh lớn hơn tổng bề rộng của vật cản mảnh như tấm lưới giữa sân và đường kính quả bóng ($|v_x| > w_{\text{net}} + w_{\text{ball}}$), phép kiểm tra tĩnh (2.5) tại hai thời điểm rời rạc $t$ và $t+1$ sẽ bỏ sót va chạm do hiện tượng **xuyên hầm (*tunneling*)**. Vì vậy, mô phỏng thời gian thực cần kết hợp kiểm tra giao cắt của **đoạn quét ngang liên tục** $[x_t, x_{t+1}]$ với dải hoành độ mở rộng của vật cản, đồng thời phân tách phản xạ mặt đỉnh và mặt bên dựa trên độ xuyên lấp cực tiểu trên hai trục tọa độ.

### 2.1.3. Axmol, Unity và kết nối với lõi C++

Trong hệ sinh thái công nghệ của phân hệ Game, **Unity 6 (Universal Render Pipeline)** đóng vai trò tầng trình diễn và biên dịch đa nền tảng sang Windows (`x86_64`) cùng Android (`arm64-v8a` qua bộ biên dịch **IL2CPP**), trong khi **Axmol Engine** chỉ được dùng làm khung kiểm thử trực quan nhẹ ở giai đoạn dựng nguyên mẫu C++ ban đầu; bản thân thư viện lõi mô phỏng không phụ thuộc vào cả hai công cụ này.

Do trình biên dịch C++ áp dụng cơ chế mã hóa tên hàm (*name mangling*) và bố trí đối tượng khác biệt giữa các nền tảng, mã quản lý C# trong Unity không thể gọi trực tiếp lớp C++ mà không phát sinh chi phí chuyển đổi dữ liệu lớn. Cơ chế **giao diện nhị phân chuẩn C (C-ABI)** kết hợp dịch vụ gọi hàm nền tảng (**P/Invoke**) [4] giải quyết biên giao tiếp này bằng hai nguyên tắc: xuất các điểm vào dưới quy ước liên kết `extern "C"` và đóng gói toàn bộ dữ liệu trao đổi trong các cấu trúc giá trị phẳng (*blittable structs*) có bước căn chỉnh byte cố định, cho phép sao chép nguyên khối dữ liệu qua ranh giới ngôn ngữ mà không cấp phát bộ nhớ trên vùng thu gom rác (GC).

## 2.2. Cơ sở xây dựng Server

### 2.2.1. Mô hình client - server và giao thức TCP

Phân hệ thu thập dữ liệu vận hành theo mô hình khách – chủ, trong đó ứng dụng trò chơi gửi nhật ký thao tác lên dịch vụ máy chủ trung gian thay vì kết nối trực tiếp vào cơ sở dữ liệu nhằm bảo vệ khóa truy cập và kiểm duyệt tập trung tính hợp lệ của dữ liệu đầu vào. Ở tầng giao vận, **TCP** đảm bảo truyền dòng byte tin cậy, đúng thứ tự và tự động phát lại gói mất [5], phù hợp với bản chất nhật ký chuỗi khung hình. Khi xây dựng giao thức trực tiếp trên socket TCP thô (*Raw TCP*), ứng dụng phải tự đóng khung ranh giới bản tin (như gắn tiền tố độ dài 4 byte trước chuỗi JSON). Ngược lại, giao thức **HTTPS** chạy trên cổng chuẩn 443 bổ sung lớp định khung HTTP tiêu chuẩn, tái sử dụng kết nối (*Keep-Alive*) và mã hóa toàn trình qua **TLS** [6], đáp ứng thuận lợi các chính sách an ninh mạng trên hệ điều hành di động.

### 2.2.2. Xử lý đồng thời và tính tin cậy của dữ liệu

Để tiếp nhận đồng thời các lô nhật ký gửi về từ nhiều trận đấu trong ngưỡng tài nguyên hữu hạn của máy chủ, mô hình **nhóm luồng cố định (*Fixed Thread Pool*)** giới hạn số luồng thực thi song song và xếp hàng yêu cầu ổn định. Trước đặc thù mạng di động dễ mất gói xác nhận (ACK) dẫn tới hành vi gửi lặp bản tin cũ, tính tin cậy của kho dữ liệu huấn luyện dựa trên ba cơ chế: **xử lý lũy đẳng (*idempotency*)** gắn với khóa tự nhiên duy nhất để loại bỏ bản ghi trùng; **kiểm tra toàn vẹn lược đồ** trước khi lưu; và **ghi đệm dự phòng xuống đĩa (*disk spooling*)** kèm tiến trình phát lại nền khi hệ quản trị cơ sở dữ liệu tạm thời gián đoạn.

### 2.2.3. Java, MySQL và môi trường triển khai

*(Ghi chú đối chiếu đề cương: Tiêu đề mục giữ theo khung đề cương nhóm; trong thiết kế thực tế của nhánh Server, hệ quản trị hướng tài liệu **MongoDB 8.0** được sử dụng thay cho MySQL để lưu trực tiếp cấu trúc bản tin JSON).*

Nền tảng **Java 17** kết hợp cơ sở dữ liệu tài liệu **MongoDB** lưu trữ dữ liệu dưới dạng BSON [7], hỗ trợ cập nhật kết hợp tạo mới nguyên tử (*atomic upsert*) và **chỉ mục duy nhất ghép nhiều trường (*compound unique index*)** đi kèm chế độ chèn lô không thứ tự (`ordered = false`). Nhờ đó, động cơ lưu trữ tự động từ chối các khung hình gửi trùng mà vẫn ghi nhận trọn vẹn các khung hình mới trong cùng một lô dữ liệu trên môi trường máy chủ ảo (**VPS** Linux).

## 2.3. Cơ sở xây dựng AI

### 2.3.1. Học bắt chước và biểu diễn trạng thái - hành động

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

### 2.3.2. Random Forest và các mô hình đối chứng

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

### 2.3.3. DAgger và học từ chuyên gia quy tắc

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

### 2.3.4. Đánh giá mô hình và chính sách điều khiển

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

## 2.4. Kết luận chương

Chương 2 đã xác lập nền tảng lý thuyết cốt lõi cho hệ thống: mô hình chuyển trạng thái tất định trên kiến trúc ECS tập thưa, hệ phương trình quỹ đạo parabol giải tích và xét va chạm hộp biên quét liên tục, nguyên lý liên kết nhị phân C-ABI không cấp phát động cùng cơ chế truyền thông – lưu trữ lũy đẳng. Các cơ sở này được vận dụng trực tiếp để phân tích yêu cầu ở Chương 3 và thiết kế thuật toán hệ thống ở Chương 4.

# CHƯƠNG 2. CƠ SỞ LÝ THUYẾT VÀ CÔNG NGHỆ

Chương 2 trình bày các cơ sở lý thuyết, mô hình toán học và nền tảng công nghệ làm căn cứ cho các quyết định thiết kế của hệ thống, bao gồm: kiến trúc Thực thể – Thành phần – Hệ thống (ECS) cho mô phỏng nhịp cố định, mô hình quỹ đạo bóng parabol giải tích và xét va chạm hộp biên AABB trong không gian hai chiều, cơ chế liên kết thư viện gốc C++20 với Unity 6, cùng nền tảng truyền thông mạng và cơ sở dữ liệu tài liệu của phân hệ Server.

## 2.1. Cơ sở xây dựng Game

### 2.1.1. Kiến trúc ECS và mô phỏng gameplay

Trong phát triển trò chơi theo hướng đối tượng kế thừa truyền thống, dữ liệu trạng thái và phương thức xử lý thường nằm chung trong một lớp đối tượng (ví dụ lớp nhân vật vừa giữ tọa độ, hộp va chạm, vừa tự đọc phím bấm và xét chạm bóng). Khi số lượng cơ chế tương tác tăng lên, mô hình này dễ tạo ra sự phụ thuộc chéo giữa các đối tượng và làm phân mảnh vùng nhớ động, gây bất lợi cho việc tuần tự hóa trạng thái trận đấu hoặc chạy mô phỏng hàng loạt không giao diện [3].

Kiến trúc Thực thể – Thành phần – Hệ thống (*Entity–Component–System*, viết tắt là ECS) giải quyết vấn đề trên bằng cách tách bạch ba khái niệm:
- **Thực thể (Entity):** Chỉ là một mã định danh số nguyên gọn nhẹ, không tự mang dữ liệu hay hành vi.
- **Thành phần (Component):** Các cấu trúc dữ liệu phẳng chỉ biểu diễn một thuộc tính trạng thái cụ thể như vị trí, kích thước hộp va chạm, tham số quỹ đạo bóng hay thể lực.
- **Hệ thống (System):** Các bước xử lý không giữ trạng thái riêng, đọc một tập thành phần đầu vào theo thứ tự xác định trong mỗi nhịp và cập nhật tập thành phần đầu ra.

Để đạt đồng thời tốc độ tra cứu theo mã thực thể trong thời gian hằng số $O(1)$ và khả năng duyệt tuần tự liên tục trên bộ nhớ đệm CPU, kho thành phần có thể được tổ chức theo cấu trúc **tập thưa (Sparse-Set)** [3]: một mảng chỉ mục thưa ánh xạ mã thực thể sang vị trí trong mảng dữ liệu đặc nằm liền kề nhau, cho phép thêm hoặc xóa thành phần bằng thao tác hoán đổi phần tử cuối mà không để lại khoảng trống bộ nhớ.

Trên nền ECS, đồ án kết hợp thêm hai nguyên lý điều hành mô phỏng: **tách biệt Ý định và Trạng thái** (các bộ thu nhận đầu vào từ người chơi hoặc Bot chỉ ghi yêu cầu hành động vào kho ý định tạm thời của nhịp hiện tại, chỉ khi vượt qua các bước kiểm tra luật và điều kiện vật lý thì trạng thái chính thức mới được cập nhật) và **vòng lặp nhịp thời gian cố định** $\Delta t = 1/60\text{ s}$ (60 Hz). Nhờ đó, diễn biến vật lý tại nhịp $t + 1$ chỉ phụ thuộc vào trạng thái tại nhịp $t$ cùng đầu vào của nhịp đó, hoàn toàn độc lập với tốc độ dựng hình hiển thị của thiết bị.

### 2.1.2. Quỹ đạo, va chạm và luật bóng chuyền

Thay vì tích phân vận tốc – gia tốc từng bước Euler vốn tích lũy sai số dấu phẩy động và buộc phải mô phỏng thử nhiều khung hình mới ước lượng được điểm rơi, đường bay của bóng trong mặt phẳng sân hai chiều $(x, y)$ (trục $+x$ hướng sang phải, trục $+y$ hướng lên trên, mặt sàn đặt tại $y = y_{\min}$) được mô hình hóa bằng **phương trình parabol giải tích theo hoành độ**:

$$y(x) = a(x + b)^2 + c, \qquad x_{t+1} = x_t + v_x \quad (a < 0) \tag{2.1}$$

trong đó $a < 0$ quyết định độ mở của cung bóng, $(-b, c)$ là tọa độ đỉnh parabol và $v_x$ là bước dịch chuyển ngang mỗi nhịp (mang dấu dương khi bay sang phải và dấu âm khi bay sang trái). Khi một cú đánh hợp lệ khởi tạo quỹ đạo mới từ điểm chạm $(x_0, y_0)$ với độ cao đỉnh $c \ge y_0$ và độ mở $a < 0$, tham số dịch trục $b$ được xác định trực tiếp để nhánh đi lên hoặc đi xuống của parabol đi qua đúng điểm chạm:

$$b = -x_0 \pm \sqrt{\frac{y_0 - c}{a}} \tag{2.2}$$

Từ phương trình (2.1), hoành độ điểm bóng chạm mặt sàn $y = y_{\min}$ được giải dưới dạng công thức đóng theo chiều bay $v_x$:

$$x_{\text{land}} = -b + \operatorname{sgn}(v_x)\sqrt{\frac{y_{\min} - c}{a}} \tag{2.3}$$

Công thức (2.3) cho phép cả cơ chế hỗ trợ di chuyển đón bóng lẫn bộ điều khiển đối thủ tự động xác định tức thời điểm rơi dự kiến trên sân ngay tại thời điểm bóng rời tay mà không tốn vòng lặp mô phỏng dự báo.

Về xử lý va chạm hình học, nhân vật, bóng và lưới được biểu diễn bằng các hộp giới hạn song song trục tọa độ (**AABB**). Hai hộp biên $A(x_A, y_A, w_A, h_A)$ và $B(x_B, y_B, w_B, h_B)$ giao nhau khi hình chiếu của chúng chồng lấp đồng thời trên cả hai trục:

$$x_A < x_B + w_B \;\land\; x_A + w_A > x_B \;\land\; y_A < y_B + h_B \;\land\; y_A + h_A > y_B \tag{2.4}$$

Riêng với thực thể lưới có bề dày ngang rất mảnh so với bước dịch chuyển của một cú đập mạnh trong một nhịp, phép kiểm tra AABB rời rạc tại từng thời điểm dễ gặp hiện tượng bóng **xuyên qua vật cản (tunneling)** hoặc kẹt tại mép trên của lưới. Do đó, bài toán va chạm lưới cần kết hợp xét đoạn quét ngang liên tục giữa hai nhịp liên tiếp với phân loại mặt va chạm theo độ chồng lấp nhỏ nhất (phân biệt phản xạ nảy qua băng trên của lưới với phản xạ dội ngược ở thân lưới). Kết hợp với mô hình hình học này là bộ quy tắc bóng chuyền đối kháng hai chiều: mỗi phần sân giới hạn bởi tâm lưới $x_{\text{net}}$ và vạch biên cuối sân 9 m, mỗi bên được chạm bóng tối đa 3 lần trước khi đưa bóng sang sân đối phương, và điểm số kèm quyền giao bóng được quyết định ngay khi bóng chạm sàn hoặc vi phạm số chạm tối đa.

### 2.1.3. Axmol, Unity và kết nối với lõi C++

Hai công cụ phần mềm đóng vai trò bổ trợ cho thư viện lõi C++20 trong vòng đời dự án gồm:
- **Axmol Engine:** Khung ứng dụng C++20 đa nền tảng gọn nhẹ phát triển từ kiến trúc Cocos2d-x, được sử dụng ở giai đoạn thử nghiệm nguyên mẫu ban đầu và làm môi trường trực quan hóa hộp va chạm, xuất dữ liệu trên nhánh nghiên cứu AI. Bản thân thư viện mô phỏng khi đóng gói chính thức sử dụng các kiểu toán học nội bộ độc lập, không mang bất kỳ phụ thuộc nào vào Axmol.
- **Unity 6 (Universal Render Pipeline — URP):** Đảm nhiệm toàn bộ tầng trình diễn của sản phẩm phát hành, bao gồm quản lý hoạt ảnh nhân vật, hệ thống máy quay ảo Cinemachine, giao diện người dùng đa độ phân giải, âm thanh đa kênh và biên dịch đa nền tảng sang Windows (`x86_64`) cùng Android (`arm64-v8a`) thông qua công nghệ biên dịch mã trung gian sang C++ gốc (**IL2CPP**).

Để liên kết môi trường quản lý bộ nhớ C# của Unity với thư viện C++20 gốc ở tần số 60 lần mỗi giây mà không phát sinh cấp phát bộ nhớ thu gom rác (GC), hệ thống sử dụng cơ chế **P/Invoke** qua **giao diện nhị phân chuẩn ngôn ngữ C (C-ABI)** [4]. Các hàm giao tiếp được xuất theo quy ước liên kết C để tránh biến đổi tên hàm theo trình biên dịch, đồng thời dữ liệu trao đổi được đóng gói trong các cấu trúc phẳng có căn chỉnh bộ nhớ đồng nhất giữa C++ và C#, cho phép sao chép nguyên khối bản chụp trạng thái qua biên ngôn ngữ với chi phí cố định.

## 2.2. Cơ sở xây dựng Server

### 2.2.1. Mô hình client - server và giao thức TCP

Trong mô hình khách – chủ (Client – Server) phục vụ thu thập dữ liệu hành vi, mỗi ứng dụng trò chơi đóng vai trò máy khách chủ động gửi nhật ký thao tác trận đấu, còn dịch vụ tập trung trên máy chủ đảm nhiệm kiểm tra tính hợp lệ, lưu trữ vào cơ sở dữ liệu và cấp dữ liệu cho hệ thống huấn luyện AI. Lớp dịch vụ trung gian này giúp bảo vệ thông tin xác thực của cơ sở dữ liệu khỏi gói cài đặt công khai và cho phép kiểm soát tập trung chất lượng dữ liệu đầu vào.

Ở tầng giao vận, **TCP** cung cấp kênh truyền hướng kết nối đảm bảo thứ tự byte và tự động truyền lại khi mất gói [5], phù hợp với dữ liệu nhật ký trận đấu vốn cần tính toàn vẹn chuỗi khung hình hơn là độ trễ thời gian thực từng mili-giây. Do TCP truyền dòng byte liên tục không tự tách ranh giới bản tin, một giao thức chạy trực tiếp trên socket TCP thô (Raw TCP) phải tự định nghĩa quy tắc đóng khung, chẳng hạn đặt tiền tố độ dài 4 byte trước phần thân JSON. Ngược lại, khi truyền qua **HTTPS** trên nền TCP cổng chuẩn 443, tầng HTTP tự động quản lý độ dài bản tin, tái sử dụng kết nối (*Keep-Alive*) và tầng TLS mã hóa toàn bộ dữ liệu truyền cũng như xác thực danh tính máy chủ [6], giúp tương thích thuận lợi với chính sách mạng trên thiết bị di động hiện đại.

### 2.2.2. Xử lý đồng thời và tính tin cậy của dữ liệu

Khi nhiều người chơi kết thúc pha bóng và gửi nhật ký về máy chủ cùng thời điểm, dịch vụ tiếp nhận sử dụng mô hình **nhóm luồng kích thước cố định (Fixed Thread Pool)** để giới hạn số luồng xử lý song song trong ngưỡng bộ nhớ của máy chủ và xếp hàng an toàn các yêu cầu đến đồng thời.

Trong môi trường mạng di động dễ đứt quãng khi chuyển vùng sóng, việc mất bản tin xác nhận (ACK) khiến máy khách gửi lặp lại gói dữ liệu cũ là tình huống phổ biến. Để đạt độ tin cậy dữ liệu phục vụ học máy, dịch vụ máy chủ dựa trên ba nguyên tắc: (1) **xử lý lũy đẳng (idempotency)** thông qua khóa định danh duy nhất ở tầng lưu trữ sao cho một khung hình gửi nhiều lần vẫn chỉ được ghi nhận đúng một lần; (2) **kiểm tra toàn vẹn đầu vào** về kích thước gói, cú pháp JSON và miền giá trị hợp lệ trước khi ghi; và (3) **ghi đệm dự phòng ra đĩa (disk spooling)** dưới dạng tệp dòng JSON nối tiếp kèm tác vụ nền nhập lại định kỳ khi hệ quản trị cơ sở dữ liệu tạm thời gián đoạn.

### 2.2.3. Java, MySQL và môi trường triển khai

*(Ghi chú thuật ngữ theo thiết kế thực tế: Tiêu đề mục giữ theo khung đề cương chung của nhóm; trong triển khai thực tế của nhánh Server, hệ quản trị cơ sở dữ liệu được lựa chọn là cơ sở dữ liệu hướng tài liệu **MongoDB 8.0** thay cho hệ quản trị quan hệ MySQL nhằm tương thích trực tiếp với cấu trúc bản tin nhật ký JSON).*

Phân hệ Server sử dụng nền tảng **Java 17** với các thư viện mạng, quản lý đa luồng và máy chủ HTTP tiêu chuẩn gọn nhẹ, giúp kiểm soát tốt mức tiêu thụ bộ nhớ khi vận hành dài hạn. Ở tầng lưu trữ, **MongoDB** lưu dữ liệu dưới dạng tài liệu nhị phân BSON trong các tập hợp (*collections*) [7], hỗ trợ thao tác cập nhật kết hợp tạo mới nguyên tử (*atomic upsert*) và **chỉ mục duy nhất ghép nhiều trường (*compound unique index*)** cùng chế độ chèn lô không thứ tự (`ordered = false`). Các đặc tính này cho phép loại bỏ tự động các khung hình trùng lặp ngay ở cấp động cơ lưu trữ mà không làm gián đoạn các khung hình hợp lệ còn lại trong cùng lô. Khi triển khai chung tiến trình Java và MongoDB trên một máy chủ ảo (**VPS** Linux dung lượng RAM giới hạn), việc đặt trần bộ nhớ cho từng tiến trình, khóa cổng cơ sở dữ liệu nội bộ bằng tường lửa và giám sát tự khởi động lại qua `systemd` giúp duy trì tính sẵn sàng ổn định của dịch vụ.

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

Chương 2 đã hệ thống hóa cơ sở lý thuyết và công nghệ nền tảng cho toàn bộ đề tài: kiến trúc ECS tập thưa kết hợp nhịp thời gian cố định 60 Hz đảm bảo tính tất định của mô phỏng; mô hình parabol giải tích và xét va chạm AABB quét ngang giải quyết gọn bài toán dự đoán điểm rơi và va chạm lưới mỏng; giao diện C-ABI kết nối hiệu quả lõi C++20 với tầng trình diễn Unity 6; cùng cơ chế truyền thông tin cậy và lưu trữ lũy đẳng trên MongoDB cho phân hệ Server. Đây là cơ sở trực tiếp để phân tích yêu cầu và hợp đồng tích hợp hệ thống ở Chương 3.

# CHƯƠNG 2. CƠ SỞ LÝ THUYẾT VÀ CÔNG NGHỆ

Chương 2 trình bày các cơ sở lý thuyết, mô hình toán học và nền tảng công nghệ được sử dụng trực tiếp trong quá trình xây dựng hệ thống: Kiến trúc Thực thể – Thành phần – Hệ thống (ECS) dựa trên tập thưa cho mô phỏng nhịp cố định, mô hình động học parabol giải tích và xét va chạm hộp biên AABB trong không gian hai chiều, cơ chế liên kết thư viện gốc C++20 với môi trường quản lý bộ nhớ C# của Unity 6 qua `C-ABI`, cùng cơ sở truyền thông mạng TCP/HTTPS và cơ sở dữ liệu tài liệu MongoDB của phân hệ Server.

## 2.1. Cơ sở xây dựng Game

### 2.1.1. Kiến trúc ECS và mô phỏng gameplay

Trong kỹ nghệ phần mềm trò chơi, mô hình hướng đối tượng phân cấp kế thừa truyền thống thường gộp chung dữ liệu trạng thái và phương thức xử lý vào cùng một lớp thực thể (chẳng hạn lớp `Character` vừa giữ tọa độ, hộp va chạm, trạng thái nhảy, vừa tự đọc phím bấm và xét va chạm bóng). Khi số lượng cơ chế tương tác tăng lên, mô hình này dễ dẫn tới sự phụ thuộc chéo giữa các đối tượng và phân tán dữ liệu trên vùng nhớ động (*heap fragmentation*), gây bất lợi cho việc tuần tự hóa trạng thái hoặc chạy mô phỏng hàng loạt không giao diện `[3]`.

Kiến trúc Thực thể – Thành phần – Hệ thống (*Entity–Component–System*, viết tắt là ECS) khắc phục hạn chế trên bằng cách tách rời ba khái niệm:
- **Thực thể (`Entity`):** Chỉ là một định danh số nguyên không âm (`uint32_t`), không chứa dữ liệu hay phương thức xử lý.
- **Thành phần (`Component`):** Các cấu trúc dữ liệu thuần túy (*Plain Old Data*, viết tắt là POD) chỉ biểu diễn một khía cạnh trạng thái cụ thể như vị trí (`PositionComponent`), kích thước hộp va chạm (`SizeComponent`), tham số quỹ đạo bóng (`BallTrajectoryComponent`) hoặc trạng thái hành động (`CharacterActionState`).
- **Hệ thống (`System`):** Các đơn vị xử lý không lưu trạng thái nghiệp vụ riêng, đọc một tập thành phần đầu vào theo thứ tự cố định trong mỗi nhịp và ghi kết quả sang tập thành phần đầu ra.

Để đạt đồng thời thời gian tra cứu theo mã thực thể $O(1)$ và khả năng duyệt tuần tự liên tục trong bộ nhớ đệm CPU (*cache locality*), kho thành phần trong đồ án sử dụng cấu trúc **tập thưa (`Sparse-Set`)** `[3]`. Một hồ chứa `ComponentPool<T>` duy trì hai cấu trúc song song: mảng thưa `sparse` ánh xạ mã thực thể $e$ sang chỉ số trong mảng đặc (`sparse[e] = idx`, hoặc `INVALID_INDEX = 0xFFFFFFFF` nếu thực thể không mang thành phần đó), cùng cặp mảng đặc liên tiếp `denseEntities` và `denseComponents` chỉ lưu những phần tử đang tồn tại. Phép xóa một thực thể $e$ khỏi hồ chứa thực hiện hoán đổi phần tử cuối mảng đặc vào vị trí cần xóa (*swap-back*) trong thời gian hằng số $O(1)$ mà không để lại lỗ trống trong vùng dữ liệu đặc.

Bên cạnh các thành phần bền vững tồn tại xuyên suốt trận đấu, đồ án áp dụng thêm mẫu thiết kế **Tách biệt Ý định và Trạng thái (`Intent – State Separation`)**: các hệ thống thu nhận đầu vào từ người chơi hoặc Bot không sửa trực tiếp tọa độ hay quỹ đạo bóng mà chỉ ghi các thành phần ý định ngắn hạn (`CharacterIntent`, `VelocityIntent`) vào một kho tạm `IntentStorage` được xóa sạch ở đầu mỗi nhịp. Chỉ sau khi các hệ thống kiểm tra hồi chiêu, độ cao nhảy và vùng tiếp xúc bóng xác nhận tính hợp lệ, pha tích hợp cuối nhịp mới ghi thay đổi thực sự vào kho trạng thái có thẩm quyền `ComponentStorage`. Kết hợp với vòng lặp **Nhịp mô phỏng thời gian cố định (`Fixed Timestep`)** $\Delta t = 1/60\text{ s}$ (`60 Hz`), trạng thái trận đấu tại nhịp $t+1$ được xác định từ trạng thái tại nhịp $t$ và đầu vào của nhịp đó, độc lập với tốc độ dựng hình hiển thị của thiết bị.

### 2.1.2. Quỹ đạo, va chạm và luật bóng chuyền

Khác với cách tích phân vận tốc – gia tốc từng bước Euler vốn tích lũy sai số dấu phẩy động và đòi hỏi giải hệ phương trình mô phỏng nhiều bước mới tìm được điểm bóng chạm sàn, lõi mô phỏng của đề tài biểu diễn đường bay của bóng trong mặt phẳng hai chiều $(x, y)$ (gốc tọa độ đặt ở góc dưới bên trái, trục $+x$ hướng sang phải, trục $+y$ hướng lên trên, tỷ lệ quy đổi $80\text{ px} = 1,00\text{ m}$, mặt sàn tại $y_{\min} = 265,0\text{ px}$) bằng **phương trình parabol giải tích theo hoành độ**:

$$y(x) = a(x + b)^2 + c, \qquad x_{t+1} = x_t + v_x \quad (a < 0) \tag{2.1}$$

trong đó $a < 0$ là hệ số độ mở quyết định độ cong của đường bóng, $-b$ là hoành độ đỉnh parabol, $c$ là tung độ đỉnh parabol và $v_x$ (`speed`, đơn vị `px/tick`, mang dấu $+$ khi bay sang phải và dấu $-$ khi bay sang trái) là bước dịch chuyển ngang mỗi nhịp. Khi một cú chạm bóng hợp lệ khởi tạo quỹ đạo mới từ vị trí tức thời $(x_0, y_0)$ với đỉnh $c \ge y_0$ và hệ số mở $a < 0$, tham số dịch trục $b$ được xác định giải tích theo hướng đánh sao cho nhánh đi lên hoặc đi xuống của parabol đi qua đúng $(x_0, y_0)$:

$$b = -x_0 \pm \sqrt{\frac{y_0 - c}{a}} \tag{2.2}$$

Để ngăn hiện tượng căn bậc hai của số âm sinh ra giá trị không xác định (`NaN`) khi áp dụng tỷ lệ hạ đỉnh (`decreaseC`), biểu thức dưới dấu căn cần được kiểm tra miền hợp lệ $c \ge y_0$ sau bước hiệu chỉnh độ cao đỉnh. Từ phương trình (2.1), hoành độ điểm rơi dự kiến `landingX` khi bóng chạm mặt sàn $y = y_{\min}$ được giải trực tiếp bằng nghiệm phương trình bậc hai phù hợp với chiều chuyển động $v_x$:

$$x_{\text{land}} = -b + \operatorname{sgn}(v_x)\sqrt{\frac{y_{\min} - c}{a}} \tag{2.3}$$

Nhờ công thức đóng (2.3), cả hệ thống hỗ trợ di chuyển đỡ bóng lẫn bộ điều khiển đối thủ `AIInputSystem` đều biết trước chính xác điểm rơi của bóng trên mặt sân ngay tại nhịp bóng vừa rời tay mà không cần chạy vòng lặp mô phỏng thử hàng chục khung hình.

Về xử lý va chạm hình học, nhân vật, bóng và lưới được biểu diễn bằng các hộp biên song song trục tọa độ (**AABB**, *Axis-Aligned Bounding Box*) xác định bởi góc dưới bên trái $(x, y)$ và kích thước $(w, h)$. Hai hộp biên $A$ và $B$ giao cắt khi và chỉ khi các hình chiếu của chúng chồng lấp đồng thời trên cả hai trục:

$$x_A < x_B + w_B \;\land\; x_A + w_A > x_B \;\land\; y_A < y_B + h_B \;\land\; y_A + h_A > y_B \tag{2.4}$$

Khi bóng va chạm với lưới (vốn là một vật cản rất mỏng theo phương ngang $w_{\text{net}} = 8\text{ px} = 0,10\text{ m}$, $h_{\text{net}} = 224\text{ px} = 2,80\text{ m}$, trong khi tốc độ ngang của cú đập mạnh có thể vượt quá độ dày của lưới trong một nhịp `|speed| > 36,8 px/tick`), phép kiểm tra AABB rời rạc đơn thuần gặp hiện tượng **xuyên hầm (*tunneling*)** hoặc kẹt tại góc trên của lưới. Do đó, mô hình va chạm cần kết hợp hai cơ chế: (1) phân loại mặt va chạm theo độ xuyên tối thiểu (*minimum penetration*: chọn mặt đỉnh lưới `Top` khi độ chồng lấp dọc $\Delta y_{\text{top}}$ không vượt quá độ chồng lấp ngang $\Delta x_{\text{side}}$, ngược lại chọn mặt bên `Side`); và (2) xét đoạn quét ngang liên tục $[x_{\text{enter}}, x_{\text{exit}}]$ giữa hai nhịp liên tiếp để kẹp vị trí bóng sát vào biên hộp lưới khi quỹ đạo cắt qua dải hoành độ của lưới.

Về mô hình hóa luật bóng chuyền cho thể thức đối kháng hai chiều: sân đấu được chia qua tâm lưới $x_{\text{net}} = 1370,0\text{ px}$ với hai vạch biên cuối sân `9 m` tại $x_{\text{left,9m}} = 650,0\text{ px}$ và $x_{\text{right,9m}} = 2090,0\text{ px}$; mỗi đội được chạm bóng tối đa `3` lần liên tiếp trước khi đưa bóng sang phần sân đối phương (`touchCount > 3` tính là lỗi phạm luật ngay trong nhịp chạm thứ tư); khi bóng chạm sàn ($y \le y_{\min}$), điểm được tính dựa trên việc hoành độ bóng rơi nằm trong biên sân nào hoặc đội nào chạm bóng cuối cùng (`lastTouch`) trước khi bóng bay ra ngoài biên, kèm cơ chế đổi quyền giao bóng (*side-out*) khi đội ghi điểm khác với đội vừa giao bóng.

### 2.1.3. Axmol, Unity và kết nối với lõi C++

Trong tiến trình phát triển của dự án, hai công cụ phần mềm đóng vai trò bổ trợ cho lõi mô phỏng C++20:
- **Axmol Engine:** Là nhánh phát triển hiện đại hóa (hỗ trợ C++20, CMake đa nền tảng) từ kiến trúc Cocos2d-x. Ở giai đoạn nghiên cứu nguyên mẫu ban đầu và trên nhánh huấn luyện AI, Axmol được dùng làm trình chạy thử nghiệm nhẹ trên máy tính để bàn (`MainScene`) giúp trực quan hóa nhanh các hộp biên AABB và xuất tệp nhật ký CSV mà không phụ thuộc vào môi trường biên tập lớn. Khi biên dịch thư viện mô phỏng độc lập (`SIM_BUILD_DLL`), các kiểu toán học của Axmol được thay thế hoàn toàn bằng không gian tên nội bộ `SimMath::Vec2` và `SimMath::Size`, giúp thư viện gốc không mang bất kỳ phụ thuộc đồ họa nào của Axmol.
- **Unity 6 (`6000.5.8f1`, Universal Render Pipeline, URP):** Đảm nhiệm toàn bộ Tầng trình diễn sản phẩm phát hành, bao gồm quản lý tài nguyên Sprite, máy trạng thái hoạt ảnh `Animator`, hệ thống máy quay ảo `Cinemachine 3.1.6`, giao diện người dùng `uGUI`, hệ thống âm thanh đa kênh và chuỗi biên dịch chéo sang Windows `x86_64` cùng Android `arm64-v8a` qua công nghệ **IL2CPP** (*Intermediate Language To C++*).

Để kết nối mã quản lý C# của Unity với thư viện C++20 gốc mà không phát sinh chi phí cấp phát bộ nhớ thu gom rác (*Garbage Collection*, GC) ở mỗi khung hình `60 Hz`, hệ thống sử dụng cơ chế **P/Invoke (*Platform Invocation Services*)** qua **Hợp đồng giao diện nhị phân C (`C-ABI`)** `[4]`. Các hàm giao tiếp được xuất với liên kết `extern "C"` để loại bỏ hiện tượng biến đổi tên hàm theo trình biên dịch (*C++ name mangling*), đồng thời mọi cấu trúc trao đổi dữ liệu qua biên ngôn ngữ đều phải thỏa mãn tính chất **sao chép nguyên khối (*blittable*)**: chỉ chứa các kiểu số nguyên, số thực dấu phẩy động kích thước cố định và mảng tĩnh lồng nhau, được khóa căn chỉnh bộ nhớ `#pragma pack(push, 4)` ở phía C++ đối ứng chính xác với `[StructLayout(LayoutKind.Sequential, Pack = 4)]` ở phía C#. Trên môi trường phát triển Windows, do trình biên tập Unity giữ khóa tệp `.dll` sau lần gọi `[DllImport]` tĩnh đầu tiên, kỹ thuật nạp thư viện động qua Win32 API (`LoadLibrary`, `GetProcAddress`, `FreeLibrary`) trên một bản sao bóng (*shadow-copy*) cho phép thay thế nóng thư viện C++ ngay trong phiên làm việc mà không phải khởi động lại Editor.

## 2.2. Cơ sở xây dựng Server

*(Lưu ý phạm vi tổng hợp: Nội dung mục 2.2 được tổng hợp từ cơ sở lý thuyết đã kiểm chứng trong tài liệu báo cáo nhánh Server `BaoCaoDoAn.md`, đồng thời cập nhật đúng hệ quản trị cơ sở dữ liệu MongoDB thực tế thay cho tên gọi MySQL cũ trong bản dự thảo mục lục ban đầu và bổ sung đối chiếu với giao thức HTTPS dùng ở tầng ứng dụng).*

### 2.2.1. Mô hình client - server và giao thức TCP

Trong mô hình phân tán khách – chủ (*Client – Server*), mỗi bản trò chơi vận hành trên thiết bị của người chơi đóng vai trò một `Client` chủ động khởi tạo yêu cầu gửi nhật ký thao tác trận đấu, còn dịch vụ chạy tập trung trên máy chủ đóng vai trò `Server` lắng nghe, kiểm tra tính hợp lệ, ghi lưu vào cơ sở dữ liệu và trả mã xác nhận. Việc tách một tầng dịch vụ trung gian đứng trước cơ sở dữ liệu mang lại ba lợi ích kỹ thuật: gom dữ liệu hành vi từ nhiều thiết bị về một kho thống nhất cho hệ thống huấn luyện AI; không phải nhúng thông tin xác thực cơ sở dữ liệu vào gói cài đặt trò chơi phát hành công khai; và cho phép cập nhật quy tắc kiểm tra dữ liệu, chống trùng hoặc ghi dự phòng tại máy chủ mà không buộc người chơi cài đặt lại ứng dụng.

Ở tầng giao vận, **TCP (*Transmission Control Protocol*)** là giao thức hướng kết nối thiết lập kênh truyền qua bước bắt tay ba chiều (`SYN`, `SYN-ACK`, `ACK`), đánh số thứ tự từng đoạn dữ liệu, tự động truyền lại khi mất gói và bảo toàn thứ tự byte trong phạm vi một kết nối `[5]`. So với UDP vốn ưu tiên độ trễ thấp nhưng chấp nhận rơi gói, TCP phù hợp với bài toán truyền nhật ký huấn luyện AI vì dữ liệu thao tác không yêu cầu phản hồi đồng bộ từng khung hình `16,67 ms` với trận đấu nhưng đòi hỏi chuỗi khung hình không bị đứt quãng hoặc sai lệch nội dung.

Do TCP truyền dữ liệu dưới dạng dòng byte liên tục (*byte stream*) không có ranh giới bản tin tự nhiên, giao thức tầng ứng dụng chạy trực tiếp trên socket TCP thô (*Raw TCP*) phải tự định nghĩa cơ chế đóng khung bản tin (*message framing*), chẳng hạn sử dụng **tiền tố độ dài `4` byte thứ tự lớn trước (*big-endian length prefix*)** đặt ngay trước chuỗi JSON mã hóa UTF-8 để bên nhận biết chính xác số byte cần đọc đủ cho mỗi gói. Bên cạnh hướng tự định nghĩa giao thức trên Raw TCP, các ứng dụng di động hiện đại thường sử dụng **HTTPS (*HTTP over TLS*)** chạy trên nền TCP cổng chuẩn `443`: giao thức HTTP tự động giải quyết bài toán đóng khung bản tin thông qua trường `Content-Length`, tái sử dụng kết nối TCP qua cơ chế *Keep-Alive*, đồng thời tầng TLS mã hóa toàn bộ nội dung truyền và xác thực danh tính máy chủ thông qua chứng chỉ số `[6]`.

### 2.2.2. Xử lý đồng thời và tính tin cậy của dữ liệu

Khi nhiều thiết bị người chơi gửi nhật ký về máy chủ cùng lúc, dịch vụ tiếp nhận cần cơ chế xử lý đồng thời để một kết nối mạng chậm không làm nghẽn các kết nối khác. Mô hình **nhóm luồng kích thước cố định (*Fixed Thread Pool*)** thông qua `ExecutorService` trong Java cho phép giới hạn số luồng xử lý song song theo trần tài nguyên RAM và vCPU của máy chủ, đưa các kết nối vượt ngưỡng vào hàng đợi thay vì tạo luồng không kiểm soát.

Để bảo đảm tính tin cậy của tập dữ liệu huấn luyện trong môi trường mạng không ổn định, hệ thống cần giải quyết ba yêu cầu:
1. **Phân phối ít nhất một lần kết hợp xử lý lũy đẳng (*At-Least-Once Delivery & Idempotency*):** TCP chỉ bảo đảm tin cậy trong một phiên kết nối đơn lẻ. Khi mất phản hồi xác nhận do đứt mạng giữa chừng, phía gửi có xu hướng truyền lại gói tin cũ. Để kết quả lưu trữ tương đương ngữ nghĩa *đúng một lần*, mỗi bản ghi phải gắn với một khóa nhận dạng duy nhất ở cấp cơ sở dữ liệu sao cho thao tác ghi lặp lại cùng một gói không tạo ra bản sao dư thừa làm lệch phân phối mẫu học máy.
2. **Kiểm tra toàn vẹn đầu vào (*Input Validation*):** Máy chủ phải kiểm tra giới hạn kích thước gói tin trước khi cấp phát bộ nhớ, kiểm tra cú pháp JSON, sự tồn tại của các trường bắt buộc và miền giá trị hợp lệ của từng trường trước khi ghi lưu.
3. **Ghi đệm dự phòng và phục hồi khi cơ sở dữ liệu gián đoạn (*Disk Spooling & Deferred Replay*):** Khi tiến trình cơ sở dữ liệu tạm dừng hoặc quá tải, việc ghi nối tiếp gói tin đã nhận vào các tệp nhật ký bền vững trên đĩa (như định dạng JSON Lines — `.jsonl`) kèm một tác vụ nền định kỳ nhập lại giúp dịch vụ tiếp nhận không làm mất dữ liệu đã xác nhận với phía gửi.

### 2.2.3. Java, MongoDB và môi trường triển khai

*(Ghi chú đối chiếu đề cương: Mục `2.2.3` trong bản dự thảo mục lục ban đầu ghi tiêu đề "Java, MySQL và môi trường triển khai"; tuy nhiên qua xác minh báo cáo kỹ thuật nhánh Server `BaoCaoDoAn.md`, hệ thống thực tế được thiết kế trên hệ quản trị cơ sở dữ liệu hướng tài liệu **MongoDB 8.0.38** chạy cùng **Java 17**).*

Phân hệ Server sử dụng ngôn ngữ **Java 17** quản lý gói bằng Apache Maven, khai thác các thư viện chuẩn `java.net` (`ServerSocket`, `Socket`), `java.util.concurrent` (quản lý nhóm luồng và lịch chạy tác vụ nền) và `com.sun.net.httpserver` để cung cấp REST API nhẹ mà không đòi hỏi khung ứng dụng tốn nhiều bộ nhớ.

Về lưu trữ, **MongoDB** là hệ quản trị cơ sở dữ liệu NoSQL hướng tài liệu, lưu trữ bản ghi dưới dạng **BSON** (*Binary JSON*) trong các tập hợp (`collections`) `[7]`. Đối với bài toán lưu trữ nhật ký trận đấu gửi lên dưới dạng JSON, MongoDB có sự tương thích trực tiếp về mô hình dữ liệu, hỗ trợ lược đồ linh hoạt khi trò chơi bổ sung trường thông tin mới, cung cấp thao tác cập nhật kết hợp tạo mới nguyên tử ở mức tài liệu (*atomic document upsert*) và hỗ trợ **chỉ mục duy nhất đơn hoặc ghép nhiều trường (*compound unique index*)** cùng chế độ chèn lô không thứ tự (`ordered = false`) để loại bỏ tự động các khung hình trùng lặp ngay ở tầng động cơ lưu trữ. Khi triển khai đồng thời tiến trình JVM và MongoDB trên cùng một máy chủ ảo (**VPS** Ubuntu 24.04 có dung lượng RAM giới hạn `2 GB`), việc cấu hình trần bộ nhớ Heap cho Java (`-Xmx`), giới hạn bộ nhớ đệm WiredTiger của MongoDB, khóa cổng nội bộ `27017` bằng tường lửa và giám sát tự khởi động lại qua `systemd` là các nguyên tắc vận hành thiết yếu để duy trì tính sẵn sàng của dịch vụ.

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

Chương 2 đã hệ thống hóa các cơ sở lý thuyết và công nghệ nền tảng của đề tài: kiến trúc ECS dựa trên tập thưa `ComponentPool<T>` kết hợp tách biệt `Intent – State` và nhịp cố định `60 Hz` đảm bảo tính cô lập dữ liệu và khả năng thực thi không giao diện; phương trình parabol giải tích cùng kỹ thuật xét va chạm AABB quét ngang giải quyết bài toán dự báo điểm rơi và chống xuyên lưới với chi phí tính toán thấp; giao diện `C-ABI` cấu trúc phẳng `#pragma pack(4)` kết nối hiệu quả C++20 với Unity 6; và kiến trúc xử lý lũy đẳng trên Java 17 / MongoDB 8.0.38 làm nền tảng cho dịch vụ thu thập nhật ký trận đấu. Các cơ sở này là căn cứ trực tiếp để phân tích yêu cầu và hợp đồng kết nối toàn hệ thống ở Chương 3.

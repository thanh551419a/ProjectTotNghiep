# Complete Chapter 1

Source: `C1_DoAnTotNghiep_r1.pdf`; original PDF pages 17–25.

<!-- Original PDF page 17; printed page 4 -->

![Original page 17](../images/chapter_1_p017-025/page_017.png)

# **CHƯƠNG 1. TỔNG QUAN VỀ BÀI TOÁN QUẢN LÝ PHÒNG TẬP GYM** 

Chương này giới thiệu bài toán quản lý phòng tập gym có dịch vụ huấn luyện viên cá nhân, mô tả các quy trình nghiệp vụ chính, khảo sát một số phần mềm tương tự và từ đó đề xuất hướng xây dựng hệ thống GymFlow. 

# **1.1. Giới thiệu bài toán** 

# **1.1.1. Mô hình hoạt động của phòng tập** 

Đồ án xét một phòng tập gym bán các gói tập có thời hạn tính theo ngày và kèm một số buổi tập với PT. Mỗi lần mua, Member chọn một gói tập và một PT. PT xem hồ sơ của Member rồi quyết định có nhận phụ trách hay không; chỉ khi PT đồng ý, Member mới thanh toán. Sau khi thanh toán, Member có một gói đã mua với ngày bắt đầu, ngày kết thúc và số buổi PT xác định. 

Trong thời hạn gói, PT xếp lịch các buổi tập, soạn giáo án, theo dõi tiến độ và kiểm tra nhật ký bữa ăn. Ngoài các buổi với PT, Member tự tập theo giáo án. Tại một thời điểm, mỗi Member có tối đa một PT phụ trách, còn mỗi PT phụ trách nhiều Member trong giới hạn sức chứa do chính PT đặt. 

# **1.1.2. Các đối tượng sử dụng** 

Hệ thống phục vụ ba nhóm người dùng, với nhu cầu chính được tóm tắt trong Bảng 

# 1.1. 

Bảng 1.1. Các đối tượng sử dụng và nhu cầu chính 

<table><tr><th>Đối tượng</th><th>Nhu cầu chính</th></tr><tr><td>Member</td><td>Chọn gói tập và PT phù hợp; biết rõ thời hạn và số buổi còn lại; xác nhận<br/>lịch; xem giáo án; ghi nhật ký tập và nhật ký bữa ăn</td></tr><tr><td>PT</td><td>Kiểm soát số Member nhận phụ trách và giờ làm việc; xếp lịch không<br/>trùng giờ; soạn giáo án; theo dõi việc tập và ăn của từng Member</td></tr><tr><td>Admin</td><td>Quản lý tài khoản, gói tập, đơn mua và giao dịch; duyệt yêu cầu tạm<br/>dừng gói; bố trí PT thay thế; xử lý khiếu nại</td></tr></table>

Khách chưa đăng nhập cũng xem được các gói tập đang bán và danh sách PT trước khi đăng ký tài khoản. 

# **1.1.3. Những điểm khó của bài toán** 

Bài toán có bốn điểm khó ảnh hưởng trực tiếp đến thiết kế hệ thống.

<!-- Original PDF page 18; printed page 5 -->

![Original page 18](../images/chapter_1_p017-025/page_018.png)

Số buổi tập là quyền lợi đã trả tiền. Mỗi buổi hoàn thành, vắng mặt hay hủy muộn đều ảnh hưởng đến số buổi còn lại. Nếu cách tính không rõ ràng, Member và phòng tập dễ phát sinh tranh chấp. 

Một thay đổi kéo theo nhiều thay đổi khác. Duyệt tạm dừng gói làm thay đổi hạn dùng, hủy các buổi đã xếp và dời gói mua nối tiếp. Đổi PT làm thay đổi người phụ trách, lịch tập và người kiểm tra nhật ký bữa ăn. Các thay đổi này phải cùng thành công hoặc cùng không xảy ra. 

Nhiều người thao tác trên cùng một nguồn lực. Chỗ trống của PT và khung giờ tập đều có giới hạn. Khi PT chỉ còn một chỗ mà có hai yêu cầu được chấp nhận gần như cùng lúc, hệ thống chỉ được cho một yêu cầu thành công. 

Dữ liệu dinh dưỡng khó thu thập và kém chắc chắn. Member thường không biết khối lượng và thành phần của món ăn. Ước tính tự động giúp giảm công nhập liệu nhưng có thể sai, nên cần một bước kiểm tra trước khi đưa vào theo dõi chính thức. 

# **1.2. Các quy trình nghiệp vụ chính** 

Phần này mô tả năm quy trình chính mà nhóm xây dựng cho mô hình phòng tập ở mục 1.1.1. Các thời hạn nêu trong quy trình do Admin cấu hình. Ngoài năm quy trình này, mỗi lần đến phòng tập, Member check-in bằng cách quét mã QR hiển thị tại quầy. Check-in chỉ ghi nhận việc đến phòng tập, không thay cho việc PT điểm danh buổi tập. 

# **1.2.1. Quy trình mua gói tập** 

Quy trình bắt đầu khi Member chọn gói tập và kết thúc khi gói đã mua được tạo, như trong Bảng 1.2. 

Bảng 1.2. Quy trình mua gói tập 

<table><tr><th>STT</th><th>Phụ trách</th><th>Nhiệm vụ</th><th>Mô tả</th></tr><tr><td>1</td><td>Member</td><td>Chọn gói tập và<br/>PT</td><td>Chọn gói đang bán, ngày bắt đầu (nếu mua<br/>mới) và một PT còn nhận Member</td></tr><tr><td>2</td><td>Hệ thống</td><td>Tạo đơn mua</td><td>Kiểm tra điều kiện, tạo đơn mua và thông<br/>báo cho PT</td></tr><tr><td>3</td><td>PT</td><td>Phản hồi đơn<br/>mua</td><td>Xem hồ sơ Member, sau đó chấp nhận, hoặc<br/>từ chối kèm lý do. Quá hạn phản hồi thì đơn<br/>mua hết hiệu lực</td></tr><tr><td>4</td><td>Hệ thống</td><td>Giữ chỗ</td><td>Kiểm tra lại sức chứa của PT, giữ chỗ cho<br/>Member trong thời gian chờ thanh toán</td></tr></table>

<!-- Original PDF page 19; printed page 6 -->

![Original page 19](../images/chapter_1_p017-025/page_019.png)

<table><tr><th>STT</th><th>Phụ trách</th><th>Nhiệm vụ</th><th>Mô tả</th></tr><tr><td>5</td><td>Member</td><td>Thanh toán</td><td>Thanh toán mô phỏng; nếu thất bại, được thử<br/>lại trong thời gian giữ chỗ</td></tr><tr><td>6</td><td>Hệ thống</td><td>Tạo gói đã mua</td><td>Tính ngày bắt đầu, ngày kết thúc, ghi nhận</td></tr><tr><td></td><td></td><td></td><td>PT phụ trách và thông báo cho hai bên</td></tr></table>

Bước PT phản hồi đặt trước bước thanh toán để Member không phải trả tiền khi chưa chắc có người phụ trách, và phòng tập không phải hoàn tiền vì PT từ chối. 

# **1.2.2. Quy trình xếp lịch và ghi nhận buổi tập** 

Lịch tập do PT đề xuất và chỉ có hiệu lực khi Member đồng ý, như trong Bảng 1.3. 

Bảng 1.3. Quy trình xếp lịch và ghi nhận buổi tập 

<table><tr><th>STT</th><th>Phụ trách</th><th>Nhiệm vụ</th><th>Mô tả</th></tr><tr><td>1</td><td>PT</td><td>Đề xuất lịch</td><td>Chọn các thứ và giờ tập lặp lại hằng tuần,<br/>hoặc một buổi lẻ; xem trước các buổi sẽ tạo<br/>và các buổi bị bỏ qua</td></tr><tr><td>2</td><td>Member</td><td>Phản hồi đề xuất</td><td>Chấp nhận hoặc từ chối trong thời hạn</td></tr><tr><td>3</td><td>Hệ thống</td><td>Tạo buổi tập</td><td>Tạo các buổi không trùng giờ, nằm trong giờ<br/>làm việc của PT và trong hạn gói, không<br/>vượt số buổi còn lại</td></tr><tr><td>4</td><td>Member<br/>hoặc PT</td><td>Hủy buổi khi cần</td><td>PT hủy thì Member không bị trừ buổi.<br/>Member hủy đúng hạn và còn lượt miễn phí<br/>thì không bị trừ; ngược lại bị trừ một buổi</td></tr><tr><td>5</td><td>PT</td><td>Điểm danh</td><td>Ghi nhận hoàn thành hoặc vắng mặt; cả hai<br/>trường hợp đều trừ một buổi với PT. Quá<br/>hạn điểm danh thì hệ thống ghi nhận là hoàn<br/>thành</td></tr><tr><td>6</td><td>Member</td><td>Khiếu nại</td><td>Gửi khiếu nại nếu không đồng ý với kết quả<br/>buổi tập</td></tr><tr><td>7</td><td>Admin</td><td>Xử lý khiếu nại</td><td>Trả lại buổi cho Member hoặc giữ nguyên<br/>kết quả, kèm lý do</td></tr></table>

# **1.2.3. Quy trình tạm dừng gói và đổi PT** 

Trong thời hạn gói, Member có thể cần nghỉ một thời gian hoặc cần đổi người phụ trách. Hai tình huống này được xử lý như trong Bảng 1.4.

<!-- Original PDF page 20; printed page 7 -->

![Original page 20](../images/chapter_1_p017-025/page_020.png)

Bảng 1.4. Quy trình tạm dừng gói và đổi PT 

<table><tr><th>STT</th><th>Phụ trách</th><th>Nhiệm vụ</th><th>Mô tả</th></tr><tr><td>A</td><td></td><td>Tạm dừng gói</td><td></td></tr><tr><td>A1</td><td>Member</td><td>Gửi yêu cầu</td><td>Chọn khoảng ngày và nêu lý do, theo chính<br/>sách tạm dừng của gói tập</td></tr><tr><td>A2</td><td>Admin</td><td>Duyệt yêu cầu</td><td>Xem trước các buổi sẽ bị hủy, sau đó duyệt,<br/>hoặc từ chối kèm lý do</td></tr><tr><td>A3</td><td>Hệ thống</td><td>Cập nhật gói</td><td>Cộng bù số ngày tạm dừng vào hạn gói, hủy<br/>các buổi trong khoảng tạm dừng mà không<br/>trừ quyền lợi, dời gói mua nối tiếp nếu có</td></tr><tr><td>B</td><td></td><td>Đổi PT</td><td></td></tr><tr><td>B1</td><td>Member<br/>hoặc Admin</td><td>Gửi yêu cầu</td><td>Member chọn PT mới; Admin gửi yêu cầu<br/>khi PT hiện tại không thể tiếp tục</td></tr><tr><td>B2</td><td>PT mới</td><td>Phản hồi yêu cầu</td><td>Chấp nhận nếu còn chỗ, hoặc từ chối</td></tr><tr><td>B3</td><td>Hệ thống</td><td>Chuyển người<br/>phụ trách</td><td>Kết thúc phân công cũ, tạo phân công mới,<br/>hủy các buổi sắp tới với PT cũ mà không trừ<br/>quyền lợi</td></tr></table>

# **1.2.4. Quy trình lập giáo án và theo dõi tập luyện** 

Giáo án do PT soạn riêng cho từng Member và được điều chỉnh dựa trên kết quả tập thực tế, như trong Bảng 1.5. 

Bảng 1.5. Quy trình lập giáo án và theo dõi tập luyện 

<table><tr><th>STT</th><th>Phụ trách</th><th>Nhiệm vụ</th><th>Mô tả</th></tr><tr><td>1</td><td>Admin</td><td>Chuẩn bị thư<br/>viện bài tập</td><td>Tạo bài tập kèm hướng dẫn và biểu mẫu ghi<br/>kết quả phù hợp với từng loại bài, như bài<br/>tập tạ hoặc bài chạy</td></tr><tr><td>2</td><td>PT</td><td>Soạn giáo án</td><td>Chia giáo án thành các ngày tập, chọn bài từ<br/>thư viện và đặt mục tiêu cho từng bài</td></tr><tr><td>3</td><td>PT</td><td>Kích hoạt giáo án</td><td>Giáo án mới thay giáo án đang dùng;<br/>Member xem được ngay</td></tr><tr><td>4</td><td>Member<br/>hoặc PT</td><td>Ghi nhật ký tập</td><td>Member ghi kết quả theo giáo án hoặc tự<br/>chọn bài; PT có thể ghi thay trong buổi tập<br/>với mình</td></tr><tr><td>5</td><td>Member<br/>hoặc PT</td><td>Ghi chỉ số cơ thể</td><td>Nhập cân nặng, tỷ lệ mỡ, các số đo và ảnh<br/>nếu có</td></tr></table>

<!-- Original PDF page 21; printed page 8 -->

![Original page 21](../images/chapter_1_p017-025/page_021.png)

<table><tr><th>STT</th><th>Phụ trách</th><th>Nhiệm vụ</th><th>Mô tả</th></tr><tr><td>6</td><td>Hệ thống</td><td>Tổng hợp tiến độ</td><td>Hiển thị thay đổi của chỉ số cơ thể, khối<br/>lượng tập theo tuần và mức độ tập đúng kế<br/>hoạch</td></tr><tr><td>7</td><td>PT</td><td>Điều chỉnh giáo<br/>án</td><td>Sửa giáo án theo tiến độ; nhật ký tập đã ghi<br/>không bị thay đổi</td></tr></table>

# **1.2.5. Quy trình theo dõi dinh dưỡng** 

Quy trình theo dõi dinh dưỡng kết hợp ước tính của AI với xác nhận của PT, như trong Bảng 1.6. 

Bảng 1.6. Quy trình theo dõi dinh dưỡng 

<table><tr><th>STT</th><th>Phụ trách</th><th>Nhiệm vụ</th><th>Mô tả</th></tr><tr><td>1</td><td>Member</td><td>Gửi nhật ký bữa<br/>ăn</td><td>Chụp ảnh bữa ăn, nhập mô tả, hoặc cả hai</td></tr><tr><td>2</td><td>AI</td><td>Ước tính dinh<br/>dưỡng</td><td>Nhận diện món, ước tính khối lượng, đối<br/>chiếu dữ liệu thực phẩm tham chiếu và tính<br/>năng lượng, chất đạm, tinh bột, chất béo</td></tr><tr><td>3</td><td>Hệ thống</td><td>Hiển thị ước tính</td><td>Hiển thị cho Member kèm nhãn chưa được<br/>PT xác nhận. Nếu AI gặp lỗi, nhật ký vẫn<br/>được chuyển cho PT nhập tay</td></tr><tr><td>4</td><td>PT</td><td>Kiểm tra kết quả</td><td>Sửa món hoặc khối lượng rồi xác nhận, hoặc<br/>yêu cầu Member bổ sung thông tin</td></tr><tr><td>5</td><td>Hệ thống</td><td>Tổng hợp theo<br/>ngày</td><td>Chỉ cộng các kết quả đã được PT xác nhận<br/>vào tổng dinh dưỡng chính thức trong ngày</td></tr></table>

# **1.3. Khảo sát các hệ thống tương tự** 

# **1.3.1. Phạm vi và cách khảo sát** 

Nhóm chọn bốn phần mềm: hai sản phẩm của Việt Nam (TimeGYM, FitSoft), một phần mềm quản lý phòng tập quốc tế (GymMaster) và một nền tảng dành cho huấn luyện viên (ABC Trainerize). Khảo sát dựa trên trang giới thiệu chính thức của từng sản phẩm, chưa dùng thử trực tiếp. Vì vậy, một chức năng không được nhắc đến trên các trang này chưa chắc là không có trong sản phẩm.

<!-- Original PDF page 22; printed page 9 -->

![Original page 22](../images/chapter_1_p017-025/page_022.png)

# **1.3.2. Phần mềm TimeGYM** 

TimeGYM là phần mềm quản lý phòng tập của TIMESoft, có địa chỉ tại Hà Nội [2]. Các chức năng chính được giới thiệu gồm: 

   - Lưu thông tin hội viên, gói tập đang dùng và hóa đơn thanh toán. 

   - Quản lý lớp tập và lịch hẹn với PT; hội viên đặt được lịch hẹn với PT. 

   - Nhận diện hội viên bằng vân tay hoặc mã vạch; kết hợp cửa kiểm soát nhận diện khuôn mặt. 

- Quản lý tủ đồ, bán hàng, chấm công và tính lương nhân viên, báo cáo tài chính. 

- Điểm mạnh của TimeGYM là bao quát nhiều công việc tại quầy và kết nối được với 

- thiết bị kiểm soát ra vào. Trang giới thiệu không đề cập việc soạn giáo án hay theo dõi dinh dưỡng. 

# **1.3.3. Giải pháp FitSoft cho phòng gym** 

FitSoft cung cấp giải pháp cho phòng gym trên nền Zalo Mini App [3]. Các chức năng chính được giới thiệu gồm: 

- Quản lý gói theo tháng, gói theo buổi và gói PT; hội viên xem được hạn dùng và số buổi còn lại. 

- Đặt lịch lớp và lịch PT theo khung giờ; lễ tân xác nhận lịch PT. 

- Check-in tại quầy bằng mã QR trên Zalo Mini App. 

Điểm mạnh của giải pháp này là hội viên dùng ngay trên Zalo và theo dõi được số buổi PT còn lại. Trang giới thiệu cho phòng gym không đề cập giáo án, nhật ký tập hay dinh dưỡng. 

# **1.3.4. Phần mềm GymMaster** 

GymMaster là phần mềm quản lý phòng tập được nhà cung cấp giới thiệu là có mặt tại hơn 90 quốc gia [4]. Các chức năng chính được giới thiệu gồm: 

- Tạo các loại gói hội viên theo nhu cầu, tự động thu phí định kỳ. 

- Hội viên tự đặt lịch với PT theo thời gian trống và đăng ký danh sách chờ. 

- Kiểm soát cửa ra vào 24/7 bằng thẻ từ hoặc ứng dụng qua Bluetooth, đồng thời tự động check-in. 

- Theo dõi bài tập với PT và tiến triển số đo. 

Điểm mạnh của GymMaster là tự động hóa thu phí và kiểm soát ra vào. Trang chức năng không đề cập theo dõi dinh dưỡng.

<!-- Original PDF page 23; printed page 10 -->

![Original page 23](../images/chapter_1_p017-025/page_023.png)

# **1.3.5. Nền tảng ABC Trainerize** 

ABC Trainerize hướng đến huấn luyện viên và hoạt động huấn luyện hơn là vận hành phòng tập [5]. Các chức năng chính được giới thiệu gồm: 

- Bán gói huấn luyện, thu phí một lần hoặc định kỳ. 

- Đặt lịch hẹn cá nhân, buổi nhóm và lớp; khách hàng tự đặt lịch. 

- Soạn chương trình tập, có thư viện bài tập và công cụ AI tạo bài tập. 

- Ghi nhật ký ăn uống bằng ảnh, quét mã vạch hoặc tìm món; huấn luyện viên theo dõi được nhật ký này [6]. 

Điểm mạnh của ABC Trainerize là kết hợp tập luyện với dinh dưỡng. Trên các trang được khảo sát, ảnh bữa ăn được mô tả như một dạng nhật ký bằng hình, không thấy đề cập việc AI ước tính dinh dưỡng từ ảnh. Các trang này cũng không đề cập kiểm soát ra vào phòng tập. 

# **1.3.6. So sánh và nhận xét** 

Bảng 1.7 so sánh bốn phần mềm theo các tiêu chí rút ra từ những quy trình ở mục 1.2. Ký hiệu “Có” nghĩa là chức năng được nêu trên trang chính thức đã khảo sát; “–” nghĩa là không thấy đề cập. 

**Bảng 1.7.** So sánh các phần mềm được khảo sát 

<table><tr><th>Tiêu chí</th><th>TimeGYM<br/>[2]</th><th>FitSoft<br/>[3]</th><th>GymMaster<br/>[4]</th><th>ABC<br/>Trainerize [5],<br/>[6]</th></tr><tr><td>Quản lý gói tập, gói dịch<br/>vụ</td><td>Có</td><td>Có</td><td>Có</td><td>Có</td></tr><tr><td>Đặt lịch với PT</td><td>Có</td><td>Có</td><td>Có</td><td>Có</td></tr><tr><td>Theo dõi số buổi PT còn<br/>lại</td><td>–</td><td>Có</td><td>–</td><td>–</td></tr><tr><td>PT tự đặt sức chứa và chấp<br/>nhận hội viên trước khi<br/>thanh toán</td><td>–</td><td>–</td><td>–</td><td>–</td></tr><tr><td>Tạm dừng gói có cộng bù<br/>hạn dùng</td><td>–</td><td>–</td><td>–</td><td>–</td></tr><tr><td>Check-in tại phòng tập</td><td>Vân tay, mã<br/>vạch, khuôn<br/>mặt</td><td>Mã QR</td><td>Thẻ từ,<br/>Bluetooth</td><td>–</td></tr><tr><td>Theo dõi bài tập</td><td>–</td><td>–</td><td>Có</td><td>Có</td></tr></table>

<!-- Original PDF page 24; printed page 11 -->

![Original page 24](../images/chapter_1_p017-025/page_024.png)

<table><tr><th>Tiêu chí</th><th>TimeGYM<br/>[2]</th><th>FitSoft<br/>[3]</th><th>GymMaster<br/>[4]</th><th>ABC<br/>Trainerize [5],<br/>[6]</th></tr><tr><td>Nhật ký ăn uống</td><td>–</td><td>–</td><td>–</td><td>Có</td></tr><tr><td>AI ước tính dinh dưỡng từ<br/>ảnh bữa ăn</td><td>–</td><td>–</td><td>–</td><td>–</td></tr><tr><td>Người phụ trách xác nhận<br/>giá trị dinh dưỡng</td><td>–</td><td>–</td><td>–</td><td>–</td></tr></table>

Từ Bảng 1.7 có thể rút ra hai nhận xét. Thứ nhất, ba phần mềm quản lý phòng tập tập trung vào gói tập, lịch và kiểm soát ra vào, còn nền tảng dành cho huấn luyện viên tập trung vào bài tập và dinh dưỡng. Trong các trang đã khảo sát, chưa thấy sản phẩm nào mô tả đầy đủ cả hai nhóm chức năng. Thứ hai, quy trình PT chấp nhận phụ trách hội viên và quy trình xác nhận giá trị dinh dưỡng không được đề cập ở sản phẩm nào. 

Về ước tính dinh dưỡng từ ảnh, một nghiên cứu năm 2026 đã so sánh 4 ứng dụng MyFitnessPal, LoseIt!, CalAI và Appediet với 102 bữa ăn được cân đo trong bếp nghiên cứu. Các ứng dụng ước tính năng lượng thấp hơn trung bình khoảng 250–345 kcal mỗi bữa [1]. Nghiên cứu mới được trình bày tại hội nghị và chưa qua bình duyệt đầy đủ, nên chỉ được dùng ở đây như một dấu hiệu cho thấy kết quả của AI cần được kiểm tra, không phải căn cứ để đánh giá GymFlow. 

# **1.4. Đề xuất xây dựng hệ thống GymFlow** 

Từ những điểm khó ở mục 1.1.3 và kết quả khảo sát ở mục 1.3, đồ án đề xuất xây dựng GymFlow, một ứng dụng web dùng chung cho Member, PT và Admin. Bảng 1.8 nêu hướng giải quyết cho từng điểm khó. 

Bảng 1.8. Hướng giải quyết của GymFlow 

<table><tr><th>Điểm khó</th><th>Hướng giải quyết</th><th>Mục tiêu</th></tr><tr><td>Số buổi tập là quyền<br/>lợi đã trả tiền</td><td>Mỗi buổi tập cần hai bên đồng ý; có quy tắc trừ<br/>buổi cho từng kết quả; báo trước cho Member<br/>việc hủy có bị trừ buổi hay không; có khiếu nại<br/>và xử lý khiếu nại</td><td>MT2</td></tr><tr><td>Một thay đổi kéo<br/>theo nhiều thay đổi<br/>khác</td><td>Quản lý gói đã mua, phân công PT và lịch tập<br/>trên cùng một cơ sở dữ liệu; mỗi nghiệp vụ và các<br/>hệ quả của nó cùng thành công hoặc cùng bị hủy<br/>bỏ</td><td>MT1,<br/>MT5</td></tr></table>

<!-- Original PDF page 25; printed page 12 -->

![Original page 25](../images/chapter_1_p017-025/page_025.png)

<table><tr><th>Điểm khó</th><th>Hướng giải quyết</th><th>Mục tiêu</th></tr><tr><td>Nhiều người thao tác</td><td>Khóa dữ liệu liên quan khi xử lý; cơ sở dữ liệu có</td><td>MT2,</td></tr><tr><td>trên cùng một nguồn</td><td>ràng buộc chặn trùng giờ và chặn số buổi đã dùng</td><td>MT5</td></tr><tr><td>lực</td><td>vượt tổng số buổi</td><td></td></tr><tr><td>Dữ liệu dinh dưỡng</td><td>AI tạo ước tính ban đầu; PT sửa và xác nhận; chỉ</td><td>MT4</td></tr><tr><td>kém chắc chắn</td><td>số liệu đã xác nhận được tính vào tổng chính thức</td><td></td></tr></table>

Bên cạnh đó, giáo án, nhật ký tập và chỉ số cơ thể được quản lý cùng nơi với lịch tập và nhật ký bữa ăn (MT3), để PT theo dõi được cả việc tập và việc ăn của từng Member. 

So với các sản phẩm được khảo sát, GymFlow có phạm vi hẹp hơn ở phần vận hành: hệ thống không có thu phí thật, kết nối thiết bị kiểm soát ra vào, quản lý lớp tập nhóm hay tính lương. Đồ án tập trung vào mối quan hệ giữa Member và PT trong suốt thời hạn gói tập. 

# **1.5. Kết luận chương** 

Chương 1 đã mô tả mô hình phòng tập được xét, năm quy trình nghiệp vụ chính và bốn điểm khó của bài toán. Khảo sát bốn phần mềm qua trang giới thiệu chính thức cho thấy chức năng vận hành phòng tập và chức năng theo dõi tập luyện, dinh dưỡng thường nằm ở các nhóm sản phẩm khác nhau. Trên cơ sở đó, đồ án đề xuất hệ thống GymFlow với các hướng giải quyết ở Bảng 1.8. Chương 2 trình bày các công nghệ được chọn để hiện thực những hướng giải quyết này.

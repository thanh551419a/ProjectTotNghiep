# Introduction

Source: `C1_DoAnTotNghiep_r1.pdf`; original PDF pages 14–16.

<!-- Original PDF page 14; printed page 1 -->

![Original page 14](../images/introduction_p014-016/page_014.png)

# **MỞ ĐẦU** 

# **1. Lý do chọn đề tài** 

Một phòng tập gym có dịch vụ huấn luyện viên cá nhân phải theo dõi cùng lúc nhiều loại thông tin gắn với từng hội viên: gói tập đã mua, thời hạn, số buổi còn lại, huấn luyện viên phụ trách, lịch tập, giáo án và chế độ ăn. Các thông tin này phụ thuộc lẫn nhau. Khi một hội viên tạm dừng gói trong mười ngày, hạn sử dụng phải lùi mười ngày, các buổi đã xếp trong khoảng đó phải hủy mà không trừ quyền lợi, và gói mua nối tiếp cũng phải dời theo. Nếu mỗi loại thông tin nằm ở một sổ sách hoặc công cụ riêng, người quản lý phải tự cập nhật từng nơi và dễ bỏ sót. 

Dinh dưỡng là phần khó theo dõi hơn cả, vì hội viên ăn uống ngoài phòng tập và huấn luyện viên không trực tiếp quan sát được. Các ứng dụng ước tính calo từ ảnh giúp việc ghi lại bữa ăn nhanh hơn, nhưng kết quả còn sai lệch. Một nghiên cứu được trình bày tại hội nghị của Hiệp hội Dinh dưỡng Hoa Kỳ năm 2026 cho thấy 4 ứng dụng được thử ước tính năng lượng thấp hơn giá trị tham chiếu trung bình khoảng 250–345 kcal mỗi bữa; đây là kết quả sơ bộ, chưa qua bình duyệt đầy đủ [1]. Kết quả này gợi ý rằng ước tính của AI nên được người có chuyên môn kiểm tra trước khi sử dụng. 

Xuất phát từ khảo sát thực tế quy trình làm việc của huấn luyện viên cá nhân hoạt động tự do, nhóm nhận thấy ngoài thời gian hướng dẫn trực tiếp tại phòng tập, phần lớn công việc quản lý hiện vẫn rời rạc giữa ứng dụng nhắn tin và nhiều bảng tính riêng lẻ (bảng tính quản lý học viên, giáo án tập luyện và thực đơn xoay vòng cố định). Cách làm này tiêu tốn nhiều thời gian vận hành và gây khó khăn cho học viên khi muốn chủ động ghi nhận tiến độ tập luyện cũng như bữa ăn hằng ngày. Từ nhu cầu thực tiễn đó, nhóm lựa chọn xây dựng GymFlow như một nền tảng hợp nhất hướng tới các phòng tập quy mô nhỏ và vừa, nhằm giảm ma sát thao tác và chuẩn hóa quy trình phối hợp giữa hội viên và huấn luyện viên. 

# **2. Mục tiêu của đồ án** 

Đồ án xây dựng GymFlow, một hệ thống web quản lý phòng tập gym cho ba nhóm người dùng: hội viên (Member), huấn luyện viên cá nhân (PT) và người quản trị (Admin). Các mục tiêu cụ thể gồm: 

- **MT1.** Quản lý vòng đời một gói tập của hội viên: chọn gói và PT, PT tiếp nhận, thanh toán mô phỏng, sử dụng, tạm dừng, mua nối tiếp và hết hạn. 

- **MT2.** Quản lý lịch tập dựa trên sự đồng ý của cả PT và Member; số buổi đã dùng, đã xếp và còn lại luôn khớp với kết quả từng buổi tập.

<!-- Original PDF page 15; printed page 2 -->

![Original page 15](../images/introduction_p014-016/page_015.png)

- **MT3.** Hỗ trợ PT soạn giáo án, hỗ trợ Member và PT ghi nhật ký tập và chỉ số cơ thể trên cùng một hệ thống. 

- **MT4.** Dùng AI để ước tính thành phần dinh dưỡng của bữa ăn từ ảnh hoặc mô tả, trong đó PT là người xác nhận kết quả cuối cùng. 

- **MT5.** Giữ dữ liệu đúng khi nhiều người thao tác đồng thời, và bảo đảm mỗi vai trò chỉ truy cập được dữ liệu thuộc quyền của mình. 

Mức độ đạt được của từng mục tiêu được đối chiếu với kết quả kiểm thử ở Chương 4. 

# **3. Đối tượng và phạm vi** 

Đối tượng của đồ án là nghiệp vụ vận hành một phòng tập gym bán gói tập có kèm buổi PT, và bài toán ước tính dinh dưỡng bữa ăn có người xác nhận. 

Phạm vi: Hệ thống phục vụ một phòng tập có một chi nhánh, với ba vai trò Member, PT và Admin; mỗi tài khoản giữ một vai trò. Thanh toán được mô phỏng, không kết nối cổng thanh toán thật. Các nội dung sau nằm ngoài phạm vi: 

- Lớp tập nhóm và gói tự tập không có PT. 

- Tính lương, chấm công PT; trò chuyện trực tiếp giữa PT và Member. 

- Check-in bằng thiết bị phần cứng. 

- AI gợi ý giáo án và nhận diện tư thế tập bằng camera. 

Thành phần AI chỉ đưa ra ước tính dinh dưỡng, không chẩn đoán bệnh và không đưa ra chỉ định y tế. 

# **4. Phương pháp thực hiện** 

Đồ án được thực hiện theo các bước sau: 

1. Tìm hiểu chức năng của các phần mềm tương tự qua trang giới thiệu chính thức. 

2. Viết đặc tả nghiệp vụ, kèm theo mã định danh cho từng quy tắc nhằm đảm bảo khả năng truy xuất xuyên suốt từ thiết kế, mã nguồn đến các ca kiểm thử. 

3. Phân tích và thiết kế: use case, biểu đồ lớp, biểu đồ tuần tự và cơ sở dữ liệu. 

4. Cài đặt theo từng module; phần giao diện, phần máy chủ và phần AI được phát triển song song dựa trên đặc tả API và đặc tả thông điệp đã thống nhất. 

5. Kiểm thử tự động các quy tắc nghiệp vụ quan trọng trên cơ sở dữ liệu PostgreSQL thật. 

# **5. Bố cục của đồ án** 

Ngoài phần Mở đầu và Tài liệu tham khảo, đồ án gồm năm chương:

<!-- Original PDF page 16; printed page 3 -->

![Original page 16](../images/introduction_p014-016/page_016.png)

- Chương 1. Tổng quan về bài toán quản lý phòng tập gym: giới thiệu bài toán, các quy trình nghiệp vụ, khảo sát các hệ thống tương tự và đề xuất hướng xây dựng hệ thống. 

- Chương 2. Cơ sở lý thuyết và công nghệ sử dụng: trình bày các công nghệ được dùng, lý do lựa chọn và vai trò của từng công nghệ trong hệ thống. 

- Chương 3. Phân tích và thiết kế hệ thống: trình bày yêu cầu, use case, kiến trúc, lớp thực thể, cơ sở dữ liệu, lớp thiết kế và biểu đồ tuần tự của các chức năng chính. 

- Chương 4. Cài đặt và kiểm thử: trình bày môi trường, kết quả cài đặt, giao diện, kết quả kiểm thử và đánh giá thành phần AI. 

- Chương 5. Kết luận: tổng kết kết quả so với mục tiêu, các hạn chế và hướng phát triển.

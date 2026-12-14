# Introduction

Source: `C3_DoAnTotNghiep_D22CNPM06_r1.pdf`; original PDF pages 22–25.

<!-- Original PDF page 22; printed page 1 -->

![Original page 22](../images/introduction_p022-025/page_022.png)

# **MỞ ĐẦU** 

## **1. Lý do chọn đề tài** 

Nhóm nghiên cứu do giảng viên hướng dẫn chủ trì giải bài toán chọn bộ tách sóng thích nghi bằng học tăng cường. Đây là một bài toán ra quyết định: với mỗi gói tin, máy thu phải chọn một trong nhiều bộ tách sóng có chất lượng và chi phí tính toán khác nhau, chỉ dựa trên những gì nó quan sát được. Bài toán được xét cho hệ thống nhiều đầu vào nhiều đầu ra (MIMO) dùng bộ chuyển đổi tương tự số (ADC) 1 bit khi thông tin trạng thái kênh (CSI) không hoàn hảo. Kết quả nghiên cứu nằm trong ba bài báo. Bài QPSK (ASIANComNet 2026) là bài hội nghị quốc tế dùng điều chế khoá dịch pha bốn trạng thái (QPSK) [1]. Bài RIVF (IEEE RIVF 2026) dùng điều chế khoá dịch pha hai trạng thái (BPSK) và là bài hội nghị quốc tế đã được chấp nhận trình bày [2]. Bài JWCN đăng trên tạp chí Journal on Wireless Communications and Networking, trước đây mang tên EURASIP Journal on Wireless Communications and Networking [3]. 

Các kết quả trên được tạo ra bằng mã nghiên cứu chạy theo lô từ dòng lệnh. Mỗi bài báo nằm trên một nhánh mã riêng, và số liệu của từng bảng, từng hình nằm trong các tệp kết quả rời. Cách làm này đủ cho việc viết bài báo nhưng gây bốn khó khăn khi cần trình bày và kiểm chứng kết quả. Thứ nhất, nhóm nghiên cứu không thể chạy lại một kịch bản trước hội đồng hay người xem trong vài phút. Thứ hai, việc đối chiếu một con số của hệ thống với con số in trong bài báo đòi hỏi người làm phải tự tìm tệp, tự tính và tự ghi lại nguồn. Thứ ba, chính kết quả của bài QPSK cho thấy chỉ số máy thu quan sát được có thể rất khác chỉ số thật. Theo số in trong bài, ở kênh đô thị vi mô có tầm nhìn thẳng (UMi LOS) với phương sai sai số CSI σ²ₑ = 0,1, tác tử đề xuất có tỉ lệ syndrome bằng không (SCR) là 73,2 %. Tỉ lệ gói đúng thật (TPS) của tác tử này chỉ là 0,6 % [1]. Một công cụ trình bày chỉ hiện chỉ số quan sát được sẽ dẫn người xem đến kết luận sai. Thứ tư, mỗi tác tử cần khoảng một giờ huấn luyện cho một seed, quá dài để chạy trong một buổi trình bày. 

Nhìn từ ngành Công nghệ phần mềm, đây là một bài toán phần mềm. Các khó khăn trên đòi hỏi một hệ thống web để cấu hình, chạy, so sánh, tái lập và trình diễn các kết quả học tăng cường nói trên, với số liệu truy được về nguồn. Đồ án xây dựng hệ thống mô phỏng đó, đặt tên là MIMO-RL Lab. Trong đồ án, hệ thống phần mềm là sản phẩm chính. Các kết quả nghiên cứu là dữ liệu và tình huống kiểm chứng cho hệ thống.

<!-- Original PDF page 23; printed page 2 -->

![Original page 23](../images/introduction_p022-025/page_023.png)

# **2. Mục tiêu của đồ án** 

Đồ án đặt năm mục tiêu. Mỗi mục tiêu gắn với yêu cầu ở Chương 3 và bằng chứng đánh giá ở Chương 5: 

- **O1.** Xây dựng một hệ thống chung chạy được thí nghiệm của hai bài báo theo cơ chế plugin. Mỗi bài báo được thêm bằng một gói tầng lõi mô phỏng và một đặc tả bài báo, dùng lại khung giao diện chung. Chỉ các bảng, hình tái lập có dạng riêng mới cần thành phần hiển thị riêng. 

- **O2.** Cung cấp ba màn hình trình diễn D1 (Experiment Lab), D2 (Arena) và D3 (Reproduce) chạy trực tiếp, với kết quả hiển thị dần theo từng gói tin. Theo các yêu cầu ở Chương 3, điểm dữ liệu đầu tiên phải xuất hiện dưới 3 giây (NFR-PERF-01). Một lần chạy trình diễn (≤ 3.000 gói) phải xong dưới 60 giây (NFR-PERF-02). Mỗi kịch bản trình diễn không quá 3 thao tác chuột và 3 phút (NFR-USE-01). 

- **O3.** Tái lập các bảng và hình chính của hai bài báo, đặt số liệu do hệ thống tạo ra cạnh số liệu in trong bài báo và ghi rõ nguồn gốc của từng số. 

- **O4.** Cho phép vận hành toàn bộ hệ thống bằng một lệnh, chạy được khi không có Internet sau lần cài đặt đầu, và có bộ kiểm thử tự động. 

- **O5.** Trình bày số liệu trung thực: chỉ số quan sát được tại máy thu luôn được hiển thị cạnh chỉ số thật. 

# **3. Đối tượng và phạm vi** 

Đồ án có hai đối tượng. Đối tượng thứ nhất là quy trình chạy, so sánh, tái lập và trình diễn kết quả của phương pháp chọn bộ tách sóng bằng học tăng cường cho MIMO 1 bit. Đối tượng thứ hai là hệ thống phần mềm hỗ trợ quy trình đó. 

Phạm vi của hệ thống gồm: 

- Hai bài báo hội nghị: bài QPSK là bài mặc định, bài RIVF là bài thứ hai. Bài JWCN mở rộng hướng huấn luyện với phần thưởng đã kiểm chứng cho cấu hình QPSK. Bài này được nêu như một kết quả nghiên cứu nhưng chưa được tích hợp thành một bài báo riêng trong hệ thống. 

- Chỉ suy luận: tác tử được huấn luyện bằng dòng lệnh rồi đăng ký vào kho tác tử. Giao diện không huấn luyện tác tử. 

- Một người dùng, chạy cục bộ trên máy của nhóm hoặc trong Docker. Hệ thống không có đăng nhập, phân quyền hay triển khai trên đám mây.

<!-- Original PDF page 24; printed page 3 -->

![Original page 24](../images/introduction_p022-025/page_024.png)

Hệ thống kế thừa mã nghiên cứu của nhóm nghiên cứu do giảng viên hướng dẫn chủ trì, nơi hai sinh viên thực hiện đồ án tham gia. Tầng lõi mô phỏng của bài QPSK được viết lại trong kho mã của hệ thống dựa trên mã nghiên cứu. Tầng lõi của bài RIVF là runner (chương trình chạy thí nghiệm) đã đóng băng của bài RIVF, chỉ đổi tên gói. Các tác tử trong kho được huấn luyện lại trong hệ thống, không phải các tác tử gốc của bài báo. 

Phương pháp, kết quả nghiên cứu và một phiên bản trước của MIMO-RL Lab đã được trình bày trong báo cáo đề tài nghiên cứu khoa học sinh viên của nhóm [4]. Đồ án trình bày hệ thống theo quy trình phát triển phần mềm, từ yêu cầu, thiết kế, cài đặt đến kiểm thử và đánh giá. Sau báo cáo đó, phiên bản mô tả trong đồ án có thêm các thay đổi sau. Ba tác tử QPSK được huấn luyện lại với hệ số chiết khấu γ = 0, và dữ liệu tham chiếu của bài QPSK được sinh lại. Bảy điểm lệch so với đặc tả được sửa (Mục 4.4.3), và giao diện có thêm chế độ màu sáng (Mục 4.4.1). Hệ thống cũng được kiểm chứng theo từng yêu cầu của SRS v1.0 và phụ lục v2 (Bảng 5.8, 5.9). 

# **4. Phương pháp thực hiện** 

Đồ án đi theo quy trình phát triển phần mềm từ yêu cầu đến đánh giá: 

- Khảo sát quy trình nghiên cứu hiện có và các công cụ mô phỏng, học tăng cường, theo dõi thí nghiệm và dựng giao diện web sẵn có để xác định khoảng trống. 

- Đặc tả yêu cầu chức năng và phi chức năng có mã định danh, xuất phát từ những gì ba màn hình trình diễn và hai bài báo đòi hỏi. 

- Thiết kế kiến trúc ba tầng (tầng lõi mô phỏng, tầng dịch vụ, tầng giao diện) với cơ chế plugin cho từng bài báo. 

- Cài đặt bằng Python (FastAPI, PyTorch, Stable-Baselines3) cho phía máy chủ và React, TypeScript, Ant Design cho giao diện, đóng gói bằng Docker Compose. 

- Kiểm thử tự động tầng lõi và tầng dịch vụ, kiểm thử khói giao diện. Đánh giá tính đúng bằng cách đối chiếu số liệu tái lập với số liệu của bài báo. Đo thời gian chạy của các tác vụ trình diễn. 

# **5. Sản phẩm của đồ án** 

Sản phẩm của đồ án gồm:

<!-- Original PDF page 25; printed page 4 -->

![Original page 25](../images/introduction_p022-025/page_025.png)

- Hệ thống MIMO-RL Lab: mã nguồn tầng lõi, tầng dịch vụ và tầng giao diện, bảy màn hình và hai plugin bài báo. Đi kèm hệ thống là kho mười hai tác tử đã huấn luyện, gồm ba tác tử DQN-T8 dùng mạng Q sâu (DQN) cho bài QPSK và chín tác tử cho bài RIVF, cùng dữ liệu tham chiếu của hai bài báo và cấu hình Docker Compose. 

- Tài liệu kỹ thuật: đặc tả yêu cầu, tài liệu kiến trúc, hợp đồng giao diện lập trình, hướng dẫn sử dụng và kịch bản trình diễn. 

- Bộ kiểm thử tự động, công cụ kiểm thử khói và video trình diễn dự phòng. 

- Kết quả của hai bài báo hội nghị (bài QPSK, bài RIVF) được hệ thống mô phỏng và tái lập. Ba công trình của nhóm nghiên cứu được liệt kê ở Phụ lục A. 

# **6. Bố cục của đồ án** 

Đồ án gồm phần Mở đầu, năm chương và phần “Kết luận và hướng phát triển”, với nội dung các chương như sau: 

- Chương 1 khảo sát bối cảnh, bài toán nghiệp vụ và các công cụ hiện có, từ đó phát biểu bài toán phần mềm. 

- Chương 2 trình bày cơ sở lý thuyết cần cho việc hiểu hệ thống (MIMO 1 bit, bộ tách sóng, học tăng cường) và các công nghệ được sử dụng. 

- Chương 3 phân tích yêu cầu và thiết kế hệ thống: ca sử dụng, yêu cầu chức năng và phi chức năng, kiến trúc, dịch vụ chạy thí nghiệm, giao diện lập trình, dữ liệu và giao diện người dùng. 

- Chương 4 trình bày cài đặt từng tầng, đóng gói, triển khai và kịch bản trình diễn. 

- Chương 5 trình bày kế hoạch và kết quả kiểm thử, đánh giá tính đúng của kết quả tái lập, hiệu năng và các hạn chế. 

Phụ lục A đến E lần lượt liệt kê công trình của nhóm nghiên cứu, hướng dẫn cài đặt và chạy hệ thống, đặc tả bảy ca sử dụng còn lại, cấu trúc tệp artifact, trạng thái 13 mục tiêu tái lập và nguồn của các số liệu chính. 

Trong quyển, “nhóm” chỉ hai sinh viên thực hiện đồ án; nhóm của giảng viên hướng dẫn luôn được gọi là “nhóm nghiên cứu”. Một số thuật ngữ giữ nguyên tiếng Anh như trong mã nguồn: plugin (gói mở rộng cho một bài báo), worker (tiến trình nền chạy tác vụ), frame (gói dữ liệu trong luồng kết quả), telemetry (luồng kết quả gửi dần khi chạy), artifact (tệp JSON kết quả của một lần chạy), checkpoint (tệp trọng số tác tử) và seed (giá trị khởi tạo bộ sinh số ngẫu nhiên).

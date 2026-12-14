# Complete Chapter 1

Source: `E3_DATN_Coded_MIMO_LDPC_r1.pdf`; original PDF pages 13–15.

<!-- Original PDF page 13; printed page 2 -->

![Original page 13](../images/chapter_1_p013-015/page_013.png)

# **CHƯƠNG 1** 

# **TỔNG QUAN** 

## **1.1. Đặt vấn đề** 

Một phép mô phỏng hệthống truyền thông cần xác định các giảthiết của đường truyền, cách mã hóa và cách xửlý ởbộthu. Với hệthống MIMO (Multiple-Input MultipleOutput) dùng mã LDPC (Low-Density Parity-Check), các lựa chọn gồm sốluồng phát, sốanten thu, mô hình kênh, cấu trúc mã và sốvòng giải mã. Các lựa chọn được ghi cùng kết quảđểngười đọc có thểgiải thích tỷlệlỗi theo tỷsốnăng lượng bit trên mật độphổ công suất nhiễu 𝐸𝑏/𝑁0. 

Điểm xuất phát của đồán là bộchương trình mô phỏng Coded MIMO–LDPC chạy bằng dòng lệnh. Đểtạo một lượt chạy từbộchương trình này, người dùng cần chuẩn bị môi trường Python, chọn cấu hình hợp lệvà tìm kết quảtrong các tệp đầu ra. Khi khảo sát nhiều cấu hình, người thực hiện còn phải lưu phiên bản bộtính toán và cách sinh mẫu của từng lượt. Chẳng hạn, hai đường tỷlệlỗi theo 𝐸𝑏/𝑁0 có thểdùng sốvòng giải mã, sốkhung hoặc mẫu kênh khác nhau. Hình vẽvà giá trịkhởi tạo bộsinh sốngẫu nhiên (seed) riêng lẻchưa đủđểgiải thích chênh lệch giữa hai đường. 

Đồán hướng đến việc tổchức các bước đó trên trình duyệt. Sinh viên có thểdùng cấu hình mẫu và quan sát quá trình xửlý một khung. Người nghiên cứu có thểmởlại cấu hình, sốđếm và thông tin nguồn của lượt mô phỏng đểđối chiếu. Thời gian mô phỏng phụthuộc vào cấu hình và điều kiện dừng. Với lượt quét có dữliệu đã lưu, hệthống dùng lại các điểm hoàn thành và tiếp tục điểm dởkhi checkpoint hợp lệ. 

## **1.2. Mục tiêu đềtài** 

Đềtài xây dựng một nền tảng Web đểcấu hình, thực thi và phân tích thí nghiệm Coded MIMO–LDPC. Nền tảng phục vụba nhóm thao tác. 

- **Thiết lập và theo dõi mô phỏng.** Người dùng chọn cấu hình mẫu hoặc nhập các tổ hợp tham sốđược bộkiểm tra cấu hình hỗtrợ. Tiến trình xửlý nền (worker) thực thi tác vụvà ghi tiến độđểtrình duyệt theo dõi. 

- **Quan sát và phân tích.** Nền tảng trình bày vết xửlý một khung, bảng và biểu đồ quét tỷlệlỗi, đặc tính truyền thông tin của bộtách sóng (Detector EXIT) và quỹđạo hội tụtrên protograph (PEXIT). 

- **Lưu, chạy lại và so sánh.** Mỗi tác vụlưu cấu hình và thông tin nguồn tính toán. Lượt quét BER/FER lưu thêm seed thực tế, chếđộkênh, giao thức lấy mẫu, sốlỗi và sốmẫu theo từng điểm. Người dùng có thểmởlại hoặc xuất kết quả. Phép chồng đường tỷlệlỗi bit (BER) và tỷlệlỗi khung (FER) yêu cầu cấu hình tương thích, cùng sốkhung và cùng chuỗi mẫu tại các điểm tham gia. Đối chiếu trực tiếp từng cặp tỷlệlỗi được thực hiện tại các mức 𝐸𝑏/𝑁0 chung.

<!-- Original PDF page 14; printed page 3 -->

![Original page 14](../images/chapter_1_p013-015/page_014.png)

# **1.3. Phạm vi đềtài** 

Mô hình mô phỏng dùng điều chếBPSK (Binary Phase-Shift Keying), kênh Rayleigh, mã BJ2 dạng protograph và bộchuyển đổi tương tự–số(ADC) một bit trên mỗi nhánh thực và ảo. Các tổhợp khảdụng được kiểm theo từng loại tác vụvà phiên bản bộmô phỏng. PEXIT trên kênh BPSK với nhiễu Gauss trắng cộng (AWGN) nhận thêm ma trận Regular và ma trận cơ sởtựnhập. 

Phía thu có ba cấu hình tích hợp sẵn gồm MMSE/AQNM một lượt, Joint BP tham chiếu và MMSE/AQNM Turbo. MMSE/AQNM kết hợp tiêu chí sai sốbình phương trung bình tối thiểu với mô hình nhiễu cộng do lượng tửhóa. BP là phương pháp giải mã lan truyền niềm tin. Phép quét ghi BER và FER trên các vịtrí bit thông tin. Detector EXIT đo đặc tính của bộtách sóng MMSE/AQNM trong mô hình MIMO lượng tửhóa. PEXIT đánh giá hội tụcủa mã theo mô hình kênh riêng. 

Bài báo PEXIT-NN [2] có Phạm Xuân Quý, thành viên thực hiện đồán, là đồng tác giả. Công trình đó dùng hàm truyền thông tin của mạng nơ-ron đểhỗtrợthiết kế mã cho MIMO lượng tửhóa. Đồán tham khảo mô hình truyền thông, họmã và phương pháp phân tích, đồng thời xây dựng nền tảng Web cho các bộthu và công cụtrình bày tại Chương 2. Mô hình học và quy trình tìm kiếm mã của bài báo nằm ngoài phạm vi triển khai Web. Tài liệu nhóm sửdụng là bản cuối dùng báo cáo hội nghị. Tên kỷyếu, sốtrang xuất bản và DOI của bản hội nghịchưa được xác minh. 

# **1.3.1. Nguồn gốc và đóng góp của nhóm** 

Bộthuật toán ban đầu được sao chép từdựán turbo-nn-ldpc ngày 30/09/2026. Hồsơ bàn giao ghi commit nền 9e77e2e và mã băm từng tệp của bản sao thực tế, gồm cảtệp đang sửa tại thời điểm sao chép. Bảng 1.1 ghi phần sửdụng lại và phần nhóm hiện thực. 

_Bảng 1.1. Nguồn gốc và đóng góp theo thành phần_ 

<table><tr><th>Thành phần</th><th>Nguồn và phần kếthừa</th><th>Đóng góp trong đồán</th></tr><tr><td>Mô hình và mã<br/>LDPC</td><td>Lõi mã hóa, đồthịmã, kênh và<br/>ADC từbộbàn giao. Bài<br/>PEXIT-NN cung cấp bối cảnh<br/>nghiên cứu cho mô hình<br/>MIMO lượng tửhóa.</td><td>Chuẩn hóa cấu hình cho Web, bổsung<br/>tùy chọn biến thiên kênh và lưu thông tin<br/>nguồn mẫu đểđối chiếu các lượt mô<br/>phỏng.</td></tr><tr><td>Bộthu</td><td>Dùng lại các khối<br/>MMSE/AQNM, BP và lịch<br/>Joint BP của bộchương trình<br/>tham chiếu, gồm quy ước phản<br/>hồi của Joint BP.</td><td>Hiện thực lịch MMSE/AQNM một lượt<br/>kết hợp BP và lịch Turbo trên các khối<br/>tính toán sẵn có. Tích hợp cảba bộthu<br/>qua lớp thích ứng.</td></tr><tr><td>Detector EXIT</td><td>Dùng bộtách sóng<br/>MMSE/AQNM kếthừa đểtạo<br/>LLR.</td><td>Hiện thực tác vụlấy mẫu, điều khiển lưới<br/>𝐸𝑏/𝑁0 và 𝐼𝐴, tính và ghi kết quảđểhiển<br/>thịđường hoặc bềmặt EXIT.</td></tr></table>

<!-- Original PDF page 15; printed page 4 -->

![Original page 15](../images/chapter_1_p013-015/page_015.png)

<table><tr><th>Thành phần</th><th>Nguồn và phần kếthừa</th><th>Đóng góp trong đồán</th></tr><tr><td>PEXIT</td><td>Dựa trên lõi PEXIT<br/>BPSK–AWGN của bộbàn<br/>giao, dùng hàm 𝐽và quy tắc<br/>cập nhật trên protograph.</td><td>Tích hợp bộkiểm tra đầu vào, dò ngưỡng<br/>trong khoảng cho trước, trảtrạng thái ở<br/>biên và lưu quỹđạo hội tụ. Mục 5.1.3<br/>trình bày phép đối chiếu.</td></tr><tr><td>Checkpoint và<br/>chạy tiếp</td><td>Bộthuật toán bàn giao cung<br/>cấp các phép tính theo khung.</td><td>Hiện thực lưu điểm hoàn thành, trạng thái<br/>đang tính và thông tin mẫu đểtiếp tục tác<br/>vụđủđiều kiện. Hai ca vận hành được<br/>kiểm ởMục 5.3.</td></tr><tr><td>Nền tảng và<br/>GKE</td><td>Sửdụng các thư viện và dịch<br/>vụliệt kê ởChương 4.</td><td>Xây dựng giao diện, API, worker, lưu trữ<br/>và chức năng quản lý thí nghiệm. Cấu<br/>hình GKE và thực hiện các ca đánh giá hệ<br/>thống.</td></tr></table>

_Nguồn: Hồsơ sao chép thuật toán, mã nguồn và hồsơ triển khai của nhóm._ 

Hồsơ kỹthuật kèm mã nguồn gồm `docs/algorithms/SOURCE_PROVENANCE.md` và `docs/algorithms/copy-manifest.json` . Tài sản mô hình nơ-ron bàn giao được giữđểtham khảo. Checkpoint tác vụtrong bảng là điểm lưu trạng thái thí nghiệm của nền tảng.

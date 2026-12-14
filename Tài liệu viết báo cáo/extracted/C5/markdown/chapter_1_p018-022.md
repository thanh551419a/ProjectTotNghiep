# Complete Chapter 1

Source: `C5_DoAnTotNghiep_r1.pdf`; original PDF pages 18–22.

<!-- Original PDF page 18; printed page 18 -->

![Original page 18](../images/chapter_1_p018-022/page_018.png)

# **CHƯƠNG 1. KHẢO SÁT BÀI TOÁN VÀ CÁC GIẢI PHÁP HIỆN CÓ** 

Chương này nêu bài toán mà đồán giải quyết ởhai phần, hạtầng chạy hệthống và mô-đun AI, rồi điểm qua các cách giải quyết hiện có đểxác định phần việc của đồán. 

## **1.1. Hệthống Fakebook** 

Fakebook là mạng xã hội do nhóm xây dựng. Người dùng truy cập qua giao diện web dạng ứng dụng một trang, viết bằng Angular. Phần xửlý phía sau gồm bảy dịch vụ Java: account, community, content, moderation, notification, search và social-graph. Các dịch vụtrao đổi sựkiện với nhau qua Kafka, lưu dữliệu trong PostgreSQL và Elasticsearch, lưu ảnh trong S3; người dùng đăng nhập qua Amazon Cognito (mục 3.3). 

Trước khi có mô-đun AI, service moderation của backend chỉxửlý báo cáo thủ công, và bảng tin trảbài theo thứtựthời gian. Hai điểm này là xuất phát điểm của bài toán ởmục 1.3. 

## **1.2. Bài toán hạtầng** 

Đểbảy dịch vụcùng cơ sởdữliệu, hệthống truyền sựkiện và máy chủtìm kiếm phục vụđược người dùng thật, hệthống cần một môi trường production. Phần hạtầng của đồán dựng môi trường đó trên AWS. Thiết kếởChương 3 hướng tới các yêu cầu sau: 

- Chạy các dịch vụdạng container, cập nhật được từng dịch vụmà không dừng cảhệthống. 

- Tầng dữliệu và các dịch vụkhông có đường vào trực tiếp từInternet; mọi yêu cầu đi qua một điểm tiếp nhận có mã hóa và tường lửa web. 

- Hệthống vẫn phục vụkhi một vùng sẵn sàng (AZ) gặp sựcố. 

- Toàn bộtài nguyên được mô tảbằng mã; mỗi thay đổi được xem trước và được duyệt trước khi áp dụng. 

Các yêu cầu này là phần hạtầng của các yêu cầu phi chức năng ởBảng 3.17. Bảng 3.17 đặt yêu cầu ởmức ứng dụng: sựkiện không mất, không trùng và đúng thứtự(RNF1 đến RNF4), một service ngừng hoạt động không kéo theo service khác (RNF5), chỉ người đã đăng nhập mới gọi được API (RNF14). Các yêu cầu đó chỉgiữđược khi chạy thật nếu hạtầng đáp ứng: RNF1 đến RNF4 dựa vào Kafka do Amazon MSK cung cấp, RNF5 cần mỗi service chạy độc lập trong cụm, và RNF14 cần APISIX là đường vào

<!-- Original PDF page 19; printed page 19 -->

![Original page 19](../images/chapter_1_p018-022/page_019.png)

duy nhất tới các service, vì các service tin header X-User-Id do APISIX gắn vào. Yêu cầu thứhai ởtrên bảo đảm điều kiện cuối cùng này. 

# **1.3. Bài toán của mô-đun AI** 

Mô-đun AI giải quyết hai chức năng nêu ởphần Mởđầu: kiểm duyệt nội dung (mục 1.3.1) và xếp hạng bảng tin (mục 1.3.2). 

## **_1.3.1. Bài toán và cách đánh giá_** 

Mô-đun kiểm duyệt nhận một đoạn văn bản tiếng Việt (bình luận hoặc bài viết) và trảvềxác suất đoạn văn bản đó độc hại. Mô hình chỉphân hai lớp: _sạch_ và _độc hại_ . Việc tách _xúc phạm_ (OFFENSIVE) với _thù ghét_ (HATE) và chọn hành động xửlý do bộluật và người duyệt đảm nhận, trình bày ởmục 3.11. Đồán chọn hai lớp vì hai lý do. Thứ nhất, dữliệu PTIT gần như không có câu thù ghét: gold vòng 1 không có câu HATE nào, và đợt gán nhãn đểhuấn luyện chỉcó 5 câu HATE trong 613 câu. Sốcâu này quá ít để huấn luyện hay đánh giá một lớp riêng. Thứhai, nhầm lẫn ởmức HATE có hậu quảnặng hơn, nên quyết định này được giao cho bộluật, nơi mỗi quy tắc được viết rõ ràng, và cho người duyệt, thay vì đểmô hình tựquyết. 

Xác suất đầu ra phải _được hiệu chỉnh_ : một bình luận được chấm 0,8 thì khoảng 80% các bình luận cùng mức điểm thực sựđộc hại. Yêu cầu này đến từcách dùng điểm ởmục 3.11: service so điểm với hai ngưỡng cốđịnh đểchọn vùng xửlý, nên một mô hình xếp hạng tốt nhưng điểm lệch sẽlàm các ngưỡng mất nghĩa. 

Các chỉsốđược báo cáo: 

- **Accuracy** và **Macro-F1** , tức trung bình F1 của hai lớp, bỏqua lớp vắng mặt trong tập đánh giá. 

- **Precision và recall của lớp độc hại** tại ngưỡng 0,5. 

- **PR-AUC** của lớp độc hại (diện tích dưới đường precision–recall). Chỉsốnày không phụthuộc ngưỡng và vẫn có nghĩa khi lớp độc hại rất hiếm, như trên dữ liệu PTIT ởmục 5.6. 

- **ECE** (Expected Calibration Error): sai khác trung bình có trọng sốgiữa độtin cậy và tỉlệđúng trên 10 khoảng điểm đều nhau. 

- **NLL** (negative log-likelihood) và **điểm Brier** , dùng thêm khi so trước và sau hiệu chỉnh. 

Phần đánh giá mô hình (mục 5.4 đến 5.9) dùng hai loại tập đánh giá. Tập test của ViHOS cùng nguồn với dữliệu huấn luyện. Các bộ _gold_ PTIT là bình luận thật, được

<!-- Original PDF page 20; printed page 20 -->

![Original page 20](../images/chapter_1_p018-022/page_020.png)

hai người gán nhãn độc lập (mục 4.11.3), nên đo được hiệu năng khi mô hình gặp miền dữliệu khác. 

# **_1.3.2. Bài toán và giới hạn vềdữliệu_** 

Bảng tin cần sắp các bài viết ứng viên cho từng người xem, sao cho bài người đó có khảnăng tương tác cao đứng trước. Đầu vào của bài toán là một người xem và một danh sách bài ứng viên do backend chọn. Đầu ra là cùng danh sách đó theo thứtựmới, sau khi đã loại hoặc hạhạng các bài bịkiểm duyệt. 

Khó khăn chính là dữliệu. Nền tảng của nhóm chưa có người dùng thật, nên không có log hiển thịvà tương tác đểhuấn luyện hay đánh giá. Đồán xửlý theo ba bước: 

1. Xây một bộsinh dữliệu **MÔ PHỎNG** đểphát triển và so sánh các cách xếp hạng (mục 4.15, 5.11). 

2. Từmô phỏng, chọn một heuristic đơn giản cho chếđộchạy thật, dùng được khi nền tảng chỉcó ít tín hiệu (mục 5.12). 

3. Kiểm tra heuristic đó trên một bộlog thật công khai của nền tảng khác, KuaiRand-Pure (mục 5.13). 

Đồán không bỏphần đánh giá xếp hạng, vì dù nền tảng chưa có người dùng thật, module xếp hạng vẫn cần được phát triển và kiểm thửtrước khi có người dùng. Dữliệu mô phỏng đáp ứng nhu cầu đó. KuaiRand-Pure được chọn làm log thật đểkiểm tra vì hai lý do. Thứnhất, bộnày có các tín hiệu tương tựnhững gì nền tảng của nhóm ghi nhận: like, comment, click và thời gian xem, nên ánh xạđược sang các tín hiệu mà heuristic live dùng. Thứhai, đây là log thật quy mô lớn: hơn một triệu dòng hiển thị trong hai giai đoạn dùng đểchọn tham sốvà kiểm tra (mục 5.13). 

Mọi sốđo trên dữliệu mô phỏng trong đồán được gắn nhãn MÔ PHỎNG. Các số này không phải bằng chứng vềhiệu quảvới người dùng thật. 

Các chỉsốdùng ởmục 5.11 đến 5.13, tính theo từng phiên rồi lấy trung bình trên các phiên có ít nhất một tương tác: 

- **NDCG@10** (chỉsốchính): đánh giá thứtựcủa 10 bài đầu, bài có tương tác ở vịtrí càng cao thì điểm càng cao; 

– **MRR** : nghịch đảo vịtrí của bài có tương tác đầu tiên.

<!-- Original PDF page 21; printed page 21 -->

![Original page 21](../images/chapter_1_p018-022/page_021.png)

# **1.4. Các giải pháp hiện có** 

## **_1.4.1. Chạy hệthống trên đám mây_** 

Có ba cách thường gặp đểchạy một hệthống nhiều dịch vụtrên AWS: tựcài phần mềm lên máy ảo EC2, dùng dịch vụcontainer của AWS là Amazon ECS, hoặc dùng Kubernetes được quản lý là Amazon EKS. Tầng dữliệu cũng có hai hướng: tựcài PostgreSQL, Kafka lên máy ảo, hoặc dùng dịch vụđược quản lý như Aurora, Amazon MSK, Amazon SQS. Tựcài cho toàn quyền cấu hình nhưng người vận hành phải tựlo sao lưu, vá lỗi và dựphòng; dịch vụđược quản lý chuyển các việc đó cho AWS. Đồán dùng dịch vụđược quản lý cho các thành phần chính, riêng Elasticsearch được cài lên máy EC2 (mục 3.8.4). Lý do chọn từng thành phần được nêu ởmục 2.8. 

Đồán không so sánh với kiến trúc của một mạng xã hội cụthể, vì các hệthống lớn chỉcông bốmột phần kiến trúc và chạy ởquy mô khác hẳn. Việc so sánh được đặt ởmức các lựa chọn vừa nêu. Với bảy dịch vụvà một nhóm nhỏvận hành, tựcài trên EC2 tốn nhiều công vận hành nhất; ECS đơn giản hơn nhưng gắn chặt với AWS; EKS cho phép dùng các công cụchung của Kubernetes như Helm và Gateway API, đổi lại phải quản lý thêm các thành phần nền trong cụm. 

## **_1.4.2. Kiểm duyệt nội dung_** 

Có ba cách kiểm duyệt văn bản thường gặp: 

- Kiểm duyệt thủcông theo báo cáo: nội dung chỉđược xem khi có người báo cáo, và quản trịviên quyết định từng trường hợp. Service moderation hiện có của backend làm theo cách này (mục 3.12). 

- Lọc theo từkhóa hoặc luật: chính xác khi luật khớp nhưng bỏsót nhiều. Trên test ViHOS, ba luật HATE của đồán có precision 0,9 nhưng recall chỉ0,011 (mục 3.11.2). 

- Mô hình học máy chấm điểm mọi nội dung mới: bao phủrộng hơn, nhưng cần dữliệu có nhãn và vẫn có thểnhầm. 

Đồán kết hợp cảba: mô hình chấm điểm mọi nội dung, bộluật xửlý những loại nội dung mô hình không nhận ra, và người duyệt quyết định các trường hợp nặng. Phần còn thiếu mà đồán bổsung là tầng chấm điểm tựđộng đứng trước quy trình thủcông đã có. 

## **_1.4.3. Xếp hạng bảng tin_** 

Bảng tin có thểsắp theo thứtựthời gian, theo một công thức đặt tay từcác tín hiệu như độmới và quan hệbạn bè, hoặc bằng mô hình học xếp hạng huấn luyện trên log

<!-- Original PDF page 22; printed page 22 -->

![Original page 22](../images/chapter_1_p018-022/page_022.png)

hiển thịvà tương tác [22]. Backend hiện trảbài theo thứtựthời gian. Học xếp hạng cần log tương tác, thứmà nền tảng chưa có (mục 1.3.2). Vì vậy đồán phát triển LambdaMART trên dữliệu mô phỏng và dùng một heuristic khi chạy thật (mục 5.11, 5.12). 

# **1.5. Kết luận chương** 

Đồán giải quyết hai phần của hệthống Fakebook: dựng môi trường production trên AWS cho bảy dịch vụ, và bổsung tầng kiểm duyệt tựđộng cùng chức năng xếp hạng bảng tin trong điều kiện chưa có người dùng thật. Chương 2 trình bày các công nghệvà phương pháp được dùng.

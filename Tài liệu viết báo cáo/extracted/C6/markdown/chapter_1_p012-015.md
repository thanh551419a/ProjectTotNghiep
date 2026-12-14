# Complete Chapter 1

Source: `C6_DATN_Visual_Search_Engine_r1.pdf`; original PDF pages 12–15.

<!-- Original PDF page 12; printed page 5 -->

![Original page 12](../images/chapter_1_p012-015/page_012.png)

# **CHƯƠNG 1. GIỚI THIỆU ĐỀ TÀI** 

## **1.1. Lý do chọn đề tài** 

Số lượng ảnh tăng theo các lần chụp, trao đổi và lưu trữ. Khi kho có nhiều tệp, việc mở từng ảnh để tìm lại mất thời gian, nhất là khi người dùng chỉ nhớ một phần nội dung cần tìm. 

Tên tệp thường phản ánh cách ảnh được tạo hoặc tải về. Trong nhiều tình huống, thông tin người dùng nhớ lại là một đối tượng, một khung cảnh hoặc một dòng chữ. Từng loại thông tin đó cần cách đối chiếu phù hợp. 

Từ nhu cầu đó, nhóm chọn đề tài “ Thiết kế công cụ lưu trữ và tìm kiếm hình ảnh thông minh”. Hệ thống cho phép người dùng đưa ảnh mẫu, nhập mô tả hoặc gõ chữ nhìn thấy trong ảnh để tra cứu kho dữ liệu. 

Đề tài đặt bài toán tìm kiếm trong toàn bộ quy trình sử dụng, từ tải tệp và theo dõi lập chỉ mục đến xem kết quả. Cách tiếp cận này cho phép kiểm thử đồng thời khả năng truy xuất của mô hình và sự phối hợp giữa các thành phần phần mềm. 

## **1.2. Mục tiêu và phạm vi** 

Mục tiêu chung của đồ án là xây dựng một hệ thống web quản lý và tìm kiếm ảnh theo nội dung. Người dùng có thể bắt đầu truy vấn từ thông tin họ thực sự nhớ về ảnh. 

Mục tiêu thứ nhất là tạo kho có thể tiếp nhận tệp theo lô, theo dõi trạng thái và đưa ảnh đã xử lý vào chỉ mục. Ba mục tiêu tiếp theo lần lượt là tìm bằng ảnh mẫu, mô tả và chữ trong ảnh. 

Mục tiêu bổ trợ là hoàn thiện thao tác tra cứu bằng phân trang, lịch sử, gợi ý và kết quả clip ngắn. Các biểu hiện cần kiểm tra đối với từng mục tiêu được trình bày ở Bảng 1.1. 

Việc đánh giá dựa trên các ca chức năng có đầu ra quan sát được, các truy vấn có đáp án xác định trước và số đo thời gian từ phía gửi yêu cầu. Phạm vi kết luận gắn với tập dữ liệu và môi trường đã chạy. 

Đối tượng của đồ án là hệ thống web lưu trữ và tìm kiếm trong kho ảnh do hệ thống quản lý. Phạm vi chính gồm tải ảnh theo lô, theo dõi lập chỉ mục, tìm bằng ảnh mẫu, tìm bằng mô tả tiếng Việt và tìm bằng chữ trong ảnh. Người dùng có thể tra lại lịch sử, mở chi tiết kết quả và tìm ảnh liên quan từ một ảnh đã có trong kho. 

Hệ thống cũng nhận GIF và MP4 H.264 ngắn theo giới hạn định dạng của API. Clip được biểu diễn bằng các khung hình lấy mẫu để đưa vào kết quả tìm theo ảnh hoặc mô tả. Tìm kiếm OCR trong phạm vi triển khai sử dụng chỉ mục văn bản của ảnh

<!-- Original PDF page 13; printed page 6 -->

![Original page 13](../images/chapter_1_p012-015/page_013.png)

tĩnh. Đồ án sử dụng mô hình có sẵn để suy luận, với trọng tâm là cách tích hợp mô hình, xây dựng chỉ mục và phục vụ truy vấn. 

Bảng 1.1. Đối chiếu mục tiêu và nội dung đánh giá 

<table><tr><th>Mục tiêu</th><th>Biểu hiện cần kiểm tra</th><th>Vị trí</th></tr><tr><td>Tạo kho có thể tìm kiếm</td><td>Ảnh tải theo lô có trạng thái cuối và truy<br/>xuất được sau xử lý.</td><td>6.1 và 6.5</td></tr><tr><td>Tìm bằng ảnh mẫu</td><td>Ảnh gốc được tìm lại sau biến đổi. Ảnh<br/>khác cùng nội dung được chấm riêng.</td><td>6.2</td></tr><tr><td>Tìm bằng mô tả</td><td>Kết quả đầu có ảnh đúng theo nhãn liên<br/>quan của câu mô tả tiếng Việt.</td><td>6.2 và 6.4</td></tr><tr><td>Tìm theo chữ</td><td>Ảnh có chứa văn bản mục tiêu xuất hiện<br/>khi gửi từ khóa OCR.</td><td>6.2 và 6.5</td></tr><tr><td>Hoàn thiện thao tác tra cứu</td><td>Lịch sử, phân trang, gợi ý và tìm clip theo<br/>khung hình hoạt động trong các ca kiểm<br/>thử.</td><td>6.1</td></tr></table>

# **1.3. Phương pháp thực hiện và bố cục báo cáo** 

Đồ án phân tích thao tác người dùng thành yêu cầu kiểm thử được, sau đó tách xử lý trực tiếp khi tìm kiếm khỏi xử lý nền khi lập chỉ mục. Giao diện web và Backend cung cấp luồng nghiệp vụ. AI Service tạo biểu diễn ảnh, văn bản và nhận dạng chữ. Indexing Service xử lý tác vụ nền và đồng bộ chỉ mục. 

Phương pháp đánh giá kết hợp kiểm thử chức năng qua API và giao diện với ba phép đo trên dữ liệu đã có đáp án. Tập truy vấn, quy tắc chấm và nhãn liên quan được lưu trước lần chạy đo. Độ trễ được quan sát tại máy gửi yêu cầu, còn chất lượng truy xuất được chấm trên thứ hạng trả về. 

**Bố cục báo cáo.** Chương 2 trình bày các khái niệm cần để đọc thiết kế. Chương 3 xác định tác nhân, yêu cầu và các luồng nghiệp vụ. Chương 4 trình bày kiến trúc, mô hình dữ liệu và các giao diện giữa thành phần. Chương 5 mô tả hiện thực và triển khai. Chương 6 trình bày phương pháp kiểm thử, kết quả và giới hạn. Chương 7 tổng hợp kết quả theo mục tiêu và hướng phát triển. 

# **1.4. Kịch bản sử dụng và câu hỏi đánh giá** 

Một người đã từng tải ảnh chuyến đi lên kho có thể nhớ ảnh theo ba cách. Người thứ nhất còn ảnh thu nhỏ trong đoạn chat. Người thứ hai nhớ cảnh có núi đá và sương. Người thứ ba nhớ một cụm chữ trên biển trong ảnh. Ba đầu vào này dẫn đến ba thao tác khác nhau trên ứng dụng và ba cách xác định một kết quả tốt.

<!-- Original PDF page 14; printed page 7 -->

![Original page 14](../images/chapter_1_p012-015/page_014.png)

Khi có ảnh thu nhỏ, dấu hiệu cần giữ là cấu trúc hình ảnh. Nén lại tệp có thể làm thay đổi hầu hết byte của ảnh mà cảnh vẫn dễ nhận ra. Kết quả mong đợi là ảnh gốc xuất hiện gần đầu. Nếu người dùng muốn tìm những ảnh khác cùng cảnh, ảnh đưa vào truy vấn cần được loại khỏi lần chấm để tránh trường hợp khớp chính nó. 

Khi người dùng nhập “núi đá có sương ở chân”, cụm “núi đá” và chi tiết “sương” cùng có ý nghĩa. Một ảnh chụp núi nắng rõ có thể giống ở chủ đề nhưng khác thuộc tính được nhắc tới. Vì vậy, đánh giá theo mô tả cần xem cả số lượng ảnh liên quan và thứ hạng của chúng. Một câu có thể có nhiều đáp án phù hợp. 

Khi người dùng nhớ “THƯ VIỆN MỞ CỬA”, mục tiêu là đối chiếu dòng chữ có thể đọc được. Ảnh chụp mặt tiền thư viện mà biển tên bị che không đáp ứng cùng nhu cầu này. Truy vấn cần đi qua văn bản EasyOCR đã nhận dạng và lập chỉ mục. Các trường hợp mất dấu, nhầm một ký tự hoặc ảnh nền rối tạo ra lỗi riêng của luồng này. 

Bảng 1.2. Cách xác định ảnh liên quan theo tình huống 

<table><tr><th>Đầu vào</th><th>Ảnh được coi là phù hợp</th><th>Bằng chứng</th></tr><tr><td>Ảnh mẫu đã nén hoặc cắt</td><td>Chính ảnh gốc trong kho</td><td>ID ảnh gốc và thứ hạng</td></tr><tr><td>Ảnh mẫu tìm cảnh tương tự</td><td>Ảnh khác có nội dung phù hợp</td><td>Danh sách nhãn, loại ảnh truy<br/>vấn</td></tr><tr><td>Câu mô tả</td><td>Ảnh có đối tượng hoặc thuộc tính<br/>theo câu</td><td>Danh sách nhiều đáp án</td></tr><tr><td>Cụm chữ</td><td>Ảnh có dòng chữ biết trước</td><td>Bản chép chuẩn và ID ảnh</td></tr></table>

Đồ án tập trung vào một kho tệp được đưa vào hệ thống qua ứng dụng web. Người dùng cần thao tác được với ảnh đã lưu, theo dõi đợt xử lý, đánh giá ảnh trả về và mở kết quả. Đối tượng minh họa là người dùng có một thư viện ảnh nhỏ, trong đó có ảnh tự nhiên, ảnh chứa chữ và một số clip ngắn. 

Đề tài triển khai việc tạo embedding bằng trọng số có sẵn. Phần công việc được thực hiện nằm ở chỗ chọn mô hình, đưa mô hình vào luồng tải và truy vấn, tổ chức các kho dữ liệu, đồng bộ chỉ mục và kiểm chứng trải nghiệm qua API. Luồng OCR dùng mô hình nhận dạng chữ riêng. Video được quy về tập khung hình phù hợp cho tìm theo nội dung, với mốc thời gian được giữ để trả về giao diện. 

Kết quả chức năng được xem ở ba tầng. Tầng một là dữ liệu và logic mô hình, nơi một ảnh hay câu mô tả được mã hóa và xếp hạng. Tầng hai là các giao tiếp giữa dịch vụ và kho, nơi cần kiểm tra lỗi, phân trang và độ nhất quán. Tầng ba là ứng dụng web, nơi trạng thái và kết quả phải đủ thông tin để người dùng quyết định bước tiếp theo. 

Việc so sánh ở tầng mô hình giữ cố định kho 100 ảnh và bộ câu hỏi đã chuẩn bị. Việc đo qua hệ thống dùng lại kho đó cùng các ảnh OCR và clip. Mỗi phép thử có quần thể và mẫu số riêng. Tốc độ của phép nhân ma trận trên 100 vector có ý nghĩa khác với thời gian phản hồi của API và thời gian chờ một tệp xuất hiện trong chỉ mục.

<!-- Original PDF page 15; printed page 8 -->

![Original page 15](../images/chapter_1_p012-015/page_015.png)

Bảng 1.3. Ý nghĩa của các tầng đo 

<table><tr><th>Tầng</th><th>Đầu ra cần quan sát</th><th>Chỉ số hoặc minh chứng</th></tr><tr><th>Mô hình</th><th>Thứ hạng ảnh theo câu hoặc ảnh<br/>mẫu</th><th>nDCG@5, Hit@5, Precision@5</th></tr><tr><td>Dịch vụ</td><td>Phản hồi và cập nhật qua nhiều<br/>kho</td><td>HTTP, thời gian, trạng thái, log</td></tr><tr><td>Ứng dụng</td><td>Người dùng thấy tiến độ và kết<br/>quả</td><td>Ảnh giao diện và ca kiểm thử</td></tr></table>

Một câu hỏi trọng tâm của đồ án là liệu mô hình đã triển khai có giữ được chất lượng truy xuất trên mô tả tiếng Việt ở chi phí CPU phù hợp với máy thử nghiệm hay không. Câu hỏi này được kiểm tra bằng cách giữ cố định kho ảnh, tiêu chí liên quan và thuật toán xếp hạng. Mỗi mô hình dùng chính bộ tiền xử lý của nó và được thực thi với cùng chế độ CPU. Kết quả đối chiếu được trình bày cùng chi phí mã hóa để giải thích lựa chọn kỹ thuật. 

Câu hỏi thứ hai là ảnh tải lên có thể tìm lại trong từng chế độ hay không. Một phản hồi upload thành công chỉ xác nhận bước gửi tệp. Tình trạng của bản ghi, kết quả worker và khả năng truy vấn được theo dõi qua những bước riêng. Việc nối mã dữ liệu đầu vào với UUID của API cho phép truy ngược một kết quả được chụp trên màn hình đến ảnh gốc và nhật ký xử lý. 

Câu hỏi thứ ba liên quan đến lỗi. Trong quá trình hoạt động, worker có thể chậm hoặc dừng tạm, ảnh có thể thiếu chữ và mô tả có thể mơ hồ. Báo cáo dùng các ca thử có điều kiện rõ để giải thích hệ thống quan sát được gì và đâu là giới hạn. Vì kết quả phụ thuộc môi trường, mọi suy luận về kho dữ liệu lớn hơn cần được xem là hướng phát triển. 

Bảng 1.4. Liên hệ câu hỏi, hiện vật và mục kết quả 

<table><tr><th>Câu hỏi</th><th>Hiện vật đối chiếu</th><th>Phần đánh giá</th></tr><tr><td>Chọn encoder nào cho tiếng<br/>Việt?</td><td>Trọng số đã ghim, nhãn và thứ<br/>hạng từng câu</td><td>Thực nghiệm ba mô hình ở<br/>Chương 6</td></tr><tr><td>Tệp đã xử lý có thể tìm lại?</td><td>UUID, trạng thái lô, kết quả ba<br/>API</td><td>Kiểm thử đầu cuối ở Chương 6</td></tr><tr><td>Lỗi xuất hiện ở bước nào?</td><td>Log, OCR thực nhận, truy vấn và<br/>thứ hạng</td><td>Phân tích tình huống và giới hạn</td></tr></table>

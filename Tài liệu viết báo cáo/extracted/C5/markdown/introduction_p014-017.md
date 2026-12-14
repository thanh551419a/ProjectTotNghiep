# Introduction

Source: `C5_DoAnTotNghiep_r1.pdf`; original PDF pages 14–17.

<!-- Original PDF page 14; printed page 14 -->

![Original page 14](../images/introduction_p014-017/page_014.png)

# **MỞĐẦU** 

## **Đặt vấn đề** 

Một mạng xã hội cần nhiều hơn mã nguồn của các chức năng: hệthống phải chạy ổn định cho người dùng thật, nội dung do người dùng đăng phải được kiểm soát, và bảng tin phải sắp bài hợp lý. Fakebook là mạng xã hội do nhóm xây dựng, gồm giao diện web và bảy dịch vụphía sau (mục 1.1). Đồán này trình bày hai phần của hệthống: hạtầng chạy Fakebook trên Amazon Web Services (AWS), và mô-đun trí tuệnhân tạo (AI) cho kiểm duyệt nội dung và xếp hạng bảng tin. 

## **Mục tiêu** 

Phần hạtầng có bốn mục tiêu, mỗi mục tiêu được kiểm tra ởChương 5 và đối chiếu ởmục 5.15: 

- H1. Mô tảtài nguyên AWS của môi trường prod bằng Terraform, trừvùng DNS công khai, token đăng ký runner và tham sốai/system-user-id được tạo thủcông (mục 4.5, 4.7.4, 4.17.5), chia thành các lớp có state riêng, sao cho dựng lại được môi trường từđầu theo một trình tựxác định (mục 4.1, 4.10). 

- H2. Đưa các thay đổi của hạtầng và ứng dụng qua CI/CD: thay đổi được kiểm tra và xem trước ởmerge request, chỉđược áp dụng từnhánh main sau khi có người duyệt, và pipeline chỉdùng quyền AWS tạm thời (mục 4.7, 4.9, 4.17.4). Riêng với dịch vụkiểm duyệt AI, nhóm lưu các tệp trọng sốPhoBERT bên ngoài kho mã do các tệp này có dung lượng lớn. Nhóm AI dựng image trên máy có sẵn trọng sốrồi đẩy image lên GitLab Container Registry. Pipeline chỉ sao chép image này sang Amazon ECR (mục 4.17.1). 

- H3. Hệthống vẫn phục vụkhi mất một trong hai AZ: các thành phần ởđường vào, cụm EKS và tầng dữliệu đều có bản chạy ởAZ còn lại (mục 3.9) <mark>; riêng ba thành phần của mô-đun AI chạy một pod mỗi thành phần nên nằm ngoài mục tiêu này (mục 4.17.2)</mark> . 

- H4. Cụm EKS và tầng dữliệu không có đường vào trực tiếp từInternet: mọi yêu cầu đi qua CloudFront và tường lửa web, tầng dữliệu chỉnhận kết nối từ pod hoặc từRDS Proxy (mục 3.5, 3.7, 3.8). 

Phần AI: các mục tiêu O1 đến O4 được nêu ởmục “Mục tiêu” của phần AI bên 

dưới.

<!-- Original PDF page 15; printed page 15 -->

![Original page 15](../images/introduction_p014-017/page_015.png)

# **Phạm vi** 

- Hạtầng: môi trường prod của Fakebook tại region ap-southeast-1, trên hai vùng sẵn sàng (mục 3.3.1). Phân tích yêu cầu và thiết kếchức năng của ứng dụng do đội phân tích thiết kếtrình bày ởChương 3. 

- AI: như mục “Phạm vi và giới hạn chung” của phần AI bên dưới. 

# **Cấu trúc đồán** 

- Chương 1 nêu bài toán của hệthống, của phần hạtầng và của mô-đun AI, cùng các cách giải quyết hiện có. 

- Chương 2 trình bày cơ sởlý thuyết và công nghệđược dùng, và lý do lựa chọn. 

- Chương 3 trình bày phân tích và thiết kế: phân tích yêu cầu, thiết kếcác service nghiệp vụ, cơ sởdữliệu, API và giao diện (mục 3.1, 3.2), thiết kếhạ tầng (mục 3.3 đến 3.9) và thiết kếmô-đun AI (mục 3.10 đến 3.12). 

- Chương 4 trình bày phần hiện thực: mã Terraform và quy trình CI/CD (mục 4.1 đến 4.10), dữliệu, mô hình và các service AI (mục 4.11 đến 4.16), và việc triển khai mô-đun AI lên hạtầng (mục 4.17). 

- Chương 5 trình bày kiểm thửvà đánh giá của hạtầng (mục 5.1 đến 5.3) và của mô-đun AI (mục 5.4 đến 5.14), rồi đối chiếu kết quảvới mục tiêu (mục 5.15). 

- Phần Kết luận tóm tắt kết quả, hạn chếvà hướng phát triển của từng phần. 

# **MỞĐẦU: PHẦN AI** 

## **_Bài toán_** 

Nền tảng mạng xã hội của nhóm cho phép người dùng đăng bài và bình luận. Hai chức năng của nền tảng cần đến học máy. 

- **Kiểm duyệt nội dung.** Backend của nhóm đã có một service kiểm duyệt, nhưng service này chỉxửlý thủcông: một nội dung chỉđược xem xét khi có người báo cáo, và quản trịviên quyết định từng trường hợp. Phần AI bổsung một tầng chấm điểm tựđộng cho mọi bài và bình luận mới, đểnội dung có dấu hiệu độc hại được hạthứhạng hoặc đưa tới người duyệt sớm hơn. 

- **Xếp hạng bảng tin.** Backend chọn các bài người xem được phép xem và trả vềtheo thứtựthời gian. Phần AI sắp lại thứtựcác bài trong mỗi trang, sao cho bài người xem có khảnăng tương tác cao đứng trước, đồng thời đẩy xuống các bài bịkiểm duyệt gắn cờ.

<!-- Original PDF page 16; printed page 16 -->

![Original page 16](../images/introduction_p014-017/page_016.png)

Hai chức năng có chung một khó khăn: nền tảng chưa có người dùng thật. Không có bình luận thật đã gán nhãn đểhuấn luyện bộkiểm duyệt, cũng không có log hiển thị và tương tác đểhuấn luyện bộxếp hạng. Các chương sau trình bày cách đồán xửlý khó khăn này. 

# **_Mục tiêu_** 

- **O1.** Xây dựng mô hình phân loại bình luận tiếng Việt độc hại, trảvềxác suất đã hiệu chỉnh, và đánh giá được trên bình luận thật ngoài miền huấn luyện. 

- **O2.** Đưa mô hình vào một pipeline kiểm duyệt chạy được như một service: quyết định theo vùng tin cậy, có bộluật, có người duyệt, chịu được lỗi của mô hình, và có vòng phản hồi đểhuấn luyện lại. 

- **O3.** Xây dựng chức năng xếp hạng bảng tin và đánh giá được dù nền tảng chưa có người dùng thật. 

- **O4.** Nối hai chức năng trên vào hệthống của nhóm mà không phải sửa lớn mã của backend. 

# **_Hướng tiếp cận_** 

- **Kiểm duyệt (mục 3.10, 3.11, 4.11 đến 4.14, 5.4 đến 5.10).** Mô hình được huấn luyện trên bộdữliệu công khai ViHOS, so sánh một mô hình nền TFIDF với PhoBERT. Đểđo trên dữliệu gần với nền tảng, đồán lập bộgold từ một bộbình luận Facebook PTIT công khai (giấy phép CC BY-NC 4.0), do hai người gán nhãn độc lập. Xác suất của mô hình được hiệu chỉnh bằng temperature scaling, rồi được chuyển thành hành động theo thang ALLOW, LABEL, DEMOTE, REVIEW, REMOVE. Tựđộng gỡnội dung bịtắt: mọi quyết định gỡđều qua người. 

- **Bảng tin (mục 4.15, 4.16, 5.11 đến 5.13).** Đồán dùng một bộsinh dữliệu MÔ PHỎNG đểphát triển và so sánh LambdaMART với các baseline, chọn một heuristic đơn giản cho chếđộchạy thật, rồi kiểm tra heuristic đó trên log thật công khai KuaiRand-Pure. 

- **Tích hợp (mục 3.12, 5.14).** Một bộnối đọc sựkiện Kafka của backend và gọi hai service AI. Backend gọi service gợi ý đểsắp lại bảng tin, với thời hạn 300 ms và giữthứtựthời gian khi lỗi. 

# **_Phạm vi và giới hạn chung_** 

- Chỉkiểm duyệt văn bản tiếng Việt. Ảnh và video không được kiểm duyệt.

<!-- Original PDF page 17; printed page 17 -->

![Original page 17](../images/introduction_p014-017/page_017.png)

- Mô hình chỉphân hai lớp sạch và độc hại. Việc tách xúc phạm với thù ghét do bộluật và người duyệt đảm nhận. 

- Bộgold PTIT nhỏ: gold_test chỉcó 7 câu độc hại. Các sốđo trên gold vì vậy chỉmang tính định hướng. 

- Mọi kết quảxếp hạng trên dữliệu MÔ PHỎNG được gắn nhãn rõ và đểriêng, không được trình bày như kết quảtrên người dùng thật. 

- Một sốlần chạy do công cụAI thực hiện theo yêu cầu của sinh viên, và được ghi rõ ởtừng chương. 

# **_Cấu trúc phần AI_** 

- **Các mục 4.11, 4.12 và 5.4 đến 5.9 trình bày** dữliệu, mô hình phân loại, các thực nghiệm trên ViHOS và trên gold PTIT, và các cách thích nghi miền. 

- **Các mục 3.10, 3.11, 4.13, 4.14 và 5.10 trình bày** pipeline và service kiểm duyệt: thang hành động, bộluật, khảnăng chịu lỗi, hàng đợi người duyệt và vòng phản hồi. 

- **Các mục 1.3.2, 4.15, 4.16 và 5.11 đến 5.13 trình bày** chức năng xếp hạng bảng tin, các thực nghiệm trên dữliệu MÔ PHỎNG và trên log thật KuaiRand-Pure. 

- **Các mục 3.12 và 5.14 trình bày** cách nối hai service AI vào hệthống của nhóm và kết quảchạy thửcùng backend thật.

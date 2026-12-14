NHẬN XÉT CỦA GIẢNG VIÊN HƯỚNG DẪN

Điểm: Bằng chữ:

Hà Nội, ngày …… tháng …… năm ……

GIẢNG VIÊN HƯỚNG DẪN

Ký và ghi rõ họ tên

NHẬN XÉT CỦA GIẢNG VIÊN PHẢN BIỆN

Điểm: Bằng chữ:

Hà Nội, ngày …… tháng …… năm ……

GIẢNG VIÊN PHẢN BIỆN

Ký và ghi rõ họ tên

BẢN CAM ĐOAN

Nhóm chúng em cam đoan đồ án “Xây dựng game bóng chuyền 2D tích hợp bot AI học từ hành vi người chơi” là kết quả nghiên cứu, thiết kế và triển khai của nhóm dưới sự hướng dẫn của giảng viên hướng dẫn.

Các nội dung tham khảo, thuật toán, công nghệ và tài liệu của tác giả khác được sử dụng trong đồ án đều được ghi nguồn phù hợp. Các kết quả thực nghiệm, số liệu đánh giá và mô tả hiện trạng hệ thống được tổng hợp từ quá trình phát triển và kiểm thử dự án; nhóm không cố ý làm sai lệch hoặc trình bày kết quả chưa được kiểm chứng.

Nhóm chúng em chịu trách nhiệm về tính trung thực của nội dung báo cáo và chấp nhận các hình thức xử lý theo quy định của Học viện nếu có vi phạm.

Hà Nội, ngày …… tháng …… năm ……

NHÓM SINH VIÊN THỰC HIỆN ĐỒ ÁN

(Ký và ghi rõ họ tên)

LỜI CẢM ƠN

Trước hết, nhóm chúng em xin gửi lời cảm ơn chân thành và sâu sắc đến giảng viên hướng dẫn đã tận tình định hướng, góp ý chuyên môn và đồng hành cùng nhóm trong suốt quá trình thực hiện đồ án. Những nhận xét và chỉ dẫn quý báu của thầy cô đã giúp nhóm từng bước hoàn thiện phương pháp nghiên cứu, sản phẩm và báo cáo.

Nhóm chúng em xin trân trọng cảm ơn Ban Giám đốc Học viện Công nghệ Bưu chính Viễn thông, quý thầy cô và Khoa Công nghệ Thông tin đã tạo môi trường học tập thuận lợi, truyền đạt kiến thức và trang bị những kỹ năng cần thiết trong suốt quá trình học tập tại Học viện.

Nhóm cũng xin cảm ơn gia đình, bạn bè và các bạn học đã luôn động viên, chia sẻ kinh nghiệm và hỗ trợ nhóm trong quá trình nghiên cứu, xây dựng và kiểm thử hệ thống.

Mặc dù nhóm đã nghiêm túc và nỗ lực hoàn thiện đồ án, báo cáo khó tránh khỏi những thiếu sót. Nhóm chúng em kính mong nhận được những ý kiến đóng góp của quý thầy cô để sản phẩm và nội dung nghiên cứu tiếp tục được hoàn thiện.

Nhóm chúng em xin chân thành cảm ơn!

Hà Nội, ngày …… tháng …… năm ……

NHÓM SINH VIÊN THỰC HIỆN ĐỒ ÁN

(Ký và ghi rõ họ tên)

MỤC LỤC

Số trang là dự kiến theo bố cục báo cáo; cập nhật khi hoàn thiện nội dung.

# BẢN CAM ĐOAN i

# LỜI CẢM ƠN ii

# TÓM TẮT NỘI DUNG ĐỒ ÁN iii

# MỤC LỤC iv

# DANH MỤC KÍ HIỆU VÀ CHỮ VIẾT TẮT vii

# DANH MỤC HÌNH ẢNH viii

# DANH MỤC BẢNG BIỂU ix

# MỞ ĐẦU 1

## 1. Lý do chọn đề tài 1

## 2. Mục tiêu, phạm vi và phương pháp thực hiện 2

## 3. Bố cục báo cáo 3

# CHƯƠNG 1. TỔNG QUAN ĐỀ TÀI 4

## 1.1. Giới thiệu game The Spike Cross Remaster 4

### 1.1.1. Bối cảnh và lý do lựa chọn đề tài 4

### 1.1.2. Mục tiêu và phạm vi của sản phẩm 5

## 1.2. Khảo sát các giải pháp liên quan 6

### 1.2.1. Game bóng chuyền và các cơ chế gameplay 6

### 1.2.2. Giải pháp lưu trữ dữ liệu trận đấu 7

### 1.2.3. Các phương pháp xây dựng bot trong game 8

## 1.3. Định hướng xây dựng hệ thống 9

### 1.3.1. Phạm vi phần Game, phần Server và phần AI 9

### 1.3.2. Phân chia công việc và sản phẩm bàn giao 10

## 1.4. Kết luận chương 11

# CHƯƠNG 2. CƠ SỞ LÝ THUYẾT VÀ CÔNG NGHỆ 12

## 2.1. Cơ sở xây dựng Game 12

### 2.1.1. Kiến trúc ECS và mô phỏng gameplay 12

### 2.1.2. Quỹ đạo, va chạm và luật bóng chuyền 14

### 2.1.3. Axmol, Unity và kết nối với lõi C++ 17

## 2.2. Cơ sở xây dựng Server 18

### 2.2.1. Mô hình client - server và giao thức TCP 18

### 2.2.2. Xử lý đồng thời và tính tin cậy của dữ liệu 20

### 2.2.3. Java, MySQL và môi trường triển khai 22

## 2.3. Cơ sở xây dựng AI 23

### 2.3.1. Học bắt chước và biểu diễn trạng thái - hành động 23

### 2.3.2. Random Forest và các mô hình đối chứng 25

### 2.3.3. DAgger và học từ chuyên gia quy tắc 27

### 2.3.4. Đánh giá mô hình và chính sách điều khiển 29

## 2.4. Kết luận chương 30

# CHƯƠNG 3. PHÂN TÍCH YÊU CẦU HỆ THỐNG 31

## 3.1. Phân tích phần Game 31

### 3.1.1. Tài liệu thiết kế trò chơi (GDD) 31

### 3.1.2. Tác nhân và yêu cầu chức năng, phi chức năng 33

### 3.1.3. Biểu đồ ca sử dụng và đặc tả chức năng 36

### 3.1.4. Luồng chơi trận, quản lý nhân vật và lưu tiến trình 39

## 3.2. Phân tích phần Server 40

### 3.2.1. Yêu cầu thu thập và quản lý log trận đấu 40

### 3.2.2. Ca sử dụng tiếp nhận, lưu trữ và phục hồi dữ liệu 42

### 3.2.3. Yêu cầu toàn vẹn dữ liệu và xử lý gửi trùng 45

## 3.3. Phân tích phần AI 46

### 3.3.1. Đầu vào, đầu ra và phạm vi điều khiển của bot 46

### 3.3.2. Yêu cầu đối với dữ liệu và nhãn hành động 49

### 3.3.3. Quy trình huấn luyện, tích hợp và đánh giá bot 52

## 3.4. Yêu cầu kết nối giữa các phân hệ 53

### 3.4.1. Dữ liệu và hành động trao đổi giữa Game - AI 53

### 3.4.2. Luồng dữ liệu Game - Server và Server - AI 54

### 3.4.3. Điều kiện chấp nhận và phạm vi tích hợp 55

## 3.5. Kết luận chương 56

# CHƯƠNG 4. THIẾT KẾ VÀ XÂY DỰNG HỆ THỐNG 57

## 4.1. Thiết kế và xây dựng phần Game 57

### 4.1.1. Kiến trúc lõi mô phỏng và tổ chức các thành phần 57

### 4.1.2. Thiết kế xử lý hành động, vật lý và luật thi đấu 59

### 4.1.3. Thiết kế nhân vật, đội hình và tiến trình người chơi 62

### 4.1.4. Thiết kế giao diện, điều khiển và hiệu ứng phản hồi 65

### 4.1.5. Thiết kế lưu trữ dữ liệu và kết nối C++ - Unity 68

### 4.1.6. Kết quả xây dựng và đóng gói trò chơi 71

## 4.2. Thiết kế và xây dựng phần Server 72

### 4.2.1. Kiến trúc server và giao thức truyền log 72

### 4.2.2. Thiết kế cơ sở dữ liệu và quan hệ thực thể 74

### 4.2.3. Xử lý tiếp nhận, lưu CSV và nhập MySQL 77

### 4.2.4. Chống trùng và phục hồi khi cơ sở dữ liệu gián đoạn 79

### 4.2.5. Cài đặt, cấu hình và triển khai trên VPS 82

## 4.3. Thiết kế và xây dựng phần AI 83

### 4.3.1. Thiết kế tập dữ liệu, đặc trưng và nhãn hành động 83

### 4.3.2. Xây dựng pipeline tiền xử lý và huấn luyện 85

### 4.3.3. Xây dựng chuyên gia quy tắc và vòng học bắt chước 87

### 4.3.4. Thiết kế bot lai và các luật kiểm tra an toàn 90

### 4.3.5. Xuất và tích hợp mô hình vào game C++ 92

### 4.3.6. Cấu hình hành vi và độ khó của bot 94

### 4.3.7. Xây dựng công cụ tự chơi và đánh giá đối đầu 97

## 4.4. Tích hợp và trình diễn hệ thống 98

### 4.4.1. Kết quả kết nối giữa các phân hệ 98

### 4.4.2. Môi trường chạy và kịch bản trình diễn 100

## 4.5. Kết luận chương 101

# CHƯƠNG 5. KIỂM THỬ VÀ ĐÁNH GIÁ 102

## 5.1. Kiểm thử phần Game 102

### 5.1.1. Môi trường và kịch bản kiểm thử 102

### 5.1.2. Kiểm thử gameplay và tính đúng của mô phỏng 104

### 5.1.3. Kiểm thử giao diện và dữ liệu người chơi 106

### 5.1.4. Kết quả và mức độ đáp ứng yêu cầu Game 109

## 5.2. Kiểm thử phần Server 110

### 5.2.1. Kiểm thử tiếp nhận và tính toàn vẹn log 110

### 5.2.2. Kiểm thử gửi trùng, đồng thời và phục hồi dữ liệu 113

### 5.2.3. Kết quả và mức độ đáp ứng yêu cầu Server 116

## 5.3. Thực nghiệm phần AI 117

### 5.3.1. Dữ liệu, đối thủ và thiết lập thực nghiệm 117

### 5.3.2. Đánh giá offline và đối chiếu suy luận Python - C++ 119

### 5.3.3. Đánh giá bot trên bản Axmol và lõi mô phỏng mới 122

### 5.3.4. So sánh các phương án huấn luyện và cấu hình hành vi 125

### 5.3.5. Phân tích kết quả, sai lệch và khả năng tái lập 128

## 5.4. Đánh giá chung 129

### 5.4.1. Kết quả tích hợp và đối chiếu mục tiêu đề tài 129

### 5.4.2. Hạn chế và các yếu tố ảnh hưởng đến độ tin cậy 131

## 5.5. Kết luận chương 132

# KẾT LUẬN VÀ HƯỚNG PHÁT TRIỂN 133

## 1. Kết quả và đóng góp của phần Game 133

## 2. Kết quả và đóng góp của phần Server 134

## 3. Kết quả và đóng góp của phần AI 135

## 4. Hạn chế và hướng phát triển của hệ thống 136

# TÀI LIỆU THAM KHẢO 138

# PHỤ LỤC 141

## Phụ lục A. Tài liệu kỹ thuật và kiểm thử phần Game 141

## Phụ lục B. Giao thức, dữ liệu và triển khai phần Server 144

## Phụ lục C. Cấu hình và kết quả thực nghiệm phần AI 147

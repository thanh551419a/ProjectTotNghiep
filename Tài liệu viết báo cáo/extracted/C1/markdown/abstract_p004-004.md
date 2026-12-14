# Abstract

Source: `C1_DoAnTotNghiep_r1.pdf`; original PDF pages 4–4.

<!-- Original PDF page 4; printed page 4 -->

![Original page 4](../images/abstract_p004-004/page_004.png)

# **TÓM TẮT ĐỒ ÁN** 

Đồ án xây dựng GymFlow, một hệ thống web quản lý vận hành phòng tập thể hình và hỗ trợ huấn luyện viên cá nhân (PT) theo dõi tập luyện, dinh dưỡng của hội viên (Member). 

Hệ thống được triển khai theo kiến trúc nguyên khối chia module phía máy chủ (Spring Boot 3, PostgreSQL 16 với ràng buộc loại trừ btree_gist và khóa dòng SELECT ... FOR UPDATE), giao diện web một trang (React) và dịch vụ phân tích bữa ăn chạy cục bộ tách biệt qua hàng đợi thông điệp RabbitMQ. 

Thành phần AI kết hợp mô hình phát hiện đối tượng YOLO26s, mô hình ngôn ngữ thị giác cục bộ Qwen 3.5 4B (qua llama-server) và tra cứu 2 tầng trên hơn 1.200 thực phẩm tham chiếu bằng pgvector với nguyên tắc PT xác nhận thủ công kết quả cuối cùng. 

Kết quả kiểm thử ghi nhận 456 bài kiểm thử tự động phía máy chủ đạt (bao phủ 16 kịch bản nghiệp vụ trọng điểm). Trên 95 lượt đánh giá AI với GPU rời phổ thông Intel Arc A350M, hệ thống đạt thời gian xử lý trung bình 3,44–8,75 giây/ca, nhận diện đúng 86,0% món trong tập YOLO, 66,7% món ngoài tập YOLO khi chỉ có ảnh và từ chối đúng 100,0% (15/15) ảnh phi thực phẩm.

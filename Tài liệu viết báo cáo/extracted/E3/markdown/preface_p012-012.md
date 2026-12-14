# Preface

Source: `E3_DATN_Coded_MIMO_LDPC_r1.pdf`; original PDF pages 12–12.

<!-- Original PDF page 12; printed page 1 -->

![Original page 12](../images/preface_p012-012/page_012.png)

# **LỜI MỞĐẦU** 

Khi thực hành và nghiên cứu hệthống nhiều đầu vào, nhiều đầu ra (MIMO) dùng mã kiểm tra chẵn lẻmật độthấp (LDPC), người thực hiện cần quản lý đồng thời cấu hình đường truyền, phương pháp giải mã và mẫu ngẫu nhiên của mỗi lượt chạy. Bộchương trình mô phỏng ban đầu chạy bằng dòng lệnh. Đểhỗtrợviệc thiết lập và theo dõi thí nghiệm, đồán xây dựng một nền tảng Web tích hợp bộtính toán với giao diện cấu hình, theo dõi và xem lại kết quả. 

Nghiên cứu PEXIT-NN [2] là một căn cứcho mô hình MIMO lượng tửhóa và việc sửdụng hàm truyền thông tin trong thiết kếmã LDPC. Bộmô phỏng dòng lệnh nhóm tiếp nhận cung cấp thuật toán đểtích hợp vào các luồng thực hành và khảo sát trên Web. 

Đồán có ba mục tiêu. Thứnhất, người dùng có thểtạo và theo dõi tác vụmô phỏng từtrình duyệt. Thứhai, nền tảng cung cấp bảng và đồthịtỷlệlỗi, vết xửlý một khung, phép đo đặc tính truyền thông tin ngoại lai của bộtách sóng (Detector EXIT) và phép phân tích hội tụdựa trên đồthịcơ sở(PEXIT). Thứba, cấu hình, nguồn tính toán và số liệu của lượt chạy được lưu đểngười dùng có thểđối chiếu, xuất hoặc chạy lại khi phù hợp. Mô hình mô phỏng dùng điều chếdịch pha nhịphân (BPSK), kênh Rayleigh, mã LDPC dạng protograph và lượng tửhóa một bit theo từng nhánh thu. 

Phần mềm tách giao diện, giao diện lập trình ứng dụng (API) và tiến trình tính toán nền. Việc đánh giá vận hành dùng các ca đóng tab, gửi tác vụđồng thời, xếp hàng, hủy và chạy tiếp sau khi mất một worker pod trên Google Kubernetes Engine (GKE). Một lượt quét Joint BP đầu tiên và một lượt bổsung cung cấp dữliệu minh họa vềcách nền tảng tạo và lưu kết quảmô phỏng. 

Chương 1 trình bày vấn đề, mục tiêu và phạm vi. Chương 2 trình bày mô hình truyền thông, ba lịch bộthu và các phương pháp EXIT/PEXIT. Chương 3 phân tích yêu cầu và thiết kếphần mềm. Chương 4 mô tảtriển khai, tích hợp bộtính toán và giao diện. Chương 5 đối chiếu các tình huống vận hành với bằng chứng thu được trên cụm trình diễn.

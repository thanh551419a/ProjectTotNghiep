# Abstract

Source: `C3_DoAnTotNghiep_D22CNPM06_r1.pdf`; original PDF pages 5–5.

<!-- Original PDF page 5; printed page iii -->

![Original page 5](../images/abstract_p005-005/page_005.png)

# **TÓM TẮT** 

Hai sinh viên thực hiện đồ án tham gia nhóm nghiên cứu do giảng viên hướng dẫn chủ trì về chọn bộ tách sóng thích nghi bằng học tăng cường cho hệ thống MIMO dùng ADC 1 bit khi thông tin trạng thái kênh không hoàn hảo. Kết quả nghiên cứu nằm trong ba bài báo: bài QPSK (ASIANComNet 2026), bài RIVF (IEEE RIVF 2026, cấu hình BPSK) và một bài trên tạp chí JWCN. Các kết quả này do mã nghiên cứu chạy theo lô sinh ra, nên khó trình diễn trực tiếp, khó đối chiếu với số đã in và dễ bị đọc sai khi chỉ số quan sát được khác xa chỉ số thật. 

Đồ án xây dựng MIMO-RL Lab, một hệ thống web để cấu hình, chạy, so sánh, tái lập và trình diễn các kết quả đó, thiết kế từ đặc tả yêu cầu có mã định danh. Kiến trúc gồm ba tầng: tầng lõi mô phỏng, tầng dịch vụ FastAPI với hàng đợi tác vụ và luồng telemetry qua WebSocket, tầng giao diện React với bảy màn hình. Bài QPSK và bài RIVF được tích hợp thành hai plugin; bài JWCN chưa được tích hợp. Ba màn hình trình diễn lần lượt chạy một kịch bản và hiện kết quả theo từng lô gói tin, so sánh nhiều chính sách trên cùng chuỗi kênh, và đặt số của hệ thống cạnh số của bài báo bằng cách phát lại dữ liệu tham chiếu hoặc chạy lại rút gọn. Cả ba màn hình đặt chỉ số quan sát được cạnh chỉ số thật; điểm này được kiểm tra thủ công. Hệ thống được đóng gói bằng Docker Compose và chạy bằng một lệnh. 

Ở Table I của bài QPSK, số tái lập lệch số in tối đa 5,2 điểm phần trăm với SCR (chỉ số quan sát được) và 4,6 điểm với TPS (chỉ số thật). Ở bài RIVF, năm bộ tách sóng cố định, LinUCB và Table II trùng đến chữ số in, còn hai bộ chọn DQN lệch tối đa 0,56 điểm phần trăm BLER. Bộ 316 kiểm thử tự động và kiểm thử khói giao diện 32 bước đều thành công. Một lần chạy 800 gói tin mất 20 đến 23 giây và một trận so sánh năm chính sách mất 43 giây, nhưng tác vụ quét σ² mẫu (66 giây) và tác vụₑ 3.000 gói (76 đến 77 giây) vượt mục tiêu 60 giây. Hạn chế chính là tác tử được huấn luyện lại thay cho checkpoint gốc, phép tái lập không độc lập với mã nghiên cứu, một số yêu cầu chưa được cài đặt đầy đủ và các phép đo chỉ làm trên một máy. Các lượt kiểm thử và đo do công cụ AI hỗ trợ lập trình chạy, nhóm chưa chạy lại. 

**Từ khoá:** MIMO 1 bit, học tăng cường, hệ thống mô phỏng, tái lập kết quả.

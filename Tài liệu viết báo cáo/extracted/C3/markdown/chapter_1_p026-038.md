# Complete Chapter 1

Source: `C3_DoAnTotNghiep_D22CNPM06_r1.pdf`; original PDF pages 26–38.

<!-- Original PDF page 26; printed page 5 -->

![Original page 26](../images/chapter_1_p026-038/page_026.png)

# **CHƯƠNG 1. BÀI TOÁN TÁI LẬP VÀ TRÌNH DIỄN KẾT QUẢ** 

Chương này xác định nhu cầu phần mềm của đồ án. Mục 1.1 mô tả quy trình thí nghiệm của nhóm nghiên cứu trước khi có MIMO-RL Lab và các vấn đề của quy trình đó. Mục 1.2 trình bày bài toán chọn bộ tách sóng ở mức người dùng. Mục 1.3 khảo sát các công cụ hiện có theo sáu tiêu chí. Mục 1.4 phát biểu bài toán phần mềm, tác nhân, yêu cầu tổng quát và phạm vi. 

## **1.1. Bối cảnh nghiên cứu và nhu cầu về một hệ thống mô phỏng** 

## **_1.1.1. Hướng nghiên cứu_** 

TS. Đặng Ngọc Hùng hướng dẫn một nhóm nghiên cứu tại Học viện Công nghệ Bưu chính Viễn thông. Nhóm nghiên cứu này tìm cách đưa học tăng cường (RL) vào máy thu của hệ thống nhiều đầu vào nhiều đầu ra (MIMO) dùng bộ chuyển đổi tương tự số (ADC) 1 bit. Hướng này nối tiếp hai công trình trước đó tại Học viện. Công trình thứ nhất nghiên cứu mã kiểm tra chẵn lẻ mật độ thấp (LDPC) cho MIMO 1 bit [5]. Công trình thứ hai dùng Q-learning để điều chỉnh bộ tách sóng sai số bình phương trung bình cực tiểu (MMSE) [6]. 

Kết quả nghiên cứu nằm trong ba bài báo của nhóm nghiên cứu. Bài QPSK (ASIANComNet 2026) dùng điều chế khoá dịch pha bốn trạng thái (QPSK) [1]. Bài RIVF dùng điều chế khoá dịch pha hai trạng thái (BPSK) và được chấp nhận trình bày tại IEEE RIVF 2026 [2]. Bài JWCN đăng trên tạp chí Journal on Wireless Communications and Networking (JWCN, trước đây mang tên EURASIP JWCN) [3]. 

Ba bài báo có chung một kiểu thí nghiệm. Nhiều gói tin được mô phỏng Monte Carlo qua chuỗi phát, kênh truyền, ADC 1 bit, bộ tách sóng và bộ giải mã LDPC. Tác tử mạng Q sâu (DQN) được huấn luyện bằng thư viện Stable-Baselines3 [7] trong môi trường theo giao diện Gymnasium [8]. Sau đó, tác tử được so sánh với các bộ tách sóng cố định trên cùng mẫu kênh và nhiễu. Riêng bài JWCN báo cáo 1.392 lần chạy hoàn tất với tổng cộng 6,96 triệu gói tin [3]. 

## **_1.1.2. Quy trình thí nghiệm trước khi có hệ thống_** 

Trước khi có MIMO-RL Lab, thí nghiệm được chạy bằng các script dòng lệnh, mỗi bài báo trên một nhánh mã riêng. Ngày 27/11/2026, kho mã nghiên cứu có 13 nhánh. Mã lõi không thống nhất giữa các nhánh. Theo khảo sát kỹ thuật khi lập kế hoạch hệ thống, chuyển từ BPSK sang QPSK đòi hỏi viết lại bốn tệp lõi. Vector trạng thái của tác

<!-- Original PDF page 27; printed page 6 -->

![Original page 27](../images/chapter_1_p026-038/page_027.png)

tử cũng đổi từ 12 chiều sang 10 chiều. Vì vậy, tác tử của nhánh này không nạp được vào môi trường của nhánh kia. 

Kết quả được ghi thành tệp JSON (JavaScript Object Notation) trong từng nhánh. Nhánh chính, chứa mã BPSK ở giai đoạn đầu của hướng nghiên cứu, có 105 tệp JSON và 22 checkpoint tác tử. Nhánh của bài QPSK có 51 tệp JSON, nhánh của bài JWCN có 4.368 tệp JSON. Các lượt mô phỏng nặng chạy trên một máy chủ ảo riêng (VPS) của nhóm nghiên cứu. Với bài RIVF, checkpoint và tệp tổng hợp gốc chỉ nằm trên máy chủ này. 

Việc truy vết số liệu đã có nhưng chỉ trong từng nhánh. Mỗi nhánh có một script tái lập dựng lại bảng và hình của bài báo từ tệp JSON kết quả. Ở nhánh chính, bản thảo LaTeX còn ghi chú tệp nguồn cạnh các con số. Hình tổng hợp kết quả của các tuần nghiên cứu được vẽ bằng một script tĩnh, với số liệu chép tay từ tệp kết quả vào mã nguồn. 

Hình 1.1 đặt quy trình này cạnh quy trình mà hệ thống hướng tới. Huấn luyện vẫn chạy bằng dòng lệnh, còn cấu hình, chạy, so sánh và đối chiếu với bài báo diễn ra trên cùng một giao diện web. Mỗi kết quả mang theo một khối meta ghi lại nguồn gốc của nó. 



**Hình 1.1:** Quy trình thí nghiệm của nhóm nghiên cứu trước khi có hệ thống và quy trình hướng tới với MIMO-RL Lab 

# **_1.1.3. Các vấn đề của cách làm hiện có_** 

Cách làm trên đủ để nộp bài báo, nhưng bộc lộ bốn vấn đề khi kết quả cần được trình diễn, tái lập và mở rộng. 

**Khó trình diễn trực tiếp.** Kết quả cần được trình diễn trực tiếp trước hội đồng, theo định hướng mà giảng viên hướng dẫn đặt ra cho đồ án. Cách làm hiện có chỉ đưa ra được tệp JSON, hình tĩnh và các lệnh cần môi trường Python cài sẵn. Người xem

<!-- Original PDF page 28; printed page 7 -->

![Original page 28](../images/chapter_1_p026-038/page_028.png)

không thấy tác tử chọn bộ tách sóng nào cho từng gói tin và không thể thử một cấu hình mới trong vài phút. 

**Khó tái lập và truy vết qua nhiều nhánh.** Mỗi con số phụ thuộc vào đúng nhánh, phiên bản mã, seed và checkpoint, nên việc tái lập dễ đứt khi thiếu dữ liệu gốc. Checkpoint gốc của bài QPSK không có trong kho mã nghiên cứu, nên ba tác tử phải được huấn luyện lại (lần gần nhất ngày 27/11/2026). Số liệu gốc của bài RIVF chỉ có trên VPS, nên 14 lượt chạy theo quy trình thí nghiệm của bài được chạy lại bằng runner đóng băng (28/10/2026). Số liệu chép tay vào script vẽ hình không đổi theo khi tệp nguồn đổi. Quy tắc không trộn số liệu BPSK với QPSK cũng chỉ được giữ bằng sự cẩn thận của người làm. 

**Dễ đọc nhầm chỉ số quan sát được thành chỉ số thật.** Tác tử học từ tín hiệu máy thu tự tính được: syndrome LDPC bằng không ở bài QPSK, mã kiểm tra dư vòng (CRC) đạt ở bài RIVF. Syndrome bằng không chỉ cho biết từ mã giải ra hợp lệ, không bảo đảm đó là từ mã đã phát. Xét kịch bản kênh đô thị vi mô có tầm nhìn thẳng (UMi LOS) với sai số thông tin trạng thái kênh (CSI) σ²ₑ = 0,1. Theo số in trong bài QPSK, tác tử đề xuất DQN-T8 ở kịch bản này đạt tỉ lệ syndrome bằng không (SCR) 73,2 % nhưng tỉ lệ gói đúng thật (TPS) chỉ 0,6 %. Ở kênh Rayleigh cùng mức sai số, bộ MMSE cố định có SCR 97,2 % trong khi TPS là 74,7 % [1]. Một biểu đồ chỉ hiện tỉ lệ “thành công” theo phần thưởng sẽ dẫn người xem tới kết luận sai, nhất là trong buổi trình diễn. 

**Huấn luyện mất khoảng một giờ hoặc hơn cho mỗi tác tử.** Mỗi tác tử DQN-T8 ⁵ cần 2 × 10 bước huấn luyện. Trên máy phát triển (Mục 4.1), mỗi seed DQN-T8 mất từ 51,9 đến 57,9 phút, mỗi seed tác tử của bài RIVF mất từ 57 đến 80 phút (Bảng 4.4). Trong khi đó, mỗi kịch bản trình diễn được dự kiến không quá 3 phút, nên huấn luyện phải tách khỏi giao diện. Tác tử được huấn luyện trước bằng dòng lệnh, còn giao diện chỉ chạy suy luận và phát lại nhật ký huấn luyện. 

Cả bốn vấn đề đều thuộc về phần mềm. Mô hình vật lý và thuật toán học đã có trong mã nghiên cứu. Phần còn thiếu là một hệ thống đưa thí nghiệm lên giao diện, nơi thí nghiệm chạy được, so sánh được, tái lập được và truy vết được. 

# **1.2. Bài toán nghiệp vụ: chọn bộ tách sóng thích nghi** 

# **_1.2.1. Chọn bộ tách sóng cho từng gói tin_** 

Ở đường lên MIMO, trạm gốc có N anten thu đồng thời tín hiệu của K người dùng. ADC 1 bit chỉ giữ dấu phần thực và phần ảo của tín hiệu. Cách lượng tử hoá này giảm công suất tiêu thụ và chi phí phần cứng nhưng gây méo phi tuyến mạnh [9, 10]. Ngoài

<!-- Original PDF page 29; printed page 8 -->

![Original page 29](../images/chapter_1_p026-038/page_029.png)

ra, máy thu chỉ có một ước lượng kênh có sai số với phương sai σ² . Bộ tách sóng tínhₑ thông tin mềm về các bit đã phát để bộ giải mã LDPC khôi phục khối thông tin. 

Tập bộ tách sóng gồm ba bộ tuyến tính và hai bộ lặp. Ba bộ tuyến tính là kết hợp tỉ số cực đại (MRC), ép không (ZF) và MMSE. Hai bộ lặp Turbo-2 và Turbo-3 trao đổi thông tin hai hoặc ba vòng giữa bộ tách sóng MMSE triệt can nhiễu song song (MMSE-PIC) và bộ giải mã. Bài QPSK tính chi phí của hai bộ lặp gấp hai và ba lần MMSE [1]. Không bộ nào tốt nhất trong mọi điều kiện kênh. Vì vậy, máy thu cần chọn bộ tách sóng cho từng gói tin để cân bằng chất lượng giải mã với chi phí tính toán. Bài QPSK đặt bài toán dưới dạng bandit ngữ cảnh (contextual bandit), còn bài RIVF so sánh thêm DQN với hệ số chiết khấu γ = 0,99. Cách đặt bài toán được trình bày ở Chương 2. 

Với mỗi gói tin, máy thu tính một vector trạng thái từ dữ liệu sẵn có. Vector này gồm phần dư pilot, số điều kiện của ma trận kênh ước lượng, tỉ số tín hiệu trên nhiễu (SNR), lịch sử giải mã và hành động trước. Bộ chọn dựa vào vector này để chọn một bộ tách sóng. Kết quả kiểm tra syndrome hoặc CRC sau giải mã, trừ đi chi phí tính toán, tạo thành phần thưởng. Máy thu không có bit đã phát nên chỉ trong mô phỏng mới tính được chỉ số thật. 

Vì vậy, với người dùng hệ thống, một thí nghiệm gồm ba phần. Phần thứ nhất là cấu hình, gồm bài báo, mô hình kênh, σ² , SNR, chính sách, số gói tin và seed. Phần thứₑ hai là quá trình chạy. Phần thứ ba là kết quả, gồm chỉ số quan sát được, chỉ số thật, phân bố bộ tách sóng được chọn và chi phí tính toán, kèm đủ thông tin để chạy lại đúng thí nghiệm đó. 

# **_1.2.2. Nhu cầu của từng bài báo đối với hệ thống_** 

Ba bài báo dùng chung cấu hình chính N = 16 anten và K = 8 người dùng. Ba bài khác nhau ở điều chế, mô hình kênh, phản hồi, bộ chọn và chỉ số thật. Các mô hình kênh gồm Rayleigh, UMi không có tầm nhìn thẳng (NLOS), UMi LOS và kênh tương quan mũ. Bài RIVF dùng tỉ lệ lỗi khối (BLER) trên khối thông tin làm chỉ số thật và thêm bộ chọn LinUCB (Linear Upper Confidence Bound). Bảng 1.1 tóm tắt các điểm khác nhau và kết quả chính của từng bài. Tên tác tử (DQN-T8, DQN-V8) được giữ theo tên trong bài báo.

<!-- Original PDF page 30; printed page 9 -->

![Original page 30](../images/chapter_1_p026-038/page_030.png)

**Bảng 1.1:** Thiết lập và kết quả chính của ba bài báo [1–3] 

<table><tr><th>Nội dung</th><th>Bài QPSK</th><th>Bài RIVF</th><th>Bài JWCN</th></tr><tr><td>Hội nghị, tạp<br/>chí</td><td>ASIANComNet 2026</td><td>IEEE RIVF 2026 (được<br/>chấp nhận trình bày)</td><td>JWCN</td></tr><tr><td>Điều chế</td><td>QPSK</td><td>BPSK</td><td>QPSK</td></tr><tr><td>Mô hình kênh</td><td>Rayleigh, UMi NLOS, UMi<br/>LOS</td><td>Rayleigh, tương quan mũ</td><td>Rayleigh, UMi NLOS,<br/>UMi LOS</td></tr><tr><td>Bộ chọn</td><td>DQN-T8, 3 seed</td><td>DQN γ = 0,99, DQN γ = 0,<br/>LinUCB; 3 seed mỗi loại</td><td>DQN-V8, 3 seed</td></tr><tr><td>Phản hồi tại<br/>máy thu</td><td>Syndrome LDPC</td><td>CRC-8</td><td>Syndrome kết hợp CRC</td></tr><tr><td>Chỉ số thật</td><td>TPS</td><td>BLER khối thông tin</td><td>TPS</td></tr><tr><td>Kết quả chính</td><td>Table I (11 chính sách × 6<br/>kịch bản), Table II, Fig. 2,<br/>Fig. 3, kiểm tra CRC-16</td><td>Table I, Table II, Fig. 2,<br/>Fig. 3(a), Fig. 3(b)</td><td>1.392 lần chạy, 6,96<br/>triệu gói tin</td></tr><tr><td>Trong hệ thống</td><td>Plugin mặc định</td><td>Plugin thứ hai</td><td>Chưa tích hợp</td></tr></table>

Bài QPSK so sánh mọi chính sách trên cùng mẫu kênh, nhiễu và từ mã. Table I của bài đánh giá 11 chính sách trên sáu kịch bản. Các chính sách gồm năm bộ tách sóng cố định, hai luật heuristic, chính sách ngẫu nhiên, bộ tham chiếu gần hợp lẽ cực đại (near-ML) và hai biến thể DQN. Fig. 3 của bài vẽ SCR và TPS theo σ² [1]. Hệ thốngₑ cần chạy nhiều chính sách trên cùng luồng số ngẫu nhiên, quét được σ² và luôn đặt SCRₑ cạnh TPS. 

Bài RIVF dùng CRC-8 làm phản hồi và tính chi phí theo số phép tính dấu phẩy động (FLOPs) thực thi ở từng khối. Bài so ba bộ chọn học được với năm bộ tách sóng cố định. Ba bộ chọn là DQN γ = 0,99, DQN thiển cận γ = 0 và LinUCB. Phép so sánh ⁴ chạy ở các điểm làm việc tĩnh, mỗi điểm 10 khối. Bài cũng có một thí nghiệm trong đó điều kiện kênh đổi qua bảy đoạn, mỗi đoạn 30 khối, và thí nghiệm được lặp 20 lần [2]. Hệ thống cần kịch bản đổi điều kiện kênh trong lúc chạy và hiển thị chi phí theo FLOPs. 

Bài JWCN mở rộng hướng QPSK bằng phần thưởng đã kiểm chứng, kết hợp syndrome với CRC [3]. Bài này đặt ra yêu cầu mở rộng. Hệ thống phải thêm được bài báo mới chủ yếu bằng tầng lõi mô phỏng và đặc tả riêng, dùng lại khung giao diện chung. Khi số tệp kết quả lên tới hàng nghìn, từng con số vẫn phải truy được về lần chạy gốc. 

Cả ba bài đều cần năm thao tác: cấu hình, chạy, so sánh, tái lập và truy vết. Phần riêng của từng bài gồm chính sách hợp lệ, nhãn chỉ số, mục tiêu tái lập, cấu hình và kịch

<!-- Original PDF page 31; printed page 10 -->

![Original page 31](../images/chapter_1_p026-038/page_031.png)

bản mẫu. Phần này phải tách khỏi phần chung để một hệ thống phục vụ nhiều bài báo mà không trộn số liệu. 

# **1.3. Khảo sát các công cụ và hệ thống hiện có** 

Đồ án khảo sát sáu loại công cụ bên ngoài, với mã nghiên cứu sẵn có (Mục 1.1.2) làm mốc so sánh. Sáu tiêu chí khảo sát được rút từ Mục 1.1 và Mục 1.2: 

- TC1: mô phỏng lớp vật lý MIMO 1 bit có mã LDPC ở mức từng gói tin. 

- TC2: tích hợp tác tử học tăng cường làm bộ chọn. 

- TC3: giao diện web để chạy trực tiếp và xem kết quả theo từng gói tin. 

- TC4: đặt chỉ số quan sát được cạnh chỉ số thật. 

- TC5: tái lập và đối chiếu số liệu với bài báo. 

- TC6: chạy ngoại tuyến, mã nguồn mở và chi phí giấy phép. 

Mỗi công cụ được xét theo phần có sẵn và phần phải tự lập trình, dựa trên tài liệu chính thức hoặc bài báo gốc của công cụ. Ở trong nước, hai công trình gần nhất là các kết quả tại Học viện về mã LDPC cho MIMO 1 bit [5] và về Q-learning điều chỉnh bộ tách sóng MMSE [6] (Mục 1.1.1). Cả hai là công bố về thuật toán và không kèm công cụ để chạy, tái lập hay trình diễn thí nghiệm. Vì vậy, các mục dưới đây khảo sát công cụ của các nhóm phát triển quốc tế. 

# **_1.3.1. MATLAB với các hộp công cụ truyền thông và học tăng cường_** 

Communications Toolbox của MathWorks hỗ trợ thiết kế và mô phỏng lớp vật lý, gồm mô phỏng mức liên kết với tỉ lệ lỗi bit (BER), BLER, thông lượng, các kỹ thuật MIMO và mô hình kênh [11]. Hàm ldpcDecode, có từ bản R2021b, giải mã LDPC bằng lan truyền niềm tin (BP) và các biến thể min-sum [12]. 5G Toolbox thêm dạng sóng và mô hình kênh theo chuẩn 5G, kèm ví dụ huấn luyện DQN chọn chùm tia [13]. Reinforcement Learning Toolbox hiện thực DQN cùng nhiều thuật toán khác [14]. Ứng dụng App Designer chạy được trên trình duyệt sau khi đóng gói bằng MATLAB Compiler và đưa lên MATLAB Web App Server, một sản phẩm cấp phép theo máy chủ [15]. 

MATLAB có đủ khối dựng cho TC1 và TC2, nhưng chuỗi riêng của các bài báo vẫn phải tự viết: mã LDPC ngắn 48 bit, năm bộ tách sóng với mô hình chi phí, phần thưởng từ syndrome hoặc CRC. Giao diện trình diễn cũng phải tự xây với các sản phẩm có giấy phép riêng. Chuyển sang MATLAB còn đòi hỏi viết lại tầng lõi Python. Với bài RIVF, tầng lõi của hệ thống chính là mã đã sinh số liệu của bài. Viết lại tầng lõi này

<!-- Original PDF page 32; printed page 11 -->

![Original page 32](../images/chapter_1_p026-038/page_032.png)

bằng MATLAB sẽ đổi luồng số ngẫu nhiên, nên không còn chạy lại được đúng các số in trong bài. Với mã hiện tại, các hàng không dùng tác tử DQN trùng đến chữ số in (Mục 5.4.2). 

# **_1.3.2. NVIDIA Sionna_** 

Sionna là thư viện mã nguồn mở cho mô phỏng mức liên kết, tăng tốc bằng bộ xử lý đồ hoạ (GPU), hỗ trợ tích hợp mạng nơ-ron và có bản đầu tiên xây trên TensorFlow [16]. Bản hiện hành 2.2.0 gồm Sionna PHY (mức liên kết), Sionna SYS (mức hệ thống) và Sionna RT (dò tia). Hai phần đầu viết trên PyTorch, dùng tương tác được trong sổ Jupyter và tự chuyển sang bộ xử lý trung tâm (CPU) khi không có GPU [17]. Thư viện phát hành theo giấy phép Apache-2.0 [18]. Sionna PHY có bộ giải mã BP cho ma trận kiểm tra chẵn lẻ bất kỳ [19] và một bài hướng dẫn ghép bộ tách sóng MMSE-PIC với bộ giải mã LDPC [20]. 

Sionna gần TC1 nhất trong các công cụ khảo sát, dù tài liệu không nêu khối ADC 1 bit dựng sẵn. Vòng học tăng cường, giao diện cho người xem và việc đối chiếu với bài báo đều phải tự xây. Với bài RIVF, dùng Sionna làm tầng lõi cũng làm mất khả năng chạy lại đúng các số in trong bài. 

# **_1.3.3. Bộ mô phỏng mạng ns-3_** 

ns-3 là bộ mô phỏng mạng sự kiện rời rạc cho nghiên cứu và giảng dạy, phát hành theo giấy phép công cộng GNU phiên bản 2 (GPLv2) [21, 22]. Bộ mô phỏng viết bằng C++, có giao diện Python tuỳ chọn và được dùng chủ yếu qua dòng lệnh [23]. Lớp vật lý được trừu tượng hoá. Module mạng di động thế hệ thứ tư ước lượng xác suất lỗi khối từ đường cong BLER do một bộ mô phỏng mức liên kết bên ngoài cung cấp, không giải mã từng bit [24]. ns3-gym biến một kịch bản ns-3 thành môi trường Gym cho tác tử Python, với ví dụ minh hoạ trong vô tuyến nhận thức [25]. 

Bài toán chọn bộ tách sóng nằm bên trong máy thu. Ở đó, mỗi gói tin phải qua bộ tách sóng và bộ giải mã thật thì syndrome, CRC và chỉ số thật mới có nghĩa. Vì vậy, mức trừu tượng của ns-3 không khớp TC1, và TC3 đến TC5 vẫn phải tự xây. 

# **_1.3.4. Gymnasium và Stable-Baselines3_** 

Gymnasium định nghĩa giao diện chuẩn giữa thuật toán và môi trường học tăng cường một tác tử [8]. Stable-Baselines3 hiện thực các thuật toán học tăng cường trên PyTorch, trong đó có DQN cho hành động rời rạc [7], và ghi được phần thưởng, hàm mất mát ra định dạng TensorBoard [26]. Mã nghiên cứu đã dùng cả hai thư viện. Hai

<!-- Original PDF page 33; printed page 12 -->

![Original page 33](../images/chapter_1_p026-038/page_033.png)

thư viện đáp ứng TC2, nhưng người dùng phải tự viết môi trường lớp vật lý và chỉ dùng được chúng qua mã Python. Việc đối chiếu với bài báo nằm ngoài mục tiêu của hai thư viện. Vì vậy, hai thư viện này là thành phần bên trong hệ thống cần xây chứ không phải phương án thay thế. 

# **_1.3.5. Công cụ theo dõi thí nghiệm_** 

Ba công cụ được xét là MLflow, TensorBoard và Weights & Biases. MLflow là bộ công cụ mã nguồn mở quản lý vòng đời học máy, gồm theo dõi thí nghiệm, đóng gói lần chạy để tái lập và đóng gói mô hình [27]. Thành phần theo dõi ghi tham số, chỉ số, tệp kết quả và có giao diện web so sánh các lần chạy, chạy được hoàn toàn trên máy cá nhân [28]. TensorBoard là bộ ứng dụng web mã nguồn mở để xem các lần chạy TensorFlow [29], hiển thị hàm mất mát, độ chính xác, đồ thị mô hình và phân bố trọng số [30]. Weights & Biases có bảng điều khiển so sánh chỉ số giữa các lần chạy [31]. Công cụ này được cung cấp dưới dạng dịch vụ đám mây hoặc máy chủ tự quản lý, với một số tính năng cần giấy phép doanh nghiệp [32]. 

Loại công cụ này đáp ứng một phần TC3 và TC5, nhưng không chạy mô phỏng mà chỉ hiển thị những gì mã của người dùng ghi lại. Khung nhìn theo từng gói tin, ràng buộc SCR luôn đi cùng TPS và số liệu của bài báo đều phải tự lập trình hoặc tự nhập. 

# **_1.3.6. Khung ứng dụng web cho Python_** 

Loại công cụ thứ sáu giúp đưa một chương trình Python lên giao diện web. Bốn công cụ được xét là Streamlit, Gradio, Dash và Voilà. 

Với Streamlit, ứng dụng được viết như một script Python thông thường. Lệnh `streamlit run` khởi động một máy chủ cục bộ và mở ứng dụng trên trình duyệt [33]. Mỗi khi người dùng tương tác với một thành phần giao diện, Streamlit chạy lại toàn bộ script từ đầu đến cuối. Tác vụ dài có thể hiện tiến độ bằng `st.progress` , còn kết quả tốn thời gian có thể được lưu đệm bằng `st.cache_data` [33]. Streamlit phát hành theo giấy phép Apache-2.0 [34]. 

Gradio là gói Python mã nguồn mở để dựng nhanh bản trình diễn hoặc ứng dụng web cho một mô hình học máy, một giao diện lập trình ứng dụng (API) hay một hàm Python bất kỳ. Ứng dụng mở trên trình duyệt tại một địa chỉ cục bộ. Tuỳ chọn `share=True` tạo thêm một đường dẫn công khai, trong khi việc tính toán vẫn chạy trên máy của người dùng [35]. Gradio phát hành theo giấy phép Apache-2.0 [36].

<!-- Original PDF page 34; printed page 13 -->

![Original page 34](../images/chapter_1_p026-038/page_034.png)

Dash là khung ứng dụng dữ liệu cho Python, không đòi hỏi viết JavaScript. Dash xây trên Plotly.js, React và Flask, gắn các thành phần giao diện như danh sách chọn, thanh trượt, đồ thị với mã phân tích Python, và phát hành theo giấy phép MIT [37]. Voilà chuyển một sổ Jupyter thành ứng dụng web độc lập. Mỗi người dùng kết nối tới Voilà được cấp một kernel Jupyter riêng để chạy các hàm xử lý của thành phần tương tác, và các ô mã nguồn được ẩn theo mặc định. Voilà phát hành theo giấy phép BSD ba điều khoản [38]. 

Loại công cụ này đáp ứng một phần TC3: giao diện web được viết bằng Python và gọi được mã Python sẵn có. Các công cụ này không mô phỏng lớp vật lý và không có tác tử học tăng cường, nên TC1 và TC2 nằm ngoài phạm vi của chúng. Khung nhìn cập nhật theo từng gói tin, ràng buộc SCR luôn đi cùng TPS và việc đối chiếu với bài báo đều phải tự lập trình. Cả bốn công cụ là mã nguồn mở. 

# **_1.3.7. So sánh tổng hợp_** 

Bảng 1.2 tổng hợp kết quả khảo sát. Ô “Tự lập trình” nghĩa là công cụ không có sẵn chức năng đó cho bài toán của đồ án nhưng cho phép viết thêm. 

**Bảng 1.2:** So sánh các công cụ hiện có theo sáu tiêu chí khảo sát 

<table><tr><th>Công cụ</th><th>TC1</th><th>TC2</th><th>TC3</th><th>TC4</th><th>TC5</th><th>TC6</th></tr><tr><td>Mã nghiên<br/>cứu sẵn có</td><td>Có, mỗi<br/>nhánh một<br/>bản</td><td>Có (Stable-<br/>Baselines3)</td><td>Không,<br/>dòng lệnh<br/>và hình tĩnh</td><td>Tính cả hai,<br/>xem qua tệp<br/>JSON</td><td>Script tái lập<br/>riêng từng<br/>nhánh</td><td>Ngoại<br/>tuyến, mã<br/>nội bộ</td></tr><tr><td>MATLAB và<br/>các hộp công<br/>cụ</td><td>Có khối<br/>dựng, chuỗi<br/>của bài tự<br/>viết</td><td>Có (RL<br/>Toolbox)</td><td>Tự xây, cần<br/>Web App<br/>Server</td><td>Tự lập trình</td><td>Tự lập trình</td><td>Thương<br/>mại, cần<br/>giấy phép</td></tr><tr><td>Sionna</td><td>Có khối<br/>dựng, phần<br/>1 bit tự viết</td><td>Tự lập trình</td><td>Sổ Jupyter,<br/>script</td><td>Tự lập trình</td><td>Tự lập trình</td><td>Mã nguồn<br/>mở,<br/>Apache-2.0</td></tr><tr><td>ns-3 và ns3-<br/>gym</td><td>Lớp vật lý<br/>trừu tượng<br/>hoá</td><td>Có (ns3-<br/>gym)</td><td>Dòng lệnh</td><td>Tự lập trình</td><td>Tự lập trình</td><td>Mã nguồn<br/>mở, GPLv2</td></tr></table>

<!-- Original PDF page 35; printed page 14 -->

![Original page 35](../images/chapter_1_p026-038/page_035.png)

<table><tr><th>Công cụ</th><th>TC1</th><th>TC2</th><th>TC3</th><th>TC4</th><th>TC5</th><th>TC6</th></tr><tr><td>Gymnasium,<br/>Stable-<br/>Baselines3</td><td>Môi trường<br/>tự viết</td><td>Có</td><td>Thư viện<br/>Python</td><td>Tự lập trình</td><td>Tự lập trình</td><td>Mã nguồn<br/>mở</td></tr><tr><td>MLflow,<br/>TensorBoard,<br/>Weights &amp;<br/>Biases</td><td>Không<br/>thuộc phạm<br/>vi</td><td>Ghi nhật ký<br/>huấn luyện</td><td>Web xem<br/>chỉ số đã ghi</td><td>Tự ghi cả<br/>hai</td><td>So sánh lần<br/>chạy, số bài<br/>báo tự nhập</td><td>Hai công cụ<br/>đầu ngoại<br/>tuyến; công<br/>cụ thứ ba<br/>chủ yếu trên<br/>đám mây</td></tr><tr><td>Streamlit,<br/>Gradio, Dash,<br/>Voilà</td><td>Không<br/>thuộc phạm<br/>vi</td><td>Không<br/>thuộc phạm<br/>vi</td><td>Web viết<br/>bằng<br/>Python,<br/>khung nhìn<br/>theo gói tự<br/>lập trình</td><td>Tự lập trình</td><td>Tự lập trình</td><td>Mã nguồn<br/>mở:<br/>Apache-2.0,<br/>MIT, BSD</td></tr></table>

Trong các công cụ được khảo sát, không công cụ nào vừa có giao diện web chạy trực tiếp (TC3), vừa đặt chỉ số quan sát được cạnh chỉ số thật (TC4), vừa đối chiếu được với bài báo (TC5). MATLAB và Sionna mạnh ở TC1, các thư viện học tăng cường mạnh ở TC2. Các công cụ theo dõi thí nghiệm và các khung ứng dụng web cho Python chỉ đáp ứng một phần TC3 ở dạng tổng quát. Các công cụ theo dõi thí nghiệm còn đáp ứng thêm một phần TC5. Mã nghiên cứu sẵn có đã đáp ứng TC1, TC2, tái lập được theo từng nhánh và là nguồn của số liệu trong các bài báo. Lấy MATLAB hoặc Sionna làm nền sẽ phải viết lại chuỗi mô phỏng mà vẫn phải tự xây TC3 đến TC5. 

Kết quả khảo sát phù hợp với lựa chọn khi lập kế hoạch hệ thống: giữ mã nghiên cứu Python làm tầng lõi mô phỏng và xây phần còn thiếu bên trên. Với bài RIVF, tầng lõi giữ nguyên mã của bài. Với bài QPSK, tầng lõi được viết lại trong kho mã của hệ thống dựa trên mã nghiên cứu. 

# **1.4. Khoảng trống và phát biểu bài toán phần mềm** 

# **_1.4.1. Khoảng trống_** 

Trong các công cụ được khảo sát, không công cụ nào đáp ứng cùng lúc bốn yêu cầu sau: 

- Mô phỏng được bài toán chọn bộ tách sóng bằng học tăng cường cho MIMO 1 bit có mã LDPC. 

- Trình diễn trực tiếp qua web với kết quả theo từng gói tin. 

- Luôn đặt chỉ số quan sát được cạnh chỉ số thật.

<!-- Original PDF page 36; printed page 15 -->

![Original page 36](../images/chapter_1_p026-038/page_036.png)

– Đối chiếu được từng con số với bài báo. 

Khoảng trống này nằm ở lớp phần mềm giữa mã nghiên cứu và người dùng. 

# **_1.4.2. Phát biểu bài toán phần mềm_** 

Bài toán của đồ án là xây dựng hệ thống web MIMO-RL Lab chạy cục bộ trên tầng lõi mô phỏng dựng từ mã nghiên cứu. Hệ thống cho phép cấu hình và chạy thí nghiệm chọn bộ tách sóng, so sánh nhiều chính sách trên cùng chuỗi kênh, tái lập và đối chiếu kết quả với bài báo. Mỗi kết quả phải truy vết được về lần chạy đã sinh ra nó. Đầu vào là bài báo được chọn, cấu hình thí nghiệm và tác tử trong kho tác tử (model registry). Đầu ra là chỉ số cập nhật theo từng gói tin, artifact kết quả và bảng đặt số của hệ thống cạnh số của bài báo. Mỗi artifact kết quả kèm một khối meta ghi bài báo, seed, cấu hình, phiên bản tầng lõi và thời điểm chạy. 

Hướng giải quyết là một ứng dụng web ba tầng. Tầng lõi mô phỏng viết bằng Python, giữ lại mã nghiên cứu. Tầng dịch vụ dùng FastAPI, với hàng đợi SQLite, một worker và luồng telemetry qua WebSocket. Tầng giao diện dùng React, Ant Design và Plotly. Toàn bộ hệ thống được đóng gói bằng Docker Compose. Tác tử DQN được huấn luyện bằng Stable-Baselines3, còn bộ chọn LinUCB do runner của bài RIVF cài đặt. Cả hai được huấn luyện ngoài giao diện rồi đăng ký vào kho tác tử. Chương 2 trình bày cơ sở lý thuyết và các công nghệ này. 

# **_1.4.3. Tác nhân_** 

Bảng 1.3 nêu ba tác nhân người dùng theo đặc tả yêu cầu phần mềm (SRS). Worker mô phỏng là luồng nền thực thi các tác vụ. Đây là tác nhân nội bộ và được mô tả cùng các ca sử dụng ở Chương 3. Người phát triển bổ sung bài báo hoặc chính sách mới là một bên liên quan không thao tác trên giao diện. Nhu cầu của bên này được đáp ứng bằng cơ chế plugin bài báo. 

**Bảng 1.3:** Tác nhân của hệ thống và nhu cầu chính 

<table><tr><th>Tác nhân</th><th>Mô tả</th><th>Nhu cầu chính</th></tr><tr><td>Nhà nghiên cứu</td><td>Thành viên nhóm nghiên cứu chạy<br/>thí nghiệm phục vụ bài báo</td><td>Kết quả tái lập và truy vết được về lần<br/>chạy đã sinh ra nó</td></tr><tr><td>Người trình diễn</td><td>Thành viên nhóm vận hành hệ thống<br/>trước hội đồng</td><td>Chạy nhanh, ít thao tác, ổn định, có<br/>phương án dự phòng</td></tr><tr><td>Người xem</td><td>Hội đồng, giảng viên phản biện</td><td>Hiểu hệ thống làm gì qua quan sát;<br/>không đọc nhầm chỉ số quan sát được<br/>thành chỉ số thật</td></tr></table>

<!-- Original PDF page 37; printed page 16 -->

![Original page 37](../images/chapter_1_p026-038/page_037.png)

Nhu cầu của ba tác nhân là cơ sở cho các yêu cầu tổng quát ở Mục 1.4.4. Nhà nghiên cứu cần tái lập và truy vết, người trình diễn cần thời gian chạy ngắn và ít thao tác. Người xem cần thấy chỉ số thật cạnh chỉ số quan sát được. 

# **_1.4.4. Yêu cầu tổng quát_** 

Yêu cầu chức năng tổng quát được gom thành bảy nhu cầu. Chương 3 đặc tả chúng thành tám nhóm yêu cầu chức năng kèm mã yêu cầu: 

1. Cấu hình, chạy thí nghiệm và xem kết quả theo từng gói tin (màn hình D1). 

2. So sánh nhiều chính sách trên cùng chuỗi kênh, kể cả khi điều kiện kênh đổi trong lúc chạy (màn hình D2). 

3. Tái lập kết quả của các bài báo, đặt số của bài báo, số của hệ thống và kết quả chạy lại rút gọn cạnh nhau (màn hình D3). 

4. Quản lý kho tác tử, từ chối tác tử không tương thích với bài báo đang chọn. 

5. Quản lý tác vụ (job), artifact kết quả và so sánh các lần chạy. 

6. Giải thích chuỗi xử lý vật lý và ý nghĩa các chỉ số. 

7. Phục vụ nhiều bài báo qua cơ chế plugin bài báo. 

Yêu cầu phi chức năng tổng quát gồm: 

- Chỉ số quan sát được luôn hiển thị kèm chỉ số thật và được ghi rõ là tín hiệu thưởng. 

- Cùng cấu hình và seed cho kết quả giống hệt, và artifact tham chiếu không bị ghi đè. 

- Điểm dữ liệu đầu tiên xuất hiện trong vòng 3 giây. Một lần chạy trình diễn (≤ 3.000 gói) xong dưới 60 giây. Mỗi kịch bản trình diễn không quá 3 thao tác chuột và 3 phút. 

- Khởi động bằng một lệnh, chạy được khi không có Internet. 

- Thêm bài báo mới chủ yếu bằng tầng lõi và đặc tả của bài đó, dùng lại khung giao diện chung. 

# **_1.4.5. Phạm vi_** 

Phiên bản được mô tả trong đồ án tích hợp hai bài báo: bài QPSK là bài mặc định, bài RIVF là bài thứ hai. Yêu cầu được lấy theo SRS v1.0 và phụ lục v2. Bản 1.0 (25/07/2026) được viết khi hệ thống chỉ có BPSK. Phụ lục v2 (23/09/2026) chuyển sang nền tảng đa bài báo với QPSK là mặc định. Khi hai bản khác nhau, đồ án theo phụ lục

<!-- Original PDF page 38; printed page 17 -->

![Original page 38](../images/chapter_1_p026-038/page_038.png)

v2, chẳng hạn ở chỗ bản 1.0 ghi “QPSK là giai đoạn 2”. Từ ngày 28/10/2026, plugin bài RIVF thay cho plugin BPSK của giai đoạn đầu. Các nội dung ngoài phạm vi gồm: 

- Huấn luyện tác tử qua giao diện. 

- Nhiều người dùng, đăng nhập, phân quyền: hệ thống chạy cục bộ cho một người dùng. 

- Triển khai đám mây, chạy phân tán: mô phỏng nặng vẫn chạy trên máy nghiên cứu theo quy trình riêng. 

- Tối ưu tốc độ bộ giải mã BP, vì có nguy cơ làm đổi thứ tự sinh số ngẫu nhiên. 

- Sinh bài báo, xuất LaTeX tự động. 

- Điều chế, mã kênh, mô hình kênh ngoài hai bài đã tích hợp. Bài JWCN chưa có trong phiên bản này. 

Hai ràng buộc chi phối thiết kế ở các chương sau. Thứ nhất, hệ thống phải chạy được ngoại tuyến. Thứ hai, hệ thống không được làm đổi thứ tự sinh số ngẫu nhiên của môi trường mô phỏng, vì mọi artifact tham chiếu và checkpoint phụ thuộc vào thứ tự đó. 

# **1.5. Kết luận chương** 

Chương 1 đã mô tả quy trình thí nghiệm trước khi có hệ thống. Quy trình này có bốn vấn đề: khó trình diễn trực tiếp, khó tái lập và truy vết qua nhiều nhánh, dễ đọc nhầm chỉ số quan sát được thành chỉ số thật, và thời gian huấn luyện dài. Bài toán chọn bộ tách sóng được trình bày ở mức người dùng cùng nhu cầu của ba bài báo. Nhóm đã khảo sát sáu loại công cụ bên ngoài theo sáu tiêu chí. Trong các công cụ được khảo sát, không công cụ nào vừa trình diễn trực tiếp, vừa đặt chỉ số quan sát được cạnh chỉ số thật, vừa đối chiếu được với bài báo. Từ đó, chương đã xác định bài toán phần mềm, tác nhân, yêu cầu tổng quát và phạm vi của MIMO-RL Lab. Bài toán phần mềm này là cơ sở để Chương 2 trình bày phần lý thuyết và các công nghệ dùng để xây dựng hệ thống.

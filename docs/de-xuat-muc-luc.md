# MỤC LỤC ĐẦY ĐỦ ĐỒ ÁN TỐT NGHIỆP ĐẠI HỌC (PTIT — KHOA CNTT)

**ĐỀ TÀI:** XÂY DỰNG GAME BÓNG CHUYỀN 2D TÍCH HỢP BOT AI HỌC TỪ HÀNH VI NGƯỜI CHƠI

---

## PHẦN ĐẦU BÁO CÁO
- TRANG BÌA & TRANG PHỤ BÌA
- NHẬN XÉT CỦA GIẢNG VIÊN HƯỚNG DẪN
- NHẬN XÉT CỦA GIẢNG VIÊN PHẢN BIỆN
- TÓM TẮT ĐỒ ÁN (TIẾNG VIỆT & ABSTRACT TIẾNG ANH)
- BẢN CAM ĐOAN
- LỜI CẢM ƠN
- BẢNG PHÂN CÔNG NHIỆM VỤ NHÓM SINH VIÊN
- MỤC LỤC
- DANH MỤC THUẬT NGỮ VÀ CHỮ VIẾT TẮT
- DANH MỤC HÌNH ẢNH
- DANH MỤC BẢNG BIỂU

---

## MỞ ĐẦU
- **1. Lý do chọn đề tài**
- **2. Mục tiêu và câu hỏi nghiên cứu**
  - 2.1. Mục tiêu tổng quát
  - 2.2. Mục tiêu cụ thể
  - 2.3. Câu hỏi nghiên cứu
- **3. Đối tượng, phạm vi và giới hạn của đề tài**
  - 3.1. Đối tượng nghiên cứu
  - 3.2. Phạm vi chức năng của hệ thống
  - 3.3. Giới hạn hiện tại của đề tài
- **4. Phương pháp nghiên cứu, thực hiện và đánh giá**
  - 4.1. Phương pháp thiết kế kiến trúc phần mềm tách lõi mô phỏng
  - 4.2. Phương pháp xây dựng Bot AI học hành vi và tái diễn tất định
  - 4.3. Phương pháp kiểm thử đa tầng và thực nghiệm đánh giá
- **5. Đóng góp chính của đồ án**
- **6. Bố cục báo cáo**

---

## CHƯƠNG 1. TỔNG QUAN ĐỀ TÀI VÀ ĐẶT VẤN ĐỀ NGHIÊN CỨU
- **1.1. Tổng quan bài toán game bóng chuyền 2D nhịp độ cao**
  - 1.1.1. Đặc trưng nhịp độ pha bóng và yêu cầu phản hồi cảm giác đánh (*game-feel*)
  - 1.1.2. Luật thi đấu bóng chuyền được mô phỏng trong hệ thống
  - 1.1.3. Hệ thống hành động kỹ thuật phức hợp và các trạng thái trận đấu
- **1.2. Bài toán tách biệt lõi mô phỏng tất định khỏi tầng trình diễn đồ họa**
  - 1.2.1. Hạn chế của mô hình gắn chặt logic gameplay vào vòng lặp engine đồ họa
  - 1.2.2. Nhu cầu dùng chung một lõi mô phỏng cho đa nền tảng (Windows/Android) và giả lập không đầu (*headless*)
  - 1.2.3. Yêu cầu giao tiếp nhị phân độ trễ thấp và đồng bộ trình diễn ở tần số 60 Hz
- **1.3. Bài toán xây dựng Bot AI học từ hành vi người chơi**
  - 1.3.1. Nguyên lý, ưu điểm và hạn chế bị bắt bài của Bot dựa trên luật cứng (*rule-based*)
  - 1.3.2. Đầu vào trạng thái không gian trận đấu và đầu ra ý định hành động của Bot
  - 1.3.3. Yêu cầu kết hợp tính đa dạng hành vi với tính hợp lệ, an toàn trong pha bóng
- **1.4. Bài toán hạ tầng dữ liệu hậu phát hành: Thống kê, Tài khoản và Nhật ký huấn luyện AI**
  - 1.4.1. Phân tách nhu cầu thống kê sự kiện người dùng thời gian thực và lưu trữ nghiệp vụ chuyên sâu
  - 1.4.2. Yêu cầu quản lý dữ liệu tài khoản cá nhân và thu thập nhật ký thao tác trận đấu gọn nhẹ, chống trùng, chịu lỗi
  - 1.4.3. Cơ chế khôi phục 100% dữ liệu huấn luyện qua tái diễn tất định và nhu cầu Dashboard tổng hợp sau phát hành
- **1.5. Tổng hợp mục tiêu và yêu cầu hệ thống**
  - 1.5.1. Yêu cầu chức năng của toàn hệ thống
  - 1.5.2. Yêu cầu phi chức năng
  - 1.5.3. Tiêu chí đánh giá mức độ hoàn thành
- **1.6. Phạm vi tổng thể 4 phân hệ của hệ thống**
  - 1.6.1. Lõi mô phỏng bóng chuyền Native C++20 ECS
  - 1.6.2. Tầng trình diễn đa nền tảng Unity 6
  - 1.6.3. Quy trình huấn luyện và suy luận Bot AI/ML
  - 1.6.4. Hệ thống hậu phương luồng kép (Firebase + VPS) và Dashboard quản trị
- **1.7. Kết luận chương 1**

---

## CHƯƠNG 2. CƠ SỞ LÝ THUYẾT VÀ CÔNG NGHỆ SỬ DỤNG
- **2.1. Kiến trúc Entity–Component–System (ECS) và mô phỏng bước thời gian cố định**
  - 2.1.1. Mô hình Thực thể (Entity), Thành phần dữ liệu (Sparse-Set Component Pool) và Hệ thống không trạng thái (System)
  - 2.1.2. Bất biến luồng một chiều `Input -> Intent -> System -> Authoritative State`
  - 2.1.3. Vòng lặp mô phỏng bước thời gian cố định (*Fixed-Timestep*) và tính tất định để tái diễn trận đấu
- **2.2. Mô hình hóa vật lý quỹ đạo giải tích và va chạm trong không gian 2D**
  - 2.2.1. Quỹ đạo tuyến tính, quỹ đạo parabol giải tích $y = a(x+b)^2 + c$ và tham số hóa độ dài cung (*Arc-Length Parameterization*)
  - 2.2.2. Đường cong bật nhảy phi tuyến nhiều giai đoạn và thời gian treo người trên đỉnh (*Apex Hang Time*)
  - 2.2.3. Phát hiện va chạm hộp bao trục quét liên tục (*Swept AABB*) và phân tách mặt xuyên thấu tối thiểu
- **2.3. Giao diện nhị phân C-ABI và kỹ thuật trình diễn tương tác trên game engine**
  - 2.3.1. Quy ước gọi hàm `extern "C"`, căn chỉnh bộ nhớ `#pragma pack`, P/Invoke Blittable không cấp phát rác và nạp động thư viện
  - 2.3.2. Điều khiển máy quay ảo Cinemachine, nội suy đường cong S (*S-Curve*) và thiết kế điều khiển cảm ứng đa chế độ
- **2.4. Học bắt chước (Behavior Cloning), Random Forest và thuật toán DAgger**
  - 2.4.1. Bài toán học bắt chước từ cặp trạng thái – hành động và hiện tượng lệch phân phối (*Distribution Shift*)
  - 2.4.2. Cây quyết định, cơ chế tập hợp của Random Forest và lý do lựa chọn cho suy luận thời gian thực
  - 2.4.3. Thuật toán DAgger kết hợp chuyên gia quy tắc và chu trình tự học trong môi trường giả lập
- **2.5. Kỹ thuật đặc trưng không gian đối xứng và phương pháp đánh giá mô hình Bot**
  - 2.5.1. Chuẩn hóa góc nhìn đối xứng qua lưới và nhóm đặc trưng vị trí – quỹ đạo – trạng thái trận
  - 2.5.2. Hiện tượng rò rỉ nhãn theo thời gian và kỹ thuật ghép nhãn lùi khung hình (*Label Shift*)
  - 2.5.3. Phương pháp chia tập theo trận/người chơi, độ đo Macro-F1, ma trận nhầm lẫn và đánh giá đối kháng trong game
- **2.6. Kiến trúc hệ thống hậu phương luồng kép, giao thức mạng và lưu trữ bền vững**
  - 2.6.1. Mô hình kết hợp dịch vụ phân tích đám mây (Firebase) và máy chủ chuyên dụng (Linux VPS)
  - 2.6.2. Giao tiếp Socket TCP khung độ dài (*Length-Prefixed*), đa luồng Thread Pool và thiết kế HTTPS REST API chỉ đọc
  - 2.6.3. Lưu trữ kết hợp tệp CSV gốc (*File-First*) và CSDL quan hệ MySQL 8 (Transaction, Idempotency, băm toàn vẹn SHA-256)
  - 2.6.4. Nguyên lý thu thập và hợp nhất dữ liệu đa nguồn cho Dashboard thống kê sau phát hành
- **2.7. Tổng hợp công nghệ và công cụ sử dụng**
  - 2.7.1. C++20, CMake, Android NDK và Axmol Engine
  - 2.7.2. Unity 6 (URP), Cinemachine và C#
  - 2.7.3. Python, pandas và scikit-learn
  - 2.7.4. Java 17, Maven, MySQL 8.0 và dịch vụ `systemd` trên Linux VPS
  - 2.7.5. Firebase và công nghệ xây dựng Web Dashboard quản trị
- **2.8. Kết luận chương 2**

---

## CHƯƠNG 3. PHÂN TÍCH VÀ THIẾT KẾ HỆ THỐNG
- **3.1. Phân tích tác nhân của hệ thống**
  - 3.1.1. Người chơi
  - 3.1.2. Bot AI đối thủ
  - 3.1.3. Quy trình huấn luyện AI (AI Training Pipeline)
  - 3.1.4. Người quản trị và vận hành hệ thống hậu phương / Dashboard
- **3.2. Phân tích các ca sử dụng chính**
  - 3.2.1. Thi đấu trận người – Bot và tùy chỉnh giao diện điều khiển
  - 3.2.2. Đồng bộ dữ liệu tài khoản, gửi sự kiện thống kê Firebase và tải nhật ký thao tác về VPS
  - 3.2.3. Truy xuất nhật ký thao tác, tái diễn tất định thu thập đặc trưng và huấn luyện – tích hợp mô hình AI
  - 3.2.4. Chạy đánh giá đối kháng tự động giữa các cấu hình Bot
  - 3.2.5. Giám sát vận hành, phục hồi dữ liệu và theo dõi thống kê sau phát hành trên Dashboard
- **3.3. Kiến trúc tổng thể và các hợp đồng ranh giới**
  - 3.3.1. Phân hệ Lõi mô phỏng Native C++20 ECS
  - 3.3.2. Phân hệ Trình diễn đa nền tảng Unity 6
  - 3.3.3. Phân hệ Tái diễn dữ liệu và Huấn luyện AI/ML
  - 3.3.4. Phân hệ Hậu phương luồng kép (Firebase + VPS) và Dashboard thống kê
  - 3.3.5. Luồng dữ liệu đầu-cuối và nguyên tắc chịu lỗi độc lập giữa các phân hệ
- **3.4. Thiết kế Lõi mô phỏng bóng chuyền Native C++20 ECS**
  - 3.4.1. Thiết kế `ComponentStorage` (9 pool, căn chỉnh chỉ mục nhân vật `0..5`) và `IntentStorage` theo nhịp
  - 3.4.2. Thiết kế đường ống 16 bước cập nhật mỗi nhịp trong `SimulationRuntime` và cổng làm chậm `1/6` toàn thế giới (*Slow-Motion*)
  - 3.4.3. Thiết kế cơ học nhảy phi tuyến, treo đỉnh `0,10 s`, cổng độ cao đập bóng `80%` và công thức hồi chiêu động theo chỉ số nhảy
  - 3.4.4. Thiết kế giao bóng tấn công 2 pha qua vạch `9 m`, kỹ thuật trượt cứu bóng (`Slide`) xoay hộp va chạm
  - 3.4.5. Thiết kế bắt tay va chạm lưới quét liên tục (*Swept Net Handshake*) và mô hình nảy sàn parabol 2 giai đoạn
  - 3.4.6. Thiết kế máy trạng thái pha bóng (`stateFrame`), quy tắc tính điểm `15` điểm và xoay vòng giao bóng
- **3.5. Thiết kế Hợp đồng C-ABI và Tầng trình diễn Unity 6**
  - 3.5.1. Thiết kế cấu trúc nhị phân `#pragma pack(4)` (`36B` đầu vào, `156B` thực thể kèm `Union 20B`, `4772B` bản chụp) và API v2 JSON
  - 3.5.2. Thiết kế bảng trạng thái hai bộ đệm `SimulationDataTable` và chuỗi tiêu thụ theo thứ tự tất định `[DefaultExecutionOrder]`
  - 3.5.3. Thiết kế bộ hợp nhất đầu vào `SpikeInputAdapter`, nút `DedicatedSpike` giữ-kéo chọn 3 mức lực đập và truy vết `InputTrace`
  - 3.5.4. Thiết kế nguyên tắc mù vật lý tầng trên (*`anim`-blindness*) cho đồng bộ hoạt ảnh và hiển thị hồi chiêu kỹ năng
  - 3.5.5. Thiết kế máy quay Cinemachine Dual-VCam, thu phóng chiến thuật `-20%` theo `Ball.lastAct` và mũi tên chỉ bóng ngoài khung hình
  - 3.5.6. Thiết kế hệ thống phản hồi bóng: 48 điểm dự đoán giao bóng, vệt đuôi bóng, sóng xung kích chạm sàn, nghiêng sân và âm thanh đa âm 8 kênh
- **3.6. Thiết kế Kiến trúc Bot lai, Dữ liệu đặc trưng và Pipeline AI/ML**
  - 3.6.1. Thiết kế cơ chế tái diễn tất định từ nhật ký thao tác sang Schema dữ liệu huấn luyện v1
  - 3.6.2. Thiết kế bộ 21 đặc trưng đầu vào, nhãn hành động và dịch nhãn theo thời gian (*Label Shift*)
  - 3.6.3. Thiết kế kiến trúc Bot lai (Luật di chuyển nền, Model chọn hành động, Vật lý chọn thời điểm nhảy và Luật chặn an toàn)
  - 3.6.4. Thiết kế quy trình chia tập, huấn luyện, vòng tự học DAgger, xuất mô hình sang C++ và cấu trúc đa phong cách `BotProfile`
- **3.7. Thiết kế Hệ thống Hậu phương Luồng Kép và Dashboard Sau Phát hành**
  - 3.7.1. Thiết kế luồng thu thập sự kiện người dùng gửi về Firebase phục vụ thống kê hành vi tổng quát
  - 3.7.2. Thiết kế luồng máy chủ VPS tự thuê: Mô hình dữ liệu tài khoản/tiến trình game của từng người chơi trên MySQL 8
  - 3.7.3. Thiết kế giao thức TCP nhận nhật ký thao tác trận đấu (giới hạn `match_id`, kích thước gói và các mã phản hồi `OK`, `OK_DUPLICATE`, `OK_CSV_ONLY`, `ERROR`)
  - 3.7.4. Thiết kế cơ chế lưu tệp gốc trước – ghi nhận CSDL sau, chống nhập trùng (*Idempotency*) và tác vụ tự động hồi phục khi MySQL gián đoạn
  - 3.7.5. Thiết kế HTTPS REST API chỉ đọc, xác thực khóa API và kiểm tra toàn vẹn `X-Row-Count` / `X-Content-SHA256` cho bên huấn luyện AI
  - 3.7.6. Thiết kế Dashboard quản trị kéo và hợp nhất dữ liệu từ cả CSDL/API trên VPS và Firebase sau phát hành
  - 3.7.7. Phân tích các lựa chọn thiết kế hậu phương và thiết kế đóng gói triển khai trên Linux VPS (`systemd`, tường lửa)
- **3.8. Kết luận chương 3**

---

## CHƯƠNG 4. CÀI ĐẶT VÀ TÍCH HỢP HỆ THỐNG
- **4.1. Môi trường phát triển, cấu trúc mã nguồn 3 nhánh và quy trình biên dịch**
  - 4.1.1. Kho mã Lõi mô phỏng C++20 và Ứng dụng khách Unity 6 (`ProjectTotNghiep`)
  - 4.1.2. Kho mã Pipeline huấn luyện và đánh giá AI (`ProjectTotNghiep-AI`)
  - 4.1.3. Kho mã Hệ thống máy chủ VPS, tích hợp Firebase và Dashboard (`ServerGame`)
  - 4.1.4. Quy trình biên dịch đa nền tảng thư viện bản địa (`SpikeCrossCore.dll` Windows `x86_64` và `libSpikeCrossCore.so` Android `arm64-v8a`)
- **4.2. Cài đặt Lõi mô phỏng bóng chuyền Native C++20 ECS**
  - 4.2.1. Khởi tạo các pool ECS, nạp cấu hình ánh xạ nút bấm và đặt lại trận đấu không rò rỉ trạng thái
  - 4.2.2. Cài đặt xử lý đầu vào người chơi, giao bóng tấn công 2 pha và cổng kiểm tra độ cao đập bóng `80%`
  - 4.2.3. Cài đặt cập nhật quỹ đạo giải tích, bắt tay va chạm lưới quét, nảy sàn 2 giai đoạn và luật tính điểm – xoay vòng
  - 4.2.4. Cài đặt con trỏ tinh chỉnh thông số trực tiếp trên RAM (`Sim_GetAttackServeConfigPtr`, `Sim_SetCharacterStats`) và xuất JSON Snapshot API v2
- **4.3. Cài đặt Cầu nối C-ABI và Tầng trình diễn Unity 6**
  - 4.3.1. Cài đặt `SpikeNativeBridge` với cơ chế nạp nóng bản sao bóng (*Shadow-Copy Hot-Reload*) trên Windows Editor và liên kết tĩnh/động trên Android
  - 4.3.2. Cài đặt `SimulationDataTable`, `SimulationEntityReader` và trình tùy chỉnh bố cục điều khiển cảm ứng (`55%..260%`)
  - 4.3.3. Cài đặt điều khiển nút `DedicatedSpike`, nút trượt `Slide`, bộ đệm vòng `InputTrace` không tạo rác bộ nhớ và chế độ tạm dừng 2 lớp
  - 4.3.4. Cài đặt `CharacterAnimationBinder`, sân đấu giả phối cảnh 2.5D (`CourtLineRenderer`, `NetView`) và bóng đổ mặt sân
  - 4.3.5. Cài đặt `CameraFollow`: chuyển mượt Cinemachine Dual-VCam, giữ khung hình người đập `0,16 s` và chỉ báo bóng bay cao
  - 4.3.6. Cài đặt `BallFeedbackPresenter`: nội suy 48 điểm theo cung parabol, vệt đuôi bóng theo đơn vị mô phỏng, sóng xung kích, bảng nổi `km/h – m` và âm thanh đa âm 8 kênh
- **4.4. Cài đặt Tái diễn dữ liệu, Pipeline AI/ML và tích hợp Bot lai**
  - 4.4.1. Cài đặt `DatasetLogger` và công cụ tái diễn nhật ký thao tác trên lõi C++20 không đầu
  - 4.4.2. Cài đặt trích xuất 21 đặc trưng, ghép nhãn lùi một khung hình và huấn luyện mô hình Random Forest
  - 4.4.3. Cài đặt `MatchRunner` không đầu, chuyên gia quy tắc và vòng tự học DAgger (mô hình `v10` vòng 2)
  - 4.4.4. Xuất mô hình thành tệp tiêu đề C++, kiểm tra khớp Golden Test và cài đặt bộ lọc chặn hành động không an toàn
  - 4.4.5. Cài đặt hệ thống `BotProfile` (phản xạ, chu kỳ quyết định, sai số mục tiêu và các phong cách cân bằng, tấn công, phòng thủ, `expert_original`)
- **4.5. Cài đặt Hệ thống Hậu phương Luồng Kép, Triển khai VPS và Dashboard**
  - 4.5.1. Cài đặt máy chủ nhận nhật ký thao tác đa luồng (`SocketServer`, `ClientHandler`) và bộ ghi tệp gốc `CsvLogWriter`
  - 4.5.2. Cài đặt quản lý CSDL tài khoản người chơi, ghi nhận trận đấu vào MySQL 8, xử lý chống trùng và tác vụ hồi phục `PendingImportJob`
  - 4.5.3. Cài đặt máy chủ HTTPS REST API chỉ đọc, xác thực khóa API và công cụ tải dữ liệu `fetch_pve_data.py` cho bên huấn luyện AI
  - 4.5.4. Cài đặt luồng thu thập sự kiện Firebase và xây dựng Dashboard tổng hợp dữ liệu từ VPS & Firebase
  - 4.5.5. Đóng gói JAR cấu hình ngoài (`application.properties`), triển khai dịch vụ nền `systemd`, tường lửa trên Ubuntu VPS và hiện trạng ghép nối cuối với Unity Client (`LogUploader.cs`)
- **4.6. Kết luận chương 4**

---

## CHƯƠNG 5. KIỂM THỬ VÀ ĐÁNH GIÁ KẾT QUẢ
- **5.1. Chiến lược và môi trường kiểm thử đa tầng**
  - 5.1.1. Kiểm thử đơn vị và hợp đồng nhị phân
  - 5.1.2. Kiểm thử tích hợp liên phân hệ
  - 5.1.3. Kiểm thử hồi quy tự động không ảnh chụp màn hình (*Log-Only Acceptance Gate*)
  - 5.1.4. Thực nghiệm đánh giá đầu-cuối (*End-to-End*)
- **5.2. Kiểm thử Lõi mô phỏng C++20 và Hợp đồng C-ABI**
  - 5.2.1. Kiểm thử hợp đồng đầu vào, cổng nhảy `80%`, hồi chiêu động và bẫy va chạm góc lưới (`P02InputContractTest`)
  - 5.2.2. Kiểm thử độ phủ lược đồ bit-exact (`SimSnapshotCoverageTest` — `68` điểm kiểm tra trên `13` pool dữ liệu)
  - 5.2.3. Kiểm thử tính nhất quán đặt lại trận đấu (`T01`), tính trung lập chẩn đoán (`T02`) và tính tất định hạt giống (`T03`) phục vụ tái diễn log
  - 5.2.4. Kiểm thử bộ giải mã C# độc lập (`UnityDecoderHarness`) và đối chiếu tái diễn 100% nhật ký thao tác cho AI
  - 5.2.5. Đánh giá hiệu năng mô phỏng không đầu đa trận và vận hành thực tế trên Windows / Android
- **5.3. Kiểm thử Tầng trình diễn Unity 6**
  - 5.3.1. Kiểm thử ánh xạ 8 hành động, nút `DedicatedSpike` kéo chọn lực và truy vết `InputTrace` (`P02`)
  - 5.3.2. Kiểm thử đồng bộ hoạt ảnh `SimAnimId`, chuyển cảnh Cinemachine Dual-VCam và thu phóng theo `Ball.lastAct` (`P03`)
  - 5.3.3. Kiểm thử xem trước 48 điểm giao bóng, vệt bóng, sóng xung kích chạm đất và âm thanh đa âm 8 kênh (`P04`)
- **5.4. Kiểm thử và Thực nghiệm đánh giá Mô hình Bot AI**
  - 5.4.1. Kiểm thử pipeline Python, `BotProfile`, Golden Test khớp tuyệt đối Python – C++ và kiểm tra mã băm hồi quy mô hình `v10`
  - 5.4.2. Đánh giá mô hình ngoại tuyến (*Offline*): độ đo Macro-F1 và phân tích ma trận nhầm lẫn
  - 5.4.3. Thực nghiệm đối kháng trong game trên `MatchRunner`: Bot luật đối đầu Bot học máy (`v10` vòng 2) và khả năng tái lập theo hạt giống
  - 5.4.4. Phân tích chi tiết chất lượng lối chơi của `v10` vòng 2 (tỷ lệ thắng, chuỗi phối hợp `Set–Jump–Spike`, cứu bóng `Bump`, nguyên nhân ghi/mất điểm)
  - 5.4.5. Phân tích các kết quả âm và bài học thực nghiệm (học tự bắt chước thuần túy không cải thiện, giới hạn của huấn luyện thêm, đánh đổi giữa sức mạnh và độ đa dạng)
- **5.5. Kiểm thử Hệ thống Hậu phương Luồng Kép, VPS và Dashboard**
  - 5.5.1. Kiểm thử chức năng nhận nhật ký hợp lệ, từ chối gói sai định dạng và xử lý mất kết nối giữa chừng
  - 5.5.2. Kiểm thử chống gửi trùng `match_id` tuần tự và đồng thời
  - 5.5.3. Kiểm thử độ tin cậy khi MySQL tạm ngừng (`OK_CSV_ONLY`) và cơ chế tự động hồi phục của tác vụ chạy nền
  - 5.5.4. Kiểm thử chịu tải 20 kết nối gửi đồng thời từ bên ngoài qua Internet tới VPS
  - 5.5.5. Kiểm thử bảo mật HTTPS REST API (xác thực khóa, chống chèn mã SQL, chặn đọc tệp ngoài thư mục và kiểm chứng toàn vẹn `SHA-256`)
  - 5.5.6. Kiểm thử lưu trữ dữ liệu tài khoản người chơi, luồng sự kiện Firebase và đối chiếu số liệu tổng hợp trên Dashboard
- **5.6. Đánh giá tổng hợp và các nguy cơ ảnh hưởng đến độ tin cậy (*Threats to Validity*)**
  - 5.6.1. Đối chiếu kết quả đạt được với các yêu cầu chức năng và phi chức năng ở Chương 1
  - 5.6.2. Quy mô dữ liệu người chơi thật và phạm vi đánh giá trực tiếp người – Bot hiện tại
  - 5.6.3. Trạng thái hoàn thiện tích hợp cuối của bộ tải nhật ký trực tiếp trong bản dựng Unity
  - 5.6.4. Giới hạn bảo mật đường truyền TCP thô, chứng chỉ HTTPS tự ký, phân quyền dịch vụ `systemd` và chưa xếp hạng Elo tự động cho `BotProfile`
- **5.7. Kết luận chương 5**

---

## CHƯƠNG 6. KẾT LUẬN VÀ HƯỚNG PHÁT TRIỂN
- **6.1. Tổng kết các kết quả đạt được của đồ án**
  - 6.1.1. Về Lõi mô phỏng bóng chuyền Native C++20 ECS
  - 6.1.2. Về Hợp đồng C-ABI và Tầng trình diễn đa nền tảng Unity 6
  - 6.1.3. Về Quy trình tái diễn tất định và Bot AI học hành vi người chơi
  - 6.1.4. Về Hệ thống hậu phương luồng kép (Firebase + VPS) và Dashboard quản trị sau phát hành
- **6.2. Đánh giá mức độ đáp ứng mục tiêu đề tài**
  - 6.2.1. Các mục tiêu đã hoàn thành trọn vẹn
  - 6.2.2. Các mục tiêu hoàn thành ở mức nguyên mẫu / đang ghép nối bước cuối
- **6.3. Hướng hoàn thiện kỹ thuật trong ngắn hạn**
  - 6.3.1. Khép kín chu trình tự động tải nhật ký thao tác và đồng bộ tài khoản trực tiếp từ bản dựng phát hành Unity
  - 6.3.2. Tăng cường an toàn vận hành máy chủ (TLS cho cổng nhận log, chứng chỉ số tên miền chuẩn, giới hạn tần suất gọi API, tài khoản dịch vụ đặc quyền tối thiểu và sao lưu định kỳ)
- **6.4. Hướng nghiên cứu và mở rộng trong tương lai**
  - 6.4.1. Mở khóa thể thức thi đấu `3v3` đầy đủ và phát triển máy chủ đấu trực tuyến có thẩm quyền (*Server-Authoritative PvP*) đa phân mảnh (`Chunk`) song song
  - 6.4.2. Xây dựng đấu trường tự động (*Arena*), xếp hạng Elo, cá nhân hóa phong cách và độ khó thích ứng theo hồ sơ người chơi
  - 6.4.3. Nghiên cứu Học tăng cường (*Reinforcement Learning*) và mô hình học chuỗi thời gian cho canh nhịp hành động trên không

---

## TÀI LIỆU THAM KHẢO

---

## PHỤ LỤC
- **Phụ lục A.** Bảng ánh xạ byte Hợp đồng nhị phân C-ABI (`36B / 156B / 4772B`) và lược đồ JSON Snapshot API v2
- **Phụ lục B.** Bảng thông số vật lý, đường cong nhảy, thời gian hồi chiêu động và máy trạng thái pha bóng trong `SystemConf.h`
- **Phụ lục C.** Lược đồ dữ liệu tái diễn v1 và danh mục chi tiết bộ 21 đặc trưng huấn luyện AI
- **Phụ lục D.** Cấu hình siêu tham số mô hình `selfplay_expert_v10` vòng 2 và bảng tham số các `BotProfile`
- **Phụ lục E.** Đặc tả giao thức TCP Length-Prefixed, danh mục điểm cuối HTTPS REST API và lược đồ CSDL MySQL (bảng tài khoản & trận đấu)
- **Phụ lục F.** Cấu hình dịch vụ `systemd` trên Linux VPS và kiến trúc kết nối nguồn dữ liệu của Dashboard thống kê
- **Phụ lục G.** Hướng dẫn lệnh biên dịch đa nền tảng (Windows `.dll`, Android `.so`, Unity 6) và tái lập toàn bộ các bộ kiểm thử tự động
- **Phụ lục H.** Đạo đức nghiên cứu, quyền riêng tư dữ liệu người chơi và minh bạch việc sử dụng công cụ hỗ trợ trong quá trình thực hiện đồ án

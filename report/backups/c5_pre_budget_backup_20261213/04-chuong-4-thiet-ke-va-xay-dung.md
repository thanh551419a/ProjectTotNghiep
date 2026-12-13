# CHƯƠNG 4. THIẾT KẾ VÀ XÂY DỰNG HỆ THỐNG

Chương 4 trình bày các quyết định kiến trúc, thiết kế kỹ thuật và kết quả xây dựng hệ thống. Trọng tâm của chương là kiến trúc phân hệ Game (tổ chức lõi mô phỏng C++20 ECS, giải pháp xử lý cơ học vật lý bóng chuyền, hệ thống tiến trình người chơi, giao diện – điều khiển – hiệu ứng trên Unity 6, cơ chế lưu trữ và cầu nối nhị phân đa nền tảng), kết hợp tổng hợp thiết kế của phân hệ Server và kiến trúc nạp mô hình học máy vào hệ thống điều khiển đối thủ.

## 4.1. Thiết kế và xây dựng phần Game

### 4.1.1. Kiến trúc lõi mô phỏng và tổ chức các thành phần

Quyết định kiến trúc nền tảng của phân hệ Game là đặt toàn bộ trạng thái và quy tắc thi đấu vào một thư viện C++20 độc lập hoàn toàn với Unity. Thay vì biểu diễn cầu thủ, bóng và lưới bằng các đối tượng kế thừa rời rạc trên vùng nhớ động, toàn bộ dữ liệu của một trận đấu được quản lý tập trung theo mô hình ECS tập thưa như thể hiện trên Hình 4.1.

![Hình 4.1. Biểu đồ lớp kiến trúc ECS, kho thành phần tập thưa ComponentStorage và kho ý định IntentStorage.](../docs/diagrams/BD03_KienTrucECS_ComponentStorage.png)

*Hình 4.1. Biểu đồ lớp kiến trúc ECS, kho thành phần tập thưa ComponentStorage và kho ý định IntentStorage.*

Kiến trúc dữ liệu trên Hình 4.1 dựa trên ba nguyên tắc thiết kế nhằm đảm bảo hiệu năng thời gian thực và tính tất định:
- **Phân tách dữ liệu theo vòng đời:** Hệ thống chia dữ liệu thành ba vùng riêng biệt gồm *kho chỉ số nhân vật* (lưu bốn chỉ số ít thay đổi suốt trận), *kho trạng thái có thẩm quyền* (`ComponentStorage`, lưu tọa độ, kích thước, vận tốc, trạng thái nhảy, hồi chiêu, thể lực, quỹ đạo bóng và tỷ số tồn tại xuyên suốt các nhịp) và *kho ý định ngắn hạn* (`IntentStorage`, chỉ giữ yêu cầu di chuyển, hành động của nhịp hiện tại và được xóa sạch ở đầu mỗi nhịp).
- **Cấu trúc lưu trữ tập thưa không cấp phát động:** Mỗi loại thành phần nằm trong một hồ chứa mảng đặc liên tiếp đi kèm bảng chỉ mục thưa, đồng thời tách riêng tọa độ quả bóng khỏi nhóm hồ chứa nhân vật để các bước duyệt cầu thủ không phải rẽ nhánh kiểm tra loại thực thể. Hệ thống định nghĩa sẵn 8 khe định danh thực thể (hiện kích hoạt cầu thủ người chơi, đối thủ máy, bóng và lưới cho chế độ 1 đấu 1, đồng thời dự phòng 4 khe đồng đội cho khả năng mở rộng 3 đấu 3).
- **Nguyên tắc một điểm ghi trạng thái:** Các bộ thu nhận điều khiển từ người chơi hay Bot AI tuyệt đối không sửa trực tiếp tọa độ hay vận tốc bóng, mà chỉ ghi ý định vào `IntentStorage`.

Trên nền cấu trúc dữ liệu đó, mỗi nhịp mô phỏng $\Delta t = 1/60\text{ s}$ vận hành theo một đường ống tuần tự cố định được mô tả trên Hình 4.2.

![Hình 4.2. Biểu đồ hoạt động chu trình Nhịp mô phỏng 60 Hz và thứ tự thực thi 16 bước hệ thống ECS.](../docs/diagrams/BD04_ChuTrinhTick60Hz_ThuTuHeThongECS.png)

*Hình 4.2. Biểu đồ hoạt động chu trình Nhịp mô phỏng 60 Hz và thứ tự thực thi 16 bước hệ thống ECS.*

Thay vì để các sự kiện tương tác kích hoạt ngẫu nhiên theo thứ tự gọi hàm của khung hình đồ họa, chu trình trên Hình 4.2 khóa chặt bốn pha xử lý nối tiếp nhau:
1. **Kiểm soát nhịp trận đấu và chuyển động chậm:** Kiểm tra điều kiện đóng băng cuối trận và cổng chuyển động chậm toàn cục. Khi có cú đập bóng kích hoạt chuyển động chậm (kéo dài 167 ms ở tỷ lệ làm chậm 1/10 tốc độ thế giới), lõi vẫn ghi nhận thao tác nhấn phím mới của người chơi để không mất lệnh, nhưng chỉ tiến hành bước cập nhật vật lý ở mỗi nhịp thứ 10 và tự động ngắt chuyển động chậm ngay khi bóng chạm sàn.
2. **Thu nhận và kiểm định ý định hành động:** Thu thập đầu vào của người chơi và quyết định của `AIInputSystem`, giải quyết trạng thái tích lực giao bóng tấn công, sau đó kiểm tra điều kiện hồi chiêu và tư thế trên không trước khi chấp nhận hành động.
3. **Cập nhật động học, tương tác bóng và va chạm:** Tiến hành máy trạng thái nhảy hai pha, kiểm tra giao cắt hộp biên người – bóng để sinh quỹ đạo mới, cập nhật vị trí thực thể tại một điểm tích hợp duy nhất, dịch chuyển bóng theo cung parabol và giải quyết phản xạ va chạm lưới.
4. **Đánh giá luật thi đấu và kết xuất bản chụp:** Xét điều kiện bóng chạm sàn hoặc lỗi quá 3 chạm để tính điểm, đổi quyền giao bóng, đồng bộ mã hoạt ảnh nhân vật và đóng gói bản chụp trạng thái xuất sang tầng trình diễn.

### 4.1.2. Thiết kế xử lý hành động, vật lý và luật thi đấu

Để tạo cảm giác điều khiển có chiều sâu chiến thuật và triệt tiêu các lỗi vật lý thường gặp ở trò chơi hai chiều, các cơ học cầu thủ và vật lý bóng được thiết kế bằng bộ quy tắc tham số hóa tập trung như tóm tắt tại Bảng 4.1.

**Bảng 4.1. Thiết kế các cơ chế động học nhân vật, thể lực và hành động cốt lõi trong lõi mô phỏng**

| Cơ chế gameplay | Giải pháp thiết kế và lý do lựa chọn | Thông số thiết kế chính |
|---|---|---|
| **Động học nhảy hai pha & Ngưỡng đập bóng** | Chia pha bay lên thành giai đoạn bứt tốc nhanh đầu cú nhảy kèm khoảng treo ngắn ở đỉnh nhảy giúp người chơi có cửa sổ thời gian hợp lý để canh đập bóng; khóa lệnh đập cho tới khi đạt ngưỡng độ cao tối thiểu để ngăn động tác đập bóng sát đất thiếu tự nhiên. | Độ cao nhảy 2,50–4,00 m theo chỉ số; 70% thời gian đầu đạt 80% độ cao; treo đỉnh 0,10 s; mở khóa đập bóng từ 80% độ cao cực đại. |
| **Hồi chiêu hành động theo tiếp xúc thực** | Riêng động tác đỡ bóng bước một (`Bump`) chỉ kích hoạt thời gian hồi chiêu khi thực sự chạm vào bóng, tránh làm người chơi bị khóa cứng nhân vật khi phán đoán bấm sớm ở xa bóng. | Phát bóng: 0 ms; Đỡ bóng: 300 ms (chỉ tính khi có tiếp xúc bóng). |
| **Giao bóng tấn công hai giai đoạn** | Cho phép nhấn giữ nút đỡ bóng ở đầu pha để tích lực chọn góc tung bóng, nhả nút để tung bóng sống lên không và cho phép người giao bóng bật nhảy vượt qua vạch biên 9 m trên không để đập bóng (nếu rơi xuống sân mà chưa chạm bóng sẽ bị kẹp lùi lại sau vạch biên). | Chu kỳ quét quỹ đạo tung bóng 60 bước; gán quyền chạm gần nhất nhưng giữ số chạm đội bằng 0 khi bóng vừa rời tay tung. |
| **Thể lực phòng thủ & Trượt cứu bóng** | Tạo sự đánh đổi chiến thuật: đứng đỡ trực diện các cú đập mạnh làm hao hụt thể lực (khi thể lực xuống thấp làm giảm tốc độ chạy, sức bật và phát sinh xác suất đỡ văng bóng), trong khi kỹ năng bay người cứu bóng (`Slide`) lao nhanh sát sàn không tốn thể lực và miễn nhiễm đỡ văng nhưng có pha hồi tư thế đứng dậy cố định. | Ngưỡng xuất hiện rủi ro đỡ văng khi thể lực dưới 65%; trượt cứu bóng kéo dài 750 ms (60% thời gian lao ngang tốc độ 1,65 lần, 40% thời gian đứng dậy). |

Sự phối hợp giữa các quy tắc kiểm tra hồi chiêu, ngưỡng độ cao 80%, suy giảm thể lực và giới hạn biên di chuyển của cầu thủ được thể hiện trên Hình 4.3.

![Hình 4.3. Biểu đồ hoạt động xử lý đầu vào, hành động, thể lực và di chuyển nhân vật.](../docs/diagrams/BD06_XuLyInput_HanhDong_DiChuyen_NhanVat.png)

*Hình 4.3. Biểu đồ hoạt động xử lý đầu vào, hành động, thể lực và di chuyển nhân vật.*

Đối với chuyển động của quả bóng (Hình 4.4), lõi mô phỏng giải quyết ba bài toán vật lý trọng tâm:
- **Khởi tạo parabol an toàn số học:** Mọi phép hạ thấp đỉnh cung bóng cho các cú đập gắt đều được thực hiện trước bước kiểm tra điều kiện đỉnh cao hơn vị trí bóng hiện tại ($c \ge y_0$), đảm bảo biểu thức dưới căn trong công thức (2.2) luôn không âm và không bao giờ phát sinh giá trị lỗi dấu phẩy động (`NaN`).
- **Xử lý va chạm lưới mỏng bằng đoạn quét ngang:** Do bề dày lưới chỉ rộng 0,10 m, một cú đập tốc độ cao có thể đi xuyên qua vùng lưới giữa hai nhịp rời rạc. Hệ thống kiểm tra đoạn quét liên tục giữa vị trí đầu nhịp và cuối nhịp; nếu đường bay cắt qua vùng lưới ở độ cao thấp hơn mép lưới, quả bóng được kẹp sát vào biên hộp lưới để bộ phân loại va chạm xác định chính xác phản xạ nảy qua băng trên (khi va vào đỉnh lưới) hoặc dội ngược giảm tốc (khi va vào mặt bên), loại bỏ hoàn toàn hiện tượng xuyên lưới hay kẹt bóng tại góc trên của lưới.
- **Nảy sàn hai giai đoạn sau ghi điểm:** Khi bóng chạm mặt sàn, điểm số được chốt ngay nhưng quả bóng không biến mất đột ngột mà tiếp tục nảy tự nhiên trong 50 nhịp đếm lùi (giai đoạn đầu bật nảy theo dư lực cú đập lớn, giai đoạn sau giảm dần độ cao và tốc độ lăn trên sàn) trước khi chuyển sang pha phát bóng mới.

![Hình 4.4. Biểu đồ hoạt động tính toán quỹ đạo bóng parabol, xét va chạm lưới quét ngang, nảy sàn hai giai đoạn và chấm điểm.](../docs/diagrams/BD07_QuyDaoBong_VaChamLuoi_NaySan_TinhDiem.png)

*Hình 4.4. Biểu đồ hoạt động tính toán quỹ đạo bóng parabol, xét va chạm lưới quét ngang, nảy sàn hai giai đoạn và chấm điểm.*

Toàn bộ vòng đời chuyển trạng thái của một pha bóng — từ lúc cầm bóng chờ giao, nạp lực giao bóng tấn công, bóng sống trong pha (1 đến 3 chạm), kích hoạt chuyển động chậm khi đập bóng, nảy sàn sau ghi điểm cho tới trạng thái đóng băng khi có bên thắng chung cuộc — được tổng hợp trên biểu đồ trạng thái Hình 4.5.

![Hình 4.5. Biểu đồ trạng thái vòng đời trận đấu và pha bóng trong lõi mô phỏng.](../docs/diagrams/BD08_MayTrangThai_TranDau_PhaBong_NhanVat.png)

*Hình 4.5. Biểu đồ trạng thái vòng đời trận đấu và pha bóng trong lõi mô phỏng.*

### 4.1.3. Thiết kế nhân vật, đội hình và tiến trình người chơi

Hệ thống tiến trình ngoài trận đấu được thiết kế theo hướng điều khiển bằng dữ liệu cấu hình (*data-driven*): toàn bộ danh mục cầu thủ, trọng số tuyển mộ, công thức chi phí nâng cấp và thông số đối thủ của các màn chơi được tách ra tệp cấu hình JSON chuẩn thay vì gán cứng trong mã lệnh C#, giúp cân bằng kinh tế trò chơi linh hoạt. Quy mô thiết kế các thành phần tiến trình được tổng hợp tại Bảng 4.2.

**Bảng 4.2. Tổng hợp thiết kế hệ thống cầu thủ, kinh tế nâng cấp và chế độ chơi**

| Thành phần | Quy tắc thiết kế nghiệp vụ | Quy mô dữ liệu đã xây dựng |
|---|---|---|
| **Hệ thống cầu thủ & Bậc hiếm** | Mỗi cầu thủ gắn với vị trí chuyên môn, bốn chỉ số khởi điểm, trần từng chỉ số và tổng bể điểm tiềm năng tối đa tăng dần theo bậc hiếm. | 18 vận động viên thuộc 3 vị trí (WS, MB, Se) phân bố trên 13 bậc hiếm (D- đến S). |
| **Nâng cấp & Nâng bậc giới hạn** | Kiểm tra đồng thời trần từng chỉ số và trần tổng bể điểm khi nâng cấp bằng Vàng + EXP; sử dụng Đá nâng bậc cùng hạng hiếm để mở khóa các mốc nâng bậc giới hạn và ghép đá theo tỷ lệ 3 viên bậc thấp đổi 1 viên bậc kế tiếp. | 4 chỉ số cơ bản (cập nhật OVR tự động); 5 mốc nâng bậc (+1..+5); 13 hạng đá nâng bậc. |
| **Tuyển mộ (Gacha)** | Rút ngẫu nhiên có trọng số cho gói đơn và gói 10 lượt ưu đãi 10% chi phí; tự động chuyển đổi cầu thủ quay trùng và khóa bảo vệ không cho phép bán cầu thủ cuối cùng đang ra sân. | Gói 1 lượt (50 Kim cương) và gói 10 lượt (450 Kim cương). |
| **Chiến dịch PvE & Đấu cược PvP** | Tích hợp 3 màn hướng dẫn tương tác trực tiếp vào đầu chuỗi PvE (luôn cấp 3 sao khi hoàn thành), nối tiếp bởi các màn đấu trùm chấm 1–3 sao theo hiệu số điểm; chế độ đấu trường cho phép đặt cược Kim cương nhận thưởng gấp đôi. | 11 màn PvE (3 màn hướng dẫn + 8 màn chiến dịch); 6 đối thủ đặt cược (mức cược 3–10 Kim cương). |

### 4.1.4. Thiết kế giao diện, điều khiển và hiệu ứng phản hồi

Tầng trình diễn trên Unity 6 tuân thủ nguyên tắc kiến trúc một chiều: không một thành phần giao diện, máy quay hay hoạt ảnh nào tự suy đoán trạng thái vật lý từ vị trí hiển thị, mà tất cả đều đọc trạng thái đã được lõi C++20 xác nhận. Bốn giải pháp thiết kế trải nghiệm người dùng trọng tâm gồm:

1. **Điều khiển cảm ứng ngữ cảnh và bộ chọn lực đập kéo – thả:** Nút hành động chính tự chuyển đổi vai trò giữa bật nhảy dưới mặt đất và đập bóng khi trên không (đồng thời khóa lệnh đập khi cầu thủ đang cầm bóng chờ giao để tránh phát hoạt ảnh sai ngữ cảnh). Khi nhấn giữ nút đập từ 0,22 giây trở lên và vuốt nhẹ, người chơi có thể chuyển đổi trực quan giữa ba chế độ bỏ nhỏ, đập tiêu chuẩn và đập mạnh mà không làm cướp cò cú đánh; ngoài ra chế độ tạm dừng hai tầng cho phép kéo thả vị trí và phóng đại kích thước cụm phím từ 55% đến 260%.
2. **Màn hướng dẫn gắn trực tiếp trên cảnh và bản địa hóa Việt – Anh:** Trong ba cảnh hướng dẫn tương tác, các bảng chỉ dẫn cỡ chữ lớn cho màn hình di động cùng hình bóng gợi ý tư thế theo phong cách nét viền sáng (*outline silhouette*) được bố trí trực tiếp trên cây phân cấp của cảnh thay vì sinh ngầm hoàn toàn bằng mã lệnh, giúp căn chỉnh trực quan và hỗ trợ chuyển đổi ngôn ngữ Việt – Anh tức thời trên toàn bộ trò chơi.
3. **Hệ thống máy quay ảo kép theo diễn biến pha bóng:** Sử dụng hai máy quay ảo Cinemachine phối hợp giữa góc nhìn bao quát toàn sân 2,5D và góc thu phóng cận cảnh trong khoảnh khắc đập bóng chuyển động chậm (tự trả về góc rộng ngay khi bóng chạm sàn), kết hợp điều chỉnh độ mở khung hình theo giai đoạn dàn xếp tấn công và hiệu ứng rung nhẹ màn hình một nhịp khi đập trúng bóng.
4. **Hoạt ảnh dòng thời gian độc lập và phản hồi đa kênh:** Khi thế giới vật lý giảm xuống 1/10 tốc độ trong pha chuyển động chậm, bộ phát hoạt ảnh nhân vật được tách sang tốc độ thời gian hiển thị riêng mượt hơn để tránh hiện tượng giật khung ảnh, đồng thời tự động đặt lại sạch trạng thái hoạt ảnh khi chuyển màn chơi. Đi kèm là đường dự báo giao bóng 48 chấm đồng bộ trực tiếp với tham số trong bộ nhớ C++, hiệu ứng khói – sóng chấn động tại điểm va chạm và bộ trộn âm thanh 8 kênh đa âm không ngắt tiếng.

### 4.1.5. Thiết kế lưu trữ dữ liệu và kết nối C++ - Unity

Ở tầng hạ tầng dữ liệu và giao tiếp liên ngôn ngữ, phân hệ Game giải quyết ba yêu cầu kỹ thuật cốt lõi về độ tin cậy và hiệu năng:

**Thứ nhất, lưu trữ tiến trình nguyên tử có sao lưu dự phòng:** Mỗi khi cập nhật hồ sơ người chơi, dữ liệu JSON mới được ghi hoàn tất ra tệp tạm trước, sau đó bản lưu hợp lệ hiện tại được chuyển thành bản sao lưu dự phòng rồi mới đổi tên tệp tạm thành tệp chính, ngăn ngừa mất trắng tiến trình nếu ứng dụng bị đóng đột ngột giữa lúc ghi.

**Thứ hai, cấu hình hình học mặt sân nạp từ JSON lúc chạy trên Android IL2CPP:** Trong quá trình đóng gói bản di động Android (`arm64-v8a` IL2CPP), việc lưu trực tiếp các cấu trúc đỉnh lưới mặt sân hình thang 2,5D dưới dạng trường tuần tự hóa gắn sẵn trong tệp cảnh nhị phân của Unity gây ra lỗi cắt cụt dữ liệu khi nạp các cảnh hướng dẫn và thi đấu trên thiết bị. Để giải quyết triệt để mà vẫn giữ nguyên vẹn diện mạo và tọa độ vạch sân đã căn chỉnh thủ công của từng màn, toàn bộ dữ liệu hình học, màu sắc và lớp hiển thị mặt sân của bốn cảnh sân đấu được trích xuất thành các tệp cấu hình JSON độc lập đóng gói kèm trò chơi, từ đó dựng lại lưới mặt sân một cách tất định, lũy đẳng ngay khi khởi chạy cảnh.

**Thứ ba, cầu nối nhị phân C-ABI không rác bộ nhớ và bảng trạng thái hai bộ đệm:** Luồng trao đổi dữ liệu mỗi nhịp 60 Hz giữa Unity C# và thư viện C++20 `SpikeCrossCore` được thể hiện trên Hình 4.6.

![Hình 4.6. Biểu đồ tuần tự giao tiếp qua Hợp đồng giao diện nhị phân C (C-ABI) và cập nhật Tầng trình diễn Unity 6.](../docs/diagrams/BD05_GiaoTiepABI_Unity_Cpp_VaTrinhDien.png)

*Hình 4.6. Biểu đồ tuần tự giao tiếp qua Hợp đồng giao diện nhị phân C (C-ABI) và cập nhật Tầng trình diễn Unity 6.*

Như minh họa trên Hình 4.6, giao diện nhị phân khóa cứng ba cấu trúc phẳng căn chỉnh 4 byte (kiểm tra tự động bằng `static_assert` lúc biên dịch C++; chi tiết bố cục trường và danh mục hàm xuất xem tại Phụ lục A.1 và A.2): gói đầu vào `Input` (36 byte), bản ghi mỗi thực thể `SimEntityData` (156 byte, có vùng `union` 20 byte mang thông số quỹ đạo cho bóng hoặc hoạt ảnh, hồi chiêu và phần trăm thể lực cho nhân vật) và bản chụp toàn trận `NativeSimData` (4.772 byte). Đầu mỗi nhịp vật lý, bộ điều phối phía Unity gửi 36 byte đầu vào qua hàm `Get_data`, nhận về 4.772 byte bản chụp nạp vào bộ đệm sau của bảng `SimulationDataTable` rồi hoán đổi bộ đệm trước/sau. Tiếp đó, các bộ tiêu thụ độc lập lần lượt đọc bản chụp đã công bố theo thứ tự cố định: bộ đọc thực thể cập nhật vị trí và hoạt ảnh trước, kế tiếp là bộ hiệu ứng bóng – âm thanh, hệ thống máy quay và cuối cùng là giao diện HUD. Ngoài ra, trên môi trường phát triển Windows, cầu nối hỗ trợ nạp lại thư viện động qua bản sao bóng (*shadow-copy*), cho phép cập nhật bản biên dịch C++ mới mà không phải khởi động lại Unity Editor.

### 4.1.6. Kết quả xây dựng và đóng gói trò chơi

Từ cùng một nguồn mã mô phỏng C++20 và dự án Unity 6, hệ thống được biên dịch ra hai gói sản phẩm hoàn chỉnh: bản thực thi máy tính Windows (`x86_64` liên kết `SpikeCrossCore.dll`, đồng thời dùng chung cho trình kiểm chứng giải mã `.NET` độc lập) và gói cài đặt di động Android APK (`arm64-v8a` biên dịch chéo qua Android NDK tạo `libSpikeCrossCore.so` kết hợp Unity IL2CPP). Tổ chức 12 cảnh màn hình trong bản đóng gói sản phẩm được tổng hợp tại Bảng 4.3.

**Bảng 4.3. Tổ chức 12 cảnh màn hình trong bản đóng gói sản phẩm đa nền tảng**

| Thứ tự đóng gói | Tên cảnh | Phân nhóm chức năng | Vai trò trong sản phẩm |
|---|---|---|---|
| 0 | `MainMenu` | Sảnh & Điều hướng | Màn hình khởi động, nạp phiên dữ liệu, hiển thị cầu thủ đại diện, tài nguyên và cài đặt chung. |
| 1 | `PvECampaign` | Tiến trình chiến dịch | Bản đồ 11 màn PvE (3 màn hướng dẫn + 8 màn đấu đối thủ máy) và theo dõi mốc sao. |
| 2 | `PvPArena` | Đấu trường đặt cược | Sảnh chọn 6 đối thủ máy phân hạng và thiết lập mức cược Kim cương. |
| 3 | `ShopScouting` | Kinh tế & Tuyển mộ | Cửa hàng chiêu mộ vận động viên 1 lượt và 10 lượt theo 13 bậc hiếm. |
| 4 | `PlayerManagement` | Quản lý đội hình | Danh sách cầu thủ sở hữu, chọn nhân vật ra sân và thanh lý cầu thủ trùng. |
| 5 | `PlayerUpgrade` | Phát triển cầu thủ | Phân bổ Vàng, EXP nâng 4 chỉ số cơ bản và nâng bậc giới hạn (+1..+5). |
| 6 | `InventoryVault` | Kho vật phẩm | Quản lý 13 hạng đá nâng bậc và bàn chế tác ghép đá ba đổi một. |
| 7 | `New Scene` | Đấu tự do & Kiểm thử | Sân thi đấu tiêu chuẩn 15 điểm và môi trường neo cho các bộ kiểm thử tự động. |
| 8 | `GameplayStage` | Sân thi đấu chính | Cảnh thi đấu dùng chung cho các màn PvE chính thức và Đấu trường đặt cược. |
| 9 – 11 | `TutorialStage1..3` | Hướng dẫn tương tác | Ba cảnh sân huấn luyện trực quan ở đầu lộ trình PvE (tự động cấp 3 sao khi hoàn thành). |

## 4.2. Thiết kế và xây dựng phần Server

*(Ghi chú phạm vi: Nội dung mục 4.2 tổng hợp kiến trúc và thiết kế đã xác minh từ tài liệu báo cáo nhánh Server `BaoCaoDoAn.md`; các chi tiết lệnh khởi tạo chỉ mục và tham số tệp cấu hình được đặt tại Phụ lục B).*

### 4.2.1. Kiến trúc server và giao thức truyền log

Dịch vụ thu thập nhật ký của nhánh Server được xây dựng bằng Java 17 theo kiến trúc phân lớp tách biệt luồng ghi nhật ký và luồng đọc dữ liệu huấn luyện:
- **Tầng tiếp nhận và kiểm tra hợp lệ:** Quản lý cổng nhận nhật ký bằng nhóm luồng kích thước cố định (`FixedThreadPool`), giải mã khung bản tin UTF-8 và kiểm tra giới hạn kích thước cùng cấu trúc các gói `Start`, `Action`, `End`.
- **Tầng lưu trữ và chịu lỗi gián đoạn:** Thực hiện ghi lưu lũy đẳng vào MongoDB; trường hợp kết nối cơ sở dữ liệu gặp sự cố, bộ ghi dự phòng chuyển nguyên gói tin xuống tệp dòng JSON (`.jsonl`) trên đĩa để tác vụ nền định kỳ phát lại sau khi MongoDB phục hồi.
- **Tầng cung cấp dữ liệu cho AI:** Dịch vụ HTTP/HTTPS tách biệt chỉ mở phương thức `GET` có xác thực khóa `X-API-Key` để hệ thống huấn luyện AI tải danh sách trận đã kết thúc và phân trang chuỗi khung hình.

Trình tự tương tác đầu-cuối từ lúc ứng dụng khách gửi nhật ký trận đấu, xử lý chống trùng hoặc ghi dự phòng tại máy chủ cho tới khi hệ thống AI tải chuỗi thao tác về tái diễn trên lõi mô phỏng không giao diện được thể hiện trên Hình 4.7.

![Hình 4.7. Biểu đồ tuần tự luồng thu thập nhật ký thao tác Start / Action / End, chống trùng MongoDB, ghi dự phòng và tái tạo dữ liệu không đầu.](../docs/diagrams/BD09_ThuThapLog_StartActionEnd_VaTaiTaoHeadless.png)

*Hình 4.7. Biểu đồ tuần tự luồng thu thập nhật ký thao tác Start / Action / End, chống trùng MongoDB, ghi dự phòng và tái tạo dữ liệu không đầu.*

Hình 4.7 thể hiện rõ cả kênh tiếp nhận TCP theo bản thảo Server hiện có lẫn điểm cuối tiếp nhận HTTPS qua cổng 443 được đề xuất cho bản phát hành di động, trong đó nhánh ghi dự phòng chỉ kích hoạt khi thao tác ghi MongoDB phát sinh lỗi.

### 4.2.2. Thiết kế cơ sở dữ liệu và quan hệ thực thể

Hệ thống lưu trữ trên **MongoDB 8.0** tách dữ liệu thành hai tập hợp (*collections*) liên kết qua mã định danh `match_id` thay vì nhúng hàng nghìn khung hình vào chung một tài liệu trận đấu, giúp tránh chạm giới hạn kích thước tài liệu BSON 16 MB và giảm tranh chấp khóa khi ghi từng lô `Action`. Cấu trúc mô hình dữ liệu của hai tập hợp được tóm tắt tại Bảng 4.4.

**Bảng 4.4. Mô hình hai tập hợp dữ liệu và hệ thống chỉ mục trên MongoDB (theo thiết kế nhánh Server)**

| Tập hợp | Nhóm thông tin lưu trữ chính | Chỉ mục chính | Vai trò kiến trúc |
|---|---|---|---|
| **`matches`** | Định danh `match_id`, `user_id`, trạng thái vòng đời (`started`, `ended`, `abandoned`), khối bốn chỉ số của `player` và `bot`, tỷ số kết thúc, tổng số khung và các mốc thời gian. | Chỉ mục duy nhất trên `match_id`; chỉ mục phụ trên `status` và `created_at`. | Đảm bảo mỗi trận chỉ có một hồ sơ duy nhất; phục vụ lọc nhanh các trận đã hoàn thành cho nhánh AI và quét các trận bỏ dở. |
| **`frames`** | Mã trận `match_id`, số thứ tự nhịp `frame`, cặp thao tác `{action, move}` của `player` và `bot`. | Chỉ mục duy nhất ghép trên cặp `(match_id, frame)`. | Chặn tự động mọi khung hình gửi trùng ở cấp động cơ lưu trữ và tăng tốc truy vấn phân trang theo thứ tự nhịp tăng dần. |

### 4.2.3. Xử lý tiếp nhận, lưu CSV và nhập MySQL

*(Ghi chú đối chiếu đề cương: Tiêu đề tiểu mục giữ theo khung mục lục chung của nhóm; như đã xác minh từ báo cáo kỹ thuật nhánh Server, tệp dự phòng thực tế dùng định dạng dòng JSON `.jsonl` và cơ sở dữ liệu đích là MongoDB).*

Khi một bản tin vượt qua bước kiểm tra hợp lệ, tầng kho dữ liệu xử lý theo ba nhánh lũy đẳng: gói `Start` thực hiện cập nhật kết hợp tạo mới (`upsert`) hồ sơ trận với chỉ số hai cầu thủ; gói `Action` chuyển danh sách khung hình thành lô tài liệu chèn vào `frames` với tùy chọn không thứ tự (`ordered = false`) đồng thời làm mới thời gian hoạt động của trận; và gói `End` chốt điểm số hai bên, đánh dấu trạng thái trận sang `ended` và đối chiếu tổng số khung hình đã nhận.

### 4.2.4. Chống trùng và phục hồi khi cơ sở dữ liệu gián đoạn

Tính toàn vẹn dữ liệu khi mạng chập chờn hoặc cơ sở dữ liệu bảo trì được bảo vệ bởi hai cơ chế phối hợp:
- **Chèn lô chịu trùng lặp:** Nhờ chỉ mục duy nhất `(match_id, frame)` kết hợp chế độ chèn không thứ tự, khi gặp gói `Action` gửi lại, MongoDB tự động bỏ qua các khung đã có (báo mã trùng khóa) nhưng vẫn ghi trọn vẹn các khung mới trong cùng gói; dịch vụ coi thao tác đạt trạng thái lũy đẳng và trả xác nhận hợp lệ cho máy khách.
- **Ghi dự phòng và phát lại nền:** Khi MongoDB tạm ngừng kết nối, gói tin được ghi nối tiếp vào tệp `.jsonl` trên đĩa trước khi trả mã `OK_PENDING`. Tác vụ nền định kỳ chỉ đọc các tệp dự phòng đã vượt ngưỡng tuổi tối thiểu (tránh đọc tệp đang ghi dở) để nạp lại vào MongoDB, đảm bảo không mất và không nhân bản dữ liệu.

### 4.2.5. Cài đặt, cấu hình và triển khai trên VPS

Theo thiết kế nhánh Server, dịch vụ được đóng gói thành một gói JAR độc lập chạy trên máy chủ ảo **VPS Ubuntu 24.04** (2 vCPU, 2 GB RAM) cùng MongoDB 8.0. Để vận hành ổn định trong dung lượng bộ nhớ hạn chế, dịch vụ Java được giới hạn vùng nhớ Heap tối đa 512 MB và bộ đệm MongoDB khoảng 0,5 GB, chạy dưới tài khoản hệ thống riêng do `systemd` giám sát tự khởi động lại, khóa cổng cơ sở dữ liệu nội bộ bằng tường lửa và tách toàn bộ khóa bí mật ra tệp cấu hình ngoài (chi tiết tại Phụ lục B.3).

## 4.3. Thiết kế và xây dựng phần AI

### 4.3.1. Thiết kế tập dữ liệu, đặc trưng và nhãn hành động

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

### 4.3.2. Xây dựng pipeline tiền xử lý và huấn luyện

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

### 4.3.3. Xây dựng chuyên gia quy tắc và vòng học bắt chước

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

### 4.3.4. Thiết kế bot lai và các luật kiểm tra an toàn

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

### 4.3.5. Xuất và tích hợp mô hình vào game C++

*(Ghi chú phạm vi: Quy trình xuất mô hình phía Python thuộc nội dung của thành viên phụ trách AI; tiểu mục này trình bày giải pháp kiến trúc tiếp nhận và vận hành mô hình bên trong phân hệ Game).*

Trên nhánh nghiên cứu AI, bộ suy luận rừng ngẫu nhiên 100 cây viết bằng C++ thuần đã chứng minh chi phí tính toán rất nhỏ (chỉ vài nghìn phép so sánh ngưỡng mỗi nhịp, chiếm chưa tới 0,05 ms trong chu kỳ 16,67 ms), nhưng việc nhúng tĩnh mô hình thành tệp tiêu đề C++ nặng 20 MB khiến ứng dụng không thể cập nhật mô hình sau khi đóng gói APK. Để khắc phục hạn chế này mà không ảnh hưởng tới vòng lặp `SimulationRuntime`, đồ án thiết kế kiến trúc phân phối và nạp mô hình nhị phân động như thể hiện trên Hình 4.8.

![Hình 4.8. Biểu đồ tuần tự kiến trúc phân phối mô hình Random Forest nhị phân và tích hợp vào AIInputSystem qua C-ABI.](../docs/diagrams/BD10_PhanPhoiModel_VaTichHopAIInputSystem.png)

*Hình 4.8. Biểu đồ tuần tự kiến trúc phân phối mô hình Random Forest nhị phân và tích hợp vào AIInputSystem qua C-ABI.*

Kiến trúc trên Hình 4.8 vận hành qua ba chốt kiểm soát an toàn (quy cách khung tệp nhị phân `.srf` xem tại Phụ lục A.4):
1. **Phân phối và lưu đệm tệp mô hình phẳng:** Mô hình đã huấn luyện được đóng gói thành tệp nhị phân phẳng gọn nhẹ kèm bộ 20 mẫu kiểm chứng chuẩn (`Golden Test`). Ứng dụng Unity kiểm tra phiên bản mới qua HTTPS khi có mạng, xác thực mã băm toàn vẹn trước khi lưu vào bộ nhớ cục bộ (hoặc dùng bản mặc định đóng gói sẵn khi ngoại tuyến).
2. **Kiểm chứng tự động qua cổng C-ABI trước khi kích hoạt:** Unity truyền vùng byte mô hình xuống lõi C++20 qua hàm giao diện mở rộng. Lõi C++ kiểm tra phiên bản đặc trưng và chạy thử ngay 20 mẫu `Golden Test` nội bộ; chỉ khi kết quả suy luận C++ khớp với kết quả chuẩn Python trong ngưỡng sai số dấu phẩy động, mô hình mới được hoán đổi vào `AIInputSystem` ở ranh giới giữa hai nhịp.
3. **Suy luận lai có mặt nạ vật lý và cơ chế quay lui:** Trong trận đấu, đầu ra xác suất của mô hình luôn đi qua mặt nạ kiểm tra điều kiện vật lý trước khi thành ý định hành động; nếu tệp mô hình chưa nạp hoặc không tương thích phiên bản, hệ thống tự động vận hành bằng Bot quy tắc cơ sở, đảm bảo trò chơi không bao giờ bị gián đoạn.

### 4.3.6. Cấu hình hành vi và độ khó của bot

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

### 4.3.7. Xây dựng công cụ tự chơi và đánh giá đối đầu

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

## 4.4. Tích hợp và trình diễn hệ thống

### 4.4.1. Kết quả kết nối giữa các phân hệ

Kết quả kết nối thực tế giữa các thành phần tại thời điểm hoàn thành đồ án đạt được như sau:
- **Giữa Lõi mô phỏng C++20 và Ứng dụng Unity 6:** Đã tích hợp hoàn chỉnh và đóng gói thành sản phẩm chạy ổn định trên Windows và Android. Toàn bộ 12 cảnh màn hình, 3 màn hướng dẫn tương tác, chiến dịch PvE, đấu trường đặt cược, hệ thống tuyển mộ – nâng cấp – ghép đá và phản hồi nghe nhìn đều vận hành trực tiếp trên luồng bản chụp 60 Hz của lõi C++20.
- **Giữa Ứng dụng Unity 6 và Log Server:** Đã hoàn tất kiểm toán chéo, thống nhất lược đồ ba gói JSON (`Start`, `Action`, `End`) và phương án hội tụ về cổng HTTPS REST API gom lô theo pha bóng trên nền tầng lưu trữ chống trùng MongoDB đã có của nhánh Server.
- **Giữa Lõi mô phỏng C++20 và Mô hình AI:** Đã cô lập hoàn toàn giao diện quyết định qua cấu trúc ý định hành động và thiết kế cổng nạp mô hình nhị phân `.srf` có tự kiểm chứng `Golden Test`, sẵn sàng tiếp nhận mô hình Random Forest ngay sau khi nhánh AI huấn luyện lại trên bộ thông số vật lý hiện hành.

### 4.4.2. Môi trường chạy và kịch bản trình diễn

Sản phẩm phân hệ Game vận hành độc lập trên máy tính Windows 10/11 (`x86_64`) và điện thoại Android (`arm64-v8a`) theo kịch bản trình diễn xuyên suốt gồm năm bước: (1) khởi động vào Sảnh chính và chuyển đổi trực tiếp ngôn ngữ Tiếng Việt $\leftrightarrow$ Tiếng Anh; (2) thực hiện chiêu mộ 10 lượt, chọn cầu thủ ra sân, ghép đá ba đổi một và nâng cấp chỉ số / nâng bậc giới hạn; (3) trải nghiệm 3 màn hướng dẫn tương tác đầu chiến dịch PvE và xác nhận cơ chế cấp tự động 3 sao; (4) thi đấu trận chính thức và trận đặt cược Kim cương, tùy chỉnh bố cục nút cảm ứng ngay trong trận, quan sát đường dự báo giao bóng, chuyển động chậm 1/10 kèm hoạt ảnh mượt, thu phóng máy quay, cơ chế thể lực và trượt cứu bóng; (5) đóng và mở lại ứng dụng để kiểm chứng toàn bộ tiến trình được khôi phục nguyên vẹn.

## 4.5. Kết luận chương

Chương 4 đã trình bày các quyết định thiết kế cốt lõi của hệ thống: tách rời mô phỏng tất định C++20 ECS 60 Hz khỏi tầng trình diễn Unity 6 qua hợp đồng nhị phân cố định không rác bộ nhớ, giải quyết dứt điểm va chạm lưới mỏng bằng đoạn quét ngang, chuyển cấu hình mặt sân 2,5D sang nạp JSON lúc chạy để đảm bảo ổn định trên Android IL2CPP và thiết kế cơ chế nạp mô hình Random Forest nhị phân có chốt kiểm chứng an toàn. Chương 5 tiếp theo trình bày phương pháp, kịch bản và kết quả kiểm thử đánh giá toàn hệ thống.

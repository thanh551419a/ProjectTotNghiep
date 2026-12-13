# CHƯƠNG 1. TỔNG QUAN ĐỀ TÀI

Chương 1 trình bày bối cảnh bài toán và định hướng sản phẩm *The Spike Cross Remastered*, giới thiệu các nhóm giao diện chức năng đã hoàn thiện dưới góc nhìn người chơi, khảo sát các hướng tiếp cận kỹ thuật liên quan và xác lập kiến trúc tổng thể ba phân hệ cùng phạm vi phân công trong nhóm thực hiện.

## 1.1. Giới thiệu game The Spike Cross Remaster

### 1.1.1. Bối cảnh và lý do lựa chọn đề tài

Trò chơi thể thao hành động hai chiều trên thiết bị di động, tiêu biểu là dòng bóng chuyền đối kháng nhịp độ cao như *The Spike*, tạo sức hút nhờ dung hòa giữa thao tác điều khiển tối giản và chiều sâu canh thời điểm. Trong mỗi pha bóng chỉ kéo dài vài giây, người chơi phải liên tục phán đoán điểm rơi, cân đối giữa đỡ bóng tiêu hao thể lực và bay người trượt cứu bóng, chọn đúng thời điểm bật nhảy để đạt tầm đập trên không và quyết định hướng tấn công phù hợp. Đi kèm với các trận đấu ngắn là vòng lặp phát triển đội hình dài hạn thông qua vượt màn chiến dịch, thi đấu đặt cược, chiêu mộ và nâng cấp cầu thủ.

Dưới góc độ kỹ nghệ phần mềm, việc xây dựng hoàn chỉnh một trò chơi thuộc thể loại này có tích hợp đối thủ học máy đặt ra bài toán cốt lõi về **tách biệt miền mô phỏng khỏi miền trình diễn**. Nếu đặt quy tắc chuyển động, va chạm lưới và luật tính điểm bên trong công cụ dựng hình, hệ thống vừa phụ thuộc vào tần số quét màn hình của từng thiết bị, vừa không thể tách rời bộ mô phỏng để chạy tái tạo trận đấu tốc độ cao phục vụ huấn luyện AI. Do đó, thiết kế một thư viện mô phỏng C++20 tất định đóng vai trò nguồn chân lý duy nhất của trận đấu, kết hợp với tầng giao diện tương tác đa nền tảng trên Unity 6, là hướng tiếp cận mang giá trị học thuật và thực tiễn rõ rệt.

### 1.1.2. Mục tiêu và phạm vi của sản phẩm

Sản phẩm *The Spike Cross Remastered* hướng tới hoàn thiện trải nghiệm thi đấu bóng chuyền đối kháng 1 đấu 1 trên sân nhìn ngang phối cảnh 2,5D (đồng thời dự phòng cấu trúc dữ liệu đội hình 6 khe thực thể cho lộ trình mở rộng 3 đấu 3). Phạm vi tính năng hoàn chỉnh của sản phẩm bao gồm:
- **Mô phỏng thi đấu thời gian thực 60 Hz:** Đầy đủ kỹ thuật phát bóng cơ bản, giao bóng tấn công hai giai đoạn, đỡ bước một gắn với cơ chế suy giảm thể lực, chuyền dựng bóng, trượt cứu bóng sát sàn, bật nhảy hai pha và ba chế độ lực đập trên không.
- **Lộ trình hướng dẫn và chế độ chơi:** Chuỗi 11 màn Chiến dịch PvE (mở đầu bằng 3 màn Hướng dẫn tương tác nhập môn, tiếp nối bởi 8 màn đấu đối thủ máy tăng dần độ khó), chế độ Đấu trường đặt cược Kim cương với 6 đối thủ phân hạng và chế độ đấu tự do.
- **Quản lý đội hình và tiện ích đa nền tảng:** Hệ thống 18 vận động viên thuộc 3 vị trí chuyên môn trên 13 bậc hiếm (D- đến S), chiêu mộ cầu thủ, nâng cấp 4 chỉ số, nâng bậc giới hạn, ghép đá nâng bậc, tùy chỉnh bố cục nút cảm ứng và chuyển đổi tức thời ngôn ngữ Việt – Anh.

### 1.1.3. Giới thiệu sản phẩm hoàn thiện và hệ thống màn hình trong trò chơi

Ứng dụng gồm 12 cảnh màn hình liên kết thành bốn nhóm chức năng chính theo trình tự trải nghiệm của người chơi.

**1. Nhóm giao diện Sảnh chính và Cài đặt hệ thống:** Sảnh chính là trung tâm điều hướng hiển thị cầu thủ đại diện đang ra sân cùng thẻ vị trí, bậc hiếm và bốn chỉ số cơ bản; thanh trạng thái phía trên trình bày cấp độ tài khoản, số dư Vàng, điểm kinh nghiệm (EXP) và Kim cương. Thông qua hộp thoại cài đặt dùng chung tại sảnh và trong trận đấu, người chơi có thể điều chỉnh âm lượng, bật/tắt chế độ hỗ trợ nhảy đón điểm đập, kéo thả tùy biến kích thước – vị trí cụm nút cảm ứng và chuyển đổi tức thời ngôn ngữ giao diện giữa tiếng Việt và tiếng Anh (Hình 1.1).

![Hình 1.1. Giao diện Sảnh chính hiển thị cầu thủ đại diện, thanh tài nguyên và hộp thoại cài đặt hệ thống song ngữ Việt – Anh.](../docs/screenshots/composites/FIG01_SanhChinh_Va_CaiDatHeThong.png)

*Hình 1.1. Giao diện Sảnh chính hiển thị cầu thủ đại diện, thanh tài nguyên và hộp thoại cài đặt hệ thống song ngữ Việt – Anh.*

**2. Nhóm giao diện Chiến dịch PvE, Hướng dẫn nhập môn và Đấu trường đặt cược:** Màn hình Chiến dịch tổ chức lộ trình 11 màn chơi nối tiếp, hiển thị bối cảnh sân, thông tin đối thủ và ba mốc thưởng theo số sao (Vàng, EXP và Kim cương). Ba màn đầu tiên đưa người chơi vào sân Hướng dẫn tương tác có thẻ chỉ dẫn trực quan và hình bóng gợi ý vị trí đứng để thực hành phòng thủ – thể lực, chọn ba mức lực đập và bật nhảy canh điểm chạm trên không (tự động cấp 3 sao khi hoàn thành). Bên cạnh đó, màn hình Đấu trường cho phép đối chiếu trực tiếp biểu đồ bốn chỉ số với 6 đối thủ máy (hạng C+ đến S) và đặt cược từ 3 đến 10 Kim cương để nhận thưởng gấp đôi khi chiến thắng (Hình 1.2).

![Hình 1.2. Giao diện lựa chọn màn chơi Chiến dịch PvE, sân Hướng dẫn tương tác và Đấu trường đặt cược Kim cương.](../docs/screenshots/composites/FIG02_CheDoThiDau_Va_HuongDanTuongTac.png)

*Hình 1.2. Giao diện lựa chọn màn chơi Chiến dịch PvE, sân Hướng dẫn tương tác và Đấu trường đặt cược Kim cương.*

**3. Nhóm giao diện Tuyển mộ, Quản lý đội hình và Phát triển cầu thủ:** Cửa hàng Tuyển mộ hỗ trợ chiêu mộ 1 lượt hoặc gói 10 lượt ưu đãi kèm bảng công khai tỷ lệ 13 bậc hiếm và tự động quy đổi cầu thủ quay trùng sang đá nâng bậc. Tại màn Quản lý đội hình, danh sách cầu thủ sở hữu được sắp xếp trực quan theo trạng thái ra sân, bậc hiếm và chỉ số tổng hợp (OVR). Từ đây, người chơi mở màn Nâng cấp để phân bổ Vàng, EXP vào bốn chỉ số cơ bản trong giới hạn bể điểm tiềm năng, mở khóa 5 mốc nâng bậc giới hạn (+1 đến +5) hoặc chuyển sang Kho vật phẩm để ghép ba viên đá bậc thấp thành một viên đá bậc kế tiếp (Hình 1.3).

![Hình 1.3. Giao diện Tuyển mộ cầu thủ, Quản lý đội hình, Nâng cấp chỉ số và Kho ghép đá nâng bậc.](../docs/screenshots/composites/FIG03_TuyenMo_DoiHinh_NangCap_GhepDa.png)

*Hình 1.3. Giao diện Tuyển mộ cầu thủ, Quản lý đội hình, Nâng cấp chỉ số và Kho ghép đá nâng bậc.*

**4. Nhóm giao diện Thi đấu trên sân và Quyết toán cuối trận:** Màn hình thi đấu trình diễn sân bóng chuyền phối cảnh 2,5D cùng đường dự báo quỹ đạo giao bóng, vệt đuôi bóng, thông số vận tốc đập (km/h) và độ cao điểm chạm (m). Phía trên bố trí bảng tỷ số truyền hình hiển thị lượt giao bóng, số chạm hiện tại (1/3 đến 3/3) và thanh thể lực đổi màu theo mức suy giảm; phía dưới là cụm phím di chuyển và hành động ngữ cảnh có vòng đếm hồi chiêu. Khi trận đấu đạt điểm thắng mục tiêu, bảng quyết toán tổng kết tỷ số, số sao và phần thưởng nhận được (Hình 1.4).

![Hình 1.4. Giao diện thi đấu thực tế trên sân 2,5D, cụm điều khiển cảm ứng ngữ cảnh và bảng quyết toán cuối trận.](../docs/screenshots/composites/FIG04_GameplayThucTe_Va_KetQuaTranDau.png)

*Hình 1.4. Giao diện thi đấu thực tế trên sân 2,5D, cụm điều khiển cảm ứng ngữ cảnh và bảng quyết toán cuối trận.*

## 1.2. Khảo sát các giải pháp liên quan

### 1.2.1. Game bóng chuyền và các cơ chế gameplay

Khác với trò chơi đối kháng đánh trả trực tiếp trong một nhịp chạm, bóng chuyền xoay quanh chuỗi phối hợp tối đa 3 chạm mỗi lượt kiểm soát bóng (đỡ bước một, chuyền dựng và bật nhảy đập bóng). Trên thiết bị di động, việc sử dụng động cơ vật lý vật rắn đa dụng thường sinh ra quỹ đạo nảy nhạy cảm với sai số khung hình khiến người chơi khó phán đoán điểm rơi, đồng thời việc tách riêng mọi kỹ thuật thành nút độc lập làm quá tải diện tích màn hình cảm ứng.

Các tựa game bóng chuyền 2D thành công giải quyết bài toán trên bằng cách mô hình hóa đường bay bằng hàm quỹ đạo giải tích có điểm rơi xác định theo kỹ thuật đánh, kết hợp gộp nút hành động theo tư thế dưới đất – trên không và đặt cơ chế thể lực phòng thủ đối trọng với kỹ năng trượt cứu bóng. Đồ án kế thừa triết lý thiết kế gameplay này nhưng đóng gói toàn bộ mô hình toán học và luật thi đấu vào một thư viện C++20 tất định, tách rời hoàn toàn khỏi tầng dựng hình.

### 1.2.2. Giải pháp lưu trữ dữ liệu trận đấu

Trong bài toán thu thập dữ liệu trận đấu từ thiết bị người chơi để huấn luyện AI, phương án ghi toàn bộ bản chụp trạng thái vật lý ở mỗi nhịp 60 Hz tiêu tốn băng thông lớn và phụ thuộc chặt vào bố cục bộ nhớ nội bộ của trò chơi. Ngược lại, phương án **ghi nhật ký thao tác kết hợp tái diễn tất định** chỉ truyền ba loại bản tin gọn nhẹ — cấu hình chỉ số đầu trận (`Start`), chuỗi thao tác hai bên theo nhịp (`Action`) và tỷ số kết thúc (`End`) — về cơ sở dữ liệu tài liệu MongoDB, sau đó tái tạo toàn bộ chuỗi trạng thái bằng cách chạy lại trên lõi mô phỏng C++ không giao diện. Nhóm lựa chọn phương án thứ hai để giảm thiểu lưu lượng mạng di động và khai thác trực tiếp tính tất định của lõi C++20.

### 1.2.3. Các phương pháp xây dựng bot trong game

Với chu kỳ mô phỏng 16,67 ms mỗi nhịp và yêu cầu triển khai gọn nhẹ trên Android, bộ điều khiển thuần quy tắc có ưu điểm chi phí tính toán thấp nhưng hành vi dễ đoán, còn học tăng cường sâu đòi hỏi thiết kế hàm thưởng phức tạp và kéo theo thư viện suy luận mạng nơ-ron nặng. Phương pháp **học bắt chước bằng rừng ngẫu nhiên (Random Forest) kết hợp vòng lặp DAgger và mặt nạ an toàn vật lý** dung hòa tốt hai thái cực: mô hình cây quyết định suy luận trực tiếp bằng các phép so sánh ngưỡng trong vài chục micro-giây, giữ được sự đa dạng chiến thuật từ dữ liệu huấn luyện và luôn tuân thủ luật sân bãi nhờ lớp kiểm tra điều kiện vật lý của lõi mô phỏng.

## 1.3. Định hướng xây dựng hệ thống

### 1.3.1. Phạm vi phần Game, phần Server và phần AI

Hệ thống được phân tách thành ba phân hệ độc lập giao tiếp qua các hợp đồng dữ liệu tường minh, cho phép ứng dụng trò chơi vận hành trọn vẹn ở chế độ ngoại tuyến đồng thời sẵn sàng kết nối thu thập nhật ký và cập nhật mô hình AI như trình bày trên Hình 1.5.

![Hình 1.5. Biểu đồ triển khai kiến trúc tổng thể ba phân hệ Game Client, Log & Model Server và AI Training System.](../docs/diagrams/BD01_KienTrucTongThe_3PhanHe.png)

*Hình 1.5. Biểu đồ triển khai kiến trúc tổng thể ba phân hệ Game Client, Log & Model Server và AI Training System.*

Trên Hình 1.5, phân hệ `Game Client` (khối màu xanh, đã hoàn thiện) đóng gói lõi mô phỏng C++20 ECS và tầng trình diễn Unity 6; phân hệ `Log & Model Server` (khối màu vàng) vận hành dịch vụ Java / MongoDB trên VPS để tiếp nhận, chống trùng và lưu trữ nhật ký; phân hệ `AI Training System` (khối màu tím cùng các luồng tích hợp nét đứt) truy xuất nhật ký đã kết thúc để tái diễn không giao diện, huấn luyện mô hình Random Forest và phân phối tệp mô hình nhị phân trở lại bộ điều khiển đối thủ của lõi C++.

### 1.3.2. Phân chia công việc và sản phẩm bàn giao

Phạm vi công việc và hiện vật bàn giao của từng thành viên trong nhóm đồ án được xác định tại Bảng 1.1.

**Bảng 1.1. Phân chia phạm vi công việc và hiện vật bàn giao giữa các thành viên trong nhóm**

| Phân hệ phụ trách | Thành viên thực hiện | Hạng mục công việc chính | Hiện vật bàn giao & Phạm vi trong báo cáo |
|---|---|---|---|
| **Phân hệ 1: Game Client, Lõi mô phỏng C++20 & Biên tích hợp** | `[MISSING: điền họ tên và MSSV SV1]` | Thiết kế và hiện thực hóa lõi mô phỏng C++20 ECS, thuật toán vật lý – va chạm – luật đấu, giao diện C-ABI, Bot quy tắc cơ sở và ứng dụng Unity 6 đa nền tảng; đóng gói Windows/Android, kiểm thử tự động và đánh giá tích hợp liên phân hệ. | Mã nguồn C++20 & Unity 6, thư viện gốc đa nền tảng, dự án biểu đồ Visual Paradigm và toàn bộ nội dung phần Game cùng giao diện tích hợp trong quyển báo cáo này. |
| **Phân hệ 2: Server thu thập và quản lý nhật ký** | `[MISSING: điền họ tên và MSSV SV2]` | Xây dựng dịch vụ tiếp nhận nhật ký bằng Java 17, mô hình lưu trữ và chỉ mục chống trùng trên MongoDB, cơ chế ghi dự phòng trên đĩa, REST API cấp dữ liệu cho hệ thống AI và triển khai trên VPS Ubuntu. | Tài liệu thiết kế và báo cáo kỹ thuật nhánh Server. Trong quyển này, phần Server được tổng hợp có kiểm chứng và giữ nhãn chờ điền số đo thực tế trên VPS. |
| **Phân hệ 3: Hệ thống huấn luyện và mô hình Bot AI** | `[MISSING: điền họ tên và MSSV SV3]` | Thiết kế vector đặc trưng trạng thái, quy trình huấn luyện mô hình Random Forest kết hợp DAgger, bộ lọc an toàn và thực nghiệm đánh giá chất lượng Bot. | Mã nguồn huấn luyện nhánh AI. Các đề mục chuyên sâu của phần AI (2.3, 3.3, 4.3, 5.3, Phụ lục C) được giữ nguyên để hợp nhất báo cáo nhóm. |

## 1.4. Kết luận chương

Chương 1 đã xác lập bài toán kỹ thuật, giới thiệu bốn nhóm chức năng sản phẩm dưới góc nhìn người chơi và định hình kiến trúc ba phân hệ liên kết lỏng qua hợp đồng nhật ký thao tác và tệp mô hình học máy. Các cơ sở lý thuyết toán học và công nghệ nền tảng phục vụ kiến trúc này được trình bày tiếp theo tại Chương 2.

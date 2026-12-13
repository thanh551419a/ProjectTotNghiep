# CHƯƠNG 1. TỔNG QUAN ĐỀ TÀI

Chương 1 giới thiệu bối cảnh bài toán và mục tiêu sản phẩm *The Spike Cross Remastered*, mô tả hệ thống màn hình và tính năng đã hoàn thiện dưới góc nhìn người chơi, khảo sát các giải pháp kỹ thuật liên quan về cơ chế mô phỏng bóng chuyền, thu thập dữ liệu trận đấu và xây dựng đối thủ tự động, từ đó định hình kiến trúc ba phân hệ của hệ thống.

## 1.1. Giới thiệu game The Spike Cross Remaster

### 1.1.1. Bối cảnh và lý do lựa chọn đề tài

Dòng trò chơi thể thao hành động hai chiều trên thiết bị di động, tiêu biểu là các tựa game bóng chuyền đối kháng nhịp độ cao như *The Spike*, thu hút người chơi nhờ kết hợp thao tác điều khiển gọn với chiều sâu canh thời điểm: người chơi phải phán đoán điểm rơi của bóng, phân phối thể lực hợp lý giữa đỡ bóng bước một và trượt cứu bóng, chọn đúng thời điểm bật nhảy để đạt tầm đập trên không và quyết định hướng đánh phù hợp với vị trí trên sân. Bên ngoài trận đấu, hệ thống vượt màn chiến dịch, thi đấu đặt cược, chiêu mộ và nâng cấp cầu thủ tạo nên vòng lặp phát triển dài hạn.

Xây dựng một trò chơi hoàn chỉnh thuộc thể loại này kết hợp đối thủ học máy đặt ra bài toán kỹ nghệ phần mềm rõ nét trên ba khía cạnh: thiết kế lõi mô phỏng vật lý và luật thi đấu thời gian thực độc lập với công cụ dựng hình; phát triển ứng dụng tương tác đa nền tảng hoạt động mượt trên cả máy tính lẫn điện thoại cảm ứng; và tổ chức luồng thu thập dữ liệu hành vi để huấn luyện, tích hợp đối thủ tự động mà không phá vỡ cấu trúc trò chơi hiện có.

### 1.1.2. Mục tiêu và phạm vi của sản phẩm

Trong khuôn khổ đồ án, sản phẩm *The Spike Cross Remastered* hướng tới hoàn thiện trải nghiệm thi đấu đối kháng 1 đấu 1 trên sân bóng chuyền nhìn ngang có mặt sàn phối cảnh 2,5D, đồng thời dự phòng sẵn cấu trúc dữ liệu đội hình để có thể mở rộng lên thể thức 3 đấu 3 ở các phiên bản sau.

Phạm vi chức năng của sản phẩm phía người chơi bao gồm:
- Thi đấu thời gian thực ở tần số mô phỏng 60 Hz với đầy đủ các kỹ thuật phát bóng cơ bản, giao bóng tấn công tích lực hai giai đoạn, đỡ bóng gắn với cơ chế thể lực, chuyền dựng bóng, trượt cứu bóng, bật nhảy hai pha và ba chế độ lực đập trên không đi kèm chuyển động chậm, máy quay thu phóng tự động và âm thanh đa kênh.
- Chuỗi 3 màn hướng dẫn tương tác tích hợp trực tiếp ở đầu lộ trình chiến dịch PvE, giúp người chơi thực hành từng nhóm kỹ năng phòng thủ, chọn lực đập và canh thời điểm chạm bóng trên không.
- Hệ thống tiến trình nhân vật lưu trữ cục bộ trên thiết bị với 18 cầu thủ thuộc 3 vị trí chuyên môn (Chủ công, Phụ công, Chuyền hai) trải trên 13 bậc hiếm từ D- đến S, 11 màn chiến dịch PvE, đấu trường đặt cược Kim cương với 6 đối thủ máy, chiêu mộ cầu thủ (1 lượt và 10 lượt), nâng cấp 4 chỉ số cơ bản, nâng bậc giới hạn và ghép đá nâng bậc theo tỷ lệ ba đổi một.
- Bộ công cụ tùy chỉnh âm lượng, hỗ trợ nhảy đón điểm đập, kéo thả bố cục nút cảm ứng và chuyển đổi ngôn ngữ tức thời giữa tiếng Việt và tiếng Anh.

### 1.1.3. Giới thiệu sản phẩm hoàn thiện và hệ thống màn hình trong trò chơi

Ứng dụng hiện bao gồm 12 cảnh màn hình hoạt động liên hoàn, chia thành nhóm 7 màn hình quản lý – tiến trình ngoài trận và nhóm 5 cảnh sân thi đấu – hướng dẫn tương tác. Chức năng của 10 giao diện tiêu biểu được trình bày theo đúng trình tự trải nghiệm của người chơi từ sảnh ngoài vào trong trận đấu.

**1. Sảnh chính:** Sảnh chính là trung tâm điều hướng của trò chơi, hiển thị cầu thủ đại diện đang được chọn ra sân cùng thẻ thông tin vị trí, bậc hiếm, cấp độ và bốn chỉ số cơ bản. Thanh trạng thái phía trên hiển thị cấp độ tài khoản, số dư Vàng, điểm kinh nghiệm nâng cấp (EXP), Kim cương và nút mở cài đặt chung. Từ đây, người chơi truy cập nhanh vào cửa hàng tuyển mộ, danh sách đội hình, kho vật phẩm hoặc bước vào Chiến dịch PvE và Đấu trường đặt cược (Hình 1.1).

[[SCREENSHOT_PLACEHOLDER: Hình 1.1. Giao diện Sảnh chính hiển thị cầu thủ đại diện, thanh tài nguyên và các lối tắt điều hướng chế độ chơi.]]

*Hình 1.1. Giao diện Sảnh chính hiển thị cầu thủ đại diện, thanh tài nguyên và các lối tắt điều hướng chế độ chơi.*

**2. Màn hình Chiến dịch PvE:** Màn hình Chiến dịch tổ chức lộ trình vượt ải gồm 11 màn chơi nối tiếp nhau, mở đầu bằng 3 màn hướng dẫn nhập môn và tiếp nối bởi 8 màn thi đấu có độ khó tăng dần. Khi chọn một màn đã mở khóa, bảng thông tin bên phải hiển thị bối cảnh sân đấu, chân dung đối thủ cùng ba mốc phần thưởng theo số sao đạt được (Vàng cho mốc 1 sao, EXP cho mốc 2 sao và Kim cương thưởng lần đầu đạt trọn vẹn 3 sao), trong khi các màn sau được ẩn thông tin cho tới khi vượt qua màn trước đó (Hình 1.2).

[[SCREENSHOT_PLACEHOLDER: Hình 1.2. Giao diện lựa chọn màn chơi Chiến dịch PvE và bảng thông tin đối thủ, phần thưởng theo mốc sao.]]

*Hình 1.2. Giao diện lựa chọn màn chơi Chiến dịch PvE và bảng thông tin đối thủ, phần thưởng theo mốc sao.*

**3. Chuỗi ba màn Hướng dẫn tương tác:** Ba màn đầu tiên của chiến dịch đưa người chơi vào sân tập có hộp thoại chỉ dẫn, danh sách mục tiêu, vòng sáng gợi ý nút bấm và hình bóng định vị vị trí đứng trên sân. Người chơi lần lượt thực hành di chuyển đỡ bóng, quan sát ảnh hưởng của thanh thể lực và kỹ năng trượt cứu bóng ở màn thứ nhất; làm quen thao tác giữ – kéo chọn ba mức lực đập bỏ nhỏ, đánh sâu và đập mạnh ở màn thứ hai; và rèn kỹ năng bật nhảy canh vòng tròn điểm chạm trên không ở màn thứ ba, với mức đánh giá tự động đạt 3 sao sau khi hoàn thành (Hình 1.3).

[[SCREENSHOT_PLACEHOLDER: Hình 1.3. Giao diện chuỗi màn Hướng dẫn tương tác với chỉ dẫn trực quan trên sân và danh sách mục tiêu thực hành.]]

*Hình 1.3. Giao diện chuỗi màn Hướng dẫn tương tác với chỉ dẫn trực quan trên sân và danh sách mục tiêu thực hành.*

**4. Màn hình Đấu trường đặt cược:** Đấu trường cung cấp chế độ thi đấu đối kháng 1 đấu 1 có đặt cược Kim cương trước 6 đối thủ máy từ hạng C+ đến hạng S. Giao diện đặt hai cầu thủ đối diện nhau kèm biểu đồ thanh so sánh trực quan bốn chỉ số Tấn công, Phòng thủ, Tốc độ và Bật nhảy, hỗ trợ chọn đối thủ theo thứ tự hoặc chọn ngẫu nhiên. Người chơi thiết lập mức cược từ 3 đến 10 Kim cương (độ khó đối thủ tăng tương ứng theo mức cược) để cạnh tranh quỹ thưởng gấp đôi số Kim cương đã đặt khi chiến thắng (Hình 1.4).

[[SCREENSHOT_PLACEHOLDER: Hình 1.4. Giao diện Đấu trường đặt cược hiển thị đối chiếu chỉ số trực tiếp, chọn đối thủ và thiết lập mức cược Kim cương.]]

*Hình 1.4. Giao diện Đấu trường đặt cược hiển thị đối chiếu chỉ số trực tiếp, chọn đối thủ và thiết lập mức cược Kim cương.*

**5. Màn hình Tuyển mộ cầu thủ (Gacha):** Màn hình Tuyển mộ cho phép chiêu mộ vận động viên mới theo lượt lẻ hoặc gói 10 lượt ưu đãi từ bể 18 cầu thủ thuộc 13 bậc hiếm, đi kèm bảng tra cứu công khai tỷ lệ xuất hiện của từng hạng. Quá trình mở thẻ được trình diễn dưới dạng lật thẻ đơn hoặc lưới 10 thẻ; trường hợp quay trúng cầu thủ đã sở hữu, hệ thống tự động quy đổi kết quả trùng thành Đá nâng bậc cùng hạng hiếm hoặc Vàng và EXP tương ứng (Hình 1.5).

[[SCREENSHOT_PLACEHOLDER: Hình 1.5. Giao diện Tuyển mộ cầu thủ cùng bảng tra cứu tỷ lệ bậc hiếm và màn hình lật thẻ kết quả chiêu mộ.]]

*Hình 1.5. Giao diện Tuyển mộ cầu thủ cùng bảng tra cứu tỷ lệ bậc hiếm và màn hình lật thẻ kết quả chiêu mộ.*

**6. Màn hình Quản lý đội hình:** Màn hình Quản lý đội hình hiển thị toàn bộ các cầu thủ người chơi đang sở hữu dưới dạng lưới thẻ, tự động ưu tiên cầu thủ đang ra sân lên vị trí đầu tiên rồi sắp xếp giảm dần theo bậc hiếm và chỉ số tổng hợp (OVR). Mỗi thẻ tóm tắt rõ bậc hiếm, vị trí thi đấu, số áo, chỉ số OVR và tiến độ nâng cấp tiềm năng, cho phép người chơi chuyển nhanh sang màn Tuyển mộ hoặc chạm vào thẻ để mở chi tiết nâng cấp của cầu thủ đó (Hình 1.6).

[[SCREENSHOT_PLACEHOLDER: Hình 1.6. Giao diện Quản lý danh sách cầu thủ sở hữu sắp xếp theo trạng thái ra sân, bậc hiếm và chỉ số tổng hợp.]]

*Hình 1.6. Giao diện Quản lý danh sách cầu thủ sở hữu sắp xếp theo trạng thái ra sân, bậc hiếm và chỉ số tổng hợp.*

**7. Màn hình Nâng cấp và Nâng bậc cầu thủ:** Màn hình Nâng cấp bố trí hình ảnh cầu thủ và nút chọn ra sân ở bên trái, còn bảng phân bổ điểm tiềm năng cho bốn chỉ số cơ bản ở bên phải. Người chơi có thể tăng giảm điểm dự kiến để xem trước chi phí Vàng, EXP và giới hạn bể điểm tối đa của từng bậc hiếm trước khi xác nhận, đồng thời sử dụng Đá nâng bậc cùng hạng để mở khóa tối đa 5 mốc nâng bậc giới hạn (+1 đến +5) nhằm cộng chỉ số thưởng và nới trần phát triển (Hình 1.7).

[[SCREENSHOT_PLACEHOLDER: Hình 1.7. Giao diện Nâng cấp chỉ số và Nâng bậc giới hạn cầu thủ với bộ xem trước chi phí Vàng, EXP và đá nâng bậc.]]

*Hình 1.7. Giao diện Nâng cấp chỉ số và Nâng bậc giới hạn cầu thủ với bộ xem trước chi phí Vàng, EXP và đá nâng bậc.*

**8. Màn hình Kho vật phẩm và Ghép đá:** Kho vật phẩm quản lý số lượng 13 hạng Đá nâng bậc với bộ lọc theo toàn bộ danh mục, đá đang sở hữu hoặc đá đủ điều kiện nâng cấp. Tại bàn chế tác bên phải, người chơi có thể ghép ba viên đá bậc thấp thành một viên đá ở bậc hiếm liền trên với tỷ lệ thành công cố định, chọn số lượng ghép hàng loạt và xem ngay danh sách cầu thủ tương thích để chuyển sang nâng bậc (Hình 1.8).

[[SCREENSHOT_PLACEHOLDER: Hình 1.8. Giao diện Kho đá nâng bậc và bàn ghép đá ba đổi một theo 13 bậc hiếm.]]

*Hình 1.8. Giao diện Kho đá nâng bậc và bàn ghép đá ba đổi một theo 13 bậc hiếm.*

**9. Màn hình Thi đấu và Giao diện điều khiển trên sân:** Trên sân đấu, trò chơi trình diễn khung cảnh bóng chuyền 2,5D cùng vệt đuôi bóng, đường chấm dự báo quỹ đạo giao bóng tấn công, hiệu ứng khói – sóng chấn động và thông số vận tốc đập (km/h) kèm độ cao điểm chạm (m). Phía trên là bảng tỷ số truyền hình hiển thị quyền giao bóng, số chạm hiện tại (1/3 đến 3/3), thanh thể lực đổi màu của hai cầu thủ và nút tạm dừng; phía dưới là cụm phím di chuyển cùng các nút hành động ngữ cảnh có vòng đếm hồi chiêu trực quan (Hình 1.9).

[[SCREENSHOT_PLACEHOLDER: Hình 1.9. Giao diện trận đấu thực tế với bảng tỷ số, thanh thể lực, cụm nút điều khiển cảm ứng và hiệu ứng quỹ đạo bóng.]]

*Hình 1.9. Giao diện trận đấu thực tế với bảng tỷ số, thanh thể lực, cụm nút điều khiển cảm ứng và hiệu ứng quỹ đạo bóng.*

**10. Hộp thoại Tạm dừng, Tùy biến điều khiển, Cài đặt song ngữ và Tổng kết trận đấu:** Ngay tại sảnh hoặc trong lúc tạm dừng trận đấu, người chơi có thể chỉnh âm lượng nhạc nền và hiệu ứng, bật/tắt hỗ trợ nhảy đón bóng, đổi tức thời ngôn ngữ giao diện Việt – Anh hoặc mở chế độ tùy chỉnh bố cục nút cảm ứng phù hợp với tay cầm. Khi trận đấu khép lại ở điểm thắng mục tiêu, bảng quyết toán xuất hiện để tổng kết tỷ số, số sao, phần thưởng nhận được và cung cấp lựa chọn đấu lại, sang màn kế tiếp hoặc về màn nâng cấp (Hình 1.10).

[[SCREENSHOT_PLACEHOLDER: Hình 1.10. Giao diện hộp thoại Tạm dừng / Cài đặt song ngữ Việt – Anh và Bảng quyết toán phần thưởng cuối trận.]]

*Hình 1.10. Giao diện hộp thoại Tạm dừng / Cài đặt song ngữ Việt – Anh và Bảng quyết toán phần thưởng cuối trận.*

## 1.2. Khảo sát các giải pháp liên quan

### 1.2.1. Game bóng chuyền và các cơ chế gameplay

Khác với các trò chơi đối kháng đánh trả trong một chạm, bóng chuyền có nhịp phối hợp tối đa 3 chạm mỗi lượt kiểm soát bóng (đỡ bước một, chuyền hai và đập tấn công). Trên thiết bị cảm ứng, việc tách riêng từng động tác thành nút độc lập hoặc dùng bộ giải vật lý vật rắn đa dụng thường làm giao diện rối và tạo ra quỹ đạo nảy khó đoán khiến người chơi khó canh nhịp bật nhảy.

Các trò chơi chuyên biệt cùng thể loại như *The Spike* giải quyết hạn chế này bằng ba nguyên lý thiết kế: biểu diễn đường bóng bằng quỹ đạo giải tích xác định theo kỹ thuật và chỉ số cầu thủ để điểm rơi luôn nhất quán; gộp phím bấm theo ngữ cảnh tư thế (như phím nhảy dưới đất chuyển thành lệnh đập khi đã ở trên không); và đưa vào cơ chế thể lực phòng thủ đối trọng với kỹ năng trượt cứu bóng để tạo chiều sâu chiến thuật. Đồ án kế thừa hướng thiết kế gameplay này nhưng tách toàn bộ mô hình xử lý sang thư viện C++20 độc lập thay vì gắn vào công cụ đồ họa.

### 1.2.2. Giải pháp lưu trữ dữ liệu trận đấu

Để thu thập dữ liệu trận đấu từ thiết bị người chơi phục vụ huấn luyện AI, hai phương án kiến trúc chính thường được đặt lên bàn cân:

- **Ghi nhật ký trạng thái đầy đủ theo khung hình:** Gửi toàn bộ tọa độ nhân vật, tọa độ bóng, vận tốc và điểm số ở mỗi nhịp 60 Hz lên máy chủ. Phương án này cho phép nhánh AI dùng ngay vector trạng thái mà không cần mô phỏng lại, nhưng tiêu tốn băng thông di động lớn và dễ gãy vỡ khi lõi trò chơi thay đổi cấu trúc dữ liệu nội bộ.
- **Ghi nhật ký thao tác kết hợp tái diễn tất định:** Ứng dụng chỉ gửi thông tin chỉ số đầu trận (`Start`), danh sách thao tác điều khiển của hai bên theo nhịp (`Action`) và tỷ số kết thúc (`End`) về cơ sở dữ liệu tài liệu như MongoDB; sau đó hệ thống huấn luyện chạy lại chuỗi thao tác trên lõi mô phỏng C++ không giao diện để tái tạo tập đặc trưng. Nhóm lựa chọn phương án thứ hai nhằm tối giản dung lượng truyền mạng trên thiết bị di động và tận dụng trực tiếp tính tất định của lõi C++20.

### 1.2.3. Các phương pháp xây dựng bot trong game

Với ngân sách thời gian 16,67 ms cho mỗi nhịp mô phỏng và yêu cầu đóng gói gọn nhẹ trên Android, ba hướng xây dựng đối thủ tự động được xem xét gồm:

1. **Bộ điều khiển dựa trên quy tắc giải tích:** Tính điểm rơi từ phương trình quỹ đạo để di chuyển đón bóng và đánh trả vào sân đối phương. Hướng này phản ứng ổn định, chi phí tính toán không đáng kể và không cần dữ liệu huấn luyện, nhưng dễ lặp lại hành vi cố định.
2. **Học tăng cường sâu (Deep Reinforcement Learning):** Có khả năng tự khám phá chiến thuật qua tự chơi, song đòi hỏi thiết kế hàm thưởng phức tạp để tránh các động tác phi tự nhiên và cần nhúng thêm thư viện suy luận mạng nơ-ron vào ứng dụng di động.
3. **Học bắt chước bằng rừng ngẫu nhiên kết hợp mặt nạ an toàn vật lý:** Huấn luyện mô hình cây quyết định / Random Forest từ dữ liệu hành vi (kết hợp vòng lặp DAgger), xuất cấu trúc cây sang C++ thuần và đặt bộ lọc kiểm tra điều kiện vật lý trước khi thực thi. Đây là hướng được nhóm lựa chọn vì dung hòa được tính đa dạng hành vi, thời gian suy luận cỡ micro-giây và khả năng quay lui an toàn về Bot quy tắc khi cần.

## 1.3. Định hướng xây dựng hệ thống

### 1.3.1. Phạm vi phần Game, phần Server và phần AI

Hệ thống được tổ chức thành ba phân hệ độc lập giao tiếp qua các hợp đồng dữ liệu xác định, giúp phần trò chơi luôn vận hành trọn vẹn ở chế độ ngoại tuyến trong khi vẫn sẵn sàng kết nối thu thập dữ liệu và cập nhật mô hình AI. Kiến trúc triển khai tổng thể của ba phân hệ được trình bày trên Hình 1.11.

![Hình 1.11. Biểu đồ triển khai kiến trúc tổng thể ba phân hệ Game Client, Log & Model Server và AI Training System.](../docs/diagrams/BD01_KienTrucTongThe_3PhanHe.png)

*Hình 1.11. Biểu đồ triển khai kiến trúc tổng thể ba phân hệ Game Client, Log & Model Server và AI Training System.*

Trên Hình 1.11, các khối màu xanh thể hiện phần trò chơi đã triển khai hoàn chỉnh (lõi C++20 ECS và ứng dụng Unity 6), khối màu vàng thể hiện dịch vụ máy chủ thu thập nhật ký Java / MongoDB trên VPS, còn khối màu tím và các đường nét đứt biểu diễn đường ống huấn luyện AI cùng các giao diện tích hợp đề xuất cho giai đoạn hợp nhất. Ba phân hệ chỉ liên kết qua hai điểm chạm dữ liệu hẹp: luồng bản tin nhật ký JSON (`Start`, `Action`, `End`) gửi lên máy chủ và tệp mô hình đã huấn luyện nạp xuống bộ điều khiển đối thủ của lõi C++.

### 1.3.2. Phân chia công việc và sản phẩm bàn giao

Phạm vi phụ trách kỹ thuật và sản phẩm bàn giao của ba thành viên trong nhóm đồ án được tổng hợp tại Bảng 1.1.

**Bảng 1.1. Phân chia phạm vi công việc và hiện vật bàn giao giữa các thành viên trong nhóm**

| Phân hệ phụ trách | Thành viên thực hiện | Hạng mục công việc chính | Hiện vật bàn giao & Phạm vi trong báo cáo |
|---|---|---|---|
| **Phân hệ 1: Game Client, Lõi mô phỏng C++20 & Biên tích hợp** | `[MISSING: điền họ tên và MSSV SV1]` | Xây dựng lõi mô phỏng C++20 ECS, giao diện C-ABI, Bot quy tắc cơ sở và toàn bộ ứng dụng Unity 6 đa nền tảng (12 màn hình, 3 màn hướng dẫn, tiến trình nhân vật, song ngữ Việt – Anh); đóng gói Windows/Android, kiểm thử tự động và đánh giá tích hợp liên phân hệ. | Mã nguồn C++20 & Unity 6, thư viện nhị phân đa nền tảng, bộ biểu đồ Visual Paradigm và toàn bộ nội dung phần Game cùng giao diện tích hợp trong quyển báo cáo này. |
| **Phân hệ 2: Server thu thập và quản lý nhật ký** | `[MISSING: điền họ tên và MSSV SV2]` | Xây dựng dịch vụ tiếp nhận bản tin nhật ký bằng Java 17, mô hình lưu trữ và chỉ mục chống trùng trên MongoDB, cơ chế ghi dự phòng trên đĩa, REST API cung cấp dữ liệu cho nhánh AI và triển khai trên VPS Ubuntu. | Tài liệu và báo cáo nhánh Server (`BaoCaoDoAn.docx`). Trong quyển này, phần Server được tổng hợp từ thông tin đã xác minh và đánh dấu rõ các bảng số liệu chờ bổ sung. |
| **Phân hệ 3: Hệ thống huấn luyện và mô hình Bot AI** | `[MISSING: điền họ tên và MSSV SV3]` | Thiết kế vector đặc trưng trạng thái, xây dựng quy trình huấn luyện mô hình Random Forest và vòng lặp DAgger với chuyên gia quy tắc, thiết kế bộ lọc an toàn và thực nghiệm đánh giá Bot trên nhánh nghiên cứu AI. | Mã nguồn huấn luyện và nhánh `feat/dong`. Các đề mục chuyên sâu của phần AI (2.3, 3.3, 4.3, 5.3, Phụ lục C) được giữ nguyên tiêu đề để hợp nhất báo cáo nhóm. |

## 1.4. Kết luận chương

Chương 1 đã xác định bài toán kỹ thuật, giới thiệu bức tranh chức năng hoàn chỉnh của sản phẩm *The Spike Cross Remastered* dưới góc nhìn người chơi và lý giải định hướng kiến trúc ba phân hệ độc lập (`Game Client`, `Log & Model Server`, `AI Training System`). Cách phân tách này đảm bảo trò chơi vận hành ổn định trên Windows và Android, đồng thời khoanh vùng rõ hai hợp đồng tích hợp trọng tâm sẽ được đặt cơ sở lý thuyết ở Chương 2 và đặc tả chi tiết ở Chương 3.

# CHƯƠNG 1. TỔNG QUAN ĐỀ TÀI

Chương 1 giới thiệu tổng quan sản phẩm trò chơi bóng chuyền đối kháng hai chiều *The Spike Cross Remastered*, trình bày hệ thống màn hình và tính năng đã được xây dựng trong dự án Unity 6 hiện hành, khảo sát các hướng giải quyết kỹ thuật về mô phỏng gameplay, lưu trữ nhật ký trận đấu và điều khiển đối thủ tự động, từ đó xác lập định hướng kiến trúc ba phân hệ và phạm vi bàn giao của từng thành viên trong nhóm đồ án.

## 1.1. Giới thiệu game The Spike Cross Remaster

### 1.1.1. Bối cảnh và lý do lựa chọn đề tài

Các trò chơi thể thao hành động hai chiều trên thiết bị di động, lấy cảm hứng từ trải nghiệm nhịp độ cao của dòng game bóng chuyền đối kháng như *The Spike*, thu hút người chơi nhờ sự kết hợp giữa thao tác điều khiển tinh gọn và chiều sâu canh nhịp (*timing*): người chơi phải quan sát quỹ đạo bóng đối phương, quản lý thể lực khi phòng thủ bước một (`Bump`) hoặc bay người cứu bóng (`Slide`), lựa chọn thời điểm bật nhảy để đạt ngưỡng điểm chạm trên không và quyết định cường độ cú đập (`SpikeLight`, `SpikeMedium`, `SpikeStrong`) phù hợp với vị trí đứng trên sân. Bên ngoài trận đấu, vòng lặp tiến trình nhân vật gồm vượt màn chiến dịch, thi đấu đặt cược, chiêu mộ cầu thủ mới và nâng cấp chỉ số giúp duy trì động lực trải nghiệm dài hạn.

Việc tái thiết kế và xây dựng mới một trò chơi thuộc thể loại này làm đề tài tốt nghiệp kỹ sư Công nghệ Thông tin mang lại giá trị thực hành rõ nét trên cả ba mảng kỹ thuật: (1) kỹ nghệ hệ thống thời gian thực với lõi mô phỏng vật lý và luật thi đấu C++20 độc lập công cụ đồ họa; (2) phát triển ứng dụng tương tác đa nền tảng trên Unity 6 hỗ trợ cả điều khiển bàn phím trên máy tính lẫn giao diện cảm ứng trên Android; và (3) xây dựng đường ống dữ liệu nối giữa trò chơi, máy chủ lưu trữ nhật ký trận đấu và hệ thống học máy huấn luyện đối thủ tự động.

### 1.1.2. Mục tiêu và phạm vi của sản phẩm

Sản phẩm trò chơi *The Spike Cross Remastered* trong phạm vi đồ án hướng tới một bản dựng hoàn chỉnh cho thể thức thi đấu đơn `1 đấu 1` (`1v1`) trên mặt phẳng sân bóng chuyền nhìn ngang có phối cảnh mặt sàn `2,5D`, trong đó cấu trúc dữ liệu nội bộ của lõi mô phỏng vẫn mở sẵn `6` khe thực thể nhân vật (`0..5`) để phục vụ hướng mở rộng lên thể thức `3 đấu 3` ở các giai đoạn tiếp theo.

Phạm vi sản phẩm phía ứng dụng khách bao gồm:
- Trải nghiệm thi đấu thời gian thực ở tần số mô phỏng `60 Hz` với đầy đủ các kỹ thuật giao bóng thường, giao bóng tấn công hai giai đoạn giữ–thả, đỡ bóng bước một gắn với thanh thể lực nhân vật, chuyền hai, bay người cứu bóng không tốn thể lực, nhảy hai pha có hỗ trợ đón điểm chạm trên không và ba mức lực đập bóng kèm hiệu ứng chuyển động chậm, âm thanh đa kênh và camera thu phóng tự động theo diễn biến pha bóng.
- Hệ thống hướng dẫn tương tác gồm `3` màn chơi chuyên biệt tích hợp trực tiếp vào đầu chuỗi chiến dịch PvE, dẫn dắt người chơi thực hành từng cơ chế phòng thủ, lựa chọn quỹ đạo đập và canh vòng tròn điểm chạm trên không.
- Vòng lặp tiến trình người chơi lưu trữ cục bộ an toàn trên thiết bị, bao gồm danh mục `18` cầu thủ thuộc `3` vị trí chuyên môn (`WS` — Chủ công, `MB` — Phụ công, `Se` — Chuyền hai) phân bố trên `13` bậc hiếm (`D-` đến `S`), `11` màn chiến dịch PvE, chế độ đấu trường đặt cược Kim cương với `6` đối thủ máy, hệ thống chiêu mộ Gacha `1` lượt và `10` lượt, nâng cấp `4` chỉ số (`ATK`, `DEF`, `SPD`, `JMP`), nâng bậc giới hạn tối đa `+5` và kho ghép đá nâng bậc theo tỷ lệ `3 -> 1`.
- Hệ thống cài đặt âm lượng, bật/tắt hỗ trợ nhảy đón điểm đập, tùy biến vị trí – kích thước cụm nút điều khiển cảm ứng và chuyển đổi ngôn ngữ hiển thị trực tiếp giữa tiếng Việt và tiếng Anh.

### 1.1.3. Giới thiệu sản phẩm hoàn thiện và hệ thống màn hình trong trò chơi

Theo cấu hình đóng gói `ProjectSettings/EditorBuildSettings.asset` và hệ thống điều hướng cảnh trong dự án Unity hiện hành, sản phẩm bao gồm `12` cảnh (`Scene`) được kích hoạt, chia thành nhóm `7` cảnh giao diện quản lý – tiến trình ngoài trận đấu và nhóm `5` cảnh sân thi đấu – hướng dẫn tương tác (trong đó `GameplayStage.unity` là sân thi đấu dùng chung cho các màn PvE/PvP với khả năng thay đổi phông nền môi trường `Gym` hoặc `Stadium`, `TutorialStage1..3.unity` là ba sân hướng dẫn độc lập, và `New Scene.unity` được giữ lại làm cảnh sân tương thích cho các bộ kiểm thử tự động). Các đoạn dưới đây giới thiệu chức năng của từng màn hình dưới góc nhìn trải nghiệm của người chơi kèm khung giữ chỗ để chèn ảnh chụp thực tế từ sản phẩm.

**1. Sảnh chính (`MainMenu.unity`):** Sảnh chính đóng vai trò trung tâm điều hướng của trò chơi, hiển thị không gian sân đấu mở cùng hình ảnh cầu thủ đang được người chơi chọn ra sân ở vị trí trung tâm, kèm thẻ định danh thể hiện tên, bậc hiếm, vị trí thi đấu, cấp độ và bốn chỉ số cơ bản. Thanh trạng thái phía trên màn hình cung cấp thông tin cấp độ tài khoản huấn luyện viên, số dư Vàng, điểm Kinh nghiệm nâng cấp (`EXP`), Kim cương, nút chuyển chế độ toàn màn hình và nút mở hộp thoại cài đặt chung. Từ sảnh chính, người chơi có thể truy cập nhanh sang màn tuyển mộ thông qua áp phích cầu thủ hạng `S` nổi bật ở góc trên bên trái, mở danh sách cầu thủ, kho vật phẩm, hoặc bước ngay vào Chiến dịch PvE và Đấu trường PvP thông qua cụm nút thi đấu ở góc dưới bên phải (Hình 1.1).

[[SCREENSHOT_PLACEHOLDER: Hình 1.1. Giao diện Sảnh chính (MainMenu) hiển thị cầu thủ đang trang bị, thanh tài nguyên và các lối tắt điều hướng chế độ chơi.]]

*Hình 1.1. Giao diện Sảnh chính (MainMenu) hiển thị cầu thủ đang trang bị, thanh tài nguyên và các lối tắt điều hướng chế độ chơi.*

**2. Màn hình Chiến dịch PvE (`PvECampaign.unity`):** Màn hình Chiến dịch PvE tổ chức lộ trình vượt ải gồm `11` màn chơi nối tiếp nhau trên lưới thẻ trực quan, bao gồm `3` màn hướng dẫn nhập môn ở đầu lộ trình và `8` màn thi đấu chính thức có độ khó tăng dần từ cấp câu lạc bộ quận đến trận chung kết đỉnh cao. Khi người chơi chọn một màn đã mở khóa, bảng hồ sơ bên phải hiển thị tên màn, môi trường sân (`Gym` hoặc `Stadium`), mức độ khó, chân dung và bậc hiếm của đối thủ máy cùng ba mốc phần thưởng theo số sao đạt được (`1` sao nhận Vàng, `2` sao nhận thêm `EXP` nâng cấp, và lần đầu đạt trọn vẹn `3` sao nhận thưởng Kim cương). Các màn chưa mở khóa được che thông tin dưới trạng thái ẩn để duy trì tính khám phá theo tiến trình vượt ải (Hình 1.2).

[[SCREENSHOT_PLACEHOLDER: Hình 1.2. Giao diện lựa chọn màn chơi Chiến dịch PvE (PvECampaign) và bảng hồ sơ thông tin đối thủ, phần thưởng theo mốc sao.]]

*Hình 1.2. Giao diện lựa chọn màn chơi Chiến dịch PvE (PvECampaign) và bảng hồ sơ thông tin đối thủ, phần thưởng theo mốc sao.*

**3. Chuỗi ba màn Hướng dẫn tương tác (`TutorialStage1.unity`, `TutorialStage2.unity`, `TutorialStage3.unity`):** Ba màn đầu tiên của chiến dịch PvE đưa người chơi vào ba cảnh sân huấn luyện chuyên biệt có hộp thoại dẫn dắt, danh sách mục tiêu theo từng pha, vòng sáng chỉ dẫn nút bấm và đường viền bóng nhân vật gợi ý vị trí đứng trên sân. Màn hướng dẫn thứ nhất giúp người chơi làm quen với thao tác di chuyển giữ nút đỡ bóng (`Bump`), quan sát hiện tượng tụt thanh thể lực dẫn tới đỡ văng bóng ra biên khi gặp cú đập mạnh và cách dùng kỹ năng bay người (`Slide`) để cứu bóng xa an toàn không tốn thể lực. Màn hướng dẫn thứ hai cố định bóng ở tầm thấp để người chơi thực hành thao tác giữ–kéo chọn ba chế độ lực đập (`Spike Light`, `Spike Medium`, `Spike Strong`) và quan sát sự khác biệt giữa quỹ đạo bỏ nhỏ sát lưới, đánh sâu cuối sân và đập cắm tốc độ cao. Màn hướng dẫn thứ ba luyện kỹ năng bật nhảy đập bóng treo sát lưới với góc máy cố định, sau đó kết hợp vòng tròn điểm chạm thu nhỏ dần trên cao để người chơi canh đúng nhịp nhảy và vung tay đập `5` đường chuyền từ tuyến sau, đồng thời tự động ghi nhận kết quả `3` sao khi hoàn thành khóa tập (Hình 1.3).

[[SCREENSHOT_PLACEHOLDER: Hình 1.3. Giao diện chuỗi màn Hướng dẫn tương tác (TutorialStage1–3) với chỉ dẫn trực quan trên sân và danh sách mục tiêu thực hành.]]

*Hình 1.3. Giao diện chuỗi màn Hướng dẫn tương tác (TutorialStage1–3) với chỉ dẫn trực quan trên sân và danh sách mục tiêu thực hành.*

**4. Màn hình Đấu trường đặt cược PvP (`PvPArena.unity`):** Màn hình Đấu trường cung cấp chế độ thi đấu đối kháng `1v1` có đặt cược Kim cương trước dàn `6` đối thủ máy chuyên biệt (`AI Rivals`) từ hạng `C+` đến hạng `S`. Giao diện bố trí cầu thủ của người chơi và đối thủ đối diện nhau hai bên sân, ở giữa là bốn thanh so sánh tương quan trực tiếp các chỉ số `ATK`, `DEF`, `SPD` và `JMP`; người chơi có thể chuyển đổi đối thủ bằng nút điều hướng hoặc kích hoạt vòng quay xúc xắc chọn ngẫu nhiên. Dải điều khiển phía dưới cho phép chọn mức cược từ `3` đến `10` Kim cương (chỉ số của đối thủ tự động tăng tương ứng với mức cược đã chọn), hiển thị rõ tổng quỹ thưởng gấp đôi mức cược (`2x Stake`) khi giành chiến thắng trước khi xác nhận vào sân (Hình 1.4).

[[SCREENSHOT_PLACEHOLDER: Hình 1.4. Giao diện Đấu trường đặt cược (PvPArena) hiển thị đối chiếu chỉ số trực tiếp, chọn đối thủ và thiết lập mức cược Kim cương.]]

*Hình 1.4. Giao diện Đấu trường đặt cược (PvPArena) hiển thị đối chiếu chỉ số trực tiếp, chọn đối thủ và thiết lập mức cược Kim cương.*

**5. Màn hình Tuyển mộ cầu thủ — Gacha (`ShopScouting.unity`):** Màn hình Tuyển mộ cho phép người chơi sử dụng Kim cương để chiêu mộ cầu thủ mới theo từng lượt lẻ (`x1`) hoặc gói mười lượt (`x10`) từ danh mục `18` vận động viên thuộc `13` bậc hiếm. Khu vực sân khấu trung tâm trình diễn hình ảnh và thông số cơ bản của các cầu thủ tiêu điểm kèm nút tra cứu công khai bảng tỷ lệ xuất hiện của từng bậc hiếm và danh sách toàn bộ cầu thủ trong bể chiêu mộ. Khi thực hiện chiêu mộ, hệ thống trình chiếu hiệu ứng lật thẻ mở kết quả (dạng thẻ đơn hoặc lưới `5 x 2` cho gói mười lượt); nếu cầu thủ quay được đã có trong đội hình, kết quả trùng lặp tự động chuyển đổi thành Đá nâng bậc tương ứng với bậc hiếm đó hoặc quy đổi sang Vàng và `EXP` khi nhân vật đã đạt bậc giới hạn tối đa (Hình 1.5).

[[SCREENSHOT_PLACEHOLDER: Hình 1.5. Giao diện Tuyển mộ cầu thủ (ShopScouting) cùng bảng tra cứu tỷ lệ bậc hiếm và màn hình lật thẻ kết quả chiêu mộ.]]

*Hình 1.5. Giao diện Tuyển mộ cầu thủ (ShopScouting) cùng bảng tra cứu tỷ lệ bậc hiếm và màn hình lật thẻ kết quả chiêu mộ.*

**6. Màn hình Quản lý danh sách cầu thủ (`PlayerManagement.unity`):** Màn hình Quản lý đội hình trưng bày toàn bộ các cầu thủ mà người chơi đang sở hữu dưới dạng lưới thẻ trực quan, tự động sắp xếp ưu tiên cầu thủ đang được chọn ra sân lên đầu, tiếp theo là thứ tự bậc hiếm và chỉ số tổng hợp (`OVR`) giảm dần. Trên mỗi thẻ cầu thủ hiển thị rõ huy hiệu bậc hiếm, vị trí chuyên môn kèm số áo, cấp độ hiện tại, chỉ số `OVR` và vòng tròn biểu thị tỷ lệ điểm tiềm năng đã nâng cấp, đồng thời cung cấp lối tắt chuyển sang màn Tuyển mộ hoặc chạm trực tiếp vào một thẻ bất kỳ để mở màn hình Nâng cấp chi tiết của cầu thủ đó (Hình 1.6).

[[SCREENSHOT_PLACEHOLDER: Hình 1.6. Giao diện Quản lý danh sách cầu thủ sở hữu (PlayerManagement) sắp xếp theo trạng thái ra sân, bậc hiếm và chỉ số tổng hợp.]]

*Hình 1.6. Giao diện Quản lý danh sách cầu thủ sở hữu (PlayerManagement) sắp xếp theo trạng thái ra sân, bậc hiếm và chỉ số tổng hợp.*

**7. Màn hình Nâng cấp và Nâng bậc cầu thủ (`PlayerUpgrade.unity`):** Màn hình Nâng cấp chia không gian thành hai vùng chức năng: nửa bên trái trình diễn hình ảnh cầu thủ đang chọn, thông tin chiều cao, vị trí và nút chọn cầu thủ đó làm nhân vật chính ra sân; nửa bên phải là bảng điều khiển phân bổ điểm tiềm năng cho bốn chỉ số `ATK`, `DEF`, `SPD` và `JMP`. Người chơi có thể cộng hoặc trừ từng bước `10` điểm chỉ số để xem trước tổng chi phí Vàng và `EXP` cũng như giới hạn trần bể điểm tiềm năng của từng bậc hiếm trước khi bấm xác nhận nâng cấp. Dải chức năng phía dưới cho phép sử dụng Đá nâng bậc cùng hạng hiếm để thực hiện nâng bậc giới hạn (*Breakthrough*, từ `+1` đến tối đa `+5`), giúp cộng thêm điểm chỉ số thưởng và mở rộng giới hạn phát triển của cầu thủ (Hình 1.7).

[[SCREENSHOT_PLACEHOLDER: Hình 1.7. Giao diện Nâng cấp chỉ số và Nâng bậc giới hạn cầu thủ (PlayerUpgrade) với bộ xem trước chi phí Vàng, EXP và đá nâng bậc.]]

*Hình 1.7. Giao diện Nâng cấp chỉ số và Nâng bậc giới hạn cầu thủ (PlayerUpgrade) với bộ xem trước chi phí Vàng, EXP và đá nâng bậc.*

**8. Màn hình Kho vật phẩm và Ghép đá (`InventoryVault.unity`):** Màn hình Kho vật phẩm quản lý toàn bộ `13` loại Đá nâng bậc từ hạng `D-` đến hạng `S` với ba chế độ lọc nhanh: hiển thị toàn bộ các bậc đá, chỉ hiển thị các loại đá đang sở hữu hoặc chỉ hiển thị các loại đá đủ điều kiện ghép lên bậc cao hơn. Khi chọn một loại đá từ hạng `D-` đến `A+`, khu vực chế tác bên phải hiển thị sơ đồ ba khe nguyên liệu đầu vào kết hợp thành một viên đá ở bậc hiếm kế tiếp theo tỷ lệ thành công cố định `100%` (`3 -> 1`), hỗ trợ chọn số lượng lô ghép một lần và liệt kê danh sách các cầu thủ tương thích với loại đá đó để người chơi chuyển nhanh sang màn hình Nâng cấp (Hình 1.8).

[[SCREENSHOT_PLACEHOLDER: Hình 1.8. Giao diện Kho đá nâng bậc và bàn ghép đá ba đổi một (InventoryVault) theo 13 bậc hiếm.]]

*Hình 1.8. Giao diện Kho đá nâng bậc và bàn ghép đá ba đổi một (InventoryVault) theo 13 bậc hiếm.*

**9. Màn hình Thi đấu trên sân và Giao diện điều khiển trận đấu (`GameplayStage.unity`):** Trong trận đấu, màn hình hiển thị sân bóng chuyền phối cảnh `2,5D` với hai cầu thủ, lưới, bóng đổ mặt sàn, vệt đuôi bóng, chuỗi chấm dự báo quỹ đạo khi tích lực giao bóng tấn công, sóng chấn động khi bóng đập sàn và thông báo vận tốc đập (`km/h`) kèm độ cao điểm chạm (`m`). Giao diện điều khiển phía trên gồm bảng tỷ số truyền hình thể hiện tên hai bên, ký hiệu quyền giao bóng, điểm số hiện tại, bộ đếm số chạm bóng trong pha (`1/3..3/3`), thanh thể lực đổi màu theo ngưỡng an toàn của từng cầu thủ và cụm nút tiện ích góc phải (hướng dẫn nhanh, bật/tắt nhạc nền, âm thanh hiệu ứng, tạm dừng). Ở phía dưới màn hình là cụm điều khiển cảm ứng gồm bộ di chuyển trái/phải (hỗ trợ đổi giữa hai nút rời và thanh trượt ngang), nút đỡ bóng (`Bump`), nút trượt cứu bóng (`Slide`), nút nhảy ngữ cảnh (`Jump` dưới đất chuyển thành `JumpSpike` trên không) và nút chọn chế độ lực đập kèm vòng đếm ngược hồi chiêu trực quan (Hình 1.9).

[[SCREENSHOT_PLACEHOLDER: Hình 1.9. Giao diện trận đấu thực tế (GameplayStage) với bảng tỷ số, thanh thể lực, cụm nút điều khiển cảm ứng và hiệu ứng quỹ đạo bóng.]]

*Hình 1.9. Giao diện trận đấu thực tế (GameplayStage) với bảng tỷ số, thanh thể lực, cụm nút điều khiển cảm ứng và hiệu ứng quỹ đạo bóng.*

**10. Hộp thoại Tạm dừng, Tùy biến bố cục nút, Cài đặt song ngữ và Bảng quyết toán kết quả trận đấu:** Trong quá trình trải nghiệm tại sảnh hoặc khi tạm dừng trận đấu, người chơi có thể điều chỉnh thanh trượt âm lượng nhạc nền và hiệu ứng âm thanh, bật hoặc tắt tính năng hỗ trợ nhảy đón điểm đập (*Spike Assist*), chuyển đổi tức thời ngôn ngữ toàn bộ giao diện giữa tiếng Việt và tiếng Anh, hoặc mở chế độ tùy biến giao diện (`Custom UI`) để kéo thả vị trí và phóng đại kích thước các nút điều khiển cảm ứng phù hợp với thói quen cầm máy (riêng trong trận đặt cược PvP, nút khởi động lại trận bị khóa và thao tác rời sân có hộp thoại cảnh báo mất tiền cược). Khi một bên chạm mốc điểm thắng (`11` điểm đối với trận Meta hoặc `15` điểm đối với trận tự do), bảng quyết toán cuối trận xuất hiện ngay trên sân để tổng kết tỷ số, số sao đạt được, phần thưởng Vàng, `EXP`, Kim cương hoặc biến động số dư đặt cược, đồng thời cho phép chơi lại, sang màn kế tiếp hoặc quay về sảnh nâng cấp cầu thủ (Hình 1.10).

[[SCREENSHOT_PLACEHOLDER: Hình 1.10. Giao diện hộp thoại Tạm dừng / Cài đặt song ngữ Việt – Anh và Bảng quyết toán phần thưởng sau khi kết thúc trận đấu.]]

*Hình 1.10. Giao diện hộp thoại Tạm dừng / Cài đặt song ngữ Việt – Anh và Bảng quyết toán phần thưởng sau khi kết thúc trận đấu.*

## 1.2. Khảo sát các giải pháp liên quan

### 1.2.1. Game bóng chuyền và các cơ chế gameplay

Khác với các trò chơi bóng bàn hoặc quần vợt hai chiều vốn cho phép đánh trả ngay trong một lần chạm duy nhất, bóng chuyền đối kháng có quy tắc tối đa `3` lần chạm mỗi lượt kiểm soát bóng của một đội (`Đỡ bước một -> Chuyền hai -> Đập tấn công`). Trên nền tảng di động màn hình cảm ứng, nếu tách riêng mọi kỹ thuật thành các nút độc lập và mô phỏng vật lý vật rắn tự do hoàn toàn bằng bộ giải va chạm tổng quát (như Box2D), trò chơi thường gặp hai hạn chế: số lượng nút trên màn hình quá dày gây nhầm thao tác, và quỹ đạo bóng nảy ngẫu nhiên khiến người chơi rất khó dự đoán điểm rơi để bật nhảy đúng nhịp.

Các sản phẩm thương mại cùng thể loại như *The Spike* giải quyết bài toán này bằng ba thiết kế cơ học chuyên biệt: (1) biểu diễn đường bay của bóng bằng các cung quỹ đạo xác định theo từng loại kỹ thuật và chỉ số sức mạnh, giúp việc tính điểm rơi `landingX` chính xác và nhất quán; (2) gộp các thao tác theo ngữ cảnh trạng thái (ví dụ nút nhảy dưới mặt đất chuyển thành lệnh đập bóng khi nhân vật đã ở trên không, hoặc nút đỡ bóng ở giai đoạn chuẩn bị giao bóng dùng để tích lực tung bóng giao tấn công); và (3) bổ sung thanh thể lực phòng thủ cùng kỹ năng trượt cứu bóng để tạo sự đánh đổi chiến thuật giữa việc đứng đỡ an toàn và việc liều lĩnh đỡ các cú đập nặng. Đồ án kế thừa định hướng thiết kế cơ học này, đồng thời hiện thực hóa toàn bộ trong một lõi mô phỏng C++20 độc lập thay vì gắn cứng vào hệ thống vật lý sẵn có của công cụ dựng hình.

### 1.2.2. Giải pháp lưu trữ dữ liệu trận đấu

Đối với bài toán thu thập dữ liệu trận đấu từ máy người chơi phục vụ huấn luyện học máy, có hai hướng thiết kế dữ liệu phổ biến:

- **Hướng thứ nhất — Ghi nhận toàn bộ bản chụp trạng thái từng khung hình (Full-State Frame Logging):** Mỗi giây ở nhịp `60 Hz`, trò chơi gửi đầy đủ tọa độ nhân vật, tọa độ bóng, tham số quỹ đạo, thời gian hồi chiêu và điểm số (tương đương `36–37` trường số liệu mỗi khung hình). Cách làm này cho phép phía huấn luyện AI đọc trực tiếp vector đặc trưng mà không cần mô phỏng lại, nhưng làm dung lượng truyền mạng tăng gấp nhiều lần và dễ bộc lộ sai lệch nếu cấu trúc thành phần bên trong trò chơi được bổ sung trường mới.
- **Hướng thứ hai — Ghi nhận nhật ký thao tác đầu vào kết hợp Tái diễn tất định (Deterministic Action-Log Replay):** Trò chơi chỉ gửi thông tin khởi tạo đầu trận (`Start`), chuỗi thao tác điều khiển của hai bên theo từng khung hình (`Action`) và kết quả cuối trận (`End`) về máy chủ lưu trữ tài liệu JSON/BSON (như MongoDB). Khi cần xây dựng tập dữ liệu huấn luyện, hệ thống AI tải chuỗi thao tác về và chạy lại trên chính thư viện mô phỏng C++ không giao diện để tái tạo đầy đủ các trường trạng thái vật lý. Hướng tiếp cận thứ hai tiết kiệm đáng kể băng thông tải lên từ thiết bị di động, nhưng đòi hỏi lõi mô phỏng phải có tính tất định cao và gói tin đầu trận phải ghi nhận đầy đủ các tham số cấu hình vật lý của phiên đấu.

### 1.2.3. Các phương pháp xây dựng bot trong game

Trong các trò chơi thể thao thời gian thực có ngân sách tính toán chặt chẽ (`16,67 ms` mỗi nhịp và cần chừa phần lớn thời gian CPU cho dựng hình trên điện thoại), ba nhóm phương pháp điều khiển Bot thường được cân nhắc gồm:

1. **Hệ thống dựa trên luật giải tích (*Rule-Based System*):** Sử dụng trực tiếp phương trình quỹ đạo bóng để tính điểm rơi, di chuyển nhân vật tới vị trí đón bóng và chọn cú đánh rơi trong biên sân đối phương. Phương pháp này có thời gian tính toán rất nhỏ, không bao giờ vi phạm luật chơi cơ bản và hoạt động ngay mà không cần tập dữ liệu huấn luyện, song hành vi dễ bị lặp lại theo khuôn mẫu cố định.
2. **Học tăng cường sâu (*Deep Reinforcement Learning*):** Tự khám phá chính sách qua hàng triệu bước tự chơi, nhưng đòi hỏi thiết kế hàm thưởng phức tạp để tránh các hành vi khai thác lỗi vật lý phi tự nhiên, đồng thời mô hình mạng nơ-ron đòi hỏi kéo thêm thư viện suy luận bên thứ ba khi nhúng vào thư viện C++ gốc trên Android.
3. **Học bắt chước bằng mô hình cây quyết định / rừng ngẫu nhiên kết hợp mặt nạ an toàn vật lý (*Hybrid Imitation Learning + Random Forest + Action Masking*):** Huấn luyện mô hình `Decision Tree` hoặc `Random Forest` từ nhật ký hành vi của người chơi (kết hợp thu thập bổ sung theo `DAgger` / chuyên gia), sau đó xuất cấu trúc cây phẳng sang C++ không phụ thuộc thư viện ngoài và đặt một lớp kiểm tra hợp lệ vật lý phía sau đầu ra của mô hình. Đây là hướng tiếp cận được nhóm lựa chọn nghiên cứu vì vừa tạo được sự đa dạng trong lựa chọn kỹ thuật đánh bóng, vừa giữ chi phí suy luận ở mức vài micro-giây mỗi nhịp và luôn có thể rơi về (*fallback*) bộ điều khiển luật cơ sở khi cần thiết.

## 1.3. Định hướng xây dựng hệ thống

### 1.3.1. Phạm vi phần Game, phần Server và phần AI

Hệ thống tổng thể của đề tài được thiết kế theo mô hình ba phân hệ độc lập giao tiếp qua các hợp đồng dữ liệu tường minh, cho phép từng phân hệ phát triển, kiểm thử và vận hành chịu lỗi độc lập. Kiến trúc triển khai và luồng giao tiếp giữa ba phân hệ — kèm phân biệt trực quan giữa các khối đã triển khai trong mã nguồn, các khối theo tài liệu nhánh Server/AI và các giao diện tích hợp đề xuất — được thể hiện trên Hình 1.11.

![Hình 1.11. Biểu đồ triển khai kiến trúc tổng thể ba phân hệ Game Client, Log & Model Server và AI Training System.](../docs/diagrams/BD01_KienTrucTongThe_3PhanHe.png)

*Hình 1.11. Biểu đồ triển khai kiến trúc tổng thể ba phân hệ Game Client, Log & Model Server và AI Training System.*

Như minh họa trên Hình 1.11, vai trò và ranh giới của ba phân hệ được phân định như sau:
- **Phân hệ 1 — Game Client (Lõi C++20 ECS + Ứng dụng Unity 6 trên Windows/Android):** Đảm nhiệm toàn bộ mô phỏng trận đấu ở tần số `60 Hz`, hiển thị đồ họa – âm thanh, điều khiển người chơi, hệ thống tiến trình Meta `12` cảnh và Bot quy tắc mặc định trong `AIInputSystem`. Phân hệ này có khả năng đóng gói và vận hành hoàn chỉnh ở chế độ ngoại tuyến (*offline*) mà không phụ thuộc vào kết nối tới Server. Khi bật kết nối mạng trong cấu hình tích hợp, tầng C# đảm nhiệm thu gom nhật ký thao tác trận đấu gửi lên Server và tải tệp mô hình AI mới về nạp qua `C-ABI`.
- **Phân hệ 2 — Log & Model Server (Dịch vụ Java 17 và MongoDB 8.0.38 trên VPS Ubuntu 24.04):** Không can thiệp vào vòng lặp mô phỏng thời gian thực của trận đấu mà tiếp nhận các gói nhật ký thao tác JSON (`Start`, `Action`, `End`), kiểm tra tính hợp lệ, chống lưu trùng theo khóa `(match_id, frame)`, ghi dự phòng ra tệp `.jsonl` khi cơ sở dữ liệu tạm gián đoạn và cung cấp REST API chỉ đọc có xác thực `X-API-Key` cho phân hệ huấn luyện AI (đồng thời được đề xuất mở rộng thêm endpoint phân phối tệp mô hình đã huấn luyện xuống Game Client qua HTTPS).
- **Phân hệ 3 — AI Training System (C++ Headless Simulation & Đường ống Python `scikit-learn`):** Thu nhận dữ liệu trận đấu, tái tạo chuỗi trạng thái – đặc trưng (`21` hoặc `27` chiều), thực hiện huấn luyện các mô hình học bắt chước (`Decision Tree`, `Random Forest`), kiểm chứng độ khớp suy luận bằng bộ mẫu chuẩn (`Golden Test`) và xuất mô hình phục vụ tích hợp ngược trở lại `AIInputSystem` của lõi C++20.

### 1.3.2. Phân chia công việc và sản phẩm bàn giao

Đồ án được thực hiện bởi nhóm ba sinh viên, mỗi thành viên chịu trách nhiệm chính một phân hệ kỹ thuật với giao diện bàn giao rõ ràng như tổng hợp trong Bảng 1.1.

**Bảng 1.1. Phân chia phạm vi công việc và hiện vật bàn giao giữa các thành viên trong nhóm**

| Phân hệ phụ trách | Thành viên thực hiện | Hạng mục công việc chính | Hiện vật bàn giao & Phạm vi trong báo cáo này |
|---|---|---|---|
| **Phân hệ 1: Game Client & Lõi mô phỏng C++20 / Tích hợp biên hệ thống** | `[MISSING: điền họ tên và MSSV của tác giả phụ trách phần Game]` | Thiết kế và cài đặt lõi mô phỏng C++20 ECS (`core-os-lib`), hợp đồng nhị phân `C-ABI` (`36B/156B/4772B`), Bot quy tắc cơ sở, toàn bộ ứng dụng Unity 6 (`12` cảnh, điều khiển, camera, VFX/SFX, tiến trình Meta, `3` màn hướng dẫn tương tác, song ngữ Việt–Anh), đóng gói Windows/Android, kiểm thử `P02`–`P05` và đánh giá tích hợp Client–Server–AI. | Mã nguồn C++20 & Unity 6, thư viện `.dll`/`.so`, bộ biểu đồ kỹ thuật Visual Paradigm, và **toàn bộ nội dung chi tiết phần Game cùng phần phân tích giao diện tích hợp** trong quyển báo cáo này. |
| **Phân hệ 2: Server thu thập và quản lý nhật ký trận đấu** | `[MISSING: điền họ tên và MSSV của thành viên phụ trách phần Server]` | Thiết kế giao thức tiếp nhận gói JSON (`Start`, `Action`, `End`), xây dựng dịch vụ Java 17 (`SocketServer`, `ClientHandler`, `SpoolWriter`, `PendingImportJob`, `ApiServer`), thiết kế lược đồ và chỉ mục chống trùng trên MongoDB 8.0.38, triển khai dịch vụ `systemd` trên VPS Ubuntu 24.04. | Tài liệu đặc tả và báo cáo nhánh Server (`BaoCaoDoAn.docx`). Trong quyển báo cáo này, nội dung phần Server chỉ tổng hợp từ các thông tin đã xác minh và ghi chú rõ các bảng số liệu thực nghiệm chờ thành viên Server bổ sung. |
| **Phân hệ 3: Hệ thống huấn luyện và mô hình Bot AI** | `[MISSING: điền họ tên và MSSV của thành viên phụ trách phần AI]` | Thiết kế lược đồ dữ liệu huấn luyện và vector đặc trưng (`MlFeaturesV1/V2`), xây dựng đường ống huấn luyện Python (`Random Forest`, mô hình đối chứng, vòng lặp `DAgger` và tự chơi với chuyên gia trên `MatchRunner`), thiết kế mặt nạ an toàn và thực nghiệm đánh giá Bot trên nhánh `feat/dong`. | Kho mã huấn luyện Python và nhánh `feat/dong`. Trong quyển báo cáo này, các đề mục chuyên sâu của phần AI (`2.3`, `3.3`, `4.3`, `5.3`, `Phụ lục C`) được **giữ nguyên cấu trúc tiêu đề trống** để hợp nhất báo cáo của thành viên AI. |

## 1.4. Kết luận chương

Chương 1 đã xác định bối cảnh bài toán, mục tiêu kỹ thuật và giới thiệu tổng thể sản phẩm *The Spike Cross Remastered* với `12` cảnh giao diện đã được triển khai trên Unity 6 và lõi C++20. Kiến trúc ba phân hệ độc lập (`Game Client`, `Log & Model Server`, `AI Training System`) giúp phần trò chơi vận hành hoàn chỉnh trên Windows và Android, đồng thời định hình rõ hai ranh giới tích hợp trọng tâm là hợp đồng nhật ký JSON `Start / Action / End` và giao diện quyết định hành động `CharacterIntent`. Chương tiếp theo trình bày các cơ sở lý thuyết và công nghệ nền tảng phục vụ thiết kế chi tiết từng phân hệ.

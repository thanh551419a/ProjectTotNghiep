# CHƯƠNG 3. PHÂN TÍCH YÊU CẦU HỆ THỐNG

Chương 3 xác lập các yêu cầu nghiệp vụ, chức năng, phi chức năng và hợp đồng dữ liệu liên kết ba phân hệ của đề tài. Nội dung chương đi từ đặc tả thiết kế trò chơi và luồng vận hành của phân hệ Game, tổng hợp có kiểm chứng yêu cầu thu thập – chống trùng dữ liệu của phân hệ Server, giữ nguyên khung đề mục phân tích của phân hệ AI để hợp nhất nhóm, và phân tích chi tiết các giao diện tích hợp `Game – Server – AI` làm cơ sở cho thiết kế kiến trúc ở Chương 4.

## 3.1. Phân tích phần Game

### 3.1.1. Tài liệu thiết kế trò chơi (GDD)

*The Spike Cross Remastered* thuộc thể loại bóng chuyền đối kháng hai chiều nhịp độ cao với góc nhìn ngang sân kết hợp mặt sàn phối cảnh 2,5D. Trải nghiệm của người chơi vận hành xoay quanh hai vòng lặp gắn kết chặt chẽ:

1. **Vòng lặp chiến thuật trong trận đấu:** Mỗi pha bóng bắt đầu từ trạng thái chuẩn bị phát bóng (phát bóng cơ bản hoặc giao bóng tấn công tích lực hai giai đoạn), chuyển sang trạng thái bóng sống với quy tắc tối đa 3 chạm mỗi bên (đỡ bước một, chuyền dựng bóng, bật nhảy đập bóng ba mức lực hoặc trượt cứu bóng sát sàn) và khép lại khi bóng chạm sàn hoặc một đội vi phạm số chạm. Sân đấu sử dụng hệ quy chiếu nội bộ 80 px tương ứng 1,00 m (chiều cao lưới 2,80 m, mỗi nửa sân dài 9,00 m). Một trận đấu kết thúc khi một bên đạt điểm thắng mục tiêu (11 điểm đối với các trận chiến dịch và đặt cược, hoặc 15 điểm đối với chế độ đấu tự do).
2. **Vòng lặp phát triển đội hình ngoài trận đấu:** Vượt qua các màn chiến dịch PvE (gồm 3 màn hướng dẫn tân thủ cấp tự động 3 sao và 8 màn đấu đối thủ máy tăng dần độ khó) hoặc chiến thắng tại đấu trường đặt cược PvP cục bộ mang lại Vàng, Kim cương, điểm kinh nghiệm nâng cấp (EXP) và Đá nâng bậc. Người chơi dùng các tài nguyên này để chiêu mộ vận động viên mới thuộc 13 bậc hiếm (D- đến S), chọn cầu thủ ra sân, phân bổ điểm nâng cấp bốn chỉ số cơ bản, ghép đá ba đổi một và nâng bậc giới hạn (+1 đến +5).

Giao diện điều khiển được thiết kế ưu tiên màn hình cảm ứng ngang của điện thoại đồng thời hỗ trợ bàn phím trên máy tính: cụm bên trái điều khiển di chuyển ngang; cụm bên phải gồm các nút hành động tự động đổi chức năng theo tư thế dưới đất hoặc trên không, hỗ trợ thao tác giữ – kéo để chọn chế độ lực đập và cho phép người chơi tùy chỉnh vị trí, kích thước nút ngay trong màn tạm dừng.

### 3.1.2. Tác nhân và yêu cầu chức năng, phi chức năng

Phân hệ Game phục vụ hai tác nhân tương tác trực tiếp trong trận đấu là **Người chơi** (điều khiển cầu thủ bên trái sân và quản lý đội hình ngoài trận) và **Đối thủ tự động — Bot AI** (điều khiển cầu thủ bên phải sân ở mỗi nhịp mô phỏng), cùng một tác nhân hệ thống ngoài tùy chọn là **Dịch vụ máy chủ thu thập nhật ký** (nhận dữ liệu thao tác trận đấu khi bật kết nối mạng mà không ảnh hưởng tới chế độ chơi ngoại tuyến).

Danh mục yêu cầu chức năng (`FR-G*`) và yêu cầu phi chức năng (`NFR-G*`) của phân hệ Game được tổng hợp trong Bảng 3.1.

**Bảng 3.1. Danh mục yêu cầu chức năng và phi chức năng của phân hệ Game**

| Mã yêu cầu | Nhóm yêu cầu | Mô tả yêu cầu hệ thống | Trạng thái hiện tại |
|---|---|---|---|
| FR-G01 | Cơ học cầu thủ | Mô phỏng di chuyển, nhảy hai pha, giao bóng hai giai đoạn, đỡ/chuyền/đập bóng, trượt cứu bóng, tiêu hao thể lực và đỡ văng bóng ở nhịp cố định 60 Hz. | Đã triển khai |
| FR-G02 | Vật lý bóng & luật | Tính quỹ đạo bóng parabol giải tích, xử lý va chạm đỉnh và thân lưới, nảy sàn sau ghi điểm, xét điểm trong/ngoài biên, lỗi quá 3 chạm và đổi quyền giao bóng. | Đã triển khai |
| FR-G03 | Hướng dẫn tân thủ | Cung cấp 3 màn hướng dẫn tương tác trực tiếp ở đầu lộ trình PvE (phòng thủ – thể lực, chọn chế độ lực đập, bật nhảy canh điểm chạm), tự động ghi nhận 3 sao khi hoàn thành. | Đã triển khai |
| FR-G04 | Chế độ thi đấu | Hỗ trợ chiến dịch PvE 11 màn lưu mốc sao (0–3 sao), đấu trường đặt cược Kim cương với 6 đối thủ máy (thưởng gấp đôi quỹ cược khi thắng) và chế độ đấu tự do. | Đã triển khai |
| FR-G05 | Đội hình & nâng cấp | Quản lý 18 mẫu cầu thủ thuộc 3 vị trí (WS, MB, Se) và 13 bậc hiếm; hỗ trợ chọn cầu thủ ra sân, nâng cấp 4 chỉ số trong giới hạn bể điểm, nâng bậc +1..+5 và ghép đá 3 đổi 1. | Đã triển khai |
| FR-G06 | Tuyển mộ (Gacha) | Hỗ trợ chiêu mộ 1 lượt (50 Kim cương) và 10 lượt (450 Kim cương) theo bảng trọng số bậc hiếm, tự động quy đổi cầu thủ trùng sang đá nâng bậc hoặc tài nguyên. | Đã triển khai |
| FR-G07 | Giao diện & bản địa hóa | Hỗ trợ chuyển đổi tức thời ngôn ngữ Tiếng Việt / Tiếng Anh, chỉnh âm lượng nhạc nền và hiệu ứng, tạm dừng trận đấu và kéo thả tùy biến bố cục nút cảm ứng. | Đã triển khai |
| FR-G08 | Xuất nhật ký trận đấu | Thu gom thao tác theo từng nhịp và gửi bất đồng bộ về máy chủ thu thập dữ liệu mà không làm gián đoạn vòng lặp mô phỏng. | Đang phát triển (đã có nguyên mẫu HTTP, chờ đồng bộ lược đồ chung) |
| NFR-G01 | Tính tất định & tách tầng | Lõi mô phỏng C++20 không phụ thuộc công cụ đồ họa; cùng cấu hình chỉ số và chuỗi đầu vào phải sinh ra diễn biến trạng thái đồng nhất giữa chế độ có và không có giao diện. | Đã triển khai |
| NFR-G02 | Hiệu năng biên ngôn ngữ | Giao tiếp C++ – C# mỗi nhịp 16,67 ms sử dụng bản ghi kích thước cố định, không phát sinh cấp phát bộ nhớ thu gom rác (GC) trong vòng lặp thi đấu ổn định. | Đã triển khai |
| NFR-G03 | An toàn dữ liệu & đa nền tảng | Ghi lưu hồ sơ tiến trình theo cơ chế nguyên tử có tệp sao lưu dự phòng; vận hành ổn định trên cả Windows (`x86_64`) và Android (`arm64-v8a` IL2CPP). | Đã triển khai |

### 3.1.3. Biểu đồ ca sử dụng và đặc tả chức năng

Hệ thống ca sử dụng tổng quát của trò chơi giữ nguyên theo biểu đồ ca sử dụng `UCTQ` đã được thống nhất trong dự án Visual Paradigm của nhóm (`DATN_SpikeCross.vpp`), bao quát các nhóm chức năng điều hướng chế độ chơi, thi đấu, quản lý nhân vật, tuyển mộ và cài đặt hệ thống. Bảng 3.2 trình bày đặc tả chi tiết năm nhóm ca sử dụng cốt lõi của phân hệ Game.

**Bảng 3.2. Đặc tả các ca sử dụng cốt lõi của phân hệ Game**

| Mã UC | Tên ca sử dụng | Tác nhân | Tiền điều kiện | Luồng sự kiện chính | Hậu điều kiện |
|---|---|---|---|---|---|
| UC-G01 | Thực hiện màn hướng dẫn tương tác | Người chơi | Hồ sơ người chơi đã nạp; người chơi chọn một trong 3 màn đầu tại màn hình Chiến dịch PvE. | 1. Hệ thống mở sân hướng dẫn tương ứng và hiển thị hộp thoại chỉ dẫn theo ngôn ngữ đang chọn.<br>2. Hệ thống mở khóa từng thao tác mục tiêu và gợi ý vị trí đứng trên sân.<br>3. Người chơi thực hiện đủ số lượt thao tác hợp lệ được lõi mô phỏng xác nhận. | Màn hướng dẫn được đánh dấu hoàn thành với mức 3 sao, mở khóa màn kế tiếp và lưu tiến trình. |
| UC-G02 | Thi đấu chiến dịch PvE hoặc đấu cược PvP | Người chơi, Bot AI | Đã có cầu thủ ra sân hợp lệ; đủ số dư Kim cương nếu tham gia đặt cược. | 1. Hệ thống truyền chỉ số cầu thủ hai bên và điểm thắng mục tiêu (11 điểm) xuống lõi mô phỏng.<br>2. Ở mỗi nhịp 60 Hz, lõi mô phỏng kết hợp thao tác của người chơi và quyết định của Bot AI để cập nhật vật lý, thể lực và tỷ số.<br>3. Tầng trình diễn cập nhật hình ảnh, máy quay, âm thanh và giao diện cho tới khi có bên đạt điểm thắng. | Hiển thị bảng tổng kết trận đấu; cộng thưởng hoặc quyết toán quỹ cược và ghi lưu hồ sơ an toàn. |
| UC-G03 | Tuyển mộ vận động viên (Gacha) | Người chơi | Đang ở màn hình Tuyển mộ; số dư đạt tối thiểu 50 Kim cương (1 lượt) hoặc 450 Kim cương (10 lượt). | 1. Người chơi chọn gói chiêu mộ 1 lượt hoặc 10 lượt.<br>2. Hệ thống khấu trừ Kim cương và rút ngẫu nhiên theo bảng tỷ lệ 13 bậc hiếm.<br>3. Mở khóa cầu thủ mới vào danh sách đội hình (hoặc quy đổi cầu thủ trùng sang đá nâng bậc/tài nguyên) và trình chiếu kết quả. | Danh sách sở hữu, kho đá và số dư tiền tệ được cập nhật và lưu bền vững. |
| UC-G04 | Quản lý đội hình, nâng cấp và ghép đá | Người chơi | Sở hữu ít nhất một cầu thủ hoặc có đá nâng bậc trong kho vật phẩm. | 1. Người chơi chọn cầu thủ đại diện ra sân tại màn Quản lý đội hình.<br>2. Phân bổ Vàng và EXP để tăng 4 chỉ số cơ bản trong phạm vi bể điểm tiềm năng của bậc hiếm.<br>3. Sử dụng đá cùng hạng để nâng bậc giới hạn (+1..+5) hoặc ghép 3 đá bậc thấp thành 1 đá bậc cao hơn tại Kho vật phẩm. | Chỉ số thực chiến mới của cầu thủ được lưu và áp dụng cho các trận đấu tiếp theo. |
| UC-G05 | Tùy chỉnh bố cục điều khiển và cài đặt | Người chơi | Mở hộp thoại Cài đặt tại sảnh chính hoặc bảng Tạm dừng trong trận đấu. | 1. Người chơi thay đổi ngôn ngữ hiển thị (Việt / Anh), mức âm lượng hoặc chế độ hỗ trợ nhảy đón bóng.<br>2. Trong trận đấu, mở công cụ tùy chỉnh giao diện để kéo thả vị trí và điều chỉnh tỷ lệ kích thước các cụm nút cảm ứng. | Cấu hình hiển thị và bố cục nút bấm được áp dụng tức thời và lưu cho các phiên chơi sau. |

### 3.1.4. Luồng chơi trận, quản lý nhân vật và lưu tiến trình

Luồng vận hành tổng thể kết nối 12 màn hình từ khi khởi động ứng dụng, điều hướng qua các phân khu quản lý đội hình cho tới vòng đời một trận đấu được thể hiện trên Hình 3.1.

![Hình 3.1. Biểu đồ hoạt động điều hướng 12 cảnh và luồng thực thi tổng thể của trò chơi.](../docs/diagrams/BD02_DieuHuongScene_VaLuongThucThiGame.png)

*Hình 3.1. Biểu đồ hoạt động điều hướng 12 cảnh và luồng thực thi tổng thể của trò chơi.*

Như trình bày trên Hình 3.1, vòng đời ứng dụng được tổ chức thành ba chặng tách biệt để tránh xung đột trạng thái khi chuyển cảnh:
- **Khởi tạo phiên dữ liệu:** Khi vào Sảnh chính, ứng dụng nạp danh mục cấu hình gốc (hồ sơ 18 cầu thủ, 13 bậc hiếm, thông số màn chơi) cùng tệp lưu tiến trình cục bộ của người chơi; nếu tệp lưu chính gặp lỗi do tắt máy đột ngột ở phiên trước, hệ thống tự động khôi phục từ bản sao lưu dự phòng.
- **Quản lý tiến trình ngoài trận:** Mọi thao tác chiêu mộ, nâng chỉ số, nâng bậc, ghép đá và chọn cầu thủ ra sân tại các màn chức năng đều được kiểm tra điều kiện hợp lệ tập trung tại tầng quản lý phiên trước khi ghi lưu nguyên tử xuống bộ nhớ thiết bị.
- **Thi đấu và quyết toán kết quả:** Khi bắt đầu một màn PvE hoặc trận đặt cược, hệ thống đóng gói ngữ cảnh trận đấu (chỉ số hai bên, loại sân, điểm thắng mục tiêu) và chuyển sang cảnh sân hướng dẫn hoặc sân thi đấu chính thức. Sau khi lõi C++20 xác định bên thắng cuộc, ứng dụng chờ hoàn tất chuyển động cuối pha bóng rồi mở bảng tổng kết, quyết toán phần thưởng và đưa người chơi trở về màn hình xuất phát tương ứng.

## 3.2. Phân tích phần Server

*(Ghi chú phạm vi: Nội dung mục 3.2 được tổng hợp có kiểm chứng từ tài liệu báo cáo nhánh Server `BaoCaoDoAn.md` và đối chiếu với hợp đồng dữ liệu mục tiêu của nhóm).*

### 3.2.1. Yêu cầu thu thập và quản lý log trận đấu

Phân hệ Server đóng vai trò cổng tiếp nhận tập trung nhật ký thao tác trận đấu từ thiết bị người chơi nhằm xây dựng kho dữ liệu hành vi cho hệ thống huấn luyện AI. Máy chủ không can thiệp vào vòng lặp vật lý thời gian thực của trò chơi mà quản lý vòng đời dữ liệu của mỗi trận đấu qua ba loại bản tin JSON: `Start` (ghi nhận mã trận, mã người chơi và bốn chỉ số của hai bên đầu trận), `Action` (ghi nhận mảng các khung hình thao tác, mỗi khung gồm hành động `Action` và hướng di chuyển `Move` của cả người chơi lẫn Bot) và `End` (ghi nhận tỷ số chung cuộc). Cấu trúc JSON mục tiêu đầy đủ của ba loại gói tin được trình bày tại Phụ lục B.1.

Các quy tắc kiểm tra dữ liệu đầu vào của phân hệ Server và kết quả đối chiếu với phân hệ Game được tóm tắt trong Bảng 3.3.

**Bảng 3.3. Ràng buộc dữ liệu bản tin của phân hệ Server và ghi chú đối chiếu với phân hệ Game**

| Loại bản tin / Hạng mục | Trường dữ liệu bắt buộc | Quy tắc kiểm tra theo thiết kế Server | Ghi chú đối chiếu với phân hệ Game |
|---|---|---|---|
| **Khung bản tin** | Độ dài và mã hóa | Dung lượng gói lớn hơn 0 và không vượt quá 10 MiB; chuỗi JSON mã hóa UTF-8 hợp lệ. | Đủ khả năng chứa trọn một lô thao tác của cả pha bóng dài hoặc toàn trận đấu. |
| **Định danh chung** | `TypeMsg`, `user_id`, `match_id` | Chuỗi khác rỗng; `TypeMsg` thuộc một trong ba giá trị `Start`, `Action`, `End`. | Khớp hoàn toàn với lược đồ hợp đồng mục tiêu của nhóm. |
| **Gói `Start`** | Chỉ số `Player` và `Bot` (`atk`, `def`, `speed`, `jump`) | Cả bốn chỉ số của mỗi bên là số nguyên không âm. | Tương thích trực tiếp với bốn chỉ số thực chiến trong lõi mô phỏng C++20. |
| **Gói `Action`** | Mảng `Data[]` chứa `{Frame, Player, Bot}` | Mảng khác rỗng, `Frame > 0`; `Move` thuộc `{None, Left, Right}`; báo cáo Server hiện liệt kê `Action` thuộc `{None, Bump, Set, Jump, Spike}`. | **Cần nhóm Server mở rộng danh mục `Action`:** Lõi mô phỏng và nhánh AI sử dụng tập hành động chi tiết hơn gồm phát bóng, ba mức lực đập, trượt cứu bóng và hai pha giao bóng tấn công (chi tiết tại Phụ lục A.3). |
| **Gói `End`** | Điểm số `Player.score`, `Bot.score` | Điểm số hai bên là số nguyên không âm; cập nhật trạng thái trận sang hoàn tất (`ended`). | Khớp với hợp đồng kết thúc trận đấu. |

### 3.2.2. Ca sử dụng tiếp nhận, lưu trữ và phục hồi dữ liệu

Phân hệ Server phục vụ hai tác nhân ngoài là ứng dụng **Game Client** (gửi nhật ký lên) và **Hệ thống huấn luyện AI** (truy vấn nhật ký qua API chỉ đọc), cùng tác vụ nền nội bộ phục hồi dữ liệu dự phòng. Giữ nguyên hệ thống biểu đồ ca sử dụng hiện có, các chức năng chính và giao diện truy vấn của Server được tóm tắt trong Bảng 3.4.

**Bảng 3.4. Đặc tả các chức năng tiếp nhận, phục hồi và giao diện truy vấn của phân hệ Server**

| Mã chức năng | Tên chức năng / Giao diện | Tác nhân | Quy trình xử lý chính theo thiết kế Server |
|---|---|---|---|
| UC-S01 | Tiếp nhận và kiểm tra gói nhật ký | Game Client | Đọc bản tin từ kết nối mạng, kiểm tra giới hạn 10 MiB và các ràng buộc tại Bảng 3.3; trả mã xác nhận thành công (`OK`, `DUPLICATE`, `OK_PENDING`) hoặc mã lỗi (`ERR_SIZE`, `ERR_FORMAT`). |
| UC-S02 | Lưu trữ thông tin trận và khung hình | Dịch vụ tiếp nhận | Cập nhật kết hợp tạo mới (`upsert`) thông tin trận theo `match_id`, chèn lô các khung hình của gói `Action` vào kho dữ liệu MongoDB và chốt tỷ số khi nhận gói `End`. |
| UC-S03 | Ghi dự phòng khi cơ sở dữ liệu lỗi | Dịch vụ tiếp nhận | Khi MongoDB tạm ngừng phản hồi, ghi nối tiếp nguyên vẹn gói tin vào tệp dự phòng định dạng dòng JSON trên đĩa và trả mã `OK_PENDING` để không làm mất dữ liệu phía người chơi. |
| UC-S04 | Phát lại dữ liệu dự phòng & dọn trận treo | Bộ lập lịch nền | Định kỳ quét các tệp dự phòng đã đóng để nạp lại vào MongoDB khi dịch vụ khôi phục; nhận diện các trận thiếu gói `End` quá hạn sang trạng thái bỏ dở (`abandoned`). |
| API-S01 | `GET /api/v1/health` | Công cụ giám sát | Kiểm tra trạng thái hoạt động của dịch vụ API và kết nối cơ sở dữ liệu (không yêu cầu khóa xác thực). |
| API-S02 | `GET /api/v1/matches` | Hệ thống AI | Liệt kê danh sách trận đấu theo thời gian và trạng thái (`ended`) có phân trang, yêu cầu khóa xác thực trên tiêu đề `X-API-Key`. |
| API-S03 | `GET /api/v1/matches/{match_id}` và `/frames` | Hệ thống AI | Truy xuất thông tin chỉ số đầu trận và tải từng trang chuỗi khung hình thao tác đã sắp xếp tăng dần theo thứ tự nhịp. |

### 3.2.3. Yêu cầu toàn vẹn dữ liệu và xử lý gửi trùng

Để tập dữ liệu hành vi không bị sai lệch phân phối do lỗi truyền lại trên mạng di động, phân hệ Server đặt ra bốn yêu cầu toàn vẹn cốt lõi:
- **Khóa chống trùng tự nhiên ở tầng cơ sở dữ liệu:** Mỗi trận đấu là duy nhất theo `match_id`, và mỗi khung hình thao tác là duy nhất theo cặp khóa ghép `(match_id, frame)`. Gửi lặp lại gói `Start` hoặc `End` chỉ cập nhật lũy đẳng cùng một bản ghi trận.
- **Chịu lỗi trùng lặp một phần trong lô khung hình:** Khi một gói `Action` được gửi lại có lẫn cả khung hình cũ và mới, cơ chế chèn lô không thứ tự phải bỏ qua các khung đã tồn tại và vẫn lưu đầy đủ các khung hình mới.
- **Chấp nhận gói tin đến lệch thứ tự:** Trường hợp gói `Action` hoặc `End` tới trước gói `Start` (do gửi bất đồng bộ hoặc phát lại từ tệp dự phòng), hệ thống vẫn lưu giữ an toàn các khung hình theo `match_id` và hợp nhất đầy đủ chỉ số cầu thủ khi gói `Start` được xử lý.
- **Phân loại rõ trạng thái vòng đời trận đấu:** Tách biệt ba trạng thái đang diễn ra (`started`), đã hoàn thành (`ended`) và bỏ dở (`abandoned`) để nhánh huấn luyện AI dễ dàng lọc nguồn dữ liệu sạch.

## 3.3. Phân tích phần AI

### 3.3.1. Đầu vào, đầu ra và phạm vi điều khiển của bot

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

### 3.3.2. Yêu cầu đối với dữ liệu và nhãn hành động

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

### 3.3.3. Quy trình huấn luyện, tích hợp và đánh giá bot

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

## 3.4. Yêu cầu kết nối giữa các phân hệ

### 3.4.1. Dữ liệu và hành động trao đổi giữa Game - AI

Đối chiếu kiến trúc hệ thống điều khiển đối thủ trên nhánh sản phẩm chính với nhánh nghiên cứu AI (`feat/dong`) cho phép làm rõ bản chất của dữ liệu trao đổi giữa lõi trò chơi và mô hình học máy trên bốn khía cạnh:

1. **Phân biệt rõ mô hình huấn luyện với vector đặc trưng trạng thái:** Mô hình được xây dựng trên nhánh AI là **rừng ngẫu nhiên (Random Forest)** gồm 100 cây quyết định phân loại 9 hành động rời rạc, hoàn toàn không phải mạng nơ-ron và **không sử dụng khái niệm vector nhúng (embedding vector)**. Ở mỗi nhịp 60 Hz, lõi mô phỏng trích xuất một vector đặc trưng trạng thái kích thước cố định (21 chiều ở bản cơ sở hoặc 27 chiều ở bản mở rộng hướng tấn công, phản ánh vị trí, vận tốc, điểm rơi dự kiến của bóng, số chạm và hồi chiêu); dữ liệu mô hình thực chất là tập cấu trúc cây phân nhánh và bảng phân phối xác suất tại các nút lá.
2. **Kiến trúc điều khiển lai và ranh giới ý định hành động:** Mô hình Random Forest chỉ đảm nhiệm quyết định *chọn kỹ thuật đánh bóng* (trả về phân phối xác suất trên 9 lớp hành động), trong khi việc di chuyển ngang đón điểm rơi và canh nhịp bật nhảy cơ sở vẫn do bộ điều hướng hình học đảm nhiệm. Đầu ra của mô hình đi qua một lớp **mặt nạ an toàn vật lý** (loại bỏ các hành động sai luật hoặc chưa đủ ngưỡng độ cao đập bóng) rồi xuất ra cùng một cấu trúc *ý định hành động* chuẩn như người chơi và Bot quy tắc. Nhờ ranh giới này, việc cập nhật mô hình AI không làm thay đổi bất kỳ quy tắc vật lý hay tính điểm nào của lõi mô phỏng.
3. **Yêu cầu chuyển đổi định dạng đóng gói mô hình:** Trên nhánh nghiên cứu, mô hình 100 cây đang được xuất thành tệp mã nguồn C++ tĩnh dung lượng khoảng 20 MB, buộc phải biên dịch lại thư viện gốc mỗi khi thay mô hình. Để nhận mô hình mới từ máy chủ ở thời gian chạy trên Android và Windows, dữ liệu cây cần được đóng gói sang định dạng tệp nhị phân phẳng gọn nhẹ (khoảng 3,4 MB chưa nén, còn khoảng 1 MB khi nén truyền mạng).
4. **Yêu cầu đồng bộ thông số vật lý khi tái tạo dữ liệu huấn luyện:** Giữa thời điểm tách nhánh nghiên cứu AI và lõi mô phỏng hiện hành có 7 thay đổi vật lý quan trọng, đáng chú ý nhất là cao độ mặt sàn dịch chuyển từ 150 px lên 265 px, thay đổi hệ số vận tốc bóng ngang, chuyển sang mô hình nhảy hai pha và bổ sung cơ chế thể lực – trượt cứu bóng – giao bóng tấn công hai giai đoạn. Vì các nút cây quyết định so sánh trực tiếp ngưỡng tọa độ và vận tốc, mô hình cũ không thể ghép trực tiếp mà cần được tái tạo dữ liệu bằng trình mô phỏng không giao diện trên lõi C++20 mới và huấn luyện lại trước khi kích hoạt chính thức.

### 3.4.2. Luồng dữ liệu Game - Server và Server - AI

Đối chiếu hợp đồng ba bản tin JSON mục tiêu (`Start`, `Action`, `End` tại Phụ lục B.1) với mã nguồn C# hiện tại trong dự án Unity và báo cáo kỹ thuật nhánh Server cho thấy bức tranh tương thích và các điểm cần đồng bộ tại Bảng 3.5.

**Bảng 3.5. Đối chiếu hợp đồng dữ liệu mục tiêu, hiện trạng phía Unity C# và thiết kế nhánh Server**

| Tiêu chí đối chiếu | Hợp đồng mục tiêu | Hiện trạng phía Unity C# | Thiết kế trong báo cáo Server | Kết luận tương thích & Việc cần đồng bộ |
|---|---|---|---|---|
| **Giao thức truyền tải** | Chưa khóa cứng tầng giao vận dưới JSON | Có bản mẫu gửi HTTP `POST` bất đồng bộ (mặc định đang tắt) và một tệp thử nghiệm TCP rời chưa gắn vào cảnh đấu. | Chỉ mở tiếp nhận nhật ký qua Raw TCP cổng 9000 có tiền tố độ dài 4 byte; cổng HTTP chỉ mở `GET` cho AI. | **Đang lệch giao thức:** Cần thống nhất một giao thức chung giữa Unity và cổng tiếp nhận của Server. |
| **Lược đồ JSON & Gom lô** | Ba gói `Start`, `Action` (mảng nhiều nhịp), `End` | Đang đóng gói theo từng pha bóng và chỉ mới ghi thao tác phía người chơi. | Phân tích đúng cấu trúc ba gói `Start`, `Action`, `End`; hỗ trợ chèn lô nhưng giả định mỗi gói chỉ gom 10 khung (~502 kết nối/trận). | Lược đồ Server **tương thích hoàn toàn** với hợp đồng mục tiêu; phía C# cần chuyển sang xuất đúng 3 loại gói và giữ cơ chế gom lô theo từng pha bóng (10–25 gói/trận) để tránh mở hàng trăm kết nối. |
| **Miền giá trị `Action`** | Tên hành động của `Player` và `Bot` | Quản lý đầy đủ 15 mã trạng thái hành động của lõi C++20. | Bộ kiểm tra chỉ cho phép 5 chuỗi (`None`, `Bump`, `Set`, `Jump`, `Spike`). | **Cần cập nhật phía Server** để không từ chối các gói chứa hành động phát bóng, ba mức đập và trượt cứu bóng. |
| **Sinh mã `match_id`** | Định danh duy nhất mỗi trận | Ứng dụng khách tự sinh chuỗi mã trận kèm định danh ngẫu nhiên khi bắt đầu trận. | Lược đồ gói `Start` nhận `match_id` từ Client, nhưng một đoạn thuyết minh trong báo cáo Server lại ghi Server cấp phát mã này. | Cần chốt quy tắc **Client tự sinh `match_id` (UUID)** để hỗ trợ gom nhật ký ngay cả khi mạng chập chờn đầu trận. |
| **Cơ chế `ACK` & Gửi lại** | Đảm bảo không mất và không trùng khung hình | Gửi qua hàng đợi bộ nhớ RAM tối đa 32 gói, chưa lưu hàng đợi xuống đĩa và chưa tự thử lại theo cấp số nhân. | Trả dòng mã phản hồi cho từng gói và chống trùng lũy đẳng bằng chỉ mục duy nhất trên MongoDB. | Tầng chống trùng của Server đã sẵn sàng; phía Unity cần bổ sung lưu hàng đợi chờ gửi xuống bộ nhớ cục bộ kèm cơ chế thử lại khi rớt mạng. |

Để lựa chọn giao thức truyền tải phù hợp nhất cho giai đoạn phát hành đầu tiên của trò chơi, Bảng 3.6 so sánh trực tiếp phương án **Raw TCP có tiền tố độ dài 4 byte** (theo bản thảo Server hiện tại) với phương án **HTTPS REST API** (cổng chuẩn 443).

**Bảng 3.6. So sánh Raw TCP và HTTPS REST API cho bài toán gửi nhật ký trận đấu từ thiết bị di động**

| Tiêu chí đánh giá | Raw TCP + Tiền tố 4 byte (Cổng 9000) | HTTPS REST API (Cổng chuẩn 443) |
|---|---|---|
| **Hiệu năng & Băng thông** | Tiêu đề khung rất nhỏ (4 byte), nhưng khi gửi gom lô theo từng pha bóng (10–25 giây/lần), mức tiết kiệm băng thông không đáng kể. | Tiêu đề HTTP vài trăm byte nhưng hỗ trợ nén `gzip` và tái sử dụng kết nối (*Keep-Alive*), giúp tổng dung lượng truyền thực tế nhỏ hơn JSON thô. |
| **Độ phức tạp phía Unity** | Phải tự quản lý luồng đọc/ghi socket riêng, tự ghép mảnh byte, phát hiện kết nối đứt ngầm và đồng bộ dòng phản hồi. | Sử dụng trực tiếp thư viện `UnityWebRequest` bất đồng bộ có sẵn của Unity 6 với cơ chế quản lý thời gian chờ và mã trạng thái chuẩn. |
| **Bảo mật dữ liệu** | Truyền văn bản thuần không mã hóa, dễ bị can thiệp hoặc gửi giả mạo gói nhật ký làm nhiễu dữ liệu huấn luyện AI. | Mã hóa toàn trình qua TLS 1.2/1.3, xác thực chứng chỉ máy chủ và dễ gắn khóa kiểm tra nguồn gửi trên tiêu đề HTTP. |
| **Tương thích Android** | Cổng phi chuẩn 9000 dễ bị chặn bởi tường lửa Wi-Fi công cộng/trường học; kết nối TCP dài dễ bị hệ điều hành di động thu hồi khi chuyển mạng. | Đi qua cổng 443 tương thích với mọi mạng Wi-Fi / 4G và đáp ứng mặc định chính sách bảo mật mạng của Android 9 trở lên. |
| **Vận hành & Mở rộng** | Khó đặt sau tầng cân bằng tải web hoặc giới hạn tần suất theo đường dẫn. | Dễ dàng đặt sau Nginx Reverse Proxy để quản lý chứng chỉ TLS, giới hạn tốc độ gửi và dùng chung hạ tầng với `ApiServer` hiện có. |

**Đề xuất kiến trúc cho bản phát hành đầu tiên:** Đồ án đề xuất sử dụng **HTTPS REST API (cổng 443)** làm giao thức truyền nhật ký chính thức, giữ nguyên cấu trúc ba gói JSON (`Start`, `Action`, `End`). Phương án này tận dụng nguyên vẹn tầng kiểm tra dữ liệu, lưu trữ MongoDB và ghi dự phòng của nhóm Server (chỉ cần mở thêm một điểm cuối nhận `POST` trên dịch vụ HTTP sẵn có đặt sau Reverse Proxy TLS), đồng thời đảm bảo tính ổn định và bảo mật khi phát hành ứng dụng lên nền tảng Android.

### 3.4.3. Điều kiện chấp nhận và phạm vi tích hợp

Mức độ sẵn sàng hiện tại và các điều kiện chấp nhận kỹ thuật cho từng ranh giới tích hợp của hệ thống được tổng hợp trong Bảng 3.7.

**Bảng 3.7. Đánh giá mức độ sẵn sàng và điều kiện chấp nhận tích hợp giữa ba phân hệ**

| Ranh giới tích hợp | Thành phần đã sẵn sàng | Hạng mục còn thiếu cần đồng bộ | Điều kiện chấp nhận khi hợp nhất |
|---|---|---|---|
| **Lõi C++20 $\leftrightarrow$ Unity 6** | Cầu nối C-ABI kích thước cố định, bảng trạng thái hai bộ đệm, trình giải mã kiểm chứng và 12 màn hình trò chơi. | Xuất bổ sung mã hành động tức thời của Bot sang tầng C# khi bật ghi nhật ký hai bên cho gói `Action`. | Không phát sinh lỗi biên dịch hay cấp phát GC mỗi nhịp; vượt qua toàn bộ bộ kiểm thử hợp đồng. |
| **Unity 6 $\rightarrow$ Server** | Khung hàng đợi gửi HTTP bất đồng bộ phía C#; tầng lưu trữ chống trùng MongoDB và ghi dự phòng phía Server. | Chuẩn hóa bộ xuất JSON đúng 3 gói `Start/Action/End`, mở rộng danh sách `Action` hợp lệ và bật cổng `POST` qua HTTPS. | Mất mạng hoặc máy chủ dừng không gây khựng nhịp 60 Hz của trận đấu; gửi lặp gói không tạo bản ghi trùng. |
| **Server $\rightarrow$ Huấn luyện AI** | API truy vấn chỉ đọc có khóa `X-API-Key`; kiến trúc C++20 độc lập đồ họa cho phép biên dịch trình tái diễn không giao diện. | Đồng bộ 7 thông số vật lý mới sang nhánh huấn luyện và cố định hạt giống ngẫu nhiên đầu trận cho các pha xác suất đỡ văng bóng. | Chuỗi vị trí bóng và nhân vật khi tái diễn không giao diện khớp với diễn biến trận đấu gốc. |
| **Mô hình AI $\rightarrow$ Lõi C++20** | Bộ suy luận Random Forest C++ thuần, mặt nạ an toàn vật lý và bộ mẫu đối chiếu `Golden Test` trên nhánh AI. | Trình xuất tệp mô hình nhị phân phẳng (`.srf`) và hàm C-ABI nạp mô hình từ bộ nhớ kèm cơ chế quay lui về Bot quy tắc. | Khớp 100% bộ mẫu `Golden Test` giữa Python và C++; thời gian suy luận nhỏ hơn 0,2 ms/nhịp; tự dùng Bot quy tắc nếu tệp mô hình lỗi. |

## 3.5. Kết luận chương

Chương 3 đã xác lập hệ thống yêu cầu chức năng, phi chức năng, đặc tả ca sử dụng và luồng điều hướng sản phẩm của phân hệ Game, tổng hợp có kiểm toán các yêu cầu toàn vẹn dữ liệu của phân hệ Server và làm rõ toàn bộ các hợp đồng kết nối `Game – Server – AI`. Việc tách bạch bản chất mô hình rừng ngẫu nhiên với vector đặc trưng, nhận diện sớm nhu cầu đồng bộ vật lý giữa hai nhánh mã và lựa chọn HTTPS REST API cho môi trường di động tạo nền tảng kiến trúc nhất quán để triển khai thiết kế chi tiết ở Chương 4.

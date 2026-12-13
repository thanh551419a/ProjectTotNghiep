# CHƯƠNG 3. PHÂN TÍCH YÊU CẦU HỆ THỐNG

Chương 3 xác lập các yêu cầu nghiệp vụ, chức năng, phi chức năng và hợp đồng trao đổi dữ liệu của toàn bộ hệ thống. Nội dung chương đi từ đặc tả thiết kế trò chơi và luồng điều hướng `12` cảnh của phân hệ Game, tổng hợp yêu cầu thu thập – chống trùng nhật ký của phân hệ Server từ tài liệu đã kiểm toán, giữ nguyên khung đề mục phân tích của phân hệ AI để hợp nhất nhóm, và phân tích chi tiết các giao diện kết nối `Game – Server – AI` làm cơ sở cho thiết kế kỹ thuật ở Chương 4.

## 3.1. Phân tích phần Game

### 3.1.1. Tài liệu thiết kế trò chơi (GDD)

*The Spike Cross Remastered* được thiết kế theo thể loại đối kháng bóng chuyền hai chiều nhịp độ cao với góc nhìn ngang sân kết hợp mặt sàn phối cảnh `2.5D` hình thang. Vòng lặp trải nghiệm cốt lõi (*Core Gameplay Loop*) của sản phẩm kết hợp hai tầng gắn kết trực tiếp:

1. **Vòng lặp thi đấu trong trận (*In-Match Tactical Loop*):** Mỗi trận đấu diễn ra theo thể thức đối kháng trực diện trên mặt phẳng sân có kích thước quy chuẩn nội bộ `80 px = 1,00 m`, mặt sàn đặt tại `MIN_Y = 265,0 px`, tâm lưới đặt tại `NET_X = 1370,0 px` (chiều cao lưới `2,80 m`, hai biên cuối sân cách lưới `9,00 m` tại `x = 650,0 px` và `x = 2090,0 px`). Một Pha bóng (`Rally`) bắt đầu ở trạng thái cầm bóng chờ phát (`Reset`, `stateFrame = 0`), chuyển sang trạng thái bóng sống (`stateFrame = -1`) thông qua phát bóng cơ bản hoặc giao bóng tấn công hai giai đoạn giữ–thả nút `Bump`, tiếp diễn qua chuỗi tối đa `3` lần chạm mỗi bên (`Bump` đỡ bước một, `Set` chuyền hai dựng bóng, `Jump` bật nhảy kết hợp `SpikeLight` / `SpikeMedium` / `SpikeStrong` đập bóng trên không hoặc `Slide` bay người cứu bóng sát sàn) và kết thúc khi bóng chạm mặt sàn hoặc có đội vi phạm quá `3` chạm. Trận đấu kết thúc khi một bên đạt điểm thắng mục tiêu (`11` điểm trong các chế độ tiến trình Meta PvE/PvP theo `meta_config.json`, hoặc `15` điểm trong chế độ đấu tự do mặc định `SCORE_TO_WIN = 15`).
2. **Vòng lặp tiến trình ngoài trận (*Meta Progression Loop*):** Hoàn thành các màn chiến dịch PvE (`11` màn gồm `3` màn hướng dẫn tương tác luôn cấp tự động `3` sao và `8` màn đấu trùm tăng dần chỉ số) hoặc chiến thắng các đối thủ đặt cược tại đấu trường PvP cục bộ (`6` đối thủ đặt cược từ `3` đến `10` Kim cương) mang lại phần thưởng Vàng (`Gold`), Kim cương (`Diamonds`), Điểm kinh nghiệm nâng cấp (`Upgrade EXP`) và Đá nâng bậc (`Breakthrough Stones`). Người chơi sử dụng Kim cương tại hệ thống tuyển mộ để mở khóa các vận động viên thuộc `13` bậc hiếm (`D-` đến `S`), sắp xếp cầu thủ ra sân, dùng Vàng và EXP nâng `4` chỉ số (`ATK`, `DEF`, `SPEED`, `JUMP`), cũng như ghép đá `3 -> 1` và nâng bậc giới hạn `+1..+5` để vượt qua các màn có ngưỡng sức mạnh cao hơn.

Hệ thống điều khiển được thiết kế hướng thiết bị cảm ứng màn hình ngang đồng thời tương thích đầy đủ bàn phím trên máy tính: cụm bên trái điều khiển di chuyển ngang (`Move Left`, `Move Right`); cụm bên phải gồm các nút hành động ngữ cảnh tự chuyển nhãn giữa tư thế mặt đất và trên không, kèm cơ chế nhấn giữ – kéo chọn ba hướng lực đập (`0,22 s`) và công cụ tùy chỉnh vị trí, kích thước nút ngay trong màn tạm dừng (`Custom UI`).

### 3.1.2. Tác nhân và yêu cầu chức năng, phi chức năng

Phân hệ Game tương tác trực tiếp với hai tác nhân chính và một tác nhân hệ thống ngoài:
- **Người chơi (*Player*):** Tác nhân con người điều khiển cầu thủ bên trái sân, thực hiện các bài hướng dẫn tương tác, quản lý đội hình, tuyển mộ, nâng cấp nhân vật và tùy chỉnh cài đặt ngôn ngữ, âm thanh, bố cục phím bấm.
- **Đối thủ tự động (*Bot AI*):** Tác nhân điều khiển cầu thủ đối phương bên phải sân ở mỗi Nhịp mô phỏng `60 Hz` thông qua hệ thống `AIInputSystem` (chạy bộ luật quy tắc cơ sở mặc định hoặc mô hình học máy khi tích hợp).
- **Dịch vụ máy chủ thu thập nhật ký (*Log & Model Server — tác nhân liên kết tùy chọn*):** Nhận các gói nhật ký thao tác trận đấu khi tính năng gửi nhật ký được bật mà không làm gián đoạn luồng chơi ngoại tuyến.

Các yêu cầu chức năng (`FR-G*`) và yêu cầu phi chức năng (`NFR-G*`) của phân hệ Game được xác lập và tổng hợp trong Bảng 3.1.

**Bảng 3.1. Danh mục yêu cầu chức năng và phi chức năng của phân hệ Game**

| Mã yêu cầu | Nhóm yêu cầu | Mô tả chi tiết yêu cầu kỹ thuật | Trạng thái hiện tại |
|---|---|---|---|
| `FR-G01` | Mô phỏng trận đấu | Mô phỏng chuyển động, nhảy hai pha, giao bóng hai giai đoạn, đỡ/chuyền/đập bóng, bay người cứu bóng (`Slide`), thể lực (`Stamina`) và đỡ văng bóng (`Shank`) ở nhịp cố định `60 Hz`. | Đã triển khai |
| `FR-G02` | Vật lý bóng & luật | Tính quỹ đạo bóng parabol giải tích, xử lý va chạm mặt đỉnh và mặt bên của lưới không kẹt góc trên, nảy sàn hai giai đoạn, tính điểm trong/ngoài biên, lỗi quá `3` chạm và đổi giao bóng. | Đã triển khai |
| `FR-G03` | Hướng dẫn tân thủ | Cung cấp `3` màn hướng dẫn tương tác trực tiếp trong tiến trình PvE (di chuyển – đỡ – chuyền, bật nhảy – đập bóng tại vùng điểm ngọt `>= 80%`, giao bóng tấn công), tự động ghi nhận `3` sao khi hoàn thành. | Đã triển khai |
| `FR-G04` | Chế độ thi đấu | Hỗ trợ chiến dịch PvE `11` màn lưu tiến trình sao (`0..3` sao) và đấu trường PvP cục bộ `6` đối thủ có đặt cược Kim cương (`3..10` Kim cương, thưởng gấp đôi khi thắng) cùng chế độ đấu tự do. | Đã triển khai |
| `FR-G05` | Đội hình & nâng cấp | Quản lý danh sách `18` mẫu cầu thủ thuộc `3` vị trí (`WS`, `MB`, `Se`) và `13` bậc hiếm; hỗ trợ chọn cầu thủ ra sân, bán cầu thủ trùng, nâng cấp `4` chỉ số trong trần ngân sách điểm, nâng bậc `+1..+5` và ghép đá `3 -> 1`. | Đã triển khai |
| `FR-G06` | Tuyển mộ (Gacha) | Hỗ trợ quay tuyển mộ `1` lần (`50` Kim cương) hoặc `10` lần (`450` Kim cương) theo bảng trọng số bậc hiếm và chuyển đổi mảnh/đá nâng bậc theo quy định cấu hình. | Đã triển khai |
| `FR-G07` | Giao diện & bản địa hóa | Hỗ trợ chuyển đổi song ngữ Tiếng Việt / Tiếng Anh tức thời trên giao diện và hộp thoại hướng dẫn, điều chỉnh âm lượng BGM/SFX, tạm dừng hai tầng và tùy chỉnh bố cục nút bấm cảm ứng (`55%..260%`). | Đã triển khai |
| `FR-G08` | Xuất nhật ký trận đấu | Ghi nhận thao tác theo từng nhịp và đóng gói gửi về dịch vụ máy chủ thu thập dữ liệu mà không chặn luồng mô phỏng chính. | Đang phát triển (nguyên mẫu HTTP, cần đồng bộ lược đồ mục tiêu) |
| `NFR-G01` | Tính tất định & tách tầng | Lõi mô phỏng C++20 không phụ thuộc thư viện đồ họa Unity/Axmol; cùng chuỗi đầu vào và cấu hình chỉ số phải sinh ra chuỗi trạng thái trùng khớp giữa chế độ có giao diện và không giao diện. | Đã triển khai |
| `NFR-G02` | Hiệu năng biên ngôn ngữ | Giao tiếp C++ – C# mỗi nhịp `16,67 ms` sử dụng cấu trúc phẳng kích thước cố định (`36 B / 156 B / 4772 B`), không cấp phát bộ nhớ thu gom rác (`0 B` GC ở trạng thái ổn định). | Đã triển khai |
| `NFR-G03` | An toàn lưu trữ & đa nền tảng | Lưu hồ sơ người chơi nguyên tử qua tệp tạm `.tmp` và bản sao lưu `.bak`; biên dịch và vận hành ổn định trên cả Windows `x86_64` và Android `arm64-v8a` (IL2CPP) không lỗi tuần tự hóa cảnh. | Đã triển khai |

### 3.1.3. Biểu đồ ca sử dụng và đặc tả chức năng

Hệ thống ca sử dụng tổng quát của trò chơi kế thừa nguyên trạng biểu đồ ca sử dụng `UCTQ` đã được xây dựng trong tệp dự án Visual Paradigm (`DATN_SpikeCross.vpp`, gồm các tác nhân và nhóm chức năng điều hướng chế độ chơi, thi đấu, quản lý nhân vật, cửa hàng tuyển mộ và cài đặt hệ thống). Tuân thủ quy tắc bảo toàn hiện trạng các nội dung ca sử dụng đã thống nhất của nhóm, đồ án không vẽ lại hay thay đổi cấu trúc biểu đồ `UCTQ`, mà lập bảng đặc tả chi tiết điều kiện tiên quyết, luồng sự kiện chính và hậu điều kiện của các ca sử dụng cốt lõi tương ứng với mã nguồn thực tế trong Bảng 3.2.

**Bảng 3.2. Đặc tả các ca sử dụng cốt lõi của phân hệ Game**

| Mã UC | Tên ca sử dụng | Tác nhân | Tiền điều kiện | Luồng xử lý chính | Hậu điều kiện |
|---|---|---|---|---|---|
| `UC-G01` | Thực hiện màn hướng dẫn tương tác | Người chơi | Hồ sơ `SpikeMetaSession` đã nạp; người chơi mở màn `1..3` tại cảnh `PvECampaign`. | 1. `SpikeSceneRouter` nạp cảnh `TutorialStage1`, `TutorialStage2` hoặc `TutorialStage3`.<br>2. `SpikeInteractiveTutorialDirector` hiển thị thẻ chỉ dẫn song ngữ gắn trực tiếp trên cảnh, mở khóa từng thao tác mục tiêu.<br>3. Người chơi hoàn thành đủ số lần thao tác hợp lệ được lõi C++ xác nhận. | Màn hướng dẫn được ghi nhận hoàn thành với mức đánh giá cố định `3` sao, mở khóa màn kế tiếp và lưu vào `meta_save_v2.json`. |
| `UC-G02` | Thi đấu trận chiến dịch PvE / đấu cược PvP | Người chơi, Bot AI | Đã chọn `1` cầu thủ xuất phát hợp lệ; đủ số dư Kim cương nếu vào chế độ đặt cược `PvPArena`. | 1. Thiết lập ngữ cảnh trận đấu (`SpikePendingMatchContext`) với chỉ số cầu thủ người chơi và đối thủ.<br>2. Khởi tạo `SimulationRuntime` ở nhịp `60 Hz` trong cảnh `GameplayStage`.<br>3. Mỗi nhịp thu thập `Input` (`36 B`) của người chơi kết hợp quyết định của `AIInputSystem`, cập nhật vật lý – luật chơi và hiển thị qua `SimulationDataTable` cho đến khi một bên đạt `11` điểm. | Hiển thị `SpikeMatchResultOverlay` sau khoảng trễ kết thúc pha bóng; cộng thưởng Vàng/Kim cương/EXP/Đá hoặc quyết toán tiền cược và ghi lưu hồ sơ nguyên tử. |
| `UC-G03` | Tuyển mộ vận động viên (Gacha) | Người chơi | Đang ở cảnh `ShopScouting`; số dư Kim cương đạt tối thiểu `50` (quay đơn) hoặc `450` (quay `10` lần). | 1. Người chơi chọn gói tuyển mộ `1x` hoặc `10x`.<br>2. Hệ thống trừ Kim cương, rút ngẫu nhiên theo bảng trọng số `13` bậc hiếm (`D-` đến `S`) trong `base_data.json`.<br>3. Thêm cầu thủ mới vào kho đội hình (hoặc quy đổi vật phẩm theo cấu hình) và hiển thị thẻ kết quả. | Danh sách sở hữu và số dư tiền tệ được cập nhật tức thời và lưu bền vững xuống tệp JSON cục bộ. |
| `UC-G04` | Quản lý đội hình, nâng cấp và ghép đá | Người chơi | Sở hữu ít nhất `1` cầu thủ trong `PlayerManagement`, `PlayerUpgrade` hoặc mở kho `InventoryVault`. | 1. Chọn cầu thủ ra sân hoặc bán cầu thủ dư (giữ tối thiểu `1` cầu thủ kích hoạt).<br>2. Phân bổ Vàng và EXP nâng từng chỉ số `ATK/DEF/SPEED/JUMP` trong giới hạn trần ngân sách `statPoolMax`.<br>3. Dùng đá cùng bậc nâng giới hạn `+1..+5` hoặc ghép `3` đá bậc thấp thành `1` đá bậc kế tiếp trong `InventoryVault`. | Chỉ số thực chiến của cầu thủ được cập nhật sẵn sàng truyền xuống `Sim_SetPlayerStats` ở trận đấu tiếp theo. |
| `UC-G05` | Tùy chỉnh giao diện điều khiển và cài đặt | Người chơi | Mở hộp thoại `Settings` tại sảnh chính hoặc bảng `Pause -> Custom UI` trong trận đấu. | 1. Thay đổi ngôn ngữ (`VI`/`EN`) hoặc mức âm lượng BGM/SFX.<br>2. Trong trận đấu, kéo thả vị trí các nút hành động và điều chỉnh thanh trượt tỷ lệ cụm phím di chuyển (`55%..260%`). | Tùy chọn được áp dụng ngay trên giao diện đang mở và ghi xuống `PlayerPrefs` / cấu hình người dùng. |

### 3.1.4. Luồng chơi trận, quản lý nhân vật và lưu tiến trình

Để kết nối `12` cảnh độc lập thành một vòng đời sản phẩm liền mạch không xảy ra xung đột trạng thái khi chuyển màn, toàn bộ luồng điều hướng được kiểm soát tập trung qua bộ định tuyến `SpikeSceneRouter` kết hợp kho phiên dữ liệu đơn bản `SpikeMetaSession`. Luồng thực thi tổng thể từ lúc khởi động ứng dụng, điều hướng qua các phân khu quản lý Meta cho tới vòng đời khởi tạo – mô phỏng – quyết toán trận đấu được mô hình hóa trên Hình 3.1.

![Hình 3.1. Biểu đồ hoạt động điều hướng 12 cảnh và luồng thực thi tổng thể của trò chơi.](../docs/diagrams/BD02_DieuHuongScene_VaLuongThucThiGame.png)

*Hình 3.1. Biểu đồ hoạt động điều hướng 12 cảnh và luồng thực thi tổng thể của trò chơi.*

Như thể hiện trên Hình 3.1, luồng vận hành chia làm ba giai đoạn rõ rệt:
1. **Khởi tạo phiên và nạp cấu hình nền:** Khi ứng dụng khởi chạy vào cảnh `MainMenu` (chỉ số build `0`), `SpikeMetaSession` nạp tệp dữ liệu gốc bất biến `StreamingAssets/base_data.json` (chứa `18` hồ sơ cầu thủ, `13` bậc hiếm, `11` màn PvE và `6` đối thủ PvP) cùng cấu hình `meta_config.json`, sau đó đọc tệp lưu tiến trình `meta_save_v2.json` từ thư mục lưu trữ bền vững của hệ điều hành (`Application.persistentDataPath`). Nếu tệp lưu chính bị hỏng do mất điện hoặc tắt đột ngột ở phiên trước, hệ thống tự động khôi phục từ tệp sao lưu `.bak` trước khi khởi tạo hồ sơ mặc định.
2. **Điều hướng phân khu Meta ngoài trận:** Từ `MainMenu`, người chơi chuyển sang các cảnh `ShopScouting`, `PlayerManagement`, `PlayerUpgrade`, `InventoryVault`, `PvECampaign` hoặc `PvPArena` bằng cơ chế nạp cảnh đơn (`LoadSceneMode.Single`) có lớp phủ chuyển cảnh trượt ngang chống nhận thao tác kép. Mọi giao dịch thay đổi tài nguyên (quay Gacha, nâng chỉ số, nâng bậc, ghép đá, chọn cầu thủ ra sân) đều đi qua các hàm kiểm tra bất biến nghiệp vụ của `SpikeMetaSession` và kích hoạt quy trình ghi nguyên tử (`meta_save_v2.json.tmp` $\rightarrow$ sao lưu `.bak` $\rightarrow$ ghi đè tệp chính).
3. **Chuyển giao ngữ cảnh vào trận và quyết toán sau trận:** Khi người chơi chọn một màn trong `PvECampaign` hoặc đặt cược tại `PvPArena`, hệ thống đóng gói chỉ số cầu thủ hai bên, mã màn chơi, điểm thắng mục tiêu (`11` điểm) và loại kịch bản vào cấu trúc `SpikePendingMatchContext`, sau đó chuyển sang một trong bốn cảnh thi đấu (`TutorialStage1..3` cho `3` màn đầu của PvE, hoặc `GameplayStage` cho các màn PvE `4..11` và PvP; cảnh `New Scene` giữ vai trò sân đấu tự do / môi trường kiểm thử tự động). Khi lõi C++ báo trận đấu kết thúc (`matchWinner != 0`), tầng trình diễn chờ hoàn tất nhịp rơi và hoạt ảnh cuối pha bóng rồi mới hiển thị bảng tổng kết `SpikeMatchResultOverlay`, ghi nhận số sao hoặc phần thưởng vào `SpikeMetaSession` và đưa người chơi quay về cảnh xuất phát tương ứng.

## 3.2. Phân tích phần Server

*(Lưu ý nguồn dữ liệu: Toàn bộ nội dung mục 3.2 được tổng hợp có kiểm chứng từ tài liệu báo cáo nhánh Server `BaoCaoDoAn.md`, đối chiếu với hợp đồng dữ liệu mục tiêu của nhóm mà không tự ý suy diễn mã nguồn ngoài tài liệu được cung cấp).*

### 3.2.1. Yêu cầu thu thập và quản lý log trận đấu

Phân hệ Server đóng vai trò cổng tiếp nhận tập trung các nhật ký thao tác trận đấu gửi lên từ nhiều thiết bị người chơi để xây dựng kho dữ liệu hành vi phục vụ huấn luyện Bot AI. Hệ thống Server không chạy vòng lặp vật lý thời gian thực mà quản lý vòng đời dữ liệu của từng trận đấu theo chuỗi ba loại bản tin JSON: `Start` (khởi tạo hồ sơ trận và chỉ số hai bên `Player` / `Bot`), `Action` (ghi nhận danh sách các khung hình thao tác `Frame`, mỗi khung chứa cặp hành động `Action` và hướng di chuyển `Move` của cả người chơi lẫn Bot) và `End` (ghi nhận tỷ số kết thúc trận đấu).

Các ràng buộc kiểm tra dữ liệu đầu vào được tài liệu nhánh Server quy định cho từng loại bản tin được tổng hợp kèm ghi chú kiểm toán trong Bảng 3.3.

**Bảng 3.3. Cấu trúc tài liệu bản tin và ràng buộc dữ liệu của phân hệ Server (tổng hợp và kiểm toán từ báo cáo nhánh Server)**

| Hạng mục / Loại gói | Trường dữ liệu bắt buộc | Ràng buộc hợp lệ theo tài liệu Server | Ghi chú kiểm toán đối chiếu với phân hệ Game |
|---|---|---|---|
| **Giới hạn khung truyền** | Khung nhị phân tầng TCP | Độ dài phần thân `0 < length <= 10 MiB` (`10.485.760` byte); chuỗi JSON mã hóa UTF-8 hợp lệ (nếu sai độ dài trả `ERR_SIZE`). | Đủ sức chứa lô hàng trăm đến hàng nghìn khung hình thao tác trong một gói `Action`. |
| **Trường định danh chung** | `TypeMsg`, `user_id`, `match_id` | Chuỗi khác rỗng; `TypeMsg` thuộc tập `{"Start", "Action", "End"}`. | Khớp hoàn toàn với ba gói hợp đồng mục tiêu của đồ án. |
| **Gói `Start`** | `Data.Player`, `Data.Bot` (`atk`, `def`, `speed`, `jump`) | Bốn chỉ số của mỗi bên phải là số nguyên không âm (`>= 0`). | Khớp với `4` chỉ số thực chiến trong `CharacterStatStorage` của lõi C++20 (`int`). |
| **Gói `Action`** | `Data[]`: mảng phần tử `{Frame, Player, Bot}` | `Data` là mảng khác rỗng; `Frame` là số nguyên dương (`> 0`); `Move` thuộc `{"None", "Left", "Right"}`; tài liệu Server liệt kê `Action` thuộc `{"None", "Bump", "Set", "Jump", "Spike"}`. | **Cần nhóm Server xác nhận mở rộng tập `Action`:** Lõi C++20 và nhánh AI `feat/dong` sử dụng các mã hành động chi tiết hơn gồm `SpikeLight`, `SpikeMedium`, `SpikeStrong`, `Serve`, `Slide`, `PrepareAttackServe`, `LaunchAttackServe` thay vì một nhãn `"Spike"` gộp chung. |
| **Gói `End`** | `Data.Player.score`, `Data.Bot.score` | Điểm số hai bên là số nguyên không âm (`>= 0`), chuyển trạng thái trận sang `ended`. | Khớp hoàn toàn với hợp đồng gói `End` mục tiêu. |

### 3.2.2. Ca sử dụng tiếp nhận, lưu trữ và phục hồi dữ liệu

Từ góc nhìn phân hệ Server, hệ thống phục vụ hai tác nhân ngoài (ứng dụng `Game Client` gửi nhật ký lên và `AI Training System` đọc nhật ký phục vụ huấn luyện) cùng một tác nhân định thời nội bộ (`PendingImportJob` quét phục hồi các tệp ghi dự phòng). Giữ nguyên hệ thống biểu đồ ca sử dụng hiện có mà không vẽ lại biểu đồ UC, các ca sử dụng và giao diện truy vấn của phân hệ Server được đặc tả trong Bảng 3.4.

**Bảng 3.4. Đặc tả các ca sử dụng và giao diện truy vấn của phân hệ Server**

| Mã chức năng | Tên chức năng / Endpoint | Tác nhân kích hoạt | Mô tả quy trình xử lý theo thiết kế Server |
|---|---|---|---|
| `UC-S01` | Tiếp nhận và kiểm tra gói nhật ký (`Start` / `Action` / `End`) | `Game Client` | Đọc gói JSON từ kết nối mạng, kiểm tra giới hạn `10 MiB`, phân tích cú pháp JSON, đối chiếu các ràng buộc trường dữ liệu tại Bảng 3.3; trả mã phản hồi dòng văn bản `OK`, `DUPLICATE`, `OK_PENDING`, `ERR_SIZE` hoặc `ERR_FORMAT`. |
| `UC-S02` | Lưu trữ siêu dữ liệu trận đấu và khung hình thao tác | Dịch vụ tiếp nhận (`MatchRepository`) | Thực hiện `upsert` thông tin trận vào tập hợp `matches` theo `match_id`, chèn lô các khung hình của gói `Action` vào tập hợp `frames` trên MongoDB và cập nhật điểm kết thúc khi nhận gói `End`. |
| `UC-S03` | Ghi dự phòng ra đĩa khi MongoDB gián đoạn | Dịch vụ tiếp nhận (`SpoolWriter`) | Khi thao tác ghi MongoDB phát sinh ngoại lệ kết nối/thời gian chờ, tuần tự hóa nguyên vẹn gói tin thành một dòng trong tệp `.jsonl` dự phòng trên đĩa cứng và trả mã `OK_PENDING` cho phía gửi. |
| `UC-S04` | Quét nhập lại dữ liệu dự phòng và đánh dấu trận bỏ dở | Bộ lập lịch nội bộ (`PendingImportJob`) | Định kỳ theo tham số cấu hình (`intervalSeconds`, chỉ đọc tệp đủ tuổi `minAgeSeconds`) để phát lại các tệp `.jsonl` vào MongoDB; đồng thời nhận diện các trận ở trạng thái `started` không có gói `End` sang trạng thái `abandoned`. |
| `API-S01` | `GET /api/v1/health` | Công cụ giám sát / AI Client | Kiểm tra tình trạng sống của dịch vụ API và kết nối MongoDB (không yêu cầu khóa xác thực). |
| `API-S02` | `GET /api/v1/matches?from=&to=&status=&limit=&offset=` | `AI Training System` | Truy vấn danh sách các trận đấu theo khoảng thời gian và trạng thái (`ended`) có phân trang, yêu cầu tiêu đề xác thực `X-API-Key` (trả `401 Unauthorized` nếu thiếu hoặc sai khóa). |
| `API-S03` | `GET /api/v1/matches/{match_id}` và `/frames?from_frame=&limit=` | `AI Training System` | Truy xuất siêu dữ liệu chỉ số `Player`/`Bot` của một trận cụ thể và chuỗi khung hình thao tác theo trang đã sắp xếp tăng dần theo `frame`. |

### 3.2.3. Yêu cầu toàn vẹn dữ liệu và xử lý gửi trùng

Trong điều kiện mạng di động thực tế (chuyển vùng Wi-Fi / 4G, rớt kết nối tạm thời ngay sau khi máy chủ đã ghi cơ sở dữ liệu nhưng gói `ACK` chưa kịp quay về thiết bị), ứng dụng khách hoặc tiến trình nhập lại tệp dự phòng `.jsonl` có thể gửi lặp lại cùng một gói `Start`, `End` hoặc một lô `Action` chứa các khung hình đã tồn tại. Do đó, phân hệ Server đặt ra bốn yêu cầu toàn vẹn bắt buộc:

1. **Tính lũy đẳng theo khóa định danh tự nhiên:** Tập hợp `matches` phải duy trì chỉ mục duy nhất trên trường `match_id`, và tập hợp `frames` phải duy trì chỉ mục duy nhất ghép trên cặp `(match_id, frame)`. Mọi thao tác gửi lại gói `Start` hoặc `End` của cùng `match_id` chỉ cập nhật lũy đẳng tài liệu trận đấu thay vì sinh bản ghi mới.
2. **Chấp nhận lô khung hình trùng một phần (*Partial-Duplicate Batch Tolerance*):** Khi một gói `Action` chứa `N` khung hình trong đó một số khung đầu đã được lưu ở lần gửi trước, thao tác `insertMany` với chế độ không thứ tự (`ordered = false`) phải ghi thành công các khung hình còn thiếu, bắt riêng mã lỗi trùng khóa `11000` của MongoDB để bỏ qua an toàn và vẫn trả `OK` cho ứng dụng khách.
3. **Không làm sai lệch thứ tự khi gói đến trễ:** Trường hợp một gói `Action` hoặc `End` đến trước gói `Start` do gửi bất đồng bộ hoặc nhập lại từ tệp `.jsonl`, thao tác `upsert` trên `matches` phải giữ được bản ghi khung hình gắn với `match_id` mà không đánh rơi dữ liệu, sau đó bổ sung đầy đủ khối chỉ số `player` / `bot` khi gói `Start` được xử lý.
4. **Quản lý vòng đời ba trạng thái của trận đấu:** Mỗi trận đấu được phân loại rõ vào một trong ba trạng thái `started` (đang diễn ra), `ended` (đã nhận gói `End` hợp lệ với tỷ số cuối cùng) hoặc `abandoned` (quá thời gian không nhận thêm gói mới mà chưa có `End`), giúp hệ thống huấn luyện AI lọc riêng các trận hoàn chỉnh qua tham số `status=ended` khi cần đánh giá kết quả thắng thua.

## 3.3. Phân tích phần AI

### 3.3.1. Đầu vào, đầu ra và phạm vi điều khiển của bot

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

### 3.3.2. Yêu cầu đối với dữ liệu và nhãn hành động

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

### 3.3.3. Quy trình huấn luyện, tích hợp và đánh giá bot

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

## 3.4. Yêu cầu kết nối giữa các phân hệ

*(Lưu ý phạm vi: Mục 3.4 do thành viên phụ trách phần Game và kiến trúc biên hệ thống thực hiện dựa trên kết quả kiểm toán mã nguồn hiện hành, nhánh `feat/dong` và báo cáo nhánh Server).*

### 3.4.1. Dữ liệu và hành động trao đổi giữa Game - AI

Qua đối chiếu trực tiếp mã nguồn `AIInputSystem` trên nhánh chính (`HEAD`) với nhánh nghiên cứu AI (`origin/feat/dong`), giao diện trao đổi giữa Lõi mô phỏng C++20 và mô hình Bot AI được xác định trên bốn khái niệm dữ liệu tách biệt hoàn toàn — không đánh đồng mô hình đã huấn luyện với vector nhúng (*embedding vector*):

1. **Vector đặc trưng trạng thái đầu vào (*State Feature Vector*):** Là mảng số thực dấu phẩy động kích thước cố định được trích xuất trực tiếp từ `ComponentStorage` tại mỗi nhịp `60 Hz`, gồm phiên bản cơ sở `MlFeaturesV1` (`float[21]`: tọa độ, vận tốc nhân vật, vị trí – vận tốc – điểm rơi dự kiến `landingX` của bóng, số chạm `touchCount`, bên chạm cuối, hồi chiêu) và phiên bản mở rộng hướng tấn công `MlFeaturesV2` (`float[27]`: bổ sung `6` đặc trưng về độ cao so với ngưỡng đập `80%`, khoảng cách ngang tới bóng và góc lệch so với đỉnh lưới).
2. **Vector xác suất hành động đầu ra và Ý định hành động (`Action Probability Vector -> CharacterIntent`):** Mô hình xuất mảng xác suất `float[9]` ứng với `9` lớp hành động rời rạc (`0: None`, `1: Bump`, `2: Set`, `3: Spike`, `4: SpikeLight`, `5: SpikeMedium`, `6: SpikeStrong`, `7: Serve`, `8: Slide`), trong khi hướng di chuyển ngang (`moveAxis`) và thời điểm bật nhảy đón điểm rơi vẫn do bộ điều hướng hình học quy tắc đảm nhiệm (kiến trúc Bot lai *Hybrid Controller*). Sau bước lấy mẫu có điều chỉnh nhiệt độ và lọc qua **Mặt nạ hành động vật lý (*Action Masking*)** (khóa `Serve` khi bóng đang sống, khóa `Spike*` khi chưa đủ `80%` độ cao nhảy, khóa vượt chạm thứ `3`), kết quả cuối cùng ghi vào `IntentStorage` là cấu trúc chuẩn `CharacterIntent { moveAxis, action }`. Nhờ ranh giới này, việc thay đổi thuật toán bên trong `AIInputSystem` không làm thay đổi bất kỳ hệ thống vật lý hay luật chơi nào phía sau.
3. **Bản chất thực sự của dữ liệu mô hình truyền nhận (*Trained Random Forest Model Parameters*):** Trên nhánh `feat/dong`, mô hình **không phải mạng nơ-ron và hoàn toàn không sử dụng vector nhúng (`embedding vector`)**. Dữ liệu mô hình là tập tham số cấu trúc cây của một rừng ngẫu nhiên **Random Forest** (`100` cây quyết định, `21` đặc trưng đầu vào, `9` lớp đầu ra, tổng `311.552` nút phân nhánh `Node { left, right, feature, threshold }` và `155.876` nút lá lưu phân phối xác suất `9` lớp, kèm `20` mẫu kiểm chứng tự động `GoldenTestSample`). Trên nhánh `feat/dong`, mô hình này đang được xuất thành tệp tiêu đề C++ tĩnh `spike_ai_action_random_forest.h` dài `473.695` dòng (~`20,03 MB` mã nguồn văn bản), khiến việc cập nhật mô hình buộc phải biên dịch lại thư viện gốc. Để truyền mô hình từ Server xuống Game ở thời gian chạy, dữ liệu cần đóng gói là **tệp nhị phân phẳng chứa các mảng nút cây và xác suất lá (`.srf`, dung lượng khoảng `2,5–3,4 MB`, nén `gzip` còn khoảng `0,8–1,2 MB`)**.
4. **Yêu cầu đồng bộ môi trường vật lý giữa huấn luyện và thời gian chạy:** Đối chiếu `SystemConf.h` giữa nhánh `feat/dong` (tách nhánh tháng 10/2026) và nhánh chính `HEAD` phát hiện **7 sai khác thông số vật lý cốt lõi**: mặt sàn `MIN_Y` đổi từ `150,0 px` lên `265,0 px` (làm dịch toàn bộ đặc trưng tung độ tuyệt đối thêm `+115 px`), vận tốc ngang của bóng đổi từ `v0 * 0.05` sang `v0 * 0.04`, mô hình nhảy đổi từ `1` pha tuyến tính sang `2` pha có treo đỉnh `0,10 s`, bổ sung hệ thống thể lực `Stamina` / đỡ văng `Shank`, giao bóng tấn công `2` giai đoạn giữ–thả, nảy sàn `2` giai đoạn và kẹp quét ngang đỉnh lưới. Vì các ngưỡng phân nhánh `threshold` của cây quyết định so sánh trực tiếp trên giá trị tọa độ và vận tốc chưa chuẩn hóa theo mặt sàn, mô hình cũ trên `feat/dong` không thể ghép trực tiếp vào `HEAD` mà **bắt buộc phải tái tạo tập dữ liệu và huấn luyện lại trên lõi mô phỏng `HEAD`** (đồng thời nên chuẩn hóa tung độ tương đối theo `y - MIN_Y` trong bộ trích xuất đặc trưng).

### 3.4.2. Luồng dữ liệu Game - Server và Server - AI

Hợp đồng dữ liệu mục tiêu cho luồng gửi nhật ký thao tác từ `Game Client` lên `Server` được chuẩn hóa gồm ba cấu trúc bản tin JSON (`Start`, `Action`, `End`) giữ nguyên lược đồ như sau:

**1. Gói tin khởi tạo trận đấu (`Start`):**

```json
{
    "TypeMsg": "Start",
    "user_id": "1235",
    "match_id": "0987654321",
    "Data": {
        "Player": {
            "atk": 10,
            "def": 5,
            "speed": 3,
            "jump": 2
        },
        "Bot": {
            "atk": 10,
            "def": 5,
            "speed": 3,
            "jump": 2
        }
    }
}
```

**2. Gói tin ghi nhận lô thao tác theo nhịp (`Action`, với `Move` nhận giá trị `"None"`, `"Left"`, `"Right"`):**

```json
{
    "TypeMsg": "Action",
    "user_id": "1235",
    "match_id": "0987654321",
    "Data": [
        {
            "Frame": 1,
            "Player": {
                "Action": "Bump",
                "Move": "None"
            },
            "Bot": {
                "Action": "Bump",
                "Move": "None"
            }
        },
        {
            "Frame": 2,
            "Player": {
                "Action": "Jump",
                "Move": "Left"
            },
            "Bot": {
                "Action": "Set",
                "Move": "Right"
            }
        }
    ]
}
```

**3. Gói tin kết thúc trận đấu (`End`):**

```json
{
    "TypeMsg": "End",
    "user_id": "1235",
    "match_id": "0987654321",
    "Data": {
        "Player": {
            "score": 10
        },
        "Bot": {
            "score": 5
        }
    }
}
```

Đối chiếu hợp đồng mục tiêu trên với mã nguồn C# hiện có trong dự án (`Assets/NetworkClient.cs`, `Assets/Scripts/Network/MatchRallyLogClient.cs`, `StreamingAssets/server_log_config.json`) và tài liệu báo cáo nhánh Server (`BaoCaoDoAn.md`) cho thấy hiện trạng khớp lệch chi tiết tại Bảng 3.5.

**Bảng 3.5. Đối chiếu chi tiết hợp đồng JSON mục tiêu, triển khai C# hiện tại và báo cáo nhánh Server**

| Tiêu chí kỹ thuật | Hợp đồng mục tiêu | Triển khai C# hiện tại trong Unity | Thiết kế trong báo cáo nhánh Server (`BaoCaoDoAn.md`) | Đánh giá độ tương thích & Việc cần đồng bộ |
|---|---|---|---|---|
| **Giao thức truyền vận thực tế** | Chưa khóa cứng tầng giao vận dưới JSON | **Có 2 tệp tách rời:** `NetworkClient.cs` là bản nháp `TcpClient` cổng `9000` gửi chuỗi thử nghiệm chưa gắn vào cảnh thi đấu; `MatchRallyLogClient.cs` dùng **`UnityWebRequest` HTTP `POST`** tới `/api/match-rally-logs` nhưng đang tắt (`enabled: false`). | Tiếp nhận nhật ký qua **Raw TCP cổng `9000`** có tiền tố độ dài `4` byte big-endian (`DataInputStream.readInt`); cổng HTTP `8080` chỉ mở `GET` cho AI đọc dữ liệu. | **Đang lệch giao thức giữa C# và Server:** C# gửi HTTP `POST` không tiền tố `4` byte, trong khi Server chỉ mở tiếp nhận trên Raw TCP cổng `9000`. |
| **Cấu trúc gói JSON & Serialization** | `3` gói `TypeMsg`: `Start`, `Action`, `End` | `MatchRallyLogClient.cs` dùng `JsonUtility.ToJson` theo lược đồ từng pha bóng (`schemaVersion`, `matchId`, `rallyIndex`, `frames[]`), chưa có gói `Start`/`End` tách riêng và chỉ mới ghi thao tác phía người chơi. | Dùng thư viện `Gson` đọc đúng `3` gói `TypeMsg`: `Start`, `Action`, `End` khớp cấu trúc trường của hợp đồng mục tiêu. | Lược đồ JSON của Server **tương thích cấu trúc** với hợp đồng mục tiêu; phía C# cần viết bộ điều hợp xuất đúng `3` gói và thu thêm `CharacterIntent` của `Bot` qua bản chụp C++. |
| **Tập giá trị trường `Action`** | Chuỗi tên hành động của `Player` và `Bot` | C# ánh xạ mã số nguyên `SimActionType` (`0..14`). | Chỉ chấp nhận `5` chuỗi `{"None", "Bump", "Set", "Jump", "Spike"}` (từ chối các giá trị khác ở bước kiểm tra hợp lệ). | **Mâu thuẫn miền giá trị:** Cần thống nhất mở rộng tập hợp lệ trên Server cho toàn bộ hành động thực tế (`Serve`, `SpikeLight`, `SpikeMedium`, `SpikeStrong`, `Slide`, `PrepareAttackServe`, `LaunchAttackServe`). |
| **Gom lô khung hình (*Frame Batching*)** | Mảng `Data[]` nhiều `Frame` trong gói `Action` | Gom theo từng pha bóng (`FlushCurrentRally` khi kết thúc pha bóng, trần `maxFramesPerRally = 3600`). | Báo cáo Server giả định mỗi gói `Action` gom `10` khung (`~502` kết nối TCP riêng cho một trận `5000` khung), nhưng mảng `Data[]` hỗ trợ kích thước linh hoạt tối đa `10 MiB` và ghi lô `insertMany(ordered = false)`. | Cơ chế gom lô theo điểm kết thúc mỗi pha bóng của Game (`180–600` nhịp/pha, chỉ `10–25` gói/trận thay vì mở `502` kết nối TCP) giảm mạnh chi phí bắt tay kết nối và rất phù hợp nhịp `60 Hz`. |
| **Quản lý `user_id` & `match_id`** | Chuỗi định danh người dùng và trận đấu | Sinh `matchId` dạng `match_<timestamp>_<guid8>` tại Client khi bắt đầu trận; chưa có hệ thống tài khoản `user_id` tập trung. | Nhận chuỗi `user_id` và `match_id` khác rỗng; **nhưng trong Mục `3.1.2` báo cáo Server có một dòng mô tả mâu thuẫn rằng "Server cấp phát `match_id`"**, trái với lưu đồ và gói `Start` do Client gửi lên. | Cần xác nhận thống nhất quy tắc **Client tự sinh `match_id` dạng UUID v4** (và `user_id` ẩn danh gắn thiết bị ở bản đầu) để hỗ trợ ghi đệm ngoại tuyến không cần chờ bắt tay xin mã. |
| **Vòng đời kết nối, `ACK`, `Retry` & Chống trùng** | Tin cậy, không nhân bản khung hình khi gửi lại | `MatchRallyLogClient` gửi bất đồng bộ theo hàng đợi `Queue<string>` tối đa `32` gói trong RAM, đọc mã HTTP `2xx` làm `ACK`, **chưa có `retry` theo cấp số nhân và chưa lưu hàng đợi xuống đĩa khi mất mạng**. | Mỗi kết nối TCP gửi `1` gói và nhận `1` dòng mã phản hồi (`OK`, `DUPLICATE`, `OK_PENDING`, `ERR_SIZE`, `ERR_FORMAT`); chống trùng ở tầng MongoDB bằng chỉ mục duy nhất `match_id` và `(match_id, frame)`. | Phía Server đã có cơ chế chống trùng lũy đẳng tốt; phía Client cần bổ sung hàng đợi bền vững trên `persistentDataPath` và thử lại tối đa `3` lần. |

Bên cạnh việc kiểm toán các điểm lệch trong tài liệu nhánh Server (gồm: mâu thuẫn ai là bên sinh `match_id`; giả định mở `502` kết nối TCP riêng lẻ cho mỗi trận đấu gây tốn kém bắt tay trên mạng di động; thiếu các mã hành động `SpikeLight/Medium/Strong`, `Serve`, `Slide`, `AttackServe`; sơ đồ luồng vẽ gọi `SpoolWriter` chưa thống nhất với mô tả chỉ ghi dự phòng khi MongoDB lỗi; phản hồi `ACK` dùng dòng văn bản trong khi chiều gửi dùng tiền tố `4` byte; và các bảng kiểm thử Chương 5 của báo cáo Server còn để trống ô `[điền]`), một quyết định kiến trúc quan trọng cần chốt cho bản phát hành đầu tiên là lựa chọn giao thức truyền nhật ký giữa **Raw TCP có tiền tố độ dài 4 byte** và **HTTPS REST API**. Bảng 3.6 trình bày kết quả đối chiếu chi tiết trên sáu nhóm tiêu chí kỹ thuật.

**Bảng 3.6. So sánh giao thức Raw TCP (tiền tố độ dài 4 byte) và HTTPS REST API cho bài toán thu thập nhật ký trên thiết bị di động**

| Tiêu chí đánh giá | Raw TCP + Tiền tố độ dài `4` byte (Cổng `9000`) | HTTPS REST API (`POST` JSON qua TLS, Cổng `443`) |
|---|---|---|
| **1. Hiệu năng & Băng thông** | Chi phí tiêu đề rất nhỏ (`4` byte/gói) khi giữ kết nối dài; tuy nhiên với tần suất gửi thưa theo từng pha bóng (`10–25 s`/gói `15–45 KB`), mức tiết kiệm băng thông là không đáng kể. | Tiêu đề HTTP khoảng `200–400` byte/yêu cầu, kết hợp HTTP/1.1 *Keep-Alive* hoặc HTTP/2 tái sử dụng phiên TLS và nén `gzip` giúp dung lượng truyền thực tế nhỏ hơn cả JSON thô trên Raw TCP. |
| **2. Độ phức tạp cài đặt Client** | Phải tự quản lý luồng đọc/ghi `NetworkStream` tách khỏi luồng chính Unity, tự đóng khung `4` byte big-endian, tự xử lý đọc thiếu byte (*partial read*), phát hiện kết nối nửa mở (*half-open socket*) và cơ chế kết nối lại khi chuyển mạng. | Sử dụng trực tiếp `UnityWebRequest` tích hợp sẵn của Unity 6 chạy bất đồng bộ với `timeout`, mã trạng thái chuẩn (`200`, `400`, `503`) và quản lý vòng đời kết nối ở tầng hệ điều hành. |
| **3. Bảo mật truyền tải** | **Truyền văn bản thuần không mã hóa (*cleartext*):** Dễ bị nghe lén hoặc giả mạo gói `Start/Action/End` bơm dữ liệu rác vào tập huấn luyện AI; nếu tự bọc `SslStream` trên cổng riêng sẽ phức tạp hóa quản lý chứng chỉ. | Mã hóa đầu-cuối qua TLS `1.2/1.3`, xác thực chứng chỉ máy chủ tự động và dễ gắn kèm khóa xác thực hoặc chữ ký HMAC trên tiêu đề HTTP. |
| **4. Tương thích triển khai Android** | Cổng lạ `9000` thường bị chặn bởi tường lửa Wi-Fi trường học, ký túc xá, doanh nghiệp hoặc NAT của nhà mạng di động; socket nền dễ bị hệ điều hành Android thu hồi khi màn hình tạm khóa hoặc chuyển Wi-Fi $\leftrightarrow$ 4G. | Đi qua cổng chuẩn `443` tương thích tuyệt đối với mọi hạ tầng mạng di động, proxy và chính sách bảo mật mạng mặc định (*Network Security Config*) của Android 9+. |
| **5. Độ tin cậy & Chịu lỗi mạng** | Khi đổi giao diện mạng trên điện thoại, kết nối TCP cũ bị đứt ngầm, đòi hỏi logic phát hiện lỗi và đồng bộ lại dòng phản hồi `ACK` phức tạp. | Mỗi gói `Start`, `Action` (theo lô pha bóng) và `End` là một yêu cầu HTTP độc lập, trạng thái phi phiên (*stateless*); khi rớt mạng chỉ cần gửi lại đúng gói đó nhờ chỉ mục chống trùng `(match_id, frame)` tại Server. |
| **6. Khả năng mở rộng & Bảo trì** | Khó đặt sau bộ cân bằng tải tầng 7, khó giới hạn tốc độ theo đường dẫn và khó ghi nhật ký truy cập chuẩn hóa. | Đặt trực tiếp sau Nginx / Caddy Reverse Proxy để chấm dứt TLS (*TLS termination*), giới hạn tần suất gửi (*rate-limiting*), nén `gzip` và gom chung hạ tầng với `ApiServer` hiện có. |

**Kết luận đề xuất cho bản phát hành đầu tiên:** Đồ án đề xuất lựa chọn **HTTPS REST API (cổng `443`)** làm giao thức truyền tải chính thức giữa ứng dụng khách Unity (đặc biệt trên Android) và Server ở giai đoạn phát hành đầu tiên, giữ nguyên hoàn toàn cấu trúc ba gói JSON mục tiêu (`Start`, `Action`, `End`). Giải pháp này không đòi hỏi viết lại tầng lưu trữ của nhóm Server: nhóm Server chỉ cần bổ sung một handler `POST /api/v1/logs` ngay trên `ApiServer` (`com.sun.net.httpserver` cổng `8080` đã có sẵn trong thiết kế Server, gọi vào cùng lớp `MessageValidator -> MatchRepository / SpoolWriter`) và đặt sau Nginx Reverse Proxy cấp chứng chỉ TLS miễn phí Let's Encrypt ở cổng `443`.

Đối với luồng **Server $\rightarrow$ AI Training System** và **AI $\rightarrow$ Server $\rightarrow$ Game Client**:
- Hệ thống huấn luyện AI gọi `GET /api/v1/matches?status=ended` và `/frames` (có `X-API-Key`) để tải chỉ số hai bên cùng chuỗi thao tác `(Frame, Player, Bot)`, sau đó đưa vào trình chạy không đầu C++20 (`Headless Replay`) để tái tạo đầy đủ vector đặc trưng trạng thái cho quá trình huấn luyện mà không cần truyền bản chụp `4772 B`/nhịp từ máy người chơi. *(Lưu ý kỹ thuật: Để phép tái diễn không đầu khớp tuyệt đối 100% ở các pha bóng có biến cố ngẫu nhiên như xác suất đỡ văng `Shank` khi thể lực thấp, gói `Start` trong giai đoạn hợp nhất cần được nhóm xác nhận bổ sung hoặc cố định hạt giống ngẫu nhiên `rng_seed` của trận đấu).*
- Sau khi huấn luyện và vượt qua bài kiểm tra `Golden Test`, tệp mô hình nhị phân phẳng `.srf` kèm tệp siêu dữ liệu `manifest.json` (chứa phiên bản mô hình, phiên bản ABI đặc trưng và mã băm `SHA-256`) được xuất bản lên endpoint tĩnh HTTPS đề xuất (`GET /api/v1/models/latest`) để Unity tải ngầm, lưu vào `persistentDataPath` và nạp xuống lõi C++20 qua `C-ABI`.

### 3.4.3. Điều kiện chấp nhận và phạm vi tích hợp

Để quá trình hợp nhất ba phân hệ trong giai đoạn tiếp theo không gây hồi quy lên bản trò chơi đang vận hành ổn định, các điều kiện chấp nhận ở ranh giới tích hợp và mức độ sẵn sàng hiện tại được xác định rõ trong Bảng 3.7.

**Bảng 3.7. Đánh giá mức độ sẵn sàng tích hợp và điều kiện chấp nhận giữa ba phân hệ Game – Server – AI**

| Giao diện tích hợp | Thành phần đã sẵn sàng trong kho mã / tài liệu | Thành phần còn thiếu hoặc cần đồng bộ | Điều kiện chấp nhận khi hợp nhất |
|---|---|---|---|
| **Game C++ $\leftrightarrow$ Unity C# (`C-ABI`)** | Hợp đồng `36 B / 156 B / 4772 B` có `static_assert`, nạp nóng bản sao bóng, `UnityDecoderHarness` và bộ kiểm thử `P02`–`P05`. | Xuất thêm trường hành động tức thời của `Bot` (hoặc đọc từ `SimEntityData` của `OPPONENT_1`) nếu Client cần đóng gói thao tác cả `Player` và `Bot` vào gói `Action`. | `0` lỗi biên dịch, `0` cấp phát GC mỗi nhịp và vượt qua toàn bộ kiểm thử hợp đồng nhị phân. |
| **Game Unity $\rightarrow$ Server (`Start/Action/End`)** | Hàng đợi gửi bất đồng bộ không chặn khung hình trong `MatchRallyLogClient.cs`; tầng `MatchRepository`, chỉ mục chống trùng `(match_id, frame)` và `SpoolWriter` phía Server. | Bộ tuần tự hóa đúng lược đồ `Start/Action/End` ở C#, thống nhất danh mục `12–15` chuỗi `Action`, mở endpoint `POST` qua HTTPS và hàng đợi lưu đĩa kèm `retry` phía Client. | Tắt mạng hoặc Server dừng đột ngột không làm giật/treo trận đấu `60 Hz`; gửi lặp cùng gói `Action` không sinh bản ghi trùng trong MongoDB. |
| **Server $\rightarrow$ Headless Replay $\rightarrow$ AI Training** | REST API chỉ đọc có `X-API-Key` phía Server; kiến trúc C++20 tách rời hoàn toàn khỏi Unity cho phép biên dịch trình chạy không giao diện và lớp `DatasetLogger` trên `feat/dong`. | Đồng bộ `7` thông số vật lý mới của `HEAD` sang nhánh huấn luyện, viết trình đọc JSON `Start/Action` để tái diễn không đầu và chốt hạt giống `rng_seed` cho các nhánh xác suất `Shank`. | Cùng một trận đấu, chuỗi vị trí bóng và nhân vật tái diễn không đầu khớp với trận gốc đến từng nhịp trước khi trích xuất CSV huấn luyện. |
| **AI Model $\rightarrow$ Unity $\rightarrow$ C++ `AIInputSystem`** | Ranh giới `CharacterIntent`, bộ mặt nạ vật lý `Action Masking`, bộ suy luận rừng cây C++ thuần và `20` mẫu `GoldenTest` trên `feat/dong`. | Trình xuất tệp nhị phân phẳng `.srf` thay cho tệp `.h` `20 MB`, hàm `C-ABI` `Sim_LoadAiModelFromMemory(bytes, len)` và cơ chế quay lui an toàn về Bot quy tắc khi tệp lỗi. | `RunGoldenTest()` đạt `20/20` mẫu khớp tuyệt đối giữa Python và C++; thời gian suy luận `100` cây ở `60 Hz` nhỏ hơn `0,2 ms`/nhịp; nếu tệp `.srf` hỏng, trò chơi tự động dùng Bot quy tắc không sập ứng dụng. |

## 3.5. Kết luận chương

Chương 3 đã phân tích đầy đủ các yêu cầu chức năng, phi chức năng, đặc tả ca sử dụng và luồng điều hướng `12` cảnh của phân hệ Game, tổng hợp có kiểm toán các yêu cầu tiếp nhận và chống trùng dữ liệu của phân hệ Server, đồng thời làm rõ toàn bộ các giao diện kết nối `Game – Server – AI`. Qua đối chiếu thực chứng, chương đã chỉ ra rõ sự khác biệt giữa tham số cây `Random Forest` với khái niệm vector nhúng, phát hiện `7` thay đổi vật lý đòi hỏi huấn luyện lại mô hình trên lõi C++20 mới, nhận diện các điểm lệch giữa giao thức C# hiện tại với báo cáo nhánh Server và xác lập cơ sở kỹ thuật lựa chọn HTTPS REST API cho bản phát hành di động đầu tiên. Các kết quả phân tích này là đầu vào trực tiếp cho thiết kế kiến trúc và cài đặt chi tiết ở Chương 4.

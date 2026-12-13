# CHƯƠNG 4. THIẾT KẾ VÀ XÂY DỰNG HỆ THỐNG

Chương 4 trình bày thiết kế kiến trúc và chi tiết cài đặt của hệ thống, tập trung chuyên sâu vào các đóng góp kỹ thuật của phân hệ Game (Lõi mô phỏng C++20 ECS, các mô hình vật lý – hành động – thể lực – luật thi đấu, hệ thống tiến trình Meta `12` cảnh, cơ chế khắc phục lỗi tuần tự hóa mặt sân trên Android IL2CPP và cầu nối nhị phân `C-ABI` có nạp nóng thư viện gốc), đồng thời tổng hợp kiến trúc phân hệ Server từ tài liệu đã xác minh và trình bày thiết kế giao diện nạp mô hình AI động vào `AIInputSystem`.

## 4.1. Thiết kế và xây dựng phần Game

### 4.1.1. Kiến trúc lõi mô phỏng và tổ chức các thành phần

Lõi mô phỏng (`core-os-lib/Source/Simulation/`) được tổ chức thành một thư viện C++20 độc lập hoàn toàn khỏi Unity và Axmol khi biên dịch với cờ `SIM_BUILD_DLL`. Thay vì cấp phát từng đối tượng nhân vật hay quả bóng rời rạc trên vùng nhớ động, toàn bộ trạng thái của một trận đấu được gom vào một phân mảnh dữ liệu tập trung quản lý bởi lớp điều phối `SimulationRuntime`. Cấu trúc lớp của hệ thống lưu trữ thành phần tập thưa (`ComponentPool<T>`), kho trạng thái bền vững (`ComponentStorage`), kho chỉ số (`CharacterStatStorage`) và kho ý định ngắn hạn (`IntentStorage`) được thể hiện trên Hình 4.1.

![Hình 4.1. Biểu đồ lớp kiến trúc ECS, kho thành phần tập thưa ComponentStorage và kho ý định IntentStorage.](../docs/diagrams/BD03_KienTrucECS_ComponentStorage.png)

*Hình 4.1. Biểu đồ lớp kiến trúc ECS, kho thành phần tập thưa ComponentStorage và kho ý định IntentStorage.*

Như mô tả trên Hình 4.1, kiến trúc lưu trữ ECS của lõi mô phỏng có bốn đặc điểm thiết kế cốt lõi:
1. **Định danh thực thể cố định có hỗ trợ mở rộng đội hình (`GameConfig::Entity`):** Hệ thống dự phòng sẵn `8` khe định danh số nguyên `uint32_t` gồm `PLAYER (0)`, hai khe đồng đội mở rộng `1, 2`, đối thủ chính `OPPONENT_1 (3)` cùng hai khe đối thủ mở rộng `4, 5`, thực thể bóng `BALL (6)` và thực thể lưới `NET (7)`. Trong chế độ thi đấu `1v1` hiện hành, bốn thực thể hoạt động tích cực (`0, 3, 6, 7`) được khởi tạo hộp biên chuẩn: `PLAYER` kích thước `40 x 160 px` (`0,50 x 2,00 m`), `OPPONENT_1` kích thước `40 x 120 px`, `BALL` kích thước `28,8 x 28,8 px` (`0,36 m`) và `NET` kích thước `8 x 224 px` (`0,10 x 2,80 m`) đặt tại `(1366, 265)`.
2. **Tổ chức hồ chứa tập thưa `ComponentPool<T>`:** Mỗi loại thành phần được lưu trong một thực thể `ComponentPool<T>` riêng biệt gồm mảng chỉ mục `sparse` và hai mảng đặc liên tục `denseEntities`, `denseComponents`. Mọi thao tác truy vấn `Get(entity)` hoặc `Has(entity)` thực hiện đúng hai phép truy cập mảng theo chỉ số với chi phí $O(1)$ không cấp phát bộ nhớ động trong vòng lặp trận đấu.
3. **Phân tách ba kho dữ liệu theo vòng đời:**
   - `CharacterStatStorage`: Lưu các tham số cấu hình ít biến đổi trong suốt trận đấu (`atk`, `def`, `speed`, `jump`, hệ số quy mô quỹ đạo `trajectoryScale` tính từ `multiplierReality = 2,0 -> trajectoryMul = 1,5`).
   - `ComponentStorage`: Giữ **Trạng thái có thẩm quyền** tồn tại xuyên suốt các nhịp, bao gồm tọa độ nhân vật `positionPool`, tọa độ bóng tách riêng `ballPositionPool` (giúp các hệ thống duyệt nhân vật không phải rẽ nhánh loại trừ bóng), kích thước `sizePool`, vận tốc `velocityPool`, trạng thái nhảy hai pha `jumpStatePool`, trạng thái hành động và hồi chiêu `actionStatePool`, thể lực `staminaPool`, tham số parabol `ballTrajectoryPool` cùng các cấu trúc trạng thái cấp trận đấu (`BallState`, `ScoreState`, `TouchState`, `TeamSideState`, `SlowMotionState`).
   - `IntentStorage`: Giữ các **Ý định hành động** (`CharacterIntent`, `VelocityIntent`, cờ kích hoạt quỹ đạo mới) chỉ sống trong phạm vi một nhịp duy nhất và bị xóa sạch ngay đầu nhịp kế tiếp.
4. **Chu trình thực thi tất định `16` bước ở tần số `60 Hz`:** Mỗi lần Unity gọi qua biên `C-ABI`, hàm `SimulationRuntime::Update(dt = 1/60 s)` thực thi một chuỗi hệ thống theo thứ tự bất biến được mô hình hóa trên Hình 4.2.

![Hình 4.2. Biểu đồ hoạt động chu trình Nhịp mô phỏng 60 Hz và thứ tự thực thi 16 bước hệ thống ECS.](../docs/diagrams/BD04_ChuTrinhTick60Hz_ThuTuHeThongECS.png)

*Hình 4.2. Biểu đồ hoạt động chu trình Nhịp mô phỏng 60 Hz và thứ tự thực thi 16 bước hệ thống ECS.*

Theo Hình 4.2, trước khi đi vào các hệ thống thành phần, `SimulationRuntime` thực hiện hai chốt kiểm soát cấp trận đấu: (a) nếu đã xác định bên thắng cuộc (`ScoreState.winner != 0`) và đếm ngược nảy bóng kết thúc pha (`stateFrame == 0`), lõi đóng băng toàn bộ cập nhật vật lý để giữ nguyên tư thế cuối trận; (b) cổng **Chuyển động chậm toàn cục (`Slow-Motion Gate`)** kiểm tra bộ đếm `slowMoFramesRemaining`: khi hiệu ứng chuyển động chậm đang kích hoạt (`167 ms = 10 nhịp` ở tỷ lệ làm chậm `SLOW_MO_SPEED_DIVISOR = 10`), lõi vẫn ghi nhận sườn lên của các nút nhấn người chơi (`edge-latching`) để không bỏ sót thao tác, nhưng chỉ cho phép chạy bước mô phỏng vật lý ở `1` trên mỗi `10` nhịp (`1/10` tốc độ thế giới) và tự động hủy chuyển động chậm ngay tức khắc (`TriggerSlowMotion(0)`) khi bóng chạm sàn.

Khi nhịp vật lý được phép thực thi, `16` bước chạy tuần tự không rẽ nhánh ngẫu nhiên thứ tự: xóa `IntentStorage` $\rightarrow$ thu nhận ý định người chơi (`PlayerInputSystem`) và đối thủ (`AIInputSystem`) $\rightarrow$ giải quyết giao bóng tấn công hai giai đoạn $\rightarrow$ kiểm tra khóa hồi chiêu và mở khóa hành động (`CharacterActionSystem`) $\rightarrow$ cập nhật máy trạng thái nhảy hai pha (`JumpStartSystem`) $\rightarrow$ xét tương tác người–bóng và hỗ trợ canh tầm đập (`WorldImpactIntentSystem`) $\rightarrow$ tích hợp vị trí thực thể và bóng (`ApplyIntentToComponent` — điểm ghi tọa độ duy nhất) $\rightarrow$ cập nhật bước tiến parabol và nảy sàn hai giai đoạn (`TrajectoryUpdate`) $\rightarrow$ xét va chạm lưới AABB quét ngang (`UpdateTrajectoryByCollision`) $\rightarrow$ xét luật chạm sàn, lỗi quá `3` chạm và tính điểm (`GameRuleEvaluationSystem`) $\rightarrow$ đồng bộ mã hoạt ảnh trình diễn (`SimAnimId`) và kết xuất Bản chụp trạng thái `4772 B`.

### 4.1.2. Thiết kế xử lý hành động, vật lý và luật thi đấu

Toàn bộ cơ học điều khiển cầu thủ, tương tác thể lực, quỹ đạo bóng và máy trạng thái pha bóng được thiết kế bằng các mô hình toán học tường minh cấu hình tập trung tại `SystemConf.h`. Bảng 4.1 tổng hợp các nhóm tham số động học và cơ chế hành động đang vận hành trên nhánh chính.

**Bảng 4.1. Tham số động học nhảy hai pha, hồi chiêu động, thể lực và kỹ năng cứu bóng trong lõi mô phỏng C++20**

| Cơ chế mô phỏng | Công thức / Quy tắc xử lý trong lõi C++20 | Giá trị cấu hình chuẩn (`SystemConf.h`) |
|---|---|---|
| **Độ cao nhảy theo `JUMP`** | Nội suy tuyến tính từ chỉ số `jump` sang độ cao cực đại $\Delta y_{\max}$ (`80 px = 1,00 m`), nhân hệ số suy giảm khi cạn thể lực. | `jump = 100 -> 2,50 m (200 px)`; `jump = 200 -> 4,00 m (320 px)`. |
| **Thời gian bay lên & Hồi chiêu nhảy** | Tỷ lệ thuận với chỉ số `jump`: $T_{\text{up}} = T_{\text{base}} \cdot (\text{jump} / 170)$. Pha đi lên chia `2` đoạn tuyến tính từng khúc + giai đoạn treo ở đỉnh (`Apex Hang`) trước khi rơi xuống. | `BASE_JUMP_STAT = 170 -> T_up = 0,45 s (27 nhịp)`; `70%` thời gian đầu đạt `80%` độ cao; treo đỉnh `0,10 s (6 nhịp)`. |
| **Ngưỡng mở khóa đập bóng trên không** | Các hành động `SpikeLight`, `SpikeMedium`, `SpikeStrong` và phát bóng nhảy chỉ được chấp nhận khi nhân vật đang ở trên không và đạt tối thiểu `80%` độ cao nhảy cực đại; ngay khi chạm bóng hợp lệ, pha bay lên bị ngắt (`CancelJumpAscentOnStrike`). | `MIN_SPIKE_HEIGHT_RATIO = 0,80` (`80%`). |
| **Hồi chiêu hành động (`Cooldown`)** | `Serve = 0 ms`; `Bump = 300 ms` (**chỉ kích hoạt khi thực sự tiếp xúc bóng**, tránh phạt hồi chiêu khi nhấn trượt ở xa bóng); các hành động nhảy/đập gắn với chu kỳ tiếp đất. | `Serve: 0 ms`, `Bump: 300 ms` (chỉ khi chạm bóng). |
| **Giao bóng tấn công 2 giai đoạn** | Tại `stateFrame = 0`, nhấn giữ `Bump` chuyển sang `PrepareAttackServe (13)` quét tham số tung bóng theo chu kỳ `60` bước; thả nút `Bump` kích hoạt `LaunchAttackServe (14)` tung bóng sống (`stateFrame = -1`, `touchCount = 0`, gán `lastTouch` về người giao bóng), cho phép bật nhảy vượt vạch `9 m` (`x = 650 px`) trên không để đập bóng. | `baseA = -13,00 -> maxA = -9,50` (nhân `0,001`); đỉnh tung `c: 425 -> 595 px`; `tossV0 = 56,0`; `totalStep = 60`. |
| **Thể lực (`Stamina`) & Đỡ văng (`Shank`)** | `MaxStamina = max(50, DEF)` (khi `DEF > 1`). Đỡ cú đập đối phương làm tiêu hao $\Delta S = (\lvert V_{\text{km/h}}\rvert / 120) \times 20$. Khi tỷ lệ thể lực xuống thấp, tốc độ chạy giảm tối đa còn `0,65x`, độ cao nhảy còn `0,75x`; dưới ngưỡng `65%` thể lực xuất hiện xác suất tuyến tính đỡ văng bóng (`Shank`). | Sàn tốc độ `0,65x`; sàn nhảy `0,75x`; ngưỡng rủi ro `Shank < 65%` (`SHANK_SPEED = 14,0 px/nhịp`). |
| **Bay người cứu bóng (`Slide`)** | Tổng thời lượng `750 ms` (`45` nhịp) chia `2` pha cứng: `60%` đầu (`27` nhịp) lao ngang với tốc độ `1,65x` kèm xoay ngang hộp biên AABB sát sàn, `40%` sau (`18` nhịp) khóa đứng dậy; tiêu tốn `0` thể lực và miễn nhiễm `100%` lỗi đỡ văng `Shank`. | `750 ms` (`60%` lướt `1,65x` + `40%` hồi tư thế), `0` Stamina, `0%` Shank. |

Quy trình phối hợp giữa thu nhận đầu vào, kiểm tra điều kiện mở khóa hành động, tiêu hao thể lực, cập nhật nhảy hai pha và kẹp biên di chuyển (bao gồm luật nhảy phát bóng qua vạch `9 m`: cho phép bay qua `x = 650 px` khi đang ở trên không với `touchCount == 0`, nhưng kẹp trả về sau vạch `650 px` nếu tiếp đất mà chưa chạm bóng) được biểu diễn chi tiết trên Hình 4.3.

![Hình 4.3. Biểu đồ hoạt động xử lý đầu vào, hành động, thể lực và di chuyển nhân vật.](../docs/diagrams/BD06_XuLyInput_HanhDong_DiChuyen_NhanVat.png)

*Hình 4.3. Biểu đồ hoạt động xử lý đầu vào, hành động, thể lực và di chuyển nhân vật.*

Ở nhánh xử lý vật lý quả bóng, lõi mô phỏng giải quyết ba bài toán kỹ thuật thường gây lỗi cảm giác chơi trong các trò chơi bóng chuyền 2D (gồm: kẹt bóng ở góc trên của lưới, xuyên lưới ở cú đập tốc độ cao và bóng dừng đột ngột thiếu tự nhiên khi chạm sàn). Toàn bộ luồng tính toán quỹ đạo parabol, va chạm lưới quét ngang, nảy sàn hai giai đoạn và đánh giá luật ghi điểm được thể hiện trên Hình 4.4.

![Hình 4.4. Biểu đồ hoạt động tính toán quỹ đạo bóng parabol, xét va chạm lưới quét ngang, nảy sàn hai giai đoạn và chấm điểm.](../docs/diagrams/BD07_QuyDaoBong_VaChamLuoi_NaySan_TinhDiem.png)

*Hình 4.4. Biểu đồ hoạt động tính toán quỹ đạo bóng parabol, xét va chạm lưới quét ngang, nảy sàn hai giai đoạn và chấm điểm.*

Như trình bày trên Hình 4.4, bốn cơ chế vật lý bóng được cài đặt chặt chẽ như sau:
1. **Khởi tạo quỹ đạo an toàn chống `NaN` và kích hoạt chuyển động chậm:** Khi hộp biên nhân vật giao cắt hộp biên bóng trong cửa sổ hành động hợp lệ (`DetectPlayerBall`), hệ thống kiểm tra điều kiện đỡ văng `Shank` do cạn thể lực trước khi tra bảng mẫu quỹ đạo theo hành động (`Serve`, `Bump`, `Set`, `SpikeLight`, `SpikeMedium`, `SpikeStrong`). Trong `TrajectoryUpdate`, hệ số hạ đỉnh `decreaseC` luôn được áp dụng **trước** bước kẹp điều kiện $c \ge y_{\text{ball}}$ rồi mới tính $b$ theo công thức (2.2), loại bỏ triệt để nguy cơ biểu thức dưới căn âm; vận tốc dịch ngang mỗi nhịp được đặt bằng `traj->speed = finalV0 * 0,04f`. Riêng cú đập trên không hợp lệ khi bóng đang sống (`stateFrame == -1`) kích hoạt hiệu ứng chuyển động chậm toàn cục `1/10` trong `10` nhịp (`167 ms`) và ghi lại độ cao điểm chạm `spikeContactHeight` để hiển thị thông số kỹ thuật lên HUD.
2. **Bắt tay va chạm lưới quét ngang chống kẹt góc trên (*Swept Net Upper-Corner Handshake*):** Thực thể lưới kết hợp đường kính bóng tạo thành dải hoành độ va chạm $[1337,2;\; 1374,0]\text{ px}$. Khi bóng bay nhanh cắt qua dải này trong một bước dịch chuyển $[x_{\text{enter}}, x_{\text{exit}}]$, hàm `ApplyBallTrajectory` kiểm tra độ cao đường bóng tại vùng lưới; nếu thấp hơn đỉnh lưới, vị trí bóng được kẹp lùi vào sát bên trong biên hộp lưới một lượng $\pm 0,05\text{ px}$ (`[1337,25..1373,95]`). Nhờ bước bắt tay này, hệ thống kế tiếp `UpdateTrajectoryByCollision` luôn nhận `CheckAABB == true`: hàm `AABBHelper::GetCollisionFace` so sánh độ chồng lấp đỉnh và mặt bên (`overlapTop <= overlapSide` chọn phản xạ mặt đỉnh `Top` bật nảy lên, ngược lại chọn phản xạ mặt bên `Side` dội ngược chiều ngang kèm suy giảm vận tốc), triệt tiêu hoàn toàn hiện tượng xuyên lưới hoặc kẹt chết tại mép trên của lưới.
3. **Nảy sàn parabol hai giai đoạn sau khi chạm đất (*2-Stage Parabolic Ground Bounce*):** Ngay khi bóng chạm mặt sàn `MIN_Y = 265,0 px` (hoặc vi phạm quá `3` chạm), điểm số được chốt ngay và `stateFrame` chuyển từ `-1` sang bộ đếm lùi sau pha bóng (`50` nhịp về `1`) thay vì xóa bóng tức thì. Trong thời gian này, bóng tiếp tục nảy tự nhiên theo hai giai đoạn dựa trên ngưỡng vận tốc $k = 57,6$: ở **Giai đoạn 1** ($\lvert\text{speed}\rvert > k$), cú đập cực mạnh được nâng đỉnh nảy $c$ theo hệ số `BOUNCE_C_MULTIPLIER` trước khi giảm tốc; sang **Giai đoạn 2** ($\lvert\text{speed}\rvert \le k$), cả độ cao đỉnh $c$ lẫn tốc độ ngang suy giảm theo tỷ lệ `BOUNCE_SPEED_DECAY = 0,55` cho đến khi lăn sát sàn và về trạng thái cầm bóng chờ phát `stateFrame = 0` không độ trễ thừa.

Sự phối hợp giữa các trạng thái của Pha bóng (`Reset`, `PrepareAttackServe`, `TossAlive`, `RallyAlive`, `SlowMotion`, `PostPointBounce`) và trạng thái kết thúc trận đấu (`VictoryFrozen`) được tổng hợp thành biểu đồ trạng thái trên Hình 4.5.

![Hình 4.5. Biểu đồ trạng thái vòng đời trận đấu và pha bóng trong lõi mô phỏng.](../docs/diagrams/BD08_MayTrangThai_TranDau_PhaBong_NhanVat.png)

*Hình 4.5. Biểu đồ trạng thái vòng đời trận đấu và pha bóng trong lõi mô phỏng.*

### 4.1.3. Thiết kế nhân vật, đội hình và tiến trình người chơi

Hệ thống tiến trình người chơi ngoài trận đấu (*Meta Progression*) được thiết kế hoàn toàn hướng dữ liệu (*data-driven*) xoay quanh kho dữ liệu chuẩn `StreamingAssets/base_data.json` (phiên bản lược đồ `schemaVersion = 2`) và dịch vụ quản lý phiên `SpikeMetaSession.cs`. Bảng 4.2 tóm tắt quy mô dữ liệu cấu hình nhân vật, kinh tế nâng cấp và hệ thống màn chơi đã được cài đặt trong dự án.

**Bảng 4.2. Cấu hình bậc hiếm cầu thủ, ngân sách điểm nâng cấp và hệ thống màn chơi trong `base_data.json`**

| Thành phần tiến trình | Cấu trúc và quy tắc thiết kế trong mã nguồn | Quy mô dữ liệu đã triển khai |
|---|---|---|
| **Hồ sơ cầu thủ & Bậc hiếm** | Mỗi cầu thủ định nghĩa vị trí (`WS`, `MB`, `Se`), bậc hiếm, `4` chỉ số khởi điểm (`atk`, `def`, `speed`, `jump`), trần từng chỉ số (`statCaps`) và tổng ngân sách điểm nâng cấp tối đa (`statPoolMax`). | `18` mẫu vận động viên trải trên `13` bậc hiếm (`D-`, `D`, `D+`, `C-`, `C`, `C+`, `B-`, `B`, `B+`, `A-`, `A`, `A+`, `S`). |
| **Nâng cấp chỉ số (`PlayerUpgrade`)** | Mỗi bước tăng chỉ số kiểm tra đồng thời `2` trần: chưa vượt `statCaps` của chỉ số đó (đã cộng phần thưởng nâng bậc) và tổng điểm đã nâng chưa vượt `statPoolMax`; trừ chi phí Vàng và Điểm kinh nghiệm nâng cấp tăng dần theo bậc. | Áp dụng thống nhất trên cả `4` chỉ số `ATK`, `DEF`, `SPEED`, `JUMP`; cập nhật chỉ số tổng hợp `OVR` theo thời gian thực. |
| **Nâng bậc giới hạn & Ghép đá (`InventoryVault`)** | Tiêu thụ Đá nâng bậc cùng hạng hiếm của cầu thủ để mở khóa `5` mốc nâng bậc giới hạn `+1..+5`, nới trần chỉ số và cộng điểm thưởng; kho vật phẩm cho phép ghép `3` viên đá bậc thấp thành `1` viên đá bậc liền trên (`3 -> 1`). | `5` cấp nâng bậc (`+1..+5`), `13` hạng đá nâng bậc tương ứng `13` bậc hiếm. |
| **Tuyển mộ (`ShopScouting`)** | Quay đơn `1x` (`50` Kim cương) hoặc quay gói `10x` (`450` Kim cương, tiết kiệm `10%`) rút ngẫu nhiên có trọng số theo bảng tỷ lệ bậc hiếm; hỗ trợ bán cầu thủ không dùng trong kho đội hình để thu hồi tài nguyên (luôn khóa bảo vệ cầu thủ cuối cùng đang ra sân). | Gói `1x = 50` Kim cương, gói `10x = 450` Kim cương. |
| **Chiến dịch PvE & Hướng dẫn tương tác** | Màn `1..3` gắn trực tiếp với `3` cảnh `TutorialStage1..3` do `SpikeInteractiveTutorialDirector` dẫn dắt và **luôn tự động ghi nhận `3` sao** khi hoàn thành; màn `4..11` nạp cảnh `GameplayStage` với chỉ số đối thủ máy và phần thưởng Vàng/EXP/Kim cương tăng dần, chấm `1..3` sao theo hiệu số điểm thắng (`targetScore = 11`). | `11` màn PvE (`3` màn hướng dẫn tương tác + `8` màn chiến dịch). |
| **Đấu trường đặt cược (`PvPArena`)** | Cung cấp `6` đối thủ AI theo bậc giải đấu với mức đặt cược từ `3` đến `10` Kim cương; khi thắng người chơi nhận gấp đôi quỹ cược (`2x pot`) kèm Vàng thưởng. | `6` hạng đối thủ đặt cược (`3..10` Kim cương). |

### 4.1.4. Thiết kế giao diện, điều khiển và hiệu ứng phản hồi

Tầng trình diễn trên Unity 6 được xây dựng theo ngôn ngữ thị giác thể thao tương phản cao (*Night Ticket Sport UI*) và tuân thủ nghiêm ngặt nguyên tắc tách biệt hiển thị khỏi mô phỏng: không một lớp giao diện hay hiệu ứng nào được phép tự suy diễn trạng thái vật lý bằng cách đọc biến thô `posY` để đoán lúc chạm đất hay tự tính thời gian hồi chiêu riêng, mà tất cả đều tiêu thụ dữ liệu đã được lõi C++20 xuất sẵn trong `SimulationDataTable`. Các thành phần trình diễn và điều khiển trọng tâm gồm:

1. **Điều khiển cảm ứng ngữ cảnh và Bộ chọn lực đập kéo–thả (`SpikeInputAdapter.cs`, `P02ActionButtonBootstrap.cs`):**
   - Nút `Bump` hoạt động ở chế độ giữ–thả hai sườn: khi bóng đang ở trạng thái chờ giao (`stateFrame = 0`), nhấn giữ nút `Bump` gửi lệnh nạp quỹ đạo giao bóng tấn công và thả tay ra mới kích hoạt lệnh tung bóng kèm hoạt ảnh `TossBall`; đồng thời khi đang cầm bóng (`stateFrame == 0`), hệ thống khóa các nút đập bóng `Spike*` để ngăn phát hoạt ảnh đập bóng sai ngữ cảnh trên mặt đất.
   - Nút hành động chính tự động chuyển đổi ngữ cảnh giữa mặt đất và trên không, kết hợp cơ chế **nhấn giữ `>= 0,22 s` và kéo chọn chế độ đập (`DedicatedSpike` Mode Switcher)**: người chơi có thể vuốt chọn giữa `SpikeLight` (bỏ nhỏ), `SpikeMedium` (đập tiêu chuẩn) và `SpikeStrong` (đập uy lực) mà không vô tình kích hoạt cú đánh khi nhả ngón tay đổi chế độ, hoặc chạm trực tiếp các nút hành động phụ.
   - Bảng `Pause -> Custom UI` thực hiện **Tạm dừng hai tầng** (`Time.timeScale = 0f` và đóng băng `Animator.speed = 0f`, kéo dài tuổi thọ vệt đuôi bóng lên `3600 s` để không biến mất khi đang tạm dừng) và cho phép người chơi kéo đặt vị trí nút cùng thanh trượt phóng đại cụm di chuyển từ `55%` đến `260%`.
2. **Bản địa hóa song ngữ Việt – Anh và Thẻ hướng dẫn trên cảnh (`SpikeLocalization.cs`, `SpikeInteractiveTutorialDirector.cs`):** Toàn bộ chuỗi văn bản giao diện và thẻ chỉ dẫn màn hướng dẫn được quản lý qua bảng khóa ngôn ngữ `VI` / `EN` điều khiển từ `SpikeSettingsService`. Trong `3` cảnh `TutorialStage1..3`, các khung văn bản hướng dẫn và nhân vật minh họa nét viền sáng (*outline silhouette* giúp nổi bật rõ tư thế động tác trên nền sân) được đặt thành các đối tượng trực tiếp trên `Hierarchy` của cảnh với cỡ chữ phóng lớn phù hợp cho màn hình điện thoại thay vì khởi tạo ẩn bằng mã lệnh, giúp việc căn chỉnh bố cục trực quan trong Editor thuận tiện và chính xác.
3. **Hệ thống máy quay ảo kép Cinemachine và Thu phóng theo ngữ cảnh hành động (`CameraFollow.cs`):** Sử dụng gói chính thức `com.unity.cinemachine@3.1.6` điều phối hai máy quay ảo `CM_CourtVCam` (khung nhìn toàn sân mở rộng giúp tỷ lệ nhân vật cân đối với mặt sân `2.5D`) và `CM_BallZoomVCam` (thu phóng cận cảnh trong `0,40 s` khi có cú đập kích hoạt chuyển động chậm và ngắt ngay khi bóng chạm đất `stateFrame > 0`). Ngoài ra, máy quay duy trì thu phóng chuẩn bị `2` mức theo `Ball.lastAct` (`0,80x` khi đang dàn xếp `Reset / LaunchAttackServe / Bump / Set` và mở rộng `1,00x` ngay khi `Serve / Spike*`), kèm bộ làm mượt lia máy đường cong chữ S (`0,16 s` giữ khung người đập + `0,32 s` lia theo bóng) và hiệu ứng rung màn hình `1` nhịp ngắn (*screen punch*) đúng khoảnh khắc đập trúng bóng.
4. **Hoạt ảnh dòng thời gian độc lập khi chuyển động chậm, Hiệu ứng bóng và Âm thanh đa kênh (`SimulationEntityReader.cs`, `BallFeedbackPresenter.cs`):**
   - Để khắc phục hiện tượng hoạt ảnh nhân vật bị giật cục (chỉ chạy vài khung ảnh mỗi giây) khi thế giới vật lý giảm tốc xuống `1/10` trong pha chuyển động chậm, bộ điều khiển `Animator` phía Unity được tách sang một tỷ lệ dòng thời gian hiển thị riêng mượt hơn thế giới vật lý, đồng thời co giãn tốc độ phát theo `cooldownDurationMs` để chạy trọn vẹn chuỗi khung ảnh động tác và tự xóa sạch trạng thái hoạt ảnh cũ khi chuyển cảnh (triệt tiêu lỗi lưu dư ảnh trên thân nhân vật khi sang màn mới).
   - `BallFeedbackPresenter` hiển thị vệt đuôi dải lụa quy đổi đúng đơn vị mô phỏng (`trailBaseWidth = 6,40 px`), đường dự báo quỹ đạo giao bóng tấn công `48` chấm trắng viền đen lấy mẫu đều theo độ dài cung `129` điểm (đồng bộ trực tiếp với con trỏ RAM C++ `Sim_GetAttackServeConfigPtr()`), hiệu ứng khói bụi bốc lên tại điểm đập và mặt sàn kết hợp `3` đợt sóng xung kích lan tỏa, biến dạng nén–giãn quả bóng (*squash-and-stretch*), bảng thông số tốc độ đập `km/h` + độ cao chạm bóng `m` đặt ngang nhau, và bộ trộn âm thanh `8` kênh đa âm không ngắt tiếng (`8-channel polyphonic SFX`).

### 4.1.5. Thiết kế lưu trữ dữ liệu và kết nối C++ - Unity

Phân hệ Game giải quyết hai bài toán kỹ thuật quan trọng ở tầng hạ tầng dữ liệu và liên kết nhị phân: (1) an toàn tuần tự hóa dữ liệu trên thiết bị di động Android IL2CPP và (2) giao tiếp biên ngôn ngữ không cấp phát bộ nhớ thu gom rác (`0 B` GC).

**Thứ nhất, lưu trữ cục bộ nguyên tử và cấu hình vạch sân nạp lúc chạy (*Runtime Court Configuration*):**
- Hồ sơ tiến trình người chơi được tuần tự hóa sang JSON tại `Application.persistentDataPath/meta_save_v2.json` theo quy trình ba bước chống hỏng tệp: ghi toàn bộ nội dung mới ra tệp tạm `.tmp` $\rightarrow$ đổi tên bản lưu hợp lệ hiện tại sang `.bak` $\rightarrow$ đổi tên `.tmp` thành tệp chính.
- Đặc biệt, trong quá trình kiểm thử bản đóng gói Android `arm64-v8a` IL2CPP thực tế, dự án đã phát hiện và xử lý triệt để một lỗi nghiêm trọng của trình nạp cảnh nhị phân Unity (`Deserialization Failure Data / level9 is corrupted / SIGTRAP trên luồng Loading.Preload` khi chuyển vào các cảnh hướng dẫn). Phân tích pháp y nhị phân các tệp `level8..level11` bên trong gói APK cho thấy các trường cấu trúc tuần tự hóa trên thành phần dựng lưới hình thang mặt sân `2.5D` (`CourtTrapezoidMesh`) bị cắt cụt khung dữ liệu khi nướng trực tiếp vào tệp `.unity`. Để bảo toàn tuyệt đối diện mạo mặt sân và các tọa độ vạch sân đã căn chỉnh thủ công trên cả `4` cảnh (`GameplayStage`, `TutorialStage1..3`) mà loại bỏ hoàn toàn rủi ro hỏng dữ liệu cảnh nhị phân, toàn bộ thông số đỉnh hình thang, biến đổi cục bộ, màu sắc, thứ tự lớp vẽ và tham chiếu vật liệu của từng cảnh đã được trích xuất thành các tệp cấu hình JSON đóng gói sẵn trong ứng dụng, đồng thời gỡ bỏ các thuộc tính `[SerializeField]` gây lỗi trên `CourtTrapezoidMesh.cs` để tái tạo và nạp cấu hình tất định, lũy đẳng ngay lúc khởi chạy cảnh.

**Thứ hai, Hợp đồng giao diện nhị phân C (`C-ABI`) kích thước khóa cứng `36 B / 156 B / 4772 B`:**
Toàn bộ giao tiếp giữa Unity C# và thư viện gốc `SpikeCrossCore` đi qua một điểm nhập duy nhất mỗi nhịp là `Get_data(const Input* input, NativeSimData* outData)` (cùng các hàm quản trị vòng đời `Sim_Init`, `Sim_Shutdown`, `Sim_Reset`, `Sim_SetPlayerStats`, `Sim_SetBotStats`, `Sim_SetTargetScore`, `Sim_GetAttackServeConfigPtr`). Mọi cấu trúc trao đổi đều dùng `#pragma pack(push, 4)` ở C++ (`SimulationApi.h`) kèm kiểm tra `static_assert` lúc biên dịch, khớp đến từng byte với `[StructLayout(LayoutKind.Sequential, Pack = 4)]` ở C# (`SpikeNativeBridge.cs`). Bố cục bộ nhớ chi tiết được tổng hợp trong Bảng 4.3.

**Bảng 4.3. Bố cục bộ nhớ nhị phân của hợp đồng `C-ABI` (`#pragma pack(4)`) giữa lõi C++20 và Unity C#**

| Cấu trúc `C-ABI` | Tổng kích thước | Dải Offset (Byte) | Trường dữ liệu và ý nghĩa kỹ thuật |
|---|---|---|---|
| **`Input`** (Unity $\rightarrow$ C++) | **`36 B`** | `+0 .. +15` (`16 B`) | `moveX`, `moveY` (`float`), cờ nút di chuyển và hướng điều khiển ngang của người chơi. |
| | | `+16 .. +35` (`20 B`) | Mã hành động yêu cầu `action` (`int32`), trạng thái giữ phím `bumpHeld`, cờ sườn nhấn và trường dự phòng căn chỉnh `4` byte. |
| **`SimEntityData`** (Mỗi thực thể trong mảng `entities[30]`) | **`156 B`** | `+0 .. +31` (`32 B`) | Định danh `id`, cờ kích hoạt `isActive`, tọa độ `(posX, posY)`, kích thước hộp biên `(width, height)`, vận tốc `(velX, velY)`. |
| | | `+32 .. +99` (`68 B`) | Cờ chạm đất `isGrounded`, pha nhảy, độ cao nhảy tương đối, phe sân `teamSide` và các trường động học thực thể. |
| | | `+100 .. +123` (`24 B`) | Trên thực thể `BALL`: `+100` lưu hành động chạm bóng gần nhất `lastAct`, `+108` lưu cờ thu phóng máy quay `shouldZoomInCamera`. |
| | | `+124 .. +143` (`20 B` `union`) | Vùng `union` đa hình theo loại thực thể:<br>- Với `BALL`: `SimBallTrajectoryData` (`a, b, c, speed, landingX`).<br>- Với Nhân vật: `SimCharacterPresentationData` gồm `+124 animId`, `+128 cooldownAction`, `+132 cooldownRemainMs`, `+136 cooldownDurationMs`, **`+140 staminaPercent` (`float`)**. |
| | | `+144 .. +155` (`12 B`) | Vùng đệm mở rộng bảo toàn kích thước bản ghi `156 B`. |
| **`NativeSimData`** (C++ $\rightarrow$ Unity Snapshot) | **`4772 B`** | `+0 .. +675` (`676 B`) | Phần đầu cấp trận đấu: điểm hai đội `(scorePlayer, scoreBot)`, `matchWinner`, `stateFrame`, `touchCount`, `lastTouch`, `servingTeam`, **`+673 slowMoFramesRemaining`**, **`+674 spikeContactHeight`** và thông số toàn cục. |
| | | `+676 .. +4731` (`4056 B` / `30 x 156 B` + đuôi) | Mảng cố định `SimEntityData entities[30]` cùng thông tin kiểm chứng hợp đồng, tổng khóa cứng đúng **`4772 B`**. |

Trình tự gọi qua biên ngôn ngữ, hoán đổi bộ đệm kép và phân phối trạng thái tới các bộ tiêu thụ hiển thị phía Unity theo thứ tự `[DefaultExecutionOrder]` xác định được mô hình hóa trên Hình 4.6.

![Hình 4.6. Biểu đồ tuần tự giao tiếp qua Hợp đồng giao diện nhị phân C (C-ABI) và cập nhật Tầng trình diễn Unity 6.](../docs/diagrams/BD05_GiaoTiepABI_Unity_Cpp_VaTrinhDien.png)

*Hình 4.6. Biểu đồ tuần tự giao tiếp qua Hợp đồng giao diện nhị phân C (C-ABI) và cập nhật Tầng trình diễn Unity 6.*

Như minh họa trên Hình 4.6, ở thứ tự thực thi `[-100]`, `SpikeSimulationManager` thu thập cấu trúc `Input` (`36 B`) từ `SpikeInputAdapter`, gọi `SpikeNativeBridge.Get_data` để nhận `NativeSimData` (`4772 B`) viết trực tiếp vào bộ đệm ghi của `SimulationDataTable`, sau đó thực hiện hoán đổi con trỏ đọc/ghi (*double-buffer swap*). Tiếp theo trong cùng khung hình, các bộ tiêu thụ độc lập lần lượt chỉ đọc từ bộ đệm công bố: `SimulationEntityReader [-50]` (lớp duy nhất được phép ghi `Transform` nhân vật và bóng, áp dụng neo chân *foot-anchor* theo chiều cao hộp biên và điều khiển `Animator`), `BallFeedbackPresenter [+10]` (vệt bóng, `48` chấm dự báo giao bóng, khói va chạm, sóng xung kích, âm thanh `8` kênh), `CameraFollow [+20]` (điều phối `Cinemachine` kép) và `SpikeGameplayHudPresenter` / `P02ActionButtonBootstrap` (tỷ số, thanh thể lực, vòng đếm hồi chiêu, bảng `[INPUT_TRACE]`). Bên cạnh đó, trên Windows Editor, `SpikeNativeBridge` giám sát dấu thời gian và kích thước tệp `Assets/Plugins/x86_64/SpikeCrossCore.dll`; ngay khi phát hiện bản biên dịch C++ mới, cầu nối tự giải phóng handle cũ (`FreeLibrary`), sao chép tệp sang `Temp/SpikeNativeHotReload/SpikeCrossCore_hot_<ticks>_<seq>.dll` và nạp lại bảng con trỏ hàm (`LoadLibrary` / `GetProcAddress`) mà không cần đóng mở lại Unity Editor.

### 4.1.6. Kết quả xây dựng và đóng gói trò chơi

Hệ thống biên dịch đa nền tảng được cấu hình thống nhất từ cùng một cơ sở mã nguồn C++20 (`CMakeLists.txt` mục tiêu thư viện đối tượng `SpikeSimObjects`) và dự án Unity 6:
- **Trên nền tảng Windows (`x86_64`):** Chuỗi công cụ MSVC Visual Studio 2022 biên dịch `SpikeCrossCore.dll` đặt tại `Assets/Plugins/x86_64/`, phục vụ trực tiếp cả Unity Editor, bản đóng gói thực thi độc lập Windows `x86_64` (IL2CPP) và trình kiểm chứng giải mã độc lập `.NET` `UnityDecoderHarness`.
- **Trên nền tảng di động Android (`arm64-v8a`):** Chuỗi biên dịch chéo Android NDK (`clang++` chuẩn C++20) sinh thư viện chia sẻ `libSpikeCrossCore.so` đặt tại `Assets/Plugins/Android/libs/arm64-v8a/`, kết hợp trình biên dịch Unity **IL2CPP** đóng gói tệp cài đặt `.apk` hoàn chỉnh chứa đầy đủ `12` cảnh đã kích hoạt trong `EditorBuildSettings.asset`. Danh mục `12` cảnh và vai trò trong bản đóng gói sản phẩm được tổng hợp tại Bảng 4.4.

**Bảng 4.4. Danh mục 12 cảnh Unity 6 và thành phần đóng gói đa nền tảng Windows `x86_64` / Android `arm64-v8a`**

| Chỉ số Build | Tên cảnh (`.unity`) | Nhóm phân khu | Chức năng trong bản đóng gói sản phẩm |
|---|---|---|---|
| `0` | `MainMenu` | Sảnh & Điều hướng | Cảnh khởi động mặc định, nạp `SpikeMetaSession`, hiển thị cầu thủ đại diện, tiền tệ và hộp thoại cài đặt ngôn ngữ (`VI`/`EN`) / âm thanh. |
| `1` | `PvECampaign` | Tiến trình Meta | Bản đồ chọn `11` màn chiến dịch (`3` màn hướng dẫn tương tác + `8` màn đấu trùm), hiển thị tổng sao tích lũy và phần thưởng. |
| `2` | `PvPArena` | Tiến trình Meta | Sảnh chọn `6` đối thủ đặt cược Kim cương (`3..10` Kim cương) kèm hiển thị quỹ thưởng gấp đôi. |
| `3` | `ShopScouting` | Kinh tế & Gacha | Màn hình tuyển mộ vận động viên `1x` (`50` Kim cương) và `10x` (`450` Kim cương) theo `13` bậc hiếm. |
| `4` | `PlayerManagement` | Quản lý đội hình | Danh sách cầu thủ sở hữu, xem hồ sơ chỉ số, chọn cầu thủ ra sân chính thức và bán cầu thủ trùng. |
| `5` | `PlayerUpgrade` | Nâng cấp nhân vật | Phân bổ Vàng/EXP nâng `4` chỉ số trong trần `statPoolMax` và dùng đá cùng bậc nâng bậc giới hạn `+1..+5`. |
| `6` | `InventoryVault` | Kho vật phẩm | Tra cứu số lượng `13` bậc đá nâng bậc và thực hiện ghép đá `3 -> 1` lên bậc cao hơn. |
| `7` | `New Scene` | Đấu tự do & Kiểm thử | Sân thi đấu tiêu chuẩn (`SCORE_TO_WIN = 15`) và là cảnh neo cho các bộ kiểm thử chấp nhận tự động `P02`–`P05`. |
| `8` | `GameplayStage` | Thi đấu chính thức | Cảnh thi đấu dùng chung cho các màn PvE `4..11` và đấu trường `PvPArena` (nạp cấu hình mặt sân JSON lúc chạy và hình nền theo màn). |
| `9` | `TutorialStage1` | Hướng dẫn tương tác | Màn `1` PvE: hướng dẫn từng bước di chuyển ngang, đỡ bóng (`Bump`) và chuyền dựng bóng (`Set`), tự động cấp `3` sao. |
| `10` | `TutorialStage2` | Hướng dẫn tương tác | Màn `2` PvE: hướng dẫn bật nhảy hai pha và canh thời điểm đập bóng trên không tại vùng điểm ngọt `>= 80%`, tự động cấp `3` sao. |
| `11` | `TutorialStage3` | Hướng dẫn tương tác | Màn `3` PvE: hướng dẫn kỹ thuật giữ–thả `Bump` để giao bóng tấn công và hoàn thành pha bóng tổng hợp, tự động cấp `3` sao. |

## 4.2. Thiết kế và xây dựng phần Server

*(Lưu ý nguồn tổng hợp: Nội dung mục 4.2 tổng hợp kiến trúc và thiết kế đã được trình bày trong báo cáo kỹ thuật nhánh Server `BaoCaoDoAn.md`, giữ nguyên cấu trúc đề mục của đề cương nhóm để thuận tiện ghép quyển, đồng thời ghi chú rõ nơi thiết kế thực tế của nhóm Server dùng `.jsonl` và MongoDB 8.0.38 thay cho từ khóa CSV/MySQL trong tên đề mục dự thảo cũ).*

### 4.2.1. Kiến trúc server và giao thức truyền log

Theo tài liệu thiết kế nhánh Server, dịch vụ thu thập nhật ký được xây dựng bằng Java 17 theo kiến trúc phân lớp gồm các thành phần chính:
- `Main` và `DbConfig`: Điểm vào chương trình đọc tệp cấu hình `application.properties`, khởi động tác vụ nền, máy chủ API và máy chủ socket.
- `SocketServer` và `ClientHandler`: Mở cổng TCP `9000` (gắn với nhóm luồng kích thước cố định `FixedThreadPool` kích thước `maxConcurrentClients + 5`, cấu hình mẫu `25` luồng cho `20` kết nối đồng thời), đọc tiền tố độ dài `4` byte big-endian (kiểm tra `0 < length <= 10 MiB`), dùng vòng lặp `readFully` giải mã chuỗi JSON UTF-8 của các gói `Start`, `Action`, `End` và trả dòng mã phản hồi (`OK`, `DUPLICATE`, `OK_PENDING`, `ERR_SIZE`, `ERR_FORMAT`).
- `MatchRepository`: Thực hiện ghi lưu lũy đẳng vào hai tập hợp `matches` và `frames` trên MongoDB 8.0.38.
- `SpoolWriter` và `PendingImportJob`: Thành phần chịu lỗi ghi nối tiếp gói tin ra tệp `.jsonl` dự phòng trên đĩa khi MongoDB gặp lỗi và định kỳ phát lại các tệp đã đủ tuổi `minAgeSeconds` vào cơ sở dữ liệu.
- `ApiServer` và `ApiQueries`: Dịch vụ HTTP/HTTPS (hỗ trợ bật TLS qua keystore PKCS12 trong `application.properties`) cung cấp các endpoint `GET /api/v1/...` chỉ đọc có kiểm tra khóa `X-API-Key` (tối thiểu `16` ký tự) cho hệ thống huấn luyện AI.

Luồng trình tự tương tác đầu-cuối từ lúc `Game Client` gửi chuỗi gói `Start -> Action (gom lô theo pha bóng) -> End`, xử lý ghi lưu chống trùng hoặc ghi dự phòng `.jsonl` tại Server cho tới khi `AI Training System` truy xuất chuỗi khung hình qua REST API và tái tạo tập dữ liệu huấn luyện bằng trình chạy không đầu (`Headless Simulation`) được thể hiện trên Hình 4.7.

![Hình 4.7. Biểu đồ tuần tự luồng thu thập nhật ký thao tác Start / Action / End, chống trùng MongoDB, ghi dự phòng và tái tạo dữ liệu không đầu.](../docs/diagrams/BD09_ThuThapLog_StartActionEnd_VaTaiTaoHeadless.png)

*Hình 4.7. Biểu đồ tuần tự luồng thu thập nhật ký thao tác Start / Action / End, chống trùng MongoDB, ghi dự phòng và tái tạo dữ liệu không đầu.*

Trên Hình 4.7, biểu đồ làm rõ đồng thời thiết kế hiện có trong báo cáo Server (nhánh Raw TCP cổng `9000` và nhánh kích hoạt `SpoolWriter` **chỉ khi** `MatchRepository` gặp lỗi kết nối MongoDB — hiệu chỉnh lại sơ đồ vẽ nhầm gọi `SpoolWriter` vô điều kiện trong bản thảo Server gốc) cùng cổng tiếp nhận HTTPS `POST /api/v1/logs` qua Reverse Proxy cổng `443` được đề xuất bổ sung cho bản phát hành di động.

### 4.2.2. Thiết kế cơ sở dữ liệu và quan hệ thực thể

Cơ sở dữ liệu lưu trữ nhật ký sử dụng **MongoDB 8.0.38** với tên cơ sở dữ liệu `game_logs`, tách dữ liệu thành hai tập hợp (`collections`) liên kết logic qua trường khóa chuỗi `match_id` (không nhúng mảng hàng nghìn khung hình trực tiếp vào tài liệu trận đấu để tránh vượt giới hạn kích thước tài liệu BSON `16 MB` và tránh khóa ghi toàn bộ tài liệu trận ở mỗi lô `Action`). Cấu trúc trường và hệ thống chỉ mục của hai tập hợp được tóm tắt trong Bảng 4.5.

**Bảng 4.5. Cấu trúc hai tập hợp dữ liệu `matches` và `frames` cùng hệ thống chỉ mục trên MongoDB 8.0.38 (theo tài liệu nhánh Server)**

| Tập hợp (`Collection`) | Các trường dữ liệu chính trong tài liệu BSON | Chỉ mục (`Index`) đã thiết kế | Mục đích kỹ thuật |
|---|---|---|---|
| **`matches`** | `match_id` (`String`), `user_id` (`String`), `status` (`"started" \| "ended" \| "abandoned"`), `player` (`{atk, def, speed, jump}`), `bot` (`{atk, def, speed, jump}`), `result` / điểm kết thúc, `frame_count`, `created_at`, `updated_at`, `ended_at`. | 1. `{ match_id: 1 }` (`unique: true`)<br>2. `{ created_at: -1 }`<br>3. `{ status: 1 }` | Giữ mỗi `match_id` chỉ có `1` hồ sơ trận; phục vụ lọc trận theo trạng thái `ended`/`abandoned` và sắp xếp thời gian giảm dần cho API của nhóm AI. |
| **`frames`** | `match_id` (`String`), `user_id` (`String`), `frame` (`Int32`), `player` (`{action, move}`), `bot` (`{action, move}`), `created_at` (`Date`). | 1. `{ match_id: 1, frame: 1 }` (`unique: true`) | Khóa chống trùng tự động ở cấp động cơ lưu trữ cho từng khung hình của từng trận và phục vụ truy vấn dải khung hình sắp xếp tăng dần theo `frame` cho AI. |

### 4.2.3. Xử lý tiếp nhận, lưu CSV và nhập MySQL

*(Ghi chú đối chiếu đề cương: Tên tiểu mục `4.2.3` được giữ theo khung mục lục dự thảo ban đầu của nhóm; trong kiến trúc thực tế của báo cáo nhánh Server `BaoCaoDoAn.md`, cơ chế lưu tệp trung gian sử dụng định dạng **JSON Lines (`.jsonl`)** thay cho CSV và cơ sở dữ liệu đích là **MongoDB** thay cho MySQL).*

Quy trình xử lý tiếp nhận một gói tin hợp lệ tại lớp `MatchRepository` được cài đặt theo từng loại `TypeMsg`:
- **Với gói `Start`:** Thực hiện `updateOne` với cờ `upsert = true` theo khóa `match_id`, ghi nhận `user_id`, hai đối tượng chỉ số `player`, `bot`, đặt `status = "started"` (chỉ gán khi tạo mới để không ghi đè ngược nếu gói `End` đã tới trước) và cập nhật dấu thời gian `updated_at`.
- **Với gói `Action`:** Chuyển mảng `Data[]` thành danh sách tài liệu BSON của tập hợp `frames` và gọi `insertMany` với tùy chọn `InsertManyOptions().ordered(false)`, sau đó cập nhật tăng `frame_count` và làm mới `updated_at` trên tập hợp `matches` (cũng dùng `upsert = true` để chịu được tình huống gói `Action` đến trước gói `Start`).
- **Với gói `End`:** Thực hiện `updateOne` (`upsert = true`) trên `matches` để ghi khối kết quả `result { player_score, bot_score }`, chuyển `status = "ended"` và đóng dấu `ended_at`.

### 4.2.4. Chống trùng và phục hồi khi cơ sở dữ liệu gián đoạn

Cơ chế chống trùng và chịu lỗi gián đoạn cơ sở dữ liệu kết hợp hai tầng bảo vệ:
1. **Lọc trùng không làm đứt lô ghi:** Khi `insertMany(..., ordered = false)` gặp các khung hình đã tồn tại trong chỉ mục duy nhất `{ match_id: 1, frame: 1 }`, MongoDB vẫn ghi các khung hình mới trong cùng gói và báo lỗi trùng khóa cho phần đã có. Lớp `MatchRepository` bỏ qua các khung trùng và trả mã `OK` (hoặc `DUPLICATE` nếu toàn bộ khung trong gói đều đã tồn tại).
2. **Ghi đệm đĩa `.jsonl` và nhập lại nền:** Khi MongoDB tạm dừng hoặc lỗi kết nối, `SpoolWriter` ghi nối tiếp gói tin thành một dòng JSON Lines (`.jsonl`) trên đĩa và trả mã `OK_PENDING`. Tác vụ nền `PendingImportJob` định kỳ quét các tệp dự phòng đã vượt ngưỡng `minAgeSeconds` (tránh đọc tệp đang ghi dở) để phát lại vào MongoDB khi cơ sở dữ liệu khôi phục; nhờ cùng cơ chế `upsert` và chỉ mục duy nhất `(match_id, frame)`, việc phát lại nhiều lần vẫn giữ tính lũy đẳng.

### 4.2.5. Cài đặt, cấu hình và triển khai trên VPS

Theo tài liệu nhánh Server, dịch vụ được đóng gói bằng Maven Assembly Plugin (`mvn clean package`) thành tệp `pve-log-server-jar-with-dependencies.jar` (lớp chính `com.pvelogserver.Main`) và triển khai trên máy chủ ảo **VPS Ubuntu 24.04** (`2 vCPU`, `2 GB RAM`) chạy đồng thời Java 17 và MongoDB 8.0.38:
- **Quản lý tài nguyên và tiến trình:** Dịch vụ chạy dưới tài khoản hệ thống riêng trong `/opt/pve-log-server`, đăng ký `systemd` (`pve-log-server.service`) với `Restart=always`, giới hạn `-Xmx512m` cho Java và khoảng `0,5 GB` bộ đệm cache cho MongoDB để vận hành ổn định trong trần `2 GB RAM`.
- **Phân tách cấu hình và bảo mật mạng:** Các tham số (`server.port=9000`, `server.maxConcurrentClients=20`, `mongo.uri`, `import.retry.*`, `api.keys`, `api.tls.keystore`) được đặt trong tệp `application.properties` bên ngoài JAR với quyền truy cập hạn chế; tường lửa `ufw` chặn cổng MongoDB `27017` từ bên ngoài. Khi nâng cấp lên phương án phát hành di động đã đề xuất ở Mục `3.4.2`, máy chủ có thể mở endpoint nhận nhật ký qua HTTPS cổng `443` (dùng trực tiếp cấu hình TLS PKCS12 có sẵn của `ApiServer` hoặc đặt sau Nginx Reverse Proxy).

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

*(Ghi chú hợp nhất nhóm: Phần quy trình xuất mô hình từ `scikit-learn` phía Python thuộc báo cáo chi tiết của thành viên phụ trách phân hệ AI; tiểu mục này trình bày phần kiến trúc giao diện tiếp nhận, kiểm chứng và tích hợp mô hình vào Lõi mô phỏng C++20 từ góc độ kiến trúc phân hệ Game).*

Qua kiểm tra mã nguồn nhánh `feat/dong`, mô hình `Random Forest` (`100` cây, `21` đặc trưng, `9` lớp hành động) hiện đang được nhúng cứng vào mã nguồn C++ dưới dạng tệp tiêu đề `spike_ai_action_random_forest.h` dung lượng `~20,03 MB` (`473.695` dòng khởi tạo mảng tĩnh). Cách nhúng tĩnh này chứng minh được tính khả thi của bộ suy luận cây quyết định C++ thuần không cần thư viện ngoài (thời gian duyệt `100` cây có độ sâu trung bình `< 20` chỉ tốn vài nghìn phép so sánh dấu phẩy động, chiếm dưới `0,05 ms` trong ngân sách `16,67 ms` của nhịp `60 Hz`), nhưng làm tăng mạnh thời gian biên dịch C++ và không cho phép cập nhật mô hình từ Server sau khi đã đóng gói tệp APK Android.

Để giải quyết triệt để rào cản này mà không phải thay đổi logic của `SimulationRuntime`, đồ án thiết kế kiến trúc phân phối và nạp nóng mô hình nhị phân phẳng (`.srf` — *Spike Random Forest Binary*) qua biên `C-ABI` như minh họa trên Hình 4.8.

![Hình 4.8. Biểu đồ tuần tự kiến trúc phân phối mô hình Random Forest nhị phân và tích hợp vào AIInputSystem qua C-ABI.](../docs/diagrams/BD10_PhanPhoiModel_VaTichHopAIInputSystem.png)

*Hình 4.8. Biểu đồ tuần tự kiến trúc phân phối mô hình Random Forest nhị phân và tích hợp vào AIInputSystem qua C-ABI.*

Theo kiến trúc trên Hình 4.8, chu trình nạp và suy luận mô hình gồm bốn bước bảo vệ an toàn:
1. **Đóng gói nhị phân phẳng `.srf` có kèm mẫu tự kiểm chứng:** Thay vì xuất văn bản C++, trình xuất đóng gói trực tiếp phần đầu (`magic = "SRF1"`, `abiVersion`, `featureSchemaVersion`, `numTrees = 100`, `numFeatures = 21/27`, `numClasses = 9`, `numNodes`, `numLeaves`, `numGoldenSamples = 20`) nối tiếp bằng mảng phẳng `treeRootOffsets[]`, mảng nút `Node { int32 left, right; int16 feature; int16 pad; float threshold }` (`12 B`/nút), mảng xác suất lá `float[numLeaves * 9]` và `20` cặp mẫu `(features, expectedProba)` của `GoldenTest`. Toàn bộ mô hình `311.552` nút rút gọn từ `20,03 MB` mã nguồn xuống còn khoảng `3,4 MB` nhị phân thô (`~1,0 MB` khi truyền qua HTTPS có nén `gzip`).
2. **Tải ngầm và lưu đệm tại Unity:** Khi khởi động có mạng, Unity kiểm tra `GET /api/v1/models/latest` (hoặc dùng tệp `.srf` mặc định đóng gói sẵn trong `StreamingAssets` khi ngoại tuyến), đối chiếu mã băm `SHA-256` trước khi lưu vào `Application.persistentDataPath`.
3. **Truyền qua `C-ABI` và kiểm tra cổng `RunGoldenTest()`:** Unity đọc mảng `byte[]` và gọi hàm mở rộng `extern "C" int32_t Sim_LoadAiModelFromMemory(const uint8_t* data, int32_t byteLen)`. Lõi C++20 kiểm tra chữ ký `"SRF1"`, kích thước biên mảng và phiên bản đặc trưng, dựng cấu trúc `LoadedRandomForest` trên bộ nhớ không phân mảnh rồi chạy ngay `20` mẫu `GoldenTest` nội bộ ($\max \lvert p_{\text{C++}} - p_{\text{expected}}\rvert < 10^{-5}$). Chỉ khi toàn bộ kiểm tra đạt `100%`, con trỏ mô hình hoạt động trong `AIInputSystem` mới được hoán đổi nguyên tử ở ranh giới giữa hai nhịp.
4. **Suy luận lai có Mặt nạ vật lý và Quay lui an toàn (*Rule-Bot Fallback*):** Ở mỗi nhịp `60 Hz`, nếu có mô hình hợp lệ, `AIInputSystem` trích xuất vector đặc trưng từ `ComponentStorage`, gọi `PredictProba` lấy phân phối `9` lớp, áp dụng lấy mẫu có nhiệt độ và lọc qua Mặt nạ vật lý (`Action Masking`) trước khi xuất `CharacterIntent`; nếu chưa nạp tệp `.srf` hoặc tệp không vượt qua kiểm tra phiên bản, hệ thống tự động vận hành bằng bộ điều khiển Bot quy tắc cơ sở đã có sẵn trên nhánh chính mà không gây bất kỳ lỗi dừng chương trình nào.

### 4.3.6. Cấu hình hành vi và độ khó của bot

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

### 4.3.7. Xây dựng công cụ tự chơi và đánh giá đối đầu

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

## 4.4. Tích hợp và trình diễn hệ thống

### 4.4.1. Kết quả kết nối giữa các phân hệ

Tại thời điểm hoàn thành giai đoạn phát triển của đồ án, trạng thái kết nối thực tế giữa các tầng và phân hệ đạt được như sau:
- **Liên kết Lõi mô phỏng C++20 $\leftrightarrow$ Tầng trình diễn Unity 6:** **Đã tích hợp hoàn chỉnh 100% và đóng gói sản phẩm.** Toàn bộ `12` cảnh giao diện, `3` màn hướng dẫn tương tác, chiến dịch PvE `11` màn, đấu trường đặt cược PvP `6` đối thủ, hệ thống Gacha – nâng cấp – ghép đá và bộ hiệu ứng camera/VFX/SFX đa kênh đều vận hành trực tiếp trên dữ liệu thời gian thực `4772 B` xuất từ thư viện gốc `SpikeCrossCore.dll` (Windows `x86_64`) và `libSpikeCrossCore.so` (Android `arm64-v8a`).
- **Liên kết Game Client $\leftrightarrow$ Log Server:** **Đã xác lập hợp đồng dữ liệu mục tiêu (`Start`, `Action`, `End`) và hoàn tất kiểm toán kỹ thuật.** Phía Unity đã có khung hàng đợi gửi HTTP bất đồng bộ không chặn khung hình (`MatchRallyLogClient.cs`) và phía Server đã có kiến trúc lưu trữ chống trùng MongoDB + ghi đệm `.jsonl`; hai bên đã có đặc tả thống nhất để đồng bộ giao thức về HTTPS REST API và mở rộng bảng mã `Action` ở bước ghép nối cuối cùng.
- **Liên kết Lõi mô phỏng C++20 $\leftrightarrow$ Phân hệ AI:** **Đã xác lập ranh giới `CharacterIntent` và kiến trúc nạp mô hình `.srf`.** Nhánh chính đang chạy ổn định với Bot quy tắc cơ sở trong `AIInputSystem`; nhánh `feat/dong` đã chứng minh bộ suy luận `Random Forest` `100` cây chạy trực tiếp trong C++. Khi nhánh AI huấn luyện lại mô hình trên `7` thông số vật lý mới của `HEAD`, mô hình có thể gắn vào `AIInputSystem` qua cổng `Sim_LoadAiModelFromMemory` mà không cần sửa bất kỳ hệ thống vật lý hay trình diễn nào.

### 4.4.2. Môi trường chạy và kịch bản trình diễn

Sản phẩm của phân hệ Game có thể trình diễn độc lập, đầy đủ chức năng trên cả máy tính chạy Windows 10/11 (`x86_64`) lẫn điện thoại thông minh Android (`arm64-v8a`) theo kịch bản trình diễn chuẩn gồm năm bước liên hoàn:
1. **Khởi động và kiểm tra bản địa hóa:** Mở ứng dụng vào `MainMenu`, mở hộp thoại `Settings` chuyển đổi trực tiếp ngôn ngữ Tiếng Việt $\leftrightarrow$ Tiếng Anh và điều chỉnh âm lượng BGM/SFX.
2. **Trình diễn hệ thống kinh tế Meta và Gacha:** Vào `ShopScouting` thực hiện quay tuyển mộ `10x`, sang `PlayerManagement` chọn cầu thủ bậc hiếm cao ra sân, vào `InventoryVault` ghép đá nâng bậc `3 -> 1` và sang `PlayerUpgrade` nâng chỉ số `ATK/DEF/SPEED/JUMP` cùng nâng bậc giới hạn `+1`.
3. **Trình diễn `3` màn hướng dẫn tương tác tân thủ:** Mở `PvECampaign`, lần lượt thực hiện các bước hướng dẫn tương tác trực quan trên `TutorialStage1..3` (đỡ/chuyền, bật nhảy đập bóng ở vùng `>= 80%`, giữ–thả `Bump` giao bóng tấn công) và kiểm chứng cơ chế tự động trao `3` sao.
4. **Trình diễn thi đấu chính thức và tùy chỉnh điều khiển:** Thi đấu một trận chiến dịch PvE hoặc đặt cược Kim cương tại `PvPArena` trên cảnh `GameplayStage`; trong trận mở `Pause -> Custom UI` kéo đổi kích thước nút bấm, quan sát đường dự báo giao bóng `48` chấm, chuyển động chậm `1/10` kèm hoạt ảnh mượt, thu phóng máy quay kép Cinemachine, rung màn hình `1` nhịp, khói va chạm, thanh thể lực / đỡ văng `Shank`, bay người `Slide` và hiệu ứng nảy bóng hai giai đoạn khi ghi điểm.
5. **Kiểm chứng lưu trữ bền vững:** Đóng ứng dụng và mở lại để xác nhận toàn bộ tiền tệ, cầu thủ, cấp nâng bậc, số sao PvE và bố cục phím tùy chỉnh được khôi phục nguyên vẹn từ `meta_save_v2.json`.

## 4.5. Kết luận chương

Chương 4 đã trình bày kiến trúc và cài đặt chi tiết của phân hệ Game cùng các giao diện kết nối với Server và AI. Việc tách toàn bộ vật lý, thể lực và luật bóng chuyền vào thư viện C++20 ECS `60 Hz`, khóa chặt hợp đồng nhị phân `C-ABI` (`36 B / 156 B / 4772 B`), chuyển cấu hình mặt sân `2.5D` sang nạp động từ JSON lúc chạy để loại bỏ lỗi tuần tự hóa cảnh trên Android IL2CPP và thiết kế cổng nạp mô hình nhị phân `.srf` cho `AIInputSystem` đã tạo nên một nền tảng kỹ thuật vững chắc, tách biệt rõ ràng giữa mô phỏng tất định, trình diễn đa nền tảng và học máy. Chương 5 tiếp theo trình bày phương pháp, kịch bản và kết quả kiểm thử của toàn hệ thống.

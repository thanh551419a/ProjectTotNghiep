# CHƯƠNG 5. KIỂM THỬ VÀ ĐÁNH GIÁ

Chương 5 trình bày phương pháp, môi trường, kịch bản và kết quả kiểm thử hệ thống. Tuân thủ nguyên tắc trung thực thực nghiệm, chương này tách biệt rõ ba nhóm chứng cứ: các bất biến biên dịch và bộ kiểm thử tự động hiện diện trực tiếp trong kho mã của phân hệ Game, khung kịch bản kiểm thử `T01`–`T18` từ báo cáo nhánh Server (giữ nguyên các ô chờ nhóm Server bổ sung số liệu đo trên VPS thay vì tự điền số giả định), và khung đề mục thực nghiệm của phân hệ AI dành cho bước hợp nhất báo cáo nhóm.

## 5.1. Kiểm thử phần Game

### 5.1.1. Môi trường và kịch bản kiểm thử

Phân hệ Game được thiết kế theo chiến lược kiểm thử phân tầng không phụ thuộc ảnh chụp màn hình (*100% Log-Only & Contract-Driven QA*), cho phép kiểm chứng tách biệt từng lớp từ bộ nhớ C++20 gốc, biên giải mã `.NET` độc lập cho tới các cảnh tích hợp trong Unity 6 trên hai nền tảng đích:

- **Môi trường phát triển và kiểm thử máy tính:** Hệ điều hành Windows 10/11 (`x86_64`), trình biên dịch MSVC (Visual Studio 2022, chuẩn C++20, CMake), `.NET SDK` cho trình kiểm chứng giải mã độc lập `UnityDecoderHarness`, và Unity 6 (`6000.5.8f1`, URP, `com.unity.cinemachine@3.1.6`) biên dịch cả trong Editor lẫn bản thực thi độc lập Windows `x86_64` IL2CPP.
- **Môi trường đóng gói di động:** Chuỗi biên dịch chéo Android NDK (`arm64-v8a`, `libSpikeCrossCore.so`) đóng gói tệp `.apk` qua Unity Android Build Support (IL2CPP), kèm kiểm tra nhị phân các tệp cảnh đóng gói (`level8` đến `level11`) bên trong gói APK.

Hệ thống kịch bản kiểm thử của phần Game được chia thành bốn tầng:
1. **Tầng khóa hợp đồng lúc biên dịch (`Compile-Time ABI Locks`):** Các lệnh `static_assert` đặt trực tiếp trong `SimulationApi.h` kiểm tra kích thước tổng và độ lệch byte (`offsetof`) của `Input` (`36 B`), `SimEntityData` (`156 B`, vùng `union` tại `+124` kèm `staminaPercent` tại `+140`) và `NativeSimData` (`4772 B`, `slowMoFramesRemaining` tại `+673`, `spikeContactHeight` tại `+674`). Nếu bất kỳ thay đổi mã nguồn nào làm lệch dù chỉ `1` byte căn chỉnh, quá trình biên dịch C++ thất bại ngay lập tức.
2. **Tầng kiểm thử đơn vị và kiến trúc C++ gốc (`core-os-lib/Tests/`):** Bốn mục tiêu thực thi độc lập gồm `SimulationNativeTest` (kiểm thử vòng đời `Sim_Init` / `Get_data` / `Sim_Reset`), `SimulationArchTest` (kiểm thử hồ chứa tập thưa `ComponentPool<T>` và bất biến một điểm ghi), `P02InputContractTest` (kiểm thử hợp đồng đầu vào, ngưỡng nhảy `80%`, hồi chiêu động, giao bóng tấn công `2` giai đoạn, va chạm lưới quét ngang và nảy sàn `2` giai đoạn) và `SimSnapshotCoverageTest` (kiểm thử độ phủ dữ liệu xuất sang bản chụp).
3. **Tầng kiểm chứng giải mã liên ngôn ngữ ngoài Unity (`UnityDecoderHarness`):** Ứng dụng dòng lệnh `.NET` liên kết trực tiếp với `SpikeCrossCore.dll` và dùng chung mã giải mã C# (được bảo vệ bằng chỉ thị biên dịch `#if UNITY_5_3_OR_NEWER`), kiểm chứng hai chiều rằng `Marshal.SizeOf` và từng trường đọc lên ở phía C# khớp tuyệt đối với giá trị C++ ghi ra mà không cần mở Unity Editor.
4. **Tầng kiểm thử chấp nhận tự động trong Unity (`P02`–`P05` Acceptance Suites):** Các bộ kịch bản chạy trong Unity (`P02` kiểm thử cầu nối đầu vào, hồi chiêu nút hành động và chuyển đổi chế độ đập; `P03` kiểm thử quy đổi tọa độ, neo chân nhân vật và máy trạng thái hoạt ảnh `SimAnimId`; `P04` kiểm thử máy quay kép Cinemachine, đường dự báo giao bóng `48` chấm, vệt bóng và âm thanh/hiệu ứng va chạm; `P05` kiểm thử hệ thống tiến trình Meta `12` cảnh, Gacha, nâng cấp, ghép đá `3 -> 1`, bản địa hóa `VI`/`EN` và lưu khôi phục `.tmp`/`.bak`).

### 5.1.2. Kiểm thử gameplay và tính đúng của mô phỏng

Ở tầng mô phỏng gameplay và vật lý C++20, các kịch bản kiểm thử tập trung vào những trường hợp biên dễ phát sinh lỗi nhất trong quá trình phát triển:
- **Kiểm chứng động học nhảy hai pha và ngưỡng mở khóa đập bóng `80%`:** Kịch bản bơm chuỗi lệnh `Jump` kế tiếp bởi `SpikeLight`, `SpikeMedium`, `SpikeStrong` ở các tỷ lệ độ cao từ dưới `80%` đến `100%` đỉnh nhảy cho cả cầu thủ có `jump = 100` (`2,50 m`) và `jump = 200` (`4,00 m`). Kết quả kiểm tra xác nhận mọi lệnh đập dưới ngưỡng `80%` đều bị từ chối sạch, các lệnh trong dải `[80%..100%]` và giai đoạn treo đỉnh `0,10 s` được ghi nhận ổn định không bỏ sót thao tác, đồng thời gọi `CancelJumpAscentOnStrike` ngay khi tiếp xúc bóng.
- **Kiểm chứng giao bóng tấn công hai giai đoạn và luật vạch `9 m`:** Kiểm tra xác nhận khi bóng ở trạng thái chờ giao (`stateFrame = 0`), các nút `Spike*` bị khóa không cho phát hoạt ảnh đập bóng khống; nhấn giữ `Bump` kích hoạt trạng thái nạp quỹ đạo `PrepareAttackServe (13)` mà chưa phát hoạt ảnh tung bóng, và chỉ khi nhả nút `Bump` mới chuyển sang `LaunchAttackServe (14)` (`stateFrame = -1`, `touchCount = 0`, gán `lastTouch` về người giao bóng), cho phép cầu thủ nhảy vượt qua mốc `x = 650 px` trên không để đập bóng hoặc bị kẹp lùi về `650 px` nếu rơi xuống đất mà chưa chạm bóng.
- **Kiểm chứng va chạm lưới quét ngang và tính toán parabol không sinh `NaN`:** Kịch bản bắn bóng tốc độ cao cắt qua mép trên của lưới tại dải hoành độ `[1337,2..1374,0] px` xác nhận cơ chế kẹp `±0,05 px` luôn kích hoạt phản xạ `Top` hoặc `Side` nhất quán trong `UpdateTrajectoryByCollision`, không xảy ra hiện tượng bóng xuyên lưới hoặc kẹt đứng yên trên đỉnh lưới, và phép áp dụng `decreaseC` trước khi kẹp $c \ge y_{\text{ball}}$ giữ toàn bộ tham số $(a, b, c)$ hữu hạn trong mọi pha bóng.
- **Kiểm chứng thể lực `Stamina`, đỡ văng `Shank`, kỹ năng `Slide` và chuyển động chậm `1/10`:** Xác nhận `Bump` chỉ kích hoạt hồi chiêu `300 ms` khi thực sự chạm bóng; thể lực giảm đúng theo vận tốc cú đập đối phương và xuất hiện rủi ro đỡ văng dưới ngưỡng `65%`; trong khi `Slide` (`750 ms`) xoay ngang hộp va chạm cứu bóng sát sàn mà không tốn thể lực và không bị đỡ văng; chuyển động chậm `1/10` kéo dài đúng `10` nhịp (`167 ms`) khi đập bóng sống và tự hủy ngay khi bóng chạm sàn.

### 5.1.3. Kiểm thử giao diện và dữ liệu người chơi

Ở tầng trình diễn Unity 6, dữ liệu tiến trình và đóng gói đa nền tảng, bốn nhóm kịch bản trọng tâm đã được kiểm chứng:
- **Kiểm chứng nạp cấu hình mặt sân JSON lúc chạy trên Windows và Android IL2CPP:** Sau khi tái cấu trúc `CourtTrapezoidMesh.cs` (gỡ bỏ hoàn toàn các trường `[SerializeField]` từng gây lỗi cắt cụt dữ liệu nhị phân `Deserialization Failure Data / level9 is corrupted` trên Android) và chuyển sang khởi tạo lúc chạy từ cấu hình JSON độc lập cho từng cảnh (`GameplayStage`, `TutorialStage1..3`), kiểm tra xác nhận: (1) không còn bất kỳ tham chiếu `CourtTrapezoidMesh` nướng cứng nào trong `4` tệp `.unity`; (2) nạp lặp lại nhiều lần cùng một cảnh có tính lũy đẳng, không nhân bản đối tượng hay rò rỉ lưới `Mesh`; (3) kiểm tra nhị phân các tệp `level8` đến `level11` bên trong gói APK Android `arm64-v8a` IL2CPP xác nhận lỗi cắt cụt tải trọng tuần tự hóa đã được loại bỏ hoàn toàn trong khi giữ nguyên tọa độ đỉnh và màu sắc mặt sân gốc.
- **Kiểm chứng `3` màn hướng dẫn tương tác và chuyển đổi song ngữ `VI`/`EN`:** Kiểm tra luồng đi từ `PvECampaign` vào `TutorialStage1..3` xác nhận thẻ hướng dẫn gắn trên cảnh hiển thị rõ ràng với phông chữ lớn trên khung hình di động, đổi ngôn ngữ tức thời giữa Tiếng Việt và Tiếng Anh mà không cần khởi động lại trò chơi, và luôn ghi nhận tự động `3` sao vào tiến trình PvE sau khi hoàn thành.
- **Kiểm chứng bất biến kinh tế Meta và khôi phục tệp lưu `.bak`:** Các kịch bản trong `P05` kiểm tra việc quay Gacha `1x/10x`, bán cầu thủ trùng (chặn bán cầu thủ cuối cùng), nâng chỉ số không vượt trần `statPoolMax`, ghép đá `3 -> 1`, đặt cược và nhận thưởng gấp đôi tại `PvPArena`, cũng như giả lập tệp `meta_save_v2.json` bị ghi dở để xác nhận `SpikeMetaSession` tự động khôi phục thành công từ bản sao lưu `.bak`.
- **Kiểm chứng trình diễn chuyển động chậm và chuyển cảnh sạch:** Kiểm tra xác nhận khi chuyển sang màn chơi mới, bộ điều khiển `Animator` xóa hoàn toàn trạng thái hoạt ảnh của trận trước (không còn lỗi lưu dư ảnh trên phần thân nhân vật), và khi kết thúc trận đấu ở điểm thắng cuối cùng, màn hình chờ hoàn tất nhịp kết thúc pha bóng trước khi mở bảng tổng kết `SpikeMatchResultOverlay`.

### 5.1.4. Kết quả và mức độ đáp ứng yêu cầu Game

Bảng 5.1 tổng hợp hiện trạng các bộ kiểm thử phân tầng của phân hệ Game và đối chiếu với các yêu cầu đặt ra ở Chương 3.

**Bảng 5.1. Tổng hợp các bộ kiểm thử phân tầng và hiện trạng kiểm chứng của phân hệ Game**

| Tầng kiểm thử | Hiện vật / Mục tiêu kiểm thử trong kho mã | Nội dung bất biến được kiểm chứng | Hiện trạng xác minh |
|---|---|---|---|
| **Khóa biên dịch C++ (`static_assert`)** | `core-os-lib/Source/Simulation/Public/SimulationApi.h` | Kích thước `Input = 36 B`, `SimEntityData = 156 B` (`+124` union `20 B`, `+140 staminaPercent`), `NativeSimData = 4772 B`. | Khóa cứng ở mọi lần biên dịch `.dll` và `.so` (`100%` bắt buộc qua). |
| **Kiểm thử gốc C++20** | `SimulationNativeTest`, `SimulationArchTest`, `P02InputContractTest`, `SimSnapshotCoverageTest` | Tập thưa `ComponentPool<T>`, bất biến một điểm ghi, ngưỡng nhảy `80%`, giao bóng `2` pha, va chạm lưới quét ngang, nảy sàn `2` pha, luật tính điểm. | Đã xây dựng đầy đủ trong `core-os-lib/Tests/` (hồ sơ chạy cổng kiểm thử ngày `06/12/2026` ghi nhận `0 FAIL`). |
| **Giải mã liên ngôn ngữ `.NET`** | `UnityDecoderHarness` | Đối xứng bố cục byte C++ $\leftrightarrow$ C# ngoài môi trường Unity. | Đã triển khai và đồng bộ với hợp đồng `4772 B`. |
| **Kiểm thử chấp nhận Unity & Đóng gói** | Các bộ kiểm thử `P02`–`P05`; bản dựng Windows `x86_64` IL2CPP & Android `arm64-v8a` IL2CPP | Điều khiển, hoạt ảnh, camera Cinemachine, VFX/SFX, tiến trình Meta `12` cảnh, song ngữ `VI`/`EN` và kiểm tra nhị phân `level8..level11` trong APK. | Đã kiểm chứng sửa dứt điểm lỗi tuần tự hóa `CourtTrapezoidMesh` trên APK; `[MISSING: đính kèm tệp nhật ký đo FPS / thời gian khung hình thực tế trên thiết bị điện thoại Android vật lý nếu hội đồng yêu cầu số liệu hiệu năng định lượng]`. |

Như tổng hợp tại Bảng 5.1, các yêu cầu chức năng `FR-G01..FR-G07` và phi chức năng `NFR-G01..NFR-G03` của phân hệ Game đã được triển khai và có cơ chế kiểm chứng rõ ràng; riêng `FR-G08` (xuất nhật ký trận đấu lên Server) đã có khung hàng đợi bất đồng bộ phía C# và lộ trình đồng bộ sang lược đồ `Start / Action / End` qua HTTPS.

## 5.2. Kiểm thử phần Server

*(Lưu ý trung thực dữ liệu: Trong tài liệu báo cáo nhánh Server `BaoCaoDoAn.md`, thành viên phụ trách Server đã thiết kế đầy đủ `18` kịch bản kiểm thử `T01`–`T18` chia làm hai nhóm, nhưng các cột kết quả thực tế và thời gian đo trên VPS trong tài liệu gốc đang để nhãn giữ chỗ `[điền]`. Tuân thủ nghiêm ngặt quy tắc không tự bịa đặt kết quả đo kiểm thử, các bảng dưới đây tổng hợp chính xác mục tiêu và đầu vào/đầu ra kỳ vọng của `T01`–`T18`, đồng thời đánh dấu tường minh các ô chờ thành viên nhánh Server điền số liệu chạy thực tế).*

### 5.2.1. Kiểm thử tiếp nhận và tính toàn vẹn log

Nhóm kịch bản đầu tiên (`T01`–`T10` trong tài liệu nhánh Server) kiểm tra khả năng tiếp nhận chuỗi gói `Start -> Action -> End` đúng chuẩn, so khớp dữ liệu lưu trong MongoDB và khả năng từ chối an toàn các gói sai độ dài (`ERR_SIZE`) hoặc sai định dạng (`ERR_FORMAT`), được tổng hợp trong Bảng 5.2.

**Bảng 5.2. Khung kịch bản kiểm thử tiếp nhận và tính toàn vẹn gói tin của phân hệ Server (`T01`–`T10` theo báo cáo nhánh Server)**

| Mã ca | Kịch bản kiểm thử theo thiết kế Server | Kết quả mong đợi | Số liệu thực tế từ nhánh Server |
|---|---|---|---|
| `T01` | Gửi gói `Start` hợp lệ | Trả `OK`, tạo `1` bản ghi trận trong `matches`. | `[MISSING: chờ nhóm Server điền kết quả chạy thực tế]` |
| `T02` | Gửi gói `Action` gồm `10` khung hình hợp lệ | Trả `OK`, lưu đủ `10` khung hình trong `frames`. | `[MISSING: chờ nhóm Server điền kết quả chạy thực tế]` |
| `T03` | Gửi gói `End` hợp lệ | Trả `OK`, trạng thái trận chuyển sang `ended`, ghi nhận điểm số hai bên. | `[MISSING: chờ nhóm Server điền kết quả chạy thực tế]` |
| `T04` | Gửi trọn một trận (`Start` + `500` gói `Action` + `End`) | Lưu đủ `5000` khung hình, không thiếu hoặc thừa bản ghi. | `[MISSING: chờ nhóm Server điền kết quả chạy thực tế]` |
| `T05` | Độ dài gói bằng `0` hoặc nhận giá trị âm | Trả mã `ERR_SIZE`, không ghi dữ liệu vào MongoDB. | `[MISSING: chờ nhóm Server điền kết quả chạy thực tế]` |
| `T06` | Độ dài gói vượt giới hạn `10 MiB` | Trả mã `ERR_SIZE`, đóng kết nối an toàn không gây tràn bộ nhớ. | `[MISSING: chờ nhóm Server điền kết quả chạy thực tế]` |
| `T07` | Chuỗi JSON sai cú pháp | Trả mã `ERR_FORMAT`, không lưu dữ liệu. | `[MISSING: chờ nhóm Server điền kết quả chạy thực tế]` |
| `T08` | Thiếu `match_id` hoặc giá trị `TypeMsg` không hợp lệ | Trả mã `ERR_FORMAT`, từ chối ghi lưu. | `[MISSING: chờ nhóm Server điền kết quả chạy thực tế]` |
| `T09` | Giá trị `Action` hoặc `Move` nằm ngoài danh sách hợp lệ | Trả mã `ERR_FORMAT` (cần mở rộng danh sách `Action` khớp lõi C++20 trước khi kiểm thử tích hợp). | `[MISSING: chờ nhóm Server điền kết quả chạy thực tế]` |
| `T10` | Đối chiếu dữ liệu lưu trong MongoDB với chuỗi JSON đã gửi | Nội dung trường và thứ tự khung hình khớp với dữ liệu gốc. | `[MISSING: chờ nhóm Server điền kết quả chạy thực tế]` |

### 5.2.2. Kiểm thử gửi trùng, đồng thời và phục hồi dữ liệu

Nhóm kịch bản thứ hai (`T11`–`T18` trong tài liệu nhánh Server) đánh giá tính lũy đẳng khi gửi lặp gói tin, tải đồng thời `20` kết nối vào nhóm luồng cố định, ghi đệm `.jsonl` khi tắt MongoDB và khởi động lại dịch vụ, được tổng hợp trong Bảng 5.3.

**Bảng 5.3. Khung kịch bản kiểm thử gửi trùng, đồng thời và phục hồi dữ liệu của phân hệ Server (`T11`–`T18` theo báo cáo nhánh Server)**

| Mã ca | Kịch bản kiểm thử theo thiết kế Server | Hành vi kỳ vọng theo kiến trúc | Số liệu thực tế từ nhánh Server |
|---|---|---|---|
| `T11` | Gửi lại cùng một gói `Action` `2` lần liên tiếp | Chỉ mục duy nhất `(match_id, frame)` chặn bản sao, trả `DUPLICATE`/`OK`, số khung lưu không đổi. | `[MISSING: chờ nhóm Server điền kết quả chạy thực tế]` |
| `T12` | Gửi lặp lại gói `Start` và gói `End` | Thao tác `upsert` theo `match_id` giữ đúng `1` bản ghi trận duy nhất. | `[MISSING: chờ nhóm Server điền kết quả chạy thực tế]` |
| `T13` | Gửi đồng thời cùng một gói từ nhiều luồng song song | Chỉ mục duy nhất ở tầng MongoDB bảo vệ an toàn tranh chấp ghi đồng thời. | `[MISSING: chờ nhóm Server điền kết quả chạy thực tế]` |
| `T14` | Gói đến đảo thứ tự (`End` trước `Action`, `Action` trước `Start`) | Cơ chế `upsert` ở từng nhánh lưu đủ khung hình và hợp nhất đủ thông tin trận. | `[MISSING: chờ nhóm Server điền kết quả chạy thực tế]` |
| `T15` | `20` trình khách kết nối đồng thời, mỗi trình khách gửi trọn một trận | Nhóm luồng cố định xử lý ổn định trong trần `2 GB RAM` của VPS `2 vCPU`. | `[MISSING: chờ nhóm Server điền thời gian xử lý, CPU và RAM trên VPS]` |
| `T16` | Tắt dịch vụ MongoDB khi đang nhận, gửi gói rồi bật lại MongoDB | `SpoolWriter` lưu `.jsonl` và trả `OK_PENDING`; khi bật lại, `PendingImportJob` phát lại đủ dữ liệu. | `[MISSING: chờ nhóm Server điền kết quả chạy thực tế]` |
| `T17` | Khởi động lại dịch vụ `pve-log-server` khi đang vận hành | Dịch vụ `systemd` khởi động lại sạch và tiếp tục quét thư mục dự phòng. | `[MISSING: chờ nhóm Server điền kết quả chạy thực tế]` |
| `T18` | Trình khách giả lập mất phản hồi mạng rồi chủ động gửi lại gói cũ | Dữ liệu trong MongoDB không bị nhân đôi sau lần gửi lại. | `[MISSING: chờ nhóm Server điền kết quả chạy thực tế]` |

### 5.2.3. Kết quả và mức độ đáp ứng yêu cầu Server

Về mặt kiến trúc phần mềm và thiết kế cơ sở dữ liệu, phân hệ Server trong tài liệu nhánh đã giải quyết hợp lý các yêu cầu cốt lõi về tính lũy đẳng chống trùng ở mức chỉ mục MongoDB `(match_id, frame)`, khả năng chịu lỗi gián đoạn cơ sở dữ liệu bằng tệp `.jsonl` và tách cổng truy vấn chỉ đọc có khóa `X-API-Key` cho phân hệ AI. Để hoàn tất hồ sơ nghiệm thu trước khi nộp bản cuối của cả nhóm, thành viên phụ trách Server cần điền đầy đủ nhật ký chạy thực tế cho `18` ca `T01`–`T18` trên VPS Ubuntu 24.04, đồng thời xác nhận bổ sung tập giá trị trường `Action` mở rộng và cổng tiếp nhận HTTPS `POST` như đã phân tích tại Chương 3.

## 5.3. Thực nghiệm phần AI

### 5.3.1. Dữ liệu, đối thủ và thiết lập thực nghiệm

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

### 5.3.2. Đánh giá offline và đối chiếu suy luận Python - C++

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

### 5.3.3. Đánh giá bot trên bản Axmol và lõi mô phỏng mới

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

### 5.3.4. So sánh các phương án huấn luyện và cấu hình hành vi

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

### 5.3.5. Phân tích kết quả, sai lệch và khả năng tái lập

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

## 5.4. Đánh giá chung

### 5.4.1. Kết quả tích hợp và đối chiếu mục tiêu đề tài

Đối chiếu toàn bộ hiện vật kỹ thuật đã hoàn thành với bốn mục tiêu đề ra ở phần Mở đầu, mức độ hoàn thành của dự án được tổng hợp trong Bảng 5.4.

**Bảng 5.4. Đối chiếu tổng hợp kết quả đạt được so với mục tiêu đề tài trên toàn hệ thống**

| Mục tiêu đề tài (Mở đầu — Mục 2.1) | Kết quả kỹ thuật đã xác minh trong kho mã và tài liệu | Mức độ hoàn thành & Phạm vi còn lại |
|---|---|---|
| **Mục tiêu 1:** Xây dựng Lõi mô phỏng bóng chuyền 2D tất định C++20 ECS `60 Hz` | Hoàn thành thư viện `core-os-lib` với `ComponentPool<T>` tập thưa, chu trình `16` bước `60 Hz`, parabol giải tích chống `NaN`, bắt tay va chạm lưới quét ngang, nhảy `2` pha ngưỡng đập `80%`, giao bóng `2` giai đoạn, thể lực / đỡ văng `Shank`, `Slide`, chuyển động chậm `1/10` và nảy sàn `2` giai đoạn. | **Đã hoàn thành và kiểm chứng (`100%` ở phân hệ Game).** |
| **Mục tiêu 2:** Thiết kế hợp đồng `C-ABI` và Tầng trình diễn đa nền tảng Unity 6 | Khóa cứng `C-ABI` `36 B / 156 B / 4772 B` bằng `static_assert`, nạp nóng bản sao bóng DLL trên Editor, hoàn thiện `12` cảnh Unity 6 (gồm `3` màn hướng dẫn tương tác tự động `3` sao, chiến dịch PvE, đấu cược PvP, Gacha `18` cầu thủ / `13` bậc hiếm, nâng cấp, ghép đá `3 -> 1`, song ngữ `VI`/`EN`, cấu hình mặt sân JSON khắc phục lỗi tuần tự hóa APK Android IL2CPP). | **Đã hoàn thành và đóng gói Windows `x86_64` & Android `arm64-v8a`.** |
| **Mục tiêu 3:** Chuẩn hóa giao thức thu thập nhật ký Client – Server | Hoàn tất kiểm toán đối chiếu hợp đồng `Start / Action / End` giữa mã C# và thiết kế Server Java 17 / MongoDB 8.0.38; chỉ ra chính xác các điểm lệch giao thức / tập `Action` và lập luận kỹ thuật chọn HTTPS REST API cổng `443` cho bản phát hành đầu tiên. | **Hoàn thành đặc tả hợp đồng & kiến trúc; chờ ghép nối bộ gửi HTTPS và điền số đo `T01`–`T18` của nhánh Server.** |
| **Mục tiêu 4:** Đánh giá và thiết kế kiến trúc tích hợp mô hình AI học hành vi | Phân tích nhánh `feat/dong`, xác định rõ mô hình là cấu trúc cây `Random Forest` `100` cây (không phải vector nhúng), chỉ ra `7` sai khác vật lý đòi hỏi huấn luyện lại trên `HEAD`, và thiết kế hoàn chỉnh định dạng `.srf` kèm cổng `Sim_LoadAiModelFromMemory` có tự kiểm tra `GoldenTest` và quay lui về Bot quy tắc. | **Hoàn thành đánh giá & thiết kế cổng tích hợp; chờ nhánh AI huấn luyện lại trên lõi `HEAD` và hợp nhất báo cáo mục AI.** |

### 5.4.2. Hạn chế và các yếu tố ảnh hưởng đến độ tin cậy

Bên cạnh các kết quả kỹ thuật đã đạt được, quá trình rà soát chéo toàn hệ thống ghi nhận bốn giới hạn hiện tại cần được trình bày minh bạch:
1. **Khoảng cách phiên bản vật lý giữa nhánh huấn luyện AI và nhánh chính:** Mô hình `Random Forest` hiện có trên nhánh `feat/dong` được huấn luyện trên thông số mặt sàn cũ (`MIN_Y = 150 px`, nhảy `1` pha, chưa có `Stamina` / `Slide` / `AttackServe`). Nếu nạp nguyên trạng cây quyết định cũ vào lõi `HEAD` (`MIN_Y = 265 px`), các ngưỡng so sánh tung độ tuyệt đối sẽ bị lệch `+115 px` làm suy giảm chất lượng chọn hành động; do đó việc tái tạo dữ liệu và huấn luyện lại trên lõi `HEAD` là bước bắt buộc trước khi bật mô hình học máy trong bản phát hành.
2. **Tính tất định của nhánh xác suất đỡ văng `Shank` khi tái diễn không đầu:** Khi thể lực nhân vật giảm xuống dưới `65%`, cơ chế kiểm tra đỡ văng bóng có sử dụng số ngẫu nhiên. Nếu gói tin `Start` gửi lên Server chỉ lưu `4` chỉ số cầu thủ mà chưa truyền kèm hạt giống ngẫu nhiên khởi tạo của trận đấu (`rng_seed`) hoặc cờ sự kiện phát sinh, trình tái diễn không đầu phía AI có thể rẽ sang nhánh quỹ đạo khác sau một pha đỡ văng bóng.
3. **Đồng bộ giao thức truyền nhật ký và bảo vệ chống dữ liệu giả mạo:** Bản mẫu C# hiện tại và báo cáo nhánh Server còn lệch nhau giữa HTTP `POST` và Raw TCP cổng `9000`, đồng thời cổng tiếp nhận nhật ký từ người chơi hiện chưa có cơ chế ký xác thực gói tin hoặc kiểm tra tính hợp lý của tỷ số gói `End` ở phía máy chủ.
4. **Chế độ PvP hiện tại là đấu trường đặt cược cục bộ với đối thủ máy (*Asynchronous/Local Wager Arena*):** Cảnh `PvPArena` hiện mô phỏng thể thức đấu đặt cược Kim cương với `6` hồ sơ đối thủ AI có chỉ số phân tầng, chưa phải chế độ ghép trận đồng bộ thời gian thực giữa hai thiết bị người chơi qua mạng Internet.

## 5.5. Kết luận chương

Chương 5 đã trình bày hệ thống kiểm thử bốn tầng của phân hệ Game (từ `static_assert` trên bố cục byte `C-ABI`, bốn bộ kiểm thử C++20 gốc, trình giải mã `.NET` độc lập tới các bộ kiểm thử Unity `P02`–`P05` và kiểm tra nhị phân gói APK Android IL2CPP), tổng hợp trung thực khung `18` ca kiểm thử của phân hệ Server và đánh giá mức độ đáp ứng bốn mục tiêu của đề tài cũng như các giới hạn kỹ thuật cần lưu ý khi hợp nhất toàn nhóm.

---

# KẾT LUẬN VÀ HƯỚNG PHÁT TRIỂN

## 1. Kết quả và đóng góp của phần Game

Trong phạm vi trách nhiệm chính của tác giả đối với phân hệ Game và kiến trúc giao diện biên hệ thống, đồ án đã hoàn thành các đóng góp kỹ thuật cụ thể sau:

1. **Thiết kế và cài đặt hoàn chỉnh Lõi mô phỏng bóng chuyền 2D tất định bằng C++20 (`core-os-lib`):** Xây dựng kho lưu trữ thành phần dạng tập thưa `ComponentPool<T>`, tách biệt kho ý định ngắn hạn `IntentStorage` khỏi kho trạng thái có thẩm quyền `ComponentStorage` và vận hành chu trình `16` bước ở tần số cố định `60 Hz` không phụ thuộc công cụ đồ họa. Lõi mô phỏng đã giải quyết trọn vẹn các bài toán cơ học chuyên biệt gồm quỹ đạo parabol giải tích chống `NaN`, bắt tay va chạm lưới quét ngang chống kẹt góc trên, động học nhảy hai pha có treo đỉnh `0,10 s` và ngưỡng đập bóng `80%`, giao bóng tấn công hai giai đoạn giữ–thả, hệ thống thể lực – đỡ văng `Shank`, kỹ năng bay người cứu bóng `Slide`, chuyển động chậm toàn cục `1/10` và nảy bóng hai giai đoạn sau khi ghi điểm.
2. **Xây dựng Hợp đồng giao diện nhị phân C (`C-ABI`) không rác bộ nhớ và cơ chế nạp nóng bản sao bóng:** Khóa cứng giao diện truyền dữ liệu `36 B / 156 B / 4772 B` (`#pragma pack(4)`) giữa C++20 và Unity C#, thiết kế bảng dữ liệu hai bộ đệm `SimulationDataTable` cùng chuỗi bộ tiêu thụ hiển thị phân thứ tự tường minh, và cài đặt cơ chế nạp lại nóng `SpikeCrossCore.dll` qua bản sao bóng giúp rút ngắn chu kỳ tinh chỉnh mã gốc ngay trong Unity Editor.
3. **Hoàn thiện sản phẩm trò chơi đa nền tảng `12` cảnh trên Unity 6 và xử lý dứt điểm lỗi tuần tự hóa cảnh Android IL2CPP:** Xây dựng đầy đủ sảnh điều hướng, `3` màn hướng dẫn tương tác trực tiếp cấp `3` sao tự động, chiến dịch PvE `11` màn, đấu trường đặt cược PvP `6` đối thủ, hệ thống tuyển mộ `18` cầu thủ / `13` bậc hiếm, nâng cấp chỉ số, nâng bậc giới hạn `+1..+5`, ghép đá `3 -> 1`, bản địa hóa song ngữ Việt – Anh, bộ điều khiển cảm ứng kéo–chọn lực đập kèm `Custom UI`, máy quay kép Cinemachine, hiệu ứng khói/sóng va chạm và âm thanh `8` kênh; đồng thời chẩn đoán và tái cấu trúc hệ thống lưới mặt sân `2.5D` sang nạp cấu hình JSON lúc chạy để loại bỏ lỗi hỏng cảnh `level9` trên bản dựng Android `arm64-v8a` IL2CPP.
4. **Kiểm toán giao thức Client – Server và kiến trúc hóa lộ trình tích hợp mô hình AI động:** Đối chiếu thực chứng mã nguồn C# với báo cáo nhánh Server và nhánh AI `feat/dong`, xác lập đề xuất sử dụng HTTPS REST API cho bản phát hành di động đầu tiên và thiết kế định dạng mô hình nhị phân phẳng `.srf` cùng cổng `Sim_LoadAiModelFromMemory` có tự kiểm chứng `GoldenTest` và cơ chế quay lui an toàn về Bot quy tắc.

## 2. Kết quả và đóng góp của phần Server

*(Tổng hợp theo tài liệu báo cáo nhánh Server đã kiểm toán):* Phân hệ Server đã xây dựng kiến trúc dịch vụ tiếp nhận và quản lý nhật ký trận đấu bằng Java 17 kết hợp MongoDB 8.0.38 theo mô hình ba gói tin `Start`, `Action`, `End`, thiết kế hệ thống chỉ mục duy nhất `match_id` và `(match_id, frame)` xử lý gửi trùng lũy đẳng ở cấp cơ sở dữ liệu, xây dựng cơ chế ghi dự phòng `.jsonl` kèm tác vụ phát lại định kỳ `PendingImportJob` khi cơ sở dữ liệu gián đoạn, cung cấp REST API chỉ đọc có khóa `X-API-Key` (hỗ trợ bật TLS qua keystore PKCS12) cho hệ thống huấn luyện AI và đóng gói dịch vụ `systemd` (`pve-log-server.service`) cho môi trường VPS Ubuntu 24.04.

## 3. Kết quả và đóng góp của phần AI

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

## 4. Hạn chế và hướng phát triển của hệ thống

Từ những giới hạn kỹ thuật đã chỉ ra ở Mục `5.4.2`, hệ thống được định hướng phát triển theo bốn bước tiếp theo:
1. **Hợp nhất đường ống huấn luyện lại Bot AI trên lõi vật lý `HEAD` và kích hoạt cổng `.srf`:** Chuẩn hóa bộ trích xuất đặc trưng theo tọa độ tương đối so với mặt sàn (`y - MIN_Y`), bổ sung các đặc trưng thể lực `staminaPercent` và trạng thái `Slide` / `AttackServe`, huấn luyện lại mô hình `Random Forest` từ dữ liệu tái diễn trên lõi C++20 mới và xuất ra định dạng nhị phân `.srf` nạp qua `Sim_LoadAiModelFromMemory`.
2. **Đồng bộ cổng tiếp nhận HTTPS REST API và hạt giống tái diễn tất định:** Bổ sung endpoint `POST /api/v1/logs` đứng sau Nginx TLS cổng `443` trên VPS, mở rộng bảng kiểm tra mã `Action` phía Server, hoàn thiện hàng đợi lưu đĩa có thử lại theo cấp số nhân phía Unity và thống nhất cố định hạt giống ngẫu nhiên của trận đấu để bảo đảm tái diễn không đầu khớp tuyệt đối mọi nhánh xác suất `Shank`.
3. **Mở rộng thể thức thi đấu đội hình `3v3` đầy đủ trên lõi ECS:** Kích hoạt các khe thực thể đồng đội đã được cấp phát sẵn trong `GameConfig::Entity` (`1, 2` và `4, 5`) để phối hợp chuyên môn hóa ba vị trí Phụ công chắn bóng (`MB`), Chuyền hai (`Se`) và Chủ công biên (`WS`) trong cùng một pha bóng.
4. **Phát triển chế độ thi đấu đối kháng trực tuyến thời gian thực (*Online Multiplayer*):** Tận dụng đặc tính tất định và kích thước bản chụp gọn nhẹ của lõi C++20 ECS để tiến tới mô hình đồng bộ đầu vào có quay lui (*Rollback Netcode*) cho phép hai người chơi thi đấu trực tiếp qua mạng với độ trễ thấp.

---

# TÀI LIỆU THAM KHẢO

`[1]` D. A. Pomerleau, "Efficient Training of Artificial Neural Networks for Autonomous Navigation," *Neural Computation*, vol. 3, no. 1, pp. 88–97, 1991.

`[2]` S. Ross, G. J. Gordon, and D. Bagnell, "A Reduction of Imitation Learning and Structured Prediction to No-Regret Online Learning," in *Proceedings of the Fourteenth International Conference on Artificial Intelligence and Statistics (AISTATS)*, PMLR, vol. 15, pp. 627–635, 2011.

`[3]` P. Briggs and L. Torczon, "An Efficient Representation for Sparse Sets," *ACM Letters on Programming Languages and Systems (LOPLAS)*, vol. 2, no. 1–4, pp. 59–69, 1993.

`[4]` Microsoft Corporation, "Platform Invoke (P/Invoke) and Type Marshaling — .NET Documentation," *Microsoft Learn*. Địa chỉ truy cập: https://learn.microsoft.com/en-us/dotnet/standard/native-interop/pinvoke

`[5]` W. Eddy (Ed.), "Transmission Control Protocol (TCP)," *Internet Engineering Task Force (IETF)*, RFC 9293, Aug. 2022. Địa chỉ truy cập: https://www.rfc-editor.org/rfc/rfc9293

`[6]` R. Fielding, M. Nottingham, and J. Reschke (Eds.), "HTTP Semantics," *Internet Engineering Task Force (IETF)*, RFC 9110, Jun. 2022. Địa chỉ truy cập: https://www.rfc-editor.org/rfc/rfc9110

`[7]` MongoDB, Inc., "Unique and Compound Indexes — MongoDB Manual 8.0," *MongoDB Documentation*. Địa chỉ truy cập: https://www.mongodb.com/docs/v8.0/core/indexes/

---

# PHỤ LỤC

## Phụ lục A. Tài liệu kỹ thuật và kiểm thử phần Game

### A.1. Danh mục các hàm xuất Hợp đồng giao diện nhị phân C (`C-ABI`)

Các hàm liên kết `extern "C"` chính được xuất từ thư viện gốc `SpikeCrossCore` (`core-os-lib/Source/Simulation/Public/SimulationApi.h` và `SpikeNativeApi.h`) sang tầng C# `SpikeNativeBridge.cs`:

- `void Sim_Init()` / `void Sim_Shutdown()`: Khởi tạo và giải phóng thể hiện `SimulationRuntime` quản lý trạng thái trận đấu.
- `void Sim_Reset()`: Đưa điểm số, thể lực, trạng thái pha bóng và vị trí các thực thể về cấu hình đầu trận.
- `void Sim_SetPlayerStats(int atk, int def, int speed, int jump)` và `void Sim_SetBotStats(int atk, int def, int speed, int jump)`: Áp dụng `4` chỉ số thực chiến từ hồ sơ cầu thủ `SpikeMetaSession` hoặc cấu hình màn chơi PvE/PvP xuống `CharacterStatStorage`.
- `void Sim_SetTargetScore(int score)`: Thiết lập ngưỡng điểm thắng của trận đấu (`11` điểm cho các trận chiến dịch Meta, `15` điểm cho chế độ đấu tự do).
- `void Get_data(const Input* input, NativeSimData* outData)`: Tiến hành một Nhịp mô phỏng `60 Hz` với gói đầu vào `36 B` và ghi Bản chụp trạng thái `4772 B` sang vùng nhớ của Unity.
- `SimAttackServeConfig* Sim_GetAttackServeConfigPtr()`: Trả con trỏ trực tiếp tới cấu trúc tham số giao bóng tấn công trong RAM C++ để đồng bộ đường dự báo quỹ đạo `48` chấm và tinh chỉnh trực tiếp từ Unity Inspector.

### A.2. Bảng mã hành động mô phỏng (`SimActionType`)

Danh mục các mã hành động sử dụng xuyên suốt giữa `SpikeInputAdapter.cs`, `CharacterIntent` trong C++20 và đề xuất chuẩn hóa cho trường `Action` của giao thức nhật ký trận đấu:

| Mã số | Định danh C++ / C# | Vai trò trong mô phỏng | Ghi chú đối chiếu hợp đồng Server |
|---|---|---|---|
| `0` | `None` | Không phát lệnh hành động mới trong nhịp hiện tại | Đã có trong báo cáo Server |
| `1` | `Bump` | Đỡ bóng bước một / giữ nạp giao bóng tấn công khi `stateFrame == 0` | Đã có trong báo cáo Server |
| `2` | `Set` | Chuyền hai dựng bóng bổng | Đã có trong báo cáo Server |
| `3` | `Jump` | Bật nhảy hai pha từ mặt đất | Đã có trong báo cáo Server |
| `4` | `Serve` | Phát bóng cơ bản khi `stateFrame == 0` | Cần bổ sung vào danh sách hợp lệ phía Server |
| `5` | `SpikeLight` | Đập bóng nhẹ / bỏ nhỏ trên không (yêu cầu độ cao `>= 80%`) | Cần bổ sung (Server hiện mới có nhãn `"Spike"` chung) |
| `6` | `SpikeMedium` | Đập bóng tiêu chuẩn trên không (yêu cầu độ cao `>= 80%`) | Cần bổ sung vào danh sách hợp lệ phía Server |
| `7` | `SpikeStrong` | Đập bóng uy lực góc gắt trên không (yêu cầu độ cao `>= 80%`) | Cần bổ sung vào danh sách hợp lệ phía Server |
| `8..12` | `Slide` và mã điều khiển phụ | Bay người cứu bóng `2` pha (`750 ms`, `0` thể lực, `0%` đỡ văng) | Cần bổ sung `"Slide"` vào danh sách hợp lệ phía Server |
| `13` | `PrepareAttackServe` | Giai đoạn đang giữ nút `Bump` quét quỹ đạo tung bóng giao tấn công | Cần bổ sung hoặc quy ước ánh xạ khi ghi nhật ký |
| `14` | `LaunchAttackServe` | Giai đoạn nhả nút `Bump` tung bóng sống lên không để lấy đà nhảy phát | Cần bổ sung hoặc quy ước ánh xạ khi ghi nhật ký |

## Phụ lục B. Giao thức, dữ liệu và triển khai phần Server

### B.1. Tóm tắt cấu hình chỉ mục MongoDB 8.0.38 (theo tài liệu nhánh Server)

Các lệnh khởi tạo chỉ mục bảo đảm tính lũy đẳng và hiệu năng truy vấn trên cơ sở dữ liệu MongoDB:

```javascript
db.matches.createIndex({ match_id: 1 }, { unique: true });
db.matches.createIndex({ created_at: -1 });
db.matches.createIndex({ status: 1 });
db.frames.createIndex({ match_id: 1, frame: 1 }, { unique: true });
```

### B.2. Danh mục tham số cấu hình chính của dịch vụ Server (`application.properties`)

- `server.port` (mặc định `9000`): Cổng TCP nhận nhật ký có tiền tố độ dài `4` byte big-endian (giới hạn `10 MiB`).
- `server.maxConcurrentClients` (cấu hình mẫu `20`): Số lượng kết nối trình khách đồng thời tối đa (nhóm luồng cấp phát `maxConcurrentClients + 5`).
- `mongo.uri`, `mongo.database`: Cấu hình kết nối tới dịch vụ MongoDB 8.0.38 nội bộ `127.0.0.1:27017`.
- `import.retry.enabled`, `initialDelaySeconds`, `intervalSeconds`, `minAgeSeconds`: Tham số điều khiển tác vụ nền `PendingImportJob` phát lại các tệp dự phòng `.jsonl`.
- `api.keys`, `api.port`, `api.bindAddress`, `api.maxPageSize`, `api.threads`: Cấu hình dịch vụ REST API chỉ đọc cho nhóm AI (tự động tắt API nếu khóa cấu hình ngắn hơn `16` ký tự).
- `api.tls.keystore`, `api.tls.keystorePassword`: Cấu hình bật HTTPS bằng keystore định dạng PKCS12.

## Phụ lục C. Cấu hình và kết quả thực nghiệm phần AI

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

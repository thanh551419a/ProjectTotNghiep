# BÁO CÁO KIỂM TOÁN GIAO THỨC CLIENT – SERVER VÀ ĐÁNH GIÁ TÀI LIỆU PHẦN SERVER

**Đề tài:** Xây dựng game bóng chuyền 2D tích hợp bot AI học từ hành vi người chơi  
**Phạm vi kiểm toán:** Đối chiếu hiện trạng mã nguồn Game Client (`Unity 6 C#` & `C++20 Simulation Core`), hợp đồng dữ liệu JSON mục tiêu (`Start`, `Action`, `End`) và tài liệu báo cáo phần Server (`Tài liệu/Tài liệu viết báo cáo/BaoCaoDoAn.md`, `MUC_LUC_DO_AN_TOT_NGHIEP.md`).  
**Nguyên tắc thực hiện:** Chỉ dựa trên bằng chứng xác minh trực tiếp từ mã nguồn và tài liệu đã cung cấp; tuyệt đối không tự suy diễn kết quả kiểm thử, không thay đổi lược đồ JSON mục tiêu và không sửa mã nguồn.

---

## 1. Hợp đồng dữ liệu JSON mục tiêu dùng làm chuẩn đối chiếu

Ba cấu trúc gói tin mục tiêu giữa Game Client và Server thu thập log hành vi người chơi bao gồm:

1. **Gói `Start` (khởi tạo trận đấu — 1 gói/trận):**
   - Các trường bao ngoài (envelope): `"TypeMsg": "Start"`, `"user_id"` (chuỗi), `"match_id"` (chuỗi), `"Data"` (đối tượng).
   - Nội dung `Data`: `"Player": { "atk", "def", "speed", "jump" }` và `"Bot": { "atk", "def", "speed", "jump" }`.
2. **Gói `Action` (ghi nhận thao tác theo lô khung hình — gửi định kỳ trong trận):**
   - Các trường bao ngoài: `"TypeMsg": "Action"`, `"user_id"` (chuỗi), `"match_id"` (chuỗi), `"Data"` (mảng các khung hình).
   - Mỗi phần tử trong `Data`: `{ "Frame": <số nguyên dương>, "Player": { "Action": "...", "Move": "None"|"Left"|"Right" }, "Bot": { "Action": "...", "Move": "None"|"Left"|"Right" } }`.
3. **Gói `End` (kết thúc trận đấu — 1 gói/trận):**
   - Các trường bao ngoài: `"TypeMsg": "End"`, `"user_id"` (chuỗi), `"match_id"` (chuỗi), `"Data": { "Player": { "score": <int> }, "Bot": { "score": <int> } }`.

---

## 2. Xác định giao thức truyền nhận thực tế đang được cài đặt phía Unity C#

Qua rà soát toàn bộ cây mã nguồn `presentation layer/TheSpike/My project/Assets/` và toàn bộ 12 tệp cảnh `.unity` trong `ProjectSettings/EditorBuildSettings.asset`, phía Game Client hiện tồn tại **hai lớp mạng độc lập**, và **cả hai đều chưa được gắn (unattached) vào bất kỳ `GameObject` nào trong các Scene hay Prefab đang đóng gói**:

### 2.1. Lớp thử nghiệm nhị phân cũ: `Assets/NetworkClient.cs`
- **Giao thức:** `System.Net.Sockets.TcpClient` kết nối cứng tới `127.0.0.1:3636` (`serverIp = "127.0.0.1"`, `serverPort = 3636`, `NoDelay = true`).
- **Chức năng thực tế:** Chỉ có luồng **nhận dữ liệu nhị phân một chiều** (`ReceiveLoop` đọc khung cố định `64 byte = 8 thực thể × 2 float (posX, posY)` để nội suy vị trí hiển thị). Lớp này **không có logic gửi dữ liệu**, không tuần tự hóa JSON và không liên quan đến giao thức thu thập log `Start / Action / End` ở cổng TCP `9000`.

### 2.2. Lớp gửi nhật ký pha bóng hiện có: `Assets/Scripts/Network/MatchRallyLogClient.cs`
- **Trạng thái kích hoạt mặc định:** Đang **tắt** cả ở biến cấu hình script (`enableServerLogging = false`) lẫn tệp cấu hình `Assets/StreamingAssets/server_log_config.json`:
  ```json
  {
    "enabled": false,
    "baseUrl": "https://your-vps-domain.com",
    "gameId": "the_spike_cross",
    "timeoutSeconds": 8,
    "logEveryTick": false
  }
  ```
- **Giao thức tầng giao vận và ứng dụng thực tế:** Sử dụng **`UnityEngine.Networking.UnityWebRequest` qua HTTP/HTTPS `POST`** (`Content-Type: application/json`, mã hóa UTF-8 bằng `UnityEngine.JsonUtility.ToJson`), **không phải Raw TCP cổng `9000` kèm tiền tố độ dài 4 byte big-endian** như mô tả trong báo cáo Server.
- **Hai endpoint đang được gọi trong mã C#:**
  1. `POST {baseUrl}/api/matches/start`
  2. `POST {baseUrl}/api/matches/{match_id}/rallies`

---

## 3. Đối chiếu chi tiết giữa Implementation C# hiện tại, Hợp đồng JSON mục tiêu và Báo cáo Server

**Bảng 3.1. Ma trận đối chiếu kỹ thuật giữa C# hiện tại, Hợp đồng JSON mục tiêu và Tài liệu Server**

| Hạng mục kỹ thuật | Hiện trạng C# (`MatchRallyLogClient.cs`) | Hợp đồng JSON mục tiêu & Báo cáo Server (`BaoCaoDoAn.md`) | Kết luận đối chiếu |
|---|---|---|---|
| **Giao thức truyền tải** | HTTP/HTTPS `POST` qua `UnityWebRequest` (`timeoutSeconds = 8`). | Raw TCP cổng `9000`, đóng khung `[4-byte big-endian length][UTF-8 JSON]`, phản hồi 1 dòng văn bản (`OK`, `DUPLICATE`, `OK_PENDING`, `ERR_SIZE`, `ERR_FORMAT`). | **Không tương thích hoàn toàn** ở cả tầng giao vận và đóng khung bản tin. |
| **Cấu trúc bao ngoài (Envelope)** | Không có `TypeMsg`, không có `user_id`. Phân biệt loại bản tin dựa vào URL HTTP (`/start` và `/rallies`). | Mọi gói bắt buộc có `TypeMsg` (`Start` / `Action` / `End`), `user_id`, `match_id`, `Data`. | **Lệch schema hoàn toàn** (`Server` sẽ trả `ERR_FORMAT` theo kịch bản `T08`). |
| **Gói `Start`** | Gửi `{ game_id, app_version, platform, started_at_ms }`. **Không gửi** chỉ số nhân vật của `Player` và `Bot`. | `Data` chứa `Player: { atk, def, speed, jump }` và `Bot: { atk, def, speed, jump }`. | **Thiếu toàn bộ dữ liệu chỉ số trận đấu** trong C# hiện tại. |
| **Gói `Action` & Gom lô (Frame Batching)** | Gom theo **từng pha bóng hoàn chỉnh (rally)** khi `ball.stateFrame` chuyển từ `Alive (-1)` sang `PostPointBounce (>0)`. Mặc định `DeltaChangesOnly` (chỉ ghi các tick có thay đổi trạng thái hoặc tick đầu pha bóng, không ghi dày từng frame). | Gom theo **cửa sổ cố định khoảng 10 frame liên tiếp mỗi gói** (~500 gói cho trận ~5.000 frame), ghi đủ trạng thái `Action` và `Move` ở từng `Frame`. | **Khác biệt cơ chế batching và mật độ mẫu**: C# gửi thưa theo sự kiện mỗi hết 1 điểm; hợp đồng mục tiêu gửi dày theo lô ~10 frame. |
| **Ánh xạ trường `Action` và `Move`** | Gộp chung di chuyển và hành động vào **một chuỗi duy nhất** (`player_event`, `bot_event`) dựa trên `FinalIntent` và `moveX` (nếu không có `FinalIntent` mới xét `MoveLeft`/`MoveRight`, làm mất thông tin vừa di chuyển vừa đánh bóng trong cùng một tick). Dùng tên `"MoveLeft"`, `"MoveRight"`, `"SpikeLight"`, `"SpikeMedium"`, `"SpikeStrong"`, `"Slide"`, `"PrepareAttackServe"`, `"LaunchAttackServe"`. | Tách rõ **hai trường độc lập** trong mỗi thực thể: `"Action"` và `"Move"` (`"None"`, `"Left"`, `"Right"`). Tuy nhiên, `BaoCaoDoAn.md` mục `3.2.1` chỉ liệt kê `Action` hợp lệ gồm `Jump, Bump, Set, Spike, Serve [và None nếu có]`. | **Lệch cả hai phía**: (1) C# gộp mất trường `Move` khi có `Action`; (2) Tập giá trị `Action` của Server thiếu các hành động thực tế của lõi C++ (`None`, `Slide`, `SpikeLight`, `SpikeMedium`, `SpikeStrong`, `PrepareAttackServe`, `LaunchAttackServe`, `Feint`, `Block`). |
| **Gói `End`** | **Chưa được cài đặt** (không có DTO, không có hàm gửi điểm số cuối trận khi trận đấu kết thúc hoặc khi người chơi rời trận). | Gửi 1 gói `TypeMsg = "End"` chứa `Player.score` và `Bot.score`, chuyển trạng thái trận sang `ended`. | **Thiếu hoàn toàn** ở phía C#. |
| **Quản lý và khởi tạo `match_id`** | Client **không tự sinh `match_id`** mà chờ phản hồi HTTP từ `POST /api/matches/start` (`StartMatchResponseDto.match_id`) rồi mới gắn vào các gói rally tiếp theo. | Báo cáo Server (`FR-S5`, mục `3.2.3`, `4.2.3`, `T14`) thiết kế upsert chịu được **gói đến đảo thứ tự** (*"`End` trước `Action`, `Action` trước `Start` vẫn phải được lưu"*). | **Mâu thuẫn kiến trúc**: Nếu Server cấp `match_id` ở gói `Start` thì Client không thể gửi `Action`/`End` trước khi `Start` hoàn tất. Muốn chịu được đảo thứ tự, **Client phải tự sinh `match_id` duy nhất toàn cục** (ví dụ UUIDv4 hoặc ULID) ngay khi bắt đầu trận. |
| **Vòng đời kết nối (Connection Lifecycle)** | Mỗi request `UnityWebRequest` là một giao dịch HTTP độc lập (tận dụng connection keep-alive của tầng HTTP). Khi `OnDestroy`, nếu Coroutine bị hủy thì toàn bộ hàng đợi trong RAM bị mất. | Báo cáo Server mục `4.2.1` đề xuất **mở một kết nối TCP riêng cho từng gói rồi đóng ngay**, tương đương **~502 kết nối TCP cho một trận ~83 giây** (~6 lần bắt tay TCP/giây/client). | Mô hình 502 kết nối TCP/trận trong báo cáo Server gây lãng phí bắt tay 3 bước, dễ trễ mạng di động và làm mất tính bảo toàn thứ tự tự nhiên của luồng TCP. |
| **Cơ chế ACK, Retry và Chống trùng** | C# kiểm tra `req.result == Success` khi gọi `/start`; nếu `/start` lỗi thì đặt `matchStartFailed = true` và **xóa trắng toàn bộ hàng đợi** (`pendingRallyQueue.Clear()`). Khi gửi `/rallies`, phần tử bị `Dequeue()` **trước** khi gọi `SendWebRequest()`, **không đọc nội dung phản hồi ACK, không retry khi lỗi mạng và không lưu đệm xuống đĩa**. | Server chỉ định cơ chế phân phối *at-least-once*: Client phải đọc mã phản hồi (`OK`, `DUPLICATE`, `OK_PENDING`, `ERR_SIZE`, `ERR_FORMAT`) và tự gửi lại khi mất phản hồi; Server chống trùng bằng chỉ mục duy nhất MongoDB `matches(match_id)` và `frames(match_id, frame)` với `ordered = false`. | Phía Server đã thiết kế đúng hướng idempotent ở tầng cơ sở dữ liệu, nhưng **phía C# hiện tại hoàn toàn chưa có cơ chế đọc ACK, lưu tạm hay retry** (*at-most-once*, mất mạng là mất hẳn dữ liệu). |

---

## 4. So sánh Raw TCP (Giao thức tự định nghĩa) và HTTPS API cho bài toán thu thập log

Đặc thù nghiệp vụ của đề tài là **tải lên nhật ký thao tác một chiều, không đồng bộ thời gian thực với vòng lặp mô phỏng** (vòng lặp mô phỏng `60 Hz` chạy hoàn toàn cục bộ trong thư viện native `SpikeCrossCore.dll` / `libSpikeCrossCore.so`; Server không trả trạng thái điều khiển trận đấu về Client).

**Bảng 4.1. Phân tích so sánh Raw TCP (4-byte Big-Endian Length + JSON) và HTTPS REST API**

| Tiêu chí đánh giá | Raw TCP + Tiền tố 4 byte độ dài (Theo báo cáo Server hiện tại) | HTTPS REST API (`POST` JSON lô khung hình qua TLS) |
|---|---|---|
| **1. Hiệu năng & Chi phí truyền tải** | • Nếu giữ **1 kết nối TCP suốt trận** (`TCP_NODELAY` hoặc gom lô): chi phí header rất nhỏ (4 byte tầng ứng dụng/gói), thông lượng cao.<br>• Tuy nhiên, nếu dùng mô hình **1 kết nối TCP cho mỗi gói** như mục `4.2.1` của báo cáo Server (~502 kết nối/trận): tốn **502 lần bắt tay 3 bước (`SYN`/`SYN-ACK`/`ACK`) + 502 lần đóng (`FIN`/`TIME_WAIT`)**, độ trễ trên mạng 4G/5G cao hơn đáng kể so với HTTP Keep-Alive. | • Gửi lô `50–60 frame/gói` (1 gói/giây) hoặc `1 pha bóng/gói` qua **HTTPS Keep-Alive (HTTP/1.1 hoặc HTTP/2)** chỉ cần bắt tay TLS **1 lần duy nhất đầu trận**.<br>• Có thể bật nén `gzip` cho mảng JSON lặp cấu trúc (`Player`/`Bot`/`Action`/`Move`), giảm 70–85% băng thông so với JSON thuần qua Raw TCP. |
| **2. Độ phức tạp triển khai & Bảo trì** | • Phải tự quản lý `TcpClient`/`NetworkStream` trên luồng nền trong C#, tự đóng khung big-endian 4 byte, tự xử lý đọc từng phần (`readFully`), timeout socket, tách dòng mã phản hồi, đóng mở kết nối khi chuyển cảnh hoặc khi ứng dụng Android vào nền (`OnApplicationPause`).<br>• Khó gỡ lỗi bằng công cụ chuẩn (phải dùng `Wireshark`/`tcpdump` hoặc script riêng). | • Tận dụng trực tiếp `UnityWebRequest` (tích hợp sẵn trong Unity 6, chạy bất đồng bộ an toàn với vòng đời MonoBehaviour và IL2CPP) và máy chủ HTTP sẵn có ở phía Java/Reverse Proxy (`Nginx`/`Caddy`).<br>• Chuẩn hóa mã trạng thái HTTP (`200 OK`, `202 Accepted`, `400 Bad Request`, `401 Unauthorized`, `413 Payload Too Large`, `429 Too Many Requests`), dễ kiểm thử bằng `curl`/Postman. |
| **3. Tính bảo mật** | • **Rất yếu ở thiết kế hiện tại**: Báo cáo Server mục `5.4` thừa nhận cổng TCP `9000` **không có TLS và không có xác thực**. Dữ liệu và `user_id` truyền dạng văn bản rõ (plaintext); bất kỳ ai biết IP VPS và cổng `9000` đều có thể bơm gói giả làm bẩn tập dữ liệu huấn luyện AI hoặc gửi gói khai báo `10 MiB` trên 25 luồng đồng thời gây tràn bộ nhớ JVM (`-Xmx512m`). | • **Bảo mật chuẩn công nghiệp**: Mã hóa đường truyền đầu-cuối bằng TLS 1.2/1.3 (chống nghe lén và giả mạo gói trên Wi-Fi công cộng); hỗ trợ xác thực nhẹ bằng `Authorization` / `X-Client-Token`, giới hạn kích thước body (`client_max_body_size`) và giới hạn tốc độ (`rate-limit`) ngay tại tầng Reverse Proxy trước khi chạm tới JVM `512 MB`. |
| **4. Độ tin cậy (Reliability)** | • Đảm bảo thứ tự byte trong phạm vi **một kết nối**, nhưng khi mở kết nối mới cho từng gói thì các gói hoàn toàn có thể đến Server **đảo thứ tự** (đúng như kịch bản `T14` mà nhóm Server phải xử lý).<br>• Dễ bị tường lửa mạng trường học, doanh nghiệp hoặc trạm phát sóng di động cắt kết nối ở cổng lạ (`9000`). | • Mọi request là một đơn vị giao dịch độc lập, kết hợp hoàn hảo với thiết kế **idempotent upsert** theo `(match_id, frame)` của MongoDB.<br>• Đi qua cổng chuẩn `443`, không bị chặn bởi tường lửa doanh nghiệp, NAT nhà mạng di động hay proxy HTTP. |
| **5. Khả năng mở rộng (Scalability)** | • Mô hình `ServerSocket` + Thread Pool cố định (25 luồng) gắn chặt trạng thái đọc socket với luồng hệ điều hành; không thể đặt sau các dịch vụ CDN/WAF HTTP phổ thông hoặc cân bằng tải tầng 7 theo đường dẫn. | • Hoàn toàn phi trạng thái (stateless) giữa các gói `Start` / `Action` / `End`; dễ dàng đặt sau `Nginx`, Cloudflare WAF, cân bằng tải HTTP hoặc mở rộng ngang nhiều tiến trình Java phía sau mà không đổi mã Client. |
| **6. Tương thích triển khai trên Android** | • Trên Android (IL2CPP + mạng di động chuyển vùng Wi-Fi ↔ 4G/5G), socket TCP thô ở cổng `9000` dễ rơi vào trạng thái *half-open* khi thiết bị khóa màn hình hoặc đổi IP, đòi hỏi tự viết cơ chế heartbeat và hủy luồng nền để tránh treo ứng dụng khi thoát. | • **Tương thích tối ưu với Android**: `UnityWebRequest` dùng stack mạng gốc của hệ điều hành Android (`HttpURLConnection`/`OkHttp`), tuân thủ mặc định chính sách bảo mật mạng của Android 9+ (*Cleartext Traffic Disabled by default* — vốn chặn HTTP thường nhưng cho phép HTTPS cổng `443` mà không cần nới lỏng `network_security_config.xml`). |

---

## 5. Đề xuất giao thức phù hợp nhất cho giai đoạn phát hành đầu tiên (Initial Public Release)

### 5.1. Kiến nghị kiến trúc: Lựa chọn **HTTPS REST API (Cổng `443`, giữ nguyên 100% hợp đồng JSON `Start` / `Action` / `End`)**

Cho bản phát hành công khai đầu tiên trên Android và Windows, **HTTPS API** là phương án vượt trội và an toàn hơn hẳn so với Raw TCP cổng `9000`, vì các lý do kỹ thuật xác thực sau:

1. **Khớp tự nhiên với bản chất tải dữ liệu bất đồng bộ (Telemetry/Replay Ingestion):** Server trong đề tài chỉ thu thập nhật ký thao tác để phục vụ huấn luyện AI offline, không điều khiển đồng bộ khung hình thời gian thực (`60 Hz`). Độ trễ vài chục mili-giây của HTTP Keep-Alive không ảnh hưởng tới trải nghiệm gameplay, trong khi độ tin cậy xuyên tường lửa và mạng di động Android quan trọng hơn nhiều.
2. **Giải quyết triệt để lỗ hổng bảo mật và cạn kiệt RAM trên VPS `2 GB`:** Đặt `Nginx` hoặc `Caddy` làm Reverse Proxy HTTPS cổng `443` phía trước dịch vụ Java giúp có ngay TLS tự động (Let's Encrypt), giới hạn kích thước gói (ví dụ `256 KB` thay vì `10 MiB` nguy hiểm hiện tại), chống lũ kết nối (`rate-limiting`) và xác thực khóa API mà không tốn bộ nhớ Heap `-Xmx512m` của Java.
3. **Tận dụng tối đa hạ tầng sẵn có của cả hai nhóm:**
   - Phía Unity C# đã có sẵn khung `UnityWebRequest` + hàng đợi bất đồng bộ trong `MatchRallyLogClient.cs` (chỉ cần cập nhật DTO đúng theo 3 gói JSON mục tiêu `Start`/`Action`/`End`, tự sinh `match_id` UUIDv4 ở Client, gom lô theo cửa sổ `10–60 frame`, bổ sung gói `End` và retry với backoff).
   - Phía Server Java đã nhúng sẵn `com.sun.net.httpserver` (đang dùng cho `ApiServer` của nhóm AI theo mục `2.2.3.a` và `4.2.1` của `BaoCaoDoAn.md`), nên việc mở thêm một endpoint `POST /api/v1/logs` gọi trực tiếp vào cùng lớp `ClientHandler` / `MatchRepository` hiện có là rất gọn nhẹ, giữ nguyên 100% schema JSON (`TypeMsg`, `user_id`, `match_id`, `Data`), chỉ mục MongoDB và cơ chế ghi dự phòng `SpoolWriter` / `PendingImportJob`.

### 5.2. Phương án dự phòng (Nếu nhóm Server bắt buộc khóa cứng Raw TCP cổng `9000` để bảo vệ kịp tiến độ)
Trong trường hợp nhóm Server không kịp mở cổng nhận HTTPS trước hạn nộp đồ án và bắt buộc dùng Raw TCP cổng `9000`:
- Phải chuyển từ mô hình *"502 kết nối TCP rời rạc mỗi trận"* sang **1 kết nối TCP bền vững cho mỗi trận đấu** (kèm tự động kết nối lại khi đứt mạng và hàng đợi gửi trên luồng nền có timeout rõ ràng), đồng thời hạ giới hạn kích thước gói tối đa trên Server từ `10 MiB` xuống `<= 256 KiB` để bảo vệ JVM `-Xmx512m`.
- Mọi hạn chế về việc thiếu TLS và thiếu xác thực trên cổng `9000` phải được ghi nhận trung thực là giới hạn phạm vi thử nghiệm nội bộ, không khuyến nghị phát hành công khai qua Internet chưa mã hóa.

---

## 6. Danh mục các nội dung sai, mâu thuẫn, thiếu căn cứ hoặc bỏ trống trong Báo cáo Server & Mục lục tổng

Qua kiểm toán chéo giữa `MUC_LUC_DO_AN_TOT_NGHIEP.md`, `BaoCaoDoAn.md` (cùng 13 hình ảnh trích xuất `BaoCaoDoAn_image_0001..0013.png`) và mã nguồn thực tế của Game, phát hiện **5 nhóm vấn đề nghiêm trọng** sau:

### 6.1. Mâu thuẫn trực tiếp giữa Mục lục đồ án tổng và Báo cáo Server về công nghệ lưu trữ
- Trong `MUC_LUC_DO_AN_TOT_NGHIEP.md`:
  - Mục `2.2.3` ghi: *"Java, **MySQL** và môi trường triển khai"*.
  - Mục `4.2.3` ghi: *"Xử lý tiếp nhận, **lưu CSV và nhập MySQL**"*.
- Trong `BaoCaoDoAn.md`:
  - Mục `2.2.3`, `4.2.2`, `4.2.3` và `Phụ lục B.3` mô tả hệ thống sử dụng **MongoDB 8.0.38** (hai collection BSON `matches` và `frames`) kết hợp tệp dự phòng định dạng **JSON Lines (`.jsonl`)**, hoàn toàn không sử dụng MySQL hay tệp CSV.

### 6.2. Tập giá trị hợp lệ của trường `Action` không khớp với lõi mô phỏng C++
- Mục `3.2.1` (`BaoCaoDoAn.md`, dòng 134) quy định: *"Trong đó `Action` nhận giá trị `Jump`, `Bump`, `Set`, `Spike`, `Serve` `[và None nếu có]`, `Move` nhận `None`, `Left`, `Right`"*, đồng thời kịch bản `T09` (Bảng 5.1) quy định: *"`Action` hoặc `Move` ngoài danh sách hợp lệ -> trả `ERR_FORMAT`, không lưu"*.
- **Sai lệch thực tế:**
  1. Trong trận đấu `60 Hz` (~5.000 frame), ở đa số tuyệt đối các frame người chơi chỉ di chuyển hoặc đứng chờ mà không bấm kỹ năng (`FinalIntent::None = 0`). Nếu Server chưa chốt `"None"` là giá trị hợp lệ (hiện vẫn để dấu nhắc `[và None nếu có]`), **hơn 90% số frame thực tế sẽ bị từ chối với lỗi `ERR_FORMAT`**.
  2. Lõi C++ (`core-os-lib/Source/Gameplay/FinalIntent.h`) thực tế phát sinh 14 giá trị `FinalIntent`, bao gồm các hành động đang hoạt động trong gameplay chính thức: **`SpikeLight`**, **`SpikeMedium`**, **`SpikeStrong`**, **`Slide`**, **`PrepareAttackServe`**, **`LaunchAttackServe`** (cùng các enum mở rộng `Feint`, `Block`). Nếu bộ kiểm tra `FR-S3` của Server chỉ chấp nhận chuỗi `"Spike"` chung mà từ chối `"SpikeLight"`, `"SpikeMedium"`, `"SpikeStrong"`, `"Slide"`, `"PrepareAttackServe"`, `"LaunchAttackServe"`, thì dữ liệu thu về hoặc bị lỗi `ERR_FORMAT`, hoặc mất hoàn toàn nhãn phân biệt 3 mức lực đập bóng mà mô hình Random Forest của nhóm AI (`kClassNames` 9 lớp: `Bump, Jump, None, Serve, Set, Spike, SpikeLight, SpikeMedium, SpikeStrong`) bắt buộc phải học!

### 6.3. Thiếu hụt thông tin ngữ cảnh trong gói `Start` / `Action` để tái tạo trạng thái bằng Headless Simulation
- Mục `3.4.2` của `BaoCaoDoAn.md` viết: *"Nhóm AI lấy chuỗi frame của từng trận để tạo các cặp trạng thái - hành động phục vụ huấn luyện"*.
- Tuy nhiên, các gói `Start` và `Action` **chỉ ghi thao tác đầu vào (`Action`, `Move`) và 4 chỉ số (`atk, def, speed, jump`)**, hoàn toàn không ghi tọa độ bóng hay nhân vật. Muốn suy ra vector đặc trưng trạng thái (21 hoặc 27 đặc trưng của `MlFeaturesV1`/`V2`), nhóm AI bắt buộc phải phát lại (replay) chuỗi đầu vào đó qua bộ mô phỏng C++ Headless.
- Để phép phát lại tất định khớp 100% với trận thực tế trên máy người chơi, hợp đồng hiện tại đang **thiếu hoặc chưa làm rõ** các yếu tố sau:
  1. **Kiểu số của chỉ số nhân vật:** Gói mẫu `Start` dùng số nguyên nhỏ (`10, 5, 3, 2`), trong khi lõi C++ và `base_data.json` dùng `float` ở thang `20.0 .. 300.0` (ví dụ `110..205`). Cần xác nhận Server chấp nhận kiểu số thực (`double`/`Number` JSON) hay chỉ `int`.
  2. **Cấu hình môi trường vật lý và hỗ trợ điều khiển:** Phiên bản C++ hiện tại chịu ảnh hưởng trực tiếp của `multiplierReality` (`StreamingAssets/meta_config.json` đang đặt `2.0`, trong khi mặc định C++ khi không nạp file là `1.0`), cờ `enableSpikeAssist` (`WorldImpactIntentSystem` tự động dẫn hướng nhảy đón điểm ngọt cho `PLAYER`), phiên bản mã nguồn (`game_version`), đội giao bóng đầu trận (`servingTeam`) và `seed` ngẫu nhiên. Nếu không cố định hoặc truyền kèm các thông số này, quỹ đạo bóng khi phát lại trên Headless sẽ lệch hoàn toàn so với trận thực tế của người chơi.
  3. **Bản chất trường `Action` trong gói `Action`:** Chưa định nghĩa rõ `Action` ghi **nút người chơi nhấn ở tầng UI/Input** (`Input` thô trước khi kiểm tra luật) hay ghi **`FinalIntent` sau khi `PlayerInputSystem` lọc điều kiện độ cao nhảy 80% / hồi chiêu** (như `DatasetLogger.cpp` bên nhánh AI đang ghi `IntentStorage`).

### 6.4. Rủi ro kỹ thuật và mâu thuẫn nội tại trong thiết kế Server
1. **Rủi ro tràn bộ nhớ Heap (`OutOfMemoryError`):** Bảng `3.3` (`NFR-S2`) và mục `4.2.1` cho phép kích thước một gói tối đa **`10 MiB`**, trong khi `SocketServer` mở **`25` luồng đồng thời** (`maxConcurrentClients = 20 + 5`) nhưng JVM chỉ cấp **`-Xmx512m`** (Hình `B.4` — `BaoCaoDoAn_image_0012.png`). Một gói `Action` 10 frame thực tế chỉ nặng `~1,2 KB`; giới hạn `10 MiB` lớn gấp ~8.500 lần nhu cầu thật. Nếu 20–25 kết nối đồng thời gửi gói `10 MiB`, riêng mảng `byte[]` thô (`250 MiB`) cộng chuỗi `UTF-16 String` của Java (`500 MiB`) và cây đối tượng JSON sẽ vượt quá `512 MiB` Heap ngay lập tức.
2. **Không khớp giữa bảng mô tả cấu hình và ảnh tệp `application.properties`:**
   - Bảng `4.4` liệt kê tham số `mongo.database`, `api.bindAddress`, `api.threads`, `api.tls.keystore`, `api.tls.keystorePassword`.
   - Nhưng ảnh chụp `Phụ lục B.5` (`BaoCaoDoAn_image_0013.png`) lại nhúng tên database trực tiếp vào `mongo.uri=mongodb://<user>:******@localhost:27017/<ten_database>`, không có khóa `mongo.database` và không có cấu hình TLS, đồng thời `Phụ lục B.6` gọi `curl http://...` truyền thẳng `X-API-Key` qua HTTP không mã hóa (trái với khuyến nghị bật HTTPS ở mục `4.2.5`).
3. **Lược đồ `matches.end` trong MongoDB khác cấu trúc gói `End`:** Hình `4.3` (`BaoCaoDoAn_image_0006.png`) lưu `end: { player_score, bot_score }`, trong khi gói JSON `End` gửi `Data: { Player: { score }, Bot: { score } }`. Cần xác nhận API `GET /api/v1/matches/{match_id}` trả về cho nhóm AI theo tên trường nào.

### 6.5. Hàng loạt ô dữ liệu thực nghiệm và chú thích nháp chưa hoàn thiện trong `BaoCaoDoAn.md`
Tài liệu `BaoCaoDoAn.md` hiện vẫn còn **15 vị trí để trống hoặc ghi chú nháp nội bộ**, tuyệt đối không được chép sang báo cáo tổng như kết quả đã hoàn thành:
- Mục `3.2.1` (dòng 134): `"[và None nếu có]"`.
- Mục `3.2.1` (dòng 161): `"[điền số đo thật bằng db.stats()]"`.
- Mục `4.2.1` (dòng 263): `"[xác nhận với nhóm Game]"` về mô hình mở 502 kết nối TCP mỗi trận.
- Mục `4.2.3` (dòng 310): `"[xác nhận cách cài đặt]"` về cách tính lại `frame_count` khi nhận gói `End`.
- Bảng `4.4` (dòng 332): `"[tên khóa thực tế]"`.
- Mục `5.2.1` (dòng 359): `"[ghi cấu hình máy chạy client, mạng, phiên bản server, MongoDB 8.0.38, VPS 2 vCPU/2 GB]"`.
- **Bảng `5.1` (dòng 365–374):** Toàn bộ 10 kịch bản kiểm thử `T01–T10` đều đang để trống cột Kết quả thực tế là **`[điền]`**.
- **Mục `5.2.2` & Bảng `5.2` (dòng 378–391):** Toàn bộ 8 kịch bản `T11–T18` chưa có cột kết quả và để trống **`[điền số đo thật]`**.
- **Bảng `5.3` (dòng 399–406):** Toàn bộ 8 nhóm yêu cầu `FR-S1..FR-S10, NFR-S1` đang bỏ trống hoặc để **`[Đạt / Một phần / Chưa]`**.
- **Kết luận phần Server (dòng 412, 414):** Còn nguyên ghi chú nhắc nhở `"[Thêm 1–2 câu số liệu thật từ mục 5.2...]"` và `"[điều chỉnh theo trạng thái cuối cùng]"`.
- **Phụ lục `B.3`, `B.5`, `B.6`:** Còn nguyên `<ten_database>`, `<user>`, `<giá_trị>`, `<cổng_API>`, `<địa_chỉ_server>`.

---

## 7. Danh sách câu hỏi kỹ thuật cần nhóm Server xác nhận trước khi chốt tích hợp & nộp báo cáo cuối

1. **Danh sách enum `Action` hợp lệ trên Server:** Server đã cập nhật bộ kiểm tra `FR-S3` để chấp nhận đầy đủ các giá trị `None`, `SpikeLight`, `SpikeMedium`, `SpikeStrong`, `Slide`, `PrepareAttackServe`, `LaunchAttackServe` của lõi C++ chưa, hay hiện chỉ nhận 5 giá trị `Jump, Bump, Set, Spike, Serve`?
2. **Quy ước sinh `match_id`:** Xác nhận Client tự sinh `match_id` (UUIDv4/ULID, giới hạn độ dài và tập ký tự cụ thể của `FR-S3` là bao nhiêu?) để tương thích với cơ chế chịu gói đảo thứ tự (`FR-S5`).
3. **Kiểu dữ liệu chỉ số `atk, def, speed, jump` trong gói `Start`:** Server kiểm tra kiểu `int` hay `double/float`, và có giới hạn miền giá trị tối đa hay không (do chỉ số thực trong game nằm trong khoảng `20..300+`)?
4. **Khả năng mở cổng nhận HTTPS `POST` (hoặc Reverse Proxy `Nginx` -> HTTP nội bộ):** Nhóm Server có đồng ý tiếp nhận cùng payload JSON `Start / Action / End` qua HTTPS cho bản phát hành Android, hay giữ cứng Raw TCP cổng `9000` (và nếu giữ TCP thì Server có hỗ trợ đọc lặp nhiều gói trên **1 kết nối giữ suốt trận** hay tự đóng socket ngay sau gói đầu tiên)?
5. **Số liệu kiểm thử thực tế Chương 5 (`T01–T18`, `db.stats()`, RAM/CPU VPS) và cấu hình `application.properties` chính thức:** Đề nghị nhóm Server cung cấp log kiểm thử thật và điền đầy đủ Bảng `5.1`, `5.2`, `5.3` để đưa vào mục `5.2` của báo cáo đồ án tổng.

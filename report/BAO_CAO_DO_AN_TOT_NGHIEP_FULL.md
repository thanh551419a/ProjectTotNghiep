# HỌC VIỆN CÔNG NGHỆ BƯU CHÍNH VIỄN THÔNG — KHOA CÔNG NGHỆ THÔNG TIN

## ĐỒ ÁN TỐT NGHIỆP ĐẠI HỌC

**ĐỀ TÀI:** **XÂY DỰNG GAME BÓNG CHUYỀN 2D TÍCH HỢP BOT AI HỌC TỪ HÀNH VI NGƯỜI CHƠI**  
*(Bản thảo kỹ thuật phân hệ Lõi mô phỏng C++20 ECS, Hợp đồng C-ABI và Ứng dụng khách Unity 6 — quyển Word đầy đủ đặt tại `report/BAO_CAO_DO_AN_TOT_NGHIEP_SPIKE_CROSS.docx`)*

- **Giảng viên hướng dẫn:** `[MISSING: điền học hàm/học vị và họ tên GVHD]`
- **Sinh viên thực hiện:** `[MISSING: điền họ tên và MSSV 3 thành viên nhóm]`
- **Hệ đào tạo / Ngành:** Đại học chính quy — Công nghệ thông tin
- **Cơ sở thể thức:** Theo thông lệ trình bày đồ án tốt nghiệp Khoa CNTT – PTIT (`Tài liệu/Tài liệu viết báo cáo/knowledge/FRONT_MATTER_GUIDE.md`) và hồ sơ cộng đồng `.thesis/profile.md` (quy định chính thức của Khoa hoặc GVHD, nếu có, được ưu tiên).

---

## TÓM TẮT ĐỒ ÁN

Đồ án nghiên cứu và xây dựng kiến trúc trò chơi bóng chuyền đối kháng hai chiều (*The Spike Cross Remastered*) tách rời hoàn toàn luật thi đấu và động học vật lý khỏi vòng lặp dựng hình để cùng một lõi tính toán phục vụ được cả ứng dụng khách đa nền tảng lẫn môi trường mô phỏng không giao diện. Hiện vật trung tâm là thư viện Lõi mô phỏng C++20 vận hành theo nhịp cố định `60 Hz` (`16,67 ms`/nhịp), tổ chức dữ liệu theo Kiến trúc Thực thể – Thành phần – Hệ thống (ECS) dạng tập thưa kết hợp phân tách kho ý định ngắn hạn (`IntentStorage`) khỏi kho trạng thái có thẩm quyền (`ComponentStorage`).

Qua Hợp đồng giao diện nhị phân C (`C-ABI`, `#pragma pack(4)`), mỗi nhịp truyền gói đầu vào `36 byte` từ C# xuống C++ và xuất ngược bản chụp trạng thái `4.772 byte`. Ứng dụng khách Unity 6 kiểm tra và công bố bản chụp qua bảng dữ liệu hai bộ đệm `SimulationDataTable`, điều phối tuần tự các bộ tiêu thụ cập nhật nhân vật, máy quay Cinemachine, giao diện `12` cảnh song ngữ Việt – Anh, `3` màn hướng dẫn tương tác, tiến trình nhân vật lưu cục bộ nguyên tử, hiệu ứng hình ảnh và âm thanh đa kênh trên Windows `x86_64` cùng Android `arm64-v8a` (IL2CPP).

Kết quả kiểm thử được phân loại trung thực theo nguồn chứng cứ: khóa bố cục bộ nhớ `static_assert`, bốn bộ kiểm thử C++20 gốc, trình giải mã `.NET` độc lập `UnityDecoderHarness` và bộ kiểm thử Unity `P02`–`P05` là chứng cứ trực tiếp trong kho mã; các số đo trong hồ sơ triển khai ngày `06/12/2026` được gắn nhãn kết quả đã báo cáo. Phần dịch vụ máy chủ thu thập nhật ký trận đấu (`Start / Action / End`) và mô hình Bot học bắt chước (`Random Forest`) thuộc ranh giới liên kết với hai thành viên cùng nhóm, được phân tích hợp đồng tích hợp mà không quy kết là tính năng đã ghép nối trong bản dựng chính hiện hành.

**Từ khóa:** Kiến trúc ECS, mô phỏng tất định C++20, giao diện nhị phân C-ABI, Unity 6, bóng chuyền 2D, quỹ đạo parabol.

---

## MỞ ĐẦU

### 1. Lý do chọn đề tài

Trong trò chơi thể thao đối kháng hai chiều có nhịp pha bóng ngắn như bóng chuyền, việc gắn trực tiếp tính toán quỹ đạo, xét va chạm lưới và chấm điểm vào vòng lặp khung hình hiển thị (`MonoBehaviour`) gây ra ba trở ngại kỹ thuật: kết quả va chạm phụ thuộc biến thiên tốc độ khung hình trên thiết bị di động; chi phí khởi tạo bộ dựng hình cản trở chạy mô phỏng tốc độ cao không giao diện phục vụ kiểm thử tự động và học máy; và khó duy trì cùng một tập quy tắc vật lý giữa bản máy tính, bản di động Android cùng công cụ tái tạo dữ liệu. Tách toàn bộ mô phỏng trận đấu thành một thư viện C++20 tất định độc lập công cụ đồ họa là giải pháp phần mềm trực tiếp giải quyết đồng thời ba điểm nghẽn trên.

### 2. Mục tiêu, phạm vi và phương pháp thực hiện

- **Mục tiêu kỹ thuật:** (1) Xây dựng vòng lặp mô phỏng C++20 ECS `60 Hz` theo luồng một chiều `Input -> Intent -> Systems -> Components/State`; (2) Khóa chặt hợp đồng nhị phân `C-ABI` (`36 B / 156 B / 4772 B`) không sinh rác bộ nhớ mỗi nhịp; (3) Phát triển tầng trình diễn và tiến trình người chơi trên Unity 6 chỉ tiêu thụ trạng thái có thẩm quyền; (4) Thiết lập kiểm thử hợp đồng phân tầng và giao diện sẵn sàng tích hợp với phân hệ Server và Bot AI của nhóm.
- **Phạm vi và quy ước chứng cứ:** Trong tài liệu này, **đã cài đặt** chỉ các đường thực thi có mặt trực tiếp trong mã nguồn hiện tại (thi đấu `1v1` với Bot quy tắc cơ sở, `12` cảnh Unity, đóng gói Windows/Android); **đã báo cáo kiểm thử** chỉ các số liệu ghi nhận trong hồ sơ dự án chờ nhóm chạy đối chiếu lại; **định hướng tích hợp** chỉ phần kết nối máy chủ nhật ký và nạp mô hình học máy từ nhánh thành viên cùng nhóm. Các ký hiệu `px` là đơn vị mô phỏng (`80 px = 1,00 m`), `tick` là một nhịp mô phỏng `1/60 s`, và `[MISSING: ...]` đánh dấu thông tin cần nhóm tác giả điền hoặc xác nhận trước khi nộp.

---

# CHƯƠNG 1. TỔNG QUAN ĐỀ TÀI VÀ ĐỊNH HƯỚNG KIẾN TRÚC THƯ VIỆN MÔ PHỎNG ĐA MỤC TIÊU

## 1.1. Bài toán kỹ thuật

Một pha bóng trong trò chơi đối kháng phụ thuộc vào thứ tự nhận đầu vào, kiểm tra điều kiện thực hiện hành động, cập nhật quỹ đạo và xét luật. Nếu mỗi thành phần hiển thị tự thay đổi vị trí hoặc điểm số trong chu kỳ dựng hình, một sự kiện có thể bị xử lý theo những thứ tự khác nhau khi tốc độ dựng hình thay đổi. Dự án lựa chọn một nguồn có thẩm quyền cho trạng thái gameplay: lõi C++ nhận đầu vào đã chuẩn hóa, tạo ý định hành động, kiểm tra ý định theo trạng thái hiện thời rồi mới thay đổi các thành phần và trạng thái trận đấu. Unity gửi đầu vào và hiển thị kết quả; Unity không quyết định quỹ đạo, tính hợp lệ của cú đánh hoặc bên ghi điểm.

Yêu cầu tách biệt này còn xuất phát từ khả năng sử dụng lại. Lõi không đầu có thể chạy kiểm thử và thu thập dữ liệu mà không phải khởi tạo cảnh Unity. Mã C++ được đóng gói cho Windows và Android từ một tập nguồn mô phỏng. Việc dùng lại lõi cho máy chủ nhiều trận hoặc huấn luyện Bot là mục tiêu kiến trúc, nhưng năng lực vận hành nhiều trận đồng thời và hệ thống PvP máy chủ không được suy ra chỉ từ khả năng biên dịch thư viện.

Khung đề cương ngày 19/11/2026 nêu một số giá trị và mô-đun của nguyên mẫu cũ. Báo cáo này dùng hằng số, cấu trúc dữ liệu và đường thực thi của mã nguồn mới hơn. Chẳng hạn, tỷ lệ tọa độ hiện tại là **80 px/m**, không phải 100 px/m; `Get_data` dùng mảng tối đa tám mã nút, không nhận cấu trúc chứa `axisX`, `holdDuration` và `buttonsBitmask` như đề cương cũ.

## 1.2. Mục tiêu và phạm vi hiện thực

Mục tiêu kỹ thuật có thể kiểm tra trực tiếp trong kho mã là: (i) thực hiện một vòng lặp mô phỏng 60 Hz với ranh giới `Input → Intent → Systems → Components/State`; (ii) xuất bản chụp nhị phân có bố cục cố định sang C#; (iii) để tầng Unity chỉ tiêu thụ trạng thái có thẩm quyền; và (iv) kiểm thử các điều kiện điều khiển, va chạm, trạng thái và hợp đồng dữ liệu. Bốn môi trường khai thác trong đề cương được đối chiếu như sau.

**Bảng 1.1. Phân biệt hiện vật với định hướng triển khai**

| Môi trường | Chứng cứ trong kho mã | Kết luận phạm vi |
|---|---|---|
| Ứng dụng khách Windows/Android | `SpikeSimObjects` tạo thư viện `SpikeCrossCore`; Unity có cầu nối native và plugin theo nền tảng | Có đường tích hợp trong mã nguồn; việc phát hành và đo trên thiết bị thật cần chứng cứ riêng |
| Bộ chạy không đầu và kiểm thử | `SimulationRuntime`, các chương trình kiểm thử native và bộ chẩn đoán | Đã cài đặt cho một mô phỏng hoạt động; số trận đồng thời lớn cần benchmark gốc |
| Cảnh thử nghiệm Axmol | `MainScene` có vòng lặp và đầu vào riêng, không nằm trong tập nguồn của thư viện Unity | Nguyên mẫu/giường thử riêng |
| Máy chủ PvP và huấn luyện Bot học máy | Có ranh giới dự kiến; logger Unity mặc định tắt, thư mục `AI/` chứa mã tiền xử lý CSV | Định hướng hoặc nhánh ngoài kho; chưa có bằng chứng tích hợp triển khai trong hiện vật này |

Đồ án hiện chạy pha bóng 1v1 giữa thực thể người chơi `0` và Bot luật `3`, cùng bóng `7` và lưới `6` trong bản chụp Unity. Các ô nhân vật `1`, `2`, `4`, `5` được chuẩn bị trong kho dữ liệu cho mở rộng đội hình nhưng không cấu thành gameplay 3v3 đang hoạt động. `DEFAULT_MATCH = 0` là khóa trận đang dùng; mô hình nhiều `Chunk` và lịch chạy song song là định hướng phát triển. Việc tách `ballPositionPool` khỏi `characterPositionPool` giữ các kho thành phần nhân vật căn chỉnh trên miền khóa `0..5`, không phải bằng chứng thiếu dữ liệu bóng.

## 1.3. Phương pháp và ranh giới đánh giá

Báo cáo sử dụng phân tích mã nguồn C++/C#, tệp cấu hình, các bài kiểm thử có trong kho và báo cáo triển khai nội bộ. Mọi kết luận về kết quả chạy phải chỉ rõ nguồn đo và điều kiện đo. Không có thí nghiệm mới được tiến hành để viết bản thảo này. Các số liệu được nêu trong báo cáo hoàn thiện ngày 06/12/2026 được trích dưới nhãn “báo cáo dự án ghi nhận” cho tới khi nhóm đối chiếu với tệp đầu ra gốc, mã phiên bản, máy đo và quy trình lặp lại.

---

# CHƯƠNG 2. KIẾN TRÚC BA TẦNG, LUỒNG DỮ LIỆU MỘT CHIỀU VÀ HỢP ĐỒNG C-ABI

## 2.1. Ranh giới trách nhiệm và luồng một nhịp

Kiến trúc vận hành gồm tầng thu nhận điều khiển Unity, tầng mô phỏng C++ và tầng trình diễn Unity. Gọi là “ba tầng” nhằm chỉ ba trách nhiệm, không hàm ý ba tiến trình hoặc ba máy vật lý. Ở nhịp thường, `SpikeSimulationManager.FixedUpdate` tạo đầu vào bằng `SpikeInputAdapter`, gọi `SpikeNativeBridge.Get_data`, yêu cầu `SimulationDataTable` xác thực bản chụp rồi phát `OnSnapshotCommitted`. Các bộ tiêu thụ theo thứ tự thực thi đọc trạng thái đã công bố. Khi tạm dừng hoặc trong một số chế độ kiểm thử, không có lời gọi cập nhật native tương ứng.

```mermaid
flowchart LR
    A[Phím và cảm ứng] --> B[SpikeInputAdapter]
    B -->|Input: 36 byte| C[SpikeNativeBridge / Get_data]
    C --> D[SimulationRuntime: 60 Hz]
    D --> E[ComponentStorage và trạng thái trận]
    E -->|data: 4.772 byte| F[SimulationDataTable]
    F --> G[SimulationEntityReader]
    F --> H[Animation, camera, HUD]
    F --> I[VFX và âm thanh]
```

*Hình 2.1. Đường dữ liệu có thẩm quyền của một nhịp mô phỏng. Sơ đồ Mermaid là nguồn hình nháp; quy ước hình in cuối cùng cần nhóm xác nhận trong `docs/figures.md`.*

Lõi `SimulationRuntime` không nhận trực tiếp `MonoBehaviour`, `Transform` hoặc `Animator`. `PlayerInputSystem` và `AIInputSystem` cùng ghi `CharacterIntent`; các hệ thống sau đó kiểm tra và áp dụng. Cách tổ chức này cho phép thay nguồn điều khiển mà vẫn giữ một quy trình xét luật. Nó cũng làm rõ giới hạn: Bot luật C++ hiện tại là một nhà sản xuất ý định hành động, chưa thể được gọi là mô hình học từ hành vi người chơi.

## 2.2. Hợp đồng nhị phân và hai dạng bản chụp

`SimulationApi.h` đặt `#pragma pack(4)` và khóa kích thước bằng `static_assert`. Gói `Input` hiện có `buttonCount` kiểu `uint32_t` và `buttonIds[8]` kiểu `uint32_t`, tổng 36 byte. `Get_data` dịch các mã nút, cập nhật một nhịp rồi xuất bốn bản ghi `SimEntityData`. Gói `data` có header, bốn thực thể, trạng thái trận, trạng thái pha bóng và bộ đệm văn bản chẩn đoán. Giá trị `4.772 byte` là kích thước toàn cấu trúc, **không phải** ba mươi thực thể như đề cương cũ.

**Bảng 2.1. Khóa bố cục C-ABI đang được biên dịch**

| Cấu trúc | Kích thước | Thành phần then chốt |
|---|---:|---|
| `Input` | 36 byte | Số lượng nút và tối đa tám mã nút 32 bit |
| `SimEntityData` | 156 byte | ID, vai trò, cờ hiện diện, tọa độ, kích thước, ý định, trạng thái, union 20 byte |
| `data` | 4.772 byte | Header 16 byte; `entities[4]` 624 byte; `matchState` 28 byte; `rallyState` 8 byte; `formattedJson[4096]` |

```cpp
struct Input {
    uint32_t buttonCount = 0;
    uint32_t buttonIds[MAX_INPUT_BUTTONS] = {0};
};
static_assert(sizeof(Input) == 36, "ABI size mismatch: sizeof(Input) must be 36 bytes");
static_assert(sizeof(SimEntityData) == 156, "ABI size mismatch: sizeof(SimEntityData) must be 156 bytes");
static_assert(sizeof(data) == 4772, "ABI size mismatch: sizeof(data) must be 4772 bytes");
```

*Đoạn mã 2.1. Trích lược hợp đồng hiện tại từ `SimulationApi.h`; các hàm phụ của cấu trúc đã được lược bỏ.*

Tại offset `+124` của thực thể, union 20 byte được diễn giải theo loại đối tượng: bóng mang `{type, speed, a, b, c}` của quỹ đạo; nhân vật mang `{animId, cooldownAction, cooldownRemainMs, cooldownDurationMs, staminaPercent}`. Tên `reserved` ở vị trí cuối chỉ là bí danh tương thích cho `staminaPercent` của phiên bản cũ. Giá trị `lastAct` của bóng được đặt vào phần trạng thái hành động bắt đầu ở `+100`; cờ camera nằm ở trường `characterIntent.finalIntent` tại **`+112`**, mặc dù vùng `characterIntent` bắt đầu ở `+108`. Đây là lý do một số bản đồ tài liệu ghi `+108` khi nói về *vùng* nhưng không chính xác nếu nói về *trường*.

Ngoài đường nhị phân dùng trong nhịp Unity, `SpikeNativeApi` còn cung cấp bản chụp JSON và lược đồ cho chẩn đoán, so sánh và bộ giải mã độc lập. JSON xuất nhiều dữ liệu nội bộ hơn bản chụp Unity, nên không nên xem hai API là cùng một gói tin hay xem JSON chẩn đoán là định dạng gói mạng đã triển khai. Giao diện C giữ các kiểu có thể truyền qua ABI; đối tượng C++ và bố cục STL không đi qua ranh giới này.

## 2.3. Bảng dữ liệu hai bộ đệm và quy đổi tọa độ

`SimulationDataTable.UpdateFromNativeSnapshot` kiểm tra bản chụp trước khi cho bộ tiêu thụ thấy trạng thái mới. Dữ liệu được đưa vào bảng sau; chỉ khi hợp lệ, tham chiếu bảng trước và bảng sau mới được hoán đổi. Sự kiện `OnSnapshotCommitted` được phát sau bước công bố. Bảng lấy thực thể theo `entityId`, tránh suy diễn rằng thứ tự mảng chính là ID. Hoán đổi tham chiếu có chi phí hằng số, nhưng việc kiểm tra và nạp các phần tử vẫn tốn thời gian theo số thực thể; vì vậy không thể mô tả toàn bộ thao tác cập nhật là `O(1)`.

```csharp
backEntities.Clear();
for (int i = 0; i < EXPECTED_ENTITY_COUNT; i++)
{
    var ent = snapshot.GetEntity(i);
    backEntities[ent.entityId] = SimulationEntityRecord.FromNativeEntity(ent);
}
lock (lockObj)
{
    var previousFront = frontEntities;
    frontEntities = backEntities;
    backEntities = previousFront;
}
```

*Đoạn mã 2.2. Phần nạp và hoán đổi bộ đệm trong `SimulationDataTable.cs`; các trường trạng thái trận được lược bỏ khỏi trích đoạn.*

Hệ tọa độ mô phỏng dùng góc trái dưới của hộp AABB, trục $x$ hướng sang phải và $y$ hướng lên. `CourtGeometry` lấy tâm lưới `NET_X = 1370 px`, mặt sàn `FLOOR_Y = 265 px`, tỷ lệ `80 px/m` và có thể cộng độ dời cảnh Unity. Khi độ dời bằng không:

$$x_{Unity}=\frac{x_{Sim}-1370}{80},\qquad y_{Unity}=\frac{y_{Sim}-265}{80}.\tag{2.1}$$

Vạch 9 m bên trái và bên phải lần lượt có tọa độ mô phỏng `650` và `2090`; lưới rộng `8 px`, cao `224 px`. Kích thước bóng có thẩm quyền trong `MatchObjectConfig.h` là `0,36 m`, tức `28,8 px` mỗi cạnh. `CourtGeometry.BallSizePx` còn chứa hằng cũ `16,8 px`; khi phân tích va chạm phải dùng cấu hình C++, không suy kích thước vật lý từ hằng hỗ trợ trình diễn này.

## 2.4. Nguyên tắc chống xung đột trình diễn

`SimulationEntityReader` là điểm ghi vị trí và tỷ lệ của thực thể được xuất từ C++; các thành phần khác đọc bảng dữ liệu hoặc thay đổi thuộc tính trình diễn như `SpriteRenderer.flipX`, `Animator`, camera, hiệu ứng và giao diện. `CharacterAnimationBinder` dựa trên `SimAnimId` và thời gian hồi do native xuất, thay vì tự quyết định cú đánh hợp lệ từ độ cao nhân vật. Thứ tự thực thi được đặt tường minh: quản lý mô phỏng `-100`, bộ đọc thực thể `+100`, camera `+200`, bộ phản hồi bóng `+32000`. Cơ chế này giúp tránh tình trạng hai thành phần Unity ghi chồng lên cùng một `Transform` trong một khung hình.

Luồng công bố theo sự kiện không có nghĩa mọi bộ trình diễn chỉ chạy khi có nhịp mô phỏng. Camera, hoạt ảnh và VFX vẫn có thể cập nhật trạng thái thị giác theo thời gian dựng hình; giá trị gameplay đầu vào của chúng vẫn lấy từ bản chụp được công bố. Đây là ranh giới cần giữ khi bổ sung nội suy hình ảnh cho màn hình tần số cao.

## 2.5. Chu kỳ sống của thư viện và hai đường quan sát trạng thái

Vòng đời native bắt đầu bằng `Sim_Initialize`, sau đó mỗi bước Unity gọi `Get_data`. Các thao tác `Sim_Reset` và `Sim_Shutdown` phục vụ thử nghiệm, thay trận hoặc giải phóng phiên chạy. `Sim_CheckAndResetMatch` tồn tại cho đường ứng dụng khách, nhưng `SpikeSimulationManager` phải điều phối nó theo chế độ trận: trong trận meta, hệ thống cần giữ bản chụp kết quả đủ lâu để thanh toán; trong chế độ triển lãm, không được xóa tỉ số ngay trước khi tầng UI đọc trạng thái thắng. Đó là ví dụ cho thấy hợp đồng nhị phân đúng kích thước vẫn chưa đủ: **thứ tự gọi API** cũng là một phần của hợp đồng.

API JSON chẩn đoán dùng quy trình hai lần gọi: lần thứ nhất hỏi kích thước cần thiết, lần thứ hai cung cấp bộ đệm do bên gọi sở hữu. Đường này thích hợp cho kiểm tra toàn bộ kho ECS và truy vết trường dữ liệu; đường `Get_data` phù hợp với bản chụp nhỏ hơn, cố định theo mỗi nhịp Unity. Khi JSON chẩn đoán có nội dung mới, lược đồ và bộ giải mã phải được cập nhật đồng thời. `SimulationDataTable` bác bỏ bản chụp nhị phân không hợp lệ trước khi phát sự kiện công bố, nên một dữ liệu hỏng không bị các bộ tiêu thụ diễn giải như trạng thái trận hợp lệ.

Trong Unity Editor trên Windows, cầu nối native có cơ chế nạp bản sao DLL từ thư mục tạm để cho phép cập nhật thư viện khi Editor đang mở. Đây là tiện ích phát triển, không phải khả năng “thay đổi luật giữa trận” được hứa cho bản phát hành. Con trỏ cấu hình giao bóng trong RAM cho phép công cụ Inspector hiệu chỉnh tức thời; nó phải được dùng trong một phiên có vòng đời native rõ ràng, vì địa chỉ bộ nhớ không còn hợp lệ sau khi thư viện bị dỡ hoặc nạp lại.

---

# CHƯƠNG 3. LÕI MÔ PHỎNG C++20 ECS, MÔ HÌNH QUỸ ĐẠO VÀ LUẬT TRẬN ĐẤU

## 3.1. Tổ chức dữ liệu và lịch thực thi

`ComponentPool<T>` dùng sparse set: mảng thưa ánh xạ khóa thực thể sang chỉ mục đặc; `denseEntities` và `denseComponents` chứa các phần tử hợp lệ. Truy cập theo khóa là hằng số trung bình với khóa nằm trong miền được cấp phát; thao tác xóa đổi phần tử cuối vào ô vừa xóa nên không bảo toàn thứ tự các phần tử đặc. `ComponentStorage` sở hữu các kho vị trí, kích thước, nhảy, quỹ đạo, hành động, trạng thái trận/pha bóng và các thành phần được bổ sung gần đây như thống kê nhân vật, trạng thái không trung và tác động thế giới. Một phần trạng thái thời gian chạy của trượt, thể lực và hướng dẫn được lưu riêng trong `ComponentStorage`; không phải mọi trường thời gian chạy đều xuất qua lược đồ JSON cũ.

```cpp
const uint32_t removeIndex = sparse[entity];
const uint32_t lastIndex = static_cast<uint32_t>(denseEntities.size() - 1);
const Entity lastEntity = denseEntities[lastIndex];
denseEntities[removeIndex] = denseEntities[lastIndex];
denseComponents[removeIndex] = std::move(denseComponents[lastIndex]);
sparse[lastEntity] = removeIndex;
denseEntities.pop_back();
denseComponents.pop_back();
sparse[entity] = INVALID_INDEX;
```

*Đoạn mã 3.1. Phép xóa đổi với phần tử cuối trong `ComponentPool.h`; bước kiểm tra tồn tại trước trích đoạn đã được lược bỏ.*

`IntentStorage` chứa các ý định ngắn hạn và được xóa ở đầu mỗi lần cập nhật thực sự. Một ý định có thể được đọc trong bản chụp chẩn đoán sau nhịp tạo ra nó, nhưng không phải trạng thái có hiệu lực vĩnh viễn. Ba trạng thái trận quan trọng được khóa theo `DEFAULT_MATCH = 0`: `BallGamePlayState` (giai đoạn pha bóng và điểm rơi dự đoán), `MatchState` (điểm, quyền giao bóng, đội thắng) và `RallyState` (người chạm cuối, số lần chạm liên tiếp). Các lớp `StateStorage`/`Storage` cũ tồn tại trong cây nguồn nhưng không phải chủ sở hữu trạng thái của đường chạy native hiện tại.

```mermaid
flowchart TD
    A[Clear IntentStorage] --> B[FramePreparation]
    B --> C[PlayerInput / AIInput]
    C --> D[Action cooldown, JumpStart, WorldImpact]
    D --> E[GetPositionData]
    E --> F[Trajectory from Intent]
    F --> G[Net collision]
    G --> H[Velocity Intent]
    H --> I[Apply jump, movement, velocity, ball trajectory]
    I --> J[GameRuleEvaluation]
    J --> K[Advance tick and diagnostics]
```

*Hình 3.1. Phụ thuộc thực thi trong `SimulationRuntime::Update`; kiểm tra thắng trận và cổng chuyển động chậm có thể trả về trước bước xóa ý định.*

Lịch trên là chuỗi lệnh thực tế, không phải “chín hệ thống ECS” tách biệt như đề cương cũ. Va chạm lưới xét trước khi áp dụng vị trí bóng mới; các tác vụ áp dụng vị trí nằm trong giai đoạn sau. Thứ tự đó giữ một điểm ghi vị trí bóng cho mỗi nhịp và làm cơ sở cho cơ chế kẹp vị trí khi bóng vượt góc lưới.

## 3.2. Mô hình toán học của quỹ đạo bóng

Quỹ đạo parabol được biểu diễn theo hoành độ thay vì tích phân một hệ vật rắn tổng quát. Với $a<0$, $b$ là độ dời của trục đối xứng và $c$ là cao độ đỉnh trong đơn vị mô phỏng:

$$y(x)=a(x+b)^2+c,\qquad x_{t+1}=x_t+v_x.\tag{3.1}$$

Nếu $x_0,y_0$ là vị trí bóng tại lúc đánh, việc chọn nhánh căn phù hợp với hướng bay cho phép suy ra $b$:

$$x_0+b=\pm\sqrt{\frac{y_0-c}{a}},\qquad b=-x_0\pm\sqrt{\frac{y_0-c}{a}}.\tag{3.2}$$

Miền căn phải không âm. `TrajectoryMath` và đường cập nhật quỹ đạo đặt điều kiện cho $c$ và xử lý giá trị không hữu hạn để tránh truyền `NaN` sang vị trí. Tốc độ ngang được dẫn xuất từ thông số cú đánh rồi chuyển sang `px/tick`; `TrajectoryConfig` dùng bảng cấu hình theo tình huống/góc/độ xa và chỉ số tấn công. Dùng đa thức bậc hai làm cho việc tìm giao điểm với mặt sàn và tính `landingX` thuận tiện, hỗ trợ Bot di chuyển đến vùng bóng rơi. Đổi lại, mô hình không nhằm tái hiện đầy đủ khí động học của bóng chuyền thực.

Đối với giao bóng tấn công, giữ nút `Bump` trong trạng thái chuẩn bị làm thay đổi độ cong $a$ và đỉnh $c$ trong giới hạn của `SimAttackServeConfig`; thả nút phát sinh hành động tung bóng. Sáu trường cấu hình hiện tại là `baseA`, `maxA`, `baseC`, `maxC`, `totalStep`, `tossV0`. Giá trị mặc định trong mã nguồn là `(-13; -9,5; 425; 595; 60; 56)` trước các phép chuẩn hóa/điều chỉnh theo tham số thực tại. Không thể dùng trực tiếp các giá trị này như hệ số cuối cùng của (3.1) khi chưa áp dụng `NormalizeAttackServeA` và hệ số tỷ lệ.

## 3.3. Mô hình nhảy, ngưỡng đánh trên không và hồi chiêu

`SystemConf.h` đặt mốc `BASE_JUMP_STAT = 170`, thời gian đi lên chuẩn `BASE_JUMP_TIME_UP = 0,45 s` và nhịp `60 Hz`. Thời gian đi lên được tính từ chỉ số nhảy hiệu dụng, thay vì dùng giá trị cố định `0,75 s` nêu trong đề cương cũ. `JUMP_FAST_TIME_RATIO = 0,70` và `JUMP_FAST_HEIGHT_RATIO = 0,80` phân chia pha đi lên nhanh; cấu hình có thêm khoảng treo đỉnh `0,10 s`. Cú đập trên không chỉ được chấp nhận khi đã đạt tỷ lệ độ cao đi lên tối thiểu `0,80` và các điều kiện va chạm/hồi chiêu tương ứng. Cú đánh hợp lệ có thể cắt phần đi lên còn lại để tránh tiếp tục tăng độ cao sau tiếp xúc.

Hồi chiêu được suy từ thời gian nhảy chuẩn và các hệ số hành động, sau đó giảm theo `dt × 1000` trong hệ thống cập nhật hành động. `Serve` có hệ số hồi chiêu bằng không; `Bump` chỉ nhận hồi chiêu khi chạm bóng; cú đập trên không cũng gắn việc khởi động hồi chiêu với lần chạm hợp lệ. Điều này phân biệt **đầu vào được yêu cầu** với **hành động đã xảy ra**. Một lần bấm ngoài tầm bóng có thể tạo ý định nhưng không được ghi là cú đánh thành công.

## 3.4. Trạng thái pha bóng, giao bóng hai giai đoạn và cơ chế mới

`stateFrame = 0` chỉ giai đoạn chuẩn bị giao bóng, `-1` là pha đang sống và số dương là khoảng chờ sau khi có điểm. Khi đang chuẩn bị ở phía được giao bóng, giữ `Bump` phát `PrepareAttackServe`; thả nút phát `LaunchAttackServe`, chuyển sang pha sống với `touchCount = 0`. Trạng thái chạm bằng không cho phép người giao bóng vượt vạch 9 m khi đang trên không để đập cú tung; nếu tiếp đất mà chưa chạm bóng, vị trí bị kẹp về giới hạn giao bóng. Đây là cơ chế đặc thù của trò chơi, không phải một điều luật bóng chuyền tiêu chuẩn được suy từ tài liệu bên ngoài.

Lõi hiện có thêm hành động `Slide`, thể lực nhân vật và các móc điều khiển kịch bản hướng dẫn. `Slide` có pha dịch chuyển và pha đứng dậy, dùng một trạng thái hồi phục; tác động thế giới có kho ý định và kho thành phần riêng. Thể lực chịu ảnh hưởng của một số lần đỡ bóng của Bot, tác động đến chỉ số di chuyển/nhảy hiệu dụng và khả năng đỡ lỗi. Các cơ chế này nằm trong phiên bản mã nguồn sau bộ bản đồ kiến trúc tháng 11/2026; vì vậy không nên trích danh sách “chín pool” trong tài liệu cũ như danh sách đầy đủ của hiện trạng.

## 3.5. Va chạm, nảy bóng, tính điểm và Bot luật

Phát hiện va chạm lưới sử dụng hộp biên AABB và chọn mặt va chạm dựa trên độ xuyên ít hơn. Vì bóng có thể vượt qua một góc lưới giữa hai nhịp, `ApplyBallTrajectory` còn xét đoạn chuyển động quét ngang qua vùng tiếp xúc, kẹp bóng vào trong hộp lưới để bước xét va chạm kế tiếp quan sát được giao cắt. Do đó đề cương cũ mô tả hệ thống chỉ dùng AABB rời rạc và “sẽ bổ sung swept collision” không còn đúng cho trường hợp lưới đang xét. Cơ chế này chuyên biệt cho lưới và hình học bóng hiện tại; chưa đủ để gọi là bộ giải va chạm liên tục tổng quát.

Khi bóng chạm sàn, hệ thống luật tính điểm hoặc lỗi chạm quá ba lần liên tiếp của cùng đội, cập nhật quyền giao bóng rồi đưa pha vào giai đoạn bóng chết. Quỹ đạo sau ghi điểm có nảy parabol hai giai đoạn. Nếu tốc độ vượt ngưỡng `57,6 px/tick`, độ cao đỉnh được nâng theo tỷ lệ tốc độ; khi không vượt ngưỡng, đỉnh giảm dần. Mỗi lần nảy giữ `55%` tốc độ trước đó. Khi trở lại `stateFrame = 0`, tốc độ được đưa về không và bóng gắn với người giao bóng. Các con số là hằng cấu hình của phiên bản đang xem, không phải thông số vật lý đo từ bóng thật.

Bot luật tại `AIInputSystem` dự đoán bóng có qua lưới và rơi trong sân hay không, di chuyển theo `landingX`, xét khả năng nhảy đón và tạo ý định giao/đỡ/đập. Bot chỉ điều khiển `OPPONENT_1`; các nhân vật còn lại chưa có hệ thống đầu vào hoạt động. Chỉ số tấn công Bot thấp trong cấu hình cơ sở là lựa chọn thử nghiệm để tạo bóng bổng chậm, không nên tự động xem là lỗi cân bằng. Thư mục `AI/` chứa mã chia trận thành pha bóng, chuẩn hóa/lọc CSV và tính điểm hồi vị trí; trong kho hiện tại chưa có bằng chứng mã huấn luyện và suy luận của Bot học máy đã được gắn vào đường chạy C++.

## 3.6. Dòng dữ liệu tiền xử lý cho nghiên cứu Bot

Các tệp CSV trong `AI/DataSet` ghi khung thời gian, tọa độ người chơi/Bot và nhãn sự kiện. `SeperateRally.py` xác định mốc `Serve` của một trong hai bên và tách nhật ký trận thành các tệp pha bóng. `normalize_dataset.py` loại khung mà cả hai cột sự kiện đều rỗng và chuẩn hóa giá trị rỗng ở bên còn lại thành `None`. `filter_rally_dataset.py` loại những pha chỉ có giao bóng, không có sự kiện khác. Chuỗi xử lý này là một ví dụ cụ thể của việc tách **tạo dữ liệu mô phỏng** khỏi **làm sạch dữ liệu huấn luyện**: những hàng bị bỏ không làm thay đổi luật hoặc trạng thái trận đã chạy, nhưng thay đổi tập ví dụ dùng cho bước phân tích sau.

`Create_recoveryPoint.py` khảo sát đoạn sau lần người chơi giao bóng đến trước hành động đáng kể của Bot. Nó tính hệ số $R^2$ của hồi quy tuyến tính vị trí ngang theo thời gian và đếm lần đổi hướng `MoveLeft`/`MoveRight`. Nếu đoạn gần tuyến tính và ít đổi hướng, điểm hồi vị trí lấy trung bình của một phần ba cuối đoạn; trường hợp còn lại dùng trung vị của phần đó để giảm ảnh hưởng của đoạn gấp khúc. Đây là quy tắc tạo nhãn/đặc trưng từ dữ liệu, **không** phải mô hình suy luận đang điều khiển Bot trong C++. Để đánh giá một Bot học máy cần tối thiểu mã huấn luyện, phân chia tập dữ liệu theo trận hoặc pha, mô hình xuất ra, bộ suy luận tích hợp và phép so sánh trên tập chưa thấy; các hiện vật đó không được xác nhận trong kho mã này.

---

# CHƯƠNG 4. HỆ THỐNG ĐIỀU KHIỂN ĐA NGUỒN, GIAO DIỆN HÀNH ĐỘNG VÀ CÂN BẰNG TRONG RAM

## 4.1. Thu nhận và chuẩn hóa đầu vào

`SpikeInputAdapter` tập hợp thao tác bàn phím và giao diện cảm ứng thành một danh sách mã nút duy nhất cho mỗi lần gọi `Get_data`. Dữ liệu giao tiếp không mang thời gian giữ dưới dạng một trường C-ABI: bộ điều hợp Unity duy trì trạng thái giữ/thả và phát mã nút phù hợp ở từng nhịp. `InputMapping` ở phía C++ tiếp tục chuyển mã nút thành trạng thái nhấn mới, đang giữ và vừa thả; `PlayerInputSystem` tiêu thụ trạng thái đó để tạo `CharacterIntent`. Ranh giới này cho phép thay đổi bố cục UI mà không thay đổi luật cú đánh.

**Bảng 4.1. Các mã đầu vào chủ yếu của hợp đồng hiện hành**

| Mã native | Ý nghĩa | Cách dùng đáng chú ý |
|---:|---|---|
| `1`, `2` | Di chuyển trái, phải | Có thể đến từ nút rời hoặc thanh trượt |
| `3` | `Bump` | Tín hiệu giữ/thả dùng cho giao bóng tấn công hai giai đoạn |
| `4` | `Serve` | Chỉ có hiệu lực khi luật trạng thái cho phép |
| `5` | `Jump` | Nút nhảy trên mặt đất |
| `6`, `7`, `8` | `SpikeLight`, `SpikeMedium`, `SpikeStrong` | Ba lựa chọn cú đập |
| `9` | `JumpSpike` | Tín hiệu ngữ cảnh của nút nhảy khi trên không |

Trong trò chơi, ý định có thứ tự ưu tiên; nếu nhiều đầu vào tranh chấp trong cùng nhịp, `PlayerInputSystem` quyết định giá trị cuối. Quyết định nhận hay từ chối cú đánh dựa trên trạng thái native, khoảng cách với bóng, pha bóng và hồi chiêu. Vì vậy, bản ghi đầu vào không đồng nghĩa với một cú chạm bóng thành công. `INPUT TRACE` và bản ghi chẩn đoán phân biệt tín hiệu mới nhấn với tín hiệu giữ, hữu ích khi tái hiện lỗi điều khiển.

## 4.2. Nút nhảy ngữ cảnh và bộ chọn cú đập

Nút nhảy của giao diện có hai ý nghĩa. Khi nhân vật đứng trên sân, nó gửi `Jump`; khi nhân vật đang trên không, nó có thể gửi `JumpSpike`. Bộ điều hợp dùng trạng thái đã công bố để chọn mã, còn lõi vẫn kiểm tra ngưỡng độ cao và điều kiện tiếp xúc. Cách làm này giảm số nút trên màn hình cảm ứng nhưng không chuyển thẩm quyền xét luật sang Unity.

Nút đập chuyên biệt mặc định chọn `SpikeMedium`. Thao tác chạm nhanh và thao tác giữ rồi kéo được xử lý khác nhau: bộ chọn hướng cho phép đổi sang `Light`, `Medium` hoặc `Strong`, còn lần nhả sau khi chọn không tự phát một cú đập ngoài ý muốn. Các nút trực tiếp của ba mức vẫn tồn tại như một đường nhập khác. Độ trễ của thao tác chạm-nhả so với `KeyDown` là một đánh đổi giao diện cần đo trên thiết bị thật nếu nhóm muốn kết luận về tính cạnh tranh của điều khiển cảm ứng.

## 4.3. Di chuyển, bố cục tùy chỉnh và tạm dừng

Tầng giao diện hỗ trợ hai nút trái/phải hoặc một thanh trượt ngang hình viên nang. Cả hai cùng được quy về hành động di chuyển trong bộ điều hợp; C++ nhận mã nút đã chuẩn hóa. `ActionButtonLayoutController` và `P02ActionButtonBootstrap` phụ trách tạo, bố trí, điều chỉnh kích thước và thể hiện hồi chiêu của các nút. Các vị trí tùy chỉnh được lưu bằng cơ chế cục bộ của Unity. Việc thay đổi giao diện không làm đổi kích thước `Input` hay cấu trúc ECS.

Tạm dừng có hai lớp: vòng lặp nhịp mô phỏng ngừng gửi cập nhật native và tốc độ các thành phần trình diễn được điều chỉnh để không tiếp tục phát hoạt ảnh như thể trận còn chạy. Việc kiểm thử trạng thái tạm dừng cần xét cả biến thời gian Unity và trạng thái đang nhận bản chụp; chỉ đặt `Time.timeScale = 0` không diễn tả toàn bộ chính sách tạm dừng của hệ thống. Trong các trận PvP có đặt cược của hệ thống tiến trình cục bộ, thao tác khởi động lại được khóa và thao tác rời trận có bước xác nhận để tránh thay đổi kết quả thanh toán ngoài ý muốn.

## 4.4. Cân bằng chỉ số trong RAM và ranh giới bản phát hành

Giao diện native có các hàm đọc, đặt lại và thay đổi thống kê nhân vật. Bảng `RAM STATS` của ứng dụng Unity dùng chúng để thử nhanh các mức tấn công, phòng thủ, tốc độ và bật nhảy trong quá trình phát triển. Quyền ghi này tạo ra một ranh giới bảo mật khác với bản chụp chỉ đọc: nếu công cụ thử nghiệm xuất hiện trong bản phát hành, người chơi có thể tự thay đổi thông số trận. Mã Unity hiện đặt phần điều khiển chẩn đoán dưới điều kiện biên dịch Editor hoặc Development Build. Khi mô tả giao diện phát hành, không nên gọi bảng này là chức năng cho người chơi phổ thông.

Chỉ số hiệu dụng còn chịu ảnh hưởng của cơ chế thể lực và cấu hình trận. Vì vậy, số liệu trong giao diện nâng cấp không nhất thiết bằng tham số vật lý được dùng trong một nhịp; đường đi từ dữ liệu lưu cục bộ tới `Sim_SetCharacterStats`, rồi qua các hệ số gameplay, cần được theo dõi khi kiểm định cân bằng. Hệ thống dữ liệu meta hiện có tuyển nhân vật, xử lý nhân vật trùng, nâng cấp, đột phá, phần thưởng PvE và thanh toán đặt cược PvP. Dữ liệu gốc nằm trong `base_data.json`, tiến trình nằm trong tệp lưu người chơi có bản sao dự phòng, cài đặt nằm trong tệp riêng. Đây là tiến trình cục bộ đang được cài đặt, không tự chứng minh có đồng bộ tài khoản với máy chủ.

## 4.5. Hướng dẫn tương tác và khả năng mở rộng điều khiển

Phiên bản hiện tại có các cảnh hướng dẫn riêng và `SpikeInteractiveTutorialDirector` điều phối từng giai đoạn bằng các điều kiện theo nhịp. Một số API native phục vụ dựng tình huống, điều khiển Bot hướng dẫn và trạng thái bài tập. Chức năng này đi xa hơn bộ chỉ dẫn văn bản của đề cương cũ: bài học kiểm tra hành động và trạng thái mô phỏng để quyết định bước tiếp theo. Các bài kiểm thử tự động có thể chứng minh điều kiện logic; mức dễ hiểu của văn bản, vùng chạm và bố cục trên điện thoại cần đánh giá người dùng hoặc thử nghiệm thiết bị riêng.

---

# CHƯƠNG 5. TẦNG TRÌNH DIỄN UNITY: NHÂN VẬT, SÂN, CAMERA, HIỆU ỨNG VÀ ÂM THANH

## 5.1. Từ hộp va chạm đến hình ảnh nhân vật

`SimulationEntityReader` chuyển tọa độ từ px sang mét và đặt vị trí, tỷ lệ của thực thể trong cảnh. Vị trí mô phỏng là góc trái dưới AABB, trong khi gốc của Sprite có thể nằm ở giữa hoặc ở một điểm được cấu hình khác. Bộ đọc dùng kích thước hộp va chạm và kích thước hình Sprite để tính tỷ lệ, rồi bù phần đáy nhằm đặt chân nhân vật trên mặt sân. Về nguyên tắc, nếu $H_{sim}$ là chiều cao AABB đã đổi sang mét và $H_{sprite}$ là chiều cao hình ở tỷ lệ đơn vị, hệ số đồng nhất là:

$$s=\frac{H_{sim}}{H_{sprite}}.\tag{5.1}$$

Phép bù gốc Sprite cần dùng hình học thực của từng clip, vì khung ảnh có thể chứa vùng trong suốt. Điều chỉnh Sprite không được thay đổi kích thước va chạm C++ để che lỗi đồ họa; hai lớp phục vụ hai mục đích khác nhau. `SimulationEntityReader` có nhánh điều kiện biên dịch giúp các kiểu dữ liệu chia sẻ với bộ giải mã .NET độc lập không gọi API Unity ngoài môi trường Unity.

## 5.2. Hoạt ảnh và trạng thái có thẩm quyền

`SimCharacterPresentationData` mang `animId` và thông tin hồi chiêu trong union của thực thể nhân vật. `CharacterAnimationBinder` ánh xạ mã này sang trạng thái `Animator` như đứng, di chuyển, lên, xuống, giao, đỡ và các cú đập. Việc ánh xạ đặt ở tầng trình diễn cho phép thay bộ Sprite mà không đổi luật hành động; thời điểm chuyển trạng thái bắt nguồn từ kết quả tính toán native. Khi trận dừng, tốc độ Animator cũng được điều chỉnh.

Cơ chế giao bóng hai giai đoạn đòi hỏi hoạt ảnh chuẩn bị, giữ tư thế và tiếp diễn khi thả nút. Bản triển khai gần đây đã bổ sung logic đồng bộ hoạt ảnh tung bóng với hành động native và sửa một số đường chuyển trạng thái trong Animator Controller. Đây là lớp trình diễn của một chuyển tiếp gameplay đã có trong C++; nó không phải bộ quyết định khi nào được giao bóng. Những cảnh báo về clip cắt sớm trong báo cáo kiểm toán ngày 06/12/2026 là **trạng thái trước khi sửa**; báo cáo triển khai sau đó ghi nhận thay đổi và kiểm thử P03. Đánh giá độ tự nhiên của chuyển động vẫn cần quan sát trực tiếp của nhóm.

## 5.3. Sân 2,5D, lưới và chiều sâu hình ảnh

`CourtLineRenderer` tạo các vạch sân dưới dạng hình học phối cảnh, còn `NetView` dựng lưới và cột trước. Đây là hiệu ứng 2,5D của tầng hiển thị: C++ vẫn xử lý một mặt phẳng mô phỏng 2D và AABB của lưới. Phép co theo chiều sâu có thể biểu diễn bằng:

$$x_{view}=x(1-\tau u),\tag{5.2}$$

trong đó $u$ là vị trí tương đối theo dải sân và $\tau$ là hệ số hội tụ do bộ vẽ đặt. Công thức chỉ thay vị trí đỉnh hình hiển thị, không thay tọa độ dùng xét luật. Phân tách này ngăn lỗi do một đường kẻ sân trông nghiêng làm thay đổi vạch biên có thẩm quyền. Nền sân và kích thước texture được cấu hình theo nền tảng; việc có cấu hình nén hoặc giới hạn texture không thay cho phép đo dung lượng và hiệu năng trên thiết bị Android thực.

## 5.4. Camera theo pha bóng

`CameraFollow` chạy sau khi bộ đọc thực thể cập nhật cảnh. Mã hỗ trợ hai camera ảo Cinemachine: một khung toàn sân và một khung theo bóng cho hiệu ứng tăng kịch tính. Ngoài ra, mã có quy tắc thay đổi cỡ khung theo pha chuẩn bị giao bóng, hành động cuối của bóng, độ cao và tốc độ chuyển động. Các chuyển tiếp dùng làm mượt, giữ theo người đập trong một khoảng ngắn rồi di chuyển theo bóng để tránh cú lia đột ngột. Rung camera là phản hồi thị giác cho tác động, không phải lực vật lý tác dụng lên bóng.

Đặc biệt, trường `enableSlowMoCameraZoom` trong mã hiện có giá trị mặc định `false`; hỗ trợ dual-VCam trong lớp không đủ để kết luận mọi cảnh phát hành đều bật zoom chuyển động chậm. Trạng thái triển khai cuối phải xác nhận từ Scene/Prefab và phiên bản dựng. Tương tự, tham số trực giao trong đề cương cũ (`4,60`) không còn là một hằng mô tả đầy đủ camera hiện hành; kích thước khung chịu ảnh hưởng của tự động fit sân, tỷ lệ chuẩn bị và cấu hình cảnh.

## 5.5. Phản hồi bóng, hiệu ứng va chạm và âm thanh

`BallFeedbackPresenter` tiêu thụ bản chụp bóng và sự kiện chuyển tiếp để điều khiển đuôi bóng, đường dự báo giao bóng, hiệu ứng chạm tay, sóng va sàn, độ nghiêng hình ảnh, popup vận tốc/độ cao và tiếng động. Tham số cơ bản của ribbon trail được khai báo bằng **đơn vị mô phỏng** rồi chuyển sang kích thước hiển thị; không nên mô tả bằng quy tắc cứng “bật từ 80 km/h, tồn tại đúng 0,50 s” của đề cương cũ. Đường dự báo giao bóng lấy cấu hình quỹ đạo đang dùng và chỉ xuất hiện ở giai đoạn chuẩn bị phù hợp. `BallShadowView` chiếu bóng xuống mặt sân để người chơi ước lượng cao độ.

Hiệu ứng chạm bóng thật phải phân biệt cú đánh trúng với cú vung tay hụt. Bộ trình diễn dùng trạng thái native kết hợp chuyển tiếp quỹ đạo, vị trí tương đối và các điều kiện sự kiện để tránh phát VFX nặng cho một thao tác không chạm bóng. Một số hiệu ứng được cấp phát theo pool để tái sử dụng; phần âm thanh có nguồn phát đa kênh để hai tiếng va chạm gần nhau không cắt đứt nhau. Các tệp âm thanh trong `VolleyballAudioProduction/` là hiện vật sản xuất âm thanh riêng; chỉ những tệp có đường tham chiếu/import trong Unity mới được tính là tài nguyên đang phát trong bản dựng. Không thể suy từ số lượng WAV trong thư mục sản xuất rằng mọi biến thể đã được tích hợp.

`TrajectoryUpdate.cpp` chỉ kích hoạt chuyển động chậm toàn thế giới khi `ActionState::Spike` chạm bóng hợp lệ; các mức `SpikeLight`, `SpikeMedium`, `SpikeStrong` vẫn có phản hồi trình diễn riêng. Cấu hình hiện tại đặt thời gian `167 ms` và hệ số `1/10`, thay cho `500 ms` và `1/6` trong bản đồ cũ. Vòng lặp mô phỏng bỏ qua chín trong mười nhịp khi cổng chậm còn hiệu lực; các bộ trình diễn cần nhận biết nhịp đóng băng để không chạy lệch trạng thái gameplay. Việc đo cảm nhận game và cân bằng mức âm lượng nằm ngoài bằng chứng tự động.

## 5.6. Giao diện ngoài trận và dữ liệu tiến trình

Ứng dụng hiện có luồng điều hướng nhiều cảnh ngoài trận: menu chính, chiến dịch PvE, đấu PvP cục bộ có cơ chế đặt cược, tuyển nhân vật, quản lý/nâng cấp và kho vật phẩm. `SpikeMetaDataService` tải danh mục gốc và lưu tiến trình; `SpikeMetaSession` cấu hình trận, đặt chỉ số cho mô phỏng rồi trả kết quả về luồng tiến trình. `base_data.json` hiện chứa 18 nhân vật, 11 bản ghi giai đoạn (ba giai đoạn hướng dẫn và tám giai đoạn thường) và sáu đối thủ PvP. Mục tiêu điểm của chế độ meta trong dữ liệu là 11, còn chế độ triển lãm cũ trong `SpikeSimulationManager` dùng 15. Hai giá trị gắn với hai luồng chơi khác nhau, không phải hai mô tả mâu thuẫn của cùng một trận.

Các thao tác tuyển và nâng cấp dựa trên dữ liệu lưu của người chơi; bản sao dự phòng `.bak` nhằm giảm nguy cơ mất tiến trình khi tệp chính bị hỏng. Đây là hệ thống lưu cục bộ. Mã `MatchRallyLogClient` có giao thức gửi nhật ký nhưng cấu hình mặc định đang tắt và URL là giá trị mẫu. Vì vậy, không thể trình bày truyền nhật ký tới VPS hay đồng bộ Firebase như một kết quả tích hợp đã kiểm chứng trong bản dựng này.

---

# CHƯƠNG 6. ĐÓNG GÓI, KIỂM THỬ, ĐÁNH GIÁ VÀ HƯỚNG PHÁT TRIỂN

## 6.1. Đóng gói cùng một lõi cho các nền tảng

`Simulation/CMakeLists.txt` gom các nguồn mô phỏng thành thư viện đối tượng `SpikeSimObjects`, sau đó dùng tập đối tượng đó để tạo `SpikeCrossCore` dạng thư viện chia sẻ. Unity nạp DLL Windows qua cầu nối có cơ chế sao chép vào thư mục tạm khi làm việc trong Editor; plugin Android đặt trong nhánh `arm64-v8a`. Cách đóng gói giảm nguy cơ hai nền tảng có hai bản luật chơi khác nhau. Tuy nhiên, dùng cùng nguồn C++ **không** tự đảm bảo bit dấu phẩy động giống hệt giữa MSVC `x86_64` và Clang `arm64-v8a`; muốn tuyên bố tính xác định chéo kiến trúc cần chạy bản ghi đầu vào giống nhau và so sánh trạng thái ở cả hai nền tảng.

`MainScene` của Axmol có vòng lặp và thao tác thử nghiệm riêng, không được biên dịch vào thư viện `SpikeCrossCore` của Unity. Do đó không nên đưa đường gọi của Axmol vào sơ đồ thư viện phát hành. `GameBuilder` của Unity liệt kê các cảnh được bật khi đóng gói; việc có lệnh build và plugin trên đĩa là chứng cứ cấu hình, còn một APK/EXE được cài và chạy trên thiết bị là kết quả cần tệp build và biên bản chạy riêng.

## 6.2. Thiết kế kiểm thử theo tầng

Các khóa `static_assert` xác nhận kích thước và offset trọng yếu của C-ABI lúc biên dịch; `NativeAbiLayout.Validate()` kiểm tra phía C# khi khởi tạo. `SimulationArchTest` và `SimulationNativeTest` kiểm tra giao diện, chu kỳ sống và đường tiến nhịp. `P02InputContractTest` chứa các trường hợp điều khiển, giao bóng, quỹ đạo, hành động, va chạm lưới và những cơ chế mới. Bộ chẩn đoán có kịch bản tái diễn trạng thái, còn `SimSnapshotCoverageTest` so sánh bản chụp JSON với các trường dữ liệu được khai báo trong lược đồ. Bên Unity, các bộ P02–P05 kiểm tra lần lượt điều khiển, hoạt ảnh/camera, phản hồi bóng và tiến trình meta; bộ `UnityDecoderHarness` kiểm tra giải mã độc lập .NET.

**Bảng 6.1. Đường kiểm thử và giới hạn của bằng chứng hiện có**

| Tầng | Hiện vật kiểm thử | Điều kiểm chứng được từ mã | Giới hạn khi viết kết quả |
|---|---|---|---|
| C++ native | `SimulationNativeTest`, `SimulationArchTest`, `P02InputContractTest` | Có kịch bản và điều kiện chấp nhận cho ABI, lifecycle, đầu vào, luật | Sự tồn tại của mã kiểm thử không chứng minh lượt chạy hiện tại đã PASS |
| JSON chẩn đoán | `SimSnapshotCoverageTest`, `SimDiagRunner` | Có phép duyệt lược đồ và kịch bản trạng thái | `coverage_report.json` kiểm tra trong kho có dấu hiệu khác phiên bản mã nguồn mới; cần tái chạy trước khi trích số checkpoint |
| C# độc lập | `UnityDecoderHarness` | Kiểm tra việc đọc JSON không phụ thuộc Editor | Cần log gốc của đúng phiên bản khi dẫn số lượt PASS |
| Unity Editor | P02, P03, P04, P05 | Có phép thử EditMode/PlayMode cho client và meta | Không thay thế kiểm thử APK trên Android thật hoặc đánh giá người chơi |

Trong CMake hiện tại, ba trường hợp P02 được đăng ký với CTest; `P02ConfiguredSpikeAcceptance` có mã thoát cho trạng thái *skip*. Những chương trình native khác có thể được biên dịch và chạy riêng, nhưng không thể suy rằng `ctest` mặc định đã chạy toàn bộ chúng. Một bài thử pha bóng tự nhiên được đánh dấu `BLOCKED` trong mã P02 cũng không thể biến thành `PASS` chỉ vì các bài thử hợp đồng khác đạt. Đây là giới hạn cần nêu khi tổng hợp kết quả.

## 6.3. Kết quả được báo cáo và mức xác nhận

Báo cáo triển khai nội bộ ngày 06/12/2026 ghi nhận bộ kiểm thử Unity P02–P05 có `totalFailed = 0`, bộ giải mã độc lập đạt `19/19` phần và một phép đo trên Windows cho bước C++ thuần, bước C-ABI cùng bảng dữ liệu Unity. Hồ sơ cũng ghi một phép quan sát PlayMode 180 khung hình với nhịp gần 60 FPS và không tăng bộ đếm thu gom rác trong cửa sổ quan sát. Đây là **kết quả được báo cáo**, không phải phép đo được tái tạo khi viết bản thảo. Một số số đếm trong tài liệu tháng 11/2026 như `67/67` checkpoint hay `258/258` assertion phản ánh bộ kiểm thử cũ và không được dùng làm kết quả của mã hiện tại.

Để chuyển các kết quả trên thành bảng thực nghiệm nộp bảo vệ, nhóm cần bổ sung lệnh chạy, mã phiên bản, cấu hình máy, log thô có thời điểm, cách tính trung bình/phân vị và lần đối chiếu độc lập. Đặc biệt cần tách đo thời gian nhịp C++ với thời gian qua C-ABI và thời gian dựng hình của Unity. Phép đo trên Editor không suy ra tốc độ khung hình, nhiệt độ, tiêu thụ RAM hoặc thời lượng pin trên Android thật. Kết quả “cùng đầu vào cho cùng trạng thái” được ghi trên Windows cũng không chứng minh tính đồng nhất bit giữa Windows và Android.

**Bảng 6.2. Những nhận định có thể và chưa thể rút ra**

| Nhận định | Trạng thái chứng cứ |
|---|---|
| Bố cục `36/156/4772` byte và union offset `+124` | Được khóa trực tiếp bằng `static_assert` trong mã |
| Có đường thực thi C++ → Unity và các bộ kiểm thử P02–P05 | Xác nhận từ mã nguồn và cấu hình |
| Các lượt kiểm thử và số liệu hiệu năng nêu trong báo cáo 06/12/2026 | Đã có hồ sơ báo cáo; cần log gốc và nhóm xác nhận phiên bản |
| 10.000 trận đồng thời trong khoảng bộ nhớ/CPU cụ thể | `[MISSING: mã benchmark, log thô, phần cứng và phương pháp đo]` |
| Tính xác định bit chéo Windows–Android | `[MISSING: bản ghi đầu vào và kết quả đối chiếu trên hai kiến trúc]` |
| Hệ thống PvP máy chủ, Bot học máy ba cấp và Firebase đang hoạt động trong client | `[MISSING: kho mã nhánh tương ứng, cấu hình bật, log tích hợp và kết quả thử nghiệm]` |

## 6.4. Đánh đổi kỹ thuật và hướng phát triển

Quỹ đạo parabol giải tích mang lại công thức dự báo điểm rơi và chi phí cập nhật thấp; đổi lại, lực cản, xoáy và tương tác bóng–môi trường chưa được biểu diễn như trong một bộ giải vật lý tổng quát. Hợp đồng nhị phân phẳng giúp truyền trạng thái mỗi nhịp với bố cục rõ ràng, nhưng mọi thay đổi trường đều cần khóa offset, cập nhật C++/C# đồng bộ và kiểm thử tương thích. Bản chụp JSON đầy đủ thuận tiện cho chẩn đoán và kiểm toán lược đồ, nhưng lớn hơn và không phải gói mạng tối ưu. Việc đặt một trận tại `DEFAULT_MATCH = 0` đơn giản hóa giai đoạn client 1v1; chuyển sang nhiều trận phải loại bỏ truy cập trạng thái ngầm theo khóa mặc định và kiểm tra cô lập bộ nhớ từng trận.

Các hướng phát triển có căn cứ từ ranh giới hiện hành gồm: xây dựng bộ quản lý `Chunk` cho nhiều trận, xác định giao thức đầu vào/bản chụp máy chủ, đo và xử lý sai khác dấu phẩy động giữa nền tảng, nội suy hình ảnh giữa hai bản chụp mà không thay trạng thái gameplay, kiểm thử thiết bị Android thật, và tích hợp Bot học máy qua cùng ranh giới `CharacterIntent`. Nếu nhóm sử dụng dữ liệu hành vi để huấn luyện, cần mô tả cách chia tập theo pha bóng/trận, tránh rò rỉ dữ liệu giữa tập huấn luyện và đánh giá, công bố nhãn và số lượng mẫu thực tế, cũng như kết quả so với Bot luật cơ sở. Các bước đó là **kế hoạch**, chưa được trình bày như kết quả của lõi đang chạy.

**Đánh giá của nhóm tác giả:** `[MISSING: nhóm xác nhận mục tiêu nào đã đạt theo tiêu chí đặt trước, giới hạn nào ảnh hưởng kết luận, và đóng góp kỹ thuật nào nhóm chịu trách nhiệm]`.

## Kết luận kỹ thuật của bản thảo

Đường triển khai đã xác nhận bằng mã nguồn gồm một lõi mô phỏng C++20 chạy nhịp cố định, một hợp đồng nhị phân được khóa kích thước, một bảng công bố trạng thái ở Unity và các bộ tiêu thụ trình diễn theo trách nhiệm. Bên cạnh pha bóng cơ bản, phiên bản hiện tại còn có giao bóng tấn công hai giai đoạn, điều khiển trượt, thể lực, hướng dẫn tương tác và tiến trình cục bộ. Các thay đổi này làm cho đề cương tháng 11/2026 không còn đủ chính xác để dùng trực tiếp làm mô tả hiện trạng. Kết luận định lượng về hiệu năng, mức độ ổn định trên Android và mức đạt mục tiêu của đồ án chỉ có thể hoàn tất sau khi nhóm xác nhận bằng chứng còn thiếu ở Bảng 6.2 và đưa ra đánh giá của mình.

---

## Tài liệu và hiện vật đối chiếu nội bộ

Các mã dưới đây chỉ đến hiện vật của chính dự án, không thay thế tài liệu học thuật về ECS, mô phỏng tất định, giao diện ABI hoặc đánh giá người dùng.

| Mã | Hiện vật | Vai trò |
|---|---|---|
| [M1] | `core-os-lib/Source/Simulation/SimulationRuntime.cpp`, `SimulationApi.h/.cpp`, `SpikeNativeApi.h/.cpp` | Vòng lặp, hợp đồng native và bản chụp |
| [M2] | `core-os-lib/Source/ECSCore/`, `System/`, `Config/`, `Utils/` | Kho dữ liệu, hệ thống, quỹ đạo và cấu hình |
| [M3] | `presentation layer/TheSpike/My project/Assets/Scripts/Native/SpikeNativeBridge.cs`, `Assets/Table/SimulationDataTable.cs` | Cầu nối C# và công bố trạng thái |
| [M4] | `presentation layer/TheSpike/My project/Assets/Scripts/Simulation/`, `Presentation/`, `Scripts/Camera/`, `Scripts/Feedback/` | Điều khiển và trình diễn trận |
| [M5] | `presentation layer/TheSpike/My project/Assets/Scripts/Meta/`, `Scripts/UI/Meta/`, `Scripts/Tutorial/`, `StreamingAssets/base_data.json` | Tiến trình, giao diện ngoài trận, hướng dẫn |
| [M6] | `core-os-lib/Source/Simulation/*Test.cpp`, `Assets/Editor/P02*`–`P05*`, `GAME_COMPLETION_IMPLEMENTATION_REPORT.md` | Thiết kế kiểm thử và hồ sơ kết quả đã báo cáo |
| [M7] | `AI/*.py`, `AI/DataSet/`, `AI/RallyDataSet/`, `AI/NormalizedRallyDataSet/`, `AI/FinalRallyDataSet/` | Tiền xử lý dữ liệu pha bóng, chưa phải bằng chứng Bot học máy đã tích hợp |

`[MISSING: danh mục tài liệu học thuật/chuẩn kỹ thuật mà nhóm đã thực sự đọc, thông tin xuất bản và vị trí trích dẫn cho phần cơ sở lý thuyết]`.

## Phụ lục A. Ma trận truy vết các sai khác với đề cương gốc

| Nội dung đề cương ngày 19/11/2026 | Hiện trạng dùng trong bản thảo | Căn cứ ưu tiên |
|---|---|---|
| `Input` gồm trục, bitmask, thời gian giữ | `buttonCount + buttonIds[8]` | `SimulationApi.h` |
| `data` gồm 30 thực thể | `entities[4]`, trạng thái và bộ đệm JSON | `SimulationApi.h` |
| `PPM = 100` | `80 px/m` | `SystemConf.h`, `CourtGeometry.cs` |
| Bóng `16,8 px` | Kích thước va chạm native `28,8 px` | `MatchObjectConfig.h`; hằng cũ còn ở `CourtGeometry.cs` |
| Nhảy đi lên `0,75 s` | Mốc chuẩn `0,45 s`, biến đổi theo chỉ số | `SystemConf.h`, `JumpStartSystem.cpp` |
| Chuyển động chậm `1/6`, `500 ms` | Cấu hình hiện tại `1/10`, `167 ms` cho `Spike` hợp lệ | `SystemConf.h`, `TrajectoryUpdate.cpp` |
| Chỉ AABB rời rạc | Có kẹp quét chuyên biệt tại lưới | `ApplyIntentToComponent.h`, `UpdateTrajectoryByCollision.cpp` |
| Bộ kiểm thử P02–P04 tổng `258/258` | Bộ kiểm thử hiện có P02–P05; số kết quả phải gắn phiên bản và log | Nguồn kiểm thử Unity, báo cáo 06/12/2026 |
| Một chế độ đến 15 điểm | Meta mục tiêu 11, triển lãm 15 | `base_data.json`, `SpikeSimulationManager.cs` |

## Phụ lục B. Việc cần nhóm tác giả xác nhận trước khi nộp

1. Tên đề tài chính thức, danh tính và phân công của từng thành viên, tên giảng viên hướng dẫn, quy định trình bày của Khoa.
2. Lập luận riêng của nhóm về đóng góp, mức đạt mục tiêu và kết luận ở mục 6.4; không điền thay bằng một kết quả định lượng chưa đo.
3. Log gốc và phiên bản cho các số liệu trong báo cáo triển khai 06/12/2026; kết quả chạy lại bộ kiểm thử hiện tại; kiểm thử Android trên thiết bị thật.
4. Tài liệu và kết quả của các nhánh server, AI học máy nếu muốn đưa chúng vào phần **đã triển khai** của đồ án nhóm.
5. Tài liệu tham khảo học thuật được nhóm đọc, đối chiếu và trích dẫn theo quy định của Khoa.




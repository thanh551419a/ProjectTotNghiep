# Bộ Câu Hỏi Phỏng Vấn Kỹ Thuật Phát Sinh Trực Tiếp Từ CV & Đáp Án Bảo Vệ

> **Chiến thuật vàng khi đi phỏng vấn:** Mọi dòng trên 3 bản CV mới của bạn đều đã được gọt sạch các "bẫy" về UI/VFX Unity hay ML của đồng đội. Do đó, **90% câu hỏi của Tech Lead sẽ đánh thẳng vào đúng 5 vùng bạn mạnh nhất (8/10 – 10/10)** dưới đây!

---

## PHẦN 1 — CÂU HỎI XOÁY SÂU VÀO `VOLLEY ACE 2D` (C++20 ECS & VẬT LÝ)

### Câu 1: "Em viết trong CV là tự cài đặt `Sparse-Set ECS (ComponentPool<T>)`. Hãy vẽ cấu trúc bộ nhớ của nó và giải thích tại sao tra cứu lẫn xóa đều là $O(1)$?"
- **Cách trả lời chuẩn Senior:**
  - Mỗi `ComponentPool<T>` quản lý 3 mảng `std::vector` liền kề:
    1. `denseData` (`std::vector<T>`): chứa dữ liệu thực tế của component nằm sát nhau trong RAM (tối ưu `L1/L2 CPU cache` khi duyệt vòng lặp hệ thống).
    2. `denseEntities` (`std::vector<EntityId>`): ánh xạ ngược từ vị trí `idx` trong `denseData` về `EntityId`.
    3. `sparse` (`std::vector<int>` hoặc bảng chỉ mục theo `EntityId`): tại ô `sparse[entityId]` lưu chỉ số `idx` trỏ vào `denseData` (hoặc `-1` nếu entity không có component này).
  - **Tra cứu `Get(entityId)`:** Kiểm tra `idx = sparse[entityId]`, trả về `denseData[idx]` → **$O(1)$**, không nhảy con trỏ như cây hay `std::unordered_map`.
  - **Xóa `Remove(entityId)` (Swap-and-Pop):** Đổi chỗ phần tử cuối mảng `last = denseData.back()` vào vị trí `idx` cần xóa, cập nhật `sparse[lastEntity] = idx`, rồi `pop_back()` → **$O(1)$** và mảng `denseData` luôn đặc khít 100%!

### Câu 2: "Tại sao em lại tách `ComponentStorage` (15 pool) và `IntentStorage` (3 pool) thay vì nhét chung vào một Storage?"
- **Cách trả lời:**
  - Đây là bài toán phân tách **vòng đời dữ liệu (Data Lifetime)** và **thứ tự phụ thuộc giữa các System**:
    - `ComponentStorage` giữ trạng thái bền vững xuyên suốt các frame (tọa độ `pos`, hệ số quỹ đạo `a, b, c`, điểm số, thời gian hồi chiêu).
    - `IntentStorage` chỉ sống trong **đúng 1 nhịp `1/60s`** (`CharacterIntent`, `VelocityIntent`, `WorldImpactIntent`) và bị gọi `IntentStorage::clear()` ngay ở Bước 1 đầu mỗi tick.
  - Nhờ tách riêng, cả `PlayerInputSystem` lẫn `AIInputSystem` đều xuất ra cùng một định dạng `CharacterIntent { moveX, finalIntent }`. Các System vật lý phía sau không cần biết bên điều khiển là người chơi hay Bot, giúp đổi chế độ `Player vs Bot` hoặc `Bot vs Bot` cực kỳ sạch mà không đụng vào code vật lý.

### Câu 3 (Vũ khí thực chiến 4 tiếng của bạn!): "Kể về bug khó nhất em từng tự debug trong dự án C++?"
- **Cách trả lời theo chuẩn STAR (100% trải nghiệm thật của bạn):**
  - **Situation:** Trong *Volley Ace 2D*, tấm lưới ở giữa sân khá mỏng, còn cú đập bóng (`Spike`) có vận tốc ngang rất lớn. Khi test, thỉnh thoảng bóng bay vào lưới bị **kẹt cứng trên lưới và rung tại chỗ mãi không rơi xuống**.
  - **Task & 4-Hour Investigation:** Em tự log tọa độ bóng và vận tốc qua từng tick suốt 4 tiếng để truy nguyên nhân. Em phát hiện ở tick $t$, bóng di chuyển lún sâu vào bên trong hộp AABB của lưới; hệ thống va chạm phát hiện `CheckAABB == true` nên đảo dấu vận tốc ngang `speed = -speed`. Tuy nhiên ở tick $t+1$ tiếp theo, bước dịch chuyển một nhịp chưa đủ đưa tâm/cạnh bóng thoát hoàn toàn ra khỏi vùng AABB của lưới! Thế là `CheckAABB` lại trả về `true` lần nữa và đảo `-speed` ngược lại thành `+speed` → tạo thành **vòng lặp phản xạ đảo dấu vô hạn** ngay bên trong lưới!
  - **Action & Result:** Để triệt tiêu tận gốc, em không chỉ đảo dấu vận tốc mà phải **giải quyết vị trí tiếp xúc**: kiểm tra đoạn quét ngang khi bóng cắt biên lưới, phân biệt rõ mặt chạm đỉnh lưới (`Top`) hay mặt bên (`Side`) dựa vào độ chồng lấn nông hơn, rồi **kẹp/đẩy tọa độ bóng ra sát mép mặt va chạm** theo đúng hướng bật ra để ở tick kế tiếp bóng chắc chắn thoát khỏi vùng phản xạ lặp. Sau đó lỗi kẹt lưới biến mất 100% ở mọi tốc độ đập.

### Câu 4: "Tại sao em tính quỹ đạo bóng bằng hàm parabol giải tích $y = ax^2 + bx + c$ thay vì tích phân Euler `vy -= g * dt; y += vy * dt` như bình thường?"
- **Cách trả lời:**
  - Trong game bóng chuyền nhịp độ nhanh, cả thiết kế cảm giác đập bóng lẫn Bot AI đều cần **biết chính xác điểm rơi mục tiêu** và **độ cao đỉnh parabol (`apex`)** ngay tại khoảnh khắc chạm bóng (ví dụ chuyền hai `Set` phải dựng bóng đúng tầm nhảy trước lưới, hay `Spike` cắm xuống đúng sân đối phương theo chỉ số `ATK`).
  - Dùng phương trình giải tích $y = ax^2 + bx + c$ cho phép kiểm soát trực tiếp độ mở `a`, đỉnh cao và giải nghiệm điểm rơi $y = y_{\text{floor}}$ bằng công thức bậc hai trong $O(1)$ mà không bị sai số tích lũy từng bước `dt`. Khi bóng chạm lưới hoặc đập sàn nảy lên 2 giai đoạn, em chỉ cần cập nhật lại bộ hệ số `(a, b, c, speed)` mới tính từ tọa độ va chạm hiện tại.

### Câu 5: "Con số `1.134 µs/tick` và `827x real-time` em đo như thế nào? Tại sao khi bật Slow-Motion không bị ghi trùng frame log?"
- **Cách trả lời:**
  - Em đo bằng công cụ chạy console C++ không giao diện (`headless runner`) biên dịch ở chế độ Release x64, cho 2 Bot đánh trọn vẹn hàng nghìn tick liên tục và lấy tổng thời gian CPU chia cho tổng số nhịp mô phỏng vật lý (`~49.605 ticks/s` cho cả trận đấu có AI, tương đương gấp `827` lần tốc độ `60 ticks/s` thời gian thực).
  - Về Slow-Motion: khi có pha đập bóng làm chậm thế giới còn `1/6` hoặc `1/10` tốc độ, tầng hiển thị vẫn gọi hàm cập nhật ở `60 FPS` để bắt kịp nút bấm của người chơi (`_frameNumber++`), nhưng chỉ những nhịp vượt qua cổng chia Slow-Motion mới thực sự chạy 16 bước vật lý và tăng `_physicsTick++`. Hệ thống ghi log chỉ xuất dữ liệu khi `_physicsTick` tăng, nên không bao giờ sinh frame vật lý trùng lặp.

---

## PHẦN 2 — CÂU HỎI VỀ `CONTRAST` (VẬT LÝ AABB 2D & KIẾN TRÚC OOP TẠI VIỆN CDIT)

### Câu 6: "Tại sao trong *Contrast* em lại tắt `Physics2D` của Unity để tự viết va chạm AABB bằng C#?"
- **Cách trả lời:**
  - Cơ chế cốt lõi mà Game Designer đưa ra trong *Contrast* là **đảo pha màu sắc**: nhân vật màu Đen đi xuyên qua bệ Đen nhưng đứng trên bệ Trắng, và người chơi được phép bấm đổi màu Đen ↔ Trắng **ngay khi đang nằm lơ lửng bên trong một chiếc bệ**.
  - Nếu dùng `Rigidbody2D` + `BoxCollider2D` mặc định của Unity, ngay khoảnh khắc bật lại collider khi hai hình chữ nhật đang chồng lấn sâu, solver `Depenetration` của Box2D sẽ sinh xung lực đẩy cực lớn bắn nhân vật bay xuyên tường hoặc rung giật mất kiểm soát.
  - Tự viết bộ giải AABB tất định cho phép em định nghĩa luật gameplay chính xác theo toán hình học: tính diện tích phần giao nhau `overlapArea / playerArea`. Nếu chồng lấn `< 50%`, em tính vector dịch chuyển tối thiểu (**MTV**) dọc theo trục có độ lún nông hơn (`min(overlapX, overlapY)`) để đẩy nhẹ nhân vật trượt ra ngoài; nếu chồng lấn `>= 50%`, hệ thống chuyển thẳng sang trạng thái bị kẹt (`crush`) một cách nhất quán 100%.

### Câu 7: "Giải thích chi tiết dòng trong CV: *'direction-ordered moving-platform rider carry (Y-first rising, X-first descending)'*?"
- **Cách trả lời:**
  - Khi nhân vật đứng trên một chiếc bệ chuyển động chéo hoặc chuyển động tròn $(\Delta x, \Delta y)$:
    - Nếu **bệ đang đi lên ($\Delta y > 0$)** mà ta dịch nhân vật theo trục `X` trước, cạnh ngang nhân vật có thể đâm vào mặt bên của chính chiếc bệ đang nhô lên hoặc vật cản kề bên trước khi kịp được nâng lên cao → vì vậy khi đi lên phải **nâng theo trục `Y` trước rồi mới dịch `X`**.
    - Ngược lại, nếu **bệ đang đi xuống ($\Delta y \le 0$)**, dịch theo trục `X` trước rồi mới hạ `Y` giúp chân nhân vật bám sát mặt trên của bệ mà không bị hẫng chân rơi tự do từng nhịp nhỏ (micro-bounce jitter).

### Câu 8: "Khi hạ phiên bản *Contrast* từ Unity 6 về Unity 2019.4 LTS tại CDIT, em gặp những khác biệt kỹ thuật nào?"
- **Cách trả lời:**
  - Khoảng cách 6 năm giữa hai bản Engine tạo ra 3 nhóm lỗi chính mà em trực tiếp xử lý thông qua lớp bọc tương thích (`UnityCompat`):
    1. **Ngôn ngữ C#:** Unity 6 hỗ trợ C# 9.0 (target-typed `new()`, pattern matching mới, `init`), trong khi Unity 2019.4 khóa ở **C# 7.3**, phải chuẩn hóa lại cú pháp.
    2. **API Engine bị đổi tên/loại bỏ:** Ví dụ `Object.FindFirstObjectByType<T>()` trên Unity 6 không tồn tại ở 2019.4 (phải dùng `#if` chuyển về `FindObjectOfType<T>()`), font mặc định `LegacyRuntime.ttf` trên Unity 6 phải fallback về `Arial.ttf` trên 2019.4.
    3. **Khác biệt hệ thống Input & UI EventSystem:** Biên độ delta chuột giữa Input mới của Unity 6 và Legacy Input Manager trên Unity 2019.4 khác đơn vị tỉ lệ, phải chuẩn hóa lại để thao tác kéo thả hoạt động đồng nhất.

---

## PHẦN 3 — CÂU HỎI "NHẠY CẢM" VỀ VIỆC DÙNG AI & KỸ NĂNG UNITY (`6/10`)

### Câu 9: "Trong dự án của em có sử dụng công cụ AI hỗ trợ code không? Phần nào em tự làm, phần nào dùng AI?"
- **Cách trả lời trung thực, ghi điểm cực mạnh với Tech Lead:**
  - *"Dạ em có sử dụng AI rất chủ động nhưng phân tách ranh giới cực kỳ rõ ràng ạ:*
    - *Toàn bộ **kiến trúc lõi C++ Sparse-Set ECS**, tách `ComponentStorage`/`IntentStorage`, vòng lặp mô phỏng 16 bước, công thức quỹ đạo bóng parabol, debug va chạm lưới và **bộ giải va chạm AABB 2D** của Contrast là do em tự thiết kế và nắm chắc 100% đến từng dòng logic. Thậm chí lõi C++ của Volley Ace 2D được em viết tay suốt hơn 3 tháng trên Axmol trước khi tích hợp lên Unity.*
    - *Ngược lại, ở tầng **giao diện hiển thị, hiệu ứng hình ảnh/âm thanh trên Unity** và các đoạn code boilerplate lặp đi lặp lại, em đóng vai trò **thiết kế sơ đồ lớp OOP, quy định hợp đồng dữ liệu đầu vào/đầu ra**, giao cho AI sinh code giao diện rồi em đọc review và viết/chạy test kiểm chứng dữ liệu. Nhờ cách đó một mình em mới hoàn thiện kịp bản game hoàn chỉnh đẩy lên Google Play, trong khi phần lõi kỹ thuật quan trọng nhất vẫn hoàn toàn nằm trong tay em."*
  - *(Ghi chú: Các Senior Lead năm 2026 đánh giá RẤT CAO ứng viên biết làm kiến trúc sư kiểm soát AI thay vì giấu giếm rồi không giải thích được code UI!).*

### Câu 10: "Nếu điểm Unity của em hiện tại khoảng 6/10 so với 8/10 ở C++ và DSA, tại sao công ty nên nhận em vào dự án có dùng Unity?"
- **Cách trả lời:**
  - *"Bởi vì phần khó đào tạo nhất ở một lập trình viên game mới ra trường là **tư duy cấu trúc dữ liệu, giải thuật, toán vật lý 2D, quản lý bộ nhớ và thiết kế OOP sạch** — đó đều là những phần em đạt mức tốt và đã chứng minh qua 2 dự án thực tế. Còn các API đặc thù của Unity Editor (như Animator, Prefab workflow hay UI Canvas) khi vào dự án theo đúng coding convention của studio, em chỉ cần 2–3 tuần thực chiến là bắt kịp hoàn toàn."*

---

## PHẦN 4 — ÔN TẬP NHANH C++ / C# CỐT LÕI (BẢO VỆ ĐIỂM `8/10` LIVE TEST)

1. **Struct Alignment & `#pragma pack(4)` (Để bảo vệ cầu nối C-ABI trong 60 giây):**
   - Mặc định CPU căn chỉnh biến theo kích thước tự nhiên của kiểu dữ liệu (`int32`/`float` chia hết cho 4 byte, `double`/con trỏ 64-bit chia hết cho 8 byte). Nếu một struct chứa kiểu 8-byte xen kẽ kiểu 4-byte, C++ trên 64-bit có thể chèn 4 byte đệm (`padding`) khác với cách C# P/Invoke đọc, gây lệch toàn bộ các trường phía sau. Đặt `#pragma pack(push, 4)` ở C++ song hành với `[StructLayout(LayoutKind.Sequential, Pack = 4)]` bên C# ép cả hai bên căn chỉnh tối đa theo bội số 4 byte khớp nhau tuyệt đối, và kiểm tra ngay lúc biên dịch bằng `static_assert(sizeof(...) == ...)`.
2. **Tại sao `.dll` dùng cho Windows còn `.so` dùng cho Android?**
   - Windows sử dụng định dạng tệp thực thi **PE (Portable Executable)** với thư viện liên kết động `.dll` (`Dynamic-Link Library`), biên dịch cho kiến trúc CPU `x86_64`. Android chạy trên nhân **Linux** nên sử dụng định dạng **ELF (Executable and Linkable Format)** với thư viện chia sẻ `lib<Name>.so` (`Shared Object`), biên dịch chéo bằng Android NDK cho kiến trúc CPU di động `arm64-v8a`. Ở tầng C#, `[DllImport("SpikeCrossCore")]` tự động ánh xạ sang `SpikeCrossCore.dll` trên Windows và `libSpikeCrossCore.so` trên Android.
3. **Pointer Invalidation trên `std::vector`:**
   - Khi `push_back` vượt quá `capacity()`, `std::vector` cấp phát vùng nhớ mới lớn hơn, copy/move phần tử sang và giải phóng vùng nhớ cũ → **mọi con trỏ `T*` hoặc reference `T&` trỏ vào phần tử cũ đều thành dangling pointer (UB)**. Đó chính là lý do trong `ComponentPool<T>` của bạn ta lưu **`EntityId` / chỉ số `index` kiểu nguyên** thay vì giữ con trỏ `Component*` xuyên qua các frame!
4. **`struct` vs `class` trong C# (Tránh GC Spike trong vòng lặp 60 FPS):**
   - `struct` là **Value Type** (nằm trực tiếp trên Stack hoặc nằm liền kề bên trong mảng/struct cha, không sinh rác cho Garbage Collector khi truyền dữ liệu snapshot mỗi frame — lưu ý tránh ép kiểu `struct` sang `object`/interface không generic để không bị **Boxing** lên Heap). `class` là **Reference Type** cấp phát trên Managed Heap và chịu chi phí quét/thu gom của GC.

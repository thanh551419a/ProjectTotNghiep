# KHUNG SƯỜN BÁO CÁO ĐỒ ÁN TỐT NGHIỆP (CHUẨN KỸ THUẬT TRONG GAME)
**Đề tài:** *Thiết kế và Xây dựng Thư viện Lõi Mô Phỏng Bóng Chuyền Tất Định Đa Mục Tiêu (Headless C++20 ECS Simulation Core) Kết Hợp Tầng Trình Diễn Unity 2.5D Đa Nền Tảng (The Spike Cross Remastered)*

**Ngày chuẩn hóa:** `2026-11-19`  
**Phạm vi tài liệu:** Chỉ tập trung 100% vào kiến trúc phần mềm của Game, cơ sở toán học – vật lý, thiết kế hệ thống ECS C++20, cầu nối nhị phân C-ABI, hệ thống điều khiển – giao diện – đồ họa 2.5D – âm thanh trên Unity và kết quả kiểm thử thực nghiệm của dự án.

---

## MỤC LỤC KHUNG SƯỜN BÁO CÁO (6 CHƯƠNG)

- **CHƯƠNG 1: TỔNG QUAN ĐỀ TÀI & ĐỊNH HƯỚNG KIẾN TRÚC THƯ VIỆN MÔ PHỎNG ĐA MỤC TIÊU (`OS-SIM LIB`)**
- **CHƯƠNG 2: KIẾN TRÚC PHẦN MỀM 3 TẦNG, LUỒNG DỮ LIỆU MỘT CHIỀU & GIAO TIẾP NHỊ PHÂN C-ABI (`C++` $\leftrightarrow$ `UNITY`)**
- **CHƯƠNG 3: THIẾT KẾ LÕI MÔ PHỎNG C++20 ECS, MÔ HÌNH TOÁN HỌC QUỸ ĐẠO PARABOL & LUẬT GAMEPLAY**
- **CHƯƠNG 4: HỆ THỐNG ĐIỀU KHIỂN ĐA NGUỒN, CƠ CHẾ PHÍM NGỮ CẢNH, CUSTOM UI & CÔNG CỤ CÂN BẰNG GAME TRONG RAM**
- **CHƯƠNG 5: TẦNG TRÌNH DIỄN ĐỒ HỌA 2.5D, ANIMATION, CAMERA THÔNG MINH, HIỆU ỨNG VFX & ÂM THANH THỦ TỤC**
- **CHƯƠNG 6: ĐÓNG GÓI ĐA NỀN TẢNG (`WINDOWS / ANDROID`), KIỂM THỬ THỰC NGHIỆM, ĐÁNH GIÁ KỸ THUẬT & HƯỚNG PHÁT TRIỂN**

---

## CHƯƠNG 1: TỔNG QUAN ĐỀ TÀI & ĐỊNH HƯỚNG KIẾN TRÚC THƯ VIỆN MÔ PHỎNG ĐA MỤC TIÊU (`OS-SIM LIB`)

### 1.1. Lý do chọn đề tài & Bài toán kỹ thuật trong Game thể thao nhịp độ cao
Trong các tựa game thể thao đối kháng tốc độ cao như bóng chuyền 2D/2.5D (lấy cảm hứng từ *The Spike Cross*), quả bóng thường xuyên di chuyển ở vận tốc từ `80 km/h` đến trên `160 km/h` với thời gian một pha đập bóng chạm sàn chỉ kéo dài từ `0.15s` đến `0.45s`. Nếu viết trực tiếp toàn bộ logic vật lý, quỹ đạo bóng, xét va chạm và luật thi đấu vào các script của Game Engine (như `MonoBehaviour` của Unity), hệ thống sẽ gặp phải 4 hạn chế lớn:
1. **Sai lệch vật lý theo tốc độ khung hình (`FPS-Dependent Drift`):** Độ cao nhảy và đường bay của bóng bị thay đổi khi thiết bị chạy ở `30 FPS`, `60 FPS` hoặc `120 FPS`.
2. **Không thể tách riêng làm Server PvP nhẹ:** Một máy chủ Dedicated Server cho chế độ đấu mạng (PvP) không thể gánh toàn bộ bộ máy render đồ họa của Unity cho hàng nghìn phòng đấu cùng lúc.
3. **Không thể chạy tua nhanh để Huấn luyện AI (`Headless Fast-Forward`):** Việc huấn luyện AI học tăng cường (Reinforcement Learning) hoặc học bắt chước (Imitation Learning) cần chạy mô phỏng hàng chục nghìn bước/giây mà không cần hiển thị hình ảnh.
4. **Phụ thuộc chặt vào một Engine duy nhất:** Không thể mang cùng một lõi gameplay sang một engine khác (như Axmol C++ hay Unreal) mà không phải viết lại từ đầu.

### 1.2. Mục tiêu của đồ án: Một Lõi Mô Phỏng Độc Lập (`OS-Sim Lib`) — Bốn Môi Trường Khai Thác
Đồ án xây dựng một **Thư viện Lõi Mô Phỏng Tất Định Độc Lập Hệ Điều Hành (`Headless Deterministic OS-Simulation Library`)** bằng C++20 thuần túy, hoàn toàn không phụ thuộc vào thư viện đồ họa, nhằm phục vụ đồng thời 4 mục tiêu triển khai:

| Môi trường khai thác | Hình thức triển khai | Vai trò kỹ thuật trong dự án |
| :--- | :--- | :--- |
| **1. Game Client Offline (PC & Mobile)** | `SpikeCrossCore.dll` (Windows `x86_64`) & `libSpikeCrossCore.so` (Android `arm64-v8a`) | Nhúng vào **Unity 2.5D Client** làm tầng hiển thị đồ họa, âm thanh và thu thập thao tác cảm ứng/bàn phím. |
| **2. Dedicated Server (PvP Online)** | Thư viện C++20 chạy độc lập không giao diện (`Headless Native Library`) | Xử lý vòng lặp vật lý và luật thi đấu trên máy chủ (`Server-Authoritative`), chống gian lận từ phía người chơi. |
| **3. Môi trường Huấn luyện AI (`AI Training`)** | Chạy `Sim_Tick` tốc độ cao kèm chuẩn hóa bản ghi hành vi | Hỗ trợ kỹ thuật **Cắt bỏ thời gian chết (`Dead-Time Frame Stripping`)**: tự động loại bỏ các frame chờ ngẫu nhiên giữa thời điểm bóng chết (`Event Die`, ví dụ frame `1440`) và thời điểm giao bóng (`Event Serve`, ví dụ frame `1500`), ghép sát hai sự kiện nhân quả để huấn luyện AI nhanh và chính xác. |
| **4. Môi trường Kiểm thử Trực quan C++ (`Axmol Testbed`)** | Tích hợp với **Axmol Engine** trên Visual Studio 2022 | Giúp kiểm tra trực tiếp công thức toán học, hộp va chạm AABB và máy trạng thái ngay trong C++ trước khi đóng gói sang Unity. |

---

## CHƯƠNG 2: KIẾN TRÚC PHẦN MỀM 3 TẦNG, LUỒNG DỮ LIỆU MỘT CHIỀU & GIAO TIẾP NHỊ PHÂN C-ABI (`C++` $\leftrightarrow$ `UNITY`)

### 2.1. Kiến trúc Phần mềm 3 Tầng & Luồng Dữ Liệu Một Chiều (`Unidirectional Data Flow`)
Trò chơi được thiết kế theo kiến trúc 3 tầng tách biệt hoàn toàn giữa **Điều khiển (Input)**, **Mô phỏng Vật lý – Logic (Simulation Core)** và **Trình diễn Đồ họa – Âm thanh (Presentation)**, vận hành ở bước thời gian cố định `60 Hz` (`dt = 1/60s = 0.0166667s`):

```
[TẦNG 1: THU THẬP ĐIỀU KHIỂN (INPUT ADAPTER — UNITY C#)]
  Cảm ứng đa điểm (Buttons / Radial Spike / Capsule Slider) + Bàn phím
        │  Đóng gói vào struct phẳng NativeSimInput (36 bytes, Pack = 4)
        ▼
[TẦNG 2: LÕI MÔ PHỎNG TẤT ĐỊNH (HEADLESS C++20 ECS CORE & C-ABI)]
  Hàm P/Invoke: SpikeNativeBridge.Get_data(input) -> Sim_Tick(handle, &input, &outData)
        │  Cập nhật ECS 9 bước: Input -> Serving -> Movement -> Collision
        │                    -> Trajectory -> BallMovement -> GameRule -> Event -> CleanUp
        │  Xuất trạng thái toàn trận đấu ra struct phẳng NativeSimData (4772 bytes, Pack = 4)
        ▼
[TẦNG 3: KHO DỮ LIỆU HAI BỘ ĐỆM & TRÌNH DIỄN CHỈ-ĐỌC (READ-ONLY PRESENTATION — UNITY C#)]
  SimulationDataTable.CommitTick() (Hoán đổi O(1) bộ đệm Current <-> Previous, phát sự kiện)
        ├──► SimulationEntityReader [Order 100]: Cập nhật Transform & Co giãn nhân vật khớp khung va chạm
        ├──► BallFeedbackPresenter  [Order 105]: Quả bóng sắt 3D, Ribbon Trail >= 80km/h, VFX & Âm thanh PCM
        ├──► CharacterAnimationBinder[Order 110]: Máy trạng thái Animator 9 clips & Hiệu ứng Boom Jump
        └──► CameraFollow           [Order 200]: Camera thông minh 2 chế độ theo tỷ lệ khung hình chuẩn
```

### 2.2. Thiết kế Hợp đồng Nhị phân C-ABI (`36B` / `156B` / `4772B` — `Pack = 4`)
Để truyền dữ liệu giữa C++ ([SimulationApi.h](file:///y:/Learn/ProjectTotNghiep/MyGame/Source/Simulation/SimulationApi.h#L18-L168)) và C# ([SpikeNativeBridge.cs](file:///y:/Learn/ProjectTotNghiep/Unity/TheSpike/My%20project/Assets/Scripts/Simulation/SpikeNativeBridge.cs#L15-L343)) mà không tốn chi phí tuần tự hóa (Zero-Serialization Overhead) và không sinh rác bộ nhớ (Zero GC Allocation), toàn bộ dữ liệu giao tiếp được định nghĩa dưới dạng cấu trúc phẳng (`Blittable Structs`) với căn lề `4 bytes` (`#pragma pack(push, 4)` ở C++ và `[StructLayout(LayoutKind.Sequential, Pack = 4)]` ở C#):

1. **Gói tin Điều khiển Đầu vào `NativeSimInput` (`36 bytes`):**
   - `axisX` (`4B float`), `axisY` (`4B float`): Giá trị trục di chuyển ngang/dọc $\in [-1.0, +1.0]$.
   - `buttonsBitmask` (`4B uint`): Mặt nạ bit trạng thái các nút đang giữ.
   - `holdDuration` (`4B float`): Thời gian giữ nút tính bằng giây.
   - `buttonId` (`4B int`): Mã hành động chủ đạo trong tick (`0 = None`, `1 = MoveLeft`, `2 = MoveRight`, `3 = Serve`, `4 = Bump/Receive`, `5 = Jump`, `6 = SpikeLight`, `7 = SpikeMedium`, `8 = SpikeStrong`, `9 = JumpSpike`).
   - `reserved[4]` (`16B int[4]`): Vùng đệm dự phòng mở rộng.
2. **Gói tin Thực thể `NativeSimEntity` (`156 bytes`):**
   - Định danh & Phân loại: `id[64]` (`64B`), `tag` (`4B`), `active` (`4B`).
   - Trạng thái Vật lý & Hộp va chạm AABB: `x, y, z` (`12B`), `vx, vy, vz` (`12B`), `sizeX, sizeY` (`8B`), `targetSpeedX, targetSpeedY` (`8B`), `velVecX, velVecY, velVecZ` (`12B`).
   - Thông số Quỹ đạo Bóng & Bám dính: `ballLandingX` (`4B`), `ballFlightTimeElapsed` (`4B`), `ballTimeToLanding` (`4B`), `attachTargetId` (`4B`), `attachOffsetX, attachOffsetY` (`8B`).
   - Trạng thái Hành động & Không trung: `stateFrame` (`4B`), `isGrounded` (`2B short`: `1 = Chạm đất`, `0 = Trên không`), `airborneState` (`2B short`: `0 = None`, `1 = JumpUp`, `2 = Fall`).
3. **Bảng Trạng thái Toàn Trận đấu `NativeSimData` (`4772 bytes`):**
   - Header trận đấu (`48 bytes`): `tickIndex`, `deltaTime`, `playerScore`, `opponentScore`, `matchState`, `lastScorerTeam`, `servingTeam`, `rallyCount`, `ballTouchCountTeamA`, `ballTouchCountTeamB`, `entityCount`, `reservedHeader`.
   - Mảng thực thể cố định `entities[30]` (`30 × 156 = 4680 bytes`).
   - Vùng dự phòng cuối `reservedTail[11]` (`44 bytes`).
4. **Gói tin Chỉ số Nhân vật `NativeCharacterStats` (`20 bytes`):**
   - Gồm 5 trường `float`: `attack`, `speed`, `defense`, `JumpPower`, `stamina`. Đi kèm 3 hàm C-API (`Sim_GetCharacterStats`, `Sim_SetCharacterStats`, `Sim_ResetCharacterStats`) cho phép đọc/ghi chỉ số nhân vật trực tiếp trong RAM.

### 2.3. Kho Dữ Liệu Hai Bộ Đệm (`SimulationDataTable`) & Quy Đổi Tọa Độ (`PPM = 100`)
- **Cơ chế Double-Buffering $O(1)$ ([SimulationDataTable.cs](file:///y:/Learn/ProjectTotNghiep/Unity/TheSpike/My%20project/Assets/Scripts/Simulation/SimulationDataTable.cs#L20-L335)):** Duy trì hai mảng `NativeSimEntity[30]` được cấp phát sẵn từ đầu (`_bufferA`, `_bufferB`). Mỗi khi nhận dữ liệu từ C++, bảng dữ liệu chỉ hoán đổi con trỏ giữa `_currentEntities` (tick hiện tại $t$) và `_previousEntities` (tick liền trước $t-1$), cho phép các hệ thống đồ họa phát hiện chính xác biên chuyển tiếp trạng thái (`SimulationTickDelta`: vừa chạm đất, vừa phát bóng, vừa ghi điểm, độ biến thiên vận tốc bóng $\Delta v$) mà không tốn bộ nhớ cấp phát động.
- **Quy đổi Hệ tọa độ Vật lý C++ sang Không gian Thế giới Unity ([SimulationEntityReader.cs](file:///y:/Learn/ProjectTotNghiep/Unity/TheSpike/My%20project/Assets/Scripts/Simulation/SimulationEntityReader.cs#L120-L154)):**
  - C++ Core tính toán trên đơn vị pixel vật lý với tỷ lệ $\text{PPM} = 100.0\text{ px/m}$, mặt đất tại $\text{MIN\_Y} = 200.0\text{ px}$, lưới tại $X = 0.0\text{ px}$, biên sân hai bên tại $[-800, +800]\text{ px}$.
  - Khi đưa lên không gian Unity 2.5D, tọa độ được ánh xạ tuyến tính đưa mặt sàn về đúng $Y_{\text{world}} = 0.0\text{ m}$:
    $$X_{\text{world}} = \frac{x_{\text{sim}}}{100.0}, \qquad Y_{\text{world}} = \frac{y_{\text{sim}} - 200.0}{100.0}, \qquad L_{\text{world}} = \frac{L_{\text{sim}}}{100.0}$$

### 2.4. Các Nguyên Tắc Thiết Kế Chống Xung Đột Trình Diễn Trên Unity
1. **Một điểm ghi Transform duy nhất (`Single-Writer Transform`):** Chỉ `SimulationEntityReader` được phép cập nhật `transform.position` và `transform.localScale` của `Player`, `Opponent_1`, `Ball`, `Net`.
2. **Thứ tự thực thi tất định (`[DefaultExecutionOrder]`):** Khóa cứng thứ tự chạy trong mỗi frame (`-100 -> -50 -> 100 -> 105 -> 110 -> 200`). Đặc biệt, `BallFeedbackPresenter (105)` luôn chạy ngay sau `SimulationEntityReader (100)` để xóa sạch đỉnh cũ của `TrailRenderer` ngay sau khi quả bóng dịch chuyển tức thời (`teleport/reset`), triệt tiêu hoàn toàn lỗi vệt chéo ngang màn hình.
3. **Không cấp phát bộ nhớ trong vòng lặp nóng (`Zero Hot-Loop GC Allocation`):** Toàn bộ hiệu ứng hạt, vòng sóng xung kích, bóng mờ nhân vật và âm thanh đều dùng hồ chứa đối tượng (`Object Pool`) tạo sẵn từ lúc khởi động.

---

## CHƯƠNG 3: THIẾT KẾ LÕI MÔ PHỎNG C++20 ECS, MÔ HÌNH TOÁN HỌC QUỸ ĐẠO PARABOL & LUẬT GAMEPLAY

### 3.1. Kiến trúc ECS Dựa Trên Sparse-Set ($O(1)$) & Tách Biệt `ComponentStorage` / `IntentStorage`
Lõi mô phỏng C++20 ([MyGame/Source/](file:///y:/Learn/ProjectTotNghiep/MyGame/Source/)) được xây dựng theo kiến trúc **Entity-Component-System (ECS)** từ đầu:
- **Lưu trữ `ComponentPool<T>` bằng cấu trúc Sparse-Set ([ComponentPool.h](file:///y:/Learn/ProjectTotNghiep/MyGame/Source/ECSCore/ComponentPool.h)):** Kết hợp mảng dữ liệu liền kề `std::vector<T> data` với hai mảng chỉ mục `denseEntities` và `sparseIndex`, giúp mọi thao tác thêm, xóa (`Swap-and-Pop`), kiểm tra và truy xuất Component theo `EntityId` đều đạt độ phức tạp **$O(1)$** và tối ưu hóa tốc độ đọc bộ nhớ đệm CPU.
- **Tách biệt Dữ liệu Trạng thái (`ComponentStorage`) và Ý định Trong Tick (`IntentStorage`):**
  - `ComponentStorage`: Lưu trạng thái bền vững giữa các frame (`TransformComponent`, `ParabolaComponent`, `BoxColliderComponent`, `ActionStateComponent`, `CoolDownComponent`, `CharacterStatsComponent`, `JumpUpFrameComponent`, `TargetLandingComponent`, `BallStateComponent`...).
  - `IntentStorage`: Lưu các yêu cầu phát sinh trong tick hiện tại (`ActionIntent`, `MoveIntent`, `ServingIntent`, `TrajectoryIntent`, `CharacterStepIntent`, `StatsIntent`...) và được xóa sạch ở bước `CleanUpSystem` cuối mỗi tick.

### 3.2. Mô hình Toán học Quỹ đạo Bóng Parabol $y(x) = a(x + b)^2 + c$
Thay vì cộng dồn gia tốc trọng trường rời rạc dễ gây sai số tích lũy khi bóng bay nhanh, đường bay của quả bóng trong [TrajectoryMath.cpp](file:///y:/Learn/ProjectTotNghiep/MyGame/Source/System/Trajectory/TrajectoryMath.cpp#L10-L145) và [UpdateTrajectoryFromIntent.cpp](file:///y:/Learn/ProjectTotNghiep/MyGame/Source/System/Trajectory/UpdateTrajectoryFromIntent.cpp#L26-L168) được mô hình hóa bằng hàm giải tích **Parabol bậc hai**:
$$y(x) = a(x + b)^2 + c \qquad (a < 0)$$
Trong đó $a < 0$ là hệ số độ mở của Parabol ứng với từng kỹ thuật đánh bóng, $c$ là tung độ đỉnh cực đại của đường bay, và $x_{\text{vertex}} = -b$ là hoành độ đỉnh Parabol.

#### (a) Giải Nghiệm Liên Tục Vị Trí $C^0$ & Phân Nhánh Đập Bóng Theo Ngưỡng Sức Mạnh `atk = 170`
Khi cầu thủ chạm bóng tại tọa độ $(x_0, y_0)$, đường Parabol mới phải đi qua đúng điểm $(x_0, y_0)$:
$$y_0 = a(x_0 + b)^2 + c \implies b = -x_0 + \text{dir} \cdot \text{isSpike} \cdot \sqrt{\frac{y_0 - c}{a}}$$
Trong [TrajectoryConfig.h](file:///y:/Learn/ProjectTotNghiep/MyGame/Source/Config/Match/TrajectoryConfig.h#L59-L100), biến phân nhánh `powerSpike` đối với các cú đập bóng (`SpikeLight`, `SpikeMedium`, `SpikeStrong`, `JumpSpike`) được xác định dựa trên chỉ số tấn công `atk` của cầu thủ:
$$\text{powerSpike} = \begin{cases} +1 & \text{khi } \text{atk} > 170 \quad (\text{Quỹ đạo 1 nhánh cắm thẳng xuống sân}) \\ -1 & \text{khi } \text{atk} \le 170 \quad (\text{Quỹ đạo 2 nhánh: bay lên qua đỉnh rồi rơi xuống}) \end{cases}$$
- **Trường hợp `atk > 170` (`powerSpike = +1`):** Đỉnh Parabol $x_{\text{vertex}} = -b$ nằm **phía sau** điểm đập bóng $x_0$ theo chiều bay. Toàn bộ quỹ đạo từ tay cầu thủ xuống mặt sân đối phương chỉ đi trên **1 nhánh giảm đơn điệu** của Parabol, tạo ra cú đập cắm gắt xuyên qua lưới.
- **Trường hợp `atk <= 170` (`powerSpike = -1`):** Đỉnh Parabol nằm **phía trước** điểm đập bóng $x_0$, khiến bóng bay vọt lên đạt đỉnh $c$ rồi mới vòng xuống sân (**quỹ đạo 2 nhánh**), thể hiện rõ sự khác biệt vật lý của cầu thủ có chỉ số tấn công thấp.

#### (b) Dự Đoán Điểm Rơi `landingX` Trong $O(1)$ & Tỷ Lệ Hóa Vận Tốc Bóng Theo Chỉ Số `atk`
- Ngay tại thời điểm chạm bóng, hoành độ điểm chạm đất `landingX` tại cao độ sàn $y_{\text{floor}} = \text{MIN\_Y} + r_{\text{ball}}$ được giải trực tiếp bằng nghiệm phương trình bậc hai trong **$O(1)$**:
  $$x_{\text{landing}} = -b + \text{dir} \cdot \sqrt{\frac{y_{\text{floor}} - c}{a}}$$
- Vận tốc đầu của bóng được nhân tỷ lệ trực tiếp với chỉ số `atk` của cầu thủ thực hiện pha chạm bóng (chuẩn hóa ở mốc `atk = 100`):
  $$v_{0,\text{applied}} = v_{0,\text{table}} \times \frac{\text{atk}}{100.0}$$

### 3.3. Động Học Nhảy Độc Lập Tốc Độ Khung Hình (`jumpUpTime = 0.75s`) & Công Thức Chỉ Số `jumping`
Trong [SystemConf.h](file:///y:/Learn/ProjectTotNghiep/MyGame/Source/Config/System/SystemConf.h#L29-L46), [JumpStartSystem.cpp](file:///y:/Learn/ProjectTotNghiep/MyGame/Source/System/JumpStartSystem.cpp#L33-L38) và [ApplyIntentToComponent.h](file:///y:/Learn/ProjectTotNghiep/MyGame/Source/Utils/ApplyIntentToComponent.h#L81-L140), quá trình bật nhảy của nhân vật được chuẩn hóa theo thời gian thực để không phụ thuộc vào `FPS`:
1. **Công thức quy đổi chỉ số `jumping` (`JumpPower: 100 <-> 2.50m`) sang độ cao đỉnh nhảy:**
   $$H_{\text{jump\_meters}} = \frac{\text{jumping}}{100.0} \times 2.50\text{ (m)}, \qquad Y_{\text{peak\_sim}} = \frac{\text{size.y}}{2.0} + H_{\text{jump\_meters}} \times \text{PPM} + \text{MIN\_Y}$$
2. **Thời gian bay lên cố định `jumpUpTime = 0.75s`:**
   - Số frame bay lên: $N_{\text{up}} = \text{jumpUpTime} \times \text{FPS} = 0.75 \times 60 = 45\text{ ticks}$.
   - Vận tốc bay lên:
     $$v_{\text{jumpUp}} = \frac{Y_{\text{peak\_sim}} - y_{\text{start}}}{\text{jumpUpTime}} = \frac{Y_{\text{peak\_sim}} - y_{\text{start}}}{0.75}$$

### 3.4. Thiết Kế Cơ Chế Đập Bóng Chủ Động (`Fake Spike / Whiff`) vs. Giữ Nút Đón Bóng (`Contact-Gated Bump`)
Trong [PlayerInputSystem.cpp](file:///y:/Learn/ProjectTotNghiep/MyGame/Source/System/PlayerInputSystem.cpp#L18-L28) và [UpdateTrajectoryFromIntent.cpp](file:///y:/Learn/ProjectTotNghiep/MyGame/Source/System/Trajectory/UpdateTrajectoryFromIntent.cpp#L26-L168), các hành động của cầu thủ được chia thành hai nhóm hành vi:
1. **Nhóm Đập bóng Chủ động (`SpikeLight`, `SpikeMedium`, `SpikeStrong`, `JumpSpike`):**
   - Kích hoạt ngay `ActionStateComponent` (diễn hoạt vung tay đập) và nạp `CoolDownComponent` ngay khi bấm nút, kể cả khi không chạm trúng bóng.
   - Cơ chế này cho phép người chơi thực hiện động tác **nhảy đập giả / đập trượt (`Fake Spike / Whiff`)** như thật, đồng thời ngăn chặn lỗi spam nút đập liên tục trên không.
2. **Nhóm Giữ nút Phòng thủ (`Bump / Receive`):**
   - Cho phép người chơi nhấn giữ liên tục nút `Receive`. Khi bóng đang bay về phần sân đội mình ($\text{landingX} \le 0$ với Player), hệ thống hỗ trợ di chuyển nhân vật về phía điểm rơi `landingX` (được kẹp giới hạn biên lưới `std::min(targetX, -halfWidth)` để không vượt sang sân đối phương).
   - Trạng thái `ActionState` và `CoolDown` của `Bump` chỉ được kích hoạt tại đúng frame thực sự chạm vào quả bóng (`Contact-Gated`).

### 3.5. Xét Va Chạm AABB, Điều Phối Nhịp Kết Thúc Pha Bóng & Hành Vi AI Bot
1. **Phát hiện và Phản hồi Va chạm AABB (`CollisionSystem`):**
   - Kiểm tra giao cắt hộp biên AABB giữa Bóng và Cầu thủ, Bóng và Lưới (`CollisionFace::Side` đảo dấu vận tốc ngang và giảm động năng khi đập trúng thân lưới; `CollisionFace::Top` nảy lên khi leo mép lưới), cùng giới hạn sàn đấu và khóa biên lưới cho cầu thủ trong suốt thời gian pha bóng cũng như giai đoạn bóng lăn sau chạm đất (`stateFrame > 0`).
2. **Hiệu ứng Bóng Lăn Tự Nhiên Sau Khi Chạm Đất ([GameRuleEvaluationSystem.cpp](file:///y:/Learn/ProjectTotNghiep/MyGame/Source/System/GameRuleEvaluationSystem.cpp#L29-L36)):**
   - Khi bóng chạm sàn ghi điểm, thời gian chờ trước khi reset pha bóng mới được tính bằng:
     $$F_{\text{reset}} = \text{FrameFlyUntilReset (50)} + \text{Random}(0.50 \times \text{FPS},\; 1.00 \times \text{FPS}) \in [80, 110]\text{ ticks}$$
3. **AI Bot Dừng `500ms` Khi Ghi Điểm ([AIInputSystem.cpp](file:///y:/Learn/ProjectTotNghiep/MyGame/Source/System/AIInputSystem.cpp#L18-L95)):**
   - Khi kết thúc pha bóng mà bên ghi điểm là AI (`lastScorerTeam == Opponent`), AI Bot dừng di chuyển trong đúng `500ms` (`30` ticks). Nếu người chơi giao bóng nhanh khiến bóng trở lại trạng thái `Alive (-1)`, bộ đếm dừng tự động hủy ngay lập tức.
4. **Cầu Thủ Tự Đi Bộ Về Vị Trí Đứng Trong `400ms` Cuối Trước Khi Reset ([GameRuleEvaluationSystem.cpp](file:///y:/Learn/ProjectTotNghiep/MyGame/Source/System/GameRuleEvaluationSystem.cpp#L85-L165)):**
   - Trong `24` ticks cuối cùng trước khi reset (`1 <= stateFrame <= 0.40 * FPS`), hệ thống tiền tính toán khoảng cách từ vị trí hiện tại về điểm đứng chuẩn. Nếu cầu thủ vẫn nằm trong sân và kịp đi bộ về trong thời gian còn lại ($d \le v_{\text{step}} \times \text{remainingFrames}$), hệ thống tự phát lệnh `MoveLeft / MoveRight` để cầu thủ bước đi tự nhiên về chỗ thay vì bị dịch chuyển tức thời (`teleport`).

---

## CHƯƠNG 4: HỆ THỐNG ĐIỀU KHIỂN ĐA NGUỒN, CƠ CHẾ PHÍM NGỮ CẢNH, CUSTOM UI & CÔNG CỤ CÂN BẰNG GAME TRONG RAM

### 4.1. Bộ Điều Hợp Đầu Vào (`SpikeInputAdapter`) & Cơ Chế Nút Bấm Thông Minh
[SpikeInputAdapter.cs](file:///y:/Learn/ProjectTotNghiep/Unity/TheSpike/My%20project/Assets/Scripts/Simulation/SpikeInputAdapter.cs#L15-L695) thu thập tín hiệu từ màn hình cảm ứng và bàn phím để đóng gói thành `NativeSimInput`:
1. **Nút `Jump` Đa Năng Theo Trạng Thái Không Trung (`Grounded -> Jump` / `Airborne -> JumpSpike`):**
   - Khi nhân vật đang đứng trên sân (`isGrounded != 0`), bấm nút `Jump` gửi mã `JumpId = 5` để bật nhảy.
   - Khi nhân vật đang ở trên không (`isGrounded == 0`), bấm lại chính nút `Jump` tự động chuyển thành mã `JumpSpikeId = 9` để vung tay đập bóng trên không.
2. **Nút `Spike` Chuyên Biệt Kết Hợp Bộ Chọn Quạt 3 Hướng (`Tap` vs. `Hold Radial Selector`):**
   - **Chạm nhả nhanh (`Tap < 0.22s`):** Tự động thực hiện cú đập trung bình (`SpikeMediumId = 7`).
   - **Nhấn giữ (`Hold >= 0.22s`):** Bung vòng chọn 3 hướng hình quạt (`Light`, `Medium`, `Strong`) quanh ngón tay để người chơi vuốt chọn kiểu đập (`6`, `7`, `8`) trước khi buông tay.

### 4.2. Chuyển Đổi 2 Chế Độ Di Chuyển (`2 Buttons` $\leftrightarrow$ `Capsule Horizontal Slider`)
Trong [P02ActionButtonBootstrap.cs](file:///y:/Learn/ProjectTotNghiep/Unity/TheSpike/My%20project/Assets/Scripts/Simulation/P02ActionButtonBootstrap.cs#L140-L890), trò chơi cung cấp hai phương thức điều khiển di chuyển ngang có thể chuyển đổi trực tiếp ngay trong trận đấu:
- **Chế độ 2 Phím Rời (`2 BTN`):** Hai nút `MoveLeft` và `MoveRight` truyền thống.
- **Chế độ Thanh Trượt Viên Nang (`SLIDER`):** Thanh trượt ngang hình viên nang (`336×128 px`) với núm trượt tròn (`114×114 px`) tự trả về tâm khi buông tay (`Deadzone = 0.08f`), giúp đổi hướng mượt mà trên màn hình cảm ứng.

### 4.3. Tuỳ Biến Bố Cục Nút Bấm (`⚙ CUSTOM UI`) & Công Cụ Cân Bằng Chỉ Số Trong RAM (`⚡ RAM STATS`)
1. **Trình chỉnh sửa bố cục nút bấm (`⚙ CUSTOM UI`):** Cho phép người chơi kéo-thả tự do vị trí các nút điều khiển trên màn hình, tự động lưu tọa độ vào `PlayerPrefs` và hỗ trợ khôi phục bố cục gốc (`RESET UI`).
2. **Bảng cân bằng chỉ số nhân vật trực tiếp trong RAM (`⚡ RAM STATS`):** Cho phép điều chỉnh trực tiếp 5 chỉ số (`attack`, `speed`, `defense`, `JumpPower`, `stamina` từ `50` đến `300`) của cả `Player` và `Opponent_1` ngay khi đang chơi thông qua hàm `Sim_SetCharacterStats`, phục vụ trực tiếp cho việc thử nghiệm và cân bằng gameplay (`Game Balancing`).

---

## CHƯƠNG 5: TẦNG TRÌNH DIỄN ĐỒ HỌA 2.5D, ANIMATION, CAMERA THÔNG MINH, HIỆU ỨNG VFX & ÂM THANH THỦ TỤC

### 5.1. Tự Động Co Giãn Nhân Vật Khớp Khung Va Chạm Vật Lý (`Dynamic Bounding-Box Fit`)
Trong [SimulationEntityReader.cs](file:///y:/Learn/ProjectTotNghiep/Unity/TheSpike/My%20project/Assets/Scripts/Simulation/SimulationEntityReader.cs#L134-L154), kích thước hiển thị của mỗi nhân vật được tự động tính toán ở từng frame theo chiều cao hộp va chạm `r.sizeY` (`Player = 2.00m`, `Opponent_1 = 1.50m`) chia cho chiều cao thực của khung hình Sprite hiện tại (`sprite.bounds.size.y`):
$$s_{\text{uniform}} = \frac{\text{ToWorldLength}(r.\text{sizeY})}{\text{sprite.bounds.size.y}}$$
Kết hợp với bù trừ tọa độ đáy `sprite.bounds.min.y` và tâm ngang `sprite.bounds.center.x`, bàn chân nhân vật luôn tiếp xúc chuẩn xác với mặt đất $Y = 0$ và đỉnh đầu luôn khớp 100% với hộp va chạm vật lý C++ ở mọi tư thế animation.

### 5.2. Máy Trạng Thái Animation Nhân Vật (9 Clips + `Stickman/Fall`) & Hiệu Ứng `BoomJumpVfxPool`
[CharacterAnimationBinder.cs](file:///y:/Learn/ProjectTotNghiep/Unity/TheSpike/My%20project/Assets/Presentation/Character/CharacterAnimationBinder.cs#L13-L610) ánh xạ trạng thái vật lý sang 9 trạng thái hoạt ảnh (`Idle`, `Run`, `Jump`, `Fall`, `Serve`, `Receive`, `Set`, `Spike`, `Block`):
- **Phân tách pha Bay Lên (`Jump`) và Rơi Xuống (`Fall`):** Sử dụng trực tiếp kênh `airborneState` để phát hoạt ảnh bật nhảy khi bay lên và chuyển mượt sang bộ 13 khung hình `Stickman/Fall` khi đạt đỉnh và rơi xuống.
- **Hiệu ứng Bật Nhảy Siêu Cao (`BoomJumpVfxPool`):** Khi nhân vật có chỉ số bật nhảy đạt độ cao $\ge 3.45\text{ m}$, hệ thống kích hoạt vòng sóng chấn động kép dưới mặt sàn (`CourtShockwaveRing`) và 3 bóng mờ dư ảnh (`AfterimageGhost`) bám theo quỹ đạo nhảy.

### 5.3. Sân Đấu Hình Thang Phối Cảnh 2.5D (`5440×2720`) & Lưới Bóng Chuyền Tiền Cảnh
[CourtLineRenderer.cs](file:///y:/Learn/ProjectTotNghiep/Unity/TheSpike/My%20project/Assets/Scripts/Simulation/CourtLineRenderer.cs#L28-L390) và [NetView.cs](file:///y:/Learn/ProjectTotNghiep/Unity/TheSpike/My%20project/Assets/Scripts/Simulation/NetView.cs#L15-L210) xây dựng không gian sân đấu 2.5D:
- **Ảnh nền nhà thi đấu độ phân giải cao (`5440×2720 px`, `PPU = 160`):** Phủ không gian `34.0m × 17.0m`.
- **Phép chiếu hình thang 1 điểm tụ (`2.5D Trapezoid Projection`):** Với hệ số hội tụ $\tau = 0.065$ theo chiều sâu mặt sân $u \in [-1, +1]$:
  $$X_{\text{proj}}(x, u) = x \cdot (1 - 0.065 \cdot u)$$
  Tạo ra mặt sàn hình thang 4 đỉnh (`Near Half-Width = 8.52m`, `Far Half-Width = 7.48m`), các vạch biên hội tụ tự nhiên về phía khán đài và cột lưới tiền cảnh màu xanh dương (`FrontBluePost`).

### 5.4. Camera Thông Minh 2 Chế Độ Theo Tỷ Lệ Khung Hình *The Spike Cross*
[CameraFollow.cs](file:///y:/Learn/ProjectTotNghiep/Unity/TheSpike/My%20project/Assets/Scripts/Camera/CameraFollow.cs#L34-L595) sử dụng khung nhìn trực giao `baseOrthoSize = 4.60f` với 4 cơ chế điều khiển:
1. **Khóa độ cao mặt đất theo tỷ lệ chuẩn (`GroundLockedY = 2.70m`):** Đặt biên gần ở `11.5%`, trục giữa sân ở `20.6%`, biên xa ở `29.7%` và đỉnh lưới ở `48.9%` chiều cao màn hình.
2. **Mở khóa dọc khi nhảy đập cao (`Special Vertical Unlock`):** Chỉ nâng camera theo trục dọc (`weight = 0.45`) khi cầu thủ thực hiện pha bật nhảy cao $\ge 3.20\text{ m}$ hoặc đập bóng ở độ cao $\ge 3.00\text{ m}$.
3. **Đón đầu vận tốc ngang (`Velocity Look-Ahead`) & Vùng trễ chuyền bổng (`Set Deadzone = 0.10m`).**
4. **Rung chấn camera (`ImpactShake`)** khi bóng đập mạnh xuống sàn hoặc khi ghi điểm.

### 5.5. Quả Cầu Sắt 3D, Đường Nối Ribbon Trail `>= 80 km/h` (`0.50s` Cố Định), 5 Lớp VFX Đập Bóng & Âm Thanh PCM Thủ Tục
[BallFeedbackPresenter.cs](file:///y:/Learn/ProjectTotNghiep/Unity/TheSpike/My%20project/Assets/Scripts/Feedback/BallFeedbackPresenter.cs#L27-L1750) xử lý toàn bộ hiệu ứng thị giác và âm thanh của quả bóng:
1. **Đường Nối Ribbon Trail Khi Bóng Bay `>= 80 km/h` (`22.22 m/s`) Với Thời Gian Tồn Tại Cố Định `0.50s`:**
   - Khi bóng bay từ **`80 km/h` trở lên** (trong các cú phát bóng mạnh hoặc đập bóng), vệt đuôi bóng chuyển sang dạng **Đường nối liên tục (`Connecting Ribbon Trail`)**:
     - **Thời gian tồn tại cố định:** `trail.time = 0.50f` giây ở mọi tốc độ $\ge 80\text{ km/h}$, giúp dải đuôi nối liền từ điểm đập trên không xuống tới mặt đất rồi mới thu hẹp dần.
     - **Bề rộng phình to theo tốc độ:** Tăng tuyến tính từ `0.085m` (tại `80 km/h`) lên tới `0.285m` (tại `165+ km/h`):
       $$t_{\text{high}} = \text{Clamp01}\left(\frac{v_{\text{km/h}} - 80.0}{165.0 - 80.0}\right), \qquad W_{\text{trail}} = \text{Lerp}(0.085\text{ m},\; 0.285\text{ m},\; t_{\text{high}})$$
     - **Chuyển màu theo uy lực:** Từ sắc **Trắng – Cyan** (`80..122 km/h`) sang sắc **Lửa Vàng – Cam – Đỏ** (`122..165+ km/h`).
2. **Tổ Hợp 5 Lớp VFX Đập Bóng Trên Không & Bộ Lọc Chạm Bóng Thật (`DidSpikeContactBall`):**
   - Kiểm tra đồng thời khoảng cách không gian ($d \le 1.85\text{ m}$) và độ vọt vận tốc ($\Delta v \ge 2.5\text{ m/s}$) để không phát nổ VFX khi cầu thủ đập trượt (`Whiff`).
   - Khi đập trúng bóng ở tốc độ cao, kích hoạt 5 lớp hiệu ứng: Chớp sáng lõi trắng, Tia chém xuyên tâm, Vòng sóng xung kích kép, **Vòng sóng âm elip nghiêng `P04_SonicCrescentArc`** đặt tại `35%` thân tia xoay vuông góc với góc bay $\text{Atan2}(\Delta y, \Delta x)$, và Chùm 28 hạt tia lửa.
3. **Vệt Lún Sàn, Popup Vận Tốc `72..162 km/h` & Vòng Nổ Ghi Điểm `P04_PointScoreBurstRing`.**
4. **Tổng Hợp Âm Thanh PCM (`44.1 kHz`) & Nhạc Nền Điện Tử 4 Kênh (`120 BPM` D-Minor Synth BGM):** Tạo trực tiếp bằng thuật toán sóng âm trong RAM cho toàn bộ 7 tiếng động va chạm/còi trọng tài và bản nhạc nền 4 kênh lặp vô tận.

---

## CHƯƠNG 6: ĐÓNG GÓI ĐA NỀN TẢNG (`WINDOWS / ANDROID`), KIỂM THỬ THỰC NGHIỆM, ĐÁNH GIÁ KỸ THUẬT & HƯỚNG PHÁT TRIỂN

### 6.1. Đóng Gói Thư Viện Native Đa Nền Tảng (`Windows x86_64` & `Android arm64-v8a`)
Cùng một mã nguồn lõi C++20 đã được biên dịch và tích hợp vào thư mục `Assets/Plugins` của Unity cho cả hai nền tảng:
- **Windows (`x86_64`):** `SpikeCrossCore.dll` (`115,200 bytes`, biên dịch bằng MSVC `19.44` — Visual Studio 2022).
- **Android (`arm64-v8a`):** `libSpikeCrossCore.so` (`218,376 bytes`, biên dịch bằng Android NDK `r27c` — `Clang 18.0.3`).

### 6.2. Kết Quả Kiểm Thử Thực Nghiệm Tự Động (`67/67` C++ Checkpoints & `258/258` Unity Assertions)
Dự án xây dựng hệ thống kiểm thử tự động kiểm tra toàn diện từ tầng C++ lên tầng Unity với kết quả đạt **100% PASS (`0 FAIL`)**:
1. **Bộ Kiểm Thử Lõi C++ Native (`4 Suites`):**
   - `SimAbiLayoutTests`: Xác nhận kích thước byte và offset của `NativeSimInput (36B)`, `NativeSimEntity (156B)`, `NativeSimData (4772B)`.
   - `SimDeterminismTests`: Xác nhận hai phiên chạy độc lập với cùng chuỗi đầu vào cho kết quả bộ nhớ giống hệt nhau 100%.
   - `SimGameplayTests`: Kiểm định toàn bộ công thức nhảy `0.75s`, quỹ đạo Parabol 1 nhánh/2 nhánh, luật 3 chạm, tính điểm và AI Bot.
   - `SimSnapshotCoverageTests`: Đạt **`67/67` (`100%`)** điểm kiểm định dữ liệu xuất qua C-ABI.
2. **Bộ Kiểm Thử Tích Hợp Trên Unity (`3 Acceptance Suites` — Tổng cộng `258 PASS / 0 FAIL`):**
   - **`P02AcceptanceTests` (`110 PASS / 0 FAIL`):** Kiểm định cầu nối P/Invoke, `SimulationDataTable`, nút `Jump -> JumpSpike`, nút `Spike` (`Tap/Hold 3 hướng`), chuyển đổi `2 Buttons <-> Capsule Slider`, Custom UI và chỉnh sửa chỉ số trong RAM (`Sim_SetCharacterStats`).
   - **`P03AcceptanceTests` (`70 PASS / 0 FAIL`):** Kiểm định co giãn nhân vật theo `sizeY` (`2.00m / 1.50m`), 9 trạng thái Animator + `Stickman/Fall`, `BoomJumpVfxPool`, sân hình thang 2.5D, cột lưới tiền cảnh và Camera 2 chế độ.
   - **`P04AcceptanceTests` (`78 PASS / 0 FAIL`):** Kiểm định quả bóng sắt 3D, xóa vệt chéo sau teleport, đường nối Ribbon Trail `>= 80 km/h` cố định `0.50s` với độ rộng tăng theo tốc độ, bộ lọc `DidSpikeContactBall`, 5 lớp VFX đập bóng, vòng sóng âm nghiêng và âm thanh PCM / BGM.

### 6.3. Đánh Giá Kỹ Thuật, Các Đánh Đổi Có Chủ Đích & Hướng Phát Triển
1. **Các quyết định đánh đổi kỹ thuật hợp lý trong giai đoạn hoàn thiện sản phẩm:**
   - Sử dụng `RuntimeCharacterStats::Instance()` kết hợp C-API In-RAM để phục vụ cân bằng gameplay tức thì mà không cần xây dựng hệ thống đọc cơ sở dữ liệu phức tạp.
   - Sử dụng kiểm tra va chạm AABB rời rạc ở tần số `60 Hz` để tối ưu tốc độ $O(1)$ cho huấn luyện AI (hoạt động hoàn hảo ở dải chỉ số tiêu chuẩn và định sẵn điểm nâng cấp lên **Swept-AABB / Continuous Collision Detection** nếu meta-game mở rộng lên dải `atk > 250`).
   - Xác định rõ nguyên nhân hiện tượng rung nhẹ hình ảnh quả bóng khi tần số quét màn hình lệch pha với nhịp mô phỏng `60 Hz` hoặc khi bóng bị khóa cứng tọa độ trong `AttachBallToCharacter`.
2. **Hướng phát triển tiếp theo:**
   - **Nội suy vị trí hiển thị giữa hai bước mô phỏng (`Sub-Tick Visual Interpolation`):** Dùng trực tiếp hai bộ đệm `_previousEntities` và `_currentEntities` đã có sẵn trong `SimulationDataTable` để nội suy tuyến tính $\mathbf{P}_{\text{render}} = \text{Lerp}(\mathbf{P}_{\text{prev}}, \mathbf{P}_{\text{curr}}, \alpha)$, giúp chuyển động bóng mượt tuyệt đối trên màn hình `120 Hz / 144 Hz`.
   - **Cửa sổ thời gian đỡ bóng (`Perfect / Good / Bad Receive Timing`)** và triển khai **Dedicated Server PvP** kết hợp Rollback Netcode trên nền thư viện `libSpikeCrossCore.so`.

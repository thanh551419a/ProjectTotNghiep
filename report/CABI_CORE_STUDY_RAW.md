# C ABI ARCHITECTURE EXTRACTION — RAW TECHNICAL STUDY SOURCE (`SpikeCrossCore`)

- **Dự án:** `ProjectTotNghiep` (*The Spike Cross Remastered*)
- **Phạm vi trích xuất:** Toàn bộ kiến trúc, mã nguồn, bảng symbol PE/ELF, memory layout, calling convention và luồng thực thi thực tế tại ranh giới **C ABI (`C++20 ECS Core` $\leftrightarrow$ `Unity 6 C# / .NET`)**.
- **Nguồn sự thật (Single Source of Truth):** Mã nguồn thực tế trong `core-os-lib/Source/**` và `presentation layer/TheSpike/My project/Assets/**` cùng thư viện biên dịch thực tế `SpikeCrossCore.dll` (`Windows x86_64`) / `libSpikeCrossCore.so` (`Android arm64-v8a`), trích xuất ngày `2026-12-16`.
- **Chế độ kiểm chứng:** `100% Read-Only` (không sửa đổi bất kỳ dòng mã nguồn nào).

---

## MỤC LỤC

- [A. Cấu trúc tổng thể](#a-cấu-trúc-tổng-thể)
- [B. Danh sách hàm export thực tế (43 Symbols: 38 C ABI + 5 C++ Mangled)](#b-danh-sách-hàm-export-thực-tế-43-symbols-38-c-abi--5-c-mangled)
- [C. Cấu trúc dữ liệu tại ranh giới ABI & Bảng Memory Layout](#c-cấu-trúc-dữ-liệu-tại-ranh-giới-abi--bảng-memory-layout)
- [D. Cơ chế hoạt động thực tế của C ABI](#d-cơ-chế-hoạt-động-thực-tế-của-c-abi)
- [E. Luồng thực thi hoàn chỉnh (End-to-End Execution Trace)](#e-luồng-thực-thi-hoàn-chỉnh-end-to-end-execution-trace)
- [F. Các vấn đề kỹ thuật cốt lõi khi bảo vệ đồ án](#f-các-vấn-đề-kỹ-thuật-cốt-lõi-khi-bảo-vệ-đồ-án)
- [G. Đối chiếu Mã nguồn thực tế vs. Tài liệu & Các điểm chưa triển khai](#g-đối-chiếu-mã-nguồn-thực-tế-vs-tài-liệu--các-điểm-chưa-triển-khai)

---

## A. Cấu trúc tổng thể

### A.1. Danh sách các file triển khai và tham gia trực tiếp vào C ABI

#### Tầng C++ Core (`core-os-lib/Source/`)

| File | Dòng mã | Trách nhiệm thực tế trong kiến trúc C ABI |
|---|---:|---|
| [SimulationApi.h](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.h) | `1–279` | Định nghĩa **Primary `60 Hz` Blittable Struct C ABI**: macro `SIM_API`/`SPIKE_API`, enum `SimAnimId`, các struct `#pragma pack(push, 4)` (`Input` `36B`, `SimEntityData` `156B` chứa `20B` union, `data` `4772B`), **12 khóa `static_assert`**, **21 hàm `extern "C"`** (gồm `Get_data`, stats, Attack Serve RAM pointer, reality multiplier, spike assist, tutorial, stamina, `Sim_GetPhysicsTick`, slow-mo toggle) và **5 hàm C++ export** trong `namespace Simulation`. |
| [SimulationApi.cpp](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.cpp) | `1–609` | Triển khai `Get_data(Input)`: ánh xạ mảng `buttonIds[8]` qua `InputMapping` $\rightarrow$ `SimulationRuntime::SetInput` $\rightarrow$ `SimulationRuntime::Update(TIME_PER_FRAME)` $\rightarrow$ đóng gói `4` thực thể (`PLAYER=0`, `OPPONENT_1=3`, `BALL=7`, `NET=6`), tính `SimAnimId` + cooldown + stamina vào union `20B`, nhồi `lastAct` & `shouldZoomInCamera` vào slot dư của `BALL`, định dạng `formattedJson[4096]` và trả về struct `data` `4772B` theo giá trị. Đồng thời triển khai 20 hàm `extern "C"` cấu hình/truy vấn và 5 hàm `namespace Simulation`. |
| [SpikeNativeApi.h](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SpikeNativeApi.h) | `1–269` | Định nghĩa **Lifecycle C ABI, Legacy v1 Struct ABI (`SimSnapshot` `316B`) và API v2 Full-World JSON Contract**: hằng bitmask `SIM_BUTTON_*`, enum `SimActionState`, `SimAirborneState`, `SimAnimId`, mã lỗi `SIM_OK`/`SIM_ERR_*`, cờ `SIM_DIAG_*` và **33 khai báo hàm `extern "C"`** (trong đó **16 hàm trùng khai báo tương thích** với `SimulationApi.h` và **17 hàm riêng** cho lifecycle, input bitmask, `SimSnapshot` v1 và JSON/Schema/Diagnostics v2). |
| [SpikeNativeApi.cpp](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SpikeNativeApi.cpp) | `1–189` | Triển khai 17 hàm `extern "C"` thuộc nhóm Lifecycle (`Sim_Initialize`, `Sim_Reset`, `Sim_CheckAndResetMatch`, `Sim_Shutdown`), Direct Input/Step (`Sim_SetInput`, `Sim_SubmitButtonInput`, `Sim_Update`), Legacy Snapshot (`Sim_GetSnapshot`), API v2 Buffer Protocol (`CopyOut`, `Sim_GetApiVersion`, `Sim_GetSnapshotSchemaVersion`, `Sim_GetTick`, `Sim_GetSnapshotJson`, `Sim_GetSchemaJson`, `Sim_GetLastError`) và Diagnostics/PRNG (`Sim_SetDiagnostics`, `Sim_RequestDiagnosticSnapshot`, `Sim_SetLegacyLogEnabled`, `Sim_SeedRandom`). |
| [SimulationRuntime.h](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationRuntime.h) | `1–124` | Lớp điều phối trung tâm (Meyers Singleton `SimulationRuntime::GetInstance()`), sở hữu trực tiếp `ComponentStorage _storage`, `IntentStorage _intentStorage`, `SimDiagnostics _diag`, bộ đếm `_frameNumber`, `_physicsFrameNumber`, `_stateVersion`, cache JSON `_snapshotJsonCache` và `11` con trỏ `std::unique_ptr` tới các ECS Systems. |
| [SimulationRuntime.cpp](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationRuntime.cpp) | `1–762` | Triển khai toàn bộ vòng đời (`Initialize`, `Reset`, `Shutdown`), chốt cạnh bấm nút (`SetInput`, `SubmitButtonInput`), vòng lặp mô phỏng 1 bước cố định `Update(float dt)` (khóa cứng `timePerFrame = SystemConfig::TIME_PER_FRAME = 1/60s`), đóng gói `BuildSnapshot(SimSnapshot*)` và các hàm điều khiển Tutorial/Position/Stamina. |
| [CMakeLists.txt](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/CMakeLists.txt) | `1–125` | Cấu hình biên dịch C++20 độc lập khỏi Axmol: gom 21 file `.cpp` vào `OBJECT` library `SpikeSimObjects` với định nghĩa `SIM_BUILD_DLL` và `POSITION_INDEPENDENT_CODE ON`, liên kết ra `SpikeCrossCore.dll` (Windows `x86_64`) hoặc `libSpikeCrossCore.so` (Android `arm64-v8a`, link tĩnh `c++_static`, `c++abi`, `log`), đồng thời dùng chính `SpikeSimObjects` cho 5 binary test C++ độc lập. |
| [Config/System/SystemConf.h](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Config/System/SystemConf.h) | `1–461` | Nguồn hằng số vật lý/gameplay duy nhất (`TICK_RATE = 60`, `TIME_PER_FRAME = 1/60`, `PIXELS_PER_METER = 80`, `MIN_Y = 265`) và nơi định nghĩa biến toàn cục `inline SimAttackServeConfig g_attackServeConfig` (`24B`) được export địa chỉ RAM trực tiếp qua `Sim_GetAttackServeConfigPtr()`, cùng `g_multiplierReality`, `g_enableSpikeAssist`, `g_enableSlowMotion`, `g_slowMoVisualRngState`. |
| [Input/InputMapping.h](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Input/InputMapping.h) & [InputMapping.cpp](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Input/InputMapping.cpp) | `1–94`, `1–334` | Đọc cấu hình JSON (`button_mapping.json` hoặc `InputMapping.json`) bằng RapidJSON để ánh xạ `buttonId` trừu tượng từ Unity (`1..8` + tự động chèn `9 -> JumpSpike`, `10 -> Slide`) sang `GameAction` và bitmask `SimButton`. |
| [Diagnostics/SimSchema.h](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/Diagnostics/SimSchema.h) | `1–354` | Khai báo schema phản chiếu tại thời điểm biên dịch (dùng C++17/20 structured bindings `const auto& [...] = c;`) trên toàn bộ 15 ECS pools để phục vụ `Sim_GetSnapshotJson` và `Sim_GetSchemaJson`. |
| [Diagnostics/SimSnapshotJson.h](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/Diagnostics/SimSnapshotJson.h) & `.cpp` | `1–37` | Chuyển đổi toàn bộ `SimStateView` thành chuỗi UTF-8 JSON xác định (deterministic) cho API v2 (`Sim_GetSnapshotJson`, `Sim_GetSchemaJson`). |
| [Diagnostics/SimDiagnostics.h](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/Diagnostics/SimDiagnostics.h) & `.cpp` | `1–104` | Bộ ghi nhận chẩn đoán JSONL chỉ-đọc (`Sim_SetDiagnostics`, `Sim_RequestDiagnosticSnapshot`) quan sát diff trước/sau từng ECS system mà không can thiệp trạng thái gameplay. |
| [SimMath/Vec2.h](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/SimMath/Vec2.h) & `Size.h` | `1–66` | Kiểu toán học 2D thuần `<cmath>` (`8 bytes`) thay thế hoàn toàn `ax::Vec2` / `ax::Size` của Axmol Engine để `SpikeCrossCore` biên dịch headless không cần đồ họa. |
| [Utils/SimLog.h](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Utils/SimLog.h) | `1–43` | Điều hướng `SIM_LOG` theo nền tảng (`std::printf` trên Windows, `__android_log_print` trên Android, tắt mặc định bởi `SimLogControl::Enabled() = false`, bật/tắt qua `Sim_SetLegacyLogEnabled`). |

#### Tầng đối chiếu C# / Unity (`presentation layer/TheSpike/My project/Assets/`)

| File C# | Dòng mã | Vai trò đối ứng tại biên P/Invoke |
|---|---:|---|
| [SpikeNativeBridge.cs](file:///y:/Learn/ProjectTotNghiep/presentation%20layer/TheSpike/My%20project/Assets/Scripts/Native/SpikeNativeBridge.cs) | `1–2352` | Chứa toàn bộ struct blittable (`Pack = 4`), bộ kiểm tra `NativeAbiLayout.Validate()`, khai báo `[DllImport("SpikeCrossCore", CallingConvention = CallingConvention.Cdecl)]`, cơ chế **Shadow-Copy Hot-Reload** trên Windows Editor (`LoadLibrary`/`GetProcAddress`/`FreeLibrary`), RAM mirror (`RamStatsMirror`) và helper `SpikeNativeJson`. *(Chia sẻ trực tiếp với `.NET 9` `UnityDecoderHarness` ngoài Unity).* |
| [SimulationDataTable.cs](file:///y:/Learn/ProjectTotNghiep/presentation%20layer/TheSpike/My%20project/Assets/Table/SimulationDataTable.cs) | `1–933` | Kiểm định tính toàn vẹn của `NativeSimData` (`ValidateSnapshot`), giải mã `20B` union sang `SimulationEntityRecord`, hoán đổi nguyên tử `frontEntities` $\leftrightarrow$ `backEntities` (Double-Buffering `O(1)`), gọi `Sim_GetPhysicsTick()` và phát sự kiện `OnSnapshotCommitted(ulong tick)`. |
| [SpikeSimulationManager.cs](file:///y:/Learn/ProjectTotNghiep/presentation%20layer/TheSpike/My%20project/Assets/Scripts/Simulation/SpikeSimulationManager.cs) | `1–3321` | Chủ sở hữu vòng đời native phía Unity (`[DefaultExecutionOrder(-100)]`): kiểm tra `NativeAbiLayout.Validate()`, gọi `Sim_Initialize`, mỗi `FixedUpdate` (`1/60s`) gọi `StepOnce()` (`Sim_CheckAndResetMatch` + `Get_data`), đồng bộ con trỏ RAM `Sim_GetAttackServeConfigPtr()`, và gọi `Sim_Shutdown()` trong `OnDestroy()`. |
| [ButtonMappingConfig.cs](file:///y:/Learn/ProjectTotNghiep/presentation%20layer/TheSpike/My%20project/Assets/Scripts/Simulation/ButtonMappingConfig.cs) | `1–174` | Nạp `StreamingAssets/button_mapping.json` (trên Android giải nén từ `jar:file://` APK qua `UnityWebRequest` ra `Application.persistentDataPath/button_mapping.json` để C++ `std::ifstream` mở được file thực). |
| [SpikeInputAdapter.cs](file:///y:/Learn/ProjectTotNghiep/presentation%20layer/TheSpike/My%20project/Assets/Scripts/Simulation/SpikeInputAdapter.cs) | `1–1713` | Hợp nhất UI Touch, Keyboard và Test Injection mỗi tick thành struct `NativeSimInput` (`36B`) trong `BuildInput()`. |
| [SimulationEntityReader.cs](file:///y:/Learn/ProjectTotNghiep/presentation%20layer/TheSpike/My%20project/Assets/Scripts/Simulation/SimulationEntityReader.cs) | `1–821` | Micro-consumer duy nhất (`[DefaultExecutionOrder(100)]`) được phép ghi `Transform.position` và `Transform.localScale` từ `SimulationDataTable` (`80 sim px = 1.00 Unity meter`). |

---

### A.2. Mối quan hệ giữa C ABI, `SimulationRuntime` và ECS Core

1. **Tầng C ABI (`SimulationApi.cpp` & `SpikeNativeApi.cpp`) là lớp vỏ mỏng phi trạng thái gameplay (Stateless C Facade):**
   - Không lưu trữ trạng thái vật lý hay thực thể (ngoại trừ chuỗi `static std::string err` lưu thông báo lỗi gần nhất trong `SpikeNativeApi.cpp:15-19`).
   - Chịu trách nhiệm chuyển đổi kiểu dữ liệu giữa **kiểu C POD phẳng** (`Input`, `data`, `SimSnapshot`, `const char*`, `char*`, `int32_t`, `uint32_t`, `uint64_t`, `float`) và các đối tượng C++ nội bộ.
   - Mọi hàm C ABI đều ủy quyền về **một thể hiện Singleton duy nhất trong tiến trình**: `SimulationRuntime::GetInstance()` (`SimulationRuntime.cpp:15-19`), hoặc đọc/ghi các biến cấu hình tĩnh trong `namespace SystemConfig` (`SystemConf.h`).
2. **`SimulationRuntime` là bộ điều phối vòng đời và Pipeline thực thi (Coordinator & Scheduler):**
   - Sở hữu trực tiếp bộ nhớ thế giới ECS: `ComponentStorage _storage` (`SimulationRuntime.h:98`) và `IntentStorage _intentStorage` (`SimulationRuntime.h:99`).
   - Sở hữu bằng `std::unique_ptr` toàn bộ các ECS Systems (`SimulationRuntime.h:101-112`), khởi tạo trong `Initialize()` và giải phóng trong `Shutdown()`.
   - Quản lý bộ chốt cạnh nút bấm (`_currentInput`, `_prevButtonMask`, `_latchedPressedButtons`, `_latchedReleasedButtons`) và hai bộ đếm thời gian:
     - `_frameNumber` (`Sim_GetTick()` / `data.tick`): tăng ở mỗi lần `Update()` chạy (kể cả các frame bị đóng băng bởi Slow-Motion, ngoại trừ khi `victoryFreeze`).
     - `_physicsFrameNumber` (`Sim_GetPhysicsTick()`): **chỉ tăng khi toàn bộ pipeline vật lý ECS thực sự chạy** (bỏ qua 9/10 frame đóng băng của Slow-Motion và `victoryFreeze`).
3. **ECS Core (`ComponentStorage`, `IntentStorage`, `Systems`, `Utils/ApplyIntentToComponent.h`) là Nguồn sự thật tuyệt đối (Authoritative Source of Truth):**
   - Hoàn toàn không biết đến sự tồn tại của Unity, C#, P/Invoke hay `SimulationApi.h`.
   - Lưu trữ dữ liệu bằng cấu trúc **Sparse-Set** (`ComponentPool<T>`: mảng thưa `sparse[10000]` ánh xạ sang mảng đặc liên tiếp `denseEntities` + `denseComponents`).
   - Tuân thủ bất biến một chiều: `Input -> SimInputFrame -> IntentStorage (per-tick) -> ECS Systems & Apply Functions -> ComponentStorage (persistent) -> C ABI Snapshot`.

---

### A.3. Sơ đồ kiến trúc kết nối Unity với C++ Core

```mermaid
flowchart TB
    subgraph Unity["Tầng Unity 6 C# Presentation & Telemetry (Managed CLR / IL2CPP)"]
        UI["Touch UI / Keyboard / Test Injection"] --> IA["SpikeInputAdapter.BuildInput()<br/>(NativeSimInput: 36 Bytes)"]
        IA --> SM["SpikeSimulationManager [-100]<br/>FixedUpdate (60 Hz) -> StepOnce()"]
        SM --> NB["SpikeNativeBridge (P/Invoke Cdecl)<br/>• Win Editor: Shadow-Copy LoadLibrary/GetProcAddress<br/>• Standalone & Android: Static DllImport"]
        NB -->|"NativeSimData (4772 Bytes)"| DT["SimulationDataTable<br/>ValidateSnapshot() + O(1) Double-Buffer Swap"]
        DT -->|"OnSnapshotCommitted(tick)"| ER["SimulationEntityReader [+100]<br/>Transform Position & Scale (80px = 1m)"]
        DT -->|"SimAnimId + Cooldown Union"| AB["CharacterAnimationBinder [-50]<br/>& CameraFollow [+200] & BallFeedback [32000]"]
        DT -->|"CurrentPhysicsTick"| LOG["FirebaseMatchLogReporter<br/>& PveLogServerSink (HTTPS MongoDB)"]
    end

    subgraph ABI["Ranh giới C ABI (extern 'C', #pragma pack(4), cdecl)"]
        C_PRIMARY["SimulationApi.h / .cpp<br/>• Get_data(Input 36B) -> data 4772B<br/>• Sim_Get/SetCharacterStats<br/>• Sim_GetAttackServeConfigPtr() -> 24B RAM*<br/>• Tutorial / Stamina / PhysicsTick / SlowMo"]
        C_V2["SpikeNativeApi.h / .cpp<br/>• Sim_Initialize / Reset / CheckAndResetMatch / Shutdown<br/>• Sim_SetInput / SubmitButtonInput / Update<br/>• Sim_GetSnapshotJson / GetSchemaJson / GetLastError"]
    end

    subgraph CppCore["Tầng C++20 Authoritative ECS Core (SpikeCrossCore.dll / libSpikeCrossCore.so)"]
        RT["SimulationRuntime (Process Singleton)<br/>_frameNumber | _physicsFrameNumber | _stateVersion"]
        IM["InputMapping (RapidJSON)<br/>buttonId (1..10) -> GameAction -> SimButton bitmask"]
        IS["IntentStorage (Per-Tick Transient)<br/>characterIntentPool | velocityIntentPool | worldImpactIntentPool | ballIntentPool"]
        SYS["11 ECS Systems + ApplyIntentToComponent<br/>FramePrep -> PlayerInput -> AIInput -> ActionState -> JumpStart<br/>-> WorldImpact -> TrajectoryFromIntent -> TrajectoryByCollision<br/>-> VelocityIntent -> ApplyJump/Move/Vert/Ball -> GameRuleEval"]
        CS["ComponentStorage (Persistent Sparse-Set Pools)<br/>9 Entity Pools (keys 0..5, 7) + 3 Match State Pools (match 0)<br/>+ Runtime Stamina / Slide / SlowMo / BuffSpeed / Tutorial State"]
        CFG["SystemConfig (SystemConf.h)<br/>TIME_PER_FRAME = 1/60s | g_attackServeConfig | g_multiplierReality"]
    end

    NB <==>|"36B Value In / 4772B Value Out<br/>Scalar & Caller-Buffer Pointers"| C_PRIMARY
    NB <==>|"Lifecycle & Optional API v2 JSON"| C_V2
    C_PRIMARY --> IM
    C_PRIMARY --> RT
    C_PRIMARY <--> CFG
    C_V2 --> RT
    RT --> IS
    RT --> SYS
    SYS --> IS
    SYS <--> CS
    SYS --> CFG
```

---

## B. Danh sách hàm export thực tế (43 Symbols: 38 C ABI + 5 C++ Mangled)

Kiểm chứng trực tiếp bảng PE Export Directory của `Assets/Plugins/x86_64/SpikeCrossCore.dll` xác nhận chính xác **43 exported symbols**, gồm:
- **38 hàm `extern "C"` (C ABI — không bị name mangling, gọi được từ C# P/Invoke)**.
- **5 hàm C++ trong `namespace Simulation` (C++ ABI — bị name mangling, KHÔNG gọi được từ C# P/Invoke)**.

> **Lưu ý về khai báo kép (Dual Header Declaration):** `16` hàm `extern "C"` (như `Sim_GetCharacterStats`, `Sim_GetPhysicsTick`, các hàm Tutorial/Stamina/SlowMo/SpikeAssist) được khai báo giống hệt nhau trong cả `SimulationApi.h` và `SpikeNativeApi.h` để client chỉ include một trong hai header vẫn thấy đủ API; phần thân hàm (definition) chỉ nằm duy nhất trong `SimulationApi.cpp`, tạo ra đúng 1 symbol trong binary.

### B.1. Nhóm 1 — Khởi tạo (Initialization)

| # | Tên Symbol thực tế | Loại Export | Chữ ký đầy đủ & File định nghĩa | Đầu vào / Đầu ra | Chức năng & Hệ thống nội bộ được gọi | Thời điểm Unity sử dụng |
|---:|---|---|---|---|---|---|
| 1 | `Sim_Initialize` | **C (`extern "C"`)** | `SIM_API bool Sim_Initialize(const char* configJsonPath)`<br>[SpikeNativeApi.cpp:44-47](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SpikeNativeApi.cpp#L44-L47) | **In:** `const char*` đường dẫn UTF-8/ANSI tới `button_mapping.json` (hoặc `nullptr`/rỗng).<br>**Out:** `bool` (`1B`, `true` nếu thành công). | Gọi `SimulationRuntime::GetInstance().Initialize(configJsonPath)` (`SimulationRuntime.cpp:104-209`): idempotent (`if (_initialized) return true`), nạp `InputMapping` + `meta_config.json` (`multiplierReality`) cùng thư mục, gọi `_storage.InitComponent()`, khởi tạo 11 `std::unique_ptr` ECS Systems, đặt `_frameNumber = 0`, `_physicsFrameNumber = 0`. | Gọi 1 lần khi vào trận tại `SpikeSimulationManager.CompleteNativeInitialization` ([SpikeSimulationManager.cs:607](file:///y:/Learn/ProjectTotNghiep/presentation%20layer/TheSpike/My%20project/Assets/Scripts/Simulation/SpikeSimulationManager.cs#L607)) và tự gọi lại sau khi Windows Editor hot-reload DLL ([SpikeNativeBridge.cs:1002](file:///y:/Learn/ProjectTotNghiep/presentation%20layer/TheSpike/My%20project/Assets/Scripts/Native/SpikeNativeBridge.cs#L1002)). |
| 2 | `?Init@Simulation@@YA_NXZ` | **C++ (`namespace Simulation`)** | `SIM_API bool Simulation::Init()`<br>[SimulationApi.cpp:583-586](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.cpp#L583-L586) | **In:** `void`<br>**Out:** `bool` | Gọi `SimulationRuntime::GetInstance().Initialize(nullptr)`. | **Unity KHÔNG sử dụng** (chỉ dùng cho C++ test nội bộ `SimulationArchTest`). |

---

### B.2. Nhóm 2 — Điều khiển Simulation & Thời gian (Simulation Control & Timing)

| # | Tên Symbol thực tế | Loại Export | Chữ ký đầy đủ & File định nghĩa | Đầu vào / Đầu ra | Chức năng & Hệ thống nội bộ được gọi | Thời điểm Unity sử dụng |
|---:|---|---|---|---|---|---|
| 3 | `Get_data` | **C (`extern "C"`)** | `SIM_API data Get_data(Input inputSend)`<br>[SimulationApi.cpp:208-454](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.cpp#L208-L454) | **In:** `Input` (`36B` truyền theo giá trị).<br>**Out:** `data` (`4772B` trả về theo giá trị). | **Hàm C ABI chính duy nhất chạy vòng lặp 60 Hz của Unity:** Tự `Initialize(nullptr)` nếu chưa init $\rightarrow$ dịch `inputSend` qua `InputMapping` $\rightarrow$ `rt.SetInput(0, mask, axisX)` $\rightarrow$ `rt.Update(SystemConfig::TIME_PER_FRAME)` $\rightarrow$ đóng gói snapshot `4772B` (`4` entities + match + rally + `formattedJson`). | Gọi **mỗi `FixedUpdate` (`60 Hz`)** trong `SpikeSimulationManager.StepOnce()` ([SpikeSimulationManager.cs:1345](file:///y:/Learn/ProjectTotNghiep/presentation%20layer/TheSpike/My%20project/Assets/Scripts/Simulation/SpikeSimulationManager.cs#L1345)). |
| 4 | `Sim_Reset` | **C (`extern "C"`)** | `SIM_API void Sim_Reset()`<br>[SpikeNativeApi.cpp:49-52](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SpikeNativeApi.cpp#L49-L52) | **In:** `void`<br>**Out:** `void` | Gọi `SimulationRuntime::Reset()` (`SimulationRuntime.cpp:211-234`): xóa và tái tạo `_storage.Reset()` + `InitComponent()` (giữ nguyên `characterStatsPool` và cờ tutorial), xóa `_intentStorage`, reset `FramePreparationSystem`, `AIInputSystem`, `TestTrajectory`, đưa `_frameNumber = 0`, `_physicsFrameNumber = 0`. | Gọi khi bắt đầu/khởi động lại trận đấu (`SpikeSimulationManager.ResetMatch` dòng `1562`, Android multiplier sync dòng `563`, Tutorial drills). |
| 5 | `Sim_CheckAndResetMatch` | **C (`extern "C"`)** | `SIM_API int32_t Sim_CheckAndResetMatch()`<br>[SpikeNativeApi.cpp:54-79](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SpikeNativeApi.cpp#L54-L79) | **In:** `void`<br>**Out:** `int32_t` (`0` = chưa hết trận, `1` = đã reset về `0-0`, `-1` = chưa init, `-5` = lỗi state). | Kiểm tra `matchStatePool[0]` xem `leftScore >= 15` hoặc `rightScore >= 15` (`SCORE_TO_WIN`). Nếu đạt, tự gọi `runtime.Reset()` và xác minh `tick == 0`, điểm `0-0`, `finished == false` trước khi Step 0 của `Update` đóng băng trận đấu. | Gọi ngay trước `Get_data` mỗi tick trong `SpikeSimulationManager.StepOnce()` khi chạy Meta Match không ở chế độ chờ kết thúc ([SpikeSimulationManager.cs:1325](file:///y:/Learn/ProjectTotNghiep/presentation%20layer/TheSpike/My%20project/Assets/Scripts/Simulation/SpikeSimulationManager.cs#L1325)). |
| 6 | `Sim_Update` | **C (`extern "C"`)** | `SIM_API void Sim_Update(float dt)`<br>[SpikeNativeApi.cpp:91-94](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SpikeNativeApi.cpp#L91-L94) | **In:** `float dt` (bị bỏ qua nội bộ qua `(void)dt;`, lõi khóa cứng `TIME_PER_FRAME = 1/60s`).<br>**Out:** `void` | Tiến mô phỏng đúng 1 tick thông qua `SimulationRuntime::Update(dt)` (`SimulationRuntime.cpp:320-489`) mà không tạo struct `data` `4772B`. | Gameplay Unity không gọi trực tiếp (vì `Get_data` đã gọi `rt.Update`); được khai báo trong `SpikeNativeBridge.cs:1145` và dùng bởi headless runners (`SimDiagRunner`, `UnityDecoderHarness`, benchmark `1.73M Hz`). |
| 7 | `Sim_GetTick` | **C (`extern "C"`)** | `SIM_API uint64_t Sim_GetTick()`<br>[SpikeNativeApi.cpp:122-125](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SpikeNativeApi.cpp#L122-L125) | **In:** `void`<br>**Out:** `uint64_t` | Trả về `SimulationRuntime::GetTick()` (`_frameNumber` — tổng số tick `Update` đã chạy, bao gồm cả tick đóng băng Slow-Motion). | Dùng trong các bài kiểm thử chấp nhận (`P02InputAcceptanceTests.cs`, `SimulationDataTablePipelineTests.cs`) để xác minh việc đọc bảng không tự tăng tick. |
| 8 | `Sim_GetPhysicsTick` | **C (`extern "C"`)** | `SIM_API uint64_t Sim_GetPhysicsTick(void)`<br>[SimulationApi.cpp:557-560](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.cpp#L557-L560) | **In:** `void`<br>**Out:** `uint64_t` | Trả về `SimulationRuntime::GetPhysicsTick()` (`_physicsFrameNumber` — chỉ tăng ở dòng `400`/`480` của `SimulationRuntime.cpp` khi pipeline vật lý thực sự chạy, đứng yên ở 9/10 frame đóng băng Slow-Motion). | Gọi **mỗi khi commit snapshot** tại `SimulationDataTable.UpdateFromNativeSnapshot` ([SimulationDataTable.cs:500](file:///y:/Learn/ProjectTotNghiep/presentation%20layer/TheSpike/My%20project/Assets/Table/SimulationDataTable.cs#L500)) để cấp chỉ số `Frame` chuẩn `1:1` cho `FirebaseMatchLogReporter` & `PveLogServerSink`. |
| 9 | `Sim_SeedRandom` | **C (`extern "C"`)** | `SIM_API void Sim_SeedRandom(uint32_t seed)`<br>[SpikeNativeApi.cpp:183-187](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SpikeNativeApi.cpp#L183-L187) | **In:** `uint32_t seed`<br>**Out:** `void` | Gọi `std::srand(seed)` cho PRNG của Gameplay/Bot AI **và** `SystemConfig::SeedSlowMoVisualRand(seed)` cho bộ LCG độc lập của hiệu ứng Slow-Motion. | Gọi khi khởi tạo nếu có biến môi trường `SPIKE_SIM_SEED` ([SpikeSimulationManager.cs:603](file:///y:/Learn/ProjectTotNghiep/presentation%20layer/TheSpike/My%20project/Assets/Scripts/Simulation/SpikeSimulationManager.cs#L603)) và trong các test tất định `P02/P03/P04`. |
| 10 | `?Reset@Simulation@@YAXXZ` | **C++ (`namespace Simulation`)** | `SIM_API void Simulation::Reset()`<br>[SimulationApi.cpp:588-591](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.cpp#L588-L591) | **In:** `void`<br>**Out:** `void` | Gọi `SimulationRuntime::GetInstance().Reset()`. | **Unity KHÔNG sử dụng** (C++ wrapper nội bộ). |
| 11 | `?Update@Simulation@@YA?AUJsonData@1@AEBUUpdateParameters@1@@Z` | **C++ (`namespace Simulation`)** | `SIM_API JsonData Simulation::Update(const UpdateParameters& parameters)`<br>[SimulationApi.cpp:598-602](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.cpp#L598-L602) | **In:** `const UpdateParameters&`<br>**Out:** `Simulation::JsonData` (`std::string`) | Gọi `::Get_data(parameters.input)` và bọc chuỗi `d.formattedJson` vào `std::string`. | **Unity KHÔNG sử dụng** (trả về `std::string` C++ ABI). |
| 12 | `?ReceiveData@Simulation@@YA?AUJsonData@1@AEBUInput@@W4TypeInput@1@@Z` | **C++ (`namespace Simulation`)** | `SIM_API JsonData Simulation::ReceiveData(const Input& input, TypeInput typeInput)`<br>[SimulationApi.cpp:604-607](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.cpp#L604-L607) | **In:** `const Input&`, `TypeInput`<br>**Out:** `Simulation::JsonData` (`std::string`) | Gọi `Simulation::Update(UpdateParameters{input, typeInput})`. | **Unity KHÔNG sử dụng** (dùng bởi `SimulationArchTest.cpp`). |

---

### B.3. Nhóm 3 — Truyền Input (Input Submission)

*(Lưu ý: Trong gameplay thực tế của Unity, input được truyền trực tiếp qua tham số `Input inputSend` (`36B`) của hàm `Get_data` ở Nhóm 2. Hai hàm dưới đây thuộc giao diện tách rời Input/Step của `SpikeNativeApi.h`).*

| # | Tên Symbol thực tế | Loại Export | Chữ ký đầy đủ & File định nghĩa | Đầu vào / Đầu ra | Chức năng & Hệ thống nội bộ được gọi | Thời điểm Unity sử dụng |
|---:|---|---|---|---|---|---|
| 13 | `Sim_SetInput` | **C (`extern "C"`)** | `SIM_API void Sim_SetInput(uint32_t entityId, uint32_t buttonMask, float moveAxisX)`<br>[SpikeNativeApi.cpp:81-84](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SpikeNativeApi.cpp#L81-L84) | **In:** `entityId` (`0` = PLAYER), `buttonMask` (`SIM_BUTTON_*`), `moveAxisX` (`[-1, 1]`).<br>**Out:** `void` | Gọi `SimulationRuntime::SetInput` (`SimulationRuntime.cpp:236-249`): tính mặt nạ cạnh lên `pressedButtons = mask & ~_prevButtonMask` và cạnh xuống `releasedButtons = ~mask & _prevButtonMask`, cập nhật `_prevButtonMask`. | Khai báo trong `SpikeNativeBridge.cs:1125`; Unity gameplay không gọi trực tiếp (vì `Get_data` đã gọi `rt.SetInput`), dùng bởi `UnityDecoderHarness`, `SimDiagRunner`, `SimulationNativeTest`. |
| 14 | `Sim_SubmitButtonInput` | **C (`extern "C"`)** | `SIM_API int32_t Sim_SubmitButtonInput(uint32_t entityId, int32_t buttonId, int32_t inputState)`<br>[SpikeNativeApi.cpp:86-89](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SpikeNativeApi.cpp#L86-L89) | **In:** `entityId` (`0`), `buttonId` (`0..10`), `inputState` (`0=Released, 1=Pressed, 2=Held`).<br>**Out:** `int32_t` (`SIM_OK=0` hoặc `SIM_ERR_INVALID_ARGUMENT=-3`). | Gọi `SimulationRuntime::SubmitButtonInput` (`SimulationRuntime.cpp:251-318`): tra `InputMapping::MapButtonToAction`, tích lũy cờ vào `_latchedPressedButtons` / `_latchedReleasedButtons` / `holdingButtons` cho đến kỳ `Update()` tiếp theo. | Khai báo trong `SpikeNativeBridge.cs:1135`; hiện chỉ dùng cho test hợp đồng native (`SimulationNativeTest`), không gọi trong vòng lặp `SpikeSimulationManager`. |

---

### B.4. Nhóm 4 — Đọc Snapshot, Schema & Telemetry Trạng thái (Snapshot & State Queries)

*(Ngoài struct `data` `4772B` trả về trực tiếp từ `Get_data`, thư viện còn export các hàm đọc snapshot/telemetry sau):*

| # | Tên Symbol thực tế | Loại Export | Chữ ký đầy đủ & File định nghĩa | Đầu vào / Đầu ra | Chức năng & Hệ thống nội bộ được gọi | Thời điểm Unity sử dụng |
|---:|---|---|---|---|---|---|
| 15 | `Sim_GetSnapshot` | **C (`extern "C"`)** | `SIM_API void Sim_GetSnapshot(SimSnapshot* outSnapshot)`<br>[SpikeNativeApi.cpp:96-105](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SpikeNativeApi.cpp#L96-L105) | **In/Out:** `SimSnapshot*` (`316B` do caller cấp phát).<br>**Out:** `void` | **Legacy v1 Struct Snapshot:** Gọi `SimulationRuntime::GetSnapshot` $\rightarrow$ `BuildSnapshot` (`SimulationRuntime.cpp:491-579`), điền thông tin rút gọn của 6 nhân vật (`0..5`), lưới (`6`), bóng (`7`) và tỉ số. | Khai báo trong `SpikeNativeBridge.cs:1155` để giữ tương thích ngược; gameplay Unity hiện đã chuyển sang `Get_data` (`4772B`). |
| 16 | `Sim_GetApiVersion` | **C (`extern "C"`)** | `SIM_API int32_t Sim_GetApiVersion()`<br>[SpikeNativeApi.cpp:112-115](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SpikeNativeApi.cpp#L112-L115) | **In:** `void`<br>**Out:** `int32_t` (`2`) | Trả về hằng `SimSchema::kNativeApiVersion` (`2`). | Gọi 1 lần lúc khởi tạo trong `SpikeNativeJson.ProbeApiV2` ([SpikeSimulationManager.cs:613](file:///y:/Learn/ProjectTotNghiep/presentation%20layer/TheSpike/My%20project/Assets/Scripts/Simulation/SpikeSimulationManager.cs#L613)). |
| 17 | `Sim_GetSnapshotSchemaVersion` | **C (`extern "C"`)** | `SIM_API int32_t Sim_GetSnapshotSchemaVersion()`<br>[SpikeNativeApi.cpp:117-120](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SpikeNativeApi.cpp#L117-L120) | **In:** `void`<br>**Out:** `int32_t` (`1`) | Trả về hằng `SimSchema::kSnapshotSchemaVersion` (`1`). | Gọi cùng `Sim_GetApiVersion` trong `SpikeNativeJson.ProbeApiV2` lúc khởi tạo. |
| 18 | `Sim_GetSnapshotJson` | **C (`extern "C"`)** | `SIM_API int32_t Sim_GetSnapshotJson(char* buffer, int32_t capacity, int32_t* outRequiredBytes)`<br>[SpikeNativeApi.cpp:127-143](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SpikeNativeApi.cpp#L127-L143) | **In:** `buffer` (caller cấp phát hoặc `nullptr`), `capacity`.<br>**Out:** `*outRequiredBytes` (kể cả `'\0'`), trả về `SIM_OK` hoặc `SIM_ERR_*`. | **API v2 Full-World JSON Snapshot (~6.4 KB):** Gọi `rt.GetSnapshotJson()` (có cache theo `_stateVersion`) $\rightarrow$ `SimSnapshotJson::BuildSnapshot` xuất toàn bộ 15 ECS pools, globals, world config; sao chép an toàn qua `CopyOut` (không bao giờ cắt cụt). | Chỉ gọi theo yêu cầu (on-demand) trong `SpikeSimulationManager.RefreshDiagnosticsSnapshot()` ([SpikeSimulationManager.cs:1882](file:///y:/Learn/ProjectTotNghiep/presentation%20layer/TheSpike/My%20project/Assets/Scripts/Simulation/SpikeSimulationManager.cs#L1882)) khi bật F1 Diagnostics Overlay, và trong `UnityDecoderHarness`. |
| 19 | `Sim_GetSchemaJson` | **C (`extern "C"`)** | `SIM_API int32_t Sim_GetSchemaJson(char* buffer, int32_t capacity, int32_t* outRequiredBytes)`<br>[SpikeNativeApi.cpp:145-153](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SpikeNativeApi.cpp#L145-L153) | **In:** `buffer`, `capacity`.<br>**Out:** `*outRequiredBytes`, mã `SIM_OK` / `SIM_ERR_*`. | Gọi `SimulationRuntime::GetSchemaJson()` $\rightarrow$ `SimSnapshotJson::BuildSchema()` xuất mô tả kiểu, trường, enum, pool và danh sách `excluded` từ `SimSchema.h` (gọi được cả trước `Sim_Initialize`). | Gọi 1 lần khi mở F1 Diagnostics Overlay (`RefreshDiagnosticsSnapshot` dòng `1878`) và trong `UnityDecoderHarness`. |
| 20 | `Sim_GetSlowMoFramesRemaining` | **C (`extern "C"`)** | `SIM_API int32_t Sim_GetSlowMoFramesRemaining()`<br>[SimulationApi.cpp:476-479](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.cpp#L476-L479) | **In:** `void`<br>**Out:** `int32_t` | Đọc `_storage.GetSlowMoFramesRemaining()` (`_slowMoFramesRemaining`). *(Dữ liệu này cũng đã được nhúng sẵn ở byte `+673` của `data`)*. | Dự phòng/truy vấn trực tiếp qua `SpikeNativeBridge.GetSlowMoFramesRemaining()`; runtime ưu tiên đọc trực tiếp `snapshot.rallyState.slowMoFramesRemaining` (`+673`). |
| 21 | `Sim_GetLastSpikeContactHeight` | **C (`extern "C"`)** | `SIM_API float Sim_GetLastSpikeContactHeight()`<br>[SimulationApi.cpp:481-484](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.cpp#L481-L484) | **In:** `void`<br>**Out:** `float` (tọa độ Y tính bằng Sim `px`) | Đọc `_storage.GetLastSpikeContactHeight()` (chính xác `float`, bổ trợ cho trường lượng tử hóa `uint16_t spikeContactHeight` tại byte `+674` của `data`). | Gọi làm fallback trong `SimulationDataTable.ResolveSpikeContactHeight` ([SimulationDataTable.cs:547](file:///y:/Learn/ProjectTotNghiep/presentation%20layer/TheSpike/My%20project/Assets/Table/SimulationDataTable.cs#L547)) khi `rallyState.spikeContactHeight == 0`. |

---

### B.5. Nhóm 5 — Cấu hình, Live RAM Tuning, Tutorial & Chẩn đoán (Configuration & Tuning)

| # | Tên Symbol thực tế | Loại Export | Chữ ký đầy đủ & File định nghĩa | Đầu vào / Đầu ra | Chức năng & Hệ thống nội bộ được gọi | Thời điểm Unity sử dụng |
|---:|---|---|---|---|---|---|
| 22 | `Sim_GetCharacterStats` | **C (`extern "C"`)** | `SIM_API int32_t Sim_GetCharacterStats(uint32_t entityId, float* outAttack, float* outDefense, float* outSpeed, float* outJump)`<br>[SimulationApi.cpp:456-461](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.cpp#L456-L461) | **In:** `entityId` (`0..5`), 4 con trỏ `float*` (cho phép `nullptr` từng con trỏ).<br>**Out:** `SIM_OK` (`0`) hoặc `SIM_ERR_INVALID_ARGUMENT` (`-3` nếu `entityId >= 6`). | Đọc `atk, def, spd, jump` từ `ComponentStorage::characterStatsPool` (`ComponentStorage.h:91-103`). | Gọi khi đồng bộ UI chỉ số, tính quỹ đạo hiển thị (`BallFeedbackPresenter`, `CharacterAnimationBinder`) và lấy chỉ số đầu trận cho gói `Start` gửi lên Server (`FirebaseMatchLogReporter.cs:350-354`). |
| 23 | `Sim_SetCharacterStats` | **C (`extern "C"`)** | `SIM_API int32_t Sim_SetCharacterStats(uint32_t entityId, float attack, float defense, float speed, float jump)`<br>[SimulationApi.cpp:463-468](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.cpp#L463-L468) | **In:** `entityId` (`0..5`), 4 giá trị `float`.<br>**Out:** `SIM_OK` (`0`) hoặc `SIM_ERR_INVALID_ARGUMENT` (`-3`). | Ghi trực tiếp vào `characterStatsPool[entityId]`, cập nhật tỷ lệ `_characterStamina[entityId]` theo `MaxStamina = max(def, 50)` và tăng `_stateVersion` (`ComponentStorage.h:104-134`). | Gọi khi nạp chỉ số nhân vật PvE/PvP đầu trận (`SpikeSimulationManager.ApplyMatchStatsToNative`, `SpikeMetaSession.ApplySessionStatsToNative`), trong Tutorial, và tự động replay từ `RamStatsMirror` sau hot-reload. |
| 24 | `Sim_ResetCharacterStats` | **C (`extern "C"`)** | `SIM_API int32_t Sim_ResetCharacterStats()`<br>[SimulationApi.cpp:470-474](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.cpp#L470-L474) | **In:** `void`<br>**Out:** `int32_t` (`SIM_OK = 0`) | Đưa chỉ số của cả 6 slot `0..5` về `{0, 0, 0, 0}`, hồi đầy stamina và tăng `_stateVersion`. *(Phía C# `TryResetCharacterStats` kiểm tra nếu thấy `0` sẽ nạp lại bộ mặc định `300/80/300/300` & `20/85/85/90`)*. | Gọi khi rời trận / kết thúc session (`SpikeMetaSession.cs:492`, `ActionButtonLayoutController.cs:682`) và trong các test `P02`/`P05`. |
| 25 | `Sim_GetAttackServeConfigPtr` | **C (`extern "C"`)** | `SPIKE_API SystemConfig::SimAttackServeConfig* Sim_GetAttackServeConfigPtr()`<br>[SimulationApi.cpp:486-489](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.cpp#L486-L489) | **In:** `void`<br>**Out:** Con trỏ trực tiếp tới vùng nhớ tĩnh `24B` `&SystemConfig::g_attackServeConfig` trong RAM của DLL/SO. | Cho phép tầng trên đọc/ghi Zero-Copy cấu hình tung bóng Attack Serve `{ baseA, maxA, baseC, maxC, totalStep, tossV0 }`. | Gọi lúc khởi tạo, trong `BallFeedbackPresenter` (vẽ 48 chấm dự đoán quỹ đạo tung bóng) và khi chỉnh Inspector trong Unity Editor qua `Marshal.PtrToStructure` / `Marshal.StructureToPtr` ([SpikeNativeBridge.cs:1751-1828](file:///y:/Learn/ProjectTotNghiep/presentation%20layer/TheSpike/My%20project/Assets/Scripts/Native/SpikeNativeBridge.cs#L1751-L1828)). |
| 26 | `Sim_GetMultiplierReality` | **C (`extern "C"`)** | `SIM_API float Sim_GetMultiplierReality(void)`<br>[SimulationApi.cpp:491-494](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.cpp#L491-L494) | **In:** `void`<br>**Out:** `float` (`> 0.01f`, mặc định `1.0f` hoặc đọc từ `meta_config.json`). | Trả về hệ số tỷ lệ thực tế `SystemConfig::GetMultiplierReality()` dùng để co giãn độ cao nhảy và độ cao quỹ đạo bóng (`1 + 0.5*(R - 1)`). | Gọi trong `SpikeSimulationManager`, `BallFeedbackPresenter`, `SpikeInputAdapter`, `CharacterAnimationBinder`, `SpikeInteractiveTutorialDirector`. |
| 27 | `Sim_SetMultiplierReality` | **C (`extern "C"`)** | `SIM_API void Sim_SetMultiplierReality(float value)`<br>[SimulationApi.cpp:496-499](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.cpp#L496-L499) | **In:** `float value`<br>**Out:** `void` | Cập nhật `SystemConfig::g_multiplierReality = (value > 0.01f) ? value : 1.0f`. | Gọi trên Android trong `SpikeSimulationManager.Start()` ([SpikeSimulationManager.cs:562](file:///y:/Learn/ProjectTotNghiep/presentation%20layer/TheSpike/My%20project/Assets/Scripts/Simulation/SpikeSimulationManager.cs#L562)) sau khi đọc `meta_config.json` từ APK qua `UnityWebRequest`. |
| 28 | `Sim_SetSpikeAssistEnabled` | **C (`extern "C"`)** | `SIM_API void Sim_SetSpikeAssistEnabled(int32_t enabled)`<br>[SimulationApi.cpp:501-510](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.cpp#L501-L510) | **In:** `int32_t` (`0` = tắt, `!= 0` = bật).<br>**Out:** `void` | Bật/tắt cờ hỗ trợ nhảy đón điểm ngọt `SystemConfig::g_enableSpikeAssist`; nếu tắt sẽ gọi `_storage.ClearAllWorldImpacts()`. | Gọi từ cài đặt người chơi (`SpikeSettingsService.cs:235`), Tutorial (`SpikeInteractiveTutorialDirector.cs:2666`) và đồng bộ lại sau `Sim_Initialize`/hot-reload. |
| 29 | `Sim_GetSpikeAssistEnabled` | **C (`extern "C"`)** | `SIM_API int32_t Sim_GetSpikeAssistEnabled(void)`<br>[SimulationApi.cpp:512-515](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.cpp#L512-L515) | **In:** `void`<br>**Out:** `int32_t` (`1` hoặc `0`) | Đọc trạng thái `SystemConfig::g_enableSpikeAssist`. | Gọi trong `BallFeedbackPresenter` (ẩn/hiện vòng mục tiêu Spike Assist trên sân) và test `P05`. |
| 30 | `Sim_SetSlowMotionEnabled` | **C (`extern "C"`)** | `SIM_API void Sim_SetSlowMotionEnabled(int32_t enabled)`<br>[SimulationApi.cpp:562-571](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.cpp#L562-L571) | **In:** `int32_t` (`0` = tắt, `!= 0` = bật).<br>**Out:** `void` | Bật/tắt `SystemConfig::g_enableSlowMotion`; nếu tắt sẽ xóa ngay `_slowMoFramesRemaining = 0` (`TriggerSlowMotion(0)`), phục vụ Headless Replay khớp 1-1 `PhysicsTick` mà không trượt `std::rand()`. | Gọi qua `SpikeNativeBridge.SetSlowMotionEnabled` khi cấu hình replay/test và đồng bộ lại sau hot-reload. |
| 31 | `Sim_GetSlowMotionEnabled` | **C (`extern "C"`)** | `SIM_API int32_t Sim_GetSlowMotionEnabled(void)`<br>[SimulationApi.cpp:573-576](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.cpp#L573-L576) | **In:** `void`<br>**Out:** `int32_t` (`1` hoặc `0`) | Đọc trạng thái `SystemConfig::g_enableSlowMotion`. | Gọi qua `SpikeNativeBridge.GetSlowMotionEnabled()`. |
| 32 | `Sim_SetTutorialMode` | **C (`extern "C"`)** | `SIM_API void Sim_SetTutorialMode(int32_t enabled, int32_t disableBot, int32_t freezeScoreAndAutoReset)`<br>[SimulationApi.cpp:517-520](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.cpp#L517-L520) | **In:** 3 cờ `int32_t` (`0` / `!= 0`).<br>**Out:** `void` | Bật/tắt chế độ hướng dẫn trong `ComponentStorage` (cho phép tắt `AIInputSystem` và đóng băng điểm số/reset tự động). | Gọi xuyên suốt 3 màn hướng dẫn bởi `SpikeInteractiveTutorialDirector.cs` và tự động reset về `(0,0,0)` khi thoát trận / `Sim_Initialize` / `Sim_Shutdown`. |
| 33 | `Sim_GetTutorialMode` | **C (`extern "C"`)** | `SIM_API int32_t Sim_GetTutorialMode(void)`<br>[SimulationApi.cpp:522-525](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.cpp#L522-L525) | **In:** `void`<br>**Out:** `int32_t` (`1` hoặc `0`) | Đọc `_storage.IsTutorialModeEnabled()`. | Dùng trong kiểm thử `P05MetaProgressionAcceptanceTests.cs`. |
| 34 | `Sim_SetTutorialBallStationary` | **C (`extern "C"`)** | `SIM_API int32_t Sim_SetTutorialBallStationary(float ballPosX, float ballPosY, int32_t touchTeam)`<br>[SimulationApi.cpp:527-530](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.cpp#L527-L530) | **In:** tọa độ Sim `px` `(ballPosX, ballPosY)`, `touchTeam` (`0=LEFT, 1=RIGHT`).<br>**Out:** `int32_t` (`1` thành công, `0` thất bại). | Treo bóng đứng yên trên không (`a = 0, speed = 0, stateFrame = Alive`) tại vị trí chỉ định để người chơi tập nhảy đập trong Tutorial (`SimulationRuntime.cpp:621-652`). | Gọi bởi `SpikeInteractiveTutorialDirector.cs` trong các bài tập Spike tại chỗ. |
| 35 | `Sim_LaunchTutorialBall` | **C (`extern "C"`)** | `SIM_API int32_t Sim_LaunchTutorialBall(float startPosX, float startPosY, float targetPosX, float targetPosY, float apexC, float speedAbsPxPerTick, int32_t touchTeam, int32_t lastActionCode)`<br>[SimulationApi.cpp:532-545](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.cpp#L532-L545) | **In:** điểm đầu, điểm đích, đỉnh `apexC`, tốc độ ngang `px/tick`, `touchTeam`, `lastActionCode`.<br>**Out:** `int32_t` (`1` thành công, `0` thất bại). | Giải phương trình parabol đi qua điểm đầu – đỉnh – điểm đích, đặt `stateFrame = Alive`, tính lại `landingX` và cờ `RefreshReceiveSpeedBuff()` để bắn bóng tập đỡ/trượt trong Tutorial (`SimulationRuntime.cpp:654-710`). | Gọi bởi `SpikeInteractiveTutorialDirector.cs` trong các bài tập Bump/Slide/Spike bóng bay. |
| 36 | `Sim_SetEntityPosition` | **C (`extern "C"`)** | `SIM_API int32_t Sim_SetEntityPosition(uint32_t entityId, float posX, float posY)`<br>[SimulationApi.cpp:547-550](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.cpp#L547-L550) | **In:** `entityId` (`0..5` hoặc `7=BALL`), tọa độ Sim `px` `(posX, posY)`.<br>**Out:** `int32_t` (`1` thành công, `0` thất bại). | Dịch chuyển tức thời nhân vật hoặc bóng về vị trí bài tập (kẹp `posY >= MIN_Y`, xóa trạng thái nhảy/slide nếu chạm đất) (`SimulationRuntime.cpp:712-752`). | Gọi bởi `SpikeInteractiveTutorialDirector.cs` để đặt vị trí xuất phát cho Player và đưa Bot ra ngoài màn hình trong Tutorial. |
| 37 | `Sim_SetCharacterStaminaPercent` | **C (`extern "C"`)** | `SIM_API int32_t Sim_SetCharacterStaminaPercent(uint32_t entityId, float staminaPercent)`<br>[SimulationApi.cpp:552-555](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.cpp#L552-L555) | **In:** `entityId` (`0..5`), `staminaPercent` (`0..100`).<br>**Out:** `int32_t` (`1` thành công, `0` thất bại). | Đặt phần trăm thể lực của nhân vật trong `_characterStamina[entityId]` (`SimulationRuntime.cpp:754-762`). | Gọi bởi `SpikeInteractiveTutorialDirector.cs` để hồi 100% thể lực đầu mỗi pha tập. |
| 38 | `Sim_SetDiagnostics` | **C (`extern "C"`)** | `SIM_API int32_t Sim_SetDiagnostics(uint32_t flags, const char* outputPath)`<br>[SpikeNativeApi.cpp:162-170](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SpikeNativeApi.cpp#L162-L170) | **In:** bitmask `SIM_DIAG_*`, đường dẫn file JSONL (`nullptr` hoặc `flags=0` để tắt).<br>**Out:** `SIM_OK` (`0`) hoặc `SIM_ERR_IO` (`-4`). | Mở/đóng luồng ghi JSONL chẩn đoán chỉ-đọc `SimDiagnostics::Configure`. | Khai báo trong `SpikeNativeBridge.cs:1385`; dùng chủ yếu trong `SimDiagRunner` và phiên gỡ lỗi chuyên sâu. |
| 39 | `Sim_RequestDiagnosticSnapshot` | **C (`extern "C"`)** | `SIM_API int32_t Sim_RequestDiagnosticSnapshot(uint64_t tick)`<br>[SpikeNativeApi.cpp:172-176](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SpikeNativeApi.cpp#L172-L176) | **In:** `uint64_t tick`<br>**Out:** `int32_t` (`SIM_OK = 0`) | Đăng ký xuất 1 bản snapshot JSON đầy đủ vào file JSONL khi bộ đếm đạt `tick`. | Khai báo trong `SpikeNativeBridge.cs:1396`; dùng bởi `SimDiagRunner`. |
| 40 | `Sim_SetLegacyLogEnabled` | **C (`extern "C"`)** | `SIM_API void Sim_SetLegacyLogEnabled(int32_t enabled)`<br>[SpikeNativeApi.cpp:178-181](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SpikeNativeApi.cpp#L178-L181) | **In:** `int32_t enabled`<br>**Out:** `void` | Bật/tắt cờ `SimLogControl::Enabled()` cho macro `SIM_LOG` (mặc định `false` để tránh spam I/O console). | Khai báo trong `SpikeNativeBridge.cs:1407`; dùng bởi test harnesses (`SimDiagRunner`, `UnityDecoderHarness`). |

---

### B.6. Nhóm 6 — Giải phóng tài nguyên (Resource Teardown)

| # | Tên Symbol thực tế | Loại Export | Chữ ký đầy đủ & File định nghĩa | Đầu vào / Đầu ra | Chức năng & Hệ thống nội bộ được gọi | Thời điểm Unity sử dụng |
|---:|---|---|---|---|---|---|
| 41 | `Sim_Shutdown` | **C (`extern "C"`)** | `SIM_API void Sim_Shutdown()`<br>[SpikeNativeApi.cpp:107-110](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SpikeNativeApi.cpp#L107-L110) | **In:** `void`<br>**Out:** `void` | Gọi `SimulationRuntime::Shutdown()` (`SimulationRuntime.cpp:586-613`): đặt `_initialized = false`, reset `MultiplierReality = 1.0f`, giải phóng toàn bộ `11` `std::unique_ptr` ECS Systems, xóa sạch các pool trong `_storage` và `_intentStorage`, đóng file `_diag.Close()`. Cho phép gọi lại `Sim_Initialize` về sau. | Gọi khi hủy scene / thoát Play Mode tại `SpikeSimulationManager.OnDestroy()` ([SpikeSimulationManager.cs:1901](file:///y:/Learn/ProjectTotNghiep/presentation%20layer/TheSpike/My%20project/Assets/Scripts/Simulation/SpikeSimulationManager.cs#L1901)), trước khi `FreeLibrary` khi hot-reload DLL ([SpikeNativeBridge.cs:937](file:///y:/Learn/ProjectTotNghiep/presentation%20layer/TheSpike/My%20project/Assets/Scripts/Native/SpikeNativeBridge.cs#L937)), và khi kết thúc mỗi bộ test `P02`/`P03`/`P04`. |
| 42 | `?Shutdown@Simulation@@YAXXZ` | **C++ (`namespace Simulation`)** | `SIM_API void Simulation::Shutdown()`<br>[SimulationApi.cpp:593-596](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.cpp#L593-L596) | **In:** `void`<br>**Out:** `void` | Gọi `SimulationRuntime::GetInstance().Shutdown()`. | **Unity KHÔNG sử dụng** (C++ wrapper nội bộ). |

---

### B.7. Nhóm 7 — Xử lý lỗi (Error Handling)

| # | Tên Symbol thực tế | Loại Export | Chữ ký đầy đủ & File định nghĩa | Đầu vào / Đầu ra | Chức năng & Hệ thống nội bộ được gọi | Thời điểm Unity sử dụng |
|---:|---|---|---|---|---|---|
| 43 | `Sim_GetLastError` | **C (`extern "C"`)** | `SIM_API int32_t Sim_GetLastError(char* buffer, int32_t capacity, int32_t* outRequiredBytes)`<br>[SpikeNativeApi.cpp:155-160](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SpikeNativeApi.cpp#L155-L160) | **In:** `buffer`, `capacity`.<br>**Out:** `*outRequiredBytes`, mã `SIM_OK` / `SIM_ERR_*`. | Sao chép chuỗi lỗi UTF-8 tĩnh `LastError()` ra buffer do caller cấp phát thông qua `CopyOut` (không bao giờ cắt cụt). | Được bọc bởi `SpikeNativeJson.GetLastError()` ([SpikeNativeBridge.cs:2303-2307](file:///y:/Learn/ProjectTotNghiep/presentation%20layer/TheSpike/My%20project/Assets/Scripts/Native/SpikeNativeBridge.cs#L2303-L2307)) khi tra cứu lỗi API v2 / Diagnostics. |

---

## C. Cấu trúc dữ liệu tại ranh giới ABI & Bảng Memory Layout

Toàn bộ các struct C ABI đều đặt trong vùng `#pragma pack(push, 4)` ... `#pragma pack(pop)` phía C++ và `[StructLayout(LayoutKind.Sequential, Pack = 4)]` phía C#, đảm bảo **alignment tối đa của mọi trường bị kẹp ở `4 bytes`** (`effective_align = min(sizeof(field_scalar), 4)`), tạo ra layout nhị phân đồng nhất 100% giữa **Windows `x86_64` (MSVC)** và **Android `arm64-v8a` (Clang NDK)**.

---

### C.1. Định nghĩa Struct nguyên văn tại tầng C++ (`SimulationApi.h`)

Trích nguyên văn từ [SimulationApi.h:37-203](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.h#L37-L203):

```cpp
#pragma pack(push, 4)

struct SimVec2Data
{
    float x = 0.0f;
    float y = 0.0f;
};

struct SimPositionComponentData
{
    SimVec2Data position;
};

struct SimSizeComponentData
{
    SimVec2Data size;
};

struct SimJumpUpFrameComponentData
{
    int32_t remainingFrames = 0;
};

struct SimCharacterActionStateData
{
    int32_t status = 0;       // ActionState enum: 0=None, 1=Jump, 2=Spike, etc.
    float remainTime = 0.0f;  // Remaining cooldown in milliseconds
};

struct SimCharacterIntentData
{
    float moveX = 0.0f;
    int32_t finalIntent = 0;  // FinalIntent enum
};

struct SimVelocityIntentData
{
    float vx = 0.0f;
    float vy = 0.0f;
};

struct SimBallTrajectoryComponentData
{
    int32_t type = 0;         // 0: Linear, 1: Parabolic
    float speed = 0.0f;
    float a = 0.0f;
    float b = 0.0f;
    float c = 0.0f;
};

struct SimCharacterPresentationData
{
    int32_t animId;              // SimAnimId (byte offset 124 in SimEntityData)
    int32_t cooldownAction;      // SimActionState of active skill cooldown (byte offset 128)
    float cooldownRemainMs;      // Remaining skill cooldown in ms (byte offset 132)
    float cooldownDurationMs;    // Total skill cooldown duration in ms (byte offset 136)
    union
    {
        int32_t staminaPercent;  // Authoritative Character Stamina 0..100% (byte offset 140)
        int32_t reserved;        // Legacy alias preserving 20-byte struct compatibility (byte offset 140)
    };
};

struct SimBallGamePlayStateData
{
    float landingX = 0.0f;
    int32_t stateFrame = 0;
    int32_t collisionState = 0; // BallCollisionState
};

struct SimMatchStateData
{
    int32_t leftScore = 0;
    int32_t rightScore = 0;
    int32_t servingTeam = 0;
    uint32_t leftServingEntity = 0;
    uint32_t rightServingEntity = 0;
    int32_t finished = 0;
    int32_t matchWinner = 0;
};

struct SimRallyStateData
{
    uint32_t lastTouch = 8;    // GameConfig::NONE
    uint8_t touchCount = 0;
    uint8_t slowMoFramesRemaining = 0; // Active full-world slow-motion countdown
    uint16_t spikeContactHeight = 0;   // Ball Y coordinate (Sim px) at the moment of last Spike contact (byte offset 674 of SimData)
};

struct SimComponentFlags
{
    int32_t hasPosition = 0;
    int32_t hasSize = 0;
    int32_t hasJumpUpFrame = 0;
    int32_t hasCharacterActionState = 0;
    int32_t hasCharacterIntent = 0;
    int32_t hasVelocityIntent = 0;
    int32_t hasBallTrajectory = 0;
    int32_t hasBallGameplayState = 0;
};

struct SimEntityData
{
    uint32_t entityId = 0;
    char roleName[32] = {0};   // "PLAYER", "OPPONENT_1", "BALL", "NET"
    int32_t team = -1;         // 0: LEFT, 1: RIGHT, -1: NONE
    int16_t isGrounded = 0;
    int16_t airborneState = 0;
    int32_t facingDirection = 0; // -1: Left, 1: Right

    SimComponentFlags flags;

    SimPositionComponentData position;
    SimSizeComponentData size;
    SimJumpUpFrameComponentData jumpFrame;
    SimCharacterActionStateData actionState;
    SimCharacterIntentData characterIntent;
    SimVelocityIntentData velocityIntent;
    union
    {
        SimBallTrajectoryComponentData ballTrajectory{};
        SimCharacterPresentationData characterPresentation;
    };
    SimBallGamePlayStateData ballGameplayState;
};

struct data
{
    int32_t status = 0;        // 0 = SIM_OK
    uint64_t tick = 0;         // Authoritative simulation tick
    int32_t entityCount = 4;   // Exactly 4 entities
    SimEntityData entities[4]; // [0]=PLAYER, [1]=OPPONENT_1, [2]=BALL, [3]=NET

    SimMatchStateData matchState;
    SimRallyStateData rallyState;

    char formattedJson[4096] = {0}; // Structured snapshot representation
};

static constexpr uint32_t MAX_INPUT_BUTTONS = 8;

struct Input
{
    uint32_t buttonCount = 0;
    uint32_t buttonIds[MAX_INPUT_BUTTONS] = {0};

    bool IsEmpty() const
    {
        return buttonCount == 0;
    }
};

#pragma pack(pop)

static_assert(sizeof(Input) == 36, "ABI size mismatch: sizeof(Input) must be 36 bytes");
static_assert(sizeof(SimCharacterPresentationData) == 20, "ABI size mismatch: sizeof(SimCharacterPresentationData) must be 20 bytes");
static_assert(sizeof(SimEntityData) == 156, "ABI size mismatch: sizeof(SimEntityData) must be 156 bytes");
static_assert(sizeof(data) == 4772, "ABI size mismatch: sizeof(data) must be 4772 bytes");
static_assert(offsetof(SimEntityData, ballTrajectory) == 124, "ABI offset mismatch: ballTrajectory must be at byte 124");
static_assert(offsetof(SimEntityData, characterPresentation) == 124, "ABI offset mismatch: characterPresentation must be at byte 124");
static_assert(offsetof(SimCharacterPresentationData, animId) == 0, "ABI offset mismatch: animId must be at +0 (byte 124)");
static_assert(offsetof(SimCharacterPresentationData, cooldownAction) == 4, "ABI offset mismatch: cooldownAction must be at +4 (byte 128)");
static_assert(offsetof(SimCharacterPresentationData, cooldownRemainMs) == 8, "ABI offset mismatch: cooldownRemainMs must be at +8 (byte 132)");
static_assert(offsetof(SimCharacterPresentationData, cooldownDurationMs) == 12, "ABI offset mismatch: cooldownDurationMs must be at +12 (byte 136)");
static_assert(offsetof(SimCharacterPresentationData, staminaPercent) == 16, "ABI offset mismatch: staminaPercent must be at +16 (byte 140)");
static_assert(offsetof(SimEntityData, ballGameplayState) == 144, "ABI offset mismatch: ballGameplayState must be at byte 144");
```

Và struct cấu hình RAM trực tiếp trong [SystemConf.h:374-382](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Config/System/SystemConf.h#L374-L382) cùng Legacy struct `SimSnapshot` trong [SpikeNativeApi.h:78-124](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SpikeNativeApi.h#L78-L124):

```cpp
// SystemConf.h:374-382 (24 bytes, 6 contiguous floats)
struct SimAttackServeConfig
{
    float baseA;
    float maxA;
    float baseC;
    float maxC;
    float totalStep;
    float tossV0;
};

// SpikeNativeApi.h:78-124 (Legacy v1 Struct ABI: 316 bytes)
#pragma pack(push, 4)
typedef struct {
    float posX, posY, sizeX, sizeY;
    int32_t actionState;
    float actionRemainTime, moveX;
    int32_t isGrounded, facingDirection;
} SimEntitySnapshot; // 36 bytes

typedef struct {
    float posX, posY, speed;
    int32_t trajectoryType;
    float landingX;
    int32_t stateFrame;
} SimBallSnapshot; // 24 bytes

typedef struct {
    int32_t leftScore, rightScore, servingTeam, servingEntity;
    int32_t finished, matchWinner, lastTouchEntity, touchCount;
} SimMatchSnapshot; // 32 bytes

typedef struct {
    uint64_t frameNumber;          // +0..+7   (8B)
    SimEntitySnapshot entities[6]; // +8..+223 (216B)
    SimEntitySnapshot net;         // +224..+259 (36B)
    SimBallSnapshot ball;          // +260..+283 (24B)
    SimMatchSnapshot match;        // +284..+315 (32B)
} SimSnapshot; // Total = 316 bytes
#pragma pack(pop)
```

---

### C.2. Khai báo đối ứng phía C# (`SpikeNativeBridge.cs`) & Kỹ thuật giữ Blittable 100%

Trong .NET / Mono / Unity IL2CPP, nếu một struct chứa mảng cố định dùng `[MarshalAs(UnmanagedType.ByValArray)]` hoặc chuỗi cố định dùng `[MarshalAs(UnmanagedType.ByValTStr)]`, struct đó trở thành **Non-Blittable** (bắt buộc bộ marshaler phải cấp phát vùng nhớ trung gian, copy từng trường, và trên nhiều ABI x64/ARM64 sẽ gây lỗi hoặc sụp đổ hiệu năng khi dùng làm **kiểu trả về theo giá trị** của `Get_data`).

Để `NativeSimInput` (`36B`), `NativeSimEntity` (`156B`) và `NativeSimData` (`4772B`) **100% Blittable** (copy nguyên khối bit-exact bằng `memcpy` / thanh ghi mà không qua marshaler conversion), [SpikeNativeBridge.cs:198-605](file:///y:/Learn/ProjectTotNghiep/presentation%20layer/TheSpike/My%20project/Assets/Scripts/Native/SpikeNativeBridge.cs#L198-L605) sử dụng 4 kỹ thuật sau:

1. **Trải phẳng mảng nhỏ thành các trường vô hướng liên tiếp (Scalar Field Unrolling):**
   - `uint32_t buttonIds[8]` $\rightarrow$ `public uint btn0, btn1, btn2, btn3, btn4, btn5, btn6, btn7;` (`NativeSimInput`, dòng `199-210`).
   - `SimEntityData entities[4]` $\rightarrow$ `public NativeSimEntity entity0, entity1, entity2, entity3;` (`NativeSimData`, dòng `569-578`).
2. **Mã hóa mảng `char roleName[32]` thành 4 từ `ulong` (`4 x 8B = 32B` với `Pack = 4`):**
   - `NativeSimRoleName32` (`SpikeNativeBridge.cs:349-359`) khai báo `ulong part0, part1, part2, part3;` và giải mã ASCII sang `string` có cache từ điển `(ulong, ulong, ulong, ulong) -> string` (0 cấp phát GC sau lần gặp đầu tiên của `"PLAYER"`, `"OPPONENT_1"`, `"BALL"`, `"NET"`!).
3. **Đặt kích thước tĩnh cho buffer `char formattedJson[4096]`:**
   - `[StructLayout(LayoutKind.Sequential, Size = 4096)] public struct NativeSimFormattedJson4096 { public byte firstByte; }` (`SpikeNativeBridge.cs:510-514`) giữ đúng `4096 bytes` blittable mà không ép CLR tạo `System.String` 4 KB ở mỗi tick 60 Hz.
4. **Giải mã Union `20B` (`+124..+143`) bằng Bit-Reinterpret cục bộ (`FloatIntBits`):**
   - `NativeSimEntity` khai báo trường `public NativeSimBallTrajectory ballTrajectory;` (`int type, float speed, float a, float b, float c` = `20B`) ở offset `+124`.
   - Khi thực thể là nhân vật (`flags.hasBallTrajectory == 0`), phương thức `GetCharacterPresentation()` (`SpikeNativeBridge.cs:538-565`) dùng `[StructLayout(LayoutKind.Explicit, Size = 4)] struct FloatIntBits` để đọc lại bit-pattern IEEE-754 mà không bị ép kiểu số học:
     - `ballTrajectory.type` (`int`, `+124`) $\rightarrow$ `animId`
     - `FloatIntBits(ballTrajectory.speed).i` (`+128`) $\rightarrow$ `cooldownAction`
     - `ballTrajectory.a` (`float`, `+132`) $\rightarrow$ `cooldownRemainMs`
     - `ballTrajectory.b` (`float`, `+136`) $\rightarrow$ `cooldownDurationMs`
     - `FloatIntBits(ballTrajectory.c).i` (`+140`) $\rightarrow$ `staminaPercent`

---

### C.3. Bảng Memory Layout chi tiết tới từng Byte

#### 1. `Input` / `NativeSimInput` — Tổng kích thước: **`36 Bytes`** (Alignment: `4B`, Padding: **`0 Bytes`**)

| Byte Offset | Kích thước | Trường C++ (`Input`) | Trường C# (`NativeSimInput`) | Ý nghĩa & Quy ước truyền |
|---|---:|---|---|---|
| `+0..+3` | `4B` | `uint32_t buttonCount` | `uint buttonCount` | Số lượng ID nút đang kích hoạt trong tick hiện tại (`0..8`). |
| `+4..+35` | `32B` | `uint32_t buttonIds[8]` | `uint btn0 .. btn7` | Danh sách ID nút trừu tượng theo `button_mapping.json`: `1=left`, `2=right`, `3=bump`, `4=serve`, `5=jump_only`, `6=spikelight`, `7=spikemedium`, `8=spikestrong`, cộng `9=JumpSpike` (nhảy đập trên không) và `10=Slide` (trượt cứu bóng). |

- **Cách truyền & Sở hữu bộ nhớ:** Truyền **theo giá trị (by value)** từ stack của C# sang C++. C++ chỉ đọc trong phạm vi thân hàm `Get_data`, không giữ con trỏ sau khi hàm kết thúc.

---

#### 2. `SimEntityData` / `NativeSimEntity` — Tổng kích thước: **`156 Bytes`** (Alignment: `4B`, Padding: **`0 Bytes`**)

| Byte Offset | Kích thước | Trường C++ (`SimEntityData`) | Trường C# (`NativeSimEntity`) | Ý nghĩa & Các vị trí Overloaded theo loại Entity |
|---|---:|---|---|---|
| `+0..+3` | `4B` | `uint32_t entityId` | `uint entityId` | ID thực thể gốc trong ECS: `0` (`PLAYER`), `3` (`OPPONENT_1`), `7` (`BALL`), `6` (`NET`). |
| `+4..+35` | `32B` | `char roleName[32]` | `NativeSimRoleName32 roleName` | Chuỗi vai trò ASCII kết thúc bằng NUL (`"PLAYER"`, `"OPPONENT_1"`, `"BALL"`, `"NET"`). |
| `+36..+39` | `4B` | `int32_t team` | `int team` | `0` = đội Trái (`LEFT`), `1` = đội Phải (`RIGHT`), `-1` = trung lập (`BALL`, `NET`). |
| `+40..+41` | `2B` | `int16_t isGrounded` | `short isGrounded` | `1` nếu `position.y <= MIN_Y + 0.1f` (`265.1 px`), ngược lại `0`. |
| `+42..+43` | `2B` | `int16_t airborneState` | `short airborneState` | Pha trên không (`0 = Grounded`, `1 = JumpUp`, `2 = Fall`). *(Ghép khít `2B + 2B = 4B` với `isGrounded` $\rightarrow$ `0B` padding).* |
| `+44..+47` | `4B` | `int32_t facingDirection` | `int facingDirection` | Hướng quay mặt: `+1` (Phải), `-1` (Trái). Khi đang `Slide`, khóa theo hướng trượt `_slideDirection`. |
| `+48..+79` | `32B` | `SimComponentFlags flags` (`8 x int32_t`) | `NativeSimComponentFlags flags` (`8 x int`) | 8 cờ hiện diện component (`0` hoặc `1`): `+48 hasPosition`, `+52 hasSize`, `+56 hasJumpUpFrame`, `+60 hasCharacterActionState`, `+64 hasCharacterIntent`, `+68 hasVelocityIntent`, `+72 hasBallTrajectory`, `+76 hasBallGameplayState`. |
| `+80..+87` | `8B` | `position.position.{x, y}` (`2 x float`) | `position.position.{x, y}` | Góc **trái-dưới (bottom-left)** của hộp va chạm AABB theo Sim `px` (`80 px = 1m`, sàn `MIN_Y = 265`, tâm lưới `NET_X = 1370`). |
| `+88..+95` | `8B` | `size.size.{x, y}` (`2 x float`) | `size.size.{x, y}` | Kích thước AABB (Sim `px`): Player `40x160`, Opponent `40x120`, Ball `28.8x28.8`, Net `8x224`. |
| `+96..+99` | `4B` | `jumpFrame.remainingFrames` (`int32_t`) | `jumpFrame.remainingFrames` | Số frame xung lực bay lên còn lại từ `jumpUpFramePool`. |
| `+100..+107` | `8B` | `actionState.{status, remainTime}` (`int32_t + float`) | `actionState.{status, remainTime}` | • **Trên Nhân vật (`0, 3`):** `status` (`ActionState`) và `remainTime` (ms cooldown còn lại).<br>• **Overload trên `BALL (7)` (`flags.hasCharacterActionState == 0`):** `+100` (`actionState.status`) mang `BallGamePlayState.lastAct` (`ActionState` chạm bóng cuối cùng)! |
| `+108..+115` | `8B` | `characterIntent.{moveX, finalIntent}` (`float + int32_t`) | `characterIntent.{moveX, finalIntent}` | • **Trên Nhân vật (`0, 3`):** `+108` là bước dịch ngang `moveX` (`px/tick`), `+112` là `finalIntent` (`FinalIntent`).<br>• **Overload trên `BALL (7)` (`flags.hasCharacterIntent == 0`):** **`+112`** (`characterIntent.finalIntent`) mang cờ `shouldZoomInCamera` (`1` hoặc `0`)! |
| `+116..+123` | `8B` | `velocityIntent.{vx, vy}` (`2 x float`) | `velocityIntent.{vx, vy}` | Vận tốc rơi/bay mỗi tick (`px/tick`). Trên `BALL`, C++ tính đạo hàm vận tốc dọc `vy` từ độ dốc parabol `2*a*(x+b)*speed`. |
| `+124..+143` | **`20B`** | **`union { ballTrajectory; characterPresentation; }`** | `ballTrajectory` + `GetCharacterPresentation()` | • **Nhánh A — `BALL (7)` (`hasBallTrajectory == 1`):** `+124 type` (`0=Linear, 1=Parabolic`), `+128 speed`, `+132 a`, `+136 b`, `+140 c`.<br>• **Nhánh B — Nhân vật (`0, 3`) (`hasBallTrajectory == 0`):** `+124 animId` (`SimAnimId`), `+128 cooldownAction` (`SimActionState`), `+132 cooldownRemainMs` (`float`), `+136 cooldownDurationMs` (`float`), `+140 staminaPercent` / `reserved` (`int32_t`, `0..100%`). |
| `+144..+155` | `12B` | `ballGameplayState.{landingX, stateFrame, collisionState}` | `ballGameplayState.{landingX, stateFrame, collisionState}` | Chỉ có hiệu lực trên `BALL (7)`: `+144 landingX` (`float`), `+148 stateFrame` (`0=Reset, -1=Alive, >0=PostPointBounce`), `+152 collisionState` (`int32_t`). |

---

#### 3. `data` / `NativeSimData` — Tổng kích thước: **`4772 Bytes`** (Alignment: `4B`, Padding: **`0 Bytes`**)

| Byte Offset | Kích thước | Trường C++ (`data`) | Trường C# (`NativeSimData`) | Phân tích Alignment & Nội dung |
|---|---:|---|---|---|
| `+0..+3` | `4B` | `int32_t status` | `int status` | `0` (`SIM_OK`) khi snapshot hợp lệ. |
| **`+4..+11`** | **`8B`** | **`uint64_t tick`** | **`ulong tick`** | **Điểm nhạy cảm nhất về `#pragma pack(4)`:** Nếu dùng default alignment `8B`, trình biên dịch sẽ chèn `4B` padding tại `+4..+7` và đẩy `tick` sang `+8..+15`! Nhờ `pack(4)`, `uint64_t` có alignment `4B` nên nằm khít tại `+4..+11` với **`0B` padding**. |
| `+12..+15` | `4B` | `int32_t entityCount` | `int entityCount` | Luôn bằng `4` trong chế độ 1v1 hiện tại. |
| `+16..+171` | `156B` | `entities[0]` | `NativeSimEntity entity0` | Slot cố định 0: `PLAYER` (`entityId = 0`, `team = 0`). |
| `+172..+327` | `156B` | `entities[1]` | `NativeSimEntity entity1` | Slot cố định 1: `OPPONENT_1` (`entityId = 3`, `team = 1`). |
| `+328..+483` | `156B` | `entities[2]` | `NativeSimEntity entity2` | Slot cố định 2: `BALL` (`entityId = 7`, `team = -1`). |
| `+484..+639` | `156B` | `entities[3]` | `NativeSimEntity entity3` | Slot cố định 3: `NET` (`entityId = 6`, `team = -1`). |
| `+640..+667` | `28B` | `SimMatchStateData matchState` | `NativeSimMatchState matchState` | `7 x 4B`: `+640 leftScore`, `+644 rightScore`, `+648 servingTeam`, `+652 leftServingEntity`, `+656 rightServingEntity`, `+660 finished`, `+664 matchWinner`. |
| `+668..+675` | `8B` | `SimRallyStateData rallyState` | `NativeSimRallyState rallyState` | `+668..+671 uint32 lastTouch` (`4B`), `+672 uint8 touchCount` (`1B`), **`+673 uint8 slowMoFramesRemaining` (`1B`)**, **`+674..+675 uint16 spikeContactHeight` (`2B`)**. Tổng `4+1+1+2 = 8B` (`0B` padding). |
| `+676..+4771` | `4096B` | `char formattedJson[4096]` | `NativeSimFormattedJson4096 formattedJson` | Chuỗi JSON tóm tắt được ghi bằng `std::snprintf` (`SimulationApi.cpp:417-451`). Tổng kết cấu trúc: `676 + 4096 = 4772B` (`4772 % 4 == 0`, không có tail padding dưới `pack(4)`). |

- **Vòng đời & Quyền sở hữu bộ nhớ của `data` (`4772B`):**
  1. `Get_data` khởi tạo biến cục bộ `data result{};` trên stack C++, điền đầy giá trị và trả về theo giá trị (return-by-value).
  2. ABI phần cứng chép `4772 bytes` trực tiếp vào vùng nhớ stack do caller C# cấp phát sẵn (`NativeSimData snap = SpikeNativeBridge.Get_data(input);`).
  3. `SimulationDataTable.UpdateFromNativeSnapshot(snap)` giải mã `snap` thành 4 bản ghi `SimulationEntityRecord` (value-type struct) và `SimulationMatchRecord` vào `backEntities`, sau đó hoán đổi tham chiếu `frontEntities <-> backEntities`. Toàn bộ `snap` sống trên stack của `StepOnce()` (và 1 bản sao field `lastNativeSnapshot` trong `SpikeSimulationManager`), **không hề có cấp phát heap xuyên biên ABI và không bao giờ cần gọi `free()`**.

---

#### 4. `SimAttackServeConfig` / `NativeAttackServeConfig` — Tổng kích thước: **`24 Bytes`** (Alignment: `4B`, Padding: **`0 Bytes`**)

| Byte Offset | Kích thước | Trường C++ / C# | Giá trị mặc định (`SystemConf.h:384-391`) | Ý nghĩa vật lý |
|---|---:|---|---:|---|
| `+0..+3` | `4B` | `float baseA` | `-42.00f` | Hệ số mở parabol ban đầu khi vừa giữ nút `Bump` (thang $\times 10^{-3}$). |
| `+4..+7` | `4B` | `float maxA` | `-23.00f` | Hệ số mở parabol khi giữ đầy lực tung bóng. |
| `+8..+11` | `4B` | `float baseC` | `590.0f` | Đỉnh cao parabol tối thiểu (Sim `px`, ở `1.0x` reality). |
| `+12..+15` | `4B` | `float maxC` | `860.0f` | Đỉnh cao parabol tối đa (Sim `px`, ở `1.0x` reality). |
| `+16..+19` | `4B` | `float totalStep` | `54.0f` | Số tick giữ nút để nạp từ `base` lên `max` (`54 ticks = 0.90s @ 60 Hz`). |
| `+20..+23` | `4B` | `float tossV0` | `46.5f` | Vận tốc tung bóng khi nhả nút `Bump` (`speed = 46.5 * 0.04 = 1.86 px/tick`). |

- **Quyền sở hữu & Vòng đời vùng nhớ:** Khác với `Input`/`data`, vùng nhớ `24 bytes` này thuộc **Data/BSS Segment tĩnh của thư viện native** (`inline SimAttackServeConfig SystemConfig::g_attackServeConfig`). Con trỏ `IntPtr` trả về từ `Sim_GetAttackServeConfigPtr()` có hiệu lực suốt thời gian `SpikeCrossCore` đang được nạp trong tiến trình (và sẽ đổi địa chỉ nếu Windows Editor thực hiện `FreeLibrary` + `LoadLibrary` bản shadow-copy mới — do đó `SpikeNativeBridge` phát sự kiện `OnAttackServeConfigRamChanged(cfg, ptr)` để cập nhật lại địa chỉ mới). C# tuyệt đối **không** được gọi `Marshal.FreeHGlobal` lên con trỏ này.

---

#### 5. Các Struct C++ Export KHÔNG tương thích C ABI (`namespace Simulation` trong `SimulationApi.h:262-271`)

```cpp
namespace Simulation
{
    struct UpdateParameters { Input input; TypeInput typeInput = TypeInput::Unknown; };
    struct JsonData { std::string value; }; // <-- NON-POD C++ STL Object!
}
```
- `Simulation::JsonData` chứa `std::string` (phụ thuộc kích thước SSO buffer, allocator của MSVC CRT vs libc++ NDK, destructor C++). Các struct/hàm trong `namespace Simulation` **chỉ dành cho C++ test liên kết cùng trình biên dịch (`SimulationArchTest.cpp`)**, hoàn toàn không đi qua C# P/Invoke.

---

## D. Cơ chế hoạt động thực tế của C ABI

### D.1. `extern "C"`, Export Visibility & Name Mangling

1. **Tắt Name Mangling bằng `extern "C"`:**
   - Trong [SimulationApi.h:218-242](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.h#L218-L242) và [SpikeNativeApi.h:129-269](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SpikeNativeApi.h#L129-L269), toàn bộ 38 hàm giao tiếp với Unity được bọc trong khối `extern "C" { ... }`. Điều này buộc MSVC (`cl.exe`) và Android NDK Clang (`clang++`) xuất tên symbol phẳng đúng bằng tên hàm C (`Get_data`, `Sim_Initialize`, `Sim_GetPhysicsTick`...).
   - Ngược lại, 5 hàm đặt trong `namespace Simulation` ở cuối `SimulationApi.h:273-277` không nằm trong `extern "C"`, nên bị MSVC băm tên (name mangling) thành `?Init@Simulation@@YA_NXZ`, `?ReceiveData@Simulation@@YA?AUJsonData@1@AEBUInput@@W4TypeInput@1@@Z`... (đã xác nhận trực tiếp trong bảng PE Export của `SpikeCrossCore.dll`).
2. **Macro xuất symbol đa nền tảng (`SIM_API` / `SPIKE_API`):**
   - Trên Windows (`_WIN32`): Khi biên dịch DLL (CMake định nghĩa `SIM_BUILD_DLL`), `SIM_API` mở rộng thành `__declspec(dllexport)` để ghi hàm vào PE Export Table. Khi file test ngoài DLL (`SimulationNativeTest.cpp`) `#include` header mà không có `SIM_BUILD_DLL`, `SIM_API` mở rộng thành `__declspec(dllimport)`.
   - Trên Android / Linux / macOS: `SIM_API` mở rộng thành `__attribute__((visibility("default")))` để xuất symbol vào bảng `.dynsym` của file ELF `.so`.
3. **Xử lý cảnh báo Clang khi trả về struct C++ qua `extern "C"`:**
   - Vì struct `data` có default member initializers (`int32_t status = 0;`...), Clang phát cảnh báo `-Wreturn-type-c-linkage` trên chữ ký `extern "C" SIM_API data Get_data(Input)` dù struct vẫn có standard layout hoàn toàn tương thích C. Dự án chủ động khóa cảnh báo này một cách có kiểm soát tại [SimulationApi.h:214-217](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.h#L214-L217) bằng `#pragma clang diagnostic ignored "-Wreturn-type-c-linkage"`.

---

### D.2. Calling Convention & Cơ chế truyền Struct lớn ở mức Thanh ghi

1. **Khai báo Calling Convention:**
   - Phía C++ không ghi từ khóa `__stdcall`, nên mặc định sử dụng **`__cdecl`** (chuẩn gọi hàm C mặc định).
   - Phía C# khớp chính xác bằng `CallingConvention = CallingConvention.Cdecl` trên mọi `[DllImport]` và `[UnmanagedFunctionPointer(CallingConvention.Cdecl)]` ([SpikeNativeBridge.cs:650-732](file:///y:/Learn/ProjectTotNghiep/presentation%20layer/TheSpike/My%20project/Assets/Scripts/Native/SpikeNativeBridge.cs#L650-L732)).
2. **Thực tế ở mức ABI phần cứng 64-bit (`x86_64` và `arm64-v8a`):**
   - Trên kiến trúc 64-bit, chỉ có một quy ước gọi hàm chuẩn của hệ điều hành cho mã C:
     - **Windows `x86_64` (Microsoft x64 Calling Convention):** Khi gọi `data Get_data(Input inputSend)`:
       - Vì `sizeof(data) == 4772 bytes` không nằm vừa trong thanh ghi 64-bit (`> 8 bytes`), **caller (C#)** tự cấp phát `4772 bytes` trên stack của mình và truyền **địa chỉ ẩn của vùng nhớ nhận kết quả vào thanh ghi tham số đầu tiên `RCX`**.
       - Tham số `Input inputSend` (`36 bytes > 8 bytes`) được caller chép ra vùng tạm trên stack và truyền **địa chỉ vào thanh ghi tham số thứ hai `RDX`**.
       - C++ ghi kết quả vào vùng nhớ trỏ bởi `RCX` và trả lại chính địa chỉ đó trong `RAX` (hoàn toàn không phát sinh cấp phát heap!).
     - **Android `arm64-v8a` (ARM64 AAPCS64):**
       - Struct trả về `data` (`4772B > 16B`) được caller cấp phát trên stack và truyền địa chỉ qua **Indirect Result Location Register `X8`**.
       - Struct tham số `Input` (`36B > 16B`) được caller sao chép lên stack và truyền con trỏ qua thanh ghi **`X0`**.

---

### D.3. Cách thư viện Native được biên dịch và đóng gói (`CMakeLists.txt`)

Trong [core-os-lib/Source/Simulation/CMakeLists.txt](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/CMakeLists.txt):
1. **Tách biệt hoàn toàn khỏi Axmol Engine:** Top-level `core-os-lib/CMakeLists.txt` (dùng cho app desktop Axmol `MyGame`) loại trừ thư mục `Source/Simulation/` (`list(FILTER ... EXCLUDE REGEX "[/\\\\]Source[/\\\\]Simulation[/\\\\]")` ở dòng `51, 56`) và định nghĩa `AXMOL_ENABLED`. Ngược lại, `Source/Simulation/CMakeLists.txt` là một CMake project độc lập (`project(SpikeCrossCore LANGUAGES CXX)`, chuẩn **C++20**), **không** định nghĩa `AXMOL_ENABLED` mà định nghĩa `SIM_BUILD_DLL`, sử dụng `SimMath::Vec2`/`Size` thuần `<cmath>`.
2. **Mô hình Single-Compilation `SpikeSimObjects`:**
   - Dòng `36-47`: Gom toàn bộ 21 file `.cpp` của ABI + Runtime + ECS Systems vào `add_library(SpikeSimObjects OBJECT ${SIM_SOURCES})` với `POSITION_INDEPENDENT_CODE ON`.
   - Dòng `50`: Tạo thư viện động `add_library(SpikeCrossCore SHARED $<TARGET_OBJECTS:SpikeSimObjects>)`.
   - Dòng `76-106` (trên Desktop): Dùng lại chính `$<TARGET_OBJECTS:SpikeSimObjects>` để build các trình chạy kiểm thử độc lập (`SimDiagRunner`, `SimSnapshotCoverageTest`, `SimulationArchTest`, `P02InputContractTest`), đảm bảo mã máy được test trùng khớp 100% với mã máy đóng gói vào DLL/SO.
3. **Tự động triển khai sang Unity (`POST_BUILD`):**
   - Với `SPIKE_DEPLOY_TO_UNITY=ON` (mặc định), bước `POST_BUILD` (dòng `119-125`) tự động copy `SpikeCrossCore.dll` vào `Assets/Plugins/x86_64/` hoặc `libSpikeCrossCore.so` vào `Assets/Plugins/Android/libs/${ANDROID_ABI}/`.

---

### D.4. Con trỏ, Buffer và Singleton (Không dùng Handle đa thực thể)

1. **KHÔNG sử dụng Opaque Handle (`SimHandle` / `void* ctx`):**
   - Thực tế hiện tại, không có bất kỳ hàm C ABI nào nhận hay trả về opaque context handle. Mọi hàm C ABI đều thao tác trên **một instance tĩnh duy nhất** `SimulationRuntime::GetInstance()` (tương ứng `ChunkConfig::DEFAULT_MATCH = 0`).
2. **Ba mẫu sử dụng con trỏ thực tế qua biên ABI:**
   - **Mẫu 1 — Caller-Allocated Fixed Struct / Scalar Out-Pointers:**
     - `Sim_GetSnapshot(SimSnapshot* outSnapshot)` (`C#`: `out SimSnapshot outSnapshot`).
     - `Sim_GetCharacterStats(uint32_t id, float* outAtk, float* outDef, float* outSpd, float* outJmp)` (`C#`: `out float ...`). C++ kiểm tra `if (outAttack) *outAttack = ...` an toàn với `nullptr`.
   - **Mẫu 2 — Caller-Owned Variable-Length UTF-8 Buffer Protocol (`CopyOut` — Không bao giờ cắt cụt):**
     - Áp dụng cho `Sim_GetSnapshotJson`, `Sim_GetSchemaJson`, `Sim_GetLastError` ([SpikeNativeApi.cpp:22-39](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SpikeNativeApi.cpp#L22-L39)):
       1. C++ tính `required = s.size() + 1` (luôn tính cả byte kết thúc `'\0'`) và ghi vào `*outRequiredBytes`.
       2. Nếu `buffer == nullptr` hoặc `capacity < required`, C++ **không ghi bất kỳ byte nào** vào `buffer` và trả về `SIM_ERR_BUFFER_TOO_SMALL` (`-2`).
       3. Phía C# (`SpikeNativeJson.Read` tại [SpikeNativeBridge.cs:2309-2328](file:///y:/Learn/ProjectTotNghiep/presentation%20layer/TheSpike/My%20project/Assets/Scripts/Native/SpikeNativeBridge.cs#L2309-L2328)) giữ sẵn mảng tĩnh `byte[] snapshotBuffer = new byte[16 * 1024]`. Nếu nhận `-2`, C# cấp phát mảng mới `Math.Max(required, buffer.Length * 2)` và gọi lại tối đa 4 lần, sau đó giải mã `Encoding.UTF8.GetString(buffer, 0, required - 1)`.
   - **Mẫu 3 — Direct Internal Static RAM Pointer (Ngoại lệ duy nhất có chủ đích):**
     - `Sim_GetAttackServeConfigPtr()` trả về `&SystemConfig::g_attackServeConfig` (`24B`). C# dùng `Marshal.PtrToStructure<NativeAttackServeConfig>(ptr)` để đọc và `Marshal.StructureToPtr(config, ptr, fDeleteOld: false)` để ghi trực tiếp vào RAM C++.

---

### D.5. Cách C# gọi hàm Native thông qua P/Invoke & Shadow-Copy Hot-Reload

[SpikeNativeBridge.cs](file:///y:/Learn/ProjectTotNghiep/presentation%20layer/TheSpike/My%20project/Assets/Scripts/Native/SpikeNativeBridge.cs) triển khai cơ chế **Dual-Path P/Invoke Dispatch**:

1. **Chế độ 1 — Windows Unity Editor (`#if UNITY_EDITOR_WIN` — Dynamic Shadow-Copy Hot-Reload):**
   - Nếu Unity Editor gọi trực tiếp `[DllImport("SpikeCrossCore")]`, Windows OS Loader sẽ khóa cứng (file-lock) `Assets/Plugins/x86_64/SpikeCrossCore.dll` cho đến khi tắt hẳn `Unity.exe`, không thể build đè C++ khi đang mở Editor.
   - Để giải quyết triệt để, trong `UNITY_EDITOR_WIN`, `SpikeNativeBridge.EnsureNativeLibraryLoaded` (`dòng 889-1063`) **không gọi `PInvoke_*` tĩnh** mà:
     1. Đọc `LastWriteTimeUtc` và `Length` của `Assets/Plugins/x86_64/SpikeCrossCore.dll` (kiểm tra lúc khởi tạo và định kỳ mỗi `60` ticks trong `Get_data` / `Sim_CheckAndResetMatch`).
     2. Copy file DLL gốc sang thư mục tạm `Temp/SpikeNativeHotReload/SpikeCrossCore_hot_<ticks>_<seq>.dll`.
     3. Gọi Win32 `LoadLibrary` lên bản shadow-copy, rồi dùng `GetProcAddress` + `Marshal.GetDelegateForFunctionPointer` ánh xạ toàn bộ **38 hàm `extern "C"`** vào các trường delegate tĩnh `fn_Sim_*` / `fn_Get_data` (9 hàm cốt lõi đặt `required: true`, 29 hàm mở rộng đặt `required: false` để chịu lỗi tương thích ngược với DLL cũ).
     4. Khi phát hiện DLL gốc trên đĩa vừa được cập nhật, nó tự động gọi `fn_Sim_Shutdown()` $\rightarrow$ `FreeLibrary(oldHandle)` $\rightarrow$ nạp bản shadow-copy mới $\rightarrow$ tự gọi lại `fn_Sim_Initialize(lastConfigJsonPath)` và **phát lại (replay)** toàn bộ trạng thái cấu hình từ `RamStatsMirror`, `SpikeAssist`, `SlowMotion`, `TutorialMode`, `AttackServeConfig`, đồng thời bật cờ `hotReloadedSinceLastCommit = true` để `SimulationDataTable` cho phép `tick` khởi động lại từ `0` mà không báo lỗi stale tick!
2. **Chế độ 2 — Standalone Windows Build, Android APK (`IL2CPP`) và `.NET 9 UnityDecoderHarness` (`#else`):**
   - Toàn bộ các delegate `fn_*` bằng `null`; mọi lời gọi đi thẳng qua hàm `private static extern ... PInvoke_*` gắn `[DllImport("SpikeCrossCore", EntryPoint = "...", CallingConvention = CallingConvention.Cdecl)]` với chi phí marshaling tối thiểu của IL2CPP / CoreCLR.

---

### D.6. Cơ chế xử lý lỗi & Cơ chế cấp phát/giải phóng bộ nhớ

1. **5 Lớp bảo vệ lỗi xuyên biên ABI (Không dùng C++ Exceptions qua biên C ABI):**
   - **Lớp 1 (Compile-time C++):** 12 lệnh `static_assert(sizeof(...) / offsetof(...))` trong `SimulationApi.h:191-202` + structured-binding field-count check trong `SimSchema.h`. Sai lệch 1 byte sẽ chặn đứng quá trình biên dịch C++.
   - **Lớp 2 (Startup Runtime C#):** `NativeAbiLayout.Validate()` (`SpikeNativeBridge.cs:483-508`) dùng `Marshal.SizeOf` và `Marshal.OffsetOf` đối chiếu `4772B / 36B / 156B` và các offset `640 / 668 / 676` ngay trước khi gọi `Sim_Initialize`. Nếu lệch, `SpikeSimulationManager.Fail()` dừng mô phỏng ngay lập tức.
   - **Lớp 3 (Mã lỗi nguyên âm & `Sim_GetLastError`):** Không có bất kỳ C++ exception nào được ném qua biên `extern "C"`. Các hàm trả về `bool` (`false`), `0`/`1`, hoặc mã trạng thái âm (`SIM_OK = 0`, `SIM_ERR_NOT_INITIALIZED = -1`, `SIM_ERR_BUFFER_TOO_SMALL = -2`, `SIM_ERR_INVALID_ARGUMENT = -3`, `SIM_ERR_IO = -4`, `SIM_ERR_INVALID_STATE = -5`) kèm ghi chuỗi mô tả vào `LastError()`.
   - **Lớp 4 (Graceful Export Fallback phía C#):** Các hàm mở rộng về sau (`Sim_GetPhysicsTick`, `Sim_GetLastSpikeContactHeight`, `Sim_SetTutorialMode`...) đều bọc `try/catch (EntryPointNotFoundException)` và `(DllNotFoundException)` cùng cờ nhớ `nativePhysicsTickExportMissing` để không lặp lại ngoại lệ tốn kém mỗi frame nếu chạy với binary cũ.
   - **Lớp 5 (Kiểm định Snapshot hậu P/Invoke):** `SimulationDataTable.ValidateSnapshot(NativeSimData)` (`SimulationDataTable.cs:377-422`) kiểm tra `status == 0`, `entityCount == 4`, đủ tập ID `{0, 3, 7, 6}`, khớp chuỗi `roleName`, cờ `HasPosition`/`HasSize`, không có tọa độ `NaN`/`Infinity`, và kiểm tra tính đơn điệu của `tick` (`snapshot.tick > CurrentTick` trừ khi vừa reset/hot-reload). Nếu `30` snapshot liên tiếp bị từ chối (`maxConsecutiveRejects = 30`), `SpikeSimulationManager` chuyển sang `RunState.Failed` và hiển thị lỗi lên màn hình thay vì bịa trạng thái giả.
2. **Cấp phát & Giải phóng bộ nhớ (Zero Cross-Heap Ownership Transfer):**
   - C++ dùng RAII nội bộ (`std::unique_ptr` cho 11 systems, `std::vector` bên trong `ComponentPool<T>`, `std::string` cache cho JSON). Tất cả do CRT/libc++ của thư viện native cấp phát và được giải phóng hoàn toàn bên trong `Sim_Shutdown()` (hoặc destructor `~SimulationRuntime()` khi unload module).
   - C# tự cấp phát struct trên stack và mảng `byte[]` trên Managed Heap. **Không có bất kỳ vùng nhớ nào được `malloc`/`new` ở C++ rồi bắt C# `free`, cũng không có vùng nhớ nào cấp phát ở C# rồi giao cho C++ giữ qua các tick.**

---

### D.7. Khác biệt khi tích hợp Windows (`x86_64`) và Android (`arm64-v8a`)

| Tiêu chí | Windows (`x86_64` Editor & Standalone) | Android (`arm64-v8a` APK / IL2CPP) |
|---|---|---|
| **Tên & Định dạng Binary** | `SpikeCrossCore.dll` (PE32+ 64-bit DLL) tại `Assets/Plugins/x86_64/` | `libSpikeCrossCore.so` (ELF 64-bit LSB shared object, `~6.62 MB`) tại `Assets/Plugins/Android/libs/arm64-v8a/` |
| **Tên truyền vào `[DllImport]`** | `"SpikeCrossCore"` (Windows tự nối `.dll`) | `"SpikeCrossCore"` (Android/POSIX linker tự thêm tiền tố `lib` và hậu tố `.so` $\rightarrow$ `libSpikeCrossCore.so`) |
| **Liên kết C++ Standard Library** | MSVC C++ Runtime (`MSVCP140.dll` / `VCRUNTIME140.dll`) | Liên kết tĩnh `c++_static` + `c++abi` + thư viện hệ thống `log` (`CMakeLists.txt:59`) để tránh xung đột phiên bản `libc++_shared.so` trên thiết bị Android |
| **Nạp thư viện & Hot-Reload** | Editor dùng Win32 `LoadLibrary`/`GetProcAddress` trên bản shadow-copy; Standalone dùng P/Invoke tĩnh | Luôn dùng P/Invoke tĩnh được IL2CPP biên dịch AOT thành lời gọi C trực tiếp (`dlopen`/`dlsym` nội bộ của IL2CPP) |
| **Đọc file `StreamingAssets` (`button_mapping.json`, `meta_config.json`)** | `Application.streamingAssetsPath` là đường dẫn file thực trên NTFS; `Awake()` đọc đồng bộ bằng `File.ReadAllText` và truyền thẳng đường dẫn cho `Sim_Initialize(path)` (`SpikeSimulationManager.cs:502-514`). | `StreamingAssets` nằm nén bên trong file `.apk` (`jar:file://...`), C++ `std::ifstream` **không thể mở trực tiếp**! Do đó `Start()` dùng coroutine `UnityWebRequest.Get` đọc `button_mapping.json` và `meta_config.json` từ APK, ghi ra thư mục thực `Application.persistentDataPath`, truyền đường dẫn đó cho `Sim_Initialize` và gọi `Sim_SetMultiplierReality(parsedMultiplier)` (`ButtonMappingConfig.cs:118-141`, `SpikeSimulationManager.cs:530-569`). |
| **Đầu ra `SIM_LOG`** | `std::printf("[SIM] ...")` (`SimLog.h:31`) | `__android_log_print(ANDROID_LOG_INFO, "SpikeCrossCore", ...)` xuất ra Android `logcat` (`SimLog.h:28-29`) |

---

## E. Luồng thực thi hoàn chỉnh (End-to-End Execution Trace)

### E.1. Sơ đồ Sequence cho một Tick Gameplay (`60 Hz FixedUpdate`)

```mermaid
sequenceDiagram
    autonumber
    participant UI as Unity Input<br/>(SpikeInputAdapter)
    participant Mgr as SpikeSimulationManager<br/>[Order: -100]
    participant Brg as SpikeNativeBridge<br/>(P/Invoke Cdecl)
    participant ABI as SimulationApi.cpp<br/>extern "C" Get_data
    participant RT as SimulationRuntime<br/>Update(1/60s)
    participant ECS as 11 ECS Systems &<br/>ComponentStorage
    participant DT as SimulationDataTable<br/>(Double Buffer)
    participant Pres as Unity Presenters<br/>[-50..32000]

    Note over Mgr,Pres: Unity FixedUpdate (Time.fixedDeltaTime = 1/60s)
    Mgr->>UI: BuildInput()
    UI-->>Mgr: NativeSimInput (36B: buttonCount + btn0..btn7)
    opt MetaMatch active & not settling
        Mgr->>Brg: Sim_CheckAndResetMatch()
        Brg->>RT: Check score >= 15 -> Reset() if needed
        RT-->>Mgr: 0 (continue) or 1 (reset)
    end
    Mgr->>Brg: Get_data(input 36B)
    Brg->>ABI: Get_data(Input inputSend) [by value]
    ABI->>ABI: InputMapping::MapButtonToAction(btnId) -> buttonMask, moveAxisX
    ABI->>RT: SetInput(PLAYER=0, buttonMask, moveAxisX)
    ABI->>RT: Update(SystemConfig::TIME_PER_FRAME = 1/60s)
    RT->>ECS: Step 0 VictoryCheck & Step 0b SlowMo Gate (1/10 speed)
    RT->>ECS: Steps 1..9: Clear Intents -> FramePrep -> PlayerInput -> AIInput<br/>-> ActionState -> JumpStart -> WorldImpact -> TrajectoryFromIntent<br/>-> TrajectoryByCollision -> VelocityIntent -> Apply* -> GameRuleEval
    RT->>RT: _frameNumber++, _physicsFrameNumber++, _stateVersion++
    ABI->>ECS: Read ComponentStorage & IntentStorage ({0, 3, 7, 6})
    ABI->>ABI: Compute SimAnimId, Cooldowns, Stamina (20B Union) + snprintf JSON
    ABI-->>Brg: return data (4772B) [by value via stack buffer]
    Brg-->>Mgr: NativeSimData snap (4772B)
    Mgr->>DT: UpdateFromNativeSnapshot(snap)
    DT->>DT: ValidateSnapshot(snap) + Decode 4x SimulationEntityRecord into backEntities
    DT->>Brg: GetPhysicsTick(snap.tick) -> Sim_GetPhysicsTick()
    Brg-->>DT: ulong _physicsFrameNumber
    DT->>DT: Atomic swap (frontEntities <-> backEntities)
    DT->>Pres: Invoke OnSnapshotCommitted(CurrentTick)
    Pres->>DT: Read Entity/Match records (Read-Only)
    Pres->>Pres: Update Animator [-50], flipX [0], Transform [+100],<br/>Shadow [+110], Cinemachine [+200], VFX/SFX & Telemetry [32000]
```

---

### E.2. Truy vết chi tiết 8 giai đoạn thực thi (Kèm Tên hàm, File, Dòng mã và Dữ liệu)

#### Bước 1 — Khởi tạo Simulation
1. **Kiểm tra cấu hình FPS & đọc `button_mapping.json`:**
   - `SpikeSimulationManager.Awake()` ([SpikeSimulationManager.cs:463-515](file:///y:/Learn/ProjectTotNghiep/presentation%20layer/TheSpike/My%20project/Assets/Scripts/Simulation/SpikeSimulationManager.cs#L463-L515)) khóa `Time.fixedDeltaTime = 1f / 60f`, kiểm tra `StreamingAssets/button_mapping.json` (trên Desktop nạp ngay trong `Awake()`; trên Android nạp bất đồng bộ qua `ButtonMappingConfig.Load` và `UnityWebRequest` trong `Start()` tại dòng `517-570`).
2. **Xác thực ABI Layout phía C#:**
   - `SpikeSimulationManager.CompleteNativeInitialization` (`dòng 586-593`) gọi `NativeAbiLayout.Validate()` ([SpikeNativeBridge.cs:493-507](file:///y:/Learn/ProjectTotNghiep/presentation%20layer/TheSpike/My%20project/Assets/Scripts/Native/SpikeNativeBridge.cs#L493-L507)) kiểm tra `sizeof(NativeSimData)==4772`, `sizeof(NativeSimInput)==36`, `sizeof(NativeSimEntity)==156`, và các offset `640`, `668`, `676`.
3. **Gọi `Sim_Initialize` xuống C++:**
   - C# gọi `SpikeNativeBridge.Sim_Initialize(mapping.NativePath)` (`SpikeSimulationManager.cs:607` $\rightarrow$ `SpikeNativeBridge.cs:1069-1097`), truyền chuỗi ANSI đường dẫn file JSON thực trên đĩa.
   - C++ `Sim_Initialize` ([SpikeNativeApi.cpp:44-47](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SpikeNativeApi.cpp#L44-L47)) gọi `SimulationRuntime::Initialize(configJsonPath)` ([SimulationRuntime.cpp:104-209](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationRuntime.cpp#L104-L209)):
     - Nạp `InputMapping::LoadFromFile(configJsonPath)` (`dòng 115`) và đọc `multiplierReality` từ `meta_config.json` cùng thư mục (`dòng 121-140`).
     - Khởi tạo các ECS pools qua `_storage.InitComponent()` (`dòng 174`), xóa `_intentStorage.clear()` (`dòng 176`), cấp phát `11` ECS systems bằng `std::make_unique` (`dòng 181-193`), đặt `_frameNumber = 0`, `_physicsFrameNumber = 0`, `_initialized = true`.
4. **Đồng bộ chỉ số nhân vật, con trỏ RAM & Tick nền đầu tiên:**
   - `SpikeSimulationManager` gọi `SpikeNativeJson.ProbeApiV2` (`dòng 613`), `ApplyMatchStatsToNative()` (`dòng 632` $\rightarrow$ `Sim_SetCharacterStats` cho entities `0..5`), `InitializeAndSyncAttackServeConfigWithCppRam()` (`dòng 634` $\rightarrow$ `Sim_GetAttackServeConfigPtr()`), rồi chạy `StepOnce()` đầu tiên (`dòng 638`) để có ngay snapshot `tick = 1` trong `SimulationDataTable`.

#### Bước 2 — Unity thu thập và gửi thao tác người chơi xuống C++
1. Trong `Update()`, `SpikeInputAdapter.Update()` ([SpikeInputAdapter.cs:1202-1273](file:///y:/Learn/ProjectTotNghiep/presentation%20layer/TheSpike/My%20project/Assets/Scripts/Simulation/SpikeInputAdapter.cs#L1202-L1273)) và các callback UI Touch (`HandleUiInput`, `BeginDedicatedSpike`, `EndDedicatedSpike`) chốt (latch) các cú chạm ngắn dưới `16.67ms` vào mảng `uiPulse[]`, `uiHeld[]`, `keyLatch[]`, `uiSlidePulse`, `keySlideLatch`.
2. Đến nhịp `FixedUpdate()` (`60 Hz`), `SpikeSimulationManager.FixedUpdate()` ([SpikeSimulationManager.cs:1278-1286](file:///y:/Learn/ProjectTotNghiep/presentation%20layer/TheSpike/My%20project/Assets/Scripts/Simulation/SpikeSimulationManager.cs#L1278-L1286)) gọi `StepOnce()` (`dòng 1291`).
3. `StepOnce()` gọi `SpikeInputAdapter.BuildInput()` (`SpikeSimulationManager.cs:1314` $\rightarrow$ [SpikeInputAdapter.cs:1362-1676](file:///y:/Learn/ProjectTotNghiep/presentation%20layer/TheSpike/My%20project/Assets/Scripts/Simulation/SpikeInputAdapter.cs#L1362-L1676)):
   - Gộp các nguồn input + bộ đệm đầu vào (`AirborneSpikeBuffer = 6 ticks`, `AirborneServeBuffer = 32 ticks`, `SlideBuffer = 10 ticks`), nâng cấp nút `Jump` (`5`) thành `JumpSpike` (`9`) nếu đang ở trên không, chèn `NativeSlideButtonId` (`10`) nếu bấm trượt, và đóng gói vào struct blittable `NativeSimInput` (`36B`: `buttonCount` + `btn0..btn7`).
4. `StepOnce()` gọi `SpikeNativeBridge.Get_data(input)` (`SpikeSimulationManager.cs:1345` $\rightarrow$ [SpikeNativeBridge.cs:1183-1192](file:///y:/Learn/ProjectTotNghiep/presentation%20layer/TheSpike/My%20project/Assets/Scripts/Native/SpikeNativeBridge.cs#L1183-L1192)), truyền `NativeSimInput` (`36B`) theo giá trị qua biên P/Invoke xuống `extern "C" data Get_data(Input inputSend)`.

#### Bước 3 — C++ tiếp nhận Input và bắt đầu một Tick Simulation
1. Trong `Get_data(Input inputSend)` ([SimulationApi.cpp:208-253](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.cpp#L208-L253)):
   - Nếu `inputSend.IsEmpty()` (`buttonCount == 0`): gọi `rt.SetInput(GameConfig::PLAYER, 0, 0.0f)` (`dòng 221`) để xóa mặt nạ giữ nút và tạo cạnh nhả nút (`releasedButtons`, ví dụ khi người chơi nhả giữ `Bump` để tung bóng `LaunchAttackServe`).
   - Nếu có nút bấm (`dòng 224-250`): duyệt `i = 0 .. buttonCount - 1`, gọi `InputMapping::GetInstance().MapButtonToAction(btnId, act)` và `ActionToButtonMask(act)` để dựng `uint32_t buttonMask` (`SimButton`) cùng `float moveAxisX` (`-1.0f`, `0.0f`, `+1.0f`), rồi gọi `rt.SetInput(GameConfig::PLAYER, buttonMask, moveAxisX)`.
2. `SimulationRuntime::SetInput` ([SimulationRuntime.cpp:236-249](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationRuntime.cpp#L236-L249)) tính toán mặt nạ cạnh lên/xuống tất định:
   - `holdingButtons = buttonMask`
   - `pressedButtons = buttonMask & (~_prevButtonMask)`
   - `releasedButtons = (~buttonMask) & _prevButtonMask`
   - `_prevButtonMask = buttonMask`
3. `Get_data` gọi `rt.Update(SystemConfig::TIME_PER_FRAME)` (`SimulationApi.cpp:253`). Bên trong `SimulationRuntime::Update(float dt)` ([SimulationRuntime.cpp:320-379](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationRuntime.cpp#L320-L379)):
   - Bỏ qua `dt` bên ngoài (`(void)dt;`), khóa cứng `constexpr float timePerFrame = SystemConfig::TIME_PER_FRAME;` (`1.0f / 60.0f`).
   - **Step 0 (`VictoryCheck`, dòng `335-357`):** Nếu một đội đạt `SCORE_TO_WIN` (`15`), đặt `finished = true`, `matchWinner` và return sớm (không tăng `_frameNumber` lẫn `_physicsFrameNumber`).
   - **Step 0b (`Slow-Motion Gate`, dòng `363-378`):** Nếu `_slowMoFramesRemaining > 0`, giảm bộ đếm đi 1; trên `9/10` số frame (`(remaining % 10) != 0` với `SLOW_MO_SPEED_DIVISOR = 10`), chốt giữ các cạnh nút vừa bấm vào `_latchedPressedButtons` / `_latchedReleasedButtons`, tăng `_frameNumber++` (nhưng **không** tăng `_physicsFrameNumber`) và return sớm, đóng băng đồng bộ toàn thế giới.

#### Bước 4 — ECS Core cập nhật trạng thái Gameplay
Khi không bị đóng băng ở Step 0 / 0b, `SimulationRuntime::Update` ([SimulationRuntime.cpp:405-488](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationRuntime.cpp#L405-L488)) gộp các cạnh nút đã latch và thực thi tuần tự pipeline ECS tất định:
1. `IntentStorage.clear()` (`dòng 418`): Xóa sạch các pool ý định tạm thời của tick trước.
2. `FramePreparationSystem::update()` (`dòng 422`): Sắp xếp đội hình đầu pha hậu-ghi-điểm; dính bóng vào tay người giao bóng và khởi tạo parabol Attack Serve gốc khi `stateFrame == 0`.
3. `PlayerInputSystem::update(timePerFrame, _currentInput)` (`dòng 425`): Biến `SimInputFrame` của `PLAYER (0)` thành `CharacterIntent { moveX, finalIntent }` (kiểm tra cổng cooldown `remainTime <= 0`, cổng nhảy `>= 80%` cho `Spike*`/`Serve` trên không, ưu tiên `Slide` dưới đất và cơ chế 2 pha giữ/nhả `Bump` cho `PrepareAttackServe`/`LaunchAttackServe`).
4. `AIInputSystem::update()` (`dòng 429`): Sinh `CharacterIntent` cho `OPPONENT_1 (3)` (khi không bị tắt bởi Tutorial).
5. `UpdateCharacterActionStateSystem::update(timePerFrame * 1000.0f)` (`dòng 434`): Trừ thời gian hồi chiêu `remainTime -= 16.6667f ms`; đưa `status -> ActionState::None` khi về `0`.
6. `JumpStartSystem::update(timePerFrame)` (`dòng 437`) & `WorldImpactIntentSystem::update()` (`dòng 438`): Khởi tạo nhảy theo chỉ số `jump` và tiêu thụ ý định hỗ trợ nhảy đón điểm ngọt (`SpikeAssist`).
7. `GetPositionData(&_storage)` (`dòng 442`) $\rightarrow$ `UpdateTrajectoryFromIntent::update` (`dòng 444`) $\rightarrow$ `UpdateTrajectoryByCollision::update` (`dòng 446`): Kiểm tra tầm đánh bóng, cập nhật phương trình parabol $y = a(x+b)^2 + c$, tính `landingX`, kích hoạt cooldown động, trừ thể lực (`Stamina`), bật cờ vi phân `buffSpeed`, kích hoạt Slow-Motion khi `JumpSpike` trúng bóng, và xử lý phản xạ va chạm lưới (`AABBHelper::GetCollisionFace`).
8. `VelocityIntentSystem::update` (`dòng 449`): Sinh vận tốc rơi cho nhân vật đang ở trên không (`y > 265`).
9. **Pha Commit Vị trí (`ApplyIntentToComponent.h`, dòng `452-459`):** `ApplyJumpFrames` $\rightarrow$ `ApplyHorizontalMovement` (nhân hệ số `buffSpeed` khi `finalIntent == FinalIntent::Bump`, áp dụng luật nhảy phát bóng qua vạch `9m`) $\rightarrow$ `ApplyVerticalVelocity` $\rightarrow$ `UpdateCharacterAirborneState` $\rightarrow$ `ApplyBallTrajectory` (nơi duy nhất ghi `ballPositionPool`, thực hiện Swept Net Clamp và nảy sàn 2 giai đoạn).
10. `GameRuleEvaluationSystem::update()` (`dòng 462`): Xét chạm đất / quá 3 chạm để cộng điểm, đổi quyền giao bóng, tắt Slow-Motion và chuyển `stateFrame` sang cửa sổ nảy bóng sau điểm.
11. **Tăng bộ đếm thời gian (`dòng 479-481`):** `_frameNumber++`, `_physicsFrameNumber++`, `++_stateVersion`.

#### Bước 5 — C++ đóng gói Snapshot `4772 Bytes`
Ngay sau khi `rt.Update(...)` trở về, `Get_data` ([SimulationApi.cpp:256-453](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.cpp#L256-L453)) dựng struct `data result{}`:
1. Ghi header: `result.status = SIM_OK (0)`, `result.tick = rt.GetTick()`, `result.entityCount = 4` (`dòng 257-259`).
2. Gọi `PopulateCharacterEntitySnapshot` cho `result.entities[0]` (`PLAYER = 0`, `dòng 265`) và `result.entities[1]` (`OPPONENT_1 = 3`, `dòng 268`): sao chép vị trí, kích thước, `isGrounded`, `airborneState`, `facingDirection`, `actionState`, `characterIntent`, `velocityIntent`, và **tính toán trực tiếp `SimCharacterPresentationData` (`animId`, `cooldownAction`, `cooldownRemainMs`, `cooldownDurationMs`, `staminaPercent`) ghi vào union `20B` tại offset `+124..+143`** (`dòng 110-202`).
3. Đóng gói `result.entities[2]` (`BALL = 7`, `dòng 270-370`): ghi tọa độ, `BallSize` (`28.8x28.8`), hệ số `ballTrajectory` vào union `+124..+143`, `ballGameplayState` vào `+144..+155`, nhồi `lastBallAct` vào `e.actionState.status` (`+100`), `zoomInCam` vào `e.characterIntent.finalIntent` (`+112`), và vận tốc suy diễn `(vx, vy)` vào `e.velocityIntent` (`+116..+123`).
4. Đóng gói `result.entities[3]` (`NET = 6`, `dòng 372-389`) từ hằng `MatchObjectConfig::NETPOSITION (1366, 265)` và `NETSIZE (8, 224)`.
5. Đóng gói `result.matchState` (`+640..+667`, `dòng 392-402`) và `result.rallyState` (`+668..+675`, gồm `slowMoFramesRemaining` tại `+673` và `spikeContactHeight` tại `+674`, `dòng 404-414`).
6. Ghi chuỗi JSON tóm tắt vào `result.formattedJson` (`+676..+4771`) bằng `std::snprintf` (`dòng 417-451`) và `return result;` (`4772B`).

#### Bước 6 — Unity nhận, kiểm định và Commit Snapshot vào Double-Buffer
1. `SpikeSimulationManager.StepOnce()` nhận `NativeSimData snap` (`SpikeSimulationManager.cs:1345`), ghi vết input `RecordUpperLayerInputTrace(snap.tick)` (`dòng 1354`) và gọi `dataTable.UpdateFromNativeSnapshot(snap)` (`dòng 1360`).
2. `SimulationDataTable.UpdateFromNativeSnapshot` ([SimulationDataTable.cs:429-533](file:///y:/Learn/ProjectTotNghiep/presentation%20layer/TheSpike/My%20project/Assets/Table/SimulationDataTable.cs#L429-L533)):
   - Kiểm tra cờ hot-reload `SpikeNativeBridge.ConsumeHotReloadedFlag()` (`dòng 431`).
   - Gọi `ValidateSnapshot(snapshot)` (`dòng 436`) và kiểm tra `snapshot.tick > CurrentTick` (`dòng 437`). Nếu vi phạm, tăng `RejectedCount` và thoát ngay mà không đụng tới dữ liệu hiển thị.
   - Chuyển đổi 4 `NativeSimEntity` sang `SimulationEntityRecord` (giải mã luôn union `20B` qua `ent.GetCharacterPresentation()`) và lưu vào buffer phụ `backEntities[ent.entityId]` theo khóa ID `{0, 3, 7, 6}` (`dòng 454-460`).
   - Đọc `ulong resolvedPhysicsTick = SpikeNativeBridge.GetPhysicsTick(snapshot.tick)` (`dòng 500` $\rightarrow$ gọi C ABI `Sim_GetPhysicsTick()`).
   - Bên trong `lock (lockObj)` (`dòng 504-520`): **Hoán đổi tham chiếu `O(1)` `frontEntities <-> backEntities`**, cập nhật `CurrentTick`, `CurrentPhysicsTick`, `MatchRecord`, `SlowMoFramesRemaining`, `SpikeContactHeight`, và phát sự kiện `OnSnapshotCommitted?.Invoke(CurrentTick)` (`dòng 531`).
3. `StepOnce()` tiếp tục gọi `dataTable.SyncToCharacterStateTable(stateTable)` (`SpikeSimulationManager.cs:1364`).

#### Bước 7 — Unity cập nhật tầng Presentation & Telemetry (100% Read-Only Consumer)
Các micro-consumers phản ứng theo sự kiện `OnSnapshotCommitted` và thứ tự `[DefaultExecutionOrder]` tất định:
- **`[-50]` `CharacterAnimationBinder`:** Chỉ đọc `GetEntityAnim(id)`, `TryGetEntityCooldown(id)` và `SlowMoFramesRemaining` từ `SimulationDataTable` để điều khiển `Animator` (tuân thủ luật *Upper-Layer `anim`-Blindness*: không tự suy diễn animation từ `posY` hay `isGrounded`).
- **`[0]` `CharacterDirectionConsumer` & `NetView`:** Cập nhật `SpriteRenderer.flipX` theo `facingDirection` và dựng hình lưới từ `ENTITY_NET (6)`.
- **`[+100]` `SimulationEntityReader` ([SimulationEntityReader.cs:324-449](file:///y:/Learn/ProjectTotNghiep/presentation%20layer/TheSpike/My%20project/Assets/Scripts/Simulation/SimulationEntityReader.cs#L324-L449)):** Consumer **duy nhất** ghi `Transform.position` và `Transform.localScale`, quy đổi tọa độ C++ sang Unity World bằng công thức:
  `xUnity = ((posX - 1370.0f) / 80.0f) + courtOffset.x`, `yUnity = ((posY - 265.0f) / 80.0f) + courtOffset.y`, đồng thời canh tâm pixel đục của sprite nhân vật khớp 100% vào hộp AABB C++ cả trong `FixedUpdate` lẫn `LateUpdate`.
- **`[+110]` `BallShadowView` & `[+200]` `CameraFollow`:** Chiếu bóng đổ mặt sân và điều khiển Cinemachine Dual-VCam theo `SlowMoFramesRemaining` cùng `Ball.shouldZoomInCamera` (`0.80x` vs `1.00x`).
- **`[32000]` `BallFeedbackPresenter` & `FirebaseMatchLogReporter`:** Cập nhật vệt đuôi bóng, 48 chấm dự đoán Attack Serve, sóng xung kích mặt sân, âm thanh 8 kênh, và ghi nhận frame có sự kiện theo `CurrentPhysicsTick` để gửi batch JSON lên Firebase Firestore & `pve-log-server` (MongoDB).

#### Bước 8 — Kết thúc Simulation và giải phóng tài nguyên
1. Khi thoát khỏi màn chơi hoặc dừng Play Mode, Unity gọi `SpikeSimulationManager.OnDestroy()` ([SpikeSimulationManager.cs:1890-1906](file:///y:/Learn/ProjectTotNghiep/presentation%20layer/TheSpike/My%20project/Assets/Scripts/Simulation/SpikeSimulationManager.cs#L1890-L1906)):
   - Tắt chế độ Tutorial: `StopInteractiveTutorial(false)` và `SpikeNativeBridge.SetTutorialMode(false, false, false)` (`dòng 1895-1896`).
   - Đặt `state = RunState.Stopped` và gọi `SpikeNativeBridge.Sim_Shutdown()` (`dòng 1901`).
   - Gọi `dataTable.ResetTable()` xóa sạch cả `frontEntities` và `backEntities` (`dòng 1904`).
2. Phía C++, `Sim_Shutdown()` ([SpikeNativeApi.cpp:107-110](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SpikeNativeApi.cpp#L107-L110)) gọi `SimulationRuntime::Shutdown()` ([SimulationRuntime.cpp:586-613](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationRuntime.cpp#L586-L613)):
   - Đặt `_initialized = false`, trả `MultiplierReality` về `1.0f`.
   - Gọi `.reset()` hủy toàn bộ `11` đối tượng ECS System trên heap.
   - Gọi `_storage.ClearTutorialMode()`, `_storage.Reset()`, `_storage.ClearCharacterStats()`, `_intentStorage.clear()`, và đóng file chẩn đoán `_diag.Close()`.
3. Nếu toàn bộ ứng dụng đóng lại (hoặc Windows Editor thực hiện `FreeLibrary` trên bản shadow-copy DLL), destructor tĩnh `SimulationRuntime::~SimulationRuntime()` (`SimulationRuntime.cpp:10-13`) cũng gọi `Shutdown()` một cách an toàn (idempotent).

---

## F. Các vấn đề kỹ thuật cốt lõi khi bảo vệ đồ án

### F.1. Sự tương thích kiểu dữ liệu giữa C++ và C#
- Dự án **tuyệt đối không dùng kiểu có độ rộng mơ hồ theo nền tảng** như C++ `long` (`4B` trên Windows x64 LLP64 nhưng `8B` trên Android arm64 LP64!), `wchar_t` (`2B` trên Windows, `4B` trên Linux/Android) hay `bool` bên trong struct ABI (`sizeof(bool)` không được chuẩn C ABI khóa cứng ở mọi biến thể).
- Thay vào đó, mọi trường trong struct ABI đều dùng kiểu nguyên có độ rộng bit cố định từ `<cstdint>` ánh xạ 1-1 sang C#:
  - `int32_t` $\leftrightarrow$ `int` (`4B`)
  - `uint32_t` $\leftrightarrow$ `uint` (`4B`)
  - `int16_t` $\leftrightarrow$ `short` (`2B`)
  - `uint16_t` $\leftrightarrow$ `ushort` (`2B`)
  - `uint8_t` $\leftrightarrow$ `byte` (`1B`)
  - `uint64_t` $\leftrightarrow$ `ulong` (`8B`)
  - `float` (IEEE-754 binary32) $\leftrightarrow$ `float` (`4B`)
  - Các cờ logic trong struct (`isGrounded`, `hasPosition`, `finished`) đều dùng `int16_t` hoặc `int32_t` thay vì `bool`. Riêng giá trị trả về của hàm `bool Sim_Initialize(...)` được phía C# gắn tường minh `[return: MarshalAs(UnmanagedType.I1)]` (`SpikeNativeBridge.cs:651, 1066`) để đọc đúng 1 byte ở thanh ghi `AL`/`W0`.

### F.2. Sự tương thích Memory Layout & Vai trò sống còn của `#pragma pack(4)`
- Cả Windows `x86_64` và Android `arm64-v8a` đều là kiến trúc **Little-Endian**.
- Nếu không có `#pragma pack(push, 4)` và `Pack = 4`, trường `uint64_t tick` đặt ngay sau `int32_t status` (`4B`) trong `struct data` sẽ đòi hỏi alignment tự nhiên `8 bytes`, buộc trình biên dịch chèn `4 bytes` đệm ẩn ở `+4..+7` và chèn thêm `4 bytes` tail padding ở cuối struct, làm `sizeof(data)` phình từ `4772` lên `4780` hoặc `4784 bytes`.
- Với `pack(4)`, mọi trường $\ge 4$ bytes đều căn lề ở bội số của `4`, còn các trường nhỏ hơn (`int16_t isGrounded` + `int16_t airborneState` = `4B`; `uint8_t touchCount` + `uint8_t slowMoFramesRemaining` + `uint16_t spikeContactHeight` = `4B`) được sắp xếp theo nhóm tổng chẵn `4 bytes` nên **toàn bộ 3 struct chính (`36B`, `156B`, `4772B`) có `0 bytes` padding ẩn trên mọi kiến trúc CPU**.

### F.3. Rủi ro khi thay đổi Struct hoặc Chữ ký hàm & Cách dự án hóa giải
- **Rủi ro thực tế nếu sửa struct tùy tiện:**
  1. Thêm/xóa trường làm lệch kích thước struct trả về theo giá trị (`Get_data`): Caller C# cấp phát buffer `4772B` trên stack nhưng C++ lại ghi `4780B` $\rightarrow$ **ghi đè Stack Frame (Stack Buffer Overflow / Memory Corruption)** gây crash tức thì (`SIGSEGV` / `AccessViolationException`, điển hình là cảnh báo được ghi ngay trong comment `SpikeNativeBridge.cs:419-420` khi thiếu `leftServingEntity`/`rightServingEntity`).
  2. Đổi chữ ký hàm hoặc thiếu hàm khi DLL chưa cập nhật kịp $\rightarrow$ `EntryPointNotFoundException` hoặc đọc sai thanh ghi tham số.
- **Chiến lược mở rộng Zero-ABI-Breakage đã áp dụng thực tế trong dự án:**
  - Tái sử dụng vùng nhớ `20B` của `ballTrajectory` trên nhân vật bằng `union` với `SimCharacterPresentationData` (`+124..+143`), và dùng tiếp trường `reserved` (`+140`) thành `union { int32_t staminaPercent; int32_t reserved; }` mà không làm đổi kích thước `156B` của `SimEntityData`.
  - Tận dụng các trường `1B`/`2B` trong `8B` của `SimRallyStateData` (`+673 slowMoFramesRemaining`, `+674 spikeContactHeight`) và các slot không dùng trên `BALL` (`+100 lastAct`, `+112 shouldZoomInCamera`).
  - Khi cần thông tin mới không nhét vào `4772B` (như `_physicsFrameNumber`), bổ sung **hàm C ABI rời** `Sim_GetPhysicsTick(void)` kèm cơ chế `try/catch (EntryPointNotFoundException)` fallback an toàn ở C#.
  - Bảo vệ kép bởi `12` `static_assert` lúc compile C++ và `NativeAbiLayout.Validate()` lúc khởi chạy C#.

### F.4. Truyền dữ liệu bằng Giá trị (By Value) vs. Con trỏ (By Pointer)
- **`Get_data(Input) -> data` truyền bằng giá trị (Value Semantics):**
  - Ưu điểm: **An toàn bộ nhớ tuyệt đối, phi trạng thái, một lần vượt biên P/Invoke duy nhất cho mỗi tick `60 Hz`** (vừa nộp input, vừa chạy 1 bước vật lý, vừa nhận trọn vẹn snapshot). Với tần suất `60 Hz`, việc chép `36B + 4772B ≈ 4.8 KB/tick` chỉ tốn `~288 KB/giây` trên stack L1 cache — chi phí không đáng kể (`< 1 microsecond`), hoàn toàn không tạo rác cho Garbage Collector của C#.
  - Lưu ý hiệu năng khi chạy Headless tốc độ cực cao: Trong `Get_data`, lệnh `std::snprintf(result.formattedJson, 4096, ...)` tốn CPU định dạng chuỗi hơn là phép copy `676B` nhị phân đầu tiên; vì vậy khi chạy Headless AI/Benchmark không cần `formattedJson`, hệ thống gọi trực tiếp cặp con trỏ/hàm `Sim_SetInput` + `Sim_Update` (đạt `~1.73 triệu ticks/giây`, so với `~141,087 ticks/giây` khi gọi qua `Get_data`).
- **Truyền bằng con trỏ (`Sim_GetSnapshotJson`, `Sim_GetCharacterStats`, `Sim_GetAttackServeConfigPtr`):**
  - Dùng cho dữ liệu kích thước động (`JSON ~6.4 KB`), truy vấn chọn lọc, hoặc chỉnh sửa cấu hình trực tiếp trong RAM (`24B` `SimAttackServeConfig`).

### F.5. Memory Ownership (Quyền sở hữu vùng nhớ)
- Nguyên tắc bất biến của dự án: **"Ai cấp phát thì người đó giải phóng" (Caller-Allocates / Owner-Frees).**
- Không tồn tại hàm kiểu `char* Sim_AllocJson()` bắt C# phải gọi `Sim_Free(ptr)`. Mọi dữ liệu qua biên ABI hoặc là bản sao giá trị trên stack (`Input`, `data`), hoặc là buffer do C# cấp phát và truyền xuống cho C++ ghi vào (`byte[]` trong `Sim_GetSnapshotJson`), hoặc là vùng nhớ tĩnh sống suốt vòng đời module do C++ sở hữu (`g_attackServeConfig`).

### F.6. Tính đồng bộ giữa hai tầng (Synchronization & Threading)
- **Mô hình Đơn luồng Đồng bộ (Synchronous Single-Threaded Lockstep):**
  - Toàn bộ các lệnh gọi C ABI diễn ra tuần tự trên **Unity Main Thread** bên trong `SpikeSimulationManager.FixedUpdate()` (`Time.fixedDeltaTime = 1/60s`). Không có race condition giữa việc ghi ECS pools ở C++ và việc đóng gói snapshot.
  - Phía C++, `SimulationRuntime::Update(float dt)` phớt lờ tham số `dt` bên ngoài và luôn tích phân bằng hằng số `SystemConfig::TIME_PER_FRAME = 1.0f / 60.0f`, giúp kết quả mô phỏng miễn nhiễm 100% trước hiện tượng trồi sụt FPS render hoặc thay đổi tần số gọi hàm.
  - Giữa C++ `_frameNumber` (tăng cả ở frame đóng băng Slow-Motion để `SimulationDataTable` không từ chối snapshot vì trùng tick) và bước vật lý thực, dự án tách riêng `_physicsFrameNumber` (`Sim_GetPhysicsTick()`) để tầng ghi log trận đấu và hệ thống Replay luôn đồng bộ chính xác `1:1` từng frame vật lý.
  - Phía Unity, `SimulationDataTable` dùng `lock (lockObj)` và hoán đổi tham chiếu 2 buffer `frontEntities` $\leftrightarrow$ `backEntities`, đảm bảo không bao giờ có micro-consumer nào nhìn thấy trạng thái dở dang giữa chừng (partial tick update).

### F.7. Sự độc lập của Simulation với Unity
- Trong toàn bộ `core-os-lib/Source/**`, **không có bất kỳ header, kiểu dữ liệu, math library hay callback nào của Unity** (và khi build với `SIM_BUILD_DLL`, cũng không có bất kỳ phụ thuộc nào vào Axmol Engine).
- Tầng C++ tự quyết định 100% tọa độ, va chạm AABB, quỹ đạo parabol, luật 3 chạm, điểm số, stamina, cooldown và thậm chí tự tính sẵn mã hoạt ảnh `SimAnimId` (`Idle, Move, Jumping, Fall, Spike*, Bump, Slide, Serve, Toss`). Unity hoàn toàn "mù" về luật gameplay và chỉ đóng vai trò thiết bị đầu cuối gửi ID nút bấm (`1..10`) và vẽ kết quả từ `SimulationDataTable`.

### F.8. Khả năng chạy Headless mà không cần Unity
- Được chứng minh trực tiếp ngay trong `core-os-lib/Source/Simulation/CMakeLists.txt`:
  - 5 chương trình thực thi C++ thuần (`P02InputContractTest.exe`, `SimulationArchTest.exe`, `SimulationNativeTest.exe`, `SimSnapshotCoverageTest.exe`, `SimDiagRunner.exe`) chạy trực tiếp trên dòng lệnh Windows/Linux với tốc độ hàng trăm nghìn đến hàng triệu ticks/giây mà không mở cửa sổ đồ họa hay khởi chạy Unity.
  - Công cụ `.NET 9` độc lập `UnityDecoderHarness.csproj` ([UnityDecoderHarness.csproj:20-28](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/Tools/UnityDecoderHarness/UnityDecoderHarness.csproj#L20-L28)) biên dịch **chính các file C# của Unity** (`SpikeNativeBridge.cs`, `SimulationDataTable.cs`, `SimulationEntityReader.cs`, nhờ chốt `#if UNITY_5_3_OR_NEWER`) và gọi thẳng vào `SpikeCrossCore.dll` từ tiến trình `dotnet` dòng lệnh không cần Unity Editor!

### F.9. Khả năng tái sử dụng thư viện trên nhiều nền tảng & nhiều phân hệ
- Cùng một target CMake `SpikeSimObjects` (21 file `.cpp` chuẩn C++20) hiện đang tái sử dụng cho **4 môi trường thực tế**:
  1. **Windows `x86_64` Game Client & Editor:** `SpikeCrossCore.dll`.
  2. **Android `arm64-v8a` Mobile APK:** `libSpikeCrossCore.so` (chạy trên thiết bị di động thật với IL2CPP).
  3. **Headless C++ AI Training / Evaluation (`MatchRunner` / `DAgger`):** Liên kết trực tiếp lõi C++ để chạy hàng nghìn ván đấu bot-vs-bot tốc độ cao không giao diện.
  4. **Standalone `.NET` Verification & Replay Harness:** `UnityDecoderHarness` nạp `SpikeCrossCore.dll` qua P/Invoke ngoài Unity.

---

## G. Đối chiếu Mã nguồn thực tế vs. Tài liệu & Các điểm chưa triển khai

Để sinh viên không bị bất ngờ khi hội đồng hỏi xoáy vào sự khác biệt giữa tài liệu thiết kế ban đầu và mã nguồn thực tế, dưới đây là danh sách kiểm chứng trung thực 100%:

### G.1. Các khác biệt giữa tài liệu kiến trúc cũ (`v2.3.0`, tháng `11/2026`) và mã nguồn thực tế hiện tại (`12/2026`)

| Hạng mục | Mô tả trong tài liệu cũ (`AI_Support/*.md`) | Thực tế trong mã nguồn hiện tại (`HEAD`) | Bằng chứng File & Dòng |
|---|---|---|---|
| **Số lượng hàm export** | Liệt kê khoảng ~21 hàm (`Get_data`, lifecycle, stats, JSON v2). | Thực tế binary xuất **43 symbols** (**38 hàm `extern "C"`** + **5 hàm C++ `Simulation::*`**), đã bổ sung thêm 17 hàm cho `MultiplierReality`, `SpikeAssist`, `TutorialMode`, `TutorialBall`, `EntityPosition`, `CharacterStaminaPercent`, `Sim_GetPhysicsTick`, `SlowMotionEnabled`. | [SimulationApi.h:218-278](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.h#L218-L278), PE Export Table của `SpikeCrossCore.dll` |
| **Byte offset của `shouldZoomInCamera` trên `BALL`** | `AI_START_HERE.md:84` và `AI_READ_SCOPE.md:72` ghi nhầm là `BALL +108` (trong khi `COMPONENT_STORAGE_DATA_MAP.md:241` ghi đúng `+112`). | `characterIntent` bắt đầu ở `+108` (`float moveX` chiếm `+108..+111`), nên `characterIntent.finalIntent` chứa `shouldZoomInCamera` thực tế nằm ở **byte `+112..+115`**. Ngoài ra, phía C# `SimulationDataTable.cs` thực tế tính lại `shouldZoomInCamera` bằng `ComputeShouldZoomInCamera(rec.lastAct, rec.stateFrame)` từ `+100` và `+148` chứ không đọc trực tiếp `+112`. | [SimulationApi.h:66-70](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.h#L66-L70), [SimulationApi.cpp:321](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.cpp#L321), [SimulationDataTable.cs:210-211](file:///y:/Learn/ProjectTotNghiep/presentation%20layer/TheSpike/My%20project/Assets/Table/SimulationDataTable.cs#L210-L211) |
| **Trường cuối của `SimCharacterPresentationData` (`+140`)** | Tài liệu `v2.3.0` ghi là `int32 reserved`. | Đã nâng cấp thành `union { int32_t staminaPercent; int32_t reserved; }` để truyền phần trăm thể lực (`0..100%`) của nhân vật lên thanh máu Unity mà không đổi kích thước `20B`/`156B`/`4772B`. | [SimulationApi.h:93-97](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.h#L93-L97), [SimulationApi.cpp:202](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.cpp#L202) |
| **Giá trị enum `FinalIntent` & độ lệch trong C# `SimIntent`** | Tài liệu `AI_READ_SCOPE.md:72,108` ghi `PrepareAttackServe = 13, LaunchAttackServe = 14`. | Trong C++ `FinalIntent.h`, các giá trị tăng liên tiếp không nhảy số nên **`PrepareAttackServe = 12`, `LaunchAttackServe = 13`**. Đặc biệt, trong C# `SpikeNativeBridge.cs`, enum `SimIntent` khớp ở `0, 1, 5, 8..13` nhưng **bị lệch ở các giá trị giữa `2, 3, 4, 6, 7`** (`C#`: `MoveLeft=2, MoveRight=3, Spike=4, Set=6, Block=7` vs `C++`: `Spike=2, Feint=3, Block=4, Slide=6, Set=7`). Lỗi tiềm ẩn này hiện **không gây bug runtime** vì toàn bộ C# chỉ so sánh `SimIntent.PrepareAttackServe (12)` và `SimIntent.LaunchAttackServe (13)`. | [FinalIntent.h:3-19](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Gameplay/FinalIntent.h#L3-L19), [SpikeNativeBridge.cs:93-109](file:///y:/Learn/ProjectTotNghiep/presentation%20layer/TheSpike/My%20project/Assets/Scripts/Native/SpikeNativeBridge.cs#L93-L109), [SimulationDataTable.cs:81-84](file:///y:/Learn/ProjectTotNghiep/presentation%20layer/TheSpike/My%20project/Assets/Table/SimulationDataTable.cs#L81-L84) |
| **Quy tắc "Không trả về con trỏ nội bộ"** | `THE_SPIKE_NATIVE_API.md:26` viết *"The library never returns pointers to internal memory"* (viết cho hợp đồng JSON v2). | Đúng với nhóm hàm JSON v2, nhưng trên toàn thư viện thì hàm `Sim_GetAttackServeConfigPtr()` **có** trả về con trỏ trực tiếp tới biến tĩnh `&SystemConfig::g_attackServeConfig` trong RAM của DLL/SO. | [SimulationApi.cpp:486-489](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.cpp#L486-L489) |
| **Thông số Slow-Motion & `SimAttackServeConfig` mặc định** | Tài liệu `v2.3.0` ghi Slow-Mo `30 frames = 500ms`, `DIVISOR = 6`; Attack Serve `totalStep = 60, tossV0 = 85`. | Mã nguồn `SystemConf.h` hiện tại đặt `SLOW_MO_DURATION_MS = 167` (`10 frames`), `SLOW_MO_SPEED_DIVISOR = 10` (`1/10` tốc độ), tách PRNG riêng `g_slowMoVisualRngState`; và `g_attackServeConfig` đặt `{-42.0f, -23.0f, 590.0f, 860.0f, 54.0f, 46.5f}`. | [SystemConf.h:336-351, 384-391](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Config/System/SystemConf.h#L336-L391) |
| **Số lượng ECS Pools & Systems** | Tài liệu cũ ghi `9 pools` trong `ComponentStorage` và `3 pools` trong `IntentStorage`. | Hiện tại `ComponentStorage` có **12 pools** (thêm `characterAirborneStatePool`, `characterStatsPool`, `worldImpactPool`) và `IntentStorage` có **4 pools** (thêm `worldImpactIntentPool`), cùng hệ thống mới `WorldImpactIntentSystem` và cơ chế `Slide` (ID `10`, `SIM_ANIM_SLIDE = 55`), `Toss` (`SIM_ANIM_TOSS = 100`) và cờ vi phân `buffSpeed`. | [ComponentStorage.h:32-45](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/ECSCore/ComponentStorage/ComponentStorage.h#L32-L45), [SimSchema.h:333-352](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/Diagnostics/SimSchema.h#L333-L352), [SimulationRuntime.cpp:438](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationRuntime.cpp#L438) |

---

### G.2. Các cơ chế chỉ mới định hướng trong tài liệu hoặc giữ làm khung mở rộng (Chưa triển khai ở C ABI hiện tại)

1. **Multi-Chunk / Multi-Instance C ABI Handle (`chunkId` / `SimContext*`):**
   - `core-os-lib/README.md` (§5–§8) mô tả định hướng dài hạn `World -> Chunk 0..N` chạy song song nhiều trận trên nhiều worker threads.
   - **Thực tế tại C ABI hiện tại:** C ABI sử dụng **Singleton toàn tiến trình** (`SimulationRuntime::GetInstance()`) và khóa cứng `ChunkConfig::DEFAULT_MATCH = 0` cùng một vài biến tĩnh (`SystemConfig::g_multiplierReality`, `g_attackServeConfig`, `TestTrajectory::getInstance()`). Trong các bài test C++ nội bộ (như `P02InputContractTest.cpp`), có thể khởi tạo nhiều đối tượng `ComponentStorage` + `IntentStorage` cục bộ độc lập trên stack, nhưng **qua biên C ABI (`Get_data` / `Sim_*`) hiện chỉ điều khiển 1 trận đấu tại một thời điểm trên 1 tiến trình**.
2. **Nạp trực tiếp file mô hình Học máy `.bin` (`Random Forest`) qua C ABI vào APK:**
   - Trong `SpikeCrossCore.dll` / `libSpikeCrossCore.so` hiện tại **chưa có hàm C ABI nào nhận buffer hay đường dẫn model ML `.bin`** (như `Sim_LoadAIModel`). `SimulationRuntime` hiện khởi tạo trực tiếp `AIInputSystem` giải tích tất định (`SimulationRuntime.cpp:183`), trong khi mô hình `Random Forest` (`.bin`) của thành viên AI được đánh giá trong trình chạy C++ headless riêng liên kết với `core-os-lib` thông qua cùng ranh giới `CharacterIntent`.
3. **Chế độ 3v3 qua struct `Get_data`:**
   - Dù `ComponentStorage` đã cấp phát sẵn 6 slot nhân vật (`0..5`) và xoay vòng giao bóng (`0->1->2->0`, `3->4->5->3`), struct `data` (`4772B`) của `Get_data` hiện đóng cứng mảng `SimEntityData entities[4]` (`entityCount = 4`: `PLAYER=0`, `OPPONENT_1=3`, `BALL=7`, `NET=6`). Các thực thể đồng đội/đối thủ phụ `1, 2, 4, 5` chỉ xuất hiện trong `Sim_GetSnapshotJson` (API v2 JSON) và `Sim_GetSnapshot` (Legacy v1 `SimSnapshot` `316B`), chưa xuất qua `Get_data`.
4. **Các trường/lớp Legacy không tham gia logic thực tế:**
   - `StateStorage.h` và `Storage.h` trong `ECSCore/` là mã chết không được biên dịch vào `SpikeSimObjects` (toàn bộ state pools nằm trực tiếp trong `ComponentStorage`).
   - `SimulationApiTest.cpp` tồn tại trong thư mục `Source/Simulation/` nhưng không được đăng ký làm target trong `CMakeLists.txt` (đã được thay thế bởi 5 target CTest hiện hành: `SimulationNativeTest`, `SimDiagRunner`, `SimSnapshotCoverageTest`, `SimulationArchTest`, `P02InputContractTest`).
   - Trường `BallGamePlayState.collisionState` (`+152` trong `SimEntityData`) và `IntentStorage::ballIntentPool` luôn mang giá trị mặc định `0` / rỗng (chưa có system nào ghi).

---

## PHỤ LỤC: Các đoạn mã nguồn hạt nhân cần nắm vững khi bảo vệ

### 1. Điểm vào C ABI chính `Get_data(Input)` ([SimulationApi.cpp:208-269](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SimulationApi.cpp#L208-L269))

```cpp
extern "C" {

SIM_API data Get_data(Input inputSend)
{
    auto& rt = SimulationRuntime::GetInstance();
    if (!rt.IsInitialized())
    {
        rt.Initialize(nullptr);
    }

    // 1. Process Input via button-ID array and InputMapping
    if (inputSend.IsEmpty())
    {
        rt.SetInput(GameConfig::PLAYER, 0, 0.0f);
    }
    else
    {
        uint32_t buttonMask = 0;
        float moveAxisX = 0.0f;
        const auto& mapping = InputMapping::GetInstance();

        for (uint32_t i = 0; i < inputSend.buttonCount && i < MAX_INPUT_BUTTONS; ++i)
        {
            uint32_t btnId = inputSend.buttonIds[i];
            GameAction act = GameAction::None;
            if (mapping.MapButtonToAction(static_cast<int32_t>(btnId), act))
            {
                uint32_t mask = mapping.ActionToButtonMask(act);
                buttonMask |= mask;
                if (act == GameAction::MoveLeft)       moveAxisX -= 1.0f;
                else if (act == GameAction::MoveRight) moveAxisX += 1.0f;
            }
        }
        rt.SetInput(GameConfig::PLAYER, buttonMask, moveAxisX);
    }

    // 2. Advance exactly one simulation tick (using SystemConfig::TIME_PER_FRAME)
    rt.Update(SystemConfig::TIME_PER_FRAME);

    // 3. Build snapshot for exactly four entities: PLAYER, OPPONENT_1, BALL, NET
    data result{};
    result.status = SIM_OK;
    result.tick = rt.GetTick();
    result.entityCount = 4;

    auto& storage = const_cast<ComponentStorage&>(rt.GetComponentStorage());
    auto& intentStorage = const_cast<IntentStorage&>(rt.GetIntentStorage());

    PopulateCharacterEntitySnapshot(result.entities[0], GameConfig::PLAYER, "PLAYER", 0, storage, intentStorage);
    PopulateCharacterEntitySnapshot(result.entities[1], GameConfig::OPPONENT_1, "OPPONENT_1", 1, storage, intentStorage);
    // ... [BALL = entities[2], NET = entities[3], matchState, rallyState, formattedJson] ...
    return result;
}
```

### 2. Giao thức Buffer Không-Cắt-Cụt `CopyOut` của API v2 ([SpikeNativeApi.cpp:22-39](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SpikeNativeApi.cpp#L22-L39))

```cpp
int32_t CopyOut(const std::string& s, char* buffer, int32_t capacity, int32_t* outRequiredBytes)
{
    const size_t required = s.size() + 1;
    if (required > static_cast<size_t>(INT32_MAX))
    {
        LastError() = "payload exceeds int32 range";
        return SIM_ERR_INVALID_ARGUMENT;
    }
    if (outRequiredBytes)
        *outRequiredBytes = static_cast<int32_t>(required);
    if (buffer == nullptr || capacity < static_cast<int32_t>(required))
    {
        return SIM_ERR_BUFFER_TOO_SMALL;
    }
    std::memcpy(buffer, s.data(), s.size());
    buffer[s.size()] = '\0';
    return SIM_OK;
}
```

### 3. Giải mã Union `20B` không vi phạm Blittable phía C# ([SpikeNativeBridge.cs:538-565](file:///y:/Learn/ProjectTotNghiep/presentation%20layer/TheSpike/My%20project/Assets/Scripts/Native/SpikeNativeBridge.cs#L538-L565))

```csharp
[StructLayout(LayoutKind.Explicit, Size = 4)]
private struct FloatIntBits
{
    [FieldOffset(0)] public float f;
    [FieldOffset(0)] public int i;
}

public SimCharacterPresentationData GetCharacterPresentation()
{
    int rawStamina = new FloatIntBits { f = ballTrajectory.c }.i;
    return new SimCharacterPresentationData
    {
        animId = ballTrajectory.type,
        cooldownAction = new FloatIntBits { f = ballTrajectory.speed }.i,
        cooldownRemainMs = ballTrajectory.a,
        cooldownDurationMs = ballTrajectory.b,
        staminaPercent = rawStamina < 0 ? 0 : (rawStamina > 100 ? 100 : rawStamina)
    };
}
```

# 01 — THREE-SINK TELEMETRY ARCHITECTURE V2.0

## 1. Tổng quan Kiến trúc Ba Đầu Nhận Độc Lập

Hệ thống thu thập dữ liệu V2.0 tách hoàn toàn tầng **Thu thập Sự kiện Gameplay/Meta** khỏi **3 Đầu Vận chuyển (Sinks)** để không một lỗi mạng hay thiếu cấu hình nào ở một đầu có thể làm gián đoạn gameplay `60 Hz` hoặc ảnh hưởng tới hai đầu còn lại:

```mermaid
flowchart TB
    subgraph Producers["Tầng Nguồn Sự kiện trong Unity (60 Hz Sim + UI Meta)"]
        SimTable["SimulationDataTable.OnSnapshotCommitted\n(Sim_GetPhysicsTick, Entities, Score, Stamina, Velocity)"]
        SimMgr["SpikeSimulationManager & SpikeGameplayHudPresenter\n(Start, Pause, Resume, Restart, Forfeit, Quit)"]
        InputAdp["SpikeInputAdapter\n(OnActiveDedicatedSpikeActionChanged)"]
        TutDir["SpikeInteractiveTutorialDirector\n(TutorialStage 1..3 Step Pass / Retry / Skip)"]
        MetaSvc["SpikeMetaDataService & Meta Scene Presenters\n(PvE/PvP Settle, Gacha, Upgrade, Breakthrough, Stone Fusion, Settings)"]
    end

    subgraph CoreTracking["Assets/Scripts/Network/Tracking/ (Zero-GC Coordinator)"]
        Identity["TrackingIdentity.cs\n(1. Company UID -> 2. SDK Anonymous UID -> 3. Local Fallback)"]
        Collector["MatchTrackingCollector.cs\n(60Hz PhysicsTick Dedup + 42-Field Lazy Result Snapshot)"]
        Manager["GameTrackingManager.cs\n(Single DontDestroyOnLoad Coordinator & Safe Try/Catch Fan-Out)"]
    end

    subgraph Sinks["3 Đầu Nhận Độc Lập (Isolated Sinks)"]
        Sink1["Đầu 1: Private VPS (AI Training)\nNetwork.PveLog.PveLogServerSink\n• Start / Action (<=1000 event frames) / End\n• Spool: pending_pve_server_logs/"]
        Sink2["Đầu 2: Server Doanh nghiệp\nCompanyTrackingAdapter -> TrackingLogSDK 1.4.1\n• Flat JSON: session_track & level_track (5s)\n• 10 Pipe-delimited Events + 42 Result fields\n• Spool: tracking_offline_queue.jsonl"]
        Sink3["Đầu 3: Firebase Doanh nghiệp\nFirebaseAnalyticsService (Disabled | DebugOnly | Production)\n• 22 Flat GA4 Events (<=10 scalar params)\n• Default = DebugOnly (0 traffic về Firebase cá nhân)"]
    end

    SimTable --> Collector
    SimMgr --> Manager
    InputAdp --> Collector
    TutDir --> Manager
    MetaSvc --> Manager
    Collector --> Manager
    Identity --> Manager

    Manager -->|"60Hz PhysicsTick Batches"| Sink1
    Manager -->|"TrackingLog.* Official API"| Sink2
    Manager -->|"22 Product/Economy Events"| Sink3
```

---

## 2. Cấu trúc Thư mục & Trách nhiệm Từng File (`Assets/Scripts/Network/`)

```text
Assets/Scripts/Network/
├── Tracking/
│   ├── GameTrackingManager.cs        # Điểm khởi tạo duy nhất [RuntimeInitializeOnLoadMethod(AfterSceneLoad)], điều phối 3 sinks trong khối try/catch cô lập
│   ├── MatchTrackingCollector.cs     # Thay thế FirebaseMatchLogReporter: đọc OnSnapshotCommitted theo Sim_GetPhysicsTick(), gom frame cho VPS & tính bộ đếm 42 trường Result
│   └── TrackingIdentity.cs           # Quản lý nguồn User ID thống nhất, khóa bất biến User ID trong suốt vòng đời 1 trận đấu
├── Company/
│   └── CompanyTrackingAdapter.cs     # Adapter mỏng gọi trực tiếp API chính thức của TrackingLogSDK 1.4.1 (không tự viết lại queue/timer/transport)
├── Firebase/
│   ├── FirebaseAnalyticsConfig.cs    # ScriptableObject / cấu hình chế độ Disabled | DebugOnly (default) | Production
│   ├── FirebaseEventNames.cs         # Hằng số tên 22 sự kiện & tên tham số chuẩn GA4 snake_case
│   └── FirebaseAnalyticsService.cs   # Wrapper cô lập FirebaseAnalytics; ở DebugOnly chỉ in log kiểm chứng, chặn 100% gửi về Firebase cá nhân
└── PveLog/
    ├── PveLogServerConfig.cs         # Giữ nguyên cấu hình ngoài Git; bổ sung chặn đóng gói pve_log_config.local.json khi build Store
    ├── PveLogServerSink.cs           # Giữ nguyên 100% wire format Start / Action / End & spool pending_pve_server_logs/
    └── PinnedSha256CertificateHandler.cs
```

### Danh sách File Ngừng Sử dụng (Deprecated ở Phase 5)
1. `Assets/Scripts/Network/FirebaseTelemetryService.cs` — Ngừng gọi `FirebaseAuth.SignInAnonymouslyAsync()` và ngừng ghi Firestore `users/{uid}`.
2. `Assets/Scripts/Network/FirebaseMatchLogReporter.cs` — Tách phần đọc `PhysicsTick` sang `MatchTrackingCollector.cs` và ngừng hoàn toàn việc ghi Firestore `matches/{match_id}`.
3. `Assets/Scripts/Network/MatchRallyLogClient.cs` & `Assets/StreamingAssets/server_log_config.json` — Client thử nghiệm cũ vốn đã tắt (`enabled: false`), dọn bỏ để tránh nhầm lẫn.

---

## 3. Thiết kế Luồng Định danh Người chơi (`TrackingIdentity.cs` — Phase 6)

Đối chiếu trực tiếp từ mã nguồn `TrackingLogSDK 1.4.1` (`UnityEnvironmentCollector.cs:L11, L29-L39` và `TrackingEngine.cs:L66-L75`):

1. **API thực tế trong `TrackingLogSDK 1.4.1`:**
   - SDK lưu ID ẩn danh tự sinh tại `PlayerPrefs["TrackingLog_AnonymousUserId"]` theo mẫu `player_<8_hex>`.
   - Lớp tĩnh `TrackingLog` chỉ cung cấp `TrackingLog.SetUserId(string)` và `TrackingLog.Engine`. Để đọc ID thực tế đang hoạt động trong SDK, sử dụng đúng thuộc tính có thật: **`TrackingLog.Engine?.Metadata?.UserId`**.
   - **Điểm cực kỳ quan trọng về thứ tự `AutoStartSession`:** Trong constructor `new TrackingEngine(...)` (`TrackingEngine.cs:L66`), khi `AutoStartSession = true`, SDK lập tức phát gói `session_track` (`action_name = "start"`) với `metadata.UserId` được thu thập lúc `Initialize()`.
2. **Quy tắc ưu tiên 3 tầng không gây lệch `session_track ("start")`:**
   - **Ưu tiên 1 (Company-provided User ID):** Nếu cổng đăng nhập / SDK tài khoản doanh nghiệp cấp sẵn `companyUserId` ngay đầu phiên, `TrackingIdentity` ghi đồng bộ giá trị này trước hoặc nạp `TrackingConfig cfg = TrackingConfigLoader.LoadDefault()`, gán `PlayerPrefs.SetString("TrackingLog_AnonymousUserId", companyUserId)` trước khi gọi `TrackingLog.Initialize(cfg)` (hoặc tắt tạm `cfg.AutoStartSession`, gọi `Initialize(cfg)` -> `SetUserId(companyUserId)` -> `StartSession()`). Nhờ vậy gói `session_track ("start")` đầu tiên luôn mang đúng ID chính thức.
   - **Ưu tiên 2 (SDK Anonymous Identity — Mặc định khi chạy độc lập):** Khi chưa truyền ID ngoài và `AutoGenerateAnonymousUserId = true`, `TrackingLog.Initialize()` tự động nạp/sinh `player_<8_hex>` trước khi phát `session_track ("start")`. `TrackingIdentity` đọc lại từ `TrackingLog.Engine.Metadata.UserId`.
   - **Ưu tiên 3 (Local Fallback cho riêng VPS khi SDK tắt):** `PveLogServerSink` tiếp tục giữ cơ chế `pve_local_identity.json` (`dev_<24_hex>`) độc lập nếu chưa được phép đồng bộ chéo định danh giữa VPS nghiên cứu AI và hệ thống doanh nghiệp.
3. **Khóa Bất biến Giữa Trận (`Match-Scoped UserId Lock`):**
   - Ngay tại thời điểm `OnMatchStarted`, `MatchTrackingCollector` chụp `lockedMatchUserId = TrackingIdentity.CurrentUserId` và dùng cố định mã này cho tới khi xả xong gói `End` của trận đó. Mọi cập nhật tài khoản xảy ra giữa chừng chỉ áp dụng từ trận kế tiếp.

---

## 4. Cam kết Hiệu năng & Bộ nhớ (`Zero-GC Hot Path` — Phase 8)

1. **Trong vòng lặp `60 Hz` (`SimulationDataTable.OnSnapshotCommitted`):**
   - Kiểm tra đầu tiên: `ulong physicsTick = table.CurrentPhysicsTick; if (physicsTick == 0 || physicsTick == lastObservedPhysicsTick) return;` -> **Loại bỏ `100%` các tick đóng băng slow-motion (`9/10` frames) và victory freeze**.
   - Chỉ tăng các biến đếm kiểu nguyên thủy (`int`, `float`) trên `MatchTrackingCollector` và ghi vào mảng/list tái sử dụng `List<PveLogServerSink.FrameEntry>(1032)` đã cấp phát sẵn từ đầu.
   - **Tuyệt đối không** khởi tạo `new Dictionary<string, object>()`, **không** gọi `JsonUtility.ToJson`, và **không** gọi `FindObjectOfType` trên mỗi tick vật lý.
2. **Khi `TrackingLogSDK` lấy Snapshot `result` (mỗi `5 giây` hoặc khi `EndLevel`):**
   - `CompanyTrackingAdapter` giữ sẵn một thực thể `Dictionary<string, object>(48)` được cấp phát 1 lần, cập nhật giá trị 42 khóa từ struct bộ đếm của `MatchTrackingCollector` chỉ khi callback `SetLevelResultProvider` được SDK kích hoạt (`0.2 lần/giây`).
3. **Cô lập lỗi (`Fault Isolation`):**
   - Mọi lệnh gọi sang `PveLogServerSink`, `CompanyTrackingAdapter`, và `FirebaseAnalyticsService` đều được bọc `try / catch` độc lập trong `GameTrackingManager` để sự cố mạng hay cấu hình rỗng ở bất kỳ sink nào không bao giờ ném exception ra luồng gameplay.

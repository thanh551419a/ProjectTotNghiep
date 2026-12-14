# BÁO CÁO TRIỂN KHAI TÁI CẤU TRÚC GHÉP TRẬN PVP & HỆ THỐNG TRÌNH DIỄN TRƯỚC TRẬN DÙNG CHUNG

## 1. Danh mục tệp và Scene đã khảo sát
- **Scene Unity:** `Assets/Scenes/PvPArena.unity`, `Assets/Scenes/PvECampaign.unity`, `Assets/Scenes/MainMenu.unity`, `Assets/Scenes/GameplayStage.unity`, `Assets/Scenes/TutorialStage1..3.unity`.
- **Mã nguồn Meta & Presentation đã khảo sát:** `PvPArenaScenePresenter.cs`, `PvECampaignScenePresenter.cs`, `SpikeSceneRouter.cs`, `SpikeSceneSlideTransition.cs`, `SpikeMetaSession.cs`, `SpikeMetaDataService.cs`, `SpikeBaseDataModels.cs`, `SpikeLocalization.cs`, `SpikeMetaVisualFactory.cs`, `SpikeMetaSharedComponents.cs`, `SpikeMetaAudioController.cs`, `MetaSafeAreaFitter.cs`, `SpikeGameplayHudPresenter.cs`, `SpikeSimulationManager.cs`, `FirebaseMatchLogReporter.cs`.
- **Hạ tầng kiểm thử đã khảo sát:** `UiUxRegressionHarness.cs`, `UiUxRegressionHarness.SceneSuite.cs`, `P05MetaProgressionAcceptanceTests.cs`.
- **Ranh giới kiến trúc:** Giữ nguyên 100% C++ Simulation Core, hệ thống ECS, hợp đồng C-ABI, công thức chỉ số nhân vật, quy tắc cược/thưởng kinh tế, mô hình AI và cấu hình Firebase/Telemetry.

## 2. Danh mục thành phần tái sử dụng, chỉnh sửa và tạo mới

### 2.1. Thành phần tái sử dụng trực tiếp
- `SpikeMetaVisualFactory`: Hệ màu Night Ticket (`BgObsidian`, `PanelModal96`, `Gold`, `GoldBright`, `TextPrimary`), bộ giải màu hiếm toàn cục `ResolveRarityColor`, hồ sơ chân dung `ResolveCharacterVisualProfile` / `ResolvePvpRivalVisualProfile` / `ResolveStageBossVisualProfile`, `CreateMetaCanvas`, `CreateFramedPanel`, `CreateFiniTactileButton`, `ApplyHollowCardBorder`.
- `SerializedRarityBadge` (`Bind(baseData, "?")` cho trạng thái đối thủ bí ẩn và `Bind(baseData, rarity)` khi mở thông tin), `MetaSafeAreaFitter`, `MetaAdaptiveCanvasScaler`, `CrispUiText`, `NightTicketButtonFX`.
- `SpikeMetaSession.TryConfigureAndStakePvPMatch`, `SpikeMetaSession.ConfigurePvEMatch`, `SpikeMetaDataService.TryBeginPvPStake`, `PvpRivalData.GetScaledStats`, `StageBaseData.GetOpponentStats`.
- `SpikeMetaAudioController` (bộ tổng hợp sóng âm 44.1 kHz, 8 kênh đa âm, đồng bộ `sfxVolume` / `sfxMuted` / `bgmVolume` / `bgmMuted`) và `SpikeSceneSlideTransition` (màn trập chéo hai cánh `MatchCutInRig` tại `ShutterSortingOrder = 999`).

### 2.2. Tệp đã chỉnh sửa
1. `Assets/Scripts/UI/Meta/PvPArenaScenePresenter.cs`:
   - Thay thế hoàn toàn cơ chế bấm xúc xắc thủ công (`Btn_RollRivalDice` bị ẩn và vô hiệu hóa tương tác) bằng vòng đời sinh sẵn ứng viên độc lập `PvpWagerCandidate` cho từng mốc cược (`3, 5, 8, 10 ◆`) ngay khi vào `PvPArena` (`PrepareWagerCandidatesOnArenaEnter`), tái sử dụng logic rút ngẫu nhiên từ `BaseData.pvpRivals` và nhân chỉ số theo `GetScaledStats(stake, minStake)` bằng bản sao giá trị độc lập.
   - Bổ sung bước dịch chỉ số có chặn trên (1 bước duy nhất, không vòng lặp vô hạn) để tránh lặp lại ngay tổ hợp `(rivalId, stake)` vừa tiêu thụ ở lượt tìm trận liền trước.
   - Ẩn toàn bộ thông tin đối thủ trước khi ghép trận: `rightRivalRig` chuyển sang bóng đen bí ẩn kèm ký hiệu `?`, `p2RarityBadge` hiển thị `?`, `p2NameText` hiển thị `ĐỐI THỦ BÍ ẨN` / `UNKNOWN RIVAL`, `p2MetaText` hiển thị `ẨN TRƯỚC KHI GHÉP TRẬN · OVR ???`, và `HeadToHeadBarRefs.BindHiddenRival` ẩn toàn bộ chỉ số đối phương (`???`, độ rộng thanh phải `= 0`).
   - Khóa bất biến mốc cược và ứng viên khi bấm `Play`, gọi ký quỹ `TryConfigureAndStakePvPMatch` đúng 1 lần, chặn bấm lặp hoặc đổi cược giữa chừng, và chuyển bản chụp `PreMatchLockedContext` sang bộ điều phối trình diễn.
2. `Assets/Scripts/UI/Meta/PvECampaignScenePresenter.cs`:
   - Tích hợp `OnSelectStageIndex` / `OnClickStartStage` với `SpikePreMatchPresentationCoordinator`: khóa trực tiếp đối thủ cố định của màn chơi từ `StageBaseData` (không quay Slot-Reel, không ngẫu nhiên hóa), mở chuỗi `OpponentReveal → VersusIntro → Loading → SceneTransition → GameplayEntered` kèm nút `Skip` độc quyền cho PvE.
3. `Assets/Scripts/UI/Meta/SpikeMetaAudioController.cs`:
   - Giữ nguyên 11 giá trị `MetaUiSfxKind` hiện hữu (bảo toàn tương thích tuyệt đối với `P05` M08) và bổ sung `PreMatchSfxKind` gồm 5 âm thanh thủ tục 44.1 kHz: `SlotReelTick` (~24ms tiếng lẫy cơ khí có giới hạn nhịp tối thiểu `24ms` chống dồn tiếng khi tụt FPS), `SlotReelStop` (~175ms tiếng chốt hãm + chuông xác nhận), `OpponentRevealChime`, `VersusLightningSlash`, `VersusImpactHit`.
4. `Assets/Scripts/UI/Meta/SpikeSceneSlideTransition.cs`:
   - Bổ sung `PlayPreMatchAsyncActivationCutIn` để khép hai cánh màn trập chéo Night Ticket đè lên màn hình `Loading` ở `100%`, kích hoạt `AsyncOperation.allowSceneActivation = true` đúng 1 lần khi màn hình đã khép kín, đợi `SpikeSimulationManager` sẵn sàng rồi mới tách hai cánh mở ra sân đấu (triệt tiêu hoàn toàn hiện tượng nháy khung đen hoặc lộ cảnh chưa dựng xong).
5. `Assets/Editor/Diagnostics/UiUxRegressionHarness.SceneSuite.cs`:
   - Cập nhật `RunPvPArenaStep` (`PVP-01..04`) phù hợp với giao diện đối thủ ẩn và vòng đời ứng viên theo mốc cược.

### 2.3. Tệp tạo mới
1. `Assets/Scripts/UI/Meta/SpikePreMatchPresentationGraphics.cs`:
   - `DiagonalSplitRegionGraphic`: Đồ họa vector chia đôi màn hình theo đường chéo `slantTan = 0.28`, dẫn xuất màu nền trực tiếp từ `SpikeMetaVisualFactory.ResolveRarityColor` của từng bên; tự động kích hoạt chế độ chiếu sáng đối xứng lệch độ sáng (`AverageLuminance` chênh `~0.095`) khi hai nhân vật trùng hạng hiếm mà vẫn giữ nguyên sắc độ hiếm gốc.
   - `DiagonalLightningSlashGraphic` & `AngledEnergyStreakGraphic`: Tia sét chéo nhiều lớp (hào quang ngoài, hồ quang gấp khúc giữa, lõi plasma trắng và nhánh sét phụ) cùng các vệt tia năng lượng chéo không cấp phát bộ nhớ tạm trong `OnPopulateMesh`.
2. `Assets/Scripts/UI/Meta/SpikePreMatchPresentationCoordinator.cs`:
   - Máy trạng thái trình diễn tập trung (`PreMatchFlowState`), bảng thông số thời lượng cấu hình tập trung `PreMatchTimingConfig` (`SlotReel = 0.3s + 0.8s + 0.8s + 0.1s = 2.0s`, `Reveal = 2.0s`, `VersusIntro = 2.0s`, `Loading ≈ 2.0s`), bản chụp bất biến `PreMatchLockedContext`, 4 giao diện trình diễn (`PvPSlotReelView`, `OpponentRevealView`, `SharedVersusIntroView`, `SharedLoadingOverlayView`) trên Canvas thích ứng `OverlaySortingOrder = 960` và nút `Btn_PreMatchSkip` độc quyền cho PvE.
3. `Assets/Editor/Diagnostics/UiUxRegressionHarness.PreMatchSuite.cs`:
   - Bộ kiểm thử tự động trong PlayMode không dùng ảnh chụp màn hình, kiểm chứng toàn bộ máy trạng thái, âm thanh, kinh tế, đồng bộ chỉ số C++ và bố cục đa tỉ lệ màn hình (`16:9`, `16:10`, `4:3`, `19.5:9`, `20:9`).

## 3. Luồng trạng thái & Đồng bộ kỹ thuật trọng tâm
- **Luồng PvP:** `Idle → CandidatesPrepared → WagerSelected → MatchValidated → MatchLocked → SlotReelSpinning → SlotReelStopped → RivalReveal → VersusIntro → Loading → SceneTransition → GameplayEntered` (không hiển thị và không cho phép `Skip`).
- **Luồng PvE:** `Idle → StageSelected → MatchValidated → MatchLocked → OpponentReveal → VersusIntro → Loading → SceneTransition → GameplayEntered` (hiển thị nút `BỎ QUA ››` / `SKIP ››` bất biến luỹ đẳng, cho phép bỏ qua phần hoạt ảnh tùy chọn nhưng bắt buộc chờ `AsyncOperation.progress >= 0.895f` trước khi kích hoạt cảnh).
- **Quỹ đạo cuộn dọc Slot-Reel & Âm thanh lẫy cơ khí:** Tích phân vận tốc `C¹` đơn điệu nghiêm ngặt từ trên xuống dưới (`ReelStripContent.anchoredPosition.y = -S(t)` giảm từ `0` tới `-18 * 160 = -2880 px`), đảm bảo ô ứng viên đã khóa tại chỉ mục `18` dừng trùng khít tâm khung chọn cố định (`sai số 0.00 px` không phụ thuộc FPS). Mỗi khi `Floor((S(t) + 0.5 * step) / step)` tăng qua ranh giới ô, hệ thống phát 1 xung `SlotReelTick` với cao độ biến thiên theo vận tốc (`0.92x..1.16x`) và phát đúng 1 xung `SlotReelStop` khi chạm đích.

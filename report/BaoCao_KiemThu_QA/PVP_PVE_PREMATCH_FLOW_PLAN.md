# KẾ HOẠCH TÁI CẤU TRÚC LUỒNG GHÉP TRẬN PVP & HỆ THỐNG TRÌNH DIỄN TRƯỚC TRẬN DÙNG CHUNG (PVP / PVE)

## 1. Tổng quan hiện trạng đã khảo sát
Qua kiểm tra trực tiếp mã nguồn Presentation Layer và hệ thống kiểm thử trong Unity:
- **`PvPArenaScenePresenter.cs` & `PvPArena.unity`:** Hiện hiển thị trực tiếp thông tin đối thủ (`rightRivalRig`, `p2RarityBadge`, `p2NameText`, `p2MetaText`, 4 thanh đối kháng `h2hAtk..h2hJmp`) và cho phép người chơi bấm nút xúc xắc thủ công `Btn_RollRivalDice` (`OnClickRollRivalDice` -> `CoLotteryRollRival`). Mức cược gồm 4 mốc `wagerChips` (`3, 5, 8, 10 ◆`), kiểm tra và ký quỹ qua `SpikeMetaSession.TryConfigureAndStakePvPMatch` -> `SpikeMetaDataService.TryBeginPvPStake`.
- **`PvECampaignScenePresenter.cs` & `PvECampaign.unity`:** Quản lý 11 màn chơi (3 màn hướng dẫn + 8 màn Boss), khóa/mở theo tiến trình lưu trữ, cấu hình trận qua `SpikeMetaSession.ConfigurePvEMatch`.
- **Hệ thống chân dung, màu hiếm & giao diện Night Ticket (`SpikeMetaVisualFactory.cs`, `SpikeMetaSharedComponents.cs`):** Đã chuẩn hóa bảng màu hiếm thống nhất (`ResolveRarityColor`), chân dung đầu/ngực (`ResolveCharacterVisualProfile`, `ResolvePvpRivalVisualProfile`, `ResolveStageBossVisualProfile`, `GetCharacterHeadPortraitSprite`) và huy hiệu hạng bí ẩn `SerializedRarityBadge.Bind(baseData, "?")`.
- **Âm thanh & Chuyển cảnh (`SpikeMetaAudioController.cs`, `SpikeSceneSlideTransition.cs`, `SpikeSceneRouter.cs`):** Sử dụng bộ tổng hợp âm thanh thủ tục `44.1 kHz` trên 8 kênh đa âm (tôn trọng `sfxVolume`, `sfxMuted`, `bgmVolume`, `bgmMuted`) và màn trập chéo hai cánh `MatchCutInRig` (`ShutterSortingOrder = 999`).
- **Hạ tầng kiểm thử không ảnh chụp (`UiUxRegressionHarness.cs`, `UiUxRegressionHarness.SceneSuite.cs`, `P05MetaProgressionAcceptanceTests.cs`):** Đã có sẵn bộ kiểm tra hình học `RectTransform`, độ tương phản, giả lập click qua `EventSystem` và quét đa tỉ lệ màn hình (`16:9`, `16:10`, `4:3`, `19.5:9`, `20:9` + Safe Area).

## 2. Thiết kế máy trạng thái trình diễn trước trận (Pre-Match State Machine)

### 2.1. Luồng trạng thái PvP (Không cho phép Skip)
`Idle` → `CandidatesPrepared` → `WagerSelected` → `MatchValidated` → `MatchLocked` → `SlotReelSpinning` (`2.0s`) → `SlotReelStopped` → `RivalReveal` (`2.0s`) → `VersusIntro` (`2.0s`) → `Loading` (`~2.0s` có ràng buộc `AsyncOperation`) → `SceneTransition` (`SpikeSceneSlideTransition`) → `GameplayEntered`.

### 2.2. Luồng trạng thái PvE (Cho phép Skip phần trình diễn tùy chọn)
`Idle` → `StageSelected` → `MatchValidated` → `MatchLocked` → `OpponentReveal` (`2.0s`) → `VersusIntro` (`2.0s`) → `Loading` (`~2.0s` có ràng buộc `AsyncOperation`) → `SceneTransition` (`SpikeSceneSlideTransition`) → `GameplayEntered`.

## 3. Phân bổ trách nhiệm & Quyền sở hữu dữ liệu
1. **Vòng đời tạo ứng viên PvP theo mốc cược (`PvPArenaScenePresenter`):**
   - Ngay khi vào `PvPArena`, tái sử dụng hàm chọn ngẫu nhiên đối thủ từ `BaseData.pvpRivals` để sinh độc lập **1 ứng viên riêng cho từng mốc cược khả dụng (`3, 5, 8, 10 ◆`)** kèm bản sao giá trị `CharacterSimStats` độc lập (`rival.GetScaledStats(stake, minStake)`), tránh lặp lại ngay tổ hợp `(rivalId, stake)` vừa tiêu thụ nếu bể đối thủ cho phép.
   - Ẩn nút `Btn_RollRivalDice` và ẩn toàn bộ thông tin đối thủ trên `rightRivalRig`, `P2RivalCard` (`?`, `ĐỐI THỦ BÍ ẨN` / `UNKNOWN RIVAL`, `OVR ???`) và nửa phải `HeadToHeadBarRefs` (`???`, độ rộng thanh phải `= 0`).
   - Đổi mốc cược chỉ chuyển sang ứng viên đã chuẩn bị sẵn của mốc đó, không sinh lại và không lộ thông tin.
2. **Bản chụp bất biến `PreMatchLockedContext` (`SpikePreMatchPresentationCoordinator`):**
   - Được khóa một lần duy nhất tại `MatchLocked` ngay sau khi `TryConfigureAndStakePvPMatch` (ký quỹ đúng 1 lần) hoặc `ConfigurePvEMatch` thành công.
   - Mọi pha tiếp theo (`SlotReel`, `Reveal`, `VersusIntro`, `Loading`, `GameplayStage`, `FirebaseMatchLogReporter`) dùng chung chính xác đối thủ và chỉ số đã khóa này.
3. **Cuộn dọc Slot-Reel chỉ gồm Avatar + Nền màu hiếm (`SlotReelSpinning`):**
   - Khung chọn trung tâm đứng yên tuyệt đối (`anchoredPosition = (0, 0)`), danh sách ô avatar trượt thuần từ **TRÊN XUỐNG DƯỚI** bên trong `RectMask2D` theo quỹ đạo vận tốc `C¹` (`0.3s` tăng tốc + `0.8s` tốc độ cao + `0.8s` giảm tốc + `0.1s` nhấn dừng = `2.0s`), dừng chính xác `0.0 px` tại tâm khung chọn với đối thủ đã khóa.
   - Không chứa bất kỳ thành phần `Text` nào trong các ô đang quay. Phát tiếng lạch cạch cơ khí (`SlotReelTick`) mỗi khi ranh giới chỉ mục ô đi qua tâm và tiếng chốt dừng (`SlotReelStop`) đúng 1 lần khi dừng hẳn.
4. **Mở thông tin đối thủ (`RivalReveal` / `OpponentReveal`), Màn đối đầu chéo (`VersusIntro`) & Màn tải trận (`Loading`):**
   - `Reveal` (`2.0s`): Chỉ kích hoạt sau khi `SlotReel` dừng hẳn (ở PvP) hoặc ngay sau `MatchLocked` (ở PvE), hiển thị chân dung, tên, độ hiếm, lớp vị trí, `OVR` và 4 chỉ số `ATK/DEF/SPD/JMP`.
   - `VersusIntro` (`2.0s`): Bố cục toàn màn hình chia chéo theo màu hiếm thật từ `SpikeMetaVisualFactory.ResolveRarityColor` (tự phân tách ánh sáng/độ sáng đối xứng khi 2 bên trùng hạng hiếm), tia sét chéo `DiagonalLightningGraphic`, chớp sáng ngắn, vệt tia năng lượng, huy hiệu `VS`, rung nhẹ tầng UI (không tác động camera gameplay) và âm thanh đồng bộ.
   - `Loading` (`~2.0s`) + `SpikeSceneSlideTransition`: Gọi `SceneManager.LoadSceneAsync(..., allowSceneActivation = false)`, tăng mượt thanh tiến trình lên ngưỡng `~82%` (không bao giờ đạt `100%` trước khi `progress >= 0.895f`), sau đó hoàn tất `100%`, đóng màn trập chéo `SpikeSceneSlideTransition`, kích hoạt scene đúng 1 lần, chờ `SpikeSimulationManager` sẵn sàng rồi mở màn trập và dọn sạch toàn bộ lớp phủ.

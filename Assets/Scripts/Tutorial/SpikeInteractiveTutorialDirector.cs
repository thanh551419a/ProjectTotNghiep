using System;
using Assets.Table;
using Native;
using Presentation.CameraSystem;
using Spike.Meta;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using BallFeedbackPresenter = Presentation.Feedback.BallFeedbackPresenter;

namespace Simulation
{
    public enum TutorialActionPromptKind
    {
        None = 0,
        MoveToFrame = 1,
        HoldBump = 2,
        PressSlide = 3,
        SelectSpikeMode = 4,
        PressJump = 5,
        PressSpike = 6
    }

    public enum TutorialWorldKeyTagKind
    {
        None = 0,
        Bump = 1,
        Slide = 2,
        Jump = 3,
        Spike = 4
    }

    [Serializable]
    public struct TutorialPhaseIntroRefs
    {
        public GameObject dialogueRoot;
        public Button dialogueStripBtn;
        public Text speakerText;
        public Text dialogueBodyText;
        public Button advanceDialogueBtn;

        public GameObject spotlightRoot;
        public Text categoryText;
        public Text moveTitleText;
        public Text commandText;
        public Image countdownRingFill;
        public Text countdownNumberText;
        public Button skipSpotlightBtn;
    }

    [Serializable]
    public struct TutorialChecklistItemRefs
    {
        public GameObject itemRoot;
        public Image statusIconBg;
        public Text statusIconText;
        public Text objectiveText;
        public Text counterText;
    }

    [Serializable]
    public struct TutorialContextualPromptsRefs
    {
        public GameObject bottomActionPillRoot;
        public GameObject promptMoveToFrameGo;
        public GameObject promptHoldBumpGo;
        public GameObject promptPressSlideGo;
        public GameObject promptSelectSpikeModeGo;
        public GameObject promptPressJumpGo;
        public GameObject promptPressSpikeGo;

        public RectTransform worldTagRoot;
        public GameObject tagBumpGo;
        public GameObject tagSlideGo;
        public GameObject tagJumpGo;
        public GameObject tagSpikeGo;
    }

    [Serializable]
    public struct TutorialPhaseScenePrompt
    {
        public GameObject phaseRoot;
        public Text titleText;
        public Text instructionText;
        public Text secondaryReadyInstructionText;
    }

    [Serializable]
    public struct TutorialSceneFeedbackTexts
    {
        public Text cleanBumpText;
        public Text holdBumpTipText;
        public Text missedFloorText;
        public Text lowStaminaShankText;
        public Text lowStaminaHeldText;
        public Text slideSuccessText;
        public Text needSlideText;
        public Text spikeLightSuccessText;
        public Text spikeMediumSuccessText;
        public Text spikeStrongSuccessText;
        public Text retryLightText;
        public Text retryMediumText;
        public Text retryStrongText;
        public Text netSmashSuccessText;
        public Text needJumpSpikeText;
        public Text hitNetRetryText;
        public Text sweetSpotSuccessText;
        public Text sweetSpotRetryText;
    }

    /// <summary>
    /// Live 3-Stage Interactive Tutorial Director driven strictly by SpikeSimulationManager.OnTick (zero Update/OnGUI polling).
    /// Powers the 4-Layer Video-Authentic Scene-Baked Text + Hollow-Line Guide System in TutorialStage1..3.unity
    /// (with zero runtime .text overwriting on Owner-edited Scene Text objects) while preserving 100% compatibility
    /// with P05 M14 automated tests and runtime fallback in legacy New Scene.unity.
    /// </summary>
    public sealed class SpikeInteractiveTutorialDirector : MonoBehaviour
    {
        public const int StageCount = 3;
        public const int TutorialCanvasSortingOrder = 140;

        private const uint PlayerEntityId = SpikeNativeBridge.PLAYER_ENTITY_ID;
        private const uint OpponentEntityId = SpikeNativeBridge.OPPONENT_ENTITY_ID;

        private const float FloorSimY = 265f;
        private const float FloorDetectionThresholdSimY = 266f;
        private const float NetCrossSimX = 1375f;
        private const float LeftCourtSafeMinSimX = 70f;
        private const float LeftCourtSafeMaxSimX = 1355f;
        private const float DefaultCharacterWidthSimPx = 80f;

        // Stage 0 (Màn 1: Bump, Low-Stamina Shank & Slide)
        private const float Stage0PlayerAtk = 155f;
        private const float Stage0PlayerDef = 125f;
        private const float Stage0PlayerSpd = 160f;
        private const float Stage0PlayerJmp = 155f;
        private const float Stage0BotFeederSimX = 1820f;
        private const float Stage0DefaultPlayerSimX = 920f;
        private const float Stage0PhaseBPlayerSimX = 960f;

        private const float Stage0PhaseAStartSimX = 1800f;
        private const float Stage0PhaseAStartSimY = 515f;
        private const float Stage0PhaseATargetSimXRep0 = 940f;
        private const float Stage0PhaseATargetSimXRep1 = 1040f;
        private const float Stage0PhaseAApexC = 645f;
        private const float Stage0PhaseASpeed = 6.8f;

        private const float Stage0PhaseBStaminaRep0 = 22f;
        private const float Stage0PhaseBStaminaRep1 = 8f;
        private const float Stage0PhaseBStartSimX = 1760f;
        private const float Stage0PhaseBStartSimY = 530f;
        private const float Stage0PhaseBTargetSimXRep0 = 860f;
        private const float Stage0PhaseBTargetSimXRep1 = 1080f;
        private const float Stage0PhaseBApexC = 615f;
        private const float Stage0PhaseBSpeed = 8.4f;
        private const float Stage0ShankLeftOutSimX = 250f;
        private const float Stage0ShankRightOutSimX = 1370f;

        private const float Stage0PhaseCStamina = 12f;
        private const float Stage0PhaseCPlayerSimXRep0 = 1020f;
        private const float Stage0PhaseCPlayerSimXRep1 = 730f;
        private const float Stage0PhaseCTargetSimXRep0 = 690f;
        private const float Stage0PhaseCTargetSimXRep1 = 1090f;
        private const float Stage0PhaseCStartSimX = 1740f;
        private const float Stage0PhaseCStartSimY = 505f;
        private const float Stage0PhaseCApexC = 590f;
        private const float Stage0PhaseCSpeed = 7.4f;

        // Stage 1 (Màn 2: Stationary Low Ball & 3 Spike Trajectories)
        private const float Stage1PlayerAtk = 165f;
        private const float Stage1PlayerDef = 125f;
        private const float Stage1PlayerSpd = 165f;
        private const float Stage1PlayerJmp = 155f;
        private const float Stage1OffscreenBotSimX = 2580f;
        private const float Stage1PlayerStartSimX = 900f;
        private const float Stage1BallLightMedSimX = 1165f;
        private const float Stage1BallLightMedSimY = 408f;
        private const float Stage1BallStrongSimX = 1200f;
        private const float Stage1BallStrongSimY = 412f;
        private const float Stage1GhostBehindBallOffsetSimPx = 50f;
        private const float Stage1WideCamWorldX = -0.15f;
        private const float Stage1WideCamWorldY = 0.85f;
        private const float Stage1WideCamOrtho = 6.90f;

        // Stage 2 (Màn 3: Stationary Net Jump-Spike & 5 Backcourt Sweet-Spot Sets with Locked Camera)
        private const float Stage2PlayerAtk = 165f;
        private const float Stage2PlayerDef = 125f;
        private const float Stage2PlayerSpd = 165f;
        private const float Stage2TutorialJumpStat = 155f;
        private const float Stage2JumpStatDenominator = 200f;
        private const float Stage2BaseMaxLiftPx = 240f;
        private const float Stage2NetCamWorldX = -1.75f;
        private const float Stage2NetCamWorldY = 0.78f;
        private const float Stage2NetCamOrtho = 6.60f;
        private const float Stage2PhaseAPlayerStartSimX = 1120f;
        private const float Stage2PhaseABallSimX = 1275f;
        private const float Stage2PhaseATakeoffRingSimX = 1220f;
        private const float Stage2PhaseAAirborneGhostSimX = 1240f;
        private const float Stage2AirborneGhostBelowBallOffsetSimPx = 105f;
        private const float Stage2PhaseALiftRatio = 0.88f;
        private const float Stage2PhaseAHandOffsetPx = 124.8f;
        private const float Stage2PhaseABallDropOffsetPx = 18f;
        private const float Stage2PhaseBPlayerStartSimX = 1020f;
        private const float Stage2PhaseBSetStartSimX = 700f;
        private const float Stage2PhaseBSetStartSimY = 390f;
        private const float Stage2PhaseBSetTargetSimY = 280f;
        private const float Stage2PhaseBTakeoffOffsetSimPx = 52f;
        private const float Stage2PhaseBAirborneOffsetSimPx = 30f;
        private const float Stage2PhaseBLiftRatio = 0.96f;
        private const float Stage2PhaseBApexHeadroomPx = 179.8f;
        private const float Stage2PhaseBSetSpeed = 6.3f;

        // Tick & unscaled presentation timing windows
        private const int PostSuccessShortTicks = 35;
        private const int PostSuccessShankTicks = 40;
        private const int PostSuccessTrajectoryObserveTicks = 55;
        private const int PostSuccessFinalStageSettleTicks = 85;
        private const int RetryRespawnDelayTicks = 35;
        private const int MaxMovingBallStallTicks = 260;
        private const int MaxStationaryPostStrikeTicks = 95;
        private const float StationaryBallMoveSpeedEps = 0.05f;
        private const float StationaryBallPosDriftEps = 3.0f;
        private const float SpotlightDurationSeconds = 2.0f;
        private const float MicroToastDurationSeconds = 1.8f;

        // UI & Highlight constants
        private const int NoHighlightControlId = -1;
        public const float ReferenceWidth = 1920f;
        public const float ReferenceHeight = 1080f;
        public const float CanvasMatchWidthOrHeight = 0.5f;
        private const float HighlightPaddingCanvasPx = 26f;
        private const float HighlightPulseFrequency = 4.6f;
        private const float HighlightPulseScaleAmplitude = 0.085f;
        private const int HighlightRingTexSize = 96;
        private const float WorldTagBallSideOffsetMeters = 0.62f;
        private const float WorldTagBallUpOffsetMeters = 0.28f;
        private const float WorldTagBobFrequency = 5.0f;
        private const float WorldTagBobAmplitudeCanvasPx = 5.0f;

        private const string ChecklistStatusPendingSymbol = "○";
        private const string ChecklistStatusDoneSymbol = "✔";
        private const string SpotlightDigit2 = "2";
        private const string SpotlightDigit1 = "1";

        private static readonly float[] Stage2BackcourtTargetXs = { 1265f, 1245f, 1285f, 1230f, 1275f };

        public static readonly Color GoldAccentColor = new Color32(240, 182, 76, 255);
        public static readonly Color CyanFeedbackColor = new Color32(88, 226, 255, 255);
        public static readonly Color EmeraldSuccessColor = new Color32(62, 232, 162, 255);
        public static readonly Color AmberWarningColor = new Color32(255, 196, 72, 255);
        private static readonly Color ChecklistPendingIconBgColor = new Color32(32, 42, 58, 235);
        private static readonly Color ChecklistDoneIconBgColor = new Color32(240, 182, 76, 255);
        private static readonly Color ChecklistPendingIconTextColor = new Color32(204, 216, 232, 255);
        private static readonly Color ChecklistDoneIconTextColor = new Color32(18, 22, 28, 255);
        private static readonly Color ActiveTabBgColor = new Color32(240, 182, 76, 255);
        private static readonly Color InactiveTabBgColor = new Color32(25, 32, 44, 238);
        private static readonly Color ActiveTabTextColor = new Color32(18, 22, 28, 255);
        private static readonly Color InactiveTabTextColor = new Color32(214, 222, 235, 255);
        public static readonly Color PanelDarkGlassColor = new Color(0.045f, 0.058f, 0.082f, 0.90f);
        public static readonly Color FeedbackPillBgColor = new Color(0.055f, 0.075f, 0.105f, 0.92f);

        // Default prompt & feedback strings (baked into Scene Text objects by SpikeDedicatedCourtScenesBuilder)
        public const string TitleStage0Phase0 = "MÀN 1/3 • PHA 1/3 — ĐỠ BÓNG CƠ BẢN (100% THỂ LỰC)";
        public const string TitleStage0Phase1 = "MÀN 1/3 • PHA 2/3 — CẢNH BÁO THỂ LỰC THẤP & VỠ BÓNG";
        public const string TitleStage0Phase2 = "MÀN 1/3 • PHA 3/3 — CỨU BÓNG XA BẰNG TRƯỢT (0% VỠ BÓNG)";

        public const string InstrStage0Phase0 =
            "MÀN 1/3 — ĐỠ BÓNG CƠ BẢN: Di chuyển đón bóng và GIỮ nút ĐỠ BÓNG để vào tư thế thủ đỡ bóng bay từ sân đối phương sang.";
        public const string InstrStage0Phase1 =
            "CẢNH BÁO THỂ LỰC THẤP (<65%): Khi thể lực giảm, tốc độ chạy và độ nhảy giảm, thể lực càng thấp xác suất vỡ bóng văng ra ngoài khi giữ ĐỠ BÓNG càng cao! Hãy thử giữ ĐỠ BÓNG đỡ 2 cú đập khi đang kiệt sức.";
        public const string InstrStage0Phase2 =
            "CỨU BÓNG BẰNG TRƯỢT: Khi thể lực cạn hoặc bóng rơi xa, hãy hướng di chuyển về phía bóng và bấm TRƯỢT! Trượt lướt nhanh, tốn 0 thể lực và 0% bị vỡ bóng.";

        public const string TitleStage1Phase0 = "MÀN 2/3 • PHA 1/3 — QUỸ ĐẠO BỎ NHỎ (ĐẬP NHẸ)";
        public const string TitleStage1Phase1 = "MÀN 2/3 • PHA 2/3 — QUỸ ĐẠO CHỦ LỰC (ĐẬP VỪA)";
        public const string TitleStage1Phase2 = "MÀN 2/3 • PHA 3/3 — QUỸ ĐẠO CẮM GẮT (ĐẬP MẠNH)";

        public const string InstrStage1Phase0Select =
            "MÀN 2/3 — ĐẬP NHẸ (1/3): Giữ nút ĐẬP (0.22s) rồi kéo sang NHẸ. Sau đó đi bộ lại gần quả bóng đang đứng yên ở dưới thấp và đánh để xem quỹ đạo bỏ nhỏ!";
        public const string InstrStage1Phase0Ready =
            "Đã chọn NHẸ! Hãy đi bộ lại sát quả bóng đang đứng yên phía trước và bấm NHẸ!";
        public const string InstrStage1Phase1Select =
            "MÀN 2/3 — ĐẬP VỪA (2/3): Giữ nút ĐẬP (0.22s) rồi kéo sang VỪA. Đi bộ lại gần quả bóng đang đứng yên ở dưới thấp và đánh để xem quỹ đạo chủ lực!";
        public const string InstrStage1Phase1Ready =
            "Đã chọn VỪA! Hãy đi bộ lại sát quả bóng đang đứng yên phía trước và bấm VỪA!";
        public const string InstrStage1Phase2Select =
            "MÀN 2/3 — ĐẬP MẠNH (3/3): Giữ nút ĐẬP (0.22s) rồi kéo sang MẠNH. Đi bộ lại gần quả bóng đang đứng yên ở dưới thấp và đánh để xem quỹ đạo uy lực cực đại!";
        public const string InstrStage1Phase2Ready =
            "Đã chọn MẠNH! Hãy đi bộ lại sát quả bóng đang đứng yên phía trước và bấm MẠNH!";

        public const string TitleStage2Phase0 = "MÀN 3/3 • PHA 1/2 — NHẢY ĐẬP BÓNG TREO SÁT LƯỚI (CAMERA CỐ ĐỊNH)";
        public const string TitleStage2Phase1 = "MÀN 3/3 • PHA 2/2 — 5 QUẢ BÓNG TỪ PHÍA SAU & VÒNG TRÒN ĐIỂM NGỌT";

        public const string InstrStage2Phase0 =
            "MÀN 3/3 (PHA 1) — NHẢY ĐẬP SÁT LƯỚI (Camera Cố Định): Bóng được treo đứng yên trên cao gần lưới. Hãy đứng trước bóng, bấm NHẢY để bật nhảy và khi lên gần đỉnh nhảy (>=80%) bấm ĐẬP để đập bóng cắm qua lưới! (3 quả)";
        public const string InstrStage2Phase1 =
            "MÀN 3/3 (PHA 2) — ĐẬP 5 QUẢ BÓNG TỪ PHÍA SAU & VÒNG TRÒN ĐIỂM NGỌT: Quan sát vòng tròn vàng thu nhỏ dần trên cao! Bấm NHẢY khi vòng ngoài thu chạm vòng nét đứt để bật nhảy đúng nhịp, rồi bấm ĐẬP ngay khi bóng vào tâm vòng tròn!";

        public const string TitleCompleted = "🏆 HOÀN THÀNH KHÓA HUẤN LUYỆN 3 MÀN!";
        public const string InstrCompleted =
            "Chúc mừng! Bạn đã nắm vững Đỡ bóng & Quản lý Thể lực / Trượt, 3 Quỹ đạo Đập Nhẹ / Vừa / Mạnh, và Nhảy đập Điểm Ngọt trên lưới!";

        // Pre-allocated fallback feedback strings
        public const string FeedbackStage0CleanBump = "✓ Đỡ bóng chuẩn xác! Khi thể lực đầy, bóng dựng cao rất ổn định.";
        public const string FeedbackStage0HoldBumpTip = "Bạn cứ giữ chặt nút ĐỠ BÓNG liên tục để đón bóng nhé!";
        public const string FeedbackStage0MissedFloor = "Bóng đã chạm sàn — hệ thống phát lại quả này để bạn giữ ĐỠ BÓNG đón bóng nhé!";
        public const string FeedbackStage0Shanked = "⚡ BÓNG ĐÃ BỊ VỠ VĂNG RA BIÊN DO THỂ LỰC THẤP!";
        public const string FeedbackStage0LowStamHeld = "Đỡ được nhưng rất nguy hiểm khi thể lực thấp!";
        public const string FeedbackStage0SlideSuccess = "✓ TRƯỢT cứu bóng thành công! Lướt nhanh, tốn 0 thể lực và 0% bị vỡ bóng.";
        public const string FeedbackStage0NeedSlide = "Hãy hướng di chuyển về phía bóng và bấm nút TRƯỢT để bay người cứu bóng nhé!";

        public const string FeedbackStage1LightSuccess =
            "✓ ĐẬP NHẸ: Quỹ đạo vồng cao nhẹ, tốc độ chậm, bóng rơi sát ngay sau lưới — dùng để bỏ nhỏ lừa hàng chắn hoặc xử lý an toàn khi đứng thấp/xa lưới!";
        public const string FeedbackStage1MediumSuccess =
            "✓ ĐẬP VỪA: Quỹ đạo cân bằng hoàn hảo giữa tốc độ và độ vồng, bay sâu ổn định về cuối sân đối phương — đòn tấn công chủ lực an toàn nhất!";
        public const string FeedbackStage1StrongSuccess =
            "✓ ĐẬP MẠNH: Quỹ đạo thẳng căng, tốc độ cực đại cắm gắt xuống sân! Cực kỳ uy lực khi đập trên đỉnh nhảy gần lưới (nếu đứng quá thấp/xa sẽ dễ vướng lưới hoặc bay ra ngoài).";

        public const string FeedbackStage1RetryLight =
            "Hãy chuyển đúng chế độ NHẸ (giữ-kéo nút ĐẬP) rồi đánh lại quả bóng đứng yên nhé!";
        public const string FeedbackStage1RetryMedium =
            "Hãy chuyển đúng chế độ VỪA (giữ-kéo nút ĐẬP) rồi đánh lại quả bóng đứng yên nhé!";
        public const string FeedbackStage1RetryStrong =
            "Hãy chuyển đúng chế độ MẠNH (giữ-kéo nút ĐẬP) rồi đánh lại quả bóng đứng yên nhé!";

        public const string FeedbackStage2NetSmashSuccess =
            "✓ Nhảy đập trên cao qua lưới thành công! Bóng lập tức treo lại trên lưới với camera giữ yên để bạn luyện nhịp.";
        public const string FeedbackStage2NeedJumpSpike =
            "Hãy bấm NHẢY bật nhảy lên cao (>=80% đỉnh nhảy) rồi bấm ĐẬP để đập bóng cắm qua lưới nhé!";
        public const string FeedbackStage2HitNetRetry =
            "Bóng chưa vượt qua lưới — hãy lùi nhẹ trước bóng một chút, bật NHẢY lên cao rồi đập qua lưới!";
        public const string FeedbackStage2SweetSpotSuccess =
            "✓ Đập Điểm Ngọt qua lưới tuyệt đẹp! Nhịp NHẢY theo vòng nét đứt & ĐẬP ở tâm vòng vàng rất chuẩn.";
        public const string FeedbackStage2SweetSpotRetry =
            "Quan sát vòng tròn vàng thu nhỏ trên cao: bấm NHẢY khi vòng ngoài chạm vòng nét đứt, rồi bấm ĐẬP đưa bóng qua lưới nhé!";

        // English (EN) runtime fallback strings
        public const string TitleStage0Phase0En = "STAGE 1/3 • PHASE 1/3 — BASIC RECEIVE (100% STAMINA)";
        public const string TitleStage0Phase1En = "STAGE 1/3 • PHASE 2/3 — LOW STAMINA & SHANK WARNING";
        public const string TitleStage0Phase2En = "STAGE 1/3 • PHASE 3/3 — DIVING SAVE WITH SLIDE (0% SHANK)";

        public const string InstrStage0Phase0En =
            "STAGE 1/3 — BASIC RECEIVE: Move to the landing zone and HOLD the BUMP button to dig incoming balls high and steady.";
        public const string InstrStage0Phase1En =
            "LOW STAMINA WARNING (<65%): As stamina drops, move speed and jump height decrease, and holding BUMP against heavy spikes risks SHANKING out of bounds! Try receiving 2 spikes while exhausted.";
        public const string InstrStage0Phase2En =
            "DIVING SAVE WITH SLIDE: When stamina is low or the ball is far, move toward the ball and tap SLIDE! Diving is fast, costs 0 stamina, and has 0% shank risk.";

        public const string TitleStage1Phase0En = "STAGE 2/3 • PHASE 1/3 — SOFT FEINT ARC (SPIKE LIGHT)";
        public const string TitleStage1Phase1En = "STAGE 2/3 • PHASE 2/3 — BALANCED DRIVE (SPIKE MEDIUM)";
        public const string TitleStage1Phase2En = "STAGE 2/3 • PHASE 3/3 — POWER SMASH (SPIKE STRONG)";

        public const string InstrStage1Phase0SelectEn =
            "STAGE 2/3 — SPIKE LIGHT (1/3): Hold SPIKE (0.22s) and drag to LIGHT. Then walk up to the stationary low ball and hit it to observe the soft feint trajectory!";
        public const string InstrStage1Phase0ReadyEn =
            "SPIKE L selected! Step up to the stationary ball ahead and tap SPIKE L!";
        public const string InstrStage1Phase1SelectEn =
            "STAGE 2/3 — SPIKE MEDIUM (2/3): Hold SPIKE (0.22s) and drag to MED. Walk up to the stationary low ball and hit it to observe your core deep-court drive!";
        public const string InstrStage1Phase1ReadyEn =
            "SPIKE M selected! Step up to the stationary ball ahead and tap SPIKE M!";
        public const string InstrStage1Phase2SelectEn =
            "STAGE 2/3 — SPIKE STRONG (3/3): Hold SPIKE (0.22s) and drag to STRONG. Walk up to the stationary low ball and hit it to observe a maximum-power smash!";
        public const string InstrStage1Phase2ReadyEn =
            "SPIKE S selected! Step up to the stationary ball ahead and tap SPIKE S!";

        public const string TitleStage2Phase0En = "STAGE 3/3 • PHASE 1/2 — NET JUMP SPIKE (FIXED CAMERA)";
        public const string TitleStage2Phase1En = "STAGE 3/3 • PHASE 2/2 — 5 BACKCOURT TOSSES & SWEET-SPOT RING";

        public const string InstrStage2Phase0En =
            "STAGE 3/3 (PHASE 1) — NET JUMP SPIKE: The ball is suspended high near the net. Step onto the floor ring, tap JUMP to peak (>=80%), and tap SPIKE to smash over! (3 reps)";
        public const string InstrStage2Phase1En =
            "STAGE 3/3 (PHASE 2) — 5 BACKCOURT SWEET-SPOT TOSSES: Watch the shrinking gold ring overhead! Tap JUMP as the outer ring touches the dashed ring, then tap SPIKE in the bullseye!";

        public const string TitleCompletedViShort = "🏆 HOÀN THÀNH HUẤN LUYỆN!";
        public const string TitleCompletedEn = "🏆 TUTORIAL COMPLETE!";
        public const string InstrCompletedViShort =
            "Chúc mừng! Bạn đã làm chủ Đỡ bóng & Slide,\n3 Quỹ đạo Spike và Nhảy đập Điểm Ngọt trên lưới!";
        public const string InstrCompletedEn =
            "Great job! You mastered Bump & Slide defense,\nall 3 Spike arcs, and Sweet-Spot aerial smashes!";

        public const string FeedbackStage0CleanBumpEn = "✓ Clean receive! Full stamina pops the ball high and steady.";
        public const string FeedbackStage0HoldBumpTipEn = "Keep HOLDING the BUMP button steadily until contact!";
        public const string FeedbackStage0MissedFloorEn = "Ball hit the floor — replaying this toss so you can HOLD BUMP!";
        public const string FeedbackStage0ShankedEn = "⚡ SHANKED OUT OF BOUNDS DUE TO LOW STAMINA!";
        public const string FeedbackStage0LowStamHeldEn = "Saved it, but low stamina carries a high shank risk!";
        public const string FeedbackStage0SlideSuccessEn = "✓ Perfect SLIDE save! 0 stamina cost and 0% shank risk.";
        public const string FeedbackStage0NeedSlideEn = "Move toward the ball and tap SLIDE for a diving save!";

        public const string FeedbackStage1LightSuccessEn =
            "✓ SPIKE LIGHT: Soft feint arc dropping right over the net — ideal for beating blocks or safe low-contact plays!";
        public const string FeedbackStage1MediumSuccessEn =
            "✓ SPIKE MEDIUM: Balanced speed and arc driving deep into the backcourt — your most reliable main attack!";
        public const string FeedbackStage1StrongSuccessEn =
            "✓ SPIKE STRONG: Razor-sharp, maximum-speed smash to the floor! Devastating at peak jump near the net.";

        public const string FeedbackStage1RetryLightEn =
            "Switch to SPIKE LIGHT first (hold-drag SPIKE) and hit the stationary ball again!";
        public const string FeedbackStage1RetryMediumEn =
            "Switch to SPIKE MEDIUM first (hold-drag SPIKE) and hit the stationary ball again!";
        public const string FeedbackStage1RetryStrongEn =
            "Switch to SPIKE STRONG first (hold-drag SPIKE) and hit the stationary ball again!";

        public const string FeedbackStage2NetSmashSuccessEn =
            "✓ Clean peak jump spike over the net! The ball resets overhead so you can practice your timing.";
        public const string FeedbackStage2NeedJumpSpikeEn =
            "Tap JUMP to reach >=80% peak jump height, then tap SPIKE to smash over the net!";
        public const string FeedbackStage2HitNetRetryEn =
            "Blocked by the net — jump from the floor ring and strike at peak height!";
        public const string FeedbackStage2SweetSpotSuccessEn =
            "✓ Perfect Sweet-Spot smash over the net! Spot-on JUMP timing and bullseye SPIKE.";
        public const string FeedbackStage2SweetSpotRetryEn =
            "Watch the shrinking gold ring: tap JUMP when the outer ring meets the dashed ring, then SPIKE over the net!";

        // Zero-GC prebuilt progress lookup tables [completed 0..5, required 0..5]
        private static readonly string[,] PrebuiltProgressLabels = BuildProgressLookupTable(isEnglish: false);
        private static readonly string[,] PrebuiltProgressLabelsEn = BuildProgressLookupTable(isEnglish: true);
        private static readonly string[,] PrebuiltChecklistCounters = BuildChecklistCounterLookupTable();

        public static SpikeInteractiveTutorialDirector Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticSingleton()
        {
            Instance = null;
        }

        [Header("Dedicated Tutorial Scene Configuration")]
        [SerializeField] private bool autoStartForDedicatedTutorialScene = false;
        [SerializeField, Range(0, 2)] private int dedicatedSceneStageIndex = 0;
        [SerializeField] private bool transitionAcrossDedicatedTutorialScenes = true;

        [Header("World-Space Hollow-Line Contour & Floor Ring Guides")]
        [SerializeField] private TutorialCourtVisualGuides courtVisualGuides;

        [Header("4-Layer Video-Authentic Scene-Baked Tutorial UI")]
        [SerializeField] private Canvas overlayCanvas;
        [SerializeField] private Button skipButton;
        [SerializeField] private GameObject highlightRingGo;
        [SerializeField] private RectTransform highlightRingRect;
        [SerializeField] private Image highlightRingImage;
        [SerializeField] private TutorialPhaseIntroRefs[] scenePhaseIntros;
        [SerializeField] private TutorialChecklistItemRefs[] sceneChecklistItems;
        [SerializeField] private TutorialContextualPromptsRefs sceneContextualPrompts;
        [SerializeField] private GameObject microToastRootGo;
        [SerializeField] private TutorialSceneFeedbackTexts sceneFeedbackTexts;

        [Header("Legacy / Runtime-Fallback UI References")]
        [SerializeField] private GameObject topBannerRootGo;
        [SerializeField] private Text titleLabel;
        [SerializeField] private Text instructionLabel;
        [SerializeField] private Text progressBadgeLabel;
        [SerializeField] private GameObject feedbackPillGo;
        [SerializeField] private Text feedbackLabel;
        [SerializeField] private GameObject completionCardRootGo;
        [SerializeField] private Button replayStage1Button;
        [SerializeField] private Button finishAndExitButton;
        [SerializeField] private TutorialPhaseScenePrompt[] scenePhasePrompts;

        public bool AutoStartForDedicatedTutorialScene
        {
            get => autoStartForDedicatedTutorialScene;
            set => autoStartForDedicatedTutorialScene = value;
        }

        public int DedicatedSceneStageIndex
        {
            get => Mathf.Clamp(dedicatedSceneStageIndex, 0, StageCount - 1);
            set => dedicatedSceneStageIndex = Mathf.Clamp(value, 0, StageCount - 1);
        }

        public bool TransitionAcrossDedicatedTutorialScenes
        {
            get => transitionAcrossDedicatedTutorialScenes;
            set => transitionAcrossDedicatedTutorialScenes = value;
        }

        public TutorialCourtVisualGuides CourtVisualGuides => courtVisualGuides;
        public Canvas OverlayCanvas => overlayCanvas;
        public TutorialPhaseIntroRefs[] ScenePhaseIntros => scenePhaseIntros;
        public TutorialChecklistItemRefs[] SceneChecklistItems => sceneChecklistItems;
        public TutorialContextualPromptsRefs SceneContextualPrompts => sceneContextualPrompts;
        public GameObject MicroToastRootGo => microToastRootGo;
        public TutorialPhaseScenePrompt[] ScenePhasePrompts => scenePhasePrompts;
        public TutorialSceneFeedbackTexts SceneFeedbackTexts => sceneFeedbackTexts;

        public bool IsActive { get; private set; }
        public bool IsTutorialCompleted { get; private set; }
        public int CurrentStageIndex { get; private set; }
        public int CurrentPhaseIndex { get; private set; }
        public int CompletedRepsInPhase { get; private set; }
        public int RequiredRepsInPhase { get; private set; }
        public string CurrentTitleText { get; private set; } = string.Empty;
        public string CurrentInstructionText { get; private set; } = string.Empty;
        public string CurrentFeedbackText { get; private set; } = string.Empty;
        public int ActiveHighlightControlId => activeHighlightControlId;

        // Cached runtime dependencies (resolved once on setup, never in OnTick / LateUpdate)
        private SpikeSimulationManager simManager;
        private SimulationDataTable dataTable;
        private SpikeInputAdapter inputAdapter;
        private CameraFollow cameraFollow;
        private Camera cachedWorldCamera;
        private BallFeedbackPresenter ballFeedbackPresenter;
        private bool simManagerSearchAttempted;
        private bool inputAdapterSearchAttempted;
        private bool cameraFollowSearchAttempted;
        private bool savedBallPresenterTargetRingFlag;
        private bool hasSavedBallPresenterTargetRingFlag;

        // Pre-phase Dialogue -> Spotlight intro state machine (active only in live human Play Mode)
        private enum PrePhaseIntroState
        {
            None = 0,
            Dialogue = 1,
            Spotlight = 2
        }

        private PrePhaseIntroState activeIntroState = PrePhaseIntroState.None;
        private int activeIntroPhaseIndex = -1;
        private float spotlightRemainingUnscaledSec;
        private int lastDisplayedSpotlightDigit = -1;

        // Micro-toast timer & contextual prompt state
        private float microToastRemainingUnscaledSec;
        private TutorialActionPromptKind activeActionPromptKind = TutorialActionPromptKind.None;
        private TutorialWorldKeyTagKind activeWorldTagKind = TutorialWorldKeyTagKind.None;
        private Vector3 activeWorldTagWorldPos;

        // Tick-driven state machine fields
        private int activeHighlightControlId = NoHighlightControlId;
        private int repActiveTicks;
        private int postStrikeElapsedTicks;
        private bool waitingPostSuccessAdvance;
        private int postSuccessDelayTicks;
        private bool waitingRetryRespawn;
        private int retryRespawnDelayTicks;
        private bool repCountedForCurrentBall;
        private bool stationaryBallHasMovedThisAttempt;
        private bool currentAttemptHadValidSpikeContact;
        private bool wasHoldingBumpPrevTick;
        private bool showedEarlyBumpReleaseTipThisRep;
        private float activeStationaryBallSimX;
        private float activeStationaryBallSimY;
        private float stage2MaxLiftPx;
        private float stage2HighNetBallSimY;
        private float stage2BackcourtApexCSimY;
        private SpikeAction lastObservedDedicatedSpikeAction = (SpikeAction)(-1);

        // Runtime-fallback-only uGUI references
        private bool createdOverlayAtRuntime;
        private RectTransform overlayCanvasRect;
        private readonly Button[] stageTabButtons = new Button[StageCount];
        private readonly Image[] stageTabBackgrounds = new Image[StageCount];
        private readonly Text[] stageTabLabels = new Text[StageCount];
        private Button exitButton;
        private Texture2D proceduralRingTexture;
        private Sprite proceduralRingSprite;
        private SpikeSettingsService subscribedSettingsService;

        public void AssignBakedFourLayerTutorialReferences(
            TutorialCourtVisualGuides bakedCourtVisualGuides,
            Canvas bakedCanvas,
            Button bakedSkipButton,
            GameObject bakedHighlightRingGo,
            RectTransform bakedHighlightRingRect,
            Image bakedHighlightRingImage,
            TutorialPhaseIntroRefs[] bakedPhaseIntros,
            TutorialChecklistItemRefs[] bakedChecklistItems,
            TutorialContextualPromptsRefs bakedContextualPrompts,
            GameObject bakedMicroToastRootGo,
            TutorialSceneFeedbackTexts bakedFeedbackTexts,
            GameObject bakedCompletionCardRootGo = null,
            Button bakedReplayStage1Button = null,
            Button bakedFinishAndExitButton = null)
        {
            courtVisualGuides = bakedCourtVisualGuides;
            overlayCanvas = bakedCanvas;
            skipButton = bakedSkipButton;
            highlightRingGo = bakedHighlightRingGo;
            highlightRingRect = bakedHighlightRingRect;
            highlightRingImage = bakedHighlightRingImage;
            scenePhaseIntros = bakedPhaseIntros;
            sceneChecklistItems = bakedChecklistItems;
            sceneContextualPrompts = bakedContextualPrompts;
            microToastRootGo = bakedMicroToastRootGo;
            sceneFeedbackTexts = bakedFeedbackTexts;

            topBannerRootGo = null;
            titleLabel = null;
            instructionLabel = null;
            progressBadgeLabel = null;
            feedbackPillGo = null;
            feedbackLabel = null;
            completionCardRootGo = bakedCompletionCardRootGo;
            replayStage1Button = bakedReplayStage1Button;
            finishAndExitButton = bakedFinishAndExitButton;
            scenePhasePrompts = null;
            createdOverlayAtRuntime = false;
        }

        public void AssignBakedSceneUiReferences(
            Canvas bakedCanvas,
            GameObject bakedTopBannerRoot,
            Text bakedProgressBadgeLabel,
            Button bakedSkipButton,
            GameObject bakedFeedbackPillGo,
            Text bakedFeedbackLabel,
            GameObject bakedHighlightRingGo,
            RectTransform bakedHighlightRingRect,
            Image bakedHighlightRingImage,
            TutorialPhaseScenePrompt[] bakedPhasePrompts,
            TutorialSceneFeedbackTexts bakedFeedbackTexts,
            Text optionalLegacyTitleLabel = null,
            Text optionalLegacyInstructionLabel = null,
            GameObject optionalCompletionCardRoot = null)
        {
            overlayCanvas = bakedCanvas;
            topBannerRootGo = bakedTopBannerRoot;
            titleLabel = optionalLegacyTitleLabel;
            instructionLabel = optionalLegacyInstructionLabel;
            progressBadgeLabel = bakedProgressBadgeLabel;
            skipButton = bakedSkipButton;
            feedbackPillGo = bakedFeedbackPillGo;
            feedbackLabel = bakedFeedbackLabel;
            highlightRingGo = bakedHighlightRingGo;
            highlightRingRect = bakedHighlightRingRect;
            highlightRingImage = bakedHighlightRingImage;
            completionCardRootGo = optionalCompletionCardRoot;
            scenePhasePrompts = bakedPhasePrompts;
            sceneFeedbackTexts = bakedFeedbackTexts;
            createdOverlayAtRuntime = false;
        }

        private void Awake()
        {
            Instance = this;
        }

        private void OnDisable()
        {
            UnsubscribeLanguageChanged();
            if (IsActive)
            {
                EndTutorial(restoreNormalMatch: false);
            }
        }

        private void OnDestroy()
        {
            UnsubscribeLanguageChanged();
            UnsubscribeTick();
            ClearTutorialSkillButtonFocusMask();
            ForceRestoreNativeAndCameraState();
            if (proceduralRingSprite != null)
            {
                Destroy(proceduralRingSprite);
                proceduralRingSprite = null;
            }
            if (proceduralRingTexture != null)
            {
                Destroy(proceduralRingTexture);
                proceduralRingTexture = null;
            }
            if (createdOverlayAtRuntime && overlayCanvas != null)
            {
                Destroy(overlayCanvas.gameObject);
                overlayCanvas = null;
            }
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private Text runtimeSpikeHintPillText;
        private RectTransform runtimeSpikeHintPillRoot;
        private CanvasGroup cachedActionButtonsDimGroup;
        private bool wasActionButtonsDimmedByIntro;

        public void BeginTutorial(int initialStageIndex = 0)
        {
            Instance = this;
            simManagerSearchAttempted = false;
            inputAdapterSearchAttempted = false;
            cameraFollowSearchAttempted = false;
            CacheDependenciesOnce();
            EnsureOverlayUiBuilt();
            RefreshAllOverlayLocalizedTexts();

            UnsubscribeTick();
            UnsubscribeLanguageChanged();
            IsTutorialCompleted = false;
            IsActive = false;
            activeIntroState = PrePhaseIntroState.None;

            if (simManager != null)
            {
                simManager.ResetMatch();
            }
            else
            {
                SpikeNativeBridge.Sim_Reset();
                if (dataTable == null) dataTable = SimulationDataTable.Instance;
                dataTable?.ResetTable();
            }

            IsActive = true;
            SubscribeLanguageChanged();

            if (overlayCanvas != null)
            {
                overlayCanvas.gameObject.SetActive(true);
            }
            if (courtVisualGuides != null && !courtVisualGuides.gameObject.activeSelf)
            {
                courtVisualGuides.gameObject.SetActive(true);
            }
            if (completionCardRootGo != null)
            {
                completionCardRootGo.SetActive(false);
            }
            if (topBannerRootGo != null)
            {
                topBannerRootGo.SetActive(true);
            }

            HideAllPhaseIntroPanels();
            HideMicroToastImmediate();

            if (simManager != null)
            {
                simManager.OnTick += HandleSimulationTick;
            }

            JumpToStage(Mathf.Clamp(initialStageIndex, 0, StageCount - 1));
        }

        public void EndTutorial(bool restoreNormalMatch = true)
        {
            bool wasActive = IsActive;
            IsActive = false;
            activeHighlightControlId = NoHighlightControlId;
            activeIntroState = PrePhaseIntroState.None;
            waitingPostSuccessAdvance = false;
            waitingRetryRespawn = false;

            UnsubscribeLanguageChanged();
            UnsubscribeTick();
            ClearTutorialSkillButtonFocusMask();
            ForceRestoreNativeAndCameraState();
            SyncTutorialActionButtonsDimming(false);
            HideAllPhaseIntroPanels();
            SetContextualPrompt(TutorialActionPromptKind.None, TutorialWorldKeyTagKind.None, Vector3.zero);
            HideMicroToastImmediate();

            if (courtVisualGuides != null)
            {
                courtVisualGuides.SetGuideTarget(false, 0f, FloorSimY, TutorialGhostPose.StandReady, 0f, showFloorRing: false);
            }
            if (highlightRingGo != null && highlightRingGo.activeSelf)
            {
                highlightRingGo.SetActive(false);
            }
            if (completionCardRootGo != null && completionCardRootGo.activeSelf)
            {
                completionCardRootGo.SetActive(false);
            }
            if (overlayCanvas != null && overlayCanvas.gameObject.activeSelf)
            {
                overlayCanvas.gameObject.SetActive(false);
            }

            if (restoreNormalMatch && wasActive && simManager != null && simManager.State == SpikeSimulationManager.RunState.Running)
            {
                simManager.ResetMatch();
                simManager.StepOnce();
            }
        }

        public void JumpToStage(int stageIndex)
        {
            if (!IsActive)
            {
                BeginTutorial(stageIndex);
                return;
            }

            IsTutorialCompleted = false;
            activeIntroState = PrePhaseIntroState.None;
            HideAllPhaseIntroPanels();

            if (completionCardRootGo != null && completionCardRootGo.activeSelf)
            {
                completionCardRootGo.SetActive(false);
            }
            if (topBannerRootGo != null && !topBannerRootGo.activeSelf)
            {
                topBannerRootGo.SetActive(true);
            }

            int clampedStage = Mathf.Clamp(stageIndex, 0, StageCount - 1);
            CurrentStageIndex = clampedStage;
            HideMicroToastImmediate();
            SetLegacyFeedback(string.Empty, CyanFeedbackColor);

            switch (clampedStage)
            {
                case 0:
                    EnterStage0();
                    break;
                case 1:
                    EnterStage1();
                    break;
                default:
                    EnterStage2();
                    break;
            }

            RefreshStageTabVisuals();
            RefreshProgressLabel();
        }

        public void SkipCurrentPhaseOrStage()
        {
            if (!IsActive) return;

            if (IsTutorialCompleted)
            {
                HandleFinishAndExitClicked();
                return;
            }

            if (activeIntroState != PrePhaseIntroState.None)
            {
                activeIntroState = PrePhaseIntroState.None;
                HideAllPhaseIntroPanels();
            }

            Network.Tracking.GameTrackingManager.NotifyTutorialSkip(
                $"stage_tut_0{CurrentStageIndex + 1}",
                $"T{CurrentStageIndex + 1}_{CurrentPhaseIndex + 1}",
                CurrentPhaseIndex + 1);
            AdvanceToNextPhaseOrComplete();
        }

        public void AdvancePrePhaseDialogueToSpotlight()
        {
            if (!IsActive || activeIntroState != PrePhaseIntroState.Dialogue)
            {
                return;
            }

            EnterSpotlightIntroStep(activeIntroPhaseIndex);
        }

        public void SkipPrePhaseSpotlightImmediate()
        {
            if (!IsActive || activeIntroState == PrePhaseIntroState.None)
            {
                return;
            }

            FinishPrePhaseIntroAndLaunchRep0();
        }

        private static int ResolvePhaseTargetHighlightControlId(int stageIndex, int phaseIndex)
        {
            if (stageIndex == 0)
            {
                return phaseIndex >= 2 ? SpikeInputAdapter.UiSlide : SpikeInputAdapter.UiBump;
            }
            if (stageIndex == 1)
            {
                return SpikeInputAdapter.UiDedicatedSpike;
            }
            return SpikeInputAdapter.UiJump;
        }

        private void SyncTutorialSkillButtonFocusMask()
        {
            if (!IsActive || IsTutorialCompleted)
            {
                ClearTutorialSkillButtonFocusMask();
                return;
            }

            int highlightId = activeHighlightControlId > 0
                ? activeHighlightControlId
                : ResolvePhaseTargetHighlightControlId(CurrentStageIndex, CurrentPhaseIndex);
            int allowedMask = ComputeAllowedButtonMaskForHighlight(highlightId, CurrentStageIndex);
            ApplyTutorialAllowedMaskToControllers(allowedMask);
        }

        private static int ComputeAllowedButtonMaskForHighlight(int highlightControlId, int stageIndex = -1)
        {
            // Tutorial Stage 3 (Màn 3: Jump & Spike, stageIndex == 2):
            // Never lock Jump or Spike buttons so the player can seamlessly Jump + Spike (and switch Light/Medium/Strong)!
            if (stageIndex == 2)
            {
                return (1 << SpikeInputAdapter.UiJump) |
                       (1 << SpikeInputAdapter.UiDedicatedSpike) |
                       (1 << SpikeInputAdapter.UiSpikeLight) |
                       (1 << SpikeInputAdapter.UiSpikeMedium) |
                       (1 << SpikeInputAdapter.UiSpikeStrong);
            }

            switch (highlightControlId)
            {
                case SpikeInputAdapter.UiBump:
                    return 1 << SpikeInputAdapter.UiBump;
                case SpikeInputAdapter.UiSlide:
                    return 1 << SpikeInputAdapter.UiSlide;
                case SpikeInputAdapter.UiServe:
                    return 1 << SpikeInputAdapter.UiServe;
                case SpikeInputAdapter.UiJump:
                    return 1 << SpikeInputAdapter.UiJump;
                case SpikeInputAdapter.UiDedicatedSpike:
                case SpikeInputAdapter.UiSpikeLight:
                case SpikeInputAdapter.UiSpikeMedium:
                case SpikeInputAdapter.UiSpikeStrong:
                    return (1 << SpikeInputAdapter.UiDedicatedSpike) |
                           (1 << SpikeInputAdapter.UiSpikeLight) |
                           (1 << SpikeInputAdapter.UiSpikeMedium) |
                           (1 << SpikeInputAdapter.UiSpikeStrong);
                default:
                    return ActionButtonLayoutController.AllTutorialButtonsAllowedMask;
            }
        }

        private void ApplyTutorialAllowedMaskToControllers(int allowedMask)
        {
            if (ActionButtonLayoutController.Instance != null)
            {
                ActionButtonLayoutController.Instance.SetTutorialAllowedButtonMask(allowedMask);
            }
            if (inputAdapter != null)
            {
                inputAdapter.SetTutorialAllowedUiButtonMask(allowedMask);
            }
        }

        private void ClearTutorialSkillButtonFocusMask()
        {
            ApplyTutorialAllowedMaskToControllers(ActionButtonLayoutController.AllTutorialButtonsAllowedMask);
        }

        private void HandleSkipPhaseUiButtonClicked()
        {
            if (!IsActive) return;
            if (activeIntroState != PrePhaseIntroState.None)
            {
                FinishPrePhaseIntroAndLaunchRep0();
                return;
            }
            SkipCurrentPhaseOrStage();
        }

        private void LateUpdate()
        {
            if (!IsActive)
            {
                return;
            }

            UpdatePrePhaseIntroPresentation();
            SyncTutorialActionButtonsDimming(activeIntroState != PrePhaseIntroState.None);
            SyncTutorialSkillButtonFocusMask();
            UpdateTutorialOverlaySafeArea();
            UpdateMicroToastTimer();
            UpdateWorldFloatingKeyTagPosition();
            UpdateControlHighlightRing();
        }

        private void UpdatePrePhaseIntroPresentation()
        {
            if (activeIntroState == PrePhaseIntroState.None)
            {
                return;
            }

            if (activeIntroState == PrePhaseIntroState.Dialogue)
            {
                if (Input.GetKeyDown(KeyCode.Space) ||
                    Input.GetKeyDown(KeyCode.Return) ||
                    Input.GetKeyDown(KeyCode.KeypadEnter))
                {
                    EnterSpotlightIntroStep(activeIntroPhaseIndex);
                }
                return;
            }

            if (activeIntroState == PrePhaseIntroState.Spotlight)
            {
                if (Input.GetKeyDown(KeyCode.Space) ||
                    Input.GetKeyDown(KeyCode.Return) ||
                    Input.GetKeyDown(KeyCode.KeypadEnter))
                {
                    FinishPrePhaseIntroAndLaunchRep0();
                    return;
                }

                spotlightRemainingUnscaledSec -= Time.unscaledDeltaTime;
                if (spotlightRemainingUnscaledSec <= 0f)
                {
                    FinishPrePhaseIntroAndLaunchRep0();
                    return;
                }

                if (scenePhaseIntros != null &&
                    activeIntroPhaseIndex >= 0 &&
                    activeIntroPhaseIndex < scenePhaseIntros.Length)
                {
                    TutorialPhaseIntroRefs intro = scenePhaseIntros[activeIntroPhaseIndex];
                    if (intro.countdownRingFill != null)
                    {
                        intro.countdownRingFill.fillAmount = Mathf.Clamp01(spotlightRemainingUnscaledSec / SpotlightDurationSeconds);
                    }
                    if (intro.countdownNumberText != null)
                    {
                        int digit = spotlightRemainingUnscaledSec > 1.0f ? 2 : 1;
                        if (digit != lastDisplayedSpotlightDigit)
                        {
                            lastDisplayedSpotlightDigit = digit;
                            intro.countdownNumberText.text = digit == 2 ? SpotlightDigit2 : SpotlightDigit1;
                        }
                    }
                }
            }
        }

        private void UpdateMicroToastTimer()
        {
            if (microToastRootGo == null || !microToastRootGo.activeSelf)
            {
                return;
            }

            microToastRemainingUnscaledSec -= Time.unscaledDeltaTime;
            if (microToastRemainingUnscaledSec <= 0f)
            {
                microToastRootGo.SetActive(false);
            }
        }

        private void UpdateWorldFloatingKeyTagPosition()
        {
            RectTransform tagRt = sceneContextualPrompts.worldTagRoot;
            if (tagRt == null)
            {
                return;
            }

            bool shouldShow = !IsTutorialCompleted &&
                              activeIntroState == PrePhaseIntroState.None &&
                              activeWorldTagKind != TutorialWorldKeyTagKind.None;

            if (!shouldShow)
            {
                if (tagRt.gameObject.activeSelf)
                {
                    tagRt.gameObject.SetActive(false);
                }
                return;
            }

            if (cachedWorldCamera == null)
            {
                cachedWorldCamera = cameraFollow != null ? cameraFollow.GetComponent<Camera>() : Camera.main;
                if (cachedWorldCamera == null)
                {
                    return;
                }
            }

            Vector3 screenPt = cachedWorldCamera.WorldToScreenPoint(activeWorldTagWorldPos);
            if (screenPt.z <= 0f)
            {
                if (tagRt.gameObject.activeSelf)
                {
                    tagRt.gameObject.SetActive(false);
                }
                return;
            }

            if (!tagRt.gameObject.activeSelf)
            {
                tagRt.gameObject.SetActive(true);
            }

            float scaleFactor = overlayCanvas != null && overlayCanvas.scaleFactor > 0.001f
                ? overlayCanvas.scaleFactor
                : 1f;
            float invScale = 1f / scaleFactor;
            float bobY = Mathf.Sin(Time.unscaledTime * WorldTagBobFrequency) * WorldTagBobAmplitudeCanvasPx;

            float tagLiftCanvasPx = activeWorldTagKind == TutorialWorldKeyTagKind.Spike ? 94f : 72f;
            float canvasX = Mathf.Clamp(screenPt.x * invScale, 90f, (Screen.width * invScale) - 90f);
            float canvasY = Mathf.Clamp(screenPt.y * invScale + tagLiftCanvasPx + bobY, 80f, (Screen.height * invScale) - 110f);
            tagRt.anchoredPosition = new Vector2(canvasX, canvasY);
        }

        private void UpdateControlHighlightRing()
        {
            if (highlightRingGo == null || highlightRingRect == null || highlightRingImage == null)
            {
                return;
            }

            if (IsTutorialCompleted || activeIntroState != PrePhaseIntroState.None || activeHighlightControlId <= 0)
            {
                if (highlightRingGo.activeSelf)
                {
                    highlightRingGo.SetActive(false);
                }
                if (runtimeSpikeHintPillRoot != null && runtimeSpikeHintPillRoot.gameObject.activeSelf)
                {
                    runtimeSpikeHintPillRoot.gameObject.SetActive(false);
                }
                return;
            }

            ActionButtonLayoutController layout = ActionButtonLayoutController.Instance;
            if (layout == null || !layout.TryGetControlScreenRect(activeHighlightControlId, out Rect guiRect))
            {
                if (highlightRingGo.activeSelf)
                {
                    highlightRingGo.SetActive(false);
                }
                if (runtimeSpikeHintPillRoot != null && runtimeSpikeHintPillRoot.gameObject.activeSelf)
                {
                    runtimeSpikeHintPillRoot.gameObject.SetActive(false);
                }
                return;
            }

            if (!highlightRingGo.activeSelf)
            {
                highlightRingGo.SetActive(true);
            }

            float scaleFactor = overlayCanvas != null && overlayCanvas.scaleFactor > 0.001f
                ? overlayCanvas.scaleFactor
                : 1f;
            float invScale = 1f / scaleFactor;

            float screenCenterX = guiRect.x + guiRect.width * 0.5f;
            float screenCenterY = Screen.height - (guiRect.y + guiRect.height * 0.5f);

            highlightRingRect.anchoredPosition = new Vector2(screenCenterX * invScale, screenCenterY * invScale);
            highlightRingRect.sizeDelta = new Vector2(
                guiRect.width * invScale + HighlightPaddingCanvasPx,
                guiRect.height * invScale + HighlightPaddingCanvasPx);

            float wave = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * HighlightPulseFrequency);
            float pulseScale = 1f + HighlightPulseScaleAmplitude * wave;
            Color ringTint = GoldAccentColor;
            float ringAlpha = Mathf.Lerp(0.52f, 0.98f, wave);

            bool showHintPill = false;
            string hintText = string.Empty;
            Color hintTextColor = GoldAccentColor;

            if (activeHighlightControlId == SpikeInputAdapter.UiDedicatedSpike)
            {
                bool isEn = IsEnglishSelected();
                if (CurrentStageIndex == 1)
                {
                    showHintPill = true;
                    hintText = isEn
                        ? "HOLD & DRAG:  ↖ LIGHT  ·  ↑ MED  ·  ↗ STRONG"
                        : "GIỮ & KÉO:  ↖ NHẸ  ·  ↑ VỪA  ·  ↗ MẠNH";
                    hintTextColor = GoldAccentColor;
                }
                else if (CurrentStageIndex == 2 &&
                         dataTable != null &&
                         dataTable.TryGetEntity(SimulationDataTable.ENTITY_PLAYER, out SimulationEntityRecord plRec) &&
                         plRec.airborneState != SimAirborneState.Grounded)
                {
                    float liftRatio = (plRec.posY - FloorSimY) / Mathf.Max(1f, stage2MaxLiftPx);
                    bool apexReady = liftRatio >= 0.78f;
                    showHintPill = true;
                    if (apexReady)
                    {
                        ringTint = EmeraldSuccessColor;
                        ringAlpha = 0.98f;
                        pulseScale *= 1.07f;
                        hintText = isEn ? "80% APEX — SPIKE NOW!" : "ĐẠT 80% ĐỈNH NHẢY — ĐẬP NGAY!";
                        hintTextColor = EmeraldSuccessColor;
                    }
                    else
                    {
                        ringTint = new Color(0.82f, 0.85f, 0.90f, 1f);
                        ringAlpha = 0.36f;
                        hintText = isEn ? "↑ RISING TO 80% APEX..." : "↑ CHỜ ĐẠT 80% ĐỈNH NHẢY...";
                        hintTextColor = new Color(0.84f, 0.88f, 0.94f, 0.95f);
                    }
                }
            }

            highlightRingRect.localScale = new Vector3(pulseScale, pulseScale, 1f);
            highlightRingImage.color = new Color(ringTint.r, ringTint.g, ringTint.b, ringAlpha);
            UpdateSpikeContextualHintPill(
                showHintPill,
                hintText,
                hintTextColor,
                highlightRingRect.anchoredPosition,
                highlightRingRect.sizeDelta.y * 0.5f,
                invScale);
        }

        private void HandleSimulationTick(SpikeSimulationManager.TickRecord rec)
        {
            if (!IsActive || !rec.committed || IsTutorialCompleted)
            {
                return;
            }

            if (activeIntroState != PrePhaseIntroState.None)
            {
                return;
            }

            if (dataTable == null)
            {
                dataTable = simManager != null ? simManager.DataTable : SimulationDataTable.Instance;
                if (dataTable == null || !dataTable.IsInitialized) return;
            }

            if (waitingPostSuccessAdvance)
            {
                postSuccessDelayTicks--;
                if (postSuccessDelayTicks <= 0)
                {
                    waitingPostSuccessAdvance = false;
                    if (CompletedRepsInPhase >= RequiredRepsInPhase)
                    {
                        AdvanceToNextPhaseOrComplete();
                    }
                    else
                    {
                        SpawnCurrentPhaseRep(isInitialPhaseEntry: false);
                    }
                }
                return;
            }

            if (waitingRetryRespawn)
            {
                retryRespawnDelayTicks--;
                if (retryRespawnDelayTicks <= 0)
                {
                    waitingRetryRespawn = false;
                    SpawnCurrentPhaseRep(isInitialPhaseEntry: false);
                }
                return;
            }

            if (!dataTable.TryGetEntity(SimulationDataTable.ENTITY_BALL, out SimulationEntityRecord ball) ||
                !dataTable.TryGetEntity(SimulationDataTable.ENTITY_PLAYER, out SimulationEntityRecord player))
            {
                return;
            }

            SimulationMatchRecord match = dataTable.MatchRecord;
            repActiveTicks++;

            switch (CurrentStageIndex)
            {
                case 0:
                    EvaluateStage0Tick(in match, in ball, in player);
                    break;
                case 1:
                    EvaluateStage1Tick(in match, in ball, in player);
                    break;
                case 2:
                    EvaluateStage2Tick(in match, in ball, in player);
                    break;
            }
        }

        // =====================================================================
        // STAGE 0 — BUMP, LOW-STAMINA SHANK & SLIDE
        // =====================================================================
        private void EnterStage0()
        {
            SpikeNativeBridge.SetTutorialMode(true, disableBot: true, freezeScoreAndAutoReset: true);
            SpikeNativeBridge.TrySetCharacterStats(
                PlayerEntityId,
                Stage0PlayerAtk,
                Stage0PlayerDef,
                Stage0PlayerSpd,
                Stage0PlayerJmp);
            RestoreNonStage2SpikeAssistSetting();
            if (cameraFollow != null)
            {
                cameraFollow.ClearFixedCameraOverride();
            }
            SpikeNativeBridge.TrySetEntityPosition(OpponentEntityId, Stage0BotFeederSimX, FloorSimY);

            EnterPhase(phaseIndex: 0, requiredReps: 2);
        }

        private void PrepareStage0CourtPreviewBeforeIntro(int phaseIndex)
        {
            SpikeNativeBridge.SetTutorialMode(true, disableBot: true, freezeScoreAndAutoReset: true);
            SpikeNativeBridge.TrySetEntityPosition(OpponentEntityId, Stage0BotFeederSimX, FloorSimY);
            SpikeNativeBridge.TrySetTutorialBallStationary(Stage0BotFeederSimX, Stage0PhaseAStartSimY, touchTeam: 1);

            if (phaseIndex == 0)
            {
                SpikeNativeBridge.TrySetCharacterStaminaPercent(PlayerEntityId, 100f);
                SpikeNativeBridge.TrySetEntityPosition(PlayerEntityId, Stage0DefaultPlayerSimX, FloorSimY);
                ApplyCourtVisualGuideTarget(true, Stage0PhaseATargetSimXRep0, FloorSimY, TutorialGhostPose.BumpReceive, Stage0PhaseATargetSimXRep0);
            }
            else if (phaseIndex == 1)
            {
                SpikeNativeBridge.TrySetCharacterStaminaPercent(PlayerEntityId, Stage0PhaseBStaminaRep0);
                SpikeNativeBridge.TrySetEntityPosition(PlayerEntityId, Stage0PhaseBPlayerSimX, FloorSimY);
                ApplyCourtVisualGuideTarget(true, Stage0PhaseBTargetSimXRep0, FloorSimY, TutorialGhostPose.BumpReceive, Stage0PhaseBTargetSimXRep0);
            }
            else
            {
                SpikeNativeBridge.TrySetCharacterStaminaPercent(PlayerEntityId, Stage0PhaseCStamina);
                SpikeNativeBridge.TrySetEntityPosition(PlayerEntityId, Stage0PhaseCPlayerSimXRep0, FloorSimY);
                ApplyCourtVisualGuideTarget(true, Stage0PhaseCTargetSimXRep0, FloorSimY, TutorialGhostPose.SlideDive, Stage0PhaseCTargetSimXRep0);
            }
        }

        private void SpawnStage0Rep(bool isInitialPhaseEntry)
        {
            SpikeNativeBridge.SetTutorialMode(true, disableBot: true, freezeScoreAndAutoReset: true);
            SpikeNativeBridge.TrySetEntityPosition(OpponentEntityId, Stage0BotFeederSimX, FloorSimY);
            int rep = Mathf.Clamp(CompletedRepsInPhase, 0, 1);

            if (CurrentPhaseIndex == 0)
            {
                activeHighlightControlId = SpikeInputAdapter.UiBump;
                GetDefaultPhaseTitleAndInstruction(0, 0, out string t0, out string i0);
                ActivatePhaseTextMetadata(0, useSecondaryReadyText: false, t0, i0);
                SpikeNativeBridge.TrySetCharacterStaminaPercent(PlayerEntityId, 100f);
                SpikeNativeBridge.TrySetEntityPosition(PlayerEntityId, Stage0DefaultPlayerSimX, FloorSimY);
                float targetX = rep == 0 ? Stage0PhaseATargetSimXRep0 : Stage0PhaseATargetSimXRep1;
                ApplyCourtVisualGuideTarget(true, targetX, FloorSimY, TutorialGhostPose.BumpReceive, targetX);
                SetContextualPrompt(TutorialActionPromptKind.MoveToFrame, TutorialWorldKeyTagKind.None, Vector3.zero);
                SpikeNativeBridge.TryLaunchTutorialBall(
                    Stage0PhaseAStartSimX,
                    Stage0PhaseAStartSimY,
                    targetX,
                    FloorSimY,
                    Stage0PhaseAApexC,
                    Stage0PhaseASpeed,
                    touchTeam: 1,
                    lastActionCode: (int)SimActionState.Spike);
            }
            else if (CurrentPhaseIndex == 1)
            {
                activeHighlightControlId = SpikeInputAdapter.UiBump;
                GetDefaultPhaseTitleAndInstruction(0, 1, out string t1, out string i1);
                ActivatePhaseTextMetadata(1, useSecondaryReadyText: false, t1, i1);
                float lowStam = rep == 0 ? Stage0PhaseBStaminaRep0 : Stage0PhaseBStaminaRep1;
                SpikeNativeBridge.TrySetCharacterStaminaPercent(PlayerEntityId, lowStam);
                if (isInitialPhaseEntry || IsPlayerOutsideLeftCourtSafeZone())
                {
                    SpikeNativeBridge.TrySetEntityPosition(PlayerEntityId, Stage0PhaseBPlayerSimX, FloorSimY);
                }
                float targetX = rep == 0 ? Stage0PhaseBTargetSimXRep0 : Stage0PhaseBTargetSimXRep1;
                ApplyCourtVisualGuideTarget(true, targetX, FloorSimY, TutorialGhostPose.BumpReceive, targetX);
                SetContextualPrompt(TutorialActionPromptKind.MoveToFrame, TutorialWorldKeyTagKind.None, Vector3.zero);
                SpikeNativeBridge.TryLaunchTutorialBall(
                    Stage0PhaseBStartSimX,
                    Stage0PhaseBStartSimY,
                    targetX,
                    FloorSimY,
                    Stage0PhaseBApexC,
                    Stage0PhaseBSpeed,
                    touchTeam: 1,
                    lastActionCode: (int)SimActionState.Spike);
            }
            else
            {
                activeHighlightControlId = SpikeInputAdapter.UiSlide;
                GetDefaultPhaseTitleAndInstruction(0, 2, out string t2, out string i2);
                ActivatePhaseTextMetadata(2, useSecondaryReadyText: false, t2, i2);
                SpikeNativeBridge.TrySetCharacterStaminaPercent(PlayerEntityId, Stage0PhaseCStamina);
                float playerStartX = rep == 0 ? Stage0PhaseCPlayerSimXRep0 : Stage0PhaseCPlayerSimXRep1;
                float targetX = rep == 0 ? Stage0PhaseCTargetSimXRep0 : Stage0PhaseCTargetSimXRep1;
                SpikeNativeBridge.TrySetEntityPosition(PlayerEntityId, playerStartX, FloorSimY);
                ApplyCourtVisualGuideTarget(true, targetX, FloorSimY, TutorialGhostPose.SlideDive, targetX);
                SetContextualPrompt(
                    TutorialActionPromptKind.PressSlide,
                    TutorialWorldKeyTagKind.Slide,
                    GetGhostTagAnchorWorld(targetX, FloorSimY));
                SpikeNativeBridge.TryLaunchTutorialBall(
                    Stage0PhaseCStartSimX,
                    Stage0PhaseCStartSimY,
                    targetX,
                    FloorSimY,
                    Stage0PhaseCApexC,
                    Stage0PhaseCSpeed,
                    touchTeam: 1,
                    lastActionCode: (int)SimActionState.Spike);
            }
        }

        private void EvaluateStage0Tick(
            in SimulationMatchRecord match,
            in SimulationEntityRecord ball,
            in SimulationEntityRecord player)
        {
            float playerCenterSimX = GetCharacterCenterSimX(in player);
            int rep = Mathf.Clamp(CompletedRepsInPhase, 0, 1);

            if (CurrentPhaseIndex == 0 || CurrentPhaseIndex == 1)
            {
                float targetX = CurrentPhaseIndex == 0
                    ? (rep == 0 ? Stage0PhaseATargetSimXRep0 : Stage0PhaseATargetSimXRep1)
                    : (rep == 0 ? Stage0PhaseBTargetSimXRep0 : Stage0PhaseBTargetSimXRep1);

                ApplyCourtVisualGuideTarget(true, targetX, FloorSimY, TutorialGhostPose.BumpReceive, targetX);
                UpdateGuidePlayerMatch(playerCenterSimX, player.posY, targetX, out bool insideGuide);

                if (insideGuide)
                {
                    SetContextualPrompt(
                        TutorialActionPromptKind.HoldBump,
                        TutorialWorldKeyTagKind.Bump,
                        GetGhostTagAnchorWorld(targetX, FloorSimY));
                }
                else
                {
                    SetContextualPrompt(TutorialActionPromptKind.MoveToFrame, TutorialWorldKeyTagKind.None, Vector3.zero);
                }

                // Detect early Bump release while incoming opponent ball is still in flight
                bool ballStillIncoming =
                    !repCountedForCurrentBall &&
                    repActiveTicks > 4 &&
                    match.lastTouchEntity != (int)PlayerEntityId &&
                    ball.stateFrame < 0 &&
                    ball.posY > FloorDetectionThresholdSimY;

                bool isHoldingBumpNow =
                    player.finalIntent == (int)SimActionState.Bump ||
                    player.actionStatus == (int)SimActionState.Bump;

                if (ballStillIncoming && wasHoldingBumpPrevTick && !isHoldingBumpNow && !showedEarlyBumpReleaseTipThisRep)
                {
                    showedEarlyBumpReleaseTipThisRep = true;
                    ShowToastFromSceneTemplate(
                        sceneFeedbackTexts.holdBumpTipText,
                        IsEnglishSelected() ? FeedbackStage0HoldBumpTipEn : FeedbackStage0HoldBumpTip,
                        GoldAccentColor);
                }
                wasHoldingBumpPrevTick = isHoldingBumpNow;
            }
            else
            {
                float targetX = rep == 0 ? Stage0PhaseCTargetSimXRep0 : Stage0PhaseCTargetSimXRep1;
                ApplyCourtVisualGuideTarget(true, targetX, FloorSimY, TutorialGhostPose.SlideDive, targetX);
                UpdateGuidePlayerMatch(playerCenterSimX, player.posY, targetX, out _);
                SetContextualPrompt(
                    TutorialActionPromptKind.PressSlide,
                    TutorialWorldKeyTagKind.Slide,
                    GetGhostTagAnchorWorld(targetX, FloorSimY));
            }

            bool isEn = IsEnglishSelected();
            if (CurrentPhaseIndex == 0)
            {
                if (!repCountedForCurrentBall &&
                    match.lastTouchEntity == (int)PlayerEntityId &&
                    ball.lastAct == (int)SimActionState.Bump)
                {
                    MarkRepSucceeded(
                        PostSuccessShortTicks,
                        sceneFeedbackTexts.cleanBumpText,
                        isEn ? FeedbackStage0CleanBumpEn : FeedbackStage0CleanBump,
                        EmeraldSuccessColor);
                    return;
                }

                if (DidIncomingBallFailOrHitFloor(in match, in ball, (int)SimActionState.Bump))
                {
                    ScheduleRetryRespawn(
                        RetryRespawnDelayTicks,
                        sceneFeedbackTexts.missedFloorText,
                        isEn ? FeedbackStage0MissedFloorEn : FeedbackStage0MissedFloor,
                        AmberWarningColor);
                }
            }
            else if (CurrentPhaseIndex == 1)
            {
                if (!repCountedForCurrentBall &&
                    match.lastTouchEntity == (int)PlayerEntityId &&
                    ball.lastAct == (int)SimActionState.Bump)
                {
                    bool shanked = ball.landingX < Stage0ShankLeftOutSimX ||
                                   ball.landingX > Stage0ShankRightOutSimX ||
                                   ball.ballSpeed < 0f;
                    MarkRepSucceeded(
                        PostSuccessShankTicks,
                        shanked ? sceneFeedbackTexts.lowStaminaShankText : sceneFeedbackTexts.lowStaminaHeldText,
                        shanked
                            ? (isEn ? FeedbackStage0ShankedEn : FeedbackStage0Shanked)
                            : (isEn ? FeedbackStage0LowStamHeldEn : FeedbackStage0LowStamHeld),
                        shanked ? AmberWarningColor : CyanFeedbackColor);
                    return;
                }

                if (DidIncomingBallFailOrHitFloor(in match, in ball, (int)SimActionState.Bump))
                {
                    ScheduleRetryRespawn(
                        RetryRespawnDelayTicks,
                        sceneFeedbackTexts.missedFloorText,
                        isEn ? FeedbackStage0MissedFloorEn : FeedbackStage0MissedFloor,
                        AmberWarningColor);
                }
            }
            else
            {
                if (!repCountedForCurrentBall &&
                    match.lastTouchEntity == (int)PlayerEntityId &&
                    ball.lastAct == (int)SimActionState.Slide)
                {
                    MarkRepSucceeded(
                        PostSuccessShortTicks,
                        sceneFeedbackTexts.slideSuccessText,
                        isEn ? FeedbackStage0SlideSuccessEn : FeedbackStage0SlideSuccess,
                        EmeraldSuccessColor);
                    return;
                }

                if (DidIncomingBallFailOrHitFloor(in match, in ball, (int)SimActionState.Slide))
                {
                    ScheduleRetryRespawn(
                        RetryRespawnDelayTicks,
                        sceneFeedbackTexts.needSlideText,
                        isEn ? FeedbackStage0NeedSlideEn : FeedbackStage0NeedSlide,
                        AmberWarningColor);
                }
            }
        }

        private bool DidIncomingBallFailOrHitFloor(in SimulationMatchRecord match, in SimulationEntityRecord ball, int expectedActionCode)
        {
            if (repActiveTicks > MaxMovingBallStallTicks)
            {
                return true;
            }

            if (match.lastTouchEntity == (int)PlayerEntityId && ball.lastAct != expectedActionCode)
            {
                return true;
            }

            if (repActiveTicks > 8 && (ball.stateFrame > 0 || ball.posY <= FloorDetectionThresholdSimY))
            {
                return true;
            }

            return false;
        }

        // =====================================================================
        // STAGE 1 — STATIONARY LOW BALL & 3 SPIKE TRAJECTORIES
        // =====================================================================
        private void EnterStage1()
        {
            SpikeNativeBridge.SetTutorialMode(true, disableBot: true, freezeScoreAndAutoReset: true);
            SpikeNativeBridge.TrySetCharacterStats(
                PlayerEntityId,
                Stage1PlayerAtk,
                Stage1PlayerDef,
                Stage1PlayerSpd,
                Stage1PlayerJmp);
            SpikeNativeBridge.TrySetCharacterStaminaPercent(PlayerEntityId, 100f);
            RestoreNonStage2SpikeAssistSetting();
            SpikeNativeBridge.TrySetEntityPosition(OpponentEntityId, Stage1OffscreenBotSimX, FloorSimY);

            if (cameraFollow != null)
            {
                cameraFollow.SetFixedCameraOverride(new Vector2(Stage1WideCamWorldX, Stage1WideCamWorldY), Stage1WideCamOrtho);
            }

            EnterPhase(phaseIndex: 0, requiredReps: 1);
        }

        private void PrepareStage1CourtPreviewBeforeIntro(int phaseIndex)
        {
            SpikeNativeBridge.SetTutorialMode(true, disableBot: true, freezeScoreAndAutoReset: true);
            SpikeNativeBridge.TrySetCharacterStaminaPercent(PlayerEntityId, 100f);
            SpikeNativeBridge.TrySetEntityPosition(OpponentEntityId, Stage1OffscreenBotSimX, FloorSimY);
            SpikeNativeBridge.TrySetEntityPosition(PlayerEntityId, Stage1PlayerStartSimX, FloorSimY);

            float ballX = phaseIndex == 2 ? Stage1BallStrongSimX : Stage1BallLightMedSimX;
            float ballY = phaseIndex == 2 ? Stage1BallStrongSimY : Stage1BallLightMedSimY;
            float ghostX = ballX - Stage1GhostBehindBallOffsetSimPx;
            SpikeNativeBridge.TrySetTutorialBallStationary(ballX, ballY, touchTeam: 0);
            ApplyCourtVisualGuideTarget(true, ghostX, FloorSimY, TutorialGhostPose.StandReady, ghostX);
        }

        private void SpawnStage1Rep(bool isInitialPhaseEntry)
        {
            SpikeNativeBridge.SetTutorialMode(true, disableBot: true, freezeScoreAndAutoReset: true);
            SpikeNativeBridge.TrySetCharacterStaminaPercent(PlayerEntityId, 100f);
            SpikeNativeBridge.TrySetEntityPosition(OpponentEntityId, Stage1OffscreenBotSimX, FloorSimY);
            activeHighlightControlId = SpikeInputAdapter.UiDedicatedSpike;

            if (cameraFollow != null && !cameraFollow.IsFixedCameraOverrideActive)
            {
                cameraFollow.SetFixedCameraOverride(new Vector2(Stage1WideCamWorldX, Stage1WideCamWorldY), Stage1WideCamOrtho);
            }

            if (isInitialPhaseEntry || ShouldResetStage1PlayerPosition())
            {
                SpikeNativeBridge.TrySetEntityPosition(PlayerEntityId, Stage1PlayerStartSimX, FloorSimY);
            }

            if (CurrentPhaseIndex == 0 || CurrentPhaseIndex == 1)
            {
                activeStationaryBallSimX = Stage1BallLightMedSimX;
                activeStationaryBallSimY = Stage1BallLightMedSimY;
            }
            else
            {
                activeStationaryBallSimX = Stage1BallStrongSimX;
                activeStationaryBallSimY = Stage1BallStrongSimY;
            }

            float ghostX = activeStationaryBallSimX - Stage1GhostBehindBallOffsetSimPx;
            ApplyCourtVisualGuideTarget(true, ghostX, FloorSimY, TutorialGhostPose.StandReady, ghostX);
            SpikeNativeBridge.TrySetTutorialBallStationary(activeStationaryBallSimX, activeStationaryBallSimY, touchTeam: 0);
            lastObservedDedicatedSpikeAction = (SpikeAction)(-1);
            RefreshStage1DynamicSelectorPrompt(forceUpdate: true);
        }

        private SpikeAction GetStage1RequiredSpikeAction()
        {
            if (CurrentPhaseIndex == 0) return SpikeAction.SpikeLight;
            if (CurrentPhaseIndex == 1) return SpikeAction.SpikeMedium;
            return SpikeAction.SpikeStrong;
        }

        private void RefreshStage1DynamicSelectorPrompt(bool forceUpdate)
        {
            SpikeAction activeMode = inputAdapter != null
                ? inputAdapter.ActiveDedicatedSpikeAction
                : SpikeAction.SpikeMedium;

            if (!forceUpdate && activeMode == lastObservedDedicatedSpikeAction)
            {
                return;
            }
            lastObservedDedicatedSpikeAction = activeMode;

            bool isEn = IsEnglishSelected();
            if (CurrentPhaseIndex == 0)
            {
                bool ready = activeMode == SpikeAction.SpikeLight;
                ActivatePhaseTextMetadata(
                    0,
                    useSecondaryReadyText: ready,
                    isEn ? TitleStage1Phase0En : TitleStage1Phase0,
                    ready
                        ? (isEn ? InstrStage1Phase0ReadyEn : InstrStage1Phase0Ready)
                        : (isEn ? InstrStage1Phase0SelectEn : InstrStage1Phase0Select));
            }
            else if (CurrentPhaseIndex == 1)
            {
                bool ready = activeMode == SpikeAction.SpikeMedium;
                ActivatePhaseTextMetadata(
                    1,
                    useSecondaryReadyText: ready,
                    isEn ? TitleStage1Phase1En : TitleStage1Phase1,
                    ready
                        ? (isEn ? InstrStage1Phase1ReadyEn : InstrStage1Phase1Ready)
                        : (isEn ? InstrStage1Phase1SelectEn : InstrStage1Phase1Select));
            }
            else
            {
                bool ready = activeMode == SpikeAction.SpikeStrong;
                ActivatePhaseTextMetadata(
                    2,
                    useSecondaryReadyText: ready,
                    isEn ? TitleStage1Phase2En : TitleStage1Phase2,
                    ready
                        ? (isEn ? InstrStage1Phase2ReadyEn : InstrStage1Phase2Ready)
                        : (isEn ? InstrStage1Phase2SelectEn : InstrStage1Phase2Select));
            }
        }

        private void EvaluateStage1Tick(
            in SimulationMatchRecord match,
            in SimulationEntityRecord ball,
            in SimulationEntityRecord player)
        {
            RefreshStage1DynamicSelectorPrompt(forceUpdate: false);

            float ghostX = activeStationaryBallSimX - Stage1GhostBehindBallOffsetSimPx;
            float playerCenterSimX = GetCharacterCenterSimX(in player);
            ApplyCourtVisualGuideTarget(true, ghostX, FloorSimY, TutorialGhostPose.StandReady, ghostX);
            UpdateGuidePlayerMatch(playerCenterSimX, player.posY, ghostX, out bool insideGuide);

            SpikeAction currentSpikeMode = inputAdapter != null
                ? inputAdapter.ActiveDedicatedSpikeAction
                : SpikeAction.SpikeMedium;
            bool modeMatched = currentSpikeMode == GetStage1RequiredSpikeAction();

            if (!modeMatched)
            {
                SetContextualPrompt(TutorialActionPromptKind.SelectSpikeMode, TutorialWorldKeyTagKind.None, Vector3.zero);
            }
            else if (!insideGuide)
            {
                SetContextualPrompt(TutorialActionPromptKind.MoveToFrame, TutorialWorldKeyTagKind.None, Vector3.zero);
            }
            else
            {
                SetContextualPrompt(
                    TutorialActionPromptKind.PressSpike,
                    TutorialWorldKeyTagKind.Spike,
                    GetBallTagAnchorWorld(activeStationaryBallSimX, activeStationaryBallSimY));
            }

            SimActionState targetSimAction;
            Text successTemplate;
            string successFallback;
            Text retryTemplate;
            string retryFallback;

            bool isEn = IsEnglishSelected();
            if (CurrentPhaseIndex == 0)
            {
                targetSimAction = SimActionState.SpikeLight;
                successTemplate = sceneFeedbackTexts.spikeLightSuccessText;
                successFallback = isEn ? FeedbackStage1LightSuccessEn : FeedbackStage1LightSuccess;
                retryTemplate = sceneFeedbackTexts.retryLightText;
                retryFallback = isEn ? FeedbackStage1RetryLightEn : FeedbackStage1RetryLight;
            }
            else if (CurrentPhaseIndex == 1)
            {
                targetSimAction = SimActionState.SpikeMedium;
                successTemplate = sceneFeedbackTexts.spikeMediumSuccessText;
                successFallback = isEn ? FeedbackStage1MediumSuccessEn : FeedbackStage1MediumSuccess;
                retryTemplate = sceneFeedbackTexts.retryMediumText;
                retryFallback = isEn ? FeedbackStage1RetryMediumEn : FeedbackStage1RetryMedium;
            }
            else
            {
                targetSimAction = SimActionState.SpikeStrong;
                successTemplate = sceneFeedbackTexts.spikeStrongSuccessText;
                successFallback = isEn ? FeedbackStage1StrongSuccessEn : FeedbackStage1StrongSuccess;
                retryTemplate = sceneFeedbackTexts.retryStrongText;
                retryFallback = isEn ? FeedbackStage1RetryStrongEn : FeedbackStage1RetryStrong;
            }

            bool ballMoved =
                Mathf.Abs(ball.ballSpeed) > StationaryBallMoveSpeedEps ||
                ball.stateFrame >= 0 ||
                Mathf.Abs(ball.posX - activeStationaryBallSimX) > StationaryBallPosDriftEps ||
                Mathf.Abs(ball.posY - activeStationaryBallSimY) > StationaryBallPosDriftEps;

            if (!ballMoved)
            {
                return;
            }

            if (!repCountedForCurrentBall &&
                match.lastTouchEntity == (int)PlayerEntityId &&
                ball.lastAct == (int)targetSimAction)
            {
                MarkRepSucceeded(PostSuccessTrajectoryObserveTicks, successTemplate, successFallback, EmeraldSuccessColor);
            }
            else
            {
                ScheduleRetryRespawn(RetryRespawnDelayTicks, retryTemplate, retryFallback, AmberWarningColor);
            }
        }

        private bool ShouldResetStage1PlayerPosition()
        {
            if (dataTable == null || !dataTable.TryGetEntity(SimulationDataTable.ENTITY_PLAYER, out SimulationEntityRecord player))
            {
                return true;
            }
            return player.posX < LeftCourtSafeMinSimX || player.posX > 1240f;
        }

        // =====================================================================
        // STAGE 2 — LOCKED NET CAMERA JUMP-SPIKE & 5 SWEET-SPOT BACKCOURT SETS
        // =====================================================================
        private void EnterStage2()
        {
            SpikeNativeBridge.SetTutorialMode(true, disableBot: true, freezeScoreAndAutoReset: true);
            SpikeNativeBridge.TrySetCharacterStats(
                PlayerEntityId,
                Stage2PlayerAtk,
                Stage2PlayerDef,
                Stage2PlayerSpd,
                Stage2TutorialJumpStat);
            SpikeNativeBridge.TrySetCharacterStaminaPercent(PlayerEntityId, 100f);
            EnableStage2SpikeAssistAndRing();
            SpikeNativeBridge.TrySetEntityPosition(OpponentEntityId, Stage1OffscreenBotSimX, FloorSimY);

            if (cameraFollow != null)
            {
                cameraFollow.SetFixedCameraOverride(new Vector2(Stage2NetCamWorldX, Stage2NetCamWorldY), Stage2NetCamOrtho);
            }

            RecomputeStage2DynamicHeights();
            EnterPhase(phaseIndex: 0, requiredReps: 3);
        }

        private void RecomputeStage2DynamicHeights()
        {
            float mult = Mathf.Max(1.0f, SpikeNativeBridge.GetMultiplierReality());
            stage2MaxLiftPx = (Stage2TutorialJumpStat / Stage2JumpStatDenominator) * Stage2BaseMaxLiftPx * mult;
            stage2HighNetBallSimY = FloorSimY + Stage2PhaseALiftRatio * stage2MaxLiftPx + Stage2PhaseAHandOffsetPx - Stage2PhaseABallDropOffsetPx;
            stage2BackcourtApexCSimY = FloorSimY + Stage2PhaseBLiftRatio * stage2MaxLiftPx + Stage2PhaseBApexHeadroomPx;
        }

        private void PrepareStage2CourtPreviewBeforeIntro(int phaseIndex)
        {
            SpikeNativeBridge.SetTutorialMode(true, disableBot: true, freezeScoreAndAutoReset: true);
            SpikeNativeBridge.TrySetCharacterStaminaPercent(PlayerEntityId, 100f);
            EnableStage2SpikeAssistAndRing();
            SpikeNativeBridge.TrySetEntityPosition(OpponentEntityId, Stage1OffscreenBotSimX, FloorSimY);
            RecomputeStage2DynamicHeights();

            if (phaseIndex == 0)
            {
                SpikeNativeBridge.TrySetEntityPosition(PlayerEntityId, Stage2PhaseAPlayerStartSimX, FloorSimY);
                SpikeNativeBridge.TrySetTutorialBallStationary(Stage2PhaseABallSimX, stage2HighNetBallSimY, touchTeam: 0);
                ApplyCourtVisualGuideTarget(
                    true,
                    Stage2PhaseATakeoffRingSimX,
                    FloorSimY,
                    TutorialGhostPose.JumpTakeoff,
                    Stage2PhaseATakeoffRingSimX);
            }
            else
            {
                SpikeNativeBridge.TrySetEntityPosition(PlayerEntityId, Stage2PhaseBPlayerStartSimX, FloorSimY);
                SpikeNativeBridge.TrySetTutorialBallStationary(Stage1OffscreenBotSimX, 500f, touchTeam: 0);
                float takeoffX = Stage2BackcourtTargetXs[0] - Stage2PhaseBTakeoffOffsetSimPx;
                ApplyCourtVisualGuideTarget(true, takeoffX, FloorSimY, TutorialGhostPose.JumpTakeoff, takeoffX);
            }
        }

        private void SpawnStage2Rep(bool isInitialPhaseEntry)
        {
            SpikeNativeBridge.SetTutorialMode(true, disableBot: true, freezeScoreAndAutoReset: true);
            SpikeNativeBridge.TrySetCharacterStaminaPercent(PlayerEntityId, 100f);
            EnableStage2SpikeAssistAndRing();
            SpikeNativeBridge.TrySetEntityPosition(OpponentEntityId, Stage1OffscreenBotSimX, FloorSimY);
            RecomputeStage2DynamicHeights();

            if (cameraFollow != null && !cameraFollow.IsFixedCameraOverrideActive)
            {
                cameraFollow.SetFixedCameraOverride(new Vector2(Stage2NetCamWorldX, Stage2NetCamWorldY), Stage2NetCamOrtho);
            }

            activeHighlightControlId = SpikeInputAdapter.UiJump;

            if (CurrentPhaseIndex == 0)
            {
                GetDefaultPhaseTitleAndInstruction(2, 0, out string t20, out string i20);
                ActivatePhaseTextMetadata(0, useSecondaryReadyText: false, t20, i20);
                if (isInitialPhaseEntry || IsPlayerOutsideLeftCourtSafeZone())
                {
                    SpikeNativeBridge.TrySetEntityPosition(PlayerEntityId, Stage2PhaseAPlayerStartSimX, FloorSimY);
                }
                activeStationaryBallSimX = Stage2PhaseABallSimX;
                activeStationaryBallSimY = stage2HighNetBallSimY;
                SpikeNativeBridge.TrySetTutorialBallStationary(activeStationaryBallSimX, activeStationaryBallSimY, touchTeam: 0);
                ApplyCourtVisualGuideTarget(
                    true,
                    Stage2PhaseATakeoffRingSimX,
                    FloorSimY,
                    TutorialGhostPose.JumpTakeoff,
                    Stage2PhaseATakeoffRingSimX);
                SetContextualPrompt(TutorialActionPromptKind.MoveToFrame, TutorialWorldKeyTagKind.None, Vector3.zero);
            }
            else
            {
                GetDefaultPhaseTitleAndInstruction(2, 1, out string t21, out string i21);
                ActivatePhaseTextMetadata(1, useSecondaryReadyText: false, t21, i21);
                if ((isInitialPhaseEntry && CompletedRepsInPhase == 0) || IsPlayerOutsideLeftCourtSafeZone())
                {
                    SpikeNativeBridge.TrySetEntityPosition(PlayerEntityId, Stage2PhaseBPlayerStartSimX, FloorSimY);
                }

                int rep = Mathf.Clamp(CompletedRepsInPhase, 0, Stage2BackcourtTargetXs.Length - 1);
                float targetX = Stage2BackcourtTargetXs[rep];
                float takeoffX = targetX - Stage2PhaseBTakeoffOffsetSimPx;
                ApplyCourtVisualGuideTarget(true, takeoffX, FloorSimY, TutorialGhostPose.JumpTakeoff, takeoffX);
                SetContextualPrompt(TutorialActionPromptKind.MoveToFrame, TutorialWorldKeyTagKind.None, Vector3.zero);
                SpikeNativeBridge.TryLaunchTutorialBall(
                    Stage2PhaseBSetStartSimX,
                    Stage2PhaseBSetStartSimY,
                    targetX,
                    Stage2PhaseBSetTargetSimY,
                    stage2BackcourtApexCSimY,
                    Stage2PhaseBSetSpeed,
                    touchTeam: 0,
                    lastActionCode: (int)SimActionState.Set);
            }
        }

        private void EvaluateStage2Tick(
            in SimulationMatchRecord match,
            in SimulationEntityRecord ball,
            in SimulationEntityRecord player)
        {
            bool playerAirborne = player.airborneState != SimAirborneState.Grounded;
            activeHighlightControlId = playerAirborne
                ? SpikeInputAdapter.UiDedicatedSpike
                : SpikeInputAdapter.UiJump;

            float playerCenterSimX = GetCharacterCenterSimX(in player);

            if (CurrentPhaseIndex == 0)
            {
                if (!stationaryBallHasMovedThisAttempt)
                {
                    if (!playerAirborne)
                    {
                        ApplyCourtVisualGuideTarget(
                            true,
                            Stage2PhaseATakeoffRingSimX,
                            FloorSimY,
                            TutorialGhostPose.JumpTakeoff,
                            Stage2PhaseATakeoffRingSimX);
                        UpdateGuidePlayerMatch(playerCenterSimX, player.posY, Stage2PhaseATakeoffRingSimX, out bool insideTakeoff);
                        if (insideTakeoff)
                        {
                            SetContextualPrompt(
                                TutorialActionPromptKind.PressJump,
                                TutorialWorldKeyTagKind.Jump,
                                GetGhostTagAnchorWorld(Stage2PhaseATakeoffRingSimX, FloorSimY));
                        }
                        else
                        {
                            SetContextualPrompt(TutorialActionPromptKind.MoveToFrame, TutorialWorldKeyTagKind.None, Vector3.zero);
                        }
                    }
                    else
                    {
                        float airborneGhostY = Mathf.Max(FloorSimY + 20f, stage2HighNetBallSimY - Stage2AirborneGhostBelowBallOffsetSimPx);
                        ApplyCourtVisualGuideTarget(
                            true,
                            Stage2PhaseAAirborneGhostSimX,
                            airborneGhostY,
                            TutorialGhostPose.AirborneSpike,
                            Stage2PhaseATakeoffRingSimX);
                        UpdateGuidePlayerMatch(playerCenterSimX, player.posY, Stage2PhaseATakeoffRingSimX, out _);
                        SetContextualPrompt(
                            TutorialActionPromptKind.PressSpike,
                            TutorialWorldKeyTagKind.Spike,
                            GetBallTagAnchorWorld(activeStationaryBallSimX, activeStationaryBallSimY));
                    }
                }

                bool ballMoved =
                    stationaryBallHasMovedThisAttempt ||
                    Mathf.Abs(ball.ballSpeed) > StationaryBallMoveSpeedEps ||
                    ball.stateFrame >= 0 ||
                    Mathf.Abs(ball.posX - activeStationaryBallSimX) > StationaryBallPosDriftEps ||
                    Mathf.Abs(ball.posY - activeStationaryBallSimY) > StationaryBallPosDriftEps;

                if (!ballMoved)
                {
                    return;
                }

                stationaryBallHasMovedThisAttempt = true;
                postStrikeElapsedTicks++;

                if (match.lastTouchEntity == (int)PlayerEntityId && IsAnySpikeAction(ball.lastAct))
                {
                    currentAttemptHadValidSpikeContact = true;
                }

                if (!repCountedForCurrentBall && currentAttemptHadValidSpikeContact && ball.posX > NetCrossSimX)
                {
                    MarkRepSucceeded(
                        PostSuccessShortTicks,
                        sceneFeedbackTexts.netSmashSuccessText,
                        IsEnglishSelected() ? FeedbackStage2NetSmashSuccessEn : FeedbackStage2NetSmashSuccess,
                        EmeraldSuccessColor);
                    return;
                }

                if (!currentAttemptHadValidSpikeContact)
                {
                    ScheduleRetryRespawn(
                        RetryRespawnDelayTicks,
                        sceneFeedbackTexts.needJumpSpikeText,
                        IsEnglishSelected() ? FeedbackStage2NeedJumpSpikeEn : FeedbackStage2NeedJumpSpike,
                        AmberWarningColor);
                    return;
                }

                if (ball.stateFrame > 0 || ball.posY <= FloorDetectionThresholdSimY || postStrikeElapsedTicks > MaxStationaryPostStrikeTicks)
                {
                    ScheduleRetryRespawn(
                        RetryRespawnDelayTicks,
                        sceneFeedbackTexts.hitNetRetryText,
                        IsEnglishSelected() ? FeedbackStage2HitNetRetryEn : FeedbackStage2HitNetRetry,
                        AmberWarningColor);
                }
            }
            else
            {
                int rep = Mathf.Clamp(CompletedRepsInPhase, 0, Stage2BackcourtTargetXs.Length - 1);
                float targetX = Stage2BackcourtTargetXs[rep];
                float takeoffX = targetX - Stage2PhaseBTakeoffOffsetSimPx;

                if (!currentAttemptHadValidSpikeContact)
                {
                    if (!playerAirborne)
                    {
                        ApplyCourtVisualGuideTarget(true, takeoffX, FloorSimY, TutorialGhostPose.JumpTakeoff, takeoffX);
                        UpdateGuidePlayerMatch(playerCenterSimX, player.posY, takeoffX, out bool insideTakeoff);
                        if (insideTakeoff)
                        {
                            SetContextualPrompt(
                                TutorialActionPromptKind.PressJump,
                                TutorialWorldKeyTagKind.Jump,
                                GetGhostTagAnchorWorld(takeoffX, FloorSimY));
                        }
                        else
                        {
                            SetContextualPrompt(TutorialActionPromptKind.MoveToFrame, TutorialWorldKeyTagKind.None, Vector3.zero);
                        }
                    }
                    else
                    {
                        float airborneGhostX = targetX - Stage2PhaseBAirborneOffsetSimPx;
                        float airborneGhostY = Mathf.Max(FloorSimY + 20f, stage2HighNetBallSimY - Stage2AirborneGhostBelowBallOffsetSimPx);
                        ApplyCourtVisualGuideTarget(
                            true,
                            airborneGhostX,
                            airborneGhostY,
                            TutorialGhostPose.AirborneSpike,
                            takeoffX);
                        UpdateGuidePlayerMatch(playerCenterSimX, player.posY, takeoffX, out _);
                        SetContextualPrompt(
                            TutorialActionPromptKind.PressSpike,
                            TutorialWorldKeyTagKind.Spike,
                            GetBallTagAnchorWorld(ball.posX, ball.posY));
                    }
                }

                if (match.lastTouchEntity == (int)PlayerEntityId && IsAnySpikeAction(ball.lastAct))
                {
                    currentAttemptHadValidSpikeContact = true;
                }

                if (!repCountedForCurrentBall && currentAttemptHadValidSpikeContact && ball.posX > NetCrossSimX)
                {
                    MarkRepSucceeded(
                        PostSuccessShortTicks,
                        sceneFeedbackTexts.sweetSpotSuccessText,
                        IsEnglishSelected() ? FeedbackStage2SweetSpotSuccessEn : FeedbackStage2SweetSpotSuccess,
                        EmeraldSuccessColor);
                    return;
                }

                bool hitWithNonSpike =
                    repActiveTicks > 12 &&
                    match.lastTouchEntity == (int)PlayerEntityId &&
                    ball.lastAct != (int)SimActionState.Set &&
                    !IsAnySpikeAction(ball.lastAct);

                bool droppedOrStalled =
                    (repActiveTicks > 10 && (ball.stateFrame > 0 || ball.posY <= FloorDetectionThresholdSimY)) ||
                    repActiveTicks > MaxMovingBallStallTicks;

                if (hitWithNonSpike || droppedOrStalled)
                {
                    bool isEn = IsEnglishSelected();
                    Text retryTemplate = currentAttemptHadValidSpikeContact
                        ? sceneFeedbackTexts.hitNetRetryText
                        : sceneFeedbackTexts.sweetSpotRetryText;
                    string retryFallback = currentAttemptHadValidSpikeContact
                        ? (isEn ? FeedbackStage2HitNetRetryEn : FeedbackStage2HitNetRetry)
                        : (isEn ? FeedbackStage2SweetSpotRetryEn : FeedbackStage2SweetSpotRetry);
                    ScheduleRetryRespawn(RetryRespawnDelayTicks, retryTemplate, retryFallback, AmberWarningColor);
                }
            }
        }

        // =====================================================================
        // PHASE TRANSITIONS, PRE-PHASE INTRO & COMPLETION
        // =====================================================================
        private void EnterPhase(int phaseIndex, int requiredReps)
        {
            CurrentPhaseIndex = phaseIndex;
            CompletedRepsInPhase = 0;
            RequiredRepsInPhase = Mathf.Max(1, requiredReps);
            RefreshChecklistAndProgressLabels();

            GetDefaultPhaseTitleAndInstruction(CurrentStageIndex, phaseIndex, out string defTitle, out string defInstr);
            ActivatePhaseTextMetadata(phaseIndex, useSecondaryReadyText: false, defTitle, defInstr);

            if (ShouldShowPrePhaseIntro(phaseIndex))
            {
                BeginPrePhaseIntroSequence(phaseIndex);
                return;
            }

            activeIntroState = PrePhaseIntroState.None;
            HideAllPhaseIntroPanels();
            SpawnCurrentPhaseRep(isInitialPhaseEntry: true);
        }

        private bool ShouldShowPrePhaseIntro(int phaseIndex)
        {
            if (!Application.isPlaying || simManager == null || simManager.ManualTickMode)
            {
                return false;
            }
            if (!MatchesDedicatedSceneStage() ||
                scenePhaseIntros == null ||
                phaseIndex < 0 ||
                phaseIndex >= scenePhaseIntros.Length)
            {
                return false;
            }

            TutorialPhaseIntroRefs intro = scenePhaseIntros[phaseIndex];
            return intro.dialogueRoot != null || intro.spotlightRoot != null;
        }

        private void BeginPrePhaseIntroSequence(int phaseIndex)
        {
            activeIntroPhaseIndex = phaseIndex;
            waitingPostSuccessAdvance = false;
            waitingRetryRespawn = false;
            activeHighlightControlId = ResolvePhaseTargetHighlightControlId(CurrentStageIndex, phaseIndex);
            SyncTutorialSkillButtonFocusMask();
            SetContextualPrompt(TutorialActionPromptKind.None, TutorialWorldKeyTagKind.None, Vector3.zero);
            HideAllPhaseIntroPanels();

            switch (CurrentStageIndex)
            {
                case 0:
                    PrepareStage0CourtPreviewBeforeIntro(phaseIndex);
                    break;
                case 1:
                    PrepareStage1CourtPreviewBeforeIntro(phaseIndex);
                    break;
                default:
                    PrepareStage2CourtPreviewBeforeIntro(phaseIndex);
                    break;
            }

            TutorialPhaseIntroRefs intro = scenePhaseIntros[phaseIndex];
            if (intro.dialogueRoot != null)
            {
                activeIntroState = PrePhaseIntroState.Dialogue;
                intro.dialogueRoot.SetActive(true);
                SyncTutorialActionButtonsDimming(true);
                if (intro.spotlightRoot != null && intro.spotlightRoot.activeSelf)
                {
                    intro.spotlightRoot.SetActive(false);
                }
            }
            else
            {
                EnterSpotlightIntroStep(phaseIndex);
            }
        }

        private void EnterSpotlightIntroStep(int phaseIndex)
        {
            if (scenePhaseIntros == null || phaseIndex < 0 || phaseIndex >= scenePhaseIntros.Length)
            {
                FinishPrePhaseIntroAndLaunchRep0();
                return;
            }

            TutorialPhaseIntroRefs intro = scenePhaseIntros[phaseIndex];
            if (intro.dialogueRoot != null && intro.dialogueRoot.activeSelf)
            {
                intro.dialogueRoot.SetActive(false);
            }

            if (intro.spotlightRoot == null)
            {
                FinishPrePhaseIntroAndLaunchRep0();
                return;
            }

            activeIntroState = PrePhaseIntroState.Spotlight;
            activeIntroPhaseIndex = phaseIndex;
            spotlightRemainingUnscaledSec = SpotlightDurationSeconds;
            lastDisplayedSpotlightDigit = 2;

            if (intro.countdownRingFill != null)
            {
                intro.countdownRingFill.fillAmount = 1f;
            }
            if (intro.countdownNumberText != null)
            {
                intro.countdownNumberText.text = SpotlightDigit2;
            }
            intro.spotlightRoot.SetActive(true);
            SyncTutorialActionButtonsDimming(true);
        }

        private void FinishPrePhaseIntroAndLaunchRep0()
        {
            activeIntroState = PrePhaseIntroState.None;
            activeIntroPhaseIndex = -1;
            HideAllPhaseIntroPanels();
            SyncTutorialActionButtonsDimming(false);
            SpawnCurrentPhaseRep(isInitialPhaseEntry: true);
        }

        private void HideAllPhaseIntroPanels()
        {
            if (scenePhaseIntros == null)
            {
                return;
            }

            for (int i = 0; i < scenePhaseIntros.Length; i++)
            {
                if (scenePhaseIntros[i].dialogueRoot != null && scenePhaseIntros[i].dialogueRoot.activeSelf)
                {
                    scenePhaseIntros[i].dialogueRoot.SetActive(false);
                }
                if (scenePhaseIntros[i].spotlightRoot != null && scenePhaseIntros[i].spotlightRoot.activeSelf)
                {
                    scenePhaseIntros[i].spotlightRoot.SetActive(false);
                }
            }
        }

        private void SpawnCurrentPhaseRep(bool isInitialPhaseEntry)
        {
            repActiveTicks = 0;
            postStrikeElapsedTicks = 0;
            waitingPostSuccessAdvance = false;
            waitingRetryRespawn = false;
            repCountedForCurrentBall = false;
            stationaryBallHasMovedThisAttempt = false;
            currentAttemptHadValidSpikeContact = false;
            wasHoldingBumpPrevTick = false;
            showedEarlyBumpReleaseTipThisRep = false;

            switch (CurrentStageIndex)
            {
                case 0:
                    SpawnStage0Rep(isInitialPhaseEntry);
                    break;
                case 1:
                    SpawnStage1Rep(isInitialPhaseEntry);
                    break;
                default:
                    SpawnStage2Rep(isInitialPhaseEntry);
                    break;
            }

            SyncTutorialSkillButtonFocusMask();
            RefreshChecklistAndProgressLabels();
        }

        private void MarkRepSucceeded(int delayTicks, Text sceneToastTemplate, string fallbackFeedback, Color feedbackColor)
        {
            repCountedForCurrentBall = true;
            CompletedRepsInPhase = Mathf.Min(RequiredRepsInPhase, CompletedRepsInPhase + 1);
            waitingPostSuccessAdvance = true;
            int effectiveDelayTicks = delayTicks;
            if (CompletedRepsInPhase >= RequiredRepsInPhase &&
                IsFinalPhaseOfCurrentStage() &&
                simManager != null &&
                !simManager.ManualTickMode)
            {
                effectiveDelayTicks = Mathf.Max(delayTicks, PostSuccessFinalStageSettleTicks);
            }
            postSuccessDelayTicks = Mathf.Max(1, effectiveDelayTicks);

            ApplyCourtVisualGuideTarget(false, 0f, FloorSimY, TutorialGhostPose.StandReady, 0f, showFloorRing: false);
            SetContextualPrompt(TutorialActionPromptKind.None, TutorialWorldKeyTagKind.None, Vector3.zero);
            ShowToastFromSceneTemplate(sceneToastTemplate, fallbackFeedback, feedbackColor);
            RefreshChecklistAndProgressLabels();
        }

        public bool IsAwaitingFinalStageVictorySettle =>
            IsActive &&
            waitingPostSuccessAdvance &&
            CompletedRepsInPhase >= RequiredRepsInPhase &&
            IsFinalPhaseOfCurrentStage();

        private bool IsFinalPhaseOfCurrentStage()
        {
            if (CurrentStageIndex == 0 || CurrentStageIndex == 1)
            {
                return CurrentPhaseIndex >= 2;
            }
            return CurrentPhaseIndex >= 1;
        }

        private void ScheduleRetryRespawn(int delayTicks, Text sceneToastTemplate, string fallbackFeedback, Color feedbackColor)
        {
            waitingRetryRespawn = true;
            retryRespawnDelayTicks = Mathf.Max(1, delayTicks);
            SetContextualPrompt(TutorialActionPromptKind.None, TutorialWorldKeyTagKind.None, Vector3.zero);
            ShowToastFromSceneTemplate(sceneToastTemplate, fallbackFeedback, feedbackColor);
        }

        private bool IsDedicatedPvETutorialStageActive()
        {
            if (autoStartForDedicatedTutorialScene)
            {
                return true;
            }
            if (SpikeMetaSession.Mode == MetaMatchMode.PvE && SpikeMetaSession.IsActiveStageTutorial)
            {
                return true;
            }
            string activeSceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            return SpikeMetaSession.IsTutorialStageSceneName(activeSceneName);
        }

        private void RequestStageChange(int targetStage)
        {
            int clampedTarget = Mathf.Clamp(targetStage, 0, StageCount - 1);
            bool canTransitionScene =
                Application.isPlaying &&
                transitionAcrossDedicatedTutorialScenes &&
                (simManager == null || !simManager.ManualTickMode) &&
                SpikeMetaSession.IsTutorialStageSceneName(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);

            if (canTransitionScene &&
                clampedTarget != CurrentStageIndex &&
                (SpikeMetaSession.CustomSceneLoader != null ||
                 Application.CanStreamedLevelBeLoaded(SpikeMetaSession.GetTutorialStageSceneName(clampedTarget))))
            {
                UnsubscribeLanguageChanged();
                UnsubscribeTick();
                IsActive = false;
                activeIntroState = PrePhaseIntroState.None;
                activeHighlightControlId = NoHighlightControlId;
                waitingPostSuccessAdvance = false;
                waitingRetryRespawn = false;
                ClearTutorialSkillButtonFocusMask();
                SpikeNativeBridge.SetTutorialMode(false, false, false);
                cameraFollow?.ClearFixedCameraOverride();
                RestoreNonStage2SpikeAssistSetting();
                SpikeMetaSession.LoadTutorialStageScene(clampedTarget);
                return;
            }

            JumpToStage(clampedTarget);
        }

        private void AdvanceToNextPhaseOrComplete()
        {
            HideMicroToastImmediate();
            SetLegacyFeedback(string.Empty, CyanFeedbackColor);
            int phaseTotal = CurrentStageIndex == 2 ? 2 : 3;
            Network.Tracking.GameTrackingManager.NotifyTutorialStep(
                $"T{CurrentStageIndex + 1}_{CurrentPhaseIndex + 1}",
                CurrentPhaseIndex + 1,
                phaseTotal,
                "pass",
                0);

            if (CurrentStageIndex == 0)
            {
                if (CurrentPhaseIndex == 0)
                {
                    EnterPhase(phaseIndex: 1, requiredReps: 2);
                }
                else if (CurrentPhaseIndex == 1)
                {
                    EnterPhase(phaseIndex: 2, requiredReps: 2);
                }
                else if (IsDedicatedPvETutorialStageActive())
                {
                    CompleteActivePvETutorialStageWithThreeStars();
                }
                else
                {
                    RequestStageChange(1);
                }
            }
            else if (CurrentStageIndex == 1)
            {
                if (CurrentPhaseIndex == 0)
                {
                    EnterPhase(phaseIndex: 1, requiredReps: 1);
                }
                else if (CurrentPhaseIndex == 1)
                {
                    EnterPhase(phaseIndex: 2, requiredReps: 1);
                }
                else if (IsDedicatedPvETutorialStageActive())
                {
                    CompleteActivePvETutorialStageWithThreeStars();
                }
                else
                {
                    RequestStageChange(2);
                }
            }
            else
            {
                if (CurrentPhaseIndex == 0)
                {
                    EnterPhase(phaseIndex: 1, requiredReps: 5);
                }
                else if (IsDedicatedPvETutorialStageActive())
                {
                    CompleteActivePvETutorialStageWithThreeStars();
                }
                else
                {
                    CompleteEntireTutorial();
                }
            }
        }

        private void CompleteActivePvETutorialStageWithThreeStars()
        {
            IsTutorialCompleted = true;
            CompletedRepsInPhase = RequiredRepsInPhase;
            activeHighlightControlId = NoHighlightControlId;
            activeIntroState = PrePhaseIntroState.None;
            waitingPostSuccessAdvance = false;
            waitingRetryRespawn = false;
            RefreshChecklistAndProgressLabels();

            if (CurrentStageIndex >= StageCount - 1)
            {
                MarkTutorialCompletedInPersistence();
            }

            IsActive = false;
            UnsubscribeLanguageChanged();
            UnsubscribeTick();
            ClearTutorialSkillButtonFocusMask();
            ForceRestoreNativeAndCameraState();
            SyncTutorialActionButtonsDimming(false);
            HideAllPhaseIntroPanels();
            SetContextualPrompt(TutorialActionPromptKind.None, TutorialWorldKeyTagKind.None, Vector3.zero);
            HideMicroToastImmediate();

            if (courtVisualGuides != null)
            {
                courtVisualGuides.SetGuideTarget(false, 0f, FloorSimY, TutorialGhostPose.StandReady, 0f, showFloorRing: false);
            }
            if (highlightRingGo != null && highlightRingGo.activeSelf)
            {
                highlightRingGo.SetActive(false);
            }
            if (completionCardRootGo != null && completionCardRootGo.activeSelf)
            {
                completionCardRootGo.SetActive(false);
            }
            if (overlayCanvas != null && overlayCanvas.gameObject.activeSelf)
            {
                overlayCanvas.gameObject.SetActive(false);
            }

            SpikeMetaDataService svc = SpikeMetaDataService.Instance;
            if (svc != null)
            {
                svc.EnsureInitialized();
                string stageId = SpikeMetaSession.GetTutorialPvEStageId(CurrentStageIndex);
                if (SpikeMetaSession.Mode != MetaMatchMode.PvE ||
                    !SpikeMetaSession.IsActiveStageTutorial ||
                    !string.Equals(SpikeMetaSession.StageId, stageId, StringComparison.OrdinalIgnoreCase))
                {
                    StageProgressData prog = svc.GetStageProgress(stageId);
                    if (prog != null && !prog.unlocked)
                    {
                        prog.unlocked = true;
                    }
                    SpikeMetaSession.ConfigurePvEMatch(svc, stageId, out _);
                }

                int winScore = Mathf.Max(11, SpikeMetaSession.TargetScore);
                SpikeMetaSession.SettleActiveMatch(svc, winScore, 0);
            }

            if (simManager != null && !simManager.ManualTickMode)
            {
                simManager.EnterMetaMatchResultFreeze();
                Spike.UI.Meta.SpikeGameplayHudPresenter hud = Spike.UI.Meta.SpikeGameplayHudPresenter.Instance;
                if (hud == null)
                {
                    hud = FindAnyObjectByType<Spike.UI.Meta.SpikeGameplayHudPresenter>();
                }
                if (hud != null)
                {
                    hud.ShowMatchResultForCurrentSession(simManager);
                }
                else
                {
                    Spike.UI.Meta.SpikeMatchResultOverlay.ShowForCurrentSession(simManager);
                }
            }
        }

        private void CompleteEntireTutorial()
        {
            IsTutorialCompleted = true;
            CompletedRepsInPhase = RequiredRepsInPhase;
            activeHighlightControlId = NoHighlightControlId;
            activeIntroState = PrePhaseIntroState.None;
            waitingPostSuccessAdvance = false;
            waitingRetryRespawn = false;
            ClearTutorialSkillButtonFocusMask();

            HideAllPhaseIntroPanels();
            SetContextualPrompt(TutorialActionPromptKind.None, TutorialWorldKeyTagKind.None, Vector3.zero);
            HideMicroToastImmediate();
            if (courtVisualGuides != null)
            {
                courtVisualGuides.SetGuideTarget(false, 0f, FloorSimY, TutorialGhostPose.StandReady, 0f, showFloorRing: false);
            }

            bool isEn = IsEnglishSelected();
            SetTitleAndInstruction(
                isEn ? TitleCompletedEn : TitleCompleted,
                isEn ? InstrCompletedEn : InstrCompleted);
            SetLegacyFeedback(string.Empty, EmeraldSuccessColor);
            RefreshChecklistAndProgressLabels();

            if (highlightRingGo != null && highlightRingGo.activeSelf)
            {
                highlightRingGo.SetActive(false);
            }

            MarkTutorialCompletedInPersistence();

            if (completionCardRootGo != null)
            {
                completionCardRootGo.SetActive(true);
            }
        }

        private static void MarkTutorialCompletedInPersistence()
        {
            SpikeMetaDataService metaSvc = SpikeMetaDataService.Instance;
            PlayerSaveData save = metaSvc != null ? metaSvc.CurrentSave : null;
            if (save != null && !save.hasCompletedTutorial)
            {
                save.hasCompletedTutorial = true;
                metaSvc.Save();
            }
        }

        private static bool IsAnySpikeAction(int actionStateCode)
        {
            return actionStateCode == (int)SimActionState.Spike ||
                   actionStateCode == (int)SimActionState.SpikeLight ||
                   actionStateCode == (int)SimActionState.SpikeMedium ||
                   actionStateCode == (int)SimActionState.SpikeStrong;
        }

        private static float GetCharacterCenterSimX(in SimulationEntityRecord character)
        {
            float widthPx = character.sizeX > 1f ? character.sizeX : DefaultCharacterWidthSimPx;
            return character.posX + 0.5f * widthPx;
        }

        private bool IsPlayerOutsideLeftCourtSafeZone()
        {
            if (dataTable == null || !dataTable.TryGetEntity(SimulationDataTable.ENTITY_PLAYER, out SimulationEntityRecord player))
            {
                return false;
            }
            return player.posX < LeftCourtSafeMinSimX || player.posX > LeftCourtSafeMaxSimX;
        }

        private void ApplyCourtVisualGuideTarget(
            bool visible,
            float ghostCenterSimX,
            float ghostBottomSimY,
            TutorialGhostPose pose,
            float floorRingSimX,
            bool showFloorRing = true)
        {
            if (courtVisualGuides == null)
            {
                return;
            }
            courtVisualGuides.SetGuideTarget(visible, ghostCenterSimX, ghostBottomSimY, pose, floorRingSimX, showFloorRing);
        }

        private void UpdateGuidePlayerMatch(
            float playerCenterSimX,
            float playerBottomSimY,
            float fallbackTargetSimX,
            out bool isMatched)
        {
            if (courtVisualGuides != null)
            {
                courtVisualGuides.UpdatePlayerMatchState(playerCenterSimX, playerBottomSimY);
                isMatched = courtVisualGuides.IsPlayerMatched;
                return;
            }

            isMatched = Mathf.Abs(playerCenterSimX - fallbackTargetSimX) <= TutorialCourtVisualGuides.DefaultMatchToleranceSimPx;
        }

        private Vector3 GetGhostTagAnchorWorld(float fallbackSimX, float fallbackBottomSimY)
        {
            if (courtVisualGuides != null)
            {
                return courtVisualGuides.HollowGhostHeadWorldPosition;
            }

            return new Vector3(
                CourtGeometry.ToWorldX(fallbackSimX),
                CourtGeometry.ToWorldY(fallbackBottomSimY) + 2.16f,
                0f);
        }

        private static Vector3 GetBallTagAnchorWorld(float ballSimX, float ballSimY)
        {
            return new Vector3(
                CourtGeometry.ToWorldX(ballSimX) + WorldTagBallSideOffsetMeters,
                CourtGeometry.ToWorldY(ballSimY) + WorldTagBallUpOffsetMeters,
                0f);
        }

        // =====================================================================
        // DEPENDENCY CACHING & CLEAN TEARDOWN
        // =====================================================================
        private void CacheDependenciesOnce()
        {
            if (simManager == null && !simManagerSearchAttempted)
            {
                simManagerSearchAttempted = true;
                simManager = GetComponent<SpikeSimulationManager>();
                if (simManager == null)
                {
                    simManager = SpikeSimulationManager.Instance;
                }
            }

            if (simManager != null)
            {
                if (dataTable == null) dataTable = simManager.DataTable;
                if (inputAdapter == null) inputAdapter = simManager.InputAdapter;
            }

            if (dataTable == null)
            {
                dataTable = SimulationDataTable.Instance;
            }

            if (inputAdapter == null && !inputAdapterSearchAttempted && simManager != null)
            {
                inputAdapterSearchAttempted = true;
                inputAdapter = simManager.GetComponent<SpikeInputAdapter>();
            }

            if (cameraFollow == null && !cameraFollowSearchAttempted)
            {
                cameraFollowSearchAttempted = true;
                Camera mainCam = Camera.main;
                if (mainCam != null)
                {
                    cachedWorldCamera = mainCam;
                    cameraFollow = mainCam.GetComponent<CameraFollow>();
                }
                if (cameraFollow == null)
                {
                    cameraFollow = FindAnyObjectByType<CameraFollow>();
                    if (cameraFollow != null && cachedWorldCamera == null)
                    {
                        cachedWorldCamera = cameraFollow.GetComponent<Camera>();
                    }
                }
            }

            if (courtVisualGuides == null)
            {
                courtVisualGuides = FindAnyObjectByType<TutorialCourtVisualGuides>();
            }

            if (ballFeedbackPresenter == null)
            {
                ballFeedbackPresenter = BallFeedbackPresenter.Instance;
            }
        }

        private void EnableStage2SpikeAssistAndRing()
        {
            SpikeNativeBridge.SetSpikeAssistEnabled(true);
            if (ballFeedbackPresenter == null)
            {
                ballFeedbackPresenter = BallFeedbackPresenter.Instance;
            }
            if (ballFeedbackPresenter != null)
            {
                if (!hasSavedBallPresenterTargetRingFlag)
                {
                    savedBallPresenterTargetRingFlag = ballFeedbackPresenter.EnableSpikeAssistTargetRing;
                    hasSavedBallPresenterTargetRingFlag = true;
                }
                ballFeedbackPresenter.EnableSpikeAssistTargetRing = true;
            }
        }

        private void RestoreNonStage2SpikeAssistSetting()
        {
            SpikeSettingsService.Instance?.ApplyNativeSpikeAssist();
            if (hasSavedBallPresenterTargetRingFlag && ballFeedbackPresenter != null)
            {
                ballFeedbackPresenter.EnableSpikeAssistTargetRing = savedBallPresenterTargetRingFlag;
            }
        }

        private void ForceRestoreNativeAndCameraState()
        {
            SpikeNativeBridge.SetTutorialMode(false, false, false);
            if (cameraFollow != null)
            {
                cameraFollow.ClearFixedCameraOverride();
            }
            SpikeSettingsService.Instance?.ApplyNativeSpikeAssist();
            if (hasSavedBallPresenterTargetRingFlag && ballFeedbackPresenter != null)
            {
                ballFeedbackPresenter.EnableSpikeAssistTargetRing = savedBallPresenterTargetRingFlag;
                hasSavedBallPresenterTargetRingFlag = false;
            }
        }

        private void UnsubscribeTick()
        {
            if (simManager != null)
            {
                simManager.OnTick -= HandleSimulationTick;
            }
        }

        private static bool IsEnglishSelected()
        {
            SpikeSettingsService svc = SpikeSettingsService.Instance;
            return svc != null && svc.IsEnglish;
        }

        private void SubscribeLanguageChanged()
        {
            UnsubscribeLanguageChanged();
            SpikeSettingsService svc = SpikeSettingsService.Instance;
            if (svc != null)
            {
                svc.OnLanguageChanged += HandleLanguageChanged;
                subscribedSettingsService = svc;
            }
        }

        private void UnsubscribeLanguageChanged()
        {
            if (subscribedSettingsService != null)
            {
                subscribedSettingsService.OnLanguageChanged -= HandleLanguageChanged;
                subscribedSettingsService = null;
            }
        }

        private void RefreshAllOverlayLocalizedTexts()
        {
            if (overlayCanvas == null)
            {
                return;
            }

            SpikeLocalizedText[] localizedNodes = overlayCanvas.GetComponentsInChildren<SpikeLocalizedText>(includeInactive: true);
            for (int i = 0; i < localizedNodes.Length; i++)
            {
                if (localizedNodes[i] != null)
                {
                    localizedNodes[i].RefreshNow();
                }
            }
        }

        private void HandleLanguageChanged(string _)
        {
            RefreshAllOverlayLocalizedTexts();
            RefreshProgressLabel();

            if (!IsActive && !IsTutorialCompleted)
            {
                return;
            }

            if (IsTutorialCompleted)
            {
                bool isEn = IsEnglishSelected();
                SetTitleAndInstruction(
                    isEn ? TitleCompletedEn : TitleCompleted,
                    isEn ? InstrCompletedEn : InstrCompleted);
                return;
            }

            if (CurrentStageIndex == 1)
            {
                RefreshStage1DynamicSelectorPrompt(forceUpdate: true);
            }
            else
            {
                GetDefaultPhaseTitleAndInstruction(CurrentStageIndex, CurrentPhaseIndex, out string defTitle, out string defInstr);
                ActivatePhaseTextMetadata(CurrentPhaseIndex, useSecondaryReadyText: false, defTitle, defInstr);
            }

            if (microToastRootGo != null && microToastRootGo.activeSelf)
            {
                Text activeToast = FindCurrentlyActiveToastText();
                if (activeToast != null && !string.IsNullOrEmpty(activeToast.text))
                {
                    CurrentFeedbackText = activeToast.text;
                }
            }
        }

        private Text FindCurrentlyActiveToastText()
        {
            if (IsToastNodeActive(sceneFeedbackTexts.cleanBumpText)) return sceneFeedbackTexts.cleanBumpText;
            if (IsToastNodeActive(sceneFeedbackTexts.holdBumpTipText)) return sceneFeedbackTexts.holdBumpTipText;
            if (IsToastNodeActive(sceneFeedbackTexts.missedFloorText)) return sceneFeedbackTexts.missedFloorText;
            if (IsToastNodeActive(sceneFeedbackTexts.lowStaminaShankText)) return sceneFeedbackTexts.lowStaminaShankText;
            if (IsToastNodeActive(sceneFeedbackTexts.lowStaminaHeldText)) return sceneFeedbackTexts.lowStaminaHeldText;
            if (IsToastNodeActive(sceneFeedbackTexts.slideSuccessText)) return sceneFeedbackTexts.slideSuccessText;
            if (IsToastNodeActive(sceneFeedbackTexts.needSlideText)) return sceneFeedbackTexts.needSlideText;
            if (IsToastNodeActive(sceneFeedbackTexts.spikeLightSuccessText)) return sceneFeedbackTexts.spikeLightSuccessText;
            if (IsToastNodeActive(sceneFeedbackTexts.spikeMediumSuccessText)) return sceneFeedbackTexts.spikeMediumSuccessText;
            if (IsToastNodeActive(sceneFeedbackTexts.spikeStrongSuccessText)) return sceneFeedbackTexts.spikeStrongSuccessText;
            if (IsToastNodeActive(sceneFeedbackTexts.retryLightText)) return sceneFeedbackTexts.retryLightText;
            if (IsToastNodeActive(sceneFeedbackTexts.retryMediumText)) return sceneFeedbackTexts.retryMediumText;
            if (IsToastNodeActive(sceneFeedbackTexts.retryStrongText)) return sceneFeedbackTexts.retryStrongText;
            if (IsToastNodeActive(sceneFeedbackTexts.netSmashSuccessText)) return sceneFeedbackTexts.netSmashSuccessText;
            if (IsToastNodeActive(sceneFeedbackTexts.needJumpSpikeText)) return sceneFeedbackTexts.needJumpSpikeText;
            if (IsToastNodeActive(sceneFeedbackTexts.hitNetRetryText)) return sceneFeedbackTexts.hitNetRetryText;
            if (IsToastNodeActive(sceneFeedbackTexts.sweetSpotSuccessText)) return sceneFeedbackTexts.sweetSpotSuccessText;
            if (IsToastNodeActive(sceneFeedbackTexts.sweetSpotRetryText)) return sceneFeedbackTexts.sweetSpotRetryText;
            return null;
        }

        private static bool IsToastNodeActive(Text node) => node != null && node.gameObject.activeSelf;

        // =====================================================================
        // 4-LAYER SCENE-BAKED UI BINDING + RUNTIME FALLBACK (ZERO UIButtonInputTest!)
        // =====================================================================
        private bool MatchesDedicatedSceneStage() =>
            !autoStartForDedicatedTutorialScene || CurrentStageIndex == DedicatedSceneStageIndex;

        private void EnsureOverlayUiBuilt()
        {
            EnsureEventSystemExistsOnce();

            if (overlayCanvas != null)
            {
                createdOverlayAtRuntime = false;
                overlayCanvasRect = overlayCanvas.transform as RectTransform;
                if (highlightRingRect == null && highlightRingGo != null)
                {
                    highlightRingRect = highlightRingGo.transform as RectTransform;
                }
                if (highlightRingImage == null && highlightRingGo != null)
                {
                    highlightRingImage = highlightRingGo.GetComponent<Image>();
                }
                if (highlightRingImage != null && highlightRingImage.sprite == null)
                {
                    EnsureProceduralRingSpriteCreated();
                    highlightRingImage.sprite = proceduralRingSprite;
                }
                if (skipButton != null)
                {
                    skipButton.onClick = new Button.ButtonClickedEvent();
                    skipButton.onClick.AddListener(HandleSkipPhaseUiButtonClicked);
                }
                if (scenePhaseIntros != null)
                {
                    for (int i = 0; i < scenePhaseIntros.Length; i++)
                    {
                        Button stripBtn = scenePhaseIntros[i].dialogueStripBtn;
                        if (stripBtn == null && scenePhaseIntros[i].dialogueRoot != null)
                        {
                            stripBtn = scenePhaseIntros[i].dialogueRoot.GetComponent<Button>();
                        }
                        if (stripBtn != null)
                        {
                            stripBtn.onClick = new Button.ButtonClickedEvent();
                            stripBtn.onClick.AddListener(AdvancePrePhaseDialogueToSpotlight);
                        }

                        Button advBtn = scenePhaseIntros[i].advanceDialogueBtn;
                        if (advBtn != null)
                        {
                            advBtn.onClick = new Button.ButtonClickedEvent();
                            advBtn.onClick.AddListener(AdvancePrePhaseDialogueToSpotlight);
                        }

                        Button skipSpotBtn = scenePhaseIntros[i].skipSpotlightBtn;
                        if (skipSpotBtn != null)
                        {
                            skipSpotBtn.onClick = new Button.ButtonClickedEvent();
                            skipSpotBtn.onClick.AddListener(SkipPrePhaseSpotlightImmediate);
                        }
                    }
                }
                if (exitButton != null)
                {
                    exitButton.onClick = new Button.ButtonClickedEvent();
                    exitButton.onClick.AddListener(HandleFinishAndExitClicked);
                }
                if (replayStage1Button != null)
                {
                    replayStage1Button.onClick = new Button.ButtonClickedEvent();
                    replayStage1Button.onClick.AddListener(HandleReplayStage1Clicked);
                }
                if (finishAndExitButton != null)
                {
                    finishAndExitButton.onClick = new Button.ButtonClickedEvent();
                    finishAndExitButton.onClick.AddListener(HandleFinishAndExitClicked);
                }
                UpgradeBakedTutorialOverlayLayout();
                return;
            }

            createdOverlayAtRuntime = true;
            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            GameObject canvasGo = new GameObject("TutorialOverlayCanvas");
            overlayCanvas = canvasGo.AddComponent<Canvas>();
            overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            overlayCanvas.sortingOrder = TutorialCanvasSortingOrder;
            overlayCanvasRect = (RectTransform)canvasGo.transform;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = CanvasMatchWidthOrHeight;

            canvasGo.AddComponent<GraphicRaycaster>();

            BuildHighlightRing(overlayCanvasRect);
            BuildTopTacticalCoachBanner(overlayCanvasRect, uiFont);
            BuildCompletionCard(overlayCanvasRect, uiFont);
        }

        private void UpgradeBakedTutorialOverlayLayout()
        {
            // UI-005: Elevate pre-phase dialogue banner into top-center court zone (y = 0.655..0.865)
            // so overlap with bottom gameplay touch controls (JUMP, BUMP, SLIDE, SPIKE, MovementSlider) is 0x0 px.
            if (scenePhaseIntros != null)
            {
                for (int i = 0; i < scenePhaseIntros.Length; i++)
                {
                    GameObject dlgGo = scenePhaseIntros[i].dialogueRoot;
                    if (dlgGo == null) continue;
                    RectTransform dlgRt = dlgGo.GetComponent<RectTransform>();
                    if (dlgRt != null)
                    {
                        dlgRt.anchorMin = new Vector2(0.08f, 0.655f);
                        dlgRt.anchorMax = new Vector2(0.92f, 0.865f);
                        dlgRt.offsetMin = Vector2.zero;
                        dlgRt.offsetMax = Vector2.zero;
                    }
                    Image stripBg = dlgGo.GetComponent<Image>();
                    if (stripBg != null)
                    {
                        stripBg.color = new Color(0.035f, 0.047f, 0.070f, 0.94f);
                    }
                    if (dlgGo.GetComponent<Outline>() == null)
                    {
                        Outline ol = dlgGo.AddComponent<Outline>();
                        ol.effectColor = new Color(GoldAccentColor.r, GoldAccentColor.g, GoldAccentColor.b, 0.42f);
                        ol.effectDistance = new Vector2(1.5f, -1.5f);
                    }
                    Text bodyTxt = scenePhaseIntros[i].dialogueBodyText;
                    if (bodyTxt != null)
                    {
                        bodyTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
                        bodyTxt.verticalOverflow = VerticalWrapMode.Truncate;
                        bodyTxt.resizeTextForBestFit = true;
                        bodyTxt.resizeTextMinSize = 18;
                        bodyTxt.resizeTextMaxSize = 27;
                        RectTransform bodyRt = bodyTxt.rectTransform;
                        bodyRt.anchorMin = new Vector2(0.035f, 0.12f);
                        bodyRt.anchorMax = new Vector2(0.775f, 0.78f);
                        bodyRt.offsetMin = Vector2.zero;
                        bodyRt.offsetMax = Vector2.zero;
                    }
                    Text spkTxt = scenePhaseIntros[i].speakerText;
                    if (spkTxt != null)
                    {
                        RectTransform spkRt = spkTxt.rectTransform;
                        spkRt.anchorMin = new Vector2(0.035f, 1f);
                        spkRt.anchorMax = new Vector2(0.775f, 1f);
                    }
                    Button advBtn = scenePhaseIntros[i].advanceDialogueBtn;
                    if (advBtn != null)
                    {
                        RectTransform advRt = advBtn.GetComponent<RectTransform>();
                        if (advRt != null)
                        {
                            advRt.anchorMin = new Vector2(0.965f, 0.44f);
                            advRt.anchorMax = new Vector2(0.965f, 0.44f);
                            advRt.pivot = new Vector2(1f, 0.5f);
                            advRt.anchoredPosition = Vector2.zero;
                            advRt.sizeDelta = new Vector2(236f, 64f);
                        }
                    }
                }
            }

            // UI-021: Enlarge SkipPhaseBtn to >= 176x54 ref px for comfortable mobile touch target
            if (skipButton != null)
            {
                RectTransform skipRt = skipButton.GetComponent<RectTransform>();
                if (skipRt != null)
                {
                    skipRt.sizeDelta = new Vector2(Mathf.Max(176f, skipRt.sizeDelta.x), Mathf.Max(54f, skipRt.sizeDelta.y));
                    if (skipRt.anchoredPosition.y > -58f && skipRt.anchoredPosition.y < 0f)
                    {
                        skipRt.anchoredPosition = new Vector2(skipRt.anchoredPosition.x, -60f);
                    }
                }
                Text skipLbl = skipButton.GetComponentInChildren<Text>(true);
                if (skipLbl != null)
                {
                    skipLbl.fontSize = Mathf.Max(20, skipLbl.fontSize);
                    skipLbl.resizeTextForBestFit = true;
                    skipLbl.resizeTextMinSize = 16;
                    skipLbl.resizeTextMaxSize = 21;
                }
            }
        }

        private void SyncTutorialActionButtonsDimming(bool shouldDim)
        {
            // Do NOT apply partial SpikeActionButtons root dimming (which missed scene-level Action_4 Bump and left
            // Bump glowing bright green during Stage 2 Spike & Stage 3 Jump+Spike lessons). Instead, keep root alpha
            // at 1.0 and let SetTutorialAllowedButtonMask highlight ONLY the taught button(s) while blocking raycasts during intro!
            if (!shouldDim && cachedActionButtonsDimGroup == null)
            {
                wasActionButtonsDimmedByIntro = false;
                return;
            }

            if (cachedActionButtonsDimGroup == null)
            {
                if (!gameObject.scene.isLoaded) return;
                GameObject actionRoot = GameObject.Find(P02ActionButtonBootstrap.RootName);
                if (actionRoot != null)
                {
                    cachedActionButtonsDimGroup = actionRoot.GetComponent<CanvasGroup>();
                    if (cachedActionButtonsDimGroup == null)
                    {
                        cachedActionButtonsDimGroup = actionRoot.AddComponent<CanvasGroup>();
                    }
                }
            }

            if (cachedActionButtonsDimGroup == null) return;

            bool touchControlsEnabled = SpikeSettingsService.Instance?.Current == null ||
                                        SpikeSettingsService.Instance.Current.useTouchControls;
            float targetAlpha = !touchControlsEnabled ? 0f : 1f;
            bool targetInteractive = touchControlsEnabled && !shouldDim;

            if (shouldDim == wasActionButtonsDimmedByIntro &&
                Mathf.Abs(cachedActionButtonsDimGroup.alpha - targetAlpha) < 0.01f &&
                cachedActionButtonsDimGroup.interactable == targetInteractive &&
                cachedActionButtonsDimGroup.blocksRaycasts == targetInteractive)
            {
                return;
            }

            wasActionButtonsDimmedByIntro = shouldDim;
            cachedActionButtonsDimGroup.alpha = targetAlpha;
            cachedActionButtonsDimGroup.interactable = targetInteractive;
            cachedActionButtonsDimGroup.blocksRaycasts = targetInteractive;
        }

        private void UpdateTutorialOverlaySafeArea()
        {
            if (overlayCanvas == null) return;
            Transform checklistTf = overlayCanvas.transform.Find("2_LeftObjectiveChecklist");
            RectTransform checklistRt = checklistTf as RectTransform;
            if (checklistRt == null) return;

            Rect safe = Spike.UI.Meta.MetaSafeAreaFitter.ComputeEffectiveSafeArea(Screen.width, Screen.height, Screen.safeArea);
            float scale = overlayCanvas.scaleFactor > 0.001f ? overlayCanvas.scaleFactor : 1f;
            float leftSafeCanvasPx = Mathf.Max(0f, safe.xMin / scale);
            float targetX = Mathf.Max(24f, leftSafeCanvasPx + 18f);
            if (Mathf.Abs(checklistRt.anchoredPosition.x - targetX) > 0.5f)
            {
                checklistRt.anchoredPosition = new Vector2(targetX, checklistRt.anchoredPosition.y);
            }
        }

        private void UpdateSpikeContextualHintPill(
            bool show,
            string text,
            Color textColor,
            Vector2 ringCanvasPos,
            float ringHalfH,
            float invScale)
        {
            if (!show)
            {
                if (runtimeSpikeHintPillRoot != null && runtimeSpikeHintPillRoot.gameObject.activeSelf)
                {
                    runtimeSpikeHintPillRoot.gameObject.SetActive(false);
                }
                return;
            }

            if (runtimeSpikeHintPillRoot == null && overlayCanvasRect != null)
            {
                GameObject pillGo = new GameObject("RuntimeSpikeDirectionalHintPill", typeof(RectTransform), typeof(Image), typeof(Outline));
                pillGo.transform.SetParent(overlayCanvasRect, false);
                runtimeSpikeHintPillRoot = pillGo.GetComponent<RectTransform>();
                runtimeSpikeHintPillRoot.anchorMin = Vector2.zero;
                runtimeSpikeHintPillRoot.anchorMax = Vector2.zero;
                runtimeSpikeHintPillRoot.pivot = new Vector2(0.5f, 0f);
                runtimeSpikeHintPillRoot.sizeDelta = new Vector2(380f, 40f);

                Image bg = pillGo.GetComponent<Image>();
                bg.color = new Color(0.04f, 0.052f, 0.075f, 0.94f);
                bg.raycastTarget = false;

                Outline ol = pillGo.GetComponent<Outline>();
                ol.effectColor = new Color(GoldAccentColor.r, GoldAccentColor.g, GoldAccentColor.b, 0.55f);
                ol.effectDistance = new Vector2(1.2f, -1.2f);

                Font boldFont = Spike.UI.Meta.SpikeMetaVisualFactory.GetBoldFont();
                runtimeSpikeHintPillText = CreateNonRaycastText(
                    runtimeSpikeHintPillRoot,
                    "HintLabel",
                    boldFont,
                    string.Empty,
                    18,
                    FontStyle.Normal,
                    TextAnchor.MiddleCenter,
                    GoldAccentColor,
                    Vector2.zero,
                    Vector2.one,
                    new Vector2(0.5f, 0.5f),
                    Vector2.zero,
                    new Vector2(-16f, -4f));
                runtimeSpikeHintPillText.resizeTextForBestFit = true;
                runtimeSpikeHintPillText.resizeTextMinSize = 14;
                runtimeSpikeHintPillText.resizeTextMaxSize = 18;
            }

            if (runtimeSpikeHintPillRoot == null || runtimeSpikeHintPillText == null) return;
            if (!runtimeSpikeHintPillRoot.gameObject.activeSelf)
            {
                runtimeSpikeHintPillRoot.gameObject.SetActive(true);
            }

            float maxCanvasX = Screen.width * invScale - 200f;
            float clampedX = Mathf.Clamp(ringCanvasPos.x, 200f, Mathf.Max(200f, maxCanvasX));
            runtimeSpikeHintPillRoot.anchoredPosition = new Vector2(clampedX, ringCanvasPos.y + ringHalfH + 10f);
            runtimeSpikeHintPillText.text = text;
            runtimeSpikeHintPillText.color = textColor;
        }

        private void SetContextualPrompt(
            TutorialActionPromptKind promptKind,
            TutorialWorldKeyTagKind tagKind,
            Vector3 worldTagPos)
        {
            activeWorldTagWorldPos = worldTagPos;

            if (activeActionPromptKind != promptKind ||
                (sceneContextualPrompts.bottomActionPillRoot != null &&
                 sceneContextualPrompts.bottomActionPillRoot.activeSelf != (promptKind != TutorialActionPromptKind.None)))
            {
                activeActionPromptKind = promptKind;
                ToggleIfDifferent(sceneContextualPrompts.promptMoveToFrameGo, promptKind == TutorialActionPromptKind.MoveToFrame);
                ToggleIfDifferent(sceneContextualPrompts.promptHoldBumpGo, promptKind == TutorialActionPromptKind.HoldBump);
                ToggleIfDifferent(sceneContextualPrompts.promptPressSlideGo, promptKind == TutorialActionPromptKind.PressSlide);
                ToggleIfDifferent(sceneContextualPrompts.promptSelectSpikeModeGo, promptKind == TutorialActionPromptKind.SelectSpikeMode);
                ToggleIfDifferent(sceneContextualPrompts.promptPressJumpGo, promptKind == TutorialActionPromptKind.PressJump);
                ToggleIfDifferent(sceneContextualPrompts.promptPressSpikeGo, promptKind == TutorialActionPromptKind.PressSpike);
                ToggleIfDifferent(sceneContextualPrompts.bottomActionPillRoot, promptKind != TutorialActionPromptKind.None);
            }

            if (activeWorldTagKind != tagKind)
            {
                activeWorldTagKind = tagKind;
                ToggleIfDifferent(sceneContextualPrompts.tagBumpGo, tagKind == TutorialWorldKeyTagKind.Bump);
                ToggleIfDifferent(sceneContextualPrompts.tagSlideGo, tagKind == TutorialWorldKeyTagKind.Slide);
                ToggleIfDifferent(sceneContextualPrompts.tagJumpGo, tagKind == TutorialWorldKeyTagKind.Jump);
                ToggleIfDifferent(sceneContextualPrompts.tagSpikeGo, tagKind == TutorialWorldKeyTagKind.Spike);
                if (tagKind == TutorialWorldKeyTagKind.None && sceneContextualPrompts.worldTagRoot != null)
                {
                    ToggleIfDifferent(sceneContextualPrompts.worldTagRoot.gameObject, false);
                }
            }
        }

        private static void ToggleIfDifferent(GameObject targetGo, bool shouldBeActive)
        {
            if (targetGo != null && targetGo.activeSelf != shouldBeActive)
            {
                targetGo.SetActive(shouldBeActive);
            }
        }

        private void ActivatePhaseTextMetadata(
            int phaseIndex,
            bool useSecondaryReadyText,
            string fallbackTitle,
            string fallbackInstruction)
        {
            if (MatchesDedicatedSceneStage())
            {
                // 4-Layer Scene-Baked UI: read (NEVER overwrite!) moveTitleText / dialogueBodyText / objectiveText
                string resolvedTitle = null;
                string resolvedInstruction = null;

                if (scenePhaseIntros != null && phaseIndex >= 0 && phaseIndex < scenePhaseIntros.Length)
                {
                    TutorialPhaseIntroRefs intro = scenePhaseIntros[phaseIndex];
                    if (intro.moveTitleText != null && !string.IsNullOrEmpty(intro.moveTitleText.text))
                    {
                        resolvedTitle = intro.moveTitleText.text;
                    }
                    if (intro.dialogueBodyText != null && !string.IsNullOrEmpty(intro.dialogueBodyText.text))
                    {
                        resolvedInstruction = intro.dialogueBodyText.text;
                    }
                }

                if (sceneChecklistItems != null && phaseIndex >= 0 && phaseIndex < sceneChecklistItems.Length)
                {
                    for (int i = 0; i < sceneChecklistItems.Length; i++)
                    {
                        ToggleIfDifferent(sceneChecklistItems[i].itemRoot, i == phaseIndex);
                    }

                    Text objText = sceneChecklistItems[phaseIndex].objectiveText;
                    if (string.IsNullOrEmpty(resolvedInstruction) && objText != null && !string.IsNullOrEmpty(objText.text))
                    {
                        resolvedInstruction = objText.text;
                    }
                    if (string.IsNullOrEmpty(resolvedTitle) && objText != null && !string.IsNullOrEmpty(objText.text))
                    {
                        resolvedTitle = objText.text;
                    }
                }

                if (!string.IsNullOrEmpty(resolvedTitle) || !string.IsNullOrEmpty(resolvedInstruction))
                {
                    CurrentTitleText = !string.IsNullOrEmpty(resolvedTitle) ? resolvedTitle : (fallbackTitle ?? string.Empty);
                    CurrentInstructionText = !string.IsNullOrEmpty(resolvedInstruction)
                        ? resolvedInstruction
                        : (fallbackInstruction ?? string.Empty);
                    return;
                }

                // Legacy scenePhasePrompts compatibility
                if (scenePhasePrompts != null &&
                    phaseIndex >= 0 &&
                    phaseIndex < scenePhasePrompts.Length &&
                    scenePhasePrompts[phaseIndex].phaseRoot != null)
                {
                    for (int i = 0; i < scenePhasePrompts.Length; i++)
                    {
                        ToggleIfDifferent(scenePhasePrompts[i].phaseRoot, i == phaseIndex);
                    }

                    TutorialPhaseScenePrompt activePrompt = scenePhasePrompts[phaseIndex];
                    if (activePrompt.secondaryReadyInstructionText != null)
                    {
                        if (activePrompt.instructionText != null)
                        {
                            ToggleIfDifferent(activePrompt.instructionText.gameObject, !useSecondaryReadyText);
                        }
                        ToggleIfDifferent(activePrompt.secondaryReadyInstructionText.gameObject, useSecondaryReadyText);
                    }
                    else if (activePrompt.instructionText != null)
                    {
                        ToggleIfDifferent(activePrompt.instructionText.gameObject, true);
                    }

                    CurrentTitleText = (activePrompt.titleText != null && !string.IsNullOrEmpty(activePrompt.titleText.text))
                        ? activePrompt.titleText.text
                        : (fallbackTitle ?? string.Empty);

                    Text activeInstrLabel = (useSecondaryReadyText && activePrompt.secondaryReadyInstructionText != null)
                        ? activePrompt.secondaryReadyInstructionText
                        : activePrompt.instructionText;
                    CurrentInstructionText = (activeInstrLabel != null && !string.IsNullOrEmpty(activeInstrLabel.text))
                        ? activeInstrLabel.text
                        : (fallbackInstruction ?? string.Empty);
                    return;
                }
            }

            if (scenePhasePrompts != null)
            {
                for (int i = 0; i < scenePhasePrompts.Length; i++)
                {
                    ToggleIfDifferent(scenePhasePrompts[i].phaseRoot, false);
                }
            }

            SetTitleAndInstruction(fallbackTitle, fallbackInstruction);
        }

        private void ShowToastFromSceneTemplate(Text activeToastText, string fallbackConst, Color fallbackColor)
        {
            string resolved = (activeToastText != null && !string.IsNullOrEmpty(activeToastText.text))
                ? activeToastText.text
                : (fallbackConst ?? string.Empty);
            CurrentFeedbackText = resolved;

            if (microToastRootGo != null && activeToastText != null)
            {
                DeactivateAllSceneFeedbackToastChildrenExcept(activeToastText);
                ToggleIfDifferent(activeToastText.gameObject, true);
                ToggleIfDifferent(microToastRootGo, true);
                microToastRemainingUnscaledSec = MicroToastDurationSeconds;
                return;
            }

            SetLegacyFeedback(resolved, fallbackColor);
        }

        private void HideMicroToastImmediate()
        {
            microToastRemainingUnscaledSec = 0f;
            CurrentFeedbackText = string.Empty;
            if (microToastRootGo != null)
            {
                DeactivateAllSceneFeedbackToastChildrenExcept(null);
                ToggleIfDifferent(microToastRootGo, false);
            }
        }

        private void DeactivateAllSceneFeedbackToastChildrenExcept(Text keepActive)
        {
            ToggleToastNode(sceneFeedbackTexts.cleanBumpText, keepActive);
            ToggleToastNode(sceneFeedbackTexts.holdBumpTipText, keepActive);
            ToggleToastNode(sceneFeedbackTexts.missedFloorText, keepActive);
            ToggleToastNode(sceneFeedbackTexts.lowStaminaShankText, keepActive);
            ToggleToastNode(sceneFeedbackTexts.lowStaminaHeldText, keepActive);
            ToggleToastNode(sceneFeedbackTexts.slideSuccessText, keepActive);
            ToggleToastNode(sceneFeedbackTexts.needSlideText, keepActive);
            ToggleToastNode(sceneFeedbackTexts.spikeLightSuccessText, keepActive);
            ToggleToastNode(sceneFeedbackTexts.spikeMediumSuccessText, keepActive);
            ToggleToastNode(sceneFeedbackTexts.spikeStrongSuccessText, keepActive);
            ToggleToastNode(sceneFeedbackTexts.retryLightText, keepActive);
            ToggleToastNode(sceneFeedbackTexts.retryMediumText, keepActive);
            ToggleToastNode(sceneFeedbackTexts.retryStrongText, keepActive);
            ToggleToastNode(sceneFeedbackTexts.netSmashSuccessText, keepActive);
            ToggleToastNode(sceneFeedbackTexts.needJumpSpikeText, keepActive);
            ToggleToastNode(sceneFeedbackTexts.hitNetRetryText, keepActive);
            ToggleToastNode(sceneFeedbackTexts.sweetSpotSuccessText, keepActive);
            ToggleToastNode(sceneFeedbackTexts.sweetSpotRetryText, keepActive);
        }

        private static void ToggleToastNode(Text node, Text keepActive)
        {
            if (node == null) return;
            bool shouldBeActive = ReferenceEquals(node, keepActive);
            if (node.gameObject.activeSelf != shouldBeActive)
            {
                node.gameObject.SetActive(shouldBeActive);
            }
        }

        private void RefreshChecklistAndProgressLabels()
        {
            RefreshProgressLabel();

            if (sceneChecklistItems == null ||
                CurrentPhaseIndex < 0 ||
                CurrentPhaseIndex >= sceneChecklistItems.Length ||
                !MatchesDedicatedSceneStage())
            {
                return;
            }

            for (int i = 0; i < sceneChecklistItems.Length; i++)
            {
                ToggleIfDifferent(sceneChecklistItems[i].itemRoot, i == CurrentPhaseIndex);
            }

            TutorialChecklistItemRefs item = sceneChecklistItems[CurrentPhaseIndex];
            int c = Mathf.Clamp(CompletedRepsInPhase, 0, 5);
            int r = Mathf.Clamp(RequiredRepsInPhase, 1, 5);
            bool done = c >= r;

            if (item.counterText != null)
            {
                item.counterText.text = PrebuiltChecklistCounters[c, r];
            }
            if (item.statusIconText != null)
            {
                item.statusIconText.text = done ? ChecklistStatusDoneSymbol : ChecklistStatusPendingSymbol;
                item.statusIconText.color = done ? ChecklistDoneIconTextColor : ChecklistPendingIconTextColor;
            }
            if (item.statusIconBg != null)
            {
                item.statusIconBg.color = done ? ChecklistDoneIconBgColor : ChecklistPendingIconBgColor;
            }
        }

        private static void GetDefaultPhaseTitleAndInstruction(
            int stageIndex,
            int phaseIndex,
            out string title,
            out string instruction)
        {
            bool isEn = IsEnglishSelected();
            if (stageIndex == 0)
            {
                if (phaseIndex == 0)
                {
                    title = isEn ? TitleStage0Phase0En : TitleStage0Phase0;
                    instruction = isEn ? InstrStage0Phase0En : InstrStage0Phase0;
                    return;
                }
                if (phaseIndex == 1)
                {
                    title = isEn ? TitleStage0Phase1En : TitleStage0Phase1;
                    instruction = isEn ? InstrStage0Phase1En : InstrStage0Phase1;
                    return;
                }
                title = isEn ? TitleStage0Phase2En : TitleStage0Phase2;
                instruction = isEn ? InstrStage0Phase2En : InstrStage0Phase2;
                return;
            }
            if (stageIndex == 1)
            {
                if (phaseIndex == 0)
                {
                    title = isEn ? TitleStage1Phase0En : TitleStage1Phase0;
                    instruction = isEn ? InstrStage1Phase0SelectEn : InstrStage1Phase0Select;
                    return;
                }
                if (phaseIndex == 1)
                {
                    title = isEn ? TitleStage1Phase1En : TitleStage1Phase1;
                    instruction = isEn ? InstrStage1Phase1SelectEn : InstrStage1Phase1Select;
                    return;
                }
                title = isEn ? TitleStage1Phase2En : TitleStage1Phase2;
                instruction = isEn ? InstrStage1Phase2SelectEn : InstrStage1Phase2Select;
                return;
            }
            if (phaseIndex == 0)
            {
                title = isEn ? TitleStage2Phase0En : TitleStage2Phase0;
                instruction = isEn ? InstrStage2Phase0En : InstrStage2Phase0;
                return;
            }
            title = isEn ? TitleStage2Phase1En : TitleStage2Phase1;
            instruction = isEn ? InstrStage2Phase1En : InstrStage2Phase1;
        }

        // =====================================================================
        // LEGACY / RUNTIME-FALLBACK OVERLAY BUILDERS (FOR New Scene.unity TESTS)
        // =====================================================================
        private void EnsureProceduralRingSpriteCreated()
        {
            if (proceduralRingSprite != null)
            {
                return;
            }
            if (proceduralRingTexture == null)
            {
                proceduralRingTexture = BuildProceduralHollowRingTexture(HighlightRingTexSize);
            }
            proceduralRingSprite = Sprite.Create(
                proceduralRingTexture,
                new Rect(0f, 0f, HighlightRingTexSize, HighlightRingTexSize),
                new Vector2(0.5f, 0.5f),
                100f);
        }

        private static void EnsureEventSystemExistsOnce()
        {
            if (!Application.isPlaying || EventSystem.current != null)
            {
                return;
            }
            if (FindAnyObjectByType<EventSystem>() != null)
            {
                return;
            }

            GameObject esGo = new GameObject("TutorialEventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<StandaloneInputModule>();
        }

        private void BuildHighlightRing(RectTransform parent)
        {
            EnsureProceduralRingSpriteCreated();

            highlightRingGo = new GameObject("TutorialControlHighlightRing");
            highlightRingGo.transform.SetParent(parent, worldPositionStays: false);

            highlightRingRect = highlightRingGo.AddComponent<RectTransform>();
            highlightRingRect.anchorMin = Vector2.zero;
            highlightRingRect.anchorMax = Vector2.zero;
            highlightRingRect.pivot = new Vector2(0.5f, 0.5f);
            highlightRingRect.sizeDelta = new Vector2(140f, 140f);

            highlightRingImage = highlightRingGo.AddComponent<Image>();
            highlightRingImage.sprite = proceduralRingSprite;
            highlightRingImage.raycastTarget = false;
            highlightRingImage.color = GoldAccentColor;

            highlightRingGo.SetActive(false);
        }

        public static Texture2D BuildProceduralHollowRingTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color32[] pixels = new Color32[size * size];
            float center = (size - 1) * 0.5f;
            float outerR = center - 1.5f;
            float innerR = outerR - 7.5f;

            for (int y = 0; y < size; y++)
            {
                float dy = y - center;
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float outerEdge = Mathf.Clamp01(outerR - dist + 1.2f);
                    float innerEdge = Mathf.Clamp01(dist - innerR + 1.2f);
                    float ringAlpha = outerEdge * innerEdge;
                    float softGlow = Mathf.Clamp01(1f - Mathf.Abs(dist - (innerR + outerR) * 0.5f) / 9f) * 0.35f;
                    byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp01(ringAlpha + softGlow) * 255f), 0, 255);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
            return tex;
        }

        private void BuildTopTacticalCoachBanner(RectTransform parent, Font font)
        {
            topBannerRootGo = new GameObject("TopTacticalCoachBanner");
            topBannerRootGo.transform.SetParent(parent, worldPositionStays: false);

            RectTransform bannerRect = topBannerRootGo.AddComponent<RectTransform>();
            bannerRect.anchorMin = new Vector2(0.5f, 1f);
            bannerRect.anchorMax = new Vector2(0.5f, 1f);
            bannerRect.pivot = new Vector2(0.5f, 1f);
            bannerRect.anchoredPosition = new Vector2(0f, -92f);
            bannerRect.sizeDelta = new Vector2(1340f, 196f);

            Image panelBg = topBannerRootGo.AddComponent<Image>();
            panelBg.color = PanelDarkGlassColor;
            panelBg.raycastTarget = false;

            CreateSolidDecorRect(bannerRect, "GoldTopAccent", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -3f), new Vector2(0f, 3f), GoldAccentColor);

            string[] tabTitlesVi =
            {
                "1. Đỡ bóng & Thể lực",
                "2. Quỹ đạo Đập bóng",
                "3. Nhảy Đập & Điểm Ngọt"
            };
            string[] tabTitlesEn =
            {
                "1. Defense & Stamina",
                "2. Spike Trajectories",
                "3. Jump Spike & Timing"
            };

            float tabStartX = 14f;
            const float tabWidth = 258f;
            const float tabHeight = 42f;
            const float tabGap = 8f;

            for (int i = 0; i < StageCount; i++)
            {
                int capturedStage = i;
                Button btn = CreateStandardButton(
                    bannerRect,
                    "StageTab_" + i,
                    font,
                    tabTitlesVi[i],
                    18,
                    new Vector2(0f, 1f),
                    new Vector2(0f, 1f),
                    new Vector2(0f, 1f),
                    new Vector2(tabStartX + i * (tabWidth + tabGap), -10f),
                    new Vector2(tabWidth, tabHeight),
                    InactiveTabBgColor,
                    InactiveTabTextColor,
                    out Image bgImg,
                    out Text txt);

                AttachRuntimeLocalizedText(txt, tabTitlesVi[i], tabTitlesEn[i]);
                btn.onClick.AddListener(() => RequestStageChange(capturedStage));
                stageTabButtons[i] = btn;
                stageTabBackgrounds[i] = bgImg;
                stageTabLabels[i] = txt;
            }

            progressBadgeLabel = CreateNonRaycastText(
                bannerRect,
                "ProgressBadge",
                font,
                IsEnglishSelected() ? "PROGRESS: 0/2" : "TIẾN ĐỘ: 0/2",
                20,
                FontStyle.Bold,
                TextAnchor.MiddleRight,
                GoldAccentColor,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-312f, -10f),
                new Vector2(204f, 42f));

            skipButton = CreateStandardButton(
                bannerRect,
                "SkipPhaseBtn",
                font,
                "Bỏ qua ▸",
                19,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-146f, -10f),
                new Vector2(156f, 42f),
                new Color32(36, 48, 66, 245),
                new Color32(236, 242, 250, 255),
                out _,
                out Text skipBtnLabel);
            AttachRuntimeLocalizedText(skipBtnLabel, "Bỏ qua ▸", "Skip ▸");
            skipButton.onClick.AddListener(HandleSkipPhaseUiButtonClicked);

            exitButton = CreateStandardButton(
                bannerRect,
                "ExitTutorialBtn",
                font,
                "✕ Thoát",
                19,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-14f, -10f),
                new Vector2(124f, 42f),
                new Color32(118, 32, 42, 242),
                Color.white,
                out _,
                out Text exitBtnLabel);
            AttachRuntimeLocalizedText(exitBtnLabel, "✕ Thoát", "✕ Exit");
            exitButton.onClick.AddListener(HandleFinishAndExitClicked);

            titleLabel = CreateNonRaycastText(
                bannerRect,
                "StageTitleText",
                font,
                string.Empty,
                24,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                GoldAccentColor,
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -60f),
                new Vector2(-32f, 34f));

            instructionLabel = CreateNonRaycastText(
                bannerRect,
                "StageInstructionText",
                font,
                string.Empty,
                22,
                FontStyle.Normal,
                TextAnchor.UpperLeft,
                new Color32(242, 246, 252, 255),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -98f),
                new Vector2(-32f, 86f));

            feedbackPillGo = new GameObject("LiveFeedbackPill");
            feedbackPillGo.transform.SetParent(bannerRect, worldPositionStays: false);
            RectTransform pillRect = feedbackPillGo.AddComponent<RectTransform>();
            pillRect.anchorMin = new Vector2(0.5f, 0f);
            pillRect.anchorMax = new Vector2(0.5f, 0f);
            pillRect.pivot = new Vector2(0.5f, 1f);
            pillRect.anchoredPosition = new Vector2(0f, -8f);
            pillRect.sizeDelta = new Vector2(1040f, 58f);

            Image pillBg = feedbackPillGo.AddComponent<Image>();
            pillBg.color = FeedbackPillBgColor;
            pillBg.raycastTarget = false;

            feedbackLabel = CreateNonRaycastText(
                pillRect,
                "FeedbackText",
                font,
                string.Empty,
                23,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                CyanFeedbackColor,
                Vector2.zero,
                Vector2.one,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(-24f, 0f));

            feedbackPillGo.SetActive(false);
        }

        private void BuildCompletionCard(RectTransform parent, Font font)
        {
            completionCardRootGo = new GameObject("StageCompleteCard");
            completionCardRootGo.transform.SetParent(parent, worldPositionStays: false);

            RectTransform cardRect = completionCardRootGo.AddComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.anchoredPosition = new Vector2(0f, -12f);
            cardRect.sizeDelta = new Vector2(740f, 350f);

            Image cardBg = completionCardRootGo.AddComponent<Image>();
            cardBg.color = new Color(0.05f, 0.068f, 0.095f, 0.96f);
            cardBg.raycastTarget = true;

            CreateSolidDecorRect(cardRect, "CompletionGoldTop", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -4f), new Vector2(0f, 4f), GoldAccentColor);

            Text headerTxt = CreateNonRaycastText(
                cardRect,
                "CompletionHeader",
                font,
                TitleCompletedViShort,
                34,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                GoldAccentColor,
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -24f),
                new Vector2(-40f, 48f));
            AttachRuntimeLocalizedText(headerTxt, TitleCompletedViShort, TitleCompletedEn);

            Text summaryTxt = CreateNonRaycastText(
                cardRect,
                "CompletionSummary",
                font,
                InstrCompletedViShort,
                24,
                FontStyle.Normal,
                TextAnchor.MiddleCenter,
                new Color32(230, 236, 245, 255),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -86f),
                new Vector2(-48f, 150f));
            summaryTxt.lineSpacing = 1.15f;
            AttachRuntimeLocalizedText(summaryTxt, InstrCompletedViShort, InstrCompletedEn);

            replayStage1Button = CreateStandardButton(
                cardRect,
                "ReplayStage1Btn",
                font,
                "↺ Tập Lại Màn 1",
                23,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(1f, 0f),
                new Vector2(-14f, 24f),
                new Vector2(230f, 58f),
                new Color32(34, 46, 64, 255),
                Color.white,
                out _,
                out Text replayBtnLabel);
            AttachRuntimeLocalizedText(replayBtnLabel, "↺ Tập Lại Màn 1", "↺ Replay Stage 1");
            replayStage1Button.onClick.AddListener(HandleReplayStage1Clicked);

            finishAndExitButton = CreateStandardButton(
                cardRect,
                "FinishAndExitBtn",
                font,
                "✓ Hoàn Tất",
                23,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 0f),
                new Vector2(14f, 24f),
                new Vector2(230f, 58f),
                ActiveTabBgColor,
                ActiveTabTextColor,
                out _,
                out Text finishBtnLabel);
            AttachRuntimeLocalizedText(finishBtnLabel, "✓ Hoàn Tất", "✓ Finish");
            finishAndExitButton.onClick.AddListener(HandleFinishAndExitClicked);

            completionCardRootGo.SetActive(false);
        }

        private static void AttachRuntimeLocalizedText(Text target, string viText, string enText)
        {
            if (target == null) return;
            SpikeLocalizedText loc = target.gameObject.GetComponent<SpikeLocalizedText>();
            if (loc == null)
            {
                loc = target.gameObject.AddComponent<SpikeLocalizedText>();
            }
            loc.Configure(target, viText, enText);
        }

        public void HandleReplayStage1Clicked()
        {
            RequestStageChange(0);
        }

        public void HandleFinishAndExitClicked()
        {
            if (SpikeMetaSession.Mode == MetaMatchMode.Tutorial)
            {
                MetaReturnPanel targetPanel = SpikeMetaSession.ReturnPanelOnExit;
                EndTutorial(restoreNormalMatch: false);
                SpikeMetaSession.ReturnToMainMenu(targetPanel);
                return;
            }

            if (SpikeMetaSession.Mode == MetaMatchMode.PvE && SpikeMetaSession.IsActiveStageTutorial)
            {
                EndTutorial(restoreNormalMatch: false);
                SpikeMetaSession.ReturnToMainMenu(MetaReturnPanel.PvEStageSelect);
                return;
            }

            if (simManager != null)
            {
                simManager.StopInteractiveTutorial(restoreNormalMatch: true);
            }
            else
            {
                EndTutorial(restoreNormalMatch: true);
            }
        }

        private void SetTitleAndInstruction(string title, string instruction)
        {
            CurrentTitleText = title ?? string.Empty;
            CurrentInstructionText = instruction ?? string.Empty;
            if (titleLabel != null)
            {
                if (!titleLabel.gameObject.activeSelf) titleLabel.gameObject.SetActive(true);
                titleLabel.text = CurrentTitleText;
            }
            if (instructionLabel != null)
            {
                if (!instructionLabel.gameObject.activeSelf) instructionLabel.gameObject.SetActive(true);
                instructionLabel.text = CurrentInstructionText;
            }
        }

        private void SetLegacyFeedback(string feedback, Color color)
        {
            CurrentFeedbackText = feedback ?? string.Empty;
            if (feedbackPillGo == null || feedbackLabel == null)
            {
                return;
            }

            bool hasFeedback = !string.IsNullOrEmpty(CurrentFeedbackText);
            if (feedbackPillGo.activeSelf != hasFeedback)
            {
                feedbackPillGo.SetActive(hasFeedback);
            }
            if (hasFeedback)
            {
                feedbackLabel.text = CurrentFeedbackText;
                feedbackLabel.color = color;
            }
        }

        private void RefreshStageTabVisuals()
        {
            for (int i = 0; i < StageCount; i++)
            {
                bool active = i == CurrentStageIndex;
                if (stageTabBackgrounds[i] != null)
                {
                    stageTabBackgrounds[i].color = active ? ActiveTabBgColor : InactiveTabBgColor;
                }
                if (stageTabLabels[i] != null)
                {
                    stageTabLabels[i].color = active ? ActiveTabTextColor : InactiveTabTextColor;
                }
            }
        }

        private void RefreshProgressLabel()
        {
            if (progressBadgeLabel == null)
            {
                return;
            }

            int c = Mathf.Clamp(CompletedRepsInPhase, 0, 5);
            int r = Mathf.Clamp(RequiredRepsInPhase, 0, 5);
            progressBadgeLabel.text = IsEnglishSelected()
                ? PrebuiltProgressLabelsEn[c, r]
                : PrebuiltProgressLabels[c, r];
        }

        private static string[,] BuildProgressLookupTable(bool isEnglish)
        {
            string prefix = isEnglish ? "PROGRESS: " : "TIẾN ĐỘ: ";
            string[,] table = new string[6, 6];
            for (int c = 0; c <= 5; c++)
            {
                for (int r = 0; r <= 5; r++)
                {
                    table[c, r] = prefix + c + "/" + r;
                }
            }
            return table;
        }

        private static string[,] BuildChecklistCounterLookupTable()
        {
            string[,] table = new string[6, 6];
            for (int c = 0; c <= 5; c++)
            {
                for (int r = 0; r <= 5; r++)
                {
                    table[c, r] = "(" + c + " / " + r + ")";
                }
            }
            return table;
        }

        private static void CreateSolidDecorRect(
            RectTransform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 anchoredPos,
            Vector2 sizeDelta,
            Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, worldPositionStays: false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            Image img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
        }

        private static Text CreateNonRaycastText(
            RectTransform parent,
            string name,
            Font font,
            string initialText,
            int fontSize,
            FontStyle style,
            TextAnchor alignment,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPos,
            Vector2 sizeDelta)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, worldPositionStays: false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            Text txt = go.AddComponent<Text>();
            txt.font = font;
            txt.text = initialText;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.alignment = alignment;
            txt.color = color;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            return txt;
        }

        private static Button CreateStandardButton(
            RectTransform parent,
            string name,
            Font font,
            string label,
            int fontSize,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPos,
            Vector2 sizeDelta,
            Color bgColor,
            Color textColor,
            out Image bgImage,
            out Text labelText)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, worldPositionStays: false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            bgImage = go.AddComponent<Image>();
            bgImage.color = bgColor;
            bgImage.raycastTarget = true;

            Button button = go.AddComponent<Button>();
            button.targetGraphic = bgImage;

            labelText = CreateNonRaycastText(
                rt,
                "Label",
                font,
                label,
                fontSize,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                textColor,
                Vector2.zero,
                Vector2.one,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(-8f, 0f));

            return button;
        }
    }
}

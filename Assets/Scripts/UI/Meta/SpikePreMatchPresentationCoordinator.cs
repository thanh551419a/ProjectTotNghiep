using System;
using System.Collections;
using System.Collections.Generic;
using Simulation;
using Spike.Meta;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Spike.UI.Meta
{
    public enum PreMatchFlowState
    {
        Idle = 0,
        CandidatesPrepared = 1,
        WagerSelected = 2,
        StageSelected = 3,
        MatchValidated = 4,
        MatchLocked = 5,
        SlotReelSpinning = 6,
        SlotReelStopped = 7,
        RivalReveal = 8,
        OpponentReveal = 9,
        VersusIntro = 10,
        Loading = 11,
        SceneTransition = 12,
        GameplayEntered = 13,
        Failed = 14
    }

    [Serializable]
    public sealed class PreMatchTimingConfig
    {
        [Header("Opaque Black Entry & Twin-Frame Staging")]
        public float fadeToBlackDuration = 0.16f;
        public float twinFramesPreSpinHoldDuration = 0.14f;

        [Header("PvP Vertical Slot Reel (~4.5s total with PLEASE WAIT)")]
        public float slotAccelDuration = 0.45f;
        public float slotFastDuration = 1.95f;
        public float slotDecelDuration = 1.95f;
        public float slotLandingDuration = 0.15f;
        public int slotTargetSteps = 38;
        public float slotCellStepY = 152f;

        [Header("Opponent Reveal (~2.0s)")]
        public float opponentRevealDuration = 2.00f;

        [Header("Shared Versus Introduction (~2.0s)")]
        public float versusIntroDuration = 2.00f;
        public float versusImpactShakeAmplitudePx = 14f;
        public float versusImpactShakeDuration = 0.24f;

        [Header("Shared Loading Overlay (~2.0s normal)")]
        public float loadingTargetDuration = 2.00f;
        public float loadingReadyHoldCap = 0.82f;
        public float loadingSlowMaxCreepCap = 0.85f;
        public float loadingCompleteFillDuration = 0.22f;
        public float courtReadinessMaxWaitDuration = 1.50f;

        public float TotalSlotSpinMoveDuration =>
            Mathf.Max(0.15f, slotAccelDuration + slotFastDuration + slotDecelDuration);

        public float TotalSlotReelDuration =>
            TotalSlotSpinMoveDuration + Mathf.Max(0.04f, slotLandingDuration);
    }

    /// <summary>
    /// Immutable presentation-side snapshot locked once at MatchLocked before any animation starts.
    /// Guarantees 100% match-context integrity across Slot-Reel, Reveal, Versus, Loading, and Gameplay.
    /// </summary>
    public sealed class PreMatchLockedContext
    {
        public readonly MetaMatchMode Mode;
        public readonly string TargetCourtSceneName;
        public readonly string EnvironmentName;
        public readonly string StageId;
        public readonly int StageNumber;
        public readonly int PvpWagerDiamonds;
        public readonly string PvpRivalId;
        public readonly int PvpRivalPoolIndex;

        public readonly string PlayerCharacterId;
        public readonly string PlayerName;
        public readonly string PlayerRarity;
        public readonly string PlayerClassCode;
        public readonly string PlayerClassFullLabel;
        public readonly string PlayerJerseyTag;
        public readonly int PlayerLevel;
        public readonly CharacterSimStats PlayerStats;
        public readonly Sprite PlayerPortraitSprite;
        public readonly Color PlayerRarityColor;

        public readonly string OpponentId;
        public readonly string OpponentName;
        public readonly string OpponentRarity;
        public readonly string OpponentClassCode;
        public readonly string OpponentClassFullLabel;
        public readonly string OpponentJerseyTag;
        public readonly int OpponentLevel; // > 0 when applicable, 0 otherwise
        public readonly CharacterSimStats OpponentStats;
        public readonly Sprite OpponentPortraitSprite;
        public readonly Color OpponentRarityColor;

        public PreMatchLockedContext(
            MetaMatchMode mode,
            string targetCourtSceneName,
            string environmentName,
            string stageId,
            int stageNumber,
            int pvpWagerDiamonds,
            string pvpRivalId,
            int pvpRivalPoolIndex,
            string playerCharacterId,
            string playerName,
            string playerRarity,
            string playerClassCode,
            string playerClassFullLabel,
            string playerJerseyTag,
            int playerLevel,
            CharacterSimStats playerStats,
            Sprite playerPortraitSprite,
            Color playerRarityColor,
            string opponentId,
            string opponentName,
            string opponentRarity,
            string opponentClassCode,
            string opponentClassFullLabel,
            string opponentJerseyTag,
            int opponentLevel,
            CharacterSimStats opponentStats,
            Sprite opponentPortraitSprite,
            Color opponentRarityColor)
        {
            Mode = mode;
            TargetCourtSceneName = targetCourtSceneName;
            EnvironmentName = environmentName;
            StageId = stageId;
            StageNumber = stageNumber;
            PvpWagerDiamonds = pvpWagerDiamonds;
            PvpRivalId = pvpRivalId;
            PvpRivalPoolIndex = pvpRivalPoolIndex;

            PlayerCharacterId = playerCharacterId;
            PlayerName = playerName ?? "PLAYER";
            PlayerRarity = string.IsNullOrWhiteSpace(playerRarity) ? "C" : playerRarity.Trim().ToUpperInvariant();
            PlayerClassCode = string.IsNullOrWhiteSpace(playerClassCode) ? "WS" : playerClassCode.Trim();
            PlayerClassFullLabel = playerClassFullLabel ?? "WS • WING SPIKER";
            PlayerJerseyTag = playerJerseyTag ?? "#07";
            PlayerLevel = Mathf.Max(1, playerLevel);
            PlayerStats = new CharacterSimStats(playerStats.attack, playerStats.defense, playerStats.speed, playerStats.jump);
            PlayerPortraitSprite = playerPortraitSprite;
            PlayerRarityColor = playerRarityColor;

            OpponentId = opponentId ?? "opponent";
            OpponentName = opponentName ?? "OPPONENT";
            OpponentRarity = string.IsNullOrWhiteSpace(opponentRarity) ? "C" : opponentRarity.Trim().ToUpperInvariant();
            OpponentClassCode = string.IsNullOrWhiteSpace(opponentClassCode) ? "MB" : opponentClassCode.Trim();
            OpponentClassFullLabel = opponentClassFullLabel ?? "MB • MIDDLE BLOCKER";
            OpponentJerseyTag = opponentJerseyTag ?? "#01";
            OpponentLevel = Mathf.Max(0, opponentLevel);
            OpponentStats = new CharacterSimStats(opponentStats.attack, opponentStats.defense, opponentStats.speed, opponentStats.jump);
            OpponentPortraitSprite = opponentPortraitSprite;
            OpponentRarityColor = opponentRarityColor;
        }
    }

    [DisallowMultipleComponent]
    public sealed class SpikePreMatchPresentationCoordinator : MonoBehaviour, IMetaEscapeHandler
    {
        public const int OverlaySortingOrder = 960;
        public const float DiagonalSlantTan = 0.28f;
        private const int PreGuardCellCount = 2;
        private const int PostGuardCellCount = 2;

        private static readonly Vector2 TwinFrameSize = new Vector2(516f, 820f);
        private static readonly Vector2 TwinViewportSize = new Vector2(336f, 384f);
        private static readonly Vector2 TwinSelectionFrameSize = new Vector2(276f, 150f);
        private static readonly Vector2 TwinCellSize = new Vector2(252f, 134f);
        private const float TwinFrameHorizontalOffset = 372f;
        private const float TwinFrameVerticalOffset = -4f;
        private const float TwinViewportCenterY = 148f;

        private struct ReelAvatarSeed
        {
            public string id;
            public string rarity;
            public Color rarityColor;
            public Sprite portraitSprite;
        }

        private struct ReelCellView
        {
            public int logicalIndex;
            public string entryId;
            public string rarity;
            public RectTransform root;
            public Image rarityBg;
            public Image border;
            public Image portraitImage;
        }

        private struct RevealStatRowView
        {
            public RectTransform root;
            public Text labelText;
            public Text valueText;
            public Image barFill;
        }

        private static SpikePreMatchPresentationCoordinator instance;

        [SerializeField] private PreMatchTimingConfig timing = new PreMatchTimingConfig();

        private Canvas overlayCanvas;
        private CanvasGroup overlayCanvasGroup;
        private Image fullScreenBlocker;
        private RectTransform fullBleedRoot;
        private RectTransform safeContentRoot;
        private MetaSafeAreaFitter safeAreaFitter;

        // 1. Unified Twin-Frame Matchmaking & In-Place Reveal Stage (Opaque Black Screen)
        private RectTransform slotReelViewRoot;
        private CanvasGroup twinStageCanvasGroup;

        // 1A. Left Twin Frame (Player Character — Matching Slot-Reel Frame Architecture)
        private RectTransform leftPlayerHousing;
        private Image leftPlayerHousingBorder;
        private Text leftPlayerHeaderText;
        private RectTransform leftPlayerViewportRect;
        private RectMask2D leftPlayerViewportMask;
        private Image leftPlayerCenterRarityPlate;
        private Image leftPlayerCenterPlateBorder;
        private Image leftPlayerAvatarImage;
        private Image leftPlayerUpperGhostAvatar;
        private Image leftPlayerLowerGhostAvatar;
        private RectTransform leftPlayerSelectionFrame;
        private Image leftPlayerSelectionBorder;
        private SerializedRarityBadge leftPlayerRarityBadge;
        private Text leftPlayerNameText;
        private Text leftPlayerOvrText;
        private Text leftPlayerMetaText;
        private readonly RevealStatRowView[] leftPlayerStatRows = new RevealStatRowView[4];

        // 1B. Center Matchup & Wager Column (Between Left & Right Twin Frames)
        private RectTransform centerMatchupCol;
        private RectTransform centerVsMedallionRoot;
        private RectTransform slotWagerPillRoot;
        private Text slotWagerCaptionText;
        private Text slotWagerTagText;

        // 1C. Right Twin Frame (Rival Vertical Slot-Reel + In-Place Dossier Reveal)
        private RectTransform slotMachineHousing;
        private Image rightHousingBorder;
        private Text slotHeaderTitleText;
        private RectTransform slotViewportMaskRect;
        private RectMask2D slotViewportMask;
        private RectTransform reelStripContent;
        private RectTransform centralSelectionFrame;
        private Image centralSelectionBorder;
        private Image centralSelectionFlash;
        private readonly List<ReelCellView> reelCells = new List<ReelCellView>(32);

        // Mystery Placeholder in Right Frame Bottom Zone while Spinning (Zero Rival Leak!)
        private RectTransform rivalSearchingPlaceholderRoot;
        private SerializedRarityBadge rivalMysteryBadge;
        private Text rivalMysteryNameText;
        private Text rivalMysteryOvrText;
        private Text rivalMysteryMetaText;
        private readonly Text[] rivalMysteryStatValueTexts = new Text[4];

        // 2. In-Place Opponent Reveal Hierarchy (Anchored inside Right Twin Frame — Inactive During Spin!)
        private RectTransform revealViewRoot;
        private CanvasGroup revealCanvasGroup;
        private RectTransform revealCardRect;
        private Image revealCardBorder;
        private RectTransform revealPortraitSocket;
        private Image revealPortraitRarityPlate;
        private Image revealPortraitBorder;
        private Image revealPortraitAura;
        private Image revealPortraitImage;
        private SerializedRarityBadge revealRarityBadge;
        private Text revealEyebrowText;
        private Text revealOpponentNameText;
        private Text revealOpponentMetaText;
        private Text revealOvrValueText;
        private readonly RevealStatRowView[] revealStatRows = new RevealStatRowView[4];

        // 3. Shared Anime Diagonal Versus Hierarchy
        private RectTransform versusViewRoot;
        private RectTransform versusShakeContainer;
        private DiagonalSplitRegionGraphic playerDiagonalBg;
        private DiagonalSplitRegionGraphic opponentDiagonalBg;
        private RectTransform playerFaceMaskRect;
        private RectTransform opponentFaceMaskRect;
        private RectTransform playerFaceSlideRect;
        private RectTransform opponentFaceSlideRect;
        private Image playerFaceImage;
        private Image opponentFaceImage;
        private DiagonalLightningSlashGraphic diagonalLightning;
        private readonly AngledEnergyStreakGraphic[] energyStreaks = new AngledEnergyStreakGraphic[6];
        private readonly RectTransform[] energyStreakRects = new RectTransform[6];
        private Image versusImpactFlashImage;

        private RectTransform versusSafeOverlayRoot;
        private RectTransform versusPlayerCardRect;
        private Image versusPlayerCardBorder;
        private SerializedRarityBadge versusPlayerRarityBadge;
        private Text versusPlayerNameText;
        private Text versusPlayerMetaText;

        private RectTransform versusOpponentCardRect;
        private Image versusOpponentCardBorder;
        private SerializedRarityBadge versusOpponentRarityBadge;
        private Text versusOpponentNameText;
        private Text versusOpponentMetaText;

        private RectTransform versusCenterBadgeRoot;
        private Image versusCenterShockRing;
        private Text versusCenterVsText;

        // 4. Shared Loading Hierarchy
        private RectTransform loadingViewRoot;
        private CanvasGroup loadingCanvasGroup;
        private Text loadingMatchupTitleText;
        private Text loadingSubtitleText;
        private Text loadingStatusLabelText;
        private Text loadingPercentText;
        private RectTransform loadingBarTrackRect;
        private Image loadingBarFillImage;

        // 5. PvE-Exclusive Skip Control
        private Button pveSkipButton;
        private Image pveSkipBg;
        private Text pveSkipLabelText;

        // State Machine & Runtime Diagnostics
        private PreMatchFlowState currentState = PreMatchFlowState.Idle;
        private readonly List<PreMatchFlowState> stateHistory = new List<PreMatchFlowState>(16);
        private PreMatchLockedContext lockedContext;
        private Coroutine activeSequenceCoroutine;
        private AsyncOperation activeSceneLoadOp;
        private bool isSequenceRunning;
        private bool pveSkipRequested;
        private int pveSkipClickCount;
        private int sceneActivationCount;
        private int transitionTriggerCount;
        private int reelBoundaryCrossingCount;
        private int targetCellIndexInList = -1;
        private float currentDisplayedLoadingProgress;
        private float maxProgressObservedBeforeSceneReady;
        private bool wasSceneReadyObserved;
        private Vector2 stationaryFrameInitialAnchoredPos;
        private float maxStationaryFrameDriftPx;
        private float lastReelContentAnchoredY;
        private bool reelMovedStrictlyTopToBottom = true;

        /// <summary>
        /// Optional diagnostic gate for automated tests to simulate slow scene loading without sleeping the OS thread.
        /// When non-null and returning false, treats actual scene readiness as still pending.
        /// </summary>
        public static Func<bool> SimulatedSceneReadinessGate { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            instance = null;
            SimulatedSceneReadinessGate = null;
        }

        public static SpikePreMatchPresentationCoordinator Instance => instance;

        public static bool IsAnySequenceActive =>
            instance != null && instance.isSequenceRunning;

        public PreMatchTimingConfig Timing => timing;
        public PreMatchFlowState CurrentState => currentState;
        public IReadOnlyList<PreMatchFlowState> StateHistory => stateHistory;
        public PreMatchLockedContext LockedContext => lockedContext;
        public bool IsSequenceRunning => isSequenceRunning;
        public bool IsPvESkipRequested => pveSkipRequested;
        public int PvESkipClickCount => pveSkipClickCount;
        public int SceneActivationCount => sceneActivationCount;
        public int TransitionTriggerCount => transitionTriggerCount;
        public int ReelBoundaryCrossingCount => reelBoundaryCrossingCount;
        public float CurrentDisplayedLoadingProgress => currentDisplayedLoadingProgress;
        public float MaxProgressObservedBeforeSceneReady => maxProgressObservedBeforeSceneReady;
        public float MaxStationaryFrameDriftPx => maxStationaryFrameDriftPx;
        public bool ReelMovedStrictlyTopToBottom => reelMovedStrictlyTopToBottom;

        // Public UI Component Accessors for Screenshot-Free Runtime Inspection
        public Canvas OverlayCanvas => overlayCanvas;
        public CanvasGroup OverlayCanvasGroup => overlayCanvasGroup;
        public Image FullScreenBlocker => fullScreenBlocker;
        public RectTransform SafeContentRoot => safeContentRoot;
        public RectTransform SlotReelViewRoot => slotReelViewRoot;
        public RectTransform LeftPlayerFrameHousing => leftPlayerHousing;
        public RectTransform RightRivalFrameHousing => slotMachineHousing;
        public RectTransform CenterMatchupColumnRect => centerMatchupCol;
        public RectTransform LeftPlayerViewportMaskRect => leftPlayerViewportRect;
        public RectTransform LeftPlayerSelectionFrame => leftPlayerSelectionFrame;
        public Image LeftPlayerAvatarImage => leftPlayerAvatarImage;
        public Text LeftPlayerNameText => leftPlayerNameText;

        public RectTransform SlotViewportMaskRect => slotViewportMaskRect;
        public RectMask2D SlotViewportMask => slotViewportMask;
        public RectTransform ReelStripContent => reelStripContent;
        public RectTransform CentralSelectionFrame => centralSelectionFrame;
        public RectTransform LockedTargetReelCellRect =>
            (targetCellIndexInList >= 0 && targetCellIndexInList < reelCells.Count)
                ? reelCells[targetCellIndexInList].root
                : null;
        public Sprite LockedTargetReelCellSprite =>
            (targetCellIndexInList >= 0 && targetCellIndexInList < reelCells.Count && reelCells[targetCellIndexInList].portraitImage != null)
                ? reelCells[targetCellIndexInList].portraitImage.sprite
                : null;

        public RectTransform RevealViewRoot => revealViewRoot;
        public Text RevealOpponentNameText => revealOpponentNameText;
        public Text RevealOpponentMetaText => revealOpponentMetaText;
        public Text RevealOvrValueText => revealOvrValueText;
        public Image RevealPortraitImage => revealPortraitImage;
        public SerializedRarityBadge RevealRarityBadge => revealRarityBadge;

        public RectTransform VersusViewRoot => versusViewRoot;
        public RectTransform VersusShakeContainer => versusShakeContainer;
        public DiagonalSplitRegionGraphic PlayerDiagonalBg => playerDiagonalBg;
        public DiagonalSplitRegionGraphic OpponentDiagonalBg => opponentDiagonalBg;
        public DiagonalLightningSlashGraphic DiagonalLightning => diagonalLightning;
        public Image VersusImpactFlashImage => versusImpactFlashImage;
        public Image PlayerFaceImage => playerFaceImage;
        public Image OpponentFaceImage => opponentFaceImage;
        public Text VersusPlayerNameText => versusPlayerNameText;
        public Text VersusOpponentNameText => versusOpponentNameText;
        public RectTransform VersusPlayerCardRect => versusPlayerCardRect;
        public RectTransform VersusOpponentCardRect => versusOpponentCardRect;
        public RectTransform VersusCenterBadgeRoot => versusCenterBadgeRoot;

        public RectTransform LoadingViewRoot => loadingViewRoot;
        public Image LoadingBarFillImage => loadingBarFillImage;
        public Text LoadingPercentText => loadingPercentText;
        public Text LoadingStatusLabelText => loadingStatusLabelText;
        public Button PvESkipButton => pveSkipButton;

        public string GetRevealStatValueText(int statIndex)
        {
            if (statIndex < 0 || statIndex >= revealStatRows.Length || revealStatRows[statIndex].valueText == null)
                return string.Empty;
            return revealStatRows[statIndex].valueText.text;
        }

        public static SpikePreMatchPresentationCoordinator EnsureInstance()
        {
            if (instance != null)
            {
                instance.EnsureBuilt();
                return instance;
            }

            SpikePreMatchPresentationCoordinator existing = FindAnyObjectByType<SpikePreMatchPresentationCoordinator>(FindObjectsInactive.Include);
            if (existing != null)
            {
                instance = existing;
                instance.EnsureBuilt();
                return instance;
            }

            GameObject go = new GameObject("[SpikePreMatchPresentationCoordinator]");
            if (Application.isPlaying)
            {
                DontDestroyOnLoad(go);
            }
            instance = go.AddComponent<SpikePreMatchPresentationCoordinator>();
            instance.EnsureBuilt();
            return instance;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                if (Application.isPlaying) Destroy(gameObject);
                else DestroyImmediate(gameObject);
                return;
            }

            instance = this;
            if (Application.isPlaying)
            {
                DontDestroyOnLoad(gameObject);
            }
            EnsureBuilt();
        }

        private void OnDestroy()
        {
            SpikeSceneRouter.UnregisterEscapeHandler(this);
            if (instance == this)
            {
                instance = null;
            }
        }

        public bool TryHandleEscape()
        {
            // Prevent ESC / Android Back navigation while matchmaking, escrow, or async loading is locked.
            return isSequenceRunning;
        }

        public void NotifyLobbyState(PreMatchFlowState lobbyState)
        {
            if (isSequenceRunning)
            {
                return;
            }

            if (lobbyState == PreMatchFlowState.Idle ||
                lobbyState == PreMatchFlowState.CandidatesPrepared ||
                lobbyState == PreMatchFlowState.WagerSelected ||
                lobbyState == PreMatchFlowState.StageSelected)
            {
                TransitionToState(lobbyState, resetHistory: lobbyState == PreMatchFlowState.Idle || lobbyState == PreMatchFlowState.CandidatesPrepared);
            }
        }

        public void RecordMatchValidated()
        {
            if (!isSequenceRunning)
            {
                TransitionToState(PreMatchFlowState.MatchValidated, resetHistory: false);
            }
        }

        public bool BeginPvPSequence(PreMatchLockedContext context, BaseDataRoot baseData)
        {
            if (isSequenceRunning || context == null || context.Mode != MetaMatchMode.PvP)
            {
                return false;
            }

            EnsureBuilt();
            ResetSequenceTelemetry();
            lockedContext = context;
            isSequenceRunning = true;
            SpikeSceneRouter.RegisterEscapeHandler(this);

            TransitionToState(PreMatchFlowState.MatchLocked, resetHistory: false);
            activeSequenceCoroutine = StartCoroutine(RunPreMatchSequenceRoutine(isPvp: true, baseData));
            return true;
        }

        public bool BeginPvESequence(PreMatchLockedContext context, BaseDataRoot baseData)
        {
            if (isSequenceRunning || context == null || context.Mode != MetaMatchMode.PvE)
            {
                return false;
            }

            EnsureBuilt();
            ResetSequenceTelemetry();
            lockedContext = context;
            isSequenceRunning = true;
            SpikeSceneRouter.RegisterEscapeHandler(this);

            TransitionToState(PreMatchFlowState.MatchLocked, resetHistory: false);
            activeSequenceCoroutine = StartCoroutine(RunPreMatchSequenceRoutine(isPvp: false, baseData));
            return true;
        }

        public static PreMatchLockedContext BuildLockedPvEContext(SpikeMetaDataService svc, StageBaseData stage)
        {
            if (svc == null) svc = SpikeMetaDataService.Instance;
            svc.EnsureInitialized();

            OwnedCharacterData p1Owned = svc.GetEquippedOwnedCharacter();
            CharacterBaseData p1Base = svc.GetEquippedBaseCharacter();
            CharacterVisualProfile p1Profile = SpikeMetaVisualFactory.ResolveCharacterVisualProfile(svc.BaseData, p1Base);

            string p1Id = p1Base != null ? p1Base.id : SpikeMetaSession.PlayerCharacterId;
            string p1Name = p1Base != null ? p1Base.name : SpikeMetaSession.PlayerName;
            string p1Rarity = p1Base != null ? p1Base.rarity : SpikeMetaSession.PlayerRarity;
            int p1Level = p1Owned != null ? p1Owned.level : 1;
            Color p1RarColor = SpikeMetaVisualFactory.ResolveRarityColor(svc.BaseData, p1Rarity);

            CharacterVisualProfile bossProfile = SpikeMetaVisualFactory.ResolveStageBossVisualProfile(svc.BaseData, stage);
            Sprite bossPortrait = ResolveDistinctRivalAvatarSprite(
                svc.BaseData,
                stage.DisplayOpponentClassCode,
                Mathf.Max(0, stage.stageNumber - 1),
                bossProfile.portraitSprite);
            Color bossRarColor = SpikeMetaVisualFactory.ResolveRarityColor(svc.BaseData, stage.opponentRarity);

            return new PreMatchLockedContext(
                mode: MetaMatchMode.PvE,
                targetCourtSceneName: SpikeMetaSession.ActiveCourtSceneName,
                environmentName: SpikeMetaSession.Environment,
                stageId: stage.id,
                stageNumber: stage.stageNumber,
                pvpWagerDiamonds: 0,
                pvpRivalId: null,
                pvpRivalPoolIndex: -1,
                playerCharacterId: p1Id,
                playerName: p1Name,
                playerRarity: p1Rarity,
                playerClassCode: p1Profile.classCode,
                playerClassFullLabel: p1Profile.classFullLabel,
                playerJerseyTag: p1Profile.jerseyTag,
                playerLevel: p1Level,
                playerStats: SpikeMetaSession.PlayerStats,
                playerPortraitSprite: p1Profile.portraitSprite,
                playerRarityColor: p1RarColor,
                opponentId: stage.id,
                opponentName: SpikeMetaSession.OpponentName,
                opponentRarity: SpikeMetaSession.OpponentRarity,
                opponentClassCode: bossProfile.classCode,
                opponentClassFullLabel: bossProfile.classFullLabel,
                opponentJerseyTag: bossProfile.jerseyTag,
                opponentLevel: 0,
                opponentStats: SpikeMetaSession.OpponentStats,
                opponentPortraitSprite: bossPortrait,
                opponentRarityColor: bossRarColor);
        }

        public void OnClickPvESkip()
        {
            // Strictly PvE-exclusive and idempotent
            if (!isSequenceRunning || lockedContext == null || lockedContext.Mode != MetaMatchMode.PvE)
            {
                return;
            }

            pveSkipClickCount++;
            if (pveSkipRequested)
            {
                return;
            }

            if (currentState != PreMatchFlowState.OpponentReveal &&
                currentState != PreMatchFlowState.VersusIntro &&
                currentState != PreMatchFlowState.Loading)
            {
                return;
            }

            pveSkipRequested = true;
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            SetPvESkipVisible(false);
        }

        private void ResetSequenceTelemetry()
        {
            stateHistory.Clear();
            pveSkipRequested = false;
            pveSkipClickCount = 0;
            sceneActivationCount = 0;
            transitionTriggerCount = 0;
            reelBoundaryCrossingCount = 0;
            targetCellIndexInList = -1;
            currentDisplayedLoadingProgress = 0f;
            maxProgressObservedBeforeSceneReady = 0f;
            wasSceneReadyObserved = false;
            maxStationaryFrameDriftPx = 0f;
            reelMovedStrictlyTopToBottom = true;
            activeSceneLoadOp = null;
            SpikeMetaAudioController.ResetPreMatchAudioCounters();
        }

        private void TransitionToState(PreMatchFlowState next, bool resetHistory)
        {
            if (resetHistory)
            {
                stateHistory.Clear();
            }

            currentState = next;
            if (stateHistory.Count == 0 || stateHistory[stateHistory.Count - 1] != next)
            {
                stateHistory.Add(next);
            }
        }

        private IEnumerator RunPreMatchSequenceRoutine(bool isPvp, BaseDataRoot baseData)
        {
            bool handedOffToSlideShutter = false;
            try
            {
                ActivateOverlayCanvas(true);
                HideAllPhaseViews();
                SetPvESkipVisible(false);
                safeAreaFitter?.ApplyNow();
                Canvas.ForceUpdateCanvases();

                if (isPvp)
                {
                    // 1. Fade screen completely to 100% solid pitch black before presenting twin frames
                    float blackDur = Mathf.Max(0.06f, timing.fadeToBlackDuration);
                    overlayCanvasGroup.alpha = 0f;
                    float blackElapsed = 0f;
                    while (blackElapsed < blackDur)
                    {
                        blackElapsed += Mathf.Min(0.05f, Time.unscaledDeltaTime);
                        overlayCanvasGroup.alpha = Mathf.Clamp01(blackElapsed / blackDur);
                        yield return null;
                    }
                    overlayCanvasGroup.alpha = 1f;

                    // Phase 3: Twin-Frame Staging (Left Player Frame + Right Vertical Slot-Reel) -> Spin
                    yield return StartCoroutine(RunSlotReelPhaseRoutine(baseData));

                    // Phase 4: In-Place Rival Reveal on that exact Twin-Frame stage (Only AFTER SlotReelStopped)
                    TransitionToState(PreMatchFlowState.RivalReveal, resetHistory: false);
                    yield return StartCoroutine(RunOpponentRevealPhaseRoutine(baseData, isPvp: true));
                }
                else
                {
                    // PvE Phase 4: Immediate solid black + Direct Twin-Frame Stage Opponent Reveal (Skippable, Zero Slot Spin)
                    overlayCanvasGroup.alpha = 1f;
                    SetPvESkipVisible(true);
                    TransitionToState(PreMatchFlowState.OpponentReveal, resetHistory: false);
                    if (!pveSkipRequested)
                    {
                        yield return StartCoroutine(RunOpponentRevealPhaseRoutine(baseData, isPvp: false));
                    }
                }

                // Phase 5: Shared Anime Diagonal Versus Introduction (PvE Skippable, PvP Non-skippable)
                if (!isPvp && !pveSkipRequested)
                {
                    SetPvESkipVisible(true);
                }
                else
                {
                    SetPvESkipVisible(false);
                }

                if (!pveSkipRequested)
                {
                    TransitionToState(PreMatchFlowState.VersusIntro, resetHistory: false);
                    yield return StartCoroutine(RunVersusIntroPhaseRoutine(baseData));
                }

                // Phase 6: Shared Loading Overlay constrained by real LoadSceneAsync readiness
                TransitionToState(PreMatchFlowState.Loading, resetHistory: false);
                SetPvESkipVisible(!isPvp && !pveSkipRequested);
                yield return StartCoroutine(RunSharedLoadingAndTransitionRoutine(isPvp));
                handedOffToSlideShutter = true;
            }
            finally
            {
                if (!handedOffToSlideShutter)
                {
                    RecoverFromSequenceFailureIfNeeded();
                    TeardownOverlayImmediate();
                }
            }
        }

        // =====================================================================
        // TWIN-FRAME LEFT PLAYER BINDING (MATCHES RIGHT RIVAL SLOT-REEL FRAME)
        // =====================================================================
        public void BindTwinFrameStageForContext(BaseDataRoot baseData, bool isPvp, bool showMysteryWhileSearching)
        {
            if (lockedContext == null) return;

            // 1. Bind Left Player Twin Frame (Stationary inside identical slot-reel frame architecture)
            Color pCol = lockedContext.PlayerRarityColor;
            leftPlayerHeaderText.text = SpikeLocalization.Tr("NHÂN VẬT CỦA BẠN", "YOUR PLAYER");
            SpikeMetaVisualFactory.ApplyHollowCardBorder(
                leftPlayerHousingBorder,
                new Color(pCol.r, pCol.g, pCol.b, 0.72f));

            Color pPlate = Color.Lerp(SpikeMetaVisualFactory.BgObsidian, pCol, 0.50f);
            pPlate.a = 0.96f;
            leftPlayerCenterRarityPlate.color = pPlate;
            SpikeMetaVisualFactory.ApplyHollowCardBorder(
                leftPlayerCenterPlateBorder,
                new Color(pCol.r, pCol.g, pCol.b, 0.90f));

            Sprite pSprite = lockedContext.PlayerPortraitSprite != null
                ? lockedContext.PlayerPortraitSprite
                : SpikeMetaVisualFactory.GetCharacterHeadPortraitSprite("spike");
            leftPlayerAvatarImage.sprite = pSprite;
            leftPlayerAvatarImage.color = Color.white;
            if (leftPlayerUpperGhostAvatar != null)
            {
                leftPlayerUpperGhostAvatar.sprite = pSprite;
                leftPlayerUpperGhostAvatar.gameObject.SetActive(isPvp);
            }
            if (leftPlayerLowerGhostAvatar != null)
            {
                leftPlayerLowerGhostAvatar.sprite = pSprite;
                leftPlayerLowerGhostAvatar.gameObject.SetActive(isPvp);
            }

            string locPlayerName = SpikeLocalization.LocalizeAthleteDisplayName(lockedContext.PlayerName).ToUpperInvariant();
            leftPlayerRarityBadge.Bind(baseData, lockedContext.PlayerRarity);
            leftPlayerNameText.text = $"{locPlayerName} {lockedContext.PlayerJerseyTag}";
            string pRole = SpikeLocalization.LocalizeClassFullLabel(lockedContext.PlayerClassCode, lockedContext.PlayerClassFullLabel);
            leftPlayerMetaText.text = $"{pRole}  ·  {SpikeLocalization.FormatLevelTag(lockedContext.PlayerLevel)}";
            leftPlayerOvrText.text = SpikeLocalization.FormatOverallBadge(lockedContext.PlayerStats.Overall);
            leftPlayerOvrText.color = Color.Lerp(pCol, SpikeMetaVisualFactory.GoldBright, 0.45f);

            int[] pStats =
            {
                Mathf.RoundToInt(lockedContext.PlayerStats.attack),
                Mathf.RoundToInt(lockedContext.PlayerStats.defense),
                Mathf.RoundToInt(lockedContext.PlayerStats.speed),
                Mathf.RoundToInt(lockedContext.PlayerStats.jump)
            };
            for (int i = 0; i < 4; i++)
            {
                leftPlayerStatRows[i].labelText.text = SpikeLocalization.LocalizeStatShortLabel(i);
                leftPlayerStatRows[i].valueText.text = pStats[i].ToString();
                leftPlayerStatRows[i].barFill.color = Color.Lerp(SpikeMetaVisualFactory.Gold, pCol, 0.35f);
                leftPlayerStatRows[i].barFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(pStats[i] / 200f), 1f);
            }

            // 2. Bind Center VS + Wager Diamond Badge (Real fini_icon_diamond Sprite — Zero Rhombus ◆!)
            if (slotWagerPillRoot != null)
            {
                slotWagerPillRoot.gameObject.SetActive(isPvp);
                if (isPvp)
                {
                    if (slotWagerCaptionText != null)
                    {
                        slotWagerCaptionText.text = SpikeLocalization.Tr("MỨC CƯỢC", "LOCKED WAGER");
                    }
                    if (slotWagerTagText != null)
                    {
                        SpikeMetaVisualFactory.BindTextWithInlineDiamond(
                            slotWagerTagText,
                            $"{lockedContext.PvpWagerDiamonds:N0}",
                            string.Empty,
                            iconSizePx: 24f,
                            gapPx: 5f,
                            showDiamond: true);
                    }
                }
            }

            // 3. Bind Right Rival Frame Header & Mystery Searching State ("PLEASE WAIT...")
            if (showMysteryWhileSearching)
            {
                slotHeaderTitleText.text = SpikeLocalization.Tr("ĐANG TÌM ĐỐI THỦ  ·  VUI LÒNG ĐỢI...", "SEARCHING RIVAL  ·  PLEASE WAIT...");
                slotHeaderTitleText.color = SpikeMetaVisualFactory.GoldBright;
                SpikeMetaVisualFactory.ApplyHollowCardBorder(rightHousingBorder, SpikeMetaVisualFactory.HairlineGoldSubtle);

                if (rivalSearchingPlaceholderRoot != null)
                {
                    rivalSearchingPlaceholderRoot.gameObject.SetActive(true);
                    rivalMysteryBadge.Bind(baseData, "?");
                    rivalMysteryNameText.text = SpikeLocalization.Tr("VUI LÒNG ĐỢI...", "PLEASE WAIT...");
                    rivalMysteryOvrText.text = SpikeLocalization.Tr("TỔNG ???", "OVR ???");
                    rivalMysteryMetaText.text = SpikeLocalization.Tr("VUI LÒNG ĐỢI · ĐANG QUAY TÌM ĐỐI THỦ...", "PLEASE WAIT · MATCHING WAGER POOL...");
                    for (int i = 0; i < 4; i++)
                    {
                        if (rivalMysteryStatValueTexts[i] != null)
                        {
                            rivalMysteryStatValueTexts[i].text = "???";
                        }
                    }
                }

                if (revealViewRoot != null)
                {
                    revealViewRoot.gameObject.SetActive(false);
                }
            }
        }

        // =====================================================================
        // PHASE 3 — VERTICAL AVATAR-ONLY SLOT REEL + MECHANICAL RATCHET SFX
        // =====================================================================
        private IEnumerator RunSlotReelPhaseRoutine(BaseDataRoot baseData)
        {
            HideAllPhaseViews();
            slotReelViewRoot.gameObject.SetActive(true);
            SetPvESkipVisible(false);

            BindTwinFrameStageForContext(baseData, isPvp: true, showMysteryWhileSearching: true);
            PopulateVerticalSlotReelCells(baseData);

            centralSelectionFrame.anchoredPosition = Vector2.zero;
            stationaryFrameInitialAnchoredPos = centralSelectionFrame.anchoredPosition;
            centralSelectionFrame.localScale = Vector3.one;
            if (centralSelectionFlash != null)
            {
                centralSelectionFlash.color = new Color(1f, 0.86f, 0.48f, 0f);
            }

            float cellStep = Mathf.Max(80f, timing.slotCellStepY);
            int targetStepIndex = Mathf.Max(8, timing.slotTargetSteps);
            float totalTravelPx = targetStepIndex * cellStep;

            reelStripContent.anchoredPosition = Vector2.zero;
            lastReelContentAnchoredY = 0f;
            reelMovedStrictlyTopToBottom = true;
            maxStationaryFrameDriftPx = 0f;

            // Present Left Player Frame + Right Rival Frame on the 100% opaque black screen before spinning
            float preHold = Mathf.Max(0.05f, timing.twinFramesPreSpinHoldDuration);
            twinStageCanvasGroup.alpha = 0f;
            float preElapsed = 0f;
            while (preElapsed < preHold)
            {
                preElapsed += Mathf.Min(0.05f, Time.unscaledDeltaTime);
                twinStageCanvasGroup.alpha = EaseOutCubic(Mathf.Clamp01(preElapsed / preHold));
                yield return null;
            }
            twinStageCanvasGroup.alpha = 1f;

            TransitionToState(PreMatchFlowState.SlotReelSpinning, resetHistory: false);

            float tAccel = Mathf.Max(0.05f, timing.slotAccelDuration);
            float tFast = Mathf.Max(0.05f, timing.slotFastDuration);
            float tDecel = Mathf.Max(0.10f, timing.slotDecelDuration);
            float tMove = tAccel + tFast + tDecel;
            float normalizedArea = 0.5f * tAccel + tFast + (tDecel / 3f);
            float vMax = totalTravelPx / Mathf.Max(0.001f, normalizedArea);

            int lastCrossedStep = 0;
            int lastDotPhase = -1;
            float elapsed = 0f;

            while (elapsed < tMove)
            {
                float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
                elapsed = Mathf.Min(tMove, elapsed + dt);

                // Animate "PLEASE WAIT." -> "PLEASE WAIT.." -> "PLEASE WAIT..." during spin
                int dotPhase = Mathf.FloorToInt(elapsed / 0.36f) % 3;
                if (dotPhase != lastDotPhase)
                {
                    lastDotPhase = dotPhase;
                    string dots = dotPhase == 0 ? "." : (dotPhase == 1 ? ".." : "...");
                    if (slotHeaderTitleText != null)
                    {
                        slotHeaderTitleText.text = SpikeLocalization.Tr(
                            $"ĐANG TÌM ĐỐI THỦ  ·  VUI LÒNG ĐỢI{dots}",
                            $"SEARCHING RIVAL  ·  PLEASE WAIT{dots}");
                    }
                    if (rivalMysteryNameText != null)
                    {
                        rivalMysteryNameText.text = SpikeLocalization.Tr($"VUI LÒNG ĐỢI{dots}", $"PLEASE WAIT{dots}");
                    }
                }

                EvaluateSlotKinematics(elapsed, tAccel, tFast, tDecel, vMax, totalTravelPx, out float dispPx, out float normSpeed);

                // Strictly TOP-TO-BOTTOM motion: content Y decreases monotonically from 0 -> -totalTravelPx
                float nextY = -dispPx;
                if (nextY > lastReelContentAnchoredY + 0.001f)
                {
                    reelMovedStrictlyTopToBottom = false;
                }
                lastReelContentAnchoredY = nextY;
                reelStripContent.anchoredPosition = new Vector2(0f, nextY);

                float frameDrift = Vector2.Distance(centralSelectionFrame.anchoredPosition, stationaryFrameInitialAnchoredPos);
                if (frameDrift > maxStationaryFrameDriftPx)
                {
                    maxStationaryFrameDriftPx = frameDrift;
                }

                // Drive mechanical ticking SFX strictly from avatar index boundary crossings
                int currentStep = Mathf.FloorToInt((dispPx + 0.5f * cellStep) / cellStep);
                if (currentStep > lastCrossedStep && currentStep <= targetStepIndex)
                {
                    int deltaSteps = currentStep - lastCrossedStep;
                    reelBoundaryCrossingCount += deltaSteps;
                    lastCrossedStep = currentStep;

                    float pitch = Mathf.Lerp(0.92f, 1.16f, Mathf.Clamp01(normSpeed));
                    float vol = Mathf.Lerp(0.76f, 0.96f, Mathf.Clamp01(normSpeed));
                    SpikeMetaAudioController.PlayPreMatchSfx(PreMatchSfxKind.SlotReelTick, vol, pitch);
                }

                yield return null;
            }

            // Exact deterministic final alignment onto the locked opponent (0.0 px error)
            reelStripContent.anchoredPosition = new Vector2(0f, -totalTravelPx);
            if (lastCrossedStep < targetStepIndex)
            {
                reelBoundaryCrossingCount += (targetStepIndex - lastCrossedStep);
                lastCrossedStep = targetStepIndex;
            }

            TransitionToState(PreMatchFlowState.SlotReelStopped, resetHistory: false);
            SpikeMetaAudioController.PlayPreMatchSfx(PreMatchSfxKind.SlotReelStop, 1.0f, 1.0f);

            // Short landing emphasis (~0.10s) while reel remains 100% stationary
            float tLand = Mathf.Max(0.05f, timing.slotLandingDuration);
            float landElapsed = 0f;
            while (landElapsed < tLand)
            {
                landElapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(landElapsed / tLand);
                float flashAlpha = (1f - u) * 0.62f;
                if (centralSelectionFlash != null)
                {
                    centralSelectionFlash.color = new Color(1f, 0.86f, 0.48f, flashAlpha);
                }
                float borderBoost = Mathf.Sin(u * Mathf.PI);
                if (centralSelectionBorder != null)
                {
                    centralSelectionBorder.color = Color.Lerp(SpikeMetaVisualFactory.Gold, SpikeMetaVisualFactory.TextPrimary, borderBoost * 0.55f);
                }
                yield return null;
            }

            if (centralSelectionFlash != null)
            {
                centralSelectionFlash.color = new Color(1f, 0.86f, 0.48f, 0f);
            }
            if (centralSelectionBorder != null)
            {
                centralSelectionBorder.color = SpikeMetaVisualFactory.GoldBright;
            }
        }

        private static void EvaluateSlotKinematics(
            float t,
            float tAccel,
            float tFast,
            float tDecel,
            float vMax,
            float totalTravelPx,
            out float displacementPx,
            out float normalizedSpeed)
        {
            if (t <= 0f)
            {
                displacementPx = 0f;
                normalizedSpeed = 0f;
                return;
            }

            if (t < tAccel)
            {
                float u = t / tAccel;
                normalizedSpeed = u * u * (3f - 2f * u);
                float integralU = (u * u * u) - 0.5f * (u * u * u * u);
                displacementPx = vMax * tAccel * integralU;
                return;
            }

            float dAccel = 0.5f * vMax * tAccel;
            float tAfterAccel = t - tAccel;
            if (tAfterAccel < tFast)
            {
                normalizedSpeed = 1f;
                displacementPx = dAccel + vMax * tAfterAccel;
                return;
            }

            float dFast = vMax * tFast;
            float tInDecel = Mathf.Min(tDecel, tAfterAccel - tFast);
            float w = tInDecel / tDecel;
            float oneMinusW = 1f - w;
            normalizedSpeed = oneMinusW * oneMinusW;
            float decelIntegral = (1f - (oneMinusW * oneMinusW * oneMinusW)) / 3f;
            displacementPx = Mathf.Min(totalTravelPx, dAccel + dFast + vMax * tDecel * decelIntegral);
        }

        private void PopulateVerticalSlotReelCells(BaseDataRoot baseData)
        {
            List<ReelAvatarSeed> pool = BuildAvatarSeedPool(baseData);
            int targetStep = Mathf.Max(8, timing.slotTargetSteps);
            int minIdx = -PreGuardCellCount;
            int maxIdx = targetStep + PostGuardCellCount;
            int totalCellsNeeded = maxIdx - minIdx + 1;
            float cellStep = Mathf.Max(80f, timing.slotCellStepY);

            EnsureReelCellPoolSize(totalCellsNeeded);

            int seedCursor = Mathf.Abs(lockedContext.OpponentId.GetHashCode());
            targetCellIndexInList = -1;

            for (int i = 0; i < totalCellsNeeded; i++)
            {
                int logicalIdx = minIdx + i;
                ReelCellView cell = reelCells[i];
                cell.logicalIndex = logicalIdx;
                cell.root.gameObject.SetActive(true);
                // Place entry k at +k * cellStep so decreasing ReelStripContent.y moves entries strictly TOP -> BOTTOM!
                cell.root.anchoredPosition = new Vector2(0f, logicalIdx * cellStep);

                ReelAvatarSeed chosen;
                if (logicalIdx == targetStep)
                {
                    chosen = new ReelAvatarSeed
                    {
                        id = lockedContext.OpponentId,
                        rarity = lockedContext.OpponentRarity,
                        rarityColor = lockedContext.OpponentRarityColor,
                        portraitSprite = lockedContext.OpponentPortraitSprite
                    };
                    targetCellIndexInList = i;
                }
                else
                {
                    chosen = pool[(seedCursor + i * 3 + 1) % pool.Count];
                    if (Mathf.Abs(logicalIdx - targetStep) == 1 && pool.Count > 1 &&
                        ReferenceEquals(chosen.portraitSprite, lockedContext.OpponentPortraitSprite))
                    {
                        chosen = pool[(seedCursor + i * 3 + 2) % pool.Count];
                    }
                }

                cell.entryId = chosen.id;
                cell.rarity = chosen.rarity;
                Color bgTint = Color.Lerp(SpikeMetaVisualFactory.BgObsidian, chosen.rarityColor, 0.52f);
                bgTint.a = 0.96f;
                cell.rarityBg.color = bgTint;
                cell.border.color = new Color(chosen.rarityColor.r, chosen.rarityColor.g, chosen.rarityColor.b, 0.85f);
                cell.portraitImage.sprite = chosen.portraitSprite != null
                    ? chosen.portraitSprite
                    : SpikeMetaVisualFactory.GetCharacterHeadPortraitSprite("opponent");
                cell.portraitImage.color = Color.white;

                reelCells[i] = cell;
            }

            for (int i = totalCellsNeeded; i < reelCells.Count; i++)
            {
                if (reelCells[i].root != null)
                {
                    reelCells[i].root.gameObject.SetActive(false);
                }
            }
        }

        private List<ReelAvatarSeed> BuildAvatarSeedPool(BaseDataRoot baseData)
        {
            var seeds = new List<ReelAvatarSeed>(32);
            int targetWagerTier = (lockedContext != null && lockedContext.Mode == MetaMatchMode.PvP)
                ? lockedContext.PvpWagerDiamonds
                : 0;

            if (baseData != null)
            {
                if (baseData.pvpRivals != null)
                {
                    // First populate strictly from the locked wager tier's exclusive rival pool
                    if (targetWagerTier > 0)
                    {
                        for (int i = 0; i < baseData.pvpRivals.Count; i++)
                        {
                            PvpRivalData r = baseData.pvpRivals[i];
                            if (r == null || r.stakeTier != targetWagerTier) continue;
                            CharacterVisualProfile vp = SpikeMetaVisualFactory.ResolvePvpRivalVisualProfile(baseData, r, i, includeFullBody: false);
                            Sprite face = ResolveDistinctRivalAvatarSprite(baseData, r.characterClass, i, vp.portraitSprite);
                            seeds.Add(new ReelAvatarSeed
                            {
                                id = r.id,
                                rarity = r.rarity,
                                rarityColor = SpikeMetaVisualFactory.ResolveRarityColor(baseData, r.rarity),
                                portraitSprite = face
                            });
                        }
                    }

                    // Fallback only if mock/legacy data has no tier-tagged rivals
                    if (seeds.Count == 0)
                    {
                        for (int i = 0; i < baseData.pvpRivals.Count; i++)
                        {
                            PvpRivalData r = baseData.pvpRivals[i];
                            if (r == null) continue;
                            CharacterVisualProfile vp = SpikeMetaVisualFactory.ResolvePvpRivalVisualProfile(baseData, r, i, includeFullBody: false);
                            Sprite face = ResolveDistinctRivalAvatarSprite(baseData, r.characterClass, i, vp.portraitSprite);
                            seeds.Add(new ReelAvatarSeed
                            {
                                id = r.id,
                                rarity = r.rarity,
                                rarityColor = SpikeMetaVisualFactory.ResolveRarityColor(baseData, r.rarity),
                                portraitSprite = face
                            });
                        }
                    }
                }

                if (seeds.Count == 0 && baseData.characters != null)
                {
                    for (int i = 0; i < baseData.characters.Count; i++)
                    {
                        CharacterBaseData c = baseData.characters[i];
                        if (c == null) continue;
                        CharacterVisualProfile vp = SpikeMetaVisualFactory.ResolveCharacterVisualProfile(baseData, c, includeFullBody: false);
                        seeds.Add(new ReelAvatarSeed
                        {
                            id = c.id,
                            rarity = c.rarity,
                            rarityColor = SpikeMetaVisualFactory.ResolveRarityColor(baseData, c.rarity),
                            portraitSprite = vp.portraitSprite
                        });
                    }
                }
            }

            if (seeds.Count == 0)
            {
                seeds.Add(new ReelAvatarSeed
                {
                    id = lockedContext.OpponentId,
                    rarity = lockedContext.OpponentRarity,
                    rarityColor = lockedContext.OpponentRarityColor,
                    portraitSprite = lockedContext.OpponentPortraitSprite
                });
            }

            return seeds;
        }

        public static Sprite ResolveDistinctRivalAvatarSprite(
            BaseDataRoot baseData,
            string classCode,
            int indexSalt,
            Sprite fallbackPortrait)
        {
            if (fallbackPortrait != null)
            {
                return fallbackPortrait;
            }

            string[] animePool =
            {
                "athlete_s_ryuji", "athlete_ss_ngoc", "athlete_s_shinji", "athlete_s_akira",
                "athlete_ss_nam", "athlete_a_ws", "athlete_a_mb", "athlete_a_se",
                "athlete_b_ws", "athlete_c_mb", "athlete_d_rookie", "athlete_ss_thanh"
            };
            int idx = ((indexSalt % animePool.Length) + animePool.Length) % animePool.Length;
            Sprite loaded = SpikeMetaVisualFactory.LoadCachedResourceSprite("Overhaul/Portraits/" + animePool[idx]);
            return loaded != null ? loaded : SpikeMetaVisualFactory.GetCharacterHeadPortraitSprite("opponent");
        }

        // =====================================================================
        // PHASE 4 — IN-PLACE TWIN-FRAME OPPONENT REVEAL ANIMATION (~2.0s)
        // =====================================================================
        private IEnumerator RunOpponentRevealPhaseRoutine(BaseDataRoot baseData, bool isPvp)
        {
            // Keep the Twin-Frame stage active so the stopped Right Rival Frame reveals in place opposite Left Player Frame!
            slotReelViewRoot.gameObject.SetActive(true);
            twinStageCanvasGroup.alpha = 1f;
            versusViewRoot.gameObject.SetActive(false);
            loadingViewRoot.gameObject.SetActive(false);

            if (!isPvp)
            {
                // PvE has no spinning reel: snap Right Frame directly onto the static locked Stage Boss cell
                // and hide non-target slot-reel neighbor cells so ONLY the Stage Boss stands focused!
                BindTwinFrameStageForContext(baseData, isPvp: false, showMysteryWhileSearching: false);
                PopulateVerticalSlotReelCells(baseData);
                float cellStep = Mathf.Max(80f, timing.slotCellStepY);
                int targetStepIndex = Mathf.Max(8, timing.slotTargetSteps);
                reelStripContent.anchoredPosition = new Vector2(0f, -targetStepIndex * cellStep);
                centralSelectionFrame.anchoredPosition = Vector2.zero;
                for (int i = 0; i < reelCells.Count; i++)
                {
                    if (reelCells[i].root != null && i != targetCellIndexInList)
                    {
                        reelCells[i].root.gameObject.SetActive(false);
                    }
                }
                if (reelStripContent != null) reelStripContent.gameObject.SetActive(false);
                if (centralSelectionFrame != null) centralSelectionFrame.gameObject.SetActive(false);
            }
            else
            {
                if (reelStripContent != null) reelStripContent.gameObject.SetActive(true);
                if (centralSelectionFrame != null) centralSelectionFrame.gameObject.SetActive(true);
            }

            if (rivalSearchingPlaceholderRoot != null)
            {
                rivalSearchingPlaceholderRoot.gameObject.SetActive(false);
            }
            revealViewRoot.gameObject.SetActive(true);

            Color rarCol = lockedContext.OpponentRarityColor;
            SpikeMetaVisualFactory.ApplyHollowCardBorder(
                rightHousingBorder,
                new Color(rarCol.r, rarCol.g, rarCol.b, 0.86f));
            SpikeMetaVisualFactory.ApplyHollowCardBorder(
                revealCardBorder,
                new Color(rarCol.r, rarCol.g, rarCol.b, 0f));

            Color plateCol = Color.Lerp(SpikeMetaVisualFactory.BgObsidian, rarCol, 0.50f);
            plateCol.a = 0.98f;
            revealPortraitRarityPlate.color = plateCol;
            SpikeMetaVisualFactory.ApplyHollowCardBorder(
                revealPortraitBorder,
                new Color(rarCol.r, rarCol.g, rarCol.b, 0.94f));
            revealPortraitAura.color = new Color(rarCol.r, rarCol.g, rarCol.b, 0.38f);
            revealPortraitImage.sprite = lockedContext.OpponentPortraitSprite != null
                ? lockedContext.OpponentPortraitSprite
                : SpikeMetaVisualFactory.GetCharacterHeadPortraitSprite("opponent");
            revealPortraitImage.color = Color.white;

            revealRarityBadge.Bind(baseData, lockedContext.OpponentRarity);
            string headerStatus = isPvp
                ? SpikeLocalization.Tr("ĐỐI THỦ ĐÃ XÁC ĐỊNH", "OPPONENT IDENTIFIED")
                : SpikeLocalization.Tr($"MÀN {Mathf.Max(1, lockedContext.StageNumber):00}  ·  ĐỐI THỦ", $"STAGE {Mathf.Max(1, lockedContext.StageNumber):00}  ·  CHALLENGER");

            slotHeaderTitleText.text = headerStatus;
            slotHeaderTitleText.color = Color.Lerp(rarCol, SpikeMetaVisualFactory.GoldBright, 0.45f);
            revealEyebrowText.text = headerStatus;

            string locOpponentName = SpikeLocalization.LocalizeAthleteDisplayName(lockedContext.OpponentName).ToUpperInvariant();
            revealOpponentNameText.text = $"{locOpponentName} {lockedContext.OpponentJerseyTag}";
            string localizedRole = SpikeLocalization.LocalizeClassFullLabel(lockedContext.OpponentClassCode, lockedContext.OpponentClassFullLabel);
            string levelSegment = lockedContext.OpponentLevel > 0 ? $"  ·  {SpikeLocalization.FormatLevelTag(lockedContext.OpponentLevel)}" : string.Empty;
            revealOpponentMetaText.text = $"{localizedRole}{levelSegment}  ·  {SpikeLocalization.LocalizeEnvironment(lockedContext.EnvironmentName)}";
            revealOvrValueText.text = SpikeLocalization.FormatOverallBadge(lockedContext.OpponentStats.Overall);
            revealOvrValueText.color = Color.Lerp(rarCol, SpikeMetaVisualFactory.GoldBright, 0.45f);

            int[] targetStats =
            {
                Mathf.RoundToInt(lockedContext.OpponentStats.attack),
                Mathf.RoundToInt(lockedContext.OpponentStats.defense),
                Mathf.RoundToInt(lockedContext.OpponentStats.speed),
                Mathf.RoundToInt(lockedContext.OpponentStats.jump)
            };

            for (int i = 0; i < 4; i++)
            {
                revealStatRows[i].labelText.text = SpikeLocalization.LocalizeStatShortLabel(i);
                revealStatRows[i].valueText.text = targetStats[i].ToString();
                revealStatRows[i].barFill.color = Color.Lerp(SpikeMetaVisualFactory.StatBarGray, rarCol, 0.62f);
                revealStatRows[i].barFill.rectTransform.anchorMax = new Vector2(0f, 1f);
            }

            SpikeMetaAudioController.PlayPreMatchSfx(PreMatchSfxKind.OpponentRevealChime, 0.95f, 1.0f);

            float duration = Mathf.Max(0.25f, timing.opponentRevealDuration);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (!isPvp && pveSkipRequested)
                {
                    break;
                }

                elapsed += Mathf.Min(0.05f, Time.unscaledDeltaTime);
                float u = Mathf.Clamp01(elapsed / duration);

                float cardEase = EaseOutQuart(Mathf.Clamp01(u / 0.22f));
                revealCanvasGroup.alpha = cardEase;
                revealCardRect.localScale = Vector3.one;

                // Subtle in-place landing pulse on the stopped central avatar frame
                float pulseT = Mathf.Clamp01(u / 0.26f);
                float portraitPulse = 1f + 0.045f * Mathf.Sin(pulseT * Mathf.PI);
                revealPortraitSocket.localScale = new Vector3(portraitPulse, portraitPulse, 1f);

                for (int i = 0; i < 4; i++)
                {
                    float rowStart = 0.14f + i * 0.08f;
                    float rowU = EaseOutQuart(Mathf.Clamp01((u - rowStart) / 0.42f));
                    float targetRatio = Mathf.Clamp01(targetStats[i] / 200f);
                    revealStatRows[i].barFill.rectTransform.anchorMax = new Vector2(targetRatio * rowU, 1f);
                    revealStatRows[i].valueText.text = targetStats[i].ToString();
                }

                yield return null;
            }

            // Commit final 100% stat bar widths
            revealCanvasGroup.alpha = 1f;
            revealCardRect.localScale = Vector3.one;
            revealPortraitSocket.localScale = Vector3.one;
            for (int i = 0; i < 4; i++)
            {
                revealStatRows[i].barFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(targetStats[i] / 200f), 1f);
                revealStatRows[i].valueText.text = targetStats[i].ToString();
            }
        }

        // =====================================================================
        // PHASE 5 — SHARED ANIME DIAGONAL VERSUS INTRODUCTION (~2.0s)
        // =====================================================================
        private IEnumerator RunVersusIntroPhaseRoutine(BaseDataRoot baseData)
        {
            slotReelViewRoot.gameObject.SetActive(false);
            revealViewRoot.gameObject.SetActive(false);
            versusViewRoot.gameObject.SetActive(true);
            loadingViewRoot.gameObject.SetActive(false);

            bool sameRarity = string.Equals(lockedContext.PlayerRarity, lockedContext.OpponentRarity, StringComparison.OrdinalIgnoreCase) ||
                              ColorDistanceRgb(lockedContext.PlayerRarityColor, lockedContext.OpponentRarityColor) < 0.045f;

            playerDiagonalBg.ConfigureGeometry(leftSide: true, DiagonalSlantTan, 0.5f);
            playerDiagonalBg.ApplyRarityTheme(lockedContext.PlayerRarityColor, leftSide: true, sameRarity);

            opponentDiagonalBg.ConfigureGeometry(leftSide: false, DiagonalSlantTan, 0.5f);
            opponentDiagonalBg.ApplyRarityTheme(lockedContext.OpponentRarityColor, leftSide: false, sameRarity);

            diagonalLightning.Configure(DiagonalSlantTan, lockedContext.PlayerRarityColor, lockedContext.OpponentRarityColor);
            diagonalLightning.SetAnimationState(0f, 0f, 0f);

            playerFaceImage.sprite = lockedContext.PlayerPortraitSprite != null
                ? lockedContext.PlayerPortraitSprite
                : SpikeMetaVisualFactory.GetCharacterHeadPortraitSprite("spike");
            playerFaceImage.color = Color.white;
            playerFaceImage.rectTransform.localScale = Vector3.one;

            opponentFaceImage.sprite = lockedContext.OpponentPortraitSprite != null
                ? lockedContext.OpponentPortraitSprite
                : SpikeMetaVisualFactory.GetCharacterHeadPortraitSprite("opponent");
            opponentFaceImage.color = Color.white;
            opponentFaceImage.rectTransform.localScale = Vector3.one;

            // Ensure speed-line streaks always render strictly BEHIND both character portrait territories (zero lines across faces!)
            for (int i = 0; i < energyStreakRects.Length; i++)
            {
                if (energyStreakRects[i] != null)
                {
                    energyStreakRects[i].SetSiblingIndex(2 + i);
                }
            }

            // Bind Nameplates
            SpikeMetaVisualFactory.ApplyHollowCardBorder(
                versusPlayerCardBorder,
                new Color(lockedContext.PlayerRarityColor.r, lockedContext.PlayerRarityColor.g, lockedContext.PlayerRarityColor.b, 0.90f));
            versusPlayerRarityBadge.Bind(baseData, lockedContext.PlayerRarity);
            string vsP1Name = SpikeLocalization.LocalizeAthleteDisplayName(lockedContext.PlayerName).ToUpperInvariant();
            versusPlayerNameText.text = $"{vsP1Name} {lockedContext.PlayerJerseyTag}";
            string p1Role = SpikeLocalization.LocalizeClassFullLabel(lockedContext.PlayerClassCode, lockedContext.PlayerClassFullLabel);
            versusPlayerMetaText.text = $"{p1Role}  ·  {SpikeLocalization.FormatLevelTag(lockedContext.PlayerLevel)}  ·  <color=#F0B64C>{SpikeLocalization.FormatOverallBadge(lockedContext.PlayerStats.Overall)}</color>";

            SpikeMetaVisualFactory.ApplyHollowCardBorder(
                versusOpponentCardBorder,
                new Color(lockedContext.OpponentRarityColor.r, lockedContext.OpponentRarityColor.g, lockedContext.OpponentRarityColor.b, 0.90f));
            versusOpponentRarityBadge.Bind(baseData, lockedContext.OpponentRarity);
            string vsP2Name = SpikeLocalization.LocalizeAthleteDisplayName(lockedContext.OpponentName).ToUpperInvariant();
            versusOpponentNameText.text = $"{vsP2Name} {lockedContext.OpponentJerseyTag}";
            string p2Role = SpikeLocalization.LocalizeClassFullLabel(lockedContext.OpponentClassCode, lockedContext.OpponentClassFullLabel);
            string p2Lv = lockedContext.OpponentLevel > 0 ? $"  ·  {SpikeLocalization.FormatLevelTag(lockedContext.OpponentLevel)}" : string.Empty;
            versusOpponentMetaText.text = $"{p2Role}{p2Lv}  ·  <color=#F0B64C>{SpikeLocalization.FormatOverallBadge(lockedContext.OpponentStats.Overall)}</color>";

            versusShakeContainer.anchoredPosition = Vector2.zero;
            versusImpactFlashImage.color = new Color(1f, 0.97f, 0.90f, 0f);
            versusCenterBadgeRoot.localScale = Vector3.zero;
            versusCenterShockRing.color = new Color(1f, 0.86f, 0.45f, 0f);

            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.SlideWhoosh, 0.92f);
            bool playedLightningSfx = false;
            bool playedImpactSfx = false;

            float duration = Mathf.Max(0.30f, timing.versusIntroDuration);
            float lightningStart = duration * 0.16f;
            float impactMoment = duration * 0.24f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                if (lockedContext.Mode == MetaMatchMode.PvE && pveSkipRequested)
                {
                    break;
                }

                elapsed += Mathf.Min(0.05f, Time.unscaledDeltaTime);
                float u = Mathf.Clamp01(elapsed / duration);

                float slideEase = EaseOutExpo(Mathf.Clamp01(u / 0.28f));
                playerFaceSlideRect.anchoredPosition = new Vector2(Mathf.Lerp(-440f, 0f, slideEase), 0f);
                opponentFaceSlideRect.anchoredPosition = new Vector2(Mathf.Lerp(440f, 0f, slideEase), 0f);

                if (elapsed >= lightningStart)
                {
                    if (!playedLightningSfx)
                    {
                        playedLightningSfx = true;
                        SpikeMetaAudioController.PlayPreMatchSfx(PreMatchSfxKind.VersusLightningSlash, 0.92f, 1.0f);
                    }

                    float slashReveal = Mathf.Clamp01((elapsed - lightningStart) / Mathf.Max(0.08f, duration * 0.11f));
                    float energyPulse = 0.82f + 0.18f * Mathf.Sin(elapsed * 28f);
                    diagonalLightning.SetAnimationState(slashReveal, energyPulse, elapsed);
                }

                if (elapsed >= impactMoment)
                {
                    if (!playedImpactSfx)
                    {
                        playedImpactSfx = true;
                        SpikeMetaAudioController.PlayPreMatchSfx(PreMatchSfxKind.VersusImpactHit, 1.0f, 1.0f);
                    }

                    float sinceImpact = elapsed - impactMoment;
                    float flashT = Mathf.Clamp01(sinceImpact / 0.17f);
                    float flashAlpha = (1f - flashT) * (1f - flashT) * 0.48f;
                    versusImpactFlashImage.color = new Color(1f, 0.97f, 0.90f, flashAlpha);

                    float vsEase = EaseOutBack(Mathf.Clamp01(sinceImpact / 0.20f));
                    float vsScale = Mathf.LerpUnclamped(2.05f, 1.0f, Mathf.Clamp01(sinceImpact / 0.16f));
                    if (sinceImpact > 0.16f) vsScale = Mathf.LerpUnclamped(0.95f, 1.0f, vsEase);
                    versusCenterBadgeRoot.localScale = new Vector3(vsScale, vsScale, 1f);

                    float ringT = Mathf.Clamp01(sinceImpact / 0.34f);
                    float ringScale = Mathf.Lerp(0.6f, 2.25f, EaseOutQuart(ringT));
                    versusCenterShockRing.rectTransform.localScale = new Vector3(ringScale, ringScale, 1f);
                    versusCenterShockRing.color = new Color(1f, 0.86f, 0.45f, (1f - ringT) * 0.65f);

                    float shakeDur = Mathf.Max(0.05f, timing.versusImpactShakeDuration);
                    if (sinceImpact < shakeDur)
                    {
                        float decay = 1f - (sinceImpact / shakeDur);
                        float amp = timing.versusImpactShakeAmplitudePx * decay * decay;
                        float sx = Mathf.Sin(sinceImpact * 92f) * amp;
                        float sy = Mathf.Cos(sinceImpact * 118f) * (amp * 0.68f);
                        versusShakeContainer.anchoredPosition = new Vector2(sx, sy);
                    }
                    else
                    {
                        versusShakeContainer.anchoredPosition = Vector2.zero;
                    }

                    for (int s = 0; s < energyStreaks.Length; s++)
                    {
                        float streakCycle = Mathf.Clamp01((sinceImpact - s * 0.035f) / 0.38f);
                        float sideSign = (s % 2 == 0) ? -1f : 1f;
                        float baseY = -280f + s * 112f;
                        float travelX = Mathf.Lerp(-520f * sideSign, 620f * sideSign, EaseOutQuart(streakCycle));
                        energyStreakRects[s].anchoredPosition = new Vector2(travelX, baseY);
                        Color sc = (s % 2 == 0) ? lockedContext.PlayerRarityColor : lockedContext.OpponentRarityColor;
                        sc = Color.Lerp(sc, Color.white, 0.55f);
                        sc.a = Mathf.Sin(streakCycle * Mathf.PI) * 0.66f;
                        energyStreaks[s].color = sc;
                    }
                }

                float cardIn = EaseOutQuart(Mathf.Clamp01((u - 0.14f) / 0.24f));
                versusPlayerCardRect.anchoredPosition = new Vector2(Mathf.Lerp(-320f, 24f, cardIn), 24f);
                versusOpponentCardRect.anchoredPosition = new Vector2(Mathf.Lerp(320f, -24f, cardIn), 24f);

                yield return null;
            }

            versusShakeContainer.anchoredPosition = Vector2.zero;
            versusImpactFlashImage.color = new Color(1f, 0.97f, 0.90f, 0f);
            playerFaceSlideRect.anchoredPosition = Vector2.zero;
            opponentFaceSlideRect.anchoredPosition = Vector2.zero;
            versusPlayerCardRect.anchoredPosition = new Vector2(24f, 24f);
            versusOpponentCardRect.anchoredPosition = new Vector2(-24f, 24f);
            versusCenterBadgeRoot.localScale = Vector3.one;
            diagonalLightning.SetAnimationState(1f, 0.90f, duration);
        }

        // =====================================================================
        // PHASE 6 — SHARED LOADING OVERLAY + SLIDE TRANSITION INTEGRATION
        // =====================================================================
        private IEnumerator RunSharedLoadingAndTransitionRoutine(bool isPvp)
        {
            loadingViewRoot.gameObject.SetActive(true);
            loadingCanvasGroup.alpha = 0f;

            string resolvedCourtScene = SpikeMetaSession.ResolveLoadableCourtSceneName(lockedContext.TargetCourtSceneName);
            string locLoadP1 = SpikeLocalization.LocalizeAthleteDisplayName(lockedContext.PlayerName).ToUpperInvariant();
            string locLoadP2 = SpikeLocalization.LocalizeAthleteDisplayName(lockedContext.OpponentName).ToUpperInvariant();
            loadingMatchupTitleText.text = $"{locLoadP1}   <color=#F0B64C>VS</color>   {locLoadP2}";

            if (isPvp)
            {
                SpikeMetaVisualFactory.BindTextWithInlineDiamond(
                    loadingSubtitleText,
                    SpikeLocalization.Tr(
                        $"ĐẤU TRƯỜNG PVP  ·  CƯỢC {lockedContext.PvpWagerDiamonds:N0}",
                        $"PVP ARENA  ·  STAKE {lockedContext.PvpWagerDiamonds:N0}"),
                    string.Empty,
                    iconSizePx: 22f,
                    gapPx: 5f,
                    showDiamond: true);
            }
            else
            {
                SpikeMetaVisualFactory.BindTextWithInlineDiamond(
                    loadingSubtitleText,
                    SpikeLocalization.Tr(
                        $"CHIẾN DỊCH PVE  ·  MÀN {Mathf.Max(1, lockedContext.StageNumber):00}",
                        $"PVE CAMPAIGN  ·  STAGE {Mathf.Max(1, lockedContext.StageNumber):00}"),
                    string.Empty,
                    iconSizePx: 22f,
                    gapPx: 5f,
                    showDiamond: false);
            }

            loadingStatusLabelText.text = SpikeLocalization.Tr("ĐANG TẢI TRẬN ĐẤU...", "LOADING MATCH...");
            ApplyLoadingBarProgress(0f);

            float fadeInDur = pveSkipRequested ? 0.05f : 0.12f;
            float fadeElapsed = 0f;
            while (fadeElapsed < fadeInDur)
            {
                fadeElapsed += Time.unscaledDeltaTime;
                loadingCanvasGroup.alpha = Mathf.Clamp01(fadeElapsed / fadeInDur);
                yield return null;
            }
            loadingCanvasGroup.alpha = 1f;
            slotReelViewRoot.gameObject.SetActive(false);
            revealViewRoot.gameObject.SetActive(false);
            versusViewRoot.gameObject.SetActive(false);

            SpikeSceneTransitionCleaner.PurgeBeforeSceneOrMatchSwitch(unloadUnusedAssets: false, isInPlaceCourtSwitch: false);
            activeSceneLoadOp = SpikeSceneSlideTransition.BeginPreloadAdditiveScene(resolvedCourtScene);

            float holdCap = Mathf.Clamp(timing.loadingReadyHoldCap, 0.72f, 0.85f);
            float slowCreepCap = Mathf.Clamp(timing.loadingSlowMaxCreepCap, holdCap, 0.88f);
            float elapsed = 0f;
            float slowElapsed = 0f;

            while (true)
            {
                float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
                elapsed += dt;

                float minArtificialDuration = (!isPvp && pveSkipRequested)
                    ? 0.08f
                    : Mathf.Max(0.25f, timing.loadingTargetDuration * 0.82f);

                bool rawAsyncReady = activeSceneLoadOp == null || activeSceneLoadOp.progress >= 0.895f;
                bool gateReady = SimulatedSceneReadinessGate == null || SimulatedSceneReadinessGate();
                bool isSceneReady = rawAsyncReady && gateReady;

                float targetVisualProgress;
                if (elapsed < minArtificialDuration)
                {
                    float u = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, minArtificialDuration));
                    targetVisualProgress = holdCap * EaseOutCubic(u);
                }
                else if (!isSceneReady)
                {
                    slowElapsed += dt;
                    float creep = 1f - Mathf.Exp(-slowElapsed * 0.85f);
                    targetVisualProgress = Mathf.Lerp(holdCap, slowCreepCap, creep);
                }
                else
                {
                    wasSceneReadyObserved = true;
                    break;
                }

                float clampedPreReady = Mathf.Min(slowCreepCap, Mathf.Max(currentDisplayedLoadingProgress, targetVisualProgress));
                ApplyLoadingBarProgress(clampedPreReady);

                if (!isSceneReady && clampedPreReady > maxProgressObservedBeforeSceneReady)
                {
                    maxProgressObservedBeforeSceneReady = clampedPreReady;
                }

                if (!isPvp && pveSkipRequested)
                {
                    SetPvESkipVisible(false);
                }

                yield return null;
            }

            SetPvESkipVisible(false);

            float startCompleteVal = currentDisplayedLoadingProgress;
            float completeDur = (!isPvp && pveSkipRequested)
                ? 0.08f
                : Mathf.Max(0.10f, timing.loadingCompleteFillDuration);
            float completeElapsed = 0f;
            while (completeElapsed < completeDur)
            {
                completeElapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(completeElapsed / completeDur);
                ApplyLoadingBarProgress(Mathf.Lerp(startCompleteVal, 1.0f, EaseOutCubic(u)));
                yield return null;
            }
            ApplyLoadingBarProgress(1.0f);

            TransitionToState(PreMatchFlowState.SceneTransition, resetHistory: false);
            transitionTriggerCount++;

            string cutInLabel = isPvp
                ? $"{lockedContext.PlayerName.ToUpperInvariant()}  VS  {lockedContext.OpponentName.ToUpperInvariant()}"
                : $"STAGE {Mathf.Max(1, lockedContext.StageNumber):00}  ·  {lockedContext.OpponentName.ToUpperInvariant()}";

            bool startedShutter = SpikeSceneSlideTransition.PlayPreMatchAsyncActivationCutIn(
                cutInLabel,
                isPvp,
                slideRightToLeft: true,
                onCoveredAsyncActivation: () => ActivateSceneAndAwaitGameplayReadyRoutine(resolvedCourtScene),
                onCompleted: CompleteGameplayEntryCleanup);

            if (!startedShutter)
            {
                yield return StartCoroutine(ActivateSceneAndAwaitGameplayReadyRoutine(resolvedCourtScene));
                CompleteGameplayEntryCleanup();
            }
        }

        private IEnumerator ActivateSceneAndAwaitGameplayReadyRoutine(string expectedCourtScene)
        {
            if (sceneActivationCount == 0)
            {
                sceneActivationCount++;
                Time.timeScale = 1f;
                AsyncOperation preloadOp = activeSceneLoadOp;
                activeSceneLoadOp = null;
                yield return StartCoroutine(
                    SpikeSceneSlideTransition.EnsureInstance().CompletePreloadedAdditiveSwapRoutine(
                        expectedCourtScene,
                        preloadOp));
            }

            float waitReadyElapsed = 0f;
            float maxWaitReady = Mathf.Max(0.25f, timing.courtReadinessMaxWaitDuration);
            while (waitReadyElapsed < maxWaitReady)
            {
                Scene active = SceneManager.GetActiveScene();
                SpikeSimulationManager simMgr = SpikeSimulationManager.Instance;
                if (string.Equals(active.name, expectedCourtScene, StringComparison.OrdinalIgnoreCase) &&
                    simMgr != null &&
                    (simMgr.State == SpikeSimulationManager.RunState.Running || simMgr.State == SpikeSimulationManager.RunState.Failed))
                {
                    break;
                }

                waitReadyElapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            Canvas.ForceUpdateCanvases();
            HideAllPhaseViews();
            ActivateOverlayCanvas(false);
        }

        private void CompleteGameplayEntryCleanup()
        {
            TransitionToState(PreMatchFlowState.GameplayEntered, resetHistory: false);
            TeardownOverlayImmediate();
        }

        private void RecoverFromSequenceFailureIfNeeded()
        {
            if (currentState == PreMatchFlowState.GameplayEntered)
            {
                return;
            }

            TransitionToState(PreMatchFlowState.Failed, resetHistory: false);

            if (lockedContext != null &&
                lockedContext.Mode == MetaMatchMode.PvP &&
                SpikeMetaSession.Mode == MetaMatchMode.PvP &&
                !SpikeMetaSession.MatchSettled)
            {
                SpikeMetaDataService svc = SpikeMetaDataService.Instance;
                if (svc != null && svc.PlayerData != null && svc.PlayerData.activePvpEscrowDiamonds > 0)
                {
                    int refund = svc.PlayerData.activePvpEscrowDiamonds;
                    svc.PlayerData.activePvpEscrowDiamonds = 0;
                    svc.PlayerData.diamonds += refund;
                    svc.SavePlayerData();
                }
                SpikeMetaSession.ClearActiveMatch(resetNativeStats: false, service: svc);
            }
        }

        public static void ForceClearIfIdle()
        {
            if (instance == null || instance.isSequenceRunning) return;
            instance.TeardownOverlayImmediate();
        }

        private void TeardownOverlayImmediate()
        {
            isSequenceRunning = false;
            activeSequenceCoroutine = null;
            activeSceneLoadOp = null;
            SpikeSceneRouter.UnregisterEscapeHandler(this);
            SetPvESkipVisible(false);
            HideAllPhaseViews();
            ActivateOverlayCanvas(false);
        }

        private void ApplyLoadingBarProgress(float progress01)
        {
            currentDisplayedLoadingProgress = Mathf.Clamp01(progress01);
            if (loadingBarFillImage != null)
            {
                loadingBarFillImage.rectTransform.anchorMax = new Vector2(currentDisplayedLoadingProgress, 1f);
            }
            if (loadingPercentText != null)
            {
                int pct = Mathf.RoundToInt(currentDisplayedLoadingProgress * 100f);
                loadingPercentText.text = $"{pct}%";
            }
        }

        private void ActivateOverlayCanvas(bool active)
        {
            if (overlayCanvas == null) return;
            overlayCanvas.gameObject.SetActive(active);
            if (overlayCanvasGroup != null)
            {
                overlayCanvasGroup.alpha = active ? 1f : 0f;
                overlayCanvasGroup.interactable = active;
                overlayCanvasGroup.blocksRaycasts = active;
            }
            if (fullScreenBlocker != null)
            {
                // Always enforce 100% opaque solid pitch-black backdrop (zero semi-transparent bleed!)
                fullScreenBlocker.color = new Color32(0, 0, 0, 255);
                fullScreenBlocker.raycastTarget = active;
            }
        }

        private void HideAllPhaseViews()
        {
            if (slotReelViewRoot != null) slotReelViewRoot.gameObject.SetActive(false);
            if (revealViewRoot != null) revealViewRoot.gameObject.SetActive(false);
            if (versusViewRoot != null) versusViewRoot.gameObject.SetActive(false);
            if (loadingViewRoot != null) loadingViewRoot.gameObject.SetActive(false);
        }

        private void SetPvESkipVisible(bool visible)
        {
            if (pveSkipButton == null) return;
            bool allow = visible && lockedContext != null && lockedContext.Mode == MetaMatchMode.PvE && !pveSkipRequested;
            pveSkipButton.gameObject.SetActive(allow);
            pveSkipButton.interactable = allow;
            if (allow && pveSkipLabelText != null)
            {
                pveSkipLabelText.text = SpikeLocalization.Tr("BỎ QUA ››", "SKIP ››");
            }
        }

        // =====================================================================
        // UI CONSTRUCTION — 100% OPAQUE BLACK + SYMMETRICAL TWIN FRAMES
        // =====================================================================
        private void EnsureBuilt()
        {
            if (overlayCanvas != null)
            {
                return;
            }

            overlayCanvas = SpikeMetaVisualFactory.CreateMetaCanvas("PreMatchPresentationCanvas", transform, OverlaySortingOrder);
            overlayCanvasGroup = overlayCanvas.gameObject.AddComponent<CanvasGroup>();
            overlayCanvasGroup.alpha = 0f;
            overlayCanvasGroup.interactable = false;
            overlayCanvasGroup.blocksRaycasts = false;

            // 100% Opaque Solid Pitch-Black Full-Screen Cover (alpha = 1.0f — NEVER translucent dim!)
            fullScreenBlocker = SpikeMetaVisualFactory.CreateImage(
                "FullScreenOpaqueBlackCover",
                overlayCanvas.transform,
                SpikeMetaVisualFactory.GetWhiteSprite(),
                new Color32(0, 0, 0, 255),
                raycastTarget: true);
            SpikeMetaVisualFactory.StretchFull(fullScreenBlocker.rectTransform);

            fullBleedRoot = SpikeMetaVisualFactory.CreateStretchRect("FullBleedLayer", overlayCanvas.transform);

            safeContentRoot = SpikeMetaVisualFactory.CreateStretchRect("SafeContentRoot", overlayCanvas.transform);
            safeAreaFitter = safeContentRoot.gameObject.AddComponent<MetaSafeAreaFitter>();
            safeAreaFitter.Configure(includeReferencePadding: true);

            BuildTwinFrameMatchmakingAndRevealHierarchy();
            BuildVersusIntroHierarchy();
            BuildLoadingOverlayHierarchy();
            BuildPvESkipButton();

            HideAllPhaseViews();
            SetPvESkipVisible(false);
            overlayCanvas.gameObject.SetActive(false);
        }

        private void BuildTwinFrameMatchmakingAndRevealHierarchy()
        {
            slotReelViewRoot = SpikeMetaVisualFactory.CreateStretchRect("PvPSlotReelView", safeContentRoot);
            twinStageCanvasGroup = slotReelViewRoot.gameObject.AddComponent<CanvasGroup>();
            twinStageCanvasGroup.alpha = 1f;

            BuildLeftPlayerTwinFrame();
            BuildCenterMatchupAndWagerColumn();
            BuildRightRivalTwinReelAndRevealFrame();
        }

        private void BuildLeftPlayerTwinFrame()
        {
            leftPlayerHousing = SpikeMetaVisualFactory.CreateAnchoredRect(
                "LeftPlayerHousing",
                slotReelViewRoot,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(-TwinFrameHorizontalOffset, TwinFrameVerticalOffset),
                TwinFrameSize);

            Image housingCard = SpikeMetaVisualFactory.CreateFramedPanel(
                "HousingPanel",
                leftPlayerHousing,
                SpikeMetaVisualFactory.PanelModal96,
                SpikeMetaVisualFactory.HairlineGoldSubtle,
                out leftPlayerHousingBorder,
                raycastTarget: false);
            SpikeMetaVisualFactory.StretchFull(housingCard.rectTransform);
            SpikeMetaVisualFactory.ApplyHollowCardBorder(leftPlayerHousingBorder, SpikeMetaVisualFactory.HairlineGoldSubtle);

            leftPlayerHeaderText = SpikeMetaVisualFactory.CreateText(
                "HeaderTitle",
                leftPlayerHousing,
                "YOUR PLAYER",
                24,
                FontStyle.Bold,
                SpikeMetaVisualFactory.GoldBright,
                TextAnchor.MiddleCenter,
                exactSize: true);
            leftPlayerHeaderText.rectTransform.anchorMin = new Vector2(0f, 1f);
            leftPlayerHeaderText.rectTransform.anchorMax = new Vector2(1f, 1f);
            leftPlayerHeaderText.rectTransform.offsetMin = new Vector2(20f, -58f);
            leftPlayerHeaderText.rectTransform.offsetMax = new Vector2(-20f, -16f);

            // Upper Viewport Well — Identical to Right Rival Slot-Reel Viewport
            Image viewportWell = SpikeMetaVisualFactory.CreateFramedPanel(
                "PlayerSlotViewportMask",
                leftPlayerHousing,
                new Color(0.03f, 0.035f, 0.045f, 0.98f),
                SpikeMetaVisualFactory.HairlineStrong,
                out Image wellBorder,
                raycastTarget: false);
            leftPlayerViewportRect = viewportWell.rectTransform;
            leftPlayerViewportRect.anchorMin = new Vector2(0.5f, 0.5f);
            leftPlayerViewportRect.anchorMax = new Vector2(0.5f, 0.5f);
            leftPlayerViewportRect.pivot = new Vector2(0.5f, 0.5f);
            leftPlayerViewportRect.anchoredPosition = new Vector2(0f, TwinViewportCenterY);
            leftPlayerViewportRect.sizeDelta = TwinViewportSize;
            SpikeMetaVisualFactory.ApplyHollowCardBorder(wellBorder, SpikeMetaVisualFactory.HairlineStrong);

            leftPlayerViewportMask = viewportWell.gameObject.AddComponent<RectMask2D>();
            leftPlayerViewportMask.padding = Vector4.zero;
            leftPlayerViewportMask.softness = new Vector2Int(0, 16);

            // Subtle upper & lower darkened decorative slot plates so Left Frame mirrors the 3-row Right Slot-Reel window
            leftPlayerUpperGhostAvatar = CreateDecorativeGhostSlotCell(leftPlayerViewportRect, "UpperDecorativeCell", +152f);
            leftPlayerLowerGhostAvatar = CreateDecorativeGhostSlotCell(leftPlayerViewportRect, "LowerDecorativeCell", -152f);

            // Center Stationary Player Avatar Cell
            RectTransform centerCellRt = SpikeMetaVisualFactory.CreateAnchoredRect(
                "PlayerLockedAvatarCell",
                leftPlayerViewportRect,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                TwinCellSize);

            leftPlayerCenterRarityPlate = SpikeMetaVisualFactory.CreateFramedPanel(
                "RarityPlate",
                centerCellRt,
                SpikeMetaVisualFactory.PanelCharcoalDeep,
                SpikeMetaVisualFactory.Gold,
                out leftPlayerCenterPlateBorder,
                raycastTarget: false);
            SpikeMetaVisualFactory.StretchFull(leftPlayerCenterRarityPlate.rectTransform);
            SpikeMetaVisualFactory.ApplyHollowCardBorder(leftPlayerCenterPlateBorder, SpikeMetaVisualFactory.Gold);

            RectTransform avatarMask = SpikeMetaVisualFactory.CreateStretchRect("AvatarMask", leftPlayerCenterRarityPlate.transform, 8f, 6f, 8f, 6f);
            avatarMask.gameObject.AddComponent<RectMask2D>();

            leftPlayerAvatarImage = SpikeMetaVisualFactory.CreateImage(
                "PlayerAvatarFace",
                avatarMask,
                SpikeMetaVisualFactory.GetCharacterHeadPortraitSprite("spike"),
                Color.white,
                raycastTarget: false);
            leftPlayerAvatarImage.preserveAspect = true;
            leftPlayerAvatarImage.rectTransform.anchorMin = new Vector2(0.10f, 0f);
            leftPlayerAvatarImage.rectTransform.anchorMax = new Vector2(0.90f, 1f);
            leftPlayerAvatarImage.rectTransform.offsetMin = Vector2.zero;
            leftPlayerAvatarImage.rectTransform.offsetMax = Vector2.zero;

            BuildViewportTopAndBottomShades(leftPlayerViewportRect);

            // Identical Stationary Gold Selection Frame & Notches
            leftPlayerSelectionFrame = BuildSelectionFrameWithNotches(
                leftPlayerViewportRect,
                "PlayerCentralSelectionFrame",
                out leftPlayerSelectionBorder,
                out _);

            // Bottom Player Dossier Zone (Name, Rarity Badge, Role, OVR & 4 Stat Bars)
            RectTransform dossierRoot = SpikeMetaVisualFactory.CreateRect(
                "PlayerTwinDossier",
                leftPlayerHousing,
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(28f, 20f),
                new Vector2(-28f, 340f));

            BuildTwinDossierWidgets(
                dossierRoot,
                "Player",
                out leftPlayerRarityBadge,
                out leftPlayerNameText,
                out leftPlayerOvrText,
                out leftPlayerMetaText,
                leftPlayerStatRows);
        }

        private void BuildCenterMatchupAndWagerColumn()
        {
            centerMatchupCol = SpikeMetaVisualFactory.CreateAnchoredRect(
                "CenterMatchupColumn",
                slotReelViewRoot,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 38f),
                new Vector2(204f, 290f));

            centerVsMedallionRoot = SpikeMetaVisualFactory.CreateAnchoredRect(
                "CenterVsMedallion",
                centerMatchupCol,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 58f),
                new Vector2(132f, 132f));

            Image vsDisc = SpikeMetaVisualFactory.CreateImage(
                "VsDisc",
                centerVsMedallionRoot,
                SpikeMetaVisualFactory.GetCircleFillSprite(),
                new Color(0.05f, 0.06f, 0.08f, 0.96f),
                raycastTarget: false);
            SpikeMetaVisualFactory.StretchFull(vsDisc.rectTransform, 10f);

            Image vsRing = SpikeMetaVisualFactory.CreateImage(
                "VsRing",
                centerVsMedallionRoot,
                SpikeMetaVisualFactory.GetRadialRingSprite(),
                SpikeMetaVisualFactory.GoldBright,
                raycastTarget: false);
            SpikeMetaVisualFactory.StretchFull(vsRing.rectTransform, 6f);

            Text vsTxt = SpikeMetaVisualFactory.CreateText(
                "VsText",
                centerVsMedallionRoot,
                "VS",
                46,
                FontStyle.BoldAndItalic,
                SpikeMetaVisualFactory.GoldBright,
                TextAnchor.MiddleCenter,
                exactSize: true);
            SpikeMetaVisualFactory.StretchFull(vsTxt.rectTransform);

            // Locked Wager Pill with Real Diamond Sprite
            Image wagerPill = SpikeMetaVisualFactory.CreateFramedPanel(
                "LockedWagerPill",
                centerMatchupCol,
                SpikeMetaVisualFactory.PanelModal96,
                SpikeMetaVisualFactory.HairlineGoldSubtle,
                out Image wagerBorder,
                raycastTarget: false);
            slotWagerPillRoot = wagerPill.rectTransform;
            slotWagerPillRoot.anchorMin = new Vector2(0.5f, 0.5f);
            slotWagerPillRoot.anchorMax = new Vector2(0.5f, 0.5f);
            slotWagerPillRoot.pivot = new Vector2(0.5f, 0.5f);
            slotWagerPillRoot.anchoredPosition = new Vector2(0f, -64f);
            slotWagerPillRoot.sizeDelta = new Vector2(192f, 76f);
            SpikeMetaVisualFactory.ApplyHollowCardBorder(wagerBorder, SpikeMetaVisualFactory.HairlineGoldSubtle);

            slotWagerCaptionText = SpikeMetaVisualFactory.CreateText(
                "WagerCaption",
                slotWagerPillRoot,
                "LOCKED WAGER",
                15,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TextMuted,
                TextAnchor.MiddleCenter,
                exactSize: true);
            slotWagerCaptionText.rectTransform.anchorMin = new Vector2(0f, 0.54f);
            slotWagerCaptionText.rectTransform.anchorMax = new Vector2(1f, 0.94f);
            slotWagerCaptionText.rectTransform.offsetMin = new Vector2(8f, 0f);
            slotWagerCaptionText.rectTransform.offsetMax = new Vector2(-8f, 0f);

            slotWagerTagText = SpikeMetaVisualFactory.CreateText(
                "LockedWagerSubtitle",
                slotWagerPillRoot,
                "3",
                25,
                FontStyle.Bold,
                SpikeMetaVisualFactory.GoldBright,
                TextAnchor.MiddleCenter,
                exactSize: true);
            slotWagerTagText.rectTransform.anchorMin = new Vector2(0f, 0.08f);
            slotWagerTagText.rectTransform.anchorMax = new Vector2(1f, 0.56f);
            slotWagerTagText.rectTransform.offsetMin = new Vector2(10f, 0f);
            slotWagerTagText.rectTransform.offsetMax = new Vector2(-10f, 0f);
        }

        private void BuildRightRivalTwinReelAndRevealFrame()
        {
            slotMachineHousing = SpikeMetaVisualFactory.CreateAnchoredRect(
                "SlotMachineHousing",
                slotReelViewRoot,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(TwinFrameHorizontalOffset, TwinFrameVerticalOffset),
                TwinFrameSize);

            Image housingCard = SpikeMetaVisualFactory.CreateFramedPanel(
                "HousingPanel",
                slotMachineHousing,
                SpikeMetaVisualFactory.PanelModal96,
                SpikeMetaVisualFactory.HairlineGoldSubtle,
                out rightHousingBorder,
                raycastTarget: false);
            SpikeMetaVisualFactory.StretchFull(housingCard.rectTransform);
            SpikeMetaVisualFactory.ApplyHollowCardBorder(rightHousingBorder, SpikeMetaVisualFactory.HairlineGoldSubtle);

            slotHeaderTitleText = SpikeMetaVisualFactory.CreateText(
                "HeaderTitle",
                slotMachineHousing,
                "SEARCHING FOR RIVAL...",
                24,
                FontStyle.Bold,
                SpikeMetaVisualFactory.GoldBright,
                TextAnchor.MiddleCenter,
                exactSize: true);
            slotHeaderTitleText.horizontalOverflow = HorizontalWrapMode.Wrap;
            slotHeaderTitleText.verticalOverflow = VerticalWrapMode.Truncate;
            slotHeaderTitleText.resizeTextForBestFit = true;
            slotHeaderTitleText.resizeTextMinSize = 16;
            slotHeaderTitleText.resizeTextMaxSize = 24;
            slotHeaderTitleText.rectTransform.anchorMin = new Vector2(0f, 1f);
            slotHeaderTitleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            slotHeaderTitleText.rectTransform.offsetMin = new Vector2(20f, -58f);
            slotHeaderTitleText.rectTransform.offsetMax = new Vector2(-20f, -16f);

            // Masked Vertical Viewport (Upper Half — Matches Left Player Viewport 1:1)
            Image viewportWell = SpikeMetaVisualFactory.CreateFramedPanel(
                "SlotViewportMask",
                slotMachineHousing,
                new Color(0.03f, 0.035f, 0.045f, 0.98f),
                SpikeMetaVisualFactory.HairlineStrong,
                out Image wellBorder,
                raycastTarget: false);
            slotViewportMaskRect = viewportWell.rectTransform;
            slotViewportMaskRect.anchorMin = new Vector2(0.5f, 0.5f);
            slotViewportMaskRect.anchorMax = new Vector2(0.5f, 0.5f);
            slotViewportMaskRect.pivot = new Vector2(0.5f, 0.5f);
            slotViewportMaskRect.anchoredPosition = new Vector2(0f, TwinViewportCenterY);
            slotViewportMaskRect.sizeDelta = TwinViewportSize;
            SpikeMetaVisualFactory.ApplyHollowCardBorder(wellBorder, SpikeMetaVisualFactory.HairlineStrong);

            slotViewportMask = viewportWell.gameObject.AddComponent<RectMask2D>();
            slotViewportMask.padding = Vector4.zero;
            slotViewportMask.softness = new Vector2Int(0, 16);

            // Moving Strip Container (Avatar + Rarity Background ONLY — ZERO Text components!)
            reelStripContent = SpikeMetaVisualFactory.CreateAnchoredRect(
                "ReelStripContent",
                slotViewportMaskRect,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(260f, TwinViewportSize.y));

            BuildViewportTopAndBottomShades(slotViewportMaskRect);

            // Stationary Central Selection Frame (Sibling OUTSIDE ReelStripContent -> 0.0 px movement!)
            centralSelectionFrame = BuildSelectionFrameWithNotches(
                slotViewportMaskRect,
                "CentralSelectionFrame",
                out centralSelectionBorder,
                out centralSelectionFlash);

            // 1) Mystery Searching Placeholder in Bottom Zone while Spinning (Zero Rival Leak!)
            rivalSearchingPlaceholderRoot = SpikeMetaVisualFactory.CreateRect(
                "RivalSearchingMysteryDossier",
                slotMachineHousing,
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(28f, 20f),
                new Vector2(-28f, 340f));

            RevealStatRowView[] mysteryRows = new RevealStatRowView[4];
            BuildTwinDossierWidgets(
                rivalSearchingPlaceholderRoot,
                "Mystery",
                out rivalMysteryBadge,
                out rivalMysteryNameText,
                out rivalMysteryOvrText,
                out rivalMysteryMetaText,
                mysteryRows);
            rivalMysteryOvrText.color = SpikeMetaVisualFactory.TextMuted;
            rivalMysteryMetaText.color = SpikeMetaVisualFactory.TextMuted;
            for (int i = 0; i < 4; i++)
            {
                rivalMysteryStatValueTexts[i] = mysteryRows[i].valueText;
                mysteryRows[i].valueText.text = "???";
                mysteryRows[i].valueText.color = SpikeMetaVisualFactory.TextMuted;
                mysteryRows[i].barFill.rectTransform.anchorMax = new Vector2(0f, 1f);
            }

            // 2) In-Place Post-Spin Reveal Hierarchy (Child of Right Twin Frame — Strictly Inactive During Spin!)
            revealViewRoot = SpikeMetaVisualFactory.CreateStretchRect("OpponentRevealView", slotMachineHousing);
            revealCanvasGroup = revealViewRoot.gameObject.AddComponent<CanvasGroup>();

            Image card = SpikeMetaVisualFactory.CreateFramedPanel(
                "RevealDossierCard",
                revealViewRoot,
                new Color(0f, 0f, 0f, 0f),
                new Color(1f, 1f, 1f, 0f),
                out revealCardBorder,
                raycastTarget: false);
            revealCardRect = card.rectTransform;
            SpikeMetaVisualFactory.StretchFull(revealCardRect);

            // Subtle in-place avatar highlight socket aligned right onto the stopped central selection slot
            revealPortraitSocket = SpikeMetaVisualFactory.CreateAnchoredRect(
                "RevealPortraitSocket",
                revealCardRect,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, TwinViewportCenterY),
                TwinCellSize);

            revealPortraitRarityPlate = SpikeMetaVisualFactory.CreateFramedPanel(
                "PortraitRarityPlate",
                revealPortraitSocket,
                SpikeMetaVisualFactory.PanelCharcoalDeep,
                SpikeMetaVisualFactory.Gold,
                out revealPortraitBorder,
                raycastTarget: false);
            SpikeMetaVisualFactory.StretchFull(revealPortraitRarityPlate.rectTransform);

            RectTransform portraitClip = SpikeMetaVisualFactory.CreateStretchRect("PortraitClip", revealPortraitRarityPlate.transform, 8f, 6f, 8f, 6f);
            portraitClip.gameObject.AddComponent<RectMask2D>();

            revealPortraitAura = SpikeMetaVisualFactory.CreateImage(
                "PortraitAura",
                portraitClip,
                SpikeMetaVisualFactory.GetRadialHaloSprite(),
                new Color(0.9f, 0.7f, 0.3f, 0.35f),
                raycastTarget: false);
            SpikeMetaVisualFactory.StretchFull(revealPortraitAura.rectTransform, -14f);

            revealPortraitImage = SpikeMetaVisualFactory.CreateImage(
                "OpponentPortrait",
                portraitClip,
                SpikeMetaVisualFactory.GetCharacterHeadPortraitSprite("opponent"),
                Color.white,
                raycastTarget: false);
            revealPortraitImage.preserveAspect = true;
            revealPortraitImage.rectTransform.anchorMin = new Vector2(0.10f, 0f);
            revealPortraitImage.rectTransform.anchorMax = new Vector2(0.90f, 1f);
            revealPortraitImage.rectTransform.offsetMin = Vector2.zero;
            revealPortraitImage.rectTransform.offsetMax = Vector2.zero;

            // Hidden status eyebrow mirror for state diagnostics while top frame HeaderTitle displays it prominently
            revealEyebrowText = SpikeMetaVisualFactory.CreateText(
                "EyebrowLabel",
                revealCardRect,
                "OPPONENT IDENTIFIED",
                16,
                FontStyle.Bold,
                new Color(1f, 1f, 1f, 0f),
                TextAnchor.MiddleCenter,
                exactSize: true);
            revealEyebrowText.rectTransform.anchorMin = new Vector2(0f, 1f);
            revealEyebrowText.rectTransform.anchorMax = new Vector2(1f, 1f);
            revealEyebrowText.rectTransform.offsetMin = new Vector2(20f, -58f);
            revealEyebrowText.rectTransform.offsetMax = new Vector2(-20f, -16f);

            // Bottom Rival Revealed Dossier (Exact Symmetrical Mirror of Left Player Twin Dossier!)
            RectTransform revealDossierRoot = SpikeMetaVisualFactory.CreateRect(
                "RevealDetailsColumn",
                revealCardRect,
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(28f, 20f),
                new Vector2(-28f, 340f));

            BuildTwinDossierWidgets(
                revealDossierRoot,
                "Opponent",
                out revealRarityBadge,
                out revealOpponentNameText,
                out revealOvrValueText,
                out revealOpponentMetaText,
                revealStatRows);
        }

        private static Image CreateDecorativeGhostSlotCell(RectTransform viewportParent, string name, float offsetY)
        {
            RectTransform cellRt = SpikeMetaVisualFactory.CreateAnchoredRect(
                name,
                viewportParent,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, offsetY),
                TwinCellSize);

            Image bg = SpikeMetaVisualFactory.CreateFramedPanel(
                "GhostPlate",
                cellRt,
                new Color(0.05f, 0.06f, 0.08f, 0.55f),
                new Color(1f, 1f, 1f, 0.10f),
                out Image rim,
                raycastTarget: false);
            SpikeMetaVisualFactory.StretchFull(bg.rectTransform);
            SpikeMetaVisualFactory.ApplyHollowCardBorder(rim, new Color(1f, 1f, 1f, 0.10f));

            RectTransform mask = SpikeMetaVisualFactory.CreateStretchRect("AvatarMask", bg.transform, 8f, 6f, 8f, 6f);
            mask.gameObject.AddComponent<RectMask2D>();

            Image ghostAvatar = SpikeMetaVisualFactory.CreateImage(
                "GhostSilhouette",
                mask,
                SpikeMetaVisualFactory.GetCharacterHeadPortraitSprite("spike"),
                new Color(0.14f, 0.16f, 0.20f, 0.34f),
                raycastTarget: false);
            ghostAvatar.preserveAspect = true;
            ghostAvatar.rectTransform.anchorMin = new Vector2(0.10f, 0f);
            ghostAvatar.rectTransform.anchorMax = new Vector2(0.90f, 1f);
            ghostAvatar.rectTransform.offsetMin = Vector2.zero;
            ghostAvatar.rectTransform.offsetMax = Vector2.zero;
            return ghostAvatar;
        }

        private static void BuildViewportTopAndBottomShades(RectTransform viewportRect)
        {
            Image topFade = SpikeMetaVisualFactory.CreateImage(
                "TopBoundaryShade",
                viewportRect,
                SpikeMetaVisualFactory.GetWhiteSprite(),
                new Color(0.015f, 0.018f, 0.025f, 0.68f),
                raycastTarget: false);
            topFade.rectTransform.anchorMin = new Vector2(0f, 1f);
            topFade.rectTransform.anchorMax = new Vector2(1f, 1f);
            topFade.rectTransform.pivot = new Vector2(0.5f, 1f);
            topFade.rectTransform.anchoredPosition = Vector2.zero;
            topFade.rectTransform.sizeDelta = new Vector2(0f, 68f);

            Image botFade = SpikeMetaVisualFactory.CreateImage(
                "BottomBoundaryShade",
                viewportRect,
                SpikeMetaVisualFactory.GetWhiteSprite(),
                new Color(0.015f, 0.018f, 0.025f, 0.68f),
                raycastTarget: false);
            botFade.rectTransform.anchorMin = new Vector2(0f, 0f);
            botFade.rectTransform.anchorMax = new Vector2(1f, 0f);
            botFade.rectTransform.pivot = new Vector2(0.5f, 0f);
            botFade.rectTransform.anchoredPosition = Vector2.zero;
            botFade.rectTransform.sizeDelta = new Vector2(0f, 68f);
        }

        private static RectTransform BuildSelectionFrameWithNotches(
            RectTransform viewportRect,
            string frameName,
            out Image frameBorder,
            out Image landingFlash)
        {
            RectTransform frameRt = SpikeMetaVisualFactory.CreateAnchoredRect(
                frameName,
                viewportRect,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                TwinSelectionFrameSize);

            landingFlash = SpikeMetaVisualFactory.CreateImage(
                "LandingFlashFill",
                frameRt,
                SpikeMetaVisualFactory.GetWhiteSprite(),
                new Color(1f, 0.86f, 0.48f, 0f),
                raycastTarget: false);
            SpikeMetaVisualFactory.StretchFull(landingFlash.rectTransform);

            frameBorder = SpikeMetaVisualFactory.CreateImage(
                "SelectionFrameBorder",
                frameRt,
                SpikeMetaVisualFactory.GetWhiteSprite(),
                SpikeMetaVisualFactory.GoldBright,
                raycastTarget: false);
            SpikeMetaVisualFactory.StretchFull(frameBorder.rectTransform);
            SpikeMetaVisualFactory.ApplyHollowCardBorder(frameBorder, SpikeMetaVisualFactory.GoldBright);

            Image leftPointer = SpikeMetaVisualFactory.CreateIcon(
                "LeftCenterNotch",
                frameRt,
                MetaIconKind.Play,
                SpikeMetaVisualFactory.GoldBright,
                new Vector2(20f, 20f));
            leftPointer.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            leftPointer.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            leftPointer.rectTransform.anchoredPosition = new Vector2(-13f, 0f);

            Image rightPointer = SpikeMetaVisualFactory.CreateIcon(
                "RightCenterNotch",
                frameRt,
                MetaIconKind.Play,
                SpikeMetaVisualFactory.GoldBright,
                new Vector2(20f, 20f));
            rightPointer.rectTransform.anchorMin = new Vector2(1f, 0.5f);
            rightPointer.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            rightPointer.rectTransform.anchoredPosition = new Vector2(13f, 0f);
            rightPointer.rectTransform.localScale = new Vector3(-1f, 1f, 1f);

            return frameRt;
        }

        private static void BuildTwinDossierWidgets(
            RectTransform dossierRoot,
            string prefix,
            out SerializedRarityBadge rarityBadge,
            out Text nameText,
            out Text ovrText,
            out Text metaText,
            RevealStatRowView[] statRowsOut)
        {
            rarityBadge = BuildCompactRarityBadge(dossierRoot, $"{prefix}RarityBadge", new Vector2(58f, 70f));
            rarityBadge.background.rectTransform.anchorMin = new Vector2(0f, 1f);
            rarityBadge.background.rectTransform.anchorMax = new Vector2(0f, 1f);
            rarityBadge.background.rectTransform.pivot = new Vector2(0f, 1f);
            rarityBadge.background.rectTransform.anchoredPosition = new Vector2(0f, -4f);

            nameText = SpikeMetaVisualFactory.CreateText(
                $"{prefix}NameText",
                dossierRoot,
                "CHARACTER #01",
                26,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TextPrimary,
                TextAnchor.LowerLeft,
                exactSize: true);
            nameText.horizontalOverflow = HorizontalWrapMode.Wrap;
            nameText.verticalOverflow = VerticalWrapMode.Truncate;
            nameText.resizeTextForBestFit = true;
            nameText.resizeTextMinSize = 16;
            nameText.resizeTextMaxSize = 26;
            nameText.rectTransform.anchorMin = new Vector2(0f, 1f);
            nameText.rectTransform.anchorMax = new Vector2(0.74f, 1f);
            nameText.rectTransform.offsetMin = new Vector2(72f, -42f);
            nameText.rectTransform.offsetMax = new Vector2(-6f, -4f);

            ovrText = SpikeMetaVisualFactory.CreateText(
                $"{prefix}OvrText",
                dossierRoot,
                "OVR 140",
                24,
                FontStyle.Bold,
                SpikeMetaVisualFactory.GoldBright,
                TextAnchor.LowerRight,
                exactSize: true);
            ovrText.horizontalOverflow = HorizontalWrapMode.Wrap;
            ovrText.verticalOverflow = VerticalWrapMode.Truncate;
            ovrText.resizeTextForBestFit = true;
            ovrText.resizeTextMinSize = 16;
            ovrText.resizeTextMaxSize = 24;
            ovrText.rectTransform.anchorMin = new Vector2(0.73f, 1f);
            ovrText.rectTransform.anchorMax = new Vector2(1f, 1f);
            ovrText.rectTransform.offsetMin = new Vector2(0f, -42f);
            ovrText.rectTransform.offsetMax = new Vector2(0f, -4f);

            metaText = SpikeMetaVisualFactory.CreateText(
                $"{prefix}MetaText",
                dossierRoot,
                "WS • WING SPIKER",
                18,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TextSecondary,
                TextAnchor.UpperLeft,
                exactSize: true);
            metaText.horizontalOverflow = HorizontalWrapMode.Wrap;
            metaText.verticalOverflow = VerticalWrapMode.Truncate;
            metaText.resizeTextForBestFit = true;
            metaText.resizeTextMinSize = 13;
            metaText.resizeTextMaxSize = 18;
            metaText.rectTransform.anchorMin = new Vector2(0f, 1f);
            metaText.rectTransform.anchorMax = new Vector2(1f, 1f);
            metaText.rectTransform.offsetMin = new Vector2(72f, -76f);
            metaText.rectTransform.offsetMax = new Vector2(0f, -44f);

            Image divider = SpikeMetaVisualFactory.CreateImage(
                "DividerLine",
                dossierRoot,
                SpikeMetaVisualFactory.GetWhiteSprite(),
                SpikeMetaVisualFactory.HairlineSoft,
                raycastTarget: false);
            divider.rectTransform.anchorMin = new Vector2(0f, 1f);
            divider.rectTransform.anchorMax = new Vector2(1f, 1f);
            divider.rectTransform.offsetMin = new Vector2(0f, -90f);
            divider.rectTransform.offsetMax = new Vector2(0f, -88f);

            string[] labels = { "ATK", "DEF", "SPD", "JMP" };
            for (int i = 0; i < 4; i++)
            {
                float topOffset = -104f - i * 54f;
                RectTransform rowRt = SpikeMetaVisualFactory.CreateRect(
                    $"{prefix}StatRow_{labels[i]}",
                    dossierRoot,
                    new Vector2(0f, 1f),
                    new Vector2(1f, 1f),
                    new Vector2(0f, topOffset - 42f),
                    new Vector2(0f, topOffset));

                Text lbl = SpikeMetaVisualFactory.CreateText(
                    "StatLabel",
                    rowRt,
                    labels[i],
                    20,
                    FontStyle.Bold,
                    SpikeMetaVisualFactory.TextSecondary,
                    TextAnchor.MiddleLeft,
                    exactSize: true);
                lbl.rectTransform.anchorMin = new Vector2(0f, 0f);
                lbl.rectTransform.anchorMax = new Vector2(0f, 1f);
                lbl.rectTransform.offsetMin = Vector2.zero;
                lbl.rectTransform.offsetMax = new Vector2(64f, 0f);

                Text val = SpikeMetaVisualFactory.CreateText(
                    "StatValue",
                    rowRt,
                    "140",
                    21,
                    FontStyle.Bold,
                    SpikeMetaVisualFactory.TextPrimary,
                    TextAnchor.MiddleRight,
                    exactSize: true);
                val.rectTransform.anchorMin = new Vector2(1f, 0f);
                val.rectTransform.anchorMax = new Vector2(1f, 1f);
                val.rectTransform.offsetMin = new Vector2(-72f, 0f);
                val.rectTransform.offsetMax = Vector2.zero;

                Image track = SpikeMetaVisualFactory.CreateFramedPanel(
                    "BarTrack",
                    rowRt,
                    new Color(0.03f, 0.035f, 0.045f, 0.94f),
                    SpikeMetaVisualFactory.HairlineSoft,
                    out Image trackBorder,
                    raycastTarget: false);
                track.rectTransform.anchorMin = new Vector2(0f, 0.5f);
                track.rectTransform.anchorMax = new Vector2(1f, 0.5f);
                track.rectTransform.offsetMin = new Vector2(72f, -9f);
                track.rectTransform.offsetMax = new Vector2(-82f, 9f);
                SpikeMetaVisualFactory.ApplyHollowCardBorder(trackBorder, SpikeMetaVisualFactory.HairlineSoft);

                Image fill = SpikeMetaVisualFactory.CreateImage(
                    "BarFill",
                    track.transform,
                    SpikeMetaVisualFactory.GetWhiteSprite(),
                    SpikeMetaVisualFactory.Gold,
                    raycastTarget: false);
                fill.rectTransform.anchorMin = Vector2.zero;
                fill.rectTransform.anchorMax = new Vector2(0.5f, 1f);
                fill.rectTransform.offsetMin = new Vector2(2f, 2f);
                fill.rectTransform.offsetMax = new Vector2(-2f, -2f);

                statRowsOut[i] = new RevealStatRowView
                {
                    root = rowRt,
                    labelText = lbl,
                    valueText = val,
                    barFill = fill
                };
            }
        }

        private void EnsureReelCellPoolSize(int requiredCount)
        {
            while (reelCells.Count < requiredCount)
            {
                int idx = reelCells.Count;
                RectTransform cellRt = SpikeMetaVisualFactory.CreateAnchoredRect(
                    $"ReelAvatarCell_{idx:00}",
                    reelStripContent,
                    new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f),
                    Vector2.zero,
                    TwinCellSize);

                Image bg = SpikeMetaVisualFactory.CreateFramedPanel(
                    "RarityPlate",
                    cellRt,
                    SpikeMetaVisualFactory.PanelCharcoalDeep,
                    SpikeMetaVisualFactory.HairlineStrong,
                    out Image rim,
                    raycastTarget: false);
                SpikeMetaVisualFactory.StretchFull(bg.rectTransform);
                SpikeMetaVisualFactory.ApplyHollowCardBorder(rim, SpikeMetaVisualFactory.HairlineStrong);

                RectTransform avatarMask = SpikeMetaVisualFactory.CreateStretchRect("AvatarMask", bg.transform, 8f, 6f, 8f, 6f);
                avatarMask.gameObject.AddComponent<RectMask2D>();

                Image portrait = SpikeMetaVisualFactory.CreateImage(
                    "AvatarFace",
                    avatarMask,
                    SpikeMetaVisualFactory.GetCharacterHeadPortraitSprite("opponent"),
                    Color.white,
                    raycastTarget: false);
                portrait.preserveAspect = true;
                portrait.rectTransform.anchorMin = new Vector2(0.10f, 0f);
                portrait.rectTransform.anchorMax = new Vector2(0.90f, 1f);
                portrait.rectTransform.offsetMin = Vector2.zero;
                portrait.rectTransform.offsetMax = Vector2.zero;

                reelCells.Add(new ReelCellView
                {
                    logicalIndex = idx,
                    root = cellRt,
                    rarityBg = bg,
                    border = rim,
                    portraitImage = portrait
                });
            }
        }

        private void BuildVersusIntroHierarchy()
        {
            versusViewRoot = SpikeMetaVisualFactory.CreateStretchRect("SharedVersusIntroView", fullBleedRoot);

            versusShakeContainer = SpikeMetaVisualFactory.CreateStretchRect("VersusShakeContainer", versusViewRoot, -48f, -48f, -48f, -48f);

            GameObject leftBgGo = new GameObject("PlayerRarityRegion", typeof(RectTransform), typeof(CanvasRenderer), typeof(DiagonalSplitRegionGraphic));
            leftBgGo.transform.SetParent(versusShakeContainer, false);
            playerDiagonalBg = leftBgGo.GetComponent<DiagonalSplitRegionGraphic>();
            playerDiagonalBg.raycastTarget = false;
            SpikeMetaVisualFactory.StretchFull(playerDiagonalBg.rectTransform);

            GameObject rightBgGo = new GameObject("OpponentRarityRegion", typeof(RectTransform), typeof(CanvasRenderer), typeof(DiagonalSplitRegionGraphic));
            rightBgGo.transform.SetParent(versusShakeContainer, false);
            opponentDiagonalBg = rightBgGo.GetComponent<DiagonalSplitRegionGraphic>();
            opponentDiagonalBg.raycastTarget = false;
            SpikeMetaVisualFactory.StretchFull(opponentDiagonalBg.rectTransform);

            // Render backdrop speed-line streaks BEFORE character portraits so zero lines slash across faces or jerseys!
            for (int i = 0; i < energyStreaks.Length; i++)
            {
                GameObject stGo = new GameObject($"DirectionalStreak_{i:00}", typeof(RectTransform), typeof(CanvasRenderer), typeof(AngledEnergyStreakGraphic));
                stGo.transform.SetParent(versusShakeContainer, false);
                AngledEnergyStreakGraphic st = stGo.GetComponent<AngledEnergyStreakGraphic>();
                st.raycastTarget = false;
                st.color = new Color(1f, 1f, 1f, 0f);
                st.SetSkew((i % 2 == 0) ? 44f : -44f);
                RectTransform stRt = st.rectTransform;
                stRt.anchorMin = new Vector2(0.5f, 0.5f);
                stRt.anchorMax = new Vector2(0.5f, 0.5f);
                stRt.sizeDelta = new Vector2(460f, 16f);
                stRt.localEulerAngles = new Vector3(0f, 0f, -14f);
                energyStreaks[i] = st;
                energyStreakRects[i] = stRt;
            }

            playerFaceMaskRect = SpikeMetaVisualFactory.CreateRect(
                "PlayerFaceTerritory",
                versusShakeContainer,
                new Vector2(0.03f, 0.16f),
                new Vector2(0.45f, 0.93f),
                Vector2.zero,
                Vector2.zero);
            playerFaceMaskRect.gameObject.AddComponent<RectMask2D>();

            playerFaceSlideRect = SpikeMetaVisualFactory.CreateStretchRect("PlayerFaceSlide", playerFaceMaskRect);
            playerFaceImage = SpikeMetaVisualFactory.CreateImage(
                "PlayerLargeFace",
                playerFaceSlideRect,
                SpikeMetaVisualFactory.GetCharacterHeadPortraitSprite("spike"),
                Color.white,
                raycastTarget: false);
            playerFaceImage.preserveAspect = true;
            SpikeMetaVisualFactory.StretchFull(playerFaceImage.rectTransform);

            opponentFaceMaskRect = SpikeMetaVisualFactory.CreateRect(
                "OpponentFaceTerritory",
                versusShakeContainer,
                new Vector2(0.55f, 0.16f),
                new Vector2(0.97f, 0.93f),
                Vector2.zero,
                Vector2.zero);
            opponentFaceMaskRect.gameObject.AddComponent<RectMask2D>();

            opponentFaceSlideRect = SpikeMetaVisualFactory.CreateStretchRect("OpponentFaceSlide", opponentFaceMaskRect);
            opponentFaceImage = SpikeMetaVisualFactory.CreateImage(
                "OpponentLargeFace",
                opponentFaceSlideRect,
                SpikeMetaVisualFactory.GetCharacterHeadPortraitSprite("opponent"),
                Color.white,
                raycastTarget: false);
            opponentFaceImage.preserveAspect = true;
            SpikeMetaVisualFactory.StretchFull(opponentFaceImage.rectTransform);

            GameObject boltGo = new GameObject("DiagonalLightningSlash", typeof(RectTransform), typeof(CanvasRenderer), typeof(DiagonalLightningSlashGraphic));
            boltGo.transform.SetParent(versusShakeContainer, false);
            diagonalLightning = boltGo.GetComponent<DiagonalLightningSlashGraphic>();
            diagonalLightning.raycastTarget = false;
            SpikeMetaVisualFactory.StretchFull(diagonalLightning.rectTransform);

            versusSafeOverlayRoot = SpikeMetaVisualFactory.CreateStretchRect("VersusSafeOverlay", versusViewRoot, 48f, 32f, 48f, 32f);
            MetaSafeAreaFitter vsSafeFitter = versusSafeOverlayRoot.gameObject.AddComponent<MetaSafeAreaFitter>();
            vsSafeFitter.Configure(includeReferencePadding: true);

            Image pCard = SpikeMetaVisualFactory.CreateFramedPanel(
                "VersusPlayerNameplate",
                versusSafeOverlayRoot,
                SpikeMetaVisualFactory.PanelModal96,
                SpikeMetaVisualFactory.Gold,
                out versusPlayerCardBorder,
                raycastTarget: false);
            versusPlayerCardRect = pCard.rectTransform;
            versusPlayerCardRect.anchorMin = new Vector2(0f, 0f);
            versusPlayerCardRect.anchorMax = new Vector2(0f, 0f);
            versusPlayerCardRect.pivot = new Vector2(0f, 0f);
            versusPlayerCardRect.anchoredPosition = new Vector2(24f, 24f);
            versusPlayerCardRect.sizeDelta = new Vector2(540f, 122f);

            versusPlayerRarityBadge = BuildCompactRarityBadge(versusPlayerCardRect, "PlayerRarityBadge", new Vector2(64f, 78f));
            versusPlayerRarityBadge.background.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            versusPlayerRarityBadge.background.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            versusPlayerRarityBadge.background.rectTransform.pivot = new Vector2(0f, 0.5f);
            versusPlayerRarityBadge.background.rectTransform.anchoredPosition = new Vector2(18f, 0f);

            versusPlayerNameText = SpikeMetaVisualFactory.CreateText(
                "PlayerNameText",
                versusPlayerCardRect,
                "PLAYER #07",
                30,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TextPrimary,
                TextAnchor.LowerLeft,
                exactSize: true);
            versusPlayerNameText.horizontalOverflow = HorizontalWrapMode.Wrap;
            versusPlayerNameText.verticalOverflow = VerticalWrapMode.Truncate;
            versusPlayerNameText.resizeTextForBestFit = true;
            versusPlayerNameText.resizeTextMinSize = 20;
            versusPlayerNameText.resizeTextMaxSize = 30;
            versusPlayerNameText.rectTransform.anchorMin = new Vector2(0f, 0.50f);
            versusPlayerNameText.rectTransform.anchorMax = new Vector2(1f, 0.92f);
            versusPlayerNameText.rectTransform.offsetMin = new Vector2(98f, 0f);
            versusPlayerNameText.rectTransform.offsetMax = new Vector2(-18f, 0f);

            versusPlayerMetaText = SpikeMetaVisualFactory.CreateText(
                "PlayerMetaText",
                versusPlayerCardRect,
                "WS · LV.01 · OVR 130",
                21,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TextSecondary,
                TextAnchor.UpperLeft,
                exactSize: true);
            versusPlayerMetaText.horizontalOverflow = HorizontalWrapMode.Wrap;
            versusPlayerMetaText.verticalOverflow = VerticalWrapMode.Truncate;
            versusPlayerMetaText.resizeTextForBestFit = true;
            versusPlayerMetaText.resizeTextMinSize = 15;
            versusPlayerMetaText.resizeTextMaxSize = 21;
            versusPlayerMetaText.rectTransform.anchorMin = new Vector2(0f, 0.10f);
            versusPlayerMetaText.rectTransform.anchorMax = new Vector2(1f, 0.50f);
            versusPlayerMetaText.rectTransform.offsetMin = new Vector2(98f, 0f);
            versusPlayerMetaText.rectTransform.offsetMax = new Vector2(-18f, 0f);

            Image oCard = SpikeMetaVisualFactory.CreateFramedPanel(
                "VersusOpponentNameplate",
                versusSafeOverlayRoot,
                SpikeMetaVisualFactory.PanelModal96,
                SpikeMetaVisualFactory.CinnabarRival,
                out versusOpponentCardBorder,
                raycastTarget: false);
            versusOpponentCardRect = oCard.rectTransform;
            versusOpponentCardRect.anchorMin = new Vector2(1f, 0f);
            versusOpponentCardRect.anchorMax = new Vector2(1f, 0f);
            versusOpponentCardRect.pivot = new Vector2(1f, 0f);
            versusOpponentCardRect.anchoredPosition = new Vector2(-24f, 24f);
            versusOpponentCardRect.sizeDelta = new Vector2(540f, 122f);

            versusOpponentRarityBadge = BuildCompactRarityBadge(versusOpponentCardRect, "OpponentRarityBadge", new Vector2(64f, 78f));
            versusOpponentRarityBadge.background.rectTransform.anchorMin = new Vector2(1f, 0.5f);
            versusOpponentRarityBadge.background.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            versusOpponentRarityBadge.background.rectTransform.pivot = new Vector2(1f, 0.5f);
            versusOpponentRarityBadge.background.rectTransform.anchoredPosition = new Vector2(-18f, 0f);

            versusOpponentNameText = SpikeMetaVisualFactory.CreateText(
                "OpponentNameText",
                versusOpponentCardRect,
                "OPPONENT #01",
                30,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TextPrimary,
                TextAnchor.LowerRight,
                exactSize: true);
            versusOpponentNameText.horizontalOverflow = HorizontalWrapMode.Wrap;
            versusOpponentNameText.verticalOverflow = VerticalWrapMode.Truncate;
            versusOpponentNameText.resizeTextForBestFit = true;
            versusOpponentNameText.resizeTextMinSize = 20;
            versusOpponentNameText.resizeTextMaxSize = 30;
            versusOpponentNameText.rectTransform.anchorMin = new Vector2(0f, 0.50f);
            versusOpponentNameText.rectTransform.anchorMax = new Vector2(1f, 0.92f);
            versusOpponentNameText.rectTransform.offsetMin = new Vector2(18f, 0f);
            versusOpponentNameText.rectTransform.offsetMax = new Vector2(-98f, 0f);

            versusOpponentMetaText = SpikeMetaVisualFactory.CreateText(
                "OpponentMetaText",
                versusOpponentCardRect,
                "MB · OVR 140",
                21,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TextSecondary,
                TextAnchor.UpperRight,
                exactSize: true);
            versusOpponentMetaText.horizontalOverflow = HorizontalWrapMode.Wrap;
            versusOpponentMetaText.verticalOverflow = VerticalWrapMode.Truncate;
            versusOpponentMetaText.resizeTextForBestFit = true;
            versusOpponentMetaText.resizeTextMinSize = 15;
            versusOpponentMetaText.resizeTextMaxSize = 21;
            versusOpponentMetaText.rectTransform.anchorMin = new Vector2(0f, 0.10f);
            versusOpponentMetaText.rectTransform.anchorMax = new Vector2(1f, 0.50f);
            versusOpponentMetaText.rectTransform.offsetMin = new Vector2(18f, 0f);
            versusOpponentMetaText.rectTransform.offsetMax = new Vector2(-98f, 0f);

            versusCenterBadgeRoot = SpikeMetaVisualFactory.CreateAnchoredRect(
                "VersusCenterEmblem",
                versusSafeOverlayRoot,
                new Vector2(0.5f, 0.54f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(220f, 220f));

            versusCenterShockRing = SpikeMetaVisualFactory.CreateImage(
                "ImpactShockRing",
                versusCenterBadgeRoot,
                SpikeMetaVisualFactory.GetRadialRingSprite(),
                new Color(1f, 0.86f, 0.45f, 0f),
                raycastTarget: false);
            SpikeMetaVisualFactory.StretchFull(versusCenterShockRing.rectTransform);

            Image vsDisc = SpikeMetaVisualFactory.CreateImage(
                "VsMedallionDisc",
                versusCenterBadgeRoot,
                SpikeMetaVisualFactory.GetCircleFillSprite(),
                new Color(0.05f, 0.06f, 0.08f, 0.94f),
                raycastTarget: false);
            SpikeMetaVisualFactory.StretchFull(vsDisc.rectTransform, 18f);

            Image vsRim = SpikeMetaVisualFactory.CreateImage(
                "VsMedallionRim",
                versusCenterBadgeRoot,
                SpikeMetaVisualFactory.GetRadialRingSprite(),
                SpikeMetaVisualFactory.GoldBright,
                raycastTarget: false);
            SpikeMetaVisualFactory.StretchFull(vsRim.rectTransform, 14f);

            versusCenterVsText = SpikeMetaVisualFactory.CreateText(
                "VsTitleText",
                versusCenterBadgeRoot,
                "VS",
                76,
                FontStyle.BoldAndItalic,
                SpikeMetaVisualFactory.GoldBright,
                TextAnchor.MiddleCenter,
                exactSize: true);
            SpikeMetaVisualFactory.StretchFull(versusCenterVsText.rectTransform);

            versusImpactFlashImage = SpikeMetaVisualFactory.CreateImage(
                "VersusImpactFlash",
                versusViewRoot,
                SpikeMetaVisualFactory.GetWhiteSprite(),
                new Color(1f, 0.97f, 0.90f, 0f),
                raycastTarget: false);
            SpikeMetaVisualFactory.StretchFull(versusImpactFlashImage.rectTransform);
        }

        private void BuildLoadingOverlayHierarchy()
        {
            loadingViewRoot = SpikeMetaVisualFactory.CreateStretchRect("SharedLoadingOverlayView", fullBleedRoot);
            loadingCanvasGroup = loadingViewRoot.gameObject.AddComponent<CanvasGroup>();

            Image opaqueBlack = SpikeMetaVisualFactory.CreateImage(
                "LoadingObsidianBg",
                loadingViewRoot,
                SpikeMetaVisualFactory.GetWhiteSprite(),
                new Color32(0, 0, 0, 255),
                raycastTarget: false);
            SpikeMetaVisualFactory.StretchFull(opaqueBlack.rectTransform);

            RectTransform loadingSafe = SpikeMetaVisualFactory.CreateStretchRect("LoadingSafeRoot", loadingViewRoot);
            MetaSafeAreaFitter loadFitter = loadingSafe.gameObject.AddComponent<MetaSafeAreaFitter>();
            loadFitter.Configure(includeReferencePadding: true);

            Image card = SpikeMetaVisualFactory.CreateFramedPanel(
                "LoadingConsoleCard",
                loadingSafe,
                SpikeMetaVisualFactory.PanelModal96,
                SpikeMetaVisualFactory.HairlineGoldSubtle,
                out Image cardBorder,
                raycastTarget: false);
            RectTransform cardRt = card.rectTransform;
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.anchoredPosition = Vector2.zero;
            cardRt.sizeDelta = new Vector2(780f, 238f);
            SpikeMetaVisualFactory.ApplyHollowCardBorder(cardBorder, SpikeMetaVisualFactory.HairlineGoldSubtle);

            loadingSubtitleText = SpikeMetaVisualFactory.CreateText(
                "ModeSubtitleText",
                cardRt,
                "MATCH ENTRY",
                20,
                FontStyle.Bold,
                SpikeMetaVisualFactory.Gold,
                TextAnchor.MiddleCenter,
                exactSize: true);
            loadingSubtitleText.rectTransform.anchorMin = new Vector2(0f, 1f);
            loadingSubtitleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            loadingSubtitleText.rectTransform.offsetMin = new Vector2(28f, -54f);
            loadingSubtitleText.rectTransform.offsetMax = new Vector2(-28f, -20f);

            loadingMatchupTitleText = SpikeMetaVisualFactory.CreateText(
                "MatchupTitleText",
                cardRt,
                "PLAYER VS OPPONENT",
                28,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TextPrimary,
                TextAnchor.MiddleCenter,
                exactSize: true);
            loadingMatchupTitleText.horizontalOverflow = HorizontalWrapMode.Wrap;
            loadingMatchupTitleText.verticalOverflow = VerticalWrapMode.Truncate;
            loadingMatchupTitleText.resizeTextForBestFit = true;
            loadingMatchupTitleText.resizeTextMinSize = 18;
            loadingMatchupTitleText.resizeTextMaxSize = 28;
            loadingMatchupTitleText.rectTransform.anchorMin = new Vector2(0f, 1f);
            loadingMatchupTitleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            loadingMatchupTitleText.rectTransform.offsetMin = new Vector2(28f, -104f);
            loadingMatchupTitleText.rectTransform.offsetMax = new Vector2(-28f, -56f);

            loadingStatusLabelText = SpikeMetaVisualFactory.CreateText(
                "LoadingLabelText",
                cardRt,
                "LOADING MATCH...",
                22,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TextSecondary,
                TextAnchor.MiddleLeft,
                exactSize: true);
            loadingStatusLabelText.rectTransform.anchorMin = new Vector2(0f, 0f);
            loadingStatusLabelText.rectTransform.anchorMax = new Vector2(0.75f, 0f);
            loadingStatusLabelText.rectTransform.offsetMin = new Vector2(36f, 64f);
            loadingStatusLabelText.rectTransform.offsetMax = new Vector2(0f, 98f);

            loadingPercentText = SpikeMetaVisualFactory.CreateText(
                "LoadingPercentText",
                cardRt,
                "0%",
                22,
                FontStyle.Bold,
                SpikeMetaVisualFactory.GoldBright,
                TextAnchor.MiddleRight,
                exactSize: true);
            loadingPercentText.rectTransform.anchorMin = new Vector2(0.75f, 0f);
            loadingPercentText.rectTransform.anchorMax = new Vector2(1f, 0f);
            loadingPercentText.rectTransform.offsetMin = new Vector2(0f, 64f);
            loadingPercentText.rectTransform.offsetMax = new Vector2(-36f, 98f);

            Image track = SpikeMetaVisualFactory.CreateFramedPanel(
                "LoadingProgressBarTrack",
                cardRt,
                new Color(0.03f, 0.035f, 0.045f, 0.96f),
                SpikeMetaVisualFactory.HairlineStrong,
                out Image trackBorder,
                raycastTarget: false);
            loadingBarTrackRect = track.rectTransform;
            loadingBarTrackRect.anchorMin = new Vector2(0f, 0f);
            loadingBarTrackRect.anchorMax = new Vector2(1f, 0f);
            loadingBarTrackRect.offsetMin = new Vector2(36f, 30f);
            loadingBarTrackRect.offsetMax = new Vector2(-36f, 54f);
            SpikeMetaVisualFactory.ApplyHollowCardBorder(trackBorder, SpikeMetaVisualFactory.HairlineStrong);

            loadingBarFillImage = SpikeMetaVisualFactory.CreateImage(
                "LoadingProgressBarFill",
                loadingBarTrackRect,
                SpikeMetaVisualFactory.GetWhiteSprite(),
                SpikeMetaVisualFactory.Gold,
                raycastTarget: false);
            loadingBarFillImage.rectTransform.anchorMin = Vector2.zero;
            loadingBarFillImage.rectTransform.anchorMax = new Vector2(0f, 1f);
            loadingBarFillImage.rectTransform.offsetMin = new Vector2(2f, 2f);
            loadingBarFillImage.rectTransform.offsetMax = new Vector2(-2f, -2f);
        }

        private void BuildPvESkipButton()
        {
            pveSkipButton = SpikeMetaVisualFactory.CreateFiniTactileButton(
                "Btn_PreMatchSkip",
                safeContentRoot,
                SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite(),
                Color.white,
                "SKIP ››",
                SpikeMetaVisualFactory.GoldBright,
                22,
                1.55f,
                out pveSkipBg,
                out pveSkipLabelText);
            RectTransform skipRt = pveSkipBg.rectTransform;
            skipRt.anchorMin = new Vector2(1f, 1f);
            skipRt.anchorMax = new Vector2(1f, 1f);
            skipRt.pivot = new Vector2(1f, 1f);
            skipRt.anchoredPosition = new Vector2(-12f, -12f);
            skipRt.sizeDelta = new Vector2(184f, 54f);
            skipRt.SetAsLastSibling();

            NightTicketButtonFX.Attach(pveSkipButton, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);
            pveSkipButton.onClick.RemoveAllListeners();
            pveSkipButton.onClick.AddListener(OnClickPvESkip);
        }

        private static SerializedRarityBadge BuildCompactRarityBadge(Transform parent, string name, Vector2 size)
        {
            Image bg = SpikeMetaVisualFactory.CreateImage(
                name,
                parent,
                SpikeMetaVisualFactory.GetFiniMineralBadgeSprite(),
                Color.white,
                raycastTarget: false);
            bg.type = Image.Type.Sliced;
            bg.rectTransform.sizeDelta = size;

            Image border = SpikeMetaVisualFactory.CreateImage(
                "Border",
                bg.transform,
                SpikeMetaVisualFactory.GetHairlineBorderSprite(),
                new Color(1f, 1f, 1f, 0f),
                raycastTarget: false);
            border.type = Image.Type.Sliced;
            SpikeMetaVisualFactory.StretchFull(border.rectTransform);

            Text lbl = SpikeMetaVisualFactory.CreateText(
                "Label",
                bg.transform,
                "C",
                26,
                FontStyle.Bold,
                new Color32(20, 18, 14, 255),
                TextAnchor.MiddleCenter,
                exactSize: true);
            SpikeMetaVisualFactory.StretchFull(lbl.rectTransform, 4f);

            return new SerializedRarityBadge
            {
                background = bg,
                border = border,
                label = lbl
            };
        }

        private static float ColorDistanceRgb(Color a, Color b)
        {
            float dr = a.r - b.r;
            float dg = a.g - b.g;
            float db = a.b - b.b;
            return Mathf.Sqrt(dr * dr + dg * dg + db * db);
        }

        private static float EaseOutCubic(float t)
        {
            float inv = 1f - t;
            return 1f - inv * inv * inv;
        }

        private static float EaseOutQuart(float t)
        {
            float inv = 1f - t;
            return 1f - inv * inv * inv * inv;
        }

        private static float EaseOutExpo(float t)
        {
            return t >= 1f ? 1f : 1f - Mathf.Pow(2f, -10f * t);
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float tm1 = t - 1f;
            return 1f + c3 * tm1 * tm1 * tm1 + c1 * tm1 * tm1;
        }
    }
}

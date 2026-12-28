using System;
using System.Reflection;
using Assets.Table;
using Simulation;
using Spike.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Spike.UI.Meta
{
    /// <summary>
    /// Serialized Night Ticket uGUI HUD, Pause Menu, and Match Result Presenter inside New Scene.unity.
    /// Uses standard UnityEngine.UI.Button & Slider ONLY (zero UIButtonInputTest) so P02 touch-disc
    /// discovery on the separate gameplay Canvas remains 100% intact.
    /// Suppresses SpikeSimulationManager's legacy blurry IMGUI scoreboard/utility/pause overlays while active.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SpikeGameplayHudPresenter : MonoBehaviour, IMetaEscapeHandler
    {
        private const float SliderUnmuteThreshold = 0.005f;
        private const string LoadingCourtCaption = "LOADING COURT...";
        private const string DefaultPauseRestartLabel = "↻  RESTART";
        private const string LockedPvpRestartLabel = "RESTART LOCKED (PvP)";
        private const string PvpForfeitDialogTitle = "FORFEIT MATCH?";
        public const string PvpForfeitWarningMessage = "Forfeit Match? Leaving now forfeits your staked Diamonds.";
        private const string PvpForfeitConfirmLabel = "FORFEIT & LEAVE";
        private const string PvpForfeitStayLabel = "STAY";
        public const string PauseInteractiveTutorialButtonName = "Btn_PauseInteractiveTutorial";
        public const string PauseInteractiveTutorialLabel = "TẬP TUTORIAL TƯƠNG TÁC (3 MÀN)";
        private static readonly Vector2 PvpForfeitCardSize = new Vector2(684f, 340f);
        private static readonly Color ReadableRivalCrimson = new Color32(240, 106, 91, 255); // #F06A5B (>= 5.3:1 on dark HUD)
        private static readonly Color PauseModalDimColor = new Color(0.02f, 0.03f, 0.05f, 0.88f);

        private const int StaminaHighThreshold = 50;
        private const int StaminaMidThreshold = 25;
        private const float StaminaWingWidth = 336f;
        private const float StaminaWingHeight = 64f;
        private const float StaminaBarTrackHeight = 18f;
        private const float StaminaWingSideGap = 14f;
        private const float StaminaWingVerticalOffset = -2f;
        private const float StaminaDamageDropSpeed = 34f;
        private const float StaminaRecoverLerpSpeed = 12f;
        private const float StaminaChipHoldDuration = 0.22f;
        private const float StaminaChipDrainSpeed = 1.45f;
        private const float StaminaHitFlashDuration = 0.085f;
        private const float StaminaRecoilDuration = 0.16f;
        private const int StaminaRecoilMinDeltaPct = 5;
        private const float StaminaFillEpsilon = 0.0005f;
        private const float GuardBreakPulseDuration = 0.65f;
        private const float GuardBreakPulseMaxScaleY = 1.32f;
        private static readonly Color StaminaEmeraldColor = new Color32(46, 229, 157, 255);    // #2EE59D (>= 50%)
        private static readonly Color StaminaAmberColor = new Color32(255, 200, 61, 255);      // #FFC83D (25%..49%)
        private static readonly Color StaminaCrimsonColor = new Color32(255, 71, 87, 255);     // #FF4757 (< 25% / 0%)
        private static readonly Color StaminaDamageChipColor = new Color32(255, 94, 58, 245);  // #FF5E3A (Delayed damage trail)
        private static readonly Color StaminaHitFlashBaseColor = new Color(1f, 0.96f, 0.88f, 0.92f);
        private static readonly Color StaminaTrackNormalColor = new Color(0.035f, 0.043f, 0.063f, 0.94f);
        private static readonly Color StaminaTrackGuardBreakColor = new Color(0.62f, 0.10f, 0.15f, 0.96f);
        private static readonly Color StaminaOutlineNormalColor = new Color(1f, 1f, 1f, 0.28f);
        private static readonly Color StaminaOutlineHitFlashColor = new Color(1f, 0.92f, 0.72f, 0.92f);
        private static readonly Color StaminaOutlineGuardBreakColor = new Color(1f, 0.36f, 0.42f, 0.98f);
        private static readonly Color StaminaSheenColor = new Color(1f, 1f, 1f, 0.22f);
        private static readonly Color StaminaTickDividerColor = new Color(0.035f, 0.043f, 0.063f, 0.62f);
        private static readonly Color StaminaTagMutedColor = new Color32(246, 248, 252, 255);
        private static readonly Color StaminaWingPlaqueBgColor = new Color(0.038f, 0.052f, 0.082f, 0.84f);
        private static readonly Color StaminaWingPlaqueRimColor = new Color(1f, 1f, 1f, 0.20f);
        private static readonly string[] CachedPercentLabels = BuildCachedPercentLabels();
        private static Sprite cachedWhitePixelSprite;

        private static string[] BuildCachedPercentLabels()
        {
            var arr = new string[101];
            for (int i = 0; i <= 100; i++)
            {
                arr[i] = i.ToString() + "%";
            }
            return arr;
        }

        public static SpikeGameplayHudPresenter Instance { get; private set; }
        public static bool HasActiveHudInScene => Instance != null && Instance.isActiveAndEnabled;
        public static bool IsActivePvpMatch =>
            SpikeMetaSession.IsMetaMatchActive && SpikeMetaSession.Mode == MetaMatchMode.PvP;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            Instance = null;
        }

        [Header("Top Scoreboard Broadcast Strip")]
        [SerializeField] private RectTransform scoreboardRoot;
        [SerializeField] private Text leftTeamLabel;
        [SerializeField] private Text rightTeamLabel;
        [SerializeField] private GameObject leftServeBadge;
        [SerializeField] private GameObject rightServeBadge;
        [SerializeField] private Text leftScoreText;
        [SerializeField] private Text rightScoreText;
        [SerializeField] private Text rallyStatusText;
        [SerializeField] private GameObject pointBannerRoot;
        [SerializeField] private Text pointBannerText;
        [SerializeField] private Button exhibitionReplayBtn;

        [Header("Top-Right Utility Bar")]
        [SerializeField] private RectTransform utilityBarRoot;
        [SerializeField] private Button guideBtn;
        [SerializeField] private Button bgmQuickBtn;
        [SerializeField] private Text bgmQuickLabel;
        [SerializeField] private Button sfxQuickBtn;
        [SerializeField] private Text sfxQuickLabel;
        [SerializeField] private Button pauseBtn;
        [SerializeField] private Text pauseBtnLabel;

        [Header("Pause Menu Modal (Inactive by Default)")]
        [SerializeField] private RectTransform pauseModalRoot;
        [SerializeField] private MetaModalEntranceAnimator pauseModalAnimator;
        [SerializeField] private Slider pauseBgmSlider;
        [SerializeField] private Image pauseBgmFill;
        [SerializeField] private Text pauseBgmPctText;
        [SerializeField] private Button pauseBgmMuteBtn;
        [SerializeField] private Text pauseBgmMuteLabel;
        [SerializeField] private Slider pauseSfxSlider;
        [SerializeField] private Image pauseSfxFill;
        [SerializeField] private Text pauseSfxPctText;
        [SerializeField] private Button pauseSfxMuteBtn;
        [SerializeField] private Text pauseSfxMuteLabel;
        [SerializeField] private Button pauseResumeBtn;
        [SerializeField] private Button pauseGuideBtn;
        [SerializeField] private Button pauseCustomHudBtn;
        [SerializeField] private Button pauseRestartBtn;
        [SerializeField] private Button pauseMainMenuBtn;

        [Header("PvE Victory Panel (Inactive by Default)")]
        [SerializeField] private RectTransform pveVictoryRoot;
        [SerializeField] private MetaModalEntranceAnimator pveVictoryAnimator;
        [SerializeField] private Text pveVictoryStageText;
        [SerializeField] private Text pveVictoryScoreText;
        [SerializeField] private SerializedStarRow pveVictoryStars;
        [SerializeField] private Text pveReward1ValueText;
        [SerializeField] private Text pveReward2ValueText;
        [SerializeField] private Text pveReward3ValueText;
        [SerializeField] private Text pveVictoryAccountText;
        [SerializeField] private Image pveVictoryAccountFill;
        [SerializeField] private Button pveVictoryMenuBtn;
        [SerializeField] private Button pveVictoryRetryBtn;
        [SerializeField] private Button pveVictoryNextBtn;
        [SerializeField] private Text pveVictoryNextLabel;

        [Header("PvE Defeat Panel (Inactive by Default)")]
        [SerializeField] private RectTransform pveDefeatRoot;
        [SerializeField] private MetaModalEntranceAnimator pveDefeatAnimator;
        [SerializeField] private Text pveDefeatStageText;
        [SerializeField] private Text pveDefeatScoreText;
        [SerializeField] private SerializedStarRow pveDefeatStars;
        [SerializeField] private Button pveDefeatMenuBtn;
        [SerializeField] private Button pveDefeatUpgradeBtn;
        [SerializeField] private Button pveDefeatRetryBtn;

        [Header("PvP Settlement Panel (Inactive by Default)")]
        [SerializeField] private RectTransform pvpSettlementRoot;
        [SerializeField] private MetaModalEntranceAnimator pvpSettlementAnimator;
        [SerializeField] private Image pvpTopStripe;
        [SerializeField] private Text pvpTitleText;
        [SerializeField] private Text pvpScoreText;
        [SerializeField] private Text pvpStakeValueText;
        [SerializeField] private Text pvpPotValueText;
        [SerializeField] private Text pvpNetLabelText;
        [SerializeField] private Text pvpNetValueText;
        [SerializeField] private Text pvpBalanceValueText;
        [SerializeField] private Button pvpMenuBtn;
        [SerializeField] private Button pvpLobbyBtn;
        [SerializeField] private Button pvpRematchBtn;
        [SerializeField] private Text pvpRematchLabel;

        private SimulationDataTable boundTable;
        private SpikeSimulationManager activeSimManager;
        private int lastLeftScore = int.MinValue;
        private int lastRightScore = int.MinValue;
        private int lastServingTeam = int.MinValue;
        private uint lastTouchCount = uint.MaxValue;
        private int lastBallStateFrame = int.MinValue;
        private bool lastFinished;
        private int lastScorerTeam = -1;
        private bool wasPausedLastFrame;
        private CanvasGroup cachedTutorialOverlayCg;
        private bool tutorialOverlayLookupDone;
        private bool lastBgmMuted;
        private bool lastSfxMuted;
        private bool isSyncingPauseSliders;
        private string activeCompletedStageId;
        private bool teamHeadersInitialized;
        private bool lastMetaMatchActive;
        private bool lastTutorialHeaderActive;
        private bool lastTutorialStatusActive;
        private string lastRawPlayerName;
        private string lastRawOpponentName;
        private int lastLeftControllerMode = -1;
        private int lastRightControllerMode = -1;
        private int lastPointBannerScorer = int.MinValue;
        private bool lastPointBannerMetaActive;
        private string lastPointBannerRawName;
        private bool pauseRestartVisualsCached;
        private Image cachedPauseRestartBg;
        private Text cachedPauseRestartLabel;
        private Color defaultPauseRestartBgColor = Color.white;
        private Color defaultPauseRestartLabelColor = Color.white;
        private RectTransform pvpForfeitConfirmRoot;
        private MetaModalEntranceAnimator pvpForfeitConfirmAnimator;
        private Text pvpForfeitBodyText;
        private Button pvpForfeitStayBtn;
        private Button pvpForfeitConfirmBtn;
        private RectTransform pauseSpikeAssistRowRoot;
        private Button pauseSpikeAssistToggleBtn;
        private Image pauseSpikeAssistRowBg;
        private Image pauseSpikeAssistBoxBorder;
        private Image pauseSpikeAssistBoxFill;
        private Text pauseSpikeAssistTickText;
        private Text pauseSpikeAssistStateText;
        private Text pauseSpikeAssistTitleLabel;
        private RectTransform pauseLanguageRowRoot;
        private Button pauseLanguageToggleBtn;
        private Image pauseLanguageToggleBtnBg;
        private Text pauseLanguageLabelText;
        private Text pauseLanguageValueText;
        private SpikeSettingsService subscribedSettings;
        private RectTransform pauseInteractiveTutorialBtnRoot;
        private Button pauseInteractiveTutorialBtn;
        private Image pauseInteractiveTutorialBtnBg;
        private Text pauseInteractiveTutorialBtnLabel;
        private bool victoryPolishCached;
        private readonly RectTransform[] cachedVictoryStarRects = new RectTransform[3];
        private RectTransform cachedVictoryTitleBannerRect;

        private struct StaminaWingState
        {
            public RectTransform wingRoot;
            public Vector2 baseAnchoredPos;
            public RectTransform barRoot;
            public Image trackImage;
            public Outline trackOutline;
            public RectTransform trailFillRect;
            public Image trailFillImage;
            public RectTransform hitFlashRect;
            public Image hitFlashImage;
            public RectTransform fillRect;
            public Image fillImage;
            public Text tagText;
            public Text pctText;
            public int lastPct;
            public int lastTier;
            public float targetFill;
            public float displayedFill;
            public float appliedFill;
            public float trailFill;
            public float appliedTrailFill;
            public float chipHoldTimer;
            public float flashPeakFill;
            public float appliedFlashFill;
            public float hitFlashTimer;
            public float recoilTimer;
            public float recoilAmplitude;
            public float guardBreakPulseTimer;
            public bool pulseVisualDirty;
            public bool recoilDirty;
            public bool tagShowsGuardBreak;
        }

        private bool staminaBarsInitialized;
        private bool staminaSnapshotSeeded;
        private StaminaWingState playerStaminaWing;
        private StaminaWingState opponentStaminaWing;
        private Image v3PlayerPortraitImg;
        private Text v3PlayerJerseyTagTxt;
        private Image v3OpponentPortraitImg;
        private Text v3OpponentJerseyTagTxt;

        public RectTransform PlayerStaminaBarRoot => playerStaminaWing.barRoot;
        public RectTransform OpponentStaminaBarRoot => opponentStaminaWing.barRoot;
        public int LastPlayerStaminaPercent => playerStaminaWing.lastPct;
        public int LastOpponentStaminaPercent => opponentStaminaWing.lastPct;
        public float DisplayedPlayerStaminaFill => playerStaminaWing.displayedFill;
        public float DisplayedOpponentStaminaFill => opponentStaminaWing.displayedFill;
        public float DisplayedPlayerDamageTrailFill => playerStaminaWing.trailFill;
        public float DisplayedOpponentDamageTrailFill => opponentStaminaWing.trailFill;

        public Button GuideBtn => guideBtn;
        public Button BgmQuickBtn => bgmQuickBtn;
        public Button SfxQuickBtn => sfxQuickBtn;
        public Button PauseBtn => pauseBtn;
        public Button ExhibitionReplayBtn => exhibitionReplayBtn;
        public Slider PauseBgmSlider => pauseBgmSlider;
        public Button PauseBgmMuteBtn => pauseBgmMuteBtn;
        public Slider PauseSfxSlider => pauseSfxSlider;
        public Button PauseSfxMuteBtn => pauseSfxMuteBtn;
        public Button PauseResumeBtn => pauseResumeBtn;
        public Button PauseGuideBtn => pauseGuideBtn;
        public Button PauseLanguageToggleBtn => pauseLanguageToggleBtn;
        public Button PauseInteractiveTutorialBtn => pauseInteractiveTutorialBtn;
        public Button PauseCustomHudBtn => pauseCustomHudBtn;
        public Button PauseRestartBtn => pauseRestartBtn;
        public Button PauseMainMenuBtn => pauseMainMenuBtn;
        public Button PveVictoryMenuBtn => pveVictoryMenuBtn;
        public Button PveVictoryRetryBtn => pveVictoryRetryBtn;
        public Button PveVictoryNextBtn => pveVictoryNextBtn;
        public Button PveDefeatMenuBtn => pveDefeatMenuBtn;
        public Button PveDefeatUpgradeBtn => pveDefeatUpgradeBtn;
        public Button PveDefeatRetryBtn => pveDefeatRetryBtn;
        public Button PvpMenuBtn => pvpMenuBtn;
        public Button PvpLobbyBtn => pvpLobbyBtn;
        public Button PvpRematchBtn => pvpRematchBtn;
        public Button PvpForfeitStayBtn => pvpForfeitStayBtn;
        public Button PvpForfeitConfirmBtn => pvpForfeitConfirmBtn;
        public bool IsPvpForfeitConfirmOpen =>
            MetaModalEntranceAnimator.IsModalLogicallyOpen(pvpForfeitConfirmRoot, pvpForfeitConfirmAnimator);

        public void AssignScoreboardAndUtilityRefs(
            RectTransform sbRoot, Text lTeam, Text rTeam, GameObject lServe, GameObject rServe,
            Text lScore, Text rScore, Text statusTxt, GameObject ptBannerRoot, Text ptBannerTxt, Button replayBtn,
            RectTransform utilRoot, Button gdBtn, Button bgmBtn, Text bgmLbl, Button sfxBtn, Text sfxLbl, Button psBtn, Text psLbl)
        {
            scoreboardRoot = sbRoot;
            leftTeamLabel = lTeam;
            rightTeamLabel = rTeam;
            leftServeBadge = lServe;
            rightServeBadge = rServe;
            leftScoreText = lScore;
            rightScoreText = rScore;
            rallyStatusText = statusTxt;
            pointBannerRoot = ptBannerRoot;
            pointBannerText = ptBannerTxt;
            exhibitionReplayBtn = replayBtn;
            utilityBarRoot = utilRoot;
            guideBtn = gdBtn;
            bgmQuickBtn = bgmBtn;
            bgmQuickLabel = bgmLbl;
            sfxQuickBtn = sfxBtn;
            sfxQuickLabel = sfxLbl;
            pauseBtn = psBtn;
            pauseBtnLabel = psLbl;
            staminaBarsInitialized = false;
            EnsureStaminaBarsInitialized();
        }

        public void AssignPauseModalRefs(
            RectTransform root, MetaModalEntranceAnimator anim,
            Slider bgmSld, Image bgmFl, Text bgmPct, Button bgmMtBtn, Text bgmMtLbl,
            Slider sfxSld, Image sfxFl, Text sfxPct, Button sfxMtBtn, Text sfxMtLbl,
            Button resBtn, Button gdBtn, Button custBtn, Button rstBtn, Button menuBtn)
        {
            pauseModalRoot = root;
            pauseModalAnimator = anim;
            pauseBgmSlider = bgmSld;
            pauseBgmFill = bgmFl;
            pauseBgmPctText = bgmPct;
            pauseBgmMuteBtn = bgmMtBtn;
            pauseBgmMuteLabel = bgmMtLbl;
            pauseSfxSlider = sfxSld;
            pauseSfxFill = sfxFl;
            pauseSfxPctText = sfxPct;
            pauseSfxMuteBtn = sfxMtBtn;
            pauseSfxMuteLabel = sfxMtLbl;
            pauseResumeBtn = resBtn;
            pauseGuideBtn = gdBtn;
            pauseCustomHudBtn = custBtn;
            pauseRestartBtn = rstBtn;
            pauseMainMenuBtn = menuBtn;
            pauseRestartVisualsCached = false;
            cachedPauseRestartBg = null;
            cachedPauseRestartLabel = null;
        }

        public void AssignMatchResultRefs(
            RectTransform winRoot, MetaModalEntranceAnimator winAnim, Text winStage, Text winScore, SerializedStarRow winStars,
            Text rwd1, Text rwd2, Text rwd3, Text winAccTxt, Image winAccFill, Button winMenu, Button winRetry, Button winNext, Text winNextLbl,
            RectTransform loseRoot, MetaModalEntranceAnimator loseAnim, Text loseStage, Text loseScore, SerializedStarRow loseStars,
            Button loseMenu, Button loseUpg, Button loseRetry,
            RectTransform pvpRoot, MetaModalEntranceAnimator pvpAnim, Image pvpStripe, Text pvpTitle, Text pvpScore,
            Text pvpStake, Text pvpPot, Text pvpNetLbl, Text pvpNetVal, Text pvpBal, Button pvpMenu, Button pvpLobby, Button pvpRematch, Text pvpRematchLbl)
        {
            pveVictoryRoot = winRoot;
            pveVictoryAnimator = winAnim;
            pveVictoryStageText = winStage;
            pveVictoryScoreText = winScore;
            pveVictoryStars = winStars;
            pveReward1ValueText = rwd1;
            pveReward2ValueText = rwd2;
            pveReward3ValueText = rwd3;
            pveVictoryAccountText = winAccTxt;
            pveVictoryAccountFill = winAccFill;
            pveVictoryMenuBtn = winMenu;
            pveVictoryRetryBtn = winRetry;
            pveVictoryNextBtn = winNext;
            pveVictoryNextLabel = winNextLbl;
            victoryPolishCached = false;

            pveDefeatRoot = loseRoot;
            pveDefeatAnimator = loseAnim;
            pveDefeatStageText = loseStage;
            pveDefeatScoreText = loseScore;
            pveDefeatStars = loseStars;
            pveDefeatMenuBtn = loseMenu;
            pveDefeatUpgradeBtn = loseUpg;
            pveDefeatRetryBtn = loseRetry;

            pvpSettlementRoot = pvpRoot;
            pvpSettlementAnimator = pvpAnim;
            pvpTopStripe = pvpStripe;
            pvpTitleText = pvpTitle;
            pvpScoreText = pvpScore;
            pvpStakeValueText = pvpStake;
            pvpPotValueText = pvpPot;
            pvpNetLabelText = pvpNetLbl;
            pvpNetValueText = pvpNetVal;
            pvpBalanceValueText = pvpBal;
            pvpMenuBtn = pvpMenu;
            pvpLobbyBtn = pvpLobby;
            pvpRematchBtn = pvpRematch;
            pvpRematchLabel = pvpRematchLbl;
        }

        private void Awake()
        {
            Instance = this;
            SpikeSceneSlideTransition.EnsureHookRegistered();
            HideAllMatchResultPanels();
            if (pauseModalRoot != null)
            {
                // Ensure Pause Modal renders cleanly above TutorialOverlayCanvas & touch controls
                Canvas pauseCanvas = pauseModalRoot.GetComponent<Canvas>();
                if (pauseCanvas == null) pauseCanvas = pauseModalRoot.gameObject.AddComponent<Canvas>();
                pauseCanvas.overrideSorting = true;
                pauseCanvas.sortingOrder = 1500;
                if (pauseModalRoot.GetComponent<GraphicRaycaster>() == null)
                {
                    pauseModalRoot.gameObject.AddComponent<GraphicRaycaster>();
                }
                pauseModalRoot.gameObject.SetActive(false);
            }
            EnsureStaminaBarsInitialized();
        }

        private void OnEnable()
        {
            Instance = this;
            SpikeSceneRouter.RegisterEscapeHandler(this);
            subscribedSettings = SpikeSettingsService.Instance;
            if (subscribedSettings != null)
            {
                subscribedSettings.OnLanguageChanged -= HandleLanguageChanged;
                subscribedSettings.OnLanguageChanged += HandleLanguageChanged;
            }
            Presentation.V3.V3NativeSideControllerCompat.SubscribeSideControllersChanged(HandleSideControllersChanged);
            teamHeadersInitialized = false;
            lastPointBannerScorer = int.MinValue;
            staminaSnapshotSeeded = false;
            EnsureStaminaBarsInitialized();
            TryBindSimulationTable();
            RefreshTeamHeaders();
            SyncUtilityAndPauseVisuals(force: true);
            RefreshLocalizedPauseAndResultButtons();
        }

        private void OnDisable()
        {
            SpikeSceneRouter.UnregisterEscapeHandler(this);
            Presentation.V3.V3NativeSideControllerCompat.UnsubscribeSideControllersChanged(HandleSideControllersChanged);
            if (subscribedSettings != null)
            {
                subscribedSettings.OnLanguageChanged -= HandleLanguageChanged;
                subscribedSettings = null;
            }
            UnbindSimulationTable();
        }

        private void HandleLanguageChanged(string _)
        {
            teamHeadersInitialized = false;
            lastTouchCount = uint.MaxValue;
            lastPointBannerScorer = int.MinValue;
            RefreshTeamHeaders();
            RefreshStaminaWingLocalization();
            if (boundTable != null && boundTable.IsInitialized)
            {
                HandleSnapshotCommitted(boundTable.CurrentTick);
            }
            SyncPauseMixerControls(ResolveManager());
            SyncPauseSpikeAssistVisual();
            SyncPauseLanguageVisual();
            SyncPauseActionButtons();
            RefreshLocalizedPauseAndResultButtons();
            RefreshActiveMatchResultLocalization();
        }

        public bool TryHandleEscape()
        {
            if (IsPvpForfeitConfirmOpen)
            {
                OnClickCancelPvpForfeit();
                return true;
            }
            if (SpikeSharedModalsPresenter.Instance != null && SpikeSharedModalsPresenter.Instance.TryHandleEscapeClose())
            {
                return true;
            }
            if (MetaModalEntranceAnimator.IsModalLogicallyOpen(pauseModalRoot, pauseModalAnimator))
            {
                SpikeSimulationManager mgr = ResolveManager();
                if (mgr != null && mgr.IsPaused)
                {
                    mgr.SetPaused(false);
                }
                MetaModalEntranceAnimator.CloseModal(pauseModalRoot, pauseModalAnimator);
                wasPausedLastFrame = false;
                if (pauseBtnLabel != null) pauseBtnLabel.text = "II";
                return true;
            }
            return false;
        }

        private void OnDestroy()
        {
            UnbindSimulationTable();
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (boundTable == null)
            {
                TryBindSimulationTable();
            }

            SpikeSimulationManager mgr = ResolveManager();
            if (mgr == null) return;

            // Keep Pause Modal crisp & unobstructed above TutorialOverlayCanvas
            bool isPausedNow = mgr.IsPaused || (pauseModalRoot != null && pauseModalRoot.gameObject.activeInHierarchy);
            if (pauseModalRoot != null && pauseModalRoot.gameObject.activeSelf)
            {
                Canvas pc = pauseModalRoot.GetComponent<Canvas>();
                if (pc != null && (!pc.overrideSorting || pc.sortingOrder < 1500))
                {
                    pc.overrideSorting = true;
                    pc.sortingOrder = 1500;
                }
            }
            if (!tutorialOverlayLookupDone || cachedTutorialOverlayCg == null)
            {
                tutorialOverlayLookupDone = true;
                var tutObj = GameObject.Find("TutorialOverlayCanvas");
                if (tutObj != null)
                {
                    cachedTutorialOverlayCg = tutObj.GetComponent<CanvasGroup>();
                    if (cachedTutorialOverlayCg == null) cachedTutorialOverlayCg = tutObj.AddComponent<CanvasGroup>();
                }
            }
            if (cachedTutorialOverlayCg != null)
            {
                float wantAlpha = isPausedNow ? 0f : 1f;
                if (!Mathf.Approximately(cachedTutorialOverlayCg.alpha, wantAlpha))
                {
                    cachedTutorialOverlayCg.alpha = wantAlpha;
                    cachedTutorialOverlayCg.blocksRaycasts = !isPausedNow;
                }
            }

            if (Input.GetKeyDown(KeyCode.Escape) && wasPausedLastFrame)
            {
                if (IsPvpForfeitConfirmOpen)
                {
                    OnClickCancelPvpForfeit();
                    if (!mgr.IsPaused) mgr.SetPaused(true);
                }
                else if (SpikeSharedModalsPresenter.Instance != null && SpikeSharedModalsPresenter.Instance.TryHandleEscapeClose())
                {
                    if (!mgr.IsPaused) mgr.SetPaused(true);
                }
            }

            bool hideForCustomLayout = UIButtonInputTest.IsLayoutEditMode;
            if (scoreboardRoot != null && scoreboardRoot.gameObject.activeSelf == hideForCustomLayout)
            {
                scoreboardRoot.gameObject.SetActive(!hideForCustomLayout);
            }
            if (utilityBarRoot != null && utilityBarRoot.gameObject.activeSelf == hideForCustomLayout)
            {
                utilityBarRoot.gameObject.SetActive(!hideForCustomLayout);
            }
            if (utilityBarRoot != null && !hideForCustomLayout)
            {
                CanvasGroup utilCg = utilityBarRoot.GetComponent<CanvasGroup>();
                if (utilCg == null) utilCg = utilityBarRoot.gameObject.AddComponent<CanvasGroup>();
                bool ballHighInCorner = false;
                if (!isPausedNow && boundTable != null && boundTable.IsInitialized &&
                    boundTable.TryGetEntity(SimulationDataTable.ENTITY_BALL, out SimulationEntityRecord bRecHud) &&
                    Camera.main != null)
                {
                    Vector3 vp = Camera.main.WorldToViewportPoint(SimulationEntityReader.AnchorWorld(bRecHud));
                    ballHighInCorner = vp.z > 0f && vp.y > 0.78f && (vp.x < 0.26f || vp.x > 0.74f);
                }
                float targetUtilAlpha = ballHighInCorner ? 0.30f : 1.0f;
                utilCg.alpha = Mathf.Lerp(utilCg.alpha, targetUtilAlpha, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
            }

            bool shouldShowPause = mgr.IsPaused && !mgr.IsTutorialActive && !mgr.IsMetaResultActive && !hideForCustomLayout;
            if (shouldShowPause != wasPausedLastFrame)
            {
                wasPausedLastFrame = shouldShowPause;
                if (pauseModalRoot != null)
                {
                    if (!shouldShowPause)
                    {
                        HidePvpForfeitConfirmInline();
                    }
                    if (shouldShowPause)
                    {
                        pauseModalRoot.gameObject.SetActive(true);
                        EnsurePauseSpikeAssistCheckboxRow();
                        EnsurePauseLanguageRow();
                        HideLegacyPauseInteractiveTutorialButtonIfPresent();
                        SyncPauseMixerControls(mgr);
                        SyncPauseSpikeAssistVisual();
                        SyncPauseLanguageVisual();
                        SyncPauseActionButtons();
                        RefreshLocalizedPauseAndResultButtons();
                        pauseModalAnimator?.PlayEntrance();
                    }
                    else if (mgr.IsTutorialActive || mgr.IsMetaResultActive || hideForCustomLayout)
                    {
                        pauseModalAnimator?.CancelCloseAndSnap();
                        pauseModalRoot.gameObject.SetActive(false);
                    }
                    else
                    {
                        MetaModalEntranceAnimator.CloseModal(pauseModalRoot, pauseModalAnimator);
                    }
                }
                if (pauseBtnLabel != null)
                {
                    pauseBtnLabel.text = shouldShowPause ? "✕" : "II";
                }
            }

            bool bgmMuted = mgr.PublicIsBgmMuted;
            bool sfxMuted = mgr.PublicIsSfxMuted;
            if (bgmMuted != lastBgmMuted || sfxMuted != lastSfxMuted)
            {
                SyncUtilityAndPauseVisuals(force: true);
            }

            AdvanceStaminaBarsVisual(mgr.IsPaused ? 0f : Time.unscaledDeltaTime);
        }

        private SpikeSimulationManager ResolveManager()
        {
            if (activeSimManager == null)
            {
                activeSimManager = SpikeSimulationManager.Instance;
            }
            return activeSimManager;
        }

        private void TryBindSimulationTable()
        {
            SimulationDataTable candidate = SimulationDataTable.Instance;
            if (candidate == null) return;
            if (ReferenceEquals(boundTable, candidate)) return;

            UnbindSimulationTable();
            boundTable = candidate;
            boundTable.OnSnapshotCommitted += HandleSnapshotCommitted;
            RefreshTeamHeaders();
            if (boundTable.IsInitialized)
            {
                HandleSnapshotCommitted(boundTable.CurrentTick);
            }
        }

        private void UnbindSimulationTable()
        {
            if (boundTable != null)
            {
                boundTable.OnSnapshotCommitted -= HandleSnapshotCommitted;
                boundTable = null;
            }
        }

        private bool IsInteractiveTutorialMode(SpikeSimulationManager mgr = null)
        {
            SpikeSimulationManager resolved = mgr ?? ResolveManager();
            return (SpikeMetaSession.Mode == MetaMatchMode.PvE && SpikeMetaSession.IsActiveStageTutorial) ||
                   SpikeMetaSession.Mode == MetaMatchMode.Tutorial ||
                   (resolved != null && resolved.IsInteractiveTutorialActive);
        }

        private void HandleSideControllersChanged(int leftCtrl, int rightCtrl)
        {
            _ = leftCtrl;
            _ = rightCtrl;
            teamHeadersInitialized = false;
            lastPointBannerScorer = int.MinValue;
            RefreshTeamHeaders();
        }

        public void RefreshTeamHeaders()
        {
            SpikeSimulationManager mgr = ResolveManager();
            bool isTutorial = IsInteractiveTutorialMode(mgr);
            bool isMeta = SpikeMetaSession.IsMetaMatchActive;
            var pApp = Presentation.Character.AthleteAppearanceDatabase.ResolveForActiveMatch(false);
            var oApp = Presentation.Character.AthleteAppearanceDatabase.ResolveForActiveMatch(true);
            string rawPlayer = (isMeta && !string.IsNullOrWhiteSpace(SpikeMetaSession.PlayerName))
                ? SpikeMetaSession.PlayerName
                : (!string.IsNullOrWhiteSpace(pApp.displayName) ? pApp.displayName : "CAO MINH THÀNH");
            string rawOpponent = isTutorial
                ? "TUTORIAL"
                : ((isMeta && !string.IsNullOrWhiteSpace(SpikeMetaSession.OpponentName))
                    ? SpikeMetaSession.OpponentName
                    : (!string.IsNullOrWhiteSpace(oApp.displayName) && !string.Equals(oApp.displayName, "RIVAL", StringComparison.OrdinalIgnoreCase)
                        ? oApp.displayName
                        : "EMPEROR RYUJI"));
            int leftCtrl = Presentation.V3.V3NativeSideControllerCompat.LeftSideController;
            int rightCtrl = Presentation.V3.V3NativeSideControllerCompat.RightSideController;
            bool customSideMode = !isTutorial && Presentation.V3.V3NativeSideControllerCompat.IsCustomSideControllerMode;

            if (teamHeadersInitialized &&
                isMeta == lastMetaMatchActive &&
                isTutorial == lastTutorialHeaderActive &&
                leftCtrl == lastLeftControllerMode &&
                rightCtrl == lastRightControllerMode &&
                string.Equals(rawPlayer, lastRawPlayerName, StringComparison.Ordinal) &&
                string.Equals(rawOpponent, lastRawOpponentName, StringComparison.Ordinal))
            {
                return;
            }

            teamHeadersInitialized = true;
            lastMetaMatchActive = isMeta;
            lastTutorialHeaderActive = isTutorial;
            lastLeftControllerMode = leftCtrl;
            lastRightControllerMode = rightCtrl;
            lastRawPlayerName = rawPlayer;
            lastRawOpponentName = rawOpponent;

            string defaultYou = SpikeLocalization.Tr("BẠN", "YOU");
            string leftDisplay;
            string rightDisplay;
            if (customSideMode)
            {
                leftDisplay = DescribeControllerHeaderLabel(leftCtrl, defaultYou);
                rightDisplay = DescribeControllerHeaderLabel(rightCtrl, defaultYou);
            }
            else
            {
                leftDisplay = FormatScoreboardTeamName(SpikeLocalization.LocalizeAthleteDisplayName(rawPlayer), defaultYou);
                rightDisplay = isTutorial
                    ? SpikeLocalization.TutorialBadgeLabel
                    : FormatScoreboardTeamName(SpikeLocalization.LocalizeAthleteDisplayName(rawOpponent), SpikeLocalization.Tr("ĐỐI THỦ", "RIVAL"));
            }

            if (leftTeamLabel != null)
            {
                ApplyCleanScoreboardTeamTypography(leftTeamLabel, leftDisplay);
            }
            if (rightTeamLabel != null)
            {
                rightTeamLabel.color = ReadableRivalCrimson;
                ApplyCleanScoreboardTeamTypography(rightTeamLabel, rightDisplay);
            }
            RefreshV3BroadcastPortraits(pApp, oApp, isTutorial);
        }

        private static string DescribeControllerHeaderLabel(int mode, string youLabel)
        {
            switch (mode)
            {
                case Presentation.V3.V3NativeSideControllerCompat.ModePlayer: return youLabel;
                case Presentation.V3.V3NativeSideControllerCompat.ModeBotRule: return SpikeLocalization.Tr("MÁY LUẬT", "BOT RULE");
                case Presentation.V3.V3NativeSideControllerCompat.ModeBotTrain: return SpikeLocalization.Tr("MÁY AI", "BOT TRAIN");
                default: return SpikeLocalization.Tr("MÁY", "CPU");
            }
        }

        private static void ApplyCleanScoreboardTeamTypography(Text label, string cleanText)
        {
            if (label == null) return;
            label.supportRichText = false;
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 11;
            label.resizeTextMaxSize = 22;

            int len = cleanText != null ? cleanText.Length : 0;
            int targetSize = len <= 9 ? 22 : (len <= 13 ? 19 : (len <= 16 ? 16 : 14));
            if (label.fontSize != targetSize)
            {
                label.fontSize = targetSize;
            }
            if (!string.Equals(label.text, cleanText, StringComparison.Ordinal))
            {
                label.text = cleanText;
            }
        }

        private static string FormatScoreboardTeamName(string raw, string fallback)
        {
            if (string.IsNullOrWhiteSpace(raw)) return fallback;
            string trimmed = raw.Trim().ToUpperInvariant();

            // Strip trailing jersey tag (e.g. "RYUJI ACE #01" -> "RYUJI ACE") and any unsupported control/symbol characters
            int hashIdx = trimmed.IndexOf('#');
            if (hashIdx > 0)
            {
                trimmed = trimmed.Substring(0, hashIdx).TrimEnd();
            }

            var sb = new System.Text.StringBuilder(trimmed.Length);
            bool prevSpace = false;
            for (int i = 0; i < trimmed.Length; i++)
            {
                char ch = trimmed[i];
                if (char.IsLetterOrDigit(ch) || ch == '.' || ch == '-')
                {
                    sb.Append(ch);
                    prevSpace = false;
                }
                else if (char.IsWhiteSpace(ch) && !prevSpace && sb.Length > 0)
                {
                    sb.Append(' ');
                    prevSpace = true;
                }
            }

            string clean = sb.ToString().Trim();
            return string.IsNullOrEmpty(clean) ? fallback : clean;
        }

        private static string ShortName(string raw, string fallback)
        {
            return FormatScoreboardTeamName(raw, fallback);
        }

        private void HandleSnapshotCommitted(ulong tick)
        {
            if (boundTable == null || !boundTable.IsInitialized) return;
            RefreshTeamHeaders();

            var match = boundTable.MatchRecord;
            bool hasBall = boundTable.TryGetEntity(SimulationDataTable.ENTITY_BALL, out var ball) && ball.hasBallGameplayState;
            int ballState = hasBall ? ball.stateFrame : int.MinValue;

            if (match.leftScore != lastLeftScore)
            {
                bool scoredLeft = lastLeftScore >= 0 && match.leftScore > lastLeftScore;
                if (scoredLeft) lastScorerTeam = 0;
                lastLeftScore = match.leftScore;
                if (leftScoreText != null)
                {
                    string nextLeft = match.leftScore.ToString();
                    if (!string.Equals(leftScoreText.text, nextLeft, StringComparison.Ordinal))
                    {
                        leftScoreText.text = nextLeft;
                    }
                    if (scoredLeft)
                    {
                        NightTicketUiMotion.PlayPulseScale(
                            leftScoreText.rectTransform,
                            NightTicketUiMotion.ScorePunchPeakScale,
                            NightTicketUiMotion.ScorePunchDuration);
                    }
                }
            }

            if (match.rightScore != lastRightScore)
            {
                bool scoredRight = lastRightScore >= 0 && match.rightScore > lastRightScore;
                if (scoredRight) lastScorerTeam = 1;
                lastRightScore = match.rightScore;
                if (rightScoreText != null)
                {
                    string nextRight = match.rightScore.ToString();
                    if (!string.Equals(rightScoreText.text, nextRight, StringComparison.Ordinal))
                    {
                        rightScoreText.text = nextRight;
                    }
                    if (scoredRight)
                    {
                        NightTicketUiMotion.PlayPulseScale(
                            rightScoreText.rectTransform,
                            NightTicketUiMotion.ScorePunchPeakScale,
                            NightTicketUiMotion.ScorePunchDuration);
                    }
                }
            }

            if (match.servingTeam != lastServingTeam)
            {
                lastServingTeam = match.servingTeam;
                bool leftServing = match.servingTeam == 0;
                bool rightServing = match.servingTeam == 1;
                if (leftServeBadge != null && leftServeBadge.activeSelf != leftServing) leftServeBadge.SetActive(leftServing);
                if (rightServeBadge != null && rightServeBadge.activeSelf != rightServing) rightServeBadge.SetActive(rightServing);
            }

            bool isTutorial = IsInteractiveTutorialMode();
            bool statusChanged = match.touchCount != lastTouchCount ||
                                 ballState != lastBallStateFrame ||
                                 match.finished != lastFinished ||
                                 isTutorial != lastTutorialStatusActive;
            lastTouchCount = match.touchCount;
            lastBallStateFrame = ballState;
            lastFinished = match.finished;
            lastTutorialStatusActive = isTutorial;

            if (statusChanged && rallyStatusText != null)
            {
                bool isEn = SpikeLocalization.IsEnglish;
                if (isTutorial)
                {
                    rallyStatusText.text = isEn
                        ? "<color=#F0B64C>TUTORIAL</color>"
                        : "<color=#F0B64C>HƯỚNG DẪN</color>";
                }
                else if (match.finished)
                {
                    rallyStatusText.text = match.matchWinner == 0
                        ? (isEn ? "<color=#63D297>VICTORY!</color>" : "<color=#63D297>CHIẾN THẮNG!</color>")
                        : (isEn ? "<color=#E45858>FINISHED</color>" : "<color=#E45858>KẾT THÚC</color>");
                }
                else if (!hasBall)
                {
                    rallyStatusText.text = isEn ? "READY" : "SẴN SÀNG";
                }
                else if (ballState == 0 && match.servingTeam == 0)
                {
                    rallyStatusText.text = isEn
                        ? "<color=#F0B64C>YOUR SERVE</color>"
                        : "<color=#F0B64C>BẠN GIAO BÓNG</color>";
                }
                else if (ballState == 0 && match.servingTeam == 1)
                {
                    rallyStatusText.text = isEn
                        ? "<color=#C6CBD2>CPU SERVE</color>"
                        : "<color=#C6CBD2>ĐỐI THỦ GIAO</color>";
                }
                else if (ballState > 0)
                {
                    rallyStatusText.text = isEn
                        ? "<color=#F0B64C>POINT!</color>"
                        : "<color=#F0B64C>GHI ĐIỂM!</color>";
                }
                else
                {
                    rallyStatusText.text = isEn
                        ? $"TOUCH <color=#F0B64C>{match.touchCount}/3</color>"
                        : $"CHẠM <color=#F0B64C>{match.touchCount}/3</color>";
                }
            }

            SpikeSimulationManager simMgrForBanner = ResolveManager();
            bool resultOverlayOpen = (simMgrForBanner != null && simMgrForBanner.IsMetaResultActive) ||
                                     (pveVictoryRoot != null && pveVictoryRoot.gameObject.activeSelf) ||
                                     (pveDefeatRoot != null && pveDefeatRoot.gameObject.activeSelf) ||
                                     (pvpSettlementRoot != null && pvpSettlementRoot.gameObject.activeSelf);
            bool showPointBanner = ballState > 0 && !match.finished && !resultOverlayOpen && lastScorerTeam >= 0 && !UIButtonInputTest.IsLayoutEditMode;
            if (pointBannerRoot != null)
            {
                if (pointBannerRoot.activeSelf != showPointBanner)
                {
                    pointBannerRoot.SetActive(showPointBanner);
                    if (showPointBanner && pointBannerRoot.transform is RectTransform bannerRt)
                    {
                        if (bannerRt.anchoredPosition.y > -126f)
                        {
                            bannerRt.anchoredPosition = new Vector2(bannerRt.anchoredPosition.x, -128f);
                        }
                        NightTicketUiMotion.PlayOvershootPop(bannerRt, 0.86f, 1.08f, 0.18f);
                    }
                }
                if (showPointBanner && pointBannerText != null)
                {
                    bool isMeta = SpikeMetaSession.IsMetaMatchActive;
                    bool isEn = SpikeLocalization.IsEnglish;
                    string rawScorerName = lastScorerTeam == 0
                        ? SpikeLocalization.LocalizeAthleteDisplayName(isMeta ? SpikeMetaSession.PlayerName : (isEn ? "PLAYER" : "BẠN"))
                        : SpikeLocalization.LocalizeAthleteDisplayName(isMeta ? SpikeMetaSession.OpponentName : (isEn ? "OPPONENT" : "ĐỐI THỦ"));
                    if (lastPointBannerScorer != lastScorerTeam ||
                        lastPointBannerMetaActive != isMeta ||
                        !string.Equals(rawScorerName, lastPointBannerRawName, StringComparison.Ordinal))
                    {
                        lastPointBannerScorer = lastScorerTeam;
                        lastPointBannerMetaActive = isMeta;
                        lastPointBannerRawName = rawScorerName;
                        string scoreVerb = isEn ? "SCORES!" : "GHI ĐIỂM!";
                        pointBannerText.text = lastScorerTeam == 0
                            ? $"<color=#67B7E8>{ShortName(rawScorerName, isEn ? "YOU" : "BẠN")} {scoreVerb}</color>"
                            : $"<color=#E45858>{ShortName(rawScorerName, "CPU")} {scoreVerb}</color>";
                    }
                }
                else if (!showPointBanner)
                {
                    lastPointBannerScorer = int.MinValue;
                }
            }

            if (exhibitionReplayBtn != null)
            {
                bool showReplay = match.finished && !SpikeMetaSession.IsMetaMatchActive && !isTutorial;
                if (exhibitionReplayBtn.gameObject.activeSelf != showReplay)
                {
                    exhibitionReplayBtn.gameObject.SetActive(showReplay);
                }
            }

            SyncStaminaTargetsFromTable(boundTable);
        }

        private static Sprite GetOrCreateWhitePixelSprite()
        {
            if (cachedWhitePixelSprite != null) return cachedWhitePixelSprite;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false)
            {
                name = "HudStaminaWhite2x2",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color32(255, 255, 255, 255);
            tex.SetPixels32(new[] { px, px, px, px });
            tex.Apply(false, true);
            cachedWhitePixelSprite = Sprite.Create(tex, new Rect(0f, 0f, 2f, 2f), new Vector2(0.5f, 0.5f), 100f);
            cachedWhitePixelSprite.name = "HudStaminaWhiteSprite";
            cachedWhitePixelSprite.hideFlags = HideFlags.HideAndDontSave;
            return cachedWhitePixelSprite;
        }

        private static string GetStaminaNormalTagLabel() => SpikeLocalization.Tr("THỂ LỰC", "STAMINA");
        private static string GetStaminaBreakTagLabel() => SpikeLocalization.Tr("VỠ THỂ LỰC!", "GUARD BREAK!");

        private void RefreshStaminaWingLocalization()
        {
            if (!staminaBarsInitialized) return;
            UpdateStaminaWingTagText(ref playerStaminaWing, force: true);
            UpdateStaminaWingTagText(ref opponentStaminaWing, force: true);
        }

        private static void UpdateStaminaWingTagText(ref StaminaWingState state, bool force = false)
        {
            if (state.tagText == null) return;
            bool showBreak = state.guardBreakPulseTimer > 0f;
            if (!force && showBreak == state.tagShowsGuardBreak) return;
            state.tagShowsGuardBreak = showBreak;
            state.tagText.text = showBreak ? GetStaminaBreakTagLabel() : GetStaminaNormalTagLabel();
            state.tagText.color = showBreak ? StaminaCrimsonColor : StaminaTagMutedColor;
        }

        private void EnsureStaminaBarsInitialized()
        {
            if (staminaBarsInitialized && playerStaminaWing.barRoot != null && opponentStaminaWing.barRoot != null)
            {
                return;
            }
            if (scoreboardRoot == null)
            {
                return;
            }

            // Cleanly hide any legacy cramped inner stamina bars that sat directly inside ScoreboardHUD.
            DisableLegacyDirectStaminaChild("PlayerStaminaBar");
            DisableLegacyDirectStaminaChild("OpponentStaminaBar");

            // Refine ScoreboardHUD dimensions & non-overlapping single-line team anchors so full VI/EN names never chop mid-word!
            scoreboardRoot.sizeDelta = new Vector2(628f, 108f);

            if (leftTeamLabel != null)
            {
                RectTransform lRt = leftTeamLabel.rectTransform;
                lRt.anchorMin = new Vector2(0.015f, 0.48f);
                lRt.anchorMax = new Vector2(0.312f, 0.84f);
                lRt.offsetMin = Vector2.zero;
                lRt.offsetMax = Vector2.zero;
            }
            if (rightTeamLabel != null)
            {
                rightTeamLabel.color = ReadableRivalCrimson;
                RectTransform rRt = rightTeamLabel.rectTransform;
                rRt.anchorMin = new Vector2(0.688f, 0.48f);
                rRt.anchorMax = new Vector2(0.985f, 0.84f);
                rRt.offsetMin = Vector2.zero;
                rRt.offsetMax = Vector2.zero;
            }
            if (leftServeBadge != null && leftServeBadge.transform is RectTransform lPipRt)
            {
                lPipRt.anchorMin = new Vector2(0.326f, 0.65f);
                lPipRt.anchorMax = new Vector2(0.326f, 0.65f);
                lPipRt.anchoredPosition = Vector2.zero;
                lPipRt.sizeDelta = new Vector2(11f, 11f);
            }
            if (rightServeBadge != null && rightServeBadge.transform is RectTransform rPipRt)
            {
                rPipRt.anchorMin = new Vector2(0.674f, 0.65f);
                rPipRt.anchorMax = new Vector2(0.674f, 0.65f);
                rPipRt.anchoredPosition = Vector2.zero;
                rPipRt.sizeDelta = new Vector2(11f, 11f);
            }
            if (leftScoreText != null)
            {
                leftScoreText.fontSize = 46;
                RectTransform lsRt = leftScoreText.rectTransform;
                lsRt.anchorMin = new Vector2(0.335f, 0.36f);
                lsRt.anchorMax = new Vector2(0.465f, 0.95f);
                lsRt.offsetMin = Vector2.zero;
                lsRt.offsetMax = Vector2.zero;
            }
            if (rightScoreText != null)
            {
                rightScoreText.fontSize = 46;
                RectTransform rsRt = rightScoreText.rectTransform;
                rsRt.anchorMin = new Vector2(0.535f, 0.36f);
                rsRt.anchorMax = new Vector2(0.665f, 0.95f);
                rsRt.offsetMin = Vector2.zero;
                rsRt.offsetMax = Vector2.zero;
            }
            Transform colonTf = scoreboardRoot.Find("Colon");
            if (colonTf is RectTransform colonRt)
            {
                colonRt.anchorMin = new Vector2(0.465f, 0.38f);
                colonRt.anchorMax = new Vector2(0.535f, 0.95f);
                colonRt.offsetMin = Vector2.zero;
                colonRt.offsetMax = Vector2.zero;
            }
            if (rallyStatusText != null)
            {
                rallyStatusText.fontSize = 19;
                rallyStatusText.resizeTextForBestFit = false;
                rallyStatusText.horizontalOverflow = HorizontalWrapMode.Overflow;
                rallyStatusText.verticalOverflow = VerticalWrapMode.Overflow;
                RectTransform stRt = rallyStatusText.rectTransform;
                stRt.anchorMin = new Vector2(0.08f, 0.04f);
                stRt.anchorMax = new Vector2(0.92f, 0.34f);
                stRt.offsetMin = Vector2.zero;
                stRt.offsetMax = Vector2.zero;
            }

            BuildOrBindStaminaWing(
                wingName: "PlayerStaminaWing",
                barName: "PlayerStaminaBar",
                isLeftSide: true,
                ref playerStaminaWing);

            BuildOrBindStaminaWing(
                wingName: "OpponentStaminaWing",
                barName: "OpponentStaminaBar",
                isLeftSide: false,
                ref opponentStaminaWing);

            staminaBarsInitialized = true;
            SeedInitialWingVisuals(ref playerStaminaWing);
            SeedInitialWingVisuals(ref opponentStaminaWing);
            EnsureV3BroadcastPortraitBadges();
        }

        private void EnsureV3BroadcastPortraitBadges()
        {
            if (scoreboardRoot == null) return;
            BuildOrBindSinglePortraitBadge(
                "V3PlayerPortraitCard",
                isLeftSide: true,
                new Color32(240, 182, 76, 255),
                ref v3PlayerPortraitImg,
                ref v3PlayerJerseyTagTxt);
            BuildOrBindSinglePortraitBadge(
                "V3OpponentPortraitCard",
                isLeftSide: false,
                new Color32(240, 106, 91, 255),
                ref v3OpponentPortraitImg,
                ref v3OpponentJerseyTagTxt);
        }

        private void BuildOrBindSinglePortraitBadge(
            string cardName,
            bool isLeftSide,
            Color32 accentCol,
            ref Image portraitImg,
            ref Text jerseyTxt)
        {
            Transform existing = scoreboardRoot.Find(cardName);
            RectTransform cardRt;
            if (existing != null)
            {
                cardRt = (RectTransform)existing;
                Transform portTr = cardRt.Find("Mask/Portrait");
                if (portTr != null) portraitImg = portTr.GetComponent<Image>();
                Transform jTr = cardRt.Find("JerseyPill/Label");
                if (jTr != null) jerseyTxt = jTr.GetComponent<Text>();
                return;
            }

            float halfBoard = scoreboardRoot.sizeDelta.x * 0.5f;
            float xOffset = halfBoard + StaminaWingSideGap + StaminaWingWidth + 52f;
            var cardGo = new GameObject(cardName, typeof(RectTransform), typeof(Image), typeof(Outline));
            cardGo.transform.SetParent(scoreboardRoot, false);
            cardRt = cardGo.GetComponent<RectTransform>();
            cardRt.anchorMin = cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(82f, 82f);
            cardRt.anchoredPosition = new Vector2(isLeftSide ? -xOffset : xOffset, 4f);

            var frameImg = cardGo.GetComponent<Image>();
            frameImg.color = new Color32(12, 17, 28, 248);
            frameImg.raycastTarget = false;

            var outline = cardGo.GetComponent<Outline>();
            outline.effectColor = accentCol;
            outline.effectDistance = new Vector2(2f, -2f);

            var maskGo = new GameObject("Mask", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            maskGo.transform.SetParent(cardRt, false);
            var maskRt = maskGo.GetComponent<RectTransform>();
            maskRt.anchorMin = Vector2.zero;
            maskRt.anchorMax = Vector2.one;
            maskRt.offsetMin = new Vector2(3f, 3f);
            maskRt.offsetMax = new Vector2(-3f, -3f);
            var maskBg = maskGo.GetComponent<Image>();
            maskBg.color = new Color32(20, 28, 44, 255);
            maskBg.raycastTarget = false;

            var portGo = new GameObject("Portrait", typeof(RectTransform), typeof(Image));
            portGo.transform.SetParent(maskRt, false);
            var portRt = portGo.GetComponent<RectTransform>();
            portRt.anchorMin = Vector2.zero;
            portRt.anchorMax = Vector2.one;
            portRt.offsetMin = Vector2.zero;
            portRt.offsetMax = Vector2.zero;
            portraitImg = portGo.GetComponent<Image>();
            portraitImg.preserveAspect = true;
            portraitImg.raycastTarget = false;

            // Dock jersey pill cleanly centered below the bottom frame border so zero face/collar detail is covered!
            var pillGo = new GameObject("JerseyPill", typeof(RectTransform), typeof(Image));
            pillGo.transform.SetParent(cardRt, false);
            var pillRt = pillGo.GetComponent<RectTransform>();
            pillRt.anchorMin = pillRt.anchorMax = new Vector2(0.5f, 0f);
            pillRt.pivot = new Vector2(0.5f, 0.5f);
            pillRt.anchoredPosition = new Vector2(0f, -3f);
            pillRt.sizeDelta = new Vector2(46f, 20f);
            var pillImg = pillGo.GetComponent<Image>();
            pillImg.color = accentCol;
            pillImg.raycastTarget = false;

            var lblGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            lblGo.transform.SetParent(pillRt, false);
            var lblRt = lblGo.GetComponent<RectTransform>();
            lblRt.anchorMin = Vector2.zero;
            lblRt.anchorMax = Vector2.one;
            lblRt.offsetMin = Vector2.zero;
            lblRt.offsetMax = Vector2.zero;
            jerseyTxt = lblGo.GetComponent<Text>();
            jerseyTxt.font = SpikeMetaVisualFactory.GetBoldFont() ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            jerseyTxt.fontSize = 13;
            jerseyTxt.fontStyle = FontStyle.Bold;
            jerseyTxt.alignment = TextAnchor.MiddleCenter;
            jerseyTxt.color = new Color32(14, 18, 24, 255);
            jerseyTxt.raycastTarget = false;
        }

        private static Sprite ResolveV3CloseUpHeadshot(Sprite portraitFallback, string defaultKey)
        {
            if (portraitFallback != null && !string.IsNullOrEmpty(portraitFallback.name) &&
                portraitFallback.name.StartsWith("headshot_", StringComparison.OrdinalIgnoreCase))
            {
                return portraitFallback;
            }
            string stem = portraitFallback != null && !string.IsNullOrEmpty(portraitFallback.name)
                ? portraitFallback.name
                : defaultKey;
            if (!string.IsNullOrEmpty(stem))
            {
                Sprite hs = Resources.Load<Sprite>("V3/Portraits/headshot_" + stem);
                if (hs != null) return hs;
            }
            if (!string.IsNullOrEmpty(defaultKey))
            {
                Sprite defHs = Resources.Load<Sprite>("V3/Portraits/headshot_" + defaultKey);
                if (defHs != null) return defHs;
            }
            return portraitFallback;
        }

        private static string FormatColorHex6(Color c)
        {
            Color32 c32 = c;
            return $"{c32.r:x2}{c32.g:x2}{c32.b:x2}";
        }

        private static Sprite ResolveUnifiedHeadshotForAppearance(
            in Presentation.Character.AthleteAppearanceProfile app,
            string fallbackArchetype)
        {
            if (!string.IsNullOrEmpty(app.characterId))
            {
                Sprite byId = Resources.Load<Sprite>("V3/RosterArt/Headshots/" + app.characterId);
                if (byId != null) return byId;
            }

            string arch = !string.IsNullOrEmpty(app.archetypeKey) ? app.archetypeKey : fallbackArchetype;
            if (!string.IsNullOrEmpty(arch))
            {
                string kitKey = $"V3/RosterArt/Headshots/kit_{arch}_{FormatColorHex6(app.jerseyPrimary)}";
                Sprite byKit = Resources.Load<Sprite>(kitKey);
                if (byKit != null) return byKit;

                Sprite baseHs = Resources.Load<Sprite>("V3/Portraits/headshot_" + arch);
                if (baseHs != null) return baseHs;
            }

            return !string.IsNullOrEmpty(fallbackArchetype)
                ? Resources.Load<Sprite>("V3/Portraits/headshot_" + fallbackArchetype)
                : null;
        }

        private void RefreshV3BroadcastPortraits(
            Presentation.Character.AthleteAppearanceProfile pApp,
            Presentation.Character.AthleteAppearanceProfile oApp,
            bool isTutorial)
        {
            _ = isTutorial;
            EnsureV3BroadcastPortraitBadges();

            // Player Close-Up Headshot & Jersey Pill (100% unified with pApp on-court jersey color & number!)
            Sprite pHeadshot = ResolveUnifiedHeadshotForAppearance(in pApp, "athlete_ss_thanh");
            if (v3PlayerPortraitImg != null && pHeadshot != null) v3PlayerPortraitImg.sprite = pHeadshot;
            if (v3PlayerJerseyTagTxt != null)
            {
                string j = !string.IsNullOrEmpty(pApp.jerseyNumberText) ? pApp.jerseyNumberText : "99";
                v3PlayerJerseyTagTxt.text = "#" + j;
            }

            // Opponent Close-Up Headshot & Jersey Pill (100% unified with oApp on-court jersey color & number!)
            Sprite oHeadshot = ResolveUnifiedHeadshotForAppearance(in oApp, "athlete_s_ryuji");
            if (v3OpponentPortraitImg != null && oHeadshot != null) v3OpponentPortraitImg.sprite = oHeadshot;
            if (v3OpponentJerseyTagTxt != null)
            {
                string oJersey = !string.IsNullOrEmpty(oApp.jerseyNumberText) ? oApp.jerseyNumberText : "1";
                v3OpponentJerseyTagTxt.text = "#" + oJersey;
            }
        }

        private void DisableLegacyDirectStaminaChild(string legacyChildName)
        {
            Transform legacy = scoreboardRoot.Find(legacyChildName);
            if (legacy != null)
            {
                legacy.gameObject.SetActive(false);
            }
        }

        private static void SeedInitialWingVisuals(ref StaminaWingState state)
        {
            state.lastPct = -1;
            state.lastTier = -1;
            state.targetFill = 1f;
            state.displayedFill = 1f;
            state.trailFill = 1f;
            state.flashPeakFill = 1f;
            state.appliedFill = -1f;
            state.appliedTrailFill = -1f;
            state.appliedFlashFill = -1f;
            state.chipHoldTimer = 0f;
            state.hitFlashTimer = 0f;
            state.recoilTimer = 0f;
            state.recoilAmplitude = 0f;
            state.guardBreakPulseTimer = 0f;
            state.pulseVisualDirty = false;
            state.recoilDirty = false;
            state.tagShowsGuardBreak = false;

            ApplyStaminaTierColor(100, ref state.lastTier, state.fillImage, state.pctText);
            ApplyStaminaFillScale(state.displayedFill, ref state.appliedFill, state.fillRect);
            ApplyStaminaFillScale(state.trailFill, ref state.appliedTrailFill, state.trailFillRect);
            ApplyStaminaFillScale(state.flashPeakFill, ref state.appliedFlashFill, state.hitFlashRect);
            if (state.hitFlashImage != null)
            {
                state.hitFlashImage.enabled = false;
            }
            if (state.pctText != null)
            {
                state.pctText.text = CachedPercentLabels[100];
            }
            UpdateStaminaWingTagText(ref state, force: true);
        }

        private void BuildOrBindStaminaWing(
            string wingName,
            string barName,
            bool isLeftSide,
            ref StaminaWingState state)
        {
            Sprite whiteSpr = GetOrCreateWhitePixelSprite();
            Font headerFont = leftTeamLabel != null && leftTeamLabel.font != null
                ? leftTeamLabel.font
                : SpikeMetaVisualFactory.GetBoldFont();
            int uiLayer = scoreboardRoot.gameObject.layer;

            // 1. Wing Container (flanks ScoreboardHUD left/right; receives damped recoil micro-shake on heavy stamina loss)
            Transform existingWing = scoreboardRoot.Find(wingName);
            GameObject wingGo;
            if (existingWing != null)
            {
                wingGo = existingWing.gameObject;
                state.wingRoot = wingGo.GetComponent<RectTransform>();
            }
            else
            {
                wingGo = new GameObject(wingName, typeof(RectTransform));
                wingGo.layer = uiLayer;
                state.wingRoot = wingGo.GetComponent<RectTransform>();
                state.wingRoot.SetParent(scoreboardRoot, false);
            }

            float wingAnchorX = isLeftSide ? 0f : 1f;
            float wingPivotX = isLeftSide ? 1f : 0f;
            state.baseAnchoredPos = new Vector2(
                isLeftSide ? -StaminaWingSideGap : StaminaWingSideGap,
                StaminaWingVerticalOffset);

            state.wingRoot.anchorMin = new Vector2(wingAnchorX, 0.5f);
            state.wingRoot.anchorMax = new Vector2(wingAnchorX, 0.5f);
            state.wingRoot.pivot = new Vector2(wingPivotX, 0.5f);
            state.wingRoot.anchoredPosition = state.baseAnchoredPos;
            state.wingRoot.sizeDelta = new Vector2(StaminaWingWidth, StaminaWingHeight);
            state.wingRoot.localScale = Vector3.one;

            // 1b. High-Contrast Obsidian Backing Plaque so "THỂ LỰC / STAMINA ... 100%" stays crystal-clear on bright daylight courts
            Transform existingPlaque = state.wingRoot.Find("WingBackingPlaque");
            GameObject plaqueGo;
            if (existingPlaque != null)
            {
                plaqueGo = existingPlaque.gameObject;
            }
            else
            {
                plaqueGo = new GameObject("WingBackingPlaque", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
                plaqueGo.layer = uiLayer;
                plaqueGo.transform.SetParent(state.wingRoot, false);
            }
            RectTransform plaqueRt = plaqueGo.GetComponent<RectTransform>();
            plaqueRt.SetAsFirstSibling();
            plaqueRt.anchorMin = Vector2.zero;
            plaqueRt.anchorMax = Vector2.one;
            plaqueRt.offsetMin = new Vector2(-10f, -6f);
            plaqueRt.offsetMax = new Vector2(10f, -2f);
            plaqueRt.localScale = Vector3.one;

            Image plaqueImg = plaqueGo.GetComponent<Image>() ?? plaqueGo.AddComponent<Image>();
            plaqueImg.sprite = SpikeMetaVisualFactory.GetRoundedFillSprite();
            plaqueImg.type = Image.Type.Sliced;
            plaqueImg.color = StaminaWingPlaqueBgColor;
            plaqueImg.raycastTarget = false;

            Outline plaqueRim = plaqueGo.GetComponent<Outline>() ?? plaqueGo.AddComponent<Outline>();
            plaqueRim.effectColor = StaminaWingPlaqueRimColor;
            plaqueRim.effectDistance = new Vector2(1f, -1f);
            plaqueRim.useGraphicAlpha = true;

            // 2. Top Header Row (CrispUiText 20px / 23px): Outer "THỂ LỰC / STAMINA" tag + Inner "100%" live readout next to Scoreboard
            state.tagText = EnsureWingHeaderLabel(
                state.wingRoot,
                "StaminaTag",
                uiLayer,
                headerFont,
                fontSize: 18,
                alignment: isLeftSide ? TextAnchor.LowerLeft : TextAnchor.LowerRight,
                anchorMin: isLeftSide ? new Vector2(0f, 0.36f) : new Vector2(0.32f, 0.36f),
                anchorMax: isLeftSide ? new Vector2(0.68f, 1f) : new Vector2(1f, 1f),
                color: StaminaTagMutedColor);

            state.pctText = EnsureWingHeaderLabel(
                state.wingRoot,
                "StaminaPct",
                uiLayer,
                headerFont,
                fontSize: 21,
                alignment: isLeftSide ? TextAnchor.LowerRight : TextAnchor.LowerLeft,
                anchorMin: isLeftSide ? new Vector2(0.68f, 0.34f) : new Vector2(0f, 0.34f),
                anchorMax: isLeftSide ? new Vector2(1f, 1f) : new Vector2(0.32f, 1f),
                color: StaminaEmeraldColor);

            // 3. Recessed Obsidian Bar Track (336 x 18 px, inward fighting-game pivot: Left=1.0 -> center, Right=0.0 -> center)
            Transform existingBar = state.wingRoot.Find(barName);
            GameObject barGo;
            if (existingBar != null)
            {
                barGo = existingBar.gameObject;
                state.barRoot = barGo.GetComponent<RectTransform>();
            }
            else
            {
                barGo = new GameObject(barName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline), typeof(Shadow));
                barGo.layer = uiLayer;
                state.barRoot = barGo.GetComponent<RectTransform>();
                state.barRoot.SetParent(state.wingRoot, false);
            }

            state.barRoot.anchorMin = new Vector2(0f, 0f);
            state.barRoot.anchorMax = new Vector2(1f, 0f);
            state.barRoot.pivot = new Vector2(0.5f, 0f);
            state.barRoot.anchoredPosition = Vector2.zero;
            state.barRoot.sizeDelta = new Vector2(0f, StaminaBarTrackHeight);
            state.barRoot.localScale = Vector3.one;

            state.trackImage = barGo.GetComponent<Image>() ?? barGo.AddComponent<Image>();
            state.trackImage.sprite = whiteSpr;
            state.trackImage.color = StaminaTrackNormalColor;
            state.trackImage.raycastTarget = false;

            state.trackOutline = barGo.GetComponent<Outline>() ?? barGo.AddComponent<Outline>();
            state.trackOutline.effectColor = StaminaOutlineNormalColor;
            state.trackOutline.effectDistance = new Vector2(1.5f, -1.5f);
            state.trackOutline.useGraphicAlpha = true;

            Shadow dropShadow = FindPureDropShadow(barGo);
            if (dropShadow != null)
            {
                dropShadow.effectColor = new Color(0f, 0f, 0f, 0.62f);
                dropShadow.effectDistance = new Vector2(0f, -2.5f);
                dropShadow.useGraphicAlpha = true;
            }

            // Fighting-game inward drain: Left Player bar pivots at right edge (1.0), Right Rival bar pivots at left edge (0.0)
            float fillPivotX = isLeftSide ? 1f : 0f;

            // Layer A (Back): Delayed Orange-Red Damage Chip Trail ("Hiệu ứng mất máu")
            EnsureBarFillLayer(
                state.barRoot,
                "DamageTrailFill",
                uiLayer,
                whiteSpr,
                fillPivotX,
                StaminaDamageChipColor,
                siblingIndex: 0,
                out state.trailFillRect,
                out state.trailFillImage);

            // Layer B (Middle): Instant Warm-White Impact Flash on lost segment
            EnsureBarFillLayer(
                state.barRoot,
                "HitFlashFill",
                uiLayer,
                whiteSpr,
                fillPivotX,
                StaminaHitFlashBaseColor,
                siblingIndex: 1,
                out state.hitFlashRect,
                out state.hitFlashImage);
            state.hitFlashImage.enabled = false;

            // Layer C (Front): Primary Tier-Colored Stamina Fill + Top Specular Sheen
            EnsureBarFillLayer(
                state.barRoot,
                "Fill",
                uiLayer,
                whiteSpr,
                fillPivotX,
                StaminaEmeraldColor,
                siblingIndex: 2,
                out state.fillRect,
                out state.fillImage);

            Transform existingSheen = state.fillRect.Find("Sheen");
            if (existingSheen == null)
            {
                var sheenGo = new GameObject("Sheen", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                sheenGo.layer = uiLayer;
                RectTransform sheenRt = sheenGo.GetComponent<RectTransform>();
                sheenRt.SetParent(state.fillRect, false);
                sheenRt.anchorMin = new Vector2(0f, 0.56f);
                sheenRt.anchorMax = Vector2.one;
                sheenRt.offsetMin = Vector2.zero;
                sheenRt.offsetMax = Vector2.zero;
                Image sheenImg = sheenGo.GetComponent<Image>();
                sheenImg.sprite = whiteSpr;
                sheenImg.color = StaminaSheenColor;
                sheenImg.raycastTarget = false;
            }

            // Layer D (Topmost Gauge Notches): 25% | 50% | 75% subtle broadcast tick dividers
            EnsureStaminaSegmentTicks(state.barRoot, uiLayer, whiteSpr);
        }

        private static Shadow FindPureDropShadow(GameObject go)
        {
            Shadow[] shadows = go.GetComponents<Shadow>();
            for (int i = 0; i < shadows.Length; i++)
            {
                if (!(shadows[i] is Outline))
                {
                    return shadows[i];
                }
            }
            return null;
        }

        private static Text EnsureWingHeaderLabel(
            RectTransform parent,
            string objName,
            int layer,
            Font font,
            int fontSize,
            TextAnchor alignment,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Color color)
        {
            Transform tr = parent.Find(objName);
            GameObject go;
            Text txt;
            if (tr != null)
            {
                go = tr.gameObject;
                txt = go.GetComponent<Text>();
            }
            else
            {
                go = new GameObject(objName, typeof(RectTransform), typeof(CanvasRenderer), typeof(CrispUiText), typeof(Shadow));
                go.layer = layer;
                tr = go.transform;
                tr.SetParent(parent, false);
                txt = go.GetComponent<Text>();
            }

            var rt = (RectTransform)tr;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = new Vector2(4f, 6f);
            rt.offsetMax = new Vector2(-4f, 0f);
            rt.localScale = Vector3.one;

            if (txt != null)
            {
                txt.font = font;
                txt.fontStyle = FontStyle.Bold;
                txt.fontSize = fontSize;
                txt.alignment = alignment;
                txt.resizeTextForBestFit = false;
                txt.horizontalOverflow = HorizontalWrapMode.Overflow;
                txt.verticalOverflow = VerticalWrapMode.Overflow;
                txt.color = color;
                txt.raycastTarget = false;
            }

            Shadow sh = FindPureDropShadow(go);
            if (sh != null)
            {
                sh.effectColor = new Color(0f, 0f, 0f, 0.85f);
                sh.effectDistance = new Vector2(0f, -1.5f);
            }
            return txt;
        }

        private static void EnsureBarFillLayer(
            RectTransform barRoot,
            string layerName,
            int uiLayer,
            Sprite whiteSpr,
            float fillPivotX,
            Color defaultColor,
            int siblingIndex,
            out RectTransform fillRt,
            out Image fillImg)
        {
            Transform existing = barRoot.Find(layerName);
            GameObject go;
            if (existing != null)
            {
                go = existing.gameObject;
                fillRt = go.GetComponent<RectTransform>();
            }
            else
            {
                go = new GameObject(layerName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                go.layer = uiLayer;
                fillRt = go.GetComponent<RectTransform>();
                fillRt.SetParent(barRoot, false);
            }

            if (siblingIndex >= 0 && siblingIndex < barRoot.childCount)
            {
                fillRt.SetSiblingIndex(siblingIndex);
            }

            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.pivot = new Vector2(fillPivotX, 0.5f);
            fillRt.offsetMin = new Vector2(2f, 2f);
            fillRt.offsetMax = new Vector2(-2f, -2f);
            fillRt.localScale = Vector3.one;

            fillImg = go.GetComponent<Image>() ?? go.AddComponent<Image>();
            fillImg.sprite = whiteSpr;
            fillImg.color = defaultColor;
            fillImg.raycastTarget = false;
        }

        private static void EnsureStaminaSegmentTicks(RectTransform barRoot, int uiLayer, Sprite whiteSpr)
        {
            EnsureSingleStaminaTick(barRoot, "Tick25", 0.25f, 0.18f, 0.82f, uiLayer, whiteSpr);
            EnsureSingleStaminaTick(barRoot, "Tick50", 0.50f, 0.10f, 0.90f, uiLayer, whiteSpr);
            EnsureSingleStaminaTick(barRoot, "Tick75", 0.75f, 0.18f, 0.82f, uiLayer, whiteSpr);
        }

        private static void EnsureSingleStaminaTick(
            RectTransform barRoot,
            string tickName,
            float anchorX,
            float minY,
            float maxY,
            int uiLayer,
            Sprite whiteSpr)
        {
            Transform tr = barRoot.Find(tickName);
            GameObject go;
            if (tr != null)
            {
                go = tr.gameObject;
            }
            else
            {
                go = new GameObject(tickName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                go.layer = uiLayer;
                go.transform.SetParent(barRoot, false);
            }

            var rt = go.GetComponent<RectTransform>();
            rt.SetAsLastSibling();
            rt.anchorMin = new Vector2(anchorX, minY);
            rt.anchorMax = new Vector2(anchorX, maxY);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(1.5f, 0f);
            rt.localScale = Vector3.one;

            Image img = go.GetComponent<Image>();
            img.sprite = whiteSpr;
            img.color = StaminaTickDividerColor;
            img.raycastTarget = false;
        }

        private void SyncStaminaTargetsFromTable(SimulationDataTable table)
        {
            if (table == null) return;
            EnsureStaminaBarsInitialized();
            if (!staminaBarsInitialized) return;

            int pPct = Mathf.Clamp(table.PlayerStaminaPercent, 0, 100);
            int oPct = Mathf.Clamp(table.OpponentStaminaPercent, 0, 100);
            bool firstSeed = !staminaSnapshotSeeded;
            staminaSnapshotSeeded = true;

            SyncSingleWingTarget(pPct, firstSeed, ref playerStaminaWing);
            SyncSingleWingTarget(oPct, firstSeed, ref opponentStaminaWing);
        }

        private static void SyncSingleWingTarget(int newPct, bool firstSeed, ref StaminaWingState state)
        {
            if (!firstSeed && newPct == state.lastPct)
            {
                return;
            }

            int prevPct = state.lastPct;
            float newTargetFill = Mathf.Clamp01(newPct * 0.01f);

            if (firstSeed)
            {
                state.lastPct = newPct;
                state.targetFill = newTargetFill;
                state.displayedFill = newTargetFill;
                state.trailFill = newTargetFill;
                state.flashPeakFill = newTargetFill;
                state.chipHoldTimer = 0f;
                state.hitFlashTimer = 0f;
                ApplyStaminaTierColor(newPct, ref state.lastTier, state.fillImage, state.pctText);
                ApplyStaminaFillScale(state.displayedFill, ref state.appliedFill, state.fillRect);
                ApplyStaminaFillScale(state.trailFill, ref state.appliedTrailFill, state.trailFillRect);
                ApplyStaminaFillScale(state.flashPeakFill, ref state.appliedFlashFill, state.hitFlashRect);
                if (state.hitFlashImage != null) state.hitFlashImage.enabled = false;
                if (state.pctText != null) state.pctText.text = CachedPercentLabels[newPct];
                return;
            }

            if (newPct < prevPct)
            {
                int deltaPct = prevPct - newPct;
                float preHitPeak = Mathf.Max(state.displayedFill, state.trailFill);

                // Layer 2: Hold orange-red damage chip at pre-hit peak before smooth drain
                state.trailFill = preHitPeak;
                ApplyStaminaFillScale(state.trailFill, ref state.appliedTrailFill, state.trailFillRect);
                state.chipHoldTimer = StaminaChipHoldDuration;

                // Layer 1: Instant warm-white impact flash over lost segment
                state.flashPeakFill = preHitPeak;
                ApplyStaminaFillScale(state.flashPeakFill, ref state.appliedFlashFill, state.hitFlashRect);
                state.hitFlashTimer = StaminaHitFlashDuration;
                if (state.hitFlashImage != null)
                {
                    state.hitFlashImage.color = StaminaHitFlashBaseColor;
                    state.hitFlashImage.enabled = true;
                }

                // Layer 3: Proportional bar recoil micro-shake
                if (deltaPct >= StaminaRecoilMinDeltaPct)
                {
                    float strength = Mathf.Clamp01(deltaPct / 40f);
                    state.recoilAmplitude = Mathf.Max(state.recoilAmplitude, Mathf.Lerp(2.8f, 7.2f, strength));
                    state.recoilTimer = Mathf.Max(state.recoilTimer, StaminaRecoilDuration);
                }

                // Layer 4: 0% Guard Break shatter pulse + callout flash
                if (prevPct > 0 && newPct <= 0)
                {
                    state.guardBreakPulseTimer = GuardBreakPulseDuration;
                    state.pulseVisualDirty = true;
                    state.recoilAmplitude = 8.0f;
                    state.recoilTimer = 0.24f;
                    UpdateStaminaWingTagText(ref state);
                }
            }

            state.lastPct = newPct;
            state.targetFill = newTargetFill;
            ApplyStaminaTierColor(newPct, ref state.lastTier, state.fillImage, state.pctText);
            if (state.pctText != null)
            {
                state.pctText.text = CachedPercentLabels[newPct];
            }
        }

        private static void ApplyStaminaTierColor(int staminaPercent, ref int cachedTier, Image fillImage, Text pctText)
        {
            int tier = staminaPercent >= StaminaHighThreshold ? 2 : (staminaPercent >= StaminaMidThreshold ? 1 : 0);
            if (tier == cachedTier) return;
            cachedTier = tier;
            Color c = tier == 2 ? StaminaEmeraldColor : (tier == 1 ? StaminaAmberColor : StaminaCrimsonColor);
            if (fillImage != null) fillImage.color = c;
            if (pctText != null) pctText.color = c;
        }

        private static void ApplyStaminaFillScale(float fill01, ref float lastApplied, RectTransform fillRt)
        {
            if (fillRt == null) return;
            float clamped = Mathf.Clamp01(fill01);
            if (Mathf.Abs(clamped - lastApplied) <= StaminaFillEpsilon) return;
            lastApplied = clamped;
            fillRt.localScale = new Vector3(clamped, 1f, 1f);
        }

        private void AdvanceStaminaBarsVisual(float dt)
        {
            if (!staminaBarsInitialized || dt <= 0f) return;

            AdvanceSingleStaminaWingVisual(dt, ref playerStaminaWing);
            AdvanceSingleStaminaWingVisual(dt, ref opponentStaminaWing);
        }

        private static void AdvanceSingleStaminaWingVisual(float dt, ref StaminaWingState state)
        {
            // 1. Primary Fill: crisp instant-feel drop on damage, smooth glide on recovery
            if (Mathf.Abs(state.displayedFill - state.targetFill) > StaminaFillEpsilon)
            {
                float speed = state.targetFill < state.displayedFill ? StaminaDamageDropSpeed : StaminaRecoverLerpSpeed;
                float alpha = 1f - Mathf.Exp(-speed * dt);
                state.displayedFill = Mathf.Lerp(state.displayedFill, state.targetFill, alpha);
                if (Mathf.Abs(state.displayedFill - state.targetFill) <= StaminaFillEpsilon)
                {
                    state.displayedFill = state.targetFill;
                }
                ApplyStaminaFillScale(state.displayedFill, ref state.appliedFill, state.fillRect);
            }

            // 2. Delayed Orange-Red Damage Chip Trail: hold at pre-hit peak, then sweep down to displayedFill
            if (state.trailFill < state.displayedFill)
            {
                state.trailFill = state.displayedFill;
                state.chipHoldTimer = 0f;
                ApplyStaminaFillScale(state.trailFill, ref state.appliedTrailFill, state.trailFillRect);
            }
            else if (state.trailFill - state.displayedFill > StaminaFillEpsilon)
            {
                if (state.chipHoldTimer > 0f)
                {
                    state.chipHoldTimer = Mathf.Max(0f, state.chipHoldTimer - dt);
                }
                else
                {
                    float expNext = Mathf.Lerp(state.trailFill, state.displayedFill, 1f - Mathf.Exp(-7.5f * dt));
                    float linNext = Mathf.MoveTowards(state.trailFill, state.displayedFill, StaminaChipDrainSpeed * dt);
                    state.trailFill = Mathf.Min(expNext, linNext);
                    if (state.trailFill - state.displayedFill <= StaminaFillEpsilon)
                    {
                        state.trailFill = state.displayedFill;
                    }
                    ApplyStaminaFillScale(state.trailFill, ref state.appliedTrailFill, state.trailFillRect);
                }
            }

            // 3. Impact White Flash decay over lost segment + subtle rim flash
            if (state.hitFlashTimer > 0f)
            {
                state.hitFlashTimer = Mathf.Max(0f, state.hitFlashTimer - dt);
                float flashNorm = state.hitFlashTimer / StaminaHitFlashDuration;
                if (state.hitFlashImage != null)
                {
                    if (flashNorm > 0.01f)
                    {
                        Color c = StaminaHitFlashBaseColor;
                        c.a = StaminaHitFlashBaseColor.a * flashNorm;
                        state.hitFlashImage.color = c;
                    }
                    else
                    {
                        state.hitFlashImage.enabled = false;
                    }
                }
                if (state.trackOutline != null && state.guardBreakPulseTimer <= 0f)
                {
                    state.trackOutline.effectColor = Color.Lerp(StaminaOutlineNormalColor, StaminaOutlineHitFlashColor, flashNorm);
                }
            }

            // 4. Proportional Wing Recoil Micro-Shake
            if (state.recoilTimer > 0f)
            {
                state.recoilTimer = Mathf.Max(0f, state.recoilTimer - dt);
                if (state.recoilTimer > 0f && state.wingRoot != null)
                {
                    float decay = state.recoilTimer / StaminaRecoilDuration;
                    float phase = (1f - Mathf.Clamp01(decay)) * 44f;
                    float dx = Mathf.Sin(phase) * state.recoilAmplitude * Mathf.Clamp01(decay);
                    float dy = Mathf.Cos(phase * 1.35f) * (state.recoilAmplitude * 0.45f) * Mathf.Clamp01(decay);
                    state.wingRoot.anchoredPosition = state.baseAnchoredPos + new Vector2(dx, dy);
                    state.recoilDirty = true;
                }
                else if (state.wingRoot != null)
                {
                    state.wingRoot.anchoredPosition = state.baseAnchoredPos;
                    state.recoilAmplitude = 0f;
                    state.recoilDirty = false;
                }
            }
            else if (state.recoilDirty && state.wingRoot != null)
            {
                state.wingRoot.anchoredPosition = state.baseAnchoredPos;
                state.recoilAmplitude = 0f;
                state.recoilDirty = false;
            }

            // 5. 0% Guard Break Shatter Pulse + Callout Tag Flash
            if (state.guardBreakPulseTimer > 0f)
            {
                state.guardBreakPulseTimer = Mathf.Max(0f, state.guardBreakPulseTimer - dt);
                if (state.guardBreakPulseTimer > 0f)
                {
                    float norm = state.guardBreakPulseTimer / GuardBreakPulseDuration;
                    float flash = Mathf.Abs(Mathf.Sin((1f - norm) * Mathf.PI * 3f)) * norm;
                    if (state.barRoot != null)
                    {
                        state.barRoot.localScale = new Vector3(1f, 1f + (GuardBreakPulseMaxScaleY - 1f) * flash, 1f);
                    }
                    if (state.trackImage != null)
                    {
                        state.trackImage.color = Color.Lerp(StaminaTrackNormalColor, StaminaTrackGuardBreakColor, flash);
                    }
                    if (state.trackOutline != null)
                    {
                        state.trackOutline.effectColor = Color.Lerp(StaminaOutlineNormalColor, StaminaOutlineGuardBreakColor, flash);
                    }
                    state.pulseVisualDirty = true;
                }
                else if (state.pulseVisualDirty)
                {
                    ResetGuardBreakPulseVisuals(ref state);
                    state.pulseVisualDirty = false;
                }
            }
            else if (state.pulseVisualDirty)
            {
                ResetGuardBreakPulseVisuals(ref state);
                state.pulseVisualDirty = false;
            }
        }

        private static void ResetGuardBreakPulseVisuals(ref StaminaWingState state)
        {
            if (state.barRoot != null) state.barRoot.localScale = Vector3.one;
            if (state.trackImage != null) state.trackImage.color = StaminaTrackNormalColor;
            if (state.trackOutline != null) state.trackOutline.effectColor = StaminaOutlineNormalColor;
            UpdateStaminaWingTagText(ref state);
        }

        private void SyncUtilityAndPauseVisuals(bool force)
        {
            SpikeSimulationManager mgr = ResolveManager();
            if (mgr == null && !force) return;

            bool bgmMuted = mgr != null && mgr.PublicIsBgmMuted;
            bool sfxMuted = mgr != null && mgr.PublicIsSfxMuted;
            lastBgmMuted = bgmMuted;
            lastSfxMuted = sfxMuted;

            if (bgmQuickLabel != null)
            {
                bgmQuickLabel.text = bgmMuted
                    ? SpikeLocalization.Tr("NHẠC TẮT", "BGM OFF")
                    : SpikeLocalization.Tr("NHẠC BẬT", "BGM ON");
                bgmQuickLabel.color = bgmMuted ? SpikeMetaVisualFactory.Crimson : SpikeMetaVisualFactory.TextPrimary;
            }
            if (sfxQuickLabel != null)
            {
                sfxQuickLabel.text = sfxMuted
                    ? SpikeLocalization.Tr("ÂM TẮT", "SFX OFF")
                    : SpikeLocalization.Tr("ÂM BẬT", "SFX ON");
                sfxQuickLabel.color = sfxMuted ? SpikeMetaVisualFactory.Crimson : SpikeMetaVisualFactory.TextPrimary;
            }
            if (mgr != null && pauseModalRoot != null && pauseModalRoot.gameObject.activeSelf)
            {
                SyncPauseMixerControls(mgr);
                SyncPauseActionButtons();
            }
        }

        private void CachePauseRestartVisualsIfNeeded()
        {
            if (pauseRestartVisualsCached || pauseRestartBtn == null) return;
            pauseRestartVisualsCached = true;
            cachedPauseRestartBg = pauseRestartBtn.targetGraphic as Image ?? pauseRestartBtn.GetComponent<Image>();
            cachedPauseRestartLabel = pauseRestartBtn.GetComponentInChildren<Text>(true);
            if (cachedPauseRestartBg != null) defaultPauseRestartBgColor = cachedPauseRestartBg.color;
            if (cachedPauseRestartLabel != null) defaultPauseRestartLabelColor = cachedPauseRestartLabel.color;
        }

        private void SyncPauseActionButtons()
        {
            bool lockRestartForPvp = IsActivePvpMatch;
            if (pauseInteractiveTutorialBtn != null)
            {
                pauseInteractiveTutorialBtn.interactable = !lockRestartForPvp;
                if (pauseInteractiveTutorialBtnBg != null)
                {
                    pauseInteractiveTutorialBtnBg.color = lockRestartForPvp
                        ? SpikeMetaVisualFactory.DisabledSurface
                        : new Color(0.085f, 0.098f, 0.122f, 0.96f);
                }
                if (pauseInteractiveTutorialBtnLabel != null)
                {
                    pauseInteractiveTutorialBtnLabel.color = lockRestartForPvp
                        ? SpikeMetaVisualFactory.TextMuted
                        : SpikeMetaVisualFactory.Gold;
                }
            }

            if (pauseRestartBtn == null) return;
            CachePauseRestartVisualsIfNeeded();

            pauseRestartBtn.interactable = !lockRestartForPvp;

            if (cachedPauseRestartBg != null)
            {
                cachedPauseRestartBg.color = lockRestartForPvp
                    ? SpikeMetaVisualFactory.DisabledSurface
                    : defaultPauseRestartBgColor;
            }

            if (cachedPauseRestartLabel != null)
            {
                cachedPauseRestartLabel.text = lockRestartForPvp
                    ? SpikeLocalization.Tr("KHÓA CHƠI LẠI (PvP)", LockedPvpRestartLabel)
                    : SpikeLocalization.Tr("↻  CHƠI LẠI", DefaultPauseRestartLabel);
                cachedPauseRestartLabel.color = lockRestartForPvp
                    ? SpikeMetaVisualFactory.TextMuted
                    : defaultPauseRestartLabelColor;
            }
        }

        private void SyncPauseMixerControls(SpikeSimulationManager mgr)
        {
            if (mgr == null) return;
            isSyncingPauseSliders = true;
            try
            {
                float bgmVol = mgr.PublicBgmVolume;
                float sfxVol = mgr.PublicSfxVolume;
                bool bgmMuted = mgr.PublicIsBgmMuted;
                bool sfxMuted = mgr.PublicIsSfxMuted;

                SpikeSharedModalsPresenter.NormalizeAudioSliderHandle(pauseBgmSlider);
                SpikeSharedModalsPresenter.NormalizeAudioSliderHandle(pauseSfxSlider);
                if (pauseBgmSlider != null) pauseBgmSlider.SetValueWithoutNotify(bgmVol);
                if (pauseSfxSlider != null) pauseSfxSlider.SetValueWithoutNotify(sfxVol);
                if (pauseBgmPctText != null) pauseBgmPctText.text = $"{Mathf.RoundToInt((bgmMuted ? 0f : bgmVol) * 100f)}%";
                if (pauseSfxPctText != null) pauseSfxPctText.text = $"{Mathf.RoundToInt((sfxMuted ? 0f : sfxVol) * 100f)}%";
                if (pauseBgmFill != null) pauseBgmFill.color = bgmMuted ? SpikeMetaVisualFactory.TextMuted : SpikeMetaVisualFactory.Gold;
                if (pauseSfxFill != null) pauseSfxFill.color = sfxMuted ? SpikeMetaVisualFactory.TextMuted : SpikeMetaVisualFactory.Gold;
                if (pauseBgmMuteLabel != null)
                {
                    pauseBgmMuteLabel.text = bgmMuted ? SpikeLocalization.Tr("TẮT", "OFF") : SpikeLocalization.Tr("BẬT", "ON");
                    pauseBgmMuteLabel.color = bgmMuted ? ReadableRivalCrimson : SpikeMetaVisualFactory.Emerald;
                }
                if (pauseSfxMuteLabel != null)
                {
                    pauseSfxMuteLabel.text = sfxMuted ? SpikeLocalization.Tr("TẮT", "OFF") : SpikeLocalization.Tr("BẬT", "ON");
                    pauseSfxMuteLabel.color = sfxMuted ? ReadableRivalCrimson : SpikeMetaVisualFactory.Emerald;
                }
            }
            finally
            {
                isSyncingPauseSliders = false;
            }
        }

        private void EnsurePauseSpikeAssistCheckboxRow()
        {
            if (pauseModalRoot == null) return;
            if (pauseSpikeAssistToggleBtn != null && pauseSpikeAssistRowRoot != null) return;

            Transform existing = SpikeSharedModalsPresenter.FindDescendantByName(
                pauseModalRoot,
                SpikeSharedModalsPresenter.SpikeAssistRowObjectName);
            if (existing != null)
            {
                pauseSpikeAssistRowRoot = existing as RectTransform;
                pauseSpikeAssistToggleBtn = existing.GetComponent<Button>();
                pauseSpikeAssistRowBg = existing.GetComponent<Image>();
                Transform boxTr = existing.Find("CheckboxSquare");
                if (boxTr != null)
                {
                    pauseSpikeAssistBoxBorder = boxTr.GetComponent<Image>();
                    Transform fillTr = boxTr.Find("CheckboxFill");
                    if (fillTr != null) pauseSpikeAssistBoxFill = fillTr.GetComponent<Image>();
                    Transform tickTr = boxTr.Find("CheckboxTick");
                    if (tickTr != null) pauseSpikeAssistTickText = tickTr.GetComponent<Text>();
                }
                Transform stTr = existing.Find("StateLabel");
                if (stTr != null) pauseSpikeAssistStateText = stTr.GetComponent<Text>();
                if (pauseSpikeAssistToggleBtn != null)
                {
                    pauseSpikeAssistToggleBtn.onClick.RemoveListener(OnClickTogglePauseSpikeAssist);
                    pauseSpikeAssistToggleBtn.onClick.AddListener(OnClickTogglePauseSpikeAssist);
                }
                SyncPauseSpikeAssistVisual();
                return;
            }

            RectTransform refAbove = pauseSfxSlider != null
                ? pauseSfxSlider.transform as RectTransform
                : (pauseBgmSlider != null ? pauseBgmSlider.transform as RectTransform : null);
            RectTransform refBelow = pauseResumeBtn != null
                ? pauseResumeBtn.transform as RectTransform
                : (pauseRestartBtn != null ? pauseRestartBtn.transform as RectTransform : null);
            RectTransform cardRt = SpikeSharedModalsPresenter.ResolveModalCardRect(pauseModalRoot, refAbove);
            Font font = pauseBgmPctText != null && pauseBgmPctText.font != null
                ? pauseBgmPctText.font
                : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            VerticalLayoutGroup vlg = refAbove != null ? refAbove.GetComponentInParent<VerticalLayoutGroup>() : null;
            if (vlg != null && !vlg.transform.IsChildOf(pauseModalRoot))
            {
                vlg = null;
            }

            if (vlg != null)
            {
                RectTransform vlgRt = vlg.transform as RectTransform;
                RectTransform sfxItem = SpikeSharedModalsPresenter.FindDirectChildContaining(vlgRt, refAbove);
                if (cardRt != null && cardRt != pauseModalRoot)
                {
                    cardRt.sizeDelta = new Vector2(cardRt.sizeDelta.x, cardRt.sizeDelta.y + 46f + Mathf.Max(8f, vlg.spacing));
                }
                pauseSpikeAssistRowRoot = SpikeSharedModalsPresenter.BuildCheckboxRowWidgets(
                    SpikeSharedModalsPresenter.SpikeAssistRowObjectName,
                    vlgRt,
                    font,
                    OnClickTogglePauseSpikeAssist,
                    out pauseSpikeAssistToggleBtn,
                    out pauseSpikeAssistRowBg,
                    out pauseSpikeAssistBoxBorder,
                    out pauseSpikeAssistBoxFill,
                    out pauseSpikeAssistTickText,
                    out pauseSpikeAssistStateText);
                pauseSpikeAssistRowRoot.sizeDelta = new Vector2(sfxItem != null ? sfxItem.sizeDelta.x : 0f, 46f);
                LayoutElement le = pauseSpikeAssistRowRoot.gameObject.AddComponent<LayoutElement>();
                le.minHeight = 46f;
                le.preferredHeight = 46f;
                if (sfxItem != null)
                {
                    pauseSpikeAssistRowRoot.SetSiblingIndex(sfxItem.GetSiblingIndex() + 1);
                }
            }
            else if (cardRt != null && cardRt != pauseModalRoot && refAbove != null)
            {
                SpikeSharedModalsPresenter.OpenVerticalSlotAndPlaceRow(
                    cardRt,
                    refAbove,
                    refBelow,
                    56f,
                    46f,
                    SpikeSharedModalsPresenter.SpikeAssistRowObjectName,
                    font,
                    OnClickTogglePauseSpikeAssist,
                    out pauseSpikeAssistRowRoot,
                    out pauseSpikeAssistToggleBtn,
                    out pauseSpikeAssistRowBg,
                    out pauseSpikeAssistBoxBorder,
                    out pauseSpikeAssistBoxFill,
                    out pauseSpikeAssistTickText,
                    out pauseSpikeAssistStateText);
            }

            SyncPauseSpikeAssistVisual();
        }

        private void SyncPauseSpikeAssistVisual()
        {
            if (pauseSpikeAssistTitleLabel == null && pauseSpikeAssistRowRoot != null)
            {
                Transform lblTr = pauseSpikeAssistRowRoot.Find("Label_SpikeAssist");
                if (lblTr != null) pauseSpikeAssistTitleLabel = lblTr.GetComponent<Text>();
            }
            if (pauseSpikeAssistTitleLabel != null)
            {
                pauseSpikeAssistTitleLabel.text = SpikeLocalization.SpikeAssistFieldLabel;
            }
            SpikeSettingsData cfg = SpikeSettingsService.Instance.Current;
            bool enabled = cfg == null || cfg.enableSpikeAssist;
            SpikeSharedModalsPresenter.ApplySpikeAssistCheckboxVisual(
                pauseSpikeAssistRowBg,
                pauseSpikeAssistBoxBorder,
                pauseSpikeAssistBoxFill,
                pauseSpikeAssistTickText,
                pauseSpikeAssistStateText,
                enabled);
        }

        public void OnClickTogglePauseSpikeAssist()
        {
            SpikeSettingsData cfg = SpikeSettingsService.Instance.Current;
            bool next = !(cfg == null || cfg.enableSpikeAssist);
            SpikeSettingsService.Instance.SetSpikeAssistEnabled(next, autoSave: true);
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            SyncPauseSpikeAssistVisual();
        }

        private void EnsurePauseLanguageRow()
        {
            if (pauseModalRoot == null) return;
            if (pauseLanguageToggleBtn != null && pauseLanguageRowRoot != null) return;

            Transform existing = SpikeSharedModalsPresenter.FindDescendantByName(
                pauseModalRoot,
                SpikeSharedModalsPresenter.LanguageRowObjectName);
            if (existing != null)
            {
                pauseLanguageRowRoot = existing as RectTransform;
                Transform lblTr = existing.Find("Label_Language");
                if (lblTr != null) pauseLanguageLabelText = lblTr.GetComponent<Text>();
                Transform btnTr = existing.Find("Btn_LanguageToggle");
                if (btnTr != null)
                {
                    pauseLanguageToggleBtn = btnTr.GetComponent<Button>();
                    pauseLanguageToggleBtnBg = btnTr.GetComponent<Image>();
                    Transform valTr = btnTr.Find("LanguageValueText");
                    if (valTr != null) pauseLanguageValueText = valTr.GetComponent<Text>();
                }
                if (pauseLanguageToggleBtn != null)
                {
                    pauseLanguageToggleBtn.onClick.RemoveListener(OnClickTogglePauseLanguage);
                    pauseLanguageToggleBtn.onClick.AddListener(OnClickTogglePauseLanguage);
                }
                SyncPauseLanguageVisual();
                return;
            }

            RectTransform refAbove = pauseSpikeAssistRowRoot != null
                ? pauseSpikeAssistRowRoot
                : (pauseSfxSlider != null
                    ? pauseSfxSlider.transform as RectTransform
                    : (pauseBgmSlider != null ? pauseBgmSlider.transform as RectTransform : null));
            RectTransform refBelow = pauseResumeBtn != null
                ? pauseResumeBtn.transform as RectTransform
                : (pauseRestartBtn != null ? pauseRestartBtn.transform as RectTransform : null);
            RectTransform cardRt = SpikeSharedModalsPresenter.ResolveModalCardRect(pauseModalRoot, refAbove);
            Font font = pauseBgmPctText != null && pauseBgmPctText.font != null
                ? pauseBgmPctText.font
                : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            const float PauseLangRowHeight = 46f;
            const float PauseLangButtonWidth = 264f;

            VerticalLayoutGroup vlg = refAbove != null ? refAbove.GetComponentInParent<VerticalLayoutGroup>() : null;
            if (vlg != null && !vlg.transform.IsChildOf(pauseModalRoot))
            {
                vlg = null;
            }

            if (vlg != null)
            {
                RectTransform vlgRt = vlg.transform as RectTransform;
                RectTransform aboveItem = SpikeSharedModalsPresenter.FindDirectChildContaining(vlgRt, refAbove);
                if (cardRt != null && cardRt != pauseModalRoot)
                {
                    cardRt.sizeDelta = new Vector2(cardRt.sizeDelta.x, cardRt.sizeDelta.y + PauseLangRowHeight + Mathf.Max(8f, vlg.spacing));
                }
                pauseLanguageRowRoot = SpikeSharedModalsPresenter.BuildLanguageRowWidgets(
                    SpikeSharedModalsPresenter.LanguageRowObjectName,
                    vlgRt,
                    font,
                    PauseLangButtonWidth,
                    PauseLangRowHeight,
                    OnClickTogglePauseLanguage,
                    out pauseLanguageToggleBtn,
                    out pauseLanguageToggleBtnBg,
                    out pauseLanguageLabelText,
                    out pauseLanguageValueText);
                pauseLanguageRowRoot.sizeDelta = new Vector2(aboveItem != null ? aboveItem.sizeDelta.x : 0f, PauseLangRowHeight);
                LayoutElement le = pauseLanguageRowRoot.gameObject.AddComponent<LayoutElement>();
                le.minHeight = PauseLangRowHeight;
                le.preferredHeight = PauseLangRowHeight;
                if (aboveItem != null)
                {
                    pauseLanguageRowRoot.SetSiblingIndex(aboveItem.GetSiblingIndex() + 1);
                }
            }
            else if (cardRt != null && cardRt != pauseModalRoot && refAbove != null)
            {
                SpikeSharedModalsPresenter.OpenVerticalSlotAndPlaceLanguageRow(
                    cardRt,
                    refAbove,
                    refBelow,
                    56f,
                    PauseLangRowHeight,
                    PauseLangButtonWidth,
                    SpikeSharedModalsPresenter.LanguageRowObjectName,
                    font,
                    OnClickTogglePauseLanguage,
                    out pauseLanguageRowRoot,
                    out pauseLanguageToggleBtn,
                    out pauseLanguageToggleBtnBg,
                    out pauseLanguageLabelText,
                    out pauseLanguageValueText);
            }

            SyncPauseLanguageVisual();
        }

        private void SyncPauseLanguageVisual()
        {
            if (pauseLanguageLabelText != null)
            {
                pauseLanguageLabelText.text = SpikeLocalization.LanguageFieldLabel;
            }
            SpikeSharedModalsPresenter.ApplyLanguageToggleVisual(
                pauseLanguageToggleBtnBg,
                pauseLanguageValueText,
                SpikeLocalization.CurrentLanguageCode);
        }

        public void OnClickTogglePauseLanguage()
        {
            SpikeSettingsService.Instance.ToggleLanguage(autoSave: true);
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            SyncPauseLanguageVisual();
            RefreshLocalizedPauseAndResultButtons();
        }

        private void RefreshLocalizedPauseAndResultButtons()
        {
            if (pauseBtnLabel != null)
            {
                pauseBtnLabel.fontSize = 26;
                pauseBtnLabel.text = wasPausedLastFrame ? "✕" : "II";
            }
            SetButtonChildLabel(exhibitionReplayBtn, SpikeLocalization.Tr("CHƠI LẠI", "REMATCH"));
            SetButtonChildLabel(pauseResumeBtn, SpikeLocalization.Tr("TIẾP TỤC", "RESUME"));
            SetButtonChildLabel(pauseGuideBtn, SpikeLocalization.Tr("?  HƯỚNG DẪN", "?  CONTROLS"));
            SetButtonChildLabel(pauseCustomHudBtn, SpikeLocalization.Tr("TÙY CHỈNH NÚT", "CUSTOM HUD"));
            SetButtonChildLabel(pauseMainMenuBtn, SpikeLocalization.Tr("TRANG CHỦ", "MAIN MENU"));

            SetButtonChildLabel(pveVictoryMenuBtn, SpikeLocalization.Tr("TRANG CHỦ", "MAIN MENU"));
            SetButtonChildLabel(pveVictoryRetryBtn, SpikeLocalization.Tr("CHƠI LẠI", "RETRY"));
            SetButtonChildLabel(pveDefeatMenuBtn, SpikeLocalization.Tr("TRANG CHỦ", "MAIN MENU"));
            SetButtonChildLabel(pveDefeatUpgradeBtn, SpikeLocalization.Tr("NÂNG CẤP", "UPGRADE"));
            SetButtonChildLabel(pveDefeatRetryBtn, SpikeLocalization.Tr("THỬ LẠI", "RETRY"));
            SetButtonChildLabel(pvpMenuBtn, SpikeLocalization.Tr("TRANG CHỦ", "MAIN MENU"));
            SetButtonChildLabel(pvpLobbyBtn, SpikeLocalization.Tr("ĐẤU TRƯỜNG", "ARENA LOBBY"));

            SyncModalHeaderBannerText(pveVictoryRoot, "VICTORY", "CHIẾN THẮNG", SpikeLocalization.Tr("CHIẾN THẮNG", "VICTORY"));
            SyncModalHeaderBannerText(pveDefeatRoot, "DEFEAT", "THẤT BẠI", SpikeLocalization.Tr("THẤT BẠI", "DEFEAT"));
            SyncModalHeaderBannerText(pauseModalRoot, "PAUSED", "TẠM DỪNG", SpikeLocalization.Tr("TẠM DỪNG", "PAUSED"));
            SyncModalHeaderBannerText(pauseModalRoot, "BGM", "NHẠC NỀN", SpikeLocalization.Tr("NHẠC NỀN", "BGM"));
            SyncModalHeaderBannerText(pauseModalRoot, "SFX", "HIỆU ỨNG ÂM", SpikeLocalization.Tr("HIỆU ỨNG ÂM", "SFX"));
        }

        private static void SetButtonChildLabel(Button btn, string text)
        {
            if (btn == null) return;
            Text lbl = btn.GetComponentInChildren<Text>(true);
            if (lbl != null)
            {
                lbl.text = text;
            }
        }

        private void SyncModalHeaderBannerText(RectTransform modalRoot, string enToken, string viToken, string localizedText)
        {
            if (modalRoot == null) return;
            Text[] texts = modalRoot.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                Text candidate = texts[i];
                if (candidate == null ||
                    ReferenceEquals(candidate, pveVictoryStageText) ||
                    ReferenceEquals(candidate, pveDefeatStageText) ||
                    ReferenceEquals(candidate, pvpTitleText))
                {
                    continue;
                }

                string clean = (candidate.text ?? string.Empty).Trim();
                if (string.Equals(clean, enToken, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(clean, viToken, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(clean, enToken + "!", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(clean, viToken + "!", StringComparison.OrdinalIgnoreCase))
                {
                    candidate.text = localizedText;
                    break;
                }
            }
        }

        private void RefreshActiveMatchResultLocalization()
        {
            SpikeMetaDataService svc = SpikeMetaDataService.Instance;
            if (pvpSettlementRoot != null && pvpSettlementRoot.gameObject.activeSelf && SpikeMetaSession.LastPvPSettlement != null)
            {
                BindAndShowPvPSettlement(SpikeMetaSession.LastPvPSettlement);
            }
            else if (pveVictoryRoot != null && pveVictoryRoot.gameObject.activeSelf && SpikeMetaSession.LastPvESettlement != null)
            {
                BindAndShowPvEVictory(svc, SpikeMetaSession.LastPvESettlement);
            }
            else if (pveDefeatRoot != null && pveDefeatRoot.gameObject.activeSelf && SpikeMetaSession.LastPvESettlement != null)
            {
                BindAndShowPvEDefeat(svc, SpikeMetaSession.LastPvESettlement);
            }
        }

        private void HideLegacyPauseInteractiveTutorialButtonIfPresent()
        {
            if (pauseInteractiveTutorialBtnRoot != null && pauseInteractiveTutorialBtnRoot.gameObject.activeSelf)
            {
                pauseInteractiveTutorialBtnRoot.gameObject.SetActive(false);
            }
            if (pauseInteractiveTutorialBtn != null && pauseInteractiveTutorialBtn.gameObject.activeSelf)
            {
                pauseInteractiveTutorialBtn.gameObject.SetActive(false);
            }
            if (pauseModalRoot != null)
            {
                Transform existing = SpikeSharedModalsPresenter.FindDescendantByName(
                    pauseModalRoot,
                    PauseInteractiveTutorialButtonName);
                if (existing != null && existing.gameObject.activeSelf)
                {
                    existing.gameObject.SetActive(false);
                }
            }
        }

        private void EnsurePauseInteractiveTutorialButton()
        {
            if (pauseModalRoot == null) return;
            if (pauseInteractiveTutorialBtn != null && pauseInteractiveTutorialBtnRoot != null) return;

            Transform existing = SpikeSharedModalsPresenter.FindDescendantByName(
                pauseModalRoot,
                PauseInteractiveTutorialButtonName);
            if (existing != null)
            {
                pauseInteractiveTutorialBtnRoot = existing as RectTransform;
                pauseInteractiveTutorialBtn = existing.GetComponent<Button>();
                pauseInteractiveTutorialBtnBg = existing.GetComponent<Image>();
                pauseInteractiveTutorialBtnLabel = existing.GetComponentInChildren<Text>(true);
                if (pauseInteractiveTutorialBtn != null)
                {
                    pauseInteractiveTutorialBtn.onClick.RemoveListener(OnClickStartInteractiveTutorialFromPause);
                    pauseInteractiveTutorialBtn.onClick.AddListener(OnClickStartInteractiveTutorialFromPause);
                }
                return;
            }

            RectTransform guideRt = pauseGuideBtn != null
                ? pauseGuideBtn.transform as RectTransform
                : (pauseResumeBtn != null ? pauseResumeBtn.transform as RectTransform : null);
            if (guideRt == null) return;

            RectTransform cardRt = SpikeSharedModalsPresenter.ResolveModalCardRect(pauseModalRoot, guideRt);
            Font font = pauseBgmPctText != null && pauseBgmPctText.font != null
                ? pauseBgmPctText.font
                : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            VerticalLayoutGroup vlg = guideRt.GetComponentInParent<VerticalLayoutGroup>();
            if (vlg != null && !vlg.transform.IsChildOf(pauseModalRoot))
            {
                vlg = null;
            }

            const float BtnHeight = 48f;
            if (vlg != null)
            {
                RectTransform vlgRt = vlg.transform as RectTransform;
                RectTransform guideItem = SpikeSharedModalsPresenter.FindDirectChildContaining(vlgRt, guideRt);
                if (cardRt != null && cardRt != pauseModalRoot)
                {
                    cardRt.sizeDelta = new Vector2(cardRt.sizeDelta.x, cardRt.sizeDelta.y + BtnHeight + Mathf.Max(8f, vlg.spacing));
                }
                pauseInteractiveTutorialBtnRoot = BuildPauseInteractiveTutorialButtonWidgets(
                    vlgRt,
                    font,
                    out pauseInteractiveTutorialBtn,
                    out pauseInteractiveTutorialBtnBg,
                    out pauseInteractiveTutorialBtnLabel);
                pauseInteractiveTutorialBtnRoot.sizeDelta = new Vector2(guideItem != null ? guideItem.sizeDelta.x : 0f, BtnHeight);
                LayoutElement le = pauseInteractiveTutorialBtnRoot.gameObject.AddComponent<LayoutElement>();
                le.minHeight = BtnHeight;
                le.preferredHeight = BtnHeight;
                if (guideItem != null)
                {
                    pauseInteractiveTutorialBtnRoot.SetSiblingIndex(guideItem.GetSiblingIndex() + 1);
                }
            }
            else if (cardRt != null && cardRt != pauseModalRoot)
            {
                RectTransform belowRef = ResolveNextPauseButtonRowBelow(cardRt, guideRt);
                const float ExtraCardH = 58f;
                float oldCardH = cardRt.rect.height > 1f ? cardRt.rect.height : Mathf.Max(260f, cardRt.sizeDelta.y);
                RectTransform aboveItem = SpikeSharedModalsPresenter.FindDirectChildContaining(cardRt, guideRt);
                RectTransform belowItem = belowRef != null ? SpikeSharedModalsPresenter.FindDirectChildContaining(cardRt, belowRef) : null;

                float aboveCenterOld = aboveItem != null ? ComputeLocalCenterY(cardRt, aboveItem, oldCardH) : 0f;
                float aboveH = aboveItem != null && aboveItem.rect.height > 1f ? aboveItem.rect.height : (aboveItem != null && aboveItem.sizeDelta.y > 1f ? aboveItem.sizeDelta.y : 52f);
                float belowCenterOld = belowItem != null ? ComputeLocalCenterY(cardRt, belowItem, oldCardH) : (-oldCardH * 0.5f + 56f);
                float belowH = belowItem != null && belowItem.rect.height > 1f ? belowItem.rect.height : (belowItem != null && belowItem.sizeDelta.y > 1f ? belowItem.sizeDelta.y : 52f);

                int childCount = cardRt.childCount;
                var children = new RectTransform[childCount];
                var oldCenters = new float[childCount];
                for (int i = 0; i < childCount; i++)
                {
                    RectTransform ch = cardRt.GetChild(i) as RectTransform;
                    children[i] = ch;
                    oldCenters[i] = ch != null ? ComputeLocalCenterY(cardRt, ch, oldCardH) : 0f;
                }

                cardRt.sizeDelta = new Vector2(cardRt.sizeDelta.x, cardRt.sizeDelta.y + ExtraCardH);
                float halfShift = ExtraCardH * 0.5f;
                float splitY = aboveCenterOld - 16f;

                for (int i = 0; i < childCount; i++)
                {
                    RectTransform ch = children[i];
                    if (ch == null) continue;
                    if (ch.anchorMin.y <= 0.05f && ch.anchorMax.y >= 0.95f) continue;

                    float anchorMidY = (ch.anchorMin.y + ch.anchorMax.y) * 0.5f;
                    bool isTopAnchored = anchorMidY >= 0.80f;
                    bool isBottomAnchored = anchorMidY <= 0.20f;
                    if (!isTopAnchored && !isBottomAnchored)
                    {
                        float delta = oldCenters[i] >= splitY ? halfShift : -halfShift;
                        ch.anchoredPosition = new Vector2(ch.anchoredPosition.x, ch.anchoredPosition.y + delta);
                    }
                }

                float newAboveBottom = (aboveCenterOld + halfShift) - aboveH * 0.5f;
                float newBelowTop = (belowCenterOld - halfShift) + belowH * 0.5f;
                float desiredCenterY = (newAboveBottom + newBelowTop) * 0.5f;

                pauseInteractiveTutorialBtnRoot = BuildPauseInteractiveTutorialButtonWidgets(
                    cardRt,
                    font,
                    out pauseInteractiveTutorialBtn,
                    out pauseInteractiveTutorialBtnBg,
                    out pauseInteractiveTutorialBtnLabel);
                pauseInteractiveTutorialBtnRoot.anchorMin = new Vector2(0f, 0.5f);
                pauseInteractiveTutorialBtnRoot.anchorMax = new Vector2(1f, 0.5f);
                pauseInteractiveTutorialBtnRoot.pivot = new Vector2(0.5f, 0.5f);
                pauseInteractiveTutorialBtnRoot.offsetMin = new Vector2(32f, desiredCenterY - BtnHeight * 0.5f);
                pauseInteractiveTutorialBtnRoot.offsetMax = new Vector2(-32f, desiredCenterY + BtnHeight * 0.5f);
            }
        }

        private RectTransform ResolveNextPauseButtonRowBelow(RectTransform cardRt, RectTransform guideRt)
        {
            float cardH = cardRt.rect.height > 1f ? cardRt.rect.height : Mathf.Max(260f, cardRt.sizeDelta.y);
            RectTransform guideItem = SpikeSharedModalsPresenter.FindDirectChildContaining(cardRt, guideRt);
            float guideY = guideItem != null ? ComputeLocalCenterY(cardRt, guideItem, cardH) : 0f;

            Button[] candidates = { pauseCustomHudBtn, pauseRestartBtn, pauseMainMenuBtn };
            RectTransform bestBelow = null;
            float bestY = float.NegativeInfinity;
            for (int i = 0; i < candidates.Length; i++)
            {
                if (candidates[i] == null) continue;
                RectTransform candRt = candidates[i].transform as RectTransform;
                RectTransform candItem = SpikeSharedModalsPresenter.FindDirectChildContaining(cardRt, candRt);
                if (candItem == null || candItem == guideItem) continue;
                float y = ComputeLocalCenterY(cardRt, candItem, cardH);
                if (y < guideY - 18f && y > bestY)
                {
                    bestY = y;
                    bestBelow = candRt;
                }
            }
            return bestBelow;
        }

        private static float ComputeLocalCenterY(RectTransform parent, RectTransform child, float parentHeight)
        {
            float anchorRefY = ((child.anchorMin.y + child.anchorMax.y) * 0.5f - parent.pivot.y) * parentHeight;
            float h = child.rect.height > 1f ? child.rect.height : (child.sizeDelta.y > 1f ? child.sizeDelta.y : 48f);
            float pivotToCenterY = (0.5f - child.pivot.y) * h;
            return anchorRefY + child.anchoredPosition.y + pivotToCenterY;
        }

        private RectTransform BuildPauseInteractiveTutorialButtonWidgets(
            Transform parent,
            Font font,
            out Button btn,
            out Image bg,
            out Text lbl)
        {
            var go = new GameObject(
                PauseInteractiveTutorialButtonName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(Outline),
                typeof(Button));
            go.layer = parent.gameObject.layer;
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);

            bg = go.GetComponent<Image>();
            bg.sprite = SpikeMetaVisualFactory.GetWhiteSprite();
            bg.color = new Color(0.085f, 0.098f, 0.122f, 0.96f);
            bg.raycastTarget = true;

            Outline outline = go.GetComponent<Outline>();
            outline.effectColor = SpikeMetaVisualFactory.Gold;
            outline.effectDistance = new Vector2(1.2f, -1.2f);

            btn = go.GetComponent<Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(OnClickStartInteractiveTutorialFromPause);

            var lblGo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            lblGo.layer = go.layer;
            RectTransform lblRt = lblGo.GetComponent<RectTransform>();
            lblRt.SetParent(rt, false);
            lblRt.anchorMin = Vector2.zero;
            lblRt.anchorMax = Vector2.one;
            lblRt.offsetMin = new Vector2(14f, 4f);
            lblRt.offsetMax = new Vector2(-14f, -4f);

            lbl = lblGo.GetComponent<Text>();
            lbl.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            lbl.fontStyle = FontStyle.Bold;
            lbl.fontSize = 20;
            lbl.resizeTextForBestFit = true;
            lbl.resizeTextMinSize = 14;
            lbl.resizeTextMaxSize = 20;
            lbl.alignment = TextAnchor.MiddleCenter;
            lbl.color = SpikeMetaVisualFactory.Gold;
            lbl.text = PauseInteractiveTutorialLabel;
            lbl.raycastTarget = false;

            return rt;
        }

        private void ClosePauseModalForLiveGameplay(SpikeSimulationManager mgr)
        {
            HidePvpForfeitConfirmInline();
            if (mgr != null && mgr.IsPaused)
            {
                mgr.SetPaused(false);
            }
            wasPausedLastFrame = false;
            if (pauseModalRoot != null && pauseModalRoot.gameObject.activeSelf)
            {
                pauseModalAnimator?.CancelCloseAndSnap();
                pauseModalRoot.gameObject.SetActive(false);
            }
            if (pauseBtnLabel != null)
            {
                pauseBtnLabel.text = "II";
            }
        }

        public void OnClickStartInteractiveTutorialFromPause()
        {
            if (IsActivePvpMatch)
            {
                SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Error);
                SyncPauseActionButtons();
                return;
            }

            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Primary);
            HideAllMatchResultPanels();
            SpikeSimulationManager mgr = ResolveManager();
            ClosePauseModalForLiveGameplay(mgr);
            mgr?.StartInteractiveTutorial(0);
            teamHeadersInitialized = false;
            RefreshTeamHeaders();
        }

        // =====================================================================
        // PERSISTENT INSPECTOR UNITYEVENTS — TOP BAR & PAUSE MENU
        // =====================================================================
        public void OnClickOpenGuide()
        {
            SpikeSimulationManager mgr = ResolveManager();
            if (IsInteractiveTutorialMode(mgr))
            {
                SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
                ClosePauseModalForLiveGameplay(mgr);
                return;
            }
            mgr?.OpenTutorial();
        }

        public void OnClickToggleBgmMute()
        {
            SpikeSimulationManager mgr = ResolveManager();
            if (mgr != null)
            {
                mgr.ToggleBgmMuted();
                SyncUtilityAndPauseVisuals(force: true);
            }
        }

        public void OnClickToggleSfxMute()
        {
            SpikeSimulationManager mgr = ResolveManager();
            if (mgr != null)
            {
                mgr.ToggleSfxMuted();
                SyncUtilityAndPauseVisuals(force: true);
            }
        }

        public void OnClickTogglePause()
        {
            ResolveManager()?.TogglePause();
        }

        public void OnPauseBgmSliderChanged(float val)
        {
            if (isSyncingPauseSliders) return;
            SpikeSimulationManager mgr = ResolveManager();
            if (mgr == null) return;
            mgr.SetBgmVolume(val);
            if (mgr.PublicIsBgmMuted && val > SliderUnmuteThreshold) mgr.SetBgmMuted(false);
            SyncPauseMixerControls(mgr);
        }

        public void OnPauseSfxSliderChanged(float val)
        {
            if (isSyncingPauseSliders) return;
            SpikeSimulationManager mgr = ResolveManager();
            if (mgr == null) return;
            mgr.SetSfxVolume(val);
            if (mgr.PublicIsSfxMuted && val > SliderUnmuteThreshold) mgr.SetSfxMuted(false);
            SyncPauseMixerControls(mgr);
        }

        public void OnClickResumeMatch()
        {
            ResolveManager()?.SetPaused(false);
        }

        public void OnClickOpenGuideFromPause()
        {
            SpikeSimulationManager mgr = ResolveManager();
            if (IsInteractiveTutorialMode(mgr))
            {
                SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
                ClosePauseModalForLiveGameplay(mgr);
                return;
            }
            mgr?.OpenTutorial();
        }

        public void OnClickOpenCustomHud()
        {
            ResolveManager()?.EnterCustomHudEditMode();
        }

        public void OnClickRestartMatch()
        {
            if (IsActivePvpMatch)
            {
                SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Error);
                SyncPauseActionButtons();
                return;
            }

            Network.FirebaseMatchLogReporter.NotifyActiveMatchTerminated("restart");
            SpikeSimulationManager mgr = ResolveManager();
            if (mgr != null)
            {
                HidePvpForfeitConfirmInline();
                HideAllMatchResultPanels();
                if (IsInteractiveTutorialMode(mgr))
                {
                    ClosePauseModalForLiveGameplay(mgr);
                    int tutIdx = SpikeMetaSession.ActiveTutorialStageIndex >= 0
                        ? SpikeMetaSession.ActiveTutorialStageIndex
                        : SpikeMetaSession.TutorialInitialStageIndex;
                    mgr.StartInteractiveTutorial(tutIdx);
                    return;
                }
                mgr.SetPaused(false);
                mgr.StartMatch();
            }
        }

        public void OnClickExitToMainMenu()
        {
            if (IsActivePvpMatch && !SpikeMetaSession.MatchSettled)
            {
                PromptPvpForfeitBeforeLeaving();
                return;
            }

            ExecuteExitToMainMenuImmediate();
        }

        public void OnClickConfirmPvpForfeitAndLeave()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Primary);
            HidePvpForfeitConfirmInline();
            ExecuteExitToMainMenuImmediate();
        }

        public void OnClickCancelPvpForfeit()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            MetaModalEntranceAnimator.CloseModal(pvpForfeitConfirmRoot, pvpForfeitConfirmAnimator);
        }

        private void ExecuteExitToMainMenuImmediate()
        {
            SpikeSimulationManager mgr = ResolveManager();
            HidePvpForfeitConfirmInline();
            HideAllMatchResultPanels();
            if (mgr != null)
            {
                mgr.ExitMatchToMainMenu();
            }
            else
            {
                SpikeMetaSession.ReturnToMainMenu(MetaReturnPanel.Home);
            }
        }

        private static string GetLocalizedForfeitDialogTitle() =>
            SpikeLocalization.Tr("BỎ CUỘC TRẬN ĐẤU?", PvpForfeitDialogTitle);

        private static string GetLocalizedForfeitBodyText() =>
            SpikeLocalization.Tr(
                "Rời trận lúc này sẽ mất toàn bộ Kim Cương đã đặt cược.",
                "Leaving now forfeits your staked Diamonds.");

        private static string GetLocalizedForfeitStayLabel() =>
            SpikeLocalization.Tr("Ở LẠI", PvpForfeitStayLabel);

        private static string GetLocalizedForfeitConfirmLabel() =>
            SpikeLocalization.Tr("BỎ CUỘC & RỜI", PvpForfeitConfirmLabel);

        private void PromptPvpForfeitBeforeLeaving()
        {
            SpikeSharedModalsPresenter shared = SpikeSharedModalsPresenter.Instance;
            if (shared != null && shared.ConfirmAcceptBtn != null)
            {
                if (shared.ConfirmCancelBtn != null)
                {
                    Text cancelLbl = shared.ConfirmCancelBtn.GetComponentInChildren<Text>(true);
                    if (cancelLbl != null) cancelLbl.text = GetLocalizedForfeitStayLabel();
                }
                SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Error);
                shared.ShowConfirmModal(
                    GetLocalizedForfeitDialogTitle(),
                    GetLocalizedForfeitBodyText(),
                    GetLocalizedForfeitConfirmLabel(),
                    ExecuteExitToMainMenuImmediate);
                return;
            }

            EnsurePvpForfeitConfirmInlineModal();
            if (pvpForfeitConfirmRoot == null)
            {
                ExecuteExitToMainMenuImmediate();
                return;
            }

            Transform cardTf = pvpForfeitConfirmRoot.Find("ForfeitConfirmCard");
            if (cardTf != null)
            {
                Transform titleTf = cardTf.Find("Title");
                if (titleTf != null && titleTf.TryGetComponent(out Text tTxt)) tTxt.text = GetLocalizedForfeitDialogTitle();
            }
            if (pvpForfeitBodyText != null)
            {
                pvpForfeitBodyText.text = GetLocalizedForfeitBodyText();
            }
            SetButtonChildLabel(pvpForfeitStayBtn, GetLocalizedForfeitStayLabel());
            SetButtonChildLabel(pvpForfeitConfirmBtn, GetLocalizedForfeitConfirmLabel());
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Error);
            pvpForfeitConfirmRoot.SetAsLastSibling();
            pvpForfeitConfirmRoot.gameObject.SetActive(true);
            pvpForfeitConfirmAnimator?.PlayEntrance();
        }

        private void HidePvpForfeitConfirmInline()
        {
            if (pvpForfeitConfirmRoot != null && pvpForfeitConfirmRoot.gameObject.activeSelf)
            {
                pvpForfeitConfirmAnimator?.CancelCloseAndSnap();
                pvpForfeitConfirmRoot.gameObject.SetActive(false);
            }
        }

        private void EnsurePvpForfeitConfirmInlineModal()
        {
            if (pvpForfeitConfirmRoot != null) return;
            Transform host = pauseModalRoot != null ? pauseModalRoot : transform as RectTransform ?? transform;
            if (host == null) return;

            pvpForfeitConfirmRoot = SpikeMetaVisualFactory.CreateStretchRect("Panel_PvpForfeitConfirm", host);
            Image dim = SpikeMetaVisualFactory.CreateImage(
                "Dim",
                pvpForfeitConfirmRoot,
                SpikeMetaVisualFactory.GetWhiteSprite(),
                PauseModalDimColor,
                raycastTarget: true);
            SpikeMetaVisualFactory.StretchFull(dim.rectTransform);

            Image card = SpikeMetaVisualFactory.CreateFramedPanel(
                "ForfeitConfirmCard",
                pvpForfeitConfirmRoot,
                SpikeMetaVisualFactory.PanelModal96,
                SpikeMetaVisualFactory.Crimson,
                out _);
            card.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            card.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            card.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            card.rectTransform.anchoredPosition = Vector2.zero;
            card.rectTransform.sizeDelta = PvpForfeitCardSize;
            pvpForfeitConfirmAnimator = MetaModalEntranceAnimator.Attach(card.rectTransform, Vector2.zero);

            Text titleTxt = SpikeMetaVisualFactory.CreateText(
                "Title",
                card.transform,
                GetLocalizedForfeitDialogTitle(),
                34,
                FontStyle.Bold,
                ReadableRivalCrimson,
                TextAnchor.MiddleCenter,
                exactSize: true);
            titleTxt.rectTransform.anchorMin = new Vector2(0f, 1f);
            titleTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            titleTxt.rectTransform.offsetMin = new Vector2(28f, -76f);
            titleTxt.rectTransform.offsetMax = new Vector2(-28f, -20f);

            pvpForfeitBodyText = SpikeMetaVisualFactory.CreateText(
                "Body",
                card.transform,
                GetLocalizedForfeitBodyText(),
                24,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TextPrimary,
                TextAnchor.MiddleCenter,
                exactSize: true);
            pvpForfeitBodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            pvpForfeitBodyText.verticalOverflow = VerticalWrapMode.Overflow;
            pvpForfeitBodyText.rectTransform.anchorMin = new Vector2(0f, 0f);
            pvpForfeitBodyText.rectTransform.anchorMax = new Vector2(1f, 1f);
            pvpForfeitBodyText.rectTransform.offsetMin = new Vector2(36f, 114f);
            pvpForfeitBodyText.rectTransform.offsetMax = new Vector2(-36f, -84f);

            pvpForfeitStayBtn = SpikeMetaVisualFactory.CreateStyledButton(
                "Btn_StayInMatch",
                card.transform,
                GetLocalizedForfeitStayLabel(),
                SpikeMetaVisualFactory.PanelCharcoalDeep,
                SpikeMetaVisualFactory.HairlineStrong,
                SpikeMetaVisualFactory.TextPrimary,
                24,
                out Image stayBg,
                out _,
                out Text stayLbl);
            stayBg.rectTransform.anchorMin = new Vector2(0f, 0f);
            stayBg.rectTransform.anchorMax = new Vector2(0f, 0f);
            stayBg.rectTransform.pivot = new Vector2(0f, 0f);
            stayBg.rectTransform.anchoredPosition = new Vector2(32f, 26f);
            stayBg.rectTransform.sizeDelta = new Vector2(284f, 68f);
            ConfigureButtonLabelBestFit(stayLbl, 16, 24);
            pvpForfeitStayBtn.onClick.AddListener(OnClickCancelPvpForfeit);

            pvpForfeitConfirmBtn = SpikeMetaVisualFactory.CreateStyledButton(
                "Btn_ConfirmForfeitLeave",
                card.transform,
                GetLocalizedForfeitConfirmLabel(),
                SpikeMetaVisualFactory.Crimson,
                ReadableRivalCrimson,
                SpikeMetaVisualFactory.TextPrimary,
                24,
                out Image leaveBg,
                out _,
                out Text leaveLbl);
            leaveBg.rectTransform.anchorMin = new Vector2(1f, 0f);
            leaveBg.rectTransform.anchorMax = new Vector2(1f, 0f);
            leaveBg.rectTransform.pivot = new Vector2(1f, 0f);
            leaveBg.rectTransform.anchoredPosition = new Vector2(-32f, 26f);
            leaveBg.rectTransform.sizeDelta = new Vector2(316f, 68f);
            ConfigureButtonLabelBestFit(leaveLbl, 16, 24);
            pvpForfeitConfirmBtn.onClick.AddListener(OnClickConfirmPvpForfeitAndLeave);

            pvpForfeitConfirmRoot.gameObject.SetActive(false);
        }

        private static void ConfigureButtonLabelBestFit(Text lbl, int minSize, int maxSize)
        {
            if (lbl == null) return;
            lbl.horizontalOverflow = HorizontalWrapMode.Wrap;
            lbl.verticalOverflow = VerticalWrapMode.Truncate;
            lbl.resizeTextForBestFit = true;
            lbl.resizeTextMinSize = minSize;
            lbl.resizeTextMaxSize = maxSize;
            SpikeMetaVisualFactory.StretchFull(lbl.rectTransform, 14f);
        }

        private static void NormalizeResultButtonTriplet(Button leftBtn, Button midBtn, Button rightBtn)
        {
            if (leftBtn == null || midBtn == null || rightBtn == null) return;
            RectTransform cardRt = leftBtn.transform.parent as RectTransform;
            if (cardRt == null) return;

            float cardW = cardRt.rect.width > 20f ? cardRt.rect.width : cardRt.sizeDelta.x;
            if (cardW <= 200f) return;

            const float sideMargin = 44f;
            const float gap = 22f;
            float btnW = Mathf.Floor((cardW - sideMargin * 2f - gap * 2f) / 3f);

            Button[] btns = { leftBtn, midBtn, rightBtn };
            for (int i = 0; i < 3; i++)
            {
                RectTransform rt = btns[i].GetComponent<RectTransform>();
                if (rt == null) continue;
                float btnH = rt.rect.height > 10f ? rt.rect.height : (rt.sizeDelta.y > 10f ? rt.sizeDelta.y : 72f);
                float bottomY = rt.anchorMin.y < 0.1f && rt.anchorMax.y < 0.1f
                    ? Mathf.Max(22f, rt.anchoredPosition.y - rt.pivot.y * btnH)
                    : 28f;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.zero;
                rt.pivot = Vector2.zero;
                rt.sizeDelta = new Vector2(btnW, btnH);
                rt.anchoredPosition = new Vector2(sideMargin + i * (btnW + gap), bottomY);

                Text lbl = btns[i].GetComponentInChildren<Text>(true);
                if (lbl != null)
                {
                    ConfigureButtonLabelBestFit(lbl, 17, Mathf.Clamp(lbl.fontSize, 22, 26));
                }
            }
        }

        // =====================================================================
        // MATCH RESULT PANELS (PvE Victory, PvE Defeat, PvP Settlement)
        // =====================================================================
        public void HideAllMatchResultPanels()
        {
            if (pveVictoryRoot != null) pveVictoryRoot.gameObject.SetActive(false);
            if (pveDefeatRoot != null) pveDefeatRoot.gameObject.SetActive(false);
            if (pvpSettlementRoot != null) pvpSettlementRoot.gameObject.SetActive(false);
        }

        public void ShowMatchResultForCurrentSession(SpikeSimulationManager manager)
        {
            activeSimManager = manager;
            HideAllMatchResultPanels();
            if (pauseModalRoot != null) pauseModalRoot.gameObject.SetActive(false);
            if (pointBannerRoot != null) pointBannerRoot.SetActive(false);

            SpikeMetaDataService svc = SpikeMetaDataService.Instance;
            svc.EnsureInitialized();

            bool wonMatch;
            if (SpikeMetaSession.Mode == MetaMatchMode.PvP && SpikeMetaSession.LastPvPSettlement != null)
            {
                PvPSettlementResult pvp = SpikeMetaSession.LastPvPSettlement;
                wonMatch = pvp.playerWon;
                BindAndShowPvPSettlement(pvp);
            }
            else
            {
                MatchSettlementResult pve = SpikeMetaSession.LastPvESettlement ?? new MatchSettlementResult
                {
                    stageId = SpikeMetaSession.StageId,
                    playerWon = false,
                    playerScore = 0,
                    opponentScore = SpikeMetaSession.TargetScore
                };
                wonMatch = pve.playerWon;
                activeCompletedStageId = pve.stageId;
                if (pve.playerWon) BindAndShowPvEVictory(svc, pve);
                else BindAndShowPvEDefeat(svc, pve);
            }

            SpikeMetaAudioController.PlaySfx(wonMatch ? MetaUiSfxKind.Victory : MetaUiSfxKind.Defeat);
        }

        private void BindAndShowPvEVictory(SpikeMetaDataService svc, MatchSettlementResult res)
        {
            if (pveVictoryRoot == null) return;
            teamHeadersInitialized = false;
            RefreshTeamHeaders();
            if (leftScoreText != null) leftScoreText.text = res.playerScore.ToString();
            if (rightScoreText != null) rightScoreText.text = res.opponentScore.ToString();
            if (rallyStatusText != null)
            {
                rallyStatusText.text = SpikeLocalization.IsEnglish
                    ? "<color=#63D297>VICTORY!</color>"
                    : "<color=#63D297>CHIẾN THẮNG!</color>";
            }
            RefreshLocalizedPauseAndResultButtons();
            bool isEn = SpikeLocalization.IsEnglish;
            StageBaseData stage = svc.BaseData.GetStage(res.stageId);
            if (pveVictoryStageText != null)
            {
                pveVictoryStageText.text = stage != null
                    ? $"{SpikeLocalization.StageLabel} {stage.stageNumber:00}  •  {SpikeLocalization.LocalizeStageTitle(stage).ToUpperInvariant()}"
                    : (IsInteractiveTutorialMode() ? SpikeLocalization.TutorialBadgeLabel : SpikeLocalization.Tr("TRẬN CHIẾN DỊCH PvE", "PvE CAMPAIGN MATCH"));
            }
            if (pveVictoryScoreText != null)
            {
                string pLoc = SpikeLocalization.LocalizeAthleteDisplayName(SpikeMetaSession.PlayerName);
                string oLoc = SpikeLocalization.LocalizeAthleteDisplayName(SpikeMetaSession.OpponentName);
                pveVictoryScoreText.text = $"{pLoc}   <color=#F0B64C>{res.playerScore}  :  {res.opponentScore}</color>   {oLoc}";
            }
            pveVictoryStars.SetStars(res.starsEarned);
            EnlargeMatchResultStarRow(pveVictoryStars);

            if (pveReward1ValueText != null)
            {
                pveReward1ValueText.text = isEn ? $"+{res.goldEarned} GOLD" : $"+{res.goldEarned} VÀNG";
            }
            if (pveReward2ValueText != null)
            {
                pveReward2ValueText.text = res.starsEarned >= 2
                    ? (isEn ? $"+{res.upgradeExpEarned} EXP (+{res.accountExpEarned} ACC)" : $"+{res.upgradeExpEarned} EXP (+{res.accountExpEarned} TK)")
                    : (isEn ? "LOCKED (LOSE <= 6)" : "KHÓA (THUA <= 6)");
            }
            if (pveReward3ValueText != null)
            {
                bool gotFirst = res.firstThreeStarDiamondEarned > 0;
                pveReward3ValueText.text = gotFirst
                    ? (isEn ? $"+{res.firstThreeStarDiamondEarned} DIAMOND [NEW!]" : $"+{res.firstThreeStarDiamondEarned} KIM CƯƠNG [MỚI!]")
                    : (res.starsEarned == 3
                        ? (isEn ? "3★ BONUS CLAIMED" : "ĐÃ NHẬN THƯỞNG 3★")
                        : (isEn ? "WIN 11-0 FOR +1 ◆" : "THẮNG 11-0 ĐỂ NHẬN +1 ◆"));
            }

            int curLv = svc.PlayerData.accountLevel;
            int curExp = svc.PlayerData.accountExp;
            int reqExp = Mathf.Max(1, svc.GetAccountExpRequiredForNextLevel());
            bool leveledUp = res.newAccountLevel > res.previousAccountLevel || res.accountLevelsGained > 0;
            if (leveledUp)
            {
                int gainedDiamonds = Mathf.Max(1, res.levelUpDiamondsEarned);
                SpikeSceneRouter.QueuePendingAccountLevelUp(res.newAccountLevel, gainedDiamonds);
                if (pveVictoryAccountText != null)
                {
                    pveVictoryAccountText.text = isEn
                        ? $"★ <color=#F0B64C>LEVEL UP! LV.{res.newAccountLevel} (+{gainedDiamonds} ◆)</color> ★   (LV.{res.previousAccountLevel} → LV.{res.newAccountLevel})"
                        : $"★ <color=#F0B64C>LÊN CẤP! CẤP {res.newAccountLevel} (+{gainedDiamonds} ◆)</color> ★   (CẤP {res.previousAccountLevel} → CẤP {res.newAccountLevel})";
                }
                if (pveVictoryAccountFill != null)
                {
                    pveVictoryAccountFill.rectTransform.anchorMax = new Vector2(1f, 1f);
                }
            }
            else
            {
                if (pveVictoryAccountText != null)
                {
                    pveVictoryAccountText.text = isEn
                        ? $"COACH ACCOUNT LV.{curLv}   •   {curExp} / {reqExp} EXP"
                        : $"TÀI KHOẢN HLV CẤP {curLv}   •   {curExp} / {reqExp} EXP";
                }
                if (pveVictoryAccountFill != null)
                {
                    pveVictoryAccountFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(curExp / (float)reqExp), 1f);
                }
            }
            if (pveVictoryNextLabel != null)
            {
                pveVictoryNextLabel.text = svc.BaseData.GetNextStage(res.stageId) != null
                    ? SpikeLocalization.Tr("MÀN TIẾP >", "NEXT STAGE >")
                    : SpikeLocalization.Tr("BẢN ĐỒ CHIẾN DỊCH", "CAMPAIGN MAP");
            }

            NormalizeResultButtonTriplet(pveVictoryMenuBtn, pveVictoryRetryBtn, pveVictoryNextBtn);
            pveVictoryRoot.SetAsLastSibling();
            pveVictoryRoot.gameObject.SetActive(true);
            pveVictoryAnimator?.PlayEntrance();

            CacheVictoryPolishTargetsIfNeeded();
            if (cachedVictoryTitleBannerRect != null)
            {
                NightTicketUiMotion.PlayOvershootPop(cachedVictoryTitleBannerRect, 0.80f, 1.14f, 0.26f);
            }

            int earnedStars = Mathf.Clamp(res.starsEarned, 0, 3);
            for (int i = 0; i < cachedVictoryStarRects.Length; i++)
            {
                RectTransform starRt = cachedVictoryStarRects[i];
                if (starRt == null) continue;
                if (i < earnedStars)
                {
                    NightTicketUiMotion.PlayStampScale(
                        starRt,
                        NightTicketUiMotion.StarRevealStartScale,
                        NightTicketUiMotion.StarRevealDipScale,
                        NightTicketUiMotion.StarRevealDuration,
                        delay: i * NightTicketUiMotion.StarRevealStagger,
                        playTickOnReveal: true,
                        scopeId: NightTicketUiMotion.VictoryStarsScopeId);
                }
                else
                {
                    starRt.localScale = Vector3.one;
                }
            }

            if (leveledUp)
            {
                if (pveVictoryAccountText != null)
                {
                    NightTicketUiMotion.PlayOvershootPop(pveVictoryAccountText.rectTransform, 0.82f, 1.18f, 0.28f, delay: 0.10f);
                }
                if (pveVictoryAccountFill != null)
                {
                    NightTicketUiMotion.TweenBarAnchorMaxX(pveVictoryAccountFill.rectTransform, 0.08f, 1f, 0.34f);
                }
            }
        }

        private void CacheVictoryPolishTargetsIfNeeded()
        {
            if (victoryPolishCached) return;
            victoryPolishCached = true;

            for (int i = 0; i < cachedVictoryStarRects.Length; i++)
            {
                cachedVictoryStarRects[i] = null;
            }

            object boxedStars = pveVictoryStars;
            FieldInfo[] fields = typeof(SerializedStarRow).GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            int filled = 0;
            for (int f = 0; f < fields.Length && filled < 3; f++)
            {
                object val = fields[f].GetValue(boxedStars);
                if (val is Image[] arr)
                {
                    for (int k = 0; k < arr.Length && filled < 3; k++)
                    {
                        if (arr[k] != null) cachedVictoryStarRects[filled++] = arr[k].rectTransform;
                    }
                }
                else if (val is Image singleImg && singleImg != null)
                {
                    cachedVictoryStarRects[filled++] = singleImg.rectTransform;
                }
            }

            cachedVictoryTitleBannerRect = null;
            if (pveVictoryRoot != null)
            {
                Text[] texts = pveVictoryRoot.GetComponentsInChildren<Text>(true);
                for (int i = 0; i < texts.Length; i++)
                {
                    string t = texts[i] != null ? texts[i].text : null;
                    if (!string.IsNullOrEmpty(t) &&
                        t.IndexOf("VICTORY", StringComparison.OrdinalIgnoreCase) >= 0 &&
                        !ReferenceEquals(texts[i], pveVictoryStageText))
                    {
                        cachedVictoryTitleBannerRect = texts[i].rectTransform;
                        break;
                    }
                }
            }
            if (cachedVictoryTitleBannerRect == null && pveVictoryStageText != null)
            {
                cachedVictoryTitleBannerRect = pveVictoryStageText.rectTransform;
            }
        }

        private void BindAndShowPvEDefeat(SpikeMetaDataService svc, MatchSettlementResult res)
        {
            if (pveDefeatRoot == null) return;
            teamHeadersInitialized = false;
            RefreshTeamHeaders();
            if (leftScoreText != null) leftScoreText.text = res.playerScore.ToString();
            if (rightScoreText != null) rightScoreText.text = res.opponentScore.ToString();
            if (rallyStatusText != null)
            {
                rallyStatusText.text = SpikeLocalization.IsEnglish
                    ? "<color=#E45858>FINISHED</color>"
                    : "<color=#E45858>KẾT THÚC</color>";
            }
            RefreshLocalizedPauseAndResultButtons();
            StageBaseData stage = svc.BaseData.GetStage(res.stageId);
            if (pveDefeatStageText != null)
            {
                pveDefeatStageText.text = stage != null
                    ? $"{SpikeLocalization.StageLabel} {stage.stageNumber:00}  •  {SpikeLocalization.LocalizeStageTitle(stage).ToUpperInvariant()}"
                    : (IsInteractiveTutorialMode() ? SpikeLocalization.TutorialBadgeLabel : SpikeLocalization.Tr("TRẬN CHIẾN DỊCH PvE", "PvE CAMPAIGN MATCH"));
            }
            if (pveDefeatScoreText != null)
            {
                string pLoc = SpikeLocalization.LocalizeAthleteDisplayName(SpikeMetaSession.PlayerName);
                string oLoc = SpikeLocalization.LocalizeAthleteDisplayName(SpikeMetaSession.OpponentName);
                pveDefeatScoreText.text = $"{pLoc}   <color=#E45858>{res.playerScore}  :  {res.opponentScore}</color>   {oLoc}";
            }
            pveDefeatStars.SetStars(0);
            EnlargeMatchResultStarRow(pveDefeatStars);
            EnsureDefeatModalVisualPolish();
            NormalizeResultButtonTriplet(pveDefeatMenuBtn, pveDefeatUpgradeBtn, pveDefeatRetryBtn);
            pveDefeatRoot.SetAsLastSibling();
            pveDefeatRoot.gameObject.SetActive(true);
            pveDefeatAnimator?.PlayEntrance();
        }

        private static void EnlargeMatchResultStarRow(SerializedStarRow row)
        {
            if (row.stars == null) return;
            for (int i = 0; i < row.stars.Length; i++)
            {
                Image st = row.stars[i];
                if (st == null) continue;
                RectTransform rt = st.rectTransform;
                rt.sizeDelta = new Vector2(42f, 42f);
                var le = st.GetComponent<LayoutElement>();
                if (le != null)
                {
                    le.minWidth = le.preferredWidth = 42f;
                    le.minHeight = le.preferredHeight = 42f;
                }
            }
            if (row.stars.Length > 0 && row.stars[0] != null)
            {
                var hlg = row.stars[0].transform.parent != null
                    ? row.stars[0].transform.parent.GetComponent<HorizontalLayoutGroup>()
                    : null;
                if (hlg != null && hlg.spacing < 16f)
                {
                    hlg.spacing = 18f;
                }
            }
        }

        private void EnsureDefeatModalVisualPolish()
        {
            if (pveDefeatRoot == null) return;
            Transform cardTf = pveDefeatRoot.Find("DefeatCard");
            RectTransform cardRt = cardTf as RectTransform;
            if (cardRt == null) return;

            // Raise DEFEAT title contrast from #CE4E3E (3.94:1) to #F06A5B (>= 5.3:1)
            Text[] texts = cardRt.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                string clean = (texts[i].text ?? string.Empty).Trim();
                if (string.Equals(clean, "DEFEAT", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(clean, "THẤT BẠI", StringComparison.OrdinalIgnoreCase))
                {
                    texts[i].color = ReadableRivalCrimson;
                }
            }

            // Fill empty middle space in DefeatCard with a clean tactical coach recovery plaque (UI-024)
            Transform tipTf = cardRt.Find("CoachTacticalTipBox");
            Text tipTxt;
            if (tipTf == null)
            {
                Image box = SpikeMetaVisualFactory.CreateFramedPanel(
                    "CoachTacticalTipBox",
                    cardRt,
                    new Color(0.055f, 0.067f, 0.086f, 0.90f),
                    SpikeMetaVisualFactory.HairlineGoldSubtle,
                    out _,
                    raycastTarget: false);
                box.rectTransform.anchorMin = new Vector2(0.06f, 0.25f);
                box.rectTransform.anchorMax = new Vector2(0.94f, 0.45f);
                box.rectTransform.offsetMin = Vector2.zero;
                box.rectTransform.offsetMax = Vector2.zero;

                tipTxt = SpikeMetaVisualFactory.CreateText(
                    "TipText",
                    box.transform,
                    string.Empty,
                    21,
                    FontStyle.Bold,
                    SpikeMetaVisualFactory.TextSecondary,
                    TextAnchor.MiddleCenter,
                    wrap: true,
                    exactSize: true);
                tipTxt.resizeTextForBestFit = true;
                tipTxt.resizeTextMinSize = 16;
                tipTxt.resizeTextMaxSize = 21;
                SpikeMetaVisualFactory.StretchFull(tipTxt.rectTransform, 14f);
            }
            else
            {
                tipTxt = tipTf.GetComponentInChildren<Text>(true);
            }

            if (tipTxt != null)
            {
                tipTxt.text = SpikeLocalization.Tr(
                    "<color=#F0B64C>GỢI Ý HLV:</color> Nâng cấp <color=#FCFAF5>CÔNG / NHẢY</color> hoặc dùng <color=#63D297>TRƯỢT</color> khi thể lực thấp để tránh đỡ hỏng bóng.",
                    "<color=#F0B64C>COACH TIP:</color> Upgrade <color=#FCFAF5>ATK / JMP</color> or use <color=#63D297>SLIDE</color> at low stamina to prevent shanks.");
            }
        }

        private void BindAndShowPvPSettlement(PvPSettlementResult pvp)
        {
            if (pvpSettlementRoot == null) return;
            teamHeadersInitialized = false;
            RefreshTeamHeaders();
            if (leftScoreText != null) leftScoreText.text = pvp.playerScore.ToString();
            if (rightScoreText != null) rightScoreText.text = pvp.opponentScore.ToString();
            if (rallyStatusText != null)
            {
                rallyStatusText.text = pvp.playerWon
                    ? (SpikeLocalization.IsEnglish ? "<color=#63D297>VICTORY!</color>" : "<color=#63D297>CHIẾN THẮNG!</color>")
                    : (SpikeLocalization.IsEnglish ? "<color=#E45858>FINISHED</color>" : "<color=#E45858>KẾT THÚC</color>");
            }
            RefreshLocalizedPauseAndResultButtons();
            bool isEn = SpikeLocalization.IsEnglish;
            string diaUnit = isEn ? "DIAMONDS" : "KIM CƯƠNG";
            bool won = pvp.playerWon;
            Color accent = won ? SpikeMetaVisualFactory.Emerald : ReadableRivalCrimson;

            if (pvpTopStripe != null) pvpTopStripe.color = accent;
            if (pvpTitleText != null)
            {
                pvpTitleText.text = won
                    ? SpikeLocalization.Tr("CHIẾN THẮNG ĐẤU TRƯỜNG", "ARENA VICTORY")
                    : SpikeLocalization.Tr("THẤT BẠI ĐẤU TRƯỜNG", "ARENA DEFEAT");
                pvpTitleText.color = accent;
            }
            if (pvpScoreText != null)
            {
                string pLoc = SpikeLocalization.LocalizeAthleteDisplayName(SpikeMetaSession.PlayerName);
                string oLoc = SpikeLocalization.LocalizeAthleteDisplayName(SpikeMetaSession.OpponentName);
                pvpScoreText.text = $"{pLoc}   <color=#F6F3EC>{pvp.playerScore}  :  {pvp.opponentScore}</color>   {oLoc}";
            }
            if (pvpStakeValueText != null) pvpStakeValueText.text = $"{pvp.stakeDiamonds:N0} {diaUnit}";
            if (pvpPotValueText != null) pvpPotValueText.text = $"{(pvp.stakeDiamonds * 2):N0} {diaUnit}";
            if (pvpNetLabelText != null) pvpNetLabelText.text = won ? SpikeLocalization.Tr("LÃI RÒNG", "NET GAIN") : SpikeLocalization.Tr("THUA CƯỢC", "NET LOSS");
            if (pvpNetValueText != null)
            {
                pvpNetValueText.text = won ? $"+{pvp.stakeDiamonds:N0} {diaUnit}" : $"-{pvp.stakeDiamonds:N0} {diaUnit}";
                pvpNetValueText.color = accent;
            }
            if (pvpBalanceValueText != null) pvpBalanceValueText.text = $"{pvp.remainingDiamonds:N0} {diaUnit}";

            bool canAfford = pvp.remainingDiamonds >= pvp.stakeDiamonds;
            if (pvpRematchBtn != null) pvpRematchBtn.interactable = canAfford;
            if (pvpRematchLabel != null)
            {
                if (canAfford)
                {
                    SpikeMetaVisualFactory.BindTextWithInlineDiamond(
                        pvpRematchLabel,
                        isEn ? $"REMATCH ({pvp.stakeDiamonds:N0}" : $"TÁI ĐẤU ({pvp.stakeDiamonds:N0}",
                        ")",
                        iconSizePx: 24f,
                        gapPx: 5f,
                        showDiamond: true);
                }
                else
                {
                    SpikeMetaVisualFactory.BindTextWithInlineDiamond(
                        pvpRematchLabel,
                        isEn ? $"NEED {pvp.stakeDiamonds:N0}" : $"CẦN {pvp.stakeDiamonds:N0}",
                        string.Empty,
                        iconSizePx: 24f,
                        gapPx: 5f,
                        showDiamond: true);
                }
            }

            NormalizeResultButtonTriplet(pvpMenuBtn, pvpLobbyBtn, pvpRematchBtn);
            pvpSettlementRoot.SetAsLastSibling();
            pvpSettlementRoot.gameObject.SetActive(true);
            pvpSettlementAnimator?.PlayEntrance();

            if (won && pvpTitleText != null)
            {
                NightTicketUiMotion.PlayOvershootPop(pvpTitleText.rectTransform, 0.80f, 1.14f, 0.26f);
            }
        }

        // Persistent UnityEvents for Match Result Buttons
        public void OnClickResultMainMenu()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Back);
            ReturnFromResultToPanel(MetaReturnPanel.Home);
        }

        public void OnClickResultUpgradePlayer()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Primary);
            ReturnFromResultToPanel(MetaReturnPanel.CharacterUpgrade);
        }

        public void OnClickResultArenaLobby()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Primary);
            ReturnFromResultToPanel(MetaReturnPanel.PvPArenaLobby);
        }

        public void OnClickResultRetry()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Primary);
            SpikeMetaDataService svc = SpikeMetaDataService.Instance;
            SpikeMetaSession.PrepareRematchInCurrentMode(svc, out bool canRematch, out _);
            if (!canRematch)
            {
                ReturnFromResultToPanel(SpikeMetaSession.Mode == MetaMatchMode.PvP ? MetaReturnPanel.PvPArenaLobby : MetaReturnPanel.PvEStageSelect);
                return;
            }

            SpikeSimulationManager mgr = ResolveManager();
            string desiredScene = SpikeMetaSession.ResolveLoadableCourtSceneName(SpikeMetaSession.ActiveCourtSceneName);
            string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            bool shouldLoadCourtScene =
                !string.Equals(desiredScene, currentScene, StringComparison.OrdinalIgnoreCase) ||
                SpikeMetaSession.IsActiveStageTutorial ||
                SpikeMetaSession.IsTutorialStageSceneName(currentScene);

            if (shouldLoadCourtScene || mgr == null)
            {
                if (mgr != null) mgr.ExitMetaMatchResultFreeze();
                HideAllMatchResultPanels();
                SpikeMetaSession.LoadGameplayScene();
                return;
            }

            SpikeSceneSlideTransition.PlayShutterWipe(LoadingCourtCaption, true, () =>
            {
                HideAllMatchResultPanels();
                mgr.RestartActiveMetaMatchInPlace();
            });
        }

        public void OnClickResultNextStage()
        {
            Network.FirebaseMatchLogReporter.NotifyActiveMatchTerminated("completed");
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Primary);
            SpikeMetaDataService svc = SpikeMetaDataService.Instance;
            StageBaseData next = svc.BaseData.GetNextStage(activeCompletedStageId ?? SpikeMetaSession.StageId);
            if (next == null || !SpikeMetaSession.ConfigurePvEMatch(svc, next.id, out _))
            {
                ReturnFromResultToPanel(MetaReturnPanel.PvEStageSelect);
                return;
            }

            SpikeSimulationManager mgr = ResolveManager();

            // Tutorial stages (1 -> 2 -> 3) transition fast without full Pre-Match OpponentReveal / VersusIntro
            if (next.isTutorialStage || SpikeSceneSlideTransition.ShouldUseImmediateFastPath())
            {
                if (mgr != null) mgr.ExitMetaMatchResultFreeze();
                HideAllMatchResultPanels();
                SpikeMetaSession.LoadGameplayScene();
                return;
            }

            // Regular PvE stages (e.g. Stage 3 -> Stage 4, Stage 4 -> Stage 5, ...):
            // Run full shared Pre-Match Presentation (Opaque Black Twin-Frame OpponentReveal -> VersusIntro -> Loading -> Slide Shutter)
            if (mgr != null)
            {
                mgr.StopInteractiveTutorial(restoreNormalMatch: false);
            }
            HideAllMatchResultPanels();

            SpikePreMatchPresentationCoordinator coordinator = SpikePreMatchPresentationCoordinator.EnsureInstance();
            coordinator.RecordMatchValidated();
            PreMatchLockedContext lockedCtx = SpikePreMatchPresentationCoordinator.BuildLockedPvEContext(svc, next);
            if (!coordinator.BeginPvESequence(lockedCtx, svc.BaseData))
            {
                if (mgr != null) mgr.ExitMetaMatchResultFreeze();
                SpikeMetaSession.LoadGameplayScene();
            }
        }

        private void ReturnFromResultToPanel(MetaReturnPanel panel)
        {
            Network.FirebaseMatchLogReporter.NotifyActiveMatchTerminated("completed");
            SpikeSimulationManager mgr = ResolveManager();
            if (mgr != null) mgr.ExitMetaMatchResultFreeze();
            string inspectId = SpikeMetaSession.PlayerCharacterId;
            HideAllMatchResultPanels();
            SpikeMetaSession.ReturnToMainMenu(panel, inspectId);
        }
    }
}

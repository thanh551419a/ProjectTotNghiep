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
        private const string LockedPvpRestartLabel = "🔒  RESTART LOCKED (PvP)";
        private const string PvpForfeitDialogTitle = "FORFEIT MATCH?";
        public const string PvpForfeitWarningMessage = "Forfeit Match? Leaving now forfeits your staked Diamonds.";
        private const string PvpForfeitConfirmLabel = "FORFEIT & LEAVE";
        private const string PvpForfeitStayLabel = "STAY";
        public const string PauseInteractiveTutorialButtonName = "Btn_PauseInteractiveTutorial";
        public const string PauseInteractiveTutorialLabel = "🎯  TẬP TUTORIAL TƯƠNG TÁC (3 MÀN)";
        private static readonly Vector2 PvpForfeitCardSize = new Vector2(640f, 340f);
        private static readonly Color PauseModalDimColor = new Color(0.02f, 0.03f, 0.05f, 0.88f);

        private const int StaminaHighThreshold = 50;
        private const int StaminaMidThreshold = 25;
        private const float StaminaLerpSpeed = 14f;
        private const float StaminaFillEpsilon = 0.0005f;
        private const float GuardBreakPulseDuration = 0.55f;
        private const float GuardBreakPulseMaxScaleY = 1.32f;
        private static readonly Color StaminaEmeraldColor = new Color32(46, 229, 157, 255); // #2EE59D (>= 50%)
        private static readonly Color StaminaAmberColor = new Color32(255, 200, 61, 255);   // #FFC83D (25%..49%)
        private static readonly Color StaminaCrimsonColor = new Color32(255, 71, 87, 255);  // #FF4757 (< 25% / 0%)
        private static readonly Color StaminaTrackNormalColor = new Color(0.035f, 0.043f, 0.059f, 0.90f);
        private static readonly Color StaminaTrackGuardBreakColor = new Color(0.62f, 0.10f, 0.15f, 0.95f);
        private static readonly Color StaminaOutlineNormalColor = new Color(1f, 1f, 1f, 0.22f);
        private static readonly Color StaminaOutlineGuardBreakColor = new Color(1f, 0.36f, 0.42f, 0.96f);
        private static readonly Color StaminaSheenColor = new Color(1f, 1f, 1f, 0.20f);
        private static Sprite cachedWhitePixelSprite;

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

        private bool staminaBarsInitialized;
        private bool staminaSnapshotSeeded;
        private RectTransform playerStaminaBarRoot;
        private RectTransform playerStaminaFillRect;
        private Image playerStaminaTrackImage;
        private Image playerStaminaFillImage;
        private Outline playerStaminaOutline;
        private RectTransform opponentStaminaBarRoot;
        private RectTransform opponentStaminaFillRect;
        private Image opponentStaminaTrackImage;
        private Image opponentStaminaFillImage;
        private Outline opponentStaminaOutline;
        private int lastPlayerStaminaPct = -1;
        private int lastOpponentStaminaPct = -1;
        private int lastPlayerStaminaTier = -1;
        private int lastOpponentStaminaTier = -1;
        private float targetPlayerStaminaFill = 1f;
        private float targetOpponentStaminaFill = 1f;
        private float displayedPlayerStaminaFill = 1f;
        private float displayedOpponentStaminaFill = 1f;
        private float appliedPlayerStaminaFill = -1f;
        private float appliedOpponentStaminaFill = -1f;
        private float playerGuardBreakPulseTimer;
        private float opponentGuardBreakPulseTimer;
        private bool playerPulseVisualDirty;
        private bool opponentPulseVisualDirty;

        public RectTransform PlayerStaminaBarRoot => playerStaminaBarRoot;
        public RectTransform OpponentStaminaBarRoot => opponentStaminaBarRoot;
        public int LastPlayerStaminaPercent => lastPlayerStaminaPct;
        public int LastOpponentStaminaPercent => lastOpponentStaminaPct;
        public float DisplayedPlayerStaminaFill => displayedPlayerStaminaFill;
        public float DisplayedOpponentStaminaFill => displayedOpponentStaminaFill;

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
            if (pauseModalRoot != null) pauseModalRoot.gameObject.SetActive(false);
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
            if (boundTable != null && boundTable.IsInitialized)
            {
                HandleSnapshotCommitted(boundTable.CurrentTick);
            }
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
                if (pauseBtnLabel != null) pauseBtnLabel.text = "❚❚";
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
                    pauseBtnLabel.text = shouldShowPause ? "▶" : "❚❚";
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

        public void RefreshTeamHeaders()
        {
            SpikeSimulationManager mgr = ResolveManager();
            bool isTutorial = IsInteractiveTutorialMode(mgr);
            bool isMeta = SpikeMetaSession.IsMetaMatchActive;
            string rawPlayer = isMeta ? SpikeMetaSession.PlayerName : null;
            string rawOpponent = isTutorial ? "TUTORIAL" : (isMeta ? SpikeMetaSession.OpponentName : null);

            if (teamHeadersInitialized &&
                isMeta == lastMetaMatchActive &&
                isTutorial == lastTutorialHeaderActive &&
                string.Equals(rawPlayer, lastRawPlayerName, StringComparison.Ordinal) &&
                string.Equals(rawOpponent, lastRawOpponentName, StringComparison.Ordinal))
            {
                return;
            }

            teamHeadersInitialized = true;
            lastMetaMatchActive = isMeta;
            lastTutorialHeaderActive = isTutorial;
            lastRawPlayerName = rawPlayer;
            lastRawOpponentName = rawOpponent;

            string defaultYou = SpikeLocalization.Tr("BẠN", "YOU");
            string leftDisplay = isMeta ? ShortName(rawPlayer, defaultYou) : defaultYou;
            string rightDisplay = isTutorial
                ? SpikeLocalization.TutorialBadgeLabel
                : (isMeta ? ShortName(rawOpponent, SpikeLocalization.Tr("ĐỐI THỦ", "RIVAL")) : "CPU");

            if (leftTeamLabel != null && !string.Equals(leftTeamLabel.text, leftDisplay, StringComparison.Ordinal))
            {
                leftTeamLabel.text = leftDisplay;
            }
            if (rightTeamLabel != null && !string.Equals(rightTeamLabel.text, rightDisplay, StringComparison.Ordinal))
            {
                rightTeamLabel.text = rightDisplay;
            }
        }

        private static string ShortName(string raw, string fallback)
        {
            if (string.IsNullOrWhiteSpace(raw)) return fallback;
            string clean = raw.Trim().ToUpperInvariant();
            return clean.Length > 12 ? clean.Substring(0, 12) : clean;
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

            bool showPointBanner = ballState > 0 && !match.finished && lastScorerTeam >= 0 && !UIButtonInputTest.IsLayoutEditMode;
            if (pointBannerRoot != null)
            {
                if (pointBannerRoot.activeSelf != showPointBanner)
                {
                    pointBannerRoot.SetActive(showPointBanner);
                    if (showPointBanner && pointBannerRoot.transform is RectTransform bannerRt)
                    {
                        NightTicketUiMotion.PlayOvershootPop(bannerRt, 0.86f, 1.08f, 0.18f);
                    }
                }
                if (showPointBanner && pointBannerText != null)
                {
                    bool isMeta = SpikeMetaSession.IsMetaMatchActive;
                    bool isEn = SpikeLocalization.IsEnglish;
                    string rawScorerName = lastScorerTeam == 0
                        ? (isMeta ? SpikeMetaSession.PlayerName : (isEn ? "PLAYER" : "BẠN"))
                        : (isMeta ? SpikeMetaSession.OpponentName : (isEn ? "OPPONENT" : "ĐỐI THỦ"));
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

        private void EnsureStaminaBarsInitialized()
        {
            if (staminaBarsInitialized && playerStaminaBarRoot != null && opponentStaminaBarRoot != null)
            {
                return;
            }
            if (scoreboardRoot == null)
            {
                return;
            }

            // Lift team name labels slightly inside the upper side-panel zone so the horizontal Stamina Bar sits cleanly beneath them.
            if (leftTeamLabel != null)
            {
                RectTransform lRt = leftTeamLabel.rectTransform;
                lRt.anchorMin = new Vector2(0.02f, 0.44f);
                lRt.anchorMax = new Vector2(0.32f, 0.96f);
                lRt.offsetMin = Vector2.zero;
                lRt.offsetMax = Vector2.zero;
            }
            if (rightTeamLabel != null)
            {
                RectTransform rRt = rightTeamLabel.rectTransform;
                rRt.anchorMin = new Vector2(0.68f, 0.44f);
                rRt.anchorMax = new Vector2(0.98f, 0.96f);
                rRt.offsetMin = Vector2.zero;
                rRt.offsetMax = Vector2.zero;
            }

            BuildOrBindSingleStaminaBar(
                "PlayerStaminaBar",
                new Vector2(0.032f, 0.335f),
                new Vector2(0.308f, 0.415f),
                fillPivotX: 0f,
                out playerStaminaBarRoot,
                out playerStaminaTrackImage,
                out playerStaminaOutline,
                out playerStaminaFillRect,
                out playerStaminaFillImage);

            BuildOrBindSingleStaminaBar(
                "OpponentStaminaBar",
                new Vector2(0.692f, 0.335f),
                new Vector2(0.968f, 0.415f),
                fillPivotX: 1f,
                out opponentStaminaBarRoot,
                out opponentStaminaTrackImage,
                out opponentStaminaOutline,
                out opponentStaminaFillRect,
                out opponentStaminaFillImage);

            staminaBarsInitialized = true;
            lastPlayerStaminaTier = -1;
            lastOpponentStaminaTier = -1;
            appliedPlayerStaminaFill = -1f;
            appliedOpponentStaminaFill = -1f;
            ApplyStaminaTierColor(100, ref lastPlayerStaminaTier, playerStaminaFillImage);
            ApplyStaminaTierColor(100, ref lastOpponentStaminaTier, opponentStaminaFillImage);
            ApplyStaminaFillScale(displayedPlayerStaminaFill, ref appliedPlayerStaminaFill, playerStaminaFillRect);
            ApplyStaminaFillScale(displayedOpponentStaminaFill, ref appliedOpponentStaminaFill, opponentStaminaFillRect);
        }

        private void BuildOrBindSingleStaminaBar(
            string barName,
            Vector2 anchorMin,
            Vector2 anchorMax,
            float fillPivotX,
            out RectTransform barRoot,
            out Image trackImg,
            out Outline trackOutline,
            out RectTransform fillRt,
            out Image fillImg)
        {
            Sprite whiteSpr = GetOrCreateWhitePixelSprite();
            Transform existing = scoreboardRoot.Find(barName);
            GameObject barGo;
            if (existing != null)
            {
                barGo = existing.gameObject;
                barRoot = barGo.GetComponent<RectTransform>();
            }
            else
            {
                barGo = new GameObject(barName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
                barGo.layer = scoreboardRoot.gameObject.layer;
                barRoot = barGo.GetComponent<RectTransform>();
                barRoot.SetParent(scoreboardRoot, false);
            }

            barRoot.anchorMin = anchorMin;
            barRoot.anchorMax = anchorMax;
            barRoot.pivot = new Vector2(0.5f, 0.5f);
            barRoot.anchoredPosition = Vector2.zero;
            barRoot.sizeDelta = Vector2.zero;
            barRoot.localScale = Vector3.one;

            trackImg = barGo.GetComponent<Image>() ?? barGo.AddComponent<Image>();
            trackImg.sprite = whiteSpr;
            trackImg.color = StaminaTrackNormalColor;
            trackImg.raycastTarget = false;

            trackOutline = barGo.GetComponent<Outline>() ?? barGo.AddComponent<Outline>();
            trackOutline.effectColor = StaminaOutlineNormalColor;
            trackOutline.effectDistance = new Vector2(1f, -1f);
            trackOutline.useGraphicAlpha = true;

            Transform existingFill = barRoot.Find("Fill");
            GameObject fillGo;
            if (existingFill != null)
            {
                fillGo = existingFill.gameObject;
                fillRt = fillGo.GetComponent<RectTransform>();
            }
            else
            {
                fillGo = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                fillGo.layer = barGo.layer;
                fillRt = fillGo.GetComponent<RectTransform>();
                fillRt.SetParent(barRoot, false);
            }

            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.pivot = new Vector2(fillPivotX, 0.5f);
            fillRt.offsetMin = new Vector2(1f, 1f);
            fillRt.offsetMax = new Vector2(-1f, -1f);
            fillRt.localScale = Vector3.one;

            fillImg = fillGo.GetComponent<Image>() ?? fillGo.AddComponent<Image>();
            fillImg.sprite = whiteSpr;
            fillImg.color = StaminaEmeraldColor;
            fillImg.raycastTarget = false;

            Transform existingSheen = fillRt.Find("Sheen");
            if (existingSheen == null)
            {
                var sheenGo = new GameObject("Sheen", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                sheenGo.layer = barGo.layer;
                RectTransform sheenRt = sheenGo.GetComponent<RectTransform>();
                sheenRt.SetParent(fillRt, false);
                sheenRt.anchorMin = new Vector2(0f, 0.58f);
                sheenRt.anchorMax = Vector2.one;
                sheenRt.offsetMin = Vector2.zero;
                sheenRt.offsetMax = Vector2.zero;
                Image sheenImg = sheenGo.GetComponent<Image>();
                sheenImg.sprite = whiteSpr;
                sheenImg.color = StaminaSheenColor;
                sheenImg.raycastTarget = false;
            }
        }

        private void SyncStaminaTargetsFromTable(SimulationDataTable table)
        {
            if (table == null) return;
            EnsureStaminaBarsInitialized();
            if (!staminaBarsInitialized) return;

            int pPct = table.PlayerStaminaPercent;
            int oPct = table.OpponentStaminaPercent;
            bool firstSeed = !staminaSnapshotSeeded;
            staminaSnapshotSeeded = true;

            if (firstSeed || pPct != lastPlayerStaminaPct)
            {
                if (!firstSeed && lastPlayerStaminaPct > 0 && pPct <= 0)
                {
                    playerGuardBreakPulseTimer = GuardBreakPulseDuration;
                    playerPulseVisualDirty = true;
                }
                lastPlayerStaminaPct = pPct;
                targetPlayerStaminaFill = Mathf.Clamp01(pPct * 0.01f);
                ApplyStaminaTierColor(pPct, ref lastPlayerStaminaTier, playerStaminaFillImage);
                if (firstSeed)
                {
                    displayedPlayerStaminaFill = targetPlayerStaminaFill;
                    ApplyStaminaFillScale(displayedPlayerStaminaFill, ref appliedPlayerStaminaFill, playerStaminaFillRect);
                }
            }

            if (firstSeed || oPct != lastOpponentStaminaPct)
            {
                if (!firstSeed && lastOpponentStaminaPct > 0 && oPct <= 0)
                {
                    opponentGuardBreakPulseTimer = GuardBreakPulseDuration;
                    opponentPulseVisualDirty = true;
                }
                lastOpponentStaminaPct = oPct;
                targetOpponentStaminaFill = Mathf.Clamp01(oPct * 0.01f);
                ApplyStaminaTierColor(oPct, ref lastOpponentStaminaTier, opponentStaminaFillImage);
                if (firstSeed)
                {
                    displayedOpponentStaminaFill = targetOpponentStaminaFill;
                    ApplyStaminaFillScale(displayedOpponentStaminaFill, ref appliedOpponentStaminaFill, opponentStaminaFillRect);
                }
            }
        }

        private static void ApplyStaminaTierColor(int staminaPercent, ref int cachedTier, Image fillImage)
        {
            int tier = staminaPercent >= StaminaHighThreshold ? 2 : (staminaPercent >= StaminaMidThreshold ? 1 : 0);
            if (tier == cachedTier || fillImage == null) return;
            cachedTier = tier;
            fillImage.color = tier == 2 ? StaminaEmeraldColor : (tier == 1 ? StaminaAmberColor : StaminaCrimsonColor);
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

            AdvanceSingleStaminaBarVisual(
                dt,
                targetPlayerStaminaFill,
                ref displayedPlayerStaminaFill,
                ref appliedPlayerStaminaFill,
                ref playerGuardBreakPulseTimer,
                ref playerPulseVisualDirty,
                playerStaminaBarRoot,
                playerStaminaFillRect,
                playerStaminaTrackImage,
                playerStaminaOutline);

            AdvanceSingleStaminaBarVisual(
                dt,
                targetOpponentStaminaFill,
                ref displayedOpponentStaminaFill,
                ref appliedOpponentStaminaFill,
                ref opponentGuardBreakPulseTimer,
                ref opponentPulseVisualDirty,
                opponentStaminaBarRoot,
                opponentStaminaFillRect,
                opponentStaminaTrackImage,
                opponentStaminaOutline);
        }

        private static void AdvanceSingleStaminaBarVisual(
            float dt,
            float targetFill,
            ref float displayedFill,
            ref float appliedFill,
            ref float pulseTimer,
            ref bool pulseDirty,
            RectTransform barRoot,
            RectTransform fillRt,
            Image trackImg,
            Outline outline)
        {
            if (Mathf.Abs(displayedFill - targetFill) > StaminaFillEpsilon)
            {
                float alpha = 1f - Mathf.Exp(-StaminaLerpSpeed * dt);
                displayedFill = Mathf.Lerp(displayedFill, targetFill, alpha);
                if (Mathf.Abs(displayedFill - targetFill) <= StaminaFillEpsilon)
                {
                    displayedFill = targetFill;
                }
                ApplyStaminaFillScale(displayedFill, ref appliedFill, fillRt);
            }

            if (pulseTimer > 0f)
            {
                pulseTimer = Mathf.Max(0f, pulseTimer - dt);
                if (pulseTimer > 0f)
                {
                    float norm = pulseTimer / GuardBreakPulseDuration;
                    float flash = Mathf.Abs(Mathf.Sin((1f - norm) * Mathf.PI * 3f)) * norm;
                    if (barRoot != null)
                    {
                        barRoot.localScale = new Vector3(1f, 1f + (GuardBreakPulseMaxScaleY - 1f) * flash, 1f);
                    }
                    if (trackImg != null)
                    {
                        trackImg.color = Color.Lerp(StaminaTrackNormalColor, StaminaTrackGuardBreakColor, flash);
                    }
                    if (outline != null)
                    {
                        outline.effectColor = Color.Lerp(StaminaOutlineNormalColor, StaminaOutlineGuardBreakColor, flash);
                    }
                    pulseDirty = true;
                }
                else if (pulseDirty)
                {
                    ResetGuardBreakPulseVisuals(barRoot, trackImg, outline);
                    pulseDirty = false;
                }
            }
            else if (pulseDirty)
            {
                ResetGuardBreakPulseVisuals(barRoot, trackImg, outline);
                pulseDirty = false;
            }
        }

        private static void ResetGuardBreakPulseVisuals(RectTransform barRoot, Image trackImg, Outline outline)
        {
            if (barRoot != null) barRoot.localScale = Vector3.one;
            if (trackImg != null) trackImg.color = StaminaTrackNormalColor;
            if (outline != null) outline.effectColor = StaminaOutlineNormalColor;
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
                bgmQuickLabel.text = bgmMuted ? "BGM OFF" : "BGM ON";
                bgmQuickLabel.color = bgmMuted ? SpikeMetaVisualFactory.Crimson : SpikeMetaVisualFactory.TextPrimary;
            }
            if (sfxQuickLabel != null)
            {
                sfxQuickLabel.text = sfxMuted ? "SFX OFF" : "SFX ON";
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
                    ? SpikeLocalization.Tr("🔒  KHÓA CHƠI LẠI (PvP)", LockedPvpRestartLabel)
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

                if (pauseBgmSlider != null) pauseBgmSlider.SetValueWithoutNotify(bgmVol);
                if (pauseSfxSlider != null) pauseSfxSlider.SetValueWithoutNotify(sfxVol);
                if (pauseBgmPctText != null) pauseBgmPctText.text = $"{Mathf.RoundToInt((bgmMuted ? 0f : bgmVol) * 100f)}%";
                if (pauseSfxPctText != null) pauseSfxPctText.text = $"{Mathf.RoundToInt((sfxMuted ? 0f : sfxVol) * 100f)}%";
                if (pauseBgmFill != null) pauseBgmFill.color = bgmMuted ? SpikeMetaVisualFactory.TextMuted : SpikeMetaVisualFactory.Gold;
                if (pauseSfxFill != null) pauseSfxFill.color = sfxMuted ? SpikeMetaVisualFactory.TextMuted : SpikeMetaVisualFactory.Gold;
                if (pauseBgmMuteLabel != null)
                {
                    pauseBgmMuteLabel.text = bgmMuted ? "OFF" : "ON";
                    pauseBgmMuteLabel.color = bgmMuted ? SpikeMetaVisualFactory.Crimson : SpikeMetaVisualFactory.Emerald;
                }
                if (pauseSfxMuteLabel != null)
                {
                    pauseSfxMuteLabel.text = sfxMuted ? "OFF" : "ON";
                    pauseSfxMuteLabel.color = sfxMuted ? SpikeMetaVisualFactory.Crimson : SpikeMetaVisualFactory.Emerald;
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
            SetButtonChildLabel(pauseResumeBtn, SpikeLocalization.Tr("▶  TIẾP TỤC", "▶  RESUME"));
            SetButtonChildLabel(pauseGuideBtn, SpikeLocalization.Tr("?  HƯỚNG DẪN", "?  CONTROLS"));
            SetButtonChildLabel(pauseCustomHudBtn, SpikeLocalization.Tr("⚙  TÙY CHỈNH NÚT", "⚙  CUSTOM HUD"));
            SetButtonChildLabel(pauseMainMenuBtn, SpikeLocalization.Tr("⌂  TRANG CHỦ", "⌂  MAIN MENU"));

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
                pauseBtnLabel.text = "❚❚";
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
            mgr.SetBgmVolume(val);
            if (mgr.PublicIsBgmMuted && val > SliderUnmuteThreshold) mgr.SetBgmMuted(false);
            SyncPauseMixerControls(mgr);
        }

        public void OnPauseSfxSliderChanged(float val)
        {
            if (isSyncingPauseSliders) return;
            SpikeSimulationManager mgr = ResolveManager();
            if (mgr == null) return;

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

        private void PromptPvpForfeitBeforeLeaving()
        {
            SpikeSharedModalsPresenter shared = SpikeSharedModalsPresenter.Instance;
            if (shared != null && shared.ConfirmAcceptBtn != null)
            {
                if (shared.ConfirmCancelBtn != null)
                {
                    Text cancelLbl = shared.ConfirmCancelBtn.GetComponentInChildren<Text>(true);
                    if (cancelLbl != null) cancelLbl.text = PvpForfeitStayLabel;
                }
                SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Error);
                shared.ShowConfirmModal(
                    PvpForfeitDialogTitle,
                    PvpForfeitWarningMessage,
                    PvpForfeitConfirmLabel,
                    ExecuteExitToMainMenuImmediate);
                return;
            }

            EnsurePvpForfeitConfirmInlineModal();
            if (pvpForfeitConfirmRoot == null)
            {
                ExecuteExitToMainMenuImmediate();
                return;
            }

            if (pvpForfeitBodyText != null)
            {
                pvpForfeitBodyText.text = PvpForfeitWarningMessage;
            }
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
                PvpForfeitDialogTitle,
                34,
                FontStyle.Bold,
                SpikeMetaVisualFactory.Crimson,
                TextAnchor.MiddleCenter,
                exactSize: true);
            titleTxt.rectTransform.anchorMin = new Vector2(0f, 1f);
            titleTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            titleTxt.rectTransform.offsetMin = new Vector2(28f, -76f);
            titleTxt.rectTransform.offsetMax = new Vector2(-28f, -20f);

            pvpForfeitBodyText = SpikeMetaVisualFactory.CreateText(
                "Body",
                card.transform,
                PvpForfeitWarningMessage,
                25,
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
                PvpForfeitStayLabel,
                SpikeMetaVisualFactory.PanelCharcoalDeep,
                SpikeMetaVisualFactory.HairlineStrong,
                SpikeMetaVisualFactory.TextPrimary,
                26,
                out Image stayBg,
                out _,
                out _);
            stayBg.rectTransform.anchorMin = new Vector2(0f, 0f);
            stayBg.rectTransform.anchorMax = new Vector2(0f, 0f);
            stayBg.rectTransform.pivot = new Vector2(0f, 0f);
            stayBg.rectTransform.anchoredPosition = new Vector2(32f, 26f);
            stayBg.rectTransform.sizeDelta = new Vector2(268f, 68f);
            pvpForfeitStayBtn.onClick.AddListener(OnClickCancelPvpForfeit);

            pvpForfeitConfirmBtn = SpikeMetaVisualFactory.CreateStyledButton(
                "Btn_ConfirmForfeitLeave",
                card.transform,
                PvpForfeitConfirmLabel,
                SpikeMetaVisualFactory.Crimson,
                SpikeMetaVisualFactory.Crimson,
                SpikeMetaVisualFactory.TextPrimary,
                26,
                out Image leaveBg,
                out _,
                out _);
            leaveBg.rectTransform.anchorMin = new Vector2(1f, 0f);
            leaveBg.rectTransform.anchorMax = new Vector2(1f, 0f);
            leaveBg.rectTransform.pivot = new Vector2(1f, 0f);
            leaveBg.rectTransform.anchoredPosition = new Vector2(-32f, 26f);
            leaveBg.rectTransform.sizeDelta = new Vector2(292f, 68f);
            pvpForfeitConfirmBtn.onClick.AddListener(OnClickConfirmPvpForfeitAndLeave);

            pvpForfeitConfirmRoot.gameObject.SetActive(false);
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
                pveVictoryScoreText.text = $"{SpikeMetaSession.PlayerName}   <color=#F0B64C>{res.playerScore}  :  {res.opponentScore}</color>   {SpikeMetaSession.OpponentName}";
            }
            pveVictoryStars.SetStars(res.starsEarned);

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
                        : $"★ <color=#F0B64C>LÊN CẤP! LV.{res.newAccountLevel} (+{gainedDiamonds} ◆)</color> ★   (LV.{res.previousAccountLevel} → LV.{res.newAccountLevel})";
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
                        : $"TÀI KHOẢN HLV LV.{curLv}   •   {curExp} / {reqExp} EXP";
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
                pveDefeatScoreText.text = $"{SpikeMetaSession.PlayerName}   <color=#E45858>{res.playerScore}  :  {res.opponentScore}</color>   {SpikeMetaSession.OpponentName}";
            }
            pveDefeatStars.SetStars(0);
            pveDefeatRoot.SetAsLastSibling();
            pveDefeatRoot.gameObject.SetActive(true);
            pveDefeatAnimator?.PlayEntrance();
        }

        private void BindAndShowPvPSettlement(PvPSettlementResult pvp)
        {
            if (pvpSettlementRoot == null) return;
            RefreshLocalizedPauseAndResultButtons();
            bool isEn = SpikeLocalization.IsEnglish;
            string diaUnit = isEn ? "DIAMONDS" : "KIM CƯƠNG";
            bool won = pvp.playerWon;
            Color accent = won ? SpikeMetaVisualFactory.Emerald : SpikeMetaVisualFactory.Crimson;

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
                pvpScoreText.text = $"{SpikeMetaSession.PlayerName}   <color=#F6F3EC>{pvp.playerScore}  :  {pvp.opponentScore}</color>   {SpikeMetaSession.OpponentName}";
            }
            if (pvpStakeValueText != null) pvpStakeValueText.text = $"{pvp.stakeDiamonds} {diaUnit}";
            if (pvpPotValueText != null) pvpPotValueText.text = $"{pvp.stakeDiamonds * 2} {diaUnit}";
            if (pvpNetLabelText != null) pvpNetLabelText.text = won ? SpikeLocalization.Tr("LÃI RÒNG", "NET GAIN") : SpikeLocalization.Tr("THUA CƯỢC", "NET LOSS");
            if (pvpNetValueText != null)
            {
                pvpNetValueText.text = won ? $"+{pvp.stakeDiamonds} {diaUnit}" : $"-{pvp.stakeDiamonds} {diaUnit}";
                pvpNetValueText.color = accent;
            }
            if (pvpBalanceValueText != null) pvpBalanceValueText.text = $"{pvp.remainingDiamonds} {diaUnit}";

            bool canAfford = pvp.remainingDiamonds >= pvp.stakeDiamonds;
            if (pvpRematchBtn != null) pvpRematchBtn.interactable = canAfford;
            if (pvpRematchLabel != null)
            {
                pvpRematchLabel.text = canAfford
                    ? (isEn ? $"REMATCH ({pvp.stakeDiamonds} ◆)" : $"TÁI ĐẤU ({pvp.stakeDiamonds} ◆)")
                    : (isEn ? $"NEED {pvp.stakeDiamonds} ◆" : $"CẦN {pvp.stakeDiamonds} ◆");
            }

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
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Primary);
            SpikeMetaDataService svc = SpikeMetaDataService.Instance;
            StageBaseData next = svc.BaseData.GetNextStage(activeCompletedStageId ?? SpikeMetaSession.StageId);
            if (next == null || !SpikeMetaSession.ConfigurePvEMatch(svc, next.id, out _))
            {
                ReturnFromResultToPanel(MetaReturnPanel.PvEStageSelect);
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

        private void ReturnFromResultToPanel(MetaReturnPanel panel)
        {
            SpikeSimulationManager mgr = ResolveManager();
            if (mgr != null) mgr.ExitMetaMatchResultFreeze();
            string inspectId = SpikeMetaSession.PlayerCharacterId;
            HideAllMatchResultPanels();
            SpikeMetaSession.ReturnToMainMenu(panel, inspectId);
        }
    }
}

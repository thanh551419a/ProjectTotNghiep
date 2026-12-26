using System;
using System.Collections;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Assets.Table;
using Native;
using Native.Snapshot;
using Spike.Meta;
using UnityEngine;
using UnityEngine.Networking;
using BallFeedbackPresenter = Presentation.Feedback.BallFeedbackPresenter;
using GraphicRaycaster = UnityEngine.UI.GraphicRaycaster;

namespace Simulation
{
    /// <summary>
    /// Owns the native simulation lifecycle and the ONE data path:
    ///
    ///   SpikeInputAdapter.BuildInput()  (configured button IDs, button_mapping.json)
    ///     -> SpikeNativeBridge.Get_data(Input)      exactly one native tick per FixedUpdate (60 Hz)
    ///     -> SimulationDataTable.UpdateFromNativeSnapshot  strict validation + atomic commit
    ///     -> SimulationEntityReader / CharacterStateTable   (visuals read the table only)
    ///
    /// It binds to scene objects only and never spawns gameplay visuals. It never moves Transforms.
    /// Any configuration / ABI / native-load failure stops the simulation and is shown on screen;
    /// there is no fallback to fabricated state.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(SpikeInputAdapter))]
    public class SpikeSimulationManager : MonoBehaviour
    {
        public const int TargetFrameRate60 = 60;
        public const float TickSeconds = 1f / 60f;
        private const float HudTopReserve = 0.10f;
        private const float HudWidth = 360f, HudHeight = 82f;
        private const float HudReferenceHeight = 1080f, HudReferenceScale = 1.4f;
        private const float HudMarginMax = 10f, HudMarginHeightFraction = 0.01f;
        private const float HudAccentMinHeight = 2f, HudAccentHeight = 3f;
        private const float HudCardInset = 8f, HudCardRightX = 264f, HudCardWidth = 88f, HudCardHeight = 42f;
        private const float HudStaminaTop = 44.5f, HudStaminaHeight = 4.5f;
        private static readonly Color FallbackStaminaEmerald = new Color32(46, 229, 157, 255);
        private static readonly Color FallbackStaminaAmber = new Color32(255, 200, 61, 255);
        private static readonly Color FallbackStaminaCrimson = new Color32(255, 71, 87, 255);
        private static readonly Color FallbackStaminaTrack = new Color(0.035f, 0.043f, 0.059f, 0.92f);
        private const float HudTeamTextTop = 9f, HudTeamTextHeight = 22f;
        private const float HudServeTop = 30f, HudServeHeight = 16f;
        private const float HudScoreTop = 7f, HudScoreHeight = 43f;
        private const float HudLeftScoreX = 100f, HudRightScoreX = 207f, HudScoreWidth = 53f;
        private const float HudSeparatorX = 153f, HudSeparatorWidth = 54f;
        private const float HudStatusTop = 52f, HudStatusHeight = 26f;
        private const int HudScoreFontSize = 30, HudSmallFontSize = 12, HudTeamFontSize = 15, HudBannerFontSize = 18;
        private const int LobbyTitleFontSize = 26, LobbyVsFontSize = 20, LobbyButtonFontSize = 22;
        private const int PlayerBadgeFontSize = 12, TopUtilityBtnFontSize = 14, TopUtilityMinFontSize = 9, PointBannerFontSize = 15;
        private const float LobbyCardWidth = 520f, LobbyCardHeight = 290f;
        private const float LobbyBtnWidth = 240f, LobbyBtnHeight = 56f;
        private const float TopUtilityReferenceWidth = 1920f, TopUtilityReferenceHeight = 1080f;
        private const float TopUtilityPauseBtnWidth = 118f, TopUtilityAudioBtnWidth = 126f, TopUtilityGuideBtnWidth = 106f;
        private const float TopUtilityBtnHeight = 46f, TopUtilityBtnGap = 8f, TopUtilityRightMargin = 14f;
        private const float TopUtilityTopAnchorY = 34f, TopUtilityScoreboardClearance = 14f;
        private const float TopUtilityMinScale = 0.25f, TopUtilityMaxScale = 2.2f;
        private const float PlayerBadgeWidth = 58f, PlayerBadgeHeight = 22f;
        private const float PointBannerWidth = 340f, PointBannerHeight = 34f;
        private const float PauseModalWidth = 492f, PauseModalHeight = 434f;
        private const float PauseModalMaxSafeWidthFraction = 0.90f, PauseModalMaxSafeHeightFraction = 0.86f;
        private const float PauseMixerInsetX = 24f, PauseMixerLabelWidth = 84f, PauseMixerPercentWidth = 48f;
        private const float PauseMixerMuteBtnWidth = 88f, PauseMixerMuteBtnHeight = 32f, PauseMixerColGap = 8f;
        private const float PauseMixerBgmRowTop = 70f, PauseMixerSfxRowTop = 112f, PauseMixerRowHeight = 34f;
        private const float PauseMixerSliderOffsetY = 10f, PauseMixerSliderHeight = 18f;
        private const float PauseDividerTop = 156f, PauseDividerHeight = 1f;
        private const float PauseActionBtnWidth = 292f, PauseActionBtnHeight = 38f;
        private const float PauseActionStartTop = 168f, PauseActionStepY = 46f;
        private const int PauseMixerFontSize = 14, PauseActionBtnFontSize = 15;
        private const float DefaultFallbackBgmVolume = 0.80f, DefaultFallbackSfxVolume = 0.85f;
        private const float VolumeSliderUnmuteThreshold = 0.005f, VolumeChangeEpsilon = 0.0005f;
        private const int VolumePercentStepCount = 101;
        private const string TopUtilityPauseLabel = "⏸ PAUSE";
        private const string TopUtilityResumeLabel = "▶ RESUME";
        private const string TopUtilitySfxOnLabel = "🔊 SFX ON";
        private const string TopUtilitySfxOffLabel = "🔇 SFX OFF";
        private const string TopUtilityBgmOnLabel = "🎵 BGM ON";
        private const string TopUtilityBgmOffLabel = "🔇 BGM OFF";
        private const string TopUtilityGuideLabel = "? GUIDE";
        private const string PauseBgmRowLabel = "🎵 BGM";
        private const string PauseSfxRowLabel = "🔊 SFX";
        private const string PauseChannelOnLabel = "🔊 ON";
        private const string PauseChannelOffLabel = "🔇 OFF";
        public const int ExhibitionTargetScore = 15;
        private const int TutorialWorldCornerCount = 4;
        private const float ExhibitionResultCardWidth = 540f, ExhibitionResultCardHeight = 296f;
        private const float ExhibitionResultBtnWidth = 216f, ExhibitionResultBtnHeight = 50f, ExhibitionResultBtnGap = 18f;
        private const float FallbackTopRightPauseWidth = 154f, FallbackTopRightPauseHeight = 46f;
        private const string PauseResumeBtnLabel = "▶  RESUME MATCH";
        private const string PauseGuideBtnLabel = "📖  HOW TO PLAY";
        private const string PauseCustomHudBtnLabel = "⚙  CUSTOMIZE HUD LAYOUT";
        private const string PauseRestartBtnLabel = "↻  RESTART MATCH";
        private const string PauseLockedPvpRestartBtnLabel = "🔒  RESTART LOCKED (PvP)";
        private const string PauseMainMenuBtnLabel = "⌂  MAIN MENU";
        private const string HudPanelColor = "#0F1114D8";
        private const string HudPlayerColor = "#1B2028E6";
        private const string HudOpponentColor = "#241C1FE6";
        private const string HudAccentColor = "#F0B64C";
        private const string StartButtonColor = "#F0B64C";
        private const string LobbyBackdropColor = "#101318F5";

        // Start-of-Game 90% Black Opacity Interactive Tutorial Spotlight Overlay (7 Steps)
        public const int TutorialTotalStepCount = 7;
        private const int TutorialUtilityBarStepIndex = 6;
        private const int TutorialMaxWaitFramesForHudController = 12;
        private const float TutorialBackdropAlpha = 0.90f;
        private const float TutorialSpotlightPadding = 10f;
        private const float TutorialSpotlightBorderThickness = 3f;
        private const float TutorialSpotlightOuterGlowExpand = 5f;
        private const float TutorialCardBaseWidth = 568f, TutorialCardBaseHeight = 278f;
        private const float TutorialCardMaxWidthFraction = 0.58f, TutorialCardMaxHeightFraction = 0.62f;
        private const float TutorialCardSafeMargin = 16f, TutorialCardInnerPadX = 22f;
        private const float TutorialConnectorGap = 54f, TutorialConnectorMinGap = 22f;
        private const float TutorialConnectorLineThickness = 3f;
        private const float TutorialArrowBadgeSize = 32f, TutorialArrowSpotGap = 6f;
        private const float TutorialSkipBtnWidth = 148f, TutorialSkipBtnHeight = 44f;
        private const float TutorialSkipMarginRight = 16f, TutorialSkipMarginTop = 14f, TutorialSkipSpotGap = 12f;
        private const float TutorialPrevBtnWidth = 148f, TutorialNextBtnWidth = 182f, TutorialNavBtnHeight = 42f;
        private const float TutorialStepDotSize = 8f, TutorialStepDotActiveWidth = 20f, TutorialStepDotGap = 7f;
        private const int TutorialBadgeFontSize = 13, TutorialTitleFontSize = 19, TutorialBodyFontSize = 15;
        private const int TutorialNavBtnFontSize = 15, TutorialSkipBtnFontSize = 15, TutorialArrowFontSize = 17;
        private const float FallbackSliderLeftMargin = 42f, FallbackSliderBottomMargin = 44f;
        private const float FallbackSliderWidth = 380f, FallbackSliderHeight = 96f;
        private const float FallbackTopLeftPillX = 16f, FallbackTopLeftPillY = 14f;
        private const float FallbackTopLeftPillWidth = 168f, FallbackTopLeftPillHeight = 46f;
        private const float PrimaryVsSecondaryWidthRatio = 1.15f;
        private const string TutorialSkipBtnLabel = "SKIP ✕";
        private const string TutorialPrevBtnLabel = "◄ BACK";
        private const string TutorialNextBtnLabel = "NEXT ►";
        private const string TutorialStartPlayBtnLabel = "FINISH ✓";
        private const string ArrowLeftGlyph = "◄";
        private const string ArrowRightGlyph = "►";
        private const string ArrowUpGlyph = "▲";
        private const string ArrowDownGlyph = "▼";

        private static readonly string[] PercentStrings0To100 = BuildPercentStrings0To100();

        private static readonly string[] TutorialStepBadges =
        {
            "HOW TO PLAY  •  STEP 1/7",
            "HOW TO PLAY  •  STEP 2/7",
            "HOW TO PLAY  •  STEP 3/7",
            "HOW TO PLAY  •  STEP 4/7",
            "HOW TO PLAY  •  STEP 5/7",
            "HOW TO PLAY  •  STEP 6/7",
            "HOW TO PLAY  •  STEP 7/7"
        };

        private static readonly string[] TutorialStepTitles =
        {
            "MOVEMENT & MATCH RULES",
            "SERVE & ATTACK TOSS (SERVE)",
            "RECEIVE & TEAM PASS (BUMP)",
            "DIVING EMERGENCY SAVE (SLIDE)",
            "JUMP & 80% APEX WINDOW (JUMP)",
            "AIRBORNE SPIKE & POWER MODES",
            "PAUSE, AUDIO & CUSTOM HUD (❚❚)"
        };

        private static readonly string[] TutorialStepBodies =
        {
            "Drag <b>Left / Right</b> on the slider (or press <color=#FFB547>A / D</color>) to position your player.\n<color=#7FD3FF>Match Rules:</color> <b>First to 11 pts  •  Max 3 team touches  •  Win 11-0 for 3★</b>.",
            "Behind the baseline, tap <color=#FFB547>SERVE</color> (<color=#FFB547>Space</color>) for a safe serve.\n<color=#FFB547>★ Attack Serve:</color> <b>HOLD BUMP</b> pre-serve to aim the arc, release to toss high, then sprint in to jump-spike!",
            "During a live rally, tap <color=#7FD3FF>BUMP</color> (<color=#FFB547>S</color>) to cushion hard shots high into the air and set up your counter-attack within 3 touches.",
            "Tap <color=#FFB547>SLIDE</color> (<color=#FFB547>E</color>) for a fast diving emergency save (<color=#7FD3FF>750ms</color> recovery) to rescue far balls before they hit the court floor.",
            "Tap <color=#FFB547>JUMP</color> (<color=#FFB547>W</color>) to leap. Reaching <color=#7FD3FF>>= 80% jump height</color> unlocks your airborne <b>Spike</b> strike window at the peak!",
            "While airborne (<color=#7FD3FF>>= 80% jump height</color>) near the ball, tap <color=#FFB547>SPIKE</color> (<color=#FFB547>J / K / L</color>) to smash!\n<color=#FFB547>★ Power Modes:</color> <b>HOLD >= 0.22s & DRAG</b> on Spike to switch <b>Spike Light</b>, <b>Spike Medium</b>, or <b>Spike Strong</b>.",
            "Tap <color=#FFB547>❚❚</color> (<color=#FFB547>Esc / P</color>) in the top-right corner to pause the match, adjust <color=#7FD3FF>BGM / SFX</color> volume sliders, or open <color=#FFB547>⚙ Custom HUD</color> layout."
        };

        private enum TutorialArrowDirection
        {
            Left = 0,
            Right = 1,
            Up = 2,
            Down = 3
        }

        private static string[] BuildPercentStrings0To100()
        {
            var table = new string[VolumePercentStepCount];
            for (int i = 0; i < VolumePercentStepCount; i++)
            {
                table[i] = i.ToString(CultureInfo.InvariantCulture) + "%";
            }
            return table;
        }

        private const int InputTraceLogSbCapacity = 256;
        private const string InputTraceEnvVarName = "SPIKE_INPUT_TRACE";
        private const string InputTraceEnabledValue = "1";
        private const string MetaConfigFileName = "meta_config.json";
        private const float MinValidMultiplierReality = 0.01f;
        private static readonly Regex MultiplierRealityRegex =
            new Regex("\"multiplierReality\"\\s*:\\s*([-+]?\\d*\\.?\\d+(?:[eE][-+]?\\d+)?)", RegexOptions.Compiled);

        private const float DefaultAttackServeBaseA = -42.0f;
        private const float DefaultAttackServeMaxA = -23.0f;
        private const float DefaultAttackServeBaseC = 590.0f;
        private const float DefaultAttackServeMaxC = 860.0f;
        private const float PreviousAttackServeMaxC = 736.4667f;
        private const float LegacyAttackServeMaxC = 595.0f;
        private const float LegacyCppAttackServeMaxC = 609.0f;
        private const float UnscaledAttackServeMaxC1x = 972.2f;
        private const float TargetAttackServeBallTopMeters = 11.51625f;
        private const float AttackServeBallHeightSimPx = 28.8f;
        private const float AttackServeFloorSimY = 265.0f;
        private const float AttackServePixelsPerMeter = 80.0f;
        private const float DefaultAttackServeTotalStep = 54.0f;
        private const float DefaultAttackServeTossV0 = 46.5f;

        private const uint PlayerEntityId = 0u;
        private const uint Teammate1EntityId = 1u;
        private const uint Teammate2EntityId = 2u;
        private const uint Opponent1EntityId = 3u;
        private const uint Opponent2EntityId = 4u;
        private const uint Opponent3EntityId = 5u;
        private const float DefaultDirectPlayerAttack = 300.0f;
        private const float DefaultDirectPlayerDefense = 80.0f;
        private const float DefaultDirectPlayerSpeed = 300.0f;
        private const float DefaultDirectPlayerJump = 300.0f;
        private const float DefaultBenchCharacterStat = 100.0f;
        private const float DefaultDirectOpponentAttack = 20.0f;
        private const float DefaultDirectOpponentDefense = 85.0f;
        private const float DefaultDirectOpponentSpeed = 85.0f;
        private const float DefaultDirectOpponentJump = 90.0f;
        public const int DefaultMatchEndResultDelayTicks = 78;
        public const float DefaultExhibitionEndDelaySeconds = 1.15f;
        private const int MatchEndPreResetSafetyBallStateFrame = 5;

        public enum RunState { Starting, Running, Failed, Stopped }

        /// <summary>Per-tick trace used by HUD, diagnostics and the development self-test.</summary>
        public struct TickRecord
        {
            public long index;            // manager tick counter (Get_data calls)
            public int unityFrame;        // Time.frameCount when submitted
            public uint[] submittedIds;   // configured button ids sent to Get_data
            public int nativeStatus;
            public ulong nativeTick;
            public bool committed;
            public string rejectReason;
        }

        public static SpikeSimulationManager Instance { get; private set; }

        [SerializeField] private SimulationDataTable dataTable;
        [SerializeField] private CharacterStateTable stateTable;
        [SerializeField] private SpikeInputAdapter inputAdapter;
        [SerializeField] private bool showHud = true;
        [Tooltip("Show the Pre-Match START MATCH screen when entering Play Mode.")]
        [SerializeField] private bool showPreMatchStartScreen = false;
        [Tooltip("Maximum consecutive rejected snapshots before the simulation is stopped.")]
        [SerializeField] private int maxConsecutiveRejects = 30;

        [Header("Match-End Post-Point Settle Delay")]
        [Tooltip("Post-winning-point simulation ticks (78 ticks = 1.30s @ 60 Hz) kept live before freezing and opening the PvE/PvP result modal.")]
        [SerializeField, Min(0)] private int matchEndResultDelayTicks = DefaultMatchEndResultDelayTicks;
        [Tooltip("Post-winning-point wall-clock settle seconds (1.15s) kept at Time.timeScale = 1f before freezing Exhibition match end.")]
        [SerializeField, Min(0f)] private float exhibitionEndDelaySeconds = DefaultExhibitionEndDelaySeconds;

        [Header("Upper-Layer Input Trace (Bug Diagnostics)")]
        [SerializeField, HideInInspector] private bool showInputTraceHud = false;
        [SerializeField] private bool logInputTraceToConsole = true;
        [SerializeField] private bool includeTestInjectionInTrace = false;

        [Header("Attack Serve Toss Trajectory Config (Live C++ RAM)")]
        [Tooltip("Live C++ RAM address of SimAttackServeConfig returned by Sim_GetAttackServeConfigPtr().")]
        [SerializeField] private string cppRamPointerAddress = "0x0";
        [Tooltip("Starting parabola coefficient a (tick 0 of hold) in C++ RAM.")]
        [SerializeField] private float attackServeBaseA = DefaultAttackServeBaseA;
        [Tooltip("Maximum parabola coefficient a (at max hold) in C++ RAM.")]
        [SerializeField] private float attackServeMaxA = DefaultAttackServeMaxA;
        [Tooltip("Starting parabola apex height c (tick 0 of hold) in C++ RAM.")]
        [SerializeField] private float attackServeBaseC = DefaultAttackServeBaseC;
        [Tooltip("Maximum parabola apex height c (at max hold) in C++ RAM.")]
        [SerializeField] private float attackServeMaxC = DefaultAttackServeMaxC;
        [Tooltip("Total hold steps (ticks) from baseA/baseC to maxA/maxC while holding Receive/Bump in C++ RAM.")]
        [SerializeField] private float attackServeTotalStep = DefaultAttackServeTotalStep;
        [Tooltip("Vertical toss velocity v0 when releasing Receive/Bump in C++ RAM.")]
        [SerializeField] private float attackServeTossV0 = DefaultAttackServeTossV0;
        [SerializeField, HideInInspector] private bool attackServeConfigInitializedFromCpp = false;

        private static bool hasSessionAttackServeConfig;
        private static NativeAttackServeConfig sessionAttackServeConfig = NativeAttackServeConfig.Default;
        private NativeAttackServeConfig lastSyncedInspectorAttackServeConfig;
        private bool hasLastSyncedInspectorAttackServeConfig;
        private bool isApplyingExternalRamConfig;
        private IntPtr lastCachedAttackServeRamPtr;

        private readonly StringBuilder inputTraceLogSb = new StringBuilder(InputTraceLogSbCapacity);
        private readonly Vector3[] cachedTutorialWorldCorners = new Vector3[TutorialWorldCornerCount];
        private bool cachedInputTraceEnvEnabled;
        private bool hasCachedInputTraceEnv;

        private RunState state = RunState.Starting;
        private string fatalError;
        private bool nativeInitialized;
        private bool matchStarted;
        private bool isPaused;
        private bool isMetaResultActive;
        private bool isExhibitionResultActive;
        private bool isPendingMetaMatchEnd;
        private int pendingMetaMatchEndTicks;
        private int pendingMetaLeftScore;
        private int pendingMetaRightScore;
        private bool isPendingExhibitionEnd;
        private float pendingExhibitionEndRemainingSeconds;
        private bool hasActiveSelfTestComponent;
        private bool manualTickMode;
        private bool fallbackBgmMuted;
        private bool fallbackSfxMuted;
        private float fallbackBgmVolume = DefaultFallbackBgmVolume;
        private float fallbackSfxVolume = DefaultFallbackSfxVolume;
        private bool hasPendingFallbackAudioSync;
        private bool hasInitializedFromAudioPresenter;
        private bool isTutorialActive;
        private bool tutorialPendingAutoOpen;
        private bool hasAutoShownTutorialThisPlaySession;
        private int tutorialAutoOpenEarliestFrame;
        private int tutorialStepIndex;
        private Rect lastUtilityAudioPauseClusterRect;
        private GraphicRaycaster cachedHudGraphicRaycaster;
        private bool disabledHudGraphicRaycasterForTutorial;
        private SpikeInteractiveTutorialDirector interactiveTutorialDirector;
        private int consecutiveRejects;
        private long tickCounter;
        private NativeSimData lastNativeSnapshot;
        private TickRecord lastTick;

        // Optional API v2 JSON diagnostics (only fetched on demand, e.g. F1 overlay visible)
        private bool apiV2Available;
        private string nativeApiStatus = "not probed";
        private SimSnapshotSchema snapshotSchema;
        private SimSnapshotData decodedSnapshot;
        private int decodeFailureCount;
        private int validationIssueCount;
        private int tickMismatchCount;

        public event Action<TickRecord> OnTick;

        public RunState State => state;
        public string FatalError => fatalError;
        public bool IsInitialized => state == RunState.Running;
        public SimulationDataTable DataTable => dataTable;
        public CharacterStateTable StateTable => stateTable;
        public SpikeInputAdapter InputAdapter => inputAdapter;
        public TickRecord LastTick => lastTick;
        public NativeSimData LastNativeSnapshot => lastNativeSnapshot;
        public long TickCounter => tickCounter;
        /// <summary>When true FixedUpdate does not tick (used only by tests that step manually).</summary>
        public bool ManualTickMode
        {
            get => manualTickMode;
            set
            {
                bool enteringManualMode = !manualTickMode && value;
                manualTickMode = value;
                if (manualTickMode && (isTutorialActive || tutorialPendingAutoOpen))
                {
                    tutorialPendingAutoOpen = false;
                    DismissTutorial(markCompleted: false);
                }
                if (enteringManualMode && IsInteractiveTutorialActive)
                {
                    StopInteractiveTutorial(restoreNormalMatch: false);
                }
                SyncUnityTimeScaleWithPauseState();
            }
        }
        public bool ShowHud { get => showHud; set => showHud = value; }
        public bool ShowInputTraceHud => showInputTraceHud;
        public bool MatchStarted => matchStarted;
        public bool IsPaused => isPaused || isTutorialActive || isMetaResultActive;
        public bool IsMetaResultActive => isMetaResultActive;
        public bool IsExhibitionResultActive => isExhibitionResultActive;
        public bool IsTutorialActive => isTutorialActive;
        public int CurrentTutorialStepIndex => tutorialStepIndex;
        public bool IsInteractiveTutorialActive => interactiveTutorialDirector != null && interactiveTutorialDirector.IsActive;
        public SpikeInteractiveTutorialDirector InteractiveTutorialDirector => interactiveTutorialDirector;
        public bool IsBgmMuted => ResolveIsBgmMuted();
        public bool IsSfxMuted => ResolveIsSfxMuted();
        public float BgmVolume => ResolveBgmVolume();
        public float SfxVolume => ResolveSfxVolume();
        public bool AudioMuted => IsBgmMuted && IsSfxMuted;

        // Diagnostics overlay API
        public bool ApiV2Available => apiV2Available;
        public string NativeApiStatus => nativeApiStatus;
        public SimSnapshotSchema SnapshotSchema => snapshotSchema;
        public SimSnapshotData DecodedSnapshot => decodedSnapshot;
        public int DecodeFailureCount => decodeFailureCount;
        public int ValidationIssueCount => validationIssueCount;
        public int CrossCheckMismatchCount => 0;
        public int TickMismatchCount => tickMismatchCount;
        public SimComparisonResult LastCrossCheck => null;

        private static readonly UnityEngine.Events.UnityAction<UnityEngine.SceneManagement.Scene, UnityEngine.SceneManagement.LoadSceneMode>
            CachedSceneLoadedFpsHandler = OnAnySceneLoadedEnforceFps;
        private static readonly Action<bool> CachedFocusChangedFpsHandler = OnAppFocusChangedEnforceFps;

        public static void EnforceGlobal60FpsPolicy()
        {
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = TargetFrameRate60;
            Time.fixedDeltaTime = TickSeconds;
            UnityEngine.Rendering.OnDemandRendering.renderFrameInterval = 1;
        }

        private static void RegisterGlobal60FpsHooks()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= CachedSceneLoadedFpsHandler;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += CachedSceneLoadedFpsHandler;
            Application.focusChanged -= CachedFocusChangedFpsHandler;
            Application.focusChanged += CachedFocusChangedFpsHandler;
        }

        private static void OnAnySceneLoadedEnforceFps(
            UnityEngine.SceneManagement.Scene scene,
            UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            _ = scene;
            _ = mode;
            EnforceGlobal60FpsPolicy();
        }

        private static void OnAppFocusChangedEnforceFps(bool hasFocus)
        {
            _ = hasFocus;
            EnforceGlobal60FpsPolicy();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null; // domain reload is disabled in this project (EnterPlayModeOptions)
            hasSessionAttackServeConfig = false;
            sessionAttackServeConfig = NativeAttackServeConfig.Default;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= CachedSceneLoadedFpsHandler;
            Application.focusChanged -= CachedFocusChangedFpsHandler;
            EnforceGlobal60FpsPolicy();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void EnforceGlobal60FpsBeforeSceneLoad()
        {
            RegisterGlobal60FpsHooks();
            EnforceGlobal60FpsPolicy();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnforceGlobal60FpsAfterSceneLoad()
        {
            RegisterGlobal60FpsHooks();
            EnforceGlobal60FpsPolicy();
        }

        private void Awake()
        {
            useGUILayout = false;
            EnforceGlobal60FpsPolicy();
            if (Instance != null && Instance != this)
            {
                // Debug.LogError("[SpikeSimulationManager] A second manager was found; it is disabled so only one native runtime exists.", this);
                enabled = false;
                return;
            }
            Instance = this;
            state = RunState.Starting;
            fatalError = null;
            isPaused = false;
            isMetaResultActive = false;
            isExhibitionResultActive = false;
            hasActiveSelfTestComponent = DetectSelfTestComponentInSceneOnce();
            isTutorialActive = false;
            tutorialPendingAutoOpen = false;
            hasAutoShownTutorialThisPlaySession = false;
            tutorialStepIndex = 0;
            hasInitializedFromAudioPresenter = false;
            hasPendingFallbackAudioSync = false;
            cachedHudGraphicRaycaster = null;
            disabledHudGraphicRaycasterForTutorial = false;
            RefreshInputTraceEnvironmentFlag();

            // Native code advances 1/60 s per Get_data call; drive it at the same rate.
            Time.fixedDeltaTime = TickSeconds;

            if (inputAdapter == null) inputAdapter = GetComponent<SpikeInputAdapter>();
            if (dataTable == null) dataTable = GetComponent<SimulationDataTable>();
            if (dataTable == null) dataTable = FindAnyObjectByType<SimulationDataTable>();
            if (dataTable == null) dataTable = gameObject.AddComponent<SimulationDataTable>();
            SimulationDataTable.SetInstance(dataTable);
            if (stateTable == null) stateTable = FindAnyObjectByType<CharacterStateTable>(FindObjectsInactive.Include);
            dataTable.ResetTable();
            BindHudSnapshot();

            string streamingPath = System.IO.Path.Combine(Application.streamingAssetsPath, ButtonMappingConfig.FileName);
            if (!streamingPath.Contains("://") && System.IO.File.Exists(streamingPath))
            {
                try
                {
                    var cfg = ButtonMappingConfig.Parse(System.IO.File.ReadAllText(streamingPath), streamingPath);
                    CompleteNativeInitialization(cfg);
                }
                catch (Exception ex)
                {
                    Fail("Button mapping: " + ex.Message);
                }
            }
        }

        private IEnumerator Start()
        {
            if (Instance != this || state == RunState.Running || state == RunState.Failed) yield break;

            ButtonMappingConfig mapping = null;
            string mappingError = null;
            yield return ButtonMappingConfig.Load((cfg, err) => { mapping = cfg; mappingError = err; });
            if (mapping == null)
            {
                Fail("Button mapping: " + (mappingError ?? "unknown error"));
                yield break;
            }

            string metaStreamingPath = System.IO.Path.Combine(Application.streamingAssetsPath, MetaConfigFileName);
            bool isPackagedStreamingPath = metaStreamingPath.Contains("://");
            bool hasAndroidMultiplier = false;
            float parsedMultiplier = 0f;

            if (isPackagedStreamingPath)
            {
                using (UnityWebRequest req = UnityWebRequest.Get(metaStreamingPath))
                {
                    yield return req.SendWebRequest();
                    if (req.result == UnityWebRequest.Result.Success)
                    {
                        string metaJson = req.downloadHandler.text;
                        if (!string.IsNullOrEmpty(metaJson))
                        {
                            try
                            {
                                string persistentMetaPath = System.IO.Path.Combine(Application.persistentDataPath, MetaConfigFileName);
                                System.IO.File.WriteAllText(persistentMetaPath, metaJson);
                            }
                            catch { }

                            hasAndroidMultiplier = TryParseMultiplierReality(metaJson, out parsedMultiplier);
                        }
                    }
                }
            }

            bool deferStep = isPackagedStreamingPath && hasAndroidMultiplier;
            CompleteNativeInitialization(mapping, deferInitialStep: deferStep);
            if (state == RunState.Running && deferStep)
            {
                SpikeNativeBridge.SetMultiplierReality(parsedMultiplier);
                SpikeNativeBridge.Sim_Reset();
                ApplyMatchStatsToNative();
                ApplyPersistentAudioSettings();
                InitializeAndSyncAttackServeConfigWithCppRam();
                StepOnce();
                AutoStartTutorialOrScheduleIfEligible();
            }
        }

        private static bool TryParseMultiplierReality(string json, out float multiplier)
        {
            multiplier = 0f;
            if (string.IsNullOrWhiteSpace(json)) return false;
            Match match = MultiplierRealityRegex.Match(json);
            if (!match.Success) return false;
            if (!float.TryParse(match.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float val))
                return false;
            if (float.IsNaN(val) || float.IsInfinity(val) || val <= MinValidMultiplierReality)
                return false;
            multiplier = val;
            return true;
        }

        private void CompleteNativeInitialization(ButtonMappingConfig mapping, bool deferInitialStep = false)
        {
            string abiProblem = NativeAbiLayout.Validate();
            if (abiProblem != null)
            {
                Fail("Managed/native ABI mismatch: " + abiProblem);
                return;
            }

            inputAdapter.Configure(mapping);
            // Debug.Log("[SpikeSimulationManager] Button mapping loaded: " + mapping);

            try
            {
                string seedText = Environment.GetEnvironmentVariable("SPIKE_SIM_SEED");
                if (!string.IsNullOrEmpty(seedText) && uint.TryParse(seedText, out uint seed))
                {
                    SpikeNativeBridge.Sim_SeedRandom(seed);
                    // Debug.Log($"[SpikeSimulationManager] Native RNG seeded with {seed}");
                }

                if (!SpikeNativeBridge.Sim_Initialize(mapping.NativePath))
                {
                    Fail($"Sim_Initialize returned false for config '{mapping.NativePath}'");
                    return;
                }
                nativeInitialized = true;
                apiV2Available = SpikeNativeJson.ProbeApiV2(out nativeApiStatus);
            }
            catch (DllNotFoundException ex)
            {
                Fail("Native library SpikeCrossCore not found: " + ex.Message);
                return;
            }
            catch (EntryPointNotFoundException ex)
            {
                Fail("Native library is missing an export: " + ex.Message);
                return;
            }

            dataTable.ResetTable();
            hudSnapshotReady = false;
            tickCounter = 0;
            consecutiveRejects = 0;
            state = RunState.Running;
            matchStarted = true;
            ApplyMatchStatsToNative();
            ApplyPersistentAudioSettings();
            InitializeAndSyncAttackServeConfigWithCppRam();
            if (!deferInitialStep)
            {
                // Commit one baseline snapshot so court entities render behind the pre-match lobby and DataTable is initialized immediately.
                StepOnce();
                AutoStartTutorialOrScheduleIfEligible();
            }
            EnsureAiControllerSwitcherAttachedIfEligible();
            // Debug.Log($"[SpikeSimulationManager] Native simulation running (fixedDeltaTime={Time.fixedDeltaTime:F5}, {nativeApiStatus}, matchStarted={matchStarted}).");
        }

        /// <summary>Dismisses the pre-match lobby screen and starts real-time match stepping from a fresh reset.</summary>
        public void StartMatch()
        {
            matchStarted = true;
            isPaused = false;
            isExhibitionResultActive = false;
            SetGameplayHudRaycastBlocked(false);
            SyncUnityTimeScaleWithPauseState();
            ResetMatch();
            StepOnce();
            AutoStartTutorialOrScheduleIfEligible();
            // Debug.Log("[SpikeSimulationManager] Match started by player.");
        }

        private void AutoStartTutorialOrScheduleIfEligible()
        {
            if (SpikeMetaSession.Mode == MetaMatchMode.PvE && SpikeMetaSession.IsActiveStageTutorial)
            {
                StartInteractiveTutorial(Mathf.Clamp(SpikeMetaSession.ActiveTutorialStageIndex, 0, 2));
                return;
            }

            UnityEngine.SceneManagement.Scene activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (SpikeMetaSession.TryGetTutorialStageIndexFromSceneName(activeScene.name, out int sceneTutorialStage))
            {
                EnsurePvETutorialSessionConfiguredForDirectScenePlay(sceneTutorialStage);
                StartInteractiveTutorial(sceneTutorialStage);
                return;
            }

            if (interactiveTutorialDirector == null)
            {
                interactiveTutorialDirector = GetComponent<SpikeInteractiveTutorialDirector>();
            }
            if (interactiveTutorialDirector != null && interactiveTutorialDirector.AutoStartForDedicatedTutorialScene)
            {
                int directorStage = interactiveTutorialDirector.DedicatedSceneStageIndex;
                EnsurePvETutorialSessionConfiguredForDirectScenePlay(directorStage);
                StartInteractiveTutorial(directorStage);
                return;
            }

            if (SpikeMetaSession.Mode == MetaMatchMode.Tutorial)
            {
                StartInteractiveTutorial(SpikeMetaSession.TutorialInitialStageIndex);
                return;
            }

            ScheduleStartOfGameTutorialIfEligible();
        }

        private static void EnsurePvETutorialSessionConfiguredForDirectScenePlay(int tutorialStageIndex)
        {
            int clampedStage = Mathf.Clamp(tutorialStageIndex, 0, 2);
            if (SpikeMetaSession.Mode == MetaMatchMode.None)
            {
                SpikeMetaDataService svc = SpikeMetaDataService.Instance;
                if (svc != null)
                {
                    svc.EnsureInitialized();
                    string stageId = SpikeMetaSession.GetTutorialPvEStageId(clampedStage);
                    StageProgressData prog = svc.GetStageProgress(stageId);
                    if (prog != null && !prog.unlocked)
                    {
                        prog.unlocked = true;
                    }
                    if (SpikeMetaSession.ConfigurePvEMatch(svc, stageId, out _))
                    {
                        return;
                    }
                }
                SpikeMetaSession.ConfigureTutorialMatch(clampedStage, MetaReturnPanel.Home);
            }
        }

        public bool IsMatchStarted => matchStarted;
        public bool PublicIsBgmMuted => ResolveIsBgmMuted();
        public bool PublicIsSfxMuted => ResolveIsSfxMuted();
        public float PublicBgmVolume => ResolveBgmVolume();
        public float PublicSfxVolume => ResolveSfxVolume();

        public void SetPaused(bool paused)
        {
            if (state != RunState.Running) return;
            bool changed = isPaused != paused;
            isPaused = paused;
            SyncUnityTimeScaleWithPauseState();
            if (changed)
            {
                Network.Tracking.GameTrackingManager.NotifyMatchPauseChanged(paused, "menu");
            }
        }

        public void EnterCustomHudEditMode()
        {
            isPaused = false;
            UIButtonInputTest.SetLayoutEditMode(true);
            SyncUnityTimeScaleWithPauseState();
        }

        public void ExitMatchToMainMenu()
        {
            Network.FirebaseMatchLogReporter.NotifyActiveMatchTerminated("exit_menu");
            MetaReturnPanel returnPanel = SpikeMetaSession.Mode == MetaMatchMode.Tutorial
                ? SpikeMetaSession.ReturnPanelOnExit
                : MetaReturnPanel.Home;
            StopInteractiveTutorial(restoreNormalMatch: false);
            SpikeNativeBridge.SetTutorialMode(false, false, false);
            isPaused = false;
            ClearPendingMatchEndSettleState();
            isMetaResultActive = false;
            isExhibitionResultActive = false;
            SetGameplayHudRaycastBlocked(false);
            Time.timeScale = 1f;
            SpikeMetaSession.ClearActiveMatch();
            SpikeMetaSession.ReturnToMainMenu(returnPanel);
        }

        public void StartInteractiveTutorial(int initialStageIndex = 0)
        {
            if (isTutorialActive || tutorialPendingAutoOpen)
            {
                DismissTutorial(markCompleted: false);
            }
            if (UIButtonInputTest.IsLayoutEditMode)
            {
                UIButtonInputTest.SetLayoutEditMode(false);
            }
            ClearPendingMatchEndSettleState();
            isMetaResultActive = false;
            isExhibitionResultActive = false;
            SetPaused(false);
            SetGameplayHudRaycastBlocked(false);
            if (Application.isPlaying)
            {
                Time.timeScale = 1f;
            }
            if (interactiveTutorialDirector == null)
            {
                interactiveTutorialDirector = GetComponent<SpikeInteractiveTutorialDirector>();
                if (interactiveTutorialDirector == null)
                {
                    interactiveTutorialDirector = gameObject.AddComponent<SpikeInteractiveTutorialDirector>();
                }
            }
            interactiveTutorialDirector.BeginTutorial(initialStageIndex);
        }

        public void StopInteractiveTutorial(bool restoreNormalMatch = true)
        {
            if (interactiveTutorialDirector != null)
            {
                interactiveTutorialDirector.EndTutorial(restoreNormalMatch);
            }
            SpikeNativeBridge.SetTutorialMode(false, false, false);
        }

        private void ClearPendingMatchEndSettleState()
        {
            isPendingMetaMatchEnd = false;
            pendingMetaMatchEndTicks = 0;
            pendingMetaLeftScore = 0;
            pendingMetaRightScore = 0;
            isPendingExhibitionEnd = false;
            pendingExhibitionEndRemainingSeconds = 0f;
        }

        public void EnterMetaMatchResultFreeze()
        {
            ClearPendingMatchEndSettleState();
            isPaused = false;
            isExhibitionResultActive = false;
            isMetaResultActive = true;
            if (inputAdapter != null)
            {
                inputAdapter.ClearInjected();
            }
            SetGameplayHudRaycastBlocked(true);
            SyncUnityTimeScaleWithPauseState();
        }

        public void ExitMetaMatchResultFreeze()
        {
            ClearPendingMatchEndSettleState();
            isMetaResultActive = false;
            SetGameplayHudRaycastBlocked(false);
            SyncUnityTimeScaleWithPauseState();
        }

        public void EnterExhibitionMatchResultFreeze()
        {
            if (dataTable != null && dataTable.IsInitialized)
            {
                var rec = dataTable.MatchRecord;
                Network.FirebaseMatchLogReporter.NotifyActiveMatchCompleted(rec.leftScore, rec.rightScore);
            }
            ClearPendingMatchEndSettleState();
            isPaused = false;
            isExhibitionResultActive = true;
            if (inputAdapter != null)
            {
                inputAdapter.ClearInjected();
            }
            SetGameplayHudRaycastBlocked(true);
            SyncUnityTimeScaleWithPauseState();
        }

        public void ExitExhibitionMatchResultFreeze()
        {
            ClearPendingMatchEndSettleState();
            isExhibitionResultActive = false;
            SetGameplayHudRaycastBlocked(false);
            SyncUnityTimeScaleWithPauseState();
        }

        public void RestartActiveMetaMatchInPlace()
        {
            Spike.UI.Meta.SpikeSceneTransitionCleaner.PurgeBeforeSceneOrMatchSwitch(unloadUnusedAssets: true, isInPlaceCourtSwitch: true);
            ClearPendingMatchEndSettleState();
            isPaused = false;
            isMetaResultActive = false;
            isExhibitionResultActive = false;
            SetGameplayHudRaycastBlocked(false);
            SyncUnityTimeScaleWithPauseState();
            ResetMatch();
            StepOnce();
        }

        private void ApplyMatchStatsToNative()
        {
            SpikeNativeBridge.TrySetCharacterStats(
                Teammate1EntityId,
                DefaultBenchCharacterStat,
                DefaultBenchCharacterStat,
                DefaultBenchCharacterStat,
                DefaultBenchCharacterStat);
            SpikeNativeBridge.TrySetCharacterStats(
                Teammate2EntityId,
                DefaultBenchCharacterStat,
                DefaultBenchCharacterStat,
                DefaultBenchCharacterStat,
                DefaultBenchCharacterStat);
            SpikeNativeBridge.TrySetCharacterStats(
                Opponent2EntityId,
                DefaultBenchCharacterStat,
                DefaultBenchCharacterStat,
                DefaultBenchCharacterStat,
                DefaultBenchCharacterStat);
            SpikeNativeBridge.TrySetCharacterStats(
                Opponent3EntityId,
                DefaultBenchCharacterStat,
                DefaultBenchCharacterStat,
                DefaultBenchCharacterStat,
                DefaultBenchCharacterStat);

            if (SpikeMetaSession.IsMetaMatchActive && SpikeMetaSession.ApplySessionStatsToNative())
            {
                return;
            }

            SpikeNativeBridge.TrySetCharacterStats(
                PlayerEntityId,
                DefaultDirectPlayerAttack,
                DefaultDirectPlayerDefense,
                DefaultDirectPlayerSpeed,
                DefaultDirectPlayerJump);
            SpikeNativeBridge.TrySetCharacterStats(
                Opponent1EntityId,
                DefaultDirectOpponentAttack,
                DefaultDirectOpponentDefense,
                DefaultDirectOpponentSpeed,
                DefaultDirectOpponentJump);
        }

        private void ApplyPersistentAudioSettings()
        {
            Spike.Meta.SpikeSettingsData cfg = Spike.Meta.SpikeSettingsService.Instance.Current;
            if (cfg == null) return;

            float bgmVol = Mathf.Clamp01(cfg.bgmVolume);
            float sfxVol = Mathf.Clamp01(cfg.sfxVolume);
            fallbackBgmVolume = bgmVol;
            fallbackBgmMuted = cfg.bgmMuted;
            fallbackSfxVolume = sfxVol;
            fallbackSfxMuted = cfg.sfxMuted;

            BallFeedbackPresenter presenter = BallFeedbackPresenter.Instance;
            if (presenter != null)
            {
                presenter.SetBgmVolume(bgmVol);
                presenter.SetBgmMuted(cfg.bgmMuted);
                presenter.SetSfxVolume(sfxVol);
                presenter.SetSfxMuted(cfg.sfxMuted);
                hasPendingFallbackAudioSync = false;
                hasInitializedFromAudioPresenter = true;
            }
            else
            {
                hasPendingFallbackAudioSync = true;
            }
        }

        public void TogglePause()
        {
            if (!matchStarted || state != RunState.Running || isMetaResultActive || isExhibitionResultActive) return;
            if (isTutorialActive)
            {
                DismissTutorial();
                return;
            }
            if (UIButtonInputTest.IsLayoutEditMode)
            {
                UIButtonInputTest.SetLayoutEditMode(false);
            }
            isPaused = !isPaused;
            SyncUnityTimeScaleWithPauseState();
        }

        public void OpenTutorial()
        {
            if (!Application.isPlaying || ManualTickMode || Application.isBatchMode)
            {
                tutorialPendingAutoOpen = false;
                isTutorialActive = false;
                return;
            }
            tutorialPendingAutoOpen = false;
            isPaused = false;
            if (UIButtonInputTest.IsLayoutEditMode)
            {
                UIButtonInputTest.SetLayoutEditMode(false);
            }
            tutorialStepIndex = 0;
            isTutorialActive = true;
            if (inputAdapter != null)
            {
                inputAdapter.ClearInjected();
            }
            SetGameplayHudRaycastBlocked(true);
            SyncUnityTimeScaleWithPauseState();
        }

        public void DismissTutorial(bool markCompleted = true)
        {
            bool wasOpenOrPending = isTutorialActive || tutorialPendingAutoOpen;
            tutorialPendingAutoOpen = false;
            isTutorialActive = false;
            if (markCompleted && wasOpenOrPending)
            {
                SpikeMetaDataService metaSvc = SpikeMetaDataService.Instance;
                PlayerSaveData save = metaSvc != null ? metaSvc.CurrentSave : null;
                if (save != null && !save.hasCompletedTutorial)
                {
                    save.hasCompletedTutorial = true;
                    metaSvc.Save();
                }
            }
            SetGameplayHudRaycastBlocked(false);
            SyncUnityTimeScaleWithPauseState();
        }

        private static bool DetectSelfTestComponentInSceneOnce()
        {
            var behaviours = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude);
            for (int i = 0; i < behaviours.Length; i++)
            {
                MonoBehaviour mb = behaviours[i];
                if (mb == null || !mb.isActiveAndEnabled) continue;
                string typeName = mb.GetType().Name;
                if (typeName.IndexOf("SelfTest", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            return false;
        }

        private bool IsAutomatedTestActive()
        {
            if (!Application.isPlaying || ManualTickMode || Application.isBatchMode)
            {
                return true;
            }
            if (inputAdapter != null && inputAdapter.InjectionExclusive)
            {
                return true;
            }
            if (SpikeMetaSession.CustomSceneLoader != null)
            {
                return true;
            }
            return hasActiveSelfTestComponent;
        }

        private void ScheduleStartOfGameTutorialIfEligible()
        {
            if (SpikeMetaSession.Mode == MetaMatchMode.Tutorial ||
                SpikeMetaSession.IsActiveStageTutorial ||
                IsInteractiveTutorialActive)
            {
                return;
            }
            if (hasAutoShownTutorialThisPlaySession) return;
            if (!SpikeMetaSession.IsMetaMatchActive || SpikeMetaSession.Mode != MetaMatchMode.PvE)
            {
                return;
            }
            if (IsAutomatedTestActive() || !matchStarted)
            {
                tutorialPendingAutoOpen = false;
                isTutorialActive = false;
                return;
            }

            SpikeMetaDataService metaSvc = SpikeMetaDataService.Instance;
            PlayerSaveData save = metaSvc != null ? metaSvc.CurrentSave : null;
            if (save == null || save.hasCompletedTutorial)
            {
                return;
            }

            StageBaseData firstStage = (metaSvc.BaseData?.stages != null && metaSvc.BaseData.stages.Count > 0)
                ? metaSvc.BaseData.stages[0]
                : null;
            StageBaseData activeStage = metaSvc.BaseData?.GetStage(SpikeMetaSession.StageId);
            bool isFirstPvEStage = activeStage == null ||
                                   activeStage.stageNumber <= 1 ||
                                   (firstStage != null && string.Equals(activeStage.id, firstStage.id, StringComparison.Ordinal));
            if (!isFirstPvEStage)
            {
                return;
            }

            hasAutoShownTutorialThisPlaySession = true;
            tutorialStepIndex = 0;
            tutorialPendingAutoOpen = true;
            tutorialAutoOpenEarliestFrame = Time.frameCount + 1;
            SyncUnityTimeScaleWithPauseState();
        }

        private void SetGameplayHudRaycastBlocked(bool blocked)
        {
            if (blocked)
            {
                if (cachedHudGraphicRaycaster == null && ActionButtonLayoutController.Instance != null)
                {
                    Canvas hudCanvas = ActionButtonLayoutController.Instance.GetComponentInParent<Canvas>();
                    if (hudCanvas != null)
                    {
                        cachedHudGraphicRaycaster = hudCanvas.GetComponent<GraphicRaycaster>();
                    }
                }
                if (cachedHudGraphicRaycaster != null && cachedHudGraphicRaycaster.enabled)
                {
                    cachedHudGraphicRaycaster.enabled = false;
                    disabledHudGraphicRaycasterForTutorial = true;
                }
            }
            else
            {
                if (disabledHudGraphicRaycasterForTutorial && cachedHudGraphicRaycaster != null)
                {
                    cachedHudGraphicRaycaster.enabled = true;
                }
                disabledHudGraphicRaycasterForTutorial = false;
            }
        }

        private void SyncUnityTimeScaleWithPauseState()
        {
            if (!Application.isPlaying) return;
            bool shouldPauseTime = !ManualTickMode && state == RunState.Running &&
                                   (isPaused || isMetaResultActive || isExhibitionResultActive || isTutorialActive || tutorialPendingAutoOpen || UIButtonInputTest.IsLayoutEditMode);
            if (shouldPauseTime)
            {
                if (Time.timeScale > 0f) Time.timeScale = 0f;
            }
            else if (Time.timeScale == 0f)
            {
                Time.timeScale = 1f;
            }
        }

        private void SyncAudioPresenterIfReady()
        {
            BallFeedbackPresenter presenter = BallFeedbackPresenter.Instance;
            if (presenter == null) return;

            if (hasPendingFallbackAudioSync)
            {
                presenter.SetBgmVolume(fallbackBgmVolume);
                presenter.SetBgmMuted(fallbackBgmMuted);
                presenter.SetSfxVolume(fallbackSfxVolume);
                presenter.SetSfxMuted(fallbackSfxMuted);
                hasPendingFallbackAudioSync = false;
                hasInitializedFromAudioPresenter = true;
                return;
            }

            if (!hasInitializedFromAudioPresenter)
            {
                fallbackBgmMuted = presenter.IsBgmMuted;
                fallbackBgmVolume = presenter.BgmVolume;
                fallbackSfxMuted = presenter.IsSfxMuted;
                fallbackSfxVolume = presenter.SfxVolume;
                hasInitializedFromAudioPresenter = true;
            }
        }

        private bool ResolveIsBgmMuted()
        {
            SyncAudioPresenterIfReady();
            BallFeedbackPresenter presenter = BallFeedbackPresenter.Instance;
            if (presenter != null)
            {
                fallbackBgmMuted = presenter.IsBgmMuted;
            }
            return fallbackBgmMuted;
        }

        private bool ResolveIsSfxMuted()
        {
            SyncAudioPresenterIfReady();
            BallFeedbackPresenter presenter = BallFeedbackPresenter.Instance;
            if (presenter != null)
            {
                fallbackSfxMuted = presenter.IsSfxMuted;
            }
            return fallbackSfxMuted;
        }

        private float ResolveBgmVolume()
        {
            SyncAudioPresenterIfReady();
            BallFeedbackPresenter presenter = BallFeedbackPresenter.Instance;
            if (presenter != null)
            {
                fallbackBgmVolume = presenter.BgmVolume;
            }
            return fallbackBgmVolume;
        }

        private float ResolveSfxVolume()
        {
            SyncAudioPresenterIfReady();
            BallFeedbackPresenter presenter = BallFeedbackPresenter.Instance;
            if (presenter != null)
            {
                fallbackSfxVolume = presenter.SfxVolume;
            }
            return fallbackSfxVolume;
        }

        public void SetBgmMuted(bool muted)
        {
            SyncAudioPresenterIfReady();
            fallbackBgmMuted = muted;
            BallFeedbackPresenter presenter = BallFeedbackPresenter.Instance;
            if (presenter != null)
            {
                presenter.SetBgmMuted(muted);
                hasInitializedFromAudioPresenter = true;
            }
            else
            {
                hasPendingFallbackAudioSync = true;
            }
            Spike.Meta.SpikeSettingsService.Instance.SetBgmMuted(muted);
        }

        public void ToggleBgmMuted()
        {
            SetBgmMuted(!ResolveIsBgmMuted());
        }

        public void SetBgmVolume(float volume01)
        {
            SyncAudioPresenterIfReady();
            float clamped = Mathf.Clamp01(volume01);
            fallbackBgmVolume = clamped;
            BallFeedbackPresenter presenter = BallFeedbackPresenter.Instance;
            if (presenter != null)
            {
                presenter.SetBgmVolume(clamped);
                hasInitializedFromAudioPresenter = true;
            }
            else
            {
                hasPendingFallbackAudioSync = true;
            }
            Spike.Meta.SpikeSettingsService.Instance.SetBgmVolume(clamped);
        }

        public void SetSfxMuted(bool muted)
        {
            SyncAudioPresenterIfReady();
            fallbackSfxMuted = muted;
            BallFeedbackPresenter presenter = BallFeedbackPresenter.Instance;
            if (presenter != null)
            {
                presenter.SetSfxMuted(muted);
                hasInitializedFromAudioPresenter = true;
            }
            else
            {
                hasPendingFallbackAudioSync = true;
            }
            Spike.Meta.SpikeSettingsService.Instance.SetSfxMuted(muted);
        }

        public void ToggleSfxMuted()
        {
            SetSfxMuted(!ResolveIsSfxMuted());
        }

        public void SetSfxVolume(float volume01)
        {
            SyncAudioPresenterIfReady();
            float clamped = Mathf.Clamp01(volume01);
            fallbackSfxVolume = clamped;
            BallFeedbackPresenter presenter = BallFeedbackPresenter.Instance;
            if (presenter != null)
            {
                presenter.SetSfxVolume(clamped);
                hasInitializedFromAudioPresenter = true;
            }
            else
            {
                hasPendingFallbackAudioSync = true;
            }
            Spike.Meta.SpikeSettingsService.Instance.SetSfxVolume(clamped);
        }

        public void ToggleAudioMute()
        {
            bool shouldMuteBoth = !ResolveIsBgmMuted() || !ResolveIsSfxMuted();
            SetBgmMuted(shouldMuteBoth);
            SetSfxMuted(shouldMuteBoth);
        }

        private void FixedUpdate()
        {
            if (state != RunState.Running || ManualTickMode || !matchStarted ||
                isPaused || isMetaResultActive || isExhibitionResultActive || isTutorialActive || tutorialPendingAutoOpen || UIButtonInputTest.IsLayoutEditMode)
            {
                return;
            }
            StepOnce();
        }

        /// <summary>
        /// Runs exactly one native tick through the real pipeline. Returns true if the snapshot was committed.
        /// </summary>
        public bool StepOnce()
        {
            if (state != RunState.Running) return false;
            if (inputAdapter != null && inputAdapter.Mapping == null)
            {
                string streamingPath = System.IO.Path.Combine(Application.streamingAssetsPath, ButtonMappingConfig.FileName);
                if (!streamingPath.Contains("://") && System.IO.File.Exists(streamingPath))
                    inputAdapter.Configure(ButtonMappingConfig.Parse(System.IO.File.ReadAllText(streamingPath), streamingPath));
            }

            bool inputTraceEnvEnabled = IsInputTraceEnvironmentEnabled();
            bool shouldBuildTraceSummary = inputTraceEnvEnabled;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            shouldBuildTraceSummary |= showInputTraceHud && inputTraceEnvEnabled;
#endif
            SimulationEntityRecord playerBefore = default;
            SimulationEntityRecord opponentBefore = default;
            bool hadPlayerBefore = inputTraceEnvEnabled && dataTable.TryGetEntity(0, out playerBefore);
            bool hadOpponentBefore = inputTraceEnvEnabled && dataTable.TryGetEntity(3, out opponentBefore);
            bool suppressInputsForMatchEndSettle =
                isPendingMetaMatchEnd ||
                isPendingExhibitionEnd ||
                (interactiveTutorialDirector != null && interactiveTutorialDirector.IsAwaitingFinalStageVictorySettle);
            NativeSimInput input = suppressInputsForMatchEndSettle ? default : inputAdapter.BuildInput();
            string sourceTrace = shouldBuildTraceSummary ? inputAdapter.BuildTraceSummary() : null;
            NativeSimData snap;
            string abiMethod = "Sim_CheckAndResetMatch";
            try
            {
                if (!isPendingMetaMatchEnd &&
                    SpikeMetaSession.IsMetaMatchActive &&
                    SpikeMetaSession.Mode != MetaMatchMode.Tutorial &&
                    !IsInteractiveTutorialActive)
                {
                    int resetResult = SpikeNativeBridge.Sim_CheckAndResetMatch();
                    if (resetResult < 0)
                    {
                        Fail($"Sim_CheckAndResetMatch returned {resetResult}");
                        return false;
                    }
                    if (resetResult == 1)
                    {
                        ApplyMatchStatsToNative();
                        SyncDefaultAttackServeMaxCWithCurrentReality();
                        dataTable.ResetTable();
                        hudSnapshotReady = false;
                        consecutiveRejects = 0;
                    }
                }

                abiMethod = "Get_data";
#if UNITY_EDITOR
                PushInspectorAttackServeConfigToCppRamIfChanged();
#endif
                snap = SpikeNativeBridge.Get_data(input);
            }
            catch (Exception ex)
            {
                Fail(abiMethod + " threw: " + ex.Message);
                return false;
            }

            ulong currentTick = snap.tick;
            RecordUpperLayerInputTrace(currentTick);

            tickCounter++;
            lastNativeSnapshot = snap;
            // UpdateFromNativeSnapshot atomically commits entities and fires OnSnapshotCommitted immediately
            // (driving same-phase CharacterDirectionConsumer.flipX) before SyncToCharacterStateTable runs.
            bool committed = dataTable.UpdateFromNativeSnapshot(snap);
            if (committed)
            {
                consecutiveRejects = 0;
                dataTable.SyncToCharacterStateTable(stateTable);
            }
            else if (++consecutiveRejects >= maxConsecutiveRejects)
            {
                Fail($"{consecutiveRejects} consecutive snapshots rejected; last reason: {dataTable.LastRejectReason}");
            }

            lastTick = new TickRecord
            {
                index = tickCounter,
                unityFrame = inputAdapter.LastSubmitFrame,
                submittedIds = inputAdapter.LastSubmittedIds,
                nativeStatus = snap.status,
                nativeTick = snap.tick,
                committed = committed,
                rejectReason = committed ? null : dataTable.LastRejectReason
            };
            OnTick?.Invoke(lastTick);
            bool skipSettlementForTutorial = SpikeMetaSession.Mode == MetaMatchMode.Tutorial || IsInteractiveTutorialActive;
            if (committed && !skipSettlementForTutorial && SpikeMetaSession.IsMetaMatchActive && !SpikeMetaSession.MatchSettled && !isMetaResultActive && dataTable != null && dataTable.IsInitialized)
            {
                var matchRec = dataTable.MatchRecord;
                int targetScore = Mathf.Max(1, SpikeMetaSession.TargetScore);
                if (!isPendingMetaMatchEnd)
                {
                    if (matchRec.leftScore >= targetScore || matchRec.rightScore >= targetScore)
                    {
                        if (ManualTickMode || matchEndResultDelayTicks <= 0)
                        {
                            Network.FirebaseMatchLogReporter.NotifyActiveMatchCompleted(matchRec.leftScore, matchRec.rightScore);
                            SpikeMetaSession.SettleActiveMatch(SpikeMetaDataService.Instance, matchRec.leftScore, matchRec.rightScore);
                            EnterMetaMatchResultFreeze();
                            Spike.UI.Meta.SpikeMatchResultOverlay.ShowForCurrentSession(this);
                        }
                        else
                        {
                            isPendingMetaMatchEnd = true;
                            pendingMetaMatchEndTicks = matchEndResultDelayTicks;
                            pendingMetaLeftScore = matchRec.leftScore;
                            pendingMetaRightScore = matchRec.rightScore;
                            if (inputAdapter != null)
                            {
                                inputAdapter.ClearInjected();
                            }
                            SetGameplayHudRaycastBlocked(true);
                            if (IsNearOrAtCppRallyResetAfterPoint())
                            {
                                CompletePendingMetaMatchEnd();
                            }
                        }
                    }
                }
                else
                {
                    if (matchRec.leftScore >= targetScore || matchRec.rightScore >= targetScore)
                    {
                        pendingMetaLeftScore = matchRec.leftScore;
                        pendingMetaRightScore = matchRec.rightScore;
                    }
                    pendingMetaMatchEndTicks--;
                    if (pendingMetaMatchEndTicks <= 0 || IsNearOrAtCppRallyResetAfterPoint(allowZeroStateFrame: true))
                    {
                        CompletePendingMetaMatchEnd();
                    }
                }
            }
            else if (committed && !skipSettlementForTutorial && !SpikeMetaSession.IsMetaMatchActive && !isExhibitionResultActive && dataTable != null && dataTable.IsInitialized)
            {
                var matchRec = dataTable.MatchRecord;
                if (!isPendingExhibitionEnd)
                {
                    if (matchRec.finished || matchRec.leftScore >= ExhibitionTargetScore || matchRec.rightScore >= ExhibitionTargetScore)
                    {
                        if (!IsAutomatedTestActive())
                        {
                            if (!ManualTickMode && exhibitionEndDelaySeconds > 0.001f && !IsNearOrAtCppRallyResetAfterPoint())
                            {
                                isPendingExhibitionEnd = true;
                                pendingExhibitionEndRemainingSeconds = exhibitionEndDelaySeconds;
                                if (inputAdapter != null)
                                {
                                    inputAdapter.ClearInjected();
                                }
                                SetGameplayHudRaycastBlocked(true);
                            }
                            else
                            {
                                EnterExhibitionMatchResultFreeze();
                            }
                        }
                    }
                }
                else if (IsNearOrAtCppRallyResetAfterPoint(allowZeroStateFrame: true))
                {
                    EnterExhibitionMatchResultFreeze();
                }
            }
            if (inputTraceEnvEnabled)
            {
                _ = sourceTrace;
                _ = hadPlayerBefore;
                _ = playerBefore;
                _ = hadOpponentBefore;
                _ = opponentBefore;
                bool hasPlayerAfter = dataTable.TryGetEntity(0, out var playerAfter);
                bool hasOpponentAfter = dataTable.TryGetEntity(3, out var opponentAfter);
                _ = hasPlayerAfter;
                _ = playerAfter;
                _ = hasOpponentAfter;
                _ = opponentAfter;
                // Debug.Log($"[P02_INPUT_TRACE] sourceAndMapping={sourceTrace} unityFrame={lastTick.unityFrame} managerTick={lastTick.index} nativeTick={lastTick.nativeTick} submittedIds={SpikeInputAdapter.DescribeIds(lastTick.submittedIds)} nativeStatus={lastTick.nativeStatus} committed={lastTick.committed} playerBefore={FormatTraceEntity(hadPlayerBefore, playerBefore)} playerAfter={FormatTraceEntity(hasPlayerAfter, playerAfter)} opponentBefore={FormatTraceEntity(hadOpponentBefore, opponentBefore)} opponentAfter={FormatTraceEntity(hasOpponentAfter, opponentAfter)}");
            }
            return committed;
        }

        public void RefreshInputTraceEnvironmentFlag()
        {
            cachedInputTraceEnvEnabled = string.Equals(
                Environment.GetEnvironmentVariable(InputTraceEnvVarName),
                InputTraceEnabledValue,
                StringComparison.Ordinal);
            hasCachedInputTraceEnv = true;
        }

        private bool IsInputTraceEnvironmentEnabled()
        {
            if (!hasCachedInputTraceEnv)
            {
                RefreshInputTraceEnvironmentFlag();
            }
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                RefreshInputTraceEnvironmentFlag();
            }
#endif
            return cachedInputTraceEnvEnabled;
        }

        private static string FormatTraceEntity(bool available, SimulationEntityRecord entity)
        {
            if (!available) return "unavailable";
            return $"id={entity.entityId},pos=({entity.posX:F2},{entity.posY:F2}),grounded={entity.isGrounded},jumpFrames={entity.jumpRemainingFrames},moveX={entity.moveX:F2},intent={entity.finalIntent},action={entity.actionStatus}";
        }

        private bool IsNearOrAtCppRallyResetAfterPoint(bool allowZeroStateFrame = false)
        {
            if (dataTable == null || !dataTable.IsInitialized)
            {
                return false;
            }
            if (!dataTable.TryGetEntity(SimulationDataTable.ENTITY_BALL, out SimulationEntityRecord endBall) ||
                !endBall.hasBallGameplayState)
            {
                return false;
            }
            if (endBall.stateFrame > 0 && endBall.stateFrame <= MatchEndPreResetSafetyBallStateFrame)
            {
                return true;
            }
            return allowZeroStateFrame && endBall.stateFrame == 0;
        }

        private void CompletePendingMetaMatchEnd()
        {
            int finalLeft = pendingMetaLeftScore;
            int finalRight = pendingMetaRightScore;
            Network.FirebaseMatchLogReporter.NotifyActiveMatchCompleted(finalLeft, finalRight);
            ClearPendingMatchEndSettleState();
            SpikeMetaSession.SettleActiveMatch(SpikeMetaDataService.Instance, finalLeft, finalRight);
            EnterMetaMatchResultFreeze();
            Spike.UI.Meta.SpikeMatchResultOverlay.ShowForCurrentSession(this);
        }

        /// <summary>Restarts the match: native Sim_Reset + empty table (tick restarts from 0).</summary>
        public void ResetMatch()
        {
            Network.FirebaseMatchLogReporter.NotifyActiveMatchTerminated("restart");
            if (IsInteractiveTutorialActive)
            {
                StopInteractiveTutorial(restoreNormalMatch: false);
            }
            SpikeNativeBridge.SetTutorialMode(false, false, false);
            Spike.UI.Meta.SpikeMatchResultOverlay.DismissIfPresent();
            ClearPendingMatchEndSettleState();
            isMetaResultActive = false;
            isExhibitionResultActive = false;
            if (!isTutorialActive && !tutorialPendingAutoOpen)
            {
                SetGameplayHudRaycastBlocked(false);
            }
            if (Application.isPlaying && !isPaused && !isTutorialActive && !tutorialPendingAutoOpen &&
                !UIButtonInputTest.IsLayoutEditMode && Time.timeScale == 0f)
            {
                Time.timeScale = 1f;
            }
            Presentation.Character.CharacterAnimationBinder.ResetAllActiveVisualStatesImmediate();
            if (!nativeInitialized) return;
            SpikeNativeBridge.Sim_Reset();
            ApplyMatchStatsToNative();
            ApplyPersistentAudioSettings();
            SyncDefaultAttackServeMaxCWithCurrentReality();
            PushInspectorAttackServeConfigToCppRamIfChanged();
            dataTable.ResetTable();
            Presentation.Character.CharacterAnimationBinder.ResetAllActiveVisualStatesImmediate();
            hudSnapshotReady = false;
            inputAdapter.ClearInjected();
            consecutiveRejects = 0;
            // Debug.Log("[SpikeSimulationManager] Match reset (Sim_Reset + table reset).");
        }

        private void Fail(string reason)
        {
            state = RunState.Failed;
            fatalError = reason;
            fatalErrorText = "Simulation stopped\n" + reason;
            Debug.LogError("[SpikeSimulationManager] FATAL scene=" +
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().name +
                " stage=" + (SpikeMetaSession.StageId ?? "none") + ": " + reason, this);
        }

        private void EnsureAiControllerSwitcherAttachedIfEligible()
        {
            if (!Application.isPlaying || Application.isBatchMode || ManualTickMode || hasActiveSelfTestComponent)
            {
                return;
            }
            if (inputAdapter != null && inputAdapter.InjectionExclusive)
            {
                return;
            }
            if (Spike.UI.Meta.SpikeAiControllerSwitcherPanel.Instance == null)
            {
                Spike.UI.Meta.SpikeAiControllerSwitcherPanel.EnsureAttached(this);
            }
        }

        private void Update()
        {
            if (Instance != this) return;
            EnsureAiControllerSwitcherAttachedIfEligible();
            SyncAudioPresenterIfReady();
#if UNITY_EDITOR
            PushInspectorAttackServeConfigToCppRamIfChanged();
#endif

            if (IsAutomatedTestActive())
            {
                if (tutorialPendingAutoOpen || isTutorialActive)
                {
                    tutorialPendingAutoOpen = false;
                    DismissTutorial(markCompleted: false);
                }
            }
            else if (tutorialPendingAutoOpen && matchStarted && state == RunState.Running)
            {
                bool layoutReady = ActionButtonLayoutController.Instance != null ||
                                   Time.frameCount >= tutorialAutoOpenEarliestFrame + TutorialMaxWaitFramesForHudController;
                if (Time.frameCount >= tutorialAutoOpenEarliestFrame && layoutReady)
                {
                    OpenTutorial();
                }
            }

            if (isTutorialActive && !disabledHudGraphicRaycasterForTutorial && ActionButtonLayoutController.Instance != null)
            {
                SetGameplayHudRaycastBlocked(true);
            }

            SyncUnityTimeScaleWithPauseState();

            if (isPendingExhibitionEnd && !isPaused)
            {
                float dt = Time.unscaledDeltaTime > 0.0001f ? Mathf.Min(0.1f, Time.unscaledDeltaTime) : Time.deltaTime;
                pendingExhibitionEndRemainingSeconds -= dt;
                if (pendingExhibitionEndRemainingSeconds <= 0f)
                {
                    EnterExhibitionMatchResultFreeze();
                }
            }

            if (isMetaResultActive)
            {
                return;
            }

            if (isExhibitionResultActive)
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (Input.GetKeyDown(KeyCode.R) && state == RunState.Running)
                {
                    StartMatch();
                }
#endif
                return;
            }

            if (isPendingMetaMatchEnd || isPendingExhibitionEnd)
            {
                return;
            }

            if (isTutorialActive)
            {
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    DismissTutorial();
                }
                return;
            }

            if (!matchStarted && state == RunState.Running &&
                (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
            {
                StartMatch();
                return;
            }
            if (matchStarted && state == RunState.Running &&
                (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)))
            {
                TogglePause();
                return;
            }
            if (Input.GetKeyDown(KeyCode.M))
            {
                ToggleAudioMute();
            }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (Input.GetKeyDown(KeyCode.R) && state == RunState.Running &&
                !(SpikeMetaSession.IsMetaMatchActive && SpikeMetaSession.Mode == MetaMatchMode.PvP))
            {
                matchStarted = true;
                isPaused = false;
                ResetMatch();
                StepOnce();
            }
#endif
        }

        private NativeAttackServeConfig GetInspectorAttackServeConfig()
        {
            return new NativeAttackServeConfig
            {
                baseA = attackServeBaseA,
                maxA = attackServeMaxA,
                baseC = attackServeBaseC,
                maxC = attackServeMaxC,
                totalStep = attackServeTotalStep,
                tossV0 = attackServeTossV0
            };
        }

        private void CacheAttackServeRamPointerHex(IntPtr ramPtr)
        {
            if (ramPtr != IntPtr.Zero && (ramPtr != lastCachedAttackServeRamPtr || string.IsNullOrEmpty(cppRamPointerAddress)))
            {
                lastCachedAttackServeRamPtr = ramPtr;
                cppRamPointerAddress = $"0x{ramPtr.ToInt64():X}";
            }
        }

        private void ApplyAttackServeConfigToInspectorFields(in NativeAttackServeConfig cfg, IntPtr ramPtr)
        {
            isApplyingExternalRamConfig = true;
            try
            {
                CacheAttackServeRamPointerHex(ramPtr);
                attackServeBaseA = cfg.baseA;
                attackServeMaxA = cfg.maxA;
                attackServeBaseC = cfg.baseC;
                attackServeMaxC = cfg.maxC;
                attackServeTotalStep = cfg.totalStep;
                attackServeTossV0 = cfg.tossV0;
                lastSyncedInspectorAttackServeConfig = cfg;
                hasLastSyncedInspectorAttackServeConfig = true;
            }
            finally
            {
                isApplyingExternalRamConfig = false;
            }
        }

        private void HandleExternalAttackServeConfigRamChanged(NativeAttackServeConfig cfg, IntPtr ramPtr)
        {
            if (isApplyingExternalRamConfig) return;
            ApplyAttackServeConfigToInspectorFields(in cfg, ramPtr);
            sessionAttackServeConfig = cfg;
            hasSessionAttackServeConfig = true;
            attackServeConfigInitializedFromCpp = true;
        }

        private static float ComputeTargetRawAttackServeMaxC()
        {
            float reality = Mathf.Max(0.1f, SpikeNativeBridge.GetMultiplierReality());
            float trajMult = Mathf.Max(0.1f, 1.0f + 0.5f * (reality - 1.0f));
            return AttackServeFloorSimY + (((TargetAttackServeBallTopMeters * AttackServePixelsPerMeter) - AttackServeBallHeightSimPx) / trajMult);
        }

        private static bool IsDefaultOrLegacyAttackServeMaxC(float val)
        {
            return Mathf.Abs(val - LegacyAttackServeMaxC) < 0.1f ||
                   Mathf.Abs(val - LegacyCppAttackServeMaxC) < 0.5f ||
                   Mathf.Abs(val - PreviousAttackServeMaxC) < 0.5f ||
                   Mathf.Abs(val - DefaultAttackServeMaxC) < 0.5f ||
                   Mathf.Abs(val - UnscaledAttackServeMaxC1x) < 0.5f;
        }

        private static void UpgradeLegacyAttackServeConfigFields(ref NativeAttackServeConfig cfg)
        {
            bool isLegacySplayedToss =
                Mathf.Abs(cfg.baseA - (-13.0f)) < 0.05f &&
                Mathf.Abs(cfg.maxA - (-9.5f)) < 0.05f &&
                Mathf.Abs(cfg.baseC - 425.0f) < 0.5f;
            if (isLegacySplayedToss)
            {
                cfg.baseA = DefaultAttackServeBaseA;
                cfg.maxA = DefaultAttackServeMaxA;
                cfg.baseC = DefaultAttackServeBaseC;
                cfg.totalStep = DefaultAttackServeTotalStep;
                cfg.tossV0 = DefaultAttackServeTossV0;
            }
        }

        private void SyncDefaultAttackServeMaxCWithCurrentReality()
        {
            float targetRawMaxC = ComputeTargetRawAttackServeMaxC();
            if (IsDefaultOrLegacyAttackServeMaxC(attackServeMaxC) &&
                Mathf.Abs(attackServeMaxC - targetRawMaxC) > 0.001f)
            {
                attackServeMaxC = targetRawMaxC;
            }

            if (SpikeNativeBridge.TryReadAttackServeConfigFromRam(out NativeAttackServeConfig ramCfg) &&
                IsDefaultOrLegacyAttackServeMaxC(ramCfg.maxC) &&
                Mathf.Abs(ramCfg.maxC - targetRawMaxC) > 0.001f)
            {
                ramCfg.maxC = targetRawMaxC;
                SpikeNativeBridge.TryWriteAttackServeConfigToRam(in ramCfg);
                IntPtr ptr = SpikeNativeBridge.GetAttackServeConfigRamPtr();
                ApplyAttackServeConfigToInspectorFields(in ramCfg, ptr);
                sessionAttackServeConfig = ramCfg;
                hasSessionAttackServeConfig = true;
                attackServeConfigInitializedFromCpp = true;
            }
        }

        private void InitializeAndSyncAttackServeConfigWithCppRam()
        {
            IntPtr ptr = SpikeNativeBridge.GetAttackServeConfigRamPtr();
            CacheAttackServeRamPointerHex(ptr);
            float targetRawMaxC = ComputeTargetRawAttackServeMaxC();

            if (IsDefaultOrLegacyAttackServeMaxC(attackServeMaxC))
            {
                attackServeMaxC = targetRawMaxC;
            }

            if (SpikeNativeBridge.TryReadAttackServeConfigFromRam(out NativeAttackServeConfig cppCfg))
            {
                if (IsDefaultOrLegacyAttackServeMaxC(cppCfg.maxC))
                {
                    cppCfg.maxC = targetRawMaxC;
                    SpikeNativeBridge.TryWriteAttackServeConfigToRam(in cppCfg);
                }
                ApplyAttackServeConfigToInspectorFields(in cppCfg, ptr);
                sessionAttackServeConfig = cppCfg;
                hasSessionAttackServeConfig = true;
                attackServeConfigInitializedFromCpp = true;
                return;
            }

            NativeAttackServeConfig inspectorCfg = GetInspectorAttackServeConfig();
            UpgradeLegacyAttackServeConfigFields(ref inspectorCfg);
            if (IsDefaultOrLegacyAttackServeMaxC(inspectorCfg.maxC))
            {
                inspectorCfg.maxC = targetRawMaxC;
            }
            SpikeNativeBridge.TryWriteAttackServeConfigToRam(in inspectorCfg);
            ApplyAttackServeConfigToInspectorFields(in inspectorCfg, ptr);
            sessionAttackServeConfig = inspectorCfg;
            hasSessionAttackServeConfig = true;
            attackServeConfigInitializedFromCpp = true;
        }

        private void PushInspectorAttackServeConfigToCppRamIfChanged()
        {
            if (isApplyingExternalRamConfig || !hasLastSyncedInspectorAttackServeConfig) return;
            IntPtr ptr = SpikeNativeBridge.GetAttackServeConfigRamPtr();
            CacheAttackServeRamPointerHex(ptr);

            NativeAttackServeConfig currentCfg = GetInspectorAttackServeConfig();
            if (NativeAttackServeConfig.AreEqual(in currentCfg, in lastSyncedInspectorAttackServeConfig)) return;

            lastSyncedInspectorAttackServeConfig = currentCfg;
            hasLastSyncedInspectorAttackServeConfig = true;
            sessionAttackServeConfig = currentCfg;
            hasSessionAttackServeConfig = true;
            attackServeConfigInitializedFromCpp = true;
            SpikeNativeBridge.TryWriteAttackServeConfigToRam(in currentCfg);
        }

        private void OnValidate()
        {
            if (isApplyingExternalRamConfig) return;
            if (!Application.isPlaying || !nativeInitialized || state != RunState.Running || !hasLastSyncedInspectorAttackServeConfig) return;

            PushInspectorAttackServeConfigToCppRamIfChanged();
        }

#if UNITY_EDITOR
        private void HandleEditorPlayModeStateChanged(UnityEditor.PlayModeStateChange stateChange)
        {
            if (stateChange == UnityEditor.PlayModeStateChange.EnteredEditMode && hasSessionAttackServeConfig && this != null)
            {
                IntPtr ptr = SpikeNativeBridge.GetAttackServeConfigRamPtr();
                ApplyAttackServeConfigToInspectorFields(in sessionAttackServeConfig, ptr);
                attackServeConfigInitializedFromCpp = true;
                UnityEditor.EditorUtility.SetDirty(this);
            }
        }
#endif

        /// <summary>
        /// Development diagnostics only: fetches + decodes the API v2 JSON snapshot of the current tick.
        /// Not part of the gameplay path (called by the F1 overlay while it is visible).
        /// </summary>
        public void RefreshDiagnosticsSnapshot()
        {
            if (state != RunState.Running || !apiV2Available) return;
            if (snapshotSchema == null)
            {
                if (SpikeNativeJson.GetSchemaJson(out string schemaJson) != SpikeNativeBridge.SIM_OK) { apiV2Available = false; return; }
                try { snapshotSchema = SimSnapshotSchema.Parse(schemaJson); }
                catch (JsonFormatException ex) { apiV2Available = false; nativeApiStatus = "schema parse error: " + ex.Message; return; }
            }
            if (SpikeNativeJson.GetSnapshotJson(out string json) != SpikeNativeBridge.SIM_OK) { decodeFailureCount++; return; }
            var decoded = SimSnapshotDecoder.Decode(json, snapshotSchema);
            if (!decoded.IsUsable) decodeFailureCount++;
            if (!decoded.Validation.Ok) validationIssueCount++;
            if (decoded.IsUsable && dataTable.IsInitialized && decoded.Tick != dataTable.CurrentTick) tickMismatchCount++;
            decodedSnapshot = decoded;
        }

        private void OnDestroy()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.playModeStateChanged -= HandleEditorPlayModeStateChanged;
#endif
            StopInteractiveTutorial(restoreNormalMatch: false);
            SpikeNativeBridge.SetTutorialMode(false, false, false);
            if (Instance != this) return;
            state = RunState.Stopped;
            if (nativeInitialized)
            {
                try { SpikeNativeBridge.Sim_Shutdown(); } catch (Exception ex) { /* Debug.LogWarning("[SpikeSimulationManager] Sim_Shutdown: " + ex.Message); */ }
                nativeInitialized = false;
            }
            if (dataTable != null) dataTable.ResetTable();
            Instance = null;
        }

        // ------------------------------------------------------------------
        // HUD & Pre-Match Broadcast Lobby (reads the Data Table only)
        // ------------------------------------------------------------------
        private GUIStyle scoreStyle, smallStyle, bannerStyle, boxStyle, teamStyle, errorBoxStyle;
        private GUIStyle lobbyTitleStyle, lobbyVsStyle, startBtnStyle, lobbyBackdropStyle;
        private GUIStyle playerBadgeStyle, utilityBtnStyle, pointBannerStyle, targetMarkerStyle;
        private GUIStyle pauseTitleStyle, pauseSubStyle, pauseMixerLabelStyle, pauseMixerPercentStyle, pauseActionBtnStyle, pauseStartBtnStyle;
        private GUIStyle tutorialCardBoxStyle, tutorialBadgeStyle, tutorialTitleStyle, tutorialBodyStyle;
        private GUIStyle tutorialNavBtnStyle, tutorialPrimaryBtnStyle, tutorialSkipBtnStyle, tutorialArrowStyle;
        private Texture2D panelTex, errorTex, accentTex, playerTex, opponentTex, startBtnTex, lobbyBackdropTex, utilityBtnTex;
        private Texture2D tutorialDimTex, tutorialCardTex, tutorialGlowTex, tutorialDividerTex, tutorialDotInactiveTex, tutorialSkipBtnTex;
        private Camera mainCamCached;
        private Rect cachedSafeArea;
        private int cachedSafeScreenW = -1;
        private int cachedSafeScreenH = -1;
        private ScreenOrientation cachedSafeOrientation = (ScreenOrientation)(-1);
        private float hudStyleScale = -1f;
        private float pauseModalStyleScale = -1f;
        private float tutorialStyleScale = -1f;
        private int cachedLeftScore = int.MinValue, cachedRightScore = int.MinValue;
        private int cachedServe = int.MinValue;
        private uint cachedTouchCount = uint.MaxValue;
        private int cachedBallStateFrame = int.MinValue, cachedWinner = int.MinValue;
        private bool cachedFinished, cachedHasBall;
        private bool hudSnapshotReady;
        private float cachedPeakRallySpeedKmh;
        private int cachedLastScorerTeam = -1;
        private int cachedPlayerStaminaPct = 100, cachedOpponentStaminaPct = 100;
        private float displayedFallbackPlayerStamina = 1f, displayedFallbackOpponentStamina = 1f;
        private float fallbackPlayerGuardBreakFlash, fallbackOpponentGuardBreakFlash;
        private string leftScoreText = "0", rightScoreText = "0", statusText = "", pointBannerText = "";
        private string cachedExhibitionScoreLine = "YOU   <color=#F0B64C>0  :  0</color>   CPU";
        private Spike.UI.Meta.SpikeGameplayHudPresenter cachedUguiUtilityPresenter;
        private Canvas cachedUguiUtilityCanvas;
        private string fatalErrorText;

        private void OnEnable()
        {
            if (Instance == null && Application.isPlaying) Instance = this;
            EnforceGlobal60FpsPolicy();
            RefreshInputTraceEnvironmentFlag();
            SpikeNativeBridge.OnAttackServeConfigRamChanged -= HandleExternalAttackServeConfigRamChanged;
            SpikeNativeBridge.OnAttackServeConfigRamChanged += HandleExternalAttackServeConfigRamChanged;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.playModeStateChanged -= HandleEditorPlayModeStateChanged;
            UnityEditor.EditorApplication.playModeStateChanged += HandleEditorPlayModeStateChanged;
#endif
            if (Instance == this && dataTable != null) SimulationDataTable.SetInstance(dataTable);
            BindHudSnapshot();
            ColorUtility.TryParseHtmlString(HudPanelColor, out Color panelColor);
            ColorUtility.TryParseHtmlString(HudPlayerColor, out Color playerColor);
            ColorUtility.TryParseHtmlString(HudOpponentColor, out Color opponentColor);
            ColorUtility.TryParseHtmlString(HudAccentColor, out Color accentColor);
            ColorUtility.TryParseHtmlString(StartButtonColor, out Color startBtnColor);
            ColorUtility.TryParseHtmlString(LobbyBackdropColor, out Color lobbyBgColor);
            panelTex = MakeTex(panelColor);
            errorTex = MakeTex(new Color(0.55f, 0.06f, 0.10f, 0.92f));
            accentTex = MakeTex(accentColor);
            playerTex = MakeTex(playerColor);
            opponentTex = MakeTex(opponentColor);
            startBtnTex = MakeTex(startBtnColor);
            lobbyBackdropTex = MakeTex(lobbyBgColor);
            utilityBtnTex = MakeTex(new Color(0.063f, 0.075f, 0.094f, 0.88f));
            tutorialDimTex = MakeTex(new Color(0f, 0f, 0f, TutorialBackdropAlpha));
            tutorialCardTex = MakeTex(new Color(0.063f, 0.075f, 0.094f, 0.96f));
            tutorialGlowTex = MakeTex(new Color(0.941f, 0.714f, 0.298f, 0.34f));
            tutorialDividerTex = MakeTex(new Color(1f, 1f, 1f, 0.14f));
            tutorialDotInactiveTex = MakeTex(new Color(0.32f, 0.36f, 0.42f, 0.82f));
            tutorialSkipBtnTex = MakeTex(new Color(0.09f, 0.11f, 0.14f, 0.94f));
            scoreStyle = new GUIStyle { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            scoreStyle.normal.textColor = new Color32(246, 243, 236, 255);
            smallStyle = new GUIStyle { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, richText = true };
            smallStyle.normal.textColor = new Color32(198, 203, 210, 255);
            teamStyle = new GUIStyle { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            teamStyle.normal.textColor = new Color32(246, 243, 236, 255);
            bannerStyle = new GUIStyle { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = true };
            bannerStyle.normal.textColor = new Color32(246, 243, 236, 255);
            lobbyTitleStyle = new GUIStyle { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, richText = true };
            lobbyTitleStyle.normal.textColor = new Color32(246, 243, 236, 255);
            lobbyVsStyle = new GUIStyle { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            lobbyVsStyle.normal.textColor = accentColor;
            Color hoverDarkText = new Color32(20, 22, 26, 255);
            startBtnStyle = new GUIStyle { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            startBtnStyle.normal.background = startBtnTex;
            startBtnStyle.normal.textColor = hoverDarkText;
            startBtnStyle.hover.background = accentTex;
            startBtnStyle.hover.textColor = hoverDarkText;
            startBtnStyle.active.background = accentTex;
            startBtnStyle.active.textColor = hoverDarkText;
            utilityBtnStyle = new GUIStyle { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            utilityBtnStyle.normal.background = utilityBtnTex;
            utilityBtnStyle.normal.textColor = new Color(0.92f, 0.96f, 1f, 1f);
            utilityBtnStyle.hover.background = accentTex;
            utilityBtnStyle.hover.textColor = hoverDarkText;
            utilityBtnStyle.active.background = accentTex;
            utilityBtnStyle.active.textColor = hoverDarkText;
            playerBadgeStyle = new GUIStyle { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, richText = true };
            playerBadgeStyle.normal.background = lobbyBackdropTex;
            playerBadgeStyle.normal.textColor = accentColor;
            pointBannerStyle = new GUIStyle { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, richText = true };
            pointBannerStyle.normal.background = lobbyBackdropTex;
            pointBannerStyle.normal.textColor = Color.white;
            targetMarkerStyle = new GUIStyle { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, richText = true };
            targetMarkerStyle.normal.textColor = accentColor;
            boxStyle = new GUIStyle();
            boxStyle.normal.background = panelTex;
            lobbyBackdropStyle = new GUIStyle();
            lobbyBackdropStyle.normal.background = lobbyBackdropTex;
            errorBoxStyle = new GUIStyle();
            errorBoxStyle.normal.background = errorTex;

            pauseTitleStyle = new GUIStyle { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, richText = true };
            pauseTitleStyle.normal.textColor = Color.white;
            pauseSubStyle = new GUIStyle { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, richText = true };
            pauseSubStyle.normal.textColor = new Color(0.88f, 0.93f, 1f);
            pauseMixerLabelStyle = new GUIStyle { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold };
            pauseMixerLabelStyle.normal.textColor = new Color(0.94f, 0.97f, 1f);
            pauseMixerPercentStyle = new GUIStyle { alignment = TextAnchor.MiddleRight, fontStyle = FontStyle.Bold };
            pauseMixerPercentStyle.normal.textColor = accentColor;
            pauseActionBtnStyle = new GUIStyle(utilityBtnStyle);
            pauseStartBtnStyle = new GUIStyle(startBtnStyle);

            tutorialCardBoxStyle = new GUIStyle();
            tutorialCardBoxStyle.normal.background = tutorialCardTex;
            tutorialBadgeStyle = new GUIStyle { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold };
            tutorialBadgeStyle.normal.textColor = new Color(0.50f, 0.83f, 1.00f, 1f);
            tutorialTitleStyle = new GUIStyle { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold };
            tutorialTitleStyle.normal.textColor = accentColor;
            tutorialBodyStyle = new GUIStyle { alignment = TextAnchor.UpperLeft, fontStyle = FontStyle.Normal, wordWrap = true, richText = true };
            tutorialBodyStyle.normal.textColor = new Color(0.93f, 0.96f, 1.00f, 1f);
            tutorialNavBtnStyle = new GUIStyle(utilityBtnStyle);
            tutorialPrimaryBtnStyle = new GUIStyle(startBtnStyle);
            tutorialSkipBtnStyle = new GUIStyle { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            tutorialSkipBtnStyle.normal.background = tutorialSkipBtnTex;
            tutorialSkipBtnStyle.normal.textColor = Color.white;
            tutorialSkipBtnStyle.hover.background = accentTex;
            tutorialSkipBtnStyle.hover.textColor = hoverDarkText;
            tutorialSkipBtnStyle.active.background = accentTex;
            tutorialSkipBtnStyle.active.textColor = hoverDarkText;
            tutorialArrowStyle = new GUIStyle { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            tutorialArrowStyle.normal.background = accentTex;
            tutorialArrowStyle.normal.textColor = hoverDarkText;

            hudStyleScale = -1f;
            pauseModalStyleScale = -1f;
            tutorialStyleScale = -1f;
        }

        private void OnDisable()
        {
            SpikeNativeBridge.OnAttackServeConfigRamChanged -= HandleExternalAttackServeConfigRamChanged;
            isMetaResultActive = false;
            isExhibitionResultActive = false;
            Spike.UI.Meta.SpikeMatchResultOverlay.DismissIfPresent();
            SetGameplayHudRaycastBlocked(false);
            if (Application.isPlaying && Time.timeScale == 0f)
            {
                Time.timeScale = 1f;
            }
            if (dataTable != null) dataTable.OnSnapshotCommitted -= RefreshHudFromSnapshot;
            if (panelTex != null) Destroy(panelTex);
            if (errorTex != null) Destroy(errorTex);
            if (accentTex != null) Destroy(accentTex);
            if (playerTex != null) Destroy(playerTex);
            if (opponentTex != null) Destroy(opponentTex);
            if (startBtnTex != null) Destroy(startBtnTex);
            if (lobbyBackdropTex != null) Destroy(lobbyBackdropTex);
            if (utilityBtnTex != null) Destroy(utilityBtnTex);
            if (tutorialDimTex != null) Destroy(tutorialDimTex);
            if (tutorialCardTex != null) Destroy(tutorialCardTex);
            if (tutorialGlowTex != null) Destroy(tutorialGlowTex);
            if (tutorialDividerTex != null) Destroy(tutorialDividerTex);
            if (tutorialDotInactiveTex != null) Destroy(tutorialDotInactiveTex);
            if (tutorialSkipBtnTex != null) Destroy(tutorialSkipBtnTex);
            panelTex = errorTex = accentTex = playerTex = opponentTex = startBtnTex = lobbyBackdropTex = utilityBtnTex = null;
            tutorialDimTex = tutorialCardTex = tutorialGlowTex = tutorialDividerTex = tutorialDotInactiveTex = tutorialSkipBtnTex = null;
        }

        private void EnsureStyles(float k)
        {
            if (Mathf.Approximately(hudStyleScale, k)) return;
            hudStyleScale = k;
            scoreStyle.fontSize = Mathf.RoundToInt(HudScoreFontSize * k);
            smallStyle.fontSize = Mathf.RoundToInt(HudSmallFontSize * k);
            teamStyle.fontSize = Mathf.RoundToInt(HudTeamFontSize * k);
            bannerStyle.fontSize = Mathf.RoundToInt(HudBannerFontSize * k);
            lobbyTitleStyle.fontSize = Mathf.RoundToInt(LobbyTitleFontSize * k);
            lobbyVsStyle.fontSize = Mathf.RoundToInt(LobbyVsFontSize * k);
            startBtnStyle.fontSize = Mathf.RoundToInt(LobbyButtonFontSize * k);
            utilityBtnStyle.fontSize = Mathf.RoundToInt(TopUtilityBtnFontSize * k);
            playerBadgeStyle.fontSize = Mathf.RoundToInt(PlayerBadgeFontSize * k);
            pointBannerStyle.fontSize = Mathf.RoundToInt(PointBannerFontSize * k);
            targetMarkerStyle.fontSize = Mathf.RoundToInt(HudTeamFontSize * k);
        }

        private void EnsurePauseModalStyles(float mk)
        {
            if (Mathf.Approximately(pauseModalStyleScale, mk)) return;
            pauseModalStyleScale = mk;
            pauseTitleStyle.fontSize = Mathf.Max(12, Mathf.RoundToInt(LobbyTitleFontSize * mk));
            pauseSubStyle.fontSize = Mathf.Max(9, Mathf.RoundToInt(HudSmallFontSize * mk));
            pauseMixerLabelStyle.fontSize = Mathf.Max(10, Mathf.RoundToInt(PauseMixerFontSize * mk));
            pauseMixerPercentStyle.fontSize = Mathf.Max(10, Mathf.RoundToInt(PauseMixerFontSize * mk));
            pauseActionBtnStyle.fontSize = Mathf.Max(10, Mathf.RoundToInt(PauseActionBtnFontSize * mk));
            pauseStartBtnStyle.fontSize = Mathf.Max(11, Mathf.RoundToInt(LobbyButtonFontSize * 0.82f * mk));
        }

        private void EnsureTutorialStyles(float tk)
        {
            if (Mathf.Approximately(tutorialStyleScale, tk)) return;
            tutorialStyleScale = tk;
            tutorialBadgeStyle.fontSize = Mathf.Max(9, Mathf.RoundToInt(TutorialBadgeFontSize * tk));
            tutorialTitleStyle.fontSize = Mathf.Max(12, Mathf.RoundToInt(TutorialTitleFontSize * tk));
            tutorialBodyStyle.fontSize = Mathf.Max(10, Mathf.RoundToInt(TutorialBodyFontSize * tk));
            tutorialNavBtnStyle.fontSize = Mathf.Max(10, Mathf.RoundToInt(TutorialNavBtnFontSize * tk));
            tutorialPrimaryBtnStyle.fontSize = Mathf.Max(10, Mathf.RoundToInt(TutorialNavBtnFontSize * tk));
            tutorialSkipBtnStyle.fontSize = Mathf.Max(10, Mathf.RoundToInt(TutorialSkipBtnFontSize * tk));
            tutorialArrowStyle.fontSize = Mathf.Max(11, Mathf.RoundToInt(TutorialArrowFontSize * tk));
        }

        private static Texture2D MakeTex(Color c)
        {
            var t = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        private void BindHudSnapshot()
        {
            if (dataTable == null) return;
            dataTable.OnSnapshotCommitted -= RefreshHudFromSnapshot;
            dataTable.OnSnapshotCommitted += RefreshHudFromSnapshot;
        }

        private void RefreshHudFromSnapshot(ulong tick)
        {
            if (dataTable == null || !dataTable.IsInitialized) return;
            var match = dataTable.MatchRecord;
            bool hasBall = dataTable.TryGetEntity(SimulationDataTable.ENTITY_BALL, out var ball) &&
                           ball.hasBallGameplayState;
            int ballStateFrame = hasBall ? ball.stateFrame : int.MinValue;
            if (hasBall)
            {
                if (ballStateFrame == 0)
                {
                    cachedPeakRallySpeedKmh = 0f;
                }
                else if (ballStateFrame == -1)
                {
                    float simSpeed = Mathf.Abs(ball.ballSpeed);
                    if (simSpeed > cachedPeakRallySpeedKmh) cachedPeakRallySpeedKmh = simSpeed;
                }
            }
            bool statusChanged = cachedServe != match.servingTeam || cachedTouchCount != match.touchCount ||
                                 cachedFinished != match.finished || cachedHasBall != hasBall ||
                                 cachedBallStateFrame != ballStateFrame || cachedWinner != match.matchWinner;
            cachedServe = match.servingTeam;
            cachedTouchCount = match.touchCount;
            cachedFinished = match.finished;
            cachedHasBall = hasBall;
            cachedBallStateFrame = ballStateFrame;
            cachedWinner = match.matchWinner;
            bool scoreChanged = false;
            if (match.leftScore != cachedLeftScore)
            {
                if (cachedLeftScore >= 0 && match.leftScore > cachedLeftScore) cachedLastScorerTeam = 0;
                cachedLeftScore = match.leftScore;
                leftScoreText = match.leftScore.ToString();
                scoreChanged = true;
                statusChanged = true;
            }
            if (match.rightScore != cachedRightScore)
            {
                if (cachedRightScore >= 0 && match.rightScore > cachedRightScore) cachedLastScorerTeam = 1;
                cachedRightScore = match.rightScore;
                rightScoreText = match.rightScore.ToString();
                scoreChanged = true;
                statusChanged = true;
            }
            if (scoreChanged)
            {
                cachedExhibitionScoreLine = $"YOU   <color=#F0B64C>{leftScoreText}  :  {rightScoreText}</color>   CPU";
            }

            if (statusChanged && cachedFinished)
            {
                string winner = cachedWinner == 0 ? "<color=#7FD3FF>VICTORY!</color>" :
                    cachedWinner == 1 ? "<color=#FF9C8A>DEFEAT</color>" : "MATCH COMPLETE";
                statusText = winner + "  •  Match Complete";
            }
            else if (statusChanged && !cachedHasBall) statusText = "Rally status unavailable";
            else if (statusChanged && cachedBallStateFrame == 0 && cachedServe == 0) statusText = "<color=#FFB547>YOUR SERVE</color>  •  Press SERVE (Space)";
            else if (statusChanged && cachedBallStateFrame == 0 && cachedServe == 1) statusText = "<color=#FFB547>CPU SERVING...</color>";
            else if (statusChanged && cachedBallStateFrame > 0)
            {
                statusText = "<color=#FFB547>POINT SCORED!</color>";
                string scorerLabel = cachedLastScorerTeam == 0
                    ? "<color=#7FD3FF>BLUE STRIKERS POINT!</color>"
                    : "<color=#FF9C8A>CRIMSON TITANS POINT!</color>";
                pointBannerText = scorerLabel;
            }
            else if (statusChanged && cachedBallStateFrame == -1) statusText = $"LIVE RALLY  •  TOUCHES: <color=#FFB547>{cachedTouchCount}/3</color>";
            else if (statusChanged) statusText = "Rally status unavailable";
            int nextPlayerStam = dataTable.PlayerStaminaPercent;
            int nextOppStam = dataTable.OpponentStaminaPercent;
            if (hudSnapshotReady && cachedPlayerStaminaPct > 0 && nextPlayerStam <= 0) fallbackPlayerGuardBreakFlash = 0.55f;
            if (hudSnapshotReady && cachedOpponentStaminaPct > 0 && nextOppStam <= 0) fallbackOpponentGuardBreakFlash = 0.55f;
            if (!hudSnapshotReady)
            {
                displayedFallbackPlayerStamina = Mathf.Clamp01(nextPlayerStam * 0.01f);
                displayedFallbackOpponentStamina = Mathf.Clamp01(nextOppStam * 0.01f);
            }
            cachedPlayerStaminaPct = nextPlayerStam;
            cachedOpponentStaminaPct = nextOppStam;
            hudSnapshotReady = true;
        }

        private Rect GetCachedSafeArea()
        {
            int sw = Screen.width;
            int sh = Screen.height;
            ScreenOrientation ori = Screen.orientation;
            if (sw != cachedSafeScreenW || sh != cachedSafeScreenH || ori != cachedSafeOrientation)
            {
                cachedSafeScreenW = sw;
                cachedSafeScreenH = sh;
                cachedSafeOrientation = ori;
                cachedSafeArea = Screen.safeArea;
            }
            return cachedSafeArea;
        }

        private void OnGUI()
        {
            if (!showHud || Instance != this) return;
            Rect safe = GetCachedSafeArea();
            float safeTop = Screen.height - safe.yMax;
            float margin = Mathf.Min(HudMarginMax, Screen.height * HudMarginHeightFraction);
            float availableHeight = Mathf.Max(0f, Screen.height * HudTopReserve - safeTop - margin);
            float availableWidth = Mathf.Max(0f, safe.width - 2f * margin);
            float k = Mathf.Min(Screen.height / HudReferenceHeight * HudReferenceScale,
                availableHeight / HudHeight, availableWidth / HudWidth);
            if (k <= 0f) return;
            EnsureStyles(k);

            if (state == RunState.Failed)
            {
                var r = new Rect(Screen.width * 0.1f, Screen.height * 0.38f, Screen.width * 0.8f, 120 * k);
                GUI.Box(r, GUIContent.none, errorBoxStyle);
                GUI.Label(r, fatalErrorText, bannerStyle);
                return;
            }
            if (!hudSnapshotReady) return;

            float w = HudWidth * k, h = HudHeight * k;
            var panel = new Rect(safe.center.x - w * 0.5f, safeTop + margin, w, h);

            if (Spike.UI.Meta.SpikeGameplayHudPresenter.HasActiveHudInScene)
            {
                if (matchStarted && !isPaused && !isTutorialActive && !isExhibitionResultActive && !UIButtonInputTest.IsLayoutEditMode &&
                    !Presentation.V3.V3AthleteAnimator.HasActiveWorldIndicators)
                {
                    DrawWorldTrackingIndicators(k);
                }
                if (isExhibitionResultActive && state == RunState.Running && !ManualTickMode && !Application.isBatchMode)
                {
                    DrawExhibitionMatchResultOverlay(safe, k);
                }
                if (isTutorialActive && state == RunState.Running && !ManualTickMode && !Application.isBatchMode)
                {
                    DrawTutorialSpotlightOverlay(safe, safeTop, margin, k);
                }
                return;
            }

            GUI.Box(panel, GUIContent.none, boxStyle);
            DrawRectBorder(panel, 1f, tutorialDividerTex);
            GUI.DrawTexture(new Rect(panel.x, panel.y, w, Mathf.Max(HudAccentMinHeight, HudAccentHeight * k)), accentTex);
            GUI.DrawTexture(new Rect(panel.x + HudCardInset * k, panel.y + HudCardInset * k, HudCardWidth * k, HudCardHeight * k), playerTex);
            GUI.DrawTexture(new Rect(panel.x + HudCardRightX * k, panel.y + HudCardInset * k, HudCardWidth * k, HudCardHeight * k), opponentTex);
            GUI.Label(new Rect(panel.x + HudCardInset * k, panel.y + HudTeamTextTop * k, HudCardWidth * k, HudTeamTextHeight * k), "YOU", teamStyle);
            GUI.Label(new Rect(panel.x + HudCardRightX * k, panel.y + HudTeamTextTop * k, HudCardWidth * k, HudTeamTextHeight * k), "CPU", teamStyle);
            if (cachedServe == 0)
                GUI.Label(new Rect(panel.x + HudCardInset * k, panel.y + HudServeTop * k, HudCardWidth * k, HudServeHeight * k), "● SERVE", smallStyle);
            if (cachedServe == 1)
                GUI.Label(new Rect(panel.x + HudCardInset * k + (HudCardRightX - HudCardInset) * k, panel.y + HudServeTop * k, HudCardWidth * k, HudServeHeight * k), "● SERVE", smallStyle);
            DrawFallbackScoreboardStaminaBars(panel, k);
            GUI.Label(new Rect(panel.x + HudLeftScoreX * k, panel.y + HudScoreTop * k, HudScoreWidth * k, HudScoreHeight * k), leftScoreText, scoreStyle);
            GUI.Label(new Rect(panel.x + HudSeparatorX * k, panel.y + HudScoreTop * k, HudSeparatorWidth * k, HudScoreHeight * k), ":", scoreStyle);
            GUI.Label(new Rect(panel.x + HudRightScoreX * k, panel.y + HudScoreTop * k, HudScoreWidth * k, HudScoreHeight * k), rightScoreText, scoreStyle);
            var statusRect = new Rect(panel.x, panel.y + HudStatusTop * k, w, HudStatusHeight * k);
            GUI.Label(statusRect, statusText, smallStyle);

            // Top-right Broadcast Utility Bar (? GUIDE, BGM, SFX, PAUSE) — clamped to never overlap panel.xMax
            DrawTopRightUtilityBar(safe, safeTop, margin, panel.xMax);

            // World-space HUD overlays: "▼ YOU" controlled-player indicator & floor landing target reticle
            if (matchStarted && !isPaused && !isTutorialActive && !UIButtonInputTest.IsLayoutEditMode &&
                !Presentation.V3.V3AthleteAnimator.HasActiveWorldIndicators)
            {
                DrawWorldTrackingIndicators(k);
            }

            // Point Scored Broadcast Banner + Spike Speedometer (KM/H) — hidden while Custom UI Dock is open so they never overlap
            if (matchStarted && !isTutorialActive && !UIButtonInputTest.IsLayoutEditMode &&
                cachedBallStateFrame > 0 && !cachedFinished && !string.IsNullOrEmpty(pointBannerText))
            {
                float bw = PointBannerWidth * k;
                float bh = PointBannerHeight * k;
                var bannerRect = new Rect(safe.center.x - bw * 0.5f, panel.yMax + 8f * k, bw, bh);
                GUI.DrawTexture(new Rect(bannerRect.x, bannerRect.y, bw, Mathf.Max(2f, 3f * k)), accentTex);
                GUI.Label(bannerRect, pointBannerText, pointBannerStyle);
            }

            if (isExhibitionResultActive && state == RunState.Running && !ManualTickMode && !Application.isBatchMode)
            {
                DrawExhibitionMatchResultOverlay(safe, k);
            }
            else if (cachedFinished && !isTutorialActive && !UIButtonInputTest.IsLayoutEditMode)
            {
                float replayW = LobbyBtnWidth * k;
                float replayH = LobbyBtnHeight * 0.85f * k;
                var replayRect = new Rect(safe.center.x - replayW * 0.5f, panel.yMax + 14f * k, replayW, replayH);
                if (GUI.Button(replayRect, "▶ PLAY AGAIN", startBtnStyle) || GUI.Button(panel, GUIContent.none, GUIStyle.none))
                {
                    StartMatch();
                }
            }

            if (!matchStarted && !ManualTickMode && state == RunState.Running && !UIButtonInputTest.IsLayoutEditMode)
            {
                DrawPreMatchStartOverlay(safe, k);
            }
            else if (isPaused && !isTutorialActive && matchStarted && state == RunState.Running && !UIButtonInputTest.IsLayoutEditMode)
            {
                DrawPauseModalOverlay(safe, k);
            }

            if (isTutorialActive && state == RunState.Running && !ManualTickMode && !Application.isBatchMode)
            {
                DrawTutorialSpotlightOverlay(safe, safeTop, margin, k);
            }
        }

        private void DrawFallbackScoreboardStaminaBars(Rect panel, float k)
        {
            if (Event.current.type == EventType.Repaint && !IsPaused)
            {
                float dt = Time.unscaledDeltaTime;
                float alpha = 1f - Mathf.Exp(-14f * dt);
                displayedFallbackPlayerStamina = Mathf.Lerp(displayedFallbackPlayerStamina, Mathf.Clamp01(cachedPlayerStaminaPct * 0.01f), alpha);
                displayedFallbackOpponentStamina = Mathf.Lerp(displayedFallbackOpponentStamina, Mathf.Clamp01(cachedOpponentStaminaPct * 0.01f), alpha);
                if (fallbackPlayerGuardBreakFlash > 0f) fallbackPlayerGuardBreakFlash = Mathf.Max(0f, fallbackPlayerGuardBreakFlash - dt);
                if (fallbackOpponentGuardBreakFlash > 0f) fallbackOpponentGuardBreakFlash = Mathf.Max(0f, fallbackOpponentGuardBreakFlash - dt);
            }

            Color prevGuiColor = GUI.color;
            Texture2D white = Texture2D.whiteTexture;
            float barY = panel.y + HudStaminaTop * k;
            float barW = HudCardWidth * k;
            float barH = Mathf.Max(3f, HudStaminaHeight * k);

            DrawSingleFallbackStaminaRect(new Rect(panel.x + HudCardInset * k, barY, barW, barH), displayedFallbackPlayerStamina, cachedPlayerStaminaPct, fallbackPlayerGuardBreakFlash, alignRight: false, white);
            DrawSingleFallbackStaminaRect(new Rect(panel.x + HudCardRightX * k, barY, barW, barH), displayedFallbackOpponentStamina, cachedOpponentStaminaPct, fallbackOpponentGuardBreakFlash, alignRight: true, white);
            GUI.color = prevGuiColor;
        }

        private static void DrawSingleFallbackStaminaRect(Rect track, float fill01, int pct, float pulseTimer, bool alignRight, Texture2D white)
        {
            float flash = pulseTimer > 0f ? Mathf.Abs(Mathf.Sin((1f - pulseTimer / 0.55f) * Mathf.PI * 3f)) * (pulseTimer / 0.55f) : 0f;
            GUI.color = flash > 0.001f ? Color.Lerp(FallbackStaminaTrack, FallbackStaminaCrimson, flash * 0.7f) : FallbackStaminaTrack;
            GUI.DrawTexture(track, white);

            float clamped = Mathf.Clamp01(fill01);
            if (clamped <= 0.001f) return;
            float fillW = Mathf.Max(1f, (track.width - 2f) * clamped);
            float fillX = alignRight ? (track.xMax - 1f - fillW) : (track.x + 1f);
            GUI.color = pct >= 50 ? FallbackStaminaEmerald : (pct >= 25 ? FallbackStaminaAmber : FallbackStaminaCrimson);
            GUI.DrawTexture(new Rect(fillX, track.y + 1f, fillW, Mathf.Max(1f, track.height - 2f)), white);
        }

        private void RecordUpperLayerInputTrace(ulong currentTick)
        {
#if UNITY_EDITOR
            if (!logInputTraceToConsole || inputAdapter == null) return;
            int totalTraceCount = inputAdapter.LastTraceCount;
            if (totalTraceCount <= 0) return;

            const SpikeInputSource gameplaySources = SpikeInputSource.UiPointer | SpikeInputSource.Keyboard;
            bool hasMatchedAny = false;

            for (int i = 0; i < totalTraceCount; i++)
            {
                SpikeInputAdapter.InputTraceItem item = inputAdapter.GetLastTraceItem(i);
                bool shouldInclude = ((item.source & gameplaySources) != 0) || includeTestInjectionInTrace;
                if (!shouldInclude) continue;

                if (!hasMatchedAny)
                {
                    hasMatchedAny = true;
                    inputTraceLogSb.Clear();
                    inputTraceLogSb.Append("[INPUT_TRACE] tick=");
                    inputTraceLogSb.Append(currentTick);
                }

                string btnName = string.IsNullOrEmpty(item.buttonName) ? "Unknown" : item.buttonName;
                inputTraceLogSb.Append(" | btn=");
                inputTraceLogSb.Append(btnName);
                inputTraceLogSb.Append(" (id=");
                inputTraceLogSb.Append(item.nativeButtonId);
                inputTraceLogSb.Append(", ui=");
                inputTraceLogSb.Append(item.uiButtonId);
                inputTraceLogSb.Append(", src=");
                inputTraceLogSb.Append(FormatInputSourceLabel(item.source));
                inputTraceLogSb.Append(") event=");
                inputTraceLogSb.Append(item.eventKind == SpikeInputAdapter.InputEventKind.Pressed ? "PRESSED" : "HOLD");
            }

            if (hasMatchedAny)
            {
                Debug.Log(inputTraceLogSb.ToString());
            }
#else
            _ = currentTick;
#endif
        }

        private static string FormatInputSourceLabel(SpikeInputSource source)
        {
            bool ui = (source & SpikeInputSource.UiPointer) != 0;
            bool kb = (source & SpikeInputSource.Keyboard) != 0;
            bool test = (source & SpikeInputSource.TestInjection) != 0;
            if (ui && kb && test) return "UI+KB+TEST";
            if (ui && kb) return "UI+KB";
            if (ui && test) return "UI+TEST";
            if (kb && test) return "KB+TEST";
            if (ui) return "UI";
            if (kb) return "KB";
            if (test) return "TEST";
            return "NONE";
        }

        private void ComputeTopRightUtilityBarLayout(
            Rect safe,
            float safeTop,
            float margin,
            float scoreboardRightX,
            out float topBarScale,
            out float horizontalFit,
            out Rect guideRect,
            out Rect bgmRect,
            out Rect sfxRect,
            out Rect pauseRect)
        {
            float rawScale = Mathf.Min(
                Mathf.Max(1f, safe.width) / TopUtilityReferenceWidth,
                Mathf.Max(1f, Screen.height) / TopUtilityReferenceHeight);
            int gapCount = matchStarted ? 3 : 2;
            float totalBaseWidth = TopUtilityGuideBtnWidth + TopUtilityAudioBtnWidth * 2f +
                                   (matchStarted ? TopUtilityPauseBtnWidth : 0f) +
                                   TopUtilityBtnGap * gapCount;
            float availableRightSpan = Mathf.Max(60f, safe.xMax - scoreboardRightX - TopUtilityScoreboardClearance);
            float fitRightScale = availableRightSpan / (totalBaseWidth + TopUtilityRightMargin);
            topBarScale = Mathf.Clamp(Mathf.Min(rawScale, fitRightScale), TopUtilityMinScale, TopUtilityMaxScale);

            float unpressedSpan = (totalBaseWidth + TopUtilityRightMargin) * topBarScale;
            horizontalFit = unpressedSpan > availableRightSpan
                ? availableRightSpan / Mathf.Max(1f, unpressedSpan)
                : 1f;

            float pauseW = TopUtilityPauseBtnWidth * topBarScale * horizontalFit;
            float audioW = TopUtilityAudioBtnWidth * topBarScale * horizontalFit;
            float guideW = TopUtilityGuideBtnWidth * topBarScale * horizontalFit;
            float btnH = TopUtilityBtnHeight * topBarScale;
            float gap = TopUtilityBtnGap * topBarScale * horizontalFit;
            float rightEdge = safe.xMax - TopUtilityRightMargin * topBarScale * horizontalFit;
            float topY = safeTop + Mathf.Max(margin, TopUtilityTopAnchorY * topBarScale - btnH * 0.5f);

            if (matchStarted)
            {
                pauseRect = new Rect(rightEdge - pauseW, topY, pauseW, btnH);
                sfxRect = new Rect(pauseRect.x - gap - audioW, topY, audioW, btnH);
            }
            else
            {
                pauseRect = new Rect(rightEdge, topY, 0f, btnH);
                sfxRect = new Rect(rightEdge - audioW, topY, audioW, btnH);
            }
            bgmRect = new Rect(sfxRect.x - gap - audioW, topY, audioW, btnH);
            guideRect = new Rect(bgmRect.x - gap - guideW, topY, guideW, btnH);
        }

        private void DrawTopRightUtilityBar(Rect safe, float safeTop, float margin, float scoreboardRightX)
        {
            ComputeTopRightUtilityBarLayout(
                safe,
                safeTop,
                margin,
                scoreboardRightX,
                out float topBarScale,
                out float horizontalFit,
                out Rect guideRect,
                out Rect bgmRect,
                out Rect sfxRect,
                out Rect pauseRect);

            utilityBtnStyle.fontSize = Mathf.Max(
                TopUtilityMinFontSize,
                Mathf.RoundToInt(TopUtilityBtnFontSize * topBarScale * horizontalFit));

            float clusterRight = matchStarted ? pauseRect.xMax : sfxRect.xMax;
            lastUtilityAudioPauseClusterRect = Rect.MinMaxRect(bgmRect.xMin, bgmRect.yMin, clusterRight, bgmRect.yMax);

            float accentH = Mathf.Max(2f, 3f * topBarScale);
            bool bgmMuted = ResolveIsBgmMuted();
            bool sfxMuted = ResolveIsSfxMuted();

            GUI.DrawTexture(new Rect(guideRect.x, guideRect.y, guideRect.width, accentH), accentTex);
            if (GUI.Button(guideRect, TopUtilityGuideLabel, utilityBtnStyle) && !isTutorialActive)
            {
                OpenTutorial();
            }

            GUI.DrawTexture(new Rect(bgmRect.x, bgmRect.y, bgmRect.width, accentH), accentTex);
            string bgmLabel = bgmMuted ? TopUtilityBgmOffLabel : TopUtilityBgmOnLabel;
            if (GUI.Button(bgmRect, bgmLabel, utilityBtnStyle) && !isTutorialActive)
            {
                ToggleBgmMuted();
            }

            GUI.DrawTexture(new Rect(sfxRect.x, sfxRect.y, sfxRect.width, accentH), accentTex);
            string sfxLabel = sfxMuted ? TopUtilitySfxOffLabel : TopUtilitySfxOnLabel;
            if (GUI.Button(sfxRect, sfxLabel, utilityBtnStyle) && !isTutorialActive)
            {
                ToggleSfxMuted();
            }

            if (matchStarted)
            {
                GUI.DrawTexture(new Rect(pauseRect.x, pauseRect.y, pauseRect.width, accentH), accentTex);
                string pauseLabel = isPaused ? TopUtilityResumeLabel : TopUtilityPauseLabel;
                if (GUI.Button(pauseRect, pauseLabel, utilityBtnStyle) && !isTutorialActive)
                {
                    TogglePause();
                }
            }
        }

        private void DrawWorldTrackingIndicators(float k)
        {
            if (dataTable == null || !dataTable.IsInitialized) return;
            if (mainCamCached == null) mainCamCached = Camera.main;
            if (mainCamCached == null) return;

            // 1. Controlled Player Overhead Indicator ("▼ YOU") — tracks Left (0) or Right (3), hidden in Bot vs Bot
            int humanEntityId = Presentation.V3.V3NativeSideControllerCompat.ActiveHumanEntityId;
            if (humanEntityId >= 0 &&
                dataTable.TryGetEntity((uint)humanEntityId, out var player) &&
                player.hasPosition && player.hasSize)
            {
                Vector3 anchor = SimulationEntityReader.AnchorWorld(player);
                float headWorldY = anchor.y + SimulationEntityReader.ToWorldLength(player.sizeY) + 0.42f;
                Vector3 screenPt = mainCamCached.WorldToScreenPoint(new Vector3(anchor.x, headWorldY, 0f));
                if (screenPt.z > 0f)
                {
                    float guiX = screenPt.x;
                    float guiY = Screen.height - screenPt.y;
                    float bw = PlayerBadgeWidth * k;
                    float bh = PlayerBadgeHeight * k;
                    var badgeRect = new Rect(guiX - bw * 0.5f, guiY - bh, bw, bh);
                    GUI.Label(badgeRect, "<color=#7FD3FF>▼ YOU</color>", playerBadgeStyle);
                }
            }

            // 2. Ball Floor Landing Target Reticle ("( ⊕ )") during active rally
            if (cachedHasBall && cachedBallStateFrame == -1 &&
                dataTable.TryGetEntity(SimulationDataTable.ENTITY_BALL, out var ball) &&
                ball.hasPosition && ball.hasSize)
            {
                Vector3 ballWorld = SimulationEntityReader.AnchorWorld(ball);
                float floorWorldY = CourtGeometry.ToWorldY(CourtGeometry.FloorY);
                if (ballWorld.y > floorWorldY + 0.35f)
                {
                    Vector3 floorPt = mainCamCached.WorldToScreenPoint(new Vector3(ballWorld.x, floorWorldY, 0f));
                    if (floorPt.z > 0f)
                    {
                        float gx = floorPt.x;
                        float gy = Screen.height - floorPt.y;
                        float mw = 48f * k;
                        float mh = 20f * k;
                        GUI.Label(new Rect(gx - mw * 0.5f, gy - mh * 0.5f, mw, mh), "<color=#FFB547>◎</color>", targetMarkerStyle);
                    }
                }
            }
        }

        private void DrawPauseModalOverlay(Rect safe, float k)
        {
            float mk = Mathf.Min(
                k,
                (safe.width * PauseModalMaxSafeWidthFraction) / PauseModalWidth,
                (safe.height * PauseModalMaxSafeHeightFraction) / PauseModalHeight);
            if (mk <= 0f) return;
            EnsurePauseModalStyles(mk);

            float cardW = PauseModalWidth * mk;
            float cardH = PauseModalHeight * mk;
            var card = new Rect(safe.center.x - cardW * 0.5f, safe.center.y - cardH * 0.5f, cardW, cardH);

            GUI.Box(card, GUIContent.none, lobbyBackdropStyle);
            DrawRectBorder(card, 1f, tutorialDividerTex);
            GUI.DrawTexture(new Rect(card.x, card.y, cardW, Mathf.Max(2.5f, 3.5f * mk)), accentTex);

            GUI.Label(new Rect(card.x, card.y + 12f * mk, cardW, 30f * mk),
                "MATCH <color=#F0B64C>PAUSED</color>", pauseTitleStyle);
            GUI.Label(new Rect(card.x, card.y + 42f * mk, cardW, 18f * mk),
                "<color=#C6CBD2>AUDIO MIXER & GAMEPLAY OPTIONS</color>", pauseSubStyle);

            DrawPauseAudioChannelRow(
                card,
                PauseMixerBgmRowTop * mk,
                mk,
                PauseBgmRowLabel,
                ResolveBgmVolume(),
                ResolveIsBgmMuted(),
                isBgmChannel: true);

            DrawPauseAudioChannelRow(
                card,
                PauseMixerSfxRowTop * mk,
                mk,
                PauseSfxRowLabel,
                ResolveSfxVolume(),
                ResolveIsSfxMuted(),
                isBgmChannel: false);

            float dividerInset = PauseMixerInsetX * mk;
            GUI.DrawTexture(
                new Rect(card.x + dividerInset, card.y + PauseDividerTop * mk, cardW - dividerInset * 2f, Mathf.Max(1f, PauseDividerHeight * mk)),
                tutorialDividerTex);

            float btnW = PauseActionBtnWidth * mk;
            float btnH = PauseActionBtnHeight * mk;
            float startY = card.y + PauseActionStartTop * mk;
            float stepY = PauseActionStepY * mk;

            if (GUI.Button(new Rect(card.center.x - btnW * 0.5f, startY, btnW, btnH), PauseResumeBtnLabel, pauseStartBtnStyle))
            {
                isPaused = false;
                SyncUnityTimeScaleWithPauseState();
            }

            if (GUI.Button(new Rect(card.center.x - btnW * 0.5f, startY + stepY, btnW, btnH), PauseGuideBtnLabel, pauseActionBtnStyle))
            {
                isPaused = false;
                OpenTutorial();
            }

            if (GUI.Button(new Rect(card.center.x - btnW * 0.5f, startY + stepY * 2f, btnW, btnH), PauseCustomHudBtnLabel, pauseActionBtnStyle))
            {
                isPaused = false;
                UIButtonInputTest.SetLayoutEditMode(true);
                SyncUnityTimeScaleWithPauseState();
            }

            bool isLockedPvp = SpikeMetaSession.IsMetaMatchActive && SpikeMetaSession.Mode == MetaMatchMode.PvP;
            string restartLbl = isLockedPvp ? PauseLockedPvpRestartBtnLabel : PauseRestartBtnLabel;
            bool prevGuiEnabled = GUI.enabled;
            GUI.enabled = prevGuiEnabled && !isLockedPvp;
            if (GUI.Button(new Rect(card.center.x - btnW * 0.5f, startY + stepY * 3f, btnW, btnH), restartLbl, pauseActionBtnStyle) && !isLockedPvp)
            {
                isPaused = false;
                ResetMatch();
                StepOnce();
            }
            GUI.enabled = prevGuiEnabled;

            if (GUI.Button(new Rect(card.center.x - btnW * 0.5f, startY + stepY * 4f, btnW, btnH), PauseMainMenuBtnLabel, pauseActionBtnStyle))
            {
                isPaused = false;
                isMetaResultActive = false;
                Time.timeScale = 1f;
                SpikeMetaSession.ClearActiveMatch();
                SpikeMetaSession.ReturnToMainMenu(MetaReturnPanel.Home);
            }
        }

        private void DrawPauseAudioChannelRow(
            Rect card,
            float localRowTop,
            float mk,
            string rowLabel,
            float currentVolume01,
            bool isMuted,
            bool isBgmChannel)
        {
            float rowX = card.x + PauseMixerInsetX * mk;
            float rowY = card.y + localRowTop;
            float rowH = PauseMixerRowHeight * mk;
            float innerW = card.width - PauseMixerInsetX * 2f * mk;
            float labelW = PauseMixerLabelWidth * mk;
            float pctW = PauseMixerPercentWidth * mk;
            float muteBtnW = PauseMixerMuteBtnWidth * mk;
            float muteBtnH = PauseMixerMuteBtnHeight * mk;
            float colGap = PauseMixerColGap * mk;
            float sliderW = Mathf.Max(48f * mk, innerW - labelW - pctW - muteBtnW - colGap * 3f);

            var labelRect = new Rect(rowX, rowY, labelW, rowH);
            var sliderRect = new Rect(labelRect.xMax + colGap, rowY + PauseMixerSliderOffsetY * mk, sliderW, PauseMixerSliderHeight * mk);
            var pctRect = new Rect(sliderRect.xMax + colGap, rowY, pctW, rowH);
            var muteRect = new Rect(pctRect.xMax + colGap, rowY + (rowH - muteBtnH) * 0.5f, muteBtnW, muteBtnH);

            GUI.Label(labelRect, rowLabel, pauseMixerLabelStyle);

            float nextVolume = GUI.HorizontalSlider(sliderRect, Mathf.Clamp01(currentVolume01), 0f, 1f);
            if (Mathf.Abs(nextVolume - currentVolume01) > VolumeChangeEpsilon)
            {
                if (isBgmChannel)
                {
                    SetBgmVolume(nextVolume);
                    if (isMuted && nextVolume > VolumeSliderUnmuteThreshold)
                    {
                        SetBgmMuted(false);
                        isMuted = false;
                    }
                }
                else
                {
                    SetSfxVolume(nextVolume);
                    if (isMuted && nextVolume > VolumeSliderUnmuteThreshold)
                    {
                        SetSfxMuted(false);
                        isMuted = false;
                    }
                }
            }

            int pctIndex = Mathf.Clamp(Mathf.RoundToInt((isMuted ? 0f : nextVolume) * 100f), 0, VolumePercentStepCount - 1);
            GUI.Label(pctRect, PercentStrings0To100[pctIndex], pauseMixerPercentStyle);

            string toggleLabel = isMuted ? PauseChannelOffLabel : PauseChannelOnLabel;
            if (GUI.Button(muteRect, toggleLabel, pauseActionBtnStyle))
            {
                if (isBgmChannel) ToggleBgmMuted();
                else ToggleSfxMuted();
            }
        }

        private void DrawTutorialSpotlightOverlay(Rect safe, float safeTop, float margin, float k)
        {
            int step = Mathf.Clamp(tutorialStepIndex, 0, TutorialTotalStepCount - 1);
            tutorialStepIndex = step;

            float rawTk = Mathf.Min(
                Mathf.Max(1f, safe.width) / TopUtilityReferenceWidth,
                Mathf.Max(1f, Screen.height) / TopUtilityReferenceHeight);
            float maxCardScaleW = (safe.width * TutorialCardMaxWidthFraction) / TutorialCardBaseWidth;
            float maxCardScaleH = (safe.height * TutorialCardMaxHeightFraction) / TutorialCardBaseHeight;
            float tk = Mathf.Clamp(Mathf.Min(rawTk, maxCardScaleW, maxCardScaleH), TopUtilityMinScale, TopUtilityMaxScale);
            EnsureTutorialStyles(tk);

            Rect rawSpot = ResolveTutorialRawSpotlightRect(step, safe, safeTop, margin);
            float pad = TutorialSpotlightPadding * k;
            float spotXMin = Mathf.Clamp(rawSpot.xMin - pad, 0f, Screen.width);
            float spotYMin = Mathf.Clamp(rawSpot.yMin - pad, 0f, Screen.height);
            float spotXMax = Mathf.Clamp(rawSpot.xMax + pad, spotXMin, Screen.width);
            float spotYMax = Mathf.Clamp(rawSpot.yMax + pad, spotYMin, Screen.height);
            Rect spotRect = Rect.MinMaxRect(spotXMin, spotYMin, spotXMax, spotYMax);

            // 1. 90% black opacity 4-quad cutout around spotRect (spotRect stays at 100% full brightness)
            if (spotRect.yMin > 0f)
            {
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, spotRect.yMin), tutorialDimTex);
            }
            if (spotRect.yMax < Screen.height)
            {
                GUI.DrawTexture(new Rect(0f, spotRect.yMax, Screen.width, Screen.height - spotRect.yMax), tutorialDimTex);
            }
            if (spotRect.xMin > 0f && spotRect.height > 0f)
            {
                GUI.DrawTexture(new Rect(0f, spotRect.yMin, spotRect.xMin, spotRect.height), tutorialDimTex);
            }
            if (spotRect.xMax < Screen.width && spotRect.height > 0f)
            {
                GUI.DrawTexture(new Rect(spotRect.xMax, spotRect.yMin, Screen.width - spotRect.xMax, spotRect.height), tutorialDimTex);
            }

            // 2. Crisp glowing cyan halo + 3px gold highlight border around spotRect
            float glowExpand = Mathf.Max(2f, TutorialSpotlightOuterGlowExpand * tk);
            Rect outerGlowRect = Rect.MinMaxRect(
                Mathf.Max(0f, spotRect.xMin - glowExpand),
                Mathf.Max(0f, spotRect.yMin - glowExpand),
                Mathf.Min(Screen.width, spotRect.xMax + glowExpand),
                Mathf.Min(Screen.height, spotRect.yMax + glowExpand));
            DrawRectBorder(outerGlowRect, glowExpand, tutorialGlowTex);
            float borderPx = Mathf.Max(TutorialSpotlightBorderThickness, Mathf.Round(TutorialSpotlightBorderThickness * tk));
            DrawRectBorder(spotRect, borderPx, accentTex);

            // 3. Fast top-right "SKIP ✕" button (shifts cleanly below spotRect on Step 7 so it never covers spotRect)
            float skipW = TutorialSkipBtnWidth * tk;
            float skipH = TutorialSkipBtnHeight * tk;
            float skipX = safe.xMax - TutorialSkipMarginRight * tk - skipW;
            float skipY = safeTop + TutorialSkipMarginTop * tk;
            var skipRect = new Rect(skipX, skipY, skipW, skipH);
            if (skipRect.Overlaps(outerGlowRect))
            {
                skipRect.y = Mathf.Min(
                    Screen.height - skipH - TutorialCardSafeMargin * tk,
                    outerGlowRect.yMax + TutorialSkipSpotGap * tk);
            }

            // 4. Dynamic Tutorial Card positioned in the open half of the screen (never covering spotRect or skipRect)
            Rect cardRect = ComputeTutorialCardRect(spotRect, skipRect, safe, safeTop, tk, out TutorialArrowDirection arrowDir);
            DrawTutorialConnectorAndArrow(cardRect, spotRect, arrowDir, tk);

            GUI.Box(cardRect, GUIContent.none, tutorialCardBoxStyle);
            DrawRectBorder(cardRect, Mathf.Max(2f, 2f * tk), accentTex);
            GUI.DrawTexture(new Rect(cardRect.x, cardRect.y, cardRect.width, Mathf.Max(3f, 4f * tk)), accentTex);

            float innerX = cardRect.x + TutorialCardInnerPadX * tk;
            float innerW = cardRect.width - TutorialCardInnerPadX * 2f * tk;

            GUI.Label(new Rect(innerX, cardRect.y + 13f * tk, innerW, 20f * tk), TutorialStepBadges[step], tutorialBadgeStyle);
            GUI.Label(new Rect(innerX, cardRect.y + 34f * tk, innerW, 28f * tk), TutorialStepTitles[step], tutorialTitleStyle);
            GUI.DrawTexture(new Rect(innerX, cardRect.y + 66f * tk, innerW, Mathf.Max(1f, tk)), tutorialDividerTex);
            GUI.Label(new Rect(innerX, cardRect.y + 75f * tk, innerW, cardRect.height - 140f * tk), TutorialStepBodies[step], tutorialBodyStyle);

            // Footer navigation: "◄ BACK", 7-step indicator pills, "NEXT ►" / "FINISH ✓"
            float navH = TutorialNavBtnHeight * tk;
            float navY = cardRect.yMax - navH - 14f * tk;
            float prevW = TutorialPrevBtnWidth * tk;
            float nextW = TutorialNextBtnWidth * tk;

            if (step > 0)
            {
                var prevRect = new Rect(innerX, navY, prevW, navH);
                if (GUI.Button(prevRect, TutorialPrevBtnLabel, tutorialNavBtnStyle))
                {
                    tutorialStepIndex = step - 1;
                }
            }

            DrawTutorialStepDots(cardRect.center.x, navY + navH * 0.5f, step, tk);

            var nextRect = new Rect(cardRect.xMax - TutorialCardInnerPadX * tk - nextW, navY, nextW, navH);
            string nextLabel = step >= TutorialTotalStepCount - 1 ? TutorialStartPlayBtnLabel : TutorialNextBtnLabel;
            if (GUI.Button(nextRect, nextLabel, tutorialPrimaryBtnStyle))
            {
                if (step >= TutorialTotalStepCount - 1)
                {
                    DismissTutorial();
                }
                else
                {
                    tutorialStepIndex = step + 1;
                }
            }

            DrawRectBorder(skipRect, Mathf.Max(1f, 2f * tk), accentTex);
            if (GUI.Button(skipRect, TutorialSkipBtnLabel, tutorialSkipBtnStyle))
            {
                DismissTutorial();
            }

            // Consume any leftover mouse/touch pointer events outside tutorial buttons so clicks never leak
            Event ev = Event.current;
            if (ev != null && (ev.type == EventType.MouseDown || ev.type == EventType.MouseUp || ev.type == EventType.MouseDrag))
            {
                ev.Use();
            }
        }

        private Rect ResolveTutorialRawSpotlightRect(int stepIndex, Rect safe, float safeTop, float margin)
        {
            float uiScale = Mathf.Min(
                Mathf.Max(1f, Screen.width) / TopUtilityReferenceWidth,
                Mathf.Max(1f, Screen.height) / TopUtilityReferenceHeight);
            float safeGuiBottom = Screen.height - safe.yMin;
            float primaryD = P02ActionButtonBootstrap.PrimaryDiameterPixels * uiScale;
            float secondaryD = P02ActionButtonBootstrap.SecondaryDiameterPixels * uiScale;
            float btnGap = 14f * uiScale;
            float rightMargin = 28f * uiScale;
            float bottomMargin = 28f * uiScale;

            switch (stepIndex)
            {
                case 0: // MovementSlider
                {
                    if (P02ActionButtonBootstrap.TryGetTutorialTargetScreenRect(TutorialSpotlightTarget.MovementSlider, out Rect r) && r.width > 1f)
                        return r;
                    if (ActionButtonLayoutController.Instance != null &&
                        ActionButtonLayoutController.Instance.TryGetControlScreenRect(ActionButtonLayoutController.MovementSliderControlId, out r) && r.width > 1f)
                        return r;
                    float w = FallbackSliderWidth * uiScale;
                    float h = FallbackSliderHeight * uiScale;
                    return new Rect(safe.xMin + FallbackSliderLeftMargin * uiScale, safeGuiBottom - FallbackSliderBottomMargin * uiScale - h, w, h);
                }
                case 1: // ServeButton
                {
                    if (P02ActionButtonBootstrap.TryGetTutorialTargetScreenRect(TutorialSpotlightTarget.ServeButton, out Rect r) && r.width > 1f)
                        return r;
                    if (P02ActionButtonBootstrap.TryGetTutorialTargetScreenRect(TutorialSpotlightTarget.DedicatedSpikeButton, out r) && r.width > 1f)
                        return r;
                    return new Rect(safe.xMax - rightMargin - primaryD, safeGuiBottom - bottomMargin - primaryD, primaryD, primaryD);
                }
                case 2: // BumpButton
                {
                    if (P02ActionButtonBootstrap.TryGetTutorialTargetScreenRect(TutorialSpotlightTarget.BumpButton, out Rect r) && r.width > 1f)
                        return r;
                    return new Rect(
                        safe.xMax - rightMargin - primaryD - btnGap - secondaryD,
                        safeGuiBottom - bottomMargin - secondaryD,
                        secondaryD,
                        secondaryD);
                }
                case 3: // SlideButton
                {
                    if (P02ActionButtonBootstrap.TryGetTutorialTargetScreenRect(TutorialSpotlightTarget.SlideButton, out Rect r) && r.width > 1f)
                        return r;
                    return new Rect(
                        safe.xMax - rightMargin - primaryD - (btnGap + secondaryD) * 2f,
                        safeGuiBottom - bottomMargin - secondaryD,
                        secondaryD,
                        secondaryD);
                }
                case 4: // JumpButton
                {
                    if (P02ActionButtonBootstrap.TryGetTutorialTargetScreenRect(TutorialSpotlightTarget.JumpButton, out Rect r) && r.width > 1f)
                        return r;
                    return new Rect(
                        safe.xMax - rightMargin - primaryD + (primaryD - secondaryD) * 0.5f,
                        safeGuiBottom - bottomMargin - primaryD - btnGap - secondaryD,
                        secondaryD,
                        secondaryD);
                }
                case 5: // DedicatedSpikeButton
                {
                    if (P02ActionButtonBootstrap.TryGetTutorialTargetScreenRect(TutorialSpotlightTarget.DedicatedSpikeButton, out Rect r) && r.width > 1f)
                        return r;
                    if (P02ActionButtonBootstrap.TryGetTutorialTargetScreenRect(TutorialSpotlightTarget.ServeButton, out Rect serveR) && serveR.width > 1f)
                    {
                        bool hasBump = P02ActionButtonBootstrap.TryGetTutorialTargetScreenRect(TutorialSpotlightTarget.BumpButton, out Rect bumpR) && bumpR.width > 1f;
                        if (!hasBump || serveR.width >= bumpR.width * PrimaryVsSecondaryWidthRatio)
                        {
                            return serveR;
                        }
                    }
                    return new Rect(safe.xMax - rightMargin - primaryD, safeGuiBottom - bottomMargin - primaryD, primaryD, primaryD);
                }
                case TutorialUtilityBarStepIndex:
                default: // Step 7 (index 6): Top-Right uGUI Pause & Settings cluster (or clean top-right fallback)
                {
                    if (TryResolveActiveUguiTopRightUtilityRect(out Rect uguiPauseRect))
                    {
                        return uguiPauseRect;
                    }
                    if (!Spike.UI.Meta.SpikeGameplayHudPresenter.HasActiveHudInScene &&
                        lastUtilityAudioPauseClusterRect.width > 1f &&
                        lastUtilityAudioPauseClusterRect.height > 1f)
                    {
                        return lastUtilityAudioPauseClusterRect;
                    }
                    float w = FallbackTopRightPauseWidth * uiScale;
                    float h = FallbackTopRightPauseHeight * uiScale;
                    float rightPad = TopUtilityRightMargin * uiScale;
                    float topPad = Mathf.Max(margin, (TopUtilityTopAnchorY - FallbackTopRightPauseHeight * 0.5f) * uiScale);
                    return new Rect(safe.xMax - rightPad - w, safeTop + topPad, w, h);
                }
            }
        }

        private bool TryResolveActiveUguiTopRightUtilityRect(out Rect guiScreenRect)
        {
            guiScreenRect = default;
            var hud = Spike.UI.Meta.SpikeGameplayHudPresenter.Instance;
            if (hud == null || !hud.isActiveAndEnabled) return false;

            if (!ReferenceEquals(cachedUguiUtilityPresenter, hud))
            {
                cachedUguiUtilityPresenter = hud;
                cachedUguiUtilityCanvas = hud.GetComponentInParent<Canvas>();
            }
            Camera eventCam = (cachedUguiUtilityCanvas != null && cachedUguiUtilityCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                ? cachedUguiUtilityCanvas.worldCamera
                : null;

            bool hasAny = false;
            float minX = float.MaxValue;
            float maxX = float.MinValue;
            float minY = float.MaxValue;
            float maxY = float.MinValue;

            AccumulateUguiButtonScreenBounds(hud.PauseBtn, eventCam, ref hasAny, ref minX, ref maxX, ref minY, ref maxY);
            AccumulateUguiButtonScreenBounds(hud.GuideBtn, eventCam, ref hasAny, ref minX, ref maxX, ref minY, ref maxY);

            if (!hasAny || maxX - minX <= 1f || maxY - minY <= 1f)
            {
                return false;
            }

            guiScreenRect = new Rect(minX, Screen.height - maxY, maxX - minX, maxY - minY);
            return true;
        }

        private void AccumulateUguiButtonScreenBounds(
            UnityEngine.UI.Button button,
            Camera eventCam,
            ref bool hasAny,
            ref float minX,
            ref float maxX,
            ref float minY,
            ref float maxY)
        {
            if (button == null || !button.gameObject.activeInHierarchy) return;
            RectTransform rt = button.transform as RectTransform;
            if (rt == null) return;

            rt.GetWorldCorners(cachedTutorialWorldCorners);
            for (int i = 0; i < TutorialWorldCornerCount; i++)
            {
                Vector2 sp = RectTransformUtility.WorldToScreenPoint(eventCam, cachedTutorialWorldCorners[i]);
                if (sp.x < minX) minX = sp.x;
                if (sp.x > maxX) maxX = sp.x;
                if (sp.y < minY) minY = sp.y;
                if (sp.y > maxY) maxY = sp.y;
            }
            hasAny = true;
        }

        private void DrawExhibitionMatchResultOverlay(Rect safe, float k)
        {
            float mk = Mathf.Min(
                Mathf.Max(0.65f, k),
                (safe.width * PauseModalMaxSafeWidthFraction) / ExhibitionResultCardWidth,
                (safe.height * PauseModalMaxSafeHeightFraction) / ExhibitionResultCardHeight);
            if (mk <= 0f) return;
            EnsurePauseModalStyles(mk);

            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), tutorialDimTex);

            float cardW = ExhibitionResultCardWidth * mk;
            float cardH = ExhibitionResultCardHeight * mk;
            var card = new Rect(safe.center.x - cardW * 0.5f, safe.center.y - cardH * 0.5f, cardW, cardH);

            GUI.Box(card, GUIContent.none, lobbyBackdropStyle);
            DrawRectBorder(card, 1f, tutorialDividerTex);
            bool playerWon = cachedLeftScore > cachedRightScore || (cachedLeftScore == cachedRightScore && cachedWinner == 0);
            GUI.DrawTexture(new Rect(card.x, card.y, cardW, Mathf.Max(3f, 4f * mk)), playerWon ? accentTex : errorTex);

            string titleLabel = playerWon
                ? "EXHIBITION <color=#F0B64C>VICTORY!</color>"
                : "EXHIBITION <color=#FF9C8A>DEFEAT</color>";
            GUI.Label(new Rect(card.x, card.y + 22f * mk, cardW, 34f * mk), titleLabel, pauseTitleStyle);
            GUI.Label(new Rect(card.x, card.y + 58f * mk, cardW, 20f * mk),
                "<color=#C6CBD2>EXHIBITION MATCH COMPLETE  •  FIRST TO 15 PTS</color>", pauseSubStyle);

            GUI.Label(new Rect(card.x, card.y + 98f * mk, cardW, 44f * mk), cachedExhibitionScoreLine, lobbyTitleStyle);

            float dividerInset = PauseMixerInsetX * mk;
            GUI.DrawTexture(
                new Rect(card.x + dividerInset, card.y + 162f * mk, cardW - dividerInset * 2f, Mathf.Max(1f, mk)),
                tutorialDividerTex);

            float btnW = ExhibitionResultBtnWidth * mk;
            float btnH = ExhibitionResultBtnHeight * mk;
            float gap = ExhibitionResultBtnGap * mk;
            float totalBtnsW = btnW * 2f + gap;
            float leftBtnX = card.center.x - totalBtnsW * 0.5f;
            float btnY = card.yMax - btnH - 30f * mk;

            if (GUI.Button(new Rect(leftBtnX, btnY, btnW, btnH), "▶  PLAY AGAIN", pauseStartBtnStyle))
            {
                StartMatch();
            }

            if (GUI.Button(new Rect(leftBtnX + btnW + gap, btnY, btnW, btnH), PauseMainMenuBtnLabel, pauseActionBtnStyle))
            {
                ExitMatchToMainMenu();
            }

            Event ev = Event.current;
            if (ev != null && (ev.type == EventType.MouseDown || ev.type == EventType.MouseUp || ev.type == EventType.MouseDrag))
            {
                ev.Use();
            }
        }

        private static Rect ComputeTutorialCardRect(
            Rect spotRect,
            Rect skipRect,
            Rect safe,
            float safeTop,
            float tk,
            out TutorialArrowDirection arrowDir)
        {
            float safeMargin = TutorialCardSafeMargin * tk;
            float minX = safe.xMin + safeMargin;
            float maxX = safe.xMax - safeMargin;
            float minY = safeTop + safeMargin;
            float maxY = Screen.height - safe.yMin - safeMargin;

            float cardW = Mathf.Min(TutorialCardBaseWidth * tk, Mathf.Max(220f, maxX - minX));
            float cardH = Mathf.Min(TutorialCardBaseHeight * tk, Mathf.Max(160f, maxY - minY));
            float preferredGap = TutorialConnectorGap * tk;
            float minGap = TutorialConnectorMinGap * tk;

            float spaceLeft = spotRect.xMin - minX;
            float spaceRight = maxX - spotRect.xMax;
            float spaceAbove = spotRect.yMin - minY;
            float spaceBelow = maxY - spotRect.yMax;

            Rect card;
            if (Mathf.Max(spaceLeft, spaceRight) >= cardW + minGap)
            {
                if (spaceLeft >= spaceRight)
                {
                    float x = Mathf.Clamp(spotRect.xMin - preferredGap - cardW, minX, spotRect.xMin - minGap - cardW);
                    float y = Mathf.Clamp(spotRect.center.y - cardH * 0.5f, minY, maxY - cardH);
                    card = new Rect(x, y, cardW, cardH);
                    arrowDir = TutorialArrowDirection.Right;
                }
                else
                {
                    float x = Mathf.Clamp(spotRect.xMax + preferredGap, spotRect.xMax + minGap, maxX - cardW);
                    float y = Mathf.Clamp(spotRect.center.y - cardH * 0.5f, minY, maxY - cardH);
                    card = new Rect(x, y, cardW, cardH);
                    arrowDir = TutorialArrowDirection.Left;
                }
            }
            else if (spaceAbove >= spaceBelow)
            {
                float x = Mathf.Clamp(spotRect.center.x - cardW * 0.5f, minX, maxX - cardW);
                float y = Mathf.Clamp(spotRect.yMin - preferredGap - cardH, minY, Mathf.Max(minY, spotRect.yMin - minGap - cardH));
                card = new Rect(x, y, cardW, cardH);
                arrowDir = TutorialArrowDirection.Down;
            }
            else
            {
                float x = Mathf.Clamp(spotRect.center.x - cardW * 0.5f, minX, maxX - cardW);
                float y = Mathf.Clamp(spotRect.yMax + preferredGap, Mathf.Min(maxY - cardH, spotRect.yMax + minGap), maxY - cardH);
                card = new Rect(x, y, cardW, cardH);
                arrowDir = TutorialArrowDirection.Up;
            }

            if (card.Overlaps(skipRect))
            {
                float shiftedDownY = skipRect.yMax + 10f * tk;
                if (shiftedDownY + card.height <= maxY && !new Rect(card.x, shiftedDownY, card.width, card.height).Overlaps(spotRect))
                {
                    card.y = shiftedDownY;
                }
                else
                {
                    card.x = Mathf.Max(minX, skipRect.xMin - 10f * tk - card.width);
                }
            }

            return card;
        }

        private void DrawTutorialConnectorAndArrow(Rect cardRect, Rect spotRect, TutorialArrowDirection arrowDir, float tk)
        {
            float badgeS = TutorialArrowBadgeSize * tk;
            float spotGap = TutorialArrowSpotGap * tk;
            float lineT = Mathf.Max(2f, TutorialConnectorLineThickness * tk);
            float safePad = TutorialCardSafeMargin * tk;

            if (arrowDir == TutorialArrowDirection.Right)
            {
                float badgeX = spotRect.xMin - spotGap - badgeS;
                float badgeY = Mathf.Clamp(spotRect.center.y - badgeS * 0.5f, safePad, Screen.height - safePad - badgeS);
                float endY = badgeY + badgeS * 0.5f;
                float startX = cardRect.xMax;
                float startY = Mathf.Clamp(endY, cardRect.yMin + 20f * tk, cardRect.yMax - 20f * tk);
                if (badgeX > startX)
                {
                    float midX = (startX + badgeX) * 0.5f;
                    GUI.DrawTexture(new Rect(startX, startY - lineT * 0.5f, midX - startX + lineT * 0.5f, lineT), accentTex);
                    float vMin = Mathf.Min(startY, endY);
                    float vLen = Mathf.Abs(endY - startY) + lineT;
                    GUI.DrawTexture(new Rect(midX - lineT * 0.5f, vMin - lineT * 0.5f, lineT, vLen), accentTex);
                    GUI.DrawTexture(new Rect(midX - lineT * 0.5f, endY - lineT * 0.5f, badgeX - midX + lineT * 0.5f, lineT), accentTex);
                }
                GUI.Label(new Rect(badgeX, badgeY, badgeS, badgeS), ArrowRightGlyph, tutorialArrowStyle);
            }
            else if (arrowDir == TutorialArrowDirection.Left)
            {
                float badgeX = spotRect.xMax + spotGap;
                float badgeY = Mathf.Clamp(spotRect.center.y - badgeS * 0.5f, safePad, Screen.height - safePad - badgeS);
                float endX = badgeX + badgeS;
                float endY = badgeY + badgeS * 0.5f;
                float startX = cardRect.xMin;
                float startY = Mathf.Clamp(endY, cardRect.yMin + 20f * tk, cardRect.yMax - 20f * tk);
                if (startX > endX)
                {
                    float midX = (endX + startX) * 0.5f;
                    GUI.DrawTexture(new Rect(endX, endY - lineT * 0.5f, midX - endX + lineT * 0.5f, lineT), accentTex);
                    float vMin = Mathf.Min(startY, endY);
                    float vLen = Mathf.Abs(endY - startY) + lineT;
                    GUI.DrawTexture(new Rect(midX - lineT * 0.5f, vMin - lineT * 0.5f, lineT, vLen), accentTex);
                    GUI.DrawTexture(new Rect(midX - lineT * 0.5f, startY - lineT * 0.5f, startX - midX + lineT * 0.5f, lineT), accentTex);
                }
                GUI.Label(new Rect(badgeX, badgeY, badgeS, badgeS), ArrowLeftGlyph, tutorialArrowStyle);
            }
            else if (arrowDir == TutorialArrowDirection.Down)
            {
                float badgeX = Mathf.Clamp(spotRect.center.x - badgeS * 0.5f, safePad, Screen.width - safePad - badgeS);
                float badgeY = spotRect.yMin - spotGap - badgeS;
                float endX = badgeX + badgeS * 0.5f;
                float startX = Mathf.Clamp(endX, cardRect.xMin + 24f * tk, cardRect.xMax - 24f * tk);
                float startY = cardRect.yMax;
                if (badgeY > startY)
                {
                    float midY = (startY + badgeY) * 0.5f;
                    GUI.DrawTexture(new Rect(startX - lineT * 0.5f, startY, lineT, midY - startY + lineT * 0.5f), accentTex);
                    float hMin = Mathf.Min(startX, endX);
                    float hLen = Mathf.Abs(endX - startX) + lineT;
                    GUI.DrawTexture(new Rect(hMin - lineT * 0.5f, midY - lineT * 0.5f, hLen, lineT), accentTex);
                    GUI.DrawTexture(new Rect(endX - lineT * 0.5f, midY - lineT * 0.5f, lineT, badgeY - midY + lineT * 0.5f), accentTex);
                }
                GUI.Label(new Rect(badgeX, badgeY, badgeS, badgeS), ArrowDownGlyph, tutorialArrowStyle);
            }
            else
            {
                float badgeX = Mathf.Clamp(spotRect.center.x - badgeS * 0.5f, safePad, Screen.width - safePad - badgeS);
                float badgeY = spotRect.yMax + spotGap;
                float endX = badgeX + badgeS * 0.5f;
                float endY = badgeY + badgeS;
                float startX = Mathf.Clamp(endX, cardRect.xMin + 24f * tk, cardRect.xMax - 24f * tk);
                float startY = cardRect.yMin;
                if (startY > endY)
                {
                    float midY = (endY + startY) * 0.5f;
                    GUI.DrawTexture(new Rect(endX - lineT * 0.5f, endY, lineT, midY - endY + lineT * 0.5f), accentTex);
                    float hMin = Mathf.Min(startX, endX);
                    float hLen = Mathf.Abs(endX - startX) + lineT;
                    GUI.DrawTexture(new Rect(hMin - lineT * 0.5f, midY - lineT * 0.5f, hLen, lineT), accentTex);
                    GUI.DrawTexture(new Rect(startX - lineT * 0.5f, midY - lineT * 0.5f, lineT, startY - midY + lineT * 0.5f), accentTex);
                }
                GUI.Label(new Rect(badgeX, badgeY, badgeS, badgeS), ArrowUpGlyph, tutorialArrowStyle);
            }
        }

        private void DrawTutorialStepDots(float centerX, float centerY, int activeStep, float tk)
        {
            float inactiveW = TutorialStepDotSize * tk;
            float activeW = TutorialStepDotActiveWidth * tk;
            float dotH = TutorialStepDotSize * tk;
            float gap = TutorialStepDotGap * tk;
            float totalW = activeW + (TutorialTotalStepCount - 1) * inactiveW + (TutorialTotalStepCount - 1) * gap;
            float curX = centerX - totalW * 0.5f;
            float y = centerY - dotH * 0.5f;

            for (int i = 0; i < TutorialTotalStepCount; i++)
            {
                float w = i == activeStep ? activeW : inactiveW;
                GUI.DrawTexture(new Rect(curX, y, w, dotH), i == activeStep ? accentTex : tutorialDotInactiveTex);
                curX += w + gap;
            }
        }

        private static void DrawRectBorder(Rect rect, float thickness, Texture2D tex)
        {
            if (tex == null || rect.width <= 0f || rect.height <= 0f || thickness <= 0f) return;
            float t = Mathf.Min(thickness, Mathf.Min(rect.width, rect.height) * 0.5f);
            GUI.DrawTexture(new Rect(rect.xMin, rect.yMin, rect.width, t), tex);
            GUI.DrawTexture(new Rect(rect.xMin, rect.yMax - t, rect.width, t), tex);
            if (rect.height > t * 2f)
            {
                GUI.DrawTexture(new Rect(rect.xMin, rect.yMin + t, t, rect.height - t * 2f), tex);
                GUI.DrawTexture(new Rect(rect.xMax - t, rect.yMin + t, t, rect.height - t * 2f), tex);
            }
        }

        private void DrawPreMatchStartOverlay(Rect safe, float k)
        {
            float cardW = Mathf.Min(safe.width * 0.90f, LobbyCardWidth * k);
            float cardH = Mathf.Min(safe.height * 0.78f, LobbyCardHeight * k);
            var card = new Rect(safe.center.x - cardW * 0.5f, safe.center.y - cardH * 0.5f, cardW, cardH);

            GUI.Box(card, GUIContent.none, lobbyBackdropStyle);
            GUI.DrawTexture(new Rect(card.x, card.y, cardW, Mathf.Max(3f, 5f * k)), accentTex);
            GUI.DrawTexture(new Rect(card.x, card.yMax - Mathf.Max(2f, 3f * k), cardW, Mathf.Max(2f, 3f * k)), accentTex);

            GUI.Label(new Rect(card.x, card.y + 18f * k, cardW, 36f * k),
                "VOLLEY ACE  <color=#FFB547>2D</color>", lobbyTitleStyle);
            GUI.Label(new Rect(card.x, card.y + 52f * k, cardW, 22f * k),
                "<color=#7FD3FF>CHAMPIONSHIP STADIUM MATCH</color>  •  3 vs 3 EXHIBITION", smallStyle);

            float teamBoxW = 160f * k;
            float teamBoxH = 68f * k;
            float teamBoxY = card.y + 88f * k;
            var leftTeamRect = new Rect(card.center.x - teamBoxW - 38f * k, teamBoxY, teamBoxW, teamBoxH);
            var rightTeamRect = new Rect(card.center.x + 38f * k, teamBoxY, teamBoxW, teamBoxH);

            GUI.DrawTexture(leftTeamRect, playerTex);
            GUI.DrawTexture(rightTeamRect, opponentTex);
            GUI.Label(new Rect(leftTeamRect.x, leftTeamRect.y + 10f * k, teamBoxW, 26f * k), "YOU (HOME)", teamStyle);
            GUI.Label(new Rect(leftTeamRect.x, leftTeamRect.y + 36f * k, teamBoxW, 20f * k), "<color=#7FD3FF>BLUE STRIKERS</color>", smallStyle);
            GUI.Label(new Rect(rightTeamRect.x, rightTeamRect.y + 10f * k, teamBoxW, 26f * k), "CPU (AWAY)", teamStyle);
            GUI.Label(new Rect(rightTeamRect.x, rightTeamRect.y + 36f * k, teamBoxW, 20f * k), "<color=#FF9C8A>CRIMSON TITANS</color>", smallStyle);

            GUI.Label(new Rect(card.center.x - 36f * k, teamBoxY + 18f * k, 72f * k, 32f * k), "VS", lobbyVsStyle);

            GUI.Label(new Rect(card.x + 16f * k, teamBoxY + teamBoxH + 14f * k, cardW - 32f * k, 22f * k),
                "Controls:  <color=#FFB547>◄ ►</color> Move   •   <color=#FFB547>JUMP / AIR SPIKE</color>   •   <color=#FFB547>HOLD SPIKE</color> Power Wheel", smallStyle);

            float btnW = LobbyBtnWidth * k;
            float btnH = LobbyBtnHeight * k;
            var btnRect = new Rect(card.center.x - btnW * 0.5f, card.yMax - btnH - 22f * k, btnW, btnH);
            GUI.DrawTexture(new Rect(btnRect.x - 2f * k, btnRect.y - 2f * k, btnW + 4f * k, btnH + 4f * k), accentTex);
            if (GUI.Button(btnRect, "▶  START MATCH", startBtnStyle))
            {
                StartMatch();
            }
        }
    }
}

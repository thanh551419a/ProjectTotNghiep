using System;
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
    public sealed class SpikeGameplayHudPresenter : MonoBehaviour
    {
        private const float SliderUnmuteThreshold = 0.005f;
        private const string LoadingCourtCaption = "LOADING COURT...";

        public static SpikeGameplayHudPresenter Instance { get; private set; }
        public static bool HasActiveHudInScene => Instance != null && Instance.isActiveAndEnabled;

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
        private string lastRawPlayerName;
        private string lastRawOpponentName;
        private int lastPointBannerScorer = int.MinValue;
        private bool lastPointBannerMetaActive;
        private string lastPointBannerRawName;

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
        }

        private void OnEnable()
        {
            Instance = this;
            teamHeadersInitialized = false;
            lastPointBannerScorer = int.MinValue;
            TryBindSimulationTable();
            RefreshTeamHeaders();
            SyncUtilityAndPauseVisuals(force: true);
        }

        private void OnDisable()
        {
            UnbindSimulationTable();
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
                    pauseModalRoot.gameObject.SetActive(shouldShowPause);
                    if (shouldShowPause)
                    {
                        SyncPauseMixerControls(mgr);
                        pauseModalAnimator?.PlayEntrance();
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

        public void RefreshTeamHeaders()
        {
            bool isMeta = SpikeMetaSession.IsMetaMatchActive;
            string rawPlayer = isMeta ? SpikeMetaSession.PlayerName : null;
            string rawOpponent = isMeta ? SpikeMetaSession.OpponentName : null;

            if (teamHeadersInitialized &&
                isMeta == lastMetaMatchActive &&
                string.Equals(rawPlayer, lastRawPlayerName, StringComparison.Ordinal) &&
                string.Equals(rawOpponent, lastRawOpponentName, StringComparison.Ordinal))
            {
                return;
            }

            teamHeadersInitialized = true;
            lastMetaMatchActive = isMeta;
            lastRawPlayerName = rawPlayer;
            lastRawOpponentName = rawOpponent;

            string leftDisplay = isMeta ? ShortName(rawPlayer, "YOU") : "YOU";
            string rightDisplay = isMeta ? ShortName(rawOpponent, "RIVAL") : "CPU";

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
                if (lastLeftScore >= 0 && match.leftScore > lastLeftScore) lastScorerTeam = 0;
                lastLeftScore = match.leftScore;
                if (leftScoreText != null)
                {
                    string nextLeft = match.leftScore.ToString();
                    if (!string.Equals(leftScoreText.text, nextLeft, StringComparison.Ordinal))
                    {
                        leftScoreText.text = nextLeft;
                    }
                }
            }

            if (match.rightScore != lastRightScore)
            {
                if (lastRightScore >= 0 && match.rightScore > lastRightScore) lastScorerTeam = 1;
                lastRightScore = match.rightScore;
                if (rightScoreText != null)
                {
                    string nextRight = match.rightScore.ToString();
                    if (!string.Equals(rightScoreText.text, nextRight, StringComparison.Ordinal))
                    {
                        rightScoreText.text = nextRight;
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

            bool statusChanged = match.touchCount != lastTouchCount ||
                                 ballState != lastBallStateFrame ||
                                 match.finished != lastFinished;
            lastTouchCount = match.touchCount;
            lastBallStateFrame = ballState;
            lastFinished = match.finished;

            if (statusChanged && rallyStatusText != null)
            {
                if (match.finished)
                {
                    rallyStatusText.text = match.matchWinner == 0
                        ? "<color=#63D297>VICTORY!</color>"
                        : "<color=#E45858>FINISHED</color>";
                }
                else if (!hasBall)
                {
                    rallyStatusText.text = "READY";
                }
                else if (ballState == 0 && match.servingTeam == 0)
                {
                    rallyStatusText.text = "<color=#F0B64C>YOUR SERVE</color>";
                }
                else if (ballState == 0 && match.servingTeam == 1)
                {
                    rallyStatusText.text = "<color=#C6CBD2>CPU SERVE</color>";
                }
                else if (ballState > 0)
                {
                    rallyStatusText.text = "<color=#F0B64C>POINT!</color>";
                }
                else
                {
                    rallyStatusText.text = $"TOUCH <color=#F0B64C>{match.touchCount}/3</color>";
                }
            }

            bool showPointBanner = ballState > 0 && !match.finished && lastScorerTeam >= 0 && !UIButtonInputTest.IsLayoutEditMode;
            if (pointBannerRoot != null)
            {
                if (pointBannerRoot.activeSelf != showPointBanner)
                {
                    pointBannerRoot.SetActive(showPointBanner);
                }
                if (showPointBanner && pointBannerText != null)
                {
                    bool isMeta = SpikeMetaSession.IsMetaMatchActive;
                    string rawScorerName = lastScorerTeam == 0
                        ? (isMeta ? SpikeMetaSession.PlayerName : "PLAYER")
                        : (isMeta ? SpikeMetaSession.OpponentName : "OPPONENT");
                    if (lastPointBannerScorer != lastScorerTeam ||
                        lastPointBannerMetaActive != isMeta ||
                        !string.Equals(rawScorerName, lastPointBannerRawName, StringComparison.Ordinal))
                    {
                        lastPointBannerScorer = lastScorerTeam;
                        lastPointBannerMetaActive = isMeta;
                        lastPointBannerRawName = rawScorerName;
                        pointBannerText.text = lastScorerTeam == 0
                            ? $"<color=#67B7E8>{ShortName(rawScorerName, "YOU")} SCORES!</color>"
                            : $"<color=#E45858>{ShortName(rawScorerName, "CPU")} SCORES!</color>";
                    }
                }
                else if (!showPointBanner)
                {
                    lastPointBannerScorer = int.MinValue;
                }
            }

            if (exhibitionReplayBtn != null)
            {
                bool showReplay = match.finished && !SpikeMetaSession.IsMetaMatchActive;
                if (exhibitionReplayBtn.gameObject.activeSelf != showReplay)
                {
                    exhibitionReplayBtn.gameObject.SetActive(showReplay);
                }
            }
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

        // =====================================================================
        // PERSISTENT INSPECTOR UNITYEVENTS — TOP BAR & PAUSE MENU
        // =====================================================================
        public void OnClickOpenGuide()
        {
            ResolveManager()?.OpenTutorial();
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
            ResolveManager()?.OpenTutorial();
        }

        public void OnClickOpenCustomHud()
        {
            ResolveManager()?.EnterCustomHudEditMode();
        }

        public void OnClickRestartMatch()
        {
            SpikeSimulationManager mgr = ResolveManager();
            if (mgr != null)
            {
                HideAllMatchResultPanels();
                mgr.SetPaused(false);
                mgr.StartMatch();
            }
        }

        public void OnClickExitToMainMenu()
        {
            SpikeSimulationManager mgr = ResolveManager();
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
            StageBaseData stage = svc.BaseData.GetStage(res.stageId);
            if (pveVictoryStageText != null)
            {
                pveVictoryStageText.text = stage != null
                    ? $"STAGE {stage.stageNumber:00}  •  {stage.title.ToUpperInvariant()}"
                    : "PvE CAMPAIGN MATCH";
            }
            if (pveVictoryScoreText != null)
            {
                pveVictoryScoreText.text = $"{SpikeMetaSession.PlayerName}   <color=#F0B64C>{res.playerScore}  :  {res.opponentScore}</color>   {SpikeMetaSession.OpponentName}";
            }
            pveVictoryStars.SetStars(res.starsEarned);

            if (pveReward1ValueText != null) pveReward1ValueText.text = $"+{res.goldEarned} GOLD";
            if (pveReward2ValueText != null)
            {
                pveReward2ValueText.text = res.starsEarned >= 2
                    ? $"+{res.upgradeExpEarned} EXP (+{res.accountExpEarned} ACC)"
                    : "LOCKED (LOSE <= 6)";
            }
            if (pveReward3ValueText != null)
            {
                bool gotFirst = res.firstThreeStarDiamondEarned > 0;
                pveReward3ValueText.text = gotFirst
                    ? $"+{res.firstThreeStarDiamondEarned} DIAMOND [NEW!]"
                    : (res.starsEarned == 3 ? "3★ BONUS CLAIMED" : "WIN 11-0 FOR +1 ◆");
            }

            int curLv = svc.PlayerData.accountLevel;
            int curExp = svc.PlayerData.accountExp;
            int reqExp = Mathf.Max(1, svc.GetAccountExpRequiredForNextLevel());
            if (pveVictoryAccountText != null)
            {
                pveVictoryAccountText.text = res.accountLevelsGained > 0
                    ? $"COACH LV.{res.previousAccountLevel} -> <color=#F0B64C>LV.{res.newAccountLevel}</color>  <color=#67B7E8>(+{res.levelUpDiamondsEarned} ◆)</color>"
                    : $"COACH ACCOUNT LV.{curLv}   •   {curExp} / {reqExp} EXP";
            }
            if (pveVictoryAccountFill != null)
            {
                pveVictoryAccountFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(curExp / (float)reqExp), 1f);
            }
            if (pveVictoryNextLabel != null)
            {
                pveVictoryNextLabel.text = svc.BaseData.GetNextStage(res.stageId) != null ? "NEXT STAGE >" : "CAMPAIGN MAP";
            }

            pveVictoryRoot.SetAsLastSibling();
            pveVictoryRoot.gameObject.SetActive(true);
            pveVictoryAnimator?.PlayEntrance();
        }

        private void BindAndShowPvEDefeat(SpikeMetaDataService svc, MatchSettlementResult res)
        {
            if (pveDefeatRoot == null) return;
            StageBaseData stage = svc.BaseData.GetStage(res.stageId);
            if (pveDefeatStageText != null)
            {
                pveDefeatStageText.text = stage != null
                    ? $"STAGE {stage.stageNumber:00}  •  {stage.title.ToUpperInvariant()}"
                    : "PvE CAMPAIGN MATCH";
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
            bool won = pvp.playerWon;
            Color accent = won ? SpikeMetaVisualFactory.Emerald : SpikeMetaVisualFactory.Crimson;

            if (pvpTopStripe != null) pvpTopStripe.color = accent;
            if (pvpTitleText != null)
            {
                pvpTitleText.text = won ? "ARENA VICTORY" : "ARENA DEFEAT";
                pvpTitleText.color = accent;
            }
            if (pvpScoreText != null)
            {
                pvpScoreText.text = $"{SpikeMetaSession.PlayerName}   <color=#F6F3EC>{pvp.playerScore}  :  {pvp.opponentScore}</color>   {SpikeMetaSession.OpponentName}";
            }
            if (pvpStakeValueText != null) pvpStakeValueText.text = $"{pvp.stakeDiamonds} DIAMONDS";
            if (pvpPotValueText != null) pvpPotValueText.text = $"{pvp.stakeDiamonds * 2} DIAMONDS";
            if (pvpNetLabelText != null) pvpNetLabelText.text = won ? "NET GAIN" : "NET LOSS";
            if (pvpNetValueText != null)
            {
                pvpNetValueText.text = won ? $"+{pvp.stakeDiamonds} DIAMONDS" : $"-{pvp.stakeDiamonds} DIAMONDS";
                pvpNetValueText.color = accent;
            }
            if (pvpBalanceValueText != null) pvpBalanceValueText.text = $"{pvp.remainingDiamonds} DIAMONDS";

            bool canAfford = pvp.remainingDiamonds >= pvp.stakeDiamonds;
            if (pvpRematchBtn != null) pvpRematchBtn.interactable = canAfford;
            if (pvpRematchLabel != null)
            {
                pvpRematchLabel.text = canAfford ? $"REMATCH ({pvp.stakeDiamonds} ◆)" : $"NEED {pvp.stakeDiamonds} ◆";
            }

            pvpSettlementRoot.SetAsLastSibling();
            pvpSettlementRoot.gameObject.SetActive(true);
            pvpSettlementAnimator?.PlayEntrance();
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
            if (mgr != null)
            {
                SpikeSceneSlideTransition.PlayShutterWipe(LoadingCourtCaption, true, () =>
                {
                    HideAllMatchResultPanels();
                    mgr.RestartActiveMetaMatchInPlace();
                });
            }
            else
            {
                HideAllMatchResultPanels();
                SpikeMetaSession.LoadGameplayScene();
            }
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
            if (mgr != null)
            {
                SpikeSceneSlideTransition.PlayShutterWipe(LoadingCourtCaption, true, () =>
                {
                    HideAllMatchResultPanels();
                    mgr.RestartActiveMetaMatchInPlace();
                });
            }
            else
            {
                HideAllMatchResultPanels();
                SpikeMetaSession.LoadGameplayScene();
            }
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

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using Native;
using Simulation;
using Spike.Meta;
using Spike.UI.Meta;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Spike.Editor.Diagnostics
{
    public static partial class UiUxRegressionHarness
    {
        [Serializable]
        public sealed class PreMatchTestSuiteReport
        {
            public string generatedAtUtc;
            public string unityVersion;
            public string verificationMode = "100% Runtime Scene Component Inspection, EventSystem Pointer Interaction & Numerical Bounds (Zero Screenshots)";
            public int totalAssertions;
            public int passCount;
            public int failCount;
            public int blockedCount;
            public int notTestedCount;
            public int requiresVisualReviewCount;
            public string p05AcceptanceSummary;
            public string uiUxExistingSuiteSummary;
            public List<AssertionRecord> pvpAssertions = new List<AssertionRecord>();
            public List<AssertionRecord> pveAssertions = new List<AssertionRecord>();
            public List<AssertionRecord> sharedAndLoadingAssertions = new List<AssertionRecord>();
            public List<AssertionRecord> responsiveAssertions = new List<AssertionRecord>();
            public List<string> requiresHumanVisualAndAudioReview = new List<string>();
            public List<string> physicalDeviceNotTested = new List<string>();
        }

        private enum PreMatchQaPhase
        {
            None = 0,
            BootToPvPArena = 1,
            PvPInsufficientFundsAndCandidateChecks = 2,
            PvPStartMatchAndObserveSlotSpin = 3,
            PvPAwaitSlotStopAndObserveReveal = 4,
            PvPObserveVersusIntro = 5,
            PvPObserveLoadingHoldAndRelease = 6,
            PvPAwaitGameplayEnteredAndVerifyStats = 7,
            PvPReturnArenaVerifyFreshNonRepeat = 8,
            BootToPvECampaignUnskipped = 9,
            PvEStartUnskippedAndObserveReveal = 10,
            PvEObsVersusUnskipped = 11,
            PvEAwaitGameplayUnskipped = 12,
            BootToPvECampaignSkipReveal = 13,
            PvEStartAndSkipDuringReveal = 14,
            PvESkipObserveLoadingGateCannotSkipRealReady = 15,
            PvESkipAwaitGameplayEntered = 16,
            BootToPvECampaignSkipVersus = 17,
            PvEStartAndAwaitVersusThenSkip = 18,
            PvESkipVersusAwaitGameplay = 19,
            ResponsiveAspectSweep = 20,
            Complete = 21
        }

        private static PreMatchQaPhase _pmPhase = PreMatchQaPhase.None;
        private static double _pmPhaseStartEditorTime;
        private static double _pmPvpSpinStartRealtime;
        private static double _pmPvpSpinEndRealtime;
        private static PreMatchTestSuiteReport _pmReport;
        private static PvpWagerCandidate _pmLockedPvpCandidate;
        private static uint _pmFirstPvpEpoch;
        private static int _pmPrePlayDiamonds;
        private static bool _pmSawSlotSpinMidway;
        private static bool _pmZeroTextDuringSpin = true;
        private static bool _pmRevealHiddenDuringSpin = true;
        private static bool _pmSkipUnavailableInPvp = true;
        private static Vector3 _pmInitialGameplayCamPos;
        private static bool _pmObservedVersusDuringPvp;
        private static bool _pmObservedLoadingHoldDuringPvp;
        private static float _pmGateReleaseTime;
        private static bool _pmGateHoldActive;
        private static StageBaseData _pmSelectedPveStage;
        private static int _pmRespIndex;
        private static int _pmRespWaitFrames;
        private static int _pmRuntimeErrorCount;
        private static string _pmFirstRuntimeError;

        private static readonly (string label, uint w, uint h, bool cutout)[] ResponsiveConfigs =
        {
            ("16:9_FHD", 1920, 1080, false),
            ("16:10_WUXGA", 1920, 1200, false),
            ("4:3_Tablet", 2048, 1536, false),
            ("19.5:9_Mobile", 2340, 1080, true),
            ("20:9_MobileCutout", 2400, 1080, true)
        };

        private const string PreMatchPendingBootSessionKey = "SpikePreMatchQa_PendingBoot";
        public static string PreMatchStatusSummary { get; private set; } = "IDLE";
        public static bool IsPreMatchSuiteRunning => _pmPhase != PreMatchQaPhase.None && _pmPhase != PreMatchQaPhase.Complete;

        [InitializeOnLoadMethod]
        private static void ResumePreMatchSuiteAfterPlayModeDomainReload()
        {
            EditorApplication.update -= CheckPendingPlayModeBoot;
            EditorApplication.update += CheckPendingPlayModeBoot;
        }

        private static void CheckPendingPlayModeBoot()
        {
            if (!SessionState.GetBool(PreMatchPendingBootSessionKey, false))
            {
                return;
            }
            if (!EditorApplication.isPlaying)
            {
                return;
            }

            SessionState.SetBool(PreMatchPendingBootSessionKey, false);
            InitializeAndAttachRuntimePreMatchSuite();
        }

        public static string StartAutomatedPreMatchPlayModeSuite()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return "ERROR: Exit PlayMode before starting PreMatch suite.";
            }

            BackupIsolatedPlayerSave();
            SetGameViewResolution(1920, 1080, "16:9_FHD");

            SpikeSceneSlideTransition.ForceImmediateLoadForTests = false;
            SpikePreMatchPresentationCoordinator.SimulatedSceneReadinessGate = null;

            EditorSceneManager.OpenScene("Assets/Scenes/PvPArena.unity", OpenSceneMode.Single);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/PvPArena.unity");

            SessionState.SetBool(PreMatchPendingBootSessionKey, true);
            PreMatchStatusSummary = "BOOTING_PLAYMODE";
            EditorApplication.isPlaying = true;
            return "STARTED_PREMATCH_PLAYMODE_SUITE";
        }

        private static void InitializeAndAttachRuntimePreMatchSuite()
        {
            SetGameViewResolution(1920, 1080, "16:9_FHD");
            _pmReport = new PreMatchTestSuiteReport
            {
                generatedAtUtc = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"),
                unityVersion = Application.unityVersion,
                requiresHumanVisualAndAudioReview = new List<string>
                {
                    "REQUIRES VISUAL REVIEW: Cảm nhận thẩm mỹ chuyển động mượt của cuộn dọc Slot-Reel (tăng tốc -> lướt nhanh -> giảm tốc -> chớp dừng vàng Night Ticket).",
                    "REQUIRES VISUAL REVIEW: Độ hài hòa thị giác của tia sét chéo DiagonalLightningSlashGraphic, vệt sáng tốc độ và độ tương phản ánh sáng hai nửa nền màu hiếm trong Versus Intro.",
                    "REQUIRES VISUAL REVIEW: Cảm nhận âm sắc cơ khí của tiếng lạch cạch SlotReelTick, tiếng chốt dừng SlotReelStop và tiếng chém sét VersusLightningSlash / VersusImpactHit trên loa thực tế."
                },
                physicalDeviceNotTested = new List<string>
                {
                    "NOT TESTED: Thiết bị Android vật lý (chỉ kiểm chứng mô phỏng độ phân giải 19.5:9, 20:9 và vùng an toàn tai thỏ MetaSafeAreaFitter trong Unity Editor)."
                }
            };
            _pmReport.requiresVisualReviewCount = _pmReport.requiresHumanVisualAndAudioReview.Count;
            _pmReport.notTestedCount = _pmReport.physicalDeviceNotTested.Count;

            _pmRuntimeErrorCount = 0;
            _pmFirstRuntimeError = null;
            Application.logMessageReceived -= OnPreMatchLogReceived;
            Application.logMessageReceived += OnPreMatchLogReceived;

            SpikeSceneSlideTransition.ForceImmediateLoadForTests = false;
            SpikePreMatchPresentationCoordinator.SimulatedSceneReadinessGate = null;

            _pmPhase = PreMatchQaPhase.BootToPvPArena;
            _pmPhaseStartEditorTime = EditorApplication.timeSinceStartup;
            PreMatchStatusSummary = "RUNNING:BootToPvPArena";

            EditorApplication.update -= TickPreMatchSuite;
            EditorApplication.update += TickPreMatchSuite;
        }

        private static void OnPreMatchLogReceived(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error)
            {
                // Ignore harmless Firebase desktop auth/network offline notices if offline
                if (condition != null && condition.IndexOf("Firebase", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return;
                }
                _pmRuntimeErrorCount++;
                if (_pmFirstRuntimeError == null)
                {
                    _pmFirstRuntimeError = condition;
                }
            }
        }

        private static void AdvancePhase(PreMatchQaPhase next)
        {
            _pmPhase = next;
            _pmPhaseStartEditorTime = EditorApplication.timeSinceStartup;
            PreMatchStatusSummary = "RUNNING:" + next;
        }

        private static void RecordPm(
            List<AssertionRecord> bucket,
            string id,
            string category,
            string target,
            string expected,
            string actual,
            bool pass)
        {
            if (pass) _pmReport.passCount++;
            else _pmReport.failCount++;
            _pmReport.totalAssertions++;

            bucket.Add(new AssertionRecord
            {
                id = id,
                issueId = category,
                kind = category,
                target = target,
                expected = expected,
                actual = actual,
                status = pass ? "PASS" : "FAIL"
            });
        }

        private static void TickPreMatchSuite()
        {
            try
            {
                double phaseElapsed = EditorApplication.timeSinceStartup - _pmPhaseStartEditorTime;
                if (phaseElapsed > 25.0 && _pmPhase != PreMatchQaPhase.Complete)
                {
                    RecordPm(_pmReport.sharedAndLoadingAssertions, "PM-TIMEOUT", "TIMEOUT", _pmPhase.ToString(), "Complete within 25s", $"Timed out at {phaseElapsed:F1}s", false);
                    FinishAndStopPlayMode();
                    return;
                }

                if (!EditorApplication.isPlaying)
                {
                    return;
                }

                switch (_pmPhase)
                {
                    case PreMatchQaPhase.BootToPvPArena:
                    {
                        var pvp = UnityEngine.Object.FindFirstObjectByType<PvPArenaScenePresenter>();
                        if (pvp == null || SceneManager.GetActiveScene().name != "PvPArena" || phaseElapsed < 0.25)
                            return;
                        AdvancePhase(PreMatchQaPhase.PvPInsufficientFundsAndCandidateChecks);
                        break;
                    }

                    case PreMatchQaPhase.PvPInsufficientFundsAndCandidateChecks:
                    {
                        RunPvPCandidateAndEconomyAssertions();
                        break;
                    }

                    case PreMatchQaPhase.PvPStartMatchAndObserveSlotSpin:
                    {
                        ObservePvPSlotReelSpinning();
                        break;
                    }

                    case PreMatchQaPhase.PvPAwaitSlotStopAndObserveReveal:
                    {
                        ObservePvPSlotStopAndRivalReveal();
                        break;
                    }

                    case PreMatchQaPhase.PvPObserveVersusIntro:
                    {
                        ObservePvPVersusIntro();
                        break;
                    }

                    case PreMatchQaPhase.PvPObserveLoadingHoldAndRelease:
                    {
                        ObservePvPLoadingHoldAndRelease();
                        break;
                    }

                    case PreMatchQaPhase.PvPAwaitGameplayEnteredAndVerifyStats:
                    {
                        ObservePvPGameplayEnteredAndVerifyStats();
                        break;
                    }

                    case PreMatchQaPhase.PvPReturnArenaVerifyFreshNonRepeat:
                    {
                        ObservePvPFreshCandidatesOnReentry(phaseElapsed);
                        break;
                    }

                    case PreMatchQaPhase.BootToPvECampaignUnskipped:
                    {
                        var pve = UnityEngine.Object.FindFirstObjectByType<PvECampaignScenePresenter>();
                        if (pve == null || SceneManager.GetActiveScene().name != "PvECampaign" || phaseElapsed < 0.20)
                            return;
                        StartPvEUnskippedRun(pve);
                        break;
                    }

                    case PreMatchQaPhase.PvEStartUnskippedAndObserveReveal:
                    {
                        ObservePvEUnskippedReveal();
                        break;
                    }

                    case PreMatchQaPhase.PvEObsVersusUnskipped:
                    {
                        ObservePvEUnskippedVersus();
                        break;
                    }

                    case PreMatchQaPhase.PvEAwaitGameplayUnskipped:
                    {
                        ObservePvEUnskippedGameplayEntered();
                        break;
                    }

                    case PreMatchQaPhase.BootToPvECampaignSkipReveal:
                    {
                        var pve = UnityEngine.Object.FindFirstObjectByType<PvECampaignScenePresenter>();
                        if (pve == null || SceneManager.GetActiveScene().name != "PvECampaign" || phaseElapsed < 0.20)
                            return;
                        StartPvESkipRevealRun(pve);
                        break;
                    }

                    case PreMatchQaPhase.PvEStartAndSkipDuringReveal:
                    {
                        ExecutePvESkipDuringReveal();
                        break;
                    }

                    case PreMatchQaPhase.PvESkipObserveLoadingGateCannotSkipRealReady:
                    {
                        ObservePvESkipLoadingHoldGate();
                        break;
                    }

                    case PreMatchQaPhase.PvESkipAwaitGameplayEntered:
                    {
                        ObservePvESkipGameplayEntered();
                        break;
                    }

                    case PreMatchQaPhase.BootToPvECampaignSkipVersus:
                    {
                        var pve = UnityEngine.Object.FindFirstObjectByType<PvECampaignScenePresenter>();
                        if (pve == null || SceneManager.GetActiveScene().name != "PvECampaign" || phaseElapsed < 0.20)
                            return;
                        StartPvESkipVersusRun(pve);
                        break;
                    }

                    case PreMatchQaPhase.PvEStartAndAwaitVersusThenSkip:
                    {
                        ObservePvEAwaitVersusAndClickSkip();
                        break;
                    }

                    case PreMatchQaPhase.PvESkipVersusAwaitGameplay:
                    {
                        ObservePvESkipVersusGameplayEntered();
                        break;
                    }

                    case PreMatchQaPhase.ResponsiveAspectSweep:
                    {
                        TickResponsivePreMatchSweep();
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                RecordPm(_pmReport.sharedAndLoadingAssertions, "PM-EXCEPTION", "EXCEPTION", _pmPhase.ToString(), "Zero unhandled exceptions", ex.ToString(), false);
                FinishAndStopPlayMode();
            }
        }

        private static void RunPvPCandidateAndEconomyAssertions()
        {
            var svc = SpikeMetaDataService.Instance;
            var pvp = UnityEngine.Object.FindFirstObjectByType<PvPArenaScenePresenter>();
            SpikeSettingsService.Instance.SetLanguage("vi", false);
            pvp.Refresh();
            Canvas.ForceUpdateCanvases();

            // 1. Candidate generation on enter: 1 independent candidate per wager tier (3, 5, 8, 10)
            PvpWagerCandidate c3 = default;
            PvpWagerCandidate c5 = default;
            PvpWagerCandidate c8 = default;
            PvpWagerCandidate c10 = default;
            bool hasAll4Tiers = pvp.PreparedCandidateCount == 4 &&
                                pvp.TryGetPreparedCandidate(3, out c3) &&
                                pvp.TryGetPreparedCandidate(5, out c5) &&
                                pvp.TryGetPreparedCandidate(8, out c8) &&
                                pvp.TryGetPreparedCandidate(10, out c10) &&
                                !string.IsNullOrEmpty(c3.rivalId) && c3.stats.Overall > 0 &&
                                !string.IsNullOrEmpty(c5.rivalId) && c5.stats.Overall > 0 &&
                                !string.IsNullOrEmpty(c8.rivalId) && c8.stats.Overall > 0 &&
                                !string.IsNullOrEmpty(c10.rivalId) && c10.stats.Overall > 0;
            _pmFirstPvpEpoch = pvp.CurrentCandidateBatchEpoch;
            int rngBeforeSwitch = pvp.RandomizationInvocationCount;
            RecordPm(_pmReport.pvpAssertions, "PM-PVP-01", "CANDIDATE", "PvPArena Candidate Pre-Generation",
                "Generates 1 independent valid candidate for each of the 4 wager tiers (3, 5, 8, 10)",
                $"count={pvp.PreparedCandidateCount} c3={c3.rivalId}(OVR {c3.stats.Overall}) c5={c5.rivalId}(OVR {c5.stats.Overall}) c8={c8.rivalId}(OVR {c8.stats.Overall}) c10={c10.rivalId}(OVR {c10.stats.Overall})",
                hasAll4Tiers);

            // 2. Hidden opponent info & manual dice removal
            bool diceRemoved = pvp.RollRivalDiceBtn == null || (!pvp.RollRivalDiceBtn.gameObject.activeInHierarchy && !pvp.RollRivalDiceBtn.interactable);
            var allTexts = pvp.GetComponentsInChildren<Text>(true);
            bool leakedRivalName = false;
            for (int i = 0; i < allTexts.Length; i++)
            {
                if (allTexts[i] == null || !allTexts[i].gameObject.activeInHierarchy) continue;
                string txt = allTexts[i].text ?? string.Empty;
                if (!string.IsNullOrEmpty(c5.rivalName) && txt.IndexOf(c5.rivalName, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    leakedRivalName = true;
                }
            }
            RecordPm(_pmReport.pvpAssertions, "PM-PVP-02", "HIDDEN_UI", "PvPArena Hidden Rival & Dice Removal",
                "Manual dice hidden/disabled & 0 active texts leak pre-generated rival name before Play",
                $"diceRemoved={diceRemoved} leakedName={leakedRivalName}",
                diceRemoved && !leakedRivalName);

            // 3. Changing wager does NOT regenerate candidates
            SimulatePointerClick(pvp.WagerChips[1].button.gameObject, out _, out _); // 5 diamonds
            SimulatePointerClick(pvp.WagerChips[2].button.gameObject, out _, out _); // 8 diamonds
            SimulatePointerClick(pvp.WagerChips[1].button.gameObject, out _, out _); // back to 5 diamonds
            pvp.TryGetPreparedCandidate(5, out PvpWagerCandidate c5After);
            bool noRegen = pvp.SelectedStake == 5 &&
                           pvp.CurrentCandidateBatchEpoch == _pmFirstPvpEpoch &&
                           pvp.RandomizationInvocationCount == rngBeforeSwitch &&
                           c5After.generationId == c5.generationId &&
                           c5After.rivalId == c5.rivalId;
            RecordPm(_pmReport.pvpAssertions, "PM-PVP-03", "CANDIDATE", "PvPArena Wager Selection Stability",
                "Switching wagers (3->5->8->5) associates pre-generated candidate without regenerating",
                $"stake={pvp.SelectedStake} epoch={pvp.CurrentCandidateBatchEpoch}=={_pmFirstPvpEpoch} genId={c5After.generationId}=={c5.generationId}",
                noRegen);

            // 4. Insufficient funds prevents matchmaking & deducts 0 diamonds
            svc.PlayerData.diamonds = 2;
            svc.PlayerData.activePvpEscrowDiamonds = 0;
            pvp.Refresh();
            Canvas.ForceUpdateCanvases();
            SimulatePointerClick(pvp.EnterArenaBtn.gameObject, out _, out _);
            bool blockedInsufficient = !SpikePreMatchPresentationCoordinator.IsAnySequenceActive &&
                                       svc.PlayerData.diamonds == 2 &&
                                       svc.PlayerData.activePvpEscrowDiamonds == 0;
            if (SpikeSharedModalsPresenter.Instance != null && SpikeSharedModalsPresenter.Instance.ConfirmModalRoot != null &&
                SpikeSharedModalsPresenter.Instance.ConfirmModalRoot.gameObject.activeSelf)
            {
                SpikeSharedModalsPresenter.Instance.ConfirmCancelBtn?.onClick.Invoke();
            }
            RecordPm(_pmReport.pvpAssertions, "PM-PVP-04", "ECONOMY", "PvPArena Insufficient Diamonds Guard",
                "2 Diamonds < 5 Stake blocks matchmaking, deducts 0 Diamonds, & opens warning",
                $"seqActive={SpikePreMatchPresentationCoordinator.IsAnySequenceActive} diamonds={svc.PlayerData.diamonds} escrow={svc.PlayerData.activePvpEscrowDiamonds}",
                blockedInsufficient);

            // 5. Fund player, press Play (Stake 5), and test immediate duplicate Play / Wager lock!
            svc.PlayerData.diamonds = 100;
            svc.PlayerData.activePvpEscrowDiamonds = 0;
            pvp.Refresh();
            Canvas.ForceUpdateCanvases();

            _pmPrePlayDiamonds = svc.PlayerData.diamonds;
            _pmLockedPvpCandidate = c5After;
            _pmSawSlotSpinMidway = false;
            _pmZeroTextDuringSpin = true;
            _pmRevealHiddenDuringSpin = true;
            _pmSkipUnavailableInPvp = true;
            _pmObservedVersusDuringPvp = false;
            _pmObservedLoadingHoldDuringPvp = false;

            // Enable slow-loading simulation gate so we can deterministically test the 75-85% loading constraint!
            _pmGateHoldActive = true;
            _pmGateReleaseTime = 0f;
            SpikePreMatchPresentationCoordinator.SimulatedSceneReadinessGate = () => !_pmGateHoldActive;

            _pmPvpSpinStartRealtime = Time.realtimeSinceStartupAsDouble;
            bool clickedPlay = SimulatePointerClick(pvp.EnterArenaBtn.gameObject, out _, out _);

            // Attempt duplicate Play & wager switch mid-sequence
            pvp.OnClickEnterArena();
            pvp.OnSelectStakeAmount(10);

            var coord = SpikePreMatchPresentationCoordinator.Instance;
            bool lockedOnceOk = clickedPlay &&
                                coord != null &&
                                coord.IsSequenceRunning &&
                                pvp.SelectedStake == 5 &&
                                !pvp.EnterArenaBtn.interactable &&
                                !pvp.WagerChips[0].button.interactable &&
                                svc.PlayerData.diamonds == _pmPrePlayDiamonds - 5 &&
                                svc.PlayerData.activePvpEscrowDiamonds == 5 &&
                                coord.LockedContext != null &&
                                coord.LockedContext.OpponentId == _pmLockedPvpCandidate.rivalId &&
                                Mathf.Approximately(coord.LockedContext.OpponentStats.attack, _pmLockedPvpCandidate.stats.attack);

            RecordPm(_pmReport.pvpAssertions, "PM-PVP-05", "MATCH_LOCK", "PvPArena Play Lock & Single Escrow Deduction",
                "Play locks candidate & stake=5, deducts 5 Diamonds exactly once (100->95), & blocks duplicate Play/stake changes",
                $"clicked={clickedPlay} stake={pvp.SelectedStake} diamonds={svc.PlayerData.diamonds} escrow={svc.PlayerData.activePvpEscrowDiamonds} lockedId={coord?.LockedContext?.OpponentId}",
                lockedOnceOk);

            AdvancePhase(PreMatchQaPhase.PvPStartMatchAndObserveSlotSpin);
        }

        private static void ObservePvPSlotReelSpinning()
        {
            var coord = SpikePreMatchPresentationCoordinator.Instance;
            if (coord == null) return;

            if (coord.CurrentState == PreMatchFlowState.SlotReelSpinning)
            {
                _pmSawSlotSpinMidway = true;

                // Verify 100% opaque solid pitch-black backdrop (alpha == 1.0f, RGB == 0,0,0) and Left Player Twin Frame active
                if (coord.FullScreenBlocker == null ||
                    coord.FullScreenBlocker.color.a < 0.999f ||
                    coord.FullScreenBlocker.color.r > 0.01f ||
                    coord.OverlayCanvasGroup == null ||
                    coord.OverlayCanvasGroup.alpha < 0.999f)
                {
                    _pmZeroTextDuringSpin = false;
                }

                if (coord.LeftPlayerFrameHousing == null ||
                    !coord.LeftPlayerFrameHousing.gameObject.activeInHierarchy ||
                    coord.RightRivalFrameHousing == null ||
                    !coord.RightRivalFrameHousing.gameObject.activeInHierarchy)
                {
                    _pmZeroTextDuringSpin = false;
                }

                // Verify 0 Text components inside moving ReelStripContent, Reveal hidden, and PvP Skip unavailable
                Text[] textsInReel = coord.ReelStripContent != null
                    ? coord.ReelStripContent.GetComponentsInChildren<Text>(true)
                    : Array.Empty<Text>();
                if (textsInReel.Length > 0) _pmZeroTextDuringSpin = false;

                if (coord.RevealViewRoot != null && coord.RevealViewRoot.gameObject.activeInHierarchy)
                {
                    _pmRevealHiddenDuringSpin = false;
                }

                if (coord.PvESkipButton != null && (coord.PvESkipButton.gameObject.activeInHierarchy || coord.PvESkipButton.interactable))
                {
                    _pmSkipUnavailableInPvp = false;
                }

                // Attempt illegal skip in PvP
                coord.OnClickPvESkip();
                if (coord.IsPvESkipRequested)
                {
                    _pmSkipUnavailableInPvp = false;
                }
                return;
            }

            if (coord.CurrentState == PreMatchFlowState.SlotReelStopped ||
                coord.CurrentState == PreMatchFlowState.RivalReveal)
            {
                _pmPvpSpinEndRealtime = Time.realtimeSinceStartupAsDouble;
                AdvancePhase(PreMatchQaPhase.PvPAwaitSlotStopAndObserveReveal);
            }
        }

        private static void ObservePvPSlotStopAndRivalReveal()
        {
            var coord = SpikePreMatchPresentationCoordinator.Instance;
            if (coord == null || coord.CurrentState != PreMatchFlowState.RivalReveal)
            {
                return;
            }

            Canvas.ForceUpdateCanvases();
            double spinDur = _pmPvpSpinEndRealtime - _pmPvpSpinStartRealtime;

            // Verify slot reel metrics
            Rect frameScreen = GetScreenRect(coord.CentralSelectionFrame);
            Rect targetCellScreen = GetScreenRect(coord.LockedTargetReelCellRect);
            float centerDeltaY = Mathf.Abs(frameScreen.center.y - targetCellScreen.center.y);
            bool hasMask = coord.SlotViewportMask != null;
            bool avatarMatched = ReferenceEquals(coord.LockedTargetReelCellSprite, coord.LockedContext.OpponentPortraitSprite);

            RecordPm(_pmReport.pvpAssertions, "PM-PVP-06", "SLOT_REEL", "Vertical Slot-Reel Avatar-Only & Stationary Frame",
                "RectMask2D active, 0 Text components in reel, Reveal hidden during spin, 0.0px frame drift, Top->Bottom motion, & PvP non-skippable",
                $"sawSpin={_pmSawSlotSpinMidway} mask={hasMask} zeroText={_pmZeroTextDuringSpin} revealHiddenDuringSpin={_pmRevealHiddenDuringSpin} frameDrift={coord.MaxStationaryFrameDriftPx:F3}px topToBot={coord.ReelMovedStrictlyTopToBottom} noSkip={_pmSkipUnavailableInPvp}",
                _pmSawSlotSpinMidway && hasMask && _pmZeroTextDuringSpin && _pmRevealHiddenDuringSpin &&
                coord.MaxStationaryFrameDriftPx <= 0.01f && coord.ReelMovedStrictlyTopToBottom && _pmSkipUnavailableInPvp);

            var audio = SpikeMetaAudioController.Instance;
            int tickPlays = audio != null ? audio.SlotReelTickPlayedCount : 0;
            int stopPlays = audio != null ? audio.SlotReelStopPlayedCount : 0;
            bool timingAndStopOk = spinDur >= 1.65 && spinDur <= 2.55 &&
                                   avatarMatched &&
                                   centerDeltaY <= 1.5f &&
                                   coord.ReelBoundaryCrossingCount == coord.Timing.slotTargetSteps &&
                                   tickPlays > 0 && tickPlays <= coord.ReelBoundaryCrossingCount &&
                                   stopPlays == 1;

            RecordPm(_pmReport.pvpAssertions, "PM-PVP-07", "SLOT_AUDIO_LAND", "Slot-Reel Timing (~2.0s), Exact Center Alignment & Ratchet SFX",
                "Completes ~2.0s, centers locked opponent (<=1.5px), plays crossing ticks & exactly 1 stop sound",
                $"dur={spinDur:F2}s centerDeltaY={centerDeltaY:F2}px avatarMatch={avatarMatched} crossings={coord.ReelBoundaryCrossingCount} tickSfx={tickPlays} stopSfx={stopPlays}",
                timingAndStopOk);

            // Verify Opponent Reveal contents match LockedContext IN-PLACE alongside Left Player Twin Frame
            bool revealActive = coord.RevealViewRoot != null && coord.RevealViewRoot.gameObject.activeInHierarchy;
            bool inPlaceTwinFramesActive =
                coord.SlotReelViewRoot != null && coord.SlotReelViewRoot.gameObject.activeInHierarchy &&
                coord.LeftPlayerFrameHousing != null && coord.LeftPlayerFrameHousing.gameObject.activeInHierarchy &&
                coord.RightRivalFrameHousing != null && coord.RightRivalFrameHousing.gameObject.activeInHierarchy;
            Rect leftScreen = GetScreenRect(coord.LeftPlayerFrameHousing);
            Rect rightScreen = GetScreenRect(coord.RightRivalFrameHousing);
            bool twinSymmetryOk =
                leftScreen.center.x < Screen.width * 0.5f &&
                rightScreen.center.x > Screen.width * 0.5f &&
                Mathf.Abs(leftScreen.width - rightScreen.width) <= 2f &&
                Mathf.Abs(leftScreen.height - rightScreen.height) <= 2f &&
                ComputeOverlapAreaPx(coord.LeftPlayerFrameHousing, coord.RightRivalFrameHousing, out _) <= 0.5f;

            string revName = coord.RevealOpponentNameText != null ? coord.RevealOpponentNameText.text : string.Empty;
            string revRar = coord.RevealRarityBadge.label != null ? coord.RevealRarityBadge.label.text : string.Empty;
            string revOvr = coord.RevealOvrValueText != null ? coord.RevealOvrValueText.text : string.Empty;
            bool statsMatch =
                coord.GetRevealStatValueText(0) == Mathf.RoundToInt(coord.LockedContext.OpponentStats.attack).ToString() &&
                coord.GetRevealStatValueText(1) == Mathf.RoundToInt(coord.LockedContext.OpponentStats.defense).ToString() &&
                coord.GetRevealStatValueText(2) == Mathf.RoundToInt(coord.LockedContext.OpponentStats.speed).ToString() &&
                coord.GetRevealStatValueText(3) == Mathf.RoundToInt(coord.LockedContext.OpponentStats.jump).ToString();
            bool revealOk = revealActive &&
                            inPlaceTwinFramesActive &&
                            twinSymmetryOk &&
                            revName.IndexOf(coord.LockedContext.OpponentName, StringComparison.OrdinalIgnoreCase) >= 0 &&
                            string.Equals(revRar, coord.LockedContext.OpponentRarity, StringComparison.OrdinalIgnoreCase) &&
                            revOvr.Contains(coord.LockedContext.OpponentStats.Overall.ToString()) &&
                            ReferenceEquals(coord.RevealPortraitImage.sprite, coord.LockedContext.OpponentPortraitSprite) &&
                            statsMatch;

            RecordPm(_pmReport.pvpAssertions, "PM-PVP-08", "RIVAL_REVEAL", "In-Place Twin-Frame Post-Stop Rival Reveal Data Integrity",
                "Keeps Left Player & Right Rival twin frames visible on opaque black & reveals rival name, rarity, OVR, and ATK/DEF/SPD/JMP in place",
                $"inPlaceTwin={inPlaceTwinFramesActive} sym={twinSymmetryOk} name='{revName}' rar='{revRar}' ovr='{revOvr}' statsMatch={statsMatch}",
                revealOk);

            AdvancePhase(PreMatchQaPhase.PvPObserveVersusIntro);
        }

        private static void ObservePvPVersusIntro()
        {
            var coord = SpikePreMatchPresentationCoordinator.Instance;
            if (coord == null) return;

            if (coord.CurrentState == PreMatchFlowState.VersusIntro && !_pmObservedVersusDuringPvp)
            {
                // Wait 0.55s into VersusIntro so lightning slash & VS impact have fired
                if (coord.DiagonalLightning != null && coord.DiagonalLightning.RevealProgress >= 0.85f)
                {
                    _pmObservedVersusDuringPvp = true;
                    Canvas.ForceUpdateCanvases();

                    Color expectedP1Col = SpikeMetaVisualFactory.ResolveRarityColor(SpikeMetaDataService.Instance.BaseData, coord.LockedContext.PlayerRarity);
                    Color expectedP2Col = SpikeMetaVisualFactory.ResolveRarityColor(SpikeMetaDataService.Instance.BaseData, coord.LockedContext.OpponentRarity);
                    bool rarityColorsMatch =
                        Vector4.Distance(coord.PlayerDiagonalBg.BaseRarityColor, expectedP1Col) < 0.01f &&
                        Vector4.Distance(coord.OpponentDiagonalBg.BaseRarityColor, expectedP2Col) < 0.01f;

                    bool namesMatch =
                        coord.VersusPlayerNameText.text.IndexOf(coord.LockedContext.PlayerName, StringComparison.OrdinalIgnoreCase) >= 0 &&
                        coord.VersusOpponentNameText.text.IndexOf(coord.LockedContext.OpponentName, StringComparison.OrdinalIgnoreCase) >= 0;

                    float cardsOv = ComputeOverlapAreaPx(coord.VersusPlayerCardRect, coord.VersusOpponentCardRect, out _);
                    float p1VsOv = ComputeOverlapAreaPx(coord.VersusPlayerCardRect, coord.VersusCenterBadgeRoot, out _);
                    float p2VsOv = ComputeOverlapAreaPx(coord.VersusOpponentCardRect, coord.VersusCenterBadgeRoot, out _);

                    // Also test same-rarity differentiation algorithm directly on the graphic pair and restore
                    Color testSameRar = SpikeMetaVisualFactory.ResolveRarityColor(SpikeMetaDataService.Instance.BaseData, "A");
                    coord.PlayerDiagonalBg.ApplyRarityTheme(testSameRar, true, sameRarityMode: true);
                    coord.OpponentDiagonalBg.ApplyRarityTheme(testSameRar, false, sameRarityMode: true);
                    float lumDiffSameRarity = Mathf.Abs(coord.PlayerDiagonalBg.AverageLuminance - coord.OpponentDiagonalBg.AverageLuminance);
                    bool sameRarPreservedSemantic =
                        coord.PlayerDiagonalBg.BaseRarityColor == testSameRar &&
                        coord.OpponentDiagonalBg.BaseRarityColor == testSameRar &&
                        lumDiffSameRarity >= 0.04f;

                    // Restore active match theme
                    bool actualSame = string.Equals(coord.LockedContext.PlayerRarity, coord.LockedContext.OpponentRarity, StringComparison.OrdinalIgnoreCase);
                    coord.PlayerDiagonalBg.ApplyRarityTheme(expectedP1Col, true, actualSame);
                    coord.OpponentDiagonalBg.ApplyRarityTheme(expectedP2Col, false, actualSame);

                    RecordPm(_pmReport.sharedAndLoadingAssertions, "PM-SHR-01", "VERSUS_INTRO", "Shared Anime Diagonal Versus Composition & Rarity Identity",
                        "Uses global ResolveRarityColor, differentiates same-rarity sides via mirrored luminance (>=0.04), activates diagonal lightning & VS emblem with 0px overlap",
                        $"rarMatch={rarityColorsMatch} sameRarLumDelta={lumDiffSameRarity:F3} lightning={coord.DiagonalLightning.RevealProgress:F2} namesMatch={namesMatch} ov=({cardsOv:F0},{p1VsOv:F0},{p2VsOv:F0})",
                        rarityColorsMatch && sameRarPreservedSemantic && namesMatch && cardsOv <= 0.5f && p1VsOv <= 0.5f && p2VsOv <= 0.5f);
                }
                return;
            }

            if (coord.CurrentState == PreMatchFlowState.Loading)
            {
                _pmGateReleaseTime = Time.realtimeSinceStartup + 2.15f;
                AdvancePhase(PreMatchQaPhase.PvPObserveLoadingHoldAndRelease);
            }
        }

        private static void ObservePvPLoadingHoldAndRelease()
        {
            var coord = SpikePreMatchPresentationCoordinator.Instance;
            if (coord == null) return;

            if (_pmGateHoldActive && Time.realtimeSinceStartup >= _pmGateReleaseTime)
            {
                _pmObservedLoadingHoldDuringPvp = true;
                float heldProgress = coord.CurrentDisplayedLoadingProgress;
                bool heldBelow100 = heldProgress >= 0.72f && heldProgress <= 0.88f && coord.MaxProgressObservedBeforeSceneReady < 0.99f;

                RecordPm(_pmReport.sharedAndLoadingAssertions, "PM-SHR-02", "LOADING_GATE", "Shared Loading Fake-Progress Constrained by Real Readiness",
                    "Progress holds in [72%..88%] while scene activation readiness is pending and NEVER reaches 100% early",
                    $"heldProgress={heldProgress:P1} maxPreReady={coord.MaxProgressObservedBeforeSceneReady:P1}",
                    heldBelow100);

                _pmGateHoldActive = false;
                SpikePreMatchPresentationCoordinator.SimulatedSceneReadinessGate = null;
                AdvancePhase(PreMatchQaPhase.PvPAwaitGameplayEnteredAndVerifyStats);
            }
        }

        private static void ObservePvPGameplayEnteredAndVerifyStats()
        {
            var coord = SpikePreMatchPresentationCoordinator.Instance;
            if (coord == null || coord.IsSequenceRunning || SpikeSceneSlideTransition.EnsureInstance().IsTransitionActive)
            {
                return;
            }

            if (SceneManager.GetActiveScene().name != "GameplayStage" ||
                SpikeSimulationManager.Instance == null ||
                SpikeSimulationManager.Instance.State != SpikeSimulationManager.RunState.Running)
            {
                return;
            }

            bool gotNativeStats = SpikeNativeBridge.TryGetCharacterStats(
                SpikeNativeBridge.OPPONENT_ENTITY_ID,
                out float natAtk,
                out float natDef,
                out float natSpd,
                out float natJmp);

            bool statsExact =
                gotNativeStats &&
                Mathf.Abs(natAtk - _pmLockedPvpCandidate.stats.attack) < 0.01f &&
                Mathf.Abs(natDef - _pmLockedPvpCandidate.stats.defense) < 0.01f &&
                Mathf.Abs(natSpd - _pmLockedPvpCandidate.stats.speed) < 0.01f &&
                Mathf.Abs(natJmp - _pmLockedPvpCandidate.stats.jump) < 0.01f &&
                SpikeMetaSession.Mode == MetaMatchMode.PvP &&
                SpikeMetaSession.OpponentName == _pmLockedPvpCandidate.rivalName;

            var allCoords = UnityEngine.Object.FindObjectsByType<SpikePreMatchPresentationCoordinator>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            bool overlayCleaned =
                coord.CurrentState == PreMatchFlowState.GameplayEntered &&
                coord.SceneActivationCount == 1 &&
                coord.TransitionTriggerCount == 1 &&
                (coord.OverlayCanvas == null || !coord.OverlayCanvas.gameObject.activeInHierarchy) &&
                allCoords.Length == 1;

            RecordPm(_pmReport.pvpAssertions, "PM-PVP-09", "GAMEPLAY_INTEGRITY", "PvP Gameplay Opponent & Native C++ Stats Match Revealed Rival",
                "GameplayStage runs with exact revealed rival name & native C++ stats; activated once; all overlays cleaned up",
                $"opp='{SpikeMetaSession.OpponentName}' native=({natAtk},{natDef},{natSpd},{natJmp}) expected=({_pmLockedPvpCandidate.stats.attack},{_pmLockedPvpCandidate.stats.defense},{_pmLockedPvpCandidate.stats.speed},{_pmLockedPvpCandidate.stats.jump}) actCount={coord.SceneActivationCount} coords={allCoords.Length}",
                statsExact && overlayCleaned);

            // Settle match cleanly and return to PvPArena to verify fresh non-repeating candidate generation
            SpikeMetaSession.SettleActiveMatch(SpikeMetaDataService.Instance, 11, 7);
            SpikeSceneSlideTransition.ForceImmediateLoadForTests = true;
            SpikeMetaSession.ReturnToMainMenu(MetaReturnPanel.PvPArenaLobby);
            SpikeSceneSlideTransition.ForceImmediateLoadForTests = false;
            AdvancePhase(PreMatchQaPhase.PvPReturnArenaVerifyFreshNonRepeat);
        }

        private static void ObservePvPFreshCandidatesOnReentry(double phaseElapsed)
        {
            var pvp = UnityEngine.Object.FindFirstObjectByType<PvPArenaScenePresenter>();
            if (pvp == null || SceneManager.GetActiveScene().name != "PvPArena" || phaseElapsed < 0.20)
                return;

            bool gotStake5 = pvp.TryGetPreparedCandidate(5, out PvpWagerCandidate freshC5);
            bool freshBatch = pvp.CurrentCandidateBatchEpoch > _pmFirstPvpEpoch &&
                              gotStake5 &&
                              !string.Equals(freshC5.rivalId, _pmLockedPvpCandidate.rivalId, StringComparison.Ordinal);

            RecordPm(_pmReport.pvpAssertions, "PM-PVP-10", "FRESH_CANDIDATES", "New PvP Search Attempt Fresh Non-Repeating Candidate",
                "Re-entering PvPArena generates fresh candidate batch & avoids repeating consumed (rivalId, stake=5)",
                $"newEpoch={pvp.CurrentCandidateBatchEpoch}>{_pmFirstPvpEpoch} prevRival={_pmLockedPvpCandidate.rivalId} newRival={freshC5.rivalId}",
                freshBatch);

            // Transition to PvECampaign unskipped test
            SpikeSceneSlideTransition.ForceImmediateLoadForTests = true;
            SpikeSceneRouter.NavigateToScene("PvECampaign", true, true);
            SpikeSceneSlideTransition.ForceImmediateLoadForTests = false;
            AdvancePhase(PreMatchQaPhase.BootToPvECampaignUnskipped);
        }

        private static StageBaseData SelectFirstNonTutorialUnlockedStage(PvECampaignScenePresenter pve)
        {
            var svc = SpikeMetaDataService.Instance;
            int targetIdx = 0;
            for (int i = 0; i < svc.BaseData.stages.Count; i++)
            {
                StageBaseData s = svc.BaseData.stages[i];
                if (s != null && !s.isTutorialStage)
                {
                    var prog = svc.GetStageProgress(s.id);
                    if (prog != null) prog.unlocked = true;
                    targetIdx = i;
                    break;
                }
            }
            pve.OnSelectStageIndex(targetIdx);
            pve.Refresh();
            Canvas.ForceUpdateCanvases();
            return svc.BaseData.stages[targetIdx];
        }

        private static void StartPvEUnskippedRun(PvECampaignScenePresenter pve)
        {
            SpikeSettingsService.Instance.SetLanguage("vi", false);
            _pmSelectedPveStage = SelectFirstNonTutorialUnlockedStage(pve);

            var coord = SpikePreMatchPresentationCoordinator.EnsureInstance();
            // Use 0.85s configurable durations (>= 17 guaranteed frames with 50ms dt cap) for unskipped PvE E2E verification
            coord.Timing.opponentRevealDuration = 0.85f;
            coord.Timing.versusIntroDuration = 0.85f;
            coord.Timing.loadingTargetDuration = 0.65f;

            bool clicked = SimulatePointerClick(pve.StartStageBtn.gameObject, out _, out _);
            bool startedRevealDirectly = clicked &&
                                         coord.IsSequenceRunning &&
                                         coord.CurrentState == PreMatchFlowState.OpponentReveal;

            RecordPm(_pmReport.pveAssertions, "PM-PVE-01", "PVE_FLOW", "PvECampaign Play Enters OpponentReveal Without Slot-Reel",
                "Uses selected stage opponent directly, skips Slot-Reel, & enters OpponentReveal",
                $"clicked={clicked} state={coord.CurrentState} stage={_pmSelectedPveStage.id} opp={coord.LockedContext?.OpponentName}",
                startedRevealDirectly && coord.LockedContext != null && coord.LockedContext.OpponentName == _pmSelectedPveStage.opponentName);

            AdvancePhase(PreMatchQaPhase.PvEStartUnskippedAndObserveReveal);
        }

        private static void ObservePvEUnskippedReveal()
        {
            var coord = SpikePreMatchPresentationCoordinator.Instance;
            if (coord == null) return;

            if (coord.CurrentState == PreMatchFlowState.OpponentReveal)
            {
                bool skipAvailable = coord.PvESkipButton != null &&
                                     coord.PvESkipButton.gameObject.activeInHierarchy &&
                                     coord.PvESkipButton.interactable;
                bool nameMatches = coord.RevealOpponentNameText != null &&
                                   coord.RevealOpponentNameText.text.IndexOf(_pmSelectedPveStage.opponentName, StringComparison.OrdinalIgnoreCase) >= 0;

                RecordPm(_pmReport.pveAssertions, "PM-PVE-02", "PVE_REVEAL", "PvE Stage Opponent Reveal & PvE-Exclusive Skip Visibility",
                    "Displays exact stage boss in Reveal & exposes active localized Skip button",
                    $"skipAvail={skipAvailable} skipTxt='{coord.PvESkipButton?.GetComponentInChildren<Text>()?.text}' revealName='{coord.RevealOpponentNameText?.text}'",
                    skipAvailable && nameMatches);

                AdvancePhase(PreMatchQaPhase.PvEObsVersusUnskipped);
            }
        }

        private static void ObservePvEUnskippedVersus()
        {
            var coord = SpikePreMatchPresentationCoordinator.Instance;
            if (coord == null) return;

            if (coord.CurrentState == PreMatchFlowState.VersusIntro)
            {
                bool vsNamesOk = coord.VersusOpponentNameText != null &&
                                 coord.VersusOpponentNameText.text.IndexOf(_pmSelectedPveStage.opponentName, StringComparison.OrdinalIgnoreCase) >= 0;
                RecordPm(_pmReport.pveAssertions, "PM-PVE-03", "PVE_VERSUS", "PvE Shared Versus Introduction Characters",
                    "Shared Versus displays player & selected PvE stage opponent",
                    $"oppCard='{coord.VersusOpponentNameText?.text}'",
                    vsNamesOk);
                AdvancePhase(PreMatchQaPhase.PvEAwaitGameplayUnskipped);
            }
        }

        private static void ObservePvEUnskippedGameplayEntered()
        {
            var coord = SpikePreMatchPresentationCoordinator.Instance;
            if (coord == null || coord.IsSequenceRunning || SpikeSceneSlideTransition.EnsureInstance().IsTransitionActive)
                return;

            if (SceneManager.GetActiveScene().name != "GameplayStage" ||
                SpikeSimulationManager.Instance == null ||
                SpikeSimulationManager.Instance.State != SpikeSimulationManager.RunState.Running)
                return;

            bool noSlotInHistory = true;
            for (int i = 0; i < coord.StateHistory.Count; i++)
            {
                if (coord.StateHistory[i] == PreMatchFlowState.SlotReelSpinning ||
                    coord.StateHistory[i] == PreMatchFlowState.SlotReelStopped)
                {
                    noSlotInHistory = false;
                }
            }

            SpikeNativeBridge.TryGetCharacterStats(SpikeNativeBridge.OPPONENT_ENTITY_ID, out float natAtk, out float natDef, out float natSpd, out float natJmp);
            bool statsOk = Mathf.Abs(natAtk - _pmSelectedPveStage.opponentAttack) < 0.01f &&
                           Mathf.Abs(natDef - _pmSelectedPveStage.opponentDefense) < 0.01f &&
                           Mathf.Abs(natSpd - _pmSelectedPveStage.opponentSpeed) < 0.01f &&
                           Mathf.Abs(natJmp - _pmSelectedPveStage.opponentJump) < 0.01f;

            RecordPm(_pmReport.pveAssertions, "PM-PVE-04", "PVE_GAMEPLAY", "PvE Unskipped Entry Into Gameplay & Stage Opponent Integrity",
                "Zero Slot-Reel states in history, single activation, & exact stage opponent stats in C++ simulation",
                $"noSlot={noSlotInHistory} actCount={coord.SceneActivationCount} native=({natAtk},{natDef},{natSpd},{natJmp})",
                noSlotInHistory && coord.SceneActivationCount == 1 && statsOk);

            // Restore default 2.0s timings before testing PvE Skip!
            coord.Timing.opponentRevealDuration = 2.00f;
            coord.Timing.versusIntroDuration = 2.00f;
            coord.Timing.loadingTargetDuration = 2.00f;

            SpikeSceneSlideTransition.ForceImmediateLoadForTests = true;
            SpikeMetaSession.ReturnToMainMenu(MetaReturnPanel.PvEStageSelect);
            SpikeSceneSlideTransition.ForceImmediateLoadForTests = false;
            AdvancePhase(PreMatchQaPhase.BootToPvECampaignSkipReveal);
        }

        private static void StartPvESkipRevealRun(PvECampaignScenePresenter pve)
        {
            _pmSelectedPveStage = SelectFirstNonTutorialUnlockedStage(pve);
            _pmGateHoldActive = true;
            SpikePreMatchPresentationCoordinator.SimulatedSceneReadinessGate = () => !_pmGateHoldActive;

            SimulatePointerClick(pve.StartStageBtn.gameObject, out _, out _);
            AdvancePhase(PreMatchQaPhase.PvEStartAndSkipDuringReveal);
        }

        private static void ExecutePvESkipDuringReveal()
        {
            var coord = SpikePreMatchPresentationCoordinator.Instance;
            if (coord == null || coord.CurrentState != PreMatchFlowState.OpponentReveal)
                return;

            Canvas.ForceUpdateCanvases();
            // Click Skip via EventSystem pointer raycast + invoke twice more to test idempotency
            bool clickedSkip = SimulatePointerClick(coord.PvESkipButton.gameObject, out _, out _);
            coord.OnClickPvESkip();
            coord.OnClickPvESkip();

            _pmGateReleaseTime = Time.realtimeSinceStartup + 0.35f;
            RecordPm(_pmReport.pveAssertions, "PM-PVE-05", "PVE_SKIP_REVEAL", "PvE Skip Button Pointer Click & Idempotency During Reveal",
                "Pointer click sets IsPvESkipRequested=true & hides Skip button idempotently",
                $"clicked={clickedSkip} skipReq={coord.IsPvESkipRequested} clickCount={coord.PvESkipClickCount} btnActive={coord.PvESkipButton.gameObject.activeSelf}",
                clickedSkip && coord.IsPvESkipRequested && !coord.PvESkipButton.gameObject.activeSelf);

            AdvancePhase(PreMatchQaPhase.PvESkipObserveLoadingGateCannotSkipRealReady);
        }

        private static void ObservePvESkipLoadingHoldGate()
        {
            var coord = SpikePreMatchPresentationCoordinator.Instance;
            if (coord == null || coord.CurrentState != PreMatchFlowState.Loading)
                return;

            if (_pmGateHoldActive && Time.realtimeSinceStartup >= _pmGateReleaseTime)
            {
                bool remainedInLoadingWhileNotReady =
                    coord.CurrentState == PreMatchFlowState.Loading &&
                    coord.SceneActivationCount == 0 &&
                    coord.CurrentDisplayedLoadingProgress <= 0.88f;

                RecordPm(_pmReport.pveAssertions, "PM-PVE-06", "PVE_SKIP_SAFETY", "PvE Skip Bypasses Optional Presentation But Cannot Skip Real Scene Readiness",
                    "Advances straight to Loading (skipping VersusIntro) & waits safely (<100%, 0 activations) while real readiness is pending",
                    $"state={coord.CurrentState} progress={coord.CurrentDisplayedLoadingProgress:P1} activations={coord.SceneActivationCount}",
                    remainedInLoadingWhileNotReady);

                _pmGateHoldActive = false;
                SpikePreMatchPresentationCoordinator.SimulatedSceneReadinessGate = null;
                AdvancePhase(PreMatchQaPhase.PvESkipAwaitGameplayEntered);
            }
        }

        private static void ObservePvESkipGameplayEntered()
        {
            var coord = SpikePreMatchPresentationCoordinator.Instance;
            if (coord == null || coord.IsSequenceRunning || SpikeSceneSlideTransition.EnsureInstance().IsTransitionActive)
                return;

            if (SceneManager.GetActiveScene().name != "GameplayStage" ||
                SpikeSimulationManager.Instance == null ||
                SpikeSimulationManager.Instance.State != SpikeSimulationManager.RunState.Running)
                return;

            bool hasVersusState = false;
            for (int i = 0; i < coord.StateHistory.Count; i++)
            {
                if (coord.StateHistory[i] == PreMatchFlowState.VersusIntro)
                {
                    hasVersusState = true;
                    break;
                }
            }
            bool skippedVersusCleanly = !hasVersusState &&
                                        coord.SceneActivationCount == 1 &&
                                        coord.TransitionTriggerCount == 1 &&
                                        SpikeMetaSession.OpponentName == _pmSelectedPveStage.opponentName;

            RecordPm(_pmReport.pveAssertions, "PM-PVE-07", "PVE_SKIP_COMPLETE", "PvE Skip Enters Gameplay Once With Intact Match Context",
                "Enters GameplayStage with 1 transition, 1 scene activation, & exact locked stage opponent",
                $"actCount={coord.SceneActivationCount} transCount={coord.TransitionTriggerCount} opp='{SpikeMetaSession.OpponentName}'",
                skippedVersusCleanly);

            SpikeSceneSlideTransition.ForceImmediateLoadForTests = true;
            SpikeMetaSession.ReturnToMainMenu(MetaReturnPanel.PvEStageSelect);
            SpikeSceneSlideTransition.ForceImmediateLoadForTests = false;
            AdvancePhase(PreMatchQaPhase.BootToPvECampaignSkipVersus);
        }

        private static void StartPvESkipVersusRun(PvECampaignScenePresenter pve)
        {
            _pmSelectedPveStage = SelectFirstNonTutorialUnlockedStage(pve);
            var coord = SpikePreMatchPresentationCoordinator.EnsureInstance();
            coord.Timing.opponentRevealDuration = 0.60f;
            coord.Timing.versusIntroDuration = 2.00f;
            coord.Timing.loadingTargetDuration = 2.00f;

            SimulatePointerClick(pve.StartStageBtn.gameObject, out _, out _);
            AdvancePhase(PreMatchQaPhase.PvEStartAndAwaitVersusThenSkip);
        }

        private static void ObservePvEAwaitVersusAndClickSkip()
        {
            var coord = SpikePreMatchPresentationCoordinator.Instance;
            if (coord == null || coord.CurrentState != PreMatchFlowState.VersusIntro)
                return;

            Canvas.ForceUpdateCanvases();
            bool clickedSkipInVersus = SimulatePointerClick(coord.PvESkipButton.gameObject, out _, out _);
            RecordPm(_pmReport.pveAssertions, "PM-PVE-08", "PVE_SKIP_VERSUS", "PvE Skip During Versus Introduction",
                "Skip button remains clickable during VersusIntro and advances immediately to Loading",
                $"clicked={clickedSkipInVersus} skipReq={coord.IsPvESkipRequested}",
                clickedSkipInVersus && coord.IsPvESkipRequested);

            AdvancePhase(PreMatchQaPhase.PvESkipVersusAwaitGameplay);
        }

        private static void ObservePvESkipVersusGameplayEntered()
        {
            var coord = SpikePreMatchPresentationCoordinator.Instance;
            if (coord == null || coord.IsSequenceRunning || SpikeSceneSlideTransition.EnsureInstance().IsTransitionActive)
                return;

            if (SceneManager.GetActiveScene().name != "GameplayStage" ||
                SpikeSimulationManager.Instance == null ||
                SpikeSimulationManager.Instance.State != SpikeSimulationManager.RunState.Running)
                return;

            // Restore exact 2.0s configurable timing defaults!
            coord.Timing.opponentRevealDuration = 2.00f;
            coord.Timing.versusIntroDuration = 2.00f;
            coord.Timing.loadingTargetDuration = 2.00f;

            // Verify Audio Volume & Mute compliance
            var audio = SpikeMetaAudioController.EnsureInstance();
            SpikeMetaAudioController.PreviewSettings(bgmMuted: false, sfxMuted: true, bgmVol: 0.8f, sfxVol: 0.8f, playPreviewTick: false);
            bool mutedRespected = audio.IsSfxMuted;
            SpikeMetaAudioController.SyncVolumesFromSave();

            RecordPm(_pmReport.sharedAndLoadingAssertions, "PM-SHR-03", "AUDIO_CLEANUP", "Audio Mute Respect & Zero Runtime Errors Across PvP/PvE E2E Flows",
                "SFX mute state respected & 0 runtime errors/exceptions across full PvP and PvE sequences",
                $"sfxMuteRespected={mutedRespected} errors={_pmRuntimeErrorCount} firstErr='{_pmFirstRuntimeError ?? "NONE"}'",
                mutedRespected && _pmRuntimeErrorCount == 0);

            // Move to 5-aspect responsive layout verification on PvPArena + PreMatch views!
            SpikeSceneSlideTransition.ForceImmediateLoadForTests = true;
            SpikeMetaSession.ReturnToMainMenu(MetaReturnPanel.PvPArenaLobby);
            SpikeSceneSlideTransition.ForceImmediateLoadForTests = false;
            _pmRespIndex = 0;
            _pmRespWaitFrames = 0;
            AdvancePhase(PreMatchQaPhase.ResponsiveAspectSweep);
        }

        private static void TickResponsivePreMatchSweep()
        {
            var pvp = UnityEngine.Object.FindFirstObjectByType<PvPArenaScenePresenter>();
            if (pvp == null || SceneManager.GetActiveScene().name != "PvPArena")
                return;

            if (_pmRespIndex >= ResponsiveConfigs.Length)
            {
                SetGameViewResolution(1920, 1080, "16:9_FHD");
                SpikeSettingsService.Instance.SetLanguage("en", false);
                FinishAndStopPlayMode();
                return;
            }

            var cfg = ResponsiveConfigs[_pmRespIndex];
            if (_pmRespWaitFrames == 0)
            {
                SetGameViewResolution(cfg.w, cfg.h, cfg.label);
                _pmRespWaitFrames = 1;
                return;
            }

            _pmRespWaitFrames++;
            if (_pmRespWaitFrames < 5)
            {
                return;
            }

            Canvas.ForceUpdateCanvases();
            VerifyPreMatchViewsAtResolution(pvp, cfg.label, (int)cfg.w, (int)cfg.h, cfg.cutout);

            _pmRespIndex++;
            _pmRespWaitFrames = 0;
        }

        private static void VerifyPreMatchViewsAtResolution(
            PvPArenaScenePresenter pvp,
            string aspectLabel,
            int expectedW,
            int expectedH,
            bool checkCutoutSafeArea)
        {
            SpikeSettingsService.Instance.SetLanguage("vi", false);
            pvp.Refresh();
            var coord = SpikePreMatchPresentationCoordinator.EnsureInstance();

            // Activate overlay views non-destructively for geometric inspection at this exact screen resolution
            const BindingFlags priv = BindingFlags.NonPublic | BindingFlags.Instance;
            var svc = SpikeMetaDataService.Instance;
            pvp.TryGetPreparedCandidate(5, out PvpWagerCandidate sampleCand);
            MethodInfo buildCtxMi = typeof(PvPArenaScenePresenter).GetMethod("BuildLockedPvPContext", BindingFlags.NonPublic | BindingFlags.Static);
            var sampleCtx = (PreMatchLockedContext)buildCtxMi.Invoke(null, new object[] { svc, sampleCand });

            typeof(SpikePreMatchPresentationCoordinator).GetField("lockedContext", priv).SetValue(coord, sampleCtx);
            typeof(SpikePreMatchPresentationCoordinator).GetMethod("ActivateOverlayCanvas", priv).Invoke(coord, new object[] { true });
            coord.SafeContentRoot.GetComponent<MetaSafeAreaFitter>()?.ApplyNow();

            // 1) Twin-Frame Slot-Reel & In-Place Reveal view geometry on 100% opaque black screen
            typeof(SpikePreMatchPresentationCoordinator).GetMethod("HideAllPhaseViews", priv).Invoke(coord, null);
            coord.SlotReelViewRoot.gameObject.SetActive(true);
            coord.BindTwinFrameStageForContext(svc.BaseData, isPvp: true, showMysteryWhileSearching: false);
            typeof(SpikePreMatchPresentationCoordinator).GetMethod("PopulateVerticalSlotReelCells", priv).Invoke(coord, new object[] { svc.BaseData });
            coord.ReelStripContent.anchoredPosition = new Vector2(0f, -coord.Timing.slotTargetSteps * coord.Timing.slotCellStepY);
            coord.RevealViewRoot.gameObject.SetActive(true);
            coord.RevealOpponentNameText.text = sampleCtx.OpponentName + " " + sampleCtx.OpponentJerseyTag;
            coord.PvESkipButton.gameObject.SetActive(true);
            Canvas.ForceUpdateCanvases();

            Rect viewportRect = GetScreenRect(coord.SlotViewportMaskRect);
            Rect frameRect = GetScreenRect(coord.CentralSelectionFrame);
            Rect targetRect = GetScreenRect(coord.LockedTargetReelCellRect);
            Rect leftHousingScr = GetScreenRect(coord.LeftPlayerFrameHousing);
            Rect rightHousingScr = GetScreenRect(coord.RightRivalFrameHousing);
            float twinOverlap = ComputeOverlapAreaPx(coord.LeftPlayerFrameHousing, coord.RightRivalFrameHousing, out _);
            float leftCenterOv = ComputeOverlapAreaPx(coord.LeftPlayerFrameHousing, coord.CenterMatchupColumnRect, out _);
            float rightCenterOv = ComputeOverlapAreaPx(coord.RightRivalFrameHousing, coord.CenterMatchupColumnRect, out _);
            float rightSkipOv = ComputeOverlapAreaPx(coord.RightRivalFrameHousing, coord.PvESkipButton.GetComponent<RectTransform>(), out _);
            bool opaqueBlackOk = coord.FullScreenBlocker != null && coord.FullScreenBlocker.color.a >= 0.999f;

            bool slotAlignedAndContained =
                opaqueBlackOk &&
                frameRect.xMin >= viewportRect.xMin - 24f &&
                frameRect.xMax <= viewportRect.xMax + 24f &&
                Mathf.Abs(frameRect.center.y - viewportRect.center.y) <= 2.0f &&
                Mathf.Abs(targetRect.center.y - frameRect.center.y) <= 1.5f &&
                viewportRect.xMin >= 0f && viewportRect.xMax <= Screen.width &&
                viewportRect.yMin >= 0f && viewportRect.yMax <= Screen.height;

            bool revNameFits = CheckTextFit(coord.RevealOpponentNameText, out _, out _, out _, out _);
            bool playerNameFits = CheckTextFit(coord.LeftPlayerNameText, out _, out _, out _, out _);
            bool revealInBounds =
                leftHousingScr.xMin >= 0f && leftHousingScr.xMax <= Screen.width &&
                leftHousingScr.yMin >= 0f && leftHousingScr.yMax <= Screen.height &&
                rightHousingScr.xMin >= 0f && rightHousingScr.xMax <= Screen.width &&
                rightHousingScr.yMin >= 0f && rightHousingScr.yMax <= Screen.height &&
                twinOverlap <= 0.5f && leftCenterOv <= 0.5f && rightCenterOv <= 0.5f && rightSkipOv <= 0.5f &&
                revNameFits && playerNameFits;
            coord.PvESkipButton.gameObject.SetActive(false);

            // 3) Versus view geometry (0px nameplate/VS overlap & contrast >= 7:1)
            typeof(SpikePreMatchPresentationCoordinator).GetMethod("HideAllPhaseViews", priv).Invoke(coord, null);
            coord.VersusViewRoot.gameObject.SetActive(true);
            coord.VersusViewRoot.Find("VersusSafeOverlay")?.GetComponent<MetaSafeAreaFitter>()?.ApplyNow();
            coord.VersusPlayerCardRect.anchoredPosition = new Vector2(24f, 24f);
            coord.VersusOpponentCardRect.anchoredPosition = new Vector2(-24f, 24f);
            coord.VersusCenterBadgeRoot.localScale = Vector3.one;
            Canvas.ForceUpdateCanvases();

            float vsCardOv = ComputeOverlapAreaPx(coord.VersusPlayerCardRect, coord.VersusOpponentCardRect, out _);
            float vsCenterOv1 = ComputeOverlapAreaPx(coord.VersusPlayerCardRect, coord.VersusCenterBadgeRoot, out _);
            float vsCenterOv2 = ComputeOverlapAreaPx(coord.VersusOpponentCardRect, coord.VersusCenterBadgeRoot, out _);
            Rect pCardScr = GetScreenRect(coord.VersusPlayerCardRect);
            Rect oCardScr = GetScreenRect(coord.VersusOpponentCardRect);
            float vsNameContrast = Mathf.Min(EstimateContrastRatio(coord.VersusPlayerNameText), EstimateContrastRatio(coord.VersusOpponentNameText));
            bool versusLayoutOk =
                vsCardOv <= 0.5f && vsCenterOv1 <= 0.5f && vsCenterOv2 <= 0.5f &&
                pCardScr.xMin >= -2f && oCardScr.xMax <= Screen.width + 2f &&
                pCardScr.yMin >= -2f && oCardScr.yMin >= -2f &&
                vsNameContrast >= 7.0f;

            // 4) Loading + Skip button geometry
            typeof(SpikePreMatchPresentationCoordinator).GetMethod("HideAllPhaseViews", priv).Invoke(coord, null);
            coord.LoadingViewRoot.gameObject.SetActive(true);
            coord.LoadingViewRoot.Find("LoadingSafeRoot")?.GetComponent<MetaSafeAreaFitter>()?.ApplyNow();
            coord.PvESkipButton.gameObject.SetActive(true);
            Canvas.ForceUpdateCanvases();

            var loadCard = coord.LoadingViewRoot.Find("LoadingSafeRoot/LoadingConsoleCard") as RectTransform;
            var skipRt = coord.PvESkipButton.GetComponent<RectTransform>();
            float loadSkipOv = ComputeOverlapAreaPx(loadCard, skipRt, out _);
            Rect skipScr = GetScreenRect(skipRt);
            bool safeCutoutOk = true;
            if (checkCutoutSafeArea)
            {
                Rect simCutout = new Rect(108f, 42f, expectedW - 216f, expectedH - 42f);
                Rect effSafe = MetaSafeAreaFitter.ComputeEffectiveSafeArea(expectedW, expectedH, simCutout);
                safeCutoutOk = effSafe.xMin >= 108f && effSafe.xMax <= expectedW - 108f;
            }
            bool loadingLayoutOk = loadSkipOv <= 0.5f &&
                                   skipScr.xMax <= Screen.width + 2f &&
                                   skipScr.yMax <= Screen.height + 2f &&
                                   safeCutoutOk;

            // Clean up inspection overlay
            coord.PvESkipButton.gameObject.SetActive(false);
            typeof(SpikePreMatchPresentationCoordinator).GetMethod("HideAllPhaseViews", priv).Invoke(coord, null);
            typeof(SpikePreMatchPresentationCoordinator).GetMethod("ActivateOverlayCanvas", priv).Invoke(coord, new object[] { false });

            RecordPm(_pmReport.responsiveAssertions, $"PM-RESP-{aspectLabel}", "RESPONSIVE",
                $"{aspectLabel} ({Screen.width}x{Screen.height}) SlotReel + Reveal + Versus + Loading Geometry",
                "Screen matches resolution, central frame aligned, 0px unintended overlaps, text fits, contrast >= 7:1, safe-area valid",
                $"res={Screen.width}x{Screen.height} slotOk={slotAlignedAndContained} revOk={revealInBounds} vsOk={versusLayoutOk}(C={vsNameContrast:F1}:1) loadOk={loadingLayoutOk}",
                Screen.width == expectedW && Screen.height == expectedH &&
                slotAlignedAndContained && revealInBounds && versusLayoutOk && loadingLayoutOk);
        }

        private static void FinishAndStopPlayMode()
        {
            EditorApplication.update -= TickPreMatchSuite;
            Application.logMessageReceived -= OnPreMatchLogReceived;
            SpikePreMatchPresentationCoordinator.SimulatedSceneReadinessGate = null;
            SpikeSceneSlideTransition.ForceImmediateLoadForTests = false;
            _pmPhase = PreMatchQaPhase.Complete;

            string tempPath = Path.Combine(Directory.GetCurrentDirectory(), "Temp", "UiUxDiagnostics", "prematch_suite_checkpoint.json");
            Directory.CreateDirectory(Path.GetDirectoryName(tempPath));
            File.WriteAllText(tempPath, JsonUtility.ToJson(_pmReport, prettyPrint: true), Encoding.UTF8);

            PreMatchStatusSummary = $"COMPLETE:pass={_pmReport.passCount},fail={_pmReport.failCount},total={_pmReport.totalAssertions}";
            EditorApplication.isPlaying = false;
        }

        public static string FinalizePreMatchAndRunP05EditSuite(string outputJsonAbsolutePath)
        {
            RestoreIsolatedPlayerSave();

            string tempPath = Path.Combine(Directory.GetCurrentDirectory(), "Temp", "UiUxDiagnostics", "prematch_suite_checkpoint.json");
            if (_pmReport == null && File.Exists(tempPath))
            {
                _pmReport = JsonUtility.FromJson<PreMatchTestSuiteReport>(File.ReadAllText(tempPath, Encoding.UTF8));
            }
            if (_pmReport == null)
            {
                return "ERROR: No PreMatch checkpoint found.";
            }

            // Run P05 deterministic EditMode acceptance suite (M01..M14)
            const BindingFlags staticNonPub = BindingFlags.NonPublic | BindingFlags.Static;
            typeof(SpikeSceneRouter).GetMethod("ResetStaticHistory", staticNonPub)?.Invoke(null, null);
            typeof(SpikeSceneSlideTransition).GetMethod("ResetStaticState", staticNonPub)?.Invoke(null, null);
            SpikeSceneSlideTransition.ForceImmediateLoadForTests = false;
            EditorSceneManager.OpenScene("Assets/Resources/New Scene.unity", OpenSceneMode.Single);

            int p05Pass = 0, p05Fail = 0;
            MethodInfo m = typeof(P05MetaProgressionAcceptanceTests).GetMethod("RunDeterministicEditModeChecks", staticNonPub);
            object[] args = { p05Pass, p05Fail };
            m.Invoke(null, args);
            p05Pass = (int)args[0];
            p05Fail = (int)args[1];

            _pmReport.p05AcceptanceSummary = $"P05 Deterministic Suite (M01..M14): pass={p05Pass}, fail={p05Fail}";
            if (p05Fail > 0)
            {
                _pmReport.failCount += p05Fail;
            }

            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/MainMenu.unity");
            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);

            File.WriteAllText(outputJsonAbsolutePath, JsonUtility.ToJson(_pmReport, prettyPrint: true), Encoding.UTF8);
            return $"FINALIZED:PreMatch(pass={_pmReport.passCount},fail={_pmReport.failCount}) | {_pmReport.p05AcceptanceSummary}";
        }
    }
}

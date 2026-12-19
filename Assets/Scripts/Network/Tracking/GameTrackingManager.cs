#if UNITY_5_3_OR_NEWER
using System;
using System.Collections;
using Network.Company;
using Network.FirebaseSink;
using Network.PveLog;
using Spike.Meta;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Network.Tracking
{
    /// <summary>
    /// Central Three-Sink Telemetry Coordinator (Single DontDestroyOnLoad Bootstrap):
    ///   - Sink 1: Private VPS MongoDB (PveLogServerSink — AI Training Start / Action <=1000 PhysicsTicks / End)
    ///   - Sink 2: Company Server SDK (TrackingLogSDK 1.4.1 — session_track, level_track 5s, and resource_track)
    ///   - Sink 3: Enterprise Firebase Analytics (Env-driven via telemetry.env — Automatic Firebase events ONLY)
    /// All sink invocations are isolated inside try/catch blocks so telemetry can never disrupt 60Hz gameplay.
    /// </summary>
    [DefaultExecutionOrder(-60)]
    public sealed class GameTrackingManager : MonoBehaviour
    {
        public static GameTrackingManager Instance { get; private set; }

        public TelemetryEnvConfig EnvConfig { get; private set; }
        public CompanyTrackingAdapter CompanySdk { get; private set; }
        public FirebaseEnvAnalyticsService FirebaseAuto { get; private set; }
        public MatchTrackingCollector MatchCollector { get; private set; }
        public PveLogServerSink VpsSink { get; private set; }

        private float nextVpsDrainUnscaledTime;
        private bool bootCompleted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticsOnPlayModeEnter()
        {
            Instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrapAfterSceneLoad()
        {
            if (Instance != null) return;

            var host = new GameObject("[GameTrackingManager]");
            DontDestroyOnLoad(host);
            host.AddComponent<GameTrackingManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneUnloaded += OnSceneUnloaded;

            StartCoroutine(BootstrapAllSinksCoroutine());
        }

        private IEnumerator BootstrapAllSinksCoroutine()
        {
            TelemetryEnvConfig loadedEnv = null;
            yield return TelemetryEnvConfig.LoadAsync(cfg => loadedEnv = cfg);
            EnvConfig = loadedEnv ?? TelemetryEnvConfig.LoadSynchronous();

            CompanySdk = new CompanyTrackingAdapter();
            FirebaseAuto = new FirebaseEnvAnalyticsService();
            VpsSink = new PveLogServerSink(this);

            bool vpsEnabled = EnvConfig.HasVpsEnabledOverride ? EnvConfig.VpsLogEnabled : false;
            MatchCollector = new MatchTrackingCollector(CompanySdk, VpsSink, vpsEnabled);

            // 1. Initialize Company TrackingLogSDK 1.4.1
            try
            {
                CompanySdk.Initialize(EnvConfig, MatchCollector.BuildCurrentMetricsSnapshot);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GameTracking] CompanyTrackingAdapter init warning: " + ex.Message);
            }

            // 2. Initialize Env-driven Firebase Analytics (Auto-collected events ONLY)
            try
            {
                FirebaseAuto.InitializeFromEnv(EnvConfig);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GameTracking] FirebaseEnvAnalyticsService init warning: " + ex.Message);
            }

            // 3. Initialize Private VPS MongoDB Sink (if enabled in telemetry.env or local config)
            try
            {
                VpsSink.InitializeAsync();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GameTracking] PveLogServerSink init warning: " + ex.Message);
            }

            bootCompleted = true;
        }

        private void Update()
        {
            if (!bootCompleted || MatchCollector == null) return;

            try
            {
                // Sync dynamic VPS enable state once PveLogServerConfig finishes async load
                if (VpsSink?.CurrentConfig != null && !EnvConfig.HasVpsEnabledOverride)
                {
                    MatchCollector.SetVpsLoggingEnabled(VpsSink.CurrentConfig.IsReadyToUpload);
                }
                MatchCollector.TickBinding(Time.unscaledTime, ref nextVpsDrainUnscaledTime);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GameTracking] MatchCollector tick warning: " + ex.Message);
            }
        }

        private void OnSceneUnloaded(Scene unloadedScene)
        {
            try
            {
                MatchCollector?.HandleSceneUnloaded(unloadedScene);
            }
            catch { }
        }

        private void OnApplicationQuit()
        {
            try
            {
                MatchCollector?.Shutdown();
            }
            catch { }
        }

        private void OnDestroy()
        {
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // =====================================================================
        // STATIC SAFE HOOK FACADE FOR GAMEPLAY & META PRESENTERS
        // =====================================================================

        public static void NotifyMatchCompleted(int playerScore, int botScore)
        {
            try
            {
                Instance?.MatchCollector?.SealActiveMatch("completed", playerScore, botScore);
            }
            catch { }
        }

        public static void NotifyMatchTerminated(string reason)
        {
            try
            {
                if (Instance?.MatchCollector == null) return;
                MatchResultMetricsSnapshot snap = Instance.MatchCollector.BuildCurrentMetricsSnapshot();
                Instance.MatchCollector.SealActiveMatch(reason ?? "terminated", snap.playerScore, snap.botScore);
            }
            catch { }
        }

        public static void NotifyMatchPauseChanged(bool paused, string reason = "menu")
        {
            try
            {
                Instance?.MatchCollector?.NotifyPauseChanged(paused, reason);
            }
            catch { }
        }

        public static void NotifySpikeModeChanged(string newModeName)
        {
            try
            {
                Instance?.MatchCollector?.NotifySpikeModeSwitched(newModeName);
            }
            catch { }
        }

        public static void NotifyTutorialStep(string phaseId, int stepIdx, int stepTotal, string status, int retryCount)
        {
            try
            {
                Instance?.MatchCollector?.UpdateTutorialProgress(phaseId, stepIdx, stepTotal, status, retryCount);
            }
            catch { }
        }

        public static void NotifyTutorialSkip(string stageId, string phaseId, int stepIdx)
        {
            try
            {
                Instance?.MatchCollector?.NotifyTutorialSkipped(stageId, phaseId, stepIdx);
            }
            catch { }
        }

        // --- Economy & Resource Hooks (-> Company TrackingLogSDK 1.4.1 resource_track) ---

        public static void NotifyPvESettled(MatchSettlementResult res, int accountLevelAfter, int goldAfter, int expAfter, int diamondsAfter)
        {
            if (res == null) return;
            try
            {
                Instance?.MatchCollector?.RecordPvESettlementRewards(res, accountLevelAfter, diamondsAfter);
                int diamondDelta = res.firstThreeStarDiamondEarned + res.levelUpDiamondsEarned;
                Instance?.CompanySdk?.TrackCurrencyChange(
                    "pve_settle_" + (res.stageId ?? "stage"),
                    res.goldEarned,
                    res.upgradeExpEarned,
                    diamondDelta,
                    goldAfter,
                    expAfter,
                    diamondsAfter);
            }
            catch { }
        }

        public static void NotifyPvPSettled(PvPSettlementResult res, int accountLevelAfter, int goldAfter, int expAfter, int diamondsAfter)
        {
            if (res == null || !res.valid) return;
            try
            {
                Instance?.MatchCollector?.RecordPvPSettlementRewards(res, accountLevelAfter, diamondsAfter);
                if (res.payoutDiamonds > 0)
                {
                    Instance?.CompanySdk?.TrackCurrencyChange(
                        "pvp_win_payout",
                        0,
                        0,
                        res.payoutDiamonds,
                        goldAfter,
                        expAfter,
                        diamondsAfter);
                }
            }
            catch { }
        }

        public static void NotifyPvPWagerEntered(int stakeDiamonds, int goldAfter, int expAfter, int diamondsAfter)
        {
            try
            {
                Instance?.CompanySdk?.TrackArenaWagerEnter(stakeDiamonds, diamondsAfter);
                Instance?.CompanySdk?.TrackCurrencyChange(
                    "pvp_wager_escrow",
                    0,
                    0,
                    -stakeDiamonds,
                    goldAfter,
                    expAfter,
                    diamondsAfter);
            }
            catch { }
        }

        public static void NotifyPvPEscrowForfeited()
        {
            try
            {
                NotifyMatchTerminated("forfeit_escrow");
            }
            catch { }
        }

        public static void NotifyGachaPull(
            int pullCount,
            int diamondsSpent,
            int newCharsCount,
            int dupStonesCount,
            string highestRarity,
            int overflowGold,
            int overflowExp,
            int goldAfter,
            int expAfter,
            int diamondsAfter)
        {
            try
            {
                Instance?.CompanySdk?.TrackGachaPull(
                    pullCount,
                    diamondsSpent,
                    newCharsCount,
                    dupStonesCount,
                    highestRarity,
                    overflowGold,
                    overflowExp,
                    diamondsAfter);
                Instance?.CompanySdk?.TrackCurrencyChange(
                    pullCount > 1 ? "gacha_pull_batch" : "gacha_pull_single",
                    overflowGold,
                    overflowExp,
                    -diamondsSpent,
                    goldAfter,
                    expAfter,
                    diamondsAfter);
            }
            catch { }
        }

        public static void NotifyCharacterStatAdjust(
            string characterId,
            int atkSteps,
            int defSteps,
            int spdSteps,
            int jmpSteps,
            int goldCost,
            int expCost,
            int projectedLevel,
            int goldAfter,
            int expAfter,
            int diamondsAfter)
        {
            try
            {
                Instance?.CompanySdk?.TrackCharacterStatAdjust(
                    characterId,
                    atkSteps,
                    defSteps,
                    spdSteps,
                    jmpSteps,
                    goldCost,
                    expCost,
                    projectedLevel,
                    goldAfter,
                    expAfter);
                Instance?.CompanySdk?.TrackCurrencyChange(
                    "character_stat_adjust",
                    -goldCost,
                    -expCost,
                    0,
                    goldAfter,
                    expAfter,
                    diamondsAfter);
            }
            catch { }
        }

        public static void NotifyCharacterBreakthrough(
            string characterId,
            string materialKey,
            int prevTier,
            int newTier,
            int remainingStones,
            int pointsAdded)
        {
            try
            {
                Instance?.CompanySdk?.TrackCharacterBreakthrough(
                    characterId,
                    materialKey,
                    prevTier,
                    newTier,
                    remainingStones,
                    pointsAdded);
            }
            catch { }
        }

        public static void NotifyMaterialFusion(
            string sourceMaterialKey,
            string targetMaterialKey,
            string sourceRarity,
            string targetRarity,
            int stonesSpent,
            int stonesCreated,
            int remainingSourceStones,
            int newTargetStones)
        {
            try
            {
                Instance?.CompanySdk?.TrackMaterialFusion(
                    sourceMaterialKey,
                    targetMaterialKey,
                    sourceRarity,
                    targetRarity,
                    stonesSpent,
                    stonesCreated,
                    remainingSourceStones,
                    newTargetStones);
            }
            catch { }
        }

        public static void NotifyCharacterEquip(string characterId)
        {
            try
            {
                Instance?.CompanySdk?.TrackCharacterEquip(characterId);
            }
            catch { }
        }
    }
}
#endif

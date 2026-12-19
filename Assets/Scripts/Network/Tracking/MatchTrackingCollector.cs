#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using Assets.Table;
using Native;
using Network.Company;
using Network.PveLog;
using Spike.Meta;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Network.Tracking
{
    /// <summary>
    /// Zero-GC 60 Hz PhysicsTick Match Telemetry Collector:
    /// - Single subscriber to SimulationDataTable.OnSnapshotCommitted.
    /// - Deduplicates frozen slow-motion (9/10 frames) and victory-freeze ticks via boundDataTable.CurrentPhysicsTick.
    /// - Feeds Sink 1 (PveLogServerSink: Start / Action <=1000 event frames / End) with zero Firebase dependency.
    /// - Feeds Sink 2 (CompanyTrackingAdapter: 42-field lazy MatchResultMetricsSnapshot + 10 pipe-delimited events).
    /// </summary>
    public sealed class MatchTrackingCollector
    {
        public const int VpsBatchFlushEventThreshold = 1000;
        private const float MoveThreshold = 0.1f;
        private const float SimFloorPx = 265.0f;
        private const float SimPixelsPerMeter = 80.0f;
        private const float SimSpeedToKmh = (60.0f / SimPixelsPerMeter) * 3.6f; // 2.7f

        private readonly List<PveLogServerSink.FrameEntry> vpsBatchBuffer =
            new List<PveLogServerSink.FrameEntry>(VpsBatchFlushEventThreshold + 32);

        private readonly CompanyTrackingAdapter companyAdapter;
        private readonly PveLogServerSink vpsSink;

        private SimulationDataTable boundDataTable;
        private bool enableVpsLogging;
        private bool hasActiveMatch;
        private bool matchSealed;
        private bool isTutorialSession;

        private string lockedUserId = "";
        private string matchYdm = "";
        private string matchTime = "";
        private string activeSceneName = "";
        private string activeLevelId = "exhibition_01";
        private string activeLevelType = "exhibition";

        private PveLogServerSink.StatsSnapshot playerStartStats;
        private PveLogServerSink.StatsSnapshot botStartStats;
        private MatchResultMetricsSnapshot metrics;

        private ulong matchBasePhysicsTick;
        private ulong rallyStartPhysicsTick;
        private ulong lastObservedRawTick = ulong.MaxValue;
        private ulong lastObservedPhysicsTick = ulong.MaxValue;

        private int prevPlayerIntent;
        private int prevBotIntent;
        private int prevLeftScore;
        private int prevRightScore;
        private int prevTotalScore;
        private bool prevMatchFinished;
        private uint lastRallyTouches;
        private bool seenMatchHistoryForCurrentLevel;

        public int CurrentVpsBufferedFrames => vpsBatchBuffer.Count;
        public int TotalEventFramesInMatch { get; private set; }
        public bool HasActiveMatch => hasActiveMatch && !matchSealed;
        public PveLogServerSink VpsSink => vpsSink;

        public MatchTrackingCollector(CompanyTrackingAdapter company, PveLogServerSink vps, bool vpsEnabled)
        {
            companyAdapter = company;
            vpsSink = vps;
            enableVpsLogging = vpsEnabled;
        }

        public void SetVpsLoggingEnabled(bool enabled)
        {
            enableVpsLogging = enabled;
        }

        public MatchResultMetricsSnapshot BuildCurrentMetricsSnapshot()
        {
            return metrics;
        }

        public void TickBinding(float unscaledTime, ref float nextVpsDrainTime)
        {
            SimulationDataTable candidate = SimulationDataTable.Instance;
            if (candidate != boundDataTable)
            {
                if (boundDataTable != null)
                {
                    SealActiveMatch("scene_change", metrics.playerScore, metrics.botScore);
                    UnbindDataTable();
                }

                if (candidate != null)
                {
                    BindDataTable(candidate);
                }
            }

            if (enableVpsLogging && vpsSink != null && unscaledTime >= nextVpsDrainTime)
            {
                nextVpsDrainTime = unscaledTime + 8.0f;
                vpsSink.TryStartDrain();
            }
        }

        public void HandleSceneUnloaded(Scene unloadedScene)
        {
            if (hasActiveMatch && !matchSealed &&
                string.Equals(unloadedScene.name, activeSceneName, StringComparison.Ordinal))
            {
                SealActiveMatch("exit_scene", metrics.playerScore, metrics.botScore);
            }
        }

        public void NotifyPauseChanged(bool paused, string reason = "menu")
        {
            if (!hasActiveMatch || matchSealed) return;
            if (paused)
            {
                metrics.pauseCount++;
            }
            companyAdapter?.NotifyPauseStateChanged(paused, reason);
        }

        public void NotifySpikeModeSwitched(string modeName)
        {
            if (!hasActiveMatch || matchSealed) return;
            companyAdapter?.EmitSpikeModeSwitch(modeName);
        }

        public void UpdateTutorialProgress(string phaseId, int stepIdx, int stepTotal, string status, int retryCount)
        {
            metrics.tutorialPhaseId = phaseId ?? "";
            metrics.tutorialStepIndex = stepIdx;
            metrics.tutorialStepTotal = stepTotal;
            metrics.tutorialRetryCount = retryCount;
            companyAdapter?.EmitTutorialStep(phaseId, stepIdx, stepTotal, status, retryCount);
        }

        public void NotifyTutorialSkipped(string stageId, string phaseId, int stepIdx)
        {
            companyAdapter?.EmitTutorialSkip(stageId, phaseId, stepIdx);
        }

        public void RecordPvESettlementRewards(MatchSettlementResult res, int accountLevelAfter, int diamondsAfter)
        {
            if (res == null) return;
            metrics.starsEarned = res.starsEarned;
            metrics.isFirstThreeStar = res.firstThreeStarDiamondEarned > 0 ? 1 : 0;
            metrics.goldEarned = res.goldEarned;
            metrics.upgradeExpEarned = res.upgradeExpEarned;
            metrics.diamondsDelta = res.firstThreeStarDiamondEarned + res.levelUpDiamondsEarned;
            metrics.accountLevelAfter = accountLevelAfter;
            metrics.diamondsBalanceAfter = diamondsAfter;
        }

        public void RecordPvPSettlementRewards(PvPSettlementResult res, int accountLevelAfter, int diamondsAfter)
        {
            if (res == null) return;
            metrics.diamondsDelta = res.netDiamondDelta;
            metrics.accountLevelAfter = accountLevelAfter;
            metrics.diamondsBalanceAfter = diamondsAfter;
        }

        public void SealActiveMatch(string endReason, int finalPlayerScore, int finalBotScore)
        {
            if (!hasActiveMatch || matchSealed) return;

            hasActiveMatch = false;
            matchSealed = true;
            lastObservedRawTick = ulong.MaxValue;
            lastObservedPhysicsTick = ulong.MaxValue;

            metrics.playerScore = finalPlayerScore;
            metrics.botScore = finalBotScore;

            SpikeMetaDataService svc = SpikeMetaDataService.Instance;
            if (svc != null && svc.PlayerData != null)
            {
                if (metrics.accountLevelAfter <= 0) metrics.accountLevelAfter = svc.PlayerData.accountLevel;
                metrics.diamondsBalanceAfter = svc.PlayerData.diamonds;
            }

            // 1. Flush VPS Sink (Start / remaining Action frames / End) for non-tutorial matches
            if (enableVpsLogging && !isTutorialSession && vpsSink != null &&
                (TotalEventFramesInMatch > 0 || vpsBatchBuffer.Count > 0))
            {
                vpsSink.SpoolMatchBatch(
                    knownUserId: lockedUserId,
                    matchYdm: matchYdm,
                    matchTime: matchTime,
                    isFinalEndBatch: true,
                    playerStart: playerStartStats,
                    botStart: botStartStats,
                    eventFrames: vpsBatchBuffer,
                    playerScore: finalPlayerScore,
                    botScore: finalBotScore);
                vpsBatchBuffer.Clear();
                vpsSink.TryStartDrain();
            }
            else
            {
                vpsBatchBuffer.Clear();
            }

            // 2. Finalize Company TrackingLogSDK 1.4.1 level attempt (strictly once!)
            if (companyAdapter != null && companyAdapter.HasOpenLevelAttempt)
            {
                bool isCompleted = string.Equals(endReason, "completed", StringComparison.OrdinalIgnoreCase);
                if (isCompleted)
                {
                    if (isTutorialSession || finalPlayerScore > finalBotScore)
                    {
                        companyAdapter.EndAttemptWin();
                    }
                    else
                    {
                        companyAdapter.EndAttemptLose("score_deficit");
                    }
                }
                else if (string.Equals(endReason, "forfeit_escrow", StringComparison.OrdinalIgnoreCase))
                {
                    companyAdapter.EndAttemptLose("forfeit_escrow");
                }
                else
                {
                    companyAdapter.EndAttemptQuit();
                }
            }

            TrackingIdentity.ReleaseMatchUserIdLock();
        }

        public void Shutdown()
        {
            SealActiveMatch("app_quit", metrics.playerScore, metrics.botScore);
            UnbindDataTable();
        }

        private void BindDataTable(SimulationDataTable table)
        {
            boundDataTable = table;
            boundDataTable.OnSnapshotCommitted -= HandleSnapshotCommitted;
            boundDataTable.OnSnapshotCommitted += HandleSnapshotCommitted;
        }

        private void UnbindDataTable()
        {
            if (boundDataTable != null)
            {
                boundDataTable.OnSnapshotCommitted -= HandleSnapshotCommitted;
                boundDataTable = null;
            }
        }

        private void BeginNewMatchSession(ulong initialPhysicsTick, bool isRestart)
        {
            if (hasActiveMatch && !matchSealed)
            {
                SealActiveMatch("restart", metrics.playerScore, metrics.botScore);
            }

            DateTime nowLocal = DateTime.Now;
            lockedUserId = TrackingIdentity.LockUserIdForActiveMatch();
            matchYdm = nowLocal.ToString("yyyyddMM");
            matchTime = nowLocal.ToString("HHmmssfff");
            activeSceneName = SceneManager.GetActiveScene().name ?? "";

            ResolveCanonicalLevelInfo(activeSceneName, out activeLevelId, out activeLevelType, out isTutorialSession);

            hasActiveMatch = true;
            matchSealed = false;
            matchBasePhysicsTick = initialPhysicsTick > 0 ? initialPhysicsTick - 1UL : 0UL;
            rallyStartPhysicsTick = initialPhysicsTick;
            TotalEventFramesInMatch = 0;
            vpsBatchBuffer.Clear();

            prevPlayerIntent = 0;
            prevBotIntent = 0;
            prevLeftScore = 0;
            prevRightScore = 0;
            prevTotalScore = 0;
            prevMatchFinished = false;
            lastRallyTouches = 0;

            SpikeNativeBridge.TryGetCharacterStats(
                SimulationDataTable.ENTITY_PLAYER,
                out float pAtk, out float pDef, out float pSpd, out float pJmp);
            SpikeNativeBridge.TryGetCharacterStats(
                SimulationDataTable.ENTITY_OPPONENT_1,
                out float bAtk, out float bDef, out float bSpd, out float bJmp);

            playerStartStats = new PveLogServerSink.StatsSnapshot
            {
                atk = Mathf.RoundToInt(pAtk),
                def = Mathf.RoundToInt(pDef),
                speed = Mathf.RoundToInt(pSpd),
                jump = Mathf.RoundToInt(pJmp)
            };
            botStartStats = new PveLogServerSink.StatsSnapshot
            {
                atk = Mathf.RoundToInt(bAtk),
                def = Mathf.RoundToInt(bDef),
                speed = Mathf.RoundToInt(bSpd),
                jump = Mathf.RoundToInt(bJmp)
            };

            bool assistOn = SpikeSettingsService.Instance == null ||
                            SpikeSettingsService.Instance.Current == null ||
                            SpikeSettingsService.Instance.Current.enableSpikeAssist;
            SpikeMetaDataService svc = SpikeMetaDataService.Instance;
            int accLv = svc?.PlayerData != null ? svc.PlayerData.accountLevel : 1;
            int curDiamonds = svc?.PlayerData != null ? svc.PlayerData.diamonds : 0;

            string charId = !string.IsNullOrWhiteSpace(SpikeMetaSession.PlayerCharacterId)
                ? SpikeMetaSession.PlayerCharacterId
                : (svc?.PlayerData != null ? svc.PlayerData.equippedCharacterId : "char_default");
            string charRarity = !string.IsNullOrWhiteSpace(SpikeMetaSession.PlayerRarity) ? SpikeMetaSession.PlayerRarity : "C";
            string oppId = SpikeMetaSession.Mode == MetaMatchMode.PvP && !string.IsNullOrWhiteSpace(SpikeMetaSession.PvpRivalId)
                ? SpikeMetaSession.PvpRivalId
                : activeLevelId;
            int stake = SpikeMetaSession.Mode == MetaMatchMode.PvP ? SpikeMetaSession.PvpStake : 0;
            int targetPts = SpikeMetaSession.IsMetaMatchActive ? Mathf.Max(1, SpikeMetaSession.TargetScore) : 15;

            metrics = new MatchResultMetricsSnapshot
            {
                playerScore = 0,
                botScore = 0,
                targetScore = targetPts,
                rallyCount = 0,
                playerStaminaPct = 100,
                botStaminaPct = 100,
                staminaBreakCount = 0,
                playerCharId = charId,
                playerCharRarity = charRarity,
                playerAtk = playerStartStats.atk,
                playerDef = playerStartStats.def,
                playerSpd = playerStartStats.speed,
                playerJmp = playerStartStats.jump,
                opponentId = oppId,
                opponentAtk = botStartStats.atk,
                opponentDef = botStartStats.def,
                opponentSpd = botStartStats.speed,
                opponentJmp = botStartStats.jump,
                spikeAssistEnabled = assistOn ? 1 : 0,
                accountLevelAfter = accLv,
                diamondsBalanceAfter = curDiamonds,
                tutorialPhaseId = ""
            };

            bool useRetry = isRestart && seenMatchHistoryForCurrentLevel;
            seenMatchHistoryForCurrentLevel = true;

            companyAdapter?.BeginLevelAttempt(activeLevelId, activeLevelType, useRetry);

            int pOvr = (playerStartStats.atk + playerStartStats.def + playerStartStats.speed + playerStartStats.jump) / 4;
            int bOvr = (botStartStats.atk + botStartStats.def + botStartStats.speed + botStartStats.jump) / 4;
            companyAdapter?.EmitMatchSetup(charId, charRarity, pOvr, oppId, bOvr, stake, assistOn);
        }

        private void HandleSnapshotCommitted(ulong rawTick)
        {
            if (boundDataTable == null || !boundDataTable.IsInitialized) return;

            ulong physicsTick = boundDataTable.CurrentPhysicsTick;

            bool tickRollbackDetected =
                hasActiveMatch &&
                ((lastObservedRawTick != ulong.MaxValue && rawTick < lastObservedRawTick) ||
                 (lastObservedPhysicsTick != ulong.MaxValue && physicsTick < lastObservedPhysicsTick) ||
                 (lastObservedRawTick == 1UL && rawTick == 1UL));
            lastObservedRawTick = rawTick;

            if (tickRollbackDetected)
            {
                lastObservedPhysicsTick = ulong.MaxValue;
            }

            // Deduplicate slow-motion frozen ticks (9/10 ticks) & victory-freeze ticks!
            if (physicsTick == 0 || physicsTick == lastObservedPhysicsTick)
                return;

            lastObservedPhysicsTick = physicsTick;

            SimulationMatchRecord match = boundDataTable.MatchRecord;
            int totalScore = match.leftScore + match.rightScore;

            if (!hasActiveMatch ||
                tickRollbackDetected ||
                (prevMatchFinished && !match.finished) ||
                (prevTotalScore > 0 && totalScore == 0 && !match.finished))
            {
                BeginNewMatchSession(physicsTick, isRestart: hasActiveMatch || tickRollbackDetected);
            }

            prevMatchFinished = match.finished;
            metrics.playerScore = match.leftScore;
            metrics.botScore = match.rightScore;
            metrics.playerStaminaPct = boundDataTable.PlayerStaminaPercent;
            metrics.botStaminaPct = boundDataTable.OpponentStaminaPercent;

            if (match.touchCount > 0)
            {
                lastRallyTouches = match.touchCount;
            }

            if (matchSealed) return;

            SimulationEntityRecord player = boundDataTable.GetEntity(SimulationDataTable.ENTITY_PLAYER);
            SimulationEntityRecord bot = boundDataTable.GetEntity(SimulationDataTable.ENTITY_OPPONENT_1);
            SimulationEntityRecord ball = boundDataTable.GetEntity(SimulationDataTable.ENTITY_BALL);

            int pIntent = player.hasCharacterIntent ? player.finalIntent : 0;
            int bIntent = bot.hasCharacterIntent ? bot.finalIntent : 0;
            bool assistOn = metrics.spikeAssistEnabled == 1;

            // Edge-detected Player & Bot actions for Company SDK counters & pipe-delimited events
            if (pIntent != 0 && pIntent != prevPlayerIntent)
            {
                AccumulateActionMetrics("player", pIntent, metrics.playerStaminaPct, assistOn, in match, in ball);
            }
            if (bIntent != 0 && bIntent != prevBotIntent)
            {
                AccumulateActionMetrics("bot", bIntent, metrics.botStaminaPct, false, in match, in ball);
            }
            prevPlayerIntent = pIntent;
            prevBotIntent = bIntent;

            // Edge-detected Rally Point scored
            if (totalScore > prevTotalScore)
            {
                metrics.rallyCount++;
                string scorer = match.leftScore > prevLeftScore ? "player" : "bot";
                float rallySec = physicsTick >= rallyStartPhysicsTick
                    ? (physicsTick - rallyStartPhysicsTick) / 60.0f
                    : 0f;
                companyAdapter?.EmitRallyPoint(
                    metrics.rallyCount,
                    scorer,
                    "point",
                    match.leftScore,
                    match.rightScore,
                    lastRallyTouches,
                    rallySec);
                rallyStartPhysicsTick = physicsTick;
                lastRallyTouches = 0;
            }
            prevLeftScore = match.leftScore;
            prevRightScore = match.rightScore;
            prevTotalScore = totalScore;

            // Sink 1: Private VPS AI Training Event-Only Frame Stack (non-tutorial matches)
            if (enableVpsLogging && !isTutorialSession && vpsSink != null)
            {
                string pAction = MapFinalIntentToName(pIntent);
                string pMove = ResolveMoveName(in player);
                string bAction = MapFinalIntentToName(bIntent);
                string bMove = ResolveMoveName(in bot);

                if (pAction != "None" || pMove != "None" || bAction != "None" || bMove != "None")
                {
                    long relativeFrame = physicsTick >= matchBasePhysicsTick
                        ? (long)(physicsTick - matchBasePhysicsTick)
                        : (long)physicsTick;

                    vpsBatchBuffer.Add(new PveLogServerSink.FrameEntry
                    {
                        Frame = relativeFrame,
                        PlayerMove = pMove,
                        PlayerAction = pAction,
                        BotMove = bMove,
                        BotAction = bAction
                    });
                    TotalEventFramesInMatch++;

                    if (vpsBatchBuffer.Count >= VpsBatchFlushEventThreshold && !match.finished)
                    {
                        vpsSink.SpoolMatchBatch(
                            knownUserId: lockedUserId,
                            matchYdm: matchYdm,
                            matchTime: matchTime,
                            isFinalEndBatch: false,
                            playerStart: playerStartStats,
                            botStart: botStartStats,
                            eventFrames: vpsBatchBuffer,
                            playerScore: match.leftScore,
                            botScore: match.rightScore);
                        vpsBatchBuffer.Clear();
                        vpsSink.TryStartDrain();
                    }
                }
            }

            if (match.finished)
            {
                SealActiveMatch("completed", match.leftScore, match.rightScore);
            }
        }

        private void AccumulateActionMetrics(
            string actor,
            int intent,
            int actorStaminaPct,
            bool assistOn,
            in SimulationMatchRecord match,
            in SimulationEntityRecord ball)
        {
            bool isPlayer = string.Equals(actor, "player", StringComparison.Ordinal);
            float ballKmh = Mathf.Max(0f, ball.ballSpeed * SimSpeedToKmh);
            float heightM = match.spikeContactHeight > SimFloorPx
                ? (match.spikeContactHeight - SimFloorPx) / SimPixelsPerMeter
                : Mathf.Max(0f, (ball.posY - SimFloorPx) / SimPixelsPerMeter);
            bool slowMo = boundDataTable != null && boundDataTable.DidSlowMotionTriggerThisTick;

            switch (intent)
            {
                case 1: // Jump
                    if (isPlayer) metrics.jumpCount++;
                    break;
                case 5: // Bump
                    if (isPlayer) metrics.bumpCount++;
                    bool broken = actorStaminaPct <= 0;
                    if (broken) metrics.staminaBreakCount++;
                    companyAdapter?.EmitDefenseAction(actor, "bump", actorStaminaPct, broken, assistOn);
                    break;
                case 6: // Slide
                    if (isPlayer) metrics.slideCount++;
                    companyAdapter?.EmitDefenseAction(actor, "slide", actorStaminaPct, actorStaminaPct <= 0, assistOn);
                    break;
                case 7: // Set
                    if (isPlayer) metrics.setCount++;
                    companyAdapter?.EmitDefenseAction(actor, "set", actorStaminaPct, false, assistOn);
                    break;
                case 8: // Serve (Float)
                    if (isPlayer) metrics.serveFloatCount++;
                    companyAdapter?.EmitServeExecute(actor, "float_serve", assistOn, ballKmh);
                    break;
                case 13: // LaunchAttackServe
                    if (isPlayer) metrics.serveAttackCount++;
                    companyAdapter?.EmitServeExecute(actor, "attack_serve_toss", assistOn, ballKmh);
                    break;
                case 2:  // Spike
                case 9:  // SpikeLight
                case 10: // SpikeMedium
                case 11: // SpikeStrong
                    string kind = intent == 9 ? "light" : (intent == 11 ? "strong" : "medium");
                    if (isPlayer)
                    {
                        if (intent == 9) metrics.spikeLightCount++;
                        else if (intent == 11) metrics.spikeStrongCount++;
                        else metrics.spikeMediumCount++;

                        if (ballKmh > metrics.maxSpikeSpeedKmh) metrics.maxSpikeSpeedKmh = ballKmh;
                        if (heightM > metrics.maxSpikeHeightM) metrics.maxSpikeHeightM = heightM;
                    }
                    companyAdapter?.EmitSpikeExecute(actor, kind, heightM, ballKmh, slowMo, assistOn);
                    break;
            }
        }

        private static void ResolveCanonicalLevelInfo(
            string sceneName,
            out string levelId,
            out string levelType,
            out bool isTutorial)
        {
            isTutorial = false;

            if (SpikeMetaSession.Mode == MetaMatchMode.Tutorial ||
                SpikeMetaSession.IsActiveStageTutorial ||
                (!string.IsNullOrEmpty(sceneName) && sceneName.StartsWith("TutorialStage", StringComparison.OrdinalIgnoreCase)))
            {
                isTutorial = true;
                levelType = "tutorial";
                if (!string.IsNullOrWhiteSpace(SpikeMetaSession.StageId))
                {
                    levelId = SpikeMetaSession.StageId;
                }
                else if (sceneName.EndsWith("2", StringComparison.Ordinal))
                {
                    levelId = SpikeMetaSession.TutorialPvEStage2Id;
                }
                else if (sceneName.EndsWith("3", StringComparison.Ordinal))
                {
                    levelId = SpikeMetaSession.TutorialPvEStage3Id;
                }
                else
                {
                    levelId = SpikeMetaSession.TutorialPvEStage1Id;
                }
                return;
            }

            if (SpikeMetaSession.Mode == MetaMatchMode.PvP)
            {
                levelType = "pvp_arena";
                int stake = SpikeMetaSession.PvpStake > 0 ? SpikeMetaSession.PvpStake : 3;
                levelId = "pvp_stake_" + stake;
                return;
            }

            if (SpikeMetaSession.Mode == MetaMatchMode.PvE && !string.IsNullOrWhiteSpace(SpikeMetaSession.StageId))
            {
                levelType = "pve_campaign";
                levelId = SpikeMetaSession.StageId;
                return;
            }

            levelType = "exhibition";
            levelId = "exhibition_01";
        }

        private static string ResolveMoveName(in SimulationEntityRecord entity)
        {
            if (!entity.hasCharacterIntent) return "None";
            if (entity.moveX < -MoveThreshold) return "Left";
            if (entity.moveX > MoveThreshold) return "Right";
            return "None";
        }

        private static string MapFinalIntentToName(int finalIntent)
        {
            switch (finalIntent)
            {
                case 0: return "None";
                case 1: return "Jump";
                case 2: return "Spike";
                case 3: return "Feint";
                case 4: return "Block";
                case 5: return "Bump";
                case 6: return "Slide";
                case 7: return "Set";
                case 8: return "Serve";
                case 9: return "SpikeLight";
                case 10: return "SpikeMedium";
                case 11: return "SpikeStrong";
                case 12: return "PrepareAttackServe";
                case 13: return "LaunchAttackServe";
                default: return "None";
            }
        }
    }
}
#endif

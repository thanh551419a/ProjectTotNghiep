#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using System.Globalization;
using Network.Tracking;
using TrackingLogSDK;
using UnityEngine;

namespace Network.Company
{
    /// <summary>
    /// Snapshot of all 42 match & tutorial result metrics populated lazily when TrackingLogSDK
    /// invokes SetLevelResultProvider (every 5s in_progress or on EndLevel — zero 60Hz GC).
    /// </summary>
    public struct MatchResultMetricsSnapshot
    {
        public int playerScore;
        public int botScore;
        public int targetScore;
        public int rallyCount;
        public int playerStaminaPct;
        public int botStaminaPct;
        public int staminaBreakCount;

        public string playerCharId;
        public string playerCharRarity;
        public int playerAtk;
        public int playerDef;
        public int playerSpd;
        public int playerJmp;

        public string opponentId;
        public int opponentAtk;
        public int opponentDef;
        public int opponentSpd;
        public int opponentJmp;

        public int spikeAssistEnabled;
        public int jumpCount;
        public int bumpCount;
        public int setCount;
        public int slideCount;
        public int serveFloatCount;
        public int serveAttackCount;
        public int spikeLightCount;
        public int spikeMediumCount;
        public int spikeStrongCount;
        public int pauseCount;

        public float maxSpikeSpeedKmh;
        public float maxSpikeHeightM;

        public string tutorialPhaseId;
        public int tutorialStepIndex;
        public int tutorialStepTotal;
        public int tutorialRetryCount;

        public int starsEarned;
        public int isFirstThreeStar;
        public int goldEarned;
        public int upgradeExpEarned;
        public int diamondsDelta;
        public int accountLevelAfter;
        public int diamondsBalanceAfter;
    }

    /// <summary>
    /// Sink 2 — Thin official wrapper around com.trackinglog.sdk v1.4.1.
    /// Strictly uses TrackingLog.* official APIs (no duplicate HTTP transport, timer, or queue):
    ///   - session_track ("start" / "end") via AutoStartSession
    ///   - level_track ("start" / 5s "in_progress" / "end") with 10 pipe-delimited events & 42 result fields
    ///   - resource_track via TrackingLog.TrackCustomEvent(...) for Gacha, Gold/Diamond/EXP, Stat Adjust,
    ///     Breakthrough, Stone Fusion (3->1), Character Equip, and PvP Arena Wager.
    /// </summary>
    public sealed class CompanyTrackingAdapter
    {
        public const string ResourceCollectionName = "resource_track";

        private readonly Dictionary<string, object> reusableResultDict = new Dictionary<string, object>(48);
        private Func<MatchResultMetricsSnapshot> metricsSource;

        private bool sdkEnabled = true;
        private bool hasOpenLevelAttempt;
        private string activeLevelId = "";
        private string activeLevelType = "";
        private float pauseStartUnscaledTime = -1f;

        public bool IsSdkEnabled => sdkEnabled && TrackingLog.IsInitialized;
        public bool HasOpenLevelAttempt => hasOpenLevelAttempt;
        public string ActiveLevelId => activeLevelId;

        public void Initialize(TelemetryEnvConfig env, Func<MatchResultMetricsSnapshot> snapshotProvider)
        {
            metricsSource = snapshotProvider;
            sdkEnabled = env == null || env.CompanySdkEnabled;
            if (!sdkEnabled)
            {
                Debug.Log("[CompanyTracking] Disabled via telemetry.env (COMPANY_SDK_ENABLED=false).");
                return;
            }

            if (env != null && !string.IsNullOrWhiteSpace(env.CompanyUserId))
            {
                TrackingIdentity.PreSeedCompanyUserIdIfProvided(env.CompanyUserId);
            }

            TrackingConfig cfg = TrackingConfigLoader.LoadDefault();
            cfg.PayloadFormat = PayloadFormat.Flat;
            cfg.IncludeCollectionField = true;
            cfg.IncludeActionField = true;
            cfg.IncludeUserField = true;
            cfg.SessionAction = "session_track";
            cfg.SessionCollection = "session_track";
            cfg.LevelAction = "level_track";
            cfg.LevelCollection = "level_track";
            cfg.AutoGenerateAnonymousUserId = true;
            cfg.InProgressIntervalSeconds = 5f;
            cfg.InProgressDeltaEventsOnly = true;
            cfg.AutoStartSession = true;
            cfg.AutoPauseOnFocusLost = true;
            cfg.AutoLogPauseEvents = false;
            cfg.PersistAttemptCounts = true;
            cfg.MaxQueueSize = 500;
            cfg.MaxRetryCount = 5;
            cfg.InitialRetryDelaySeconds = 2f;
            cfg.EnableOfflinePersistence = true;

            if (env != null)
            {
                cfg.EnableHttpTransport = env.CompanySdkHttpEnabled;
                cfg.EnableConsoleTransport = env.CompanySdkConsoleEnabled;
                if (!string.IsNullOrWhiteSpace(env.CompanySdkEndpointUrl))
                    cfg.EndpointUrl = env.CompanySdkEndpointUrl.Trim();
                if (!string.IsNullOrWhiteSpace(env.CompanySdkApiKey))
                    cfg.ApiKey = env.CompanySdkApiKey.Trim();
                if (!string.IsNullOrWhiteSpace(env.CompanySdkApiKeyHeader))
                    cfg.ApiKeyHeader = env.CompanySdkApiKeyHeader.Trim();
                if (!string.IsNullOrWhiteSpace(env.CompanySdkBearerToken))
                    cfg.BearerToken = env.CompanySdkBearerToken.Trim();
                if (!string.IsNullOrWhiteSpace(env.CompanySdkGameId))
                    cfg.GameId = env.CompanySdkGameId.Trim();
                if (!string.IsNullOrWhiteSpace(env.CompanySdkBuildId))
                    cfg.BuildId = env.CompanySdkBuildId.Trim();
                if (env.CompanySdkCollection != null)
                    cfg.Collection = env.CompanySdkCollection.Trim();
            }
            else
            {
                cfg.EnableHttpTransport = false;
                cfg.EnableConsoleTransport = true;
            }

            if (string.IsNullOrWhiteSpace(cfg.GameVersion))
            {
                cfg.GameVersion = Application.version ?? "1.0.0";
            }

            TrackingLog.Initialize(cfg);
            Debug.Log($"[CompanyTracking] TrackingLogSDK 1.4.1 Initialized | user_id={TrackingIdentity.CurrentUserId} | session_id={TrackingLog.SessionId} | http={cfg.EnableHttpTransport} | console={cfg.EnableConsoleTransport}");
        }

        // =====================================================================
        // LEVEL LIFECYCLE (Start / Retry / Pause / Resume / Win / Lose / Quit)
        // =====================================================================

        public void BeginLevelAttempt(string levelId, string levelType, bool isRetry)
        {
            if (!IsSdkEnabled || string.IsNullOrWhiteSpace(levelId)) return;

            // If an attempt is currently open, close it cleanly once before starting the new one
            // so SDK BeginLevelInternal never emits a second unintended auto-quit without finalResult.
            if (hasOpenLevelAttempt && TrackingLog.Engine?.Level != null && TrackingLog.Engine.Level.IsActive)
            {
                TrackingLog.QuitLevel(BuildResultDictionary());
            }

            activeLevelId = levelId.Trim();
            activeLevelType = string.IsNullOrWhiteSpace(levelType) ? "normal" : levelType.Trim();
            pauseStartUnscaledTime = -1f;
            hasOpenLevelAttempt = true;

            if (isRetry)
            {
                TrackingLog.RetryLevel(activeLevelId, activeLevelType);
            }
            else
            {
                TrackingLog.StartLevel(activeLevelId, activeLevelType);
            }

            // CRITICAL SDK 1.4.1 CONTRACT: LevelTracker.Start() resets _resultProvider = null!
            // Always re-register SetLevelResultProvider immediately after StartLevel / RetryLevel.
            TrackingLog.SetLevelResultProvider(BuildResultDictionary);
        }

        public void NotifyPauseStateChanged(bool isPaused, string reason = "menu")
        {
            if (!IsSdkEnabled || !hasOpenLevelAttempt) return;

            if (isPaused)
            {
                if (pauseStartUnscaledTime < 0f)
                {
                    pauseStartUnscaledTime = Time.unscaledTime;
                    string safeReason = string.IsNullOrWhiteSpace(reason) ? "menu" : reason;
                    TrackingLog.TrackLevelEvent("pause", safeReason);
                    TrackingLog.PauseLevel(safeReason);
                }
            }
            else
            {
                if (pauseStartUnscaledTime >= 0f)
                {
                    float pausedSec = Mathf.Max(0f, Time.unscaledTime - pauseStartUnscaledTime);
                    pauseStartUnscaledTime = -1f;
                    TrackingLog.ResumeLevel();
                    TrackingLog.TrackLevelEvent("resume", pausedSec.ToString("F3", CultureInfo.InvariantCulture));
                }
            }
        }

        public void EndAttemptWin()
        {
            if (!IsSdkEnabled || !hasOpenLevelAttempt) return;
            hasOpenLevelAttempt = false;
            pauseStartUnscaledTime = -1f;
            TrackingLog.EndLevelWin(BuildResultDictionary());
        }

        public void EndAttemptLose(string loseReason = "score_deficit")
        {
            if (!IsSdkEnabled || !hasOpenLevelAttempt) return;
            hasOpenLevelAttempt = false;
            pauseStartUnscaledTime = -1f;
            TrackingLog.EndLevelLose(
                string.IsNullOrWhiteSpace(loseReason) ? "score_deficit" : loseReason,
                BuildResultDictionary());
        }

        public void EndAttemptQuit()
        {
            if (!IsSdkEnabled || !hasOpenLevelAttempt) return;
            hasOpenLevelAttempt = false;
            pauseStartUnscaledTime = -1f;
            if (TrackingLog.Engine?.Level != null && TrackingLog.Engine.Level.IsActive)
            {
                TrackingLog.QuitLevel(BuildResultDictionary());
            }
        }

        // =====================================================================
        // 10 PIPE-DELIMITED GAMEPLAY SUB-EVENTS (events[])
        // =====================================================================

        public void EmitMatchSetup(
            string playerCharId,
            string rarity,
            int playerOvr,
            string opponentId,
            int opponentOvr,
            int stakeDiamonds,
            bool assistEnabled)
        {
            if (!IsSdkEnabled || !hasOpenLevelAttempt) return;
            string val = string.Format(
                CultureInfo.InvariantCulture,
                "{0}|{1}|{2}|{3}|{4}|{5}|{6}",
                SanitizePipeToken(playerCharId, "char_default"),
                SanitizePipeToken(rarity, "C"),
                playerOvr,
                SanitizePipeToken(opponentId, "bot"),
                opponentOvr,
                stakeDiamonds,
                assistEnabled ? 1 : 0);
            TrackingLog.TrackLevelEvent("match_setup", val);
        }

        public void EmitServeExecute(string actor, string serveKind, bool assistEnabled, float speedKmh)
        {
            if (!IsSdkEnabled || !hasOpenLevelAttempt) return;
            string val = string.Format(
                CultureInfo.InvariantCulture,
                "{0}|{1}|{2}|{3:F1}",
                actor,
                serveKind,
                assistEnabled ? 1 : 0,
                speedKmh);
            TrackingLog.TrackLevelEvent("serve_execute", val);
        }

        public void EmitSpikeExecute(string actor, string spikeKind, float heightM, float speedKmh, bool triggeredSlowMo, bool assistEnabled)
        {
            if (!IsSdkEnabled || !hasOpenLevelAttempt) return;
            string val = string.Format(
                CultureInfo.InvariantCulture,
                "{0}|{1}|{2:F2}|{3:F1}|{4}|{5}",
                actor,
                spikeKind,
                heightM,
                speedKmh,
                triggeredSlowMo ? 1 : 0,
                assistEnabled ? 1 : 0);
            TrackingLog.TrackLevelEvent("spike_execute", val);
        }

        public void EmitDefenseAction(string actor, string defKind, int staminaAfterPct, bool staminaBroken, bool assistEnabled)
        {
            if (!IsSdkEnabled || !hasOpenLevelAttempt) return;
            string val = string.Format(
                CultureInfo.InvariantCulture,
                "{0}|{1}|{2}|{3}|{4}",
                actor,
                defKind,
                staminaAfterPct,
                staminaBroken ? 1 : 0,
                assistEnabled ? 1 : 0);
            TrackingLog.TrackLevelEvent("defense_action", val);
        }

        public void EmitRallyPoint(int rallyIndex, string scorer, string reason, int playerScore, int botScore, uint touches, float rallyDurationSec)
        {
            if (!IsSdkEnabled || !hasOpenLevelAttempt) return;
            string val = string.Format(
                CultureInfo.InvariantCulture,
                "{0}|{1}|{2}|{3}|{4}|{5}|{6:F2}",
                rallyIndex,
                scorer,
                reason,
                playerScore,
                botScore,
                touches,
                rallyDurationSec);
            TrackingLog.TrackLevelEvent("rally_point", val);
        }

        public void EmitSpikeModeSwitch(string newSpikeMode)
        {
            if (!IsSdkEnabled || !hasOpenLevelAttempt) return;
            TrackingLog.TrackLevelEvent("spike_mode_switch", SanitizePipeToken(newSpikeMode, "SpikeMedium"));
        }

        public void EmitTutorialStep(string phaseId, int stepIdx, int stepTotal, string status, int retryCount)
        {
            if (!IsSdkEnabled || !hasOpenLevelAttempt) return;
            string val = string.Format(
                CultureInfo.InvariantCulture,
                "{0}|{1}|{2}|{3}|{4}",
                SanitizePipeToken(phaseId, "T1_A"),
                stepIdx,
                stepTotal,
                SanitizePipeToken(status, "pass"),
                retryCount);
            TrackingLog.TrackLevelEvent("tutorial_step", val);
        }

        public void EmitTutorialSkip(string stageId, string phaseId, int stepIdx)
        {
            if (!IsSdkEnabled || !hasOpenLevelAttempt) return;
            string val = string.Format(
                CultureInfo.InvariantCulture,
                "{0}|{1}|{2}",
                SanitizePipeToken(stageId, "stage_tut_01"),
                SanitizePipeToken(phaseId, "T1_A"),
                stepIdx);
            TrackingLog.TrackLevelEvent("tutorial_skip", val);
        }

        // =====================================================================
        // RESOURCE & PROGRESSION LOGS -> SERVER SDK (TrackCustomEvent)
        // =====================================================================

        public void TrackGachaPull(
            int pullCount,
            int diamondsSpent,
            int newCharsCount,
            int dupStonesCount,
            string highestRarity,
            int overflowGold,
            int overflowExp,
            int diamondsAfter)
        {
            if (!IsSdkEnabled) return;
            var fields = new Dictionary<string, object>(10)
            {
                { "event_type", "gacha_pull" },
                { "pull_count", pullCount },
                { "diamonds_spent", diamondsSpent },
                { "new_chars_count", newCharsCount },
                { "dup_stones_count", dupStonesCount },
                { "highest_rarity", highestRarity ?? "D-" },
                { "overflow_gold", overflowGold },
                { "overflow_exp", overflowExp },
                { "diamonds_balance_after", diamondsAfter }
            };
            TrackingLog.TrackCustomEvent(ResourceCollectionName, fields, "gacha_pull");
        }

        public void TrackCurrencyChange(
            string source,
            int goldDelta,
            int expDelta,
            int diamondsDelta,
            int goldAfter,
            int expAfter,
            int diamondsAfter)
        {
            if (!IsSdkEnabled) return;
            if (goldDelta == 0 && expDelta == 0 && diamondsDelta == 0) return;

            var fields = new Dictionary<string, object>(9)
            {
                { "event_type", "currency_change" },
                { "source", source ?? "unknown" },
                { "gold_delta", goldDelta },
                { "upgrade_exp_delta", expDelta },
                { "diamonds_delta", diamondsDelta },
                { "gold_balance_after", goldAfter },
                { "upgrade_exp_balance_after", expAfter },
                { "diamonds_balance_after", diamondsAfter }
            };
            TrackingLog.TrackCustomEvent(ResourceCollectionName, fields, "currency_change");
        }

        public void TrackCharacterStatAdjust(
            string characterId,
            int atkSteps,
            int defSteps,
            int spdSteps,
            int jmpSteps,
            int goldCost,
            int expCost,
            int projectedLevel,
            int goldAfter,
            int expAfter)
        {
            if (!IsSdkEnabled) return;
            var fields = new Dictionary<string, object>(12)
            {
                { "event_type", "character_stat_adjust" },
                { "character_id", characterId ?? "" },
                { "atk_steps", atkSteps },
                { "def_steps", defSteps },
                { "spd_steps", spdSteps },
                { "jmp_steps", jmpSteps },
                { "gold_cost", goldCost },
                { "upgrade_exp_cost", expCost },
                { "level_after", projectedLevel },
                { "gold_balance_after", goldAfter },
                { "upgrade_exp_balance_after", expAfter }
            };
            TrackingLog.TrackCustomEvent(ResourceCollectionName, fields, "character_stat_adjust");
        }

        public void TrackCharacterBreakthrough(
            string characterId,
            string materialKey,
            int previousTier,
            int newTier,
            int remainingStones,
            int pointsAdded)
        {
            if (!IsSdkEnabled) return;
            var fields = new Dictionary<string, object>(8)
            {
                { "event_type", "character_breakthrough" },
                { "character_id", characterId ?? "" },
                { "material_key", materialKey ?? "" },
                { "previous_tier", previousTier },
                { "new_tier", newTier },
                { "stones_remaining", remainingStones },
                { "points_added", pointsAdded }
            };
            TrackingLog.TrackCustomEvent(ResourceCollectionName, fields, "character_breakthrough");
        }

        public void TrackMaterialFusion(
            string sourceMaterialKey,
            string targetMaterialKey,
            string sourceRarity,
            string targetRarity,
            int stonesSpent,
            int stonesCreated,
            int remainingSourceStones,
            int newTargetStones)
        {
            if (!IsSdkEnabled) return;
            var fields = new Dictionary<string, object>(10)
            {
                { "event_type", "material_fusion" },
                { "source_material_key", sourceMaterialKey ?? "" },
                { "target_material_key", targetMaterialKey ?? "" },
                { "source_rarity", sourceRarity ?? "" },
                { "target_rarity", targetRarity ?? "" },
                { "stones_spent", stonesSpent },
                { "stones_created", stonesCreated },
                { "source_stones_after", remainingSourceStones },
                { "target_stones_after", newTargetStones }
            };
            TrackingLog.TrackCustomEvent(ResourceCollectionName, fields, "material_fusion");
        }

        public void TrackCharacterEquip(string characterId)
        {
            if (!IsSdkEnabled) return;
            var fields = new Dictionary<string, object>(4)
            {
                { "event_type", "character_equip" },
                { "character_id", characterId ?? "" }
            };
            TrackingLog.TrackCustomEvent(ResourceCollectionName, fields, "character_equip");
        }

        public void TrackArenaWagerEnter(int stakeDiamonds, int diamondsBalanceAfter)
        {
            if (!IsSdkEnabled) return;
            var fields = new Dictionary<string, object>(5)
            {
                { "event_type", "arena_wager_enter" },
                { "stake_diamonds", stakeDiamonds },
                { "diamonds_balance_after", diamondsBalanceAfter }
            };
            TrackingLog.TrackCustomEvent(ResourceCollectionName, fields, "arena_wager_enter");
        }

        // =====================================================================
        // 42-FIELD LAZY RESULT DICTIONARY BUILDER (Called once per 5s or End)
        // =====================================================================

        private IDictionary<string, object> BuildResultDictionary()
        {
            MatchResultMetricsSnapshot m = metricsSource != null ? metricsSource() : default;

            reusableResultDict["player_score"] = m.playerScore;
            reusableResultDict["bot_score"] = m.botScore;
            reusableResultDict["target_score"] = m.targetScore;
            reusableResultDict["rally_count"] = m.rallyCount;
            reusableResultDict["player_stamina_pct"] = m.playerStaminaPct;
            reusableResultDict["bot_stamina_pct"] = m.botStaminaPct;
            reusableResultDict["stamina_break_count"] = m.staminaBreakCount;

            reusableResultDict["player_char_id"] = m.playerCharId ?? "";
            reusableResultDict["player_char_rarity"] = m.playerCharRarity ?? "";
            reusableResultDict["player_atk"] = m.playerAtk;
            reusableResultDict["player_def"] = m.playerDef;
            reusableResultDict["player_spd"] = m.playerSpd;
            reusableResultDict["player_jmp"] = m.playerJmp;

            reusableResultDict["opponent_id"] = m.opponentId ?? "";
            reusableResultDict["opponent_atk"] = m.opponentAtk;
            reusableResultDict["opponent_def"] = m.opponentDef;
            reusableResultDict["opponent_spd"] = m.opponentSpd;
            reusableResultDict["opponent_jmp"] = m.opponentJmp;

            reusableResultDict["spike_assist_enabled"] = m.spikeAssistEnabled;
            reusableResultDict["jump_count"] = m.jumpCount;
            reusableResultDict["bump_count"] = m.bumpCount;
            reusableResultDict["set_count"] = m.setCount;
            reusableResultDict["slide_count"] = m.slideCount;
            reusableResultDict["serve_float_count"] = m.serveFloatCount;
            reusableResultDict["serve_attack_count"] = m.serveAttackCount;
            reusableResultDict["spike_light_count"] = m.spikeLightCount;
            reusableResultDict["spike_medium_count"] = m.spikeMediumCount;
            reusableResultDict["spike_strong_count"] = m.spikeStrongCount;
            reusableResultDict["pause_count"] = m.pauseCount;

            reusableResultDict["max_spike_speed_kmh"] = Math.Round(m.maxSpikeSpeedKmh, 1);
            reusableResultDict["max_spike_height_m"] = Math.Round(m.maxSpikeHeightM, 2);

            reusableResultDict["tutorial_phase_id"] = m.tutorialPhaseId ?? "";
            reusableResultDict["tutorial_step_index"] = m.tutorialStepIndex;
            reusableResultDict["tutorial_step_total"] = m.tutorialStepTotal;
            reusableResultDict["tutorial_retry_count"] = m.tutorialRetryCount;

            reusableResultDict["stars_earned"] = m.starsEarned;
            reusableResultDict["is_first_three_star"] = m.isFirstThreeStar;
            reusableResultDict["gold_earned"] = m.goldEarned;
            reusableResultDict["upgrade_exp_earned"] = m.upgradeExpEarned;
            reusableResultDict["diamonds_delta"] = m.diamondsDelta;
            reusableResultDict["account_level_after"] = m.accountLevelAfter;
            reusableResultDict["diamonds_balance_after"] = m.diamondsBalanceAfter;

            return reusableResultDict;
        }

        private static string SanitizePipeToken(string raw, string fallback)
        {
            if (string.IsNullOrWhiteSpace(raw)) return fallback;
            return raw.Replace('|', '_').Trim();
        }
    }
}
#endif

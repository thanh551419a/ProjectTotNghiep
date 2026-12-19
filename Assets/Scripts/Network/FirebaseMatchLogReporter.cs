#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Assets.Table;
using Firebase.Extensions;
using Firebase.Firestore;
using Native;
using Network.PveLog;
using Spike.Meta;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Network
{
    /// <summary>
    /// Match Event-Stack & Continuous 1000-Action Batch Firestore Logger (matches/{match_id}):
    /// - Root collection: "matches" (1 document per match; safety part split only above 4,000 event frames).
    /// - user_id: issued uniquely by Firebase Auth Server on First Play and persisted locally.
    /// - match_id: generated on Client when match begins as "{user_id}_{yyyyddMM}_{HHmmssfff}".
    /// - Event-only Frame Stack: pushes a Frame onto the match stack ONLY when at least one side performs
    ///   an action or movement (Player.Action != "None" || Player.Move != "None" || Bot.Action != "None" || Bot.Move != "None").
    ///   Pure idle frames are skipped completely to avoid redundant data.
    /// - Continuous 1,000-Operation Batching: every 1,000 stacked event frames during an active match are
    ///   immediately spooled & flushed to Firestore (via idempotent FieldValue.ArrayUnion + SetOptions.MergeAll)
    ///   so long matches never risk losing the entire packet.
    /// - Guaranteed Final Flush + End Packet: when the match finishes naturally, OR when the player triggers
    ///   Restart (even at 0:0 score), Next Stage, Exit to Main Menu, or App Quit, all remaining stacked frames
    ///   are flushed immediately together with the "End" score & termination reason in the same final write.
    /// </summary>
    [DefaultExecutionOrder(260)]
    public sealed class FirebaseMatchLogReporter : MonoBehaviour
    {
        public const int BatchFlushEventThreshold = 1000;
        public const int MaxEventFramesPerDocument = 4000;

        private const float MoveThreshold = 0.1f;
        private const string MatchesCollectionName = "matches";
        private const string SpoolFolderName = "pending_match_logs";
        private const float SpoolRetryIntervalSeconds = 8.0f;

        public static FirebaseMatchLogReporter Instance { get; private set; }

        [Header("Continuous 1000-Event Batch Match Logging (Dual-Sink: Firebase + MongoDB HTTPS)")]
        [SerializeField] private bool enableFirebaseMatchLogging = true;
        [SerializeField] private bool enableMongoPveServerLogging = true;
        [SerializeField] private bool logUploadsToConsole = true;

        [Serializable]
        private sealed class SpoolStatsDto
        {
            public int atk;
            public int def;
            public int speed;
            public int jump;
        }

        [Serializable]
        private sealed class SpoolFrameDto
        {
            public long Frame;
            public string PlayerAction;
            public string PlayerMove;
            public string BotAction;
            public string BotMove;
        }

        [Serializable]
        private sealed class SpoolMatchBatchDto
        {
            public string userId = "";
            public string matchYdm = "";
            public string matchTime = "";
            public int partIndex = 1;
            public int batchSequence = 1;
            public bool isFinalEndBatch = true;
            public bool hasMoreParts = false;
            public string endReason = "completed";
            public int cumulativePartEventFrames = 0;
            public int totalMatchEventFrames = 0;
            public string mode = "";
            public string sceneName = "";
            public string stageId = "";
            public string startedAtUtcIso = "";
            public string endedAtUtcIso = "";
            public SpoolStatsDto playerStart = new SpoolStatsDto();
            public SpoolStatsDto botStart = new SpoolStatsDto();
            public List<SpoolFrameDto> actions = new List<SpoolFrameDto>();
            public int playerScore;
            public int botScore;
        }

        private readonly List<SpoolFrameDto> currentBatchStack = new List<SpoolFrameDto>(BatchFlushEventThreshold + 32);
        private readonly List<PveLogServerSink.FrameEntry> pveFrameScratch = new List<PveLogServerSink.FrameEntry>(BatchFlushEventThreshold + 32);
        private readonly HashSet<string> inFlightSpoolFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> inFlightDocumentKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private FirebaseTelemetryService telemetry;
        private PveLogServerSink pveLogSink;
        private SimulationDataTable boundDataTable;

        private bool hasActiveMatchSession;
        private bool matchCompletedAndSealed;
        private DateTime currentMatchStartLocalTime;
        private string currentMatchStartedUtcIso = "";
        private string currentMatchModeName = "Exhibition";
        private string currentMatchSceneName = "";
        private string currentMatchStageId = "";

        private int currentPartIndex = 1;
        private int currentBatchSequence = 1;
        private int flushedFramesInCurrentPart;
        private int totalEventFramesInCurrentMatch;

        private SpoolStatsDto currentPlayerStartStats = new SpoolStatsDto();
        private SpoolStatsDto currentBotStartStats = new SpoolStatsDto();

        private ulong lastObservedRawTick = ulong.MaxValue;
        private ulong lastObservedPhysicsTick = ulong.MaxValue;
        private bool prevMatchFinished;
        private int prevTotalScore;
        private int lastKnownPlayerScore;
        private int lastKnownBotScore;
        private float nextSpoolRetryUnscaledTime;

        // Runtime Diagnostics for Automated Verification
        public int CurrentStackedEventCount => currentBatchStack.Count;
        public int TotalEventFramesInCurrentMatch => totalEventFramesInCurrentMatch;
        public int CurrentBatchSequence => currentBatchSequence;
        public bool HasActiveMatchSession => hasActiveMatchSession && !matchCompletedAndSealed;
        public int TotalBatchesSpooledCount { get; private set; }
        public int TotalMongoPacketsSpooledCount => pveLogSink != null ? pveLogSink.TotalPacketsSpooled : 0;
        public int TotalMongoPacketsUploadedCount => pveLogSink != null ? pveLogSink.TotalPacketsUploaded : 0;
        public PveLogServerSink MongoPveLogSink => pveLogSink;
        public string LastSealedEndReason { get; private set; } = "";

        private string SpoolDirectoryPath => Path.Combine(Application.persistentDataPath, SpoolFolderName);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticInstance()
        {
            Instance = null;
        }

        /// <summary>
        /// Explicitly seals and flushes any remaining stacked actions together with the End packet
        /// immediately when the player triggers Restart (including at 0:0), Next Stage, or Exit to Menu.
        /// </summary>
        public static void NotifyActiveMatchTerminated(string endReason)
        {
            string safeReason = string.IsNullOrWhiteSpace(endReason) ? "terminated" : endReason;
            Network.Tracking.GameTrackingManager.NotifyMatchTerminated(safeReason);
            if (Instance != null)
            {
                Instance.SealActiveMatchToSpoolAndFlushImmediate(safeReason);
            }
        }

        /// <summary>
        /// Explicitly seals and flushes the final Action batch + End packet as soon as a PvE/PvP (11-pt)
        /// or Exhibition (15-pt) match settles, sending immediately to both Firebase and MongoDB pve-log-server.
        /// </summary>
        public static void NotifyActiveMatchCompleted(int finalPlayerScore, int finalBotScore)
        {
            Network.Tracking.GameTrackingManager.NotifyMatchCompleted(finalPlayerScore, finalBotScore);
            if (Instance != null)
            {
                Instance.SealActiveMatchToSpoolAndFlushImmediate("completed", finalPlayerScore, finalBotScore);
            }
        }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            telemetry = GetComponent<FirebaseTelemetryService>();
            pveLogSink = new PveLogServerSink(this);
            SceneManager.sceneUnloaded += HandleSceneUnloaded;
        }

        private void OnEnable()
        {
            if (Instance == null) Instance = this;
            if (pveLogSink == null) pveLogSink = new PveLogServerSink(this);
            AttachTelemetry();
            if (enableMongoPveServerLogging)
            {
                pveLogSink.InitializeAsync();
            }
            TryDrainSpoolDirectory();
        }

        private void OnDisable()
        {
            SealActiveMatchToSpoolAndFlushImmediate("disable");
            UnbindDataTable();
            DetachTelemetry();
        }

        private void OnDestroy()
        {
            SceneManager.sceneUnloaded -= HandleSceneUnloaded;
            SealActiveMatchToSpoolAndFlushImmediate("destroy");
            UnbindDataTable();
            DetachTelemetry();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                TryDrainSpoolDirectory();
            }
        }

        private void OnApplicationQuit()
        {
            SealActiveMatchToSpoolAndFlushImmediate("app_quit");
        }

        private void Update()
        {
            if (!enableFirebaseMatchLogging && !enableMongoPveServerLogging) return;

            if (telemetry == null && FirebaseTelemetryService.Instance != null)
            {
                AttachTelemetry();
            }

            SimulationDataTable candidate = SimulationDataTable.Instance;
            if (candidate != boundDataTable)
            {
                if (boundDataTable != null)
                {
                    SealActiveMatchToSpoolAndFlushImmediate("table_changed");
                    UnbindDataTable();
                }

                if (candidate != null)
                {
                    BindDataTable(candidate);
                }
            }

            if (Time.unscaledTime >= nextSpoolRetryUnscaledTime)
            {
                nextSpoolRetryUnscaledTime = Time.unscaledTime + SpoolRetryIntervalSeconds;
                TryDrainSpoolDirectory();
            }
        }

        private void AttachTelemetry()
        {
            if (telemetry == null)
            {
                telemetry = FirebaseTelemetryService.Instance != null
                    ? FirebaseTelemetryService.Instance
                    : GetComponent<FirebaseTelemetryService>();
            }

            if (telemetry != null)
            {
                telemetry.OnUserIdReady -= HandleUserIdReady;
                telemetry.OnUserIdReady += HandleUserIdReady;
            }
        }

        private void DetachTelemetry()
        {
            if (telemetry != null)
            {
                telemetry.OnUserIdReady -= HandleUserIdReady;
            }
        }

        private void HandleSceneUnloaded(Scene unloadedScene)
        {
            if (hasActiveMatchSession &&
                string.Equals(unloadedScene.name, currentMatchSceneName, StringComparison.Ordinal))
            {
                SealActiveMatchToSpoolAndFlushImmediate("exit_scene");
            }
        }

        private void HandleUserIdReady(string serverUserId)
        {
            _ = serverUserId;
            TryDrainSpoolDirectory();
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

        private void BeginNewMatchSession(string sealPreviousReason = "restart")
        {
            SealActiveMatchToSpoolAndFlushImmediate(sealPreviousReason);

            currentMatchStartLocalTime = DateTime.Now;
            currentMatchStartedUtcIso = DateTime.UtcNow.ToString("o");
            currentMatchSceneName = SceneManager.GetActiveScene().name ?? "";
            currentMatchModeName = SpikeMetaSession.IsMetaMatchActive
                ? SpikeMetaSession.Mode.ToString()
                : "Exhibition";
            currentMatchStageId = SpikeMetaSession.StageId ?? "";

            currentPartIndex = 1;
            currentBatchSequence = 1;
            flushedFramesInCurrentPart = 0;
            totalEventFramesInCurrentMatch = 0;

            hasActiveMatchSession = true;
            matchCompletedAndSealed = false;
            lastKnownPlayerScore = 0;
            lastKnownBotScore = 0;
            currentBatchStack.Clear();

            CaptureMatchStartStats();

            if (telemetry != null && telemetry.IsFirebaseReady && !string.IsNullOrWhiteSpace(telemetry.UserId))
            {
                string previewMatchId = BuildClientMatchId(
                    telemetry.UserId,
                    currentMatchStartLocalTime.ToString("yyyyddMM"),
                    currentMatchStartLocalTime.ToString("HHmmssfff"),
                    1);
                telemetry.LogMatchStartAnalytics(previewMatchId, currentMatchModeName, currentMatchSceneName);
            }
        }

        private void CaptureMatchStartStats()
        {
            SpikeNativeBridge.TryGetCharacterStats(
                SimulationDataTable.ENTITY_PLAYER,
                out float pAtk, out float pDef, out float pSpd, out float pJmp);

            SpikeNativeBridge.TryGetCharacterStats(
                SimulationDataTable.ENTITY_OPPONENT_1,
                out float bAtk, out float bDef, out float bSpd, out float bJmp);

            currentPlayerStartStats = new SpoolStatsDto
            {
                atk = Mathf.RoundToInt(pAtk),
                def = Mathf.RoundToInt(pDef),
                speed = Mathf.RoundToInt(pSpd),
                jump = Mathf.RoundToInt(pJmp)
            };

            currentBotStartStats = new SpoolStatsDto
            {
                atk = Mathf.RoundToInt(bAtk),
                def = Mathf.RoundToInt(bDef),
                speed = Mathf.RoundToInt(bSpd),
                jump = Mathf.RoundToInt(bJmp)
            };
        }

        private void HandleSnapshotCommitted(ulong tick)
        {
            if ((!enableFirebaseMatchLogging && !enableMongoPveServerLogging) || boundDataTable == null || !boundDataTable.IsInitialized)
                return;

            ulong physicsTick = boundDataTable.CurrentPhysicsTick;

            // Detect native Sim_Reset() tick rollback BEFORE updating lastObserved* (catches 0:0 restarts!)
            bool tickRollbackDetected =
                hasActiveMatchSession &&
                ((lastObservedRawTick != ulong.MaxValue && tick < lastObservedRawTick) ||
                 (lastObservedPhysicsTick != ulong.MaxValue && physicsTick < lastObservedPhysicsTick) ||
                 (lastObservedRawTick == 1UL && tick == 1UL && boundDataTable.CommitCount == 1));
            lastObservedRawTick = tick;

            if (tickRollbackDetected)
            {
                lastObservedPhysicsTick = ulong.MaxValue;
            }

            // Deduplicate frozen ticks during slow-motion & victoryFreeze using authoritative lower-layer PhysicsTick
            if (physicsTick == 0 || physicsTick == lastObservedPhysicsTick)
                return;

            lastObservedPhysicsTick = physicsTick;

            SimulationMatchRecord match = boundDataTable.MatchRecord;
            int totalScore = match.leftScore + match.rightScore;

            if (!hasActiveMatchSession ||
                tickRollbackDetected ||
                (prevMatchFinished && !match.finished) ||
                (prevTotalScore > 0 && totalScore == 0 && !match.finished))
            {
                BeginNewMatchSession("restart");
                lastObservedRawTick = tick;
                lastObservedPhysicsTick = physicsTick;
            }

            prevMatchFinished = match.finished;
            prevTotalScore = totalScore;
            lastKnownPlayerScore = match.leftScore;
            lastKnownBotScore = match.rightScore;

            if (matchCompletedAndSealed) return;

            SimulationEntityRecord player = boundDataTable.GetEntity(SimulationDataTable.ENTITY_PLAYER);
            SimulationEntityRecord bot = boundDataTable.GetEntity(SimulationDataTable.ENTITY_OPPONENT_1);

            string playerAction = ResolveActionName(in player);
            string playerMove = ResolveMoveName(in player);
            string botAction = ResolveActionName(in bot);
            string botMove = ResolveMoveName(in bot);

            // STRICT EVENT-ONLY STACK FILTER:
            // Only stack frames where at least one side performed a movement or action.
            bool hasEventInFrame =
                playerAction != "None" ||
                playerMove != "None" ||
                botAction != "None" ||
                botMove != "None";

            if (hasEventInFrame)
            {
                currentBatchStack.Add(new SpoolFrameDto
                {
                    Frame = (long)physicsTick,
                    PlayerAction = playerAction,
                    PlayerMove = playerMove,
                    BotAction = botAction,
                    BotMove = botMove
                });
                totalEventFramesInCurrentMatch++;

                // Continuous batching: flush every 1,000 stacked operations during an active match
                if (currentBatchStack.Count >= BatchFlushEventThreshold && !match.finished)
                {
                    bool rollToNextPartDoc = (flushedFramesInCurrentPart + currentBatchStack.Count) >= MaxEventFramesPerDocument;
                    WriteBatchToSpoolFile(
                        isFinalEndBatch: false,
                        hasMoreParts: rollToNextPartDoc,
                        endReason: "",
                        playerScore: match.leftScore,
                        botScore: match.rightScore);

                    flushedFramesInCurrentPart += currentBatchStack.Count;
                    currentBatchStack.Clear();
                    currentBatchSequence++;

                    if (rollToNextPartDoc)
                    {
                        currentPartIndex++;
                        currentBatchSequence = 1;
                        flushedFramesInCurrentPart = 0;
                    }

                    TryDrainSpoolDirectory();
                }
            }

            if (match.finished)
            {
                SealActiveMatchToSpoolAndFlushImmediate("completed", match.leftScore, match.rightScore);
            }
        }

        private void SealActiveMatchToSpoolAndFlushImmediate(string reason)
        {
            SealActiveMatchToSpoolAndFlushImmediate(reason, lastKnownPlayerScore, lastKnownBotScore);
        }

        private void SealActiveMatchToSpoolAndFlushImmediate(string reason, int finalPlayerScore, int finalBotScore)
        {
            if (!hasActiveMatchSession || matchCompletedAndSealed) return;

            hasActiveMatchSession = false;
            matchCompletedAndSealed = true;
            lastObservedRawTick = ulong.MaxValue;
            lastObservedPhysicsTick = ulong.MaxValue;
            LastSealedEndReason = reason ?? "completed";

            // Discard completely idle sessions where 0 actions/movements ever occurred
            if (totalEventFramesInCurrentMatch == 0 && currentBatchStack.Count == 0)
            {
                return;
            }

            // Flush remaining stacked operations together with the End packet in the same write!
            WriteBatchToSpoolFile(
                isFinalEndBatch: true,
                hasMoreParts: false,
                endReason: LastSealedEndReason,
                playerScore: finalPlayerScore,
                botScore: finalBotScore);

            flushedFramesInCurrentPart += currentBatchStack.Count;
            currentBatchStack.Clear();
            TryDrainSpoolDirectory();
        }

        private void WriteBatchToSpoolFile(
            bool isFinalEndBatch,
            bool hasMoreParts,
            string endReason,
            int playerScore,
            int botScore)
        {
            // Skip empty non-final batches
            if (!isFinalEndBatch && currentBatchStack.Count == 0) return;
            // Skip empty final batch only if nothing was ever recorded in this match
            if (isFinalEndBatch && currentBatchStack.Count == 0 && totalEventFramesInCurrentMatch == 0) return;

            string knownUid = (telemetry != null && !string.IsNullOrWhiteSpace(telemetry.UserId))
                ? telemetry.UserId
                : (telemetry != null ? (telemetry.CachedLocalUserId ?? "") : "");

            string ydm = currentMatchStartLocalTime.ToString("yyyyddMM");
            string time = currentMatchStartLocalTime.ToString("HHmmssfff");

            // Sink 1: Existing Firebase Firestore spool (matches/{match_id})
            if (enableFirebaseMatchLogging)
            {
                try
                {
                    int cumulativeInPart = flushedFramesInCurrentPart + currentBatchStack.Count;

                    var dto = new SpoolMatchBatchDto
                    {
                        userId = knownUid,
                        matchYdm = ydm,
                        matchTime = time,
                        partIndex = currentPartIndex,
                        batchSequence = currentBatchSequence,
                        isFinalEndBatch = isFinalEndBatch,
                        hasMoreParts = hasMoreParts,
                        endReason = string.IsNullOrWhiteSpace(endReason) ? (isFinalEndBatch ? "completed" : "") : endReason,
                        cumulativePartEventFrames = cumulativeInPart,
                        totalMatchEventFrames = totalEventFramesInCurrentMatch,
                        mode = currentMatchModeName,
                        sceneName = currentMatchSceneName,
                        stageId = currentMatchStageId,
                        startedAtUtcIso = currentMatchStartedUtcIso,
                        endedAtUtcIso = isFinalEndBatch ? DateTime.UtcNow.ToString("o") : "",
                        playerStart = currentPlayerStartStats,
                        botStart = currentBotStartStats,
                        actions = new List<SpoolFrameDto>(currentBatchStack),
                        playerScore = playerScore,
                        botScore = botScore
                    };

                    string dir = SpoolDirectoryPath;
                    if (!Directory.Exists(dir))
                    {
                        Directory.CreateDirectory(dir);
                    }

                    string fileName = $"match_{ydm}_{time}_p{currentPartIndex:D2}_b{currentBatchSequence:D4}.json";
                    string fullPath = Path.Combine(dir, fileName);
                    File.WriteAllText(fullPath, JsonUtility.ToJson(dto, false), Encoding.UTF8);
                    TotalBatchesSpooledCount++;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[FirebaseMatchLog] Failed spooling match batch to local disk: " + ex.Message);
                }
            }

            // Sink 2: MongoDB HTTPS pve-log-server spool (Start -> Action[<=1000] -> End)
            if (enableMongoPveServerLogging && pveLogSink != null)
            {
                pveFrameScratch.Clear();
                for (int i = 0; i < currentBatchStack.Count; i++)
                {
                    SpoolFrameDto f = currentBatchStack[i];
                    pveFrameScratch.Add(new PveLogServerSink.FrameEntry
                    {
                        Frame = f.Frame,
                        PlayerMove = f.PlayerMove,
                        PlayerAction = f.PlayerAction,
                        BotMove = f.BotMove,
                        BotAction = f.BotAction
                    });
                }

                var pStart = new PveLogServerSink.StatsSnapshot
                {
                    atk = currentPlayerStartStats.atk,
                    def = currentPlayerStartStats.def,
                    speed = currentPlayerStartStats.speed,
                    jump = currentPlayerStartStats.jump
                };
                var bStart = new PveLogServerSink.StatsSnapshot
                {
                    atk = currentBotStartStats.atk,
                    def = currentBotStartStats.def,
                    speed = currentBotStartStats.speed,
                    jump = currentBotStartStats.jump
                };

                pveLogSink.SpoolMatchBatch(
                    knownUserId: knownUid,
                    matchYdm: ydm,
                    matchTime: time,
                    isFinalEndBatch: isFinalEndBatch,
                    playerStart: pStart,
                    botStart: bStart,
                    eventFrames: pveFrameScratch,
                    playerScore: playerScore,
                    botScore: botScore);
            }
        }

        private void TryDrainSpoolDirectory()
        {
            if (enableMongoPveServerLogging && pveLogSink != null)
            {
                pveLogSink.TryStartDrain();
            }

            if (!enableFirebaseMatchLogging) return;
            if (telemetry == null || !telemetry.IsFirebaseReady) return;
            if (telemetry.FirestoreDb == null || string.IsNullOrWhiteSpace(telemetry.UserId)) return;

            string dir = SpoolDirectoryPath;
            if (!Directory.Exists(dir)) return;

            string[] files;
            try
            {
                files = Directory.GetFiles(dir, "match_*.json");
            }
            catch
            {
                return;
            }

            if (files == null || files.Length == 0) return;

            // Strictly sort spool files lexicographically so batch b0001 -> b0002 -> b0003 upload in FIFO order
            Array.Sort(files, StringComparer.Ordinal);

            string serverUserId = telemetry.UserId;
            FirebaseFirestore db = telemetry.FirestoreDb;

            for (int i = 0; i < files.Length; i++)
            {
                string filePath = files[i];
                if (inFlightSpoolFiles.Contains(filePath)) continue;

                SpoolMatchBatchDto dto;
                try
                {
                    string json = File.ReadAllText(filePath, Encoding.UTF8);
                    dto = JsonUtility.FromJson<SpoolMatchBatchDto>(json);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[FirebaseMatchLog] Corrupted spool file removed (" + filePath + "): " + ex.Message);
                    TryDeleteFileQuietly(filePath);
                    continue;
                }

                if (dto == null)
                {
                    TryDeleteFileQuietly(filePath);
                    continue;
                }

                // Legacy compatibility for any older pre-batch spool files
                if (dto.batchSequence <= 0)
                {
                    dto.batchSequence = 1;
                    dto.isFinalEndBatch = true;
                }

                int actionCount = dto.actions != null ? dto.actions.Count : 0;
                if (actionCount == 0 && !dto.isFinalEndBatch)
                {
                    TryDeleteFileQuietly(filePath);
                    continue;
                }

                string docOrderKey = $"{dto.matchYdm}_{dto.matchTime}_p{dto.partIndex}";
                if (inFlightDocumentKeys.Contains(docOrderKey))
                {
                    // Wait for the earlier batch of this exact match document to finish before sending the next batch
                    continue;
                }

                UploadMatchBatchAsync(db, serverUserId, dto, filePath, docOrderKey);
            }
        }

        public static string BuildClientMatchId(string serverUserId, string ydm, string time, int partIndex)
        {
            string baseId = $"{serverUserId}_{ydm}_{time}";
            return partIndex <= 1 ? baseId : $"{baseId}_p{partIndex}";
        }

        private void UploadMatchBatchAsync(
            FirebaseFirestore db,
            string authenticatedServerUserId,
            SpoolMatchBatchDto dto,
            string spoolFilePath,
            string docOrderKey)
        {
            // Always bind user_id to active authenticated Firebase UID to satisfy Firestore Security Rules
            string finalUserId = authenticatedServerUserId;
            int resolvedPart = dto.partIndex <= 0 ? 1 : dto.partIndex;
            string docMatchId = BuildClientMatchId(finalUserId, dto.matchYdm, dto.matchTime, resolvedPart);

            int batchFrameCount = dto.actions != null ? dto.actions.Count : 0;
            var actionsArray = new List<object>(batchFrameCount);
            if (dto.actions != null)
            {
                for (int i = 0; i < dto.actions.Count; i++)
                {
                    SpoolFrameDto f = dto.actions[i];
                    actionsArray.Add(new Dictionary<string, object>
                    {
                        { "Frame", f.Frame },
                        {
                            "Player", new Dictionary<string, object>
                            {
                                { "Action", f.PlayerAction ?? "None" },
                                { "Move", f.PlayerMove ?? "None" }
                            }
                        },
                        {
                            "Bot", new Dictionary<string, object>
                            {
                                { "Action", f.BotAction ?? "None" },
                                { "Move", f.BotMove ?? "None" }
                            }
                        }
                    });
                }
            }

            var pStart = dto.playerStart ?? new SpoolStatsDto();
            var bStart = dto.botStart ?? new SpoolStatsDto();

            var batchPayload = new Dictionary<string, object>
            {
                { "user_id", finalUserId },
                { "match_id", docMatchId },
                { "mode", dto.mode ?? "Exhibition" },
                { "scene_name", dto.sceneName ?? "" },
                { "stage_id", dto.stageId ?? "" },
                { "part_index", resolvedPart },
                { "has_more_parts", dto.hasMoreParts },
                { "last_batch_seq", dto.batchSequence },
                { "is_completed", dto.isFinalEndBatch },
                { "event_frame_count", dto.cumulativePartEventFrames > 0 ? dto.cumulativePartEventFrames : batchFrameCount },
                { "started_at_utc", dto.startedAtUtcIso ?? "" },
                { "updated_at_utc", FieldValue.ServerTimestamp },
                {
                    "Start", new Dictionary<string, object>
                    {
                        {
                            "Player", new Dictionary<string, object>
                            {
                                { "atk", pStart.atk },
                                { "def", pStart.def },
                                { "speed", pStart.speed },
                                { "jump", pStart.jump }
                            }
                        },
                        {
                            "Bot", new Dictionary<string, object>
                            {
                                { "atk", bStart.atk },
                                { "def", bStart.def },
                                { "speed", bStart.speed },
                                { "jump", bStart.jump }
                            }
                        }
                    }
                }
            };

            if (actionsArray.Count > 0)
            {
                // Append batch frames idempotently in chronological order without overwriting earlier 1,000-frame batches
                batchPayload["Actions"] = FieldValue.ArrayUnion(actionsArray.ToArray());
            }

            if (dto.isFinalEndBatch)
            {
                string resolvedReason = string.IsNullOrWhiteSpace(dto.endReason) ? "completed" : dto.endReason;
                batchPayload["end_reason"] = resolvedReason;
                batchPayload["ended_at_utc"] = string.IsNullOrWhiteSpace(dto.endedAtUtcIso)
                    ? DateTime.UtcNow.ToString("o")
                    : dto.endedAtUtcIso;
                batchPayload["uploaded_at_utc"] = FieldValue.ServerTimestamp;
                batchPayload["End"] = new Dictionary<string, object>
                {
                    {
                        "Player", new Dictionary<string, object>
                        {
                            { "score", dto.playerScore }
                        }
                    },
                    {
                        "Bot", new Dictionary<string, object>
                        {
                            { "score", dto.botScore }
                        }
                    },
                    { "reason", resolvedReason }
                };
            }

            inFlightSpoolFiles.Add(spoolFilePath);
            inFlightDocumentKeys.Add(docOrderKey);

            try
            {
                db.Collection(MatchesCollectionName)
                    .Document(docMatchId)
                    .SetAsync(batchPayload, SetOptions.MergeAll)
                    .ContinueWithOnMainThread(task =>
                    {
                        inFlightSpoolFiles.Remove(spoolFilePath);
                        inFlightDocumentKeys.Remove(docOrderKey);

                        if (task.IsFaulted || task.IsCanceled)
                        {
                            Debug.LogWarning($"[FirebaseMatchLog] Batch #{dto.batchSequence} upload deferred (kept in spool) for matches/{docMatchId}: " +
                                             task.Exception?.GetBaseException().Message);
                            return;
                        }

                        TryDeleteFileQuietly(spoolFilePath);

                        if (dto.isFinalEndBatch && !dto.hasMoreParts && telemetry != null)
                        {
                            telemetry.LogMatchEndAnalytics(docMatchId, dto.mode, dto.playerScore, dto.botScore);
                        }

                        if (logUploadsToConsole)
                        {
                            string tag = dto.isFinalEndBatch
                                ? $"FINAL+END({dto.endReason}, score={dto.playerScore}:{dto.botScore})"
                                : "MID_BATCH";
                            Debug.Log($"[FirebaseMatchLog] Uploaded Batch #{dto.batchSequence} [{tag}] -> matches/{docMatchId} (+{batchFrameCount} event frames)");
                        }

                        // Immediately drain next queued batch for this match if waiting
                        TryDrainSpoolDirectory();
                    });
            }
            catch (Exception ex)
            {
                inFlightSpoolFiles.Remove(spoolFilePath);
                inFlightDocumentKeys.Remove(docOrderKey);
                Debug.LogWarning("[FirebaseMatchLog] Upload exception: " + ex.Message);
            }
        }

        private static void TryDeleteFileQuietly(string path)
        {
            try
            {
                if (File.Exists(path)) File.Delete(path);
            }
            catch { }
        }

        private static string ResolveActionName(in SimulationEntityRecord entity)
        {
            if (!entity.hasCharacterIntent) return "None";
            return MapFinalIntentToName(entity.finalIntent);
        }

        private static string ResolveMoveName(in SimulationEntityRecord entity)
        {
            if (!entity.hasCharacterIntent) return "None";
            if (entity.moveX < -MoveThreshold) return "Left";
            if (entity.moveX > MoveThreshold) return "Right";
            return "None";
        }

        /// <summary>Matches C++ core-os-lib/Source/Gameplay/FinalIntent.h 1-to-1.</summary>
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

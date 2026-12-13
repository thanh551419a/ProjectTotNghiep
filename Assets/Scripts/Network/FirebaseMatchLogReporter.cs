#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Assets.Table;
using Firebase.Extensions;
using Firebase.Firestore;
using Native;
using Spike.Meta;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Network
{
    /// <summary>
    /// Single-Document-Per-Match Firestore Logger (matches/{match_id}) with Offline Disk Spooling:
    /// - Root collection: "matches" (no nested subcollections — 1 Firestore Write per completed match).
    /// - user_id: issued uniquely by Firebase Auth Server on First Play and persisted locally.
    /// - match_id: generated on Client when match begins as "{user_id}_{yyyyddMM}_{HHmmssfff}" (user_id + ydm + time).
    /// - Event-only Frame Filter: pushes a Frame into Actions ONLY when at least one action or movement occurs
    ///   (Player.Action != "None" || Player.Move != "None" || Bot.Action != "None" || Bot.Move != "None").
    ///   Pure idle frames are skipped; matches with 0 active frames are discarded.
    /// - 1 MiB Safety Guard: normal matches fit in 1 document; marathon matches exceeding 4,500 active frames
    ///   automatically split overflow into "{match_id}_p2", etc.
    /// - Offline Resilience: spools completed match documents to persistentDataPath/pending_match_logs/
    ///   and uploads/deletes them automatically once Firebase Auth & network are ready.
    /// </summary>
    [DefaultExecutionOrder(260)]
    public sealed class FirebaseMatchLogReporter : MonoBehaviour
    {
        private const float MoveThreshold = 0.1f;
        private const string MatchesCollectionName = "matches";
        private const string SpoolFolderName = "pending_match_logs";
        private const int MaxEventFramesPerDocument = 4500;
        private const float SpoolRetryIntervalSeconds = 8.0f;

        [Header("Single-Document Match Logging")]
        [SerializeField] private bool enableFirebaseMatchLogging = true;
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
        private sealed class SpoolMatchDocumentDto
        {
            public string userId = "";
            public string matchYdm = "";
            public string matchTime = "";
            public int partIndex = 1;
            public bool hasMoreParts = false;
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

        private readonly List<SpoolFrameDto> currentPartFrames = new List<SpoolFrameDto>(512);
        private readonly HashSet<string> inFlightSpoolFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private FirebaseTelemetryService telemetry;
        private SimulationDataTable boundDataTable;

        private bool hasActiveMatchSession;
        private bool matchCompletedAndSealed;
        private DateTime currentMatchStartLocalTime;
        private string currentMatchStartedUtcIso = "";
        private string currentMatchModeName = "Exhibition";
        private string currentMatchSceneName = "";
        private string currentMatchStageId = "";
        private int currentPartIndex = 1;

        private SpoolStatsDto currentPlayerStartStats = new SpoolStatsDto();
        private SpoolStatsDto currentBotStartStats = new SpoolStatsDto();

        private ulong matchBaseTick;
        private bool hasMatchBaseTick;
        private ulong lastObservedTick = ulong.MaxValue;
        private bool prevMatchFinished;
        private int prevTotalScore;
        private int lastKnownPlayerScore;
        private int lastKnownBotScore;
        private float nextSpoolRetryUnscaledTime;

        private string SpoolDirectoryPath => Path.Combine(Application.persistentDataPath, SpoolFolderName);

        private void Awake()
        {
            telemetry = GetComponent<FirebaseTelemetryService>();
            SceneManager.sceneUnloaded += HandleSceneUnloaded;
        }

        private void OnEnable()
        {
            AttachTelemetry();
            TryDrainSpoolDirectory();
        }

        private void OnDisable()
        {
            SealActiveMatchToSpoolIfNeeded("disable");
            UnbindDataTable();
            DetachTelemetry();
        }

        private void OnDestroy()
        {
            SceneManager.sceneUnloaded -= HandleSceneUnloaded;
            SealActiveMatchToSpoolIfNeeded("destroy");
            UnbindDataTable();
            DetachTelemetry();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                // Persist snapshot safely if OS suspends/kills app while in background
                TryDrainSpoolDirectory();
            }
        }

        private void OnApplicationQuit()
        {
            SealActiveMatchToSpoolIfNeeded("quit");
        }

        private void Update()
        {
            if (!enableFirebaseMatchLogging) return;

            if (telemetry == null && FirebaseTelemetryService.Instance != null)
            {
                AttachTelemetry();
            }

            SimulationDataTable candidate = SimulationDataTable.Instance;
            if (candidate != boundDataTable)
            {
                if (boundDataTable != null)
                {
                    SealActiveMatchToSpoolIfNeeded("table_changed");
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
                SealActiveMatchToSpoolIfNeeded("scene_unloaded");
                TryDrainSpoolDirectory();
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

        private void BeginNewMatchSession(ulong initialTick)
        {
            SealActiveMatchToSpoolIfNeeded("restart");

            currentMatchStartLocalTime = DateTime.Now;
            currentMatchStartedUtcIso = DateTime.UtcNow.ToString("o");
            currentMatchSceneName = SceneManager.GetActiveScene().name ?? "";
            currentMatchModeName = SpikeMetaSession.IsMetaMatchActive
                ? SpikeMetaSession.Mode.ToString()
                : "Exhibition";
            currentMatchStageId = SpikeMetaSession.StageId ?? "";
            currentPartIndex = 1;

            hasActiveMatchSession = true;
            matchCompletedAndSealed = false;
            hasMatchBaseTick = initialTick > 0;
            matchBaseTick = initialTick > 0 ? (initialTick - 1UL) : 0UL;
            lastKnownPlayerScore = 0;
            lastKnownBotScore = 0;
            currentPartFrames.Clear();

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
            if (!enableFirebaseMatchLogging || boundDataTable == null || !boundDataTable.IsInitialized)
                return;

            // Deduplicate frozen ticks during 1/6 slow-motion
            if (tick == lastObservedTick) return;
            lastObservedTick = tick;

            SimulationMatchRecord match = boundDataTable.MatchRecord;
            int totalScore = match.leftScore + match.rightScore;

            if (!hasActiveMatchSession ||
                (prevMatchFinished && !match.finished) ||
                (prevTotalScore > 0 && totalScore == 0 && !match.finished))
            {
                BeginNewMatchSession(tick);
            }

            if (!hasMatchBaseTick && tick > 0)
            {
                hasMatchBaseTick = true;
                matchBaseTick = tick - 1UL;
            }

            prevMatchFinished = match.finished;
            prevTotalScore = totalScore;
            lastKnownPlayerScore = match.leftScore;
            lastKnownBotScore = match.rightScore;

            if (matchCompletedAndSealed) return;

            long relativeFrame = tick > matchBaseTick ? (long)(tick - matchBaseTick) : (long)tick;
            if (relativeFrame <= 0) relativeFrame = 1;

            SimulationEntityRecord player = boundDataTable.GetEntity(SimulationDataTable.ENTITY_PLAYER);
            SimulationEntityRecord bot = boundDataTable.GetEntity(SimulationDataTable.ENTITY_OPPONENT_1);

            string playerAction = ResolveActionName(in player);
            string playerMove = ResolveMoveName(in player);
            string botAction = ResolveActionName(in bot);
            string botMove = ResolveMoveName(in bot);

            // STRICT EVENT-ONLY FILTER:
            // Only push when at least one side performed a movement or action in this Frame.
            bool hasEventInFrame =
                playerAction != "None" ||
                playerMove != "None" ||
                botAction != "None" ||
                botMove != "None";

            if (hasEventInFrame)
            {
                currentPartFrames.Add(new SpoolFrameDto
                {
                    Frame = relativeFrame,
                    PlayerAction = playerAction,
                    PlayerMove = playerMove,
                    BotAction = botAction,
                    BotMove = botMove
                });

                // Safety split only if a marathon match exceeds 4,500 active frames (~480 KB < 1 MiB limit)
                if (currentPartFrames.Count >= MaxEventFramesPerDocument && !match.finished)
                {
                    WritePartToSpoolFile(hasMoreParts: true, match.leftScore, match.rightScore);
                    currentPartFrames.Clear();
                    currentPartIndex++;
                }
            }

            if (match.finished)
            {
                matchCompletedAndSealed = true;
                hasActiveMatchSession = false;
                WritePartToSpoolFile(hasMoreParts: false, match.leftScore, match.rightScore);
                currentPartFrames.Clear();
                TryDrainSpoolDirectory();
            }
        }

        private void SealActiveMatchToSpoolIfNeeded(string reason)
        {
            _ = reason;
            if (!hasActiveMatchSession || matchCompletedAndSealed) return;

            hasActiveMatchSession = false;
            matchCompletedAndSealed = true;

            // Skip completely empty matches where 0 actions/movements occurred (and no earlier part was written)
            if (currentPartFrames.Count == 0 && currentPartIndex == 1)
            {
                return;
            }

            WritePartToSpoolFile(hasMoreParts: false, lastKnownPlayerScore, lastKnownBotScore);
            currentPartFrames.Clear();
        }

        private void WritePartToSpoolFile(bool hasMoreParts, int playerScore, int botScore)
        {
            if (currentPartFrames.Count == 0 && currentPartIndex == 1) return;

            try
            {
                string knownUid = (telemetry != null && !string.IsNullOrWhiteSpace(telemetry.UserId))
                    ? telemetry.UserId
                    : (telemetry != null ? (telemetry.CachedLocalUserId ?? "") : "");

                string ydm = currentMatchStartLocalTime.ToString("yyyyddMM");
                string time = currentMatchStartLocalTime.ToString("HHmmssfff");

                var dto = new SpoolMatchDocumentDto
                {
                    userId = knownUid,
                    matchYdm = ydm,
                    matchTime = time,
                    partIndex = currentPartIndex,
                    hasMoreParts = hasMoreParts,
                    mode = currentMatchModeName,
                    sceneName = currentMatchSceneName,
                    stageId = currentMatchStageId,
                    startedAtUtcIso = currentMatchStartedUtcIso,
                    endedAtUtcIso = DateTime.UtcNow.ToString("o"),
                    playerStart = currentPlayerStartStats,
                    botStart = currentBotStartStats,
                    actions = new List<SpoolFrameDto>(currentPartFrames),
                    playerScore = playerScore,
                    botScore = botScore
                };

                string dir = SpoolDirectoryPath;
                if (!Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string fileName = $"match_{ydm}_{time}_p{currentPartIndex}.json";
                string fullPath = Path.Combine(dir, fileName);
                File.WriteAllText(fullPath, JsonUtility.ToJson(dto, false), Encoding.UTF8);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[FirebaseMatchLog] Failed spooling match to local disk: " + ex.Message);
            }
        }

        private void TryDrainSpoolDirectory()
        {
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

            string serverUserId = telemetry.UserId;
            FirebaseFirestore db = telemetry.FirestoreDb;

            for (int i = 0; i < files.Length; i++)
            {
                string filePath = files[i];
                if (inFlightSpoolFiles.Contains(filePath)) continue;

                SpoolMatchDocumentDto dto;
                try
                {
                    string json = File.ReadAllText(filePath, Encoding.UTF8);
                    dto = JsonUtility.FromJson<SpoolMatchDocumentDto>(json);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[FirebaseMatchLog] Corrupted spool file removed (" + filePath + "): " + ex.Message);
                    TryDeleteFileQuietly(filePath);
                    continue;
                }

                if (dto == null || (dto.actions == null || dto.actions.Count == 0) && dto.partIndex <= 1)
                {
                    TryDeleteFileQuietly(filePath);
                    continue;
                }

                UploadSingleMatchDocumentAsync(db, serverUserId, dto, filePath);
            }
        }

        public static string BuildClientMatchId(string serverUserId, string ydm, string time, int partIndex)
        {
            string baseId = $"{serverUserId}_{ydm}_{time}";
            return partIndex <= 1 ? baseId : $"{baseId}_p{partIndex}";
        }

        private void UploadSingleMatchDocumentAsync(
            FirebaseFirestore db,
            string authenticatedServerUserId,
            SpoolMatchDocumentDto dto,
            string spoolFilePath)
        {
            // Always bind user_id to the active authenticated Firebase UID so Firestore Security Rules
            // (request.resource.data.user_id == request.auth.uid) are 100% satisfied even after offline First Play.
            string finalUserId = authenticatedServerUserId;
            string docMatchId = BuildClientMatchId(finalUserId, dto.matchYdm, dto.matchTime, dto.partIndex);

            int frameCount = dto.actions != null ? dto.actions.Count : 0;
            var actionsArray = new List<object>(frameCount);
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

            var singleMatchDocument = new Dictionary<string, object>
            {
                { "user_id", finalUserId },
                { "match_id", docMatchId },
                { "mode", dto.mode ?? "Exhibition" },
                { "scene_name", dto.sceneName ?? "" },
                { "stage_id", dto.stageId ?? "" },
                { "part_index", dto.partIndex <= 0 ? 1 : dto.partIndex },
                { "has_more_parts", dto.hasMoreParts },
                { "event_frame_count", frameCount },
                { "started_at_utc", dto.startedAtUtcIso ?? "" },
                { "ended_at_utc", dto.endedAtUtcIso ?? "" },
                { "uploaded_at_utc", FieldValue.ServerTimestamp },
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
                },
                { "Actions", actionsArray },
                {
                    "End", new Dictionary<string, object>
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
                        }
                    }
                }
            };

            inFlightSpoolFiles.Add(spoolFilePath);

            try
            {
                db.Collection(MatchesCollectionName)
                    .Document(docMatchId)
                    .SetAsync(singleMatchDocument)
                    .ContinueWithOnMainThread(task =>
                    {
                        inFlightSpoolFiles.Remove(spoolFilePath);

                        if (task.IsFaulted || task.IsCanceled)
                        {
                            Debug.LogWarning($"[FirebaseMatchLog] Upload deferred (kept in offline spool) for matches/{docMatchId}: " +
                                             task.Exception?.GetBaseException().Message);
                            return;
                        }

                        TryDeleteFileQuietly(spoolFilePath);

                        if (!dto.hasMoreParts && telemetry != null)
                        {
                            telemetry.LogMatchEndAnalytics(docMatchId, dto.mode, dto.playerScore, dto.botScore);
                        }

                        if (logUploadsToConsole)
                        {
                            Debug.Log($"[FirebaseMatchLog] Uploaded 1-Doc Match -> matches/{docMatchId} (frames={frameCount}, score={dto.playerScore}:{dto.botScore})");
                        }
                    });
            }
            catch (Exception ex)
            {
                inFlightSpoolFiles.Remove(spoolFilePath);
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

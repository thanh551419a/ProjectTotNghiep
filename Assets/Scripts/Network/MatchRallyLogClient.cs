#if UNITY_5_3_OR_NEWER
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Assets.Table;
using UnityEngine;
using UnityEngine.Networking;

namespace Network
{
    /// <summary>
    /// Standalone, dormant-by-default VPS Rally Telemetry Client.
    /// Not attached to any scene or manager until explicitly added.
    ///
    /// Lifecycle when attached & enabled:
    /// 1. Calls POST {baseUrl}/api/matches/start -> stores returned match_id.
    /// 2. Passively observes SimulationDataTable.OnSnapshotCommitted (read-only, 0 impact on 60 Hz C++ Core).
    /// 3. Buffers (tick, player_event, bot_event) during each active rally.
    /// 4. Sends exactly ONE POST per rally to {baseUrl}/api/matches/{match_id}/rallies when a rally ends
    ///    (stateFrame transitions from Alive (-1) -> PostPointBounce (>0)).
    /// </summary>
    [DefaultExecutionOrder(250)]
    public sealed class MatchRallyLogClient : MonoBehaviour
    {
        public enum EventRecordMode
        {
            /// <summary>Records a row only when player_event or bot_event changes from the previous tick (compact).</summary>
            DeltaChangesOnly = 0,
            /// <summary>Records every tick where at least one of player_event or bot_event is not None.</summary>
            AllActiveTicks = 1
        }

        private const int StateFrameReset = 0;
        private const int StateFrameAlive = -1;
        private const float MoveThreshold = 0.1f;
        private const string ConfigFileName = "server_log_config.json";

        [Header("Activation (OFF by default — safe until ready)")]
        [SerializeField] private bool enableServerLogging = false;
        [SerializeField] private bool loadConfigFromStreamingAssets = true;

        [Header("VPS Endpoint Configuration")]
        [SerializeField] private string baseUrl = "https://your-vps-domain.com";
        [SerializeField] private string startMatchPath = "/api/matches/start";
        [SerializeField] private string rallyLogPathTemplate = "/api/matches/{match_id}/rallies";
        [SerializeField] private string gameId = "the_spike_cross";
        [SerializeField] private int requestTimeoutSeconds = 8;

        [Header("Recording Options")]
        [SerializeField] private EventRecordMode recordMode = EventRecordMode.DeltaChangesOnly;
        [SerializeField] private bool combineMoveWithAction = false;
        [SerializeField] private bool debugLogRequests = false;

        // Reusable runtime buffers
        private readonly List<RallyTickEvent> currentRallyEvents = new List<RallyTickEvent>(128);
        private readonly Queue<RallyPayload> pendingRallyQueue = new Queue<RallyPayload>(8);

        private SimulationDataTable dataTable;
        private string currentMatchId;
        private bool matchStartRequested;
        private bool matchStartFailed;
        private bool isSendingRally;

        private int rallyIndex;
        private ulong currentRallyStartTick;
        private ulong lastRecordedTick = ulong.MaxValue;
        private int prevStateFrame = StateFrameReset;
        private bool prevMatchFinished;
        private int prevTotalScore;
        private string prevPlayerEvent = "None";
        private string prevBotEvent = "None";

        public string CurrentMatchId => currentMatchId;
        public bool IsLoggingEnabled => enableServerLogging;

        [Serializable]
        private sealed class ServerLogConfigDto
        {
            public bool enabled = false;
            public string baseUrl = "";
            public string startMatchPath = "";
            public string rallyLogPathTemplate = "";
            public string gameId = "";
        }

        [Serializable]
        private sealed class StartMatchRequestDto
        {
            public string game_id;
            public string app_version;
            public string platform;
            public long started_at_ms;
        }

        [Serializable]
        private sealed class StartMatchResponseDto
        {
            public string match_id;
            public string matchId;
        }

        [Serializable]
        private struct RallyTickEvent
        {
            public ulong tick;
            public string player_event;
            public string bot_event;
        }

        [Serializable]
        private sealed class RallyPayload
        {
            public string match_id;
            public int rally_index;
            public ulong start_tick;
            public ulong end_tick;
            public RallyTickEvent[] events;
        }

        private void Awake()
        {
            if (loadConfigFromStreamingAssets)
            {
                TryLoadStreamingAssetsConfig();
            }
        }

        private void OnEnable()
        {
            if (!enableServerLogging) return;
            BindDataTable();
            BeginNewMatch();
        }

        private void OnDisable()
        {
            UnbindDataTable();
        }

        private void Update()
        {
            if (!enableServerLogging) return;
            if (dataTable == null && SimulationDataTable.Instance != null)
            {
                BindDataTable();
            }
            TryDrainPendingQueue();
        }

        private void TryLoadStreamingAssetsConfig()
        {
            string configPath = Path.Combine(Application.streamingAssetsPath, ConfigFileName);
            if (!File.Exists(configPath)) return;

            try
            {
                string json = File.ReadAllText(configPath, Encoding.UTF8);
                ServerLogConfigDto cfg = JsonUtility.FromJson<ServerLogConfigDto>(json);
                if (cfg == null) return;

                enableServerLogging = cfg.enabled;
                if (!string.IsNullOrWhiteSpace(cfg.baseUrl)) baseUrl = cfg.baseUrl.TrimEnd('/');
                if (!string.IsNullOrWhiteSpace(cfg.startMatchPath)) startMatchPath = cfg.startMatchPath;
                if (!string.IsNullOrWhiteSpace(cfg.rallyLogPathTemplate)) rallyLogPathTemplate = cfg.rallyLogPathTemplate;
                if (!string.IsNullOrWhiteSpace(cfg.gameId)) gameId = cfg.gameId;
            }
            catch (Exception ex)
            {
                if (debugLogRequests)
                {
                    Debug.LogWarning($"[MatchRallyLogClient] Failed to read {ConfigFileName}: {ex.Message}");
                }
            }
        }

        private void BindDataTable()
        {
            SimulationDataTable candidate = SimulationDataTable.Instance;
            if (candidate == null || candidate == dataTable) return;

            UnbindDataTable();
            dataTable = candidate;
            dataTable.OnSnapshotCommitted += HandleSnapshotCommitted;
        }

        private void UnbindDataTable()
        {
            if (dataTable != null)
            {
                dataTable.OnSnapshotCommitted -= HandleSnapshotCommitted;
                dataTable = null;
            }
        }

        /// <summary>Starts a fresh match session on VPS and resets local rally counters.</summary>
        public void BeginNewMatch()
        {
            currentMatchId = null;
            matchStartRequested = false;
            matchStartFailed = false;
            rallyIndex = 0;
            currentRallyStartTick = 0;
            lastRecordedTick = ulong.MaxValue;
            prevStateFrame = StateFrameReset;
            prevMatchFinished = false;
            prevTotalScore = 0;
            prevPlayerEvent = "None";
            prevBotEvent = "None";
            currentRallyEvents.Clear();

            if (enableServerLogging && isActiveAndEnabled)
            {
                StartCoroutine(RequestMatchStartCoroutine());
            }
        }

        private void HandleSnapshotCommitted(ulong tick)
        {
            if (!enableServerLogging || dataTable == null || !dataTable.IsInitialized) return;

            ulong physicsTick = dataTable.CurrentPhysicsTick;

            // Detect native Sim_Reset() tick rollback before deduplicating slow-motion freeze frames
            if (lastRecordedTick != ulong.MaxValue && physicsTick > 0 && physicsTick < lastRecordedTick)
            {
                BeginNewMatch();
            }

            // Deduplicate frozen ticks during full-world slow-motion using authoritative lower-layer PhysicsTick
            if (physicsTick == 0 || physicsTick == lastRecordedTick) return;
            lastRecordedTick = physicsTick;

            // Detect new match reset (score dropped back to 0-0 after previous match)
            var match = dataTable.MatchRecord;
            int totalScore = match.leftScore + match.rightScore;
            if ((prevMatchFinished && !match.finished) || (prevTotalScore > 0 && totalScore == 0))
            {
                BeginNewMatch();
                lastRecordedTick = physicsTick;
            }
            prevMatchFinished = match.finished;
            prevTotalScore = totalScore;

            var ball = dataTable.GetEntity(SimulationDataTable.ENTITY_BALL);
            int currStateFrame = ball.stateFrame;

            // Start of rally: Reset (0) -> Alive (-1)
            if (prevStateFrame == StateFrameReset && currStateFrame == StateFrameAlive)
            {
                currentRallyEvents.Clear();
                currentRallyStartTick = physicsTick;
                prevPlayerEvent = "None";
                prevBotEvent = "None";
            }

            // Capture tick events while rally is live
            if (currStateFrame == StateFrameAlive)
            {
                var player = dataTable.GetEntity(SimulationDataTable.ENTITY_PLAYER);
                var bot = dataTable.GetEntity(SimulationDataTable.ENTITY_OPPONENT_1);

                string playerEvent = ResolveCharacterEvent(player);
                string botEvent = ResolveCharacterEvent(bot);

                bool shouldRecord = recordMode == EventRecordMode.AllActiveTicks
                    ? (playerEvent != "None" || botEvent != "None")
                    : (playerEvent != prevPlayerEvent || botEvent != prevBotEvent);

                if (shouldRecord)
                {
                    currentRallyEvents.Add(new RallyTickEvent
                    {
                        tick = physicsTick,
                        player_event = playerEvent,
                        bot_event = botEvent
                    });
                }

                prevPlayerEvent = playerEvent;
                prevBotEvent = botEvent;
            }

            // End of rally: Alive (-1) -> PostPointBounce (>0) => flush ONCE per rally
            if (prevStateFrame == StateFrameAlive && currStateFrame > StateFrameReset)
            {
                EnqueueCompletedRally(physicsTick);
            }

            prevStateFrame = currStateFrame;
        }

        private void EnqueueCompletedRally(ulong endTick)
        {
            rallyIndex++;
            var payload = new RallyPayload
            {
                match_id = currentMatchId ?? string.Empty,
                rally_index = rallyIndex,
                start_tick = currentRallyStartTick,
                end_tick = endTick,
                events = currentRallyEvents.ToArray()
            };

            currentRallyEvents.Clear();
            prevPlayerEvent = "None";
            prevBotEvent = "None";

            pendingRallyQueue.Enqueue(payload);
            TryDrainPendingQueue();
        }

        private string ResolveCharacterEvent(in SimulationEntityRecord entity)
        {
            string intentName = entity.hasCharacterIntent
                ? MapFinalIntentToName(entity.finalIntent)
                : "None";

            string moveName = "None";
            if (entity.hasCharacterIntent)
            {
                if (entity.moveX < -MoveThreshold) moveName = "MoveLeft";
                else if (entity.moveX > MoveThreshold) moveName = "MoveRight";
            }

            if (intentName != "None")
            {
                return (combineMoveWithAction && moveName != "None")
                    ? (moveName + "+" + intentName)
                    : intentName;
            }

            return moveName;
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
                default: return "Unknown_" + finalIntent;
            }
        }

        private IEnumerator RequestMatchStartCoroutine()
        {
            if (matchStartRequested) yield break;
            matchStartRequested = true;

            string url = baseUrl.TrimEnd('/') + startMatchPath;
            var reqDto = new StartMatchRequestDto
            {
                game_id = gameId,
                app_version = Application.version,
                platform = Application.platform.ToString(),
                started_at_ms = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            };

            string bodyJson = JsonUtility.ToJson(reqDto);
            using (UnityWebRequest req = BuildJsonPostRequest(url, bodyJson))
            {
                yield return req.SendWebRequest();

                if (req.result == UnityWebRequest.Result.Success)
                {
                    string responseText = req.downloadHandler != null ? req.downloadHandler.text : string.Empty;
                    try
                    {
                        StartMatchResponseDto res = JsonUtility.FromJson<StartMatchResponseDto>(responseText);
                        currentMatchId = !string.IsNullOrEmpty(res?.match_id) ? res.match_id : res?.matchId;
                    }
                    catch (Exception ex)
                    {
                        if (debugLogRequests)
                        {
                            Debug.LogWarning($"[MatchRallyLogClient] Invalid /start response JSON: {ex.Message}");
                        }
                    }

                    if (debugLogRequests)
                    {
                        Debug.Log($"[MatchRallyLogClient] Match started on VPS. match_id={currentMatchId}");
                    }

                    TryDrainPendingQueue();
                }
                else
                {
                    matchStartFailed = true;
                    if (debugLogRequests)
                    {
                        Debug.LogWarning($"[MatchRallyLogClient] POST {url} failed: {req.error}");
                    }
                }
            }
        }

        private void TryDrainPendingQueue()
        {
            if (!enableServerLogging || isSendingRally || pendingRallyQueue.Count == 0) return;
            if (string.IsNullOrEmpty(currentMatchId))
            {
                if (matchStartFailed)
                {
                    pendingRallyQueue.Clear();
                }
                return;
            }

            StartCoroutine(SendNextRallyCoroutine());
        }

        private IEnumerator SendNextRallyCoroutine()
        {
            isSendingRally = true;

            while (pendingRallyQueue.Count > 0 && !string.IsNullOrEmpty(currentMatchId))
            {
                RallyPayload payload = pendingRallyQueue.Dequeue();
                payload.match_id = currentMatchId;

                string path = rallyLogPathTemplate.Replace("{match_id}", UnityWebRequest.EscapeURL(currentMatchId));
                string url = baseUrl.TrimEnd('/') + path;
                string bodyJson = JsonUtility.ToJson(payload);

                using (UnityWebRequest req = BuildJsonPostRequest(url, bodyJson))
                {
                    yield return req.SendWebRequest();

                    if (debugLogRequests)
                    {
                        if (req.result == UnityWebRequest.Result.Success)
                        {
                            Debug.Log($"[MatchRallyLogClient] Rally #{payload.rally_index} sent ({payload.events.Length} events) -> {url}");
                        }
                        else
                        {
                            Debug.LogWarning($"[MatchRallyLogClient] Rally #{payload.rally_index} POST failed: {req.error}");
                        }
                    }
                }
            }

            isSendingRally = false;
        }

        private UnityWebRequest BuildJsonPostRequest(string url, string jsonBody)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(jsonBody);
            var req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST);
            req.uploadHandler = new UploadHandlerRaw(bytes);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.timeout = Mathf.Max(2, requestTimeoutSeconds);
            return req;
        }
    }
}
#endif

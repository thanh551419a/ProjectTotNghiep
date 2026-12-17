#if UNITY_5_3_OR_NEWER
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace Network.PveLog
{
    /// <summary>
    /// Secondary HTTPS MongoDB Delivery Sink (com.pvelogserver.LogApiServer -> MongoDB pve_logs)
    /// running side-by-side with FirebaseMatchLogReporter:
    /// - Consumes the exact same captured match lifecycle & event-frame batches as Firebase (zero duplicate 60 Hz polling).
    /// - Translates each match into strict pve-log-server packets:
    ///     1. TypeMsg = "Start"  (Player & Bot {atk, def, speed, jump}, _id = -1 on server)
    ///     2. TypeMsg = "Action" (1..1000 unique frames per packet, Move in {None,Left,Right}, _id = Frame on server)
    ///     3. TypeMsg = "End"    (Player.score & Bot.score, _id = Long.MAX_VALUE on server)
    /// - Persists packets to local disk spool (pending_pve_server_logs/) so app exit / offline play never drops logs.
    /// - Sends sequentially over HTTPS with X.509 SHA-256 certificate pinning and X-API-Key header.
    /// </summary>
    public sealed class PveLogServerSink
    {
        public const int MaxFramesPerActionPacket = 1000;
        public const int MaxHttpBodyBytes = 1048576; // 1 MB hard server limit
        private const int SafeBodyByteCeiling = 960000;
        private const string SpoolFolderName = "pending_pve_server_logs";
        private const string QuarantineFolderName = "quarantine_pve_server_logs";
        private const string LocalFallbackIdentityFileName = "pve_local_identity.json";
        private const float FirebaseUidGraceWaitSeconds = 10.0f;

        [Serializable]
        public struct StatsSnapshot
        {
            public int atk;
            public int def;
            public int speed;
            public int jump;
        }

        [Serializable]
        public struct FrameEntry
        {
            public long Frame;
            public string PlayerMove;
            public string PlayerAction;
            public string BotMove;
            public string BotAction;
        }

        [Serializable]
        private sealed class SpoolPacketDto
        {
            public string packetKind = ""; // "Start" | "Action" | "End"
            public string userId = "";
            public string matchYdm = "";
            public string matchTime = "";
            public StatsSnapshot playerStart;
            public StatsSnapshot botStart;
            public List<FrameEntry> frames = new List<FrameEntry>();
            public int playerScore;
            public int botScore;
        }

        [Serializable]
        private sealed class LocalFallbackIdentityDto
        {
            public string userId = "";
            public string createdAtUtc = "";
        }

        private readonly MonoBehaviour coroutineHost;
        private readonly StringBuilder jsonBuilder = new StringBuilder(131072);
        private readonly HashSet<long> packetFrameDedup = new HashSet<long>();
        private readonly Dictionary<string, string> lockedUserIdByMatchKey = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly HashSet<string> startSpooledMatchKeys = new HashSet<string>(StringComparer.Ordinal);

        private PveLogServerConfig config;
        private bool configLoaded;
        private bool isLoadingConfig;
        private bool isDraining;
        private bool loggedMissingKeyNotice;
        private int matchActionPacketSeq;
        private string activeMatchKey = "";
        private string cachedLocalFallbackUserId;
        private float nextAllowedRetryUnscaledTime;
        private int consecutiveTransientFailures;
        private float sinkCreatedUnscaledTime;

        public int TotalPacketsSpooled { get; private set; }
        public int TotalPacketsUploaded { get; private set; }
        public long LastHttpStatusCode { get; private set; }
        public PveLogServerConfig CurrentConfig => config;

        private string SpoolDirectoryPath => Path.Combine(Application.persistentDataPath, SpoolFolderName);
        private string QuarantineDirectoryPath => Path.Combine(Application.persistentDataPath, QuarantineFolderName);

        public PveLogServerSink(MonoBehaviour host)
        {
            coroutineHost = host;
            sinkCreatedUnscaledTime = Time.unscaledTime;
            config = PveLogServerConfig.LoadSynchronousFallback();
        }

        public void InitializeAsync()
        {
            if (isLoadingConfig || coroutineHost == null || !coroutineHost.isActiveAndEnabled) return;
            isLoadingConfig = true;
            coroutineHost.StartCoroutine(LoadConfigAndDrainCoroutine());
        }

        public void ReloadConfigSyncAndTriggerDrain()
        {
            config = PveLogServerConfig.LoadSynchronousFallback();
            configLoaded = true;
            loggedMissingKeyNotice = false;
            nextAllowedRetryUnscaledTime = 0f;
            TryStartDrain();
        }

        private IEnumerator LoadConfigAndDrainCoroutine()
        {
            yield return PveLogServerConfig.LoadAsync(loaded =>
            {
                config = loaded;
                configLoaded = true;
                isLoadingConfig = false;
            });

            if (config != null && config.enabled && !config.HasValidApiKey && !loggedMissingKeyNotice)
            {
                loggedMissingKeyNotice = true;
                Debug.Log(
                    "[PveLogServer] MongoDB HTTPS sink standby (packets spool locally; set >=16-char apiKey in " +
                    "Assets/StreamingAssets/pve_log_config.local.json, persistentDataPath/pve_log_config.json, or env SPIKE_PVE_LOG_API_KEY to upload).");
            }

            TryStartDrain();
        }

        /// <summary>
        /// Spools Start, Action (chunked <= 1000 unique frames), and/or End packets synchronously to local disk
        /// from the exact same batch captured by FirebaseMatchLogReporter.
        /// Safe to call during normal gameplay AND synchronous OnApplicationQuit / Restart / Scene Exit.
        /// </summary>
        public void SpoolMatchBatch(
            string knownUserId,
            string matchYdm,
            string matchTime,
            bool isFinalEndBatch,
            StatsSnapshot playerStart,
            StatsSnapshot botStart,
            IReadOnlyList<FrameEntry> eventFrames,
            int playerScore,
            int botScore)
        {
            if (config != null && !config.enabled)
            {
                return;
            }

            string safeYdm = PveLogServerConfig.SanitizeIdentifier(matchYdm, "20260101", 12);
            string safeTime = PveLogServerConfig.SanitizeIdentifier(matchTime, "000000000", 12);
            string matchKey = $"{safeYdm}_{safeTime}";

            if (!string.Equals(activeMatchKey, matchKey, StringComparison.Ordinal))
            {
                activeMatchKey = matchKey;
                matchActionPacketSeq = 0;
            }

            string candidateUid = !string.IsNullOrWhiteSpace(knownUserId)
                ? PveLogServerConfig.SanitizeIdentifier(knownUserId, "usr", PveLogServerConfig.MaxIdentifierLength)
                : "";
            if (!string.IsNullOrEmpty(candidateUid) && !lockedUserIdByMatchKey.ContainsKey(matchKey))
            {
                lockedUserIdByMatchKey[matchKey] = candidateUid;
            }
            string spooledUid = lockedUserIdByMatchKey.TryGetValue(matchKey, out string lockedUid) ? lockedUid : candidateUid;

            try
            {
                string dir = SpoolDirectoryPath;
                if (!Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                // 1. Spool "Start" packet ONCE per match
                if (!startSpooledMatchKeys.Contains(matchKey))
                {
                    startSpooledMatchKeys.Add(matchKey);
                    var startDto = new SpoolPacketDto
                    {
                        packetKind = "Start",
                        userId = spooledUid,
                        matchYdm = safeYdm,
                        matchTime = safeTime,
                        playerStart = playerStart,
                        botStart = botStart
                    };
                    WriteSpoolFile(dir, $"pve_{safeYdm}_{safeTime}_s00000_start.json", startDto);
                }

                // 2. Spool "Action" packet(s) in chunks of <= 1000 unique frames (never empty!)
                if (eventFrames != null && eventFrames.Count > 0)
                {
                    int index = 0;
                    while (index < eventFrames.Count)
                    {
                        packetFrameDedup.Clear();
                        var chunk = new List<FrameEntry>(Math.Min(MaxFramesPerActionPacket, eventFrames.Count - index));
                        while (index < eventFrames.Count && chunk.Count < MaxFramesPerActionPacket)
                        {
                            FrameEntry f = eventFrames[index++];
                            long safeFrame = f.Frame < 0 ? 0 : f.Frame;
                            if (!packetFrameDedup.Add(safeFrame))
                            {
                                continue;
                            }
                            chunk.Add(new FrameEntry
                            {
                                Frame = safeFrame,
                                PlayerMove = NormalizeMove(f.PlayerMove),
                                PlayerAction = NormalizeAction(f.PlayerAction),
                                BotMove = NormalizeMove(f.BotMove),
                                BotAction = NormalizeAction(f.BotAction)
                            });
                        }

                        if (chunk.Count > 0)
                        {
                            matchActionPacketSeq++;
                            var actionDto = new SpoolPacketDto
                            {
                                packetKind = "Action",
                                userId = spooledUid,
                                matchYdm = safeYdm,
                                matchTime = safeTime,
                                frames = chunk
                            };
                            WriteSpoolFile(dir, $"pve_{safeYdm}_{safeTime}_s{matchActionPacketSeq:D5}_action.json", actionDto);
                        }
                    }
                }

                // 3. Spool "End" packet ONCE when the match finishes or terminates
                if (isFinalEndBatch)
                {
                    var endDto = new SpoolPacketDto
                    {
                        packetKind = "End",
                        userId = spooledUid,
                        matchYdm = safeYdm,
                        matchTime = safeTime,
                        playerScore = playerScore,
                        botScore = botScore
                    };
                    WriteSpoolFile(dir, $"pve_{safeYdm}_{safeTime}_s99999_end.json", endDto);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[PveLogServer] Failed writing packet to local spool: " + ex.Message);
            }
        }

        private void WriteSpoolFile(string dir, string fileName, SpoolPacketDto dto)
        {
            string fullPath = Path.Combine(dir, fileName);
            File.WriteAllText(fullPath, JsonUtility.ToJson(dto, false), Encoding.UTF8);
            TotalPacketsSpooled++;
        }

        public void TryStartDrain()
        {
            if (isDraining) return;
            if (coroutineHost == null || !coroutineHost.isActiveAndEnabled) return;
            if (!configLoaded && !isLoadingConfig)
            {
                InitializeAsync();
                return;
            }
            if (config == null || !config.IsReadyToUpload) return;
            if (Time.unscaledTime < nextAllowedRetryUnscaledTime) return;
            if (Application.internetReachability == NetworkReachability.NotReachable) return;

            string dir = SpoolDirectoryPath;
            if (!Directory.Exists(dir)) return;

            coroutineHost.StartCoroutine(DrainSpoolSequentialCoroutine());
        }

        private IEnumerator DrainSpoolSequentialCoroutine()
        {
            isDraining = true;
            try
            {
                while (config != null && config.IsReadyToUpload && Time.unscaledTime >= nextAllowedRetryUnscaledTime)
                {
                    string dir = SpoolDirectoryPath;
                    if (!Directory.Exists(dir)) break;

                    string[] files;
                    try
                    {
                        files = Directory.GetFiles(dir, "pve_*.json");
                    }
                    catch
                    {
                        break;
                    }

                    if (files == null || files.Length == 0) break;

                    // Lexicographical order guarantees Start (s00000) -> Action (s00001..sNNNNN) -> End (s99999)
                    Array.Sort(files, StringComparer.Ordinal);
                    string targetFile = files[0];

                    SpoolPacketDto dto = null;
                    try
                    {
                        dto = JsonUtility.FromJson<SpoolPacketDto>(File.ReadAllText(targetFile, Encoding.UTF8));
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning("[PveLogServer] Removing unreadable spool file (" + targetFile + "): " + ex.Message);
                        TryDeleteQuietly(targetFile);
                        continue;
                    }

                    if (dto == null || string.IsNullOrWhiteSpace(dto.packetKind))
                    {
                        TryDeleteQuietly(targetFile);
                        continue;
                    }

                    // Resolve consistent user_id for this match (prefer Firebase server UID so both sinks share identical user_id & match_id)
                    if (!TryResolveLockedUserIdForMatch(dto, out string resolvedUserId))
                    {
                        // Wait briefly during initial boot for Firebase Auth UID before falling back to local ID
                        nextAllowedRetryUnscaledTime = Time.unscaledTime + 2.0f;
                        break;
                    }

                    string resolvedMatchId = PveLogServerConfig.BuildMatchId(resolvedUserId, dto.matchYdm, dto.matchTime);
                    byte[] wireBytes = BuildWireJsonUtf8Bytes(dto, resolvedUserId, resolvedMatchId, out string wireError);
                    if (wireBytes == null || wireBytes.Length == 0 || wireBytes.Length > MaxHttpBodyBytes)
                    {
                        Debug.LogWarning($"[PveLogServer] Quarantining invalid local packet ({Path.GetFileName(targetFile)}): {wireError ?? "exceeded 1MB"}");
                        MoveToQuarantine(targetFile);
                        continue;
                    }

                    bool shouldContinueLoop = false;
                    using (var req = new UnityWebRequest(config.endpointUrl, UnityWebRequest.kHttpVerbPOST))
                    {
                        req.uploadHandler = new UploadHandlerRaw(wireBytes);
                        req.downloadHandler = new DownloadHandlerBuffer();
                        req.certificateHandler = new PinnedSha256CertificateHandler(config.certSha256);
                        req.disposeCertificateHandlerOnDispose = true;
                        req.disposeUploadHandlerOnDispose = true;
                        req.disposeDownloadHandlerOnDispose = true;
                        req.timeout = config.requestTimeoutSeconds;
                        req.SetRequestHeader("Content-Type", "application/json; charset=utf-8");
                        req.SetRequestHeader("X-API-Key", config.apiKey);

                        yield return req.SendWebRequest();

                        LastHttpStatusCode = req.responseCode;
                        bool httpOk = req.result == UnityWebRequest.Result.Success &&
                                      req.responseCode >= 200 && req.responseCode < 300;

                        if (httpOk)
                        {
                            consecutiveTransientFailures = 0;
                            TotalPacketsUploaded++;
                            TryDeleteQuietly(targetFile);
                            if (config.logUploadsToConsole)
                            {
                                string detail = dto.packetKind == "Action"
                                    ? $"Action({dto.frames?.Count ?? 0} frames)"
                                    : (dto.packetKind == "End" ? $"End({dto.playerScore}:{dto.botScore})" : "Start");
                                Debug.Log($"[PveLogServer] Uploaded {detail} -> MongoDB match.{resolvedUserId}.{resolvedMatchId} ({wireBytes.Length} B, HTTP {req.responseCode})");
                            }
                            shouldContinueLoop = true;
                        }
                        else if (req.responseCode == 401 || req.responseCode == 403)
                        {
                            // Keep spooled packets intact; pause retries until key/config is fixed
                            nextAllowedRetryUnscaledTime = Time.unscaledTime + 30.0f;
                            Debug.LogWarning($"[PveLogServer] Auth rejected (HTTP {req.responseCode}) from {config.endpointUrl} — check X-API-Key. Packets safely kept in spool.");
                            shouldContinueLoop = false;
                        }
                        else if (req.responseCode == 400 || req.responseCode == 413 || req.responseCode == 422)
                        {
                            string respBody = req.downloadHandler != null ? req.downloadHandler.text : "";
                            Debug.LogWarning($"[PveLogServer] Server rejected packet schema (HTTP {req.responseCode}): {respBody}. Moving {Path.GetFileName(targetFile)} to quarantine.");
                            MoveToQuarantine(targetFile);
                            shouldContinueLoop = true;
                        }
                        else
                        {
                            // Network unreachable, TLS error, timeout, 429, or 5xx -> exponential backoff, keep in spool (idempotent upsert on retry!)
                            consecutiveTransientFailures++;
                            float backoff = Mathf.Min(30f, 2f * Mathf.Pow(2f, Mathf.Min(4, consecutiveTransientFailures - 1)));
                            nextAllowedRetryUnscaledTime = Time.unscaledTime + backoff;
                            Debug.LogWarning($"[PveLogServer] Transient upload failure (HTTP {req.responseCode}, {req.error}) — retrying in {backoff:F0}s.");
                            shouldContinueLoop = false;
                        }
                    }

                    if (!shouldContinueLoop)
                    {
                        break;
                    }
                }
            }
            finally
            {
                isDraining = false;
            }
        }

        private bool TryResolveLockedUserIdForMatch(SpoolPacketDto dto, out string resolvedUserId)
        {
            string matchKey = $"{dto.matchYdm}_{dto.matchTime}";
            if (lockedUserIdByMatchKey.TryGetValue(matchKey, out string existingLocked) &&
                !string.IsNullOrWhiteSpace(existingLocked))
            {
                resolvedUserId = existingLocked;
                return true;
            }

            if (!string.IsNullOrWhiteSpace(dto.userId))
            {
                resolvedUserId = PveLogServerConfig.SanitizeIdentifier(dto.userId, "usr", PveLogServerConfig.MaxIdentifierLength);
                lockedUserIdByMatchKey[matchKey] = resolvedUserId;
                return true;
            }

            FirebaseTelemetryService fb = FirebaseTelemetryService.Instance;
            if (fb != null)
            {
                string fbUid = !string.IsNullOrWhiteSpace(fb.UserId) ? fb.UserId : fb.CachedLocalUserId;
                if (!string.IsNullOrWhiteSpace(fbUid))
                {
                    resolvedUserId = PveLogServerConfig.SanitizeIdentifier(fbUid, "usr", PveLogServerConfig.MaxIdentifierLength);
                    lockedUserIdByMatchKey[matchKey] = resolvedUserId;
                    return true;
                }

                // Give Firebase Auth a short grace window on very first launch so both Firebase & MongoDB share the exact same UID
                if (Time.unscaledTime - sinkCreatedUnscaledTime < FirebaseUidGraceWaitSeconds)
                {
                    resolvedUserId = null;
                    return false;
                }
            }

            resolvedUserId = GetOrCreateLocalFallbackUserId();
            lockedUserIdByMatchKey[matchKey] = resolvedUserId;
            return true;
        }

        private string GetOrCreateLocalFallbackUserId()
        {
            if (!string.IsNullOrWhiteSpace(cachedLocalFallbackUserId))
            {
                return cachedLocalFallbackUserId;
            }

            string path = Path.Combine(Application.persistentDataPath, LocalFallbackIdentityFileName);
            try
            {
                if (File.Exists(path))
                {
                    var rec = JsonUtility.FromJson<LocalFallbackIdentityDto>(File.ReadAllText(path, Encoding.UTF8));
                    if (rec != null && !string.IsNullOrWhiteSpace(rec.userId))
                    {
                        cachedLocalFallbackUserId = PveLogServerConfig.SanitizeIdentifier(rec.userId, "dev", 32);
                        return cachedLocalFallbackUserId;
                    }
                }
            }
            catch { }

            cachedLocalFallbackUserId = "dev_" + Guid.NewGuid().ToString("N").Substring(0, 24);
            try
            {
                var rec = new LocalFallbackIdentityDto
                {
                    userId = cachedLocalFallbackUserId,
                    createdAtUtc = DateTime.UtcNow.ToString("o")
                };
                File.WriteAllText(path, JsonUtility.ToJson(rec, true), Encoding.UTF8);
            }
            catch { }

            return cachedLocalFallbackUserId;
        }

        /// <summary>
        /// Builds strict, duplicate-key-free, $-and-dot-free minified UTF-8 JSON bytes matching com.pvelogserver.LogApiServer Packet.parse.
        /// </summary>
        public byte[] BuildWireJsonUtf8Bytes(
            string packetKind,
            string sanitizedUserId,
            string sanitizedMatchId,
            StatsSnapshot playerStart,
            StatsSnapshot botStart,
            IReadOnlyList<FrameEntry> frames,
            int playerScore,
            int botScore,
            out string error)
        {
            var temp = new SpoolPacketDto
            {
                packetKind = packetKind,
                playerStart = playerStart,
                botStart = botStart,
                frames = frames != null ? new List<FrameEntry>(frames) : null,
                playerScore = playerScore,
                botScore = botScore
            };
            return BuildWireJsonUtf8Bytes(temp, sanitizedUserId, sanitizedMatchId, out error);
        }

        private byte[] BuildWireJsonUtf8Bytes(SpoolPacketDto dto, string userId, string matchId, out string error)
        {
            error = null;
            jsonBuilder.Clear();

            string safeUser = PveLogServerConfig.SanitizeIdentifier(userId, "usr", PveLogServerConfig.MaxIdentifierLength);
            string safeMatch = PveLogServerConfig.SanitizeIdentifier(matchId, "m", PveLogServerConfig.MaxIdentifierLength);

            if (string.Equals(dto.packetKind, "Start", StringComparison.Ordinal))
            {
                jsonBuilder.Append("{\"TypeMsg\":\"Start\",\"user_id\":\"");
                jsonBuilder.Append(safeUser);
                jsonBuilder.Append("\",\"match_id\":\"");
                jsonBuilder.Append(safeMatch);
                jsonBuilder.Append("\",\"Data\":{\"Player\":{\"atk\":");
                jsonBuilder.Append(dto.playerStart.atk.ToString(CultureInfo.InvariantCulture));
                jsonBuilder.Append(",\"def\":");
                jsonBuilder.Append(dto.playerStart.def.ToString(CultureInfo.InvariantCulture));
                jsonBuilder.Append(",\"speed\":");
                jsonBuilder.Append(dto.playerStart.speed.ToString(CultureInfo.InvariantCulture));
                jsonBuilder.Append(",\"jump\":");
                jsonBuilder.Append(dto.playerStart.jump.ToString(CultureInfo.InvariantCulture));
                jsonBuilder.Append("},\"Bot\":{\"atk\":");
                jsonBuilder.Append(dto.botStart.atk.ToString(CultureInfo.InvariantCulture));
                jsonBuilder.Append(",\"def\":");
                jsonBuilder.Append(dto.botStart.def.ToString(CultureInfo.InvariantCulture));
                jsonBuilder.Append(",\"speed\":");
                jsonBuilder.Append(dto.botStart.speed.ToString(CultureInfo.InvariantCulture));
                jsonBuilder.Append(",\"jump\":");
                jsonBuilder.Append(dto.botStart.jump.ToString(CultureInfo.InvariantCulture));
                jsonBuilder.Append("}}}");
            }
            else if (string.Equals(dto.packetKind, "Action", StringComparison.Ordinal))
            {
                if (dto.frames == null || dto.frames.Count == 0)
                {
                    error = "Action packet Data array cannot be empty";
                    return null;
                }

                packetFrameDedup.Clear();
                jsonBuilder.Append("{\"TypeMsg\":\"Action\",\"user_id\":\"");
                jsonBuilder.Append(safeUser);
                jsonBuilder.Append("\",\"match_id\":\"");
                jsonBuilder.Append(safeMatch);
                jsonBuilder.Append("\",\"Data\":[");

                int written = 0;
                for (int i = 0; i < dto.frames.Count && written < MaxFramesPerActionPacket; i++)
                {
                    FrameEntry f = dto.frames[i];
                    long frameIndex = f.Frame < 0 ? 0 : f.Frame;
                    if (!packetFrameDedup.Add(frameIndex))
                    {
                        continue;
                    }
                    if (jsonBuilder.Length > SafeBodyByteCeiling)
                    {
                        break;
                    }

                    if (written > 0)
                    {
                        jsonBuilder.Append(',');
                    }

                    jsonBuilder.Append("{\"Frame\":");
                    jsonBuilder.Append(frameIndex.ToString(CultureInfo.InvariantCulture));
                    jsonBuilder.Append(",\"Player\":{\"Move\":\"");
                    jsonBuilder.Append(NormalizeMove(f.PlayerMove));
                    jsonBuilder.Append("\",\"Action\":\"");
                    jsonBuilder.Append(NormalizeAction(f.PlayerAction));
                    jsonBuilder.Append("\"},\"Bot\":{\"Move\":\"");
                    jsonBuilder.Append(NormalizeMove(f.BotMove));
                    jsonBuilder.Append("\",\"Action\":\"");
                    jsonBuilder.Append(NormalizeAction(f.BotAction));
                    jsonBuilder.Append("\"}}");
                    written++;
                }

                if (written == 0)
                {
                    error = "Action packet had 0 valid unique frames";
                    return null;
                }

                jsonBuilder.Append("]}");
            }
            else if (string.Equals(dto.packetKind, "End", StringComparison.Ordinal))
            {
                jsonBuilder.Append("{\"TypeMsg\":\"End\",\"user_id\":\"");
                jsonBuilder.Append(safeUser);
                jsonBuilder.Append("\",\"match_id\":\"");
                jsonBuilder.Append(safeMatch);
                jsonBuilder.Append("\",\"Data\":{\"Player\":{\"score\":");
                jsonBuilder.Append(dto.playerScore.ToString(CultureInfo.InvariantCulture));
                jsonBuilder.Append("},\"Bot\":{\"score\":");
                jsonBuilder.Append(dto.botScore.ToString(CultureInfo.InvariantCulture));
                jsonBuilder.Append("}}}");
            }
            else
            {
                error = "Unknown TypeMsg: " + dto.packetKind;
                return null;
            }

            return Encoding.UTF8.GetBytes(jsonBuilder.ToString());
        }

        public static string NormalizeMove(string rawMove)
        {
            if (string.Equals(rawMove, "Left", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(rawMove, "MoveLeft", StringComparison.OrdinalIgnoreCase))
            {
                return "Left";
            }
            if (string.Equals(rawMove, "Right", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(rawMove, "MoveRight", StringComparison.OrdinalIgnoreCase))
            {
                return "Right";
            }
            return "None";
        }

        public static string NormalizeAction(string rawAction)
        {
            if (string.IsNullOrWhiteSpace(rawAction))
            {
                return "None";
            }
            // Strip any forbidden '$', '.', quotes, or control chars required by MongoDB / Packet.parse
            for (int i = 0; i < rawAction.Length; i++)
            {
                char c = rawAction[i];
                bool ok = (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == '-';
                if (!ok)
                {
                    return PveLogServerConfig.SanitizeIdentifier(rawAction, "None", 32);
                }
            }
            return rawAction;
        }

        private void MoveToQuarantine(string sourcePath)
        {
            try
            {
                if (!File.Exists(sourcePath)) return;
                string qDir = QuarantineDirectoryPath;
                if (!Directory.Exists(qDir)) Directory.CreateDirectory(qDir);
                string dest = Path.Combine(qDir, Path.GetFileName(sourcePath));
                if (File.Exists(dest)) File.Delete(dest);
                File.Move(sourcePath, dest);
            }
            catch
            {
                TryDeleteQuietly(sourcePath);
            }
        }

        private static void TryDeleteQuietly(string path)
        {
            try
            {
                if (File.Exists(path)) File.Delete(path);
            }
            catch { }
        }
    }
}
#endif

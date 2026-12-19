#if UNITY_5_3_OR_NEWER
using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace Network.PveLog
{
    /// <summary>
    /// Out-of-Git runtime configuration for pve-log-server (MongoDB HTTPS sink).
    /// Resolution order (highest priority wins per non-empty field):
    ///   1. Environment variables: SPIKE_PVE_LOG_API_KEY (or GAME_API_KEY), SPIKE_PVE_LOG_URL, SPIKE_PVE_LOG_CERT_SHA256, SPIKE_PVE_LOG_ENABLED
    ///   2. Persistent device config: {Application.persistentDataPath}/pve_log_config.json
    ///   3. Local untracked StreamingAssets file: Assets/StreamingAssets/pve_log_config.local.json (works on both PC and packaged Android APK!)
    /// </summary>
    [Serializable]
    public sealed class PveLogServerConfig
    {
        public const string DefaultEndpointUrl = "https://103.77.208.216:8443/api/v1/logs";
        public const string DefaultHealthUrl = "https://103.77.208.216:8443/api/v1/health";
        public const string DefaultPinnedCertSha256 = "900B00750A3109E8709DBE505B794B8500DF46A4BEDDF1F03CEE9A7ABCE6C4E0";
        public const int MinApiKeyLength = 16;
        public const int MaxIdentifierLength = 64;

        public const string PersistentConfigFileName = "pve_log_config.json";
        public const string StreamingLocalConfigFileName = "pve_log_config.local.json";
        public const string PlaceholderKeyPrefix = "PUT_YOUR_";

        public bool enabled = true;
        public string endpointUrl = DefaultEndpointUrl;
        public string healthUrl = DefaultHealthUrl;
        public string apiKey = "";
        public string certSha256 = DefaultPinnedCertSha256;
        public int requestTimeoutSeconds = 20;
        public bool logUploadsToConsole = true;

        public bool HasValidApiKey =>
            !string.IsNullOrWhiteSpace(apiKey) &&
            apiKey.Trim().Length >= MinApiKeyLength &&
            !apiKey.Trim().StartsWith(PlaceholderKeyPrefix, StringComparison.OrdinalIgnoreCase);

        public bool HasValidPinnedCert =>
            PinnedSha256CertificateHandler.TryParseSha256Hex(certSha256) != null;

        public bool IsReadyToUpload =>
            enabled &&
            !string.IsNullOrWhiteSpace(endpointUrl) &&
            HasValidApiKey &&
            HasValidPinnedCert;

        public static IEnumerator LoadAsync(Action<PveLogServerConfig> onLoaded)
        {
            var merged = new PveLogServerConfig();

            // 1. Lowest priority: packaged/local StreamingAssets/pve_log_config.local.json (gitignored)
            string streamingPath = Path.Combine(Application.streamingAssetsPath, StreamingLocalConfigFileName);
            if (streamingPath.Contains("://"))
            {
                using (UnityWebRequest req = UnityWebRequest.Get(streamingPath))
                {
                    req.timeout = 5;
                    yield return req.SendWebRequest();
                    if (req.result == UnityWebRequest.Result.Success && !string.IsNullOrWhiteSpace(req.downloadHandler.text))
                    {
                        ApplyJsonOverlay(merged, req.downloadHandler.text);
                    }
                }
            }
            else if (File.Exists(streamingPath))
            {
                try
                {
                    ApplyJsonOverlay(merged, File.ReadAllText(streamingPath, Encoding.UTF8));
                }
                catch { }
            }

            // 2. Medium priority: Application.persistentDataPath/pve_log_config.json
            string persistentPath = Path.Combine(Application.persistentDataPath, PersistentConfigFileName);
            if (File.Exists(persistentPath))
            {
                try
                {
                    ApplyJsonOverlay(merged, File.ReadAllText(persistentPath, Encoding.UTF8));
                }
                catch { }
            }

            // 3. Highest priority: Environment Variables
            ApplyEnvironmentOverrides(merged);
            Normalize(merged);

            onLoaded?.Invoke(merged);
        }

        public static PveLogServerConfig LoadSynchronousFallback()
        {
            var merged = new PveLogServerConfig();

            string streamingPath = Path.Combine(Application.streamingAssetsPath, StreamingLocalConfigFileName);
            if (!streamingPath.Contains("://") && File.Exists(streamingPath))
            {
                try
                {
                    ApplyJsonOverlay(merged, File.ReadAllText(streamingPath, Encoding.UTF8));
                }
                catch { }
            }

            string persistentPath = Path.Combine(Application.persistentDataPath, PersistentConfigFileName);
            if (File.Exists(persistentPath))
            {
                try
                {
                    ApplyJsonOverlay(merged, File.ReadAllText(persistentPath, Encoding.UTF8));
                }
                catch { }
            }

            ApplyEnvironmentOverrides(merged);
            Normalize(merged);
            return merged;
        }

        private static void ApplyJsonOverlay(PveLogServerConfig target, string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return;
            PveLogServerConfig parsed = JsonUtility.FromJson<PveLogServerConfig>(json);
            if (parsed == null) return;

            target.enabled = parsed.enabled;
            if (!string.IsNullOrWhiteSpace(parsed.endpointUrl)) target.endpointUrl = parsed.endpointUrl.Trim();
            if (!string.IsNullOrWhiteSpace(parsed.healthUrl)) target.healthUrl = parsed.healthUrl.Trim();
            if (!string.IsNullOrWhiteSpace(parsed.apiKey)) target.apiKey = parsed.apiKey.Trim();
            if (!string.IsNullOrWhiteSpace(parsed.certSha256)) target.certSha256 = parsed.certSha256.Trim();
            if (parsed.requestTimeoutSeconds > 0) target.requestTimeoutSeconds = parsed.requestTimeoutSeconds;
            target.logUploadsToConsole = parsed.logUploadsToConsole;
        }

        private static void ApplyEnvironmentOverrides(PveLogServerConfig target)
        {
            Network.Tracking.TelemetryEnvConfig envFile = Network.Tracking.TelemetryEnvConfig.Current;
            if (envFile != null)
            {
                if (envFile.HasVpsEnabledOverride)
                {
                    target.enabled = envFile.VpsLogEnabled;
                }
                if (!string.IsNullOrWhiteSpace(envFile.VpsLogEndpointUrl))
                {
                    target.endpointUrl = envFile.VpsLogEndpointUrl.Trim();
                }
                if (!string.IsNullOrWhiteSpace(envFile.VpsLogHealthUrl))
                {
                    target.healthUrl = envFile.VpsLogHealthUrl.Trim();
                }
                if (!string.IsNullOrWhiteSpace(envFile.VpsLogApiKey))
                {
                    target.apiKey = envFile.VpsLogApiKey.Trim();
                }
                if (!string.IsNullOrWhiteSpace(envFile.VpsLogCertSha256))
                {
                    target.certSha256 = envFile.VpsLogCertSha256.Trim();
                }
            }

            string envEnabled = Environment.GetEnvironmentVariable("SPIKE_PVE_LOG_ENABLED");
            if (!string.IsNullOrWhiteSpace(envEnabled))
            {
                string norm = envEnabled.Trim();
                if (norm == "0" || string.Equals(norm, "false", StringComparison.OrdinalIgnoreCase))
                    target.enabled = false;
                else if (norm == "1" || string.Equals(norm, "true", StringComparison.OrdinalIgnoreCase))
                    target.enabled = true;
            }

            string envUrl = Environment.GetEnvironmentVariable("SPIKE_PVE_LOG_URL");
            if (!string.IsNullOrWhiteSpace(envUrl))
            {
                target.endpointUrl = envUrl.Trim();
            }

            string envHealth = Environment.GetEnvironmentVariable("SPIKE_PVE_LOG_HEALTH_URL");
            if (!string.IsNullOrWhiteSpace(envHealth))
            {
                target.healthUrl = envHealth.Trim();
            }

            string envKey = Environment.GetEnvironmentVariable("SPIKE_PVE_LOG_API_KEY");
            if (string.IsNullOrWhiteSpace(envKey))
            {
                envKey = Environment.GetEnvironmentVariable("GAME_API_KEY");
            }
            if (!string.IsNullOrWhiteSpace(envKey))
            {
                target.apiKey = envKey.Trim();
            }

            string envCert = Environment.GetEnvironmentVariable("SPIKE_PVE_LOG_CERT_SHA256");
            if (!string.IsNullOrWhiteSpace(envCert))
            {
                target.certSha256 = envCert.Trim();
            }
        }

        private static void Normalize(PveLogServerConfig target)
        {
            if (string.IsNullOrWhiteSpace(target.endpointUrl))
            {
                target.endpointUrl = DefaultEndpointUrl;
            }
            if (string.IsNullOrWhiteSpace(target.healthUrl))
            {
                target.healthUrl = DefaultHealthUrl;
            }
            if (string.IsNullOrWhiteSpace(target.certSha256))
            {
                target.certSha256 = DefaultPinnedCertSha256;
            }
            target.requestTimeoutSeconds = Mathf.Clamp(target.requestTimeoutSeconds, 5, 28);
        }

        /// <summary>
        /// Sanitizes any identifier so it strictly matches ^[A-Za-z0-9_-]{1,64}$ required by pve-log-server.
        /// </summary>
        public static string SanitizeIdentifier(string raw, string fallbackPrefix = "id", int maxLen = MaxIdentifierLength)
        {
            int cap = Mathf.Clamp(maxLen, 1, MaxIdentifierLength);
            var sb = new StringBuilder(cap);
            if (!string.IsNullOrEmpty(raw))
            {
                for (int i = 0; i < raw.Length && sb.Length < cap; i++)
                {
                    char c = raw[i];
                    bool valid =
                        (c >= 'A' && c <= 'Z') ||
                        (c >= 'a' && c <= 'z') ||
                        (c >= '0' && c <= '9') ||
                        c == '_' ||
                        c == '-';
                    if (valid)
                    {
                        sb.Append(c);
                    }
                }
            }

            if (sb.Length == 0)
            {
                string fallback = $"{fallbackPrefix}_{Guid.NewGuid():N}";
                for (int i = 0; i < fallback.Length && sb.Length < cap; i++)
                {
                    sb.Append(fallback[i]);
                }
            }

            return sb.ToString();
        }

        /// <summary>
        /// Builds the match_id "{user_id}_{ydm}_{time}" guaranteed <= 64 chars and matching ^[A-Za-z0-9_-]{1,64}$.
        /// Matches FirebaseMatchLogReporter's exact match_id format whenever user_id <= 45 chars (Firebase UID is 28 chars -> 47 chars total).
        /// </summary>
        public static string BuildMatchId(string sanitizedUserId, string ydm, string time)
        {
            string safeYdm = SanitizeIdentifier(ydm, "20260101", 12);
            string safeTime = SanitizeIdentifier(time, "000000000", 12);
            string suffix = $"_{safeYdm}_{safeTime}";
            int maxUserPart = Math.Max(4, MaxIdentifierLength - suffix.Length);
            string userPart = SanitizeIdentifier(sanitizedUserId, "usr", maxUserPart);
            return userPart + suffix;
        }
    }
}
#endif

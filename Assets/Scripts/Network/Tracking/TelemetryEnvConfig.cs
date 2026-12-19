#if UNITY_5_3_OR_NEWER
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace Network.Tracking
{
    /// <summary>
    /// Centralized .env configuration loader driving all 3 telemetry sinks:
    /// 1) Firebase Analytics (AppOptions keys & enable toggle — auto-collected events only)
    /// 2) Company TrackingLogSDK 1.4.1 (endpoint, API key/Bearer, GameId, BuildId, transports)
    /// 3) Private VPS MongoDB Sink (AI training Start/Action/End)
    ///
    /// Resolution priority (later layers override non-empty keys):
    ///   1. Packaged Assets/StreamingAssets/telemetry.env
    ///   2. Workspace root telemetry.env (in Unity Editor / Standalone if present)
    ///   3. Device override {Application.persistentDataPath}/telemetry.env
    ///   4. OS Environment Variables (FIREBASE_*, COMPANY_SDK_*, VPS_LOG_*)
    /// </summary>
    [Serializable]
    public sealed class TelemetryEnvConfig
    {
        public const string EnvFileName = "telemetry.env";

        // Sink 3: Firebase Analytics (Automatic logs only)
        public bool FirebaseEnabled = true;
        public string FirebaseProjectId = "";
        public string FirebaseAppId = "";
        public string FirebaseApiKey = "";
        public string FirebaseSenderId = "";
        public string FirebaseStorageBucket = "";
        public string FirebasePackageName = "";

        // Sink 2: Company TrackingLogSDK 1.4.1
        public bool CompanySdkEnabled = true;
        public bool CompanySdkHttpEnabled = false;
        public bool CompanySdkConsoleEnabled = true;
        public string CompanySdkEndpointUrl = "";
        public string CompanySdkApiKey = "";
        public string CompanySdkApiKeyHeader = "X-API-Key";
        public string CompanySdkBearerToken = "";
        public string CompanySdkGameId = "";
        public string CompanySdkBuildId = "";
        public string CompanySdkCollection = "";
        public string CompanyUserId = "";

        // Sink 1: Private VPS MongoDB
        public bool HasVpsEnabledOverride = false;
        public bool VpsLogEnabled = false;
        public string VpsLogEndpointUrl = "";
        public string VpsLogHealthUrl = "";
        public string VpsLogApiKey = "";
        public string VpsLogCertSha256 = "";

        public static TelemetryEnvConfig Current { get; private set; } = new TelemetryEnvConfig();

        public bool HasValidFirebaseCredentials =>
            !string.IsNullOrWhiteSpace(FirebaseProjectId) &&
            !string.IsNullOrWhiteSpace(FirebaseAppId) &&
            !string.IsNullOrWhiteSpace(FirebaseApiKey);

        public static TelemetryEnvConfig LoadSynchronous()
        {
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            // 1. StreamingAssets/telemetry.env (direct file on Editor/Standalone)
            string streamingPath = Path.Combine(Application.streamingAssetsPath, EnvFileName);
            if (!streamingPath.Contains("://") && File.Exists(streamingPath))
            {
                TryMergeEnvFile(streamingPath, dict);
            }

#if UNITY_EDITOR
            // 2. Workspace root telemetry.env (if newer in Editor)
            try
            {
                string rootPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "..", EnvFileName));
                if (File.Exists(rootPath))
                {
                    if (!File.Exists(streamingPath) || File.GetLastWriteTimeUtc(rootPath) >= File.GetLastWriteTimeUtc(streamingPath))
                    {
                        TryMergeEnvFile(rootPath, dict);
                    }
                }
            }
            catch { }
#endif

            // 3. Persistent device override
            try
            {
                string persistentPath = Path.Combine(Application.persistentDataPath, EnvFileName);
                if (File.Exists(persistentPath))
                {
                    TryMergeEnvFile(persistentPath, dict);
                }
            }
            catch { }

            // 4. OS Environment overrides
            MergeOsEnvironmentOverrides(dict);

            TelemetryEnvConfig cfg = FromDictionary(dict);
            Current = cfg;
            return cfg;
        }

        public static IEnumerator LoadAsync(Action<TelemetryEnvConfig> onLoaded)
        {
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            string streamingPath = Path.Combine(Application.streamingAssetsPath, EnvFileName);
            if (streamingPath.Contains("://"))
            {
                using (UnityWebRequest req = UnityWebRequest.Get(streamingPath))
                {
                    req.timeout = 5;
                    yield return req.SendWebRequest();
                    if (req.result == UnityWebRequest.Result.Success && !string.IsNullOrWhiteSpace(req.downloadHandler.text))
                    {
                        ParseEnvTextInto(req.downloadHandler.text, dict);
                    }
                }
            }
            else if (File.Exists(streamingPath))
            {
                TryMergeEnvFile(streamingPath, dict);
            }

#if UNITY_EDITOR
            try
            {
                string rootPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "..", EnvFileName));
                if (File.Exists(rootPath))
                {
                    if (!File.Exists(streamingPath) || File.GetLastWriteTimeUtc(rootPath) >= File.GetLastWriteTimeUtc(streamingPath))
                    {
                        TryMergeEnvFile(rootPath, dict);
                    }
                }
            }
            catch { }
#endif

            try
            {
                string persistentPath = Path.Combine(Application.persistentDataPath, EnvFileName);
                if (File.Exists(persistentPath))
                {
                    TryMergeEnvFile(persistentPath, dict);
                }
            }
            catch { }

            MergeOsEnvironmentOverrides(dict);

            TelemetryEnvConfig cfg = FromDictionary(dict);
            Current = cfg;
            onLoaded?.Invoke(cfg);
        }

        public static Dictionary<string, string> ParseEnvFile(string filePath)
        {
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            TryMergeEnvFile(filePath, dict);
            return dict;
        }

        private static void TryMergeEnvFile(string path, Dictionary<string, string> target)
        {
            try
            {
                if (File.Exists(path))
                {
                    ParseEnvTextInto(File.ReadAllText(path, Encoding.UTF8), target);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[TelemetryEnv] Failed reading " + path + ": " + ex.Message);
            }
        }

        public static void ParseEnvTextInto(string content, Dictionary<string, string> target)
        {
            if (string.IsNullOrEmpty(content) || target == null) return;

            string[] lines = content.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line[0] == '#' || line[0] == ';')
                    continue;

                if (line.StartsWith("export ", StringComparison.OrdinalIgnoreCase))
                {
                    line = line.Substring(7).Trim();
                }

                int eq = line.IndexOf('=');
                if (eq <= 0) continue;

                string key = line.Substring(0, eq).Trim();
                string val = line.Substring(eq + 1).Trim();

                if (val.Length >= 2 &&
                    ((val[0] == '"' && val[val.Length - 1] == '"') ||
                     (val[0] == '\'' && val[val.Length - 1] == '\'')))
                {
                    val = val.Substring(1, val.Length - 2);
                }
                else
                {
                    int inlineComment = val.IndexOf(" #", StringComparison.Ordinal);
                    if (inlineComment >= 0)
                    {
                        val = val.Substring(0, inlineComment).Trim();
                    }
                }

                if (!string.IsNullOrEmpty(key))
                {
                    target[key] = val;
                }
            }
        }

        private static void MergeOsEnvironmentOverrides(Dictionary<string, string> dict)
        {
            string[] knownKeys =
            {
                "FIREBASE_ENABLED",
                "FIREBASE_PROJECT_ID",
                "FIREBASE_APP_ID",
                "FIREBASE_API_KEY",
                "FIREBASE_SENDER_ID",
                "FIREBASE_STORAGE_BUCKET",
                "FIREBASE_PACKAGE_NAME",
                "COMPANY_SDK_ENABLED",
                "COMPANY_SDK_HTTP_ENABLED",
                "COMPANY_SDK_CONSOLE_ENABLED",
                "COMPANY_SDK_ENDPOINT_URL",
                "COMPANY_SDK_API_KEY",
                "COMPANY_SDK_API_KEY_HEADER",
                "COMPANY_SDK_BEARER_TOKEN",
                "COMPANY_SDK_GAME_ID",
                "COMPANY_SDK_BUILD_ID",
                "COMPANY_SDK_COLLECTION",
                "COMPANY_USER_ID",
                "VPS_LOG_ENABLED",
                "VPS_LOG_ENDPOINT_URL",
                "VPS_LOG_HEALTH_URL",
                "VPS_LOG_API_KEY",
                "VPS_LOG_CERT_SHA256"
            };

            for (int i = 0; i < knownKeys.Length; i++)
            {
                string envVal = Environment.GetEnvironmentVariable(knownKeys[i]);
                if (!string.IsNullOrWhiteSpace(envVal))
                {
                    dict[knownKeys[i]] = envVal.Trim();
                }
            }
        }

        public static TelemetryEnvConfig FromDictionary(Dictionary<string, string> dict)
        {
            var cfg = new TelemetryEnvConfig();
            if (dict == null) return cfg;

            cfg.FirebaseEnabled = ReadBool(dict, "FIREBASE_ENABLED", true);
            cfg.FirebaseProjectId = ReadString(dict, "FIREBASE_PROJECT_ID", "");
            cfg.FirebaseAppId = ReadString(dict, "FIREBASE_APP_ID", "");
            cfg.FirebaseApiKey = ReadString(dict, "FIREBASE_API_KEY", "");
            cfg.FirebaseSenderId = ReadString(dict, "FIREBASE_SENDER_ID", "");
            cfg.FirebaseStorageBucket = ReadString(dict, "FIREBASE_STORAGE_BUCKET", "");
            cfg.FirebasePackageName = ReadString(dict, "FIREBASE_PACKAGE_NAME", "");

            cfg.CompanySdkEnabled = ReadBool(dict, "COMPANY_SDK_ENABLED", true);
            cfg.CompanySdkHttpEnabled = ReadBool(dict, "COMPANY_SDK_HTTP_ENABLED", false);
            cfg.CompanySdkConsoleEnabled = ReadBool(dict, "COMPANY_SDK_CONSOLE_ENABLED", true);
            cfg.CompanySdkEndpointUrl = ReadString(dict, "COMPANY_SDK_ENDPOINT_URL", "");
            cfg.CompanySdkApiKey = ReadString(dict, "COMPANY_SDK_API_KEY", "");
            cfg.CompanySdkApiKeyHeader = ReadString(dict, "COMPANY_SDK_API_KEY_HEADER", "X-API-Key");
            cfg.CompanySdkBearerToken = ReadString(dict, "COMPANY_SDK_BEARER_TOKEN", "");
            cfg.CompanySdkGameId = ReadString(dict, "COMPANY_SDK_GAME_ID", "");
            cfg.CompanySdkBuildId = ReadString(dict, "COMPANY_SDK_BUILD_ID", "");
            cfg.CompanySdkCollection = ReadString(dict, "COMPANY_SDK_COLLECTION", "");
            cfg.CompanyUserId = ReadString(dict, "COMPANY_USER_ID", "");

            if (dict.TryGetValue("VPS_LOG_ENABLED", out string rawVpsEnabled) && !string.IsNullOrWhiteSpace(rawVpsEnabled))
            {
                cfg.HasVpsEnabledOverride = true;
                cfg.VpsLogEnabled = ParseBoolValue(rawVpsEnabled, false);
            }
            cfg.VpsLogEndpointUrl = ReadString(dict, "VPS_LOG_ENDPOINT_URL", "");
            cfg.VpsLogHealthUrl = ReadString(dict, "VPS_LOG_HEALTH_URL", "");
            cfg.VpsLogApiKey = ReadString(dict, "VPS_LOG_API_KEY", "");
            cfg.VpsLogCertSha256 = ReadString(dict, "VPS_LOG_CERT_SHA256", "");

            return cfg;
        }

        private static string ReadString(Dictionary<string, string> dict, string key, string fallback)
        {
            return dict.TryGetValue(key, out string val) && val != null ? val.Trim() : fallback;
        }

        private static bool ReadBool(Dictionary<string, string> dict, string key, bool fallback)
        {
            if (!dict.TryGetValue(key, out string val) || string.IsNullOrWhiteSpace(val))
                return fallback;
            return ParseBoolValue(val, fallback);
        }

        private static bool ParseBoolValue(string val, bool fallback)
        {
            string norm = val.Trim();
            if (norm == "1" || string.Equals(norm, "true", StringComparison.OrdinalIgnoreCase) || string.Equals(norm, "yes", StringComparison.OrdinalIgnoreCase))
                return true;
            if (norm == "0" || string.Equals(norm, "false", StringComparison.OrdinalIgnoreCase) || string.Equals(norm, "no", StringComparison.OrdinalIgnoreCase))
                return false;
            return fallback;
        }
    }
}
#endif

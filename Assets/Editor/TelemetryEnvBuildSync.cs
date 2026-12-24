using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Network.Tracking;
using TrackingLogSDK;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace EditorTests
{
    /// <summary>
    /// Automatically synchronizes telemetry.env (workspace root <-> Assets/StreamingAssets/telemetry.env)
    /// into:
    ///   1. Assets/Resources/TrackingLogConfig.asset (TrackingLogSDK 1.4.1 ScriptableObject)
    ///   2. Assets/Plugins/Android/FirebaseApp.androidlib/res/values/google-services.xml
    ///   3. Assets/Plugins/Android/FirebaseApp.androidlib/AndroidManifest.xml (firebase_analytics_collection_enabled)
    ///   4. Assets/google-services.json & Assets/StreamingAssets/google-services-desktop.json
    /// Also stashes untracked Assets/StreamingAssets/pve_log_config.local.json during Android App Bundle (.aab)
    /// builds so private VPS API keys are never packaged into Google Play Store bundles.
    /// </summary>
    public sealed class TelemetryEnvBuildSync : IPreprocessBuildWithReport, IPostprocessBuildWithReport
    {
        private const string TrackingAssetPath = "Assets/Resources/TrackingLogConfig.asset";
        private const string StreamingEnvRelPath = "Assets/StreamingAssets/telemetry.env";
        private const string GoogleServicesXmlRelPath = "Assets/Plugins/Android/FirebaseApp.androidlib/res/values/google-services.xml";
        private const string FirebaseLibManifestRelPath = "Assets/Plugins/Android/FirebaseApp.androidlib/AndroidManifest.xml";
        private const string GoogleServicesJsonRelPath = "Assets/google-services.json";
        private const string DesktopGoogleServicesRelPath = "Assets/StreamingAssets/google-services-desktop.json";

        private const string LocalVpsSecretRelPath = "Assets/StreamingAssets/pve_log_config.local.json";
        private const string LocalVpsSecretMetaRelPath = "Assets/StreamingAssets/pve_log_config.local.json.meta";
        private const string StashDirRelPath = "Temp/TelemetrySecretStash";

        public int callbackOrder => -100;

        [InitializeOnLoadMethod]
        private static void RegisterSyncOnEditorLoad()
        {
            EditorApplication.delayCall += () =>
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    SyncAllFromEnv(logSummary: false);
                }
            };
        }

        [MenuItem("Window/Tracking Log SDK/Sync All From telemetry.env", priority = 50)]
        public static void MenuSyncFromEnv()
        {
            SyncAllFromEnv(logSummary: true);
        }

        public void OnPreprocessBuild(BuildReport report)
        {
            SyncAllFromEnv(logSummary: true);

            // Only stash private local VPS API key out of .aab when VPS_LOG_ENABLED is false
            if (report != null && report.summary.platform == BuildTarget.Android && EditorUserBuildSettings.buildAppBundle)
            {
                if (!ShouldIncludeLocalVpsSecretInBundle())
                {
                    StashLocalVpsSecretOutOfStreamingAssets();
                }
            }
        }

        public static bool ShouldIncludeLocalVpsSecretInBundle()
        {
            try
            {
                string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
                string workspaceRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", ".."));
                string streamingEnvPath = Path.Combine(projectRoot, StreamingEnvRelPath);
                string rootEnvPath = Path.Combine(workspaceRoot, TelemetryEnvConfig.EnvFileName);
                string sourcePath = File.Exists(streamingEnvPath) ? streamingEnvPath : rootEnvPath;
                if (!File.Exists(sourcePath)) return false;
                Dictionary<string, string> dict = TelemetryEnvConfig.ParseEnvFile(sourcePath);
                TelemetryEnvConfig env = TelemetryEnvConfig.FromDictionary(dict);
                return env.VpsLogEnabled;
            }
            catch
            {
                return false;
            }
        }

        public void OnPostprocessBuild(BuildReport report)
        {
            RestoreLocalVpsSecretToStreamingAssets();
        }

        public static void SyncAllFromEnv(bool logSummary)
        {
            try
            {
                string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
                string workspaceRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", ".."));

                string rootEnvPath = Path.Combine(workspaceRoot, TelemetryEnvConfig.EnvFileName);
                string streamingEnvPath = Path.Combine(projectRoot, StreamingEnvRelPath);

                // Keep workspace root telemetry.env and Assets/StreamingAssets/telemetry.env mirrored (newest wins)
                if (File.Exists(rootEnvPath) && File.Exists(streamingEnvPath))
                {
                    DateTime rootWrite = File.GetLastWriteTimeUtc(rootEnvPath);
                    DateTime streamWrite = File.GetLastWriteTimeUtc(streamingEnvPath);
                    if (rootWrite > streamWrite.AddSeconds(0.5))
                    {
                        File.Copy(rootEnvPath, streamingEnvPath, overwrite: true);
                    }
                    else if (streamWrite > rootWrite.AddSeconds(0.5))
                    {
                        File.Copy(streamingEnvPath, rootEnvPath, overwrite: true);
                    }
                }
                else if (File.Exists(rootEnvPath) && !File.Exists(streamingEnvPath))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(streamingEnvPath) ?? "");
                    File.Copy(rootEnvPath, streamingEnvPath, overwrite: true);
                }
                else if (File.Exists(streamingEnvPath) && !File.Exists(rootEnvPath))
                {
                    File.Copy(streamingEnvPath, rootEnvPath, overwrite: true);
                }

                string sourcePath = File.Exists(streamingEnvPath) ? streamingEnvPath : rootEnvPath;
                if (!File.Exists(sourcePath)) return;

                Dictionary<string, string> dict = TelemetryEnvConfig.ParseEnvFile(sourcePath);
                TelemetryEnvConfig env = TelemetryEnvConfig.FromDictionary(dict);

                bool dirtyAssets = false;
                dirtyAssets |= EnsureAndSyncTrackingLogAsset(env);
                dirtyAssets |= SyncFirebaseNativeFiles(projectRoot, env);

                if (dirtyAssets)
                {
                    AssetDatabase.SaveAssets();
                    AssetDatabase.Refresh();
                }

                if (logSummary)
                {
                    Debug.Log($"[TelemetryEnvBuildSync] Synced telemetry.env -> Firebase(enabled={env.FirebaseEnabled}, project={env.FirebaseProjectId}) & TrackingLogConfig.asset(http={env.CompanySdkHttpEnabled}, gameId={env.CompanySdkGameId})");
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[TelemetryEnvBuildSync] Sync warning: " + ex.Message);
            }
        }

        private static bool EnsureAndSyncTrackingLogAsset(TelemetryEnvConfig env)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            {
                AssetDatabase.CreateFolder("Assets", "Resources");
            }

            bool created = false;
            TrackingConfigAsset asset = AssetDatabase.LoadAssetAtPath<TrackingConfigAsset>(TrackingAssetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<TrackingConfigAsset>();
                AssetDatabase.CreateAsset(asset, TrackingAssetPath);
                created = true;
            }

            bool changed = created;
            changed |= SetIfChanged(ref asset.RequestTimeoutSeconds, 10);
            changed |= SetIfChanged(ref asset.ApiKeyHeader, string.IsNullOrWhiteSpace(env.CompanySdkApiKeyHeader) ? "X-API-Key" : env.CompanySdkApiKeyHeader);
            changed |= SetIfChanged(ref asset.SessionAction, "session_track");
            changed |= SetIfChanged(ref asset.LevelAction, "level_track");
            changed |= SetIfChanged(ref asset.SessionCollection, "session_track");
            changed |= SetIfChanged(ref asset.LevelCollection, "level_track");
            changed |= SetIfChanged(ref asset.IncludeCollectionField, true);
            changed |= SetIfChanged(ref asset.IncludeActionField, true);
            changed |= SetIfChanged(ref asset.IncludeUserField, true);
            changed |= SetIfChangedEnum(ref asset.PayloadFormat, PayloadFormat.Flat);
            changed |= SetIfChanged(ref asset.AutoGenerateAnonymousUserId, true);
            changed |= SetIfChangedFloat(ref asset.InProgressIntervalSeconds, 5f);
            changed |= SetIfChanged(ref asset.InProgressDeltaEventsOnly, true);
            changed |= SetIfChanged(ref asset.AutoStartSession, true);
            changed |= SetIfChanged(ref asset.AutoPauseOnFocusLost, true);
            changed |= SetIfChanged(ref asset.AutoLogPauseEvents, false);
            changed |= SetIfChanged(ref asset.PersistAttemptCounts, true);
            changed |= SetIfChanged(ref asset.MaxQueueSize, 500);
            changed |= SetIfChanged(ref asset.MaxRetryCount, 5);
            changed |= SetIfChangedFloat(ref asset.InitialRetryDelaySeconds, 2f);
            changed |= SetIfChanged(ref asset.EnableOfflinePersistence, true);
            changed |= SetIfChanged(ref asset.EnableHttpTransport, env.CompanySdkHttpEnabled);
            changed |= SetIfChanged(ref asset.EnableConsoleTransport, env.CompanySdkConsoleEnabled);
            changed |= SetIfChanged(ref asset.EnableFileTransport, false);
            changed |= SetIfChanged(ref asset.KeepRecentHistoryCount, 100);

            if (!string.IsNullOrWhiteSpace(env.CompanySdkEndpointUrl))
                changed |= SetIfChanged(ref asset.EndpointUrl, env.CompanySdkEndpointUrl);
            changed |= SetIfChanged(ref asset.ApiKey, env.CompanySdkApiKey ?? "");
            changed |= SetIfChanged(ref asset.BearerToken, env.CompanySdkBearerToken ?? "");
            changed |= SetIfChanged(ref asset.GameId, env.CompanySdkGameId ?? "");
            changed |= SetIfChanged(ref asset.BuildId, env.CompanySdkBuildId ?? "");
            changed |= SetIfChanged(ref asset.Collection, env.CompanySdkCollection ?? "");

            if (changed)
            {
                EditorUtility.SetDirty(asset);
            }
            return changed;
        }

        private static bool SyncFirebaseNativeFiles(string projectRoot, TelemetryEnvConfig env)
        {
            bool anyChanged = false;

            // 1. Update FirebaseApp.androidlib/AndroidManifest.xml collection toggle
            string manifestPath = Path.Combine(projectRoot, FirebaseLibManifestRelPath);
            if (File.Exists(manifestPath))
            {
                string enabledStr = (env.FirebaseEnabled && env.HasValidFirebaseCredentials) ? "true" : "false";
                string manifestXml =
                    "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" +
                    "<manifest xmlns:android=\"http://schemas.android.com/apk/res/android\"\n" +
                    "          xmlns:tools=\"http://schemas.android.com/tools\"\n" +
                    "          package=\"com.google.firebase.app.unity\"\n" +
                    "          android:versionCode=\"1\"\n" +
                    "          android:versionName=\"1.0\">\n" +
                    "  <uses-permission android:name=\"com.android.vending.BILLING\" tools:node=\"remove\" />\n" +
                    "  <application>\n" +
                    $"    <meta-data android:name=\"firebase_analytics_collection_enabled\" android:value=\"{enabledStr}\" />\n" +
                    "  </application>\n" +
                    "</manifest>\n";
                anyChanged |= WriteFileIfContentChanged(manifestPath, manifestXml);
            }

            if (!env.HasValidFirebaseCredentials)
            {
                return anyChanged;
            }

            string pkgName = !string.IsNullOrWhiteSpace(env.FirebasePackageName)
                ? env.FirebasePackageName
                : PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            string senderId = !string.IsNullOrWhiteSpace(env.FirebaseSenderId) ? env.FirebaseSenderId : "000000000000";
            string bucket = !string.IsNullOrWhiteSpace(env.FirebaseStorageBucket)
                ? env.FirebaseStorageBucket
                : (env.FirebaseProjectId + ".firebasestorage.app");

            // 2. Update google-services.xml for Android play-services-measurement
            string xmlPath = Path.Combine(projectRoot, GoogleServicesXmlRelPath);
            if (File.Exists(xmlPath))
            {
                string xml =
                    "<?xml version='1.0' encoding='utf-8'?>\n" +
                    "<resources xmlns:tools=\"http://schemas.android.com/tools\" tools:keep=\"@string/gcm_defaultSenderId,@string/google_storage_bucket,@string/project_id,@string/google_api_key,@string/google_crash_reporting_api_key,@string/google_app_id\">\n" +
                    $"  <string name=\"gcm_defaultSenderId\" translatable=\"false\">{EscapeXml(senderId)}</string>\n" +
                    $"  <string name=\"google_storage_bucket\" translatable=\"false\">{EscapeXml(bucket)}</string>\n" +
                    $"  <string name=\"project_id\" translatable=\"false\">{EscapeXml(env.FirebaseProjectId)}</string>\n" +
                    $"  <string name=\"google_api_key\" translatable=\"false\">{EscapeXml(env.FirebaseApiKey)}</string>\n" +
                    $"  <string name=\"google_crash_reporting_api_key\" translatable=\"false\">{EscapeXml(env.FirebaseApiKey)}</string>\n" +
                    $"  <string name=\"google_app_id\" translatable=\"false\">{EscapeXml(env.FirebaseAppId)}</string>\n" +
                    "</resources>\n";
                anyChanged |= WriteFileIfContentChanged(xmlPath, xml);
            }

            // 3. Update google-services.json & google-services-desktop.json
            string json =
                "{\n" +
                "  \"project_info\": {\n" +
                $"    \"project_number\": \"{EscapeJson(senderId)}\",\n" +
                $"    \"project_id\": \"{EscapeJson(env.FirebaseProjectId)}\",\n" +
                $"    \"storage_bucket\": \"{EscapeJson(bucket)}\"\n" +
                "  },\n" +
                "  \"client\": [\n" +
                "    {\n" +
                "      \"client_info\": {\n" +
                $"        \"mobilesdk_app_id\": \"{EscapeJson(env.FirebaseAppId)}\",\n" +
                "        \"android_client_info\": {\n" +
                $"          \"package_name\": \"{EscapeJson(pkgName)}\"\n" +
                "        }\n" +
                "      },\n" +
                "      \"oauth_client\": [],\n" +
                "      \"api_key\": [\n" +
                "        {\n" +
                $"          \"current_key\": \"{EscapeJson(env.FirebaseApiKey)}\"\n" +
                "        }\n" +
                "      ],\n" +
                "      \"services\": {\n" +
                "        \"appinvite_service\": {\n" +
                "          \"other_platform_oauth_client\": []\n" +
                "        }\n" +
                "      }\n" +
                "    }\n" +
                "  ],\n" +
                "  \"configuration_version\": \"1\"\n" +
                "}\n";

            anyChanged |= WriteFileIfContentChanged(Path.Combine(projectRoot, GoogleServicesJsonRelPath), json);
            string desktopPath = Path.Combine(projectRoot, DesktopGoogleServicesRelPath);
            if (File.Exists(desktopPath))
            {
                anyChanged |= WriteFileIfContentChanged(desktopPath, json);
            }

            return anyChanged;
        }

        public static void StashLocalVpsSecretOutOfStreamingAssets()
        {
            try
            {
                string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
                string src = Path.Combine(projectRoot, LocalVpsSecretRelPath);
                string srcMeta = Path.Combine(projectRoot, LocalVpsSecretMetaRelPath);
                string stashDir = Path.Combine(projectRoot, StashDirRelPath);

                if (File.Exists(src))
                {
                    Directory.CreateDirectory(stashDir);
                    File.Move(src, Path.Combine(stashDir, "pve_log_config.local.json"));
                    if (File.Exists(srcMeta))
                    {
                        File.Move(srcMeta, Path.Combine(stashDir, "pve_log_config.local.json.meta"));
                    }
                    Debug.Log("[TelemetryEnvBuildSync] Temporarily stashed pve_log_config.local.json out of StreamingAssets for clean Store AAB.");
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[TelemetryEnvBuildSync] Stash warning: " + ex.Message);
            }
        }

        public static void RestoreLocalVpsSecretToStreamingAssets()
        {
            try
            {
                string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
                string stashDir = Path.Combine(projectRoot, StashDirRelPath);
                string stashed = Path.Combine(stashDir, "pve_log_config.local.json");
                string stashedMeta = Path.Combine(stashDir, "pve_log_config.local.json.meta");
                string dst = Path.Combine(projectRoot, LocalVpsSecretRelPath);
                string dstMeta = Path.Combine(projectRoot, LocalVpsSecretMetaRelPath);

                if (File.Exists(stashed) && !File.Exists(dst))
                {
                    File.Move(stashed, dst);
                    if (File.Exists(stashedMeta) && !File.Exists(dstMeta))
                    {
                        File.Move(stashedMeta, dstMeta);
                    }
                    Debug.Log("[TelemetryEnvBuildSync] Restored local pve_log_config.local.json after Store AAB build.");
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[TelemetryEnvBuildSync] Restore warning: " + ex.Message);
            }
        }

        private static bool WriteFileIfContentChanged(string path, string newContent)
        {
            string normalizedNew = newContent.Replace("\r\n", "\n");
            if (File.Exists(path))
            {
                string existing = File.ReadAllText(path, Encoding.UTF8).Replace("\r\n", "\n");
                if (string.Equals(existing, normalizedNew, StringComparison.Ordinal))
                    return false;
            }
            File.WriteAllText(path, newContent, new UTF8Encoding(false));
            return true;
        }

        private static bool SetIfChanged<T>(ref T field, T val) where T : IEquatable<T>
        {
            if (EqualityComparer<T>.Default.Equals(field, val)) return false;
            field = val;
            return true;
        }

        private static bool SetIfChangedEnum<T>(ref T field, T val) where T : struct
        {
            if (EqualityComparer<T>.Default.Equals(field, val)) return false;
            field = val;
            return true;
        }

        private static bool SetIfChangedFloat(ref float field, float val)
        {
            if (Mathf.Abs(field - val) < 0.0001f) return false;
            field = val;
            return true;
        }

        private static string EscapeXml(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
        }

        private static string EscapeJson(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }
    }
}

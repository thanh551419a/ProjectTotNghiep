#if UNITY_5_3_OR_NEWER
using System;
using Firebase;
using Firebase.Analytics;
using Firebase.Extensions;
using Network.Tracking;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Network.FirebaseSink
{
    /// <summary>
    /// Sink 3 — Enterprise Firebase Analytics Bootstrap (100% Env-Driven, Standard GA4 Events).
    /// - Reads FIREBASE_ENABLED, FIREBASE_PROJECT_ID, FIREBASE_APP_ID, FIREBASE_API_KEY,
    ///   FIREBASE_SENDER_ID, FIREBASE_STORAGE_BUCKET from telemetry.env.
    /// - Does NOT call FirebaseAuth.SignInAnonymouslyAsync() and does NOT write to Cloud Firestore.
    /// - Enables Firebase's built-in automatic event collection AND emits standard GA4 app_open + screen_view
    ///   on Unity scene changes (since Unity Android runs inside a single UnityPlayerActivity).
    /// - Note: On Windows/macOS Unity Editor, Google's FirebaseCppAnalytics.dll is an official Desktop Stub
    ///   that never transmits network packets; real packets transmit only from Android APK/AAB builds.
    /// </summary>
    public sealed class FirebaseEnvAnalyticsService
    {
        public bool IsInitialized { get; private set; }
        public bool IsCollectionEnabled { get; private set; }
        public string ActiveProjectId { get; private set; } = "";
        public FirebaseApp BoundApp { get; private set; }

        private bool sceneHookRegistered;
        private string lastLoggedScreenName = "";

        public void InitializeFromEnv(TelemetryEnvConfig env)
        {
            if (env == null || !env.FirebaseEnabled || !env.HasValidFirebaseCredentials)
            {
                IsCollectionEnabled = false;
                UnregisterSceneTracking();
                TrySetCollectionEnabledSafe(false);
                Debug.Log("[FirebaseEnvAnalytics] Disabled via telemetry.env (FIREBASE_ENABLED=false or empty keys). Zero packets sent.");
                return;
            }

            try
            {
                FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(depTask =>
                {
                    if (depTask.IsFaulted || depTask.IsCanceled || depTask.Result != DependencyStatus.Available)
                    {
                        IsCollectionEnabled = false;
                        string reason = depTask.Exception != null
                            ? depTask.Exception.GetBaseException().Message
                            : depTask.Result.ToString();
                        Debug.LogWarning("[FirebaseEnvAnalytics] Firebase dependencies unavailable: " + reason);
                        return;
                    }

                    try
                    {
                        var options = new AppOptions
                        {
                            ProjectId = env.FirebaseProjectId.Trim(),
                            AppId = env.FirebaseAppId.Trim(),
                            ApiKey = env.FirebaseApiKey.Trim(),
                            MessageSenderId = env.FirebaseSenderId != null ? env.FirebaseSenderId.Trim() : "",
                            StorageBucket = env.FirebaseStorageBucket != null ? env.FirebaseStorageBucket.Trim() : ""
                        };

                        // FirebaseAnalytics on Android always binds to FirebaseApp.DefaultInstance (res/values/google-services.xml)
                        FirebaseApp defaultApp = FirebaseApp.DefaultInstance;
                        if (defaultApp != null &&
                            string.Equals(defaultApp.Options?.ProjectId, options.ProjectId, StringComparison.Ordinal) &&
                            string.Equals(defaultApp.Options?.ApiKey, options.ApiKey, StringComparison.Ordinal))
                        {
                            BoundApp = defaultApp;
                        }
                        else
                        {
                            BoundApp = FirebaseApp.Create(options, "TelemetryEnvFirebaseApp");
                        }

                        ActiveProjectId = options.ProjectId;
                        FirebaseAnalytics.SetAnalyticsCollectionEnabled(true);
                        FirebaseAnalytics.SetSessionTimeoutDuration(TimeSpan.FromMinutes(30));

                        string uid = TrackingIdentity.CurrentUserId;
                        if (!string.IsNullOrWhiteSpace(uid))
                        {
                            FirebaseAnalytics.SetUserId(uid);
                        }

                        IsInitialized = true;
                        IsCollectionEnabled = true;

                        // Emit standard GA4 app_open + active Unity scene screen_view immediately so Realtime/DebugView shows instant activity
                        TryLogStandardAppOpenAndCurrentScene();
                        RegisterSceneTracking();

#if UNITY_EDITOR
                        Debug.Log($"[FirebaseEnvAnalytics] Active (Editor Desktop Stub — no network upload on PC; install Android APK/AAB + 'adb shell setprop debug.firebase.analytics.app {Application.identifier}' for live Realtime/DebugView) | project_id={ActiveProjectId} | app_id={options.AppId}");
#else
                        Debug.Log($"[FirebaseEnvAnalytics] Active on Device | project_id={ActiveProjectId} | app_id={options.AppId}");
#endif
                    }
                    catch (Exception innerEx)
                    {
                        IsCollectionEnabled = false;
                        Debug.LogWarning("[FirebaseEnvAnalytics] AppOptions init warning: " + innerEx.Message);
                    }
                });
            }
            catch (Exception ex)
            {
                IsCollectionEnabled = false;
                Debug.LogWarning("[FirebaseEnvAnalytics] CheckAndFixDependenciesAsync exception: " + ex.Message);
            }
        }

        private void RegisterSceneTracking()
        {
            if (sceneHookRegistered) return;
            SceneManager.sceneLoaded += OnSceneLoaded;
            sceneHookRegistered = true;
        }

        private void UnregisterSceneTracking()
        {
            if (!sceneHookRegistered) return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            sceneHookRegistered = false;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _ = mode;
            if (!IsInitialized || !IsCollectionEnabled || !scene.IsValid()) return;
            TryLogStandardScreenView(scene.name);
        }

        private void TryLogStandardAppOpenAndCurrentScene()
        {
            try
            {
                FirebaseAnalytics.LogEvent(FirebaseAnalytics.EventAppOpen);
                Scene active = SceneManager.GetActiveScene();
                if (active.IsValid() && !string.IsNullOrWhiteSpace(active.name))
                {
                    TryLogStandardScreenView(active.name);
                }
            }
            catch { }
        }

        private void TryLogStandardScreenView(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName)) return;
            if (string.Equals(lastLoggedScreenName, sceneName, StringComparison.Ordinal)) return;
            lastLoggedScreenName = sceneName;

            try
            {
                FirebaseAnalytics.LogEvent(
                    FirebaseAnalytics.EventScreenView,
                    new Parameter(FirebaseAnalytics.ParameterScreenName, sceneName),
                    new Parameter(FirebaseAnalytics.ParameterScreenClass, "UnityScene_" + sceneName));
            }
            catch { }
        }

        private static void TrySetCollectionEnabledSafe(bool enabled)
        {
            try
            {
                FirebaseAnalytics.SetAnalyticsCollectionEnabled(enabled);
            }
            catch { }
        }
    }
}
#endif

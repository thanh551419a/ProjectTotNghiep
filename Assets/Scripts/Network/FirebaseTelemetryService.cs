#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Firebase;
using Firebase.Analytics;
using Firebase.Auth;
using Firebase.Extensions;
using Firebase.Firestore;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Network
{
    /// <summary>
    /// Manages First-Play vs Returning-Player identity, local persistence, and Store user tracking:
    /// - First Play (no existing FirebaseAuth session): calls SignInAnonymouslyAsync() so Firebase Server
    ///   issues a globally unique user_id, then persists it locally to both FirebaseAuth's native store
    ///   and Application.persistentDataPath/firebase_identity.json.
    /// - Returning Play: reuses the persisted user_id immediately without creating a duplicate account.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class FirebaseTelemetryService : MonoBehaviour
    {
        private const string CachedUserIdPrefsKey = "spike.firebase.cached_server_uid";
        private const string LocalIdentityFileName = "firebase_identity.json";
        private const string UsersCollectionName = "users";
        private const float OfflineRetryIntervalSeconds = 10.0f;

        [Serializable]
        private sealed class LocalFirebaseIdentityRecord
        {
            public string userId = "";
            public string createdAtUtc = "";
            public string lastSeenUtc = "";
        }

        public static FirebaseTelemetryService Instance { get; private set; }

        public bool IsFirebaseReady { get; private set; }
        public bool IsInitializing { get; private set; }

        /// <summary>Authoritative server-authenticated user_id once Firebase Auth session is ready.</summary>
        public string UserId { get; private set; }

        /// <summary>Cached server user_id loaded immediately from local disk even before network handshake finishes.</summary>
        public string CachedLocalUserId { get; private set; }

        public string IdentityFilePath => Path.Combine(Application.persistentDataPath, LocalIdentityFileName);
        public FirebaseFirestore FirestoreDb { get; private set; }

        public event Action<string> OnUserIdReady;

        private bool sceneHookRegistered;
        private float nextRetryUnscaledTime;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticsOnPlayModeEnter()
        {
            Instance = null;
        }

        // Disabled in V2 Telemetry Architecture: replaced by Network.Tracking.GameTrackingManager
        // (Env-driven FirebaseEnvAnalyticsService auto-events + Company TrackingLogSDK 1.4.1 + VPS Sink).
        private static void AutoBootstrapAfterSceneLoad()
        {
            if (Instance != null) return;

            var host = new GameObject("[FirebaseTelemetry]");
            DontDestroyOnLoad(host);
            host.AddComponent<FirebaseTelemetryService>();
            host.AddComponent<FirebaseMatchLogReporter>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadCachedIdentityFromDisk();
            RegisterSceneTracking();
            InitializeFirebaseAsync();
        }

        private void Update()
        {
            if (!IsFirebaseReady &&
                !IsInitializing &&
                Time.unscaledTime >= nextRetryUnscaledTime &&
                Application.internetReachability != NetworkReachability.NotReachable)
            {
                nextRetryUnscaledTime = Time.unscaledTime + OfflineRetryIntervalSeconds;
                InitializeFirebaseAsync();
            }
        }

        private void OnDestroy()
        {
            UnregisterSceneTracking();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void LoadCachedIdentityFromDisk()
        {
            try
            {
                string path = IdentityFilePath;
                if (File.Exists(path))
                {
                    string json = File.ReadAllText(path, Encoding.UTF8);
                    LocalFirebaseIdentityRecord rec = JsonUtility.FromJson<LocalFirebaseIdentityRecord>(json);
                    if (rec != null && !string.IsNullOrWhiteSpace(rec.userId))
                    {
                        CachedLocalUserId = rec.userId.Trim();
                        return;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[FirebaseTelemetry] Failed reading local firebase_identity.json: " + ex.Message);
            }

            string prefsUid = PlayerPrefs.GetString(CachedUserIdPrefsKey, "");
            if (!string.IsNullOrWhiteSpace(prefsUid))
            {
                CachedLocalUserId = prefsUid.Trim();
            }
        }

        private void SaveIdentityToDisk(string serverUid, bool isFirstCreation)
        {
            CachedLocalUserId = serverUid;
            PlayerPrefs.SetString(CachedUserIdPrefsKey, serverUid);
            PlayerPrefs.Save();

            try
            {
                string path = IdentityFilePath;
                string nowIso = DateTime.UtcNow.ToString("o");
                LocalFirebaseIdentityRecord rec = null;

                if (File.Exists(path))
                {
                    try
                    {
                        rec = JsonUtility.FromJson<LocalFirebaseIdentityRecord>(File.ReadAllText(path, Encoding.UTF8));
                    }
                    catch { }
                }

                if (rec == null)
                {
                    rec = new LocalFirebaseIdentityRecord();
                }

                rec.userId = serverUid;
                if (isFirstCreation || string.IsNullOrWhiteSpace(rec.createdAtUtc))
                {
                    rec.createdAtUtc = nowIso;
                }
                rec.lastSeenUtc = nowIso;

                File.WriteAllText(path, JsonUtility.ToJson(rec, true), Encoding.UTF8);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[FirebaseTelemetry] Failed writing local firebase_identity.json: " + ex.Message);
            }
        }

        private void RegisterSceneTracking()
        {
            if (sceneHookRegistered) return;
            SceneManager.sceneLoaded += HandleSceneLoaded;
            sceneHookRegistered = true;
        }

        private void UnregisterSceneTracking()
        {
            if (!sceneHookRegistered) return;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            sceneHookRegistered = false;
        }

        private void InitializeFirebaseAsync()
        {
            if (IsInitializing || IsFirebaseReady) return;
            IsInitializing = true;

            try
            {
                FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(depTask =>
                {
                    if (depTask.IsFaulted || depTask.IsCanceled)
                    {
                        IsInitializing = false;
                        nextRetryUnscaledTime = Time.unscaledTime + OfflineRetryIntervalSeconds;
                        Debug.LogWarning("[FirebaseTelemetry] Dependency check failed: " + depTask.Exception?.GetBaseException().Message);
                        return;
                    }

                    DependencyStatus status = depTask.Result;
                    if (status != DependencyStatus.Available)
                    {
                        IsInitializing = false;
                        nextRetryUnscaledTime = Time.unscaledTime + OfflineRetryIntervalSeconds;
                        Debug.LogWarning("[FirebaseTelemetry] Firebase dependencies unavailable: " + status);
                        return;
                    }

                    FirestoreDb = FirebaseFirestore.DefaultInstance;
                    FirebaseAnalytics.SetAnalyticsCollectionEnabled(true);
                    AcquireOrReuseServerUserId();
                });
            }
            catch (Exception ex)
            {
                IsInitializing = false;
                nextRetryUnscaledTime = Time.unscaledTime + OfflineRetryIntervalSeconds;
                Debug.LogWarning("[FirebaseTelemetry] Initialization exception: " + ex.Message);
            }
        }

        private void AcquireOrReuseServerUserId()
        {
            try
            {
                FirebaseAuth auth = FirebaseAuth.DefaultInstance;

                // RETURNING PLAY: FirebaseAuth already has the server-issued UID persisted locally
                if (auth.CurrentUser != null && !string.IsNullOrWhiteSpace(auth.CurrentUser.UserId))
                {
                    CompleteUserInitialization(auth.CurrentUser.UserId, isFirstPlay: false);
                    return;
                }

                // FIRST PLAY: Request Firebase Auth Server to issue a globally unique user_id
                auth.SignInAnonymouslyAsync().ContinueWithOnMainThread(authTask =>
                {
                    if (authTask.IsFaulted || authTask.IsCanceled || authTask.Result == null || authTask.Result.User == null)
                    {
                        IsInitializing = false;
                        nextRetryUnscaledTime = Time.unscaledTime + OfflineRetryIntervalSeconds;
                        string err = authTask.Exception != null ? authTask.Exception.GetBaseException().Message : "unknown";
                        Debug.LogWarning("[FirebaseTelemetry] Anonymous Auth failed (check Firebase Console -> Authentication -> Anonymous Enabled): " + err);
                        return;
                    }

                    CompleteUserInitialization(authTask.Result.User.UserId, isFirstPlay: true);
                });
            }
            catch (Exception ex)
            {
                IsInitializing = false;
                nextRetryUnscaledTime = Time.unscaledTime + OfflineRetryIntervalSeconds;
                Debug.LogWarning("[FirebaseTelemetry] Auth exception: " + ex.Message);
            }
        }

        private void CompleteUserInitialization(string serverUid, bool isFirstPlay)
        {
            UserId = serverUid;
            IsFirebaseReady = true;
            IsInitializing = false;

            SaveIdentityToDisk(serverUid, isFirstPlay);

            try
            {
                FirebaseAnalytics.SetUserId(serverUid);
                FirebaseAnalytics.SetUserProperty("app_platform", Application.platform.ToString());
                FirebaseAnalytics.SetUserProperty("app_version", Application.version ?? "1.0");
                FirebaseAnalytics.LogEvent(
                    FirebaseAnalytics.EventLogin,
                    new Parameter(FirebaseAnalytics.ParameterMethod, "anonymous"),
                    new Parameter("is_first_play", isFirstPlay ? 1 : 0));

                Scene activeScene = SceneManager.GetActiveScene();
                if (activeScene.IsValid())
                {
                    LogScreenView(activeScene.name);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[FirebaseTelemetry] Analytics setup warning: " + ex.Message);
            }

            UpsertUserDocumentInFirestore(serverUid, isFirstPlay);
            Debug.Log($"[FirebaseTelemetry] Ready | server user_id={serverUid} (firstPlay={isFirstPlay}, localFile={IdentityFilePath})");

            OnUserIdReady?.Invoke(serverUid);
        }

        private void UpsertUserDocumentInFirestore(string serverUid, bool isFirstPlay)
        {
            if (FirestoreDb == null || string.IsNullOrWhiteSpace(serverUid)) return;

            try
            {
                var userDoc = new Dictionary<string, object>
                {
                    { "user_id", serverUid },
                    { "platform", Application.platform.ToString() },
                    { "app_version", Application.version ?? "1.0" },
                    { "unity_version", Application.unityVersion ?? "" },
                    { "device_model", SystemInfo.deviceModel ?? "" },
                    { "operating_system", SystemInfo.operatingSystem ?? "" },
                    { "system_language", Application.systemLanguage.ToString() },
                    { "last_active_utc", FieldValue.ServerTimestamp }
                };

                if (isFirstPlay)
                {
                    userDoc["created_at_utc"] = FieldValue.ServerTimestamp;
                }

                FirestoreDb.Collection(UsersCollectionName)
                    .Document(serverUid)
                    .SetAsync(userDoc, SetOptions.MergeAll)
                    .ContinueWithOnMainThread(task =>
                    {
                        if (task.IsFaulted)
                        {
                            Debug.LogWarning("[FirebaseTelemetry] Firestore user profile sync warning: " +
                                             task.Exception?.GetBaseException().Message);
                        }
                    });
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[FirebaseTelemetry] Firestore user upsert warning: " + ex.Message);
            }
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _ = mode;
            if (!IsFirebaseReady || !scene.IsValid()) return;
            LogScreenView(scene.name);
        }

        public void LogScreenView(string screenName)
        {
            if (!IsFirebaseReady || string.IsNullOrWhiteSpace(screenName)) return;

            try
            {
                FirebaseAnalytics.LogEvent(
                    FirebaseAnalytics.EventScreenView,
                    new Parameter(FirebaseAnalytics.ParameterScreenName, screenName),
                    new Parameter(FirebaseAnalytics.ParameterScreenClass, screenName));

                if (FirestoreDb != null && !string.IsNullOrWhiteSpace(UserId))
                {
                    FirestoreDb.Collection(UsersCollectionName)
                        .Document(UserId)
                        .SetAsync(new Dictionary<string, object>
                        {
                            { "last_scene", screenName },
                            { "last_active_utc", FieldValue.ServerTimestamp }
                        }, SetOptions.MergeAll);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[FirebaseTelemetry] LogScreenView warning: " + ex.Message);
            }
        }

        public void LogMatchStartAnalytics(string matchId, string modeName, string sceneName)
        {
            if (!IsFirebaseReady) return;
            try
            {
                FirebaseAnalytics.LogEvent(
                    "match_start",
                    new Parameter("match_id", matchId ?? ""),
                    new Parameter("match_mode", modeName ?? ""),
                    new Parameter("scene_name", sceneName ?? ""));
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[FirebaseTelemetry] LogMatchStartAnalytics warning: " + ex.Message);
            }
        }

        public void LogMatchEndAnalytics(string matchId, string modeName, int playerScore, int botScore)
        {
            if (!IsFirebaseReady) return;
            try
            {
                string outcome = playerScore > botScore ? "win" : (playerScore < botScore ? "loss" : "incomplete");
                FirebaseAnalytics.LogEvent(
                    "match_end",
                    new Parameter("match_id", matchId ?? ""),
                    new Parameter("match_mode", modeName ?? ""),
                    new Parameter("player_score", playerScore),
                    new Parameter("bot_score", botScore),
                    new Parameter("outcome", outcome));
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[FirebaseTelemetry] LogMatchEndAnalytics warning: " + ex.Message);
            }
        }
    }
}
#endif

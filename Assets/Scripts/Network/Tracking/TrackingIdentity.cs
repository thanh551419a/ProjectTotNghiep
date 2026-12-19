#if UNITY_5_3_OR_NEWER
using System;
using Network.PveLog;
using TrackingLogSDK;
using UnityEngine;

namespace Network.Tracking
{
    /// <summary>
    /// Unified User Identity coordinator across Company TrackingLogSDK 1.4.1 and Private VPS AI logs:
    /// Priority:
    ///   1. Company-provided User ID (from telemetry.env COMPANY_USER_ID or SetCompanyUserId before session start)
    ///   2. TrackingLogSDK 1.4.1 anonymous ID (TrackingLog.Engine?.Metadata?.UserId -> "player_<8hex>")
    ///   3. Sanitized local fallback ID ("player_" + 8 hex persisted in PlayerPrefs)
    /// Guarantees match-scoped immutability: once a match begins, LockedMatchUserId stays fixed until End flushes.
    /// </summary>
    public static class TrackingIdentity
    {
        public const string SdkAnonymousPrefsKey = "TrackingLog_AnonymousUserId";
        private const string FallbackPrefsKey = "Spike_Tracking_FallbackUserId";

        private static string companyUserIdOverride = "";
        private static string lockedMatchUserId = "";

        public static string LockedMatchUserId => lockedMatchUserId;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            companyUserIdOverride = "";
            lockedMatchUserId = "";
        }

        /// <summary>
        /// Pre-seeds an official company user ID before TrackingLog.Initialize() runs so that
        /// AutoStartSession emits session_track ("start") with the authoritative ID immediately.
        /// </summary>
        public static void PreSeedCompanyUserIdIfProvided(string companyUserId)
        {
            if (string.IsNullOrWhiteSpace(companyUserId)) return;

            companyUserIdOverride = PveLogServerConfig.SanitizeIdentifier(companyUserId.Trim(), "usr");
            PlayerPrefs.SetString(SdkAnonymousPrefsKey, companyUserIdOverride);
            PlayerPrefs.Save();

            if (TrackingLog.IsInitialized)
            {
                TrackingLog.SetUserId(companyUserIdOverride);
            }
        }

        public static string CurrentUserId
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(companyUserIdOverride))
                {
                    return companyUserIdOverride;
                }

                string sdkUid = TrackingLog.Engine?.Metadata?.UserId;
                if (!string.IsNullOrWhiteSpace(sdkUid))
                {
                    return PveLogServerConfig.SanitizeIdentifier(sdkUid, "player");
                }

                string prefsSdkUid = PlayerPrefs.GetString(SdkAnonymousPrefsKey, "");
                if (!string.IsNullOrWhiteSpace(prefsSdkUid))
                {
                    return PveLogServerConfig.SanitizeIdentifier(prefsSdkUid, "player");
                }

                string fallback = PlayerPrefs.GetString(FallbackPrefsKey, "");
                if (string.IsNullOrWhiteSpace(fallback))
                {
                    fallback = "player_" + Guid.NewGuid().ToString("N").Substring(0, 8);
                    PlayerPrefs.SetString(FallbackPrefsKey, fallback);
                    PlayerPrefs.Save();
                }
                return PveLogServerConfig.SanitizeIdentifier(fallback, "player");
            }
        }

        public static string LockUserIdForActiveMatch()
        {
            lockedMatchUserId = CurrentUserId;
            return lockedMatchUserId;
        }

        public static string GetMatchUserIdOrCurrent()
        {
            return !string.IsNullOrWhiteSpace(lockedMatchUserId) ? lockedMatchUserId : CurrentUserId;
        }

        public static void ReleaseMatchUserIdLock()
        {
            lockedMatchUserId = "";
        }
    }
}
#endif

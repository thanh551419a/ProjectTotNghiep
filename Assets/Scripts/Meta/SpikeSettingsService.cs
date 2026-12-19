using System;
using System.IO;
using System.Text;
using Native;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Spike.Meta
{
    [Serializable]
    public sealed class SpikeSettingsData
    {
        public const int CurrentSettingsVersion = 1;

        public int version = CurrentSettingsVersion;
        public bool bgmMuted = false;
        public bool sfxMuted = false;
        public float bgmVolume = 0.80f;
        public float sfxVolume = 0.85f;
        public bool useTouchControls = true;
        public bool enableSpikeAssist = true;
        public bool enableHaptics = true;
        public string languageCode = SpikeSettingsService.LangEn;

        public float EffectiveBgmVolume => bgmMuted ? 0f : Mathf.Clamp01(bgmVolume);
        public float EffectiveSfxVolume => sfxMuted ? 0f : Mathf.Clamp01(sfxVolume);

        public SpikeSettingsData Clone()
        {
            return new SpikeSettingsData
            {
                version = version,
                bgmMuted = bgmMuted,
                sfxMuted = sfxMuted,
                bgmVolume = bgmVolume,
                sfxVolume = sfxVolume,
                useTouchControls = useTouchControls,
                enableSpikeAssist = enableSpikeAssist,
                enableHaptics = enableHaptics,
                languageCode = languageCode
            };
        }

        public void Sanitize()
        {
            if (version <= 0)
            {
                version = CurrentSettingsVersion;
            }

            bgmVolume = Mathf.Clamp01(float.IsNaN(bgmVolume) ? 0.80f : bgmVolume);
            sfxVolume = Mathf.Clamp01(float.IsNaN(sfxVolume) ? 0.85f : sfxVolume);
            languageCode = SpikeSettingsService.NormalizeLanguageCode(languageCode);
        }
    }

    public sealed class SpikeSettingsService
    {
        public const string SettingsFileName = "settings_config.json";
        public const string LegacyPlayerSaveFileName = "player_data.json";
        public const string LangVi = "vi";
        public const string LangEn = "en";

        public static string NormalizeLanguageCode(string rawCode)
        {
            if (!string.IsNullOrWhiteSpace(rawCode))
            {
                string trimmed = rawCode.Trim();
                if (trimmed.StartsWith(LangVi, StringComparison.OrdinalIgnoreCase))
                {
                    return LangVi;
                }
                if (trimmed.StartsWith(LangEn, StringComparison.OrdinalIgnoreCase))
                {
                    return LangEn;
                }
            }

            return LangEn;
        }

        private static SpikeSettingsService sharedInstance;

        public static SpikeSettingsService Instance
        {
            get
            {
                if (sharedInstance == null)
                {
                    sharedInstance = new SpikeSettingsService();
                    sharedInstance.EnsureInitialized();
                    sharedInstance.ApplyNativeSpikeAssist();
                }

                return sharedInstance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticSingleton()
        {
            SceneManager.sceneLoaded -= OnRuntimeSceneLoaded;
            sharedInstance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void ApplySavedSpikeAssistAfterSceneLoad()
        {
            SceneManager.sceneLoaded -= OnRuntimeSceneLoaded;
            SceneManager.sceneLoaded += OnRuntimeSceneLoaded;
            Instance.ApplyNativeSpikeAssist();
        }

        private static void OnRuntimeSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Instance.ApplyNativeSpikeAssist();
        }

        private readonly string customSavePath;
        private readonly SpikeSettingsData injectedSeed;
        private readonly bool persistToDisk;
        private SpikeSettingsData settingsData;
        private SpikeSettingsData qaOverrideData;
        private bool isQaOverrideActive;
        private bool initialized;
        private bool isInitializing;

        public event Action<SpikeSettingsData> OnSettingsChanged;
        public event Action<string> OnLanguageChanged;

        public string SaveFilePath => !string.IsNullOrEmpty(customSavePath)
            ? customSavePath
            : Path.Combine(Application.persistentDataPath, SettingsFileName);

        public bool IsQaOverrideActive => isQaOverrideActive;

        public SpikeSettingsData Current
        {
            get
            {
                EnsureInitialized();
                return isQaOverrideActive && qaOverrideData != null ? qaOverrideData : settingsData;
            }
        }

        public SpikeSettingsData UserSettings
        {
            get
            {
                EnsureInitialized();
                return settingsData;
            }
        }

        public string CurrentLanguageCode
        {
            get
            {
                SpikeSettingsData active = Current;
                return NormalizeLanguageCode(active != null ? active.languageCode : LangEn);
            }
        }

        public bool IsEnglish => string.Equals(CurrentLanguageCode, LangEn, StringComparison.OrdinalIgnoreCase);

        public bool IsVietnamese => !IsEnglish;

        public SpikeSettingsService()
        {
            persistToDisk = true;
        }

        public SpikeSettingsService(string customSavePath, SpikeSettingsData initialSeed = null, bool enableDiskPersistence = true)
        {
            this.customSavePath = customSavePath;
            injectedSeed = initialSeed != null ? initialSeed.Clone() : null;
            persistToDisk = enableDiskPersistence;
            EnsureInitialized();
        }

        public void EnsureInitialized()
        {
            if ((initialized && settingsData != null) || isInitializing)
            {
                return;
            }

            isInitializing = true;
            try
            {
                bool canAccessDisk = persistToDisk || !string.IsNullOrEmpty(customSavePath);
                if (canAccessDisk)
                {
                    SpikeSettingsData loaded = TryReadSettingsFromDisk(SaveFilePath, persistToDisk);
                    if (loaded != null)
                    {
                        settingsData = loaded;
                        initialized = true;
                        return;
                    }
                }

                SpikeSettingsData seed = injectedSeed != null
                    ? injectedSeed.Clone()
                    : ReadStreamingAssetsSeedOrDefault();
                seed.Sanitize();

                if (canAccessDisk)
                {
                    TryMigrateLegacyPlayerSave(seed);
                }

                seed.Sanitize();
                settingsData = seed;
                initialized = true;

                if (persistToDisk)
                {
                    WriteSettingsToDisk();
                }
            }
            finally
            {
                isInitializing = false;
                if (initialized && settingsData != null)
                {
                    SyncNativeSpikeAssistIfPrimary();
                }
            }
        }

        public void ApplyNativeSpikeAssist()
        {
            SpikeSettingsData active = isQaOverrideActive && qaOverrideData != null ? qaOverrideData : settingsData;
            if (active != null)
            {
                SpikeNativeBridge.SetSpikeAssistEnabled(active.enableSpikeAssist);
            }
        }

        private void SyncNativeSpikeAssistIfPrimary()
        {
            if (ReferenceEquals(this, sharedInstance) || (sharedInstance == null && string.IsNullOrEmpty(customSavePath)))
            {
                ApplyNativeSpikeAssist();
            }
        }

        public void SetBgmMuted(bool muted, bool autoSave = true)
        {
            EnsureInitialized();
            settingsData.bgmMuted = muted;
            settingsData.Sanitize();
            if (autoSave)
            {
                WriteSettingsToDisk();
            }

            NotifySettingsChanged();
        }

        public bool ToggleBgmMuted(bool autoSave = true)
        {
            EnsureInitialized();
            bool nextMuted = !settingsData.bgmMuted;
            SetBgmMuted(nextMuted, autoSave);
            return nextMuted;
        }

        public void SetSfxMuted(bool muted, bool autoSave = true)
        {
            EnsureInitialized();
            settingsData.sfxMuted = muted;
            settingsData.Sanitize();
            if (autoSave)
            {
                WriteSettingsToDisk();
            }

            NotifySettingsChanged();
        }

        public bool ToggleSfxMuted(bool autoSave = true)
        {
            EnsureInitialized();
            bool nextMuted = !settingsData.sfxMuted;
            SetSfxMuted(nextMuted, autoSave);
            return nextMuted;
        }

        public void SetBgmVolume(float volume01, bool autoUnmuteIfPositive = false, bool autoSave = true)
        {
            EnsureInitialized();
            float clamped = Mathf.Clamp01(float.IsNaN(volume01) ? 0f : volume01);
            settingsData.bgmVolume = clamped;
            if (autoUnmuteIfPositive && clamped > 0f && settingsData.bgmMuted)
            {
                settingsData.bgmMuted = false;
            }

            settingsData.Sanitize();
            if (autoSave)
            {
                WriteSettingsToDisk();
            }

            NotifySettingsChanged();
        }

        public void SetSfxVolume(float volume01, bool autoUnmuteIfPositive = false, bool autoSave = true)
        {
            EnsureInitialized();
            float clamped = Mathf.Clamp01(float.IsNaN(volume01) ? 0f : volume01);
            settingsData.sfxVolume = clamped;
            if (autoUnmuteIfPositive && clamped > 0f && settingsData.sfxMuted)
            {
                settingsData.sfxMuted = false;
            }

            settingsData.Sanitize();
            if (autoSave)
            {
                WriteSettingsToDisk();
            }

            NotifySettingsChanged();
        }

        public void SetUseTouchControls(bool useTouch, bool autoSave = true)
        {
            EnsureInitialized();
            settingsData.useTouchControls = useTouch;
            settingsData.Sanitize();
            if (autoSave)
            {
                WriteSettingsToDisk();
            }

            NotifySettingsChanged();
        }

        public void SetSpikeAssistEnabled(bool enabled, bool autoSave = true)
        {
            EnsureInitialized();
            settingsData.enableSpikeAssist = enabled;
            settingsData.Sanitize();
            if (autoSave)
            {
                WriteSettingsToDisk();
            }

            SyncNativeSpikeAssistIfPrimary();
            NotifySettingsChanged();
        }

        public void SetLanguage(string languageCode, bool autoSave = true)
        {
            EnsureInitialized();
            string normalized = NormalizeLanguageCode(languageCode);
            settingsData.languageCode = normalized;
            settingsData.Sanitize();
            if (isQaOverrideActive && qaOverrideData != null)
            {
                qaOverrideData.languageCode = normalized;
            }
            if (autoSave)
            {
                WriteSettingsToDisk();
            }

            OnLanguageChanged?.Invoke(CurrentLanguageCode);
            NotifySettingsChanged();
        }

        public void ToggleLanguage(bool autoSave = true)
        {
            EnsureInitialized();
            SetLanguage(IsEnglish ? LangVi : LangEn, autoSave);
        }

        public void UpdateAll(bool bgmMuted, bool sfxMuted, float bgmVolume01, float sfxVolume01, bool useTouchControls, bool autoSave = true)
        {
            EnsureInitialized();
            UpdateAll(bgmMuted, sfxMuted, bgmVolume01, sfxVolume01, useTouchControls, settingsData.enableSpikeAssist, settingsData.languageCode, autoSave);
        }

        public void UpdateAll(
            bool bgmMuted,
            bool sfxMuted,
            float bgmVolume01,
            float sfxVolume01,
            bool useTouchControls,
            bool enableSpikeAssist,
            bool autoSave = true)
        {
            EnsureInitialized();
            UpdateAll(bgmMuted, sfxMuted, bgmVolume01, sfxVolume01, useTouchControls, enableSpikeAssist, settingsData.languageCode, autoSave);
        }

        public void UpdateAll(
            bool bgmMuted,
            bool sfxMuted,
            float bgmVolume01,
            float sfxVolume01,
            bool useTouchControls,
            bool enableSpikeAssist,
            string languageCode,
            bool autoSave = true)
        {
            EnsureInitialized();
            string prevLang = CurrentLanguageCode;
            string normalizedLang = NormalizeLanguageCode(languageCode);
            settingsData.bgmMuted = bgmMuted;
            settingsData.sfxMuted = sfxMuted;
            settingsData.bgmVolume = Mathf.Clamp01(float.IsNaN(bgmVolume01) ? 0f : bgmVolume01);
            settingsData.sfxVolume = Mathf.Clamp01(float.IsNaN(sfxVolume01) ? 0f : sfxVolume01);
            settingsData.useTouchControls = useTouchControls;
            settingsData.enableSpikeAssist = enableSpikeAssist;
            settingsData.languageCode = normalizedLang;
            settingsData.Sanitize();
            if (isQaOverrideActive && qaOverrideData != null)
            {
                qaOverrideData.languageCode = normalizedLang;
            }
            if (autoSave)
            {
                WriteSettingsToDisk();
            }

            SyncNativeSpikeAssistIfPrimary();
            if (!string.Equals(prevLang, CurrentLanguageCode, StringComparison.OrdinalIgnoreCase))
            {
                OnLanguageChanged?.Invoke(CurrentLanguageCode);
            }
            NotifySettingsChanged();
        }

        public void Save()
        {
            EnsureInitialized();
            settingsData.Sanitize();
            WriteSettingsToDisk();
        }

        public void ReloadFromDisk()
        {
            EnsureInitialized();
            string prevLang = CurrentLanguageCode;
            bool canAccessDisk = persistToDisk || !string.IsNullOrEmpty(customSavePath);
            if (canAccessDisk)
            {
                SpikeSettingsData loaded = TryReadSettingsFromDisk(SaveFilePath, persistToDisk);
                if (loaded != null)
                {
                    settingsData = loaded;
                }
            }

            SyncNativeSpikeAssistIfPrimary();
            if (!string.Equals(prevLang, CurrentLanguageCode, StringComparison.OrdinalIgnoreCase))
            {
                OnLanguageChanged?.Invoke(CurrentLanguageCode);
            }
            NotifySettingsChanged();
        }

        public void PushTemporaryQaOverride(SpikeSettingsData qaSettings = null)
        {
            EnsureInitialized();
            string prevLang = CurrentLanguageCode;
            if (qaSettings != null)
            {
                qaOverrideData = qaSettings.Clone();
                qaOverrideData.Sanitize();
            }
            else
            {
                qaOverrideData = new SpikeSettingsData
                {
                    version = SpikeSettingsData.CurrentSettingsVersion,
                    bgmMuted = false,
                    sfxMuted = false,
                    bgmVolume = 0.80f,
                    sfxVolume = 1.00f,
                    useTouchControls = settingsData != null ? settingsData.useTouchControls : true,
                    enableSpikeAssist = settingsData != null ? settingsData.enableSpikeAssist : true,
                    languageCode = settingsData != null ? NormalizeLanguageCode(settingsData.languageCode) : LangEn
                };
            }

            isQaOverrideActive = true;
            SyncNativeSpikeAssistIfPrimary();
            if (!string.Equals(prevLang, CurrentLanguageCode, StringComparison.OrdinalIgnoreCase))
            {
                OnLanguageChanged?.Invoke(CurrentLanguageCode);
            }
            NotifySettingsChanged();
        }

        public void PopTemporaryQaOverride()
        {
            EnsureInitialized();
            string prevLang = CurrentLanguageCode;
            isQaOverrideActive = false;
            qaOverrideData = null;
            SyncNativeSpikeAssistIfPrimary();
            if (!string.Equals(prevLang, CurrentLanguageCode, StringComparison.OrdinalIgnoreCase))
            {
                OnLanguageChanged?.Invoke(CurrentLanguageCode);
            }
            NotifySettingsChanged();
        }

        private void NotifySettingsChanged()
        {
            OnSettingsChanged?.Invoke(Current);
        }

        private void WriteSettingsToDisk()
        {
            if (!persistToDisk || settingsData == null)
            {
                return;
            }

            try
            {
                string path = SaveFilePath;
                if (string.IsNullOrEmpty(path))
                {
                    return;
                }

                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string json = JsonUtility.ToJson(settingsData, prettyPrint: true);
                string tmpPath = path + ".tmp";
                string bakPath = path + ".bak";

                File.WriteAllText(tmpPath, json, Encoding.UTF8);
                if (File.Exists(path) && new FileInfo(path).Length > 0)
                {
                    File.Copy(path, bakPath, overwrite: true);
                }
                File.Copy(tmpPath, path, overwrite: true);
                File.Delete(tmpPath);
                if (!File.Exists(bakPath))
                {
                    File.Copy(path, bakPath, overwrite: true);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[SpikeSettingsService] Failed to write settings_config.json: " + ex.Message);
            }
        }

        private static SpikeSettingsData TryReadSettingsFromDisk(string filePath, bool allowRepairWrite = false)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            {
                return null;
            }

            if (TryParseSettingsFile(filePath, out SpikeSettingsData primaryParsed))
            {
                primaryParsed.Sanitize();
                return primaryParsed;
            }

            PreserveCorruptSettingsFile(filePath);

            string bakPath = filePath + ".bak";
            if (File.Exists(bakPath) && TryParseSettingsFile(bakPath, out SpikeSettingsData bakParsed))
            {
                bakParsed.Sanitize();
                Debug.LogWarning("[SpikeSettingsService] Recovered settings_config.json from .bak backup.");
                if (allowRepairWrite)
                {
                    try
                    {
                        File.Copy(bakPath, filePath, overwrite: true);
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning("[SpikeSettingsService] Failed to restore primary settings_config.json from .bak: " + ex.Message);
                    }
                }
                return bakParsed;
            }

            return null;
        }

        private static bool TryParseSettingsFile(string filePath, out SpikeSettingsData parsed)
        {
            parsed = null;
            try
            {
                string json = File.ReadAllText(filePath, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(json))
                {
                    return false;
                }

                string trimmed = json.TrimStart('\uFEFF', ' ', '\t', '\r', '\n');
                if (!trimmed.StartsWith("{", StringComparison.Ordinal))
                {
                    return false;
                }

                parsed = JsonUtility.FromJson<SpikeSettingsData>(json);
                if (parsed == null)
                {
                    return false;
                }
                if (json.IndexOf("\"enableSpikeAssist\"", StringComparison.Ordinal) < 0)
                {
                    parsed.enableSpikeAssist = true;
                }
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[SpikeSettingsService] Failed to read settings file '" + filePath + "': " + ex.Message);
                parsed = null;
                return false;
            }
        }

        private static void PreserveCorruptSettingsFile(string filePath)
        {
            try
            {
                if (File.Exists(filePath))
                {
                    string corruptPath = filePath + ".corrupt";
                    File.Copy(filePath, corruptPath, overwrite: true);
                    File.Delete(filePath);
                    Debug.LogWarning("[SpikeSettingsService] Preserved corrupted settings_config.json as " + corruptPath);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[SpikeSettingsService] Failed to preserve corrupted settings_config.json: " + ex.Message);
            }
        }

        private static SpikeSettingsData ReadStreamingAssetsSeedOrDefault()
        {
            try
            {
                string streamingDir = Application.streamingAssetsPath;
                if (!string.IsNullOrEmpty(streamingDir) && !streamingDir.Contains("://") && !streamingDir.Contains(":///"))
                {
                    string seedPath = Path.Combine(streamingDir, SettingsFileName);
                    if (File.Exists(seedPath))
                    {
                        string json = File.ReadAllText(seedPath, Encoding.UTF8);
                        if (!string.IsNullOrWhiteSpace(json))
                        {
                            SpikeSettingsData parsed = JsonUtility.FromJson<SpikeSettingsData>(json);
                            if (parsed != null)
                            {
                                if (json.IndexOf("\"enableSpikeAssist\"", StringComparison.Ordinal) < 0)
                                {
                                    parsed.enableSpikeAssist = true;
                                }
                                parsed.Sanitize();
                                return parsed;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[SpikeSettingsService] Failed to read StreamingAssets/settings_config.json: " + ex.Message);
            }

            SpikeSettingsData fallback = new SpikeSettingsData();
            fallback.Sanitize();
            return fallback;
        }

        private void TryMigrateLegacyPlayerSave(SpikeSettingsData targetSeed)
        {
            if (targetSeed == null)
            {
                return;
            }

            try
            {
                string saveDir = !string.IsNullOrEmpty(customSavePath)
                    ? Path.GetDirectoryName(customSavePath)
                    : Application.persistentDataPath;
                if (string.IsNullOrEmpty(saveDir))
                {
                    return;
                }

                string legacyPath = Path.Combine(saveDir, LegacyPlayerSaveFileName);
                if (!File.Exists(legacyPath))
                {
                    return;
                }

                string legacyJson = File.ReadAllText(legacyPath, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(legacyJson))
                {
                    return;
                }

                PlayerSaveData legacySave = JsonUtility.FromJson<PlayerSaveData>(legacyJson);
                if (legacySave == null)
                {
                    return;
                }

                targetSeed.bgmVolume = Mathf.Clamp01(float.IsNaN(legacySave.bgmVolume) ? targetSeed.bgmVolume : legacySave.bgmVolume);
                targetSeed.sfxVolume = Mathf.Clamp01(float.IsNaN(legacySave.sfxVolume) ? targetSeed.sfxVolume : legacySave.sfxVolume);
                targetSeed.useTouchControls = legacySave.useTouchControls;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[SpikeSettingsService] Failed to migrate legacy player_data.json settings: " + ex.Message);
            }
        }
    }
}

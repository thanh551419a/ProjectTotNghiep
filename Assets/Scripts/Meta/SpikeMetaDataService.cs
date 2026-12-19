using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using Spike.UI.Meta;

namespace Spike.Meta
{
    public sealed class SpikeMetaDataService
    {
        public const string BaseDataFileName = "base_data.json";
        public const string BaseDataResourcePath = "MetaData/base_data";
        public const string PlayerSaveFileName = "player_data.json";
        public const string DefaultStarterEquippedId = "char_k_tanaka";
        public const string DefaultStarterSecondaryId = "char_m_sato";
        public const int NewPlayerStarterGold = 1000;
        public const int NewPlayerStarterUpgradeExp = 1000;
        public const int NewPlayerStarterDiamonds = 100;
        public const int DailyGiftDiamondsReward = 1000;
        public const int DailyGiftGoldReward = 10000;
        public const int DailyGiftUpgradeExpReward = 10000;
        public const int DailyGiftResetCycleDays = 30;
        public const string LastRecieveGiftPrefsKey = "last_Recieve_Gift";
        public const int UpgradeStepPoints = 10;
        public const int GlobalMaxUpgradeAttributeCap = 250;
        public const int StoneFusionCostPerUnit = 3;

        private static SpikeMetaDataService sharedInstance;

        public static bool HasInstance => sharedInstance != null;

        public static SpikeMetaDataService Instance
        {
            get
            {
                if (sharedInstance == null)
                {
                    sharedInstance = new SpikeMetaDataService();
                    sharedInstance.EnsureInitialized();
                }
                return sharedInstance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticSingleton()
        {
            sharedInstance = null;
        }

        private BaseDataRoot baseData;
        private PlayerSaveData playerData;
        private readonly string customSavePath;
        private readonly bool persistToDisk;
        private System.Random rng;
        private bool initialized;
        private bool isInitializing;

        public event Action OnPlayerDataChanged;

        public BaseDataRoot BaseData
        {
            get
            {
                EnsureInitialized();
                return baseData;
            }
        }

        public PlayerSaveData PlayerData
        {
            get
            {
                EnsureInitialized();
                return playerData;
            }
        }

        public PlayerSaveData CurrentSave => PlayerData;

        public string SaveFilePath => !string.IsNullOrEmpty(customSavePath)
            ? customSavePath
            : Path.Combine(Application.persistentDataPath, PlayerSaveFileName);

        public SpikeMetaDataService()
        {
            persistToDisk = true;
            rng = new System.Random();
        }

        public SpikeMetaDataService(BaseDataRoot injectedBaseData, string saveFilePath = null, bool enableDiskPersistence = false, int? randomSeed = null)
        {
            baseData = injectedBaseData;
            customSavePath = saveFilePath;
            persistToDisk = enableDiskPersistence;
            rng = randomSeed.HasValue ? new System.Random(randomSeed.Value) : new System.Random();
            if (baseData != null)
            {
                LoadOrCreatePlayerData();
                initialized = true;
            }
        }

        public void SetRandomSeed(int seed)
        {
            rng = new System.Random(seed);
        }

        public void EnsureInitialized()
        {
            if ((initialized && baseData != null && playerData != null) || isInitializing) return;

            isInitializing = true;
            try
            {
                if (baseData == null)
                {
                    string json = ReadStreamingAssetBaseDataSync();
                    baseData = !string.IsNullOrWhiteSpace(json)
                        ? JsonUtility.FromJson<BaseDataRoot>(json)
                        : null;
                    if (baseData == null || baseData.stages == null || baseData.stages.Count == 0)
                    {
                        TextAsset fallbackTa = Resources.Load<TextAsset>(BaseDataResourcePath);
                        if (fallbackTa != null && !string.IsNullOrWhiteSpace(fallbackTa.text))
                        {
                            BaseDataRoot resourceRoot = JsonUtility.FromJson<BaseDataRoot>(fallbackTa.text);
                            if (resourceRoot != null)
                            {
                                baseData = resourceRoot;
                            }
                        }
                    }
                    if (baseData == null) baseData = new BaseDataRoot();
                }

                LoadOrCreatePlayerData();
                initialized = true;
            }
            finally
            {
                isInitializing = false;
            }
        }

        public IEnumerator InitializeAsync(Action onCompleted = null)
        {
            if (initialized && baseData != null && playerData != null)
            {
                onCompleted?.Invoke();
                yield break;
            }

            string streamingPath = Path.Combine(Application.streamingAssetsPath, BaseDataFileName);
            if (streamingPath.Contains("://") || streamingPath.Contains(":///"))
            {
                using (UnityWebRequest request = UnityWebRequest.Get(streamingPath))
                {
                    yield return request.SendWebRequest();
                    if (request.result == UnityWebRequest.Result.Success && !string.IsNullOrWhiteSpace(request.downloadHandler.text))
                    {
                        baseData = JsonUtility.FromJson<BaseDataRoot>(request.downloadHandler.text);
                    }
                }
            }

            EnsureInitialized();
            onCompleted?.Invoke();
        }

        private static string ReadStreamingAssetBaseDataSync()
        {
            try
            {
                string streamingPath = Path.Combine(Application.streamingAssetsPath, BaseDataFileName);
                if (!string.IsNullOrEmpty(streamingPath) &&
                    !streamingPath.Contains("://") &&
                    !streamingPath.Contains(":///") &&
                    File.Exists(streamingPath))
                {
                    string diskJson = File.ReadAllText(streamingPath, Encoding.UTF8);
                    if (!string.IsNullOrWhiteSpace(diskJson))
                    {
                        return diskJson;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[SpikeMetaDataService] Direct StreamingAssets read failed: " + ex.Message);
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var act = up.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    if (act != null)
                    {
                        using (var am = act.Call<AndroidJavaObject>("getAssets"))
                        {
                            if (am != null)
                            {
                                using (var stream = am.Call<AndroidJavaObject>("open", BaseDataFileName))
                                using (var isr = new AndroidJavaObject("java.io.InputStreamReader", stream, "UTF-8"))
                                using (var br = new AndroidJavaObject("java.io.BufferedReader", isr))
                                {
                                    var sb = new StringBuilder(32768);
                                    while (true)
                                    {
                                        string line = br.Call<string>("readLine");
                                        if (line == null) break;
                                        sb.AppendLine(line);
                                    }
                                    string apkJson = sb.ToString();
                                    if (!string.IsNullOrWhiteSpace(apkJson))
                                    {
                                        return apkJson;
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[SpikeMetaDataService] Android AssetManager read failed, falling back to Resources: " + ex.Message);
            }
#endif

            TextAsset ta = Resources.Load<TextAsset>(BaseDataResourcePath);
            if (ta != null && !string.IsNullOrWhiteSpace(ta.text))
            {
                return ta.text;
            }

            return string.Empty;
        }

        private void LoadOrCreatePlayerData()
        {
            string path = SaveFilePath;
            bool recoveredFromBackup = false;

            if (persistToDisk && File.Exists(path))
            {
                if (!TryParsePlayerSaveFile(path, out playerData))
                {
                    PreserveCorruptSaveFile(path);
                    string bakPath = path + ".bak";
                    if (File.Exists(bakPath) && TryParsePlayerSaveFile(bakPath, out playerData))
                    {
                        recoveredFromBackup = true;
                        Debug.LogWarning("[SpikeMetaDataService] Recovered player_data.json from .bak backup.");
                    }
                }
            }

            if (playerData == null)
            {
                playerData = BuildDefaultNewPlayerSave();
                initialized = true;
                WritePlayerDataToDisk();
                OnPlayerDataChanged?.Invoke();
            }
            else
            {
                bool migrated = playerData.saveVersion < PlayerSaveData.CurrentSaveVersion;
                bool recoveredEscrow = RecoverStrandedPvpEscrowOnStartup(playerData);
                bool stageProgressMutated = SanitizeLoadedPlayerData(playerData);
                initialized = true;
                if ((migrated || recoveredFromBackup || recoveredEscrow || stageProgressMutated) && persistToDisk)
                {
                    WritePlayerDataToDisk();
                    OnPlayerDataChanged?.Invoke();
                }
            }
        }

        private static bool TryParsePlayerSaveFile(string filePath, out PlayerSaveData parsed)
        {
            parsed = null;
            try
            {
                string raw = File.ReadAllText(filePath, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(raw))
                {
                    return false;
                }

                string trimmed = raw.TrimStart('\uFEFF', ' ', '\t', '\r', '\n');
                if (!trimmed.StartsWith("{", StringComparison.Ordinal))
                {
                    return false;
                }

                parsed = JsonUtility.FromJson<PlayerSaveData>(raw);
                return parsed != null;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[SpikeMetaDataService] Failed to parse save file '" + filePath + "': " + ex.Message);
                parsed = null;
                return false;
            }
        }

        private static void PreserveCorruptSaveFile(string filePath)
        {
            try
            {
                if (File.Exists(filePath))
                {
                    string corruptPath = filePath + ".corrupt";
                    File.Copy(filePath, corruptPath, overwrite: true);
                    File.Delete(filePath);
                    Debug.LogWarning("[SpikeMetaDataService] Preserved corrupted player_data.json as " + corruptPath);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[SpikeMetaDataService] Failed to preserve corrupted player_data.json: " + ex.Message);
            }
        }

        private bool RecoverStrandedPvpEscrowOnStartup(PlayerSaveData save)
        {
            if (save == null || save.activePvpEscrowDiamonds <= 0 || SpikeMetaSession.IsMetaMatchActive)
            {
                return false;
            }

            int maxStake = baseData?.matchRules != null && baseData.matchRules.pvpMaxStake > 0
                ? baseData.matchRules.pvpMaxStake
                : 10;
            int recoveredDiamonds = Mathf.Clamp(save.activePvpEscrowDiamonds, 0, maxStake);
            save.diamonds = Mathf.Max(0, save.diamonds) + recoveredDiamonds;
            save.activePvpEscrowDiamonds = 0;
            Debug.LogWarning($"[SpikeMetaDataService] Recovered stranded PvP escrow ({recoveredDiamonds} Diamonds) on startup load.");
            return true;
        }

        public PlayerSaveData BuildDefaultNewPlayerSave()
        {
            var fresh = new PlayerSaveData
            {
                saveVersion = PlayerSaveData.CurrentSaveVersion,
                accountLevel = 1,
                accountExp = 0,
                gold = NewPlayerStarterGold,
                upgradeExp = NewPlayerStarterUpgradeExp,
                diamonds = NewPlayerStarterDiamonds,
                bgmVolume = 0.80f,
                sfxVolume = 0.85f,
                useTouchControls = true,
                hasCompletedTutorial = false,
                activePvpEscrowDiamonds = 0,
                ownedCharacters = new List<OwnedCharacterData>(),
                breakthroughMaterials = new List<BreakthroughMaterialEntry>(),
                stageProgress = new List<StageProgressData>()
            };

            CharacterBaseData primaryStarter = baseData.GetCharacter(DefaultStarterEquippedId);
            CharacterBaseData secondaryStarter = baseData.GetCharacter(DefaultStarterSecondaryId);

            if (primaryStarter == null && baseData.characters != null && baseData.characters.Count > 0)
                primaryStarter = baseData.characters[0];
            if (secondaryStarter == null && baseData.characters != null && baseData.characters.Count > 1)
                secondaryStarter = baseData.characters[1];

            if (primaryStarter != null)
            {
                fresh.ownedCharacters.Add(OwnedCharacterData.CreateFromBase(primaryStarter));
                fresh.equippedCharacterId = primaryStarter.id;
            }

            if (secondaryStarter != null && (primaryStarter == null || secondaryStarter.id != primaryStarter.id))
            {
                fresh.ownedCharacters.Add(OwnedCharacterData.CreateFromBase(secondaryStarter));
            }

            EnsureStageProgressEntries(fresh);
            return fresh;
        }

        private bool SanitizeLoadedPlayerData(PlayerSaveData save)
        {
            return NormalizeLoadedPlayerData(save);
        }

        public bool NormalizeLoadedPlayerData(PlayerSaveData save)
        {
            if (save == null) return false;
            bool isLegacySave = save.saveVersion < PlayerSaveData.CurrentSaveVersion;

            if (save.accountLevel < 1) save.accountLevel = 1;
            if (save.accountExp < 0) save.accountExp = 0;
            if (save.gold < 0) save.gold = 0;
            if (save.upgradeExp < 0) save.upgradeExp = 0;
            if (save.diamonds < 0) save.diamonds = 0;
            if (save.activePvpEscrowDiamonds < 0) save.activePvpEscrowDiamonds = 0;
            save.bgmVolume = Mathf.Clamp01(save.bgmVolume);
            save.sfxVolume = Mathf.Clamp01(save.sfxVolume);
            if (save.ownedCharacters == null) save.ownedCharacters = new List<OwnedCharacterData>();
            if (save.breakthroughMaterials == null) save.breakthroughMaterials = new List<BreakthroughMaterialEntry>();
            if (save.stageProgress == null) save.stageProgress = new List<StageProgressData>();

            if (save.ownedCharacters.Count == 0 && baseData.characters != null && baseData.characters.Count > 0)
            {
                CharacterBaseData fallback = baseData.GetCharacter(DefaultStarterEquippedId) ?? baseData.characters[0];
                save.ownedCharacters.Add(OwnedCharacterData.CreateFromBase(fallback));
            }

            int maxBtTier = baseData?.matchRules != null ? Mathf.Max(0, baseData.matchRules.maxBreakthroughTier) : 5;
            int stepPoints = GetConfiguredStepPoints();

            for (int i = 0; i < save.ownedCharacters.Count; i++)
            {
                OwnedCharacterData owned = save.ownedCharacters[i];
                if (owned == null) continue;

                owned.breakthroughTier = Mathf.Clamp(owned.breakthroughTier, 0, maxBtTier);
                owned.bonusAtkFromBt = Mathf.Max(0, owned.bonusAtkFromBt);
                owned.bonusDefFromBt = Mathf.Max(0, owned.bonusDefFromBt);
                owned.bonusSpdFromBt = Mathf.Max(0, owned.bonusSpdFromBt);
                owned.bonusJmpFromBt = Mathf.Max(0, owned.bonusJmpFromBt);

                CharacterBaseData baseChar = baseData?.GetCharacter(owned.characterId);
                if (baseChar == null)
                {
                    if (owned.level < 1) owned.level = 1;
                    continue;
                }

                int pointCap = GetPerStatPointCap(baseChar);
                int maxPool = GetMaxUpgradePointPool(baseChar);

                int rawSpentAtk = Mathf.Max(0, owned.spentAtkPoints);
                int rawSpentDef = Mathf.Max(0, owned.spentDefPoints);
                int rawSpentSpd = Mathf.Max(0, owned.spentSpdPoints);
                int rawSpentJmp = Mathf.Max(0, owned.spentJmpPoints);

                if (rawSpentAtk == 0 && rawSpentDef == 0 && rawSpentSpd == 0 && rawSpentJmp == 0 &&
                    (owned.level > 1 || isLegacySave))
                {
                    int deltaAtk = Mathf.Max(0, owned.attack - baseChar.baseAttack - owned.bonusAtkFromBt);
                    int deltaDef = Mathf.Max(0, owned.defense - baseChar.baseDefense - owned.bonusDefFromBt);
                    int deltaSpd = Mathf.Max(0, owned.speed - baseChar.baseSpeed - owned.bonusSpdFromBt);
                    int deltaJmp = Mathf.Max(0, owned.jump - baseChar.baseJump - owned.bonusJmpFromBt);

                    // Reset over-cap/over-pool legacy v1 (+1 scheme) prototypes to base + BT, while preserving valid upgraded v1 characters.
                    bool legacyOverCap = isLegacySave && (
                        baseChar.baseAttack + deltaAtk > pointCap ||
                        baseChar.baseDefense + deltaDef > pointCap ||
                        baseChar.baseSpeed + deltaSpd > pointCap ||
                        baseChar.baseJump + deltaJmp > pointCap ||
                        deltaAtk + deltaDef + deltaSpd + deltaJmp > maxPool);

                    if (!legacyOverCap)
                    {
                        rawSpentAtk = deltaAtk;
                        rawSpentDef = deltaDef;
                        rawSpentSpd = deltaSpd;
                        rawSpentJmp = deltaJmp;
                    }
                }

                int spentAtk = FloorToStepMultiple(Mathf.Min(rawSpentAtk, Mathf.Max(0, pointCap - baseChar.baseAttack)), stepPoints);
                int spentDef = FloorToStepMultiple(Mathf.Min(rawSpentDef, Mathf.Max(0, pointCap - baseChar.baseDefense)), stepPoints);
                int spentSpd = FloorToStepMultiple(Mathf.Min(rawSpentSpd, Mathf.Max(0, pointCap - baseChar.baseSpeed)), stepPoints);
                int spentJmp = FloorToStepMultiple(Mathf.Min(rawSpentJmp, Mathf.Max(0, pointCap - baseChar.baseJump)), stepPoints);

                while (spentAtk + spentDef + spentSpd + spentJmp > maxPool)
                {
                    if (spentJmp >= stepPoints) spentJmp -= stepPoints;
                    else if (spentSpd >= stepPoints) spentSpd -= stepPoints;
                    else if (spentDef >= stepPoints) spentDef -= stepPoints;
                    else if (spentAtk >= stepPoints) spentAtk -= stepPoints;
                    else break;
                }

                owned.spentAtkPoints = spentAtk;
                owned.spentDefPoints = spentDef;
                owned.spentSpdPoints = spentSpd;
                owned.spentJmpPoints = spentJmp;

                owned.attack = baseChar.baseAttack + spentAtk + owned.bonusAtkFromBt;
                owned.defense = baseChar.baseDefense + spentDef + owned.bonusDefFromBt;
                owned.speed = baseChar.baseSpeed + spentSpd + owned.bonusSpdFromBt;
                owned.jump = baseChar.baseJump + spentJmp + owned.bonusJmpFromBt;
                owned.level = 1 + (owned.SpentUpgradePoints / stepPoints);
            }

            if (save.FindOwnedCharacter(save.equippedCharacterId) == null && save.ownedCharacters.Count > 0)
            {
                save.equippedCharacterId = save.ownedCharacters[0].characterId;
            }

            save.saveVersion = PlayerSaveData.CurrentSaveVersion;
            bool stageProgressMutated = EnsureStageProgressEntries(save);
            if (isLegacySave && !save.hasCompletedTutorial && save.stageProgress != null)
            {
                for (int i = 0; i < save.stageProgress.Count; i++)
                {
                    StageProgressData sp = save.stageProgress[i];
                    if (sp != null && (sp.clearCount > 0 || sp.bestStars > 0))
                    {
                        save.hasCompletedTutorial = true;
                        break;
                    }
                }
            }
            return stageProgressMutated;
        }

        private int GetConfiguredStepPoints()
        {
            if (baseData?.upgradeCostConfig != null && baseData.upgradeCostConfig.upgradeStepPoints > 0)
                return baseData.upgradeCostConfig.upgradeStepPoints;
            if (baseData?.matchRules != null && baseData.matchRules.upgradeStepPoints > 0)
                return baseData.matchRules.upgradeStepPoints;
            return UpgradeStepPoints;
        }

        private int GetConfiguredGlobalMaxAttributeCap()
        {
            if (baseData?.upgradeCostConfig != null && baseData.upgradeCostConfig.maxUpgradeAttributeCap > 0)
                return Mathf.Min(GlobalMaxUpgradeAttributeCap, baseData.upgradeCostConfig.maxUpgradeAttributeCap);
            if (baseData?.matchRules != null && baseData.matchRules.maxUpgradeAttributeCap > 0)
                return Mathf.Min(GlobalMaxUpgradeAttributeCap, baseData.matchRules.maxUpgradeAttributeCap);
            return GlobalMaxUpgradeAttributeCap;
        }

        private static int FloorToStepMultiple(int value, int step)
        {
            if (value <= 0 || step <= 1) return Mathf.Max(0, value);
            return (value / step) * step;
        }

        private bool EnsureStageProgressEntries(PlayerSaveData save)
        {
            if (save == null || baseData?.stages == null) return false;
            if (save.stageProgress == null)
            {
                save.stageProgress = new List<StageProgressData>();
            }

            bool hasUnlockedNonTutorialStage = false;
            for (int i = 0; i < baseData.stages.Count; i++)
            {
                StageBaseData candidate = baseData.stages[i];
                if (candidate == null || candidate.isTutorialStage) continue;
                StageProgressData existingNonTut = save.FindStageProgress(candidate.id);
                if (existingNonTut != null && (existingNonTut.unlocked || existingNonTut.bestStars > 0 || existingNonTut.clearCount > 0))
                {
                    hasUnlockedNonTutorialStage = true;
                    break;
                }
            }

            bool mutated = false;
            for (int i = 0; i < baseData.stages.Count; i++)
            {
                StageBaseData stage = baseData.stages[i];
                if (stage == null) continue;
                StageProgressData prevProgress = i > 0 && baseData.stages[i - 1] != null
                    ? save.FindStageProgress(baseData.stages[i - 1].id)
                    : null;
                bool previousCleared = prevProgress != null && (prevProgress.bestStars > 0 || prevProgress.clearCount > 0);
                bool unlockPrecedingTutorial = stage.isTutorialStage && hasUnlockedNonTutorialStage;
                StageProgressData progress = save.FindStageProgress(stage.id);
                if (progress == null)
                {
                    save.stageProgress.Add(new StageProgressData
                    {
                        stageId = stage.id,
                        unlocked = i == 0 || previousCleared || unlockPrecedingTutorial,
                        bestStars = 0,
                        threeStarDiamondClaimed = false,
                        clearCount = 0
                    });
                    mutated = true;
                }
                else
                {
                    bool shouldUnlock = i == 0 ||
                                        progress.unlocked ||
                                        previousCleared ||
                                        progress.bestStars > 0 ||
                                        progress.clearCount > 0 ||
                                        unlockPrecedingTutorial;
                    if (shouldUnlock != progress.unlocked)
                    {
                        progress.unlocked = shouldUnlock;
                        mutated = true;
                    }
                }
            }

            return mutated;
        }

        public void SavePlayerData()
        {
            EnsureInitialized();
            WritePlayerDataToDisk();
            OnPlayerDataChanged?.Invoke();
        }

        public void Save() => SavePlayerData();

        private void WritePlayerDataToDisk()
        {
            if (persistToDisk && playerData != null)
            {
                try
                {
                    string path = SaveFilePath;
                    string dir = Path.GetDirectoryName(path);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                        Directory.CreateDirectory(dir);
                    string json = JsonUtility.ToJson(playerData, prettyPrint: true);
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
                    Debug.LogWarning("[SpikeMetaDataService] Failed to write player_data.json: " + ex.Message);
                }
            }
        }

        public void ResetToNewPlayerSave()
        {
            EnsureInitialized();
            SpikeSettingsData preservedSettings = SpikeSettingsService.Instance.Current;
            playerData = BuildDefaultNewPlayerSave();
            if (preservedSettings != null)
            {
                playerData.bgmVolume = Mathf.Clamp01(preservedSettings.bgmVolume);
                playerData.sfxVolume = Mathf.Clamp01(preservedSettings.sfxVolume);
                playerData.useTouchControls = preservedSettings.useTouchControls;
            }
            if (persistToDisk)
            {
                PlayerPrefs.DeleteKey(LastRecieveGiftPrefsKey);
                PlayerPrefs.Save();
                try
                {
                    string bakPath = SaveFilePath + ".bak";
                    if (File.Exists(bakPath)) File.Delete(bakPath);
                }
                catch { }
            }
            SavePlayerData();
        }

        public void UpdateSettings(float bgmVolume, float sfxVolume, bool useTouchControls)
        {
            EnsureInitialized();
            SpikeSettingsData existingSettings = SpikeSettingsService.Instance.UserSettings;
            bool bgmMuted = existingSettings != null && existingSettings.bgmMuted;
            bool sfxMuted = existingSettings != null && existingSettings.sfxMuted;
            UpdateSettings(bgmMuted, sfxMuted, bgmVolume, sfxVolume, useTouchControls);
        }

        public void UpdateSettings(bool bgmMuted, bool sfxMuted, float bgmVolume, float sfxVolume, bool useTouchControls)
        {
            EnsureInitialized();
            SpikeSettingsData existingSettings = SpikeSettingsService.Instance.UserSettings;
            bool enableSpikeAssist = existingSettings == null || existingSettings.enableSpikeAssist;
            UpdateSettings(bgmMuted, sfxMuted, bgmVolume, sfxVolume, useTouchControls, enableSpikeAssist);
        }

        public void UpdateSettings(bool bgmMuted, bool sfxMuted, float bgmVolume, float sfxVolume, bool useTouchControls, bool enableSpikeAssist)
        {
            EnsureInitialized();
            SpikeSettingsData existingSettings = SpikeSettingsService.Instance.UserSettings;
            string languageCode = existingSettings != null ? existingSettings.languageCode : SpikeSettingsService.LangEn;
            UpdateSettings(bgmMuted, sfxMuted, bgmVolume, sfxVolume, useTouchControls, enableSpikeAssist, languageCode);
        }

        public void UpdateSettings(
            bool bgmMuted,
            bool sfxMuted,
            float bgmVolume,
            float sfxVolume,
            bool useTouchControls,
            bool enableSpikeAssist,
            string languageCode)
        {
            EnsureInitialized();
            float clampedBgm = Mathf.Clamp01(bgmVolume);
            float clampedSfx = Mathf.Clamp01(sfxVolume);
            playerData.bgmVolume = clampedBgm;
            playerData.sfxVolume = clampedSfx;
            playerData.useTouchControls = useTouchControls;

            bool saveSettingsToDisk = persistToDisk && string.IsNullOrEmpty(customSavePath);
            SpikeSettingsService.Instance.UpdateAll(
                bgmMuted,
                sfxMuted,
                clampedBgm,
                clampedSfx,
                useTouchControls,
                enableSpikeAssist,
                languageCode,
                autoSave: saveSettingsToDisk);

            SavePlayerData();
        }

        // ==============================================================
        // CHARACTER QUERIES & EQUIP
        // ==============================================================
        public bool IsCharacterOwned(string characterId)
        {
            EnsureInitialized();
            return playerData.FindOwnedCharacter(characterId) != null;
        }

        public OwnedCharacterData GetOwnedCharacter(string characterId)
        {
            EnsureInitialized();
            return playerData.FindOwnedCharacter(characterId);
        }

        public OwnedCharacterData GetEquippedOwnedCharacter()
        {
            EnsureInitialized();
            OwnedCharacterData equipped = playerData.FindOwnedCharacter(playerData.equippedCharacterId);
            if (equipped == null && playerData.ownedCharacters.Count > 0)
            {
                equipped = playerData.ownedCharacters[0];
                playerData.equippedCharacterId = equipped.characterId;
            }
            return equipped;
        }

        public CharacterBaseData GetEquippedBaseCharacter()
        {
            OwnedCharacterData owned = GetEquippedOwnedCharacter();
            return owned != null ? baseData.GetCharacter(owned.characterId) : null;
        }

        public bool TryEquipCharacter(string characterId)
        {
            EnsureInitialized();
            OwnedCharacterData owned = playerData.FindOwnedCharacter(characterId);
            if (owned == null) return false;
            playerData.equippedCharacterId = owned.characterId;
            SavePlayerData();
            Network.Tracking.GameTrackingManager.NotifyCharacterEquip(owned.characterId);
            return true;
        }

        public int GetMaterialCount(string materialKey)
        {
            EnsureInitialized();
            BreakthroughMaterialEntry entry = playerData.FindMaterial(materialKey);
            return entry != null ? Mathf.Max(0, entry.count) : 0;
        }

        public int GetMaterialCountForCharacter(string characterId)
        {
            EnsureInitialized();
            CharacterBaseData baseChar = baseData.GetCharacter(characterId);
            return baseChar != null ? GetMaterialCount(baseChar.MaterialKey) : 0;
        }

        public StageProgressData GetStageProgress(string stageId)
        {
            EnsureInitialized();
            return playerData.FindStageProgress(stageId);
        }

        public int GetAccountExpRequiredForNextLevel()
        {
            EnsureInitialized();
            return GetAccountExpRequiredForLevel(playerData.accountLevel);
        }

        public int GetAccountExpRequiredForLevel(int currentLevel)
        {
            EnsureInitialized();
            MatchRulesConfig rules = baseData.matchRules ?? new MatchRulesConfig();
            return Mathf.Max(100, rules.accountBaseExpPerLevel + Mathf.Max(0, currentLevel - 1) * rules.accountExpGrowthPerLevel);
        }

        public int GetPerStatPointCap(string characterId)
        {
            EnsureInitialized();
            return GetPerStatPointCap(baseData.GetCharacter(characterId));
        }

        public int GetPerStatPointCap(CharacterBaseData baseChar)
        {
            int hardCeiling = GetConfiguredGlobalMaxAttributeCap();
            RarityTierConfig rarityCfg = baseChar != null ? baseData?.GetRarityConfig(baseChar.rarity) : null;
            int rawCap = (baseChar != null && baseChar.customStatCap > 0)
                ? baseChar.customStatCap
                : (rarityCfg != null && rarityCfg.statCap > 0 ? rarityCfg.statCap : hardCeiling);
            return Mathf.Clamp(rawCap, UpgradeStepPoints, hardCeiling);
        }

        public int GetMaxUpgradePointPool(string characterId)
        {
            EnsureInitialized();
            return GetMaxUpgradePointPool(baseData.GetCharacter(characterId));
        }

        public int GetMaxUpgradePointPool(CharacterBaseData baseChar)
        {
            int stepPoints = GetConfiguredStepPoints();
            RarityTierConfig rarityCfg = baseChar != null ? baseData?.GetRarityConfig(baseChar.rarity) : null;
            int rawPool = (baseChar != null && baseChar.customUpgradePointPool > 0)
                ? baseChar.customUpgradePointPool
                : (rarityCfg != null ? Mathf.Max(0, rarityCfg.maxUpgradePointPool) : 0);
            return FloorToStepMultiple(rawPool, stepPoints);
        }

        public void GetCharacterUpgradePoolInfo(
            string characterId,
            out int spentPoints,
            out int remainingPoints,
            out int maxPoolPoints,
            out int perStatPointCap)
        {
            EnsureInitialized();
            CharacterBaseData baseChar = baseData.GetCharacter(characterId);
            maxPoolPoints = GetMaxUpgradePointPool(baseChar);
            perStatPointCap = GetPerStatPointCap(baseChar);

            OwnedCharacterData owned = playerData.FindOwnedCharacter(characterId);
            spentPoints = owned != null ? Mathf.Clamp(owned.SpentUpgradePoints, 0, maxPoolPoints) : 0;
            remainingPoints = Mathf.Max(0, maxPoolPoints - spentPoints);
        }

        public void GetEffectiveStatCaps(string characterId, out int atkCap, out int defCap, out int spdCap, out int jmpCap)
        {
            EnsureInitialized();
            int baseCap = GetPerStatPointCap(characterId);

            OwnedCharacterData owned = playerData.FindOwnedCharacter(characterId);
            if (owned != null)
            {
                atkCap = baseCap + Mathf.Max(0, owned.bonusAtkFromBt);
                defCap = baseCap + Mathf.Max(0, owned.bonusDefFromBt);
                spdCap = baseCap + Mathf.Max(0, owned.bonusSpdFromBt);
                jmpCap = baseCap + Mathf.Max(0, owned.bonusJmpFromBt);
            }
            else
            {
                atkCap = defCap = spdCap = jmpCap = baseCap;
            }
        }

        // ==============================================================
        // GACHA RECRUITMENT (1x OR 10x -> NEW ATHLETE OR "WS - <RARITY>" MATERIAL)
        // ==============================================================
        public int GetTenPullDiamondCost()
        {
            EnsureInitialized();
            return baseData?.matchRules != null && baseData.matchRules.gachaTenPullCostDiamonds > 0
                ? baseData.matchRules.gachaTenPullCostDiamonds
                : 10;
        }

        public RecruitmentOutcome RecruitOne()
        {
            EnsureInitialized();
            MatchRulesConfig rules = baseData.matchRules ?? new MatchRulesConfig();
            int cost = Mathf.Max(1, rules.gachaCostDiamonds);

            if (playerData.diamonds < cost)
            {
                return new RecruitmentOutcome
                {
                    success = false,
                    errorMessage = "Not enough Diamonds.",
                    remainingDiamonds = playerData.diamonds
                };
            }

            CharacterBaseData rolledBase = RollWeightedCharacter();
            if (rolledBase == null)
            {
                return new RecruitmentOutcome
                {
                    success = false,
                    errorMessage = "Character catalog is empty.",
                    remainingDiamonds = playerData.diamonds
                };
            }

            playerData.diamonds -= cost;
            RecruitmentOutcome outcome = ApplyRolledCharacterInMemory(rolledBase, playerData.diamonds);
            SavePlayerData();
            Network.Tracking.GameTrackingManager.NotifyGachaPull(
                1,
                cost,
                outcome.isDuplicate ? 0 : 1,
                outcome.materialAwarded,
                rolledBase.rarity ?? "D-",
                outcome.overflowGoldAwarded,
                outcome.overflowExpAwarded,
                playerData.gold,
                playerData.upgradeExp,
                playerData.diamonds);
            return outcome;
        }

        public BatchRecruitmentOutcome RecruitTen()
        {
            return RecruitBatch(10);
        }

        public BatchRecruitmentOutcome RecruitBatch(int pullCount)
        {
            EnsureInitialized();
            if (pullCount <= 0)
            {
                return new BatchRecruitmentOutcome
                {
                    success = false,
                    errorMessage = "Pull count must be greater than zero.",
                    pullCount = 0,
                    remainingDiamonds = playerData.diamonds
                };
            }

            if (baseData.characters == null || baseData.characters.Count == 0)
            {
                return new BatchRecruitmentOutcome
                {
                    success = false,
                    errorMessage = "Character catalog is empty.",
                    pullCount = pullCount,
                    remainingDiamonds = playerData.diamonds
                };
            }

            MatchRulesConfig rules = baseData.matchRules ?? new MatchRulesConfig();
            int singlePullCost = Mathf.Max(1, rules.gachaCostDiamonds);
            int totalCost = pullCount == 10 ? GetTenPullDiamondCost() : pullCount * singlePullCost;

            if (playerData.diamonds < totalCost)
            {
                return new BatchRecruitmentOutcome
                {
                    success = false,
                    errorMessage = $"Not enough Diamonds ({playerData.diamonds}/{totalCost}).",
                    pullCount = pullCount,
                    remainingDiamonds = playerData.diamonds
                };
            }

            playerData.diamonds -= totalCost;

            var batch = new BatchRecruitmentOutcome
            {
                success = true,
                pullCount = pullCount,
                totalDiamondsSpent = totalCost,
                remainingDiamonds = playerData.diamonds,
                results = new List<RecruitmentOutcome>(pullCount),
                aggregatedStones = new List<BreakthroughMaterialEntry>()
            };

            var stoneAccumulator = new Dictionary<string, BreakthroughMaterialEntry>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < pullCount; i++)
            {
                CharacterBaseData rolledBase = RollWeightedCharacter();
                if (rolledBase == null) continue;

                RecruitmentOutcome single = ApplyRolledCharacterInMemory(rolledBase, playerData.diamonds);
                batch.results.Add(single);

                if (!single.isDuplicate)
                {
                    batch.newCharactersCount++;
                }
                else if (single.overflowConverted)
                {
                    batch.overflowGoldTotal += single.overflowGoldAwarded;
                    batch.overflowExpTotal += single.overflowExpAwarded;
                }
                else if (single.materialAwarded > 0)
                {
                    batch.duplicateStonesCount += single.materialAwarded;
                    if (!stoneAccumulator.TryGetValue(single.materialKey, out BreakthroughMaterialEntry aggEntry))
                    {
                        aggEntry = new BreakthroughMaterialEntry
                        {
                            materialKey = single.materialKey,
                            position = string.IsNullOrWhiteSpace(rolledBase.position) ? "WS" : rolledBase.position.Trim().ToUpperInvariant(),
                            rarity = string.IsNullOrWhiteSpace(rolledBase.rarity) ? "D" : rolledBase.rarity.Trim().ToUpperInvariant(),
                            count = 0
                        };
                        stoneAccumulator[single.materialKey] = aggEntry;
                        batch.aggregatedStones.Add(aggEntry);
                    }
                    aggEntry.count += single.materialAwarded;
                }
            }

            batch.aggregatedStones.Sort((a, b) =>
                baseData.GetRaritySortOrder(b.rarity).CompareTo(baseData.GetRaritySortOrder(a.rarity)));

            SavePlayerData();
            string bestRarity = "D-";
            int bestOrder = -1;
            if (batch.results != null)
            {
                for (int r = 0; r < batch.results.Count; r++)
                {
                    string rar = batch.results[r]?.characterBase?.rarity;
                    if (!string.IsNullOrWhiteSpace(rar))
                    {
                        int ord = baseData.GetRaritySortOrder(rar);
                        if (ord > bestOrder)
                        {
                            bestOrder = ord;
                            bestRarity = rar;
                        }
                    }
                }
            }
            Network.Tracking.GameTrackingManager.NotifyGachaPull(
                batch.pullCount,
                batch.totalDiamondsSpent,
                batch.newCharactersCount,
                batch.duplicateStonesCount,
                bestRarity,
                batch.overflowGoldTotal,
                batch.overflowExpTotal,
                playerData.gold,
                playerData.upgradeExp,
                playerData.diamonds);
            return batch;
        }

        private RecruitmentOutcome ApplyRolledCharacterInMemory(CharacterBaseData rolledBase, int remainingDiamondsAfterSpend)
        {
            OwnedCharacterData existing = playerData.FindOwnedCharacter(rolledBase.id);
            if (existing == null)
            {
                OwnedCharacterData newlyOwned = OwnedCharacterData.CreateFromBase(rolledBase);
                playerData.ownedCharacters.Add(newlyOwned);
                return new RecruitmentOutcome
                {
                    success = true,
                    isDuplicate = false,
                    characterBase = rolledBase,
                    ownedInstance = newlyOwned,
                    materialKey = rolledBase.MaterialKey,
                    materialAwarded = 0,
                    newMaterialCount = GetMaterialCount(rolledBase.MaterialKey),
                    remainingDiamonds = remainingDiamondsAfterSpend
                };
            }

            string matKey = BreakthroughMaterialEntry.GetMaterialKey(rolledBase.position, rolledBase.rarity);
            bool allSameRarityMaxed = AreAllCatalogAthletesOfGroupAtMaxBreakthrough(rolledBase.position, rolledBase.rarity);

            if (allSameRarityMaxed)
            {
                RarityTierConfig rarityCfg = baseData.GetRarityConfig(rolledBase.rarity);
                int bonusGold = rarityCfg != null ? rarityCfg.maxTierDuplicateGold : 200;
                int bonusExp = rarityCfg != null ? rarityCfg.maxTierDuplicateExp : 100;
                playerData.gold += bonusGold;
                playerData.upgradeExp += bonusExp;

                return new RecruitmentOutcome
                {
                    success = true,
                    isDuplicate = true,
                    characterBase = rolledBase,
                    ownedInstance = existing,
                    materialKey = matKey,
                    materialAwarded = 0,
                    newMaterialCount = GetMaterialCount(matKey),
                    overflowConverted = true,
                    overflowGoldAwarded = bonusGold,
                    overflowExpAwarded = bonusExp,
                    remainingDiamonds = remainingDiamondsAfterSpend
                };
            }

            int updatedCount = AddBreakthroughMaterialInternal(rolledBase.position, rolledBase.rarity, 1);
            return new RecruitmentOutcome
            {
                success = true,
                isDuplicate = true,
                characterBase = rolledBase,
                ownedInstance = existing,
                materialKey = matKey,
                materialAwarded = 1,
                newMaterialCount = updatedCount,
                overflowConverted = false,
                remainingDiamonds = remainingDiamondsAfterSpend
            };
        }

        public List<BreakthroughStoneSlotInfo> GetBreakthroughStoneInventory(string position = "WS")
        {
            EnsureInitialized();
            string cleanPos = string.IsNullOrWhiteSpace(position) ? "WS" : position.Trim().ToUpperInvariant();
            var slots = new List<BreakthroughStoneSlotInfo>();

            if (baseData.rarityConfigs == null) return slots;

            for (int i = baseData.rarityConfigs.Count - 1; i >= 0; i--)
            {
                RarityTierConfig rc = baseData.rarityConfigs[i];
                if (rc == null || string.IsNullOrWhiteSpace(rc.rarity)) continue;

                string matKey = BreakthroughMaterialEntry.GetMaterialKey(cleanPos, rc.rarity);
                var compatible = new List<CharacterBaseData>();
                int ownedMatching = 0;

                if (baseData.characters != null)
                {
                    for (int c = 0; c < baseData.characters.Count; c++)
                    {
                        CharacterBaseData candidate = baseData.characters[c];
                        if (candidate == null) continue;
                        if (!string.Equals(candidate.position, cleanPos, StringComparison.OrdinalIgnoreCase) ||
                            !string.Equals(candidate.rarity, rc.rarity, StringComparison.OrdinalIgnoreCase))
                            continue;

                        compatible.Add(candidate);
                        if (playerData.FindOwnedCharacter(candidate.id) != null)
                            ownedMatching++;
                    }
                }

                slots.Add(new BreakthroughStoneSlotInfo
                {
                    materialKey = matKey,
                    position = cleanPos,
                    rarity = rc.rarity,
                    colorHex = rc.colorHex,
                    ownedCount = GetMaterialCount(matKey),
                    totalMatchingAthletes = compatible.Count,
                    ownedMatchingAthletes = ownedMatching,
                    allCatalogAthletesMaxed = AreAllCatalogAthletesOfGroupAtMaxBreakthrough(cleanPos, rc.rarity),
                    compatibleCharacters = compatible
                });
            }

            return slots;
        }

        private bool AreAllCatalogAthletesOfGroupAtMaxBreakthrough(string position, string rarity)
        {
            if (baseData.characters == null || baseData.characters.Count == 0) return false;
            int maxTier = baseData.matchRules != null ? baseData.matchRules.maxBreakthroughTier : 5;
            bool foundAny = false;

            for (int i = 0; i < baseData.characters.Count; i++)
            {
                CharacterBaseData candidate = baseData.characters[i];
                if (candidate == null) continue;
                if (!string.Equals(candidate.position, position, StringComparison.OrdinalIgnoreCase) ||
                    !string.Equals(candidate.rarity, rarity, StringComparison.OrdinalIgnoreCase))
                    continue;

                foundAny = true;
                OwnedCharacterData owned = playerData.FindOwnedCharacter(candidate.id);
                if (owned == null || owned.breakthroughTier < maxTier)
                    return false;
            }
            return foundAny;
        }

        public int AddBreakthroughMaterial(string position, string rarity, int deltaCount)
        {
            EnsureInitialized();
            int count = AddBreakthroughMaterialInternal(position, rarity, deltaCount);
            SavePlayerData();
            return count;
        }

        private int AddBreakthroughMaterialInternal(string position, string rarity, int deltaCount)
        {
            string key = BreakthroughMaterialEntry.GetMaterialKey(position, rarity);
            BreakthroughMaterialEntry entry = playerData.FindMaterial(key);
            if (entry == null)
            {
                entry = new BreakthroughMaterialEntry
                {
                    materialKey = key,
                    position = string.IsNullOrWhiteSpace(position) ? "WS" : position.Trim().ToUpperInvariant(),
                    rarity = string.IsNullOrWhiteSpace(rarity) ? "D" : rarity.Trim().ToUpperInvariant(),
                    count = 0
                };
                playerData.breakthroughMaterials.Add(entry);
            }
            entry.count = Mathf.Max(0, entry.count + deltaCount);
            return entry.count;
        }

        public bool TryConvertExcessMaterial(string materialKey, int countToConvert, out int goldAwarded, out int expAwarded)
        {
            EnsureInitialized();
            goldAwarded = 0;
            expAwarded = 0;
            if (countToConvert <= 0) return false;

            BreakthroughMaterialEntry entry = playerData.FindMaterial(materialKey);
            if (entry == null || entry.count < countToConvert) return false;

            RarityTierConfig rarityCfg = baseData.GetRarityConfig(entry.rarity);
            int goldPerUnit = rarityCfg != null ? rarityCfg.maxTierDuplicateGold : 200;
            int expPerUnit = rarityCfg != null ? rarityCfg.maxTierDuplicateExp : 100;

            entry.count -= countToConvert;
            goldAwarded = goldPerUnit * countToConvert;
            expAwarded = expPerUnit * countToConvert;
            playerData.gold += goldAwarded;
            playerData.upgradeExp += expAwarded;
            SavePlayerData();
            return true;
        }

        // ==============================================================
        // STONE FUSION: 3 SMALLER STONES -> 1 NEXT-TIER STONE (100% RATE)
        // ==============================================================
        public bool TryGetNextStoneRarity(string currentRarity, out string nextRarity)
        {
            EnsureInitialized();
            nextRarity = null;
            if (string.IsNullOrWhiteSpace(currentRarity) || baseData?.rarityConfigs == null || baseData.rarityConfigs.Count < 2)
                return false;

            int idx = baseData.GetRaritySortOrder(currentRarity.Trim());
            if (idx < 0 || idx + 1 >= baseData.rarityConfigs.Count)
                return false;

            RarityTierConfig nextCfg = baseData.rarityConfigs[idx + 1];
            if (nextCfg == null || string.IsNullOrWhiteSpace(nextCfg.rarity))
                return false;

            // SS is strictly Gacha-only (0.005%); stone fusion stops at S!
            if (string.Equals(nextCfg.rarity.Trim(), "SS", StringComparison.OrdinalIgnoreCase))
                return false;

            nextRarity = nextCfg.rarity.Trim();
            return true;
        }

        // ==============================================================
        // DAILY GIFT (LOCAL TIME "last_Recieve_Gift", 30-DAY CYCLE RESET)
        // ==============================================================
        public struct DailyGiftClaimResult
        {
            public bool claimed;
            public int cycleDayNumber; // 1..30
            public bool didReset30DayCycle;
            public int diamondsAdded;
            public int goldAdded;
            public int expAdded;
            public string bonusStoneRarity;
            public int bonusStoneCount;
            public string claimedLocalDate;
        }

        public bool CanClaimDailyGift()
        {
            EnsureInitialized();
            if (playerData == null) return false;
            string todayLocal = DateTime.Now.ToString("yyyy-MM-dd");
            string savedDate = !string.IsNullOrWhiteSpace(playerData.last_Recieve_Gift)
                ? playerData.last_Recieve_Gift.Trim()
                : "";
            return !string.Equals(savedDate, todayLocal, StringComparison.Ordinal);
        }

        public int PeekNextDailyGiftDay(out string bonusStoneRarity)
        {
            EnsureInitialized();
            bonusStoneRarity = null;
            DateTime todayDate = DateTime.Now.Date;
            int nextDay = ComputeNextCycleDay(todayDate, out _);
            bonusStoneRarity = ResolveMilestoneBonusStoneRarity(nextDay);
            return nextDay;
        }

        public DailyGiftClaimResult TryClaimDailyGift()
        {
            EnsureInitialized();
            var res = new DailyGiftClaimResult();
            if (playerData == null || !CanClaimDailyGift())
            {
                return res;
            }

            DateTime todayDate = DateTime.Now.Date;
            string todayStr = todayDate.ToString("yyyy-MM-dd");
            int nextDay = ComputeNextCycleDay(todayDate, out bool resetCycle);

            if (resetCycle || string.IsNullOrWhiteSpace(playerData.dailyGiftCycleStartDate))
            {
                playerData.dailyGiftCycleStartDate = todayStr;
            }

            playerData.dailyGiftClaimDay = nextDay;
            playerData.last_Recieve_Gift = todayStr;

            if (persistToDisk)
            {
                PlayerPrefs.SetString(LastRecieveGiftPrefsKey, todayStr);
                PlayerPrefs.Save();
            }

            playerData.diamonds += DailyGiftDiamondsReward;
            playerData.gold += DailyGiftGoldReward;
            playerData.upgradeExp += DailyGiftUpgradeExpReward;

            string milestoneRarity = ResolveMilestoneBonusStoneRarity(nextDay);
            int milestoneCount = 0;
            if (!string.IsNullOrEmpty(milestoneRarity))
            {
                milestoneCount = 1;
                AddBreakthroughMaterialInternal("WS", milestoneRarity, milestoneCount);
            }

            SavePlayerData();

            Network.Tracking.GameTrackingManager.Instance?.CompanySdk?.TrackCurrencyChange(
                "daily_gift_day_" + nextDay,
                DailyGiftGoldReward,
                DailyGiftUpgradeExpReward,
                DailyGiftDiamondsReward,
                playerData.gold,
                playerData.upgradeExp,
                playerData.diamonds);

            res.claimed = true;
            res.cycleDayNumber = nextDay;
            res.didReset30DayCycle = resetCycle;
            res.diamondsAdded = DailyGiftDiamondsReward;
            res.goldAdded = DailyGiftGoldReward;
            res.expAdded = DailyGiftUpgradeExpReward;
            res.bonusStoneRarity = milestoneRarity;
            res.bonusStoneCount = milestoneCount;
            res.claimedLocalDate = todayStr;
            return res;
        }

        private int ComputeNextCycleDay(DateTime todayDate, out bool resetCycle)
        {
            resetCycle = false;
            if (playerData == null) return 1;

            bool hasCycleStart = DateTime.TryParseExact(
                playerData.dailyGiftCycleStartDate ?? "",
                "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None,
                out DateTime cycleStart);

            if (!hasCycleStart ||
                playerData.dailyGiftClaimDay <= 0 ||
                playerData.dailyGiftClaimDay >= DailyGiftResetCycleDays ||
                Math.Abs((todayDate - cycleStart.Date).TotalDays) >= DailyGiftResetCycleDays)
            {
                resetCycle = playerData.dailyGiftClaimDay > 0;
                return 1;
            }

            return Mathf.Clamp(playerData.dailyGiftClaimDay + 1, 1, DailyGiftResetCycleDays);
        }

        private static string ResolveMilestoneBonusStoneRarity(int cycleDay)
        {
            // Never awards SS stones (SS is strictly Gacha-only)
            switch (cycleDay)
            {
                case 3: return "A";
                case 7: return "A+";
                case 14: return "A+";
                case 21: return "S";
                case 30: return "S";
                default: return null;
            }
        }

        public static void ParseMaterialKey(string materialKey, out string position, out string rarity)
        {
            position = "WS";
            rarity = "D-";
            if (string.IsNullOrWhiteSpace(materialKey)) return;

            int dashIdx = materialKey.IndexOf(" - ", StringComparison.Ordinal);
            if (dashIdx > 0)
            {
                string p = materialKey.Substring(0, dashIdx).Trim();
                string r = materialKey.Substring(dashIdx + 3).Trim();
                if (!string.IsNullOrEmpty(p)) position = p.ToUpperInvariant();
                if (!string.IsNullOrEmpty(r)) rarity = r.ToUpperInvariant();
                return;
            }

            string[] parts = materialKey.Split('-');
            if (parts.Length >= 2)
            {
                position = parts[0].Trim().ToUpperInvariant();
                rarity = materialKey.Substring(materialKey.IndexOf('-') + 1).Trim().ToUpperInvariant();
            }
        }

        public bool CanFuseStoneTierUp(
            string sourceMaterialKey,
            out string targetMaterialKey,
            out string targetRarity,
            out int maxCraftableBatches,
            out string blockReason)
        {
            EnsureInitialized();
            targetMaterialKey = null;
            targetRarity = null;
            maxCraftableBatches = 0;

            if (string.IsNullOrWhiteSpace(sourceMaterialKey))
            {
                blockReason = "No source stone selected.";
                return false;
            }

            BreakthroughMaterialEntry existingEntry = playerData.FindMaterial(sourceMaterialKey);
            string pos;
            string srcRarity;
            if (existingEntry != null)
            {
                pos = string.IsNullOrWhiteSpace(existingEntry.position) ? "WS" : existingEntry.position.Trim().ToUpperInvariant();
                srcRarity = string.IsNullOrWhiteSpace(existingEntry.rarity) ? "D-" : existingEntry.rarity.Trim().ToUpperInvariant();
            }
            else
            {
                ParseMaterialKey(sourceMaterialKey, out pos, out srcRarity);
            }

            if (!TryGetNextStoneRarity(srcRarity, out string nextRar))
            {
                blockReason = $"[{pos} - {srcRarity}] is already at maximum rarity and cannot be fused higher.";
                return false;
            }

            targetRarity = nextRar;
            targetMaterialKey = BreakthroughMaterialEntry.GetMaterialKey(pos, nextRar);
            int owned = GetMaterialCount(BreakthroughMaterialEntry.GetMaterialKey(pos, srcRarity));
            maxCraftableBatches = owned / StoneFusionCostPerUnit;

            if (maxCraftableBatches <= 0)
            {
                blockReason = $"Requires at least {StoneFusionCostPerUnit}x [{pos} - {srcRarity}] to fuse into 1x [{targetMaterialKey}] (Owned: {owned}/{StoneFusionCostPerUnit}).";
                return false;
            }

            blockReason = null;
            return true;
        }

        public bool TryFuseStoneTierUp(string sourceMaterialKey, int batchCount, out StoneFusionResult result)
        {
            EnsureInitialized();
            result = default;

            if (batchCount <= 0)
            {
                result.success = false;
                result.errorMessage = "Fusion batch count must be greater than 0.";
                return false;
            }

            if (!CanFuseStoneTierUp(sourceMaterialKey, out string targetKey, out string nextRarity, out int maxBatches, out string blockReason))
            {
                result.success = false;
                result.errorMessage = blockReason;
                result.sourceMaterialKey = sourceMaterialKey;
                result.targetMaterialKey = targetKey;
                return false;
            }

            int actualBatches = Mathf.Clamp(batchCount, 1, maxBatches);
            ParseMaterialKey(sourceMaterialKey, out string pos, out string srcRarity);
            BreakthroughMaterialEntry existing = playerData.FindMaterial(sourceMaterialKey);
            if (existing != null)
            {
                if (!string.IsNullOrWhiteSpace(existing.position)) pos = existing.position.Trim().ToUpperInvariant();
                if (!string.IsNullOrWhiteSpace(existing.rarity)) srcRarity = existing.rarity.Trim().ToUpperInvariant();
            }

            int consumed = actualBatches * StoneFusionCostPerUnit;
            int remSrc = AddBreakthroughMaterialInternal(pos, srcRarity, -consumed);
            int newDst = AddBreakthroughMaterialInternal(pos, nextRarity, actualBatches);
            SavePlayerData();

            result = new StoneFusionResult
            {
                success = true,
                sourceMaterialKey = BreakthroughMaterialEntry.GetMaterialKey(pos, srcRarity),
                targetMaterialKey = targetKey,
                position = pos,
                sourceRarity = srcRarity,
                targetRarity = nextRarity,
                consumedCount = consumed,
                createdCount = actualBatches,
                remainingSourceCount = remSrc,
                newTargetCount = newDst
            };
            Network.Tracking.GameTrackingManager.NotifyMaterialFusion(
                result.sourceMaterialKey,
                result.targetMaterialKey,
                result.sourceRarity,
                result.targetRarity,
                result.consumedCount,
                result.createdCount,
                result.remainingSourceCount,
                result.newTargetCount);
            return true;
        }

        private CharacterBaseData RollWeightedCharacter()
        {
            if (baseData.characters == null || baseData.characters.Count == 0)
                return null;

            float totalWeight = 0f;
            var activeRarities = new List<RarityTierConfig>();
            if (baseData.rarityConfigs != null)
            {
                for (int i = 0; i < baseData.rarityConfigs.Count; i++)
                {
                    RarityTierConfig rc = baseData.rarityConfigs[i];
                    if (rc == null || rc.gachaWeightPercent <= 0f) continue;
                    if (HasAnyCharacterOfRarity(rc.rarity))
                    {
                        activeRarities.Add(rc);
                        totalWeight += rc.gachaWeightPercent;
                    }
                }
            }

            string chosenRarity = null;
            if (activeRarities.Count > 0 && totalWeight > 0f)
            {
                double sample = rng.NextDouble() * totalWeight;
                float cumulative = 0f;
                for (int i = 0; i < activeRarities.Count; i++)
                {
                    cumulative += activeRarities[i].gachaWeightPercent;
                    if (sample <= cumulative || i == activeRarities.Count - 1)
                    {
                        chosenRarity = activeRarities[i].rarity;
                        break;
                    }
                }
            }

            if (!string.IsNullOrEmpty(chosenRarity))
            {
                var pool = new List<CharacterBaseData>();
                for (int i = 0; i < baseData.characters.Count; i++)
                {
                    CharacterBaseData c = baseData.characters[i];
                    if (c != null && string.Equals(c.rarity, chosenRarity, StringComparison.OrdinalIgnoreCase))
                        pool.Add(c);
                }
                if (pool.Count > 0)
                {
                    return pool[rng.Next(pool.Count)];
                }
            }

            return baseData.characters[rng.Next(baseData.characters.Count)];
        }

        private bool HasAnyCharacterOfRarity(string rarity)
        {
            for (int i = 0; i < baseData.characters.Count; i++)
            {
                CharacterBaseData c = baseData.characters[i];
                if (c != null && string.Equals(c.rarity, rarity, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        // ==============================================================
        // STAT UPGRADE (+10 PER STEP, LIMITED UPGRADE POINT POOL & <= 200 CAP)
        // ==============================================================
        public UpgradePreviewResult PreviewUpgrade(string characterId, int atkSteps, int defSteps, int spdSteps, int jmpSteps)
        {
            EnsureInitialized();
            int stepPoints = GetConfiguredStepPoints();
            var preview = new UpgradePreviewResult
            {
                stepSize = stepPoints,
                currentGold = playerData.gold,
                currentUpgradeExp = playerData.upgradeExp
            };

            OwnedCharacterData owned = playerData.FindOwnedCharacter(characterId);
            if (owned == null)
            {
                preview.blockReason = "Character is not owned.";
                return preview;
            }

            CharacterBaseData baseChar = baseData.GetCharacter(characterId);
            if (baseChar == null)
            {
                preview.blockReason = "Character base definition not found.";
                return preview;
            }

            int pointCap = GetPerStatPointCap(baseChar);
            int maxPool = GetMaxUpgradePointPool(baseChar);
            int currentSpent = Mathf.Clamp(owned.SpentUpgradePoints, 0, maxPool);
            int currentRemaining = Mathf.Max(0, maxPool - currentSpent);

            preview.maxPoolPoints = maxPool;
            preview.currentSpentPoints = currentSpent;
            preview.currentRemainingPoints = currentRemaining;
            preview.perStatPointCap = pointCap;
            preview.pointAttackCap = pointCap;
            preview.pointDefenseCap = pointCap;
            preview.pointSpeedCap = pointCap;
            preview.pointJumpCap = pointCap;

            GetEffectiveStatCaps(characterId,
                out preview.effectiveAttackCap,
                out preview.effectiveDefenseCap,
                out preview.effectiveSpeedCap,
                out preview.effectiveJumpCap);

            int curSpentAtk = Mathf.Max(0, owned.spentAtkPoints);
            int curSpentDef = Mathf.Max(0, owned.spentDefPoints);
            int curSpentSpd = Mathf.Max(0, owned.spentSpdPoints);
            int curSpentJmp = Mathf.Max(0, owned.spentJmpPoints);

            int currentPointAtk = baseChar.baseAttack + curSpentAtk;
            int currentPointDef = baseChar.baseDefense + curSpentDef;
            int currentPointSpd = baseChar.baseSpeed + curSpentSpd;
            int currentPointJmp = baseChar.baseJump + curSpentJmp;

            int projSpentAtk = curSpentAtk + atkSteps * stepPoints;
            int projSpentDef = curSpentDef + defSteps * stepPoints;
            int projSpentSpd = curSpentSpd + spdSteps * stepPoints;
            int projSpentJmp = curSpentJmp + jmpSteps * stepPoints;

            UpgradeCostConfig costCfg = baseData.upgradeCostConfig ?? new UpgradeCostConfig();

            preview.hasAnyChange = (atkSteps != 0 || defSteps != 0 || spdSteps != 0 || jmpSteps != 0);
            preview.positiveUpgradeSteps =
                Mathf.Max(0, atkSteps) + Mathf.Max(0, defSteps) + Mathf.Max(0, spdSteps) + Mathf.Max(0, jmpSteps);
            preview.negativeDowngradeSteps =
                Mathf.Max(0, -atkSteps) + Mathf.Max(0, -defSteps) + Mathf.Max(0, -spdSteps) + Mathf.Max(0, -jmpSteps);

            if (projSpentAtk < 0 || projSpentDef < 0 || projSpentSpd < 0 || projSpentJmp < 0)
            {
                preview.projectedRemainingPoints = currentRemaining;
                preview.isPoolExhausted = currentRemaining < stepPoints;
                preview.projectedPointAttack = currentPointAtk;
                preview.projectedPointDefense = currentPointDef;
                preview.projectedPointSpeed = currentPointSpd;
                preview.projectedPointJump = currentPointJmp;
                preview.projectedAttack = owned.attack;
                preview.projectedDefense = owned.defense;
                preview.projectedSpeed = owned.speed;
                preview.projectedJump = owned.jump;
                preview.projectedLevel = owned.level;
                preview.canAddAttackStep = currentRemaining >= stepPoints && currentPointAtk + stepPoints <= pointCap;
                preview.canAddDefenseStep = currentRemaining >= stepPoints && currentPointDef + stepPoints <= pointCap;
                preview.canAddSpeedStep = currentRemaining >= stepPoints && currentPointSpd + stepPoints <= pointCap;
                preview.canAddJumpStep = currentRemaining >= stepPoints && currentPointJmp + stepPoints <= pointCap;
                preview.canRemoveAttackStep = curSpentAtk >= stepPoints;
                preview.canRemoveDefenseStep = curSpentDef >= stepPoints;
                preview.canRemoveSpeedStep = curSpentSpd >= stepPoints;
                preview.canRemoveJumpStep = curSpentJmp >= stepPoints;
                PopulateNextSingleStepCosts(costCfg, currentPointAtk, currentPointDef, currentPointSpd, currentPointJmp, owned.level + 1, ref preview);
                preview.blockReason = "Cannot decrease attribute below base + breakthrough floor.";
                return preview;
            }

            preview.totalSteps = atkSteps + defSteps + spdSteps + jmpSteps;
            preview.pointsSpentInPreview = preview.totalSteps * stepPoints;
            int projectedTotalSpent = Mathf.Max(0, currentSpent + preview.pointsSpentInPreview);
            preview.projectedRemainingPoints = maxPool - projectedTotalSpent;
            preview.isPoolExhausted = preview.projectedRemainingPoints < stepPoints;

            preview.projectedPointAttack = baseChar.baseAttack + projSpentAtk;
            preview.projectedPointDefense = baseChar.baseDefense + projSpentDef;
            preview.projectedPointSpeed = baseChar.baseSpeed + projSpentSpd;
            preview.projectedPointJump = baseChar.baseJump + projSpentJmp;

            preview.projectedAttack = preview.projectedPointAttack + Mathf.Max(0, owned.bonusAtkFromBt);
            preview.projectedDefense = preview.projectedPointDefense + Mathf.Max(0, owned.bonusDefFromBt);
            preview.projectedSpeed = preview.projectedPointSpeed + Mathf.Max(0, owned.bonusSpdFromBt);
            preview.projectedJump = preview.projectedPointJump + Mathf.Max(0, owned.bonusJmpFromBt);
            preview.projectedLevel = Mathf.Max(1, 1 + (projectedTotalSpent / stepPoints));

            preview.canAddAttackStep = preview.projectedRemainingPoints >= stepPoints && preview.projectedPointAttack + stepPoints <= pointCap;
            preview.canAddDefenseStep = preview.projectedRemainingPoints >= stepPoints && preview.projectedPointDefense + stepPoints <= pointCap;
            preview.canAddSpeedStep = preview.projectedRemainingPoints >= stepPoints && preview.projectedPointSpeed + stepPoints <= pointCap;
            preview.canAddJumpStep = preview.projectedRemainingPoints >= stepPoints && preview.projectedPointJump + stepPoints <= pointCap;

            preview.canRemoveAttackStep = projSpentAtk >= stepPoints;
            preview.canRemoveDefenseStep = projSpentDef >= stepPoints;
            preview.canRemoveSpeedStep = projSpentSpd >= stepPoints;
            preview.canRemoveJumpStep = projSpentJmp >= stepPoints;

            PopulateNextSingleStepCosts(
                costCfg,
                preview.projectedPointAttack,
                preview.projectedPointDefense,
                preview.projectedPointSpeed,
                preview.projectedPointJump,
                preview.projectedLevel + 1,
                ref preview);

            if (!preview.hasAnyChange)
            {
                preview.projectedRemainingPoints = currentRemaining;
                preview.blockReason = currentRemaining < stepPoints
                    ? "Upgrade point pool exhausted."
                    : "Select at least +1 upgrade or -1 downgrade step.";
                return preview;
            }

            if (projectedTotalSpent > maxPool)
            {
                preview.blockReason = currentRemaining < stepPoints
                    ? "Upgrade point pool exhausted."
                    : "Exceeds remaining upgrade point pool.";
                return preview;
            }

            if (preview.projectedPointAttack > pointCap ||
                preview.projectedPointDefense > pointCap ||
                preview.projectedPointSpeed > pointCap ||
                preview.projectedPointJump > pointCap)
            {
                preview.blockReason = "Attribute upgrade cap reached.";
                return preview;
            }

            // Downgrade steps (< 0) are free (0 Gold, 0 EXP) and free pool points; positive steps (> 0) charge per-stat costs
            int spentAfterDowngrades = Mathf.Max(0, currentSpent - preview.negativeDowngradeSteps * stepPoints);
            int runningLevel = Mathf.Max(1, 1 + (spentAfterDowngrades / stepPoints));
            int totalGold = 0;
            int totalExp = 0;

            if (atkSteps > 0) AccumulateStatSteps(costCfg, StatAttributeKind.Attack, currentPointAtk, atkSteps, stepPoints, ref runningLevel, ref totalGold, ref totalExp);
            if (defSteps > 0) AccumulateStatSteps(costCfg, StatAttributeKind.Defense, currentPointDef, defSteps, stepPoints, ref runningLevel, ref totalGold, ref totalExp);
            if (spdSteps > 0) AccumulateStatSteps(costCfg, StatAttributeKind.Speed, currentPointSpd, spdSteps, stepPoints, ref runningLevel, ref totalGold, ref totalExp);
            if (jmpSteps > 0) AccumulateStatSteps(costCfg, StatAttributeKind.Jump, currentPointJmp, jmpSteps, stepPoints, ref runningLevel, ref totalGold, ref totalExp);

            preview.goldCost = totalGold;
            preview.upgradeExpCost = totalExp;

            if (totalGold > 0 || totalExp > 0)
            {
                if (playerData.gold < totalGold && playerData.upgradeExp < totalExp)
                {
                    preview.blockReason = "Insufficient Gold and Upgrade EXP.";
                    return preview;
                }
                if (playerData.gold < totalGold)
                {
                    preview.blockReason = "Insufficient Gold.";
                    return preview;
                }
                if (playerData.upgradeExp < totalExp)
                {
                    preview.blockReason = "Insufficient Upgrade EXP.";
                    return preview;
                }
            }

            preview.canCommit = true;
            return preview;
        }

        private static void PopulateNextSingleStepCosts(
            UpgradeCostConfig cfg,
            int pAtk,
            int pDef,
            int pSpd,
            int pJmp,
            int nextProjectedLevel,
            ref UpgradePreviewResult preview)
        {
            cfg.ComputeSingleStepCost(StatAttributeKind.Attack, pAtk, nextProjectedLevel, out preview.nextAtkStepGold, out preview.nextAtkStepExp);
            cfg.ComputeSingleStepCost(StatAttributeKind.Defense, pDef, nextProjectedLevel, out preview.nextDefStepGold, out preview.nextDefStepExp);
            cfg.ComputeSingleStepCost(StatAttributeKind.Speed, pSpd, nextProjectedLevel, out preview.nextSpdStepGold, out preview.nextSpdStepExp);
            cfg.ComputeSingleStepCost(StatAttributeKind.Jump, pJmp, nextProjectedLevel, out preview.nextJmpStepGold, out preview.nextJmpStepExp);
        }

        private static void AccumulateStatSteps(
            UpgradeCostConfig cfg,
            StatAttributeKind statKind,
            int startStat,
            int steps,
            int stepPoints,
            ref int runningLevel,
            ref int totalGold,
            ref int totalExp)
        {
            for (int s = 0; s < steps; s++)
            {
                runningLevel++;
                cfg.ComputeSingleStepCost(statKind, startStat + s * stepPoints, runningLevel, out int stepGold, out int stepExp);
                totalGold += stepGold;
                totalExp += stepExp;
            }
        }

        public bool TryCommitUpgrade(string characterId, int atkSteps, int defSteps, int spdSteps, int jmpSteps, out UpgradePreviewResult summary)
        {
            summary = PreviewUpgrade(characterId, atkSteps, defSteps, spdSteps, jmpSteps);
            if (!summary.canCommit) return false;

            OwnedCharacterData owned = playerData.FindOwnedCharacter(characterId);
            if (owned == null) return false;

            int stepPoints = summary.stepSize > 0 ? summary.stepSize : GetConfiguredStepPoints();
            playerData.gold -= summary.goldCost;
            playerData.upgradeExp -= summary.upgradeExpCost;

            owned.spentAtkPoints = Mathf.Max(0, owned.spentAtkPoints + atkSteps * stepPoints);
            owned.spentDefPoints = Mathf.Max(0, owned.spentDefPoints + defSteps * stepPoints);
            owned.spentSpdPoints = Mathf.Max(0, owned.spentSpdPoints + spdSteps * stepPoints);
            owned.spentJmpPoints = Mathf.Max(0, owned.spentJmpPoints + jmpSteps * stepPoints);

            owned.attack = summary.projectedAttack;
            owned.defense = summary.projectedDefense;
            owned.speed = summary.projectedSpeed;
            owned.jump = summary.projectedJump;
            owned.level = Mathf.Max(1, summary.projectedLevel);

            summary.currentGold = playerData.gold;
            summary.currentUpgradeExp = playerData.upgradeExp;
            summary.currentSpentPoints = owned.SpentUpgradePoints;
            summary.currentRemainingPoints = summary.projectedRemainingPoints;
            SavePlayerData();
            Network.Tracking.GameTrackingManager.NotifyCharacterStatAdjust(
                characterId,
                atkSteps,
                defSteps,
                spdSteps,
                jmpSteps,
                summary.goldCost,
                summary.upgradeExpCost,
                owned.level,
                playerData.gold,
                playerData.upgradeExp,
                playerData.diamonds);
            return true;
        }

        public bool TryCommitUpgrade(string characterId, int atkSteps, int defSteps, int spdSteps, int jmpSteps)
        {
            return TryCommitUpgrade(characterId, atkSteps, defSteps, spdSteps, jmpSteps, out _);
        }

        // ==============================================================
        // BREAKTHROUGH (+1 .. +5 USING SHARED "WS - <RARITY>" MATERIAL)
        // ==============================================================
        public bool CanBreakthroughCharacter(string characterId, out string reason)
        {
            EnsureInitialized();
            OwnedCharacterData owned = playerData.FindOwnedCharacter(characterId);
            if (owned == null)
            {
                reason = "Character is not owned.";
                return false;
            }

            CharacterBaseData baseChar = baseData.GetCharacter(characterId);
            if (baseChar == null)
            {
                reason = "Character base definition not found.";
                return false;
            }

            int maxTier = baseData.matchRules != null ? baseData.matchRules.maxBreakthroughTier : 5;
            if (owned.breakthroughTier >= maxTier)
            {
                reason = $"Already at MAX Breakthrough (+{maxTier}).";
                return false;
            }

            string matKey = BreakthroughMaterialEntry.GetMaterialKey(baseChar.position, baseChar.rarity);
            if (GetMaterialCount(matKey) < 1)
            {
                reason = $"Requires 1x [{matKey}] material.";
                return false;
            }

            reason = null;
            return true;
        }

        public bool TryBreakthroughCharacter(string characterId, out BreakthroughResult result)
        {
            EnsureInitialized();
            result = default;

            if (!CanBreakthroughCharacter(characterId, out string blockReason))
            {
                result.success = false;
                result.errorMessage = blockReason;
                result.characterId = characterId;
                return false;
            }

            OwnedCharacterData owned = playerData.FindOwnedCharacter(characterId);
            CharacterBaseData baseChar = baseData.GetCharacter(characterId);
            RarityTierConfig rarityCfg = baseData.GetRarityConfig(baseChar.rarity);

            string matKey = BreakthroughMaterialEntry.GetMaterialKey(baseChar.position, baseChar.rarity);
            int remainingMat = AddBreakthroughMaterialInternal(baseChar.position, baseChar.rarity, -1);

            int totalPoints = rarityCfg != null ? Mathf.Max(1, rarityCfg.breakthroughRandomPointsPerTier) : 4;
            int addAtk = 0;
            int addDef = 0;
            int addSpd = 0;
            int addJmp = 0;

            for (int p = 0; p < totalPoints; p++)
            {
                switch (rng.Next(4))
                {
                    case 0: addAtk++; break;
                    case 1: addDef++; break;
                    case 2: addSpd++; break;
                    default: addJmp++; break;
                }
            }

            int prevTier = owned.breakthroughTier;
            owned.breakthroughTier = prevTier + 1;
            owned.attack += addAtk;
            owned.defense += addDef;
            owned.speed += addSpd;
            owned.jump += addJmp;
            owned.bonusAtkFromBt += addAtk;
            owned.bonusDefFromBt += addDef;
            owned.bonusSpdFromBt += addSpd;
            owned.bonusJmpFromBt += addJmp;

            result = new BreakthroughResult
            {
                success = true,
                characterId = characterId,
                materialKey = matKey,
                previousTier = prevTier,
                newTier = owned.breakthroughTier,
                remainingMaterialCount = remainingMat,
                addedAttack = addAtk,
                addedDefense = addDef,
                addedSpeed = addSpd,
                addedJump = addJmp,
                totalPointsAdded = totalPoints
            };

            SavePlayerData();
            Network.Tracking.GameTrackingManager.NotifyCharacterBreakthrough(
                characterId,
                matKey,
                prevTier,
                owned.breakthroughTier,
                remainingMat,
                totalPoints);
            return true;
        }

        // ==============================================================
        // PVE MATCH SETTLEMENT (11 PTS, 1-3 STARS, FIRST-3-STAR DIAMOND, ACCOUNT LV UP)
        // ==============================================================
        public MatchSettlementResult SettlePvEMatch(string stageId, int playerScore, int opponentScore)
        {
            EnsureInitialized();
            MatchRulesConfig rules = baseData.matchRules ?? new MatchRulesConfig();
            StageBaseData stage = baseData.GetStage(stageId);
            if (stage == null && baseData.stages != null && baseData.stages.Count > 0)
            {
                stage = baseData.stages[0];
                stageId = stage.id;
            }

            int targetScore = Mathf.Max(1, rules.targetScore);
            bool won = playerScore >= targetScore && playerScore > opponentScore;

            StageProgressData progress = stage != null ? playerData.FindStageProgress(stage.id) : null;
            if (progress == null && stage != null)
            {
                progress = new StageProgressData { stageId = stage.id, unlocked = true };
                playerData.stageProgress.Add(progress);
            }

            int prevBestStars = progress != null ? progress.bestStars : 0;
            int prevAccountLevel = playerData.accountLevel;

            var outcome = new MatchSettlementResult
            {
                stageId = stageId,
                playerWon = won,
                playerScore = playerScore,
                opponentScore = opponentScore,
                starsEarned = 0,
                previousBestStars = prevBestStars,
                newBestStars = prevBestStars,
                previousAccountLevel = prevAccountLevel,
                newAccountLevel = prevAccountLevel
            };

            if (!won || stage == null)
            {
                SavePlayerData();
                return outcome;
            }

            int stars;
            if (stage.autoThreeStars || stage.isTutorialStage || opponentScore <= rules.threeStarMaxLostPoints)
                stars = 3;
            else if (opponentScore <= rules.twoStarMaxLostPoints)
                stars = 2;
            else
                stars = 1;

            outcome.starsEarned = stars;
            outcome.goldEarned = Mathf.Max(0, stage.goldReward);
            playerData.gold += outcome.goldEarned;

            if (stars >= 2)
            {
                outcome.upgradeExpEarned = Mathf.Max(0, stage.upgradeExpReward);
                outcome.accountExpEarned = Mathf.Max(0, stage.accountExpReward);
                playerData.upgradeExp += outcome.upgradeExpEarned;
                playerData.accountExp += outcome.accountExpEarned;
            }

            if (stars == 3 && progress != null && !progress.threeStarDiamondClaimed)
            {
                int firstClearDiamonds = Mathf.Max(1, stage.firstThreeStarDiamonds);
                outcome.firstThreeStarDiamondEarned = firstClearDiamonds;
                playerData.diamonds += firstClearDiamonds;
                progress.threeStarDiamondClaimed = true;
            }

            if (progress != null)
            {
                progress.clearCount++;
                progress.bestStars = Mathf.Max(progress.bestStars, stars);
                outcome.newBestStars = progress.bestStars;
            }

            if (stage.isTutorialStage && stage.tutorialStageIndex >= 2)
            {
                playerData.hasCompletedTutorial = true;
            }

            StageBaseData nextStage = baseData.GetNextStage(stage.id);
            if (nextStage != null)
            {
                StageProgressData nextProgress = playerData.FindStageProgress(nextStage.id);
                if (nextProgress == null)
                {
                    nextProgress = new StageProgressData { stageId = nextStage.id, unlocked = true };
                    playerData.stageProgress.Add(nextProgress);
                    outcome.unlockedNextStageId = nextStage.id;
                }
                else if (!nextProgress.unlocked)
                {
                    nextProgress.unlocked = true;
                    outcome.unlockedNextStageId = nextStage.id;
                }
            }

            int levelUpDiamondPerLevel = Mathf.Max(1, rules.accountLevelUpDiamondReward);
            while (playerData.accountExp >= GetAccountExpRequiredForLevel(playerData.accountLevel))
            {
                playerData.accountExp -= GetAccountExpRequiredForLevel(playerData.accountLevel);
                playerData.accountLevel++;
                playerData.diamonds += levelUpDiamondPerLevel;
                outcome.accountLevelsGained++;
                outcome.levelUpDiamondsEarned += levelUpDiamondPerLevel;
            }
            outcome.newAccountLevel = playerData.accountLevel;

            SavePlayerData();
            Network.Tracking.GameTrackingManager.NotifyPvESettled(
                outcome,
                playerData.accountLevel,
                playerData.gold,
                playerData.upgradeExp,
                playerData.diamonds);
            return outcome;
        }

        // ==============================================================
        // SIMULATED PVP STAKE & SETTLEMENT (3..10 DIAMONDS, DEDUCTED UPFRONT)
        // ==============================================================
        public bool TryBeginPvPStake(int stakeDiamonds, out string error)
        {
            EnsureInitialized();
            MatchRulesConfig rules = baseData.matchRules ?? new MatchRulesConfig();
            if (stakeDiamonds < rules.pvpMinStake || stakeDiamonds > rules.pvpMaxStake)
            {
                error = $"Stake must be between {rules.pvpMinStake} and {rules.pvpMaxStake} Diamonds.";
                return false;
            }

            if (playerData.diamonds < stakeDiamonds)
            {
                error = "Not enough Diamonds for this stake.";
                return false;
            }

            playerData.diamonds -= stakeDiamonds;
            playerData.activePvpEscrowDiamonds = stakeDiamonds;
            SavePlayerData();
            Network.Tracking.GameTrackingManager.NotifyPvPWagerEntered(
                stakeDiamonds,
                playerData.gold,
                playerData.upgradeExp,
                playerData.diamonds);
            error = null;
            return true;
        }

        public bool TryBeginPvPStake(int stakeDiamonds)
        {
            return TryBeginPvPStake(stakeDiamonds, out _);
        }

        public bool ForfeitActivePvPEscrow()
        {
            EnsureInitialized();
            if (playerData.activePvpEscrowDiamonds <= 0)
                return false;

            playerData.activePvpEscrowDiamonds = 0;
            SavePlayerData();
            Network.Tracking.GameTrackingManager.NotifyPvPEscrowForfeited();
            return true;
        }

        public PvPSettlementResult SettlePvPMatch(int stakeDiamonds, int playerScore, int opponentScore)
        {
            EnsureInitialized();
            MatchRulesConfig rules = baseData.matchRules ?? new MatchRulesConfig();
            int effectiveStake = stakeDiamonds > 0 ? stakeDiamonds : playerData.activePvpEscrowDiamonds;
            if (effectiveStake <= 0)
            {
                return new PvPSettlementResult
                {
                    valid = false,
                    playerScore = playerScore,
                    opponentScore = opponentScore,
                    remainingDiamonds = playerData.diamonds
                };
            }

            // If SettlePvPMatch was called directly in a test without TryBeginPvPStake, deduct upfront stake if still un-escrowed.
            if (playerData.activePvpEscrowDiamonds <= 0 && playerData.diamonds >= effectiveStake)
            {
                playerData.diamonds -= effectiveStake;
            }
            playerData.activePvpEscrowDiamonds = 0;

            int targetScore = Mathf.Max(1, rules.targetScore);
            bool won = playerScore >= targetScore && playerScore > opponentScore;
            int totalPool = won ? effectiveStake * 2 : 0;

            if (won)
            {
                playerData.diamonds += totalPool;
            }

            SavePlayerData();
            var pvpOutcome = new PvPSettlementResult
            {
                valid = true,
                playerWon = won,
                stakeDiamonds = effectiveStake,
                playerScore = playerScore,
                opponentScore = opponentScore,
                payoutDiamonds = totalPool,
                netDiamondDelta = won ? effectiveStake : -effectiveStake,
                remainingDiamonds = playerData.diamonds
            };
            Network.Tracking.GameTrackingManager.NotifyPvPSettled(
                pvpOutcome,
                playerData.accountLevel,
                playerData.gold,
                playerData.upgradeExp,
                playerData.diamonds);
            return pvpOutcome;
        }
    }
}

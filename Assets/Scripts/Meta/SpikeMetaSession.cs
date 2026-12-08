using Native;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Spike.Meta
{
    public enum MetaMatchMode
    {
        None = 0,
        PvE = 1,
        PvP = 2,
        Tutorial = 3
    }

    public enum MetaReturnPanel
    {
        Home = 0,
        CharacterCollection = 1,
        CharacterUpgrade = 2,
        GachaRecruitment = 3,
        PvEStageSelect = 4,
        PvPArenaLobby = 5,
        Settings = 6
    }

    public static class SpikeMetaSession
    {
        public const string MainMenuSceneName = "MainMenu";
        public const string PvECampaignSceneName = "PvECampaign";
        public const string PvPArenaSceneName = "PvPArena";
        public const string ShopScoutingSceneName = "ShopScouting";
        public const string PlayerManagementSceneName = "PlayerManagement";
        public const string PlayerUpgradeSceneName = "PlayerUpgrade";
        public const string InventoryVaultSceneName = "InventoryVault";
        public const string LegacyGameplaySceneName = "New Scene";
        public const string LegacyCourtSceneName = "New Scene";
        public const string SharedGameplayStageSceneName = "GameplayStage";
        public const string GameplaySceneName = SharedGameplayStageSceneName;
        public const string TutorialStage1SceneName = "TutorialStage1";
        public const string TutorialStage2SceneName = "TutorialStage2";
        public const string TutorialStage3SceneName = "TutorialStage3";
        public const string TutorialPvEStage1Id = "stage_tut_01";
        public const string TutorialPvEStage2Id = "stage_tut_02";
        public const string TutorialPvEStage3Id = "stage_tut_03";
        public const string DefaultEnvironment = "Gym";
        public const int DefaultTargetScore = 11;

        public static readonly string[] AllMetaSceneNames =
        {
            MainMenuSceneName,
            PvECampaignSceneName,
            PvPArenaSceneName,
            ShopScoutingSceneName,
            PlayerManagementSceneName,
            PlayerUpgradeSceneName,
            InventoryVaultSceneName
        };

        public static MetaMatchMode Mode { get; private set; } = MetaMatchMode.None;
        public static bool IsMetaMatchActive => Mode != MetaMatchMode.None;
        public static int TutorialInitialStageIndex { get; private set; }
        public static bool IsActiveStageTutorial { get; private set; }
        public static int ActiveTutorialStageIndex { get; private set; } = -1;
        public static string ActiveCourtSceneName { get; private set; } = SharedGameplayStageSceneName;

        public static string StageId { get; private set; }
        public static int PvpStake { get; private set; }
        public static PvpRivalData PvpRival { get; private set; }
        public static string PvpRivalId => PvpRival != null ? PvpRival.id : null;

        public static string PlayerCharacterId { get; private set; }
        public static string PlayerName { get; private set; } = "PLAYER";
        public static string PlayerClass { get; private set; } = "WS";
        public static string PlayerRarity { get; private set; } = "C";
        public static int PlayerJerseyNumber { get; private set; } = 7;

        public static string OpponentName { get; private set; } = "OPPONENT";
        public static string OpponentClass { get; private set; } = "MB";
        public static string OpponentRarity { get; private set; } = "D";
        public static int OpponentJerseyNumber { get; private set; } = 19;

        public static CharacterSimStats PlayerStats { get; private set; }
        public static CharacterSimStats OpponentStats { get; private set; }
        public static string Environment { get; private set; } = DefaultEnvironment;
        public static int TargetScore { get; private set; } = DefaultTargetScore;

        public static bool MatchSettled { get; private set; }
        public static MatchSettlementResult LastPvESettlement { get; private set; }
        public static PvPSettlementResult LastPvPSettlement { get; private set; }

        public static MetaReturnPanel PendingReturnPanel { get; set; } = MetaReturnPanel.Home;
        public static MetaReturnPanel ReturnPanelOnExit
        {
            get => PendingReturnPanel;
            set => PendingReturnPanel = value;
        }
        public static string PendingInspectCharacterId { get; set; }
        public static bool PendingOpenSettingsModal { get; set; }
        public static string SelectedCharacterId { get; set; }
        public static string SelectedStageId { get; set; }
        public static string SelectedMaterialKey { get; set; }
        public static System.Func<string, bool, bool> CustomSceneLoader { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRuntimeSession()
        {
            Mode = MetaMatchMode.None;
            TutorialInitialStageIndex = 0;
            IsActiveStageTutorial = false;
            ActiveTutorialStageIndex = -1;
            ActiveCourtSceneName = SharedGameplayStageSceneName;
            StageId = null;
            PvpStake = 0;
            PvpRival = null;
            PlayerCharacterId = null;
            PlayerName = "PLAYER";
            PlayerClass = "WS";
            PlayerRarity = "C";
            PlayerJerseyNumber = 7;
            OpponentName = "OPPONENT";
            OpponentClass = "MB";
            OpponentRarity = "D";
            OpponentJerseyNumber = 19;
            PlayerStats = default;
            OpponentStats = default;
            Environment = DefaultEnvironment;
            TargetScore = DefaultTargetScore;
            MatchSettled = false;
            LastPvESettlement = null;
            LastPvPSettlement = null;
            PendingReturnPanel = MetaReturnPanel.Home;
            PendingInspectCharacterId = null;
            PendingOpenSettingsModal = false;
            SelectedCharacterId = null;
            SelectedStageId = null;
            SelectedMaterialKey = null;
            CustomSceneLoader = null;
        }

        public static bool IsMetaSceneName(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName)) return false;
            for (int i = 0; i < AllMetaSceneNames.Length; i++)
            {
                if (string.Equals(sceneName, AllMetaSceneNames[i], System.StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        public static string GetTutorialStageSceneName(int stageIndex)
        {
            if (stageIndex <= 0) return TutorialStage1SceneName;
            if (stageIndex == 1) return TutorialStage2SceneName;
            return TutorialStage3SceneName;
        }

        public static string GetTutorialPvEStageId(int tutorialStageIndex)
        {
            if (tutorialStageIndex <= 0) return TutorialPvEStage1Id;
            if (tutorialStageIndex == 1) return TutorialPvEStage2Id;
            return TutorialPvEStage3Id;
        }

        public static bool TryGetTutorialStageIndexFromSceneName(string sceneName, out int stageIndex)
        {
            if (!string.IsNullOrWhiteSpace(sceneName))
            {
                if (string.Equals(sceneName, TutorialStage1SceneName, System.StringComparison.OrdinalIgnoreCase))
                {
                    stageIndex = 0;
                    return true;
                }
                if (string.Equals(sceneName, TutorialStage2SceneName, System.StringComparison.OrdinalIgnoreCase))
                {
                    stageIndex = 1;
                    return true;
                }
                if (string.Equals(sceneName, TutorialStage3SceneName, System.StringComparison.OrdinalIgnoreCase))
                {
                    stageIndex = 2;
                    return true;
                }
            }

            stageIndex = -1;
            return false;
        }

        public static bool IsTutorialStageSceneName(string sceneName)
        {
            return TryGetTutorialStageIndexFromSceneName(sceneName, out _);
        }

        public static bool IsCourtSceneName(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName)) return false;
            return string.Equals(sceneName, LegacyCourtSceneName, System.StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(sceneName, SharedGameplayStageSceneName, System.StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(sceneName, GameplaySceneName, System.StringComparison.OrdinalIgnoreCase) ||
                   IsTutorialStageSceneName(sceneName);
        }

        public static string ResolveLoadableCourtSceneName(string preferredCourtSceneName)
        {
            if (!string.IsNullOrWhiteSpace(preferredCourtSceneName) &&
                Application.CanStreamedLevelBeLoaded(preferredCourtSceneName))
            {
                return preferredCourtSceneName;
            }

            if (Application.CanStreamedLevelBeLoaded(GameplaySceneName))
            {
                return GameplaySceneName;
            }

            return LegacyCourtSceneName;
        }

        public static string GetSceneNameForReturnPanel(MetaReturnPanel panel)
        {
            switch (panel)
            {
                case MetaReturnPanel.CharacterCollection:
                    return PlayerManagementSceneName;
                case MetaReturnPanel.CharacterUpgrade:
                    return PlayerUpgradeSceneName;
                case MetaReturnPanel.GachaRecruitment:
                    return ShopScoutingSceneName;
                case MetaReturnPanel.PvEStageSelect:
                    return PvECampaignSceneName;
                case MetaReturnPanel.PvPArenaLobby:
                    return PvPArenaSceneName;
                case MetaReturnPanel.Settings:
                case MetaReturnPanel.Home:
                default:
                    return MainMenuSceneName;
            }
        }

        public static bool ConfigurePvEMatch(SpikeMetaDataService service, string stageId, out string error)
        {
            if (service == null) service = SpikeMetaDataService.Instance;
            service.EnsureInitialized();

            StageBaseData stage = service.BaseData.GetStage(stageId);
            if (stage == null)
            {
                error = $"Stage '{stageId}' not found.";
                return false;
            }

            StageProgressData progress = service.GetStageProgress(stage.id);
            if (progress != null && !progress.unlocked)
            {
                error = $"{stage.name} is still locked.";
                return false;
            }

            PopulateEquippedPlayerFromService(service);
            Mode = MetaMatchMode.PvE;
            StageId = stage.id;
            IsActiveStageTutorial = stage.isTutorialStage;
            ActiveTutorialStageIndex = stage.isTutorialStage ? Mathf.Clamp(stage.tutorialStageIndex, 0, 2) : -1;
            TutorialInitialStageIndex = stage.isTutorialStage ? ActiveTutorialStageIndex : 0;
            ActiveCourtSceneName = !string.IsNullOrWhiteSpace(stage.sceneName)
                ? stage.sceneName
                : (stage.isTutorialStage ? GetTutorialStageSceneName(ActiveTutorialStageIndex) : SharedGameplayStageSceneName);
            PvpStake = 0;
            PvpRival = null;
            OpponentName = stage.opponentName;
            OpponentClass = stage.DisplayOpponentClassCode;
            OpponentRarity = stage.opponentRarity;
            OpponentJerseyNumber = stage.opponentJerseyNumber;
            OpponentStats = stage.GetOpponentStats();
            Environment = string.IsNullOrWhiteSpace(stage.environment) ? DefaultEnvironment : stage.environment;
            TargetScore = service.BaseData.matchRules != null
                ? Mathf.Max(1, service.BaseData.matchRules.targetScore)
                : DefaultTargetScore;
            MatchSettled = false;
            LastPvESettlement = null;
            LastPvPSettlement = null;
            error = null;
            return true;
        }

        public static bool TryConfigureAndStakePvPMatch(
            SpikeMetaDataService service,
            string rivalId,
            int stakeDiamonds,
            out string error)
        {
            if (service == null) service = SpikeMetaDataService.Instance;
            service.EnsureInitialized();

            PvpRivalData rival = service.BaseData.GetPvpRival(rivalId);
            if (rival == null && service.BaseData.pvpRivals != null && service.BaseData.pvpRivals.Count > 0)
            {
                rival = service.BaseData.pvpRivals[UnityEngine.Random.Range(0, service.BaseData.pvpRivals.Count)];
            }

            if (rival == null)
            {
                error = "No PvP rival profiles available.";
                return false;
            }

            if (!service.TryBeginPvPStake(stakeDiamonds, out error))
            {
                return false;
            }

            PopulateEquippedPlayerFromService(service);
            int minStake = service.BaseData.matchRules != null ? service.BaseData.matchRules.pvpMinStake : 3;

            Mode = MetaMatchMode.PvP;
            StageId = null;
            IsActiveStageTutorial = false;
            ActiveTutorialStageIndex = -1;
            TutorialInitialStageIndex = 0;
            ActiveCourtSceneName = SharedGameplayStageSceneName;
            PvpStake = stakeDiamonds;
            PvpRival = rival;
            OpponentName = rival.name;
            OpponentClass = rival.DisplayClassCode;
            OpponentRarity = rival.rarity;
            OpponentJerseyNumber = rival.jerseyNumber;
            OpponentStats = rival.GetScaledStats(stakeDiamonds, minStake);
            Environment = string.IsNullOrWhiteSpace(rival.environment) ? "Stadium" : rival.environment;
            TargetScore = service.BaseData.matchRules != null
                ? Mathf.Max(1, service.BaseData.matchRules.targetScore)
                : DefaultTargetScore;
            MatchSettled = false;
            LastPvESettlement = null;
            LastPvPSettlement = null;
            return true;
        }

        private static void PopulateEquippedPlayerFromService(SpikeMetaDataService service)
        {
            OwnedCharacterData equippedOwned = service.GetEquippedOwnedCharacter();
            CharacterBaseData equippedBase = service.GetEquippedBaseCharacter();

            PlayerCharacterId = equippedOwned != null ? equippedOwned.characterId : SpikeMetaDataService.DefaultStarterEquippedId;
            PlayerName = equippedBase != null ? equippedBase.name : "K. TANAKA";
            PlayerClass = equippedBase != null ? equippedBase.DisplayClassCode : "WS";
            PlayerRarity = equippedBase != null ? equippedBase.rarity : "C";
            PlayerJerseyNumber = equippedBase != null ? equippedBase.jerseyNumber : 7;
            PlayerStats = equippedOwned != null
                ? equippedOwned.ToSimStats()
                : new CharacterSimStats(132f, 118f, 128f, 134f);
        }

        public static void ConfigureTutorialMatch(int initialStageIndex = 0, MetaReturnPanel returnPanel = MetaReturnPanel.Home)
        {
            ClearActiveMatch(resetNativeStats: true);
            int clampedIndex = Mathf.Clamp(initialStageIndex, 0, 2);
            string tutStageId = GetTutorialPvEStageId(clampedIndex);

            SpikeMetaDataService svc = SpikeMetaDataService.Instance;
            if (svc != null)
            {
                svc.EnsureInitialized();
                StageProgressData prog = svc.GetStageProgress(tutStageId);
                if (prog != null && !prog.unlocked)
                {
                    prog.unlocked = true;
                }
                if (ConfigurePvEMatch(svc, tutStageId, out _))
                {
                    ReturnPanelOnExit = returnPanel;
                    return;
                }
                PopulateEquippedPlayerFromService(svc);
            }

            Mode = MetaMatchMode.PvE;
            StageId = tutStageId;
            IsActiveStageTutorial = true;
            ActiveTutorialStageIndex = clampedIndex;
            TutorialInitialStageIndex = clampedIndex;
            ActiveCourtSceneName = GetTutorialStageSceneName(clampedIndex);
            ReturnPanelOnExit = returnPanel;
            PvpStake = 0;
            PvpRival = null;
            OpponentName = "COACH TANAKA";
            OpponentClass = "Se";
            OpponentRarity = "C";
            OpponentJerseyNumber = 20;
            Environment = DefaultEnvironment;
            TargetScore = DefaultTargetScore;
            MatchSettled = false;
            LastPvESettlement = null;
            LastPvPSettlement = null;
        }

        public static void LaunchInteractiveTutorial(int initialStageIndex = 0, MetaReturnPanel returnPanel = MetaReturnPanel.Home)
        {
            ConfigureTutorialMatch(initialStageIndex, returnPanel);
            LoadGameplayScene();
        }

        public static void LoadTutorialStageScene(int stageIndex)
        {
            MetaReturnPanel preservedReturnPanel = ReturnPanelOnExit;
            ConfigureTutorialMatch(stageIndex, preservedReturnPanel);
            LoadGameplayScene();
        }

        public static bool ApplySessionStatsToNative()
        {
            if (!IsMetaMatchActive) return false;
            if (Mode == MetaMatchMode.Tutorial || (Mode == MetaMatchMode.PvE && IsActiveStageTutorial)) return true;
            bool okPlayer = SpikeNativeBridge.TrySetCharacterStats(
                SpikeNativeBridge.PLAYER_ENTITY_ID,
                PlayerStats.attack,
                PlayerStats.defense,
                PlayerStats.speed,
                PlayerStats.jump);
            bool okOpponent = SpikeNativeBridge.TrySetCharacterStats(
                SpikeNativeBridge.OPPONENT_ENTITY_ID,
                OpponentStats.attack,
                OpponentStats.defense,
                OpponentStats.speed,
                OpponentStats.jump);
            return okPlayer && okOpponent;
        }

        public static void SettleActiveMatch(SpikeMetaDataService service, int playerScore, int opponentScore)
        {
            if (!IsMetaMatchActive || MatchSettled) return;
            if (Mode == MetaMatchMode.Tutorial)
            {
                LastPvESettlement = null;
                LastPvPSettlement = null;
                return;
            }
            if (service == null) service = SpikeMetaDataService.Instance;

            MatchSettled = true;
            if (Mode == MetaMatchMode.PvE)
            {
                LastPvESettlement = service.SettlePvEMatch(StageId, playerScore, opponentScore);
                LastPvPSettlement = null;
            }
            else if (Mode == MetaMatchMode.PvP)
            {
                LastPvPSettlement = service.SettlePvPMatch(PvpStake, playerScore, opponentScore);
                LastPvESettlement = null;
            }
        }

        public static void PrepareRematchInCurrentMode(SpikeMetaDataService service, out bool canRematch, out string error)
        {
            if (service == null) service = SpikeMetaDataService.Instance;
            if (Mode == MetaMatchMode.PvE && !string.IsNullOrEmpty(StageId))
            {
                canRematch = ConfigurePvEMatch(service, StageId, out error);
                return;
            }
            if (Mode == MetaMatchMode.PvP && PvpRival != null && PvpStake > 0)
            {
                canRematch = TryConfigureAndStakePvPMatch(service, PvpRival.id, PvpStake, out error);
                return;
            }
            canRematch = false;
            error = "No active match configuration to rematch.";
        }

        public static void ClearActiveMatch(bool resetNativeStats = true, SpikeMetaDataService service = null)
        {
            if (Mode == MetaMatchMode.PvP && !MatchSettled)
            {
                (service ?? SpikeMetaDataService.Instance).ForfeitActivePvPEscrow();
            }

            Mode = MetaMatchMode.None;
            TutorialInitialStageIndex = 0;
            IsActiveStageTutorial = false;
            ActiveTutorialStageIndex = -1;
            ActiveCourtSceneName = SharedGameplayStageSceneName;
            StageId = null;
            PvpStake = 0;
            PvpRival = null;
            MatchSettled = false;
            LastPvESettlement = null;
            LastPvPSettlement = null;
            SpikeNativeBridge.SetTutorialMode(false, false, false);
            SpikeSettingsService.Instance?.ApplyNativeSpikeAssist();
            if (resetNativeStats)
            {
                SpikeNativeBridge.TryResetCharacterStats();
            }
        }

        public static MetaReturnPanel ConsumePendingReturnPanel(out string inspectCharacterId)
        {
            MetaReturnPanel panel = PendingReturnPanel;
            inspectCharacterId = PendingInspectCharacterId;
            PendingReturnPanel = MetaReturnPanel.Home;
            PendingInspectCharacterId = null;
            return panel;
        }

        public static void LoadGameplayScene()
        {
            string targetCourtScene = (Mode == MetaMatchMode.PvE && !string.IsNullOrWhiteSpace(ActiveCourtSceneName))
                ? ActiveCourtSceneName
                : GameplaySceneName;
            if (CustomSceneLoader != null && CustomSceneLoader(targetCourtScene, true))
            {
                return;
            }

            string resolvedScene = ResolveLoadableCourtSceneName(targetCourtScene);
            Time.timeScale = 1f;
            SceneManager.LoadScene(resolvedScene);
        }

        public static void ReturnToMainMenu(MetaReturnPanel targetPanel, string inspectCharacterId = null)
        {
            PendingReturnPanel = targetPanel;
            string resolvedInspect = inspectCharacterId ?? PlayerCharacterId;
            PendingInspectCharacterId = resolvedInspect;
            if (!string.IsNullOrEmpty(resolvedInspect))
            {
                SelectedCharacterId = resolvedInspect;
            }
            if (targetPanel == MetaReturnPanel.Settings)
            {
                PendingOpenSettingsModal = true;
            }

            string targetSceneName = Application.CanStreamedLevelBeLoaded(GetSceneNameForReturnPanel(targetPanel))
                ? GetSceneNameForReturnPanel(targetPanel)
                : MainMenuSceneName;

            ClearActiveMatch(resetNativeStats: true);
            if (CustomSceneLoader != null && CustomSceneLoader(targetSceneName, false))
            {
                return;
            }
            Time.timeScale = 1f;
            SceneManager.LoadScene(targetSceneName);
        }
    }
}

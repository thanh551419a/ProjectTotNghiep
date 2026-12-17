using System;
using System.Collections.Generic;
using Spike.Meta;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Spike.UI.Meta
{
    /// <summary>
    /// Implemented by scene presenters that own local modal overlays (e.g. Boss Details, Rates/Gacha Reveal,
    /// Breakthrough Bonus, or Gameplay Pause/Forfeit) so Escape / Android Back closes the topmost modal first.
    /// </summary>
    public interface IMetaEscapeHandler
    {
        bool TryHandleEscape();
    }

    /// <summary>
    /// Persistent Scene Router placed in each of the 6 dedicated Meta .unity scenes:
    /// MainMenu, PvECampaign, PvPArena, ShopScouting, PlayerManagement, and InventoryVault.
    /// Exposes public parameterless methods so every navigation Button.onClick can be wired
    /// directly as a persistent UnityEvent in Unity's Inspector.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SpikeSceneRouter : MonoBehaviour
    {
        public static string ExitGameDialogTitle => SpikeLocalization.Tr("THOÁT TRÒ CHƠI?", "EXIT GAME?");
        public static string ExitGameDialogBody => SpikeLocalization.Tr("Bạn có chắc muốn thoát The Spike Cross?", "Are you sure you want to quit The Spike Cross?");
        public static string ExitGameConfirmLabel => SpikeLocalization.Tr("THOÁT", "EXIT");

        public static string PeekPreviousSceneName()
        {
            if (NavigationHistory.Count == 0) return null;
            string activeName = SceneManager.GetActiveScene().name;
            foreach (string candidate in NavigationHistory)
            {
                if (!string.IsNullOrEmpty(candidate) &&
                    !string.Equals(candidate, activeName, StringComparison.OrdinalIgnoreCase))
                {
                    return candidate;
                }
            }
            return null;
        }
        private const float LobbyBgmFadeInSeconds = 0.55f;

        private static readonly Stack<string> NavigationHistory = new Stack<string>();
        private static readonly List<IMetaEscapeHandler> RegisteredEscapeHandlers = new List<IMetaEscapeHandler>(4);
        private static bool hasPendingAccountLevelUp;
        private static int pendingAccountLevelUpNewLevel;
        private static int pendingAccountLevelUpDiamonds;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticHistory()
        {
            NavigationHistory.Clear();
            RegisteredEscapeHandlers.Clear();
            hasPendingAccountLevelUp = false;
            pendingAccountLevelUpNewLevel = 0;
            pendingAccountLevelUpDiamonds = 0;
            LastEditModeNavigatedScene = null;
            Instance = null;
        }

        public static SpikeSceneRouter Instance { get; private set; }
        public static string LastEditModeNavigatedScene { get; private set; }

        public static void RegisterEscapeHandler(IMetaEscapeHandler handler)
        {
            if (handler == null) return;
            RegisteredEscapeHandlers.Remove(handler);
            RegisteredEscapeHandlers.Add(handler);
        }

        public static void UnregisterEscapeHandler(IMetaEscapeHandler handler)
        {
            if (handler == null) return;
            RegisteredEscapeHandlers.Remove(handler);
        }

        public static void QueuePendingAccountLevelUp(int newLevel, int diamondsEarned)
        {
            if (newLevel <= 1) return;
            hasPendingAccountLevelUp = true;
            pendingAccountLevelUpNewLevel = newLevel;
            pendingAccountLevelUpDiamonds = Mathf.Max(1, diamondsEarned);
        }

        public static bool TryConsumePendingAccountLevelUp(out int newLevel, out int diamondsEarned)
        {
            if (!hasPendingAccountLevelUp)
            {
                newLevel = 0;
                diamondsEarned = 0;
                return false;
            }

            hasPendingAccountLevelUp = false;
            newLevel = pendingAccountLevelUpNewLevel;
            diamondsEarned = pendingAccountLevelUpDiamonds;
            pendingAccountLevelUpNewLevel = 0;
            pendingAccountLevelUpDiamonds = 0;
            return true;
        }

        public static void ClearPendingAccountLevelUp()
        {
            hasPendingAccountLevelUp = false;
            pendingAccountLevelUpNewLevel = 0;
            pendingAccountLevelUpDiamonds = 0;
        }

        [SerializeField] private string sceneTitle = "HOME";
        [SerializeField] private SpikeTopHudBarView topHudBar;
        [SerializeField] private SpikeSharedModalsPresenter sharedModals;

        public SpikeTopHudBarView TopHudBar => topHudBar;
        public SpikeSharedModalsPresenter SharedModals => sharedModals;
        public string SceneTitle => sceneTitle;

        public void AssignEditorReferences(
            string configuredTitle,
            SpikeTopHudBarView hud,
            SpikeSharedModalsPresenter modals)
        {
            sceneTitle = configuredTitle;
            topHudBar = hud;
            sharedModals = modals;
        }

        private void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;

            EnsureCameraBackground();
            SpikeMetaVisualFactory.EnsureEventSystemExists();
            SpikeSceneSlideTransition.EnsureHookRegistered();

            SpikeMetaDataService svc = SpikeMetaDataService.Instance;
            svc.EnsureInitialized();

            if (string.IsNullOrEmpty(SpikeMetaSession.SelectedCharacterId) ||
                svc.BaseData.GetCharacter(SpikeMetaSession.SelectedCharacterId) == null)
            {
                SpikeMetaSession.SelectedCharacterId = svc.PlayerData.equippedCharacterId;
            }

            if (topHudBar == null)
            {
                topHudBar = FindAnyObjectByType<SpikeTopHudBarView>(FindObjectsInactive.Include);
            }
            if (sharedModals == null)
            {
                sharedModals = FindAnyObjectByType<SpikeSharedModalsPresenter>(FindObjectsInactive.Include);
            }
        }

        private void Start()
        {
            SpikeMetaAudioController.EnsureInstance();
            SpikeMetaAudioController.SyncVolumesFromSave();
            SpikeMetaAudioController.StartLobbyBgm(LobbyBgmFadeInSeconds);

            Scene active = SceneManager.GetActiveScene();
            if (string.Equals(active.name, SpikeMetaSession.MainMenuSceneName, StringComparison.OrdinalIgnoreCase))
            {
                NavigationHistory.Clear();
            }

            MetaReturnPanel pending = SpikeMetaSession.ConsumePendingReturnPanel(out string inspectCharId);
            if (!string.IsNullOrEmpty(inspectCharId) &&
                SpikeMetaDataService.Instance.BaseData.GetCharacter(inspectCharId) != null)
            {
                SpikeMetaSession.SelectedCharacterId = inspectCharId;
            }

            if (SpikeMetaSession.PendingOpenSettingsModal || pending == MetaReturnPanel.Settings)
            {
                SpikeMetaSession.PendingOpenSettingsModal = false;
                OpenSettings();
                return;
            }

            if (pending != MetaReturnPanel.Home)
            {
                string expectedScene = SpikeMetaSession.GetSceneNameForReturnPanel(pending);
                if (!string.IsNullOrEmpty(expectedScene) &&
                    !string.Equals(active.name, expectedScene, StringComparison.OrdinalIgnoreCase) &&
                    Application.CanStreamedLevelBeLoaded(expectedScene))
                {
                    NavigateToScene(expectedScene, pushCurrentToHistory: false, slideRightToLeft: true);
                    return;
                }
            }

            TryShowQueuedAccountLevelUpModal();
        }

        public bool TryShowQueuedAccountLevelUpModal()
        {
            if (!TryConsumePendingAccountLevelUp(out int newLv, out int diamondsEarned))
            {
                return false;
            }

            if (sharedModals == null)
            {
                sharedModals = FindAnyObjectByType<SpikeSharedModalsPresenter>(FindObjectsInactive.Include);
            }
            if (sharedModals != null)
            {
                sharedModals.ShowAccountLevelUpModal(newLv, diamondsEarned);
                return true;
            }
            return false;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (!Input.GetKeyDown(KeyCode.Escape))
            {
                return;
            }

            HandleEscapeKey();
        }

        public bool HandleEscapeKey()
        {
            if (sharedModals == null)
            {
                sharedModals = FindAnyObjectByType<SpikeSharedModalsPresenter>(FindObjectsInactive.Include);
            }
            if (sharedModals != null && sharedModals.TryHandleEscapeClose())
            {
                return true;
            }

            for (int i = RegisteredEscapeHandlers.Count - 1; i >= 0; i--)
            {
                IMetaEscapeHandler handler = RegisteredEscapeHandlers[i];
                if (handler == null || (handler is UnityEngine.Object uo && uo == null))
                {
                    RegisteredEscapeHandlers.RemoveAt(i);
                    continue;
                }
                if (handler is MonoBehaviour mb && !mb.isActiveAndEnabled)
                {
                    continue;
                }
                if (handler.TryHandleEscape())
                {
                    return true;
                }
            }

            Scene active = SceneManager.GetActiveScene();
            if (IsMainMenuContext(active))
            {
                PromptExitGame();
                return true;
            }

            GoBack();
            return true;
        }

        private bool IsMainMenuContext(Scene active)
        {
            if (!Application.isPlaying)
            {
                return string.IsNullOrWhiteSpace(sceneTitle) ||
                       string.Equals(sceneTitle, "HOME", StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(sceneTitle, SpikeMetaSession.MainMenuSceneName, StringComparison.OrdinalIgnoreCase);
            }

            return string.Equals(active.name, SpikeMetaSession.MainMenuSceneName, StringComparison.OrdinalIgnoreCase);
        }

        public void PromptExitGame()
        {
            if (sharedModals == null)
            {
                sharedModals = FindAnyObjectByType<SpikeSharedModalsPresenter>(FindObjectsInactive.Include);
            }
            if (sharedModals != null)
            {
                SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Back);
                if (sharedModals.ConfirmCancelBtn != null)
                {
                    UnityEngine.UI.Text cancelLbl = sharedModals.ConfirmCancelBtn.GetComponentInChildren<UnityEngine.UI.Text>(true);
                    if (cancelLbl != null) cancelLbl.text = SpikeLocalization.Tr("HỦY", "CANCEL");
                }
                sharedModals.ShowConfirmModal(
                    ExitGameDialogTitle,
                    ExitGameDialogBody,
                    ExitGameConfirmLabel,
                    QuitApplication);
            }
        }

        private static void QuitApplication()
        {
            Application.Quit();
        }

        private static void EnsureCameraBackground()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                cam = FindAnyObjectByType<Camera>();
            }
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                camGo.tag = "MainCamera";
                cam = camGo.GetComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = 5f;
                camGo.transform.position = new Vector3(0f, 0f, -10f);
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = SpikeMetaVisualFactory.BgObsidian;
        }

        // =====================================================================
        // PERSISTENT INSPECTOR UNITYEVENT TARGETS (Button.onClick)
        // =====================================================================
        public void OpenMainMenu()
        {
            NavigationHistory.Clear();
            NavigateToScene(SpikeMetaSession.MainMenuSceneName, pushCurrentToHistory: false, slideRightToLeft: false);
        }

        public void OpenPvECampaign()
        {
            NavigateToScene(SpikeMetaSession.PvECampaignSceneName, pushCurrentToHistory: true, slideRightToLeft: true);
        }

        public void OpenPvPArena()
        {
            NavigateToScene(SpikeMetaSession.PvPArenaSceneName, pushCurrentToHistory: true, slideRightToLeft: true);
        }

        public void OpenShopScouting()
        {
            NavigateToScene(SpikeMetaSession.ShopScoutingSceneName, pushCurrentToHistory: true, slideRightToLeft: true);
        }

        public void OpenPlayerManagement()
        {
            NavigateToScene(SpikeMetaSession.PlayerManagementSceneName, pushCurrentToHistory: true, slideRightToLeft: true);
        }

        public void OpenPlayerManagementForCharacter(string characterId)
        {
            if (!string.IsNullOrEmpty(characterId))
            {
                SpikeMetaSession.SelectedCharacterId = characterId;
            }
            OpenPlayerManagement();
        }

        public void OpenPlayerUpgrade()
        {
            NavigateToScene(SpikeMetaSession.PlayerUpgradeSceneName, pushCurrentToHistory: true, slideRightToLeft: true);
        }

        public void OpenPlayerUpgradeForCharacter(string characterId)
        {
            if (!string.IsNullOrEmpty(characterId))
            {
                SpikeMetaSession.SelectedCharacterId = characterId;
            }
            OpenPlayerUpgrade();
        }

        public void OpenInventoryVault()
        {
            NavigateToScene(SpikeMetaSession.InventoryVaultSceneName, pushCurrentToHistory: true, slideRightToLeft: true);
        }

        public void OpenShopScoutingTab()
        {
            NavigationHistory.Clear();
            NavigateToScene(SpikeMetaSession.ShopScoutingSceneName, pushCurrentToHistory: false, slideRightToLeft: true);
        }

        public void OpenPlayerManagementTab()
        {
            NavigationHistory.Clear();
            NavigateToScene(SpikeMetaSession.PlayerManagementSceneName, pushCurrentToHistory: false, slideRightToLeft: true);
        }

        public void OpenInventoryVaultTab()
        {
            NavigationHistory.Clear();
            NavigateToScene(SpikeMetaSession.InventoryVaultSceneName, pushCurrentToHistory: false, slideRightToLeft: true);
        }

        public void GoBack()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Back);
            string activeName = SceneManager.GetActiveScene().name;

            while (NavigationHistory.Count > 0)
            {
                string prev = NavigationHistory.Pop();
                if (!string.IsNullOrEmpty(prev) &&
                    !string.Equals(prev, activeName, StringComparison.OrdinalIgnoreCase) &&
                    Application.CanStreamedLevelBeLoaded(prev))
                {
                    NavigateToScene(prev, pushCurrentToHistory: false, slideRightToLeft: false);
                    return;
                }
            }

            if (string.Equals(activeName, SpikeMetaSession.PlayerUpgradeSceneName, StringComparison.OrdinalIgnoreCase) &&
                Application.CanStreamedLevelBeLoaded(SpikeMetaSession.PlayerManagementSceneName))
            {
                NavigateToScene(SpikeMetaSession.PlayerManagementSceneName, pushCurrentToHistory: false, slideRightToLeft: false);
                return;
            }

            OpenMainMenu();
        }

        public void OpenSettings()
        {
            if (sharedModals == null)
            {
                sharedModals = FindAnyObjectByType<SpikeSharedModalsPresenter>(FindObjectsInactive.Include);
            }
            if (sharedModals != null)
            {
                sharedModals.OpenSettingsModal();
            }
        }

        public void ToggleFullScreen()
        {
            Screen.fullScreen = !Screen.fullScreen;
            if (topHudBar != null)
            {
                topHudBar.RefreshFullScreenLabel();
            }
        }

        public static void NavigateToScene(string targetSceneName, bool pushCurrentToHistory = true, bool slideRightToLeft = true)
        {
            if (string.IsNullOrWhiteSpace(targetSceneName)) return;

            Scene current = SceneManager.GetActiveScene();
            if (current.IsValid() && string.Equals(current.name, targetSceneName, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (string.Equals(targetSceneName, SpikeMetaSession.MainMenuSceneName, StringComparison.OrdinalIgnoreCase))
            {
                NavigationHistory.Clear();
            }
            else if (pushCurrentToHistory && current.IsValid() && !string.IsNullOrEmpty(current.name))
            {
                // Cap back-navigation to at most 1 non-MainMenu previous scene so history never stacks loops;
                // when entering from MainMenu, keep history empty so Back returns directly to MainMenu.
                NavigationHistory.Clear();
                if (!string.Equals(current.name, SpikeMetaSession.MainMenuSceneName, StringComparison.OrdinalIgnoreCase))
                {
                    NavigationHistory.Push(current.name);
                }
            }

            if (!Application.CanStreamedLevelBeLoaded(targetSceneName))
            {
                Debug.LogWarning($"[SpikeSceneRouter] Scene '{targetSceneName}' is not registered in Build Settings; falling back to MainMenu.");
                targetSceneName = SpikeMetaSession.MainMenuSceneName;
            }

            if (!Application.isPlaying)
            {
                LastEditModeNavigatedScene = targetSceneName;
                return;
            }

            SpikeSceneSlideTransition.LoadSceneWithSlide(targetSceneName, slideRightToLeft);
        }
    }
}

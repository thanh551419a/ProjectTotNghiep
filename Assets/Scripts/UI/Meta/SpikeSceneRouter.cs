using System;
using System.Collections.Generic;
using Spike.Meta;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Spike.UI.Meta
{
    /// <summary>
    /// Persistent Scene Router placed in each of the 6 dedicated Meta .unity scenes:
    /// MainMenu, PvECampaign, PvPArena, ShopScouting, PlayerManagement, and InventoryVault.
    /// Exposes public parameterless methods so every navigation Button.onClick can be wired
    /// directly as a persistent UnityEvent in Unity's Inspector.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SpikeSceneRouter : MonoBehaviour
    {
        private const float LobbyBgmFadeInSeconds = 0.55f;

        private static readonly Stack<string> NavigationHistory = new Stack<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticHistory()
        {
            NavigationHistory.Clear();
            Instance = null;
        }

        public static SpikeSceneRouter Instance { get; private set; }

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
                }
            }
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

            if (sharedModals != null && sharedModals.TryHandleEscapeClose())
            {
                return;
            }

            Scene active = SceneManager.GetActiveScene();
            if (!string.Equals(active.name, SpikeMetaSession.MainMenuSceneName, StringComparison.OrdinalIgnoreCase))
            {
                GoBack();
            }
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

            if (pushCurrentToHistory && current.IsValid() && !string.IsNullOrEmpty(current.name))
            {
                if (NavigationHistory.Count == 0 || !string.Equals(NavigationHistory.Peek(), current.name, StringComparison.OrdinalIgnoreCase))
                {
                    NavigationHistory.Push(current.name);
                }
            }

            if (!Application.CanStreamedLevelBeLoaded(targetSceneName))
            {
                Debug.LogWarning($"[SpikeSceneRouter] Scene '{targetSceneName}' is not registered in Build Settings; falling back to MainMenu.");
                targetSceneName = SpikeMetaSession.MainMenuSceneName;
            }

            SpikeSceneSlideTransition.LoadSceneWithSlide(targetSceneName, slideRightToLeft);
        }
    }
}

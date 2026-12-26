using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Native;
using Simulation;
using Spike.Meta;
using Spike.UI.Meta;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// P05 Meta Progression 100% Log-Only Acceptance Suite (M01..M10).
/// Zero screenshots/video, zero pollution of the user's real player_data.json or settings_config.json save files.
/// </summary>
public static class P05MetaProgressionAcceptanceTests
{
    private const string StandaloneStageKey = "SpikeP05StandaloneStage";
    private const string GameplayScenePath = "Assets/Resources/New Scene.unity";
    private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";

    private static int _editPass;
    private static int _editFail;
    private static int _playPass;
    private static int _playFail;
    private static int _playBlocked;

    private static bool _backupCaptured;
    private static bool _realSaveExisted;
    private static byte[] _realSaveBytes;
    private static string _realSavePath;
    private static bool _realSettingsExisted;
    private static byte[] _realSettingsBytes;
    private static string _realSettingsPath;

    private static int _smokeTick;
    private static int _smokeViewIndex;
    private static int _smokeErrorCount;
    private static string _firstSmokeError;
    private static bool _logHookActive;
    private static int _m08SlideStep;
    private static int _m08StepSubTick;
    private static double _m08StepStartTime;
    private static bool _m08DirectionalSlidesAllZero;

    private static readonly string[] AllDedicatedMetaSceneNames =
    {
        SpikeMetaSession.MainMenuSceneName,
        SpikeMetaSession.PvECampaignSceneName,
        SpikeMetaSession.PvPArenaSceneName,
        SpikeMetaSession.ShopScoutingSceneName,
        SpikeMetaSession.PlayerManagementSceneName,
        SpikeMetaSession.PlayerUpgradeSceneName,
        SpikeMetaSession.InventoryVaultSceneName
    };

    private static bool _wakePumpRunning;
    private static uint _mainThreadId;

    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool PostThreadMessage(uint idThread, uint msg, IntPtr wParam, IntPtr lParam);

    [InitializeOnLoadMethod]
    private static void RegisterStandaloneHooks()
    {
        _mainThreadId = GetCurrentThreadId();
        EditorApplication.update -= OnStandaloneEditorUpdate;
        EditorApplication.update += OnStandaloneEditorUpdate;
    }

    private static void EnsureWakePump()
    {
        if (_mainThreadId == 0) _mainThreadId = GetCurrentThreadId();
        if (_wakePumpRunning) return;
        _wakePumpRunning = true;
        var t = new System.Threading.Thread(() =>
        {
            while (_wakePumpRunning)
            {
                System.Threading.Thread.Sleep(4);
                if (_mainThreadId != 0)
                    PostThreadMessage(_mainThreadId, 0u, IntPtr.Zero, IntPtr.Zero);
            }
        })
        {
            IsBackground = true,
            Name = "SpikeP05QaWakePump"
        };
        t.Start();
    }

    [MenuItem("Spike/Run P05 Meta Progression Acceptance Tests")]
    public static void RunAll()
    {
        ResetCounters();
        RunDeterministicEditModeChecks(ref _editPass, ref _editFail);
        Debug.Log($"[META_QA_EDITMODE_SUMMARY] pass={_editPass},fail={_editFail}");

        if (EditorApplication.isPlaying)
        {
            RunM07NativeStatsBridgeChecks(ref _playPass, ref _playFail, ref _playBlocked);
            Debug.Log($"[META_QA_PLAYMODE_SUMMARY] pass={_playPass},fail={_playFail},blocked={_playBlocked}");
            Debug.Log($"[META_QA_SUMMARY] pass={_editPass + _playPass},fail={_editFail + _playFail},blocked={_playBlocked}");
            if (_editFail + _playFail > 0)
                throw new InvalidOperationException($"P05 Meta Progression acceptance failed ({_editFail + _playFail} failures).");
            return;
        }

        // Launch full automated PlayMode verification (New Scene native bridge -> MainMenu 6-scene smoke -> restore MainMenu)
        Application.runInBackground = true;
        EnsureWakePump();
        SyncCountersToSessionState();
        SessionState.SetInt(StandaloneStageKey, 1);
        SpikePlayModeStartSceneBootstrap.SuspendForAutomatedQa();
        EditorSceneManager.OpenScene(GameplayScenePath);
        EditorApplication.isPlaying = true;
    }

    public static void RunFromCli()
    {
        RunAll();
    }

    // =========================================================================
    // CLI INTEGRATION HOOKS FOR P04BallFeedbackAcceptanceTests
    // =========================================================================
    public static void RunEditModeSuiteForCli()
    {
        ResetCounters();
        RunDeterministicEditModeChecks(ref _editPass, ref _editFail);
        SyncCountersToSessionState();
        Debug.Log($"[META_QA_EDITMODE_SUMMARY] pass={_editPass},fail={_editFail}");
        if (_editFail > 0)
            SessionState.SetInt("SpikeQaFailed", SessionState.GetInt("SpikeQaFailed", 0) + _editFail);
    }

    public static void RunM07NativeStatsBridgeCheckForCli()
    {
        LoadCountersFromSessionState();
        RunM07NativeStatsBridgeChecks(ref _playPass, ref _playFail, ref _playBlocked);
        SyncCountersToSessionState();
        if (_playFail > 0)
            SessionState.SetInt("SpikeQaFailed", SessionState.GetInt("SpikeQaFailed", 0) + _playFail);
    }

    public static void BeginMainMenuPlayModeSmokeForCli()
    {
        LoadCountersFromSessionState();
        BackupRealPlayerSaveAndResetSingleton();
        SpikeMetaSession.ClearActiveMatch(resetNativeStats: false);
        SpikeMetaSession.PendingReturnPanel = MetaReturnPanel.Home;
        SpikeMetaSession.PendingInspectCharacterId = null;

        _smokeTick = 0;
        _smokeViewIndex = 0;
        _smokeErrorCount = 0;
        _firstSmokeError = null;
        _m08SlideStep = 0;
        _m08StepSubTick = 0;
        _m08StepStartTime = 0.0;
        _m08DirectionalSlidesAllZero = true;
        AttachSmokeLogHook(false);

        SpikePlayModeStartSceneBootstrap.SuspendForAutomatedQa();
        EditorSceneManager.OpenScene(MainMenuScenePath);
        EditorApplication.isPlaying = true;
    }

    /// <summary>
    /// Returns true once the MainMenu PlayMode smoke test has completed and requested PlayMode stop.
    /// </summary>
    public static bool TickMainMenuPlayModeSmokeForCli()
    {
        if (!EditorApplication.isPlaying)
            return false;

        Scene activeScene = SceneManager.GetActiveScene();
        if (!activeScene.IsValid() || !activeScene.isLoaded)
            return false;

        _smokeTick++;

        // Wait 12 ticks after PlayMode startup so any [RuntimeInitializeOnLoadMethod] hooks settle.
        if (_smokeTick < 12)
            return false;

        if (_smokeTick == 12)
        {
            LoadCountersFromSessionState();
            AttachSmokeLogHook(true);
            SpikeSceneSlideTransition.ForceImmediateLoadForTests = true;

            bool notHijacked = string.Equals(activeScene.name, SpikeMetaSession.MainMenuSceneName, StringComparison.OrdinalIgnoreCase) &&
                               SpikeSimulationManager.Instance == null;
            Check("M07: Opening MainMenu.unity in PlayMode is NOT hijacked into New Scene.unity by P02ActionButtonBootstrap",
                notHijacked, ref _playPass, ref _playFail);

            SpikeSceneRouter router = SpikeSceneRouter.Instance ?? UnityEngine.Object.FindAnyObjectByType<SpikeSceneRouter>();
            MainMenuScenePresenter homePresenter = UnityEngine.Object.FindAnyObjectByType<MainMenuScenePresenter>();
            bool hasPersistentHomeEvents = homePresenter != null &&
                                           homePresenter.PlayPvETicketBtn != null &&
                                           homePresenter.PlayPvETicketBtn.onClick.GetPersistentEventCount() > 0 &&
                                           homePresenter.PlayPvPCardBtn != null &&
                                           homePresenter.PlayPvPCardBtn.onClick.GetPersistentEventCount() > 0 &&
                                           homePresenter.ShopScoutingBtn != null &&
                                           homePresenter.ShopScoutingBtn.onClick.GetPersistentEventCount() > 0 &&
                                           homePresenter.PlayerManagementBtn != null &&
                                           homePresenter.PlayerManagementBtn.onClick.GetPersistentEventCount() > 0 &&
                                           homePresenter.InventoryVaultBtn != null &&
                                           homePresenter.InventoryVaultBtn.onClick.GetPersistentEventCount() > 0;

            Check("M07: MainMenu.unity contains serialized SpikeSceneRouter + MainMenuScenePresenter with persistent Inspector Button.onClick UnityEvents",
                router != null && homePresenter != null && hasPersistentHomeEvents, ref _playPass, ref _playFail);

            bool noSeparateFloatingTutorialBtn = homePresenter != null &&
                                                 (homePresenter.InteractiveTutorialBtn == null ||
                                                  !homePresenter.InteractiveTutorialBtn.gameObject.activeSelf);
            Check("M14: MainMenu.unity keeps the 5 persistent hub buttons clean without spawning a separate floating Btn_InteractiveTutorial (Tutorial is PvE Stages 01..03)",
                hasPersistentHomeEvents && noSeparateFloatingTutorialBtn, ref _playPass, ref _playFail);

            bool allScenesRegistered = true;
            for (int i = 0; i < AllDedicatedMetaSceneNames.Length; i++)
            {
                allScenesRegistered &= Application.CanStreamedLevelBeLoaded(AllDedicatedMetaSceneNames[i]);
            }
            Check($"M07: EditorBuildSettings registers all {AllDedicatedMetaSceneNames.Length} dedicated serialized Meta .unity scenes",
                allScenesRegistered, ref _playPass, ref _playFail);

            SpikeMetaAudioController lobbyAudio = SpikeMetaAudioController.Instance ?? SpikeMetaAudioController.EnsureInstance();
            SpikeSceneSlideTransition shutter = SpikeSceneSlideTransition.EnsureInstance();
            Check("M08: Lobby BGM starts in MainMenu (IsLobbyBgmPlaying == true) and SpikeSceneSlideTransition shutter + CustomSceneLoader initialize cleanly",
                lobbyAudio != null && lobbyAudio.IsLobbyBgmPlaying && shutter != null && SpikeMetaSession.CustomSceneLoader != null,
                ref _playPass, ref _playFail);
            return false;
        }

        // Cycle through all 6 dedicated .unity Meta scenes (10 ticks per scene)
        int viewStepTick = _smokeTick - 13;
        int totalViewPhaseTicks = AllDedicatedMetaSceneNames.Length * 10;
        if (viewStepTick < totalViewPhaseTicks)
        {
            int idx = viewStepTick / 10;
            int subTick = viewStepTick % 10;
            string targetSceneName = AllDedicatedMetaSceneNames[idx];

            if (subTick == 0)
            {
                _smokeViewIndex = idx;
                SpikeSceneSlideTransition.ForceImmediateLoadForTests = true;
                if (!string.Equals(activeScene.name, targetSceneName, StringComparison.OrdinalIgnoreCase))
                {
                    SpikeSceneRouter.NavigateToScene(targetSceneName, pushCurrentToHistory: true, slideRightToLeft: true);
                }
            }
            else if (subTick == 7)
            {
                bool sceneMatched = string.Equals(activeScene.name, targetSceneName, StringComparison.OrdinalIgnoreCase) &&
                                    SpikeSimulationManager.Instance == null;
                bool presenterValid = VerifySerializedMetaScenePresenterAndEvents(targetSceneName);
                Check($"M07/M09: Dedicated Meta scene [{targetSceneName}.unity] loads cleanly with serialized Presenter & persistent Button.onClick events",
                    sceneMatched && presenterValid && _smokeErrorCount == 0, ref _playPass, ref _playFail);
            }
            return false;
        }

        // Return to MainMenu.unity and verify Settings Modal persistent open/save/close
        int modalPhaseTick = viewStepTick - totalViewPhaseTicks;
        if (modalPhaseTick == 0)
        {
            SpikeSceneSlideTransition.ForceImmediateLoadForTests = true;
            SpikeSceneRouter.NavigateToScene(SpikeMetaSession.MainMenuSceneName, pushCurrentToHistory: false, slideRightToLeft: false);
            return false;
        }

        if (modalPhaseTick < 12)
        {
            return false;
        }

        if (modalPhaseTick == 12)
        {
            SpikeSceneRouter router = SpikeSceneRouter.Instance ?? UnityEngine.Object.FindAnyObjectByType<SpikeSceneRouter>();
            router?.OpenSettings();
            return false;
        }

        if (modalPhaseTick == 15)
        {
            SpikeSharedModalsPresenter modals = SpikeSharedModalsPresenter.Instance ?? UnityEngine.Object.FindAnyObjectByType<SpikeSharedModalsPresenter>(FindObjectsInactive.Include);
            RectTransform settingsModal = modals != null ? modals.SettingsModalRoot : null;
            bool opened = settingsModal != null && settingsModal.gameObject.activeSelf;
            Check("M07: Settings modal opens cleanly from SharedSystemModals prefab in MainMenu.unity",
                opened, ref _playPass, ref _playFail);

            Button saveCloseBtn = modals != null ? modals.SaveAndCloseBtn : null;
            if (saveCloseBtn != null)
            {
                saveCloseBtn.onClick.Invoke();
            }
            return false;
        }

        if (modalPhaseTick == 18)
        {
            SpikeSharedModalsPresenter modals = SpikeSharedModalsPresenter.Instance ?? UnityEngine.Object.FindAnyObjectByType<SpikeSharedModalsPresenter>(FindObjectsInactive.Include);
            RectTransform settingsModal = modals != null ? modals.SettingsModalRoot : null;
            bool closed = settingsModal != null && !settingsModal.gameObject.activeSelf;
            Check("M07: Settings modal saves and closes cleanly via persistent SaveAndCloseBtn UnityEvent",
                closed, ref _playPass, ref _playFail);

            bool wipeCallbackExecuted = false;
            SpikeSceneSlideTransition.ForceImmediateLoadForTests = true;
            try
            {
                SpikeSceneSlideTransition.PlayShutterWipe("M08 SHUTTER CHECK", slideRightToLeft: true, onCovered: () => wipeCallbackExecuted = true);
            }
            finally
            {
                SpikeSceneSlideTransition.ForceImmediateLoadForTests = false;
            }

            SpikeMetaAudioController audioCtrl = SpikeMetaAudioController.EnsureInstance();
            SpikeMetaAudioController.StartLobbyBgm(0f);
            bool bgmWasPlaying = audioCtrl != null && audioCtrl.IsLobbyBgmPlaying;
            SpikeMetaAudioController.StopLobbyBgm(0f);
            bool bgmStoppedForCourt = audioCtrl != null && !audioCtrl.IsLobbyBgmPlaying;
            SpikeMetaAudioController.StartLobbyBgm(0f);
            bool bgmResumedInHub = audioCtrl != null && audioCtrl.IsLobbyBgmPlaying;

            Check("M08: StopLobbyBgm stops Lobby BGM cleanly for court transition, StartLobbyBgm resumes, and SpikeSceneSlideTransition shutter wipe executes cleanly",
                wipeCallbackExecuted && bgmWasPlaying && bgmStoppedForCourt && bgmResumedInHub, ref _playPass, ref _playFail);

            Check($"M07: Full 6-scene serialized navigation + Settings + M08 audio/shutter smoke run produced 0 runtime errors/exceptions (errors={_smokeErrorCount}{(_firstSmokeError != null ? ": " + _firstSmokeError : string.Empty)})",
                _smokeErrorCount == 0, ref _playPass, ref _playFail);

            SyncCountersToSessionState();
            AttachSmokeLogHook(false);
            EditorApplication.isPlaying = false;
            return true;
        }

        return false;
    }

    private static bool VerifySerializedMetaScenePresenterAndEvents(string sceneName)
    {
        SpikeSceneRouter router = SpikeSceneRouter.Instance ?? UnityEngine.Object.FindAnyObjectByType<SpikeSceneRouter>();
        SpikeTopHudBarView topHud = UnityEngine.Object.FindAnyObjectByType<SpikeTopHudBarView>();
        if (router == null || topHud == null || topHud.SettingsButton == null || topHud.SettingsButton.onClick.GetPersistentEventCount() == 0)
            return false;

        if (string.Equals(sceneName, SpikeMetaSession.MainMenuSceneName, StringComparison.OrdinalIgnoreCase))
        {
            var p = UnityEngine.Object.FindAnyObjectByType<MainMenuScenePresenter>();
            return p != null && p.PlayPvETicketBtn != null && p.PlayPvETicketBtn.onClick.GetPersistentEventCount() > 0;
        }
        if (string.Equals(sceneName, SpikeMetaSession.PvECampaignSceneName, StringComparison.OrdinalIgnoreCase))
        {
            var p = UnityEngine.Object.FindAnyObjectByType<PvECampaignScenePresenter>();
            return p != null && p.StartStageBtn != null && p.StartStageBtn.onClick.GetPersistentEventCount() > 0 &&
                   p.OppDetailsBtn != null && p.OppDetailsBtn.onClick.GetPersistentEventCount() > 0;
        }
        if (string.Equals(sceneName, SpikeMetaSession.PvPArenaSceneName, StringComparison.OrdinalIgnoreCase))
        {
            var p = UnityEngine.Object.FindAnyObjectByType<PvPArenaScenePresenter>();
            return p != null && p.EnterArenaBtn != null && p.EnterArenaBtn.onClick.GetPersistentEventCount() > 0;
        }
        if (string.Equals(sceneName, SpikeMetaSession.ShopScoutingSceneName, StringComparison.OrdinalIgnoreCase))
        {
            var p = UnityEngine.Object.FindAnyObjectByType<ShopScoutingScenePresenter>();
            return p != null && p.ScoutOneBtn != null && p.ScoutOneBtn.onClick.GetPersistentEventCount() > 0 &&
                   p.ScoutTenBtn != null && p.ScoutTenBtn.onClick.GetPersistentEventCount() > 0;
        }
        if (string.Equals(sceneName, SpikeMetaSession.PlayerManagementSceneName, StringComparison.OrdinalIgnoreCase))
        {
            var p = UnityEngine.Object.FindAnyObjectByType<PlayerManagementScenePresenter>();
            return p != null && p.ScoutNewBtn != null && p.ScoutNewBtn.onClick.GetPersistentEventCount() > 0 &&
                   p.OwnedCards != null && p.OwnedCards.Length == 18 &&
                   p.OwnedCards[0].button != null && p.OwnedCards[0].button.onClick.GetPersistentEventCount() > 0;
        }
        if (string.Equals(sceneName, SpikeMetaSession.PlayerUpgradeSceneName, StringComparison.OrdinalIgnoreCase))
        {
            var p = UnityEngine.Object.FindAnyObjectByType<PlayerUpgradeScenePresenter>();
            return p != null && p.CommitUpgradeBtn != null && p.CommitUpgradeBtn.onClick.GetPersistentEventCount() > 0 &&
                   p.BreakthroughBtn != null && p.BreakthroughBtn.onClick.GetPersistentEventCount() > 0 &&
                   p.EquipBtn != null && p.EquipBtn.onClick.GetPersistentEventCount() > 0 &&
                   p.StatRows != null && p.StatRows.Length == 4 &&
                   p.StatRows[0].plusStepBtn != null && p.StatRows[0].plusStepBtn.onClick.GetPersistentEventCount() > 0;
        }
        if (string.Equals(sceneName, SpikeMetaSession.InventoryVaultSceneName, StringComparison.OrdinalIgnoreCase))
        {
            var p = UnityEngine.Object.FindAnyObjectByType<InventoryVaultScenePresenter>();
            return p != null && p.ExecuteFusionBtn != null && p.ExecuteFusionBtn.onClick.GetPersistentEventCount() > 0;
        }
        return false;
    }

    public static void FinalizeMainMenuSmokeAndRestoreNewSceneForCli()
    {
        LoadCountersFromSessionState();
        AttachSmokeLogHook(false);
        SpikeMetaSession.ClearActiveMatch(resetNativeStats: false);
        RestoreRealPlayerSaveAndResetSingleton();
        SpikePlayModeStartSceneBootstrap.RestoreAfterAutomatedQa();

        Scene activeScene = SceneManager.GetActiveScene();
        string startScenePath = EditorSceneManager.playModeStartScene != null
            ? AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
            : string.Empty;
        string playerSavePath = Path.Combine(Application.persistentDataPath, SpikeMetaDataService.PlayerSaveFileName);
        bool restoredMainMenuOk = activeScene.IsValid() &&
                                  string.Equals(activeScene.path, MainMenuScenePath, StringComparison.OrdinalIgnoreCase) &&
                                  (!SpikePlayModeStartSceneBootstrap.StartFromMainMenuEnabled ||
                                   string.Equals(startScenePath, MainMenuScenePath, StringComparison.OrdinalIgnoreCase)) &&
                                  File.Exists(playerSavePath);
        Check("M07: Restores Assets/Scenes/MainMenu.unity, playModeStartScene, and initial player_data.json cleanly after MainMenu smoke verification",
            restoredMainMenuOk, ref _playPass, ref _playFail);
        SyncCountersToSessionState();

        if (_playFail > 0)
            SessionState.SetInt("SpikeQaFailed", SessionState.GetInt("SpikeQaFailed", 0) + _playFail);

        Debug.Log($"[META_QA_PLAYMODE_SUMMARY] pass={_playPass},fail={_playFail},blocked={_playBlocked}");
        Debug.Log($"[META_QA_SUMMARY] pass={_editPass + _playPass},fail={_editFail + _playFail},blocked={_playBlocked}");
    }

    private static void OnStandaloneEditorUpdate()
    {
        int stage = SessionState.GetInt(StandaloneStageKey, 0);
        if (stage == 0) return;

        Application.runInBackground = true;
        EditorApplication.QueuePlayerLoopUpdate();

        if (stage == 1 && EditorApplication.isPlaying)
        {
            SpikeSimulationManager manager = SpikeSimulationManager.Instance;
            if (manager != null && manager.State == SpikeSimulationManager.RunState.Running)
            {
                LoadCountersFromSessionState();
                SessionState.SetInt(StandaloneStageKey, 2);
                RunM07NativeStatsBridgeChecks(ref _playPass, ref _playFail, ref _playBlocked);
                SyncCountersToSessionState();
                EditorApplication.isPlaying = false;
            }
        }
        else if (stage == 2 && !EditorApplication.isPlaying)
        {
            SessionState.SetInt(StandaloneStageKey, 3);
            BeginMainMenuPlayModeSmokeForCli();
        }
        else if (stage == 3 && EditorApplication.isPlaying)
        {
            if (TickMainMenuPlayModeSmokeForCli())
            {
                SessionState.SetInt(StandaloneStageKey, 4);
            }
        }
        else if (stage == 4 && !EditorApplication.isPlaying)
        {
            SessionState.SetInt(StandaloneStageKey, 0);
            FinalizeMainMenuSmokeAndRestoreNewSceneForCli();
            SpikePlayModeStartSceneBootstrap.LogEditorStateVerification();
            int totalFail = _editFail + _playFail;
            if (Application.isBatchMode)
            {
                _wakePumpRunning = false;
                EditorApplication.Exit(totalFail > 0 ? 1 : 0);
            }
        }
    }

    // =========================================================================
    // M01 .. M08 DETERMINISTIC SUITE (ZERO USER SAVE POLLUTION)
    // =========================================================================
    private static void RunDeterministicEditModeChecks(ref int pass, ref int fail)
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "SpikeMetaQa_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            RunEditGroup("M01", ref pass, ref fail, (ref int p, ref int f) => CheckM01_BaseDataSchemaAndIntegrity(tempDir, ref p, ref f));
            RunEditGroup("M02", ref pass, ref fail, (ref int p, ref int f) => CheckM02_BaseVsPlayerDataIsolation(tempDir, ref p, ref f));
            RunEditGroup("M03", ref pass, ref fail, (ref int p, ref int f) => CheckM03_GachaAndSharedBreakthroughPool(tempDir, ref p, ref f));
            RunEditGroup("M04", ref pass, ref fail, (ref int p, ref int f) => CheckM04_DualCostStatUpgrade(tempDir, ref p, ref f));
            RunEditGroup("M05", ref pass, ref fail, (ref int p, ref int f) => CheckM05_PvE11PointRulesAndFirst3StarDiamond(tempDir, ref p, ref f));
            RunEditGroup("M06", ref pass, ref fail, (ref int p, ref int f) => CheckM06_PvPStakeSettlementAndEscrowForfeit(tempDir, ref p, ref f));
            RunEditGroup("M08", ref pass, ref fail, (ref int p, ref int f) => CheckM08_LobbyAudioButtonSfxAndSlideHooks(ref p, ref f));
            RunEditGroup("M09", ref pass, ref fail, (ref int p, ref int f) => CheckM09_RecruitTenAndBreakthroughStoneInventory(tempDir, ref p, ref f));
            RunEditGroup("M10", ref pass, ref fail, (ref int p, ref int f) => CheckM10_PersistentSettingsConfigAcrossLoadsRestartsAndSaveReset(tempDir, ref p, ref f));
            RunEditGroup("M11", ref pass, ref fail, (ref int p, ref int f) => CheckM11_CorruptSaveBakRecoveryAndCrashEscrow(tempDir, ref p, ref f));
            RunEditGroup("M12", ref pass, ref fail, (ref int p, ref int f) => CheckM12_Phase5UiUxTouchToggleEscapePriorityAndSettingsDiscard(tempDir, ref p, ref f));
            RunEditGroup("M13", ref pass, ref fail, (ref int p, ref int f) => CheckM13_UiMotionSettleSafetyAndCharacterVisualIdentity(tempDir, ref p, ref f));
            RunEditGroup("M14", ref pass, ref fail, (ref int p, ref int f) => CheckM14_DedicatedCourtScenesAndStageBackgroundContracts(ref p, ref f));
        }
        finally
        {
            SpikeMetaSession.ClearActiveMatch(resetNativeStats: false);
            try
            {
                if (Directory.Exists(tempDir))
                    Directory.Delete(tempDir, recursive: true);
            }
            catch
            {
                // Ignore temp cleanup locks
            }
        }
    }

    private delegate void EditCheckGroupAction(ref int pass, ref int fail);

    private static void RunEditGroup(string groupName, ref int pass, ref int fail, EditCheckGroupAction action)
    {
        try
        {
            action(ref pass, ref fail);
        }
        catch (Exception ex)
        {
            fail++;
            Debug.LogError($"[META_QA] FAIL: {groupName} threw {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}");
        }
    }

    private static SpikeMetaDataService CreateIsolatedService(string tempDir, string fileName, int seed = 20261127)
    {
        string savePath = Path.Combine(tempDir, fileName);
        var svc = new SpikeMetaDataService(null, savePath, enableDiskPersistence: true, randomSeed: seed);
        svc.EnsureInitialized();
        return svc;
    }

    // -------------------------------------------------------------------------
    // M01 — base_data.json Schema & Integrity
    // -------------------------------------------------------------------------
    private static void CheckM01_BaseDataSchemaAndIntegrity(string tempDir, ref int pass, ref int fail)
    {
        string streamingJsonPath = Path.Combine(Application.streamingAssetsPath, SpikeMetaDataService.BaseDataFileName);
        Check("M01: StreamingAssets/base_data.json exists on disk", File.Exists(streamingJsonPath), ref pass, ref fail);

        SpikeMetaDataService svc = CreateIsolatedService(tempDir, "m01_save.json");
        BaseDataRoot root = svc.BaseData;
        MatchRulesConfig rules = root != null ? root.matchRules : null;

        Check("M01: BaseDataRoot and MatchRulesConfig deserialize cleanly", root != null && rules != null, ref pass, ref fail);
        if (root == null || rules == null) return;

        Check($"M01: MatchRules exact contract (targetScore={rules.targetScore}==11, 3StarLost={rules.threeStarMaxLostPoints}==0, 2StarLost={rules.twoStarMaxLostPoints}==6, pvpStake={rules.pvpMinStake}..{rules.pvpMaxStake}, gachaCost={rules.gachaCostDiamonds}==1, maxBT={rules.maxBreakthroughTier}==5)",
            rules.targetScore == 11 &&
            rules.threeStarMaxLostPoints == 0 &&
            rules.twoStarMaxLostPoints == 6 &&
            rules.pvpMinStake == 3 &&
            rules.pvpMaxStake == 10 &&
            rules.gachaCostDiamonds == 1 &&
            rules.maxBreakthroughTier == 5,
            ref pass, ref fail);

        string[] expectedRarities = { "D-", "D", "D+", "C-", "C", "C+", "B-", "B", "B+", "A-", "A", "A+", "S", "SS" };
        float weightSum = 0f;
        bool all14Present = root.rarityConfigs != null && root.rarityConfigs.Count == 14;
        if (root.rarityConfigs != null)
        {
            for (int i = 0; i < root.rarityConfigs.Count; i++)
            {
                if (root.rarityConfigs[i] != null)
                    weightSum += root.rarityConfigs[i].gachaWeightPercent;
            }
            for (int i = 0; i < expectedRarities.Length; i++)
            {
                all14Present &= root.GetRarityConfig(expectedRarities[i]) != null;
            }
        }
        Check($"M01: 14 rarities (D-..SS) present and sum to 100.0% weight (count={root.rarityConfigs?.Count ?? 0}, sum={weightSum:F3}%)",
            all14Present && Mathf.Abs(weightSum - 100f) < 0.01f, ref pass, ref fail);

        int wsCount = 0;
        bool allWsAndJumpValid = root.characters != null && root.characters.Count == 36;
        int ssCharCount = 0;
        int sCharCount = 0;
        int bToAPlusCharCount = 0;
        bool ssTierValid = true;
        bool sTierStatsValid = true;
        bool bToAPlusRawSumValid = true;
        if (root.characters != null)
        {
            for (int i = 0; i < root.characters.Count; i++)
            {
                CharacterBaseData c = root.characters[i];
                if (c == null)
                {
                    allWsAndJumpValid = false;
                    continue;
                }
                bool isWs = string.Equals(c.position, "WS", StringComparison.OrdinalIgnoreCase);
                if (isWs) wsCount++;
                bool multiplesOf5 = (c.baseAttack % 5 == 0) && (c.baseDefense % 5 == 0) &&
                                    (c.baseSpeed % 5 == 0) && (c.baseJump % 5 == 0);
                allWsAndJumpValid &= isWs && c.baseJump >= 95 && multiplesOf5;

                int rawBaseSum = c.baseAttack + c.baseDefense + c.baseSpeed + c.baseJump;
                string r = (c.rarity ?? string.Empty).Trim().ToUpperInvariant();
                if (r == "SS")
                {
                    ssCharCount++;
                    ssTierValid &= rawBaseSum >= 520 &&
                                   svc.GetMaxUpgradePointPool(c) == 9990 &&
                                   svc.GetPerStatPointCap(c) == 200;
                }
                else if (r == "S")
                {
                    sCharCount++;
                    sTierStatsValid &= rawBaseSum >= 410 && rawBaseSum <= 460 &&
                                       svc.GetMaxUpgradePointPool(c) == 300 &&
                                       svc.GetPerStatPointCap(c) == 200;
                }
                else if (r == "B" || r == "B+" || r == "A-" || r == "A" || r == "A+")
                {
                    bToAPlusCharCount++;
                    bToAPlusRawSumValid &= rawBaseSum >= 420 && rawBaseSum <= 460;
                }
            }
        }
        Check($"M01: 36 WS-position characters with baseJump >= 95 and multiples-of-5 base stats (wsCount={wsCount})",
            allWsAndJumpValid && wsCount == 36, ref pass, ref fail);

        RarityTierConfig ssTierCfg = root.GetRarityConfig("SS");
        RarityTierConfig sTierCfg = root.GetRarityConfig("S");
        string[] lowerRarities = { "D-", "D", "D+", "C-", "C", "C+", "B-", "B", "B+", "A-", "A", "A+" };
        bool sAndSsTierCeilingValid = ssTierCfg != null &&
                                      sTierCfg != null &&
                                      ssTierCfg.statCap == 250 &&
                                      ssTierCfg.maxUpgradePointPool >= 9000 &&
                                      sTierCfg.maxUpgradePointPool == 300 &&
                                      sTierCfg.statCap == 200 &&
                                      SpikeMetaDataService.UpgradeStepPoints == 10 &&
                                      SpikeMetaDataService.GlobalMaxUpgradeAttributeCap == 250;
        bool lowerTiersStrictlyBelowS = sTierCfg != null;
        for (int i = 0; i < lowerRarities.Length; i++)
        {
            RarityTierConfig lc = root.GetRarityConfig(lowerRarities[i]);
            if (lc == null)
            {
                lowerTiersStrictlyBelowS = false;
                break;
            }
            lowerTiersStrictlyBelowS &= lc.statCap >= 130 && lc.statCap <= 190 && lc.statCap < sTierCfg.statCap &&
                                        lc.maxUpgradePointPool >= 60 && lc.maxUpgradePointPool <= 240 &&
                                        lc.maxUpgradePointPool < sTierCfg.maxUpgradePointPool;
        }
        Check($"M01: SS/S/B..A+ tier ceilings valid (SS count={ssCharCount} cap=250; S count={sCharCount} pool=300 cap=200; B..A+ count={bToAPlusCharCount} raw=420..460, lower tiers 130..190 cap & 60..240 pool)",
            ssCharCount == 3 && sCharCount == 3 && bToAPlusCharCount > 0 &&
            ssTierValid && sTierStatsValid && bToAPlusRawSumValid &&
            sAndSsTierCeilingValid && lowerTiersStrictlyBelowS,
            ref pass, ref fail);

        Check($"M01: 11 PvE stages (3 Tutorial + 8 Boss) and 100 PvP rivals configured (stages={root.stages?.Count ?? 0}, rivals={root.pvpRivals?.Count ?? 0})",
            root.stages != null && root.stages.Count == 11 &&
            root.GetStage("stage_tut_01") != null &&
            root.GetStage("stage_tut_02") != null &&
            root.GetStage("stage_tut_03") != null &&
            root.GetStage("stage_01") != null &&
            root.pvpRivals != null && root.pvpRivals.Count == 100,
            ref pass, ref fail);

        int wsRoleCount = 0, mbRoleCount = 0, seRoleCount = 0;
        bool allRoleClassesValid = root.characters != null && root.characters.Count == 36;
        if (root.characters != null)
        {
            for (int i = 0; i < root.characters.Count; i++)
            {
                CharacterBaseData c = root.characters[i];
                if (c == null) { allRoleClassesValid = false; continue; }
                string code = c.DisplayClassCode;
                allRoleClassesValid &= code == "WS" || code == "MB" || code == "Se";
                if (c.RoleClass == CharacterRoleClass.WS) wsRoleCount++;
                else if (c.RoleClass == CharacterRoleClass.MB) mbRoleCount++;
                else if (c.RoleClass == CharacterRoleClass.Se) seRoleCount++;
            }
        }
        Check($"M01: CharacterRoleClass (WS, MB, Se) populated across all 36 athletes (WS={wsRoleCount}, MB={mbRoleCount}, Se={seRoleCount})",
            allRoleClassesValid && wsRoleCount == 13 && mbRoleCount == 13 && seRoleCount == 10 && (wsRoleCount + mbRoleCount + seRoleCount == 36),
            ref pass, ref fail);
    }

    // -------------------------------------------------------------------------
    // M02 — baseData vs playerData Isolation
    // -------------------------------------------------------------------------
    private static void CheckM02_BaseVsPlayerDataIsolation(string tempDir, ref int pass, ref int fail)
    {
        string savePath = Path.Combine(tempDir, "m02_isolation.json");
        var svc = new SpikeMetaDataService(null, savePath, enableDiskPersistence: true, randomSeed: 101);
        svc.EnsureInitialized();

        OwnedCharacterData owned = svc.GetEquippedOwnedCharacter();
        CharacterBaseData baseBefore = owned != null ? svc.BaseData.GetCharacter(owned.characterId) : null;
        Check("M02: Starter owned character and BaseData definition exist", owned != null && baseBefore != null, ref pass, ref fail);
        if (owned == null || baseBefore == null) return;

        string charId = owned.characterId;
        int origBaseAtk = baseBefore.baseAttack;
        int origBaseDef = baseBefore.baseDefense;
        int origBaseSpd = baseBefore.baseSpeed;
        int origBaseJmp = baseBefore.baseJump;

        svc.PlayerData.gold = 50000;
        svc.PlayerData.upgradeExp = 50000;
        svc.AddBreakthroughMaterial(baseBefore.position, baseBefore.rarity, 1);

        bool upgOk = svc.TryCommitUpgrade(charId, 1, 1, 0, 1, out _);
        bool btOk = svc.TryBreakthroughCharacter(charId, out BreakthroughResult btRes);

        CharacterBaseData baseAfter = svc.BaseData.GetCharacter(charId);
        bool baseUnchangedInMemory = baseAfter != null &&
                                     baseAfter.baseAttack == origBaseAtk &&
                                     baseAfter.baseDefense == origBaseDef &&
                                     baseAfter.baseSpeed == origBaseSpd &&
                                     baseAfter.baseJump == origBaseJmp;

        Check("M02: Stat upgrade (+10/step) + Breakthrough mutate OwnedCharacterData while BaseData.GetCharacter(id) remains 100% unchanged",
            upgOk && btOk && btRes.success &&
            owned.level == 4 && owned.SpentUpgradePoints == 30 && owned.breakthroughTier == 1 &&
            (owned.attack >= origBaseAtk + 10 && owned.jump >= origBaseJmp + 10) &&
            baseUnchangedInMemory,
            ref pass, ref fail);

        var reloadedSvc = new SpikeMetaDataService(null, savePath, enableDiskPersistence: true, randomSeed: 101);
        reloadedSvc.EnsureInitialized();
        OwnedCharacterData reloadedOwned = reloadedSvc.GetOwnedCharacter(charId);
        CharacterBaseData reloadedBase = reloadedSvc.BaseData.GetCharacter(charId);

        bool persistedIdentically = reloadedOwned != null &&
                                    reloadedOwned.level == owned.level &&
                                    reloadedOwned.attack == owned.attack &&
                                    reloadedOwned.defense == owned.defense &&
                                    reloadedOwned.speed == owned.speed &&
                                    reloadedOwned.jump == owned.jump &&
                                    reloadedOwned.breakthroughTier == owned.breakthroughTier &&
                                    reloadedOwned.bonusAtkFromBt == owned.bonusAtkFromBt &&
                                    reloadedOwned.bonusDefFromBt == owned.bonusDefFromBt &&
                                    reloadedOwned.bonusSpdFromBt == owned.bonusSpdFromBt &&
                                    reloadedOwned.bonusJmpFromBt == owned.bonusJmpFromBt &&
                                    reloadedBase != null &&
                                    reloadedBase.baseAttack == origBaseAtk &&
                                    reloadedBase.baseDefense == origBaseDef &&
                                    reloadedBase.baseSpeed == origBaseSpd &&
                                    reloadedBase.baseJump == origBaseJmp;

        Check("M02: Mutated playerData persists to JSON and reloads identically without altering BaseData",
            persistedIdentically, ref pass, ref fail);
    }

    // -------------------------------------------------------------------------
    // M03 — Gacha 1 Diamond + Shared "WS - <Rarity>" Breakthrough Material (+1..+5)
    // -------------------------------------------------------------------------
    private static void CheckM03_GachaAndSharedBreakthroughPool(string tempDir, ref int pass, ref int fail)
    {
        SpikeMetaDataService svc = CreateIsolatedService(tempDir, "m03_gacha.json", seed: 777);

        // 1) Unowned pull: clear owned list so any weighted roll is guaranteed unowned
        svc.PlayerData.ownedCharacters.Clear();
        svc.PlayerData.breakthroughMaterials.Clear();
        svc.PlayerData.diamonds = 10;

        RecruitmentOutcome newPull = svc.RecruitOne();
        bool unownedPullValid = newPull != null &&
                                newPull.success &&
                                !newPull.isDuplicate &&
                                svc.PlayerData.diamonds == 9 &&
                                newPull.ownedInstance != null &&
                                newPull.characterBase != null &&
                                newPull.ownedInstance.attack == newPull.characterBase.baseAttack &&
                                newPull.ownedInstance.defense == newPull.characterBase.baseDefense &&
                                newPull.ownedInstance.speed == newPull.characterBase.baseSpeed &&
                                newPull.ownedInstance.jump == newPull.characterBase.baseJump &&
                                newPull.ownedInstance.breakthroughTier == 0;
        Check("M03: Pulling an unowned athlete costs 1 Diamond and creates OwnedCharacterData with exact baseData stats",
            unownedPullValid, ref pass, ref fail);

        // 2) Duplicate pull: populate all catalog athletes at tier 0 so next pull is guaranteed owned & non-maxed
        svc.PlayerData.ownedCharacters.Clear();
        for (int i = 0; i < svc.BaseData.characters.Count; i++)
        {
            CharacterBaseData c = svc.BaseData.characters[i];
            if (c != null)
                svc.PlayerData.ownedCharacters.Add(OwnedCharacterData.CreateFromBase(c));
        }
        svc.PlayerData.breakthroughMaterials.Clear();
        svc.PlayerData.diamonds = 5;

        RecruitmentOutcome dupPull = svc.RecruitOne();
        string expectedDupKey = dupPull?.characterBase != null
            ? $"WS - {dupPull.characterBase.rarity.Trim().ToUpperInvariant()}"
            : string.Empty;
        bool duplicatePullValid = dupPull != null &&
                                  dupPull.success &&
                                  dupPull.isDuplicate &&
                                  !dupPull.overflowConverted &&
                                  svc.PlayerData.diamonds == 4 &&
                                  dupPull.materialAwarded == 1 &&
                                  string.Equals(dupPull.materialKey, expectedDupKey, StringComparison.Ordinal) &&
                                  svc.GetMaterialCount(expectedDupKey) == 1;
        Check($"M03: Pulling an already-owned athlete costs 1 Diamond and grants +1 shared material '{expectedDupKey}'",
            duplicatePullValid, ref pass, ref fail);

        // 3) Find two DIFFERENT WS athletes of the same rarity & verify shared pool + +1..+5 breakthrough & +6 block
        CharacterBaseData pairA = null;
        CharacterBaseData pairB = null;
        for (int i = 0; i < svc.BaseData.characters.Count && pairA == null; i++)
        {
            for (int j = i + 1; j < svc.BaseData.characters.Count; j++)
            {
                CharacterBaseData a = svc.BaseData.characters[i];
                CharacterBaseData b = svc.BaseData.characters[j];
                if (a != null && b != null &&
                    !string.Equals(a.id, b.id, StringComparison.Ordinal) &&
                    string.Equals(a.position, b.position, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(a.rarity, b.rarity, StringComparison.OrdinalIgnoreCase))
                {
                    pairA = a;
                    pairB = b;
                    break;
                }
            }
        }

        Check("M03: Catalog contains at least two distinct WS athletes sharing the same rarity",
            pairA != null && pairB != null, ref pass, ref fail);
        if (pairA == null || pairB == null) return;

        svc.PlayerData.breakthroughMaterials.Clear();
        string sharedKey = BreakthroughMaterialEntry.GetMaterialKey(pairA.position, pairA.rarity);
        svc.AddBreakthroughMaterial(pairA.position, pairA.rarity, 7);

        bool sharedBefore = string.Equals(pairA.MaterialKey, pairB.MaterialKey, StringComparison.Ordinal) &&
                            svc.GetMaterialCountForCharacter(pairA.id) == 7 &&
                            svc.GetMaterialCountForCharacter(pairB.id) == 7;

        bool btBOk = svc.TryBreakthroughCharacter(pairB.id, out BreakthroughResult btBRes);
        bool sharedAfterB = btBOk &&
                            btBRes.newTier == 1 &&
                            svc.GetMaterialCount(sharedKey) == 6 &&
                            svc.GetMaterialCountForCharacter(pairA.id) == 6;
        Check($"M03: Two distinct athletes ({pairA.id}, {pairB.id}) share exact '{sharedKey}' pool (7 -> 6 when {pairB.id} breaks through)",
            sharedBefore && sharedAfterB, ref pass, ref fail);

        RarityTierConfig rarityCfg = svc.BaseData.GetRarityConfig(pairA.rarity);
        int expectedPtsPerTier = rarityCfg != null ? rarityCfg.breakthroughRandomPointsPerTier : 4;
        OwnedCharacterData ownedA = svc.GetOwnedCharacter(pairA.id);
        int startSumStats = ownedA.attack + ownedA.defense + ownedA.speed + ownedA.jump;
        bool allFiveTiersValid = true;

        for (int expectedTier = 1; expectedTier <= 5; expectedTier++)
        {
            bool stepOk = svc.TryBreakthroughCharacter(pairA.id, out BreakthroughResult stepRes);
            int stepDeltaSum = stepRes.addedAttack + stepRes.addedDefense + stepRes.addedSpeed + stepRes.addedJump;
            allFiveTiersValid &= stepOk &&
                                 stepRes.success &&
                                 stepRes.previousTier == expectedTier - 1 &&
                                 stepRes.newTier == expectedTier &&
                                 stepRes.addedAttack >= 0 && stepRes.addedDefense >= 0 &&
                                 stepRes.addedSpeed >= 0 && stepRes.addedJump >= 0 &&
                                 stepDeltaSum == expectedPtsPerTier &&
                                 svc.GetMaterialCount(sharedKey) == (6 - expectedTier);
        }

        int finalSumStats = ownedA.attack + ownedA.defense + ownedA.speed + ownedA.jump;
        Check($"M03: TryBreakthroughCharacter advances 0 -> 1..5 consuming 1 '{sharedKey}' per tier and distributing {expectedPtsPerTier} random stat pts/tier (total +{finalSumStats - startSumStats})",
            allFiveTiersValid && ownedA.breakthroughTier == 5 && (finalSumStats - startSumStats) == expectedPtsPerTier * 5,
            ref pass, ref fail);

        // 1 material still remains (6 - 5 == 1); +6 must be blocked!
        bool sixthAttempt = svc.TryBreakthroughCharacter(pairA.id, out BreakthroughResult btBlocked6);
        Check("M03: Max Breakthrough tier +5 blocks +6 attempt without consuming remaining material",
            !sixthAttempt && !btBlocked6.success && ownedA.breakthroughTier == 5 && svc.GetMaterialCount(sharedKey) == 1,
            ref pass, ref fail);
    }

    // -------------------------------------------------------------------------
    // M04 — Dual-Cost +10/-10 Stat Upgrade, Limited Pool Exhaustion & Tier Stat Caps (200 vs <200)
    // -------------------------------------------------------------------------
    private static void CheckM04_DualCostStatUpgrade(string tempDir, ref int pass, ref int fail)
    {
        string savePath = Path.Combine(tempDir, "m04_upgrade.json");
        var svc = new SpikeMetaDataService(null, savePath, enableDiskPersistence: true, randomSeed: 202);
        svc.EnsureInitialized();

        OwnedCharacterData owned = svc.GetEquippedOwnedCharacter();
        string charId = owned.characterId;
        int origAtk = owned.attack;
        int origDef = owned.defense;
        int origLv = owned.level;
        svc.GetCharacterUpgradePoolInfo(charId, out int origSpent, out int origRem, out int maxPool, out _);

        svc.PlayerData.gold = 99999;
        svc.PlayerData.upgradeExp = 99999;
        UpgradePreviewResult costProbe = svc.PreviewUpgrade(charId, 1, 1, 0, 0);
        int reqGold = costProbe.goldCost;
        int reqExp = costProbe.upgradeExpCost;
        Check($"M04: Upgrade preview computes positive dual costs and +10 stat / -10 pool per step (stepSize={costProbe.stepSize}, goldCost={reqGold}, expCost={reqExp}, rem={origRem}->{costProbe.projectedRemainingPoints})",
            costProbe.canCommit &&
            costProbe.stepSize == SpikeMetaDataService.UpgradeStepPoints &&
            costProbe.pointsSpentInPreview == 20 &&
            costProbe.projectedAttack == origAtk + 10 &&
            costProbe.projectedDefense == origDef + 10 &&
            costProbe.projectedRemainingPoints == origRem - 20 &&
            reqGold > 0 && reqExp > 0, ref pass, ref fail);

        // Short Gold, sufficient EXP
        svc.PlayerData.gold = reqGold - 1;
        svc.PlayerData.upgradeExp = reqExp + 50;
        UpgradePreviewResult shortGoldPreview = svc.PreviewUpgrade(charId, 1, 1, 0, 0);
        bool shortGoldCommit = svc.TryCommitUpgrade(charId, 1, 1, 0, 0);
        Check("M04: Blocks upgrade when Gold is short even if Upgrade EXP is sufficient",
            !shortGoldPreview.canCommit && !shortGoldCommit && owned.attack == origAtk && svc.PlayerData.gold == reqGold - 1,
            ref pass, ref fail);

        // Sufficient Gold, short EXP
        svc.PlayerData.gold = reqGold + 50;
        svc.PlayerData.upgradeExp = reqExp - 1;
        UpgradePreviewResult shortExpPreview = svc.PreviewUpgrade(charId, 1, 1, 0, 0);
        bool shortExpCommit = svc.TryCommitUpgrade(charId, 1, 1, 0, 0);
        Check("M04: Blocks upgrade when Upgrade EXP is short even if Gold is sufficient",
            !shortExpPreview.canCommit && !shortExpCommit && owned.defense == origDef && svc.PlayerData.upgradeExp == reqExp - 1,
            ref pass, ref fail);

        // Both sufficient -> commits +10 per step, deducts -10 pool per step, & persists
        svc.PlayerData.gold = reqGold + 25;
        svc.PlayerData.upgradeExp = reqExp + 30;
        UpgradePreviewResult validPreview = svc.PreviewUpgrade(charId, 1, 1, 0, 0);
        bool validCommit = svc.TryCommitUpgrade(charId, 1, 1, 0, 0, out UpgradePreviewResult committedSummary);
        svc.GetCharacterUpgradePoolInfo(charId, out int afterSpent, out int afterRem, out _, out _);

        var verifyReload = new SpikeMetaDataService(null, savePath, enableDiskPersistence: true, randomSeed: 202);
        verifyReload.EnsureInitialized();
        OwnedCharacterData reloadedOwned = verifyReload.GetOwnedCharacter(charId);
        verifyReload.GetCharacterUpgradePoolInfo(charId, out int reloadSpent, out int reloadRem, out _, out _);

        Check("M04: Commits +10/-10 dual-cost upgrade and saves spent/remaining upgrade pool to JSON",
            validPreview.canCommit && validCommit && committedSummary.canCommit &&
            svc.PlayerData.gold == 25 && svc.PlayerData.upgradeExp == 30 &&
            owned.attack == origAtk + 10 && owned.defense == origDef + 10 && owned.level == origLv + 2 &&
            afterSpent == origSpent + 20 && afterRem == maxPool - 20 &&
            reloadedOwned != null && reloadedOwned.attack == origAtk + 10 && reloadedOwned.defense == origDef + 10 &&
            reloadedOwned.level == origLv + 2 && reloadSpent == afterSpent && reloadRem == afterRem &&
            verifyReload.PlayerData.gold == 25 && verifyReload.PlayerData.upgradeExp == 30,
            ref pass, ref fail);

        // Verify distinct per-attribute asymmetric pricing (ATK high Gold/low EXP vs JMP low Gold/high EXP)
        var costCfg = svc.BaseData.upgradeCostConfig ?? new UpgradeCostConfig();
        costCfg.ComputeSingleStepCost(StatAttributeKind.Attack, 100, 2, out int atkG, out int atkE);
        costCfg.ComputeSingleStepCost(StatAttributeKind.Defense, 100, 2, out int defG, out int defE);
        costCfg.ComputeSingleStepCost(StatAttributeKind.Speed, 100, 2, out int spdG, out int spdE);
        costCfg.ComputeSingleStepCost(StatAttributeKind.Jump, 100, 2, out int jmpG, out int jmpE);
        Check($"M04: Per-attribute asymmetric pricing distinct across ATK({atkG}G/{atkE}E), DEF({defG}G/{defE}E), SPD({spdG}G/{spdE}E), JMP({jmpG}G/{jmpE}E)",
            atkG > defG && defG > spdG && spdG > jmpG &&
            jmpE > spdE && spdE > defE && defE > atkE,
            ref pass, ref fail);

        // Verify post-upgrade stat downgrade (-1 step frees +10 pool at 0 cost, and blocks lowering below base+BT floor)
        bool downgradeOk = svc.TryCommitUpgrade(charId, -1, 0, 0, 0, out UpgradePreviewResult downSummary);
        bool blockedBelowFloor = !svc.PreviewUpgrade(charId, -1, 0, 0, 0).canCommit &&
                                 !svc.TryCommitUpgrade(charId, -1, 0, 0, 0);
        Check("M04: Post-upgrade downgrade (-1 step) frees +10 pool for 0 Gold/0 EXP and blocks lowering below base+BT floor",
            downgradeOk && downSummary.goldCost == 0 && downSummary.upgradeExpCost == 0 &&
            owned.attack == origAtk && owned.defense == origDef + 10 &&
            owned.SpentUpgradePoints == origSpent + 10 &&
            svc.PlayerData.gold == 25 && svc.PlayerData.upgradeExp == 30 &&
            blockedBelowFloor,
            ref pass, ref fail);

        CheckM04_PoolExhaustionAndTierCaps(tempDir, ref pass, ref fail);
    }

    private static void CheckM04_PoolExhaustionAndTierCaps(string tempDir, ref int pass, ref int fail)
    {
        SpikeMetaDataService svc = CreateIsolatedService(tempDir, "m04_caps_and_pool.json", seed: 204);
        svc.PlayerData.gold = 9999999;
        svc.PlayerData.upgradeExp = 9999999;

        CharacterBaseData sBase = null;
        CharacterBaseData cBase = null;
        for (int i = 0; i < svc.BaseData.characters.Count; i++)
        {
            CharacterBaseData cand = svc.BaseData.characters[i];
            if (cand == null) continue;
            if (sBase == null && string.Equals(cand.rarity, "S", StringComparison.OrdinalIgnoreCase))
                sBase = cand;
            if (cBase == null && string.Equals(cand.rarity, "C", StringComparison.OrdinalIgnoreCase))
                cBase = cand;
        }

        Check("M04: Catalog provides both S-rank and C-rank athletes for cap/pool verification",
            sBase != null && cBase != null, ref pass, ref fail);
        if (sBase == null || cBase == null) return;

        svc.PlayerData.ownedCharacters.Clear();
        OwnedCharacterData sOwned = OwnedCharacterData.CreateFromBase(sBase);
        OwnedCharacterData cOwned = OwnedCharacterData.CreateFromBase(cBase);
        svc.PlayerData.ownedCharacters.Add(sOwned);
        svc.PlayerData.ownedCharacters.Add(cOwned);
        svc.PlayerData.equippedCharacterId = sOwned.characterId;

        // 1) S-rank: statCap == 200, maxUpgradePointPool == 300 (30 steps)
        svc.GetCharacterUpgradePoolInfo(sBase.id, out int sSpent0, out int sRem0, out int sMaxPool, out int sPointCap);
        int atkStepsTo200 = (200 - sBase.baseAttack) / SpikeMetaDataService.UpgradeStepPoints;
        UpgradePreviewResult sAfterAtk200 = default;
        bool sAtkCapReached = atkStepsTo200 > 0 &&
                              svc.TryCommitUpgrade(sBase.id, atkStepsTo200, 0, 0, 0, out sAfterAtk200);
        UpgradePreviewResult sBlockedPast200 = svc.PreviewUpgrade(sBase.id, 1, 0, 0, 0);
        bool sRejectCommitPast200 = !svc.TryCommitUpgrade(sBase.id, 1, 0, 0, 0);

        Check($"M04: S-rank ({sBase.id}) pours {atkStepsTo200} steps into Attack to hit exact 200 cap (canAddAttackStep==false, +1 step blocked while {sAfterAtk200.currentRemainingPoints} pool pts remain)",
            sSpent0 == 0 && sRem0 == 300 && sMaxPool == 300 && sPointCap == 200 &&
            sAtkCapReached && sOwned.attack == 200 &&
            !sAfterAtk200.canAddAttackStep && sAfterAtk200.currentRemainingPoints == 300 - atkStepsTo200 * 10 &&
            !sBlockedPast200.canCommit && sRejectCommitPast200,
            ref pass, ref fail);

        // Spend the remaining steps across Def/Spd/Jmp to exhaust all 30 steps (300 points)
        int stepsLeft = (300 - sOwned.SpentUpgradePoints) / SpikeMetaDataService.UpgradeStepPoints;
        int defRoom = (200 - sOwned.defense) / SpikeMetaDataService.UpgradeStepPoints;
        int spdRoom = (200 - sOwned.speed) / SpikeMetaDataService.UpgradeStepPoints;
        int jmpRoom = (200 - sOwned.jump) / SpikeMetaDataService.UpgradeStepPoints;

        int useDef = Mathf.Min(stepsLeft, defRoom);
        stepsLeft -= useDef;
        int useSpd = Mathf.Min(stepsLeft, spdRoom);
        stepsLeft -= useSpd;
        int useJmp = Mathf.Min(stepsLeft, jmpRoom);
        stepsLeft -= useJmp;

        UpgradePreviewResult sExhaustedSummary = default;
        bool exhaustedCommitOk = stepsLeft == 0 &&
                                 svc.TryCommitUpgrade(sBase.id, 0, useDef, useSpd, useJmp, out sExhaustedSummary);
        svc.GetCharacterUpgradePoolInfo(sBase.id, out int sSpentFinal, out int sRemFinal, out _, out _);
        UpgradePreviewResult sZeroStepProbe = svc.PreviewUpgrade(sBase.id, 0, 0, 0, 0);
        bool sBlockedWhenPoolZero = !svc.TryCommitUpgrade(sBase.id, 0, 0, 0, 1) &&
                                    !svc.TryCommitUpgrade(sBase.id, 0, 0, 1, 0) &&
                                    !svc.TryCommitUpgrade(sBase.id, 0, 1, 0, 0);

        Check($"M04: Spending all 30 steps (300 pts) on S-rank ({sBase.id}) exhausts RemainingUpgradePoints==0, sets isPoolExhausted==true, and blocks all further upgrades",
            exhaustedCommitOk && sOwned.level == 31 &&
            sSpentFinal == 300 && sRemFinal == 0 &&
            sExhaustedSummary.isPoolExhausted && sZeroStepProbe.isPoolExhausted &&
            !sZeroStepProbe.canAddAttackStep && !sZeroStepProbe.canAddDefenseStep &&
            !sZeroStepProbe.canAddSpeedStep && !sZeroStepProbe.canAddJumpStep &&
            sBlockedWhenPoolZero,
            ref pass, ref fail);

        // 2) Lower-tier C-rank: statCap == 150 (< 200), stops at 150 even while RemainingUpgradePoints > 0
        svc.GetCharacterUpgradePoolInfo(cBase.id, out _, out int cRem0, out int cMaxPool, out int cStatCap);
        int cAtkStepsToCap = (cStatCap - cBase.baseAttack) / SpikeMetaDataService.UpgradeStepPoints;
        UpgradePreviewResult cAtCapSummary = default;
        bool cHitCapOk = cAtkStepsToCap > 0 &&
                         svc.TryCommitUpgrade(cBase.id, cAtkStepsToCap, 0, 0, 0, out cAtCapSummary);
        UpgradePreviewResult cZeroProbeAfterAtkCap = svc.PreviewUpgrade(cBase.id, 0, 0, 0, 0);
        bool cBlocksFurtherAtk = !svc.PreviewUpgrade(cBase.id, 1, 0, 0, 0).canCommit &&
                                 !svc.TryCommitUpgrade(cBase.id, 1, 0, 0, 0);

        Check($"M04: Lower-tier C-rank ({cBase.id}) has statCap={cStatCap} (<200) and stops Attack at {cOwned.attack}/{cStatCap} (canAddAttackStep==false) even while RemainingUpgradePoints={cAtCapSummary.currentRemainingPoints} > 0 (pool={cMaxPool}, initRem={cRem0})",
            cStatCap == 150 && cStatCap < 200 &&
            cHitCapOk && cOwned.attack <= cStatCap && (cOwned.attack + SpikeMetaDataService.UpgradeStepPoints > cStatCap) &&
            cAtCapSummary.currentRemainingPoints > 0 && !cAtCapSummary.isPoolExhausted &&
            !cZeroProbeAfterAtkCap.canAddAttackStep && cBlocksFurtherAtk &&
            (cZeroProbeAfterAtkCap.canAddDefenseStep || cZeroProbeAfterAtkCap.canAddSpeedStep || cZeroProbeAfterAtkCap.canAddJumpStep),
            ref pass, ref fail);

        // 3) Legacy saveVersion 1 -> saveVersion 2 migration check (preserves Breakthrough bonuses, resets legacy +1 stats cleanly to v2 base + BT, restores full pool)
        string legacyPath = Path.Combine(tempDir, "m04_legacy_v1_migration.json");
        string legacyV1Json =
            "{\n" +
            "  \"saveVersion\": 1,\n" +
            "  \"accountLevel\": 1,\n" +
            "  \"gold\": 55380,\n" +
            "  \"upgradeExp\": 74907,\n" +
            "  \"diamonds\": 12,\n" +
            "  \"equippedCharacterId\": \"" + sBase.id + "\",\n" +
            "  \"ownedCharacters\": [\n" +
            "    {\n" +
            "      \"characterId\": \"" + sBase.id + "\",\n" +
            "      \"level\": 111,\n" +
            "      \"attack\": 241,\n" +
            "      \"defense\": 210,\n" +
            "      \"speed\": 198,\n" +
            "      \"jump\": 203,\n" +
            "      \"breakthroughTier\": 1,\n" +
            "      \"bonusAtkFromBt\": 6,\n" +
            "      \"bonusDefFromBt\": 3,\n" +
            "      \"bonusSpdFromBt\": 1,\n" +
            "      \"bonusJmpFromBt\": 2\n" +
            "    }\n" +
            "  ]\n" +
            "}";
        File.WriteAllText(legacyPath, legacyV1Json);
        var migratedSvc = new SpikeMetaDataService(null, legacyPath, enableDiskPersistence: true, randomSeed: 205);
        migratedSvc.EnsureInitialized();
        OwnedCharacterData migratedS = migratedSvc.GetOwnedCharacter(sBase.id);
        migratedSvc.GetCharacterUpgradePoolInfo(sBase.id, out int migSpent, out int migRem, out int migMaxPool, out int migCap);
        string diskAfterMigration = File.Exists(legacyPath) ? File.ReadAllText(legacyPath) : string.Empty;

        Check($"M04: Legacy saveVersion 1 migrates cleanly to saveVersion {PlayerSaveData.CurrentSaveVersion} (resets over-cap v1 stats to v2 base + BT bonuses, level=1, pool=0/{migMaxPool}, cap={migCap}, writes migrated JSON)",
            migratedSvc.PlayerData.saveVersion == PlayerSaveData.CurrentSaveVersion &&
            migratedS != null && migratedS.level == 1 && migratedS.SpentUpgradePoints == 0 &&
            migratedS.attack == sBase.baseAttack + 6 &&
            migratedS.defense == sBase.baseDefense + 3 &&
            migratedS.speed == sBase.baseSpeed + 1 &&
            migratedS.jump == sBase.baseJump + 2 &&
            migSpent == 0 && migRem == 300 && migMaxPool == 300 && migCap == 200 &&
            diskAfterMigration.Contains($"\"saveVersion\": {PlayerSaveData.CurrentSaveVersion}"),
            ref pass, ref fail);

        // 4) Legacy saveVersion 1 character with valid upgraded stats reconstructs spent*Points without losing stats
        string validV1Path = Path.Combine(tempDir, "m04_valid_v1_upgraded_migration.json");
        int v1Atk = sBase.baseAttack + 20 + 4;
        int v1Def = sBase.baseDefense + 10 + 2;
        int v1Spd = sBase.baseSpeed + 0 + 1;
        int v1Jmp = sBase.baseJump + 30 + 3;
        string validV1Json =
            "{\n" +
            "  \"saveVersion\": 1,\n" +
            "  \"accountLevel\": 3,\n" +
            "  \"gold\": 4200,\n" +
            "  \"upgradeExp\": 1800,\n" +
            "  \"diamonds\": 15,\n" +
            "  \"equippedCharacterId\": \"" + sBase.id + "\",\n" +
            "  \"ownedCharacters\": [\n" +
            "    {\n" +
            "      \"characterId\": \"" + sBase.id + "\",\n" +
            "      \"level\": 7,\n" +
            "      \"attack\": " + v1Atk + ",\n" +
            "      \"defense\": " + v1Def + ",\n" +
            "      \"speed\": " + v1Spd + ",\n" +
            "      \"jump\": " + v1Jmp + ",\n" +
            "      \"breakthroughTier\": 1,\n" +
            "      \"bonusAtkFromBt\": 4,\n" +
            "      \"bonusDefFromBt\": 2,\n" +
            "      \"bonusSpdFromBt\": 1,\n" +
            "      \"bonusJmpFromBt\": 3\n" +
            "    }\n" +
            "  ]\n" +
            "}";
        File.WriteAllText(validV1Path, validV1Json);
        var validV1Svc = new SpikeMetaDataService(null, validV1Path, enableDiskPersistence: true, randomSeed: 206);
        validV1Svc.EnsureInitialized();
        OwnedCharacterData validMigrated = validV1Svc.GetOwnedCharacter(sBase.id);
        validV1Svc.GetCharacterUpgradePoolInfo(sBase.id, out int v1MigSpent, out int v1MigRem, out int v1MigMaxPool, out _);

        Check("M04: Valid saveVersion=1 character with upgraded stats migrates spent*Points (20/10/0/30, total=60, level=7) cleanly without losing stats or BT bonuses",
            validV1Svc.PlayerData.saveVersion == PlayerSaveData.CurrentSaveVersion &&
            validMigrated != null &&
            validMigrated.spentAtkPoints == 20 &&
            validMigrated.spentDefPoints == 10 &&
            validMigrated.spentSpdPoints == 0 &&
            validMigrated.spentJmpPoints == 30 &&
            validMigrated.SpentUpgradePoints == 60 &&
            validMigrated.level == 7 &&
            validMigrated.attack == v1Atk &&
            validMigrated.defense == v1Def &&
            validMigrated.speed == v1Spd &&
            validMigrated.jump == v1Jmp &&
            v1MigSpent == 60 &&
            v1MigRem == v1MigMaxPool - 60,
            ref pass, ref fail);
    }

    // -------------------------------------------------------------------------
    // M05 — 11-Point PvE Match Rules & First-Time 3-Star Diamond
    // -------------------------------------------------------------------------
    private static void CheckM05_PvE11PointRulesAndFirst3StarDiamond(string tempDir, ref int pass, ref int fail)
    {
        SpikeMetaDataService svc = CreateIsolatedService(tempDir, "m05_pve.json", seed: 303);

        // 0) Tutorial PvE stage auto-3-star guarantee (even when losing 9 points -> 11 - 9 still awards 3★ + full rewards + First-3-Star Diamond!)
        MatchSettlementResult tutAuto3Star = svc.SettlePvEMatch(SpikeMetaSession.TutorialPvEStage1Id, 11, 9);
        Check("M05: Tutorial PvE stage (stage_tut_01) forces auto-3★ on win even at 11 - 9, awarding full Gold + EXP + +1 First-Clear Diamond & unlocking stage_tut_02",
            tutAuto3Star != null && tutAuto3Star.playerWon && tutAuto3Star.starsEarned == 3 &&
            tutAuto3Star.goldEarned > 0 && tutAuto3Star.upgradeExpEarned > 0 &&
            tutAuto3Star.firstThreeStarDiamondEarned == 1 &&
            string.Equals(tutAuto3Star.unlockedNextStageId, SpikeMetaSession.TutorialPvEStage2Id, StringComparison.Ordinal),
            ref pass, ref fail);

        StageBaseData stage = svc.BaseData.GetStage("stage_01") ?? svc.BaseData.stages[svc.BaseData.stages.Count - 1];

        // 1) Loss (8 - 11) -> 0 stars, 0 rewards
        int g0 = svc.PlayerData.gold;
        int e0 = svc.PlayerData.upgradeExp;
        int d0 = svc.PlayerData.diamonds;
        MatchSettlementResult lossRes = svc.SettlePvEMatch(stage.id, 8, 11);
        Check("M05: PvE Loss (8 - 11) yields 0★ and 0 Gold/EXP/Diamond",
            !lossRes.playerWon && lossRes.starsEarned == 0 &&
            lossRes.goldEarned == 0 && lossRes.upgradeExpEarned == 0 &&
            lossRes.accountExpEarned == 0 && lossRes.TotalDiamondsEarned == 0 &&
            svc.PlayerData.gold == g0 && svc.PlayerData.upgradeExp == e0 && svc.PlayerData.diamonds == d0,
            ref pass, ref fail);

        // 2) Win 11 - 8 (>6 lost) -> 1 star, Gold ONLY (0 EXP, 0 stage Diamond)
        svc.PlayerData.accountExp = 0;
        g0 = svc.PlayerData.gold;
        e0 = svc.PlayerData.upgradeExp;
        d0 = svc.PlayerData.diamonds;
        MatchSettlementResult oneStar = svc.SettlePvEMatch(stage.id, 11, 8);
        Check("M05: PvE Win 11 - 8 (>6 lost) yields 1★ and Gold ONLY (0 EXP, 0 stage Diamond)",
            oneStar.playerWon && oneStar.starsEarned == 1 &&
            oneStar.goldEarned == stage.goldReward && oneStar.goldEarned > 0 &&
            oneStar.upgradeExpEarned == 0 && oneStar.accountExpEarned == 0 &&
            oneStar.firstThreeStarDiamondEarned == 0 && oneStar.TotalDiamondsEarned == 0 &&
            svc.PlayerData.gold == g0 + stage.goldReward && svc.PlayerData.upgradeExp == e0 && svc.PlayerData.diamonds == d0,
            ref pass, ref fail);

        // 3) Win 11 - 6 (<=6 lost) -> 2 stars, Gold + Upgrade EXP + Account EXP (0 stage Diamond)
        svc.PlayerData.accountLevel = 10; // High threshold so 2-star & 1st 3-star isolate stage diamond cleanly
        svc.PlayerData.accountExp = 0;
        g0 = svc.PlayerData.gold;
        e0 = svc.PlayerData.upgradeExp;
        d0 = svc.PlayerData.diamonds;
        MatchSettlementResult twoStar = svc.SettlePvEMatch(stage.id, 11, 6);
        Check("M05: PvE Win 11 - 6 (<=6 lost) yields 2★ and Gold + Upgrade EXP + Account EXP (0 stage Diamond)",
            twoStar.playerWon && twoStar.starsEarned == 2 &&
            twoStar.goldEarned == stage.goldReward &&
            twoStar.upgradeExpEarned == stage.upgradeExpReward && twoStar.upgradeExpEarned > 0 &&
            twoStar.accountExpEarned == stage.accountExpReward && twoStar.accountExpEarned > 0 &&
            twoStar.firstThreeStarDiamondEarned == 0 && twoStar.levelUpDiamondsEarned == 0 &&
            !svc.GetStageProgress(stage.id).threeStarDiamondClaimed &&
            svc.PlayerData.diamonds == d0,
            ref pass, ref fail);

        // 4) Win 11 - 0 (0 lost, 1st time) -> 3 stars, Gold + EXP + +1 first-clear Diamond (threeStarDiamondClaimed == true)
        svc.PlayerData.accountExp = 0;
        d0 = svc.PlayerData.diamonds;
        MatchSettlementResult firstThreeStar = svc.SettlePvEMatch(stage.id, 11, 0);
        Check("M05: PvE Win 11 - 0 (1st time) yields 3★ + Gold + EXP + +1 first-clear Diamond (threeStarDiamondClaimed == true)",
            firstThreeStar.playerWon && firstThreeStar.starsEarned == 3 &&
            firstThreeStar.goldEarned == stage.goldReward &&
            firstThreeStar.upgradeExpEarned == stage.upgradeExpReward &&
            firstThreeStar.firstThreeStarDiamondEarned == 1 &&
            svc.GetStageProgress(stage.id).threeStarDiamondClaimed &&
            svc.PlayerData.diamonds == d0 + 1,
            ref pass, ref fail);

        // 5) Replay 11 - 0 on same stage (2nd time) -> 3 stars, 0 stage Diamond, while Account EXP crossing threshold grants +1 Level-Up Diamond
        svc.PlayerData.accountLevel = 1;
        int reqForLv2 = svc.GetAccountExpRequiredForLevel(1);
        svc.PlayerData.accountExp = Mathf.Max(0, reqForLv2 - stage.accountExpReward + 10);
        d0 = svc.PlayerData.diamonds;
        MatchSettlementResult replayThreeStar = svc.SettlePvEMatch(stage.id, 11, 0);
        Check("M05: Replay 11 - 0 on same stage awards 0 stage Diamond (first-time-only) while Account Level-Up grants +1 Diamond",
            replayThreeStar.playerWon && replayThreeStar.starsEarned == 3 &&
            replayThreeStar.goldEarned == stage.goldReward &&
            replayThreeStar.upgradeExpEarned == stage.upgradeExpReward &&
            replayThreeStar.firstThreeStarDiamondEarned == 0 &&
            replayThreeStar.accountLevelsGained == 1 &&
            replayThreeStar.levelUpDiamondsEarned == 1 &&
            svc.PlayerData.accountLevel == 2 &&
            svc.PlayerData.diamonds == d0 + 1,
            ref pass, ref fail);
    }

    // -------------------------------------------------------------------------
    // M06 — PvP 3..10 Diamond Stake, Settlement & Mid-Match Forfeit Escrow
    // -------------------------------------------------------------------------
    private static void CheckM06_PvPStakeSettlementAndEscrowForfeit(string tempDir, ref int pass, ref int fail)
    {
        SpikeMetaDataService svc = CreateIsolatedService(tempDir, "m06_pvp.json", seed: 404);
        string rivalId = svc.BaseData.pvpRivals[0].id;

        svc.PlayerData.diamonds = 20;
        bool rejectBelowMin = !svc.TryBeginPvPStake(2, out _);
        bool rejectAboveMax = !svc.TryBeginPvPStake(11, out _);
        svc.PlayerData.diamonds = 4;
        bool rejectOverBalance = !svc.TryBeginPvPStake(5, out _);
        Check("M06: Rejects PvP stakes < 3, > 10, or > available Diamonds without deducting balance",
            rejectBelowMin && rejectAboveMax && rejectOverBalance &&
            svc.PlayerData.diamonds == 4 && svc.PlayerData.activePvpEscrowDiamonds == 0,
            ref pass, ref fail);

        // Stake 5 Win (11 - 7): deducts 5 upfront -> pays 10 (net +5)
        svc.PlayerData.diamonds = 10;
        bool startedWinMatch = SpikeMetaSession.TryConfigureAndStakePvPMatch(svc, rivalId, 5, out _);
        bool upfrontWinEscrow = startedWinMatch && svc.PlayerData.diamonds == 5 && svc.PlayerData.activePvpEscrowDiamonds == 5;
        SpikeMetaSession.SettleActiveMatch(svc, 11, 7);
        PvPSettlementResult winRes = SpikeMetaSession.LastPvPSettlement;
        SpikeMetaSession.ClearActiveMatch(resetNativeStats: false, service: svc);

        Check("M06: PvP Stake 5 deducts 5 upfront and 11 - 7 Win pays 10 Diamonds (net +5, balance 10 -> 15)",
            upfrontWinEscrow && winRes != null && winRes.valid && winRes.playerWon &&
            winRes.payoutDiamonds == 10 && winRes.netDiamondDelta == 5 &&
            svc.PlayerData.diamonds == 15 && svc.PlayerData.activePvpEscrowDiamonds == 0,
            ref pass, ref fail);

        // Stake 5 Loss (9 - 11): deducts 5 upfront -> pays 0 (net -5)
        bool startedLossMatch = SpikeMetaSession.TryConfigureAndStakePvPMatch(svc, rivalId, 5, out _);
        bool upfrontLossEscrow = startedLossMatch && svc.PlayerData.diamonds == 10 && svc.PlayerData.activePvpEscrowDiamonds == 5;
        SpikeMetaSession.SettleActiveMatch(svc, 9, 11);
        PvPSettlementResult lossRes = SpikeMetaSession.LastPvPSettlement;
        SpikeMetaSession.ClearActiveMatch(resetNativeStats: false, service: svc);

        Check("M06: PvP Stake 5 deducts 5 upfront and 9 - 11 Loss pays 0 Diamonds (net -5, balance 15 -> 10)",
            upfrontLossEscrow && lossRes != null && lossRes.valid && !lossRes.playerWon &&
            lossRes.payoutDiamonds == 0 && lossRes.netDiamondDelta == -5 &&
            svc.PlayerData.diamonds == 10 && svc.PlayerData.activePvpEscrowDiamonds == 0,
            ref pass, ref fail);

        // Mid-match quit (ClearActiveMatch before SettleActiveMatch) -> forfeits escrow cleanly
        bool startedForfeitMatch = SpikeMetaSession.TryConfigureAndStakePvPMatch(svc, rivalId, 5, out _);
        bool upfrontForfeitEscrow = startedForfeitMatch && svc.PlayerData.diamonds == 5 && svc.PlayerData.activePvpEscrowDiamonds == 5;
        SpikeMetaSession.ClearActiveMatch(resetNativeStats: false, service: svc);

        Check("M06: Mid-match quit via ClearActiveMatch forfeits upfront escrow cleanly (activePvpEscrowDiamonds == 0, balance == 5)",
            upfrontForfeitEscrow && !SpikeMetaSession.IsMetaMatchActive &&
            svc.PlayerData.activePvpEscrowDiamonds == 0 && svc.PlayerData.diamonds == 5,
            ref pass, ref fail);
    }

    // -------------------------------------------------------------------------
    // M08 — Lobby BGM, Polyphonic UI SFX & Slide Transition Smoke/Contract Check
    // -------------------------------------------------------------------------
    private static void CheckM08_LobbyAudioButtonSfxAndSlideHooks(ref int pass, ref int fail)
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        bool hadExistingAudio = SpikeMetaAudioController.Instance != null;
        float prevTimeScale = Time.timeScale;
        SpikeMetaAudioController audio = SpikeMetaAudioController.EnsureInstance();
        GameObject buttonHierarchyRoot = new GameObject("M08_ButtonIdempotencyProbe") { hideFlags = HideFlags.HideAndDontSave };

        float prevSavedBgm = SpikeMetaDataService.Instance.PlayerData.bgmVolume;
        float prevSavedSfx = SpikeMetaDataService.Instance.PlayerData.sfxVolume;
        bool hadQaSettingsOverride = SpikeSettingsService.Instance.IsQaOverrideActive;
        SpikeSettingsService.Instance.PushTemporaryQaOverride(new SpikeSettingsData
        {
            version = SpikeSettingsData.CurrentSettingsVersion,
            bgmMuted = false,
            sfxMuted = false,
            bgmVolume = 0.74f,
            sfxVolume = 0.58f,
            useTouchControls = SpikeSettingsService.Instance.UserSettings.useTouchControls
        });

        try
        {
            SpikeMetaAudioController.SyncVolumesFromSave();
            SpikeMetaAudioController.StartLobbyBgm(0f);
            bool startedOk = audio != null && audio.IsLobbyBgmPlaying;

            FieldInfo lobbyClipField = typeof(SpikeMetaAudioController).GetField("cachedLobbyBgmClip", flags);
            FieldInfo bgmSourceField = typeof(SpikeMetaAudioController).GetField("bgmSource", flags);
            FieldInfo sfxClipsField = typeof(SpikeMetaAudioController).GetField("cachedSfxClips", flags);

            AudioClip lobbyClip = lobbyClipField != null ? lobbyClipField.GetValue(null) as AudioClip : null;
            AudioSource bgmSource = bgmSourceField != null ? bgmSourceField.GetValue(audio) as AudioSource : null;
            AudioClip[] sfxClips = sfxClipsField != null ? sfxClipsField.GetValue(null) as AudioClip[] : null;

            Array enumValues = Enum.GetValues(typeof(MetaUiSfxKind));
            bool all11ClipsValid = sfxClips != null && sfxClips.Length == enumValues.Length && enumValues.Length == 11;
            int beforeEnumLoopCount = audio != null ? audio.TotalSfxPlayedCount : 0;
            if (all11ClipsValid && audio != null)
            {
                for (int i = 0; i < enumValues.Length; i++)
                {
                    MetaUiSfxKind kind = (MetaUiSfxKind)enumValues.GetValue(i);
                    int beforeSingle = audio.TotalSfxPlayedCount;
                    all11ClipsValid &= sfxClips[(int)kind] != null && sfxClips[(int)kind].samples > 0 && sfxClips[(int)kind].length > 0f;
                    SpikeMetaAudioController.PlaySfx(kind);
                    all11ClipsValid &= audio.TotalSfxPlayedCount == beforeSingle + 1;
                }
            }
            int afterEnumLoopCount = audio != null ? audio.TotalSfxPlayedCount : 0;

            SpikeMetaAudioController.StopLobbyBgm(0f);
            bool stoppedOk = audio != null && !audio.IsLobbyBgmPlaying;

            float lobbyLen = lobbyClip != null ? lobbyClip.length : 0f;
            Check($"M08: SpikeMetaAudioController.EnsureInstance() + StartLobbyBgm/StopLobbyBgm(0f) + PlaySfx across all 11 MetaUiSfxKind values (Tap..Defeat, length={lobbyLen:F2}s, sfxDelta={afterEnumLoopCount - beforeEnumLoopCount})",
                audio != null && startedOk && stoppedOk &&
                lobbyClip != null && lobbyLen > 20f &&
                bgmSource != null && bgmSource.loop && ReferenceEquals(bgmSource.clip, lobbyClip) &&
                all11ClipsValid && (afterEnumLoopCount - beforeEnumLoopCount) == 11,
                ref pass, ref fail);

            // Button SFX binding idempotency (BindButtonSfx + repeated BindAllChildButtons)
            Button primaryBtn = buttonHierarchyRoot.AddComponent<Button>();
            var childObjA = new GameObject("ChildBtnA");
            childObjA.transform.SetParent(buttonHierarchyRoot.transform, false);
            Button childBtnA = childObjA.AddComponent<Button>();
            var childObjB = new GameObject("ChildBtnB");
            childObjB.transform.SetParent(buttonHierarchyRoot.transform, false);
            Button childBtnB = childObjB.AddComponent<Button>();

            SpikeMetaAudioController.BindButtonSfx(primaryBtn, MetaUiSfxKind.Primary);
            SpikeMetaAudioController.BindButtonSfx(primaryBtn, MetaUiSfxKind.Primary);
            SpikeMetaAudioController.BindAllChildButtons(buttonHierarchyRoot.transform, MetaUiSfxKind.Tap);
            SpikeMetaAudioController.BindAllChildButtons(buttonHierarchyRoot.transform, MetaUiSfxKind.Tap);

            MetaButtonSfxTag[] rootTags = primaryBtn.GetComponents<MetaButtonSfxTag>();
            MetaButtonSfxTag[] childATags = childBtnA.GetComponents<MetaButtonSfxTag>();
            MetaButtonSfxTag[] childBTags = childBtnB.GetComponents<MetaButtonSfxTag>();

            int countBeforeClicks = audio.TotalSfxPlayedCount;
            primaryBtn.onClick.Invoke();
            int countAfterPrimary = audio.TotalSfxPlayedCount;
            childBtnA.onClick.Invoke();
            int countAfterChildA = audio.TotalSfxPlayedCount;

            bool idempotentBindingOk =
                rootTags.Length == 1 && rootTags[0].Kind == MetaUiSfxKind.Primary &&
                childATags.Length == 1 && childATags[0].Kind == MetaUiSfxKind.Tap &&
                childBTags.Length == 1 && childBTags[0].Kind == MetaUiSfxKind.Tap &&
                countAfterPrimary == countBeforeClicks + 1 &&
                countAfterChildA == countBeforeClicks + 2;

            Check("M08: BindButtonSfx + repeated BindAllChildButtons remain strictly idempotent (1 MetaButtonSfxTag/button, click increments TotalSfxPlayedCount by +1, not +2)",
                idempotentBindingOk, ref pass, ref fail);

            // PreviewVolumes(0.4f, 0.7f, false/true) & SyncVolumesFromSave
            SpikeMetaDataService.Instance.PlayerData.bgmVolume = 0.74f;
            SpikeMetaDataService.Instance.PlayerData.sfxVolume = 0.58f;
            int beforeSilentPreview = audio.TotalSfxPlayedCount;
            SpikeMetaAudioController.PreviewVolumes(0.4f, 0.7f, playPreviewTick: false);
            bool silentDidNotTick = audio.TotalSfxPlayedCount == beforeSilentPreview;
            bool previewApplied = Mathf.Abs(audio.CurrentBgmVolume - 0.4f) < 0.001f &&
                                  Mathf.Abs(audio.CurrentSfxVolume - 0.7f) < 0.001f;

            SpikeMetaAudioController.PreviewVolumes(0.4f, 0.7f, playPreviewTick: true);
            bool previewTickedOnce = audio.TotalSfxPlayedCount == beforeSilentPreview + 1;

            SpikeMetaAudioController.SyncVolumesFromSave();
            bool syncApplied = Mathf.Abs(audio.CurrentBgmVolume - 0.74f) < 0.001f &&
                               Mathf.Abs(audio.CurrentSfxVolume - 0.58f) < 0.001f;

            Check("M08: PreviewVolumes(0.4f, 0.7f, false/true) and SyncVolumesFromSave update CurrentBgmVolume & CurrentSfxVolume cleanly",
                previewApplied && silentDidNotTick && previewTickedOnce && syncApplied, ref pass, ref fail);

            // SpikeSceneSlideTransition batchmode fast-path & CustomSceneLoader delegate registration
            SpikeMetaSession.CustomSceneLoader = null;
            SpikeSceneSlideTransition.EnsureHookRegistered();
            bool fastPathReady = !Application.isPlaying
                ? SpikeSceneSlideTransition.ShouldUseImmediateFastPath()
                : true;
            bool prevForce = SpikeSceneSlideTransition.ForceImmediateLoadForTests;
            SpikeSceneSlideTransition.ForceImmediateLoadForTests = true;
            bool forcedFastPath = SpikeSceneSlideTransition.ShouldUseImmediateFastPath();
            int inPlaceFastCallbacks = 0;
            Time.timeScale = 0f;
            SpikeSceneSlideTransition.PlayShutterWipe("FAST_PATH_TEST", true, () => inPlaceFastCallbacks++);
            bool timeScaleRestored = Mathf.Abs(Time.timeScale - 1f) < 0.0001f;
            SpikeSceneSlideTransition.ForceImmediateLoadForTests = prevForce;

            Check("M08: SpikeSceneSlideTransition batchmode fast-path and CustomSceneLoader delegate registration work without blocking automated QA",
                SpikeMetaSession.CustomSceneLoader != null && fastPathReady && forcedFastPath && inPlaceFastCallbacks == 1 && timeScaleRestored,
                ref pass, ref fail);
        }
        finally
        {
            Time.timeScale = prevTimeScale;
            SpikeMetaDataService.Instance.PlayerData.bgmVolume = prevSavedBgm;
            SpikeMetaDataService.Instance.PlayerData.sfxVolume = prevSavedSfx;
            if (hadQaSettingsOverride)
            {
                SpikeSettingsService.Instance.PushTemporaryQaOverride();
            }
            else
            {
                SpikeSettingsService.Instance.PopTemporaryQaOverride();
            }
            SpikeMetaAudioController.SyncVolumesFromSave();
            UnityEngine.Object.DestroyImmediate(buttonHierarchyRoot);
            if (!Application.isPlaying && !hadExistingAudio && audio != null)
            {
                UnityEngine.Object.DestroyImmediate(audio.gameObject);
            }
        }
    }

    // -------------------------------------------------------------------------
    // M09 — 10x Gacha Batch Recruitment (RecruitTen) & 13-Tier Breakthrough Stone Inventory Bag
    // -------------------------------------------------------------------------
    private static void CheckM09_RecruitTenAndBreakthroughStoneInventory(string tempDir, ref int pass, ref int fail)
    {
        string savePath = Path.Combine(tempDir, "m09_recruit10_inventory.json");
        var svc = new SpikeMetaDataService(null, savePath, enableDiskPersistence: true, randomSeed: 909);
        svc.EnsureInitialized();

        // 1) Insufficient Diamonds (< 10): 9 Diamonds must block RecruitTen cleanly without touching balance
        svc.PlayerData.diamonds = 9;
        int ownedBeforeBlock = svc.PlayerData.ownedCharacters.Count;
        BatchRecruitmentOutcome blocked9 = svc.RecruitTen();
        Check("M09: RecruitTen() blocks cleanly when diamonds < 10 (9 Diamonds -> success==false, balance==9 untouched)",
            blocked9 != null && !blocked9.success &&
            svc.PlayerData.diamonds == 9 &&
            blocked9.remainingDiamonds == 9 &&
            svc.PlayerData.ownedCharacters.Count == ownedBeforeBlock &&
            (blocked9.results == null || blocked9.results.Count == 0),
            ref pass, ref fail);

        // 2) Same-batch unlock-then-duplicate deterministic proof (Pigeonhole 3-athlete isolated catalog: 10 pulls from 0 owned MUST unlock <=3 & award >=7 stones in the same batch!)
        string pigeonholePath = Path.Combine(tempDir, "m09_pigeonhole_same_batch.json");
        var miniBase = new BaseDataRoot
        {
            matchRules = svc.BaseData.matchRules,
            rarityConfigs = svc.BaseData.rarityConfigs,
            characters = new List<CharacterBaseData>
            {
                svc.BaseData.GetCharacter("char_y_ito"),      // D-
                svc.BaseData.GetCharacter("char_k_tanaka"),   // C
                svc.BaseData.GetCharacter("char_ryuji_ace")   // S
            }
        };
        var miniSvc = new SpikeMetaDataService(miniBase, pigeonholePath, enableDiskPersistence: true, randomSeed: 42);
        miniSvc.PlayerData.ownedCharacters.Clear();
        miniSvc.PlayerData.breakthroughMaterials.Clear();
        miniSvc.PlayerData.diamonds = 10;

        BatchRecruitmentOutcome pigeonBatch = miniSvc.RecruitTen();
        var seenInBatch = new HashSet<string>(StringComparer.Ordinal);
        bool sameBatchTransitionsExact = pigeonBatch != null && pigeonBatch.success && pigeonBatch.results != null && pigeonBatch.results.Count == 10;
        int observedSameBatchDuplicates = 0;
        int pigeonOverflowCount = 0;
        if (sameBatchTransitionsExact)
        {
            for (int i = 0; i < pigeonBatch.results.Count; i++)
            {
                RecruitmentOutcome item = pigeonBatch.results[i];
                if (item == null || item.characterBase == null)
                {
                    sameBatchTransitionsExact = false;
                    break;
                }
                if (item.overflowConverted) pigeonOverflowCount++;
                bool wasSeenEarlierInSameBatch = !seenInBatch.Add(item.characterBase.id);
                if (!wasSeenEarlierInSameBatch)
                {
                    sameBatchTransitionsExact &= !item.isDuplicate && item.materialAwarded == 0;
                }
                else
                {
                    observedSameBatchDuplicates++;
                    string expectedKey = BreakthroughMaterialEntry.GetMaterialKey(item.characterBase.position, item.characterBase.rarity);
                    sameBatchTransitionsExact &= item.isDuplicate && item.materialAwarded == 1 &&
                                                 string.Equals(item.materialKey, expectedKey, StringComparison.Ordinal);
                }
            }
        }

        bool pigeonAggSortedDesc = pigeonBatch?.aggregatedStones != null && pigeonBatch.aggregatedStones.Count >= 1;
        int sumAggStones = 0;
        if (pigeonBatch?.aggregatedStones != null)
        {
            for (int i = 0; i < pigeonBatch.aggregatedStones.Count; i++)
            {
                sumAggStones += pigeonBatch.aggregatedStones[i].count;
                if (i + 1 < pigeonBatch.aggregatedStones.Count)
                {
                    int ordCur = miniSvc.BaseData.GetRaritySortOrder(pigeonBatch.aggregatedStones[i].rarity);
                    int ordNext = miniSvc.BaseData.GetRaritySortOrder(pigeonBatch.aggregatedStones[i + 1].rarity);
                    pigeonAggSortedDesc &= ordCur >= ordNext;
                }
            }
        }

        Check($"M09: Same-batch unlock-then-duplicate converts repeat hits in the same 10-pull into +1 WS - <Rarity> stones (new={pigeonBatch?.newCharactersCount}, dupStones={pigeonBatch?.duplicateStonesCount}, sameBatchDups={observedSameBatchDuplicates}, aggSum={sumAggStones})",
            sameBatchTransitionsExact &&
            observedSameBatchDuplicates >= 7 &&
            pigeonBatch.totalDiamondsSpent == 10 &&
            miniSvc.PlayerData.diamonds == 0 &&
            (pigeonBatch.newCharactersCount + pigeonBatch.duplicateStonesCount + pigeonOverflowCount) == 10 &&
            sumAggStones == pigeonBatch.duplicateStonesCount &&
            pigeonAggSortedDesc,
            ref pass, ref fail);

        // 3) Full 18-athlete catalog RecruitTen() x2 + aggregatedStones descending rarity order + JSON persistence
        svc.PlayerData.ownedCharacters.Clear();
        svc.PlayerData.breakthroughMaterials.Clear();
        svc.PlayerData.diamonds = 25;

        BatchRecruitmentOutcome fullBatch1 = svc.RecruitTen();
        BatchRecruitmentOutcome fullBatch2 = svc.RecruitTen();

        int b1Overflow = CountOverflowInBatch(fullBatch1);
        int b2Overflow = CountOverflowInBatch(fullBatch2);
        bool b2SortedDesc = IsAggregatedStonesSortedDescending(svc.BaseData, fullBatch2?.aggregatedStones);

        var reloadedSvc = new SpikeMetaDataService(null, savePath, enableDiskPersistence: true, randomSeed: 909);
        reloadedSvc.EnsureInitialized();

        bool fullTenPullValid =
            fullBatch1 != null && fullBatch1.success && fullBatch1.results != null && fullBatch1.results.Count == 10 &&
            fullBatch1.totalDiamondsSpent == 10 && fullBatch1.remainingDiamonds == 15 &&
            (fullBatch1.newCharactersCount + fullBatch1.duplicateStonesCount + b1Overflow) == 10 &&
            fullBatch2 != null && fullBatch2.success && fullBatch2.results != null && fullBatch2.results.Count == 10 &&
            fullBatch2.totalDiamondsSpent == 10 && fullBatch2.remainingDiamonds == 5 &&
            (fullBatch2.newCharactersCount + fullBatch2.duplicateStonesCount + b2Overflow) == 10 &&
            b2SortedDesc &&
            svc.PlayerData.diamonds == 5 &&
            reloadedSvc.PlayerData.diamonds == 5 &&
            reloadedSvc.PlayerData.ownedCharacters.Count == svc.PlayerData.ownedCharacters.Count &&
            InventoryBagView.CountTotalOwnedStones(reloadedSvc) == InventoryBagView.CountTotalOwnedStones(svc);

        Check($"M09: Full-catalog RecruitTen() deducts exact 10 Diamonds, returns 10 results (new+dup+overflow==10), sorts aggregatedStones by descending rarity, and persists to player_data.json (remDiamonds={reloadedSvc.PlayerData.diamonds}, totalStones={InventoryBagView.CountTotalOwnedStones(reloadedSvc)})",
            fullTenPullValid,
            ref pass, ref fail);

        // 4) GetBreakthroughStoneInventory("WS"): all 14 tiers (WS - SS at [0], WS - S at [1] down to WS - D- at [13]), compatibleCharacters >= 1, live ownedCount updates
        List<BreakthroughStoneSlotInfo> slotsBefore = svc.GetBreakthroughStoneInventory("WS");
        bool has14Tiers = slotsBefore != null && slotsBefore.Count == 14;
        bool endpointsAndOrderValid = has14Tiers &&
                                      string.Equals(slotsBefore[0].materialKey, "WS - SS", StringComparison.Ordinal) &&
                                      string.Equals(slotsBefore[0].rarity, "SS", StringComparison.OrdinalIgnoreCase) &&
                                      string.Equals(slotsBefore[1].materialKey, "WS - S", StringComparison.Ordinal) &&
                                      string.Equals(slotsBefore[1].rarity, "S", StringComparison.OrdinalIgnoreCase) &&
                                      string.Equals(slotsBefore[13].materialKey, "WS - D-", StringComparison.Ordinal) &&
                                      string.Equals(slotsBefore[13].rarity, "D-", StringComparison.OrdinalIgnoreCase);
        bool allTiersHaveCompatibleAthletes = has14Tiers;
        if (has14Tiers)
        {
            for (int i = 0; i < slotsBefore.Count; i++)
            {
                BreakthroughStoneSlotInfo slot = slotsBefore[i];
                allTiersHaveCompatibleAthletes &= slot != null &&
                                                  slot.compatibleCharacters != null &&
                                                  slot.compatibleCharacters.Count >= 1 &&
                                                  slot.totalMatchingAthletes == slot.compatibleCharacters.Count;
                if (i + 1 < slotsBefore.Count)
                {
                    int curOrd = svc.BaseData.GetRaritySortOrder(slot.rarity);
                    int nextOrd = svc.BaseData.GetRaritySortOrder(slotsBefore[i + 1].rarity);
                    endpointsAndOrderValid &= curOrd > nextOrd;
                }
            }
        }

        int prevSStones = has14Tiers ? slotsBefore[1].ownedCount : 0;
        int prevDMinusStones = has14Tiers ? slotsBefore[13].ownedCount : 0;
        int prevBagTotal = InventoryBagView.CountTotalOwnedStones(svc);

        svc.AddBreakthroughMaterial("WS", "S", 3);
        svc.AddBreakthroughMaterial("WS", "D-", 2);

        List<BreakthroughStoneSlotInfo> slotsAfter = svc.GetBreakthroughStoneInventory("WS");
        bool countsReflected = slotsAfter != null && slotsAfter.Count == 14 &&
                               slotsAfter[1].ownedCount == prevSStones + 3 &&
                               slotsAfter[13].ownedCount == prevDMinusStones + 2 &&
                               InventoryBagView.CountTotalOwnedStones(svc) == prevBagTotal + 5;

        Check($"M09: GetBreakthroughStoneInventory(\"WS\") returns all 14 tiers (WS - SS [0] -> WS - D- [13]), maps compatibleCharacters (>=1/tier), and reflects live ownedCount updates (+3 S, +2 D- -> bagTotal={InventoryBagView.CountTotalOwnedStones(svc)})",
            has14Tiers && endpointsAndOrderValid && allTiersHaveCompatibleAthletes && countsReflected,
            ref pass, ref fail);
    }

    // -------------------------------------------------------------------------
    // M10 — Persistent settings_config.json Across Scene Loads, Match Restarts & Save Reset
    // -------------------------------------------------------------------------
    private static void CheckM10_PersistentSettingsConfigAcrossLoadsRestartsAndSaveReset(string tempDir, ref int pass, ref int fail)
    {
        // 1) Isolated settings_config.json: mute BGM & SFX with bgmVolume=0.65f, sfxVolume=0.70f -> persists & reloads identically
        string tempSettingsPath = Path.Combine(tempDir, "m10_settings_config.json");
        var settingsSvc = new SpikeSettingsService(tempSettingsPath, initialSeed: null, enableDiskPersistence: true);
        settingsSvc.EnsureInitialized();
        settingsSvc.SetBgmVolume(0.65f);
        settingsSvc.SetSfxVolume(0.70f);
        settingsSvc.SetBgmMuted(true);
        settingsSvc.SetSfxMuted(true);

        bool savedMutedOnDisk = File.Exists(tempSettingsPath) &&
                                settingsSvc.Current.bgmMuted &&
                                settingsSvc.Current.sfxMuted &&
                                Mathf.Abs(settingsSvc.Current.bgmVolume - 0.65f) < 0.0001f &&
                                Mathf.Abs(settingsSvc.Current.sfxVolume - 0.70f) < 0.0001f &&
                                Mathf.Abs(settingsSvc.Current.EffectiveBgmVolume - 0f) < 0.0001f &&
                                Mathf.Abs(settingsSvc.Current.EffectiveSfxVolume - 0f) < 0.0001f;

        var reloadedSettingsSvc = new SpikeSettingsService(tempSettingsPath, null, true);
        reloadedSettingsSvc.ReloadFromDisk();
        bool reloadedExact = reloadedSettingsSvc.Current != null &&
                             reloadedSettingsSvc.Current.bgmMuted &&
                             reloadedSettingsSvc.Current.sfxMuted &&
                             Mathf.Abs(reloadedSettingsSvc.Current.bgmVolume - 0.65f) < 0.0001f &&
                             Mathf.Abs(reloadedSettingsSvc.Current.sfxVolume - 0.70f) < 0.0001f &&
                             Mathf.Abs(reloadedSettingsSvc.Current.EffectiveBgmVolume - 0f) < 0.0001f &&
                             Mathf.Abs(reloadedSettingsSvc.Current.EffectiveSfxVolume - 0f) < 0.0001f;

        Check("M10: Muting BGM & SFX with bgmVolume=0.65, sfxVolume=0.70 saves settings_config.json (Effective=0) and reloads identically across new SpikeSettingsService instances",
            savedMutedOnDisk && reloadedExact,
            ref pass, ref fail);

        // 2) PushTemporaryQaOverride() unmutes Current in RAM without altering disk, PopTemporaryQaOverride() restores muted state
        string diskBeforeQaOverride = File.ReadAllText(tempSettingsPath);
        settingsSvc.PushTemporaryQaOverride();
        bool qaOverrideRamOnly = settingsSvc.IsQaOverrideActive &&
                                 !settingsSvc.Current.sfxMuted &&
                                 !settingsSvc.Current.bgmMuted &&
                                 settingsSvc.Current.EffectiveSfxVolume > 0f &&
                                 settingsSvc.UserSettings.sfxMuted &&
                                 settingsSvc.UserSettings.bgmMuted;

        string diskDuringQaOverride = File.ReadAllText(tempSettingsPath);
        var diskProbeDuringQa = new SpikeSettingsService(tempSettingsPath, null, true);
        bool diskUntouchedDuringQa = string.Equals(diskBeforeQaOverride, diskDuringQaOverride, StringComparison.Ordinal) &&
                                     diskProbeDuringQa.Current.sfxMuted &&
                                     diskProbeDuringQa.Current.bgmMuted &&
                                     Mathf.Abs(diskProbeDuringQa.Current.bgmVolume - 0.65f) < 0.0001f &&
                                     Mathf.Abs(diskProbeDuringQa.Current.sfxVolume - 0.70f) < 0.0001f;

        settingsSvc.PopTemporaryQaOverride();
        bool qaOverridePoppedCleanly = !settingsSvc.IsQaOverrideActive &&
                                       settingsSvc.Current.sfxMuted &&
                                       settingsSvc.Current.bgmMuted &&
                                       Mathf.Abs(settingsSvc.Current.bgmVolume - 0.65f) < 0.0001f &&
                                       Mathf.Abs(settingsSvc.Current.sfxVolume - 0.70f) < 0.0001f &&
                                       Mathf.Abs(settingsSvc.Current.EffectiveSfxVolume - 0f) < 0.0001f;

        Check("M10: PushTemporaryQaOverride() exposes Current.sfxMuted == false in memory without modifying settings_config.json on disk, and PopTemporaryQaOverride() restores Current.sfxMuted == true",
            qaOverrideRamOnly && diskUntouchedDuringQa && qaOverridePoppedCleanly,
            ref pass, ref fail);

        // 3) SpikeMetaDataService.ResetToNewPlayerSave() preserves SpikeSettingsService.Instance.Current without resetting audio settings
        FieldInfo settingsSingletonField = typeof(SpikeSettingsService).GetField("sharedInstance", BindingFlags.NonPublic | BindingFlags.Static);
        object prevSettingsSingleton = settingsSingletonField?.GetValue(null);
        string isolatedSingletonSettingsPath = Path.Combine(tempDir, "m10_singleton_settings_config.json");
        var tempSingletonSettings = new SpikeSettingsService(isolatedSingletonSettingsPath, null, true);
        tempSingletonSettings.UpdateAll(bgmMuted: true, sfxMuted: true, bgmVolume01: 0.65f, sfxVolume01: 0.70f, useTouchControls: false, autoSave: true);

        SpikeMetaDataService isolatedPlayerSvc = CreateIsolatedService(tempDir, "m10_player_reset.json", seed: 1010);
        isolatedPlayerSvc.PlayerData.gold = 88888;
        isolatedPlayerSvc.PlayerData.diamonds = 77;
        isolatedPlayerSvc.SavePlayerData();

        try
        {
            settingsSingletonField?.SetValue(null, tempSingletonSettings);
            isolatedPlayerSvc.ResetToNewPlayerSave();

            SpikeSettingsData afterResetCfg = SpikeSettingsService.Instance.Current;
            var diskCheckAfterReset = new SpikeSettingsService(isolatedSingletonSettingsPath, null, true);
            bool settingsPreservedAcrossPlayerReset =
                isolatedPlayerSvc.PlayerData.gold != 88888 &&
                isolatedPlayerSvc.PlayerData.diamonds != 77 &&
                afterResetCfg != null &&
                afterResetCfg.bgmMuted &&
                afterResetCfg.sfxMuted &&
                Mathf.Abs(afterResetCfg.bgmVolume - 0.65f) < 0.0001f &&
                Mathf.Abs(afterResetCfg.sfxVolume - 0.70f) < 0.0001f &&
                !afterResetCfg.useTouchControls &&
                diskCheckAfterReset.Current.bgmMuted &&
                diskCheckAfterReset.Current.sfxMuted &&
                Mathf.Abs(diskCheckAfterReset.Current.bgmVolume - 0.65f) < 0.0001f &&
                Mathf.Abs(diskCheckAfterReset.Current.sfxVolume - 0.70f) < 0.0001f;

            Check("M10: SpikeMetaDataService.ResetToNewPlayerSave() resets player progression while preserving SpikeSettingsService.Instance.Current (bgmMuted, sfxMuted, bgmVolume, sfxVolume)",
                settingsPreservedAcrossPlayerReset,
                ref pass, ref fail);
        }
        finally
        {
            settingsSingletonField?.SetValue(null, prevSettingsSingleton);
        }

        // 4) SpikeMetaAudioController.PreviewSettings(true, true, 0.65f, 0.70f, false) sets IsBgmMuted == true & IsSfxMuted == true, then SyncVolumesFromSave() restores
        bool hadExistingAudio = SpikeMetaAudioController.Instance != null;
        SpikeMetaAudioController audio = SpikeMetaAudioController.EnsureInstance();
        try
        {
            int sfxCountBefore = audio.TotalSfxPlayedCount;
            SpikeMetaAudioController.PreviewSettings(true, true, 0.65f, 0.70f, false);
            bool previewApplied = audio.IsBgmMuted &&
                                  audio.IsSfxMuted &&
                                  Mathf.Abs(audio.CurrentBgmVolume - 0.65f) < 0.0001f &&
                                  Mathf.Abs(audio.CurrentSfxVolume - 0.70f) < 0.0001f &&
                                  Mathf.Abs(audio.EffectiveBgmGain - 0f) < 0.0001f &&
                                  audio.TotalSfxPlayedCount == sfxCountBefore;

            SpikeMetaAudioController.SyncVolumesFromSave();
            SpikeSettingsData expectedSaved = SpikeSettingsService.Instance.Current;
            bool syncRestored = expectedSaved != null &&
                                audio.IsBgmMuted == expectedSaved.bgmMuted &&
                                audio.IsSfxMuted == expectedSaved.sfxMuted &&
                                Mathf.Abs(audio.CurrentBgmVolume - expectedSaved.bgmVolume) < 0.0001f &&
                                Mathf.Abs(audio.CurrentSfxVolume - expectedSaved.sfxVolume) < 0.0001f;

            Check("M10: SpikeMetaAudioController.PreviewSettings(true, true, 0.65f, 0.70f, false) sets IsBgmMuted == true & IsSfxMuted == true and SyncVolumesFromSave() restores saved audio state",
                previewApplied && syncRestored,
                ref pass, ref fail);
        }
        finally
        {
            SpikeMetaAudioController.SyncVolumesFromSave();
            if (!Application.isPlaying && !hadExistingAudio && audio != null)
            {
                UnityEngine.Object.DestroyImmediate(audio.gameObject);
            }
        }

        // 5) M09b: Deterministic 3->1 (100%) Breakthrough Stone Fusion across rarity ladder + disk persistence
        SpikeMetaDataService fuseSvc = CreateIsolatedService(tempDir, "m09b_stone_fusion.json", seed: 2026);
        fuseSvc.AddBreakthroughMaterial("WS", "C", 7);
        fuseSvc.AddBreakthroughMaterial("WS", "S", 3);
        bool fuseOk = fuseSvc.TryFuseStoneTierUp("WS - C", 2, out StoneFusionResult fuseRes);
        bool fuseInsufficientBlocked = !fuseSvc.TryFuseStoneTierUp("WS - C", 1, out _);
        bool fuseMaxTierBlocked = !fuseSvc.TryFuseStoneTierUp("WS - S", 1, out _);
        var fuseReloaded = new SpikeMetaDataService(fuseSvc.BaseData, fuseSvc.SaveFilePath, enableDiskPersistence: true, randomSeed: 2026);
        Check("M09b: TryFuseStoneTierUp fuses 6x [WS - C] -> +2x [WS - C+] (100% rate, 1 remaining), blocks <3 stones and S-rank max tier, and persists to player_data.json",
            fuseOk &&
            fuseRes.consumedCount == 6 &&
            fuseRes.createdCount == 2 &&
            fuseRes.remainingSourceCount == 1 &&
            fuseRes.newTargetCount == 2 &&
            fuseInsufficientBlocked &&
            fuseMaxTierBlocked &&
            fuseReloaded.GetMaterialCount("WS - C") == 1 &&
            fuseReloaded.GetMaterialCount("WS - C+") == 2 &&
            fuseReloaded.GetMaterialCount("WS - S") == 3,
            ref pass, ref fail);
    }

    // -------------------------------------------------------------------------
    // M11 — Corrupt JSON .bak Recovery, .corrupt Preservation & Stranded PvP Crash Escrow
    // -------------------------------------------------------------------------
    private static void CheckM11_CorruptSaveBakRecoveryAndCrashEscrow(string tempDir, ref int pass, ref int fail)
    {
        // 1) Corrupted primary player_data.json recovers intact progress from player_data.json.bak and preserves .corrupt
        SpikeMetaDataService bakSvc = CreateIsolatedService(tempDir, "m11_player_data.json", seed: 1111);
        string savePath = bakSvc.SaveFilePath;
        OwnedCharacterData starter = bakSvc.GetEquippedOwnedCharacter();
        string starterId = starter.characterId;
        int baseAtk = starter.attack;

        bakSvc.PlayerData.gold = 90000;
        bakSvc.PlayerData.upgradeExp = 90000;
        bakSvc.PlayerData.diamonds = 44;
        bool committed = bakSvc.TryCommitUpgrade(starterId, 2, 0, 0, 1);
        int expectedGold = bakSvc.PlayerData.gold;
        int expectedAtk = bakSvc.GetOwnedCharacter(starterId).attack;
        bakSvc.SavePlayerData(); // Rolls current upgraded progress into m11_player_data.json.bak

        File.WriteAllText(savePath, "{ CORRUPTED_PRIMARY_JSON_PAYLOAD !!!");
        var recoveredSvc = new SpikeMetaDataService(null, savePath, enableDiskPersistence: true, randomSeed: 1111);
        recoveredSvc.EnsureInitialized();
        OwnedCharacterData recoveredChar = recoveredSvc.GetOwnedCharacter(starterId);

        bool playerBakRecovered =
            committed &&
            File.Exists(savePath + ".corrupt") &&
            File.Exists(savePath + ".bak") &&
            File.Exists(savePath) &&
            recoveredSvc.PlayerData.gold == expectedGold &&
            recoveredSvc.PlayerData.diamonds == 44 &&
            recoveredChar != null &&
            recoveredChar.attack == expectedAtk &&
            recoveredChar.attack == baseAtk + 20 &&
            recoveredChar.SpentUpgradePoints == 30;

        Check("M11: Corrupted primary player_data.json preserves .corrupt, recovers intact player progress & upgrades from player_data.json.bak, and repairs primary file",
            playerBakRecovered, ref pass, ref fail);

        // 2) Corrupted settings_config.json recovers from settings_config.json.bak and preserves .corrupt
        string settingsPath = Path.Combine(tempDir, "m11_settings_config.json");
        var setSvc = new SpikeSettingsService(settingsPath, null, true);
        setSvc.UpdateAll(bgmMuted: true, sfxMuted: false, bgmVolume01: 0.33f, sfxVolume01: 0.77f, useTouchControls: false, autoSave: true);
        setSvc.Save(); // Rolls current settings into m11_settings_config.json.bak
        File.WriteAllText(settingsPath, "<<<CORRUPT_SETTINGS>>>");

        var recoveredSetSvc = new SpikeSettingsService(settingsPath, null, true);
        bool settingsBakRecovered =
            File.Exists(settingsPath + ".corrupt") &&
            recoveredSetSvc.Current.bgmMuted &&
            !recoveredSetSvc.Current.sfxMuted &&
            Mathf.Abs(recoveredSetSvc.Current.bgmVolume - 0.33f) < 0.0001f &&
            Mathf.Abs(recoveredSetSvc.Current.sfxVolume - 0.77f) < 0.0001f &&
            !recoveredSetSvc.Current.useTouchControls;

        Check("M11: Corrupted primary settings_config.json preserves .corrupt and recovers intact settings from settings_config.json.bak",
            settingsBakRecovered, ref pass, ref fail);

        // 3) Stranded PvP crash escrow recovery on cold startup (!SpikeMetaSession.IsMetaMatchActive) + English fusion errors
        SpikeMetaSession.ClearActiveMatch(resetNativeStats: false);
        SpikeMetaDataService escrowSvc = CreateIsolatedService(tempDir, "m11_crash_escrow.json", seed: 1112);
        escrowSvc.PlayerData.diamonds = 12;
        bool staked = escrowSvc.TryBeginPvPStake(6, out _); // Persists diamonds=6, activePvpEscrowDiamonds=6 without active MetaSession
        var crashReloadSvc = new SpikeMetaDataService(null, escrowSvc.SaveFilePath, enableDiskPersistence: true, randomSeed: 1112);
        crashReloadSvc.EnsureInitialized();

        bool fuseErrOk = !crashReloadSvc.CanFuseStoneTierUp("", out _, out _, out _, out string emptyFuseReason) &&
                         !string.IsNullOrEmpty(emptyFuseReason) &&
                         emptyFuseReason.IndexOf("stone", StringComparison.OrdinalIgnoreCase) >= 0;

        Check("M11: Cold startup (!IsMetaMatchActive) recovers stranded activePvpEscrowDiamonds (6+6==12, escrow->0) and stone fusion errors are localized in English",
            staked &&
            crashReloadSvc.PlayerData.diamonds == 12 &&
            crashReloadSvc.PlayerData.activePvpEscrowDiamonds == 0 &&
            fuseErrOk,
            ref pass, ref fail);
    }

    // -------------------------------------------------------------------------
    // M12 — Phase 5 UI/UX: useTouchControls CanvasGroup, Escape Modal Priority & Settings CloseX Discard vs Save
    // -------------------------------------------------------------------------
    private static void CheckM12_Phase5UiUxTouchToggleEscapePriorityAndSettingsDiscard(string tempDir, ref int pass, ref int fail)
    {
        const BindingFlags staticFlags = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
        FieldInfo settingsSingletonField = typeof(SpikeSettingsService).GetField("sharedInstance", staticFlags);
        FieldInfo metaSingletonField = typeof(SpikeMetaDataService).GetField("sharedInstance", staticFlags);
        PropertyInfo routerInstanceProp = typeof(SpikeSceneRouter).GetProperty("Instance", staticFlags);
        PropertyInfo modalsInstanceProp = typeof(SpikeSharedModalsPresenter).GetProperty("Instance", staticFlags);
        PropertyInfo layoutInstanceProp = typeof(ActionButtonLayoutController).GetProperty("Instance", staticFlags);

        object prevSettingsSingleton = settingsSingletonField?.GetValue(null);
        object prevMetaSingleton = metaSingletonField?.GetValue(null);
        object prevRouterInstance = routerInstanceProp?.GetValue(null);
        object prevModalsInstance = modalsInstanceProp?.GetValue(null);
        object prevLayoutInstance = layoutInstanceProp?.GetValue(null);

        string isoSettingsPath = Path.Combine(tempDir, "m12_settings_config.json");
        var isoSettingsSvc = new SpikeSettingsService(isoSettingsPath, null, true);
        isoSettingsSvc.UpdateAll(bgmMuted: false, sfxMuted: false, bgmVolume01: 0.80f, sfxVolume01: 0.85f, useTouchControls: true, autoSave: true);

        SpikeMetaDataService isoMetaSvc = CreateIsolatedService(tempDir, "m12_player_data.json", seed: 1212);
        GameObject tempRoot = new GameObject("M12_UiUxTestRoot") { hideFlags = HideFlags.HideAndDontSave };

        try
        {
            settingsSingletonField?.SetValue(null, isoSettingsSvc);
            metaSingletonField?.SetValue(null, isoMetaSvc);
            UIButtonInputTest.SetLayoutEditMode(false);

            // (a) useTouchControls CanvasGroup visibility toggle without destroying UIButtonInputTest + "SERVE" label
            var hudCanvasGo = new GameObject("HudCanvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            hudCanvasGo.transform.SetParent(tempRoot.transform, false);
            Canvas hudCanvas = hudCanvasGo.GetComponent<Canvas>();
            hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var hudRootGo = new GameObject("SpikeActionButtons", typeof(RectTransform), typeof(ActionButtonLayoutController));
            hudRootGo.transform.SetParent(hudCanvasGo.transform, false);
            ActionButtonLayoutController layoutCtrl = hudRootGo.GetComponent<ActionButtonLayoutController>();

            var testButtons = new UIButtonInputTest[8];
            for (int i = 0; i < 8; i++)
            {
                int btnId = SpikeInputAdapter.UiBump + i;
                var btnGo = new GameObject("Action_" + btnId, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(UIButtonInputTest));
                btnGo.transform.SetParent(hudRootGo.transform, false);
                UIButtonInputTest btn = btnGo.GetComponent<UIButtonInputTest>();
                btn.Configure(btnId, btnId != SpikeInputAdapter.UiSlide);
                testButtons[i] = btn;
            }

            layoutCtrl.Configure(hudCanvas, testButtons, 1f, null, null);
            bool initialVisible = layoutCtrl.AreTouchControlsVisible &&
                                  layoutCtrl.MovementSliderRect != null &&
                                  Mathf.Approximately(layoutCtrl.MovementSliderRect.GetComponent<CanvasGroup>().alpha, 1f);

            isoSettingsSvc.UpdateAll(false, false, 0.80f, 0.85f, useTouchControls: false, autoSave: true);
            bool hiddenWhenKeysOnly = !layoutCtrl.AreTouchControlsVisible;
            bool allButtonsPreservedAndZeroAlpha = true;
            for (int i = 0; i < testButtons.Length; i++)
            {
                CanvasGroup cg = testButtons[i] != null ? testButtons[i].GetComponent<CanvasGroup>() : null;
                allButtonsPreservedAndZeroAlpha &= testButtons[i] != null &&
                                                   testButtons[i].gameObject.activeSelf &&
                                                   cg != null &&
                                                   Mathf.Approximately(cg.alpha, 0f) &&
                                                   !cg.interactable &&
                                                   !cg.blocksRaycasts;
            }
            CanvasGroup sliderCg = layoutCtrl.MovementSliderRect != null ? layoutCtrl.MovementSliderRect.GetComponent<CanvasGroup>() : null;
            bool sliderHiddenViaCg = sliderCg != null &&
                                     layoutCtrl.MovementSliderRect.gameObject.activeSelf &&
                                     Mathf.Approximately(sliderCg.alpha, 0f) &&
                                     !sliderCg.interactable &&
                                     !sliderCg.blocksRaycasts;

            UIButtonInputTest.SetLayoutEditMode(true);
            bool shownInCustomUiEdit = layoutCtrl.AreTouchControlsVisible &&
                                       sliderCg != null &&
                                       Mathf.Approximately(sliderCg.alpha, 1f) &&
                                       sliderCg.interactable &&
                                       sliderCg.blocksRaycasts;
            UIButtonInputTest.SetLayoutEditMode(false);
            bool rehiddenAfterEdit = !layoutCtrl.AreTouchControlsVisible &&
                                     sliderCg != null &&
                                     Mathf.Approximately(sliderCg.alpha, 0f);

            isoSettingsSvc.UpdateAll(false, false, 0.80f, 0.85f, useTouchControls: true, autoSave: true);
            bool restoredWhenTouchOn = layoutCtrl.AreTouchControlsVisible &&
                                       sliderCg != null &&
                                       Mathf.Approximately(sliderCg.alpha, 1f) &&
                                       sliderCg.interactable &&
                                       sliderCg.blocksRaycasts;

            Check("M12a: useTouchControls toggles action buttons (2..9) & MovementSlider via CanvasGroup (alpha 0/1, interactable, blocksRaycasts) without destroying/deactivating UIButtonInputTest, restores in CUSTOM UI, and Serve label is 'SERVE'",
                string.Equals(P02ActionButtonBootstrap.ServeButtonLabel, "SERVE", StringComparison.Ordinal) &&
                initialVisible && hiddenWhenKeysOnly && allButtonsPreservedAndZeroAlpha && sliderHiddenViaCg &&
                shownInCustomUiEdit && rehiddenAfterEdit && restoredWhenTouchOn,
                ref pass, ref fail);

            // (b) Scene-local modal Escape priority & MainMenu Exit Confirmation
            var modalsGo = new GameObject("SharedModals", typeof(RectTransform), typeof(SpikeSharedModalsPresenter));
            modalsGo.transform.SetParent(tempRoot.transform, false);
            SpikeSharedModalsPresenter modals = modalsGo.GetComponent<SpikeSharedModalsPresenter>();

            RectTransform setRoot = CreateMinimalRect("SettingsModalRoot", modalsGo.transform, active: false);
            Button closeXBtn = CreateMinimalButton("BtnCloseX", setRoot);
            Slider bgmSld = CreateMinimalSlider("BgmSlider", setRoot, 0.80f);
            Slider sfxSld = CreateMinimalSlider("SfxSlider", setRoot, 0.85f);
            Button bgmMuteBtn = CreateMinimalButton("BtnBgmMute", setRoot);
            Button sfxMuteBtn = CreateMinimalButton("BtnSfxMute", setRoot);
            Button inputBtn = CreateMinimalButton("BtnInputScheme", setRoot);
            Text inputTxt = CreateMinimalText("InputSchemeTxt", inputBtn.transform);
            Button saveBtn = CreateMinimalButton("BtnSaveAndClose", setRoot);

            RectTransform warnRoot = CreateMinimalRect("WarningModalRoot", modalsGo.transform, active: false);
            Button warnClose = CreateMinimalButton("BtnWarnClose", warnRoot);
            RectTransform confRoot = CreateMinimalRect("ConfirmModalRoot", modalsGo.transform, active: false);
            Text confTitle = CreateMinimalText("ConfirmTitle", confRoot);
            Text confBody = CreateMinimalText("ConfirmBody", confRoot);
            Button confCancel = CreateMinimalButton("BtnConfirmCancel", confRoot);
            Button confAccept = CreateMinimalButton("BtnConfirmAccept", confRoot);
            Text confAcceptLbl = CreateMinimalText("ConfirmAcceptLabel", confAccept.transform);
            RectTransform lvRoot = CreateMinimalRect("LevelUpModalRoot", modalsGo.transform, active: false);
            Text lvTitle = CreateMinimalText("LevelUpTitle", lvRoot);
            Text lvBody = CreateMinimalText("LevelUpBody", lvRoot);
            Button lvCont = CreateMinimalButton("BtnLevelUpCont", lvRoot);

            modals.AssignEditorReferences(
                setRoot, null, closeXBtn,
                bgmSld, null, null, bgmMuteBtn, null, null, null,
                sfxSld, null, null, sfxMuteBtn, null, null, null,
                inputBtn, null, inputTxt, null, saveBtn,
                warnRoot, null, null, null, warnClose, null, null,
                confRoot, null, confTitle, confBody, confCancel, confAccept, confAcceptLbl,
                lvRoot, null, lvTitle, lvBody, lvCont);

            var routerGo = new GameObject("MetaRouter", typeof(SpikeSceneRouter));
            routerGo.transform.SetParent(tempRoot.transform, false);
            SpikeSceneRouter router = routerGo.GetComponent<SpikeSceneRouter>();
            router.AssignEditorReferences("PVE CAMPAIGN", null, modals);

            var pveGo = new GameObject("PvEPresenter", typeof(RectTransform), typeof(PvECampaignScenePresenter));
            pveGo.transform.SetParent(tempRoot.transform, false);
            PvECampaignScenePresenter pvePresenter = pveGo.GetComponent<PvECampaignScenePresenter>();
            RectTransform oppModalRoot = CreateMinimalRect("OppDetailsModal", pveGo.transform, active: true);
            pvePresenter.AssignEditorReferences(
                router, null, null, Array.Empty<CampaignStageTileRefs>(),
                null, null, null, null, null,
                null, null, default, null, null, null, default, null, null,
                null, null, null, null, null, null,
                oppModalRoot, null, null, null, default, default, default, default, null, null, null);
            oppModalRoot.gameObject.SetActive(true);
            SpikeSceneRouter.RegisterEscapeHandler(pvePresenter);

            var shopGo = new GameObject("ShopPresenter", typeof(RectTransform), typeof(ShopScoutingScenePresenter));
            shopGo.transform.SetParent(tempRoot.transform, false);
            ShopScoutingScenePresenter shopPresenter = shopGo.GetComponent<ShopScoutingScenePresenter>();
            RectTransform infoModal = CreateMinimalRect("InfoModal", shopGo.transform, active: true);
            RectTransform singleModal = CreateMinimalRect("SingleModal", shopGo.transform, active: false);
            RectTransform tenModal = CreateMinimalRect("TenModal", shopGo.transform, active: true);
            shopPresenter.AssignEditorReferences(
                router, null, default, null, null, null, Array.Empty<FeaturedBannerThumbRefs>(),
                default, null, null, null, null, null, null, null, null, null,
                infoModal, null, null, null, null, null, null, null, null,
                Array.Empty<ScoutingOddsRowRefs>(), Array.Empty<ScoutingPoolCardRefs>(),
                singleModal, null, null, default, null, null, null, null,
                tenModal, null, Array.Empty<TenPullCardRefs>(), null, null, null);
            infoModal.gameObject.SetActive(true);
            tenModal.gameObject.SetActive(true);
            SpikeSceneRouter.RegisterEscapeHandler(shopPresenter);

            PropertyInfo lastNavProp = typeof(SpikeSceneRouter).GetProperty("LastEditModeNavigatedScene", staticFlags);
            lastNavProp?.SetValue(null, null);

            bool esc1 = router.HandleEscapeKey() && !tenModal.gameObject.activeSelf && infoModal.gameObject.activeSelf && oppModalRoot.gameObject.activeSelf && SpikeSceneRouter.LastEditModeNavigatedScene == null;
            bool esc2 = router.HandleEscapeKey() && !infoModal.gameObject.activeSelf && oppModalRoot.gameObject.activeSelf && SpikeSceneRouter.LastEditModeNavigatedScene == null;
            bool esc3 = router.HandleEscapeKey() && !oppModalRoot.gameObject.activeSelf && SpikeSceneRouter.LastEditModeNavigatedScene == null;
            bool esc4NavigatesBack = router.HandleEscapeKey() && !string.IsNullOrEmpty(SpikeSceneRouter.LastEditModeNavigatedScene);

            router.AssignEditorReferences("HOME", null, modals);
            bool escMainMenuPromptsExit = router.HandleEscapeKey() &&
                                          confRoot.gameObject.activeSelf &&
                                          confTitle.text == SpikeSceneRouter.ExitGameDialogTitle;
            bool escMainMenuCancelsExit = router.HandleEscapeKey() && !confRoot.gameObject.activeSelf;

            SpikeSceneRouter.QueuePendingAccountLevelUp(3, 1);
            bool levelUpShownOnHub = router.TryShowQueuedAccountLevelUpModal() &&
                                     lvRoot.gameObject.activeSelf &&
                                     lvTitle.text.Contains("03");
            bool escClosesLevelUp = router.HandleEscapeKey() && !lvRoot.gameObject.activeSelf;

            Check("M12b: Escape closes topmost scene-local modals (TenResult -> InfoModal -> OppDetailsModal) before GoBack(), opens 'EXIT GAME?' confirm on MainMenu, and surfaces queued Account Level-Up modal",
                esc1 && esc2 && esc3 && esc4NavigatesBack &&
                escMainMenuPromptsExit && escMainMenuCancelsExit &&
                levelUpShownOnHub && escClosesLevelUp,
                ref pass, ref fail);

            // (c) Settings CloseX discard vs Save commit
            isoSettingsSvc.UpdateAll(bgmMuted: false, sfxMuted: false, bgmVolume01: 0.80f, sfxVolume01: 0.85f, useTouchControls: true, autoSave: true);
            isoMetaSvc.UpdateSettings(false, false, 0.80f, 0.85f, true);

            modals.OpenSettingsModal();
            bgmSld.value = 0.25f;
            bgmMuteBtn.onClick.Invoke();
            inputBtn.onClick.Invoke();
            closeXBtn.onClick.Invoke();

            bool closeXDiscarded = !setRoot.gameObject.activeSelf &&
                                   !isoSettingsSvc.Current.bgmMuted &&
                                   Mathf.Abs(isoSettingsSvc.Current.bgmVolume - 0.80f) < 0.001f &&
                                   isoSettingsSvc.Current.useTouchControls;

            modals.OpenSettingsModal();
            bool reopenedCleanState = !isoSettingsSvc.Current.bgmMuted &&
                                      Mathf.Abs(bgmSld.value - 0.80f) < 0.001f &&
                                      inputTxt.text == "TOUCH + KEYS";
            bgmSld.value = 0.35f;
            bgmMuteBtn.onClick.Invoke();
            inputBtn.onClick.Invoke();
            saveBtn.onClick.Invoke();

            bool saveCommitted = !setRoot.gameObject.activeSelf &&
                                 isoSettingsSvc.Current.bgmMuted &&
                                 Mathf.Abs(isoSettingsSvc.Current.bgmVolume - 0.35f) < 0.001f &&
                                 !isoSettingsSvc.Current.useTouchControls;

            Check("M12c: Settings CloseX discards unsaved slider/mute/useTouchControls edits while SaveAndCloseBtn commits them cleanly",
                closeXDiscarded && reopenedCleanState && saveCommitted,
                ref pass, ref fail);
        }
        finally
        {
            UIButtonInputTest.SetLayoutEditMode(false);
            SpikeSceneRouter.ClearPendingAccountLevelUp();
            if (tempRoot != null)
            {
                UnityEngine.Object.DestroyImmediate(tempRoot);
            }
            settingsSingletonField?.SetValue(null, prevSettingsSingleton);
            metaSingletonField?.SetValue(null, prevMetaSingleton);
            routerInstanceProp?.SetValue(null, prevRouterInstance);
            modalsInstanceProp?.SetValue(null, prevModalsInstance);
            layoutInstanceProp?.SetValue(null, prevLayoutInstance);
            SpikeMetaAudioController.SyncVolumesFromSave();
        }
    }

    // -------------------------------------------------------------------------
    // M13 — Phase 6 & 7: NightTicketUiMotion Settle Safety & CharacterVisualProfile Differentiation
    // -------------------------------------------------------------------------
    private static void CheckM13_UiMotionSettleSafetyAndCharacterVisualIdentity(string tempDir, ref int pass, ref int fail)
    {
        SpikeMetaDataService svc = CreateIsolatedService(tempDir, "m13_visual_motion.json", seed: 1313);
        GameObject probeRoot = new GameObject("M13_MotionProbeRoot") { hideFlags = HideFlags.HideAndDontSave };
        try
        {
            // (a) NightTicketUiMotion EditMode instant-settle safety, authoritative balance/bar values, and curve invariants
            bool immediateInEditMode = !Application.isPlaying
                ? NightTicketUiMotion.ShouldSettleImmediately()
                : true;

            Text goldTxt = CreateMinimalText("GoldText", probeRoot.transform);
            Text diaTxt = CreateMinimalText("DiamondText", probeRoot.transform);
            RectTransform barFill = CreateMinimalRect("StatBarFill", probeRoot.transform, active: true);
            barFill.anchorMax = new Vector2(0.15f, 1f);

            RectTransform cardRt = CreateMinimalRect("GachaCardProbe", probeRoot.transform, active: true);
            CanvasGroup cardCg = cardRt.gameObject.AddComponent<CanvasGroup>();
            cardCg.alpha = 0f;
            cardRt.localScale = new Vector3(0.05f, 0.9f, 1f);

            RectTransform starRt = CreateMinimalRect("VictoryStarProbe", probeRoot.transform, active: true);

            RectTransform modalRoot = CreateMinimalRect("ModalRootProbe", probeRoot.transform, active: true);
            RectTransform modalCard = CreateMinimalRect("ModalCardProbe", modalRoot, active: true);
            MetaModalEntranceAnimator modalAnim = MetaModalEntranceAnimator.Attach(modalCard, new Vector2(0f, 12f));

            bool prevForce = NightTicketUiMotion.ForceImmediateSettleForTests;
            NightTicketUiMotion.ForceImmediateSettleForTests = true;
            try
            {
                NightTicketUiMotion.RollCurrencyInt(goldTxt, 1000, 12500, MetaNumberFormatMode.CompactKiloMega);
                NightTicketUiMotion.RollCurrencyInt(diaTxt, 2, 1234, MetaNumberFormatMode.ThousandsN0);
                NightTicketUiMotion.TweenBarAnchorMaxX(barFill, 0.15f, 0.85f);
                NightTicketUiMotion.PlayCardFlipReveal(cardRt, cardCg, delay: 0.18f);
                NightTicketUiMotion.PlayStampScale(starRt, delay: 0.15f);
                modalAnim.PlayEntrance();
                MetaModalEntranceAnimator.CloseModal(modalRoot, modalAnim);
            }
            finally
            {
                NightTicketUiMotion.ForceImmediateSettleForTests = prevForce;
            }

            bool exactCurrencyAndBarSettle =
                string.Equals(goldTxt.text, "12.5K", StringComparison.Ordinal) &&
                string.Equals(diaTxt.text, 1234.ToString("N0"), StringComparison.Ordinal) &&
                Mathf.Abs(barFill.anchorMax.x - 0.85f) < 0.0001f &&
                (cardRt.localScale - Vector3.one).sqrMagnitude < 0.0001f &&
                Mathf.Abs(cardCg.alpha - 1f) < 0.0001f &&
                (starRt.localScale - Vector3.one).sqrMagnitude < 0.0001f &&
                !modalRoot.gameObject.activeSelf &&
                !modalAnim.IsClosing &&
                (modalCard.localScale - Vector3.one).sqrMagnitude < 0.0001f;

            bool curvesValid =
                Mathf.Abs(NightTicketUiMotion.EvaluateEaseInQuad(0f) - 0f) < 0.0001f &&
                Mathf.Abs(NightTicketUiMotion.EvaluateEaseInQuad(1f) - 1f) < 0.0001f &&
                Mathf.Abs(NightTicketUiMotion.EvaluateEaseOutCubic(0f) - 0f) < 0.0001f &&
                Mathf.Abs(NightTicketUiMotion.EvaluateEaseOutCubic(1f) - 1f) < 0.0001f &&
                NightTicketUiMotion.EvaluateEaseOutBack(0.60f) > 1.0f &&
                Mathf.Abs(NightTicketUiMotion.EvaluateEaseOutBack(1f) - 1f) < 0.0001f &&
                Mathf.Abs(NightTicketUiMotion.EvaluateCardFlipScaleX(0f) - 0.05f) < 0.0001f &&
                Mathf.Abs(NightTicketUiMotion.EvaluateCardFlipScaleX(0.72f) - 1.06f) < 0.0001f &&
                Mathf.Abs(NightTicketUiMotion.EvaluateCardFlipScaleX(1f) - 1f) < 0.0001f &&
                Mathf.Abs(NightTicketUiMotion.EvaluateStampBounce(0f, 1.85f, 0.94f) - 1.85f) < 0.0001f &&
                Mathf.Abs(NightTicketUiMotion.EvaluateStampBounce(1f, 1.85f, 0.94f) - 1f) < 0.0001f;

            Check("M13a: NightTicketUiMotion & MetaModalEntranceAnimator enforce EditMode instant-settle safety, exact authoritative currency/bar/scale/alpha values, and valid curve boundaries",
                immediateInEditMode && exactCurrencyAndBarSettle && curvesValid,
                ref pass, ref fail);

            // (b) CharacterVisualProfile non-null & distinct poses/accents across WS vs MB vs Se, Featured Thumbs, 8 PvE Bosses, and 100 PvP Rivals
            BaseDataRoot baseData = svc.BaseData;
            List<CharacterBaseData> chars = baseData.characters;
            bool allCharsNonNull = chars != null && chars.Count == 36;
            CharacterBaseData sampleWs = null;
            CharacterBaseData sampleMb = null;
            CharacterBaseData sampleSe = null;

            var distinctCatalogPoses = new HashSet<Sprite>();
            var distinctCatalogPortraits = new HashSet<Sprite>();

            if (chars != null)
            {
                for (int i = 0; i < chars.Count; i++)
                {
                    CharacterBaseData ch = chars[i];
                    CharacterVisualProfile prof = SpikeMetaVisualFactory.ResolveCharacterVisualProfile(baseData, ch);
                    allCharsNonNull &= prof.fullPoseSprite != null &&
                                       prof.portraitSprite != null &&
                                       !string.IsNullOrEmpty(prof.classFullLabel) &&
                                       !string.IsNullOrEmpty(prof.jerseyTag);
                    if (prof.fullPoseSprite != null) distinctCatalogPoses.Add(prof.fullPoseSprite);
                    if (prof.portraitSprite != null) distinctCatalogPortraits.Add(prof.portraitSprite);

                    if (sampleWs == null && string.Equals(ch.DisplayClassCode, "WS", StringComparison.OrdinalIgnoreCase)) sampleWs = ch;
                    else if (sampleMb == null && string.Equals(ch.DisplayClassCode, "MB", StringComparison.OrdinalIgnoreCase)) sampleMb = ch;
                    else if (sampleSe == null && string.Equals(ch.DisplayClassCode, "Se", StringComparison.OrdinalIgnoreCase)) sampleSe = ch;
                }
            }

            CharacterVisualProfile wsProf = SpikeMetaVisualFactory.ResolveCharacterVisualProfile(baseData, sampleWs);
            CharacterVisualProfile mbProf = SpikeMetaVisualFactory.ResolveCharacterVisualProfile(baseData, sampleMb);
            CharacterVisualProfile seProf = SpikeMetaVisualFactory.ResolveCharacterVisualProfile(baseData, sampleSe);

            bool roleClassesDistinct =
                sampleWs != null && sampleMb != null && sampleSe != null &&
                !ReferenceEquals(wsProf.fullPoseSprite, mbProf.fullPoseSprite) &&
                !ReferenceEquals(wsProf.fullPoseSprite, seProf.fullPoseSprite) &&
                !ReferenceEquals(mbProf.fullPoseSprite, seProf.fullPoseSprite) &&
                !ReferenceEquals(wsProf.portraitSprite, mbProf.portraitSprite) &&
                !ReferenceEquals(wsProf.portraitSprite, seProf.portraitSprite) &&
                !ReferenceEquals(mbProf.portraitSprite, seProf.portraitSprite) &&
                wsProf.spotlightAuraColor != mbProf.spotlightAuraColor &&
                wsProf.spotlightAuraColor != seProf.spotlightAuraColor &&
                !string.Equals(wsProf.classFullLabel, mbProf.classFullLabel, StringComparison.Ordinal) &&
                !string.Equals(wsProf.classFullLabel, seProf.classFullLabel, StringComparison.Ordinal);

            var featuredThumbPortraits = new HashSet<Sprite>();
            if (chars != null && chars.Count >= 4)
            {
                for (int t = 0; t < 4; t++)
                {
                    CharacterBaseData tb = chars[chars.Count - 1 - t];
                    CharacterVisualProfile tp = SpikeMetaVisualFactory.ResolveCharacterVisualProfile(baseData, tb, slotSalt: t);
                    if (tp.portraitSprite != null) featuredThumbPortraits.Add(tp.portraitSprite);
                }
            }

            var stageBossSprites = new HashSet<Sprite>();
            var stageBossAuras = new HashSet<Color32>();
            bool allBossesValid = baseData.stages != null && baseData.stages.Count == 11;
            if (baseData.stages != null)
            {
                for (int i = 0; i < baseData.stages.Count; i++)
                {
                    CharacterVisualProfile bp = SpikeMetaVisualFactory.ResolveStageBossVisualProfile(baseData, baseData.stages[i]);
                    allBossesValid &= bp.fullPoseSprite != null && !string.IsNullOrEmpty(bp.classFullLabel);
                    if (bp.fullPoseSprite != null) stageBossSprites.Add(bp.fullPoseSprite);
                    stageBossAuras.Add(bp.spotlightAuraColor);
                }
            }

            var pvpRivalSprites = new HashSet<Sprite>();
            var pvpRivalAuras = new HashSet<Color32>();
            bool allRivalsValid = baseData.pvpRivals != null && baseData.pvpRivals.Count == 100;
            if (baseData.pvpRivals != null)
            {
                for (int i = 0; i < baseData.pvpRivals.Count; i++)
                {
                    CharacterVisualProfile rp = SpikeMetaVisualFactory.ResolvePvpRivalVisualProfile(baseData, baseData.pvpRivals[i], i);
                    allRivalsValid &= rp.fullPoseSprite != null && !string.IsNullOrEmpty(rp.classFullLabel);
                    if (rp.fullPoseSprite != null) pvpRivalSprites.Add(rp.fullPoseSprite);
                    pvpRivalAuras.Add(rp.spotlightAuraColor);
                }
            }

            SpikeMetaVisualFactory.ResolveHighRarityGachaFeedback(baseData, "S", out Color sAura, out bool sHigh, out bool sRank);
            SpikeMetaVisualFactory.ResolveHighRarityGachaFeedback(baseData, "A+", out _, out bool aPlusHigh, out bool aPlusSRank);
            SpikeMetaVisualFactory.ResolveHighRarityGachaFeedback(baseData, "D", out _, out bool dHigh, out _);

            Check($"M13b: CharacterVisualProfile resolves non-null distinct poses/portraits/auras across WS/MB/Se (poses={distinctCatalogPoses.Count}/36, portraits={distinctCatalogPortraits.Count}/36, thumbs={featuredThumbPortraits.Count}/4), PvE Stages ({stageBossSprites.Count}/11), PvP Rivals (distinctPoses={pvpRivalSprites.Count}, count={baseData.pvpRivals?.Count ?? 0}), and High-Rarity Gacha feedback",
                allCharsNonNull &&
                roleClassesDistinct &&
                distinctCatalogPoses.Count == 36 &&
                distinctCatalogPortraits.Count == 36 &&
                featuredThumbPortraits.Count == 4 &&
                allBossesValid && stageBossSprites.Count >= 8 && stageBossAuras.Count >= 6 &&
                allRivalsValid && pvpRivalSprites.Count >= 6 && pvpRivalAuras.Count >= 6 &&
                sHigh && sRank && sAura == SpikeMetaVisualFactory.HighRaritySolarGold &&
                aPlusHigh && !aPlusSRank && !dHigh,
                ref pass, ref fail);
        }
        finally
        {
            if (probeRoot != null)
            {
                UnityEngine.Object.DestroyImmediate(probeRoot);
            }
        }
    }

    private static RectTransform CreateMinimalRect(string name, Transform parent, bool active)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.SetActive(active);
        return go.GetComponent<RectTransform>();
    }

    private static Button CreateMinimalButton(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        return go.GetComponent<Button>();
    }

    private static Text CreateMinimalText(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        go.transform.SetParent(parent, false);
        return go.GetComponent<Text>();
    }

    private static Slider CreateMinimalSlider(string name, Transform parent, float initialVal)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Slider));
        go.transform.SetParent(parent, false);
        Slider s = go.GetComponent<Slider>();
        s.minValue = 0f;
        s.maxValue = 1f;
        s.SetValueWithoutNotify(initialVal);
        return s;
    }

    private static int CountOverflowInBatch(BatchRecruitmentOutcome batch)
    {
        if (batch?.results == null) return 0;
        int count = 0;
        for (int i = 0; i < batch.results.Count; i++)
        {
            if (batch.results[i] != null && batch.results[i].overflowConverted)
                count++;
        }
        return count;
    }

    private static bool IsAggregatedStonesSortedDescending(BaseDataRoot baseData, List<BreakthroughMaterialEntry> stones)
    {
        if (baseData == null || stones == null) return false;
        for (int i = 0; i + 1 < stones.Count; i++)
        {
            int curOrd = baseData.GetRaritySortOrder(stones[i].rarity);
            int nextOrd = baseData.GetRaritySortOrder(stones[i + 1].rarity);
            if (curOrd < nextOrd)
                return false;
        }
        return true;
    }

    // =========================================================================
    // M07 PART A — NATIVE Sim_SetCharacterStats / TryGetCharacterStats BRIDGE
    // =========================================================================
    private static void RunM07NativeStatsBridgeChecks(ref int pass, ref int fail, ref int blocked)
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "SpikeMetaQa_M07_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            SpikeNativeBridge.TryResetCharacterStats();
            bool gotBaselinePlayer = TryReadNativeCharacterStats(SpikeNativeBridge.PLAYER_ENTITY_ID, out float basePAtk, out float basePDef, out float basePSpd, out float basePJmp);
            bool gotBaselineOpp = TryReadNativeCharacterStats(SpikeNativeBridge.OPPONENT_ENTITY_ID, out float baseOAtk, out float baseODef, out float baseOSpd, out float baseOJmp);

            if (!gotBaselinePlayer || !gotBaselineOpp)
            {
                blocked++;
                Debug.LogWarning("[META_QA] BLOCKED: Native simulation must be initialized before TryGetCharacterStats.");
                return;
            }

            SpikeMetaDataService svc = CreateIsolatedService(tempDir, "m07_native.json", seed: 505);
            OwnedCharacterData equipped = svc.GetEquippedOwnedCharacter();
            equipped.attack = 173;
            equipped.defense = 149;
            equipped.speed = 158;
            equipped.jump = 166;

            StageBaseData stage = svc.BaseData.GetStage("stage_01") ?? svc.BaseData.stages[svc.BaseData.stages.Count - 1];
            StageProgressData stgProg = svc.GetStageProgress(stage.id);
            if (stgProg != null) stgProg.unlocked = true;
            bool configured = SpikeMetaSession.ConfigurePvEMatch(svc, stage.id, out _);
            bool applied = configured && SpikeMetaSession.ApplySessionStatsToNative();

            bool readPlayer = TryReadNativeCharacterStats(SpikeNativeBridge.PLAYER_ENTITY_ID, out float setPAtk, out float setPDef, out float setPSpd, out float setPJmp);
            bool readOpp = TryReadNativeCharacterStats(SpikeNativeBridge.OPPONENT_ENTITY_ID, out float setOAtk, out float setODef, out float setOSpd, out float setOJmp);

            bool customStatsMatched = applied && readPlayer && readOpp &&
                                      Mathf.Abs(setPAtk - 173f) < 0.01f &&
                                      Mathf.Abs(setPDef - 149f) < 0.01f &&
                                      Mathf.Abs(setPSpd - 158f) < 0.01f &&
                                      Mathf.Abs(setPJmp - 166f) < 0.01f &&
                                      Mathf.Abs(setOAtk - stage.opponentAttack) < 0.01f &&
                                      Mathf.Abs(setODef - stage.opponentDefense) < 0.01f &&
                                      Mathf.Abs(setOSpd - stage.opponentSpeed) < 0.01f &&
                                      Mathf.Abs(setOJmp - stage.opponentJump) < 0.01f;

            Check($"M07: SpikeMetaSession applies custom stats to C++ PLAYER(0)=({setPAtk},{setPDef},{setPSpd},{setPJmp}) and OPPONENT_1(3)=({setOAtk},{setODef},{setOSpd},{setOJmp}) via TrySetCharacterStats & reads back via TryGetCharacterStats",
                customStatsMatched, ref pass, ref fail);

            SpikeMetaSession.ClearActiveMatch(resetNativeStats: true, service: svc);
            bool readResetPlayer = TryReadNativeCharacterStats(SpikeNativeBridge.PLAYER_ENTITY_ID, out float rstPAtk, out float rstPDef, out float rstPSpd, out float rstPJmp);
            bool readResetOpp = TryReadNativeCharacterStats(SpikeNativeBridge.OPPONENT_ENTITY_ID, out float rstOAtk, out float rstODef, out float rstOSpd, out float rstOJmp);

            bool resetMatched = !SpikeMetaSession.IsMetaMatchActive && readResetPlayer && readResetOpp &&
                                Mathf.Abs(rstPAtk - basePAtk) < 0.01f &&
                                Mathf.Abs(rstPDef - basePDef) < 0.01f &&
                                Mathf.Abs(rstPSpd - basePSpd) < 0.01f &&
                                Mathf.Abs(rstPJmp - basePJmp) < 0.01f &&
                                Mathf.Abs(rstOAtk - baseOAtk) < 0.01f &&
                                Mathf.Abs(rstODef - baseODef) < 0.01f &&
                                Mathf.Abs(rstOSpd - baseOSpd) < 0.01f &&
                                Mathf.Abs(rstOJmp - baseOJmp) < 0.01f;

            Check("M07: SpikeMetaSession.ClearActiveMatch() resets native C++ character stats cleanly to baseline",
                resetMatched, ref pass, ref fail);

            RunM14InteractiveTutorialThreeStagePlayModeChecks(ref pass, ref fail, ref blocked);
        }
        finally
        {
            SpikeMetaSession.ClearActiveMatch(resetNativeStats: true);
            try
            {
                if (Directory.Exists(tempDir))
                    Directory.Delete(tempDir, recursive: true);
            }
            catch
            {
                // Ignore temp cleanup locks
            }
        }
    }

    // =========================================================================
    // M14 — 3-STAGE INTERACTIVE TUTORIAL END-TO-END PLAYMODE CHECK
    // =========================================================================
    private static void RunM14InteractiveTutorialThreeStagePlayModeChecks(ref int pass, ref int fail, ref int blocked)
    {
        SpikeSimulationManager manager = SpikeSimulationManager.Instance ??
                                         UnityEngine.Object.FindFirstObjectByType<SpikeSimulationManager>(FindObjectsInactive.Include);
        Presentation.CameraSystem.CameraFollow cameraFollow =
            UnityEngine.Object.FindFirstObjectByType<Presentation.CameraSystem.CameraFollow>(FindObjectsInactive.Include);

        if (manager == null || manager.State != SpikeSimulationManager.RunState.Running ||
            manager.DataTable == null || manager.InputAdapter == null || cameraFollow == null)
        {
            blocked++;
            Debug.LogWarning("[META_QA] BLOCKED: M14 3-Stage Interactive Tutorial PlayMode check requires running SpikeSimulationManager, DataTable, InputAdapter, and CameraFollow.");
            return;
        }

        string realSavePath = Path.Combine(Application.persistentDataPath, SpikeMetaDataService.PlayerSaveFileName);
        string realSaveBakPath = realSavePath + ".bak";
        bool hadRealSave = File.Exists(realSavePath);
        byte[] savedRealBytes = hadRealSave ? File.ReadAllBytes(realSavePath) : null;
        bool hadRealSaveBak = File.Exists(realSaveBakPath);
        byte[] savedRealBakBytes = hadRealSaveBak ? File.ReadAllBytes(realSaveBakPath) : null;

        bool prevManualMode = manager.ManualTickMode;
        bool prevExclusive = manager.InputAdapter.InjectionExclusive;
        bool prevSpikeAssist = SpikeNativeBridge.GetSpikeAssistEnabled();
        bool prevCompletedFlag = SpikeMetaDataService.Instance.CurrentSave != null &&
                                 SpikeMetaDataService.Instance.CurrentSave.hasCompletedTutorial;

        try
        {
            manager.ManualTickMode = true;
            manager.InputAdapter.InjectionExclusive = true;
            manager.InputAdapter.ClearInjected();
            if (SpikeMetaDataService.Instance.CurrentSave != null)
            {
                SpikeMetaDataService.Instance.CurrentSave.hasCompletedTutorial = false;
            }

            // 1) Stage 0 startup: StartInteractiveTutorial(0) + StepOnce()
            manager.StartInteractiveTutorial(0);
            bool stage0Stepped = manager.StepOnce();
            SpikeInteractiveTutorialDirector director = manager.InteractiveTutorialDirector ?? SpikeInteractiveTutorialDirector.Instance;
            bool stage0StartedOk =
                stage0Stepped &&
                manager.IsInteractiveTutorialActive &&
                SpikeNativeBridge.GetTutorialMode() &&
                director != null &&
                director.IsActive &&
                director.CurrentStageIndex == 0;
            Check($"M14: StartInteractiveTutorial(0) activates IsInteractiveTutorialActive, commits tick 1 immediately (stepped={stage0Stepped}, tableTick={manager.DataTable.CurrentTick}), native GetTutorialMode() == true, and CurrentStageIndex == 0",
                stage0StartedOk, ref pass, ref fail);

            if (director == null)
                return;

            // 2) Stage 1 (Stationary Low Ball + 3 Spike Trajectories): 10 idle ticks -> ball 100% motionless & Alive at Y~408 + FixedCameraOverrideActive
            director.JumpToStage(1);
            for (int t = 0; t < 10; t++)
            {
                manager.InputAdapter.ClearInjected();
                manager.StepOnce();
                cameraFollow.ApplyFramingNow();
            }
            bool gotStage1Ball = manager.DataTable.TryGetEntity(Assets.Table.SimulationDataTable.ENTITY_BALL, out var ballS1);
            bool stage1StationaryOk =
                gotStage1Ball &&
                director.CurrentStageIndex == 1 &&
                ballS1.stateFrame == -1 &&
                Mathf.Abs(ballS1.ballSpeed) < 0.001f &&
                Mathf.Abs(ballS1.posY - 408f) < 2f &&
                cameraFollow.IsFixedCameraOverrideActive;
            Check($"M14: Stage 2 (JumpToStage(1)) holds stationary low ball motionless & Alive for 10 idle ticks (stateFrame={ballS1.stateFrame}, speed={ballS1.ballSpeed:F4}, posY={ballS1.posY:F1}) with FixedCameraOverrideActive",
                stage1StationaryOk, ref pass, ref fail);

            // 3) Stage 2 Phase 0 (Stationary High Ball near Net X~1275, 5 idle ticks) -> SkipCurrentPhaseOrStage() into Phase 1 (5 Backcourt Sets, 3 ticks, 0 camera drift)
            director.JumpToStage(2);
            for (int t = 0; t < 5; t++)
            {
                manager.InputAdapter.ClearInjected();
                manager.StepOnce();
                cameraFollow.ApplyFramingNow();
            }
            Vector3 lockedCamWorldPos = cameraFollow.transform.position;
            Vector2 lockedOverrideXY = cameraFollow.FixedCameraOverrideWorldXY;
            float lockedOverrideOrtho = cameraFollow.FixedCameraOverrideOrthoSize;

            bool gotStage2Phase0Ball = manager.DataTable.TryGetEntity(Assets.Table.SimulationDataTable.ENTITY_BALL, out var ballS2P0);
            bool stage2Phase0Ok =
                gotStage2Phase0Ball &&
                director.CurrentStageIndex == 2 &&
                director.CurrentPhaseIndex == 0 &&
                cameraFollow.IsFixedCameraOverrideActive &&
                Mathf.Abs(ballS2P0.posX - 1275f) < 2f &&
                ballS2P0.stateFrame == -1 &&
                Mathf.Abs(ballS2P0.ballSpeed) < 0.001f;

            director.SkipCurrentPhaseOrStage();
            bool enteredPhase1FiveReps = director.CurrentStageIndex == 2 &&
                                         director.CurrentPhaseIndex == 1 &&
                                         director.RequiredRepsInPhase == 5;

            float maxCamPosDrift = 0f;
            for (int t = 0; t < 3; t++)
            {
                manager.InputAdapter.ClearInjected();
                manager.StepOnce();
                cameraFollow.ApplyFramingNow();
                float stepDrift = Vector2.Distance(cameraFollow.transform.position, lockedCamWorldPos);
                if (stepDrift > maxCamPosDrift) maxCamPosDrift = stepDrift;
            }
            float overrideParamDrift = Vector2.Distance(cameraFollow.FixedCameraOverrideWorldXY, lockedOverrideXY) +
                                       Mathf.Abs(cameraFollow.FixedCameraOverrideOrthoSize - lockedOverrideOrtho);
            bool gotStage2Phase1Ball = manager.DataTable.TryGetEntity(Assets.Table.SimulationDataTable.ENTITY_BALL, out var ballS2P1);
            bool stage2Phase1Ok =
                enteredPhase1FiveReps &&
                gotStage2Phase1Ball &&
                ballS2P1.stateFrame == -1 &&
                ballS2P1.ballSpeed > 4f &&
                ballS2P1.lastAct == (int)SimActionState.Set &&
                cameraFollow.IsFixedCameraOverrideActive &&
                maxCamPosDrift < 1e-4f &&
                overrideParamDrift < 1e-4f &&
                SpikeNativeBridge.GetSpikeAssistEnabled();

            Check($"M14: Stage 3 (JumpToStage(2)) holds stationary net ball (posX={ballS2P0.posX:F1}, speed={ballS2P0.ballSpeed:F4}) then Phase 1 (5 reps) launches backcourt Set (speed={ballS2P1.ballSpeed:F2}, lastAct={ballS2P1.lastAct}) with 0 camera drift ({maxCamPosDrift:F6}m) & SpikeAssist=true",
                stage2Phase0Ok && stage2Phase1Ok, ref pass, ref fail);

            // 4) SkipCurrentPhaseOrStage() to completion -> IsTutorialCompleted && CurrentSave.hasCompletedTutorial
            director.SkipCurrentPhaseOrStage();
            bool completedAndPersisted =
                director.IsTutorialCompleted &&
                SpikeMetaDataService.Instance.CurrentSave != null &&
                SpikeMetaDataService.Instance.CurrentSave.hasCompletedTutorial;

            // 5) StopInteractiveTutorial(restoreNormalMatch: true) -> restores normal match, native tutorial off, camera override cleared
            manager.StopInteractiveTutorial(restoreNormalMatch: true);
            cameraFollow.ApplyFramingNow();
            bool teardownClean =
                !manager.IsInteractiveTutorialActive &&
                !SpikeNativeBridge.GetTutorialMode() &&
                !cameraFollow.IsFixedCameraOverrideActive;

            Check("M14: Completing tutorial sets IsTutorialCompleted & CurrentSave.hasCompletedTutorial == true, and StopInteractiveTutorial(true) clears tutorial mode & fixed camera override",
                completedAndPersisted && teardownClean, ref pass, ref fail);

            bool allDedicatedCourtScenesLoadable =
                Application.CanStreamedLevelBeLoaded("GameplayStage") &&
                Application.CanStreamedLevelBeLoaded("TutorialStage1") &&
                Application.CanStreamedLevelBeLoaded("TutorialStage2") &&
                Application.CanStreamedLevelBeLoaded("TutorialStage3");
            Check("M14: PlayMode BuildSettings can stream GameplayStage + TutorialStage1..3 via Application.CanStreamedLevelBeLoaded",
                allDedicatedCourtScenesLoadable, ref pass, ref fail);
        }
        finally
        {
            if (manager.IsInteractiveTutorialActive)
            {
                manager.StopInteractiveTutorial(restoreNormalMatch: true);
            }
            else
            {
                SpikeNativeBridge.SetTutorialMode(false);
                cameraFollow.ClearFixedCameraOverride();
            }
            SpikeNativeBridge.SetSpikeAssistEnabled(prevSpikeAssist);
            SpikeNativeBridge.TryResetCharacterStats();
            manager.InputAdapter.ClearInjected();
            manager.ResetMatch();
            manager.StepOnce();
            cameraFollow.ApplyFramingNow();
            manager.InputAdapter.InjectionExclusive = prevExclusive;
            manager.ManualTickMode = prevManualMode;

            if (SpikeMetaDataService.Instance.CurrentSave != null)
            {
                SpikeMetaDataService.Instance.CurrentSave.hasCompletedTutorial = prevCompletedFlag;
            }
            try
            {
                if (hadRealSave && savedRealBytes != null)
                    File.WriteAllBytes(realSavePath, savedRealBytes);
                else if (!hadRealSave && File.Exists(realSavePath))
                    File.Delete(realSavePath);

                if (hadRealSaveBak && savedRealBakBytes != null)
                    File.WriteAllBytes(realSaveBakPath, savedRealBakBytes);
                else if (!hadRealSaveBak && File.Exists(realSaveBakPath))
                    File.Delete(realSaveBakPath);
            }
            catch
            {
                // Ignore file restore race in temp session
            }
            ResetMetaServiceSingleton();
        }
    }

    private static void CheckM14_DedicatedCourtScenesAndStageBackgroundContracts(ref int pass, ref int fail)
    {
        bool filesExist =
            File.Exists(GameplayScenePath) &&
            File.Exists(SpikeDedicatedCourtScenesBuilder.GameplayStageScenePath) &&
            File.Exists(SpikeDedicatedCourtScenesBuilder.TutorialStage1ScenePath) &&
            File.Exists(SpikeDedicatedCourtScenesBuilder.TutorialStage2ScenePath) &&
            File.Exists(SpikeDedicatedCourtScenesBuilder.TutorialStage3ScenePath);

        bool sessionNamesOk =
            string.Equals(SpikeMetaSession.GameplaySceneName, "GameplayStage", StringComparison.Ordinal) &&
            string.Equals(SpikeMetaSession.GetTutorialStageSceneName(0), "TutorialStage1", StringComparison.Ordinal) &&
            string.Equals(SpikeMetaSession.GetTutorialStageSceneName(1), "TutorialStage2", StringComparison.Ordinal) &&
            string.Equals(SpikeMetaSession.GetTutorialStageSceneName(2), "TutorialStage3", StringComparison.Ordinal) &&
            SpikeMetaSession.IsCourtSceneName("GameplayStage") &&
            SpikeMetaSession.IsCourtSceneName("TutorialStage1") &&
            SpikeMetaSession.IsCourtSceneName("TutorialStage2") &&
            SpikeMetaSession.IsCourtSceneName("TutorialStage3") &&
            SpikeMetaSession.IsCourtSceneName("New Scene") &&
            !SpikeMetaSession.IsCourtSceneName(SpikeMetaSession.MainMenuSceneName);

        EditorBuildSettingsScene[] buildScenes = EditorBuildSettings.scenes ?? Array.Empty<EditorBuildSettingsScene>();
        string[] requiredCourtPaths =
        {
            GameplayScenePath,
            SpikeDedicatedCourtScenesBuilder.GameplayStageScenePath,
            SpikeDedicatedCourtScenesBuilder.TutorialStage1ScenePath,
            SpikeDedicatedCourtScenesBuilder.TutorialStage2ScenePath,
            SpikeDedicatedCourtScenesBuilder.TutorialStage3ScenePath
        };
        bool allInBuildSettings = buildScenes.Length >= 12;
        for (int i = 0; i < requiredCourtPaths.Length; i++)
        {
            string req = requiredCourtPaths[i];
            bool foundEnabled = false;
            for (int b = 0; b < buildScenes.Length; b++)
            {
                if (buildScenes[b] != null && buildScenes[b].enabled &&
                    string.Equals(buildScenes[b].path.Replace('\\', '/'), req, StringComparison.OrdinalIgnoreCase))
                {
                    foundEnabled = true;
                    break;
                }
            }
            allInBuildSettings &= foundEnabled;
        }

        Check($"M14: Dedicated court scenes exist on disk alongside New Scene.unity, register enabled in EditorBuildSettings (count={buildScenes.Length}), and match SpikeMetaSession court routing",
            filesExist && sessionNamesOk && allInBuildSettings, ref pass, ref fail);

        if (EditorApplication.isPlaying || !filesExist)
            return;

        Scene prevScene = SceneManager.GetActiveScene();
        string prevScenePath = prevScene.path;
        bool prevSceneDirty = prevScene.isDirty;
        if (prevSceneDirty)
            return;

        try
        {
            // 1) Inspect Assets/Scenes/GameplayStage.unity
            Scene gpScene = EditorSceneManager.OpenScene(SpikeDedicatedCourtScenesBuilder.GameplayStageScenePath, OpenSceneMode.Single);
            GameObject stageBgRoot = null;
            CourtLineRenderer gpCourt = null;
            SpikeInteractiveTutorialDirector gpTutDir = null;
            GameObject[] gpRoots = gpScene.GetRootGameObjects();
            for (int i = 0; i < gpRoots.Length; i++)
            {
                if (gpRoots[i] == null) continue;
                if (stageBgRoot == null && string.Equals(gpRoots[i].name, "StageBackground", StringComparison.Ordinal))
                    stageBgRoot = gpRoots[i];
                if (gpCourt == null)
                    gpCourt = gpRoots[i].GetComponentInChildren<CourtLineRenderer>(includeInactive: true);
                if (gpTutDir == null)
                    gpTutDir = gpRoots[i].GetComponentInChildren<SpikeInteractiveTutorialDirector>(includeInactive: true);
            }
            GameplayStageBackgroundController bgCtrl = stageBgRoot != null
                ? stageBgRoot.GetComponent<GameplayStageBackgroundController>()
                : null;
            bool gameplayStageOk =
                stageBgRoot != null &&
                stageBgRoot.transform.parent == null &&
                bgCtrl != null &&
                bgCtrl.StageBackgrounds != null &&
                bgCtrl.StageBackgrounds.Length >= 8 &&
                gpCourt != null &&
                gpCourt.ExternalStageBackgroundRenderer != null &&
                ReferenceEquals(gpCourt.ExternalStageBackgroundRenderer, bgCtrl.TargetBackgroundRenderer) &&
                (gpTutDir == null || !gpTutDir.AutoStartForDedicatedTutorialScene);

            // 2) Inspect Assets/Scenes/TutorialStage1..3.unity
            string[] tutPaths =
            {
                SpikeDedicatedCourtScenesBuilder.TutorialStage1ScenePath,
                SpikeDedicatedCourtScenesBuilder.TutorialStage2ScenePath,
                SpikeDedicatedCourtScenesBuilder.TutorialStage3ScenePath
            };
            bool allTutorialScenesOk = true;
            for (int sIdx = 0; sIdx < tutPaths.Length; sIdx++)
            {
                Scene tutScene = EditorSceneManager.OpenScene(tutPaths[sIdx], OpenSceneMode.Single);
                GameObject tutBgRoot = null;
                CourtLineRenderer tutCourt = null;
                SpikeInteractiveTutorialDirector tutDir = null;
                GameObject[] tutRoots = tutScene.GetRootGameObjects();
                for (int i = 0; i < tutRoots.Length; i++)
                {
                    if (tutRoots[i] == null) continue;
                    if (tutBgRoot == null && string.Equals(tutRoots[i].name, "StageBackground", StringComparison.Ordinal))
                        tutBgRoot = tutRoots[i];
                    if (tutCourt == null)
                        tutCourt = tutRoots[i].GetComponentInChildren<CourtLineRenderer>(includeInactive: true);
                    if (tutDir == null)
                        tutDir = tutRoots[i].GetComponentInChildren<SpikeInteractiveTutorialDirector>(includeInactive: true);
                }
                GameplayStageBackgroundController tutBgCtrl = tutBgRoot != null
                    ? tutBgRoot.GetComponent<GameplayStageBackgroundController>()
                    : null;
                allTutorialScenesOk &=
                    tutBgRoot != null &&
                    tutBgCtrl != null &&
                    tutBgCtrl.StageBackgrounds != null &&
                    tutBgCtrl.StageBackgrounds.Length >= 8 &&
                    tutCourt != null &&
                    tutCourt.ExternalStageBackgroundRenderer != null &&
                    tutDir != null &&
                    tutDir.AutoStartForDedicatedTutorialScene &&
                    tutDir.DedicatedSceneStageIndex == sIdx;
            }

            Check("M14: GameplayStage.unity wires top-level StageBackground (StageBackgrounds.Length >= 8 -> CourtLineRenderer.ExternalStageBackgroundRenderer) and TutorialStage1..3 serialize SpikeInteractiveTutorialDirector (DedicatedSceneStageIndex 0..2, AutoStart=true)",
                gameplayStageOk && allTutorialScenesOk, ref pass, ref fail);
        }
        finally
        {
            string restorePath = !string.IsNullOrEmpty(prevScenePath) && File.Exists(prevScenePath)
                ? prevScenePath
                : GameplayScenePath;
            EditorSceneManager.OpenScene(restorePath, OpenSceneMode.Single);
        }
    }

    // =========================================================================
    // HELPERS (REFLECTION, LOG HOOK, REAL SAVE BACKUP/RESTORE)
    // =========================================================================
    private static bool TryReadNativeCharacterStats(uint entityId, out float atk, out float def, out float spd, out float jmp)
    {
        atk = def = spd = jmp = 0f;
        MethodInfo[] methods = typeof(SpikeNativeBridge).GetMethods(BindingFlags.Public | BindingFlags.Static);
        for (int i = 0; i < methods.Length; i++)
        {
            MethodInfo m = methods[i];
            if (!string.Equals(m.Name, "TryGetCharacterStats", StringComparison.Ordinal))
                continue;

            ParameterInfo[] ps = m.GetParameters();
            object idArg = ps.Length > 0 && ps[0].ParameterType == typeof(int) ? (object)(int)entityId : entityId;
            if (ps.Length == 5)
            {
                object[] args = { idArg, 0f, 0f, 0f, 0f };
                bool ok = (bool)m.Invoke(null, args);
                if (ok)
                {
                    atk = Convert.ToSingle(args[1]);
                    def = Convert.ToSingle(args[2]);
                    spd = Convert.ToSingle(args[3]);
                    jmp = Convert.ToSingle(args[4]);
                }
                return ok;
            }

            if (ps.Length == 2)
            {
                Type structType = ps[1].ParameterType.GetElementType() ?? ps[1].ParameterType;
                object boxed = Activator.CreateInstance(structType);
                object[] args = { idArg, boxed };
                bool ok = (bool)m.Invoke(null, args);
                if (ok && args[1] != null)
                {
                    object s = args[1];
                    Type st = s.GetType();
                    atk = ReadFloatField(st, s, "attack", "atk");
                    def = ReadFloatField(st, s, "defense", "def");
                    spd = ReadFloatField(st, s, "speed", "spd");
                    jmp = ReadFloatField(st, s, "jump", "jmp");
                }
                return ok;
            }
        }
        return false;
    }

    private static float ReadFloatField(Type t, object instance, string primaryName, string fallbackName)
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        FieldInfo f = t.GetField(primaryName, flags) ?? t.GetField(fallbackName, flags);
        return f != null ? Convert.ToSingle(f.GetValue(instance)) : 0f;
    }

    private static RectTransform GetSceneViewRootRect(SpikeMainMenuController controller, MetaHubSceneId sceneId)
    {
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
        FieldInfo dictField = typeof(SpikeMainMenuController).GetField("sceneViews", flags);
        if (dictField == null || controller == null) return null;

        var dict = dictField.GetValue(controller) as System.Collections.IDictionary;
        if (dict == null || !dict.Contains(sceneId)) return null;

        object viewObj = dict[sceneId];
        if (viewObj == null) return null;
        PropertyInfo rootProp = viewObj.GetType().GetProperty("Root", BindingFlags.Public | BindingFlags.Instance);
        return rootProp != null ? rootProp.GetValue(viewObj) as RectTransform : null;
    }

    private static bool IsControllerOnScene(SpikeMainMenuController controller, MetaHubSceneId expected)
    {
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
        FieldInfo activeField = typeof(SpikeMainMenuController).GetField("activeSceneId", flags);
        if (activeField == null || controller == null) return false;

        var actualId = (MetaHubSceneId)activeField.GetValue(controller);
        if (actualId != expected) return false;

        RectTransform rootRect = GetSceneViewRootRect(controller, expected);
        return rootRect != null && rootRect.gameObject.activeInHierarchy;
    }

    private const string BackupCapturedSessionKey = "SpikeP05_BackupCaptured";
    private const string BackupExistedSessionKey = "SpikeP05_BackupExisted";
    private const string SaveBakBackupExistedSessionKey = "SpikeP05_SaveBakBackupExisted";
    private const string SettingsBackupExistedSessionKey = "SpikeP05_SettingsBackupExisted";
    private const string SettingsBakBackupExistedSessionKey = "SpikeP05_SettingsBakBackupExisted";

    private static string GetTempBackupFilePath()
    {
        return Path.Combine(Path.GetTempPath(), "SpikeMetaQa_RealPlayerSaveBackup.json");
    }

    private static string GetTempSaveBakBackupFilePath()
    {
        return Path.Combine(Path.GetTempPath(), "SpikeMetaQa_RealPlayerSaveBakBackup.json");
    }

    private static string GetTempSettingsBackupFilePath()
    {
        return Path.Combine(Path.GetTempPath(), "SpikeMetaQa_RealSettingsBackup.json");
    }

    private static string GetTempSettingsBakBackupFilePath()
    {
        return Path.Combine(Path.GetTempPath(), "SpikeMetaQa_RealSettingsBakBackup.json");
    }

    private static void BackupRealPlayerSaveAndResetSingleton()
    {
        _realSavePath = Path.Combine(Application.persistentDataPath, SpikeMetaDataService.PlayerSaveFileName);
        _realSaveExisted = File.Exists(_realSavePath);
        _realSaveBytes = _realSaveExisted ? File.ReadAllBytes(_realSavePath) : null;
        string realSaveBakPath = _realSavePath + ".bak";
        bool realSaveBakExisted = File.Exists(realSaveBakPath);
        byte[] realSaveBakBytes = realSaveBakExisted ? File.ReadAllBytes(realSaveBakPath) : null;

        _realSettingsPath = Path.Combine(Application.persistentDataPath, SpikeSettingsService.SettingsFileName);
        _realSettingsExisted = File.Exists(_realSettingsPath);
        _realSettingsBytes = _realSettingsExisted ? File.ReadAllBytes(_realSettingsPath) : null;
        string realSettingsBakPath = _realSettingsPath + ".bak";
        bool realSettingsBakExisted = File.Exists(realSettingsBakPath);
        byte[] realSettingsBakBytes = realSettingsBakExisted ? File.ReadAllBytes(realSettingsBakPath) : null;
        _backupCaptured = true;

        SessionState.SetBool(BackupCapturedSessionKey, true);
        SessionState.SetBool(BackupExistedSessionKey, _realSaveExisted);
        SessionState.SetBool(SaveBakBackupExistedSessionKey, realSaveBakExisted);
        SessionState.SetBool(SettingsBackupExistedSessionKey, _realSettingsExisted);
        SessionState.SetBool(SettingsBakBackupExistedSessionKey, realSettingsBakExisted);
        string tempBackupPath = GetTempBackupFilePath();
        string tempSaveBakPath = GetTempSaveBakBackupFilePath();
        string tempSettingsBackupPath = GetTempSettingsBackupFilePath();
        string tempSettingsBakPath = GetTempSettingsBakBackupFilePath();
        try
        {
            if (_realSaveExisted && _realSaveBytes != null)
                File.WriteAllBytes(tempBackupPath, _realSaveBytes);
            else if (File.Exists(tempBackupPath))
                File.Delete(tempBackupPath);

            if (realSaveBakExisted && realSaveBakBytes != null)
                File.WriteAllBytes(tempSaveBakPath, realSaveBakBytes);
            else if (File.Exists(tempSaveBakPath))
                File.Delete(tempSaveBakPath);

            if (_realSettingsExisted && _realSettingsBytes != null)
                File.WriteAllBytes(tempSettingsBackupPath, _realSettingsBytes);
            else if (File.Exists(tempSettingsBackupPath))
                File.Delete(tempSettingsBackupPath);

            if (realSettingsBakExisted && realSettingsBakBytes != null)
                File.WriteAllBytes(tempSettingsBakPath, realSettingsBakBytes);
            else if (File.Exists(tempSettingsBakPath))
                File.Delete(tempSettingsBakPath);
        }
        catch { }

        if (_realSaveExisted)
        {
            try { File.Delete(_realSavePath); } catch { }
        }
        if (realSaveBakExisted)
        {
            try { File.Delete(realSaveBakPath); } catch { }
        }
        ResetMetaServiceSingleton();
    }

    private static void RestoreRealPlayerSaveAndResetSingleton()
    {
        ResetMetaServiceSingleton();
        bool captured = _backupCaptured || SessionState.GetBool(BackupCapturedSessionKey, false);
        string savePath = !string.IsNullOrEmpty(_realSavePath)
            ? _realSavePath
            : Path.Combine(Application.persistentDataPath, SpikeMetaDataService.PlayerSaveFileName);
        string settingsPath = !string.IsNullOrEmpty(_realSettingsPath)
            ? _realSettingsPath
            : Path.Combine(Application.persistentDataPath, SpikeSettingsService.SettingsFileName);

        if (captured)
        {
            bool existed = _backupCaptured ? _realSaveExisted : SessionState.GetBool(BackupExistedSessionKey, false);
            bool saveBakExisted = SessionState.GetBool(SaveBakBackupExistedSessionKey, false);
            bool settingsExisted = _backupCaptured ? _realSettingsExisted : SessionState.GetBool(SettingsBackupExistedSessionKey, false);
            bool settingsBakExisted = SessionState.GetBool(SettingsBakBackupExistedSessionKey, false);
            string tempBackupPath = GetTempBackupFilePath();
            string tempSaveBakPath = GetTempSaveBakBackupFilePath();
            string tempSettingsBackupPath = GetTempSettingsBackupFilePath();
            string tempSettingsBakPath = GetTempSettingsBakBackupFilePath();
            try
            {
                byte[] bytesToRestore = _realSaveBytes;
                if (bytesToRestore == null && existed && File.Exists(tempBackupPath))
                    bytesToRestore = File.ReadAllBytes(tempBackupPath);

                if (existed && bytesToRestore != null)
                {
                    string dir = Path.GetDirectoryName(savePath);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                        Directory.CreateDirectory(dir);
                    File.WriteAllBytes(savePath, bytesToRestore);
                }
                else if (!existed && File.Exists(savePath))
                {
                    File.Delete(savePath);
                }

                string saveBakPath = savePath + ".bak";
                if (saveBakExisted && File.Exists(tempSaveBakPath))
                {
                    File.WriteAllBytes(saveBakPath, File.ReadAllBytes(tempSaveBakPath));
                }
                else if (!saveBakExisted && File.Exists(saveBakPath))
                {
                    File.Delete(saveBakPath);
                }

                byte[] settingsBytesToRestore = _realSettingsBytes;
                if (settingsBytesToRestore == null && settingsExisted && File.Exists(tempSettingsBackupPath))
                    settingsBytesToRestore = File.ReadAllBytes(tempSettingsBackupPath);

                if (settingsExisted && settingsBytesToRestore != null)
                {
                    string sDir = Path.GetDirectoryName(settingsPath);
                    if (!string.IsNullOrEmpty(sDir) && !Directory.Exists(sDir))
                        Directory.CreateDirectory(sDir);
                    File.WriteAllBytes(settingsPath, settingsBytesToRestore);
                }

                string settingsBakPath = settingsPath + ".bak";
                if (settingsBakExisted && File.Exists(tempSettingsBakPath))
                {
                    File.WriteAllBytes(settingsBakPath, File.ReadAllBytes(tempSettingsBakPath));
                }
                else if (!settingsBakExisted && File.Exists(settingsBakPath))
                {
                    File.Delete(settingsBakPath);
                }

                if (File.Exists(tempBackupPath))
                    File.Delete(tempBackupPath);
                if (File.Exists(tempSaveBakPath))
                    File.Delete(tempSaveBakPath);
                if (File.Exists(tempSettingsBackupPath))
                    File.Delete(tempSettingsBackupPath);
                if (File.Exists(tempSettingsBakPath))
                    File.Delete(tempSettingsBakPath);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[META_QA] Failed to restore backup save files: " + ex.Message);
            }
            finally
            {
                _backupCaptured = false;
                _realSaveBytes = null;
                _realSettingsBytes = null;
                SessionState.SetBool(BackupCapturedSessionKey, false);
                SessionState.SetBool(BackupExistedSessionKey, false);
                SessionState.SetBool(SaveBakBackupExistedSessionKey, false);
                SessionState.SetBool(SettingsBackupExistedSessionKey, false);
                SessionState.SetBool(SettingsBakBackupExistedSessionKey, false);
                ResetMetaServiceSingleton();
                ResetSettingsServiceSingleton();
            }
        }

        if (!File.Exists(savePath))
        {
            ResetMetaServiceSingleton();
            SpikeMetaDataService.Instance.EnsureInitialized();
            SpikeMetaDataService.Instance.SavePlayerData();
        }

        SpikeSettingsService.Instance.EnsureInitialized();
        if (!File.Exists(settingsPath))
        {
            SpikeSettingsService.Instance.Save();
        }
    }

    private static void SyncCountersToSessionState()
    {
        SessionState.SetInt("SpikeP05_EditPass", _editPass);
        SessionState.SetInt("SpikeP05_EditFail", _editFail);
        SessionState.SetInt("SpikeP05_PlayPass", _playPass);
        SessionState.SetInt("SpikeP05_PlayFail", _playFail);
        SessionState.SetInt("SpikeP05_PlayBlocked", _playBlocked);
    }

    private static void LoadCountersFromSessionState()
    {
        _editPass = SessionState.GetInt("SpikeP05_EditPass", _editPass);
        _editFail = SessionState.GetInt("SpikeP05_EditFail", _editFail);
        _playPass = SessionState.GetInt("SpikeP05_PlayPass", _playPass);
        _playFail = SessionState.GetInt("SpikeP05_PlayFail", _playFail);
        _playBlocked = SessionState.GetInt("SpikeP05_PlayBlocked", _playBlocked);
    }

    private static void ResetMetaServiceSingleton()
    {
        FieldInfo field = typeof(SpikeMetaDataService).GetField("sharedInstance", BindingFlags.NonPublic | BindingFlags.Static);
        field?.SetValue(null, null);
    }

    private static void ResetSettingsServiceSingleton()
    {
        FieldInfo field = typeof(SpikeSettingsService).GetField("sharedInstance", BindingFlags.NonPublic | BindingFlags.Static);
        field?.SetValue(null, null);
    }

    private static void AttachSmokeLogHook(bool attach)
    {
        if (attach && !_logHookActive)
        {
            Application.logMessageReceived += OnSmokeLogMessage;
            _logHookActive = true;
        }
        else if (!attach && _logHookActive)
        {
            Application.logMessageReceived -= OnSmokeLogMessage;
            _logHookActive = false;
        }
    }

    private static void OnSmokeLogMessage(string condition, string stackTrace, LogType type)
    {
        if (type == LogType.Exception || type == LogType.Error)
        {
            if (condition != null &&
                (condition.StartsWith("[META_QA]", StringComparison.Ordinal) ||
                 condition.StartsWith("[FirebaseEnvAnalytics]", StringComparison.Ordinal)))
                return;
            if (stackTrace != null &&
                stackTrace.IndexOf("Firebase.Platform.FirebaseEditorDispatcher", StringComparison.Ordinal) >= 0)
                return;
            _smokeErrorCount++;
            if (_firstSmokeError == null)
                _firstSmokeError = condition;
        }
    }

    private static void ResetCounters()
    {
        _editPass = 0;
        _editFail = 0;
        _playPass = 0;
        _playFail = 0;
        _playBlocked = 0;
        SyncCountersToSessionState();
    }

    private static void Check(string description, bool condition, ref int pass, ref int fail)
    {
        if (condition)
        {
            pass++;
            Debug.Log("[META_QA] PASS: " + description);
        }
        else
        {
            fail++;
            Debug.LogError("[META_QA] FAIL: " + description);
        }
    }
}

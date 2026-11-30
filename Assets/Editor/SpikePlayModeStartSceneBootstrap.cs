using System;
using System.IO;
using Spike.Meta;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Ensures pressing Play in Unity Editor starts from Assets/Scenes/MainMenu.unity by default,
/// unless an automated QA stage is running or the developer explicitly chose Current Open Scene.
/// </summary>
[InitializeOnLoad]
public static class SpikePlayModeStartSceneBootstrap
{
    public const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
    public const string BaseDataAssetPath = "Assets/StreamingAssets/base_data.json";
    public const string DefaultSettingsAssetPath = "Assets/StreamingAssets/settings_config.json";
    public const string StartFromMainMenuPrefKey = "Spike_StartFromMainMenu";

    private const string AutomatedQaSuspendedSessionKey = "Spike_AutomatedQaSuspended";
    private const string QaAcceptanceStageKey = "SpikeQaAcceptanceStage";
    private const string P05StandaloneStageKey = "SpikeP05StandaloneStage";

    private const string StartFromMainMenuMenuPath = "Spike/Play Mode Start/Start From MainMenu (Default)";
    private const string StartFromCurrentSceneMenuPath = "Spike/Play Mode Start/Start From Current Open Scene";
    private const string OpenPlayerSaveFolderMenuPath = "Spike/Data & Save/Open Player Save Folder (player_data.json)";
    private const string PingBaseDataMenuPath = "Spike/Data & Save/Ping base_data.json in Project";
    private const string OpenSettingsConfigMenuPath = "Spike/Data & Save/Open Settings Config (settings_config.json)";
    private const string PingDefaultSettingsMenuPath = "Spike/Data & Save/Ping default settings_config.json in Project";

    public static bool StartFromMainMenuEnabled
    {
        get => EditorPrefs.GetBool(StartFromMainMenuPrefKey, true);
        set => EditorPrefs.SetBool(StartFromMainMenuPrefKey, value);
    }

    static SpikePlayModeStartSceneBootstrap()
    {
        if (!EditorPrefs.HasKey(StartFromMainMenuPrefKey))
        {
            EditorPrefs.SetBool(StartFromMainMenuPrefKey, true);
        }

        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        EditorApplication.delayCall += OnEditorDelayCall;

        EnsureInitialSettingsExistOnDisk();

        if (IsAutomatedQaRunning())
        {
            SpikeSettingsService.Instance.PushTemporaryQaOverride();
        }
        else if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            ApplyConfiguredPlayModeStartScene();
        }
    }

    public static bool IsAutomatedQaRunning()
    {
        return Application.isBatchMode ||
               SessionState.GetBool(AutomatedQaSuspendedSessionKey, false) ||
               SessionState.GetInt(QaAcceptanceStageKey, 0) != 0 ||
               SessionState.GetInt(P05StandaloneStageKey, 0) != 0;
    }

    public static void SuspendForAutomatedQa()
    {
        SessionState.SetBool(AutomatedQaSuspendedSessionKey, true);
        EditorSceneManager.playModeStartScene = null;
        SpikeSettingsService.Instance.PushTemporaryQaOverride();
    }

    public static void RestoreAfterAutomatedQa()
    {
        SessionState.SetBool(AutomatedQaSuspendedSessionKey, false);
        SpikeSettingsService.Instance.PopTemporaryQaOverride();

        if (!EditorApplication.isPlaying)
        {
            EditorSceneManager.OpenScene(MainMenuScenePath);
        }

        if (StartFromMainMenuEnabled)
        {
            SceneAsset mainMenuAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuScenePath);
            EditorSceneManager.playModeStartScene = mainMenuAsset;
        }
        else
        {
            EditorSceneManager.playModeStartScene = null;
        }

        EnsureInitialPlayerSaveExistsOnDisk();
        EnsureInitialSettingsExistOnDisk();
    }

    public static void EnsureInitialPlayerSaveExistsOnDisk()
    {
        string savePath = Path.Combine(Application.persistentDataPath, "player_data.json");
        SpikeMetaDataService.Instance.EnsureInitialized();
        if (!File.Exists(savePath))
        {
            SpikeMetaDataService.Instance.SavePlayerData();
        }

        EnsureInitialSettingsExistOnDisk();
    }

    public static void EnsureInitialSettingsExistOnDisk()
    {
        try
        {
            SpikeSettingsService.Instance.EnsureInitialized();
            if (!File.Exists(SpikeSettingsService.Instance.SaveFilePath))
            {
                SpikeSettingsService.Instance.Save();
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[SpikePlayModeStart] Failed to initialize settings_config.json: " + ex.Message);
        }
    }

    public static void LogEditorStateVerification()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        string activePath = activeScene.IsValid() ? activeScene.path : "<invalid>";
        string playModeStartPath = EditorSceneManager.playModeStartScene != null
            ? AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
            : "<null>";
        string savePath = Path.Combine(Application.persistentDataPath, "player_data.json");
        bool saveExists = File.Exists(savePath);
        string settingsPath = SpikeSettingsService.Instance.SaveFilePath;
        bool settingsExists = File.Exists(settingsPath);
        Debug.Log($"[SPIKE_EDITOR_STATE_VERIFY] activeScene={activePath}, playModeStartScene={playModeStartPath}, startFromMainMenuPref={StartFromMainMenuEnabled}, playerDataExists={saveExists}, settingsConfigExists={settingsExists}, settingsConfigPath={settingsPath}");
    }

    private static void OnEditorDelayCall()
    {
        EnsureInitialSettingsExistOnDisk();

        if (IsAutomatedQaRunning())
            return;

        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            ApplyConfiguredPlayModeStartScene();
        }

        EnsureInitialPlayerSaveExistsOnDisk();
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode && IsAutomatedQaRunning())
        {
            SpikeSettingsService.Instance.PushTemporaryQaOverride();
        }
        else if (state == PlayModeStateChange.EnteredEditMode && !IsAutomatedQaRunning())
        {
            SpikeSettingsService.Instance.PopTemporaryQaOverride();
            ApplyConfiguredPlayModeStartScene();
        }
    }

    public static void ApplyConfiguredPlayModeStartScene()
    {
        if (IsAutomatedQaRunning())
            return;

        if (StartFromMainMenuEnabled)
        {
            SceneAsset mainMenuAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuScenePath);
            if (mainMenuAsset != null && EditorSceneManager.playModeStartScene != mainMenuAsset)
            {
                EditorSceneManager.playModeStartScene = mainMenuAsset;
            }
        }
        else if (EditorSceneManager.playModeStartScene != null)
        {
            EditorSceneManager.playModeStartScene = null;
        }
    }

    [MenuItem(StartFromMainMenuMenuPath, false, 10)]
    public static void EnableStartFromMainMenu()
    {
        StartFromMainMenuEnabled = true;
        SessionState.SetBool(AutomatedQaSuspendedSessionKey, false);
        SceneAsset mainMenuAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuScenePath);
        EditorSceneManager.playModeStartScene = mainMenuAsset;
        Debug.Log($"[SpikePlayModeStart] Play Mode Start Scene set to {MainMenuScenePath} (Default).");
    }

    [MenuItem(StartFromMainMenuMenuPath, true)]
    private static bool ValidateEnableStartFromMainMenu()
    {
        Menu.SetChecked(StartFromMainMenuMenuPath, StartFromMainMenuEnabled);
        return true;
    }

    [MenuItem(StartFromCurrentSceneMenuPath, false, 11)]
    public static void EnableStartFromCurrentOpenScene()
    {
        StartFromMainMenuEnabled = false;
        EditorSceneManager.playModeStartScene = null;
        Debug.Log("[SpikePlayModeStart] Play Mode Start Scene set to Current Open Scene (playModeStartScene = null).");
    }

    [MenuItem(StartFromCurrentSceneMenuPath, true)]
    private static bool ValidateEnableStartFromCurrentOpenScene()
    {
        Menu.SetChecked(StartFromCurrentSceneMenuPath, !StartFromMainMenuEnabled);
        return true;
    }

    [MenuItem(OpenPlayerSaveFolderMenuPath, false, 30)]
    public static void OpenPlayerSaveFolder()
    {
        Spike.Meta.SpikeMetaDataService.Instance.EnsureInitialized();
        Spike.Meta.SpikeMetaDataService.Instance.SavePlayerData();
        EditorUtility.RevealInFinder(Path.Combine(Application.persistentDataPath, "player_data.json"));
    }

    [MenuItem(PingBaseDataMenuPath, false, 31)]
    public static void PingBaseDataJsonInProject()
    {
        UnityEngine.Object asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(BaseDataAssetPath);
        if (asset == null)
        {
            Debug.LogWarning($"[SpikeDataSave] Asset not found at {BaseDataAssetPath}");
            return;
        }

        Selection.activeObject = asset;
        EditorGUIUtility.PingObject(asset);
    }

    [MenuItem(OpenSettingsConfigMenuPath, false, 32)]
    public static void OpenSettingsConfigFile()
    {
        SpikeSettingsService.Instance.EnsureInitialized();
        SpikeSettingsService.Instance.Save();
        EditorUtility.RevealInFinder(SpikeSettingsService.Instance.SaveFilePath);
    }

    [MenuItem(PingDefaultSettingsMenuPath, false, 33)]
    public static void PingDefaultSettingsJsonInProject()
    {
        UnityEngine.Object asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(DefaultSettingsAssetPath);
        if (asset == null)
        {
            Debug.LogWarning($"[SpikeDataSave] Asset not found at {DefaultSettingsAssetPath}");
            return;
        }

        Selection.activeObject = asset;
        EditorGUIUtility.PingObject(asset);
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Spike.Meta;
using Spike.UI.Meta;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem.UI;
#endif

/// <summary>
/// Editor Scene & Prefab Builder for Night Ticket v0.2.0 (Visual-First, Compact-Button Game UI):
/// Generates persistent Sprite assets (including WS/MB/Se & Volleyball Action Icons),
/// Floating TopHudBar (with 4-Icon Center Dock) & SharedSystemModals prefabs,
/// 7 dedicated Meta .unity scenes in Assets/Scenes/ (including PlayerUpgrade.unity),
/// and Gameplay HUD/Pause/Result panels in Assets/Resources/New Scene.unity (8 scenes total).
/// </summary>
public static partial class SpikeNightTicketSceneBuilder
{
    public const string SpritesFolder = "Assets/Resources/NightTicketSprites";
    public const string PrefabsFolder = "Assets/Prefabs/UI/NightTicket";
    public const string ScenesFolder = "Assets/Scenes";

    public const string TopHudPrefabPath = PrefabsFolder + "/TopHudBar.prefab";
    public const string SharedModalsPrefabPath = PrefabsFolder + "/SharedSystemModals.prefab";

    public const string MainMenuScenePath = ScenesFolder + "/MainMenu.unity";
    public const string PvECampaignScenePath = ScenesFolder + "/PvECampaign.unity";
    public const string PvPArenaScenePath = ScenesFolder + "/PvPArena.unity";
    public const string ShopScoutingScenePath = ScenesFolder + "/ShopScouting.unity";
    public const string PlayerManagementScenePath = ScenesFolder + "/PlayerManagement.unity";
    public const string PlayerUpgradeScenePath = ScenesFolder + "/PlayerUpgrade.unity";
    public const string InventoryVaultScenePath = ScenesFolder + "/InventoryVault.unity";
    public const string GameplayScenePath = "Assets/Resources/New Scene.unity";

    [MenuItem("Spike/UI/Build All Night Ticket Scenes & Prefabs", false, 1)]
    public static void BuildAllScenesAndPrefabs()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("[NightTicketBuilder] Cannot build scenes while Editor is in Play Mode.");
            return;
        }

        EnsureFullResolutionEditorQuality();
        EnsureFoldersExist();
        GenerateAllPersistentSprites();
        ResetVisualFactoryCaches();

        GameObject topHudPrefab = BuildTopHudBarPrefab();
        GameObject sharedModalsPrefab = BuildSharedSystemModalsPrefab();

        BuildMainMenuScene(topHudPrefab, sharedModalsPrefab);
        BuildPvECampaignScene(topHudPrefab, sharedModalsPrefab);
        BuildPvPArenaScene(topHudPrefab, sharedModalsPrefab);
        BuildShopScoutingScene(topHudPrefab, sharedModalsPrefab);
        BuildPlayerManagementScene(topHudPrefab, sharedModalsPrefab);
        BuildPlayerUpgradeScene(topHudPrefab, sharedModalsPrefab);
        BuildInventoryVaultScene(topHudPrefab, sharedModalsPrefab);

        InjectGameplayHudIntoNewScene();
        RegisterAllScenesInBuildSettings();

        EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
        SpikePlayModeStartSceneBootstrap.ApplyConfiguredPlayModeStartScene();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[NIGHT_TICKET_SCENE_BUILD_OK] Built v0.2.0 persistent sprites, 2 prefabs, 7 Meta .unity scenes, and Gameplay HUD in New Scene.unity (8 scenes total).");
    }

    // =========================================================================
    // COMMON SCENE SHELL & HELPERS
    // =========================================================================
    private struct MetaSceneScaffold
    {
        public Scene scene;
        public SpikeSceneRouter router;
        public Canvas canvas;
        public RectTransform fullBleed;
        public RectTransform safeLayer;
        public RectTransform bodyLayer;
        public RectTransform modalsLayer;
        public SpikeTopHudBarView topHud;
        public SpikeSharedModalsPresenter sharedModals;
        public Image arenaBackdrop;
    }

    private static MetaSceneScaffold CreateMetaSceneScaffold(
        string sceneTitle,
        bool isHomeScene,
        bool vividOpenCourt,
        GameObject topHudPrefab,
        GameObject sharedModalsPrefab,
        string customBackLabel = null)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // 1. Main Camera
        var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        camGo.tag = "MainCamera";
        camGo.transform.position = new Vector3(0f, 0f, -10f);
        var cam = camGo.GetComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = SpikeMetaVisualFactory.BgObsidian;

        // 2. EventSystem
        var esGo = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        var inputMod = esGo.AddComponent<InputSystemUIInputModule>();
        inputMod.AssignDefaultActions();
#else
        esGo.AddComponent<StandaloneInputModule>();
#endif

        // 3. SpikeSceneRouter
        var routerGo = new GameObject("SpikeSceneRouter", typeof(SpikeSceneRouter));
        var router = routerGo.GetComponent<SpikeSceneRouter>();

        // 4. Root Night Ticket Canvas (1920x1080 height-locked = exact 1.5x of 1280x720 web v0.2.0)
        Canvas canvas = SpikeMetaVisualFactory.CreateMetaCanvas("SpikeNightTicketCanvas", null, sortingOrder: 100);
        RectTransform fullBleed = SpikeMetaVisualFactory.CreateStretchRect("FullBleedLayer", canvas.transform);
        Image arenaBg = BuildFullBleedBackdrop(fullBleed, vividOpenCourt);

        RectTransform safeLayer = SpikeMetaVisualFactory.CreateStretchRect("SafeContentLayer", canvas.transform);
        var safeFitter = safeLayer.gameObject.AddComponent<MetaSafeAreaFitter>();
        safeFitter.Configure(includeReferencePadding: true);

        // 5. Scene Body Container (below 96px Floating TopHudBar)
        RectTransform bodyLayer = SpikeMetaVisualFactory.CreateStretchRect("SceneBody", safeLayer, 0f, 0f, 0f, 102f);

        // 6. Instantiate Floating TopHudBar Prefab ON TOP of SceneBody
        var topHudObj = (GameObject)PrefabUtility.InstantiatePrefab(topHudPrefab, safeLayer);
        topHudObj.name = "TopHudBar";
        var topHudRt = topHudObj.GetComponent<RectTransform>();
        topHudRt.anchorMin = new Vector2(0f, 1f);
        topHudRt.anchorMax = new Vector2(1f, 1f);
        topHudRt.pivot = new Vector2(0.5f, 1f);
        topHudRt.offsetMin = new Vector2(0f, -92f);
        topHudRt.offsetMax = Vector2.zero;

        var topHudView = topHudObj.GetComponent<SpikeTopHudBarView>();
        topHudView.ConfigureForScene(isHomeScene, sceneTitle, false, customBackLabel);

        // 7. Modals Container + SharedSystemModals Prefab Instance
        RectTransform modalsLayer = SpikeMetaVisualFactory.CreateStretchRect("ModalsContainer", canvas.transform);
        var sharedModalsObj = (GameObject)PrefabUtility.InstantiatePrefab(sharedModalsPrefab, modalsLayer);
        sharedModalsObj.name = "SharedSystemModals";
        SpikeMetaVisualFactory.StretchFull(sharedModalsObj.GetComponent<RectTransform>());
        var sharedModals = sharedModalsObj.GetComponent<SpikeSharedModalsPresenter>();

        router.AssignEditorReferences(sceneTitle, topHudView, sharedModals);

        return new MetaSceneScaffold
        {
            scene = scene,
            router = router,
            canvas = canvas,
            fullBleed = fullBleed,
            safeLayer = safeLayer,
            bodyLayer = bodyLayer,
            modalsLayer = modalsLayer,
            topHud = topHudView,
            sharedModals = sharedModals,
            arenaBackdrop = arenaBg
        };
    }

    private static Image BuildFullBleedBackdrop(Transform fullBleed, bool vividOpenCourt)
    {
        var baseDark = SpikeMetaVisualFactory.CreateImage("ObsidianBase", fullBleed, SpikeMetaVisualFactory.GetWhiteSprite(), new Color32(12, 15, 22, 255));
        SpikeMetaVisualFactory.StretchFull(baseDark.rectTransform);

        // Vivid unblurred arena photograph (zero PowerVR GPU blur, bright hardwood & stadium floodlights)
        Color photoTint = vividOpenCourt
            ? new Color(0.95f, 0.95f, 0.98f, 1.0f)
            : new Color(0.72f, 0.75f, 0.82f, 0.88f);
        var arena = SpikeMetaVisualFactory.CreateImage("ArenaBackdrop", fullBleed, SpikeMetaVisualFactory.GetArenaSprite("Gym"), photoTint);
        SpikeMetaVisualFactory.StretchFull(arena.rectTransform);

        float scrimAlpha = vividOpenCourt ? 0.22f : 0.44f;
        var darkVeil = SpikeMetaVisualFactory.CreateImage("AtmosphericScrim", fullBleed, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.035f, 0.045f, 0.065f, scrimAlpha));
        SpikeMetaVisualFactory.StretchFull(darkVeil.rectTransform);

        var vignette = SpikeMetaVisualFactory.CreateImage("EdgeVignette", fullBleed, SpikeMetaVisualFactory.GetEdgeVignetteSprite(), new Color(1f, 1f, 1f, vividOpenCourt ? 0.72f : 0.90f));
        SpikeMetaVisualFactory.StretchFull(vignette.rectTransform);
        return arena;
    }

    private static SerializedCharacterStageRig BuildStageRig(
        Transform parent,
        string name,
        Vector2 anchor,
        Vector2 anchoredPos,
        Vector2 rigSize,
        bool warmLighting = true,
        int watermarkFontSize = 196)
    {
        var rig = new CharacterStageRig(parent, name, anchor, anchoredPos, rigSize, warmLighting, true, watermarkFontSize);
        return new SerializedCharacterStageRig
        {
            root = rig.Root,
            watermarkText = rig.WatermarkText,
            skylightBeam = rig.SkylightBeam,
            radialHalo = rig.RadialHalo,
            floorTapeLine = rig.FloorTapeLine,
            groundShadow = rig.GroundShadow,
            characterImage = rig.CharacterImage
        };
    }

    private static SerializedRarityBadge BuildRarityBadge(Transform parent, string name, Vector2 size, int fontSize = 24)
    {
        var w = new RarityBadgeWidget(parent, name, size, fontSize);
        return new SerializedRarityBadge
        {
            background = w.Background,
            border = w.Border,
            label = w.Label
        };
    }

    private static SerializedStarRow BuildStarRow(Transform parent, string name, float starSize, float gap)
    {
        float totalW = starSize * 3f + gap * 2f;
        var root = SpikeMetaVisualFactory.CreateAnchoredRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(totalW, starSize));
        var arr = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            float x = -totalW * 0.5f + starSize * 0.5f + i * (starSize + gap);
            var img = SpikeMetaVisualFactory.CreateIcon($"Star_{i}", root, MetaIconKind.StarEmpty, SpikeMetaVisualFactory.TextMuted, new Vector2(starSize, starSize));
            img.rectTransform.anchoredPosition = new Vector2(x, 0f);
            arr[i] = img;
        }
        return new SerializedStarRow { stars = arr };
    }

    private static SerializedCircularPoolRing BuildPoolRing(Transform parent, string name, float diameter, bool symbolicOnly = false)
    {
        var w = new CircularPoolRingWidget(parent, name, diameter, symbolicOnly);
        return new SerializedCircularPoolRing
        {
            root = w.Root,
            trackRing = w.TrackRing,
            fillRing = w.FillRing,
            mainValueText = w.MainValueText,
            subLabelText = w.SubLabelText
        };
    }

    private static SerializedStatBarRow BuildStatBarRow(
        Transform parent,
        string label,
        float topY,
        float height = 62f,
        bool includeSteppers = false)
    {
        var root = SpikeMetaVisualFactory.CreateAnchoredRect($"Stat_{label}", parent, new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, topY), new Vector2(0f, height));
        root.anchorMin = new Vector2(0f, 1f);
        root.anchorMax = new Vector2(1f, 1f);
        root.offsetMin = new Vector2(0f, topY - height);
        root.offsetMax = new Vector2(0f, topY);

        float rightReserve = includeSteppers ? 168f : 0f;

        var nameTxt = SpikeMetaVisualFactory.CreateText("Name", root, label, 28, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.UpperLeft, exactSize: true);
        nameTxt.rectTransform.anchorMin = new Vector2(0f, 0.42f);
        nameTxt.rectTransform.anchorMax = new Vector2(0.38f, 1f);
        nameTxt.rectTransform.offsetMin = Vector2.zero;
        nameTxt.rectTransform.offsetMax = Vector2.zero;

        var valTxt = SpikeMetaVisualFactory.CreateText("Value", root, "120 / 150", 28, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.UpperRight, exactSize: true);
        valTxt.rectTransform.anchorMin = new Vector2(0.35f, 0.42f);
        valTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
        valTxt.rectTransform.offsetMin = Vector2.zero;
        valTxt.rectTransform.offsetMax = new Vector2(-rightReserve, 0f);

        var track = SpikeMetaVisualFactory.CreateFramedPanel("Track", root, new Color(1f, 1f, 1f, 0.10f), new Color(1f, 1f, 1f, 0.16f), out _, false, false);
        track.rectTransform.anchorMin = new Vector2(0f, 0f);
        track.rectTransform.anchorMax = new Vector2(1f, 0f);
        track.rectTransform.pivot = new Vector2(0.5f, 0f);
        track.rectTransform.offsetMin = new Vector2(0f, 4f);
        track.rectTransform.offsetMax = new Vector2(-rightReserve, 20f);

        var lockedFill = SpikeMetaVisualFactory.CreateImage("LockedCeilingZone", track.transform, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.03f, 0.04f, 0.05f, 0.65f));
        lockedFill.rectTransform.anchorMin = new Vector2(1f, 0f);
        lockedFill.rectTransform.anchorMax = Vector2.one;
        lockedFill.rectTransform.offsetMin = Vector2.zero;
        lockedFill.rectTransform.offsetMax = Vector2.zero;

        var pendingFill = SpikeMetaVisualFactory.CreateImage("PendingFill", track.transform, SpikeMetaVisualFactory.GetWhiteSprite(), SpikeMetaVisualFactory.Gold);
        pendingFill.rectTransform.anchorMin = Vector2.zero;
        pendingFill.rectTransform.anchorMax = new Vector2(0f, 1f);
        pendingFill.rectTransform.offsetMin = Vector2.zero;
        pendingFill.rectTransform.offsetMax = Vector2.zero;

        var curFill = SpikeMetaVisualFactory.CreateImage("CurrentFill", track.transform, SpikeMetaVisualFactory.GetWhiteSprite(), SpikeMetaVisualFactory.StatBarGray);
        curFill.rectTransform.anchorMin = Vector2.zero;
        curFill.rectTransform.anchorMax = new Vector2(0.6f, 1f);
        curFill.rectTransform.offsetMin = Vector2.zero;
        curFill.rectTransform.offsetMax = Vector2.zero;

        var capTick = SpikeMetaVisualFactory.CreateImage("CapMarker", track.transform, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.95f, 0.94f, 0.90f, 0.72f));
        capTick.rectTransform.anchorMin = new Vector2(0.75f, 0.5f);
        capTick.rectTransform.anchorMax = new Vector2(0.75f, 0.5f);
        capTick.rectTransform.sizeDelta = new Vector2(3.5f, 18f);

        Button minusBtn = null;
        Button plusBtn = null;
        if (includeSteppers)
        {
            minusBtn = SpikeMetaVisualFactory.CreateStyledButton(
                "Minus10Btn", root, "−",
                SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.HairlineStrong, SpikeMetaVisualFactory.TextPrimary, 30,
                out var mBg, out _, out var mLbl);
            mLbl.fontSize = 32;
            mBg.rectTransform.anchorMin = new Vector2(1f, 0.5f);
            mBg.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            mBg.rectTransform.pivot = new Vector2(1f, 0.5f);
            mBg.rectTransform.anchoredPosition = new Vector2(-82f, 0f);
            mBg.rectTransform.sizeDelta = new Vector2(74f, 54f);
            NightTicketButtonFX.Attach(minusBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.TextSecondary);

            plusBtn = SpikeMetaVisualFactory.CreateStyledButton(
                "Plus10Btn", root, "+",
                SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.Gold, SpikeMetaVisualFactory.Gold, 30,
                out var pBg, out _, out var pLbl);
            pLbl.fontSize = 32;
            pBg.rectTransform.anchorMin = new Vector2(1f, 0.5f);
            pBg.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            pBg.rectTransform.pivot = new Vector2(1f, 0.5f);
            pBg.rectTransform.anchoredPosition = Vector2.zero;
            pBg.rectTransform.sizeDelta = new Vector2(74f, 54f);
            NightTicketButtonFX.Attach(plusBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);
        }

        return new SerializedStatBarRow
        {
            root = root,
            nameText = nameTxt,
            valueText = valTxt,
            currentFill = curFill,
            pendingFill = pendingFill,
            lockedCeilingFill = lockedFill,
            capMarkerTick = capTick,
            minusStepBtn = minusBtn,
            plusStepBtn = plusBtn
        };
    }

    private static void BindClick(Button btn, UnityAction action, MetaUiSfxKind sfx = MetaUiSfxKind.Tap)
    {
        if (btn == null || action == null) return;
        UnityEventTools.AddPersistentListener(btn.onClick, action);
        var sfxTag = btn.GetComponent<MetaButtonSfxTag>();
        if (sfxTag == null) sfxTag = btn.gameObject.AddComponent<MetaButtonSfxTag>();
        sfxTag.Kind = sfx;
    }

    private static void BindClickInt(Button btn, UnityAction<int> action, int argument)
    {
        if (btn == null || action == null) return;
        UnityEventTools.AddIntPersistentListener(btn.onClick, action, argument);
    }

    // =========================================================================
    // 1. BUILD MAIN MENU SCENE — v0.2.0 OPEN COURT HUB (Assets/Scenes/MainMenu.unity)
    // =========================================================================
    private static void BuildMainMenuScene(GameObject topHudPrefab, GameObject sharedModalsPrefab)
    {
        MetaSceneScaffold sc = CreateMetaSceneScaffold("HOME", isHomeScene: true, vividOpenCourt: true, topHudPrefab, sharedModalsPrefab);
        var presenter = sc.bodyLayer.gameObject.AddComponent<MainMenuScenePresenter>();

        // 1) Center Open-Court Full-Body Equipped Athlete (zero dark enclosing box!)
        SerializedCharacterStageRig rig = BuildStageRig(
            sc.fullBleed, "HeroCharacterStageRig",
            new Vector2(0.47f, 0.08f), Vector2.zero, new Vector2(640f, 880f),
            warmLighting: true, watermarkFontSize: 220);

        // 2) Top-Left Floating Featured S-Rank Poster (348x220 -> opens Scouting)
        var posterBtn = SpikeMetaVisualFactory.CreateStyledButton(
            "Btn_FeaturedScoutPoster", sc.bodyLayer, string.Empty,
            new Color(0.065f, 0.075f, 0.098f, 0.90f),
            SpikeMetaVisualFactory.Gold,
            SpikeMetaVisualFactory.TextPrimary, 26,
            out var posterBg, out _, out _);
        posterBg.rectTransform.anchorMin = new Vector2(0f, 1f);
        posterBg.rectTransform.anchorMax = new Vector2(0f, 1f);
        posterBg.rectTransform.pivot = new Vector2(0f, 1f);
        posterBg.rectTransform.anchoredPosition = new Vector2(0f, -14f);
        posterBg.rectTransform.sizeDelta = new Vector2(360f, 224f);
        posterBg.gameObject.AddComponent<RectMask2D>();
        NightTicketButtonFX.Attach(posterBtn, NightButtonEffectKind.FoilWave, SpikeMetaVisualFactory.Gold);

        var posterGlow = SpikeMetaVisualFactory.CreateImage("PosterHalo", posterBg.transform, SpikeMetaVisualFactory.GetRadialHaloSprite(), new Color(0.95f, 0.74f, 0.30f, 0.42f));
        posterGlow.rectTransform.anchorMin = new Vector2(0.75f, 0.50f);
        posterGlow.rectTransform.anchorMax = new Vector2(0.75f, 0.50f);
        posterGlow.rectTransform.sizeDelta = new Vector2(230f, 230f);

        var posterPose = SpikeMetaVisualFactory.CreateImage("PosterPose", posterBg.transform, SpikeMetaVisualFactory.GetCharacterPoseSprite("spike"), Color.white);
        posterPose.preserveAspect = true;
        posterPose.rectTransform.anchorMin = new Vector2(0.52f, 0.04f);
        posterPose.rectTransform.anchorMax = new Vector2(0.98f, 0.96f);
        posterPose.rectTransform.offsetMin = Vector2.zero;
        posterPose.rectTransform.offsetMax = Vector2.zero;

        var posterRar = BuildRarityBadge(posterBg.transform, "PosterRarity", new Vector2(58f, 46f), 26);
        posterRar.background.rectTransform.anchorMin = new Vector2(0f, 1f);
        posterRar.background.rectTransform.anchorMax = new Vector2(0f, 1f);
        posterRar.background.rectTransform.pivot = new Vector2(0f, 1f);
        posterRar.background.rectTransform.anchoredPosition = new Vector2(16f, -16f);

        var posterTag = SpikeMetaVisualFactory.CreateText("FeaturedTag", posterBg.transform, "FEATURED", 22, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleLeft, exactSize: true);
        posterTag.rectTransform.anchorMin = new Vector2(0f, 1f);
        posterTag.rectTransform.anchorMax = new Vector2(0.62f, 1f);
        posterTag.rectTransform.offsetMin = new Vector2(84f, -56f);
        posterTag.rectTransform.offsetMax = new Vector2(0f, -18f);

        var posterName = SpikeMetaVisualFactory.CreateText("PosterName", posterBg.transform, "RYUJI ACE", 32, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleLeft, exactSize: true);
        posterName.rectTransform.anchorMin = new Vector2(0f, 0.34f);
        posterName.rectTransform.anchorMax = new Vector2(0.68f, 0.66f);
        posterName.rectTransform.offsetMin = new Vector2(18f, 0f);
        posterName.rectTransform.offsetMax = Vector2.zero;

        var posterSub = SpikeMetaVisualFactory.CreateText("PosterSub", posterBg.transform, "WS  ·  SCOUT ›", 25, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleLeft, exactSize: true);
        posterSub.rectTransform.anchorMin = new Vector2(0f, 0.08f);
        posterSub.rectTransform.anchorMax = new Vector2(0.68f, 0.34f);
        posterSub.rectTransform.offsetMin = new Vector2(18f, 0f);
        posterSub.rectTransform.offsetMax = Vector2.zero;

        // 3) Bottom-Left/Center Compact Hero Identity Pill (opens PlayerManagement)
        var manageBtn = SpikeMetaVisualFactory.CreateStyledButton(
            "Btn_EquippedHeroPill", sc.bodyLayer, string.Empty,
            new Color(0.060f, 0.070f, 0.092f, 0.92f),
            new Color(1f, 1f, 1f, 0.24f),
            SpikeMetaVisualFactory.TextPrimary, 28,
            out var eqBg, out _, out _);
        eqBg.rectTransform.anchorMin = new Vector2(0f, 0f);
        eqBg.rectTransform.anchorMax = new Vector2(0f, 0f);
        eqBg.rectTransform.pivot = new Vector2(0f, 0f);
        eqBg.rectTransform.anchoredPosition = new Vector2(0f, 12f);
        eqBg.rectTransform.sizeDelta = new Vector2(496f, 122f);
        NightTicketButtonFX.Attach(manageBtn, NightButtonEffectKind.AuraPulse, SpikeMetaVisualFactory.Gold);

        var eqRar = BuildRarityBadge(eqBg.transform, "EquippedRarity", new Vector2(68f, 58f), 30);
        eqRar.background.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        eqRar.background.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        eqRar.background.rectTransform.pivot = new Vector2(0f, 0.5f);
        eqRar.background.rectTransform.anchoredPosition = new Vector2(18f, 0f);

        var eqName = SpikeMetaVisualFactory.CreateText("AthleteName", eqBg.transform, "K. TANAKA", 36, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.LowerLeft, exactSize: true);
        eqName.rectTransform.anchorMin = new Vector2(0f, 0.50f);
        eqName.rectTransform.anchorMax = new Vector2(1f, 0.94f);
        eqName.rectTransform.offsetMin = new Vector2(102f, 0f);
        eqName.rectTransform.offsetMax = new Vector2(-92f, 0f);

        var btBadge = SpikeMetaVisualFactory.CreateFramedPanel("BtBadge", eqBg.transform, new Color(0.08f, 0.24f, 0.16f, 0.94f), SpikeMetaVisualFactory.Emerald, out _, pill: true, raycastTarget: false);
        btBadge.rectTransform.anchorMin = new Vector2(1f, 1f);
        btBadge.rectTransform.anchorMax = new Vector2(1f, 1f);
        btBadge.rectTransform.pivot = new Vector2(1f, 1f);
        btBadge.rectTransform.anchoredPosition = new Vector2(-46f, -14f);
        btBadge.rectTransform.sizeDelta = new Vector2(64f, 36f);
        var btTxt = SpikeMetaVisualFactory.CreateText("Txt", btBadge.transform, "+1", 22, FontStyle.Bold, SpikeMetaVisualFactory.Emerald, TextAnchor.MiddleCenter, exactSize: true);
        SpikeMetaVisualFactory.StretchFull(btTxt.rectTransform);

        var eqSub = SpikeMetaVisualFactory.CreateText("SubMeta", eqBg.transform, "WS  ·  #07  ·  LV.01", 25, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.UpperLeft, exactSize: true);
        eqSub.rectTransform.anchorMin = new Vector2(0f, 0.10f);
        eqSub.rectTransform.anchorMax = new Vector2(1f, 0.50f);
        eqSub.rectTransform.offsetMin = new Vector2(102f, 0f);
        eqSub.rectTransform.offsetMax = new Vector2(-48f, 0f);

        var eqChev = SpikeMetaVisualFactory.CreateText("Chevron", eqBg.transform, "›", 44, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleCenter, exactSize: true);
        eqChev.rectTransform.anchorMin = new Vector2(1f, 0.5f);
        eqChev.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        eqChev.rectTransform.pivot = new Vector2(1f, 0.5f);
        eqChev.rectTransform.anchoredPosition = new Vector2(-14f, 0f);
        eqChev.rectTransform.sizeDelta = new Vector2(32f, 56f);

        // 4) Bottom-Right Compact Corner Play Cluster (PvP Card + Stage Chip + Gold Play CTA)
        var cornerCluster = SpikeMetaVisualFactory.CreateAnchoredRect(
            "BottomRightPlayCluster", sc.bodyLayer,
            new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(0f, 12f), new Vector2(560f, 206f));

        // 4A) Compact PvP Card (196x138 on bottom-left of corner cluster)
        var pvpBtn = SpikeMetaVisualFactory.CreateStyledButton(
            "Btn_PlayPvPArena", cornerCluster, string.Empty,
            new Color(0.085f, 0.102f, 0.135f, 0.95f),
            SpikeMetaVisualFactory.Cyan,
            SpikeMetaVisualFactory.TextPrimary, 32,
            out var pvpBg, out _, out _);
        pvpBg.rectTransform.anchorMin = new Vector2(0f, 0f);
        pvpBg.rectTransform.anchorMax = new Vector2(0f, 0f);
        pvpBg.rectTransform.pivot = new Vector2(0f, 0f);
        pvpBg.rectTransform.anchoredPosition = Vector2.zero;
        pvpBg.rectTransform.sizeDelta = new Vector2(198f, 138f);
        NightTicketButtonFX.Attach(pvpBtn, NightButtonEffectKind.CornerReticle, SpikeMetaVisualFactory.Cyan);

        var pvpIcon = SpikeMetaVisualFactory.CreateIcon("SwordsIcon", pvpBg.transform, MetaIconKind.Swords, SpikeMetaVisualFactory.Cyan, new Vector2(36f, 36f));
        pvpIcon.rectTransform.anchorMin = new Vector2(0f, 1f);
        pvpIcon.rectTransform.anchorMax = new Vector2(0f, 1f);
        pvpIcon.rectTransform.pivot = new Vector2(0f, 1f);
        pvpIcon.rectTransform.anchoredPosition = new Vector2(18f, -16f);

        var pvpTitle = SpikeMetaVisualFactory.CreateText("PvPTitle", pvpBg.transform, "PvP", 40, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleLeft, exactSize: true);
        pvpTitle.rectTransform.anchorMin = new Vector2(0f, 0.36f);
        pvpTitle.rectTransform.anchorMax = new Vector2(1f, 0.84f);
        pvpTitle.rectTransform.offsetMin = new Vector2(64f, 0f);
        pvpTitle.rectTransform.offsetMax = new Vector2(-14f, 0f);

        var pvpSub = SpikeMetaVisualFactory.CreateText("PvPStake", pvpBg.transform, "3–10 ◆", 26, FontStyle.Bold, SpikeMetaVisualFactory.Cyan, TextAnchor.MiddleCenter, exactSize: true);
        pvpSub.rectTransform.anchorMin = new Vector2(0f, 0.06f);
        pvpSub.rectTransform.anchorMax = new Vector2(1f, 0.38f);
        pvpSub.rectTransform.offsetMin = new Vector2(12f, 0f);
        pvpSub.rectTransform.offsetMax = new Vector2(-12f, 0f);

        // 4B) Compact Stage Chip above Play CTA (346x56)
        var stageChipBtn = SpikeMetaVisualFactory.CreateStyledButton(
            "Btn_StageChip", cornerCluster, string.Empty,
            new Color(0.065f, 0.075f, 0.098f, 0.92f),
            SpikeMetaVisualFactory.HairlineGoldSubtle,
            SpikeMetaVisualFactory.TextPrimary, 24,
            out var stgChipBg, out _, out _, pill: true);
        stgChipBg.rectTransform.anchorMin = new Vector2(1f, 1f);
        stgChipBg.rectTransform.anchorMax = new Vector2(1f, 1f);
        stgChipBg.rectTransform.pivot = new Vector2(1f, 1f);
        stgChipBg.rectTransform.anchoredPosition = Vector2.zero;
        stgChipBg.rectTransform.sizeDelta = new Vector2(346f, 56f);

        var stgChipTxt = SpikeMetaVisualFactory.CreateText("StageLabel", stgChipBg.transform, "STAGE 01", 26, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleLeft, exactSize: true);
        stgChipTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
        stgChipTxt.rectTransform.anchorMax = new Vector2(0.58f, 1f);
        stgChipTxt.rectTransform.offsetMin = new Vector2(22f, 0f);
        stgChipTxt.rectTransform.offsetMax = Vector2.zero;

        SerializedStarRow stgStars = BuildStarRow(stgChipBg.transform, "StageStars", 26f, 6f);
        var stgStarsRt = stgStars.stars[0].transform.parent.GetComponent<RectTransform>();
        stgStarsRt.anchorMin = new Vector2(1f, 0.5f);
        stgStarsRt.anchorMax = new Vector2(1f, 0.5f);
        stgStarsRt.pivot = new Vector2(1f, 0.5f);
        stgStarsRt.anchoredPosition = new Vector2(-20f, 0f);

        // 4C) Gold Primary Play CTA (346x138 = 230x92dp)
        var pveBtn = SpikeMetaVisualFactory.CreateStyledButton(
            "Btn_PlayPvETicket", cornerCluster, string.Empty,
            SpikeMetaVisualFactory.Gold,
            SpikeMetaVisualFactory.GoldBright,
            SpikeMetaVisualFactory.TicketInk, 48,
            out var pveBg, out _, out _);
        pveBg.rectTransform.anchorMin = new Vector2(1f, 0f);
        pveBg.rectTransform.anchorMax = new Vector2(1f, 0f);
        pveBg.rectTransform.pivot = new Vector2(1f, 0f);
        pveBg.rectTransform.anchoredPosition = Vector2.zero;
        pveBg.rectTransform.sizeDelta = new Vector2(346f, 138f);
        NightTicketButtonFX.Attach(pveBtn, NightButtonEffectKind.FoilWave, SpikeMetaVisualFactory.Gold);

        var playBottomLip = SpikeMetaVisualFactory.CreateImage("BottomLip", pveBg.transform, SpikeMetaVisualFactory.GetWhiteSprite(), SpikeMetaVisualFactory.GoldDeepLip);
        playBottomLip.rectTransform.anchorMin = new Vector2(0f, 0f);
        playBottomLip.rectTransform.anchorMax = new Vector2(1f, 0f);
        playBottomLip.rectTransform.offsetMin = new Vector2(2f, 0f);
        playBottomLip.rectTransform.offsetMax = new Vector2(-2f, 6f);

        var playIcon = SpikeMetaVisualFactory.CreateIcon("PlayIcon", pveBg.transform, MetaIconKind.Play, SpikeMetaVisualFactory.TicketInk, new Vector2(44f, 44f));
        playIcon.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        playIcon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        playIcon.rectTransform.pivot = new Vector2(0f, 0.5f);
        playIcon.rectTransform.anchoredPosition = new Vector2(54f, 2f);

        var playLbl = SpikeMetaVisualFactory.CreateText("PlayLabel", pveBg.transform, "PLAY", 54, FontStyle.Bold, SpikeMetaVisualFactory.TicketInk, TextAnchor.MiddleLeft, exactSize: true);
        playLbl.rectTransform.anchorMin = new Vector2(0f, 0f);
        playLbl.rectTransform.anchorMax = new Vector2(1f, 1f);
        playLbl.rectTransform.offsetMin = new Vector2(114f, 4f);
        playLbl.rectTransform.offsetMax = new Vector2(-20f, 0f);

        // Wire presenter refs (Shop/Roster/Vault point to TopHUD dock buttons which already carry persistent UnityEvents!)
        Button shopDockBtn = sc.topHud != null && sc.topHud.ScoutingDockButton != null ? sc.topHud.ScoutingDockButton : posterBtn;
        Button playersDockBtn = sc.topHud != null && sc.topHud.PlayersDockButton != null ? sc.topHud.PlayersDockButton : manageBtn;
        Button bagDockBtn = sc.topHud != null && sc.topHud.BagDockButton != null ? sc.topHud.BagDockButton : posterBtn;

        presenter.AssignEditorReferences(
            sc.router, sc.arenaBackdrop, rig,
            posterBtn, posterPose, posterRar, posterName, posterSub,
            eqRar, eqName, btBadge.gameObject, btTxt, eqSub, null, manageBtn,
            stageChipBtn, stgChipTxt, stgStars, pveBtn,
            pvpBtn, pvpSub,
            shopDockBtn, null, playersDockBtn, null, bagDockBtn, null);

        BindClick(posterBtn, presenter.OnClickShopScouting, MetaUiSfxKind.Tap);
        BindClick(manageBtn, presenter.OnClickManageEquipped, MetaUiSfxKind.Tap);
        BindClick(stageChipBtn, presenter.OnClickPlayPvE, MetaUiSfxKind.Tap);
        BindClick(pveBtn, presenter.OnClickPlayPvE, MetaUiSfxKind.Primary);
        BindClick(pvpBtn, presenter.OnClickPlayPvP, MetaUiSfxKind.Primary);

        presenter.Refresh();
        EditorSceneManager.SaveScene(sc.scene, MainMenuScenePath);
    }

    // =========================================================================
    // 2. BUILD PvE CAMPAIGN SCENE — v0.2.0 PHOTO STAGE CARDS + RIVAL SHOWCASE
    //    (Assets/Scenes/PvECampaign.unity)
    // =========================================================================
    private static void BuildPvECampaignScene(GameObject topHudPrefab, GameObject sharedModalsPrefab)
    {
        MetaSceneScaffold sc = CreateMetaSceneScaffold("CAMPAIGN", isHomeScene: false, vividOpenCourt: false, topHudPrefab, sharedModalsPrefab);
        var presenter = sc.bodyLayer.gameObject.AddComponent<PvECampaignScenePresenter>();

        // Left 4x2 Photo Stage Cards (0..61% width)
        var gridContainer = SpikeMetaVisualFactory.CreateRect("StageGridPanel", sc.bodyLayer, new Vector2(0f, 0f), new Vector2(0.61f, 1f), new Vector2(0f, 8f), new Vector2(-10f, -6f));

        var progHeader = SpikeMetaVisualFactory.CreateText("CampaignProgressHeader", gridContainer, "STAGE 1/8  ·  0/24 ★", 28, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.MiddleLeft, exactSize: true);
        progHeader.rectTransform.anchorMin = new Vector2(0f, 1f);
        progHeader.rectTransform.anchorMax = new Vector2(1f, 1f);
        progHeader.rectTransform.offsetMin = new Vector2(6f, -48f);
        progHeader.rectTransform.offsetMax = new Vector2(-6f, -2f);

        var gridArea = SpikeMetaVisualFactory.CreateStretchRect("Grid4x2", gridContainer, 0f, 0f, 0f, 54f);
        var tiles = new CampaignStageTileRefs[8];

        for (int i = 0; i < 8; i++)
        {
            int col = i % 4;
            int row = i / 4;
            float xMin = col * 0.25f;
            float xMax = (col + 1) * 0.25f;
            float yMax = row == 0 ? 1f : 0.488f;
            float yMin = row == 0 ? 0.512f : 0f;

            var cell = SpikeMetaVisualFactory.CreateRect($"StageCell_{i + 1:00}", gridArea, new Vector2(xMin, yMin), new Vector2(xMax, yMax), new Vector2(6f, 6f), new Vector2(-6f, -6f));
            var btn = SpikeMetaVisualFactory.CreateStyledButton(
                $"Btn_Stage_{i + 1:00}", cell, string.Empty,
                SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.HairlineStrong, SpikeMetaVisualFactory.TextPrimary, 24,
                out var bg, out var border, out _);
            SpikeMetaVisualFactory.StretchFull(bg.rectTransform);
            bg.gameObject.AddComponent<RectMask2D>();
            var fx = NightTicketButtonFX.Attach(btn, NightButtonEffectKind.CornerReticle, SpikeMetaVisualFactory.Gold);

            var arenaPhoto = SpikeMetaVisualFactory.CreateImage("ArenaPhoto", bg.transform, SpikeMetaVisualFactory.GetArenaSprite(i % 2 == 0 ? "Gym" : "Stadium"), new Color(0.85f, 0.88f, 0.94f, 0.65f));
            SpikeMetaVisualFactory.StretchFull(arenaPhoto.rectTransform, 2f);

            var bossPreview = SpikeMetaVisualFactory.CreateImage("BossPreview", bg.transform, SpikeMetaVisualFactory.GetCharacterPoseSprite("opponent"), Color.white);
            bossPreview.preserveAspect = true;
            bossPreview.rectTransform.anchorMin = new Vector2(0.18f, 0.18f);
            bossPreview.rectTransform.anchorMax = new Vector2(0.86f, 0.90f);
            bossPreview.rectTransform.offsetMin = Vector2.zero;
            bossPreview.rectTransform.offsetMax = Vector2.zero;

            var bottomShade = SpikeMetaVisualFactory.CreateImage("BottomShade", bg.transform, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.03f, 0.04f, 0.06f, 0.88f));
            bottomShade.rectTransform.anchorMin = new Vector2(0f, 0f);
            bottomShade.rectTransform.anchorMax = new Vector2(1f, 0.36f);
            bottomShade.rectTransform.offsetMin = Vector2.zero;
            bottomShade.rectTransform.offsetMax = Vector2.zero;

            var numChip = SpikeMetaVisualFactory.CreateFramedPanel("NumChip", bg.transform, new Color(0.05f, 0.06f, 0.08f, 0.90f), SpikeMetaVisualFactory.HairlineStrong, out _, false, false);
            numChip.rectTransform.anchorMin = new Vector2(0f, 1f);
            numChip.rectTransform.anchorMax = new Vector2(0f, 1f);
            numChip.rectTransform.pivot = new Vector2(0f, 1f);
            numChip.rectTransform.anchoredPosition = new Vector2(10f, -10f);
            numChip.rectTransform.sizeDelta = new Vector2(58f, 44f);
            var stgNum = SpikeMetaVisualFactory.CreateText("StageNum", numChip.transform, $"{i + 1:00}", 26, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleCenter, exactSize: true);
            SpikeMetaVisualFactory.StretchFull(stgNum.rectTransform);

            var lockIcon = SpikeMetaVisualFactory.CreateIcon("LockIcon", bg.transform, MetaIconKind.Lock, SpikeMetaVisualFactory.TextMuted, new Vector2(32f, 32f));
            lockIcon.rectTransform.anchorMin = new Vector2(1f, 1f);
            lockIcon.rectTransform.anchorMax = new Vector2(1f, 1f);
            lockIcon.rectTransform.pivot = new Vector2(1f, 1f);
            lockIcon.rectTransform.anchoredPosition = new Vector2(-12f, -12f);

            var gemBonus = SpikeMetaVisualFactory.CreateFramedPanel("First3StarTag", bg.transform, new Color(0.06f, 0.18f, 0.26f, 0.94f), SpikeMetaVisualFactory.Cyan, out _, pill: true, raycastTarget: false);
            gemBonus.rectTransform.anchorMin = new Vector2(1f, 1f);
            gemBonus.rectTransform.anchorMax = new Vector2(1f, 1f);
            gemBonus.rectTransform.pivot = new Vector2(1f, 1f);
            gemBonus.rectTransform.anchoredPosition = new Vector2(-10f, -10f);
            gemBonus.rectTransform.sizeDelta = new Vector2(82f, 38f);
            var gemTxt = SpikeMetaVisualFactory.CreateText("Txt", gemBonus.transform, "+1 ◆", 22, FontStyle.Bold, SpikeMetaVisualFactory.Cyan, TextAnchor.MiddleCenter, exactSize: true);
            SpikeMetaVisualFactory.StretchFull(gemTxt.rectTransform);

            var stars = BuildStarRow(bottomShade.transform, "Stars", 26f, 6f);
            var starsRt = stars.stars[0].transform.parent.GetComponent<RectTransform>();
            starsRt.anchorMin = new Vector2(0f, 1f);
            starsRt.anchorMax = new Vector2(0f, 1f);
            starsRt.pivot = new Vector2(0f, 1f);
            starsRt.anchoredPosition = new Vector2(12f, -8f);

            var statusTag = SpikeMetaVisualFactory.CreateText("ClassTag", bottomShade.transform, "MB", 22, FontStyle.Bold, SpikeMetaVisualFactory.Cyan, TextAnchor.UpperRight, exactSize: true);
            statusTag.rectTransform.anchorMin = new Vector2(0.55f, 0.50f);
            statusTag.rectTransform.anchorMax = new Vector2(1f, 1f);
            statusTag.rectTransform.offsetMin = Vector2.zero;
            statusTag.rectTransform.offsetMax = new Vector2(-12f, -8f);

            var title = SpikeMetaVisualFactory.CreateText("StageTitle", bottomShade.transform, "???", 24, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.LowerLeft, exactSize: true);
            title.rectTransform.anchorMin = new Vector2(0f, 0f);
            title.rectTransform.anchorMax = new Vector2(1f, 0.52f);
            title.rectTransform.offsetMin = new Vector2(12f, 8f);
            title.rectTransform.offsetMax = new Vector2(-12f, 0f);

            border.transform.SetAsLastSibling();

            BindClickInt(btn, presenter.OnSelectStageIndex, i);
            SpikeMetaAudioController.BindButtonSfx(btn, MetaUiSfxKind.Tap);

            tiles[i] = new CampaignStageTileRefs
            {
                button = btn,
                background = bg,
                border = border,
                arenaPhotoImage = arenaPhoto,
                bossPreviewImage = bossPreview,
                buttonFx = fx,
                stageNumberText = stgNum,
                titleText = title,
                statusTagText = statusTag,
                starRow = stars,
                lockIconObj = lockIcon.gameObject,
                diamondBonusTagObj = gemBonus.gameObject
            };
        }

        // Right Rival Boss Showcase Panel (62%..100% width)
        var dossier = SpikeMetaVisualFactory.CreateFramedPanel("RightStageDossier", sc.bodyLayer, SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.HairlineStrong, out _);
        dossier.rectTransform.anchorMin = new Vector2(0.62f, 0f);
        dossier.rectTransform.anchorMax = new Vector2(1f, 1f);
        dossier.rectTransform.offsetMin = new Vector2(6f, 8f);
        dossier.rectTransform.offsetMax = new Vector2(0f, -6f);

        var stgCode = SpikeMetaVisualFactory.CreateText("StageCode", dossier.transform, "STAGE 01", 34, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleLeft, exactSize: true);
        stgCode.rectTransform.anchorMin = new Vector2(0f, 1f);
        stgCode.rectTransform.anchorMax = new Vector2(0.55f, 1f);
        stgCode.rectTransform.offsetMin = new Vector2(24f, -62f);
        stgCode.rectTransform.offsetMax = new Vector2(0f, -14f);

        // Circular (i) Opponent Details Button at Top-Right
        var detailBtn = SpikeMetaVisualFactory.CreateStyledButton(
            "Btn_OpponentDetails", dossier.transform, string.Empty,
            SpikeMetaVisualFactory.PanelCharcoal, SpikeMetaVisualFactory.Gold, SpikeMetaVisualFactory.Gold, 24,
            out var detBg, out _, out _, pill: true);
        detBg.rectTransform.anchorMin = new Vector2(1f, 1f);
        detBg.rectTransform.anchorMax = new Vector2(1f, 1f);
        detBg.rectTransform.pivot = new Vector2(1f, 1f);
        detBg.rectTransform.anchoredPosition = new Vector2(-20f, -14f);
        detBg.rectTransform.sizeDelta = new Vector2(64f, 64f);
        var infoIc = SpikeMetaVisualFactory.CreateIcon("InfoIcon", detBg.transform, MetaIconKind.Info, SpikeMetaVisualFactory.Gold, new Vector2(34f, 34f));
        infoIc.rectTransform.anchoredPosition = Vector2.zero;

        var diffVal = SpikeMetaVisualFactory.CreateText("DiffVal", dossier.transform, "EASY", 26, FontStyle.Bold, SpikeMetaVisualFactory.Emerald, TextAnchor.MiddleRight, exactSize: true);
        diffVal.rectTransform.anchorMin = new Vector2(0.45f, 1f);
        diffVal.rectTransform.anchorMax = new Vector2(1f, 1f);
        diffVal.rectTransform.offsetMin = Vector2.zero;
        diffVal.rectTransform.offsetMax = new Vector2(-98f, -18f);
        diffVal.rectTransform.offsetMin = new Vector2(0f, -58f);

        var stgTitle = SpikeMetaVisualFactory.CreateText("StageTitle", dossier.transform, "DISTRICT GYM", 26, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.MiddleLeft, exactSize: true);
        stgTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
        stgTitle.rectTransform.anchorMax = new Vector2(0.82f, 1f);
        stgTitle.rectTransform.offsetMin = new Vector2(24f, -98f);
        stgTitle.rectTransform.offsetMax = new Vector2(0f, -62f);

        var diffTrack = SpikeMetaVisualFactory.CreateImage("DiffTrack", dossier.transform, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(1f, 1f, 1f, 0.12f));
        diffTrack.rectTransform.anchorMin = new Vector2(0f, 1f);
        diffTrack.rectTransform.anchorMax = new Vector2(1f, 1f);
        diffTrack.rectTransform.offsetMin = new Vector2(24f, -114f);
        diffTrack.rectTransform.offsetMax = new Vector2(-24f, -104f);
        var diffFill = SpikeMetaVisualFactory.CreateImage("DiffFill", diffTrack.transform, SpikeMetaVisualFactory.GetWhiteSprite(), SpikeMetaVisualFactory.Emerald);
        diffFill.rectTransform.anchorMin = Vector2.zero;
        diffFill.rectTransform.anchorMax = new Vector2(0.3f, 1f);
        diffFill.rectTransform.offsetMin = Vector2.zero;
        diffFill.rectTransform.offsetMax = Vector2.zero;

        // Visual Boss Card Section (with Symbolic Upgrade Ring — NO numbers inside)
        var oppSection = SpikeMetaVisualFactory.CreateFramedPanel("OpponentShowcaseSection", dossier.transform, SpikeMetaVisualFactory.PanelCharcoal, SpikeMetaVisualFactory.HairlineStrong, out var oppSqBorder, false, false);
        oppSection.rectTransform.anchorMin = new Vector2(0f, 0f);
        oppSection.rectTransform.anchorMax = new Vector2(1f, 1f);
        oppSection.rectTransform.offsetMin = new Vector2(22f, 198f);
        oppSection.rectTransform.offsetMax = new Vector2(-22f, -128f);

        var halo = SpikeMetaVisualFactory.CreateImage("Halo", oppSection.transform, SpikeMetaVisualFactory.GetRadialHaloSprite(), SpikeMetaVisualFactory.CoolChalkHalo);
        halo.rectTransform.anchorMin = new Vector2(0.30f, 0.50f);
        halo.rectTransform.anchorMax = new Vector2(0.30f, 0.50f);
        halo.rectTransform.sizeDelta = new Vector2(280f, 280f);

        var oppAvt = SpikeMetaVisualFactory.CreateImage("OppAvatar", oppSection.transform, SpikeMetaVisualFactory.GetCharacterPoseSprite("opponent"), Color.white);
        oppAvt.preserveAspect = true;
        oppAvt.rectTransform.anchorMin = new Vector2(0.04f, 0.08f);
        oppAvt.rectTransform.anchorMax = new Vector2(0.52f, 0.92f);
        oppAvt.rectTransform.offsetMin = Vector2.zero;
        oppAvt.rectTransform.offsetMax = Vector2.zero;

        var oppRar = BuildRarityBadge(oppSection.transform, "OppRarity", new Vector2(60f, 48f), 26);
        oppRar.background.rectTransform.anchorMin = new Vector2(0f, 1f);
        oppRar.background.rectTransform.anchorMax = new Vector2(0f, 1f);
        oppRar.background.rectTransform.pivot = new Vector2(0f, 1f);
        oppRar.background.rectTransform.anchoredPosition = new Vector2(16f, -16f);

        var symRing = BuildPoolRing(oppSection.transform, "SymbolicUpgradeRing", 72f, symbolicOnly: true);
        symRing.root.anchorMin = new Vector2(1f, 1f);
        symRing.root.anchorMax = new Vector2(1f, 1f);
        symRing.root.pivot = new Vector2(1f, 1f);
        symRing.root.anchoredPosition = new Vector2(-18f, -16f);

        var oppName = SpikeMetaVisualFactory.CreateText("OppName", oppSection.transform, "ROOKIE BLOCKER", 30, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.LowerLeft, wrap: true, exactSize: true);
        oppName.rectTransform.anchorMin = new Vector2(0.52f, 0.54f);
        oppName.rectTransform.anchorMax = new Vector2(1f, 0.86f);
        oppName.rectTransform.offsetMin = new Vector2(8f, 0f);
        oppName.rectTransform.offsetMax = new Vector2(-98f, 0f);

        var oppPos = SpikeMetaVisualFactory.CreateText("OppPos", oppSection.transform, "MB  ·  #19", 26, FontStyle.Bold, SpikeMetaVisualFactory.Cyan, TextAnchor.MiddleLeft, exactSize: true);
        oppPos.rectTransform.anchorMin = new Vector2(0.52f, 0.36f);
        oppPos.rectTransform.anchorMax = new Vector2(1f, 0.54f);
        oppPos.rectTransform.offsetMin = new Vector2(8f, 0f);
        oppPos.rectTransform.offsetMax = new Vector2(-18f, 0f);

        var oppH = SpikeMetaVisualFactory.CreateText("OppHeight", oppSection.transform, "188 CM", 24, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.MiddleLeft, exactSize: true);
        oppH.rectTransform.anchorMin = new Vector2(0.52f, 0.20f);
        oppH.rectTransform.anchorMax = new Vector2(1f, 0.36f);
        oppH.rectTransform.offsetMin = new Vector2(8f, 0f);
        oppH.rectTransform.offsetMax = new Vector2(-18f, 0f);

        var btPips = new Image[5];
        for (int p = 0; p < 5; p++)
        {
            var pip = SpikeMetaVisualFactory.CreateImage($"BtPip_{p}", oppSection.transform, SpikeMetaVisualFactory.GetCircleFillSprite(), SpikeMetaVisualFactory.Gold);
            pip.rectTransform.anchorMin = new Vector2(0.52f, 0f);
            pip.rectTransform.anchorMax = new Vector2(0.52f, 0f);
            pip.rectTransform.pivot = new Vector2(0f, 0f);
            pip.rectTransform.anchoredPosition = new Vector2(8f + p * 28f, 18f);
            pip.rectTransform.sizeDelta = new Vector2(18f, 18f);
            btPips[p] = pip;
        }

        // 3 Horizontal Star Reward Boxes
        var rwdRow = SpikeMetaVisualFactory.CreateRect("RewardsStrip", dossier.transform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(22f, 112f), new Vector2(-22f, 184f));
        Text rwd1 = BuildCompactRewardChip(rwdRow, "Reward1", 0f, 0.32f, "1★ +250G");
        Text rwd2 = BuildCompactRewardChip(rwdRow, "Reward2", 0.34f, 0.66f, "2★ +120 EXP");
        Text rwd3 = BuildCompactRewardChip(rwdRow, "Reward3", 0.68f, 1.00f, "3★ +1 ◆");

        // Compact Gold Play CTA (bottom-right)
        var startBtn = SpikeMetaVisualFactory.CreateStyledButton(
            "Btn_StartStage", dossier.transform, "▶  PLAY",
            SpikeMetaVisualFactory.Gold, SpikeMetaVisualFactory.GoldBright, SpikeMetaVisualFactory.TicketInk, 34,
            out var startBg, out _, out var startLbl);
        startLbl.fontSize = 34;
        startBg.rectTransform.anchorMin = new Vector2(0f, 0f);
        startBg.rectTransform.anchorMax = new Vector2(1f, 0f);
        startBg.rectTransform.offsetMin = new Vector2(22f, 18f);
        startBg.rectTransform.offsetMax = new Vector2(-22f, 98f);
        NightTicketButtonFX.Attach(startBtn, NightButtonEffectKind.FoilWave, SpikeMetaVisualFactory.Gold);

        // Opponent Details Modal (#modal-opp-details — spacious 4 stat bars, zero overlap)
        var modalRoot = SpikeMetaVisualFactory.CreateStretchRect("Modal_Campaign_OppDetails", sc.modalsLayer);
        var mDim = SpikeMetaVisualFactory.CreateImage("Dim", modalRoot, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.02f, 0.03f, 0.05f, 0.88f), true);
        SpikeMetaVisualFactory.StretchFull(mDim.rectTransform);
        var mCard = SpikeMetaVisualFactory.CreateFramedPanel("OppDetailsCard", modalRoot, SpikeMetaVisualFactory.PanelModal96, SpikeMetaVisualFactory.Gold, out _);
        mCard.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        mCard.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        mCard.rectTransform.sizeDelta = new Vector2(860f, 600f);
        var modalAnim = MetaModalEntranceAnimator.Attach(mCard.rectTransform, Vector2.zero);

        var mTitle = SpikeMetaVisualFactory.CreateText("Title", mCard.transform, "RIVAL STATS", 36, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleLeft, exactSize: true);
        mTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
        mTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
        mTitle.rectTransform.offsetMin = new Vector2(36f, -72f);
        mTitle.rectTransform.offsetMax = new Vector2(-104f, -18f);

        var mCloseX = SpikeMetaVisualFactory.CreateStyledButton("CloseX", mCard.transform, "✕", SpikeMetaVisualFactory.PanelCharcoal, SpikeMetaVisualFactory.HairlineStrong, Color.white, 26, out var mCxBg, out _, out _, pill: true);
        mCxBg.rectTransform.anchorMin = new Vector2(1f, 1f);
        mCxBg.rectTransform.anchorMax = new Vector2(1f, 1f);
        mCxBg.rectTransform.pivot = new Vector2(1f, 1f);
        mCxBg.rectTransform.anchoredPosition = new Vector2(-26f, -18f);
        mCxBg.rectTransform.sizeDelta = new Vector2(58f, 58f);

        var mSub = SpikeMetaVisualFactory.CreateText("Sub", mCard.transform, "MB  ·  #19  ·  188 CM", 26, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.MiddleLeft, exactSize: true);
        mSub.rectTransform.anchorMin = new Vector2(0f, 1f);
        mSub.rectTransform.anchorMax = new Vector2(1f, 1f);
        mSub.rectTransform.offsetMin = new Vector2(36f, -114f);
        mSub.rectTransform.offsetMax = new Vector2(-36f, -74f);

        var statsHolder = SpikeMetaVisualFactory.CreateRect("StatsContainer", mCard.transform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(36f, 114f), new Vector2(-36f, -132f));
        var mAtk = BuildStatBarRow(statsHolder, "ATK", 0f, 64f);
        var mDef = BuildStatBarRow(statsHolder, "DEF", -84f, 64f);
        var mSpd = BuildStatBarRow(statsHolder, "SPD", -168f, 64f);
        var mJmp = BuildStatBarRow(statsHolder, "JMP", -252f, 64f);

        var mMystery = SpikeMetaVisualFactory.CreateText("MysteryNotice", mCard.transform, "???", 32, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.MiddleCenter, wrap: true, exactSize: true);
        mMystery.rectTransform.anchorMin = new Vector2(0f, 0.24f);
        mMystery.rectTransform.anchorMax = new Vector2(1f, 0.76f);
        mMystery.rectTransform.offsetMin = new Vector2(48f, 0f);
        mMystery.rectTransform.offsetMax = new Vector2(-48f, 0f);
        mMystery.gameObject.SetActive(false);

        var mCloseBtn = SpikeMetaVisualFactory.CreateStyledButton("Btn_CloseOppModal", mCard.transform, "CLOSE", SpikeMetaVisualFactory.Gold, SpikeMetaVisualFactory.GoldBright, SpikeMetaVisualFactory.TicketInk, 28, out var mcBg, out _, out _);
        mcBg.rectTransform.anchorMin = new Vector2(0.5f, 0f);
        mcBg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        mcBg.rectTransform.pivot = new Vector2(0.5f, 0f);
        mcBg.rectTransform.anchoredPosition = new Vector2(0f, 24f);
        mcBg.rectTransform.sizeDelta = new Vector2(280f, 68f);

        modalRoot.gameObject.SetActive(false);

        presenter.AssignEditorReferences(
            sc.router, sc.arenaBackdrop, progHeader, tiles,
            stgCode, stgTitle, null, diffVal, diffFill,
            oppSqBorder, oppAvt, oppRar, oppPos, oppName, oppH, symRing, btPips, detailBtn,
            rwd1, rwd2, rwd3, startBtn, startBg, startLbl,
            modalRoot, modalAnim, mTitle, mSub, mAtk, mDef, mSpd, mJmp, mMystery, mCloseBtn, mCloseX);

        BindClick(detailBtn, presenter.OnClickOpenOpponentDetails, MetaUiSfxKind.Tap);
        BindClick(startBtn, presenter.OnClickStartStage, MetaUiSfxKind.Primary);
        BindClick(mCloseBtn, presenter.OnClickCloseOpponentDetails, MetaUiSfxKind.Back);
        BindClick(mCloseX, presenter.OnClickCloseOpponentDetails, MetaUiSfxKind.Back);

        presenter.Refresh();
        EditorSceneManager.SaveScene(sc.scene, PvECampaignScenePath);
    }

    private static Text BuildCompactRewardChip(Transform parent, string name, float x0, float x1, string defaultText)
    {
        var box = SpikeMetaVisualFactory.CreateFramedPanel(name, parent, SpikeMetaVisualFactory.PanelCharcoal, SpikeMetaVisualFactory.HairlineSoft, out _, false, false);
        box.rectTransform.anchorMin = new Vector2(x0, 0f);
        box.rectTransform.anchorMax = new Vector2(x1, 1f);
        box.rectTransform.offsetMin = Vector2.zero;
        box.rectTransform.offsetMax = Vector2.zero;
        var txt = SpikeMetaVisualFactory.CreateText("Val", box.transform, defaultText, 23, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleCenter, exactSize: true);
        SpikeMetaVisualFactory.StretchFull(txt.rectTransform, 6f);
        return txt;
    }

    // =========================================================================
    // 3. BUILD PvP ARENA SCENE — v0.2.0 OPEN 1V1 + DICE ROLL (Assets/Scenes/PvPArena.unity)
    // =========================================================================
    private static void BuildPvPArenaScene(GameObject topHudPrefab, GameObject sharedModalsPrefab)
    {
        MetaSceneScaffold sc = CreateMetaSceneScaffold("ARENA", isHomeScene: false, vividOpenCourt: true, topHudPrefab, sharedModalsPrefab);
        var presenter = sc.bodyLayer.gameObject.AddComponent<PvPArenaScenePresenter>();

        // Territory washes + Open Court Dual Full-Body Rigs
        var leftWash = SpikeMetaVisualFactory.CreateImage("LeftAmberWash", sc.fullBleed, SpikeMetaVisualFactory.GetTerritoryWashSprite(true), SpikeMetaVisualFactory.TerritoryAmberLeft);
        SpikeMetaVisualFactory.StretchFull(leftWash.rectTransform);
        var rightWash = SpikeMetaVisualFactory.CreateImage("RightCobaltWash", sc.fullBleed, SpikeMetaVisualFactory.GetTerritoryWashSprite(false), SpikeMetaVisualFactory.TerritoryCobaltRight);
        SpikeMetaVisualFactory.StretchFull(rightWash.rectTransform);

        SerializedCharacterStageRig lRig = BuildStageRig(sc.fullBleed, "LeftPlayerRig", new Vector2(0.19f, 0.16f), Vector2.zero, new Vector2(560f, 760f), true, 184);
        SerializedCharacterStageRig rRig = BuildStageRig(sc.fullBleed, "RightRivalRig", new Vector2(0.81f, 0.16f), Vector2.zero, new Vector2(560f, 760f), false, 184);

        // Left P1 Identity Plaque
        var p1Card = SpikeMetaVisualFactory.CreateFramedPanel("P1IdentityCard", sc.bodyLayer, SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.HairlineGoldSubtle, out _, false, false);
        p1Card.rectTransform.anchorMin = new Vector2(0f, 1f);
        p1Card.rectTransform.anchorMax = new Vector2(0f, 1f);
        p1Card.rectTransform.pivot = new Vector2(0f, 1f);
        p1Card.rectTransform.anchoredPosition = new Vector2(0f, -10f);
        p1Card.rectTransform.sizeDelta = new Vector2(460f, 114f);

        var p1Rar = BuildRarityBadge(p1Card.transform, "P1Rarity", new Vector2(62f, 50f), 28);
        p1Rar.background.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        p1Rar.background.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        p1Rar.background.rectTransform.pivot = new Vector2(0f, 0.5f);
        p1Rar.background.rectTransform.anchoredPosition = new Vector2(18f, 0f);

        var p1Name = SpikeMetaVisualFactory.CreateText("P1Name", p1Card.transform, "K. TANAKA #07", 30, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.LowerLeft, exactSize: true);
        p1Name.rectTransform.anchorMin = new Vector2(0f, 0.50f);
        p1Name.rectTransform.anchorMax = new Vector2(1f, 0.94f);
        p1Name.rectTransform.offsetMin = new Vector2(94f, 0f);
        p1Name.rectTransform.offsetMax = new Vector2(-18f, 0f);

        var p1Meta = SpikeMetaVisualFactory.CreateText("P1Meta", p1Card.transform, "WS  ·  LV.01  ·  OVR 128", 24, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.UpperLeft, exactSize: true);
        p1Meta.rectTransform.anchorMin = new Vector2(0f, 0.08f);
        p1Meta.rectTransform.anchorMax = new Vector2(1f, 0.50f);
        p1Meta.rectTransform.offsetMin = new Vector2(94f, 0f);
        p1Meta.rectTransform.offsetMax = new Vector2(-18f, 0f);

        // Right P2 Rival Plaque + Circular Dice Roll Button (0px Layout Shift!)
        var p2Card = SpikeMetaVisualFactory.CreateFramedPanel("P2RivalCard", sc.bodyLayer, SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.Cyan, out _, false, false);
        p2Card.rectTransform.anchorMin = new Vector2(1f, 1f);
        p2Card.rectTransform.anchorMax = new Vector2(1f, 1f);
        p2Card.rectTransform.pivot = new Vector2(1f, 1f);
        p2Card.rectTransform.anchoredPosition = new Vector2(0f, -10f);
        p2Card.rectTransform.sizeDelta = new Vector2(520f, 114f);

        var diceBtn = SpikeMetaVisualFactory.CreateStyledButton(
            "Btn_RollRivalDice", p2Card.transform, string.Empty,
            new Color(0.10f, 0.20f, 0.28f, 0.96f), SpikeMetaVisualFactory.Cyan, Color.white, 24,
            out var diceBg, out _, out _, pill: true);
        diceBg.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        diceBg.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        diceBg.rectTransform.pivot = new Vector2(0f, 0.5f);
        diceBg.rectTransform.anchoredPosition = new Vector2(16f, 0f);
        diceBg.rectTransform.sizeDelta = new Vector2(80f, 80f);
        NightTicketButtonFX.Attach(diceBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Cyan);

        var diceIc = SpikeMetaVisualFactory.CreateIcon("DiceIcon", diceBg.transform, MetaIconKind.Dice, SpikeMetaVisualFactory.Cyan, new Vector2(44f, 44f));
        diceIc.rectTransform.anchoredPosition = Vector2.zero;

        var p2Rar = BuildRarityBadge(p2Card.transform, "P2Rarity", new Vector2(62f, 50f), 28);
        p2Rar.background.rectTransform.anchorMin = new Vector2(1f, 0.5f);
        p2Rar.background.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        p2Rar.background.rectTransform.pivot = new Vector2(1f, 0.5f);
        p2Rar.background.rectTransform.anchoredPosition = new Vector2(-18f, 0f);

        var p2Name = SpikeMetaVisualFactory.CreateText("P2Name", p2Card.transform, "RIVAL #01", 30, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.LowerRight, exactSize: true);
        p2Name.rectTransform.anchorMin = new Vector2(0f, 0.50f);
        p2Name.rectTransform.anchorMax = new Vector2(1f, 0.94f);
        p2Name.rectTransform.offsetMin = new Vector2(108f, 0f);
        p2Name.rectTransform.offsetMax = new Vector2(-94f, 0f);

        var p2Meta = SpikeMetaVisualFactory.CreateText("P2Meta", p2Card.transform, "MB  ·  OVR 136", 24, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.UpperRight, exactSize: true);
        p2Meta.rectTransform.anchorMin = new Vector2(0f, 0.08f);
        p2Meta.rectTransform.anchorMax = new Vector2(1f, 0.50f);
        p2Meta.rectTransform.offsetMin = new Vector2(108f, 0f);
        p2Meta.rectTransform.offsetMax = new Vector2(-94f, 0f);

        // Center Compact VS 4-Stat Tug Overlay
        var centerCard = SpikeMetaVisualFactory.CreateFramedPanel("CenterVsTugCard", sc.bodyLayer, new Color(0.055f, 0.065f, 0.085f, 0.90f), SpikeMetaVisualFactory.HairlineStrong, out _, false, false);
        centerCard.rectTransform.anchorMin = new Vector2(0.5f, 0.53f);
        centerCard.rectTransform.anchorMax = new Vector2(0.5f, 0.53f);
        centerCard.rectTransform.sizeDelta = new Vector2(540f, 344f);

        var vsBadge = SpikeMetaVisualFactory.CreateText("VsEmblem", centerCard.transform, "VS", 38, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleCenter, exactSize: true);
        vsBadge.rectTransform.anchorMin = new Vector2(0f, 1f);
        vsBadge.rectTransform.anchorMax = new Vector2(1f, 1f);
        vsBadge.rectTransform.offsetMin = new Vector2(0f, -58f);
        vsBadge.rectTransform.offsetMax = new Vector2(0f, -10f);

        HeadToHeadBarRefs atkBar = BuildH2HBar(centerCard.transform, "ATK", -66f);
        HeadToHeadBarRefs defBar = BuildH2HBar(centerCard.transform, "DEF", -134f);
        HeadToHeadBarRefs spdBar = BuildH2HBar(centerCard.transform, "SPD", -202f);
        HeadToHeadBarRefs jmpBar = BuildH2HBar(centerCard.transform, "JMP", -270f);

        // Bottom Compact Stake & Play Strip (3 / 5 / 8 / 10 ◆ + POT + Compact Gold Play)
        var desk = SpikeMetaVisualFactory.CreateFramedPanel("StakeStrip", sc.bodyLayer, SpikeMetaVisualFactory.PanelModal96, SpikeMetaVisualFactory.HairlineGoldSubtle, out _, false, false);
        desk.rectTransform.anchorMin = new Vector2(0.5f, 0f);
        desk.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        desk.rectTransform.pivot = new Vector2(0.5f, 0f);
        desk.rectTransform.anchoredPosition = new Vector2(0f, 12f);
        desk.rectTransform.sizeDelta = new Vector2(1140f, 126f);

        int[] presets = { 3, 5, 8, 10 };
        var chips = new WagerChipRefs[4];
        for (int i = 0; i < 4; i++)
        {
            int amt = presets[i];
            var cBtn = SpikeMetaVisualFactory.CreateStyledButton(
                $"Btn_Wager_{amt}", desk.transform, $"{amt} ◆",
                SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.HairlineStrong, SpikeMetaVisualFactory.TextPrimary, 30,
                out var cBg, out var cBorder, out var cLbl);
            cLbl.fontSize = 30;
            cBg.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            cBg.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            cBg.rectTransform.pivot = new Vector2(0f, 0.5f);
            cBg.rectTransform.anchoredPosition = new Vector2(22f + i * 138f, 0f);
            cBg.rectTransform.sizeDelta = new Vector2(126f, 88f);
            NightTicketButtonFX.Attach(cBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);
            BindClickInt(cBtn, presenter.OnSelectStakeAmount, amt);
            SpikeMetaAudioController.BindButtonSfx(cBtn, MetaUiSfxKind.Tap);
            chips[i] = new WagerChipRefs { stakeAmount = amt, button = cBtn, background = cBg, border = cBorder, label = cLbl };
        }

        var potTxt = SpikeMetaVisualFactory.CreateText("PotText", desk.transform, "POT 6 ◆", 30, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.LowerCenter, exactSize: true);
        potTxt.rectTransform.anchorMin = new Vector2(0f, 0.48f);
        potTxt.rectTransform.anchorMax = new Vector2(0f, 0.92f);
        potTxt.rectTransform.offsetMin = new Vector2(586f, 0f);
        potTxt.rectTransform.offsetMax = new Vector2(804f, 0f);

        var balTxt = SpikeMetaVisualFactory.CreateText("SubHint", desk.transform, "2X REWARD", 22, FontStyle.Bold, SpikeMetaVisualFactory.Cyan, TextAnchor.UpperCenter, exactSize: true);
        balTxt.rectTransform.anchorMin = new Vector2(0f, 0.12f);
        balTxt.rectTransform.anchorMax = new Vector2(0f, 0.48f);
        balTxt.rectTransform.offsetMin = new Vector2(586f, 0f);
        balTxt.rectTransform.offsetMax = new Vector2(804f, 0f);

        var enterBtn = SpikeMetaVisualFactory.CreateStyledButton(
            "Btn_EnterArena", desk.transform, "▶  PLAY (3 ◆)",
            SpikeMetaVisualFactory.Gold, SpikeMetaVisualFactory.GoldBright, SpikeMetaVisualFactory.TicketInk, 32,
            out var entBg, out _, out var entLbl);
        entLbl.fontSize = 32;
        entBg.rectTransform.anchorMin = new Vector2(1f, 0.5f);
        entBg.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        entBg.rectTransform.pivot = new Vector2(1f, 0.5f);
        entBg.rectTransform.anchoredPosition = new Vector2(-22f, 0f);
        entBg.rectTransform.sizeDelta = new Vector2(300f, 92f);
        NightTicketButtonFX.Attach(enterBtn, NightButtonEffectKind.FoilWave, SpikeMetaVisualFactory.Gold);

        presenter.AssignEditorReferences(
            sc.router, sc.arenaBackdrop, lRig, rRig,
            p1Rar, p1Name, p1Meta,
            p2Rar, p2Name, p2Meta, diceBtn, diceIc.rectTransform, diceBtn, diceBtn, vsBadge,
            atkBar, defBar, spdBar, jmpBar,
            chips, null, null, null, potTxt, balTxt, enterBtn, entBg, entLbl);

        BindClick(diceBtn, presenter.OnClickRollRivalDice);
        BindClick(enterBtn, presenter.OnClickEnterArena, MetaUiSfxKind.Primary);

        presenter.Refresh();
        EditorSceneManager.SaveScene(sc.scene, PvPArenaScenePath);
    }

    private static HeadToHeadBarRefs BuildH2HBar(Transform parent, string statLabel, float topY)
    {
        var row = SpikeMetaVisualFactory.CreateRect($"H2H_{statLabel}", parent, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, topY - 58f), new Vector2(-24f, topY));
        var lVal = SpikeMetaVisualFactory.CreateText("LeftVal", row, "130", 27, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.UpperLeft, exactSize: true);
        lVal.rectTransform.anchorMin = new Vector2(0f, 0.38f);
        lVal.rectTransform.anchorMax = new Vector2(0.35f, 1f);
        lVal.rectTransform.offsetMin = Vector2.zero;
        lVal.rectTransform.offsetMax = Vector2.zero;

        var cLbl = SpikeMetaVisualFactory.CreateText("StatLbl", row, statLabel, 24, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.UpperCenter, exactSize: true);
        cLbl.rectTransform.anchorMin = new Vector2(0.35f, 0.38f);
        cLbl.rectTransform.anchorMax = new Vector2(0.65f, 1f);
        cLbl.rectTransform.offsetMin = Vector2.zero;
        cLbl.rectTransform.offsetMax = Vector2.zero;

        var rVal = SpikeMetaVisualFactory.CreateText("RightVal", row, "135", 27, FontStyle.Bold, SpikeMetaVisualFactory.Cyan, TextAnchor.UpperRight, exactSize: true);
        rVal.rectTransform.anchorMin = new Vector2(0.65f, 0.38f);
        rVal.rectTransform.anchorMax = new Vector2(1f, 1f);
        rVal.rectTransform.offsetMin = Vector2.zero;
        rVal.rectTransform.offsetMax = Vector2.zero;

        var track = SpikeMetaVisualFactory.CreateImage("TugTrack", row, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(1f, 1f, 1f, 0.10f));
        track.rectTransform.anchorMin = new Vector2(0f, 0f);
        track.rectTransform.anchorMax = new Vector2(1f, 0f);
        track.rectTransform.offsetMin = new Vector2(0f, 4f);
        track.rectTransform.offsetMax = new Vector2(0f, 18f);

        var lFill = SpikeMetaVisualFactory.CreateImage("LeftFill", track.transform, SpikeMetaVisualFactory.GetWhiteSprite(), SpikeMetaVisualFactory.Gold);
        lFill.rectTransform.anchorMin = Vector2.zero;
        lFill.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        lFill.rectTransform.offsetMin = Vector2.zero;
        lFill.rectTransform.offsetMax = new Vector2(-1.5f, 0f);

        var rFill = SpikeMetaVisualFactory.CreateImage("RightFill", track.transform, SpikeMetaVisualFactory.GetWhiteSprite(), SpikeMetaVisualFactory.Cyan);
        rFill.rectTransform.anchorMin = new Vector2(0.5f, 0f);
        rFill.rectTransform.anchorMax = Vector2.one;
        rFill.rectTransform.offsetMin = new Vector2(1.5f, 0f);
        rFill.rectTransform.offsetMax = Vector2.zero;

        return new HeadToHeadBarRefs
        {
            leftValText = lVal,
            statLabelText = cLbl,
            rightValText = rVal,
            leftFill = lFill,
            rightFill = rFill
        };
    }
}

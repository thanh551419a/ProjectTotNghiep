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
        cam.allowHDR = false;
        cam.allowMSAA = false;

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
        Image arenaBg = BuildFullBleedBackdrop(fullBleed, vividOpenCourt, isHomeScene);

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

    private static Image BuildFullBleedBackdrop(Transform fullBleed, bool vividOpenCourt, bool useFiniNightSpotlight = false)
    {
        var baseDark = SpikeMetaVisualFactory.CreateImage("ObsidianBase", fullBleed, SpikeMetaVisualFactory.GetWhiteSprite(), new Color32(10, 14, 22, 255));
        SpikeMetaVisualFactory.StretchFull(baseDark.rectTransform);

        if (useFiniNightSpotlight)
        {
            var nightArena = SpikeMetaVisualFactory.CreateImage("ArenaBackdrop", fullBleed, SpikeMetaVisualFactory.GetFiniNightSpotlightArenaSprite(), Color.white);
            SpikeMetaVisualFactory.StretchFull(nightArena.rectTransform);

            var homeVignette = SpikeMetaVisualFactory.CreateImage("EdgeVignette", fullBleed, SpikeMetaVisualFactory.GetEdgeVignetteSprite(), new Color(1f, 1f, 1f, 0.24f));
            SpikeMetaVisualFactory.StretchFull(homeVignette.rectTransform);
            return nightArena;
        }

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
            var img = SpikeMetaVisualFactory.CreateFiniTactileIcon($"Star_{i}", root, MetaIconKind.StarEmpty, new Vector2(starSize, starSize), new Color(0.85f, 0.88f, 0.92f, 0.72f));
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

        float rightReserve = includeSteppers ? 164f : 0f;

        var nameTxt = SpikeMetaVisualFactory.CreateText("Name", root, label, 28, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.UpperLeft, exactSize: true);
        nameTxt.rectTransform.anchorMin = new Vector2(0f, 0.44f);
        nameTxt.rectTransform.anchorMax = new Vector2(0.32f, 1f);
        nameTxt.rectTransform.offsetMin = Vector2.zero;
        nameTxt.rectTransform.offsetMax = Vector2.zero;

        var valTxt = SpikeMetaVisualFactory.CreateText("Value", root, "120 / 200", 26, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.UpperRight, exactSize: true);
        valTxt.rectTransform.anchorMin = new Vector2(0.30f, 0.44f);
        valTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
        valTxt.rectTransform.offsetMin = Vector2.zero;
        valTxt.rectTransform.offsetMax = new Vector2(-rightReserve, 0f);

        var track = SpikeMetaVisualFactory.CreateFramedPanel("Track", root, new Color(0.05f, 0.06f, 0.08f, 0.94f), new Color(1f, 1f, 1f, 0.14f), out _, false, false);
        track.rectTransform.anchorMin = new Vector2(0f, 0f);
        track.rectTransform.anchorMax = new Vector2(1f, 0f);
        track.rectTransform.pivot = new Vector2(0.5f, 0f);
        track.rectTransform.offsetMin = new Vector2(0f, 4f);
        track.rectTransform.offsetMax = new Vector2(-rightReserve, 24f);

        var lockedFill = SpikeMetaVisualFactory.CreateImage("LockedCeilingZone", track.transform, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.02f, 0.03f, 0.04f, 0.72f));
        lockedFill.rectTransform.anchorMin = new Vector2(1f, 0f);
        lockedFill.rectTransform.anchorMax = Vector2.one;
        lockedFill.rectTransform.offsetMin = Vector2.zero;
        lockedFill.rectTransform.offsetMax = Vector2.zero;

        var pendingFill = SpikeMetaVisualFactory.CreateImage("PendingFill", track.transform, SpikeMetaVisualFactory.GetWhiteSprite(), new Color32(229, 169, 60, 255));
        pendingFill.rectTransform.anchorMin = Vector2.zero;
        pendingFill.rectTransform.anchorMax = new Vector2(0f, 1f);
        pendingFill.rectTransform.offsetMin = Vector2.zero;
        pendingFill.rectTransform.offsetMax = Vector2.zero;

        var curFill = SpikeMetaVisualFactory.CreateImage("CurrentFill", track.transform, SpikeMetaVisualFactory.GetWhiteSprite(), new Color32(188, 195, 206, 255));
        curFill.rectTransform.anchorMin = Vector2.zero;
        curFill.rectTransform.anchorMax = new Vector2(0.6f, 1f);
        curFill.rectTransform.offsetMin = Vector2.zero;
        curFill.rectTransform.offsetMax = Vector2.zero;

        var capTick = SpikeMetaVisualFactory.CreateImage("CapMarker", track.transform, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.95f, 0.94f, 0.90f, 0.72f));
        capTick.rectTransform.anchorMin = new Vector2(0.75f, 0.5f);
        capTick.rectTransform.anchorMax = new Vector2(0.75f, 0.5f);
        capTick.rectTransform.sizeDelta = new Vector2(3.5f, 22f);

        Button minusBtn = null;
        Button plusBtn = null;
        if (includeSteppers)
        {
            minusBtn = SpikeMetaVisualFactory.CreateFiniTactileButton(
                "Minus10Btn", root, SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite(),
                Color.white, "−", SpikeMetaVisualFactory.TextPrimary, 32, 1.85f,
                out var mBg, out _);
            mBg.rectTransform.anchorMin = new Vector2(1f, 0.5f);
            mBg.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            mBg.rectTransform.pivot = new Vector2(1f, 0.5f);
            mBg.rectTransform.anchoredPosition = new Vector2(-78f, 0f);
            mBg.rectTransform.sizeDelta = new Vector2(70f, 56f);
            NightTicketButtonFX.Attach(minusBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.TextSecondary);

            plusBtn = SpikeMetaVisualFactory.CreateFiniTactileButton(
                "Plus10Btn", root, SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite(),
                Color.white, "+", SpikeMetaVisualFactory.TextPrimary, 32, 1.85f,
                out var pBg, out _);
            pBg.rectTransform.anchorMin = new Vector2(1f, 0.5f);
            pBg.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            pBg.rectTransform.pivot = new Vector2(1f, 0.5f);
            pBg.rectTransform.anchoredPosition = Vector2.zero;
            pBg.rectTransform.sizeDelta = new Vector2(70f, 56f);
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

    private static SerializedRarityBadge BuildFiniWovenRarityBadge(Transform parent, string name, Vector2 size, int fontSize = 36)
    {
        var bg = SpikeMetaVisualFactory.CreateFiniSlicedImage(name, parent, SpikeMetaVisualFactory.GetFiniGoldPatchSprite(), Color.white, ppuMultiplier: 1.9f, raycastTarget: false);
        bg.rectTransform.sizeDelta = size;
        var border = SpikeMetaVisualFactory.CreateImage("Border", bg.transform, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(1f, 1f, 1f, 0f), false);
        SpikeMetaVisualFactory.StretchFull(border.rectTransform);
        var lbl = SpikeMetaVisualFactory.CreateText("RarityText", bg.transform, "S", fontSize, FontStyle.Bold, new Color32(26, 20, 10, 255), TextAnchor.MiddleCenter, exactSize: true);
        SpikeMetaVisualFactory.StretchFull(lbl.rectTransform, 4f);
        return new SerializedRarityBadge
        {
            background = bg,
            border = border,
            label = lbl
        };
    }

    // =========================================================================
    // 1. BUILD MAIN MENU SCENE — FINI 4-RULE TACTILE ABS & TOKUSATSU SPOTLIGHT
    //    (Assets/Scenes/MainMenu.unity)
    // =========================================================================
    private static void BuildMainMenuScene(GameObject topHudPrefab, GameObject sharedModalsPrefab)
    {
        MetaSceneScaffold sc = CreateMetaSceneScaffold("HOME", isHomeScene: true, vividOpenCourt: true, topHudPrefab, sharedModalsPrefab);
        var presenter = sc.bodyLayer.gameObject.AddComponent<MainMenuScenePresenter>();

        // 1) Center Full-Body Sculpted Matte Stickman Athlete over Blurred Obsidian Backdrop + Warm Halo
        SerializedCharacterStageRig rig = BuildStageRig(
            sc.fullBleed, "HeroCharacterStageRig",
            new Vector2(0.50f, 0.125f), Vector2.zero, new Vector2(520f, 760f),
            warmLighting: true, watermarkFontSize: 180);
        if (rig.characterImage != null)
        {
            rig.characterImage.sprite = SpikeMetaVisualFactory.GetFiniHeroSpotlightSprite();
            rig.characterImage.color = Color.white;
            rig.characterImage.rectTransform.sizeDelta = new Vector2(440f, 730f);
            rig.characterImage.rectTransform.anchoredPosition = new Vector2(0f, 0f);
        }
        if (rig.watermarkText != null) rig.watermarkText.gameObject.SetActive(false);
        if (rig.floorTapeLine != null) rig.floorTapeLine.gameObject.SetActive(false);
        if (rig.groundShadow != null) rig.groundShadow.gameObject.SetActive(false);
        if (rig.skylightBeam != null) rig.skylightBeam.gameObject.SetActive(false);
        if (rig.radialHalo != null)
        {
            rig.radialHalo.color = new Color(0.95f, 0.82f, 0.56f, 0.15f);
            rig.radialHalo.rectTransform.anchoredPosition = new Vector2(0f, 88f);
        }

        // 2) Top-Left Matte Black ABS Featured S-Rank Card (424x168 -> opens Scouting, zero eyebrow clutter)
        var posterBtn = SpikeMetaVisualFactory.CreateFiniTactileButton(
            "Btn_FeaturedScoutPoster", sc.bodyLayer,
            SpikeMetaVisualFactory.GetFiniAbsCardSprite(),
            Color.white, string.Empty, SpikeMetaVisualFactory.TextPrimary, 26, 1.45f,
            out var posterBg, out _);
        posterBg.rectTransform.anchorMin = new Vector2(0f, 1f);
        posterBg.rectTransform.anchorMax = new Vector2(0f, 1f);
        posterBg.rectTransform.pivot = new Vector2(0f, 1f);
        posterBg.rectTransform.anchoredPosition = new Vector2(0f, -12f);
        posterBg.rectTransform.sizeDelta = new Vector2(424f, 168f);
        posterBg.gameObject.AddComponent<RectMask2D>();
        NightTicketButtonFX.Attach(posterBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);

        var posterGlow = SpikeMetaVisualFactory.CreateImage("PosterHalo", posterBg.transform, SpikeMetaVisualFactory.GetRadialHaloSprite(), new Color(0.95f, 0.80f, 0.50f, 0.26f));
        posterGlow.rectTransform.anchorMin = new Vector2(0.80f, 0.48f);
        posterGlow.rectTransform.anchorMax = new Vector2(0.80f, 0.48f);
        posterGlow.rectTransform.sizeDelta = new Vector2(180f, 180f);

        var posterPose = SpikeMetaVisualFactory.CreateImage("PosterPose", posterBg.transform, SpikeMetaVisualFactory.GetFiniFeaturedBustSprite(), Color.white);
        posterPose.preserveAspect = true;
        posterPose.rectTransform.anchorMin = new Vector2(0.61f, 0.04f);
        posterPose.rectTransform.anchorMax = new Vector2(0.97f, 0.95f);
        posterPose.rectTransform.offsetMin = Vector2.zero;
        posterPose.rectTransform.offsetMax = Vector2.zero;

        var posterRar = BuildFiniWovenRarityBadge(posterBg.transform, "PosterRarity", new Vector2(68f, 118f), 40);
        posterRar.background.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        posterRar.background.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        posterRar.background.rectTransform.pivot = new Vector2(0f, 0.5f);
        posterRar.background.rectTransform.anchoredPosition = new Vector2(18f, 0f);

        var posterName = SpikeMetaVisualFactory.CreateText("PosterName", posterBg.transform, "K. SHINJI", 30, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.LowerLeft, exactSize: true);
        posterName.resizeTextForBestFit = true;
        posterName.resizeTextMinSize = 20;
        posterName.resizeTextMaxSize = 30;
        posterName.rectTransform.anchorMin = new Vector2(0f, 0.48f);
        posterName.rectTransform.anchorMax = new Vector2(0.63f, 0.88f);
        posterName.rectTransform.offsetMin = new Vector2(100f, 2f);
        posterName.rectTransform.offsetMax = new Vector2(-4f, 0f);

        var posterSub = SpikeMetaVisualFactory.CreateText("PosterSub", posterBg.transform, "MB  ·  SCOUT ›", 24, FontStyle.Bold, new Color32(229, 169, 60, 255), TextAnchor.UpperLeft, exactSize: true);
        posterSub.rectTransform.anchorMin = new Vector2(0f, 0.12f);
        posterSub.rectTransform.anchorMax = new Vector2(0.63f, 0.48f);
        posterSub.rectTransform.offsetMin = new Vector2(100f, 0f);
        posterSub.rectTransform.offsetMax = new Vector2(-4f, -2f);

        // 3) Bottom-Left Wide Matte ABS Equipped Hero Plaque (572x128 -> zero OVR 192> overlap, matte brass +5 patch)
        var manageBtn = SpikeMetaVisualFactory.CreateFiniTactileButton(
            "Btn_EquippedHeroPill", sc.bodyLayer,
            SpikeMetaVisualFactory.GetFiniAbsCardSprite(),
            Color.white, string.Empty, SpikeMetaVisualFactory.TextPrimary, 28, 1.45f,
            out var eqBg, out _);
        eqBg.rectTransform.anchorMin = new Vector2(0f, 0f);
        eqBg.rectTransform.anchorMax = new Vector2(0f, 0f);
        eqBg.rectTransform.pivot = new Vector2(0f, 0f);
        eqBg.rectTransform.anchoredPosition = new Vector2(0f, 12f);
        eqBg.rectTransform.sizeDelta = new Vector2(572f, 128f);
        NightTicketButtonFX.Attach(manageBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);

        var eqRar = BuildFiniWovenRarityBadge(eqBg.transform, "EquippedRarity", new Vector2(68f, 92f), 38);
        eqRar.background.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        eqRar.background.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        eqRar.background.rectTransform.pivot = new Vector2(0f, 0.5f);
        eqRar.background.rectTransform.anchoredPosition = new Vector2(18f, 0f);

        var eqName = SpikeMetaVisualFactory.CreateText("AthleteName", eqBg.transform, "RYUJI ACE", 34, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.LowerLeft, exactSize: true);
        eqName.resizeTextForBestFit = true;
        eqName.resizeTextMinSize = 22;
        eqName.resizeTextMaxSize = 34;
        eqName.rectTransform.anchorMin = new Vector2(0f, 0.50f);
        eqName.rectTransform.anchorMax = new Vector2(1f, 0.90f);
        eqName.rectTransform.offsetMin = new Vector2(102f, 0f);
        eqName.rectTransform.offsetMax = new Vector2(-128f, 0f);

        var btBadge = SpikeMetaVisualFactory.CreateFiniSlicedImage("BtBadge", eqBg.transform, SpikeMetaVisualFactory.GetFiniGoldPatchSprite(), new Color(0.95f, 0.84f, 0.56f, 1f), ppuMultiplier: 2.6f, raycastTarget: false);
        btBadge.rectTransform.anchorMin = new Vector2(1f, 1f);
        btBadge.rectTransform.anchorMax = new Vector2(1f, 1f);
        btBadge.rectTransform.pivot = new Vector2(1f, 1f);
        btBadge.rectTransform.anchoredPosition = new Vector2(-54f, -18f);
        btBadge.rectTransform.sizeDelta = new Vector2(68f, 38f);
        var btTxt = SpikeMetaVisualFactory.CreateText("Txt", btBadge.transform, "+5", 23, FontStyle.Bold, new Color32(24, 18, 8, 255), TextAnchor.MiddleCenter, exactSize: true);
        SpikeMetaVisualFactory.StretchFull(btTxt.rectTransform, 2f);

        var eqSub = SpikeMetaVisualFactory.CreateText("SubMeta", eqBg.transform, "WS  ·  #01  ·  LV.31  ·  <color=#E5A93C>OVR 192</color>", 25, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.UpperLeft, exactSize: true);
        eqSub.resizeTextForBestFit = true;
        eqSub.resizeTextMinSize = 20;
        eqSub.resizeTextMaxSize = 25;
        eqSub.rectTransform.anchorMin = new Vector2(0f, 0.12f);
        eqSub.rectTransform.anchorMax = new Vector2(1f, 0.50f);
        eqSub.rectTransform.offsetMin = new Vector2(102f, 0f);
        eqSub.rectTransform.offsetMax = new Vector2(-62f, -2f);

        var eqChev = SpikeMetaVisualFactory.CreateText("Chevron", eqBg.transform, "›", 42, FontStyle.Bold, new Color32(229, 169, 60, 255), TextAnchor.MiddleCenter, exactSize: true);
        eqChev.rectTransform.anchorMin = new Vector2(1f, 0.5f);
        eqChev.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        eqChev.rectTransform.pivot = new Vector2(1f, 0.5f);
        eqChev.rectTransform.anchoredPosition = new Vector2(-18f, 0f);
        eqChev.rectTransform.sizeDelta = new Vector2(30f, 52f);

        // 4) Bottom-Right Unified Matte ABS Control Console (576x224 housing Stage 08 + PvP Keycap + Amber PLAY)
        var cornerCluster = SpikeMetaVisualFactory.CreateAnchoredRect(
            "BottomRightPlayCluster", sc.bodyLayer,
            new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(0f, 12f), new Vector2(576f, 224f));

        var consoleHousing = SpikeMetaVisualFactory.CreateFiniSlicedImage(
            "ConsoleHousingBase", cornerCluster,
            SpikeMetaVisualFactory.GetFiniAbsCardSprite(),
            Color.white, ppuMultiplier: 1.25f, raycastTarget: false);
        SpikeMetaVisualFactory.StretchFull(consoleHousing.rectTransform);

        // 4A) Top Recessed LED Scoreboard Strip (Stage 08 + 3 Stars)
        var stageChipBtn = SpikeMetaVisualFactory.CreateFiniTactileButton(
            "Btn_StageChip", cornerCluster,
            SpikeMetaVisualFactory.GetFiniHudHousingSprite(),
            Color.white, string.Empty, SpikeMetaVisualFactory.TextPrimary, 24, 1.45f,
            out var stgChipBg, out _);
        stgChipBg.rectTransform.anchorMin = new Vector2(0.5f, 1f);
        stgChipBg.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        stgChipBg.rectTransform.pivot = new Vector2(0.5f, 1f);
        stgChipBg.rectTransform.anchoredPosition = new Vector2(0f, -15f);
        stgChipBg.rectTransform.sizeDelta = new Vector2(536f, 58f);

        var stgChipTxt = SpikeMetaVisualFactory.CreateText("StageLabel", stgChipBg.transform, "STAGE 08", 27, FontStyle.Bold, new Color32(238, 178, 68, 255), TextAnchor.MiddleLeft, exactSize: true);
        stgChipTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
        stgChipTxt.rectTransform.anchorMax = new Vector2(0.62f, 1f);
        stgChipTxt.rectTransform.offsetMin = new Vector2(24f, 0f);
        stgChipTxt.rectTransform.offsetMax = Vector2.zero;

        SerializedStarRow stgStars = BuildStarRow(stgChipBg.transform, "StageStars", 26f, 8f);
        var stgStarsRt = stgStars.stars[0].transform.parent.GetComponent<RectTransform>();
        stgStarsRt.anchorMin = new Vector2(1f, 0.5f);
        stgStarsRt.anchorMax = new Vector2(1f, 0.5f);
        stgStarsRt.pivot = new Vector2(1f, 0.5f);
        stgStarsRt.anchoredPosition = new Vector2(-24f, 0f);

        // 4B) Left Brushed Dark Charcoal Mechanical PvP Keycap (Clean "PvP" only, zero subtext)
        var pvpBtn = SpikeMetaVisualFactory.CreateFiniTactileButton(
            "Btn_PlayPvPArena", cornerCluster,
            SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite(),
            Color.white, string.Empty, SpikeMetaVisualFactory.TextPrimary, 32, 1.35f,
            out var pvpBg, out _);
        pvpBg.rectTransform.anchorMin = new Vector2(0f, 0f);
        pvpBg.rectTransform.anchorMax = new Vector2(0f, 0f);
        pvpBg.rectTransform.pivot = new Vector2(0f, 0f);
        pvpBg.rectTransform.anchoredPosition = new Vector2(20f, 16f);
        pvpBg.rectTransform.sizeDelta = new Vector2(200f, 126f);
        NightTicketButtonFX.Attach(pvpBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.TextSecondary);

        var pvpIcon = SpikeMetaVisualFactory.CreateFiniTactileIcon("SwordsIcon", pvpBg.transform, MetaIconKind.Swords, new Vector2(38f, 38f), Color.white);
        pvpIcon.rectTransform.anchorMin = new Vector2(0f, 0.54f);
        pvpIcon.rectTransform.anchorMax = new Vector2(0f, 0.54f);
        pvpIcon.rectTransform.pivot = new Vector2(0f, 0.5f);
        pvpIcon.rectTransform.anchoredPosition = new Vector2(30f, 2f);

        var pvpTitle = SpikeMetaVisualFactory.CreateText("PvPTitle", pvpBg.transform, "PvP", 42, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleLeft, exactSize: true);
        pvpTitle.rectTransform.anchorMin = new Vector2(0f, 0.14f);
        pvpTitle.rectTransform.anchorMax = new Vector2(1f, 0.94f);
        pvpTitle.rectTransform.offsetMin = new Vector2(78f, 2f);
        pvpTitle.rectTransform.offsetMax = new Vector2(-16f, 0f);

        // 4C) Right Coated Matte Amber-Gold 3D Mechanical PvE CTA (The single 10% warm focal point!)
        var pveBtn = SpikeMetaVisualFactory.CreateFiniTactileButton(
            "Btn_PlayPvETicket", cornerCluster,
            SpikeMetaVisualFactory.GetFiniAmberButtonSprite(),
            Color.white, string.Empty, SpikeMetaVisualFactory.TicketInk, 48, 1.35f,
            out var pveBg, out _);
        pveBg.rectTransform.anchorMin = new Vector2(1f, 0f);
        pveBg.rectTransform.anchorMax = new Vector2(1f, 0f);
        pveBg.rectTransform.pivot = new Vector2(1f, 0f);
        pveBg.rectTransform.anchoredPosition = new Vector2(-20f, 16f);
        pveBg.rectTransform.sizeDelta = new Vector2(322f, 126f);
        NightTicketButtonFX.Attach(pveBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);

        var playIcon = SpikeMetaVisualFactory.CreateIcon("PlayIcon", pveBg.transform, MetaIconKind.Play, new Color32(24, 18, 10, 255), new Vector2(38f, 38f));
        playIcon.rectTransform.anchorMin = new Vector2(0f, 0.54f);
        playIcon.rectTransform.anchorMax = new Vector2(0f, 0.54f);
        playIcon.rectTransform.pivot = new Vector2(0f, 0.5f);
        playIcon.rectTransform.anchoredPosition = new Vector2(78f, 2f);

        var playLbl = SpikeMetaVisualFactory.CreateText("PlayLabel", pveBg.transform, "PvE", 52, FontStyle.Bold, new Color32(24, 18, 10, 255), TextAnchor.MiddleLeft, exactSize: true);
        playLbl.rectTransform.anchorMin = new Vector2(0f, 0.14f);
        playLbl.rectTransform.anchorMax = new Vector2(1f, 0.96f);
        playLbl.rectTransform.offsetMin = new Vector2(130f, 4f);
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
            pvpBtn, null,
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
    // 2. BUILD PvE CAMPAIGN SCENE — CLEAN JAPANESE SPORTS SCOREBOARD + 2D STICKMAN BOSS
    //    (Assets/Scenes/PvECampaign.unity)
    // =========================================================================
    private static void BuildPvECampaignScene(GameObject topHudPrefab, GameObject sharedModalsPrefab)
    {
        MetaSceneScaffold sc = CreateMetaSceneScaffold("CAMPAIGN", isHomeScene: false, vividOpenCourt: false, topHudPrefab, sharedModalsPrefab);
        if (sc.arenaBackdrop != null)
        {
            sc.arenaBackdrop.sprite = SpikeMetaVisualFactory.GetFiniPvEBackdropSprite();
            sc.arenaBackdrop.color = Color.white;
        }
        Transform scrimTf = sc.fullBleed.Find("AtmosphericScrim");
        if (scrimTf != null) scrimTf.gameObject.SetActive(false);

        var presenter = sc.bodyLayer.gameObject.AddComponent<PvECampaignScenePresenter>();

        // Left 4x2 Clean Tactical Sports Scoreboard Stage Cards (0..60.5% width — ZERO map photos, ZERO mini portraits)
        var gridHousing = SpikeMetaVisualFactory.CreateFiniSlicedImage(
            "StageGridPanel", sc.bodyLayer,
            SpikeMetaVisualFactory.GetFiniAbsCardSprite(),
            Color.white, ppuMultiplier: 1.35f, raycastTarget: false);
        gridHousing.rectTransform.anchorMin = new Vector2(0f, 0f);
        gridHousing.rectTransform.anchorMax = new Vector2(0.608f, 1f);
        gridHousing.rectTransform.offsetMin = new Vector2(0f, 8f);
        gridHousing.rectTransform.offsetMax = new Vector2(-8f, -6f);

        var progHeader = SpikeMetaVisualFactory.CreateText(
            "CampaignProgressHeader", gridHousing.transform,
            "STAGE 1/8   ·   0/24 ★", 30, FontStyle.Bold,
            SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleLeft, exactSize: true);
        progHeader.rectTransform.anchorMin = new Vector2(0f, 1f);
        progHeader.rectTransform.anchorMax = new Vector2(1f, 1f);
        progHeader.rectTransform.offsetMin = new Vector2(26f, -68f);
        progHeader.rectTransform.offsetMax = new Vector2(-26f, -14f);

        var gridArea = SpikeMetaVisualFactory.CreateStretchRect("Grid4x2", gridHousing.transform, 18f, 18f, 18f, 74f);
        var tiles = new CampaignStageTileRefs[8];

        for (int i = 0; i < 8; i++)
        {
            int col = i % 4;
            int row = i / 4;
            float xMin = col * 0.25f;
            float xMax = (col + 1) * 0.25f;
            float yMax = row == 0 ? 1f : 0.486f;
            float yMin = row == 0 ? 0.514f : 0f;

            var cell = SpikeMetaVisualFactory.CreateRect($"StageCell_{i + 1:00}", gridArea, new Vector2(xMin, yMin), new Vector2(xMax, yMax), new Vector2(7f, 7f), new Vector2(-7f, -7f));
            var btn = SpikeMetaVisualFactory.CreateFiniTactileButton(
                $"Btn_Stage_{i + 1:00}", cell,
                SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite(),
                Color.white, string.Empty, SpikeMetaVisualFactory.TextPrimary, 24, 1.45f,
                out var bg, out _);
            SpikeMetaVisualFactory.StretchFull(bg.rectTransform);
            var border = SpikeMetaVisualFactory.CreateImage("Border", bg.transform, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(1f, 1f, 1f, 0f), false);
            SpikeMetaVisualFactory.StretchFull(border.rectTransform);
            var fx = NightTicketButtonFX.Attach(btn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);

            // Top-Left Stage Number (01..08)
            var stgNum = SpikeMetaVisualFactory.CreateText("StageNum", bg.transform, $"{i + 1:00}", 36, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.UpperLeft, exactSize: true);
            stgNum.rectTransform.anchorMin = new Vector2(0f, 0.72f);
            stgNum.rectTransform.anchorMax = new Vector2(0.55f, 1f);
            stgNum.rectTransform.offsetMin = new Vector2(18f, 0f);
            stgNum.rectTransform.offsetMax = new Vector2(0f, -14f);

            // Top-Right Indicators: LockIcon (locked) | +1 ◆ (unclaimed) | Check ✓ (claimed)
            var lockIcon = SpikeMetaVisualFactory.CreateFiniTactileIcon("LockIcon", bg.transform, MetaIconKind.Lock, new Vector2(34f, 34f), Color.white);
            lockIcon.rectTransform.anchorMin = new Vector2(1f, 1f);
            lockIcon.rectTransform.anchorMax = new Vector2(1f, 1f);
            lockIcon.rectTransform.pivot = new Vector2(1f, 1f);
            lockIcon.rectTransform.anchoredPosition = new Vector2(-14f, -14f);

            var gemBonus = SpikeMetaVisualFactory.CreateAnchoredRect("First3StarTag", bg.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-14f, -16f), new Vector2(78f, 34f));
            var gemTxt = SpikeMetaVisualFactory.CreateText("Txt", gemBonus, "+1 ◆", 22, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleRight, exactSize: true);
            SpikeMetaVisualFactory.StretchFull(gemTxt.rectTransform);

            var checkIcon = SpikeMetaVisualFactory.CreateFiniTactileIcon("ClearedCheck", bg.transform, MetaIconKind.Check, new Vector2(28f, 28f), Color.white);
            checkIcon.rectTransform.anchorMin = new Vector2(1f, 1f);
            checkIcon.rectTransform.anchorMax = new Vector2(1f, 1f);
            checkIcon.rectTransform.pivot = new Vector2(1f, 1f);
            checkIcon.rectTransform.anchoredPosition = new Vector2(-16f, -18f);
            checkIcon.gameObject.SetActive(false);

            // Center Opponent Name / ???
            var title = SpikeMetaVisualFactory.CreateText("StageTitle", bg.transform, "???", 25, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleLeft, wrap: true, exactSize: true);
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 19;
            title.resizeTextMaxSize = 26;
            title.lineSpacing = 1.05f;
            title.rectTransform.anchorMin = new Vector2(0f, 0.42f);
            title.rectTransform.anchorMax = new Vector2(1f, 0.74f);
            title.rectTransform.offsetMin = new Vector2(18f, 0f);
            title.rectTransform.offsetMax = new Vector2(-16f, 0f);

            // Mineral Rank · Class Badge (e.g. D · MB, C · WS)
            var classBadgeBg = SpikeMetaVisualFactory.CreateFiniSlicedImage(
                "ClassTagBadge", bg.transform,
                SpikeMetaVisualFactory.GetFiniMineralBadgeSprite(),
                new Color32(125, 131, 140, 255), ppuMultiplier: 2.3f, raycastTarget: false);
            classBadgeBg.rectTransform.anchorMin = new Vector2(0.5f, 0.28f);
            classBadgeBg.rectTransform.anchorMax = new Vector2(0.5f, 0.28f);
            classBadgeBg.rectTransform.sizeDelta = new Vector2(138f, 34f);
            var statusTag = SpikeMetaVisualFactory.CreateText("ClassTag", classBadgeBg.transform, "D · MB", 20, FontStyle.Bold, new Color32(18, 20, 24, 255), TextAnchor.MiddleCenter, exactSize: true);
            statusTag.resizeTextForBestFit = true;
            statusTag.resizeTextMinSize = 16;
            statusTag.resizeTextMaxSize = 20;
            SpikeMetaVisualFactory.StretchFull(statusTag.rectTransform, 4f);

            // Bottom 3 Tactile Stars
            var stars = BuildStarRow(bg.transform, "Stars", 27f, 7f);
            var starsRt = stars.stars[0].transform.parent.GetComponent<RectTransform>();
            starsRt.anchorMin = new Vector2(0.5f, 0.11f);
            starsRt.anchorMax = new Vector2(0.5f, 0.11f);
            starsRt.pivot = new Vector2(0.5f, 0.5f);
            starsRt.anchoredPosition = new Vector2(0f, 2f);

            BindClickInt(btn, presenter.OnSelectStageIndex, i);
            SpikeMetaAudioController.BindButtonSfx(btn, MetaUiSfxKind.Tap);

            tiles[i] = new CampaignStageTileRefs
            {
                button = btn,
                background = bg,
                border = border,
                arenaPhotoImage = null,
                bossPreviewImage = null,
                buttonFx = fx,
                stageNumberText = stgNum,
                titleText = title,
                statusTagBadgeBg = classBadgeBg,
                statusTagText = statusTag,
                starRow = stars,
                lockIconObj = lockIcon.gameObject,
                diamondBonusTagObj = gemBonus.gameObject,
                clearedCheckObj = checkIcon.gameObject
            };
        }

        // Right Rival Boss Dossier Console (61.5%..100% width)
        var dossier = SpikeMetaVisualFactory.CreateFiniSlicedImage(
            "RightStageDossier", sc.bodyLayer,
            SpikeMetaVisualFactory.GetFiniAbsCardSprite(),
            Color.white, ppuMultiplier: 1.35f, raycastTarget: false);
        dossier.rectTransform.anchorMin = new Vector2(0.616f, 0f);
        dossier.rectTransform.anchorMax = new Vector2(1f, 1f);
        dossier.rectTransform.offsetMin = new Vector2(6f, 8f);
        dossier.rectTransform.offsetMax = new Vector2(0f, -6f);

        var stgCode = SpikeMetaVisualFactory.CreateText(
            "StageCode", dossier.transform,
            "<size=19>STAGE</size>\n01", 40, FontStyle.Bold,
            SpikeMetaVisualFactory.Gold, TextAnchor.MiddleLeft, exactSize: true);
        stgCode.lineSpacing = 0.88f;
        stgCode.rectTransform.anchorMin = new Vector2(0f, 1f);
        stgCode.rectTransform.anchorMax = new Vector2(0.26f, 1f);
        stgCode.rectTransform.offsetMin = new Vector2(24f, -96f);
        stgCode.rectTransform.offsetMax = new Vector2(0f, -14f);

        var stgTitle = SpikeMetaVisualFactory.CreateText("StageTitle", dossier.transform, "DISTRICT GYM", 26, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.LowerLeft, exactSize: true);
        stgTitle.resizeTextForBestFit = true;
        stgTitle.resizeTextMinSize = 19;
        stgTitle.resizeTextMaxSize = 26;
        stgTitle.rectTransform.anchorMin = new Vector2(0.24f, 1f);
        stgTitle.rectTransform.anchorMax = new Vector2(0.84f, 1f);
        stgTitle.rectTransform.offsetMin = new Vector2(4f, -54f);
        stgTitle.rectTransform.offsetMax = new Vector2(-6f, -16f);

        var diffBadge = SpikeMetaVisualFactory.CreateFiniSlicedImage("DiffBadge", dossier.transform, SpikeMetaVisualFactory.GetFiniHudHousingSprite(), Color.white, ppuMultiplier: 2.2f, raycastTarget: false);
        diffBadge.rectTransform.anchorMin = new Vector2(0.24f, 1f);
        diffBadge.rectTransform.anchorMax = new Vector2(0.24f, 1f);
        diffBadge.rectTransform.pivot = new Vector2(0f, 1f);
        diffBadge.rectTransform.anchoredPosition = new Vector2(4f, -58f);
        diffBadge.rectTransform.sizeDelta = new Vector2(126f, 34f);
        var diffVal = SpikeMetaVisualFactory.CreateText("DiffVal", diffBadge.transform, "EASY", 20, FontStyle.Bold, new Color32(106, 166, 136, 255), TextAnchor.MiddleCenter, exactSize: true);
        SpikeMetaVisualFactory.StretchFull(diffVal.rectTransform, 4f);

        // Sleek Square [ i ] Opponent Details Keycap at Top-Right
        var detailBtn = SpikeMetaVisualFactory.CreateFiniTactileButton(
            "Btn_OpponentDetails", dossier.transform,
            SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite(),
            Color.white, string.Empty, SpikeMetaVisualFactory.TextPrimary, 24, 1.85f,
            out var detBg, out _);
        detBg.rectTransform.anchorMin = new Vector2(1f, 1f);
        detBg.rectTransform.anchorMax = new Vector2(1f, 1f);
        detBg.rectTransform.pivot = new Vector2(1f, 1f);
        detBg.rectTransform.anchoredPosition = new Vector2(-22f, -18f);
        detBg.rectTransform.sizeDelta = new Vector2(68f, 68f);
        NightTicketButtonFX.Attach(detailBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);
        var infoIc = SpikeMetaVisualFactory.CreateFiniTactileIcon("InfoIcon", detBg.transform, MetaIconKind.Info, new Vector2(42f, 42f), Color.white);
        infoIc.rectTransform.anchoredPosition = Vector2.zero;

        var diffTrack = SpikeMetaVisualFactory.CreateImage("DiffTrack", dossier.transform, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(1f, 1f, 1f, 0.10f));
        diffTrack.rectTransform.anchorMin = new Vector2(0f, 1f);
        diffTrack.rectTransform.anchorMax = new Vector2(1f, 1f);
        diffTrack.rectTransform.offsetMin = new Vector2(24f, -110f);
        diffTrack.rectTransform.offsetMax = new Vector2(-24f, -102f);
        var diffFill = SpikeMetaVisualFactory.CreateImage("DiffFill", diffTrack.transform, SpikeMetaVisualFactory.GetWhiteSprite(), new Color32(106, 166, 136, 255));
        diffFill.rectTransform.anchorMin = Vector2.zero;
        diffFill.rectTransform.anchorMax = new Vector2(0.3f, 1f);
        diffFill.rectTransform.offsetMin = Vector2.zero;
        diffFill.rectTransform.offsetMax = Vector2.zero;

        // Recessed Boss Showcase Window (with Cinnabar Spotlight + Smooth 2D Stickman Rival)
        var oppSection = SpikeMetaVisualFactory.CreateFiniSlicedImage(
            "OpponentShowcaseSection", dossier.transform,
            SpikeMetaVisualFactory.GetFiniHudHousingSprite(),
            Color.white, ppuMultiplier: 1.25f, raycastTarget: false);
        oppSection.rectTransform.anchorMin = new Vector2(0f, 0f);
        oppSection.rectTransform.anchorMax = new Vector2(1f, 1f);
        oppSection.rectTransform.offsetMin = new Vector2(22f, 208f);
        oppSection.rectTransform.offsetMax = new Vector2(-22f, -120f);
        oppSection.gameObject.AddComponent<RectMask2D>();
        var oppSqBorder = SpikeMetaVisualFactory.CreateImage("Border", oppSection.transform, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(1f, 1f, 1f, 0f), false);
        SpikeMetaVisualFactory.StretchFull(oppSqBorder.rectTransform);

        var halo = SpikeMetaVisualFactory.CreateImage("CinnabarHalo", oppSection.transform, SpikeMetaVisualFactory.GetRadialHaloSprite(), new Color(0.84f, 0.31f, 0.25f, 0.34f));
        halo.rectTransform.anchorMin = new Vector2(0.34f, 0.52f);
        halo.rectTransform.anchorMax = new Vector2(0.34f, 0.52f);
        halo.rectTransform.sizeDelta = new Vector2(320f, 320f);

        var floorPool = SpikeMetaVisualFactory.CreateImage("CinnabarFloorPool", oppSection.transform, SpikeMetaVisualFactory.GetCircleFillSprite(), new Color(0.82f, 0.31f, 0.24f, 0.24f));
        floorPool.rectTransform.anchorMin = new Vector2(0.34f, 0.11f);
        floorPool.rectTransform.anchorMax = new Vector2(0.34f, 0.11f);
        floorPool.rectTransform.sizeDelta = new Vector2(260f, 44f);

        var oppAvt = SpikeMetaVisualFactory.CreateImage("OppAvatar", oppSection.transform, SpikeMetaVisualFactory.GetFiniRivalCinnabarSprite(), Color.white);
        oppAvt.preserveAspect = true;
        oppAvt.rectTransform.anchorMin = new Vector2(0.06f, 0.06f);
        oppAvt.rectTransform.anchorMax = new Vector2(0.60f, 0.94f);
        oppAvt.rectTransform.offsetMin = Vector2.zero;
        oppAvt.rectTransform.offsetMax = Vector2.zero;

        var oppRar = BuildFiniWovenRarityBadge(oppSection.transform, "OppRarity", new Vector2(64f, 52f), 28);
        oppRar.background.rectTransform.anchorMin = new Vector2(0f, 1f);
        oppRar.background.rectTransform.anchorMax = new Vector2(0f, 1f);
        oppRar.background.rectTransform.pivot = new Vector2(0f, 1f);
        oppRar.background.rectTransform.anchoredPosition = new Vector2(18f, -16f);

        var symRing = BuildPoolRing(oppSection.transform, "SymbolicUpgradeRing", 70f, symbolicOnly: true);
        symRing.root.anchorMin = new Vector2(1f, 1f);
        symRing.root.anchorMax = new Vector2(1f, 1f);
        symRing.root.pivot = new Vector2(1f, 1f);
        symRing.root.anchoredPosition = new Vector2(-20f, -18f);

        var oppName = SpikeMetaVisualFactory.CreateText("OppName", oppSection.transform, "ROOKIE BLOCKER", 30, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.LowerRight, wrap: true, exactSize: true);
        oppName.resizeTextForBestFit = true;
        oppName.resizeTextMinSize = 20;
        oppName.resizeTextMaxSize = 30;
        oppName.rectTransform.anchorMin = new Vector2(0.54f, 0.44f);
        oppName.rectTransform.anchorMax = new Vector2(1f, 0.74f);
        oppName.rectTransform.offsetMin = new Vector2(6f, 0f);
        oppName.rectTransform.offsetMax = new Vector2(-22f, 0f);

        var oppPos = SpikeMetaVisualFactory.CreateText("OppPos", oppSection.transform, "MB  ·  #19", 24, FontStyle.Bold, new Color32(224, 108, 92, 255), TextAnchor.MiddleRight, exactSize: true);
        oppPos.rectTransform.anchorMin = new Vector2(0.54f, 0.30f);
        oppPos.rectTransform.anchorMax = new Vector2(1f, 0.44f);
        oppPos.rectTransform.offsetMin = new Vector2(6f, 0f);
        oppPos.rectTransform.offsetMax = new Vector2(-22f, 0f);

        var oppH = SpikeMetaVisualFactory.CreateText("OppHeight", oppSection.transform, "188 CM", 23, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.MiddleRight, exactSize: true);
        oppH.rectTransform.anchorMin = new Vector2(0.54f, 0.17f);
        oppH.rectTransform.anchorMax = new Vector2(1f, 0.30f);
        oppH.rectTransform.offsetMin = new Vector2(6f, 0f);
        oppH.rectTransform.offsetMax = new Vector2(-22f, 0f);

        var btPips = new Image[5];
        for (int p = 0; p < 5; p++)
        {
            var pip = SpikeMetaVisualFactory.CreateImage($"BtPip_{p}", oppSection.transform, SpikeMetaVisualFactory.GetCircleFillSprite(), SpikeMetaVisualFactory.Gold);
            pip.rectTransform.anchorMin = new Vector2(1f, 0f);
            pip.rectTransform.anchorMax = new Vector2(1f, 0f);
            pip.rectTransform.pivot = new Vector2(1f, 0f);
            pip.rectTransform.anchoredPosition = new Vector2(-22f - (4 - p) * 24f, 20f);
            pip.rectTransform.sizeDelta = new Vector2(15f, 15f);
            btPips[p] = pip;
        }

        // 3 Recessed Star Reward Slots
        var rwdRow = SpikeMetaVisualFactory.CreateRect("RewardsStrip", dossier.transform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(22f, 118f), new Vector2(-22f, 196f));
        Text rwd1 = BuildCompactRewardChip(rwdRow, "Reward1", 0f, 0.32f, "<color=#E5A93C>1★</color>\n+250G");
        Text rwd2 = BuildCompactRewardChip(rwdRow, "Reward2", 0.34f, 0.66f, "<color=#E5A93C>2★</color>\n+120 EXP");
        Text rwd3 = BuildCompactRewardChip(rwdRow, "Reward3", 0.68f, 1.00f, "<color=#E5A93C>3★</color>\n+1 ◆");

        // Single 10% Matte Amber-Gold 3D PLAY CTA
        var startBtn = SpikeMetaVisualFactory.CreateFiniTactileButton(
            "Btn_StartStage", dossier.transform,
            SpikeMetaVisualFactory.GetFiniAmberButtonSprite(),
            Color.white, "▶  PLAY", new Color32(24, 18, 10, 255), 36, 1.35f,
            out var startBg, out var startLbl);
        startBg.rectTransform.anchorMin = new Vector2(0f, 0f);
        startBg.rectTransform.anchorMax = new Vector2(1f, 0f);
        startBg.rectTransform.offsetMin = new Vector2(22f, 18f);
        startBg.rectTransform.offsetMax = new Vector2(-22f, 104f);
        NightTicketButtonFX.Attach(startBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);

        // Opponent Details Modal (#modal-opp-details — Rivet-Free Matte Scoreboard Card)
        var modalRoot = SpikeMetaVisualFactory.CreateStretchRect("Modal_Campaign_OppDetails", sc.modalsLayer);
        var mDim = SpikeMetaVisualFactory.CreateImage("Dim", modalRoot, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.02f, 0.03f, 0.05f, 0.88f), true);
        SpikeMetaVisualFactory.StretchFull(mDim.rectTransform);
        var mCard = SpikeMetaVisualFactory.CreateFiniSlicedImage("OppDetailsCard", modalRoot, SpikeMetaVisualFactory.GetFiniAbsCardSprite(), Color.white, ppuMultiplier: 1.30f, raycastTarget: true);
        mCard.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        mCard.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        mCard.rectTransform.sizeDelta = new Vector2(860f, 600f);
        var modalAnim = MetaModalEntranceAnimator.Attach(mCard.rectTransform, Vector2.zero);

        var mTitle = SpikeMetaVisualFactory.CreateText("Title", mCard.transform, "RIVAL STATS", 36, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleLeft, exactSize: true);
        mTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
        mTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
        mTitle.rectTransform.offsetMin = new Vector2(36f, -72f);
        mTitle.rectTransform.offsetMax = new Vector2(-104f, -18f);

        var mCloseX = SpikeMetaVisualFactory.CreateFiniTactileButton("CloseX", mCard.transform, SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite(), Color.white, "✕", Color.white, 26, 1.85f, out var mCxBg, out _);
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

        var mCloseBtn = SpikeMetaVisualFactory.CreateFiniTactileButton("Btn_CloseOppModal", mCard.transform, SpikeMetaVisualFactory.GetFiniAmberButtonSprite(), Color.white, "CLOSE", new Color32(24, 18, 10, 255), 28, 1.45f, out var mcBg, out _);
        mcBg.rectTransform.anchorMin = new Vector2(0.5f, 0f);
        mcBg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        mcBg.rectTransform.pivot = new Vector2(0.5f, 0f);
        mcBg.rectTransform.anchoredPosition = new Vector2(0f, 24f);
        mcBg.rectTransform.sizeDelta = new Vector2(280f, 70f);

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
        var box = SpikeMetaVisualFactory.CreateFiniSlicedImage(name, parent, SpikeMetaVisualFactory.GetFiniHudHousingSprite(), Color.white, ppuMultiplier: 1.55f, raycastTarget: false);
        box.rectTransform.anchorMin = new Vector2(x0, 0f);
        box.rectTransform.anchorMax = new Vector2(x1, 1f);
        box.rectTransform.offsetMin = Vector2.zero;
        box.rectTransform.offsetMax = Vector2.zero;
        var txt = SpikeMetaVisualFactory.CreateText("Val", box.transform, defaultText, 21, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleCenter, exactSize: true);
        txt.lineSpacing = 1.05f;
        SpikeMetaVisualFactory.StretchFull(txt.rectTransform, 6f);
        return txt;
    }

    // =========================================================================
    // 3. BUILD PvP ARENA SCENE — CLEAN SPORTS SCOREBOARD 1V1 + AMBER VS CINNABAR
    //    (Assets/Scenes/PvPArena.unity)
    // =========================================================================
    private static void BuildPvPArenaScene(GameObject topHudPrefab, GameObject sharedModalsPrefab)
    {
        MetaSceneScaffold sc = CreateMetaSceneScaffold("ARENA", isHomeScene: false, vividOpenCourt: true, topHudPrefab, sharedModalsPrefab);
        if (sc.arenaBackdrop != null)
        {
            sc.arenaBackdrop.sprite = SpikeMetaVisualFactory.GetFiniPvPDuelBackdropSprite();
            sc.arenaBackdrop.color = Color.white;
        }
        Transform scrimTf = sc.fullBleed.Find("AtmosphericScrim");
        if (scrimTf != null) scrimTf.gameObject.SetActive(false);

        var presenter = sc.bodyLayer.gameObject.AddComponent<PvPArenaScenePresenter>();

        // Open 1v1 Dual Full-Body 2D Stickman Rigs grounded directly inside the Amber & Cinnabar floor spotlight pools
        SerializedCharacterStageRig lRig = BuildStageRig(sc.fullBleed, "LeftPlayerRig", new Vector2(0.19f, 0.145f), Vector2.zero, new Vector2(500f, 740f), true, 184);
        if (lRig.characterImage != null)
        {
            lRig.characterImage.sprite = SpikeMetaVisualFactory.GetFiniHeroSpotlightSprite();
            lRig.characterImage.color = Color.white;
            lRig.characterImage.rectTransform.sizeDelta = new Vector2(430f, 700f);
            lRig.characterImage.rectTransform.anchoredPosition = Vector2.zero;
        }
        if (lRig.watermarkText != null) lRig.watermarkText.gameObject.SetActive(false);
        if (lRig.skylightBeam != null) lRig.skylightBeam.gameObject.SetActive(false);
        if (lRig.floorTapeLine != null) lRig.floorTapeLine.gameObject.SetActive(false);
        if (lRig.groundShadow != null) lRig.groundShadow.gameObject.SetActive(false);
        if (lRig.radialHalo != null) lRig.radialHalo.color = new Color(0.95f, 0.78f, 0.42f, 0.14f);

        SerializedCharacterStageRig rRig = BuildStageRig(sc.fullBleed, "RightRivalRig", new Vector2(0.81f, 0.145f), Vector2.zero, new Vector2(500f, 720f), false, 184);
        if (rRig.characterImage != null)
        {
            rRig.characterImage.sprite = SpikeMetaVisualFactory.GetFiniRivalCinnabarSprite();
            rRig.characterImage.color = Color.white;
            rRig.characterImage.rectTransform.sizeDelta = new Vector2(440f, 660f);
            rRig.characterImage.rectTransform.anchoredPosition = Vector2.zero;
        }
        if (rRig.watermarkText != null) rRig.watermarkText.gameObject.SetActive(false);
        if (rRig.skylightBeam != null) rRig.skylightBeam.gameObject.SetActive(false);
        if (rRig.floorTapeLine != null) rRig.floorTapeLine.gameObject.SetActive(false);
        if (rRig.groundShadow != null) rRig.groundShadow.gameObject.SetActive(false);
        if (rRig.radialHalo != null) rRig.radialHalo.color = new Color(0.86f, 0.34f, 0.28f, 0.16f);

        // Left P1 Identity Plaque (Rivet-Free Matte Scoreboard ABS)
        var p1Card = SpikeMetaVisualFactory.CreateFiniSlicedImage("P1IdentityCard", sc.bodyLayer, SpikeMetaVisualFactory.GetFiniAbsCardSprite(), Color.white, ppuMultiplier: 1.45f, raycastTarget: false);
        p1Card.rectTransform.anchorMin = new Vector2(0f, 1f);
        p1Card.rectTransform.anchorMax = new Vector2(0f, 1f);
        p1Card.rectTransform.pivot = new Vector2(0f, 1f);
        p1Card.rectTransform.anchoredPosition = new Vector2(0f, -10f);
        p1Card.rectTransform.sizeDelta = new Vector2(472f, 114f);

        var p1Rar = BuildFiniWovenRarityBadge(p1Card.transform, "P1Rarity", new Vector2(66f, 80f), 32);
        p1Rar.background.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        p1Rar.background.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        p1Rar.background.rectTransform.pivot = new Vector2(0f, 0.5f);
        p1Rar.background.rectTransform.anchoredPosition = new Vector2(18f, 0f);

        var p1Name = SpikeMetaVisualFactory.CreateText("P1Name", p1Card.transform, "K. TANAKA #07", 30, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.LowerLeft, exactSize: true);
        p1Name.resizeTextForBestFit = true;
        p1Name.resizeTextMinSize = 20;
        p1Name.resizeTextMaxSize = 30;
        p1Name.rectTransform.anchorMin = new Vector2(0f, 0.50f);
        p1Name.rectTransform.anchorMax = new Vector2(1f, 0.92f);
        p1Name.rectTransform.offsetMin = new Vector2(100f, 0f);
        p1Name.rectTransform.offsetMax = new Vector2(-18f, 0f);

        var p1Meta = SpikeMetaVisualFactory.CreateText("P1Meta", p1Card.transform, "WS  ·  LV.01  ·  <color=#E5A93C>OVR 128</color>", 23, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.UpperLeft, exactSize: true);
        p1Meta.rectTransform.anchorMin = new Vector2(0f, 0.10f);
        p1Meta.rectTransform.anchorMax = new Vector2(1f, 0.50f);
        p1Meta.rectTransform.offsetMin = new Vector2(100f, 0f);
        p1Meta.rectTransform.offsetMax = new Vector2(-18f, 0f);

        // Right P2 Rival Plaque + 3D Charcoal Dice Reroll Keycap (Zero electric cyan!)
        var p2Card = SpikeMetaVisualFactory.CreateFiniSlicedImage("P2RivalCard", sc.bodyLayer, SpikeMetaVisualFactory.GetFiniAbsCardSprite(), Color.white, ppuMultiplier: 1.45f, raycastTarget: false);
        p2Card.rectTransform.anchorMin = new Vector2(1f, 1f);
        p2Card.rectTransform.anchorMax = new Vector2(1f, 1f);
        p2Card.rectTransform.pivot = new Vector2(1f, 1f);
        p2Card.rectTransform.anchoredPosition = new Vector2(0f, -10f);
        p2Card.rectTransform.sizeDelta = new Vector2(536f, 114f);

        var diceBtn = SpikeMetaVisualFactory.CreateFiniTactileButton(
            "Btn_RollRivalDice", p2Card.transform,
            SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite(),
            Color.white, string.Empty, Color.white, 24, 1.75f,
            out var diceBg, out _);
        diceBg.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        diceBg.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        diceBg.rectTransform.pivot = new Vector2(0f, 0.5f);
        diceBg.rectTransform.anchoredPosition = new Vector2(16f, 0f);
        diceBg.rectTransform.sizeDelta = new Vector2(78f, 78f);
        NightTicketButtonFX.Attach(diceBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.CinnabarRival);

        var diceIc = SpikeMetaVisualFactory.CreateFiniTactileIcon("DiceIcon", diceBg.transform, MetaIconKind.Dice, new Vector2(46f, 46f), Color.white);
        diceIc.rectTransform.anchoredPosition = Vector2.zero;

        var p2Rar = BuildFiniWovenRarityBadge(p2Card.transform, "P2Rarity", new Vector2(66f, 80f), 32);
        p2Rar.background.rectTransform.anchorMin = new Vector2(1f, 0.5f);
        p2Rar.background.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        p2Rar.background.rectTransform.pivot = new Vector2(1f, 0.5f);
        p2Rar.background.rectTransform.anchoredPosition = new Vector2(-18f, 0f);

        var p2Name = SpikeMetaVisualFactory.CreateText("P2Name", p2Card.transform, "RIVAL #01", 30, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.LowerRight, exactSize: true);
        p2Name.resizeTextForBestFit = true;
        p2Name.resizeTextMinSize = 20;
        p2Name.resizeTextMaxSize = 30;
        p2Name.rectTransform.anchorMin = new Vector2(0f, 0.50f);
        p2Name.rectTransform.anchorMax = new Vector2(1f, 0.92f);
        p2Name.rectTransform.offsetMin = new Vector2(106f, 0f);
        p2Name.rectTransform.offsetMax = new Vector2(-100f, 0f);

        var p2Meta = SpikeMetaVisualFactory.CreateText("P2Meta", p2Card.transform, "<color=#DE5A48>MB  ·  OVR 136</color>", 23, FontStyle.Bold, new Color32(222, 90, 72, 255), TextAnchor.UpperRight, exactSize: true);
        p2Meta.rectTransform.anchorMin = new Vector2(0f, 0.10f);
        p2Meta.rectTransform.anchorMax = new Vector2(1f, 0.50f);
        p2Meta.rectTransform.offsetMin = new Vector2(106f, 0f);
        p2Meta.rectTransform.offsetMax = new Vector2(-100f, 0f);

        // Center Matte Black Scoreboard VS 4-Stat Tug Console
        var centerCard = SpikeMetaVisualFactory.CreateFiniSlicedImage("CenterVsTugCard", sc.bodyLayer, SpikeMetaVisualFactory.GetFiniAbsCardSprite(), Color.white, ppuMultiplier: 1.35f, raycastTarget: false);
        centerCard.rectTransform.anchorMin = new Vector2(0.5f, 0.52f);
        centerCard.rectTransform.anchorMax = new Vector2(0.5f, 0.52f);
        centerCard.rectTransform.sizeDelta = new Vector2(552f, 356f);

        var vsBadge = SpikeMetaVisualFactory.CreateText("VsEmblem", centerCard.transform, "VS", 44, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleCenter, exactSize: true);
        vsBadge.rectTransform.anchorMin = new Vector2(0f, 1f);
        vsBadge.rectTransform.anchorMax = new Vector2(1f, 1f);
        vsBadge.rectTransform.offsetMin = new Vector2(0f, -68f);
        vsBadge.rectTransform.offsetMax = new Vector2(0f, -12f);

        HeadToHeadBarRefs atkBar = BuildH2HBar(centerCard.transform, "ATK", -76f);
        HeadToHeadBarRefs defBar = BuildH2HBar(centerCard.transform, "DEF", -142f);
        HeadToHeadBarRefs spdBar = BuildH2HBar(centerCard.transform, "SPD", -208f);
        HeadToHeadBarRefs jmpBar = BuildH2HBar(centerCard.transform, "JMP", -274f);

        // Bottom Sleek Sports Betting Console (3 / 5 / 8 / 10 ◆ + POT + Matte Amber Play CTA)
        var desk = SpikeMetaVisualFactory.CreateFiniSlicedImage("StakeStrip", sc.bodyLayer, SpikeMetaVisualFactory.GetFiniAbsCardSprite(), Color.white, ppuMultiplier: 1.35f, raycastTarget: false);
        desk.rectTransform.anchorMin = new Vector2(0.5f, 0f);
        desk.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        desk.rectTransform.pivot = new Vector2(0.5f, 0f);
        desk.rectTransform.anchoredPosition = new Vector2(0f, 12f);
        desk.rectTransform.sizeDelta = new Vector2(1156f, 124f);

        int[] presets = { 3, 5, 8, 10 };
        var chips = new WagerChipRefs[4];
        for (int i = 0; i < 4; i++)
        {
            int amt = presets[i];
            var cBtn = SpikeMetaVisualFactory.CreateFiniTactileButton(
                $"Btn_Wager_{amt}", desk.transform,
                SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite(),
                Color.white, $"{amt} ◆", SpikeMetaVisualFactory.TextPrimary, 30, 1.55f,
                out var cBg, out var cLbl);
            var cBorder = SpikeMetaVisualFactory.CreateImage("Border", cBg.transform, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(1f, 1f, 1f, 0f), false);
            SpikeMetaVisualFactory.StretchFull(cBorder.rectTransform);
            cBg.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            cBg.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            cBg.rectTransform.pivot = new Vector2(0f, 0.5f);
            cBg.rectTransform.anchoredPosition = new Vector2(22f + i * 140f, 0f);
            cBg.rectTransform.sizeDelta = new Vector2(128f, 88f);
            NightTicketButtonFX.Attach(cBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);
            BindClickInt(cBtn, presenter.OnSelectStakeAmount, amt);
            SpikeMetaAudioController.BindButtonSfx(cBtn, MetaUiSfxKind.Tap);
            chips[i] = new WagerChipRefs { stakeAmount = amt, button = cBtn, background = cBg, border = cBorder, label = cLbl };
        }

        var potTxt = SpikeMetaVisualFactory.CreateText("PotText", desk.transform, "POT 6 ◆", 30, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.LowerCenter, exactSize: true);
        potTxt.rectTransform.anchorMin = new Vector2(0f, 0.50f);
        potTxt.rectTransform.anchorMax = new Vector2(0f, 0.92f);
        potTxt.rectTransform.offsetMin = new Vector2(588f, 0f);
        potTxt.rectTransform.offsetMax = new Vector2(818f, 0f);

        var balTxt = SpikeMetaVisualFactory.CreateText("SubHint", desk.transform, "2X REWARD", 22, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.UpperCenter, exactSize: true);
        balTxt.rectTransform.anchorMin = new Vector2(0f, 0.12f);
        balTxt.rectTransform.anchorMax = new Vector2(0f, 0.50f);
        balTxt.rectTransform.offsetMin = new Vector2(588f, 0f);
        balTxt.rectTransform.offsetMax = new Vector2(818f, 0f);

        var enterBtn = SpikeMetaVisualFactory.CreateFiniTactileButton(
            "Btn_EnterArena", desk.transform,
            SpikeMetaVisualFactory.GetFiniAmberButtonSprite(),
            Color.white, "▶  PLAY (3 ◆)", new Color32(24, 18, 10, 255), 32, 1.35f,
            out var entBg, out var entLbl);
        entBg.rectTransform.anchorMin = new Vector2(1f, 0.5f);
        entBg.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        entBg.rectTransform.pivot = new Vector2(1f, 0.5f);
        entBg.rectTransform.anchoredPosition = new Vector2(-22f, 0f);
        entBg.rectTransform.sizeDelta = new Vector2(308f, 92f);
        NightTicketButtonFX.Attach(enterBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);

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
        var row = SpikeMetaVisualFactory.CreateFiniSlicedImage($"H2H_{statLabel}", parent, SpikeMetaVisualFactory.GetFiniHudHousingSprite(), Color.white, ppuMultiplier: 1.85f, raycastTarget: false);
        row.rectTransform.anchorMin = new Vector2(0f, 1f);
        row.rectTransform.anchorMax = new Vector2(1f, 1f);
        row.rectTransform.offsetMin = new Vector2(24f, topY - 56f);
        row.rectTransform.offsetMax = new Vector2(-24f, topY);

        var lVal = SpikeMetaVisualFactory.CreateText("LeftVal", row.transform, "130", 26, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleLeft, exactSize: true);
        lVal.rectTransform.anchorMin = new Vector2(0f, 0f);
        lVal.rectTransform.anchorMax = new Vector2(0.18f, 1f);
        lVal.rectTransform.offsetMin = new Vector2(16f, 0f);
        lVal.rectTransform.offsetMax = Vector2.zero;

        var rVal = SpikeMetaVisualFactory.CreateText("RightVal", row.transform, "135", 26, FontStyle.Bold, new Color32(226, 98, 82, 255), TextAnchor.MiddleRight, exactSize: true);
        rVal.rectTransform.anchorMin = new Vector2(0.82f, 0f);
        rVal.rectTransform.anchorMax = new Vector2(1f, 1f);
        rVal.rectTransform.offsetMin = Vector2.zero;
        rVal.rectTransform.offsetMax = new Vector2(-16f, 0f);

        // Left Tug Track (0.18 .. 0.42) + Center Stat Plaque (0.42 .. 0.58) + Right Tug Track (0.58 .. 0.82) -> or unified track behind center label!
        var track = SpikeMetaVisualFactory.CreateImage("TugTrack", row.transform, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.05f, 0.06f, 0.08f, 0.92f));
        track.rectTransform.anchorMin = new Vector2(0.18f, 0.22f);
        track.rectTransform.anchorMax = new Vector2(0.82f, 0.78f);
        track.rectTransform.offsetMin = Vector2.zero;
        track.rectTransform.offsetMax = Vector2.zero;

        var lFill = SpikeMetaVisualFactory.CreateImage("LeftFill", track.transform, SpikeMetaVisualFactory.GetWhiteSprite(), SpikeMetaVisualFactory.Gold);
        lFill.rectTransform.anchorMin = Vector2.zero;
        lFill.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        lFill.rectTransform.offsetMin = Vector2.zero;
        lFill.rectTransform.offsetMax = new Vector2(-2f, 0f);

        var rFill = SpikeMetaVisualFactory.CreateImage("RightFill", track.transform, SpikeMetaVisualFactory.GetWhiteSprite(), SpikeMetaVisualFactory.CinnabarRival);
        rFill.rectTransform.anchorMin = new Vector2(0.5f, 0f);
        rFill.rectTransform.anchorMax = Vector2.one;
        rFill.rectTransform.offsetMin = new Vector2(2f, 0f);
        rFill.rectTransform.offsetMax = Vector2.zero;

        var centerBadge = SpikeMetaVisualFactory.CreateImage("CenterStatPlaque", row.transform, SpikeMetaVisualFactory.GetWhiteSprite(), new Color32(20, 23, 29, 248));
        centerBadge.rectTransform.anchorMin = new Vector2(0.41f, 0.12f);
        centerBadge.rectTransform.anchorMax = new Vector2(0.59f, 0.88f);
        centerBadge.rectTransform.offsetMin = Vector2.zero;
        centerBadge.rectTransform.offsetMax = Vector2.zero;

        var cLbl = SpikeMetaVisualFactory.CreateText("StatLbl", centerBadge.transform, statLabel, 22, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleCenter, exactSize: true);
        SpikeMetaVisualFactory.StretchFull(cLbl.rectTransform, 2f);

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

using System;
using System.Collections.Generic;
using System.IO;
using Simulation;
using Spike.UI.Meta;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Deterministic Editor + Batch CLI builder that:
///   1. Clones Assets/Resources/New Scene.unity into 4 dedicated court scenes under Assets/Scenes/
///      (leaving Assets/Resources/New Scene.unity 100% untouched):
///        - Assets/Scenes/GameplayStage.unity   — Shared PvE / PvP stage with scene-editable StageBackground + 11 stage slots
///        - Assets/Scenes/TutorialStage1.unity  — Tutorial Màn 1 with TutorialWorldGuides + 4-Layer Scene-Editable TutorialOverlayCanvas
///        - Assets/Scenes/TutorialStage2.unity  — Tutorial Màn 2 with TutorialWorldGuides + 4-Layer Scene-Editable TutorialOverlayCanvas
///        - Assets/Scenes/TutorialStage3.unity  — Tutorial Màn 3 with TutorialWorldGuides + 4-Layer Scene-Editable TutorialOverlayCanvas
///   2. Upgrades Assets/Scenes/PvECampaign.unity to 11 serialized stage tiles (4 cols x 3 rows) with persistent
///      OnSelectStageIndex(0..10) listeners and "STAGE 1/11   ·   0/33 ★" progress header.
///   3. Registers all scenes as enabled = true in EditorBuildSettings.scenes and opens TutorialStage1.unity cleanly.
/// </summary>
public static class SpikeDedicatedCourtScenesBuilder
{
    public const string SourceTemplateScenePath = "Assets/Resources/New Scene.unity";
    public const string TargetScenesFolder = "Assets/Scenes";
    public const string GameplayStageScenePath = "Assets/Scenes/GameplayStage.unity";
    public const string TutorialStage1ScenePath = "Assets/Scenes/TutorialStage1.unity";
    public const string TutorialStage2ScenePath = "Assets/Scenes/TutorialStage2.unity";
    public const string TutorialStage3ScenePath = "Assets/Scenes/TutorialStage3.unity";
    public const string PvECampaignScenePath = "Assets/Scenes/PvECampaign.unity";

    private const string ResourcesBackgroundAssetPath = "Assets/Resources/Background/volleyball-full-court-no-lines-5440x2720.png";
    private const string ArtBackgroundAssetPath = "Assets/Art/Background/volleyball-full-court-no-lines-5440x2720.png";
    private const string BackgroundResourcePath = "Background/volleyball-full-court-no-lines-5440x2720";
    private const string UrpPackageSpriteUnlitMatPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
    private const string BuiltinKnobSpritePath = "UI/Skin/Knob.psd";
    private const int DefaultCampaignStageSlotCount = 8;
    private const int TotalPvECampaignStages = 11;
    private const int PvEGridColumns = 4;
    private const int PvEGridRows = 3;

    public static readonly string[] AllGeneratedCourtScenePaths =
    {
        GameplayStageScenePath,
        TutorialStage1ScenePath,
        TutorialStage2ScenePath,
        TutorialStage3ScenePath
    };

    private readonly struct PhaseBakeSpec
    {
        public readonly string keySuffix;
        public readonly string speakerLabel;
        public readonly string dialogueBody;
        public readonly string spotlightCategory;
        public readonly string spotlightMoveTitle;
        public readonly string spotlightCommand;
        public readonly string checklistObjective;
        public readonly int requiredReps;

        public PhaseBakeSpec(
            string keySuffix,
            string speakerLabel,
            string dialogueBody,
            string spotlightCategory,
            string spotlightMoveTitle,
            string spotlightCommand,
            string checklistObjective,
            int requiredReps)
        {
            this.keySuffix = keySuffix;
            this.speakerLabel = speakerLabel;
            this.dialogueBody = dialogueBody;
            this.spotlightCategory = spotlightCategory;
            this.spotlightMoveTitle = spotlightMoveTitle;
            this.spotlightCommand = spotlightCommand;
            this.checklistObjective = checklistObjective;
            this.requiredReps = requiredReps;
        }
    }

    [MenuItem("Spike/Scenes/Create Or Refresh 3 Tutorial + 1 Gameplay Stage Scenes")]
    public static void BuildOrUpdateDedicatedCourtScenesMenu()
    {
        BuildOrUpdateDedicatedCourtScenes();
    }

    [MenuItem("Spike/Scenes/Bake Editable Court Lines Into Gameplay & Tutorial Scenes")]
    public static void BakeCourtLinesIntoExistingDedicatedScenes()
    {
        string previousActiveScenePath = SceneManager.GetActiveScene().path;
        Material urpUnlitSpriteMat = AssetDatabase.LoadAssetAtPath<Material>(UrpPackageSpriteUnlitMatPath);
        int bakedCount = 0;

        for (int i = 0; i < AllGeneratedCourtScenePaths.Length; i++)
        {
            string scenePath = AllGeneratedCourtScenePaths[i];
            if (!File.Exists(scenePath))
            {
                Debug.LogWarning("[SpikeDedicatedCourtScenesBuilder] Scene not found on disk, skipping: " + scenePath);
                continue;
            }

            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            if (BakeEditableCourtLinesIntoLoadedScene(scene, urpUnlitSpriteMat))
            {
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene, scenePath))
                {
                    throw new InvalidOperationException("[SpikeDedicatedCourtScenesBuilder] Failed to save baked court lines into: " + scenePath);
                }
                bakedCount++;
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string sceneToRestore = !string.IsNullOrEmpty(previousActiveScenePath) && File.Exists(previousActiveScenePath)
            ? previousActiveScenePath
            : (File.Exists(GameplayStageScenePath) ? GameplayStageScenePath : TutorialStage1ScenePath);
        if (File.Exists(sceneToRestore))
        {
            EditorSceneManager.OpenScene(sceneToRestore, OpenSceneMode.Single);
        }

        Debug.Log($"[SpikeDedicatedCourtScenesBuilder] PASS: Non-destructively baked scene-editable Court Lines (preserveSceneTransforms=true) into {bakedCount}/{AllGeneratedCourtScenePaths.Length} dedicated scenes (activeScene={sceneToRestore}).");
    }

    private static bool BakeEditableCourtLinesIntoLoadedScene(Scene scene, Material urpUnlitSpriteMat)
    {
        CourtLineRenderer courtLineRenderer = FindComponentInScene<CourtLineRenderer>(scene);
        if (courtLineRenderer == null)
        {
            Debug.LogWarning("[SpikeDedicatedCourtScenesBuilder] CourtLineRenderer not found in scene: " + scene.path);
            return false;
        }

        GameObject stageBgGo = null;
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i] != null &&
                (string.Equals(roots[i].name, "StageBackground", StringComparison.Ordinal) ||
                 roots[i].GetComponent<GameplayStageBackgroundController>() != null))
            {
                stageBgGo = roots[i];
                break;
            }
        }

        if (stageBgGo != null)
        {
            SpriteRenderer stageBgSr = stageBgGo.GetComponent<SpriteRenderer>();
            if (stageBgSr != null)
            {
                courtLineRenderer.ExternalStageBackgroundRenderer = stageBgSr;
            }
        }

        if (urpUnlitSpriteMat != null)
        {
            courtLineRenderer.LineMaterial = urpUnlitSpriteMat;
        }

        courtLineRenderer.RebuildDefaultCourtLinesInScene();
        courtLineRenderer.PreserveSceneTransforms = true;
        RemoveDuplicateGeneratedArenaBackgroundIfPresent(courtLineRenderer);

        Transform gen = courtLineRenderer.transform.Find("Generated");
        if (gen != null)
        {
            foreach (Transform t in gen.GetComponentsInChildren<Transform>(true))
            {
                if (t != null)
                {
                    t.gameObject.hideFlags = HideFlags.None;
                    EditorUtility.SetDirty(t.gameObject);
                }
            }
        }

        EditorUtility.SetDirty(courtLineRenderer);
        EditorUtility.SetDirty(courtLineRenderer.gameObject);
        return true;
    }

    public static void BuildDedicatedCourtScenesFromCli()
    {
        BuildOrUpdateDedicatedCourtScenes();
    }

    public static void BuildOrUpdateDedicatedCourtScenes()
    {
        if (!File.Exists(SourceTemplateScenePath))
        {
            throw new FileNotFoundException(
                "[SpikeDedicatedCourtScenesBuilder] Missing source template scene: " + SourceTemplateScenePath,
                SourceTemplateScenePath);
        }

        if (!AssetDatabase.IsValidFolder(TargetScenesFolder))
        {
            AssetDatabase.CreateFolder("Assets", "Scenes");
        }

        string previousActiveScenePath = SceneManager.GetActiveScene().path;
        Sprite defaultBgSprite = ResolveDefaultArenaBackgroundSprite();
        Material urpUnlitSpriteMat = AssetDatabase.LoadAssetAtPath<Material>(UrpPackageSpriteUnlitMatPath);

        BuildSingleDedicatedCourtScene(GameplayStageScenePath, defaultBgSprite, urpUnlitSpriteMat, isTutorial: false, tutorialStageIndex: -1);
        BuildSingleDedicatedCourtScene(TutorialStage1ScenePath, defaultBgSprite, urpUnlitSpriteMat, isTutorial: true, tutorialStageIndex: 0);
        BuildSingleDedicatedCourtScene(TutorialStage2ScenePath, defaultBgSprite, urpUnlitSpriteMat, isTutorial: true, tutorialStageIndex: 1);
        BuildSingleDedicatedCourtScene(TutorialStage3ScenePath, defaultBgSprite, urpUnlitSpriteMat, isTutorial: true, tutorialStageIndex: 2);

        UpgradePvECampaignSceneTo11Stages();

        int totalEnabledScenes = EnsureScenesRegisteredInBuildSettings();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string sceneToOpen = File.Exists(TutorialStage1ScenePath)
            ? TutorialStage1ScenePath
            : (!string.IsNullOrEmpty(previousActiveScenePath) && File.Exists(previousActiveScenePath)
                ? previousActiveScenePath
                : SourceTemplateScenePath);
        EditorSceneManager.OpenScene(sceneToOpen, OpenSceneMode.Single);

        Debug.Log(
            $"[SpikeDedicatedCourtScenesBuilder] PASS: Baked GameplayStage + TutorialStage1..3 (TutorialWorldGuides + 4-Layer Scene-Editable TutorialOverlayCanvas) " +
            $"+ upgraded PvECampaign.unity to {TotalPvECampaignStages} stages (enabledScenes={totalEnabledScenes}, activeScene={sceneToOpen}).");
    }

    private static void BuildSingleDedicatedCourtScene(
        string targetScenePath,
        Sprite defaultBgSprite,
        Material urpUnlitSpriteMat,
        bool isTutorial,
        int tutorialStageIndex)
    {
        Scene scene = EditorSceneManager.OpenScene(SourceTemplateScenePath, OpenSceneMode.Single);

        // Save copy to targetScenePath FIRST so all subsequent edits mutate only the new scene,
        // leaving Assets/Resources/New Scene.unity 100% untouched on disk!
        if (!EditorSceneManager.SaveScene(scene, targetScenePath))
        {
            throw new InvalidOperationException("[SpikeDedicatedCourtScenesBuilder] Failed to save copied scene to: " + targetScenePath);
        }

        CourtLineRenderer courtLineRenderer = FindComponentInScene<CourtLineRenderer>(scene);
        SpikeSimulationManager simManager = FindComponentInScene<SpikeSimulationManager>(scene);

        if (courtLineRenderer == null)
        {
            throw new InvalidOperationException("[SpikeDedicatedCourtScenesBuilder] CourtLineRenderer not found in " + targetScenePath);
        }
        if (simManager == null)
        {
            throw new InvalidOperationException("[SpikeDedicatedCourtScenesBuilder] SpikeSimulationManager not found in " + targetScenePath);
        }

        RemoveDuplicateGeneratedArenaBackgroundIfPresent(courtLineRenderer);

        GameObject stageBgGo = FindOrCreateRootGameObject(scene, "StageBackground");
        PlaceStageBackgroundRightAboveCourt(stageBgGo, courtLineRenderer.gameObject);

        SpriteRenderer stageBgRenderer = stageBgGo.GetComponent<SpriteRenderer>();
        if (stageBgRenderer == null)
        {
            stageBgRenderer = stageBgGo.AddComponent<SpriteRenderer>();
        }

        stageBgRenderer.sprite = defaultBgSprite;
        stageBgRenderer.color = Color.white;
        stageBgRenderer.drawMode = SpriteDrawMode.Simple;
        stageBgRenderer.maskInteraction = SpriteMaskInteraction.None;
        stageBgRenderer.sortingLayerID = 0;
        stageBgRenderer.sortingOrder = CourtLineRenderer.SortFreeZone - 10; // -210
        if (urpUnlitSpriteMat != null)
        {
            stageBgRenderer.sharedMaterial = urpUnlitSpriteMat;
        }

        stageBgGo.transform.position = new Vector3(0f, CourtLineRenderer.BackgroundBottomWorldY + CourtLineRenderer.BackgroundTargetHeightWorld * 0.5f, 0f);
        stageBgGo.transform.rotation = Quaternion.identity;
        courtLineRenderer.FitBackgroundRendererToArenaBounds(stageBgRenderer);

        courtLineRenderer.ExternalStageBackgroundRenderer = stageBgRenderer;
        courtLineRenderer.AutoFitExternalBackgroundToArena = true;
        if (urpUnlitSpriteMat != null)
        {
            courtLineRenderer.LineMaterial = urpUnlitSpriteMat;
        }
        BakeEditableCourtLinesIntoLoadedScene(scene, urpUnlitSpriteMat);
        EditorUtility.SetDirty(courtLineRenderer);

        GameplayStageBackgroundController bgController = stageBgGo.GetComponent<GameplayStageBackgroundController>();
        if (bgController == null)
        {
            bgController = stageBgGo.AddComponent<GameplayStageBackgroundController>();
        }

        var stageEntries = new GameplayStageBackgroundController.StageBackgroundEntry[DefaultCampaignStageSlotCount];
        for (int i = 0; i < DefaultCampaignStageSlotCount; i++)
        {
            stageEntries[i] = new GameplayStageBackgroundController.StageBackgroundEntry
            {
                stageOrEnvironmentKey = "stage_" + (i + 1),
                backgroundSprite = null,
                tint = Color.white
            };
        }

        bgController.ConfigureForSceneSetup(stageBgRenderer, courtLineRenderer, defaultBgSprite, stageEntries);
        bgController.AutoFitToArena48x24 = true;
        EditorUtility.SetDirty(bgController);
        EditorUtility.SetDirty(stageBgRenderer);
        EditorUtility.SetDirty(stageBgGo);

        if (isTutorial)
        {
            SpikeInteractiveTutorialDirector director = simManager.GetComponent<SpikeInteractiveTutorialDirector>();
            if (director == null)
            {
                director = simManager.gameObject.AddComponent<SpikeInteractiveTutorialDirector>();
            }
            int clampedStage = Mathf.Clamp(tutorialStageIndex, 0, SpikeInteractiveTutorialDirector.StageCount - 1);
            director.AutoStartForDedicatedTutorialScene = true;
            director.DedicatedSceneStageIndex = clampedStage;
            director.TransitionAcrossDedicatedTutorialScenes = true;

            BakeSceneEditableTutorialUi(scene, director, clampedStage, urpUnlitSpriteMat);

            EditorUtility.SetDirty(director);
            EditorUtility.SetDirty(simManager.gameObject);
        }
        else
        {
            RemoveExistingRootGameObjectIfPresent(scene, "TutorialWorldGuides");
            RemoveExistingRootGameObjectIfPresent(scene, "TutorialOverlayCanvas");
            SpikeInteractiveTutorialDirector existingDirector = simManager.GetComponent<SpikeInteractiveTutorialDirector>();
            if (existingDirector != null)
            {
                UnityEngine.Object.DestroyImmediate(existingDirector);
                EditorUtility.SetDirty(simManager.gameObject);
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene, targetScenePath))
        {
            throw new InvalidOperationException("[SpikeDedicatedCourtScenesBuilder] Failed to save finalized scene: " + targetScenePath);
        }
    }

    // =========================================================================
    // 1. BAKE TUTORIAL WORLD GUIDES + 4-LAYER SCENE-EDITABLE TUTORIAL UI
    // =========================================================================
    private static void BakeSceneEditableTutorialUi(
        Scene scene,
        SpikeInteractiveTutorialDirector director,
        int stageIndex,
        Material urpUnlitSpriteMat)
    {
        RemoveExistingRootGameObjectIfPresent(scene, "TutorialWorldGuides");
        RemoveExistingRootGameObjectIfPresent(scene, "TutorialOverlayCanvas");

        Font regularFont = SpikeMetaVisualFactory.GetFont() ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Font boldFont = SpikeMetaVisualFactory.GetBoldFont() ?? regularFont;
        Sprite builtinKnobSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>(BuiltinKnobSpritePath);

        // A. Top-Level World-Space Hollow-Line Contour + Floor Target Ring (Active in Edit Mode!)
        TutorialCourtVisualGuides worldGuides = BakeTutorialWorldGuides(scene, stageIndex, urpUnlitSpriteMat);

        // B. Top-Level 4-Layer Scene-Editable uGUI Canvas (Active in Edit Mode!)
        GameObject canvasGo = new GameObject("TutorialOverlayCanvas");
        SceneManager.MoveGameObjectToScene(canvasGo, scene);
        canvasGo.SetActive(true);

        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SpikeInteractiveTutorialDirector.TutorialCanvasSortingOrder;
        RectTransform canvasRect = (RectTransform)canvasGo.transform;

        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(
            SpikeInteractiveTutorialDirector.ReferenceWidth,
            SpikeInteractiveTutorialDirector.ReferenceHeight);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = SpikeInteractiveTutorialDirector.CanvasMatchWidthOrHeight;

        canvasGo.AddComponent<GraphicRaycaster>();

        // Pulsing touch button highlight ring (inactive in Edit Mode, driven in LateUpdate at runtime)
        GameObject highlightRingGo = new GameObject("TutorialControlHighlightRing");
        highlightRingGo.transform.SetParent(canvasRect, worldPositionStays: false);
        RectTransform highlightRingRect = highlightRingGo.AddComponent<RectTransform>();
        highlightRingRect.anchorMin = Vector2.zero;
        highlightRingRect.anchorMax = Vector2.zero;
        highlightRingRect.pivot = new Vector2(0.5f, 0.5f);
        highlightRingRect.sizeDelta = new Vector2(140f, 140f);
        Image highlightRingImage = highlightRingGo.AddComponent<Image>();
        highlightRingImage.raycastTarget = false;
        highlightRingImage.color = SpikeInteractiveTutorialDirector.GoldAccentColor;
        highlightRingGo.SetActive(false);

        PhaseBakeSpec[] phaseSpecs = GetStagePhaseSpecs(stageIndex);

        // ---------------------------------------------------------------------
        // FOLDER 1: 1_DialogueAndSpotlight_BeforePlay
        // (Phase1 BottomDialogueStrip Active in Edit Mode; SpotlightCards & Phase2..3 inactive)
        // ---------------------------------------------------------------------
        GameObject folder1Go = CreateStretchUiContainer(canvasRect, "1_DialogueAndSpotlight_BeforePlay", activeInEditMode: true);
        RectTransform folder1Rect = (RectTransform)folder1Go.transform;
        var phaseIntros = new TutorialPhaseIntroRefs[phaseSpecs.Length];
        for (int i = 0; i < phaseSpecs.Length; i++)
        {
            phaseIntros[i] = BuildSinglePhaseIntroGroup(
                folder1Rect,
                regularFont,
                boldFont,
                builtinKnobSprite,
                director,
                phaseNumber: i + 1,
                in phaseSpecs[i],
                dialogueActiveInEditMode: i == 0);
        }

        // ---------------------------------------------------------------------
        // FOLDER 2: 2_LeftObjectiveChecklist
        // (Active in Edit Mode at Left-Middle (360 x 58) with Checklist_Phase1 visible!)
        // ---------------------------------------------------------------------
        GameObject folder2Go = new GameObject("2_LeftObjectiveChecklist");
        folder2Go.transform.SetParent(canvasRect, worldPositionStays: false);
        RectTransform folder2Rect = folder2Go.AddComponent<RectTransform>();
        folder2Rect.anchorMin = new Vector2(0f, 0.58f);
        folder2Rect.anchorMax = new Vector2(0f, 0.58f);
        folder2Rect.pivot = new Vector2(0f, 0.5f);
        folder2Rect.anchoredPosition = new Vector2(24f, 0f);
        folder2Rect.sizeDelta = new Vector2(360f, 58f);

        Image checklistCardBg = folder2Go.AddComponent<Image>();
        checklistCardBg.color = new Color(0.045f, 0.058f, 0.082f, 0.88f);
        checklistCardBg.raycastTarget = false;

        CreateSolidDecorRect(
            folder2Rect,
            "LeftGoldAccentBar",
            new Vector2(0f, 0f),
            new Vector2(0f, 1f),
            new Vector2(2f, 0f),
            new Vector2(4f, 0f),
            SpikeInteractiveTutorialDirector.GoldAccentColor);

        var checklistItems = new TutorialChecklistItemRefs[phaseSpecs.Length];
        for (int i = 0; i < phaseSpecs.Length; i++)
        {
            checklistItems[i] = BuildSingleChecklistItem(
                folder2Rect,
                boldFont,
                builtinKnobSprite,
                phaseNumber: i + 1,
                in phaseSpecs[i],
                activeInEditMode: i == 0);
        }

        Button skipBtn = CreateSceneStandardButton(
            folder2Rect,
            "SkipPhaseBtn",
            boldFont,
            "Bỏ qua ▸",
            13,
            new Vector2(0f, 0f),
            new Vector2(0f, 0f),
            new Vector2(0f, 1f),
            new Vector2(0f, -6f),
            new Vector2(108f, 28f),
            new Color32(30, 40, 56, 228),
            new Color32(226, 234, 246, 255));
        UnityEventTools.AddVoidPersistentListener(skipBtn.onClick, director.SkipCurrentPhaseOrStage);
        folder2Go.SetActive(true);

        // ---------------------------------------------------------------------
        // FOLDER 3: 3_ContextualActionPrompts
        // (BottomCenterActionPill Active in Edit Mode + WorldFloatingKeyTag inactive)
        // ---------------------------------------------------------------------
        TutorialContextualPromptsRefs contextualPrompts = BuildContextualActionPromptsFolder(
            canvasRect,
            boldFont,
            stageIndex);

        // ---------------------------------------------------------------------
        // FOLDER 4: 4_MicroFeedbackToasts
        // (Inactive in Edit Mode; contains all clearly named editable child Text objects for this stage)
        // ---------------------------------------------------------------------
        GameObject folder4Go = new GameObject("4_MicroFeedbackToasts");
        folder4Go.transform.SetParent(canvasRect, worldPositionStays: false);
        RectTransform folder4Rect = folder4Go.AddComponent<RectTransform>();
        folder4Rect.anchorMin = new Vector2(0.5f, 1f);
        folder4Rect.anchorMax = new Vector2(0.5f, 1f);
        folder4Rect.pivot = new Vector2(0.5f, 1f);
        folder4Rect.anchoredPosition = new Vector2(0f, -108f);
        folder4Rect.sizeDelta = new Vector2(760f, 42f);

        Image toastBg = folder4Go.AddComponent<Image>();
        toastBg.color = SpikeInteractiveTutorialDirector.FeedbackPillBgColor;
        toastBg.raycastTarget = false;

        CreateSolidDecorRect(
            folder4Rect,
            "ToastTopAccent",
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
            new Vector2(0f, -1f),
            new Vector2(0f, 2f),
            SpikeInteractiveTutorialDirector.GoldAccentColor);

        TutorialSceneFeedbackTexts bakedFeedbacks = BuildStageFeedbackTemplates(folder4Rect, boldFont, stageIndex);
        folder4Go.SetActive(false);

        director.AssignBakedFourLayerTutorialReferences(
            worldGuides,
            canvas,
            skipBtn,
            highlightRingGo,
            highlightRingRect,
            highlightRingImage,
            phaseIntros,
            checklistItems,
            contextualPrompts,
            folder4Go,
            bakedFeedbacks);

        EditorUtility.SetDirty(worldGuides);
        EditorUtility.SetDirty(worldGuides.gameObject);
        EditorUtility.SetDirty(canvasGo);
    }

    private static TutorialCourtVisualGuides BakeTutorialWorldGuides(
        Scene scene,
        int stageIndex,
        Material urpUnlitSpriteMat)
    {
        GameObject guidesGo = new GameObject("TutorialWorldGuides");
        SceneManager.MoveGameObjectToScene(guidesGo, scene);
        guidesGo.transform.position = Vector3.zero;
        guidesGo.transform.rotation = Quaternion.identity;
        guidesGo.transform.localScale = Vector3.one;
        guidesGo.SetActive(true);

        GameObject ghostGo = new GameObject("HollowLineGhost");
        ghostGo.transform.SetParent(guidesGo.transform, worldPositionStays: false);
        SpriteRenderer ghostRenderer = ghostGo.AddComponent<SpriteRenderer>();
        ghostRenderer.sortingLayerID = 0;
        ghostRenderer.sortingOrder = TutorialCourtVisualGuides.DefaultHollowGhostSortingOrder;
        if (urpUnlitSpriteMat != null)
        {
            ghostRenderer.sharedMaterial = urpUnlitSpriteMat;
        }

        GameObject ringGo = new GameObject("FloorTargetRing");
        ringGo.transform.SetParent(guidesGo.transform, worldPositionStays: false);
        SpriteRenderer ringRenderer = ringGo.AddComponent<SpriteRenderer>();
        ringRenderer.sortingLayerID = 0;
        ringRenderer.sortingOrder = TutorialCourtVisualGuides.DefaultFloorRingSortingOrder;
        if (urpUnlitSpriteMat != null)
        {
            ringRenderer.sharedMaterial = urpUnlitSpriteMat;
        }

        SpriteRenderer playerSpriteRenderer = FindPlayerSpriteRendererInScene(scene);

        float previewSimX = stageIndex == 0 ? 940f : (stageIndex == 1 ? 1115f : 1220f);
        TutorialGhostPose previewPose = stageIndex == 0
            ? TutorialGhostPose.BumpReceive
            : (stageIndex == 1 ? TutorialGhostPose.StandReady : TutorialGhostPose.JumpTakeoff);

        TutorialCourtVisualGuides guides = guidesGo.AddComponent<TutorialCourtVisualGuides>();
        guides.ConfigureBakedRenderers(
            ghostRenderer,
            ringRenderer,
            playerSpriteRenderer,
            stageIndex,
            previewSimX,
            CourtGeometry.FloorY,
            previewPose);

        return guides;
    }

    private static SpriteRenderer FindPlayerSpriteRendererInScene(Scene scene)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i] == null) continue;
            SimulationEntityReader[] readers = roots[i].GetComponentsInChildren<SimulationEntityReader>(includeInactive: true);
            for (int r = 0; r < readers.Length; r++)
            {
                if (readers[r] != null && readers[r].EntityId == 0u && readers[r].SpriteRenderer != null)
                {
                    return readers[r].SpriteRenderer;
                }
            }
        }
        return null;
    }

    private static PhaseBakeSpec[] GetStagePhaseSpecs(int stageIndex)
    {
        if (stageIndex == 0)
        {
            return new[]
            {
                new PhaseBakeSpec(
                    "Phase1_BasicBump",
                    "HUẤN LUYỆN VIÊN • MÀN 1/3",
                    "Chào mừng ra sân! Hãy di chuyển vào khuôn viền trắng tại điểm bóng rơi và GIỮ chặt nút BUMP liên tục để đỡ bóng dựng cao.",
                    "KỸ NĂNG PHÒNG THỦ • PHA 1/3",
                    "ĐỠ BÓNG CƠ BẢN (BUMP)",
                    "Đứng vào khuôn viền trắng & GIỮ chặt nút [BUMP]",
                    "Đỡ bóng cơ bản",
                    requiredReps: 2),
                new PhaseBakeSpec(
                    "Phase2_LowStamina",
                    "HUẤN LUYỆN VIÊN • MÀN 1/3",
                    "Cẩn thận khi thể lực tụt xuống dưới 65%: tốc độ chạy giảm và đỡ BUMP trực diện rất dễ bị VỠ BÓNG văng ra ngoài biên!",
                    "QUẢN LÝ THỂ LỰC • PHA 2/3",
                    "THỂ LỰC THẤP & VỠ BÓNG",
                    "Trải nghiệm giữ [BUMP] đỡ 2 cú đập mạnh khi kiệt sức",
                    "Đỡ bóng thể lực thấp",
                    requiredReps: 2),
                new PhaseBakeSpec(
                    "Phase3_SlideSave",
                    "HUẤN LUYỆN VIÊN • MÀN 1/3",
                    "Khi cạn thể lực hoặc bóng rơi xa, hãy hướng về bóng và bấm SLIDE! Cú bay người lướt cứu bóng tốn 0 thể lực và 0% vỡ bóng.",
                    "KỸ NĂNG CỨU BÓNG • PHA 3/3",
                    "LƯỚT CỨU BÓNG XA (SLIDE)",
                    "Hướng di chuyển về khuôn viền & bấm [SLIDE] (Phím E)",
                    "Lướt Slide cứu bóng",
                    requiredReps: 2)
            };
        }

        if (stageIndex == 1)
        {
            return new[]
            {
                new PhaseBakeSpec(
                    "Phase1_SpikeLight",
                    "HUẤN LUYỆN VIÊN • MÀN 2/3",
                    "Bóng đang đặt cố định trước mặt. Hãy giữ nút SPIKE (0.22s) rồi kéo sang LIGHT để thử quỹ đạo bỏ nhỏ rơi sát ngay sau lưới!",
                    "QUỸ ĐẠO TẤN CÔNG • PHA 1/3",
                    "BỎ NHỎ — SPIKE LIGHT",
                    "Giữ-kéo [SPIKE] sang LIGHT (Phím Z) -> Vào khuôn -> Đánh bóng",
                    "Bỏ nhỏ Spike Light",
                    requiredReps: 1),
                new PhaseBakeSpec(
                    "Phase2_SpikeMedium",
                    "HUẤN LUYỆN VIÊN • MÀN 2/3",
                    "Tiếp theo là đòn tấn công chủ lực: chuyển sang SPIKE MEDIUM để tạo quỹ đạo cân bằng bay sâu ổn định về cuối sân đối phương!",
                    "QUỸ ĐẠO TẤN CÔNG • PHA 2/3",
                    "CHỦ LỰC — SPIKE MEDIUM",
                    "Giữ-kéo [SPIKE] sang MED (Phím X) -> Vào khuôn -> Đánh bóng",
                    "Đập Spike Medium",
                    requiredReps: 1),
                new PhaseBakeSpec(
                    "Phase3_SpikeStrong",
                    "HUẤN LUYỆN VIÊN • MÀN 2/3",
                    "Cuối cùng là lực đập cực đại: chuyển sang SPIKE STRONG để xem quỹ đạo thẳng căng, tốc độ sấm sét cắm gắt xuống sàn!",
                    "QUỸ ĐẠO TẤN CÔNG • PHA 3/3",
                    "UY LỰC — SPIKE STRONG",
                    "Giữ-kéo [SPIKE] sang STRONG (Phím C) -> Vào khuôn -> Đánh bóng",
                    "Đập cắm Spike Strong",
                    requiredReps: 1)
            };
        }

        return new[]
        {
            new PhaseBakeSpec(
                "Phase1_NetJumpSpike",
                "HUẤN LUYỆN VIÊN • MÀN 3/3",
                "Bóng được treo trên cao sát lưới. Hãy bước vào vòng tròn dậm nhảy, bấm JUMP lên đỉnh (>=80%) rồi bấm SPIKE đập cắm qua lưới!",
                "TẤN CÔNG TRÊN KHÔNG • PHA 1/2",
                "NHẢY ĐẬP SÁT LƯỚI (JUMP + SPIKE)",
                "Vào vòng sàn -> [JUMP] lên khuôn trên không -> [SPIKE!]",
                "Nhảy đập trên lưới",
                requiredReps: 3),
            new PhaseBakeSpec(
                "Phase2_SweetSpotSets",
                "HUẤN LUYỆN VIÊN • MÀN 3/3",
                "Bây giờ chuyền hai sẽ tung 5 quả từ phía sau! Hãy chạy vào vòng tròn dậm nhảy trước, bấm JUMP theo nhịp vòng thu nhỏ rồi SPIKE ở điểm ngọt!",
                "PHỐI HỢP ĐIỂM NGỌT • PHA 2/2",
                "ĐẬP BÓNG ĐIỂM NGỌT (5 ĐƯỜNG CHUYỀN)",
                "Chạy vào vòng sàn -> [JUMP] đúng nhịp -> [SPIKE!] tâm vòng vàng",
                "Đập bóng điểm ngọt",
                requiredReps: 5)
        };
    }

    private static TutorialPhaseIntroRefs BuildSinglePhaseIntroGroup(
        RectTransform folderParent,
        Font regularFont,
        Font boldFont,
        Sprite knobSprite,
        SpikeInteractiveTutorialDirector director,
        int phaseNumber,
        in PhaseBakeSpec spec,
        bool dialogueActiveInEditMode)
    {
        // 1. Soft Bottom 24% Dialogue Strip (does NOT black out upper court!)
        GameObject dialogueGo = new GameObject($"Phase{phaseNumber}_BottomDialogueStrip_{spec.keySuffix}");
        dialogueGo.transform.SetParent(folderParent, worldPositionStays: false);
        RectTransform dialogueRect = dialogueGo.AddComponent<RectTransform>();
        dialogueRect.anchorMin = new Vector2(0f, 0f);
        dialogueRect.anchorMax = new Vector2(1f, 0.24f);
        dialogueRect.offsetMin = Vector2.zero;
        dialogueRect.offsetMax = Vector2.zero;

        Image stripBg = dialogueGo.AddComponent<Image>();
        stripBg.color = new Color(0.032f, 0.044f, 0.068f, 0.88f);
        stripBg.raycastTarget = true;

        CreateSolidDecorRect(
            dialogueRect,
            "GoldTopDivider",
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
            new Vector2(0f, -1.5f),
            new Vector2(0f, 3f),
            SpikeInteractiveTutorialDirector.GoldAccentColor);

        Text speakerTxt = CreateSceneText(
            dialogueRect,
            "SpeakerText",
            boldFont,
            spec.speakerLabel,
            15,
            FontStyle.Bold,
            TextAnchor.MiddleLeft,
            SpikeInteractiveTutorialDirector.GoldAccentColor,
            new Vector2(0.08f, 1f),
            new Vector2(0.80f, 1f),
            new Vector2(0f, 1f),
            new Vector2(0f, -20f),
            new Vector2(0f, 28f));

        Text bodyTxt = CreateSceneText(
            dialogueRect,
            "DialogueBodyText",
            regularFont,
            spec.dialogueBody,
            21,
            FontStyle.Normal,
            TextAnchor.UpperLeft,
            new Color32(244, 247, 252, 255),
            new Vector2(0.08f, 0.16f),
            new Vector2(0.79f, 0.74f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            Vector2.zero);

        Button advanceBtn = CreateSceneStandardButton(
            dialogueRect,
            "AdvanceDialogueBtn",
            boldFont,
            "Tiếp tục ▸",
            17,
            new Vector2(0.93f, 0.34f),
            new Vector2(0.93f, 0.34f),
            new Vector2(1f, 0.5f),
            Vector2.zero,
            new Vector2(176f, 48f),
            SpikeInteractiveTutorialDirector.GoldAccentColor,
            new Color32(18, 22, 28, 255));
        UnityEventTools.AddVoidPersistentListener(advanceBtn.onClick, director.AdvancePrePhaseDialogueToSpotlight);
        dialogueGo.SetActive(dialogueActiveInEditMode);

        // 2. Centered 86% Dim Spotlight Card (2.0s auto-countdown -> disappears completely!)
        GameObject spotlightGo = new GameObject($"Phase{phaseNumber}_SpotlightCard_{spec.keySuffix}");
        spotlightGo.transform.SetParent(folderParent, worldPositionStays: false);
        RectTransform spotlightRect = spotlightGo.AddComponent<RectTransform>();
        spotlightRect.anchorMin = Vector2.zero;
        spotlightRect.anchorMax = Vector2.one;
        spotlightRect.offsetMin = Vector2.zero;
        spotlightRect.offsetMax = Vector2.zero;

        Image dimBackdrop = spotlightGo.AddComponent<Image>();
        dimBackdrop.color = new Color(0.018f, 0.024f, 0.038f, 0.86f);
        dimBackdrop.raycastTarget = true;

        GameObject cardGo = new GameObject("SpotlightCenterCard");
        cardGo.transform.SetParent(spotlightRect, worldPositionStays: false);
        RectTransform cardRect = cardGo.AddComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.anchoredPosition = new Vector2(0f, 12f);
        cardRect.sizeDelta = new Vector2(720f, 292f);

        Image cardBg = cardGo.AddComponent<Image>();
        cardBg.color = new Color(0.048f, 0.064f, 0.094f, 0.96f);
        cardBg.raycastTarget = false;

        CreateSolidDecorRect(
            cardRect,
            "SpotlightGoldTop",
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
            new Vector2(0f, -2f),
            new Vector2(0f, 4f),
            SpikeInteractiveTutorialDirector.GoldAccentColor);

        Text categoryTxt = CreateSceneText(
            cardRect,
            "CategoryText",
            boldFont,
            spec.spotlightCategory,
            15,
            FontStyle.Bold,
            TextAnchor.MiddleCenter,
            SpikeInteractiveTutorialDirector.CyanFeedbackColor,
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0f, -24f),
            new Vector2(-48f, 26f));

        Text moveTitleTxt = CreateSceneText(
            cardRect,
            "MoveTitleText",
            boldFont,
            spec.spotlightMoveTitle,
            30,
            FontStyle.Bold,
            TextAnchor.MiddleCenter,
            SpikeInteractiveTutorialDirector.GoldAccentColor,
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0f, -62f),
            new Vector2(-48f, 48f));

        Text commandTxt = CreateSceneText(
            cardRect,
            "CommandText",
            boldFont,
            spec.spotlightCommand,
            20,
            FontStyle.Normal,
            TextAnchor.MiddleCenter,
            new Color32(238, 244, 252, 255),
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0f, -124f),
            new Vector2(-56f, 42f));

        // Radial 2.0s Countdown Badge
        GameObject ringHolderGo = new GameObject("CountdownBadge");
        ringHolderGo.transform.SetParent(cardRect, worldPositionStays: false);
        RectTransform ringHolderRect = ringHolderGo.AddComponent<RectTransform>();
        ringHolderRect.anchorMin = new Vector2(0.5f, 0f);
        ringHolderRect.anchorMax = new Vector2(0.5f, 0f);
        ringHolderRect.pivot = new Vector2(0.5f, 0f);
        ringHolderRect.anchoredPosition = new Vector2(-88f, 24f);
        ringHolderRect.sizeDelta = new Vector2(54f, 54f);

        Image ringTrackBg = ringHolderGo.AddComponent<Image>();
        ringTrackBg.sprite = knobSprite;
        ringTrackBg.color = new Color32(24, 32, 46, 235);
        ringTrackBg.raycastTarget = false;

        GameObject ringFillGo = new GameObject("CountdownRingFill");
        ringFillGo.transform.SetParent(ringHolderRect, worldPositionStays: false);
        RectTransform ringFillRect = ringFillGo.AddComponent<RectTransform>();
        ringFillRect.anchorMin = Vector2.zero;
        ringFillRect.anchorMax = Vector2.one;
        ringFillRect.offsetMin = Vector2.zero;
        ringFillRect.offsetMax = Vector2.zero;

        Image ringFillImg = ringFillGo.AddComponent<Image>();
        ringFillImg.sprite = knobSprite;
        ringFillImg.color = SpikeInteractiveTutorialDirector.GoldAccentColor;
        ringFillImg.type = knobSprite != null ? Image.Type.Filled : Image.Type.Simple;
        ringFillImg.fillMethod = Image.FillMethod.Radial360;
        ringFillImg.fillOrigin = (int)Image.Origin360.Top;
        ringFillImg.fillClockwise = true;
        ringFillImg.fillAmount = 1f;
        ringFillImg.raycastTarget = false;

        Text countdownNumTxt = CreateSceneText(
            ringHolderRect,
            "CountdownNumberText",
            boldFont,
            "2",
            20,
            FontStyle.Bold,
            TextAnchor.MiddleCenter,
            new Color32(18, 22, 28, 255),
            Vector2.zero,
            Vector2.one,
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            Vector2.zero);

        Button skipSpotlightBtn = CreateSceneStandardButton(
            cardRect,
            "SkipSpotlightBtn",
            boldFont,
            "Vào tập ngay ▸",
            16,
            new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f),
            new Vector2(0f, 0f),
            new Vector2(-18f, 29f),
            new Vector2(168f, 44f),
            new Color32(36, 48, 66, 245),
            new Color32(238, 244, 252, 255));
        UnityEventTools.AddVoidPersistentListener(skipSpotlightBtn.onClick, director.SkipPrePhaseSpotlightImmediate);

        spotlightGo.SetActive(false);

        return new TutorialPhaseIntroRefs
        {
            dialogueRoot = dialogueGo,
            speakerText = speakerTxt,
            dialogueBodyText = bodyTxt,
            advanceDialogueBtn = advanceBtn,
            spotlightRoot = spotlightGo,
            categoryText = categoryTxt,
            moveTitleText = moveTitleTxt,
            commandText = commandTxt,
            countdownRingFill = ringFillImg,
            countdownNumberText = countdownNumTxt,
            skipSpotlightBtn = skipSpotlightBtn
        };
    }

    private static TutorialChecklistItemRefs BuildSingleChecklistItem(
        RectTransform parent,
        Font boldFont,
        Sprite knobSprite,
        int phaseNumber,
        in PhaseBakeSpec spec,
        bool activeInEditMode)
    {
        GameObject itemGo = new GameObject($"Checklist_Phase{phaseNumber}_{spec.keySuffix}");
        itemGo.transform.SetParent(parent, worldPositionStays: false);
        RectTransform itemRect = itemGo.AddComponent<RectTransform>();
        itemRect.anchorMin = Vector2.zero;
        itemRect.anchorMax = Vector2.one;
        itemRect.offsetMin = new Vector2(12f, 0f);
        itemRect.offsetMax = new Vector2(-12f, 0f);

        GameObject iconGo = new GameObject("StatusIconBg");
        iconGo.transform.SetParent(itemRect, worldPositionStays: false);
        RectTransform iconRect = iconGo.AddComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0f, 0.5f);
        iconRect.anchorMax = new Vector2(0f, 0.5f);
        iconRect.pivot = new Vector2(0f, 0.5f);
        iconRect.anchoredPosition = new Vector2(2f, 0f);
        iconRect.sizeDelta = new Vector2(28f, 28f);

        Image iconBg = iconGo.AddComponent<Image>();
        iconBg.sprite = knobSprite;
        iconBg.color = new Color32(32, 42, 58, 235);
        iconBg.raycastTarget = false;

        Text iconTxt = CreateSceneText(
            iconRect,
            "StatusIconText",
            boldFont,
            "○",
            16,
            FontStyle.Bold,
            TextAnchor.MiddleCenter,
            new Color32(204, 216, 232, 255),
            Vector2.zero,
            Vector2.one,
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            Vector2.zero);

        Text objectiveTxt = CreateSceneText(
            itemRect,
            "ObjectiveText",
            boldFont,
            spec.checklistObjective,
            17,
            FontStyle.Bold,
            TextAnchor.MiddleLeft,
            new Color32(242, 246, 252, 255),
            new Vector2(0f, 0f),
            new Vector2(1f, 1f),
            new Vector2(0f, 0.5f),
            Vector2.zero,
            Vector2.zero);
        objectiveTxt.rectTransform.offsetMin = new Vector2(38f, 0f);
        objectiveTxt.rectTransform.offsetMax = new Vector2(-72f, 0f);

        Text counterTxt = CreateSceneText(
            itemRect,
            "CounterText",
            boldFont,
            $"(0 / {spec.requiredReps})",
            17,
            FontStyle.Bold,
            TextAnchor.MiddleRight,
            SpikeInteractiveTutorialDirector.GoldAccentColor,
            new Vector2(1f, 0f),
            new Vector2(1f, 1f),
            new Vector2(1f, 0.5f),
            Vector2.zero,
            new Vector2(70f, 0f));

        itemGo.SetActive(activeInEditMode);

        return new TutorialChecklistItemRefs
        {
            itemRoot = itemGo,
            statusIconBg = iconBg,
            statusIconText = iconTxt,
            objectiveText = objectiveTxt,
            counterText = counterTxt
        };
    }

    private static TutorialContextualPromptsRefs BuildContextualActionPromptsFolder(
        RectTransform canvasRect,
        Font boldFont,
        int stageIndex)
    {
        GameObject folder3Go = CreateStretchUiContainer(canvasRect, "3_ContextualActionPrompts", activeInEditMode: true);
        RectTransform folder3Rect = (RectTransform)folder3Go.transform;

        // 1. Bottom-Center Action Pill (Active in Edit Mode!)
        GameObject pillGo = new GameObject("BottomCenterActionPill");
        pillGo.transform.SetParent(folder3Rect, worldPositionStays: false);
        RectTransform pillRect = pillGo.AddComponent<RectTransform>();
        pillRect.anchorMin = new Vector2(0.5f, 0f);
        pillRect.anchorMax = new Vector2(0.5f, 0f);
        pillRect.pivot = new Vector2(0.5f, 0f);
        pillRect.anchoredPosition = new Vector2(0f, 22f);
        pillRect.sizeDelta = new Vector2(340f, 48f);

        Image pillBg = pillGo.AddComponent<Image>();
        pillBg.color = new Color(0.045f, 0.058f, 0.084f, 0.90f);
        pillBg.raycastTarget = false;

        CreateSolidDecorRect(
            pillRect,
            "PillBottomGoldLine",
            new Vector2(0f, 0f),
            new Vector2(1f, 0f),
            new Vector2(0f, 1.5f),
            new Vector2(0f, 3f),
            SpikeInteractiveTutorialDirector.GoldAccentColor);

        bool selectSpikeDefaultActive = stageIndex == 1;
        GameObject promptMoveGo = CreateTogglePromptChild(
            pillRect,
            "Prompt_MoveToFrame",
            boldFont,
            "[← / →] Vào khuôn viền",
            18,
            new Color32(244, 247, 252, 255),
            activeInEditMode: !selectSpikeDefaultActive);
        GameObject promptBumpGo = CreateTogglePromptChild(
            pillRect,
            "Prompt_HoldBump",
            boldFont,
            "[BUMP] Giữ đỡ bóng",
            18,
            SpikeInteractiveTutorialDirector.EmeraldSuccessColor,
            activeInEditMode: false);
        GameObject promptSlideGo = CreateTogglePromptChild(
            pillRect,
            "Prompt_PressSlide",
            boldFont,
            "[SLIDE] Lướt cứu bóng",
            18,
            SpikeInteractiveTutorialDirector.CyanFeedbackColor,
            activeInEditMode: false);
        GameObject promptSelectSpikeGo = CreateTogglePromptChild(
            pillRect,
            "Prompt_SelectSpikeMode",
            boldFont,
            "Giữ-kéo [SPIKE] chọn lực",
            18,
            SpikeInteractiveTutorialDirector.GoldAccentColor,
            activeInEditMode: selectSpikeDefaultActive);
        GameObject promptJumpGo = CreateTogglePromptChild(
            pillRect,
            "Prompt_PressJump",
            boldFont,
            "[JUMP] Bật nhảy",
            18,
            SpikeInteractiveTutorialDirector.GoldAccentColor,
            activeInEditMode: false);
        GameObject promptSpikeGo = CreateTogglePromptChild(
            pillRect,
            "Prompt_PressSpike",
            boldFont,
            "[SPIKE] Đập bóng!",
            19,
            SpikeInteractiveTutorialDirector.GoldAccentColor,
            activeInEditMode: false);

        pillGo.SetActive(true);

        // 2. World Floating Key Tag (Inactive in Edit Mode; tracks Ball or HollowLineGhost in LateUpdate)
        GameObject worldTagGo = new GameObject("WorldFloatingKeyTag");
        worldTagGo.transform.SetParent(folder3Rect, worldPositionStays: false);
        RectTransform worldTagRect = worldTagGo.AddComponent<RectTransform>();
        worldTagRect.anchorMin = Vector2.zero;
        worldTagRect.anchorMax = Vector2.zero;
        worldTagRect.pivot = new Vector2(0.5f, 0.5f);
        worldTagRect.anchoredPosition = new Vector2(960f, 540f);
        worldTagRect.sizeDelta = new Vector2(124f, 38f);

        Image tagBg = worldTagGo.AddComponent<Image>();
        tagBg.color = new Color(0.052f, 0.068f, 0.098f, 0.94f);
        tagBg.raycastTarget = false;

        CreateSolidDecorRect(
            worldTagRect,
            "TagGoldTop",
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
            new Vector2(0f, -1f),
            new Vector2(0f, 2f),
            SpikeInteractiveTutorialDirector.GoldAccentColor);

        GameObject tagBumpGo = CreateTogglePromptChild(
            worldTagRect,
            "Tag_Bump",
            boldFont,
            "BUMP",
            17,
            SpikeInteractiveTutorialDirector.EmeraldSuccessColor,
            activeInEditMode: true);
        GameObject tagSlideGo = CreateTogglePromptChild(
            worldTagRect,
            "Tag_Slide",
            boldFont,
            "SLIDE",
            17,
            SpikeInteractiveTutorialDirector.CyanFeedbackColor,
            activeInEditMode: false);
        GameObject tagJumpGo = CreateTogglePromptChild(
            worldTagRect,
            "Tag_Jump",
            boldFont,
            "JUMP",
            17,
            SpikeInteractiveTutorialDirector.GoldAccentColor,
            activeInEditMode: false);
        GameObject tagSpikeGo = CreateTogglePromptChild(
            worldTagRect,
            "Tag_Spike",
            boldFont,
            "SPIKE!",
            18,
            SpikeInteractiveTutorialDirector.GoldAccentColor,
            activeInEditMode: false);

        worldTagGo.SetActive(false);

        return new TutorialContextualPromptsRefs
        {
            bottomActionPillRoot = pillGo,
            promptMoveToFrameGo = promptMoveGo,
            promptHoldBumpGo = promptBumpGo,
            promptPressSlideGo = promptSlideGo,
            promptSelectSpikeModeGo = promptSelectSpikeGo,
            promptPressJumpGo = promptJumpGo,
            promptPressSpikeGo = promptSpikeGo,
            worldTagRoot = worldTagRect,
            tagBumpGo = tagBumpGo,
            tagSlideGo = tagSlideGo,
            tagJumpGo = tagJumpGo,
            tagSpikeGo = tagSpikeGo
        };
    }

    private static GameObject CreateTogglePromptChild(
        RectTransform parent,
        string objectName,
        Font font,
        string defaultLabel,
        int fontSize,
        Color textColor,
        bool activeInEditMode)
    {
        Text txt = CreateSceneText(
            parent,
            objectName,
            font,
            defaultLabel,
            fontSize,
            FontStyle.Bold,
            TextAnchor.MiddleCenter,
            textColor,
            Vector2.zero,
            Vector2.one,
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(-16f, 0f));
        txt.gameObject.SetActive(activeInEditMode);
        return txt.gameObject;
    }

    private static TutorialSceneFeedbackTexts BuildStageFeedbackTemplates(
        RectTransform container,
        Font font,
        int stageIndex)
    {
        var refs = new TutorialSceneFeedbackTexts();

        if (stageIndex == 0)
        {
            refs.cleanBumpText = CreateFeedbackTemplateNode(
                container,
                "Toast_CleanBump",
                font,
                "✓ Đỡ bóng chuẩn xác! Bóng dựng cao ổn định.",
                SpikeInteractiveTutorialDirector.EmeraldSuccessColor);
            refs.holdBumpTipText = CreateFeedbackTemplateNode(
                container,
                "Toast_HoldBumpTip",
                font,
                SpikeInteractiveTutorialDirector.FeedbackStage0HoldBumpTip,
                SpikeInteractiveTutorialDirector.GoldAccentColor);
            refs.missedFloorText = CreateFeedbackTemplateNode(
                container,
                "Toast_MissedFloor",
                font,
                "Bóng chạm sàn — hãy đứng vào khuôn viền & giữ BUMP nhé!",
                SpikeInteractiveTutorialDirector.AmberWarningColor);
            refs.lowStaminaShankText = CreateFeedbackTemplateNode(
                container,
                "Toast_LowStaminaShank",
                font,
                "⚡ Bóng vỡ văng biên do thể lực thấp (<65%)!",
                SpikeInteractiveTutorialDirector.AmberWarningColor);
            refs.lowStaminaHeldText = CreateFeedbackTemplateNode(
                container,
                "Toast_LowStaminaHeld",
                font,
                "Đỡ được nhưng thể lực thấp rất dễ vỡ bóng!",
                SpikeInteractiveTutorialDirector.CyanFeedbackColor);
            refs.slideSuccessText = CreateFeedbackTemplateNode(
                container,
                "Toast_SlideSuccess",
                font,
                "✓ SLIDE cứu bóng chuẩn xác! Tốn 0 thể lực, 0% vỡ bóng.",
                SpikeInteractiveTutorialDirector.EmeraldSuccessColor);
            refs.needSlideText = CreateFeedbackTemplateNode(
                container,
                "Toast_NeedSlide",
                font,
                "Hãy hướng về bóng & bấm [SLIDE] để bay người cứu bóng!",
                SpikeInteractiveTutorialDirector.AmberWarningColor);
        }
        else if (stageIndex == 1)
        {
            refs.spikeLightSuccessText = CreateFeedbackTemplateNode(
                container,
                "Toast_SpikeLightSuccess",
                font,
                "✓ SPIKE LIGHT: Quỹ đạo bỏ nhỏ rơi sát ngay sau lưới!",
                SpikeInteractiveTutorialDirector.EmeraldSuccessColor);
            refs.spikeMediumSuccessText = CreateFeedbackTemplateNode(
                container,
                "Toast_SpikeMediumSuccess",
                font,
                "✓ SPIKE MEDIUM: Quỹ đạo chủ lực bay sâu cuối sân!",
                SpikeInteractiveTutorialDirector.EmeraldSuccessColor);
            refs.spikeStrongSuccessText = CreateFeedbackTemplateNode(
                container,
                "Toast_SpikeStrongSuccess",
                font,
                "✓ SPIKE STRONG: Quỹ đạo thẳng căng cắm gắt uy lực!",
                SpikeInteractiveTutorialDirector.EmeraldSuccessColor);
            refs.retryLightText = CreateFeedbackTemplateNode(
                container,
                "Toast_RetryLight",
                font,
                "Hãy giữ-kéo nút SPIKE sang LIGHT (hoặc phím Z) rồi đánh lại nhé!",
                SpikeInteractiveTutorialDirector.AmberWarningColor);
            refs.retryMediumText = CreateFeedbackTemplateNode(
                container,
                "Toast_RetryMedium",
                font,
                "Hãy giữ-kéo nút SPIKE sang MED (hoặc phím X) rồi đánh lại nhé!",
                SpikeInteractiveTutorialDirector.AmberWarningColor);
            refs.retryStrongText = CreateFeedbackTemplateNode(
                container,
                "Toast_RetryStrong",
                font,
                "Hãy giữ-kéo nút SPIKE sang STRONG (hoặc phím C) rồi đánh lại nhé!",
                SpikeInteractiveTutorialDirector.AmberWarningColor);
        }
        else
        {
            refs.netSmashSuccessText = CreateFeedbackTemplateNode(
                container,
                "Toast_NetSmashSuccess",
                font,
                "✓ Nhảy đập trên đỉnh qua lưới chuẩn xác!",
                SpikeInteractiveTutorialDirector.EmeraldSuccessColor);
            refs.needJumpSpikeText = CreateFeedbackTemplateNode(
                container,
                "Toast_NeedJumpSpike",
                font,
                "Hãy bấm [JUMP] lên >=80% đỉnh nhảy rồi bấm [SPIKE]!",
                SpikeInteractiveTutorialDirector.AmberWarningColor);
            refs.hitNetRetryText = CreateFeedbackTemplateNode(
                container,
                "Toast_HitNetRetry",
                font,
                "Bóng vướng lưới — đứng đúng khuôn viền, nhảy cao rồi đập nhé!",
                SpikeInteractiveTutorialDirector.AmberWarningColor);
            refs.sweetSpotSuccessText = CreateFeedbackTemplateNode(
                container,
                "Toast_SweetSpotSuccess",
                font,
                "✓ Đập Điểm Ngọt qua lưới tuyệt đẹp!",
                SpikeInteractiveTutorialDirector.EmeraldSuccessColor);
            refs.sweetSpotRetryText = CreateFeedbackTemplateNode(
                container,
                "Toast_SweetSpotRetry",
                font,
                "Chạy vào vòng tròn sàn -> [JUMP] đúng nhịp -> [SPIKE] tâm vòng vàng!",
                SpikeInteractiveTutorialDirector.AmberWarningColor);
        }

        return refs;
    }

    private static Text CreateFeedbackTemplateNode(
        RectTransform parent,
        string objectName,
        Font font,
        string defaultValue,
        Color color)
    {
        Text txt = CreateSceneText(
            parent,
            objectName,
            font,
            defaultValue,
            16,
            FontStyle.Bold,
            TextAnchor.MiddleCenter,
            color,
            Vector2.zero,
            Vector2.one,
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(-24f, 0f));
        txt.gameObject.SetActive(false);
        return txt;
    }

    private static GameObject CreateStretchUiContainer(RectTransform parent, string name, bool activeInEditMode)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, worldPositionStays: false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        go.SetActive(activeInEditMode);
        return go;
    }

    // =========================================================================
    // 2. UPGRADE Assets/Scenes/PvECampaign.unity TO 11 STAGES (4x3 GRID)
    // =========================================================================
    public static void UpgradePvECampaignSceneTo11Stages()
    {
        if (!File.Exists(PvECampaignScenePath))
        {
            Debug.LogWarning("[SpikeDedicatedCourtScenesBuilder] PvECampaign.unity not found at " + PvECampaignScenePath);
            return;
        }

        Scene pveScene = EditorSceneManager.OpenScene(PvECampaignScenePath, OpenSceneMode.Single);
        PvECampaignScenePresenter presenter = FindComponentInScene<PvECampaignScenePresenter>(pveScene);
        if (presenter == null)
        {
            Debug.LogWarning("[SpikeDedicatedCourtScenesBuilder] PvECampaignScenePresenter not found in " + PvECampaignScenePath);
            return;
        }

        CampaignStageTileRefs[] currentTiles = presenter.StageTiles ?? Array.Empty<CampaignStageTileRefs>();
        if (currentTiles.Length == 0 || currentTiles[0].button == null)
        {
            Debug.LogWarning("[SpikeDedicatedCourtScenesBuilder] PvECampaignScenePresenter has no template stage tiles.");
            return;
        }

        CampaignStageTileRefs templateTile = default;
        int validExistingCount = 0;
        for (int i = 0; i < currentTiles.Length; i++)
        {
            if (currentTiles[i].button != null)
            {
                templateTile = currentTiles[i];
                validExistingCount = i + 1;
            }
        }

        RectTransform gridParent = templateTile.button.transform.parent as RectTransform;
        if (gridParent == null)
        {
            Debug.LogWarning("[SpikeDedicatedCourtScenesBuilder] StageGridPanel parent RectTransform missing in PvECampaign.unity.");
            return;
        }

        // Preserve original 4-column horizontal geometry and outer vertical bounds before re-laying out 4x3
        var colAnchorsMinX = new float[PvEGridColumns];
        var colAnchorsMaxX = new float[PvEGridColumns];
        var colOffsetsMinX = new float[PvEGridColumns];
        var colOffsetsMaxX = new float[PvEGridColumns];
        const float colStep = 1f / PvEGridColumns;

        for (int c = 0; c < PvEGridColumns; c++)
        {
            RectTransform colSample = (c < currentTiles.Length && currentTiles[c].button != null)
                ? currentTiles[c].button.transform as RectTransform
                : null;

            if (colSample != null && Mathf.Abs(colSample.anchorMax.x - colSample.anchorMin.x) > 0.02f)
            {
                colAnchorsMinX[c] = colSample.anchorMin.x;
                colAnchorsMaxX[c] = colSample.anchorMax.x;
                colOffsetsMinX[c] = colSample.offsetMin.x;
                colOffsetsMaxX[c] = colSample.offsetMax.x;
            }
            else
            {
                colAnchorsMinX[c] = c * colStep + (c == 0 ? 0f : 0.008f);
                colAnchorsMaxX[c] = (c + 1) * colStep - (c == PvEGridColumns - 1 ? 0f : 0.008f);
                colOffsetsMinX[c] = 0f;
                colOffsetsMaxX[c] = 0f;
            }
        }

        RectTransform firstTileRt = currentTiles[0].button.transform as RectTransform;
        int bottomSampleIndex = Mathf.Clamp(validExistingCount - 1, 0, currentTiles.Length - 1);
        RectTransform lastTileRt = currentTiles[bottomSampleIndex].button != null
            ? currentTiles[bottomSampleIndex].button.transform as RectTransform
            : firstTileRt;

        float outerMaxY = (firstTileRt != null && firstTileRt.anchorMax.y > 0.5f) ? firstTileRt.anchorMax.y : 1f;
        float outerMinY = (lastTileRt != null && lastTileRt.anchorMin.y < outerMaxY - 0.1f) ? lastTileRt.anchorMin.y : 0f;
        if (outerMaxY - outerMinY < 0.5f)
        {
            outerMinY = 0f;
            outerMaxY = 1f;
        }

        // Remove any orphaned extra stage cell children not referenced in currentTiles[0..validExistingCount-1]
        var keptButtons = new HashSet<GameObject>();
        int copyCount = Mathf.Min(TotalPvECampaignStages, currentTiles.Length);
        for (int i = 0; i < copyCount; i++)
        {
            if (currentTiles[i].button != null)
            {
                keptButtons.Add(currentTiles[i].button.gameObject);
            }
        }
        for (int c = gridParent.childCount - 1; c >= 0; c--)
        {
            GameObject childGo = gridParent.GetChild(c).gameObject;
            if (!keptButtons.Contains(childGo) &&
                (childGo.name.StartsWith("StageCell_", StringComparison.OrdinalIgnoreCase) ||
                 childGo.name.StartsWith("StageTile_", StringComparison.OrdinalIgnoreCase)))
            {
                UnityEngine.Object.DestroyImmediate(childGo);
            }
        }

        var finalTiles = new CampaignStageTileRefs[TotalPvECampaignStages];
        for (int i = 0; i < TotalPvECampaignStages; i++)
        {
            if (i < currentTiles.Length && currentTiles[i].button != null)
            {
                finalTiles[i] = currentTiles[i];
                finalTiles[i].button.gameObject.name = $"StageCell_{i + 1:00}";
            }
            else
            {
                GameObject cloneGo = UnityEngine.Object.Instantiate(templateTile.button.gameObject, gridParent, false);
                cloneGo.name = $"StageCell_{i + 1:00}";
                cloneGo.SetActive(true);
                finalTiles[i] = MapClonedCampaignTile(in templateTile, templateTile.button.transform, cloneGo.transform);
            }
        }

        // Position all 11 tiles in a clean 4x3 grid & bind persistent OnSelectStageIndex(i) listeners
        GridLayoutGroup gridLayout = gridParent.GetComponent<GridLayoutGroup>();
        const float verticalRowGapAnchor = 0.024f;
        float rowHeightAnchor = (outerMaxY - outerMinY - verticalRowGapAnchor * (PvEGridRows - 1)) / PvEGridRows;

        for (int i = 0; i < TotalPvECampaignStages; i++)
        {
            CampaignStageTileRefs tile = finalTiles[i];
            if (tile.button == null) continue;

            tile.button.transform.SetSiblingIndex(i);

            if (gridLayout == null)
            {
                RectTransform rt = tile.button.transform as RectTransform;
                if (rt != null)
                {
                    int col = i % PvEGridColumns;
                    int row = i / PvEGridColumns;
                    float rowTop = outerMaxY - row * (rowHeightAnchor + verticalRowGapAnchor);
                    float rowBottom = rowTop - rowHeightAnchor;

                    rt.anchorMin = new Vector2(colAnchorsMinX[col], rowBottom);
                    rt.anchorMax = new Vector2(colAnchorsMaxX[col], rowTop);
                    rt.offsetMin = new Vector2(colOffsetsMinX[col], 0f);
                    rt.offsetMax = new Vector2(colOffsetsMaxX[col], 0f);
                    rt.localScale = Vector3.one;
                }
            }

            if (tile.stageNumberText != null)
            {
                tile.stageNumberText.text = $"{i + 1:00}";
                EditorUtility.SetDirty(tile.stageNumberText);
            }

            tile.button.onClick = new Button.ButtonClickedEvent();
            UnityEventTools.AddIntPersistentListener(tile.button.onClick, presenter.OnSelectStageIndex, i);
            EditorUtility.SetDirty(tile.button);
            EditorUtility.SetDirty(tile.button.gameObject);
        }

        if (gridLayout != null)
        {
            float availH = gridParent.rect.height;
            if (availH > 20f)
            {
                float padV = gridLayout.padding != null ? gridLayout.padding.vertical : 0f;
                float spacingY = Mathf.Min(gridLayout.spacing.y, 10f);
                float fittedCellH = Mathf.Max(48f, Mathf.Floor((availH - padV - (PvEGridRows - 1) * spacingY) / PvEGridRows));
                gridLayout.spacing = new Vector2(gridLayout.spacing.x, spacingY);
                gridLayout.cellSize = new Vector2(gridLayout.cellSize.x, fittedCellH);
                EditorUtility.SetDirty(gridLayout);
            }
        }

        // Write 11-element stageTiles array & "STAGE 1/11   ·   0/33 ★" progress header via SerializedObject
        SerializedObject presenterSo = new SerializedObject(presenter);
        SerializedProperty stageTilesProp = presenterSo.FindProperty("stageTiles");
        if (stageTilesProp != null)
        {
            stageTilesProp.arraySize = TotalPvECampaignStages;
            for (int i = 0; i < TotalPvECampaignStages; i++)
            {
                WriteCampaignTileSerializedElement(stageTilesProp.GetArrayElementAtIndex(i), in finalTiles[i]);
            }
        }

        SerializedProperty progressProp = presenterSo.FindProperty("progressSummaryText");
        Text progressTxt = progressProp != null ? progressProp.objectReferenceValue as Text : null;
        presenterSo.ApplyModifiedPropertiesWithoutUndo();

        const string default11StageHeader = "STAGE 1/11   ·   0/33 ★";
        if (progressTxt != null)
        {
            progressTxt.text = default11StageHeader;
            EditorUtility.SetDirty(progressTxt);
        }

        GameObject namedHeaderObj = FindGameObjectInSceneByName(pveScene, "CampaignProgressHeader");
        if (namedHeaderObj != null)
        {
            Text headerTxt = namedHeaderObj.GetComponent<Text>();
            if (headerTxt != null)
            {
                headerTxt.text = default11StageHeader;
                EditorUtility.SetDirty(headerTxt);
            }
        }

        EditorUtility.SetDirty(presenter);
        EditorSceneManager.MarkSceneDirty(pveScene);
        EditorSceneManager.SaveScene(pveScene, PvECampaignScenePath);
    }

    private static CampaignStageTileRefs MapClonedCampaignTile(
        in CampaignStageTileRefs src,
        Transform srcRoot,
        Transform dstRoot)
    {
        var dst = new CampaignStageTileRefs
        {
            button = MapRelativeComponent(srcRoot, dstRoot, src.button),
            background = MapRelativeComponent(srcRoot, dstRoot, src.background),
            border = MapRelativeComponent(srcRoot, dstRoot, src.border),
            arenaPhotoImage = MapRelativeComponent(srcRoot, dstRoot, src.arenaPhotoImage),
            bossPreviewImage = MapRelativeComponent(srcRoot, dstRoot, src.bossPreviewImage),
            buttonFx = MapRelativeComponent(srcRoot, dstRoot, src.buttonFx),
            stageNumberText = MapRelativeComponent(srcRoot, dstRoot, src.stageNumberText),
            titleText = MapRelativeComponent(srcRoot, dstRoot, src.titleText),
            statusTagBadgeBg = MapRelativeComponent(srcRoot, dstRoot, src.statusTagBadgeBg),
            statusTagText = MapRelativeComponent(srcRoot, dstRoot, src.statusTagText),
            lockIconObj = MapRelativeGameObject(srcRoot, dstRoot, src.lockIconObj),
            diamondBonusTagObj = MapRelativeGameObject(srcRoot, dstRoot, src.diamondBonusTagObj),
            clearedCheckObj = MapRelativeGameObject(srcRoot, dstRoot, src.clearedCheckObj),
            starRow = src.starRow
        };

        object boxedStarRow = src.starRow;
        var starFields = typeof(SerializedStarRow).GetFields(
            System.Reflection.BindingFlags.Public |
            System.Reflection.BindingFlags.NonPublic |
            System.Reflection.BindingFlags.Instance);
        for (int f = 0; f < starFields.Length; f++)
        {
            var field = starFields[f];
            object rawVal = field.GetValue(boxedStarRow);
            if (rawVal is Image[] imgArr)
            {
                var mappedStars = new Image[imgArr.Length];
                for (int s = 0; s < imgArr.Length; s++)
                {
                    mappedStars[s] = MapRelativeComponent(srcRoot, dstRoot, imgArr[s]);
                }
                field.SetValue(boxedStarRow, mappedStars);
            }
            else if (rawVal is Component singleComp)
            {
                field.SetValue(boxedStarRow, MapRelativeComponent(srcRoot, dstRoot, singleComp));
            }
            else if (rawVal is GameObject singleGo)
            {
                field.SetValue(boxedStarRow, MapRelativeGameObject(srcRoot, dstRoot, singleGo));
            }
        }
        dst.starRow = (SerializedStarRow)boxedStarRow;

        if (dst.button != null && dst.background != null)
        {
            dst.button.targetGraphic = dst.background;
        }

        return dst;
    }

    private static void WriteCampaignTileSerializedElement(SerializedProperty elem, in CampaignStageTileRefs tile)
    {
        if (elem == null) return;
        SetObjRef(elem, "button", tile.button);
        SetObjRef(elem, "background", tile.background);
        SetObjRef(elem, "border", tile.border);
        SetObjRef(elem, "arenaPhotoImage", tile.arenaPhotoImage);
        SetObjRef(elem, "bossPreviewImage", tile.bossPreviewImage);
        SetObjRef(elem, "buttonFx", tile.buttonFx);
        SetObjRef(elem, "stageNumberText", tile.stageNumberText);
        SetObjRef(elem, "titleText", tile.titleText);
        SetObjRef(elem, "statusTagBadgeBg", tile.statusTagBadgeBg);
        SetObjRef(elem, "statusTagText", tile.statusTagText);
        SetObjRef(elem, "lockIconObj", tile.lockIconObj);
        SetObjRef(elem, "diamondBonusTagObj", tile.diamondBonusTagObj);
        SetObjRef(elem, "clearedCheckObj", tile.clearedCheckObj);

        SerializedProperty starRowProp = elem.FindPropertyRelative("starRow");
        if (starRowProp != null)
        {
            object boxedStarRow = tile.starRow;
            var starFields = typeof(SerializedStarRow).GetFields(
                System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Instance);
            for (int f = 0; f < starFields.Length; f++)
            {
                var field = starFields[f];
                SerializedProperty subProp = starRowProp.FindPropertyRelative(field.Name);
                if (subProp == null) continue;
                object rawVal = field.GetValue(boxedStarRow);
                if (rawVal is UnityEngine.Object[] objArr && subProp.isArray)
                {
                    subProp.arraySize = objArr.Length;
                    for (int s = 0; s < objArr.Length; s++)
                    {
                        subProp.GetArrayElementAtIndex(s).objectReferenceValue = objArr[s];
                    }
                }
                else if (rawVal is UnityEngine.Object singleObj && !subProp.isArray)
                {
                    subProp.objectReferenceValue = singleObj;
                }
            }
        }
    }

    private static void SetObjRef(SerializedProperty parent, string relativeName, UnityEngine.Object value)
    {
        SerializedProperty prop = parent.FindPropertyRelative(relativeName);
        if (prop != null)
        {
            prop.objectReferenceValue = value;
        }
    }

    private static T MapRelativeComponent<T>(Transform srcRoot, Transform dstRoot, T srcComp) where T : Component
    {
        if (srcComp == null) return null;
        GameObject mappedGo = MapRelativeGameObject(srcRoot, dstRoot, srcComp.gameObject);
        return mappedGo != null ? mappedGo.GetComponent<T>() : null;
    }

    private static GameObject MapRelativeGameObject(Transform srcRoot, Transform dstRoot, GameObject srcObj)
    {
        if (srcObj == null || srcRoot == null || dstRoot == null) return null;
        if (srcObj.transform == srcRoot) return dstRoot.gameObject;

        var pathSegments = new List<string>();
        Transform cur = srcObj.transform;
        while (cur != null && cur != srcRoot)
        {
            pathSegments.Add(cur.name);
            cur = cur.parent;
        }
        if (cur != srcRoot) return null;

        Transform target = dstRoot;
        for (int i = pathSegments.Count - 1; i >= 0 && target != null; i--)
        {
            target = target.Find(pathSegments[i]);
        }
        return target != null ? target.gameObject : null;
    }

    // =========================================================================
    // SHARED SCENE BUILDER HELPERS
    // =========================================================================
    private static Sprite ResolveDefaultArenaBackgroundSprite()
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ResourcesBackgroundAssetPath);
        if (sprite != null) return sprite;

        sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtBackgroundAssetPath);
        if (sprite != null) return sprite;

        return Resources.Load<Sprite>(BackgroundResourcePath);
    }

    private static void RemoveDuplicateGeneratedArenaBackgroundIfPresent(CourtLineRenderer courtLineRenderer)
    {
        Transform generatedRoot = courtLineRenderer.transform.Find("Generated");
        if (generatedRoot == null) return;

        Transform generatedBg = generatedRoot.Find("ArenaBackground");
        if (generatedBg != null)
        {
            UnityEngine.Object.DestroyImmediate(generatedBg.gameObject);
        }
    }

    private static void RemoveExistingRootGameObjectIfPresent(Scene scene, string exactName)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i] != null && string.Equals(roots[i].name, exactName, StringComparison.Ordinal))
            {
                UnityEngine.Object.DestroyImmediate(roots[i]);
            }
        }
    }

    private static GameObject FindOrCreateRootGameObject(Scene scene, string exactName)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i] != null && string.Equals(roots[i].name, exactName, StringComparison.Ordinal))
            {
                return roots[i];
            }
        }

        GameObject created = new GameObject(exactName);
        SceneManager.MoveGameObjectToScene(created, scene);
        return created;
    }

    private static GameObject FindGameObjectInSceneByName(Scene scene, string exactName)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            GameObject found = FindChildRecursive(roots[i].transform, exactName);
            if (found != null) return found;
        }
        return null;
    }

    private static GameObject FindChildRecursive(Transform current, string exactName)
    {
        if (current == null) return null;
        if (string.Equals(current.name, exactName, StringComparison.Ordinal))
        {
            return current.gameObject;
        }
        for (int i = 0; i < current.childCount; i++)
        {
            GameObject found = FindChildRecursive(current.GetChild(i), exactName);
            if (found != null) return found;
        }
        return null;
    }

    private static void PlaceStageBackgroundRightAboveCourt(GameObject stageBgGo, GameObject courtObj)
    {
        if (stageBgGo == null || courtObj == null) return;

        Transform courtRoot = courtObj.transform.root;
        if (courtRoot == null || courtRoot == stageBgGo.transform) return;

        int courtIndex = courtRoot.GetSiblingIndex();
        int currentBgIndex = stageBgGo.transform.GetSiblingIndex();
        int targetIndex = currentBgIndex < courtIndex ? Mathf.Max(0, courtIndex - 1) : courtIndex;
        stageBgGo.transform.SetSiblingIndex(targetIndex);
    }

    private static T FindComponentInScene<T>(Scene scene) where T : Component
    {
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i] == null) continue;
            T found = roots[i].GetComponentInChildren<T>(includeInactive: true);
            if (found != null) return found;
        }
        return null;
    }

    private static void CreateSolidDecorRect(
        RectTransform parent,
        string name,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 anchoredPos,
        Vector2 sizeDelta,
        Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, worldPositionStays: false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;
        Image img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
    }

    private static Text CreateSceneText(
        RectTransform parent,
        string name,
        Font font,
        string initialText,
        int fontSize,
        FontStyle style,
        TextAnchor alignment,
        Color color,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 anchoredPos,
        Vector2 sizeDelta)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, worldPositionStays: false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;

        Text txt = go.AddComponent<Text>();
        txt.font = font;
        txt.text = initialText;
        txt.fontSize = fontSize;
        txt.fontStyle = style;
        txt.alignment = alignment;
        txt.color = color;
        txt.horizontalOverflow = HorizontalWrapMode.Wrap;
        txt.verticalOverflow = VerticalWrapMode.Overflow;
        txt.raycastTarget = false;
        return txt;
    }

    private static Button CreateSceneStandardButton(
        RectTransform parent,
        string name,
        Font font,
        string label,
        int fontSize,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 anchoredPos,
        Vector2 sizeDelta,
        Color bgColor,
        Color textColor)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, worldPositionStays: false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;

        Image bgImage = go.AddComponent<Image>();
        bgImage.color = bgColor;
        bgImage.raycastTarget = true;

        Button button = go.AddComponent<Button>();
        button.targetGraphic = bgImage;

        CreateSceneText(
            rt,
            "Label",
            font,
            label,
            fontSize,
            FontStyle.Bold,
            TextAnchor.MiddleCenter,
            textColor,
            Vector2.zero,
            Vector2.one,
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(-8f, 0f));

        return button;
    }

    private static int EnsureScenesRegisteredInBuildSettings()
    {
        EditorBuildSettingsScene[] current = EditorBuildSettings.scenes ?? Array.Empty<EditorBuildSettingsScene>();
        var result = new List<EditorBuildSettingsScene>(current.Length + AllGeneratedCourtScenePaths.Length);
        var indexByPath = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < current.Length; i++)
        {
            EditorBuildSettingsScene entry = current[i];
            if (entry == null || string.IsNullOrWhiteSpace(entry.path)) continue;

            string normalized = entry.path.Replace('\\', '/');
            if (indexByPath.TryGetValue(normalized, out int existingIdx))
            {
                if (entry.enabled && !result[existingIdx].enabled)
                {
                    result[existingIdx] = new EditorBuildSettingsScene(normalized, true);
                }
                continue;
            }

            indexByPath[normalized] = result.Count;
            result.Add(new EditorBuildSettingsScene(normalized, entry.enabled));
        }

        UpsertEnabledBuildScene(result, indexByPath, SourceTemplateScenePath);

        for (int i = 0; i < AllGeneratedCourtScenePaths.Length; i++)
        {
            UpsertEnabledBuildScene(result, indexByPath, AllGeneratedCourtScenePaths[i]);
        }

        EditorBuildSettings.scenes = result.ToArray();

        int enabledCount = 0;
        for (int i = 0; i < result.Count; i++)
        {
            if (result[i].enabled) enabledCount++;
        }
        return enabledCount;
    }

    private static void UpsertEnabledBuildScene(
        List<EditorBuildSettingsScene> list,
        Dictionary<string, int> indexByPath,
        string scenePath)
    {
        string normalized = scenePath.Replace('\\', '/');
        if (indexByPath.TryGetValue(normalized, out int idx))
        {
            list[idx] = new EditorBuildSettingsScene(normalized, true);
        }
        else
        {
            indexByPath[normalized] = list.Count;
            list.Add(new EditorBuildSettingsScene(normalized, true));
        }
    }
}

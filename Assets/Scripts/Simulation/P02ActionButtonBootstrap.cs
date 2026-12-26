using Assets.Table;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Simulation
{
    /// <summary>Builds the touch HUD while retaining native IDs 1-8 and the legacy button objects.</summary>
    public static class P02ActionButtonBootstrap
    {
        public const string RootName = "SpikeActionButtons";
        public const string DedicatedSpikeName = "DedicatedSpike";
        public const string ActionIconName = "ActionIcon";
        public const string CooldownOverlayName = "CooldownOverlay";
        public const string CooldownTimerName = "CooldownTimer";
        public const float PrimaryDiameterPixels = 156f;
        public const float SecondaryRatio = 0.70f;
        public const float SecondaryDiameterPixels = PrimaryDiameterPixels * SecondaryRatio;
        private const float ReferenceScreenWidth = 1920f;
        private const float ReferenceScreenHeight = 1080f;
        private const float GapPixels = 18f;
        private const float RightSideMarginPixels = 28f;
        private const float RightBottomMarginPixels = 20f;
        private const int DiscResolution = 128;
        private const float DiscEdgeInsetPixels = 2.5f;
        private const float DiscRingWidthPixels = 5f;
        private const float LabelInsetPixels = 10f;
        private const float OutlineOffsetPixels = 2f;
        private const int PrimaryFontSize = 30;
        private const int SecondaryFontSize = 22;
        private const int NewButtonFontSize = 22;
        private const int PrimaryCooldownFontSize = 24;
        private const int SecondaryCooldownFontSize = 18;
        private const int MinimumFontSize = 14;
        private const float LegacyRowWidthPixels = 408f;
        private const float LegacyRowHeightPixels = 72f;
        private const float LegacyBottomBandFraction = 0.16f;
        private const int BumpStyle = 0;
        private const int ServeStyle = 1;
        private const int JumpStyle = 2;
        private const int SpikeStyle = 3;
        private const int SelectorStyle = 4;
        private const int SlideStyle = 5;
        public const float SlideOrbitMultiplier = 2.05f;
        public const string ServeButtonLabel = "SERVE";
        public const float ServeUnavailableAlpha = 0.42f;
        private static readonly Sprite[] DiscSprites = new Sprite[6];
        private static Sprite cachedVolleySlideSprite;
        private static Sprite cachedVolleyJumpSprite;
        private static readonly Sprite[] cachedVolleySpikeTierSprites = new Sprite[3];
        private static readonly Color32 DiscInnerFill = new Color32(18, 25, 42, 242);
        private static readonly Color32 DiscOuterFill = new Color32(8, 12, 22, 250);
        private static readonly Color32 SpikeInnerFill = new Color32(52, 36, 14, 246);
        private static readonly Color32 SpikeOuterFill = new Color32(20, 14, 6, 252);
        private static readonly Color32 LabelColor = new Color32(246, 243, 236, 255);          // #F6F3EC Ivory
        internal static readonly Color32 CooldownOverlayColor = new Color32(10, 12, 15, 198);
        internal static readonly Color32 CooldownTimerColor = new Color32(240, 182, 76, 255);  // #F0B64C Gold
        private static readonly Vector2 CooldownTimerAnchorMin = new Vector2(0.10f, 0.12f);
        private static readonly Vector2 CooldownTimerAnchorMax = new Vector2(0.90f, 0.44f);
        private static readonly Color32[] RingColors =
        {
            new Color32(99, 210, 151, 255),   // Bump: Emerald #63D297
            new Color32(103, 183, 232, 255),  // Serve: Sky #67B7E8
            new Color32(198, 203, 210, 255),  // Jump: Crisp Silver Ivory #C6CBD2
            new Color32(240, 182, 76, 255),   // DedicatedSpike: Restrained Gold #F0B64C
            new Color32(218, 158, 56, 255),   // Spike Fan Selector: Warm Amber #DA9E38
            new Color32(244, 114, 82, 255)    // Slide: Defensive Coral-Orange #F47252
        };
        public const string MainMenuSceneName = "MainMenu";
        public const string GameplaySceneName = "New Scene";
        private const string FallbackGameplayScenePath = "Assets/Resources/New Scene.unity";
        private const string MainMenuSceneSuffix = "MainMenu.unity";
        private const string MainMenuControllerName = "SpikeMainMenuController";
        private const string MetaHubRootName = "SpikeMetaHubRoot";
        private static Font labelFont;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticSceneHooks()
        {
            SceneManager.sceneLoaded -= OnRuntimeSceneLoaded;
            SceneManager.sceneLoaded -= OnFallbackSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AfterSceneLoad()
        {
            SceneManager.sceneLoaded -= OnRuntimeSceneLoaded;
            SceneManager.sceneLoaded += OnRuntimeSceneLoaded;

            var activeScene = SceneManager.GetActiveScene();
            if (IsMetaMenuScene(activeScene)) return;
            if (EnsureButtons(activeScene, out var error)) return;
            if (!Spike.Meta.SpikeMetaSession.IsCourtSceneName(activeScene.name) &&
                activeScene.path != FallbackGameplayScenePath &&
                UnityEngine.Object.FindAnyObjectByType<SpikeSimulationManager>() == null)
            {
                SceneManager.sceneLoaded -= OnFallbackSceneLoaded;
                SceneManager.sceneLoaded += OnFallbackSceneLoaded;
#if UNITY_EDITOR
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                    FallbackGameplayScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
                SceneManager.LoadScene(GameplaySceneName);
#endif
                return;
            }
            // Debug.LogError("[P02ActionButtonBootstrap] " + error);
        }

        private static void OnRuntimeSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (IsMetaMenuScene(scene)) return;
            EnsureButtons(scene, out _);
        }

        public static void EnsureTouchCompatibleInputModule(EventSystem es)
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            if (es == null) return;
            Input.multiTouchEnabled = true;

            StandaloneInputModule standalone = es.GetComponent<StandaloneInputModule>();
            BaseInputModule[] modules = es.GetComponents<BaseInputModule>();
            bool removedIncompatibleModule = false;
            for (int i = 0; i < modules.Length; i++)
            {
                BaseInputModule mod = modules[i];
                if (mod == null || mod is StandaloneInputModule) continue;
                if (Application.isPlaying)
                {
                    mod.enabled = false;
                    UnityEngine.Object.Destroy(mod);
                    removedIncompatibleModule = true;
                }
            }

            if (standalone == null && Application.isPlaying)
            {
                standalone = es.gameObject.AddComponent<StandaloneInputModule>();
                removedIncompatibleModule = true;
            }

            if (standalone != null)
            {
                standalone.enabled = true;
#if UNITY_EDITOR
                // Required so Unity Remote 5 touch packets activate the UI module immediately without a prior mouse move
                standalone.forceModuleActive = true;
#endif
                if (removedIncompatibleModule && es.enabled)
                {
                    es.enabled = false;
                    es.enabled = true;
                }
            }
#endif
        }

        public static bool IsMetaMenuScene(Scene scene)
        {
            if (!scene.IsValid()) return false;
            if (Spike.Meta.SpikeMetaSession.IsCourtSceneName(scene.name))
                return false;
            if (Spike.Meta.SpikeMetaSession.IsMetaSceneName(scene.name))
                return true;
            if (!string.IsNullOrEmpty(scene.path))
            {
                if (scene.path.EndsWith(MainMenuSceneSuffix, System.StringComparison.OrdinalIgnoreCase) ||
                    scene.path.IndexOf("Assets/Scenes/", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            if (!scene.isLoaded) return false;

            var roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                GameObject root = roots[i];
                if (root == null) continue;
                if (ContainsMetaHubMarker(root.transform))
                    return true;
            }
            return false;
        }

        private static bool ContainsMetaHubMarker(Transform root)
        {
            if (root == null) return false;
            if (root.name == MainMenuControllerName || root.name == MetaHubRootName || root.name == "SpikeSceneRouter")
                return true;

            var behaviours = root.GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = 0; i < behaviours.Length; i++)
            {
                MonoBehaviour mb = behaviours[i];
                if (mb == null) continue;
                if (mb.gameObject.name == MainMenuControllerName || mb.gameObject.name == MetaHubRootName || mb.gameObject.name == "SpikeSceneRouter")
                    return true;
                string typeName = mb.GetType().Name;
                if (typeName == MainMenuControllerName || typeName == MetaHubRootName || typeName == "SpikeSceneRouter")
                    return true;
            }

            var transforms = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length; i++)
            {
                Transform tr = transforms[i];
                if (tr != null && (tr.name == MainMenuControllerName || tr.name == MetaHubRootName || tr.name == "SpikeSceneRouter"))
                    return true;
            }
            return false;
        }

        private static void OnFallbackSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= OnFallbackSceneLoaded;
            if (!EnsureButtons(scene, out var error))
            {
                // Debug.LogError("[P02ActionButtonBootstrap] " + error);
            }
        }

        public static bool EnsureButtons(Scene scene, out string error)
        {
            error = null;
            if (!scene.IsValid() || !scene.isLoaded) return Fail("Gameplay scene is unavailable.", out error);
            SpikeSimulationManager manager = null;
            int managerCount = 0;
            foreach (var candidate in UnityEngine.Object.FindObjectsByType<SpikeSimulationManager>(FindObjectsInactive.Exclude))
                if (candidate.gameObject.scene == scene && candidate.isActiveAndEnabled) { manager = candidate; managerCount++; }
            if (managerCount != 1) return Fail("Expected one active SpikeSimulationManager.", out error);
            int eventCount = 0;
            foreach (var candidate in UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Exclude))
            {
                if (candidate.gameObject.scene != scene || !candidate.isActiveAndEnabled) continue;
                EnsureTouchCompatibleInputModule(candidate);
                if (candidate.GetComponent<BaseInputModule>() != null) eventCount++;
            }
            if (eventCount != 1) return Fail("Expected one active EventSystem.", out error);

            Canvas canvas = null;
            foreach (var candidate in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
            {
                if (candidate.gameObject.scene != scene || !candidate.isActiveAndEnabled) continue;
                var controls = candidate.GetComponentsInChildren<UIButtonInputTest>(true);
                if (Count(controls, SpikeInputAdapter.UiBump) == 1 && Count(controls, SpikeInputAdapter.UiServe) == 1)
                {
                    if (canvas != null) return Fail("Multiple gameplay Canvases contain legacy controls.", out error);
                    canvas = candidate;
                }
            }
            if (canvas == null || canvas.GetComponent<GraphicRaycaster>() == null)
                return Fail("Gameplay Canvas or GraphicRaycaster is missing.", out error);

            // Destroy any legacy 2-button Left/Right controls (buttonId 0 or 1) if still present on Canvas.
            var preCleanControls = canvas.GetComponentsInChildren<UIButtonInputTest>(true);
            for (int i = 0; i < preCleanControls.Length; i++)
            {
                var legacyBtn = preCleanControls[i];
                if (legacyBtn != null && legacyBtn.ButtonId < SpikeInputAdapter.UiBump)
                {
                    legacyBtn.gameObject.SetActive(false);
                    legacyBtn.transform.SetParent(null, false);
                    if (Application.isPlaying) UnityEngine.Object.Destroy(legacyBtn.gameObject);
                    else UnityEngine.Object.DestroyImmediate(legacyBtn.gameObject);
                }
            }

            var adapter = manager.GetComponent<SpikeInputAdapter>();
            if (adapter == null) return Fail("SpikeInputAdapter is missing.", out error);
            float scale = Mathf.Max(0.01f, canvas.scaleFactor);
            var root = canvas.transform.Find(RootName) as RectTransform;
            if (root == null)
            {
                var obj = new GameObject(RootName, typeof(RectTransform), typeof(SpikeActionHudState));
                obj.layer = canvas.gameObject.layer;
                root = (RectTransform)obj.transform;
                root.SetParent(canvas.transform, false);
            }
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.pivot = new Vector2(0.5f, 0.5f);
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            root.localScale = Vector3.one;
            var existingButtons = canvas.GetComponentsInChildren<UIButtonInputTest>(true);
            EnsureButtonIfMissing(existingButtons, root, canvas.gameObject.layer, SpikeInputAdapter.UiJump, "Jump", PrimaryDiameterPixels, scale, allowHold: true);
            EnsureButtonIfMissing(existingButtons, root, canvas.gameObject.layer, SpikeInputAdapter.UiSpikeLight, "Spike Light", SecondaryDiameterPixels, scale, allowHold: true);
            EnsureButtonIfMissing(existingButtons, root, canvas.gameObject.layer, SpikeInputAdapter.UiSpikeMedium, "Spike Medium", SecondaryDiameterPixels, scale, allowHold: true);
            EnsureButtonIfMissing(existingButtons, root, canvas.gameObject.layer, SpikeInputAdapter.UiSpikeStrong, "Spike Strong", SecondaryDiameterPixels, scale, allowHold: true);
            EnsureButtonIfMissing(existingButtons, root, canvas.gameObject.layer, SpikeInputAdapter.UiDedicatedSpike, "Spike Medium", SecondaryDiameterPixels, scale, allowHold: true);
            EnsureButtonIfMissing(existingButtons, root, canvas.gameObject.layer, SpikeInputAdapter.UiSlide, "SLIDE", SecondaryDiameterPixels, scale, allowHold: false);

            var buttons = canvas.GetComponentsInChildren<UIButtonInputTest>(true);
            for (int id = SpikeInputAdapter.UiBump; id <= SpikeInputAdapter.UiSlide; id++)
                if (Count(buttons, id) != 1) return Fail("Expected exactly one touch control ID " + id, out error);

            Canvas.ForceUpdateCanvases();
            int pxW = Mathf.RoundToInt(canvas.pixelRect.width);
            int pxH = Mathf.RoundToInt(canvas.pixelRect.height);
            if (pxW <= 64) pxW = Screen.width;
            if (pxH <= 64) pxH = Screen.height;
            Rect fullPxRect = new Rect(0f, 0f, pxW, pxH);
            Rect rawSafe = (pxW == Screen.width && pxH == Screen.height) ? Screen.safeArea : fullPxRect;
            Rect effectiveSafe = Spike.UI.Meta.MetaSafeAreaFitter.ComputeEffectiveSafeArea(pxW, pxH, rawSafe);
            float widthScale = Mathf.Max(1f, effectiveSafe.width) / ReferenceScreenWidth;
            float heightScale = Mathf.Max(1f, pxH) / ReferenceScreenHeight;
            float uiScale = Mathf.Clamp(Mathf.Min(widthScale, heightScale), 0.35f, 2.5f);
            float primaryDiameter = PrimaryDiameterPixels * uiScale;
            float secondaryDiameter = SecondaryDiameterPixels * uiScale;
            float gap = GapPixels * uiScale;
            float rightMargin = RightSideMarginPixels * uiScale;
            float rightBottom = RightBottomMarginPixels * uiScale;

            // Compact V3 Free-Zone Apron Right-Thumb Arc:
            // All 8 action buttons (including SERVE, DedicatedSpike, AND all 3 Open Spike Fan discs!) sit strictly
            // inside the bottom 0..385px free-zone apron BELOW NearSideLine (394px at courtNearLineViewportY=0.365f),
            // while preserving exact 0.70 secondary diameter ratio and P02 ordering (Slide.x < Bump.x, Bump.y < Spike.y < Serve.y)!
            float right = effectiveSafe.xMax;
            float bottom = effectiveSafe.yMin;
            float primaryX = right - rightMargin - 0.5f * primaryDiameter;
            float primaryY = bottom + rightBottom + 0.5f * primaryDiameter;
            float lowSecY = bottom + rightBottom + 0.5f * secondaryDiameter;
            float stepX = 148f * uiScale;
            float slideStepX = 278f * uiScale;
            float spikeX = primaryX - 134f * uiScale;
            float spikeY = bottom + 206f * uiScale;
            float serveX = primaryX - 4f * uiScale;
            float serveY = bottom + 244f * uiScale;

            Position(buttons, SpikeInputAdapter.UiJump, canvas, pxW, pxH, primaryX, primaryY, primaryDiameter, allowHold: true);
            Position(buttons, SpikeInputAdapter.UiBump, canvas, pxW, pxH, primaryX - stepX, lowSecY, secondaryDiameter, allowHold: true);
            Position(buttons, SpikeInputAdapter.UiSlide, canvas, pxW, pxH, primaryX - slideStepX, lowSecY, secondaryDiameter, allowHold: false);
            Position(buttons, SpikeInputAdapter.UiDedicatedSpike, canvas, pxW, pxH, spikeX, spikeY, secondaryDiameter, allowHold: true);
            Position(buttons, SpikeInputAdapter.UiServe, canvas, pxW, pxH, serveX, serveY, secondaryDiameter, allowHold: true);
            // Hold-to-select 3 Spike strengths fan cleanly inside the bottom free-zone apron (top rim <= 385px < 394px NearSideLine!)
            Position(buttons, SpikeInputAdapter.UiSpikeLight, canvas, pxW, pxH, spikeX - 132f * uiScale, spikeY - 4f * uiScale, secondaryDiameter, allowHold: true);
            Position(buttons, SpikeInputAdapter.UiSpikeMedium, canvas, pxW, pxH, spikeX - 102f * uiScale, spikeY + 106f * uiScale, secondaryDiameter, allowHold: true);
            Position(buttons, SpikeInputAdapter.UiSpikeStrong, canvas, pxW, pxH, spikeX + 14f * uiScale, spikeY + 124f * uiScale, secondaryDiameter, allowHold: true);

            for (int id = SpikeInputAdapter.UiBump; id <= SpikeInputAdapter.UiSlide; id++)
                StyleButton(Find(buttons, id), id);

            var layoutController = root.GetComponent<ActionButtonLayoutController>();
            if (layoutController == null) layoutController = root.gameObject.AddComponent<ActionButtonLayoutController>();
            layoutController.Configure(canvas, buttons, uiScale, LabelFont(), adapter);

            var state = root.GetComponent<SpikeActionHudState>();
            if (state == null) state = root.gameObject.AddComponent<SpikeActionHudState>();
            state.Configure(adapter, buttons);
            adapter.BindUiButtons(scene);
            return true;
        }

        /// <summary>Zero-allocation IMGUI screen-rect lookup (top-left origin) for tutorial spotlight overlays.</summary>
        public static bool TryGetTutorialTargetScreenRect(TutorialSpotlightTarget target, out Rect guiScreenRect)
        {
            return ActionButtonLayoutController.TryGetActiveTutorialTargetScreenRect(target, out guiScreenRect);
        }

        // Retained for callers that still inspect the historical four-button row calculation.
        public static bool TryComputeRowRect(int width, int height, Rect safeArea, out Rect row)
        {
            row = new Rect(safeArea.center.x - LegacyRowWidthPixels * 0.5f,
                Mathf.Max(safeArea.yMin, GapPixels), LegacyRowWidthPixels, LegacyRowHeightPixels);
            return width > 0 && height > 0 && row.xMin >= safeArea.xMin && row.xMax <= safeArea.xMax &&
                   row.yMax <= safeArea.yMax && row.yMax <= height * LegacyBottomBandFraction;
        }

        private static void Position(UIButtonInputTest[] buttons, int id, Canvas canvas, int pxW, int pxH, float x, float y, float diameter, bool allowHold = true)
        {
            var btn = Find(buttons, id);
            var rect = (RectTransform)btn.transform;
            var canvasRect = (RectTransform)canvas.transform;
            Rect cRect = canvasRect.rect;
            float effectiveScale = (cRect.width > 16f && pxW > 16)
                ? (pxW / cRect.width)
                : Mathf.Max(0.01f, canvas.scaleFactor);
            Vector2 local = (cRect.width > 16f && cRect.height > 16f)
                ? new Vector2(cRect.xMin + (x / effectiveScale), cRect.yMin + (y / effectiveScale))
                : Vector2.zero;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            if (cRect.width > 16f && cRect.height > 16f)
            {
                rect.anchoredPosition = local;
                rect.localPosition = new Vector3(local.x, local.y, 0f);
            }
            else
            {
                var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, new Vector2(x, y), camera, out local);
                rect.position = canvasRect.TransformPoint(local);
            }
            float localDiam = diameter / Mathf.Max(0.01f, effectiveScale);
            rect.sizeDelta = Vector2.one * localDiam;
            var element = rect.GetComponent<LayoutElement>();
            if (element != null) element.minWidth = element.preferredWidth = element.minHeight = element.preferredHeight = localDiam;
            btn.Configure(id, allowHold);
        }

        private static void EnsureButtonIfMissing(
            UIButtonInputTest[] existingButtons,
            Transform root,
            int layer,
            int id,
            string label,
            float diameter,
            float scale,
            bool allowHold)
        {
            UIButtonInputTest found = Find(existingButtons, id);
            if (found != null)
            {
                found.Configure(id, allowHold);
                return;
            }
            CreateButton(root, layer, id, label, diameter, scale, allowHold);
        }

        private static void CreateButton(Transform root, int layer, int id, string label, float diameter, float scale, bool allowHold = true)
        {
            var obj = new GameObject(id == SpikeInputAdapter.UiDedicatedSpike ? DedicatedSpikeName : "Action_" + id,
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline), typeof(UIButtonInputTest));
            obj.layer = layer;
            obj.transform.SetParent(root, false);
            ((RectTransform)obj.transform).sizeDelta = Vector2.one * diameter / scale;
            obj.GetComponent<UIButtonInputTest>().Configure(id, allowHold);
            var image = obj.GetComponent<Image>();
            image.color = Color.white;
            image.raycastTarget = true;
            var outline = obj.GetComponent<Outline>();
            outline.enabled = false;
            outline.effectDistance = Vector2.one * OutlineOffsetPixels / scale;
            var textObject = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            textObject.layer = layer;
            textObject.transform.SetParent(obj.transform, false);
            var textRect = (RectTransform)textObject.transform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.one * LabelInsetPixels;
            textRect.offsetMax = -Vector2.one * LabelInsetPixels;
            var text = textObject.GetComponent<Text>();
            text.font = LabelFont();
            text.text = label;
            text.fontSize = NewButtonFontSize;
            text.fontStyle = FontStyle.Bold;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = MinimumFontSize;
            text.resizeTextMaxSize = NewButtonFontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = LabelColor;
            text.raycastTarget = false;
        }

        public static string GetSpikeActionDisplayName(SpikeAction action)
        {
            switch (action)
            {
                case SpikeAction.SpikeLight: return Spike.Meta.SpikeLocalization.Tr("NHẸ", "LIGHT");
                case SpikeAction.SpikeStrong: return Spike.Meta.SpikeLocalization.Tr("MẠNH", "STRONG");
                default: return Spike.Meta.SpikeLocalization.Tr("VỪA", "MEDIUM");
            }
        }

        public static string GetLocalizedButtonLabel(int id, bool primaryIsSpike = false)
        {
            if (id == SpikeInputAdapter.UiBump) return Spike.Meta.SpikeLocalization.Tr("ĐỠ BÓNG", "BUMP");
            if (id == SpikeInputAdapter.UiServe) return Spike.Meta.SpikeLocalization.Tr("GIAO", ServeButtonLabel);
            if (id == SpikeInputAdapter.UiJump)
                return primaryIsSpike
                    ? Spike.Meta.SpikeLocalization.Tr("ĐẬP", "SPIKE")
                    : Spike.Meta.SpikeLocalization.Tr("NHẢY", "JUMP");
            if (id == SpikeInputAdapter.UiSpikeLight) return GetSpikeActionDisplayName(SpikeAction.SpikeLight);
            if (id == SpikeInputAdapter.UiSpikeMedium || id == SpikeInputAdapter.UiDedicatedSpike)
                return GetSpikeActionDisplayName(SpikeAction.SpikeMedium);
            if (id == SpikeInputAdapter.UiSpikeStrong) return GetSpikeActionDisplayName(SpikeAction.SpikeStrong);
            if (id == SpikeInputAdapter.UiSlide) return Spike.Meta.SpikeLocalization.Tr("TRƯỢT", "SLIDE");
            return string.Empty;
        }

        internal static Sprite GetSpikeActionIconSprite(SpikeAction action)
        {
            switch (action)
            {
                case SpikeAction.SpikeLight: return CreateVolleySpikeTierSprite(1);
                case SpikeAction.SpikeStrong: return CreateVolleySpikeTierSprite(3);
                default: return CreateVolleySpikeTierSprite(2);
            }
        }

        internal static Color32 GetSpikeActionIconTint(SpikeAction action)
        {
            switch (action)
            {
                case SpikeAction.SpikeLight: return new Color32(124, 232, 223, 255);  // Soft Mint-Teal #7CE8DF
                case SpikeAction.SpikeStrong: return new Color32(255, 104, 74, 255);  // Fiery Crimson-Orange #FF684A
                default: return new Color32(252, 206, 108, 255);                      // Balanced Amber-Gold #FCCE6C
            }
        }

        internal static Sprite GetActionIconSprite(int id, bool primaryIsSpike = false)
        {
            if (id == SpikeInputAdapter.UiBump)
                return Spike.UI.Meta.SpikeMetaVisualFactory.GetIconSprite(Spike.UI.Meta.MetaIconKind.VolleyBump);
            if (id == SpikeInputAdapter.UiServe)
                return Spike.UI.Meta.SpikeMetaVisualFactory.GetIconSprite(Spike.UI.Meta.MetaIconKind.VolleySet);
            if (id == SpikeInputAdapter.UiSlide)
                return CreateVolleySlideSprite();
            if (id == SpikeInputAdapter.UiSpikeLight)
                return CreateVolleySpikeTierSprite(1);
            if (id == SpikeInputAdapter.UiSpikeMedium || id == SpikeInputAdapter.UiDedicatedSpike)
                return CreateVolleySpikeTierSprite(2);
            if (id == SpikeInputAdapter.UiSpikeStrong)
                return CreateVolleySpikeTierSprite(3);
            if (id == SpikeInputAdapter.UiJump)
                return primaryIsSpike
                    ? CreateVolleySpikeTierSprite(3)
                    : CreateVolleyJumpSprite();
            return CreateVolleySpikeTierSprite(2);
        }

        internal static Color32 GetActionIconTint(int id, bool primaryIsSpike = false)
        {
            if (id == SpikeInputAdapter.UiBump) return new Color32(130, 232, 178, 255);
            if (id == SpikeInputAdapter.UiServe) return new Color32(142, 212, 250, 255);
            if (id == SpikeInputAdapter.UiSlide) return new Color32(255, 164, 138, 255);
            if (id == SpikeInputAdapter.UiSpikeLight) return GetSpikeActionIconTint(SpikeAction.SpikeLight);
            if (id == SpikeInputAdapter.UiSpikeMedium || id == SpikeInputAdapter.UiDedicatedSpike)
                return GetSpikeActionIconTint(SpikeAction.SpikeMedium);
            if (id == SpikeInputAdapter.UiSpikeStrong) return GetSpikeActionIconTint(SpikeAction.SpikeStrong);
            if (id == SpikeInputAdapter.UiJump)
                return primaryIsSpike ? new Color32(252, 206, 108, 255) : new Color32(236, 240, 246, 255);
            return new Color32(252, 206, 108, 255);
        }

        private static int StyleForId(int id)
        {
            if (id == SpikeInputAdapter.UiBump) return BumpStyle;
            if (id == SpikeInputAdapter.UiServe) return ServeStyle;
            if (id == SpikeInputAdapter.UiJump) return JumpStyle;
            if (id == SpikeInputAdapter.UiDedicatedSpike) return SpikeStyle;
            if (id == SpikeInputAdapter.UiSlide) return SlideStyle;
            return SelectorStyle;
        }

        internal static Sprite CreateVolleyJumpSprite(int resolution = 128)
        {
            if (cachedVolleyJumpSprite != null) return cachedVolleyJumpSprite;
            var tex = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false)
            {
                name = "V3VolleyJumpIcon",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[resolution * resolution];
            float scale = resolution / 128f;
            float aa = 0.95f * scale;

            static float DistSeg(Vector2 p, Vector2 a, Vector2 b)
            {
                Vector2 ab = b - a;
                float lenSq = ab.sqrMagnitude;
                if (lenSq <= 1e-6f) return Vector2.Distance(p, a);
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
                return Vector2.Distance(p, a + ab * t);
            }

            // Sleek anime sports vertical boost badge: court launch ring + twin ascending power chevrons!
            Vector2 c1Tip = new Vector2(64f, 106f) * scale;
            Vector2 c1L = new Vector2(36f, 76f) * scale;
            Vector2 c1R = new Vector2(92f, 76f) * scale;

            Vector2 c2Tip = new Vector2(64f, 78f) * scale;
            Vector2 c2L = new Vector2(40f, 52f) * scale;
            Vector2 c2R = new Vector2(88f, 52f) * scale;

            Vector2 shaftA = new Vector2(64f, 30f) * scale;
            Vector2 shaftB = new Vector2(64f, 92f) * scale;
            Vector2 ringC = new Vector2(64f, 24f) * scale;

            for (int y = 0; y < resolution; y++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float dChev1 = 4.6f * scale - Mathf.Min(DistSeg(p, c1Tip, c1L), DistSeg(p, c1Tip, c1R));
                    float dChev2 = 3.8f * scale - Mathf.Min(DistSeg(p, c2Tip, c2L), DistSeg(p, c2Tip, c2R));
                    float dShaft = 3.2f * scale - DistSeg(p, shaftA, shaftB);

                    // Perspective ground launch ellipse
                    float ex = (p.x - ringC.x) / (34f * scale);
                    float ey = (p.y - ringC.y) / (9.5f * scale);
                    float eR = Mathf.Sqrt(ex * ex + ey * ey);
                    float dRing = (0.14f - Mathf.Abs(eR - 0.88f)) * (16f * scale);

                    float a1 = Mathf.Clamp01((dChev1 + aa) / (2f * aa));
                    float a2 = Mathf.Clamp01((dChev2 + aa) / (2f * aa)) * 0.85f;
                    float aS = Mathf.Clamp01((dShaft + aa) / (2f * aa)) * 0.72f;
                    float aR = Mathf.Clamp01((dRing + aa) / (2f * aa)) * 0.82f;
                    float alpha = Mathf.Max(Mathf.Max(a1, a2), Mathf.Max(aS, aR));

                    pixels[y * resolution + x] = alpha <= 0.004f
                        ? new Color32(0, 0, 0, 0)
                        : new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            cachedVolleyJumpSprite = Sprite.Create(tex, new Rect(0f, 0f, resolution, resolution), new Vector2(0.5f, 0.5f), resolution);
            cachedVolleyJumpSprite.name = tex.name;
            cachedVolleyJumpSprite.hideFlags = HideFlags.HideAndDontSave;
            return cachedVolleyJumpSprite;
        }

        internal static Sprite CreateVolleySlideSprite(int resolution = 128)
        {
            if (cachedVolleySlideSprite != null) return cachedVolleySlideSprite;
            var tex = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false)
            {
                name = "VolleySlideIcon",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[resolution * resolution];
            float scale = resolution / 128f;

            static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
            {
                Vector2 ab = b - a;
                float lenSq = ab.sqrMagnitude;
                if (lenSq <= 1e-6f) return Vector2.Distance(p, a);
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
                return Vector2.Distance(p, a + ab * t);
            }

            Vector2 ballCenter = new Vector2(103f, 68f) * scale;
            float ballRadius = 11.2f * scale;
            Vector2 seamCenter = new Vector2(111.5f, 72.5f) * scale;
            float seamRadius = 11.0f * scale;
            float seamHalfWidth = 1.35f * scale;

            Vector2 headCenter = new Vector2(75f, 52.5f) * scale;
            float headRadius = 9.2f * scale;
            Vector2 torsoA = new Vector2(37f, 38.5f) * scale;
            Vector2 torsoB = new Vector2(64f, 47.0f) * scale;
            float torsoR = 6.6f * scale;

            Vector2 armA = new Vector2(63f, 45.0f) * scale;
            Vector2 armMid = new Vector2(83f, 35.5f) * scale;
            Vector2 armTip = new Vector2(104f, 37.5f) * scale;
            float armR = 4.3f * scale;

            Vector2 legTopA = new Vector2(37f, 39.5f) * scale;
            Vector2 legTopB = new Vector2(15f, 47.0f) * scale;
            float legTopR = 4.5f * scale;

            Vector2 legLowA = new Vector2(38f, 36.0f) * scale;
            Vector2 legLowB = new Vector2(19f, 27.5f) * scale;
            float legLowR = 4.1f * scale;

            Vector2 streakTopA = new Vector2(10f, 60f) * scale;
            Vector2 streakTopB = new Vector2(32f, 60f) * scale;
            Vector2 floorLineA = new Vector2(10f, 18f) * scale;
            Vector2 floorLineB = new Vector2(92f, 18f) * scale;
            float lineR = 2.1f * scale;
            float aa = 0.9f * scale;

            for (int y = 0; y < resolution; y++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);

                    float dPlayer = headRadius - Vector2.Distance(p, headCenter);
                    dPlayer = Mathf.Max(dPlayer, torsoR - DistToSegment(p, torsoA, torsoB));
                    dPlayer = Mathf.Max(dPlayer, armR - DistToSegment(p, armA, armMid));
                    dPlayer = Mathf.Max(dPlayer, armR - DistToSegment(p, armMid, armTip));
                    dPlayer = Mathf.Max(dPlayer, legTopR - DistToSegment(p, legTopA, legTopB));
                    dPlayer = Mathf.Max(dPlayer, legLowR - DistToSegment(p, legLowA, legLowB));
                    float playerAlpha = Mathf.Clamp01((dPlayer + aa) / (2f * aa));

                    float dBall = ballRadius - Vector2.Distance(p, ballCenter);
                    float ballAlpha = Mathf.Clamp01((dBall + aa) / (2f * aa));
                    if (ballAlpha > 0f)
                    {
                        float dSeam = Mathf.Abs(Vector2.Distance(p, seamCenter) - seamRadius) - seamHalfWidth;
                        float seamKeep = Mathf.Clamp01((dSeam + aa * 0.7f) / (1.4f * aa));
                        ballAlpha *= Mathf.Lerp(0.18f, 1f, seamKeep);
                    }

                    float dStreak1 = lineR - DistToSegment(p, streakTopA, streakTopB);
                    float streak1Alpha = Mathf.Clamp01((dStreak1 + aa) / (2f * aa)) * 0.78f;

                    float dFloor = lineR - DistToSegment(p, floorLineA, floorLineB);
                    float floorAlpha = Mathf.Clamp01((dFloor + aa) / (2f * aa)) * 0.62f;

                    float alpha = Mathf.Max(Mathf.Max(playerAlpha, ballAlpha), Mathf.Max(streak1Alpha, floorAlpha));
                    pixels[y * resolution + x] = alpha <= 0.004f
                        ? new Color32(0, 0, 0, 0)
                        : new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            cachedVolleySlideSprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, resolution, resolution),
                new Vector2(0.5f, 0.5f),
                resolution);
            cachedVolleySlideSprite.name = tex.name;
            cachedVolleySlideSprite.hideFlags = HideFlags.HideAndDontSave;
            return cachedVolleySlideSprite;
        }

        /// <summary>
        /// Generates 3 distinct volleyball spike strength icons:
        /// - Tier 1 (Light): Volleyball with gentle upward lob arc & 1 soft chevron.
        /// - Tier 2 (Medium): Volleyball with balanced forward drive streak & 2 chevrons.
        /// - Tier 3 (Strong): Volleyball with steep downward smash streaks, 3 chevrons & impact starburst.
        /// </summary>
        internal static Sprite CreateVolleySpikeTierSprite(int tier, int resolution = 128)
        {
            int idx = Mathf.Clamp(tier - 1, 0, 2);
            if (cachedVolleySpikeTierSprites[idx] != null) return cachedVolleySpikeTierSprites[idx];

            var tex = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false)
            {
                name = $"VolleySpikeTierIcon_{idx + 1}",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[resolution * resolution];
            float scale = resolution / 128f;
            float aa = 0.95f * scale;

            static float DistSeg(Vector2 p, Vector2 a, Vector2 b)
            {
                Vector2 ab = b - a;
                float lenSq = ab.sqrMagnitude;
                if (lenSq <= 1e-6f) return Vector2.Distance(p, a);
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
                return Vector2.Distance(p, a + ab * t);
            }

            static float ChevronDist(Vector2 p, Vector2 tip, Vector2 dir, float armLen, float spreadDeg)
            {
                Vector2 back = -dir.normalized;
                float rad = spreadDeg * Mathf.Deg2Rad;
                float c = Mathf.Cos(rad);
                float s = Mathf.Sin(rad);
                Vector2 arm1 = tip + new Vector2(back.x * c - back.y * s, back.x * s + back.y * c) * armLen;
                Vector2 arm2 = tip + new Vector2(back.x * c + back.y * s, -back.x * s + back.y * c) * armLen;
                return Mathf.Min(DistSeg(p, tip, arm1), DistSeg(p, tip, arm2));
            }

            Vector2 ballCenter = idx == 0
                ? new Vector2(36f, 48f) * scale
                : (idx == 1 ? new Vector2(36f, 76f) * scale : new Vector2(34f, 92f) * scale);
            float ballRadius = 18.5f * scale;
            Vector2 seam1 = ballCenter + new Vector2(8f, 5f) * scale;
            Vector2 seam2 = ballCenter + new Vector2(-7f, -6f) * scale;
            float seamR = 17.5f * scale;
            float seamW = 1.45f * scale;

            Vector2 dir = idx == 0
                ? new Vector2(0.86f, 0.51f).normalized     // Light: upward lob
                : (idx == 1
                    ? new Vector2(0.92f, -0.39f).normalized // Medium: balanced forward drive
                    : new Vector2(0.76f, -0.65f).normalized); // Strong: steep downward smash

            float strokeR = (idx == 2 ? 3.5f : 3.0f) * scale;
            float chevArm = (idx == 0 ? 15f : (idx == 1 ? 16.5f : 18f)) * scale;

            for (int y = 0; y < resolution; y++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);

                    // Volleyball silhouette with dual curved seams
                    float dBall = ballRadius - Vector2.Distance(p, ballCenter);
                    float ballAlpha = Mathf.Clamp01((dBall + aa) / (2f * aa));
                    if (ballAlpha > 0f)
                    {
                        float s1 = Mathf.Abs(Vector2.Distance(p, seam1) - seamR) - seamW;
                        float s2 = Mathf.Abs(Vector2.Distance(p, seam2) - seamR) - seamW;
                        float seamKeep = Mathf.Clamp01((Mathf.Min(s1, s2) + aa * 0.7f) / (1.4f * aa));
                        ballAlpha *= Mathf.Lerp(0.16f, 1f, seamKeep);
                    }

                    float accentAlpha = 0f;
                    if (idx == 0)
                    {
                        // Light (1 soft lob arc + 1 chevron tip)
                        Vector2 arcCenter = new Vector2(74f, 16f) * scale;
                        float arcRadius = 56f * scale;
                        float dArcRing = 2.6f * scale - Mathf.Abs(Vector2.Distance(p, arcCenter) - arcRadius);
                        if (p.x >= 46f * scale && p.x <= 104f * scale && p.y >= 52f * scale)
                        {
                            accentAlpha = Mathf.Max(accentAlpha, Mathf.Clamp01((dArcRing + aa) / (2f * aa)) * 0.88f);
                        }
                        Vector2 tip1 = new Vector2(104f, 68f) * scale;
                        float dChev = strokeR - ChevronDist(p, tip1, new Vector2(0.88f, -0.46f).normalized, chevArm, 38f);
                        accentAlpha = Mathf.Max(accentAlpha, Mathf.Clamp01((dChev + aa) / (2f * aa)));
                    }
                    else if (idx == 1)
                    {
                        // Medium (forward drive speed beam + 2 chevrons)
                        Vector2 beamA = ballCenter + dir * (21f * scale);
                        Vector2 beamB = ballCenter + dir * (58f * scale);
                        float dBeam = (2.4f * scale) - DistSeg(p, beamA, beamB);
                        accentAlpha = Mathf.Max(accentAlpha, Mathf.Clamp01((dBeam + aa) / (2f * aa)) * 0.82f);

                        for (int c = 0; c < 2; c++)
                        {
                            Vector2 tip = ballCenter + dir * ((52f + c * 20f) * scale);
                            float dChev = strokeR - ChevronDist(p, tip, dir, chevArm, 36f);
                            accentAlpha = Mathf.Max(accentAlpha, Mathf.Clamp01((dChev + aa) / (2f * aa)));
                        }
                    }
                    else
                    {
                        // Strong (blazing dual speed beams + 3 power chevrons + impact spark)
                        Vector2 perp = new Vector2(-dir.y, dir.x);
                        Vector2 b1A = ballCenter + perp * (6f * scale) + dir * (20f * scale);
                        Vector2 b1B = ballCenter + perp * (6f * scale) + dir * (66f * scale);
                        Vector2 b2A = ballCenter - perp * (6f * scale) + dir * (20f * scale);
                        Vector2 b2B = ballCenter - perp * (6f * scale) + dir * (66f * scale);
                        float dBeams = (2.3f * scale) - Mathf.Min(DistSeg(p, b1A, b1B), DistSeg(p, b2A, b2B));
                        accentAlpha = Mathf.Max(accentAlpha, Mathf.Clamp01((dBeams + aa) / (2f * aa)) * 0.84f);

                        for (int c = 0; c < 3; c++)
                        {
                            Vector2 tip = ballCenter + dir * ((42f + c * 18f) * scale);
                            float dChev = strokeR - ChevronDist(p, tip, dir, chevArm, 34f);
                            accentAlpha = Mathf.Max(accentAlpha, Mathf.Clamp01((dChev + aa) / (2f * aa)));
                        }

                        // Impact star cross near bottom-right strike point
                        Vector2 starC = new Vector2(104f, 26f) * scale;
                        float dStar = (2.2f * scale) - Mathf.Min(
                            DistSeg(p, starC + new Vector2(-10f, 0f) * scale, starC + new Vector2(10f, 0f) * scale),
                            DistSeg(p, starC + new Vector2(0f, -10f) * scale, starC + new Vector2(0f, 10f) * scale));
                        accentAlpha = Mathf.Max(accentAlpha, Mathf.Clamp01((dStar + aa) / (2f * aa)) * 0.92f);
                    }

                    float alpha = Mathf.Max(ballAlpha, accentAlpha);
                    pixels[y * resolution + x] = alpha <= 0.004f
                        ? new Color32(0, 0, 0, 0)
                        : new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            Sprite created = Sprite.Create(
                tex,
                new Rect(0f, 0f, resolution, resolution),
                new Vector2(0.5f, 0.5f),
                resolution);
            created.name = tex.name;
            created.hideFlags = HideFlags.HideAndDontSave;
            cachedVolleySpikeTierSprites[idx] = created;
            return created;
        }

        internal static Text FindMainLabel(UIButtonInputTest button)
        {
            if (button == null) return null;
            Transform named = button.transform.Find("Label");
            if (named != null)
            {
                Text namedText = named.GetComponent<Text>();
                if (namedText != null) return namedText;
            }
            foreach (var candidate in button.GetComponentsInChildren<Text>(true))
            {
                if (candidate != null && candidate.gameObject.name != CooldownTimerName)
                    return candidate;
            }
            return null;
        }

        private static void StyleButton(UIButtonInputTest button, int id)
        {
            var image = button.GetComponent<Image>();
            if (image == null) return;
            int style = StyleForId(id);
            image.sprite = DiscSprite(style);
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            image.color = Color.white;
            image.raycastTarget = true;
            var outline = button.GetComponent<Outline>();
            if (outline != null) outline.enabled = false;

            foreach (var childImg in button.GetComponentsInChildren<Image>(true))
            {
                if (childImg != image &&
                    childImg.gameObject.name != CooldownOverlayName &&
                    childImg.gameObject.name != ActionIconName)
                {
                    childImg.enabled = false;
                }
            }

            // Illustrated Volleyball Action Icon inside top/center of round medallion (v0.2.0)
            Transform iconTr = button.transform.Find(ActionIconName);
            if (iconTr == null)
            {
                var iconObj = new GameObject(ActionIconName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                iconObj.layer = button.gameObject.layer;
                iconTr = iconObj.transform;
                iconTr.SetParent(button.transform, false);
            }
            var iconRect = (RectTransform)iconTr;
            iconRect.anchorMin = new Vector2(0.22f, 0.34f);
            iconRect.anchorMax = new Vector2(0.78f, 0.84f);
            iconRect.offsetMin = Vector2.zero;
            iconRect.offsetMax = Vector2.zero;
            var iconImg = iconTr.GetComponent<Image>();
            iconImg.sprite = GetActionIconSprite(id, false);
            iconImg.color = GetActionIconTint(id, false);
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
            iconImg.enabled = true;

            var label = FindMainLabel(button);
            if (label == null)
            {
                var textObject = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
                textObject.layer = button.gameObject.layer;
                textObject.transform.SetParent(button.transform, false);
                label = textObject.GetComponent<Text>();
            }
            var labelRect = label.rectTransform;
            labelRect.anchorMin = new Vector2(0.10f, 0.10f);
            labelRect.anchorMax = new Vector2(0.90f, 0.36f);
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            iconTr.SetAsFirstSibling();
            label.transform.SetSiblingIndex(1);
            label.font = LabelFont();
            label.fontStyle = FontStyle.Bold;
            label.fontSize = id == 4 ? 22 : 17;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 11;
            label.resizeTextMaxSize = id == 4 ? 22 : 17;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = LabelColor;
            label.raycastTarget = false;
            label.text = GetLocalizedButtonLabel(id, false);
        }

        internal static void BuildOrCacheCooldownWidgets(UIButtonInputTest button, int id, out Image overlayImage, out Text timerText)
        {
            overlayImage = null;
            timerText = null;
            if (button == null) return;

            var label = FindMainLabel(button);
            if (label != null) label.transform.SetAsFirstSibling();

            Transform overlayTr = button.transform.Find(CooldownOverlayName);
            if (overlayTr == null)
            {
                var overlayObj = new GameObject(CooldownOverlayName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                overlayObj.layer = button.gameObject.layer;
                overlayTr = overlayObj.transform;
                overlayTr.SetParent(button.transform, false);
            }
            var overlayRect = (RectTransform)overlayTr;
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;

            overlayImage = overlayTr.GetComponent<Image>();
            overlayImage.sprite = DiscSprite(StyleForId(id));
            overlayImage.type = Image.Type.Filled;
            overlayImage.fillMethod = Image.FillMethod.Radial360;
            overlayImage.fillOrigin = (int)Image.Origin360.Top;
            overlayImage.fillClockwise = false;
            overlayImage.fillAmount = 0f;
            overlayImage.color = CooldownOverlayColor;
            overlayImage.preserveAspect = true;
            overlayImage.raycastTarget = false;
            overlayImage.enabled = false;

            Transform timerTr = button.transform.Find(CooldownTimerName);
            if (timerTr == null)
            {
                var timerObj = new GameObject(CooldownTimerName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
                timerObj.layer = button.gameObject.layer;
                timerTr = timerObj.transform;
                timerTr.SetParent(button.transform, false);
            }
            var timerRect = (RectTransform)timerTr;
            timerRect.anchorMin = CooldownTimerAnchorMin;
            timerRect.anchorMax = CooldownTimerAnchorMax;
            timerRect.offsetMin = Vector2.zero;
            timerRect.offsetMax = Vector2.zero;

            int maxFont = id == SpikeInputAdapter.UiJump ? PrimaryCooldownFontSize : SecondaryCooldownFontSize;
            timerText = timerTr.GetComponent<Text>();
            timerText.font = LabelFont();
            timerText.fontStyle = FontStyle.Bold;
            timerText.fontSize = maxFont;
            timerText.resizeTextForBestFit = true;
            timerText.resizeTextMinSize = MinimumFontSize;
            timerText.resizeTextMaxSize = maxFont;
            timerText.alignment = TextAnchor.MiddleCenter;
            timerText.color = CooldownTimerColor;
            timerText.raycastTarget = false;
            timerText.text = string.Empty;
            timerText.enabled = false;

            overlayTr.SetAsLastSibling();
            timerTr.SetAsLastSibling();
        }

        internal static Color32 GetMainLabelColor() => LabelColor;

        internal static Sprite PrimarySprite(bool spike)
        {
            return DiscSprite(spike ? SpikeStyle : JumpStyle);
        }

        private static Font LabelFont()
        {
            if (labelFont == null)
            {
                labelFont = Spike.UI.Meta.SpikeMetaVisualFactory.GetBoldFont();
                if (labelFont == null)
                {
                    labelFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }
            }
            return labelFont;
        }

        private static Sprite DiscSprite(int style)
        {
            if (DiscSprites[style] != null) return DiscSprites[style];
            var texture = new Texture2D(DiscResolution, DiscResolution, TextureFormat.RGBA32, false);
            texture.name = "Action Disc " + style;
            texture.hideFlags = HideFlags.HideAndDontSave;
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[DiscResolution * DiscResolution];
            float half = DiscResolution * 0.5f;
            float radius = half - DiscEdgeInsetPixels;
            float ringInner = radius - DiscRingWidthPixels;
            float subRingOuter = ringInner - 2.5f;
            float subRingInner = subRingOuter - 1.25f;
            Color32 ringCol = RingColors[style];

            for (int y = 0; y < DiscResolution; y++)
            for (int x = 0; x < DiscResolution; x++)
            {
                float dx = x + 0.5f - half;
                float dy = y + 0.5f - half;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                float coverage = Mathf.Clamp01(radius + 0.75f - distance);
                if (coverage <= 0f)
                {
                    pixels[y * DiscResolution + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                float radialT = Mathf.Clamp01(distance / Mathf.Max(1f, ringInner));
                Color32 innerCol = style == SpikeStyle ? SpikeInnerFill : DiscInnerFill;
                Color32 outerCol = style == SpikeStyle ? SpikeOuterFill : DiscOuterFill;
                Color32 baseFill = Color32.Lerp(innerCol, outerCol, radialT * radialT);

                // Subtle top matte-glass highlight inside the Night Ticket medallion
                if (dy > 0f && distance < subRingInner)
                {
                    float gloss = Mathf.Clamp01(dy / subRingInner) * (1f - radialT * 0.65f) * 0.16f;
                    Color32 specTint = style == SpikeStyle
                        ? new Color32(255, 224, 156, 248)
                        : new Color32(226, 232, 240, 244);
                    baseFill = Color32.Lerp(baseFill, specTint, gloss);
                }

                Color32 color = baseFill;
                if (distance >= ringInner)
                {
                    color = ringCol;
                }
                else if (distance >= subRingInner && distance <= subRingOuter)
                {
                    color = Color32.Lerp(baseFill, ringCol, 0.55f);
                }

                color.a = (byte)(color.a * coverage);
                pixels[y * DiscResolution + x] = color;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, DiscResolution, DiscResolution),
                Vector2.one * 0.5f, DiscResolution);
            sprite.name = texture.name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            DiscSprites[style] = sprite;
            return sprite;
        }

        private static int Count(UIButtonInputTest[] controls, int id)
        {
            int count = 0;
            foreach (var control in controls) if (control.ButtonId == id) count++;
            return count;
        }
        private static UIButtonInputTest Find(UIButtonInputTest[] controls, int id)
        {
            foreach (var control in controls) if (control.ButtonId == id) return control;
            return null;
        }
        private static bool Fail(string message, out string error) { error = message; return false; }
    }

    /// <summary>Reacts to committed native state, cooldowns, and selector events; never polls in Update or writes gameplay Transforms.</summary>
    public sealed class SpikeActionHudState : MonoBehaviour
    {
        private const int TrackedButtonCount = 8;
        private const int MaxCachedTenths = 99;
        private const float CooldownVisibleThresholdSec = 0.01f;
        private static readonly int[] TrackedButtonIds =
        {
            SpikeInputAdapter.UiBump,
            SpikeInputAdapter.UiServe,
            SpikeInputAdapter.UiJump,
            SpikeInputAdapter.UiDedicatedSpike,
            SpikeInputAdapter.UiSpikeLight,
            SpikeInputAdapter.UiSpikeMedium,
            SpikeInputAdapter.UiSpikeStrong,
            SpikeInputAdapter.UiSlide
        };
        private static readonly Color StandardReadyColor = Color.white;
        private static readonly Color HoveredOptionColor = Color.white;
        private static readonly Color UnhoveredOptionColor = new Color(0.90f, 0.90f, 0.94f, 0.92f);
        private static readonly Color CooldownDimColor = new Color(0.64f, 0.67f, 0.74f, 0.92f);
        private static readonly Color HoveredCooldownDimColor = new Color(0.78f, 0.80f, 0.86f, 0.96f);
        private static readonly Color ResetLockedSpikeDimColor = new Color(0.55f, 0.58f, 0.65f, P02ActionButtonBootstrap.ServeUnavailableAlpha);
        private static readonly Color32 HoveredOutlineColor = new Color32(255, 228, 140, 240);
        private static readonly string[] CooldownTenthsLabels = BuildCooldownTenthsLabels();

        private struct CooldownButtonSlot
        {
            public int buttonId;
            public bool isSpikeOption;
            public SpikeAction optionAction;
            public Image baseImage;
            public Outline outline;
            public Image overlayImage;
            public Text timerText;
            public Text mainLabel;
            public int lastTenths;
        }

        private SpikeInputAdapter adapter;
        private UIButtonInputTest primary;
        private Text primaryLabel;
        private Image primaryImage;
        private Image primaryIconImage;
        private Image primaryOverlayImage;
        private UIButtonInputTest dedicatedSpike;
        private Image dedicatedSpikeIconImage;
        private Text dedicatedSpikeLabel;
        private bool lastDedicatedSpikeAvailable = true;
        private UIButtonInputTest serveButton;
        private Image serveImage;
        private Image serveIconImage;
        private Text serveLabel;
        private bool lastServeAvailable = true;
        private Sprite jumpSprite;
        private Sprite spikeSprite;
        private bool selectorSubscribed;
        private SpikeAction? hoveredOption;
        private readonly UIButtonInputTest[] options = new UIButtonInputTest[3];
        private UIButtonInputTest bumpButton;
        private Text bumpLabel;
        private UIButtonInputTest slideButton;
        private Text slideLabel;
        private readonly Text[] optionLabels = new Text[3];
        private Spike.Meta.SpikeSettingsService subscribedLangService;
        private readonly CooldownButtonSlot[] cooldownSlots = new CooldownButtonSlot[TrackedButtonCount];
        private int configuredSlotCount;
        private SimulationDataTable table;

        private static string[] BuildCooldownTenthsLabels()
        {
            var labels = new string[MaxCachedTenths + 1];
            for (int i = 0; i <= MaxCachedTenths; i++)
            {
                labels[i] = (i * 0.1f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "s";
            }
            return labels;
        }

        public void Configure(SpikeInputAdapter input, UIButtonInputTest jump, UIButtonInputTest light,
            UIButtonInputTest medium, UIButtonInputTest strong)
        {
            UIButtonInputTest[] allButtons = null;
            if (jump != null)
            {
                var canvas = jump.GetComponentInParent<Canvas>();
                if (canvas != null)
                {
                    allButtons = canvas.GetComponentsInChildren<UIButtonInputTest>(true);
                }
            }
            if (allButtons == null || allButtons.Length == 0)
            {
                allButtons = new[] { jump, light, medium, strong };
            }
            Configure(input, allButtons);
        }

        internal void Configure(SpikeInputAdapter input, UIButtonInputTest[] allButtons)
        {
            UnsubscribeSelector();
            adapter = input;
            primary = FindById(allButtons, SpikeInputAdapter.UiJump);
            primaryLabel = P02ActionButtonBootstrap.FindMainLabel(primary);
            primaryImage = primary != null ? primary.GetComponent<Image>() : null;
            Transform primIconTr = primary != null ? primary.transform.Find(P02ActionButtonBootstrap.ActionIconName) : null;
            primaryIconImage = primIconTr != null ? primIconTr.GetComponent<Image>() : null;
            dedicatedSpike = FindById(allButtons, SpikeInputAdapter.UiDedicatedSpike);
            dedicatedSpikeLabel = P02ActionButtonBootstrap.FindMainLabel(dedicatedSpike);
            Transform spikeIconTr = dedicatedSpike != null ? dedicatedSpike.transform.Find(P02ActionButtonBootstrap.ActionIconName) : null;
            dedicatedSpikeIconImage = spikeIconTr != null ? spikeIconTr.GetComponent<Image>() : null;
            lastDedicatedSpikeAvailable = true;
            serveButton = FindById(allButtons, SpikeInputAdapter.UiServe);
            serveImage = serveButton != null ? serveButton.GetComponent<Image>() : null;
            serveLabel = P02ActionButtonBootstrap.FindMainLabel(serveButton);
            Transform serveIconTr = serveButton != null ? serveButton.transform.Find(P02ActionButtonBootstrap.ActionIconName) : null;
            serveIconImage = serveIconTr != null ? serveIconTr.GetComponent<Image>() : null;
            lastServeAvailable = true;
            jumpSprite = P02ActionButtonBootstrap.PrimarySprite(false);
            spikeSprite = P02ActionButtonBootstrap.PrimarySprite(true);
            options[0] = FindById(allButtons, SpikeInputAdapter.UiSpikeLight);
            options[1] = FindById(allButtons, SpikeInputAdapter.UiSpikeMedium);
            options[2] = FindById(allButtons, SpikeInputAdapter.UiSpikeStrong);
            for (int i = 0; i < 3; i++) optionLabels[i] = P02ActionButtonBootstrap.FindMainLabel(options[i]);
            bumpButton = FindById(allButtons, SpikeInputAdapter.UiBump);
            bumpLabel = P02ActionButtonBootstrap.FindMainLabel(bumpButton);
            slideButton = FindById(allButtons, SpikeInputAdapter.UiSlide);
            slideLabel = P02ActionButtonBootstrap.FindMainLabel(slideButton);

            configuredSlotCount = 0;
            primaryOverlayImage = null;
            for (int i = 0; i < TrackedButtonIds.Length; i++)
            {
                int btnId = TrackedButtonIds[i];
                UIButtonInputTest btn = FindById(allButtons, btnId);
                if (btn == null) continue;

                P02ActionButtonBootstrap.BuildOrCacheCooldownWidgets(btn, btnId, out Image overlay, out Text timer);
                bool isOption = btnId >= SpikeInputAdapter.UiSpikeLight && btnId <= SpikeInputAdapter.UiSpikeStrong;
                SpikeAction optAction = btnId == SpikeInputAdapter.UiSpikeLight ? SpikeAction.SpikeLight :
                                        btnId == SpikeInputAdapter.UiSpikeMedium ? SpikeAction.SpikeMedium :
                                        SpikeAction.SpikeStrong;
                if (btnId == SpikeInputAdapter.UiJump)
                {
                    primaryOverlayImage = overlay;
                }

                cooldownSlots[configuredSlotCount++] = new CooldownButtonSlot
                {
                    buttonId = btnId,
                    isSpikeOption = isOption,
                    optionAction = optAction,
                    baseImage = btn.GetComponent<Image>(),
                    outline = btn.GetComponent<Outline>(),
                    overlayImage = overlay,
                    timerText = timer,
                    mainLabel = P02ActionButtonBootstrap.FindMainLabel(btn),
                    lastTenths = -1
                };
            }

            hoveredOption = adapter != null ? adapter.HoveredSpikeOption : null;
            SubscribeSelector();
            ShowSelector((adapter != null && adapter.SelectorOpen) || UIButtonInputTest.IsLayoutEditMode);
            BindTable();
            UpdatePrimaryLabel();
            UpdateDedicatedSpikeLabel();
            UpdateServeAvailabilityVisual(force: true);
            RefreshCooldownAndHoverVisuals();
        }

        public bool IsServeVisuallyAvailable => lastServeAvailable;
        public bool IsDedicatedSpikeVisuallyAvailable => lastDedicatedSpikeAvailable;

        public bool TryGetCooldownVisual(int buttonId, out Image overlayImage, out Text timerText)
        {
            for (int i = 0; i < configuredSlotCount; i++)
            {
                if (cooldownSlots[i].buttonId == buttonId)
                {
                    overlayImage = cooldownSlots[i].overlayImage;
                    timerText = cooldownSlots[i].timerText;
                    return overlayImage != null && timerText != null;
                }
            }
            overlayImage = null;
            timerText = null;
            return false;
        }

        private static UIButtonInputTest FindById(UIButtonInputTest[] buttons, int id)
        {
            if (buttons == null) return null;
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] != null && buttons[i].ButtonId == id)
                    return buttons[i];
            }
            return null;
        }

        private void OnEnable()
        {
            BindTable();
            SubscribeSelector();
            hoveredOption = adapter != null ? adapter.HoveredSpikeOption : null;
            ShowSelector((adapter != null && adapter.SelectorOpen) || UIButtonInputTest.IsLayoutEditMode);
            UpdatePrimaryLabel();
            UpdateDedicatedSpikeLabel();
            UpdateServeAvailabilityVisual(force: true);
            RefreshCooldownAndHoverVisuals();
        }

        private void OnDisable()
        {
            UnsubscribeSelector();
            UnbindTable();
        }

        private void OnDestroy()
        {
            UnsubscribeSelector();
            UnbindTable();
        }

        private void SubscribeSelector()
        {
            if (selectorSubscribed || !isActiveAndEnabled) return;
            if (adapter != null)
            {
                adapter.OnSpikeSelectorChanged += ShowSelector;
                adapter.OnHoveredSpikeOptionChanged += OnHoveredOptionChanged;
                adapter.OnActiveDedicatedSpikeActionChanged += OnActiveDedicatedSpikeChanged;
            }
            UIButtonInputTest.LayoutEditModeChanged += OnLayoutEditModeChanged;
            subscribedLangService = Spike.Meta.SpikeSettingsService.Instance;
            if (subscribedLangService != null)
            {
                subscribedLangService.OnLanguageChanged -= HandleLanguageChanged;
                subscribedLangService.OnLanguageChanged += HandleLanguageChanged;
            }
            selectorSubscribed = true;
            RefreshAllLocalizedCaptions();
        }

        private void UnsubscribeSelector()
        {
            if (!selectorSubscribed) return;
            if (adapter != null)
            {
                adapter.OnSpikeSelectorChanged -= ShowSelector;
                adapter.OnHoveredSpikeOptionChanged -= OnHoveredOptionChanged;
                adapter.OnActiveDedicatedSpikeActionChanged -= OnActiveDedicatedSpikeChanged;
            }
            UIButtonInputTest.LayoutEditModeChanged -= OnLayoutEditModeChanged;
            if (subscribedLangService != null)
            {
                subscribedLangService.OnLanguageChanged -= HandleLanguageChanged;
                subscribedLangService = null;
            }
            selectorSubscribed = false;
        }

        private void HandleLanguageChanged(string _)
        {
            RefreshAllLocalizedCaptions();
        }

        private void RefreshAllLocalizedCaptions()
        {
            UpdatePrimaryLabel();
            UpdateDedicatedSpikeLabel();
            if (serveLabel != null) serveLabel.text = P02ActionButtonBootstrap.GetLocalizedButtonLabel(SpikeInputAdapter.UiServe, false);
            if (bumpLabel != null) bumpLabel.text = P02ActionButtonBootstrap.GetLocalizedButtonLabel(SpikeInputAdapter.UiBump, false);
            if (slideLabel != null) slideLabel.text = P02ActionButtonBootstrap.GetLocalizedButtonLabel(SpikeInputAdapter.UiSlide, false);
            if (optionLabels[0] != null) optionLabels[0].text = P02ActionButtonBootstrap.GetSpikeActionDisplayName(SpikeAction.SpikeLight);
            if (optionLabels[1] != null) optionLabels[1].text = P02ActionButtonBootstrap.GetSpikeActionDisplayName(SpikeAction.SpikeMedium);
            if (optionLabels[2] != null) optionLabels[2].text = P02ActionButtonBootstrap.GetSpikeActionDisplayName(SpikeAction.SpikeStrong);
        }

        private void UnbindTable()
        {
            if (table != null)
            {
                table.OnSnapshotCommitted -= OnSnapshot;
                table = null;
            }
        }

        private void OnHoveredOptionChanged(SpikeAction? option)
        {
            hoveredOption = option;
            UpdateDedicatedSpikeLabel();
            RefreshCooldownAndHoverVisuals();
        }

        private void OnActiveDedicatedSpikeChanged(SpikeAction action)
        {
            UpdateDedicatedSpikeLabel();
            RefreshCooldownAndHoverVisuals();
        }

        private void OnLayoutEditModeChanged(bool editMode)
        {
            ShowSelector((adapter != null && adapter.SelectorOpen) || editMode);
            UpdateServeAvailabilityVisual(force: true);
        }

        private void BindTable()
        {
            var current = SimulationDataTable.Instance;
            if (current == null && adapter != null)
            {
                current = adapter.GetComponent<SimulationDataTable>();
            }
            if (current == table) return;
            if (table != null) table.OnSnapshotCommitted -= OnSnapshot;
            table = current;
            if (table != null) table.OnSnapshotCommitted += OnSnapshot;
        }

        private void OnSnapshot(ulong tick)
        {
            UpdatePrimaryLabel();
            UpdateDedicatedSpikeLabel();
            UpdateServeAvailabilityVisual(force: false);
            RefreshCooldownAndHoverVisuals();
        }

        private void UpdateServeAvailabilityVisual(bool force)
        {
            SimulationEntityRecord ball = default;
            bool hasBallGameplayState = !UIButtonInputTest.IsLayoutEditMode &&
                                        table != null &&
                                        table.IsInitialized &&
                                        table.TryGetEntity(SimulationDataTable.ENTITY_BALL, out ball) &&
                                        ball.hasBallGameplayState;
            bool serveAvailable = !hasBallGameplayState || ball.stateFrame == 0;
            bool spikeAvailable = !hasBallGameplayState || ball.stateFrame != 0 || (adapter != null && adapter.SelectorOpen);

            UpdateDedicatedSpikeAvailabilityVisual(spikeAvailable, force);

            if (serveButton == null) return;
            bool inTestInjection = SpikeInputAdapter.IsAnyInjectionExclusiveActive;
            bool hideServeDuringRally = !serveAvailable && !UIButtonInputTest.IsLayoutEditMode && !inTestInjection;
            if (!force && serveAvailable == lastServeAvailable)
            {
                // Still ensure raycast/alpha matches contextual rally hide state
                if (serveImage != null && hideServeDuringRally && serveImage.color.a > 0.001f) force = true;
                if (!force) return;
            }
            lastServeAvailable = serveAvailable;

            float alpha = serveAvailable ? 1f : (hideServeDuringRally ? 0f : P02ActionButtonBootstrap.ServeUnavailableAlpha);
            if (serveImage != null)
            {
                Color baseCol = StandardReadyColor;
                baseCol.a *= alpha;
                serveImage.color = baseCol;
                serveImage.raycastTarget = !hideServeDuringRally;
            }
            Outline serveOutline = serveButton.GetComponent<Outline>();
            if (serveOutline != null)
            {
                serveOutline.enabled = !hideServeDuringRally;
            }
            if (serveIconImage != null)
            {
                Color iconCol = P02ActionButtonBootstrap.GetActionIconTint(SpikeInputAdapter.UiServe, false);
                iconCol.a *= alpha;
                serveIconImage.color = iconCol;
            }
            if (serveLabel != null)
            {
                Color lblCol = P02ActionButtonBootstrap.GetMainLabelColor();
                lblCol.a *= alpha;
                serveLabel.color = lblCol;
            }
        }

        private void UpdateDedicatedSpikeAvailabilityVisual(bool spikeAvailable, bool force)
        {
            if (dedicatedSpike == null) return;
            bool hideSpikeDuringPreServe = !spikeAvailable && !UIButtonInputTest.IsLayoutEditMode && !SpikeInputAdapter.IsAnyInjectionExclusiveActive;
            if (!force && spikeAvailable == lastDedicatedSpikeAvailable)
            {
                Image dsBgCheck = dedicatedSpike.GetComponent<Image>();
                if (dsBgCheck != null && hideSpikeDuringPreServe && dsBgCheck.color.a > 0.001f) force = true;
                if (!force) return;
            }
            lastDedicatedSpikeAvailable = spikeAvailable;

            float alpha = spikeAvailable ? 1f : (hideSpikeDuringPreServe ? 0f : P02ActionButtonBootstrap.ServeUnavailableAlpha);
            Image dsBg = dedicatedSpike.GetComponent<Image>();
            if (dsBg != null)
            {
                dsBg.raycastTarget = !hideSpikeDuringPreServe;
                if (hideSpikeDuringPreServe) dsBg.color = new Color(0f, 0f, 0f, 0f);
            }
            Outline dsOutline = dedicatedSpike.GetComponent<Outline>();
            if (dsOutline != null)
            {
                dsOutline.enabled = !hideSpikeDuringPreServe;
            }
            SpikeAction displayedAction = adapter != null
                ? (adapter.HoveredSpikeOption ?? adapter.ActiveDedicatedSpikeAction)
                : SpikeAction.SpikeMedium;
            if (dedicatedSpikeIconImage != null)
            {
                dedicatedSpikeIconImage.sprite = P02ActionButtonBootstrap.GetSpikeActionIconSprite(displayedAction);
                Color iconCol = P02ActionButtonBootstrap.GetSpikeActionIconTint(displayedAction);
                iconCol.a *= alpha;
                dedicatedSpikeIconImage.color = iconCol;
            }
            if (dedicatedSpikeLabel != null)
            {
                Color lblCol = P02ActionButtonBootstrap.GetMainLabelColor();
                lblCol.a *= alpha;
                dedicatedSpikeLabel.color = lblCol;
            }
        }

        private void UpdatePrimaryLabel()
        {
            if (primary == null) return;
            bool spike = adapter != null && adapter.PrimaryIsSpike;
            if (primaryLabel != null) primaryLabel.text = P02ActionButtonBootstrap.GetLocalizedButtonLabel(SpikeInputAdapter.UiJump, spike);
            Sprite activeSprite = spike ? spikeSprite : jumpSprite;
            if (primaryImage != null) primaryImage.sprite = activeSprite;
            if (primaryOverlayImage != null) primaryOverlayImage.sprite = activeSprite;
            if (primaryIconImage != null)
            {
                primaryIconImage.sprite = P02ActionButtonBootstrap.GetActionIconSprite(SpikeInputAdapter.UiJump, spike);
                primaryIconImage.color = P02ActionButtonBootstrap.GetActionIconTint(SpikeInputAdapter.UiJump, spike);
            }
        }

        private void UpdateDedicatedSpikeLabel()
        {
            bool fanOpen = adapter != null && adapter.SelectorOpen && !UIButtonInputTest.IsLayoutEditMode;
            SpikeAction displayedAction = adapter != null
                ? (adapter.HoveredSpikeOption ?? adapter.ActiveDedicatedSpikeAction)
                : SpikeAction.SpikeMedium;
            if (dedicatedSpikeLabel != null)
            {
                // While the 3-way Spike Fan (NHẸ / VỪA / MẠNH) is open, show "CHỌN / SELECT" on the held center anchor
                // so two identical "VỪA" / "MEDIUM" labels never appear simultaneously!
                dedicatedSpikeLabel.text = fanOpen
                    ? Spike.Meta.SpikeLocalization.Tr("CHỌN", "SELECT")
                    : P02ActionButtonBootstrap.GetSpikeActionDisplayName(displayedAction);
            }
            if (dedicatedSpikeIconImage != null)
            {
                bool hidePreServe = !lastDedicatedSpikeAvailable && !UIButtonInputTest.IsLayoutEditMode && !SpikeInputAdapter.IsAnyInjectionExclusiveActive;
                dedicatedSpikeIconImage.sprite = P02ActionButtonBootstrap.GetSpikeActionIconSprite(displayedAction);
                float alpha = lastDedicatedSpikeAvailable ? 1f : (hidePreServe ? 0f : P02ActionButtonBootstrap.ServeUnavailableAlpha);
                Color iconCol = P02ActionButtonBootstrap.GetSpikeActionIconTint(displayedAction);
                iconCol.a *= alpha;
                dedicatedSpikeIconImage.color = iconCol;
            }
        }

        private void RefreshCooldownAndHoverVisuals()
        {
            for (int i = 0; i < configuredSlotCount; i++)
            {
                ref CooldownButtonSlot slot = ref cooldownSlots[i];
                bool onCooldown = false;
                float remainSec = 0f;
                float normalizedFill = 0f;

                if (slot.buttonId != SpikeInputAdapter.UiServe && adapter != null)
                {
                    onCooldown = adapter.TryGetButtonCooldown(slot.buttonId, out remainSec, out normalizedFill) &&
                                 normalizedFill > 0f;
                }

                if (slot.overlayImage != null)
                {
                    if (onCooldown)
                    {
                        slot.overlayImage.fillAmount = normalizedFill;
                        if (!slot.overlayImage.enabled) slot.overlayImage.enabled = true;
                    }
                    else if (slot.overlayImage.enabled || slot.overlayImage.fillAmount > 0f)
                    {
                        slot.overlayImage.fillAmount = 0f;
                        slot.overlayImage.enabled = false;
                    }
                }

                if (slot.timerText != null)
                {
                    bool showTimer = onCooldown && remainSec > CooldownVisibleThresholdSec;
                    if (showTimer)
                    {
                        int tenths = Mathf.Clamp(Mathf.CeilToInt(remainSec * 10f), 1, MaxCachedTenths);
                        if (slot.lastTenths != tenths)
                        {
                            slot.lastTenths = tenths;
                            slot.timerText.text = CooldownTenthsLabels[tenths];
                        }
                        if (!slot.timerText.enabled) slot.timerText.enabled = true;
                    }
                    else if (slot.timerText.enabled)
                    {
                        slot.timerText.enabled = false;
                        slot.lastTenths = -1;
                    }
                    if (slot.mainLabel != null && slot.mainLabel.enabled == showTimer)
                    {
                        slot.mainLabel.enabled = !showTimer;
                    }
                }

                bool isHovered = slot.isSpikeOption && hoveredOption.HasValue && hoveredOption.Value == slot.optionAction;
                if (slot.outline != null && slot.isSpikeOption)
                {
                    if (isHovered)
                    {
                        slot.outline.effectColor = HoveredOutlineColor;
                        if (!slot.outline.enabled) slot.outline.enabled = true;
                    }
                    else if (slot.outline.enabled)
                    {
                        slot.outline.enabled = false;
                    }
                }

                if (slot.baseImage != null && slot.buttonId != SpikeInputAdapter.UiServe)
                {
                    Color targetColor;
                    if (slot.isSpikeOption)
                    {
                        targetColor = onCooldown
                            ? (isHovered ? HoveredCooldownDimColor : CooldownDimColor)
                            : (isHovered ? HoveredOptionColor : UnhoveredOptionColor);
                    }
                    else if (slot.buttonId == SpikeInputAdapter.UiDedicatedSpike && !lastDedicatedSpikeAvailable)
                    {
                        bool hidePreServe = !UIButtonInputTest.IsLayoutEditMode && !SpikeInputAdapter.IsAnyInjectionExclusiveActive;
                        targetColor = hidePreServe ? new Color(0f, 0f, 0f, 0f) : ResetLockedSpikeDimColor;
                        slot.baseImage.raycastTarget = !hidePreServe;
                        if (slot.outline != null) slot.outline.enabled = !hidePreServe;
                    }
                    else
                    {
                        if (slot.buttonId == SpikeInputAdapter.UiDedicatedSpike)
                        {
                            slot.baseImage.raycastTarget = true;
                            if (slot.outline != null && !slot.outline.enabled) slot.outline.enabled = true;
                        }
                        targetColor = onCooldown ? CooldownDimColor : StandardReadyColor;
                    }

                    if (slot.baseImage.color != targetColor)
                    {
                        slot.baseImage.color = targetColor;
                    }
                }
            }
        }

        private void ShowSelector(bool visible)
        {
            bool effectiveVisible = visible || UIButtonInputTest.IsLayoutEditMode;
            for (int i = 0; i < options.Length; i++)
            {
                if (options[i] != null) options[i].gameObject.SetActive(effectiveVisible);
            }
            UpdateDedicatedSpikeLabel();
            UpdateServeAvailabilityVisual(force: true);
            RefreshCooldownAndHoverVisuals();
        }
    }
}

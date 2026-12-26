using System;
using System.Collections;
using System.Collections.Generic;
using Spike.Meta;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Spike.UI.Meta
{
    public sealed class SpikeSceneSlideTransition : MonoBehaviour
    {
        public const int ShutterSortingOrder = 999;

        private const float SlantTan = 0.230868f; // tan(13 deg)
        private const float AntiAliasFeatherPx = 2.0f;
        private const float CenterSeamOverlapPx = 24f;
        private const float LobbyBgmFadeOutDuration = 0.25f;

        private const float MenuInDuration = 0.11f;
        private const float MenuOutDuration = 0.13f;

        private const float CutInSlamDuration = 0.16f;
        private const float CutInHoldDuration = 0.06f;
        private const float CutInSplitDuration = 0.16f;
        private const float MaxTransitionFrameStepSeconds = 0.033f;
        private const string TempTransitionSwapSceneName = "SpikeTransitionSwap";

        private static readonly Color ObsidianTopColor = new Color32(19, 23, 32, 255);      // #131720
        private static readonly Color ObsidianBottomColor = new Color32(11, 13, 18, 255);   // #0B0D12
        private static readonly Color GraphiteTopColor = new Color32(28, 34, 46, 255);
        private static readonly Color GraphiteBottomColor = new Color32(18, 22, 31, 255);
        private static readonly Color AmberGoldColor = new Color32(196, 145, 58, 165);      // Softened muted gold (anti-glare)
        private static readonly Color AmberSoftGlowColor = new Color(196f / 255f, 145f / 255f, 58f / 255f, 0.08f);
        private static readonly Color CinnabarColor = new Color32(184, 72, 58, 175);        // Softened muted cinnabar
        private static readonly Color IvoryWhiteColor = new Color32(226, 223, 216, 235);    // Warm low-glare ivory
        private static readonly Color IvoryPinColor = new Color(226f / 255f, 223f / 255f, 216f / 255f, 0.28f);

        private static SpikeSceneSlideTransition instance;
        private static string pendingAdditiveActivationSceneName;

        public static bool ForceImmediateLoadForTests { get; set; }

        private Canvas shutterCanvas;
        private Camera fallbackSwapCamera;
        private AudioListener fallbackSwapAudioListener;
        private RectTransform shutterRoot;
        private Image clickBlocker;

        // Tier 1: Fast slanted sweep for Meta-to-Meta navigation
        private GameObject menuSwipeRoot;
        private RectTransform mainObsidianVeilRect;
        private RectTransform midGraphiteBladeRect;
        private RectTransform leadingAmberSlashRect;
        private RectTransform leadingAmberGlowRect;

        // Tier 2: Opposing diagonal cut-in for Match / Stage entry & reset
        private GameObject matchCutInRoot;
        private RectTransform leftShutterBladeRect;
        private RectTransform rightShutterBladeRect;
        private SlantedBladeGraphic leftInnerTrim;
        private SlantedBladeGraphic rightInnerTrim;
        private RectTransform leftInnerTrimRect;
        private RectTransform rightInnerTrimRect;
        private RectTransform leftInnerPinRect;
        private RectTransform rightInnerPinRect;

        private RectTransform matchEmblemRect;
        private CanvasGroup matchEmblemGroup;
        private RectTransform volleyballIconRect;
        private RectTransform impactRingRect;
        private Image impactRingImage;
        private Text matchTitleText;
        private RectTransform amberRuleRect;

        private float cachedWidth = 1920f;
        private float cachedHeight = 1080f;
        private float cachedSlantSpan = 249.337f;
        private float cachedMenuBladeWidth = 2400f;
        private float cachedCutBladeWidth = 1600f;

        private bool isSlidingIn;
        private Coroutine activeRoutine;

        public bool IsTransitionActive => isSlidingIn;
        public Canvas ShutterCanvas => shutterCanvas;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            instance = null;
            pendingAdditiveActivationSceneName = null;
            ForceImmediateLoadForTests = false;
            SceneManager.sceneLoaded -= OnPrioritySceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void EnsureHookRegistered()
        {
            SceneManager.sceneLoaded -= OnPrioritySceneLoaded;
            SceneManager.sceneLoaded += OnPrioritySceneLoaded;

            SpikeMetaSession.CustomSceneLoader = (sceneName, slideRightToLeft) =>
            {
                if (ShouldUseImmediateFastPath())
                {
                    return false;
                }

                LoadSceneWithSlide(sceneName, slideRightToLeft);
                return true;
            };
        }

        private static void OnPrioritySceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Additive &&
                !string.IsNullOrEmpty(pendingAdditiveActivationSceneName) &&
                scene.IsValid() &&
                string.Equals(scene.name, pendingAdditiveActivationSceneName, StringComparison.OrdinalIgnoreCase))
            {
                pendingAdditiveActivationSceneName = null;
                SceneManager.SetActiveScene(scene);
            }
        }

        public static AsyncOperation BeginPreloadAdditiveScene(string resolvedSceneName)
        {
            if (string.IsNullOrWhiteSpace(resolvedSceneName))
            {
                return null;
            }

            EnsureHookRegistered();
            pendingAdditiveActivationSceneName = resolvedSceneName;
            AsyncOperation preloadOp = SceneManager.LoadSceneAsync(resolvedSceneName, LoadSceneMode.Additive);
            if (preloadOp != null)
            {
                preloadOp.allowSceneActivation = false;
            }
            return preloadOp;
        }

        public static bool ShouldUseImmediateFastPath()
        {
            return ForceImmediateLoadForTests || !Application.isPlaying;
        }

        public static SpikeSceneSlideTransition EnsureInstance()
        {
            if (instance != null)
            {
                instance.EnsureBuilt();
                return instance;
            }

            SpikeSceneSlideTransition existing = FindObjectOfType<SpikeSceneSlideTransition>();
            if (existing != null)
            {
                instance = existing;
                instance.EnsureBuilt();
                return instance;
            }

            GameObject go = new GameObject("[SpikeSceneSlideTransition]");
            if (Application.isPlaying)
            {
                DontDestroyOnLoad(go);
            }

            instance = go.AddComponent<SpikeSceneSlideTransition>();
            instance.EnsureBuilt();
            return instance;
        }

        public static void LoadSceneWithSlide(string sceneName, bool slideRightToLeft = true, Action beforeLoad = null)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                return;
            }

            string targetSceneName = SpikeMetaSession.ResolveLoadableCourtSceneName(sceneName);
            bool headingToCourt = SpikeMetaSession.IsCourtSceneName(targetSceneName) || SpikeMetaSession.IsCourtSceneName(sceneName);

            if (ShouldUseImmediateFastPath())
            {
                beforeLoad?.Invoke();
                SceneManager.LoadScene(targetSceneName);
                return;
            }

            SpikeSceneSlideTransition transition = EnsureInstance();
            if (transition.isSlidingIn)
            {
                return;
            }

            if (headingToCourt)
            {
                bool isPvp = SpikeMetaSession.Mode == MetaMatchMode.PvP;
                string cutInLabel = ResolveMatchCutInLabel(targetSceneName, null);
                transition.StartTransitionCoroutine(transition.RunMatchCutInAsyncRoutine(
                    slideRightToLeft,
                    cutInLabel,
                    isPvp,
                    stopLobbyBgm: true,
                    onCoveredAsync: () => transition.ExecuteSeamlessAdditiveSceneSwapRoutine(
                        targetSceneName,
                        preloadedAdditiveOp: null,
                        beforeActivate: () =>
                        {
                            Time.timeScale = 1f;
                            SpikeSceneTransitionCleaner.PurgeBeforeSceneOrMatchSwitch(unloadUnusedAssets: false, isInPlaceCourtSwitch: false);
                            beforeLoad?.Invoke();
                        })));
            }
            else
            {
                transition.StartTransitionCoroutine(transition.RunMenuSwipeAsyncRoutine(
                    slideRightToLeft,
                    onCoveredAsync: () => transition.ExecuteSeamlessAdditiveSceneSwapRoutine(
                        targetSceneName,
                        preloadedAdditiveOp: null,
                        beforeActivate: () =>
                        {
                            Time.timeScale = 1f;
                            SpikeSceneTransitionCleaner.PurgeBeforeSceneOrMatchSwitch(unloadUnusedAssets: false, isInPlaceCourtSwitch: false);
                            beforeLoad?.Invoke();
                        })));
            }
        }

        public static void PlayShutterWipe(string caption, bool slideRightToLeft = true, Action onCovered = null)
        {
            if (ShouldUseImmediateFastPath())
            {
                Time.timeScale = 1f;
                onCovered?.Invoke();
                return;
            }

            SpikeSceneSlideTransition transition = EnsureInstance();
            if (transition.isSlidingIn)
            {
                return;
            }

            bool isPvp = SpikeMetaSession.Mode == MetaMatchMode.PvP;
            string resolvedLabel = ResolveMatchCutInLabel(null, caption);
            transition.StartTransitionCoroutine(transition.RunMatchCutInRoutine(
                slideRightToLeft,
                resolvedLabel,
                isPvp,
                stopLobbyBgm: false,
                onCovered: () =>
                {
                    SpikeSceneTransitionCleaner.PurgeBeforeSceneOrMatchSwitch(unloadUnusedAssets: false, isInPlaceCourtSwitch: true);
                    onCovered?.Invoke();
                }));
        }

        public static void PlayInPlaceCourtShutter(Action onCovered, bool slideRightToLeft = true, string statusLabel = "LOADING COURT...")
        {
            if (ShouldUseImmediateFastPath())
            {
                Time.timeScale = 1f;
                onCovered?.Invoke();
                return;
            }

            SpikeSceneSlideTransition transition = EnsureInstance();
            if (transition.isSlidingIn)
            {
                return;
            }

            bool isPvp = SpikeMetaSession.Mode == MetaMatchMode.PvP;
            string resolvedLabel = ResolveMatchCutInLabel(null, statusLabel);
            transition.StartTransitionCoroutine(transition.RunMatchCutInRoutine(
                slideRightToLeft,
                resolvedLabel,
                isPvp,
                stopLobbyBgm: false,
                onCovered: () =>
                {
                    SpikeSceneTransitionCleaner.PurgeBeforeSceneOrMatchSwitch(unloadUnusedAssets: false, isInPlaceCourtSwitch: true);
                    onCovered?.Invoke();
                }));
        }

        public static bool PlayPreMatchAsyncActivationCutIn(
            string explicitCaption,
            bool isPvp,
            bool slideRightToLeft,
            Func<IEnumerator> onCoveredAsyncActivation,
            Action onCompleted = null)
        {
            SpikeSceneSlideTransition transition = EnsureInstance();
            if (transition.isSlidingIn)
            {
                return false;
            }

            string resolvedLabel = ResolveMatchCutInLabel(null, explicitCaption);
            transition.StartTransitionCoroutine(transition.RunPreMatchAsyncCutInRoutine(
                slideRightToLeft,
                resolvedLabel,
                isPvp,
                onCoveredAsyncActivation,
                onCompleted));
            return true;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                if (Application.isPlaying)
                {
                    Destroy(gameObject);
                }
                else
                {
                    DestroyImmediate(gameObject);
                }
                return;
            }

            instance = this;
            if (Application.isPlaying)
            {
                DontDestroyOnLoad(gameObject);
            }

            EnsureBuilt();
        }

        private void EnsureBuilt()
        {
            if (shutterCanvas != null)
            {
                return;
            }

            shutterCanvas = SpikeMetaVisualFactory.CreateMetaCanvas("ShutterCanvas", transform, ShutterSortingOrder);
            shutterRoot = shutterCanvas.GetComponent<RectTransform>();

            clickBlocker = SpikeMetaVisualFactory.CreateImage(
                "ClickBlocker",
                shutterCanvas.transform,
                SpikeMetaVisualFactory.GetWhiteSprite(),
                new Color(0f, 0f, 0f, 0f),
                raycastTarget: false);
            SpikeMetaVisualFactory.StretchFull(clickBlocker.rectTransform);

            BuildMenuSwipeRig();
            BuildMatchCutInRig();
            EnsureFallbackSwapCamera();
            ConfigureRigDimensions();

            shutterCanvas.gameObject.SetActive(false);
        }

        private void EnsureFallbackSwapCamera()
        {
            if (fallbackSwapCamera != null)
            {
                return;
            }

            GameObject camGo = new GameObject("TransitionFallbackCamera", typeof(Camera), typeof(AudioListener));
            camGo.transform.SetParent(transform, false);
            fallbackSwapCamera = camGo.GetComponent<Camera>();
            fallbackSwapCamera.clearFlags = CameraClearFlags.SolidColor;
            fallbackSwapCamera.backgroundColor = ObsidianBottomColor;
            fallbackSwapCamera.cullingMask = 0;
            fallbackSwapCamera.orthographic = true;
            fallbackSwapCamera.orthographicSize = 5f;
            fallbackSwapCamera.depth = -100f;
            fallbackSwapCamera.enabled = false;
            fallbackSwapAudioListener = camGo.GetComponent<AudioListener>();
            fallbackSwapAudioListener.enabled = false;
        }

        public IEnumerator UnloadActiveContentScenesIntoSwapHostRoutine()
        {
            EnsureBuilt();
            EnsureHookRegistered();
            EnsureFallbackSwapCamera();

            if (fallbackSwapCamera != null) fallbackSwapCamera.enabled = true;
            if (fallbackSwapAudioListener != null) fallbackSwapAudioListener.enabled = true;

            Scene tempSwapScene = SceneManager.GetSceneByName(TempTransitionSwapSceneName);
            if (!tempSwapScene.IsValid() || !tempSwapScene.isLoaded)
            {
                tempSwapScene = SceneManager.CreateScene(TempTransitionSwapSceneName);
            }

            var outgoingScenes = new List<Scene>(4);
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene sc = SceneManager.GetSceneAt(i);
                if (sc.IsValid() && sc.isLoaded && sc != tempSwapScene)
                {
                    outgoingScenes.Add(sc);
                }
            }

            for (int i = 0; i < outgoingScenes.Count; i++)
            {
                Scene oldSc = outgoingScenes[i];
                if (!oldSc.IsValid() || !oldSc.isLoaded) continue;
                GameObject[] roots = oldSc.GetRootGameObjects();
                for (int r = 0; r < roots.Length; r++)
                {
                    if (roots[r] != null) roots[r].SetActive(false);
                }
            }

            var unloadOps = new List<AsyncOperation>(outgoingScenes.Count);
            for (int i = 0; i < outgoingScenes.Count; i++)
            {
                Scene oldSc = outgoingScenes[i];
                if (!oldSc.IsValid() || !oldSc.isLoaded) continue;
                AsyncOperation uOp = SceneManager.UnloadSceneAsync(oldSc, UnloadSceneOptions.None);
                if (uOp != null)
                {
                    unloadOps.Add(uOp);
                }
            }

            for (int i = 0; i < unloadOps.Count; i++)
            {
                AsyncOperation uOp = unloadOps[i];
                while (uOp != null && !uOp.isDone)
                {
                    yield return null;
                }
            }
        }

        public IEnumerator CompletePreloadedAdditiveSwapRoutine(
            string targetSceneName,
            AsyncOperation preloadedAdditiveOp,
            Action beforeActivate = null)
        {
            EnsureBuilt();
            EnsureHookRegistered();
            EnsureFallbackSwapCamera();

            try
            {
                beforeActivate?.Invoke();
                if (fallbackSwapAudioListener != null)
                {
                    fallbackSwapAudioListener.enabled = false;
                }

                pendingAdditiveActivationSceneName = targetSceneName;
                if (preloadedAdditiveOp != null)
                {
                    preloadedAdditiveOp.allowSceneActivation = true;
                    while (!preloadedAdditiveOp.isDone)
                    {
                        yield return null;
                    }
                }
                else
                {
                    AsyncOperation freshOp = SceneManager.LoadSceneAsync(targetSceneName, LoadSceneMode.Additive);
                    while (freshOp != null && !freshOp.isDone)
                    {
                        yield return null;
                    }
                }

                Scene resolvedLoaded = default;
                for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
                {
                    Scene sc = SceneManager.GetSceneAt(i);
                    if (sc.IsValid() && sc.isLoaded &&
                        string.Equals(sc.name, targetSceneName, StringComparison.OrdinalIgnoreCase))
                    {
                        resolvedLoaded = sc;
                        break;
                    }
                }

                if (resolvedLoaded.IsValid() && resolvedLoaded.isLoaded && SceneManager.GetActiveScene() != resolvedLoaded)
                {
                    SceneManager.SetActiveScene(resolvedLoaded);
                }
            }
            finally
            {
                pendingAdditiveActivationSceneName = null;
                if (fallbackSwapAudioListener != null)
                {
                    fallbackSwapAudioListener.enabled = false;
                }
                if (fallbackSwapCamera != null)
                {
                    fallbackSwapCamera.enabled = false;
                }
                Scene tempSwapScene = SceneManager.GetSceneByName(TempTransitionSwapSceneName);
                if (tempSwapScene.IsValid() && tempSwapScene.isLoaded && SceneManager.sceneCount > 1)
                {
                    SceneManager.UnloadSceneAsync(tempSwapScene, UnloadSceneOptions.None);
                }
            }
        }

        public IEnumerator ExecuteSeamlessAdditiveSceneSwapRoutine(
            string targetSceneName,
            AsyncOperation preloadedAdditiveOp,
            Action beforeActivate = null)
        {
            if (preloadedAdditiveOp == null)
            {
                yield return StartCoroutine(UnloadActiveContentScenesIntoSwapHostRoutine());
            }
            yield return StartCoroutine(CompletePreloadedAdditiveSwapRoutine(targetSceneName, preloadedAdditiveOp, beforeActivate));
        }

        private void BuildMenuSwipeRig()
        {
            menuSwipeRoot = new GameObject("MenuSwipeRig", typeof(RectTransform));
            menuSwipeRoot.transform.SetParent(shutterCanvas.transform, false);
            RectTransform rootRect = menuSwipeRoot.GetComponent<RectTransform>();
            SpikeMetaVisualFactory.StretchFull(rootRect);

            // Soft amber atmospheric glow along the leading edge
            SlantedBladeGraphic glow = CreateSlantedBlade("LeadingAmberGlow", rootRect, AmberSoftGlowColor, AmberSoftGlowColor);
            leadingAmberGlowRect = glow.rectTransform;

            // Sharp metallic graphite transition blade trailing the lead slash
            SlantedBladeGraphic graphite = CreateSlantedBlade("MidGraphiteBlade", rootRect, GraphiteTopColor, GraphiteBottomColor);
            midGraphiteBladeRect = graphite.rectTransform;

            // Main obsidian shroud covering the viewport cleanly
            SlantedBladeGraphic veil = CreateSlantedBlade("MainObsidianVeil", rootRect, ObsidianTopColor, ObsidianBottomColor);
            mainObsidianVeilRect = veil.rectTransform;

            // Razor-thin amber accent slash leading the sweep
            SlantedBladeGraphic amberSlash = CreateSlantedBlade("LeadingAmberSlash", rootRect, AmberGoldColor, AmberGoldColor);
            leadingAmberSlashRect = amberSlash.rectTransform;

            menuSwipeRoot.SetActive(false);
        }

        private void BuildMatchCutInRig()
        {
            matchCutInRoot = new GameObject("MatchCutInRig", typeof(RectTransform));
            matchCutInRoot.transform.SetParent(shutterCanvas.transform, false);
            RectTransform rootRect = matchCutInRoot.GetComponent<RectTransform>();
            SpikeMetaVisualFactory.StretchFull(rootRect);

            // Left opposing diagonal blade
            SlantedBladeGraphic leftBlade = CreateSlantedBlade("LeftShutterBlade", rootRect, ObsidianTopColor, ObsidianBottomColor);
            leftShutterBladeRect = leftBlade.rectTransform;

            leftInnerTrim = CreateSlantedBlade("LeftInnerTrim", leftShutterBladeRect, AmberGoldColor, AmberGoldColor);
            leftInnerTrimRect = leftInnerTrim.rectTransform;

            SlantedBladeGraphic leftPin = CreateSlantedBlade("LeftInnerPin", leftShutterBladeRect, IvoryPinColor, IvoryPinColor);
            leftInnerPinRect = leftPin.rectTransform;

            // Right opposing diagonal blade
            SlantedBladeGraphic rightBlade = CreateSlantedBlade("RightShutterBlade", rootRect, ObsidianTopColor, ObsidianBottomColor);
            rightShutterBladeRect = rightBlade.rectTransform;

            rightInnerTrim = CreateSlantedBlade("RightInnerTrim", rightShutterBladeRect, AmberGoldColor, AmberGoldColor);
            rightInnerTrimRect = rightInnerTrim.rectTransform;

            SlantedBladeGraphic rightPin = CreateSlantedBlade("RightInnerPin", rightShutterBladeRect, IvoryPinColor, IvoryPinColor);
            rightInnerPinRect = rightPin.rectTransform;

            // Centered single-line sports cut-in emblem (no subheadings or eyebrows)
            matchEmblemRect = SpikeMetaVisualFactory.CreateAnchoredRect(
                "MatchEmblemGroup",
                rootRect,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(960f, 220f));
            matchEmblemGroup = matchEmblemRect.gameObject.AddComponent<CanvasGroup>();
            matchEmblemGroup.alpha = 0f;
            matchEmblemGroup.interactable = false;
            matchEmblemGroup.blocksRaycasts = false;

            impactRingImage = SpikeMetaVisualFactory.CreateImage(
                "ImpactRing",
                matchEmblemRect,
                SpikeMetaVisualFactory.GetRadialRingSprite(),
                new Color(AmberGoldColor.r, AmberGoldColor.g, AmberGoldColor.b, 0f),
                raycastTarget: false);
            impactRingRect = impactRingImage.rectTransform;
            impactRingRect.anchorMin = new Vector2(0.5f, 0.5f);
            impactRingRect.anchorMax = new Vector2(0.5f, 0.5f);
            impactRingRect.pivot = new Vector2(0.5f, 0.5f);
            impactRingRect.anchoredPosition = new Vector2(0f, 44f);
            impactRingRect.sizeDelta = new Vector2(96f, 96f);

            Image volleyballImg = SpikeMetaVisualFactory.CreateImage(
                "MatchVolleyball",
                matchEmblemRect,
                SpikeMetaVisualFactory.GetVolleyballSprite(),
                IvoryWhiteColor,
                raycastTarget: false);
            volleyballIconRect = volleyballImg.rectTransform;
            volleyballIconRect.anchorMin = new Vector2(0.5f, 0.5f);
            volleyballIconRect.anchorMax = new Vector2(0.5f, 0.5f);
            volleyballIconRect.pivot = new Vector2(0.5f, 0.5f);
            volleyballIconRect.anchoredPosition = new Vector2(0f, 44f);
            volleyballIconRect.sizeDelta = new Vector2(74f, 74f);

            matchTitleText = SpikeMetaVisualFactory.CreateText(
                "MatchTitleText",
                matchEmblemRect,
                "STAGE 01",
                42,
                FontStyle.Bold,
                IvoryWhiteColor,
                TextAnchor.MiddleCenter,
                richText: false,
                wrap: false,
                exactSize: true);
            RectTransform titleRect = matchTitleText.rectTransform;
            titleRect.anchorMin = new Vector2(0.5f, 0.5f);
            titleRect.anchorMax = new Vector2(0.5f, 0.5f);
            titleRect.pivot = new Vector2(0.5f, 0.5f);
            titleRect.anchoredPosition = new Vector2(0f, -28f);
            titleRect.sizeDelta = new Vector2(920f, 56f);

            Image amberRuleImg = SpikeMetaVisualFactory.CreateImage(
                "AmberRule",
                matchEmblemRect,
                SpikeMetaVisualFactory.GetWhiteSprite(),
                AmberGoldColor,
                raycastTarget: false);
            amberRuleRect = amberRuleImg.rectTransform;
            amberRuleRect.anchorMin = new Vector2(0.5f, 0.5f);
            amberRuleRect.anchorMax = new Vector2(0.5f, 0.5f);
            amberRuleRect.pivot = new Vector2(0.5f, 0.5f);
            amberRuleRect.anchoredPosition = new Vector2(0f, -64f);
            amberRuleRect.sizeDelta = new Vector2(280f, 3f);

            matchCutInRoot.SetActive(false);
        }

        private void ConfigureRigDimensions()
        {
            if (shutterRoot == null)
            {
                return;
            }

            Canvas.ForceUpdateCanvases();
            Rect r = shutterRoot.rect;
            cachedWidth = r.width > 1f ? r.width : 1920f;
            cachedHeight = r.height > 1f ? r.height : 1080f;
            cachedSlantSpan = cachedHeight * SlantTan;

            // Tier 1 sizing: cover full viewport + slanted edge overscan
            cachedMenuBladeWidth = cachedWidth + cachedSlantSpan + 160f;
            ConfigureCenterBladeRect(mainObsidianVeilRect, cachedMenuBladeWidth, cachedHeight + 4f);
            ConfigureCenterBladeRect(midGraphiteBladeRect, 140f + cachedSlantSpan * 0.25f, cachedHeight + 4f);
            ConfigureCenterBladeRect(leadingAmberSlashRect, 6f, cachedHeight + 4f);
            ConfigureCenterBladeRect(leadingAmberGlowRect, 44f, cachedHeight + 4f);

            // Tier 2 sizing: each shutter spans past half-screen + diagonal overscan + center seam overlap
            cachedCutBladeWidth = cachedWidth * 0.65f + cachedSlantSpan + 160f;
            ConfigureCenterBladeRect(leftShutterBladeRect, cachedCutBladeWidth, cachedHeight + 4f);
            ConfigureCenterBladeRect(rightShutterBladeRect, cachedCutBladeWidth, cachedHeight + 4f);

            // Place trim & pinstripe flush along the inner diagonal seam of each shutter blade
            float halfCutWidth = cachedCutBladeWidth * 0.5f;
            ConfigureCenterBladeRect(leftInnerTrimRect, 10f, cachedHeight + 4f);
            leftInnerTrimRect.anchoredPosition = new Vector2(halfCutWidth - 9f, 0f);

            ConfigureCenterBladeRect(leftInnerPinRect, 3f, cachedHeight + 4f);
            leftInnerPinRect.anchoredPosition = new Vector2(halfCutWidth - 20f, 0f);

            ConfigureCenterBladeRect(rightInnerTrimRect, 10f, cachedHeight + 4f);
            rightInnerTrimRect.anchoredPosition = new Vector2(-halfCutWidth + 9f, 0f);

            ConfigureCenterBladeRect(rightInnerPinRect, 3f, cachedHeight + 4f);
            rightInnerPinRect.anchoredPosition = new Vector2(-halfCutWidth + 20f, 0f);
        }

        private static void ConfigureCenterBladeRect(RectTransform rt, float width, float height)
        {
            if (rt == null)
            {
                return;
            }

            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(width, height);
            rt.anchoredPosition = Vector2.zero;
        }

        private static SlantedBladeGraphic CreateSlantedBlade(string name, Transform parent, Color topColor, Color bottomColor)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(SlantedBladeGraphic));
            go.transform.SetParent(parent, false);
            SlantedBladeGraphic graphic = go.GetComponent<SlantedBladeGraphic>();
            graphic.raycastTarget = false;
            graphic.SetGradient(topColor, bottomColor);
            graphic.SetSlantTan(SlantTan);
            return graphic;
        }

        private void StartTransitionCoroutine(IEnumerator routine)
        {
            if (activeRoutine != null)
            {
                StopCoroutine(activeRoutine);
                activeRoutine = null;
            }

            activeRoutine = StartCoroutine(routine);
        }

        private IEnumerator RunMenuSwipeRoutine(bool slideRightToLeft, Action onCovered)
        {
            return RunMenuSwipeAsyncRoutine(slideRightToLeft, () =>
            {
                onCovered?.Invoke();
                return null;
            });
        }

        private IEnumerator RunMenuSwipeAsyncRoutine(bool slideRightToLeft, Func<IEnumerator> onCoveredAsync)
        {
            isSlidingIn = true;
            try
            {
                EnsureBuilt();
                shutterCanvas.gameObject.SetActive(true);
                menuSwipeRoot.SetActive(true);
                matchCutInRoot.SetActive(false);
                SetClickBlocker(true);
                ConfigureRigDimensions();

                float dir = slideRightToLeft ? -1f : 1f;
                float offScreenDist = cachedWidth * 0.5f + cachedMenuBladeWidth * 0.5f + cachedSlantSpan * 0.5f + 40f;
                float enterStartX = -dir * offScreenDist;
                float exitEndX = dir * offScreenDist;
                float halfVeil = cachedMenuBladeWidth * 0.5f;

                PositionMenuSwipeBlades(enterStartX, dir, halfVeil, progressInOut: 0f);
                SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.SlideWhoosh);

                // Phase 1: Immediate responsive sweep in (EaseOutQuart so blade enters Game View on Frame 1)
                float elapsed = 0f;
                while (elapsed < MenuInDuration)
                {
                    elapsed += Mathf.Min(MaxTransitionFrameStepSeconds, Time.unscaledDeltaTime);
                    float t = Mathf.Clamp01(elapsed / MenuInDuration);
                    float eased = EaseOutQuart(t);
                    float veilX = Mathf.LerpUnclamped(enterStartX, 0f, eased);
                    PositionMenuSwipeBlades(veilX, dir, halfVeil, eased);
                    yield return null;
                }

                PositionMenuSwipeBlades(0f, dir, halfVeil, 1f);
                if (onCoveredAsync != null)
                {
                    IEnumerator sub = onCoveredAsync();
                    if (sub != null)
                    {
                        yield return StartCoroutine(sub);
                    }
                }
                yield return null;

                // Refresh dimensions in case loaded scene toggled resolution/canvas scaling
                ConfigureRigDimensions();
                offScreenDist = cachedWidth * 0.5f + cachedMenuBladeWidth * 0.5f + cachedSlantSpan * 0.5f + 40f;
                exitEndX = dir * offScreenDist;
                halfVeil = cachedMenuBladeWidth * 0.5f;

                // Phase 2: Crisp clamped sweep off opposite edge (never snaps in 1 frame after load)
                elapsed = 0f;
                while (elapsed < MenuOutDuration)
                {
                    elapsed += Mathf.Min(MaxTransitionFrameStepSeconds, Time.unscaledDeltaTime);
                    float t = Mathf.Clamp01(elapsed / MenuOutDuration);
                    float eased = EaseInOutCubic(t);
                    float veilX = Mathf.LerpUnclamped(0f, exitEndX, eased);
                    PositionMenuSwipeBlades(veilX, dir, halfVeil, 1f + eased);
                    yield return null;
                }
            }
            finally
            {
                isSlidingIn = false;
                activeRoutine = null;
                SetClickBlocker(false);
                if (menuSwipeRoot != null)
                {
                    menuSwipeRoot.SetActive(false);
                }
                if (shutterCanvas != null)
                {
                    shutterCanvas.gameObject.SetActive(false);
                }
            }
        }

        private void PositionMenuSwipeBlades(float veilX, float dir, float halfVeil, float progressInOut)
        {
            // Leading edge of the main obsidian shroud sits at (veilX + dir * halfVeil)
            float leadEdgeX = veilX + dir * halfVeil;
            mainObsidianVeilRect.anchoredPosition = new Vector2(veilX, 0f);

            // Mid graphite blade precedes slightly on entry, trails gently on exit
            float graphiteOffset = dir * (28f + 16f * Mathf.Sin(progressInOut * Mathf.PI));
            midGraphiteBladeRect.anchoredPosition = new Vector2(leadEdgeX + graphiteOffset, 0f);

            // Sharp amber slash + atmospheric glow ride the leading diagonal edge
            leadingAmberSlashRect.anchoredPosition = new Vector2(leadEdgeX + dir * 4f, 0f);
            leadingAmberGlowRect.anchoredPosition = new Vector2(leadEdgeX + dir * 24f, 0f);
        }

        private IEnumerator RunMatchCutInRoutine(bool slideRightToLeft, string titleLabel, bool isPvp, bool stopLobbyBgm, Action onCovered)
        {
            return RunMatchCutInAsyncRoutine(slideRightToLeft, titleLabel, isPvp, stopLobbyBgm, () =>
            {
                onCovered?.Invoke();
                return null;
            });
        }

        private IEnumerator RunMatchCutInAsyncRoutine(bool slideRightToLeft, string titleLabel, bool isPvp, bool stopLobbyBgm, Func<IEnumerator> onCoveredAsync)
        {
            isSlidingIn = true;
            try
            {
                EnsureBuilt();
                shutterCanvas.gameObject.SetActive(true);
                menuSwipeRoot.SetActive(false);
                matchCutInRoot.SetActive(true);
                SetClickBlocker(true);
                ConfigureRigDimensions();

                ApplyMatchCutInTheme(isPvp, titleLabel);

                float openOffset = cachedWidth * 0.5f + cachedCutBladeWidth * 0.5f + cachedSlantSpan * 0.5f + 60f;
                float leftOpenX = -openOffset;
                float rightOpenX = openOffset;
                float halfSeamOverlap = CenterSeamOverlapPx * 0.5f;
                float leftClosedX = -cachedCutBladeWidth * 0.5f + halfSeamOverlap;
                float rightClosedX = cachedCutBladeWidth * 0.5f - halfSeamOverlap;

                float leftLeadBias = slideRightToLeft ? 0.015f : 0f;
                float rightLeadBias = slideRightToLeft ? 0f : 0.015f;

                if (stopLobbyBgm)
                {
                    SpikeMetaAudioController.StopLobbyBgm(LobbyBgmFadeOutDuration);
                }
                SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.SlideWhoosh);

                // Phase 1: Opposing diagonal blades slam together
                float elapsed = 0f;
                while (elapsed < CutInSlamDuration)
                {
                    elapsed += Mathf.Min(MaxTransitionFrameStepSeconds, Time.unscaledDeltaTime);
                    float rawT = Mathf.Clamp01(elapsed / CutInSlamDuration);

                    float lt = Mathf.Clamp01((rawT - leftLeadBias) / (1f - leftLeadBias));
                    float rt = Mathf.Clamp01((rawT - rightLeadBias) / (1f - rightLeadBias));

                    leftShutterBladeRect.anchoredPosition = new Vector2(Mathf.LerpUnclamped(leftOpenX, leftClosedX, EaseOutQuart(lt)), 0f);
                    rightShutterBladeRect.anchoredPosition = new Vector2(Mathf.LerpUnclamped(rightOpenX, rightClosedX, EaseOutQuart(rt)), 0f);

                    float emblemT = Mathf.Clamp01((rawT - 0.18f) / 0.82f);
                    float emblemEase = EaseInOutCubic(emblemT);
                    matchEmblemGroup.alpha = emblemEase;
                    float scale = Mathf.LerpUnclamped(1.05f, 1.0f, emblemEase);
                    matchEmblemRect.localScale = new Vector3(scale, scale, 1f);
                    amberRuleRect.localScale = new Vector3(emblemEase, 1f, 1f);

                    float ringScale = Mathf.Lerp(0.75f, 1.40f, emblemEase);
                    impactRingRect.localScale = new Vector3(ringScale, ringScale, 1f);
                    Color ringCol = isPvp ? CinnabarColor : AmberGoldColor;
                    ringCol.a = (1f - emblemEase) * 0.16f;
                    impactRingImage.color = ringCol;

                    volleyballIconRect.localEulerAngles = new Vector3(0f, 0f, -150f * rawT);

                    yield return null;
                }

                leftShutterBladeRect.anchoredPosition = new Vector2(leftClosedX, 0f);
                rightShutterBladeRect.anchoredPosition = new Vector2(rightClosedX, 0f);
                matchEmblemGroup.alpha = 1f;
                matchEmblemRect.localScale = Vector3.one;
                amberRuleRect.localScale = Vector3.one;
                impactRingImage.color = new Color(AmberGoldColor.r, AmberGoldColor.g, AmberGoldColor.b, 0f);

                // Midpoint hook (swap scene / reset court) + 1 frame settle
                if (onCoveredAsync != null)
                {
                    IEnumerator sub = onCoveredAsync();
                    if (sub != null)
                    {
                        yield return StartCoroutine(sub);
                    }
                }
                yield return null;

                ConfigureRigDimensions();
                openOffset = cachedWidth * 0.5f + cachedCutBladeWidth * 0.5f + cachedSlantSpan * 0.5f + 60f;
                leftOpenX = -openOffset;
                rightOpenX = openOffset;
                leftClosedX = -cachedCutBladeWidth * 0.5f + halfSeamOverlap;
                rightClosedX = cachedCutBladeWidth * 0.5f - halfSeamOverlap;

                // Phase 2: Impact hold
                elapsed = 0f;
                while (elapsed < CutInHoldDuration)
                {
                    elapsed += Mathf.Min(MaxTransitionFrameStepSeconds, Time.unscaledDeltaTime);
                    float holdT = Mathf.Clamp01(elapsed / CutInHoldDuration);
                    volleyballIconRect.localEulerAngles = new Vector3(0f, 0f, -150f - 40f * holdT);
                    yield return null;
                }

                // Phase 3: Split apart to reveal court
                elapsed = 0f;
                while (elapsed < CutInSplitDuration)
                {
                    elapsed += Mathf.Min(MaxTransitionFrameStepSeconds, Time.unscaledDeltaTime);
                    float t = Mathf.Clamp01(elapsed / CutInSplitDuration);
                    float splitEase = EaseInOutCubic(t);

                    leftShutterBladeRect.anchoredPosition = new Vector2(Mathf.LerpUnclamped(leftClosedX, leftOpenX, splitEase), 0f);
                    rightShutterBladeRect.anchoredPosition = new Vector2(Mathf.LerpUnclamped(rightClosedX, rightOpenX, splitEase), 0f);

                    float fadeOut = 1f - Mathf.Clamp01(t * 2.2f);
                    matchEmblemGroup.alpha = fadeOut;
                    float exitScale = Mathf.Lerp(1.0f, 0.94f, Mathf.Clamp01(t * 1.5f));
                    matchEmblemRect.localScale = new Vector3(exitScale, exitScale, 1f);
                    volleyballIconRect.localEulerAngles = new Vector3(0f, 0f, -190f - 90f * t);

                    yield return null;
                }
            }
            finally
            {
                isSlidingIn = false;
                activeRoutine = null;
                SetClickBlocker(false);
                if (matchCutInRoot != null)
                {
                    matchCutInRoot.SetActive(false);
                }
                if (shutterCanvas != null)
                {
                    shutterCanvas.gameObject.SetActive(false);
                }
            }
        }

        private IEnumerator RunPreMatchAsyncCutInRoutine(
            bool slideRightToLeft,
            string titleLabel,
            bool isPvp,
            Func<IEnumerator> onCoveredAsyncActivation,
            Action onCompleted)
        {
            isSlidingIn = true;
            try
            {
                EnsureBuilt();
                shutterCanvas.gameObject.SetActive(true);
                menuSwipeRoot.SetActive(false);
                matchCutInRoot.SetActive(true);
                SetClickBlocker(true);
                ConfigureRigDimensions();

                ApplyMatchCutInTheme(isPvp, titleLabel);

                float openOffset = cachedWidth * 0.5f + cachedCutBladeWidth * 0.5f + cachedSlantSpan * 0.5f + 60f;
                float leftOpenX = -openOffset;
                float rightOpenX = openOffset;
                float halfSeamOverlap = CenterSeamOverlapPx * 0.5f;
                float leftClosedX = -cachedCutBladeWidth * 0.5f + halfSeamOverlap;
                float rightClosedX = cachedCutBladeWidth * 0.5f - halfSeamOverlap;

                float leftLeadBias = slideRightToLeft ? 0.015f : 0f;
                float rightLeadBias = slideRightToLeft ? 0f : 0.015f;

                SpikeMetaAudioController.StopLobbyBgm(LobbyBgmFadeOutDuration);
                SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.SlideWhoosh);

                // Phase 1: Opposing diagonal blades slam together over the loading overlay
                float elapsed = 0f;
                while (elapsed < CutInSlamDuration)
                {
                    elapsed += Mathf.Min(MaxTransitionFrameStepSeconds, Time.unscaledDeltaTime);
                    float rawT = Mathf.Clamp01(elapsed / CutInSlamDuration);

                    float lt = Mathf.Clamp01((rawT - leftLeadBias) / (1f - leftLeadBias));
                    float rt = Mathf.Clamp01((rawT - rightLeadBias) / (1f - rightLeadBias));

                    leftShutterBladeRect.anchoredPosition = new Vector2(Mathf.LerpUnclamped(leftOpenX, leftClosedX, EaseOutQuart(lt)), 0f);
                    rightShutterBladeRect.anchoredPosition = new Vector2(Mathf.LerpUnclamped(rightOpenX, rightClosedX, EaseOutQuart(rt)), 0f);

                    float emblemT = Mathf.Clamp01((rawT - 0.18f) / 0.82f);
                    float emblemEase = EaseInOutCubic(emblemT);
                    matchEmblemGroup.alpha = emblemEase;
                    float scale = Mathf.LerpUnclamped(1.05f, 1.0f, emblemEase);
                    matchEmblemRect.localScale = new Vector3(scale, scale, 1f);
                    amberRuleRect.localScale = new Vector3(emblemEase, 1f, 1f);

                    float ringScale = Mathf.Lerp(0.75f, 1.40f, emblemEase);
                    impactRingRect.localScale = new Vector3(ringScale, ringScale, 1f);
                    Color ringCol = isPvp ? CinnabarColor : AmberGoldColor;
                    ringCol.a = (1f - emblemEase) * 0.16f;
                    impactRingImage.color = ringCol;

                    volleyballIconRect.localEulerAngles = new Vector3(0f, 0f, -150f * rawT);

                    yield return null;
                }

                leftShutterBladeRect.anchoredPosition = new Vector2(leftClosedX, 0f);
                rightShutterBladeRect.anchoredPosition = new Vector2(rightClosedX, 0f);
                matchEmblemGroup.alpha = 1f;
                matchEmblemRect.localScale = Vector3.one;
                amberRuleRect.localScale = Vector3.one;
                impactRingImage.color = new Color(AmberGoldColor.r, AmberGoldColor.g, AmberGoldColor.b, 0f);

                // Midpoint: activate preloaded scene and wait for court readiness while 100% covered
                Time.timeScale = 1f;
                if (onCoveredAsyncActivation != null)
                {
                    yield return StartCoroutine(onCoveredAsyncActivation());
                }
                yield return null;

                ConfigureRigDimensions();
                openOffset = cachedWidth * 0.5f + cachedCutBladeWidth * 0.5f + cachedSlantSpan * 0.5f + 60f;
                leftOpenX = -openOffset;
                rightOpenX = openOffset;
                leftClosedX = -cachedCutBladeWidth * 0.5f + halfSeamOverlap;
                rightClosedX = cachedCutBladeWidth * 0.5f - halfSeamOverlap;
                leftShutterBladeRect.anchoredPosition = new Vector2(leftClosedX, 0f);
                rightShutterBladeRect.anchoredPosition = new Vector2(rightClosedX, 0f);

                // Phase 2: Brief impact hold
                elapsed = 0f;
                while (elapsed < CutInHoldDuration)
                {
                    elapsed += Mathf.Min(MaxTransitionFrameStepSeconds, Time.unscaledDeltaTime);
                    float holdT = Mathf.Clamp01(elapsed / CutInHoldDuration);
                    volleyballIconRect.localEulerAngles = new Vector3(0f, 0f, -150f - 40f * holdT);
                    yield return null;
                }

                // Phase 3: Split apart to reveal ready gameplay court
                elapsed = 0f;
                while (elapsed < CutInSplitDuration)
                {
                    elapsed += Mathf.Min(MaxTransitionFrameStepSeconds, Time.unscaledDeltaTime);
                    float t = Mathf.Clamp01(elapsed / CutInSplitDuration);
                    float splitEase = EaseInOutCubic(t);

                    leftShutterBladeRect.anchoredPosition = new Vector2(Mathf.LerpUnclamped(leftClosedX, leftOpenX, splitEase), 0f);
                    rightShutterBladeRect.anchoredPosition = new Vector2(Mathf.LerpUnclamped(rightClosedX, rightOpenX, splitEase), 0f);

                    float fadeOut = 1f - Mathf.Clamp01(t * 2.2f);
                    matchEmblemGroup.alpha = fadeOut;
                    float exitScale = Mathf.Lerp(1.0f, 0.94f, Mathf.Clamp01(t * 1.5f));
                    matchEmblemRect.localScale = new Vector3(exitScale, exitScale, 1f);
                    volleyballIconRect.localEulerAngles = new Vector3(0f, 0f, -190f - 90f * t);

                    yield return null;
                }
            }
            finally
            {
                isSlidingIn = false;
                activeRoutine = null;
                SetClickBlocker(false);
                if (matchCutInRoot != null)
                {
                    matchCutInRoot.SetActive(false);
                }
                if (shutterCanvas != null)
                {
                    shutterCanvas.gameObject.SetActive(false);
                }
                onCompleted?.Invoke();
            }
        }

        private void ApplyMatchCutInTheme(bool isPvp, string titleLabel)
        {
            if (leftInnerTrim != null)
            {
                leftInnerTrim.SetGradient(AmberGoldColor, AmberGoldColor);
            }

            if (rightInnerTrim != null)
            {
                Color rightAccent = isPvp ? CinnabarColor : AmberGoldColor;
                rightInnerTrim.SetGradient(rightAccent, rightAccent);
            }

            if (matchTitleText != null)
            {
                matchTitleText.text = string.IsNullOrWhiteSpace(titleLabel) ? "MATCH COURT" : titleLabel;
            }
        }

        private static string ResolveMatchCutInLabel(string targetSceneName, string explicitCaption)
        {
            if (!string.IsNullOrWhiteSpace(explicitCaption))
            {
                return explicitCaption.Trim().ToUpperInvariant();
            }

            if (SpikeMetaSession.Mode == MetaMatchMode.Tutorial || SpikeMetaSession.IsActiveStageTutorial)
            {
                return "TUTORIAL COURT";
            }

            if (SpikeMetaSession.Mode == MetaMatchMode.PvP)
            {
                string player = SpikeMetaSession.PlayerName;
                string opponent = SpikeMetaSession.OpponentName;
                if (!string.IsNullOrWhiteSpace(player) && !string.IsNullOrWhiteSpace(opponent))
                {
                    return $"{player.Trim().ToUpperInvariant()}  VS  {opponent.Trim().ToUpperInvariant()}";
                }

                return "PVP ARENA";
            }

            if (!string.IsNullOrWhiteSpace(SpikeMetaSession.StageId))
            {
                string stageLabel = FormatStageLabel(SpikeMetaSession.StageId);
                string opponent = SpikeMetaSession.OpponentName;
                if (!string.IsNullOrWhiteSpace(opponent))
                {
                    return $"{stageLabel}  ·  {opponent.Trim().ToUpperInvariant()}";
                }

                return stageLabel;
            }

            return "MATCH COURT";
        }

        private static string FormatStageLabel(string stageId)
        {
            string trimmed = stageId.Trim();
            if (int.TryParse(trimmed, out int numericId))
            {
                return $"STAGE {numericId:00}";
            }

            if (trimmed.StartsWith("stage_", StringComparison.OrdinalIgnoreCase) &&
                int.TryParse(trimmed.Substring(6), out int prefixedId))
            {
                return $"STAGE {prefixedId:00}";
            }

            return trimmed.Replace('_', ' ').ToUpperInvariant();
        }

        private void SetClickBlocker(bool block)
        {
            if (clickBlocker != null)
            {
                clickBlocker.raycastTarget = block;
            }
        }

        private static float EaseOutQuart(float t)
        {
            float inv = 1f - t;
            return 1f - inv * inv * inv * inv;
        }

        private static float EaseInOutCubic(float t)
        {
            return t < 0.5f
                ? 4f * t * t * t
                : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
        }

        private static float EaseOutExpo(float t)
        {
            return t >= 1f ? 1f : 1f - Mathf.Pow(2f, -10f * t);
        }

        private static float EaseInOutQuart(float t)
        {
            return t < 0.5f
                ? 8f * t * t * t * t
                : 1f - Mathf.Pow(-2f * t + 2f, 4f) * 0.5f;
        }

        private sealed class SlantedBladeGraphic : MaskableGraphic
        {
            private Color topColor = Color.white;
            private Color bottomColor = Color.white;
            private float slantTan = SlantTan;

            public void SetGradient(Color top, Color bottom)
            {
                topColor = top;
                bottomColor = bottom;
                SetVerticesDirty();
            }

            public void SetSlantTan(float tanValue)
            {
                slantTan = tanValue;
                SetVerticesDirty();
            }

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();

                Rect rect = GetPixelAdjustedRect();
                if (rect.width <= 0.1f || rect.height <= 0.1f)
                {
                    return;
                }

                float halfSkew = rect.height * slantTan * 0.5f;
                float feather = Mathf.Min(AntiAliasFeatherPx, rect.width * 0.35f);

                float yMin = rect.yMin;
                float yMax = rect.yMax;

                float bx0 = rect.xMin - halfSkew;
                float bx1 = bx0 + feather;
                float bx2 = rect.xMax - halfSkew - feather;
                float bx3 = rect.xMax - halfSkew;

                float tx0 = rect.xMin + halfSkew;
                float tx1 = tx0 + feather;
                float tx2 = rect.xMax + halfSkew - feather;
                float tx3 = rect.xMax + halfSkew;

                Color cTop = MultiplyColor(color, topColor);
                Color cBot = MultiplyColor(color, bottomColor);
                Color cTopEdge = new Color(cTop.r, cTop.g, cTop.b, 0f);
                Color cBotEdge = new Color(cBot.r, cBot.g, cBot.b, 0f);

                // Quad 0: Left 2px anti-aliased edge feather
                AddQuad(vh, 0,
                    new Vector2(bx0, yMin), new Vector2(tx0, yMax), new Vector2(tx1, yMax), new Vector2(bx1, yMin),
                    cBotEdge, cTopEdge, cTop, cBot);

                // Quad 1: Solid graded parallelogram core
                AddQuad(vh, 4,
                    new Vector2(bx1, yMin), new Vector2(tx1, yMax), new Vector2(tx2, yMax), new Vector2(bx2, yMin),
                    cBot, cTop, cTop, cBot);

                // Quad 2: Right 2px anti-aliased edge feather
                AddQuad(vh, 8,
                    new Vector2(bx2, yMin), new Vector2(tx2, yMax), new Vector2(tx3, yMax), new Vector2(bx3, yMin),
                    cBot, cTop, cTopEdge, cBotEdge);
            }

            private static void AddQuad(
                VertexHelper vh,
                int baseIndex,
                Vector2 v0,
                Vector2 v1,
                Vector2 v2,
                Vector2 v3,
                Color c0,
                Color c1,
                Color c2,
                Color c3)
            {
                vh.AddVert(v0, c0, Vector2.zero);
                vh.AddVert(v1, c1, new Vector2(0f, 1f));
                vh.AddVert(v2, c2, Vector2.one);
                vh.AddVert(v3, c3, new Vector2(1f, 0f));

                vh.AddTriangle(baseIndex + 0, baseIndex + 1, baseIndex + 2);
                vh.AddTriangle(baseIndex + 0, baseIndex + 2, baseIndex + 3);
            }

            private static Color MultiplyColor(Color a, Color b)
            {
                return new Color(a.r * b.r, a.g * b.g, a.b * b.b, a.a * b.a);
            }
        }
    }
}

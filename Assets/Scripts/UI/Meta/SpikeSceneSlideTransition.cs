using System;
using System.Collections;
using Spike.Meta;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Spike.UI.Meta
{
    /// <summary>
    /// DontDestroyOnLoad cross-scene shutter overlay (Canvas sortingOrder = 999)
    /// providing directional court-tape slide transitions between MainMenu.unity and New Scene.unity,
    /// plus in-place rematch/next-stage shutter wipes. Includes synchronous fast-path for batchmode QA.
    /// </summary>
    public sealed class SpikeSceneSlideTransition : MonoBehaviour
    {
        public const int ShutterSortingOrder = 999;
        private const float SlideInDuration = 0.22f;
        private const float SlideOutDuration = 0.24f;
        private const float MinSlideOffset = 1980f;
        private const float CurtainExtraBleedWidth = 120f;
        private const float LobbyBgmFadeOutDuration = 0.20f;
        private const float MaxStepUnscaledDelta = 1f / 30f;

        private const string LoadingCourtLabel = "LOADING COURT...";
        private const string ReturningToHubLabel = "RETURNING TO HUB...";

        private static readonly Color ShutterObsidian = new Color(0.031f, 0.047f, 0.078f, 1f); // #080C14
        private static readonly Color EdgeVermilion = new Color(1.000f, 0.267f, 0.133f, 1f);   // #FF4422
        private static readonly Color EdgeWarmChalk = new Color(0.957f, 0.945f, 0.918f, 1f);   // #F4F1EA

        private static SpikeSceneSlideTransition instance;
        public static bool ForceImmediateLoadForTests { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            instance = null;
            ForceImmediateLoadForTests = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterSessionSceneLoader()
        {
            EnsureHookRegistered();
        }

        public static void EnsureHookRegistered()
        {
            SpikeMetaSession.CustomSceneLoader = HandleSessionSceneLoad;
        }

        private static bool HandleSessionSceneLoad(string sceneName, bool slideRightToLeft)
        {
            LoadSceneWithSlide(sceneName, slideRightToLeft, null);
            return true;
        }

        public static bool ShouldUseImmediateFastPath()
        {
            return !Application.isPlaying
                || Application.isBatchMode
                || Time.captureFramerate > 0
                || ForceImmediateLoadForTests;
        }

        public static SpikeSceneSlideTransition EnsureInstance()
        {
            EnsureHookRegistered();
            if (instance != null) return instance;

            instance = FindAnyObjectByType<SpikeSceneSlideTransition>();
            if (instance != null) return instance;

            var go = new GameObject("SpikeSceneSlideTransition");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<SpikeSceneSlideTransition>();
            instance.EnsureBuilt();
            return instance;
        }

        /// <summary>
        /// Transitions to <paramref name="sceneName"/> using the obsidian + court-tape shutter.
        /// Executes synchronously with 0 coroutine delay when running in batchmode or deterministic capture mode.
        /// </summary>
        public static void LoadSceneWithSlide(string sceneName, bool slideRightToLeft = true, Action beforeLoad = null)
        {
            if (string.IsNullOrEmpty(sceneName)) return;

            if (ShouldUseImmediateFastPath())
            {
                beforeLoad?.Invoke();
                Time.timeScale = 1f;
                SceneManager.LoadScene(sceneName);
                return;
            }

            SpikeSceneSlideTransition shutter = EnsureInstance();
            bool headingToCourt = string.Equals(sceneName, SpikeMetaSession.GameplaySceneName, StringComparison.OrdinalIgnoreCase);
            string label = headingToCourt ? LoadingCourtLabel : ReturningToHubLabel;

            shutter.BeginShutterSequence(
                slideRightToLeft,
                stopLobbyBgm: headingToCourt,
                statusLabel: label,
                midpointAction: () =>
                {
                    Time.timeScale = 1f;
                    beforeLoad?.Invoke();
                    SceneManager.LoadScene(sceneName);
                });
        }

        /// <summary>
        /// Runs the same 0.22s/0.24s shutter wipe for in-place match restarts (Retry Stage / Rematch / Next Stage).
        /// Executes synchronously in batchmode / deterministic capture mode.
        /// </summary>
        public static void PlayShutterWipe(string caption, bool slideRightToLeft = true, Action onCovered = null)
        {
            PlayInPlaceCourtShutter(onCovered, slideRightToLeft, caption);
        }

        public static void PlayInPlaceCourtShutter(Action onCovered, bool slideRightToLeft = true, string statusLabel = LoadingCourtLabel)
        {
            if (ShouldUseImmediateFastPath())
            {
                Time.timeScale = 1f;
                onCovered?.Invoke();
                return;
            }

            SpikeSceneSlideTransition shutter = EnsureInstance();
            shutter.BeginShutterSequence(
                slideRightToLeft,
                stopLobbyBgm: false,
                statusLabel: string.IsNullOrEmpty(statusLabel) ? LoadingCourtLabel : statusLabel,
                midpointAction: () =>
                {
                    Time.timeScale = 1f;
                    onCovered?.Invoke();
                });
        }

        private Canvas shutterCanvas;
        private RectTransform canvasRect;
        private Image clickBlocker;
        private RectTransform curtainRect;
        private Text statusLabelText;
        private Coroutine activeRoutine;
        private bool isSlidingIn;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
            EnsureHookRegistered();
            EnsureBuilt();
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }

        private void EnsureBuilt()
        {
            if (shutterCanvas != null) return;

            shutterCanvas = SpikeMetaVisualFactory.CreateMetaCanvas("ShutterCanvas", transform, sortingOrder: ShutterSortingOrder);
            canvasRect = shutterCanvas.GetComponent<RectTransform>();

            // Stationary full-screen raycast shield so rapid clicks are blocked during both wipe-in and wipe-out
            clickBlocker = SpikeMetaVisualFactory.CreateImage(
                "TransitionClickBlocker",
                shutterCanvas.transform,
                SpikeMetaVisualFactory.GetWhiteSprite(),
                Color.clear,
                raycastTarget: true);
            SpikeMetaVisualFactory.StretchFull(clickBlocker.rectTransform);

            // Moving Obsidian Curtain (#080C14) with extra horizontal bleed for ultrawide displays
            var curtainImg = SpikeMetaVisualFactory.CreateImage(
                "ObsidianCurtainPanel",
                shutterCanvas.transform,
                SpikeMetaVisualFactory.GetWhiteSprite(),
                ShutterObsidian,
                raycastTarget: true);
            curtainRect = curtainImg.rectTransform;
            curtainRect.anchorMin = Vector2.zero;
            curtainRect.anchorMax = Vector2.one;
            curtainRect.pivot = new Vector2(0.5f, 0.5f);
            curtainRect.sizeDelta = new Vector2(CurtainExtraBleedWidth, 0f);
            curtainRect.anchoredPosition = new Vector2(MinSlideOffset, 0f);

            // Leading & Trailing Court-Tape Edge Stripes (Vermilion #FF4422 + Warm Chalk #F4F1EA)
            BuildCourtTapeEdgeStripe(curtainRect, isLeftEdge: true);
            BuildCourtTapeEdgeStripe(curtainRect, isLeftEdge: false);

            // Subtle horizontal court baseline hairlines inside shutter
            var topTape = SpikeMetaVisualFactory.CreateImage(
                "TopHorizonRule",
                curtainRect,
                SpikeMetaVisualFactory.GetWhiteSprite(),
                new Color(EdgeWarmChalk.r, EdgeWarmChalk.g, EdgeWarmChalk.b, 0.08f));
            topTape.rectTransform.anchorMin = new Vector2(0f, 1f);
            topTape.rectTransform.anchorMax = new Vector2(1f, 1f);
            topTape.rectTransform.anchoredPosition = new Vector2(0f, -92f);
            topTape.rectTransform.sizeDelta = new Vector2(-160f, 2f);

            var botTape = SpikeMetaVisualFactory.CreateImage(
                "BottomHorizonRule",
                curtainRect,
                SpikeMetaVisualFactory.GetWhiteSprite(),
                new Color(EdgeWarmChalk.r, EdgeWarmChalk.g, EdgeWarmChalk.b, 0.08f));
            botTape.rectTransform.anchorMin = new Vector2(0f, 0f);
            botTape.rectTransform.anchorMax = new Vector2(1f, 0f);
            botTape.rectTransform.anchoredPosition = new Vector2(0f, 92f);
            botTape.rectTransform.sizeDelta = new Vector2(-160f, 2f);

            // Centered minimal Barlow/bold status typography + Vermilion/Warm Chalk accent underline
            var centerGroup = SpikeMetaVisualFactory.CreateAnchoredRect(
                "StatusCenterGroup",
                curtainRect,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(680f, 96f));

            statusLabelText = SpikeMetaVisualFactory.CreateText(
                "StatusLabel",
                centerGroup,
                LoadingCourtLabel,
                28,
                FontStyle.Bold,
                EdgeWarmChalk,
                TextAnchor.MiddleCenter);
            statusLabelText.rectTransform.anchorMin = new Vector2(0f, 0.32f);
            statusLabelText.rectTransform.anchorMax = new Vector2(1f, 1f);
            statusLabelText.rectTransform.offsetMin = Vector2.zero;
            statusLabelText.rectTransform.offsetMax = Vector2.zero;

            var accentBarVermilion = SpikeMetaVisualFactory.CreateImage(
                "UnderlineVermilion",
                centerGroup,
                SpikeMetaVisualFactory.GetWhiteSprite(),
                EdgeVermilion);
            accentBarVermilion.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            accentBarVermilion.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            accentBarVermilion.rectTransform.pivot = new Vector2(0.5f, 0f);
            accentBarVermilion.rectTransform.anchoredPosition = new Vector2(-28f, 18f);
            accentBarVermilion.rectTransform.sizeDelta = new Vector2(124f, 4f);

            var accentBarChalk = SpikeMetaVisualFactory.CreateImage(
                "UnderlineChalk",
                centerGroup,
                SpikeMetaVisualFactory.GetWhiteSprite(),
                EdgeWarmChalk);
            accentBarChalk.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            accentBarChalk.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            accentBarChalk.rectTransform.pivot = new Vector2(0.5f, 0f);
            accentBarChalk.rectTransform.anchoredPosition = new Vector2(64f, 18f);
            accentBarChalk.rectTransform.sizeDelta = new Vector2(48f, 4f);

            shutterCanvas.gameObject.SetActive(false);
        }

        private static void BuildCourtTapeEdgeStripe(RectTransform parent, bool isLeftEdge)
        {
            float anchorX = isLeftEdge ? 0f : 1f;
            float inwardSign = isLeftEdge ? 1f : -1f;

            // Outer Vermilion (#FF4422) leading band
            var vermilionStripe = SpikeMetaVisualFactory.CreateImage(
                isLeftEdge ? "LeftVermilionEdge" : "RightVermilionEdge",
                parent,
                SpikeMetaVisualFactory.GetWhiteSprite(),
                EdgeVermilion);
            vermilionStripe.rectTransform.anchorMin = new Vector2(anchorX, 0f);
            vermilionStripe.rectTransform.anchorMax = new Vector2(anchorX, 1f);
            vermilionStripe.rectTransform.pivot = new Vector2(anchorX, 0.5f);
            vermilionStripe.rectTransform.anchoredPosition = Vector2.zero;
            vermilionStripe.rectTransform.sizeDelta = new Vector2(12f, 0f);

            // Crisp Warm Chalk (#F4F1EA) inner court-tape pinstripe
            var chalkStripe = SpikeMetaVisualFactory.CreateImage(
                isLeftEdge ? "LeftChalkTape" : "RightChalkTape",
                parent,
                SpikeMetaVisualFactory.GetWhiteSprite(),
                EdgeWarmChalk);
            chalkStripe.rectTransform.anchorMin = new Vector2(anchorX, 0f);
            chalkStripe.rectTransform.anchorMax = new Vector2(anchorX, 1f);
            chalkStripe.rectTransform.pivot = new Vector2(anchorX, 0.5f);
            chalkStripe.rectTransform.anchoredPosition = new Vector2(inwardSign * 16f, 0f);
            chalkStripe.rectTransform.sizeDelta = new Vector2(4f, 0f);
        }

        private float ComputeSlideOffset()
        {
            float canvasW = canvasRect != null && canvasRect.rect.width > 1f
                ? canvasRect.rect.width
                : (Screen.height > 0 ? (Screen.width / (float)Screen.height) * 1080f : 1920f);
            return Mathf.Max(MinSlideOffset, canvasW + CurtainExtraBleedWidth + 24f);
        }

        private void BeginShutterSequence(
            bool slideRightToLeft,
            bool stopLobbyBgm,
            string statusLabel,
            Action midpointAction)
        {
            EnsureBuilt();
            if (isSlidingIn) return;

            if (activeRoutine != null)
            {
                StopCoroutine(activeRoutine);
                activeRoutine = null;
            }

            statusLabelText.text = statusLabel;
            shutterCanvas.gameObject.SetActive(true);
            clickBlocker.raycastTarget = true;

            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.SlideWhoosh);
            if (stopLobbyBgm)
            {
                SpikeMetaAudioController.StopLobbyBgm(LobbyBgmFadeOutDuration);
            }

            activeRoutine = StartCoroutine(RunShutterRoutine(slideRightToLeft, midpointAction));
        }

        private IEnumerator RunShutterRoutine(bool slideRightToLeft, Action midpointAction)
        {
            isSlidingIn = true;
            float slideOffset = ComputeSlideOffset();
            float startX = slideRightToLeft ? slideOffset : -slideOffset;
            float endOutX = slideRightToLeft ? -slideOffset : slideOffset;

            curtainRect.anchoredPosition = new Vector2(startX, 0f);

            // 1. Slide Curtain IN (startX -> 0 over 0.22s unscaled cubic ease-out)
            float elapsed = 0f;
            while (elapsed < SlideInDuration)
            {
                elapsed += Mathf.Min(Time.unscaledDeltaTime, MaxStepUnscaledDelta);
                float t = Mathf.Clamp01(elapsed / SlideInDuration);
                float inv = 1f - t;
                float ease = 1f - inv * inv * inv;
                curtainRect.anchoredPosition = new Vector2(Mathf.LerpUnclamped(startX, 0f, ease), 0f);
                yield return null;
            }
            curtainRect.anchoredPosition = Vector2.zero;

            // 2. Restore timeScale, execute scene load / midpoint callback, wait 1 frame for scene init
            try
            {
                midpointAction?.Invoke();
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }
            isSlidingIn = false;
            yield return null;

            // Recompute slide offset in case aspect/canvas changed across scene load
            slideOffset = ComputeSlideOffset();
            endOutX = slideRightToLeft ? -slideOffset : slideOffset;

            // 3. Slide Curtain OUT (0 -> endOutX over 0.24s unscaled cubic ease-out)
            elapsed = 0f;
            while (elapsed < SlideOutDuration)
            {
                elapsed += Mathf.Min(Time.unscaledDeltaTime, MaxStepUnscaledDelta);
                float t = Mathf.Clamp01(elapsed / SlideOutDuration);
                float inv = 1f - t;
                float ease = 1f - inv * inv * inv;
                curtainRect.anchoredPosition = new Vector2(Mathf.LerpUnclamped(0f, endOutX, ease), 0f);
                yield return null;
            }

            curtainRect.anchoredPosition = new Vector2(endOutX, 0f);
            clickBlocker.raycastTarget = false;
            shutterCanvas.gameObject.SetActive(false);
            activeRoutine = null;
        }
    }
}

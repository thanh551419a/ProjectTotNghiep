using UnityEngine;
using UnityEngine.UI;

namespace Spike.UI.Meta
{
    /// <summary>
    /// Keeps 1920x1080 (1.5x of 1280x720) CanvasScaler locked to height (1.0f) on 16:9..21:9 landscape
    /// phones so vertical proportions match web v0.2.0 1:1 while horizontal space expands cleanly,
    /// and switches to width-match (0.0f) on narrower aspect ratios (< 1.75) to prevent clipping.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MetaAdaptiveCanvasScaler : MonoBehaviour
    {
        private CanvasScaler scaler;
        private Vector2Int lastSize;

        private void Awake()
        {
            ApplyNow();
        }

        private void OnEnable()
        {
            ApplyNow();
        }

        private void Update()
        {
            if (Screen.width != lastSize.x || Screen.height != lastSize.y)
            {
                ApplyNow();
            }
        }

        public void ApplyNow()
        {
            if (scaler == null) scaler = GetComponent<CanvasScaler>();
            if (scaler == null) return;

            int sw = Mathf.Max(1, Screen.width);
            int sh = Mathf.Max(1, Screen.height);
            lastSize = new Vector2Int(sw, sh);

            float aspect = sw / (float)sh;
            float desiredMatch = aspect >= 1.75f ? 1.0f : 0.0f;
            if (Mathf.Abs(scaler.matchWidthOrHeight - desiredMatch) > 0.001f)
            {
                scaler.matchWidthOrHeight = desiredMatch;
            }
        }
    }

    /// <summary>
    /// Applies Screen.safeArea + symmetric >= 39dp horizontal notch/punch-hole safe margin on 19.5:9..21:9
    /// target-market Android HD+ phones (Redmi 9A/9C/13C/14C/A2, Realme C11, OPPO A6x) + reference padding.
    /// </summary>
    public sealed class MetaSafeAreaFitter : MonoBehaviour
    {
        public const float TargetMarketNotchSafeDp = 39f;
        public const float UltraWideNotchAspectThreshold = 1.92f;

        [SerializeField] private bool applyReferencePadding = true;

        private RectTransform rectTransform;
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize = new Vector2Int(-1, -1);
        private ScreenOrientation lastOrientation = (ScreenOrientation)(-1);
        private bool hasAppliedOnce;

        public void Configure(bool includeReferencePadding)
        {
            applyReferencePadding = includeReferencePadding;
            ApplyNow();
        }

        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            ApplyNow();
        }

        private void OnEnable()
        {
            ApplyNow();
        }

        private void Update()
        {
            if (!hasAppliedOnce ||
                Screen.width != lastScreenSize.x ||
                Screen.height != lastScreenSize.y ||
                Screen.orientation != lastOrientation)
            {
                ApplyNow();
            }
        }

        public static Rect ComputeEffectiveSafeArea(int screenWidth, int screenHeight, Rect rawSafeArea)
        {
            int sw = Mathf.Max(1, screenWidth);
            int sh = Mathf.Max(1, screenHeight);
            Rect safe = (rawSafeArea.width > 0f && rawSafeArea.height > 0f)
                ? rawSafeArea
                : new Rect(0f, 0f, sw, sh);

            float aspect = sw / (float)sh;
            if (aspect >= UltraWideNotchAspectThreshold)
            {
                // Enforce symmetric >= 39dp horizontal clearance (78px @ 720p 320dpi, 39px @ 360p 160dpi)
                float minHorizontalInsetPx = Mathf.Ceil(TargetMarketNotchSafeDp * (sh / 360f));
                float maxAllowedInsetPx = sw * 0.12f;
                float clampedInsetPx = Mathf.Min(minHorizontalInsetPx, maxAllowedInsetPx);

                float xMin = Mathf.Max(safe.xMin, clampedInsetPx);
                float xMax = Mathf.Min(safe.xMax, sw - clampedInsetPx);
                if (xMax > xMin + 64f)
                {
                    safe = Rect.MinMaxRect(xMin, safe.yMin, xMax, safe.yMax);
                }
            }

            return safe;
        }

        public void ApplyNow()
        {
            if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
            if (rectTransform == null) return;

            int sw = Mathf.Max(1, Screen.width);
            int sh = Mathf.Max(1, Screen.height);
            ScreenOrientation ori = Screen.orientation;
            Rect rawSafe = Screen.safeArea;
            lastSafeArea = rawSafe;
            lastScreenSize = new Vector2Int(sw, sh);
            lastOrientation = ori;
            hasAppliedOnce = true;

            Rect effectiveSafe = ComputeEffectiveSafeArea(sw, sh, rawSafe);

            Vector2 nextAnchorMin = new Vector2(effectiveSafe.xMin / sw, effectiveSafe.yMin / sh);
            Vector2 nextAnchorMax = new Vector2(effectiveSafe.xMax / sw, effectiveSafe.yMax / sh);
            Vector2 nextPivot = new Vector2(0.5f, 0.5f);
            if ((rectTransform.anchorMin - nextAnchorMin).sqrMagnitude > 1e-8f) rectTransform.anchorMin = nextAnchorMin;
            if ((rectTransform.anchorMax - nextAnchorMax).sqrMagnitude > 1e-8f) rectTransform.anchorMax = nextAnchorMax;
            if ((rectTransform.pivot - nextPivot).sqrMagnitude > 1e-8f) rectTransform.pivot = nextPivot;

            Vector2 nextOffsetMin;
            Vector2 nextOffsetMax;
            if (applyReferencePadding)
            {
                float aspect = sw / (float)sh;
                bool isUltraWideMobile = aspect >= UltraWideNotchAspectThreshold;
                float padX = isUltraWideMobile ? 12f : 24f;
                float padY = 12f;
                nextOffsetMin = new Vector2(padX, padY);
                nextOffsetMax = new Vector2(-padX, -padY);
            }
            else
            {
                nextOffsetMin = Vector2.zero;
                nextOffsetMax = Vector2.zero;
            }
            if ((rectTransform.offsetMin - nextOffsetMin).sqrMagnitude > 1e-6f) rectTransform.offsetMin = nextOffsetMin;
            if ((rectTransform.offsetMax - nextOffsetMax).sqrMagnitude > 1e-6f) rectTransform.offsetMax = nextOffsetMax;
        }
    }
}

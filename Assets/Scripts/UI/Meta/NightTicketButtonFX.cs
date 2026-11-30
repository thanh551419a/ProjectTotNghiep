using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Spike.UI.Meta
{
    [DisallowMultipleComponent]
    public sealed class NightTicketButtonFX : MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler,
        IPointerDownHandler,
        IPointerUpHandler
    {
        private const float HoverScale = 1.014f;
        private const float PressScale = 0.974f;
        private const float ScaleLerpSpeed = 16f;
        private const float RippleDuration = 0.34f;

        [SerializeField] private RectTransform targetRect;
        [SerializeField] private Selectable selectable;
        [SerializeField] private NightButtonEffectKind effectKind;
        [SerializeField] private Color accentColor = new Color32(240, 182, 76, 255);

        [SerializeField] private Image lipBottom;
        [SerializeField] private Image topHighlight;
        [SerializeField] private Image foilSweepImg;
        [SerializeField] private Image auraBarImg;
        [SerializeField] private Image leftRailImg;
        [SerializeField] private RectTransform stampBadgeRect;
        [SerializeField] private RectTransform[] reticleCorners = new RectTransform[4];
        [SerializeField] private Image[] reticleImages = new Image[8];

        private Image rippleImage;
        private float rippleElapsed = -1f;

        private bool isHovered;
        private bool isPressed;
        private bool isSelected;
        private float currentScale = 1f;
        private float hoverBlend;
        private float foilPhase;

        private void Awake()
        {
            if (targetRect == null) targetRect = GetComponent<RectTransform>();
            if (selectable == null) selectable = GetComponent<Selectable>();
            EnsureVisualDecoratorsBuilt();
            UpdateNeedsTickState();
        }

        public static NightTicketButtonFX Attach(
            Component target,
            NightButtonEffectKind kind = NightButtonEffectKind.Keycap3D,
            Color? customAccent = null)
        {
            if (target == null) return null;
            GameObject go = target.gameObject;
            var fx = go.GetComponent<NightTicketButtonFX>();
            if (fx == null)
            {
                fx = go.AddComponent<NightTicketButtonFX>();
            }
            fx.Configure(kind, customAccent ?? SpikeMetaVisualFactory.Gold);
            return fx;
        }

        public void Configure(NightButtonEffectKind kind, Color accent, RectTransform optionalStampTarget = null)
        {
            targetRect = GetComponent<RectTransform>();
            selectable = GetComponent<Selectable>();
            effectKind = kind;
            accentColor = accent;
            stampBadgeRect = optionalStampTarget;

            EnsureVisualDecoratorsBuilt();
            UpdateNeedsTickState();
        }

        public void SetSelected(bool selected)
        {
            if (isSelected == selected) return;
            isSelected = selected;
            UpdateDecoratorsImmediate();
            UpdateNeedsTickState();
        }

        private void EnsureVisualDecoratorsBuilt()
        {
            if (targetRect == null) return;

            if ((effectKind == NightButtonEffectKind.FoilWave || effectKind == NightButtonEffectKind.AccentSlide) &&
                GetComponent<RectMask2D>() == null && GetComponent<Mask>() == null)
            {
                gameObject.AddComponent<RectMask2D>();
            }

            if (topHighlight == null)
            {
                Transform existing = transform.Find("FX_Top3DHighlight");
                topHighlight = existing != null ? existing.GetComponent<Image>() : null;
                if (topHighlight == null)
                {
                    topHighlight = SpikeMetaVisualFactory.CreateImage(
                        "FX_Top3DHighlight",
                        transform,
                        SpikeMetaVisualFactory.GetWhiteSprite(),
                        new Color(1f, 1f, 1f, effectKind == NightButtonEffectKind.TicketStamp ? 0.35f : 0.14f),
                        raycastTarget: false);
                    topHighlight.rectTransform.anchorMin = new Vector2(0f, 1f);
                    topHighlight.rectTransform.anchorMax = new Vector2(1f, 1f);
                    topHighlight.rectTransform.pivot = new Vector2(0.5f, 1f);
                    topHighlight.rectTransform.offsetMin = new Vector2(2f, -1.5f);
                    topHighlight.rectTransform.offsetMax = new Vector2(-2f, 0f);
                }
            }

            if (lipBottom == null)
            {
                Transform existing = transform.Find("FX_Bottom3DLip");
                lipBottom = existing != null ? existing.GetComponent<Image>() : null;
                if (lipBottom == null)
                {
                    Color lipCol = effectKind == NightButtonEffectKind.FoilWave
                        ? SpikeMetaVisualFactory.GoldDeepLip
                        : (effectKind == NightButtonEffectKind.TicketStamp
                            ? new Color(0.72f, 0.68f, 0.60f, 0.95f)
                            : SpikeMetaVisualFactory.KeycapDarkLip);
                    lipBottom = SpikeMetaVisualFactory.CreateImage(
                        "FX_Bottom3DLip",
                        transform,
                        SpikeMetaVisualFactory.GetWhiteSprite(),
                        lipCol,
                        raycastTarget: false);
                    lipBottom.rectTransform.anchorMin = new Vector2(0f, 0f);
                    lipBottom.rectTransform.anchorMax = new Vector2(1f, 0f);
                    lipBottom.rectTransform.pivot = new Vector2(0.5f, 0f);
                    float lipH = effectKind == NightButtonEffectKind.FoilWave ? 3f : 2.5f;
                    lipBottom.rectTransform.offsetMin = new Vector2(1f, 0f);
                    lipBottom.rectTransform.offsetMax = new Vector2(-1f, lipH);
                }
            }

            if (effectKind == NightButtonEffectKind.FoilWave && foilSweepImg == null)
            {
                Transform existing = transform.Find("FX_FoilSheen");
                foilSweepImg = existing != null ? existing.GetComponent<Image>() : null;
                if (foilSweepImg == null)
                {
                    foilSweepImg = SpikeMetaVisualFactory.CreateImage(
                        "FX_FoilSheen",
                        transform,
                        SpikeMetaVisualFactory.GetDiagonalSheenSprite(),
                        new Color(1f, 0.98f, 0.90f, 0.28f),
                        raycastTarget: false);
                    foilSweepImg.rectTransform.anchorMin = new Vector2(0f, 0f);
                    foilSweepImg.rectTransform.anchorMax = new Vector2(0f, 1f);
                    foilSweepImg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                    foilSweepImg.rectTransform.sizeDelta = new Vector2(140f, 40f);
                    foilSweepImg.rectTransform.anchoredPosition = new Vector2(-120f, 0f);
                    foilSweepImg.gameObject.SetActive(false);
                }
            }

            if (effectKind == NightButtonEffectKind.CornerReticle && reticleCorners[0] == null)
            {
                // Tactical Top-Left + Bottom-Right L-brackets matching Night Ticket v0.1.0 (.reticle-tl / .reticle-br)
                Vector2[] anchors =
                {
                    new Vector2(0f, 1f),
                    new Vector2(1f, 0f)
                };
                for (int i = 0; i < anchors.Length; i++)
                {
                    var cRt = SpikeMetaVisualFactory.CreateAnchoredRect(
                        $"FX_Reticle_{i}",
                        transform,
                        anchors[i],
                        anchors[i],
                        Vector2.zero,
                        new Vector2(14f, 14f));
                    reticleCorners[i] = cRt;

                    float xSign = anchors[i].x < 0.5f ? 1f : -1f;
                    float ySign = anchors[i].y < 0.5f ? 1f : -1f;

                    var hArm = SpikeMetaVisualFactory.CreateImage("H", cRt, SpikeMetaVisualFactory.GetWhiteSprite(), accentColor, false);
                    hArm.rectTransform.anchorMin = anchors[i];
                    hArm.rectTransform.anchorMax = anchors[i];
                    hArm.rectTransform.pivot = anchors[i];
                    hArm.rectTransform.anchoredPosition = new Vector2(xSign * 5f, ySign * 5f);
                    hArm.rectTransform.sizeDelta = new Vector2(12f, 2.5f);

                    var vArm = SpikeMetaVisualFactory.CreateImage("V", cRt, SpikeMetaVisualFactory.GetWhiteSprite(), accentColor, false);
                    vArm.rectTransform.anchorMin = anchors[i];
                    vArm.rectTransform.anchorMax = anchors[i];
                    vArm.rectTransform.pivot = anchors[i];
                    vArm.rectTransform.anchoredPosition = new Vector2(xSign * 5f, ySign * 5f);
                    vArm.rectTransform.sizeDelta = new Vector2(2.5f, 12f);

                    reticleImages[i * 2] = hArm;
                    reticleImages[i * 2 + 1] = vArm;
                }
            }

            if (effectKind == NightButtonEffectKind.AuraPulse && auraBarImg == null)
            {
                auraBarImg = SpikeMetaVisualFactory.CreateImage(
                    "FX_AuraBar",
                    transform,
                    SpikeMetaVisualFactory.GetWhiteSprite(),
                    new Color(accentColor.r, accentColor.g, accentColor.b, 0.45f),
                    raycastTarget: false);
                auraBarImg.rectTransform.anchorMin = new Vector2(0.12f, 0f);
                auraBarImg.rectTransform.anchorMax = new Vector2(0.88f, 0f);
                auraBarImg.rectTransform.pivot = new Vector2(0.5f, 0f);
                auraBarImg.rectTransform.offsetMin = new Vector2(0f, 1.5f);
                auraBarImg.rectTransform.offsetMax = new Vector2(0f, 3.5f);
            }

            if (effectKind == NightButtonEffectKind.AccentSlide && leftRailImg == null)
            {
                leftRailImg = SpikeMetaVisualFactory.CreateImage(
                    "FX_AccentRail",
                    transform,
                    SpikeMetaVisualFactory.GetWhiteSprite(),
                    accentColor,
                    raycastTarget: false);
                leftRailImg.rectTransform.anchorMin = new Vector2(0f, 0.5f);
                leftRailImg.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                leftRailImg.rectTransform.pivot = new Vector2(0f, 0.5f);
                leftRailImg.rectTransform.anchoredPosition = new Vector2(1f, 0f);
                leftRailImg.rectTransform.sizeDelta = new Vector2(3f, 16f);
            }

            UpdateDecoratorsImmediate();
        }

        private bool IsInteractable()
        {
            return selectable == null || selectable.IsInteractable();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!IsInteractable()) return;
            isHovered = true;
            if (effectKind == NightButtonEffectKind.FoilWave)
            {
                foilPhase = 0.001f;
                if (foilSweepImg != null) foilSweepImg.gameObject.SetActive(true);
            }
            UpdateNeedsTickState();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            isHovered = false;
            isPressed = false;
            UpdateNeedsTickState();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!IsInteractable()) return;
            isPressed = true;
            SpawnRipple(eventData);
            if (effectKind == NightButtonEffectKind.FoilWave)
            {
                foilPhase = 0.001f;
                if (foilSweepImg != null) foilSweepImg.gameObject.SetActive(true);
            }
            UpdateNeedsTickState();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            isPressed = false;
            UpdateNeedsTickState();
        }

        private void SpawnRipple(PointerEventData eventData)
        {
            if (targetRect == null || !Application.isPlaying || Application.isBatchMode) return;

            if (rippleImage == null)
            {
                if (GetComponent<RectMask2D>() == null && GetComponent<Mask>() == null)
                {
                    gameObject.AddComponent<RectMask2D>();
                }
                rippleImage = SpikeMetaVisualFactory.CreateImage(
                    "FX_TapRipple",
                    transform,
                    SpikeMetaVisualFactory.GetCircleFillSprite(),
                    new Color(1f, 1f, 1f, 0f),
                    raycastTarget: false);
                rippleImage.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                rippleImage.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                rippleImage.rectTransform.sizeDelta = new Vector2(92f, 92f);
            }

            if (eventData != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    targetRect,
                    eventData.position,
                    eventData.pressEventCamera,
                    out Vector2 localPt))
            {
                Vector2 centerOffset = localPt - targetRect.rect.center;
                rippleImage.rectTransform.anchoredPosition = centerOffset;
            }
            else
            {
                rippleImage.rectTransform.anchoredPosition = Vector2.zero;
            }

            rippleElapsed = 0f;
            rippleImage.gameObject.SetActive(true);
            rippleImage.transform.SetAsLastSibling();
        }

        private void OnDisable()
        {
            isHovered = false;
            isPressed = false;
            currentScale = 1f;
            hoverBlend = 0f;
            rippleElapsed = -1f;
            foilPhase = 0f;
            if (targetRect != null) targetRect.localScale = Vector3.one;
            if (rippleImage != null) rippleImage.gameObject.SetActive(false);
            if (foilSweepImg != null) foilSweepImg.gameObject.SetActive(false);
        }

        private void UpdateNeedsTickState()
        {
            if (!Application.isPlaying || Application.isBatchMode)
            {
                enabled = false;
                return;
            }

            bool continuous = effectKind == NightButtonEffectKind.AuraPulse || isSelected;
            bool transientActive = isHovered || isPressed || rippleElapsed >= 0f || foilPhase > 0f ||
                                   Mathf.Abs(currentScale - 1f) > 0.001f || hoverBlend > 0.001f;
            enabled = continuous || transientActive;
        }

        private void UpdateDecoratorsImmediate()
        {
            float activeAmt = (isHovered || isSelected) ? 1f : 0f;
            if (effectKind == NightButtonEffectKind.CornerReticle && reticleCorners[0] != null)
            {
                float alpha = isSelected ? 0.96f : Mathf.Lerp(0.38f, 0.95f, activeAmt);
                Color c = new Color(accentColor.r, accentColor.g, accentColor.b, alpha);
                for (int i = 0; i < reticleImages.Length; i++)
                {
                    if (reticleImages[i] != null) reticleImages[i].color = c;
                }
            }
            if (effectKind == NightButtonEffectKind.AccentSlide && leftRailImg != null && targetRect != null)
            {
                float h = Mathf.Max(18f, targetRect.rect.height * Mathf.Lerp(0.28f, 0.76f, activeAmt));
                leftRailImg.rectTransform.sizeDelta = new Vector2(isSelected ? 4f : 3f, h);
                leftRailImg.color = new Color(accentColor.r, accentColor.g, accentColor.b, Mathf.Lerp(0.45f, 1f, activeAmt));
            }
        }

        private void Update()
        {
            if (targetRect == null)
            {
                enabled = false;
                return;
            }

            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            float targetScale = !IsInteractable() ? 1f : (isPressed ? PressScale : (isHovered ? HoverScale : 1f));
            currentScale = Mathf.Lerp(currentScale, targetScale, 1f - Mathf.Exp(-ScaleLerpSpeed * dt));
            targetRect.localScale = new Vector3(currentScale, currentScale, 1f);

            float targetHover = (isHovered || isSelected) ? 1f : 0f;
            hoverBlend = Mathf.MoveTowards(hoverBlend, targetHover, dt * 7.5f);

            if (topHighlight != null)
            {
                float baseA = effectKind == NightButtonEffectKind.TicketStamp ? 0.45f : 0.12f;
                topHighlight.color = new Color(1f, 1f, 1f, Mathf.Lerp(baseA, baseA + 0.22f, hoverBlend));
            }

            if (effectKind == NightButtonEffectKind.FoilWave && foilSweepImg != null)
            {
                if (foilPhase > 0f)
                {
                    foilPhase += dt * 1.85f;
                    float w = Mathf.Max(180f, targetRect.rect.width);
                    float x = Mathf.Lerp(-90f, w + 90f, Mathf.Clamp01(foilPhase));
                    foilSweepImg.rectTransform.anchoredPosition = new Vector2(x, 0f);
                    if (foilPhase >= 1f)
                    {
                        foilPhase = 0f;
                        foilSweepImg.gameObject.SetActive(false);
                    }
                }
            }
            else if (effectKind == NightButtonEffectKind.CornerReticle && reticleCorners[0] != null)
            {
                float pulse = isSelected ? 0.08f * Mathf.Sin(Time.unscaledTime * 2.6f) : 0f;
                float a = Mathf.Clamp01(Mathf.Lerp(0.38f, 0.96f, hoverBlend) + pulse);
                Color c = new Color(accentColor.r, accentColor.g, accentColor.b, a);
                for (int i = 0; i < reticleImages.Length; i++)
                {
                    if (reticleImages[i] != null) reticleImages[i].color = c;
                }
            }
            else if (effectKind == NightButtonEffectKind.AuraPulse && auraBarImg != null)
            {
                float breath = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.6f);
                float a = Mathf.Lerp(0.24f, 0.68f, breath) + hoverBlend * 0.22f;
                auraBarImg.color = new Color(accentColor.r, accentColor.g, accentColor.b, Mathf.Clamp01(a));
            }
            else if (effectKind == NightButtonEffectKind.AccentSlide && leftRailImg != null)
            {
                float h = Mathf.Max(16f, targetRect.rect.height * Mathf.Lerp(0.28f, 0.78f, hoverBlend));
                leftRailImg.rectTransform.sizeDelta = new Vector2(hoverBlend > 0.5f ? 3.5f : 2.5f, h);
                leftRailImg.color = new Color(accentColor.r, accentColor.g, accentColor.b, Mathf.Lerp(0.45f, 1f, hoverBlend));
            }
            else if (effectKind == NightButtonEffectKind.TicketStamp && stampBadgeRect != null)
            {
                stampBadgeRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, -6f, hoverBlend));
                stampBadgeRect.localScale = Vector3.one * (1f + hoverBlend * 0.05f);
            }

            if (rippleElapsed >= 0f && rippleImage != null)
            {
                rippleElapsed += dt;
                float rt = Mathf.Clamp01(rippleElapsed / RippleDuration);
                float ease = 1f - (1f - rt) * (1f - rt);
                float sc = Mathf.Lerp(0.18f, 2.6f, ease);
                rippleImage.rectTransform.localScale = new Vector3(sc, sc, 1f);
                Color rc = effectKind == NightButtonEffectKind.TicketStamp
                    ? new Color(0.12f, 0.14f, 0.18f, (1f - rt) * 0.22f)
                    : new Color(1f, 0.96f, 0.86f, (1f - rt) * 0.42f);
                rippleImage.color = rc;
                if (rt >= 1f)
                {
                    rippleElapsed = -1f;
                    rippleImage.gameObject.SetActive(false);
                }
            }

            UpdateNeedsTickState();
        }
    }
}

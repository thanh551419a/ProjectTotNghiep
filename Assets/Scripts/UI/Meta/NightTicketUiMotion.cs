using System;
using UnityEngine;
using UnityEngine.UI;

namespace Spike.UI.Meta
{
    public enum MetaNumberFormatMode : byte
    {
        ThousandsN0 = 0,
        CompactKiloMega = 1
    }

    public enum MetaScaleCurveKind : byte
    {
        PulseBell = 0,
        StampBounce = 1,
        OvershootPop = 2,
        CardFlipX = 3,
        SocketCompressPop = 4
    }

    /// <summary>
    /// Reusable, zero-GC, Time.unscaledDeltaTime-driven UI motion coordinator for Night Ticket Meta &amp; HUD polish.
    /// Instantly settles to exact authoritative end states whenever !Application.isPlaying, in batchmode,
    /// or during deterministic QA fast-path execution.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NightTicketUiMotion : MonoBehaviour
    {
        public const int DefaultScopeId = 0;
        public const int GachaSingleScopeId = 101;
        public const int GachaTenScopeId = 102;
        public const int VictoryStarsScopeId = 201;

        public const float CurrencyRollDuration = 0.32f;
        public const float CurrencyPulseDuration = 0.20f;
        public const float CurrencyPulsePeakScale = 1.14f;

        public const float ScorePunchDuration = 0.22f;
        public const float ScorePunchPeakScale = 1.30f;

        public const float StarRevealStagger = 0.15f;
        public const float StarRevealDuration = 0.24f;
        public const float StarRevealStartScale = 1.85f;
        public const float StarRevealDipScale = 0.94f;

        public const float GachaTenStagger = 0.06f;
        public const float GachaCardFlipDuration = 0.21f;

        public const float UpgradeBarDuration = 0.22f;
        public const float UpgradeValuePopScale = 1.16f;
        public const float BreakthroughPipStartScale = 1.65f;
        public const float BreakthroughPipDuration = 0.26f;

        public const float FusionSocketPulseDuration = 0.22f;
        public const float FusionOutputPopDuration = 0.26f;

        private const int MaxScaleSlots = 48;
        private const int MaxNumberSlots = 12;
        private const int MaxBarSlots = 16;
        private const int MaxAuraSlots = 24;
        private const float MaxFrameDeltaSeconds = 0.05f;

        private struct ScaleSlot
        {
            public bool active;
            public bool started;
            public int scopeId;
            public RectTransform target;
            public CanvasGroup canvasGroup;
            public MetaScaleCurveKind curveKind;
            public Vector3 endScale;
            public float paramA;
            public float paramB;
            public float delay;
            public float duration;
            public float elapsed;
            public bool fadeAlpha;
            public bool playBreakthroughChimeOnStart;
            public bool playHoverTickOnStart;
        }

        private struct NumberSlot
        {
            public bool active;
            public int scopeId;
            public Text target;
            public MetaNumberFormatMode formatMode;
            public int startValue;
            public int endValue;
            public int currentDisplayed;
            public int lastWritten;
            public float duration;
            public float elapsed;
        }

        private struct BarSlot
        {
            public bool active;
            public int scopeId;
            public RectTransform targetRect;
            public Image targetFilledImage;
            public bool useFillAmount;
            public float startVal;
            public float endVal;
            public float duration;
            public float elapsed;
        }

        private struct AuraSlot
        {
            public bool active;
            public bool started;
            public int scopeId;
            public Graphic targetGraphic;
            public RectTransform targetRect;
            public Color baseColor;
            public float startAlpha;
            public float peakAlpha;
            public float endAlpha;
            public float startScale;
            public float peakScale;
            public float endScale;
            public float delay;
            public float duration;
            public float elapsed;
        }

        private static NightTicketUiMotion instance;
        public static bool ForceImmediateSettleForTests { get; set; }

        private readonly ScaleSlot[] scaleSlots = new ScaleSlot[MaxScaleSlots];
        private readonly NumberSlot[] numberSlots = new NumberSlot[MaxNumberSlots];
        private readonly BarSlot[] barSlots = new BarSlot[MaxBarSlots];
        private readonly AuraSlot[] auraSlots = new AuraSlot[MaxAuraSlots];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            instance = null;
            ForceImmediateSettleForTests = false;
        }

        public static bool ShouldSettleImmediately()
        {
            return !Application.isPlaying
                || Application.isBatchMode
                || Time.captureFramerate > 0
                || SpikeSceneSlideTransition.ForceImmediateLoadForTests
                || ForceImmediateSettleForTests;
        }

        private static NightTicketUiMotion EnsureRuntimeInstance()
        {
            if (instance != null) return instance;
            if (!Application.isPlaying) return null;

            instance = FindAnyObjectByType<NightTicketUiMotion>();
            if (instance != null) return instance;

            var go = new GameObject("NightTicketUiMotion");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<NightTicketUiMotion>();
            return instance;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            if (Application.isPlaying)
            {
                DontDestroyOnLoad(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }

        private void Update()
        {
            float dt = Mathf.Min(MaxFrameDeltaSeconds, Mathf.Max(0f, Time.unscaledDeltaTime));
            bool anyActive = StepInternal(dt);
            if (!anyActive)
            {
                enabled = false;
            }
        }

        // =====================================================================
        // PURE DETERMINISTIC EASING & CURVE EVALUATORS
        // =====================================================================
        public static float EvaluateEaseInQuad(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t;
        }

        public static float EvaluateEaseOutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            float inv = 1f - t;
            return 1f - (inv * inv * inv);
        }

        public static float EvaluateEaseOutBack(float t, float overshoot = 1.70158f)
        {
            t = Mathf.Clamp01(t);
            float u = t - 1f;
            return 1f + (overshoot + 1f) * (u * u * u) + overshoot * (u * u);
        }

        public static float EvaluatePulseBell(float t, float peakScale)
        {
            t = Mathf.Clamp01(t);
            const float split = 0.36f;
            if (t < split)
            {
                float u = t / split;
                float easeUp = 1f - (1f - u) * (1f - u);
                return Mathf.LerpUnclamped(1f, peakScale, easeUp);
            }
            float d = (t - split) / (1f - split);
            float easeDown = EvaluateEaseOutCubic(d);
            return Mathf.LerpUnclamped(peakScale, 1f, easeDown);
        }

        public static float EvaluateStampBounce(float t, float startScale, float dipScale)
        {
            t = Mathf.Clamp01(t);
            const float impactSplit = 0.62f;
            if (t < impactSplit)
            {
                float u = t / impactSplit;
                float easeImpact = EvaluateEaseOutCubic(u);
                return Mathf.LerpUnclamped(startScale, dipScale, easeImpact);
            }
            float settleT = (t - impactSplit) / (1f - impactSplit);
            return Mathf.LerpUnclamped(dipScale, 1f, EvaluateEaseOutCubic(settleT));
        }

        public static float EvaluateCardFlipScaleX(float t)
        {
            t = Mathf.Clamp01(t);
            const float peakSplit = 0.72f;
            if (t < peakSplit)
            {
                float u = t / peakSplit;
                return Mathf.LerpUnclamped(0.05f, 1.06f, EvaluateEaseOutCubic(u));
            }
            float v = (t - peakSplit) / (1f - peakSplit);
            return Mathf.LerpUnclamped(1.06f, 1f, EvaluateEaseOutCubic(v));
        }

        public static string FormatNumber(int value, MetaNumberFormatMode mode)
        {
            if (mode == MetaNumberFormatMode.CompactKiloMega)
            {
                if (value >= 1000000) return $"{value / 1000000f:0.0}M";
                if (value >= 10000) return $"{value / 1000f:0.0}K";
                return value.ToString("N0");
            }
            return value.ToString("N0");
        }

        // =====================================================================
        // PUBLIC MOTION COMMANDS
        // =====================================================================
        public static void PlayPulseScale(
            RectTransform target,
            float peakScale = CurrencyPulsePeakScale,
            float duration = CurrencyPulseDuration,
            float delay = 0f,
            int scopeId = DefaultScopeId)
        {
            if (target == null) return;
            Vector3 rest = ResolveCleanEndScale(target);
            if (ShouldSettleImmediately() || duration <= 0.0001f)
            {
                target.localScale = rest;
                return;
            }

            NightTicketUiMotion mgr = EnsureRuntimeInstance();
            if (mgr == null)
            {
                target.localScale = rest;
                return;
            }

            mgr.EnqueueScale(
                target,
                null,
                MetaScaleCurveKind.PulseBell,
                rest,
                peakScale,
                1f,
                delay,
                duration,
                fadeAlpha: false,
                playBreakthroughChime: false,
                playHoverTick: false,
                scopeId: scopeId);
        }

        public static void PlayStampScale(
            RectTransform target,
            float startScale = StarRevealStartScale,
            float dipScale = StarRevealDipScale,
            float duration = StarRevealDuration,
            float delay = 0f,
            bool playTickOnReveal = false,
            int scopeId = DefaultScopeId)
        {
            if (target == null) return;
            Vector3 rest = ResolveCleanEndScale(target);
            if (ShouldSettleImmediately() || duration <= 0.0001f)
            {
                target.localScale = rest;
                return;
            }

            NightTicketUiMotion mgr = EnsureRuntimeInstance();
            if (mgr == null)
            {
                target.localScale = rest;
                return;
            }

            if (delay > 0f)
            {
                target.localScale = Vector3.zero;
            }
            else
            {
                target.localScale = new Vector3(rest.x * startScale, rest.y * startScale, 1f);
            }

            mgr.EnqueueScale(
                target,
                null,
                MetaScaleCurveKind.StampBounce,
                rest,
                startScale,
                dipScale,
                delay,
                duration,
                fadeAlpha: false,
                playBreakthroughChime: false,
                playHoverTick: playTickOnReveal,
                scopeId: scopeId);
        }

        public static void PlayOvershootPop(
            RectTransform target,
            float startScale = 0.72f,
            float peakScale = 1.18f,
            float duration = 0.25f,
            float delay = 0f,
            CanvasGroup optionalCanvasGroup = null,
            int scopeId = DefaultScopeId)
        {
            if (target == null) return;
            Vector3 rest = ResolveCleanEndScale(target);
            if (ShouldSettleImmediately() || duration <= 0.0001f)
            {
                target.localScale = rest;
                if (optionalCanvasGroup != null) optionalCanvasGroup.alpha = 1f;
                return;
            }

            NightTicketUiMotion mgr = EnsureRuntimeInstance();
            if (mgr == null)
            {
                target.localScale = rest;
                if (optionalCanvasGroup != null) optionalCanvasGroup.alpha = 1f;
                return;
            }

            target.localScale = delay > 0f
                ? Vector3.zero
                : new Vector3(rest.x * startScale, rest.y * startScale, 1f);
            if (optionalCanvasGroup != null)
            {
                optionalCanvasGroup.alpha = 0f;
            }

            mgr.EnqueueScale(
                target,
                optionalCanvasGroup,
                MetaScaleCurveKind.OvershootPop,
                rest,
                startScale,
                peakScale,
                delay,
                duration,
                fadeAlpha: optionalCanvasGroup != null,
                playBreakthroughChime: false,
                playHoverTick: false,
                scopeId: scopeId);
        }

        public static void PlaySocketCompressPop(
            RectTransform target,
            float duration = FusionSocketPulseDuration,
            float delay = 0f,
            int scopeId = DefaultScopeId)
        {
            if (target == null) return;
            Vector3 rest = ResolveCleanEndScale(target);
            if (ShouldSettleImmediately() || duration <= 0.0001f)
            {
                target.localScale = rest;
                return;
            }

            NightTicketUiMotion mgr = EnsureRuntimeInstance();
            if (mgr == null)
            {
                target.localScale = rest;
                return;
            }

            mgr.EnqueueScale(
                target,
                null,
                MetaScaleCurveKind.SocketCompressPop,
                rest,
                0.82f,
                1.08f,
                delay,
                duration,
                fadeAlpha: false,
                playBreakthroughChime: false,
                playHoverTick: false,
                scopeId: scopeId);
        }

        public static void PlayCardFlipReveal(
            RectTransform target,
            CanvasGroup optionalCanvasGroup,
            float duration = GachaCardFlipDuration,
            float delay = 0f,
            bool playBreakthroughChimeOnFlip = false,
            int scopeId = GachaTenScopeId)
        {
            if (target == null) return;
            Vector3 rest = ResolveCleanEndScale(target);
            if (ShouldSettleImmediately() || duration <= 0.0001f)
            {
                target.localScale = rest;
                if (optionalCanvasGroup != null) optionalCanvasGroup.alpha = 1f;
                if (playBreakthroughChimeOnFlip && Application.isPlaying && !Application.isBatchMode)
                {
                    SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Breakthrough);
                }
                return;
            }

            NightTicketUiMotion mgr = EnsureRuntimeInstance();
            if (mgr == null)
            {
                target.localScale = rest;
                if (optionalCanvasGroup != null) optionalCanvasGroup.alpha = 1f;
                return;
            }

            target.localScale = new Vector3(rest.x * 0.05f, rest.y * 0.92f, 1f);
            if (optionalCanvasGroup != null)
            {
                optionalCanvasGroup.alpha = delay > 0f ? 0f : 0.25f;
            }
            if (delay <= 0f && playBreakthroughChimeOnFlip)
            {
                SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Breakthrough);
                playBreakthroughChimeOnFlip = false;
            }

            mgr.EnqueueScale(
                target,
                optionalCanvasGroup,
                MetaScaleCurveKind.CardFlipX,
                rest,
                0.05f,
                1.06f,
                delay,
                duration,
                fadeAlpha: optionalCanvasGroup != null,
                playBreakthroughChime: playBreakthroughChimeOnFlip,
                playHoverTick: delay > 0f && !playBreakthroughChimeOnFlip,
                scopeId: scopeId);
        }

        public static void RollCurrencyInt(
            Text target,
            int fromValue,
            int toValue,
            MetaNumberFormatMode formatMode,
            float duration = CurrencyRollDuration,
            int scopeId = DefaultScopeId)
        {
            if (target == null) return;
            if (fromValue == toValue || ShouldSettleImmediately() || duration <= 0.0001f)
            {
                CancelNumberSlotFor(target);
                target.text = FormatNumber(toValue, formatMode);
                return;
            }

            NightTicketUiMotion mgr = EnsureRuntimeInstance();
            if (mgr == null)
            {
                target.text = FormatNumber(toValue, formatMode);
                return;
            }

            mgr.EnqueueNumberRoll(target, fromValue, toValue, formatMode, duration, scopeId);
        }

        public static void TweenBarAnchorMaxX(
            RectTransform fillRect,
            float fromX,
            float toX,
            float duration = UpgradeBarDuration,
            int scopeId = DefaultScopeId)
        {
            if (fillRect == null) return;
            fromX = Mathf.Clamp01(fromX);
            toX = Mathf.Clamp01(toX);
            if (Mathf.Abs(toX - fromX) <= 0.0005f || ShouldSettleImmediately() || duration <= 0.0001f)
            {
                CancelBarSlotFor(fillRect, null);
                fillRect.anchorMax = new Vector2(toX, fillRect.anchorMax.y);
                return;
            }

            NightTicketUiMotion mgr = EnsureRuntimeInstance();
            if (mgr == null)
            {
                fillRect.anchorMax = new Vector2(toX, fillRect.anchorMax.y);
                return;
            }

            fillRect.anchorMax = new Vector2(fromX, fillRect.anchorMax.y);
            mgr.EnqueueBar(fillRect, null, false, fromX, toX, duration, scopeId);
        }

        public static void TweenImageFill(
            Image fillImage,
            float fromFill,
            float toFill,
            float duration = UpgradeBarDuration,
            int scopeId = DefaultScopeId)
        {
            if (fillImage == null) return;
            fromFill = Mathf.Clamp01(fromFill);
            toFill = Mathf.Clamp01(toFill);
            if (Mathf.Abs(toFill - fromFill) <= 0.0005f || ShouldSettleImmediately() || duration <= 0.0001f)
            {
                CancelBarSlotFor(null, fillImage);
                fillImage.fillAmount = toFill;
                return;
            }

            NightTicketUiMotion mgr = EnsureRuntimeInstance();
            if (mgr == null)
            {
                fillImage.fillAmount = toFill;
                return;
            }

            fillImage.fillAmount = fromFill;
            mgr.EnqueueBar(null, fillImage, true, fromFill, toFill, duration, scopeId);
        }

        public static void PlayGraphicAuraPulse(
            Graphic graphic,
            Color tintRgb,
            float startAlpha,
            float peakAlpha,
            float endAlpha,
            float startScale = 0.88f,
            float peakScale = 1.18f,
            float endScale = 1f,
            float duration = 0.36f,
            float delay = 0f,
            int scopeId = DefaultScopeId)
        {
            if (graphic == null) return;
            RectTransform rt = graphic.rectTransform;
            if (ShouldSettleImmediately() || duration <= 0.0001f)
            {
                CancelAuraSlotFor(graphic);
                graphic.color = new Color(tintRgb.r, tintRgb.g, tintRgb.b, endAlpha);
                if (rt != null) rt.localScale = new Vector3(endScale, endScale, 1f);
                return;
            }

            NightTicketUiMotion mgr = EnsureRuntimeInstance();
            if (mgr == null)
            {
                graphic.color = new Color(tintRgb.r, tintRgb.g, tintRgb.b, endAlpha);
                if (rt != null) rt.localScale = new Vector3(endScale, endScale, 1f);
                return;
            }

            graphic.color = new Color(tintRgb.r, tintRgb.g, tintRgb.b, delay > 0f ? 0f : startAlpha);
            if (rt != null)
            {
                rt.localScale = new Vector3(startScale, startScale, 1f);
            }
            mgr.EnqueueAura(graphic, tintRgb, startAlpha, peakAlpha, endAlpha, startScale, peakScale, endScale, delay, duration, scopeId);
        }

        public static bool HasActiveInScope(int scopeId)
        {
            if (instance == null) return false;
            for (int i = 0; i < MaxScaleSlots; i++)
                if (instance.scaleSlots[i].active && instance.scaleSlots[i].scopeId == scopeId) return true;
            for (int i = 0; i < MaxNumberSlots; i++)
                if (instance.numberSlots[i].active && instance.numberSlots[i].scopeId == scopeId) return true;
            for (int i = 0; i < MaxBarSlots; i++)
                if (instance.barSlots[i].active && instance.barSlots[i].scopeId == scopeId) return true;
            for (int i = 0; i < MaxAuraSlots; i++)
                if (instance.auraSlots[i].active && instance.auraSlots[i].scopeId == scopeId) return true;
            return false;
        }

        public static void FinishScopeImmediately(int scopeId)
        {
            if (instance == null) return;
            instance.SettleScopeInternal(scopeId, matchAllScopes: false);
        }

        public static void SettleAllImmediately()
        {
            if (instance == null) return;
            instance.SettleScopeInternal(0, matchAllScopes: true);
        }

        // =====================================================================
        // INTERNAL ZERO-GC SLOT MANAGEMENT & UPDATE STEPPING
        // =====================================================================
        private static Vector3 ResolveCleanEndScale(RectTransform rt)
        {
            if (rt == null) return Vector3.one;
            if (instance != null)
            {
                for (int i = 0; i < MaxScaleSlots; i++)
                {
                    if (instance.scaleSlots[i].active && ReferenceEquals(instance.scaleSlots[i].target, rt))
                    {
                        return instance.scaleSlots[i].endScale;
                    }
                }
            }
            float signX = rt.localScale.x < -0.0001f ? -1f : 1f;
            return new Vector3(signX, 1f, 1f);
        }

        private static void CancelNumberSlotFor(Text target)
        {
            if (instance == null || target == null) return;
            for (int i = 0; i < MaxNumberSlots; i++)
            {
                if (instance.numberSlots[i].active && ReferenceEquals(instance.numberSlots[i].target, target))
                {
                    instance.numberSlots[i].active = false;
                    instance.numberSlots[i].target = null;
                }
            }
        }

        private static void CancelBarSlotFor(RectTransform rect, Image img)
        {
            if (instance == null) return;
            for (int i = 0; i < MaxBarSlots; i++)
            {
                if (!instance.barSlots[i].active) continue;
                if ((rect != null && ReferenceEquals(instance.barSlots[i].targetRect, rect)) ||
                    (img != null && ReferenceEquals(instance.barSlots[i].targetFilledImage, img)))
                {
                    instance.barSlots[i].active = false;
                    instance.barSlots[i].targetRect = null;
                    instance.barSlots[i].targetFilledImage = null;
                }
            }
        }

        private static void CancelAuraSlotFor(Graphic g)
        {
            if (instance == null || g == null) return;
            for (int i = 0; i < MaxAuraSlots; i++)
            {
                if (instance.auraSlots[i].active && ReferenceEquals(instance.auraSlots[i].targetGraphic, g))
                {
                    instance.auraSlots[i].active = false;
                    instance.auraSlots[i].targetGraphic = null;
                    instance.auraSlots[i].targetRect = null;
                }
            }
        }

        private void EnqueueScale(
            RectTransform target,
            CanvasGroup cg,
            MetaScaleCurveKind curve,
            Vector3 endScale,
            float paramA,
            float paramB,
            float delay,
            float duration,
            bool fadeAlpha,
            bool playBreakthroughChime,
            bool playHoverTick,
            int scopeId)
        {
            int slotIdx = -1;
            for (int i = 0; i < MaxScaleSlots; i++)
            {
                if (scaleSlots[i].active && ReferenceEquals(scaleSlots[i].target, target))
                {
                    slotIdx = i;
                    break;
                }
                if (slotIdx < 0 && !scaleSlots[i].active)
                {
                    slotIdx = i;
                }
            }
            if (slotIdx < 0)
            {
                SettleScaleSlot(ref scaleSlots[0]);
                slotIdx = 0;
            }

            scaleSlots[slotIdx] = new ScaleSlot
            {
                active = true,
                started = delay <= 0f,
                scopeId = scopeId,
                target = target,
                canvasGroup = cg,
                curveKind = curve,
                endScale = endScale,
                paramA = paramA,
                paramB = paramB,
                delay = Mathf.Max(0f, delay),
                duration = Mathf.Max(0.01f, duration),
                elapsed = 0f,
                fadeAlpha = fadeAlpha,
                playBreakthroughChimeOnStart = playBreakthroughChime,
                playHoverTickOnStart = playHoverTick
            };
            enabled = true;
        }

        private void EnqueueNumberRoll(Text target, int fromVal, int toVal, MetaNumberFormatMode mode, float duration, int scopeId)
        {
            int slotIdx = -1;
            int effectiveStart = fromVal;
            for (int i = 0; i < MaxNumberSlots; i++)
            {
                if (numberSlots[i].active && ReferenceEquals(numberSlots[i].target, target))
                {
                    effectiveStart = numberSlots[i].currentDisplayed;
                    slotIdx = i;
                    break;
                }
                if (slotIdx < 0 && !numberSlots[i].active)
                {
                    slotIdx = i;
                }
            }
            if (slotIdx < 0)
            {
                SettleNumberSlot(ref numberSlots[0]);
                slotIdx = 0;
            }

            target.text = FormatNumber(effectiveStart, mode);
            numberSlots[slotIdx] = new NumberSlot
            {
                active = true,
                scopeId = scopeId,
                target = target,
                formatMode = mode,
                startValue = effectiveStart,
                endValue = toVal,
                currentDisplayed = effectiveStart,
                lastWritten = effectiveStart,
                duration = Mathf.Max(0.01f, duration),
                elapsed = 0f
            };
            enabled = true;
        }

        private void EnqueueBar(RectTransform rect, Image img, bool useFillAmount, float fromVal, float toVal, float duration, int scopeId)
        {
            int slotIdx = -1;
            for (int i = 0; i < MaxBarSlots; i++)
            {
                if (barSlots[i].active &&
                    ((rect != null && ReferenceEquals(barSlots[i].targetRect, rect)) ||
                     (img != null && ReferenceEquals(barSlots[i].targetFilledImage, img))))
                {
                    slotIdx = i;
                    break;
                }
                if (slotIdx < 0 && !barSlots[i].active)
                {
                    slotIdx = i;
                }
            }
            if (slotIdx < 0)
            {
                SettleBarSlot(ref barSlots[0]);
                slotIdx = 0;
            }

            barSlots[slotIdx] = new BarSlot
            {
                active = true,
                scopeId = scopeId,
                targetRect = rect,
                targetFilledImage = img,
                useFillAmount = useFillAmount,
                startVal = fromVal,
                endVal = toVal,
                duration = Mathf.Max(0.01f, duration),
                elapsed = 0f
            };
            enabled = true;
        }

        private void EnqueueAura(
            Graphic graphic,
            Color baseColor,
            float startAlpha,
            float peakAlpha,
            float endAlpha,
            float startScale,
            float peakScale,
            float endScale,
            float delay,
            float duration,
            int scopeId)
        {
            int slotIdx = -1;
            for (int i = 0; i < MaxAuraSlots; i++)
            {
                if (auraSlots[i].active && ReferenceEquals(auraSlots[i].targetGraphic, graphic))
                {
                    slotIdx = i;
                    break;
                }
                if (slotIdx < 0 && !auraSlots[i].active)
                {
                    slotIdx = i;
                }
            }
            if (slotIdx < 0)
            {
                SettleAuraSlot(ref auraSlots[0]);
                slotIdx = 0;
            }

            auraSlots[slotIdx] = new AuraSlot
            {
                active = true,
                started = delay <= 0f,
                scopeId = scopeId,
                targetGraphic = graphic,
                targetRect = graphic.rectTransform,
                baseColor = baseColor,
                startAlpha = startAlpha,
                peakAlpha = peakAlpha,
                endAlpha = endAlpha,
                startScale = startScale,
                peakScale = peakScale,
                endScale = endScale,
                delay = Mathf.Max(0f, delay),
                duration = Mathf.Max(0.01f, duration),
                elapsed = 0f
            };
            enabled = true;
        }

        private bool StepInternal(float dt)
        {
            bool anyRemaining = false;

            for (int i = 0; i < MaxScaleSlots; i++)
            {
                if (!scaleSlots[i].active) continue;
                ref ScaleSlot s = ref scaleSlots[i];
                if (s.target == null)
                {
                    s.active = false;
                    continue;
                }

                if (s.delay > 0f)
                {
                    s.delay -= dt;
                    if (s.delay > 0f)
                    {
                        anyRemaining = true;
                        continue;
                    }
                    s.elapsed = -s.delay;
                    s.delay = 0f;
                }
                else
                {
                    s.elapsed += dt;
                }

                if (!s.started)
                {
                    s.started = true;
                    if (s.playBreakthroughChimeOnStart)
                    {
                        SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Breakthrough);
                    }
                    else if (s.playHoverTickOnStart && SpikeMetaAudioController.Instance != null)
                    {
                        SpikeMetaAudioController.PlayMicroSfx(MetaUiMicroSfxKind.Hover, 0.72f);
                    }
                }

                float t = Mathf.Clamp01(s.elapsed / s.duration);
                ApplyScaleSlotAt(ref s, t);

                if (t >= 1f)
                {
                    SettleScaleSlot(ref s);
                }
                else
                {
                    anyRemaining = true;
                }
            }

            for (int i = 0; i < MaxNumberSlots; i++)
            {
                if (!numberSlots[i].active) continue;
                ref NumberSlot n = ref numberSlots[i];
                if (n.target == null)
                {
                    n.active = false;
                    continue;
                }

                n.elapsed += dt;
                float t = Mathf.Clamp01(n.elapsed / n.duration);
                float ease = EvaluateEaseOutCubic(t);
                int cur = Mathf.RoundToInt(Mathf.Lerp(n.startValue, n.endValue, ease));
                n.currentDisplayed = cur;

                if (cur != n.lastWritten)
                {
                    n.lastWritten = cur;
                    n.target.text = FormatNumber(cur, n.formatMode);
                }

                if (t >= 1f)
                {
                    SettleNumberSlot(ref n);
                }
                else
                {
                    anyRemaining = true;
                }
            }

            for (int i = 0; i < MaxBarSlots; i++)
            {
                if (!barSlots[i].active) continue;
                ref BarSlot b = ref barSlots[i];
                if ((b.useFillAmount && b.targetFilledImage == null) || (!b.useFillAmount && b.targetRect == null))
                {
                    b.active = false;
                    continue;
                }

                b.elapsed += dt;
                float t = Mathf.Clamp01(b.elapsed / b.duration);
                float val = Mathf.LerpUnclamped(b.startVal, b.endVal, EvaluateEaseOutCubic(t));
                if (b.useFillAmount)
                {
                    b.targetFilledImage.fillAmount = Mathf.Clamp01(val);
                }
                else
                {
                    b.targetRect.anchorMax = new Vector2(Mathf.Clamp01(val), b.targetRect.anchorMax.y);
                }

                if (t >= 1f)
                {
                    SettleBarSlot(ref b);
                }
                else
                {
                    anyRemaining = true;
                }
            }

            for (int i = 0; i < MaxAuraSlots; i++)
            {
                if (!auraSlots[i].active) continue;
                ref AuraSlot a = ref auraSlots[i];
                if (a.targetGraphic == null)
                {
                    a.active = false;
                    continue;
                }

                if (a.delay > 0f)
                {
                    a.delay -= dt;
                    if (a.delay > 0f)
                    {
                        anyRemaining = true;
                        continue;
                    }
                    a.elapsed = -a.delay;
                    a.delay = 0f;
                }
                else
                {
                    a.elapsed += dt;
                }

                a.started = true;
                float t = Mathf.Clamp01(a.elapsed / a.duration);
                const float split = 0.40f;
                float alpha;
                float sc;
                if (t < split)
                {
                    float u = EvaluateEaseOutCubic(t / split);
                    alpha = Mathf.LerpUnclamped(a.startAlpha, a.peakAlpha, u);
                    sc = Mathf.LerpUnclamped(a.startScale, a.peakScale, u);
                }
                else
                {
                    float d = EvaluateEaseOutCubic((t - split) / (1f - split));
                    alpha = Mathf.LerpUnclamped(a.peakAlpha, a.endAlpha, d);
                    sc = Mathf.LerpUnclamped(a.peakScale, a.endScale, d);
                }

                a.targetGraphic.color = new Color(a.baseColor.r, a.baseColor.g, a.baseColor.b, Mathf.Clamp01(alpha));
                if (a.targetRect != null)
                {
                    a.targetRect.localScale = new Vector3(sc, sc, 1f);
                }

                if (t >= 1f)
                {
                    SettleAuraSlot(ref a);
                }
                else
                {
                    anyRemaining = true;
                }
            }

            return anyRemaining;
        }

        private static void ApplyScaleSlotAt(ref ScaleSlot s, float t)
        {
            if (s.target == null) return;
            switch (s.curveKind)
            {
                case MetaScaleCurveKind.PulseBell:
                {
                    float m = EvaluatePulseBell(t, s.paramA);
                    s.target.localScale = new Vector3(s.endScale.x * m, s.endScale.y * m, 1f);
                    break;
                }
                case MetaScaleCurveKind.StampBounce:
                {
                    float m = EvaluateStampBounce(t, s.paramA, s.paramB);
                    s.target.localScale = new Vector3(s.endScale.x * m, s.endScale.y * m, 1f);
                    break;
                }
                case MetaScaleCurveKind.OvershootPop:
                {
                    const float split = 0.58f;
                    float m = t < split
                        ? Mathf.LerpUnclamped(s.paramA, s.paramB, EvaluateEaseOutCubic(t / split))
                        : Mathf.LerpUnclamped(s.paramB, 1f, EvaluateEaseOutCubic((t - split) / (1f - split)));
                    s.target.localScale = new Vector3(s.endScale.x * m, s.endScale.y * m, 1f);
                    break;
                }
                case MetaScaleCurveKind.CardFlipX:
                {
                    float mx = EvaluateCardFlipScaleX(t);
                    float my = t < 0.72f
                        ? Mathf.LerpUnclamped(0.92f, 1.03f, EvaluateEaseOutCubic(t / 0.72f))
                        : Mathf.LerpUnclamped(1.03f, 1f, EvaluateEaseOutCubic((t - 0.72f) / 0.28f));
                    s.target.localScale = new Vector3(s.endScale.x * mx, s.endScale.y * my, 1f);
                    break;
                }
                case MetaScaleCurveKind.SocketCompressPop:
                {
                    float m;
                    if (t < 0.35f)
                        m = Mathf.LerpUnclamped(1f, s.paramA, EvaluateEaseOutCubic(t / 0.35f));
                    else if (t < 0.72f)
                        m = Mathf.LerpUnclamped(s.paramA, s.paramB, EvaluateEaseOutCubic((t - 0.35f) / 0.37f));
                    else
                        m = Mathf.LerpUnclamped(s.paramB, 1f, EvaluateEaseOutCubic((t - 0.72f) / 0.28f));
                    s.target.localScale = new Vector3(s.endScale.x * m, s.endScale.y * m, 1f);
                    break;
                }
            }

            if (s.fadeAlpha && s.canvasGroup != null)
            {
                s.canvasGroup.alpha = Mathf.Clamp01(t * 2.2f);
            }
        }

        private void SettleScopeInternal(int scopeId, bool matchAllScopes)
        {
            for (int i = 0; i < MaxScaleSlots; i++)
            {
                if (scaleSlots[i].active && (matchAllScopes || scaleSlots[i].scopeId == scopeId))
                {
                    SettleScaleSlot(ref scaleSlots[i]);
                }
            }
            for (int i = 0; i < MaxNumberSlots; i++)
            {
                if (numberSlots[i].active && (matchAllScopes || numberSlots[i].scopeId == scopeId))
                {
                    SettleNumberSlot(ref numberSlots[i]);
                }
            }
            for (int i = 0; i < MaxBarSlots; i++)
            {
                if (barSlots[i].active && (matchAllScopes || barSlots[i].scopeId == scopeId))
                {
                    SettleBarSlot(ref barSlots[i]);
                }
            }
            for (int i = 0; i < MaxAuraSlots; i++)
            {
                if (auraSlots[i].active && (matchAllScopes || auraSlots[i].scopeId == scopeId))
                {
                    SettleAuraSlot(ref auraSlots[i]);
                }
            }
        }

        private static void SettleScaleSlot(ref ScaleSlot s)
        {
            if (s.target != null)
            {
                s.target.localScale = s.endScale;
            }
            if (s.fadeAlpha && s.canvasGroup != null)
            {
                s.canvasGroup.alpha = 1f;
            }
            s.active = false;
            s.target = null;
            s.canvasGroup = null;
        }

        private static void SettleNumberSlot(ref NumberSlot n)
        {
            if (n.target != null)
            {
                n.target.text = FormatNumber(n.endValue, n.formatMode);
            }
            n.currentDisplayed = n.endValue;
            n.lastWritten = n.endValue;
            n.active = false;
            n.target = null;
        }

        private static void SettleBarSlot(ref BarSlot b)
        {
            if (b.useFillAmount)
            {
                if (b.targetFilledImage != null)
                {
                    b.targetFilledImage.fillAmount = Mathf.Clamp01(b.endVal);
                }
            }
            else if (b.targetRect != null)
            {
                b.targetRect.anchorMax = new Vector2(Mathf.Clamp01(b.endVal), b.targetRect.anchorMax.y);
            }
            b.active = false;
            b.targetRect = null;
            b.targetFilledImage = null;
        }

        private static void SettleAuraSlot(ref AuraSlot a)
        {
            if (a.targetGraphic != null)
            {
                a.targetGraphic.color = new Color(a.baseColor.r, a.baseColor.g, a.baseColor.b, Mathf.Clamp01(a.endAlpha));
            }
            if (a.targetRect != null)
            {
                a.targetRect.localScale = new Vector3(a.endScale, a.endScale, 1f);
            }
            a.active = false;
            a.targetGraphic = null;
            a.targetRect = null;
        }
    }
}

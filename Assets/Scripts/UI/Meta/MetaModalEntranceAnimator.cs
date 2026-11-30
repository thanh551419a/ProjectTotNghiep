using UnityEngine;

namespace Spike.UI.Meta
{
    /// <summary>
    /// Reusable Night Ticket Modal Entrance Animator:
    /// Scale 0.94 -> 1.0 + subtle settle in 175ms unscaled time.
    /// </summary>
    public sealed class MetaModalEntranceAnimator : MonoBehaviour
    {
        public const float DefaultDuration = 0.175f;
        public const float DefaultSlideOffsetY = -28f;
        public const float DefaultStartScale = 0.94f;

        [SerializeField] private RectTransform cardRect;
        [SerializeField] private CanvasGroup cardCanvasGroup;
        [SerializeField] private Vector2 restingAnchoredPos;
        private float elapsed;
        private bool isAnimating;

        private void Awake()
        {
            if (cardRect == null) cardRect = GetComponent<RectTransform>();
            if (cardCanvasGroup == null) cardCanvasGroup = GetComponent<CanvasGroup>();
        }

        public static MetaModalEntranceAnimator Attach(RectTransform targetCard, Vector2 restingPosition)
        {
            if (targetCard == null) return null;

            var cg = targetCard.GetComponent<CanvasGroup>();
            if (cg == null)
            {
                cg = targetCard.gameObject.AddComponent<CanvasGroup>();
            }

            var anim = targetCard.GetComponent<MetaModalEntranceAnimator>();
            if (anim == null)
            {
                anim = targetCard.gameObject.AddComponent<MetaModalEntranceAnimator>();
            }

            anim.cardRect = targetCard;
            anim.cardCanvasGroup = cg;
            anim.restingAnchoredPos = restingPosition;
            anim.enabled = false;
            return anim;
        }

        public void PlayEntrance()
        {
            if (cardRect == null) cardRect = GetComponent<RectTransform>();
            if (cardCanvasGroup == null) cardCanvasGroup = GetComponent<CanvasGroup>();
            if (cardRect == null || cardCanvasGroup == null) return;

            if (!Application.isPlaying || Application.isBatchMode || Time.captureFramerate > 0)
            {
                SnapToRest();
                return;
            }

            elapsed = 0f;
            isAnimating = true;
            enabled = true;
            cardRect.anchoredPosition = new Vector2(restingAnchoredPos.x, restingAnchoredPos.y + DefaultSlideOffsetY);
            cardRect.localScale = new Vector3(DefaultStartScale, DefaultStartScale, 1f);
            cardCanvasGroup.alpha = 0f;
        }

        private void SnapToRest()
        {
            isAnimating = false;
            enabled = false;
            if (cardRect != null)
            {
                cardRect.anchoredPosition = restingAnchoredPos;
                cardRect.localScale = Vector3.one;
            }
            if (cardCanvasGroup != null)
            {
                cardCanvasGroup.alpha = 1f;
            }
        }

        private void OnDisable()
        {
            if (isAnimating)
            {
                SnapToRest();
            }
        }

        private void Update()
        {
            if (!isAnimating || cardRect == null || cardCanvasGroup == null)
            {
                enabled = false;
                return;
            }

            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / DefaultDuration);
            float inv = 1f - t;
            float ease = 1f - (inv * inv * inv);

            cardRect.anchoredPosition = new Vector2(
                restingAnchoredPos.x,
                Mathf.LerpUnclamped(restingAnchoredPos.y + DefaultSlideOffsetY, restingAnchoredPos.y, ease));
            float sc = Mathf.LerpUnclamped(DefaultStartScale, 1f, ease);
            cardRect.localScale = new Vector3(sc, sc, 1f);
            cardCanvasGroup.alpha = ease;

            if (t >= 1f)
            {
                SnapToRest();
            }
        }
    }
}

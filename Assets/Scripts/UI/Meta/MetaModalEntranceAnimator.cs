using UnityEngine;

namespace Spike.UI.Meta
{
    /// <summary>
    /// Reusable Night Ticket Modal Entrance &amp; Exit Animator:
    /// Entrance: Scale 0.94 -&gt; 1.0 + subtle settle in 175ms unscaled EaseOutCubic.
    /// Exit: Scale 1.0 -&gt; 0.95, Alpha 1.0 -&gt; 0.0, OffsetY 0 -&gt; -14 in 120ms unscaled EaseInQuad.
    /// </summary>
    public sealed class MetaModalEntranceAnimator : MonoBehaviour
    {
        public const float DefaultDuration = 0.175f;
        public const float DefaultSlideOffsetY = -28f;
        public const float DefaultStartScale = 0.94f;
        public const float DefaultCloseDuration = 0.120f;
        public const float DefaultCloseSlideOffsetY = -14f;
        public const float DefaultCloseEndScale = 0.95f;
        private const float ModalSfxCoalesceWindowSeconds = 0.035f;

        private static float lastModalSfxUnscaledTime = -10f;

        [SerializeField] private RectTransform cardRect;
        [SerializeField] private CanvasGroup cardCanvasGroup;
        [SerializeField] private Vector2 restingAnchoredPos;
        private float elapsed;
        private bool isAnimating;
        private bool isClosing;
        private GameObject pendingDeactivateRoot;
        private bool hasOpenedAtLeastOnce;
        private bool playedCloseForCurrentOpen;

        public bool IsClosing => isClosing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticModalAudioState()
        {
            lastModalSfxUnscaledTime = -10f;
        }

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

        public static bool IsModalLogicallyOpen(RectTransform modalRoot, MetaModalEntranceAnimator animator = null)
        {
            if (modalRoot == null || !modalRoot.gameObject.activeSelf) return false;
            if (animator != null && animator.isClosing) return false;
            return true;
        }

        public static void CloseModal(RectTransform modalRoot, MetaModalEntranceAnimator animator = null)
        {
            if (modalRoot == null) return;
            if (!modalRoot.gameObject.activeSelf) return;

            if (NightTicketUiMotion.ShouldSettleImmediately())
            {
                if (animator != null)
                {
                    animator.CancelCloseAndSnap();
                }
                modalRoot.gameObject.SetActive(false);
                return;
            }

            if (animator == null)
            {
                animator = modalRoot.GetComponentInChildren<MetaModalEntranceAnimator>();
            }

            if (animator != null)
            {
                animator.CloseWithMotion(modalRoot.gameObject);
            }
            else
            {
                modalRoot.gameObject.SetActive(false);
            }
        }

        public void PlayEntrance()
        {
            if (cardRect == null) cardRect = GetComponent<RectTransform>();
            if (cardCanvasGroup == null) cardCanvasGroup = GetComponent<CanvasGroup>();

            isClosing = false;
            pendingDeactivateRoot = null;
            if (cardCanvasGroup != null)
            {
                cardCanvasGroup.blocksRaycasts = true;
            }

            if (cardRect == null || cardCanvasGroup == null) return;

            if (NightTicketUiMotion.ShouldSettleImmediately())
            {
                SnapToRest();
                return;
            }

            hasOpenedAtLeastOnce = true;
            playedCloseForCurrentOpen = false;
            TryPlayModalSfx(MetaUiMicroSfxKind.ModalOpen, SpikeMetaAudioController.ModalOpenDefaultVolumeScale, allowEnsureInstance: true);

            elapsed = 0f;
            isAnimating = true;
            enabled = true;
            cardRect.anchoredPosition = new Vector2(restingAnchoredPos.x, restingAnchoredPos.y + DefaultSlideOffsetY);
            cardRect.localScale = new Vector3(DefaultStartScale, DefaultStartScale, 1f);
            cardCanvasGroup.alpha = 0f;
        }

        public void CloseWithMotion(GameObject rootToDeactivate = null)
        {
            GameObject targetRoot = rootToDeactivate != null ? rootToDeactivate : gameObject;
            if (!targetRoot.activeSelf)
            {
                CancelCloseAndSnap();
                return;
            }

            if (cardRect == null) cardRect = GetComponent<RectTransform>();
            if (cardCanvasGroup == null) cardCanvasGroup = GetComponent<CanvasGroup>();

            PlayCloseSfx();

            if (NightTicketUiMotion.ShouldSettleImmediately() ||
                cardRect == null ||
                cardCanvasGroup == null ||
                !gameObject.activeInHierarchy)
            {
                CancelCloseAndSnap();
                targetRoot.SetActive(false);
                return;
            }

            if (isClosing && ReferenceEquals(pendingDeactivateRoot, targetRoot))
            {
                return;
            }

            isAnimating = false;
            isClosing = true;
            pendingDeactivateRoot = targetRoot;
            elapsed = 0f;
            cardCanvasGroup.blocksRaycasts = false;
            enabled = true;
        }

        public void CancelCloseAndSnap()
        {
            isClosing = false;
            pendingDeactivateRoot = null;
            SnapToRest();
        }

        public void PlayCloseSfx()
        {
            if (playedCloseForCurrentOpen) return;
            playedCloseForCurrentOpen = true;

            if (NightTicketUiMotion.ShouldSettleImmediately())
            {
                return;
            }

            if (!gameObject.scene.IsValid() || !gameObject.scene.isLoaded)
            {
                return;
            }

            TryPlayModalSfx(MetaUiMicroSfxKind.ModalClose, SpikeMetaAudioController.ModalCloseDefaultVolumeScale, allowEnsureInstance: false);
        }

        private static void TryPlayModalSfx(MetaUiMicroSfxKind kind, float volumeScale, bool allowEnsureInstance)
        {
            if (!allowEnsureInstance && SpikeMetaAudioController.Instance == null)
            {
                return;
            }

            float now = Time.unscaledTime;
            if (now >= lastModalSfxUnscaledTime && (now - lastModalSfxUnscaledTime) < ModalSfxCoalesceWindowSeconds)
            {
                return;
            }

            lastModalSfxUnscaledTime = now;
            SpikeMetaAudioController.PlayMicroSfx(kind, volumeScale);
        }

        private void SnapToRest()
        {
            isAnimating = false;
            isClosing = false;
            enabled = false;
            if (cardRect != null)
            {
                cardRect.anchoredPosition = restingAnchoredPos;
                cardRect.localScale = Vector3.one;
            }
            if (cardCanvasGroup != null)
            {
                cardCanvasGroup.alpha = 1f;
                cardCanvasGroup.blocksRaycasts = true;
            }
        }

        private void OnDisable()
        {
            if (isAnimating || isClosing)
            {
                pendingDeactivateRoot = null;
                SnapToRest();
            }

            if (hasOpenedAtLeastOnce && !playedCloseForCurrentOpen)
            {
                PlayCloseSfx();
            }
        }

        private void Update()
        {
            if ((!isAnimating && !isClosing) || cardRect == null || cardCanvasGroup == null)
            {
                enabled = false;
                return;
            }

            elapsed += Time.unscaledDeltaTime;

            if (isClosing)
            {
                float tc = Mathf.Clamp01(elapsed / DefaultCloseDuration);
                float easeClose = NightTicketUiMotion.EvaluateEaseInQuad(tc);

                cardRect.anchoredPosition = new Vector2(
                    restingAnchoredPos.x,
                    Mathf.LerpUnclamped(restingAnchoredPos.y, restingAnchoredPos.y + DefaultCloseSlideOffsetY, easeClose));
                float closeSc = Mathf.LerpUnclamped(1f, DefaultCloseEndScale, easeClose);
                cardRect.localScale = new Vector3(closeSc, closeSc, 1f);
                cardCanvasGroup.alpha = Mathf.LerpUnclamped(1f, 0f, easeClose);

                if (tc >= 1f)
                {
                    GameObject toHide = pendingDeactivateRoot;
                    pendingDeactivateRoot = null;
                    SnapToRest();
                    if (toHide != null)
                    {
                        toHide.SetActive(false);
                    }
                }
                return;
            }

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

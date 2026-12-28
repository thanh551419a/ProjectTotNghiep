using Presentation.Feedback;
using Spike.Meta;
using Spike.UI.Meta;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Presentation.V3
{
    /// <summary>
    /// V3 Crisp uGUI Anime Broadcast Spike Telemetry Pill (replaces BallFeedbackPresenter.OnGUI Arial text!).
    /// Displays live spike velocity (KM/H) and contact elevation (M) below the top broadcast scoreboard
    /// with tier-accented gold/cyan/crimson sports styling and zero per-frame GC allocations.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(260)]
    public sealed class V3BroadcastSpikeTelemetryHud : MonoBehaviour
    {
        private static V3BroadcastSpikeTelemetryHud sActiveInstance;
        public static bool HasActiveOverlay => sActiveInstance != null && sActiveInstance.isActiveAndEnabled;

        private BallFeedbackPresenter cachedFeedback;
        private Canvas overlayCanvas;
        private CanvasGroup cardGroup;
        private RectTransform cardRect;
        private Image accentBarLeft;
        private Image accentBarRight;
        private Text speedValueTmp;
        private Text speedLabelTmp;
        private Text heightValueTmp;
        private Text heightLabelTmp;
        private string lastSpeedStr;
        private string lastHeightStr;
        private int lastTier = -1;
        private string lastLang;

        private static readonly Color CardBgColor = new Color32(10, 15, 28, 248);
        private static readonly Color SubLabelIvoryGold = new Color32(255, 234, 176, 255);
        private static readonly Color Tier1Cyan = new Color(0.28f, 0.88f, 1.00f, 1f);
        private static readonly Color Tier2Gold = new Color(1.00f, 0.78f, 0.22f, 1f);
        private static readonly Color Tier3Crimson = new Color(1.00f, 0.36f, 0.34f, 1f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            sActiveInstance = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InstallHook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            TryAttachToActiveGameplayScene();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _ = scene;
            _ = mode;
            TryAttachToActiveGameplayScene();
        }

        public static void TryAttachToActiveGameplayScene()
        {
            if (!Application.isPlaying) return;
            BallFeedbackPresenter bfp = FindAnyObjectByType<BallFeedbackPresenter>(FindObjectsInactive.Exclude);
            if (bfp == null) return;
            if (sActiveInstance != null && sActiveInstance.gameObject.scene == bfp.gameObject.scene) return;

            var go = new GameObject("V3BroadcastSpikeTelemetryHud");
            SceneManager.MoveGameObjectToScene(go, bfp.gameObject.scene);
            sActiveInstance = go.AddComponent<V3BroadcastSpikeTelemetryHud>();
            sActiveInstance.cachedFeedback = bfp;
        }

        private void Awake()
        {
            sActiveInstance = this;
            BuildUi();
        }

        private void OnDestroy()
        {
            if (sActiveInstance == this) sActiveInstance = null;
        }

        private void BuildUi()
        {
            overlayCanvas = gameObject.AddComponent<Canvas>();
            overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            overlayCanvas.sortingOrder = 62;

            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var cardGo = new GameObject("TelemetryCard", typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Outline));
            cardGo.transform.SetParent(transform, false);
            cardRect = cardGo.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 1f);
            cardRect.anchorMax = new Vector2(0.5f, 1f);
            cardRect.pivot = new Vector2(0.5f, 1f);
            cardRect.anchoredPosition = new Vector2(0f, -126f);
            cardRect.sizeDelta = new Vector2(464f, 84f);

            cardGroup = cardGo.GetComponent<CanvasGroup>();
            cardGroup.alpha = 0f;
            cardGroup.blocksRaycasts = false;
            cardGroup.interactable = false;

            var bgImg = cardGo.GetComponent<Image>();
            bgImg.color = CardBgColor;
            bgImg.raycastTarget = false;

            var outline = cardGo.GetComponent<Outline>();
            outline.effectColor = new Color(1f, 0.82f, 0.34f, 0.68f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            accentBarLeft = CreateBar("AccentLeft", cardRect, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(6f, 0f), Vector2.zero);
            accentBarRight = CreateBar("AccentRight", cardRect, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(6f, 0f), Vector2.zero);
            CreateBar("CenterDivider", cardRect, new Vector2(0.5f, 0.16f), new Vector2(0.5f, 0.84f), new Vector2(0.5f, 0.5f), new Vector2(2f, 0f), Vector2.zero)
                .color = new Color(1f, 1f, 1f, 0.22f);

            // Left column: Spike Speed (KM/H)
            speedValueTmp = CreateLabel("SpeedValue", cardRect, new Vector2(0.03f, 0.38f), new Vector2(0.48f, 0.95f), 31, FontStyle.Bold, Color.white);
            speedLabelTmp = CreateLabel("SpeedTag", cardRect, new Vector2(0.03f, 0.06f), new Vector2(0.48f, 0.38f), 16, FontStyle.Bold, SubLabelIvoryGold);

            // Right column: Contact Height (M)
            heightValueTmp = CreateLabel("HeightValue", cardRect, new Vector2(0.52f, 0.38f), new Vector2(0.97f, 0.95f), 31, FontStyle.Bold, Color.white);
            heightLabelTmp = CreateLabel("HeightTag", cardRect, new Vector2(0.52f, 0.06f), new Vector2(0.97f, 0.38f), 16, FontStyle.Bold, SubLabelIvoryGold);

            cardGo.SetActive(false);
        }

        private static Image CreateBar(string name, RectTransform parent, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 size, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.pivot = pivot;
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            img.color = Tier2Gold;
            return img;
        }

        private static Text CreateLabel(string name, RectTransform parent, Vector2 aMin, Vector2 aMax, int fontSize, FontStyle style, Color col)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var txt = go.GetComponent<Text>();
            txt.font = SpikeMetaVisualFactory.GetBoldFont();
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = col;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.raycastTarget = false;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }

        private void LateUpdate()
        {
            if (cachedFeedback == null)
            {
                cachedFeedback = FindAnyObjectByType<BallFeedbackPresenter>(FindObjectsInactive.Exclude);
                if (cachedFeedback == null) return;
            }

            var simMgr = Simulation.SpikeSimulationManager.Instance;
            var simTbl = Assets.Table.SimulationDataTable.Instance;
            bool deadBallPointBannerActive = simTbl != null && simTbl.IsInitialized &&
                                             simTbl.TryGetEntity(Assets.Table.SimulationDataTable.ENTITY_BALL, out var bRec) &&
                                             bRec.hasBallGameplayState && bRec.stateFrame > 0;
            bool modalBlocking = simMgr != null && (simMgr.IsPaused || simMgr.IsMetaResultActive);
            if (modalBlocking || !cachedFeedback.TryGetActiveSpikeTelemetry(
                    out string speedStr,
                    out string heightStr,
                    out int tier,
                    out float alpha,
                    out float scale))
            {
                if (cardRect != null && cardRect.gameObject.activeSelf)
                {
                    cardRect.gameObject.SetActive(false);
                }
                return;
            }

            if (!cardRect.gameObject.activeSelf)
            {
                cardRect.gameObject.SetActive(true);
            }

            bool tutorialBannerActive = FindAnyObjectByType<Simulation.SpikeInteractiveTutorialDirector>(FindObjectsInactive.Exclude) != null;
            // Stack cleanly below pointBannerRoot / tutorialBanner (-196px) when active, or (-124px) during standard live flight!
            float wantY = (deadBallPointBannerActive || tutorialBannerActive) ? -196f : -124f;
            if (Mathf.Abs(cardRect.anchoredPosition.y - wantY) > 0.5f)
            {
                cardRect.anchoredPosition = new Vector2(0f, wantY);
            }

            string lang = SpikeLocalization.CurrentLanguageCode;
            if (!string.Equals(lang, lastLang, System.StringComparison.Ordinal))
            {
                lastLang = lang;
                speedLabelTmp.text = SpikeLocalization.Tr("TỐC ĐỘ ĐẬP", "SPIKE SPEED");
                heightLabelTmp.text = SpikeLocalization.Tr("ĐỘ CAO CHẠM", "CONTACT HEIGHT");
            }

            if (!string.Equals(speedStr, lastSpeedStr, System.StringComparison.Ordinal))
            {
                lastSpeedStr = speedStr;
                speedValueTmp.text = speedStr.ToUpperInvariant();
            }
            if (!string.Equals(heightStr, lastHeightStr, System.StringComparison.Ordinal))
            {
                lastHeightStr = heightStr;
                heightValueTmp.text = heightStr.ToUpperInvariant();
            }

            if (tier != lastTier)
            {
                lastTier = tier;
                Color accent = tier == 1 ? Tier1Cyan : (tier == 3 ? Tier3Crimson : Tier2Gold);
                accentBarLeft.color = accent;
                accentBarRight.color = accent;
                // Keep sub-labels in high-contrast SubLabelIvoryGold (>= 12:1 on deep obsidian card) across all spike tiers!
                speedLabelTmp.color = SubLabelIvoryGold;
                heightLabelTmp.color = SubLabelIvoryGold;
            }

            cardGroup.alpha = Mathf.Clamp01(alpha);
            float clampedScale = Mathf.Clamp(0.86f + (scale - 1f) * 0.14f, 0.82f, 1.16f);
            cardRect.localScale = new Vector3(clampedScale, clampedScale, 1f);
        }
    }
}

using System;
using Spike.Meta;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Spike.UI.Meta
{
    public enum MetaHubSceneId
    {
        MainMenu = 0,
        PvEStageSelect = 1,
        PvPArena = 2,
        ShopScouting = 3,
        PlayerManagement = 4,
        PlayerUpgrade = 5,
        InventoryBag = 6
    }

    public enum NightButtonEffectKind
    {
        Keycap3D = 0,
        FoilWave = 1,
        CornerReticle = 2,
        TicketStamp = 3,
        AuraPulse = 4,
        AccentSlide = 5
    }

    public interface IMetaHubHost
    {
        SpikeMetaDataService DataService { get; }
        string SelectedCharacterId { get; set; }
        string SelectedStageId { get; set; }
        void NavigateTo(MetaHubSceneId sceneId, string inspectCharacterId = null);
        void NavigateBack();
        void OpenSettingsModal();
        void ShowResourceWarning(string title, string body, string primaryActionLabel = null, Action onPrimaryAction = null);
        void ShowConfirmModal(string title, string body, string confirmLabel, Action onConfirm);
        void ShowAccountLevelUpModal(int newLevel, int diamondsEarned);
        void RefreshAllActiveViews();
    }

    public abstract class MetaSceneViewBase
    {
        public abstract MetaHubSceneId SceneId { get; }
        public RectTransform Root { get; protected set; }
        public CanvasGroup CanvasGroup { get; protected set; }
        protected RectTransform FullBleedRoot { get; private set; }
        protected RectTransform SafeRoot { get; private set; }
        protected IMetaHubHost Host { get; private set; }

        public void Initialize(Transform parent, IMetaHubHost host)
        {
            Host = host;
            Root = SpikeMetaVisualFactory.CreateStretchRect($"Scene_{SceneId}", parent);
            CanvasGroup = Root.gameObject.AddComponent<CanvasGroup>();

            FullBleedRoot = SpikeMetaVisualFactory.CreateStretchRect("FullBleedLayer", Root);
            SafeRoot = SpikeMetaVisualFactory.CreateStretchRect("SafeContentLayer", Root);
            var fitter = SafeRoot.gameObject.AddComponent<MetaSafeAreaFitter>();
            fitter.Configure(includeReferencePadding: true);

            BuildLayout(FullBleedRoot, SafeRoot);
        }

        protected abstract void BuildLayout(RectTransform fullBleed, RectTransform safe);
        public abstract void Refresh();

        public void SetVisibleImmediate(bool visible)
        {
            if (Root == null) return;
            Root.anchoredPosition = Vector2.zero;
            Root.localScale = Vector3.one;
            Root.gameObject.SetActive(visible);
            CanvasGroup.alpha = visible ? 1f : 0f;
            CanvasGroup.interactable = visible;
            CanvasGroup.blocksRaycasts = visible;
        }
    }

    /// <summary>
    /// Circular radial progress indicator used for:
    /// 1) Player Management Upgrade Pool Ring (shows spent points inside circle, or "MAX" when full, tinted by athlete tier).
    /// 2) PvE Campaign Opponent Symbolic Investment Ring (symbolicOnly = true: shows arc fill with NO numbers inside).
    /// </summary>
    public sealed class CircularPoolRingWidget
    {
        public RectTransform Root { get; }
        public Image CoreDisc { get; }
        public Image TrackRing { get; }
        public Image FillRing { get; }
        public Text MainValueText { get; }
        public Text SubLabelText { get; }

        public CircularPoolRingWidget(Transform parent, string name, float diameter = 68f, bool symbolicOnly = false)
        {
            Root = SpikeMetaVisualFactory.CreateAnchoredRect(
                name,
                parent,
                new Vector2(1f, 0.5f),
                new Vector2(1f, 0.5f),
                Vector2.zero,
                new Vector2(diameter, diameter));

            CoreDisc = SpikeMetaVisualFactory.CreateImage(
                "Core",
                Root,
                SpikeMetaVisualFactory.GetCircleFillSprite(),
                new Color(0.05f, 0.06f, 0.08f, 0.86f),
                raycastTarget: false);
            SpikeMetaVisualFactory.StretchFull(CoreDisc.rectTransform, 4f);

            TrackRing = SpikeMetaVisualFactory.CreateImage(
                "TrackRing",
                Root,
                SpikeMetaVisualFactory.GetRadialRingSprite(),
                new Color(1f, 1f, 1f, 0.14f),
                raycastTarget: false);
            SpikeMetaVisualFactory.StretchFull(TrackRing.rectTransform);

            FillRing = SpikeMetaVisualFactory.CreateImage(
                "FillRing",
                Root,
                SpikeMetaVisualFactory.GetRadialRingSprite(),
                SpikeMetaVisualFactory.Gold,
                raycastTarget: false);
            FillRing.type = Image.Type.Filled;
            FillRing.fillMethod = Image.FillMethod.Radial360;
            FillRing.fillOrigin = (int)Image.Origin360.Top;
            FillRing.fillClockwise = true;
            FillRing.fillAmount = 0f;
            SpikeMetaVisualFactory.StretchFull(FillRing.rectTransform);

            if (!symbolicOnly)
            {
                int mainMax = Mathf.Max(20, Mathf.RoundToInt(diameter * 0.29f));
                MainValueText = SpikeMetaVisualFactory.CreateText(
                    "CenterVal",
                    Root,
                    "0",
                    mainMax,
                    FontStyle.Bold,
                    SpikeMetaVisualFactory.TextPrimary,
                    TextAnchor.LowerCenter,
                    exactSize: true);
                MainValueText.resizeTextForBestFit = true;
                MainValueText.resizeTextMinSize = 15;
                MainValueText.resizeTextMaxSize = mainMax;
                MainValueText.rectTransform.anchorMin = new Vector2(0f, 0.43f);
                MainValueText.rectTransform.anchorMax = new Vector2(1f, 0.88f);
                MainValueText.rectTransform.offsetMin = new Vector2(6f, 0f);
                MainValueText.rectTransform.offsetMax = new Vector2(-6f, 0f);

                int subMax = Mathf.Max(14, Mathf.RoundToInt(diameter * 0.20f));
                SubLabelText = SpikeMetaVisualFactory.CreateText(
                    "SubCap",
                    Root,
                    "/110",
                    Mathf.Max(20, subMax),
                    FontStyle.Bold,
                    SpikeMetaVisualFactory.TextMuted,
                    TextAnchor.UpperCenter,
                    exactSize: true);
                SubLabelText.resizeTextForBestFit = true;
                SubLabelText.resizeTextMinSize = 12;
                SubLabelText.resizeTextMaxSize = subMax;
                SubLabelText.rectTransform.anchorMin = new Vector2(0f, 0.12f);
                SubLabelText.rectTransform.anchorMax = new Vector2(1f, 0.45f);
                SubLabelText.rectTransform.offsetMin = new Vector2(6f, 0f);
                SubLabelText.rectTransform.offsetMax = new Vector2(-6f, 0f);
            }
        }

        public void BindPool(int spentPoints, int maxPoolPoints, Color tierColor, int pendingPoints = 0)
        {
            int cleanMax = Mathf.Max(0, maxPoolPoints);
            int effectiveSpent = cleanMax > 0
                ? Mathf.Clamp(spentPoints + Mathf.Max(0, pendingPoints), 0, cleanMax)
                : 0;
            float ratio = cleanMax > 0 ? Mathf.Clamp01(effectiveSpent / (float)cleanMax) : 0f;

            FillRing.color = tierColor;
            FillRing.fillAmount = ratio;
            TrackRing.color = new Color(tierColor.r, tierColor.g, tierColor.b, 0.28f);

            if (MainValueText != null)
            {
                MainValueText.text = $"{effectiveSpent}";
                MainValueText.color = tierColor;
            }
            if (SubLabelText != null)
            {
                SubLabelText.text = $"/{cleanMax}";
                SubLabelText.color = new Color(
                    Mathf.Lerp(tierColor.r, 0.88f, 0.18f),
                    Mathf.Lerp(tierColor.g, 0.90f, 0.18f),
                    Mathf.Lerp(tierColor.b, 0.94f, 0.18f),
                    0.86f);
            }
        }

        public void BindSymbolicRatio(float ratio, Color tierColor, bool mysteryLocked = false)
        {
            FillRing.fillAmount = mysteryLocked ? 0f : Mathf.Clamp01(ratio);
            FillRing.color = mysteryLocked ? SpikeMetaVisualFactory.TextMuted : tierColor;
            TrackRing.color = mysteryLocked
                ? new Color(1f, 1f, 1f, 0.08f)
                : new Color(tierColor.r, tierColor.g, tierColor.b, 0.20f);
        }
    }

    /// <summary>
    /// Unified Night Ticket Top Resource & Navigation Bar across Scenes 01..07.
    /// Thin dark translucent header strip with Account Level Ring (or <- Home 3D keycap + 3D Title Plaque),
    /// EXP, Gold, Faceted Diamond, Bag, Fullscreen toggle, and Settings.
    /// </summary>
    public sealed class MetaTopHudBar
    {
        public RectTransform Root { get; }
        private readonly Text accountLvBadgeText;
        private readonly Image accountLvRingFill;
        private readonly Text accountLvLabelText;
        private readonly Image accountExpBarFill;
        private readonly Text goldValueText;
        private readonly Text expValueText;
        private readonly Text diamondValueText;
        private readonly Text stoneBagLabelText;
        private readonly Text titleText;
        private readonly Text fullScreenBtnLabel;

        public MetaTopHudBar(
            Transform safeParent,
            IMetaHubHost host,
            string sceneTitle,
            bool showBackButton = true,
            Action customBackAction = null,
            bool showStoneBagButton = true)
        {
            Root = SpikeMetaVisualFactory.CreateAnchoredRect(
                "TopHudBar",
                safeParent,
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                Vector2.zero,
                new Vector2(0f, 56f));
            Root.anchorMin = new Vector2(0f, 1f);
            Root.anchorMax = new Vector2(1f, 1f);
            Root.pivot = new Vector2(0.5f, 1f);
            Root.offsetMin = new Vector2(0f, -56f);
            Root.offsetMax = Vector2.zero;

            // Subtle translucent top bar strip + bottom 1px hairline
            var stripBg = SpikeMetaVisualFactory.CreateFramedPanel(
                "TopBarSurface",
                Root,
                new Color(0.055f, 0.063f, 0.078f, 0.72f),
                SpikeMetaVisualFactory.HairlineSoft,
                out _,
                pill: false,
                raycastTarget: false);
            SpikeMetaVisualFactory.StretchFull(stripBg.rectTransform);

            float leftCursor = 12f;
            if (showBackButton)
            {
                var backBtn = SpikeMetaVisualFactory.CreateStyledButton(
                    "BackBtn",
                    Root,
                    "   Home",
                    SpikeMetaVisualFactory.PanelCharcoalDeep,
                    SpikeMetaVisualFactory.HairlineStrong,
                    SpikeMetaVisualFactory.TextPrimary,
                    15,
                    out var backBg,
                    out _,
                    out _,
                    pill: false);
                backBg.rectTransform.anchorMin = new Vector2(0f, 0.5f);
                backBg.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                backBg.rectTransform.pivot = new Vector2(0f, 0.5f);
                backBg.rectTransform.anchoredPosition = new Vector2(leftCursor, 0f);
                backBg.rectTransform.sizeDelta = new Vector2(118f, 40f);
                NightTicketButtonFX.Attach(backBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.TextSecondary);

                var backIcon = SpikeMetaVisualFactory.CreateIcon("Icon", backBg.transform, MetaIconKind.Back, SpikeMetaVisualFactory.Gold, new Vector2(17f, 17f));
                backIcon.rectTransform.anchorMin = new Vector2(0f, 0.5f);
                backIcon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                backIcon.rectTransform.pivot = new Vector2(0f, 0.5f);
                backIcon.rectTransform.anchoredPosition = new Vector2(16f, 0f);

                backBtn.onClick.AddListener(() =>
                {
                    if (customBackAction != null) customBackAction.Invoke();
                    else host.NavigateBack();
                });
                SpikeMetaAudioController.BindButtonSfx(backBtn, MetaUiSfxKind.Back);
                leftCursor += 132f;

                if (!string.IsNullOrEmpty(sceneTitle))
                {
                    // Prominent 3D Screen Title Plaque (elevated readability on mobile)
                    var titlePlaque = SpikeMetaVisualFactory.CreateFramedPanel(
                        "SceneTitlePlaque",
                        Root,
                        new Color(0.082f, 0.094f, 0.118f, 0.88f),
                        SpikeMetaVisualFactory.HairlineStrong,
                        out _,
                        pill: false,
                        raycastTarget: false);
                    titlePlaque.rectTransform.anchorMin = new Vector2(0f, 0.5f);
                    titlePlaque.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                    titlePlaque.rectTransform.pivot = new Vector2(0f, 0.5f);
                    titlePlaque.rectTransform.anchoredPosition = new Vector2(leftCursor, 0f);
                    titlePlaque.rectTransform.sizeDelta = new Vector2(430f, 40f);

                    var leftGoldBar = SpikeMetaVisualFactory.CreateImage(
                        "AccentBar",
                        titlePlaque.transform,
                        SpikeMetaVisualFactory.GetWhiteSprite(),
                        SpikeMetaVisualFactory.Gold);
                    leftGoldBar.rectTransform.anchorMin = new Vector2(0f, 0f);
                    leftGoldBar.rectTransform.anchorMax = new Vector2(0f, 1f);
                    leftGoldBar.rectTransform.pivot = new Vector2(0f, 0.5f);
                    leftGoldBar.rectTransform.offsetMin = new Vector2(0f, 5f);
                    leftGoldBar.rectTransform.offsetMax = new Vector2(3.5f, -5f);

                    var bottomLip = SpikeMetaVisualFactory.CreateImage(
                        "PlaqueLip",
                        titlePlaque.transform,
                        SpikeMetaVisualFactory.GetWhiteSprite(),
                        SpikeMetaVisualFactory.KeycapDarkLip);
                    bottomLip.rectTransform.anchorMin = new Vector2(0f, 0f);
                    bottomLip.rectTransform.anchorMax = new Vector2(1f, 0f);
                    bottomLip.rectTransform.offsetMin = new Vector2(1f, 0f);
                    bottomLip.rectTransform.offsetMax = new Vector2(-1f, 2.5f);

                    titleText = SpikeMetaVisualFactory.CreateText(
                        "SceneTitle",
                        titlePlaque.transform,
                        sceneTitle,
                        20,
                        FontStyle.Bold,
                        SpikeMetaVisualFactory.TextPrimary,
                        TextAnchor.MiddleLeft);
                    titleText.rectTransform.anchorMin = Vector2.zero;
                    titleText.rectTransform.anchorMax = Vector2.one;
                    titleText.rectTransform.offsetMin = new Vector2(14f, 1f);
                    titleText.rectTransform.offsetMax = new Vector2(-12f, 0f);
                }
            }
            else
            {
                // Home Scene: Circular Account Level Ring + ACCOUNT LV.XX + Sleek Gold EXP Bar
                var ringRoot = SpikeMetaVisualFactory.CreateAnchoredRect(
                    "AccountLvRing",
                    Root,
                    new Vector2(0f, 0.5f),
                    new Vector2(0f, 0.5f),
                    new Vector2(leftCursor + 20f, 0f),
                    new Vector2(40f, 40f));

                var ringTrack = SpikeMetaVisualFactory.CreateImage("Track", ringRoot, SpikeMetaVisualFactory.GetRadialRingSprite(), new Color(1f, 1f, 1f, 0.16f));
                SpikeMetaVisualFactory.StretchFull(ringTrack.rectTransform);

                accountLvRingFill = SpikeMetaVisualFactory.CreateImage("Fill", ringRoot, SpikeMetaVisualFactory.GetRadialRingSprite(), SpikeMetaVisualFactory.Gold);
                accountLvRingFill.type = Image.Type.Filled;
                accountLvRingFill.fillMethod = Image.FillMethod.Radial360;
                accountLvRingFill.fillOrigin = (int)Image.Origin360.Top;
                accountLvRingFill.fillClockwise = true;
                accountLvRingFill.fillAmount = 0.35f;
                SpikeMetaVisualFactory.StretchFull(accountLvRingFill.rectTransform);

                accountLvBadgeText = SpikeMetaVisualFactory.CreateText("Num", ringRoot, "01", 14, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleCenter);
                SpikeMetaVisualFactory.StretchFull(accountLvBadgeText.rectTransform);

                accountLvLabelText = SpikeMetaVisualFactory.CreateText(
                    "AccountLvLabel",
                    Root,
                    "ACCOUNT LV. 01",
                    16,
                    FontStyle.Bold,
                    SpikeMetaVisualFactory.TextPrimary,
                    TextAnchor.MiddleLeft);
                accountLvLabelText.rectTransform.anchorMin = new Vector2(0f, 0.5f);
                accountLvLabelText.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                accountLvLabelText.rectTransform.pivot = new Vector2(0f, 0.5f);
                accountLvLabelText.rectTransform.anchoredPosition = new Vector2(leftCursor + 50f, 0f);
                accountLvLabelText.rectTransform.sizeDelta = new Vector2(168f, 36f);

                var expBarTrack = SpikeMetaVisualFactory.CreateImage(
                    "AccExpTrack",
                    Root,
                    SpikeMetaVisualFactory.GetWhiteSprite(),
                    new Color(1f, 1f, 1f, 0.12f));
                expBarTrack.rectTransform.anchorMin = new Vector2(0f, 0.5f);
                expBarTrack.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                expBarTrack.rectTransform.pivot = new Vector2(0f, 0.5f);
                expBarTrack.rectTransform.anchoredPosition = new Vector2(leftCursor + 216f, 0f);
                expBarTrack.rectTransform.sizeDelta = new Vector2(116f, 7f);

                accountExpBarFill = SpikeMetaVisualFactory.CreateImage(
                    "AccExpFill",
                    expBarTrack.transform,
                    SpikeMetaVisualFactory.GetWhiteSprite(),
                    SpikeMetaVisualFactory.Gold);
                accountExpBarFill.rectTransform.anchorMin = Vector2.zero;
                accountExpBarFill.rectTransform.anchorMax = new Vector2(0.35f, 1f);
                accountExpBarFill.rectTransform.offsetMin = Vector2.zero;
                accountExpBarFill.rectTransform.offsetMax = Vector2.zero;
            }

            // Right Cluster: EXP | Gold | Diamonds | Bag | Full Screen | Settings
            float rightCursor = -10f;

            var settingsBtn = SpikeMetaVisualFactory.CreateStyledButton(
                "SettingsBtn",
                Root,
                "   Settings",
                SpikeMetaVisualFactory.PanelCharcoalDeep,
                SpikeMetaVisualFactory.HairlineStrong,
                SpikeMetaVisualFactory.TextPrimary,
                13,
                out var setBg,
                out _,
                out _,
                pill: false);
            setBg.rectTransform.anchorMin = new Vector2(1f, 0.5f);
            setBg.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            setBg.rectTransform.pivot = new Vector2(1f, 0.5f);
            setBg.rectTransform.anchoredPosition = new Vector2(rightCursor, 0f);
            setBg.rectTransform.sizeDelta = new Vector2(112f, 38f);
            NightTicketButtonFX.Attach(settingsBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.TextSecondary);
            var gearIcon = SpikeMetaVisualFactory.CreateIcon("Gear", setBg.transform, MetaIconKind.Settings, SpikeMetaVisualFactory.TextSecondary, new Vector2(17f, 17f));
            gearIcon.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            gearIcon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            gearIcon.rectTransform.pivot = new Vector2(0f, 0.5f);
            gearIcon.rectTransform.anchoredPosition = new Vector2(12f, 0f);
            settingsBtn.onClick.AddListener(host.OpenSettingsModal);
            rightCursor -= 120f;

            var fsBtn = SpikeMetaVisualFactory.CreateStyledButton(
                "FullScreenToggleBtn",
                Root,
                "⛶ Full",
                SpikeMetaVisualFactory.PanelCharcoalDeep,
                SpikeMetaVisualFactory.HairlineSoft,
                SpikeMetaVisualFactory.TextSecondary,
                12,
                out var fsBg,
                out _,
                out fullScreenBtnLabel,
                pill: false);
            fsBg.rectTransform.anchorMin = new Vector2(1f, 0.5f);
            fsBg.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            fsBg.rectTransform.pivot = new Vector2(1f, 0.5f);
            fsBg.rectTransform.anchoredPosition = new Vector2(rightCursor, 0f);
            fsBg.rectTransform.sizeDelta = new Vector2(76f, 38f);
            NightTicketButtonFX.Attach(fsBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.TextSecondary);
            fsBtn.onClick.AddListener(() =>
            {
                Screen.fullScreen = !Screen.fullScreen;
                if (fullScreenBtnLabel != null)
                {
                    fullScreenBtnLabel.text = Screen.fullScreen ? "⛶ Exit" : "⛶ Full";
                }
            });
            rightCursor -= 84f;

            if (showStoneBagButton)
            {
                var bagBtn = SpikeMetaVisualFactory.CreateStyledButton(
                    "StoneBagHudBtn",
                    Root,
                    "   Bag (0)",
                    SpikeMetaVisualFactory.PanelCharcoalDeep,
                    SpikeMetaVisualFactory.HairlineStrong,
                    SpikeMetaVisualFactory.TextPrimary,
                    13,
                    out var bagBg,
                    out _,
                    out stoneBagLabelText,
                    pill: false);
                bagBg.rectTransform.anchorMin = new Vector2(1f, 0.5f);
                bagBg.rectTransform.anchorMax = new Vector2(1f, 0.5f);
                bagBg.rectTransform.pivot = new Vector2(1f, 0.5f);
                bagBg.rectTransform.anchoredPosition = new Vector2(rightCursor, 0f);
                bagBg.rectTransform.sizeDelta = new Vector2(118f, 38f);
                NightTicketButtonFX.Attach(bagBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);

                var bagIcon = SpikeMetaVisualFactory.CreateIcon("BagGem", bagBg.transform, MetaIconKind.Shop, SpikeMetaVisualFactory.Gold, new Vector2(17f, 17f));
                bagIcon.rectTransform.anchorMin = new Vector2(0f, 0.5f);
                bagIcon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                bagIcon.rectTransform.pivot = new Vector2(0f, 0.5f);
                bagIcon.rectTransform.anchoredPosition = new Vector2(12f, 0f);

                bagBtn.onClick.AddListener(() => host.NavigateTo(MetaHubSceneId.InventoryBag));
                rightCursor -= 128f;
            }

            diamondValueText = CreateResourceCluster(Root, "DiamondPill", MetaIconKind.Diamond, SpikeMetaVisualFactory.Cyan, rightCursor, 108f, () => host.NavigateTo(MetaHubSceneId.ShopScouting));
            rightCursor -= 116f;
            goldValueText = CreateResourceCluster(Root, "GoldPill", MetaIconKind.Gold, SpikeMetaVisualFactory.Gold, rightCursor, 132f, null);
            rightCursor -= 140f;
            expValueText = CreateResourceCluster(Root, "ExpPill", MetaIconKind.Exp, SpikeMetaVisualFactory.Emerald, rightCursor, 136f, null, prefix: "EXP ");
        }

        private static Text CreateResourceCluster(
            Transform parent,
            string name,
            MetaIconKind iconKind,
            Color iconColor,
            float rightOffset,
            float width,
            Action onClick,
            string prefix = "")
        {
            var pill = SpikeMetaVisualFactory.CreateFramedPanel(
                name,
                parent,
                new Color(0.08f, 0.09f, 0.11f, 0.52f),
                SpikeMetaVisualFactory.HairlineSoft,
                out _,
                pill: false,
                raycastTarget: onClick != null);
            pill.rectTransform.anchorMin = new Vector2(1f, 0.5f);
            pill.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            pill.rectTransform.pivot = new Vector2(1f, 0.5f);
            pill.rectTransform.anchoredPosition = new Vector2(rightOffset, 0f);
            pill.rectTransform.sizeDelta = new Vector2(width, 38f);

            if (onClick != null)
            {
                var btn = pill.gameObject.AddComponent<Button>();
                btn.targetGraphic = pill;
                btn.navigation = new Navigation { mode = Navigation.Mode.None };
                btn.onClick.AddListener(() => onClick.Invoke());
                NightTicketButtonFX.Attach(btn, NightButtonEffectKind.Keycap3D, iconColor);
            }

            var icon = SpikeMetaVisualFactory.CreateIcon("Icon", pill.transform, iconKind, iconColor, new Vector2(19f, 19f));
            icon.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            icon.rectTransform.pivot = new Vector2(0f, 0.5f);
            icon.rectTransform.anchoredPosition = new Vector2(11f, 0f);

            var valTxt = SpikeMetaVisualFactory.CreateText(
                "Value",
                pill.transform,
                prefix + "0",
                15,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TextPrimary,
                TextAnchor.MiddleRight);
            valTxt.rectTransform.anchorMin = Vector2.zero;
            valTxt.rectTransform.anchorMax = Vector2.one;
            valTxt.rectTransform.offsetMin = new Vector2(32f, 0f);
            valTxt.rectTransform.offsetMax = new Vector2(-10f, 0f);
            return valTxt;
        }

        public void SetTitle(string title)
        {
            if (titleText != null) titleText.text = title ?? string.Empty;
        }

        public void Refresh(SpikeMetaDataService service)
        {
            if (service == null) return;
            PlayerSaveData p = service.PlayerData;
            goldValueText.text = p.gold.ToString("N0");
            expValueText.text = $"<color=#8A919B>EXP</color> {p.upgradeExp:N0}";
            diamondValueText.text = p.diamonds.ToString("N0");

            if (accountLvBadgeText != null)
            {
                int req = Mathf.Max(1, service.GetAccountExpRequiredForNextLevel());
                float ratio = Mathf.Clamp01(p.accountExp / (float)req);
                accountLvBadgeText.text = p.accountLevel.ToString("00");
                if (accountLvLabelText != null) accountLvLabelText.text = $"ACCOUNT LV. {p.accountLevel:00}";
                if (accountLvRingFill != null) accountLvRingFill.fillAmount = Mathf.Max(0.08f, ratio);
                if (accountExpBarFill != null) accountExpBarFill.rectTransform.anchorMax = new Vector2(Mathf.Max(0.04f, ratio), 1f);
            }

            if (stoneBagLabelText != null)
            {
                int stones = InventoryBagView.CountTotalOwnedStones(service);
                stoneBagLabelText.text = $"   Bag ({stones})";
            }
        }
    }

    public sealed class RarityBadgeWidget
    {
        public Image Background { get; }
        public Image Border { get; }
        public Text Label { get; }

        public RarityBadgeWidget(Transform parent, string name, Vector2 size, int fontSize = 15)
        {
            Background = SpikeMetaVisualFactory.CreateFramedPanel(
                name,
                parent,
                new Color(0.08f, 0.10f, 0.13f, 0.92f),
                SpikeMetaVisualFactory.Gold,
                out var border,
                pill: false,
                raycastTarget: false);
            Border = border;
            Background.rectTransform.sizeDelta = size;
            Label = SpikeMetaVisualFactory.CreateText("RarityText", Background.transform, "C", fontSize, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            SpikeMetaVisualFactory.StretchFull(Label.rectTransform, 2f);
        }

        public void Bind(BaseDataRoot baseData, string rarity)
        {
            Color c = SpikeMetaVisualFactory.ResolveRarityColor(baseData, rarity);
            Background.color = new Color(c.r * 0.20f, c.g * 0.20f, c.b * 0.23f, 0.94f);
            Border.color = new Color(c.r, c.g, c.b, 0.88f);
            Label.color = c;
            Label.text = string.IsNullOrEmpty(rarity) ? "C" : rarity.ToUpperInvariant();
        }
    }

    public sealed class StarRowWidget
    {
        public RectTransform Root { get; }
        private readonly Image[] stars = new Image[3];

        public StarRowWidget(Transform parent, string name, float starSize = 22f, float gap = 5f)
        {
            float totalW = starSize * 3f + gap * 2f;
            Root = SpikeMetaVisualFactory.CreateAnchoredRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(totalW, starSize));
            for (int i = 0; i < 3; i++)
            {
                float x = -totalW * 0.5f + starSize * 0.5f + i * (starSize + gap);
                var img = SpikeMetaVisualFactory.CreateIcon($"Star_{i}", Root, MetaIconKind.StarEmpty, SpikeMetaVisualFactory.TextMuted, new Vector2(starSize, starSize));
                img.rectTransform.anchoredPosition = new Vector2(x, 0f);
                stars[i] = img;
            }
        }

        public void SetStars(int earnedStars)
        {
            int clamped = Mathf.Clamp(earnedStars, 0, 3);
            for (int i = 0; i < 3; i++)
            {
                bool filled = i < clamped;
                stars[i].sprite = SpikeMetaVisualFactory.GetIconSprite(filled ? MetaIconKind.StarFilled : MetaIconKind.StarEmpty);
                stars[i].color = filled ? SpikeMetaVisualFactory.Gold : new Color(0.52f, 0.56f, 0.62f, 0.36f);
            }
        }
    }

    /// <summary>
    /// Neutral-gray horizontal stat bar (Night Ticket v0.1.0) scaled against 200 (GlobalMaxUpgradeAttributeCap)
    /// that cleanly fits its parent container width when stretchToParent = true.
    /// </summary>
    public sealed class StatBarRowWidget
    {
        public const int DefaultScaleMax = SpikeMetaDataService.GlobalMaxUpgradeAttributeCap;

        public RectTransform Root { get; }
        public Text NameText { get; }
        public Text ValueText { get; }
        private readonly Image currentFill;
        private readonly Image pendingFill;
        private readonly Image lockedCeilingFill;
        private readonly Image capMarkerTick;

        public StatBarRowWidget(Transform parent, string label, float width, float height = 34f, bool stretchToParent = false)
        {
            Root = SpikeMetaVisualFactory.CreateAnchoredRect($"Stat_{label}", parent, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(width, height));
            if (stretchToParent)
            {
                Root.anchorMin = new Vector2(0f, 1f);
                Root.anchorMax = new Vector2(1f, 1f);
                Root.pivot = new Vector2(0.5f, 1f);
                Root.sizeDelta = new Vector2(0f, height);
            }

            NameText = SpikeMetaVisualFactory.CreateText("Name", Root, label, 13, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.UpperLeft);
            NameText.rectTransform.anchorMin = new Vector2(0f, 0.44f);
            NameText.rectTransform.anchorMax = new Vector2(0.36f, 1f);
            NameText.rectTransform.offsetMin = Vector2.zero;
            NameText.rectTransform.offsetMax = Vector2.zero;

            ValueText = SpikeMetaVisualFactory.CreateText("Value", Root, "120", 14, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.UpperRight);
            ValueText.rectTransform.anchorMin = new Vector2(0.30f, 0.44f);
            ValueText.rectTransform.anchorMax = new Vector2(1f, 1f);
            ValueText.rectTransform.offsetMin = Vector2.zero;
            ValueText.rectTransform.offsetMax = Vector2.zero;

            var track = SpikeMetaVisualFactory.CreateFramedPanel(
                "Track",
                Root,
                new Color(1f, 1f, 1f, 0.07f),
                new Color(1f, 1f, 1f, 0.12f),
                out _,
                pill: false,
                raycastTarget: false);
            track.rectTransform.anchorMin = new Vector2(0f, 0f);
            track.rectTransform.anchorMax = new Vector2(1f, 0f);
            track.rectTransform.pivot = new Vector2(0.5f, 0f);
            track.rectTransform.offsetMin = new Vector2(0f, 2f);
            track.rectTransform.offsetMax = new Vector2(0f, 11f);

            lockedCeilingFill = SpikeMetaVisualFactory.CreateImage("LockedCeilingZone", track.transform, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.03f, 0.04f, 0.05f, 0.58f));
            lockedCeilingFill.rectTransform.anchorMin = new Vector2(1f, 0f);
            lockedCeilingFill.rectTransform.anchorMax = Vector2.one;
            lockedCeilingFill.rectTransform.offsetMin = Vector2.zero;
            lockedCeilingFill.rectTransform.offsetMax = Vector2.zero;

            pendingFill = SpikeMetaVisualFactory.CreateImage("PendingFill", track.transform, SpikeMetaVisualFactory.GetWhiteSprite(), SpikeMetaVisualFactory.Gold);
            pendingFill.rectTransform.anchorMin = Vector2.zero;
            pendingFill.rectTransform.anchorMax = new Vector2(0f, 1f);
            pendingFill.rectTransform.offsetMin = Vector2.zero;
            pendingFill.rectTransform.offsetMax = Vector2.zero;

            // Neutral cool gray fill (reduces excessive yellow on Character stat bars)
            currentFill = SpikeMetaVisualFactory.CreateImage("CurrentFill", track.transform, SpikeMetaVisualFactory.GetWhiteSprite(), SpikeMetaVisualFactory.StatBarGray);
            currentFill.rectTransform.anchorMin = Vector2.zero;
            currentFill.rectTransform.anchorMax = new Vector2(0f, 1f);
            currentFill.rectTransform.offsetMin = Vector2.zero;
            currentFill.rectTransform.offsetMax = Vector2.zero;

            capMarkerTick = SpikeMetaVisualFactory.CreateImage("CapMarker", track.transform, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.95f, 0.94f, 0.90f, 0.52f));
            capMarkerTick.rectTransform.anchorMin = new Vector2(1f, 0.5f);
            capMarkerTick.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            capMarkerTick.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            capMarkerTick.rectTransform.anchoredPosition = Vector2.zero;
            capMarkerTick.rectTransform.sizeDelta = new Vector2(2.5f, 12f);
        }

        public void FitWidthToParent(float leftInset = 0f, float rightInset = 0f)
        {
            Root.anchorMin = new Vector2(0f, 1f);
            Root.anchorMax = new Vector2(1f, 1f);
            Root.pivot = new Vector2(0.5f, 1f);
            float h = Root.sizeDelta.y;
            float y = Root.anchoredPosition.y;
            Root.offsetMin = new Vector2(leftInset, y - h);
            Root.offsetMax = new Vector2(-rightInset, y);
        }

        public void Bind(
            int currentVal,
            int maxCap,
            int pendingAdd = 0,
            int? compareBaseline = null,
            int scaleMax = DefaultScaleMax,
            bool showGlobalMaxRef = false)
        {
            int effectiveScaleMax = scaleMax > 0 ? scaleMax : DefaultScaleMax;
            float denom = Mathf.Max(1f, effectiveScaleMax);
            int cleanPending = Mathf.Max(0, pendingAdd);
            int projectedVal = currentVal + cleanPending;

            float curRatio = Mathf.Clamp01(currentVal / denom);
            float projRatio = Mathf.Clamp01(projectedVal / denom);
            float capRatio = Mathf.Clamp01(maxCap / denom);

            currentFill.rectTransform.anchorMax = new Vector2(curRatio, 1f);
            pendingFill.rectTransform.anchorMax = new Vector2(projRatio, 1f);

            bool hasLockedCeiling = capRatio < 0.995f;
            lockedCeilingFill.gameObject.SetActive(hasLockedCeiling);
            if (hasLockedCeiling)
            {
                lockedCeilingFill.rectTransform.anchorMin = new Vector2(capRatio, 0f);
                lockedCeilingFill.rectTransform.anchorMax = Vector2.one;
            }

            capMarkerTick.rectTransform.anchorMin = new Vector2(capRatio, 0.5f);
            capMarkerTick.rectTransform.anchorMax = new Vector2(capRatio, 0.5f);
            capMarkerTick.color = maxCap >= effectiveScaleMax
                ? SpikeMetaVisualFactory.Gold
                : new Color(0.82f, 0.85f, 0.89f, 0.58f);

            if (cleanPending > 0)
            {
                if (showGlobalMaxRef)
                {
                    ValueText.text = $"{currentVal} → <color=#F0B64C>{projectedVal} (+{cleanPending})</color> <color=#8A919B>/ {maxCap}</color>";
                }
                else
                {
                    ValueText.text = $"{currentVal} <color=#F0B64C>+{cleanPending}</color> <color=#8A919B>/ {maxCap}</color>";
                }
            }
            else if (compareBaseline.HasValue)
            {
                int diff = currentVal - compareBaseline.Value;
                if (diff > 0)
                    ValueText.text = $"{currentVal} <color=#63D297>(+{diff})</color> <color=#8A919B>/ {maxCap}</color>";
                else if (diff < 0)
                    ValueText.text = $"{currentVal} <color=#E45858>({diff})</color> <color=#8A919B>/ {maxCap}</color>";
                else
                    ValueText.text = $"{currentVal} <color=#8A919B>/ {maxCap}</color>";
            }
            else
            {
                ValueText.text = $"{currentVal} <color=#8A919B>/ {maxCap}</color>";
            }
        }
    }
}

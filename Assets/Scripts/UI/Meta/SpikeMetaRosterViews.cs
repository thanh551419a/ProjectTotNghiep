using System;
using System.Collections.Generic;
using Spike.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Spike.UI.Meta
{
    // =========================================================================
    // SCENE 04 — SHOP / PLAYER SCOUTING (Night Ticket Option B + 1x & 10x Reveals)
    // =========================================================================
    public sealed class ShopScoutingView : MetaSceneViewBase
    {
        public override MetaHubSceneId SceneId => MetaHubSceneId.ShopScouting;

        private const string FeaturedPrimaryAceId = "char_ryuji_ace";
        private const string FeaturedFallbackAceId = "char_h_ren";

        private MetaTopHudBar topHudBar;
        private CharacterStageRig featuredRig;
        private string previewCharacterId;
        private bool showPoolTab;

        // Left Console Tabs
        private Image tabOddsBg;
        private Image tabOddsBorder;
        private Text tabOddsLabel;
        private Image tabPoolBg;
        private Image tabPoolBorder;
        private Text tabPoolLabel;
        private GameObject dropRatesViewRoot;
        private GameObject poolGridViewRoot;
        private RectTransform dropRatesContent;
        private RectTransform poolStripContent;
        private bool dropRatesPopulated;
        private readonly List<(string charId, Image bg, Image border, Text ownedTag)> poolChipRefs = new List<(string, Image, Image, Text)>();

        // Center Pedestal Showcase
        private RarityBadgeWidget featuredRarityBadge;
        private Text featuredNameText;
        private Text featuredSubText;
        private CircularPoolRingWidget featuredPoolRing;
        private StatBarRowWidget featAtkBar;
        private StatBarRowWidget featDefBar;
        private StatBarRowWidget featSpdBar;
        private StatBarRowWidget featJmpBar;

        // Right Recruitment Desk
        private Text duplicateRuleStoneCountText;
        private Text costAvailabilityText;
        private Button recruitButton;
        private Image recruitBtnBg;
        private Image recruitBtnBorder;
        private Text recruitBtnLabel;
        private Button recruitTenButton;
        private Image recruitTenBtnBg;
        private Image recruitTenBtnBorder;
        private Text recruitTenBtnLabel;

        private sealed class TenPullCardSlot
        {
            public GameObject rootGo;
            public Button cardBtn;
            public Image bg;
            public Image border;
            public RarityBadgeWidget rarityBadge;
            public Image topTagPill;
            public Image topTagBorder;
            public Text topTagText;
            public Image halo;
            public Image silhouette;
            public Text nameText;
            public Image statusPillBg;
            public Image statusPillBorder;
            public Text statusPillText;
            public string boundCharId;
        }

        // Overlay_RecruitmentResult (x1)
        private RectTransform revealPopupRoot;
        private MetaModalEntranceAnimator revealModalAnimator;
        private CharacterStageRig revealRig;
        private Image revealHeaderPill;
        private Image revealHeaderBorder;
        private Text revealHeaderText;
        private RarityBadgeWidget revealRarityBadge;
        private Text revealNameText;
        private Image revealOutcomeBox;
        private Image revealOutcomeBorder;
        private Text revealOutcomeTitleText;
        private Text revealOutcomeDetailText;
        private Button revealEquipNowBtn;
        private Button revealAgainBtn;
        private Text revealAgainLabel;
        private string lastRecruitedCharId;

        // Overlay_TenPullReveal (x10 — 5 x 2 Grid)
        private RectTransform tenPullPopupRoot;
        private MetaModalEntranceAnimator tenPullModalAnimator;
        private Image tenPullMainBorder;
        private Image tenPullSpotlightGlow;
        private Text tenPullNewSummaryText;
        private Text tenPullStoneSummaryText;
        private Image tenPullOverflowPillBg;
        private Text tenPullOverflowSummaryText;
        private readonly TenPullCardSlot[] tenPullSlots = new TenPullCardSlot[10];
        private Text tenPullAggregatedStonesText;
        private Button tenPullAgainBtn;
        private Image tenPullAgainBg;
        private Image tenPullAgainBorder;
        private Text tenPullAgainLabel;

        protected override void BuildLayout(RectTransform fullBleed, RectTransform safe)
        {
            var stadiumBg = SpikeMetaVisualFactory.CreateImage("ScoutingStadiumBg", fullBleed, SpikeMetaVisualFactory.GetArenaSprite("Stadium"), new Color(0.72f, 0.74f, 0.80f, 1f));
            SpikeMetaVisualFactory.StretchFull(stadiumBg.rectTransform);

            var wash = SpikeMetaVisualFactory.CreateImage("ObsidianWash", fullBleed, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.045f, 0.052f, 0.068f, 0.66f));
            SpikeMetaVisualFactory.StretchFull(wash.rectTransform);

            var vignette = SpikeMetaVisualFactory.CreateImage("Vignette", fullBleed, SpikeMetaVisualFactory.GetEdgeVignetteSprite(), Color.white);
            SpikeMetaVisualFactory.StretchFull(vignette.rectTransform);

            // Open Center Athlete Stage (no enclosing box around the character!)
            featuredRig = new CharacterStageRig(
                fullBleed,
                "ScoutingSpotlightStage",
                new Vector2(0.50f, 0f),
                new Vector2(0f, 224f),
                new Vector2(580f, 680f),
                warmLighting: true,
                showCourtTape: true,
                watermarkFontSize: 165);

            topHudBar = new MetaTopHudBar(
                safe,
                Host,
                "SHOP & SCOUTING",
                showBackButton: true,
                customBackAction: () => Host.NavigateTo(MetaHubSceneId.MainMenu),
                showStoneBagButton: true);

            // -----------------------------------------------------------------
            // LEFT COLUMN (0.00 .. 0.305): SCOUTING INTELLIGENCE CONSOLE (Odds / Pool)
            // -----------------------------------------------------------------
            var leftConsole = SpikeMetaVisualFactory.CreateFramedPanel(
                "LeftScoutingConsole",
                safe,
                SpikeMetaVisualFactory.PanelCharcoal,
                SpikeMetaVisualFactory.HairlineSoft,
                out _);
            leftConsole.rectTransform.anchorMin = new Vector2(0f, 0.015f);
            leftConsole.rectTransform.anchorMax = new Vector2(0.305f, 0.915f);
            leftConsole.rectTransform.offsetMin = Vector2.zero;
            leftConsole.rectTransform.offsetMax = Vector2.zero;

            var tabOddsBtn = SpikeMetaVisualFactory.CreateStyledButton(
                "TabOddsBtn",
                leftConsole.transform,
                "ODDS & TIERS",
                SpikeMetaVisualFactory.PanelCharcoalDeep,
                SpikeMetaVisualFactory.Gold,
                SpikeMetaVisualFactory.Gold,
                13,
                out tabOddsBg,
                out tabOddsBorder,
                out tabOddsLabel);
            tabOddsBg.rectTransform.anchorMin = new Vector2(0.04f, 0.90f);
            tabOddsBg.rectTransform.anchorMax = new Vector2(0.49f, 0.975f);
            tabOddsBg.rectTransform.offsetMin = Vector2.zero;
            tabOddsBg.rectTransform.offsetMax = Vector2.zero;
            NightTicketButtonFX.Attach(tabOddsBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);
            tabOddsBtn.onClick.AddListener(() =>
            {
                showPoolTab = false;
                Refresh();
            });

            var tabPoolBtn = SpikeMetaVisualFactory.CreateStyledButton(
                "TabPoolBtn",
                leftConsole.transform,
                "POOL (18)",
                SpikeMetaVisualFactory.PanelCharcoalDeep,
                SpikeMetaVisualFactory.HairlineSoft,
                SpikeMetaVisualFactory.TextSecondary,
                13,
                out tabPoolBg,
                out tabPoolBorder,
                out tabPoolLabel);
            tabPoolBg.rectTransform.anchorMin = new Vector2(0.51f, 0.90f);
            tabPoolBg.rectTransform.anchorMax = new Vector2(0.96f, 0.975f);
            tabPoolBg.rectTransform.offsetMin = Vector2.zero;
            tabPoolBg.rectTransform.offsetMax = Vector2.zero;
            NightTicketButtonFX.Attach(tabPoolBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Cyan);
            tabPoolBtn.onClick.AddListener(() =>
            {
                showPoolTab = true;
                Refresh();
            });

            // Tab 1: Official Drop Rates Scroll
            var ratesScrollGo = new GameObject("DropRatesScroll", typeof(RectTransform), typeof(ScrollRect), typeof(Image), typeof(Mask));
            ratesScrollGo.transform.SetParent(leftConsole.transform, false);
            dropRatesViewRoot = ratesScrollGo;
            var ratesScrollRt = ratesScrollGo.GetComponent<RectTransform>();
            ratesScrollRt.anchorMin = new Vector2(0.04f, 0.03f);
            ratesScrollRt.anchorMax = new Vector2(0.96f, 0.875f);
            ratesScrollRt.offsetMin = Vector2.zero;
            ratesScrollRt.offsetMax = Vector2.zero;
            ratesScrollGo.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);
            ratesScrollGo.GetComponent<Mask>().showMaskGraphic = false;

            dropRatesContent = SpikeMetaVisualFactory.CreateAnchoredRect("Content", ratesScrollRt, new Vector2(0f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 400f));
            dropRatesContent.anchorMin = new Vector2(0f, 1f);
            dropRatesContent.anchorMax = new Vector2(1f, 1f);
            var vLayout = dropRatesContent.gameObject.AddComponent<VerticalLayoutGroup>();
            vLayout.spacing = 5f;
            vLayout.padding = new RectOffset(2, 2, 2, 6);
            vLayout.childControlWidth = true;
            vLayout.childControlHeight = false;
            vLayout.childForceExpandWidth = true;
            dropRatesContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var ratesScroll = ratesScrollGo.GetComponent<ScrollRect>();
            ratesScroll.viewport = ratesScrollRt;
            ratesScroll.content = dropRatesContent;
            ratesScroll.horizontal = false;
            ratesScroll.vertical = true;
            ratesScroll.movementType = ScrollRect.MovementType.Clamped;

            // Tab 2: 18-Athlete Pool Scroll Grid (2 columns)
            var poolScrollGo = new GameObject("PoolGridScroll", typeof(RectTransform), typeof(ScrollRect), typeof(Image), typeof(Mask));
            poolScrollGo.transform.SetParent(leftConsole.transform, false);
            poolGridViewRoot = poolScrollGo;
            var poolScrollRt = poolScrollGo.GetComponent<RectTransform>();
            poolScrollRt.anchorMin = new Vector2(0.04f, 0.03f);
            poolScrollRt.anchorMax = new Vector2(0.96f, 0.875f);
            poolScrollRt.offsetMin = Vector2.zero;
            poolScrollRt.offsetMax = Vector2.zero;
            poolScrollGo.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);
            poolScrollGo.GetComponent<Mask>().showMaskGraphic = false;

            poolStripContent = SpikeMetaVisualFactory.CreateAnchoredRect("Content", poolScrollRt, new Vector2(0f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 600f));
            poolStripContent.anchorMin = new Vector2(0f, 1f);
            poolStripContent.anchorMax = new Vector2(1f, 1f);
            var poolGrid = poolStripContent.gameObject.AddComponent<GridLayoutGroup>();
            poolGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            poolGrid.constraintCount = 2;
            poolGrid.cellSize = new Vector2(226f, 82f);
            poolGrid.spacing = new Vector2(8f, 8f);
            poolStripContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var poolScroll = poolScrollGo.GetComponent<ScrollRect>();
            poolScroll.viewport = poolScrollRt;
            poolScroll.content = poolStripContent;
            poolScroll.horizontal = false;
            poolScroll.vertical = true;
            poolScroll.movementType = ScrollRect.MovementType.Clamped;

            // -----------------------------------------------------------------
            // CENTER PEDESTAL (0.32 .. 0.68, bottom 0.015 .. 0.30): FEATURED STATS
            // -----------------------------------------------------------------
            var featPedestal = SpikeMetaVisualFactory.CreateFramedPanel(
                "FeaturedStatsPedestal",
                safe,
                SpikeMetaVisualFactory.PanelCharcoal,
                SpikeMetaVisualFactory.HairlineStrong,
                out _);
            featPedestal.rectTransform.anchorMin = new Vector2(0.32f, 0.015f);
            featPedestal.rectTransform.anchorMax = new Vector2(0.68f, 0.305f);
            featPedestal.rectTransform.offsetMin = Vector2.zero;
            featPedestal.rectTransform.offsetMax = Vector2.zero;

            featuredRarityBadge = new RarityBadgeWidget(featPedestal.transform, "FeatRarity", new Vector2(48f, 30f), 15);
            featuredRarityBadge.Background.rectTransform.anchorMin = new Vector2(0f, 1f);
            featuredRarityBadge.Background.rectTransform.anchorMax = new Vector2(0f, 1f);
            featuredRarityBadge.Background.rectTransform.pivot = new Vector2(0f, 1f);
            featuredRarityBadge.Background.rectTransform.anchoredPosition = new Vector2(16f, -12f);

            featuredNameText = SpikeMetaVisualFactory.CreateText("FeatName", featPedestal.transform, "H. REN #07", 22, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleLeft);
            featuredNameText.rectTransform.anchorMin = new Vector2(0f, 0.72f);
            featuredNameText.rectTransform.anchorMax = new Vector2(0.80f, 0.96f);
            featuredNameText.rectTransform.offsetMin = new Vector2(74f, 0f);
            featuredNameText.rectTransform.offsetMax = Vector2.zero;

            featuredSubText = SpikeMetaVisualFactory.CreateText("FeatSub", featPedestal.transform, "WS  •  [WS - S]  •  BASE OVR 115", 12, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.MiddleLeft);
            featuredSubText.rectTransform.anchorMin = new Vector2(0f, 0.54f);
            featuredSubText.rectTransform.anchorMax = new Vector2(0.80f, 0.72f);
            featuredSubText.rectTransform.offsetMin = new Vector2(74f, 0f);
            featuredSubText.rectTransform.offsetMax = Vector2.zero;

            featuredPoolRing = new CircularPoolRingWidget(featPedestal.transform, "PoolCapRing", 56f, symbolicOnly: false);
            featuredPoolRing.Root.anchorMin = new Vector2(1f, 1f);
            featuredPoolRing.Root.anchorMax = new Vector2(1f, 1f);
            featuredPoolRing.Root.pivot = new Vector2(1f, 1f);
            featuredPoolRing.Root.anchoredPosition = new Vector2(-14f, -10f);

            // 2x2 Fitted Gray Stat Bars inside Pedestal
            var sLeft = SpikeMetaVisualFactory.CreateRect("LeftBars", featPedestal.transform, new Vector2(0.03f, 0.06f), new Vector2(0.485f, 0.50f), Vector2.zero, Vector2.zero);
            var sRight = SpikeMetaVisualFactory.CreateRect("RightBars", featPedestal.transform, new Vector2(0.515f, 0.06f), new Vector2(0.97f, 0.50f), Vector2.zero, Vector2.zero);

            featAtkBar = new StatBarRowWidget(sLeft, "ATK", 200f, 34f, stretchToParent: true);
            featAtkBar.Root.anchoredPosition = new Vector2(0f, -2f);
            featDefBar = new StatBarRowWidget(sLeft, "DEF", 200f, 34f, stretchToParent: true);
            featDefBar.Root.anchoredPosition = new Vector2(0f, -44f);
            featSpdBar = new StatBarRowWidget(sRight, "SPD", 200f, 34f, stretchToParent: true);
            featSpdBar.Root.anchoredPosition = new Vector2(0f, -2f);
            featJmpBar = new StatBarRowWidget(sRight, "JMP", 200f, 34f, stretchToParent: true);
            featJmpBar.Root.anchoredPosition = new Vector2(0f, -44f);

            // -----------------------------------------------------------------
            // RIGHT COLUMN (0.695 .. 1.00): DUPLICATE CONVERSION & SCOUT CTAs
            // -----------------------------------------------------------------
            var rightConsole = SpikeMetaVisualFactory.CreateFramedPanel(
                "RightGachaConsole",
                safe,
                SpikeMetaVisualFactory.PanelCharcoalDeep,
                SpikeMetaVisualFactory.HairlineStrong,
                out _);
            rightConsole.rectTransform.anchorMin = new Vector2(0.695f, 0.015f);
            rightConsole.rectTransform.anchorMax = new Vector2(1f, 0.915f);
            rightConsole.rectTransform.offsetMin = Vector2.zero;
            rightConsole.rectTransform.offsetMax = Vector2.zero;

            var topAccent = SpikeMetaVisualFactory.CreateImage("TopBar", rightConsole.transform, SpikeMetaVisualFactory.GetWhiteSprite(), SpikeMetaVisualFactory.Gold);
            topAccent.rectTransform.anchorMin = new Vector2(0f, 1f);
            topAccent.rectTransform.anchorMax = new Vector2(1f, 1f);
            topAccent.rectTransform.offsetMin = new Vector2(1f, -2.5f);
            topAccent.rectTransform.offsetMax = new Vector2(-1f, 0f);

            var deskHdr = SpikeMetaVisualFactory.CreateText("DeskHdr", rightConsole.transform, "SCOUTING DESK", 20, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleLeft);
            deskHdr.rectTransform.anchorMin = new Vector2(0f, 0.90f);
            deskHdr.rectTransform.anchorMax = new Vector2(1f, 0.98f);
            deskHdr.rectTransform.offsetMin = new Vector2(22f, 0f);
            deskHdr.rectTransform.offsetMax = new Vector2(-22f, 0f);

            var dupCard = SpikeMetaVisualFactory.CreateFramedPanel("DuplicateRuleCard", rightConsole.transform, SpikeMetaVisualFactory.PanelCharcoalLight, SpikeMetaVisualFactory.HairlineSoft, out _, raycastTarget: false);
            dupCard.rectTransform.anchorMin = new Vector2(0.05f, 0.44f);
            dupCard.rectTransform.anchorMax = new Vector2(0.95f, 0.88f);
            dupCard.rectTransform.offsetMin = Vector2.zero;
            dupCard.rectTransform.offsetMax = Vector2.zero;

            var dupTitle = SpikeMetaVisualFactory.CreateText(
                "DupTitle",
                dupCard.transform,
                "DUPLICATE CONVERSION & 3→1 FUSION",
                12,
                FontStyle.Bold,
                SpikeMetaVisualFactory.Gold,
                TextAnchor.MiddleLeft);
            dupTitle.rectTransform.anchorMin = new Vector2(0f, 0.80f);
            dupTitle.rectTransform.anchorMax = new Vector2(1f, 0.96f);
            dupTitle.rectTransform.offsetMin = new Vector2(16f, 0f);
            dupTitle.rectTransform.offsetMax = new Vector2(-16f, 0f);

            var dupBody = SpikeMetaVisualFactory.CreateText(
                "DupBody",
                dupCard.transform,
                "• Quay trùng cầu thủ nhận ngay <b>1 Đá Đột Phá [WS - Hạng]</b> dùng chung.\n" +
                "• Tại <b>Kho Đá</b>, ghép <b>3 đá nhỏ → 1 đá bậc trên (100% thành công)</b>.\n" +
                "• Khi toàn bộ cầu thủ cùng hạng đạt +5, bản trùng quy đổi thành Gold & EXP.",
                13,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TextSecondary,
                TextAnchor.UpperLeft,
                wrap: true);
            dupBody.lineSpacing = 1.32f;
            dupBody.rectTransform.anchorMin = new Vector2(0f, 0.28f);
            dupBody.rectTransform.anchorMax = new Vector2(1f, 0.78f);
            dupBody.rectTransform.offsetMin = new Vector2(16f, 0f);
            dupBody.rectTransform.offsetMax = new Vector2(-16f, 0f);

            var openVaultBtn = SpikeMetaVisualFactory.CreateStyledButton(
                "QuickVaultBtn",
                dupCard.transform,
                "MỞ KHO ĐÁ & GHÉP ĐÁ (0) ›",
                SpikeMetaVisualFactory.PanelCharcoalDeep,
                SpikeMetaVisualFactory.HairlineStrong,
                SpikeMetaVisualFactory.Cyan,
                13,
                out var vBg,
                out _,
                out duplicateRuleStoneCountText);
            vBg.rectTransform.anchorMin = new Vector2(0.05f, 0.05f);
            vBg.rectTransform.anchorMax = new Vector2(0.95f, 0.24f);
            vBg.rectTransform.offsetMin = Vector2.zero;
            vBg.rectTransform.offsetMax = Vector2.zero;
            NightTicketButtonFX.Attach(openVaultBtn, NightButtonEffectKind.AccentSlide, SpikeMetaVisualFactory.Cyan);
            openVaultBtn.onClick.AddListener(() => Host.NavigateTo(MetaHubSceneId.InventoryBag));

            var costBox = SpikeMetaVisualFactory.CreateFramedPanel("CostBar", rightConsole.transform, SpikeMetaVisualFactory.PanelCharcoalLight, SpikeMetaVisualFactory.HairlineSoft, out _, raycastTarget: false);
            costBox.rectTransform.anchorMin = new Vector2(0.05f, 0.31f);
            costBox.rectTransform.anchorMax = new Vector2(0.95f, 0.41f);
            costBox.rectTransform.offsetMin = Vector2.zero;
            costBox.rectTransform.offsetMax = Vector2.zero;
            costAvailabilityText = SpikeMetaVisualFactory.CreateText("CostTxt", costBox.transform, "1×: 1 ◆  •  10×: 10 ◆  •  WALLET: 8 ◆", 13, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleCenter);
            SpikeMetaVisualFactory.StretchFull(costAvailabilityText.rectTransform, 6f);

            // Scout x1 (AuraPulse)
            recruitButton = SpikeMetaVisualFactory.CreateStyledButton(
                "RecruitOneBtn",
                rightConsole.transform,
                "SCOUT ×1   [◆ 1]",
                SpikeMetaVisualFactory.PanelCharcoal,
                SpikeMetaVisualFactory.Cyan,
                SpikeMetaVisualFactory.TextPrimary,
                17,
                out recruitBtnBg,
                out recruitBtnBorder,
                out recruitBtnLabel);
            recruitBtnBg.rectTransform.anchorMin = new Vector2(0.05f, 0.17f);
            recruitBtnBg.rectTransform.anchorMax = new Vector2(0.95f, 0.285f);
            recruitBtnBg.rectTransform.offsetMin = Vector2.zero;
            recruitBtnBg.rectTransform.offsetMax = Vector2.zero;
            NightTicketButtonFX.Attach(recruitButton, NightButtonEffectKind.AuraPulse, SpikeMetaVisualFactory.Cyan);
            recruitButton.onClick.AddListener(HandleRecruitClicked);
            SpikeMetaAudioController.BindButtonSfx(recruitButton, MetaUiSfxKind.Primary);

            // Scout x10 (Primary Gold FoilWave)
            recruitTenButton = SpikeMetaVisualFactory.CreateStyledButton(
                "RecruitTenBtn",
                rightConsole.transform,
                "SCOUT ×10   [◆ 10]",
                SpikeMetaVisualFactory.Gold,
                SpikeMetaVisualFactory.GoldBright,
                SpikeMetaVisualFactory.TicketInk,
                19,
                out recruitTenBtnBg,
                out recruitTenBtnBorder,
                out recruitTenBtnLabel);
            recruitTenBtnBg.rectTransform.anchorMin = new Vector2(0.05f, 0.035f);
            recruitTenBtnBg.rectTransform.anchorMax = new Vector2(0.95f, 0.155f);
            recruitTenBtnBg.rectTransform.offsetMin = Vector2.zero;
            recruitTenBtnBg.rectTransform.offsetMax = Vector2.zero;
            NightTicketButtonFX.Attach(recruitTenButton, NightButtonEffectKind.FoilWave, SpikeMetaVisualFactory.Gold);
            recruitTenButton.onClick.AddListener(HandleRecruitTenClicked);
            SpikeMetaAudioController.BindButtonSfx(recruitTenButton, MetaUiSfxKind.Primary);

            BuildRecruitmentRevealOverlay(Root);
            BuildTenPullRevealOverlay(Root);
        }

        private void BuildRecruitmentRevealOverlay(RectTransform parent)
        {
            revealPopupRoot = SpikeMetaVisualFactory.CreateStretchRect("Overlay_RecruitmentResult", parent);
            var dim = SpikeMetaVisualFactory.CreateImage("Backdrop", revealPopupRoot, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.02f, 0.03f, 0.05f, 0.92f), raycastTarget: true);
            SpikeMetaVisualFactory.StretchFull(dim.rectTransform);

            revealRig = new CharacterStageRig(
                revealPopupRoot,
                "RevealSpotlightRig",
                new Vector2(0.5f, 0.5f),
                new Vector2(-240f, -310f),
                new Vector2(540f, 640f),
                warmLighting: true,
                showCourtTape: true,
                watermarkFontSize: 170);

            var card = SpikeMetaVisualFactory.CreateFramedPanel("RevealInfoCard", revealPopupRoot, SpikeMetaVisualFactory.PanelModal96, SpikeMetaVisualFactory.HairlineStrong, out _);
            card.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            card.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            card.rectTransform.anchoredPosition = new Vector2(270f, 0f);
            card.rectTransform.sizeDelta = new Vector2(560f, 470f);
            revealModalAnimator = MetaModalEntranceAnimator.Attach(card.rectTransform, new Vector2(270f, 0f));

            var topStripe = SpikeMetaVisualFactory.CreateImage("TopStripe", card.transform, SpikeMetaVisualFactory.GetWhiteSprite(), SpikeMetaVisualFactory.Gold);
            topStripe.rectTransform.anchorMin = new Vector2(0f, 1f);
            topStripe.rectTransform.anchorMax = new Vector2(1f, 1f);
            topStripe.rectTransform.offsetMin = new Vector2(1f, -2.5f);
            topStripe.rectTransform.offsetMax = new Vector2(-1f, 0f);

            revealHeaderPill = SpikeMetaVisualFactory.CreateFramedPanel("ResultBadge", card.transform, new Color(0.94f, 0.71f, 0.30f, 0.18f), SpikeMetaVisualFactory.Gold, out revealHeaderBorder, pill: true, raycastTarget: false);
            revealHeaderPill.rectTransform.anchorMin = new Vector2(0f, 1f);
            revealHeaderPill.rectTransform.anchorMax = new Vector2(0f, 1f);
            revealHeaderPill.rectTransform.pivot = new Vector2(0f, 1f);
            revealHeaderPill.rectTransform.anchoredPosition = new Vector2(28f, -24f);
            revealHeaderPill.rectTransform.sizeDelta = new Vector2(210f, 32f);
            revealHeaderText = SpikeMetaVisualFactory.CreateText("Txt", revealHeaderPill.transform, "NEW ATHLETE!", 14, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleCenter);
            SpikeMetaVisualFactory.StretchFull(revealHeaderText.rectTransform);

            revealRarityBadge = new RarityBadgeWidget(card.transform, "Rarity", new Vector2(58f, 38f), 18);
            revealRarityBadge.Background.rectTransform.anchorMin = new Vector2(0f, 1f);
            revealRarityBadge.Background.rectTransform.anchorMax = new Vector2(0f, 1f);
            revealRarityBadge.Background.rectTransform.pivot = new Vector2(0f, 1f);
            revealRarityBadge.Background.rectTransform.anchoredPosition = new Vector2(28f, -70f);

            revealNameText = SpikeMetaVisualFactory.CreateText("RevealName", card.transform, "H. REN #07", 28, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleLeft);
            revealNameText.rectTransform.anchorMin = new Vector2(0f, 1f);
            revealNameText.rectTransform.anchorMax = new Vector2(1f, 1f);
            revealNameText.rectTransform.offsetMin = new Vector2(100f, -114f);
            revealNameText.rectTransform.offsetMax = new Vector2(-28f, -66f);

            revealOutcomeBox = SpikeMetaVisualFactory.CreateFramedPanel("OutcomeBanner", card.transform, SpikeMetaVisualFactory.PanelCharcoalLight, SpikeMetaVisualFactory.HairlineSoft, out revealOutcomeBorder, raycastTarget: false);
            revealOutcomeBox.rectTransform.anchorMin = new Vector2(0f, 0f);
            revealOutcomeBox.rectTransform.anchorMax = new Vector2(1f, 1f);
            revealOutcomeBox.rectTransform.offsetMin = new Vector2(28f, 110f);
            revealOutcomeBox.rectTransform.offsetMax = new Vector2(-28f, -132f);

            revealOutcomeTitleText = SpikeMetaVisualFactory.CreateText("OutcomeTitle", revealOutcomeBox.transform, "SCOUTED TO ROSTER", 16, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.UpperLeft, wrap: true);
            revealOutcomeTitleText.rectTransform.anchorMin = new Vector2(0f, 0.65f);
            revealOutcomeTitleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            revealOutcomeTitleText.rectTransform.offsetMin = new Vector2(18f, 0f);
            revealOutcomeTitleText.rectTransform.offsetMax = new Vector2(-18f, -14f);

            revealOutcomeDetailText = SpikeMetaVisualFactory.CreateText("OutcomeDetails", revealOutcomeBox.transform, "", 15, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.UpperLeft, wrap: true);
            revealOutcomeDetailText.lineSpacing = 1.30f;
            revealOutcomeDetailText.rectTransform.anchorMin = new Vector2(0f, 0f);
            revealOutcomeDetailText.rectTransform.anchorMax = new Vector2(1f, 0.65f);
            revealOutcomeDetailText.rectTransform.offsetMin = new Vector2(18f, 14f);
            revealOutcomeDetailText.rectTransform.offsetMax = new Vector2(-18f, -4f);

            revealEquipNowBtn = SpikeMetaVisualFactory.CreateStyledButton(
                "InspectBtn",
                card.transform,
                "MANAGE ›",
                SpikeMetaVisualFactory.PanelCharcoal,
                SpikeMetaVisualFactory.HairlineStrong,
                SpikeMetaVisualFactory.TextPrimary,
                15,
                out var inspBg,
                out _,
                out _);
            inspBg.rectTransform.anchorMin = new Vector2(0f, 0f);
            inspBg.rectTransform.anchorMax = new Vector2(0f, 0f);
            inspBg.rectTransform.pivot = new Vector2(0f, 0f);
            inspBg.rectTransform.anchoredPosition = new Vector2(28f, 24f);
            inspBg.rectTransform.sizeDelta = new Vector2(154f, 58f);
            NightTicketButtonFX.Attach(revealEquipNowBtn, NightButtonEffectKind.CornerReticle, SpikeMetaVisualFactory.Gold);
            revealEquipNowBtn.onClick.AddListener(() =>
            {
                revealPopupRoot.gameObject.SetActive(false);
                Host.NavigateTo(MetaHubSceneId.PlayerManagement, lastRecruitedCharId);
            });

            revealAgainBtn = SpikeMetaVisualFactory.CreateStyledButton(
                "RecruitAgainBtn",
                card.transform,
                "SCOUT ×1 (1◆)",
                SpikeMetaVisualFactory.Gold,
                SpikeMetaVisualFactory.GoldBright,
                SpikeMetaVisualFactory.TicketInk,
                15,
                out var againBg,
                out _,
                out revealAgainLabel);
            againBg.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            againBg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            againBg.rectTransform.pivot = new Vector2(0.5f, 0f);
            againBg.rectTransform.anchoredPosition = new Vector2(10f, 24f);
            againBg.rectTransform.sizeDelta = new Vector2(174f, 58f);
            NightTicketButtonFX.Attach(revealAgainBtn, NightButtonEffectKind.FoilWave, SpikeMetaVisualFactory.Gold);
            revealAgainBtn.onClick.AddListener(HandleRecruitClicked);
            SpikeMetaAudioController.BindButtonSfx(revealAgainBtn, MetaUiSfxKind.Primary);

            var continueBtn = SpikeMetaVisualFactory.CreateStyledButton(
                "ContinueBtn",
                card.transform,
                "CONTINUE",
                SpikeMetaVisualFactory.PanelCharcoal,
                SpikeMetaVisualFactory.HairlineStrong,
                SpikeMetaVisualFactory.TextPrimary,
                15,
                out var contBg,
                out _,
                out _);
            contBg.rectTransform.anchorMin = new Vector2(1f, 0f);
            contBg.rectTransform.anchorMax = new Vector2(1f, 0f);
            contBg.rectTransform.pivot = new Vector2(1f, 0f);
            contBg.rectTransform.anchoredPosition = new Vector2(-28f, 24f);
            contBg.rectTransform.sizeDelta = new Vector2(152f, 58f);
            NightTicketButtonFX.Attach(continueBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.TextSecondary);
            continueBtn.onClick.AddListener(() => revealPopupRoot.gameObject.SetActive(false));

            revealPopupRoot.gameObject.SetActive(false);
        }

        private void BuildTenPullRevealOverlay(RectTransform parent)
        {
            tenPullPopupRoot = SpikeMetaVisualFactory.CreateStretchRect("Overlay_TenPullReveal", parent);
            var dim = SpikeMetaVisualFactory.CreateImage("Backdrop", tenPullPopupRoot, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.02f, 0.03f, 0.05f, 0.94f), raycastTarget: true);
            SpikeMetaVisualFactory.StretchFull(dim.rectTransform);

            tenPullSpotlightGlow = SpikeMetaVisualFactory.CreateImage(
                "TenPullGlow",
                tenPullPopupRoot,
                SpikeMetaVisualFactory.GetRadialHaloSprite(),
                new Color(0.94f, 0.72f, 0.32f, 0.18f));
            tenPullSpotlightGlow.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            tenPullSpotlightGlow.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            tenPullSpotlightGlow.rectTransform.sizeDelta = new Vector2(1540f, 960f);

            var slab = SpikeMetaVisualFactory.CreateFramedPanel(
                "TenPullMainCard",
                tenPullPopupRoot,
                SpikeMetaVisualFactory.PanelModal96,
                SpikeMetaVisualFactory.HairlineStrong,
                out tenPullMainBorder);
            slab.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            slab.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            slab.rectTransform.anchoredPosition = Vector2.zero;
            slab.rectTransform.sizeDelta = new Vector2(1620f, 896f);
            tenPullModalAnimator = MetaModalEntranceAnimator.Attach(slab.rectTransform, Vector2.zero);

            var hdrTitle = SpikeMetaVisualFactory.CreateText("TenPullTitle", slab.transform, "SCOUT ×10 BATCH RESULTS", 26, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleLeft);
            hdrTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
            hdrTitle.rectTransform.anchorMax = new Vector2(0.45f, 1f);
            hdrTitle.rectTransform.offsetMin = new Vector2(32f, -64f);
            hdrTitle.rectTransform.offsetMax = new Vector2(0f, -18f);

            var newPill = SpikeMetaVisualFactory.CreateFramedPanel("NewAthletesPill", slab.transform, new Color(0.94f, 0.71f, 0.30f, 0.16f), SpikeMetaVisualFactory.Gold, out _, pill: true, raycastTarget: false);
            newPill.rectTransform.anchorMin = new Vector2(1f, 1f);
            newPill.rectTransform.anchorMax = new Vector2(1f, 1f);
            newPill.rectTransform.pivot = new Vector2(1f, 1f);
            newPill.rectTransform.anchoredPosition = new Vector2(-286f, -22f);
            newPill.rectTransform.sizeDelta = new Vector2(238f, 36f);
            tenPullNewSummaryText = SpikeMetaVisualFactory.CreateText("Txt", newPill.transform, "NEW: 0 ATHLETES", 13, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleCenter);
            SpikeMetaVisualFactory.StretchFull(tenPullNewSummaryText.rectTransform, 6f);

            var stonePill = SpikeMetaVisualFactory.CreateFramedPanel("DuplicateStonesPill", slab.transform, new Color(0.10f, 0.22f, 0.32f, 0.45f), SpikeMetaVisualFactory.Cyan, out _, pill: true, raycastTarget: false);
            stonePill.rectTransform.anchorMin = new Vector2(1f, 1f);
            stonePill.rectTransform.anchorMax = new Vector2(1f, 1f);
            stonePill.rectTransform.pivot = new Vector2(1f, 1f);
            stonePill.rectTransform.anchoredPosition = new Vector2(-32f, -22f);
            stonePill.rectTransform.sizeDelta = new Vector2(240f, 36f);
            tenPullStoneSummaryText = SpikeMetaVisualFactory.CreateText("Txt", stonePill.transform, "STONES: +0", 13, FontStyle.Bold, SpikeMetaVisualFactory.Cyan, TextAnchor.MiddleCenter);
            SpikeMetaVisualFactory.StretchFull(tenPullStoneSummaryText.rectTransform, 6f);

            tenPullOverflowPillBg = SpikeMetaVisualFactory.CreateFramedPanel("OverflowSummaryPill", slab.transform, new Color(0.08f, 0.28f, 0.20f, 0.38f), SpikeMetaVisualFactory.Emerald, out _, pill: true, raycastTarget: false);
            tenPullOverflowPillBg.rectTransform.anchorMin = new Vector2(1f, 1f);
            tenPullOverflowPillBg.rectTransform.anchorMax = new Vector2(1f, 1f);
            tenPullOverflowPillBg.rectTransform.pivot = new Vector2(1f, 1f);
            tenPullOverflowPillBg.rectTransform.anchoredPosition = new Vector2(-538f, -22f);
            tenPullOverflowPillBg.rectTransform.sizeDelta = new Vector2(290f, 36f);
            tenPullOverflowSummaryText = SpikeMetaVisualFactory.CreateText("Txt", tenPullOverflowPillBg.transform, "OVERFLOW: +0 GOLD", 12, FontStyle.Bold, SpikeMetaVisualFactory.Emerald, TextAnchor.MiddleCenter);
            SpikeMetaVisualFactory.StretchFull(tenPullOverflowSummaryText.rectTransform, 6f);
            tenPullOverflowPillBg.gameObject.SetActive(false);

            var gridRect = SpikeMetaVisualFactory.CreateRect("TenPullGrid5x2", slab.transform, Vector2.zero, Vector2.one, new Vector2(32f, 182f), new Vector2(-32f, -76f));
            var grid = gridRect.gameObject.AddComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 5;
            grid.cellSize = new Vector2(296f, 304f);
            grid.spacing = new Vector2(19f, 18f);
            grid.childAlignment = TextAnchor.MiddleCenter;

            for (int i = 0; i < 10; i++)
            {
                tenPullSlots[i] = BuildSingleTenPullSlot(gridRect, i);
            }

            var stonesBar = SpikeMetaVisualFactory.CreateFramedPanel("AggregatedStonesBar", slab.transform, SpikeMetaVisualFactory.PanelCharcoalLight, SpikeMetaVisualFactory.HairlineStrong, out _, raycastTarget: false);
            stonesBar.rectTransform.anchorMin = new Vector2(0f, 0f);
            stonesBar.rectTransform.anchorMax = new Vector2(1f, 0f);
            stonesBar.rectTransform.pivot = new Vector2(0.5f, 0f);
            stonesBar.rectTransform.offsetMin = new Vector2(32f, 102f);
            stonesBar.rectTransform.offsetMax = new Vector2(-32f, 164f);

            var stoneBarIcon = SpikeMetaVisualFactory.CreateIcon("Gem", stonesBar.transform, MetaIconKind.Diamond, SpikeMetaVisualFactory.Cyan, new Vector2(20f, 20f));
            stoneBarIcon.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            stoneBarIcon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            stoneBarIcon.rectTransform.anchoredPosition = new Vector2(22f, 0f);

            tenPullAggregatedStonesText = SpikeMetaVisualFactory.CreateText("AggStonesTxt", stonesBar.transform, "STONES EARNED: —", 14, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleLeft);
            tenPullAggregatedStonesText.rectTransform.anchorMin = Vector2.zero;
            tenPullAggregatedStonesText.rectTransform.anchorMax = Vector2.one;
            tenPullAggregatedStonesText.rectTransform.offsetMin = new Vector2(46f, 4f);
            tenPullAggregatedStonesText.rectTransform.offsetMax = new Vector2(-216f, -4f);

            var quickBagBtn = SpikeMetaVisualFactory.CreateStyledButton(
                "OpenStoneBagBtn",
                stonesBar.transform,
                "STONE VAULT ›",
                SpikeMetaVisualFactory.PanelCharcoalDeep,
                SpikeMetaVisualFactory.Gold,
                SpikeMetaVisualFactory.Gold,
                13,
                out var qBagBg,
                out _,
                out _);
            qBagBg.rectTransform.anchorMin = new Vector2(1f, 0.5f);
            qBagBg.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            qBagBg.rectTransform.pivot = new Vector2(1f, 0.5f);
            qBagBg.rectTransform.anchoredPosition = new Vector2(-12f, 0f);
            qBagBg.rectTransform.sizeDelta = new Vector2(186f, 42f);
            NightTicketButtonFX.Attach(quickBagBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);
            quickBagBtn.onClick.AddListener(() =>
            {
                tenPullPopupRoot.gameObject.SetActive(false);
                Host.NavigateTo(MetaHubSceneId.InventoryBag);
            });
            SpikeMetaAudioController.BindButtonSfx(quickBagBtn, MetaUiSfxKind.Primary);

            var continueTenBtn = SpikeMetaVisualFactory.CreateStyledButton(
                "TenPullContinueBtn",
                slab.transform,
                "CONTINUE",
                SpikeMetaVisualFactory.PanelCharcoal,
                SpikeMetaVisualFactory.HairlineStrong,
                SpikeMetaVisualFactory.TextPrimary,
                17,
                out var contBg,
                out _,
                out _);
            contBg.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            contBg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            contBg.rectTransform.pivot = new Vector2(1f, 0f);
            contBg.rectTransform.anchoredPosition = new Vector2(-12f, 22f);
            contBg.rectTransform.sizeDelta = new Vector2(256f, 60f);
            NightTicketButtonFX.Attach(continueTenBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.TextSecondary);
            continueTenBtn.onClick.AddListener(() => tenPullPopupRoot.gameObject.SetActive(false));
            SpikeMetaAudioController.BindButtonSfx(continueTenBtn, MetaUiSfxKind.Back);

            tenPullAgainBtn = SpikeMetaVisualFactory.CreateStyledButton(
                "TenPullAgainBtn",
                slab.transform,
                "SCOUT ×10  [◆ 10]",
                SpikeMetaVisualFactory.Gold,
                SpikeMetaVisualFactory.GoldBright,
                SpikeMetaVisualFactory.TicketInk,
                18,
                out tenPullAgainBg,
                out tenPullAgainBorder,
                out tenPullAgainLabel);
            tenPullAgainBg.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            tenPullAgainBg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            tenPullAgainBg.rectTransform.pivot = new Vector2(0f, 0f);
            tenPullAgainBg.rectTransform.anchoredPosition = new Vector2(12f, 22f);
            tenPullAgainBg.rectTransform.sizeDelta = new Vector2(310f, 60f);
            NightTicketButtonFX.Attach(tenPullAgainBtn, NightButtonEffectKind.FoilWave, SpikeMetaVisualFactory.Gold);
            tenPullAgainBtn.onClick.AddListener(HandleRecruitTenClicked);
            SpikeMetaAudioController.BindButtonSfx(tenPullAgainBtn, MetaUiSfxKind.Primary);

            tenPullPopupRoot.gameObject.SetActive(false);
        }

        private TenPullCardSlot BuildSingleTenPullSlot(Transform gridParent, int slotIndex)
        {
            var btn = SpikeMetaVisualFactory.CreateStyledButton(
                $"TenSlot_{slotIndex}",
                gridParent,
                string.Empty,
                SpikeMetaVisualFactory.PanelCharcoal,
                SpikeMetaVisualFactory.HairlineSoft,
                Color.white,
                12,
                out var bg,
                out var border,
                out var empty);
            empty.gameObject.SetActive(false);
            NightTicketButtonFX.Attach(btn, NightButtonEffectKind.CornerReticle, SpikeMetaVisualFactory.Gold);

            var halo = SpikeMetaVisualFactory.CreateImage("Halo", bg.transform, SpikeMetaVisualFactory.GetRadialHaloSprite(), SpikeMetaVisualFactory.WarmChalkHalo);
            halo.rectTransform.anchorMin = new Vector2(0.5f, 0.58f);
            halo.rectTransform.anchorMax = new Vector2(0.5f, 0.58f);
            halo.rectTransform.sizeDelta = new Vector2(174f, 174f);

            var sil = SpikeMetaVisualFactory.CreateImage("Silhouette", bg.transform, SpikeMetaVisualFactory.GetCharacterPoseSprite("idle"), Color.white);
            sil.preserveAspect = true;
            sil.rectTransform.anchorMin = new Vector2(0.5f, 0.25f);
            sil.rectTransform.anchorMax = new Vector2(0.5f, 0.25f);
            sil.rectTransform.pivot = new Vector2(0.5f, 0f);
            sil.rectTransform.sizeDelta = new Vector2(158f, 178f);

            var rarity = new RarityBadgeWidget(bg.transform, "Rarity", new Vector2(46f, 28f), 14);
            rarity.Background.rectTransform.anchorMin = new Vector2(0f, 1f);
            rarity.Background.rectTransform.anchorMax = new Vector2(0f, 1f);
            rarity.Background.rectTransform.pivot = new Vector2(0f, 1f);
            rarity.Background.rectTransform.anchoredPosition = new Vector2(10f, -10f);

            var topPill = SpikeMetaVisualFactory.CreateFramedPanel("TopTag", bg.transform, new Color(0.94f, 0.71f, 0.30f, 0.20f), SpikeMetaVisualFactory.Gold, out var topBorder, pill: true, raycastTarget: false);
            topPill.rectTransform.anchorMin = new Vector2(1f, 1f);
            topPill.rectTransform.anchorMax = new Vector2(1f, 1f);
            topPill.rectTransform.pivot = new Vector2(1f, 1f);
            topPill.rectTransform.anchoredPosition = new Vector2(-10f, -10f);
            topPill.rectTransform.sizeDelta = new Vector2(82f, 24f);
            var topTxt = SpikeMetaVisualFactory.CreateText("Txt", topPill.transform, "NEW!", 11, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleCenter);
            SpikeMetaVisualFactory.StretchFull(topTxt.rectTransform, 4f);

            var footer = SpikeMetaVisualFactory.CreateImage("Footer", bg.transform, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.04f, 0.05f, 0.07f, 0.90f));
            footer.rectTransform.anchorMin = new Vector2(0f, 0f);
            footer.rectTransform.anchorMax = new Vector2(1f, 0f);
            footer.rectTransform.offsetMin = new Vector2(2f, 2f);
            footer.rectTransform.offsetMax = new Vector2(-2f, 74f);

            var nameTxt = SpikeMetaVisualFactory.CreateText("Name", footer.transform, "H. REN #07", 14, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleCenter);
            nameTxt.rectTransform.anchorMin = new Vector2(0f, 0.52f);
            nameTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            nameTxt.rectTransform.offsetMin = new Vector2(8f, 0f);
            nameTxt.rectTransform.offsetMax = new Vector2(-8f, -4f);

            var stPill = SpikeMetaVisualFactory.CreateFramedPanel("StatusPill", footer.transform, new Color(0.94f, 0.71f, 0.30f, 0.18f), SpikeMetaVisualFactory.Gold, out var stBorder, pill: true, raycastTarget: false);
            stPill.rectTransform.anchorMin = new Vector2(0f, 0f);
            stPill.rectTransform.anchorMax = new Vector2(1f, 0f);
            stPill.rectTransform.offsetMin = new Vector2(12f, 8f);
            stPill.rectTransform.offsetMax = new Vector2(-12f, 34f);
            var stTxt = SpikeMetaVisualFactory.CreateText("StatusTxt", stPill.transform, "NEW!", 11, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleCenter);
            SpikeMetaVisualFactory.StretchFull(stTxt.rectTransform, 4f);

            var slot = new TenPullCardSlot
            {
                rootGo = bg.gameObject,
                cardBtn = btn,
                bg = bg,
                border = border,
                rarityBadge = rarity,
                topTagPill = topPill,
                topTagBorder = topBorder,
                topTagText = topTxt,
                halo = halo,
                silhouette = sil,
                nameText = nameTxt,
                statusPillBg = stPill,
                statusPillBorder = stBorder,
                statusPillText = stTxt
            };

            btn.onClick.AddListener(() =>
            {
                if (!string.IsNullOrEmpty(slot.boundCharId))
                {
                    previewCharacterId = slot.boundCharId;
                    lastRecruitedCharId = slot.boundCharId;
                    Refresh();
                }
            });

            return slot;
        }

        private void HandleRecruitClicked()
        {
            SpikeMetaDataService svc = Host.DataService;
            int cost = svc.BaseData.matchRules != null ? svc.BaseData.matchRules.gachaCostDiamonds : 1;
            if (svc.PlayerData.diamonds < cost)
            {
                SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Error);
                revealPopupRoot.gameObject.SetActive(false);
                if (tenPullPopupRoot != null) tenPullPopupRoot.gameObject.SetActive(false);
                Host.ShowResourceWarning(
                    "INSUFFICIENT DIAMONDS",
                    $"Recruiting requires {cost} Diamond (You have {svc.PlayerData.diamonds}).\nEarn +1 Diamond from First 3-Star (11-0) PvE Clears, Account Level Ups, or PvP Arena!",
                    "PLAY PvE STAGES",
                    () => Host.NavigateTo(MetaHubSceneId.PvEStageSelect));
                return;
            }

            RecruitmentOutcome outcome = svc.RecruitOne();
            if (!outcome.success || outcome.characterBase == null)
            {
                SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Error);
                Host.ShowResourceWarning("RECRUITMENT UNAVAILABLE", outcome.errorMessage ?? "Unable to recruit.");
                return;
            }

            if (tenPullPopupRoot != null) tenPullPopupRoot.gameObject.SetActive(false);
            SpikeMetaAudioController.PlaySfx(outcome.isDuplicate ? MetaUiSfxKind.GachaDuplicate : MetaUiSfxKind.GachaNew);
            lastRecruitedCharId = outcome.characterBase.id;
            previewCharacterId = outcome.characterBase.id;
            Refresh();
            ShowRevealForOutcome(outcome);
        }

        private void HandleRecruitTenClicked()
        {
            SpikeMetaDataService svc = Host.DataService;
            int tenCost = svc.GetTenPullDiamondCost();
            if (svc.PlayerData.diamonds < tenCost)
            {
                SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Error);
                if (revealPopupRoot != null) revealPopupRoot.gameObject.SetActive(false);
                if (tenPullPopupRoot != null) tenPullPopupRoot.gameObject.SetActive(false);
                Host.ShowResourceWarning(
                    "INSUFFICIENT DIAMONDS",
                    $"Cần {tenCost} Diamonds để quay 10 lượt (Hiện có: {svc.PlayerData.diamonds} ◆).\nNhận thêm Diamonds từ 3 Sao (11-0) PvE lần đầu, Lên cấp tài khoản hoặc PvP Arena!",
                    "PLAY PvE STAGES",
                    () => Host.NavigateTo(MetaHubSceneId.PvEStageSelect));
                return;
            }

            BatchRecruitmentOutcome batch = svc.RecruitTen();
            if (batch == null || !batch.success || batch.results == null || batch.results.Count == 0)
            {
                SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Error);
                Host.ShowResourceWarning("RECRUITMENT UNAVAILABLE", batch?.errorMessage ?? "Không thể quay 10 lượt.");
                return;
            }

            if (revealPopupRoot != null) revealPopupRoot.gameObject.SetActive(false);
            SpikeMetaAudioController.PlaySfx(batch.newCharactersCount > 0 ? MetaUiSfxKind.GachaNew : MetaUiSfxKind.GachaDuplicate);

            CharacterBaseData highlightChar = null;
            int bestRankOrder = int.MinValue;
            for (int i = 0; i < batch.results.Count; i++)
            {
                var r = batch.results[i];
                if (r != null && r.characterBase != null)
                {
                    int ord = svc.BaseData.GetRaritySortOrder(r.characterBase.rarity) + (!r.isDuplicate ? 100 : 0);
                    if (ord > bestRankOrder)
                    {
                        bestRankOrder = ord;
                        highlightChar = r.characterBase;
                    }
                }
            }
            if (highlightChar != null)
            {
                lastRecruitedCharId = highlightChar.id;
                previewCharacterId = highlightChar.id;
            }

            Refresh();
            ShowTenPullRevealForBatch(batch);
        }

        private void ShowTenPullRevealForBatch(BatchRecruitmentOutcome batch)
        {
            BaseDataRoot baseData = Host.DataService.BaseData;
            tenPullPopupRoot.gameObject.SetActive(true);
            tenPullPopupRoot.SetAsLastSibling();
            if (tenPullModalAnimator != null) tenPullModalAnimator.PlayEntrance();

            bool hasNew = batch.newCharactersCount > 0;
            tenPullMainBorder.color = hasNew ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.HairlineStrong;
            tenPullNewSummaryText.text = $"NEW: {batch.newCharactersCount} ATHLETES";
            tenPullStoneSummaryText.text = $"STONES: +{batch.duplicateStonesCount}";

            bool hasOverflow = batch.overflowGoldTotal > 0 || batch.overflowExpTotal > 0;
            tenPullOverflowPillBg.gameObject.SetActive(hasOverflow);
            if (hasOverflow)
            {
                tenPullOverflowSummaryText.text = $"MAX +5: +{batch.overflowGoldTotal}G / +{batch.overflowExpTotal}EXP";
            }

            int resultCount = batch.results != null ? batch.results.Count : 0;
            for (int i = 0; i < tenPullSlots.Length; i++)
            {
                TenPullCardSlot slot = tenPullSlots[i];
                if (i >= resultCount || batch.results[i] == null || batch.results[i].characterBase == null)
                {
                    slot.rootGo.SetActive(false);
                    slot.boundCharId = null;
                    continue;
                }

                slot.rootGo.SetActive(true);
                RecruitmentOutcome item = batch.results[i];
                CharacterBaseData cb = item.characterBase;
                slot.boundCharId = cb.id;

                Color rCol = SpikeMetaVisualFactory.ResolveRarityColor(baseData, cb.rarity);
                bool highTier = !string.IsNullOrEmpty(cb.rarity) && cb.rarity.StartsWith("S", StringComparison.OrdinalIgnoreCase);
                bool goldenHighlight = !item.isDuplicate || highTier;

                slot.rarityBadge.Bind(baseData, cb.rarity);
                slot.silhouette.sprite = SpikeMetaVisualFactory.GetCharacterPoseSprite(cb.spritePose);
                slot.nameText.text = $"{cb.name}  <color=#8A919B>#{cb.jerseyNumber:00}</color>";
                slot.halo.color = goldenHighlight ? SpikeMetaVisualFactory.GoldRevealHalo : new Color(rCol.r, rCol.g, rCol.b, 0.35f);
                slot.bg.color = !item.isDuplicate ? new Color(0.14f, 0.12f, 0.06f, 0.94f) : SpikeMetaVisualFactory.PanelCharcoal;
                slot.border.color = goldenHighlight ? SpikeMetaVisualFactory.Gold : new Color(rCol.r, rCol.g, rCol.b, 0.55f);

                if (!item.isDuplicate)
                {
                    slot.topTagPill.color = new Color(0.94f, 0.71f, 0.30f, 0.22f);
                    slot.topTagBorder.color = SpikeMetaVisualFactory.Gold;
                    slot.topTagText.color = SpikeMetaVisualFactory.Gold;
                    slot.topTagText.text = "NEW!";

                    slot.statusPillBg.color = new Color(0.94f, 0.71f, 0.30f, 0.18f);
                    slot.statusPillBorder.color = SpikeMetaVisualFactory.Gold;
                    slot.statusPillText.color = SpikeMetaVisualFactory.Gold;
                    slot.statusPillText.text = "NEW ATHLETE";
                }
                else if (item.overflowConverted)
                {
                    slot.topTagPill.color = new Color(0.08f, 0.28f, 0.20f, 0.32f);
                    slot.topTagBorder.color = SpikeMetaVisualFactory.Emerald;
                    slot.topTagText.color = SpikeMetaVisualFactory.Emerald;
                    slot.topTagText.text = "MAX +5";

                    slot.statusPillBg.color = new Color(0.08f, 0.28f, 0.20f, 0.24f);
                    slot.statusPillBorder.color = SpikeMetaVisualFactory.Emerald;
                    slot.statusPillText.color = SpikeMetaVisualFactory.Emerald;
                    slot.statusPillText.text = $"+{item.overflowGoldAwarded}G / +{item.overflowExpAwarded}EXP";
                }
                else
                {
                    slot.topTagPill.color = new Color(0.08f, 0.10f, 0.14f, 0.86f);
                    slot.topTagBorder.color = SpikeMetaVisualFactory.HairlineSoft;
                    slot.topTagText.color = SpikeMetaVisualFactory.TextSecondary;
                    slot.topTagText.text = "STONE";

                    slot.statusPillBg.color = new Color(0.08f, 0.22f, 0.32f, 0.32f);
                    slot.statusPillBorder.color = SpikeMetaVisualFactory.Cyan;
                    slot.statusPillText.color = SpikeMetaVisualFactory.Cyan;
                    slot.statusPillText.text = $"+{Mathf.Max(1, item.materialAwarded)} {item.materialKey}";
                }
            }

            if (batch.aggregatedStones != null && batch.aggregatedStones.Count > 0)
            {
                var parts = new List<string>(batch.aggregatedStones.Count);
                for (int i = 0; i < batch.aggregatedStones.Count; i++)
                {
                    BreakthroughMaterialEntry st = batch.aggregatedStones[i];
                    if (st == null || st.count <= 0) continue;
                    parts.Add($"<color=#67B7E8>[{st.materialKey} ×{st.count}]</color>");
                }
                tenPullAggregatedStonesText.text = parts.Count > 0
                    ? "STONES EARNED:   " + string.Join("   ", parts)
                    : "STONES EARNED:   0";
            }
            else if (hasOverflow)
            {
                tenPullAggregatedStonesText.text =
                    $"OVERFLOW CONVERTED: <color=#F0B64C>+{batch.overflowGoldTotal} GOLD</color> & <color=#63D297>+{batch.overflowExpTotal} EXP</color>";
            }
            else
            {
                tenPullAggregatedStonesText.text = "STONES EARNED:   0  <color=#F0B64C>(ALL NEW ATHLETES!)</color>";
            }

            int tenCost = Host.DataService.GetTenPullDiamondCost();
            bool canPullTenAgain = batch.remainingDiamonds >= tenCost;
            tenPullAgainBg.color = canPullTenAgain ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.CrimsonDisabledSurface;
            tenPullAgainBorder.color = canPullTenAgain ? SpikeMetaVisualFactory.GoldBright : SpikeMetaVisualFactory.Crimson;
            tenPullAgainLabel.color = canPullTenAgain ? SpikeMetaVisualFactory.TicketInk : Color.white;
            tenPullAgainLabel.text = canPullTenAgain
                ? $"SCOUT ×10  [◆ {tenCost}]"
                : $"NEED {tenCost} ◆";
        }

        private void ShowRevealForOutcome(RecruitmentOutcome outcome)
        {
            BaseDataRoot baseData = Host.DataService.BaseData;
            CharacterBaseData cb = outcome.characterBase;

            revealPopupRoot.gameObject.SetActive(true);
            if (revealModalAnimator != null) revealModalAnimator.PlayEntrance();
            revealRig.Bind(cb.spritePose, $"{cb.rarity}-RANK", warmLighting: !outcome.isDuplicate, mirrorX: false);
            if (!outcome.isDuplicate)
            {
                revealRig.RadialHalo.color = SpikeMetaVisualFactory.GoldRevealHalo;
            }

            revealRarityBadge.Bind(baseData, cb.rarity);
            revealNameText.text = $"{cb.name}  <color=#8A919B>#{cb.jerseyNumber:00}</color>";

            if (!outcome.isDuplicate)
            {
                int revealPool = Host.DataService.GetMaxUpgradePointPool(cb);
                int revealCap = Host.DataService.GetPerStatPointCap(cb);
                revealHeaderText.text = "NEW ATHLETE!";
                revealHeaderText.color = SpikeMetaVisualFactory.Gold;
                revealHeaderBorder.color = SpikeMetaVisualFactory.Gold;
                revealOutcomeBorder.color = SpikeMetaVisualFactory.Gold;
                revealOutcomeTitleText.text = $"ADDED TO ROSTER (LV.1)  •  POOL +{revealPool}  •  CAP {revealCap}";
                revealOutcomeTitleText.color = SpikeMetaVisualFactory.Gold;
                revealOutcomeDetailText.text =
                    $"POSITION: {cb.position}   •   RARITY: {cb.rarity}\n" +
                    $"ATK {cb.baseAttack}    DEF {cb.baseDefense}    SPD {cb.baseSpeed}    JMP {cb.baseJump}\n" +
                    $"<color=#8A919B>Ready to Equip & Upgrade (+10/-10) in Player Management!</color>";
            }
            else if (outcome.overflowConverted)
            {
                revealHeaderText.text = "MAX +5 OVERFLOW";
                revealHeaderText.color = SpikeMetaVisualFactory.Emerald;
                revealHeaderBorder.color = SpikeMetaVisualFactory.Emerald;
                revealOutcomeBorder.color = SpikeMetaVisualFactory.Emerald;
                revealOutcomeTitleText.text = $"ALL [{outcome.materialKey}] ATHLETES AT +5!";
                revealOutcomeTitleText.color = SpikeMetaVisualFactory.Emerald;
                revealOutcomeDetailText.text =
                    $"Converted duplicate into training resources:\n" +
                    $"<color=#F0B64C>+{outcome.overflowGoldAwarded} GOLD</color>   &   <color=#63D297>+{outcome.overflowExpAwarded} EXP</color>";
            }
            else
            {
                revealHeaderText.text = "DUPLICATE STONE";
                revealHeaderText.color = SpikeMetaVisualFactory.Cyan;
                revealHeaderBorder.color = SpikeMetaVisualFactory.Cyan;
                revealOutcomeBorder.color = SpikeMetaVisualFactory.Cyan;
                revealOutcomeTitleText.text = $"+{outcome.materialAwarded} [{outcome.materialKey}] BREAKTHROUGH STONE";
                revealOutcomeTitleText.color = SpikeMetaVisualFactory.Cyan;
                revealOutcomeDetailText.text =
                    $"Shared Stone for ALL <b>{outcome.materialKey}</b> athletes (Owned: <color=#F0B64C>{outcome.newMaterialCount}</color>).\n" +
                    $"<color=#8A919B>Use for +1..+5 Breakthrough or fuse 3 → 1 higher-tier stone (100%) in Vault!</color>";
            }

            int pullCost = baseData.matchRules != null ? baseData.matchRules.gachaCostDiamonds : 1;
            bool canPullAgain = outcome.remainingDiamonds >= pullCost;
            revealAgainBtn.interactable = canPullAgain;
            revealAgainLabel.text = canPullAgain ? $"SCOUT ×1 ({pullCost}◆)" : "0 DIAMONDS";
        }

        private void EnsureDropRatesAndPoolBuilt(SpikeMetaDataService svc)
        {
            BaseDataRoot baseData = svc.BaseData;
            if (!dropRatesPopulated && baseData.rarityConfigs != null)
            {
                dropRatesPopulated = true;
                for (int i = baseData.rarityConfigs.Count - 1; i >= 0; i--)
                {
                    RarityTierConfig rc = baseData.rarityConfigs[i];
                    if (rc == null) continue;
                    Color rcColor = SpikeMetaVisualFactory.ResolveRarityColor(baseData, rc.rarity);

                    var row = SpikeMetaVisualFactory.CreateFramedPanel($"Rate_{rc.rarity}", dropRatesContent, SpikeMetaVisualFactory.PanelCharcoalLight, new Color(rcColor.r, rcColor.g, rcColor.b, 0.28f), out _, raycastTarget: false);
                    row.rectTransform.sizeDelta = new Vector2(0f, 36f);
                    var le = row.gameObject.AddComponent<LayoutElement>();
                    le.preferredHeight = 36f;

                    var tierTxt = SpikeMetaVisualFactory.CreateText("Tier", row.transform, $"{rc.rarity}", 14, FontStyle.Bold, rcColor, TextAnchor.MiddleLeft);
                    tierTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
                    tierTxt.rectTransform.anchorMax = new Vector2(0.24f, 1f);
                    tierTxt.rectTransform.offsetMin = new Vector2(12f, 0f);
                    tierTxt.rectTransform.offsetMax = Vector2.zero;

                    var capTxt = SpikeMetaVisualFactory.CreateText("Cap", row.transform, $"Pool +{rc.maxUpgradePointPool} · Cap {rc.statCap}", 11, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.MiddleCenter);
                    capTxt.rectTransform.anchorMin = new Vector2(0.22f, 0f);
                    capTxt.rectTransform.anchorMax = new Vector2(0.76f, 1f);
                    capTxt.rectTransform.offsetMin = Vector2.zero;
                    capTxt.rectTransform.offsetMax = Vector2.zero;

                    string pctFormatted = rc.gachaWeightPercent < 0.1f
                        ? $"{rc.gachaWeightPercent:0.###}%"
                        : $"{rc.gachaWeightPercent:0.0}%";
                    var pctTxt = SpikeMetaVisualFactory.CreateText("Pct", row.transform, pctFormatted, 14, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleRight);
                    pctTxt.rectTransform.anchorMin = new Vector2(0.76f, 0f);
                    pctTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
                    pctTxt.rectTransform.offsetMin = Vector2.zero;
                    pctTxt.rectTransform.offsetMax = new Vector2(-12f, 0f);
                }
            }

            if (poolChipRefs.Count == 0 && baseData.characters != null)
            {
                var sorted = new List<CharacterBaseData>(baseData.characters);
                sorted.Sort((a, b) => baseData.GetRaritySortOrder(b.rarity).CompareTo(baseData.GetRaritySortOrder(a.rarity)));

                for (int i = 0; i < sorted.Count; i++)
                {
                    CharacterBaseData c = sorted[i];
                    Color rCol = SpikeMetaVisualFactory.ResolveRarityColor(baseData, c.rarity);
                    var btn = SpikeMetaVisualFactory.CreateStyledButton(
                        $"Pool_{c.id}",
                        poolStripContent,
                        string.Empty,
                        SpikeMetaVisualFactory.PanelCharcoalDeep,
                        new Color(rCol.r, rCol.g, rCol.b, 0.45f),
                        Color.white,
                        12,
                        out var bg,
                        out var border,
                        out var empty);
                    empty.gameObject.SetActive(false);
                    NightTicketButtonFX.Attach(btn, NightButtonEffectKind.CornerReticle, rCol);

                    var rTxt = SpikeMetaVisualFactory.CreateText("Rarity", bg.transform, c.rarity, 14, FontStyle.Bold, rCol, TextAnchor.UpperLeft);
                    rTxt.rectTransform.anchorMin = new Vector2(0f, 0.62f);
                    rTxt.rectTransform.anchorMax = new Vector2(0.45f, 1f);
                    rTxt.rectTransform.offsetMin = new Vector2(10f, 0f);
                    rTxt.rectTransform.offsetMax = new Vector2(0f, -6f);

                    var ownTxt = SpikeMetaVisualFactory.CreateText("Owned", bg.transform, "LOCKED", 10, FontStyle.Bold, SpikeMetaVisualFactory.TextMuted, TextAnchor.UpperRight);
                    ownTxt.rectTransform.anchorMin = new Vector2(0.45f, 0.62f);
                    ownTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
                    ownTxt.rectTransform.offsetMin = Vector2.zero;
                    ownTxt.rectTransform.offsetMax = new Vector2(-10f, -8f);

                    var nameTxt = SpikeMetaVisualFactory.CreateText("Name", bg.transform, $"{c.name} #{c.jerseyNumber:00}\n<color=#8A919B>OVR {c.BaseOverall}</color>", 12, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.LowerLeft, wrap: true);
                    nameTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
                    nameTxt.rectTransform.anchorMax = new Vector2(1f, 0.64f);
                    nameTxt.rectTransform.offsetMin = new Vector2(10f, 6f);
                    nameTxt.rectTransform.offsetMax = new Vector2(-10f, 0f);

                    string capturedId = c.id;
                    btn.onClick.AddListener(() =>
                    {
                        previewCharacterId = capturedId;
                        Refresh();
                    });

                    poolChipRefs.Add((c.id, bg, border, ownTxt));
                }

                SpikeMetaAudioController.BindAllChildButtons(poolStripContent, MetaUiSfxKind.Tap);
            }
        }

        private static CharacterBaseData ResolveDefaultFeaturedCharacter(BaseDataRoot baseData)
        {
            if (baseData == null) return null;
            CharacterBaseData primary = baseData.GetCharacter(FeaturedPrimaryAceId) ?? baseData.GetCharacter(FeaturedFallbackAceId);
            if (primary != null) return primary;

            if (baseData.characters != null)
            {
                for (int i = 0; i < baseData.characters.Count; i++)
                {
                    CharacterBaseData c = baseData.characters[i];
                    if (c != null && string.Equals(c.rarity, "S", StringComparison.OrdinalIgnoreCase))
                        return c;
                }
                if (baseData.characters.Count > 0)
                    return baseData.characters[0];
            }
            return null;
        }

        public override void Refresh()
        {
            SpikeMetaDataService svc = Host.DataService;
            BaseDataRoot baseData = svc.BaseData;
            PlayerSaveData save = svc.PlayerData;
            topHudBar.Refresh(svc);
            EnsureDropRatesAndPoolBuilt(svc);

            dropRatesViewRoot.SetActive(!showPoolTab);
            poolGridViewRoot.SetActive(showPoolTab);
            tabOddsBorder.color = !showPoolTab ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.HairlineSoft;
            tabOddsLabel.color = !showPoolTab ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.TextSecondary;
            tabPoolBorder.color = showPoolTab ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.HairlineSoft;
            tabPoolLabel.color = showPoolTab ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.TextSecondary;
            tabPoolLabel.text = $"POOL ({(baseData.characters != null ? baseData.characters.Count : 18)})";

            CharacterBaseData featured = (!string.IsNullOrEmpty(previewCharacterId) ? baseData.GetCharacter(previewCharacterId) : null)
                ?? ResolveDefaultFeaturedCharacter(baseData);

            if (featured != null)
            {
                previewCharacterId = featured.id;
                int poolPts = svc.GetMaxUpgradePointPool(featured);
                int cap = svc.GetPerStatPointCap(featured);
                Color rarityCol = SpikeMetaVisualFactory.ResolveRarityColor(baseData, featured.rarity);

                featuredRig.Bind(featured.spritePose, $"{featured.rarity}-RANK", warmLighting: true, mirrorX: false);
                featuredRarityBadge.Bind(baseData, featured.rarity);
                featuredNameText.text = $"{featured.name}  <color=#8A919B>#{featured.jerseyNumber:00}</color>";
                featuredSubText.text = $"{featured.position}   •   [{featured.MaterialKey}]   •   CAP {cap}   •   <color=#F0B64C>BASE OVR {featured.BaseOverall}</color>";

                OwnedCharacterData ownFeat = svc.GetOwnedCharacter(featured.id);
                int spentFeat = ownFeat != null ? ownFeat.SpentUpgradePoints : 0;
                featuredPoolRing.BindPool(spentFeat, poolPts, rarityCol);

                featAtkBar.Bind(featured.baseAttack, cap, 0, null, 200);
                featDefBar.Bind(featured.baseDefense, cap, 0, null, 200);
                featSpdBar.Bind(featured.baseSpeed, cap, 0, null, 200);
                featJmpBar.Bind(featured.baseJump, cap, 0, null, 200);
            }

            for (int i = 0; i < poolChipRefs.Count; i++)
            {
                var item = poolChipRefs[i];
                OwnedCharacterData own = svc.GetOwnedCharacter(item.charId);
                bool isSel = featured != null && string.Equals(item.charId, featured.id, StringComparison.Ordinal);
                item.ownedTag.text = own != null ? (own.breakthroughTier > 0 ? $"OWN +{own.breakthroughTier}" : "OWNED") : "LOCKED";
                item.ownedTag.color = own != null ? SpikeMetaVisualFactory.Emerald : SpikeMetaVisualFactory.TextMuted;
                item.bg.color = isSel ? new Color(0.15f, 0.12f, 0.06f, 0.94f) : SpikeMetaVisualFactory.PanelCharcoalDeep;
            }

            if (duplicateRuleStoneCountText != null)
            {
                int stones = InventoryBagView.CountTotalOwnedStones(svc);
                duplicateRuleStoneCountText.text = $"MỞ KHO ĐÁ & GHÉP ĐÁ ({stones}) ›";
            }

            int cost = baseData.matchRules != null ? baseData.matchRules.gachaCostDiamonds : 1;
            int tenCost = svc.GetTenPullDiamondCost();
            costAvailabilityText.text = $"1×: {cost} ◆   •   10×: {tenCost} ◆   •   WALLET: <color=#F0B64C>{save.diamonds} ◆</color>";

            bool canPullOne = save.diamonds >= cost;
            recruitBtnBg.color = canPullOne ? SpikeMetaVisualFactory.PanelCharcoal : SpikeMetaVisualFactory.CrimsonDisabledSurface;
            recruitBtnBorder.color = canPullOne ? SpikeMetaVisualFactory.Cyan : SpikeMetaVisualFactory.Crimson;
            recruitBtnLabel.text = canPullOne ? $"SCOUT ×1   [◆ {cost}]" : $"SCOUT ×1   [NEED {cost} ◆]";

            bool canPullTen = save.diamonds >= tenCost;
            recruitTenBtnBg.color = canPullTen ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.CrimsonDisabledSurface;
            recruitTenBtnBorder.color = canPullTen ? SpikeMetaVisualFactory.GoldBright : SpikeMetaVisualFactory.Crimson;
            recruitTenBtnLabel.color = canPullTen ? SpikeMetaVisualFactory.TicketInk : Color.white;
            recruitTenBtnLabel.text = canPullTen ? $"SCOUT ×10   [◆ {tenCost}]" : $"SCOUT ×10   [NEED {tenCost} ◆]";
        }
    }

    // =========================================================================
    // SCENE 05 — PLAYER MANAGEMENT (Night Ticket Option B, 1v1 Scope,
    //            Tier-Colored Circular Upgrade Pool Ring w/ MAX, Neutral Gray
    //            Fitted Stat Bars + Inline -10/+10 Upgrade & Breakthrough)
    // =========================================================================
    public sealed class PlayerManagementView : MetaSceneViewBase
    {
        public override MetaHubSceneId SceneId => MetaHubSceneId.PlayerManagement;

        private sealed class RosterCardRefs
        {
            public string charId;
            public GameObject rootGo;
            public NightTicketButtonFX fx;
            public Image bg;
            public Image border;
            public RarityBadgeWidget rarity;
            public Image btPill;
            public Text btText;
            public Image silhouette;
            public Image lockIcon;
            public Text nameText;
            public Text statusText;
        }

        private sealed class InlineStatRowRefs
        {
            public StatBarRowWidget bar;
            public GameObject stepperGroup;
            public Button minusBtn;
            public Image minusBg;
            public Text minusLbl;
            public Button plusBtn;
            public Image plusBg;
            public Text plusLbl;
        }

        private const int StatBarScaleMax = SpikeMetaDataService.GlobalMaxUpgradeAttributeCap;

        private MetaTopHudBar topHudBar;
        private CharacterStageRig showcaseRig;
        private bool filterOwnedOnly;
        private bool sortAscending;

        // Inline +10/-10 state
        private string boundInlineCharId;
        private int pendingAtkSteps;
        private int pendingDefSteps;
        private int pendingSpdSteps;
        private int pendingJmpSteps;

        // Elevated Mobile-Readable 3D Top Sub-Plaques
        private Text sharedStonesPlaqueText;
        private Text ownedCountPlaqueText;
        private Text sortPlaqueText;
        private Image filterAllBtnBg;
        private Image filterAllBtnBorder;
        private Text filterAllBtnText;
        private Image filterOwnedBtnBg;
        private Image filterOwnedBtnBorder;
        private Text filterOwnedBtnText;

        // Left Bio & Breakthrough Column
        private RarityBadgeWidget selRarityBadge;
        private Text selRoleTagText;
        private Image selStatePill;
        private Text selStateText;
        private Text selNameText;
        private Text selOvrLvText;
        private Text selTraitBodyText;
        private readonly Image[] btPips = new Image[5];
        private Text sharedMatText;
        private Button inlineBtButton;
        private Image inlineBtBg;
        private Image inlineBtBorder;
        private Text inlineBtLabel;

        // Right Stat & Inline Upgrade Column
        private Text rightAthleteTitleText;
        private Text rightPoolStatusText;
        private CircularPoolRingWidget upgradePoolRing;
        private readonly InlineStatRowRefs[] inlineStatRows = new InlineStatRowRefs[4];
        private Text inlineCostSummaryText;
        private Button resetInlineStepsBtn;

        private Button equipButton;
        private Image equipBtnBg;
        private Image equipBtnBorder;
        private Text equipBtnLabel;
        private Button upgradeButton;
        private Image upgradeBtnBg;
        private Image upgradeBtnBorder;
        private Text upgradeBtnLabel;

        // Bottom Horizontal Deck + Right Roster Summary Fill (zero empty corner)
        private RectTransform deckScrollContent;
        private readonly List<RosterCardRefs> rosterCards = new List<RosterCardRefs>();
        private Text squadMasterySummaryText;

        // Breakthrough Bonus Flash Modal
        private RectTransform btPopupRoot;
        private MetaModalEntranceAnimator btPopupAnimator;
        private Text btPopupTitle;
        private Text btPopupBody;

        protected override void BuildLayout(RectTransform fullBleed, RectTransform safe)
        {
            var gymBg = SpikeMetaVisualFactory.CreateImage("GymBg", fullBleed, SpikeMetaVisualFactory.GetArenaSprite("Gym"), new Color(0.70f, 0.73f, 0.79f, 1f));
            SpikeMetaVisualFactory.StretchFull(gymBg.rectTransform);
            var wash = SpikeMetaVisualFactory.CreateImage("ObsidianWash", fullBleed, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.045f, 0.052f, 0.068f, 0.66f));
            SpikeMetaVisualFactory.StretchFull(wash.rectTransform);
            var vignette = SpikeMetaVisualFactory.CreateImage("Vignette", fullBleed, SpikeMetaVisualFactory.GetEdgeVignetteSprite(), Color.white);
            SpikeMetaVisualFactory.StretchFull(vignette.rectTransform);

            // Open Center Athlete Stage directly on unified dark court floor
            showcaseRig = new CharacterStageRig(
                fullBleed,
                "ShowcaseRig",
                new Vector2(0.43f, 0f),
                new Vector2(0f, 240f),
                new Vector2(520f, 650f),
                warmLighting: true,
                showCourtTape: true,
                watermarkFontSize: 162);

            topHudBar = new MetaTopHudBar(
                safe,
                Host,
                "PLAYER MANAGEMENT",
                showBackButton: true,
                customBackAction: () => Host.NavigateTo(MetaHubSceneId.MainMenu),
                showStoneBagButton: true);

            // -----------------------------------------------------------------
            // ELEVATED 3D SUB-HEADER BAR (0.855 .. 0.915 — Bold & Mobile-Legible!)
            // Shared Stones | XX/18 Owned | ALL / OWNED | Sorted: Rarity S -> D-
            // -----------------------------------------------------------------
            var subStrip = SpikeMetaVisualFactory.CreateRect("Roster3DSubHeader", safe, new Vector2(0f, 0.852f), new Vector2(1f, 0.916f), Vector2.zero, Vector2.zero);

            // 1. Shared Stones 3D Plaque Button
            var stonesBtn = SpikeMetaVisualFactory.CreateStyledButton(
                "SharedStonesPlaqueBtn",
                subStrip,
                "Shared Stones: 0 ›",
                SpikeMetaVisualFactory.PanelCharcoalDeep,
                SpikeMetaVisualFactory.HairlineStrong,
                SpikeMetaVisualFactory.TextPrimary,
                15,
                out var stBg,
                out _,
                out sharedStonesPlaqueText);
            stBg.rectTransform.anchorMin = new Vector2(0f, 0.08f);
            stBg.rectTransform.anchorMax = new Vector2(0.26f, 0.92f);
            stBg.rectTransform.offsetMin = Vector2.zero;
            stBg.rectTransform.offsetMax = Vector2.zero;
            NightTicketButtonFX.Attach(stonesBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Cyan);
            stonesBtn.onClick.AddListener(() => Host.NavigateTo(MetaHubSceneId.InventoryBag));

            // 2. XX / 18 Owned 3D Plaque
            var ownedPlaque = SpikeMetaVisualFactory.CreateFramedPanel(
                "OwnedCountPlaque",
                subStrip,
                SpikeMetaVisualFactory.PanelCharcoalDeep,
                new Color(0.39f, 0.82f, 0.59f, 0.45f),
                out _,
                raycastTarget: false);
            ownedPlaque.rectTransform.anchorMin = new Vector2(0.27f, 0.08f);
            ownedPlaque.rectTransform.anchorMax = new Vector2(0.46f, 0.92f);
            ownedPlaque.rectTransform.offsetMin = Vector2.zero;
            ownedPlaque.rectTransform.offsetMax = Vector2.zero;
            var ownedLip = SpikeMetaVisualFactory.CreateImage("Lip", ownedPlaque.transform, SpikeMetaVisualFactory.GetWhiteSprite(), SpikeMetaVisualFactory.KeycapDarkLip);
            ownedLip.rectTransform.anchorMin = new Vector2(0f, 0f);
            ownedLip.rectTransform.anchorMax = new Vector2(1f, 0f);
            ownedLip.rectTransform.offsetMin = new Vector2(1f, 0f);
            ownedLip.rectTransform.offsetMax = new Vector2(-1f, 2.5f);
            ownedCountPlaqueText = SpikeMetaVisualFactory.CreateText("OwnedTxt", ownedPlaque.transform, "02 / 18 Owned", 16, FontStyle.Bold, SpikeMetaVisualFactory.Emerald, TextAnchor.MiddleCenter);
            SpikeMetaVisualFactory.StretchFull(ownedCountPlaqueText.rectTransform, 6f);

            // 3. Filter Chips: ALL | OWNED
            var fAllBtn = SpikeMetaVisualFactory.CreateStyledButton(
                "FilterAllRosterBtn",
                subStrip,
                "ALL",
                SpikeMetaVisualFactory.PanelCharcoalDeep,
                SpikeMetaVisualFactory.Gold,
                SpikeMetaVisualFactory.Gold,
                14,
                out filterAllBtnBg,
                out filterAllBtnBorder,
                out filterAllBtnText);
            filterAllBtnBg.rectTransform.anchorMin = new Vector2(0.56f, 0.08f);
            filterAllBtnBg.rectTransform.anchorMax = new Vector2(0.65f, 0.92f);
            filterAllBtnBg.rectTransform.offsetMin = Vector2.zero;
            filterAllBtnBg.rectTransform.offsetMax = Vector2.zero;
            NightTicketButtonFX.Attach(fAllBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);
            fAllBtn.onClick.AddListener(() => { filterOwnedOnly = false; Refresh(); });

            var fOwnBtn = SpikeMetaVisualFactory.CreateStyledButton(
                "FilterOwnedRosterBtn",
                subStrip,
                "OWNED",
                SpikeMetaVisualFactory.PanelCharcoalDeep,
                SpikeMetaVisualFactory.HairlineSoft,
                SpikeMetaVisualFactory.TextSecondary,
                14,
                out filterOwnedBtnBg,
                out filterOwnedBtnBorder,
                out filterOwnedBtnText);
            filterOwnedBtnBg.rectTransform.anchorMin = new Vector2(0.66f, 0.08f);
            filterOwnedBtnBg.rectTransform.anchorMax = new Vector2(0.76f, 0.92f);
            filterOwnedBtnBg.rectTransform.offsetMin = Vector2.zero;
            filterOwnedBtnBg.rectTransform.offsetMax = Vector2.zero;
            NightTicketButtonFX.Attach(fOwnBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Emerald);
            fOwnBtn.onClick.AddListener(() => { filterOwnedOnly = true; Refresh(); });

            // 4. Sorted: Rarity S -> D- 3D Interactive Plaque
            var sortBtn = SpikeMetaVisualFactory.CreateStyledButton(
                "SortRarityBtn",
                subStrip,
                "Sorted: Rarity S → D-",
                SpikeMetaVisualFactory.PanelCharcoalDeep,
                SpikeMetaVisualFactory.HairlineStrong,
                SpikeMetaVisualFactory.TextPrimary,
                15,
                out var sortBg,
                out _,
                out sortPlaqueText);
            sortBg.rectTransform.anchorMin = new Vector2(0.77f, 0.08f);
            sortBg.rectTransform.anchorMax = new Vector2(1f, 0.92f);
            sortBg.rectTransform.offsetMin = Vector2.zero;
            sortBg.rectTransform.offsetMax = Vector2.zero;
            NightTicketButtonFX.Attach(sortBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);
            sortBtn.onClick.AddListener(() =>
            {
                sortAscending = !sortAscending;
                RebuildDeckOrder(Host.DataService);
                Refresh();
            });

            // -----------------------------------------------------------------
            // LEFT COLUMN (0.00 .. 0.295, 0.285 .. 0.84): BIO & BREAKTHROUGH OVERLAY
            // -----------------------------------------------------------------
            var leftBio = SpikeMetaVisualFactory.CreateFramedPanel(
                "LeftBioOverlay",
                safe,
                SpikeMetaVisualFactory.PanelShowcase68,
                SpikeMetaVisualFactory.HairlineSoft,
                out _);
            leftBio.rectTransform.anchorMin = new Vector2(0f, 0.285f);
            leftBio.rectTransform.anchorMax = new Vector2(0.295f, 0.840f);
            leftBio.rectTransform.offsetMin = Vector2.zero;
            leftBio.rectTransform.offsetMax = Vector2.zero;

            selRarityBadge = new RarityBadgeWidget(leftBio.transform, "SelRarity", new Vector2(50f, 32f), 16);
            selRarityBadge.Background.rectTransform.anchorMin = new Vector2(0f, 1f);
            selRarityBadge.Background.rectTransform.anchorMax = new Vector2(0f, 1f);
            selRarityBadge.Background.rectTransform.pivot = new Vector2(0f, 1f);
            selRarityBadge.Background.rectTransform.anchoredPosition = new Vector2(18f, -16f);

            selRoleTagText = SpikeMetaVisualFactory.CreateText("RoleTag", leftBio.transform, "WING SPIKER (WS)", 13, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleLeft);
            selRoleTagText.rectTransform.anchorMin = new Vector2(0f, 0.88f);
            selRoleTagText.rectTransform.anchorMax = new Vector2(0.68f, 0.97f);
            selRoleTagText.rectTransform.offsetMin = new Vector2(78f, 0f);
            selRoleTagText.rectTransform.offsetMax = Vector2.zero;

            selStatePill = SpikeMetaVisualFactory.CreateFramedPanel("SelState", leftBio.transform, new Color(0.08f, 0.24f, 0.18f, 0.45f), SpikeMetaVisualFactory.Emerald, out _, pill: true, raycastTarget: false);
            selStatePill.rectTransform.anchorMin = new Vector2(1f, 1f);
            selStatePill.rectTransform.anchorMax = new Vector2(1f, 1f);
            selStatePill.rectTransform.pivot = new Vector2(1f, 1f);
            selStatePill.rectTransform.anchoredPosition = new Vector2(-16f, -16f);
            selStatePill.rectTransform.sizeDelta = new Vector2(104f, 28f);
            selStateText = SpikeMetaVisualFactory.CreateText("Txt", selStatePill.transform, "EQUIPPED", 11, FontStyle.Bold, SpikeMetaVisualFactory.Emerald, TextAnchor.MiddleCenter);
            SpikeMetaVisualFactory.StretchFull(selStateText.rectTransform, 3f);

            selNameText = SpikeMetaVisualFactory.CreateText("SelName", leftBio.transform, "K. TANAKA #07", 26, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleLeft);
            selNameText.rectTransform.anchorMin = new Vector2(0f, 0.74f);
            selNameText.rectTransform.anchorMax = new Vector2(1f, 0.87f);
            selNameText.rectTransform.offsetMin = new Vector2(18f, 0f);
            selNameText.rectTransform.offsetMax = new Vector2(-18f, 0f);

            selOvrLvText = SpikeMetaVisualFactory.CreateText("SelOvrLv", leftBio.transform, "LV.1   •   OVR 128", 14, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.MiddleLeft);
            selOvrLvText.rectTransform.anchorMin = new Vector2(0f, 0.64f);
            selOvrLvText.rectTransform.anchorMax = new Vector2(1f, 0.74f);
            selOvrLvText.rectTransform.offsetMin = new Vector2(18f, 0f);
            selOvrLvText.rectTransform.offsetMax = new Vector2(-18f, 0f);

            selTraitBodyText = SpikeMetaVisualFactory.CreateText(
                "RoleTrait",
                leftBio.transform,
                "1v1 Court Ace • Jump 80% Strike Gate\nCapable of 2-Phase Hold-Bump Attack Serve & Slow-Mo Spike.",
                12,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TextMuted,
                TextAnchor.UpperLeft,
                wrap: true);
            selTraitBodyText.lineSpacing = 1.25f;
            selTraitBodyText.rectTransform.anchorMin = new Vector2(0f, 0.44f);
            selTraitBodyText.rectTransform.anchorMax = new Vector2(1f, 0.63f);
            selTraitBodyText.rectTransform.offsetMin = new Vector2(18f, 0f);
            selTraitBodyText.rectTransform.offsetMax = new Vector2(-18f, 0f);

            // Integrated Breakthrough Sub-Overlay inside Left Bio
            var btCard = SpikeMetaVisualFactory.CreateFramedPanel("BreakthroughSubPanel", leftBio.transform, SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.HairlineSoft, out _, raycastTarget: false);
            btCard.rectTransform.anchorMin = new Vector2(0.04f, 0.04f);
            btCard.rectTransform.anchorMax = new Vector2(0.96f, 0.42f);
            btCard.rectTransform.offsetMin = Vector2.zero;
            btCard.rectTransform.offsetMax = Vector2.zero;

            var btHdr = SpikeMetaVisualFactory.CreateText("BtHdr", btCard.transform, "LIMIT BREAKTHROUGH", 12, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.MiddleLeft);
            btHdr.rectTransform.anchorMin = new Vector2(0f, 0.74f);
            btHdr.rectTransform.anchorMax = new Vector2(0.58f, 0.95f);
            btHdr.rectTransform.offsetMin = new Vector2(14f, 0f);
            btHdr.rectTransform.offsetMax = Vector2.zero;

            for (int p = 0; p < 5; p++)
            {
                var pip = SpikeMetaVisualFactory.CreateImage($"BtPip_{p}", btCard.transform, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(1f, 1f, 1f, 0.14f));
                pip.rectTransform.anchorMin = new Vector2(1f, 0.84f);
                pip.rectTransform.anchorMax = new Vector2(1f, 0.84f);
                pip.rectTransform.pivot = new Vector2(1f, 0.5f);
                pip.rectTransform.anchoredPosition = new Vector2(-14f - (4 - p) * 20f, 0f);
                pip.rectTransform.sizeDelta = new Vector2(15f, 6f);
                btPips[p] = pip;
            }

            sharedMatText = SpikeMetaVisualFactory.CreateText("MatTxt", btCard.transform, "[WS - C] Stone: 0 Owned", 12, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleLeft, wrap: true);
            sharedMatText.rectTransform.anchorMin = new Vector2(0f, 0.38f);
            sharedMatText.rectTransform.anchorMax = new Vector2(1f, 0.74f);
            sharedMatText.rectTransform.offsetMin = new Vector2(14f, 0f);
            sharedMatText.rectTransform.offsetMax = new Vector2(-14f, 0f);

            inlineBtButton = SpikeMetaVisualFactory.CreateStyledButton(
                "InlineBreakthroughBtn",
                btCard.transform,
                "BREAKTHROUGH +1",
                SpikeMetaVisualFactory.PanelCharcoal,
                SpikeMetaVisualFactory.Gold,
                SpikeMetaVisualFactory.Gold,
                13,
                out inlineBtBg,
                out inlineBtBorder,
                out inlineBtLabel);
            inlineBtBg.rectTransform.anchorMin = new Vector2(0.05f, 0.08f);
            inlineBtBg.rectTransform.anchorMax = new Vector2(0.95f, 0.36f);
            inlineBtBg.rectTransform.offsetMin = Vector2.zero;
            inlineBtBg.rectTransform.offsetMax = Vector2.zero;
            NightTicketButtonFX.Attach(inlineBtButton, NightButtonEffectKind.AuraPulse, SpikeMetaVisualFactory.Gold);
            inlineBtButton.onClick.AddListener(HandleInlineBreakthroughClicked);

            // -----------------------------------------------------------------
            // RIGHT COLUMN (0.56 .. 1.00, 0.285 .. 0.84): CIRCULAR POOL RING,
            // 4 FITTED GRAY STAT BARS + [-10 / +10] STEPPERS & EQUIP / UPGRADE
            // -----------------------------------------------------------------
            var rightStatsPanel = SpikeMetaVisualFactory.CreateFramedPanel(
                "RightAttributesOverlay",
                safe,
                SpikeMetaVisualFactory.PanelCharcoal,
                SpikeMetaVisualFactory.HairlineStrong,
                out _);
            rightStatsPanel.rectTransform.anchorMin = new Vector2(0.56f, 0.285f);
            rightStatsPanel.rectTransform.anchorMax = new Vector2(1f, 0.840f);
            rightStatsPanel.rectTransform.offsetMin = Vector2.zero;
            rightStatsPanel.rectTransform.offsetMax = Vector2.zero;

            // Header with Athlete Name & Circular Upgrade Pool Ring right next to it!
            rightAthleteTitleText = SpikeMetaVisualFactory.CreateText(
                "RightNameHdr",
                rightStatsPanel.transform,
                "K. TANAKA",
                22,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TextPrimary,
                TextAnchor.LowerLeft);
            rightAthleteTitleText.rectTransform.anchorMin = new Vector2(0f, 0.86f);
            rightAthleteTitleText.rectTransform.anchorMax = new Vector2(0.80f, 0.98f);
            rightAthleteTitleText.rectTransform.offsetMin = new Vector2(22f, 0f);
            rightAthleteTitleText.rectTransform.offsetMax = Vector2.zero;

            rightPoolStatusText = SpikeMetaVisualFactory.CreateText(
                "RightPoolSub",
                rightStatsPanel.transform,
                "UPGRADE POOL: +0 / 110  •  CAP 150",
                12,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TextSecondary,
                TextAnchor.UpperLeft);
            rightPoolStatusText.rectTransform.anchorMin = new Vector2(0f, 0.77f);
            rightPoolStatusText.rectTransform.anchorMax = new Vector2(0.80f, 0.86f);
            rightPoolStatusText.rectTransform.offsetMin = new Vector2(22f, 0f);
            rightPoolStatusText.rectTransform.offsetMax = Vector2.zero;

            upgradePoolRing = new CircularPoolRingWidget(rightStatsPanel.transform, "UpgradePoolRing", 68f, symbolicOnly: false);
            upgradePoolRing.Root.anchorMin = new Vector2(1f, 1f);
            upgradePoolRing.Root.anchorMax = new Vector2(1f, 1f);
            upgradePoolRing.Root.pivot = new Vector2(1f, 1f);
            upgradePoolRing.Root.anchoredPosition = new Vector2(-20f, -10f);

            // 4 Fitted Gray Stat Rows + [-10 / +10] Steppers
            var rowsContainer = SpikeMetaVisualFactory.CreateRect(
                "FittedStatsContainer",
                rightStatsPanel.transform,
                new Vector2(0f, 0.26f),
                new Vector2(1f, 0.75f),
                new Vector2(22f, 0f),
                new Vector2(-22f, 0f));

            string[] statNames = { "ATTACK", "DEFENSE", "SPEED", "JUMP" };
            for (int i = 0; i < 4; i++)
            {
                float yMax = 1f - i * 0.25f;
                float yMin = yMax - 0.23f;
                inlineStatRows[i] = BuildFittedInlineStatRow(rowsContainer, i, statNames[i], yMin, yMax);
            }

            // Inline Cost & Reset Strip
            inlineCostSummaryText = SpikeMetaVisualFactory.CreateText(
                "InlineCostTxt",
                rightStatsPanel.transform,
                "Chạm [-10 / +10] trên thanh chỉ số để phân bổ điểm Pool",
                12,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TextMuted,
                TextAnchor.MiddleLeft);
            inlineCostSummaryText.rectTransform.anchorMin = new Vector2(0f, 0.165f);
            inlineCostSummaryText.rectTransform.anchorMax = new Vector2(0.80f, 0.245f);
            inlineCostSummaryText.rectTransform.offsetMin = new Vector2(22f, 0f);
            inlineCostSummaryText.rectTransform.offsetMax = Vector2.zero;

            resetInlineStepsBtn = SpikeMetaVisualFactory.CreateStyledButton(
                "ResetInlineBtn",
                rightStatsPanel.transform,
                "RESET",
                SpikeMetaVisualFactory.PanelCharcoalDeep,
                SpikeMetaVisualFactory.HairlineSoft,
                SpikeMetaVisualFactory.TextSecondary,
                11,
                out var rstBg,
                out _,
                out _);
            rstBg.rectTransform.anchorMin = new Vector2(0.82f, 0.17f);
            rstBg.rectTransform.anchorMax = new Vector2(0.96f, 0.245f);
            rstBg.rectTransform.offsetMin = Vector2.zero;
            rstBg.rectTransform.offsetMax = Vector2.zero;
            NightTicketButtonFX.Attach(resetInlineStepsBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.TextSecondary);
            resetInlineStepsBtn.onClick.AddListener(() =>
            {
                ResetInlinePending();
                Refresh();
            });

            // Bottom Action Pair: EQUIP (CornerReticle) | UPGRADE (Gold FoilWave)
            equipButton = SpikeMetaVisualFactory.CreateStyledButton(
                "EquipBtn",
                rightStatsPanel.transform,
                "EQUIP",
                SpikeMetaVisualFactory.PanelCharcoalDeep,
                SpikeMetaVisualFactory.HairlineStrong,
                SpikeMetaVisualFactory.TextPrimary,
                17,
                out equipBtnBg,
                out equipBtnBorder,
                out equipBtnLabel);
            equipBtnBg.rectTransform.anchorMin = new Vector2(0.035f, 0.035f);
            equipBtnBg.rectTransform.anchorMax = new Vector2(0.45f, 0.150f);
            equipBtnBg.rectTransform.offsetMin = Vector2.zero;
            equipBtnBg.rectTransform.offsetMax = Vector2.zero;
            NightTicketButtonFX.Attach(equipButton, NightButtonEffectKind.CornerReticle, SpikeMetaVisualFactory.Gold);
            equipButton.onClick.AddListener(HandleEquipClicked);
            SpikeMetaAudioController.BindButtonSfx(equipButton, MetaUiSfxKind.Primary);

            upgradeButton = SpikeMetaVisualFactory.CreateStyledButton(
                "UpgradeBtn",
                rightStatsPanel.transform,
                "UPGRADE",
                SpikeMetaVisualFactory.Gold,
                SpikeMetaVisualFactory.GoldBright,
                SpikeMetaVisualFactory.TicketInk,
                18,
                out upgradeBtnBg,
                out upgradeBtnBorder,
                out upgradeBtnLabel);
            upgradeBtnBg.rectTransform.anchorMin = new Vector2(0.47f, 0.035f);
            upgradeBtnBg.rectTransform.anchorMax = new Vector2(0.965f, 0.150f);
            upgradeBtnBg.rectTransform.offsetMin = Vector2.zero;
            upgradeBtnBg.rectTransform.offsetMax = Vector2.zero;
            NightTicketButtonFX.Attach(upgradeButton, NightButtonEffectKind.FoilWave, SpikeMetaVisualFactory.Gold);
            upgradeButton.onClick.AddListener(HandleInlineUpgradeClicked);
            SpikeMetaAudioController.BindButtonSfx(upgradeButton, MetaUiSfxKind.Primary);

            // -----------------------------------------------------------------
            // BOTTOM HORIZONTAL ROSTER DECK (0.01 .. 0.265) + RIGHT MASTERY FILL
            // -----------------------------------------------------------------
            var bottomDeck = SpikeMetaVisualFactory.CreateFramedPanel(
                "BottomRosterDeck",
                safe,
                SpikeMetaVisualFactory.PanelCharcoal,
                SpikeMetaVisualFactory.HairlineSoft,
                out _);
            bottomDeck.rectTransform.anchorMin = new Vector2(0f, 0.01f);
            bottomDeck.rectTransform.anchorMax = new Vector2(0.76f, 0.265f);
            bottomDeck.rectTransform.offsetMin = Vector2.zero;
            bottomDeck.rectTransform.offsetMax = Vector2.zero;

            var deckScrollGo = new GameObject("DeckScroll", typeof(RectTransform), typeof(ScrollRect), typeof(Image), typeof(Mask));
            deckScrollGo.transform.SetParent(bottomDeck.transform, false);
            var deckScrollRt = deckScrollGo.GetComponent<RectTransform>();
            SpikeMetaVisualFactory.StretchFull(deckScrollRt, 10f);
            deckScrollGo.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);
            deckScrollGo.GetComponent<Mask>().showMaskGraphic = false;

            deckScrollContent = SpikeMetaVisualFactory.CreateAnchoredRect("Content", deckScrollRt, Vector2.zero, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(1800f, 200f));
            deckScrollContent.anchorMin = new Vector2(0f, 0f);
            deckScrollContent.anchorMax = new Vector2(0f, 1f);
            var hLayout = deckScrollContent.gameObject.AddComponent<HorizontalLayoutGroup>();
            hLayout.spacing = 10f;
            hLayout.padding = new RectOffset(4, 8, 2, 2);
            hLayout.childControlWidth = false;
            hLayout.childControlHeight = true;
            hLayout.childForceExpandHeight = true;
            deckScrollContent.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

            var deckScroll = deckScrollGo.GetComponent<ScrollRect>();
            deckScroll.viewport = deckScrollRt;
            deckScroll.content = deckScrollContent;
            deckScroll.horizontal = true;
            deckScroll.vertical = false;
            deckScroll.movementType = ScrollRect.MovementType.Clamped;
            deckScroll.scrollSensitivity = 30f;

            // Bottom-Right Squad Archive & Synergy Fill Card (fills bottom-right corner cleanly!)
            var masteryFill = SpikeMetaVisualFactory.CreateFramedPanel(
                "SquadArchiveSummary",
                safe,
                SpikeMetaVisualFactory.PanelCharcoalDeep,
                SpikeMetaVisualFactory.HairlineSoft,
                out _,
                raycastTarget: false);
            masteryFill.rectTransform.anchorMin = new Vector2(0.772f, 0.01f);
            masteryFill.rectTransform.anchorMax = new Vector2(1f, 0.265f);
            masteryFill.rectTransform.offsetMin = Vector2.zero;
            masteryFill.rectTransform.offsetMax = Vector2.zero;

            var mTitle = SpikeMetaVisualFactory.CreateText("Hdr", masteryFill.transform, "ROSTER ARCHIVE  •  1V1", 12, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleLeft);
            mTitle.rectTransform.anchorMin = new Vector2(0f, 0.78f);
            mTitle.rectTransform.anchorMax = new Vector2(1f, 0.96f);
            mTitle.rectTransform.offsetMin = new Vector2(16f, 0f);
            mTitle.rectTransform.offsetMax = new Vector2(-16f, 0f);

            squadMasterySummaryText = SpikeMetaVisualFactory.CreateText(
                "Body",
                masteryFill.transform,
                "Owned: 2 / 18\nTotal Breakthroughs: +0",
                12,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TextSecondary,
                TextAnchor.UpperLeft,
                wrap: true);
            squadMasterySummaryText.lineSpacing = 1.28f;
            squadMasterySummaryText.rectTransform.anchorMin = new Vector2(0f, 0.28f);
            squadMasterySummaryText.rectTransform.anchorMax = new Vector2(1f, 0.76f);
            squadMasterySummaryText.rectTransform.offsetMin = new Vector2(16f, 0f);
            squadMasterySummaryText.rectTransform.offsetMax = new Vector2(-16f, 0f);

            var fullTunerBtn = SpikeMetaVisualFactory.CreateStyledButton(
                "OpenFullTunerBtn",
                masteryFill.transform,
                "TRAINING LAB ›",
                SpikeMetaVisualFactory.PanelCharcoal,
                SpikeMetaVisualFactory.HairlineStrong,
                SpikeMetaVisualFactory.TextPrimary,
                12,
                out var ftBg,
                out _,
                out _);
            ftBg.rectTransform.anchorMin = new Vector2(0.06f, 0.06f);
            ftBg.rectTransform.anchorMax = new Vector2(0.94f, 0.26f);
            ftBg.rectTransform.offsetMin = Vector2.zero;
            ftBg.rectTransform.offsetMax = Vector2.zero;
            NightTicketButtonFX.Attach(fullTunerBtn, NightButtonEffectKind.AccentSlide, SpikeMetaVisualFactory.Gold);
            fullTunerBtn.onClick.AddListener(() =>
            {
                if (Host.DataService.IsCharacterOwned(Host.SelectedCharacterId))
                    Host.NavigateTo(MetaHubSceneId.PlayerUpgrade, Host.SelectedCharacterId);
                else
                    Host.NavigateTo(MetaHubSceneId.ShopScouting);
            });

            BuildBreakthroughFlashModal(Root);
        }

        private InlineStatRowRefs BuildFittedInlineStatRow(Transform parent, int statIndex, string label, float yMin, float yMax)
        {
            var rowHost = SpikeMetaVisualFactory.CreateRect($"InlineRow_{label}", parent, new Vector2(0f, yMin), new Vector2(1f, yMax), Vector2.zero, Vector2.zero);

            // Bar container fills 100% of left space up to the [-10 / +10] steppers
            var barBox = SpikeMetaVisualFactory.CreateRect("BarFitContainer", rowHost, new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, new Vector2(-124f, 0f));
            var bar = new StatBarRowWidget(barBox, label, 300f, 36f, stretchToParent: true);
            bar.Root.anchorMin = new Vector2(0f, 0.5f);
            bar.Root.anchorMax = new Vector2(1f, 0.5f);
            bar.Root.pivot = new Vector2(0.5f, 0.5f);
            bar.Root.anchoredPosition = Vector2.zero;
            bar.Root.sizeDelta = new Vector2(0f, 36f);

            var stepGroup = SpikeMetaVisualFactory.CreateAnchoredRect("Steppers", rowHost, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(114f, 34f));

            var minusBtn = SpikeMetaVisualFactory.CreateStyledButton(
                "Minus10",
                stepGroup,
                "-10",
                SpikeMetaVisualFactory.PanelCharcoalDeep,
                SpikeMetaVisualFactory.HairlineStrong,
                SpikeMetaVisualFactory.TextPrimary,
                13,
                out var mBg,
                out _,
                out var mLbl);
            mBg.rectTransform.anchorMin = new Vector2(0f, 0f);
            mBg.rectTransform.anchorMax = new Vector2(0.47f, 1f);
            mBg.rectTransform.offsetMin = Vector2.zero;
            mBg.rectTransform.offsetMax = Vector2.zero;
            NightTicketButtonFX.Attach(minusBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.TextSecondary);

            var plusBtn = SpikeMetaVisualFactory.CreateStyledButton(
                "Plus10",
                stepGroup,
                "+10",
                SpikeMetaVisualFactory.PanelCharcoalDeep,
                SpikeMetaVisualFactory.HairlineStrong,
                SpikeMetaVisualFactory.Gold,
                13,
                out var pBg,
                out _,
                out var pLbl);
            pBg.rectTransform.anchorMin = new Vector2(0.53f, 0f);
            pBg.rectTransform.anchorMax = new Vector2(1f, 1f);
            pBg.rectTransform.offsetMin = Vector2.zero;
            pBg.rectTransform.offsetMax = Vector2.zero;
            NightTicketButtonFX.Attach(plusBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);

            int capturedIdx = statIndex;
            minusBtn.onClick.AddListener(() => AdjustInlineStep(capturedIdx, -1));
            plusBtn.onClick.AddListener(() => AdjustInlineStep(capturedIdx, +1));

            return new InlineStatRowRefs
            {
                bar = bar,
                stepperGroup = stepGroup.gameObject,
                minusBtn = minusBtn,
                minusBg = mBg,
                minusLbl = mLbl,
                plusBtn = plusBtn,
                plusBg = pBg,
                plusLbl = pLbl
            };
        }

        private void BuildBreakthroughFlashModal(RectTransform parent)
        {
            btPopupRoot = SpikeMetaVisualFactory.CreateStretchRect("Overlay_RosterBreakthroughBonus", parent);
            var dim = SpikeMetaVisualFactory.CreateImage("Dim", btPopupRoot, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.02f, 0.03f, 0.05f, 0.86f), raycastTarget: true);
            SpikeMetaVisualFactory.StretchFull(dim.rectTransform);

            var card = SpikeMetaVisualFactory.CreateFramedPanel("BtCard", btPopupRoot, SpikeMetaVisualFactory.PanelModal96, SpikeMetaVisualFactory.Gold, out _);
            card.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            card.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            card.rectTransform.sizeDelta = new Vector2(580f, 310f);
            btPopupAnimator = MetaModalEntranceAnimator.Attach(card.rectTransform, Vector2.zero);

            btPopupTitle = SpikeMetaVisualFactory.CreateText("Title", card.transform, "BREAKTHROUGH +1!", 24, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleCenter);
            btPopupTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
            btPopupTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
            btPopupTitle.rectTransform.offsetMin = new Vector2(24f, -64f);
            btPopupTitle.rectTransform.offsetMax = new Vector2(-24f, -18f);

            btPopupBody = SpikeMetaVisualFactory.CreateText("Body", card.transform, "", 15, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleCenter, wrap: true);
            btPopupBody.lineSpacing = 1.32f;
            btPopupBody.rectTransform.anchorMin = new Vector2(0f, 0f);
            btPopupBody.rectTransform.anchorMax = new Vector2(1f, 1f);
            btPopupBody.rectTransform.offsetMin = new Vector2(28f, 92f);
            btPopupBody.rectTransform.offsetMax = new Vector2(-28f, -68f);

            var okBtn = SpikeMetaVisualFactory.CreateStyledButton("OkBtn", card.transform, "CONTINUE", SpikeMetaVisualFactory.Gold, SpikeMetaVisualFactory.GoldBright, SpikeMetaVisualFactory.TicketInk, 16, out var okBg, out _, out _);
            okBg.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            okBg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            okBg.rectTransform.pivot = new Vector2(0.5f, 0f);
            okBg.rectTransform.anchoredPosition = new Vector2(0f, 20f);
            okBg.rectTransform.sizeDelta = new Vector2(220f, 52f);
            NightTicketButtonFX.Attach(okBtn, NightButtonEffectKind.FoilWave, SpikeMetaVisualFactory.Gold);
            okBtn.onClick.AddListener(() => btPopupRoot.gameObject.SetActive(false));
            btPopupRoot.gameObject.SetActive(false);
        }

        private void ResetInlinePending()
        {
            pendingAtkSteps = pendingDefSteps = pendingSpdSteps = pendingJmpSteps = 0;
        }

        private void AdjustInlineStep(int statIndex, int delta)
        {
            if (delta == 0) return;
            SpikeMetaDataService svc = Host.DataService;
            OwnedCharacterData owned = svc.GetOwnedCharacter(Host.SelectedCharacterId);
            if (owned == null) return;

            if (delta < 0)
            {
                switch (statIndex)
                {
                    case 0: pendingAtkSteps = Mathf.Max(0, pendingAtkSteps + delta); break;
                    case 1: pendingDefSteps = Mathf.Max(0, pendingDefSteps + delta); break;
                    case 2: pendingSpdSteps = Mathf.Max(0, pendingSpdSteps + delta); break;
                    case 3: pendingJmpSteps = Mathf.Max(0, pendingJmpSteps + delta); break;
                }
            }
            else
            {
                UpgradePreviewResult preview = svc.PreviewUpgrade(owned.characterId, pendingAtkSteps, pendingDefSteps, pendingSpdSteps, pendingJmpSteps);
                switch (statIndex)
                {
                    case 0: if (preview.canAddAttackStep) pendingAtkSteps++; break;
                    case 1: if (preview.canAddDefenseStep) pendingDefSteps++; break;
                    case 2: if (preview.canAddSpeedStep) pendingSpdSteps++; break;
                    case 3: if (preview.canAddJumpStep) pendingJmpSteps++; break;
                }
            }
            Refresh();
        }

        private void HandleInlineUpgradeClicked()
        {
            SpikeMetaDataService svc = Host.DataService;
            if (!svc.IsCharacterOwned(Host.SelectedCharacterId))
            {
                Host.NavigateTo(MetaHubSceneId.ShopScouting);
                return;
            }

            int totalSteps = pendingAtkSteps + pendingDefSteps + pendingSpdSteps + pendingJmpSteps;
            if (totalSteps <= 0)
            {
                svc.GetCharacterUpgradePoolInfo(Host.SelectedCharacterId, out _, out int remPts, out _, out _);
                if (remPts <= 0)
                {
                    SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
                    return;
                }
                Host.ShowResourceWarning(
                    "CHỌN CHỈ SỐ NÂNG CẤP (+10 / -10)",
                    "Hãy bấm nút [+10] hoặc [-10] bên cạnh thanh chỉ số (Attack / Defense / Speed / Jump) rồi nhấn UPGRADE để xác nhận!");
                return;
            }

            if (!svc.TryCommitUpgrade(Host.SelectedCharacterId, pendingAtkSteps, pendingDefSteps, pendingSpdSteps, pendingJmpSteps, out var summary))
            {
                SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Error);
                Host.ShowResourceWarning(
                    "INSUFFICIENT RESOURCES",
                    $"{summary.blockReason}\nHoàn thành các màn PvE Campaign để nhận thêm Gold & Upgrade EXP!",
                    "PLAY PvE STAGES",
                    () => Host.NavigateTo(MetaHubSceneId.PvEStageSelect));
                return;
            }

            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.UpgradeCommit);
            ResetInlinePending();
            Refresh();
        }

        private void HandleInlineBreakthroughClicked()
        {
            SpikeMetaDataService svc = Host.DataService;
            if (!svc.IsCharacterOwned(Host.SelectedCharacterId))
            {
                Host.NavigateTo(MetaHubSceneId.ShopScouting);
                return;
            }

            if (!svc.TryBreakthroughCharacter(Host.SelectedCharacterId, out BreakthroughResult bt))
            {
                SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Error);
                Host.ShowResourceWarning(
                    "CẦN ĐÁ ĐỘT PHÁ",
                    $"{bt.errorMessage}\nChiêu mộ tại Shop hoặc ghép 3 đá nhỏ → 1 đá lớn (100%) trong Kho Đá!",
                    "MỞ KHO ĐÁ",
                    () => Host.NavigateTo(MetaHubSceneId.InventoryBag));
                return;
            }

            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Breakthrough);
            btPopupRoot.gameObject.SetActive(true);
            btPopupRoot.SetAsLastSibling();
            if (btPopupAnimator != null) btPopupAnimator.PlayEntrance();
            btPopupTitle.text = $"BREAKTHROUGH +{bt.newTier} UNLOCKED!";
            btPopupBody.text =
                $"Đã dùng 1× [{bt.materialKey}]  (Còn lại: {bt.remainingMaterialCount})\n\n" +
                $"<color=#63D297>ATK +{bt.addedAttack}    DEF +{bt.addedDefense}    SPD +{bt.addedSpeed}    JMP +{bt.addedJump}</color>\n" +
                $"<size=13><color=#8A919B>Tăng vĩnh viễn +{bt.totalPointsAdded} tổng điểm chỉ số & trần giới hạn!</color></size>";
            Refresh();
        }

        private void HandleEquipClicked()
        {
            SpikeMetaDataService svc = Host.DataService;
            if (!svc.IsCharacterOwned(Host.SelectedCharacterId))
            {
                Host.NavigateTo(MetaHubSceneId.ShopScouting);
                return;
            }
            svc.TryEquipCharacter(Host.SelectedCharacterId);
            Refresh();
        }

        private void EnsureDeckCardsBuilt(SpikeMetaDataService svc)
        {
            BaseDataRoot baseData = svc.BaseData;
            if (baseData.characters == null || rosterCards.Count == baseData.characters.Count) return;

            for (int i = 0; i < rosterCards.Count; i++)
            {
                if (rosterCards[i].rootGo != null) UnityEngine.Object.Destroy(rosterCards[i].rootGo);
            }
            rosterCards.Clear();

            var ordered = new List<CharacterBaseData>(baseData.characters);
            ordered.Sort((a, b) => baseData.GetRaritySortOrder(b.rarity).CompareTo(baseData.GetRaritySortOrder(a.rarity)));

            for (int i = 0; i < ordered.Count; i++)
            {
                CharacterBaseData c = ordered[i];
                var btn = SpikeMetaVisualFactory.CreateStyledButton(
                    $"AthleteCard_{c.id}",
                    deckScrollContent,
                    string.Empty,
                    SpikeMetaVisualFactory.PanelCharcoalDeep,
                    SpikeMetaVisualFactory.HairlineSoft,
                    Color.white,
                    12,
                    out var bg,
                    out var border,
                    out var empty);
                empty.gameObject.SetActive(false);
                bg.rectTransform.sizeDelta = new Vector2(148f, 196f);
                var le = bg.gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = 148f;

                Color rCol = SpikeMetaVisualFactory.ResolveRarityColor(baseData, c.rarity);
                var fx = NightTicketButtonFX.Attach(btn, NightButtonEffectKind.CornerReticle, SpikeMetaVisualFactory.Gold);

                var sil = SpikeMetaVisualFactory.CreateImage("Sil", bg.transform, SpikeMetaVisualFactory.GetCharacterPoseSprite(c.spritePose), Color.white);
                sil.preserveAspect = true;
                sil.rectTransform.anchorMin = new Vector2(0.5f, 0.24f);
                sil.rectTransform.anchorMax = new Vector2(0.5f, 0.24f);
                sil.rectTransform.pivot = new Vector2(0.5f, 0f);
                sil.rectTransform.sizeDelta = new Vector2(118f, 126f);

                var rarity = new RarityBadgeWidget(bg.transform, "Rarity", new Vector2(40f, 24f), 13);
                rarity.Background.rectTransform.anchorMin = new Vector2(0f, 1f);
                rarity.Background.rectTransform.anchorMax = new Vector2(0f, 1f);
                rarity.Background.rectTransform.pivot = new Vector2(0f, 1f);
                rarity.Background.rectTransform.anchoredPosition = new Vector2(8f, -8f);
                rarity.Bind(baseData, c.rarity);

                var btPill = SpikeMetaVisualFactory.CreateFramedPanel("BtPill", bg.transform, new Color(0.94f, 0.71f, 0.30f, 0.20f), SpikeMetaVisualFactory.Gold, out _, pill: true, raycastTarget: false);
                btPill.rectTransform.anchorMin = new Vector2(1f, 1f);
                btPill.rectTransform.anchorMax = new Vector2(1f, 1f);
                btPill.rectTransform.pivot = new Vector2(1f, 1f);
                btPill.rectTransform.anchoredPosition = new Vector2(-8f, -8f);
                btPill.rectTransform.sizeDelta = new Vector2(44f, 22f);
                var btTxt = SpikeMetaVisualFactory.CreateText("Txt", btPill.transform, "+1", 11, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleCenter);
                SpikeMetaVisualFactory.StretchFull(btTxt.rectTransform);

                var lockIcon = SpikeMetaVisualFactory.CreateIcon("Lock", bg.transform, MetaIconKind.Lock, SpikeMetaVisualFactory.TextMuted, new Vector2(18f, 18f));
                lockIcon.rectTransform.anchorMin = new Vector2(1f, 1f);
                lockIcon.rectTransform.anchorMax = new Vector2(1f, 1f);
                lockIcon.rectTransform.pivot = new Vector2(1f, 1f);
                lockIcon.rectTransform.anchoredPosition = new Vector2(-10f, -10f);

                var footer = SpikeMetaVisualFactory.CreateImage("Footer", bg.transform, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.04f, 0.05f, 0.07f, 0.90f));
                footer.rectTransform.anchorMin = new Vector2(0f, 0f);
                footer.rectTransform.anchorMax = new Vector2(1f, 0f);
                footer.rectTransform.offsetMin = new Vector2(2f, 2f);
                footer.rectTransform.offsetMax = new Vector2(-2f, 50f);

                var nameTxt = SpikeMetaVisualFactory.CreateText("Name", footer.transform, $"{c.name}", 12, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.UpperLeft);
                nameTxt.rectTransform.anchorMin = new Vector2(0f, 0.48f);
                nameTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
                nameTxt.rectTransform.offsetMin = new Vector2(8f, 0f);
                nameTxt.rectTransform.offsetMax = new Vector2(-6f, -3f);

                var stTxt = SpikeMetaVisualFactory.CreateText("Status", footer.transform, "OWNED", 10, FontStyle.Bold, rCol, TextAnchor.LowerLeft);
                stTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
                stTxt.rectTransform.anchorMax = new Vector2(1f, 0.48f);
                stTxt.rectTransform.offsetMin = new Vector2(8f, 4f);
                stTxt.rectTransform.offsetMax = new Vector2(-6f, 0f);

                string capturedId = c.id;
                btn.onClick.AddListener(() =>
                {
                    Host.SelectedCharacterId = capturedId;
                    Refresh();
                });

                rosterCards.Add(new RosterCardRefs
                {
                    charId = c.id,
                    rootGo = bg.gameObject,
                    fx = fx,
                    bg = bg,
                    border = border,
                    rarity = rarity,
                    btPill = btPill,
                    btText = btTxt,
                    silhouette = sil,
                    lockIcon = lockIcon,
                    nameText = nameTxt,
                    statusText = stTxt
                });
            }

            SpikeMetaAudioController.BindAllChildButtons(deckScrollContent, MetaUiSfxKind.Tap);
        }

        private void RebuildDeckOrder(SpikeMetaDataService svc)
        {
            BaseDataRoot baseData = svc.BaseData;
            rosterCards.Sort((a, b) =>
            {
                CharacterBaseData ca = baseData.GetCharacter(a.charId);
                CharacterBaseData cb = baseData.GetCharacter(b.charId);
                int oa = ca != null ? baseData.GetRaritySortOrder(ca.rarity) : 0;
                int ob = cb != null ? baseData.GetRaritySortOrder(cb.rarity) : 0;
                return sortAscending ? oa.CompareTo(ob) : ob.CompareTo(oa);
            });

            for (int i = 0; i < rosterCards.Count; i++)
            {
                if (rosterCards[i].rootGo != null)
                {
                    rosterCards[i].rootGo.transform.SetSiblingIndex(i);
                }
            }
        }

        public override void Refresh()
        {
            SpikeMetaDataService svc = Host.DataService;
            BaseDataRoot baseData = svc.BaseData;
            PlayerSaveData save = svc.PlayerData;
            topHudBar.Refresh(svc);
            EnsureDeckCardsBuilt(svc);

            if (string.IsNullOrEmpty(Host.SelectedCharacterId) || baseData.GetCharacter(Host.SelectedCharacterId) == null)
            {
                Host.SelectedCharacterId = save.equippedCharacterId;
            }
            if (!string.Equals(boundInlineCharId, Host.SelectedCharacterId, StringComparison.Ordinal))
            {
                boundInlineCharId = Host.SelectedCharacterId;
                ResetInlinePending();
            }

            // Elevated 3D Sub-Header Plaques
            int totalStones = InventoryBagView.CountTotalOwnedStones(svc);
            int totalCatalog = baseData.characters != null ? baseData.characters.Count : 18;
            sharedStonesPlaqueText.text = $"Shared Stones: <color=#67B7E8>{totalStones}</color>  ›";
            ownedCountPlaqueText.text = $"{save.ownedCharacters.Count:00} / {totalCatalog:00} Owned";
            sortPlaqueText.text = sortAscending ? "Sorted: Rarity D- → S" : "Sorted: Rarity S → D-";

            filterAllBtnBorder.color = !filterOwnedOnly ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.HairlineSoft;
            filterAllBtnText.color = !filterOwnedOnly ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.TextSecondary;
            filterOwnedBtnBorder.color = filterOwnedOnly ? SpikeMetaVisualFactory.Emerald : SpikeMetaVisualFactory.HairlineSoft;
            filterOwnedBtnText.color = filterOwnedOnly ? SpikeMetaVisualFactory.Emerald : SpikeMetaVisualFactory.TextSecondary;

            CharacterBaseData selBase = baseData.GetCharacter(Host.SelectedCharacterId);
            OwnedCharacterData selOwned = svc.GetOwnedCharacter(Host.SelectedCharacterId);
            OwnedCharacterData eqOwned = svc.GetEquippedOwnedCharacter();
            bool isEquipped = selOwned != null && selBase != null && string.Equals(save.equippedCharacterId, selBase.id, StringComparison.Ordinal);

            if (selBase != null)
            {
                Color tierColor = SpikeMetaVisualFactory.ResolveRarityColor(baseData, selBase.rarity);
                string tierHex = "#" + ColorUtility.ToHtmlStringRGB(tierColor);

                showcaseRig.Bind(selBase.spritePose, $"#{selBase.jerseyNumber:00}", warmLighting: true, mirrorX: false);
                showcaseRig.CharacterImage.color = selOwned != null ? Color.white : new Color(0.08f, 0.10f, 0.14f, 0.52f);

                selRarityBadge.Bind(baseData, selBase.rarity);
                selRoleTagText.text = $"WING SPIKER ({selBase.position})";
                selRoleTagText.color = tierColor;
                selNameText.text = $"{selBase.name}  <color=#8A919B>#{selBase.jerseyNumber:00}</color>";

                int lv = selOwned != null ? selOwned.level : 1;
                int ovr = selOwned != null ? selOwned.Overall : selBase.BaseOverall;
                selOvrLvText.text = selOwned != null
                    ? $"LV.{lv}   •   <color={tierHex}>OVR {ovr}</color>"
                    : $"BASE PREVIEW   •   OVR {ovr}";

                if (isEquipped)
                {
                    selStateText.text = "EQUIPPED";
                    selStateText.color = SpikeMetaVisualFactory.Gold;
                }
                else if (selOwned != null)
                {
                    selStateText.text = "OWNED";
                    selStateText.color = SpikeMetaVisualFactory.Emerald;
                }
                else
                {
                    selStateText.text = "LOCKED";
                    selStateText.color = SpikeMetaVisualFactory.TextMuted;
                }

                // Breakthrough pips & button
                int maxBt = baseData.matchRules != null ? baseData.matchRules.maxBreakthroughTier : 5;
                int bt = selOwned != null ? selOwned.breakthroughTier : 0;
                for (int p = 0; p < btPips.Length; p++)
                {
                    btPips[p].color = p < bt ? tierColor : new Color(1f, 1f, 1f, 0.14f);
                }

                int matCount = svc.GetMaterialCount(selBase.MaterialKey);
                sharedMatText.text = $"[{selBase.MaterialKey}] Stone: <color=#F0B64C>{matCount}</color>   •   BT +{bt}/{maxBt}";

                if (selOwned == null)
                {
                    inlineBtButton.interactable = true;
                    inlineBtBg.color = SpikeMetaVisualFactory.PanelCharcoal;
                    inlineBtBorder.color = SpikeMetaVisualFactory.HairlineSoft;
                    inlineBtLabel.text = "SCOUT TO UNLOCK";
                    inlineBtLabel.color = SpikeMetaVisualFactory.TextSecondary;
                }
                else if (bt >= maxBt)
                {
                    inlineBtButton.interactable = false;
                    inlineBtBg.color = SpikeMetaVisualFactory.DisabledSurface;
                    inlineBtBorder.color = SpikeMetaVisualFactory.Gold;
                    inlineBtLabel.text = $"MAX +{maxBt}";
                    inlineBtLabel.color = SpikeMetaVisualFactory.Gold;
                }
                else
                {
                    inlineBtButton.interactable = true;
                    inlineBtBg.color = matCount > 0 ? new Color(0.10f, 0.24f, 0.18f, 0.90f) : SpikeMetaVisualFactory.PanelCharcoal;
                    inlineBtBorder.color = matCount > 0 ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.HairlineSoft;
                    inlineBtLabel.text = matCount > 0 ? $"BREAKTHROUGH +{bt + 1}" : $"NEED 1× [{selBase.MaterialKey}]";
                    inlineBtLabel.color = matCount > 0 ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.TextSecondary;
                }

                // Right Column: Circular Upgrade Pool Ring + 4 Neutral-Gray Fitted Stat Bars + [-10 / +10]
                svc.GetCharacterUpgradePoolInfo(selBase.id, out int spentPts, out int remPts, out int maxPoolPts, out int statCap);
                UpgradePreviewResult preview = selOwned != null
                    ? svc.PreviewUpgrade(selBase.id, pendingAtkSteps, pendingDefSteps, pendingSpdSteps, pendingJmpSteps)
                    : default;
                int stepSize = preview.stepSize > 0 ? preview.stepSize : SpikeMetaDataService.UpgradeStepPoints;
                int pendingPts = (pendingAtkSteps + pendingDefSteps + pendingSpdSteps + pendingJmpSteps) * stepSize;
                bool isFullMax = (spentPts + pendingPts) >= maxPoolPts && maxPoolPts > 0;

                rightAthleteTitleText.text = $"{selBase.name}   <size=14><color={tierHex}>[{selBase.rarity}]</color></size>";
                upgradePoolRing.BindPool(spentPts, maxPoolPts, tierColor, pendingPts);

                if (isFullMax)
                {
                    rightPoolStatusText.text = $"<color=#F0B64C>UPGRADE POOL: MAX ({maxPoolPts}/{maxPoolPts})</color>   •   CAP {statCap}";
                }
                else
                {
                    rightPoolStatusText.text = $"<color={tierHex}>UPGRADE POOL: +{spentPts + pendingPts} / {maxPoolPts}</color>   •   CAP {statCap}";
                }

                svc.GetEffectiveStatCaps(selBase.id, out int atkCap, out int defCap, out int spdCap, out int jmpCap);
                int[] curVals =
                {
                    selOwned != null ? selOwned.attack : selBase.baseAttack,
                    selOwned != null ? selOwned.defense : selBase.baseDefense,
                    selOwned != null ? selOwned.speed : selBase.baseSpeed,
                    selOwned != null ? selOwned.jump : selBase.baseJump
                };
                int[] caps = { atkCap, defCap, spdCap, jmpCap };
                int[] stepArr = { pendingAtkSteps, pendingDefSteps, pendingSpdSteps, pendingJmpSteps };
                int?[] eqCompare =
                {
                    (!isEquipped && eqOwned != null) ? eqOwned.attack : (int?)null,
                    (!isEquipped && eqOwned != null) ? eqOwned.defense : (int?)null,
                    (!isEquipped && eqOwned != null) ? eqOwned.speed : (int?)null,
                    (!isEquipped && eqOwned != null) ? eqOwned.jump : (int?)null
                };
                bool[] canAddArr =
                {
                    selOwned != null && preview.canAddAttackStep,
                    selOwned != null && preview.canAddDefenseStep,
                    selOwned != null && preview.canAddSpeedStep,
                    selOwned != null && preview.canAddJumpStep
                };

                for (int i = 0; i < 4; i++)
                {
                    InlineStatRowRefs r = inlineStatRows[i];
                    int addPts = selOwned != null ? stepArr[i] * stepSize : 0;
                    r.bar.Bind(curVals[i], caps[i], addPts, eqCompare[i], StatBarScaleMax);
                    r.stepperGroup.SetActive(selOwned != null);

                    if (selOwned != null)
                    {
                        bool canMinus = stepArr[i] > 0;
                        bool canPlus = canAddArr[i];
                        r.minusBtn.interactable = canMinus;
                        r.minusBg.color = canMinus ? SpikeMetaVisualFactory.PanelCharcoalDeep : SpikeMetaVisualFactory.DisabledSurface;
                        r.minusLbl.color = canMinus ? SpikeMetaVisualFactory.TextPrimary : SpikeMetaVisualFactory.TextMuted;

                        r.plusBtn.interactable = canPlus;
                        r.plusBg.color = canPlus ? SpikeMetaVisualFactory.PanelCharcoalDeep : SpikeMetaVisualFactory.DisabledSurface;
                        r.plusLbl.color = canPlus ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.TextMuted;
                    }
                }

                resetInlineStepsBtn.gameObject.SetActive(selOwned != null && pendingPts > 0);
                if (selOwned == null)
                {
                    inlineCostSummaryText.text = "Chưa sở hữu cầu thủ này • Chiêu mộ tại Shop để mở khóa nâng cấp";
                    inlineCostSummaryText.color = SpikeMetaVisualFactory.TextMuted;
                }
                else if (pendingPts > 0)
                {
                    string gHex = save.gold >= preview.goldCost ? "#F0B64C" : "#E45858";
                    string eHex = save.upgradeExp >= preview.upgradeExpCost ? "#63D297" : "#E45858";
                    inlineCostSummaryText.text = $"Cost (+{pendingPts} pts):  <color={gHex}>{preview.goldCost:N0} Gold</color>   •   <color={eHex}>{preview.upgradeExpCost:N0} EXP</color>";
                    inlineCostSummaryText.color = SpikeMetaVisualFactory.TextPrimary;
                }
                else if (remPts <= 0)
                {
                    inlineCostSummaryText.text = "Đã đạt MAX điểm Upgrade Pool • Dùng Breakthrough để đột phá thêm!";
                    inlineCostSummaryText.color = SpikeMetaVisualFactory.Gold;
                }
                else
                {
                    inlineCostSummaryText.text = $"Còn {remPts} điểm Pool • Chạm [-10 / +10] rồi nhấn UPGRADE";
                    inlineCostSummaryText.color = SpikeMetaVisualFactory.TextSecondary;
                }

                // Equip & Upgrade CTAs
                if (isEquipped)
                {
                    equipButton.interactable = false;
                    equipBtnBg.color = SpikeMetaVisualFactory.DisabledSurface;
                    equipBtnBorder.color = SpikeMetaVisualFactory.HairlineSoft;
                    equipBtnLabel.text = "EQUIPPED ✓";
                    equipBtnLabel.color = SpikeMetaVisualFactory.Gold;
                }
                else if (selOwned != null)
                {
                    equipButton.interactable = true;
                    equipBtnBg.color = SpikeMetaVisualFactory.PanelCharcoalDeep;
                    equipBtnBorder.color = SpikeMetaVisualFactory.HairlineStrong;
                    equipBtnLabel.text = "EQUIP";
                    equipBtnLabel.color = SpikeMetaVisualFactory.TextPrimary;
                }
                else
                {
                    equipButton.interactable = true;
                    equipBtnBg.color = SpikeMetaVisualFactory.PanelCharcoalDeep;
                    equipBtnBorder.color = SpikeMetaVisualFactory.Cyan;
                    equipBtnLabel.text = "SCOUT ›";
                    equipBtnLabel.color = SpikeMetaVisualFactory.Cyan;
                }

                if (selOwned == null)
                {
                    upgradeButton.interactable = true;
                    upgradeBtnBg.color = SpikeMetaVisualFactory.PanelCharcoal;
                    upgradeBtnBorder.color = SpikeMetaVisualFactory.HairlineStrong;
                    upgradeBtnLabel.text = "GO TO SHOP";
                    upgradeBtnLabel.color = SpikeMetaVisualFactory.TextPrimary;
                }
                else if (pendingPts > 0)
                {
                    bool canAfford = save.gold >= preview.goldCost && save.upgradeExp >= preview.upgradeExpCost;
                    upgradeButton.interactable = true;
                    upgradeBtnBg.color = canAfford ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.CrimsonDisabledSurface;
                    upgradeBtnBorder.color = canAfford ? SpikeMetaVisualFactory.GoldBright : SpikeMetaVisualFactory.Crimson;
                    upgradeBtnLabel.text = canAfford ? $"UPGRADE (+{pendingPts})" : "NEED GOLD / EXP";
                    upgradeBtnLabel.color = canAfford ? SpikeMetaVisualFactory.TicketInk : Color.white;
                }
                else if (remPts <= 0)
                {
                    upgradeButton.interactable = false;
                    upgradeBtnBg.color = SpikeMetaVisualFactory.DisabledSurface;
                    upgradeBtnBorder.color = SpikeMetaVisualFactory.Gold;
                    upgradeBtnLabel.text = "POOL MAX";
                    upgradeBtnLabel.color = SpikeMetaVisualFactory.Gold;
                }
                else
                {
                    upgradeButton.interactable = true;
                    upgradeBtnBg.color = SpikeMetaVisualFactory.Gold;
                    upgradeBtnBorder.color = SpikeMetaVisualFactory.GoldBright;
                    upgradeBtnLabel.text = "UPGRADE";
                    upgradeBtnLabel.color = SpikeMetaVisualFactory.TicketInk;
                }
            }

            // Refresh Bottom Deck & Right Archive Summary
            int totalBtCount = 0;
            if (save.ownedCharacters != null)
            {
                for (int i = 0; i < save.ownedCharacters.Count; i++)
                {
                    if (save.ownedCharacters[i] != null) totalBtCount += save.ownedCharacters[i].breakthroughTier;
                }
            }
            if (squadMasterySummaryText != null)
            {
                squadMasterySummaryText.text =
                    $"Owned Roster: <color=#63D297>{save.ownedCharacters.Count}/{totalCatalog}</color>\n" +
                    $"Total Breakthroughs: <color=#F0B64C>+{totalBtCount}</color>\n" +
                    $"Shared Stones: <color=#67B7E8>{totalStones}</color>";
            }

            for (int i = 0; i < rosterCards.Count; i++)
            {
                RosterCardRefs card = rosterCards[i];
                OwnedCharacterData own = svc.GetOwnedCharacter(card.charId);
                bool visible = !filterOwnedOnly || own != null;
                card.rootGo.SetActive(visible);
                if (!visible) continue;

                bool cardEquipped = own != null && string.Equals(save.equippedCharacterId, card.charId, StringComparison.Ordinal);
                bool cardSelected = string.Equals(Host.SelectedCharacterId, card.charId, StringComparison.Ordinal);
                int bt = own != null ? own.breakthroughTier : 0;

                if (card.fx != null) card.fx.SetSelected(cardSelected);
                card.btPill.gameObject.SetActive(own != null && bt > 0);
                if (bt > 0) card.btText.text = $"+{bt}";
                card.lockIcon.gameObject.SetActive(own == null);
                card.silhouette.color = own != null ? Color.white : new Color(0.08f, 0.10f, 0.14f, 0.42f);

                if (cardSelected)
                {
                    card.bg.color = new Color(0.15f, 0.12f, 0.06f, 0.94f);
                    card.border.color = SpikeMetaVisualFactory.Gold;
                }
                else if (cardEquipped)
                {
                    card.bg.color = new Color(0.11f, 0.10f, 0.07f, 0.88f);
                    card.border.color = SpikeMetaVisualFactory.HairlineGoldSubtle;
                }
                else if (own != null)
                {
                    card.bg.color = SpikeMetaVisualFactory.PanelCharcoalDeep;
                    card.border.color = SpikeMetaVisualFactory.HairlineSoft;
                }
                else
                {
                    card.bg.color = new Color(0.05f, 0.06f, 0.08f, 0.56f);
                    card.border.color = new Color(1f, 1f, 1f, 0.06f);
                }

                if (cardEquipped)
                {
                    card.statusText.text = $"EQUIPPED · LV.{own.level}";
                    card.statusText.color = SpikeMetaVisualFactory.Gold;
                }
                else if (own != null)
                {
                    card.statusText.text = $"OWNED · LV.{own.level}";
                    card.statusText.color = SpikeMetaVisualFactory.Emerald;
                }
                else
                {
                    card.statusText.text = "LOCKED";
                    card.statusText.color = SpikeMetaVisualFactory.TextMuted;
                }
            }
        }
    }

    // =========================================================================
    // SCENE 06 — PLAYER UPGRADE (+10/-10 Dedicated Training Lab — Preserved &
    //            Synchronized to Night Ticket for M07/M08 Route Parity)
    // =========================================================================
    public sealed class PlayerUpgradeView : MetaSceneViewBase
    {
        public override MetaHubSceneId SceneId => MetaHubSceneId.PlayerUpgrade;

        private const int GlobalAttributeScaleCap = SpikeMetaDataService.GlobalMaxUpgradeAttributeCap;

        private sealed class TunerRowRefs
        {
            public StatBarRowWidget bar;
            public Button minusBtn;
            public Image minusBtnBg;
            public Image minusBtnBorder;
            public Text minusBtnLabel;
            public Button plusBtn;
            public Image plusBtnBg;
            public Image plusBtnBorder;
            public Text plusBtnLabel;
            public Image maxBadge;
            public Image maxBadgeBorder;
            public Text maxBadgeText;
            public Text stepCountText;
        }

        private MetaTopHudBar topHudBar;
        private CharacterStageRig trainingRig;

        private int pendingAtk;
        private int pendingDef;
        private int pendingSpd;
        private int pendingJmp;
        private string boundCharId;

        private RarityBadgeWidget charRarityBadge;
        private Image charBtBadge;
        private Text charBtText;
        private Text charNameText;
        private Text levelPreviewPillText;
        private Text totalAttributesText;
        private CircularPoolRingWidget labPoolRing;

        private Text btBoxTitleText;
        private Text btMaterialReqText;
        private Text btOpenBagBtnLabel;
        private Button breakthroughBtn;
        private Image breakthroughBtnBg;
        private Image breakthroughBtnBorder;
        private Text breakthroughBtnLabel;

        private RectTransform btResultBanner;
        private MetaModalEntranceAnimator btResultModalAnimator;
        private Text btResultBannerTitle;
        private Text btResultBannerBody;

        private Text poolRemainingHeaderText;
        private Text poolRarityCapSubText;
        private readonly TunerRowRefs[] tunerRows = new TunerRowRefs[4];

        private Text goldSettlementText;
        private Text expSettlementText;
        private Text settlementStatusText;
        private Button resetStepsBtn;
        private Button confirmUpgradeBtn;
        private Image confirmUpgradeBg;
        private Image confirmUpgradeBorder;
        private Text confirmUpgradeLabel;

        protected override void BuildLayout(RectTransform fullBleed, RectTransform safe)
        {
            var gymBg = SpikeMetaVisualFactory.CreateImage("TrainingGymBg", fullBleed, SpikeMetaVisualFactory.GetArenaSprite("Gym"), new Color(0.70f, 0.73f, 0.79f, 1f));
            SpikeMetaVisualFactory.StretchFull(gymBg.rectTransform);
            var wash = SpikeMetaVisualFactory.CreateImage("ObsidianWash", fullBleed, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.045f, 0.052f, 0.068f, 0.66f));
            SpikeMetaVisualFactory.StretchFull(wash.rectTransform);
            var vignette = SpikeMetaVisualFactory.CreateImage("Vignette", fullBleed, SpikeMetaVisualFactory.GetEdgeVignetteSprite(), Color.white);
            SpikeMetaVisualFactory.StretchFull(vignette.rectTransform);

            topHudBar = new MetaTopHudBar(
                safe,
                Host,
                "TRAINING & BREAKTHROUGH",
                showBackButton: true,
                customBackAction: () => Host.NavigateBack(),
                showStoneBagButton: true);

            var leftStage = SpikeMetaVisualFactory.CreateFramedPanel("LeftTrainingStage", safe, SpikeMetaVisualFactory.PanelShowcase68, SpikeMetaVisualFactory.HairlineStrong, out _);
            leftStage.rectTransform.anchorMin = new Vector2(0f, 0.125f);
            leftStage.rectTransform.anchorMax = new Vector2(0.41f, 0.915f);
            leftStage.rectTransform.offsetMin = Vector2.zero;
            leftStage.rectTransform.offsetMax = Vector2.zero;

            trainingRig = new CharacterStageRig(
                leftStage.transform,
                "TrainingRig",
                new Vector2(0.50f, 0f),
                new Vector2(0f, 196f),
                new Vector2(420f, 490f),
                warmLighting: true,
                showCourtTape: true,
                watermarkFontSize: 150);

            charRarityBadge = new RarityBadgeWidget(leftStage.transform, "Rarity", new Vector2(52f, 34f), 16);
            charRarityBadge.Background.rectTransform.anchorMin = new Vector2(0f, 1f);
            charRarityBadge.Background.rectTransform.anchorMax = new Vector2(0f, 1f);
            charRarityBadge.Background.rectTransform.pivot = new Vector2(0f, 1f);
            charRarityBadge.Background.rectTransform.anchoredPosition = new Vector2(20f, -16f);

            charNameText = SpikeMetaVisualFactory.CreateText("Name", leftStage.transform, "K. TANAKA #07", 24, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleLeft);
            charNameText.rectTransform.anchorMin = new Vector2(0f, 1f);
            charNameText.rectTransform.anchorMax = new Vector2(1f, 1f);
            charNameText.rectTransform.offsetMin = new Vector2(84f, -54f);
            charNameText.rectTransform.offsetMax = new Vector2(-210f, -14f);

            charBtBadge = SpikeMetaVisualFactory.CreateFramedPanel("BtTierPill", leftStage.transform, new Color(0.94f, 0.71f, 0.30f, 0.20f), SpikeMetaVisualFactory.Gold, out _, pill: true, raycastTarget: false);
            charBtBadge.rectTransform.anchorMin = new Vector2(1f, 1f);
            charBtBadge.rectTransform.anchorMax = new Vector2(1f, 1f);
            charBtBadge.rectTransform.pivot = new Vector2(1f, 1f);
            charBtBadge.rectTransform.anchoredPosition = new Vector2(-152f, -18f);
            charBtBadge.rectTransform.sizeDelta = new Vector2(60f, 30f);
            charBtText = SpikeMetaVisualFactory.CreateText("Txt", charBtBadge.transform, "+0", 14, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleCenter);
            SpikeMetaVisualFactory.StretchFull(charBtText.rectTransform);

            var lvPill = SpikeMetaVisualFactory.CreateFramedPanel("LvPreviewPill", leftStage.transform, SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.Cyan, out _, pill: true, raycastTarget: false);
            lvPill.rectTransform.anchorMin = new Vector2(1f, 1f);
            lvPill.rectTransform.anchorMax = new Vector2(1f, 1f);
            lvPill.rectTransform.pivot = new Vector2(1f, 1f);
            lvPill.rectTransform.anchoredPosition = new Vector2(-18f, -18f);
            lvPill.rectTransform.sizeDelta = new Vector2(126f, 30f);
            levelPreviewPillText = SpikeMetaVisualFactory.CreateText("Txt", lvPill.transform, "LV.1", 12, FontStyle.Bold, SpikeMetaVisualFactory.Cyan, TextAnchor.MiddleCenter);
            SpikeMetaVisualFactory.StretchFull(levelPreviewPillText.rectTransform);

            totalAttributesText = SpikeMetaVisualFactory.CreateText("TotalAttr", leftStage.transform, "TOTAL ATTRIBUTES: 512", 13, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.MiddleLeft);
            totalAttributesText.rectTransform.anchorMin = new Vector2(0f, 1f);
            totalAttributesText.rectTransform.anchorMax = new Vector2(1f, 1f);
            totalAttributesText.rectTransform.offsetMin = new Vector2(20f, -80f);
            totalAttributesText.rectTransform.offsetMax = new Vector2(-20f, -56f);

            var btBox = SpikeMetaVisualFactory.CreateFramedPanel("BreakthroughBox", leftStage.transform, SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.HairlineStrong, out _);
            btBox.rectTransform.anchorMin = new Vector2(0.03f, 0.03f);
            btBox.rectTransform.anchorMax = new Vector2(0.97f, 0.27f);
            btBox.rectTransform.offsetMin = Vector2.zero;
            btBox.rectTransform.offsetMax = Vector2.zero;

            btBoxTitleText = SpikeMetaVisualFactory.CreateText("BtTitle", btBox.transform, "LIMIT BREAKTHROUGH  +0 → +1", 15, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleLeft);
            btBoxTitleText.rectTransform.anchorMin = new Vector2(0f, 0.74f);
            btBoxTitleText.rectTransform.anchorMax = new Vector2(0.68f, 0.96f);
            btBoxTitleText.rectTransform.offsetMin = new Vector2(16f, 0f);
            btBoxTitleText.rectTransform.offsetMax = Vector2.zero;

            var btOpenBagBtn = SpikeMetaVisualFactory.CreateStyledButton("BtOpenStoneBagBtn", btBox.transform, "VAULT (0) ›", SpikeMetaVisualFactory.PanelCharcoal, SpikeMetaVisualFactory.Cyan, SpikeMetaVisualFactory.Cyan, 11, out var btBagBg, out _, out btOpenBagBtnLabel);
            btBagBg.rectTransform.anchorMin = new Vector2(0.70f, 0.74f);
            btBagBg.rectTransform.anchorMax = new Vector2(0.97f, 0.95f);
            btBagBg.rectTransform.offsetMin = Vector2.zero;
            btBagBg.rectTransform.offsetMax = Vector2.zero;
            NightTicketButtonFX.Attach(btOpenBagBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Cyan);
            btOpenBagBtn.onClick.AddListener(() => Host.NavigateTo(MetaHubSceneId.InventoryBag));

            btMaterialReqText = SpikeMetaVisualFactory.CreateText("BtMatReq", btBox.transform, "", 12, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.MiddleLeft, wrap: true);
            btMaterialReqText.rectTransform.anchorMin = new Vector2(0f, 0.36f);
            btMaterialReqText.rectTransform.anchorMax = new Vector2(1f, 0.74f);
            btMaterialReqText.rectTransform.offsetMin = new Vector2(16f, 0f);
            btMaterialReqText.rectTransform.offsetMax = new Vector2(-16f, 0f);

            breakthroughBtn = SpikeMetaVisualFactory.CreateStyledButton("BreakthroughBtn", btBox.transform, "BREAKTHROUGH +1", SpikeMetaVisualFactory.PanelCharcoal, SpikeMetaVisualFactory.Gold, SpikeMetaVisualFactory.Gold, 15, out breakthroughBtnBg, out breakthroughBtnBorder, out breakthroughBtnLabel);
            breakthroughBtnBg.rectTransform.anchorMin = new Vector2(0.03f, 0.08f);
            breakthroughBtnBg.rectTransform.anchorMax = new Vector2(0.97f, 0.34f);
            breakthroughBtnBg.rectTransform.offsetMin = Vector2.zero;
            breakthroughBtnBg.rectTransform.offsetMax = Vector2.zero;
            NightTicketButtonFX.Attach(breakthroughBtn, NightButtonEffectKind.AuraPulse, SpikeMetaVisualFactory.Gold);
            breakthroughBtn.onClick.AddListener(HandleBreakthroughClicked);

            // Right Attribute Tuner Panel
            var rightTuner = SpikeMetaVisualFactory.CreateFramedPanel("Attribute_Upgrade_Panel", safe, SpikeMetaVisualFactory.PanelCharcoal, SpikeMetaVisualFactory.HairlineStrong, out _);
            rightTuner.rectTransform.anchorMin = new Vector2(0.425f, 0.125f);
            rightTuner.rectTransform.anchorMax = new Vector2(1f, 0.915f);
            rightTuner.rectTransform.offsetMin = Vector2.zero;
            rightTuner.rectTransform.offsetMax = Vector2.zero;

            poolRemainingHeaderText = SpikeMetaVisualFactory.CreateText("PoolRemainingTxt", rightTuner.transform, "ATTRIBUTE TRAINING TUNER   [ -10 / +10 ]", 19, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.LowerLeft);
            poolRemainingHeaderText.rectTransform.anchorMin = new Vector2(0f, 0.89f);
            poolRemainingHeaderText.rectTransform.anchorMax = new Vector2(0.84f, 0.98f);
            poolRemainingHeaderText.rectTransform.offsetMin = new Vector2(24f, 0f);
            poolRemainingHeaderText.rectTransform.offsetMax = Vector2.zero;

            poolRarityCapSubText = SpikeMetaVisualFactory.CreateText("PoolCapSubTxt", rightTuner.transform, "STAT CAP: 150", 13, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.UpperLeft);
            poolRarityCapSubText.rectTransform.anchorMin = new Vector2(0f, 0.81f);
            poolRarityCapSubText.rectTransform.anchorMax = new Vector2(0.84f, 0.89f);
            poolRarityCapSubText.rectTransform.offsetMin = new Vector2(24f, 0f);
            poolRarityCapSubText.rectTransform.offsetMax = Vector2.zero;

            labPoolRing = new CircularPoolRingWidget(rightTuner.transform, "LabPoolRing", 68f, symbolicOnly: false);
            labPoolRing.Root.anchorMin = new Vector2(1f, 1f);
            labPoolRing.Root.anchorMax = new Vector2(1f, 1f);
            labPoolRing.Root.pivot = new Vector2(1f, 1f);
            labPoolRing.Root.anchoredPosition = new Vector2(-22f, -12f);

            string[] statLabels = { "ATTACK", "DEFENSE", "SPEED", "JUMP" };
            for (int i = 0; i < 4; i++)
            {
                float yTop = 0.78f - i * 0.185f;
                tunerRows[i] = BuildTunerRow(rightTuner.transform, i, statLabels[i], yTop - 0.165f, yTop);
            }

            // Bottom Dual-Cost Settlement Bar
            var bottomBar = SpikeMetaVisualFactory.CreateFramedPanel("DualCostSettlementBar", safe, SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.HairlineStrong, out _);
            bottomBar.rectTransform.anchorMin = new Vector2(0f, 0.01f);
            bottomBar.rectTransform.anchorMax = new Vector2(1f, 0.11f);
            bottomBar.rectTransform.offsetMin = Vector2.zero;
            bottomBar.rectTransform.offsetMax = Vector2.zero;

            goldSettlementText = SpikeMetaVisualFactory.CreateText("GoldTxt", bottomBar.transform, "GOLD: 0 / 1,500", 14, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleLeft);
            goldSettlementText.rectTransform.anchorMin = new Vector2(0.02f, 0.1f);
            goldSettlementText.rectTransform.anchorMax = new Vector2(0.20f, 0.9f);
            goldSettlementText.rectTransform.offsetMin = Vector2.zero;
            goldSettlementText.rectTransform.offsetMax = Vector2.zero;

            expSettlementText = SpikeMetaVisualFactory.CreateText("ExpTxt", bottomBar.transform, "EXP: 0 / 600", 14, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleLeft);
            expSettlementText.rectTransform.anchorMin = new Vector2(0.21f, 0.1f);
            expSettlementText.rectTransform.anchorMax = new Vector2(0.40f, 0.9f);
            expSettlementText.rectTransform.offsetMin = Vector2.zero;
            expSettlementText.rectTransform.offsetMax = Vector2.zero;

            settlementStatusText = SpikeMetaVisualFactory.CreateText("Status", bottomBar.transform, "", 13, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.MiddleCenter, wrap: true);
            settlementStatusText.rectTransform.anchorMin = new Vector2(0.40f, 0.1f);
            settlementStatusText.rectTransform.anchorMax = new Vector2(0.69f, 0.9f);
            settlementStatusText.rectTransform.offsetMin = Vector2.zero;
            settlementStatusText.rectTransform.offsetMax = Vector2.zero;

            resetStepsBtn = SpikeMetaVisualFactory.CreateStyledButton("ResetBtn", bottomBar.transform, "RESET", SpikeMetaVisualFactory.PanelCharcoal, SpikeMetaVisualFactory.HairlineStrong, SpikeMetaVisualFactory.TextSecondary, 14, out var rstBg, out _, out _);
            rstBg.rectTransform.anchorMin = new Vector2(0.70f, 0.14f);
            rstBg.rectTransform.anchorMax = new Vector2(0.79f, 0.86f);
            rstBg.rectTransform.offsetMin = Vector2.zero;
            rstBg.rectTransform.offsetMax = Vector2.zero;
            NightTicketButtonFX.Attach(resetStepsBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.TextSecondary);
            resetStepsBtn.onClick.AddListener(() => { ResetPendingSteps(); Refresh(); });

            confirmUpgradeBtn = SpikeMetaVisualFactory.CreateStyledButton("ConfirmUpgradeBtn", bottomBar.transform, "CONFIRM UPGRADE", SpikeMetaVisualFactory.Gold, SpikeMetaVisualFactory.GoldBright, SpikeMetaVisualFactory.TicketInk, 16, out confirmUpgradeBg, out confirmUpgradeBorder, out confirmUpgradeLabel);
            confirmUpgradeBg.rectTransform.anchorMin = new Vector2(0.80f, 0.14f);
            confirmUpgradeBg.rectTransform.anchorMax = new Vector2(0.985f, 0.86f);
            confirmUpgradeBg.rectTransform.offsetMin = Vector2.zero;
            confirmUpgradeBg.rectTransform.offsetMax = Vector2.zero;
            NightTicketButtonFX.Attach(confirmUpgradeBtn, NightButtonEffectKind.FoilWave, SpikeMetaVisualFactory.Gold);
            confirmUpgradeBtn.onClick.AddListener(HandleConfirmUpgradeClicked);

            BuildBreakthroughBonusBanner(Root);
        }

        private TunerRowRefs BuildTunerRow(Transform parent, int statIndex, string label, float yMin, float yMax)
        {
            var card = SpikeMetaVisualFactory.CreateFramedPanel($"TunerRow_{label}", parent, SpikeMetaVisualFactory.PanelCharcoalLight, SpikeMetaVisualFactory.HairlineSoft, out _, raycastTarget: false);
            card.rectTransform.anchorMin = new Vector2(0.03f, yMin);
            card.rectTransform.anchorMax = new Vector2(0.97f, yMax);
            card.rectTransform.offsetMin = Vector2.zero;
            card.rectTransform.offsetMax = Vector2.zero;

            var barHost = SpikeMetaVisualFactory.CreateRect("BarHost", card.transform, new Vector2(0.025f, 0.12f), new Vector2(0.68f, 0.88f), Vector2.zero, Vector2.zero);
            var bar = new StatBarRowWidget(barHost, label, 400f, 42f, stretchToParent: true);
            bar.Root.anchorMin = new Vector2(0f, 0.5f);
            bar.Root.anchorMax = new Vector2(1f, 0.5f);
            bar.Root.pivot = new Vector2(0.5f, 0.5f);
            bar.Root.anchoredPosition = Vector2.zero;
            bar.Root.sizeDelta = new Vector2(0f, 42f);

            var maxBadge = SpikeMetaVisualFactory.CreateFramedPanel("MaxLevelBadge", card.transform, new Color(0.94f, 0.71f, 0.30f, 0.18f), SpikeMetaVisualFactory.Gold, out var maxBadgeBorder, pill: true, raycastTarget: false);
            maxBadge.rectTransform.anchorMin = new Vector2(0.70f, 0.68f);
            maxBadge.rectTransform.anchorMax = new Vector2(0.98f, 0.94f);
            maxBadge.rectTransform.offsetMin = Vector2.zero;
            maxBadge.rectTransform.offsetMax = Vector2.zero;
            var maxTxt = SpikeMetaVisualFactory.CreateText("Txt", maxBadge.transform, "MAX CAP", 10, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleCenter);
            SpikeMetaVisualFactory.StretchFull(maxTxt.rectTransform, 3f);

            var minusBtn = SpikeMetaVisualFactory.CreateStyledButton("Minus10Btn", card.transform, "-10", SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.HairlineStrong, Color.white, 15, out var mBg, out var mBorder, out var mLbl);
            mBg.rectTransform.anchorMin = new Vector2(0.70f, 0.14f);
            mBg.rectTransform.anchorMax = new Vector2(0.795f, 0.64f);
            mBg.rectTransform.offsetMin = Vector2.zero;
            mBg.rectTransform.offsetMax = Vector2.zero;
            NightTicketButtonFX.Attach(minusBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.TextSecondary);

            var stepCount = SpikeMetaVisualFactory.CreateText("StepVal", card.transform, "0", 16, FontStyle.Bold, SpikeMetaVisualFactory.TextMuted, TextAnchor.MiddleCenter);
            stepCount.rectTransform.anchorMin = new Vector2(0.80f, 0.14f);
            stepCount.rectTransform.anchorMax = new Vector2(0.88f, 0.64f);
            stepCount.rectTransform.offsetMin = Vector2.zero;
            stepCount.rectTransform.offsetMax = Vector2.zero;

            var plusBtn = SpikeMetaVisualFactory.CreateStyledButton("Plus10Btn", card.transform, "+10", SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.Gold, SpikeMetaVisualFactory.Gold, 15, out var pBg, out var pBorder, out var pLbl);
            pBg.rectTransform.anchorMin = new Vector2(0.885f, 0.14f);
            pBg.rectTransform.anchorMax = new Vector2(0.98f, 0.64f);
            pBg.rectTransform.offsetMin = Vector2.zero;
            pBg.rectTransform.offsetMax = Vector2.zero;
            NightTicketButtonFX.Attach(plusBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);

            int captured = statIndex;
            minusBtn.onClick.AddListener(() => AdjustStep(captured, -1));
            plusBtn.onClick.AddListener(() => AdjustStep(captured, +1));

            return new TunerRowRefs
            {
                bar = bar,
                minusBtn = minusBtn,
                minusBtnBg = mBg,
                minusBtnBorder = mBorder,
                minusBtnLabel = mLbl,
                plusBtn = plusBtn,
                plusBtnBg = pBg,
                plusBtnBorder = pBorder,
                plusBtnLabel = pLbl,
                maxBadge = maxBadge,
                maxBadgeBorder = maxBadgeBorder,
                maxBadgeText = maxTxt,
                stepCountText = stepCount
            };
        }

        private void BuildBreakthroughBonusBanner(RectTransform parent)
        {
            btResultBanner = SpikeMetaVisualFactory.CreateStretchRect("Overlay_BreakthroughBonusModal", parent);
            var dim = SpikeMetaVisualFactory.CreateImage("Dim", btResultBanner, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.02f, 0.03f, 0.05f, 0.86f), raycastTarget: true);
            SpikeMetaVisualFactory.StretchFull(dim.rectTransform);

            var card = SpikeMetaVisualFactory.CreateFramedPanel("BtBonusCard", btResultBanner, SpikeMetaVisualFactory.PanelModal96, SpikeMetaVisualFactory.Gold, out _);
            card.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            card.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            card.rectTransform.sizeDelta = new Vector2(580f, 320f);
            btResultModalAnimator = MetaModalEntranceAnimator.Attach(card.rectTransform, Vector2.zero);

            btResultBannerTitle = SpikeMetaVisualFactory.CreateText("Title", card.transform, "BREAKTHROUGH UNLOCKED!", 24, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleCenter);
            btResultBannerTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
            btResultBannerTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
            btResultBannerTitle.rectTransform.offsetMin = new Vector2(24f, -64f);
            btResultBannerTitle.rectTransform.offsetMax = new Vector2(-24f, -18f);

            btResultBannerBody = SpikeMetaVisualFactory.CreateText("Body", card.transform, "", 15, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleCenter, wrap: true);
            btResultBannerBody.lineSpacing = 1.32f;
            btResultBannerBody.rectTransform.anchorMin = new Vector2(0f, 0f);
            btResultBannerBody.rectTransform.anchorMax = new Vector2(1f, 1f);
            btResultBannerBody.rectTransform.offsetMin = new Vector2(28f, 92f);
            btResultBannerBody.rectTransform.offsetMax = new Vector2(-28f, -68f);

            var okBtn = SpikeMetaVisualFactory.CreateStyledButton("AwesomeBtn", card.transform, "CONTINUE", SpikeMetaVisualFactory.Gold, SpikeMetaVisualFactory.GoldBright, SpikeMetaVisualFactory.TicketInk, 16, out var okBg, out _, out _);
            okBg.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            okBg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            okBg.rectTransform.pivot = new Vector2(0.5f, 0f);
            okBg.rectTransform.anchoredPosition = new Vector2(0f, 22f);
            okBg.rectTransform.sizeDelta = new Vector2(220f, 52f);
            NightTicketButtonFX.Attach(okBtn, NightButtonEffectKind.FoilWave, SpikeMetaVisualFactory.Gold);
            okBtn.onClick.AddListener(() => btResultBanner.gameObject.SetActive(false));
            btResultBanner.gameObject.SetActive(false);
        }

        private void ResetPendingSteps()
        {
            pendingAtk = pendingDef = pendingSpd = pendingJmp = 0;
        }

        private void AdjustStep(int statIndex, int delta)
        {
            if (delta == 0) return;
            SpikeMetaDataService svc = Host.DataService;
            OwnedCharacterData owned = svc.GetOwnedCharacter(Host.SelectedCharacterId);
            if (owned == null) return;

            if (delta < 0)
            {
                switch (statIndex)
                {
                    case 0: pendingAtk = Mathf.Max(0, pendingAtk + delta); break;
                    case 1: pendingDef = Mathf.Max(0, pendingDef + delta); break;
                    case 2: pendingSpd = Mathf.Max(0, pendingSpd + delta); break;
                    case 3: pendingJmp = Mathf.Max(0, pendingJmp + delta); break;
                }
            }
            else
            {
                UpgradePreviewResult preview = svc.PreviewUpgrade(owned.characterId, pendingAtk, pendingDef, pendingSpd, pendingJmp);
                switch (statIndex)
                {
                    case 0: if (preview.canAddAttackStep) pendingAtk++; break;
                    case 1: if (preview.canAddDefenseStep) pendingDef++; break;
                    case 2: if (preview.canAddSpeedStep) pendingSpd++; break;
                    case 3: if (preview.canAddJumpStep) pendingJmp++; break;
                }
            }
            Refresh();
        }

        private void HandleConfirmUpgradeClicked()
        {
            SpikeMetaDataService svc = Host.DataService;
            if (!svc.TryCommitUpgrade(Host.SelectedCharacterId, pendingAtk, pendingDef, pendingSpd, pendingJmp, out var summary))
            {
                SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Error);
                if (summary.totalSteps > 0)
                {
                    Host.ShowResourceWarning(
                        "INSUFFICIENT RESOURCES",
                        $"{summary.blockReason}\nEarn Gold & Upgrade EXP by clearing PvE Stages!",
                        "PLAY PvE STAGES",
                        () => Host.NavigateTo(MetaHubSceneId.PvEStageSelect));
                }
                return;
            }

            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.UpgradeCommit);
            ResetPendingSteps();
            Refresh();
        }

        private void HandleBreakthroughClicked()
        {
            SpikeMetaDataService svc = Host.DataService;
            if (!svc.TryBreakthroughCharacter(Host.SelectedCharacterId, out BreakthroughResult bt))
            {
                SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Error);
                Host.ShowResourceWarning(
                    "BREAKTHROUGH MATERIAL NEEDED",
                    $"{bt.errorMessage}\nChiêu mộ tại Shop hoặc ghép 3 đá nhỏ → 1 đá lớn (100%) trong Kho Đá!",
                    "OPEN STONE VAULT",
                    () => Host.NavigateTo(MetaHubSceneId.InventoryBag));
                return;
            }

            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Breakthrough);
            btResultBanner.gameObject.SetActive(true);
            if (btResultModalAnimator != null) btResultModalAnimator.PlayEntrance();
            btResultBannerTitle.text = $"BREAKTHROUGH +{bt.newTier} UNLOCKED!";
            btResultBannerBody.text =
                $"Consumed 1 × [{bt.materialKey}]   (Remaining: {bt.remainingMaterialCount})\n\n" +
                $"<color=#63D297>ATK +{bt.addedAttack}     DEF +{bt.addedDefense}     SPD +{bt.addedSpeed}     JMP +{bt.addedJump}</color>\n" +
                $"<size=13><color=#8A919B>Permanent attributes & stat caps increased by +{bt.totalPointsAdded} total points!</color></size>";
            Refresh();
        }

        public override void Refresh()
        {
            SpikeMetaDataService svc = Host.DataService;
            BaseDataRoot baseData = svc.BaseData;
            PlayerSaveData save = svc.PlayerData;
            topHudBar.Refresh(svc);

            if (string.IsNullOrEmpty(Host.SelectedCharacterId) || !svc.IsCharacterOwned(Host.SelectedCharacterId))
            {
                Host.SelectedCharacterId = save.equippedCharacterId;
            }
            if (!string.Equals(boundCharId, Host.SelectedCharacterId, StringComparison.Ordinal))
            {
                boundCharId = Host.SelectedCharacterId;
                ResetPendingSteps();
            }

            OwnedCharacterData owned = svc.GetOwnedCharacter(boundCharId);
            CharacterBaseData cb = baseData.GetCharacter(boundCharId);
            if (owned == null || cb == null) return;

            Color tierColor = SpikeMetaVisualFactory.ResolveRarityColor(baseData, cb.rarity);
            UpgradePreviewResult preview = svc.PreviewUpgrade(boundCharId, pendingAtk, pendingDef, pendingSpd, pendingJmp);
            int stepSize = preview.stepSize > 0 ? preview.stepSize : SpikeMetaDataService.UpgradeStepPoints;

            trainingRig.Bind(cb.spritePose, $"LV.{preview.projectedLevel}", warmLighting: true, mirrorX: false);
            charRarityBadge.Bind(baseData, cb.rarity);
            charNameText.text = $"{cb.name}  <color=#8A919B>#{cb.jerseyNumber:00}</color>";
            charBtText.text = $"+{owned.breakthroughTier}";
            levelPreviewPillText.text = preview.totalSteps > 0
                ? $"LV.{owned.level} → <color=#63D297>LV.{preview.projectedLevel}</color>"
                : $"LV.{owned.level}";

            int curTotal = owned.attack + owned.defense + owned.speed + owned.jump;
            int projTotal = preview.projectedAttack + preview.projectedDefense + preview.projectedSpeed + preview.projectedJump;
            totalAttributesText.text = preview.pointsSpentInPreview > 0
                ? $"TOTAL: {curTotal} → <color=#F0B64C>{projTotal} (+{preview.pointsSpentInPreview})</color>"
                : $"TOTAL ATTRIBUTES: {curTotal}";

            labPoolRing.BindPool(preview.currentSpentPoints, preview.maxPoolPoints, tierColor, preview.pointsSpentInPreview);
            poolRarityCapSubText.text = $"TIER [{cb.rarity.ToUpperInvariant()}] STAT CAP: {preview.perStatPointCap} (MAX {GlobalAttributeScaleCap})  •  POOL REMAINING: {preview.projectedRemainingPoints}/{preview.maxPoolPoints}";

            int maxTier = baseData.matchRules != null ? baseData.matchRules.maxBreakthroughTier : 5;
            int matOwned = svc.GetMaterialCount(cb.MaterialKey);
            if (btOpenBagBtnLabel != null)
            {
                btOpenBagBtnLabel.text = $"VAULT ({InventoryBagView.CountTotalOwnedStones(svc)}) ›";
            }

            if (owned.breakthroughTier >= maxTier)
            {
                btBoxTitleText.text = $"LIMIT BREAKTHROUGH   MAX +{maxTier}";
                btMaterialReqText.text = $"[{cb.MaterialKey}] Owned: {matOwned} • Maximum breakthrough unlocked!";
                breakthroughBtn.interactable = false;
                breakthroughBtnBg.color = SpikeMetaVisualFactory.DisabledSurface;
                breakthroughBtnLabel.text = $"MAX +{maxTier}";
            }
            else
            {
                int nextTier = owned.breakthroughTier + 1;
                btBoxTitleText.text = $"LIMIT BREAKTHROUGH   +{owned.breakthroughTier} → +{nextTier}";
                btMaterialReqText.text = $"Required: 1× [{cb.MaterialKey}] (Owned: <color=#F0B64C>{matOwned}</color>)";
                bool canBt = matOwned >= 1;
                breakthroughBtn.interactable = true;
                breakthroughBtnBg.color = canBt ? new Color(0.10f, 0.26f, 0.19f, 0.92f) : SpikeMetaVisualFactory.PanelCharcoal;
                breakthroughBtnBorder.color = canBt ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.HairlineSoft;
                breakthroughBtnLabel.text = canBt ? $"BREAKTHROUGH +{nextTier}" : $"NEED 1× [{cb.MaterialKey}]";
            }

            int[] curVals = { owned.attack, owned.defense, owned.speed, owned.jump };
            int[] effectiveCaps = { preview.effectiveAttackCap, preview.effectiveDefenseCap, preview.effectiveSpeedCap, preview.effectiveJumpCap };
            int[] projPointStats = { preview.projectedPointAttack, preview.projectedPointDefense, preview.projectedPointSpeed, preview.projectedPointJump };
            int[] stepCounts = { pendingAtk, pendingDef, pendingSpd, pendingJmp };
            bool[] canAddSteps = { preview.canAddAttackStep, preview.canAddDefenseStep, preview.canAddSpeedStep, preview.canAddJumpStep };

            for (int i = 0; i < 4; i++)
            {
                TunerRowRefs r = tunerRows[i];
                int pendingPoints = stepCounts[i] * stepSize;
                r.bar.Bind(curVals[i], effectiveCaps[i], pendingPoints, null, GlobalAttributeScaleCap, showGlobalMaxRef: true);

                if (projPointStats[i] >= preview.perStatPointCap)
                {
                    r.maxBadge.gameObject.SetActive(true);
                    r.maxBadgeText.text = $"CAP ({preview.perStatPointCap})";
                }
                else if (preview.projectedRemainingPoints < stepSize)
                {
                    r.maxBadge.gameObject.SetActive(true);
                    r.maxBadgeText.text = "POOL MAX";
                }
                else
                {
                    r.maxBadge.gameObject.SetActive(false);
                }

                bool canMinus = stepCounts[i] > 0;
                bool canPlus = canAddSteps[i];
                r.minusBtn.interactable = canMinus;
                r.minusBtnBg.color = canMinus ? SpikeMetaVisualFactory.PanelCharcoalDeep : SpikeMetaVisualFactory.DisabledSurface;
                r.minusBtnLabel.color = canMinus ? Color.white : SpikeMetaVisualFactory.TextMuted;

                r.plusBtn.interactable = canPlus;
                r.plusBtnBg.color = canPlus ? SpikeMetaVisualFactory.PanelCharcoalDeep : SpikeMetaVisualFactory.DisabledSurface;
                r.plusBtnLabel.color = canPlus ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.TextMuted;

                r.stepCountText.text = pendingPoints > 0 ? $"+{pendingPoints}" : "0";
                r.stepCountText.color = pendingPoints > 0 ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.TextMuted;
            }

            bool enoughGold = save.gold >= preview.goldCost;
            bool enoughExp = save.upgradeExp >= preview.upgradeExpCost;
            string goldCol = (!enoughGold && preview.totalSteps > 0) ? "#E45858" : "#F0B64C";
            string expCol = (!enoughExp && preview.totalSteps > 0) ? "#E45858" : "#63D297";

            goldSettlementText.text = $"GOLD: <color={goldCol}>{preview.goldCost:N0}</color> / {save.gold:N0}";
            expSettlementText.text = $"EXP: <color={expCol}>{preview.upgradeExpCost:N0}</color> / {save.upgradeExp:N0}";
            resetStepsBtn.interactable = preview.totalSteps > 0;

            if (preview.totalSteps <= 0)
            {
                bool exhausted = preview.currentRemainingPoints < stepSize;
                settlementStatusText.text = exhausted ? "POOL MAX REACHED" : "SELECT [-10 / +10] STEPS";
                confirmUpgradeBtn.interactable = false;
                confirmUpgradeBg.color = SpikeMetaVisualFactory.DisabledSurface;
                confirmUpgradeLabel.color = SpikeMetaVisualFactory.TextMuted;
                confirmUpgradeLabel.text = exhausted ? "POOL MAX" : "SELECT STEPS";
            }
            else if (!enoughGold || !enoughExp)
            {
                settlementStatusText.text = "INSUFFICIENT GOLD / EXP";
                settlementStatusText.color = SpikeMetaVisualFactory.Crimson;
                confirmUpgradeBtn.interactable = true;
                confirmUpgradeBg.color = SpikeMetaVisualFactory.CrimsonDisabledSurface;
                confirmUpgradeLabel.color = Color.white;
                confirmUpgradeLabel.text = "NEED RESOURCES";
            }
            else
            {
                settlementStatusText.text = $"READY: +{preview.pointsSpentInPreview} PTS";
                settlementStatusText.color = SpikeMetaVisualFactory.Emerald;
                confirmUpgradeBtn.interactable = true;
                confirmUpgradeBg.color = SpikeMetaVisualFactory.Gold;
                confirmUpgradeLabel.color = SpikeMetaVisualFactory.TicketInk;
                confirmUpgradeLabel.text = $"CONFIRM (+{preview.pointsSpentInPreview})";
            }
        }
    }
}

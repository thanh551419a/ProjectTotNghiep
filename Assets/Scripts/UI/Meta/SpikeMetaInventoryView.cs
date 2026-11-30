using System;
using System.Collections.Generic;
using Spike.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Spike.UI.Meta
{
    // =========================================================================
    // SCENE 07 — INVENTORY · STONE VAULT (Layout C Categorized Lanes +
    //            100% Deterministic 3 -> 1 Stone Fusion Workbench)
    // =========================================================================
    public sealed class InventoryBagView : MetaSceneViewBase
    {
        public override MetaHubSceneId SceneId => MetaHubSceneId.InventoryBag;

        private enum StoneFilterMode
        {
            All = 0,
            OwnedOnly = 1,
            CraftableOnly = 2
        }

        private sealed class StoneCardRefs
        {
            public string materialKey;
            public int laneIndex;
            public Button button;
            public NightTicketButtonFX fx;
            public Image bg;
            public Image border;
            public RarityBadgeWidget rarityBadge;
            public Image qtyPillBg;
            public Image qtyPillBorder;
            public Text qtyPillText;
            public Image fuseReadyTagBg;
            public Image crystalHalo;
            public Image crystalDiamond;
            public Image crystalSparkle;
            public Text stoneCodeText;
            public Text compatibleSummaryText;
        }

        private sealed class CompatibleAthleteRowRefs
        {
            public GameObject rootGo;
            public Image bg;
            public Image border;
            public Image miniHalo;
            public Image silhouette;
            public Text nameText;
            public Text statusText;
            public Button actionBtn;
            public Image actionBtnBg;
            public Image actionBtnBorder;
            public Text actionBtnLabel;
            public string boundCharacterId;
            public bool boundOwned;
        }

        private MetaTopHudBar topHudBar;
        private Text summaryStatsText;

        private Image filterAllBg, filterAllBorder;
        private Text filterAllLabel;
        private Image filterOwnedBg, filterOwnedBorder;
        private Text filterOwnedLabel;
        private Image filterFuseBg, filterFuseBorder;
        private Text filterFuseLabel;

        private StoneFilterMode filterMode = StoneFilterMode.All;
        private string selectedMaterialKey;
        private int fusionBatchCount = 1;
        private string lastFusionFeedbackMessage;

        // Layout C: 3 Categorized Horizontal Lanes inside Left Vault
        private RectTransform lanesScrollContent;
        private readonly GameObject[] laneSectionRoots = new GameObject[3];
        private readonly RectTransform[] laneGrids = new RectTransform[3];
        private RectTransform emptyFilterStateRoot;
        private readonly List<StoneCardRefs> stoneCards = new List<StoneCardRefs>();

        // Right Panel: Stone Inspector + 3->1 (100%) Stone Fusion Workbench + Compatible Athletes
        private Image inspectorPanelBg;
        private Image inspectorPanelBorder;
        private RarityBadgeWidget inspectorRarityBadge;
        private Text inspectorTitleText;
        private Text inspectorOwnedQtyText;
        private Text inspectorRuleBodyText;

        // 3 -> 1 Stone Fusion Workbench
        private Image fusionBoxBorder;
        private Text fusionRecipeTitleText;
        private RarityBadgeWidget fusionSrcBadge;
        private Text fusionSrcCountText;
        private RarityBadgeWidget fusionDstBadge;
        private Text fusionDstCountText;
        private Button fusionMinusBtn;
        private Button fusionPlusBtn;
        private Button fusionMaxBtn;
        private Text fusionBatchText;
        private Button fuseActionBtn;
        private Image fuseActionBg;
        private Image fuseActionBorder;
        private Text fuseActionLabel;
        private Text fusionStatusFeedbackText;

        private Text compatibleHeaderText;
        private RectTransform compatibleListContent;
        private readonly List<CompatibleAthleteRowRefs> athleteRows = new List<CompatibleAthleteRowRefs>();

        public static int CountTotalOwnedStones(SpikeMetaDataService svc)
        {
            if (svc == null) return 0;
            List<BreakthroughStoneSlotInfo> slots = svc.GetBreakthroughStoneInventory();
            if (slots == null) return 0;
            int total = 0;
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i] != null && slots[i].ownedCount > 0)
                {
                    total += slots[i].ownedCount;
                }
            }
            return total;
        }

        protected override void BuildLayout(RectTransform fullBleed, RectTransform safe)
        {
            var gymBg = SpikeMetaVisualFactory.CreateImage("InventoryGymBg", fullBleed, SpikeMetaVisualFactory.GetArenaSprite("Gym"), new Color(0.68f, 0.72f, 0.78f, 1f));
            SpikeMetaVisualFactory.StretchFull(gymBg.rectTransform);

            var wash = SpikeMetaVisualFactory.CreateImage("ObsidianWash", fullBleed, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.045f, 0.052f, 0.068f, 0.68f));
            SpikeMetaVisualFactory.StretchFull(wash.rectTransform);

            var vignette = SpikeMetaVisualFactory.CreateImage("EdgeVignette", fullBleed, SpikeMetaVisualFactory.GetEdgeVignetteSprite(), Color.white);
            SpikeMetaVisualFactory.StretchFull(vignette.rectTransform);

            topHudBar = new MetaTopHudBar(safe, Host, "STONE VAULT  •  3→1 FUSION", showBackButton: true, customBackAction: null, showStoneBagButton: false);

            // Top Filter & Summary Strip (0.855 .. 0.915)
            var topStrip = SpikeMetaVisualFactory.CreateFramedPanel(
                "InventorySummaryFilterStrip",
                safe,
                SpikeMetaVisualFactory.PanelCharcoal,
                SpikeMetaVisualFactory.HairlineSoft,
                out _);
            topStrip.rectTransform.anchorMin = new Vector2(0f, 0.852f);
            topStrip.rectTransform.anchorMax = new Vector2(1f, 0.916f);
            topStrip.rectTransform.offsetMin = Vector2.zero;
            topStrip.rectTransform.offsetMax = Vector2.zero;

            var stripGem = SpikeMetaVisualFactory.CreateIcon("GemIcon", topStrip.transform, MetaIconKind.Sparkle, SpikeMetaVisualFactory.Gold, new Vector2(20f, 20f));
            stripGem.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            stripGem.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            stripGem.rectTransform.anchoredPosition = new Vector2(22f, 0f);

            summaryStatsText = SpikeMetaVisualFactory.CreateText(
                "SummaryTxt",
                topStrip.transform,
                "TOTAL STONES: 0  •  OWNED TIERS: 0/13",
                15,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TextPrimary,
                TextAnchor.MiddleLeft);
            summaryStatsText.rectTransform.anchorMin = Vector2.zero;
            summaryStatsText.rectTransform.anchorMax = Vector2.one;
            summaryStatsText.rectTransform.offsetMin = new Vector2(44f, 0f);
            summaryStatsText.rectTransform.offsetMax = new Vector2(-560f, 0f);

            BuildFilterChip(topStrip.transform, "FilterAllBtn", "TẤT CẢ (13)", -378f, 168f, StoneFilterMode.All, out filterAllBg, out filterAllBorder, out filterAllLabel);
            BuildFilterChip(topStrip.transform, "FilterOwnedBtn", "ĐANG CÓ (>0)", -198f, 172f, StoneFilterMode.OwnedOnly, out filterOwnedBg, out filterOwnedBorder, out filterOwnedLabel);
            BuildFilterChip(topStrip.transform, "FilterFuseBtn", "GHÉP ĐƯỢC (≥3)", -14f, 176f, StoneFilterMode.CraftableOnly, out filterFuseBg, out filterFuseBorder, out filterFuseLabel);

            // -----------------------------------------------------------------
            // LEFT PANEL (0.00 .. 0.60): LAYOUT C — 3 CATEGORIZED TIER LANES
            // -----------------------------------------------------------------
            var lanesPanel = SpikeMetaVisualFactory.CreateFramedPanel(
                "StoneCategorizedLanesPanel",
                safe,
                SpikeMetaVisualFactory.PanelCharcoal,
                SpikeMetaVisualFactory.HairlineStrong,
                out _);
            lanesPanel.rectTransform.anchorMin = new Vector2(0f, 0.01f);
            lanesPanel.rectTransform.anchorMax = new Vector2(0.60f, 0.840f);
            lanesPanel.rectTransform.offsetMin = Vector2.zero;
            lanesPanel.rectTransform.offsetMax = Vector2.zero;

            var scrollGo = new GameObject("CategorizedLanesScroll", typeof(RectTransform), typeof(ScrollRect), typeof(Image), typeof(Mask));
            scrollGo.transform.SetParent(lanesPanel.transform, false);
            var scrollRt = scrollGo.GetComponent<RectTransform>();
            SpikeMetaVisualFactory.StretchFull(scrollRt, 14f);
            scrollGo.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);
            scrollGo.GetComponent<Mask>().showMaskGraphic = false;

            lanesScrollContent = SpikeMetaVisualFactory.CreateAnchoredRect("Content", scrollRt, new Vector2(0f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 760f));
            lanesScrollContent.anchorMin = new Vector2(0f, 1f);
            lanesScrollContent.anchorMax = new Vector2(1f, 1f);
            var lanesVLayout = lanesScrollContent.gameObject.AddComponent<VerticalLayoutGroup>();
            lanesVLayout.spacing = 14f;
            lanesVLayout.padding = new RectOffset(4, 4, 2, 10);
            lanesVLayout.childControlWidth = true;
            lanesVLayout.childControlHeight = true;
            lanesVLayout.childForceExpandWidth = true;
            lanesVLayout.childForceExpandHeight = false;
            lanesScrollContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            BuildCategoryLane(lanesScrollContent, 0, "PHÂN LOẠI I  •  HẠNG CAO CẤP (S · A+ · A · A-)", SpikeMetaVisualFactory.Gold);
            BuildCategoryLane(lanesScrollContent, 1, "PHÂN LOẠI II  •  HẠNG TRUNG CẤP (B+ · B · B- · C+)", SpikeMetaVisualFactory.Cyan);
            BuildCategoryLane(lanesScrollContent, 2, "PHÂN LOẠI III  •  HẠNG KHỞI ĐẦU (C · C- · D+ · D · D-)", SpikeMetaVisualFactory.TextSecondary);

            var scroll = scrollGo.GetComponent<ScrollRect>();
            scroll.viewport = scrollRt;
            scroll.content = lanesScrollContent;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 32f;

            emptyFilterStateRoot = SpikeMetaVisualFactory.CreateStretchRect("EmptyOwnedState", lanesPanel.transform, 40f, 60f, 40f, 60f);
            var emptyTxt = SpikeMetaVisualFactory.CreateText(
                "EmptyMsg",
                emptyFilterStateRoot,
                "<color=#F0B64C>KHÔNG CÓ ĐÁ PHÙ HỢP BỘ LỌC</color>\nChiêu mộ trùng cầu thủ tại SHOP (Scout ×1 / ×10) để tích lũy đá và ghép 3 → 1 (100%)!",
                16,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TextSecondary,
                TextAnchor.MiddleCenter,
                wrap: true);
            emptyTxt.lineSpacing = 1.35f;
            emptyTxt.rectTransform.anchorMin = new Vector2(0.5f, 0.56f);
            emptyTxt.rectTransform.anchorMax = new Vector2(0.5f, 0.56f);
            emptyTxt.rectTransform.sizeDelta = new Vector2(680f, 100f);

            var emptyGoShopBtn = SpikeMetaVisualFactory.CreateStyledButton(
                "EmptyGoShopBtn",
                emptyFilterStateRoot,
                "ĐẾN SHOP CHIÊU MỘ NGAY ›",
                SpikeMetaVisualFactory.Gold,
                SpikeMetaVisualFactory.GoldBright,
                SpikeMetaVisualFactory.TicketInk,
                15,
                out var emptyShopBg,
                out _,
                out _);
            emptyShopBg.rectTransform.anchorMin = new Vector2(0.5f, 0.36f);
            emptyShopBg.rectTransform.anchorMax = new Vector2(0.5f, 0.36f);
            emptyShopBg.rectTransform.sizeDelta = new Vector2(280f, 50f);
            NightTicketButtonFX.Attach(emptyGoShopBtn, NightButtonEffectKind.FoilWave, SpikeMetaVisualFactory.Gold);
            emptyGoShopBtn.onClick.AddListener(() => Host.NavigateTo(MetaHubSceneId.ShopScouting));
            emptyFilterStateRoot.gameObject.SetActive(false);

            // -----------------------------------------------------------------
            // RIGHT PANEL (0.615 .. 1.00): INSPECTOR + 3->1 (100%) FUSION WORKBENCH
            // -----------------------------------------------------------------
            BuildRightInspectorAndFusionWorkbench(safe);
        }

        private void BuildFilterChip(
            Transform parent,
            string name,
            string label,
            float rightX,
            float width,
            StoneFilterMode mode,
            out Image bgOut,
            out Image borderOut,
            out Text lblOut)
        {
            var btn = SpikeMetaVisualFactory.CreateStyledButton(
                name,
                parent,
                label,
                SpikeMetaVisualFactory.PanelCharcoalDeep,
                SpikeMetaVisualFactory.HairlineSoft,
                SpikeMetaVisualFactory.TextSecondary,
                12,
                out bgOut,
                out borderOut,
                out lblOut);
            bgOut.rectTransform.anchorMin = new Vector2(1f, 0.5f);
            bgOut.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            bgOut.rectTransform.pivot = new Vector2(1f, 0.5f);
            bgOut.rectTransform.anchoredPosition = new Vector2(rightX, 0f);
            bgOut.rectTransform.sizeDelta = new Vector2(width, 36f);
            NightTicketButtonFX.Attach(btn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);
            btn.onClick.AddListener(() =>
            {
                filterMode = mode;
                Refresh();
            });
        }

        private void BuildCategoryLane(Transform contentParent, int laneIndex, string laneTitle, Color accentColor)
        {
            var sectionGo = new GameObject($"CategoryLane_{laneIndex}", typeof(RectTransform), typeof(VerticalLayoutGroup));
            sectionGo.transform.SetParent(contentParent, false);
            laneSectionRoots[laneIndex] = sectionGo;

            var secV = sectionGo.GetComponent<VerticalLayoutGroup>();
            secV.spacing = 8f;
            secV.childControlWidth = true;
            secV.childControlHeight = true;
            secV.childForceExpandWidth = true;
            secV.childForceExpandHeight = false;

            // Lane Header Bar
            var hdrBar = SpikeMetaVisualFactory.CreateFramedPanel(
                "LaneHeader",
                sectionGo.transform,
                new Color(0.08f, 0.09f, 0.11f, 0.80f),
                SpikeMetaVisualFactory.HairlineSoft,
                out _,
                raycastTarget: false);
            var hdrLe = hdrBar.gameObject.AddComponent<LayoutElement>();
            hdrLe.preferredHeight = 32f;

            var leftBar = SpikeMetaVisualFactory.CreateImage("Accent", hdrBar.transform, SpikeMetaVisualFactory.GetWhiteSprite(), accentColor);
            leftBar.rectTransform.anchorMin = new Vector2(0f, 0f);
            leftBar.rectTransform.anchorMax = new Vector2(0f, 1f);
            leftBar.rectTransform.offsetMin = new Vector2(0f, 4f);
            leftBar.rectTransform.offsetMax = new Vector2(3.5f, -4f);

            var titleTxt = SpikeMetaVisualFactory.CreateText("Title", hdrBar.transform, laneTitle, 13, FontStyle.Bold, accentColor, TextAnchor.MiddleLeft);
            SpikeMetaVisualFactory.StretchFull(titleTxt.rectTransform, 14f);

            // 5-Column Responsive Grid inside Lane
            var gridGo = new GameObject("LaneGrid", typeof(RectTransform), typeof(GridLayoutGroup));
            gridGo.transform.SetParent(sectionGo.transform, false);
            var gridRt = gridGo.GetComponent<RectTransform>();
            laneGrids[laneIndex] = gridRt;

            var grid = gridGo.GetComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 5;
            grid.cellSize = new Vector2(188f, 152f);
            grid.spacing = new Vector2(10f, 10f);
            grid.padding = new RectOffset(2, 2, 2, 2);
        }

        private void BuildRightInspectorAndFusionWorkbench(RectTransform safe)
        {
            inspectorPanelBg = SpikeMetaVisualFactory.CreateFramedPanel(
                "SelectedStoneInspectorPanel",
                safe,
                SpikeMetaVisualFactory.PanelCharcoalDeep,
                SpikeMetaVisualFactory.HairlineStrong,
                out inspectorPanelBorder);
            inspectorPanelBg.rectTransform.anchorMin = new Vector2(0.615f, 0.01f);
            inspectorPanelBg.rectTransform.anchorMax = new Vector2(1f, 0.840f);
            inspectorPanelBg.rectTransform.offsetMin = Vector2.zero;
            inspectorPanelBg.rectTransform.offsetMax = Vector2.zero;

            // 1. Top Selected Stone Header (0.83 .. 0.98)
            inspectorRarityBadge = new RarityBadgeWidget(inspectorPanelBg.transform, "InspRarity", new Vector2(50f, 32f), 16);
            inspectorRarityBadge.Background.rectTransform.anchorMin = new Vector2(0f, 1f);
            inspectorRarityBadge.Background.rectTransform.anchorMax = new Vector2(0f, 1f);
            inspectorRarityBadge.Background.rectTransform.pivot = new Vector2(0f, 1f);
            inspectorRarityBadge.Background.rectTransform.anchoredPosition = new Vector2(20f, -14f);

            inspectorTitleText = SpikeMetaVisualFactory.CreateText("InspTitle", inspectorPanelBg.transform, "STONE  WS - S", 21, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleLeft);
            inspectorTitleText.rectTransform.anchorMin = new Vector2(0f, 0.91f);
            inspectorTitleText.rectTransform.anchorMax = new Vector2(0.66f, 0.985f);
            inspectorTitleText.rectTransform.offsetMin = new Vector2(80f, 0f);
            inspectorTitleText.rectTransform.offsetMax = Vector2.zero;

            inspectorOwnedQtyText = SpikeMetaVisualFactory.CreateText("OwnedQty", inspectorPanelBg.transform, "OWNED: 0", 16, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleRight);
            inspectorOwnedQtyText.rectTransform.anchorMin = new Vector2(0.65f, 0.91f);
            inspectorOwnedQtyText.rectTransform.anchorMax = new Vector2(1f, 0.985f);
            inspectorOwnedQtyText.rectTransform.offsetMin = Vector2.zero;
            inspectorOwnedQtyText.rectTransform.offsetMax = new Vector2(-20f, 0f);

            inspectorRuleBodyText = SpikeMetaVisualFactory.CreateText(
                "RuleTxt",
                inspectorPanelBg.transform,
                "Đột phá +1 bậc (tối đa +5) cho mọi cầu thủ WS cùng hạng.",
                12,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TextSecondary,
                TextAnchor.MiddleLeft,
                wrap: true);
            inspectorRuleBodyText.rectTransform.anchorMin = new Vector2(0f, 0.83f);
            inspectorRuleBodyText.rectTransform.anchorMax = new Vector2(1f, 0.91f);
            inspectorRuleBodyText.rectTransform.offsetMin = new Vector2(20f, 0f);
            inspectorRuleBodyText.rectTransform.offsetMax = new Vector2(-20f, 0f);

            // -----------------------------------------------------------------
            // 2. STONE FUSION WORKBENCH: 3 SMALLER -> 1 NEXT-TIER (100% RATE)
            //    (0.45 .. 0.82)
            // -----------------------------------------------------------------
            var fusionBox = SpikeMetaVisualFactory.CreateFramedPanel(
                "StoneFusionWorkbench",
                inspectorPanelBg.transform,
                new Color(0.05f, 0.06f, 0.08f, 0.92f),
                SpikeMetaVisualFactory.Gold,
                out fusionBoxBorder,
                raycastTarget: false);
            fusionBox.rectTransform.anchorMin = new Vector2(0.035f, 0.445f);
            fusionBox.rectTransform.anchorMax = new Vector2(0.965f, 0.820f);
            fusionBox.rectTransform.offsetMin = Vector2.zero;
            fusionBox.rectTransform.offsetMax = Vector2.zero;

            fusionRecipeTitleText = SpikeMetaVisualFactory.CreateText(
                "FusionHdr",
                fusionBox.transform,
                "HỢP NHẤT ĐÁ  •  3 ĐÁ NHỎ → 1 ĐÁ LỚN (TỈ LỆ 100%)",
                12,
                FontStyle.Bold,
                SpikeMetaVisualFactory.Gold,
                TextAnchor.MiddleLeft);
            fusionRecipeTitleText.rectTransform.anchorMin = new Vector2(0f, 0.82f);
            fusionRecipeTitleText.rectTransform.anchorMax = new Vector2(1f, 0.97f);
            fusionRecipeTitleText.rectTransform.offsetMin = new Vector2(14f, 0f);
            fusionRecipeTitleText.rectTransform.offsetMax = new Vector2(-14f, 0f);

            // Recipe Visual Row: [Source 3x] ---> 100% ---> [Target 1x]
            var srcBox = SpikeMetaVisualFactory.CreateFramedPanel("SrcSlot", fusionBox.transform, SpikeMetaVisualFactory.PanelCharcoal, SpikeMetaVisualFactory.HairlineSoft, out _, raycastTarget: false);
            srcBox.rectTransform.anchorMin = new Vector2(0.04f, 0.46f);
            srcBox.rectTransform.anchorMax = new Vector2(0.41f, 0.80f);
            srcBox.rectTransform.offsetMin = Vector2.zero;
            srcBox.rectTransform.offsetMax = Vector2.zero;

            fusionSrcBadge = new RarityBadgeWidget(srcBox.transform, "SrcRarity", new Vector2(42f, 24f), 13);
            fusionSrcBadge.Background.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            fusionSrcBadge.Background.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            fusionSrcBadge.Background.rectTransform.pivot = new Vector2(0f, 0.5f);
            fusionSrcBadge.Background.rectTransform.anchoredPosition = new Vector2(10f, 0f);

            fusionSrcCountText = SpikeMetaVisualFactory.CreateText("SrcTxt", srcBox.transform, "Cần 3\n(Có 0)", 12, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleLeft);
            fusionSrcCountText.rectTransform.anchorMin = new Vector2(0f, 0f);
            fusionSrcCountText.rectTransform.anchorMax = new Vector2(1f, 1f);
            fusionSrcCountText.rectTransform.offsetMin = new Vector2(60f, 2f);
            fusionSrcCountText.rectTransform.offsetMax = new Vector2(-8f, -2f);

            var rateArrowTxt = SpikeMetaVisualFactory.CreateText("RateArrow", fusionBox.transform, "<color=#63D297>100%</color>\n──►", 12, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleCenter);
            rateArrowTxt.rectTransform.anchorMin = new Vector2(0.41f, 0.46f);
            rateArrowTxt.rectTransform.anchorMax = new Vector2(0.59f, 0.80f);
            rateArrowTxt.rectTransform.offsetMin = Vector2.zero;
            rateArrowTxt.rectTransform.offsetMax = Vector2.zero;

            var dstBox = SpikeMetaVisualFactory.CreateFramedPanel("DstSlot", fusionBox.transform, SpikeMetaVisualFactory.PanelCharcoal, SpikeMetaVisualFactory.HairlineGoldSubtle, out _, raycastTarget: false);
            dstBox.rectTransform.anchorMin = new Vector2(0.59f, 0.46f);
            dstBox.rectTransform.anchorMax = new Vector2(0.96f, 0.80f);
            dstBox.rectTransform.offsetMin = Vector2.zero;
            dstBox.rectTransform.offsetMax = Vector2.zero;

            fusionDstBadge = new RarityBadgeWidget(dstBox.transform, "DstRarity", new Vector2(42f, 24f), 13);
            fusionDstBadge.Background.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            fusionDstBadge.Background.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            fusionDstBadge.Background.rectTransform.pivot = new Vector2(0f, 0.5f);
            fusionDstBadge.Background.rectTransform.anchoredPosition = new Vector2(10f, 0f);

            fusionDstCountText = SpikeMetaVisualFactory.CreateText("DstTxt", dstBox.transform, "Nhận +1\n(Có 0)", 12, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleLeft);
            fusionDstCountText.rectTransform.anchorMin = new Vector2(0f, 0f);
            fusionDstCountText.rectTransform.anchorMax = new Vector2(1f, 1f);
            fusionDstCountText.rectTransform.offsetMin = new Vector2(60f, 2f);
            fusionDstCountText.rectTransform.offsetMax = new Vector2(-8f, -2f);

            // Batch Stepper [-][x1][+][MAX] + Primary Fuse Button
            fusionMinusBtn = SpikeMetaVisualFactory.CreateStyledButton("FuseMinus", fusionBox.transform, "−", SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.HairlineStrong, Color.white, 16, out var fmBg, out _, out _);
            fmBg.rectTransform.anchorMin = new Vector2(0.04f, 0.16f);
            fmBg.rectTransform.anchorMax = new Vector2(0.125f, 0.41f);
            fmBg.rectTransform.offsetMin = Vector2.zero;
            fmBg.rectTransform.offsetMax = Vector2.zero;
            NightTicketButtonFX.Attach(fusionMinusBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.TextSecondary);
            fusionMinusBtn.onClick.AddListener(() => AdjustFusionBatch(-1));

            fusionBatchText = SpikeMetaVisualFactory.CreateText("BatchVal", fusionBox.transform, "×1", 14, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleCenter);
            fusionBatchText.rectTransform.anchorMin = new Vector2(0.13f, 0.16f);
            fusionBatchText.rectTransform.anchorMax = new Vector2(0.24f, 0.41f);
            fusionBatchText.rectTransform.offsetMin = Vector2.zero;
            fusionBatchText.rectTransform.offsetMax = Vector2.zero;

            fusionPlusBtn = SpikeMetaVisualFactory.CreateStyledButton("FusePlus", fusionBox.transform, "+", SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.HairlineStrong, Color.white, 16, out var fpBg, out _, out _);
            fpBg.rectTransform.anchorMin = new Vector2(0.245f, 0.16f);
            fpBg.rectTransform.anchorMax = new Vector2(0.33f, 0.41f);
            fpBg.rectTransform.offsetMin = Vector2.zero;
            fpBg.rectTransform.offsetMax = Vector2.zero;
            NightTicketButtonFX.Attach(fusionPlusBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.TextSecondary);
            fusionPlusBtn.onClick.AddListener(() => AdjustFusionBatch(+1));

            fusionMaxBtn = SpikeMetaVisualFactory.CreateStyledButton("FuseMax", fusionBox.transform, "MAX", SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.HairlineSoft, SpikeMetaVisualFactory.Gold, 11, out var fmaxBg, out _, out _);
            fmaxBg.rectTransform.anchorMin = new Vector2(0.34f, 0.16f);
            fmaxBg.rectTransform.anchorMax = new Vector2(0.45f, 0.41f);
            fmaxBg.rectTransform.offsetMin = Vector2.zero;
            fmaxBg.rectTransform.offsetMax = Vector2.zero;
            NightTicketButtonFX.Attach(fusionMaxBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);
            fusionMaxBtn.onClick.AddListener(SetMaxFusionBatch);

            fuseActionBtn = SpikeMetaVisualFactory.CreateStyledButton(
                "ExecuteStoneFusionBtn",
                fusionBox.transform,
                "GHÉP 3 → 1 (100%)",
                SpikeMetaVisualFactory.Gold,
                SpikeMetaVisualFactory.GoldBright,
                SpikeMetaVisualFactory.TicketInk,
                14,
                out fuseActionBg,
                out fuseActionBorder,
                out fuseActionLabel);
            fuseActionBg.rectTransform.anchorMin = new Vector2(0.47f, 0.16f);
            fuseActionBg.rectTransform.anchorMax = new Vector2(0.96f, 0.41f);
            fuseActionBg.rectTransform.offsetMin = Vector2.zero;
            fuseActionBg.rectTransform.offsetMax = Vector2.zero;
            NightTicketButtonFX.Attach(fuseActionBtn, NightButtonEffectKind.FoilWave, SpikeMetaVisualFactory.Gold);
            fuseActionBtn.onClick.AddListener(HandleExecuteFusionClicked);

            fusionStatusFeedbackText = SpikeMetaVisualFactory.CreateText("FuseFeedback", fusionBox.transform, "", 11, FontStyle.Bold, SpikeMetaVisualFactory.Emerald, TextAnchor.MiddleLeft);
            fusionStatusFeedbackText.rectTransform.anchorMin = new Vector2(0.04f, 0.02f);
            fusionStatusFeedbackText.rectTransform.anchorMax = new Vector2(0.96f, 0.15f);
            fusionStatusFeedbackText.rectTransform.offsetMin = Vector2.zero;
            fusionStatusFeedbackText.rectTransform.offsetMax = Vector2.zero;

            // -----------------------------------------------------------------
            // 3. COMPATIBLE ATHLETES LIST (0.11 .. 0.43) + SHOP SHORTCUT
            // -----------------------------------------------------------------
            compatibleHeaderText = SpikeMetaVisualFactory.CreateText("CompatHeader", inspectorPanelBg.transform, "CẦU THỦ TƯƠNG THÍCH", 13, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.MiddleLeft);
            compatibleHeaderText.rectTransform.anchorMin = new Vector2(0f, 0.385f);
            compatibleHeaderText.rectTransform.anchorMax = new Vector2(1f, 0.435f);
            compatibleHeaderText.rectTransform.offsetMin = new Vector2(20f, 0f);
            compatibleHeaderText.rectTransform.offsetMax = new Vector2(-20f, 0f);

            var compatScrollGo = new GameObject("CompatibleAthletesScroll", typeof(RectTransform), typeof(ScrollRect), typeof(Image), typeof(Mask));
            compatScrollGo.transform.SetParent(inspectorPanelBg.transform, false);
            var compatScrollRt = compatScrollGo.GetComponent<RectTransform>();
            compatScrollRt.anchorMin = new Vector2(0.035f, 0.115f);
            compatScrollRt.anchorMax = new Vector2(0.965f, 0.380f);
            compatScrollRt.offsetMin = Vector2.zero;
            compatScrollRt.offsetMax = Vector2.zero;
            compatScrollGo.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);
            compatScrollGo.GetComponent<Mask>().showMaskGraphic = false;

            compatibleListContent = SpikeMetaVisualFactory.CreateAnchoredRect("Content", compatScrollRt, new Vector2(0f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 240f));
            compatibleListContent.anchorMin = new Vector2(0f, 1f);
            compatibleListContent.anchorMax = new Vector2(1f, 1f);
            var vLayout = compatibleListContent.gameObject.AddComponent<VerticalLayoutGroup>();
            vLayout.spacing = 6f;
            vLayout.padding = new RectOffset(2, 2, 2, 4);
            vLayout.childControlWidth = true;
            vLayout.childControlHeight = false;
            vLayout.childForceExpandWidth = true;
            compatibleListContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var compatScroll = compatScrollGo.GetComponent<ScrollRect>();
            compatScroll.viewport = compatScrollRt;
            compatScroll.content = compatibleListContent;
            compatScroll.horizontal = false;
            compatScroll.vertical = true;
            compatScroll.movementType = ScrollRect.MovementType.Clamped;

            var goShopBtn = SpikeMetaVisualFactory.CreateStyledButton(
                "InspectorGoShopBtn",
                inspectorPanelBg.transform,
                "CHIÊU MỘ THÊM ĐÁ TẠI SHOP ›",
                SpikeMetaVisualFactory.PanelCharcoal,
                SpikeMetaVisualFactory.HairlineStrong,
                SpikeMetaVisualFactory.Gold,
                13,
                out var shopBg,
                out _,
                out _);
            shopBg.rectTransform.anchorMin = new Vector2(0.035f, 0.025f);
            shopBg.rectTransform.anchorMax = new Vector2(0.965f, 0.098f);
            shopBg.rectTransform.offsetMin = Vector2.zero;
            shopBg.rectTransform.offsetMax = Vector2.zero;
            NightTicketButtonFX.Attach(goShopBtn, NightButtonEffectKind.AccentSlide, SpikeMetaVisualFactory.Gold);
            goShopBtn.onClick.AddListener(() => Host.NavigateTo(MetaHubSceneId.ShopScouting));
        }

        private static int ResolveCategoryLaneIndex(string rarity)
        {
            if (string.IsNullOrWhiteSpace(rarity)) return 2;
            string r = rarity.Trim().ToUpperInvariant();
            if (r.StartsWith("S", StringComparison.Ordinal) || r.StartsWith("A", StringComparison.Ordinal))
                return 0; // Elite: S, A+, A, A-
            if (r.StartsWith("B", StringComparison.Ordinal) || string.Equals(r, "C+", StringComparison.Ordinal))
                return 1; // Varsity: B+, B, B-, C+
            return 2;     // Starter: C, C-, D+, D, D-
        }

        private void AdjustFusionBatch(int delta)
        {
            SpikeMetaDataService svc = Host.DataService;
            if (!svc.CanFuseStoneTierUp(selectedMaterialKey, out _, out _, out int maxBatches, out _))
            {
                fusionBatchCount = 1;
                return;
            }
            fusionBatchCount = Mathf.Clamp(fusionBatchCount + delta, 1, Mathf.Max(1, maxBatches));
            Refresh();
        }

        private void SetMaxFusionBatch()
        {
            SpikeMetaDataService svc = Host.DataService;
            if (svc.CanFuseStoneTierUp(selectedMaterialKey, out _, out _, out int maxBatches, out _) && maxBatches > 0)
            {
                fusionBatchCount = maxBatches;
                Refresh();
            }
        }

        private void HandleExecuteFusionClicked()
        {
            SpikeMetaDataService svc = Host.DataService;
            if (!svc.TryFuseStoneTierUp(selectedMaterialKey, fusionBatchCount, out StoneFusionResult res))
            {
                SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Error);
                Host.ShowResourceWarning(
                    "CHƯA ĐỦ ĐÁ ĐỂ GHÉP",
                    res.errorMessage ?? "Cần tối thiểu 3 viên đá cùng bậc để hợp nhất lên bậc kế tiếp (tỉ lệ 100%).",
                    "ĐẾN SHOP CHIÊU MỘ",
                    () => Host.NavigateTo(MetaHubSceneId.ShopScouting));
                return;
            }

            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Breakthrough);
            lastFusionFeedbackMessage = $"✓ Đã ghép {res.consumedCount}× [{res.sourceMaterialKey}] → +{res.createdCount} [{res.targetMaterialKey}] (100%)!";
            fusionBatchCount = 1;
            Refresh();
        }

        private void EnsureStoneCardsBuilt(List<BreakthroughStoneSlotInfo> slots, BaseDataRoot baseData)
        {
            if (slots == null || stoneCards.Count == slots.Count) return;

            for (int i = 0; i < stoneCards.Count; i++)
            {
                if (stoneCards[i].bg != null) UnityEngine.Object.Destroy(stoneCards[i].bg.gameObject);
            }
            stoneCards.Clear();

            for (int i = 0; i < slots.Count; i++)
            {
                BreakthroughStoneSlotInfo slot = slots[i];
                int laneIdx = ResolveCategoryLaneIndex(slot.rarity);
                RectTransform targetGrid = laneGrids[Mathf.Clamp(laneIdx, 0, laneGrids.Length - 1)];

                var btn = SpikeMetaVisualFactory.CreateStyledButton(
                    $"StoneCard_{slot.materialKey}",
                    targetGrid,
                    string.Empty,
                    SpikeMetaVisualFactory.PanelCharcoalDeep,
                    SpikeMetaVisualFactory.HairlineSoft,
                    Color.white,
                    13,
                    out var bg,
                    out var border,
                    out var empty);
                empty.gameObject.SetActive(false);

                var fx = NightTicketButtonFX.Attach(btn, NightButtonEffectKind.CornerReticle, SpikeMetaVisualFactory.Gold);

                var rarity = new RarityBadgeWidget(bg.transform, "Rarity", new Vector2(42f, 24f), 13);
                rarity.Background.rectTransform.anchorMin = new Vector2(0f, 1f);
                rarity.Background.rectTransform.anchorMax = new Vector2(0f, 1f);
                rarity.Background.rectTransform.pivot = new Vector2(0f, 1f);
                rarity.Background.rectTransform.anchoredPosition = new Vector2(8f, -8f);
                rarity.Bind(baseData, slot.rarity);

                var qtyPill = SpikeMetaVisualFactory.CreateFramedPanel("QtyPill", bg.transform, SpikeMetaVisualFactory.PanelCharcoal, SpikeMetaVisualFactory.Gold, out var qtyBorder, pill: true, raycastTarget: false);
                qtyPill.rectTransform.anchorMin = new Vector2(1f, 1f);
                qtyPill.rectTransform.anchorMax = new Vector2(1f, 1f);
                qtyPill.rectTransform.pivot = new Vector2(1f, 1f);
                qtyPill.rectTransform.anchoredPosition = new Vector2(-8f, -8f);
                qtyPill.rectTransform.sizeDelta = new Vector2(62f, 24f);
                var qtyTxt = SpikeMetaVisualFactory.CreateText("QtyTxt", qtyPill.transform, "× 0", 13, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleCenter);
                SpikeMetaVisualFactory.StretchFull(qtyTxt.rectTransform, 3f);

                var fuseTag = SpikeMetaVisualFactory.CreateFramedPanel("FuseReadyTag", bg.transform, new Color(0.94f, 0.71f, 0.30f, 0.22f), SpikeMetaVisualFactory.Gold, out _, pill: true, raycastTarget: false);
                fuseTag.rectTransform.anchorMin = new Vector2(0.5f, 0.78f);
                fuseTag.rectTransform.anchorMax = new Vector2(0.5f, 0.78f);
                fuseTag.rectTransform.sizeDelta = new Vector2(72f, 18f);
                var fuseTxt = SpikeMetaVisualFactory.CreateText("Txt", fuseTag.transform, "3→1 GHÉP", 9, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleCenter);
                SpikeMetaVisualFactory.StretchFull(fuseTxt.rectTransform, 2f);
                fuseTag.gameObject.SetActive(false);

                var halo = SpikeMetaVisualFactory.CreateImage("CrystalHalo", bg.transform, SpikeMetaVisualFactory.GetRadialHaloSprite(), new Color(1f, 1f, 1f, 0.30f));
                halo.rectTransform.anchorMin = new Vector2(0.5f, 0.54f);
                halo.rectTransform.anchorMax = new Vector2(0.5f, 0.54f);
                halo.rectTransform.sizeDelta = new Vector2(84f, 84f);

                var gem = SpikeMetaVisualFactory.CreateIcon("CrystalGem", bg.transform, MetaIconKind.Diamond, SpikeMetaVisualFactory.Cyan, new Vector2(42f, 42f));
                gem.rectTransform.anchorMin = new Vector2(0.5f, 0.54f);
                gem.rectTransform.anchorMax = new Vector2(0.5f, 0.54f);
                gem.rectTransform.anchoredPosition = Vector2.zero;

                var spark = SpikeMetaVisualFactory.CreateIcon("CrystalSparkle", bg.transform, MetaIconKind.Sparkle, Color.white, new Vector2(18f, 18f));
                spark.rectTransform.anchorMin = new Vector2(0.5f, 0.54f);
                spark.rectTransform.anchorMax = new Vector2(0.5f, 0.54f);
                spark.rectTransform.anchoredPosition = new Vector2(0f, 3f);

                var footer = SpikeMetaVisualFactory.CreateImage("Footer", bg.transform, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.04f, 0.05f, 0.07f, 0.90f));
                footer.rectTransform.anchorMin = new Vector2(0f, 0f);
                footer.rectTransform.anchorMax = new Vector2(1f, 0f);
                footer.rectTransform.offsetMin = new Vector2(2f, 2f);
                footer.rectTransform.offsetMax = new Vector2(-2f, 46f);

                var codeTxt = SpikeMetaVisualFactory.CreateText("StoneCode", footer.transform, slot.materialKey, 14, FontStyle.Bold, Color.white, TextAnchor.UpperCenter);
                codeTxt.rectTransform.anchorMin = new Vector2(0f, 0.46f);
                codeTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
                codeTxt.rectTransform.offsetMin = new Vector2(4f, 0f);
                codeTxt.rectTransform.offsetMax = new Vector2(-4f, -3f);

                var subTxt = SpikeMetaVisualFactory.CreateText("CompatCount", footer.transform, "0/0", 10, FontStyle.Bold, SpikeMetaVisualFactory.TextMuted, TextAnchor.LowerCenter);
                subTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
                subTxt.rectTransform.anchorMax = new Vector2(1f, 0.48f);
                subTxt.rectTransform.offsetMin = new Vector2(4f, 4f);
                subTxt.rectTransform.offsetMax = new Vector2(-4f, 0f);

                string capturedKey = slot.materialKey;
                btn.onClick.AddListener(() =>
                {
                    selectedMaterialKey = capturedKey;
                    fusionBatchCount = 1;
                    lastFusionFeedbackMessage = null;
                    Refresh();
                });

                stoneCards.Add(new StoneCardRefs
                {
                    materialKey = slot.materialKey,
                    laneIndex = laneIdx,
                    button = btn,
                    fx = fx,
                    bg = bg,
                    border = border,
                    rarityBadge = rarity,
                    qtyPillBg = qtyPill,
                    qtyPillBorder = qtyBorder,
                    qtyPillText = qtyTxt,
                    fuseReadyTagBg = fuseTag,
                    crystalHalo = halo,
                    crystalDiamond = gem,
                    crystalSparkle = spark,
                    stoneCodeText = codeTxt,
                    compatibleSummaryText = subTxt
                });
            }

            SpikeMetaAudioController.BindAllChildButtons(lanesScrollContent, MetaUiSfxKind.Tap);
        }

        private void EnsureCompatibleAthleteRows(int neededCount)
        {
            while (athleteRows.Count < neededCount)
            {
                int rowIndex = athleteRows.Count;
                var rowBg = SpikeMetaVisualFactory.CreateFramedPanel($"CompatAthlete_{rowIndex}", compatibleListContent, SpikeMetaVisualFactory.PanelCharcoalLight, SpikeMetaVisualFactory.HairlineSoft, out var rowBorder, raycastTarget: false);
                rowBg.rectTransform.sizeDelta = new Vector2(0f, 64f);
                var le = rowBg.gameObject.AddComponent<LayoutElement>();
                le.preferredHeight = 64f;

                var miniHalo = SpikeMetaVisualFactory.CreateImage("Halo", rowBg.transform, SpikeMetaVisualFactory.GetRadialHaloSprite(), new Color(1f, 1f, 1f, 0.30f));
                miniHalo.rectTransform.anchorMin = new Vector2(0f, 0.5f);
                miniHalo.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                miniHalo.rectTransform.anchoredPosition = new Vector2(30f, 0f);
                miniHalo.rectTransform.sizeDelta = new Vector2(48f, 48f);

                var sil = SpikeMetaVisualFactory.CreateImage("Sil", rowBg.transform, SpikeMetaVisualFactory.GetCharacterPoseSprite("idle"), Color.white);
                sil.preserveAspect = true;
                sil.rectTransform.anchorMin = new Vector2(0f, 0f);
                sil.rectTransform.anchorMax = new Vector2(0f, 0f);
                sil.rectTransform.pivot = new Vector2(0.5f, 0f);
                sil.rectTransform.anchoredPosition = new Vector2(30f, 4f);
                sil.rectTransform.sizeDelta = new Vector2(44f, 52f);

                var nameTxt = SpikeMetaVisualFactory.CreateText("Name", rowBg.transform, "ATHLETE", 14, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.LowerLeft);
                nameTxt.rectTransform.anchorMin = new Vector2(0f, 0.50f);
                nameTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
                nameTxt.rectTransform.offsetMin = new Vector2(64f, 0f);
                nameTxt.rectTransform.offsetMax = new Vector2(-156f, -6f);

                var stTxt = SpikeMetaVisualFactory.CreateText("Status", rowBg.transform, "OWNED", 11, FontStyle.Bold, SpikeMetaVisualFactory.Emerald, TextAnchor.UpperLeft);
                stTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
                stTxt.rectTransform.anchorMax = new Vector2(1f, 0.50f);
                stTxt.rectTransform.offsetMin = new Vector2(64f, 6f);
                stTxt.rectTransform.offsetMax = new Vector2(-156f, 0f);

                var actBtn = SpikeMetaVisualFactory.CreateStyledButton("UpgradeShortcutBtn", rowBg.transform, "MANAGE ›", SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.Gold, SpikeMetaVisualFactory.Gold, 11, out var actBg, out var actBorder, out var actLbl);
                actBg.rectTransform.anchorMin = new Vector2(1f, 0.5f);
                actBg.rectTransform.anchorMax = new Vector2(1f, 0.5f);
                actBg.rectTransform.pivot = new Vector2(1f, 0.5f);
                actBg.rectTransform.anchoredPosition = new Vector2(-10f, 0f);
                actBg.rectTransform.sizeDelta = new Vector2(138f, 38f);
                NightTicketButtonFX.Attach(actBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);

                var rowRefs = new CompatibleAthleteRowRefs
                {
                    rootGo = rowBg.gameObject,
                    bg = rowBg,
                    border = rowBorder,
                    miniHalo = miniHalo,
                    silhouette = sil,
                    nameText = nameTxt,
                    statusText = stTxt,
                    actionBtn = actBtn,
                    actionBtnBg = actBg,
                    actionBtnBorder = actBorder,
                    actionBtnLabel = actLbl
                };

                actBtn.onClick.AddListener(() =>
                {
                    if (rowRefs.boundOwned && !string.IsNullOrEmpty(rowRefs.boundCharacterId))
                        Host.NavigateTo(MetaHubSceneId.PlayerManagement, rowRefs.boundCharacterId);
                    else
                        Host.NavigateTo(MetaHubSceneId.ShopScouting);
                });
                SpikeMetaAudioController.BindButtonSfx(actBtn, MetaUiSfxKind.Primary);

                athleteRows.Add(rowRefs);
            }
        }

        public override void Refresh()
        {
            SpikeMetaDataService svc = Host.DataService;
            BaseDataRoot baseData = svc.BaseData;
            topHudBar.Refresh(svc);

            List<BreakthroughStoneSlotInfo> slots = svc.GetBreakthroughStoneInventory() ?? new List<BreakthroughStoneSlotInfo>();
            EnsureStoneCardsBuilt(slots, baseData);

            int totalStones = 0;
            int ownedTypes = 0;
            int craftableTypes = 0;
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i] == null) continue;
                if (slots[i].ownedCount > 0)
                {
                    totalStones += slots[i].ownedCount;
                    ownedTypes++;
                }
                if (svc.CanFuseStoneTierUp(slots[i].materialKey, out _, out _, out int b, out _) && b > 0)
                {
                    craftableTypes++;
                }
            }

            int slotTotalCount = slots.Count > 0 ? slots.Count : 13;
            summaryStatsText.text =
                $"TỔNG ĐÁ: <color=#F0B64C>{totalStones} VIÊN</color>   •   SỞ HỮU: <color=#67B7E8>{ownedTypes}/{slotTotalCount}</color>   •   CÓ THỂ GHÉP 3→1: <color=#63D297>{craftableTypes}</color>";

            StyleFilterChip(filterAllBg, filterAllBorder, filterAllLabel, filterMode == StoneFilterMode.All, $"TẤT CẢ ({slotTotalCount})");
            StyleFilterChip(filterOwnedBg, filterOwnedBorder, filterOwnedLabel, filterMode == StoneFilterMode.OwnedOnly, $"ĐANG CÓ ({ownedTypes})");
            StyleFilterChip(filterFuseBg, filterFuseBorder, filterFuseLabel, filterMode == StoneFilterMode.CraftableOnly, $"GHÉP 3→1 ({craftableTypes})");

            // Resolve default selected stone
            BreakthroughStoneSlotInfo selectedSlot = FindSlotByKey(slots, selectedMaterialKey);
            if (selectedSlot == null && !string.IsNullOrEmpty(Host.SelectedCharacterId))
            {
                CharacterBaseData selChar = baseData.GetCharacter(Host.SelectedCharacterId);
                if (selChar != null) selectedSlot = FindSlotByKey(slots, selChar.MaterialKey);
            }
            if (selectedSlot == null && slots.Count > 0)
            {
                for (int i = 0; i < slots.Count; i++)
                {
                    if (slots[i] != null && slots[i].ownedCount >= 3) { selectedSlot = slots[i]; break; }
                }
                if (selectedSlot == null)
                {
                    for (int i = 0; i < slots.Count; i++)
                    {
                        if (slots[i] != null && slots[i].ownedCount > 0) { selectedSlot = slots[i]; break; }
                    }
                }
                if (selectedSlot == null) selectedSlot = slots[0];
            }
            selectedMaterialKey = selectedSlot != null ? selectedSlot.materialKey : null;

            int[] visiblePerLane = new int[3];
            int visibleCardCount = 0;

            for (int i = 0; i < stoneCards.Count && i < slots.Count; i++)
            {
                StoneCardRefs card = stoneCards[i];
                BreakthroughStoneSlotInfo slot = slots[i];
                bool canFuseThis = svc.CanFuseStoneTierUp(slot.materialKey, out _, out _, out int maxB, out _) && maxB > 0;

                bool showCard = filterMode == StoneFilterMode.All ||
                                (filterMode == StoneFilterMode.OwnedOnly && slot.ownedCount > 0) ||
                                (filterMode == StoneFilterMode.CraftableOnly && canFuseThis);
                card.bg.gameObject.SetActive(showCard);
                if (!showCard) continue;

                visibleCardCount++;
                visiblePerLane[Mathf.Clamp(card.laneIndex, 0, 2)]++;

                Color rCol = SpikeMetaVisualFactory.ResolveRarityColor(baseData, slot.rarity);
                bool hasStones = slot.ownedCount > 0;
                bool isSel = selectedSlot != null && string.Equals(slot.materialKey, selectedSlot.materialKey, StringComparison.Ordinal);

                if (card.fx != null) card.fx.SetSelected(isSel);
                card.rarityBadge.Bind(baseData, slot.rarity);
                card.stoneCodeText.text = slot.materialKey;
                card.stoneCodeText.color = hasStones ? SpikeMetaVisualFactory.TextPrimary : SpikeMetaVisualFactory.TextMuted;
                card.fuseReadyTagBg.gameObject.SetActive(canFuseThis);

                card.qtyPillText.text = $"× {slot.ownedCount}";
                if (hasStones)
                {
                    card.qtyPillBg.color = new Color(rCol.r * 0.22f, rCol.g * 0.22f, rCol.b * 0.26f, 0.94f);
                    card.qtyPillBorder.color = rCol;
                    card.qtyPillText.color = Color.white;
                    card.crystalHalo.color = new Color(rCol.r, rCol.g, rCol.b, 0.45f);
                    card.crystalDiamond.color = rCol;
                    card.crystalSparkle.gameObject.SetActive(true);
                }
                else
                {
                    card.qtyPillBg.color = new Color(0.06f, 0.07f, 0.09f, 0.80f);
                    card.qtyPillBorder.color = new Color(1f, 1f, 1f, 0.08f);
                    card.qtyPillText.color = SpikeMetaVisualFactory.TextMuted;
                    card.crystalHalo.color = new Color(0.45f, 0.50f, 0.58f, 0.10f);
                    card.crystalDiamond.color = new Color(0.32f, 0.36f, 0.44f, 0.50f);
                    card.crystalSparkle.gameObject.SetActive(false);
                }

                card.compatibleSummaryText.text = $"Cầu thủ: {slot.ownedMatchingAthletes}/{slot.totalMatchingAthletes}";
                card.compatibleSummaryText.color = slot.ownedMatchingAthletes > 0 ? SpikeMetaVisualFactory.TextSecondary : SpikeMetaVisualFactory.TextMuted;

                if (isSel)
                {
                    card.bg.color = new Color(0.15f, 0.12f, 0.06f, 0.95f);
                    card.border.color = SpikeMetaVisualFactory.Gold;
                }
                else if (hasStones)
                {
                    card.bg.color = SpikeMetaVisualFactory.PanelCharcoalDeep;
                    card.border.color = new Color(rCol.r, rCol.g, rCol.b, 0.58f);
                }
                else
                {
                    card.bg.color = new Color(0.04f, 0.05f, 0.07f, 0.58f);
                    card.border.color = new Color(1f, 1f, 1f, 0.07f);
                }
            }

            for (int l = 0; l < laneSectionRoots.Length; l++)
            {
                if (laneSectionRoots[l] != null)
                    laneSectionRoots[l].SetActive(visiblePerLane[l] > 0);
            }

            emptyFilterStateRoot.gameObject.SetActive(visibleCardCount == 0);
            RefreshInspectorAndFusion(svc, baseData, selectedSlot);
        }

        private static void StyleFilterChip(Image bg, Image border, Text lbl, bool active, string text)
        {
            lbl.text = text;
            bg.color = active ? new Color(0.15f, 0.12f, 0.06f, 0.94f) : SpikeMetaVisualFactory.PanelCharcoalDeep;
            border.color = active ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.HairlineSoft;
            lbl.color = active ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.TextSecondary;
        }

        private void RefreshInspectorAndFusion(SpikeMetaDataService svc, BaseDataRoot baseData, BreakthroughStoneSlotInfo slot)
        {
            if (slot == null) return;

            Color rCol = SpikeMetaVisualFactory.ResolveRarityColor(baseData, slot.rarity);
            bool hasStones = slot.ownedCount > 0;
            int maxBtTier = baseData.matchRules != null ? baseData.matchRules.maxBreakthroughTier : 5;
            RarityTierConfig rc = baseData.GetRarityConfig(slot.rarity);
            int bonusPts = rc != null ? rc.breakthroughRandomPointsPerTier : 5;

            inspectorPanelBorder.color = hasStones ? new Color(rCol.r, rCol.g, rCol.b, 0.65f) : SpikeMetaVisualFactory.HairlineStrong;
            inspectorRarityBadge.Bind(baseData, slot.rarity);
            inspectorTitleText.text = $"ĐÁ {slot.materialKey}";
            inspectorOwnedQtyText.text = $"ĐANG CÓ: {slot.ownedCount}";
            inspectorOwnedQtyText.color = hasStones ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.TextMuted;
            inspectorRuleBodyText.text =
                $"Đột phá +1 bậc (tối đa +{maxBtTier}) cho cầu thủ <b>{slot.position} - {slot.rarity}</b>, cộng <color=#63D297>+{bonusPts} điểm chỉ số</color>.";

            // Refresh 3 -> 1 (100%) Stone Fusion Workbench
            fusionSrcBadge.Bind(baseData, slot.rarity);
            bool hasNextRarity = svc.TryGetNextStoneRarity(slot.rarity, out string nextRarity);
            if (!hasNextRarity)
            {
                fusionDstBadge.Bind(baseData, "S");
                fusionSrcCountText.text = $"Đá Bậc S\n(Có {slot.ownedCount})";
                fusionDstCountText.text = "BẬC TỐI ĐA\n(MAX TIER)";
                fusionBatchCount = 1;
                fusionBatchText.text = "—";
                fusionMinusBtn.interactable = false;
                fusionPlusBtn.interactable = false;
                fusionMaxBtn.interactable = false;
                fuseActionBtn.interactable = false;
                fuseActionBg.color = SpikeMetaVisualFactory.DisabledSurface;
                fuseActionBorder.color = SpikeMetaVisualFactory.HairlineSoft;
                fuseActionLabel.text = "ĐÃ ĐẠT BẬC S TỐI ĐA";
                fuseActionLabel.color = SpikeMetaVisualFactory.TextMuted;
                fusionBoxBorder.color = SpikeMetaVisualFactory.HairlineSoft;
                fusionStatusFeedbackText.text = lastFusionFeedbackMessage ?? "Đá Bậc S là phẩm chất cao nhất trong game.";
                fusionStatusFeedbackText.color = lastFusionFeedbackMessage != null ? SpikeMetaVisualFactory.Emerald : SpikeMetaVisualFactory.TextMuted;
            }
            else
            {
                string dstKey = BreakthroughMaterialEntry.GetMaterialKey(slot.position, nextRarity);
                int dstOwned = svc.GetMaterialCount(dstKey);
                int maxBatches = slot.ownedCount / SpikeMetaDataService.StoneFusionCostPerUnit;
                fusionBatchCount = maxBatches > 0 ? Mathf.Clamp(fusionBatchCount, 1, maxBatches) : 1;
                int needed = fusionBatchCount * SpikeMetaDataService.StoneFusionCostPerUnit;

                fusionDstBadge.Bind(baseData, nextRarity);
                fusionSrcCountText.text = $"Cần {needed}\n<color=#8A919B>(Có {slot.ownedCount})</color>";
                fusionDstCountText.text = $"Nhận +{fusionBatchCount}\n<color=#8A919B>(Có {dstOwned})</color>";
                fusionBatchText.text = $"×{fusionBatchCount}";

                bool canFuse = maxBatches > 0;
                fusionMinusBtn.interactable = canFuse && fusionBatchCount > 1;
                fusionPlusBtn.interactable = canFuse && fusionBatchCount < maxBatches;
                fusionMaxBtn.interactable = canFuse && maxBatches > 1;

                fuseActionBtn.interactable = true;
                fuseActionBg.color = canFuse ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.PanelCharcoal;
                fuseActionBorder.color = canFuse ? SpikeMetaVisualFactory.GoldBright : SpikeMetaVisualFactory.HairlineSoft;
                fuseActionLabel.color = canFuse ? SpikeMetaVisualFactory.TicketInk : SpikeMetaVisualFactory.TextSecondary;
                fuseActionLabel.text = canFuse
                    ? $"GHÉP {needed} → +{fusionBatchCount} [{nextRarity}] (100%)"
                    : $"CẦN 3 VIÊN [{slot.rarity}] ({slot.ownedCount}/3)";
                fusionBoxBorder.color = canFuse ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.HairlineSoft;

                if (!string.IsNullOrEmpty(lastFusionFeedbackMessage))
                {
                    fusionStatusFeedbackText.text = lastFusionFeedbackMessage;
                    fusionStatusFeedbackText.color = SpikeMetaVisualFactory.Emerald;
                }
                else
                {
                    fusionStatusFeedbackText.text = canFuse
                        ? $"Sẵn sàng hợp nhất 100%: {needed}× [{slot.materialKey}] → +{fusionBatchCount}× [{dstKey}]"
                        : $"Thiếu {Mathf.Max(1, 3 - slot.ownedCount)} viên [{slot.materialKey}] nữa để ghép lên [{dstKey}]";
                    fusionStatusFeedbackText.color = canFuse ? SpikeMetaVisualFactory.Emerald : SpikeMetaVisualFactory.TextMuted;
                }
            }

            // Refresh Compatible Athletes List
            List<CharacterBaseData> compat = slot.compatibleCharacters ?? new List<CharacterBaseData>();
            compatibleHeaderText.text = $"CẦU THỦ DÙNG ĐÁ [{slot.materialKey}]  ({slot.ownedMatchingAthletes}/{slot.totalMatchingAthletes} SỞ HỮU)";

            EnsureCompatibleAthleteRows(compat.Count);
            for (int i = 0; i < athleteRows.Count; i++)
            {
                CompatibleAthleteRowRefs row = athleteRows[i];
                if (i >= compat.Count || compat[i] == null)
                {
                    row.rootGo.SetActive(false);
                    continue;
                }

                row.rootGo.SetActive(true);
                CharacterBaseData c = compat[i];
                OwnedCharacterData own = svc.GetOwnedCharacter(c.id);
                bool isOwned = own != null;
                int bt = isOwned ? own.breakthroughTier : 0;
                bool canBreakthroughNow = isOwned && hasStones && bt < maxBtTier;

                row.boundCharacterId = c.id;
                row.boundOwned = isOwned;

                row.silhouette.sprite = SpikeMetaVisualFactory.GetCharacterPoseSprite(c.spritePose);
                row.silhouette.color = isOwned ? Color.white : new Color(0.10f, 0.14f, 0.20f, 0.50f);
                row.miniHalo.color = isOwned ? new Color(rCol.r, rCol.g, rCol.b, 0.35f) : new Color(0.45f, 0.50f, 0.58f, 0.12f);

                row.nameText.text = $"{c.name}  <color=#8A919B>#{c.jerseyNumber:00}</color>";
                row.nameText.color = isOwned ? SpikeMetaVisualFactory.TextPrimary : SpikeMetaVisualFactory.TextSecondary;

                if (isOwned)
                {
                    string btColor = bt >= maxBtTier ? "#F0B64C" : "#63D297";
                    row.statusText.text = $"LV.{own.level}  •  <color={btColor}>BT +{bt}/{maxBtTier}</color>";
                    row.border.color = canBreakthroughNow ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.HairlineSoft;

                    row.actionBtnBg.color = canBreakthroughNow ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.PanelCharcoalDeep;
                    row.actionBtnBorder.color = canBreakthroughNow ? SpikeMetaVisualFactory.GoldBright : SpikeMetaVisualFactory.HairlineStrong;
                    row.actionBtnLabel.color = canBreakthroughNow ? SpikeMetaVisualFactory.TicketInk : SpikeMetaVisualFactory.TextPrimary;
                    row.actionBtnLabel.text = canBreakthroughNow ? "ĐỘT PHÁ NGAY ›" : "QUẢN LÝ ›";
                }
                else
                {
                    row.statusText.text = $"Chưa sở hữu  •  OVR {c.BaseOverall}";
                    row.statusText.color = SpikeMetaVisualFactory.TextMuted;
                    row.border.color = new Color(1f, 1f, 1f, 0.07f);

                    row.actionBtnBg.color = SpikeMetaVisualFactory.PanelCharcoalDeep;
                    row.actionBtnBorder.color = SpikeMetaVisualFactory.HairlineSoft;
                    row.actionBtnLabel.color = SpikeMetaVisualFactory.Gold;
                    row.actionBtnLabel.text = "ĐẾN SHOP ›";
                }
            }
        }

        private static BreakthroughStoneSlotInfo FindSlotByKey(List<BreakthroughStoneSlotInfo> slots, string key)
        {
            if (slots == null || string.IsNullOrEmpty(key)) return null;
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i] != null && string.Equals(slots[i].materialKey, key, StringComparison.OrdinalIgnoreCase))
                {
                    return slots[i];
                }
            }
            return null;
        }
    }
}

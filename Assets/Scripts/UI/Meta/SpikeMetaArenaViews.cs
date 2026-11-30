using System;
using System.Collections.Generic;
using Spike.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Spike.UI.Meta
{
    // =========================================================================
    // SCENE 01 — MAIN MENU ("Night Ticket" Atmospheric Dark Court Hub)
    // =========================================================================
    public sealed class MainMenuSceneView : MetaSceneViewBase
    {
        public override MetaHubSceneId SceneId => MetaHubSceneId.MainMenu;

        private const float CourtBaselineFromBottom = 188f;

        private CharacterStageRig heroStageRig;
        private MetaTopHudBar topResourceBar;

        private RarityBadgeWidget equippedRarityBadge;
        private Image equippedBtPill;
        private Text equippedBtText;
        private Text equippedNameText;
        private Text equippedLvPosText;
        private Text equippedStatsText;

        private Text pveSubtitleText;
        private Text pveStubStarsText;
        private Text pvpSubtitleText;
        private Text pvpStatusBadgeText;
        private Image pvpStatusBadgeBg;
        private Text shopSubtitleText;
        private Text playersSubtitleText;
        private Text bagSubtitleText;

        protected override void BuildLayout(RectTransform fullBleed, RectTransform safe)
        {
            // 1. Unified Dark Court Backdrop (single atmospheric canvas, low box clutter)
            var arenaImg = SpikeMetaVisualFactory.CreateImage("GymArenaBg", fullBleed, SpikeMetaVisualFactory.GetArenaSprite("Gym"), new Color(0.76f, 0.78f, 0.84f, 1f));
            SpikeMetaVisualFactory.StretchFull(arenaImg.rectTransform);

            var tintWash = SpikeMetaVisualFactory.CreateImage("ObsidianWash", fullBleed, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.045f, 0.052f, 0.068f, 0.56f));
            SpikeMetaVisualFactory.StretchFull(tintWash.rectTransform);

            var vignette = SpikeMetaVisualFactory.CreateImage("EdgeVignette", fullBleed, SpikeMetaVisualFactory.GetEdgeVignetteSprite(), Color.white);
            SpikeMetaVisualFactory.StretchFull(vignette.rectTransform);

            var baseline = SpikeMetaVisualFactory.CreateImage("CourtBaselineTape", fullBleed, SpikeMetaVisualFactory.GetWhiteSprite(), SpikeMetaVisualFactory.CourtTapeLine);
            baseline.rectTransform.anchorMin = new Vector2(0f, 0f);
            baseline.rectTransform.anchorMax = new Vector2(1f, 0f);
            baseline.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            baseline.rectTransform.anchoredPosition = new Vector2(0f, CourtBaselineFromBottom);
            baseline.rectTransform.sizeDelta = new Vector2(0f, 1.8f);

            // 2. Center-Left Equipped Athlete on Open Court
            heroStageRig = new CharacterStageRig(
                fullBleed,
                "EquippedHeroStage",
                new Vector2(0.35f, 0f),
                new Vector2(0f, CourtBaselineFromBottom - 16f),
                new Vector2(620f, 760f),
                warmLighting: true,
                showCourtTape: false,
                watermarkFontSize: 210);

            // 3. Unified Top HUD Bar (Account Lv Ring + EXP + Resources + Bag + Full + Settings)
            topResourceBar = new MetaTopHudBar(safe, Host, string.Empty, showBackButton: false, showStoneBagButton: true);

            // Subtle Game Brand Kicker under Top Bar
            var brandSub = SpikeMetaVisualFactory.CreateText(
                "GameBrand",
                safe,
                "THE SPIKE CROSS   <color=#F0B64C>•</color>   1V1 CHAMPIONSHIP CIRCUIT",
                13,
                FontStyle.Bold,
                new Color(0.86f, 0.88f, 0.92f, 0.68f),
                TextAnchor.MiddleLeft);
            brandSub.rectTransform.anchorMin = new Vector2(0f, 1f);
            brandSub.rectTransform.anchorMax = new Vector2(0f, 1f);
            brandSub.rectTransform.pivot = new Vector2(0f, 1f);
            brandSub.rectTransform.anchoredPosition = new Vector2(6f, -68f);
            brandSub.rectTransform.sizeDelta = new Vector2(540f, 24f);

            // 4. Bottom-Left Translucent Equipped Athlete Plate -> Navigates to Scene 05
            var playerPlate = SpikeMetaVisualFactory.CreateFramedPanel(
                "EquippedPlayerPlate",
                safe,
                SpikeMetaVisualFactory.PanelCharcoal,
                SpikeMetaVisualFactory.HairlineStrong,
                out _);
            playerPlate.rectTransform.anchorMin = new Vector2(0f, 0f);
            playerPlate.rectTransform.anchorMax = new Vector2(0f, 0f);
            playerPlate.rectTransform.pivot = new Vector2(0f, 0f);
            playerPlate.rectTransform.anchoredPosition = new Vector2(0f, 8f);
            playerPlate.rectTransform.sizeDelta = new Vector2(512f, 146f);

            var plateBtn = playerPlate.gameObject.AddComponent<Button>();
            plateBtn.targetGraphic = playerPlate;
            plateBtn.navigation = new Navigation { mode = Navigation.Mode.None };
            plateBtn.onClick.AddListener(() =>
            {
                var eq = Host.DataService.GetEquippedOwnedCharacter();
                Host.NavigateTo(MetaHubSceneId.PlayerManagement, eq != null ? eq.characterId : null);
            });
            NightTicketButtonFX.Attach(plateBtn, NightButtonEffectKind.CornerReticle, SpikeMetaVisualFactory.Gold);

            var accentStrip = SpikeMetaVisualFactory.CreateImage("LeftAccent", playerPlate.transform, SpikeMetaVisualFactory.GetWhiteSprite(), SpikeMetaVisualFactory.Gold);
            accentStrip.rectTransform.anchorMin = new Vector2(0f, 0f);
            accentStrip.rectTransform.anchorMax = new Vector2(0f, 1f);
            accentStrip.rectTransform.pivot = new Vector2(0f, 0.5f);
            accentStrip.rectTransform.offsetMin = new Vector2(0f, 12f);
            accentStrip.rectTransform.offsetMax = new Vector2(3.5f, -12f);

            equippedRarityBadge = new RarityBadgeWidget(playerPlate.transform, "RarityBadge", new Vector2(52f, 32f), 16);
            equippedRarityBadge.Background.rectTransform.anchorMin = new Vector2(0f, 1f);
            equippedRarityBadge.Background.rectTransform.anchorMax = new Vector2(0f, 1f);
            equippedRarityBadge.Background.rectTransform.pivot = new Vector2(0f, 1f);
            equippedRarityBadge.Background.rectTransform.anchoredPosition = new Vector2(18f, -15f);

            equippedNameText = SpikeMetaVisualFactory.CreateText("Name", playerPlate.transform, "K. TANAKA #07", 24, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleLeft);
            equippedNameText.rectTransform.anchorMin = new Vector2(0f, 1f);
            equippedNameText.rectTransform.anchorMax = new Vector2(1f, 1f);
            equippedNameText.rectTransform.pivot = new Vector2(0f, 1f);
            equippedNameText.rectTransform.offsetMin = new Vector2(82f, -48f);
            equippedNameText.rectTransform.offsetMax = new Vector2(-108f, -12f);

            equippedBtPill = SpikeMetaVisualFactory.CreateFramedPanel("BtBadge", playerPlate.transform, new Color(0.94f, 0.71f, 0.30f, 0.18f), SpikeMetaVisualFactory.Gold, out _, pill: true, raycastTarget: false);
            equippedBtPill.rectTransform.anchorMin = new Vector2(1f, 1f);
            equippedBtPill.rectTransform.anchorMax = new Vector2(1f, 1f);
            equippedBtPill.rectTransform.pivot = new Vector2(1f, 1f);
            equippedBtPill.rectTransform.anchoredPosition = new Vector2(-16f, -16f);
            equippedBtPill.rectTransform.sizeDelta = new Vector2(64f, 28f);
            equippedBtText = SpikeMetaVisualFactory.CreateText("BtTxt", equippedBtPill.transform, "+1", 14, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleCenter);
            SpikeMetaVisualFactory.StretchFull(equippedBtText.rectTransform);

            equippedLvPosText = SpikeMetaVisualFactory.CreateText("LvPos", playerPlate.transform, "EQUIPPED STARTER  •  WS  •  LV.1", 12, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.MiddleLeft);
            equippedLvPosText.rectTransform.anchorMin = new Vector2(0f, 1f);
            equippedLvPosText.rectTransform.anchorMax = new Vector2(1f, 1f);
            equippedLvPosText.rectTransform.pivot = new Vector2(0f, 1f);
            equippedLvPosText.rectTransform.offsetMin = new Vector2(18f, -74f);
            equippedLvPosText.rectTransform.offsetMax = new Vector2(-18f, -52f);

            var statDivider = SpikeMetaVisualFactory.CreateImage("Div", playerPlate.transform, SpikeMetaVisualFactory.GetWhiteSprite(), SpikeMetaVisualFactory.HairlineSoft);
            statDivider.rectTransform.anchorMin = new Vector2(0f, 0f);
            statDivider.rectTransform.anchorMax = new Vector2(1f, 0f);
            statDivider.rectTransform.offsetMin = new Vector2(18f, 54f);
            statDivider.rectTransform.offsetMax = new Vector2(-18f, 55f);

            equippedStatsText = SpikeMetaVisualFactory.CreateText("StatsRow", playerPlate.transform, "ATK 132   DEF 118   SPD 128   JMP 134", 15, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleLeft);
            equippedStatsText.rectTransform.anchorMin = new Vector2(0f, 0f);
            equippedStatsText.rectTransform.anchorMax = new Vector2(1f, 0f);
            equippedStatsText.rectTransform.offsetMin = new Vector2(18f, 16f);
            equippedStatsText.rectTransform.offsetMax = new Vector2(-132f, 48f);

            var manageHint = SpikeMetaVisualFactory.CreateText("InspectHint", playerPlate.transform, "MANAGE ›", 13, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleRight);
            manageHint.rectTransform.anchorMin = new Vector2(1f, 0f);
            manageHint.rectTransform.anchorMax = new Vector2(1f, 0f);
            manageHint.rectTransform.pivot = new Vector2(1f, 0f);
            manageHint.rectTransform.anchoredPosition = new Vector2(-16f, 20f);
            manageHint.rectTransform.sizeDelta = new Vector2(110f, 24f);

            // 5. Right Navigation Rail (Cream "Play PvE" Night Ticket + Dark "Play PvP" + 3 Stacked Utility Rows)
            var navRail = SpikeMetaVisualFactory.CreateRect(
                "RightNavRail",
                safe,
                new Vector2(1f, 0.02f),
                new Vector2(1f, 0.90f),
                new Vector2(-536f, 0f),
                new Vector2(0f, 0f));

            // 5A. Primary Cream Night Ticket: Play PvE (0.67 .. 1.00 of rail)
            var playPveBtn = BuildNightTicketPvECard(
                navRail,
                out pveSubtitleText,
                out pveStubStarsText,
                () => Host.NavigateTo(MetaHubSceneId.PvEStageSelect));
            SpikeMetaAudioController.BindButtonSfx(playPveBtn, MetaUiSfxKind.Primary);

            // 5B. Secondary Fight-Card Entry: Play PvP (0.43 .. 0.64 of rail)
            var playPvpBtn = BuildPvPEntryCard(
                navRail,
                out pvpSubtitleText,
                out pvpStatusBadgeBg,
                out pvpStatusBadgeText,
                () => Host.NavigateTo(MetaHubSceneId.PvPArena));
            SpikeMetaAudioController.BindButtonSfx(playPvpBtn, MetaUiSfxKind.Primary);

            // 5C. 3 Clean Horizontal Utility Rows (Shop & Scouting, Player Management, Inventory Bag)
            BuildHorizontalUtilityRow(
                navRail,
                "ShopBtn",
                yMin: 0.28f,
                yMax: 0.405f,
                iconKind: MetaIconKind.Shop,
                accentColor: SpikeMetaVisualFactory.Gold,
                title: "Shop & Scouting",
                initialBadge: "x1 / x10",
                out shopSubtitleText,
                () => Host.NavigateTo(MetaHubSceneId.ShopScouting));

            BuildHorizontalUtilityRow(
                navRail,
                "PlayersBtn",
                yMin: 0.14f,
                yMax: 0.265f,
                iconKind: MetaIconKind.Players,
                accentColor: SpikeMetaVisualFactory.Emerald,
                title: "Player Management",
                initialBadge: "2 / 18 Owned",
                out playersSubtitleText,
                () => Host.NavigateTo(MetaHubSceneId.PlayerManagement));

            BuildHorizontalUtilityRow(
                navRail,
                "InventoryBagBtn",
                yMin: 0.00f,
                yMax: 0.125f,
                iconKind: MetaIconKind.Sparkle,
                accentColor: SpikeMetaVisualFactory.Cyan,
                title: "Inventory · Stone Vault",
                initialBadge: "0 Stones",
                out bagSubtitleText,
                () => Host.NavigateTo(MetaHubSceneId.InventoryBag));
        }

        private static Button BuildNightTicketPvECard(
            RectTransform parent,
            out Text subtitleOut,
            out Text stubStarsOut,
            Action onClick)
        {
            var btn = SpikeMetaVisualFactory.CreateStyledButton(
                "PlayPvEBtn",
                parent,
                string.Empty,
                SpikeMetaVisualFactory.TicketCream,
                new Color(1f, 0.96f, 0.88f, 0.95f),
                SpikeMetaVisualFactory.TicketInk,
                28,
                out var bg,
                out _,
                out var emptyLbl);
            emptyLbl.gameObject.SetActive(false);

            bg.rectTransform.anchorMin = new Vector2(0f, 0.675f);
            bg.rectTransform.anchorMax = new Vector2(1f, 1.00f);
            bg.rectTransform.offsetMin = Vector2.zero;
            bg.rectTransform.offsetMax = Vector2.zero;

            // Left Gold Admission Stripe
            var leftStripe = SpikeMetaVisualFactory.CreateImage("GoldBar", bg.transform, SpikeMetaVisualFactory.GetWhiteSprite(), SpikeMetaVisualFactory.Gold);
            leftStripe.rectTransform.anchorMin = new Vector2(0f, 0f);
            leftStripe.rectTransform.anchorMax = new Vector2(0f, 1f);
            leftStripe.rectTransform.offsetMin = new Vector2(0f, 8f);
            leftStripe.rectTransform.offsetMax = new Vector2(5f, -8f);

            var kicker = SpikeMetaVisualFactory.CreateText(
                "Kicker",
                bg.transform,
                "ADMIT ONE  •  CAMPAIGN CIRCUIT",
                11,
                FontStyle.Bold,
                new Color(0.32f, 0.34f, 0.38f, 1f),
                TextAnchor.MiddleLeft);
            kicker.rectTransform.anchorMin = new Vector2(0f, 0.72f);
            kicker.rectTransform.anchorMax = new Vector2(0.74f, 0.94f);
            kicker.rectTransform.offsetMin = new Vector2(22f, 0f);
            kicker.rectTransform.offsetMax = Vector2.zero;

            var titleTxt = SpikeMetaVisualFactory.CreateText(
                "Title",
                bg.transform,
                "Play PvE",
                38,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TicketInk,
                TextAnchor.MiddleLeft);
            titleTxt.rectTransform.anchorMin = new Vector2(0f, 0.30f);
            titleTxt.rectTransform.anchorMax = new Vector2(0.74f, 0.76f);
            titleTxt.rectTransform.offsetMin = new Vector2(22f, 0f);
            titleTxt.rectTransform.offsetMax = Vector2.zero;

            subtitleOut = SpikeMetaVisualFactory.CreateText(
                "Subtitle",
                bg.transform,
                "STAGE 01  •  FIRST TO 11 PTS",
                13,
                FontStyle.Bold,
                new Color(0.24f, 0.27f, 0.32f, 1f),
                TextAnchor.MiddleLeft);
            subtitleOut.rectTransform.anchorMin = new Vector2(0f, 0.08f);
            subtitleOut.rectTransform.anchorMax = new Vector2(0.74f, 0.34f);
            subtitleOut.rectTransform.offsetMin = new Vector2(22f, 0f);
            subtitleOut.rectTransform.offsetMax = Vector2.zero;

            // Perforated Ticket Stub Divider at x = 76%
            for (int d = 0; d < 7; d++)
            {
                var dash = SpikeMetaVisualFactory.CreateImage(
                    $"StubDash_{d}",
                    bg.transform,
                    SpikeMetaVisualFactory.GetWhiteSprite(),
                    new Color(0.12f, 0.14f, 0.18f, 0.24f));
                float yCenter = 0.14f + d * 0.12f;
                dash.rectTransform.anchorMin = new Vector2(0.76f, yCenter);
                dash.rectTransform.anchorMax = new Vector2(0.76f, yCenter);
                dash.rectTransform.sizeDelta = new Vector2(2f, 8f);
            }

            // Semicircular Ticket Notches Top & Bottom
            var notchTop = SpikeMetaVisualFactory.CreateImage("NotchTop", bg.transform, SpikeMetaVisualFactory.GetCircleFillSprite(), SpikeMetaVisualFactory.BgObsidian);
            notchTop.rectTransform.anchorMin = new Vector2(0.76f, 1f);
            notchTop.rectTransform.anchorMax = new Vector2(0.76f, 1f);
            notchTop.rectTransform.sizeDelta = new Vector2(16f, 16f);

            var notchBot = SpikeMetaVisualFactory.CreateImage("NotchBot", bg.transform, SpikeMetaVisualFactory.GetCircleFillSprite(), SpikeMetaVisualFactory.BgObsidian);
            notchBot.rectTransform.anchorMin = new Vector2(0.76f, 0f);
            notchBot.rectTransform.anchorMax = new Vector2(0.76f, 0f);
            notchBot.rectTransform.sizeDelta = new Vector2(16f, 16f);

            // Right Stub Circular Arrow Stamp Medallion
            var stampMedallion = SpikeMetaVisualFactory.CreateImage(
                "TicketStampMedallion",
                bg.transform,
                SpikeMetaVisualFactory.GetCircleFillSprite(),
                SpikeMetaVisualFactory.TicketInk);
            stampMedallion.rectTransform.anchorMin = new Vector2(0.88f, 0.58f);
            stampMedallion.rectTransform.anchorMax = new Vector2(0.88f, 0.58f);
            stampMedallion.rectTransform.sizeDelta = new Vector2(54f, 54f);

            var playIcon = SpikeMetaVisualFactory.CreateIcon("Arrow", stampMedallion.transform, MetaIconKind.Play, SpikeMetaVisualFactory.Gold, new Vector2(22f, 22f));
            playIcon.rectTransform.anchoredPosition = Vector2.zero;

            stubStarsOut = SpikeMetaVisualFactory.CreateText(
                "StubStars",
                bg.transform,
                "★ 0/24",
                12,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TicketInk,
                TextAnchor.MiddleCenter);
            stubStarsOut.rectTransform.anchorMin = new Vector2(0.77f, 0.08f);
            stubStarsOut.rectTransform.anchorMax = new Vector2(0.99f, 0.32f);
            stubStarsOut.rectTransform.offsetMin = Vector2.zero;
            stubStarsOut.rectTransform.offsetMax = Vector2.zero;

            var fx = NightTicketButtonFX.Attach(btn, NightButtonEffectKind.TicketStamp, SpikeMetaVisualFactory.Gold);
            if (fx != null)
            {
                fx.Configure(NightButtonEffectKind.TicketStamp, SpikeMetaVisualFactory.Gold, stampMedallion.rectTransform);
            }

            btn.onClick.AddListener(() => onClick?.Invoke());
            return btn;
        }

        private static Button BuildPvPEntryCard(
            RectTransform parent,
            out Text subtitleOut,
            out Image statusPillBg,
            out Text statusPillText,
            Action onClick)
        {
            var btn = SpikeMetaVisualFactory.CreateStyledButton(
                "PlayPvPBtn",
                parent,
                string.Empty,
                SpikeMetaVisualFactory.PanelCharcoalDeep,
                SpikeMetaVisualFactory.HairlineStrong,
                SpikeMetaVisualFactory.TextPrimary,
                24,
                out var bg,
                out _,
                out var emptyLbl);
            emptyLbl.gameObject.SetActive(false);

            bg.rectTransform.anchorMin = new Vector2(0f, 0.435f);
            bg.rectTransform.anchorMax = new Vector2(1f, 0.645f);
            bg.rectTransform.offsetMin = Vector2.zero;
            bg.rectTransform.offsetMax = Vector2.zero;
            NightTicketButtonFX.Attach(btn, NightButtonEffectKind.CornerReticle, SpikeMetaVisualFactory.Gold);

            var iconBox = SpikeMetaVisualFactory.CreateFramedPanel(
                "IconBox",
                bg.transform,
                new Color(1f, 1f, 1f, 0.05f),
                SpikeMetaVisualFactory.HairlineSoft,
                out _,
                raycastTarget: false);
            iconBox.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            iconBox.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            iconBox.rectTransform.pivot = new Vector2(0f, 0.5f);
            iconBox.rectTransform.anchoredPosition = new Vector2(18f, 0f);
            iconBox.rectTransform.sizeDelta = new Vector2(52f, 52f);

            var swIcon = SpikeMetaVisualFactory.CreateIcon("Swords", iconBox.transform, MetaIconKind.Swords, SpikeMetaVisualFactory.Gold, new Vector2(25f, 25f));
            swIcon.rectTransform.anchoredPosition = Vector2.zero;

            var titleTxt = SpikeMetaVisualFactory.CreateText(
                "Title",
                bg.transform,
                "Play PvP",
                27,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TextPrimary,
                TextAnchor.LowerLeft);
            titleTxt.rectTransform.anchorMin = new Vector2(0f, 0.48f);
            titleTxt.rectTransform.anchorMax = new Vector2(0.72f, 0.94f);
            titleTxt.rectTransform.offsetMin = new Vector2(84f, 0f);
            titleTxt.rectTransform.offsetMax = Vector2.zero;

            subtitleOut = SpikeMetaVisualFactory.CreateText(
                "Subtitle",
                bg.transform,
                "DIAMOND ARENA  •  STAKE 3 - 10",
                12,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TextSecondary,
                TextAnchor.UpperLeft);
            subtitleOut.rectTransform.anchorMin = new Vector2(0f, 0.10f);
            subtitleOut.rectTransform.anchorMax = new Vector2(0.78f, 0.48f);
            subtitleOut.rectTransform.offsetMin = new Vector2(84f, 0f);
            subtitleOut.rectTransform.offsetMax = Vector2.zero;

            statusPillBg = SpikeMetaVisualFactory.CreateFramedPanel(
                "EligibilityPill",
                bg.transform,
                new Color(0.94f, 0.71f, 0.30f, 0.16f),
                SpikeMetaVisualFactory.HairlineGoldSubtle,
                out _,
                pill: true,
                raycastTarget: false);
            statusPillBg.rectTransform.anchorMin = new Vector2(1f, 0.5f);
            statusPillBg.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            statusPillBg.rectTransform.pivot = new Vector2(1f, 0.5f);
            statusPillBg.rectTransform.anchoredPosition = new Vector2(-18f, 0f);
            statusPillBg.rectTransform.sizeDelta = new Vector2(138f, 32f);

            statusPillText = SpikeMetaVisualFactory.CreateText("Txt", statusPillBg.transform, "ELIGIBLE ›", 12, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleCenter);
            SpikeMetaVisualFactory.StretchFull(statusPillText.rectTransform, 4f);

            btn.onClick.AddListener(() => onClick?.Invoke());
            return btn;
        }

        private static Button BuildHorizontalUtilityRow(
            RectTransform parent,
            string name,
            float yMin,
            float yMax,
            MetaIconKind iconKind,
            Color accentColor,
            string title,
            string initialBadge,
            out Text subtitleOut,
            Action onClick)
        {
            var btn = SpikeMetaVisualFactory.CreateStyledButton(
                name,
                parent,
                string.Empty,
                SpikeMetaVisualFactory.PanelCharcoal,
                SpikeMetaVisualFactory.HairlineSoft,
                SpikeMetaVisualFactory.TextPrimary,
                18,
                out var bg,
                out _,
                out var emptyLbl);
            emptyLbl.gameObject.SetActive(false);

            bg.rectTransform.anchorMin = new Vector2(0f, yMin);
            bg.rectTransform.anchorMax = new Vector2(1f, yMax);
            bg.rectTransform.offsetMin = Vector2.zero;
            bg.rectTransform.offsetMax = Vector2.zero;
            NightTicketButtonFX.Attach(btn, NightButtonEffectKind.AccentSlide, accentColor);

            var icon = SpikeMetaVisualFactory.CreateIcon("Icon", bg.transform, iconKind, accentColor, new Vector2(22f, 22f));
            icon.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            icon.rectTransform.pivot = new Vector2(0f, 0.5f);
            icon.rectTransform.anchoredPosition = new Vector2(20f, 0f);

            var titleTxt = SpikeMetaVisualFactory.CreateText(
                "Title",
                bg.transform,
                title,
                18,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TextPrimary,
                TextAnchor.MiddleLeft);
            titleTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
            titleTxt.rectTransform.anchorMax = new Vector2(0.62f, 1f);
            titleTxt.rectTransform.offsetMin = new Vector2(54f, 0f);
            titleTxt.rectTransform.offsetMax = Vector2.zero;

            subtitleOut = SpikeMetaVisualFactory.CreateText(
                "BadgeText",
                bg.transform,
                initialBadge,
                13,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TextSecondary,
                TextAnchor.MiddleRight);
            subtitleOut.rectTransform.anchorMin = new Vector2(0.56f, 0f);
            subtitleOut.rectTransform.anchorMax = new Vector2(1f, 1f);
            subtitleOut.rectTransform.offsetMin = Vector2.zero;
            subtitleOut.rectTransform.offsetMax = new Vector2(-18f, 0f);

            btn.onClick.AddListener(() => onClick?.Invoke());
            return btn;
        }

        public override void Refresh()
        {
            SpikeMetaDataService svc = Host.DataService;
            PlayerSaveData save = svc.PlayerData;
            BaseDataRoot baseData = svc.BaseData;

            topResourceBar.Refresh(svc);

            OwnedCharacterData eqOwned = svc.GetEquippedOwnedCharacter();
            CharacterBaseData eqBase = svc.GetEquippedBaseCharacter();
            string charName = eqBase != null ? eqBase.name : "K. TANAKA";
            int jersey = eqBase != null ? eqBase.jerseyNumber : 7;
            string rarity = eqBase != null ? eqBase.rarity : "C";
            string pose = eqBase != null ? eqBase.spritePose : "idle";
            string pos = eqBase != null ? eqBase.position : "WS";

            heroStageRig.Bind(pose, $"#{jersey:00}", warmLighting: true, mirrorX: false);
            equippedRarityBadge.Bind(baseData, rarity);
            equippedNameText.text = $"{charName}  <color=#8A919B>#{jersey:00}</color>";

            int bt = eqOwned != null ? eqOwned.breakthroughTier : 0;
            equippedBtPill.gameObject.SetActive(bt > 0);
            if (bt > 0) equippedBtText.text = $"+{bt}";

            int lv = eqOwned != null ? eqOwned.level : 1;
            int ovr = eqOwned != null ? eqOwned.Overall : (eqBase != null ? eqBase.BaseOverall : 100);
            equippedLvPosText.text = $"EQUIPPED   •   {pos}   •   LV.{lv}   •   <color=#F0B64C>OVR {ovr}</color>";

            if (eqOwned != null)
            {
                equippedStatsText.text =
                    $"<color=#8A919B>ATK</color> {eqOwned.attack}   <color=#8A919B>DEF</color> {eqOwned.defense}   <color=#8A919B>SPD</color> {eqOwned.speed}   <color=#8A919B>JMP</color> {eqOwned.jump}";
            }

            StageBaseData highestStage = null;
            int earnedStarsTotal = 0;
            int maxStarsTotal = (baseData.stages != null ? baseData.stages.Count : 8) * 3;
            if (baseData.stages != null)
            {
                for (int i = 0; i < baseData.stages.Count; i++)
                {
                    var st = baseData.stages[i];
                    var prog = svc.GetStageProgress(st.id);
                    if (prog != null)
                    {
                        earnedStarsTotal += Mathf.Clamp(prog.bestStars, 0, 3);
                        if (prog.unlocked) highestStage = st;
                    }
                }
                if (highestStage == null && baseData.stages.Count > 0) highestStage = baseData.stages[0];
            }

            pveSubtitleText.text = highestStage != null
                ? $"STAGE {highestStage.stageNumber:00}: {highestStage.title.ToUpperInvariant()}  •  FIRST TO 11"
                : "CAMPAIGN STAGES  •  FIRST TO 11 PTS";
            if (pveStubStarsText != null)
            {
                pveStubStarsText.text = $"★ {earnedStarsTotal}/{maxStarsTotal}";
            }

            int minStake = baseData.matchRules != null ? baseData.matchRules.pvpMinStake : 3;
            int maxStake = baseData.matchRules != null ? baseData.matchRules.pvpMaxStake : 10;
            pvpSubtitleText.text = $"STAKE {minStake}–{maxStake} DIAMONDS  •  2× WINNER POT";

            bool eligiblePvp = save.diamonds >= minStake;
            if (pvpStatusBadgeText != null)
            {
                pvpStatusBadgeText.text = eligiblePvp ? "✓ ELIGIBLE ›" : $"NEED {minStake}+ ◆";
                pvpStatusBadgeText.color = eligiblePvp ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.TextMuted;
            }
            if (pvpStatusBadgeBg != null)
            {
                pvpStatusBadgeBg.color = eligiblePvp
                    ? new Color(0.94f, 0.71f, 0.30f, 0.16f)
                    : new Color(1f, 1f, 1f, 0.05f);
            }

            int pullCost = baseData.matchRules != null ? baseData.matchRules.gachaCostDiamonds : 1;
            int tenCost = svc.GetTenPullDiamondCost();
            shopSubtitleText.text = $"x1: {pullCost}◆ · x10: {tenCost}◆   <color=#F0B64C>({save.diamonds} ◆)</color>";

            int totalChars = baseData.characters != null ? baseData.characters.Count : 18;
            playersSubtitleText.text = $"<color=#63D297>{save.ownedCharacters.Count:00}/{totalChars:00} Owned</color>  ›";

            int totalStones = InventoryBagView.CountTotalOwnedStones(svc);
            if (bagSubtitleText != null)
            {
                bagSubtitleText.text = $"<color=#67B7E8>{totalStones} Stones</color>  ›";
            }
        }
    }

    // =========================================================================
    // SCENE 02 — PvE CAMPAIGN (Option C: 4x2 Grid, ??? Mystery Lock,
    //            1:1 Square Opponent Card w/ Symbolic Ring & Details Popup)
    // =========================================================================
    public sealed class PvEStageSelectView : MetaSceneViewBase
    {
        public override MetaHubSceneId SceneId => MetaHubSceneId.PvEStageSelect;

        private sealed class StageCardRefs
        {
            public string stageId;
            public Button button;
            public NightTicketButtonFX fx;
            public Image bg;
            public Image border;
            public Text stageNumText;
            public Text titleText;
            public StarRowWidget stars;
            public Image lockIcon;
            public Text stateLabel;
        }

        private Image arenaBgImage;
        private MetaTopHudBar topHudBar;
        private Text gridProgressSummaryText;
        private RectTransform grid4x2Container;
        private readonly List<StageCardRefs> stageCards = new List<StageCardRefs>();

        // Right Stage Dossier
        private Text slipStageCodeText;
        private Text slipTitleText;
        private StarRowWidget slipBestStars;
        private Text difficultyValueText;
        private readonly Image[] difficultySegments = new Image[4];

        // 1:1 Square Opponent Card inside Dossier
        private Image oppSquareBorder;
        private Image oppSquarePortrait;
        private RarityBadgeWidget oppSquareRarityBadge;
        private Text oppSquareMysteryMark;
        private Text oppSquareNameText;
        private Text oppSquareHeightPosText;
        private CircularPoolRingWidget oppSymbolicRing;
        private readonly Image[] oppBtPips = new Image[5];
        private Button oppDetailsButton;
        private Image oppDetailsBtnBg;
        private Text oppDetailsBtnLabel;

        // Objectives & Rewards
        private Text ruleWinConditionText;
        private Text ruleWinGoldText;
        private Text ruleTwoStarConditionText;
        private Text ruleTwoStarExpText;
        private Text ruleThreeStarConditionText;
        private Text ruleThreeStarDiamondText;
        private Image threeStarStatusBadge;
        private Image threeStarStatusBorder;
        private Text threeStarStatusText;

        private Button startMatchButton;
        private Image startMatchBg;
        private Image startMatchBorder;
        private Text startMatchLabel;

        // Modal_Campaign_OppDetails
        private RectTransform oppDetailsModalRoot;
        private MetaModalEntranceAnimator oppDetailsModalAnimator;
        private RarityBadgeWidget modalOppRarity;
        private Text modalOppTitleText;
        private Text modalOppMetaText;
        private Image modalOppSilhouette;
        private StatBarRowWidget modalAtkBar;
        private StatBarRowWidget modalDefBar;
        private StatBarRowWidget modalSpdBar;
        private StatBarRowWidget modalJmpBar;

        protected override void BuildLayout(RectTransform fullBleed, RectTransform safe)
        {
            arenaBgImage = SpikeMetaVisualFactory.CreateImage("DynamicArenaBg", fullBleed, SpikeMetaVisualFactory.GetArenaSprite("Gym"), new Color(0.68f, 0.72f, 0.78f, 1f));
            SpikeMetaVisualFactory.StretchFull(arenaBgImage.rectTransform);

            var wash = SpikeMetaVisualFactory.CreateImage("ObsidianWash", fullBleed, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.045f, 0.052f, 0.068f, 0.66f));
            SpikeMetaVisualFactory.StretchFull(wash.rectTransform);

            var vignette = SpikeMetaVisualFactory.CreateImage("Vignette", fullBleed, SpikeMetaVisualFactory.GetEdgeVignetteSprite(), Color.white);
            SpikeMetaVisualFactory.StretchFull(vignette.rectTransform);

            topHudBar = new MetaTopHudBar(safe, Host, "CAMPAIGN CIRCUIT  •  1V1", showBackButton: true, customBackAction: () => Host.NavigateTo(MetaHubSceneId.MainMenu));

            // -----------------------------------------------------------------
            // LEFT COLUMN: 4x2 STAGE CIRCUIT GRID (0.00 .. 0.525)
            // -----------------------------------------------------------------
            var leftPanel = SpikeMetaVisualFactory.CreateFramedPanel(
                "CampaignGridOverlay",
                safe,
                SpikeMetaVisualFactory.PanelCharcoal,
                SpikeMetaVisualFactory.HairlineSoft,
                out _);
            leftPanel.rectTransform.anchorMin = new Vector2(0f, 0.01f);
            leftPanel.rectTransform.anchorMax = new Vector2(0.525f, 0.915f);
            leftPanel.rectTransform.offsetMin = Vector2.zero;
            leftPanel.rectTransform.offsetMax = Vector2.zero;

            var gridHeader = SpikeMetaVisualFactory.CreateText(
                "GridHeader",
                leftPanel.transform,
                "SELECT CIRCUIT STAGE  (4 × 2)",
                15,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TextPrimary,
                TextAnchor.MiddleLeft);
            gridHeader.rectTransform.anchorMin = new Vector2(0f, 1f);
            gridHeader.rectTransform.anchorMax = new Vector2(0.65f, 1f);
            gridHeader.rectTransform.offsetMin = new Vector2(20f, -44f);
            gridHeader.rectTransform.offsetMax = new Vector2(0f, -10f);

            gridProgressSummaryText = SpikeMetaVisualFactory.CreateText(
                "GridSummary",
                leftPanel.transform,
                "★ 0 / 24 STARS",
                14,
                FontStyle.Bold,
                SpikeMetaVisualFactory.Gold,
                TextAnchor.MiddleRight);
            gridProgressSummaryText.rectTransform.anchorMin = new Vector2(0.62f, 1f);
            gridProgressSummaryText.rectTransform.anchorMax = new Vector2(1f, 1f);
            gridProgressSummaryText.rectTransform.offsetMin = Vector2.zero;
            gridProgressSummaryText.rectTransform.offsetMax = new Vector2(-20f, -10f);

            var gridHdrDiv = SpikeMetaVisualFactory.CreateImage("Div", leftPanel.transform, SpikeMetaVisualFactory.GetWhiteSprite(), SpikeMetaVisualFactory.HairlineSoft);
            gridHdrDiv.rectTransform.anchorMin = new Vector2(0f, 1f);
            gridHdrDiv.rectTransform.anchorMax = new Vector2(1f, 1f);
            gridHdrDiv.rectTransform.offsetMin = new Vector2(18f, -48f);
            gridHdrDiv.rectTransform.offsetMax = new Vector2(-18f, -47f);

            grid4x2Container = SpikeMetaVisualFactory.CreateRect(
                "StageGrid4x2",
                leftPanel.transform,
                Vector2.zero,
                Vector2.one,
                new Vector2(16f, 16f),
                new Vector2(-16f, -58f));

            // -----------------------------------------------------------------
            // RIGHT COLUMN: STAGE DOSSIER + 1:1 SQUARE OPPONENT CARD (0.54 .. 1.00)
            // -----------------------------------------------------------------
            var dossier = SpikeMetaVisualFactory.CreateFramedPanel(
                "MatchBriefingSlip",
                safe,
                SpikeMetaVisualFactory.PanelCharcoalDeep,
                SpikeMetaVisualFactory.HairlineStrong,
                out _);
            dossier.rectTransform.anchorMin = new Vector2(0.54f, 0.01f);
            dossier.rectTransform.anchorMax = new Vector2(1f, 0.915f);
            dossier.rectTransform.offsetMin = Vector2.zero;
            dossier.rectTransform.offsetMax = Vector2.zero;

            var topGoldAccent = SpikeMetaVisualFactory.CreateImage("TopAccent", dossier.transform, SpikeMetaVisualFactory.GetWhiteSprite(), SpikeMetaVisualFactory.Gold);
            topGoldAccent.rectTransform.anchorMin = new Vector2(0f, 1f);
            topGoldAccent.rectTransform.anchorMax = new Vector2(1f, 1f);
            topGoldAccent.rectTransform.offsetMin = new Vector2(1f, -2.5f);
            topGoldAccent.rectTransform.offsetMax = new Vector2(-1f, 0f);

            // Top-Left of Dossier (0.00 .. 0.56 width, 0.58 .. 0.98 height): Stage Title, Stars & Difficulty Meter
            var dossierInfoArea = SpikeMetaVisualFactory.CreateRect(
                "DossierLeftMeta",
                dossier.transform,
                new Vector2(0f, 0.56f),
                new Vector2(0.56f, 0.98f),
                new Vector2(22f, 4f),
                new Vector2(-8f, -12f));

            slipStageCodeText = SpikeMetaVisualFactory.CreateText("StageCode", dossierInfoArea, "STAGE 01  •  GYM", 12, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.MiddleLeft);
            slipStageCodeText.rectTransform.anchorMin = new Vector2(0f, 0.84f);
            slipStageCodeText.rectTransform.anchorMax = new Vector2(1f, 1f);
            slipStageCodeText.rectTransform.offsetMin = Vector2.zero;
            slipStageCodeText.rectTransform.offsetMax = Vector2.zero;

            slipTitleText = SpikeMetaVisualFactory.CreateText("StageTitle", dossierInfoArea, "SCHOOLYARD WARMUP", 26, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.UpperLeft, wrap: true);
            slipTitleText.lineSpacing = 1.08f;
            slipTitleText.rectTransform.anchorMin = new Vector2(0f, 0.44f);
            slipTitleText.rectTransform.anchorMax = new Vector2(1f, 0.84f);
            slipTitleText.rectTransform.offsetMin = Vector2.zero;
            slipTitleText.rectTransform.offsetMax = Vector2.zero;

            var bestLbl = SpikeMetaVisualFactory.CreateText("BestLbl", dossierInfoArea, "RECORD", 11, FontStyle.Bold, SpikeMetaVisualFactory.TextMuted, TextAnchor.MiddleLeft);
            bestLbl.rectTransform.anchorMin = new Vector2(0f, 0.25f);
            bestLbl.rectTransform.anchorMax = new Vector2(0.32f, 0.43f);
            bestLbl.rectTransform.offsetMin = Vector2.zero;
            bestLbl.rectTransform.offsetMax = Vector2.zero;

            slipBestStars = new StarRowWidget(dossierInfoArea, "SlipStars", 20f, 5f);
            slipBestStars.Root.anchorMin = new Vector2(0f, 0.34f);
            slipBestStars.Root.anchorMax = new Vector2(0f, 0.34f);
            slipBestStars.Root.pivot = new Vector2(0f, 0.5f);
            slipBestStars.Root.anchoredPosition = new Vector2(72f, 0f);

            // Difficulty Bar Field
            var diffLbl = SpikeMetaVisualFactory.CreateText("DiffLbl", dossierInfoArea, "DIFFICULTY", 11, FontStyle.Bold, SpikeMetaVisualFactory.TextMuted, TextAnchor.MiddleLeft);
            diffLbl.rectTransform.anchorMin = new Vector2(0f, 0.02f);
            diffLbl.rectTransform.anchorMax = new Vector2(0.36f, 0.22f);
            diffLbl.rectTransform.offsetMin = Vector2.zero;
            diffLbl.rectTransform.offsetMax = Vector2.zero;

            for (int s = 0; s < 4; s++)
            {
                var seg = SpikeMetaVisualFactory.CreateImage($"DiffSeg_{s}", dossierInfoArea, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(1f, 1f, 1f, 0.12f));
                seg.rectTransform.anchorMin = new Vector2(0f, 0.12f);
                seg.rectTransform.anchorMax = new Vector2(0f, 0.12f);
                seg.rectTransform.pivot = new Vector2(0f, 0.5f);
                seg.rectTransform.anchoredPosition = new Vector2(88f + s * 28f, 0f);
                seg.rectTransform.sizeDelta = new Vector2(23f, 7f);
                difficultySegments[s] = seg;
            }

            difficultyValueText = SpikeMetaVisualFactory.CreateText("DiffVal", dossierInfoArea, "EASY", 12, FontStyle.Bold, SpikeMetaVisualFactory.Emerald, TextAnchor.MiddleLeft);
            difficultyValueText.rectTransform.anchorMin = new Vector2(0f, 0.02f);
            difficultyValueText.rectTransform.anchorMax = new Vector2(1f, 0.22f);
            difficultyValueText.rectTransform.offsetMin = new Vector2(206f, 0f);
            difficultyValueText.rectTransform.offsetMax = Vector2.zero;

            // Top-Right of Dossier: Compact 1:1 SQUARE OPPONENT CARD (Avatar, Pos, Height, Symbolic Ring, BT, Details Btn)
            BuildSquareOpponentCard(dossier.transform);

            var midDiv = SpikeMetaVisualFactory.CreateImage("MidDiv", dossier.transform, SpikeMetaVisualFactory.GetWhiteSprite(), SpikeMetaVisualFactory.HairlineSoft);
            midDiv.rectTransform.anchorMin = new Vector2(0f, 0.535f);
            midDiv.rectTransform.anchorMax = new Vector2(1f, 0.535f);
            midDiv.rectTransform.offsetMin = new Vector2(22f, 0f);
            midDiv.rectTransform.offsetMax = new Vector2(-22f, 1f);

            // Middle of Dossier (0.14 .. 0.52): 3 Dynamic Objective & Reward Rows
            ruleWinGoldText = BuildCompactRuleRow(dossier.transform, 0.405f, 0.515f, MetaIconKind.Gold, SpikeMetaVisualFactory.Gold, out ruleWinConditionText, out _);
            ruleTwoStarExpText = BuildCompactRuleRow(dossier.transform, 0.285f, 0.395f, MetaIconKind.Exp, SpikeMetaVisualFactory.Emerald, out ruleTwoStarConditionText, out _);
            ruleThreeStarDiamondText = BuildCompactRuleRow(dossier.transform, 0.165f, 0.275f, MetaIconKind.Diamond, SpikeMetaVisualFactory.Cyan, out ruleThreeStarConditionText, out var row3Root);

            threeStarStatusBadge = SpikeMetaVisualFactory.CreateFramedPanel(
                "FirstClearBadge",
                row3Root,
                new Color(0.94f, 0.71f, 0.30f, 0.16f),
                SpikeMetaVisualFactory.Gold,
                out threeStarStatusBorder,
                pill: true,
                raycastTarget: false);
            threeStarStatusBadge.rectTransform.anchorMin = new Vector2(1f, 0.5f);
            threeStarStatusBadge.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            threeStarStatusBadge.rectTransform.pivot = new Vector2(1f, 0.5f);
            threeStarStatusBadge.rectTransform.anchoredPosition = new Vector2(-12f, 0f);
            threeStarStatusBadge.rectTransform.sizeDelta = new Vector2(118f, 24f);
            threeStarStatusText = SpikeMetaVisualFactory.CreateText("StatusTxt", threeStarStatusBadge.transform, "FIRST CLEAR", 10, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleCenter);
            SpikeMetaVisualFactory.StretchFull(threeStarStatusText.rectTransform, 3f);

            // Bottom Primary Gold CTA (0.025 .. 0.14)
            startMatchButton = SpikeMetaVisualFactory.CreateStyledButton(
                "StartStageMatchBtn",
                dossier.transform,
                "START STAGE 01",
                SpikeMetaVisualFactory.Gold,
                SpikeMetaVisualFactory.GoldBright,
                SpikeMetaVisualFactory.TicketInk,
                20,
                out startMatchBg,
                out startMatchBorder,
                out startMatchLabel);
            startMatchBg.rectTransform.anchorMin = new Vector2(0f, 0.025f);
            startMatchBg.rectTransform.anchorMax = new Vector2(1f, 0.140f);
            startMatchBg.rectTransform.offsetMin = new Vector2(22f, 0f);
            startMatchBg.rectTransform.offsetMax = new Vector2(-22f, 0f);
            NightTicketButtonFX.Attach(startMatchButton, NightButtonEffectKind.FoilWave, SpikeMetaVisualFactory.Gold);
            startMatchButton.onClick.AddListener(HandleStartStageClicked);
            SpikeMetaAudioController.BindButtonSfx(startMatchButton, MetaUiSfxKind.Primary);

            BuildOpponentDetailsModal(Root);
        }

        private void BuildSquareOpponentCard(Transform dossierParent)
        {
            var hostArea = SpikeMetaVisualFactory.CreateRect(
                "OpponentSquareHost",
                dossierParent,
                new Vector2(0.57f, 0.555f),
                new Vector2(1f, 0.975f),
                new Vector2(4f, 4f),
                new Vector2(-22f, -8f));

            var sqPanel = SpikeMetaVisualFactory.CreateFramedPanel(
                "OpponentSquareCard",
                hostArea,
                new Color(0.045f, 0.052f, 0.068f, 0.90f),
                SpikeMetaVisualFactory.HairlineStrong,
                out oppSquareBorder,
                raycastTarget: false);
            SpikeMetaVisualFactory.StretchFull(sqPanel.rectTransform);
            var aspect = sqPanel.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = 1.0f;

            // Avatar / Silhouette Box (Upper-Left of Square)
            var avatarFrame = SpikeMetaVisualFactory.CreateFramedPanel(
                "AvatarBox",
                sqPanel.transform,
                new Color(1f, 1f, 1f, 0.04f),
                SpikeMetaVisualFactory.HairlineSoft,
                out _,
                raycastTarget: false);
            avatarFrame.rectTransform.anchorMin = new Vector2(0.06f, 0.44f);
            avatarFrame.rectTransform.anchorMax = new Vector2(0.50f, 0.92f);
            avatarFrame.rectTransform.offsetMin = Vector2.zero;
            avatarFrame.rectTransform.offsetMax = Vector2.zero;

            oppSquarePortrait = SpikeMetaVisualFactory.CreateImage(
                "Portrait",
                avatarFrame.transform,
                SpikeMetaVisualFactory.GetCharacterPoseSprite("opponent"),
                Color.white);
            oppSquarePortrait.preserveAspect = true;
            SpikeMetaVisualFactory.StretchFull(oppSquarePortrait.rectTransform, 4f);

            oppSquareMysteryMark = SpikeMetaVisualFactory.CreateText(
                "MysteryMark",
                avatarFrame.transform,
                "?",
                30,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TextMuted,
                TextAnchor.MiddleCenter);
            SpikeMetaVisualFactory.StretchFull(oppSquareMysteryMark.rectTransform);
            oppSquareMysteryMark.gameObject.SetActive(false);

            oppSquareRarityBadge = new RarityBadgeWidget(sqPanel.transform, "OppRank", new Vector2(40f, 22f), 12);
            oppSquareRarityBadge.Background.rectTransform.anchorMin = new Vector2(0.06f, 0.93f);
            oppSquareRarityBadge.Background.rectTransform.anchorMax = new Vector2(0.06f, 0.93f);
            oppSquareRarityBadge.Background.rectTransform.pivot = new Vector2(0f, 1f);
            oppSquareRarityBadge.Background.rectTransform.anchoredPosition = new Vector2(2f, -2f);

            // Symbolic Upgrade Ring (Upper-Right of Square — symbolicOnly: true, NO numbers inside!)
            oppSymbolicRing = new CircularPoolRingWidget(sqPanel.transform, "SymbolicUpgradeRing", 58f, symbolicOnly: true);
            oppSymbolicRing.Root.anchorMin = new Vector2(0.76f, 0.72f);
            oppSymbolicRing.Root.anchorMax = new Vector2(0.76f, 0.72f);
            oppSymbolicRing.Root.pivot = new Vector2(0.5f, 0.5f);
            oppSymbolicRing.Root.anchoredPosition = Vector2.zero;

            var upgCap = SpikeMetaVisualFactory.CreateText(
                "UpgTag",
                oppSymbolicRing.Root,
                "UPG",
                10,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TextMuted,
                TextAnchor.MiddleCenter);
            SpikeMetaVisualFactory.StretchFull(upgCap.rectTransform);

            // Symbolic Breakthrough Pips Row under Ring
            var btLbl = SpikeMetaVisualFactory.CreateText("BtTag", sqPanel.transform, "BT", 10, FontStyle.Bold, SpikeMetaVisualFactory.TextMuted, TextAnchor.MiddleLeft);
            btLbl.rectTransform.anchorMin = new Vector2(0.54f, 0.43f);
            btLbl.rectTransform.anchorMax = new Vector2(0.68f, 0.54f);
            btLbl.rectTransform.offsetMin = Vector2.zero;
            btLbl.rectTransform.offsetMax = Vector2.zero;

            for (int p = 0; p < 5; p++)
            {
                var pip = SpikeMetaVisualFactory.CreateImage($"BtPip_{p}", sqPanel.transform, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(1f, 1f, 1f, 0.14f));
                pip.rectTransform.anchorMin = new Vector2(0.68f + p * 0.056f, 0.485f);
                pip.rectTransform.anchorMax = new Vector2(0.68f + p * 0.056f, 0.485f);
                pip.rectTransform.sizeDelta = new Vector2(8f, 5f);
                oppBtPips[p] = pip;
            }

            // Rival Name & Position + Height inside lower half of Square
            oppSquareNameText = SpikeMetaVisualFactory.CreateText(
                "OppName",
                sqPanel.transform,
                "ROOKIE BLOCKER",
                13,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TextPrimary,
                TextAnchor.MiddleLeft);
            oppSquareNameText.rectTransform.anchorMin = new Vector2(0.06f, 0.28f);
            oppSquareNameText.rectTransform.anchorMax = new Vector2(0.94f, 0.42f);
            oppSquareNameText.rectTransform.offsetMin = Vector2.zero;
            oppSquareNameText.rectTransform.offsetMax = Vector2.zero;

            oppSquareHeightPosText = SpikeMetaVisualFactory.CreateText(
                "OppHeightPos",
                sqPanel.transform,
                "WS  •  180 cm",
                11,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TextSecondary,
                TextAnchor.MiddleLeft);
            oppSquareHeightPosText.rectTransform.anchorMin = new Vector2(0.06f, 0.17f);
            oppSquareHeightPosText.rectTransform.anchorMax = new Vector2(0.94f, 0.29f);
            oppSquareHeightPosText.rectTransform.offsetMin = Vector2.zero;
            oppSquareHeightPosText.rectTransform.offsetMax = Vector2.zero;

            // Details Button at Bottom of Square
            oppDetailsButton = SpikeMetaVisualFactory.CreateStyledButton(
                "OppStatDetailsBtn",
                sqPanel.transform,
                "Chi tiết chỉ số ›",
                SpikeMetaVisualFactory.PanelCharcoal,
                SpikeMetaVisualFactory.HairlineStrong,
                SpikeMetaVisualFactory.Gold,
                11,
                out oppDetailsBtnBg,
                out _,
                out oppDetailsBtnLabel);
            oppDetailsBtnBg.rectTransform.anchorMin = new Vector2(0.06f, 0.04f);
            oppDetailsBtnBg.rectTransform.anchorMax = new Vector2(0.94f, 0.165f);
            oppDetailsBtnBg.rectTransform.offsetMin = Vector2.zero;
            oppDetailsBtnBg.rectTransform.offsetMax = Vector2.zero;
            NightTicketButtonFX.Attach(oppDetailsButton, NightButtonEffectKind.CornerReticle, SpikeMetaVisualFactory.Gold);
            oppDetailsButton.onClick.AddListener(OpenOpponentDetailsModal);
        }

        private static Text BuildCompactRuleRow(
            Transform parent,
            float yMin,
            float yMax,
            MetaIconKind iconKind,
            Color accent,
            out Text conditionTextOut,
            out RectTransform rowRect)
        {
            var box = SpikeMetaVisualFactory.CreateFramedPanel("RuleRow", parent, SpikeMetaVisualFactory.PanelCharcoalLight, SpikeMetaVisualFactory.HairlineSoft, out _, raycastTarget: false);
            box.rectTransform.anchorMin = new Vector2(0f, yMin);
            box.rectTransform.anchorMax = new Vector2(1f, yMax);
            box.rectTransform.offsetMin = new Vector2(22f, 0f);
            box.rectTransform.offsetMax = new Vector2(-22f, 0f);
            rowRect = box.rectTransform;

            var icon = SpikeMetaVisualFactory.CreateIcon("Icon", box.transform, iconKind, accent, new Vector2(22f, 22f));
            icon.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            icon.rectTransform.pivot = new Vector2(0f, 0.5f);
            icon.rectTransform.anchoredPosition = new Vector2(14f, 0f);

            conditionTextOut = SpikeMetaVisualFactory.CreateText("Condition", box.transform, "1 STAR", 11, FontStyle.Bold, SpikeMetaVisualFactory.TextMuted, TextAnchor.LowerLeft);
            conditionTextOut.rectTransform.anchorMin = new Vector2(0f, 0.50f);
            conditionTextOut.rectTransform.anchorMax = new Vector2(1f, 1f);
            conditionTextOut.rectTransform.offsetMin = new Vector2(46f, 0f);
            conditionTextOut.rectTransform.offsetMax = new Vector2(-134f, -4f);

            var rewardTxt = SpikeMetaVisualFactory.CreateText("Reward", box.transform, "+250 GOLD", 15, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.UpperLeft);
            rewardTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
            rewardTxt.rectTransform.anchorMax = new Vector2(1f, 0.52f);
            rewardTxt.rectTransform.offsetMin = new Vector2(46f, 4f);
            rewardTxt.rectTransform.offsetMax = new Vector2(-134f, 0f);
            return rewardTxt;
        }

        private void BuildOpponentDetailsModal(RectTransform parent)
        {
            oppDetailsModalRoot = SpikeMetaVisualFactory.CreateStretchRect("Modal_Campaign_OppDetails", parent);
            var dim = SpikeMetaVisualFactory.CreateImage("Dim", oppDetailsModalRoot, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.02f, 0.03f, 0.05f, 0.86f), raycastTarget: true);
            SpikeMetaVisualFactory.StretchFull(dim.rectTransform);
            var dimBtn = dim.gameObject.AddComponent<Button>();
            dimBtn.transition = Selectable.Transition.None;
            dimBtn.onClick.AddListener(() => oppDetailsModalRoot.gameObject.SetActive(false));

            var card = SpikeMetaVisualFactory.CreateFramedPanel(
                "OppDetailsCard",
                oppDetailsModalRoot,
                SpikeMetaVisualFactory.PanelModal96,
                SpikeMetaVisualFactory.HairlineStrong,
                out _);
            card.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            card.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            card.rectTransform.sizeDelta = new Vector2(680f, 430f);
            oppDetailsModalAnimator = MetaModalEntranceAnimator.Attach(card.rectTransform, Vector2.zero);

            var topBar = SpikeMetaVisualFactory.CreateImage("TopStripe", card.transform, SpikeMetaVisualFactory.GetWhiteSprite(), SpikeMetaVisualFactory.Gold);
            topBar.rectTransform.anchorMin = new Vector2(0f, 1f);
            topBar.rectTransform.anchorMax = new Vector2(1f, 1f);
            topBar.rectTransform.offsetMin = new Vector2(1f, -2.5f);
            topBar.rectTransform.offsetMax = new Vector2(-1f, 0f);

            modalOppRarity = new RarityBadgeWidget(card.transform, "Rarity", new Vector2(52f, 34f), 16);
            modalOppRarity.Background.rectTransform.anchorMin = new Vector2(0f, 1f);
            modalOppRarity.Background.rectTransform.anchorMax = new Vector2(0f, 1f);
            modalOppRarity.Background.rectTransform.pivot = new Vector2(0f, 1f);
            modalOppRarity.Background.rectTransform.anchoredPosition = new Vector2(24f, -20f);

            modalOppTitleText = SpikeMetaVisualFactory.CreateText("OppTitle", card.transform, "OPPONENT SCOUTING REPORT", 23, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleLeft);
            modalOppTitleText.rectTransform.anchorMin = new Vector2(0f, 1f);
            modalOppTitleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            modalOppTitleText.rectTransform.offsetMin = new Vector2(88f, -56f);
            modalOppTitleText.rectTransform.offsetMax = new Vector2(-72f, -18f);

            modalOppMetaText = SpikeMetaVisualFactory.CreateText("OppMeta", card.transform, "WS • 180 cm • OVR 95", 13, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.MiddleLeft);
            modalOppMetaText.rectTransform.anchorMin = new Vector2(0f, 1f);
            modalOppMetaText.rectTransform.anchorMax = new Vector2(1f, 1f);
            modalOppMetaText.rectTransform.offsetMin = new Vector2(88f, -80f);
            modalOppMetaText.rectTransform.offsetMax = new Vector2(-72f, -56f);

            var closeX = SpikeMetaVisualFactory.CreateStyledButton("CloseX", card.transform, string.Empty, SpikeMetaVisualFactory.PanelCharcoalLight, SpikeMetaVisualFactory.HairlineSoft, Color.white, 14, out var xBg, out _, out _);
            xBg.rectTransform.anchorMin = new Vector2(1f, 1f);
            xBg.rectTransform.anchorMax = new Vector2(1f, 1f);
            xBg.rectTransform.pivot = new Vector2(1f, 1f);
            xBg.rectTransform.anchoredPosition = new Vector2(-20f, -18f);
            xBg.rectTransform.sizeDelta = new Vector2(38f, 38f);
            SpikeMetaVisualFactory.CreateIcon("X", xBg.transform, MetaIconKind.Close, SpikeMetaVisualFactory.TextPrimary, new Vector2(16f, 16f));
            closeX.onClick.AddListener(() => oppDetailsModalRoot.gameObject.SetActive(false));

            // Left Portrait Frame inside Modal
            var pBox = SpikeMetaVisualFactory.CreateFramedPanel("PortraitBox", card.transform, SpikeMetaVisualFactory.PanelCharcoal, SpikeMetaVisualFactory.HairlineSoft, out _, raycastTarget: false);
            pBox.rectTransform.anchorMin = new Vector2(0f, 0f);
            pBox.rectTransform.anchorMax = new Vector2(0f, 1f);
            pBox.rectTransform.pivot = new Vector2(0f, 0.5f);
            pBox.rectTransform.offsetMin = new Vector2(24f, 88f);
            pBox.rectTransform.offsetMax = new Vector2(224f, -96f);

            modalOppSilhouette = SpikeMetaVisualFactory.CreateImage("Sil", pBox.transform, SpikeMetaVisualFactory.GetCharacterPoseSprite("opponent"), Color.white);
            modalOppSilhouette.preserveAspect = true;
            SpikeMetaVisualFactory.StretchFull(modalOppSilhouette.rectTransform, 10f);

            // Right 4 Fitted Gray Stat Bars (with comparison vs your equipped athlete)
            var statsHost = SpikeMetaVisualFactory.CreateRect("ModalStatsHost", card.transform, Vector2.zero, Vector2.one, new Vector2(244f, 88f), new Vector2(-24f, -96f));
            modalAtkBar = new StatBarRowWidget(statsHost, "ATTACK", 400f, 44f, stretchToParent: true);
            modalAtkBar.Root.anchoredPosition = new Vector2(0f, -4f);
            modalDefBar = new StatBarRowWidget(statsHost, "DEFENSE", 400f, 44f, stretchToParent: true);
            modalDefBar.Root.anchoredPosition = new Vector2(0f, -62f);
            modalSpdBar = new StatBarRowWidget(statsHost, "SPEED", 400f, 44f, stretchToParent: true);
            modalSpdBar.Root.anchoredPosition = new Vector2(0f, -120f);
            modalJmpBar = new StatBarRowWidget(statsHost, "JUMP", 400f, 44f, stretchToParent: true);
            modalJmpBar.Root.anchoredPosition = new Vector2(0f, -178f);

            var closeBtn = SpikeMetaVisualFactory.CreateStyledButton(
                "CloseOppDetailsBtn",
                card.transform,
                "ĐÓNG BẢNG CHI TIẾT",
                SpikeMetaVisualFactory.PanelCharcoal,
                SpikeMetaVisualFactory.Gold,
                SpikeMetaVisualFactory.Gold,
                15,
                out var cBg,
                out _,
                out _);
            cBg.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            cBg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            cBg.rectTransform.pivot = new Vector2(0.5f, 0f);
            cBg.rectTransform.anchoredPosition = new Vector2(0f, 20f);
            cBg.rectTransform.sizeDelta = new Vector2(240f, 48f);
            NightTicketButtonFX.Attach(closeBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);
            closeBtn.onClick.AddListener(() => oppDetailsModalRoot.gameObject.SetActive(false));

            oppDetailsModalRoot.gameObject.SetActive(false);
        }

        private void OpenOpponentDetailsModal()
        {
            SpikeMetaDataService svc = Host.DataService;
            BaseDataRoot baseData = svc.BaseData;
            StageBaseData selected = baseData.GetStage(Host.SelectedStageId);
            if (selected == null) return;
            StageProgressData prog = svc.GetStageProgress(selected.id);
            if (prog != null && !prog.unlocked) return;

            OwnedCharacterData eq = svc.GetEquippedOwnedCharacter();
            int heightCm = GetDerivedOpponentHeightCm(selected.stageNumber);
            int btTier = Mathf.Clamp((selected.stageNumber - 1) / 2, 0, 5);
            int oppOvr = selected.GetOpponentStats().Overall;

            modalOppRarity.Bind(baseData, selected.opponentRarity);
            modalOppTitleText.text = $"{selected.opponentName.ToUpperInvariant()}  <color=#8A919B>#{selected.opponentJerseyNumber:00}</color>";
            modalOppMetaText.text =
                $"STAGE {selected.stageNumber:00} ({selected.difficulty.ToUpperInvariant()})   •   WS   •   {heightCm} cm   •   BT +{btTier}   •   <color=#F0B64C>OVR {oppOvr}</color>";
            modalOppSilhouette.sprite = SpikeMetaVisualFactory.GetCharacterPoseSprite(selected.opponentSpritePose);

            modalAtkBar.Bind(selected.opponentAttack, 200, 0, eq != null ? eq.attack : (int?)null, 200);
            modalDefBar.Bind(selected.opponentDefense, 200, 0, eq != null ? eq.defense : (int?)null, 200);
            modalSpdBar.Bind(selected.opponentSpeed, 200, 0, eq != null ? eq.speed : (int?)null, 200);
            modalJmpBar.Bind(selected.opponentJump, 200, 0, eq != null ? eq.jump : (int?)null, 200);

            oppDetailsModalRoot.gameObject.SetActive(true);
            oppDetailsModalRoot.SetAsLastSibling();
            if (oppDetailsModalAnimator != null) oppDetailsModalAnimator.PlayEntrance();
        }

        private static int GetDerivedOpponentHeightCm(int stageNumber)
        {
            return 175 + Mathf.Clamp(stageNumber, 1, 12) * 3;
        }

        private void EnsureStageCardsBuilt(List<StageBaseData> stages)
        {
            if (stages == null || stageCards.Count == stages.Count) return;

            for (int i = 0; i < stageCards.Count; i++)
            {
                if (stageCards[i].bg != null) UnityEngine.Object.Destroy(stageCards[i].bg.gameObject);
            }
            stageCards.Clear();

            int cols = 4;
            int rows = Mathf.Max(2, Mathf.CeilToInt(stages.Count / (float)cols));

            for (int i = 0; i < stages.Count; i++)
            {
                StageBaseData stage = stages[i];
                int col = i % cols;
                int rowFromTop = i / cols;

                float xMin = col / (float)cols;
                float xMax = (col + 1) / (float)cols;
                float yMax = 1f - (rowFromTop / (float)rows);
                float yMin = 1f - ((rowFromTop + 1) / (float)rows);

                var btn = SpikeMetaVisualFactory.CreateStyledButton(
                    $"StageCard_{stage.id}",
                    grid4x2Container,
                    string.Empty,
                    SpikeMetaVisualFactory.PanelCharcoalDeep,
                    SpikeMetaVisualFactory.HairlineSoft,
                    Color.white,
                    14,
                    out var bg,
                    out var border,
                    out var empty);
                empty.gameObject.SetActive(false);

                bg.rectTransform.anchorMin = new Vector2(xMin, yMin);
                bg.rectTransform.anchorMax = new Vector2(xMax, yMax);
                bg.rectTransform.offsetMin = new Vector2(5f, 6f);
                bg.rectTransform.offsetMax = new Vector2(-5f, -6f);

                var fx = NightTicketButtonFX.Attach(btn, NightButtonEffectKind.CornerReticle, SpikeMetaVisualFactory.Gold);

                var numTxt = SpikeMetaVisualFactory.CreateText("StageNum", bg.transform, $"STAGE {stage.stageNumber:00}", 12, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.MiddleLeft);
                numTxt.rectTransform.anchorMin = new Vector2(0f, 0.78f);
                numTxt.rectTransform.anchorMax = new Vector2(0.80f, 0.96f);
                numTxt.rectTransform.offsetMin = new Vector2(12f, 0f);
                numTxt.rectTransform.offsetMax = Vector2.zero;

                var lockIcon = SpikeMetaVisualFactory.CreateIcon("LockIcon", bg.transform, MetaIconKind.Lock, SpikeMetaVisualFactory.TextMuted, new Vector2(16f, 16f));
                lockIcon.rectTransform.anchorMin = new Vector2(1f, 1f);
                lockIcon.rectTransform.anchorMax = new Vector2(1f, 1f);
                lockIcon.rectTransform.pivot = new Vector2(1f, 1f);
                lockIcon.rectTransform.anchoredPosition = new Vector2(-10f, -10f);

                var titleTxt = SpikeMetaVisualFactory.CreateText("Title", bg.transform, stage.title.ToUpperInvariant(), 16, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleLeft, wrap: true);
                titleTxt.lineSpacing = 1.12f;
                titleTxt.rectTransform.anchorMin = new Vector2(0f, 0.30f);
                titleTxt.rectTransform.anchorMax = new Vector2(1f, 0.76f);
                titleTxt.rectTransform.offsetMin = new Vector2(12f, 0f);
                titleTxt.rectTransform.offsetMax = new Vector2(-12f, 0f);

                var stars = new StarRowWidget(bg.transform, "Stars", 16f, 3f);
                stars.Root.anchorMin = new Vector2(0f, 0.14f);
                stars.Root.anchorMax = new Vector2(0f, 0.14f);
                stars.Root.pivot = new Vector2(0f, 0.5f);
                stars.Root.anchoredPosition = new Vector2(12f, 0f);

                var stateLbl = SpikeMetaVisualFactory.CreateText("StateLabel", bg.transform, "OPEN", 10, FontStyle.Bold, SpikeMetaVisualFactory.TextMuted, TextAnchor.MiddleRight);
                stateLbl.rectTransform.anchorMin = new Vector2(0.45f, 0.04f);
                stateLbl.rectTransform.anchorMax = new Vector2(1f, 0.24f);
                stateLbl.rectTransform.offsetMin = Vector2.zero;
                stateLbl.rectTransform.offsetMax = new Vector2(-10f, 0f);

                string capturedId = stage.id;
                btn.onClick.AddListener(() =>
                {
                    Host.SelectedStageId = capturedId;
                    Refresh();
                });

                stageCards.Add(new StageCardRefs
                {
                    stageId = stage.id,
                    button = btn,
                    fx = fx,
                    bg = bg,
                    border = border,
                    stageNumText = numTxt,
                    titleText = titleTxt,
                    stars = stars,
                    lockIcon = lockIcon,
                    stateLabel = stateLbl
                });
            }

            SpikeMetaAudioController.BindAllChildButtons(grid4x2Container, MetaUiSfxKind.Tap);
        }

        private void HandleStartStageClicked()
        {
            SpikeMetaDataService svc = Host.DataService;
            if (!SpikeMetaSession.ConfigurePvEMatch(svc, Host.SelectedStageId, out string error))
            {
                SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Error);
                Host.ShowResourceWarning("STAGE LOCKED", error ?? "Complete the previous stage first.");
                return;
            }
            SpikeMetaSession.LoadGameplayScene();
        }

        public override void Refresh()
        {
            SpikeMetaDataService svc = Host.DataService;
            BaseDataRoot baseData = svc.BaseData;
            MatchRulesConfig rules = baseData.matchRules ?? new MatchRulesConfig();
            topHudBar.Refresh(svc);

            List<StageBaseData> stages = baseData.stages ?? new List<StageBaseData>();
            EnsureStageCardsBuilt(stages);

            int totalEarnedStars = 0;
            for (int i = 0; i < stages.Count; i++)
            {
                var p = svc.GetStageProgress(stages[i].id);
                if (p != null) totalEarnedStars += Mathf.Clamp(p.bestStars, 0, 3);
            }
            if (gridProgressSummaryText != null)
            {
                gridProgressSummaryText.text = $"★ {totalEarnedStars} / {stages.Count * 3} STARS";
            }

            if (string.IsNullOrEmpty(Host.SelectedStageId) || baseData.GetStage(Host.SelectedStageId) == null)
            {
                StageBaseData bestUnlocked = stages.Count > 0 ? stages[0] : null;
                for (int i = 0; i < stages.Count; i++)
                {
                    var p = svc.GetStageProgress(stages[i].id);
                    if (p != null && p.unlocked) bestUnlocked = stages[i];
                }
                if (bestUnlocked != null) Host.SelectedStageId = bestUnlocked.id;
            }

            StageBaseData selected = baseData.GetStage(Host.SelectedStageId);
            if (selected == null) return;
            StageProgressData selProg = svc.GetStageProgress(selected.id);
            bool isUnlocked = selProg == null || selProg.unlocked;
            int bestStars = selProg != null ? selProg.bestStars : 0;
            bool diamondClaimed = selProg != null && selProg.threeStarDiamondClaimed;

            arenaBgImage.sprite = SpikeMetaVisualFactory.GetArenaSprite(isUnlocked ? selected.environment : "Gym");

            // Mystery ??? Concealment when Locked vs Full Dossier when Unlocked
            if (!isUnlocked)
            {
                slipStageCodeText.text = $"STAGE {selected.stageNumber:00}  •  LOCKED CIRCUIT";
                slipTitleText.text = "???";
                slipBestStars.SetStars(0);
                difficultyValueText.text = "???";
                difficultyValueText.color = SpikeMetaVisualFactory.TextMuted;
                for (int s = 0; s < difficultySegments.Length; s++)
                {
                    difficultySegments[s].color = new Color(1f, 1f, 1f, 0.10f);
                }

                oppSquareBorder.color = SpikeMetaVisualFactory.HairlineSoft;
                oppSquarePortrait.color = new Color(0.03f, 0.04f, 0.06f, 0.65f);
                oppSquareMysteryMark.gameObject.SetActive(true);
                oppSquareRarityBadge.Label.text = "???";
                oppSquareRarityBadge.Label.color = SpikeMetaVisualFactory.TextMuted;
                oppSquareRarityBadge.Border.color = SpikeMetaVisualFactory.HairlineSoft;
                oppSquareRarityBadge.Background.color = new Color(0.08f, 0.09f, 0.11f, 0.90f);

                oppSymbolicRing.BindSymbolicRatio(0f, SpikeMetaVisualFactory.TextMuted, mysteryLocked: true);
                for (int p = 0; p < oppBtPips.Length; p++) oppBtPips[p].color = new Color(1f, 1f, 1f, 0.10f);

                oppSquareNameText.text = "???";
                oppSquareHeightPosText.text = "???  •  ??? cm";
                oppDetailsButton.interactable = false;
                oppDetailsBtnBg.color = SpikeMetaVisualFactory.DisabledSurface;
                oppDetailsBtnLabel.text = "???";
                oppDetailsBtnLabel.color = SpikeMetaVisualFactory.TextMuted;

                ruleWinConditionText.text = "1 STAR  •  ???";
                ruleWinGoldText.text = "???";
                ruleTwoStarConditionText.text = "2 STARS  •  ???";
                ruleTwoStarExpText.text = "???";
                ruleThreeStarConditionText.text = "3 STARS  •  ???";
                ruleThreeStarDiamondText.text = "???";
                threeStarStatusBadge.gameObject.SetActive(false);

                startMatchButton.interactable = false;
                startMatchBg.color = SpikeMetaVisualFactory.DisabledSurface;
                startMatchBorder.color = SpikeMetaVisualFactory.HairlineSoft;
                startMatchLabel.text = "STAGE LOCKED  •  ???";
                startMatchLabel.color = SpikeMetaVisualFactory.TextMuted;
            }
            else
            {
                slipStageCodeText.text = $"STAGE {selected.stageNumber:00}  •  {selected.environment.ToUpperInvariant()} ARENA";
                slipTitleText.text = selected.title.ToUpperInvariant();
                slipBestStars.SetStars(bestStars);

                int diffTier = selected.stageNumber >= 7 ? 4 : (selected.stageNumber >= 5 ? 3 : (selected.stageNumber >= 3 ? 2 : 1));
                Color diffColor = diffTier >= 4 ? SpikeMetaVisualFactory.Crimson :
                                  diffTier == 3 ? SpikeMetaVisualFactory.Gold :
                                  diffTier == 2 ? SpikeMetaVisualFactory.Cyan :
                                  SpikeMetaVisualFactory.Emerald;
                difficultyValueText.text = selected.difficulty.ToUpperInvariant();
                difficultyValueText.color = diffColor;
                for (int s = 0; s < difficultySegments.Length; s++)
                {
                    difficultySegments[s].color = s < diffTier ? diffColor : new Color(1f, 1f, 1f, 0.12f);
                }

                // Populate 1:1 Square Opponent Card
                Color oppCol = SpikeMetaVisualFactory.ResolveRarityColor(baseData, selected.opponentRarity);
                oppSquareBorder.color = new Color(oppCol.r, oppCol.g, oppCol.b, 0.55f);
                oppSquarePortrait.sprite = SpikeMetaVisualFactory.GetCharacterPoseSprite(selected.opponentSpritePose);
                oppSquarePortrait.color = Color.white;
                oppSquareMysteryMark.gameObject.SetActive(false);
                oppSquareRarityBadge.Bind(baseData, selected.opponentRarity);

                float avgOppStat = (selected.opponentAttack + selected.opponentDefense + selected.opponentSpeed + selected.opponentJump) * 0.25f;
                float symbolicUpgradeRatio = Mathf.Clamp01((avgOppStat - 65f) / 115f);
                oppSymbolicRing.BindSymbolicRatio(Mathf.Max(0.14f, symbolicUpgradeRatio), oppCol, mysteryLocked: false);

                int btTier = Mathf.Clamp((selected.stageNumber - 1) / 2, 0, 5);
                for (int p = 0; p < oppBtPips.Length; p++)
                {
                    oppBtPips[p].color = p < btTier ? oppCol : new Color(1f, 1f, 1f, 0.12f);
                }

                int heightCm = GetDerivedOpponentHeightCm(selected.stageNumber);
                oppSquareNameText.text = selected.opponentName.ToUpperInvariant();
                oppSquareHeightPosText.text = $"WS  •  {heightCm} cm";
                oppDetailsButton.interactable = true;
                oppDetailsBtnBg.color = SpikeMetaVisualFactory.PanelCharcoal;
                oppDetailsBtnLabel.text = "Chi tiết chỉ số ›";
                oppDetailsBtnLabel.color = SpikeMetaVisualFactory.Gold;

                // Dynamic Objectives & Rewards from MatchRulesConfig & StageBaseData
                ruleWinConditionText.text = $"1 STAR  •  WIN MATCH (FIRST TO {rules.targetScore} PTS)";
                ruleWinGoldText.text = $"+{selected.goldReward} GOLD   <color=#8A919B>(EVERY CLEAR)</color>";

                ruleTwoStarConditionText.text = $"2 STARS  •  LOSE <= {rules.twoStarMaxLostPoints} PTS ({rules.targetScore} : {rules.twoStarMaxLostPoints})";
                ruleTwoStarExpText.text = $"+{selected.upgradeExpReward} EXP   <color=#67B7E8>+{selected.accountExpReward} ACC EXP</color>";

                string threeStarRule = rules.threeStarMaxLostPoints <= 0
                    ? $"PERFECT SHUTOUT {rules.targetScore} - 0"
                    : $"LOSE <= {rules.threeStarMaxLostPoints} PTS ({rules.targetScore} : {rules.threeStarMaxLostPoints})";
                ruleThreeStarConditionText.text = $"3 STARS  •  {threeStarRule}";
                ruleThreeStarDiamondText.text = diamondClaimed
                    ? $"<color=#8A919B>+{selected.firstThreeStarDiamonds} DIAMOND (CLAIMED)</color>"
                    : $"+{selected.firstThreeStarDiamonds} DIAMOND   <color=#F0B64C>(FIRST 3★ BONUS)</color>";

                threeStarStatusBadge.gameObject.SetActive(true);
                threeStarStatusText.text = diamondClaimed ? "CLAIMED ✓" : "FIRST CLEAR";
                threeStarStatusText.color = diamondClaimed ? SpikeMetaVisualFactory.Emerald : SpikeMetaVisualFactory.Gold;
                threeStarStatusBorder.color = diamondClaimed ? SpikeMetaVisualFactory.Emerald : SpikeMetaVisualFactory.Gold;
                threeStarStatusBadge.color = diamondClaimed
                    ? new Color(0.10f, 0.34f, 0.24f, 0.32f)
                    : new Color(0.94f, 0.71f, 0.30f, 0.16f);

                startMatchButton.interactable = true;
                startMatchBg.color = SpikeMetaVisualFactory.Gold;
                startMatchBorder.color = SpikeMetaVisualFactory.GoldBright;
                startMatchLabel.text = $"START STAGE {selected.stageNumber:00}";
                startMatchLabel.color = SpikeMetaVisualFactory.TicketInk;
            }

            // Refresh all 8 Stage Tiles in 4x2 Grid
            StageBaseData selectedFull = selected;
            for (int i = 0; i < stageCards.Count && i < stages.Count; i++)
            {
                StageCardRefs card = stageCards[i];
                StageBaseData stageDef = stages[i];
                StageProgressData prog = svc.GetStageProgress(card.stageId);
                bool unlocked = prog == null || prog.unlocked;
                int stars = prog != null ? prog.bestStars : 0;
                bool isSel = string.Equals(card.stageId, selectedFull.id, StringComparison.Ordinal);

                if (card.fx != null) card.fx.SetSelected(isSel);
                card.lockIcon.gameObject.SetActive(!unlocked);
                card.stars.Root.gameObject.SetActive(unlocked);
                if (unlocked) card.stars.SetStars(stars);

                // Conceal unopened stages as ???
                card.titleText.text = unlocked ? stageDef.title.ToUpperInvariant() : "???";
                card.titleText.alignment = unlocked ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
                card.titleText.fontSize = unlocked ? 15 : 26;

                if (isSel)
                {
                    card.bg.color = new Color(0.14f, 0.12f, 0.08f, 0.92f);
                    card.border.color = SpikeMetaVisualFactory.Gold;
                    card.stageNumText.color = SpikeMetaVisualFactory.Gold;
                    card.titleText.color = unlocked ? SpikeMetaVisualFactory.TextPrimary : SpikeMetaVisualFactory.Gold;
                    card.stateLabel.text = unlocked ? stageDef.difficulty.ToUpperInvariant() : "???";
                    card.stateLabel.color = SpikeMetaVisualFactory.Gold;
                }
                else if (!unlocked)
                {
                    card.bg.color = new Color(0.05f, 0.06f, 0.08f, 0.56f);
                    card.border.color = new Color(1f, 1f, 1f, 0.07f);
                    card.stageNumText.color = SpikeMetaVisualFactory.TextMuted;
                    card.titleText.color = new Color(0.54f, 0.58f, 0.65f, 0.78f);
                    card.stateLabel.text = "???";
                    card.stateLabel.color = SpikeMetaVisualFactory.TextMuted;
                }
                else
                {
                    card.bg.color = SpikeMetaVisualFactory.PanelCharcoalDeep;
                    card.border.color = stars == 3 ? SpikeMetaVisualFactory.HairlineGoldSubtle : SpikeMetaVisualFactory.HairlineSoft;
                    card.stageNumText.color = SpikeMetaVisualFactory.TextSecondary;
                    card.titleText.color = SpikeMetaVisualFactory.TextPrimary;
                    card.stateLabel.text = stageDef.difficulty.ToUpperInvariant();
                    card.stateLabel.color = stars == 3 ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.Emerald;
                }
            }
        }
    }

    // =========================================================================
    // SCENE 03 — PvP ARENA (Option B: Broadcast 1v1 Fight-Card + Mobile-Safe
    //            Floodlight Betting Desk at 844x390 & 1920x1080)
    // =========================================================================
    public sealed class PvPArenaView : MetaSceneViewBase
    {
        public override MetaHubSceneId SceneId => MetaHubSceneId.PvPArena;

        private sealed class TugStatRowRefs
        {
            public Text leftValText;
            public Text rightValText;
            public Image p1Fill;
            public Image p2Fill;
        }

        private sealed class WagerPlacardRefs
        {
            public int stake;
            public Button button;
            public NightTicketButtonFX fx;
            public Image bg;
            public Image border;
            public Text tierText;
            public Text stakeValText;
            public Text winPotText;
        }

        private MetaTopHudBar topHudBar;
        private CharacterStageRig p1Rig;
        private CharacterStageRig p2Rig;

        private int currentStake = 5;
        private int selectedRivalIndex = 0;
        private bool rivalSimulatedOffline = false;

        // P1 & P2 Fighter Cards
        private RarityBadgeWidget p1Rarity;
        private Text p1NameText;
        private Text p1OvrText;
        private Text p1StatsText;

        private RarityBadgeWidget p2Rarity;
        private Text p2NameText;
        private Text p2TitleText;
        private Text p2OvrText;
        private Text p2StatsText;
        private Text rivalCounterText;
        private Text rivalAvailToggleText;

        // Center Head-to-Head Tale of the Tape
        private readonly TugStatRowRefs[] tugRows = new TugStatRowRefs[4];

        // Bottom Floodlight Betting Desk
        private Text deskWalletSummaryText;
        private readonly List<WagerPlacardRefs> wagerPlacards = new List<WagerPlacardRefs>();
        private Button startPvpBtn;
        private Image startPvpBg;
        private Image startPvpBorder;
        private Text startPvpHeaderMetaText;
        private Text startPvpLabel;

        protected override void BuildLayout(RectTransform fullBleed, RectTransform safe)
        {
            var stadiumBg = SpikeMetaVisualFactory.CreateImage("StadiumBg", fullBleed, SpikeMetaVisualFactory.GetArenaSprite("Stadium"), new Color(0.72f, 0.75f, 0.82f, 1f));
            SpikeMetaVisualFactory.StretchFull(stadiumBg.rectTransform);

            var darkWash = SpikeMetaVisualFactory.CreateImage("ObsidianWash", fullBleed, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.045f, 0.052f, 0.068f, 0.64f));
            SpikeMetaVisualFactory.StretchFull(darkWash.rectTransform);

            var leftTerritory = SpikeMetaVisualFactory.CreateImage("LeftP1Territory", fullBleed, SpikeMetaVisualFactory.GetTerritoryWashSprite(true), SpikeMetaVisualFactory.TerritoryAmberLeft);
            leftTerritory.rectTransform.anchorMin = new Vector2(0f, 0f);
            leftTerritory.rectTransform.anchorMax = new Vector2(0.46f, 1f);
            leftTerritory.rectTransform.offsetMin = Vector2.zero;
            leftTerritory.rectTransform.offsetMax = Vector2.zero;

            var rightTerritory = SpikeMetaVisualFactory.CreateImage("RightP2Territory", fullBleed, SpikeMetaVisualFactory.GetTerritoryWashSprite(false), SpikeMetaVisualFactory.TerritoryCobaltRight);
            rightTerritory.rectTransform.anchorMin = new Vector2(0.54f, 0f);
            rightTerritory.rectTransform.anchorMax = new Vector2(1f, 1f);
            rightTerritory.rectTransform.offsetMin = Vector2.zero;
            rightTerritory.rectTransform.offsetMax = Vector2.zero;

            var vignette = SpikeMetaVisualFactory.CreateImage("Vignette", fullBleed, SpikeMetaVisualFactory.GetEdgeVignetteSprite(), Color.white);
            SpikeMetaVisualFactory.StretchFull(vignette.rectTransform);

            topHudBar = new MetaTopHudBar(safe, Host, "TONIGHT'S MAIN EVENT  •  PVP ARENA", showBackButton: true, customBackAction: () => Host.NavigateTo(MetaHubSceneId.MainMenu));

            // -----------------------------------------------------------------
            // UPPER 3-COLUMN BROADCAST FIGHT-CARD (0.285 .. 0.915 — zero mobile squash!)
            // -----------------------------------------------------------------
            var fightCardBand = SpikeMetaVisualFactory.CreateFramedPanel(
                "BroadcastFightCardBand",
                safe,
                SpikeMetaVisualFactory.PanelCharcoal,
                SpikeMetaVisualFactory.HairlineStrong,
                out _);
            fightCardBand.rectTransform.anchorMin = new Vector2(0f, 0.285f);
            fightCardBand.rectTransform.anchorMax = new Vector2(1f, 0.915f);
            fightCardBand.rectTransform.offsetMin = Vector2.zero;
            fightCardBand.rectTransform.offsetMax = Vector2.zero;

            var topGoldLine = SpikeMetaVisualFactory.CreateImage("TopGold", fightCardBand.transform, SpikeMetaVisualFactory.GetWhiteSprite(), SpikeMetaVisualFactory.Gold);
            topGoldLine.rectTransform.anchorMin = new Vector2(0f, 1f);
            topGoldLine.rectTransform.anchorMax = new Vector2(1f, 1f);
            topGoldLine.rectTransform.offsetMin = new Vector2(1f, -2.5f);
            topGoldLine.rectTransform.offsetMax = new Vector2(-1f, 0f);

            // Column 1: P1 Challenger (0.00 .. 0.32)
            BuildFighterColumn(
                fightCardBand.transform,
                isLeft: true,
                out p1Rig,
                out p1Rarity,
                out p1NameText,
                out var p1Sub,
                out p1OvrText,
                out p1StatsText);
            p1Sub.text = "YOU  •  CHALLENGER P1";
            p1Sub.color = SpikeMetaVisualFactory.Gold;

            // Column 3: P2 Rival Contender (0.68 .. 1.00)
            BuildFighterColumn(
                fightCardBand.transform,
                isLeft: false,
                out p2Rig,
                out p2Rarity,
                out p2NameText,
                out p2TitleText,
                out p2OvrText,
                out p2StatsText);

            // Column 2: Center HEAD-TO-HEAD TALE OF THE TAPE (0.32 .. 0.68)
            var centerTape = SpikeMetaVisualFactory.CreateFramedPanel(
                "CenterVsStakeConsole",
                fightCardBand.transform,
                new Color(0.055f, 0.063f, 0.080f, 0.86f),
                SpikeMetaVisualFactory.HairlineSoft,
                out _,
                raycastTarget: false);
            centerTape.rectTransform.anchorMin = new Vector2(0.325f, 0.03f);
            centerTape.rectTransform.anchorMax = new Vector2(0.675f, 0.97f);
            centerTape.rectTransform.offsetMin = Vector2.zero;
            centerTape.rectTransform.offsetMax = Vector2.zero;

            var tapeHdr = SpikeMetaVisualFactory.CreateText(
                "TapeHeader",
                centerTape.transform,
                "HEAD-TO-HEAD  •  TALE OF THE TAPE",
                13,
                FontStyle.Bold,
                SpikeMetaVisualFactory.Gold,
                TextAnchor.MiddleCenter);
            tapeHdr.rectTransform.anchorMin = new Vector2(0f, 0.87f);
            tapeHdr.rectTransform.anchorMax = new Vector2(1f, 0.98f);
            tapeHdr.rectTransform.offsetMin = new Vector2(12f, 0f);
            tapeHdr.rectTransform.offsetMax = new Vector2(-12f, 0f);

            string[] statLabels = { "ATTACK", "DEFENSE", "SPEED", "JUMP" };
            for (int i = 0; i < 4; i++)
            {
                float yTop = 0.84f - i * 0.15f;
                tugRows[i] = BuildTugStatRow(centerTape.transform, statLabels[i], yTop - 0.135f, yTop);
            }

            // Rival Stepper + Online Status Controls inside bottom of Center Tape
            var prevRivalBtn = SpikeMetaVisualFactory.CreateStyledButton(
                "PrevRivalBtn",
                centerTape.transform,
                "‹ RIVAL",
                SpikeMetaVisualFactory.PanelCharcoalDeep,
                SpikeMetaVisualFactory.HairlineStrong,
                SpikeMetaVisualFactory.TextPrimary,
                12,
                out var prevBg,
                out _,
                out _);
            prevBg.rectTransform.anchorMin = new Vector2(0.04f, 0.04f);
            prevBg.rectTransform.anchorMax = new Vector2(0.26f, 0.19f);
            prevBg.rectTransform.offsetMin = Vector2.zero;
            prevBg.rectTransform.offsetMax = Vector2.zero;
            NightTicketButtonFX.Attach(prevRivalBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.TextSecondary);
            prevRivalBtn.onClick.AddListener(() => CycleRival(-1));

            rivalCounterText = SpikeMetaVisualFactory.CreateText(
                "ContenderIdx",
                centerTape.transform,
                "CONTENDER 01/04",
                11,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TextSecondary,
                TextAnchor.MiddleCenter);
            rivalCounterText.rectTransform.anchorMin = new Vector2(0.27f, 0.04f);
            rivalCounterText.rectTransform.anchorMax = new Vector2(0.52f, 0.19f);
            rivalCounterText.rectTransform.offsetMin = Vector2.zero;
            rivalCounterText.rectTransform.offsetMax = Vector2.zero;

            var nextRivalBtn = SpikeMetaVisualFactory.CreateStyledButton(
                "NextRivalBtn",
                centerTape.transform,
                "RIVAL ›",
                SpikeMetaVisualFactory.PanelCharcoalDeep,
                SpikeMetaVisualFactory.HairlineStrong,
                SpikeMetaVisualFactory.TextPrimary,
                12,
                out var nextBg,
                out _,
                out _);
            nextBg.rectTransform.anchorMin = new Vector2(0.53f, 0.04f);
            nextBg.rectTransform.anchorMax = new Vector2(0.74f, 0.19f);
            nextBg.rectTransform.offsetMin = Vector2.zero;
            nextBg.rectTransform.offsetMax = Vector2.zero;
            NightTicketButtonFX.Attach(nextRivalBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.TextSecondary);
            nextRivalBtn.onClick.AddListener(() => CycleRival(1));

            var statusToggleBtn = SpikeMetaVisualFactory.CreateStyledButton(
                "RivalStatusBtn",
                centerTape.transform,
                "ONLINE",
                SpikeMetaVisualFactory.PanelCharcoalDeep,
                SpikeMetaVisualFactory.Emerald,
                SpikeMetaVisualFactory.Emerald,
                11,
                out var statusBg,
                out _,
                out rivalAvailToggleText);
            statusBg.rectTransform.anchorMin = new Vector2(0.76f, 0.04f);
            statusBg.rectTransform.anchorMax = new Vector2(0.96f, 0.19f);
            statusBg.rectTransform.offsetMin = Vector2.zero;
            statusBg.rectTransform.offsetMax = Vector2.zero;
            NightTicketButtonFX.Attach(statusToggleBtn, NightButtonEffectKind.CornerReticle, SpikeMetaVisualFactory.Emerald);
            statusToggleBtn.onClick.AddListener(() =>
            {
                rivalSimulatedOffline = !rivalSimulatedOffline;
                Refresh();
            });

            // -----------------------------------------------------------------
            // BOTTOM FLOODLIGHT BETTING DESK (0.01 .. 0.255 — Clean 3-Zone Mobile Layout)
            // -----------------------------------------------------------------
            var bettingDesk = SpikeMetaVisualFactory.CreateFramedPanel(
                "FloodlightBettingDesk",
                safe,
                SpikeMetaVisualFactory.PanelCharcoalDeep,
                SpikeMetaVisualFactory.HairlineStrong,
                out _);
            bettingDesk.rectTransform.anchorMin = new Vector2(0f, 0.01f);
            bettingDesk.rectTransform.anchorMax = new Vector2(1f, 0.255f);
            bettingDesk.rectTransform.offsetMin = Vector2.zero;
            bettingDesk.rectTransform.offsetMax = Vector2.zero;

            // Zone A (0.00 .. 0.28): Desk Title + Wallet Summary + [- / +] Fine Stepper
            var deskKicker = SpikeMetaVisualFactory.CreateText(
                "DeskKicker",
                bettingDesk.transform,
                "SELECT MATCH WAGER (3 – 10 ◆)",
                11,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TextMuted,
                TextAnchor.MiddleLeft);
            deskKicker.rectTransform.anchorMin = new Vector2(0.018f, 0.72f);
            deskKicker.rectTransform.anchorMax = new Vector2(0.28f, 0.92f);
            deskKicker.rectTransform.offsetMin = Vector2.zero;
            deskKicker.rectTransform.offsetMax = Vector2.zero;

            var deskTitle = SpikeMetaVisualFactory.CreateText(
                "DeskTitle",
                bettingDesk.transform,
                "Floodlight Betting Desk",
                24,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TextPrimary,
                TextAnchor.MiddleLeft);
            deskTitle.rectTransform.anchorMin = new Vector2(0.018f, 0.36f);
            deskTitle.rectTransform.anchorMax = new Vector2(0.28f, 0.74f);
            deskTitle.rectTransform.offsetMin = Vector2.zero;
            deskTitle.rectTransform.offsetMax = Vector2.zero;

            deskWalletSummaryText = SpikeMetaVisualFactory.CreateText(
                "WalletTxt",
                bettingDesk.transform,
                "Entry: 5 ◆  •  Wallet: 8 ◆",
                14,
                FontStyle.Bold,
                SpikeMetaVisualFactory.Gold,
                TextAnchor.MiddleLeft);
            deskWalletSummaryText.rectTransform.anchorMin = new Vector2(0.018f, 0.08f);
            deskWalletSummaryText.rectTransform.anchorMax = new Vector2(0.20f, 0.36f);
            deskWalletSummaryText.rectTransform.offsetMin = Vector2.zero;
            deskWalletSummaryText.rectTransform.offsetMax = Vector2.zero;

            // Fine [-1 / +1] buttons for any stake 3..10
            var minusBtn = SpikeMetaVisualFactory.CreateStyledButton("StakeMinus", bettingDesk.transform, "−", SpikeMetaVisualFactory.PanelCharcoal, SpikeMetaVisualFactory.HairlineStrong, Color.white, 18, out var minusBg, out _, out _);
            minusBg.rectTransform.anchorMin = new Vector2(0.205f, 0.12f);
            minusBg.rectTransform.anchorMax = new Vector2(0.238f, 0.38f);
            minusBg.rectTransform.offsetMin = Vector2.zero;
            minusBg.rectTransform.offsetMax = Vector2.zero;
            NightTicketButtonFX.Attach(minusBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.TextSecondary);
            minusBtn.onClick.AddListener(() => SetStake(currentStake - 1));

            var plusBtn = SpikeMetaVisualFactory.CreateStyledButton("StakePlus", bettingDesk.transform, "+", SpikeMetaVisualFactory.PanelCharcoal, SpikeMetaVisualFactory.HairlineStrong, Color.white, 18, out var plusBg, out _, out _);
            plusBg.rectTransform.anchorMin = new Vector2(0.244f, 0.12f);
            plusBg.rectTransform.anchorMax = new Vector2(0.277f, 0.38f);
            plusBg.rectTransform.offsetMin = Vector2.zero;
            plusBg.rectTransform.offsetMax = Vector2.zero;
            NightTicketButtonFX.Attach(plusBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.TextSecondary);
            plusBtn.onClick.AddListener(() => SetStake(currentStake + 1));

            // Zone B (0.29 .. 0.685): 4 Spacious Non-Overlapping Wager Placards (3, 5, 8, 10)
            var placardsHost = SpikeMetaVisualFactory.CreateRect(
                "WagerPlacardsHost",
                bettingDesk.transform,
                new Vector2(0.29f, 0.08f),
                new Vector2(0.685f, 0.92f),
                Vector2.zero,
                Vector2.zero);

            BuildWagerPlacard(placardsHost, 0, 3, "TIER I");
            BuildWagerPlacard(placardsHost, 1, 5, "TIER II");
            BuildWagerPlacard(placardsHost, 2, 8, "ALL-IN");
            BuildWagerPlacard(placardsHost, 3, 10, "HIGH ROLL");

            // Zone C (0.70 .. 0.985): Gold Enter Arena Plaque
            startPvpBtn = SpikeMetaVisualFactory.CreateStyledButton(
                "StartPvPMatchBtn",
                bettingDesk.transform,
                string.Empty,
                SpikeMetaVisualFactory.Gold,
                SpikeMetaVisualFactory.GoldBright,
                SpikeMetaVisualFactory.TicketInk,
                26,
                out startPvpBg,
                out startPvpBorder,
                out var emptyStartLbl);
            emptyStartLbl.gameObject.SetActive(false);

            startPvpBg.rectTransform.anchorMin = new Vector2(0.70f, 0.10f);
            startPvpBg.rectTransform.anchorMax = new Vector2(0.985f, 0.90f);
            startPvpBg.rectTransform.offsetMin = Vector2.zero;
            startPvpBg.rectTransform.offsetMax = Vector2.zero;
            NightTicketButtonFX.Attach(startPvpBtn, NightButtonEffectKind.FoilWave, SpikeMetaVisualFactory.Gold);

            startPvpHeaderMetaText = SpikeMetaVisualFactory.CreateText(
                "PotMeta",
                startPvpBg.transform,
                "STAKE 5 ◆  •  WIN 10 ◆ POT",
                12,
                FontStyle.Bold,
                new Color(0.14f, 0.15f, 0.18f, 0.88f),
                TextAnchor.MiddleLeft);
            startPvpHeaderMetaText.rectTransform.anchorMin = new Vector2(0f, 0.66f);
            startPvpHeaderMetaText.rectTransform.anchorMax = new Vector2(0.82f, 0.94f);
            startPvpHeaderMetaText.rectTransform.offsetMin = new Vector2(20f, 0f);
            startPvpHeaderMetaText.rectTransform.offsetMax = Vector2.zero;

            startPvpLabel = SpikeMetaVisualFactory.CreateText(
                "MainLabel",
                startPvpBg.transform,
                "Enter Arena",
                28,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TicketInk,
                TextAnchor.MiddleLeft);
            startPvpLabel.rectTransform.anchorMin = new Vector2(0f, 0.08f);
            startPvpLabel.rectTransform.anchorMax = new Vector2(0.82f, 0.68f);
            startPvpLabel.rectTransform.offsetMin = new Vector2(20f, 0f);
            startPvpLabel.rectTransform.offsetMax = Vector2.zero;

            var enterDisc = SpikeMetaVisualFactory.CreateImage(
                "ArrowDisc",
                startPvpBg.transform,
                SpikeMetaVisualFactory.GetCircleFillSprite(),
                SpikeMetaVisualFactory.TicketInk);
            enterDisc.rectTransform.anchorMin = new Vector2(1f, 0.5f);
            enterDisc.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            enterDisc.rectTransform.pivot = new Vector2(1f, 0.5f);
            enterDisc.rectTransform.anchoredPosition = new Vector2(-18f, 0f);
            enterDisc.rectTransform.sizeDelta = new Vector2(46f, 46f);
            SpikeMetaVisualFactory.CreateIcon("Play", enterDisc.transform, MetaIconKind.Play, SpikeMetaVisualFactory.Gold, new Vector2(18f, 18f));

            startPvpBtn.onClick.AddListener(HandleStartPvPClicked);
            SpikeMetaAudioController.BindButtonSfx(startPvpBtn, MetaUiSfxKind.Primary);
        }

        private static void BuildFighterColumn(
            Transform bandParent,
            bool isLeft,
            out CharacterStageRig rigOut,
            out RarityBadgeWidget rarityOut,
            out Text nameOut,
            out Text subOut,
            out Text ovrOut,
            out Text statsOut)
        {
            var col = SpikeMetaVisualFactory.CreateRect(
                isLeft ? "P1FighterCol" : "P2FighterCol",
                bandParent,
                new Vector2(isLeft ? 0.01f : 0.685f, 0.03f),
                new Vector2(isLeft ? 0.315f : 0.99f, 0.97f),
                Vector2.zero,
                Vector2.zero);

            rigOut = new CharacterStageRig(
                col,
                isLeft ? "P1Stage" : "P2Stage",
                new Vector2(0.5f, 0f),
                new Vector2(0f, 68f),
                new Vector2(360f, 430f),
                warmLighting: isLeft,
                showCourtTape: false,
                watermarkFontSize: 132);

            var plate = SpikeMetaVisualFactory.CreateFramedPanel(
                isLeft ? "P1IdentityPlate" : "P2IdentityPlate",
                col,
                new Color(0.055f, 0.063f, 0.080f, 0.88f),
                isLeft ? SpikeMetaVisualFactory.HairlineGoldSubtle : new Color(0.40f, 0.72f, 0.91f, 0.36f),
                out _,
                raycastTarget: false);
            plate.rectTransform.anchorMin = new Vector2(0.02f, 0.02f);
            plate.rectTransform.anchorMax = new Vector2(0.98f, 0.31f);
            plate.rectTransform.offsetMin = Vector2.zero;
            plate.rectTransform.offsetMax = Vector2.zero;

            rarityOut = new RarityBadgeWidget(plate.transform, "Rarity", new Vector2(44f, 28f), 14);
            rarityOut.Background.rectTransform.anchorMin = new Vector2(0f, 1f);
            rarityOut.Background.rectTransform.anchorMax = new Vector2(0f, 1f);
            rarityOut.Background.rectTransform.pivot = new Vector2(0f, 1f);
            rarityOut.Background.rectTransform.anchoredPosition = new Vector2(12f, -10f);

            nameOut = SpikeMetaVisualFactory.CreateText("Name", plate.transform, "ATHLETE", 19, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleLeft);
            nameOut.rectTransform.anchorMin = new Vector2(0f, 0.60f);
            nameOut.rectTransform.anchorMax = new Vector2(0.76f, 0.96f);
            nameOut.rectTransform.offsetMin = new Vector2(66f, 0f);
            nameOut.rectTransform.offsetMax = Vector2.zero;

            ovrOut = SpikeMetaVisualFactory.CreateText("Ovr", plate.transform, "OVR 125", 14, FontStyle.Bold, isLeft ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.Cyan, TextAnchor.MiddleRight);
            ovrOut.rectTransform.anchorMin = new Vector2(0.72f, 0.60f);
            ovrOut.rectTransform.anchorMax = new Vector2(1f, 0.96f);
            ovrOut.rectTransform.offsetMin = Vector2.zero;
            ovrOut.rectTransform.offsetMax = new Vector2(-12f, 0f);

            subOut = SpikeMetaVisualFactory.CreateText("Sub", plate.transform, "RIVAL", 11, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.MiddleLeft);
            subOut.rectTransform.anchorMin = new Vector2(0f, 0.36f);
            subOut.rectTransform.anchorMax = new Vector2(1f, 0.60f);
            subOut.rectTransform.offsetMin = new Vector2(66f, 0f);
            subOut.rectTransform.offsetMax = new Vector2(-12f, 0f);

            statsOut = SpikeMetaVisualFactory.CreateText("Stats", plate.transform, "ATK 132   DEF 118   SPD 128   JMP 134", 13, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleLeft);
            statsOut.rectTransform.anchorMin = new Vector2(0f, 0.04f);
            statsOut.rectTransform.anchorMax = new Vector2(1f, 0.36f);
            statsOut.rectTransform.offsetMin = new Vector2(12f, 0f);
            statsOut.rectTransform.offsetMax = new Vector2(-12f, 0f);
        }

        private static TugStatRowRefs BuildTugStatRow(Transform parent, string label, float yMin, float yMax)
        {
            var row = SpikeMetaVisualFactory.CreateRect($"Tug_{label}", parent, new Vector2(0.05f, yMin), new Vector2(0.95f, yMax), Vector2.zero, Vector2.zero);

            var leftVal = SpikeMetaVisualFactory.CreateText("P1Val", row, "120", 14, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.LowerLeft);
            leftVal.rectTransform.anchorMin = new Vector2(0f, 0.42f);
            leftVal.rectTransform.anchorMax = new Vector2(0.30f, 1f);
            leftVal.rectTransform.offsetMin = Vector2.zero;
            leftVal.rectTransform.offsetMax = Vector2.zero;

            var midLbl = SpikeMetaVisualFactory.CreateText("Lbl", row, label, 11, FontStyle.Bold, SpikeMetaVisualFactory.TextMuted, TextAnchor.LowerCenter);
            midLbl.rectTransform.anchorMin = new Vector2(0.30f, 0.42f);
            midLbl.rectTransform.anchorMax = new Vector2(0.70f, 1f);
            midLbl.rectTransform.offsetMin = Vector2.zero;
            midLbl.rectTransform.offsetMax = Vector2.zero;

            var rightVal = SpikeMetaVisualFactory.CreateText("P2Val", row, "120", 14, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.LowerRight);
            rightVal.rectTransform.anchorMin = new Vector2(0.70f, 0.42f);
            rightVal.rectTransform.anchorMax = new Vector2(1f, 1f);
            rightVal.rectTransform.offsetMin = Vector2.zero;
            rightVal.rectTransform.offsetMax = Vector2.zero;

            var track = SpikeMetaVisualFactory.CreateImage("Track", row, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(1f, 1f, 1f, 0.08f));
            track.rectTransform.anchorMin = new Vector2(0f, 0.14f);
            track.rectTransform.anchorMax = new Vector2(1f, 0.34f);
            track.rectTransform.offsetMin = Vector2.zero;
            track.rectTransform.offsetMax = Vector2.zero;

            var p1Bar = SpikeMetaVisualFactory.CreateImage("P1Fill", track.transform, SpikeMetaVisualFactory.GetWhiteSprite(), SpikeMetaVisualFactory.StatBarGray);
            p1Bar.rectTransform.anchorMin = new Vector2(0f, 0f);
            p1Bar.rectTransform.anchorMax = new Vector2(0.49f, 1f);
            p1Bar.rectTransform.offsetMin = Vector2.zero;
            p1Bar.rectTransform.offsetMax = Vector2.zero;

            var p2Bar = SpikeMetaVisualFactory.CreateImage("P2Fill", track.transform, SpikeMetaVisualFactory.GetWhiteSprite(), SpikeMetaVisualFactory.Cyan);
            p2Bar.rectTransform.anchorMin = new Vector2(0.51f, 0f);
            p2Bar.rectTransform.anchorMax = new Vector2(1f, 1f);
            p2Bar.rectTransform.offsetMin = Vector2.zero;
            p2Bar.rectTransform.offsetMax = Vector2.zero;

            return new TugStatRowRefs
            {
                leftValText = leftVal,
                rightValText = rightVal,
                p1Fill = p1Bar,
                p2Fill = p2Bar
            };
        }

        private void BuildWagerPlacard(RectTransform host, int index, int stakeVal, string tierName)
        {
            float xMin = index * 0.25f;
            float xMax = (index + 1) * 0.25f;

            var btn = SpikeMetaVisualFactory.CreateStyledButton(
                $"Chip_{stakeVal}",
                host,
                string.Empty,
                SpikeMetaVisualFactory.PanelCharcoal,
                SpikeMetaVisualFactory.HairlineSoft,
                Color.white,
                14,
                out var bg,
                out var border,
                out var emptyLbl);
            emptyLbl.gameObject.SetActive(false);

            bg.rectTransform.anchorMin = new Vector2(xMin, 0f);
            bg.rectTransform.anchorMax = new Vector2(xMax, 1f);
            bg.rectTransform.offsetMin = new Vector2(4f, 0f);
            bg.rectTransform.offsetMax = new Vector2(-4f, 0f);

            var fx = NightTicketButtonFX.Attach(btn, NightButtonEffectKind.CornerReticle, SpikeMetaVisualFactory.Gold);

            var tierTxt = SpikeMetaVisualFactory.CreateText("Tier", bg.transform, tierName, 11, FontStyle.Bold, SpikeMetaVisualFactory.TextMuted, TextAnchor.MiddleCenter);
            tierTxt.rectTransform.anchorMin = new Vector2(0f, 0.72f);
            tierTxt.rectTransform.anchorMax = new Vector2(1f, 0.96f);
            tierTxt.rectTransform.offsetMin = new Vector2(4f, 0f);
            tierTxt.rectTransform.offsetMax = new Vector2(-4f, 0f);

            // Center Number + Faceted Diamond Icon (zero overlapping text!)
            var valTxt = SpikeMetaVisualFactory.CreateText("StakeVal", bg.transform, stakeVal.ToString(), 26, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleCenter);
            valTxt.rectTransform.anchorMin = new Vector2(0f, 0.30f);
            valTxt.rectTransform.anchorMax = new Vector2(0.72f, 0.74f);
            valTxt.rectTransform.offsetMin = new Vector2(8f, 0f);
            valTxt.rectTransform.offsetMax = Vector2.zero;

            var gem = SpikeMetaVisualFactory.CreateIcon("Gem", bg.transform, MetaIconKind.Diamond, SpikeMetaVisualFactory.Cyan, new Vector2(17f, 17f));
            gem.rectTransform.anchorMin = new Vector2(0.76f, 0.52f);
            gem.rectTransform.anchorMax = new Vector2(0.76f, 0.52f);
            gem.rectTransform.anchoredPosition = Vector2.zero;

            var winTxt = SpikeMetaVisualFactory.CreateText("WinPot", bg.transform, $"Win {stakeVal * 2}", 12, FontStyle.Bold, SpikeMetaVisualFactory.Emerald, TextAnchor.MiddleCenter);
            winTxt.rectTransform.anchorMin = new Vector2(0f, 0.06f);
            winTxt.rectTransform.anchorMax = new Vector2(1f, 0.32f);
            winTxt.rectTransform.offsetMin = new Vector2(4f, 0f);
            winTxt.rectTransform.offsetMax = new Vector2(-4f, 0f);

            int captured = stakeVal;
            btn.onClick.AddListener(() => SetStake(captured));

            wagerPlacards.Add(new WagerPlacardRefs
            {
                stake = stakeVal,
                button = btn,
                fx = fx,
                bg = bg,
                border = border,
                tierText = tierTxt,
                stakeValText = valTxt,
                winPotText = winTxt
            });
        }

        private void CycleRival(int delta)
        {
            var rivals = Host.DataService.BaseData.pvpRivals;
            if (rivals == null || rivals.Count == 0) return;
            selectedRivalIndex = (selectedRivalIndex + delta % rivals.Count + rivals.Count) % rivals.Count;
            Refresh();
        }

        private void SetStake(int stake)
        {
            var rules = Host.DataService.BaseData.matchRules ?? new MatchRulesConfig();
            currentStake = Mathf.Clamp(stake, rules.pvpMinStake, rules.pvpMaxStake);
            Refresh();
        }

        private void HandleStartPvPClicked()
        {
            SpikeMetaDataService svc = Host.DataService;
            if (rivalSimulatedOffline)
            {
                SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Error);
                Host.ShowResourceWarning("OPPONENT UNAVAILABLE", "Selected rival is currently offline. Switch rival or toggle Rival Online status.");
                return;
            }

            var rivals = svc.BaseData.pvpRivals;
            PvpRivalData rival = (rivals != null && rivals.Count > 0)
                ? rivals[Mathf.Clamp(selectedRivalIndex, 0, rivals.Count - 1)]
                : null;

            if (!SpikeMetaSession.TryConfigureAndStakePvPMatch(svc, rival != null ? rival.id : null, currentStake, out string err))
            {
                SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Error);
                Host.ShowResourceWarning(
                    "INSUFFICIENT DIAMONDS",
                    err ?? "Earn Diamonds from 3-Star (11-0) PvE Stage Clears or Account Level Ups!",
                    "GO TO PvE STAGES",
                    () => Host.NavigateTo(MetaHubSceneId.PvEStageSelect));
                return;
            }
            SpikeMetaSession.LoadGameplayScene();
        }

        public override void Refresh()
        {
            SpikeMetaDataService svc = Host.DataService;
            BaseDataRoot baseData = svc.BaseData;
            PlayerSaveData save = svc.PlayerData;
            MatchRulesConfig rules = baseData.matchRules ?? new MatchRulesConfig();

            topHudBar.Refresh(svc);
            currentStake = Mathf.Clamp(currentStake, rules.pvpMinStake, rules.pvpMaxStake);

            // P1 Challenger
            OwnedCharacterData p1Owned = svc.GetEquippedOwnedCharacter();
            CharacterBaseData p1Base = svc.GetEquippedBaseCharacter();
            p1Rig.Bind(p1Base != null ? p1Base.spritePose : "idle", "P1", warmLighting: true, mirrorX: false);
            p1Rarity.Bind(baseData, p1Base != null ? p1Base.rarity : "C");
            p1NameText.text = $"{(p1Base != null ? p1Base.name : "K. TANAKA")}  <color=#8A919B>#{(p1Base != null ? p1Base.jerseyNumber : 7):00}</color>";

            int p1Atk = p1Owned != null ? p1Owned.attack : 100;
            int p1Def = p1Owned != null ? p1Owned.defense : 100;
            int p1Spd = p1Owned != null ? p1Owned.speed : 100;
            int p1Jmp = p1Owned != null ? p1Owned.jump : 100;
            p1OvrText.text = $"OVR {(p1Owned != null ? p1Owned.Overall : 100)}";
            p1StatsText.text = $"ATK {p1Atk}   DEF {p1Def}   SPD {p1Spd}   JMP {p1Jmp}";

            // P2 Rival Contender
            List<PvpRivalData> rivals = baseData.pvpRivals;
            int rivalCount = rivals != null ? rivals.Count : 0;
            int clampedIdx = rivalCount > 0 ? Mathf.Clamp(selectedRivalIndex, 0, rivalCount - 1) : 0;
            PvpRivalData rival = rivalCount > 0 ? rivals[clampedIdx] : null;
            if (rivalCounterText != null)
            {
                rivalCounterText.text = $"CONTENDER {clampedIdx + 1:00}/{Mathf.Max(1, rivalCount):00}";
            }

            int p2Atk = 120, p2Def = 120, p2Spd = 120, p2Jmp = 120;
            if (rival != null)
            {
                CharacterSimStats scaled = rival.GetScaledStats(currentStake, rules.pvpMinStake);
                p2Atk = Mathf.RoundToInt(scaled.attack);
                p2Def = Mathf.RoundToInt(scaled.defense);
                p2Spd = Mathf.RoundToInt(scaled.speed);
                p2Jmp = Mathf.RoundToInt(scaled.jump);

                p2Rig.Bind(rival.spritePose, "P2", warmLighting: false, mirrorX: false);
                p2Rig.CharacterImage.color = rivalSimulatedOffline ? new Color(1f, 1f, 1f, 0.32f) : Color.white;
                p2Rarity.Bind(baseData, rival.rarity);
                p2NameText.text = $"{rival.name}  <color=#8A919B>#{rival.jerseyNumber:00}</color>";
                p2OvrText.text = $"OVR {scaled.Overall}";
                p2TitleText.text = rivalSimulatedOffline
                    ? "<color=#E45858>STATUS: OFFLINE</color>"
                    : $"{rival.title.ToUpperInvariant()}  •  STAKE {currentStake}◆";
                p2StatsText.text = $"ATK {p2Atk}   DEF {p2Def}   SPD {p2Spd}   JMP {p2Jmp}";
            }

            // Update 4 Head-to-Head Tug Bars
            int[] leftStats = { p1Atk, p1Def, p1Spd, p1Jmp };
            int[] rightStats = { p2Atk, p2Def, p2Spd, p2Jmp };
            for (int i = 0; i < 4; i++)
            {
                int lv = leftStats[i];
                int rv = rightStats[i];
                float sum = Mathf.Max(1f, lv + rv);
                float split = Mathf.Clamp(lv / sum, 0.18f, 0.82f);

                tugRows[i].leftValText.text = lv.ToString();
                tugRows[i].leftValText.color = lv >= rv ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.TextPrimary;
                tugRows[i].rightValText.text = rv.ToString();
                tugRows[i].rightValText.color = rv > lv ? SpikeMetaVisualFactory.Cyan : SpikeMetaVisualFactory.TextSecondary;

                tugRows[i].p1Fill.rectTransform.anchorMax = new Vector2(split - 0.008f, 1f);
                tugRows[i].p1Fill.color = lv >= rv ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.StatBarGray;
                tugRows[i].p2Fill.rectTransform.anchorMin = new Vector2(split + 0.008f, 0f);
            }

            rivalAvailToggleText.text = rivalSimulatedOffline ? "OFFLINE" : "ONLINE";
            rivalAvailToggleText.color = rivalSimulatedOffline ? SpikeMetaVisualFactory.Crimson : SpikeMetaVisualFactory.Emerald;

            // Update Betting Desk & Wager Placards
            deskWalletSummaryText.text = $"Entry: <color=#F6F3EC>{currentStake} ◆</color>  •  Wallet: <color=#F0B64C>{save.diamonds} ◆</color>";

            for (int i = 0; i < wagerPlacards.Count; i++)
            {
                var p = wagerPlacards[i];
                bool active = p.stake == currentStake;
                bool affordable = save.diamonds >= p.stake;
                if (p.fx != null) p.fx.SetSelected(active);

                p.bg.color = active
                    ? new Color(0.16f, 0.13f, 0.07f, 0.94f)
                    : (affordable ? SpikeMetaVisualFactory.PanelCharcoal : new Color(0.06f, 0.07f, 0.09f, 0.56f));
                p.border.color = active ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.HairlineSoft;
                p.tierText.color = active ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.TextMuted;
                p.stakeValText.color = affordable ? SpikeMetaVisualFactory.TextPrimary : SpikeMetaVisualFactory.TextMuted;
                p.winPotText.color = affordable ? SpikeMetaVisualFactory.Emerald : SpikeMetaVisualFactory.TextMuted;
            }

            bool hasMinDiamonds = save.diamonds >= rules.pvpMinStake;
            bool canAffordStake = save.diamonds >= currentStake;

            if (rivalSimulatedOffline || rival == null)
            {
                startPvpBtn.interactable = false;
                startPvpBg.color = SpikeMetaVisualFactory.CrimsonDisabledSurface;
                startPvpBorder.color = SpikeMetaVisualFactory.Crimson;
                startPvpHeaderMetaText.text = "MATCHMAKING PAUSED";
                startPvpHeaderMetaText.color = SpikeMetaVisualFactory.TextSecondary;
                startPvpLabel.text = "Rival Offline";
                startPvpLabel.color = Color.white;
            }
            else if (!hasMinDiamonds || !canAffordStake)
            {
                startPvpBtn.interactable = true; // Clicking opens helpful redirect to PvE Stages
                startPvpBg.color = SpikeMetaVisualFactory.CrimsonDisabledSurface;
                startPvpBorder.color = SpikeMetaVisualFactory.Crimson;
                startPvpHeaderMetaText.text = $"HAVE {save.diamonds} ◆  •  NEED {currentStake} ◆";
                startPvpHeaderMetaText.color = SpikeMetaVisualFactory.TextSecondary;
                startPvpLabel.text = "Need Diamonds";
                startPvpLabel.color = Color.white;
            }
            else
            {
                startPvpBtn.interactable = true;
                startPvpBg.color = SpikeMetaVisualFactory.Gold;
                startPvpBorder.color = SpikeMetaVisualFactory.GoldBright;
                startPvpHeaderMetaText.text = $"STAKE {currentStake} ◆  •  WIN {currentStake * 2} ◆ POT";
                startPvpHeaderMetaText.color = new Color(0.14f, 0.15f, 0.18f, 0.88f);
                startPvpLabel.text = "Enter Arena";
                startPvpLabel.color = SpikeMetaVisualFactory.TicketInk;
            }
        }
    }
}

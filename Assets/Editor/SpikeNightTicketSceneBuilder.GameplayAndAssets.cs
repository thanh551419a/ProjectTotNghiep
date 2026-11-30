using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Simulation;
using Spike.Meta;
using Spike.UI.Meta;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static partial class SpikeNightTicketSceneBuilder
{
    // =========================================================================
    // 4. BUILD SHOP & SCOUTING SCENE — v0.2.0 OPEN SPOTLIGHT + 5x2 REVEAL
    //    (Assets/Scenes/ShopScouting.unity)
    // =========================================================================
    private static void BuildShopScoutingScene(GameObject topHudPrefab, GameObject sharedModalsPrefab)
    {
        MetaSceneScaffold sc = CreateMetaSceneScaffold("SCOUTING", isHomeScene: false, vividOpenCourt: true, topHudPrefab, sharedModalsPrefab);
        var presenter = sc.bodyLayer.gameObject.AddComponent<ShopScoutingScenePresenter>();

        // 1) Open Spotlight Athlete Stage (x = 0.39, zero left text wall!)
        SerializedCharacterStageRig featRig = BuildStageRig(sc.fullBleed, "FeaturedShowcaseRig", new Vector2(0.39f, 0.14f), Vector2.zero, new Vector2(620f, 840f), true, 210);

        var prevFeatBtn = SpikeMetaVisualFactory.CreateStyledButton(
            "Btn_PrevFeatured", sc.bodyLayer, "‹",
            SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.HairlineStrong, Color.white, 38,
            out var pfBg, out _, out var pfLbl, pill: true);
        pfLbl.fontSize = 38;
        pfBg.rectTransform.anchorMin = new Vector2(0.18f, 0.54f);
        pfBg.rectTransform.anchorMax = new Vector2(0.18f, 0.54f);
        pfBg.rectTransform.sizeDelta = new Vector2(72f, 72f);

        var nextFeatBtn = SpikeMetaVisualFactory.CreateStyledButton(
            "Btn_NextFeatured", sc.bodyLayer, "›",
            SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.HairlineStrong, Color.white, 38,
            out var nfBg, out _, out var nfLbl, pill: true);
        nfLbl.fontSize = 38;
        nfBg.rectTransform.anchorMin = new Vector2(0.60f, 0.54f);
        nfBg.rectTransform.anchorMax = new Vector2(0.60f, 0.54f);
        nfBg.rectTransform.sizeDelta = new Vector2(72f, 72f);

        // 2) Top-Left (i) Rates/Pool Info Button + 4 Featured Portrait Thumbnails
        var openInfoBtn = SpikeMetaVisualFactory.CreateStyledButton(
            "Btn_OpenScoutInfo", sc.bodyLayer, string.Empty,
            SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.Gold, SpikeMetaVisualFactory.Gold, 26,
            out var infoBg, out _, out _, pill: true);
        infoBg.rectTransform.anchorMin = new Vector2(0f, 1f);
        infoBg.rectTransform.anchorMax = new Vector2(0f, 1f);
        infoBg.rectTransform.pivot = new Vector2(0f, 1f);
        infoBg.rectTransform.anchoredPosition = new Vector2(0f, -10f);
        infoBg.rectTransform.sizeDelta = new Vector2(72f, 72f);
        var infoIcon = SpikeMetaVisualFactory.CreateIcon("InfoIcon", infoBg.transform, MetaIconKind.Info, SpikeMetaVisualFactory.Gold, new Vector2(38f, 38f));
        infoIcon.rectTransform.anchoredPosition = Vector2.zero;

        var thumbs = new FeaturedBannerThumbRefs[4];
        for (int t = 0; t < 4; t++)
        {
            var tBtn = SpikeMetaVisualFactory.CreateStyledButton(
                $"Btn_FeaturedThumb_{t}", sc.bodyLayer, string.Empty,
                SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.HairlineStrong, Color.white, 22,
                out var tBg, out var tBorder, out _);
            tBg.rectTransform.anchorMin = new Vector2(0f, 1f);
            tBg.rectTransform.anchorMax = new Vector2(0f, 1f);
            tBg.rectTransform.pivot = new Vector2(0f, 1f);
            tBg.rectTransform.anchoredPosition = new Vector2(0f, -96f - t * 144f);
            tBg.rectTransform.sizeDelta = new Vector2(228f, 132f);
            tBg.gameObject.AddComponent<RectMask2D>();
            NightTicketButtonFX.Attach(tBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);

            var tPose = SpikeMetaVisualFactory.CreateImage("Pose", tBg.transform, SpikeMetaVisualFactory.GetCharacterPoseSprite("spike"), Color.white);
            tPose.preserveAspect = true;
            tPose.rectTransform.anchorMin = new Vector2(0.56f, 0.04f);
            tPose.rectTransform.anchorMax = new Vector2(0.98f, 0.96f);
            tPose.rectTransform.offsetMin = Vector2.zero;
            tPose.rectTransform.offsetMax = Vector2.zero;

            var tRar = BuildRarityBadge(tBg.transform, "Rar", new Vector2(50f, 40f), 22);
            tRar.background.rectTransform.anchorMin = new Vector2(0f, 1f);
            tRar.background.rectTransform.anchorMax = new Vector2(0f, 1f);
            tRar.background.rectTransform.pivot = new Vector2(0f, 1f);
            tRar.background.rectTransform.anchoredPosition = new Vector2(12f, -12f);

            var tName = SpikeMetaVisualFactory.CreateText("Name", tBg.transform, "ATHLETE", 22, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.LowerLeft, exactSize: true);
            tName.rectTransform.anchorMin = new Vector2(0f, 0f);
            tName.rectTransform.anchorMax = new Vector2(0.74f, 0.48f);
            tName.rectTransform.offsetMin = new Vector2(12f, 12f);
            tName.rectTransform.offsetMax = Vector2.zero;

            tBorder.transform.SetAsLastSibling();
            BindClickInt(tBtn, presenter.OnSelectFeaturedThumbSlot, t);
            SpikeMetaAudioController.BindButtonSfx(tBtn, MetaUiSfxKind.Tap);

            thumbs[t] = new FeaturedBannerThumbRefs
            {
                catalogIndex = t,
                button = tBtn,
                background = tBg,
                border = tBorder,
                poseThumb = tPose,
                rarityBadge = tRar,
                nameText = tName
            };
        }

        // 3) Bottom Single-Row Hero Caption Pill
        var ped = SpikeMetaVisualFactory.CreateFramedPanel("FeaturedHeroCaption", sc.bodyLayer, SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.HairlineGoldSubtle, out _, false, false);
        ped.rectTransform.anchorMin = new Vector2(0.16f, 0f);
        ped.rectTransform.anchorMax = new Vector2(0.64f, 0f);
        ped.rectTransform.offsetMin = new Vector2(0f, 12f);
        ped.rectTransform.offsetMax = new Vector2(0f, 146f);

        var fRar = BuildRarityBadge(ped.transform, "Rarity", new Vector2(68f, 56f), 30);
        fRar.background.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        fRar.background.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        fRar.background.rectTransform.pivot = new Vector2(0f, 0.5f);
        fRar.background.rectTransform.anchoredPosition = new Vector2(20f, 0f);

        var fName = SpikeMetaVisualFactory.CreateText("Name", ped.transform, "RYUJI ACE #01", 34, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.LowerLeft, exactSize: true);
        fName.rectTransform.anchorMin = new Vector2(0f, 0.52f);
        fName.rectTransform.anchorMax = new Vector2(0.62f, 0.94f);
        fName.rectTransform.offsetMin = new Vector2(104f, 0f);
        fName.rectTransform.offsetMax = new Vector2(-12f, 0f);

        var fStatus = SpikeMetaVisualFactory.CreateText("Status", ped.transform, "WS  ·  188 CM  ·  NEW", 24, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.LowerRight, exactSize: true);
        fStatus.rectTransform.anchorMin = new Vector2(0.55f, 0.52f);
        fStatus.rectTransform.anchorMax = new Vector2(1f, 0.94f);
        fStatus.rectTransform.offsetMin = Vector2.zero;
        fStatus.rectTransform.offsetMax = new Vector2(-22f, 0f);

        var fStatsLine = SpikeMetaVisualFactory.CreateText("StatsSummary", ped.transform, "ATK 110   DEF 90   SPD 100   JMP 110", 24, FontStyle.Bold, SpikeMetaVisualFactory.TextMuted, TextAnchor.UpperLeft, exactSize: true);
        fStatsLine.rectTransform.anchorMin = new Vector2(0f, 0.08f);
        fStatsLine.rectTransform.anchorMax = new Vector2(1f, 0.48f);
        fStatsLine.rectTransform.offsetMin = new Vector2(104f, 0f);
        fStatsLine.rectTransform.offsetMax = new Vector2(-22f, 0f);

        // 4) Right Compact Recruitment Dock (Stone Bag Shortcut + Scout x1 & Scout x10)
        var rightDock = SpikeMetaVisualFactory.CreateFramedPanel("RightScoutDock", sc.bodyLayer, SpikeMetaVisualFactory.PanelModal96, SpikeMetaVisualFactory.HairlineGoldSubtle, out _, false, false);
        rightDock.rectTransform.anchorMin = new Vector2(0.66f, 0f);
        rightDock.rectTransform.anchorMax = new Vector2(1f, 0f);
        rightDock.rectTransform.offsetMin = new Vector2(0f, 12f);
        rightDock.rectTransform.offsetMax = new Vector2(0f, 340f);

        var bannerHdr = SpikeMetaVisualFactory.CreateText("BannerTitle", rightDock.transform, "SCOUT PLAYERS", 34, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleLeft, exactSize: true);
        bannerHdr.rectTransform.anchorMin = new Vector2(0f, 1f);
        bannerHdr.rectTransform.anchorMax = new Vector2(1f, 1f);
        bannerHdr.rectTransform.offsetMin = new Vector2(24f, -64f);
        bannerHdr.rectTransform.offsetMax = new Vector2(-24f, -16f);

        var vaultBtn = SpikeMetaVisualFactory.CreateStyledButton(
            "Btn_OpenStoneVault", rightDock.transform, "BAG  ·  0 STONES (3→1) ›",
            SpikeMetaVisualFactory.PanelCharcoal, SpikeMetaVisualFactory.Cyan, SpikeMetaVisualFactory.Cyan, 24,
            out var vBg, out _, out var vaultCntLbl);
        vaultCntLbl.fontSize = 24;
        vBg.rectTransform.anchorMin = new Vector2(0f, 1f);
        vBg.rectTransform.anchorMax = new Vector2(1f, 1f);
        vBg.rectTransform.offsetMin = new Vector2(22f, -138f);
        vBg.rectTransform.offsetMax = new Vector2(-22f, -76f);

        var s1Btn = SpikeMetaVisualFactory.CreateStyledButton(
            "Btn_ScoutOne", rightDock.transform, "×1   1 ◆",
            SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.Gold, SpikeMetaVisualFactory.TextPrimary, 32,
            out var s1Bg, out _, out var s1Lbl);
        s1Lbl.fontSize = 32;
        s1Bg.rectTransform.anchorMin = new Vector2(0f, 0f);
        s1Bg.rectTransform.anchorMax = new Vector2(0.46f, 0f);
        s1Bg.rectTransform.offsetMin = new Vector2(22f, 22f);
        s1Bg.rectTransform.offsetMax = new Vector2(-8f, 152f);
        NightTicketButtonFX.Attach(s1Btn, NightButtonEffectKind.CornerReticle, SpikeMetaVisualFactory.Gold);

        var s10Btn = SpikeMetaVisualFactory.CreateStyledButton(
            "Btn_ScoutTen", rightDock.transform, "×10   10 ◆",
            SpikeMetaVisualFactory.Gold, SpikeMetaVisualFactory.GoldBright, SpikeMetaVisualFactory.TicketInk, 34,
            out var s10Bg, out _, out var s10Lbl);
        s10Lbl.fontSize = 34;
        s10Bg.rectTransform.anchorMin = new Vector2(0.46f, 0f);
        s10Bg.rectTransform.anchorMax = new Vector2(1f, 0f);
        s10Bg.rectTransform.offsetMin = new Vector2(8f, 22f);
        s10Bg.rectTransform.offsetMax = new Vector2(-22f, 152f);
        NightTicketButtonFX.Attach(s10Btn, NightButtonEffectKind.FoilWave, SpikeMetaVisualFactory.Gold);

        // 5) Rates & Pool Info Modal (#modal-scout-info, opened by (i))
        var infoModalRoot = SpikeMetaVisualFactory.CreateStretchRect("Modal_Scout_Info", sc.modalsLayer);
        SpikeMetaVisualFactory.StretchFull(SpikeMetaVisualFactory.CreateImage("Dim", infoModalRoot, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.02f, 0.03f, 0.05f, 0.88f), true).rectTransform);
        var infoCard = SpikeMetaVisualFactory.CreateFramedPanel("ScoutInfoCard", infoModalRoot, SpikeMetaVisualFactory.PanelModal96, SpikeMetaVisualFactory.Gold, out _);
        infoCard.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        infoCard.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        infoCard.rectTransform.sizeDelta = new Vector2(1180f, 780f);
        var infoAnim = MetaModalEntranceAnimator.Attach(infoCard.rectTransform, Vector2.zero);

        var tabOddsBtn = SpikeMetaVisualFactory.CreateStyledButton("Btn_TabOdds", infoCard.transform, "RATES (13)", SpikeMetaVisualFactory.Gold, SpikeMetaVisualFactory.GoldBright, SpikeMetaVisualFactory.TicketInk, 26, out var tabOddsBg, out _, out _);
        tabOddsBg.rectTransform.anchorMin = new Vector2(0f, 1f);
        tabOddsBg.rectTransform.anchorMax = new Vector2(0f, 1f);
        tabOddsBg.rectTransform.pivot = new Vector2(0f, 1f);
        tabOddsBg.rectTransform.anchoredPosition = new Vector2(28f, -20f);
        tabOddsBg.rectTransform.sizeDelta = new Vector2(260f, 60f);

        var tabPoolBtn = SpikeMetaVisualFactory.CreateStyledButton("Btn_TabPool", infoCard.transform, "POOL (18)", SpikeMetaVisualFactory.PanelCharcoal, SpikeMetaVisualFactory.HairlineStrong, SpikeMetaVisualFactory.TextPrimary, 26, out var tabPoolBg, out _, out _);
        tabPoolBg.rectTransform.anchorMin = new Vector2(0f, 1f);
        tabPoolBg.rectTransform.anchorMax = new Vector2(0f, 1f);
        tabPoolBg.rectTransform.pivot = new Vector2(0f, 1f);
        tabPoolBg.rectTransform.anchoredPosition = new Vector2(302f, -20f);
        tabPoolBg.rectTransform.sizeDelta = new Vector2(260f, 60f);

        var closeInfoBtn = SpikeMetaVisualFactory.CreateStyledButton("Btn_CloseScoutInfo", infoCard.transform, "✕", SpikeMetaVisualFactory.PanelCharcoal, SpikeMetaVisualFactory.HairlineStrong, Color.white, 26, out var ciBg, out _, out _, pill: true);
        ciBg.rectTransform.anchorMin = new Vector2(1f, 1f);
        ciBg.rectTransform.anchorMax = new Vector2(1f, 1f);
        ciBg.rectTransform.pivot = new Vector2(1f, 1f);
        ciBg.rectTransform.anchoredPosition = new Vector2(-24f, -18f);
        ciBg.rectTransform.sizeDelta = new Vector2(60f, 60f);

        var oddsPane = SpikeMetaVisualFactory.CreateStretchRect("OddsPane", infoCard.transform, 32f, 28f, 32f, 96f);
        var oddsRows = new ScoutingOddsRowRefs[13];
        for (int i = 0; i < 13; i++)
        {
            int col = i / 7;
            int row = i % 7;
            float x0 = col * 0.51f;
            float x1 = col == 0 ? 0.49f : 1.0f;
            float top = -row * 90f;
            var r = SpikeMetaVisualFactory.CreateRect($"OddsRow_{i}", oddsPane, new Vector2(x0, 1f), new Vector2(x1, 1f), new Vector2(0f, top - 76f), new Vector2(0f, top));
            var rLbl = SpikeMetaVisualFactory.CreateText("Rarity", r, "S", 28, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.UpperLeft, exactSize: true);
            rLbl.rectTransform.anchorMin = new Vector2(0f, 0.36f);
            rLbl.rectTransform.anchorMax = new Vector2(0.50f, 1f);
            rLbl.rectTransform.offsetMin = Vector2.zero;
            rLbl.rectTransform.offsetMax = Vector2.zero;

            var wLbl = SpikeMetaVisualFactory.CreateText("Weight", r, "2.0%", 28, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.UpperRight, exactSize: true);
            wLbl.rectTransform.anchorMin = new Vector2(0.50f, 0.36f);
            wLbl.rectTransform.anchorMax = new Vector2(1f, 1f);
            wLbl.rectTransform.offsetMin = Vector2.zero;
            wLbl.rectTransform.offsetMax = Vector2.zero;

            var trk = SpikeMetaVisualFactory.CreateImage("Track", r, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(1f, 1f, 1f, 0.12f));
            trk.rectTransform.anchorMin = new Vector2(0f, 0f);
            trk.rectTransform.anchorMax = new Vector2(1f, 0f);
            trk.rectTransform.offsetMin = new Vector2(0f, 6f);
            trk.rectTransform.offsetMax = new Vector2(0f, 18f);
            var fl = SpikeMetaVisualFactory.CreateImage("Fill", trk.transform, SpikeMetaVisualFactory.GetWhiteSprite(), SpikeMetaVisualFactory.Gold);
            fl.rectTransform.anchorMin = Vector2.zero;
            fl.rectTransform.anchorMax = new Vector2(0.25f, 1f);
            fl.rectTransform.offsetMin = Vector2.zero;
            fl.rectTransform.offsetMax = Vector2.zero;

            oddsRows[i] = new ScoutingOddsRowRefs { root = r.gameObject, rarityLabel = rLbl, weightLabel = wLbl, weightFill = fl };
        }

        var poolPane = SpikeMetaVisualFactory.CreateStretchRect("PoolPane", infoCard.transform, 28f, 24f, 28f, 96f);
        var poolCards = new ScoutingPoolCardRefs[18];
        for (int i = 0; i < 18; i++)
        {
            int col = i % 3;
            int row = i / 3;
            float x0 = col / 3f;
            float x1 = (col + 1) / 3f;
            float top = -row * 106f;
            var cell = SpikeMetaVisualFactory.CreateRect($"PoolCell_{i}", poolPane, new Vector2(x0, 1f), new Vector2(x1, 1f), new Vector2(6f, top - 96f), new Vector2(-6f, top));
            var cBtn = SpikeMetaVisualFactory.CreateStyledButton($"Btn_Pool_{i}", cell, string.Empty, SpikeMetaVisualFactory.PanelCharcoal, SpikeMetaVisualFactory.HairlineSoft, Color.white, 24, out var cBg, out var cBorder, out _);
            SpikeMetaVisualFactory.StretchFull(cBg.rectTransform);
            var cRar = BuildRarityBadge(cBg.transform, "Rar", new Vector2(54f, 42f), 24);
            cRar.background.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            cRar.background.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            cRar.background.rectTransform.pivot = new Vector2(0f, 0.5f);
            cRar.background.rectTransform.anchoredPosition = new Vector2(14f, 0f);

            var cName = SpikeMetaVisualFactory.CreateText("Name", cBg.transform, "ATHLETE", 24, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.LowerLeft, exactSize: true);
            cName.rectTransform.anchorMin = new Vector2(0f, 0.48f);
            cName.rectTransform.anchorMax = new Vector2(1f, 0.94f);
            cName.rectTransform.offsetMin = new Vector2(82f, 0f);
            cName.rectTransform.offsetMax = new Vector2(-12f, 0f);

            var cSt = SpikeMetaVisualFactory.CreateText("Status", cBg.transform, "WS · OWNED", 22, FontStyle.Bold, SpikeMetaVisualFactory.Emerald, TextAnchor.UpperLeft, exactSize: true);
            cSt.rectTransform.anchorMin = new Vector2(0f, 0.08f);
            cSt.rectTransform.anchorMax = new Vector2(1f, 0.48f);
            cSt.rectTransform.offsetMin = new Vector2(82f, 0f);
            cSt.rectTransform.offsetMax = new Vector2(-12f, 0f);

            BindClickInt(cBtn, presenter.OnSelectPoolAthleteIndex, i);
            SpikeMetaAudioController.BindButtonSfx(cBtn, MetaUiSfxKind.Tap);
            poolCards[i] = new ScoutingPoolCardRefs { button = cBtn, background = cBg, border = cBorder, rarityBadge = cRar, nameText = cName, statusText = cSt };
        }
        poolPane.gameObject.SetActive(false);
        infoModalRoot.gameObject.SetActive(false);

        // 6) Single Pull Result Modal
        var singleRoot = SpikeMetaVisualFactory.CreateStretchRect("Overlay_RecruitmentResult", sc.modalsLayer);
        SpikeMetaVisualFactory.StretchFull(SpikeMetaVisualFactory.CreateImage("Dim", singleRoot, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.02f, 0.03f, 0.05f, 0.90f), true).rectTransform);
        var sCard = SpikeMetaVisualFactory.CreateFramedPanel("SinglePullCard", singleRoot, SpikeMetaVisualFactory.PanelModal96, SpikeMetaVisualFactory.Gold, out _);
        sCard.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        sCard.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        sCard.rectTransform.sizeDelta = new Vector2(760f, 640f);
        var singleAnim = MetaModalEntranceAnimator.Attach(sCard.rectTransform, Vector2.zero);

        var sPose = SpikeMetaVisualFactory.CreateImage("Pose", sCard.transform, SpikeMetaVisualFactory.GetCharacterPoseSprite("idle"), Color.white);
        sPose.preserveAspect = true;
        sPose.rectTransform.anchorMin = new Vector2(0.5f, 0.57f);
        sPose.rectTransform.anchorMax = new Vector2(0.5f, 0.57f);
        sPose.rectTransform.sizeDelta = new Vector2(320f, 340f);

        var sRar = BuildRarityBadge(sCard.transform, "Rar", new Vector2(72f, 56f), 30);
        sRar.background.rectTransform.anchorMin = new Vector2(0f, 1f);
        sRar.background.rectTransform.anchorMax = new Vector2(0f, 1f);
        sRar.background.rectTransform.pivot = new Vector2(0f, 1f);
        sRar.background.rectTransform.anchoredPosition = new Vector2(30f, -26f);

        var sTitle = SpikeMetaVisualFactory.CreateText("Title", sCard.transform, "ATHLETE · WS", 36, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleCenter, exactSize: true);
        sTitle.rectTransform.anchorMin = new Vector2(0f, 0f);
        sTitle.rectTransform.anchorMax = new Vector2(1f, 0f);
        sTitle.rectTransform.offsetMin = new Vector2(28f, 168f);
        sTitle.rectTransform.offsetMax = new Vector2(-28f, 224f);

        var sOut = SpikeMetaVisualFactory.CreateText("Outcome", sCard.transform, "★ NEW PLAYER UNLOCKED", 26, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleCenter, exactSize: true);
        sOut.rectTransform.anchorMin = new Vector2(0f, 0f);
        sOut.rectTransform.anchorMax = new Vector2(1f, 0f);
        sOut.rectTransform.offsetMin = new Vector2(28f, 114f);
        sOut.rectTransform.offsetMax = new Vector2(-28f, 166f);

        var sClose = SpikeMetaVisualFactory.CreateStyledButton("Btn_CloseSingle", sCard.transform, "DONE", SpikeMetaVisualFactory.PanelCharcoal, SpikeMetaVisualFactory.HairlineStrong, Color.white, 28, out var scBg, out _, out _);
        scBg.rectTransform.anchorMin = new Vector2(0f, 0f);
        scBg.rectTransform.anchorMax = new Vector2(0f, 0f);
        scBg.rectTransform.pivot = new Vector2(0f, 0f);
        scBg.rectTransform.anchoredPosition = new Vector2(36f, 26f);
        scBg.rectTransform.sizeDelta = new Vector2(310f, 72f);

        var sAgain = SpikeMetaVisualFactory.CreateStyledButton("Btn_ScoutAgain1", sCard.transform, "×1 AGAIN (1 ◆)", SpikeMetaVisualFactory.Gold, SpikeMetaVisualFactory.GoldBright, SpikeMetaVisualFactory.TicketInk, 28, out var saBg, out _, out _);
        saBg.rectTransform.anchorMin = new Vector2(1f, 0f);
        saBg.rectTransform.anchorMax = new Vector2(1f, 0f);
        saBg.rectTransform.pivot = new Vector2(1f, 0f);
        saBg.rectTransform.anchoredPosition = new Vector2(-36f, 26f);
        saBg.rectTransform.sizeDelta = new Vector2(340f, 72f);
        singleRoot.gameObject.SetActive(false);

        // 7) 10x Pull Uniform 5x2 Reveal Modal (Fixed uniform cards, zero glued/clipped names!)
        var tenRoot = SpikeMetaVisualFactory.CreateStretchRect("Overlay_TenPullReveal", sc.modalsLayer);
        SpikeMetaVisualFactory.StretchFull(SpikeMetaVisualFactory.CreateImage("Dim", tenRoot, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.02f, 0.03f, 0.05f, 0.92f), true).rectTransform);
        var tCard = SpikeMetaVisualFactory.CreateFramedPanel("TenPullCard", tenRoot, SpikeMetaVisualFactory.PanelModal96, SpikeMetaVisualFactory.Gold, out _);
        tCard.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        tCard.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        tCard.rectTransform.sizeDelta = new Vector2(1580f, 840f);
        var tenAnim = MetaModalEntranceAnimator.Attach(tCard.rectTransform, Vector2.zero);

        var tHdr = SpikeMetaVisualFactory.CreateText("Header", tCard.transform, "10× SCOUT RESULTS", 38, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleLeft, exactSize: true);
        tHdr.rectTransform.anchorMin = new Vector2(0f, 1f);
        tHdr.rectTransform.anchorMax = new Vector2(0.55f, 1f);
        tHdr.rectTransform.offsetMin = new Vector2(36f, -72f);
        tHdr.rectTransform.offsetMax = new Vector2(0f, -18f);

        var tSum = SpikeMetaVisualFactory.CreateText("Summary", tCard.transform, "NEW 0  ·  STONES +10", 26, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleRight, exactSize: true);
        tSum.rectTransform.anchorMin = new Vector2(0.45f, 1f);
        tSum.rectTransform.anchorMax = new Vector2(1f, 1f);
        tSum.rectTransform.offsetMin = Vector2.zero;
        tSum.rectTransform.offsetMax = new Vector2(-36f, -18f);
        tSum.rectTransform.offsetMin = new Vector2(0f, -72f);

        var tGrid = SpikeMetaVisualFactory.CreateRect("Grid5x2", tCard.transform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(32f, 118f), new Vector2(-32f, -84f));
        var tCards = new TenPullCardRefs[10];
        for (int i = 0; i < 10; i++)
        {
            int col = i % 5;
            int row = i / 5;
            float x0 = col * 0.2f;
            float x1 = (col + 1) * 0.2f;
            float y1 = row == 0 ? 1f : 0.484f;
            float y0 = row == 0 ? 0.516f : 0f;

            var item = SpikeMetaVisualFactory.CreateFramedPanel($"PullCard_{i}", tGrid, SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.HairlineStrong, out var iborder, false, false);
            item.rectTransform.anchorMin = new Vector2(x0, y0);
            item.rectTransform.anchorMax = new Vector2(x1, y1);
            item.rectTransform.offsetMin = new Vector2(7f, 6f);
            item.rectTransform.offsetMax = new Vector2(-7f, -6f);

            var ipose = SpikeMetaVisualFactory.CreateImage("Pose", item.transform, SpikeMetaVisualFactory.GetCharacterPoseSprite("idle"), Color.white);
            ipose.preserveAspect = true;
            ipose.rectTransform.anchorMin = new Vector2(0.14f, 0.23f);
            ipose.rectTransform.anchorMax = new Vector2(0.86f, 0.80f);
            ipose.rectTransform.offsetMin = Vector2.zero;
            ipose.rectTransform.offsetMax = Vector2.zero;

            var irar = BuildRarityBadge(item.transform, "Rar", new Vector2(54f, 42f), 24);
            irar.background.rectTransform.anchorMin = new Vector2(0f, 1f);
            irar.background.rectTransform.anchorMax = new Vector2(0f, 1f);
            irar.background.rectTransform.pivot = new Vector2(0f, 1f);
            irar.background.rectTransform.anchoredPosition = new Vector2(12f, -12f);

            var outPill = SpikeMetaVisualFactory.CreateFramedPanel("OutcomePill", item.transform, new Color(0.08f, 0.20f, 0.28f, 0.95f), SpikeMetaVisualFactory.Cyan, out var outPillBorder, pill: true, raycastTarget: false);
            outPill.rectTransform.anchorMin = new Vector2(1f, 1f);
            outPill.rectTransform.anchorMax = new Vector2(1f, 1f);
            outPill.rectTransform.pivot = new Vector2(1f, 1f);
            outPill.rectTransform.anchoredPosition = new Vector2(-12f, -14f);
            outPill.rectTransform.sizeDelta = new Vector2(88f, 38f);
            var iout = SpikeMetaVisualFactory.CreateText("Tag", outPill.transform, "NEW", 21, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleCenter, exactSize: true);
            SpikeMetaVisualFactory.StretchFull(iout.rectTransform, 4f);

            var divLine = SpikeMetaVisualFactory.CreateImage("Divider", item.transform, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(1f, 1f, 1f, 0.12f));
            divLine.rectTransform.anchorMin = new Vector2(0.08f, 0.21f);
            divLine.rectTransform.anchorMax = new Vector2(0.92f, 0.21f);
            divLine.rectTransform.sizeDelta = new Vector2(0f, 1.5f);

            var iname = SpikeMetaVisualFactory.CreateText("Name", item.transform, "ATHLETE", 24, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleCenter, exactSize: true);
            iname.resizeTextForBestFit = true;
            iname.resizeTextMinSize = 18;
            iname.resizeTextMaxSize = 24;
            iname.rectTransform.anchorMin = new Vector2(0f, 0.02f);
            iname.rectTransform.anchorMax = new Vector2(1f, 0.20f);
            iname.rectTransform.offsetMin = new Vector2(10f, 2f);
            iname.rectTransform.offsetMax = new Vector2(-10f, 0f);

            iborder.transform.SetAsLastSibling();
            tCards[i] = new TenPullCardRefs
            {
                root = item.gameObject,
                background = item,
                border = iborder,
                poseImage = ipose,
                rarityBadge = irar,
                outcomePillBg = outPill,
                outcomePillBorder = outPillBorder,
                outcomeTagText = iout,
                nameText = iname
            };
        }

        var tClose = SpikeMetaVisualFactory.CreateStyledButton("Btn_CloseTen", tCard.transform, "DONE", SpikeMetaVisualFactory.PanelCharcoal, SpikeMetaVisualFactory.HairlineStrong, Color.white, 28, out var tcBg, out _, out _);
        tcBg.rectTransform.anchorMin = new Vector2(0.5f, 0f);
        tcBg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        tcBg.rectTransform.pivot = new Vector2(1f, 0f);
        tcBg.rectTransform.anchoredPosition = new Vector2(-16f, 22f);
        tcBg.rectTransform.sizeDelta = new Vector2(300f, 72f);

        var tAgain = SpikeMetaVisualFactory.CreateStyledButton("Btn_ScoutAgain10", tCard.transform, "×10 AGAIN (10 ◆)", SpikeMetaVisualFactory.Gold, SpikeMetaVisualFactory.GoldBright, SpikeMetaVisualFactory.TicketInk, 28, out var taBg, out _, out _);
        taBg.rectTransform.anchorMin = new Vector2(0.5f, 0f);
        taBg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        taBg.rectTransform.pivot = new Vector2(0f, 0f);
        taBg.rectTransform.anchoredPosition = new Vector2(16f, 22f);
        taBg.rectTransform.sizeDelta = new Vector2(340f, 72f);
        tenRoot.gameObject.SetActive(false);

        presenter.AssignEditorReferences(
            sc.router, sc.arenaBackdrop, featRig,
            prevFeatBtn, nextFeatBtn, openInfoBtn, thumbs,
            fRar, fName, fStatus, fStatsLine,
            vaultBtn, vaultCntLbl, s1Btn, s1Lbl, s10Btn, s10Lbl,
            infoModalRoot, infoAnim, closeInfoBtn,
            tabOddsBtn, tabOddsBg, tabPoolBtn, tabPoolBg, oddsPane.gameObject, poolPane.gameObject, oddsRows, poolCards,
            singleRoot, singleAnim, sPose, sRar, sTitle, sOut, sClose, sAgain,
            tenRoot, tenAnim, tCards, tSum, tClose, tAgain);

        BindClick(openInfoBtn, presenter.OnClickOpenInfoModal);
        BindClick(closeInfoBtn, presenter.OnClickCloseInfoModal, MetaUiSfxKind.Back);
        BindClick(tabOddsBtn, presenter.OnClickTabOdds);
        BindClick(tabPoolBtn, presenter.OnClickTabPool);
        BindClick(prevFeatBtn, presenter.OnClickPrevFeatured);
        BindClick(nextFeatBtn, presenter.OnClickNextFeatured);
        BindClick(vaultBtn, presenter.OnClickOpenStoneVault);
        BindClick(s1Btn, presenter.OnClickScoutOne, MetaUiSfxKind.Primary);
        BindClick(s10Btn, presenter.OnClickScoutTen, MetaUiSfxKind.Primary);
        BindClick(sClose, presenter.OnClickCloseSingleResult, MetaUiSfxKind.Back);
        BindClick(sAgain, presenter.OnClickScoutAgainOne, MetaUiSfxKind.Primary);
        BindClick(tClose, presenter.OnClickCloseTenResult, MetaUiSfxKind.Back);
        BindClick(tAgain, presenter.OnClickScoutAgainTen, MetaUiSfxKind.Primary);

        presenter.Refresh();
        EditorSceneManager.SaveScene(sc.scene, ShopScoutingScenePath);
    }

    // =========================================================================
    // 5A. BUILD PLAYER MANAGEMENT SCENE — v0.2.0 4-COLUMN OWNED CARD GRID
    //     (Assets/Scenes/PlayerManagement.unity)
    // =========================================================================
    private static void BuildPlayerManagementScene(GameObject topHudPrefab, GameObject sharedModalsPrefab)
    {
        MetaSceneScaffold sc = CreateMetaSceneScaffold("PLAYERS", isHomeScene: false, vividOpenCourt: false, topHudPrefab, sharedModalsPrefab);
        var presenter = sc.bodyLayer.gameObject.AddComponent<PlayerManagementScenePresenter>();

        // Sub-Header Strip: [N OWNED] pill + hint left | [Scout New ›] right
        var subStrip = SpikeMetaVisualFactory.CreateRect("RosterHeaderStrip", sc.bodyLayer, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -68f), new Vector2(0f, -4f));

        var ownedPill = SpikeMetaVisualFactory.CreateFramedPanel("OwnedCountPill", subStrip, new Color(0.18f, 0.14f, 0.06f, 0.94f), SpikeMetaVisualFactory.Gold, out _, pill: true, raycastTarget: false);
        ownedPill.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        ownedPill.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        ownedPill.rectTransform.pivot = new Vector2(0f, 0.5f);
        ownedPill.rectTransform.anchoredPosition = Vector2.zero;
        ownedPill.rectTransform.sizeDelta = new Vector2(196f, 54f);
        var ownedBadgeTxt = SpikeMetaVisualFactory.CreateText("Txt", ownedPill.transform, "2 OWNED", 25, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleCenter, exactSize: true);
        SpikeMetaVisualFactory.StretchFull(ownedBadgeTxt.rectTransform, 8f);

        var hintTxt = SpikeMetaVisualFactory.CreateText("Hint", subStrip, "Tap a player to upgrade", 26, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.MiddleLeft, exactSize: true);
        hintTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
        hintTxt.rectTransform.anchorMax = new Vector2(0.70f, 1f);
        hintTxt.rectTransform.offsetMin = new Vector2(214f, 0f);
        hintTxt.rectTransform.offsetMax = Vector2.zero;

        var scoutBtn = SpikeMetaVisualFactory.CreateStyledButton(
            "Btn_ScoutNew", subStrip, "Scout New ›",
            new Color(0.16f, 0.13f, 0.06f, 0.94f), SpikeMetaVisualFactory.Gold, SpikeMetaVisualFactory.Gold, 26,
            out var scBtnBg, out _, out var scBtnLbl, pill: true);
        scBtnLbl.fontSize = 26;
        scBtnBg.rectTransform.anchorMin = new Vector2(1f, 0.5f);
        scBtnBg.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        scBtnBg.rectTransform.pivot = new Vector2(1f, 0.5f);
        scBtnBg.rectTransform.anchoredPosition = Vector2.zero;
        scBtnBg.rectTransform.sizeDelta = new Vector2(236f, 56f);

        // Scrollable 4-Column Owned Card Grid (full-width stretch — NEVER shrink-to-fit!)
        var scrollGo = new GameObject("OwnedRosterScrollGrid", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
        scrollGo.transform.SetParent(sc.bodyLayer, false);
        var scrollRt = scrollGo.GetComponent<RectTransform>();
        scrollRt.anchorMin = Vector2.zero;
        scrollRt.anchorMax = Vector2.one;
        scrollRt.offsetMin = new Vector2(0f, 8f);
        scrollRt.offsetMax = new Vector2(0f, -78f);
        scrollGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f);

        var contentRt = SpikeMetaVisualFactory.CreateRect("Content", scrollRt, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -640f), Vector2.zero);
        contentRt.pivot = new Vector2(0.5f, 1f);

        var scroll = scrollGo.GetComponent<ScrollRect>();
        scroll.viewport = scrollRt;
        scroll.content = contentRt;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 36f;

        var cards = new RosterDeckCardRefs[18];
        for (int i = 0; i < 18; i++)
        {
            int col = i % PlayerManagementScenePresenter.ColumnsPerRow;
            int row = i / PlayerManagementScenePresenter.ColumnsPerRow;
            float x0 = col * 0.25f;
            float x1 = (col + 1) * 0.25f;
            float top = -row * PlayerManagementScenePresenter.CardRowPitch;
            float bot = top - (PlayerManagementScenePresenter.CardRowPitch - 14f);

            var cell = SpikeMetaVisualFactory.CreateRect($"CardCell_{i:00}", contentRt, new Vector2(x0, 1f), new Vector2(x1, 1f), new Vector2(7f, bot), new Vector2(-7f, top));
            var cBtn = SpikeMetaVisualFactory.CreateStyledButton(
                $"Btn_OwnedCard_{i:00}", cell, string.Empty,
                SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.HairlineStrong, Color.white, 24,
                out var cBg, out var cBorder, out _);
            SpikeMetaVisualFactory.StretchFull(cBg.rectTransform);
            NightTicketButtonFX.Attach(cBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);

            // Top-Left Rarity Badge
            var cRar = BuildRarityBadge(cBg.transform, "Rar", new Vector2(56f, 46f), 26);
            cRar.background.rectTransform.anchorMin = new Vector2(0f, 1f);
            cRar.background.rectTransform.anchorMax = new Vector2(0f, 1f);
            cRar.background.rectTransform.pivot = new Vector2(0f, 1f);
            cRar.background.rectTransform.anchoredPosition = new Vector2(14f, -14f);

            // Top-Right Pill: ★ ACTIVE | BT +n | WS/MB/Se
            var rPill = SpikeMetaVisualFactory.CreateFramedPanel("RightPill", cBg.transform, new Color(1f, 1f, 1f, 0.08f), SpikeMetaVisualFactory.HairlineStrong, out var rPillBorder, pill: true, raycastTarget: false);
            rPill.rectTransform.anchorMin = new Vector2(1f, 1f);
            rPill.rectTransform.anchorMax = new Vector2(1f, 1f);
            rPill.rectTransform.pivot = new Vector2(1f, 1f);
            rPill.rectTransform.anchoredPosition = new Vector2(-14f, -16f);
            rPill.rectTransform.sizeDelta = new Vector2(144f, 40f);
            var rPillTxt = SpikeMetaVisualFactory.CreateText("Txt", rPill.transform, "WS", 21, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.MiddleCenter, exactSize: true);
            SpikeMetaVisualFactory.StretchFull(rPillTxt.rectTransform, 6f);

            // Center Full-Body Sprite (bounded y: 0.31..0.80 so it never clips footer!)
            var thumb = SpikeMetaVisualFactory.CreateImage("PoseThumb", cBg.transform, SpikeMetaVisualFactory.GetCharacterPoseSprite("idle"), Color.white);
            thumb.preserveAspect = true;
            thumb.rectTransform.anchorMin = new Vector2(0.16f, 0.31f);
            thumb.rectTransform.anchorMax = new Vector2(0.84f, 0.80f);
            thumb.rectTransform.offsetMin = Vector2.zero;
            thumb.rectTransform.offsetMax = Vector2.zero;

            // Crisp Full-Width Divider
            var div = SpikeMetaVisualFactory.CreateImage("Divider", cBg.transform, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(1f, 1f, 1f, 0.12f));
            div.rectTransform.anchorMin = new Vector2(0.06f, 0.28f);
            div.rectTransform.anchorMax = new Vector2(0.94f, 0.28f);
            div.rectTransform.sizeDelta = new Vector2(0f, 1.5f);

            // Athlete Name
            var cName = SpikeMetaVisualFactory.CreateText("Name", cBg.transform, "K. TANAKA", 28, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.LowerLeft, exactSize: true);
            cName.rectTransform.anchorMin = new Vector2(0f, 0.14f);
            cName.rectTransform.anchorMax = new Vector2(1f, 0.27f);
            cName.rectTransform.offsetMin = new Vector2(16f, 0f);
            cName.rectTransform.offsetMax = new Vector2(-16f, 0f);

            // Separated Footer Row: Left "WS · LV.1" | Right "OVR 100" (ZERO gluing!)
            var cSub = SpikeMetaVisualFactory.CreateText("ClassLv", cBg.transform, "WS · LV.1", 23, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.MiddleLeft, exactSize: true);
            cSub.rectTransform.anchorMin = new Vector2(0f, 0.02f);
            cSub.rectTransform.anchorMax = new Vector2(0.56f, 0.14f);
            cSub.rectTransform.offsetMin = new Vector2(16f, 4f);
            cSub.rectTransform.offsetMax = Vector2.zero;

            var cOvr = SpikeMetaVisualFactory.CreateText("OvrVal", cBg.transform, "OVR 100", 24, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleRight, exactSize: true);
            cOvr.rectTransform.anchorMin = new Vector2(0.54f, 0.02f);
            cOvr.rectTransform.anchorMax = new Vector2(1f, 0.14f);
            cOvr.rectTransform.offsetMin = Vector2.zero;
            cOvr.rectTransform.offsetMax = new Vector2(-16f, 4f);

            cBorder.transform.SetAsLastSibling();
            BindClickInt(cBtn, presenter.OnSelectOwnedAthleteIndex, i);
            SpikeMetaAudioController.BindButtonSfx(cBtn, MetaUiSfxKind.Tap);

            cards[i] = new RosterDeckCardRefs
            {
                button = cBtn,
                background = cBg,
                border = cBorder,
                poseThumb = thumb,
                rarityBadge = cRar,
                rightPillBg = rPill,
                rightPillBorder = rPillBorder,
                rightPillText = rPillTxt,
                nameText = cName,
                subTagText = cSub,
                ovrText = cOvr
            };
        }

        presenter.AssignEditorReferences(sc.router, sc.arenaBackdrop, ownedBadgeTxt, scoutBtn, contentRt, cards);
        BindClick(scoutBtn, presenter.OnClickOpenScoutNew);

        presenter.Refresh();
        EditorSceneManager.SaveScene(sc.scene, PlayerManagementScenePath);
    }

    // =========================================================================
    // 5B. BUILD PLAYER UPGRADE SCENE — v0.2.0 50/50 SHOWCASE + STAT UPGRADE
    //     (Assets/Scenes/PlayerUpgrade.unity)
    // =========================================================================
    private static void BuildPlayerUpgradeScene(GameObject topHudPrefab, GameObject sharedModalsPrefab)
    {
        MetaSceneScaffold sc = CreateMetaSceneScaffold("UPGRADE", isHomeScene: false, vividOpenCourt: true, topHudPrefab, sharedModalsPrefab, customBackLabel: "PLAYERS");
        var presenter = sc.bodyLayer.gameObject.AddComponent<PlayerUpgradeScenePresenter>();

        // Left 46% Open Character Showcase
        SerializedCharacterStageRig rig = BuildStageRig(sc.fullBleed, "UpgradeAthleteStageRig", new Vector2(0.24f, 0.15f), Vector2.zero, new Vector2(580f, 780f), true, 196);

        var prevBtn = SpikeMetaVisualFactory.CreateStyledButton(
            "Btn_PrevOwned", sc.bodyLayer, "‹",
            SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.HairlineStrong, Color.white, 36,
            out var prBg, out _, out var prLbl, pill: true);
        prLbl.fontSize = 36;
        prBg.rectTransform.anchorMin = new Vector2(0.02f, 0.50f);
        prBg.rectTransform.anchorMax = new Vector2(0.02f, 0.50f);
        prBg.rectTransform.sizeDelta = new Vector2(68f, 68f);

        var nextBtn = SpikeMetaVisualFactory.CreateStyledButton(
            "Btn_NextOwned", sc.bodyLayer, "›",
            SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.HairlineStrong, Color.white, 36,
            out var nxBg, out _, out var nxLbl, pill: true);
        nxLbl.fontSize = 36;
        nxBg.rectTransform.anchorMin = new Vector2(0.44f, 0.50f);
        nxBg.rectTransform.anchorMax = new Vector2(0.44f, 0.50f);
        nxBg.rectTransform.sizeDelta = new Vector2(68f, 68f);

        // Top-Left Identity Plaque
        var bioPlaque = SpikeMetaVisualFactory.CreateFramedPanel("BioHeaderPlaque", sc.bodyLayer, SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.HairlineGoldSubtle, out _, false, false);
        bioPlaque.rectTransform.anchorMin = new Vector2(0f, 1f);
        bioPlaque.rectTransform.anchorMax = new Vector2(0.46f, 1f);
        bioPlaque.rectTransform.offsetMin = new Vector2(0f, -124f);
        bioPlaque.rectTransform.offsetMax = new Vector2(0f, -8f);

        var bioRar = BuildRarityBadge(bioPlaque.transform, "BioRarity", new Vector2(66f, 54f), 30);
        bioRar.background.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        bioRar.background.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        bioRar.background.rectTransform.pivot = new Vector2(0f, 0.5f);
        bioRar.background.rectTransform.anchoredPosition = new Vector2(18f, 0f);

        var bioName = SpikeMetaVisualFactory.CreateText("BioName", bioPlaque.transform, "K. TANAKA", 36, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.LowerLeft, exactSize: true);
        bioName.rectTransform.anchorMin = new Vector2(0f, 0.50f);
        bioName.rectTransform.anchorMax = new Vector2(0.74f, 0.94f);
        bioName.rectTransform.offsetMin = new Vector2(98f, 0f);
        bioName.rectTransform.offsetMax = Vector2.zero;

        var bioOvr = SpikeMetaVisualFactory.CreateText("BioOvr", bioPlaque.transform, "OVR 100", 30, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.LowerRight, exactSize: true);
        bioOvr.rectTransform.anchorMin = new Vector2(0.68f, 0.50f);
        bioOvr.rectTransform.anchorMax = new Vector2(1f, 0.94f);
        bioOvr.rectTransform.offsetMin = Vector2.zero;
        bioOvr.rectTransform.offsetMax = new Vector2(-20f, 0f);

        var bioRole = SpikeMetaVisualFactory.CreateText("BioRole", bioPlaque.transform, "WS  ·  #07  ·  182 CM  ·  LV.01", 24, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.UpperLeft, exactSize: true);
        bioRole.rectTransform.anchorMin = new Vector2(0f, 0.08f);
        bioRole.rectTransform.anchorMax = new Vector2(1f, 0.50f);
        bioRole.rectTransform.offsetMin = new Vector2(98f, 0f);
        bioRole.rectTransform.offsetMax = new Vector2(-20f, 0f);

        // Bottom-Left Equip CTA
        var eqBtn = SpikeMetaVisualFactory.CreateStyledButton(
            "Btn_Equip", sc.bodyLayer, "★  ACTIVE ON COURT",
            SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.Emerald, SpikeMetaVisualFactory.Emerald, 28,
            out var eqBg, out var eqBorder, out var eqLbl);
        eqLbl.fontSize = 28;
        eqBg.rectTransform.anchorMin = new Vector2(0.05f, 0f);
        eqBg.rectTransform.anchorMax = new Vector2(0.41f, 0f);
        eqBg.rectTransform.offsetMin = new Vector2(0f, 14f);
        eqBg.rectTransform.offsetMax = new Vector2(0f, 98f);
        NightTicketButtonFX.Attach(eqBtn, NightButtonEffectKind.CornerReticle, SpikeMetaVisualFactory.Emerald);

        // Right 52% Stat Upgrade & Breakthrough Console
        var rightCard = SpikeMetaVisualFactory.CreateFramedPanel("RightUpgradeConsole", sc.bodyLayer, SpikeMetaVisualFactory.PanelModal96, SpikeMetaVisualFactory.HairlineStrong, out _, false, false);
        rightCard.rectTransform.anchorMin = new Vector2(0.48f, 0f);
        rightCard.rectTransform.anchorMax = new Vector2(1f, 1f);
        rightCard.rectTransform.offsetMin = new Vector2(0f, 10f);
        rightCard.rectTransform.offsetMax = new Vector2(0f, -8f);

        var poolRing = BuildPoolRing(rightCard.transform, "UpgradePoolRing", 78f, false);
        poolRing.root.anchorMin = new Vector2(0f, 1f);
        poolRing.root.anchorMax = new Vector2(0f, 1f);
        poolRing.root.pivot = new Vector2(0f, 1f);
        poolRing.root.anchoredPosition = new Vector2(22f, -14f);

        var poolRemTxt = SpikeMetaVisualFactory.CreateText("PoolRemaining", rightCard.transform, "POOL 110 / 110", 28, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.LowerLeft, exactSize: true);
        poolRemTxt.rectTransform.anchorMin = new Vector2(0f, 1f);
        poolRemTxt.rectTransform.anchorMax = new Vector2(0.76f, 1f);
        poolRemTxt.rectTransform.offsetMin = new Vector2(114f, -54f);
        poolRemTxt.rectTransform.offsetMax = new Vector2(0f, -14f);

        var costTxt = SpikeMetaVisualFactory.CreateText("CostPreview", rightCard.transform, "+10  ·  150G + 65 EXP", 24, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.UpperLeft, exactSize: true);
        costTxt.rectTransform.anchorMin = new Vector2(0f, 1f);
        costTxt.rectTransform.anchorMax = new Vector2(0.76f, 1f);
        costTxt.rectTransform.offsetMin = new Vector2(114f, -92f);
        costTxt.rectTransform.offsetMax = new Vector2(0f, -54f);

        var rstBtn = SpikeMetaVisualFactory.CreateStyledButton("Btn_ResetSteps", rightCard.transform, "RESET", SpikeMetaVisualFactory.PanelCharcoal, SpikeMetaVisualFactory.HairlineStrong, SpikeMetaVisualFactory.TextSecondary, 24, out var rstBg, out _, out var rstLbl);
        rstLbl.fontSize = 24;
        rstBg.rectTransform.anchorMin = new Vector2(1f, 1f);
        rstBg.rectTransform.anchorMax = new Vector2(1f, 1f);
        rstBg.rectTransform.pivot = new Vector2(1f, 1f);
        rstBg.rectTransform.anchoredPosition = new Vector2(-22f, -24f);
        rstBg.rectTransform.sizeDelta = new Vector2(128f, 54f);

        // 4 Spacious Stat Stepper Rows
        var statsArea = SpikeMetaVisualFactory.CreateRect("StatStepperArea", rightCard.transform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(24f, 224f), new Vector2(-24f, -108f));
        string[] statNames = { "ATK", "DEF", "SPD", "JMP" };
        var sRows = new SerializedStatBarRow[4];
        for (int s = 0; s < 4; s++)
        {
            sRows[s] = BuildStatBarRow(statsArea, statNames[s], -s * 78f, 66f, includeSteppers: true);
            BindClickInt(sRows[s].minusStepBtn, presenter.OnClickMinusStatStep, s);
            BindClickInt(sRows[s].plusStepBtn, presenter.OnClickPlusStatStep, s);
            SpikeMetaAudioController.BindButtonSfx(sRows[s].minusStepBtn, MetaUiSfxKind.Tap);
            SpikeMetaAudioController.BindButtonSfx(sRows[s].plusStepBtn, MetaUiSfxKind.Tap);
        }

        // Primary Upgrade CTA
        var upgBtn = SpikeMetaVisualFactory.CreateStyledButton(
            "Btn_CommitUpgrade", rightCard.transform, "UPGRADE",
            SpikeMetaVisualFactory.Gold, SpikeMetaVisualFactory.GoldBright, SpikeMetaVisualFactory.TicketInk, 32,
            out var upgBg, out _, out var upgLbl);
        upgLbl.fontSize = 32;
        upgBg.rectTransform.anchorMin = new Vector2(0f, 0f);
        upgBg.rectTransform.anchorMax = new Vector2(1f, 0f);
        upgBg.rectTransform.offsetMin = new Vector2(24f, 128f);
        upgBg.rectTransform.offsetMax = new Vector2(-24f, 206f);
        NightTicketButtonFX.Attach(upgBtn, NightButtonEffectKind.FoilWave, SpikeMetaVisualFactory.Gold);

        // Bottom Breakthrough Strip
        var btBox = SpikeMetaVisualFactory.CreateFramedPanel("BreakthroughStrip", rightCard.transform, SpikeMetaVisualFactory.PanelCharcoal, SpikeMetaVisualFactory.HairlineSoft, out _, false, false);
        btBox.rectTransform.anchorMin = new Vector2(0f, 0f);
        btBox.rectTransform.anchorMax = new Vector2(1f, 0f);
        btBox.rectTransform.offsetMin = new Vector2(24f, 16f);
        btBox.rectTransform.offsetMax = new Vector2(-24f, 114f);

        var vaultBtn = SpikeMetaVisualFactory.CreateStyledButton(
            "Btn_OpenVaultFromUpgrade", btBox.transform, "WS - C  ×0 ›",
            SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.Cyan, SpikeMetaVisualFactory.TextPrimary, 23,
            out var vltBg, out _, out var stonePillTxt, pill: true);
        stonePillTxt.fontSize = 23;
        vltBg.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        vltBg.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        vltBg.rectTransform.pivot = new Vector2(0f, 0.5f);
        vltBg.rectTransform.anchoredPosition = new Vector2(14f, 0f);
        vltBg.rectTransform.sizeDelta = new Vector2(214f, 58f);

        var btTierTxt = SpikeMetaVisualFactory.CreateText("BtTierSummary", btBox.transform, "BT +0/5", 22, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.LowerCenter, exactSize: true);
        btTierTxt.rectTransform.anchorMin = new Vector2(0f, 0.52f);
        btTierTxt.rectTransform.anchorMax = new Vector2(0f, 0.94f);
        btTierTxt.rectTransform.offsetMin = new Vector2(240f, 0f);
        btTierTxt.rectTransform.offsetMax = new Vector2(404f, 0f);

        var pips = new Image[5];
        for (int p = 0; p < 5; p++)
        {
            var pip = SpikeMetaVisualFactory.CreateImage($"Pip_{p}", btBox.transform, SpikeMetaVisualFactory.GetCircleFillSprite(), new Color(1f, 1f, 1f, 0.14f));
            pip.rectTransform.anchorMin = new Vector2(0f, 0f);
            pip.rectTransform.anchorMax = new Vector2(0f, 0f);
            pip.rectTransform.pivot = new Vector2(0f, 0f);
            pip.rectTransform.anchoredPosition = new Vector2(252f + p * 28f, 16f);
            pip.rectTransform.sizeDelta = new Vector2(20f, 20f);
            pips[p] = pip;
        }

        var btBtn = SpikeMetaVisualFactory.CreateStyledButton(
            "Btn_Breakthrough", btBox.transform, "BREAKTHROUGH +1",
            SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.Gold, SpikeMetaVisualFactory.Gold, 25,
            out var btBg, out _, out var btLbl);
        btLbl.fontSize = 25;
        btBg.rectTransform.anchorMin = new Vector2(1f, 0.5f);
        btBg.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        btBg.rectTransform.pivot = new Vector2(1f, 0.5f);
        btBg.rectTransform.anchoredPosition = new Vector2(-14f, 0f);
        btBg.rectTransform.sizeDelta = new Vector2(292f, 66f);
        NightTicketButtonFX.Attach(btBtn, NightButtonEffectKind.AuraPulse, SpikeMetaVisualFactory.Gold);

        // Breakthrough Bonus Modal
        var btModalRoot = SpikeMetaVisualFactory.CreateStretchRect("Overlay_BreakthroughBonus", sc.modalsLayer);
        SpikeMetaVisualFactory.StretchFull(SpikeMetaVisualFactory.CreateImage("Dim", btModalRoot, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.02f, 0.03f, 0.05f, 0.88f), true).rectTransform);
        var btMCard = SpikeMetaVisualFactory.CreateFramedPanel("BtBonusCard", btModalRoot, SpikeMetaVisualFactory.PanelModal96, SpikeMetaVisualFactory.Gold, out _);
        btMCard.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        btMCard.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        btMCard.rectTransform.sizeDelta = new Vector2(680f, 420f);
        var btMAnim = MetaModalEntranceAnimator.Attach(btMCard.rectTransform, Vector2.zero);

        var btMTitle = SpikeMetaVisualFactory.CreateText("Title", btMCard.transform, "BREAKTHROUGH +1!", 36, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleCenter, exactSize: true);
        btMTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
        btMTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
        btMTitle.rectTransform.offsetMin = new Vector2(24f, -84f);
        btMTitle.rectTransform.offsetMax = new Vector2(-24f, -20f);

        var btMStats = SpikeMetaVisualFactory.CreateText("Stats", btMCard.transform, "+STATS", 28, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, wrap: true, exactSize: true);
        btMStats.lineSpacing = 1.35f;
        btMStats.rectTransform.anchorMin = new Vector2(0f, 0.28f);
        btMStats.rectTransform.anchorMax = new Vector2(1f, 0.78f);
        btMStats.rectTransform.offsetMin = new Vector2(28f, 0f);
        btMStats.rectTransform.offsetMax = new Vector2(-28f, 0f);

        var btMClose = SpikeMetaVisualFactory.CreateStyledButton("Btn_CloseBtModal", btMCard.transform, "DONE", SpikeMetaVisualFactory.Gold, SpikeMetaVisualFactory.GoldBright, SpikeMetaVisualFactory.TicketInk, 28, out var btmcBg, out _, out _);
        btmcBg.rectTransform.anchorMin = new Vector2(0.5f, 0f);
        btmcBg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        btmcBg.rectTransform.pivot = new Vector2(0.5f, 0f);
        btmcBg.rectTransform.anchoredPosition = new Vector2(0f, 26f);
        btmcBg.rectTransform.sizeDelta = new Vector2(280f, 68f);
        btModalRoot.gameObject.SetActive(false);

        presenter.AssignEditorReferences(
            sc.router, sc.arenaBackdrop, rig,
            prevBtn, nextBtn,
            bioRar, bioName, bioRole, bioOvr,
            eqBtn, eqBg, eqBorder, eqLbl,
            poolRing, poolRemTxt, costTxt, rstBtn, sRows, upgBtn, upgBg, upgLbl,
            vaultBtn, stonePillTxt, pips, btTierTxt, btBtn, btBg, btLbl,
            btModalRoot, btMAnim, btMTitle, btMStats, btMClose);

        BindClick(prevBtn, presenter.OnClickPrevOwnedAthlete);
        BindClick(nextBtn, presenter.OnClickNextOwnedAthlete);
        BindClick(eqBtn, presenter.OnClickEquipSelected, MetaUiSfxKind.Primary);
        BindClick(rstBtn, presenter.OnClickResetPendingSteps, MetaUiSfxKind.Back);
        BindClick(upgBtn, presenter.OnClickCommitUpgrade, MetaUiSfxKind.Primary);
        BindClick(vaultBtn, presenter.OnClickOpenStoneVault);
        BindClick(btBtn, presenter.OnClickBreakthrough, MetaUiSfxKind.Primary);
        BindClick(btMClose, presenter.OnClickCloseBreakthroughModal, MetaUiSfxKind.Primary);

        presenter.Refresh();
        EditorSceneManager.SaveScene(sc.scene, PlayerUpgradeScenePath);
    }

    // =========================================================================
    // 6. BUILD INVENTORY & STONE VAULT SCENE — v0.2.0 3-SOCKET CRYSTAL ALCHEMY
    //    (Assets/Scenes/InventoryVault.unity)
    // =========================================================================
    private static void BuildInventoryVaultScene(GameObject topHudPrefab, GameObject sharedModalsPrefab)
    {
        MetaSceneScaffold sc = CreateMetaSceneScaffold("BAG", isHomeScene: false, vividOpenCourt: false, topHudPrefab, sharedModalsPrefab);
        var presenter = sc.bodyLayer.gameObject.AddComponent<InventoryVaultScenePresenter>();

        // Top Filter & Summary Bar
        var filterBar = SpikeMetaVisualFactory.CreateRect("FilterStrip", sc.bodyLayer, new Vector2(0f, 1f), new Vector2(0.57f, 1f), new Vector2(0f, -60f), new Vector2(0f, -4f));
        string[] filterNames = { "ALL (13)", "OWNED", "3→1 READY" };
        var fBtns = new Button[3];
        var fBgs = new Image[3];
        for (int f = 0; f < 3; f++)
        {
            fBtns[f] = SpikeMetaVisualFactory.CreateStyledButton(
                $"Btn_Filter_{f}", filterBar, filterNames[f],
                SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.HairlineStrong, SpikeMetaVisualFactory.TextPrimary, 24,
                out fBgs[f], out _, out var fLbl, pill: true);
            fLbl.fontSize = 24;
            fBgs[f].rectTransform.anchorMin = new Vector2(0f, 0f);
            fBgs[f].rectTransform.anchorMax = new Vector2(0f, 1f);
            fBgs[f].rectTransform.pivot = new Vector2(0f, 0.5f);
            fBgs[f].rectTransform.offsetMin = new Vector2(f * 196f, 0f);
            fBgs[f].rectTransform.offsetMax = new Vector2(f * 196f + 184f, 0f);
            BindClickInt(fBtns[f], presenter.OnSelectFilterMode, f);
            SpikeMetaAudioController.BindButtonSfx(fBtns[f], MetaUiSfxKind.Tap);
        }

        var sumTxt = SpikeMetaVisualFactory.CreateText("VaultSummary", filterBar, "STONES 0", 25, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.MiddleRight, exactSize: true);
        sumTxt.rectTransform.anchorMin = new Vector2(0.55f, 0f);
        sumTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
        sumTxt.rectTransform.offsetMin = Vector2.zero;
        sumTxt.rectTransform.offsetMax = new Vector2(-6f, 0f);

        // Left 3 Categorized Crystal Lanes (Lane 1: S..A- [0..3], Lane 2: B+..C+ [4..7], Lane 3: C..D- [8..12])
        var leftVault = SpikeMetaVisualFactory.CreateFramedPanel("LeftCategorizedVault", sc.bodyLayer, SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.HairlineStrong, out _, false, false);
        leftVault.rectTransform.anchorMin = new Vector2(0f, 0f);
        leftVault.rectTransform.anchorMax = new Vector2(0.57f, 1f);
        leftVault.rectTransform.offsetMin = new Vector2(0f, 8f);
        leftVault.rectTransform.offsetMax = new Vector2(-8f, -70f);

        var slots = new StoneVaultSlotRefs[13];

        // Lane 1: S, A+, A, A- (indices 0..3 -> 4 cards across)
        CreateCategoryHeader(leftVault.transform, "ELITE  (S – A-)", -12f, SpikeMetaVisualFactory.Gold);
        for (int k = 0; k < 4; k++)
        {
            slots[k] = BuildStoneSlotCard(leftVault.transform, k, k / 4f, (k + 1) / 4f, -48f, -238f, presenter);
        }

        // Lane 2: B+, B, B-, C+ (indices 4..7 -> 4 cards across)
        CreateCategoryHeader(leftVault.transform, "PRO  (B+ – C+)", -254f, SpikeMetaVisualFactory.Cyan);
        for (int k = 0; k < 4; k++)
        {
            int idx = 4 + k;
            slots[idx] = BuildStoneSlotCard(leftVault.transform, idx, k / 4f, (k + 1) / 4f, -290f, -480f, presenter);
        }

        // Lane 3: C, C-, D+, D, D- (indices 8..12 -> 5 cards across)
        CreateCategoryHeader(leftVault.transform, "CORE  (C – D-)", -496f, SpikeMetaVisualFactory.Emerald);
        for (int k = 0; k < 5; k++)
        {
            int idx = 8 + k;
            slots[idx] = BuildStoneSlotCard(leftVault.transform, idx, k / 5f, (k + 1) / 5f, -532f, -722f, presenter);
        }

        // Right Visual 3-Socket Crystal Alchemy Stage
        var rightBench = SpikeMetaVisualFactory.CreateFramedPanel("RightStoneFusionWorkbench", sc.bodyLayer, SpikeMetaVisualFactory.PanelModal96, SpikeMetaVisualFactory.Gold, out _, false, false);
        rightBench.rectTransform.anchorMin = new Vector2(0.58f, 0f);
        rightBench.rectTransform.anchorMax = new Vector2(1f, 1f);
        rightBench.rectTransform.offsetMin = new Vector2(6f, 8f);
        rightBench.rectTransform.offsetMax = new Vector2(0f, -8f);

        var inspRar = BuildRarityBadge(rightBench.transform, "InspectorRarity", new Vector2(64f, 52f), 28);
        inspRar.background.rectTransform.anchorMin = new Vector2(0f, 1f);
        inspRar.background.rectTransform.anchorMax = new Vector2(0f, 1f);
        inspRar.background.rectTransform.pivot = new Vector2(0f, 1f);
        inspRar.background.rectTransform.anchoredPosition = new Vector2(22f, -18f);

        var inspTitle = SpikeMetaVisualFactory.CreateText("InspectorTitle", rightBench.transform, "WS - S", 34, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleLeft, exactSize: true);
        inspTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
        inspTitle.rectTransform.anchorMax = new Vector2(0.62f, 1f);
        inspTitle.rectTransform.offsetMin = new Vector2(102f, -72f);
        inspTitle.rectTransform.offsetMax = new Vector2(0f, -16f);

        var inspCount = SpikeMetaVisualFactory.CreateText("InspectorCount", rightBench.transform, "OWNED ×0", 26, FontStyle.Bold, SpikeMetaVisualFactory.Cyan, TextAnchor.MiddleRight, exactSize: true);
        inspCount.rectTransform.anchorMin = new Vector2(0.58f, 1f);
        inspCount.rectTransform.anchorMax = new Vector2(1f, 1f);
        inspCount.rectTransform.offsetMin = Vector2.zero;
        inspCount.rectTransform.offsetMax = new Vector2(-24f, -16f);
        inspCount.rectTransform.offsetMin = new Vector2(0f, -72f);

        // Visual 3-Socket -> 100% Ring -> 1-Orb Alchemy Box
        var fuseBox = SpikeMetaVisualFactory.CreateFramedPanel("AlchemyStageBox", rightBench.transform, SpikeMetaVisualFactory.PanelCharcoal, SpikeMetaVisualFactory.HairlineGoldSubtle, out _, false, false);
        fuseBox.rectTransform.anchorMin = new Vector2(0f, 0f);
        fuseBox.rectTransform.anchorMax = new Vector2(1f, 1f);
        fuseBox.rectTransform.offsetMin = new Vector2(22f, 206f);
        fuseBox.rectTransform.offsetMax = new Vector2(-22f, -88f);

        // 3 Circular Crystal Sockets on Left
        var sockIcons = new Image[3];
        var sockBorders = new Image[3];
        Vector2[] sockOffsets =
        {
            new Vector2(-226f, 118f),
            new Vector2(-280f, 18f),
            new Vector2(-172f, 18f)
        };
        for (int s = 0; s < 3; s++)
        {
            var sockBg = SpikeMetaVisualFactory.CreateFramedPanel($"Socket_{s}", fuseBox.transform, SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.HairlineStrong, out sockBorders[s], pill: true, raycastTarget: false);
            sockBg.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            sockBg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            sockBg.rectTransform.anchoredPosition = sockOffsets[s];
            sockBg.rectTransform.sizeDelta = new Vector2(88f, 88f);
            sockIcons[s] = SpikeMetaVisualFactory.CreateIcon("Crystal", sockBg.transform, MetaIconKind.Diamond, SpikeMetaVisualFactory.Cyan, new Vector2(46f, 46f));
            sockIcons[s].rectTransform.anchoredPosition = Vector2.zero;
        }

        var srcBadge = BuildRarityBadge(fuseBox.transform, "SrcBadge", new Vector2(54f, 40f), 22);
        srcBadge.background.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        srcBadge.background.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        srcBadge.background.rectTransform.anchoredPosition = new Vector2(-226f, -58f);
        srcBadge.background.gameObject.SetActive(false);

        var srcLbl = SpikeMetaVisualFactory.CreateText("SrcLbl", fuseBox.transform, "3× C", 26, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.MiddleCenter, exactSize: true);
        srcLbl.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        srcLbl.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        srcLbl.rectTransform.anchoredPosition = new Vector2(-226f, -54f);
        srcLbl.rectTransform.sizeDelta = new Vector2(180f, 38f);

        // Center 100% Ring
        var ring100 = SpikeMetaVisualFactory.CreateAnchoredRect("Center100Ring", fuseBox.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 52f), new Vector2(118f, 118f));
        SpikeMetaVisualFactory.StretchFull(SpikeMetaVisualFactory.CreateImage("Core", ring100, SpikeMetaVisualFactory.GetCircleFillSprite(), SpikeMetaVisualFactory.PanelCharcoalDeep).rectTransform, 4f);
        SpikeMetaVisualFactory.StretchFull(SpikeMetaVisualFactory.CreateImage("Ring", ring100, SpikeMetaVisualFactory.GetRadialRingSprite(), SpikeMetaVisualFactory.Emerald).rectTransform);
        var pct100 = SpikeMetaVisualFactory.CreateText("Txt", ring100, "100%\n▶", 24, FontStyle.Bold, SpikeMetaVisualFactory.Emerald, TextAnchor.MiddleCenter, exactSize: true);
        SpikeMetaVisualFactory.StretchFull(pct100.rectTransform);

        // Right Output Crystal Orb
        var dstOrb = SpikeMetaVisualFactory.CreateFramedPanel("OutputOrb", fuseBox.transform, SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.Gold, out var dstOrbBorder, pill: true, raycastTarget: false);
        dstOrb.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        dstOrb.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        dstOrb.rectTransform.anchoredPosition = new Vector2(220f, 56f);
        dstOrb.rectTransform.sizeDelta = new Vector2(132f, 132f);
        var dstIcon = SpikeMetaVisualFactory.CreateIcon("DstCrystal", dstOrb.transform, MetaIconKind.Diamond, SpikeMetaVisualFactory.Gold, new Vector2(72f, 72f));
        dstIcon.rectTransform.anchoredPosition = Vector2.zero;

        var dstBadge = BuildRarityBadge(fuseBox.transform, "DstBadge", new Vector2(54f, 40f), 22);
        dstBadge.background.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        dstBadge.background.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        dstBadge.background.rectTransform.anchoredPosition = new Vector2(220f, -58f);
        dstBadge.background.gameObject.SetActive(false);

        var dstLbl = SpikeMetaVisualFactory.CreateText("DstLbl", fuseBox.transform, "1× C+", 28, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleCenter, exactSize: true);
        dstLbl.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        dstLbl.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        dstLbl.rectTransform.anchoredPosition = new Vector2(220f, -54f);
        dstLbl.rectTransform.sizeDelta = new Vector2(180f, 38f);

        // Batch selector row + Fuse CTA
        var fMinus = SpikeMetaVisualFactory.CreateStyledButton("Btn_FusionMinus", fuseBox.transform, "−", SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.HairlineStrong, Color.white, 30, out var fmBg, out _, out _);
        fmBg.rectTransform.anchorMin = new Vector2(0f, 0f);
        fmBg.rectTransform.anchorMax = new Vector2(0f, 0f);
        fmBg.rectTransform.pivot = new Vector2(0f, 0f);
        fmBg.rectTransform.anchoredPosition = new Vector2(20f, 114f);
        fmBg.rectTransform.sizeDelta = new Vector2(72f, 58f);

        var batchTxt = SpikeMetaVisualFactory.CreateText("BatchCount", fuseBox.transform, "3 → 1 (100%)", 26, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleCenter, exactSize: true);
        batchTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
        batchTxt.rectTransform.anchorMax = new Vector2(1f, 0f);
        batchTxt.rectTransform.offsetMin = new Vector2(102f, 114f);
        batchTxt.rectTransform.offsetMax = new Vector2(-206f, 172f);

        var fPlus = SpikeMetaVisualFactory.CreateStyledButton("Btn_FusionPlus", fuseBox.transform, "+", SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.HairlineStrong, Color.white, 30, out var fpBg, out _, out _);
        fpBg.rectTransform.anchorMin = new Vector2(1f, 0f);
        fpBg.rectTransform.anchorMax = new Vector2(1f, 0f);
        fpBg.rectTransform.pivot = new Vector2(1f, 0f);
        fpBg.rectTransform.anchoredPosition = new Vector2(-124f, 114f);
        fpBg.rectTransform.sizeDelta = new Vector2(72f, 58f);

        var fMax = SpikeMetaVisualFactory.CreateStyledButton("Btn_FusionMax", fuseBox.transform, "MAX", SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.Cyan, SpikeMetaVisualFactory.Cyan, 24, out var fxBg, out _, out _);
        fxBg.rectTransform.anchorMin = new Vector2(1f, 0f);
        fxBg.rectTransform.anchorMax = new Vector2(1f, 0f);
        fxBg.rectTransform.pivot = new Vector2(1f, 0f);
        fxBg.rectTransform.anchoredPosition = new Vector2(-20f, 114f);
        fxBg.rectTransform.sizeDelta = new Vector2(94f, 58f);

        var execBtn = SpikeMetaVisualFactory.CreateStyledButton("Btn_ExecuteStoneFusion", fuseBox.transform, "FUSE 3 → 1", SpikeMetaVisualFactory.Gold, SpikeMetaVisualFactory.GoldBright, SpikeMetaVisualFactory.TicketInk, 30, out var exBg, out _, out var exLbl);
        exLbl.fontSize = 30;
        exBg.rectTransform.anchorMin = new Vector2(0f, 0f);
        exBg.rectTransform.anchorMax = new Vector2(1f, 0f);
        exBg.rectTransform.offsetMin = new Vector2(20f, 22f);
        exBg.rectTransform.offsetMax = new Vector2(-20f, 98f);
        NightTicketButtonFX.Attach(execBtn, NightButtonEffectKind.FoilWave, SpikeMetaVisualFactory.Gold);

        var fbTxt = SpikeMetaVisualFactory.CreateText("FusionFeedback", rightBench.transform, string.Empty, 23, FontStyle.Bold, SpikeMetaVisualFactory.Emerald, TextAnchor.MiddleCenter, exactSize: true);
        fbTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
        fbTxt.rectTransform.anchorMax = new Vector2(1f, 0f);
        fbTxt.rectTransform.offsetMin = new Vector2(22f, 166f);
        fbTxt.rectTransform.offsetMax = new Vector2(-22f, 202f);

        // Compatible Athletes Quick-Jump Pills (2x2 compact grid at bottom -> opens PlayerUpgrade)
        var compRows = new CompatibleAthleteRowRefs[4];
        for (int r = 0; r < 4; r++)
        {
            int col = r % 2;
            int row = r / 2;
            float x0 = col * 0.5f;
            float x1 = (col + 1) * 0.5f;
            float y0 = row == 0 ? 90f : 18f;

            var cell = SpikeMetaVisualFactory.CreateRect($"CompCell_{r}", rightBench.transform, new Vector2(x0, 0f), new Vector2(x1, 0f), new Vector2(col == 0 ? 22f : 6f, y0), new Vector2(col == 0 ? -6f : -22f, y0 + 62f));
            var rBtn = SpikeMetaVisualFactory.CreateStyledButton($"Btn_CompAthlete_{r}", cell, string.Empty, SpikeMetaVisualFactory.PanelCharcoal, SpikeMetaVisualFactory.HairlineSoft, Color.white, 22, out var rBg, out _, out _);
            SpikeMetaVisualFactory.StretchFull(rBg.rectTransform);

            var rRar = BuildRarityBadge(rBg.transform, "Rar", new Vector2(46f, 36f), 20);
            rRar.background.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            rRar.background.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            rRar.background.rectTransform.pivot = new Vector2(0f, 0.5f);
            rRar.background.rectTransform.anchoredPosition = new Vector2(10f, 0f);

            var rName = SpikeMetaVisualFactory.CreateText("Name", rBg.transform, "ATHLETE", 21, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleLeft, exactSize: true);
            rName.rectTransform.anchorMin = new Vector2(0f, 0f);
            rName.rectTransform.anchorMax = new Vector2(0.68f, 1f);
            rName.rectTransform.offsetMin = new Vector2(64f, 0f);
            rName.rectTransform.offsetMax = Vector2.zero;

            var rSt = SpikeMetaVisualFactory.CreateText("Status", rBg.transform, "BT +0 ›", 20, FontStyle.Bold, SpikeMetaVisualFactory.Emerald, TextAnchor.MiddleRight, exactSize: true);
            rSt.rectTransform.anchorMin = new Vector2(0.62f, 0f);
            rSt.rectTransform.anchorMax = new Vector2(1f, 1f);
            rSt.rectTransform.offsetMin = Vector2.zero;
            rSt.rectTransform.offsetMax = new Vector2(-10f, 0f);

            BindClickInt(rBtn, presenter.OnClickCompatibleAthleteSlot, r);
            SpikeMetaAudioController.BindButtonSfx(rBtn, MetaUiSfxKind.Tap);
            compRows[r] = new CompatibleAthleteRowRefs { button = rBtn, rarityBadge = rRar, nameText = rName, statusText = rSt };
        }

        presenter.AssignEditorReferences(
            sc.router, sc.arenaBackdrop, fBtns, fBgs, sumTxt, slots,
            inspRar, inspTitle, inspCount, sockIcons, sockBorders, dstIcon, dstOrbBorder, compRows,
            srcBadge, srcLbl, dstBadge, dstLbl,
            fMinus, fPlus, fMax, batchTxt, execBtn, exBg, exLbl, fbTxt);

        BindClick(fMinus, presenter.OnClickFusionMinusBatch);
        BindClick(fPlus, presenter.OnClickFusionPlusBatch);
        BindClick(fMax, presenter.OnClickFusionMaxBatch);
        BindClick(execBtn, presenter.OnClickExecuteStoneFusion, MetaUiSfxKind.Primary);

        presenter.Refresh();
        EditorSceneManager.SaveScene(sc.scene, InventoryVaultScenePath);
    }

    private static void CreateCategoryHeader(Transform parent, string label, float topY, Color accent)
    {
        var txt = SpikeMetaVisualFactory.CreateText($"Hdr_{label}", parent, label, 23, FontStyle.Bold, accent, TextAnchor.MiddleLeft, exactSize: true);
        txt.rectTransform.anchorMin = new Vector2(0f, 1f);
        txt.rectTransform.anchorMax = new Vector2(1f, 1f);
        txt.rectTransform.offsetMin = new Vector2(18f, topY - 32f);
        txt.rectTransform.offsetMax = new Vector2(-18f, topY);
    }

    private static StoneVaultSlotRefs BuildStoneSlotCard(
        Transform parent,
        int slotIndex,
        float x0,
        float x1,
        float topY,
        float bottomY,
        InventoryVaultScenePresenter presenter)
    {
        var cell = SpikeMetaVisualFactory.CreateRect($"StoneCell_{slotIndex:00}", parent, new Vector2(x0, 1f), new Vector2(x1, 1f), new Vector2(8f, bottomY), new Vector2(-8f, topY));
        var btn = SpikeMetaVisualFactory.CreateStyledButton($"Btn_StoneSlot_{slotIndex:00}", cell, string.Empty, SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.HairlineSoft, Color.white, 24, out var bg, out var border, out _);
        SpikeMetaVisualFactory.StretchFull(bg.rectTransform);
        bg.gameObject.AddComponent<CanvasGroup>();
        NightTicketButtonFX.Attach(btn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);

        var rar = BuildRarityBadge(bg.transform, "Rarity", new Vector2(54f, 42f), 23);
        rar.background.rectTransform.anchorMin = new Vector2(0f, 1f);
        rar.background.rectTransform.anchorMax = new Vector2(0f, 1f);
        rar.background.rectTransform.pivot = new Vector2(0f, 1f);
        rar.background.rectTransform.anchoredPosition = new Vector2(12f, -12f);

        var craftTag = SpikeMetaVisualFactory.CreateFramedPanel("CraftableBadge", bg.transform, new Color(0.08f, 0.24f, 0.16f, 0.94f), SpikeMetaVisualFactory.Emerald, out _, pill: true, raycastTarget: false);
        craftTag.rectTransform.anchorMin = new Vector2(1f, 1f);
        craftTag.rectTransform.anchorMax = new Vector2(1f, 1f);
        craftTag.rectTransform.pivot = new Vector2(1f, 1f);
        craftTag.rectTransform.anchoredPosition = new Vector2(-10f, -12f);
        craftTag.rectTransform.sizeDelta = new Vector2(68f, 34f);
        var ctTxt = SpikeMetaVisualFactory.CreateText("Txt", craftTag.transform, "3→1", 20, FontStyle.Bold, SpikeMetaVisualFactory.Emerald, TextAnchor.MiddleCenter, exactSize: true);
        SpikeMetaVisualFactory.StretchFull(ctTxt.rectTransform);

        var crystal = SpikeMetaVisualFactory.CreateIcon("CrystalIcon", bg.transform, MetaIconKind.Diamond, SpikeMetaVisualFactory.Gold, new Vector2(58f, 58f));
        crystal.rectTransform.anchorMin = new Vector2(0.5f, 0.50f);
        crystal.rectTransform.anchorMax = new Vector2(0.5f, 0.50f);
        crystal.rectTransform.anchoredPosition = Vector2.zero;

        var cntLbl = SpikeMetaVisualFactory.CreateText("Count", bg.transform, "×0", 28, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleCenter, exactSize: true);
        cntLbl.rectTransform.anchorMin = new Vector2(0f, 0.04f);
        cntLbl.rectTransform.anchorMax = new Vector2(1f, 0.30f);
        cntLbl.rectTransform.offsetMin = new Vector2(8f, 0f);
        cntLbl.rectTransform.offsetMax = new Vector2(-8f, 0f);

        border.transform.SetAsLastSibling();
        BindClickInt(btn, presenter.OnSelectStoneSlotIndex, slotIndex);
        SpikeMetaAudioController.BindButtonSfx(btn, MetaUiSfxKind.Tap);

        return new StoneVaultSlotRefs
        {
            button = btn,
            background = bg,
            border = border,
            crystalIcon = crystal,
            rarityBadge = rar,
            keyLabel = null,
            countLabel = cntLbl,
            craftableTagObj = craftTag.gameObject
        };
    }

    // =========================================================================
    // 7. GAMEPLAY SCENE HYBRID UGUI INJECTION — v0.2.0 (>82% OPEN COURT)
    //    (Assets/Resources/New Scene.unity)
    //    Standard UnityEngine.UI.Button & Slider ONLY — ZERO UIButtonInputTest!
    // =========================================================================
    private static void InjectGameplayHudIntoNewScene()
    {
        Scene gpScene = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);
        var roots = gpScene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i] != null && roots[i].name == "SpikeGameplayHudCanvas")
            {
                UnityEngine.Object.DestroyImmediate(roots[i]);
            }
        }

        Canvas hudCanvas = SpikeMetaVisualFactory.CreateMetaCanvas("SpikeGameplayHudCanvas", null, sortingOrder: 120);
        SceneManager.MoveGameObjectToScene(hudCanvas.gameObject, gpScene);
        var presenter = hudCanvas.gameObject.AddComponent<SpikeGameplayHudPresenter>();

        RectTransform safeRoot = SpikeMetaVisualFactory.CreateStretchRect("SafeHudArea", hudCanvas.transform);
        var fitter = safeRoot.gameObject.AddComponent<MetaSafeAreaFitter>();
        fitter.Configure(includeReferencePadding: false);

        // 1. Compact Top-Center Scoreboard (520x96 — >82% open court!)
        var sb = SpikeMetaVisualFactory.CreateFramedPanel("ScoreboardHUD", safeRoot, SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.HairlineStrong, out _, false, false);
        sb.rectTransform.anchorMin = new Vector2(0.5f, 1f);
        sb.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        sb.rectTransform.pivot = new Vector2(0.5f, 1f);
        sb.rectTransform.anchoredPosition = new Vector2(0f, -10f);
        sb.rectTransform.sizeDelta = new Vector2(520f, 96f);

        var topGold = SpikeMetaVisualFactory.CreateImage("TopStripe", sb.transform, SpikeMetaVisualFactory.GetWhiteSprite(), SpikeMetaVisualFactory.Gold);
        topGold.rectTransform.anchorMin = new Vector2(0f, 1f);
        topGold.rectTransform.anchorMax = new Vector2(1f, 1f);
        topGold.rectTransform.offsetMin = new Vector2(2f, -3.5f);
        topGold.rectTransform.offsetMax = new Vector2(-2f, 0f);

        var lTeam = SpikeMetaVisualFactory.CreateText("LeftTeamLabel", sb.transform, "YOU", 25, FontStyle.Bold, SpikeMetaVisualFactory.Cyan, TextAnchor.MiddleCenter, exactSize: true);
        lTeam.rectTransform.anchorMin = new Vector2(0.02f, 0.34f);
        lTeam.rectTransform.anchorMax = new Vector2(0.32f, 0.94f);
        lTeam.rectTransform.offsetMin = Vector2.zero;
        lTeam.rectTransform.offsetMax = Vector2.zero;

        var lServe = SpikeMetaVisualFactory.CreateImage("LeftServePip", sb.transform, SpikeMetaVisualFactory.GetCircleFillSprite(), SpikeMetaVisualFactory.Gold);
        lServe.rectTransform.anchorMin = new Vector2(0.30f, 0.64f);
        lServe.rectTransform.anchorMax = new Vector2(0.30f, 0.64f);
        lServe.rectTransform.sizeDelta = new Vector2(14f, 14f);

        var rTeam = SpikeMetaVisualFactory.CreateText("RightTeamLabel", sb.transform, "CPU", 25, FontStyle.Bold, SpikeMetaVisualFactory.Crimson, TextAnchor.MiddleCenter, exactSize: true);
        rTeam.rectTransform.anchorMin = new Vector2(0.68f, 0.34f);
        rTeam.rectTransform.anchorMax = new Vector2(0.98f, 0.94f);
        rTeam.rectTransform.offsetMin = Vector2.zero;
        rTeam.rectTransform.offsetMax = Vector2.zero;

        var rServe = SpikeMetaVisualFactory.CreateImage("RightServePip", sb.transform, SpikeMetaVisualFactory.GetCircleFillSprite(), SpikeMetaVisualFactory.Gold);
        rServe.rectTransform.anchorMin = new Vector2(0.70f, 0.64f);
        rServe.rectTransform.anchorMax = new Vector2(0.70f, 0.64f);
        rServe.rectTransform.sizeDelta = new Vector2(14f, 14f);
        rServe.gameObject.SetActive(false);

        var lScore = SpikeMetaVisualFactory.CreateText("LeftScore", sb.transform, "0", 48, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleRight, exactSize: true);
        lScore.rectTransform.anchorMin = new Vector2(0.33f, 0.30f);
        lScore.rectTransform.anchorMax = new Vector2(0.46f, 0.96f);
        lScore.rectTransform.offsetMin = Vector2.zero;
        lScore.rectTransform.offsetMax = Vector2.zero;

        var colon = SpikeMetaVisualFactory.CreateText("Colon", sb.transform, ":", 42, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleCenter, exactSize: true);
        colon.rectTransform.anchorMin = new Vector2(0.46f, 0.30f);
        colon.rectTransform.anchorMax = new Vector2(0.54f, 0.96f);
        colon.rectTransform.offsetMin = Vector2.zero;
        colon.rectTransform.offsetMax = Vector2.zero;

        var rScore = SpikeMetaVisualFactory.CreateText("RightScore", sb.transform, "0", 48, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleLeft, exactSize: true);
        rScore.rectTransform.anchorMin = new Vector2(0.54f, 0.30f);
        rScore.rectTransform.anchorMax = new Vector2(0.67f, 0.96f);
        rScore.rectTransform.offsetMin = Vector2.zero;
        rScore.rectTransform.offsetMax = Vector2.zero;

        var statusTxt = SpikeMetaVisualFactory.CreateText("RallyStatusText", sb.transform, "YOUR SERVE", 20, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.MiddleCenter, exactSize: true);
        statusTxt.rectTransform.anchorMin = new Vector2(0.10f, 0.02f);
        statusTxt.rectTransform.anchorMax = new Vector2(0.90f, 0.32f);
        statusTxt.rectTransform.offsetMin = Vector2.zero;
        statusTxt.rectTransform.offsetMax = Vector2.zero;

        var ptBanner = SpikeMetaVisualFactory.CreateFramedPanel("PointScoredBanner", safeRoot, SpikeMetaVisualFactory.PanelModal96, SpikeMetaVisualFactory.Gold, out _, pill: true, raycastTarget: false);
        ptBanner.rectTransform.anchorMin = new Vector2(0.5f, 1f);
        ptBanner.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        ptBanner.rectTransform.pivot = new Vector2(0.5f, 1f);
        ptBanner.rectTransform.anchoredPosition = new Vector2(0f, -114f);
        ptBanner.rectTransform.sizeDelta = new Vector2(360f, 52f);
        var ptBannerTxt = SpikeMetaVisualFactory.CreateText("BannerText", ptBanner.transform, "POINT!", 26, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleCenter, exactSize: true);
        SpikeMetaVisualFactory.StretchFull(ptBannerTxt.rectTransform);
        ptBanner.gameObject.SetActive(false);

        var replayBtn = SpikeMetaVisualFactory.CreateStyledButton("Btn_ExhibitionReplay", safeRoot, "▶  REMATCH", SpikeMetaVisualFactory.Gold, SpikeMetaVisualFactory.GoldBright, SpikeMetaVisualFactory.TicketInk, 28, out var rpBg, out _, out _);
        rpBg.rectTransform.anchorMin = new Vector2(0.5f, 1f);
        rpBg.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        rpBg.rectTransform.pivot = new Vector2(0.5f, 1f);
        rpBg.rectTransform.anchoredPosition = new Vector2(0f, -176f);
        rpBg.rectTransform.sizeDelta = new Vector2(280f, 68f);
        replayBtn.gameObject.SetActive(false);

        // 2. Top-Right Compact Round Utility Buttons (? Guide + Gold Pause — zero wide text strip!)
        var utilBar = SpikeMetaVisualFactory.CreateAnchoredRect("TopRightUtilityBar", safeRoot, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-14f, -12f), new Vector2(172f, 80f));
        var pauseBtn = SpikeMetaVisualFactory.CreateStyledButton(
            "Btn_Pause", utilBar, "❚❚",
            SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.Gold, SpikeMetaVisualFactory.Gold, 28,
            out var psBg, out _, out var pauseLbl, pill: true);
        pauseLbl.fontSize = 28;
        psBg.rectTransform.anchorMin = new Vector2(1f, 0.5f);
        psBg.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        psBg.rectTransform.pivot = new Vector2(1f, 0.5f);
        psBg.rectTransform.anchoredPosition = Vector2.zero;
        psBg.rectTransform.sizeDelta = new Vector2(78f, 78f);

        var guideBtn = SpikeMetaVisualFactory.CreateStyledButton(
            "Btn_Guide", utilBar, "?",
            SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.Cyan, SpikeMetaVisualFactory.Cyan, 30,
            out var gdBg, out _, out var gdLbl, pill: true);
        gdLbl.fontSize = 30;
        gdBg.rectTransform.anchorMin = new Vector2(1f, 0.5f);
        gdBg.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        gdBg.rectTransform.pivot = new Vector2(1f, 0.5f);
        gdBg.rectTransform.anchoredPosition = new Vector2(-92f, 0f);
        gdBg.rectTransform.sizeDelta = new Vector2(72f, 72f);

        presenter.AssignScoreboardAndUtilityRefs(
            sb.rectTransform, lTeam, rTeam, lServe.gameObject, rServe.gameObject,
            lScore, rScore, statusTxt, ptBanner.gameObject, ptBannerTxt, replayBtn,
            utilBar, guideBtn, null, null, null, null, pauseBtn, pauseLbl);

        BindClick(guideBtn, presenter.OnClickOpenGuide);
        BindClick(pauseBtn, presenter.OnClickTogglePause);
        BindClick(replayBtn, presenter.OnClickRestartMatch, MetaUiSfxKind.Primary);

        // 3. Pause Modal + 4. Match Result Modals (all inactive by default)
        BuildGameplayPauseModal(hudCanvas.transform, presenter);
        BuildGameplayResultModals(hudCanvas.transform, presenter);

        EditorSceneManager.MarkSceneDirty(gpScene);
        EditorSceneManager.SaveScene(gpScene, GameplayScenePath);
    }

    private static void BuildGameplayPauseModal(Transform parent, SpikeGameplayHudPresenter presenter)
    {
        var root = SpikeMetaVisualFactory.CreateStretchRect("Panel_PauseMenu", parent);
        SpikeMetaVisualFactory.StretchFull(SpikeMetaVisualFactory.CreateImage("Dim", root, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.02f, 0.03f, 0.05f, 0.86f), true).rectTransform);

        var card = SpikeMetaVisualFactory.CreateFramedPanel("PauseCard", root, SpikeMetaVisualFactory.PanelModal96, SpikeMetaVisualFactory.Gold, out _);
        card.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        card.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        card.rectTransform.sizeDelta = new Vector2(720f, 690f);
        var anim = MetaModalEntranceAnimator.Attach(card.rectTransform, Vector2.zero);

        var ttl = SpikeMetaVisualFactory.CreateText("Title", card.transform, "PAUSED", 40, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleCenter, exactSize: true);
        ttl.rectTransform.anchorMin = new Vector2(0f, 1f);
        ttl.rectTransform.anchorMax = new Vector2(1f, 1f);
        ttl.rectTransform.offsetMin = new Vector2(24f, -72f);
        ttl.rectTransform.offsetMax = new Vector2(-24f, -18f);

        Slider bgmSld = BuildSerializedAudioRow(card.transform, "PauseBGM", "BGM", -88f, out Image bgmFill, out Text bgmPct, out Button bgmMuteBtn, out _, out _, out Text bgmMuteLbl);
        Slider sfxSld = BuildSerializedAudioRow(card.transform, "PauseSFX", "SFX", -182f, out Image sfxFill, out Text sfxPct, out Button sfxMuteBtn, out _, out _, out Text sfxMuteLbl);

        Button resBtn = CreatePauseMenuBtn(card.transform, "Btn_Resume", "▶  RESUME", -286f, true);
        Button custBtn = CreatePauseMenuBtn(card.transform, "Btn_CustomHud", "⚙  CUSTOM HUD", -364f, false);
        Button gdBtn = CreatePauseMenuBtn(card.transform, "Btn_PauseGuide", "?  CONTROLS", -442f, false);
        Button rstBtn = CreatePauseMenuBtn(card.transform, "Btn_RestartMatch", "↻  RESTART", -520f, false);
        Button menuBtn = CreatePauseMenuBtn(card.transform, "Btn_ExitMainMenu", "←  HOME", -598f, false);

        presenter.AssignPauseModalRefs(
            root, anim,
            bgmSld, bgmFill, bgmPct, bgmMuteBtn, bgmMuteLbl,
            sfxSld, sfxFill, sfxPct, sfxMuteBtn, sfxMuteLbl,
            resBtn, gdBtn, custBtn, rstBtn, menuBtn);

        UnityEventTools.AddPersistentListener(bgmSld.onValueChanged, presenter.OnPauseBgmSliderChanged);
        UnityEventTools.AddPersistentListener(sfxSld.onValueChanged, presenter.OnPauseSfxSliderChanged);
        BindClick(bgmMuteBtn, presenter.OnClickToggleBgmMute);
        BindClick(sfxMuteBtn, presenter.OnClickToggleSfxMute);
        BindClick(resBtn, presenter.OnClickResumeMatch, MetaUiSfxKind.Primary);
        BindClick(gdBtn, presenter.OnClickOpenGuideFromPause);
        BindClick(custBtn, presenter.OnClickOpenCustomHud);
        BindClick(rstBtn, presenter.OnClickRestartMatch);
        BindClick(menuBtn, presenter.OnClickExitToMainMenu, MetaUiSfxKind.Back);

        root.gameObject.SetActive(false);
    }

    private static Button CreatePauseMenuBtn(Transform parent, string name, string label, float topY, bool goldPrimary)
    {
        var btn = SpikeMetaVisualFactory.CreateStyledButton(
            name, parent, label,
            goldPrimary ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.PanelCharcoalDeep,
            goldPrimary ? SpikeMetaVisualFactory.GoldBright : SpikeMetaVisualFactory.HairlineStrong,
            goldPrimary ? SpikeMetaVisualFactory.TicketInk : SpikeMetaVisualFactory.TextPrimary,
            28, out var bg, out _, out var lbl);
        lbl.fontSize = 28;
        bg.rectTransform.anchorMin = new Vector2(0f, 1f);
        bg.rectTransform.anchorMax = new Vector2(1f, 1f);
        bg.rectTransform.offsetMin = new Vector2(48f, topY - 66f);
        bg.rectTransform.offsetMax = new Vector2(-48f, topY);
        NightTicketButtonFX.Attach(btn, goldPrimary ? NightButtonEffectKind.FoilWave : NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);
        return btn;
    }

    private static void BuildGameplayResultModals(Transform parent, SpikeGameplayHudPresenter presenter)
    {
        // A. PvE Victory
        var winRoot = SpikeMetaVisualFactory.CreateStretchRect("Panel_PvEVictory", parent);
        SpikeMetaVisualFactory.StretchFull(SpikeMetaVisualFactory.CreateImage("Dim", winRoot, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.02f, 0.03f, 0.05f, 0.86f), true).rectTransform);
        var winCard = SpikeMetaVisualFactory.CreateFramedPanel("VictoryCard", winRoot, SpikeMetaVisualFactory.PanelModal96, SpikeMetaVisualFactory.Gold, out _);
        winCard.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        winCard.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        winCard.rectTransform.sizeDelta = new Vector2(1020f, 700f);
        var winAnim = MetaModalEntranceAnimator.Attach(winCard.rectTransform, Vector2.zero);

        var winStage = SpikeMetaVisualFactory.CreateText("StageHdr", winCard.transform, "STAGE 01", 25, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.MiddleCenter, exactSize: true);
        winStage.rectTransform.anchorMin = new Vector2(0f, 1f);
        winStage.rectTransform.anchorMax = new Vector2(1f, 1f);
        winStage.rectTransform.offsetMin = new Vector2(24f, -52f);
        winStage.rectTransform.offsetMax = new Vector2(-24f, -16f);

        var winTtl = SpikeMetaVisualFactory.CreateText("Title", winCard.transform, "VICTORY", 58, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleCenter, exactSize: true);
        winTtl.rectTransform.anchorMin = new Vector2(0f, 1f);
        winTtl.rectTransform.anchorMax = new Vector2(1f, 1f);
        winTtl.rectTransform.offsetMin = new Vector2(24f, -118f);
        winTtl.rectTransform.offsetMax = new Vector2(-24f, -50f);

        var winScore = SpikeMetaVisualFactory.CreateText("Score", winCard.transform, "11 : 5", 32, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, exactSize: true);
        winScore.rectTransform.anchorMin = new Vector2(0f, 1f);
        winScore.rectTransform.anchorMax = new Vector2(1f, 1f);
        winScore.rectTransform.offsetMin = new Vector2(24f, -164f);
        winScore.rectTransform.offsetMax = new Vector2(-24f, -118f);

        var winStars = BuildStarRow(winCard.transform, "EarnedStars", 44f, 16f);
        winStars.stars[0].transform.parent.GetComponent<RectTransform>().anchorMin = new Vector2(0.5f, 1f);
        winStars.stars[0].transform.parent.GetComponent<RectTransform>().anchorMax = new Vector2(0.5f, 1f);
        winStars.stars[0].transform.parent.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -200f);

        Text rwd1 = BuildResultRewardSlot(winCard.transform, -310f, MetaIconKind.Gold, SpikeMetaVisualFactory.Gold, "1★", "+250 GOLD");
        Text rwd2 = BuildResultRewardSlot(winCard.transform, 0f, MetaIconKind.Exp, SpikeMetaVisualFactory.Emerald, "2★", "+120 EXP");
        Text rwd3 = BuildResultRewardSlot(winCard.transform, 310f, MetaIconKind.Diamond, SpikeMetaVisualFactory.Cyan, "3★", "+1 ◆");

        var accBox = SpikeMetaVisualFactory.CreateFramedPanel("AccountExpBox", winCard.transform, SpikeMetaVisualFactory.PanelCharcoal, SpikeMetaVisualFactory.HairlineSoft, out _, false, false);
        accBox.rectTransform.anchorMin = new Vector2(0f, 0f);
        accBox.rectTransform.anchorMax = new Vector2(1f, 0f);
        accBox.rectTransform.offsetMin = new Vector2(48f, 122f);
        accBox.rectTransform.offsetMax = new Vector2(-48f, 208f);
        var winAccTxt = SpikeMetaVisualFactory.CreateText("AccText", accBox.transform, "LV.01", 24, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft, exactSize: true);
        winAccTxt.rectTransform.anchorMin = new Vector2(0f, 0.45f);
        winAccTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
        winAccTxt.rectTransform.offsetMin = new Vector2(20f, 0f);
        winAccTxt.rectTransform.offsetMax = new Vector2(-20f, -6f);
        var accTrk = SpikeMetaVisualFactory.CreateImage("Track", accBox.transform, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(1f, 1f, 1f, 0.14f));
        accTrk.rectTransform.anchorMin = new Vector2(0f, 0f);
        accTrk.rectTransform.anchorMax = new Vector2(1f, 0f);
        accTrk.rectTransform.offsetMin = new Vector2(20f, 16f);
        accTrk.rectTransform.offsetMax = new Vector2(-20f, 30f);
        var winAccFill = SpikeMetaVisualFactory.CreateImage("Fill", accTrk.transform, SpikeMetaVisualFactory.GetWhiteSprite(), SpikeMetaVisualFactory.Gold);
        winAccFill.rectTransform.anchorMin = Vector2.zero;
        winAccFill.rectTransform.anchorMax = new Vector2(0.4f, 1f);
        winAccFill.rectTransform.offsetMin = Vector2.zero;
        winAccFill.rectTransform.offsetMax = Vector2.zero;

        BuildResultButtonTriplet(winCard.transform, "HOME", "RETRY", "NEXT ›", out Button winMenu, out Button winRetry, out Button winNext, out Text winNextLbl);
        winRoot.gameObject.SetActive(false);

        // B. PvE Defeat
        var loseRoot = SpikeMetaVisualFactory.CreateStretchRect("Panel_PvEDefeat", parent);
        SpikeMetaVisualFactory.StretchFull(SpikeMetaVisualFactory.CreateImage("Dim", loseRoot, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.04f, 0.02f, 0.03f, 0.86f), true).rectTransform);
        var loseCard = SpikeMetaVisualFactory.CreateFramedPanel("DefeatCard", loseRoot, SpikeMetaVisualFactory.PanelModal96, SpikeMetaVisualFactory.Crimson, out _);
        loseCard.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        loseCard.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        loseCard.rectTransform.sizeDelta = new Vector2(920f, 540f);
        var loseAnim = MetaModalEntranceAnimator.Attach(loseCard.rectTransform, Vector2.zero);

        var loseStage = SpikeMetaVisualFactory.CreateText("StageHdr", loseCard.transform, "STAGE 01", 25, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.MiddleCenter, exactSize: true);
        loseStage.rectTransform.anchorMin = new Vector2(0f, 1f);
        loseStage.rectTransform.anchorMax = new Vector2(1f, 1f);
        loseStage.rectTransform.offsetMin = new Vector2(24f, -54f);
        loseStage.rectTransform.offsetMax = new Vector2(-24f, -18f);

        var loseTtl = SpikeMetaVisualFactory.CreateText("Title", loseCard.transform, "DEFEAT", 58, FontStyle.Bold, SpikeMetaVisualFactory.Crimson, TextAnchor.MiddleCenter, exactSize: true);
        loseTtl.rectTransform.anchorMin = new Vector2(0f, 1f);
        loseTtl.rectTransform.anchorMax = new Vector2(1f, 1f);
        loseTtl.rectTransform.offsetMin = new Vector2(24f, -124f);
        loseTtl.rectTransform.offsetMax = new Vector2(-24f, -54f);

        var loseScore = SpikeMetaVisualFactory.CreateText("Score", loseCard.transform, "8 : 11", 32, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, exactSize: true);
        loseScore.rectTransform.anchorMin = new Vector2(0f, 1f);
        loseScore.rectTransform.anchorMax = new Vector2(1f, 1f);
        loseScore.rectTransform.offsetMin = new Vector2(24f, -176f);
        loseScore.rectTransform.offsetMax = new Vector2(-24f, -126f);

        var loseStars = BuildStarRow(loseCard.transform, "ZeroStars", 40f, 14f);
        loseStars.stars[0].transform.parent.GetComponent<RectTransform>().anchorMin = new Vector2(0.5f, 1f);
        loseStars.stars[0].transform.parent.GetComponent<RectTransform>().anchorMax = new Vector2(0.5f, 1f);
        loseStars.stars[0].transform.parent.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -220f);

        BuildResultButtonTriplet(loseCard.transform, "HOME", "UPGRADE", "RETRY", out Button loseMenu, out Button loseUpg, out Button loseRetry, out _);
        loseRoot.gameObject.SetActive(false);

        // C. PvP Settlement
        var pvpRoot = SpikeMetaVisualFactory.CreateStretchRect("Panel_PvPSettlement", parent);
        SpikeMetaVisualFactory.StretchFull(SpikeMetaVisualFactory.CreateImage("Dim", pvpRoot, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.02f, 0.03f, 0.06f, 0.86f), true).rectTransform);
        var pvpCard = SpikeMetaVisualFactory.CreateFramedPanel("PvPResultCard", pvpRoot, SpikeMetaVisualFactory.PanelModal96, SpikeMetaVisualFactory.HairlineStrong, out _);
        pvpCard.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        pvpCard.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        pvpCard.rectTransform.sizeDelta = new Vector2(940f, 620f);
        var pvpAnim = MetaModalEntranceAnimator.Attach(pvpCard.rectTransform, Vector2.zero);

        var pvpStripe = SpikeMetaVisualFactory.CreateImage("TopStripe", pvpCard.transform, SpikeMetaVisualFactory.GetWhiteSprite(), SpikeMetaVisualFactory.Emerald);
        pvpStripe.rectTransform.anchorMin = new Vector2(0f, 1f);
        pvpStripe.rectTransform.anchorMax = new Vector2(1f, 1f);
        pvpStripe.rectTransform.offsetMin = new Vector2(2f, -4f);
        pvpStripe.rectTransform.offsetMax = new Vector2(-2f, 0f);

        var pvpTitle = SpikeMetaVisualFactory.CreateText("Title", pvpCard.transform, "VICTORY", 54, FontStyle.Bold, SpikeMetaVisualFactory.Emerald, TextAnchor.MiddleCenter, exactSize: true);
        pvpTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
        pvpTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
        pvpTitle.rectTransform.offsetMin = new Vector2(24f, -96f);
        pvpTitle.rectTransform.offsetMax = new Vector2(-24f, -28f);

        var pvpScore = SpikeMetaVisualFactory.CreateText("Score", pvpCard.transform, "11 : 7", 30, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, exactSize: true);
        pvpScore.rectTransform.anchorMin = new Vector2(0f, 1f);
        pvpScore.rectTransform.anchorMax = new Vector2(1f, 1f);
        pvpScore.rectTransform.offsetMin = new Vector2(24f, -146f);
        pvpScore.rectTransform.offsetMax = new Vector2(-24f, -98f);

        var ledger = SpikeMetaVisualFactory.CreateFramedPanel("Ledger", pvpCard.transform, SpikeMetaVisualFactory.PanelCharcoal, SpikeMetaVisualFactory.HairlineSoft, out _, false, false);
        ledger.rectTransform.anchorMin = new Vector2(0f, 0f);
        ledger.rectTransform.anchorMax = new Vector2(1f, 1f);
        ledger.rectTransform.offsetMin = new Vector2(48f, 122f);
        ledger.rectTransform.offsetMax = new Vector2(-48f, -162f);

        BuildLedgerRow(ledger.transform, -16f, "STAKE", out _, out Text pvpStakeVal, SpikeMetaVisualFactory.TextPrimary);
        BuildLedgerRow(ledger.transform, -92f, "POT (2X)", out _, out Text pvpPotVal, SpikeMetaVisualFactory.Cyan);
        BuildLedgerRow(ledger.transform, -168f, "NET", out Text pvpNetLbl, out Text pvpNetVal, SpikeMetaVisualFactory.Emerald);
        BuildLedgerRow(ledger.transform, -244f, "BALANCE", out _, out Text pvpBalVal, SpikeMetaVisualFactory.Gold);

        BuildResultButtonTriplet(pvpCard.transform, "HOME", "ARENA", "REMATCH", out Button pvpMenu, out Button pvpLobby, out Button pvpRematch, out Text pvpRematchLbl);
        pvpRoot.gameObject.SetActive(false);

        presenter.AssignMatchResultRefs(
            winRoot, winAnim, winStage, winScore, winStars, rwd1, rwd2, rwd3, winAccTxt, winAccFill, winMenu, winRetry, winNext, winNextLbl,
            loseRoot, loseAnim, loseStage, loseScore, loseStars, loseMenu, loseUpg, loseRetry,
            pvpRoot, pvpAnim, pvpStripe, pvpTitle, pvpScore, pvpStakeVal, pvpPotVal, pvpNetLbl, pvpNetVal, pvpBalVal, pvpMenu, pvpLobby, pvpRematch, pvpRematchLbl);

        BindClick(winMenu, presenter.OnClickResultMainMenu, MetaUiSfxKind.Back);
        BindClick(winRetry, presenter.OnClickResultRetry, MetaUiSfxKind.Primary);
        BindClick(winNext, presenter.OnClickResultNextStage, MetaUiSfxKind.Primary);

        BindClick(loseMenu, presenter.OnClickResultMainMenu, MetaUiSfxKind.Back);
        BindClick(loseUpg, presenter.OnClickResultUpgradePlayer, MetaUiSfxKind.Primary);
        BindClick(loseRetry, presenter.OnClickResultRetry, MetaUiSfxKind.Primary);

        BindClick(pvpMenu, presenter.OnClickResultMainMenu, MetaUiSfxKind.Back);
        BindClick(pvpLobby, presenter.OnClickResultArenaLobby, MetaUiSfxKind.Primary);
        BindClick(pvpRematch, presenter.OnClickResultRetry, MetaUiSfxKind.Primary);
    }

    private static Text BuildResultRewardSlot(Transform parent, float xOffset, MetaIconKind icon, Color accent, string header, string val)
    {
        var box = SpikeMetaVisualFactory.CreateFramedPanel($"Reward_{header}", parent, SpikeMetaVisualFactory.PanelCharcoalDeep, accent, out _, false, false);
        box.rectTransform.anchorMin = new Vector2(0.5f, 1f);
        box.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        box.rectTransform.anchoredPosition = new Vector2(xOffset, -318f);
        box.rectTransform.sizeDelta = new Vector2(288f, 146f);

        var ic = SpikeMetaVisualFactory.CreateIcon("Icon", box.transform, icon, accent, new Vector2(36f, 36f));
        ic.rectTransform.anchorMin = new Vector2(0.5f, 1f);
        ic.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        ic.rectTransform.anchoredPosition = new Vector2(0f, -32f);

        var h = SpikeMetaVisualFactory.CreateText("Hdr", box.transform, header, 24, FontStyle.Bold, accent, TextAnchor.MiddleCenter, exactSize: true);
        h.rectTransform.anchorMin = new Vector2(0f, 0.44f);
        h.rectTransform.anchorMax = new Vector2(1f, 0.72f);
        h.rectTransform.offsetMin = new Vector2(8f, 0f);
        h.rectTransform.offsetMax = new Vector2(-8f, 0f);

        var v = SpikeMetaVisualFactory.CreateText("Val", box.transform, val, 24, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, wrap: true, exactSize: true);
        v.rectTransform.anchorMin = new Vector2(0f, 0f);
        v.rectTransform.anchorMax = new Vector2(1f, 0.44f);
        v.rectTransform.offsetMin = new Vector2(8f, 8f);
        v.rectTransform.offsetMax = new Vector2(-8f, 0f);
        return v;
    }

    private static void BuildLedgerRow(Transform parent, float topY, string label, out Text leftLbl, out Text rightVal, Color valColor)
    {
        var r = SpikeMetaVisualFactory.CreateRect($"Row_{label}", parent, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, topY - 58f), new Vector2(-24f, topY));
        leftLbl = SpikeMetaVisualFactory.CreateText("L", r, label, 26, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.MiddleLeft, exactSize: true);
        SpikeMetaVisualFactory.StretchFull(leftLbl.rectTransform);
        rightVal = SpikeMetaVisualFactory.CreateText("R", r, "0", 28, FontStyle.Bold, valColor, TextAnchor.MiddleRight, exactSize: true);
        SpikeMetaVisualFactory.StretchFull(rightVal.rectTransform);
    }

    private static void BuildResultButtonTriplet(
        Transform parent,
        string leftTxt,
        string midTxt,
        string rightTxt,
        out Button leftBtn,
        out Button midBtn,
        out Button rightBtn,
        out Text rightLbl)
    {
        leftBtn = SpikeMetaVisualFactory.CreateStyledButton("Btn_Left", parent, leftTxt, SpikeMetaVisualFactory.PanelCharcoal, SpikeMetaVisualFactory.HairlineStrong, Color.white, 26, out var lBg, out _, out var lLbl);
        lLbl.fontSize = 26;
        lBg.rectTransform.anchorMin = new Vector2(0f, 0f);
        lBg.rectTransform.anchorMax = new Vector2(0f, 0f);
        lBg.rectTransform.pivot = new Vector2(0f, 0f);
        lBg.rectTransform.anchoredPosition = new Vector2(44f, 26f);
        lBg.rectTransform.sizeDelta = new Vector2(260f, 70f);

        midBtn = SpikeMetaVisualFactory.CreateStyledButton("Btn_Mid", parent, midTxt, SpikeMetaVisualFactory.PanelCharcoalDeep, SpikeMetaVisualFactory.Gold, SpikeMetaVisualFactory.Gold, 26, out var mBg, out _, out var mLbl);
        mLbl.fontSize = 26;
        mBg.rectTransform.anchorMin = new Vector2(0.5f, 0f);
        mBg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        mBg.rectTransform.pivot = new Vector2(0.5f, 0f);
        mBg.rectTransform.anchoredPosition = new Vector2(0f, 26f);
        mBg.rectTransform.sizeDelta = new Vector2(280f, 70f);

        rightBtn = SpikeMetaVisualFactory.CreateStyledButton("Btn_Right", parent, rightTxt, SpikeMetaVisualFactory.Gold, SpikeMetaVisualFactory.GoldBright, SpikeMetaVisualFactory.TicketInk, 28, out var rBg, out _, out rightLbl);
        rightLbl.fontSize = 28;
        rBg.rectTransform.anchorMin = new Vector2(1f, 0f);
        rBg.rectTransform.anchorMax = new Vector2(1f, 0f);
        rBg.rectTransform.pivot = new Vector2(1f, 0f);
        rBg.rectTransform.anchoredPosition = new Vector2(-44f, 26f);
        rBg.rectTransform.sizeDelta = new Vector2(290f, 70f);
    }

    // =========================================================================
    // 8. PERSISTENT SPRITES, PREFABS & 8-SCENE BUILD SETTINGS REGISTRATION
    // =========================================================================
    private static void EnsureFoldersExist()
    {
        Directory.CreateDirectory(SpritesFolder);
        Directory.CreateDirectory(PrefabsFolder);
        Directory.CreateDirectory(ScenesFolder);
    }

    private static void ResetVisualFactoryCaches()
    {
        MethodInfo m = typeof(SpikeMetaVisualFactory).GetMethod("ResetStaticCaches", BindingFlags.NonPublic | BindingFlags.Static);
        m?.Invoke(null, null);
    }

    private static void EnsureFullResolutionEditorQuality()
    {
        string[] names = QualitySettings.names;
        int bestIdx = names != null && names.Length >= 5 ? 4 : Mathf.Max(0, (names != null ? names.Length : 1) - 1);
        if (QualitySettings.GetQualityLevel() < 3 && bestIdx >= 3)
        {
            QualitySettings.SetQualityLevel(bestIdx, true);
        }
        QualitySettings.globalTextureMipmapLimit = 0;
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
    }

    private static void GenerateAllPersistentSprites()
    {
        SpikeMetaVisualFactory.BypassPersistentSpriteLookup = true;
        try
        {
            ResetVisualFactoryCaches();

            SaveSpriteTextureToPng(SpikeMetaVisualFactory.GetWhiteSprite(), "white_quad", Vector4.zero, new Vector2(0.5f, 0.5f), 100f, true);
            SaveSpriteTextureToPng(SpikeMetaVisualFactory.GetRoundedFillSprite(), "panel_rounded", new Vector4(28, 28, 28, 28), new Vector2(0.5f, 0.5f), 200f, true);
            SaveSpriteTextureToPng(SpikeMetaVisualFactory.GetHairlineBorderSprite(), "panel_border", new Vector4(28, 28, 28, 28), new Vector2(0.5f, 0.5f), 200f, true);
            SaveSpriteTextureToPng(SpikeMetaVisualFactory.GetPillFillSprite(), "pill_fill", new Vector4(64, 64, 64, 64), new Vector2(0.5f, 0.5f), 200f, true);
            SaveSpriteTextureToPng(SpikeMetaVisualFactory.GetPillBorderSprite(), "pill_border", new Vector4(64, 64, 64, 64), new Vector2(0.5f, 0.5f), 200f, true);
            SaveSpriteTextureToPng(SpikeMetaVisualFactory.GetRadialRingSprite(), "radial_ring", Vector4.zero, new Vector2(0.5f, 0.5f), 200f, true);
            SaveSpriteTextureToPng(SpikeMetaVisualFactory.GetCircleFillSprite(), "circle_fill", Vector4.zero, new Vector2(0.5f, 0.5f), 200f, true);
            SaveSpriteTextureToPng(SpikeMetaVisualFactory.GetDiagonalSheenSprite(), "foil_sheen", Vector4.zero, new Vector2(0.5f, 0.5f), 100f, true);
            SaveSpriteTextureToPng(SpikeMetaVisualFactory.GetRadialHaloSprite(), "radial_halo", Vector4.zero, new Vector2(0.5f, 0.5f), 100f, true);
            SaveSpriteTextureToPng(SpikeMetaVisualFactory.GetSkylightBeamSprite(), "skylight_beam", Vector4.zero, new Vector2(0.5f, 0.5f), 100f, true);
            SaveSpriteTextureToPng(SpikeMetaVisualFactory.GetGroundedShadowSprite(), "ground_shadow", Vector4.zero, new Vector2(0.5f, 0.5f), 100f, true);
            SaveSpriteTextureToPng(SpikeMetaVisualFactory.GetEdgeVignetteSprite(), "edge_vignette", Vector4.zero, new Vector2(0.5f, 0.5f), 100f, true);
            SaveSpriteTextureToPng(SpikeMetaVisualFactory.GetTerritoryWashSprite(true), "territory_left", Vector4.zero, new Vector2(0.5f, 0.5f), 100f, true);
            SaveSpriteTextureToPng(SpikeMetaVisualFactory.GetTerritoryWashSprite(false), "territory_right", Vector4.zero, new Vector2(0.5f, 0.5f), 100f, true);

            foreach (MetaIconKind kind in Enum.GetValues(typeof(MetaIconKind)))
            {
                SaveSpriteTextureToPng(SpikeMetaVisualFactory.GetIconSprite(kind), "icon_" + kind.ToString().ToLowerInvariant(), Vector4.zero, new Vector2(0.5f, 0.5f), 200f, true);
            }

            CopyMetaResourceTextureAsSprite("Assets/Resources/MetaUI/char_idle.png", "pose_idle", new Vector2(0.5f, 0.04f), upscaleCharacterSilhouette: true);
            CopyMetaResourceTextureAsSprite("Assets/Resources/MetaUI/char_spike_strong.png", "pose_spike", new Vector2(0.5f, 0.04f), upscaleCharacterSilhouette: true);
            CopyMetaResourceTextureAsSprite("Assets/Resources/MetaUI/char_jump.png", "pose_jump", new Vector2(0.5f, 0.04f), upscaleCharacterSilhouette: true);
            CopyMetaResourceTextureAsSprite("Assets/Resources/MetaUI/char_serve.png", "pose_serve", new Vector2(0.5f, 0.04f), upscaleCharacterSilhouette: true);
            CopyMetaResourceTextureAsSprite("Assets/Resources/MetaUI/char_opponent.png", "pose_opponent", new Vector2(0.5f, 0.04f), upscaleCharacterSilhouette: true);
            CopyMetaResourceTextureAsSprite("Assets/Resources/MetaUI/court_arena_1920.jpg", "arena_gym", new Vector2(0.5f, 0.5f), upscaleCharacterSilhouette: false);
            CopyMetaResourceTextureAsSprite("Assets/Resources/MetaUI/alt_arena_bg.jpg", "arena_stadium", new Vector2(0.5f, 0.5f), upscaleCharacterSilhouette: false);
            CopyMetaResourceTextureAsSprite("Assets/Resources/MetaUI/volleyball_icon.png", "volleyball_icon", new Vector2(0.5f, 0.5f), upscaleCharacterSilhouette: false);
        }
        finally
        {
            SpikeMetaVisualFactory.BypassPersistentSpriteLookup = false;
            ResetVisualFactoryCaches();
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
    }

    private static void SaveSpriteTextureToPng(Sprite tempSprite, string name, Vector4 border, Vector2 pivot, float ppu = 100f, bool forceOverwrite = false)
    {
        if (tempSprite == null || tempSprite.texture == null) return;
        string path = $"{SpritesFolder}/{name}.png";
        if ((!forceOverwrite || !tempSprite.texture.isReadable) && File.Exists(path) && AssetDatabase.LoadAssetAtPath<Sprite>(path) != null)
        {
            ConfigureSpriteImporter(path, border, pivot, ppu, uncompressed: true);
            return;
        }
        if (!tempSprite.texture.isReadable) return;
        byte[] png = tempSprite.texture.EncodeToPNG();
        File.WriteAllBytes(path, png);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        ConfigureSpriteImporter(path, border, pivot, ppu, uncompressed: true);
    }

    private static void CopyMetaResourceTextureAsSprite(string srcAssetPath, string destName, Vector2 pivot, bool upscaleCharacterSilhouette = false)
    {
        if (!File.Exists(srcAssetPath)) return;
        string ext = Path.GetExtension(srcAssetPath);
        string dstPath = $"{SpritesFolder}/{destName}{(upscaleCharacterSilhouette ? ".png" : ext)}";
        if (upscaleCharacterSilhouette)
        {
            byte[] raw = File.ReadAllBytes(srcAssetPath);
            var srcTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (srcTex.LoadImage(raw, markNonReadable: false))
            {
                StripBorderBakedBackdrop(srcTex);
                srcTex.wrapMode = TextureWrapMode.Clamp;
                srcTex.filterMode = FilterMode.Bilinear;
                int dstW = srcTex.width * 2;
                int dstH = srcTex.height * 2;
                var dstTex = new Texture2D(dstW, dstH, TextureFormat.RGBA32, false);
                var outPixels = new Color32[dstW * dstH];
                float invW = 1f / Mathf.Max(1, dstW - 1);
                float invH = 1f / Mathf.Max(1, dstH - 1);
                float du = 0.75f / srcTex.width;
                float dv = 0.75f / srcTex.height;

                for (int y = 0; y < dstH; y++)
                {
                    float v = y * invH;
                    for (int x = 0; x < dstW; x++)
                    {
                        float u = x * invW;
                        Color c = srcTex.GetPixelBilinear(u, v);
                        float sharpA = Mathf.SmoothStep(0.32f, 0.68f, c.a);
                        Color nL = srcTex.GetPixelBilinear(u - du, v);
                        Color nR = srcTex.GetPixelBilinear(u + du, v);
                        Color nD = srcTex.GetPixelBilinear(u, v - dv);
                        Color nU = srcTex.GetPixelBilinear(u, v + dv);
                        Color blur = (nL + nR + nD + nU) * 0.25f;
                        float r = Mathf.Clamp01(c.r + (c.r - blur.r) * 0.85f);
                        float g = Mathf.Clamp01(c.g + (c.g - blur.g) * 0.85f);
                        float b = Mathf.Clamp01(c.b + (c.b - blur.b) * 0.85f);
                        outPixels[y * dstW + x] = new Color32(
                            (byte)Mathf.RoundToInt(r * 255f),
                            (byte)Mathf.RoundToInt(g * 255f),
                            (byte)Mathf.RoundToInt(b * 255f),
                            (byte)Mathf.RoundToInt(sharpA * 255f));
                    }
                }
                dstTex.SetPixels32(outPixels);
                dstTex.Apply(false, false);
                File.WriteAllBytes(dstPath, dstTex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(dstTex);
                UnityEngine.Object.DestroyImmediate(srcTex);
                AssetDatabase.ImportAsset(dstPath, ImportAssetOptions.ForceSynchronousImport);
                ConfigureSpriteImporter(dstPath, Vector4.zero, pivot, 100f, uncompressed: true);
                return;
            }
            UnityEngine.Object.DestroyImmediate(srcTex);
        }

        string pngDstPath = $"{SpritesFolder}/{destName}.png";
        byte[] srcBytes = File.ReadAllBytes(srcAssetPath);
        var tmpTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (tmpTex.LoadImage(srcBytes, markNonReadable: false))
        {
            File.WriteAllBytes(pngDstPath, tmpTex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tmpTex);
            AssetDatabase.ImportAsset(pngDstPath, ImportAssetOptions.ForceSynchronousImport);
            ConfigureSpriteImporter(pngDstPath, Vector4.zero, pivot, 100f, uncompressed: destName == "volleyball_icon");
            return;
        }
        UnityEngine.Object.DestroyImmediate(tmpTex);
    }

    private static void StripBorderBakedBackdrop(Texture2D tex)
    {
        if (tex == null) return;
        int w = tex.width;
        int h = tex.height;
        Color32[] px = tex.GetPixels32();
        var visited = new bool[w * h];
        var queue = new Queue<int>(w * 4);

        void TrySeed(int idx)
        {
            if (visited[idx]) return;
            Color32 c = px[idx];
            if (c.a <= 24 || IsBackdropMattePixel(c))
            {
                visited[idx] = true;
                queue.Enqueue(idx);
            }
        }

        for (int x = 0; x < w; x++)
        {
            TrySeed(x);
            TrySeed((h - 1) * w + x);
        }
        for (int y = 0; y < h; y++)
        {
            TrySeed(y * w);
            TrySeed(y * w + (w - 1));
        }

        while (queue.Count > 0)
        {
            int cur = queue.Dequeue();
            px[cur] = new Color32(0, 0, 0, 0);
            int cx = cur % w;
            int cy = cur / w;

            if (cx > 0) TrySeed(cur - 1);
            if (cx + 1 < w) TrySeed(cur + 1);
            if (cy > 0) TrySeed(cur - w);
            if (cy + 1 < h) TrySeed(cur + w);
        }

        tex.SetPixels32(px);
        tex.Apply(false, false);
    }

    private static bool IsBackdropMattePixel(Color32 c)
    {
        return c.r >= 9 && c.r <= 24 &&
               c.g >= 11 && c.g <= 26 &&
               c.b >= 14 && c.b <= 30 &&
               Mathf.Abs((c.b - c.r) - 6) <= 6;
    }

    private static void ConfigureSpriteImporter(string assetPath, Vector4 border, Vector2 pivot, float ppu = 100f, bool uncompressed = true)
    {
        var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null) return;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = ppu;
        importer.spriteBorder = border;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.textureCompression = uncompressed
            ? TextureImporterCompression.Uncompressed
            : TextureImporterCompression.CompressedHQ;
        importer.maxTextureSize = 2048;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
        importer.anisoLevel = 4;

        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.Custom;
        settings.spritePivot = pivot;
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
    }

    // =========================================================================
    // PREFAB 1: TopHudBar.prefab — v0.2.0 FLOATING TRANSPARENT HUD + 4-ICON DOCK
    // =========================================================================
    private static GameObject BuildTopHudBarPrefab()
    {
        var rootGo = new GameObject("TopHudBar", typeof(RectTransform), typeof(SpikeTopHudBarView));
        var root = rootGo.GetComponent<RectTransform>();
        root.sizeDelta = new Vector2(1872f, 92f);

        // 1. Left Cluster: Home Account Level Pill OR Sub-Scene Pill Back + Scene Tag
        var homeGrp = SpikeMetaVisualFactory.CreateRect("HomeAccountGroup", root, new Vector2(0f, 0f), new Vector2(0.26f, 1f), Vector2.zero, Vector2.zero);
        var homePill = SpikeMetaVisualFactory.CreateFramedPanel("HomeAccountPill", homeGrp, new Color(0.055f, 0.065f, 0.088f, 0.90f), SpikeMetaVisualFactory.HairlineStrong, out _, pill: true, raycastTarget: false);
        homePill.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        homePill.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        homePill.rectTransform.pivot = new Vector2(0f, 0.5f);
        homePill.rectTransform.anchoredPosition = Vector2.zero;
        homePill.rectTransform.sizeDelta = new Vector2(346f, 76f);

        var ringRoot = SpikeMetaVisualFactory.CreateAnchoredRect("AccountLvRing", homePill.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(58f, 58f));
        var ringCore = SpikeMetaVisualFactory.CreateImage("Core", ringRoot, SpikeMetaVisualFactory.GetCircleFillSprite(), new Color(0.08f, 0.09f, 0.11f, 0.96f));
        SpikeMetaVisualFactory.StretchFull(ringCore.rectTransform, 3f);
        SpikeMetaVisualFactory.StretchFull(SpikeMetaVisualFactory.CreateImage("Track", ringRoot, SpikeMetaVisualFactory.GetRadialRingSprite(), new Color(0.94f, 0.71f, 0.30f, 0.30f)).rectTransform);
        var accRing = SpikeMetaVisualFactory.CreateImage("Fill", ringRoot, SpikeMetaVisualFactory.GetRadialRingSprite(), SpikeMetaVisualFactory.Gold);
        accRing.type = Image.Type.Filled;
        accRing.fillMethod = Image.FillMethod.Radial360;
        accRing.fillOrigin = (int)Image.Origin360.Top;
        accRing.fillClockwise = true;
        accRing.fillAmount = 0.64f;
        SpikeMetaVisualFactory.StretchFull(accRing.rectTransform);
        var accBadge = SpikeMetaVisualFactory.CreateText("Num", ringRoot, "01", 25, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleCenter, exactSize: true);
        SpikeMetaVisualFactory.StretchFull(accBadge.rectTransform);

        var accLabel = SpikeMetaVisualFactory.CreateText("AccountLvLabel", homePill.transform, "LV.01", 26, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.LowerLeft, exactSize: true);
        accLabel.rectTransform.anchorMin = new Vector2(0f, 0.48f);
        accLabel.rectTransform.anchorMax = new Vector2(0.56f, 0.94f);
        accLabel.rectTransform.offsetMin = new Vector2(80f, 0f);
        accLabel.rectTransform.offsetMax = Vector2.zero;

        var accExpDetail = SpikeMetaVisualFactory.CreateText("AccountExpDetail", homePill.transform, "0/500", 20, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.LowerRight, exactSize: true);
        accExpDetail.rectTransform.anchorMin = new Vector2(0.50f, 0.48f);
        accExpDetail.rectTransform.anchorMax = new Vector2(1f, 0.94f);
        accExpDetail.rectTransform.offsetMin = Vector2.zero;
        accExpDetail.rectTransform.offsetMax = new Vector2(-20f, 0f);

        var expTrack = SpikeMetaVisualFactory.CreateFramedPanel("AccExpTrack", homePill.transform, new Color(1f, 1f, 1f, 0.14f), new Color(1f, 1f, 1f, 0.08f), out _, pill: true, raycastTarget: false);
        expTrack.rectTransform.anchorMin = new Vector2(0f, 0f);
        expTrack.rectTransform.anchorMax = new Vector2(1f, 0f);
        expTrack.rectTransform.offsetMin = new Vector2(80f, 16f);
        expTrack.rectTransform.offsetMax = new Vector2(-20f, 28f);
        var accExpFill = SpikeMetaVisualFactory.CreateImage("AccExpFill", expTrack.transform, SpikeMetaVisualFactory.GetWhiteSprite(), SpikeMetaVisualFactory.Gold);
        accExpFill.rectTransform.anchorMin = Vector2.zero;
        accExpFill.rectTransform.anchorMax = new Vector2(0.45f, 1f);
        accExpFill.rectTransform.offsetMin = Vector2.zero;
        accExpFill.rectTransform.offsetMax = Vector2.zero;

        // Sub-Scene Nav Cluster: Pill Back Button + Concise Scene Pill
        var navGrp = SpikeMetaVisualFactory.CreateRect("SubSceneNavGroup", root, new Vector2(0f, 0f), new Vector2(0.26f, 1f), Vector2.zero, Vector2.zero);
        var backBtn = SpikeMetaVisualFactory.CreateStyledButton(
            "BackBtn", navGrp, "   HOME",
            new Color(0.055f, 0.065f, 0.088f, 0.92f), SpikeMetaVisualFactory.Gold, SpikeMetaVisualFactory.TextPrimary, 26,
            out var backBg, out _, out var backLbl, pill: true);
        backLbl.fontSize = 26;
        backBg.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        backBg.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        backBg.rectTransform.pivot = new Vector2(0f, 0.5f);
        backBg.rectTransform.anchoredPosition = Vector2.zero;
        backBg.rectTransform.sizeDelta = new Vector2(204f, 72f);
        NightTicketButtonFX.Attach(backBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);
        var backIc = SpikeMetaVisualFactory.CreateIcon("BackIcon", backBg.transform, MetaIconKind.Back, SpikeMetaVisualFactory.Gold, new Vector2(26f, 26f));
        backIc.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        backIc.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        backIc.rectTransform.pivot = new Vector2(0f, 0.5f);
        backIc.rectTransform.anchoredPosition = new Vector2(20f, 0f);

        var plaque = SpikeMetaVisualFactory.CreateFramedPanel("SceneTitlePlaque", navGrp, new Color(0.055f, 0.065f, 0.088f, 0.88f), SpikeMetaVisualFactory.HairlineSoft, out _, pill: true, raycastTarget: false);
        plaque.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        plaque.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        plaque.rectTransform.pivot = new Vector2(0f, 0.5f);
        plaque.rectTransform.anchoredPosition = new Vector2(214f, 0f);
        plaque.rectTransform.sizeDelta = new Vector2(180f, 60f);
        var titleTxt = SpikeMetaVisualFactory.CreateText("SceneTitle", plaque.transform, "SCENE", 24, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleCenter, exactSize: true);
        SpikeMetaVisualFactory.StretchFull(titleTxt.rectTransform, 10f);

        // 2. Center 4-Icon Floating Dock (Home | Scouting | Players | Bag)
        var centerDock = SpikeMetaVisualFactory.CreateFramedPanel(
            "CenterNavDock", root,
            new Color(0.052f, 0.062f, 0.084f, 0.92f),
            SpikeMetaVisualFactory.HairlineStrong,
            out _, pill: true, raycastTarget: false);
        centerDock.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        centerDock.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        centerDock.rectTransform.anchoredPosition = new Vector2(-56f, 0f);
        centerDock.rectTransform.sizeDelta = new Vector2(396f, 78f);

        Button homeTabBtn = BuildDockIconTab(centerDock.transform, "Dock_Home", -144f, MetaIconKind.Home, false, out Image homeIc, out GameObject homeBar, out _, out _);
        Button scoutTabBtn = BuildDockIconTab(centerDock.transform, "Dock_Scout", -48f, MetaIconKind.ScoutCard, false, out Image scoutIc, out GameObject scoutBar, out _, out _);
        Button playersTabBtn = BuildDockIconTab(centerDock.transform, "Dock_Players", 48f, MetaIconKind.Players, true, out Image playersIc, out GameObject playersBar, out GameObject playersPipObj, out Text playersPipTxt);
        Button bagTabBtn = BuildDockIconTab(centerDock.transform, "Dock_Bag", 144f, MetaIconKind.StoneCube, true, out Image bagIc, out GameObject bagBar, out GameObject bagPipObj, out Text bagPipTxt);

        // 3. Right Wallet Pills + Circular Gear Settings Button (zero text clutter!)
        float rx = 0f;
        var setBtn = SpikeMetaVisualFactory.CreateStyledButton(
            "SettingsBtn", root, string.Empty,
            new Color(0.055f, 0.065f, 0.088f, 0.92f), SpikeMetaVisualFactory.HairlineStrong, Color.white, 24,
            out var setBg, out _, out _, pill: true);
        setBg.rectTransform.anchorMin = new Vector2(1f, 0.5f);
        setBg.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        setBg.rectTransform.pivot = new Vector2(1f, 0.5f);
        setBg.rectTransform.anchoredPosition = new Vector2(rx, 0f);
        setBg.rectTransform.sizeDelta = new Vector2(76f, 76f);
        NightTicketButtonFX.Attach(setBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);
        var gear = SpikeMetaVisualFactory.CreateIcon("GearIcon", setBg.transform, MetaIconKind.Settings, SpikeMetaVisualFactory.Gold, new Vector2(38f, 38f));
        gear.rectTransform.anchoredPosition = Vector2.zero;
        rx -= 88f;

        Text diamondTxt = BuildHudResourcePill(root, "DiamondPill", MetaIconKind.Diamond, new Color32(155, 212, 245, 255), rx, 162f, true, out Button diamondBtn);
        rx -= 174f;
        Text goldTxt = BuildHudResourcePill(root, "GoldPill", MetaIconKind.Gold, SpikeMetaVisualFactory.Gold, rx, 178f, false, out _);
        rx -= 190f;
        Text expTxt = BuildHudResourcePill(root, "ExpPill", MetaIconKind.Exp, new Color32(132, 224, 176, 255), rx, 178f, false, out _);

        var view = rootGo.GetComponent<SpikeTopHudBarView>();
        view.AssignDockReferences(
            backLbl,
            homeTabBtn, homeIc, homeBar,
            scoutTabBtn, scoutIc, scoutBar,
            playersTabBtn, playersIc, playersBar, playersPipObj, playersPipTxt,
            bagTabBtn, bagIc, bagBar, bagPipObj, bagPipTxt);
        view.AssignEditorReferences(
            true, "HOME",
            homeGrp.gameObject, accBadge, accRing, accLabel, accExpDetail, accExpFill,
            navGrp.gameObject, backBtn, plaque.gameObject, titleTxt,
            expTxt, goldTxt, diamondBtn, diamondTxt, bagTabBtn, null, null, null, setBtn);

        BindClick(backBtn, view.OnClickBack, MetaUiSfxKind.Back);
        BindClick(homeTabBtn, view.OnClickOpenHome, MetaUiSfxKind.Tap);
        BindClick(scoutTabBtn, view.OnClickOpenShop, MetaUiSfxKind.Tap);
        BindClick(playersTabBtn, view.OnClickOpenPlayers, MetaUiSfxKind.Tap);
        BindClick(bagTabBtn, view.OnClickOpenInventory, MetaUiSfxKind.Tap);
        BindClick(diamondBtn, view.OnClickOpenShop, MetaUiSfxKind.Tap);
        BindClick(setBtn, view.OnClickOpenSettings, MetaUiSfxKind.Tap);

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(rootGo, TopHudPrefabPath);
        UnityEngine.Object.DestroyImmediate(rootGo);
        return saved;
    }

    private static Button BuildDockIconTab(
        Transform parent,
        string name,
        float xOffset,
        MetaIconKind iconKind,
        bool includeCountPip,
        out Image iconImg,
        out GameObject activeBarObj,
        out GameObject pipObj,
        out Text pipTxt)
    {
        var btn = SpikeMetaVisualFactory.CreateStyledButton(
            name, parent, string.Empty,
            new Color(1f, 1f, 1f, 0.02f), new Color(1f, 1f, 1f, 0f), Color.white, 20,
            out var bg, out _, out _, pill: true);
        bg.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        bg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        bg.rectTransform.anchoredPosition = new Vector2(xOffset, 0f);
        bg.rectTransform.sizeDelta = new Vector2(88f, 66f);

        iconImg = SpikeMetaVisualFactory.CreateIcon("Icon", bg.transform, iconKind, SpikeMetaVisualFactory.TextSecondary, new Vector2(36f, 36f));
        iconImg.rectTransform.anchoredPosition = new Vector2(0f, 2f);

        var bar = SpikeMetaVisualFactory.CreateImage("ActiveGoldBar", bg.transform, SpikeMetaVisualFactory.GetPillFillSprite(), SpikeMetaVisualFactory.Gold);
        bar.type = Image.Type.Sliced;
        bar.rectTransform.anchorMin = new Vector2(0.5f, 0f);
        bar.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        bar.rectTransform.pivot = new Vector2(0.5f, 0f);
        bar.rectTransform.anchoredPosition = new Vector2(0f, 4f);
        bar.rectTransform.sizeDelta = new Vector2(38f, 5f);
        activeBarObj = bar.gameObject;

        pipObj = null;
        pipTxt = null;
        if (includeCountPip)
        {
            var pip = SpikeMetaVisualFactory.CreateFramedPanel("CountPip", bg.transform, new Color(0.10f, 0.22f, 0.16f, 0.96f), SpikeMetaVisualFactory.Emerald, out _, pill: true, raycastTarget: false);
            pip.rectTransform.anchorMin = new Vector2(1f, 1f);
            pip.rectTransform.anchorMax = new Vector2(1f, 1f);
            pip.rectTransform.pivot = new Vector2(1f, 1f);
            pip.rectTransform.anchoredPosition = new Vector2(-4f, -4f);
            pip.rectTransform.sizeDelta = new Vector2(34f, 26f);
            pipTxt = SpikeMetaVisualFactory.CreateText("Num", pip.transform, "2", 18, FontStyle.Bold, SpikeMetaVisualFactory.Emerald, TextAnchor.MiddleCenter, exactSize: true);
            SpikeMetaVisualFactory.StretchFull(pipTxt.rectTransform);
            pipObj = pip.gameObject;
        }

        return btn;
    }

    private static Text BuildHudResourcePill(Transform parent, string name, MetaIconKind icon, Color accent, float rightX, float width, bool clickable, out Button btn)
    {
        btn = null;
        var pill = SpikeMetaVisualFactory.CreateFramedPanel(name, parent, new Color(0.055f, 0.065f, 0.088f, 0.90f), SpikeMetaVisualFactory.HairlineStrong, out _, pill: true, raycastTarget: clickable);
        pill.rectTransform.anchorMin = new Vector2(1f, 0.5f);
        pill.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        pill.rectTransform.pivot = new Vector2(1f, 0.5f);
        pill.rectTransform.anchoredPosition = new Vector2(rightX, 0f);
        pill.rectTransform.sizeDelta = new Vector2(width, 68f);
        if (clickable)
        {
            btn = pill.gameObject.AddComponent<Button>();
            btn.targetGraphic = pill;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            NightTicketButtonFX.Attach(btn, NightButtonEffectKind.Keycap3D, accent);
        }
        var ic = SpikeMetaVisualFactory.CreateIcon("Icon", pill.transform, icon, accent, new Vector2(30f, 30f));
        ic.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        ic.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        ic.rectTransform.pivot = new Vector2(0f, 0.5f);
        ic.rectTransform.anchoredPosition = new Vector2(16f, 0f);

        var txt = SpikeMetaVisualFactory.CreateText("Value", pill.transform, "0", 28, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleRight, exactSize: true);
        txt.rectTransform.anchorMin = Vector2.zero;
        txt.rectTransform.anchorMax = Vector2.one;
        txt.rectTransform.offsetMin = new Vector2(50f, 0f);
        txt.rectTransform.offsetMax = new Vector2(-18f, 0f);
        return txt;
    }

    // =========================================================================
    // PREFAB 2: SharedSystemModals.prefab — v0.2.0 LARGE TYPOGRAPHY
    // =========================================================================
    private static GameObject BuildSharedSystemModalsPrefab()
    {
        var rootGo = new GameObject("SharedSystemModals", typeof(RectTransform), typeof(SpikeSharedModalsPresenter));
        var root = rootGo.GetComponent<RectTransform>();
        root.sizeDelta = new Vector2(1920f, 1080f);
        var presenter = rootGo.GetComponent<SpikeSharedModalsPresenter>();

        // 1. Overlay_Settings_Modal
        var setRoot = SpikeMetaVisualFactory.CreateStretchRect("Overlay_Settings_Modal", root);
        SpikeMetaVisualFactory.StretchFull(SpikeMetaVisualFactory.CreateImage("Dim", setRoot, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.02f, 0.03f, 0.05f, 0.88f), true).rectTransform);
        var setCard = SpikeMetaVisualFactory.CreateFramedPanel("SettingsCard", setRoot, SpikeMetaVisualFactory.PanelModal96, SpikeMetaVisualFactory.HairlineStrong, out _);
        setCard.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        setCard.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        setCard.rectTransform.sizeDelta = new Vector2(780f, 580f);
        var setAnim = MetaModalEntranceAnimator.Attach(setCard.rectTransform, Vector2.zero);

        var setTitle = SpikeMetaVisualFactory.CreateText("Title", setCard.transform, "SETTINGS", 38, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleLeft, exactSize: true);
        setTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
        setTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
        setTitle.rectTransform.offsetMin = new Vector2(36f, -72f);
        setTitle.rectTransform.offsetMax = new Vector2(-96f, -18f);

        var closeX = SpikeMetaVisualFactory.CreateStyledButton("CloseX", setCard.transform, "✕", SpikeMetaVisualFactory.PanelCharcoal, SpikeMetaVisualFactory.HairlineStrong, Color.white, 26, out var cxBg, out _, out _, pill: true);
        cxBg.rectTransform.anchorMin = new Vector2(1f, 1f);
        cxBg.rectTransform.anchorMax = new Vector2(1f, 1f);
        cxBg.rectTransform.pivot = new Vector2(1f, 1f);
        cxBg.rectTransform.anchoredPosition = new Vector2(-28f, -18f);
        cxBg.rectTransform.sizeDelta = new Vector2(56f, 56f);

        Slider bgmSld = BuildSerializedAudioRow(setCard.transform, "BGM", "BGM", -92f, out Image bgmFill, out Text bgmPct, out Button bgmMuteBtn, out Image bgmMuteBg, out Image bgmMuteBorder, out Text bgmMuteTxt);
        Slider sfxSld = BuildSerializedAudioRow(setCard.transform, "SFX", "SFX", -196f, out Image sfxFill, out Text sfxPct, out Button sfxMuteBtn, out Image sfxMuteBg, out Image sfxMuteBorder, out Text sfxMuteTxt);

        var ctrlLbl = SpikeMetaVisualFactory.CreateText("CtrlLbl", setCard.transform, "INPUT", 28, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.MiddleLeft, exactSize: true);
        ctrlLbl.rectTransform.anchorMin = new Vector2(0f, 1f);
        ctrlLbl.rectTransform.anchorMax = new Vector2(0.42f, 1f);
        ctrlLbl.rectTransform.offsetMin = new Vector2(36f, -372f);
        ctrlLbl.rectTransform.offsetMax = new Vector2(0f, -308f);

        var inputBtn = SpikeMetaVisualFactory.CreateStyledButton("InputToggle", setCard.transform, "TOUCH + KEYS", SpikeMetaVisualFactory.PanelCharcoal, SpikeMetaVisualFactory.Cyan, SpikeMetaVisualFactory.Cyan, 26, out var inputBg, out _, out var inputTxt);
        inputTxt.fontSize = 26;
        inputBg.rectTransform.anchorMin = new Vector2(1f, 1f);
        inputBg.rectTransform.anchorMax = new Vector2(1f, 1f);
        inputBg.rectTransform.pivot = new Vector2(1f, 1f);
        inputBg.rectTransform.anchoredPosition = new Vector2(-36f, -308f);
        inputBg.rectTransform.sizeDelta = new Vector2(360f, 62f);

        var rstBtn = SpikeMetaVisualFactory.CreateStyledButton("ResetSaveDataBtn", setCard.transform, "RESET SAVE", SpikeMetaVisualFactory.CrimsonDisabledSurface, SpikeMetaVisualFactory.Crimson, SpikeMetaVisualFactory.Crimson, 26, out var rstBg, out _, out var rstLbl);
        rstLbl.fontSize = 26;
        rstBg.rectTransform.anchorMin = new Vector2(0f, 0f);
        rstBg.rectTransform.anchorMax = new Vector2(0f, 0f);
        rstBg.rectTransform.pivot = new Vector2(0f, 0f);
        rstBg.rectTransform.anchoredPosition = new Vector2(36f, 28f);
        rstBg.rectTransform.sizeDelta = new Vector2(280f, 72f);

        var saveBtn = SpikeMetaVisualFactory.CreateStyledButton("SaveAndCloseBtn", setCard.transform, "DONE", SpikeMetaVisualFactory.Gold, SpikeMetaVisualFactory.GoldBright, SpikeMetaVisualFactory.TicketInk, 30, out var svBg, out _, out var svLbl);
        svLbl.fontSize = 30;
        svBg.rectTransform.anchorMin = new Vector2(1f, 0f);
        svBg.rectTransform.anchorMax = new Vector2(1f, 0f);
        svBg.rectTransform.pivot = new Vector2(1f, 0f);
        svBg.rectTransform.anchoredPosition = new Vector2(-36f, 28f);
        svBg.rectTransform.sizeDelta = new Vector2(380f, 72f);
        NightTicketButtonFX.Attach(saveBtn, NightButtonEffectKind.FoilWave, SpikeMetaVisualFactory.Gold);
        setRoot.gameObject.SetActive(false);

        BuildSimpleDialogModal(root, "Modal_Resource_Warning", SpikeMetaVisualFactory.Crimson, "NEED RESOURCES", "CLOSE", "GO",
            out RectTransform warnRoot, out MetaModalEntranceAnimator warnAnim, out Text warnTitle, out Text warnBody, out Button warnCancel, out Button warnPrimary, out Text warnPrimLbl);

        BuildSimpleDialogModal(root, "Modal_Confirm_Dialog", SpikeMetaVisualFactory.Gold, "CONFIRM", "CANCEL", "CONFIRM",
            out RectTransform confRoot, out MetaModalEntranceAnimator confAnim, out Text confTitle, out Text confBody, out Button confCancel, out Button confAccept, out Text confAccLbl);

        BuildSimpleDialogModal(root, "Modal_Account_LevelUp", SpikeMetaVisualFactory.Cyan, "LEVEL UP!", "OK", null,
            out RectTransform lvRoot, out MetaModalEntranceAnimator lvAnim, out Text lvTitle, out Text lvBody, out Button lvCont, out _, out _);

        presenter.AssignEditorReferences(
            setRoot, setAnim, closeX,
            bgmSld, bgmFill, bgmPct, bgmMuteBtn, bgmMuteBg, bgmMuteBorder, bgmMuteTxt,
            sfxSld, sfxFill, sfxPct, sfxMuteBtn, sfxMuteBg, sfxMuteBorder, sfxMuteTxt,
            inputBtn, inputBg, inputTxt, rstBtn, saveBtn,
            warnRoot, warnAnim, warnTitle, warnBody, warnCancel, warnPrimary, warnPrimLbl,
            confRoot, confAnim, confTitle, confBody, confCancel, confAccept, confAccLbl,
            lvRoot, lvAnim, lvTitle, lvBody, lvCont);

        UnityEventTools.AddPersistentListener(bgmSld.onValueChanged, presenter.OnBgmSliderValueChanged);
        UnityEventTools.AddPersistentListener(sfxSld.onValueChanged, presenter.OnSfxSliderValueChanged);
        BindClick(closeX, presenter.SaveAndCloseSettings, MetaUiSfxKind.Back);
        BindClick(bgmMuteBtn, presenter.ToggleBgmMute);
        BindClick(sfxMuteBtn, presenter.ToggleSfxMute);
        BindClick(inputBtn, presenter.ToggleControlScheme);
        BindClick(rstBtn, presenter.PromptResetSaveData, MetaUiSfxKind.Back);
        BindClick(saveBtn, presenter.SaveAndCloseSettings, MetaUiSfxKind.Primary);

        BindClick(warnCancel, presenter.CloseWarningModal, MetaUiSfxKind.Back);
        BindClick(warnPrimary, presenter.ExecuteWarningPrimaryAction, MetaUiSfxKind.Primary);
        BindClick(confCancel, presenter.CloseConfirmModal, MetaUiSfxKind.Back);
        BindClick(confAccept, presenter.ExecuteConfirmAction, MetaUiSfxKind.Primary);
        BindClick(lvCont, presenter.CloseLevelUpModal, MetaUiSfxKind.Primary);

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(rootGo, SharedModalsPrefabPath);
        UnityEngine.Object.DestroyImmediate(rootGo);
        return saved;
    }

    private static Slider BuildSerializedAudioRow(
        Transform parent,
        string key,
        string header,
        float topY,
        out Image fillImg,
        out Text pctTxt,
        out Button muteBtn,
        out Image muteBg,
        out Image muteBorder,
        out Text muteLbl)
    {
        var row = SpikeMetaVisualFactory.CreateRect($"Slider_{key}", parent, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(36f, topY - 90f), new Vector2(-36f, topY));
        var lbl = SpikeMetaVisualFactory.CreateText("Lbl", row, header, 28, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.MiddleLeft, exactSize: true);
        lbl.rectTransform.anchorMin = new Vector2(0f, 1f);
        lbl.rectTransform.anchorMax = new Vector2(0.55f, 1f);
        lbl.rectTransform.offsetMin = new Vector2(0f, -44f);
        lbl.rectTransform.offsetMax = Vector2.zero;

        muteBtn = SpikeMetaVisualFactory.CreateStyledButton($"{key}MuteToggle", row, "ON", new Color(0.06f, 0.72f, 0.50f, 0.22f), SpikeMetaVisualFactory.Emerald, SpikeMetaVisualFactory.Emerald, 24, out muteBg, out muteBorder, out muteLbl, pill: true);
        muteLbl.fontSize = 24;
        muteBg.rectTransform.anchorMin = new Vector2(1f, 1f);
        muteBg.rectTransform.anchorMax = new Vector2(1f, 1f);
        muteBg.rectTransform.pivot = new Vector2(1f, 1f);
        muteBg.rectTransform.anchoredPosition = Vector2.zero;
        muteBg.rectTransform.sizeDelta = new Vector2(126f, 44f);

        pctTxt = SpikeMetaVisualFactory.CreateText("Pct", row, "80%", 26, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleRight, exactSize: true);
        pctTxt.rectTransform.anchorMin = new Vector2(1f, 1f);
        pctTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
        pctTxt.rectTransform.pivot = new Vector2(1f, 1f);
        pctTxt.rectTransform.anchoredPosition = new Vector2(-140f, 0f);
        pctTxt.rectTransform.sizeDelta = new Vector2(96f, 44f);

        var sGo = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
        sGo.transform.SetParent(row, false);
        var sRt = sGo.GetComponent<RectTransform>();
        sRt.anchorMin = new Vector2(0f, 1f);
        sRt.anchorMax = new Vector2(1f, 1f);
        sRt.offsetMin = new Vector2(0f, -86f);
        sRt.offsetMax = new Vector2(0f, -48f);

        var trk = SpikeMetaVisualFactory.CreateImage("Track", sRt, SpikeMetaVisualFactory.GetPillFillSprite(), new Color(1f, 1f, 1f, 0.16f), true);
        trk.type = Image.Type.Sliced;
        trk.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        trk.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        trk.rectTransform.sizeDelta = new Vector2(0f, 16f);

        var fillArea = SpikeMetaVisualFactory.CreateStretchRect("FillArea", sRt, 0f, 8f, 0f, 8f);
        fillImg = SpikeMetaVisualFactory.CreateImage("Fill", fillArea, SpikeMetaVisualFactory.GetPillFillSprite(), SpikeMetaVisualFactory.Gold);
        fillImg.type = Image.Type.Sliced;
        SpikeMetaVisualFactory.StretchFull(fillImg.rectTransform);

        var hArea = SpikeMetaVisualFactory.CreateStretchRect("HandleArea", sRt, 12f, 0f, 12f, 0f);
        var handle = SpikeMetaVisualFactory.CreateImage("Handle", hArea, SpikeMetaVisualFactory.GetCircleFillSprite(), Color.white, true);
        handle.rectTransform.sizeDelta = new Vector2(34f, 34f);

        var sld = sGo.GetComponent<Slider>();
        sld.minValue = 0f;
        sld.maxValue = 1f;
        sld.value = 0.8f;
        sld.fillRect = fillImg.rectTransform;
        sld.handleRect = handle.rectTransform;
        sld.targetGraphic = handle;
        return sld;
    }

    private static void BuildSimpleDialogModal(
        Transform parent,
        string name,
        Color accent,
        string defaultTitle,
        string closeLabel,
        string primaryLabel,
        out RectTransform modalRoot,
        out MetaModalEntranceAnimator anim,
        out Text titleTxt,
        out Text bodyTxt,
        out Button closeBtn,
        out Button primaryBtn,
        out Text primaryBtnLbl)
    {
        modalRoot = SpikeMetaVisualFactory.CreateStretchRect(name, parent);
        SpikeMetaVisualFactory.StretchFull(SpikeMetaVisualFactory.CreateImage("Dim", modalRoot, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.02f, 0.03f, 0.05f, 0.88f), true).rectTransform);

        var card = SpikeMetaVisualFactory.CreateFramedPanel("DialogCard", modalRoot, SpikeMetaVisualFactory.PanelModal96, accent, out _);
        card.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        card.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        card.rectTransform.sizeDelta = new Vector2(720f, 430f);
        anim = MetaModalEntranceAnimator.Attach(card.rectTransform, Vector2.zero);

        titleTxt = SpikeMetaVisualFactory.CreateText("Title", card.transform, defaultTitle, 36, FontStyle.Bold, accent, TextAnchor.MiddleCenter, exactSize: true);
        titleTxt.rectTransform.anchorMin = new Vector2(0f, 1f);
        titleTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
        titleTxt.rectTransform.offsetMin = new Vector2(28f, -80f);
        titleTxt.rectTransform.offsetMax = new Vector2(-28f, -20f);

        bodyTxt = SpikeMetaVisualFactory.CreateText("Body", card.transform, string.Empty, 26, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleCenter, wrap: true, exactSize: true);
        bodyTxt.lineSpacing = 1.3f;
        bodyTxt.rectTransform.anchorMin = new Vector2(0f, 0.28f);
        bodyTxt.rectTransform.anchorMax = new Vector2(1f, 0.78f);
        bodyTxt.rectTransform.offsetMin = new Vector2(36f, 0f);
        bodyTxt.rectTransform.offsetMax = new Vector2(-36f, 0f);

        closeBtn = SpikeMetaVisualFactory.CreateStyledButton("CloseBtn", card.transform, closeLabel, SpikeMetaVisualFactory.PanelCharcoal, SpikeMetaVisualFactory.HairlineStrong, Color.white, 28, out var cBg, out _, out var cLbl);
        cLbl.fontSize = 28;
        cBg.rectTransform.anchorMin = new Vector2(primaryLabel != null ? 0f : 0.5f, 0f);
        cBg.rectTransform.anchorMax = new Vector2(primaryLabel != null ? 0f : 0.5f, 0f);
        cBg.rectTransform.pivot = new Vector2(primaryLabel != null ? 0f : 0.5f, 0f);
        cBg.rectTransform.anchoredPosition = new Vector2(primaryLabel != null ? 36f : 0f, 26f);
        cBg.rectTransform.sizeDelta = new Vector2(290f, 68f);

        primaryBtn = null;
        primaryBtnLbl = null;
        if (primaryLabel != null)
        {
            primaryBtn = SpikeMetaVisualFactory.CreateStyledButton("PrimaryBtn", card.transform, primaryLabel, SpikeMetaVisualFactory.Gold, SpikeMetaVisualFactory.GoldBright, SpikeMetaVisualFactory.TicketInk, 28, out var pBg, out _, out primaryBtnLbl);
            primaryBtnLbl.fontSize = 28;
            pBg.rectTransform.anchorMin = new Vector2(1f, 0f);
            pBg.rectTransform.anchorMax = new Vector2(1f, 0f);
            pBg.rectTransform.pivot = new Vector2(1f, 0f);
            pBg.rectTransform.anchoredPosition = new Vector2(-36f, 26f);
            pBg.rectTransform.sizeDelta = new Vector2(310f, 68f);
        }

        modalRoot.gameObject.SetActive(false);
    }

    private static void RegisterAllScenesInBuildSettings()
    {
        string[] orderedPaths =
        {
            MainMenuScenePath,
            PvECampaignScenePath,
            PvPArenaScenePath,
            ShopScoutingScenePath,
            PlayerManagementScenePath,
            PlayerUpgradeScenePath,
            InventoryVaultScenePath,
            GameplayScenePath
        };

        var buildScenes = new List<EditorBuildSettingsScene>(orderedPaths.Length);
        for (int i = 0; i < orderedPaths.Length; i++)
        {
            if (File.Exists(orderedPaths[i]))
            {
                buildScenes.Add(new EditorBuildSettingsScene(orderedPaths[i], true));
            }
        }
        EditorBuildSettings.scenes = buildScenes.ToArray();
    }
}

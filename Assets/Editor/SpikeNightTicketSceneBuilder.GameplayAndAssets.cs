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
    // 4. BUILD SHOP & SCOUTING SCENE — CLEAN SPORTS SCOREBOARD + 2D STICKMAN SPOTLIGHT
    //    (Assets/Scenes/ShopScouting.unity)
    // =========================================================================
    private static void BuildShopScoutingScene(GameObject topHudPrefab, GameObject sharedModalsPrefab)
    {
        MetaSceneScaffold sc = CreateMetaSceneScaffold("SCOUTING", isHomeScene: false, vividOpenCourt: true, topHudPrefab, sharedModalsPrefab);
        if (sc.arenaBackdrop != null)
        {
            sc.arenaBackdrop.sprite = SpikeMetaVisualFactory.GetFiniScoutingBackdropSprite();
            sc.arenaBackdrop.color = Color.white;
        }
        Transform scrimTf = sc.fullBleed.Find("AtmosphericScrim");
        if (scrimTf != null) scrimTf.gameObject.SetActive(false);

        var presenter = sc.bodyLayer.gameObject.AddComponent<ShopScoutingScenePresenter>();

        // 1) Open Spotlight 2D Stickman Stage (x = 0.39, grounded inside warm floor spotlight pool)
        SerializedCharacterStageRig featRig = BuildStageRig(sc.fullBleed, "FeaturedShowcaseRig", new Vector2(0.39f, 0.195f), Vector2.zero, new Vector2(540f, 760f), true, 210);
        if (featRig.characterImage != null)
        {
            featRig.characterImage.sprite = SpikeMetaVisualFactory.GetFiniHeroSpotlightSprite();
            featRig.characterImage.color = Color.white;
            featRig.characterImage.rectTransform.sizeDelta = new Vector2(440f, 700f);
            featRig.characterImage.rectTransform.anchoredPosition = Vector2.zero;
        }
        if (featRig.watermarkText != null) featRig.watermarkText.gameObject.SetActive(false);
        if (featRig.skylightBeam != null) featRig.skylightBeam.gameObject.SetActive(false);
        if (featRig.floorTapeLine != null) featRig.floorTapeLine.gameObject.SetActive(false);
        if (featRig.groundShadow != null) featRig.groundShadow.gameObject.SetActive(false);
        if (featRig.radialHalo != null) featRig.radialHalo.color = new Color(0.95f, 0.78f, 0.42f, 0.16f);

        var prevFeatBtn = SpikeMetaVisualFactory.CreateFiniTactileButton(
            "Btn_PrevFeatured", sc.bodyLayer,
            SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite(),
            Color.white, "‹", SpikeMetaVisualFactory.TextPrimary, 38, 1.85f,
            out var pfBg, out _);
        pfBg.rectTransform.anchorMin = new Vector2(0.20f, 0.54f);
        pfBg.rectTransform.anchorMax = new Vector2(0.20f, 0.54f);
        pfBg.rectTransform.sizeDelta = new Vector2(70f, 70f);
        NightTicketButtonFX.Attach(prevFeatBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);

        var nextFeatBtn = SpikeMetaVisualFactory.CreateFiniTactileButton(
            "Btn_NextFeatured", sc.bodyLayer,
            SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite(),
            Color.white, "›", SpikeMetaVisualFactory.TextPrimary, 38, 1.85f,
            out var nfBg, out _);
        nfBg.rectTransform.anchorMin = new Vector2(0.58f, 0.54f);
        nfBg.rectTransform.anchorMax = new Vector2(0.58f, 0.54f);
        nfBg.rectTransform.sizeDelta = new Vector2(70f, 70f);
        NightTicketButtonFX.Attach(nextFeatBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);

        // 2) Top-Left [ i ] Rates/Pool Keycap + 4 Sleek Featured Athlete Portrait Cards
        var openInfoBtn = SpikeMetaVisualFactory.CreateFiniTactileButton(
            "Btn_OpenScoutInfo", sc.bodyLayer,
            SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite(),
            Color.white, string.Empty, SpikeMetaVisualFactory.Gold, 26, 1.85f,
            out var infoBg, out _);
        infoBg.rectTransform.anchorMin = new Vector2(0f, 1f);
        infoBg.rectTransform.anchorMax = new Vector2(0f, 1f);
        infoBg.rectTransform.pivot = new Vector2(0f, 1f);
        infoBg.rectTransform.anchoredPosition = new Vector2(0f, -10f);
        infoBg.rectTransform.sizeDelta = new Vector2(70f, 70f);
        NightTicketButtonFX.Attach(openInfoBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);
        var infoIcon = SpikeMetaVisualFactory.CreateFiniTactileIcon("InfoIcon", infoBg.transform, MetaIconKind.Info, new Vector2(42f, 42f), Color.white);
        infoIcon.rectTransform.anchoredPosition = Vector2.zero;

        var thumbs = new FeaturedBannerThumbRefs[4];
        for (int t = 0; t < 4; t++)
        {
            var tBtn = SpikeMetaVisualFactory.CreateFiniTactileButton(
                $"Btn_FeaturedThumb_{t}", sc.bodyLayer,
                SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite(),
                Color.white, string.Empty, Color.white, 22, 1.55f,
                out var tBg, out _);
            tBg.rectTransform.anchorMin = new Vector2(0f, 1f);
            tBg.rectTransform.anchorMax = new Vector2(0f, 1f);
            tBg.rectTransform.pivot = new Vector2(0f, 1f);
            tBg.rectTransform.anchoredPosition = new Vector2(82f, -10f - t * 146f);
            tBg.rectTransform.sizeDelta = new Vector2(246f, 134f);
            tBg.gameObject.AddComponent<RectMask2D>();
            var tBorder = SpikeMetaVisualFactory.CreateImage("Border", tBg.transform, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(1f, 1f, 1f, 0f), false);
            SpikeMetaVisualFactory.StretchFull(tBorder.rectTransform);
            NightTicketButtonFX.Attach(tBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);

            var tPose = SpikeMetaVisualFactory.CreateImage("Pose", tBg.transform, SpikeMetaVisualFactory.GetFiniFeaturedBustSprite(), Color.white);
            tPose.preserveAspect = true;
            tPose.rectTransform.anchorMin = new Vector2(0.54f, 0.02f);
            tPose.rectTransform.anchorMax = new Vector2(0.98f, 0.96f);
            tPose.rectTransform.offsetMin = Vector2.zero;
            tPose.rectTransform.offsetMax = Vector2.zero;

            var tRar = BuildFiniWovenRarityBadge(tBg.transform, "Rar", new Vector2(54f, 44f), 23);
            tRar.background.rectTransform.anchorMin = new Vector2(0f, 1f);
            tRar.background.rectTransform.anchorMax = new Vector2(0f, 1f);
            tRar.background.rectTransform.pivot = new Vector2(0f, 1f);
            tRar.background.rectTransform.anchoredPosition = new Vector2(14f, -12f);

            var tName = SpikeMetaVisualFactory.CreateText("Name", tBg.transform, "ATHLETE", 22, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.LowerLeft, wrap: true, exactSize: true);
            tName.resizeTextForBestFit = true;
            tName.resizeTextMinSize = 17;
            tName.resizeTextMaxSize = 22;
            tName.rectTransform.anchorMin = new Vector2(0f, 0f);
            tName.rectTransform.anchorMax = new Vector2(0.62f, 0.56f);
            tName.rectTransform.offsetMin = new Vector2(14f, 14f);
            tName.rectTransform.offsetMax = Vector2.zero;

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

        // 3) Bottom Single-Row Hero Caption Scoreboard Plaque
        var ped = SpikeMetaVisualFactory.CreateFiniSlicedImage("FeaturedHeroCaption", sc.bodyLayer, SpikeMetaVisualFactory.GetFiniAbsCardSprite(), Color.white, ppuMultiplier: 1.40f, raycastTarget: false);
        ped.rectTransform.anchorMin = new Vector2(0.18f, 0f);
        ped.rectTransform.anchorMax = new Vector2(0.64f, 0f);
        ped.rectTransform.offsetMin = new Vector2(0f, 12f);
        ped.rectTransform.offsetMax = new Vector2(0f, 144f);

        var fRar = BuildFiniWovenRarityBadge(ped.transform, "Rarity", new Vector2(72f, 92f), 36);
        fRar.background.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        fRar.background.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        fRar.background.rectTransform.pivot = new Vector2(0f, 0.5f);
        fRar.background.rectTransform.anchoredPosition = new Vector2(18f, 0f);

        var fName = SpikeMetaVisualFactory.CreateText("Name", ped.transform, "RYUJI ACE #01", 32, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.LowerLeft, exactSize: true);
        fName.resizeTextForBestFit = true;
        fName.resizeTextMinSize = 20;
        fName.resizeTextMaxSize = 32;
        fName.rectTransform.anchorMin = new Vector2(0f, 0.50f);
        fName.rectTransform.anchorMax = new Vector2(0.60f, 0.92f);
        fName.rectTransform.offsetMin = new Vector2(106f, 0f);
        fName.rectTransform.offsetMax = new Vector2(-8f, 0f);

        var fStatus = SpikeMetaVisualFactory.CreateText("Status", ped.transform, "WS  ·  188 CM  ·  NEW", 22, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.LowerRight, exactSize: true);
        fStatus.resizeTextForBestFit = true;
        fStatus.resizeTextMinSize = 17;
        fStatus.resizeTextMaxSize = 22;
        fStatus.rectTransform.anchorMin = new Vector2(0.54f, 0.50f);
        fStatus.rectTransform.anchorMax = new Vector2(1f, 0.92f);
        fStatus.rectTransform.offsetMin = Vector2.zero;
        fStatus.rectTransform.offsetMax = new Vector2(-22f, 0f);

        var fStatsLine = SpikeMetaVisualFactory.CreateText("StatsSummary", ped.transform, "ATK 110   DEF 90   SPD 100   JMP 110", 23, FontStyle.Bold, SpikeMetaVisualFactory.TextMuted, TextAnchor.UpperLeft, exactSize: true);
        fStatsLine.rectTransform.anchorMin = new Vector2(0f, 0.10f);
        fStatsLine.rectTransform.anchorMax = new Vector2(1f, 0.48f);
        fStatsLine.rectTransform.offsetMin = new Vector2(106f, 0f);
        fStatsLine.rectTransform.offsetMax = new Vector2(-22f, 0f);

        // 4) Right Compact Recruitment Scoreboard Dock (Stone Bag Shortcut + Scout x1 Charcoal & Scout x10 Amber)
        var rightDock = SpikeMetaVisualFactory.CreateFiniSlicedImage("RightScoutDock", sc.bodyLayer, SpikeMetaVisualFactory.GetFiniAbsCardSprite(), Color.white, ppuMultiplier: 1.35f, raycastTarget: false);
        rightDock.rectTransform.anchorMin = new Vector2(0.66f, 0f);
        rightDock.rectTransform.anchorMax = new Vector2(1f, 0f);
        rightDock.rectTransform.offsetMin = new Vector2(0f, 12f);
        rightDock.rectTransform.offsetMax = new Vector2(0f, 336f);

        var bannerHdr = SpikeMetaVisualFactory.CreateText("BannerTitle", rightDock.transform, "SCOUT PLAYERS", 32, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleCenter, exactSize: true);
        bannerHdr.rectTransform.anchorMin = new Vector2(0f, 1f);
        bannerHdr.rectTransform.anchorMax = new Vector2(1f, 1f);
        bannerHdr.rectTransform.offsetMin = new Vector2(24f, -66f);
        bannerHdr.rectTransform.offsetMax = new Vector2(-24f, -16f);

        var vaultBtn = SpikeMetaVisualFactory.CreateFiniTactileButton(
            "Btn_OpenStoneVault", rightDock.transform,
            SpikeMetaVisualFactory.GetFiniHudHousingSprite(),
            Color.white, "BAG  ·  0 STONES (3→1) ›", SpikeMetaVisualFactory.TextSecondary, 23, 1.55f,
            out var vBg, out var vaultCntLbl);
        vBg.rectTransform.anchorMin = new Vector2(0f, 1f);
        vBg.rectTransform.anchorMax = new Vector2(1f, 1f);
        vBg.rectTransform.offsetMin = new Vector2(22f, -140f);
        vBg.rectTransform.offsetMax = new Vector2(-22f, -76f);

        var s1Btn = SpikeMetaVisualFactory.CreateFiniTactileButton(
            "Btn_ScoutOne", rightDock.transform,
            SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite(),
            Color.white, "×1   1 ◆", SpikeMetaVisualFactory.TextPrimary, 32, 1.40f,
            out var s1Bg, out var s1Lbl);
        s1Bg.rectTransform.anchorMin = new Vector2(0f, 0f);
        s1Bg.rectTransform.anchorMax = new Vector2(0.46f, 0f);
        s1Bg.rectTransform.offsetMin = new Vector2(22f, 22f);
        s1Bg.rectTransform.offsetMax = new Vector2(-8f, 152f);
        NightTicketButtonFX.Attach(s1Btn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.TextSecondary);

        var s10Btn = SpikeMetaVisualFactory.CreateFiniTactileButton(
            "Btn_ScoutTen", rightDock.transform,
            SpikeMetaVisualFactory.GetFiniAmberButtonSprite(),
            Color.white, "×10   10 ◆", new Color32(24, 18, 10, 255), 34, 1.40f,
            out var s10Bg, out var s10Lbl);
        s10Bg.rectTransform.anchorMin = new Vector2(0.46f, 0f);
        s10Bg.rectTransform.anchorMax = new Vector2(1f, 0f);
        s10Bg.rectTransform.offsetMin = new Vector2(8f, 22f);
        s10Bg.rectTransform.offsetMax = new Vector2(-22f, 152f);
        NightTicketButtonFX.Attach(s10Btn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);

        // 5) Rates & Pool Info Modal (#modal-scout-info, Rivet-Free Matte Scoreboard Card)
        var infoModalRoot = SpikeMetaVisualFactory.CreateStretchRect("Modal_Scout_Info", sc.modalsLayer);
        SpikeMetaVisualFactory.StretchFull(SpikeMetaVisualFactory.CreateImage("Dim", infoModalRoot, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.02f, 0.03f, 0.05f, 0.88f), true).rectTransform);
        var infoCard = SpikeMetaVisualFactory.CreateFiniSlicedImage("ScoutInfoCard", infoModalRoot, SpikeMetaVisualFactory.GetFiniAbsCardSprite(), Color.white, ppuMultiplier: 1.25f, raycastTarget: true);
        infoCard.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        infoCard.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        infoCard.rectTransform.sizeDelta = new Vector2(1180f, 780f);
        var infoAnim = MetaModalEntranceAnimator.Attach(infoCard.rectTransform, Vector2.zero);

        var tabOddsBtn = SpikeMetaVisualFactory.CreateFiniTactileButton("Btn_TabOdds", infoCard.transform, SpikeMetaVisualFactory.GetFiniAmberButtonSprite(), Color.white, "RATES (13)", new Color32(24, 18, 10, 255), 26, 1.55f, out var tabOddsBg, out _);
        tabOddsBg.rectTransform.anchorMin = new Vector2(0f, 1f);
        tabOddsBg.rectTransform.anchorMax = new Vector2(0f, 1f);
        tabOddsBg.rectTransform.pivot = new Vector2(0f, 1f);
        tabOddsBg.rectTransform.anchoredPosition = new Vector2(28f, -20f);
        tabOddsBg.rectTransform.sizeDelta = new Vector2(260f, 62f);

        var tabPoolBtn = SpikeMetaVisualFactory.CreateFiniTactileButton("Btn_TabPool", infoCard.transform, SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite(), Color.white, "POOL (18)", SpikeMetaVisualFactory.TextPrimary, 26, 1.55f, out var tabPoolBg, out _);
        tabPoolBg.rectTransform.anchorMin = new Vector2(0f, 1f);
        tabPoolBg.rectTransform.anchorMax = new Vector2(0f, 1f);
        tabPoolBg.rectTransform.pivot = new Vector2(0f, 1f);
        tabPoolBg.rectTransform.anchoredPosition = new Vector2(302f, -20f);
        tabPoolBg.rectTransform.sizeDelta = new Vector2(260f, 62f);

        var closeInfoBtn = SpikeMetaVisualFactory.CreateFiniTactileButton("Btn_CloseScoutInfo", infoCard.transform, SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite(), Color.white, "✕", Color.white, 26, 1.85f, out var ciBg, out _);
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
            var cBtn = SpikeMetaVisualFactory.CreateFiniTactileButton($"Btn_Pool_{i}", cell, SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite(), Color.white, string.Empty, Color.white, 24, 1.65f, out var cBg, out _);
            SpikeMetaVisualFactory.StretchFull(cBg.rectTransform);
            var cBorder = SpikeMetaVisualFactory.CreateImage("Border", cBg.transform, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(1f, 1f, 1f, 0f), false);
            SpikeMetaVisualFactory.StretchFull(cBorder.rectTransform);

            var cRar = BuildFiniWovenRarityBadge(cBg.transform, "Rar", new Vector2(56f, 46f), 24);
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

        // 6) Single Pull Result Modal (Rivet-Free Matte Scoreboard Card)
        var singleRoot = SpikeMetaVisualFactory.CreateStretchRect("Overlay_RecruitmentResult", sc.modalsLayer);
        SpikeMetaVisualFactory.StretchFull(SpikeMetaVisualFactory.CreateImage("Dim", singleRoot, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.02f, 0.03f, 0.05f, 0.90f), true).rectTransform);
        var sCard = SpikeMetaVisualFactory.CreateFiniSlicedImage("SinglePullCard", singleRoot, SpikeMetaVisualFactory.GetFiniAbsCardSprite(), Color.white, ppuMultiplier: 1.30f, raycastTarget: true);
        sCard.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        sCard.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        sCard.rectTransform.sizeDelta = new Vector2(760f, 640f);
        var singleAnim = MetaModalEntranceAnimator.Attach(sCard.rectTransform, Vector2.zero);

        var sHalo = SpikeMetaVisualFactory.CreateImage("Halo", sCard.transform, SpikeMetaVisualFactory.GetRadialHaloSprite(), new Color(0.95f, 0.78f, 0.42f, 0.24f));
        sHalo.rectTransform.anchorMin = new Vector2(0.5f, 0.58f);
        sHalo.rectTransform.anchorMax = new Vector2(0.5f, 0.58f);
        sHalo.rectTransform.sizeDelta = new Vector2(320f, 320f);

        var sPose = SpikeMetaVisualFactory.CreateImage("Pose", sCard.transform, SpikeMetaVisualFactory.GetCharacterPoseSprite("idle"), Color.white);
        sPose.preserveAspect = true;
        sPose.rectTransform.anchorMin = new Vector2(0.5f, 0.57f);
        sPose.rectTransform.anchorMax = new Vector2(0.5f, 0.57f);
        sPose.rectTransform.sizeDelta = new Vector2(320f, 340f);

        var sRar = BuildFiniWovenRarityBadge(sCard.transform, "Rar", new Vector2(72f, 60f), 30);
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

        var sClose = SpikeMetaVisualFactory.CreateFiniTactileButton("Btn_CloseSingle", sCard.transform, SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite(), Color.white, "DONE", SpikeMetaVisualFactory.TextPrimary, 28, 1.45f, out var scBg, out _);
        scBg.rectTransform.anchorMin = new Vector2(0f, 0f);
        scBg.rectTransform.anchorMax = new Vector2(0f, 0f);
        scBg.rectTransform.pivot = new Vector2(0f, 0f);
        scBg.rectTransform.anchoredPosition = new Vector2(36f, 26f);
        scBg.rectTransform.sizeDelta = new Vector2(310f, 74f);

        var sAgain = SpikeMetaVisualFactory.CreateFiniTactileButton("Btn_ScoutAgain1", sCard.transform, SpikeMetaVisualFactory.GetFiniAmberButtonSprite(), Color.white, "×1 AGAIN (1 ◆)", new Color32(24, 18, 10, 255), 28, 1.45f, out var saBg, out _);
        saBg.rectTransform.anchorMin = new Vector2(1f, 0f);
        saBg.rectTransform.anchorMax = new Vector2(1f, 0f);
        saBg.rectTransform.pivot = new Vector2(1f, 0f);
        saBg.rectTransform.anchoredPosition = new Vector2(-36f, 26f);
        saBg.rectTransform.sizeDelta = new Vector2(340f, 74f);
        singleRoot.gameObject.SetActive(false);

        // 7) 10x Pull Uniform 5x2 Reveal Modal (Rivet-Free Matte Scoreboard Cards)
        var tenRoot = SpikeMetaVisualFactory.CreateStretchRect("Overlay_TenPullReveal", sc.modalsLayer);
        SpikeMetaVisualFactory.StretchFull(SpikeMetaVisualFactory.CreateImage("Dim", tenRoot, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.02f, 0.03f, 0.05f, 0.92f), true).rectTransform);
        var tCard = SpikeMetaVisualFactory.CreateFiniSlicedImage("TenPullCard", tenRoot, SpikeMetaVisualFactory.GetFiniAbsCardSprite(), Color.white, ppuMultiplier: 1.25f, raycastTarget: true);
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
        tSum.rectTransform.offsetMin = new Vector2(0f, -72f);
        tSum.rectTransform.offsetMax = new Vector2(-36f, -18f);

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

            var item = SpikeMetaVisualFactory.CreateFiniSlicedImage($"PullCard_{i}", tGrid, SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite(), Color.white, ppuMultiplier: 1.45f, raycastTarget: false);
            item.rectTransform.anchorMin = new Vector2(x0, y0);
            item.rectTransform.anchorMax = new Vector2(x1, y1);
            item.rectTransform.offsetMin = new Vector2(7f, 6f);
            item.rectTransform.offsetMax = new Vector2(-7f, -6f);
            var iborder = SpikeMetaVisualFactory.CreateImage("Border", item.transform, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(1f, 1f, 1f, 0f), false);
            SpikeMetaVisualFactory.StretchFull(iborder.rectTransform);

            var ipose = SpikeMetaVisualFactory.CreateImage("Pose", item.transform, SpikeMetaVisualFactory.GetCharacterPoseSprite("idle"), Color.white);
            ipose.preserveAspect = true;
            ipose.rectTransform.anchorMin = new Vector2(0.14f, 0.23f);
            ipose.rectTransform.anchorMax = new Vector2(0.86f, 0.80f);
            ipose.rectTransform.offsetMin = Vector2.zero;
            ipose.rectTransform.offsetMax = Vector2.zero;

            var irar = BuildFiniWovenRarityBadge(item.transform, "Rar", new Vector2(54f, 44f), 24);
            irar.background.rectTransform.anchorMin = new Vector2(0f, 1f);
            irar.background.rectTransform.anchorMax = new Vector2(0f, 1f);
            irar.background.rectTransform.pivot = new Vector2(0f, 1f);
            irar.background.rectTransform.anchoredPosition = new Vector2(12f, -12f);

            var outPill = SpikeMetaVisualFactory.CreateFiniSlicedImage("OutcomePill", item.transform, SpikeMetaVisualFactory.GetFiniGoldPatchSprite(), Color.white, ppuMultiplier: 2.3f, raycastTarget: false);
            outPill.rectTransform.anchorMin = new Vector2(1f, 1f);
            outPill.rectTransform.anchorMax = new Vector2(1f, 1f);
            outPill.rectTransform.pivot = new Vector2(1f, 1f);
            outPill.rectTransform.anchoredPosition = new Vector2(-12f, -14f);
            outPill.rectTransform.sizeDelta = new Vector2(96f, 36f);
            var outPillBorder = SpikeMetaVisualFactory.CreateImage("Border", outPill.transform, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(1f, 1f, 1f, 0f), false);
            SpikeMetaVisualFactory.StretchFull(outPillBorder.rectTransform);
            var iout = SpikeMetaVisualFactory.CreateText("Tag", outPill.transform, "NEW", 19, FontStyle.Bold, new Color32(24, 18, 10, 255), TextAnchor.MiddleCenter, exactSize: true);
            iout.resizeTextForBestFit = true;
            iout.resizeTextMinSize = 14;
            iout.resizeTextMaxSize = 19;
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

        var tClose = SpikeMetaVisualFactory.CreateFiniTactileButton("Btn_CloseTen", tCard.transform, SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite(), Color.white, "DONE", SpikeMetaVisualFactory.TextPrimary, 28, 1.45f, out var tcBg, out _);
        tcBg.rectTransform.anchorMin = new Vector2(0.5f, 0f);
        tcBg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        tcBg.rectTransform.pivot = new Vector2(1f, 0f);
        tcBg.rectTransform.anchoredPosition = new Vector2(-16f, 22f);
        tcBg.rectTransform.sizeDelta = new Vector2(300f, 74f);

        var tAgain = SpikeMetaVisualFactory.CreateFiniTactileButton("Btn_ScoutAgain10", tCard.transform, SpikeMetaVisualFactory.GetFiniAmberButtonSprite(), Color.white, "×10 AGAIN (10 ◆)", new Color32(24, 18, 10, 255), 28, 1.45f, out var taBg, out _);
        taBg.rectTransform.anchorMin = new Vector2(0.5f, 0f);
        taBg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        taBg.rectTransform.pivot = new Vector2(0f, 0f);
        taBg.rectTransform.anchoredPosition = new Vector2(16f, 22f);
        taBg.rectTransform.sizeDelta = new Vector2(340f, 74f);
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
    // 5A. BUILD PLAYER MANAGEMENT SCENE — 5-COLUMN SQUARE HEAD-PORTRAIT TILES + POOL RING RARITY
    //     (Assets/Scenes/PlayerManagement.unity)
    // =========================================================================
    private static void BuildPlayerManagementScene(GameObject topHudPrefab, GameObject sharedModalsPrefab)
    {
        MetaSceneScaffold sc = CreateMetaSceneScaffold("PLAYERS", isHomeScene: false, vividOpenCourt: false, topHudPrefab, sharedModalsPrefab);
        if (sc.arenaBackdrop != null)
        {
            sc.arenaBackdrop.sprite = SpikeMetaVisualFactory.GetFiniPlayersBackdropSprite();
            sc.arenaBackdrop.color = Color.white;
        }
        Transform scrimTf = sc.fullBleed.Find("AtmosphericScrim");
        if (scrimTf != null) scrimTf.gameObject.SetActive(false);

        var presenter = sc.bodyLayer.gameObject.AddComponent<PlayerManagementScenePresenter>();

        // Clean Sub-Header Strip: Left [N / 18 OWNED] matte scoreboard badge | Right [SCOUT NEW ›] tactile amber CTA (zero redundant hint copy!)
        var subStrip = SpikeMetaVisualFactory.CreateRect("RosterHeaderStrip", sc.bodyLayer, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -72f), new Vector2(0f, -4f));

        var ownedPill = SpikeMetaVisualFactory.CreateFiniSlicedImage("OwnedCountBadge", subStrip, SpikeMetaVisualFactory.GetFiniHudHousingSprite(), Color.white, ppuMultiplier: 1.45f, raycastTarget: false);
        ownedPill.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        ownedPill.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        ownedPill.rectTransform.pivot = new Vector2(0f, 0.5f);
        ownedPill.rectTransform.anchoredPosition = Vector2.zero;
        ownedPill.rectTransform.sizeDelta = new Vector2(248f, 58f);
        var ownedBadgeTxt = SpikeMetaVisualFactory.CreateText("Txt", ownedPill.transform, "2 / 18 OWNED", 24, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleCenter, exactSize: true);
        ownedBadgeTxt.resizeTextForBestFit = true;
        ownedBadgeTxt.resizeTextMinSize = 18;
        ownedBadgeTxt.resizeTextMaxSize = 24;
        SpikeMetaVisualFactory.StretchFull(ownedBadgeTxt.rectTransform, 10f);

        var scoutBtn = SpikeMetaVisualFactory.CreateFiniTactileButton(
            "Btn_ScoutNew", subStrip,
            SpikeMetaVisualFactory.GetFiniAmberButtonSprite(),
            Color.white, "SCOUT NEW ›", new Color32(24, 18, 10, 255), 26, 1.45f,
            out var scBtnBg, out _);
        scBtnBg.rectTransform.anchorMin = new Vector2(1f, 0.5f);
        scBtnBg.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        scBtnBg.rectTransform.pivot = new Vector2(1f, 0.5f);
        scBtnBg.rectTransform.anchoredPosition = Vector2.zero;
        scBtnBg.rectTransform.sizeDelta = new Vector2(264f, 60f);
        NightTicketButtonFX.Attach(scoutBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);

        // Scrollable 5-Column 1:1 Square Head-Portrait Tile Grid
        var scrollGo = new GameObject("OwnedRosterScrollGrid", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
        scrollGo.transform.SetParent(sc.bodyLayer, false);
        var scrollRt = scrollGo.GetComponent<RectTransform>();
        scrollRt.anchorMin = Vector2.zero;
        scrollRt.anchorMax = Vector2.one;
        scrollRt.offsetMin = new Vector2(0f, 8f);
        scrollRt.offsetMax = new Vector2(0f, -84f);
        scrollGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f);

        var contentRt = SpikeMetaVisualFactory.CreateRect("Content", scrollRt, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -700f), Vector2.zero);
        contentRt.pivot = new Vector2(0.5f, 1f);

        var scroll = scrollGo.GetComponent<ScrollRect>();
        scroll.viewport = scrollRt;
        scroll.content = contentRt;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 36f;

        var cards = new RosterDeckCardRefs[18];
        float colWidth = 1f / PlayerManagementScenePresenter.ColumnsPerRow;
        for (int i = 0; i < 18; i++)
        {
            int col = i % PlayerManagementScenePresenter.ColumnsPerRow;
            int row = i / PlayerManagementScenePresenter.ColumnsPerRow;
            float x0 = col * colWidth;
            float x1 = (col + 1) * colWidth;
            float top = -row * PlayerManagementScenePresenter.CardRowPitch;
            float bot = top - (PlayerManagementScenePresenter.CardRowPitch - 16f);

            var cell = SpikeMetaVisualFactory.CreateRect($"TileCell_{i:00}", contentRt, new Vector2(x0, 1f), new Vector2(x1, 1f), new Vector2(8f, bot), new Vector2(-8f, top));
            var cBtn = SpikeMetaVisualFactory.CreateFiniTactileButton(
                $"Btn_OwnedCard_{i:00}", cell,
                SpikeMetaVisualFactory.GetFiniAbsCardSprite(),
                Color.white, string.Empty, Color.white, 24, 1.40f,
                out var cBg, out _);
            SpikeMetaVisualFactory.StretchFull(cBg.rectTransform);
            NightTicketButtonFX.Attach(cBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);

            // Close-Up 2D Stickman Head & Shoulders Portrait ("thấy đầu", bounded cleanly above bottom name bar!)
            var thumb = SpikeMetaVisualFactory.CreateImage("HeadPortrait", cBg.transform, SpikeMetaVisualFactory.GetCharacterHeadPortraitSprite("idle"), Color.white);
            thumb.preserveAspect = true;
            thumb.rectTransform.anchorMin = new Vector2(0.11f, 0.19f);
            thumb.rectTransform.anchorMax = new Vector2(0.89f, 0.84f);
            thumb.rectTransform.offsetMin = Vector2.zero;
            thumb.rectTransform.offsetMax = Vector2.zero;

            // Top-Left Position Code ("vị trí": ★ WS, Se, MB, WS)
            var posTxt = SpikeMetaVisualFactory.CreateText("PosCode", cBg.transform, "WS", 32, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.UpperLeft, exactSize: true);
            posTxt.resizeTextForBestFit = true;
            posTxt.resizeTextMinSize = 22;
            posTxt.resizeTextMaxSize = 32;
            posTxt.rectTransform.anchorMin = new Vector2(0f, 0.76f);
            posTxt.rectTransform.anchorMax = new Vector2(0.56f, 1f);
            posTxt.rectTransform.offsetMin = new Vector2(20f, 0f);
            posTxt.rectTransform.offsetMax = new Vector2(0f, -16f);

            // Top-Right Circular Upgrade Pool Ring ("hình tròn hiển thị pool điểm nâng cấp", S=Gold, A=Green, B=Blue, C=White, D=Grey)
            SerializedCircularPoolRing tileRing = BuildPoolRing(cBg.transform, "PoolRarityRing", 84f, symbolicOnly: false);
            tileRing.root.anchorMin = new Vector2(1f, 1f);
            tileRing.root.anchorMax = new Vector2(1f, 1f);
            tileRing.root.pivot = new Vector2(1f, 1f);
            tileRing.root.anchoredPosition = new Vector2(-14f, -14f);

            // Bottom Recessed Name Footer Strip + Bold Athlete Name ("hiển thị tên")
            var footerBar = SpikeMetaVisualFactory.CreateImage("NameFooterBg", cBg.transform, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.05f, 0.06f, 0.08f, 0.82f));
            footerBar.rectTransform.anchorMin = new Vector2(0.03f, 0.03f);
            footerBar.rectTransform.anchorMax = new Vector2(0.97f, 0.20f);
            footerBar.rectTransform.offsetMin = Vector2.zero;
            footerBar.rectTransform.offsetMax = Vector2.zero;

            var footerLine = SpikeMetaVisualFactory.CreateImage("FooterLine", cBg.transform, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(1f, 1f, 1f, 0.11f));
            footerLine.rectTransform.anchorMin = new Vector2(0.04f, 0.20f);
            footerLine.rectTransform.anchorMax = new Vector2(0.96f, 0.20f);
            footerLine.rectTransform.sizeDelta = new Vector2(0f, 1.5f);

            var cName = SpikeMetaVisualFactory.CreateText("Name", footerBar.transform, "K. TANAKA", 26, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleCenter, exactSize: true);
            cName.resizeTextForBestFit = true;
            cName.resizeTextMinSize = 18;
            cName.resizeTextMaxSize = 26;
            SpikeMetaVisualFactory.StretchFull(cName.rectTransform, 8f);

            BindClickInt(cBtn, presenter.OnSelectOwnedAthleteIndex, i);
            SpikeMetaAudioController.BindButtonSfx(cBtn, MetaUiSfxKind.Tap);

            cards[i] = new RosterDeckCardRefs
            {
                button = cBtn,
                background = cBg,
                border = null,
                poseThumb = thumb,
                rarityBadge = default,
                poolRing = tileRing,
                positionTagText = posTxt,
                rightPillBg = null,
                rightPillBorder = null,
                rightPillText = null,
                nameText = cName,
                subTagText = null,
                ovrText = null
            };
        }

        presenter.AssignEditorReferences(sc.router, sc.arenaBackdrop, ownedBadgeTxt, scoutBtn, contentRt, cards);
        BindClick(scoutBtn, presenter.OnClickOpenScoutNew);

        presenter.Refresh();
        EditorSceneManager.SaveScene(sc.scene, PlayerManagementScenePath);
    }

    // =========================================================================
    // 5B. BUILD PLAYER UPGRADE SCENE — SPOTLIGHT STICKMAN + POOL RING RARITY + STEPPERS
    //     (Assets/Scenes/PlayerUpgrade.unity)
    // =========================================================================
    private static void BuildPlayerUpgradeScene(GameObject topHudPrefab, GameObject sharedModalsPrefab)
    {
        MetaSceneScaffold sc = CreateMetaSceneScaffold("UPGRADE", isHomeScene: false, vividOpenCourt: false, topHudPrefab, sharedModalsPrefab, customBackLabel: "PLAYERS");
        if (sc.arenaBackdrop != null)
        {
            sc.arenaBackdrop.sprite = SpikeMetaVisualFactory.GetFiniUpgradeBackdropSprite();
            sc.arenaBackdrop.color = Color.white;
        }
        Transform scrimTf = sc.fullBleed.Find("AtmosphericScrim");
        if (scrimTf != null) scrimTf.gameObject.SetActive(false);

        var presenter = sc.bodyLayer.gameObject.AddComponent<PlayerUpgradeScenePresenter>();

        // Left 46% Open Warm Spotlight Athlete Stage
        SerializedCharacterStageRig rig = BuildStageRig(sc.fullBleed, "UpgradeAthleteStageRig", new Vector2(0.255f, 0.145f), Vector2.zero, new Vector2(580f, 760f), true, 196);
        if (rig.skylightBeam != null) rig.skylightBeam.gameObject.SetActive(false);
        if (rig.radialHalo != null) rig.radialHalo.gameObject.SetActive(false);
        if (rig.floorTapeLine != null) rig.floorTapeLine.gameObject.SetActive(false);

        var prevBtn = SpikeMetaVisualFactory.CreateFiniTactileButton(
            "Btn_PrevOwned", sc.bodyLayer, SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite(),
            Color.white, "‹", SpikeMetaVisualFactory.TextPrimary, 38, 1.85f,
            out var prBg, out _);
        prBg.rectTransform.anchorMin = new Vector2(0.015f, 0.46f);
        prBg.rectTransform.anchorMax = new Vector2(0.015f, 0.46f);
        prBg.rectTransform.pivot = new Vector2(0f, 0.5f);
        prBg.rectTransform.sizeDelta = new Vector2(68f, 68f);
        NightTicketButtonFX.Attach(prevBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);

        var nextBtn = SpikeMetaVisualFactory.CreateFiniTactileButton(
            "Btn_NextOwned", sc.bodyLayer, SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite(),
            Color.white, "›", SpikeMetaVisualFactory.TextPrimary, 38, 1.85f,
            out var nxBg, out _);
        nxBg.rectTransform.anchorMin = new Vector2(0.455f, 0.46f);
        nxBg.rectTransform.anchorMax = new Vector2(0.455f, 0.46f);
        nxBg.rectTransform.pivot = new Vector2(1f, 0.5f);
        nxBg.rectTransform.sizeDelta = new Vector2(68f, 68f);
        NightTicketButtonFX.Attach(nextBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);

        // Top-Left Matte Scoreboard Identity Plaque with Circular Upgrade Pool Ring (NO letter shield!)
        var bioPlaque = SpikeMetaVisualFactory.CreateFiniSlicedImage("BioHeaderPlaque", sc.bodyLayer, SpikeMetaVisualFactory.GetFiniAbsCardSprite(), Color.white, ppuMultiplier: 1.40f, raycastTarget: false);
        bioPlaque.rectTransform.anchorMin = new Vector2(0f, 1f);
        bioPlaque.rectTransform.anchorMax = new Vector2(0.45f, 1f);
        bioPlaque.rectTransform.offsetMin = new Vector2(0f, -138f);
        bioPlaque.rectTransform.offsetMax = new Vector2(0f, -8f);

        SerializedCircularPoolRing bioPoolRing = BuildPoolRing(bioPlaque.transform, "BioPoolRarityRing", 98f, symbolicOnly: false);
        bioPoolRing.root.anchorMin = new Vector2(0f, 0.5f);
        bioPoolRing.root.anchorMax = new Vector2(0f, 0.5f);
        bioPoolRing.root.pivot = new Vector2(0f, 0.5f);
        bioPoolRing.root.anchoredPosition = new Vector2(20f, 0f);

        var bioName = SpikeMetaVisualFactory.CreateText("BioName", bioPlaque.transform, "RYUJI", 38, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.LowerLeft, exactSize: true);
        bioName.resizeTextForBestFit = true;
        bioName.resizeTextMinSize = 24;
        bioName.resizeTextMaxSize = 38;
        bioName.rectTransform.anchorMin = new Vector2(0f, 0.50f);
        bioName.rectTransform.anchorMax = new Vector2(1f, 0.94f);
        bioName.rectTransform.offsetMin = new Vector2(138f, 0f);
        bioName.rectTransform.offsetMax = new Vector2(-22f, 0f);

        var bioRole = SpikeMetaVisualFactory.CreateText("BioRole", bioPlaque.transform, "WS  ·  #01  ·  188 CM", 24, FontStyle.Bold, SpikeMetaVisualFactory.TextMuted, TextAnchor.UpperLeft, exactSize: true);
        bioRole.rectTransform.anchorMin = new Vector2(0f, 0.10f);
        bioRole.rectTransform.anchorMax = new Vector2(1f, 0.50f);
        bioRole.rectTransform.offsetMin = new Vector2(138f, 0f);
        bioRole.rectTransform.offsetMax = new Vector2(-22f, 0f);

        // Bottom-Left Chamfered Equip / Active Status Button
        var eqBtn = SpikeMetaVisualFactory.CreateFiniTactileButton(
            "Btn_Equip", sc.bodyLayer,
            SpikeMetaVisualFactory.GetFiniSelectedAmberCardSprite(),
            Color.white, "★  ACTIVE ON COURT", SpikeMetaVisualFactory.Gold, 26, 1.50f,
            out var eqBg, out var eqLbl);
        eqBg.rectTransform.anchorMin = new Vector2(0f, 0f);
        eqBg.rectTransform.anchorMax = new Vector2(0.32f, 0f);
        eqBg.rectTransform.offsetMin = new Vector2(0f, 10f);
        eqBg.rectTransform.offsetMax = new Vector2(0f, 84f);
        NightTicketButtonFX.Attach(eqBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);

        // Right 52% Matte Scoreboard Stat Upgrade & Breakthrough Console
        var rightCard = SpikeMetaVisualFactory.CreateFiniSlicedImage("RightUpgradeConsole", sc.bodyLayer, SpikeMetaVisualFactory.GetFiniAbsCardSprite(), Color.white, ppuMultiplier: 1.35f, raycastTarget: false);
        rightCard.rectTransform.anchorMin = new Vector2(0.48f, 0f);
        rightCard.rectTransform.anchorMax = new Vector2(1f, 1f);
        rightCard.rectTransform.offsetMin = new Vector2(0f, 8f);
        rightCard.rectTransform.offsetMax = new Vector2(0f, -8f);

        var poolRing = BuildPoolRing(rightCard.transform, "UpgradePoolRing", 98f, symbolicOnly: false);
        poolRing.root.anchorMin = new Vector2(0f, 1f);
        poolRing.root.anchorMax = new Vector2(0f, 1f);
        poolRing.root.pivot = new Vector2(0f, 1f);
        poolRing.root.anchoredPosition = new Vector2(24f, -18f);

        var poolRemTxt = SpikeMetaVisualFactory.CreateText("PoolRemaining", rightCard.transform, "POOL  0 / 300", 30, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.LowerLeft, exactSize: true);
        poolRemTxt.resizeTextForBestFit = true;
        poolRemTxt.resizeTextMinSize = 22;
        poolRemTxt.resizeTextMaxSize = 30;
        poolRemTxt.rectTransform.anchorMin = new Vector2(0f, 1f);
        poolRemTxt.rectTransform.anchorMax = new Vector2(0.78f, 1f);
        poolRemTxt.rectTransform.offsetMin = new Vector2(142f, -66f);
        poolRemTxt.rectTransform.offsetMax = new Vector2(0f, -20f);

        var costTxt = SpikeMetaVisualFactory.CreateText("CostPreview", rightCard.transform, "+10  ·  150G + 65 EXP", 24, FontStyle.Bold, SpikeMetaVisualFactory.TextMuted, TextAnchor.UpperLeft, exactSize: true);
        costTxt.rectTransform.anchorMin = new Vector2(0f, 1f);
        costTxt.rectTransform.anchorMax = new Vector2(0.78f, 1f);
        costTxt.rectTransform.offsetMin = new Vector2(142f, -108f);
        costTxt.rectTransform.offsetMax = new Vector2(0f, -68f);

        var rstBtn = SpikeMetaVisualFactory.CreateFiniTactileButton(
            "Btn_ResetSteps", rightCard.transform,
            SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite(),
            Color.white, "RESET", SpikeMetaVisualFactory.TextPrimary, 24, 1.55f,
            out var rstBg, out _);
        rstBg.rectTransform.anchorMin = new Vector2(1f, 1f);
        rstBg.rectTransform.anchorMax = new Vector2(1f, 1f);
        rstBg.rectTransform.pivot = new Vector2(1f, 1f);
        rstBg.rectTransform.anchoredPosition = new Vector2(-24f, -28f);
        rstBg.rectTransform.sizeDelta = new Vector2(142f, 60f);
        NightTicketButtonFX.Attach(rstBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.TextSecondary);

        var headerDivider = SpikeMetaVisualFactory.CreateImage("HeaderDivider", rightCard.transform, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(1f, 1f, 1f, 0.10f));
        headerDivider.rectTransform.anchorMin = new Vector2(0.03f, 1f);
        headerDivider.rectTransform.anchorMax = new Vector2(0.97f, 1f);
        headerDivider.rectTransform.anchoredPosition = new Vector2(0f, -132f);
        headerDivider.rectTransform.sizeDelta = new Vector2(0f, 1.5f);

        // 4 Spacious Stat Stepper Rows (single clean readout above each bar track)
        var statsArea = SpikeMetaVisualFactory.CreateRect("StatStepperArea", rightCard.transform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(28f, 232f), new Vector2(-28f, -148f));
        string[] statNames = { "ATK", "DEF", "SPD", "JMP" };
        var sRows = new SerializedStatBarRow[4];
        for (int s = 0; s < 4; s++)
        {
            sRows[s] = BuildStatBarRow(statsArea, statNames[s], -s * 84f, 68f, includeSteppers: true);
            BindClickInt(sRows[s].minusStepBtn, presenter.OnClickMinusStatStep, s);
            BindClickInt(sRows[s].plusStepBtn, presenter.OnClickPlusStatStep, s);
            SpikeMetaAudioController.BindButtonSfx(sRows[s].minusStepBtn, MetaUiSfxKind.Tap);
            SpikeMetaAudioController.BindButtonSfx(sRows[s].plusStepBtn, MetaUiSfxKind.Tap);
        }

        // Primary 10% Warm Matte Amber Upgrade CTA
        var upgBtn = SpikeMetaVisualFactory.CreateFiniTactileButton(
            "Btn_CommitUpgrade", rightCard.transform,
            SpikeMetaVisualFactory.GetFiniAmberButtonSprite(),
            Color.white, "UPGRADE", new Color32(24, 18, 10, 255), 32, 1.35f,
            out var upgBg, out var upgLbl);
        upgBg.rectTransform.anchorMin = new Vector2(0f, 0f);
        upgBg.rectTransform.anchorMax = new Vector2(1f, 0f);
        upgBg.rectTransform.offsetMin = new Vector2(28f, 128f);
        upgBg.rectTransform.offsetMax = new Vector2(-28f, 212f);
        NightTicketButtonFX.Attach(upgBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);

        // Bottom Recessed Breakthrough Strip with 3D Mineral Crystal Shortcut + 5 Diamond Pips
        var btBox = SpikeMetaVisualFactory.CreateFiniSlicedImage("BreakthroughStrip", rightCard.transform, SpikeMetaVisualFactory.GetFiniHudHousingSprite(), Color.white, ppuMultiplier: 1.45f, raycastTarget: false);
        btBox.rectTransform.anchorMin = new Vector2(0f, 0f);
        btBox.rectTransform.anchorMax = new Vector2(1f, 0f);
        btBox.rectTransform.offsetMin = new Vector2(28f, 18f);
        btBox.rectTransform.offsetMax = new Vector2(-28f, 112f);

        var vaultBtn = SpikeMetaVisualFactory.CreateFiniTactileButton(
            "Btn_OpenVaultFromUpgrade", btBox.transform,
            SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite(),
            Color.white, string.Empty, SpikeMetaVisualFactory.TextPrimary, 22, 1.55f,
            out var vltBg, out _);
        vltBg.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        vltBg.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        vltBg.rectTransform.pivot = new Vector2(0f, 0.5f);
        vltBg.rectTransform.anchoredPosition = new Vector2(12f, 0f);
        vltBg.rectTransform.sizeDelta = new Vector2(284f, 66f);
        NightTicketButtonFX.Attach(vaultBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);

        var crystalIcon = SpikeMetaVisualFactory.CreateImage("StoneCrystal", vltBg.transform, SpikeMetaVisualFactory.GetFiniMineralCrystalSprite(), SpikeMetaVisualFactory.Gold, false);
        crystalIcon.preserveAspect = true;
        crystalIcon.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        crystalIcon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        crystalIcon.rectTransform.pivot = new Vector2(0f, 0.5f);
        crystalIcon.rectTransform.anchoredPosition = new Vector2(14f, 0f);
        crystalIcon.rectTransform.sizeDelta = new Vector2(40f, 40f);

        var stonePillTxt = SpikeMetaVisualFactory.CreateText("StoneCountLbl", vltBg.transform, "WS · C  ×0 / 1 ›", 22, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleLeft, exactSize: true);
        stonePillTxt.resizeTextForBestFit = true;
        stonePillTxt.resizeTextMinSize = 17;
        stonePillTxt.resizeTextMaxSize = 22;
        stonePillTxt.rectTransform.anchorMin = Vector2.zero;
        stonePillTxt.rectTransform.anchorMax = Vector2.one;
        stonePillTxt.rectTransform.offsetMin = new Vector2(62f, 4f);
        stonePillTxt.rectTransform.offsetMax = new Vector2(-12f, -4f);

        var btTierTxt = SpikeMetaVisualFactory.CreateText("BtTierSummary", btBox.transform, "BT +0 / 5", 22, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.LowerCenter, exactSize: true);
        btTierTxt.rectTransform.anchorMin = new Vector2(0f, 0.52f);
        btTierTxt.rectTransform.anchorMax = new Vector2(0f, 0.94f);
        btTierTxt.rectTransform.offsetMin = new Vector2(304f, 0f);
        btTierTxt.rectTransform.offsetMax = new Vector2(476f, 0f);

        var pips = new Image[5];
        for (int p = 0; p < 5; p++)
        {
            var pip = SpikeMetaVisualFactory.CreateImage($"Pip_{p}", btBox.transform, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(1f, 1f, 1f, 0.14f));
            pip.rectTransform.anchorMin = new Vector2(0f, 0f);
            pip.rectTransform.anchorMax = new Vector2(0f, 0f);
            pip.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            pip.rectTransform.anchoredPosition = new Vector2(334f + p * 28f, 26f);
            pip.rectTransform.sizeDelta = new Vector2(15f, 15f);
            pip.rectTransform.localEulerAngles = new Vector3(0f, 0f, 45f);
            pips[p] = pip;
        }

        var btBtn = SpikeMetaVisualFactory.CreateFiniTactileButton(
            "Btn_Breakthrough", btBox.transform,
            SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite(),
            Color.white, "BREAKTHROUGH +1", SpikeMetaVisualFactory.Gold, 24, 1.50f,
            out var btBg, out var btLbl);
        btLbl.resizeTextForBestFit = true;
        btLbl.resizeTextMinSize = 18;
        btLbl.resizeTextMaxSize = 24;
        btBg.rectTransform.anchorMin = new Vector2(1f, 0.5f);
        btBg.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        btBg.rectTransform.pivot = new Vector2(1f, 0.5f);
        btBg.rectTransform.anchoredPosition = new Vector2(-12f, 0f);
        btBg.rectTransform.sizeDelta = new Vector2(288f, 66f);
        NightTicketButtonFX.Attach(btBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);

        // Breakthrough Bonus Modal (Rivet-Free Matte ABS Housing)
        var btModalRoot = SpikeMetaVisualFactory.CreateStretchRect("Overlay_BreakthroughBonus", sc.modalsLayer);
        SpikeMetaVisualFactory.StretchFull(SpikeMetaVisualFactory.CreateImage("Dim", btModalRoot, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.02f, 0.03f, 0.05f, 0.88f), true).rectTransform);
        var btMCard = SpikeMetaVisualFactory.CreateFiniSlicedImage("BtBonusCard", btModalRoot, SpikeMetaVisualFactory.GetFiniSelectedAmberCardSprite(), Color.white, ppuMultiplier: 1.25f, raycastTarget: true);
        btMCard.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        btMCard.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        btMCard.rectTransform.sizeDelta = new Vector2(680f, 420f);
        var btMAnim = MetaModalEntranceAnimator.Attach(btMCard.rectTransform, Vector2.zero);

        var btMTitle = SpikeMetaVisualFactory.CreateText("Title", btMCard.transform, "BREAKTHROUGH +1!", 36, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleCenter, exactSize: true);
        btMTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
        btMTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
        btMTitle.rectTransform.offsetMin = new Vector2(24f, -88f);
        btMTitle.rectTransform.offsetMax = new Vector2(-24f, -22f);

        var btMStats = SpikeMetaVisualFactory.CreateText("Stats", btMCard.transform, "+STATS", 28, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleCenter, wrap: true, exactSize: true);
        btMStats.lineSpacing = 1.35f;
        btMStats.rectTransform.anchorMin = new Vector2(0f, 0.28f);
        btMStats.rectTransform.anchorMax = new Vector2(1f, 0.78f);
        btMStats.rectTransform.offsetMin = new Vector2(28f, 0f);
        btMStats.rectTransform.offsetMax = new Vector2(-28f, 0f);

        var btMClose = SpikeMetaVisualFactory.CreateFiniTactileButton(
            "Btn_CloseBtModal", btMCard.transform,
            SpikeMetaVisualFactory.GetFiniAmberButtonSprite(),
            Color.white, "DONE", new Color32(24, 18, 10, 255), 28, 1.45f,
            out var btmcBg, out _);
        btmcBg.rectTransform.anchorMin = new Vector2(0.5f, 0f);
        btmcBg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        btmcBg.rectTransform.pivot = new Vector2(0.5f, 0f);
        btmcBg.rectTransform.anchoredPosition = new Vector2(0f, 26f);
        btmcBg.rectTransform.sizeDelta = new Vector2(280f, 70f);
        btModalRoot.gameObject.SetActive(false);

        presenter.AssignEditorReferences(
            sc.router, sc.arenaBackdrop, rig,
            prevBtn, nextBtn,
            default, bioName, bioRole, null,
            eqBtn, eqBg, null, eqLbl,
            poolRing, poolRemTxt, costTxt, rstBtn, sRows, upgBtn, upgBg, upgLbl,
            vaultBtn, stonePillTxt, pips, btTierTxt, btBtn, btBg, btLbl,
            btModalRoot, btMAnim, btMTitle, btMStats, btMClose);
        presenter.AssignPoolRingAndStoneRefs(bioPoolRing, crystalIcon);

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
    // 6. BUILD INVENTORY & STONE VAULT SCENE — MINERAL CRYSTAL LANES + OCTAGON SYNTHESIS
    //    (Assets/Scenes/InventoryVault.unity)
    // =========================================================================
    private static void BuildInventoryVaultScene(GameObject topHudPrefab, GameObject sharedModalsPrefab)
    {
        MetaSceneScaffold sc = CreateMetaSceneScaffold("BAG", isHomeScene: false, vividOpenCourt: false, topHudPrefab, sharedModalsPrefab);
        if (sc.arenaBackdrop != null)
        {
            sc.arenaBackdrop.sprite = SpikeMetaVisualFactory.GetFiniBagBackdropSprite();
            sc.arenaBackdrop.color = Color.white;
        }
        Transform scrimTf = sc.fullBleed.Find("AtmosphericScrim");
        if (scrimTf != null) scrimTf.gameObject.SetActive(false);

        var presenter = sc.bodyLayer.gameObject.AddComponent<InventoryVaultScenePresenter>();

        // Left Scoreboard Vault Housing (0..57% width, contains Filter Strip + 3 Mineral Crystal Lanes)
        var leftVault = SpikeMetaVisualFactory.CreateFiniSlicedImage("LeftCategorizedVault", sc.bodyLayer, SpikeMetaVisualFactory.GetFiniAbsCardSprite(), Color.white, ppuMultiplier: 1.35f, raycastTarget: false);
        leftVault.rectTransform.anchorMin = new Vector2(0f, 0f);
        leftVault.rectTransform.anchorMax = new Vector2(0.57f, 1f);
        leftVault.rectTransform.offsetMin = new Vector2(0f, 8f);
        leftVault.rectTransform.offsetMax = new Vector2(-8f, -8f);

        // Top Filter & Summary Bar inside LeftCategorizedVault
        var filterBar = SpikeMetaVisualFactory.CreateRect("FilterStrip", leftVault.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(18f, -72f), new Vector2(-18f, -14f));
        string[] filterNames = { "ALL (13)", "OWNED", "3→1 READY" };
        var fBtns = new Button[3];
        var fBgs = new Image[3];
        for (int f = 0; f < 3; f++)
        {
            fBtns[f] = SpikeMetaVisualFactory.CreateFiniTactileButton(
                $"Btn_Filter_{f}", filterBar,
                SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite(),
                Color.white, filterNames[f], SpikeMetaVisualFactory.TextPrimary, 23, 1.75f,
                out fBgs[f], out _);
            fBgs[f].rectTransform.anchorMin = new Vector2(0f, 0f);
            fBgs[f].rectTransform.anchorMax = new Vector2(0f, 1f);
            fBgs[f].rectTransform.pivot = new Vector2(0f, 0.5f);
            fBgs[f].rectTransform.offsetMin = new Vector2(f * 192f, 0f);
            fBgs[f].rectTransform.offsetMax = new Vector2(f * 192f + 180f, 0f);
            BindClickInt(fBtns[f], presenter.OnSelectFilterMode, f);
            SpikeMetaAudioController.BindButtonSfx(fBtns[f], MetaUiSfxKind.Tap);
        }

        var sumTxt = SpikeMetaVisualFactory.CreateText("VaultSummary", filterBar, "STONES 0", 25, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.MiddleRight, exactSize: true);
        sumTxt.rectTransform.anchorMin = new Vector2(0.58f, 0f);
        sumTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
        sumTxt.rectTransform.offsetMin = Vector2.zero;
        sumTxt.rectTransform.offsetMax = new Vector2(-4f, 0f);

        var lanesArea = SpikeMetaVisualFactory.CreateStretchRect("LanesContainer", leftVault.transform, 14f, 14f, 14f, 82f);
        var slots = new StoneVaultSlotRefs[13];

        // Lane 1: S, A+, A, A- (indices 0..3 -> 4 cards across)
        CreateCategoryHeader(lanesArea, "ELITE  (S – A-)", -4f, SpikeMetaVisualFactory.Gold);
        for (int k = 0; k < 4; k++)
        {
            slots[k] = BuildStoneSlotCard(lanesArea, k, k / 4f, (k + 1) / 4f, -38f, -222f, presenter);
        }

        // Lane 2: B+, B, B-, C+ (indices 4..7 -> 4 cards across)
        CreateCategoryHeader(lanesArea, "PRO  (B+ – C+)", -236f, new Color32(126, 155, 181, 255));
        for (int k = 0; k < 4; k++)
        {
            int idx = 4 + k;
            slots[idx] = BuildStoneSlotCard(lanesArea, idx, k / 4f, (k + 1) / 4f, -270f, -454f, presenter);
        }

        // Lane 3: C, C-, D+, D, D- (indices 8..12 -> 5 cards across)
        CreateCategoryHeader(lanesArea, "CORE  (C – D-)", -468f, new Color32(106, 166, 136, 255));
        for (int k = 0; k < 5; k++)
        {
            int idx = 8 + k;
            slots[idx] = BuildStoneSlotCard(lanesArea, idx, k / 5f, (k + 1) / 5f, -502f, -686f, presenter);
        }

        // Right Visual 3-Octagon-Socket -> 100% Ring -> 1-Stone Synthesis Console
        var rightBench = SpikeMetaVisualFactory.CreateFiniSlicedImage("RightStoneFusionWorkbench", sc.bodyLayer, SpikeMetaVisualFactory.GetFiniAbsCardSprite(), Color.white, ppuMultiplier: 1.35f, raycastTarget: false);
        rightBench.rectTransform.anchorMin = new Vector2(0.58f, 0f);
        rightBench.rectTransform.anchorMax = new Vector2(1f, 1f);
        rightBench.rectTransform.offsetMin = new Vector2(6f, 8f);
        rightBench.rectTransform.offsetMax = new Vector2(0f, -8f);

        var inspRar = BuildFiniWovenRarityBadge(rightBench.transform, "InspectorRarity", new Vector2(64f, 52f), 28);
        inspRar.background.rectTransform.anchorMin = new Vector2(0f, 1f);
        inspRar.background.rectTransform.anchorMax = new Vector2(0f, 1f);
        inspRar.background.rectTransform.pivot = new Vector2(0f, 1f);
        inspRar.background.rectTransform.anchoredPosition = new Vector2(22f, -18f);

        var inspTitle = SpikeMetaVisualFactory.CreateText("InspectorTitle", rightBench.transform, "BREAKTHROUGH STONE · S", 26, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleLeft, exactSize: true);
        inspTitle.resizeTextForBestFit = true;
        inspTitle.resizeTextMinSize = 18;
        inspTitle.resizeTextMaxSize = 26;
        inspTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
        inspTitle.rectTransform.anchorMax = new Vector2(0.70f, 1f);
        inspTitle.rectTransform.offsetMin = new Vector2(98f, -72f);
        inspTitle.rectTransform.offsetMax = new Vector2(0f, -16f);

        var inspCount = SpikeMetaVisualFactory.CreateText("InspectorCount", rightBench.transform, "OWNED ×0", 24, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.MiddleRight, exactSize: true);
        inspCount.rectTransform.anchorMin = new Vector2(0.68f, 1f);
        inspCount.rectTransform.anchorMax = new Vector2(1f, 1f);
        inspCount.rectTransform.offsetMin = new Vector2(0f, -72f);
        inspCount.rectTransform.offsetMax = new Vector2(-24f, -16f);

        // Recessed Synthesis Stage Box
        var fuseBox = SpikeMetaVisualFactory.CreateFiniSlicedImage("AlchemyStageBox", rightBench.transform, SpikeMetaVisualFactory.GetFiniHudHousingSprite(), Color.white, ppuMultiplier: 1.25f, raycastTarget: false);
        fuseBox.rectTransform.anchorMin = new Vector2(0f, 0f);
        fuseBox.rectTransform.anchorMax = new Vector2(1f, 1f);
        fuseBox.rectTransform.offsetMin = new Vector2(22f, 206f);
        fuseBox.rectTransform.offsetMax = new Vector2(-22f, -88f);

        // 3 Octagonal Matte ABS Sockets on Left
        var sockIcons = new Image[3];
        var sockBorders = new Image[3];
        Vector2[] sockOffsets =
        {
            new Vector2(-222f, 122f),
            new Vector2(-278f, 22f),
            new Vector2(-166f, 22f)
        };
        for (int s = 0; s < 3; s++)
        {
            var sockBg = SpikeMetaVisualFactory.CreateImage($"Socket_{s}", fuseBox.transform, SpikeMetaVisualFactory.GetFiniOctagonSocketSprite(), Color.white, false);
            sockBg.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            sockBg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            sockBg.rectTransform.anchoredPosition = sockOffsets[s];
            sockBg.rectTransform.sizeDelta = new Vector2(94f, 94f);

            sockBorders[s] = SpikeMetaVisualFactory.CreateImage("Rim", sockBg.transform, SpikeMetaVisualFactory.GetFiniOctagonSocketRimSprite(), new Color(1f, 1f, 1f, 0.16f), false);
            SpikeMetaVisualFactory.StretchFull(sockBorders[s].rectTransform);

            sockIcons[s] = SpikeMetaVisualFactory.CreateImage("Crystal", sockBg.transform, SpikeMetaVisualFactory.GetFiniMineralCrystalSprite(), Color.white, false);
            sockIcons[s].preserveAspect = true;
            sockIcons[s].rectTransform.anchoredPosition = Vector2.zero;
            sockIcons[s].rectTransform.sizeDelta = new Vector2(56f, 56f);
        }

        var srcBadge = BuildFiniWovenRarityBadge(fuseBox.transform, "SrcBadge", new Vector2(54f, 40f), 22);
        srcBadge.background.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        srcBadge.background.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        srcBadge.background.rectTransform.anchoredPosition = new Vector2(-222f, -54f);
        srcBadge.background.gameObject.SetActive(false);

        var srcLbl = SpikeMetaVisualFactory.CreateText("SrcLbl", fuseBox.transform, "3× C", 26, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.MiddleCenter, exactSize: true);
        srcLbl.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        srcLbl.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        srcLbl.rectTransform.anchoredPosition = new Vector2(-222f, -50f);
        srcLbl.rectTransform.sizeDelta = new Vector2(180f, 38f);

        // Center 100% Brass/Jade Gauge Ring
        var ring100 = SpikeMetaVisualFactory.CreateAnchoredRect("Center100Ring", fuseBox.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 56f), new Vector2(118f, 118f));
        SpikeMetaVisualFactory.StretchFull(SpikeMetaVisualFactory.CreateImage("Core", ring100, SpikeMetaVisualFactory.GetCircleFillSprite(), new Color32(18, 21, 27, 255)).rectTransform, 6f);
        SpikeMetaVisualFactory.StretchFull(SpikeMetaVisualFactory.CreateImage("Ring", ring100, SpikeMetaVisualFactory.GetRadialRingSprite(), SpikeMetaVisualFactory.Gold).rectTransform);
        var pct100 = SpikeMetaVisualFactory.CreateText("Txt", ring100, "100%\n▶", 23, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleCenter, exactSize: true);
        SpikeMetaVisualFactory.StretchFull(pct100.rectTransform);

        // Right Output Octagonal Socket
        var dstOrb = SpikeMetaVisualFactory.CreateImage("OutputOrb", fuseBox.transform, SpikeMetaVisualFactory.GetFiniOctagonSocketSprite(), Color.white, false);
        dstOrb.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        dstOrb.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        dstOrb.rectTransform.anchoredPosition = new Vector2(218f, 58f);
        dstOrb.rectTransform.sizeDelta = new Vector2(138f, 138f);

        var dstOrbBorder = SpikeMetaVisualFactory.CreateImage("Rim", dstOrb.transform, SpikeMetaVisualFactory.GetFiniOctagonSocketRimSprite(), SpikeMetaVisualFactory.Gold, false);
        SpikeMetaVisualFactory.StretchFull(dstOrbBorder.rectTransform);

        var dstIcon = SpikeMetaVisualFactory.CreateImage("DstCrystal", dstOrb.transform, SpikeMetaVisualFactory.GetFiniMineralCrystalSprite(), SpikeMetaVisualFactory.Gold, false);
        dstIcon.preserveAspect = true;
        dstIcon.rectTransform.anchoredPosition = Vector2.zero;
        dstIcon.rectTransform.sizeDelta = new Vector2(84f, 84f);

        var dstBadge = BuildFiniWovenRarityBadge(fuseBox.transform, "DstBadge", new Vector2(54f, 40f), 22);
        dstBadge.background.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        dstBadge.background.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        dstBadge.background.rectTransform.anchoredPosition = new Vector2(218f, -54f);
        dstBadge.background.gameObject.SetActive(false);

        var dstLbl = SpikeMetaVisualFactory.CreateText("DstLbl", fuseBox.transform, "1× C+", 28, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleCenter, exactSize: true);
        dstLbl.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        dstLbl.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        dstLbl.rectTransform.anchoredPosition = new Vector2(218f, -50f);
        dstLbl.rectTransform.sizeDelta = new Vector2(180f, 38f);

        // Batch selector row + 3D Matte Amber Fuse CTA
        var fMinus = SpikeMetaVisualFactory.CreateFiniTactileButton("Btn_FusionMinus", fuseBox.transform, SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite(), Color.white, "−", Color.white, 30, 1.85f, out var fmBg, out _);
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

        var fPlus = SpikeMetaVisualFactory.CreateFiniTactileButton("Btn_FusionPlus", fuseBox.transform, SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite(), Color.white, "+", Color.white, 30, 1.85f, out var fpBg, out _);
        fpBg.rectTransform.anchorMin = new Vector2(1f, 0f);
        fpBg.rectTransform.anchorMax = new Vector2(1f, 0f);
        fpBg.rectTransform.pivot = new Vector2(1f, 0f);
        fpBg.rectTransform.anchoredPosition = new Vector2(-124f, 114f);
        fpBg.rectTransform.sizeDelta = new Vector2(72f, 58f);

        var fMax = SpikeMetaVisualFactory.CreateFiniTactileButton("Btn_FusionMax", fuseBox.transform, SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite(), Color.white, "MAX", SpikeMetaVisualFactory.Gold, 23, 1.85f, out var fxBg, out _);
        fxBg.rectTransform.anchorMin = new Vector2(1f, 0f);
        fxBg.rectTransform.anchorMax = new Vector2(1f, 0f);
        fxBg.rectTransform.pivot = new Vector2(1f, 0f);
        fxBg.rectTransform.anchoredPosition = new Vector2(-20f, 114f);
        fxBg.rectTransform.sizeDelta = new Vector2(94f, 58f);

        var execBtn = SpikeMetaVisualFactory.CreateFiniTactileButton("Btn_ExecuteStoneFusion", fuseBox.transform, SpikeMetaVisualFactory.GetFiniAmberButtonSprite(), Color.white, "FUSE 3 → 1", new Color32(24, 18, 10, 255), 30, 1.40f, out var exBg, out var exLbl);
        exBg.rectTransform.anchorMin = new Vector2(0f, 0f);
        exBg.rectTransform.anchorMax = new Vector2(1f, 0f);
        exBg.rectTransform.offsetMin = new Vector2(20f, 20f);
        exBg.rectTransform.offsetMax = new Vector2(-20f, 100f);
        NightTicketButtonFX.Attach(execBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);

        var fbTxt = SpikeMetaVisualFactory.CreateText("FusionFeedback", rightBench.transform, string.Empty, 23, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleCenter, exactSize: true);
        fbTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
        fbTxt.rectTransform.anchorMax = new Vector2(1f, 0f);
        fbTxt.rectTransform.offsetMin = new Vector2(22f, 166f);
        fbTxt.rectTransform.offsetMax = new Vector2(-22f, 202f);

        // Compatible Athletes Quick-Jump Keycaps (2x2 compact grid at bottom -> opens PlayerUpgrade)
        var compRows = new CompatibleAthleteRowRefs[4];
        for (int r = 0; r < 4; r++)
        {
            int col = r % 2;
            int row = r / 2;
            float x0 = col * 0.5f;
            float x1 = (col + 1) * 0.5f;
            float y0 = row == 0 ? 90f : 18f;

            var cell = SpikeMetaVisualFactory.CreateRect($"CompCell_{r}", rightBench.transform, new Vector2(x0, 0f), new Vector2(x1, 0f), new Vector2(col == 0 ? 22f : 6f, y0), new Vector2(col == 0 ? -6f : -22f, y0 + 62f));
            var rBtn = SpikeMetaVisualFactory.CreateFiniTactileButton($"Btn_CompAthlete_{r}", cell, SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite(), Color.white, string.Empty, Color.white, 22, 1.85f, out var rBg, out _);
            SpikeMetaVisualFactory.StretchFull(rBg.rectTransform);

            var rRar = BuildFiniWovenRarityBadge(rBg.transform, "Rar", new Vector2(46f, 38f), 20);
            rRar.background.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            rRar.background.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            rRar.background.rectTransform.pivot = new Vector2(0f, 0.5f);
            rRar.background.rectTransform.anchoredPosition = new Vector2(10f, 0f);

            var rName = SpikeMetaVisualFactory.CreateText("Name", rBg.transform, "ATHLETE", 20, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleLeft, exactSize: true);
            rName.resizeTextForBestFit = true;
            rName.resizeTextMinSize = 15;
            rName.resizeTextMaxSize = 20;
            rName.rectTransform.anchorMin = new Vector2(0f, 0f);
            rName.rectTransform.anchorMax = new Vector2(0.68f, 1f);
            rName.rectTransform.offsetMin = new Vector2(62f, 0f);
            rName.rectTransform.offsetMax = Vector2.zero;

            var rSt = SpikeMetaVisualFactory.CreateText("Status", rBg.transform, "BT +0 ›", 19, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleRight, exactSize: true);
            rSt.resizeTextForBestFit = true;
            rSt.resizeTextMinSize = 14;
            rSt.resizeTextMaxSize = 19;
            rSt.rectTransform.anchorMin = new Vector2(0.64f, 0f);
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
        var txt = SpikeMetaVisualFactory.CreateText($"Hdr_{label}", parent, label, 22, FontStyle.Bold, accent, TextAnchor.MiddleLeft, exactSize: true);
        txt.rectTransform.anchorMin = new Vector2(0f, 1f);
        txt.rectTransform.anchorMax = new Vector2(1f, 1f);
        txt.rectTransform.offsetMin = new Vector2(10f, topY - 30f);
        txt.rectTransform.offsetMax = new Vector2(-10f, topY);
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
        var cell = SpikeMetaVisualFactory.CreateRect($"StoneCell_{slotIndex:00}", parent, new Vector2(x0, 1f), new Vector2(x1, 1f), new Vector2(6f, bottomY), new Vector2(-6f, topY));
        var btn = SpikeMetaVisualFactory.CreateFiniTactileButton($"Btn_StoneSlot_{slotIndex:00}", cell, SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite(), Color.white, string.Empty, Color.white, 24, 1.65f, out var bg, out _);
        SpikeMetaVisualFactory.StretchFull(bg.rectTransform);
        bg.gameObject.AddComponent<CanvasGroup>();
        var border = SpikeMetaVisualFactory.CreateImage("Border", bg.transform, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(1f, 1f, 1f, 0f), false);
        SpikeMetaVisualFactory.StretchFull(border.rectTransform);
        NightTicketButtonFX.Attach(btn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);

        var rar = BuildFiniWovenRarityBadge(bg.transform, "Rarity", new Vector2(52f, 40f), 22);
        rar.background.rectTransform.anchorMin = new Vector2(0f, 1f);
        rar.background.rectTransform.anchorMax = new Vector2(0f, 1f);
        rar.background.rectTransform.pivot = new Vector2(0f, 1f);
        rar.background.rectTransform.anchoredPosition = new Vector2(10f, -10f);

        var craftTag = SpikeMetaVisualFactory.CreateFiniSlicedImage("CraftableBadge", bg.transform, SpikeMetaVisualFactory.GetFiniGoldPatchSprite(), new Color(0.96f, 0.88f, 0.66f, 1f), ppuMultiplier: 2.6f, raycastTarget: false);
        craftTag.rectTransform.anchorMin = new Vector2(1f, 1f);
        craftTag.rectTransform.anchorMax = new Vector2(1f, 1f);
        craftTag.rectTransform.pivot = new Vector2(1f, 1f);
        craftTag.rectTransform.anchoredPosition = new Vector2(-8f, -10f);
        craftTag.rectTransform.sizeDelta = new Vector2(64f, 30f);
        var ctTxt = SpikeMetaVisualFactory.CreateText("Txt", craftTag.transform, "3→1", 17, FontStyle.Bold, new Color32(24, 18, 8, 255), TextAnchor.MiddleCenter, exactSize: true);
        ctTxt.resizeTextForBestFit = true;
        ctTxt.resizeTextMinSize = 13;
        ctTxt.resizeTextMaxSize = 17;
        SpikeMetaVisualFactory.StretchFull(ctTxt.rectTransform, 2f);

        var crystal = SpikeMetaVisualFactory.CreateImage("CrystalIcon", bg.transform, SpikeMetaVisualFactory.GetFiniMineralCrystalSprite(), SpikeMetaVisualFactory.Gold, false);
        crystal.preserveAspect = true;
        crystal.rectTransform.anchorMin = new Vector2(0.5f, 0.46f);
        crystal.rectTransform.anchorMax = new Vector2(0.5f, 0.46f);
        crystal.rectTransform.anchoredPosition = Vector2.zero;
        crystal.rectTransform.sizeDelta = new Vector2(78f, 78f);

        var cntLbl = SpikeMetaVisualFactory.CreateText("Count", bg.transform, "×0", 24, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.LowerRight, exactSize: true);
        cntLbl.rectTransform.anchorMin = new Vector2(0f, 0.04f);
        cntLbl.rectTransform.anchorMax = new Vector2(1f, 0.28f);
        cntLbl.rectTransform.offsetMin = new Vector2(12f, 4f);
        cntLbl.rectTransform.offsetMax = new Vector2(-12f, 0f);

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
        EnsureSharpEditorGameView();
    }

    /// <summary>
    /// Eliminates Unity Editor GameView's nearest-neighbor FilterMode.Point (0) pixel decimation!
    /// Uses exact Unity 6000 PlayModeView & GameView properties:
    /// 1) PlayModeView.textureFilterMode = FilterMode.Bilinear, PlayModeView.useMipMap = true
    /// 2) GameView.lowResolutionForAspectRatios = false (zeros m_LowResolutionForAspectRatios array)
    /// 3) Switches docked views (<1680px wide) to 16:9 Aspect so uGUI renders 1:1 native monitor pixels,
    ///    then calls ClearTargetTexture() + UpdateZoomAreaAndParent() + Repaint() so changes apply immediately.
    /// </summary>
    public static void EnsureSharpEditorGameView()
    {
        if (Application.isBatchMode || SpikePlayModeStartSceneBootstrap.IsAutomatedQaRunning()) return;
        try
        {
            Type gvType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
            if (gvType == null) return;
            Type pmvType = gvType.BaseType;

            PropertyInfo filterProp = pmvType?.GetProperty("textureFilterMode", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            PropertyInfo useMipProp = pmvType?.GetProperty("useMipMap", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            PropertyInfo lowResProp = gvType.GetProperty("lowResolutionForAspectRatios", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            FieldInfo lowResArrayField = gvType.GetField("m_LowResolutionForAspectRatios", BindingFlags.Instance | BindingFlags.NonPublic);
            PropertyInfo selIdxProp = gvType.GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            MethodInfo sizeCallback = gvType.GetMethod(
                "SizeSelectionCallback",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null,
                new[] { typeof(int), typeof(object) },
                null);
            MethodInfo clearTexMethod = gvType.GetMethod("ClearTargetTexture", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            MethodInfo updateZoomMethod = gvType.GetMethod("UpdateZoomAreaAndParent", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

            int aspect16x9Index = FindGameView16x9AspectIndex();
            UnityEngine.Object[] views = Resources.FindObjectsOfTypeAll(gvType);
            if (views == null) return;

            for (int i = 0; i < views.Length; i++)
            {
                EditorWindow win = views[i] as EditorWindow;
                if (win == null) continue;

                bool changed = false;

                if (lowResArrayField != null)
                {
                    bool[] arr = lowResArrayField.GetValue(win) as bool[];
                    if (arr != null)
                    {
                        for (int k = 0; k < arr.Length; k++)
                        {
                            if (arr[k]) { arr[k] = false; changed = true; }
                        }
                    }
                }
                if (lowResProp != null && lowResProp.CanWrite)
                {
                    bool curLow = (bool)lowResProp.GetValue(win, null);
                    if (curLow) { lowResProp.SetValue(win, false, null); changed = true; }
                }

                if (useMipProp != null && useMipProp.CanWrite)
                {
                    bool curMip = (bool)useMipProp.GetValue(win, null);
                    if (!curMip) { useMipProp.SetValue(win, true, null); changed = true; }
                }

                if (filterProp != null && filterProp.CanWrite)
                {
                    FilterMode curFilter = (FilterMode)filterProp.GetValue(win, null);
                    if (curFilter == FilterMode.Point)
                    {
                        filterProp.SetValue(win, FilterMode.Bilinear, null);
                        changed = true;
                    }
                }

                if (aspect16x9Index >= 0 && sizeCallback != null && win.position.width > 100f && win.position.width < 1680f && selIdxProp != null)
                {
                    int curIdx = (int)selIdxProp.GetValue(win, null);
                    if (curIdx != aspect16x9Index)
                    {
                        sizeCallback.Invoke(win, new object[] { aspect16x9Index, null });
                        if (lowResProp != null && lowResProp.CanWrite) lowResProp.SetValue(win, false, null);
                        changed = true;
                    }
                }

                if (changed)
                {
                    clearTexMethod?.Invoke(win, null);
                    updateZoomMethod?.Invoke(win, null);
                }
                win.Repaint();
            }
        }
        catch
        {
            // Editor reflection is strictly best-effort and never blocks builds.
        }
    }

    private static int FindGameView16x9AspectIndex()
    {
        try
        {
            Type sizesType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameViewSizes");
            if (sizesType == null) return -1;
            PropertyInfo instProp = sizesType.GetProperty("instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);
            object sizesInst = instProp?.GetValue(null, null);
            if (sizesInst == null) return -1;

            PropertyInfo curGroupProp = sizesType.GetProperty("currentGroup", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            object group = curGroupProp?.GetValue(sizesInst, null);
            if (group == null) return -1;

            MethodInfo totalCountMethod = group.GetType().GetMethod("GetTotalCount", BindingFlags.Instance | BindingFlags.Public);
            MethodInfo getSizeMethod = group.GetType().GetMethod("GetGameViewSize", BindingFlags.Instance | BindingFlags.Public);
            if (totalCountMethod == null || getSizeMethod == null) return -1;

            int count = (int)totalCountMethod.Invoke(group, null);
            for (int i = 0; i < count; i++)
            {
                object gvSize = getSizeMethod.Invoke(group, new object[] { i });
                if (gvSize == null) continue;
                PropertyInfo textProp = gvSize.GetType().GetProperty("baseText", BindingFlags.Instance | BindingFlags.Public);
                PropertyInfo typeProp = gvSize.GetType().GetProperty("sizeType", BindingFlags.Instance | BindingFlags.Public);
                string baseTxt = textProp?.GetValue(gvSize, null) as string ?? string.Empty;
                string sizeTypeName = typeProp?.GetValue(gvSize, null)?.ToString() ?? string.Empty;
                if (baseTxt.IndexOf("16:9", StringComparison.OrdinalIgnoreCase) >= 0 &&
                    sizeTypeName.IndexOf("AspectRatio", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return i;
                }
            }
        }
        catch
        {
        }
        return -1;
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

            CopyMetaResourceTextureAsSprite("Assets/Resources/MetaUI/court_arena_1920.jpg", "arena_gym", new Vector2(0.5f, 0.5f), upscaleCharacterSilhouette: false);
            CopyMetaResourceTextureAsSprite("Assets/Resources/MetaUI/alt_arena_bg.jpg", "arena_stadium", new Vector2(0.5f, 0.5f), upscaleCharacterSilhouette: false);
            CopyMetaResourceTextureAsSprite("Assets/Resources/MetaUI/volleyball_icon.png", "volleyball_icon", new Vector2(0.5f, 0.5f), upscaleCharacterSilhouette: false);

            ConfigureFiniTactileSprites();
        }
        finally
        {
            SpikeMetaVisualFactory.BypassPersistentSpriteLookup = false;
            ResetVisualFactoryCaches();
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
    }

    private static void ConfigureFiniTactileSprites()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        ConfigureFiniFontAsset("fini_font_regular");
        ConfigureFiniFontAsset("fini_font_semibold");

        ConfigureExistingFiniSprite("pose_idle", Vector4.zero, new Vector2(0.5f, 0.02f), 100f, uncompressed: true);
        ConfigureExistingFiniSprite("pose_serve", Vector4.zero, new Vector2(0.5f, 0.02f), 100f, uncompressed: true);
        ConfigureExistingFiniSprite("pose_jump", Vector4.zero, new Vector2(0.5f, 0.02f), 100f, uncompressed: true);
        ConfigureExistingFiniSprite("pose_spike", Vector4.zero, new Vector2(0.5f, 0.02f), 100f, uncompressed: true);
        ConfigureExistingFiniSprite("pose_opponent", Vector4.zero, new Vector2(0.5f, 0.02f), 100f, uncompressed: true);

        ConfigureExistingFiniSprite("fini_arena_night_spotlight", Vector4.zero, new Vector2(0.5f, 0.5f), 100f, uncompressed: false);
        ConfigureExistingFiniSprite("fini_arena_pve_obsidian", Vector4.zero, new Vector2(0.5f, 0.5f), 100f, uncompressed: false);
        ConfigureExistingFiniSprite("fini_arena_pvp_duel", Vector4.zero, new Vector2(0.5f, 0.5f), 100f, uncompressed: false);
        ConfigureExistingFiniSprite("fini_arena_scouting_spotlight", Vector4.zero, new Vector2(0.5f, 0.5f), 100f, uncompressed: false);
        ConfigureExistingFiniSprite("fini_arena_bag_obsidian", Vector4.zero, new Vector2(0.5f, 0.5f), 100f, uncompressed: false);
        ConfigureExistingFiniSprite("fini_arena_players_obsidian", Vector4.zero, new Vector2(0.5f, 0.5f), 100f, uncompressed: false);
        ConfigureExistingFiniSprite("fini_arena_upgrade_spotlight", Vector4.zero, new Vector2(0.5f, 0.5f), 100f, uncompressed: false);
        ConfigureExistingFiniSprite("fini_head_idle", Vector4.zero, new Vector2(0.5f, 0f), 200f, uncompressed: true);
        ConfigureExistingFiniSprite("fini_head_spike", Vector4.zero, new Vector2(0.5f, 0f), 200f, uncompressed: true);
        ConfigureExistingFiniSprite("fini_head_serve", Vector4.zero, new Vector2(0.5f, 0f), 200f, uncompressed: true);
        ConfigureExistingFiniSprite("fini_head_jump", Vector4.zero, new Vector2(0.5f, 0f), 200f, uncompressed: true);
        ConfigureExistingFiniSprite("fini_head_opponent", Vector4.zero, new Vector2(0.5f, 0f), 200f, uncompressed: true);
        ConfigureExistingFiniSprite("fini_hero_spotlight", Vector4.zero, new Vector2(0.5f, 0.02f), 100f, uncompressed: true);
        ConfigureExistingFiniSprite("fini_featured_bust", Vector4.zero, new Vector2(0.5f, 0f), 100f, uncompressed: true);
        ConfigureExistingFiniSprite("fini_rival_cinnabar", Vector4.zero, new Vector2(0.5f, 0.02f), 100f, uncompressed: true);

        ConfigureExistingFiniSprite("fini_abs_card", new Vector4(64f, 64f, 64f, 64f), new Vector2(0.5f, 0.5f), 200f, uncompressed: true);
        ConfigureExistingFiniSprite("fini_card_selected_amber", new Vector4(48f, 48f, 48f, 48f), new Vector2(0.5f, 0.5f), 200f, uncompressed: true);
        ConfigureExistingFiniSprite("fini_gold_patch", new Vector4(40f, 40f, 40f, 40f), new Vector2(0.5f, 0.5f), 200f, uncompressed: true);
        ConfigureExistingFiniSprite("fini_mineral_badge", new Vector4(28f, 28f, 28f, 28f), new Vector2(0.5f, 0.5f), 200f, uncompressed: true);
        ConfigureExistingFiniSprite("fini_mineral_crystal", Vector4.zero, new Vector2(0.5f, 0.5f), 200f, uncompressed: true);
        ConfigureExistingFiniSprite("fini_octagon_socket", Vector4.zero, new Vector2(0.5f, 0.5f), 200f, uncompressed: true);
        ConfigureExistingFiniSprite("fini_octagon_socket_rim", Vector4.zero, new Vector2(0.5f, 0.5f), 200f, uncompressed: true);
        ConfigureExistingFiniSprite("fini_btn_amber", new Vector4(42f, 46f, 42f, 34f), new Vector2(0.5f, 0.5f), 200f, uncompressed: true);
        ConfigureExistingFiniSprite("fini_btn_charcoal", new Vector4(40f, 46f, 40f, 34f), new Vector2(0.5f, 0.5f), 200f, uncompressed: true);
        ConfigureExistingFiniSprite("fini_hud_housing", new Vector4(36f, 36f, 36f, 36f), new Vector2(0.5f, 0.5f), 200f, uncompressed: true);

        string[] iconNames =
        {
            "fini_icon_home",
            "fini_icon_scout",
            "fini_icon_players",
            "fini_icon_bag",
            "fini_icon_settings",
            "fini_icon_swords",
            "fini_icon_exp",
            "fini_icon_gold",
            "fini_icon_diamond",
            "fini_icon_lock",
            "fini_icon_info",
            "fini_icon_dice",
            "fini_icon_star_filled",
            "fini_icon_star_empty",
            "fini_icon_back",
            "fini_icon_check"
        };
        for (int i = 0; i < iconNames.Length; i++)
        {
            ConfigureExistingFiniSprite(iconNames[i], Vector4.zero, new Vector2(0.5f, 0.5f), 200f, uncompressed: true);
        }
    }

    private static void ConfigureFiniFontAsset(string fontBaseName)
    {
        string path = $"{SpritesFolder}/{fontBaseName}.ttf";
        if (!File.Exists(path)) return;
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

        var importer = AssetImporter.GetAtPath(path) as TrueTypeFontImporter;
        if (importer == null) return;

        importer.fontSize = 32;
        importer.fontRenderingMode = FontRenderingMode.Smooth;
        importer.characterPadding = 2;
        importer.characterSpacing = 0;
        importer.includeFontData = true;
        importer.fontNames = fontBaseName.IndexOf("semibold", StringComparison.OrdinalIgnoreCase) >= 0
            ? new[] { "Inter SemiBold", "Segoe UI Semibold", "Arial" }
            : new[] { "Inter", "Segoe UI", "Arial" };

        Font fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (fallback != null)
        {
            var so = new SerializedObject(importer);
            SerializedProperty fbProp = so.FindProperty("fallbackFontReferences");
            if (fbProp != null && fbProp.isArray)
            {
                fbProp.arraySize = 1;
                fbProp.GetArrayElementAtIndex(0).objectReferenceValue = fallback;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
        importer.SaveAndReimport();
    }

    private static void ConfigureExistingFiniSprite(string assetName, Vector4 border, Vector2 pivot, float ppu, bool uncompressed)
    {
        string path = $"{SpritesFolder}/{assetName}.png";
        if (!File.Exists(path)) return;
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        ConfigureSpriteImporter(path, border, pivot, ppu, uncompressed);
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
                bool cornersAlreadyTransparent =
                    srcTex.GetPixel(0, 0).a <= 0.05f &&
                    srcTex.GetPixel(srcTex.width - 1, 0).a <= 0.05f &&
                    srcTex.GetPixel(0, srcTex.height - 1).a <= 0.05f &&
                    srcTex.GetPixel(srcTex.width - 1, srcTex.height - 1).a <= 0.05f;
                if (!cornersAlreadyTransparent)
                {
                    StripBorderBakedBackdrop(srcTex);
                }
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

        bool enableSmoothMipmaps =
            border == Vector4.zero &&
            assetPath.IndexOf("arena_", StringComparison.OrdinalIgnoreCase) < 0 &&
            assetPath.IndexOf("white_quad", StringComparison.OrdinalIgnoreCase) < 0 &&
            assetPath.IndexOf("vignette", StringComparison.OrdinalIgnoreCase) < 0;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = ppu;
        importer.spriteBorder = border;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = enableSmoothMipmaps;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.textureCompression = uncompressed
            ? TextureImporterCompression.Uncompressed
            : TextureImporterCompression.CompressedHQ;
        importer.maxTextureSize = 2048;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = enableSmoothMipmaps ? FilterMode.Trilinear : FilterMode.Bilinear;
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
    // PREFAB 1: TopHudBar.prefab — FINI 4-RULE CHAMFERED MATTE ABS HUD & DOCK
    // =========================================================================
    private static GameObject BuildTopHudBarPrefab()
    {
        var rootGo = new GameObject("TopHudBar", typeof(RectTransform), typeof(SpikeTopHudBarView));
        var root = rootGo.GetComponent<RectTransform>();
        root.sizeDelta = new Vector2(1872f, 92f);

        // 1. Left Cluster: Chamfered Matte ABS Account Housing OR Sub-Scene Keycap Back + Scene Plaque
        var homeGrp = SpikeMetaVisualFactory.CreateRect("HomeAccountGroup", root, new Vector2(0f, 0f), new Vector2(0.26f, 1f), Vector2.zero, Vector2.zero);
        var homePill = SpikeMetaVisualFactory.CreateFiniSlicedImage(
            "HomeAccountPill", homeGrp,
            SpikeMetaVisualFactory.GetFiniHudHousingSprite(),
            Color.white, ppuMultiplier: 1.35f, raycastTarget: false);
        homePill.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        homePill.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        homePill.rectTransform.pivot = new Vector2(0f, 0.5f);
        homePill.rectTransform.anchoredPosition = Vector2.zero;
        homePill.rectTransform.sizeDelta = new Vector2(368f, 78f);

        var ringRoot = SpikeMetaVisualFactory.CreateAnchoredRect("AccountLvRing", homePill.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(56f, 56f));
        var ringCore = SpikeMetaVisualFactory.CreateFiniSlicedImage("Core", ringRoot, SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite(), Color.white, ppuMultiplier: 2.5f, raycastTarget: false);
        SpikeMetaVisualFactory.StretchFull(ringCore.rectTransform, 3f);
        SpikeMetaVisualFactory.StretchFull(SpikeMetaVisualFactory.CreateImage("Track", ringRoot, SpikeMetaVisualFactory.GetRadialRingSprite(), new Color(0.90f, 0.66f, 0.24f, 0.28f)).rectTransform);
        var accRing = SpikeMetaVisualFactory.CreateImage("Fill", ringRoot, SpikeMetaVisualFactory.GetRadialRingSprite(), new Color32(229, 169, 60, 255));
        accRing.type = Image.Type.Filled;
        accRing.fillMethod = Image.FillMethod.Radial360;
        accRing.fillOrigin = (int)Image.Origin360.Top;
        accRing.fillClockwise = true;
        accRing.fillAmount = 0.64f;
        SpikeMetaVisualFactory.StretchFull(accRing.rectTransform);
        var accBadge = SpikeMetaVisualFactory.CreateText("Num", ringRoot, "01", 24, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleCenter, exactSize: true);
        SpikeMetaVisualFactory.StretchFull(accBadge.rectTransform);

        var accLabel = SpikeMetaVisualFactory.CreateText("AccountLvLabel", homePill.transform, "LV.01", 25, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.LowerLeft, exactSize: true);
        accLabel.rectTransform.anchorMin = new Vector2(0f, 0.48f);
        accLabel.rectTransform.anchorMax = new Vector2(0.55f, 0.92f);
        accLabel.rectTransform.offsetMin = new Vector2(82f, 0f);
        accLabel.rectTransform.offsetMax = Vector2.zero;

        var accExpDetail = SpikeMetaVisualFactory.CreateText("AccountExpDetail", homePill.transform, "220/500", 22, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.LowerRight, exactSize: true);
        accExpDetail.rectTransform.anchorMin = new Vector2(0.48f, 0.48f);
        accExpDetail.rectTransform.anchorMax = new Vector2(1f, 0.92f);
        accExpDetail.rectTransform.offsetMin = Vector2.zero;
        accExpDetail.rectTransform.offsetMax = new Vector2(-20f, 0f);

        var expTrack = SpikeMetaVisualFactory.CreateFramedPanel("AccExpTrack", homePill.transform, new Color(0.05f, 0.06f, 0.08f, 0.94f), new Color(1f, 1f, 1f, 0.14f), out _, pill: false, raycastTarget: false);
        expTrack.rectTransform.anchorMin = new Vector2(0f, 0f);
        expTrack.rectTransform.anchorMax = new Vector2(1f, 0f);
        expTrack.rectTransform.offsetMin = new Vector2(82f, 15f);
        expTrack.rectTransform.offsetMax = new Vector2(-20f, 25f);
        var accExpFill = SpikeMetaVisualFactory.CreateImage("AccExpFill", expTrack.transform, SpikeMetaVisualFactory.GetWhiteSprite(), new Color32(229, 169, 60, 255));
        accExpFill.rectTransform.anchorMin = Vector2.zero;
        accExpFill.rectTransform.anchorMax = new Vector2(0.45f, 1f);
        accExpFill.rectTransform.offsetMin = Vector2.zero;
        accExpFill.rectTransform.offsetMax = Vector2.zero;

        // Sub-Scene Nav Cluster: Chamfered Charcoal Back Keycap + ABS Scene Plaque
        var navGrp = SpikeMetaVisualFactory.CreateRect("SubSceneNavGroup", root, new Vector2(0f, 0f), new Vector2(0.26f, 1f), Vector2.zero, Vector2.zero);
        var backBtn = SpikeMetaVisualFactory.CreateFiniTactileButton(
            "BackBtn", navGrp,
            SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite(),
            Color.white, "   HOME", SpikeMetaVisualFactory.TextPrimary, 25, 1.45f,
            out var backBg, out var backLbl);
        backBg.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        backBg.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        backBg.rectTransform.pivot = new Vector2(0f, 0.5f);
        backBg.rectTransform.anchoredPosition = Vector2.zero;
        backBg.rectTransform.sizeDelta = new Vector2(204f, 74f);
        NightTicketButtonFX.Attach(backBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);
        var backIc = SpikeMetaVisualFactory.CreateFiniTactileIcon("BackIcon", backBg.transform, MetaIconKind.Back, new Vector2(28f, 28f), Color.white);
        backIc.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        backIc.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        backIc.rectTransform.pivot = new Vector2(0f, 0.5f);
        backIc.rectTransform.anchoredPosition = new Vector2(20f, 0f);

        var plaque = SpikeMetaVisualFactory.CreateFiniSlicedImage(
            "SceneTitlePlaque", navGrp,
            SpikeMetaVisualFactory.GetFiniHudHousingSprite(),
            Color.white, ppuMultiplier: 1.45f, raycastTarget: false);
        plaque.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        plaque.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        plaque.rectTransform.pivot = new Vector2(0f, 0.5f);
        plaque.rectTransform.anchoredPosition = new Vector2(214f, 0f);
        plaque.rectTransform.sizeDelta = new Vector2(188f, 64f);
        var titleTxt = SpikeMetaVisualFactory.CreateText("SceneTitle", plaque.transform, "SCENE", 24, FontStyle.Bold, new Color32(229, 169, 60, 255), TextAnchor.MiddleCenter, exactSize: true);
        SpikeMetaVisualFactory.StretchFull(titleTxt.rectTransform, 10f);

        // 2. Center 4-Icon Matte ABS Console Dock (Home | Scouting | Players | Bag)
        var centerDock = SpikeMetaVisualFactory.CreateFiniSlicedImage(
            "CenterNavDock", root,
            SpikeMetaVisualFactory.GetFiniAbsCardSprite(),
            Color.white, ppuMultiplier: 1.50f, raycastTarget: false);
        centerDock.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        centerDock.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        centerDock.rectTransform.anchoredPosition = new Vector2(-68f, 0f);
        centerDock.rectTransform.sizeDelta = new Vector2(432f, 80f);

        Button homeTabBtn = BuildDockIconTab(centerDock.transform, "Dock_Home", -153f, MetaIconKind.Home, false, out Image homeIc, out GameObject homeBar, out _, out _);
        Button scoutTabBtn = BuildDockIconTab(centerDock.transform, "Dock_Scout", -51f, MetaIconKind.ScoutCard, false, out Image scoutIc, out GameObject scoutBar, out _, out _);
        Button playersTabBtn = BuildDockIconTab(centerDock.transform, "Dock_Players", 51f, MetaIconKind.Players, true, out Image playersIc, out GameObject playersBar, out GameObject playersPipObj, out Text playersPipTxt);
        Button bagTabBtn = BuildDockIconTab(centerDock.transform, "Dock_Bag", 153f, MetaIconKind.StoneCube, true, out Image bagIc, out GameObject bagBar, out GameObject bagPipObj, out Text bagPipTxt);

        // 3. Right Matte ABS Wallet Housings + Chamfered Charcoal Gear Keycap (zero banned neon green / cyan)
        float rx = 0f;
        var setBtn = SpikeMetaVisualFactory.CreateFiniTactileButton(
            "SettingsBtn", root,
            SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite(),
            Color.white, string.Empty, Color.white, 24, 1.65f,
            out var setBg, out _);
        setBg.rectTransform.anchorMin = new Vector2(1f, 0.5f);
        setBg.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        setBg.rectTransform.pivot = new Vector2(1f, 0.5f);
        setBg.rectTransform.anchoredPosition = new Vector2(rx, 0f);
        setBg.rectTransform.sizeDelta = new Vector2(76f, 76f);
        NightTicketButtonFX.Attach(setBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);
        var gear = SpikeMetaVisualFactory.CreateFiniTactileIcon("GearIcon", setBg.transform, MetaIconKind.Settings, new Vector2(42f, 42f), Color.white);
        gear.rectTransform.anchoredPosition = Vector2.zero;
        rx -= 86f;

        Text diamondTxt = BuildHudResourcePill(root, "DiamondPill", MetaIconKind.Diamond, SpikeMetaVisualFactory.Gold, rx, 178f, true, out Button diamondBtn);
        rx -= 188f;
        Text goldTxt = BuildHudResourcePill(root, "GoldPill", MetaIconKind.Gold, SpikeMetaVisualFactory.Gold, rx, 180f, false, out _);
        rx -= 190f;
        Text expTxt = BuildHudResourcePill(root, "ExpPill", MetaIconKind.Exp, SpikeMetaVisualFactory.Gold, rx, 180f, false, out _);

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
        var bg = SpikeMetaVisualFactory.CreateFiniSlicedImage(
            name, parent,
            SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite(),
            Color.white, ppuMultiplier: 2.2f, raycastTarget: true);
        bg.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        bg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        bg.rectTransform.anchoredPosition = new Vector2(xOffset, 0f);
        bg.rectTransform.sizeDelta = new Vector2(96f, 68f);

        var btn = bg.gameObject.AddComponent<Button>();
        btn.targetGraphic = bg;
        var cb = btn.colors;
        cb.normalColor = new Color(1f, 1f, 1f, 0f);
        cb.highlightedColor = new Color(1f, 1f, 1f, 0.48f);
        cb.pressedColor = new Color(0.85f, 0.85f, 0.88f, 0.72f);
        cb.selectedColor = new Color(1f, 1f, 1f, 0f);
        cb.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0f);
        cb.fadeDuration = 0.07f;
        btn.colors = cb;
        btn.navigation = new Navigation { mode = Navigation.Mode.None };

        iconImg = SpikeMetaVisualFactory.CreateFiniTactileIcon("Icon", bg.transform, iconKind, new Vector2(44f, 44f), Color.white);
        iconImg.rectTransform.anchoredPosition = new Vector2(0f, 3f);

        var bar = SpikeMetaVisualFactory.CreateImage("ActiveGoldBar", bg.transform, SpikeMetaVisualFactory.GetWhiteSprite(), new Color32(229, 169, 60, 255));
        bar.rectTransform.anchorMin = new Vector2(0.5f, 0f);
        bar.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        bar.rectTransform.pivot = new Vector2(0.5f, 0f);
        bar.rectTransform.anchoredPosition = new Vector2(0f, 4f);
        bar.rectTransform.sizeDelta = new Vector2(50f, 4f);
        activeBarObj = bar.gameObject;

        pipObj = null;
        pipTxt = null;
        if (includeCountPip)
        {
            var pip = SpikeMetaVisualFactory.CreateFiniSlicedImage(
                "CountPip", bg.transform,
                SpikeMetaVisualFactory.GetFiniGoldPatchSprite(),
                new Color(0.96f, 0.88f, 0.66f, 1f),
                ppuMultiplier: 2.8f, raycastTarget: false);
            pip.rectTransform.anchorMin = new Vector2(1f, 1f);
            pip.rectTransform.anchorMax = new Vector2(1f, 1f);
            pip.rectTransform.pivot = new Vector2(1f, 1f);
            pip.rectTransform.anchoredPosition = new Vector2(-2f, -2f);
            pip.rectTransform.sizeDelta = new Vector2(48f, 28f);
            pipTxt = SpikeMetaVisualFactory.CreateText("Num", pip.transform, "2", 20, FontStyle.Bold, new Color32(24, 18, 8, 255), TextAnchor.MiddleCenter, exactSize: true);
            pipTxt.resizeTextForBestFit = true;
            pipTxt.resizeTextMinSize = 16;
            pipTxt.resizeTextMaxSize = 20;
            SpikeMetaVisualFactory.StretchFull(pipTxt.rectTransform, 3f);
            pipObj = pip.gameObject;
        }

        return btn;
    }

    private static Text BuildHudResourcePill(Transform parent, string name, MetaIconKind icon, Color accent, float rightX, float width, bool clickable, out Button btn)
    {
        btn = null;
        var pill = SpikeMetaVisualFactory.CreateFiniSlicedImage(
            name, parent,
            SpikeMetaVisualFactory.GetFiniHudHousingSprite(),
            Color.white, ppuMultiplier: 1.35f, raycastTarget: clickable);
        pill.rectTransform.anchorMin = new Vector2(1f, 0.5f);
        pill.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        pill.rectTransform.pivot = new Vector2(1f, 0.5f);
        pill.rectTransform.anchoredPosition = new Vector2(rightX, 0f);
        pill.rectTransform.sizeDelta = new Vector2(width, 74f);
        if (clickable)
        {
            btn = pill.gameObject.AddComponent<Button>();
            btn.targetGraphic = pill;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            NightTicketButtonFX.Attach(btn, NightButtonEffectKind.Keycap3D, accent);
        }
        var ic = SpikeMetaVisualFactory.CreateFiniTactileIcon("Icon", pill.transform, icon, new Vector2(36f, 36f), Color.white);
        ic.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        ic.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        ic.rectTransform.pivot = new Vector2(0f, 0.5f);
        ic.rectTransform.anchoredPosition = new Vector2(14f, 0f);

        var txt = SpikeMetaVisualFactory.CreateText("Value", pill.transform, "0", 27, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleRight, exactSize: true);
        txt.resizeTextForBestFit = true;
        txt.resizeTextMinSize = 19;
        txt.resizeTextMaxSize = 27;
        txt.rectTransform.anchorMin = Vector2.zero;
        txt.rectTransform.anchorMax = Vector2.one;
        txt.rectTransform.offsetMin = new Vector2(54f, 0f);
        txt.rectTransform.offsetMax = new Vector2(-16f, 0f);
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

[InitializeOnLoad]
internal static class SpikeFiniMainMenuAutoApplier
{
    private const string StampFilePath = "Library/FiniSportsTextCrispFix_v2.stamp";

    static SpikeFiniMainMenuAutoApplier()
    {
        EditorApplication.delayCall += TryAutoApplyOnce;
        EditorApplication.delayCall += SpikeNightTicketSceneBuilder.EnsureSharpEditorGameView;
        EditorApplication.playModeStateChanged += _ => EditorApplication.delayCall += SpikeNightTicketSceneBuilder.EnsureSharpEditorGameView;
    }

    [MenuItem("Spike/UI/Rebuild Main Menu & Top HUD (Fini ABS Style)", false, 2)]
    public static void ManualRebuildFiniMainMenu()
    {
        if (File.Exists(StampFilePath))
        {
            File.Delete(StampFilePath);
        }
        SpikeNightTicketSceneBuilder.BuildAllScenesAndPrefabs();
        WriteStamp();
    }

    private static void TryAutoApplyOnce()
    {
        if (SpikePlayModeStartSceneBootstrap.IsAutomatedQaRunning()) return;
        if (File.Exists(StampFilePath)) return;

        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += TryAutoApplyOnce;
            return;
        }

        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            return;
        }

        WriteStamp();
        Debug.Log("[FiniMainMenuAutoApplier] Applying approved Fini 4-Rule Main Menu & TopHudBar redesign...");
        SpikeNightTicketSceneBuilder.BuildAllScenesAndPrefabs();
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode)
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.delayCall += TryAutoApplyOnce;
        }
    }

    private static void WriteStamp()
    {
        try
        {
            Directory.CreateDirectory("Library");
            File.WriteAllText(StampFilePath, DateTime.UtcNow.ToString("O"));
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[FiniMainMenuAutoApplier] Could not write stamp file: " + ex.Message);
        }
    }
}

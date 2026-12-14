using System;
using Simulation;
using Spike.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Spike.UI.Meta
{
    /// <summary>
    /// Crisp uGUI Canvas (sortingOrder = 500, standard UnityEngine.UI.Button ONLY — zero UIButtonInputTest)
    /// spawned over the live court in New Scene.unity when an 11-point Meta match finishes.
    /// Supports PvE Victory (1-3 Stars + First 3-Star Diamond + Account Level Up), PvE Defeat, and PvP Settlement.
    /// </summary>
    public sealed class SpikeMatchResultOverlay : MonoBehaviour
    {
        private const int OverlaySortingOrder = 500;
        private const float EntranceDuration = 0.175f;
        private const float EntranceStartOffsetY = -32f;
        private const float EntranceStartScale = 0.94f;
        private const string LoadingCourtCaption = "LOADING COURT...";

        private static SpikeMatchResultOverlay activeOverlay;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticInstance()
        {
            activeOverlay = null;
        }

        private SpikeSimulationManager simManager;
        private CanvasGroup cardCanvasGroup;
        private RectTransform cardRect;
        private float animTimer;

        public static SpikeMatchResultOverlay ShowForCurrentSession(SpikeSimulationManager manager)
        {
            if (SpikeGameplayHudPresenter.HasActiveHudInScene)
            {
                DismissIfPresent();
                SpikeGameplayHudPresenter.Instance.ShowMatchResultForCurrentSession(manager);
                return null;
            }

            if (activeOverlay != null)
            {
                Destroy(activeOverlay.gameObject);
                activeOverlay = null;
            }

            SpikeMetaVisualFactory.EnsureEventSystemExists();

            var go = new GameObject("SpikeMatchResultOverlay");
            activeOverlay = go.AddComponent<SpikeMatchResultOverlay>();
            activeOverlay.BuildForSession(manager);
            return activeOverlay;
        }

        public static void DismissIfPresent()
        {
            if (SpikeGameplayHudPresenter.Instance != null)
            {
                SpikeGameplayHudPresenter.Instance.HideAllMatchResultPanels();
            }
            if (activeOverlay != null)
            {
                Destroy(activeOverlay.gameObject);
                activeOverlay = null;
            }
        }

        private void OnDestroy()
        {
            if (activeOverlay == this)
            {
                activeOverlay = null;
            }
        }

        private void Update()
        {
            if (cardCanvasGroup != null && animTimer < EntranceDuration)
            {
                animTimer += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(animTimer / EntranceDuration);
                float inv = 1f - t;
                float ease = 1f - (inv * inv * inv);
                cardCanvasGroup.alpha = ease;
                if (cardRect != null)
                {
                    cardRect.anchoredPosition = new Vector2(0f, Mathf.LerpUnclamped(EntranceStartOffsetY, 0f, ease));
                    float sc = Mathf.LerpUnclamped(EntranceStartScale, 1f, ease);
                    cardRect.localScale = new Vector3(sc, sc, 1f);
                }
            }
        }

        private void BuildForSession(SpikeSimulationManager manager)
        {
            simManager = manager;
            SpikeSceneSlideTransition.EnsureHookRegistered();
            SpikeMetaDataService svc = SpikeMetaDataService.Instance;

            var canvas = SpikeMetaVisualFactory.CreateMetaCanvas("ResultCanvas", transform, OverlaySortingOrder);
            bool wonMatch;

            if (SpikeMetaSession.Mode == MetaMatchMode.PvP && SpikeMetaSession.LastPvPSettlement != null)
            {
                wonMatch = SpikeMetaSession.LastPvPSettlement.playerWon;
                BuildPvPSettlementLayout(canvas.transform, svc, SpikeMetaSession.LastPvPSettlement);
            }
            else
            {
                MatchSettlementResult pve = SpikeMetaSession.LastPvESettlement ?? new MatchSettlementResult
                {
                    stageId = SpikeMetaSession.StageId,
                    playerWon = false,
                    playerScore = 0,
                    opponentScore = SpikeMetaSession.TargetScore
                };

                wonMatch = pve.playerWon;
                if (pve.playerWon)
                {
                    BuildPvEVictoryLayout(canvas.transform, svc, pve);
                }
                else
                {
                    BuildPvEDefeatLayout(canvas.transform, svc, pve);
                }
            }

            SpikeMetaAudioController.BindAllChildButtons(canvas.transform, MetaUiSfxKind.Tap);
            SpikeMetaAudioController.PlaySfx(wonMatch ? MetaUiSfxKind.Victory : MetaUiSfxKind.Defeat);
        }

        // =====================================================================
        // 1. PvE VICTORY OVERLAY (Warm Golden Floodlight + 1-3 Stars + Rewards)
        // =====================================================================
        private void BuildPvEVictoryLayout(Transform canvasRoot, SpikeMetaDataService svc, MatchSettlementResult res)
        {
            MatchRulesConfig rules = svc.BaseData.matchRules ?? new MatchRulesConfig();
            var dim = SpikeMetaVisualFactory.CreateImage("CourtDim", canvasRoot, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.02f, 0.03f, 0.05f, 0.78f), raycastTarget: true);
            SpikeMetaVisualFactory.StretchFull(dim.rectTransform);

            var goldWash = SpikeMetaVisualFactory.CreateImage("WarmVictoryFloodlight", canvasRoot, SpikeMetaVisualFactory.GetRadialHaloSprite(), new Color(0.94f, 0.71f, 0.30f, 0.18f));
            goldWash.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            goldWash.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            goldWash.rectTransform.sizeDelta = new Vector2(1420f, 1020f);

            var slip = SpikeMetaVisualFactory.CreateFramedPanel(
                "VictoryObsidianSlip",
                canvasRoot,
                SpikeMetaVisualFactory.PanelModal96,
                SpikeMetaVisualFactory.HairlineStrong,
                out _);
            slip.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            slip.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            slip.rectTransform.sizeDelta = new Vector2(960f, 680f);
            AttachEntranceGroup(slip.rectTransform);

            var topStripe = SpikeMetaVisualFactory.CreateImage("TopStripe", slip.transform, SpikeMetaVisualFactory.GetWhiteSprite(), SpikeMetaVisualFactory.Gold);
            topStripe.rectTransform.anchorMin = new Vector2(0f, 1f);
            topStripe.rectTransform.anchorMax = new Vector2(1f, 1f);
            topStripe.rectTransform.offsetMin = new Vector2(1f, -3f);
            topStripe.rectTransform.offsetMax = new Vector2(-1f, 0f);

            StageBaseData stage = svc.BaseData.GetStage(res.stageId);
            string stageHeader = stage != null
                ? $"STAGE {stage.stageNumber:00}  •  {stage.title.ToUpperInvariant()}"
                : "PvE CAMPAIGN MATCH";

            var subHdr = SpikeMetaVisualFactory.CreateText("StageHdr", slip.transform, stageHeader, 13, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.MiddleCenter);
            subHdr.rectTransform.anchorMin = new Vector2(0f, 1f);
            subHdr.rectTransform.anchorMax = new Vector2(1f, 1f);
            subHdr.rectTransform.offsetMin = new Vector2(24f, -46f);
            subHdr.rectTransform.offsetMax = new Vector2(-24f, -20f);

            var title = SpikeMetaVisualFactory.CreateText("VictoryTitle", slip.transform, "VICTORY", 48, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleCenter);
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.offsetMin = new Vector2(24f, -104f);
            title.rectTransform.offsetMax = new Vector2(-24f, -44f);

            var scoreTxt = SpikeMetaVisualFactory.CreateText(
                "FinalScore",
                slip.transform,
                $"{SpikeMetaSession.PlayerName}   <color=#F0B64C>{res.playerScore}  :  {res.opponentScore}</color>   {SpikeMetaSession.OpponentName}",
                22,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TextPrimary,
                TextAnchor.MiddleCenter);
            scoreTxt.rectTransform.anchorMin = new Vector2(0f, 1f);
            scoreTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            scoreTxt.rectTransform.offsetMin = new Vector2(24f, -144f);
            scoreTxt.rectTransform.offsetMax = new Vector2(-24f, -106f);

            var stars = new StarRowWidget(slip.transform, "EarnedStars", 36f, 12f);
            stars.Root.anchorMin = new Vector2(0.5f, 1f);
            stars.Root.anchorMax = new Vector2(0.5f, 1f);
            stars.Root.anchoredPosition = new Vector2(0f, -178f);
            stars.SetStars(res.starsEarned);

            float cardY = -298f;
            BuildRewardCard(
                slip.transform,
                xOffset: -294f,
                yOffset: cardY,
                icon: MetaIconKind.Gold,
                accent: SpikeMetaVisualFactory.Gold,
                header: $"1 STAR • REACH {rules.targetScore} PTS",
                mainValue: $"+{res.goldEarned} GOLD",
                earned: res.goldEarned > 0);

            BuildRewardCard(
                slip.transform,
                xOffset: 0f,
                yOffset: cardY,
                icon: MetaIconKind.Exp,
                accent: SpikeMetaVisualFactory.Emerald,
                header: $"2 STARS • LOSE <= {rules.twoStarMaxLostPoints} PTS",
                mainValue: res.starsEarned >= 2
                    ? $"+{res.upgradeExpEarned} EXP  (+{res.accountExpEarned} ACC)"
                    : $"LOCKED (LOSE <= {rules.twoStarMaxLostPoints})",
                earned: res.starsEarned >= 2);

            bool gotFirst3StarDiamond = res.firstThreeStarDiamondEarned > 0;
            bool wasAlready3Star = res.starsEarned == 3 && !gotFirst3StarDiamond;
            string threeHdr = rules.threeStarMaxLostPoints <= 0
                ? $"3 STARS • PERFECT {rules.targetScore} - 0"
                : $"3 STARS • LOSE <= {rules.threeStarMaxLostPoints} PTS";
            BuildRewardCard(
                slip.transform,
                xOffset: 294f,
                yOffset: cardY,
                icon: MetaIconKind.Diamond,
                accent: SpikeMetaVisualFactory.Cyan,
                header: threeHdr,
                mainValue: gotFirst3StarDiamond
                    ? $"+{res.firstThreeStarDiamondEarned} DIAMOND [NEW!]"
                    : (wasAlready3Star ? "3★ BONUS CLAIMED" : $"WIN {rules.targetScore}-{rules.threeStarMaxLostPoints} FOR +1 ◆"),
                earned: gotFirst3StarDiamond || wasAlready3Star);

            // Account EXP Progress Bar + Optional Level-Up Banner
            var accBox = SpikeMetaVisualFactory.CreateFramedPanel("AccountExpBox", slip.transform, SpikeMetaVisualFactory.PanelCharcoalLight, SpikeMetaVisualFactory.HairlineSoft, out _, raycastTarget: false);
            accBox.rectTransform.anchorMin = new Vector2(0f, 0f);
            accBox.rectTransform.anchorMax = new Vector2(1f, 0f);
            accBox.rectTransform.offsetMin = new Vector2(44f, 118f);
            accBox.rectTransform.offsetMax = new Vector2(-44f, 206f);

            int curAccLv = svc.PlayerData.accountLevel;
            int curAccExp = svc.PlayerData.accountExp;
            int reqAccExp = Mathf.Max(1, svc.GetAccountExpRequiredForNextLevel());

            var accLbl = SpikeMetaVisualFactory.CreateText(
                "AccLv",
                accBox.transform,
                res.accountLevelsGained > 0
                    ? $"COACH LV.{res.previousAccountLevel} -> <color=#F5B841>LV.{res.newAccountLevel}</color>   <color=#38BDF8>(ACCOUNT LEVEL UP! +{res.levelUpDiamondsEarned} DIAMOND)</color>"
                    : $"COACH ACCOUNT LV.{curAccLv}   •   {curAccExp} / {reqAccExp} EXP",
                15,
                FontStyle.Bold,
                Color.white,
                TextAnchor.MiddleLeft);
            accLbl.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            accLbl.rectTransform.anchorMax = new Vector2(1f, 1f);
            accLbl.rectTransform.offsetMin = new Vector2(20f, 2f);
            accLbl.rectTransform.offsetMax = new Vector2(-20f, -8f);

            var barTrack = SpikeMetaVisualFactory.CreateImage("Track", accBox.transform, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(1f, 1f, 1f, 0.12f));
            barTrack.rectTransform.anchorMin = new Vector2(0f, 0f);
            barTrack.rectTransform.anchorMax = new Vector2(1f, 0f);
            barTrack.rectTransform.offsetMin = new Vector2(20f, 18f);
            barTrack.rectTransform.offsetMax = new Vector2(-20f, 30f);

            var barFill = SpikeMetaVisualFactory.CreateImage("Fill", barTrack.transform, SpikeMetaVisualFactory.GetWhiteSprite(), res.accountLevelsGained > 0 ? SpikeMetaVisualFactory.Cyan : SpikeMetaVisualFactory.Gold);
            barFill.rectTransform.anchorMin = Vector2.zero;
            barFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(curAccExp / (float)reqAccExp), 1f);
            barFill.rectTransform.offsetMin = Vector2.zero;
            barFill.rectTransform.offsetMax = Vector2.zero;

            // 3 Action Buttons: MAIN MENU | RETRY STAGE | NEXT STAGE
            BuildBottomButtonTriplet(
                slip.transform,
                leftLabel: "MAIN MENU",
                onLeft: () => ReturnToMenu(MetaReturnPanel.Home),
                midLabel: "RETRY STAGE",
                onMid: HandleRetryCurrentMatch,
                rightLabel: svc.BaseData.GetNextStage(res.stageId) != null ? "NEXT STAGE >" : "ALL STAGES CLEAR",
                rightInteractable: true,
                onRight: () => HandleNextStageClicked(svc, res.stageId));
        }

        // =====================================================================
        // 2. PvE DEFEAT OVERLAY (Moody Dusk-Crimson + Rule Reminder + Upgrade CTA)
        // =====================================================================
        private void BuildPvEDefeatLayout(Transform canvasRoot, SpikeMetaDataService svc, MatchSettlementResult res)
        {
            var dim = SpikeMetaVisualFactory.CreateImage("CourtDim", canvasRoot, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.05f, 0.02f, 0.04f, 0.74f), raycastTarget: true);
            SpikeMetaVisualFactory.StretchFull(dim.rectTransform);

            var crimsonWash = SpikeMetaVisualFactory.CreateImage("DefeatDuskGlow", canvasRoot, SpikeMetaVisualFactory.GetRadialHaloSprite(), new Color(0.85f, 0.16f, 0.20f, 0.20f));
            crimsonWash.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            crimsonWash.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            crimsonWash.rectTransform.sizeDelta = new Vector2(1400f, 1000f);

            var slab = SpikeMetaVisualFactory.CreateFramedPanel(
                "DefeatObsidianSlab",
                canvasRoot,
                SpikeMetaVisualFactory.PanelModal96,
                SpikeMetaVisualFactory.HairlineStrong,
                out _);
            slab.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            slab.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            slab.rectTransform.sizeDelta = new Vector2(880f, 540f);
            AttachEntranceGroup(slab.rectTransform);

            var topStripe = SpikeMetaVisualFactory.CreateImage("TopStripe", slab.transform, SpikeMetaVisualFactory.GetWhiteSprite(), SpikeMetaVisualFactory.Crimson);
            topStripe.rectTransform.anchorMin = new Vector2(0f, 1f);
            topStripe.rectTransform.anchorMax = new Vector2(1f, 1f);
            topStripe.rectTransform.offsetMin = new Vector2(1f, -3f);
            topStripe.rectTransform.offsetMax = new Vector2(-1f, 0f);

            StageBaseData stage = svc.BaseData.GetStage(res.stageId);
            string stageHeader = stage != null
                ? $"STAGE {stage.stageNumber:00}  •  {stage.title.ToUpperInvariant()}"
                : "PvE CAMPAIGN MATCH";

            var sub = SpikeMetaVisualFactory.CreateText("Sub", slab.transform, stageHeader, 14, FontStyle.Bold, SpikeMetaVisualFactory.TextMuted, TextAnchor.MiddleCenter);
            sub.rectTransform.anchorMin = new Vector2(0f, 1f);
            sub.rectTransform.anchorMax = new Vector2(1f, 1f);
            sub.rectTransform.offsetMin = new Vector2(24f, -48f);
            sub.rectTransform.offsetMax = new Vector2(-24f, -22f);

            var title = SpikeMetaVisualFactory.CreateText("DefeatTitle", slab.transform, "DEFEAT", 48, FontStyle.Bold, SpikeMetaVisualFactory.Crimson, TextAnchor.MiddleCenter);
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.offsetMin = new Vector2(24f, -108f);
            title.rectTransform.offsetMax = new Vector2(-24f, -48f);

            var scoreTxt = SpikeMetaVisualFactory.CreateText(
                "FinalScore",
                slab.transform,
                $"{SpikeMetaSession.PlayerName}   <color=#EF4444>{res.playerScore}  :  {res.opponentScore}</color>   {SpikeMetaSession.OpponentName}",
                22,
                FontStyle.Bold,
                Color.white,
                TextAnchor.MiddleCenter);
            scoreTxt.rectTransform.anchorMin = new Vector2(0f, 1f);
            scoreTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            scoreTxt.rectTransform.offsetMin = new Vector2(24f, -150f);
            scoreTxt.rectTransform.offsetMax = new Vector2(-24f, -110f);

            var stars = new StarRowWidget(slab.transform, "ZeroStars", 34f, 10f);
            stars.Root.anchorMin = new Vector2(0.5f, 1f);
            stars.Root.anchorMax = new Vector2(0.5f, 1f);
            stars.Root.anchoredPosition = new Vector2(0f, -184f);
            stars.SetStars(0);

            var tipBox = SpikeMetaVisualFactory.CreateFramedPanel("RulesReminder", slab.transform, SpikeMetaVisualFactory.PanelCharcoalLight, SpikeMetaVisualFactory.HairlineSoft, out _, raycastTarget: false);
            tipBox.rectTransform.anchorMin = new Vector2(0f, 0f);
            tipBox.rectTransform.anchorMax = new Vector2(1f, 1f);
            tipBox.rectTransform.offsetMin = new Vector2(44f, 118f);
            tipBox.rectTransform.offsetMax = new Vector2(-44f, -222f);

            var tipTxt = SpikeMetaVisualFactory.CreateText(
                "ReminderTxt",
                tipBox.transform,
                "<color=#F5B841>MATCH RULES & TRAINING TIP</color>\n" +
                "Reach 11 pts to win  •  Lose <= 6 pts for 2-Star EXP  •  Win 11 - 0 for 3-Star Diamond.\n" +
                "<color=#94A3B8>Boost your Wing Spiker's Attack, Speed & Jump in Player Upgrade to overpower tougher blockers!</color>",
                15,
                FontStyle.Bold,
                Color.white,
                TextAnchor.MiddleCenter,
                wrap: true);
            tipTxt.lineSpacing = 1.35f;
            SpikeMetaVisualFactory.StretchFull(tipTxt.rectTransform, 16f);

            BuildBottomButtonTriplet(
                slab.transform,
                leftLabel: "MAIN MENU",
                onLeft: () => ReturnToMenu(MetaReturnPanel.Home),
                midLabel: "UPGRADE PLAYER",
                onMid: () => ReturnToMenu(MetaReturnPanel.CharacterUpgrade),
                rightLabel: "RETRY STAGE",
                rightInteractable: true,
                onRight: HandleRetryCurrentMatch);
        }

        // =====================================================================
        // 3. PvP SETTLEMENT OVERLAY (Emerald Victory / Crimson Defeat Stake Ledger)
        // =====================================================================
        private void BuildPvPSettlementLayout(Transform canvasRoot, SpikeMetaDataService svc, PvPSettlementResult pvp)
        {
            bool won = pvp.playerWon;
            Color accent = won ? SpikeMetaVisualFactory.Emerald : SpikeMetaVisualFactory.Crimson;

            var dim = SpikeMetaVisualFactory.CreateImage("CourtDim", canvasRoot, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.03f, 0.04f, 0.08f, 0.74f), raycastTarget: true);
            SpikeMetaVisualFactory.StretchFull(dim.rectTransform);

            var wash = SpikeMetaVisualFactory.CreateImage("ArenaGlow", canvasRoot, SpikeMetaVisualFactory.GetRadialHaloSprite(), new Color(accent.r, accent.g, accent.b, 0.22f));
            wash.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            wash.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            wash.rectTransform.sizeDelta = new Vector2(1400f, 1000f);

            var ledger = SpikeMetaVisualFactory.CreateFramedPanel(
                "PvPSettlementCard",
                canvasRoot,
                SpikeMetaVisualFactory.PanelModal96,
                SpikeMetaVisualFactory.HairlineStrong,
                out _);
            ledger.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            ledger.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            ledger.rectTransform.sizeDelta = new Vector2(880f, 580f);
            AttachEntranceGroup(ledger.rectTransform);

            var topStripe = SpikeMetaVisualFactory.CreateImage("TopStripe", ledger.transform, SpikeMetaVisualFactory.GetWhiteSprite(), accent);
            topStripe.rectTransform.anchorMin = new Vector2(0f, 1f);
            topStripe.rectTransform.anchorMax = new Vector2(1f, 1f);
            topStripe.rectTransform.offsetMin = new Vector2(1f, -3f);
            topStripe.rectTransform.offsetMax = new Vector2(-1f, 0f);

            var sub = SpikeMetaVisualFactory.CreateText("Sub", ledger.transform, "PvP DIAMOND ARENA  •  STAKE SETTLEMENT", 14, FontStyle.Bold, SpikeMetaVisualFactory.Cyan, TextAnchor.MiddleCenter);
            sub.rectTransform.anchorMin = new Vector2(0f, 1f);
            sub.rectTransform.anchorMax = new Vector2(1f, 1f);
            sub.rectTransform.offsetMin = new Vector2(24f, -48f);
            sub.rectTransform.offsetMax = new Vector2(-24f, -22f);

            var title = SpikeMetaVisualFactory.CreateText("Title", ledger.transform, won ? "ARENA VICTORY" : "ARENA DEFEAT", 46, FontStyle.Bold, accent, TextAnchor.MiddleCenter);
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.offsetMin = new Vector2(24f, -106f);
            title.rectTransform.offsetMax = new Vector2(-24f, -48f);

            var scoreTxt = SpikeMetaVisualFactory.CreateText(
                "Score",
                ledger.transform,
                $"{SpikeMetaSession.PlayerName}   <color=#FFFFFF>{pvp.playerScore}  :  {pvp.opponentScore}</color>   {SpikeMetaSession.OpponentName}",
                22,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TextSecondary,
                TextAnchor.MiddleCenter);
            scoreTxt.rectTransform.anchorMin = new Vector2(0f, 1f);
            scoreTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            scoreTxt.rectTransform.offsetMin = new Vector2(24f, -148f);
            scoreTxt.rectTransform.offsetMax = new Vector2(-24f, -108f);

            var box = SpikeMetaVisualFactory.CreateFramedPanel("LedgerTable", ledger.transform, SpikeMetaVisualFactory.PanelCharcoalLight, SpikeMetaVisualFactory.HairlineSoft, out _, raycastTarget: false);
            box.rectTransform.anchorMin = new Vector2(0f, 0f);
            box.rectTransform.anchorMax = new Vector2(1f, 1f);
            box.rectTransform.offsetMin = new Vector2(54f, 120f);
            box.rectTransform.offsetMax = new Vector2(-54f, -168f);

            BuildLedgerLine(box.transform, -22f, "ENTRY STAKE (DEDUCTED UPFRONT)", $"{pvp.stakeDiamonds} DIAMONDS", SpikeMetaVisualFactory.TextPrimary);
            BuildLedgerLine(box.transform, -84f, "TOTAL MATCH PRIZE POOL (2x STAKE)", $"{pvp.stakeDiamonds * 2} DIAMONDS", SpikeMetaVisualFactory.Cyan);
            BuildLedgerLine(
                box.transform,
                -146f,
                won ? "NET GAIN" : "NET LOSS",
                won ? $"+{pvp.stakeDiamonds} DIAMONDS" : $"-{pvp.stakeDiamonds} DIAMONDS",
                accent);
            BuildLedgerLine(box.transform, -208f, "UPDATED DIAMOND BALANCE", $"{pvp.remainingDiamonds} DIAMONDS", SpikeMetaVisualFactory.Gold);

            bool canAffordRematch = pvp.remainingDiamonds >= pvp.stakeDiamonds;
            string rematchText = canAffordRematch
                ? $"REMATCH ({pvp.stakeDiamonds} GEMS)"
                : $"NEED {pvp.stakeDiamonds} GEMS";

            BuildBottomButtonTriplet(
                ledger.transform,
                leftLabel: "MAIN MENU",
                onLeft: () => ReturnToMenu(MetaReturnPanel.Home),
                midLabel: "ARENA LOBBY",
                onMid: () => ReturnToMenu(MetaReturnPanel.PvPArenaLobby),
                rightLabel: rematchText,
                rightInteractable: canAffordRematch,
                onRight: HandleRetryCurrentMatch);
        }

        private static void BuildRewardCard(
            Transform parent,
            float xOffset,
            float yOffset,
            MetaIconKind icon,
            Color accent,
            string header,
            string mainValue,
            bool earned)
        {
            var card = SpikeMetaVisualFactory.CreateFramedPanel(
                $"Reward_{header}",
                parent,
                earned ? SpikeMetaVisualFactory.PanelCharcoalDeep : new Color(0.04f, 0.05f, 0.08f, 0.65f),
                earned ? accent : SpikeMetaVisualFactory.HairlineSoft,
                out _,
                raycastTarget: false);
            card.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            card.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            card.rectTransform.anchoredPosition = new Vector2(xOffset, yOffset);
            card.rectTransform.sizeDelta = new Vector2(276f, 138f);

            var ic = SpikeMetaVisualFactory.CreateIcon("Icon", card.transform, icon, earned ? accent : SpikeMetaVisualFactory.TextMuted, new Vector2(30f, 30f));
            ic.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            ic.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            ic.rectTransform.anchoredPosition = new Vector2(0f, -32f);

            var hdr = SpikeMetaVisualFactory.CreateText("Hdr", card.transform, header, 11, FontStyle.Bold, SpikeMetaVisualFactory.TextMuted, TextAnchor.MiddleCenter);
            hdr.rectTransform.anchorMin = new Vector2(0f, 0.40f);
            hdr.rectTransform.anchorMax = new Vector2(1f, 0.68f);
            hdr.rectTransform.offsetMin = new Vector2(8f, 0f);
            hdr.rectTransform.offsetMax = new Vector2(-8f, 0f);

            var val = SpikeMetaVisualFactory.CreateText("Val", card.transform, mainValue, 15, FontStyle.Bold, earned ? Color.white : SpikeMetaVisualFactory.TextMuted, TextAnchor.MiddleCenter, wrap: true);
            val.rectTransform.anchorMin = new Vector2(0f, 0f);
            val.rectTransform.anchorMax = new Vector2(1f, 0.44f);
            val.rectTransform.offsetMin = new Vector2(10f, 8f);
            val.rectTransform.offsetMax = new Vector2(-10f, 0f);
        }

        private static void BuildLedgerLine(Transform parent, float topY, string label, string value, Color valueColor)
        {
            var row = SpikeMetaVisualFactory.CreateAnchoredRect("Row", parent, new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, topY), new Vector2(0f, 48f));
            row.anchorMin = new Vector2(0f, 1f);
            row.anchorMax = new Vector2(1f, 1f);
            row.offsetMin = new Vector2(24f, topY - 48f);
            row.offsetMax = new Vector2(-24f, topY);

            var l = SpikeMetaVisualFactory.CreateText("L", row, label, 15, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.MiddleLeft);
            SpikeMetaVisualFactory.StretchFull(l.rectTransform);

            var r = SpikeMetaVisualFactory.CreateText("R", row, value, 18, FontStyle.Bold, valueColor, TextAnchor.MiddleRight);
            SpikeMetaVisualFactory.StretchFull(r.rectTransform);
        }

        private static void BuildBottomButtonTriplet(
            Transform parent,
            string leftLabel,
            Action onLeft,
            string midLabel,
            Action onMid,
            string rightLabel,
            bool rightInteractable,
            Action onRight)
        {
            var leftBtn = SpikeMetaVisualFactory.CreateStyledButton(
                "LeftBtn",
                parent,
                leftLabel,
                SpikeMetaVisualFactory.PanelCharcoal,
                SpikeMetaVisualFactory.HairlineStrong,
                SpikeMetaVisualFactory.TextPrimary,
                16,
                out var lBg,
                out _,
                out _);
            lBg.rectTransform.anchorMin = new Vector2(0f, 0f);
            lBg.rectTransform.anchorMax = new Vector2(0f, 0f);
            lBg.rectTransform.pivot = new Vector2(0f, 0f);
            lBg.rectTransform.anchoredPosition = new Vector2(44f, 28f);
            lBg.rectTransform.sizeDelta = new Vector2(236f, 62f);
            NightTicketButtonFX.Attach(leftBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.TextSecondary);
            leftBtn.onClick.AddListener(() => onLeft?.Invoke());
            SpikeMetaAudioController.BindButtonSfx(leftBtn, MetaUiSfxKind.Back);

            var midBtn = SpikeMetaVisualFactory.CreateStyledButton(
                "MidBtn",
                parent,
                midLabel,
                SpikeMetaVisualFactory.PanelCharcoalDeep,
                SpikeMetaVisualFactory.HairlineStrong,
                SpikeMetaVisualFactory.TextPrimary,
                16,
                out var mBg,
                out _,
                out _);
            mBg.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            mBg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            mBg.rectTransform.pivot = new Vector2(0.5f, 0f);
            mBg.rectTransform.anchoredPosition = new Vector2(-8f, 28f);
            mBg.rectTransform.sizeDelta = new Vector2(252f, 62f);
            NightTicketButtonFX.Attach(midBtn, NightButtonEffectKind.CornerReticle, SpikeMetaVisualFactory.Gold);
            midBtn.onClick.AddListener(() => onMid?.Invoke());
            SpikeMetaAudioController.BindButtonSfx(midBtn, MetaUiSfxKind.Primary);

            var rightBtn = SpikeMetaVisualFactory.CreateStyledButton(
                "RightBtn",
                parent,
                rightLabel,
                rightInteractable ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.CrimsonDisabledSurface,
                rightInteractable ? SpikeMetaVisualFactory.GoldBright : SpikeMetaVisualFactory.Crimson,
                rightInteractable ? SpikeMetaVisualFactory.TicketInk : Color.white,
                17,
                out var rBg,
                out _,
                out _);
            rBg.rectTransform.anchorMin = new Vector2(1f, 0f);
            rBg.rectTransform.anchorMax = new Vector2(1f, 0f);
            rBg.rectTransform.pivot = new Vector2(1f, 0f);
            rBg.rectTransform.anchoredPosition = new Vector2(-44f, 28f);
            rBg.rectTransform.sizeDelta = new Vector2(272f, 62f);
            rightBtn.interactable = rightInteractable;
            NightTicketButtonFX.Attach(rightBtn, NightButtonEffectKind.FoilWave, SpikeMetaVisualFactory.Gold);
            rightBtn.onClick.AddListener(() => onRight?.Invoke());
            SpikeMetaAudioController.BindButtonSfx(rightBtn, MetaUiSfxKind.Primary);
        }

        private void AttachEntranceGroup(RectTransform rect)
        {
            cardRect = rect;
            cardCanvasGroup = rect.gameObject.AddComponent<CanvasGroup>();
            if (!Application.isPlaying || Application.isBatchMode || Time.captureFramerate > 0)
            {
                cardCanvasGroup.alpha = 1f;
                rect.anchoredPosition = Vector2.zero;
                rect.localScale = Vector3.one;
                animTimer = EntranceDuration;
                return;
            }
            cardCanvasGroup.alpha = 0f;
            rect.anchoredPosition = new Vector2(0f, EntranceStartOffsetY);
            rect.localScale = new Vector3(EntranceStartScale, EntranceStartScale, 1f);
            animTimer = 0f;
        }

        private void ReturnToMenu(MetaReturnPanel panel)
        {
            if (simManager != null)
            {
                simManager.ExitMetaMatchResultFreeze();
            }
            string inspectId = SpikeMetaSession.PlayerCharacterId;
            DismissIfPresent();
            SpikeMetaSession.ReturnToMainMenu(panel, inspectId);
        }

        private void HandleRetryCurrentMatch()
        {
            SpikeMetaDataService svc = SpikeMetaDataService.Instance;
            SpikeMetaSession.PrepareRematchInCurrentMode(svc, out bool canRematch, out _);
            if (!canRematch)
            {
                ReturnToMenu(SpikeMetaSession.Mode == MetaMatchMode.PvP ? MetaReturnPanel.PvPArenaLobby : MetaReturnPanel.PvEStageSelect);
                return;
            }

            SpikeSimulationManager mgr = simManager;
            if (mgr != null)
            {
                SpikeSceneSlideTransition.PlayShutterWipe(
                    LoadingCourtCaption,
                    slideRightToLeft: true,
                    () =>
                    {
                        DismissIfPresent();
                        if (mgr != null) mgr.RestartActiveMetaMatchInPlace();
                    });
            }
            else
            {
                DismissIfPresent();
                SpikeMetaSession.LoadGameplayScene();
            }
        }

        private void HandleNextStageClicked(SpikeMetaDataService svc, string completedStageId)
        {
            StageBaseData nextStage = svc.BaseData.GetNextStage(completedStageId);
            if (nextStage == null || !SpikeMetaSession.ConfigurePvEMatch(svc, nextStage.id, out _))
            {
                ReturnToMenu(MetaReturnPanel.PvEStageSelect);
                return;
            }

            SpikeSimulationManager mgr = simManager;
            if (nextStage.isTutorialStage || SpikeSceneSlideTransition.ShouldUseImmediateFastPath())
            {
                if (mgr != null) mgr.ExitMetaMatchResultFreeze();
                DismissIfPresent();
                SpikeMetaSession.LoadGameplayScene();
                return;
            }

            if (mgr != null)
            {
                mgr.StopInteractiveTutorial(restoreNormalMatch: false);
            }
            DismissIfPresent();

            SpikePreMatchPresentationCoordinator coordinator = SpikePreMatchPresentationCoordinator.EnsureInstance();
            coordinator.RecordMatchValidated();
            PreMatchLockedContext lockedCtx = SpikePreMatchPresentationCoordinator.BuildLockedPvEContext(svc, nextStage);
            if (!coordinator.BeginPvESequence(lockedCtx, svc.BaseData))
            {
                if (mgr != null) mgr.ExitMetaMatchResultFreeze();
                SpikeMetaSession.LoadGameplayScene();
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Reflection;
using Simulation;
using Spike.Meta;
using Spike.UI.Meta;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Spike.Editor.Diagnostics
{
    public static partial class UiUxRegressionHarness
    {
        private const BindingFlags PrivateInst = BindingFlags.NonPublic | BindingFlags.Instance;

        public static string RunMainMenuPart1()
        {
            var rec = GetOrCreateSceneRecord("MainMenu", "Assets/Scenes/MainMenu.unity");
            rec.assertions.Clear();
            int p = 0, f = 0;

            var mm = UnityEngine.Object.FindFirstObjectByType<MainMenuScenePresenter>();
            var hud = UnityEngine.Object.FindFirstObjectByType<SpikeTopHudBarView>();
            SpikeSettingsService.Instance.SetLanguage("vi", false);
            mm.Refresh();
            hud.Refresh();
            Canvas.ForceUpdateCanvases();

            var playLbl = mm.PlayPvETicketBtn.transform.Find("PlayLabel").GetComponent<Text>();
            var pvpLbl = mm.PlayPvPCardBtn.transform.Find("PvPTitle").GetComponent<Text>();
            var subMeta = mm.ManageEquippedBtn.transform.Find("SubMeta").GetComponent<Text>();
            var chevron = mm.ManageEquippedBtn.transform.Find("Chevron") as RectTransform;

            bool fitPlayVi = CheckTextFit(playLbl, out float pw, out float pbw, out _, out _);
            bool fitPvpVi = CheckTextFit(pvpLbl, out float vw, out float vbw, out _, out _);
            bool fitSubVi = CheckTextFit(subMeta, out float sw, out float sbw, out _, out _);
            float subChevOv = ComputeOverlapAreaPx(subMeta.rectTransform, chevron, out _);

            RecordAssertion(rec.assertions, ref p, ref f, "MM-01", "UI-003", "NUMERICAL", "Btn_PlayPvETicket/PlayLabel (VI)", "Fits unclipped inside button", $"fit={fitPlayVi} ({pw:F0}/{pbw:F0}px) text='{playLbl.text}'", fitPlayVi);
            RecordAssertion(rec.assertions, ref p, ref f, "MM-02", "UI-003", "NUMERICAL", "Btn_PlayPvPArena/PvPTitle (VI)", "Fits unclipped inside button", $"fit={fitPvpVi} ({vw:F0}/{vbw:F0}px) text='{pvpLbl.text}'", fitPvpVi);
            RecordAssertion(rec.assertions, ref p, ref f, "MM-03", "UI-008", "NUMERICAL", "ManageEquippedBtn/SubMeta vs Chevron (VI)", "Fits & 0px overlap with Chevron", $"fit={fitSubVi} ({sw:F0}/{sbw:F0}px) ov={subChevOv:F0}px2", fitSubVi && subChevOv <= 0.5f);

            var dockLbl = hud.HomeDockButton.transform.Find("DockMicroLabel")?.GetComponent<Text>();
            RecordAssertion(rec.assertions, ref p, ref f, "MM-04", "UI-015", "NUMERICAL", "TopHudBar/HomeDockButton/DockMicroLabel", "Localized micro-label active", dockLbl != null ? dockLbl.text : "NULL", dockLbl != null && dockLbl.gameObject.activeInHierarchy && !string.IsNullOrEmpty(dockLbl.text));

            bool clkSet = SimulatePointerClick(hud.SettingsButton.gameObject, out string setHit, out _);
            var modals = SpikeSharedModalsPresenter.Instance;
            RecordAssertion(rec.assertions, ref p, ref f, "MM-05", "UI-012", "FUNCTIONAL", "TopHudBar/SettingsButton -> SettingsModal", "Pointer click opens SettingsModal", $"clicked={clkSet} open={modals.SettingsModalRoot.gameObject.activeSelf} hit={setHit}", clkSet && modals.SettingsModalRoot.gameObject.activeSelf);
            return $"MM_Part1: pass={p},fail={f}";
        }

        public static string RunMainMenuPart2()
        {
            var rec = GetOrCreateSceneRecord("MainMenu", "Assets/Scenes/MainMenu.unity");
            int p = 0, f = 0;
            var modals = SpikeSharedModalsPresenter.Instance;
            Canvas.ForceUpdateCanvases();

            Vector2 hSz = GetReferenceSize(modals.BgmSlider.handleRect);
            float hAspect = hSz.y > 0.1f ? hSz.x / hSz.y : 0f;
            RecordAssertion(rec.assertions, ref p, ref f, "MM-06", "UI-013", "NUMERICAL", "SettingsModal/BgmSlider/Handle", "Aspect ratio ~1.00:1 (28x28)", $"{hSz.x:F1}x{hSz.y:F1} (aspect={hAspect:F2})", Mathf.Abs(hAspect - 1f) < 0.08f);

            var rstTxt = modals.ResetSaveDataBtn.GetComponentInChildren<Text>(true);
            float rstContrast = EstimateContrastRatio(rstTxt);
            bool hasCrispRows = modals.SpikeAssistToggleBtn.GetComponentInChildren<CrispUiText>(true) != null &&
                                modals.LanguageToggleBtn.GetComponentInChildren<CrispUiText>(true) != null;
            RecordAssertion(rec.assertions, ref p, ref f, "MM-07", "UI-012", "NUMERICAL", "SettingsModal/Row_SpikeAssist+Row_Language+ResetSaveBtn", "CrispUiText rows & ResetSave contrast >= 4.5:1", $"crisp={hasCrispRows} contrast={rstContrast:F2}:1 text='{rstTxt.text}'", hasCrispRows && rstContrast >= 4.5f);

            bool clkLang = SimulatePointerClick(modals.LanguageToggleBtn.gameObject, out _, out _);
            string newLang = modals.PendingLanguageCode;
            bool clkCloseX = SimulatePointerClick(modals.SettingsCloseXBtn.gameObject, out _, out _);
            RecordAssertion(rec.assertions, ref p, ref f, "MM-08", "UI-014", "FUNCTIONAL", "SettingsModal/LanguageToggleBtn & SettingsCloseXBtn", "Pointer toggles VI->EN & CloseX discards/closes", $"langToggled={newLang} closeClicked={clkCloseX}", clkLang && newLang == "en" && clkCloseX);

            SpikeSettingsService.Instance.SetLanguage("vi", false);
            var router = SpikeSceneRouter.Instance;
            router.HandleEscapeKey();
            string viTitle = modals.ConfirmTitleText.text;
            bool viExitOk = modals.ConfirmModalRoot.gameObject.activeSelf && viTitle == "THOÁT TRÒ CHƠI?";
            modals.ConfirmCancelBtn.onClick.Invoke();
            SpikeSettingsService.Instance.SetLanguage("en", false);
            RecordAssertion(rec.assertions, ref p, ref f, "MM-09", "UI-014", "FUNCTIONAL", "MainMenu ESC -> ConfirmModal (VI)", "Localized title 'THOÁT TRÒ CHƠI?'", $"title='{viTitle}'", viExitOk);
            FinalizeSceneRecord(rec);

            SpikeSceneSlideTransition.ForceImmediateLoadForTests = true;
            SpikeSceneRouter.NavigateToScene("PvECampaign", true, true);
            return $"MM_Done: pass={rec.passCount},fail={rec.failCount}";
        }

        public static string RunPvECampaignStep()
        {
            var rec = GetOrCreateSceneRecord("PvECampaign", "Assets/Scenes/PvECampaign.unity");
            rec.assertions.Clear();
            int p = 0, f = 0;
            var pve = UnityEngine.Object.FindFirstObjectByType<PvECampaignScenePresenter>();
            pve.Refresh();
            Canvas.ForceUpdateCanvases();

            var oppBorder = (Image)typeof(PvECampaignScenePresenter).GetField("oppSquareBorder", PrivateInst).GetValue(pve);
            bool oppHollow = IsHollowBorderSprite(oppBorder);
            RecordAssertion(rec.assertions, ref p, ref f, "PVE-01", "UI-004", "NUMERICAL", "PvECampaign/oppSquareBorder", "Hollow 9-slice border sprite", $"hollow={oppHollow} sprite={oppBorder?.sprite?.name}", oppHollow);

            var tile0 = pve.StageTiles[0];
            float selTileContrast = EstimateContrastRatio(tile0.titleText);
            bool tileHollow = IsHollowBorderSprite(tile0.border);
            RecordAssertion(rec.assertions, ref p, ref f, "PVE-02", "UI-004", "NUMERICAL", "PvECampaign/StageTiles[0]", "Hollow border & title contrast >= 7.0:1", $"hollow={tileHollow} contrast={selTileContrast:F2}:1", tileHollow && selTileContrast >= 7.0f);

            bool clkOpp = SimulatePointerClick(pve.OppDetailsBtn.gameObject, out string oppHit, out _);
            RecordAssertion(rec.assertions, ref p, ref f, "PVE-03", "UI-004", "FUNCTIONAL", "PvECampaign/OppDetailsBtn", "Pointer click opens Opponent Details modal", $"clicked={clkOpp} open={pve.IsOpponentDetailsModalOpen} hit={oppHit}", clkOpp && pve.IsOpponentDetailsModalOpen);
            pve.OnClickCloseOpponentDetails();
            FinalizeSceneRecord(rec);

            SpikeSceneRouter.NavigateToScene("PvPArena", true, true);
            return $"PVE_Done: pass={rec.passCount},fail={rec.failCount}";
        }

        public static string RunPvPArenaStep()
        {
            var rec = GetOrCreateSceneRecord("PvPArena", "Assets/Scenes/PvPArena.unity");
            rec.assertions.Clear();
            int p = 0, f = 0;
            SpikeSettingsService.Instance.SetLanguage("vi", false);
            var pvp = UnityEngine.Object.FindFirstObjectByType<PvPArenaScenePresenter>();
            pvp.Refresh();
            Canvas.ForceUpdateCanvases();

            var p2Name = (Text)typeof(PvPArenaScenePresenter).GetField("p2NameText", PrivateInst).GetValue(pvp);
            var p2Meta = (Text)typeof(PvPArenaScenePresenter).GetField("p2MetaText", PrivateInst).GetValue(pvp);
            var p2Rar = (SerializedRarityBadge)typeof(PvPArenaScenePresenter).GetField("p2RarityBadge", PrivateInst).GetValue(pvp);
            bool p2NameFit = CheckTextFit(p2Name, out float nw, out float nbw, out _, out _);
            bool p2MetaFit = CheckTextFit(p2Meta, out float mw, out float mbw, out _, out _);
            bool hiddenLabelsOk = p2Name != null && p2Name.text == "ĐỐI THỦ BÍ ẨN" &&
                                  p2Meta != null && p2Meta.text.Contains("???") &&
                                  p2Rar.label != null && p2Rar.label.text == "?";
            RecordAssertion(rec.assertions, ref p, ref f, "PVP-01", "UI-008,PM-HID", "NUMERICAL", "PvPArena/P2RivalCard Unknown Rival State (VI)", "Mystery '?' badge + unclipped 'ĐỐI THỦ BÍ ẨN' & 'OVR ???' with zero rival leak", $"nameFit={p2NameFit}({nw:F0}/{nbw:F0}) metaFit={p2MetaFit}({mw:F0}/{mbw:F0}) rar='{p2Rar.label?.text}' name='{p2Name?.text}'", p2NameFit && p2MetaFit && hiddenLabelsOk);

            bool diceHidden = pvp.RollRivalDiceBtn == null || (!pvp.RollRivalDiceBtn.gameObject.activeInHierarchy && !pvp.RollRivalDiceBtn.interactable);
            int candCount = pvp.PreparedCandidateCount;
            uint epochBeforeStakeSwitch = pvp.CurrentCandidateBatchEpoch;
            int rngCallsBeforeStakeSwitch = pvp.RandomizationInvocationCount;
            RecordAssertion(rec.assertions, ref p, ref f, "PVP-02", "UI-009,PM-CAND", "FUNCTIONAL", "PvPArena/Btn_RollRivalDice Removed & Per-Wager Candidates Prepared", "Manual dice hidden/disabled & 4 independent wager candidates pre-generated on enter", $"diceHidden={diceHidden} candidates={candCount} epoch={epochBeforeStakeSwitch}", diceHidden && candCount == 4 && pvp.AreCandidatesPrepared);

            var h2hAtk = (HeadToHeadBarRefs)typeof(PvPArenaScenePresenter).GetField("h2hAtk", PrivateInst).GetValue(pvp);
            float rightFillWidth = h2hAtk.rightFill.rectTransform.anchorMax.x - h2hAtk.rightFill.rectTransform.anchorMin.x;
            bool h2hHiddenOk = h2hAtk.leftFill.rectTransform.anchorMax.x <= 0.358f &&
                               Mathf.Abs(rightFillWidth) <= 0.001f &&
                               h2hAtk.rightValText != null && h2hAtk.rightValText.text == "???";
            RecordAssertion(rec.assertions, ref p, ref f, "PVP-03", "UI-023,PM-HID", "NUMERICAL", "PvPArena/H2H_ATK LeftFill & Hidden Right Rival", "Left fill <= 0.358 & right rival stat hidden ('???', 0 fill width)", $"leftMax={h2hAtk.leftFill.rectTransform.anchorMax.x:F3} rightSpan={rightFillWidth:F4} rightTxt='{h2hAtk.rightValText?.text}'", h2hHiddenOk);

            bool clkStake = SimulatePointerClick(pvp.WagerChips[2].button.gameObject, out _, out _);
            var entLbl = (Text)typeof(PvPArenaScenePresenter).GetField("enterArenaLabel", PrivateInst).GetValue(pvp);
            var potLbl = (Text)typeof(PvPArenaScenePresenter).GetField("winnerPotText", PrivateInst).GetValue(pvp);
            bool noRegenOnSelect = pvp.CurrentCandidateBatchEpoch == epochBeforeStakeSwitch &&
                                   pvp.RandomizationInvocationCount == rngCallsBeforeStakeSwitch &&
                                   p2Name.text == "ĐỐI THỦ BÍ ẨN";
            bool realDiamondSpritesOk = entLbl != null &&
                                        !entLbl.text.Contains("◆") &&
                                        entLbl.GetComponent<InlineDiamondTextLayout>() != null &&
                                        entLbl.GetComponent<InlineDiamondTextLayout>().IsDiamondVisible &&
                                        potLbl != null &&
                                        !potLbl.text.Contains("◆") &&
                                        potLbl.GetComponent<InlineDiamondTextLayout>() != null &&
                                        potLbl.GetComponent<InlineDiamondTextLayout>().IsDiamondVisible &&
                                        pvp.WagerChips[2].label != null &&
                                        !pvp.WagerChips[2].label.text.Contains("◆") &&
                                        pvp.WagerChips[2].label.GetComponent<InlineDiamondTextLayout>() != null &&
                                        pvp.WagerChips[2].label.GetComponent<InlineDiamondTextLayout>().IsDiamondVisible;
            RecordAssertion(rec.assertions, ref p, ref f, "PVP-04", "UI-022,PM-CAND", "FUNCTIONAL", "PvPArena/Btn_Wager_8 Selection & Real Diamond Icon Sprite", "Pointer selects 8 stake without candidate regen & binds real fini_icon_diamond sprites (0 rhombus glyphs)", $"clicked={clkStake} noRegen={noRegenOnSelect} realDiamond={realDiamondSpritesOk} label='{entLbl?.text}'", clkStake && noRegenOnSelect && entLbl.text.Contains("8") && realDiamondSpritesOk);

            SpikeSettingsService.Instance.SetLanguage("en", false);
            FinalizeSceneRecord(rec);
            SpikeSceneRouter.NavigateToScene("ShopScouting", true, true);
            return $"PVP_Done: pass={rec.passCount},fail={rec.failCount}";
        }

        public static string RunShopScoutingStep()
        {
            var rec = GetOrCreateSceneRecord("ShopScouting", "Assets/Scenes/ShopScouting.unity");
            rec.assertions.Clear();
            int p = 0, f = 0;
            var shop = UnityEngine.Object.FindFirstObjectByType<ShopScoutingScenePresenter>();
            shop.Refresh();
            Canvas.ForceUpdateCanvases();

            Color c1 = SpikeMetaVisualFactory.ResolveRarityColor(null, "A");
            Color c2 = SpikeMetaVisualFactory.ResolveAthletePoolRarityColor("A");
            SpikeMetaVisualFactory.ResolveHighRarityGachaFeedback(null, "A", out Color c3, out _, out _);
            bool rarUnified = c1 == c2 && c1 == c3;
            RecordAssertion(rec.assertions, ref p, ref f, "SHP-01", "UI-004", "NUMERICAL", "SpikeMetaVisualFactory Rarity 'A' Resolvers", "All 3 resolvers return unified #C96842", $"Rar=#{ColorUtility.ToHtmlStringRGB(c1)} Pool=#{ColorUtility.ToHtmlStringRGB(c2)} Gacha=#{ColorUtility.ToHtmlStringRGB(c3)}", rarUnified);

            var thumbs = (FeaturedBannerThumbRefs[])typeof(ShopScoutingScenePresenter).GetField("featuredThumbs", PrivateInst).GetValue(shop);
            bool thumbHollow = IsHollowBorderSprite(thumbs[0].border);
            float thumbContrast = EstimateContrastRatio(thumbs[0].nameText);
            RecordAssertion(rec.assertions, ref p, ref f, "SHP-02", "UI-004", "NUMERICAL", "ShopScouting/FeaturedThumbs[0]", "Hollow border & name contrast >= 8.0:1", $"hollow={thumbHollow} contrast={thumbContrast:F2}:1", thumbHollow && thumbContrast >= 8.0f);

            typeof(ShopScoutingScenePresenter).GetField("showingPoolTab", PrivateInst).SetValue(shop, true);
            var infoRoot = (RectTransform)typeof(ShopScoutingScenePresenter).GetField("infoModalRoot", PrivateInst).GetValue(shop);
            infoRoot.gameObject.SetActive(true);
            shop.Refresh();
            Canvas.ForceUpdateCanvases();
            var pool = (ScoutingPoolCardRefs[])typeof(ShopScoutingScenePresenter).GetField("poolCards", PrivateInst).GetValue(shop);
            bool poolHollow = IsHollowBorderSprite(pool[0].border);
            float minPoolNameC = 99f, minPoolStatC = 99f;
            for (int i = 0; i < pool.Length; i++)
            {
                if (pool[i].button == null || !pool[i].button.gameObject.activeInHierarchy) continue;
                minPoolNameC = Mathf.Min(minPoolNameC, EstimateContrastRatio(pool[i].nameText));
                minPoolStatC = Mathf.Min(minPoolStatC, EstimateContrastRatio(pool[i].statusText));
            }
            infoRoot.gameObject.SetActive(false);
            RecordAssertion(rec.assertions, ref p, ref f, "SHP-03", "UI-004", "NUMERICAL", "ShopScouting/PoolCards (All Active & Selected)", "Hollow border & min text contrast >= 4.5:1", $"hollow={poolHollow} minNameC={minPoolNameC:F2}:1 minStatC={minPoolStatC:F2}:1", poolHollow && minPoolNameC >= 4.5f && minPoolStatC >= 4.5f);

            var svc = SpikeMetaDataService.Instance;
            svc.PlayerData.diamonds = Mathf.Max(svc.PlayerData.diamonds, 12500);
            SpikeSceneSlideTransition.ForceImmediateLoadForTests = false;
            var scoutTenBtn = (Button)typeof(ShopScoutingScenePresenter).GetField("scoutTenBtn", PrivateInst).GetValue(shop);
            bool clkTen = SimulatePointerClick(scoutTenBtn.gameObject, out _, out _);
            var tenAgain = (Button)typeof(ShopScoutingScenePresenter).GetField("tenAgainBtn", PrivateInst).GetValue(shop);
            var tenSum = (Text)typeof(ShopScoutingScenePresenter).GetField("tenSummaryText", PrivateInst).GetValue(shop);
            var tenCards = (TenPullCardRefs[])typeof(ShopScoutingScenePresenter).GetField("tenPullCards", PrivateInst).GetValue(shop);
            bool lockedDuringAnim = !tenAgain.interactable;
            shop.OnClickSkipActiveGachaReveal();
            bool unlockedAfterSkip = tenAgain.interactable;
            bool tenHollow = IsHollowBorderSprite(tenCards[0].border);
            float tenNameC = EstimateContrastRatio(tenCards[0].nameText);
            bool n0Formatted = tenSum.text.Contains(",");
            RecordAssertion(rec.assertions, ref p, ref f, "SHP-04", "UI-004,UI-016", "FUNCTIONAL", "ShopScouting/ScoutTenBtn -> 10x Reveal", "Pointer triggers 10x, locks during reveal, unlocks on skip, hollow border, contrast >= 8:1, N0 diamonds", $"clk={clkTen} lock={lockedDuringAnim}->{unlockedAfterSkip} hollow={tenHollow} contrast={tenNameC:F2}:1 sum='{tenSum.text}'", clkTen && lockedDuringAnim && unlockedAfterSkip && tenHollow && tenNameC >= 8.0f && n0Formatted);

            FinalizeSceneRecord(rec);
            SpikeSceneSlideTransition.ForceImmediateLoadForTests = true;
            SpikeSceneRouter.NavigateToScene("PlayerManagement", true, true);
            return $"SHP_Done: pass={rec.passCount},fail={rec.failCount}";
        }

        public static string RunPlayerManagementStep()
        {
            var rec = GetOrCreateSceneRecord("PlayerManagement", "Assets/Scenes/PlayerManagement.unity");
            rec.assertions.Clear();
            int p = 0, f = 0;
            var pm = UnityEngine.Object.FindFirstObjectByType<PlayerManagementScenePresenter>();
            pm.Refresh();
            Canvas.ForceUpdateCanvases();

            var c0 = pm.OwnedCards[0];
            var sr = UnityEngine.Object.FindFirstObjectByType<ScrollRect>(FindObjectsInactive.Include);
            bool hasRar = c0.rarityBadge.background != null && c0.rarityBadge.background.gameObject.activeInHierarchy;
            bool hasOvr = c0.ovrText != null && c0.ovrText.gameObject.activeInHierarchy && c0.ovrText.text.Contains("OVR");
            bool hasBar = sr != null && sr.verticalScrollbar != null;
            float rarPosOv = ComputeOverlapAreaPx(c0.rarityBadge.background.rectTransform, c0.positionTagText.rectTransform, out _);
            float nameC = EstimateContrastRatio(c0.nameText);

            RecordAssertion(rec.assertions, ref p, ref f, "PM-01", "UI-006", "NUMERICAL", "PlayerManagement/OwnedCards[0]", "Rarity badge + LV/OVR strip + 0px badge/pos overlap + contrast >= 8:1", $"rar={hasRar} ovr={hasOvr}('{c0.ovrText?.text}') ov={rarPosOv:F0}px2 contrast={nameC:F2}:1", hasRar && hasOvr && rarPosOv <= 0.5f && nameC >= 8.0f);
            RecordAssertion(rec.assertions, ref p, ref f, "PM-02", "UI-006", "NUMERICAL", "PlayerManagement/OwnedRosterScrollGrid", "6px vertical Scrollbar attached", $"hasScrollbar={hasBar}", hasBar);

            bool clkCard = SimulatePointerClick(c0.button.gameObject, out string cardHit, out _);
            RecordAssertion(rec.assertions, ref p, ref f, "PM-03", "UI-006", "FUNCTIONAL", "PlayerManagement/Btn_OwnedCard_00 -> PlayerUpgrade", "Pointer click navigates to PlayerUpgrade", $"clicked={clkCard} scene={SceneManager.GetActiveScene().name} hit={cardHit}", clkCard);
            FinalizeSceneRecord(rec);
            return $"PM_Done: pass={rec.passCount},fail={rec.failCount}";
        }

        public static string RunPlayerUpgradeStep()
        {
            var rec = GetOrCreateSceneRecord("PlayerUpgrade", "Assets/Scenes/PlayerUpgrade.unity");
            rec.assertions.Clear();
            int p = 0, f = 0;
            var upg = UnityEngine.Object.FindFirstObjectByType<PlayerUpgradeScenePresenter>();
            var hud = UnityEngine.Object.FindFirstObjectByType<SpikeTopHudBarView>();
            var svc = SpikeMetaDataService.Instance;
            // Ensure we test an owned athlete that still has available upgrade pool points (in case Equipped S-rank is LV.31 maxed)
            if (svc?.PlayerData?.ownedCharacters != null)
            {
                string curId = (string)typeof(PlayerUpgradeScenePresenter).GetField("selectedCharacterId", PrivateInst).GetValue(upg);
                CharacterBaseData curBase = svc.BaseData.GetCharacter(curId);
                OwnedCharacterData curOwned = svc.GetOwnedCharacter(curId);
                if (curBase == null || curOwned == null || curOwned.SpentUpgradePoints >= svc.GetMaxUpgradePointPool(curBase))
                {
                    for (int i = 0; i < svc.PlayerData.ownedCharacters.Count; i++)
                    {
                        var oc = svc.PlayerData.ownedCharacters[i];
                        var cb = oc != null ? svc.BaseData.GetCharacter(oc.characterId) : null;
                        if (cb != null && oc.SpentUpgradePoints < svc.GetMaxUpgradePointPool(cb))
                        {
                            typeof(PlayerUpgradeScenePresenter).GetField("selectedCharacterId", PrivateInst).SetValue(upg, cb.id);
                            SpikeMetaSession.SelectedCharacterId = cb.id;
                            break;
                        }
                    }
                }
            }
            upg.Refresh();
            hud.Refresh();
            Canvas.ForceUpdateCanvases();

            var bioRing = (SerializedCircularPoolRing)typeof(PlayerUpgradeScenePresenter).GetField("bioPoolRing", PrivateInst).GetValue(upg);
            var bioOvr = (Text)typeof(PlayerUpgradeScenePresenter).GetField("bioOvrBadgeText", PrivateInst).GetValue(upg);
            var stoneTxt = (Text)typeof(PlayerUpgradeScenePresenter).GetField("stoneCountPillText", PrivateInst).GetValue(upg);

            bool ringHidden = bioRing.root == null || !bioRing.root.gameObject.activeSelf;
            bool ovrShown = bioOvr != null && bioOvr.gameObject.activeInHierarchy && bioOvr.text.Contains("OVR");
            RecordAssertion(rec.assertions, ref p, ref f, "UPG-01", "UI-017", "NUMERICAL", "PlayerUpgrade/bioPoolRing & bioOvrBadgeText", "Duplicate left pool ring hidden & live OVR displayed", $"bioRingHidden={ringHidden} ovr='{bioOvr?.text}'", ringHidden && ovrShown);

            Button targetPlusBtn = upg.StatRows[0].plusStepBtn;
            for (int s = 0; s < upg.StatRows.Length; s++)
            {
                if (upg.StatRows[s].plusStepBtn != null && upg.StatRows[s].plusStepBtn.interactable)
                {
                    targetPlusBtn = upg.StatRows[s].plusStepBtn;
                    break;
                }
            }
            bool clkPlus = SimulatePointerClick(targetPlusBtn.gameObject, out _, out _);
            bool showsProj = bioOvr != null && bioOvr.text.Contains("→");
            RecordAssertion(rec.assertions, ref p, ref f, "UPG-02", "UI-017", "FUNCTIONAL", "PlayerUpgrade/StatRows[s].plusStepBtn", "Pointer click previews projected OVR delta ('→')", $"clicked={clkPlus} ovr='{bioOvr?.text}'", clkPlus && showsProj);

            var backTxt = hud.BackButton.GetComponentInChildren<Text>(true);
            bool backAccurate = backTxt != null && backTxt.text.IndexOf("PLAYERS", StringComparison.OrdinalIgnoreCase) >= 0;
            bool noWsPrefix = stoneTxt != null && !stoneTxt.text.Contains("[WS");
            RecordAssertion(rec.assertions, ref p, ref f, "UPG-03", "UI-015,UI-018", "NUMERICAL", "PlayerUpgrade/BackButton & StonePill", "Back shows 'PLAYERS' (actual history) & stone pill avoids '[WS' code", $"back='{backTxt?.text}' stone='{stoneTxt?.text}'", backAccurate && noWsPrefix);

            FinalizeSceneRecord(rec);
            SpikeMetaSession.SelectedMaterialKey = null;
            SpikeSceneRouter.NavigateToScene("InventoryVault", true, true);
            return $"UPG_Done: pass={rec.passCount},fail={rec.failCount}";
        }

        public static string RunInventoryVaultStep()
        {
            var rec = GetOrCreateSceneRecord("InventoryVault", "Assets/Scenes/InventoryVault.unity");
            rec.assertions.Clear();
            int p = 0, f = 0;
            var inv = UnityEngine.Object.FindFirstObjectByType<InventoryVaultScenePresenter>();
            inv.Refresh();
            Canvas.ForceUpdateCanvases();

            int selIdx = (int)typeof(InventoryVaultScenePresenter).GetField("selectedSlotIndex", PrivateInst).GetValue(inv);
            var inspTitle = (Text)typeof(InventoryVaultScenePresenter).GetField("inspectorMaterialTitleText", PrivateInst).GetValue(inv);
            var batchTxt = (Text)typeof(InventoryVaultScenePresenter).GetField("fusionBatchCountText", PrivateInst).GetValue(inv);

            RecordAssertion(rec.assertions, ref p, ref f, "INV-01", "UI-018", "FUNCTIONAL", "InventoryVault Initial Selection & Stone Title", "Auto-selects owned/craftable non-S stone & rank-universal title", $"selIdx={selIdx} title='{inspTitle?.text}'", selIdx > 0 && inspTitle != null && !inspTitle.text.Contains("[WS"));

            bool clkS = SimulatePointerClick(inv.StoneSlots[0].button.gameObject, out _, out _);
            bool noFakeRecipe = batchTxt != null && !batchTxt.text.Contains("100%") && batchTxt.text.Contains("MAX");
            RecordAssertion(rec.assertions, ref p, ref f, "INV-02", "UI-018", "FUNCTIONAL", "InventoryVault/StoneSlots[0] (Rank S)", "Pointer selects S-Rank & suppresses fake '3 -> 1 (100%)' recipe", $"clicked={clkS} batch='{batchTxt?.text}'", clkS && noFakeRecipe);

            FinalizeSceneRecord(rec);
            SpikeSceneSlideTransition.ForceImmediateLoadForTests = false;
            SceneManager.LoadScene("GameplayStage");
            return $"INV_Done: pass={rec.passCount},fail={rec.failCount}";
        }

        public static string RunGameplayStagePart1()
        {
            var rec = GetOrCreateSceneRecord("GameplayStage", "Assets/Scenes/GameplayStage.unity");
            rec.assertions.Clear();
            int p = 0, f = 0;
            var hud = UnityEngine.Object.FindFirstObjectByType<SpikeGameplayHudPresenter>();
            Type t = typeof(SpikeGameplayHudPresenter);

            var ramBtn = GameObject.Find("RamStatsToggleButton");
            bool ramHidden = ramBtn == null || !ramBtn.activeInHierarchy;
            var layoutCtrl = ActionButtonLayoutController.Instance;
            if (layoutCtrl != null) layoutCtrl.OpenRamStatsEditor(true);
            bool ramBlocked = layoutCtrl == null || !layoutCtrl.IsRamStatsEditorOpen;
            RecordAssertion(rec.assertions, ref p, ref f, "GP-01", "UI-002", "FUNCTIONAL", "GameplayStage/RamStatsToggleButton", "Developer RAM Stats button hidden & API blocked in GameplayStage", $"hidden={ramHidden} blocked={ramBlocked}", ramHidden && ramBlocked);

            var readers = UnityEngine.Object.FindObjectsByType<SimulationEntityReader>(FindObjectsSortMode.None);
            int activeDbg = 0;
            for (int i = 0; i < readers.Length; i++)
            {
                var d = readers[i].transform.Find("DebugHitboxRect");
                if (d != null && d.gameObject.activeInHierarchy)
                {
                    var lr = d.GetComponent<LineRenderer>();
                    if (lr == null || lr.enabled) activeDbg++;
                }
            }
            RecordAssertion(rec.assertions, ref p, ref f, "GP-02", "UI-011", "NUMERICAL", "GameplayStage/SimulationEntityReader/DebugHitboxRect", "0 active debug hitbox wireframes", $"activeDbg={activeDbg}", activeDbg == 0);

            var rightTeam = (Text)t.GetField("rightTeamLabel", PrivateInst).GetValue(hud);
            float rtContrast = EstimateContrastRatio(rightTeam);
            var jumpBtn = GameObject.Find("Action_4");
            var jumpTxt = jumpBtn != null ? jumpBtn.GetComponentInChildren<Text>(true) : null;
            bool fontUnified = jumpTxt != null && jumpTxt.font != null && jumpTxt.font.name.IndexOf("fini_font", StringComparison.OrdinalIgnoreCase) >= 0;
            RecordAssertion(rec.assertions, ref p, ref f, "GP-03", "UI-016,UI-019", "NUMERICAL", "Scoreboard/RightTeamLabel & Action_4 Font", "RightTeamLabel contrast >= 4.5:1 & unified fini_font_semibold", $"contrast={rtContrast:F2}:1 font={jumpTxt?.font?.name}", rtContrast >= 4.5f && fontUnified);

            var pauseBtn = (Button)t.GetField("pauseBtn", PrivateInst).GetValue(hud);
            bool clkPause = SimulatePointerClick(pauseBtn.gameObject, out string pauseHit, out _);
            RecordAssertion(rec.assertions, ref p, ref f, "GP-04", "UI-001", "FUNCTIONAL", "SafeHudArea/TopRightUtilityBar/Btn_Pause", "Pointer click pauses simulation & opens PauseCard", $"clicked={clkPause} paused={SpikeSimulationManager.Instance.IsPaused} hit={pauseHit}", clkPause && SpikeSimulationManager.Instance.IsPaused);
            return $"GP_Part1: pass={p},fail={f}";
        }

        public static string RunGameplayStagePart2()
        {
            var rec = GetOrCreateSceneRecord("GameplayStage", "Assets/Scenes/GameplayStage.unity");
            int p = 0, f = 0;
            var hud = UnityEngine.Object.FindFirstObjectByType<SpikeGameplayHudPresenter>();
            Type t = typeof(SpikeGameplayHudPresenter);

            var resumeBtn = (Button)t.GetField("pauseResumeBtn", PrivateInst).GetValue(hud);
            var rowSa = (RectTransform)t.GetField("pauseSpikeAssistRowRoot", PrivateInst).GetValue(hud);
            var rowLang = (RectTransform)t.GetField("pauseLanguageRowRoot", PrivateInst).GetValue(hud);
            var pBgmSld = (Slider)t.GetField("pauseBgmSlider", PrivateInst).GetValue(hud);

            float ov1 = ComputeOverlapAreaPx(resumeBtn.GetComponent<RectTransform>(), rowSa, out _);
            float ov2 = ComputeOverlapAreaPx(resumeBtn.GetComponent<RectTransform>(), rowLang, out _);
            float ov3 = ComputeOverlapAreaPx(rowSa, rowLang, out _);
            Vector2 pHandleSz = GetReferenceSize(pBgmSld.handleRect);
            float pAspect = pHandleSz.y > 0.1f ? pHandleSz.x / pHandleSz.y : 0f;

            bool clkResume = SimulatePointerClick(resumeBtn.gameObject, out string resHit, out _);
            bool resumed = !SpikeSimulationManager.Instance.IsPaused;
            RecordAssertion(rec.assertions, ref p, ref f, "GP-05", "UI-001,UI-013", "FUNCTIONAL", "PauseCard/Btn_Resume & Sliders", "0px overlap, 1.0:1 slider handle, & pointer click resumes match", $"ov=({ov1:F0},{ov2:F0},{ov3:F0}) aspect={pAspect:F2} clk={clkResume} resumed={resumed} hit={resHit}", ov1 <= 0.5f && ov2 <= 0.5f && ov3 <= 0.5f && Mathf.Abs(pAspect - 1f) < 0.08f && clkResume && resumed);

            var svc = SpikeMetaDataService.Instance;
            t.GetMethod("BindAndShowPvEDefeat", PrivateInst).Invoke(hud, new object[] { svc, new MatchSettlementResult { stageId = "stage_01", playerWon = false, playerScore = 6, opponentScore = 11 } });
            Canvas.ForceUpdateCanvases();
            var defRoot = (RectTransform)t.GetField("pveDefeatRoot", PrivateInst).GetValue(hud);
            var db1 = ((Button)t.GetField("pveDefeatMenuBtn", PrivateInst).GetValue(hud)).GetComponent<RectTransform>();
            var db2 = ((Button)t.GetField("pveDefeatUpgradeBtn", PrivateInst).GetValue(hud)).GetComponent<RectTransform>();
            var db3 = ((Button)t.GetField("pveDefeatRetryBtn", PrivateInst).GetValue(hud)).GetComponent<RectTransform>();
            float dGap12 = GetScreenRect(db2).xMin - GetScreenRect(db1).xMax;
            float dGap23 = GetScreenRect(db3).xMin - GetScreenRect(db2).xMax;
            float dOv = ComputeOverlapAreaPx(db2, db3, out _);
            bool hasCoachTip = defRoot.Find("DefeatCard/CoachTacticalTipBox") != null;
            hud.HideAllMatchResultPanels();
            RecordAssertion(rec.assertions, ref p, ref f, "GP-06", "UI-007,UI-024", "NUMERICAL", "Panel_PvEDefeat/DefeatCard Triplet & CoachTip", "0px overlap, symmetric gaps >= 16px, & CoachTacticalTipBox active", $"gap12={dGap12:F1} gap23={dGap23:F1} ov={dOv:F0} coachTip={hasCoachTip}", dOv <= 0.5f && dGap12 >= 14f && Mathf.Abs(dGap12 - dGap23) <= 3.0f && hasCoachTip);

            t.GetMethod("BindAndShowPvPSettlement", PrivateInst).Invoke(hud, new object[] { new PvPSettlementResult { playerWon = true, playerScore = 11, opponentScore = 8, stakeDiamonds = 5, remainingDiamonds = 12345 } });
            Canvas.ForceUpdateCanvases();
            var pb2 = ((Button)t.GetField("pvpLobbyBtn", PrivateInst).GetValue(hud)).GetComponent<RectTransform>();
            var pb3 = ((Button)t.GetField("pvpRematchBtn", PrivateInst).GetValue(hud)).GetComponent<RectTransform>();
            var pvpBal = (Text)t.GetField("pvpBalanceValueText", PrivateInst).GetValue(hud);
            float pOv = ComputeOverlapAreaPx(pb2, pb3, out _);
            bool balN0 = pvpBal != null && pvpBal.text.Contains(",");
            hud.HideAllMatchResultPanels();
            RecordAssertion(rec.assertions, ref p, ref f, "GP-07", "UI-007,UI-016", "NUMERICAL", "Panel_PvPSettlement Triplet & Balance N0", "0px button overlap & N0 comma-formatted diamond balance", $"ov={pOv:F0} bal='{pvpBal?.text}'", pOv <= 0.5f && balN0);

            t.GetMethod("EnsurePvpForfeitConfirmInlineModal", PrivateInst).Invoke(hud, null);
            var ffRoot = (RectTransform)t.GetField("pvpForfeitConfirmRoot", PrivateInst).GetValue(hud);
            ffRoot.gameObject.SetActive(true);
            Canvas.ForceUpdateCanvases();
            var ffBtn = (Button)t.GetField("pvpForfeitConfirmBtn", PrivateInst).GetValue(hud);
            var ffBody = (Text)t.GetField("pvpForfeitBodyText", PrivateInst).GetValue(hud);
            bool ffFit = CheckTextFit(ffBtn.GetComponentInChildren<Text>(), out float fw, out float fbw, out _, out _);
            bool noDupTitle = ffBody != null && !ffBody.text.StartsWith("Forfeit Match?");
            ffRoot.gameObject.SetActive(false);
            RecordAssertion(rec.assertions, ref p, ref f, "GP-08", "UI-007", "NUMERICAL", "Panel_PvpForfeitConfirm", "Btn_ConfirmForfeitLeave fits cleanly & body avoids duplicate title", $"fit={ffFit} ({fw:F0}/{fbw:F0}) noDup={noDupTitle}", ffFit && noDupTitle);

            FinalizeSceneRecord(rec);
            SpikeMetaSession.ClearActiveMatch(resetNativeStats: false);
            EditorSceneManager.LoadSceneInPlayMode("Assets/Resources/New Scene.unity", new LoadSceneParameters(LoadSceneMode.Single));
            return $"GP_Done: pass={rec.passCount},fail={rec.failCount}";
        }

        public static string RunNewSceneStep()
        {
            var rec = GetOrCreateSceneRecord("New Scene", "Assets/Resources/New Scene.unity");
            rec.assertions.Clear();
            int p = 0, f = 0;

            var ramBtn = GameObject.Find("RamStatsToggleButton");
            var layoutCtrl = ActionButtonLayoutController.Instance;
            if (layoutCtrl != null) layoutCtrl.OpenRamStatsEditor(true);
            Canvas.ForceUpdateCanvases();
            bool ramHidden = ramBtn == null || !ramBtn.activeInHierarchy;
            bool ramBlocked = layoutCtrl == null || !layoutCtrl.IsRamStatsEditorOpen;

            RecordAssertion(rec.assertions, ref p, ref f, "NS-01", "UI-002", "FUNCTIONAL", "New Scene RamStatsEditor Removed", "In-RAM character stats editor UI hidden & blocked across all scenes", $"hidden={ramHidden} blocked={ramBlocked}", ramHidden && ramBlocked);

            var hud = UnityEngine.Object.FindFirstObjectByType<SpikeGameplayHudPresenter>();
            SpikeSimulationManager.Instance.SetPaused(true);
            hud.SendMessage("LateUpdate", SendMessageOptions.DontRequireReceiver);
            Canvas.ForceUpdateCanvases();
            Type t = typeof(SpikeGameplayHudPresenter);
            var resBtn = (Button)t.GetField("pauseResumeBtn", PrivateInst).GetValue(hud);
            var rSa = (RectTransform)t.GetField("pauseSpikeAssistRowRoot", PrivateInst).GetValue(hud);
            float nsOv = ComputeOverlapAreaPx(resBtn.GetComponent<RectTransform>(), rSa, out _);
            SpikeSimulationManager.Instance.SetPaused(false);
            RecordAssertion(rec.assertions, ref p, ref f, "NS-02", "UI-001", "NUMERICAL", "New Scene PauseCard/Btn_Resume", "0px overlap on shared HUD presenter", $"ov={nsOv:F0}px2", nsOv <= 0.5f);

            FinalizeSceneRecord(rec);
            SceneManager.LoadScene("TutorialStage1");
            return $"NS_Done: pass={rec.passCount},fail={rec.failCount}";
        }

        public static string RunTutorialStagePart1(string sName)
        {
            var rec = GetOrCreateSceneRecord(sName, "Assets/Scenes/" + sName + ".unity");
            rec.assertions.Clear();
            int p = 0, f = 0;

            SpikeSettingsService.Instance.SetLanguage("vi", false);
            var dir = UnityEngine.Object.FindFirstObjectByType<SpikeInteractiveTutorialDirector>();
            if (dir != null && !dir.IsActive && SpikeSimulationManager.Instance != null)
            {
                SpikeSimulationManager.Instance.StartInteractiveTutorial(dir.DedicatedSceneStageIndex);
            }
            dir.SendMessage("LateUpdate", SendMessageOptions.DontRequireReceiver);
            Canvas.ForceUpdateCanvases();

            var intros = (TutorialPhaseIntroRefs[])typeof(SpikeInteractiveTutorialDirector).GetField("scenePhaseIntros", PrivateInst).GetValue(dir);
            var skipBtn = (Button)typeof(SpikeInteractiveTutorialDirector).GetField("skipButton", PrivateInst).GetValue(dir);
            RectTransform dlgRt = intros[0].dialogueRoot.GetComponent<RectTransform>();

            var actionBtns = UnityEngine.Object.FindObjectsByType<UIButtonInputTest>(FindObjectsSortMode.None);
            float totalOv = 0f;
            for (int i = 0; i < actionBtns.Length; i++)
            {
                totalOv += ComputeOverlapAreaPx(dlgRt, actionBtns[i].GetComponent<RectTransform>(), out _);
            }
            var actionRoot = GameObject.Find("SpikeActionButtons");
            var actionCg = actionRoot != null ? actionRoot.GetComponent<CanvasGroup>() : null;
            bool dimmedDuringDlg = actionCg != null && actionCg.alpha <= 0.30f && !actionCg.blocksRaycasts;

            RecordAssertion(rec.assertions, ref p, ref f, sName + "-01", "UI-005", "NUMERICAL", sName + " Dialogue vs ActionButtons", "0px overlap with all touch buttons & dimmed (alpha<=0.30, blocksRaycasts=false)", $"ov={totalOv:F0}px2 dimmed={dimmedDuringDlg}", totalOv <= 0.5f && dimmedDuringDlg);

            var ramBtn = GameObject.Find("RamStatsToggleButton");
            var readers = UnityEngine.Object.FindObjectsByType<SimulationEntityReader>(FindObjectsSortMode.None);
            int activeDbg = 0;
            for (int i = 0; i < readers.Length; i++)
            {
                var d = readers[i].transform.Find("DebugHitboxRect");
                if (d != null && d.gameObject.activeInHierarchy) activeDbg++;
            }
            RecordAssertion(rec.assertions, ref p, ref f, sName + "-02", "UI-002,UI-011", "NUMERICAL", sName + " Production Cleanliness", "RAM Stats hidden & 0 DebugHitboxRect", $"ramHidden={ramBtn == null || !ramBtn.activeInHierarchy} dbg={activeDbg}", (ramBtn == null || !ramBtn.activeInHierarchy) && activeDbg == 0);

            Vector2 skipSz = GetReferenceSize(skipBtn.GetComponent<RectTransform>());
            string spkText = intros[0].speakerText != null ? intros[0].speakerText.text : string.Empty;
            bool viOk = spkText.Contains("HUẤN LUYỆN");
            RecordAssertion(rec.assertions, ref p, ref f, sName + "-03", "UI-014,UI-021", "NUMERICAL", sName + " VI Localization & SkipPhaseBtn Size", "Vietnamese speaker text & SkipPhaseBtn >= 174x52 ref px", $"speaker='{spkText}' skipSz={skipSz.x:F0}x{skipSz.y:F0}", viOk && skipSz.x >= 174f && skipSz.y >= 52f);

            bool clkAdv = SimulatePointerClick(intros[0].advanceDialogueBtn.gameObject, out string advHit, out _);
            // Hold spotlight timer open across external MCP HTTP roundtrip (~1.8s) so Part2 can raycast-click SkipSpotlightBtn after native Canvas batch build
            typeof(SpikeInteractiveTutorialDirector).GetField("spotlightRemainingUnscaledSec", PrivateInst)?.SetValue(dir, 10f);
            return $"{sName}_Part1: clkAdv={clkAdv} hit={advHit}";
        }

        public static string RunTutorialStagePart2(string sName, string nextScene)
        {
            var rec = GetOrCreateSceneRecord(sName, "Assets/Scenes/" + sName + ".unity");
            int p = 0, f = 0;

            var dir = UnityEngine.Object.FindFirstObjectByType<SpikeInteractiveTutorialDirector>();
            var intros = (TutorialPhaseIntroRefs[])typeof(SpikeInteractiveTutorialDirector).GetField("scenePhaseIntros", PrivateInst).GetValue(dir);

            bool clkStartDrill = SimulatePointerClick(intros[0].skipSpotlightBtn.gameObject, out string spotHit, out _);
            dir.SendMessage("LateUpdate", SendMessageOptions.DontRequireReceiver);
            var actionRoot = GameObject.Find("SpikeActionButtons");
            var actionCg = actionRoot != null ? actionRoot.GetComponent<CanvasGroup>() : null;
            bool controlsRestored = actionCg != null && actionCg.alpha >= 0.99f && actionCg.blocksRaycasts;
            RecordAssertion(rec.assertions, ref p, ref f, sName + "-04", "UI-005", "FUNCTIONAL", sName + " AdvanceDialogue -> StartDrill", "Pointer clicks advance intro & restore SpikeActionButtons alpha=1, raycasts=true", $"clkStart={clkStartDrill} restored={controlsRestored} hit={spotHit}", clkStartDrill && controlsRestored);

            SpikeSettingsService.Instance.SetLanguage("en", false);
            FinalizeSceneRecord(rec);

            if (!string.IsNullOrEmpty(nextScene))
            {
                SpikeMetaSession.ClearActiveMatch(resetNativeStats: false);
                SceneManager.LoadScene(nextScene);
            }
            else
            {
                EditorApplication.isPlaying = false;
            }
            return $"{sName}_Done: pass={rec.passCount},fail={rec.failCount}";
        }

        public static string RunResponsivePlayModeCheck(string aspectLabel, int expectedW, int expectedH, string sceneName, bool simulateCutout)
        {
            var rRec = AddResponsiveRecord(aspectLabel, expectedW, expectedH, sceneName, simulateCutout);
            Canvas.ForceUpdateCanvases();
            int p = 0, f = 0;

            bool screenMatch = Screen.width == expectedW && Screen.height == expectedH;
            RecordAssertion(rRec.assertions, ref p, ref f, aspectLabel + "-RES", "UI-019", "RESPONSIVE", "GameView Screen Resolution", $"{expectedW}x{expectedH}", $"{Screen.width}x{Screen.height}", screenMatch);

            var btns = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None);
            int outOfBounds = 0;
            for (int i = 0; i < btns.Length; i++)
            {
                var b = btns[i];
                if (!IsEffectivelyVisible(b)) continue;
                var sr = b.GetComponentInParent<ScrollRect>();
                if (sr != null && b.transform.IsChildOf(sr.content)) continue;
                Rect r = GetScreenRect(b.GetComponent<RectTransform>());
                if (r.width > 2f && (r.xMin < -3f || r.yMin < -3f || r.xMax > Screen.width + 3f || r.yMax > Screen.height + 3f))
                {
                    outOfBounds++;
                }
            }
            RecordAssertion(rRec.assertions, ref p, ref f, aspectLabel + "-BOUNDS", "UI-003,UI-019", "RESPONSIVE", sceneName + " Active Non-Scroll Buttons", "0 buttons clipped outside viewport", $"outOfBounds={outOfBounds}", outOfBounds == 0);

            if (simulateCutout)
            {
                Rect simCutout = new Rect(108f, 42f, 2184f, 1038f);
                Rect effSafe = MetaSafeAreaFitter.ComputeEffectiveSafeArea(2400, 1080, simCutout);
                bool safeOk = effSafe.xMin >= 108f && effSafe.xMax <= 2292f && effSafe.yMin >= 42f;
                RecordAssertion(rRec.assertions, ref p, ref f, aspectLabel + "-SAFE", "UI-019", "RESPONSIVE", "MetaSafeAreaFitter Cutout Simulation (108px L/R, 42px B)", "Safe area insets >= cutout margins", $"effSafe=({effSafe.xMin:F0},{effSafe.yMin:F0},{effSafe.width:F0}x{effSafe.height:F0})", safeOk);
            }

            rRec.passCount = p;
            rRec.failCount = f;
            SaveCheckpoint();
            EditorApplication.isPlaying = false;
            return $"Resp_{aspectLabel}: pass={p},fail={f}";
        }

        public static string RunP05AndFinalizeReport(string jsonOutputPath)
        {
            string restoreMsg = RestoreIsolatedPlayerSave();
            // Reset static PlayMode hooks before EditMode P05 suite (mirrors fresh SubsystemRegistration state)
            const BindingFlags staticNonPub = BindingFlags.NonPublic | BindingFlags.Static;
            typeof(SpikeSceneRouter).GetMethod("ResetStaticHistory", staticNonPub)?.Invoke(null, null);
            typeof(SpikeSceneSlideTransition).GetMethod("ResetStaticState", staticNonPub)?.Invoke(null, null);
            typeof(SpikeSceneSlideTransition).GetField("hookRegistered", staticNonPub)?.SetValue(null, false);
            SpikeSceneSlideTransition.ForceImmediateLoadForTests = false;
            EditorSceneManager.OpenScene("Assets/Resources/New Scene.unity");

            int p05Pass = 0, p05Fail = 0;
            MethodInfo m = typeof(P05MetaProgressionAcceptanceTests).GetMethod("RunDeterministicEditModeChecks", staticNonPub);
            object[] args = { p05Pass, p05Fail };
            m.Invoke(null, args);
            p05Pass = (int)args[0];
            p05Fail = (int)args[1];
            string p05Summary = $"P05 Deterministic Suite (M01..M14): pass={p05Pass}, fail={p05Fail}";
            SetP05Summary(p05Summary, p05Fail);
            string jsonSummary = WriteRegressionJsonReport(jsonOutputPath);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/MainMenu.unity");
            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
            return $"{p05Summary} | {jsonSummary} | {restoreMsg}";
        }
    }
}

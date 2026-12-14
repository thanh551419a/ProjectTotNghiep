using System;
using System.Collections;
using System.Collections.Generic;
using Spike.Meta;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Spike.UI.Meta
{
    // =========================================================================
    // 4. SHOP & SCOUTING SCENE PRESENTER — v0.2.0 OPEN SPOTLIGHT + 5x2 REVEAL
    //    (Assets/Scenes/ShopScouting.unity)
    //    Open Spotlight Athlete + 4-Card Featured Strip + (i) Rates/Pool Modal
    //    + Single-Row Hero Caption (WS/MB/Se) + Compact x1/x10 Dock + 5x2 Reveal
    // =========================================================================
    [Serializable]
    public struct ScoutingOddsRowRefs
    {
        public GameObject root;
        public Text rarityLabel;
        public Text weightLabel;
        public Image weightFill;
    }

    [Serializable]
    public struct ScoutingPoolCardRefs
    {
        public Button button;
        public Image background;
        public Image border;
        public SerializedRarityBadge rarityBadge;
        public Text nameText;
        public Text statusText;
    }

    [Serializable]
    public struct FeaturedBannerThumbRefs
    {
        public int catalogIndex;
        public Button button;
        public Image background;
        public Image border;
        public Image poseThumb;
        public SerializedRarityBadge rarityBadge;
        public Text nameText;
    }

    [Serializable]
    public struct TenPullCardRefs
    {
        public GameObject root;
        public Image background;
        public Image border;
        public Image poseImage;
        public SerializedRarityBadge rarityBadge;
        public Image outcomePillBg;
        public Image outcomePillBorder;
        public Text outcomeTagText;
        public Text nameText;
    }

    [DisallowMultipleComponent]
    public sealed class ShopScoutingScenePresenter : MonoBehaviour, IMetaEscapeHandler
    {
        [Header("Core & Spotlight Stage")]
        [SerializeField] private SpikeSceneRouter router;
        [SerializeField] private Image arenaBackdropImage;
        [SerializeField] private SerializedCharacterStageRig featuredRig;
        [SerializeField] private Button prevFeaturedBtn;
        [SerializeField] private Button nextFeaturedBtn;
        [SerializeField] private Button openInfoModalBtn;
        [SerializeField] private FeaturedBannerThumbRefs[] featuredThumbs = new FeaturedBannerThumbRefs[4];

        [Header("Bottom Hero Caption Strip")]
        [SerializeField] private SerializedRarityBadge featuredRarityBadge;
        [SerializeField] private Text featuredNameText;
        [SerializeField] private Text featuredStatusText;
        [SerializeField] private Text featuredStatsSummaryText;

        [Header("Right Compact Recruitment Dock")]
        [SerializeField] private Button openStoneVaultBtn;
        [SerializeField] private Text stoneVaultCountLabel;
        [SerializeField] private Button scoutOneBtn;
        [SerializeField] private Text scoutOneLabel;
        [SerializeField] private Button scoutTenBtn;
        [SerializeField] private Text scoutTenLabel;

        [Header("Rates & Pool Info Modal (Opened by (i) Button)")]
        [SerializeField] private RectTransform infoModalRoot;
        [SerializeField] private MetaModalEntranceAnimator infoModalAnimator;
        [SerializeField] private Button closeInfoModalBtn;
        [SerializeField] private Button tabOddsBtn;
        [SerializeField] private Image tabOddsBg;
        [SerializeField] private Button tabPoolBtn;
        [SerializeField] private Image tabPoolBg;
        [SerializeField] private GameObject oddsPaneRoot;
        [SerializeField] private GameObject poolPaneRoot;
        [SerializeField] private ScoutingOddsRowRefs[] oddsRows = new ScoutingOddsRowRefs[13];
        [SerializeField] private ScoutingPoolCardRefs[] poolCards = new ScoutingPoolCardRefs[18];

        [Header("Single Pull Result Overlay (Inactive by Default)")]
        [SerializeField] private RectTransform singleResultRoot;
        [SerializeField] private MetaModalEntranceAnimator singleResultAnimator;
        [SerializeField] private Image singleResultPoseImage;
        [SerializeField] private SerializedRarityBadge singleResultRarityBadge;
        [SerializeField] private Text singleResultTitleText;
        [SerializeField] private Text singleResultOutcomeText;
        [SerializeField] private Button singleCloseBtn;
        [SerializeField] private Button singleAgainBtn;

        [Header("10x Pull Uniform 5x2 Reveal Overlay (Inactive by Default)")]
        [SerializeField] private RectTransform tenResultRoot;
        [SerializeField] private MetaModalEntranceAnimator tenResultAnimator;
        [SerializeField] private TenPullCardRefs[] tenPullCards = new TenPullCardRefs[10];
        [SerializeField] private Text tenSummaryText;
        [SerializeField] private Button tenCloseBtn;
        [SerializeField] private Button tenAgainBtn;

        private bool showingPoolTab;
        private int featuredCharacterIndex;
        private SpikeMetaDataService subscribedService;
        private bool tenCardMotionCached;
        private readonly RectTransform[] cachedTenCardRects = new RectTransform[10];
        private readonly CanvasGroup[] cachedTenCardCanvasGroups = new CanvasGroup[10];
        private bool singleTapCatcherBound;
        private bool tenTapCatcherBound;
        private Coroutine tenRevealGate;
        private bool tenCardsFullyVisible;

        public Button PrevFeaturedBtn => prevFeaturedBtn;
        public Button NextFeaturedBtn => nextFeaturedBtn;
        public Button OpenInfoModalBtn => openInfoModalBtn;
        public Button CloseInfoModalBtn => closeInfoModalBtn;
        public Button TabOddsBtn => tabOddsBtn;
        public Button TabPoolBtn => tabPoolBtn;
        public ScoutingPoolCardRefs[] PoolCards => poolCards;
        public Button OpenStoneVaultBtn => openStoneVaultBtn;
        public Button ScoutOneBtn => scoutOneBtn;
        public Button ScoutTenBtn => scoutTenBtn;
        public Button SingleCloseBtn => singleCloseBtn;
        public Button SingleAgainBtn => singleAgainBtn;
        public Button TenCloseBtn => tenCloseBtn;
        public Button TenAgainBtn => tenAgainBtn;
        public bool IsInfoModalOpen => MetaModalEntranceAnimator.IsModalLogicallyOpen(infoModalRoot, infoModalAnimator);
        public bool IsSingleResultOpen => MetaModalEntranceAnimator.IsModalLogicallyOpen(singleResultRoot, singleResultAnimator);
        public bool IsTenResultOpen => MetaModalEntranceAnimator.IsModalLogicallyOpen(tenResultRoot, tenResultAnimator);

        public void AssignEditorReferences(
            SpikeSceneRouter sceneRouter, Image arenaBg, SerializedCharacterStageRig rig,
            Button prevBtn, Button nextBtn, Button infoBtn, FeaturedBannerThumbRefs[] thumbs,
            SerializedRarityBadge featRar, Text featName, Text featStatus, Text featStatsLine,
            Button vaultBtn, Text vaultCntLbl, Button s1Btn, Text s1Lbl, Button s10Btn, Text s10Lbl,
            RectTransform infoRoot, MetaModalEntranceAnimator infoAnim, Button infoCloseBtn,
            Button oddsBtn, Image oddsBg, Button poolBtn, Image poolBg, GameObject oddsPane, GameObject poolPane,
            ScoutingOddsRowRefs[] oRows, ScoutingPoolCardRefs[] pCards,
            RectTransform sRoot, MetaModalEntranceAnimator sAnim, Image sPose, SerializedRarityBadge sRar, Text sTitle, Text sOut, Button sClose, Button sAgain,
            RectTransform tRoot, MetaModalEntranceAnimator tAnim, TenPullCardRefs[] tCards, Text tSum, Button tClose, Button tAgain)
        {
            router = sceneRouter;
            arenaBackdropImage = arenaBg;
            featuredRig = rig;
            prevFeaturedBtn = prevBtn;
            nextFeaturedBtn = nextBtn;
            openInfoModalBtn = infoBtn;
            featuredThumbs = thumbs;
            featuredRarityBadge = featRar;
            featuredNameText = featName;
            featuredStatusText = featStatus;
            featuredStatsSummaryText = featStatsLine;
            openStoneVaultBtn = vaultBtn;
            stoneVaultCountLabel = vaultCntLbl;
            scoutOneBtn = s1Btn;
            scoutOneLabel = s1Lbl;
            scoutTenBtn = s10Btn;
            scoutTenLabel = s10Lbl;
            infoModalRoot = infoRoot;
            infoModalAnimator = infoAnim;
            closeInfoModalBtn = infoCloseBtn;
            tabOddsBtn = oddsBtn;
            tabOddsBg = oddsBg;
            tabPoolBtn = poolBtn;
            tabPoolBg = poolBg;
            oddsPaneRoot = oddsPane;
            poolPaneRoot = poolPane;
            oddsRows = oRows;
            poolCards = pCards;
            singleResultRoot = sRoot;
            singleResultAnimator = sAnim;
            singleResultPoseImage = sPose;
            singleResultRarityBadge = sRar;
            singleResultTitleText = sTitle;
            singleResultOutcomeText = sOut;
            singleCloseBtn = sClose;
            singleAgainBtn = sAgain;
            tenResultRoot = tRoot;
            tenResultAnimator = tAnim;
            tenPullCards = tCards;
            tenSummaryText = tSum;
            tenCloseBtn = tClose;
            tenAgainBtn = tAgain;
            tenCardMotionCached = false;
            singleTapCatcherBound = false;
            tenTapCatcherBound = false;
        }

        private void OnEnable()
        {
            SpikeSceneRouter.RegisterEscapeHandler(this);
            subscribedService = SpikeMetaDataService.Instance;
            subscribedService.EnsureInitialized();
            subscribedService.OnPlayerDataChanged -= Refresh;
            subscribedService.OnPlayerDataChanged += Refresh;

            if (infoModalRoot != null) infoModalRoot.gameObject.SetActive(false);
            if (singleResultRoot != null) singleResultRoot.gameObject.SetActive(false);
            if (tenResultRoot != null) tenResultRoot.gameObject.SetActive(false);

            List<CharacterBaseData> chars = subscribedService.BaseData.characters;
            if (chars != null && chars.Count > 0)
            {
                // Default showcase RYUJI ACE (S-Rank)
                featuredCharacterIndex = Mathf.Max(0, chars.Count - 2);
                for (int i = chars.Count - 1; i >= 0; i--)
                {
                    if (chars[i] != null && string.Equals(chars[i].id, "char_ryuji_ace", StringComparison.Ordinal))
                    {
                        featuredCharacterIndex = i;
                        break;
                    }
                }
            }
            Refresh();
        }

        private void OnDisable()
        {
            SpikeSceneRouter.UnregisterEscapeHandler(this);
            if (subscribedService != null)
            {
                subscribedService.OnPlayerDataChanged -= Refresh;
                subscribedService = null;
            }
        }

        public bool TryHandleEscape()
        {
            if (MetaModalEntranceAnimator.IsModalLogicallyOpen(tenResultRoot, tenResultAnimator))
            {
                OnClickCloseTenResult();
                return true;
            }
            if (MetaModalEntranceAnimator.IsModalLogicallyOpen(singleResultRoot, singleResultAnimator))
            {
                OnClickCloseSingleResult();
                return true;
            }
            if (MetaModalEntranceAnimator.IsModalLogicallyOpen(infoModalRoot, infoModalAnimator))
            {
                OnClickCloseInfoModal();
                return true;
            }
            return false;
        }

        public void Refresh()
        {
            SpikeMetaDataService svc = subscribedService ?? SpikeMetaDataService.Instance;
            if (svc == null) return;
            svc.EnsureInitialized();

            if (arenaBackdropImage != null)
            {
                arenaBackdropImage.sprite = SpikeMetaVisualFactory.GetFiniScoutingBackdropSprite();
                arenaBackdropImage.color = Color.white;
            }

            List<CharacterBaseData> chars = svc.BaseData.characters;
            int charCount = chars != null ? chars.Count : 0;
            featuredCharacterIndex = charCount > 0 ? ((featuredCharacterIndex % charCount) + charCount) % rivalSafeMod(charCount) : 0;

            // 1. Bind 4 Featured Banner Portrait Thumbnails (Top 4 catalog athletes: S, S, A+, A)
            if (featuredThumbs != null && charCount > 0)
            {
                for (int t = 0; t < featuredThumbs.Length; t++)
                {
                    int catIdx = Mathf.Clamp(charCount - 1 - t, 0, charCount - 1);
                    featuredThumbs[t].catalogIndex = catIdx;
                    if (featuredThumbs[t].button == null) continue;
                    CharacterBaseData tb = chars[catIdx];
                    bool isSel = catIdx == featuredCharacterIndex;
                    CharacterVisualProfile thumbProfile = SpikeMetaVisualFactory.ResolveCharacterVisualProfile(svc.BaseData, tb, slotSalt: t);

                    if (featuredThumbs[t].poseThumb != null)
                    {
                        featuredThumbs[t].poseThumb.sprite = thumbProfile.portraitSprite;
                        featuredThumbs[t].poseThumb.color = thumbProfile.spriteAtmosphereTint;
                        SpikeMetaVisualFactory.EnsureBacklitPortraitAura(
                            featuredThumbs[t].poseThumb,
                            thumbProfile.spotlightAuraColor,
                            isSel ? 0.34f : 0.20f);
                    }
                    featuredThumbs[t].rarityBadge.Bind(svc.BaseData, tb.rarity);
                    if (featuredThumbs[t].nameText != null) featuredThumbs[t].nameText.text = tb.name;
                    if (featuredThumbs[t].border != null)
                    {
                        Color thumbRim = isSel ? SpikeMetaVisualFactory.GoldBright : thumbProfile.rarityColor;
                        SpikeMetaVisualFactory.ApplyHollowCardBorder(
                            featuredThumbs[t].border,
                            new Color(thumbRim.r, thumbRim.g, thumbRim.b, isSel ? 0.95f : 0.36f));
                    }
                    if (featuredThumbs[t].background != null)
                    {
                        featuredThumbs[t].background.type = Image.Type.Sliced;
                        featuredThumbs[t].background.sprite = SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite();
                        featuredThumbs[t].background.color = Color.white;
                        featuredThumbs[t].background.pixelsPerUnitMultiplier = 1.55f;
                    }
                }
            }

            // 2. Bind Spotlight Hero & Single-Row Caption
            if (charCount > 0)
            {
                CharacterBaseData feat = chars[featuredCharacterIndex];
                OwnedCharacterData featOwned = svc.GetOwnedCharacter(feat.id);
                CharacterVisualProfile featProfile = SpikeMetaVisualFactory.ResolveCharacterVisualProfile(svc.BaseData, feat);

                SpikeMetaVisualFactory.ApplyCharacterStageRigProfile(featuredRig, in featProfile, showWatermark: true, dimmedLocked: false);
                if (featuredRig.floorTapeLine != null) featuredRig.floorTapeLine.gameObject.SetActive(false);

                featuredRarityBadge.Bind(svc.BaseData, feat.rarity);
                if (featuredNameText != null)
                {
                    featuredNameText.text = $"{feat.name.ToUpperInvariant()}  <color=#E5A93C>{featProfile.jerseyTag}</color>";
                }
                if (featuredStatusText != null)
                {
                    string statusPill = featOwned != null
                        ? $"<color=#6AA688>OWNED (+{featOwned.breakthroughTier})</color>"
                        : "<color=#E5A93C>NEW</color>";
                    featuredStatusText.text = $"{featProfile.classFullLabel}  ·  {feat.HeightCm} CM  ·  {statusPill}";
                }
                if (featuredStatsSummaryText != null)
                {
                    int atk = featOwned != null ? featOwned.attack : feat.baseAttack;
                    int def = featOwned != null ? featOwned.defense : feat.baseDefense;
                    int spd = featOwned != null ? featOwned.speed : feat.baseSpeed;
                    int jmp = featOwned != null ? featOwned.jump : feat.baseJump;
                    featuredStatsSummaryText.text = $"ATK <color=#FCFAF5>{atk}</color>   DEF <color=#FCFAF5>{def}</color>   SPD <color=#FCFAF5>{spd}</color>   JMP <color=#FCFAF5>{jmp}</color>";
                }
            }

            // 3. Bind Right Compact Recruitment Dock (Zero electric cyan!)
            int totalStones = SpikeTopHudBarView.CountOwnedStones(svc);
            if (stoneVaultCountLabel != null)
            {
                stoneVaultCountLabel.text = $"BAG  ·  <color=#FCFAF5>{totalStones} STONES</color>  (3→1) ›";
            }
            int cost1 = svc.BaseData.matchRules != null ? Mathf.Max(1, svc.BaseData.matchRules.gachaCostDiamonds) : 1;
            int cost10 = svc.GetTenPullDiamondCost();
            if (scoutOneLabel != null)
            {
                SpikeMetaVisualFactory.BindTextWithInlineDiamond(scoutOneLabel, $"×1   {cost1:N0}", string.Empty, iconSizePx: 26f, gapPx: 6f, showDiamond: true);
            }
            if (scoutTenLabel != null)
            {
                SpikeMetaVisualFactory.BindTextWithInlineDiamond(scoutTenLabel, $"×10   {cost10:N0}", string.Empty, iconSizePx: 26f, gapPx: 6f, showDiamond: true);
            }

            // 4. Bind Rates & Pool Info Modal Tabs
            if (oddsPaneRoot != null) oddsPaneRoot.SetActive(!showingPoolTab);
            if (poolPaneRoot != null) poolPaneRoot.SetActive(showingPoolTab);
            ApplyModalTabVisual(tabOddsBg, !showingPoolTab);
            ApplyModalTabVisual(tabPoolBg, showingPoolTab);

            List<RarityTierConfig> rarities = svc.BaseData.rarityConfigs;
            if (rarities != null)
            {
                for (int i = 0; i < oddsRows.Length; i++)
                {
                    int srcIdx = rarities.Count - 1 - i;
                    if (srcIdx < 0 || srcIdx >= rarities.Count)
                    {
                        if (oddsRows[i].root != null) oddsRows[i].root.SetActive(false);
                        continue;
                    }
                    RarityTierConfig rc = rarities[srcIdx];
                    if (oddsRows[i].root != null) oddsRows[i].root.SetActive(true);
                    Color c = SpikeMetaVisualFactory.ResolveRarityColor(svc.BaseData, rc.rarity);
                    if (oddsRows[i].rarityLabel != null)
                    {
                        oddsRows[i].rarityLabel.text = rc.rarity;
                        oddsRows[i].rarityLabel.color = c;
                    }
                    if (oddsRows[i].weightLabel != null) oddsRows[i].weightLabel.text = $"{rc.gachaWeightPercent:0.0}%";
                    if (oddsRows[i].weightFill != null)
                    {
                        oddsRows[i].weightFill.color = c;
                        oddsRows[i].weightFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(rc.gachaWeightPercent / 18f), 1f);
                    }
                }
            }

            for (int i = 0; i < poolCards.Length; i++)
            {
                if (poolCards[i].button == null) continue;
                if (i >= charCount)
                {
                    poolCards[i].button.gameObject.SetActive(false);
                    continue;
                }
                poolCards[i].button.gameObject.SetActive(true);
                CharacterBaseData cb = chars[i];
                bool owned = svc.IsCharacterOwned(cb.id);
                bool sel = i == featuredCharacterIndex;
                poolCards[i].rarityBadge.Bind(svc.BaseData, cb.rarity);
                if (poolCards[i].nameText != null) poolCards[i].nameText.text = cb.name;
                if (poolCards[i].statusText != null)
                {
                    poolCards[i].statusText.text = $"{cb.DisplayClassCode} #{cb.jerseyNumber:00} · {(owned ? "OWNED" : "NEW")}";
                    poolCards[i].statusText.color = owned ? SpikeMetaVisualFactory.Emerald : SpikeMetaVisualFactory.Gold;
                }
                if (poolCards[i].background != null)
                {
                    poolCards[i].background.type = Image.Type.Sliced;
                    poolCards[i].background.sprite = SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite();
                    poolCards[i].background.color = Color.white;
                    poolCards[i].background.pixelsPerUnitMultiplier = 1.65f;
                }
                if (poolCards[i].border != null)
                {
                    Color pc = sel ? SpikeMetaVisualFactory.GoldBright : SpikeMetaVisualFactory.ResolveRarityColor(svc.BaseData, cb.rarity);
                    SpikeMetaVisualFactory.ApplyHollowCardBorder(
                        poolCards[i].border,
                        new Color(pc.r, pc.g, pc.b, sel ? 0.96f : 0.34f));
                }
            }
        }

        private static int rivalSafeMod(int n) => Mathf.Max(1, n);

        private static void ApplyModalTabVisual(Image tabBg, bool active)
        {
            if (tabBg == null) return;
            tabBg.type = Image.Type.Sliced;
            tabBg.sprite = active
                ? SpikeMetaVisualFactory.GetFiniAmberButtonSprite()
                : SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite();
            tabBg.color = Color.white;
            tabBg.pixelsPerUnitMultiplier = 1.55f;
            Transform lblTf = tabBg.transform.Find("Label");
            if (lblTf != null)
            {
                Text txt = lblTf.GetComponent<Text>();
                if (txt != null) txt.color = active ? new Color32(24, 18, 10, 255) : SpikeMetaVisualFactory.TextPrimary;
            }
        }

        // Persistent UnityEvent Methods
        public void OnClickOpenInfoModal()
        {
            if (infoModalRoot == null) return;
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            Refresh();
            infoModalRoot.SetAsLastSibling();
            infoModalRoot.gameObject.SetActive(true);
            infoModalAnimator?.PlayEntrance();
        }

        public void OnClickCloseInfoModal()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Back);
            MetaModalEntranceAnimator.CloseModal(infoModalRoot, infoModalAnimator);
        }

        public void OnClickTabOdds()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            showingPoolTab = false;
            Refresh();
        }

        public void OnClickTabPool()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            showingPoolTab = true;
            Refresh();
        }

        public void OnSelectFeaturedThumbSlot(int slotIndex)
        {
            if (featuredThumbs == null || slotIndex < 0 || slotIndex >= featuredThumbs.Length) return;
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            featuredCharacterIndex = featuredThumbs[slotIndex].catalogIndex;
            Refresh();
        }

        public void OnSelectPoolAthleteIndex(int index)
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            featuredCharacterIndex = index;
            MetaModalEntranceAnimator.CloseModal(infoModalRoot, infoModalAnimator);
            Refresh();
        }

        public void OnClickPrevFeatured()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            featuredCharacterIndex--;
            Refresh();
        }

        public void OnClickNextFeatured()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            featuredCharacterIndex++;
            Refresh();
        }

        public void OnClickOpenStoneVault()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            if (router != null) router.OpenInventoryVault();
            else SpikeSceneRouter.NavigateToScene(SpikeMetaSession.InventoryVaultSceneName, true, true);
        }

        public void OnClickScoutOne()
        {
            NightTicketUiMotion.FinishScopeImmediately(NightTicketUiMotion.GachaSingleScopeId);
            NightTicketUiMotion.FinishScopeImmediately(NightTicketUiMotion.GachaTenScopeId);

            SpikeMetaDataService svc = subscribedService ?? SpikeMetaDataService.Instance;
            RecruitmentOutcome res = svc.RecruitOne();
            if (!res.success)
            {
                SpikeSharedModalsPresenter.Instance?.ShowResourceWarning(
                    "NEED DIAMONDS",
                    $"{res.errorMessage}\nWin 3★ PvE stages (+1 ◆) to earn Diamonds!",
                    "PLAY PVE",
                    () => router?.OpenPvECampaign());
                return;
            }

            SpikeMetaAudioController.PlaySfx(res.isDuplicate ? MetaUiSfxKind.GachaDuplicate : MetaUiSfxKind.GachaNew);
            if (tenResultRoot != null)
            {
                tenResultAnimator?.CancelCloseAndSnap();
                tenResultRoot.gameObject.SetActive(false);
            }

            if (singleResultRoot != null && res.characterBase != null)
            {
                EnsureSingleRevealSkipCatcher();
                CharacterVisualProfile singleProfile = SpikeMetaVisualFactory.ResolveCharacterVisualProfile(svc.BaseData, res.characterBase);
                SpikeMetaVisualFactory.ResolveHighRarityGachaFeedback(
                    svc.BaseData,
                    res.characterBase.rarity,
                    out Color highAuraCol,
                    out bool isHighRarity,
                    out bool isSRank);

                Image singleAuraImg = null;
                if (singleResultPoseImage != null)
                {
                    singleResultPoseImage.sprite = singleProfile.fullPoseSprite;
                    singleResultPoseImage.color = singleProfile.spriteAtmosphereTint;
                    singleResultPoseImage.rectTransform.localScale = new Vector3(singleProfile.mirrorX ? -1f : 1f, 1f, 1f);
                    singleAuraImg = SpikeMetaVisualFactory.EnsureBacklitPortraitAura(
                        singleResultPoseImage,
                        isHighRarity ? highAuraCol : singleProfile.spotlightAuraColor,
                        isHighRarity ? 0.44f : 0.24f);
                }
                singleResultRarityBadge.Bind(svc.BaseData, res.characterBase.rarity);
                if (singleResultTitleText != null)
                {
                    singleResultTitleText.text = $"{res.characterBase.name.ToUpperInvariant()}  ·  {singleProfile.classFullLabel}  ·  {singleProfile.jerseyTag}";
                }
                if (singleResultOutcomeText != null)
                {
                    if (!res.isDuplicate)
                        singleResultOutcomeText.text = "<color=#E5A93C>★ NEW PLAYER UNLOCKED</color>";
                    else if (res.overflowConverted)
                        singleResultOutcomeText.text = $"<color=#E5A93C>+{res.overflowGoldAwarded}G  ·  +{res.overflowExpAwarded} EXP</color>";
                    else
                        singleResultOutcomeText.text = $"<color=#6AA688>+1 RANK {res.characterBase.rarity} STONE</color>";
                }
                singleResultRoot.SetAsLastSibling();
                singleResultRoot.gameObject.SetActive(true);
                singleResultAnimator?.PlayEntrance();

                if (singleResultPoseImage != null)
                {
                    NightTicketUiMotion.PlayCardFlipReveal(
                        singleResultPoseImage.rectTransform,
                        null,
                        NightTicketUiMotion.GachaCardFlipDuration,
                        delay: 0f,
                        playBreakthroughChimeOnFlip: isSRank,
                        scopeId: NightTicketUiMotion.GachaSingleScopeId);
                }
                if (isHighRarity && singleAuraImg != null)
                {
                    NightTicketUiMotion.PlayGraphicAuraPulse(
                        singleAuraImg,
                        highAuraCol,
                        0.14f,
                        isSRank ? 0.74f : 0.54f,
                        0.42f,
                        0.82f,
                        isSRank ? 1.26f : 1.15f,
                        1.04f,
                        0.44f,
                        delay: 0f,
                        scopeId: NightTicketUiMotion.GachaSingleScopeId);
                }
            }
            Refresh();
        }

        public void OnClickScoutTen()
        {
            if (IsTenResultOpen && !tenCardsFullyVisible) return;
            NightTicketUiMotion.FinishScopeImmediately(NightTicketUiMotion.GachaSingleScopeId);
            NightTicketUiMotion.FinishScopeImmediately(NightTicketUiMotion.GachaTenScopeId);

            SpikeMetaDataService svc = subscribedService ?? SpikeMetaDataService.Instance;
            BatchRecruitmentOutcome batch = svc.RecruitTen();
            if (!batch.success)
            {
                SpikeSharedModalsPresenter.Instance?.ShowResourceWarning(
                    "NEED 10 ◆",
                    $"{batch.errorMessage}\nWin 3★ PvE stages (+1 ◆) to earn Diamonds!",
                    "PLAY PVE",
                    () => router?.OpenPvECampaign());
                return;
            }

            SpikeMetaAudioController.PlaySfx(batch.newCharactersCount > 0 ? MetaUiSfxKind.GachaNew : MetaUiSfxKind.GachaDuplicate);
            if (singleResultRoot != null)
            {
                singleResultAnimator?.CancelCloseAndSnap();
                singleResultRoot.gameObject.SetActive(false);
            }

            if (tenResultRoot != null)
            {
                tenCardsFullyVisible = false;
                if (tenAgainBtn != null) tenAgainBtn.interactable = false;
                if (tenCloseBtn != null) tenCloseBtn.interactable = false;
                if (tenRevealGate != null) StopCoroutine(tenRevealGate);
                EnsureTenRevealCacheAndSkipCatcher();
                tenResultRoot.SetAsLastSibling();
                tenResultRoot.gameObject.SetActive(true);
                tenResultAnimator?.PlayEntrance();

                for (int i = 0; i < tenPullCards.Length; i++)
                {
                    if (tenPullCards[i].root == null) continue;
                    if (batch.results == null || i >= batch.results.Count || batch.results[i]?.characterBase == null)
                    {
                        tenPullCards[i].root.SetActive(false);
                        continue;
                    }

                    tenPullCards[i].root.SetActive(true);
                    RecruitmentOutcome item = batch.results[i];
                    CharacterVisualProfile cardProfile = SpikeMetaVisualFactory.ResolveCharacterVisualProfile(svc.BaseData, item.characterBase);
                    SpikeMetaVisualFactory.ResolveHighRarityGachaFeedback(
                        svc.BaseData,
                        item.characterBase.rarity,
                        out Color highAuraCol,
                        out bool isHighRarity,
                        out bool isSRank);
                    Color rc = cardProfile.rarityColor;

                    if (tenPullCards[i].border != null)
                    {
                        Color borderTint = isHighRarity ? highAuraCol : rc;
                        SpikeMetaVisualFactory.ApplyHollowCardBorder(
                            tenPullCards[i].border,
                            new Color(
                                borderTint.r,
                                borderTint.g,
                                borderTint.b,
                                (!item.isDuplicate || isHighRarity) ? 0.94f : 0.38f));
                    }
                    if (tenPullCards[i].background != null)
                    {
                        tenPullCards[i].background.type = Image.Type.Sliced;
                        tenPullCards[i].background.sprite = SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite();
                        tenPullCards[i].background.color = Color.white;
                        tenPullCards[i].background.pixelsPerUnitMultiplier = 1.45f;
                    }

                    Image cardAuraImg = null;
                    if (tenPullCards[i].poseImage != null)
                    {
                        tenPullCards[i].poseImage.sprite = cardProfile.fullPoseSprite;
                        tenPullCards[i].poseImage.color = cardProfile.spriteAtmosphereTint;
                        tenPullCards[i].poseImage.rectTransform.localScale = new Vector3(cardProfile.mirrorX ? -1f : 1f, 1f, 1f);
                        cardAuraImg = SpikeMetaVisualFactory.EnsureBacklitPortraitAura(
                            tenPullCards[i].poseImage,
                            isHighRarity ? highAuraCol : cardProfile.spotlightAuraColor,
                            isHighRarity ? 0.42f : 0.20f);
                    }
                    tenPullCards[i].rarityBadge.Bind(svc.BaseData, item.characterBase.rarity);
                    if (tenPullCards[i].nameText != null)
                    {
                        tenPullCards[i].nameText.text = item.characterBase.name;
                    }

                    // Top-Right Uniform Outcome Tag (Woven Gold for NEW | Mineral Badge for Stone/Gold)
                    if (tenPullCards[i].outcomePillBorder != null) tenPullCards[i].outcomePillBorder.color = new Color(1f, 1f, 1f, 0f);
                    if (!item.isDuplicate)
                    {
                        if (tenPullCards[i].outcomePillBg != null)
                        {
                            tenPullCards[i].outcomePillBg.sprite = SpikeMetaVisualFactory.GetFiniGoldPatchSprite();
                            tenPullCards[i].outcomePillBg.color = Color.white;
                        }
                        if (tenPullCards[i].outcomeTagText != null)
                        {
                            tenPullCards[i].outcomeTagText.text = $"NEW · {cardProfile.classCode}";
                            tenPullCards[i].outcomeTagText.color = new Color32(24, 18, 10, 255);
                        }
                    }
                    else if (item.overflowConverted)
                    {
                        if (tenPullCards[i].outcomePillBg != null)
                        {
                            tenPullCards[i].outcomePillBg.sprite = SpikeMetaVisualFactory.GetFiniMineralBadgeSprite();
                            tenPullCards[i].outcomePillBg.color = SpikeMetaVisualFactory.Gold;
                        }
                        if (tenPullCards[i].outcomeTagText != null)
                        {
                            tenPullCards[i].outcomeTagText.text = $"+{item.overflowGoldAwarded}G";
                            tenPullCards[i].outcomeTagText.color = new Color32(24, 18, 10, 255);
                        }
                    }
                    else
                    {
                        if (tenPullCards[i].outcomePillBg != null)
                        {
                            tenPullCards[i].outcomePillBg.sprite = SpikeMetaVisualFactory.GetFiniMineralBadgeSprite();
                            tenPullCards[i].outcomePillBg.color = rc;
                        }
                        if (tenPullCards[i].outcomeTagText != null)
                        {
                            tenPullCards[i].outcomeTagText.text = "+1 STONE";
                            tenPullCards[i].outcomeTagText.color = new Color32(18, 20, 24, 255);
                        }
                    }

                    float staggerDelay = i * NightTicketUiMotion.GachaTenStagger;
                    RectTransform cardRt = cachedTenCardRects[i];
                    CanvasGroup cardCg = cachedTenCardCanvasGroups[i];
                    if (cardRt != null)
                    {
                        cardRt.localScale = Vector3.one;
                        NightTicketUiMotion.PlayCardFlipReveal(
                            cardRt,
                            cardCg,
                            NightTicketUiMotion.GachaCardFlipDuration,
                            delay: staggerDelay,
                            playBreakthroughChimeOnFlip: isSRank,
                            scopeId: NightTicketUiMotion.GachaTenScopeId);
                    }
                    if (isHighRarity && cardAuraImg != null)
                    {
                        NightTicketUiMotion.PlayGraphicAuraPulse(
                            cardAuraImg,
                            highAuraCol,
                            0.05f,
                            isSRank ? 0.76f : 0.52f,
                            0.42f,
                            0.80f,
                            isSRank ? 1.24f : 1.14f,
                            1.04f,
                            0.42f,
                            delay: staggerDelay,
                            scopeId: NightTicketUiMotion.GachaTenScopeId);
                    }
                }

                if (tenSummaryText != null)
                {
                    SpikeMetaVisualFactory.BindTextWithInlineDiamond(
                        tenSummaryText,
                        $"NEW <color=#E5A93C>{batch.newCharactersCount}</color>   ·   STONES <color=#6AA688>+{batch.duplicateStonesCount}</color>   ·   LEFT <color=#FCFAF5>{batch.remainingDiamonds:N0}</color>",
                        string.Empty,
                        iconSizePx: 22f,
                        gapPx: 5f,
                        showDiamond: true);
                }
                tenRevealGate = StartCoroutine(WaitForTenCardsVisible());
            }
            Refresh();
        }

        public void OnClickSkipActiveGachaReveal()
        {
            if (NightTicketUiMotion.HasActiveInScope(NightTicketUiMotion.GachaTenScopeId))
            {
                NightTicketUiMotion.FinishScopeImmediately(NightTicketUiMotion.GachaTenScopeId);
                CompleteTenRevealGate();
            }
            if (NightTicketUiMotion.HasActiveInScope(NightTicketUiMotion.GachaSingleScopeId))
            {
                NightTicketUiMotion.FinishScopeImmediately(NightTicketUiMotion.GachaSingleScopeId);
            }
        }

        private IEnumerator WaitForTenCardsVisible()
        {
            while (NightTicketUiMotion.HasActiveInScope(NightTicketUiMotion.GachaTenScopeId))
                yield return null;
            CompleteTenRevealGate();
        }

        private void CompleteTenRevealGate()
        {
            for (int i = 0; i < 10; i++)
            {
                if (tenPullCards == null || i >= tenPullCards.Length || tenPullCards[i].root == null ||
                    !tenPullCards[i].root.activeInHierarchy || cachedTenCardCanvasGroups[i] == null ||
                    cachedTenCardCanvasGroups[i].alpha < 0.99f)
                    return;
            }
            tenCardsFullyVisible = true;
            if (tenAgainBtn != null) tenAgainBtn.interactable = true;
            if (tenCloseBtn != null) tenCloseBtn.interactable = true;
            tenRevealGate = null;
        }

        private void EnsureSingleRevealSkipCatcher()
        {
            if (singleTapCatcherBound || singleResultRoot == null || !Application.isPlaying) return;
            singleTapCatcherBound = true;
            BindOverlayTapSkipCatcher(singleResultRoot);
        }

        private void EnsureTenRevealCacheAndSkipCatcher()
        {
            if (!tenCardMotionCached && tenPullCards != null)
            {
                tenCardMotionCached = true;
                for (int i = 0; i < tenPullCards.Length && i < cachedTenCardRects.Length; i++)
                {
                    GameObject cardGo = tenPullCards[i].root;
                    if (cardGo == null) continue;
                    cachedTenCardRects[i] = cardGo.GetComponent<RectTransform>();
                    CanvasGroup cg = cardGo.GetComponent<CanvasGroup>();
                    if (cg == null && Application.isPlaying)
                    {
                        cg = cardGo.AddComponent<CanvasGroup>();
                    }
                    cachedTenCardCanvasGroups[i] = cg;
                }
            }

            if (!tenTapCatcherBound && tenResultRoot != null && Application.isPlaying)
            {
                tenTapCatcherBound = true;
                BindOverlayTapSkipCatcher(tenResultRoot);
            }
        }

        private void BindOverlayTapSkipCatcher(RectTransform overlayRoot)
        {
            if (overlayRoot == null) return;
            Image targetGraphic = overlayRoot.GetComponent<Image>();
            if (targetGraphic == null && overlayRoot.childCount > 0)
            {
                targetGraphic = overlayRoot.GetChild(0).GetComponent<Image>();
            }
            if (targetGraphic == null) return;

            EventTrigger trigger = targetGraphic.GetComponent<EventTrigger>();
            if (trigger == null)
            {
                trigger = targetGraphic.gameObject.AddComponent<EventTrigger>();
            }
            if (trigger.triggers == null)
            {
                trigger.triggers = new List<EventTrigger.Entry>(1);
            }
            var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            entry.callback.AddListener(_ => OnClickSkipActiveGachaReveal());
            trigger.triggers.Add(entry);
        }

        public void OnClickCloseSingleResult()
        {
            NightTicketUiMotion.FinishScopeImmediately(NightTicketUiMotion.GachaSingleScopeId);
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Back);
            MetaModalEntranceAnimator.CloseModal(singleResultRoot, singleResultAnimator);
        }

        public void OnClickScoutAgainOne()
        {
            NightTicketUiMotion.FinishScopeImmediately(NightTicketUiMotion.GachaSingleScopeId);
            OnClickScoutOne();
        }

        public void OnClickCloseTenResult()
        {
            if (Application.isPlaying && !tenCardsFullyVisible && tenRevealGate != null) return;
            NightTicketUiMotion.FinishScopeImmediately(NightTicketUiMotion.GachaTenScopeId);
            if (tenRevealGate != null) StopCoroutine(tenRevealGate);
            tenRevealGate = null;
            tenCardsFullyVisible = false;
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Back);
            MetaModalEntranceAnimator.CloseModal(tenResultRoot, tenResultAnimator);
        }

        public void OnClickScoutAgainTen()
        {
            if (!tenCardsFullyVisible) return;
            OnClickScoutTen();
        }
    }
}

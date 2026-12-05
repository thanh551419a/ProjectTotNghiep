using System;
using System.Collections.Generic;
using Spike.Meta;
using UnityEngine;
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
    public sealed class ShopScoutingScenePresenter : MonoBehaviour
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
        }

        private void OnEnable()
        {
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
            if (subscribedService != null)
            {
                subscribedService.OnPlayerDataChanged -= Refresh;
                subscribedService = null;
            }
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

                    if (featuredThumbs[t].poseThumb != null)
                    {
                        featuredThumbs[t].poseThumb.sprite = SpikeMetaVisualFactory.GetFiniFeaturedBustSprite();
                        featuredThumbs[t].poseThumb.color = Color.white;
                    }
                    featuredThumbs[t].rarityBadge.Bind(svc.BaseData, tb.rarity);
                    if (featuredThumbs[t].nameText != null) featuredThumbs[t].nameText.text = tb.name;
                    if (featuredThumbs[t].border != null)
                    {
                        featuredThumbs[t].border.color = new Color(1f, 1f, 1f, 0f);
                    }
                    if (featuredThumbs[t].background != null)
                    {
                        featuredThumbs[t].background.type = Image.Type.Sliced;
                        featuredThumbs[t].background.sprite = isSel
                            ? SpikeMetaVisualFactory.GetFiniSelectedAmberCardSprite()
                            : SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite();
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

                if (featuredRig.characterImage != null)
                {
                    bool isHeroPose = string.IsNullOrWhiteSpace(feat.spritePose) ||
                                      feat.spritePose.IndexOf("idle", StringComparison.OrdinalIgnoreCase) >= 0;
                    featuredRig.characterImage.sprite = isHeroPose
                        ? SpikeMetaVisualFactory.GetFiniHeroSpotlightSprite()
                        : SpikeMetaVisualFactory.GetCharacterPoseSprite(feat.spritePose);
                    featuredRig.characterImage.color = Color.white;
                    featuredRig.characterImage.rectTransform.localScale = Vector3.one;
                }
                if (featuredRig.watermarkText != null) featuredRig.watermarkText.gameObject.SetActive(false);
                if (featuredRig.skylightBeam != null) featuredRig.skylightBeam.gameObject.SetActive(false);
                if (featuredRig.floorTapeLine != null) featuredRig.floorTapeLine.gameObject.SetActive(false);
                if (featuredRig.groundShadow != null) featuredRig.groundShadow.gameObject.SetActive(false);
                if (featuredRig.radialHalo != null) featuredRig.radialHalo.color = new Color(0.95f, 0.78f, 0.42f, 0.16f);

                featuredRarityBadge.Bind(svc.BaseData, feat.rarity);
                if (featuredNameText != null)
                {
                    featuredNameText.text = $"{feat.name.ToUpperInvariant()}  <color=#E5A93C>#{feat.jerseyNumber:00}</color>";
                }
                if (featuredStatusText != null)
                {
                    string statusPill = featOwned != null
                        ? $"<color=#6AA688>OWNED (+{featOwned.breakthroughTier})</color>"
                        : "<color=#E5A93C>NEW</color>";
                    featuredStatusText.text = $"{feat.DisplayClassCode}  ·  {feat.HeightCm} CM  ·  {statusPill}";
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
            if (scoutOneLabel != null) scoutOneLabel.text = $"×1   {cost1} ◆";
            if (scoutTenLabel != null) scoutTenLabel.text = $"×10   {cost10} ◆";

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
                    poolCards[i].statusText.text = $"{cb.DisplayClassCode} · {(owned ? "OWNED" : "NEW")}";
                    poolCards[i].statusText.color = owned ? SpikeMetaVisualFactory.Emerald : SpikeMetaVisualFactory.Gold;
                }
                if (poolCards[i].background != null)
                {
                    poolCards[i].background.type = Image.Type.Sliced;
                    poolCards[i].background.sprite = sel
                        ? SpikeMetaVisualFactory.GetFiniSelectedAmberCardSprite()
                        : SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite();
                    poolCards[i].background.color = Color.white;
                    poolCards[i].background.pixelsPerUnitMultiplier = 1.65f;
                }
                if (poolCards[i].border != null)
                {
                    poolCards[i].border.color = new Color(1f, 1f, 1f, 0f);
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
            if (infoModalRoot != null) infoModalRoot.gameObject.SetActive(false);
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
            if (infoModalRoot != null) infoModalRoot.gameObject.SetActive(false);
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
            if (tenResultRoot != null) tenResultRoot.gameObject.SetActive(false);

            if (singleResultRoot != null && res.characterBase != null)
            {
                if (singleResultPoseImage != null)
                {
                    singleResultPoseImage.sprite = SpikeMetaVisualFactory.GetCharacterPoseSprite(res.characterBase.spritePose);
                }
                singleResultRarityBadge.Bind(svc.BaseData, res.characterBase.rarity);
                if (singleResultTitleText != null)
                {
                    singleResultTitleText.text = $"{res.characterBase.name.ToUpperInvariant()}  ·  {res.characterBase.DisplayClassCode}";
                }
                if (singleResultOutcomeText != null)
                {
                    if (!res.isDuplicate)
                        singleResultOutcomeText.text = "<color=#E5A93C>★ NEW PLAYER UNLOCKED</color>";
                    else if (res.overflowConverted)
                        singleResultOutcomeText.text = $"<color=#E5A93C>+{res.overflowGoldAwarded}G  ·  +{res.overflowExpAwarded} EXP</color>";
                    else
                        singleResultOutcomeText.text = $"<color=#6AA688>+1 [{res.materialKey}] STONE</color>";
                }
                singleResultRoot.SetAsLastSibling();
                singleResultRoot.gameObject.SetActive(true);
                singleResultAnimator?.PlayEntrance();
            }
            Refresh();
        }

        public void OnClickScoutTen()
        {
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
            if (singleResultRoot != null) singleResultRoot.gameObject.SetActive(false);

            if (tenResultRoot != null)
            {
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
                    Color rc = SpikeMetaVisualFactory.ResolveRarityColor(svc.BaseData, item.characterBase.rarity);

                    if (tenPullCards[i].border != null) tenPullCards[i].border.color = new Color(1f, 1f, 1f, 0f);
                    if (tenPullCards[i].background != null)
                    {
                        tenPullCards[i].background.type = Image.Type.Sliced;
                        tenPullCards[i].background.sprite = !item.isDuplicate
                            ? SpikeMetaVisualFactory.GetFiniSelectedAmberCardSprite()
                            : SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite();
                        tenPullCards[i].background.color = Color.white;
                        tenPullCards[i].background.pixelsPerUnitMultiplier = 1.45f;
                    }
                    if (tenPullCards[i].poseImage != null)
                    {
                        tenPullCards[i].poseImage.sprite = SpikeMetaVisualFactory.GetCharacterPoseSprite(item.characterBase.spritePose);
                        tenPullCards[i].poseImage.color = Color.white;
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
                            tenPullCards[i].outcomeTagText.text = "NEW";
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
                }

                if (tenSummaryText != null)
                {
                    tenSummaryText.text = $"NEW <color=#E5A93C>{batch.newCharactersCount}</color>   ·   STONES <color=#6AA688>+{batch.duplicateStonesCount}</color>   ·   LEFT <color=#FCFAF5>{batch.remainingDiamonds} ◆</color>";
                }

                tenResultRoot.SetAsLastSibling();
                tenResultRoot.gameObject.SetActive(true);
                tenResultAnimator?.PlayEntrance();
            }
            Refresh();
        }

        public void OnClickCloseSingleResult()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Back);
            if (singleResultRoot != null) singleResultRoot.gameObject.SetActive(false);
        }

        public void OnClickScoutAgainOne() => OnClickScoutOne();

        public void OnClickCloseTenResult()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Back);
            if (tenResultRoot != null) tenResultRoot.gameObject.SetActive(false);
        }

        public void OnClickScoutAgainTen() => OnClickScoutTen();
    }
}

using System;
using System.Collections.Generic;
using Spike.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Spike.UI.Meta
{
    // =========================================================================
    // 5B. PLAYER UPGRADE SCENE PRESENTER — v0.2.0 DEDICATED UPGRADE & BREAKTHROUGH
    //     (Assets/Scenes/PlayerUpgrade.unity)
    //     Left 48% Open Character Showcase (Rank, Name, Class WS/MB/Se, OVR, Equip)
    //     + Right 52% Stat Stepper Console (-10/+10, Pool Ring, Upgrade, Breakthrough)
    // =========================================================================
    [DisallowMultipleComponent]
    public sealed class PlayerUpgradeScenePresenter : MonoBehaviour
    {
        [Header("Scene & Stage Showcase")]
        [SerializeField] private SpikeSceneRouter router;
        [SerializeField] private Image arenaBackdropImage;
        [SerializeField] private SerializedCharacterStageRig stageRig;
        [SerializeField] private Button prevAthleteBtn;
        [SerializeField] private Button nextAthleteBtn;

        [Header("Left Identity & Equip")]
        [SerializeField] private SerializedRarityBadge bioRarityBadge;
        [SerializeField] private SerializedCircularPoolRing bioPoolRing;
        [SerializeField] private Text bioNameText;
        [SerializeField] private Text bioRoleHeightText;
        [SerializeField] private Text bioOvrBadgeText;
        [SerializeField] private Button equipBtn;
        [SerializeField] private Image equipBtnBg;
        [SerializeField] private Image equipBtnBorder;
        [SerializeField] private Text equipBtnLabel;
        [SerializeField] private Image stoneCrystalIcon;

        [Header("Right Stat Pool & +10/-10 Steppers")]
        [SerializeField] private SerializedCircularPoolRing upgradePoolRing;
        [SerializeField] private Text poolRemainingText;
        [SerializeField] private Text upgradeCostPreviewText;
        [SerializeField] private Button resetStepsBtn;
        [SerializeField] private SerializedStatBarRow[] statRows = new SerializedStatBarRow[4];
        [SerializeField] private Button commitUpgradeBtn;
        [SerializeField] private Image commitUpgradeBtnBg;
        [SerializeField] private Text commitUpgradeBtnLabel;

        [Header("Bottom Breakthrough Strip")]
        [SerializeField] private Button openStoneVaultBtn;
        [SerializeField] private Text stoneCountPillText;
        [SerializeField] private Image[] btPips = new Image[5];
        [SerializeField] private Text btTierText;
        [SerializeField] private Button breakthroughBtn;
        [SerializeField] private Image breakthroughBtnBg;
        [SerializeField] private Text breakthroughBtnLabel;

        [Header("Breakthrough Bonus Popup (Inactive by Default)")]
        [SerializeField] private RectTransform btBonusModalRoot;
        [SerializeField] private MetaModalEntranceAnimator btBonusModalAnimator;
        [SerializeField] private Text btBonusTitleText;
        [SerializeField] private Text btBonusStatsText;
        [SerializeField] private Button btBonusCloseBtn;

        private string selectedCharacterId;
        private readonly int[] pendingSteps = new int[4];
        private readonly List<CharacterBaseData> ownedCatalogList = new List<CharacterBaseData>(18);
        private SpikeMetaDataService subscribedService;

        public Button PrevAthleteBtn => prevAthleteBtn;
        public Button NextAthleteBtn => nextAthleteBtn;
        public Button EquipBtn => equipBtn;
        public SerializedStatBarRow[] StatRows => statRows;
        public Button ResetStepsBtn => resetStepsBtn;
        public Button CommitUpgradeBtn => commitUpgradeBtn;
        public Button OpenStoneVaultBtn => openStoneVaultBtn;
        public Button BreakthroughBtn => breakthroughBtn;
        public Button BtBonusCloseBtn => btBonusCloseBtn;

        public void AssignEditorReferences(
            SpikeSceneRouter sceneRouter,
            Image arenaBg,
            SerializedCharacterStageRig rig,
            Button prevBtn,
            Button nextBtn,
            SerializedRarityBadge bioRar,
            Text bioName,
            Text bioRole,
            Text bioOvr,
            Button eqBtn,
            Image eqBg,
            Image eqBorder,
            Text eqLbl,
            SerializedCircularPoolRing poolRing,
            Text poolRemTxt,
            Text costTxt,
            Button rstBtn,
            SerializedStatBarRow[] sRows,
            Button upgBtn,
            Image upgBg,
            Text upgLbl,
            Button vaultBtn,
            Text stonePillTxt,
            Image[] pips,
            Text btTierTxt,
            Button btBtn,
            Image btBg,
            Text btLbl,
            RectTransform btModalRoot,
            MetaModalEntranceAnimator btModalAnim,
            Text btMTitle,
            Text btMStats,
            Button btMClose)
        {
            router = sceneRouter;
            arenaBackdropImage = arenaBg;
            stageRig = rig;
            prevAthleteBtn = prevBtn;
            nextAthleteBtn = nextBtn;
            bioRarityBadge = bioRar;
            bioNameText = bioName;
            bioRoleHeightText = bioRole;
            bioOvrBadgeText = bioOvr;
            equipBtn = eqBtn;
            equipBtnBg = eqBg;
            equipBtnBorder = eqBorder;
            equipBtnLabel = eqLbl;
            upgradePoolRing = poolRing;
            poolRemainingText = poolRemTxt;
            upgradeCostPreviewText = costTxt;
            resetStepsBtn = rstBtn;
            statRows = sRows;
            commitUpgradeBtn = upgBtn;
            commitUpgradeBtnBg = upgBg;
            commitUpgradeBtnLabel = upgLbl;
            openStoneVaultBtn = vaultBtn;
            stoneCountPillText = stonePillTxt;
            btPips = pips;
            btTierText = btTierTxt;
            breakthroughBtn = btBtn;
            breakthroughBtnBg = btBg;
            breakthroughBtnLabel = btLbl;
            btBonusModalRoot = btModalRoot;
            btBonusModalAnimator = btModalAnim;
            btBonusTitleText = btMTitle;
            btBonusStatsText = btMStats;
            btBonusCloseBtn = btMClose;
        }

        public void AssignPoolRingAndStoneRefs(SerializedCircularPoolRing bioRing, Image crystalIcon)
        {
            bioPoolRing = bioRing;
            stoneCrystalIcon = crystalIcon;
        }

        private void OnEnable()
        {
            subscribedService = SpikeMetaDataService.Instance;
            subscribedService.EnsureInitialized();
            subscribedService.OnPlayerDataChanged -= Refresh;
            subscribedService.OnPlayerDataChanged += Refresh;

            selectedCharacterId = !string.IsNullOrEmpty(SpikeMetaSession.SelectedCharacterId)
                ? SpikeMetaSession.SelectedCharacterId
                : subscribedService.PlayerData.equippedCharacterId;
            ClearPendingSteps();
            if (btBonusModalRoot != null) btBonusModalRoot.gameObject.SetActive(false);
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

        private void ClearPendingSteps()
        {
            for (int i = 0; i < pendingSteps.Length; i++) pendingSteps[i] = 0;
        }

        private void RebuildOwnedNavigationList(SpikeMetaDataService svc)
        {
            ownedCatalogList.Clear();
            List<CharacterBaseData> catalog = svc.BaseData.characters;
            if (catalog == null) return;
            for (int i = 0; i < catalog.Count; i++)
            {
                if (catalog[i] != null && svc.IsCharacterOwned(catalog[i].id))
                {
                    ownedCatalogList.Add(catalog[i]);
                }
            }
        }

        public void Refresh()
        {
            SpikeMetaDataService svc = subscribedService ?? SpikeMetaDataService.Instance;
            if (svc?.BaseData?.characters == null || svc.BaseData.characters.Count == 0) return;

            if (arenaBackdropImage != null)
            {
                arenaBackdropImage.sprite = SpikeMetaVisualFactory.GetFiniUpgradeBackdropSprite();
                arenaBackdropImage.color = Color.white;
            }

            RebuildOwnedNavigationList(svc);
            CharacterBaseData selectedBase = svc.BaseData.GetCharacter(selectedCharacterId) ?? svc.GetEquippedBaseCharacter() ?? svc.BaseData.characters[0];
            selectedCharacterId = selectedBase.id;
            SpikeMetaSession.SelectedCharacterId = selectedCharacterId;

            OwnedCharacterData owned = svc.GetOwnedCharacter(selectedBase.id);
            bool isOwned = owned != null;
            bool isEquipped = string.Equals(svc.PlayerData.equippedCharacterId, selectedBase.id, StringComparison.Ordinal);
            Color poolRarityColor = SpikeMetaVisualFactory.ResolveAthletePoolRarityColor(selectedBase.rarity);
            Color stoneMineralColor = SpikeMetaVisualFactory.ResolveRarityColor(svc.BaseData, selectedBase.rarity);

            // 1. Left Character Showcase
            stageRig.Bind(selectedBase.spritePose, $"#{selectedBase.jerseyNumber:00}", warmLighting: isOwned, mirrorX: false);
            if (stageRig.characterImage != null)
            {
                stageRig.characterImage.color = isOwned ? Color.white : new Color(0.28f, 0.30f, 0.36f, 0.88f);
            }

            int maxPool = svc.GetMaxUpgradePointPool(selectedBase);
            int pointCap = svc.GetPerStatPointCap(selectedBase);
            int spentPts = owned != null ? owned.SpentUpgradePoints : 0;

            bioPoolRing.BindPool(spentPts, maxPool, poolRarityColor, 0);
            int lv = owned != null ? owned.level : 1;
            if (bioNameText != null) bioNameText.text = selectedBase.name;
            if (bioRoleHeightText != null)
            {
                bioRoleHeightText.text = $"{selectedBase.DisplayClassCode}  ·  #{selectedBase.jerseyNumber:00}  ·  {selectedBase.HeightCm} CM";
            }
            if (bioOvrBadgeText != null)
            {
                bioOvrBadgeText.text = string.Empty;
            }

            if (equipBtn != null) equipBtn.interactable = isOwned && !isEquipped;
            if (equipBtnBg != null)
            {
                equipBtnBg.sprite = isEquipped
                    ? SpikeMetaVisualFactory.GetFiniSelectedAmberCardSprite()
                    : SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite();
                equipBtnBg.type = Image.Type.Sliced;
                equipBtnBg.color = Color.white;
            }
            if (equipBtnBorder != null)
            {
                equipBtnBorder.color = new Color(1f, 1f, 1f, 0f);
            }
            if (equipBtnLabel != null)
            {
                equipBtnLabel.text = !isOwned ? "LOCKED" : (isEquipped ? "★  ACTIVE ON COURT" : "EQUIP TO COURT");
                equipBtnLabel.color = isEquipped ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.TextPrimary;
            }

            // 2. Right Stat Pool & +10/-10 Steppers
            UpgradePreviewResult preview = svc.PreviewUpgrade(
                selectedBase.id,
                pendingSteps[0],
                pendingSteps[1],
                pendingSteps[2],
                pendingSteps[3]);

            int pendingPts = preview.pointsSpentInPreview;
            upgradePoolRing.BindPool(spentPts, maxPool, poolRarityColor, pendingPts);

            if (poolRemainingText != null)
            {
                poolRemainingText.text = pendingPts > 0
                    ? $"POOL  <color=#F2B84B>{spentPts} (+{pendingPts})</color> <color=#9BA3B0>/ {maxPool}</color>"
                    : $"POOL  <color=#FCFAF5>{spentPts}</color> <color=#9BA3B0>/ {maxPool}</color>";
            }

            svc.GetEffectiveStatCaps(selectedBase.id, out int capAtk, out int capDef, out int capSpd, out int capJmp);
            int[] curStats =
            {
                owned != null ? owned.attack : selectedBase.baseAttack,
                owned != null ? owned.defense : selectedBase.baseDefense,
                owned != null ? owned.speed : selectedBase.baseSpeed,
                owned != null ? owned.jump : selectedBase.baseJump
            };
            int[] caps = { isOwned ? capAtk : pointCap, isOwned ? capDef : pointCap, isOwned ? capSpd : pointCap, isOwned ? capJmp : pointCap };
            bool[] canAdd = { preview.canAddAttackStep, preview.canAddDefenseStep, preview.canAddSpeedStep, preview.canAddJumpStep };

            for (int s = 0; s < 4 && s < statRows.Length; s++)
            {
                statRows[s].Bind(curStats[s], caps[s], pendingSteps[s] * SpikeMetaDataService.UpgradeStepPoints);
                if (statRows[s].minusStepBtn != null) statRows[s].minusStepBtn.interactable = isOwned && pendingSteps[s] > 0;
                if (statRows[s].plusStepBtn != null) statRows[s].plusStepBtn.interactable = isOwned && canAdd[s];
            }

            if (resetStepsBtn != null) resetStepsBtn.interactable = pendingPts > 0;
            if (upgradeCostPreviewText != null)
            {
                if (!isOwned)
                {
                    upgradeCostPreviewText.text = "<color=#8A919B>SCOUT TO UNLOCK</color>";
                }
                else if (pendingPts > 0)
                {
                    upgradeCostPreviewText.text = $"<color=#F2B84B>+{pendingPts}</color>  ·  <color=#E5A93C>{preview.goldCost:N0}G</color> + <color=#9BA3B0>{preview.upgradeExpCost:N0} EXP</color>";
                }
                else if (preview.isPoolExhausted)
                {
                    upgradeCostPreviewText.text = "<color=#F2B84B>MAX POOL REACHED</color>";
                }
                else
                {
                    UpgradeCostConfig costCfg = svc.BaseData.upgradeCostConfig ?? new UpgradeCostConfig();
                    costCfg.ComputeSingleStepCost(curStats[0], lv, out int nextG, out int nextE);
                    upgradeCostPreviewText.text = $"+10  ·  <color=#E5A93C>{nextG}G</color> + <color=#9BA3B0>{nextE} EXP</color>";
                }
            }

            bool canCommit = isOwned && pendingPts > 0 && preview.canCommit;
            if (commitUpgradeBtn != null) commitUpgradeBtn.interactable = isOwned && pendingPts > 0;
            if (commitUpgradeBtnBg != null)
            {
                commitUpgradeBtnBg.sprite = canCommit
                    ? SpikeMetaVisualFactory.GetFiniAmberButtonSprite()
                    : SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite();
                commitUpgradeBtnBg.type = Image.Type.Sliced;
                commitUpgradeBtnBg.color = canCommit
                    ? Color.white
                    : (pendingPts > 0 ? new Color(0.75f, 0.42f, 0.42f, 0.92f) : new Color(0.68f, 0.70f, 0.75f, 0.72f));
            }
            if (commitUpgradeBtnLabel != null)
            {
                commitUpgradeBtnLabel.text = pendingPts > 0
                    ? (canCommit ? $"UPGRADE (+{pendingPts})" : "NEED GOLD / EXP")
                    : (preview.isPoolExhausted ? "POOL MAXED" : "UPGRADE");
                commitUpgradeBtnLabel.color = canCommit ? new Color32(24, 18, 10, 255) : SpikeMetaVisualFactory.TextSecondary;
            }

            // 3. Bottom Breakthrough Strip
            string matKey = selectedBase.MaterialKey;
            int matCount = svc.GetMaterialCount(matKey);
            int curBt = owned != null ? owned.breakthroughTier : 0;
            int maxBt = svc.BaseData.matchRules != null ? svc.BaseData.matchRules.maxBreakthroughTier : 5;

            if (stoneCrystalIcon != null)
            {
                stoneCrystalIcon.color = stoneMineralColor;
            }
            if (stoneCountPillText != null)
            {
                stoneCountPillText.text = $"{selectedBase.DisplayClassCode} · {selectedBase.rarity}  <color=#F2B84B>×{matCount}</color> <color=#9BA3B0>/ 1 ›</color>";
            }
            if (btTierText != null)
            {
                btTierText.text = $"BT <color=#F2B84B>+{curBt}</color> / {maxBt}";
            }
            if (btPips != null)
            {
                for (int p = 0; p < btPips.Length; p++)
                {
                    if (btPips[p] == null) continue;
                    btPips[p].color = p < curBt ? SpikeMetaVisualFactory.Gold : new Color(1f, 1f, 1f, 0.14f);
                }
            }

            bool canBt = isOwned && curBt < maxBt && matCount >= 1;
            if (breakthroughBtn != null) breakthroughBtn.interactable = isOwned && curBt < maxBt;
            if (breakthroughBtnBg != null)
            {
                breakthroughBtnBg.sprite = canBt
                    ? SpikeMetaVisualFactory.GetFiniSelectedAmberCardSprite()
                    : SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite();
                breakthroughBtnBg.type = Image.Type.Sliced;
                breakthroughBtnBg.color = Color.white;
            }
            if (breakthroughBtnLabel != null)
            {
                breakthroughBtnLabel.text = curBt >= maxBt
                    ? "MAX +5"
                    : (canBt ? $"BREAKTHROUGH +{curBt + 1}" : "GET STONE ›");
                breakthroughBtnLabel.color = canBt ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.TextSecondary;
            }
        }

        // Persistent UnityEvent Methods
        public void OnClickPrevOwnedAthlete()
        {
            if (ownedCatalogList.Count <= 1) return;
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            int idx = ownedCatalogList.FindIndex(c => string.Equals(c.id, selectedCharacterId, StringComparison.Ordinal));
            int prev = idx <= 0 ? ownedCatalogList.Count - 1 : idx - 1;
            selectedCharacterId = ownedCatalogList[prev].id;
            ClearPendingSteps();
            Refresh();
        }

        public void OnClickNextOwnedAthlete()
        {
            if (ownedCatalogList.Count <= 1) return;
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            int idx = ownedCatalogList.FindIndex(c => string.Equals(c.id, selectedCharacterId, StringComparison.Ordinal));
            int next = (idx < 0 || idx + 1 >= ownedCatalogList.Count) ? 0 : idx + 1;
            selectedCharacterId = ownedCatalogList[next].id;
            ClearPendingSteps();
            Refresh();
        }

        public void OnClickPlusStatStep(int statIndex)
        {
            if (statIndex < 0 || statIndex >= 4) return;
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            pendingSteps[statIndex]++;
            Refresh();
        }

        public void OnClickMinusStatStep(int statIndex)
        {
            if (statIndex < 0 || statIndex >= 4) return;
            if (pendingSteps[statIndex] <= 0) return;
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            pendingSteps[statIndex]--;
            Refresh();
        }

        public void OnClickResetPendingSteps()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Back);
            ClearPendingSteps();
            Refresh();
        }

        public void OnClickEquipSelected()
        {
            SpikeMetaDataService svc = subscribedService ?? SpikeMetaDataService.Instance;
            if (svc.TryEquipCharacter(selectedCharacterId))
            {
                SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Primary);
                Refresh();
            }
        }

        public void OnClickCommitUpgrade()
        {
            SpikeMetaDataService svc = subscribedService ?? SpikeMetaDataService.Instance;
            if (!svc.TryCommitUpgrade(
                    selectedCharacterId,
                    pendingSteps[0],
                    pendingSteps[1],
                    pendingSteps[2],
                    pendingSteps[3],
                    out UpgradePreviewResult summary))
            {
                SpikeSharedModalsPresenter.Instance?.ShowResourceWarning(
                    "NEED GOLD / EXP",
                    $"{summary.blockReason}\nPlay PvE Campaign to earn Gold & EXP!",
                    "PLAY PVE",
                    () => router?.OpenPvECampaign());
                return;
            }

            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.UpgradeCommit);
            ClearPendingSteps();
            Refresh();
        }

        public void OnClickOpenStoneVault()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            if (router != null) router.OpenInventoryVault();
            else SpikeSceneRouter.NavigateToScene(SpikeMetaSession.InventoryVaultSceneName, true, true);
        }

        public void OnClickBreakthrough()
        {
            SpikeMetaDataService svc = subscribedService ?? SpikeMetaDataService.Instance;
            if (!svc.TryBreakthroughCharacter(selectedCharacterId, out BreakthroughResult btRes))
            {
                SpikeSharedModalsPresenter.Instance?.ShowResourceWarning(
                    "STONE NEEDED",
                    $"{btRes.errorMessage}\nFuse 3 → 1 stones in Bag or Scout duplicates!",
                    "OPEN BAG",
                    () => router?.OpenInventoryVault());
                return;
            }

            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Breakthrough);
            if (btBonusModalRoot != null)
            {
                if (btBonusTitleText != null) btBonusTitleText.text = $"BREAKTHROUGH +{btRes.newTier}!";
                if (btBonusStatsText != null)
                {
                    btBonusStatsText.text =
                        $"ATK <color=#F2B84B>+{btRes.addedAttack}</color>   ·   DEF <color=#F2B84B>+{btRes.addedDefense}</color>\n" +
                        $"SPD <color=#F2B84B>+{btRes.addedSpeed}</color>   ·   JMP <color=#F2B84B>+{btRes.addedJump}</color>";
                }
                btBonusModalRoot.SetAsLastSibling();
                btBonusModalRoot.gameObject.SetActive(true);
                btBonusModalAnimator?.PlayEntrance();
            }
            Refresh();
        }

        public void OnClickCloseBreakthroughModal()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Primary);
            if (btBonusModalRoot != null) btBonusModalRoot.gameObject.SetActive(false);
        }
    }
}

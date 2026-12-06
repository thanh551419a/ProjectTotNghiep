using System;
using System.Collections.Generic;
using System.Reflection;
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
    public sealed class PlayerUpgradeScenePresenter : MonoBehaviour, IMetaEscapeHandler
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
        private readonly int[] committedStepsBuffer = new int[4];
        private readonly float[] prevBarFillAnchors = new float[4];
        private readonly List<CharacterBaseData> ownedCatalogList = new List<CharacterBaseData>(18);
        private SpikeMetaDataService subscribedService;
        private bool statMotionTargetsCached;
        private readonly RectTransform[] cachedStatBarFillRects = new RectTransform[4];
        private readonly RectTransform[] cachedStatValueRects = new RectTransform[4];

        public Button PrevAthleteBtn => prevAthleteBtn;
        public Button NextAthleteBtn => nextAthleteBtn;
        public Button EquipBtn => equipBtn;
        public SerializedStatBarRow[] StatRows => statRows;
        public Button ResetStepsBtn => resetStepsBtn;
        public Button CommitUpgradeBtn => commitUpgradeBtn;
        public Button OpenStoneVaultBtn => openStoneVaultBtn;
        public Button BreakthroughBtn => breakthroughBtn;
        public Button BtBonusCloseBtn => btBonusCloseBtn;
        public Text StoneCountPillText => stoneCountPillText;
        public Text UpgradeCostPreviewText => upgradeCostPreviewText;
        public bool IsBreakthroughModalOpen =>
            MetaModalEntranceAnimator.IsModalLogicallyOpen(btBonusModalRoot, btBonusModalAnimator);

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
            statMotionTargetsCached = false;
        }

        public void AssignPoolRingAndStoneRefs(SerializedCircularPoolRing bioRing, Image crystalIcon)
        {
            bioPoolRing = bioRing;
            stoneCrystalIcon = crystalIcon;
        }

        private void OnEnable()
        {
            SpikeSceneRouter.RegisterEscapeHandler(this);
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
            SpikeSceneRouter.UnregisterEscapeHandler(this);
            if (subscribedService != null)
            {
                subscribedService.OnPlayerDataChanged -= Refresh;
                subscribedService = null;
            }
        }

        public bool TryHandleEscape()
        {
            if (MetaModalEntranceAnimator.IsModalLogicallyOpen(btBonusModalRoot, btBonusModalAnimator))
            {
                OnClickCloseBreakthroughModal();
                return true;
            }
            return false;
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
            CharacterVisualProfile selProfile = SpikeMetaVisualFactory.ResolveCharacterVisualProfile(svc.BaseData, selectedBase);
            SpikeMetaVisualFactory.ApplyCharacterStageRigProfile(stageRig, in selProfile, showWatermark: true, dimmedLocked: !isOwned);

            if (bioRarityBadge.background != null)
            {
                bioRarityBadge.Bind(svc.BaseData, selectedBase.rarity);
            }

            int maxPool = svc.GetMaxUpgradePointPool(selectedBase);
            int pointCap = svc.GetPerStatPointCap(selectedBase);
            int spentPts = owned != null ? owned.SpentUpgradePoints : 0;

            bioPoolRing.BindPool(spentPts, maxPool, poolRarityColor, 0);
            int lv = owned != null ? owned.level : 1;
            _ = lv;
            if (bioNameText != null) bioNameText.text = selectedBase.name;
            if (bioRoleHeightText != null)
            {
                bioRoleHeightText.text = $"{selProfile.classFullLabel}  ·  {selProfile.jerseyTag}  ·  {selectedBase.HeightCm} CM";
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
                    int bestIdx = -1;
                    int lowestStat = int.MaxValue;
                    for (int s = 0; s < 4; s++)
                    {
                        if (canAdd[s] && curStats[s] < lowestStat)
                        {
                            lowestStat = curStats[s];
                            bestIdx = s;
                        }
                    }

                    if (bestIdx < 0)
                    {
                        upgradeCostPreviewText.text = "<color=#F2B84B>ALL STATS CAPPED</color>";
                    }
                    else
                    {
                        UpgradePreviewResult nextStepProbe = svc.PreviewUpgrade(
                            selectedBase.id,
                            bestIdx == 0 ? 1 : 0,
                            bestIdx == 1 ? 1 : 0,
                            bestIdx == 2 ? 1 : 0,
                            bestIdx == 3 ? 1 : 0);
                        upgradeCostPreviewText.text = $"+10  ·  <color=#E5A93C>{nextStepProbe.goldCost:N0}G</color> + <color=#9BA3B0>{nextStepProbe.upgradeExpCost:N0} EXP</color>";
                    }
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
                stoneCountPillText.text = $"STONE · {selectedBase.rarity}  <color=#F2B84B>×{matCount}</color> <color=#9BA3B0>/ 1 ›</color>";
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
            CharacterBaseData selBase = svc.BaseData.GetCharacter(selectedCharacterId);
            OwnedCharacterData ownedBefore = svc.GetOwnedCharacter(selectedCharacterId);
            svc.GetEffectiveStatCaps(selectedCharacterId, out int capAtk, out int capDef, out int capSpd, out int capJmp);

            for (int i = 0; i < 4; i++)
            {
                committedStepsBuffer[i] = pendingSteps[i];
            }

            if (ownedBefore != null)
            {
                prevBarFillAnchors[0] = Mathf.Clamp01(ownedBefore.attack / (float)Mathf.Max(1, capAtk));
                prevBarFillAnchors[1] = Mathf.Clamp01(ownedBefore.defense / (float)Mathf.Max(1, capDef));
                prevBarFillAnchors[2] = Mathf.Clamp01(ownedBefore.speed / (float)Mathf.Max(1, capSpd));
                prevBarFillAnchors[3] = Mathf.Clamp01(ownedBefore.jump / (float)Mathf.Max(1, capJmp));
            }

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
            PlayUpgradeCommitPolish(selBase);
        }

        private void PlayUpgradeCommitPolish(CharacterBaseData selBase)
        {
            CacheStatRowMotionTargetsIfNeeded();
            for (int s = 0; s < 4 && s < statRows.Length; s++)
            {
                if (committedStepsBuffer[s] <= 0) continue;

                RectTransform fillRt = cachedStatBarFillRects[s];
                if (fillRt != null)
                {
                    float targetX = fillRt.anchorMax.x;
                    NightTicketUiMotion.TweenBarAnchorMaxX(
                        fillRt,
                        prevBarFillAnchors[s],
                        targetX,
                        NightTicketUiMotion.UpgradeBarDuration);
                }

                RectTransform valRt = cachedStatValueRects[s] != null ? cachedStatValueRects[s] : statRows[s].root;
                if (valRt != null)
                {
                    NightTicketUiMotion.PlayPulseScale(
                        valRt,
                        NightTicketUiMotion.UpgradeValuePopScale,
                        NightTicketUiMotion.UpgradeBarDuration);
                }
            }

            if (poolRemainingText != null)
            {
                NightTicketUiMotion.PlayPulseScale(
                    poolRemainingText.rectTransform,
                    NightTicketUiMotion.UpgradeValuePopScale,
                    NightTicketUiMotion.UpgradeBarDuration);
            }
            if (bioOvrBadgeText != null && !string.IsNullOrEmpty(bioOvrBadgeText.text))
            {
                NightTicketUiMotion.PlayPulseScale(
                    bioOvrBadgeText.rectTransform,
                    NightTicketUiMotion.UpgradeValuePopScale,
                    NightTicketUiMotion.UpgradeBarDuration);
            }
            if (stageRig.characterImage != null)
            {
                NightTicketUiMotion.PlayPulseScale(stageRig.characterImage.rectTransform, 1.035f, 0.20f);
            }
            _ = selBase;
        }

        private void CacheStatRowMotionTargetsIfNeeded()
        {
            if (statMotionTargetsCached || statRows == null) return;
            statMotionTargetsCached = true;

            FieldInfo[] fields = typeof(SerializedStatBarRow).GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            for (int s = 0; s < 4 && s < statRows.Length; s++)
            {
                object boxedRow = statRows[s];
                RectTransform chosenFill = null;
                RectTransform chosenValue = null;

                for (int f = 0; f < fields.Length; f++)
                {
                    string fname = fields[f].Name;
                    object val = fields[f].GetValue(boxedRow);
                    if (val is Image img && img != null)
                    {
                        if (chosenFill == null &&
                            fname.IndexOf("fill", StringComparison.OrdinalIgnoreCase) >= 0 &&
                            fname.IndexOf("preview", StringComparison.OrdinalIgnoreCase) < 0)
                        {
                            chosenFill = img.rectTransform;
                        }
                    }
                    else if (val is Text txt && txt != null)
                    {
                        if (chosenValue == null &&
                            (fname.IndexOf("val", StringComparison.OrdinalIgnoreCase) >= 0 ||
                             fname.IndexOf("num", StringComparison.OrdinalIgnoreCase) >= 0))
                        {
                            chosenValue = txt.rectTransform;
                        }
                    }
                }

                cachedStatBarFillRects[s] = chosenFill;
                cachedStatValueRects[s] = chosenValue;
            }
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

                if (btBonusTitleText != null)
                {
                    NightTicketUiMotion.PlayOvershootPop(btBonusTitleText.rectTransform, 0.74f, 1.22f, 0.28f);
                }
            }
            Refresh();

            int newPipIdx = btRes.newTier - 1;
            if (btPips != null && newPipIdx >= 0 && newPipIdx < btPips.Length && btPips[newPipIdx] != null)
            {
                NightTicketUiMotion.PlayStampScale(
                    btPips[newPipIdx].rectTransform,
                    NightTicketUiMotion.BreakthroughPipStartScale,
                    0.95f,
                    NightTicketUiMotion.BreakthroughPipDuration);
            }
            if (btTierText != null)
            {
                NightTicketUiMotion.PlayPulseScale(btTierText.rectTransform, 1.22f, 0.24f);
            }
            CharacterBaseData selBase = svc.BaseData.GetCharacter(selectedCharacterId);
            CharacterVisualProfile profile = SpikeMetaVisualFactory.ResolveCharacterVisualProfile(svc.BaseData, selBase);
            if (stageRig.radialHalo != null)
            {
                NightTicketUiMotion.PlayGraphicAuraPulse(
                    stageRig.radialHalo,
                    profile.spotlightAuraColor,
                    0.22f,
                    0.70f,
                    profile.spotlightAuraColor.a,
                    0.88f,
                    1.22f,
                    1f,
                    0.42f);
            }
            if (stageRig.characterImage != null)
            {
                NightTicketUiMotion.PlayPulseScale(stageRig.characterImage.rectTransform, 1.05f, 0.28f);
            }
        }

        public void OnClickCloseBreakthroughModal()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Primary);
            MetaModalEntranceAnimator.CloseModal(btBonusModalRoot, btBonusModalAnimator);
        }
    }
}

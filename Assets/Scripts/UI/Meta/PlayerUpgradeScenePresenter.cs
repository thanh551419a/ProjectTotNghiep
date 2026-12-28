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
        private SpikeSettingsService subscribedSettings;
        private bool statMotionTargetsCached;
        private readonly RectTransform[] cachedStatBarFillRects = new RectTransform[4];
        private readonly RectTransform[] cachedStatValueRects = new RectTransform[4];
        private RectTransform resourceRequirementBarRoot;
        private Text resourceReqTitleText;
        private Text resourceReqGoldText;
        private Text resourceReqExpText;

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
            subscribedSettings = SpikeSettingsService.Instance;
            if (subscribedSettings != null)
            {
                subscribedSettings.OnLanguageChanged -= HandleLanguageChanged;
                subscribedSettings.OnLanguageChanged += HandleLanguageChanged;
            }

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
            if (subscribedSettings != null)
            {
                subscribedSettings.OnLanguageChanged -= HandleLanguageChanged;
                subscribedSettings = null;
            }
            if (subscribedService != null)
            {
                subscribedService.OnPlayerDataChanged -= Refresh;
                subscribedService = null;
            }
        }

        private void HandleLanguageChanged(string _) => Refresh();

        private void EnsureBioHeaderRarityAndOvrWidgets()
        {
            Transform plaqueTf = bioNameText != null ? bioNameText.transform.parent : (bioPoolRing.root != null ? bioPoolRing.root.parent : null);
            if (plaqueTf == null) return;

            if (bioRarityBadge.background == null)
            {
                Transform existingBadge = plaqueTf.Find("BioRarityBadge");
                if (existingBadge != null)
                {
                    bioRarityBadge = new SerializedRarityBadge
                    {
                        background = existingBadge.GetComponent<Image>(),
                        border = existingBadge.Find("Border") != null ? existingBadge.Find("Border").GetComponent<Image>() : null,
                        label = existingBadge.GetComponentInChildren<Text>(true)
                    };
                }
                else
                {
                    var w = new RarityBadgeWidget(plaqueTf, "BioRarityBadge", new Vector2(62f, 76f), 30);
                    RectTransform bRt = w.Background.rectTransform;
                    bRt.anchorMin = new Vector2(0f, 0.5f);
                    bRt.anchorMax = new Vector2(0f, 0.5f);
                    bRt.pivot = new Vector2(0f, 0.5f);
                    bRt.anchoredPosition = new Vector2(20f, 0f);
                    bioRarityBadge = new SerializedRarityBadge
                    {
                        background = w.Background,
                        border = w.Border,
                        label = w.Label
                    };
                }
            }

            if (bioNameText != null)
            {
                RectTransform nRt = bioNameText.rectTransform;
                nRt.offsetMin = new Vector2(100f, nRt.offsetMin.y);
                nRt.offsetMax = new Vector2(-216f, nRt.offsetMax.y);
            }
            if (bioRoleHeightText != null)
            {
                RectTransform rRt = bioRoleHeightText.rectTransform;
                rRt.offsetMin = new Vector2(100f, rRt.offsetMin.y);
            }

            if (bioOvrBadgeText == null)
            {
                Transform existingOvr = plaqueTf.Find("BioOvrBadgeText");
                if (existingOvr != null)
                {
                    bioOvrBadgeText = existingOvr.GetComponent<Text>();
                }
                else
                {
                    bioOvrBadgeText = SpikeMetaVisualFactory.CreateText(
                        "BioOvrBadgeText",
                        plaqueTf,
                        "LV.01 · OVR 120",
                        23,
                        FontStyle.Bold,
                        SpikeMetaVisualFactory.TextPrimary,
                        TextAnchor.LowerRight,
                        exactSize: true);
                    RectTransform oRt = bioOvrBadgeText.rectTransform;
                    oRt.anchorMin = new Vector2(0.52f, 0.50f);
                    oRt.anchorMax = new Vector2(1f, 0.92f);
                    oRt.offsetMin = Vector2.zero;
                    oRt.offsetMax = new Vector2(-20f, 0f);
                }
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

        private void EnsureUpgradeResourceBarAndButtonLayout()
        {
            if (commitUpgradeBtnBg == null) return;
            Transform rightCardTf = commitUpgradeBtnBg.transform.parent;
            if (rightCardTf == null) return;

            // 1. Nudge BreakthroughStrip slightly lower (y: 14..102) and push Btn_CommitUpgrade down (y: 112..186)
            if (openStoneVaultBtn != null && openStoneVaultBtn.transform.parent is RectTransform btStripRt && btStripRt.parent == rightCardTf)
            {
                btStripRt.anchorMin = new Vector2(0f, 0f);
                btStripRt.anchorMax = new Vector2(1f, 0f);
                btStripRt.offsetMin = new Vector2(28f, 14f);
                btStripRt.offsetMax = new Vector2(-28f, 102f);
            }

            RectTransform upgRt = commitUpgradeBtnBg.rectTransform;
            upgRt.anchorMin = new Vector2(0f, 0f);
            upgRt.anchorMax = new Vector2(1f, 0f);
            upgRt.offsetMin = new Vector2(28f, 112f);
            upgRt.offsetMax = new Vector2(-28f, 186f);

            // Compact StatStepperArea vertical spacing slightly so 4 stat rows stay generously above the new Resource Bar
            if (statRows != null && statRows.Length > 0 && statRows[0].root != null && statRows[0].root.parent is RectTransform statsAreaRt)
            {
                statsAreaRt.anchorMin = new Vector2(0f, 0f);
                statsAreaRt.anchorMax = new Vector2(1f, 1f);
                statsAreaRt.offsetMin = new Vector2(28f, 266f);
                statsAreaRt.offsetMax = new Vector2(-28f, -142f);
                for (int i = 0; i < statRows.Length; i++)
                {
                    if (statRows[i].root == null) continue;
                    float top = -i * 78f;
                    statRows[i].root.offsetMin = new Vector2(0f, top - 64f);
                    statRows[i].root.offsetMax = new Vector2(0f, top);
                }
            }

            // 2. Build or bind dedicated UpgradeResourceRequirementBar directly above Btn_CommitUpgrade (y: 196..256)
            if (resourceRequirementBarRoot == null)
            {
                Transform existing = rightCardTf.Find("UpgradeResourceRequirementBar");
                if (existing != null)
                {
                    resourceRequirementBarRoot = existing.GetComponent<RectTransform>();
                    resourceReqTitleText = existing.Find("ReqTitle")?.GetComponent<Text>();
                    resourceReqGoldText = existing.Find("GoldValue")?.GetComponent<Text>();
                    resourceReqExpText = existing.Find("ExpValue")?.GetComponent<Text>();
                }
                else
                {
                    Image barBg = SpikeMetaVisualFactory.CreateFiniSlicedImage(
                        "UpgradeResourceRequirementBar",
                        rightCardTf,
                        SpikeMetaVisualFactory.GetFiniHudHousingSprite(),
                        Color.white,
                        ppuMultiplier: 1.45f,
                        raycastTarget: false);
                    resourceRequirementBarRoot = barBg.rectTransform;

                    resourceReqTitleText = SpikeMetaVisualFactory.CreateText(
                        "ReqTitle",
                        resourceRequirementBarRoot,
                        "TÀI NGUYÊN CẦN",
                        20,
                        FontStyle.Bold,
                        SpikeMetaVisualFactory.TextSecondary,
                        TextAnchor.MiddleLeft,
                        exactSize: true);
                    resourceReqTitleText.rectTransform.anchorMin = new Vector2(0f, 0f);
                    resourceReqTitleText.rectTransform.anchorMax = new Vector2(0.35f, 1f);
                    resourceReqTitleText.rectTransform.offsetMin = new Vector2(18f, 0f);
                    resourceReqTitleText.rectTransform.offsetMax = new Vector2(-6f, 0f);

                    Image goldIcon = SpikeMetaVisualFactory.CreateFiniTactileIcon(
                        "GoldIcon",
                        resourceRequirementBarRoot,
                        MetaIconKind.Gold,
                        new Vector2(30f, 30f),
                        Color.white);
                    goldIcon.rectTransform.anchorMin = new Vector2(0.36f, 0.5f);
                    goldIcon.rectTransform.anchorMax = new Vector2(0.36f, 0.5f);
                    goldIcon.rectTransform.pivot = new Vector2(0f, 0.5f);
                    goldIcon.rectTransform.anchoredPosition = Vector2.zero;

                    resourceReqGoldText = SpikeMetaVisualFactory.CreateText(
                        "GoldValue",
                        resourceRequirementBarRoot,
                        "0 VÀNG",
                        23,
                        FontStyle.Bold,
                        SpikeMetaVisualFactory.Gold,
                        TextAnchor.MiddleLeft,
                        exactSize: true);
                    resourceReqGoldText.supportRichText = true;
                    resourceReqGoldText.rectTransform.anchorMin = new Vector2(0.36f, 0f);
                    resourceReqGoldText.rectTransform.anchorMax = new Vector2(0.68f, 1f);
                    resourceReqGoldText.rectTransform.offsetMin = new Vector2(38f, 0f);
                    resourceReqGoldText.rectTransform.offsetMax = new Vector2(-6f, 0f);

                    Image expIcon = SpikeMetaVisualFactory.CreateFiniTactileIcon(
                        "ExpIcon",
                        resourceRequirementBarRoot,
                        MetaIconKind.Exp,
                        new Vector2(30f, 30f),
                        Color.white);
                    expIcon.rectTransform.anchorMin = new Vector2(0.69f, 0.5f);
                    expIcon.rectTransform.anchorMax = new Vector2(0.69f, 0.5f);
                    expIcon.rectTransform.pivot = new Vector2(0f, 0.5f);
                    expIcon.rectTransform.anchoredPosition = Vector2.zero;

                    resourceReqExpText = SpikeMetaVisualFactory.CreateText(
                        "ExpValue",
                        resourceRequirementBarRoot,
                        "0 EXP",
                        23,
                        FontStyle.Bold,
                        SpikeMetaVisualFactory.Emerald,
                        TextAnchor.MiddleLeft,
                        exactSize: true);
                    resourceReqExpText.supportRichText = true;
                    resourceReqExpText.rectTransform.anchorMin = new Vector2(0.69f, 0f);
                    resourceReqExpText.rectTransform.anchorMax = new Vector2(1f, 1f);
                    resourceReqExpText.rectTransform.offsetMin = new Vector2(38f, 0f);
                    resourceReqExpText.rectTransform.offsetMax = new Vector2(-14f, 0f);
                }
            }

            if (resourceRequirementBarRoot != null)
            {
                resourceRequirementBarRoot.anchorMin = new Vector2(0f, 0f);
                resourceRequirementBarRoot.anchorMax = new Vector2(1f, 0f);
                resourceRequirementBarRoot.offsetMin = new Vector2(28f, 196f);
                resourceRequirementBarRoot.offsetMax = new Vector2(-28f, 256f);
            }
        }

        private void BindUpgradeResourceRequirementBar(
            SpikeMetaDataService svc,
            in UpgradePreviewResult preview,
            bool isOwned,
            bool hasDraftChanges)
        {
            if (resourceRequirementBarRoot == null) return;
            string goldWord = SpikeLocalization.Tr("VÀNG", "GOLD");

            if (!isOwned)
            {
                if (resourceReqTitleText != null)
                {
                    resourceReqTitleText.text = SpikeLocalization.Tr("TÀI NGUYÊN CẦN", "REQUIRED");
                    resourceReqTitleText.color = SpikeMetaVisualFactory.TextMuted;
                }
                if (resourceReqGoldText != null)
                {
                    resourceReqGoldText.text = $"-- {goldWord}";
                    resourceReqGoldText.color = SpikeMetaVisualFactory.TextMuted;
                }
                if (resourceReqExpText != null)
                {
                    resourceReqExpText.text = "-- EXP";
                    resourceReqExpText.color = SpikeMetaVisualFactory.TextMuted;
                }
                return;
            }

            if (hasDraftChanges && preview.positiveUpgradeSteps > 0)
            {
                bool enoughGold = svc.PlayerData.gold >= preview.goldCost;
                bool enoughExp = svc.PlayerData.upgradeExp >= preview.upgradeExpCost;
                if (resourceReqTitleText != null)
                {
                    resourceReqTitleText.text = (!enoughGold || !enoughExp)
                        ? SpikeLocalization.Tr("THIẾU TÀI NGUYÊN", "INSUFFICIENT")
                        : SpikeLocalization.Tr("TÀI NGUYÊN CẦN", "REQUIRED");
                    resourceReqTitleText.color = (!enoughGold || !enoughExp)
                        ? new Color32(240, 106, 91, 255)
                        : SpikeMetaVisualFactory.TextPrimary;
                }
                if (resourceReqGoldText != null)
                {
                    resourceReqGoldText.text = $"{preview.goldCost:N0} {goldWord}";
                    resourceReqGoldText.color = enoughGold
                        ? SpikeMetaVisualFactory.Gold
                        : new Color32(240, 106, 91, 255);
                }
                if (resourceReqExpText != null)
                {
                    resourceReqExpText.text = $"{preview.upgradeExpCost:N0} EXP";
                    resourceReqExpText.color = enoughExp
                        ? new Color32(103, 183, 232, 255)
                        : new Color32(240, 106, 91, 255);
                }
            }
            else if (hasDraftChanges)
            {
                if (resourceReqTitleText != null)
                {
                    resourceReqTitleText.text = SpikeLocalization.Tr("GIẢM CHỈ SỐ", "DOWNGRADE");
                    resourceReqTitleText.color = SpikeMetaVisualFactory.Emerald;
                }
                if (resourceReqGoldText != null)
                {
                    resourceReqGoldText.text = $"0 {goldWord}";
                    resourceReqGoldText.color = SpikeMetaVisualFactory.Emerald;
                }
                if (resourceReqExpText != null)
                {
                    resourceReqExpText.text = "0 EXP";
                    resourceReqExpText.color = SpikeMetaVisualFactory.Emerald;
                }
            }
            else
            {
                if (resourceReqTitleText != null)
                {
                    resourceReqTitleText.text = SpikeLocalization.Tr("TÀI NGUYÊN CẦN", "REQUIRED");
                    resourceReqTitleText.color = SpikeMetaVisualFactory.TextSecondary;
                }
                if (resourceReqGoldText != null)
                {
                    resourceReqGoldText.text = $"0 {goldWord}";
                    resourceReqGoldText.color = SpikeMetaVisualFactory.TextMuted;
                }
                if (resourceReqExpText != null)
                {
                    resourceReqExpText.text = "0 EXP";
                    resourceReqExpText.color = SpikeMetaVisualFactory.TextMuted;
                }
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
            CharacterVisualProfile selProfile = SpikeMetaVisualFactory.ResolveCharacterVisualProfile(svc.BaseData, selectedBase);
            SpikeMetaVisualFactory.ApplyCharacterStageRigProfile(stageRig, in selProfile, showWatermark: true, dimmedLocked: !isOwned);

            // UI-017: Hide duplicate static bioPoolRing on left bio card so only the right interactive upgradePoolRing represents the pool,
            // and lazily populate BioHeaderPlaque with a Rarity badge + live OVR / preview delta readout!
            if (bioPoolRing.root != null && bioPoolRing.root.gameObject.activeSelf)
            {
                bioPoolRing.root.gameObject.SetActive(false);
            }
            EnsureBioHeaderRarityAndOvrWidgets();
            if (bioRarityBadge.background != null)
            {
                bioRarityBadge.Bind(svc.BaseData, selectedBase.rarity);
            }
            int lv = owned != null ? owned.level : 1;
            if (bioNameText != null) bioNameText.text = selectedBase.name;
            if (bioRoleHeightText != null)
            {
                string locRole = SpikeLocalization.LocalizeClassFullLabel(selProfile.classCode, selProfile.classFullLabel);
                bioRoleHeightText.text = $"{locRole}  |  {selProfile.jerseyTag}  |  {selectedBase.HeightCm} CM";
            }

            if (equipBtn != null) equipBtn.interactable = isOwned && !isEquipped;
            if (equipBtnBg != null)
            {
                equipBtnBg.sprite = SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite();
                equipBtnBg.type = Image.Type.Sliced;
                equipBtnBg.color = Color.white;
            }
            if (equipBtnBorder != null)
            {
                Color eqRim = SpikeMetaVisualFactory.GoldBright;
                SpikeMetaVisualFactory.ApplyHollowCardBorder(
                    equipBtnBorder,
                    isEquipped ? new Color(eqRim.r, eqRim.g, eqRim.b, 0.95f) : new Color(1f, 1f, 1f, 0.18f));
            }
            if (equipBtnLabel != null)
            {
                equipBtnLabel.text = !isOwned
                    ? SpikeLocalization.LockedLabel
                    : (isEquipped
                        ? SpikeLocalization.Tr("★  ĐANG RA SÂN", "★  ACTIVE ON COURT")
                        : SpikeLocalization.Tr("CHO RA SÂN", "EQUIP TO COURT"));
                equipBtnLabel.color = isEquipped ? SpikeMetaVisualFactory.GoldBright : SpikeMetaVisualFactory.TextPrimary;
            }

            // 2. Right Stat Pool & +10/-10 Steppers
            int maxPool = svc.GetMaxUpgradePointPool(selectedBase);
            int pointCap = svc.GetPerStatPointCap(selectedBase);
            int spentPts = owned != null ? owned.SpentUpgradePoints : 0;
            UpgradePreviewResult preview = svc.PreviewUpgrade(
                selectedBase.id,
                pendingSteps[0],
                pendingSteps[1],
                pendingSteps[2],
                pendingSteps[3]);

            int pendingPts = preview.pointsSpentInPreview;
            bool hasDraftChanges = preview.hasAnyChange;
            upgradePoolRing.BindPool(spentPts, maxPool, poolRarityColor, pendingPts);

            if (poolRemainingText != null)
            {
                string poolWord = SpikeLocalization.Tr("ĐIỂM", "POOL");
                if (pendingPts > 0)
                {
                    poolRemainingText.text = $"{poolWord}  <color=#F2B84B>{spentPts} (+{pendingPts})</color> <color=#9BA3B0>/ {maxPool}</color>";
                }
                else if (pendingPts < 0)
                {
                    poolRemainingText.text = $"{poolWord}  <color=#63D297>{spentPts} ({pendingPts})</color> <color=#9BA3B0>/ {maxPool}</color>";
                }
                else if (spentPts >= maxPool && maxPool > 0)
                {
                    poolRemainingText.text = $"{poolWord}  <color=#F0B64C>MAX</color> <color=#9BA3B0>/ {maxPool}</color>";
                }
                else
                {
                    poolRemainingText.text = $"{poolWord}  <color=#FCFAF5>{spentPts}</color> <color=#9BA3B0>/ {maxPool}</color>";
                }
            }

            svc.GetEffectiveStatCaps(selectedBase.id, out int capAtk, out int capDef, out int capSpd, out int capJmp);
            int[] baseStats =
            {
                selectedBase.baseAttack,
                selectedBase.baseDefense,
                selectedBase.baseSpeed,
                selectedBase.baseJump
            };
            int[] committedPointStats =
            {
                selectedBase.baseAttack + (owned != null ? Mathf.Max(0, owned.spentAtkPoints) : 0),
                selectedBase.baseDefense + (owned != null ? Mathf.Max(0, owned.spentDefPoints) : 0),
                selectedBase.baseSpeed + (owned != null ? Mathf.Max(0, owned.spentSpdPoints) : 0),
                selectedBase.baseJump + (owned != null ? Mathf.Max(0, owned.spentJmpPoints) : 0)
            };
            int[] btBonuses =
            {
                owned != null ? Mathf.Max(0, owned.bonusAtkFromBt) : 0,
                owned != null ? Mathf.Max(0, owned.bonusDefFromBt) : 0,
                owned != null ? Mathf.Max(0, owned.bonusSpdFromBt) : 0,
                owned != null ? Mathf.Max(0, owned.bonusJmpFromBt) : 0
            };
            int[] curStats =
            {
                owned != null ? owned.attack : selectedBase.baseAttack,
                owned != null ? owned.defense : selectedBase.baseDefense,
                owned != null ? owned.speed : selectedBase.baseSpeed,
                owned != null ? owned.jump : selectedBase.baseJump
            };
            int[] caps = { isOwned ? capAtk : pointCap, isOwned ? capDef : pointCap, isOwned ? capSpd : pointCap, isOwned ? capJmp : pointCap };
            bool[] canAdd = { preview.canAddAttackStep, preview.canAddDefenseStep, preview.canAddSpeedStep, preview.canAddJumpStep };
            bool[] canRemove = { preview.canRemoveAttackStep, preview.canRemoveDefenseStep, preview.canRemoveSpeedStep, preview.canRemoveJumpStep };
            int[] nextStepGolds = { preview.nextAtkStepGold, preview.nextDefStepGold, preview.nextSpdStepGold, preview.nextJmpStepGold };
            int[] nextStepExps = { preview.nextAtkStepExp, preview.nextDefStepExp, preview.nextSpdStepExp, preview.nextJmpStepExp };
            string[] statLabels = SpikeLocalization.IsEnglish
                ? new[] { "ATK", "DEF", "SPD", "JMP" }
                : new[] { "CÔNG", "THỦ", "TỐC", "NHẢY" };

            int curStatSum = curStats[0] + curStats[1] + curStats[2] + curStats[3];
            int curOvr = owned != null ? owned.Overall : selectedBase.BaseOverall;
            int projOvr = (curOvr == curStatSum)
                ? (curStatSum + pendingPts)
                : Mathf.RoundToInt((curStatSum + pendingPts) / 4f);
            if (bioOvrBadgeText != null)
            {
                if (!bioOvrBadgeText.gameObject.activeSelf) bioOvrBadgeText.gameObject.SetActive(true);
                bioOvrBadgeText.supportRichText = true;
                bioOvrBadgeText.resizeTextForBestFit = true;
                bioOvrBadgeText.resizeTextMinSize = 16;
                bioOvrBadgeText.resizeTextMaxSize = 24;
                string lvPrefix = SpikeLocalization.Tr("CẤP ", "LV.");
                string ovrPrefix = SpikeLocalization.Tr("TỔNG", "OVR");
                bioOvrBadgeText.text = hasDraftChanges
                    ? $"{lvPrefix}{lv:00} -> {preview.projectedLevel:00}  |  {ovrPrefix} <color=#FCFAF5>{curOvr}</color> <color=#F2B84B>-> {projOvr}</color>"
                    : $"{lvPrefix}{lv:00}  |  <color=#F0B64C>{ovrPrefix} {curOvr}</color>";
            }

            int maxBarScale = Mathf.Max(215, Mathf.Max(Mathf.Max(caps[0], caps[1]), Mathf.Max(caps[2], caps[3])));
            for (int s = 0; s < 4 && s < statRows.Length; s++)
            {
                statRows[s].BindGrowthRow(
                    statLabels[s],
                    baseStats[s],
                    committedPointStats[s],
                    btBonuses[s],
                    pointCap,
                    caps[s],
                    pendingSteps[s] * SpikeMetaDataService.UpgradeStepPoints,
                    nextStepGolds[s],
                    nextStepExps[s],
                    canAdd[s],
                    preview.isPoolExhausted,
                    isOwned,
                    maxBarScale);

                if (statRows[s].minusStepBtn != null)
                {
                    statRows[s].minusStepBtn.interactable = isOwned && (pendingSteps[s] > 0 || canRemove[s]);
                }
                if (statRows[s].plusStepBtn != null)
                {
                    statRows[s].plusStepBtn.interactable = isOwned && canAdd[s];
                }
            }

            // V3.5 Explicit JMP = 170 Boom Jump Milestone Indicator on Jump Row (statRows[3])
            if (statRows.Length > 3 && statRows[3].root != null)
            {
                int projectedJmp = curStats[3] + pendingSteps[3] * SpikeMetaDataService.UpgradeStepPoints;
                bool boomUnlocked = projectedJmp >= 170;
                Transform badgeTf = statRows[3].root.Find("BoomJump170MilestoneBadge");
                Text badgeTxt;
                if (badgeTf == null)
                {
                    badgeTxt = SpikeMetaVisualFactory.CreateText(
                        "BoomJump170MilestoneBadge",
                        statRows[3].root,
                        string.Empty,
                        14,
                        FontStyle.Bold,
                        SpikeMetaVisualFactory.GoldBright,
                        TextAnchor.MiddleLeft,
                        exactSize: true);
                    RectTransform brt = badgeTxt.rectTransform;
                    brt.anchorMin = new Vector2(0.14f, 0.56f);
                    brt.anchorMax = new Vector2(0.58f, 0.98f);
                    brt.offsetMin = Vector2.zero;
                    brt.offsetMax = Vector2.zero;
                    badgeTxt.raycastTarget = false;
                }
                else
                {
                    badgeTxt = badgeTf.GetComponent<Text>();
                }
                if (badgeTxt != null)
                {
                    badgeTxt.text = boomUnlocked
                        ? SpikeLocalization.Tr("★ MỐC 170: BOOM JUMP ĐÃ MỞ", "★ 170: BOOM JUMP ACTIVE")
                        : SpikeLocalization.Tr("MỐC 170: MỞ BOOM JUMP", "170 MILESTONE: BOOM JUMP");
                    badgeTxt.color = boomUnlocked
                        ? new Color32(84, 226, 255, 255)
                        : new Color32(240, 198, 102, 225);
                }
            }

            EnsureUpgradeResourceBarAndButtonLayout();

            if (resetStepsBtn != null)
            {
                resetStepsBtn.interactable = hasDraftChanges;
                Text rstLbl = resetStepsBtn.GetComponentInChildren<Text>(true);
                if (rstLbl != null)
                {
                    rstLbl.text = SpikeLocalization.Tr("ĐẶT LẠI", "RESET");
                    rstLbl.resizeTextForBestFit = true;
                    rstLbl.resizeTextMinSize = 15;
                    rstLbl.resizeTextMaxSize = 23;
                }
            }
            if (btBonusCloseBtn != null)
            {
                Text btCloseLbl = btBonusCloseBtn.GetComponentInChildren<Text>(true);
                if (btCloseLbl != null)
                {
                    btCloseLbl.text = SpikeLocalization.Tr("XONG", "DONE");
                }
            }
            if (upgradeCostPreviewText != null)
            {
                upgradeCostPreviewText.supportRichText = true;
                upgradeCostPreviewText.horizontalOverflow = HorizontalWrapMode.Overflow;
                upgradeCostPreviewText.verticalOverflow = VerticalWrapMode.Overflow;
                upgradeCostPreviewText.resizeTextForBestFit = false;
                upgradeCostPreviewText.fontSize = 21;

                int remPoolAfterPreview = Mathf.Max(0, maxPool - (spentPts + pendingPts));
                if (!isOwned)
                {
                    upgradeCostPreviewText.text = SpikeLocalization.Tr(
                        "<color=#8A919B>CHIÊU MỘ ĐỂ MỞ KHÓA NÂNG CẤP</color>",
                        "<color=#8A919B>SCOUT TO UNLOCK UPGRADE</color>");
                }
                else if (pendingPts > 0)
                {
                    upgradeCostPreviewText.text = SpikeLocalization.Tr(
                        $"ĐANG CHỌN <color=#F2B84B>+{pendingPts} ĐIỂM</color>  (CÒN {remPoolAfterPreview} ĐIỂM)",
                        $"SELECTED <color=#F2B84B>+{pendingPts} PTS</color>  ({remPoolAfterPreview} LEFT)");
                }
                else if (pendingPts < 0)
                {
                    int freedPts = Mathf.Abs(pendingPts);
                    upgradeCostPreviewText.text = SpikeLocalization.Tr(
                        $"<color=#63D297>HOÀN LẠI +{freedPts} ĐIỂM POOL  (MIỄN PHÍ)</color>",
                        $"<color=#63D297>REFUND +{freedPts} POOL PTS  (FREE)</color>");
                }
                else if (preview.isPoolExhausted)
                {
                    upgradeCostPreviewText.text = SpikeLocalization.Tr(
                        "<color=#F2B84B>ĐÃ ĐẦY POOL  -  BẤM (-) ĐỂ GIẢM CHỈ SỐ</color>",
                        "<color=#F2B84B>MAX POOL  -  TAP (-) TO LOWER STATS</color>");
                }
                else
                {
                    upgradeCostPreviewText.text = SpikeLocalization.Tr(
                        $"CÒN LẠI <color=#FCFAF5>{remPoolAfterPreview}</color> ĐIỂM NÂNG CẤP",
                        $"<color=#FCFAF5>{remPoolAfterPreview}</color> UPGRADE POINTS AVAILABLE");
                }
            }

            BindUpgradeResourceRequirementBar(svc, in preview, isOwned, hasDraftChanges);

            bool canCommit = isOwned && hasDraftChanges && preview.canCommit;
            if (commitUpgradeBtn != null) commitUpgradeBtn.interactable = isOwned && hasDraftChanges;
            if (commitUpgradeBtnBg != null)
            {
                commitUpgradeBtnBg.sprite = canCommit
                    ? SpikeMetaVisualFactory.GetFiniAmberButtonSprite()
                    : SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite();
                commitUpgradeBtnBg.type = Image.Type.Sliced;
                commitUpgradeBtnBg.color = canCommit
                    ? Color.white
                    : (hasDraftChanges ? new Color(0.75f, 0.42f, 0.42f, 0.92f) : new Color(0.68f, 0.70f, 0.75f, 0.72f));
            }
            if (commitUpgradeBtnLabel != null)
            {
                commitUpgradeBtnLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
                commitUpgradeBtnLabel.verticalOverflow = VerticalWrapMode.Overflow;
                commitUpgradeBtnLabel.resizeTextForBestFit = false;
                commitUpgradeBtnLabel.fontSize = 30;
                commitUpgradeBtnLabel.text = (hasDraftChanges && preview.positiveUpgradeSteps == 0)
                    ? SpikeLocalization.Tr("GIẢM CHỈ SỐ", "DOWNGRADE")
                    : SpikeLocalization.Tr("NÂNG CẤP", "UPGRADE");
                commitUpgradeBtnLabel.color = canCommit ? new Color32(24, 18, 10, 255) : SpikeMetaVisualFactory.TextSecondary;
            }

            // 3. Bottom Breakthrough Strip (Distinct Breakthrough Orange #FF7824 Identity)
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
                string stoneLbl = SpikeLocalization.Tr($"ĐÁ HẠNG {selectedBase.rarity}", $"RANK {selectedBase.rarity} STONE");
                stoneCountPillText.text = $"{stoneLbl}  <color=#FF7824>x{matCount:N0}</color> <color=#9BA3B0>/ 1</color>";
            }
            if (btTierText != null)
            {
                string btWord = SpikeLocalization.Tr("ĐỘT PHÁ", "BT");
                btTierText.text = $"{btWord} <color=#FF7824>+{curBt}</color> / {maxBt}";
            }
            if (btPips != null)
            {
                for (int p = 0; p < btPips.Length; p++)
                {
                    if (btPips[p] == null) continue;
                    btPips[p].color = p < curBt ? SerializedStatBarRow.BreakthroughOrangeColor : new Color(1f, 1f, 1f, 0.14f);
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
                    ? SpikeLocalization.Tr("TỐI ĐA +5", "MAX +5")
                    : (canBt
                        ? SpikeLocalization.Tr($"ĐỘT PHÁ +{curBt + 1}", $"BREAKTHROUGH +{curBt + 1}")
                        : SpikeLocalization.Tr("TÌM ĐÁ ›", "GET STONE ›"));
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
            SpikeMetaDataService svc = subscribedService ?? SpikeMetaDataService.Instance;
            OwnedCharacterData owned = svc?.GetOwnedCharacter(selectedCharacterId);
            if (owned == null) return;

            int stepPts = SpikeMetaDataService.UpgradeStepPoints;
            int spentOnThisStat = statIndex == 0 ? Mathf.Max(0, owned.spentAtkPoints)
                : (statIndex == 1 ? Mathf.Max(0, owned.spentDefPoints)
                : (statIndex == 2 ? Mathf.Max(0, owned.spentSpdPoints)
                : Mathf.Max(0, owned.spentJmpPoints)));

            int minAllowedStep = -(spentOnThisStat / Mathf.Max(1, stepPts));
            if (pendingSteps[statIndex] <= minAllowedStep)
            {
                return;
            }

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
                    SpikeLocalization.Tr("THIẾU VÀNG / EXP", "NEED GOLD / EXP"),
                    SpikeLocalization.Tr(
                        $"{summary.blockReason}\nChơi Chiến dịch PvE để nhận Vàng & EXP!",
                        $"{summary.blockReason}\nPlay PvE Campaign to earn Gold & EXP!"),
                    SpikeLocalization.Tr("CHƠI PVE", "PLAY PVE"),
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
                if (committedStepsBuffer[s] == 0) continue;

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
                    SpikeLocalization.Tr("CẦN ĐÁ ĐỘT PHÁ", "STONE NEEDED"),
                    SpikeLocalization.Tr(
                        $"{btRes.errorMessage}\nGhép 3 → 1 đá trong Kho Đá hoặc Chiêu mộ cầu thủ trùng!",
                        $"{btRes.errorMessage}\nFuse 3 → 1 stones in Bag or Scout duplicates!"),
                    SpikeLocalization.Tr("MỞ KHO ĐÁ", "OPEN BAG"),
                    () => router?.OpenInventoryVault());
                return;
            }

            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Breakthrough);
            if (btBonusModalRoot != null)
            {
                if (btBonusTitleText != null) btBonusTitleText.text = SpikeLocalization.Tr($"ĐỘT PHÁ +{btRes.newTier}!", $"BREAKTHROUGH +{btRes.newTier}!");
                if (btBonusStatsText != null)
                {
                    btBonusStatsText.text = SpikeLocalization.IsEnglish
                        ? $"ATK <color=#FF7824>+{btRes.addedAttack}</color>   ·   DEF <color=#FF7824>+{btRes.addedDefense}</color>\nSPD <color=#FF7824>+{btRes.addedSpeed}</color>   ·   JMP <color=#FF7824>+{btRes.addedJump}</color>"
                        : $"CÔNG <color=#FF7824>+{btRes.addedAttack}</color>   ·   THỦ <color=#FF7824>+{btRes.addedDefense}</color>\nTỐC <color=#FF7824>+{btRes.addedSpeed}</color>   ·   NHẢY <color=#FF7824>+{btRes.addedJump}</color>";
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

using System;
using System.Collections.Generic;
using Spike.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Spike.UI.Meta
{
    // =========================================================================
    // 6. INVENTORY & STONE VAULT PRESENTER — v0.2.0 3-SOCKET CRYSTAL ALCHEMY
    //    (Assets/Scenes/InventoryVault.unity)
    //    Left 3 Categorized Crystal Lanes (S..A-, B+..C+, C..D-) + Right Visual
    //    3-Socket -> 100% Ring -> 1-Orb Fusion Stage
    // =========================================================================
    [Serializable]
    public struct StoneVaultSlotRefs
    {
        public Button button;
        public Image background;
        public Image border;
        public Image crystalIcon;
        public SerializedRarityBadge rarityBadge;
        public Text keyLabel;
        public Text countLabel;
        public GameObject craftableTagObj;
    }

    [Serializable]
    public struct CompatibleAthleteRowRefs
    {
        public Button button;
        public SerializedRarityBadge rarityBadge;
        public Text nameText;
        public Text statusText;
    }

    [DisallowMultipleComponent]
    public sealed class InventoryVaultScenePresenter : MonoBehaviour
    {
        public const float FilteredOutSlotAlpha = 0.22f;
        public const string EmptyOwnedFilterMessage = "No Breakthrough Stones owned yet — scout athletes to obtain stones.";
        public const string EmptyCraftableFilterMessage = "Need at least 3 stones of the same tier (D- to A+) to fuse.";

        [Header("Core & Filters")]
        [SerializeField] private SpikeSceneRouter router;
        [SerializeField] private Image arenaBackdropImage;
        [SerializeField] private Button[] filterChipBtns = new Button[3];
        [SerializeField] private Image[] filterChipBgs = new Image[3];
        [SerializeField] private Text vaultSummaryText;

        [Header("Left Categorized Stone Lanes (13 Slots S -> D-)")]
        [SerializeField] private StoneVaultSlotRefs[] stoneSlots = new StoneVaultSlotRefs[13];

        [Header("Right Stone Inspector & Visual 3-Socket Alchemy")]
        [SerializeField] private SerializedRarityBadge inspectorRarityBadge;
        [SerializeField] private Text inspectorMaterialTitleText;
        [SerializeField] private Text inspectorOwnedCountText;
        [SerializeField] private Image[] socketCrystalIcons = new Image[3];
        [SerializeField] private Image[] socketBorders = new Image[3];
        [SerializeField] private Image dstCrystalIcon;
        [SerializeField] private Image dstOrbBorder;
        [SerializeField] private CompatibleAthleteRowRefs[] compatibleRows = new CompatibleAthleteRowRefs[4];

        [Header("Right 3 -> 1 (100%) Stone Fusion Controls")]
        [SerializeField] private SerializedRarityBadge fusionSrcBadge;
        [SerializeField] private Text fusionSrcLabel;
        [SerializeField] private SerializedRarityBadge fusionDstBadge;
        [SerializeField] private Text fusionDstLabel;
        [SerializeField] private Button fusionMinusBtn;
        [SerializeField] private Button fusionPlusBtn;
        [SerializeField] private Button fusionMaxBtn;
        [SerializeField] private Text fusionBatchCountText;
        [SerializeField] private Button executeFusionBtn;
        [SerializeField] private Image executeFusionBg;
        [SerializeField] private Text executeFusionLabel;
        [SerializeField] private Text fusionFeedbackText;

        private int filterMode; // 0 = All, 1 = Owned (>0), 2 = Craftable (>=3 & !S)
        private int selectedSlotIndex;
        private int selectedBatchCount = 1;
        private string lastFusionFeedbackMessage = string.Empty;
        private List<BreakthroughStoneSlotInfo> cachedInventory = new List<BreakthroughStoneSlotInfo>(13);
        private SpikeMetaDataService subscribedService;
        private SpikeSettingsService subscribedSettings;
        private RectTransform emptyFilterBannerRoot;
        private Text emptyFilterBannerText;

        public Button[] FilterChipBtns => filterChipBtns;
        public StoneVaultSlotRefs[] StoneSlots => stoneSlots;
        public CompatibleAthleteRowRefs[] CompatibleRows => compatibleRows;
        public Button FusionMinusBtn => fusionMinusBtn;
        public Button FusionPlusBtn => fusionPlusBtn;
        public Button FusionMaxBtn => fusionMaxBtn;
        public Button ExecuteFusionBtn => executeFusionBtn;
        public bool IsEmptyFilterBannerVisible => emptyFilterBannerRoot != null && emptyFilterBannerRoot.gameObject.activeSelf;
        public string ActiveEmptyFilterMessage =>
            IsEmptyFilterBannerVisible && emptyFilterBannerText != null ? emptyFilterBannerText.text : string.Empty;

        public void AssignEditorReferences(
            SpikeSceneRouter sceneRouter, Image arenaBg, Button[] fBtns, Image[] fBgs, Text sumTxt,
            StoneVaultSlotRefs[] slots,
            SerializedRarityBadge inspRar, Text inspTitle, Text inspCount,
            Image[] sockIcons, Image[] sockBorders, Image dstIcon, Image dstBorder,
            CompatibleAthleteRowRefs[] compRows,
            SerializedRarityBadge srcBadge, Text srcLbl, SerializedRarityBadge dstBadge, Text dstLbl,
            Button fMinus, Button fPlus, Button fMax, Text batchTxt, Button execBtn, Image execBg, Text execLbl, Text fbTxt)
        {
            router = sceneRouter;
            arenaBackdropImage = arenaBg;
            filterChipBtns = fBtns;
            filterChipBgs = fBgs;
            vaultSummaryText = sumTxt;
            stoneSlots = slots;
            inspectorRarityBadge = inspRar;
            inspectorMaterialTitleText = inspTitle;
            inspectorOwnedCountText = inspCount;
            socketCrystalIcons = sockIcons;
            socketBorders = sockBorders;
            dstCrystalIcon = dstIcon;
            dstOrbBorder = dstBorder;
            compatibleRows = compRows;
            fusionSrcBadge = srcBadge;
            fusionSrcLabel = srcLbl;
            fusionDstBadge = dstBadge;
            fusionDstLabel = dstLbl;
            fusionMinusBtn = fMinus;
            fusionPlusBtn = fPlus;
            fusionMaxBtn = fMax;
            fusionBatchCountText = batchTxt;
            executeFusionBtn = execBtn;
            executeFusionBg = execBg;
            executeFusionLabel = execLbl;
            fusionFeedbackText = fbTxt;
        }

        private void OnEnable()
        {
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
            lastFusionFeedbackMessage = string.Empty;

            cachedInventory = subscribedService.GetBreakthroughStoneInventory("WS");
            if (cachedInventory != null && cachedInventory.Count > 0)
            {
                if (!string.IsNullOrEmpty(SpikeMetaSession.SelectedMaterialKey))
                {
                    int found = cachedInventory.FindIndex(x => string.Equals(x.materialKey, SpikeMetaSession.SelectedMaterialKey, StringComparison.OrdinalIgnoreCase));
                    if (found >= 0) selectedSlotIndex = found;
                }
                else
                {
                    // UI-018: Auto-select lowest craftable (>=3, non-S) or first owned stone instead of empty S-Rank
                    int bestCraftable = -1;
                    int bestOwned = -1;
                    for (int i = cachedInventory.Count - 1; i >= 0; i--)
                    {
                        BreakthroughStoneSlotInfo slot = cachedInventory[i];
                        bool canCraft = subscribedService.CanFuseStoneTierUp(slot.materialKey, out _, out _, out int maxB, out _) && maxB > 0;
                        if (canCraft && bestCraftable < 0) bestCraftable = i;
                        if (slot.ownedCount > 0 && bestOwned < 0) bestOwned = i;
                    }
                    if (bestCraftable >= 0) selectedSlotIndex = bestCraftable;
                    else if (bestOwned >= 0) selectedSlotIndex = bestOwned;
                }
            }
            Refresh();
        }

        private void OnDisable()
        {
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

        public void Refresh()
        {
            SpikeMetaDataService svc = subscribedService ?? SpikeMetaDataService.Instance;
            if (svc == null) return;
            svc.EnsureInitialized();

            if (arenaBackdropImage != null)
            {
                arenaBackdropImage.sprite = SpikeMetaVisualFactory.GetFiniBagBackdropSprite();
                arenaBackdropImage.color = Color.white;
            }

            cachedInventory = svc.GetBreakthroughStoneInventory("WS");
            if (cachedInventory.Count == 0) return;
            EnsureStoneSlotCapacity(cachedInventory.Count);

            selectedSlotIndex = Mathf.Clamp(selectedSlotIndex, 0, cachedInventory.Count - 1);

            for (int f = 0; f < filterChipBgs.Length; f++)
            {
                if (filterChipBgs[f] != null)
                {
                    bool activeFilter = f == filterMode;
                    filterChipBgs[f].type = Image.Type.Sliced;
                    filterChipBgs[f].sprite = SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite();
                    filterChipBgs[f].color = Color.white;
                    filterChipBgs[f].pixelsPerUnitMultiplier = activeFilter ? 1.85f : 1.75f;
                    Transform lblTf = filterChipBgs[f].transform.Find("Label");
                    if (lblTf != null)
                    {
                        Text txt = lblTf.GetComponent<Text>();
                        if (txt != null)
                        {
                            if (f == 0) txt.text = SpikeLocalization.Tr($"TẤT CẢ ({cachedInventory.Count})", $"ALL ({cachedInventory.Count})");
                            else if (f == 1) txt.text = SpikeLocalization.Tr("SỞ HỮU", "OWNED");
                            else if (f == 2) txt.text = SpikeLocalization.Tr("GHÉP 3→1", "3→1 READY");
                            txt.color = activeFilter ? SpikeMetaVisualFactory.GoldBright : SpikeMetaVisualFactory.TextPrimary;
                        }
                    }
                }
            }

            int totalOwnedStones = 0;
            int craftableKinds = 0;
            int matchingFilterCount = 0;
            int firstMatchingIndex = -1;
            bool selectedMatchesFilter = false;

            for (int i = 0; i < cachedInventory.Count && i < stoneSlots.Length; i++)
            {
                BreakthroughStoneSlotInfo preInfo = cachedInventory[i];
                bool preCanCraft = svc.CanFuseStoneTierUp(preInfo.materialKey, out _, out _, out int preMaxB, out _) && preMaxB > 0;
                bool preMatches = filterMode == 0 ||
                                  (filterMode == 1 && preInfo.ownedCount > 0) ||
                                  (filterMode == 2 && preCanCraft);
                if (preMatches)
                {
                    matchingFilterCount++;
                    if (firstMatchingIndex < 0) firstMatchingIndex = i;
                    if (i == selectedSlotIndex) selectedMatchesFilter = true;
                }
            }

            if (!selectedMatchesFilter && firstMatchingIndex >= 0)
            {
                selectedSlotIndex = firstMatchingIndex;
            }

            for (int i = 0; i < stoneSlots.Length; i++)
            {
                if (stoneSlots[i].button == null) continue;
                if (i >= cachedInventory.Count)
                {
                    stoneSlots[i].button.gameObject.SetActive(false);
                    continue;
                }

                BreakthroughStoneSlotInfo info = cachedInventory[i];
                totalOwnedStones += info.ownedCount;
                bool canCraft = svc.CanFuseStoneTierUp(info.materialKey, out _, out _, out int maxB, out _) && maxB > 0;
                if (canCraft) craftableKinds++;

                bool matchesFilter = filterMode == 0 ||
                                     (filterMode == 1 && info.ownedCount > 0) ||
                                     (filterMode == 2 && canCraft);

                stoneSlots[i].button.gameObject.SetActive(true);
                stoneSlots[i].button.interactable = matchesFilter;
                CanvasGroup cg = stoneSlots[i].button.GetComponent<CanvasGroup>();
                if (cg == null)
                {
                    cg = stoneSlots[i].button.gameObject.AddComponent<CanvasGroup>();
                }
                cg.alpha = matchesFilter ? 1f : FilteredOutSlotAlpha;
                cg.interactable = matchesFilter;
                cg.blocksRaycasts = matchesFilter;

                bool isSel = matchesFilter && i == selectedSlotIndex;
                Color tierCol = SpikeMetaVisualFactory.ResolveRarityColor(svc.BaseData, info.rarity);
                if (stoneSlots[i].rarityBadge.background == null && stoneSlots[i].button != null)
                {
                    Transform rarAny = stoneSlots[i].button.transform.Find("Rarity")
                        ?? stoneSlots[i].button.transform.Find("Rar")
                        ?? stoneSlots[i].button.transform.Find("RarityBadge");
                    if (rarAny != null)
                    {
                        stoneSlots[i].rarityBadge = new SerializedRarityBadge
                        {
                            background = rarAny.GetComponent<Image>(),
                            border = rarAny.Find("Border") != null ? rarAny.Find("Border").GetComponent<Image>() : null,
                            label = rarAny.GetComponentInChildren<Text>(true)
                        };
                    }
                }
                else if (stoneSlots[i].rarityBadge.label == null && stoneSlots[i].rarityBadge.background != null)
                {
                    stoneSlots[i].rarityBadge.label = stoneSlots[i].rarityBadge.background.GetComponentInChildren<Text>(true);
                }
                if (stoneSlots[i].craftableTagObj == null && stoneSlots[i].button != null)
                {
                    Transform craftAny = stoneSlots[i].button.transform.Find("CraftableBadge") ?? stoneSlots[i].button.transform.Find("CraftTag");
                    if (craftAny != null) stoneSlots[i].craftableTagObj = craftAny.gameObject;
                }
                stoneSlots[i].rarityBadge.Bind(svc.BaseData, info.rarity);
                if (stoneSlots[i].rarityBadge.label != null)
                {
                    stoneSlots[i].rarityBadge.label.text = info.rarity;
                }

                if (stoneSlots[i].crystalIcon != null)
                {
                    stoneSlots[i].crystalIcon.sprite = SpikeMetaVisualFactory.GetFiniMineralCrystalSprite();
                    stoneSlots[i].crystalIcon.color = info.ownedCount > 0
                        ? tierCol
                        : new Color(tierCol.r * 0.45f + 0.16f, tierCol.g * 0.45f + 0.16f, tierCol.b * 0.45f + 0.18f, 0.56f);
                }
                if (stoneSlots[i].keyLabel != null) stoneSlots[i].keyLabel.text = info.rarity;
                if (stoneSlots[i].countLabel != null)
                {
                    stoneSlots[i].countLabel.text = $"×{info.ownedCount}";
                    stoneSlots[i].countLabel.color = info.ownedCount > 0 ? SpikeMetaVisualFactory.TextPrimary : SpikeMetaVisualFactory.TextMuted;
                }
                if (stoneSlots[i].craftableTagObj != null) stoneSlots[i].craftableTagObj.SetActive(canCraft);
                if (stoneSlots[i].border != null)
                {
                    Color rim = isSel ? SpikeMetaVisualFactory.GoldBright : tierCol;
                    SpikeMetaVisualFactory.ApplyHollowCardBorder(
                        stoneSlots[i].border,
                        isSel ? new Color(rim.r, rim.g, rim.b, 0.96f) : new Color(rim.r, rim.g, rim.b, info.ownedCount > 0 ? 0.34f : 0.12f));
                }
                if (stoneSlots[i].background != null)
                {
                    stoneSlots[i].background.type = Image.Type.Sliced;
                    stoneSlots[i].background.sprite = SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite();
                    stoneSlots[i].background.color = Color.white;
                    stoneSlots[i].background.pixelsPerUnitMultiplier = 1.65f;
                }
            }

            if (vaultSummaryText != null)
            {
                string stLbl = SpikeLocalization.Tr("TỔNG ĐÁ", "STONES");
                vaultSummaryText.text = $"{stLbl} <color=#FCFAF5>{totalOwnedStones}</color>";
            }

            RefreshLocalizedLaneHeaders();
            RefreshEmptyFilterStateBanner(matchingFilterCount);
            BindSelectedStoneInspector(svc, cachedInventory[selectedSlotIndex]);
        }

        private void RefreshLocalizedLaneHeaders()
        {
            Transform lanesParent = ResolveLeftLanesContainer();
            if (lanesParent == null) return;

            string topTierCode = (cachedInventory != null && cachedInventory.Count > 0 && !string.IsNullOrEmpty(cachedInventory[0].rarity))
                ? cachedInventory[0].rarity
                : "SS";

            Text[] laneTexts = lanesParent.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < laneTexts.Length; i++)
            {
                Text t = laneTexts[i];
                if (t == null || !t.gameObject.name.StartsWith("Hdr_", StringComparison.Ordinal)) continue;

                string n = t.gameObject.name;
                if (n.IndexOf("ELITE", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    t.text = SpikeLocalization.Tr($"CAO CẤP  ({topTierCode} – A-)", $"ELITE  ({topTierCode} – A-)");
                }
                else if (n.IndexOf("PRO", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    t.text = SpikeLocalization.Tr("CHUYÊN NGHIỆP  (B+ – C+)", "PRO  (B+ – C+)");
                }
                else if (n.IndexOf("CORE", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    t.text = SpikeLocalization.Tr("CƠ BẢN  (C – D-)", "CORE  (C – D-)");
                }
            }
        }

        private void EnsureStoneSlotCapacity(int neededCount)
        {
            if (stoneSlots == null || stoneSlots.Length == 0 || neededCount <= stoneSlots.Length) return;
            if (stoneSlots[0].button == null) return;

            Transform templateCell = stoneSlots[0].button.transform.parent;
            Transform lanesParent = templateCell != null ? templateCell.parent : null;
            if (templateCell == null || lanesParent == null) return;

            // Update "ALL (13)" filter chip label to "ALL (14)" if present
            if (filterChipBgs != null && filterChipBgs.Length > 0 && filterChipBgs[0] != null)
            {
                Transform lblTf = filterChipBgs[0].transform.Find("Label");
                Text lbl = lblTf != null ? lblTf.GetComponent<Text>() : null;
                if (lbl != null && lbl.text != null && lbl.text.StartsWith("ALL (", StringComparison.Ordinal))
                {
                    lbl.text = $"ALL ({neededCount})";
                }
            }

            int oldLen = stoneSlots.Length;
            var expanded = new StoneVaultSlotRefs[neededCount];
            Array.Copy(stoneSlots, expanded, oldLen);

            for (int i = oldLen; i < neededCount; i++)
            {
                GameObject cellClone = Instantiate(templateCell.gameObject, lanesParent, false);
                cellClone.name = $"StoneCell_{i:00}";
                Button cBtn = cellClone.GetComponentInChildren<Button>(true);
                Image cBg = cBtn != null ? cBtn.GetComponent<Image>() : null;
                Transform bgTf = cBg != null ? cBg.transform : cellClone.transform;
                Transform borderTf = bgTf.Find("Border");
                Transform crystalTf = bgTf.Find("CrystalIcon");
                Transform rarTf = bgTf.Find("Rar");
                Transform keyTf = bgTf.Find("Key");
                Transform cntTf = bgTf.Find("Count");
                Transform craftTf = bgTf.Find("CraftTag");

                if (cBtn != null)
                {
                    int capturedIdx = i;
                    cBtn.onClick = new Button.ButtonClickedEvent();
                    cBtn.onClick.AddListener(() => OnSelectStoneSlotIndex(capturedIdx));
                    SpikeMetaAudioController.BindButtonSfx(cBtn, MetaUiSfxKind.Tap);
                }

                expanded[i] = new StoneVaultSlotRefs
                {
                    button = cBtn,
                    background = cBg,
                    border = borderTf != null ? borderTf.GetComponent<Image>() : null,
                    crystalIcon = crystalTf != null ? crystalTf.GetComponent<Image>() : null,
                    rarityBadge = rarTf != null
                        ? new SerializedRarityBadge
                        {
                            background = rarTf.GetComponent<Image>(),
                            border = rarTf.Find("Border") != null ? rarTf.Find("Border").GetComponent<Image>() : null,
                            label = rarTf.GetComponentInChildren<Text>(true)
                        }
                        : default,
                    keyLabel = keyTf != null ? keyTf.GetComponent<Text>() : null,
                    countLabel = cntTf != null ? cntTf.GetComponent<Text>() : null,
                    craftableTagObj = craftTf != null ? craftTf.gameObject : null
                };
            }

            stoneSlots = expanded;

            // Reflow 14 slots cleanly into 3 lanes: Lane 1 (0..4: SS..A-, 5 across), Lane 2 (5..8: B+..C+, 4 across), Lane 3 (9..13: C..D-, 5 across)
            if (stoneSlots.Length == 14)
            {
                for (int i = 0; i < 14; i++)
                {
                    RectTransform cellRt = stoneSlots[i].button != null ? stoneSlots[i].button.transform.parent as RectTransform : null;
                    if (cellRt == null) continue;

                    float x0;
                    float x1;
                    float top;
                    float bot;
                    if (i < 5)
                    {
                        x0 = i / 5f;
                        x1 = (i + 1) / 5f;
                        top = -38f;
                        bot = -222f;
                    }
                    else if (i < 9)
                    {
                        int k = i - 5;
                        x0 = k / 4f;
                        x1 = (k + 1) / 4f;
                        top = -270f;
                        bot = -454f;
                    }
                    else
                    {
                        int k = i - 9;
                        x0 = k / 5f;
                        x1 = (k + 1) / 5f;
                        top = -502f;
                        bot = -686f;
                    }

                    cellRt.anchorMin = new Vector2(x0, 1f);
                    cellRt.anchorMax = new Vector2(x1, 1f);
                    cellRt.offsetMin = new Vector2(5f, bot);
                    cellRt.offsetMax = new Vector2(-5f, top);
                }
            }
        }

        private void RefreshEmptyFilterStateBanner(int matchingCount)
        {
            bool showEmpty = filterMode != 0 && matchingCount == 0;
            if (!showEmpty)
            {
                if (emptyFilterBannerRoot != null && emptyFilterBannerRoot.gameObject.activeSelf)
                {
                    emptyFilterBannerRoot.gameObject.SetActive(false);
                }
                return;
            }

            EnsureEmptyFilterBanner();
            if (emptyFilterBannerRoot == null) return;

            if (emptyFilterBannerText != null)
            {
                emptyFilterBannerText.text = filterMode == 1
                    ? SpikeLocalization.Tr("Chưa có Đá Đột Phá — hãy chiêu mộ cầu thủ để nhận đá!", EmptyOwnedFilterMessage)
                    : SpikeLocalization.Tr("Cần ít nhất 3 viên đá cùng hạng (D- đến A+) để ghép 3 → 1.", EmptyCraftableFilterMessage);
            }
            emptyFilterBannerRoot.SetAsLastSibling();
            emptyFilterBannerRoot.gameObject.SetActive(true);
        }

        private void EnsureEmptyFilterBanner()
        {
            if (emptyFilterBannerRoot != null) return;

            Transform host = ResolveLeftLanesContainer();
            if (host == null) return;

            Image card = SpikeMetaVisualFactory.CreateFramedPanel(
                "EmptyFilterStateBanner",
                host,
                SpikeMetaVisualFactory.PanelModal96,
                SpikeMetaVisualFactory.HairlineStrong,
                out Image borderImg);
            card.raycastTarget = false;
            if (borderImg != null) borderImg.raycastTarget = false;

            LayoutElement le = card.gameObject.AddComponent<LayoutElement>();
            le.ignoreLayout = true;

            emptyFilterBannerRoot = card.rectTransform;
            emptyFilterBannerRoot.anchorMin = new Vector2(0.06f, 0.36f);
            emptyFilterBannerRoot.anchorMax = new Vector2(0.94f, 0.64f);
            emptyFilterBannerRoot.pivot = new Vector2(0.5f, 0.5f);
            emptyFilterBannerRoot.offsetMin = Vector2.zero;
            emptyFilterBannerRoot.offsetMax = Vector2.zero;

            emptyFilterBannerText = SpikeMetaVisualFactory.CreateText(
                "Message",
                emptyFilterBannerRoot,
                EmptyOwnedFilterMessage,
                22,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TextPrimary,
                TextAnchor.MiddleCenter,
                exactSize: true);
            emptyFilterBannerText.raycastTarget = false;
            emptyFilterBannerText.horizontalOverflow = HorizontalWrapMode.Wrap;
            emptyFilterBannerText.verticalOverflow = VerticalWrapMode.Overflow;
            emptyFilterBannerText.rectTransform.anchorMin = Vector2.zero;
            emptyFilterBannerText.rectTransform.anchorMax = Vector2.one;
            emptyFilterBannerText.rectTransform.offsetMin = new Vector2(24f, 14f);
            emptyFilterBannerText.rectTransform.offsetMax = new Vector2(-24f, -14f);
            emptyFilterBannerRoot.gameObject.SetActive(false);
        }

        private Transform ResolveLeftLanesContainer()
        {
            Transform first = null;
            Transform last = null;
            if (stoneSlots != null)
            {
                for (int i = 0; i < stoneSlots.Length; i++)
                {
                    if (stoneSlots[i].button != null)
                    {
                        if (first == null) first = stoneSlots[i].button.transform;
                        last = stoneSlots[i].button.transform;
                    }
                }
            }

            if (first != null && last != null)
            {
                var ancestors = new HashSet<Transform>();
                Transform cur = first.parent;
                while (cur != null)
                {
                    ancestors.Add(cur);
                    cur = cur.parent;
                }
                Transform probe = last.parent;
                while (probe != null)
                {
                    if (ancestors.Contains(probe))
                    {
                        return probe;
                    }
                    probe = probe.parent;
                }
                if (first.parent != null) return first.parent;
            }
            return transform;
        }

        private void BindSelectedStoneInspector(SpikeMetaDataService svc, BreakthroughStoneSlotInfo slot)
        {
            SpikeMetaSession.SelectedMaterialKey = slot.materialKey;
            Color srcColor = SpikeMetaVisualFactory.ResolveRarityColor(svc.BaseData, slot.rarity);

            inspectorRarityBadge.Bind(svc.BaseData, slot.rarity);
            if (inspectorMaterialTitleText != null)
            {
                inspectorMaterialTitleText.text = SpikeLocalization.Tr(
                    $"ĐÁ ĐỘT PHÁ · HẠNG {slot.rarity}",
                    $"RANK {slot.rarity} BREAKTHROUGH STONE");
            }
            if (inspectorOwnedCountText != null)
            {
                inspectorOwnedCountText.text = SpikeLocalization.Tr(
                    $"SỞ HỮU <color=#FCFAF5>×{slot.ownedCount:N0}</color>",
                    $"OWNED <color=#FCFAF5>×{slot.ownedCount:N0}</color>");
            }

            // Visual 3-Socket Input Crystals
            bool hasNextTier = svc.TryGetNextStoneRarity(slot.rarity, out string nextRar);
            if (socketCrystalIcons != null)
            {
                for (int s = 0; s < socketCrystalIcons.Length; s++)
                {
                    bool filled = hasNextTier && slot.ownedCount > s;
                    if (socketCrystalIcons[s] != null)
                    {
                        socketCrystalIcons[s].sprite = SpikeMetaVisualFactory.GetFiniMineralCrystalSprite();
                        socketCrystalIcons[s].color = filled
                            ? srcColor
                            : new Color(0.55f, 0.58f, 0.64f, hasNextTier ? 0.18f : 0.08f);
                    }
                    if (socketBorders != null && s < socketBorders.Length && socketBorders[s] != null)
                    {
                        socketBorders[s].color = filled ? srcColor : new Color(1f, 1f, 1f, hasNextTier ? 0.14f : 0.06f);
                    }
                }
            }

            bool canFuse = svc.CanFuseStoneTierUp(slot.materialKey, out string dstKey, out string dstRarity, out int maxBatches, out _);
            Color dstColor = hasNextTier
                ? SpikeMetaVisualFactory.ResolveRarityColor(svc.BaseData, nextRar)
                : SpikeMetaVisualFactory.Gold;

            if (dstCrystalIcon != null)
            {
                dstCrystalIcon.sprite = SpikeMetaVisualFactory.GetFiniMineralCrystalSprite();
                dstCrystalIcon.color = !hasNextTier
                    ? srcColor
                    : (canFuse ? dstColor : new Color(dstColor.r, dstColor.g, dstColor.b, 0.36f));
            }
            if (dstOrbBorder != null)
            {
                dstOrbBorder.color = (canFuse || !hasNextTier) ? SpikeMetaVisualFactory.Gold : new Color(dstColor.r, dstColor.g, dstColor.b, 0.35f);
            }

            fusionSrcBadge.Bind(svc.BaseData, slot.rarity);
            if (fusionSrcLabel != null)
            {
                fusionSrcLabel.text = hasNextTier
                    ? $"3× {slot.rarity}"
                    : SpikeLocalization.Tr("HẠNG S", "TIER S");
            }

            if (hasNextTier)
            {
                fusionDstBadge.Bind(svc.BaseData, nextRar);
                if (fusionDstLabel != null) fusionDstLabel.text = $"1× {nextRar}";
            }
            else
            {
                fusionDstBadge.Bind(svc.BaseData, "S");
                if (fusionDstLabel != null) fusionDstLabel.text = SpikeLocalization.Tr("TỐI ĐA", "MAX");
            }

            selectedBatchCount = canFuse ? Mathf.Clamp(selectedBatchCount, 1, Mathf.Max(1, maxBatches)) : 1;
            int consumeTotal = selectedBatchCount * SpikeMetaDataService.StoneFusionCostPerUnit;

            if (fusionBatchCountText != null)
            {
                if (!hasNextTier)
                {
                    fusionBatchCountText.text = SpikeLocalization.Tr("ĐẠT CẤP CAO NHẤT", "HIGHEST TIER (MAX)");
                }
                else
                {
                    fusionBatchCountText.text = canFuse
                        ? $"×{selectedBatchCount}  (-{consumeTotal} → +{selectedBatchCount})"
                        : "3 → 1  (100%)";
                }
            }

            if (fusionMinusBtn != null) fusionMinusBtn.interactable = canFuse && selectedBatchCount > 1;
            if (fusionPlusBtn != null) fusionPlusBtn.interactable = canFuse && selectedBatchCount < maxBatches;
            if (fusionMaxBtn != null)
            {
                fusionMaxBtn.interactable = canFuse && maxBatches > 1;
                Text maxLbl = fusionMaxBtn.GetComponentInChildren<Text>(true);
                if (maxLbl != null)
                {
                    maxLbl.text = SpikeLocalization.Tr("TỐI ĐA", "MAX");
                    maxLbl.resizeTextForBestFit = true;
                    maxLbl.resizeTextMinSize = 14;
                    maxLbl.resizeTextMaxSize = 22;
                }
            }

            if (executeFusionBtn != null) executeFusionBtn.interactable = canFuse;
            if (executeFusionBg != null)
            {
                executeFusionBg.sprite = canFuse
                    ? SpikeMetaVisualFactory.GetFiniAmberButtonSprite()
                    : SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite();
                executeFusionBg.color = canFuse ? Color.white : new Color(0.66f, 0.68f, 0.72f, 0.88f);
            }
            if (executeFusionLabel != null)
            {
                executeFusionLabel.text = !hasNextTier
                    ? SpikeLocalization.Tr("ĐÁ HẠNG S TỐI ĐA", "MAX S TIER")
                    : (canFuse
                        ? SpikeLocalization.Tr($"GHÉP {consumeTotal} → {selectedBatchCount} [{dstRarity ?? nextRar}]", $"FUSE {consumeTotal} → {selectedBatchCount} [{dstRarity ?? nextRar}]")
                        : SpikeLocalization.Tr($"CẦN 3 VIÊN ({slot.ownedCount}/3)", $"NEED 3 ({slot.ownedCount}/3)"));
                executeFusionLabel.color = canFuse ? new Color32(24, 18, 10, 255) : SpikeMetaVisualFactory.TextSecondary;
            }

            if (fusionFeedbackText != null)
            {
                fusionFeedbackText.text = !string.IsNullOrEmpty(lastFusionFeedbackMessage)
                    ? lastFusionFeedbackMessage
                    : string.Empty;
            }

            // Compatible Athletes Quick-Jump Cards (-> PlayerUpgrade)
            for (int r = 0; r < compatibleRows.Length; r++)
            {
                if (compatibleRows[r].button == null) continue;
                if (slot.compatibleCharacters == null || r >= slot.compatibleCharacters.Count)
                {
                    compatibleRows[r].button.gameObject.SetActive(false);
                    continue;
                }
                compatibleRows[r].button.gameObject.SetActive(true);
                CharacterBaseData ch = slot.compatibleCharacters[r];
                OwnedCharacterData chOwned = svc.GetOwnedCharacter(ch.id);
                compatibleRows[r].rarityBadge.Bind(svc.BaseData, ch.rarity);
                if (compatibleRows[r].nameText != null) compatibleRows[r].nameText.text = ch.name;
                if (compatibleRows[r].statusText != null)
                {
                    compatibleRows[r].statusText.text = chOwned != null
                        ? SpikeLocalization.Tr($"<color=#E5A93C>ĐP +{chOwned.breakthroughTier} ›</color>", $"<color=#E5A93C>BT +{chOwned.breakthroughTier} ›</color>")
                        : $"<color=#8A919B>{SpikeLocalization.LockedLabel}</color>";
                }
            }
        }

        // Persistent UnityEvent Methods
        public void OnSelectFilterMode(int mode)
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            filterMode = Mathf.Clamp(mode, 0, 2);
            Refresh();
        }

        public void OnSelectStoneSlotIndex(int index)
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            selectedSlotIndex = index;
            selectedBatchCount = 1;
            lastFusionFeedbackMessage = string.Empty;
            Refresh();
        }

        public void OnClickFusionMinusBatch()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            selectedBatchCount = Mathf.Max(1, selectedBatchCount - 1);
            Refresh();
        }

        public void OnClickFusionPlusBatch()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            selectedBatchCount++;
            Refresh();
        }

        public void OnClickFusionMaxBatch()
        {
            SpikeMetaDataService svc = subscribedService ?? SpikeMetaDataService.Instance;
            if (cachedInventory.Count > selectedSlotIndex &&
                svc.CanFuseStoneTierUp(cachedInventory[selectedSlotIndex].materialKey, out _, out _, out int maxBatches, out _))
            {
                SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
                selectedBatchCount = Mathf.Max(1, maxBatches);
                Refresh();
            }
        }

        public void OnClickExecuteStoneFusion()
        {
            if (cachedInventory == null || selectedSlotIndex < 0 || selectedSlotIndex >= cachedInventory.Count) return;
            SpikeMetaDataService svc = subscribedService ?? SpikeMetaDataService.Instance;
            string srcKey = cachedInventory[selectedSlotIndex].materialKey;

            if (!svc.TryFuseStoneTierUp(srcKey, selectedBatchCount, out StoneFusionResult res))
            {
                SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Error);
                lastFusionFeedbackMessage = $"<color=#DE5A48>{res.errorMessage}</color>";
                Refresh();
                return;
            }

            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Breakthrough);
            lastFusionFeedbackMessage = $"<color=#E5A93C>+{res.createdCount} [{res.targetMaterialKey}]!</color>";
            selectedBatchCount = 1;
            Refresh();
            PlayStoneFusionCelebration(svc, res.targetMaterialKey);
        }

        private void PlayStoneFusionCelebration(SpikeMetaDataService svc, string targetMaterialKey)
        {
            if (socketCrystalIcons != null)
            {
                for (int s = 0; s < socketCrystalIcons.Length; s++)
                {
                    if (socketCrystalIcons[s] != null)
                    {
                        NightTicketUiMotion.PlaySocketCompressPop(
                            socketCrystalIcons[s].rectTransform,
                            NightTicketUiMotion.FusionSocketPulseDuration,
                            delay: s * 0.03f);
                    }
                    if (socketBorders != null && s < socketBorders.Length && socketBorders[s] != null)
                    {
                        NightTicketUiMotion.PlaySocketCompressPop(
                            socketBorders[s].rectTransform,
                            NightTicketUiMotion.FusionSocketPulseDuration,
                            delay: s * 0.03f);
                    }
                }
            }

            if (dstCrystalIcon != null)
            {
                NightTicketUiMotion.PlayOvershootPop(
                    dstCrystalIcon.rectTransform,
                    0.72f,
                    1.18f,
                    NightTicketUiMotion.FusionOutputPopDuration,
                    delay: 0.04f);
            }

            if (dstOrbBorder != null)
            {
                Color dstCol = dstCrystalIcon != null ? dstCrystalIcon.color : SpikeMetaVisualFactory.Gold;
                NightTicketUiMotion.PlayPulseScale(dstOrbBorder.rectTransform, 1.15f, NightTicketUiMotion.FusionOutputPopDuration, delay: 0.04f);
                NightTicketUiMotion.PlayGraphicAuraPulse(
                    dstOrbBorder,
                    SpikeMetaVisualFactory.Gold,
                    0.45f,
                    1f,
                    dstOrbBorder.color.a,
                    0.96f,
                    1.14f,
                    1f,
                    NightTicketUiMotion.FusionOutputPopDuration);
                _ = dstCol;
            }

            if (fusionFeedbackText != null)
            {
                NightTicketUiMotion.PlayOvershootPop(fusionFeedbackText.rectTransform, 0.85f, 1.12f, 0.22f, delay: 0.05f);
            }
            _ = svc;
            _ = targetMaterialKey;
        }

        public void OnClickCompatibleAthleteSlot(int rowIndex)
        {
            if (cachedInventory == null || selectedSlotIndex < 0 || selectedSlotIndex >= cachedInventory.Count) return;
            List<CharacterBaseData> list = cachedInventory[selectedSlotIndex].compatibleCharacters;
            if (list == null || rowIndex < 0 || rowIndex >= list.Count) return;

            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            string charId = list[rowIndex].id;
            SpikeMetaSession.SelectedCharacterId = charId;
            if (router != null) router.OpenPlayerUpgradeForCharacter(charId);
            else SpikeSceneRouter.NavigateToScene(SpikeMetaSession.PlayerUpgradeSceneName, true, true);
        }
    }
}

using System;
using System.Collections.Generic;
using Spike.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Spike.UI.Meta
{
    // =========================================================================
    // 2. PvE CAMPAIGN SCENE PRESENTER — v0.2.0 PHOTO STAGE CARDS + RIVAL SHOWCASE
    //    (Assets/Scenes/PvECampaign.unity)
    //    4x2 Photo Boss Cards (??? Mystery Fog on Locked) + Right Boss Showcase
    //    (Class WS/MB/Se, Symbolic Ring w/ Zero Numbers, (i) Modal, Compact Play)
    // =========================================================================
    [Serializable]
    public struct CampaignStageTileRefs
    {
        public Button button;
        public Image background;
        public Image border;
        public Image arenaPhotoImage;
        public Image bossPreviewImage;
        public NightTicketButtonFX buttonFx;
        public Text stageNumberText;
        public Text titleText;
        public Image statusTagBadgeBg;
        public Text statusTagText;
        public SerializedStarRow starRow;
        public GameObject lockIconObj;
        public GameObject diamondBonusTagObj;
        public GameObject clearedCheckObj;
    }

    [DisallowMultipleComponent]
    public sealed class PvECampaignScenePresenter : MonoBehaviour, IMetaEscapeHandler
    {
        [Header("Scene & Grid")]
        [SerializeField] private SpikeSceneRouter router;
        [SerializeField] private Image arenaBackdropImage;
        [SerializeField] private Text progressSummaryText;
        [SerializeField] private CampaignStageTileRefs[] stageTiles = new CampaignStageTileRefs[8];

        [Header("Right Dossier — Header & Difficulty")]
        [SerializeField] private Text dossierStageCodeText;
        [SerializeField] private Text dossierTitleText;
        [SerializeField] private Text dossierEnvText;
        [SerializeField] private Text difficultyValueText;
        [SerializeField] private Image difficultyBarFill;

        [Header("Right Dossier — Rival Boss Card (Symbolic Ring, No Numbers)")]
        [SerializeField] private Image oppSquareBorder;
        [SerializeField] private Image oppAvatarImage;
        [SerializeField] private SerializedRarityBadge oppRarityBadge;
        [SerializeField] private Text oppPositionText;
        [SerializeField] private Text oppNameText;
        [SerializeField] private Text oppHeightText;
        [SerializeField] private SerializedCircularPoolRing oppSymbolicPoolRing;
        [SerializeField] private Image[] oppBtPips = new Image[5];
        [SerializeField] private Button oppDetailsBtn;

        [Header("Right Dossier — Star Rewards & Compact Play CTA")]
        [SerializeField] private Text reward1StarText;
        [SerializeField] private Text reward2StarText;
        [SerializeField] private Text reward3StarText;
        [SerializeField] private Button startStageBtn;
        [SerializeField] private Image startStageBg;
        [SerializeField] private Text startStageLabel;

        [Header("Opponent Stat Details Modal (Inactive by Default)")]
        [SerializeField] private RectTransform oppDetailsModalRoot;
        [SerializeField] private MetaModalEntranceAnimator oppDetailsModalAnimator;
        [SerializeField] private Text modalOppTitleText;
        [SerializeField] private Text modalOppSubText;
        [SerializeField] private SerializedStatBarRow modalAtkBar;
        [SerializeField] private SerializedStatBarRow modalDefBar;
        [SerializeField] private SerializedStatBarRow modalSpdBar;
        [SerializeField] private SerializedStatBarRow modalJmpBar;
        [SerializeField] private Text modalMysteryNoticeText;
        [SerializeField] private Button modalCloseBtn;
        [SerializeField] private Button modalCloseXBtn;

        private int selectedStageIndex;
        private bool isMatchEntryLocked;
        private SpikeMetaDataService subscribedService;
        private SpikeSettingsService subscribedSettings;
        private bool layingOutStageTiles;

        public CampaignStageTileRefs[] StageTiles => stageTiles;
        public Button OppDetailsBtn => oppDetailsBtn;
        public Button StartStageBtn => startStageBtn;
        public Button ModalCloseBtn => modalCloseBtn;
        public Button ModalCloseXBtn => modalCloseXBtn;
        public int SelectedStageIndex => selectedStageIndex;
        public bool IsMatchEntryLocked => isMatchEntryLocked || SpikePreMatchPresentationCoordinator.IsAnySequenceActive;
        public bool IsOpponentDetailsModalOpen =>
            MetaModalEntranceAnimator.IsModalLogicallyOpen(oppDetailsModalRoot, oppDetailsModalAnimator);

        public void AssignEditorReferences(
            SpikeSceneRouter sceneRouter, Image arenaBg, Text progTxt, CampaignStageTileRefs[] tiles,
            Text stgCode, Text stgTitle, Text stgEnv, Text diffVal, Image diffFill,
            Image sqBorder, Image oppAvt, SerializedRarityBadge oppRar, Text oppPos, Text oppName, Text oppH,
            SerializedCircularPoolRing symRing, Image[] btPips, Button detailBtn,
            Text rwd1, Text rwd2, Text rwd3, Button startBtn, Image startBg, Text startLbl,
            RectTransform modalRoot, MetaModalEntranceAnimator modalAnim, Text mTitle, Text mSub,
            SerializedStatBarRow mAtk, SerializedStatBarRow mDef, SerializedStatBarRow mSpd, SerializedStatBarRow mJmp,
            Text mMysteryTxt, Button mClose, Button mCloseX)
        {
            router = sceneRouter;
            arenaBackdropImage = arenaBg;
            progressSummaryText = progTxt;
            stageTiles = tiles;
            dossierStageCodeText = stgCode;
            dossierTitleText = stgTitle;
            dossierEnvText = stgEnv;
            difficultyValueText = diffVal;
            difficultyBarFill = diffFill;
            oppSquareBorder = sqBorder;
            oppAvatarImage = oppAvt;
            oppRarityBadge = oppRar;
            oppPositionText = oppPos;
            oppNameText = oppName;
            oppHeightText = oppH;
            oppSymbolicPoolRing = symRing;
            oppBtPips = btPips;
            oppDetailsBtn = detailBtn;
            reward1StarText = rwd1;
            reward2StarText = rwd2;
            reward3StarText = rwd3;
            startStageBtn = startBtn;
            startStageBg = startBg;
            startStageLabel = startLbl;
            oppDetailsModalRoot = modalRoot;
            oppDetailsModalAnimator = modalAnim;
            modalOppTitleText = mTitle;
            modalOppSubText = mSub;
            modalAtkBar = mAtk;
            modalDefBar = mDef;
            modalSpdBar = mSpd;
            modalJmpBar = mJmp;
            modalMysteryNoticeText = mMysteryTxt;
            modalCloseBtn = mClose;
            modalCloseXBtn = mCloseX;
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

            isMatchEntryLocked = false;
            selectedStageIndex = ResolveInitialStageIndex(subscribedService);
            if (oppDetailsModalRoot != null) oppDetailsModalRoot.gameObject.SetActive(false);
            if (Application.isPlaying)
            {
                SpikePreMatchPresentationCoordinator.EnsureInstance().NotifyLobbyState(PreMatchFlowState.StageSelected);
            }
            Refresh();
        }

        private void OnDisable()
        {
            isMatchEntryLocked = false;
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

        private void HandleLanguageChanged(string _)
        {
            Refresh();
            if (IsOpponentDetailsModalOpen)
            {
                OnClickOpenOpponentDetails();
            }
        }

        public bool TryHandleEscape()
        {
            if (MetaModalEntranceAnimator.IsModalLogicallyOpen(oppDetailsModalRoot, oppDetailsModalAnimator))
            {
                OnClickCloseOpponentDetails();
                return true;
            }
            return false;
        }

        private static int ResolveInitialStageIndex(SpikeMetaDataService svc)
        {
            if (svc?.BaseData?.stages == null || svc.BaseData.stages.Count == 0) return 0;
            if (!string.IsNullOrEmpty(SpikeMetaSession.SelectedStageId))
            {
                int savedIdx = svc.BaseData.GetStageIndex(SpikeMetaSession.SelectedStageId);
                if (savedIdx >= 0) return savedIdx;
            }
            int highestUnlocked = 0;
            for (int i = 0; i < svc.BaseData.stages.Count; i++)
            {
                StageProgressData prog = svc.GetStageProgress(svc.BaseData.stages[i].id);
                if (prog != null && prog.unlocked) highestUnlocked = i;
            }
            return highestUnlocked;
        }

        public void Refresh()
        {
            SpikeMetaDataService svc = subscribedService ?? SpikeMetaDataService.Instance;
            if (svc?.BaseData?.stages == null || svc.BaseData.stages.Count == 0) return;

            List<StageBaseData> stages = svc.BaseData.stages;
            EnsureStageTileCapacity(stages.Count);
            LayoutStageTiles(stages.Count);
            selectedStageIndex = Mathf.Clamp(selectedStageIndex, 0, stages.Count - 1);
            StageBaseData selectedStage = stages[selectedStageIndex];
            SpikeMetaSession.SelectedStageId = selectedStage.id;

            int totalStars = 0;
            int unlockedCount = 0;

            for (int i = 0; i < stageTiles.Length; i++)
            {
                CampaignStageTileRefs tile = stageTiles[i];
                if (tile.button == null) continue;

                if (i >= stages.Count)
                {
                    tile.button.gameObject.SetActive(false);
                    continue;
                }

                tile.button.gameObject.SetActive(true);
                StageBaseData stg = stages[i];
                StageProgressData prog = svc.GetStageProgress(stg.id);
                bool unlocked = i == 0 || (prog != null && prog.unlocked);
                int stars = prog != null ? prog.bestStars : 0;
                if (unlocked) unlockedCount++;
                totalStars += stars;

                bool isSel = i == selectedStageIndex;
                tile.buttonFx?.SetSelected(isSel);

                if (tile.arenaPhotoImage != null)
                {
                    tile.arenaPhotoImage.gameObject.SetActive(false);
                }
                if (tile.bossPreviewImage != null)
                {
                    tile.bossPreviewImage.gameObject.SetActive(false);
                }

                if (tile.background != null)
                {
                    tile.background.type = Image.Type.Sliced;
                    if (isSel || unlocked)
                    {
                        tile.background.sprite = SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite();
                        tile.background.color = Color.white;
                        tile.background.pixelsPerUnitMultiplier = 1.45f;
                    }
                    else
                    {
                        tile.background.sprite = SpikeMetaVisualFactory.GetFiniHudHousingSprite();
                        tile.background.color = new Color(0.72f, 0.74f, 0.78f, 0.96f);
                        tile.background.pixelsPerUnitMultiplier = 1.35f;
                    }
                }
                if (tile.border != null)
                {
                    Color selRim = SpikeMetaVisualFactory.GoldBright;
                    SpikeMetaVisualFactory.ApplyHollowCardBorder(
                        tile.border,
                        isSel ? new Color(selRim.r, selRim.g, selRim.b, 0.95f) : new Color(1f, 1f, 1f, 0f));
                }

                if (tile.stageNumberText != null)
                {
                    tile.stageNumberText.text = $"{stg.stageNumber:00}";
                    tile.stageNumberText.color = isSel
                        ? SpikeMetaVisualFactory.Gold
                        : (unlocked ? SpikeMetaVisualFactory.TextPrimary : new Color32(102, 109, 122, 255));
                }
                if (tile.titleText != null)
                {
                    tile.titleText.text = unlocked ? SpikeLocalization.LocalizeAthleteDisplayName(stg.opponentName) : "???";
                    tile.titleText.alignment = unlocked ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
                    tile.titleText.color = unlocked ? SpikeMetaVisualFactory.TextPrimary : new Color32(128, 136, 148, 255);
                }

                Color stgRarCol = stg.isTutorialStage
                    ? SpikeMetaVisualFactory.Gold
                    : SpikeMetaVisualFactory.ResolveRarityColor(svc.BaseData, stg.opponentRarity);
                if (tile.statusTagBadgeBg != null)
                {
                    tile.statusTagBadgeBg.gameObject.SetActive(unlocked);
                    if (unlocked)
                    {
                        tile.statusTagBadgeBg.color = stgRarCol;
                    }
                }
                if (tile.statusTagText != null)
                {
                    tile.statusTagText.gameObject.SetActive(unlocked);
                    if (unlocked)
                    {
                        if (stg.isTutorialStage)
                        {
                            tile.statusTagText.text = SpikeLocalization.TutorialBadgeLabel;
                        }
                        else
                        {
                            string rarCode = string.IsNullOrWhiteSpace(stg.opponentRarity) ? "D" : stg.opponentRarity.Trim().ToUpperInvariant();
                            tile.statusTagText.text = $"{rarCode} · {stg.DisplayOpponentClassCode}";
                        }
                        tile.statusTagText.color = new Color32(18, 20, 24, 255);
                    }
                }

                tile.starRow.SetStars(unlocked ? stars : 0);
                if (tile.lockIconObj != null) tile.lockIconObj.SetActive(!unlocked);

                bool claimed3 = prog != null && prog.threeStarDiamondClaimed;
                bool firstDiamondAvail = unlocked && !claimed3;
                if (tile.diamondBonusTagObj != null) tile.diamondBonusTagObj.SetActive(firstDiamondAvail);
                if (tile.clearedCheckObj != null) tile.clearedCheckObj.SetActive(unlocked && claimed3);
            }

            if (progressSummaryText != null)
            {
                progressSummaryText.text = $"{SpikeLocalization.StageLabel} <color=#FCFAF5>{unlockedCount}/{stages.Count}</color>   ·   <color=#E5A93C>{totalStars}/{stages.Count * 3} ★</color>";
            }

            StageProgressData selProg = svc.GetStageProgress(selectedStage.id);
            bool selUnlocked = selectedStageIndex == 0 || (selProg != null && selProg.unlocked);

            if (arenaBackdropImage != null)
            {
                arenaBackdropImage.sprite = SpikeMetaVisualFactory.GetFiniPvEBackdropSprite();
                arenaBackdropImage.color = Color.white;
            }

            BindRightDossier(svc, selectedStage, selProg, selUnlocked);
        }

        private void EnsureStageTileCapacity(int requiredCount)
        {
            if (requiredCount <= 0 || stageTiles == null || stageTiles.Length == 0 || stageTiles.Length >= requiredCount)
            {
                return;
            }

            int oldLen = stageTiles.Length;
            CampaignStageTileRefs templateTile = default;
            for (int i = oldLen - 1; i >= 0; i--)
            {
                if (stageTiles[i].button != null)
                {
                    templateTile = stageTiles[i];
                    break;
                }
            }
            if (templateTile.button == null)
            {
                return;
            }

            RectTransform templateRt = templateTile.button.transform as RectTransform;
            RectTransform parentRt = templateRt != null ? templateRt.parent as RectTransform : null;
            if (parentRt == null)
            {
                return;
            }

            const int Columns = 4;
            int oldRows = Mathf.Max(1, Mathf.CeilToInt(oldLen / (float)Columns));
            int newRows = Mathf.Max(1, Mathf.CeilToInt(requiredCount / (float)Columns));

            // Capture original 4-col geometry before expanding if parent does not use GridLayoutGroup
            GridLayoutGroup grid = parentRt.GetComponent<GridLayoutGroup>();
            RectTransform row0Tile = stageTiles[0].button != null ? stageTiles[0].button.transform as RectTransform : null;
            int lastOldRowFirstIdx = Mathf.Clamp((oldRows - 1) * Columns, 0, oldLen - 1);
            RectTransform lastRowTile = stageTiles[lastOldRowFirstIdx].button != null
                ? stageTiles[lastOldRowFirstIdx].button.transform as RectTransform
                : templateRt;

            var colSamples = new RectTransform[Columns];
            for (int c = 0; c < Columns; c++)
            {
                colSamples[c] = (c < oldLen && stageTiles[c].button != null)
                    ? stageTiles[c].button.transform as RectTransform
                    : templateRt;
            }

            var expanded = new CampaignStageTileRefs[requiredCount];
            Array.Copy(stageTiles, expanded, oldLen);

            for (int idx = oldLen; idx < requiredCount; idx++)
            {
                GameObject cloneGo = Instantiate(templateTile.button.gameObject, parentRt, false);
                cloneGo.name = $"StageTile_{idx + 1:00}";

                CampaignStageTileRefs clonedRefs = MapClonedStageTileRefs(templateTile, templateTile.button.transform, cloneGo.transform);
                if (clonedRefs.button != null)
                {
                    // Replace ButtonClickedEvent to purge any serialized persistent listener copied from templateTile
                    clonedRefs.button.onClick = new Button.ButtonClickedEvent();
                    int capturedIdx = idx;
                    clonedRefs.button.onClick.AddListener(() => OnSelectStageIndex(capturedIdx));
                }
                expanded[idx] = clonedRefs;
            }

            stageTiles = expanded;

            if (grid != null)
            {
                float availH = parentRt.rect.height;
                if (availH > 20f && newRows > oldRows)
                {
                    float padV = grid.padding != null ? grid.padding.vertical : 0f;
                    float spacingY = Mathf.Min(grid.spacing.y, 10f);
                    float totalNeeded = newRows * grid.cellSize.y + (newRows - 1) * spacingY + padV;
                    if (totalNeeded > availH)
                    {
                        float fittedCellH = Mathf.Max(48f, Mathf.Floor((availH - padV - (newRows - 1) * spacingY) / newRows));
                        grid.spacing = new Vector2(grid.spacing.x, spacingY);
                        grid.cellSize = new Vector2(grid.cellSize.x, fittedCellH);
                    }
                }
                return;
            }

            if (row0Tile == null || lastRowTile == null || newRows <= oldRows)
            {
                return;
            }

            bool usesNormalizedVerticalAnchors =
                Mathf.Abs(row0Tile.anchorMax.y - row0Tile.anchorMin.y) > 0.02f &&
                Mathf.Abs(row0Tile.anchorMin.y - lastRowTile.anchorMin.y) > 0.02f;

            if (usesNormalizedVerticalAnchors)
            {
                float topMaxY = row0Tile.anchorMax.y;
                float botMinY = lastRowTile.anchorMin.y;
                float oldGapAnchor = oldRows > 1
                    ? Mathf.Max(0.012f, (row0Tile.anchorMin.y - lastRowTile.anchorMax.y) / (oldRows - 1) * 0.72f)
                    : 0.025f;
                float rowSpanAnchor = Mathf.Max(0.05f, (topMaxY - botMinY - oldGapAnchor * (newRows - 1)) / newRows);

                for (int i = 0; i < requiredCount; i++)
                {
                    RectTransform rt = stageTiles[i].button != null ? stageTiles[i].button.transform as RectTransform : null;
                    if (rt == null) continue;
                    int col = i % Columns;
                    int row = i / Columns;
                    RectTransform colRef = colSamples[col] ?? row0Tile;

                    float rMaxY = topMaxY - row * (rowSpanAnchor + oldGapAnchor);
                    float rMinY = rMaxY - rowSpanAnchor;
                    rt.anchorMin = new Vector2(colRef.anchorMin.x, rMinY);
                    rt.anchorMax = new Vector2(colRef.anchorMax.x, rMaxY);
                    rt.offsetMin = new Vector2(colRef.offsetMin.x, row0Tile.offsetMin.y * 0.72f);
                    rt.offsetMax = new Vector2(colRef.offsetMax.x, row0Tile.offsetMax.y * 0.72f);
                }
            }
            else
            {
                float oldH = row0Tile.sizeDelta.y > 1f ? row0Tile.sizeDelta.y : row0Tile.rect.height;
                if (oldH <= 1f) return;

                float topEdge = row0Tile.anchoredPosition.y + (1f - row0Tile.pivot.y) * oldH;
                float lastH = lastRowTile.sizeDelta.y > 1f ? lastRowTile.sizeDelta.y : oldH;
                float bottomEdge = lastRowTile.anchoredPosition.y - lastRowTile.pivot.y * lastH;
                float totalSpan = topEdge - bottomEdge;
                if (totalSpan <= oldH) return;

                float oldStep = oldRows > 1 ? Mathf.Abs(row0Tile.anchoredPosition.y - lastRowTile.anchoredPosition.y) / (oldRows - 1) : (oldH + 12f);
                float gapY = Mathf.Clamp((oldStep - oldH) * 0.72f, 6f, 20f);
                float newH = Mathf.Max(48f, (totalSpan - gapY * (newRows - 1)) / newRows);

                for (int i = 0; i < requiredCount; i++)
                {
                    RectTransform rt = stageTiles[i].button != null ? stageTiles[i].button.transform as RectTransform : null;
                    if (rt == null) continue;
                    int col = i % Columns;
                    int row = i / Columns;
                    RectTransform colRef = colSamples[col] ?? row0Tile;

                    rt.anchorMin = new Vector2(colRef.anchorMin.x, row0Tile.anchorMin.y);
                    rt.anchorMax = new Vector2(colRef.anchorMax.x, row0Tile.anchorMax.y);
                    rt.pivot = colRef.pivot;
                    rt.sizeDelta = new Vector2(colRef.sizeDelta.x, newH);
                    float rowTop = topEdge - row * (newH + gapY);
                    float anchoredY = rowTop - (1f - rt.pivot.y) * newH;
                    rt.anchoredPosition = new Vector2(colRef.anchoredPosition.x, anchoredY);
                }
            }
        }

        private void LayoutStageTiles(int stageCount)
        {
            if (layingOutStageTiles) return;
            layingOutStageTiles = true;
            try
            {
                ApplyStageGridLayout(stageTiles, stageCount);
            }
            finally
            {
                layingOutStageTiles = false;
            }
        }

        private void OnRectTransformDimensionsChange()
        {
            if (Application.isPlaying && subscribedService?.BaseData?.stages != null)
                LayoutStageTiles(subscribedService.BaseData.stages.Count);
        }

        public static void ApplyStageGridLayout(CampaignStageTileRefs[] tiles, int stageCount)
        {
            if (tiles == null || tiles.Length == 0 || tiles[0].button == null) return;
            RectTransform firstParent = tiles[0].button.transform.parent as RectTransform;
            RectTransform gridRoot = firstParent != null ? firstParent.parent as RectTransform : null;
            if (gridRoot == null) return;
            GridLayoutGroup oldGrid = gridRoot.GetComponent<GridLayoutGroup>();
            if (oldGrid != null) oldGrid.enabled = false;

            const int columns = 4;
            const float gap = 14f;
            int count = Mathf.Min(stageCount, tiles.Length);
            int rows = Mathf.CeilToInt(count / (float)columns);
            if (rows <= 0) return;
            float cardWidth = (gridRoot.rect.width - gap * (columns - 1)) / columns;
            float cardHeight = (gridRoot.rect.height - gap * (rows - 1)) / rows;
            var usedWrappers = new HashSet<Transform>();

            for (int i = 0; i < count; i++)
            {
                Button button = tiles[i].button;
                if (button == null) continue;
                RectTransform wrapper = button.transform.parent as RectTransform;
                if (wrapper == null || wrapper.parent != gridRoot || !usedWrappers.Add(wrapper))
                {
                    GameObject wrapperObject = new GameObject($"StageCell_{i + 1:00}", typeof(RectTransform));
                    wrapper = (RectTransform)wrapperObject.transform;
                    wrapper.SetParent(gridRoot, false);
                    button.transform.SetParent(wrapper, false);
                    usedWrappers.Add(wrapper);
                }

                wrapper.name = $"StageCell_{i + 1:00}";
                wrapper.SetSiblingIndex(i);
                int row = i / columns;
                int col = i % columns;
                int rowCount = Mathf.Min(columns, count - row * columns);
                float rowInset = (columns - rowCount) * (cardWidth + gap) * 0.5f;
                wrapper.anchorMin = wrapper.anchorMax = new Vector2(0f, 1f);
                wrapper.pivot = new Vector2(0f, 1f);
                wrapper.sizeDelta = new Vector2(cardWidth, cardHeight);
                wrapper.anchoredPosition = new Vector2(rowInset + col * (cardWidth + gap), -row * (cardHeight + gap));
                wrapper.localScale = Vector3.one;

                RectTransform buttonRect = (RectTransform)button.transform;
                buttonRect.anchorMin = Vector2.zero;
                buttonRect.anchorMax = Vector2.one;
                buttonRect.offsetMin = Vector2.zero;
                buttonRect.offsetMax = Vector2.zero;
                buttonRect.localScale = Vector3.one;
            }
        }

        private static CampaignStageTileRefs MapClonedStageTileRefs(
            in CampaignStageTileRefs src,
            Transform srcRoot,
            Transform dstRoot)
        {
            var dst = new CampaignStageTileRefs
            {
                button = MapComponent(srcRoot, dstRoot, src.button),
                background = MapComponent(srcRoot, dstRoot, src.background),
                border = MapComponent(srcRoot, dstRoot, src.border),
                arenaPhotoImage = MapComponent(srcRoot, dstRoot, src.arenaPhotoImage),
                bossPreviewImage = MapComponent(srcRoot, dstRoot, src.bossPreviewImage),
                buttonFx = MapComponent(srcRoot, dstRoot, src.buttonFx),
                stageNumberText = MapComponent(srcRoot, dstRoot, src.stageNumberText),
                titleText = MapComponent(srcRoot, dstRoot, src.titleText),
                statusTagBadgeBg = MapComponent(srcRoot, dstRoot, src.statusTagBadgeBg),
                statusTagText = MapComponent(srcRoot, dstRoot, src.statusTagText),
                lockIconObj = MapGameObject(srcRoot, dstRoot, src.lockIconObj),
                diamondBonusTagObj = MapGameObject(srcRoot, dstRoot, src.diamondBonusTagObj),
                clearedCheckObj = MapGameObject(srcRoot, dstRoot, src.clearedCheckObj),
                starRow = src.starRow
            };

            if (src.starRow.stars != null && src.starRow.stars.Length > 0)
            {
                var mappedStars = new Image[src.starRow.stars.Length];
                for (int s = 0; s < src.starRow.stars.Length; s++)
                {
                    mappedStars[s] = MapComponent(srcRoot, dstRoot, src.starRow.stars[s]);
                }
                dst.starRow.stars = mappedStars;
            }

            if (dst.button != null && dst.background != null)
            {
                dst.button.targetGraphic = dst.background;
            }
            return dst;
        }

        private static T MapComponent<T>(Transform srcRoot, Transform dstRoot, T srcComp) where T : Component
        {
            if (srcComp == null || srcRoot == null || dstRoot == null) return null;
            Transform mappedTr = MapTransform(srcRoot, dstRoot, srcComp.transform);
            return mappedTr != null ? mappedTr.GetComponent<T>() : null;
        }

        private static GameObject MapGameObject(Transform srcRoot, Transform dstRoot, GameObject srcObj)
        {
            if (srcObj == null || srcRoot == null || dstRoot == null) return null;
            Transform mappedTr = MapTransform(srcRoot, dstRoot, srcObj.transform);
            return mappedTr != null ? mappedTr.gameObject : null;
        }

        private static Transform MapTransform(Transform srcRoot, Transform dstRoot, Transform target)
        {
            if (target == null) return null;
            if (target == srcRoot) return dstRoot;

            var indexChain = new List<int>(4);
            Transform cur = target;
            while (cur != null && cur != srcRoot)
            {
                indexChain.Add(cur.GetSiblingIndex());
                cur = cur.parent;
            }
            if (cur != srcRoot) return null;

            Transform mapped = dstRoot;
            for (int i = indexChain.Count - 1; i >= 0; i--)
            {
                int sibIdx = indexChain[i];
                if (mapped == null || sibIdx < 0 || sibIdx >= mapped.childCount)
                {
                    return null;
                }
                mapped = mapped.GetChild(sibIdx);
            }
            return mapped;
        }

        private void EnsureBossSymbolicRingLabels()
        {
            if (oppSymbolicPoolRing.root == null) return;
            if (oppSymbolicPoolRing.mainValueText == null)
            {
                Transform ex = oppSymbolicPoolRing.root.Find("BossRankLabel");
                Text t = ex != null
                    ? ex.GetComponent<Text>()
                    : SpikeMetaVisualFactory.CreateText("BossRankLabel", oppSymbolicPoolRing.root, "S", 24, FontStyle.Bold, SpikeMetaVisualFactory.GoldBright, TextAnchor.MiddleCenter, exactSize: true);
                t.rectTransform.anchorMin = new Vector2(0.08f, 0.34f);
                t.rectTransform.anchorMax = new Vector2(0.92f, 0.88f);
                t.rectTransform.offsetMin = Vector2.zero;
                t.rectTransform.offsetMax = Vector2.zero;
                t.resizeTextForBestFit = true;
                t.resizeTextMinSize = 14;
                t.resizeTextMaxSize = 26;
                t.raycastTarget = false;
                oppSymbolicPoolRing.mainValueText = t;
            }
            if (oppSymbolicPoolRing.subLabelText == null)
            {
                Transform ex = oppSymbolicPoolRing.root.Find("BossClassLabel");
                Text t = ex != null
                    ? ex.GetComponent<Text>()
                    : SpikeMetaVisualFactory.CreateText("BossClassLabel", oppSymbolicPoolRing.root, "WS", 13, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.MiddleCenter, exactSize: true);
                t.rectTransform.anchorMin = new Vector2(0.08f, 0.12f);
                t.rectTransform.anchorMax = new Vector2(0.92f, 0.42f);
                t.rectTransform.offsetMin = Vector2.zero;
                t.rectTransform.offsetMax = Vector2.zero;
                t.resizeTextForBestFit = true;
                t.resizeTextMinSize = 10;
                t.resizeTextMaxSize = 14;
                t.raycastTarget = false;
                oppSymbolicPoolRing.subLabelText = t;
            }
        }

        private void BindRightDossier(SpikeMetaDataService svc, StageBaseData stg, StageProgressData prog, bool unlocked)
        {
            CharacterVisualProfile bossProfile = SpikeMetaVisualFactory.ResolveStageBossVisualProfile(svc.BaseData, stg);

            if (!unlocked)
            {
                if (dossierStageCodeText != null) dossierStageCodeText.text = $"<size=19>{SpikeLocalization.StageLabel}</size>\n{stg.stageNumber:00}";
                if (dossierTitleText != null) dossierTitleText.text = "???";
                if (dossierEnvText != null) dossierEnvText.text = SpikeLocalization.LockedLabel;
                if (difficultyValueText != null)
                {
                    difficultyValueText.text = "???";
                    difficultyValueText.color = SpikeMetaVisualFactory.TextMuted;
                }
                if (difficultyBarFill != null)
                {
                    difficultyBarFill.rectTransform.anchorMax = new Vector2(0f, 1f);
                    difficultyBarFill.color = SpikeMetaVisualFactory.TextMuted;
                }

                if (oppSquareBorder != null)
                {
                    SpikeMetaVisualFactory.ApplyHollowCardBorder(oppSquareBorder, new Color(1f, 1f, 1f, 0.14f));
                }
                if (oppAvatarImage != null)
                {
                    oppAvatarImage.sprite = bossProfile.fullPoseSprite;
                    oppAvatarImage.color = new Color(0.05f, 0.06f, 0.08f, 0.96f);
                    oppAvatarImage.rectTransform.localScale = new Vector3(bossProfile.mirrorX ? -1f : 1f, 1f, 1f);
                    SpikeMetaVisualFactory.EnsureBacklitPortraitAura(oppAvatarImage, SpikeMetaVisualFactory.TextMuted, 0.10f);
                }
                oppRarityBadge.Bind(svc.BaseData, "?");
                if (oppPositionText != null) oppPositionText.text = "???";
                if (oppNameText != null) oppNameText.text = "???";
                if (oppHeightText != null) oppHeightText.text = "??? CM";
                oppSymbolicPoolRing.BindSymbolicRatio(0f, SpikeMetaVisualFactory.TextMuted, mysteryLocked: true);
                EnsureBossSymbolicRingLabels();
                if (oppSymbolicPoolRing.mainValueText != null) oppSymbolicPoolRing.mainValueText.text = "?";
                if (oppSymbolicPoolRing.subLabelText != null) oppSymbolicPoolRing.subLabelText.text = string.Empty;
                SetBtPips(0, SpikeMetaVisualFactory.TextMuted);

                if (reward1StarText != null) reward1StarText.text = "1★\n<color=#8C939E>???</color>";
                if (reward2StarText != null) reward2StarText.text = "2★\n<color=#8C939E>???</color>";
                if (reward3StarText != null) reward3StarText.text = "3★\n<color=#8C939E>???</color>";

                if (startStageBtn != null) startStageBtn.interactable = false;
                if (startStageBg != null)
                {
                    startStageBg.sprite = SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite();
                    startStageBg.color = new Color(0.62f, 0.64f, 0.68f, 0.90f);
                }
                if (startStageLabel != null)
                {
                    startStageLabel.text = SpikeLocalization.LockedLabel;
                    startStageLabel.color = SpikeMetaVisualFactory.TextMuted;
                }
                return;
            }

            if (dossierStageCodeText != null) dossierStageCodeText.text = $"<size=19>{SpikeLocalization.StageLabel}</size>\n{stg.stageNumber:00}";
            if (dossierTitleText != null) dossierTitleText.text = SpikeLocalization.LocalizeStageTitle(stg).ToUpperInvariant();
            if (dossierEnvText != null) dossierEnvText.text = SpikeLocalization.LocalizeEnvironment(stg.environment);

            ResolveDifficultyVisual(stg.difficulty, stg.stageNumber, out float diffRatio, out Color diffCol);
            if (difficultyValueText != null)
            {
                difficultyValueText.text = SpikeLocalization.LocalizeDifficulty(stg.difficulty);
                difficultyValueText.color = diffCol;
            }
            if (difficultyBarFill != null)
            {
                difficultyBarFill.rectTransform.anchorMax = new Vector2(diffRatio, 1f);
                difficultyBarFill.color = diffCol;
            }

            Color stageAura = Color.Lerp(bossProfile.spotlightAuraColor, diffCol, 0.35f);
            if (oppSquareBorder != null)
            {
                SpikeMetaVisualFactory.ApplyHollowCardBorder(
                    oppSquareBorder,
                    new Color(stageAura.r, stageAura.g, stageAura.b, 0.68f));
            }
            if (oppAvatarImage != null)
            {
                oppAvatarImage.sprite = bossProfile.fullPoseSprite;
                oppAvatarImage.color = bossProfile.spriteAtmosphereTint;
                oppAvatarImage.rectTransform.localScale = new Vector3(bossProfile.mirrorX ? -1f : 1f, 1f, 1f);
                SpikeMetaVisualFactory.EnsureBacklitPortraitAura(oppAvatarImage, stageAura, 0.32f);
            }
            oppRarityBadge.Bind(svc.BaseData, stg.opponentRarity);
            int heightCm = 176 + ((stg.stageNumber * 3 + stg.opponentJerseyNumber) % 21);
            if (oppPositionText != null)
            {
                string localizedBossRole = SpikeLocalization.LocalizeClassFullLabel(bossProfile.classCode, bossProfile.classFullLabel);
                oppPositionText.text = $"{localizedBossRole}  ·  {bossProfile.jerseyTag}";
                oppPositionText.color = Color.Lerp(stageAura, SpikeMetaVisualFactory.TextPrimary, 0.28f);
            }
            if (oppNameText != null) oppNameText.text = SpikeLocalization.LocalizeAthleteDisplayName(stg.opponentName);
            EnsureBossSymbolicRingLabels();
            if (oppSymbolicPoolRing.mainValueText != null)
            {
                oppSymbolicPoolRing.mainValueText.text = string.IsNullOrWhiteSpace(stg.opponentRarity) ? "D" : stg.opponentRarity.Trim().ToUpperInvariant();
                oppSymbolicPoolRing.mainValueText.color = bossProfile.rarityColor;
            }
            if (oppSymbolicPoolRing.subLabelText != null)
            {
                oppSymbolicPoolRing.subLabelText.text = bossProfile.classCode;
                oppSymbolicPoolRing.subLabelText.color = SpikeMetaVisualFactory.TextSecondary;
            }
            if (oppHeightText != null) oppHeightText.text = $"{heightCm} CM";

            float avgStat = (stg.opponentAttack + stg.opponentDefense + stg.opponentSpeed + stg.opponentJump) * 0.25f;
            float symbolicUpgradeRatio = Mathf.Clamp01((avgStat - 65f) / 125f);
            int symbolicBt = Mathf.Clamp((stg.stageNumber - 1) * 5 / 7, 0, 5);
            oppSymbolicPoolRing.BindSymbolicRatio(Mathf.Max(0.18f, symbolicUpgradeRatio), SpikeMetaVisualFactory.Gold, mysteryLocked: false);
            SetBtPips(symbolicBt, SpikeMetaVisualFactory.Gold);

            bool claimed3 = prog != null && prog.threeStarDiamondClaimed;
            if (reward1StarText != null) reward1StarText.text = $"<color=#E5A93C>1★</color>\n+{stg.goldReward}G";
            if (reward2StarText != null) reward2StarText.text = $"<color=#E5A93C>2★</color>\n+{stg.upgradeExpReward} EXP";
            if (reward3StarText != null)
            {
                reward3StarText.text = claimed3
                    ? "<color=#8A919B>3★\n✓</color>"
                    : $"<color=#E5A93C>3★</color>\n+{stg.firstThreeStarDiamonds} ◆";
            }

            if (startStageBtn != null) startStageBtn.interactable = !IsMatchEntryLocked;
            if (startStageBg != null)
            {
                startStageBg.sprite = SpikeMetaVisualFactory.GetFiniAmberButtonSprite();
                startStageBg.color = Color.white;
            }
            if (startStageLabel != null)
            {
                startStageLabel.text = SpikeLocalization.PlayLabel;
                startStageLabel.color = new Color32(24, 18, 10, 255);
            }
        }

        private void SetBtPips(int activeCount, Color activeColor)
        {
            if (oppBtPips == null) return;
            for (int i = 0; i < oppBtPips.Length; i++)
            {
                if (oppBtPips[i] == null) continue;
                oppBtPips[i].color = i < activeCount
                    ? activeColor
                    : new Color(1f, 1f, 1f, 0.15f);
            }
        }

        private static void ResolveDifficultyVisual(string diff, int stageNum, out float ratio, out Color color)
        {
            string d = (diff ?? string.Empty).Trim().ToLowerInvariant();
            if (d.Contains("tutorial"))
            {
                ratio = 0.24f;
                color = SpikeMetaVisualFactory.Gold;
            }
            else if (d.Contains("easy") || stageNum <= 5)
            {
                ratio = 0.34f;
                color = new Color32(106, 166, 136, 255); // Mineral Patina-Jade
            }
            else if (d.Contains("medium") || d.Contains("normal") || stageNum <= 8)
            {
                ratio = 0.58f;
                color = new Color32(126, 155, 181, 255); // Brushed Slate-Steel
            }
            else if (d.Contains("hard") && stageNum <= 10)
            {
                ratio = 0.80f;
                color = SpikeMetaVisualFactory.Gold;
            }
            else
            {
                ratio = 1.00f;
                color = SpikeMetaVisualFactory.CinnabarRival;
            }
        }

        // Persistent UnityEvent Methods
        public void OnSelectStageIndex(int index)
        {
            if (IsMatchEntryLocked) return;
            bool changed = selectedStageIndex != index;
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            selectedStageIndex = index;
            if (Application.isPlaying)
            {
                SpikePreMatchPresentationCoordinator.EnsureInstance().NotifyLobbyState(PreMatchFlowState.StageSelected);
            }
            Refresh();
            if (changed && oppAvatarImage != null)
            {
                NightTicketUiMotion.PlayPulseScale(oppAvatarImage.rectTransform, 1.05f, 0.18f);
            }
        }

        public void OnClickOpenOpponentDetails()
        {
            if (oppDetailsModalRoot == null) return;
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            SpikeMetaDataService svc = subscribedService ?? SpikeMetaDataService.Instance;
            List<StageBaseData> stages = svc.BaseData.stages;
            if (stages == null || stages.Count == 0) return;

            StageBaseData stg = stages[Mathf.Clamp(selectedStageIndex, 0, stages.Count - 1)];
            StageProgressData prog = svc.GetStageProgress(stg.id);
            bool unlocked = selectedStageIndex == 0 || (prog != null && prog.unlocked);

            bool showBars = unlocked;
            if (modalAtkBar.root != null) modalAtkBar.root.gameObject.SetActive(showBars);
            if (modalDefBar.root != null) modalDefBar.root.gameObject.SetActive(showBars);
            if (modalSpdBar.root != null) modalSpdBar.root.gameObject.SetActive(showBars);
            if (modalJmpBar.root != null) modalJmpBar.root.gameObject.SetActive(showBars);
            if (modalMysteryNoticeText != null) modalMysteryNoticeText.gameObject.SetActive(!unlocked);

            if (!unlocked)
            {
                if (modalOppTitleText != null) modalOppTitleText.text = $"{SpikeLocalization.StageLabel} {stg.stageNumber:00}  ·  ???";
                if (modalOppSubText != null) modalOppSubText.text = SpikeLocalization.LockedLabel;
                if (modalMysteryNoticeText != null)
                {
                    modalMysteryNoticeText.text = SpikeLocalization.Tr(
                        "???\nVượt màn trước để mở khóa!",
                        "???\nClear previous stage to unlock!");
                }
            }
            else
            {
                CharacterVisualProfile bossProfile = SpikeMetaVisualFactory.ResolveStageBossVisualProfile(svc.BaseData, stg);
                int symbolicBt = Mathf.Clamp((stg.stageNumber - 1) * 5 / 7, 0, 5);
                int heightCm = 176 + ((stg.stageNumber * 3 + stg.opponentJerseyNumber) % 21);
                if (modalOppTitleText != null) modalOppTitleText.text = $"{SpikeLocalization.LocalizeAthleteDisplayName(stg.opponentName)}  [{stg.opponentRarity}]";
                if (modalOppSubText != null)
                {
                    string localizedRole = SpikeLocalization.LocalizeClassFullLabel(bossProfile.classCode, bossProfile.classFullLabel);
                    string btWord = SpikeLocalization.Tr("ĐỘT PHÁ", "BT");
                    modalOppSubText.text = $"{localizedRole}  ·  {bossProfile.jerseyTag}  ·  {heightCm} CM  ·  {btWord} +{symbolicBt}";
                }
                if (modalAtkBar.nameText != null) modalAtkBar.nameText.text = SpikeLocalization.LocalizeStatShortLabel(0);
                if (modalDefBar.nameText != null) modalDefBar.nameText.text = SpikeLocalization.LocalizeStatShortLabel(1);
                if (modalSpdBar.nameText != null) modalSpdBar.nameText.text = SpikeLocalization.LocalizeStatShortLabel(2);
                if (modalJmpBar.nameText != null) modalJmpBar.nameText.text = SpikeLocalization.LocalizeStatShortLabel(3);
                modalAtkBar.Bind(stg.opponentAttack, 200);
                modalDefBar.Bind(stg.opponentDefense, 200);
                modalSpdBar.Bind(stg.opponentSpeed, 200);
                modalJmpBar.Bind(stg.opponentJump, 200);
            }
            if (modalCloseBtn != null)
            {
                Text closeLbl = modalCloseBtn.GetComponentInChildren<Text>(true);
                if (closeLbl != null) closeLbl.text = SpikeLocalization.Tr("ĐÓNG", "CLOSE");
            }

            oppDetailsModalRoot.SetAsLastSibling();
            oppDetailsModalRoot.gameObject.SetActive(true);
            oppDetailsModalAnimator?.PlayEntrance();
        }

        public void OnClickCloseOpponentDetails()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Back);
            MetaModalEntranceAnimator.CloseModal(oppDetailsModalRoot, oppDetailsModalAnimator);
        }

        public void OnClickStartStage()
        {
            if (IsMatchEntryLocked) return;

            SpikeMetaDataService svc = subscribedService ?? SpikeMetaDataService.Instance;
            if (svc == null) return;
            svc.EnsureInitialized();

            List<StageBaseData> stages = svc.BaseData.stages;
            if (stages == null || stages.Count == 0) return;

            StageBaseData stg = stages[Mathf.Clamp(selectedStageIndex, 0, stages.Count - 1)];
            if (!SpikeMetaSession.ConfigurePvEMatch(svc, stg.id, out string err))
            {
                SpikeSharedModalsPresenter.Instance?.ShowResourceWarning(
                    SpikeLocalization.Tr("MÀN CHƠI ĐÃ KHÓA", "STAGE LOCKED"),
                    err);
                return;
            }

            isMatchEntryLocked = true;
            if (startStageBtn != null) startStageBtn.interactable = false;
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Primary);

            // Tutorial stages transfer fast without Pre-Match OpponentReveal / VersusIntro sequence
            if (stg.isTutorialStage || SpikeSceneSlideTransition.ShouldUseImmediateFastPath())
            {
                SpikeMetaSession.LoadGameplayScene();
                return;
            }

            SpikePreMatchPresentationCoordinator coordinator = SpikePreMatchPresentationCoordinator.EnsureInstance();
            coordinator.RecordMatchValidated();

            PreMatchLockedContext lockedCtx = SpikePreMatchPresentationCoordinator.BuildLockedPvEContext(svc, stg);
            if (!coordinator.BeginPvESequence(lockedCtx, svc.BaseData))
            {
                isMatchEntryLocked = false;
                Refresh();
            }
        }
    }
}

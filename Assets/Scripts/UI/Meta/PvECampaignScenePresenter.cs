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
        public Text statusTagText;
        public SerializedStarRow starRow;
        public GameObject lockIconObj;
        public GameObject diamondBonusTagObj;
    }

    [DisallowMultipleComponent]
    public sealed class PvECampaignScenePresenter : MonoBehaviour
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
        private SpikeMetaDataService subscribedService;

        public CampaignStageTileRefs[] StageTiles => stageTiles;
        public Button OppDetailsBtn => oppDetailsBtn;
        public Button StartStageBtn => startStageBtn;
        public Button ModalCloseBtn => modalCloseBtn;
        public Button ModalCloseXBtn => modalCloseXBtn;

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
            subscribedService = SpikeMetaDataService.Instance;
            subscribedService.EnsureInitialized();
            subscribedService.OnPlayerDataChanged -= Refresh;
            subscribedService.OnPlayerDataChanged += Refresh;

            selectedStageIndex = ResolveInitialStageIndex(subscribedService);
            if (oppDetailsModalRoot != null) oppDetailsModalRoot.gameObject.SetActive(false);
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
                    tile.arenaPhotoImage.sprite = SpikeMetaVisualFactory.GetArenaSprite(stg.environment);
                    tile.arenaPhotoImage.color = unlocked
                        ? new Color(0.86f, 0.88f, 0.94f, 0.72f)
                        : new Color(0.14f, 0.16f, 0.20f, 0.45f);
                }
                if (tile.bossPreviewImage != null)
                {
                    tile.bossPreviewImage.sprite = SpikeMetaVisualFactory.GetCharacterPoseSprite(stg.opponentSpritePose);
                    tile.bossPreviewImage.color = unlocked
                        ? Color.white
                        : new Color(0.03f, 0.04f, 0.06f, 0.92f);
                }

                if (tile.background != null)
                {
                    tile.background.color = isSel
                        ? new Color(0.16f, 0.13f, 0.07f, 0.94f)
                        : (unlocked ? SpikeMetaVisualFactory.PanelCharcoalDeep : new Color(0.04f, 0.05f, 0.07f, 0.90f));
                }
                if (tile.border != null)
                {
                    tile.border.color = isSel
                        ? SpikeMetaVisualFactory.Gold
                        : (unlocked ? SpikeMetaVisualFactory.HairlineStrong : SpikeMetaVisualFactory.HairlineSoft);
                }

                if (tile.stageNumberText != null)
                {
                    tile.stageNumberText.text = $"{stg.stageNumber:00}";
                    tile.stageNumberText.color = isSel ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.TextPrimary;
                }
                if (tile.titleText != null)
                {
                    tile.titleText.text = unlocked ? stg.opponentName : "???";
                    tile.titleText.color = unlocked ? SpikeMetaVisualFactory.TextPrimary : SpikeMetaVisualFactory.TextMuted;
                }
                if (tile.statusTagText != null)
                {
                    tile.statusTagText.text = unlocked ? stg.DisplayOpponentClassCode : "???";
                    tile.statusTagText.color = unlocked ? SpikeMetaVisualFactory.Cyan : SpikeMetaVisualFactory.TextMuted;
                }
                tile.starRow.SetStars(unlocked ? stars : 0);
                if (tile.lockIconObj != null) tile.lockIconObj.SetActive(!unlocked);
                if (tile.diamondBonusTagObj != null)
                {
                    bool firstDiamondAvail = unlocked && (prog == null || !prog.threeStarDiamondClaimed);
                    tile.diamondBonusTagObj.SetActive(firstDiamondAvail);
                }
            }

            if (progressSummaryText != null)
            {
                progressSummaryText.text = $"STAGE <color=#F6F3EC>{unlockedCount}/{stages.Count}</color>   ·   <color=#F0B64C>{totalStars}/{stages.Count * 3} ★</color>";
            }

            StageProgressData selProg = svc.GetStageProgress(selectedStage.id);
            bool selUnlocked = selectedStageIndex == 0 || (selProg != null && selProg.unlocked);

            if (arenaBackdropImage != null)
            {
                arenaBackdropImage.sprite = SpikeMetaVisualFactory.GetArenaSprite(selUnlocked ? selectedStage.environment : "Gym");
            }

            BindRightDossier(svc, selectedStage, selProg, selUnlocked);
        }

        private void BindRightDossier(SpikeMetaDataService svc, StageBaseData stg, StageProgressData prog, bool unlocked)
        {
            if (!unlocked)
            {
                if (dossierStageCodeText != null) dossierStageCodeText.text = $"STAGE {stg.stageNumber:00}";
                if (dossierTitleText != null) dossierTitleText.text = "???";
                if (dossierEnvText != null) dossierEnvText.text = "LOCKED";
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

                if (oppSquareBorder != null) oppSquareBorder.color = SpikeMetaVisualFactory.HairlineSoft;
                if (oppAvatarImage != null)
                {
                    oppAvatarImage.sprite = SpikeMetaVisualFactory.GetCharacterPoseSprite("opponent");
                    oppAvatarImage.color = new Color(0.03f, 0.04f, 0.06f, 0.96f);
                }
                oppRarityBadge.Bind(svc.BaseData, "?");
                if (oppPositionText != null) oppPositionText.text = "???";
                if (oppNameText != null) oppNameText.text = "???";
                if (oppHeightText != null) oppHeightText.text = "??? CM";
                oppSymbolicPoolRing.BindSymbolicRatio(0f, SpikeMetaVisualFactory.TextMuted, mysteryLocked: true);
                SetBtPips(0, SpikeMetaVisualFactory.TextMuted);

                if (reward1StarText != null) reward1StarText.text = "1★  ·  ???";
                if (reward2StarText != null) reward2StarText.text = "2★  ·  ???";
                if (reward3StarText != null) reward3StarText.text = "3★  ·  ???";

                if (startStageBtn != null) startStageBtn.interactable = false;
                if (startStageBg != null) startStageBg.color = SpikeMetaVisualFactory.DisabledSurface;
                if (startStageLabel != null)
                {
                    startStageLabel.text = "LOCKED";
                    startStageLabel.color = SpikeMetaVisualFactory.TextMuted;
                }
                return;
            }

            if (dossierStageCodeText != null) dossierStageCodeText.text = $"STAGE {stg.stageNumber:00}";
            if (dossierTitleText != null) dossierTitleText.text = stg.title;
            if (dossierEnvText != null) dossierEnvText.text = stg.environment.ToUpperInvariant();

            ResolveDifficultyVisual(stg.difficulty, stg.stageNumber, out float diffRatio, out Color diffCol);
            if (difficultyValueText != null)
            {
                difficultyValueText.text = string.IsNullOrWhiteSpace(stg.difficulty) ? "NORMAL" : stg.difficulty.ToUpperInvariant();
                difficultyValueText.color = diffCol;
            }
            if (difficultyBarFill != null)
            {
                difficultyBarFill.rectTransform.anchorMax = new Vector2(diffRatio, 1f);
                difficultyBarFill.color = diffCol;
            }

            Color tierCol = SpikeMetaVisualFactory.ResolveRarityColor(svc.BaseData, stg.opponentRarity);
            if (oppSquareBorder != null) oppSquareBorder.color = new Color(tierCol.r, tierCol.g, tierCol.b, 0.72f);
            if (oppAvatarImage != null)
            {
                oppAvatarImage.sprite = SpikeMetaVisualFactory.GetCharacterPoseSprite(stg.opponentSpritePose);
                oppAvatarImage.color = Color.white;
            }
            oppRarityBadge.Bind(svc.BaseData, stg.opponentRarity);
            int heightCm = 176 + ((stg.stageNumber * 3 + stg.opponentJerseyNumber) % 21);
            if (oppPositionText != null) oppPositionText.text = $"{stg.DisplayOpponentClassCode}  ·  #{stg.opponentJerseyNumber:00}";
            if (oppNameText != null) oppNameText.text = stg.opponentName;
            if (oppHeightText != null) oppHeightText.text = $"{heightCm} CM";

            float avgStat = (stg.opponentAttack + stg.opponentDefense + stg.opponentSpeed + stg.opponentJump) * 0.25f;
            float symbolicUpgradeRatio = Mathf.Clamp01((avgStat - 65f) / 125f);
            int symbolicBt = Mathf.Clamp((stg.stageNumber - 1) * 5 / 7, 0, 5);
            oppSymbolicPoolRing.BindSymbolicRatio(Mathf.Max(0.14f, symbolicUpgradeRatio), tierCol, mysteryLocked: false);
            SetBtPips(symbolicBt, tierCol);

            bool claimed3 = prog != null && prog.threeStarDiamondClaimed;
            if (reward1StarText != null) reward1StarText.text = $"1★  <color=#F0B64C>+{stg.goldReward}G</color>";
            if (reward2StarText != null) reward2StarText.text = $"2★  <color=#63D297>+{stg.upgradeExpReward} EXP</color>";
            if (reward3StarText != null)
            {
                reward3StarText.text = claimed3
                    ? "3★  <color=#8A919B>✓</color>"
                    : $"3★  <color=#67B7E8>+{stg.firstThreeStarDiamonds} ◆</color>";
            }

            if (startStageBtn != null) startStageBtn.interactable = true;
            if (startStageBg != null) startStageBg.color = SpikeMetaVisualFactory.Gold;
            if (startStageLabel != null)
            {
                startStageLabel.text = "▶  PLAY";
                startStageLabel.color = SpikeMetaVisualFactory.TicketInk;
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
            if (d.Contains("easy") || stageNum <= 2)
            {
                ratio = 0.30f;
                color = SpikeMetaVisualFactory.Emerald;
            }
            else if (d.Contains("medium") || d.Contains("normal") || stageNum <= 4)
            {
                ratio = 0.58f;
                color = SpikeMetaVisualFactory.Cyan;
            }
            else if (d.Contains("hard") && stageNum <= 6)
            {
                ratio = 0.80f;
                color = SpikeMetaVisualFactory.Gold;
            }
            else
            {
                ratio = 1.00f;
                color = SpikeMetaVisualFactory.Crimson;
            }
        }

        // Persistent UnityEvent Methods
        public void OnSelectStageIndex(int index)
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            selectedStageIndex = index;
            Refresh();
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
                if (modalOppTitleText != null) modalOppTitleText.text = $"STAGE {stg.stageNumber:00}  ·  ???";
                if (modalOppSubText != null) modalOppSubText.text = "LOCKED";
                if (modalMysteryNoticeText != null)
                {
                    modalMysteryNoticeText.text = "???\nClear previous stage to unlock!";
                }
            }
            else
            {
                int symbolicBt = Mathf.Clamp((stg.stageNumber - 1) * 5 / 7, 0, 5);
                int heightCm = 176 + ((stg.stageNumber * 3 + stg.opponentJerseyNumber) % 21);
                if (modalOppTitleText != null) modalOppTitleText.text = $"{stg.opponentName}  [{stg.opponentRarity}]";
                if (modalOppSubText != null)
                {
                    modalOppSubText.text = $"{stg.DisplayOpponentClassCode}  ·  #{stg.opponentJerseyNumber:00}  ·  {heightCm} CM  ·  BT +{symbolicBt}";
                }
                modalAtkBar.Bind(stg.opponentAttack, 200);
                modalDefBar.Bind(stg.opponentDefense, 200);
                modalSpdBar.Bind(stg.opponentSpeed, 200);
                modalJmpBar.Bind(stg.opponentJump, 200);
            }

            oppDetailsModalRoot.SetAsLastSibling();
            oppDetailsModalRoot.gameObject.SetActive(true);
            oppDetailsModalAnimator?.PlayEntrance();
        }

        public void OnClickCloseOpponentDetails()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Back);
            if (oppDetailsModalRoot != null) oppDetailsModalRoot.gameObject.SetActive(false);
        }

        public void OnClickStartStage()
        {
            SpikeMetaDataService svc = subscribedService ?? SpikeMetaDataService.Instance;
            List<StageBaseData> stages = svc.BaseData.stages;
            if (stages == null || stages.Count == 0) return;

            StageBaseData stg = stages[Mathf.Clamp(selectedStageIndex, 0, stages.Count - 1)];
            if (!SpikeMetaSession.ConfigurePvEMatch(svc, stg.id, out string err))
            {
                SpikeSharedModalsPresenter.Instance?.ShowResourceWarning("STAGE LOCKED", err);
                return;
            }

            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Primary);
            SpikeMetaSession.LoadGameplayScene();
        }
    }
}

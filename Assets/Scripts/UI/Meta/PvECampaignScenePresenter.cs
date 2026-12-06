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
        private SpikeMetaDataService subscribedService;

        public CampaignStageTileRefs[] StageTiles => stageTiles;
        public Button OppDetailsBtn => oppDetailsBtn;
        public Button StartStageBtn => startStageBtn;
        public Button ModalCloseBtn => modalCloseBtn;
        public Button ModalCloseXBtn => modalCloseXBtn;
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

            selectedStageIndex = ResolveInitialStageIndex(subscribedService);
            if (oppDetailsModalRoot != null) oppDetailsModalRoot.gameObject.SetActive(false);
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
                    if (isSel)
                    {
                        tile.background.sprite = SpikeMetaVisualFactory.GetFiniSelectedAmberCardSprite();
                        tile.background.color = Color.white;
                        tile.background.pixelsPerUnitMultiplier = 1.45f;
                    }
                    else if (unlocked)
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
                    tile.border.color = new Color(1f, 1f, 1f, 0f);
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
                    tile.titleText.text = unlocked ? stg.opponentName : "???";
                    tile.titleText.alignment = unlocked ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
                    tile.titleText.color = unlocked ? SpikeMetaVisualFactory.TextPrimary : new Color32(128, 136, 148, 255);
                }

                Color stgRarCol = SpikeMetaVisualFactory.ResolveRarityColor(svc.BaseData, stg.opponentRarity);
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
                        string rarCode = string.IsNullOrWhiteSpace(stg.opponentRarity) ? "D" : stg.opponentRarity.Trim().ToUpperInvariant();
                        tile.statusTagText.text = $"{rarCode} · {stg.DisplayOpponentClassCode}";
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
                progressSummaryText.text = $"STAGE <color=#FCFAF5>{unlockedCount}/{stages.Count}</color>   ·   <color=#E5A93C>{totalStars}/{stages.Count * 3} ★</color>";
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

        private void BindRightDossier(SpikeMetaDataService svc, StageBaseData stg, StageProgressData prog, bool unlocked)
        {
            CharacterVisualProfile bossProfile = SpikeMetaVisualFactory.ResolveStageBossVisualProfile(svc.BaseData, stg);

            if (!unlocked)
            {
                if (dossierStageCodeText != null) dossierStageCodeText.text = $"<size=19>STAGE</size>\n{stg.stageNumber:00}";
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

                if (oppSquareBorder != null) oppSquareBorder.color = new Color(1f, 1f, 1f, 0.08f);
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
                    startStageLabel.text = "LOCKED";
                    startStageLabel.color = SpikeMetaVisualFactory.TextMuted;
                }
                return;
            }

            if (dossierStageCodeText != null) dossierStageCodeText.text = $"<size=19>STAGE</size>\n{stg.stageNumber:00}";
            if (dossierTitleText != null) dossierTitleText.text = stg.title.ToUpperInvariant();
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

            Color stageAura = Color.Lerp(bossProfile.spotlightAuraColor, diffCol, 0.35f);
            if (oppSquareBorder != null)
            {
                oppSquareBorder.color = new Color(stageAura.r, stageAura.g, stageAura.b, 0.44f);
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
                oppPositionText.text = $"{bossProfile.classFullLabel}  ·  {bossProfile.jerseyTag}";
                oppPositionText.color = Color.Lerp(stageAura, SpikeMetaVisualFactory.TextPrimary, 0.28f);
            }
            if (oppNameText != null) oppNameText.text = stg.opponentName;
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

            if (startStageBtn != null) startStageBtn.interactable = true;
            if (startStageBg != null)
            {
                startStageBg.sprite = SpikeMetaVisualFactory.GetFiniAmberButtonSprite();
                startStageBg.color = Color.white;
            }
            if (startStageLabel != null)
            {
                startStageLabel.text = "▶  PLAY";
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
            if (d.Contains("easy") || stageNum <= 2)
            {
                ratio = 0.30f;
                color = new Color32(106, 166, 136, 255); // Mineral Patina-Jade
            }
            else if (d.Contains("medium") || d.Contains("normal") || stageNum <= 4)
            {
                ratio = 0.58f;
                color = new Color32(126, 155, 181, 255); // Brushed Slate-Steel
            }
            else if (d.Contains("hard") && stageNum <= 6)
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
            bool changed = selectedStageIndex != index;
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            selectedStageIndex = index;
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
                if (modalOppTitleText != null) modalOppTitleText.text = $"STAGE {stg.stageNumber:00}  ·  ???";
                if (modalOppSubText != null) modalOppSubText.text = "LOCKED";
                if (modalMysteryNoticeText != null)
                {
                    modalMysteryNoticeText.text = "???\nClear previous stage to unlock!";
                }
            }
            else
            {
                CharacterVisualProfile bossProfile = SpikeMetaVisualFactory.ResolveStageBossVisualProfile(svc.BaseData, stg);
                int symbolicBt = Mathf.Clamp((stg.stageNumber - 1) * 5 / 7, 0, 5);
                int heightCm = 176 + ((stg.stageNumber * 3 + stg.opponentJerseyNumber) % 21);
                if (modalOppTitleText != null) modalOppTitleText.text = $"{stg.opponentName}  [{stg.opponentRarity}]";
                if (modalOppSubText != null)
                {
                    modalOppSubText.text = $"{bossProfile.classFullLabel}  ·  {bossProfile.jerseyTag}  ·  {heightCm} CM  ·  BT +{symbolicBt}";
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
            MetaModalEntranceAnimator.CloseModal(oppDetailsModalRoot, oppDetailsModalAnimator);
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

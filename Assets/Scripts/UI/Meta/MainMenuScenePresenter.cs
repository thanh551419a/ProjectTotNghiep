using System;
using System.Collections.Generic;
using Spike.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Spike.UI.Meta
{
    // =========================================================================
    // 1. MAIN MENU SCENE PRESENTER — v0.2.0 OPEN COURT HUB
    //    (Assets/Scenes/MainMenu.unity)
    //    >75% Vivid Open Court + Top-Left Featured S-Poster + Center Athlete
    //    + Compact Bottom-Right Corner Play Cluster (PvP + Stage Chip + Play)
    // =========================================================================
    [DisallowMultipleComponent]
    public sealed class MainMenuScenePresenter : MonoBehaviour
    {
        [Header("Core Scene Refs")]
        [SerializeField] private SpikeSceneRouter router;
        [SerializeField] private Image arenaBackdropImage;
        [SerializeField] private SerializedCharacterStageRig stageRig;

        [Header("Top-Left Featured S-Rank Poster (Opens Scouting)")]
        [SerializeField] private Button featuredPosterBtn;
        [SerializeField] private Image featuredPosterPoseImg;
        [SerializeField] private SerializedRarityBadge featuredPosterRarityBadge;
        [SerializeField] private Text featuredPosterNameText;
        [SerializeField] private Text featuredPosterSubText;

        [Header("Center Equipped Hero Identity Pill (Opens Roster)")]
        [SerializeField] private SerializedRarityBadge equippedRarityBadge;
        [SerializeField] private Text equippedNameText;
        [SerializeField] private GameObject equippedBtBadgeObj;
        [SerializeField] private Text equippedBtBadgeText;
        [SerializeField] private Text equippedMetaSubText;
        [SerializeField] private Text equippedStatsText;
        [SerializeField] private Button manageEquippedBtn;

        [Header("Bottom-Right Compact Corner Play Cluster")]
        [SerializeField] private Button stageChipBtn;
        [SerializeField] private Text playPvEStageSubText;
        [SerializeField] private SerializedStarRow playPvEStageStars;
        [SerializeField] private Button playPvETicketBtn;
        [SerializeField] private Button playPvPCardBtn;
        [SerializeField] private Text playPvPStakeBadgeText;

        [Header("Top-Dock Navigation Refs (Persistent UnityEvents)")]
        [SerializeField] private Button shopScoutingBtn;
        [SerializeField] private Text shopDiamondHintText;
        [SerializeField] private Button playerManagementBtn;
        [SerializeField] private Text playerOwnedHintText;
        [SerializeField] private Button inventoryVaultBtn;
        [SerializeField] private Text inventoryStonesHintText;

        private SpikeMetaDataService subscribedService;
        private string lastBoundEquippedCharacterId;

        public Button FeaturedPosterBtn => featuredPosterBtn;
        public Button ManageEquippedBtn => manageEquippedBtn;
        public Button StageChipBtn => stageChipBtn;
        public Button PlayPvETicketBtn => playPvETicketBtn;
        public Button PlayPvPCardBtn => playPvPCardBtn;
        public Button ShopScoutingBtn => shopScoutingBtn;
        public Button PlayerManagementBtn => playerManagementBtn;
        public Button InventoryVaultBtn => inventoryVaultBtn;

        public void AssignEditorReferences(
            SpikeSceneRouter sceneRouter,
            Image arenaBg,
            SerializedCharacterStageRig rig,
            Button posterBtn,
            Image posterPose,
            SerializedRarityBadge posterRar,
            Text posterName,
            Text posterSub,
            SerializedRarityBadge rarBadge,
            Text eqName,
            GameObject btObj,
            Text btTxt,
            Text eqSub,
            Text eqStats,
            Button manageBtn,
            Button stgChipBtn,
            Text pveSub,
            SerializedStarRow pveStars,
            Button pveBtn,
            Button pvpBtn,
            Text pvpBadge,
            Button shopBtn,
            Text shopHint,
            Button rosterBtn,
            Text rosterHint,
            Button invBtn,
            Text invHint)
        {
            router = sceneRouter;
            arenaBackdropImage = arenaBg;
            stageRig = rig;
            featuredPosterBtn = posterBtn;
            featuredPosterPoseImg = posterPose;
            featuredPosterRarityBadge = posterRar;
            featuredPosterNameText = posterName;
            featuredPosterSubText = posterSub;
            equippedRarityBadge = rarBadge;
            equippedNameText = eqName;
            equippedBtBadgeObj = btObj;
            equippedBtBadgeText = btTxt;
            equippedMetaSubText = eqSub;
            equippedStatsText = eqStats;
            manageEquippedBtn = manageBtn;
            stageChipBtn = stgChipBtn;
            playPvEStageSubText = pveSub;
            playPvEStageStars = pveStars;
            playPvETicketBtn = pveBtn;
            playPvPCardBtn = pvpBtn;
            playPvPStakeBadgeText = pvpBadge;
            shopScoutingBtn = shopBtn;
            shopDiamondHintText = shopHint;
            playerManagementBtn = rosterBtn;
            playerOwnedHintText = rosterHint;
            inventoryVaultBtn = invBtn;
            inventoryStonesHintText = invHint;
        }

        private void OnEnable()
        {
            subscribedService = SpikeMetaDataService.Instance;
            subscribedService.EnsureInitialized();
            subscribedService.OnPlayerDataChanged -= Refresh;
            subscribedService.OnPlayerDataChanged += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            lastBoundEquippedCharacterId = null;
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
                arenaBackdropImage.sprite = SpikeMetaVisualFactory.GetFiniNightSpotlightArenaSprite();
                arenaBackdropImage.color = Color.white;
            }

            // 1. Bind Featured S-Rank Poster (Top-Left)
            CharacterBaseData featuredAce = FindFeaturedBannerCharacter(svc);
            if (featuredAce != null)
            {
                CharacterVisualProfile featProfile = SpikeMetaVisualFactory.ResolveCharacterVisualProfile(svc.BaseData, featuredAce, slotSalt: 0);
                if (featuredPosterPoseImg != null)
                {
                    featuredPosterPoseImg.sprite = featProfile.portraitSprite;
                    featuredPosterPoseImg.color = featProfile.spriteAtmosphereTint;
                    SpikeMetaVisualFactory.EnsureBacklitPortraitAura(featuredPosterPoseImg, featProfile.spotlightAuraColor, 0.30f);
                }
                if (featuredPosterRarityBadge.background != null)
                {
                    featuredPosterRarityBadge.Bind(svc.BaseData, featuredAce.rarity);
                }
                if (featuredPosterNameText != null)
                {
                    featuredPosterNameText.text = featuredAce.name;
                }
                if (featuredPosterSubText != null)
                {
                    featuredPosterSubText.text = $"{featProfile.classCode}  ·  {featProfile.jerseyTag}  ·  SCOUT ›";
                }
            }

            // 2. Bind Center Equipped Athlete with Dynamic CharacterVisualProfile + Identity Plaque
            OwnedCharacterData eqOwned = svc.GetEquippedOwnedCharacter();
            CharacterBaseData eqBase = svc.GetEquippedBaseCharacter();
            CharacterVisualProfile eqProfile = SpikeMetaVisualFactory.ResolveCharacterVisualProfile(svc.BaseData, eqBase);
            SpikeMetaVisualFactory.ApplyCharacterStageRigProfile(stageRig, in eqProfile, showWatermark: true, dimmedLocked: false);
            if (stageRig.floorTapeLine != null)
            {
                stageRig.floorTapeLine.gameObject.SetActive(false);
            }

            string curEqId = eqBase != null ? eqBase.id : null;
            if (!string.IsNullOrEmpty(lastBoundEquippedCharacterId) &&
                !string.Equals(lastBoundEquippedCharacterId, curEqId, StringComparison.Ordinal) &&
                stageRig.radialHalo != null)
            {
                NightTicketUiMotion.PlayGraphicAuraPulse(
                    stageRig.radialHalo,
                    eqProfile.spotlightAuraColor,
                    0.12f,
                    0.52f,
                    eqProfile.spotlightAuraColor.a,
                    0.90f,
                    1.14f,
                    1f,
                    0.32f);
            }
            lastBoundEquippedCharacterId = curEqId;

            if (eqBase != null && eqOwned != null)
            {
                if (equippedRarityBadge.background != null)
                {
                    equippedRarityBadge.Bind(svc.BaseData, eqBase.rarity);
                }
                if (equippedNameText != null)
                {
                    equippedNameText.text = eqBase.name;
                }
                if (equippedBtBadgeObj != null)
                {
                    equippedBtBadgeObj.SetActive(eqOwned.breakthroughTier > 0);
                }
                if (equippedBtBadgeText != null)
                {
                    equippedBtBadgeText.text = $"+{eqOwned.breakthroughTier}";
                }
                if (equippedMetaSubText != null)
                {
                    equippedMetaSubText.text = $"{eqProfile.classFullLabel}  ·  {eqProfile.jerseyTag}  ·  LV.{eqOwned.level:00}  ·  <color=#E5A93C>OVR {eqOwned.Overall}</color>";
                }
                if (equippedStatsText != null)
                {
                    equippedStatsText.text = $"ATK {eqOwned.attack}  DEF {eqOwned.defense}  SPD {eqOwned.speed}  JMP {eqOwned.jump}";
                }
            }

            // 3. Bind Bottom-Right Stage Chip & PvP Stake Badge (Zero banned electric cyan!)
            StageBaseData highestStage = FindHighestUnlockedStage(svc);
            if (highestStage != null)
            {
                StageProgressData stgProg = svc.GetStageProgress(highestStage.id);
                int stars = stgProg != null ? stgProg.bestStars : 0;
                if (playPvEStageSubText != null)
                {
                    playPvEStageSubText.text = $"STAGE {highestStage.stageNumber:00}";
                }
                playPvEStageStars.SetStars(stars);
            }

            if (playPvPStakeBadgeText != null)
            {
                playPvPStakeBadgeText.text = string.Empty;
                playPvPStakeBadgeText.gameObject.SetActive(false);
            }
            if (playPvETicketBtn != null)
            {
                Transform playLblTf = playPvETicketBtn.transform.Find("PlayLabel");
                if (playLblTf != null)
                {
                    Text playLblTxt = playLblTf.GetComponent<Text>();
                    if (playLblTxt != null) playLblTxt.text = "PvE";
                }
            }
        }

        private static CharacterBaseData FindFeaturedBannerCharacter(SpikeMetaDataService svc)
        {
            List<CharacterBaseData> list = svc?.BaseData?.characters;
            if (list == null || list.Count == 0) return null;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (list[i] != null && string.Equals(list[i].rarity, "S", StringComparison.OrdinalIgnoreCase))
                    return list[i];
            }
            return list[list.Count - 1];
        }

        private static StageBaseData FindHighestUnlockedStage(SpikeMetaDataService svc)
        {
            if (svc?.BaseData?.stages == null || svc.BaseData.stages.Count == 0) return null;
            StageBaseData best = svc.BaseData.stages[0];
            for (int i = 0; i < svc.BaseData.stages.Count; i++)
            {
                StageBaseData s = svc.BaseData.stages[i];
                if (s == null) continue;
                StageProgressData prog = svc.GetStageProgress(s.id);
                if (prog != null && prog.unlocked) best = s;
            }
            return best;
        }

        // Persistent UnityEvent Methods
        public void OnClickPlayPvE()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Primary);
            if (router != null) router.OpenPvECampaign();
            else SpikeSceneRouter.NavigateToScene(SpikeMetaSession.PvECampaignSceneName, true, true);
        }

        public void OnClickPlayPvP()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Primary);
            if (router != null) router.OpenPvPArena();
            else SpikeSceneRouter.NavigateToScene(SpikeMetaSession.PvPArenaSceneName, true, true);
        }

        public void OnClickShopScouting()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            if (router != null) router.OpenShopScouting();
            else SpikeSceneRouter.NavigateToScene(SpikeMetaSession.ShopScoutingSceneName, true, true);
        }

        public void OnClickPlayerManagement()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            if (router != null) router.OpenPlayerManagement();
            else SpikeSceneRouter.NavigateToScene(SpikeMetaSession.PlayerManagementSceneName, true, true);
        }

        public void OnClickManageEquipped()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            string eqId = SpikeMetaDataService.Instance.PlayerData.equippedCharacterId;
            SpikeMetaSession.SelectedCharacterId = eqId;
            if (router != null) router.OpenPlayerManagementForCharacter(eqId);
            else SpikeSceneRouter.NavigateToScene(SpikeMetaSession.PlayerManagementSceneName, true, true);
        }

        public void OnClickInventoryVault()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            if (router != null) router.OpenInventoryVault();
            else SpikeSceneRouter.NavigateToScene(SpikeMetaSession.InventoryVaultSceneName, true, true);
        }

        public void OnClickRequestExitGame()
        {
            if (router != null)
            {
                router.PromptExitGame();
                return;
            }
            SpikeSceneRouter activeRouter = SpikeSceneRouter.Instance ?? FindAnyObjectByType<SpikeSceneRouter>();
            if (activeRouter != null)
            {
                activeRouter.PromptExitGame();
                return;
            }
            SpikeSharedModalsPresenter.Instance?.ShowConfirmModal(
                SpikeSceneRouter.ExitGameDialogTitle,
                SpikeSceneRouter.ExitGameDialogBody,
                SpikeSceneRouter.ExitGameConfirmLabel,
                Application.Quit);
        }
    }
}

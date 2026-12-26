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
        public const string InteractiveTutorialButtonName = "Btn_InteractiveTutorial";
        public const string InteractiveTutorialButtonLabel = "HUẤN LUYỆN / TUTORIAL";
        private static readonly Vector3[] SharedWorldCorners = new Vector3[4];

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
        private SpikeSettingsService subscribedSettings;
        private string lastBoundEquippedCharacterId;
        private RectTransform interactiveTutorialBtnRoot;
        private Button interactiveTutorialBtn;
        private Image interactiveTutorialBtnBg;
        private GameObject interactiveTutorialNewBadgeObj;

        public Button FeaturedPosterBtn => featuredPosterBtn;
        public Image FeaturedPosterPoseImg => featuredPosterPoseImg;
        public SerializedCharacterStageRig StageRig => stageRig;
        public Button ManageEquippedBtn => manageEquippedBtn;
        public Button StageChipBtn => stageChipBtn;
        public Button PlayPvETicketBtn => playPvETicketBtn;
        public Button PlayPvPCardBtn => playPvPCardBtn;
        public Button ShopScoutingBtn => shopScoutingBtn;
        public Button PlayerManagementBtn => playerManagementBtn;
        public Button InventoryVaultBtn => inventoryVaultBtn;
        public Button InteractiveTutorialBtn => interactiveTutorialBtn;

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

            subscribedSettings = SpikeSettingsService.Instance;
            if (subscribedSettings != null)
            {
                subscribedSettings.OnLanguageChanged -= HandleLanguageChanged;
                subscribedSettings.OnLanguageChanged += HandleLanguageChanged;
            }
            Refresh();
        }

        private void OnDisable()
        {
            lastBoundEquippedCharacterId = null;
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
                    featuredPosterPoseImg.preserveAspect = true;
                    RectTransform pRt = featuredPosterPoseImg.rectTransform;
                    pRt.anchorMin = new Vector2(0.68f, 0.04f);
                    pRt.anchorMax = new Vector2(0.99f, 0.96f);
                    pRt.offsetMin = Vector2.zero;
                    pRt.offsetMax = Vector2.zero;
                    SpikeMetaVisualFactory.EnsureBacklitPortraitAura(featuredPosterPoseImg, featProfile.spotlightAuraColor, 0.30f);
                }
                if (featuredPosterRarityBadge.background != null)
                {
                    featuredPosterRarityBadge.Bind(svc.BaseData, featuredAce.rarity);
                }
                if (featuredPosterNameText != null)
                {
                    featuredPosterNameText.text = featuredAce.name;
                    featuredPosterNameText.alignment = TextAnchor.MiddleLeft;
                    featuredPosterNameText.horizontalOverflow = HorizontalWrapMode.Wrap;
                    featuredPosterNameText.verticalOverflow = VerticalWrapMode.Truncate;
                    featuredPosterNameText.resizeTextForBestFit = true;
                    featuredPosterNameText.resizeTextMinSize = 15;
                    featuredPosterNameText.resizeTextMaxSize = 26;
                    RectTransform nRt = featuredPosterNameText.rectTransform;
                    nRt.anchorMin = new Vector2(0.23f, 0.50f);
                    nRt.anchorMax = new Vector2(0.65f, 0.88f);
                    nRt.offsetMin = Vector2.zero;
                    nRt.offsetMax = Vector2.zero;
                }
                if (featuredPosterSubText != null)
                {
                    string featRole = SpikeLocalization.IsEnglish
                        ? featProfile.classCode
                        : SpikeLocalization.LocalizeClassFullLabel(featProfile.classCode, featProfile.classCode);
                    featuredPosterSubText.text = $"{featRole} · {featProfile.jerseyTag} · {SpikeLocalization.ScoutLinkLabel}";
                    featuredPosterSubText.alignment = TextAnchor.MiddleLeft;
                    featuredPosterSubText.horizontalOverflow = HorizontalWrapMode.Wrap;
                    featuredPosterSubText.verticalOverflow = VerticalWrapMode.Truncate;
                    featuredPosterSubText.resizeTextForBestFit = true;
                    featuredPosterSubText.resizeTextMinSize = 10;
                    featuredPosterSubText.resizeTextMaxSize = 16;
                    RectTransform sRt = featuredPosterSubText.rectTransform;
                    sRt.anchorMin = new Vector2(0.23f, 0.16f);
                    sRt.anchorMax = new Vector2(0.65f, 0.50f);
                    sRt.offsetMin = Vector2.zero;
                    sRt.offsetMax = Vector2.zero;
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
                    string conciseEnRole = string.Equals(eqProfile.classCode, "MB", StringComparison.OrdinalIgnoreCase)
                        ? "MIDDLE BLOCKER"
                        : (string.Equals(eqProfile.classCode, "Se", StringComparison.OrdinalIgnoreCase) ? "SETTER" : "WING SPIKER");
                    string localizedClass = SpikeLocalization.IsEnglish
                        ? conciseEnRole
                        : SpikeLocalization.LocalizeClassFullLabel(eqProfile.classCode, conciseEnRole);
                    string lvStr = SpikeLocalization.Tr($"CẤP {eqOwned.level:00}", $"LV.{eqOwned.level:00}");
                    string ovrStr = SpikeLocalization.Tr($"TỔNG {eqOwned.Overall}", $"OVR {eqOwned.Overall}");
                    equippedMetaSubText.text = $"{localizedClass} · {eqProfile.jerseyTag} · {lvStr} · <color=#E5A93C>{ovrStr}</color>";
                    equippedMetaSubText.horizontalOverflow = HorizontalWrapMode.Wrap;
                    equippedMetaSubText.verticalOverflow = VerticalWrapMode.Truncate;
                    equippedMetaSubText.resizeTextForBestFit = true;
                    equippedMetaSubText.resizeTextMinSize = 12;
                    equippedMetaSubText.resizeTextMaxSize = 20;
                    RectTransform subRt = equippedMetaSubText.rectTransform;
                    if (subRt.offsetMax.x > -52f)
                    {
                        subRt.offsetMax = new Vector2(-52f, subRt.offsetMax.y);
                    }
                }
                if (equippedStatsText != null)
                {
                    equippedStatsText.text = SpikeLocalization.IsEnglish
                        ? $"ATK {eqOwned.attack}  DEF {eqOwned.defense}  SPD {eqOwned.speed}  JMP {eqOwned.jump}"
                        : $"CÔNG {eqOwned.attack}  THỦ {eqOwned.defense}  TỐC {eqOwned.speed}  NHẢY {eqOwned.jump}";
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
                    playPvEStageSubText.text = $"{SpikeLocalization.StageLabel} {highestStage.stageNumber:00}";
                }
                playPvEStageStars.SetStars(stars);
            }

            if (playPvPStakeBadgeText != null)
            {
                playPvPStakeBadgeText.text = string.Empty;
                playPvPStakeBadgeText.gameObject.SetActive(false);
            }
            bool isEn = SpikeLocalization.IsEnglish;
            if (playPvETicketBtn != null)
            {
                RectTransform playIconRt = playPvETicketBtn.transform.Find("PlayIcon") as RectTransform;
                if (playIconRt != null)
                {
                    playIconRt.anchorMin = new Vector2(0f, 0.54f);
                    playIconRt.anchorMax = new Vector2(0f, 0.54f);
                    playIconRt.pivot = new Vector2(0f, 0.5f);
                    playIconRt.sizeDelta = isEn ? new Vector2(38f, 38f) : new Vector2(32f, 32f);
                    playIconRt.anchoredPosition = isEn ? new Vector2(78f, 2f) : new Vector2(22f, 2f);
                }

                Transform playLblTf = playPvETicketBtn.transform.Find("PlayLabel");
                if (playLblTf != null)
                {
                    Text playLblTxt = playLblTf.GetComponent<Text>();
                    if (playLblTxt != null)
                    {
                        playLblTxt.text = SpikeLocalization.CampaignShortLabel;
                        playLblTxt.alignment = isEn ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
                        playLblTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
                        playLblTxt.verticalOverflow = VerticalWrapMode.Truncate;
                        playLblTxt.resizeTextForBestFit = true;
                        playLblTxt.resizeTextMinSize = 20;
                        playLblTxt.resizeTextMaxSize = isEn ? 52 : 34;
                        playLblTxt.rectTransform.anchorMin = new Vector2(0f, 0.14f);
                        playLblTxt.rectTransform.anchorMax = new Vector2(1f, 0.96f);
                        playLblTxt.rectTransform.offsetMin = isEn ? new Vector2(130f, 4f) : new Vector2(60f, 4f);
                        playLblTxt.rectTransform.offsetMax = isEn ? new Vector2(-20f, 0f) : new Vector2(-16f, 0f);
                    }
                }
            }
            if (playPvPCardBtn != null)
            {
                RectTransform swordsIconRt = playPvPCardBtn.transform.Find("SwordsIcon") as RectTransform;
                if (swordsIconRt != null)
                {
                    if (isEn)
                    {
                        swordsIconRt.anchorMin = new Vector2(0f, 0.54f);
                        swordsIconRt.anchorMax = new Vector2(0f, 0.54f);
                        swordsIconRt.pivot = new Vector2(0f, 0.5f);
                        swordsIconRt.sizeDelta = new Vector2(38f, 38f);
                        swordsIconRt.anchoredPosition = new Vector2(30f, 2f);
                    }
                    else
                    {
                        swordsIconRt.anchorMin = new Vector2(0.5f, 0.72f);
                        swordsIconRt.anchorMax = new Vector2(0.5f, 0.72f);
                        swordsIconRt.pivot = new Vector2(0.5f, 0.5f);
                        swordsIconRt.sizeDelta = new Vector2(30f, 30f);
                        swordsIconRt.anchoredPosition = Vector2.zero;
                    }
                }

                Text[] pvpTexts = playPvPCardBtn.GetComponentsInChildren<Text>(true);
                for (int i = 0; i < pvpTexts.Length; i++)
                {
                    Text t = pvpTexts[i];
                    if (t == null || ReferenceEquals(t, playPvPStakeBadgeText)) continue;
                    string cur = (t.text ?? string.Empty).Trim();
                    if (string.Equals(t.gameObject.name, "PvPTitle", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(cur, "PvP", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(cur, "PVP ARENA", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(cur, "ĐẤU TRƯỜNG", StringComparison.OrdinalIgnoreCase))
                    {
                        t.text = SpikeLocalization.PvpArenaShortLabel;
                        t.alignment = isEn ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
                        t.horizontalOverflow = HorizontalWrapMode.Wrap;
                        t.verticalOverflow = VerticalWrapMode.Truncate;
                        t.resizeTextForBestFit = true;
                        t.resizeTextMinSize = 17;
                        t.resizeTextMaxSize = isEn ? 42 : 25;
                        t.rectTransform.anchorMin = isEn ? new Vector2(0f, 0.14f) : new Vector2(0f, 0.12f);
                        t.rectTransform.anchorMax = isEn ? new Vector2(1f, 0.94f) : new Vector2(1f, 0.56f);
                        t.rectTransform.offsetMin = isEn ? new Vector2(78f, 2f) : new Vector2(10f, 0f);
                        t.rectTransform.offsetMax = isEn ? new Vector2(-16f, 0f) : new Vector2(-10f, 0f);
                        break;
                    }
                }
            }

            // 4. Tutorial is now the first 3 PvE Campaign stages (hide any legacy MainMenu tutorial button without spawning one)
            HideLegacyInteractiveTutorialButtonIfPresent();

            // 5. Attach standalone MainMenu idle liveliness & check Daily Gift popup eligibility
            if (Application.isPlaying)
            {
                MainMenuAmbientMotion.AttachOrRefresh(this);
                SpikeDailyGiftModal.TryShowIfEligible();
            }
        }

        private void HideLegacyInteractiveTutorialButtonIfPresent()
        {
            if (interactiveTutorialBtn != null && interactiveTutorialBtn.gameObject.activeSelf)
            {
                interactiveTutorialBtn.gameObject.SetActive(false);
            }
            if (interactiveTutorialBtnRoot != null && interactiveTutorialBtnRoot.gameObject.activeSelf)
            {
                interactiveTutorialBtnRoot.gameObject.SetActive(false);
            }

            RectTransform hostRt = ResolveMainMenuOverlayHost();
            if (hostRt != null)
            {
                Transform existing = hostRt.Find(InteractiveTutorialButtonName);
                if (existing != null && existing.gameObject.activeSelf)
                {
                    existing.gameObject.SetActive(false);
                }
            }
        }

        private void EnsureInteractiveTutorialButton()
        {
            if (interactiveTutorialBtn != null && interactiveTutorialBtnRoot != null) return;

            RectTransform hostRt = ResolveMainMenuOverlayHost();
            if (hostRt == null) return;

            Transform existing = hostRt.Find(InteractiveTutorialButtonName);
            if (existing != null)
            {
                interactiveTutorialBtnRoot = existing as RectTransform;
                interactiveTutorialBtn = existing.GetComponent<Button>();
                interactiveTutorialBtnBg = existing.GetComponent<Image>();
                Transform badgeTr = existing.Find("Badge_TutorialNew");
                if (badgeTr != null) interactiveTutorialNewBadgeObj = badgeTr.gameObject;
                if (interactiveTutorialBtn != null)
                {
                    interactiveTutorialBtn.onClick.RemoveListener(OnClickInteractiveTutorial);
                    interactiveTutorialBtn.onClick.AddListener(OnClickInteractiveTutorial);
                }
                return;
            }

            Font resolvedFont = ResolveMenuFont();
            var btnGo = new GameObject(
                InteractiveTutorialButtonName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(Outline),
                typeof(Button),
                typeof(LayoutElement));
            btnGo.layer = hostRt.gameObject.layer;

            interactiveTutorialBtnRoot = btnGo.GetComponent<RectTransform>();
            interactiveTutorialBtnRoot.SetParent(hostRt, false);
            interactiveTutorialBtnRoot.anchorMin = new Vector2(1f, 0f);
            interactiveTutorialBtnRoot.anchorMax = new Vector2(1f, 0f);
            interactiveTutorialBtnRoot.pivot = new Vector2(1f, 0f);
            interactiveTutorialBtnRoot.sizeDelta = new Vector2(304f, 56f);
            interactiveTutorialBtnRoot.anchoredPosition = ComputeTutorialButtonBottomRightOffset(hostRt);

            LayoutElement le = btnGo.GetComponent<LayoutElement>();
            le.ignoreLayout = true;

            interactiveTutorialBtnBg = btnGo.GetComponent<Image>();
            interactiveTutorialBtnBg.sprite = SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite();
            interactiveTutorialBtnBg.type = Image.Type.Sliced;
            interactiveTutorialBtnBg.pixelsPerUnitMultiplier = 1.65f;
            interactiveTutorialBtnBg.color = Color.white;
            interactiveTutorialBtnBg.raycastTarget = true;

            Outline outline = btnGo.GetComponent<Outline>();
            outline.effectColor = SpikeMetaVisualFactory.HairlineGoldSubtle;
            outline.effectDistance = new Vector2(1f, -1f);

            interactiveTutorialBtn = btnGo.GetComponent<Button>();
            interactiveTutorialBtn.targetGraphic = interactiveTutorialBtnBg;
            interactiveTutorialBtn.onClick.AddListener(OnClickInteractiveTutorial);

            var lblGo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            lblGo.layer = btnGo.layer;
            RectTransform lblRt = lblGo.GetComponent<RectTransform>();
            lblRt.SetParent(interactiveTutorialBtnRoot, false);
            lblRt.anchorMin = Vector2.zero;
            lblRt.anchorMax = Vector2.one;
            lblRt.offsetMin = new Vector2(14f, 4f);
            lblRt.offsetMax = new Vector2(-14f, -4f);

            Text lbl = lblGo.GetComponent<Text>();
            lbl.font = resolvedFont;
            lbl.fontStyle = FontStyle.Bold;
            lbl.fontSize = 18;
            lbl.resizeTextForBestFit = true;
            lbl.resizeTextMinSize = 13;
            lbl.resizeTextMaxSize = 18;
            lbl.alignment = TextAnchor.MiddleCenter;
            lbl.color = SpikeMetaVisualFactory.TextPrimary;
            lbl.text = InteractiveTutorialButtonLabel;
            lbl.raycastTarget = false;

            // Top-Right Gold "NEW" Badge when tutorial not yet completed
            var badgeGo = new GameObject("Badge_TutorialNew", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            badgeGo.layer = btnGo.layer;
            RectTransform badgeRt = badgeGo.GetComponent<RectTransform>();
            badgeRt.SetParent(interactiveTutorialBtnRoot, false);
            badgeRt.anchorMin = new Vector2(1f, 1f);
            badgeRt.anchorMax = new Vector2(1f, 1f);
            badgeRt.pivot = new Vector2(1f, 0.5f);
            badgeRt.anchoredPosition = new Vector2(-8f, 2f);
            badgeRt.sizeDelta = new Vector2(58f, 22f);

            Image badgeImg = badgeGo.GetComponent<Image>();
            badgeImg.sprite = SpikeMetaVisualFactory.GetFiniGoldPatchSprite();
            badgeImg.type = Image.Type.Sliced;
            badgeImg.color = Color.white;
            badgeImg.raycastTarget = false;

            var badgeTxtGo = new GameObject("NewText", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            badgeTxtGo.layer = btnGo.layer;
            RectTransform badgeTxtRt = badgeTxtGo.GetComponent<RectTransform>();
            badgeTxtRt.SetParent(badgeRt, false);
            badgeTxtRt.anchorMin = Vector2.zero;
            badgeTxtRt.anchorMax = Vector2.one;
            badgeTxtRt.offsetMin = Vector2.zero;
            badgeTxtRt.offsetMax = Vector2.zero;

            Text badgeTxt = badgeTxtGo.GetComponent<Text>();
            badgeTxt.font = resolvedFont;
            badgeTxt.fontStyle = FontStyle.Bold;
            badgeTxt.fontSize = 13;
            badgeTxt.alignment = TextAnchor.MiddleCenter;
            badgeTxt.color = SpikeMetaVisualFactory.TicketInk;
            badgeTxt.text = "NEW";
            badgeTxt.raycastTarget = false;

            interactiveTutorialNewBadgeObj = badgeGo;
        }

        private void RefreshInteractiveTutorialButtonVisual(SpikeMetaDataService svc)
        {
            if (interactiveTutorialBtnRoot == null) return;
            bool showNew = svc != null && svc.CurrentSave != null && !svc.CurrentSave.hasCompletedTutorial;
            if (interactiveTutorialNewBadgeObj != null && interactiveTutorialNewBadgeObj.activeSelf != showNew)
            {
                interactiveTutorialNewBadgeObj.SetActive(showNew);
            }
            if (interactiveTutorialBtnBg != null)
            {
                interactiveTutorialBtnBg.sprite = showNew
                    ? SpikeMetaVisualFactory.GetFiniSelectedAmberCardSprite()
                    : SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite();
            }
        }

        private RectTransform ResolveMainMenuOverlayHost()
        {
            if (playPvETicketBtn != null && featuredPosterBtn != null)
            {
                var ancestors = new HashSet<Transform>();
                Transform cur = featuredPosterBtn.transform.parent;
                while (cur != null)
                {
                    ancestors.Add(cur);
                    cur = cur.parent;
                }
                Transform probe = playPvETicketBtn.transform.parent;
                while (probe != null)
                {
                    if (ancestors.Contains(probe) && probe is RectTransform commonRt)
                    {
                        return commonRt;
                    }
                    probe = probe.parent;
                }
            }
            if (playPvETicketBtn != null && playPvETicketBtn.transform.parent is RectTransform pRt)
            {
                if (pRt.parent is RectTransform gpRt && gpRt.GetComponent<Canvas>() == null)
                {
                    return gpRt;
                }
                return pRt;
            }
            Canvas parentCanvas = GetComponentInParent<Canvas>();
            if (parentCanvas != null) return parentCanvas.transform as RectTransform;
            return transform as RectTransform;
        }

        private Vector2 ComputeTutorialButtonBottomRightOffset(RectTransform hostRt)
        {
            const float DefaultRightInset = -44f;
            const float DefaultBottomOffset = 284f;
            if (hostRt == null || hostRt.rect.height <= 100f)
            {
                return new Vector2(DefaultRightInset, DefaultBottomOffset);
            }

            float hostBottomY = hostRt.rect.yMin;
            float hostRightX = hostRt.rect.xMax;
            float maxClusterTopFromBottom = 0f;
            float rightMostEdgeFromRight = DefaultRightInset;
            bool measuredAny = false;

            Button[] clusterButtons = { playPvETicketBtn, playPvPCardBtn, stageChipBtn };
            for (int i = 0; i < clusterButtons.Length; i++)
            {
                if (clusterButtons[i] == null) continue;
                RectTransform rt = clusterButtons[i].transform as RectTransform;
                if (rt == null || rt.rect.height <= 1f) continue;

                rt.GetWorldCorners(SharedWorldCorners);
                for (int c = 0; c < 4; c++)
                {
                    Vector3 local = hostRt.InverseTransformPoint(SharedWorldCorners[c]);
                    float fromBottom = local.y - hostBottomY;
                    if (fromBottom > maxClusterTopFromBottom)
                    {
                        maxClusterTopFromBottom = fromBottom;
                    }
                    float fromRight = local.x - hostRightX;
                    if (!measuredAny || fromRight > rightMostEdgeFromRight)
                    {
                        rightMostEdgeFromRight = fromRight;
                    }
                }
                measuredAny = true;
            }

            if (!measuredAny)
            {
                return new Vector2(DefaultRightInset, DefaultBottomOffset);
            }

            float resolvedX = Mathf.Clamp(rightMostEdgeFromRight, -80f, -24f);
            float resolvedY = Mathf.Clamp(maxClusterTopFromBottom + 16f, 256f, 430f);
            return new Vector2(resolvedX, resolvedY);
        }

        private Font ResolveMenuFont()
        {
            if (equippedNameText != null && equippedNameText.font != null) return equippedNameText.font;
            if (playPvEStageSubText != null && playPvEStageSubText.font != null) return playPvEStageSubText.font;
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        private static CharacterBaseData FindFeaturedBannerCharacter(SpikeMetaDataService svc)
        {
            List<CharacterBaseData> list = svc?.BaseData?.characters;
            if (list == null || list.Count == 0) return null;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (list[i] != null && string.Equals(list[i].rarity, "SS", StringComparison.OrdinalIgnoreCase))
                    return list[i];
            }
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

        public void OnClickInteractiveTutorial()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Primary);
            SpikeMetaSession.LaunchInteractiveTutorial(0, MetaReturnPanel.Home);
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

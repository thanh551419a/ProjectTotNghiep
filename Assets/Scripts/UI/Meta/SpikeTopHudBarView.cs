using System;
using System.Collections.Generic;
using Spike.Meta;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Spike.UI.Meta
{
    /// <summary>
    /// v0.2.0 Floating Transparent Top HUD:
    /// - Left: Home Account Level Circle + EXP bar OR compact Pill Back Button + Scene Tag
    /// - Center: 4-Icon Floating Dock (Home, Scouting, Players w/ owned pip, Bag w/ stone pip + gold active bar)
    /// - Right: EXP, Gold, Diamond pills + Circular Gear Settings button (zero verbose text)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SpikeTopHudBarView : MonoBehaviour
    {
        [Header("Mode Configuration")]
        [SerializeField] private bool isHomeHeader;
        [SerializeField] private string configuredTitle = "HOME";

        [Header("Home Cluster")]
        [SerializeField] private GameObject homeAccountGroup;
        [SerializeField] private Text accountLvBadgeText;
        [SerializeField] private Image accountLvRingFill;
        [SerializeField] private Text accountLvLabelText;
        [SerializeField] private Text accountExpDetailText;
        [SerializeField] private Image accountExpBarFill;

        [Header("Sub-Scene Back + Title Cluster")]
        [SerializeField] private GameObject subSceneNavGroup;
        [SerializeField] private Button backButton;
        [SerializeField] private Text backButtonLabelText;
        [SerializeField] private GameObject titlePlaqueRoot;
        [SerializeField] private Text sceneTitleText;

        [Header("Center 4-Icon Floating Dock (v0.2.0)")]
        [SerializeField] private Button homeDockButton;
        [SerializeField] private Image homeDockIcon;
        [SerializeField] private GameObject homeDockActiveBar;
        [SerializeField] private Button scoutingDockButton;
        [SerializeField] private Image scoutingDockIcon;
        [SerializeField] private GameObject scoutingDockActiveBar;
        [SerializeField] private Button playersDockButton;
        [SerializeField] private Image playersDockIcon;
        [SerializeField] private GameObject playersDockActiveBar;
        [SerializeField] private GameObject playersOwnedPipRoot;
        [SerializeField] private Text playersOwnedPipText;
        [SerializeField] private Button bagDockButton;
        [SerializeField] private Image bagDockIcon;
        [SerializeField] private GameObject bagDockActiveBar;
        [SerializeField] private GameObject bagStonesPipRoot;
        [SerializeField] private Text bagStonesPipText;

        [Header("Right Resource & Utility Cluster")]
        [SerializeField] private Text expValueText;
        [SerializeField] private Text goldValueText;
        [SerializeField] private Button diamondPillButton;
        [SerializeField] private Text diamondValueText;
        [SerializeField] private Button stoneBagButton;
        [SerializeField] private Text stoneBagLabelText;
        [SerializeField] private Button fullScreenButton;
        [SerializeField] private Text fullScreenLabelText;
        [SerializeField] private Button settingsButton;

        private SpikeMetaDataService subscribedService;
        private SpikeSettingsService subscribedSettings;
        private string configuredBackLabel;
        private bool hasInitializedCurrencyState;
        private int lastGold;
        private int lastUpgradeExp;
        private int lastDiamonds;
        private int lastAccountLevel;
        private RectTransform cachedGoldPillRect;
        private RectTransform cachedExpPillRect;
        private RectTransform cachedDiamondPillRect;
        private RectTransform cachedAccountBadgeRect;

        public Button BackButton => backButton;
        public Button HomeDockButton => homeDockButton;
        public Button ScoutingDockButton => scoutingDockButton;
        public Button PlayersDockButton => playersDockButton;
        public Button BagDockButton => bagDockButton;
        public Button DiamondPillButton => diamondPillButton;
        public Button StoneBagButton => stoneBagButton != null ? stoneBagButton : bagDockButton;
        public Button FullScreenButton => fullScreenButton;
        public Button SettingsButton => settingsButton;

        public void AssignEditorReferences(
            bool homeMode,
            string title,
            GameObject homeGrp,
            Text accBadge,
            Image accRing,
            Text accLabel,
            Text accExpDetail,
            Image accExpFill,
            GameObject navGrp,
            Button backBtn,
            GameObject plaqueObj,
            Text titleTxt,
            Text expTxt,
            Text goldTxt,
            Button diamondBtn,
            Text diamondTxt,
            Button bagBtn,
            Text bagTxt,
            Button fsBtn,
            Text fsTxt,
            Button setBtn)
        {
            isHomeHeader = homeMode;
            configuredTitle = title;
            homeAccountGroup = homeGrp;
            accountLvBadgeText = accBadge;
            accountLvRingFill = accRing;
            accountLvLabelText = accLabel;
            accountExpDetailText = accExpDetail;
            accountExpBarFill = accExpFill;
            subSceneNavGroup = navGrp;
            backButton = backBtn;
            titlePlaqueRoot = plaqueObj;
            sceneTitleText = titleTxt;
            expValueText = expTxt;
            goldValueText = goldTxt;
            diamondPillButton = diamondBtn;
            diamondValueText = diamondTxt;
            stoneBagButton = bagBtn;
            stoneBagLabelText = bagTxt;
            fullScreenButton = fsBtn;
            fullScreenLabelText = fsTxt;
            settingsButton = setBtn;
            if (stoneBagButton != null && stoneBagButton != bagDockButton) stoneBagButton.gameObject.SetActive(false);
            if (fullScreenButton != null) fullScreenButton.gameObject.SetActive(false);
            ApplyModeVisibility();
        }

        public void AssignDockReferences(
            Text backBtnLbl,
            Button homeBtn, Image homeIc, GameObject homeBar,
            Button scoutBtn, Image scoutIc, GameObject scoutBar,
            Button playersBtn, Image playersIc, GameObject playersBar, GameObject playersPipObj, Text playersPipTxt,
            Button bagBtn, Image bagIc, GameObject bagBar, GameObject bagPipObj, Text bagPipTxt)
        {
            backButtonLabelText = backBtnLbl;
            homeDockButton = homeBtn;
            homeDockIcon = homeIc;
            homeDockActiveBar = homeBar;
            scoutingDockButton = scoutBtn;
            scoutingDockIcon = scoutIc;
            scoutingDockActiveBar = scoutBar;
            playersDockButton = playersBtn;
            playersDockIcon = playersIc;
            playersDockActiveBar = playersBar;
            playersOwnedPipRoot = playersPipObj;
            playersOwnedPipText = playersPipTxt;
            bagDockButton = bagBtn;
            bagDockIcon = bagIc;
            bagDockActiveBar = bagBar;
            bagStonesPipRoot = bagPipObj;
            bagStonesPipText = bagPipTxt;
        }

        public void ConfigureForScene(bool homeMode, string title, bool showBagButton = false, string customBackLabel = null)
        {
            isHomeHeader = homeMode;
            configuredTitle = title;
            configuredBackLabel = customBackLabel;
            RefreshLocalizedHeaderTexts();
            if (stoneBagButton != null && stoneBagButton != bagDockButton)
            {
                stoneBagButton.gameObject.SetActive(false);
            }
            if (fullScreenButton != null)
            {
                fullScreenButton.gameObject.SetActive(false);
            }
            ApplyModeVisibility();
        }

        private bool isConfiguringBottomDock;

        private void OnRectTransformDimensionsChange()
        {
            if (isHomeHeader && !isConfiguringBottomDock && isActiveAndEnabled)
            {
                ConfigureArenaBottomMainDock(true);
            }
        }

        private void ApplyModeVisibility()
        {
            if (homeAccountGroup != null) homeAccountGroup.SetActive(isHomeHeader);
            if (subSceneNavGroup != null) subSceneNavGroup.SetActive(!isHomeHeader);
            ConfigureArenaBottomMainDock(isHomeHeader);
            RefreshLocalizedHeaderTexts();
            RefreshActiveDockHighlight();
        }

        private void ConfigureArenaBottomMainDock(bool showOnMainMenu)
        {
            if (isConfiguringBottomDock) return;
            isConfiguringBottomDock = true;
            try
            {
                RectTransform dockRt = homeDockButton != null ? homeDockButton.transform.parent as RectTransform : null;
                if (dockRt == null) return;

                if (!showOnMainMenu)
                {
                    if (dockRt.gameObject.activeSelf)
                    {
                        dockRt.gameObject.SetActive(false);
                    }
                    return;
                }

                if (!dockRt.gameObject.activeSelf)
                {
                    dockRt.gameObject.SetActive(true);
                }

                // Reparent to SafeContentLayer on MainMenu so the 4-button dock anchors cleanly to the bottom edge (Liên Quân / AoV style)
                RectTransform safeParent = transform.parent as RectTransform;
                if (safeParent != null && dockRt.parent != safeParent)
                {
                    dockRt.SetParent(safeParent, false);
                    dockRt.SetAsLastSibling();
                }

                const float DockWidth = 652f;
                const float DockHeight = 128f;
                const float LeftHeroPlaqueReserve = 584f;
                const float RightPlayConsoleReserve = 588f;

                dockRt.anchorMin = new Vector2(0.5f, 0f);
                dockRt.anchorMax = new Vector2(0.5f, 0f);
                dockRt.pivot = new Vector2(0.5f, 0f);
                dockRt.sizeDelta = new Vector2(DockWidth, DockHeight);
                dockRt.anchoredPosition = new Vector2(-2f, 12f);

                float adaptiveScale = 1f;
                if (safeParent != null && safeParent.rect.width > 400f)
                {
                    float availableCenterWidth = safeParent.rect.width - LeftHeroPlaqueReserve - RightPlayConsoleReserve;
                    if (availableCenterWidth < DockWidth)
                    {
                        adaptiveScale = Mathf.Clamp(availableCenterWidth / DockWidth, 0.65f, 1f);
                    }
                }
                dockRt.localScale = new Vector3(adaptiveScale, adaptiveScale, 1f);

                LayoutBottomDockTab(homeDockButton, homeDockIcon, homeDockActiveBar, -234f, null);
                LayoutBottomDockTab(scoutingDockButton, scoutingDockIcon, scoutingDockActiveBar, -78f, null);
                LayoutBottomDockTab(playersDockButton, playersDockIcon, playersDockActiveBar, 78f, playersOwnedPipRoot);
                LayoutBottomDockTab(bagDockButton, bagDockIcon, bagDockActiveBar, 234f, bagStonesPipRoot);
            }
            finally
            {
                isConfiguringBottomDock = false;
            }
        }

        private static void LayoutBottomDockTab(Button btn, Image icon, GameObject activeBar, float xOffset, GameObject pipRoot)
        {
            if (btn == null) return;
            RectTransform btnRt = btn.transform as RectTransform;
            if (btnRt != null)
            {
                btnRt.anchorMin = new Vector2(0.5f, 0.5f);
                btnRt.anchorMax = new Vector2(0.5f, 0.5f);
                btnRt.pivot = new Vector2(0.5f, 0.5f);
                btnRt.sizeDelta = new Vector2(150f, 108f);
                btnRt.anchoredPosition = new Vector2(xOffset, 0f);
            }

            if (icon != null)
            {
                RectTransform icRt = icon.rectTransform;
                icRt.anchorMin = new Vector2(0.5f, 0.5f);
                icRt.anchorMax = new Vector2(0.5f, 0.5f);
                icRt.pivot = new Vector2(0.5f, 0.5f);
                icRt.sizeDelta = new Vector2(54f, 54f);
                icRt.anchoredPosition = new Vector2(0f, 16f);
            }

            if (activeBar != null && activeBar.transform is RectTransform barRt)
            {
                barRt.anchorMin = new Vector2(0.5f, 0f);
                barRt.anchorMax = new Vector2(0.5f, 0f);
                barRt.pivot = new Vector2(0.5f, 0f);
                barRt.sizeDelta = new Vector2(88f, 4f);
                barRt.anchoredPosition = new Vector2(0f, 3f);
            }

            if (pipRoot != null && pipRoot.transform is RectTransform pipRt)
            {
                pipRt.anchorMin = new Vector2(1f, 1f);
                pipRt.anchorMax = new Vector2(1f, 1f);
                pipRt.pivot = new Vector2(1f, 1f);
                pipRt.anchoredPosition = new Vector2(-6f, -6f);
                pipRt.sizeDelta = new Vector2(Mathf.Max(34f, pipRt.sizeDelta.x), 26f);
            }
        }

        private void RefreshLocalizedHeaderTexts()
        {
            if (sceneTitleText != null && !string.IsNullOrEmpty(configuredTitle))
            {
                sceneTitleText.text = SpikeLocalization.LocalizeSceneTitle(configuredTitle);
                sceneTitleText.horizontalOverflow = HorizontalWrapMode.Overflow;
                sceneTitleText.resizeTextForBestFit = false;
                if (titlePlaqueRoot != null && titlePlaqueRoot.transform is RectTransform titleBoxRt)
                {
                    float prefTitleW = Mathf.Ceil(sceneTitleText.preferredWidth) + 34f;
                    titleBoxRt.sizeDelta = new Vector2(Mathf.Clamp(Mathf.Max(168f, prefTitleW), 168f, 340f), titleBoxRt.sizeDelta.y);
                }
            }
            if (backButtonLabelText != null)
            {
                string prevScene = SpikeSceneRouter.PeekPreviousSceneName();
                string rawDest = !string.IsNullOrEmpty(prevScene)
                    ? MapSceneNameToHeaderToken(prevScene)
                    : configuredBackLabel;
                string localizedBack = string.IsNullOrWhiteSpace(rawDest)
                    ? SpikeLocalization.HomeLabel
                    : SpikeLocalization.LocalizeSceneTitle(rawDest);
                backButtonLabelText.text = localizedBack;
                backButtonLabelText.alignment = TextAnchor.MiddleLeft;
                backButtonLabelText.horizontalOverflow = HorizontalWrapMode.Overflow;
                backButtonLabelText.resizeTextForBestFit = false;
                RectTransform blRt = backButtonLabelText.rectTransform;
                if (blRt != null)
                {
                    blRt.offsetMin = new Vector2(46f, blRt.offsetMin.y);
                    blRt.offsetMax = new Vector2(-14f, blRt.offsetMax.y);
                }
                if (backButton != null && backButton.transform is RectTransform backBoxRt)
                {
                    float prefBackW = Mathf.Ceil(backButtonLabelText.preferredWidth) + 64f;
                    backBoxRt.sizeDelta = new Vector2(Mathf.Clamp(Mathf.Max(144f, prefBackW), 144f, 252f), backBoxRt.sizeDelta.y);
                }
                if (titlePlaqueRoot != null && backButton != null && titlePlaqueRoot.transform is RectTransform tpRt && backButton.transform is RectTransform bbRt)
                {
                    RectTransform tpParent = tpRt.parent as RectTransform;
                    if (tpParent != null)
                    {
                        Vector3 bbRightWorld = bbRt.TransformPoint(new Vector3(bbRt.rect.xMax, 0f, 0f));
                        float bbRightInTpParent = tpParent.InverseTransformPoint(bbRightWorld).x;
                        Vector3 tpLeftWorld = tpRt.TransformPoint(new Vector3(tpRt.rect.xMin, 0f, 0f));
                        float tpLeftInTpParent = tpParent.InverseTransformPoint(tpLeftWorld).x;
                        const float desiredGap = 14f;
                        float deltaX = (bbRightInTpParent + desiredGap) - tpLeftInTpParent;
                        if (Mathf.Abs(deltaX) > 0.5f)
                        {
                            tpRt.anchoredPosition = new Vector2(tpRt.anchoredPosition.x + deltaX, tpRt.anchoredPosition.y);
                        }
                    }
                }
            }
            EnsureDockMicroLabels();
        }

        private static string MapSceneNameToHeaderToken(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return null;
            if (string.Equals(sceneName, SpikeMetaSession.MainMenuSceneName, StringComparison.OrdinalIgnoreCase)) return "HOME";
            if (string.Equals(sceneName, SpikeMetaSession.PvECampaignSceneName, StringComparison.OrdinalIgnoreCase)) return "CAMPAIGN";
            if (string.Equals(sceneName, SpikeMetaSession.PvPArenaSceneName, StringComparison.OrdinalIgnoreCase)) return "ARENA";
            if (string.Equals(sceneName, SpikeMetaSession.ShopScoutingSceneName, StringComparison.OrdinalIgnoreCase)) return "SCOUTING";
            if (string.Equals(sceneName, SpikeMetaSession.PlayerManagementSceneName, StringComparison.OrdinalIgnoreCase)) return "PLAYERS";
            if (string.Equals(sceneName, SpikeMetaSession.PlayerUpgradeSceneName, StringComparison.OrdinalIgnoreCase)) return "UPGRADE";
            if (string.Equals(sceneName, SpikeMetaSession.InventoryVaultSceneName, StringComparison.OrdinalIgnoreCase)) return "INVENTORY";
            return sceneName;
        }

        private void EnsureDockMicroLabels()
        {
            BindSingleDockMicroLabel(homeDockButton, homeDockIcon, SpikeLocalization.Tr("TRANG CHỦ", "HOME"));
            BindSingleDockMicroLabel(scoutingDockButton, scoutingDockIcon, SpikeLocalization.Tr("CHIÊU MỘ", "SCOUT"));
            BindSingleDockMicroLabel(playersDockButton, playersDockIcon, SpikeLocalization.Tr("ĐỘI HÌNH", "PLAYERS"));
            BindSingleDockMicroLabel(bagDockButton, bagDockIcon, SpikeLocalization.Tr("KHO ĐỒ", "BAG"));
        }

        private static void BindSingleDockMicroLabel(Button btn, Image icon, string label)
        {
            if (btn == null) return;
            if (btn.GetComponent<NightTicketButtonFX>() == null)
            {
                NightTicketButtonFX.Attach(btn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);
            }

            RectTransform btnRt = btn.transform as RectTransform;
            bool isLargeBottomDock = btnRt != null && btnRt.sizeDelta.y >= 96f;

            if (icon != null)
            {
                RectTransform icRt = icon.rectTransform;
                if (isLargeBottomDock)
                {
                    icRt.sizeDelta = new Vector2(54f, 54f);
                    icRt.anchoredPosition = new Vector2(0f, 16f);
                }
                else if (Mathf.Abs(icRt.anchorMin.y - 0.5f) < 0.05f && icRt.anchoredPosition.y < 6f)
                {
                    icRt.anchoredPosition = new Vector2(icRt.anchoredPosition.x, 7f);
                    if (icRt.sizeDelta.y > 34f)
                    {
                        icRt.sizeDelta = new Vector2(32f, 32f);
                    }
                }
            }

            Transform existing = btn.transform.Find("DockMicroLabel");
            Text txt;
            if (existing != null)
            {
                txt = existing.GetComponent<Text>();
            }
            else
            {
                var go = new GameObject("DockMicroLabel", typeof(RectTransform), typeof(CrispUiText));
                go.transform.SetParent(btn.transform, false);
                txt = go.GetComponent<CrispUiText>();
                txt.font = SpikeMetaVisualFactory.GetBoldFont();
                txt.alignment = TextAnchor.LowerCenter;
                txt.raycastTarget = false;
                txt.resizeTextForBestFit = true;
                txt.horizontalOverflow = HorizontalWrapMode.Wrap;
                txt.verticalOverflow = VerticalWrapMode.Truncate;
            }

            if (txt != null)
            {
                txt.fontStyle = isLargeBottomDock ? FontStyle.Bold : FontStyle.Normal;
                txt.fontSize = isLargeBottomDock ? 19 : 13;
                txt.resizeTextMinSize = isLargeBottomDock ? 14 : 10;
                txt.resizeTextMaxSize = isLargeBottomDock ? 19 : 13;
                RectTransform rt = txt.rectTransform;
                rt.anchorMin = new Vector2(0f, 0f);
                rt.anchorMax = new Vector2(1f, isLargeBottomDock ? 0.36f : 0.34f);
                rt.offsetMin = new Vector2(4f, isLargeBottomDock ? 9f : 4f);
                rt.offsetMax = new Vector2(-4f, 0f);
                txt.text = label;
                bool isActive = icon != null && icon.color.a > 0.95f && icon.color.r > 0.90f;
                txt.color = isActive ? SpikeMetaVisualFactory.GoldBright : SpikeMetaVisualFactory.TextPrimary;
            }
        }

        private void RefreshActiveDockHighlight()
        {
            Scene ownScene = gameObject.scene;
            string activeScene = (ownScene.IsValid() && !string.IsNullOrEmpty(ownScene.name))
                ? ownScene.name
                : (SceneManager.GetActiveScene().name ?? string.Empty);
            bool onHome = isHomeHeader || string.Equals(activeScene, SpikeMetaSession.MainMenuSceneName, StringComparison.OrdinalIgnoreCase);
            bool onScout = string.Equals(activeScene, SpikeMetaSession.ShopScoutingSceneName, StringComparison.OrdinalIgnoreCase);
            bool onPlayers = string.Equals(activeScene, SpikeMetaSession.PlayerManagementSceneName, StringComparison.OrdinalIgnoreCase) ||
                             string.Equals(activeScene, SpikeMetaSession.PlayerUpgradeSceneName, StringComparison.OrdinalIgnoreCase);
            bool onBag = string.Equals(activeScene, SpikeMetaSession.InventoryVaultSceneName, StringComparison.OrdinalIgnoreCase);

            ApplyDockTabState(homeDockIcon, homeDockActiveBar, onHome);
            ApplyDockTabState(scoutingDockIcon, scoutingDockActiveBar, onScout);
            ApplyDockTabState(playersDockIcon, playersDockActiveBar, onPlayers);
            ApplyDockTabState(bagDockIcon, bagDockActiveBar, onBag);
            EnsureDockMicroLabels();
        }

        private static void ApplyDockTabState(Image icon, GameObject activeBar, bool active)
        {
            if (icon != null)
            {
                bool isTactileIcon = icon.sprite != null &&
                                     (icon.sprite.name.IndexOf("fini_icon_", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                      (icon.sprite.texture != null &&
                                       icon.sprite.texture.name.IndexOf("fini_icon_", StringComparison.OrdinalIgnoreCase) >= 0));
                if (isTactileIcon)
                {
                    icon.color = active ? Color.white : new Color(0.72f, 0.75f, 0.80f, 0.86f);
                }
                else
                {
                    icon.color = active ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.TextSecondary;
                }
            }
            if (activeBar != null)
            {
                activeBar.SetActive(active);
            }
        }

        private void OnEnable()
        {
            ApplyModeVisibility();
            subscribedService = SpikeMetaDataService.Instance;
            if (subscribedService != null)
            {
                subscribedService.EnsureInitialized();
                subscribedService.OnPlayerDataChanged -= Refresh;
                subscribedService.OnPlayerDataChanged += Refresh;
            }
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
            hasInitializedCurrencyState = false;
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
            RefreshLocalizedHeaderTexts();
            RefreshFullScreenLabel();
        }

        public void SetTitle(string dynamicTitle)
        {
            configuredTitle = dynamicTitle;
            if (sceneTitleText != null)
            {
                sceneTitleText.text = !string.IsNullOrEmpty(dynamicTitle)
                    ? SpikeLocalization.LocalizeSceneTitle(dynamicTitle)
                    : string.Empty;
            }
        }

        public void RefreshFullScreenLabel()
        {
            if (fullScreenLabelText != null)
            {
                fullScreenLabelText.text = Screen.fullScreen
                    ? SpikeLocalization.Tr("THOÁT", "EXIT")
                    : SpikeLocalization.Tr("TOÀN MÀN", "FULL");
            }
        }

        private void CacheCurrencyPillRectsIfNeeded()
        {
            if (cachedGoldPillRect == null && goldValueText != null)
            {
                cachedGoldPillRect = goldValueText.transform.parent as RectTransform ?? goldValueText.rectTransform;
            }
            if (cachedExpPillRect == null && expValueText != null)
            {
                cachedExpPillRect = expValueText.transform.parent as RectTransform ?? expValueText.rectTransform;
            }
            if (cachedDiamondPillRect == null)
            {
                cachedDiamondPillRect = diamondPillButton != null
                    ? diamondPillButton.transform as RectTransform
                    : (diamondValueText != null ? (diamondValueText.transform.parent as RectTransform ?? diamondValueText.rectTransform) : null);
            }
            if (cachedAccountBadgeRect == null && accountLvBadgeText != null)
            {
                cachedAccountBadgeRect = accountLvBadgeText.transform.parent as RectTransform ?? accountLvBadgeText.rectTransform;
            }
        }

        public void Refresh()
        {
            SpikeMetaDataService service = subscribedService ?? SpikeMetaDataService.Instance;
            if (service == null) return;
            service.EnsureInitialized();
            CacheCurrencyPillRectsIfNeeded();

            PlayerSaveData p = service.PlayerData;
            bool animateDeltas = hasInitializedCurrencyState && !NightTicketUiMotion.ShouldSettleImmediately();

            if (!animateDeltas)
            {
                if (goldValueText != null) goldValueText.text = FormatCompactNumber(p.gold);
                if (expValueText != null) expValueText.text = FormatCompactNumber(p.upgradeExp);
                if (diamondValueText != null) diamondValueText.text = p.diamonds.ToString("N0");
            }
            else
            {
                if (goldValueText != null)
                {
                    if (p.gold != lastGold)
                    {
                        NightTicketUiMotion.RollCurrencyInt(goldValueText, lastGold, p.gold, MetaNumberFormatMode.CompactKiloMega);
                        NightTicketUiMotion.PlayPulseScale(cachedGoldPillRect, NightTicketUiMotion.CurrencyPulsePeakScale, NightTicketUiMotion.CurrencyPulseDuration);
                    }
                    else if (!NightTicketUiMotion.HasActiveInScope(NightTicketUiMotion.DefaultScopeId))
                    {
                        goldValueText.text = FormatCompactNumber(p.gold);
                    }
                }

                if (expValueText != null)
                {
                    if (p.upgradeExp != lastUpgradeExp)
                    {
                        NightTicketUiMotion.RollCurrencyInt(expValueText, lastUpgradeExp, p.upgradeExp, MetaNumberFormatMode.CompactKiloMega);
                        NightTicketUiMotion.PlayPulseScale(cachedExpPillRect, NightTicketUiMotion.CurrencyPulsePeakScale, NightTicketUiMotion.CurrencyPulseDuration);
                    }
                    else if (!NightTicketUiMotion.HasActiveInScope(NightTicketUiMotion.DefaultScopeId))
                    {
                        expValueText.text = FormatCompactNumber(p.upgradeExp);
                    }
                }

                if (diamondValueText != null)
                {
                    if (p.diamonds != lastDiamonds)
                    {
                        NightTicketUiMotion.RollCurrencyInt(diamondValueText, lastDiamonds, p.diamonds, MetaNumberFormatMode.ThousandsN0);
                        NightTicketUiMotion.PlayPulseScale(cachedDiamondPillRect, NightTicketUiMotion.CurrencyPulsePeakScale, NightTicketUiMotion.CurrencyPulseDuration);
                    }
                    else if (!NightTicketUiMotion.HasActiveInScope(NightTicketUiMotion.DefaultScopeId))
                    {
                        diamondValueText.text = p.diamonds.ToString("N0");
                    }
                }
            }

            if (accountLvBadgeText != null)
            {
                int req = Mathf.Max(1, service.GetAccountExpRequiredForNextLevel());
                float ratio = Mathf.Clamp01(p.accountExp / (float)req);
                accountLvBadgeText.text = p.accountLevel.ToString("00");
                if (accountLvLabelText != null)
                {
                    accountLvLabelText.text = SpikeLocalization.Tr($"CẤP {p.accountLevel:00}", $"LV.{p.accountLevel:00}");
                }
                if (accountExpDetailText != null) accountExpDetailText.text = $"{p.accountExp}/{req}";
                if (accountLvRingFill != null) accountLvRingFill.fillAmount = Mathf.Max(0.12f, ratio);
                if (accountExpBarFill != null) accountExpBarFill.rectTransform.anchorMax = new Vector2(Mathf.Max(0.06f, ratio), 1f);

                if (animateDeltas && p.accountLevel > lastAccountLevel)
                {
                    NightTicketUiMotion.PlayOvershootPop(cachedAccountBadgeRect, 0.78f, 1.22f, 0.28f);
                }
            }

            hasInitializedCurrencyState = true;
            lastGold = p.gold;
            lastUpgradeExp = p.upgradeExp;
            lastDiamonds = p.diamonds;
            lastAccountLevel = p.accountLevel;

            int ownedCount = p.ownedCharacters != null ? p.ownedCharacters.Count : 0;
            if (playersOwnedPipRoot != null)
            {
                playersOwnedPipRoot.SetActive(ownedCount > 0);
                EnsurePipPillFitsText(playersOwnedPipRoot.transform as RectTransform, playersOwnedPipText, ownedCount >= 10);
            }
            if (playersOwnedPipText != null) playersOwnedPipText.text = ownedCount.ToString();

            int stoneTotal = CountOwnedStones(service);
            if (bagStonesPipRoot != null)
            {
                bagStonesPipRoot.SetActive(stoneTotal > 0);
                EnsurePipPillFitsText(bagStonesPipRoot.transform as RectTransform, bagStonesPipText, stoneTotal > 99);
            }
            if (bagStonesPipText != null) bagStonesPipText.text = stoneTotal > 99 ? "99+" : stoneTotal.ToString();

            RefreshLocalizedHeaderTexts();
            RefreshActiveDockHighlight();
        }

        private static void EnsurePipPillFitsText(RectTransform pipRt, Text pipTxt, bool wideContent)
        {
            if (pipRt != null)
            {
                float minW = wideContent ? 38f : 28f;
                if (pipRt.sizeDelta.x < minW)
                {
                    pipRt.sizeDelta = new Vector2(minW, Mathf.Max(22f, pipRt.sizeDelta.y));
                }
            }
            if (pipTxt != null)
            {
                pipTxt.resizeTextForBestFit = true;
                pipTxt.resizeTextMinSize = 11;
                pipTxt.resizeTextMaxSize = 16;
            }
        }

        private static string FormatCompactNumber(int val)
        {
            if (val >= 1000000) return $"{val / 1000000f:0.0}M";
            if (val >= 10000) return $"{val / 1000f:0.0}K";
            return val.ToString("N0");
        }

        public static int CountOwnedStones(SpikeMetaDataService service)
        {
            if (service?.PlayerData?.breakthroughMaterials == null) return 0;
            int sum = 0;
            List<BreakthroughMaterialEntry> list = service.PlayerData.breakthroughMaterials;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null && list[i].count > 0)
                {
                    sum += list[i].count;
                }
            }
            return sum;
        }

        public void OnClickBack()
        {
            if (SpikeSceneRouter.Instance != null) SpikeSceneRouter.Instance.GoBack();
            else SpikeSceneRouter.NavigateToScene(SpikeMetaSession.MainMenuSceneName, false, false);
        }

        public void OnClickOpenHome()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            if (SpikeSceneRouter.Instance != null) SpikeSceneRouter.Instance.OpenMainMenu();
            else SpikeSceneRouter.NavigateToScene(SpikeMetaSession.MainMenuSceneName, false, false);
        }

        public void OnClickOpenShop()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            if (SpikeSceneRouter.Instance != null) SpikeSceneRouter.Instance.OpenShopScoutingTab();
            else SpikeSceneRouter.NavigateToScene(SpikeMetaSession.ShopScoutingSceneName, false, true);
        }

        public void OnClickOpenPlayers()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            if (SpikeSceneRouter.Instance != null) SpikeSceneRouter.Instance.OpenPlayerManagementTab();
            else SpikeSceneRouter.NavigateToScene(SpikeMetaSession.PlayerManagementSceneName, false, true);
        }

        public void OnClickOpenInventory()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            if (SpikeSceneRouter.Instance != null) SpikeSceneRouter.Instance.OpenInventoryVaultTab();
            else SpikeSceneRouter.NavigateToScene(SpikeMetaSession.InventoryVaultSceneName, false, true);
        }

        public void OnClickOpenSettings()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            if (SpikeSceneRouter.Instance != null) SpikeSceneRouter.Instance.OpenSettings();
            else FindAnyObjectByType<SpikeSharedModalsPresenter>(FindObjectsInactive.Include)?.OpenSettingsModal();
        }

        public void OnClickToggleFullScreen()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            Screen.fullScreen = !Screen.fullScreen;
            RefreshFullScreenLabel();
        }
    }
}

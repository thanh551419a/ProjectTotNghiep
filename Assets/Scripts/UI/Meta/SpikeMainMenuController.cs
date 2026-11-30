using System;
using System.Collections.Generic;
using Spike.Meta;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Spike.UI.Meta
{
    /// <summary>
    /// Root controller on SpikeMetaHubRoot in MainMenu.unity.
    /// Hosts all 6 "Character-in-Scene" Meta Hub screens, smooth 0.25s unscaled directional slide transitions,
    /// PendingReturnPanel routing after gameplay matches, Lobby BGM + UI SFX bindings, and shared system modals
    /// (Settings, Confirm Reset, Resource Warning, Account Level-Up).
    /// </summary>
    public sealed class SpikeMainMenuController : MonoBehaviour, IMetaHubHost
    {
        public const string HubRootObjectName = "SpikeMetaHubRoot";
        private const float SceneTransitionDuration = 0.25f;
        private const float SlideOutgoingDistance = 460f;
        private const float SlideIncomingDistance = 520f;
        private const float SlideWhooshVolumeScale = 0.75f;
        private const float LobbyBgmFadeInDuration = 0.55f;

        public static SpikeMainMenuController Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticHooks()
        {
            Instance = null;
            SceneManager.sceneLoaded -= OnAnySceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void BootstrapMainMenuSceneIfActive()
        {
            SceneManager.sceneLoaded -= OnAnySceneLoaded;
            SceneManager.sceneLoaded += OnAnySceneLoaded;
            TrySpawnOnMainMenuScene(SceneManager.GetActiveScene());
        }

        private static void OnAnySceneLoaded(Scene scene, LoadSceneMode mode)
        {
            TrySpawnOnMainMenuScene(scene);
        }

        private static void TrySpawnOnMainMenuScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded) return;
            if (!string.Equals(scene.name, SpikeMetaSession.MainMenuSceneName, StringComparison.OrdinalIgnoreCase))
                return;

            Time.timeScale = 1f;
            if (FindAnyObjectByType<SpikeSceneRouter>() != null) return;
            if (FindAnyObjectByType<SpikeMainMenuController>() != null) return;

            var hubGo = new GameObject(HubRootObjectName);
            SceneManager.MoveGameObjectToScene(hubGo, scene);
            hubGo.AddComponent<SpikeMainMenuController>();
        }

        private readonly Dictionary<MetaHubSceneId, MetaSceneViewBase> sceneViews = new Dictionary<MetaHubSceneId, MetaSceneViewBase>();
        private readonly Stack<MetaHubSceneId> navHistory = new Stack<MetaHubSceneId>();

        private Canvas rootCanvas;
        private RectTransform scenesContainer;
        private RectTransform modalsContainer;

        private MetaHubSceneId activeSceneId = MetaHubSceneId.MainMenu;
        private MetaSceneViewBase transitioningFrom;
        private MetaSceneViewBase transitioningTo;
        private float transitionElapsed;
        private bool transitionSlideLeft = true;
        private bool isTransitioning;

        // Shared Modals
        private RectTransform settingsModalRoot;
        private MetaModalEntranceAnimator settingsModalAnimator;
        private Slider bgmSlider;
        private Text bgmPctText;
        private Slider sfxSlider;
        private Text sfxPctText;
        private bool pendingTouchControls = true;
        private Image touchToggleBg;
        private Text touchToggleText;

        private RectTransform confirmModalRoot;
        private MetaModalEntranceAnimator confirmModalAnimator;
        private Text confirmTitleText;
        private Text confirmBodyText;
        private Text confirmBtnLabel;
        private Action pendingConfirmAction;

        private RectTransform warningModalRoot;
        private MetaModalEntranceAnimator warningModalAnimator;
        private Text warningTitleText;
        private Text warningBodyText;
        private Button warningPrimaryBtn;
        private Text warningPrimaryLabel;
        private Action pendingWarningAction;

        private RectTransform levelUpModalRoot;
        private MetaModalEntranceAnimator levelUpModalAnimator;
        private Text levelUpTitleText;
        private Text levelUpBodyText;

        public SpikeMetaDataService DataService => SpikeMetaDataService.Instance;
        public string SelectedCharacterId { get; set; }
        public string SelectedStageId { get; set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            gameObject.name = HubRootObjectName;
            Time.timeScale = 1f;

            EnsureCameraBackground();
            SpikeMetaVisualFactory.EnsureEventSystemExists();
            SpikeSceneSlideTransition.EnsureHookRegistered();

            DataService.EnsureInitialized();
            SelectedCharacterId = DataService.PlayerData.equippedCharacterId;
            ApplySavedAudioVolume();

            BuildHubHierarchy();
            DataService.OnPlayerDataChanged += RefreshAllActiveViews;

            MetaReturnPanel returnPanel = SpikeMetaSession.ConsumePendingReturnPanel(out string inspectCharId);
            if (!string.IsNullOrEmpty(inspectCharId) && DataService.BaseData.GetCharacter(inspectCharId) != null)
            {
                SelectedCharacterId = inspectCharId;
            }

            MetaHubSceneId initialScene = MapReturnPanelToScene(returnPanel);
            ShowSceneImmediate(initialScene);
            if (returnPanel == MetaReturnPanel.Settings)
            {
                OpenSettingsModal();
            }
        }

        private bool hasStarted;

        private void OnEnable()
        {
            if (Instance == this && hasStarted)
            {
                SpikeMetaAudioController.EnsureInstance();
                SpikeMetaAudioController.SyncVolumesFromSave();
                SpikeMetaAudioController.StartLobbyBgm(LobbyBgmFadeInDuration);
            }
        }

        private void Start()
        {
            if (Instance == this)
            {
                hasStarted = true;
                SpikeMetaAudioController.EnsureInstance();
                SpikeMetaAudioController.SyncVolumesFromSave();
                SpikeMetaAudioController.StartLobbyBgm(LobbyBgmFadeInDuration);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                if (DataService != null)
                {
                    DataService.OnPlayerDataChanged -= RefreshAllActiveViews;
                }
                Instance = null;
            }
        }

        private void Update()
        {
            if (isTransitioning)
            {
                transitionElapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(transitionElapsed / SceneTransitionDuration);
                float inv = 1f - t;
                float ease = 1f - (inv * inv * inv);

                float outTargetX = transitionSlideLeft ? -SlideOutgoingDistance : SlideOutgoingDistance;
                float inStartX = transitionSlideLeft ? SlideIncomingDistance : -SlideIncomingDistance;

                if (transitioningFrom != null && transitioningFrom.Root != null)
                {
                    transitioningFrom.Root.anchoredPosition = new Vector2(Mathf.LerpUnclamped(0f, outTargetX, ease), 0f);
                    transitioningFrom.CanvasGroup.alpha = 1f - ease;
                }
                if (transitioningTo != null && transitioningTo.Root != null)
                {
                    transitioningTo.Root.anchoredPosition = new Vector2(Mathf.LerpUnclamped(inStartX, 0f, ease), 0f);
                    transitioningTo.CanvasGroup.alpha = ease;
                }

                if (t >= 1f)
                {
                    CompleteActiveTransitionImmediate();
                }
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (confirmModalRoot != null && confirmModalRoot.gameObject.activeSelf)
                {
                    SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Back);
                    confirmModalRoot.gameObject.SetActive(false);
                }
                else if (warningModalRoot != null && warningModalRoot.gameObject.activeSelf)
                {
                    SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Back);
                    warningModalRoot.gameObject.SetActive(false);
                }
                else if (settingsModalRoot != null && settingsModalRoot.gameObject.activeSelf)
                {
                    SpikeMetaAudioController.SyncVolumesFromSave();
                    ApplySavedAudioVolume();
                    SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Back);
                    settingsModalRoot.gameObject.SetActive(false);
                }
                else if (activeSceneId != MetaHubSceneId.MainMenu)
                {
                    SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Back);
                    NavigateBack();
                }
            }
        }

        private static void EnsureCameraBackground()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                cam = FindAnyObjectByType<Camera>();
            }
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                camGo.tag = "MainCamera";
                cam = camGo.GetComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = 5f;
                camGo.transform.position = new Vector3(0f, 0f, -10f);
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = SpikeMetaVisualFactory.BgObsidian;
        }

        private static MetaHubSceneId MapReturnPanelToScene(MetaReturnPanel panel)
        {
            switch (panel)
            {
                case MetaReturnPanel.CharacterCollection: return MetaHubSceneId.PlayerManagement;
                case MetaReturnPanel.CharacterUpgrade: return MetaHubSceneId.PlayerUpgrade;
                case MetaReturnPanel.GachaRecruitment: return MetaHubSceneId.ShopScouting;
                case MetaReturnPanel.PvEStageSelect: return MetaHubSceneId.PvEStageSelect;
                case MetaReturnPanel.PvPArenaLobby: return MetaHubSceneId.PvPArena;
                default: return MetaHubSceneId.MainMenu;
            }
        }

        private void BuildHubHierarchy()
        {
            rootCanvas = SpikeMetaVisualFactory.CreateMetaCanvas("SpikeMetaHubCanvas", transform, sortingOrder: 100);
            scenesContainer = SpikeMetaVisualFactory.CreateStretchRect("ScenesContainer", rootCanvas.transform);
            modalsContainer = SpikeMetaVisualFactory.CreateStretchRect("ModalsContainer", rootCanvas.transform);

            RegisterView(new MainMenuSceneView());
            RegisterView(new PvEStageSelectView());
            RegisterView(new PvPArenaView());
            RegisterView(new ShopScoutingView());
            RegisterView(new PlayerManagementView());
            RegisterView(new PlayerUpgradeView());
            RegisterView(new InventoryBagView());

            BuildSettingsModal();
            BuildWarningModal();
            BuildConfirmModal();
            BuildAccountLevelUpModal();

            // Bind fallback Tap SFX across all remaining static buttons after specific Primary/Back bindings
            SpikeMetaAudioController.BindAllChildButtons(rootCanvas.transform, MetaUiSfxKind.Tap);
        }

        private static int GetSceneDepth(MetaHubSceneId sceneId)
        {
            switch (sceneId)
            {
                case MetaHubSceneId.MainMenu:
                    return 0;
                case MetaHubSceneId.PlayerUpgrade:
                    return 2;
                case MetaHubSceneId.InventoryBag:
                    return 3;
                default:
                    return 1;
            }
        }

        private void CompleteActiveTransitionImmediate()
        {
            if (transitioningFrom != null && transitioningFrom != transitioningTo)
            {
                transitioningFrom.SetVisibleImmediate(false);
            }
            if (transitioningTo != null)
            {
                transitioningTo.SetVisibleImmediate(true);
            }
            transitioningFrom = null;
            transitioningTo = null;
            isTransitioning = false;
        }

        private void RegisterView(MetaSceneViewBase view)
        {
            view.Initialize(scenesContainer, this);
            view.SetVisibleImmediate(false);
            sceneViews[view.SceneId] = view;
        }

        private void ShowSceneImmediate(MetaHubSceneId sceneId)
        {
            CompleteActiveTransitionImmediate();
            activeSceneId = sceneId;

            foreach (var kv in sceneViews)
            {
                bool active = kv.Key == sceneId;
                kv.Value.SetVisibleImmediate(active);
                if (active) kv.Value.Refresh();
            }
        }

        private void BeginDirectionalSlide(MetaSceneViewBase fromView, MetaSceneViewBase toView, bool slideLeft)
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.SlideWhoosh, SlideWhooshVolumeScale);

            if (!Application.isPlaying || Application.isBatchMode || Time.captureFramerate > 0)
            {
                if (fromView != null && fromView != toView)
                {
                    fromView.SetVisibleImmediate(false);
                }
                toView.SetVisibleImmediate(true);
                toView.Root.SetAsLastSibling();
                toView.Refresh();
                return;
            }

            float inStartX = slideLeft ? SlideIncomingDistance : -SlideIncomingDistance;

            fromView.Root.anchoredPosition = Vector2.zero;
            fromView.Root.localScale = Vector3.one;
            fromView.CanvasGroup.alpha = 1f;
            fromView.CanvasGroup.interactable = false;
            fromView.CanvasGroup.blocksRaycasts = false;

            toView.Root.gameObject.SetActive(true);
            toView.Root.SetAsLastSibling();
            toView.Refresh();
            toView.Root.localScale = Vector3.one;
            toView.Root.anchoredPosition = new Vector2(inStartX, 0f);
            toView.CanvasGroup.alpha = 0f;
            toView.CanvasGroup.interactable = true;
            toView.CanvasGroup.blocksRaycasts = true;

            transitionSlideLeft = slideLeft;
            transitioningFrom = fromView;
            transitioningTo = toView;
            transitionElapsed = 0f;
            isTransitioning = true;
        }

        public void NavigateTo(MetaHubSceneId sceneId, string inspectCharacterId = null)
        {
            if (!string.IsNullOrEmpty(inspectCharacterId))
            {
                SelectedCharacterId = inspectCharacterId;
            }

            if (sceneId == activeSceneId)
            {
                if (sceneViews.TryGetValue(sceneId, out var cur)) cur.Refresh();
                return;
            }

            if (isTransitioning)
            {
                ShowSceneImmediate(activeSceneId);
            }

            MetaHubSceneId fromSceneId = activeSceneId;
            int fromDepth = GetSceneDepth(fromSceneId);
            int toDepth = GetSceneDepth(sceneId);
            bool isReturningBack = sceneId == MetaHubSceneId.MainMenu ||
                                   (fromSceneId == MetaHubSceneId.PlayerUpgrade && sceneId == MetaHubSceneId.PlayerManagement);
            bool slideLeft = !isReturningBack && (toDepth >= fromDepth || sceneId != MetaHubSceneId.MainMenu);

            if (sceneId == MetaHubSceneId.MainMenu)
            {
                navHistory.Clear();
            }
            else if (isReturningBack && navHistory.Count > 0 && navHistory.Peek() == sceneId)
            {
                navHistory.Pop();
            }
            else
            {
                navHistory.Push(fromSceneId);
            }

            MetaSceneViewBase fromView = sceneViews[fromSceneId];
            MetaSceneViewBase toView = sceneViews[sceneId];
            activeSceneId = sceneId;

            BeginDirectionalSlide(fromView, toView, slideLeft);
        }

        public void NavigateBack()
        {
            if (isTransitioning)
            {
                ShowSceneImmediate(activeSceneId);
            }

            if (navHistory.Count > 0)
            {
                MetaHubSceneId prev = navHistory.Pop();
                if (prev != activeSceneId && sceneViews.ContainsKey(prev))
                {
                    MetaSceneViewBase fromView = sceneViews[activeSceneId];
                    MetaSceneViewBase toView = sceneViews[prev];
                    activeSceneId = prev;

                    BeginDirectionalSlide(fromView, toView, slideLeft: false);
                    return;
                }
            }
            if (activeSceneId == MetaHubSceneId.PlayerUpgrade && sceneViews.ContainsKey(MetaHubSceneId.PlayerManagement))
            {
                MetaSceneViewBase fromView = sceneViews[activeSceneId];
                MetaSceneViewBase toView = sceneViews[MetaHubSceneId.PlayerManagement];
                activeSceneId = MetaHubSceneId.PlayerManagement;
                BeginDirectionalSlide(fromView, toView, slideLeft: false);
                return;
            }
            NavigateTo(MetaHubSceneId.MainMenu);
        }

        public void RefreshAllActiveViews()
        {
            if (sceneViews.TryGetValue(activeSceneId, out var activeView) && activeView.Root != null && activeView.Root.gameObject.activeSelf)
            {
                activeView.Refresh();
            }
        }

        private const float SettingsCardWidth = 660f;
        private const float SettingsCardHeight = 490f;
        private const float SettingsSliderAutoUnmuteThreshold = 0.005f;
        private const string SettingsBgmHeaderLabel = "ARENA & LOBBY BGM VOLUME";
        private const string SettingsSfxHeaderLabel = "MATCH & UI SFX VOLUME";
        private const string SettingsMuteOnLabel = "BẬT";
        private const string SettingsMuteOffLabel = "TẮT (MUTE)";
        private static readonly Color SettingsToggleOnColor = new Color(0.063f, 0.725f, 0.506f, 1f); // Emerald #10B981
        private static readonly Color SettingsToggleOnSurfaceColor = new Color(0.063f, 0.725f, 0.506f, 0.22f);
        private static readonly Color SettingsToggleOffColor = new Color(0.937f, 0.267f, 0.267f, 1f); // Crimson #EF4444
        private static readonly Color SettingsToggleOffSurfaceColor = new Color(0.937f, 0.267f, 0.267f, 0.24f);
        private static readonly Color SettingsMutedSliderFillColor = new Color(0.45f, 0.50f, 0.58f, 0.55f);

        private bool pendingBgmMuted;
        private bool pendingSfxMuted;
        private bool isRefreshingSettingsUi;
        private Image bgmMuteToggleBg;
        private Graphic bgmMuteToggleBorder;
        private Text bgmMuteToggleText;
        private Image bgmSliderFill;
        private Image sfxMuteToggleBg;
        private Graphic sfxMuteToggleBorder;
        private Text sfxMuteToggleText;
        private Image sfxSliderFill;

        private void ApplySavedAudioVolume()
        {
            SpikeSettingsData cfg = SpikeSettingsService.Instance.Current;
            AudioListener.volume = 1f;
            SpikeMetaAudioController.SyncVolumesFromSave();
            var presenter = Presentation.Feedback.BallFeedbackPresenter.Instance;
            if (presenter != null && cfg != null)
            {
                presenter.SetBgmVolume(cfg.bgmVolume);
                presenter.SetBgmMuted(cfg.bgmMuted);
                presenter.SetSfxVolume(cfg.sfxVolume);
                presenter.SetSfxMuted(cfg.sfxMuted);
            }
        }

        // =====================================================================
        // SHARED SYSTEM MODALS (Settings, Confirm Reset, Warning, Level-Up)
        // =====================================================================
        private void BuildSettingsModal()
        {
            settingsModalRoot = SpikeMetaVisualFactory.CreateStretchRect("Overlay_Settings_Modal", modalsContainer);
            var dim = SpikeMetaVisualFactory.CreateImage("Dim", settingsModalRoot, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.02f, 0.03f, 0.05f, 0.86f), raycastTarget: true);
            SpikeMetaVisualFactory.StretchFull(dim.rectTransform);

            var card = SpikeMetaVisualFactory.CreateFramedPanel("SettingsCard", settingsModalRoot, SpikeMetaVisualFactory.PanelModal96, SpikeMetaVisualFactory.HairlineStrong, out _);
            card.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            card.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            card.rectTransform.anchoredPosition = Vector2.zero;
            card.rectTransform.sizeDelta = new Vector2(SettingsCardWidth, SettingsCardHeight);
            settingsModalAnimator = MetaModalEntranceAnimator.Attach(card.rectTransform, Vector2.zero);

            var topStripe = SpikeMetaVisualFactory.CreateImage("TopStripe", card.transform, SpikeMetaVisualFactory.GetWhiteSprite(), SpikeMetaVisualFactory.Gold);
            topStripe.rectTransform.anchorMin = new Vector2(0f, 1f);
            topStripe.rectTransform.anchorMax = new Vector2(1f, 1f);
            topStripe.rectTransform.offsetMin = new Vector2(1f, -2.5f);
            topStripe.rectTransform.offsetMax = new Vector2(-1f, 0f);

            var title = SpikeMetaVisualFactory.CreateText("Title", card.transform, "SYSTEM SETTINGS", 23, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleLeft);
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.offsetMin = new Vector2(30f, -58f);
            title.rectTransform.offsetMax = new Vector2(-80f, -18f);

            var closeBtn = SpikeMetaVisualFactory.CreateStyledButton("CloseX", card.transform, string.Empty, SpikeMetaVisualFactory.PanelCharcoal, SpikeMetaVisualFactory.HairlineSoft, Color.white, 14, out var cBg, out _, out _);
            cBg.rectTransform.anchorMin = new Vector2(1f, 1f);
            cBg.rectTransform.anchorMax = new Vector2(1f, 1f);
            cBg.rectTransform.pivot = new Vector2(1f, 1f);
            cBg.rectTransform.anchoredPosition = new Vector2(-24f, -18f);
            cBg.rectTransform.sizeDelta = new Vector2(40f, 40f);
            NightTicketButtonFX.Attach(closeBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.TextSecondary);
            SpikeMetaVisualFactory.CreateIcon("X", cBg.transform, MetaIconKind.Close, SpikeMetaVisualFactory.TextPrimary, new Vector2(18f, 18f));
            closeBtn.onClick.AddListener(SaveAndCloseSettings);
            SpikeMetaAudioController.BindButtonSfx(closeBtn, MetaUiSfxKind.Back);

            bgmSlider = BuildAudioChannelRow(
                card.transform,
                "BGM",
                SettingsBgmHeaderLabel,
                -74f,
                out bgmPctText,
                out bgmSliderFill,
                out bgmMuteToggleBg,
                out bgmMuteToggleBorder,
                out bgmMuteToggleText,
                onSliderChanged: val =>
                {
                    if (isRefreshingSettingsUi) return;
                    if (pendingBgmMuted && val > SettingsSliderAutoUnmuteThreshold)
                    {
                        pendingBgmMuted = false;
                    }
                    RefreshAudioChannelVisuals();
                    float sfxVal = sfxSlider != null ? sfxSlider.value : 0.85f;
                    SpikeMetaAudioController.PreviewSettings(pendingBgmMuted, pendingSfxMuted, val, sfxVal, playPreviewTick: false);
                },
                onToggleMuteClicked: () =>
                {
                    pendingBgmMuted = !pendingBgmMuted;
                    RefreshAudioChannelVisuals();
                    float bgmVal = bgmSlider != null ? bgmSlider.value : 0.80f;
                    float sfxVal = sfxSlider != null ? sfxSlider.value : 0.85f;
                    SpikeMetaAudioController.PreviewSettings(pendingBgmMuted, pendingSfxMuted, bgmVal, sfxVal, playPreviewTick: false);
                });

            sfxSlider = BuildAudioChannelRow(
                card.transform,
                "SFX",
                SettingsSfxHeaderLabel,
                -168f,
                out sfxPctText,
                out sfxSliderFill,
                out sfxMuteToggleBg,
                out sfxMuteToggleBorder,
                out sfxMuteToggleText,
                onSliderChanged: val =>
                {
                    if (isRefreshingSettingsUi) return;
                    if (pendingSfxMuted && val > SettingsSliderAutoUnmuteThreshold)
                    {
                        pendingSfxMuted = false;
                    }
                    RefreshAudioChannelVisuals();
                    float bgmVal = bgmSlider != null ? bgmSlider.value : 0.80f;
                    SpikeMetaAudioController.PreviewSettings(pendingBgmMuted, pendingSfxMuted, bgmVal, val, playPreviewTick: true);
                },
                onToggleMuteClicked: () =>
                {
                    pendingSfxMuted = !pendingSfxMuted;
                    RefreshAudioChannelVisuals();
                    float bgmVal = bgmSlider != null ? bgmSlider.value : 0.80f;
                    float sfxVal = sfxSlider != null ? sfxSlider.value : 0.85f;
                    SpikeMetaAudioController.PreviewSettings(pendingBgmMuted, pendingSfxMuted, bgmVal, sfxVal, playPreviewTick: !pendingSfxMuted);
                });

            // Control Scheme Toggle Row
            var ctrlLabel = SpikeMetaVisualFactory.CreateText("CtrlLbl", card.transform, "GAMEPLAY INPUT", 15, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.MiddleLeft);
            ctrlLabel.rectTransform.anchorMin = new Vector2(0f, 1f);
            ctrlLabel.rectTransform.anchorMax = new Vector2(0.45f, 1f);
            ctrlLabel.rectTransform.offsetMin = new Vector2(30f, -312f);
            ctrlLabel.rectTransform.offsetMax = new Vector2(0f, -268f);

            var ctrlBtn = SpikeMetaVisualFactory.CreateStyledButton(
                "InputToggle",
                card.transform,
                "TOUCH + KEYBOARD HYBRID",
                SpikeMetaVisualFactory.PanelCharcoal,
                SpikeMetaVisualFactory.Cyan,
                SpikeMetaVisualFactory.Cyan,
                14,
                out touchToggleBg,
                out _,
                out touchToggleText,
                pill: false);
            touchToggleBg.rectTransform.anchorMin = new Vector2(1f, 1f);
            touchToggleBg.rectTransform.anchorMax = new Vector2(1f, 1f);
            touchToggleBg.rectTransform.pivot = new Vector2(1f, 1f);
            touchToggleBg.rectTransform.anchoredPosition = new Vector2(-30f, -269f);
            touchToggleBg.rectTransform.sizeDelta = new Vector2(310f, 42f);
            NightTicketButtonFX.Attach(ctrlBtn, NightButtonEffectKind.CornerReticle, SpikeMetaVisualFactory.Cyan);
            ctrlBtn.onClick.AddListener(() =>
            {
                pendingTouchControls = !pendingTouchControls;
                RefreshControlToggleVisual();
            });

            // Reset Save Data Button
            var resetSaveBtn = SpikeMetaVisualFactory.CreateStyledButton(
                "ResetSaveDataBtn",
                card.transform,
                "RESET SAVE DATA",
                SpikeMetaVisualFactory.CrimsonDisabledSurface,
                SpikeMetaVisualFactory.Crimson,
                SpikeMetaVisualFactory.Crimson,
                15,
                out var rstBg,
                out _,
                out _);
            rstBg.rectTransform.anchorMin = new Vector2(0f, 0f);
            rstBg.rectTransform.anchorMax = new Vector2(0f, 0f);
            rstBg.rectTransform.pivot = new Vector2(0f, 0f);
            rstBg.rectTransform.anchoredPosition = new Vector2(30f, 28f);
            rstBg.rectTransform.sizeDelta = new Vector2(236f, 58f);
            NightTicketButtonFX.Attach(resetSaveBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Crimson);
            resetSaveBtn.onClick.AddListener(() =>
            {
                ShowConfirmModal(
                    "RESET SAVE DATA?",
                    "This will reset Account Level, Gold, EXP, Diamonds, Owned Characters, Breakthroughs, and Stage Stars back to starter defaults.",
                    "RESET DATA",
                    () =>
                    {
                        DataService.ResetToNewPlayerSave();
                        SpikeSettingsData preservedCfg = SpikeSettingsService.Instance.Current;
                        if (preservedCfg != null)
                        {
                            DataService.UpdateSettings(
                                preservedCfg.bgmMuted,
                                preservedCfg.sfxMuted,
                                preservedCfg.bgmVolume,
                                preservedCfg.sfxVolume,
                                preservedCfg.useTouchControls);
                        }
                        SelectedCharacterId = DataService.PlayerData.equippedCharacterId;
                        SelectedStageId = null;
                        ApplySavedAudioVolume();
                        OpenSettingsModal();
                        RefreshAllActiveViews();
                    });
            });
            SpikeMetaAudioController.BindButtonSfx(resetSaveBtn, MetaUiSfxKind.Back);

            var saveCloseBtn = SpikeMetaVisualFactory.CreateStyledButton(
                "SaveAndCloseBtn",
                card.transform,
                "SAVE & CLOSE",
                SpikeMetaVisualFactory.Gold,
                SpikeMetaVisualFactory.GoldBright,
                SpikeMetaVisualFactory.TicketInk,
                18,
                out var svBg,
                out _,
                out _);
            svBg.rectTransform.anchorMin = new Vector2(1f, 0f);
            svBg.rectTransform.anchorMax = new Vector2(1f, 0f);
            svBg.rectTransform.pivot = new Vector2(1f, 0f);
            svBg.rectTransform.anchoredPosition = new Vector2(-30f, 28f);
            svBg.rectTransform.sizeDelta = new Vector2(318f, 58f);
            NightTicketButtonFX.Attach(saveCloseBtn, NightButtonEffectKind.FoilWave, SpikeMetaVisualFactory.Gold);
            saveCloseBtn.onClick.AddListener(SaveAndCloseSettings);
            SpikeMetaAudioController.BindButtonSfx(saveCloseBtn, MetaUiSfxKind.Primary);

            settingsModalRoot.gameObject.SetActive(false);
        }

        private static Slider BuildAudioChannelRow(
            Transform parent,
            string channelKey,
            string headerLabel,
            float topY,
            out Text pctText,
            out Image fillImage,
            out Image muteBtnBg,
            out Graphic muteBtnBorder,
            out Text muteBtnText,
            Action<float> onSliderChanged,
            Action onToggleMuteClicked)
        {
            var row = SpikeMetaVisualFactory.CreateAnchoredRect($"Slider_{channelKey}", parent, new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, topY), new Vector2(0f, 76f));
            row.anchorMin = new Vector2(0f, 1f);
            row.anchorMax = new Vector2(1f, 1f);
            row.offsetMin = new Vector2(30f, topY - 76f);
            row.offsetMax = new Vector2(-30f, topY);

            var lbl = SpikeMetaVisualFactory.CreateText("Lbl", row, headerLabel, 14, FontStyle.Bold, SpikeMetaVisualFactory.TextSecondary, TextAnchor.MiddleLeft);
            lbl.rectTransform.anchorMin = new Vector2(0f, 1f);
            lbl.rectTransform.anchorMax = new Vector2(0f, 1f);
            lbl.rectTransform.pivot = new Vector2(0f, 1f);
            lbl.rectTransform.anchoredPosition = new Vector2(0f, 0f);
            lbl.rectTransform.sizeDelta = new Vector2(360f, 34f);

            var muteBtn = SpikeMetaVisualFactory.CreateStyledButton(
                $"{channelKey}MuteToggle",
                row,
                SettingsMuteOnLabel,
                SettingsToggleOnSurfaceColor,
                SettingsToggleOnColor,
                SettingsToggleOnColor,
                13,
                out muteBtnBg,
                out var rawBorder,
                out muteBtnText,
                pill: true);
            muteBtnBorder = (object)rawBorder as Graphic;
            muteBtnBg.rectTransform.anchorMin = new Vector2(1f, 1f);
            muteBtnBg.rectTransform.anchorMax = new Vector2(1f, 1f);
            muteBtnBg.rectTransform.pivot = new Vector2(1f, 1f);
            muteBtnBg.rectTransform.anchoredPosition = new Vector2(0f, 0f);
            muteBtnBg.rectTransform.sizeDelta = new Vector2(132f, 34f);
            muteBtn.onClick.AddListener(() => onToggleMuteClicked?.Invoke());

            pctText = SpikeMetaVisualFactory.CreateText("Pct", row, "80%", 16, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleRight);
            pctText.rectTransform.anchorMin = new Vector2(1f, 1f);
            pctText.rectTransform.anchorMax = new Vector2(1f, 1f);
            pctText.rectTransform.pivot = new Vector2(1f, 1f);
            pctText.rectTransform.anchoredPosition = new Vector2(-142f, 0f);
            pctText.rectTransform.sizeDelta = new Vector2(72f, 34f);

            var sliderGo = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            sliderGo.transform.SetParent(row, false);
            var sRt = sliderGo.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0f, 1f);
            sRt.anchorMax = new Vector2(1f, 1f);
            sRt.offsetMin = new Vector2(0f, -70f);
            sRt.offsetMax = new Vector2(0f, -42f);

            var track = SpikeMetaVisualFactory.CreateImage("Track", sRt, SpikeMetaVisualFactory.GetPillFillSprite(), new Color(1f, 1f, 1f, 0.14f), raycastTarget: true);
            track.type = Image.Type.Sliced;
            track.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            track.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            track.rectTransform.sizeDelta = new Vector2(0f, 10f);

            var fillArea = SpikeMetaVisualFactory.CreateStretchRect("FillArea", sRt, 0f, 9f, 0f, 9f);
            fillImage = SpikeMetaVisualFactory.CreateImage("Fill", fillArea, SpikeMetaVisualFactory.GetPillFillSprite(), SpikeMetaVisualFactory.Vermilion);
            fillImage.type = Image.Type.Sliced;
            SpikeMetaVisualFactory.StretchFull(fillImage.rectTransform);

            var handleSlide = SpikeMetaVisualFactory.CreateStretchRect("HandleArea", sRt, 8f, 0f, 8f, 0f);
            var handle = SpikeMetaVisualFactory.CreateImage("Handle", handleSlide, SpikeMetaVisualFactory.GetPillFillSprite(), Color.white, raycastTarget: true);
            handle.rectTransform.sizeDelta = new Vector2(22f, 22f);

            var slider = sliderGo.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.fillRect = fillImage.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.onValueChanged.AddListener(v => onSliderChanged?.Invoke(v));
            return slider;
        }

        private void RefreshAudioChannelVisuals()
        {
            if (bgmPctText != null && bgmSlider != null)
            {
                bgmPctText.text = $"{Mathf.RoundToInt(bgmSlider.value * 100f)}%";
                bgmPctText.color = pendingBgmMuted ? SpikeMetaVisualFactory.TextSecondary : SpikeMetaVisualFactory.Gold;
            }
            if (bgmSliderFill != null)
            {
                bgmSliderFill.color = pendingBgmMuted ? SettingsMutedSliderFillColor : SpikeMetaVisualFactory.Vermilion;
            }
            ApplyMuteToggleStyle(bgmMuteToggleBg, bgmMuteToggleBorder, bgmMuteToggleText, pendingBgmMuted);

            if (sfxPctText != null && sfxSlider != null)
            {
                sfxPctText.text = $"{Mathf.RoundToInt(sfxSlider.value * 100f)}%";
                sfxPctText.color = pendingSfxMuted ? SpikeMetaVisualFactory.TextSecondary : SpikeMetaVisualFactory.Gold;
            }
            if (sfxSliderFill != null)
            {
                sfxSliderFill.color = pendingSfxMuted ? SettingsMutedSliderFillColor : SpikeMetaVisualFactory.Vermilion;
            }
            ApplyMuteToggleStyle(sfxMuteToggleBg, sfxMuteToggleBorder, sfxMuteToggleText, pendingSfxMuted);
        }

        private static void ApplyMuteToggleStyle(Image toggleBg, Graphic toggleBorder, Text toggleText, bool isMuted)
        {
            Color accent = isMuted ? SettingsToggleOffColor : SettingsToggleOnColor;
            Color surface = isMuted ? SettingsToggleOffSurfaceColor : SettingsToggleOnSurfaceColor;
            if (toggleBg != null) toggleBg.color = surface;
            if (toggleBorder != null) toggleBorder.color = accent;
            if (toggleText != null)
            {
                toggleText.text = isMuted ? SettingsMuteOffLabel : SettingsMuteOnLabel;
                toggleText.color = accent;
            }
        }

        private void RefreshControlToggleVisual()
        {
            touchToggleText.text = pendingTouchControls ? "TOUCH + KEYBOARD (ACTIVE)" : "KEYBOARD PRIORITY";
            touchToggleText.color = pendingTouchControls ? SpikeMetaVisualFactory.Cyan : SpikeMetaVisualFactory.Gold;
        }

        public void OpenSettingsModal()
        {
            SpikeSettingsData cfg = SpikeSettingsService.Instance.Current;
            pendingBgmMuted = cfg != null && cfg.bgmMuted;
            pendingSfxMuted = cfg != null && cfg.sfxMuted;
            float bgmVol = cfg != null ? cfg.bgmVolume : 0.80f;
            float sfxVol = cfg != null ? cfg.sfxVolume : 0.85f;

            isRefreshingSettingsUi = true;
            bgmSlider.SetValueWithoutNotify(bgmVol);
            sfxSlider.SetValueWithoutNotify(sfxVol);
            isRefreshingSettingsUi = false;

            pendingTouchControls = cfg != null ? cfg.useTouchControls : DataService.PlayerData.useTouchControls;
            RefreshAudioChannelVisuals();
            RefreshControlToggleVisual();
            settingsModalRoot.gameObject.SetActive(true);
            settingsModalRoot.SetAsLastSibling();
            if (settingsModalAnimator != null) settingsModalAnimator.PlayEntrance();
        }

        private void SaveAndCloseSettings()
        {
            SpikeSettingsService.Instance.UpdateAll(
                pendingBgmMuted,
                pendingSfxMuted,
                bgmSlider.value,
                sfxSlider.value,
                pendingTouchControls);
            DataService.UpdateSettings(
                pendingBgmMuted,
                pendingSfxMuted,
                bgmSlider.value,
                sfxSlider.value,
                pendingTouchControls);
            ApplySavedAudioVolume();
            settingsModalRoot.gameObject.SetActive(false);
        }

        private void BuildWarningModal()
        {
            warningModalRoot = SpikeMetaVisualFactory.CreateStretchRect("Modal_Resource_Warning", modalsContainer);
            var dim = SpikeMetaVisualFactory.CreateImage("Dim", warningModalRoot, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.02f, 0.03f, 0.05f, 0.86f), raycastTarget: true);
            SpikeMetaVisualFactory.StretchFull(dim.rectTransform);

            var card = SpikeMetaVisualFactory.CreateFramedPanel("WarningCard", warningModalRoot, SpikeMetaVisualFactory.PanelModal96, SpikeMetaVisualFactory.HairlineStrong, out _);
            card.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            card.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            card.rectTransform.anchoredPosition = Vector2.zero;
            card.rectTransform.sizeDelta = new Vector2(580f, 300f);
            warningModalAnimator = MetaModalEntranceAnimator.Attach(card.rectTransform, Vector2.zero);

            var topStripe = SpikeMetaVisualFactory.CreateImage("TopStripe", card.transform, SpikeMetaVisualFactory.GetWhiteSprite(), SpikeMetaVisualFactory.Gold);
            topStripe.rectTransform.anchorMin = new Vector2(0f, 1f);
            topStripe.rectTransform.anchorMax = new Vector2(1f, 1f);
            topStripe.rectTransform.offsetMin = new Vector2(1f, -2.5f);
            topStripe.rectTransform.offsetMax = new Vector2(-1f, 0f);

            var icon = SpikeMetaVisualFactory.CreateIcon("WarnIcon", card.transform, MetaIconKind.Warning, SpikeMetaVisualFactory.Gold, new Vector2(28f, 28f));
            icon.rectTransform.anchorMin = new Vector2(0f, 1f);
            icon.rectTransform.anchorMax = new Vector2(0f, 1f);
            icon.rectTransform.pivot = new Vector2(0f, 1f);
            icon.rectTransform.anchoredPosition = new Vector2(28f, -24f);

            warningTitleText = SpikeMetaVisualFactory.CreateText("Title", card.transform, "NOTICE", 21, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleLeft);
            warningTitleText.rectTransform.anchorMin = new Vector2(0f, 1f);
            warningTitleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            warningTitleText.rectTransform.offsetMin = new Vector2(68f, -58f);
            warningTitleText.rectTransform.offsetMax = new Vector2(-28f, -20f);

            warningBodyText = SpikeMetaVisualFactory.CreateText("Body", card.transform, "", 15, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.UpperLeft, wrap: true);
            warningBodyText.lineSpacing = 1.32f;
            warningBodyText.rectTransform.anchorMin = new Vector2(0f, 0f);
            warningBodyText.rectTransform.anchorMax = new Vector2(1f, 1f);
            warningBodyText.rectTransform.offsetMin = new Vector2(28f, 96f);
            warningBodyText.rectTransform.offsetMax = new Vector2(-28f, -74f);

            var closeBtn = SpikeMetaVisualFactory.CreateStyledButton("CloseBtn", card.transform, "CLOSE", SpikeMetaVisualFactory.PanelCharcoal, SpikeMetaVisualFactory.HairlineStrong, SpikeMetaVisualFactory.TextPrimary, 15, out var clBg, out _, out _);
            clBg.rectTransform.anchorMin = new Vector2(0f, 0f);
            clBg.rectTransform.anchorMax = new Vector2(0f, 0f);
            clBg.rectTransform.pivot = new Vector2(0f, 0f);
            clBg.rectTransform.anchoredPosition = new Vector2(28f, 22f);
            clBg.rectTransform.sizeDelta = new Vector2(210f, 54f);
            NightTicketButtonFX.Attach(closeBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.TextSecondary);
            closeBtn.onClick.AddListener(() => warningModalRoot.gameObject.SetActive(false));
            SpikeMetaAudioController.BindButtonSfx(closeBtn, MetaUiSfxKind.Back);

            warningPrimaryBtn = SpikeMetaVisualFactory.CreateStyledButton("ActionBtn", card.transform, "GO", SpikeMetaVisualFactory.Gold, SpikeMetaVisualFactory.GoldBright, SpikeMetaVisualFactory.TicketInk, 16, out var actBg, out _, out warningPrimaryLabel);
            actBg.rectTransform.anchorMin = new Vector2(1f, 0f);
            actBg.rectTransform.anchorMax = new Vector2(1f, 0f);
            actBg.rectTransform.pivot = new Vector2(1f, 0f);
            actBg.rectTransform.anchoredPosition = new Vector2(-28f, 22f);
            actBg.rectTransform.sizeDelta = new Vector2(286f, 54f);
            NightTicketButtonFX.Attach(warningPrimaryBtn, NightButtonEffectKind.FoilWave, SpikeMetaVisualFactory.Gold);
            warningPrimaryBtn.onClick.AddListener(() =>
            {
                warningModalRoot.gameObject.SetActive(false);
                pendingWarningAction?.Invoke();
            });
            SpikeMetaAudioController.BindButtonSfx(warningPrimaryBtn, MetaUiSfxKind.Primary);

            warningModalRoot.gameObject.SetActive(false);
        }

        public void ShowResourceWarning(string title, string body, string primaryActionLabel = null, Action onPrimaryAction = null)
        {
            warningTitleText.text = title ?? "NOTICE";
            warningBodyText.text = body ?? string.Empty;
            pendingWarningAction = onPrimaryAction;
            bool hasPrimary = !string.IsNullOrEmpty(primaryActionLabel) && onPrimaryAction != null;
            warningPrimaryBtn.gameObject.SetActive(hasPrimary);
            if (hasPrimary) warningPrimaryLabel.text = primaryActionLabel;
            warningModalRoot.gameObject.SetActive(true);
            warningModalRoot.SetAsLastSibling();
            if (warningModalAnimator != null) warningModalAnimator.PlayEntrance();
        }

        private void BuildConfirmModal()
        {
            confirmModalRoot = SpikeMetaVisualFactory.CreateStretchRect("Modal_Confirm_Dialog", modalsContainer);
            var dim = SpikeMetaVisualFactory.CreateImage("Dim", confirmModalRoot, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.02f, 0.03f, 0.05f, 0.88f), raycastTarget: true);
            SpikeMetaVisualFactory.StretchFull(dim.rectTransform);

            var card = SpikeMetaVisualFactory.CreateFramedPanel("ConfirmCard", confirmModalRoot, SpikeMetaVisualFactory.PanelModal96, SpikeMetaVisualFactory.HairlineStrong, out _);
            card.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            card.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            card.rectTransform.anchoredPosition = Vector2.zero;
            card.rectTransform.sizeDelta = new Vector2(560f, 290f);
            confirmModalAnimator = MetaModalEntranceAnimator.Attach(card.rectTransform, Vector2.zero);

            var topStripe = SpikeMetaVisualFactory.CreateImage("TopStripe", card.transform, SpikeMetaVisualFactory.GetWhiteSprite(), SpikeMetaVisualFactory.Crimson);
            topStripe.rectTransform.anchorMin = new Vector2(0f, 1f);
            topStripe.rectTransform.anchorMax = new Vector2(1f, 1f);
            topStripe.rectTransform.offsetMin = new Vector2(1f, -2.5f);
            topStripe.rectTransform.offsetMax = new Vector2(-1f, 0f);

            confirmTitleText = SpikeMetaVisualFactory.CreateText("Title", card.transform, "CONFIRM", 22, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleLeft);
            confirmTitleText.rectTransform.anchorMin = new Vector2(0f, 1f);
            confirmTitleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            confirmTitleText.rectTransform.offsetMin = new Vector2(28f, -56f);
            confirmTitleText.rectTransform.offsetMax = new Vector2(-28f, -18f);

            confirmBodyText = SpikeMetaVisualFactory.CreateText("Body", card.transform, "", 15, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.UpperLeft, wrap: true);
            confirmBodyText.lineSpacing = 1.3f;
            confirmBodyText.rectTransform.anchorMin = new Vector2(0f, 0f);
            confirmBodyText.rectTransform.anchorMax = new Vector2(1f, 1f);
            confirmBodyText.rectTransform.offsetMin = new Vector2(28f, 94f);
            confirmBodyText.rectTransform.offsetMax = new Vector2(-28f, -68f);

            var cancelBtn = SpikeMetaVisualFactory.CreateStyledButton("CancelBtn", card.transform, "CANCEL", SpikeMetaVisualFactory.PanelCharcoal, SpikeMetaVisualFactory.HairlineStrong, SpikeMetaVisualFactory.TextPrimary, 15, out var cBg, out _, out _);
            cBg.rectTransform.anchorMin = new Vector2(0f, 0f);
            cBg.rectTransform.anchorMax = new Vector2(0f, 0f);
            cBg.rectTransform.pivot = new Vector2(0f, 0f);
            cBg.rectTransform.anchoredPosition = new Vector2(28f, 22f);
            cBg.rectTransform.sizeDelta = new Vector2(228f, 54f);
            NightTicketButtonFX.Attach(cancelBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.TextSecondary);
            cancelBtn.onClick.AddListener(() => confirmModalRoot.gameObject.SetActive(false));
            SpikeMetaAudioController.BindButtonSfx(cancelBtn, MetaUiSfxKind.Back);

            var okBtn = SpikeMetaVisualFactory.CreateStyledButton("ConfirmBtn", card.transform, "CONFIRM", SpikeMetaVisualFactory.Crimson, SpikeMetaVisualFactory.HairlineStrong, Color.white, 16, out var okBg, out _, out confirmBtnLabel);
            okBg.rectTransform.anchorMin = new Vector2(1f, 0f);
            okBg.rectTransform.anchorMax = new Vector2(1f, 0f);
            okBg.rectTransform.pivot = new Vector2(1f, 0f);
            okBg.rectTransform.anchoredPosition = new Vector2(-28f, 22f);
            okBg.rectTransform.sizeDelta = new Vector2(250f, 54f);
            NightTicketButtonFX.Attach(okBtn, NightButtonEffectKind.CornerReticle, SpikeMetaVisualFactory.Crimson);
            okBtn.onClick.AddListener(() =>
            {
                confirmModalRoot.gameObject.SetActive(false);
                pendingConfirmAction?.Invoke();
            });
            SpikeMetaAudioController.BindButtonSfx(okBtn, MetaUiSfxKind.Primary);

            confirmModalRoot.gameObject.SetActive(false);
        }

        public void ShowConfirmModal(string title, string body, string confirmLabel, Action onConfirm)
        {
            confirmTitleText.text = title ?? "CONFIRM";
            confirmBodyText.text = body ?? string.Empty;
            confirmBtnLabel.text = confirmLabel ?? "CONFIRM";
            pendingConfirmAction = onConfirm;
            confirmModalRoot.gameObject.SetActive(true);
            confirmModalRoot.SetAsLastSibling();
            if (confirmModalAnimator != null) confirmModalAnimator.PlayEntrance();
        }

        private void BuildAccountLevelUpModal()
        {
            levelUpModalRoot = SpikeMetaVisualFactory.CreateStretchRect("Modal_Account_LevelUp", modalsContainer);
            var dim = SpikeMetaVisualFactory.CreateImage("Dim", levelUpModalRoot, SpikeMetaVisualFactory.GetWhiteSprite(), new Color(0.02f, 0.03f, 0.05f, 0.88f), raycastTarget: true);
            SpikeMetaVisualFactory.StretchFull(dim.rectTransform);

            var card = SpikeMetaVisualFactory.CreateFramedPanel("LvUpCard", levelUpModalRoot, SpikeMetaVisualFactory.PanelModal96, SpikeMetaVisualFactory.Gold, out _);
            card.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            card.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            card.rectTransform.anchoredPosition = Vector2.zero;
            card.rectTransform.sizeDelta = new Vector2(540f, 290f);
            levelUpModalAnimator = MetaModalEntranceAnimator.Attach(card.rectTransform, Vector2.zero);

            var topStripe = SpikeMetaVisualFactory.CreateImage("TopStripe", card.transform, SpikeMetaVisualFactory.GetWhiteSprite(), SpikeMetaVisualFactory.Gold);
            topStripe.rectTransform.anchorMin = new Vector2(0f, 1f);
            topStripe.rectTransform.anchorMax = new Vector2(1f, 1f);
            topStripe.rectTransform.offsetMin = new Vector2(1f, -2.5f);
            topStripe.rectTransform.offsetMax = new Vector2(-1f, 0f);

            levelUpTitleText = SpikeMetaVisualFactory.CreateText("Title", card.transform, "ACCOUNT LEVEL UP!", 25, FontStyle.Bold, SpikeMetaVisualFactory.Gold, TextAnchor.MiddleCenter);
            levelUpTitleText.rectTransform.anchorMin = new Vector2(0f, 1f);
            levelUpTitleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            levelUpTitleText.rectTransform.offsetMin = new Vector2(24f, -68f);
            levelUpTitleText.rectTransform.offsetMax = new Vector2(-24f, -22f);

            levelUpBodyText = SpikeMetaVisualFactory.CreateText("Body", card.transform, "REACHED LV.2\n+1 DIAMOND REWARD!", 18, FontStyle.Bold, SpikeMetaVisualFactory.TextPrimary, TextAnchor.MiddleCenter, wrap: true);
            levelUpBodyText.lineSpacing = 1.35f;
            levelUpBodyText.rectTransform.anchorMin = new Vector2(0f, 0f);
            levelUpBodyText.rectTransform.anchorMax = new Vector2(1f, 1f);
            levelUpBodyText.rectTransform.offsetMin = new Vector2(28f, 94f);
            levelUpBodyText.rectTransform.offsetMax = new Vector2(-28f, -72f);

            var okBtn = SpikeMetaVisualFactory.CreateStyledButton("ClaimBtn", card.transform, "CLAIM REWARD", SpikeMetaVisualFactory.Gold, SpikeMetaVisualFactory.GoldBright, SpikeMetaVisualFactory.TicketInk, 16, out var okBg, out _, out _);
            okBg.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            okBg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            okBg.rectTransform.pivot = new Vector2(0.5f, 0f);
            okBg.rectTransform.anchoredPosition = new Vector2(0f, 22f);
            okBg.rectTransform.sizeDelta = new Vector2(240f, 54f);
            NightTicketButtonFX.Attach(okBtn, NightButtonEffectKind.FoilWave, SpikeMetaVisualFactory.Gold);
            okBtn.onClick.AddListener(() => levelUpModalRoot.gameObject.SetActive(false));
            SpikeMetaAudioController.BindButtonSfx(okBtn, MetaUiSfxKind.Primary);

            levelUpModalRoot.gameObject.SetActive(false);
        }

        public void ShowAccountLevelUpModal(int newLevel, int diamondsEarned)
        {
            levelUpTitleText.text = $"COACH LEVEL {newLevel} REACHED!";
            levelUpBodyText.text = $"Congratulations!\n<color=#38BDF8>+{diamondsEarned} DIAMOND REWARD ADDED</color>";
            levelUpModalRoot.gameObject.SetActive(true);
            levelUpModalRoot.SetAsLastSibling();
            if (levelUpModalAnimator != null) levelUpModalAnimator.PlayEntrance();
        }
    }
}

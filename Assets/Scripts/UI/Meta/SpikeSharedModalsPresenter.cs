using System;
using Native;
using Spike.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Spike.UI.Meta
{
    [DisallowMultipleComponent]
    public sealed class SpikeSharedModalsPresenter : MonoBehaviour
    {
        public const string SpikeAssistRowObjectName = "Row_SpikeAssist";
        public const string SpikeAssistLabelText = "HỖ TRỢ ĐẬP BÓNG (SPIKE ASSIST)";
        public const string LanguageRowObjectName = "Row_Language";
        private const float SliderAutoUnmuteThreshold = 0.005f;
        private const float SpikeAssistExtraModalHeight = 60f;
        private const float SpikeAssistRowHeight = 48f;
        private const float LanguageExtraModalHeight = 62f;
        private const float LanguageRowHeight = 50f;
        private const float LanguageButtonWidth = 360f;
        private static readonly Color ToggleOnColor = new Color(0.063f, 0.725f, 0.506f, 1f);
        private static readonly Color ToggleOnSurface = new Color(0.063f, 0.725f, 0.506f, 0.22f);
        private static readonly Color ToggleOffColor = new Color(0.937f, 0.267f, 0.267f, 1f);
        private static readonly Color ToggleOffSurface = new Color(0.937f, 0.267f, 0.267f, 0.24f);
        private static readonly Color MutedSliderFillColor = new Color(0.45f, 0.50f, 0.58f, 0.55f);

        public static SpikeSharedModalsPresenter Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            Instance = null;
        }

        [Header("Settings Modal")]
        [SerializeField] private RectTransform settingsModalRoot;
        [SerializeField] private MetaModalEntranceAnimator settingsModalAnimator;
        [SerializeField] private Button settingsCloseXBtn;
        [SerializeField] private Slider bgmSlider;
        [SerializeField] private Image bgmSliderFill;
        [SerializeField] private Text bgmPctText;
        [SerializeField] private Button bgmMuteToggleBtn;
        [SerializeField] private Image bgmMuteToggleBg;
        [SerializeField] private Image bgmMuteToggleBorder;
        [SerializeField] private Text bgmMuteToggleText;

        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Image sfxSliderFill;
        [SerializeField] private Text sfxPctText;
        [SerializeField] private Button sfxMuteToggleBtn;
        [SerializeField] private Image sfxMuteToggleBg;
        [SerializeField] private Image sfxMuteToggleBorder;
        [SerializeField] private Text sfxMuteToggleText;

        [SerializeField] private Button inputToggleBtn;
        [SerializeField] private Image touchToggleBg;
        [SerializeField] private Text touchToggleText;
        [SerializeField] private Button resetSaveDataBtn;
        [SerializeField] private Button saveAndCloseBtn;

        [Header("Resource Warning Modal")]
        [SerializeField] private RectTransform warningModalRoot;
        [SerializeField] private MetaModalEntranceAnimator warningModalAnimator;
        [SerializeField] private Text warningTitleText;
        [SerializeField] private Text warningBodyText;
        [SerializeField] private Button warningCloseBtn;
        [SerializeField] private Button warningPrimaryBtn;
        [SerializeField] private Text warningPrimaryLabel;

        [Header("Confirm Dialog Modal")]
        [SerializeField] private RectTransform confirmModalRoot;
        [SerializeField] private MetaModalEntranceAnimator confirmModalAnimator;
        [SerializeField] private Text confirmTitleText;
        [SerializeField] private Text confirmBodyText;
        [SerializeField] private Button confirmCancelBtn;
        [SerializeField] private Button confirmAcceptBtn;
        [SerializeField] private Text confirmAcceptLabel;

        [Header("Account Level-Up Modal")]
        [SerializeField] private RectTransform levelUpModalRoot;
        [SerializeField] private MetaModalEntranceAnimator levelUpModalAnimator;
        [SerializeField] private Text levelUpTitleText;
        [SerializeField] private Text levelUpBodyText;
        [SerializeField] private Button levelUpContinueBtn;

        private bool pendingBgmMuted;
        private bool pendingSfxMuted;
        private bool pendingTouchControls = true;
        private bool pendingSpikeAssist = true;
        private string pendingLanguageCode = SpikeSettingsService.LangEn;
        private SpikeSettingsData snapshotBeforeEdit;
        private bool hasSnapshotBeforeEdit;
        private bool isRefreshingSettingsUi;
        private Action pendingWarningAction;
        private Action pendingConfirmAction;
        private SpikeSettingsService subscribedSettings;

        private RectTransform spikeAssistRowRoot;
        private Button spikeAssistToggleBtn;
        private Image spikeAssistRowBg;
        private Image spikeAssistBoxBorder;
        private Image spikeAssistBoxFill;
        private Text spikeAssistTickText;
        private Text spikeAssistStateText;
        private Text spikeAssistTitleLabel;

        private RectTransform languageRowRoot;
        private Button languageToggleBtn;
        private Image languageToggleBtnBg;
        private Text languageRowLabelText;
        private Text languageValueText;

        public RectTransform SettingsModalRoot => settingsModalRoot;
        public RectTransform WarningModalRoot => warningModalRoot;
        public RectTransform ConfirmModalRoot => confirmModalRoot;
        public RectTransform LevelUpModalRoot => levelUpModalRoot;
        public Text ConfirmTitleText => confirmTitleText;
        public Text ConfirmBodyText => confirmBodyText;
        public Text LevelUpTitleText => levelUpTitleText;
        public Text LevelUpBodyText => levelUpBodyText;
        public bool HasOpenModal =>
            MetaModalEntranceAnimator.IsModalLogicallyOpen(confirmModalRoot, confirmModalAnimator) ||
            MetaModalEntranceAnimator.IsModalLogicallyOpen(warningModalRoot, warningModalAnimator) ||
            MetaModalEntranceAnimator.IsModalLogicallyOpen(levelUpModalRoot, levelUpModalAnimator) ||
            MetaModalEntranceAnimator.IsModalLogicallyOpen(settingsModalRoot, settingsModalAnimator);
        public Button SettingsCloseXBtn => settingsCloseXBtn;
        public Slider BgmSlider => bgmSlider;
        public Button BgmMuteToggleBtn => bgmMuteToggleBtn;
        public Slider SfxSlider => sfxSlider;
        public Button SfxMuteToggleBtn => sfxMuteToggleBtn;
        public Button InputToggleBtn => inputToggleBtn;
        public Button SpikeAssistToggleBtn => spikeAssistToggleBtn;
        public bool PendingSpikeAssist => pendingSpikeAssist;
        public Button LanguageToggleBtn => languageToggleBtn;
        public string PendingLanguageCode => pendingLanguageCode;
        public Button ResetSaveDataBtn => resetSaveDataBtn;
        public Button SaveAndCloseBtn => saveAndCloseBtn;
        public Button WarningCloseBtn => warningCloseBtn;
        public Button WarningPrimaryBtn => warningPrimaryBtn;
        public Button ConfirmCancelBtn => confirmCancelBtn;
        public Button ConfirmAcceptBtn => confirmAcceptBtn;
        public Button LevelUpContinueBtn => levelUpContinueBtn;

        public void AssignEditorReferences(
            RectTransform setRoot, MetaModalEntranceAnimator setAnim, Button closeX,
            Slider bgmSld, Image bgmFill, Text bgmPct, Button bgmMuteBtn, Image bgmMuteBg, Image bgmMuteBorder, Text bgmMuteTxt,
            Slider sfxSld, Image sfxFill, Text sfxPct, Button sfxMuteBtn, Image sfxMuteBg, Image sfxMuteBorder, Text sfxMuteTxt,
            Button inputBtn, Image inputBg, Text inputTxt, Button rstBtn, Button saveBtn,
            RectTransform warnRoot, MetaModalEntranceAnimator warnAnim, Text warnTitle, Text warnBody, Button warnCancel, Button warnPrimary, Text warnPrimLbl,
            RectTransform confRoot, MetaModalEntranceAnimator confAnim, Text confTitle, Text confBody, Button confCancel, Button confAccept, Text confAccLbl,
            RectTransform lvRoot, MetaModalEntranceAnimator lvAnim, Text lvTitle, Text lvBody, Button lvCont)
        {
            settingsModalRoot = setRoot;
            settingsModalAnimator = setAnim;
            settingsCloseXBtn = closeX;
            bgmSlider = bgmSld;
            bgmSliderFill = bgmFill;
            bgmPctText = bgmPct;
            bgmMuteToggleBtn = bgmMuteBtn;
            bgmMuteToggleBg = bgmMuteBg;
            bgmMuteToggleBorder = bgmMuteBorder;
            bgmMuteToggleText = bgmMuteTxt;
            sfxSlider = sfxSld;
            sfxSliderFill = sfxFill;
            sfxPctText = sfxPct;
            sfxMuteToggleBtn = sfxMuteBtn;
            sfxMuteToggleBg = sfxMuteBg;
            sfxMuteToggleBorder = sfxMuteBorder;
            sfxMuteToggleText = sfxMuteTxt;
            inputToggleBtn = inputBtn;
            touchToggleBg = inputBg;
            touchToggleText = inputTxt;
            resetSaveDataBtn = rstBtn;
            saveAndCloseBtn = saveBtn;

            warningModalRoot = warnRoot;
            warningModalAnimator = warnAnim;
            warningTitleText = warnTitle;
            warningBodyText = warnBody;
            warningCloseBtn = warnCancel;
            warningPrimaryBtn = warnPrimary;
            warningPrimaryLabel = warnPrimLbl;

            confirmModalRoot = confRoot;
            confirmModalAnimator = confAnim;
            confirmTitleText = confTitle;
            confirmBodyText = confBody;
            confirmCancelBtn = confCancel;
            confirmAcceptBtn = confAccept;
            confirmAcceptLabel = confAccLbl;

            levelUpModalRoot = lvRoot;
            levelUpModalAnimator = lvAnim;
            levelUpTitleText = lvTitle;
            levelUpBodyText = lvBody;
            levelUpContinueBtn = lvCont;
            BindModalControls();
        }

        private void Awake()
        {
            Instance = this;
            BindModalControls();
        }

        private void OnEnable()
        {
            Instance = this;
            subscribedSettings = SpikeSettingsService.Instance;
            if (subscribedSettings != null)
            {
                subscribedSettings.OnLanguageChanged -= HandleExternalLanguageChanged;
                subscribedSettings.OnLanguageChanged += HandleExternalLanguageChanged;
            }
            BindModalControls();
        }

        private void OnDisable()
        {
            if (subscribedSettings != null)
            {
                subscribedSettings.OnLanguageChanged -= HandleExternalLanguageChanged;
                subscribedSettings = null;
            }
        }

        private void HandleExternalLanguageChanged(string langCode)
        {
            pendingLanguageCode = SpikeSettingsService.NormalizeLanguageCode(langCode);
            RefreshControlToggleVisual();
            RefreshSpikeAssistVisual();
            RefreshLanguageToggleVisual();
            RefreshSettingsModalLocalizedLabels();
        }

        private void BindModalControls()
        {
            // CloseX on Settings ALWAYS discards/reverts unsaved changes (overriding any scene-serialized Save listener).
            if (settingsCloseXBtn != null)
            {
                int persistentCount = settingsCloseXBtn.onClick.GetPersistentEventCount();
                for (int i = 0; i < persistentCount; i++)
                {
                    settingsCloseXBtn.onClick.SetPersistentListenerState(i, UnityEngine.Events.UnityEventCallState.Off);
                }
                settingsCloseXBtn.onClick.RemoveListener(SaveAndCloseSettings);
                settingsCloseXBtn.onClick.RemoveListener(DiscardAndCloseSettings);
                settingsCloseXBtn.onClick.AddListener(DiscardAndCloseSettings);
            }

            BindRuntimeFallbackIfNoPersistent(saveAndCloseBtn, SaveAndCloseSettings);
            BindRuntimeFallbackIfNoPersistent(inputToggleBtn, ToggleControlScheme);
            BindRuntimeFallbackIfNoPersistent(bgmMuteToggleBtn, ToggleBgmMute);
            BindRuntimeFallbackIfNoPersistent(sfxMuteToggleBtn, ToggleSfxMute);
            BindRuntimeFallbackIfNoPersistent(resetSaveDataBtn, PromptResetSaveData);
            BindRuntimeFallbackIfNoPersistent(warningCloseBtn, CloseWarningModal);
            BindRuntimeFallbackIfNoPersistent(warningPrimaryBtn, ExecuteWarningPrimaryAction);
            BindRuntimeFallbackIfNoPersistent(confirmCancelBtn, CloseConfirmModal);
            BindRuntimeFallbackIfNoPersistent(confirmAcceptBtn, ExecuteConfirmAction);
            BindRuntimeFallbackIfNoPersistent(levelUpContinueBtn, CloseLevelUpModal);

            if (bgmSlider != null && bgmSlider.onValueChanged.GetPersistentEventCount() == 0)
            {
                bgmSlider.onValueChanged.RemoveListener(OnBgmSliderValueChanged);
                bgmSlider.onValueChanged.AddListener(OnBgmSliderValueChanged);
            }
            if (sfxSlider != null && sfxSlider.onValueChanged.GetPersistentEventCount() == 0)
            {
                sfxSlider.onValueChanged.RemoveListener(OnSfxSliderValueChanged);
                sfxSlider.onValueChanged.AddListener(OnSfxSliderValueChanged);
            }

            NormalizeAudioSliderHandle(bgmSlider);
            NormalizeAudioSliderHandle(sfxSlider);
            EnsureSpikeAssistCheckboxRow();
            EnsureLanguageToggleRow();
        }

        internal static void NormalizeAudioSliderHandle(Slider sld)
        {
            if (sld == null || sld.handleRect == null) return;
            // Slim background track & fill area (10px height) so the 28x28 circular drag handle has crisp tactile relief!
            Transform bgTr = sld.transform.Find("Background");
            if (bgTr is RectTransform bgRt)
            {
                bgRt.anchorMin = new Vector2(0f, 0.5f);
                bgRt.anchorMax = new Vector2(1f, 0.5f);
                bgRt.pivot = new Vector2(0.5f, 0.5f);
                bgRt.anchoredPosition = Vector2.zero;
                bgRt.sizeDelta = new Vector2(0f, 10f);
            }
            if (sld.fillRect != null && sld.fillRect.parent is RectTransform fillAreaRt && fillAreaRt != sld.transform)
            {
                fillAreaRt.anchorMin = new Vector2(0f, 0.5f);
                fillAreaRt.anchorMax = new Vector2(1f, 0.5f);
                fillAreaRt.pivot = new Vector2(0.5f, 0.5f);
                fillAreaRt.anchoredPosition = Vector2.zero;
                fillAreaRt.sizeDelta = new Vector2(-12f, 10f);
            }
            RectTransform hRt = sld.handleRect;
            RectTransform areaRt = hRt.parent as RectTransform;
            if (areaRt != null && areaRt != sld.transform)
            {
                areaRt.anchorMin = new Vector2(0f, 0.5f);
                areaRt.anchorMax = new Vector2(1f, 0.5f);
                areaRt.pivot = new Vector2(0.5f, 0.5f);
                areaRt.anchoredPosition = new Vector2(areaRt.anchoredPosition.x, 0f);
                areaRt.sizeDelta = new Vector2(areaRt.sizeDelta.x, 28f);
                // Slider.UpdateVisuals() forces handleRect.anchorMin.y = 0, anchorMax.y = 1 on horizontal sliders;
                // with areaRt.height == 28f and hRt.sizeDelta == (28f, 0f), handle renders at exact 28x28 (1.00:1)!
                hRt.pivot = new Vector2(0.5f, 0.5f);
                hRt.anchoredPosition = Vector2.zero;
                hRt.sizeDelta = new Vector2(28f, 0f);
            }
            else
            {
                hRt.anchorMin = new Vector2(hRt.anchorMin.x, 0.5f);
                hRt.anchorMax = new Vector2(hRt.anchorMax.x, 0.5f);
                hRt.pivot = new Vector2(0.5f, 0.5f);
                hRt.anchoredPosition = new Vector2(hRt.anchoredPosition.x, 0f);
                hRt.sizeDelta = new Vector2(28f, 28f);
            }
            Image hImg = hRt.GetComponent<Image>();
            if (hImg != null)
            {
                hImg.preserveAspect = true;
            }
        }

        private static void BindRuntimeFallbackIfNoPersistent(Button btn, UnityEngine.Events.UnityAction action)
        {
            if (btn == null || action == null || btn.onClick.GetPersistentEventCount() > 0) return;
            btn.onClick.RemoveListener(action);
            btn.onClick.AddListener(action);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public bool TryHandleEscapeClose()
        {
            if (MetaModalEntranceAnimator.IsModalLogicallyOpen(confirmModalRoot, confirmModalAnimator))
            {
                CloseConfirmModal();
                return true;
            }
            if (MetaModalEntranceAnimator.IsModalLogicallyOpen(warningModalRoot, warningModalAnimator))
            {
                CloseWarningModal();
                return true;
            }
            if (MetaModalEntranceAnimator.IsModalLogicallyOpen(levelUpModalRoot, levelUpModalAnimator))
            {
                CloseLevelUpModal();
                return true;
            }
            if (MetaModalEntranceAnimator.IsModalLogicallyOpen(settingsModalRoot, settingsModalAnimator))
            {
                DiscardAndCloseSettings();
                return true;
            }
            return false;
        }

        public void DiscardAndCloseSettings()
        {
            EnsureSpikeAssistCheckboxRow();
            EnsureLanguageToggleRow();
            SpikeSettingsData cfg = hasSnapshotBeforeEdit && snapshotBeforeEdit != null
                ? snapshotBeforeEdit
                : SpikeSettingsService.Instance.Current;
            PlayerSaveData p = SpikeMetaDataService.Instance.PlayerData;
            bool committedSpikeAssist = cfg == null || cfg.enableSpikeAssist;
            string committedLanguage = cfg != null
                ? SpikeSettingsService.NormalizeLanguageCode(cfg.languageCode)
                : SpikeSettingsService.Instance.CurrentLanguageCode;
            hasSnapshotBeforeEdit = false;

            if (!string.Equals(SpikeSettingsService.Instance.CurrentLanguageCode, committedLanguage, StringComparison.OrdinalIgnoreCase))
            {
                SpikeSettingsService.Instance.SetLanguage(committedLanguage, autoSave: false);
            }

            isRefreshingSettingsUi = true;
            try
            {
                pendingBgmMuted = cfg != null && cfg.bgmMuted;
                pendingSfxMuted = cfg != null && cfg.sfxMuted;
                if (bgmSlider != null) bgmSlider.SetValueWithoutNotify(cfg != null ? cfg.bgmVolume : p.bgmVolume);
                if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(cfg != null ? cfg.sfxVolume : p.sfxVolume);
                pendingTouchControls = cfg != null ? cfg.useTouchControls : p.useTouchControls;
                pendingSpikeAssist = committedSpikeAssist;
                pendingLanguageCode = committedLanguage;
                RefreshAudioChannelVisuals();
                RefreshControlToggleVisual();
                RefreshSpikeAssistVisual();
                RefreshLanguageToggleVisual();
                RefreshSettingsModalLocalizedLabels();
            }
            finally
            {
                isRefreshingSettingsUi = false;
            }

            SpikeNativeBridge.SetSpikeAssistEnabled(committedSpikeAssist);
            SpikeMetaAudioController.SyncVolumesFromSave();
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Back);
            MetaModalEntranceAnimator.CloseModal(settingsModalRoot, settingsModalAnimator);
        }

        public void OpenSettingsModal()
        {
            if (settingsModalRoot == null) return;
            EnsureSpikeAssistCheckboxRow();
            EnsureLanguageToggleRow();
            SpikeSettingsData cfg = SpikeSettingsService.Instance.Current;
            PlayerSaveData p = SpikeMetaDataService.Instance.PlayerData;
            snapshotBeforeEdit = cfg != null ? cfg.Clone() : new SpikeSettingsData();
            hasSnapshotBeforeEdit = true;

            isRefreshingSettingsUi = true;
            try
            {
                pendingBgmMuted = cfg != null && cfg.bgmMuted;
                pendingSfxMuted = cfg != null && cfg.sfxMuted;
                if (bgmSlider != null) bgmSlider.SetValueWithoutNotify(cfg != null ? cfg.bgmVolume : p.bgmVolume);
                if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(cfg != null ? cfg.sfxVolume : p.sfxVolume);
                pendingTouchControls = cfg != null ? cfg.useTouchControls : p.useTouchControls;
                pendingSpikeAssist = cfg == null || cfg.enableSpikeAssist;
                pendingLanguageCode = cfg != null
                    ? SpikeSettingsService.NormalizeLanguageCode(cfg.languageCode)
                    : SpikeSettingsService.LangEn;
                RefreshAudioChannelVisuals();
                RefreshControlToggleVisual();
                RefreshSpikeAssistVisual();
                RefreshLanguageToggleVisual();
                RefreshSettingsModalLocalizedLabels();
            }
            finally
            {
                isRefreshingSettingsUi = false;
            }

            settingsModalRoot.SetAsLastSibling();
            settingsModalRoot.gameObject.SetActive(true);
            settingsModalAnimator?.PlayEntrance();
        }

        public void SaveAndCloseSettings()
        {
            hasSnapshotBeforeEdit = false;
            float bgm = bgmSlider != null ? bgmSlider.value : 0.80f;
            float sfx = sfxSlider != null ? sfxSlider.value : 0.85f;
            SpikeMetaDataService.Instance.UpdateSettings(
                pendingBgmMuted,
                pendingSfxMuted,
                bgm,
                sfx,
                pendingTouchControls,
                pendingSpikeAssist,
                pendingLanguageCode);
            SpikeSettingsService.Instance.Save();
            SpikeNativeBridge.SetSpikeAssistEnabled(pendingSpikeAssist);
            SpikeMetaAudioController.SyncVolumesFromSave();
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Primary);
            MetaModalEntranceAnimator.CloseModal(settingsModalRoot, settingsModalAnimator);
        }

        public void OnBgmSliderValueChanged(float val)
        {
            if (isRefreshingSettingsUi) return;
            if (pendingBgmMuted && val > SliderAutoUnmuteThreshold) pendingBgmMuted = false;
            RefreshAudioChannelVisuals();
            float sfxVal = sfxSlider != null ? sfxSlider.value : 0.85f;
            SpikeMetaAudioController.PreviewSettings(pendingBgmMuted, pendingSfxMuted, val, sfxVal, playPreviewTick: false);
        }

        public void OnSfxSliderValueChanged(float val)
        {
            if (isRefreshingSettingsUi) return;
            if (pendingSfxMuted && val > SliderAutoUnmuteThreshold) pendingSfxMuted = false;
            RefreshAudioChannelVisuals();
            float bgmVal = bgmSlider != null ? bgmSlider.value : 0.80f;
            SpikeMetaAudioController.PreviewSettings(pendingBgmMuted, pendingSfxMuted, bgmVal, val, playPreviewTick: true);
        }

        public void ToggleBgmMute()
        {
            pendingBgmMuted = !pendingBgmMuted;
            RefreshAudioChannelVisuals();
            float bgmVal = bgmSlider != null ? bgmSlider.value : 0.80f;
            float sfxVal = sfxSlider != null ? sfxSlider.value : 0.85f;
            SpikeMetaAudioController.PreviewSettings(pendingBgmMuted, pendingSfxMuted, bgmVal, sfxVal, playPreviewTick: false);
        }

        public void ToggleSfxMute()
        {
            pendingSfxMuted = !pendingSfxMuted;
            RefreshAudioChannelVisuals();
            float bgmVal = bgmSlider != null ? bgmSlider.value : 0.80f;
            float sfxVal = sfxSlider != null ? sfxSlider.value : 0.85f;
            SpikeMetaAudioController.PreviewSettings(pendingBgmMuted, pendingSfxMuted, bgmVal, sfxVal, playPreviewTick: !pendingSfxMuted);
        }

        public void ToggleControlScheme()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            pendingTouchControls = !pendingTouchControls;
            RefreshControlToggleVisual();
        }

        public void ToggleSpikeAssist()
        {
            if (isRefreshingSettingsUi) return;
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            pendingSpikeAssist = !pendingSpikeAssist;
            SpikeNativeBridge.SetSpikeAssistEnabled(pendingSpikeAssist);
            RefreshSpikeAssistVisual();
        }

        public void ToggleLanguageSelection()
        {
            if (isRefreshingSettingsUi) return;
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            pendingLanguageCode = string.Equals(pendingLanguageCode, SpikeSettingsService.LangEn, StringComparison.OrdinalIgnoreCase)
                ? SpikeSettingsService.LangVi
                : SpikeSettingsService.LangEn;
            SpikeSettingsService.Instance.SetLanguage(pendingLanguageCode, autoSave: false);
            RefreshControlToggleVisual();
            RefreshSpikeAssistVisual();
            RefreshLanguageToggleVisual();
            RefreshSettingsModalLocalizedLabels();
        }

        public void PromptResetSaveData()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Back);
            if (confirmCancelBtn != null)
            {
                Text cancelLbl = confirmCancelBtn.GetComponentInChildren<Text>(true);
                if (cancelLbl != null) cancelLbl.text = SpikeLocalization.Tr("HỦY", "CANCEL");
            }
            ShowConfirmModal(
                SpikeLocalization.Tr("ĐẶT LẠI DỮ LIỆU?", "RESET SAVE?"),
                SpikeLocalization.Tr(
                    "Đặt lại Cấp độ, Vàng, EXP, Kim Cương và Cầu thủ về mặc định?",
                    "Reset Level, Gold, EXP, Diamonds & Players to default?"),
                SpikeLocalization.Tr("ĐẶT LẠI", "RESET"),
                () =>
                {
                    SpikeMetaDataService svc = SpikeMetaDataService.Instance;
                    svc.ResetToNewPlayerSave();
                    SpikeSettingsData preservedCfg = SpikeSettingsService.Instance.Current;
                    if (preservedCfg != null)
                    {
                        svc.UpdateSettings(
                            preservedCfg.bgmMuted,
                            preservedCfg.sfxMuted,
                            preservedCfg.bgmVolume,
                            preservedCfg.sfxVolume,
                            preservedCfg.useTouchControls,
                            preservedCfg.enableSpikeAssist,
                            preservedCfg.languageCode);
                    }
                    SpikeMetaSession.SelectedCharacterId = svc.PlayerData.equippedCharacterId;
                    SpikeMetaSession.SelectedStageId = null;
                    SpikeMetaSession.SelectedMaterialKey = null;
                    SpikeMetaAudioController.SyncVolumesFromSave();
                    OpenSettingsModal();
                });
        }

        private void RefreshAudioChannelVisuals()
        {
            if (bgmPctText != null && bgmSlider != null)
            {
                bgmPctText.text = $"{Mathf.RoundToInt(bgmSlider.value * 100f)}%";
                bgmPctText.color = pendingBgmMuted ? SpikeMetaVisualFactory.TextSecondary : SpikeMetaVisualFactory.Gold;
            }
            if (bgmSliderFill != null) bgmSliderFill.color = pendingBgmMuted ? MutedSliderFillColor : SpikeMetaVisualFactory.Vermilion;
            ApplyMuteChip(bgmMuteToggleBg, bgmMuteToggleBorder, bgmMuteToggleText, pendingBgmMuted);

            if (sfxPctText != null && sfxSlider != null)
            {
                sfxPctText.text = $"{Mathf.RoundToInt(sfxSlider.value * 100f)}%";
                sfxPctText.color = pendingSfxMuted ? SpikeMetaVisualFactory.TextSecondary : SpikeMetaVisualFactory.Gold;
            }
            if (sfxSliderFill != null) sfxSliderFill.color = pendingSfxMuted ? MutedSliderFillColor : SpikeMetaVisualFactory.Vermilion;
            ApplyMuteChip(sfxMuteToggleBg, sfxMuteToggleBorder, sfxMuteToggleText, pendingSfxMuted);
        }

        private static void ApplyMuteChip(Image bg, Image border, Text lbl, bool muted)
        {
            Color accent = muted ? ToggleOffColor : ToggleOnColor;
            if (bg != null) bg.color = muted ? ToggleOffSurface : ToggleOnSurface;
            if (border != null) border.color = accent;
            if (lbl != null)
            {
                lbl.text = muted
                    ? SpikeLocalization.Tr("TẮT", "OFF")
                    : SpikeLocalization.Tr("BẬT", "ON");
                lbl.color = accent;
            }
        }

        private void RefreshControlToggleVisual()
        {
            if (touchToggleText != null)
            {
                touchToggleText.text = pendingTouchControls
                    ? SpikeLocalization.Tr("CẢM ỨNG + PHÍM", "TOUCH + KEYS")
                    : SpikeLocalization.Tr("CHỈ BÀN PHÍM", "KEYS ONLY");
                touchToggleText.color = pendingTouchControls ? SpikeMetaVisualFactory.Cyan : SpikeMetaVisualFactory.Gold;
            }
            if (touchToggleBg != null)
            {
                touchToggleBg.color = pendingTouchControls ? SpikeMetaVisualFactory.PanelCharcoal : SpikeMetaVisualFactory.PanelCharcoalLight;
            }
        }

        private void RefreshSpikeAssistVisual()
        {
            if (spikeAssistTitleLabel == null && spikeAssistRowRoot != null)
            {
                Transform lblTr = spikeAssistRowRoot.Find("Label_SpikeAssist");
                if (lblTr != null) spikeAssistTitleLabel = lblTr.GetComponent<Text>();
            }
            if (spikeAssistTitleLabel != null)
            {
                spikeAssistTitleLabel.text = SpikeLocalization.SpikeAssistFieldLabel;
            }
            ApplySpikeAssistCheckboxVisual(
                spikeAssistRowBg,
                spikeAssistBoxBorder,
                spikeAssistBoxFill,
                spikeAssistTickText,
                spikeAssistStateText,
                pendingSpikeAssist);
        }

        private void RefreshLanguageToggleVisual()
        {
            if (languageRowLabelText != null)
            {
                languageRowLabelText.text = SpikeLocalization.LanguageFieldLabel;
            }
            ApplyLanguageToggleVisual(languageToggleBtnBg, languageValueText, pendingLanguageCode);
        }

        internal static void ApplyLanguageToggleVisual(Image btnBg, Text valueText, string langCode)
        {
            bool isEn = string.Equals(
                SpikeSettingsService.NormalizeLanguageCode(langCode),
                SpikeSettingsService.LangEn,
                StringComparison.OrdinalIgnoreCase);
            if (valueText != null)
            {
                valueText.text = isEn
                    ? SpikeLocalization.DisplayOptionEnglish
                    : SpikeLocalization.DisplayOptionVietnamese;
                valueText.color = SpikeMetaVisualFactory.Gold;
            }
            if (btnBg != null)
            {
                btnBg.color = isEn
                    ? SpikeMetaVisualFactory.PanelCharcoal
                    : new Color(0.11f, 0.125f, 0.155f, 0.96f);
            }
        }

        private void RefreshSettingsModalLocalizedLabels()
        {
            NormalizeAudioSliderHandle(bgmSlider);
            NormalizeAudioSliderHandle(sfxSlider);
            if (spikeAssistTitleLabel != null)
            {
                spikeAssistTitleLabel.text = SpikeLocalization.SpikeAssistFieldLabel;
            }
            if (languageRowLabelText != null)
            {
                languageRowLabelText.text = SpikeLocalization.LanguageFieldLabel;
            }
            if (saveAndCloseBtn != null)
            {
                Text saveLbl = saveAndCloseBtn.GetComponentInChildren<Text>(true);
                if (saveLbl != null)
                {
                    saveLbl.text = SpikeLocalization.Tr("LƯU & ĐÓNG", "SAVE & CLOSE");
                }
            }
            if (resetSaveDataBtn != null)
            {
                Text rstLbl = resetSaveDataBtn.GetComponentInChildren<Text>(true);
                if (rstLbl != null)
                {
                    rstLbl.text = SpikeLocalization.Tr("ĐẶT LẠI DỮ LIỆU", "RESET SAVE");
                    rstLbl.color = new Color32(240, 106, 91, 255); // #F06A5B >= 5.3:1 WCAG AA
                }
            }

            if (settingsModalRoot != null)
            {
                Text[] allTexts = settingsModalRoot.GetComponentsInChildren<Text>(true);
                for (int i = 0; i < allTexts.Length; i++)
                {
                    Text t = allTexts[i];
                    if (t == null || ReferenceEquals(t, touchToggleText) || ReferenceEquals(t, bgmMuteToggleText) ||
                        ReferenceEquals(t, sfxMuteToggleText) || ReferenceEquals(t, spikeAssistStateText) ||
                        ReferenceEquals(t, languageValueText))
                    {
                        continue;
                    }

                    string clean = (t.text ?? string.Empty).Trim();
                    if (string.Equals(clean, "SETTINGS", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(clean, "CÀI ĐẶT", StringComparison.OrdinalIgnoreCase))
                    {
                        t.text = SpikeLocalization.Tr("CÀI ĐẶT", "SETTINGS");
                    }
                    else if (string.Equals(clean, "INPUT", StringComparison.OrdinalIgnoreCase) ||
                             string.Equals(clean, "CONTROLS", StringComparison.OrdinalIgnoreCase) ||
                             string.Equals(clean, "ĐIỀU KHIỂN", StringComparison.OrdinalIgnoreCase))
                    {
                        t.text = SpikeLocalization.Tr("ĐIỀU KHIỂN", "INPUT");
                    }
                    else if (string.Equals(clean, "BGM", StringComparison.OrdinalIgnoreCase) ||
                             string.Equals(clean, "NHẠC NỀN", StringComparison.OrdinalIgnoreCase))
                    {
                        t.text = SpikeLocalization.Tr("NHẠC NỀN", "BGM");
                    }
                    else if (string.Equals(clean, "SFX", StringComparison.OrdinalIgnoreCase) ||
                             string.Equals(clean, "HIỆU ỨNG ÂM", StringComparison.OrdinalIgnoreCase))
                    {
                        t.text = SpikeLocalization.Tr("HIỆU ỨNG ÂM", "SFX");
                    }
                }
            }

            RefreshAudioChannelVisuals();
        }

        internal static void ApplySpikeAssistCheckboxVisual(
            Image rowBg,
            Image boxBorder,
            Image boxFill,
            Text tickText,
            Text stateText,
            bool enabled)
        {
            if (rowBg != null)
            {
                rowBg.color = enabled
                    ? new Color(0.085f, 0.098f, 0.122f, 0.92f)
                    : SpikeMetaVisualFactory.PanelCharcoalDeep;
            }
            if (boxBorder != null)
            {
                boxBorder.color = enabled ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.HairlineStrong;
            }
            if (boxFill != null)
            {
                boxFill.color = enabled
                    ? SpikeMetaVisualFactory.Gold
                    : new Color32(14, 17, 22, 245);
            }
            if (tickText != null)
            {
                tickText.text = enabled ? "✓" : string.Empty;
                tickText.enabled = enabled;
                tickText.color = SpikeMetaVisualFactory.TicketInk;
            }
            if (stateText != null)
            {
                stateText.text = enabled
                    ? SpikeLocalization.Tr("BẬT", "ON")
                    : SpikeLocalization.Tr("TẮT", "OFF");
                stateText.color = enabled ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.TextMuted;
            }
        }

        private void EnsureSpikeAssistCheckboxRow()
        {
            if (settingsModalRoot == null) return;
            if (spikeAssistToggleBtn != null && spikeAssistRowRoot != null) return;

            Transform existing = FindDescendantByName(settingsModalRoot, SpikeAssistRowObjectName);
            if (existing != null)
            {
                spikeAssistRowRoot = existing as RectTransform;
                spikeAssistToggleBtn = existing.GetComponent<Button>();
                spikeAssistRowBg = existing.GetComponent<Image>();
                Transform boxTr = existing.Find("CheckboxSquare");
                if (boxTr != null)
                {
                    spikeAssistBoxBorder = boxTr.GetComponent<Image>();
                    Transform fillTr = boxTr.Find("CheckboxFill");
                    if (fillTr != null) spikeAssistBoxFill = fillTr.GetComponent<Image>();
                    Transform tickTr = boxTr.Find("CheckboxTick");
                    if (tickTr != null) spikeAssistTickText = tickTr.GetComponent<Text>();
                }
                Transform stTr = existing.Find("StateLabel");
                if (stTr != null) spikeAssistStateText = stTr.GetComponent<Text>();
                if (spikeAssistToggleBtn != null)
                {
                    spikeAssistToggleBtn.onClick.RemoveListener(ToggleSpikeAssist);
                    spikeAssistToggleBtn.onClick.AddListener(ToggleSpikeAssist);
                }
                RefreshSpikeAssistVisual();
                return;
            }

            RectTransform referenceCtrlRt = inputToggleBtn != null
                ? inputToggleBtn.transform as RectTransform
                : (sfxSlider != null ? sfxSlider.transform as RectTransform : null);
            RectTransform cardRt = ResolveModalCardRect(settingsModalRoot, referenceCtrlRt);
            VerticalLayoutGroup vlg = referenceCtrlRt != null ? referenceCtrlRt.GetComponentInParent<VerticalLayoutGroup>() : null;
            if (vlg != null && !vlg.transform.IsChildOf(settingsModalRoot))
            {
                vlg = null;
            }

            if (vlg != null)
            {
                RectTransform vlgRt = vlg.transform as RectTransform;
                RectTransform ctrlItem = FindDirectChildContaining(vlgRt, referenceCtrlRt);
                if (cardRt != null && cardRt != settingsModalRoot)
                {
                    cardRt.sizeDelta = new Vector2(cardRt.sizeDelta.x, cardRt.sizeDelta.y + SpikeAssistRowHeight + Mathf.Max(8f, vlg.spacing));
                }

                spikeAssistRowRoot = BuildCheckboxRowWidgets(
                    SpikeAssistRowObjectName,
                    vlgRt,
                    ResolveReferenceFont(),
                    ToggleSpikeAssist,
                    out spikeAssistToggleBtn,
                    out spikeAssistRowBg,
                    out spikeAssistBoxBorder,
                    out spikeAssistBoxFill,
                    out spikeAssistTickText,
                    out spikeAssistStateText);
                spikeAssistRowRoot.sizeDelta = new Vector2(
                    ctrlItem != null ? ctrlItem.sizeDelta.x : 0f,
                    SpikeAssistRowHeight);
                LayoutElement le = spikeAssistRowRoot.gameObject.AddComponent<LayoutElement>();
                le.minHeight = SpikeAssistRowHeight;
                le.preferredHeight = SpikeAssistRowHeight;
                if (ctrlItem != null)
                {
                    spikeAssistRowRoot.SetSiblingIndex(ctrlItem.GetSiblingIndex() + 1);
                }
            }
            else if (cardRt != null && cardRt != settingsModalRoot && referenceCtrlRt != null)
            {
                RectTransform footerRefRt = saveAndCloseBtn != null
                    ? saveAndCloseBtn.transform as RectTransform
                    : (resetSaveDataBtn != null ? resetSaveDataBtn.transform as RectTransform : null);

                OpenVerticalSlotAndPlaceRow(
                    cardRt,
                    referenceCtrlRt,
                    footerRefRt,
                    SpikeAssistExtraModalHeight,
                    SpikeAssistRowHeight,
                    SpikeAssistRowObjectName,
                    ResolveReferenceFont(),
                    ToggleSpikeAssist,
                    out spikeAssistRowRoot,
                    out spikeAssistToggleBtn,
                    out spikeAssistRowBg,
                    out spikeAssistBoxBorder,
                    out spikeAssistBoxFill,
                    out spikeAssistTickText,
                    out spikeAssistStateText);
            }
            else
            {
                spikeAssistRowRoot = BuildCheckboxRowWidgets(
                    SpikeAssistRowObjectName,
                    settingsModalRoot,
                    ResolveReferenceFont(),
                    ToggleSpikeAssist,
                    out spikeAssistToggleBtn,
                    out spikeAssistRowBg,
                    out spikeAssistBoxBorder,
                    out spikeAssistBoxFill,
                    out spikeAssistTickText,
                    out spikeAssistStateText);
                spikeAssistRowRoot.anchorMin = new Vector2(0.5f, 0.5f);
                spikeAssistRowRoot.anchorMax = new Vector2(0.5f, 0.5f);
                spikeAssistRowRoot.sizeDelta = new Vector2(520f, SpikeAssistRowHeight);
            }

            RefreshSpikeAssistVisual();
        }

        private void EnsureLanguageToggleRow()
        {
            if (settingsModalRoot == null) return;
            if (languageToggleBtn != null && languageRowRoot != null) return;

            Transform existing = FindDescendantByName(settingsModalRoot, LanguageRowObjectName);
            if (existing != null)
            {
                languageRowRoot = existing as RectTransform;
                Transform lblTr = existing.Find("Label_Language");
                if (lblTr != null) languageRowLabelText = lblTr.GetComponent<Text>();
                Transform btnTr = existing.Find("Btn_LanguageToggle");
                if (btnTr != null)
                {
                    languageToggleBtn = btnTr.GetComponent<Button>();
                    languageToggleBtnBg = btnTr.GetComponent<Image>();
                    Transform valTr = btnTr.Find("LanguageValueText");
                    if (valTr != null) languageValueText = valTr.GetComponent<Text>();
                }
                else
                {
                    languageToggleBtn = existing.GetComponent<Button>();
                    languageToggleBtnBg = existing.GetComponent<Image>();
                    languageValueText = existing.GetComponentInChildren<Text>(true);
                }
                if (languageToggleBtn != null)
                {
                    languageToggleBtn.onClick.RemoveListener(ToggleLanguageSelection);
                    languageToggleBtn.onClick.AddListener(ToggleLanguageSelection);
                }
                RefreshLanguageToggleVisual();
                return;
            }

            RectTransform referenceCtrlRt = spikeAssistRowRoot != null
                ? spikeAssistRowRoot
                : (inputToggleBtn != null
                    ? inputToggleBtn.transform as RectTransform
                    : (sfxSlider != null ? sfxSlider.transform as RectTransform : null));
            RectTransform cardRt = ResolveModalCardRect(settingsModalRoot, referenceCtrlRt);
            VerticalLayoutGroup vlg = referenceCtrlRt != null ? referenceCtrlRt.GetComponentInParent<VerticalLayoutGroup>() : null;
            if (vlg != null && !vlg.transform.IsChildOf(settingsModalRoot))
            {
                vlg = null;
            }

            if (vlg != null)
            {
                RectTransform vlgRt = vlg.transform as RectTransform;
                RectTransform ctrlItem = FindDirectChildContaining(vlgRt, referenceCtrlRt);
                if (cardRt != null && cardRt != settingsModalRoot)
                {
                    cardRt.sizeDelta = new Vector2(cardRt.sizeDelta.x, cardRt.sizeDelta.y + LanguageRowHeight + Mathf.Max(8f, vlg.spacing));
                }

                languageRowRoot = BuildLanguageRowWidgets(
                    LanguageRowObjectName,
                    vlgRt,
                    ResolveReferenceFont(),
                    LanguageButtonWidth,
                    LanguageRowHeight,
                    ToggleLanguageSelection,
                    out languageToggleBtn,
                    out languageToggleBtnBg,
                    out languageRowLabelText,
                    out languageValueText);
                languageRowRoot.sizeDelta = new Vector2(
                    ctrlItem != null ? ctrlItem.sizeDelta.x : 0f,
                    LanguageRowHeight);
                LayoutElement le = languageRowRoot.gameObject.AddComponent<LayoutElement>();
                le.minHeight = LanguageRowHeight;
                le.preferredHeight = LanguageRowHeight;
                if (ctrlItem != null)
                {
                    languageRowRoot.SetSiblingIndex(ctrlItem.GetSiblingIndex() + 1);
                }
            }
            else if (cardRt != null && cardRt != settingsModalRoot && referenceCtrlRt != null)
            {
                RectTransform footerRefRt = saveAndCloseBtn != null
                    ? saveAndCloseBtn.transform as RectTransform
                    : (resetSaveDataBtn != null ? resetSaveDataBtn.transform as RectTransform : null);

                OpenVerticalSlotAndPlaceLanguageRow(
                    cardRt,
                    referenceCtrlRt,
                    footerRefRt,
                    LanguageExtraModalHeight,
                    LanguageRowHeight,
                    LanguageButtonWidth,
                    LanguageRowObjectName,
                    ResolveReferenceFont(),
                    ToggleLanguageSelection,
                    out languageRowRoot,
                    out languageToggleBtn,
                    out languageToggleBtnBg,
                    out languageRowLabelText,
                    out languageValueText);
            }
            else
            {
                languageRowRoot = BuildLanguageRowWidgets(
                    LanguageRowObjectName,
                    settingsModalRoot,
                    ResolveReferenceFont(),
                    LanguageButtonWidth,
                    LanguageRowHeight,
                    ToggleLanguageSelection,
                    out languageToggleBtn,
                    out languageToggleBtnBg,
                    out languageRowLabelText,
                    out languageValueText);
                languageRowRoot.anchorMin = new Vector2(0.5f, 0.5f);
                languageRowRoot.anchorMax = new Vector2(0.5f, 0.5f);
                languageRowRoot.sizeDelta = new Vector2(560f, LanguageRowHeight);
            }

            RefreshLanguageToggleVisual();
        }

        private static float ResolveAuthoritativeCardHeight(RectTransform cardRt)
        {
            if (cardRt == null) return 260f;
            if (Mathf.Abs(cardRt.anchorMax.y - cardRt.anchorMin.y) < 0.05f && cardRt.sizeDelta.y > 1f)
            {
                return cardRt.sizeDelta.y;
            }
            return cardRt.rect.height > 1f ? cardRt.rect.height : Mathf.Max(260f, cardRt.sizeDelta.y);
        }

        private static float ResolveHorizontalInset(RectTransform referenceChild, float fallback = 48f)
        {
            if (referenceChild != null &&
                referenceChild.anchorMin.x <= 0.05f &&
                referenceChild.anchorMax.x >= 0.95f &&
                referenceChild.offsetMin.x >= 16f &&
                referenceChild.offsetMin.x <= 96f)
            {
                return referenceChild.offsetMin.x;
            }
            return fallback;
        }

        internal static void OpenVerticalSlotAndPlaceRow(
            RectTransform cardRt,
            RectTransform aboveControlRt,
            RectTransform belowFooterRt,
            float extraCardHeight,
            float rowHeight,
            string rowName,
            Font font,
            UnityEngine.Events.UnityAction onToggle,
            out RectTransform rowRoot,
            out Button toggleBtn,
            out Image rowBg,
            out Image boxBorder,
            out Image boxFill,
            out Text tickText,
            out Text stateText)
        {
            float oldCardH = ResolveAuthoritativeCardHeight(cardRt);
            RectTransform aboveItem = FindDirectChildContaining(cardRt, aboveControlRt);
            RectTransform belowItem = belowFooterRt != null ? FindDirectChildContaining(cardRt, belowFooterRt) : null;

            float aboveCenterOld = aboveItem != null ? ComputeChildLocalCenterY(cardRt, aboveItem, oldCardH) : 0f;
            float aboveHeight = aboveItem != null ? ResolveRectHeight(aboveItem, 48f) : 48f;
            float belowCenterOld = belowItem != null ? ComputeChildLocalCenterY(cardRt, belowItem, oldCardH) : (-oldCardH * 0.5f + 56f);
            float belowHeight = belowItem != null ? ResolveRectHeight(belowItem, 58f) : 58f;
            float sideInset = ResolveHorizontalInset(belowItem != null ? belowItem : aboveItem, 32f);

            int childCount = cardRt.childCount;
            var children = new RectTransform[childCount];
            var childOldCenters = new float[childCount];
            for (int i = 0; i < childCount; i++)
            {
                RectTransform ch = cardRt.GetChild(i) as RectTransform;
                children[i] = ch;
                childOldCenters[i] = ch != null ? ComputeChildLocalCenterY(cardRt, ch, oldCardH) : 0f;
            }

            cardRt.sizeDelta = new Vector2(cardRt.sizeDelta.x, oldCardH + extraCardHeight);
            float halfShift = extraCardHeight * 0.5f;
            float splitY = aboveCenterOld - 6f;

            for (int i = 0; i < childCount; i++)
            {
                RectTransform ch = children[i];
                if (ch == null) continue;
                if (ch.anchorMin.y <= 0.05f && ch.anchorMax.y >= 0.95f) continue;

                float anchorMidY = (ch.anchorMin.y + ch.anchorMax.y) * 0.5f;
                float targetShift = childOldCenters[i] >= splitY ? halfShift : -halfShift;
                float autoShift = (anchorMidY - cardRt.pivot.y) * extraCardHeight;
                float delta = targetShift - autoShift;
                if (Mathf.Abs(delta) > 0.01f)
                {
                    ch.anchoredPosition = new Vector2(ch.anchoredPosition.x, ch.anchoredPosition.y + delta);
                }
            }

            float newAboveBottom = (aboveCenterOld + halfShift) - aboveHeight * 0.5f;
            float newBelowTop = (belowCenterOld - halfShift) + belowHeight * 0.5f;
            float desiredCenterY = newAboveBottom - 10f - rowHeight * 0.5f;
            float minCenterY = newBelowTop + 10f + rowHeight * 0.5f;
            if (desiredCenterY < minCenterY)
            {
                desiredCenterY = (newAboveBottom + newBelowTop) * 0.5f;
            }

            rowRoot = BuildCheckboxRowWidgets(
                rowName,
                cardRt,
                font,
                onToggle,
                out toggleBtn,
                out rowBg,
                out boxBorder,
                out boxFill,
                out tickText,
                out stateText);

            rowRoot.anchorMin = new Vector2(0f, 0.5f);
            rowRoot.anchorMax = new Vector2(1f, 0.5f);
            rowRoot.pivot = new Vector2(0.5f, 0.5f);
            rowRoot.offsetMin = new Vector2(sideInset, desiredCenterY - rowHeight * 0.5f);
            rowRoot.offsetMax = new Vector2(-sideInset, desiredCenterY + rowHeight * 0.5f);
            Canvas.ForceUpdateCanvases();
        }

        internal static void OpenVerticalSlotAndPlaceLanguageRow(
            RectTransform cardRt,
            RectTransform aboveControlRt,
            RectTransform belowFooterRt,
            float extraCardHeight,
            float rowHeight,
            float buttonWidth,
            string rowName,
            Font font,
            UnityEngine.Events.UnityAction onToggle,
            out RectTransform rowRoot,
            out Button toggleBtn,
            out Image toggleBtnBg,
            out Text labelText,
            out Text valueText)
        {
            float oldCardH = ResolveAuthoritativeCardHeight(cardRt);
            RectTransform aboveItem = FindDirectChildContaining(cardRt, aboveControlRt);
            RectTransform belowItem = belowFooterRt != null ? FindDirectChildContaining(cardRt, belowFooterRt) : null;

            float aboveCenterOld = aboveItem != null ? ComputeChildLocalCenterY(cardRt, aboveItem, oldCardH) : 0f;
            float aboveHeight = aboveItem != null ? ResolveRectHeight(aboveItem, 48f) : 48f;
            float belowCenterOld = belowItem != null ? ComputeChildLocalCenterY(cardRt, belowItem, oldCardH) : (-oldCardH * 0.5f + 56f);
            float belowHeight = belowItem != null ? ResolveRectHeight(belowItem, 58f) : 58f;
            float sideInset = ResolveHorizontalInset(belowItem != null ? belowItem : aboveItem, 32f);

            int childCount = cardRt.childCount;
            var children = new RectTransform[childCount];
            var childOldCenters = new float[childCount];
            for (int i = 0; i < childCount; i++)
            {
                RectTransform ch = cardRt.GetChild(i) as RectTransform;
                children[i] = ch;
                childOldCenters[i] = ch != null ? ComputeChildLocalCenterY(cardRt, ch, oldCardH) : 0f;
            }

            cardRt.sizeDelta = new Vector2(cardRt.sizeDelta.x, oldCardH + extraCardHeight);
            float halfShift = extraCardHeight * 0.5f;
            float splitY = aboveCenterOld - 6f;

            for (int i = 0; i < childCount; i++)
            {
                RectTransform ch = children[i];
                if (ch == null) continue;
                if (ch.anchorMin.y <= 0.05f && ch.anchorMax.y >= 0.95f) continue;

                float anchorMidY = (ch.anchorMin.y + ch.anchorMax.y) * 0.5f;
                float targetShift = childOldCenters[i] >= splitY ? halfShift : -halfShift;
                float autoShift = (anchorMidY - cardRt.pivot.y) * extraCardHeight;
                float delta = targetShift - autoShift;
                if (Mathf.Abs(delta) > 0.01f)
                {
                    ch.anchoredPosition = new Vector2(ch.anchoredPosition.x, ch.anchoredPosition.y + delta);
                }
            }

            float newAboveBottom = (aboveCenterOld + halfShift) - aboveHeight * 0.5f;
            float newBelowTop = (belowCenterOld - halfShift) + belowHeight * 0.5f;
            float desiredCenterY = newAboveBottom - 10f - rowHeight * 0.5f;
            float minCenterY = newBelowTop + 10f + rowHeight * 0.5f;
            if (desiredCenterY < minCenterY)
            {
                desiredCenterY = (newAboveBottom + newBelowTop) * 0.5f;
            }

            rowRoot = BuildLanguageRowWidgets(
                rowName,
                cardRt,
                font,
                buttonWidth,
                rowHeight,
                onToggle,
                out toggleBtn,
                out toggleBtnBg,
                out labelText,
                out valueText);

            rowRoot.anchorMin = new Vector2(0f, 0.5f);
            rowRoot.anchorMax = new Vector2(1f, 0.5f);
            rowRoot.pivot = new Vector2(0.5f, 0.5f);
            rowRoot.offsetMin = new Vector2(sideInset, desiredCenterY - rowHeight * 0.5f);
            rowRoot.offsetMax = new Vector2(-sideInset, desiredCenterY + rowHeight * 0.5f);
            Canvas.ForceUpdateCanvases();
        }

        internal static RectTransform BuildLanguageRowWidgets(
            string rowName,
            Transform parent,
            Font font,
            float buttonWidth,
            float rowHeight,
            UnityEngine.Events.UnityAction onToggle,
            out Button toggleBtn,
            out Image toggleBtnBg,
            out Text labelText,
            out Text valueText)
        {
            Font resolvedFont = SpikeMetaVisualFactory.GetBoldFont() ?? (font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
            bool nativeSemibold = resolvedFont != null &&
                                  (resolvedFont.name.IndexOf("semibold", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                   resolvedFont.name.IndexOf("bold", StringComparison.OrdinalIgnoreCase) >= 0);
            FontStyle resolvedStyle = nativeSemibold ? FontStyle.Normal : FontStyle.Bold;
            Sprite roundedFill = SpikeMetaVisualFactory.GetRoundedFillSprite();

            var rowGo = new GameObject(rowName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            rowGo.layer = parent.gameObject.layer;
            RectTransform rowRt = rowGo.GetComponent<RectTransform>();
            rowRt.SetParent(parent, false);

            Image rowBg = rowGo.GetComponent<Image>();
            rowBg.sprite = roundedFill;
            rowBg.type = Image.Type.Sliced;
            rowBg.color = new Color(0.075f, 0.088f, 0.110f, 0.90f);
            rowBg.raycastTarget = false;

            Image rowRim = SpikeMetaVisualFactory.CreateImage("RowBorder", rowRt, SpikeMetaVisualFactory.GetHairlineBorderSprite(), SpikeMetaVisualFactory.HairlineSoft, false);
            rowRim.type = Image.Type.Sliced;
            SpikeMetaVisualFactory.StretchFull(rowRim.rectTransform);

            var lblGo = new GameObject("Label_Language", typeof(RectTransform), typeof(CanvasRenderer), typeof(CrispUiText));
            lblGo.layer = rowGo.layer;
            RectTransform lblRt = lblGo.GetComponent<RectTransform>();
            lblRt.SetParent(rowRt, false);
            lblRt.anchorMin = new Vector2(0f, 0f);
            lblRt.anchorMax = new Vector2(1f, 1f);
            lblRt.offsetMin = new Vector2(16f, 4f);
            lblRt.offsetMax = new Vector2(-(buttonWidth + 16f), -4f);

            labelText = lblGo.GetComponent<CrispUiText>();
            labelText.font = resolvedFont;
            labelText.fontStyle = resolvedStyle;
            labelText.fontSize = 20;
            labelText.resizeTextForBestFit = true;
            labelText.resizeTextMinSize = 13;
            labelText.resizeTextMaxSize = 20;
            labelText.alignment = TextAnchor.MiddleLeft;
            labelText.color = SpikeMetaVisualFactory.TextPrimary;
            labelText.text = SpikeLocalization.LanguageFieldLabel;
            labelText.raycastTarget = false;

            var btnGo = new GameObject("Btn_LanguageToggle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            btnGo.layer = rowGo.layer;
            RectTransform btnRt = btnGo.GetComponent<RectTransform>();
            btnRt.SetParent(rowRt, false);
            btnRt.anchorMin = new Vector2(1f, 0.5f);
            btnRt.anchorMax = new Vector2(1f, 0.5f);
            btnRt.pivot = new Vector2(1f, 0.5f);
            btnRt.anchoredPosition = Vector2.zero;
            btnRt.sizeDelta = new Vector2(buttonWidth, rowHeight);

            toggleBtnBg = btnGo.GetComponent<Image>();
            toggleBtnBg.sprite = roundedFill;
            toggleBtnBg.type = Image.Type.Sliced;
            toggleBtnBg.color = SpikeMetaVisualFactory.PanelCharcoal;
            toggleBtnBg.raycastTarget = true;

            Image btnRim = SpikeMetaVisualFactory.CreateImage("BtnBorder", btnRt, SpikeMetaVisualFactory.GetHairlineBorderSprite(), SpikeMetaVisualFactory.HairlineGoldSubtle, false);
            btnRim.type = Image.Type.Sliced;
            SpikeMetaVisualFactory.StretchFull(btnRim.rectTransform);

            toggleBtn = btnGo.GetComponent<Button>();
            toggleBtn.targetGraphic = toggleBtnBg;
            if (onToggle != null)
            {
                toggleBtn.onClick.AddListener(onToggle);
            }

            var valGo = new GameObject("LanguageValueText", typeof(RectTransform), typeof(CanvasRenderer), typeof(CrispUiText));
            valGo.layer = rowGo.layer;
            RectTransform valRt = valGo.GetComponent<RectTransform>();
            valRt.SetParent(btnRt, false);
            valRt.anchorMin = Vector2.zero;
            valRt.anchorMax = Vector2.one;
            valRt.offsetMin = new Vector2(10f, 4f);
            valRt.offsetMax = new Vector2(-10f, -4f);

            valueText = valGo.GetComponent<CrispUiText>();
            valueText.font = resolvedFont;
            valueText.fontStyle = resolvedStyle;
            valueText.fontSize = 19;
            valueText.resizeTextForBestFit = true;
            valueText.resizeTextMinSize = 13;
            valueText.resizeTextMaxSize = 19;
            valueText.alignment = TextAnchor.MiddleCenter;
            valueText.color = SpikeMetaVisualFactory.Gold;
            valueText.text = SpikeLocalization.FormatLanguageChoiceLabel(SpikeLocalization.CurrentLanguageCode);
            valueText.raycastTarget = false;

            return rowRt;
        }

        internal static RectTransform BuildCheckboxRowWidgets(
            string rowName,
            Transform parent,
            Font font,
            UnityEngine.Events.UnityAction onToggle,
            out Button toggleBtn,
            out Image rowBg,
            out Image boxBorder,
            out Image boxFill,
            out Text tickText,
            out Text stateText)
        {
            Font resolvedFont = SpikeMetaVisualFactory.GetBoldFont() ?? (font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
            bool nativeSemibold = resolvedFont != null &&
                                  (resolvedFont.name.IndexOf("semibold", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                   resolvedFont.name.IndexOf("bold", StringComparison.OrdinalIgnoreCase) >= 0);
            FontStyle resolvedStyle = nativeSemibold ? FontStyle.Normal : FontStyle.Bold;
            Sprite roundedFill = SpikeMetaVisualFactory.GetRoundedFillSprite();

            var rowGo = new GameObject(rowName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            rowGo.layer = parent.gameObject.layer;
            RectTransform rowRt = rowGo.GetComponent<RectTransform>();
            rowRt.SetParent(parent, false);

            rowBg = rowGo.GetComponent<Image>();
            rowBg.sprite = roundedFill;
            rowBg.type = Image.Type.Sliced;
            rowBg.color = new Color(0.085f, 0.098f, 0.122f, 0.92f);
            rowBg.raycastTarget = true;

            Image rowRim = SpikeMetaVisualFactory.CreateImage("RowBorder", rowRt, SpikeMetaVisualFactory.GetHairlineBorderSprite(), SpikeMetaVisualFactory.HairlineSoft, false);
            rowRim.type = Image.Type.Sliced;
            SpikeMetaVisualFactory.StretchFull(rowRim.rectTransform);

            toggleBtn = rowGo.GetComponent<Button>();
            toggleBtn.targetGraphic = rowBg;
            if (onToggle != null)
            {
                toggleBtn.onClick.AddListener(onToggle);
            }

            var lblGo = new GameObject("Label_SpikeAssist", typeof(RectTransform), typeof(CanvasRenderer), typeof(CrispUiText));
            lblGo.layer = rowGo.layer;
            RectTransform lblRt = lblGo.GetComponent<RectTransform>();
            lblRt.SetParent(rowRt, false);
            lblRt.anchorMin = new Vector2(0f, 0f);
            lblRt.anchorMax = new Vector2(1f, 1f);
            lblRt.offsetMin = new Vector2(16f, 4f);
            lblRt.offsetMax = new Vector2(-124f, -4f);

            Text lbl = lblGo.GetComponent<CrispUiText>();
            lbl.font = resolvedFont;
            lbl.fontStyle = resolvedStyle;
            lbl.fontSize = 20;
            lbl.resizeTextForBestFit = true;
            lbl.resizeTextMinSize = 13;
            lbl.resizeTextMaxSize = 20;
            lbl.alignment = TextAnchor.MiddleLeft;
            lbl.color = SpikeMetaVisualFactory.TextPrimary;
            lbl.text = SpikeLocalization.SpikeAssistFieldLabel;
            lbl.raycastTarget = false;

            var stGo = new GameObject("StateLabel", typeof(RectTransform), typeof(CanvasRenderer), typeof(CrispUiText));
            stGo.layer = rowGo.layer;
            RectTransform stRt = stGo.GetComponent<RectTransform>();
            stRt.SetParent(rowRt, false);
            stRt.anchorMin = new Vector2(1f, 0.5f);
            stRt.anchorMax = new Vector2(1f, 0.5f);
            stRt.pivot = new Vector2(1f, 0.5f);
            stRt.anchoredPosition = new Vector2(-56f, 0f);
            stRt.sizeDelta = new Vector2(60f, 32f);

            stateText = stGo.GetComponent<CrispUiText>();
            stateText.font = resolvedFont;
            stateText.fontStyle = resolvedStyle;
            stateText.fontSize = 18;
            stateText.alignment = TextAnchor.MiddleRight;
            stateText.color = SpikeMetaVisualFactory.Gold;
            stateText.text = SpikeLocalization.Tr("BẬT", "ON");
            stateText.raycastTarget = false;

            var boxGo = new GameObject("CheckboxSquare", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            boxGo.layer = rowGo.layer;
            RectTransform boxRt = boxGo.GetComponent<RectTransform>();
            boxRt.SetParent(rowRt, false);
            boxRt.anchorMin = new Vector2(1f, 0.5f);
            boxRt.anchorMax = new Vector2(1f, 0.5f);
            boxRt.pivot = new Vector2(1f, 0.5f);
            boxRt.anchoredPosition = new Vector2(-14f, 0f);
            boxRt.sizeDelta = new Vector2(32f, 32f);

            boxBorder = boxGo.GetComponent<Image>();
            boxBorder.sprite = roundedFill;
            boxBorder.type = Image.Type.Sliced;
            boxBorder.color = SpikeMetaVisualFactory.Gold;
            boxBorder.raycastTarget = false;

            var fillGo = new GameObject("CheckboxFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            fillGo.layer = rowGo.layer;
            RectTransform fillRt = fillGo.GetComponent<RectTransform>();
            fillRt.SetParent(boxRt, false);
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = new Vector2(2f, 2f);
            fillRt.offsetMax = new Vector2(-2f, -2f);

            boxFill = fillGo.GetComponent<Image>();
            boxFill.sprite = roundedFill;
            boxFill.type = Image.Type.Sliced;
            boxFill.color = SpikeMetaVisualFactory.Gold;
            boxFill.raycastTarget = false;

            var tickGo = new GameObject("CheckboxTick", typeof(RectTransform), typeof(CanvasRenderer), typeof(CrispUiText));
            tickGo.layer = rowGo.layer;
            RectTransform tickRt = tickGo.GetComponent<RectTransform>();
            tickRt.SetParent(boxRt, false);
            tickRt.anchorMin = Vector2.zero;
            tickRt.anchorMax = Vector2.one;
            tickRt.offsetMin = Vector2.zero;
            tickRt.offsetMax = Vector2.zero;

            tickText = tickGo.GetComponent<CrispUiText>();
            tickText.font = resolvedFont;
            tickText.fontStyle = resolvedStyle;
            tickText.fontSize = 22;
            tickText.alignment = TextAnchor.MiddleCenter;
            tickText.color = SpikeMetaVisualFactory.TicketInk;
            tickText.text = "✓";
            tickText.raycastTarget = false;

            return rowRt;
        }

        internal static RectTransform ResolveModalCardRect(RectTransform modalRoot, RectTransform descendantControl)
        {
            if (modalRoot == null) return null;
            if (descendantControl != null && descendantControl.IsChildOf(modalRoot))
            {
                Transform cur = descendantControl.parent;
                RectTransform bestCard = null;
                while (cur != null && cur != modalRoot)
                {
                    if (cur is RectTransform rt)
                    {
                        bool isFullStretch = rt.anchorMin.y <= 0.05f && rt.anchorMax.y >= 0.95f &&
                                             rt.anchorMin.x <= 0.05f && rt.anchorMax.x >= 0.95f;
                        float h = rt.rect.height > 1f ? rt.rect.height : rt.sizeDelta.y;
                        if (!isFullStretch && h > 160f)
                        {
                            bestCard = rt;
                        }
                    }
                    cur = cur.parent;
                }
                if (bestCard != null) return bestCard;
            }
            return modalRoot;
        }

        internal static RectTransform FindDirectChildContaining(RectTransform container, RectTransform target)
        {
            if (container == null || target == null || !target.IsChildOf(container) || target == container)
            {
                return null;
            }
            Transform cur = target;
            while (cur.parent != null && cur.parent != container)
            {
                cur = cur.parent;
            }
            return cur.parent == container ? cur as RectTransform : null;
        }

        internal static Transform FindDescendantByName(Transform root, string targetName)
        {
            if (root == null) return null;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform ch = root.GetChild(i);
                if (string.Equals(ch.name, targetName, StringComparison.Ordinal))
                {
                    return ch;
                }
                Transform nested = FindDescendantByName(ch, targetName);
                if (nested != null) return nested;
            }
            return null;
        }

        private static float ComputeChildLocalCenterY(RectTransform parent, RectTransform child, float parentHeight)
        {
            float anchorRefY = ((child.anchorMin.y + child.anchorMax.y) * 0.5f - parent.pivot.y) * parentHeight;
            float h = ResolveRectHeight(child, 48f);
            float pivotToCenterY = (0.5f - child.pivot.y) * h;
            return anchorRefY + child.anchoredPosition.y + pivotToCenterY;
        }

        private static float ResolveRectHeight(RectTransform rt, float fallback)
        {
            if (rt == null) return fallback;
            if (rt.rect.height > 1f) return rt.rect.height;
            if (rt.sizeDelta.y > 1f) return rt.sizeDelta.y;
            return fallback;
        }

        private Font ResolveReferenceFont()
        {
            if (touchToggleText != null && touchToggleText.font != null) return touchToggleText.font;
            if (bgmPctText != null && bgmPctText.font != null) return bgmPctText.font;
            if (warningTitleText != null && warningTitleText.font != null) return warningTitleText.font;
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        public void ShowResourceWarning(string title, string body, string primaryActionLabel = null, Action onPrimaryAction = null)
        {
            if (warningModalRoot == null) return;
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Error);
            if (warningTitleText != null) warningTitleText.text = title ?? "INSUFFICIENT RESOURCES";
            if (warningBodyText != null) warningBodyText.text = body ?? string.Empty;
            pendingWarningAction = onPrimaryAction;

            bool hasPrimary = !string.IsNullOrEmpty(primaryActionLabel) && onPrimaryAction != null;
            if (warningPrimaryBtn != null)
            {
                warningPrimaryBtn.gameObject.SetActive(hasPrimary);
                if (hasPrimary && warningPrimaryLabel != null) warningPrimaryLabel.text = primaryActionLabel;
            }

            warningModalRoot.SetAsLastSibling();
            warningModalRoot.gameObject.SetActive(true);
            warningModalAnimator?.PlayEntrance();
        }

        public void CloseWarningModal()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Back);
            MetaModalEntranceAnimator.CloseModal(warningModalRoot, warningModalAnimator);
        }

        public void ExecuteWarningPrimaryAction()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Primary);
            Action act = pendingWarningAction;
            pendingWarningAction = null;
            MetaModalEntranceAnimator.CloseModal(warningModalRoot, warningModalAnimator);
            act?.Invoke();
        }

        public void ShowConfirmModal(string title, string body, string confirmLabel, Action onConfirm)
        {
            if (confirmModalRoot == null) return;
            if (confirmTitleText != null) confirmTitleText.text = title ?? "CONFIRM";
            if (confirmBodyText != null) confirmBodyText.text = body ?? string.Empty;
            if (confirmAcceptLabel != null) confirmAcceptLabel.text = confirmLabel ?? "CONFIRM";
            pendingConfirmAction = onConfirm;

            confirmModalRoot.SetAsLastSibling();
            confirmModalRoot.gameObject.SetActive(true);
            confirmModalAnimator?.PlayEntrance();
        }

        public void CloseConfirmModal()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Back);
            MetaModalEntranceAnimator.CloseModal(confirmModalRoot, confirmModalAnimator);
        }

        public void ExecuteConfirmAction()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Primary);
            Action act = pendingConfirmAction;
            pendingConfirmAction = null;
            MetaModalEntranceAnimator.CloseModal(confirmModalRoot, confirmModalAnimator);
            act?.Invoke();
        }

        public void ShowAccountLevelUpModal(int newLevel, int diamondsEarned)
        {
            if (levelUpModalRoot == null) return;
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Victory);
            if (levelUpTitleText != null)
            {
                levelUpTitleText.text = SpikeLocalization.IsEnglish
                    ? $"LEVEL UP! LV.{newLevel:00}"
                    : $"LÊN CẤP! CẤP {newLevel:00}";
            }
            if (levelUpBodyText != null)
            {
                levelUpBodyText.text = SpikeLocalization.IsEnglish
                    ? $"Coach Account reached <color=#F0B64C>LV.{newLevel}</color>!\nReward: <color=#E5A93C>+{diamondsEarned} ◆</color>"
                    : $"Tài khoản HLV đạt <color=#F0B64C>CẤP {newLevel}</color>!\nPhần thưởng: <color=#E5A93C>+{diamondsEarned} ◆</color>";
            }
            if (levelUpContinueBtn != null)
            {
                Text contLbl = levelUpContinueBtn.GetComponentInChildren<Text>(true);
                if (contLbl != null)
                {
                    contLbl.text = SpikeLocalization.Tr("TIẾP TỤC", "CONTINUE");
                }
            }
            levelUpModalRoot.SetAsLastSibling();
            levelUpModalRoot.gameObject.SetActive(true);
            levelUpModalAnimator?.PlayEntrance();

            if (levelUpTitleText != null)
            {
                NightTicketUiMotion.PlayOvershootPop(levelUpTitleText.rectTransform, 0.72f, 1.24f, 0.28f);
            }
            if (levelUpBodyText != null)
            {
                NightTicketUiMotion.PlayPulseScale(levelUpBodyText.rectTransform, 1.08f, 0.24f, delay: 0.05f);
            }
        }

        public void CloseLevelUpModal()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Primary);
            MetaModalEntranceAnimator.CloseModal(levelUpModalRoot, levelUpModalAnimator);
        }
    }
}

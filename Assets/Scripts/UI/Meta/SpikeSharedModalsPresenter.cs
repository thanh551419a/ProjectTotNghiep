using System;
using Spike.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Spike.UI.Meta
{
    [DisallowMultipleComponent]
    public sealed class SpikeSharedModalsPresenter : MonoBehaviour
    {
        private const float SliderAutoUnmuteThreshold = 0.005f;
        private static readonly Color ToggleOnColor = new Color(0.063f, 0.725f, 0.506f, 1f);
        private static readonly Color ToggleOnSurface = new Color(0.063f, 0.725f, 0.506f, 0.22f);
        private static readonly Color ToggleOffColor = new Color(0.937f, 0.267f, 0.267f, 1f);
        private static readonly Color ToggleOffSurface = new Color(0.937f, 0.267f, 0.267f, 0.24f);
        private static readonly Color MutedSliderFillColor = new Color(0.45f, 0.50f, 0.58f, 0.55f);

        public static SpikeSharedModalsPresenter Instance { get; private set; }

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
        private bool isRefreshingSettingsUi;
        private Action pendingWarningAction;
        private Action pendingConfirmAction;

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
            BindModalControls();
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
            SpikeSettingsData cfg = SpikeSettingsService.Instance.Current;
            PlayerSaveData p = SpikeMetaDataService.Instance.PlayerData;

            isRefreshingSettingsUi = true;
            try
            {
                pendingBgmMuted = cfg != null && cfg.bgmMuted;
                pendingSfxMuted = cfg != null && cfg.sfxMuted;
                if (bgmSlider != null) bgmSlider.SetValueWithoutNotify(cfg != null ? cfg.bgmVolume : p.bgmVolume);
                if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(cfg != null ? cfg.sfxVolume : p.sfxVolume);
                pendingTouchControls = cfg != null ? cfg.useTouchControls : p.useTouchControls;
                RefreshAudioChannelVisuals();
                RefreshControlToggleVisual();
            }
            finally
            {
                isRefreshingSettingsUi = false;
            }

            SpikeMetaAudioController.SyncVolumesFromSave();
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Back);
            MetaModalEntranceAnimator.CloseModal(settingsModalRoot, settingsModalAnimator);
        }

        public void OpenSettingsModal()
        {
            if (settingsModalRoot == null) return;
            SpikeSettingsData cfg = SpikeSettingsService.Instance.Current;
            PlayerSaveData p = SpikeMetaDataService.Instance.PlayerData;

            isRefreshingSettingsUi = true;
            try
            {
                pendingBgmMuted = cfg != null && cfg.bgmMuted;
                pendingSfxMuted = cfg != null && cfg.sfxMuted;
                if (bgmSlider != null) bgmSlider.SetValueWithoutNotify(cfg != null ? cfg.bgmVolume : p.bgmVolume);
                if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(cfg != null ? cfg.sfxVolume : p.sfxVolume);
                pendingTouchControls = cfg != null ? cfg.useTouchControls : p.useTouchControls;
                RefreshAudioChannelVisuals();
                RefreshControlToggleVisual();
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
            float bgm = bgmSlider != null ? bgmSlider.value : 0.80f;
            float sfx = sfxSlider != null ? sfxSlider.value : 0.85f;
            SpikeMetaDataService.Instance.UpdateSettings(pendingBgmMuted, pendingSfxMuted, bgm, sfx, pendingTouchControls);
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

        public void PromptResetSaveData()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Back);
            ShowConfirmModal(
                "RESET SAVE?",
                "Reset Level, Gold, EXP, Diamonds & Players to default?",
                "RESET",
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
                            preservedCfg.useTouchControls);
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
                lbl.text = muted ? "OFF" : "ON";
                lbl.color = accent;
            }
        }

        private void RefreshControlToggleVisual()
        {
            if (touchToggleText != null)
            {
                touchToggleText.text = pendingTouchControls ? "TOUCH + KEYS" : "KEYS ONLY";
                touchToggleText.color = pendingTouchControls ? SpikeMetaVisualFactory.Cyan : SpikeMetaVisualFactory.Gold;
            }
            if (touchToggleBg != null)
            {
                touchToggleBg.color = pendingTouchControls ? SpikeMetaVisualFactory.PanelCharcoal : SpikeMetaVisualFactory.PanelCharcoalLight;
            }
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
            if (levelUpTitleText != null) levelUpTitleText.text = $"LEVEL UP! LV.{newLevel:00}";
            if (levelUpBodyText != null)
            {
                levelUpBodyText.text = $"Coach Account reached <color=#F0B64C>LV.{newLevel}</color>!\nReward: <color=#E5A93C>+{diamondsEarned} ◆</color>";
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

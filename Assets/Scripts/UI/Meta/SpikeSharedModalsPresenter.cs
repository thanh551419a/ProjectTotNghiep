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
        }

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public bool TryHandleEscapeClose()
        {
            if (confirmModalRoot != null && confirmModalRoot.gameObject.activeSelf)
            {
                CloseConfirmModal();
                return true;
            }
            if (warningModalRoot != null && warningModalRoot.gameObject.activeSelf)
            {
                CloseWarningModal();
                return true;
            }
            if (levelUpModalRoot != null && levelUpModalRoot.gameObject.activeSelf)
            {
                CloseLevelUpModal();
                return true;
            }
            if (settingsModalRoot != null && settingsModalRoot.gameObject.activeSelf)
            {
                SpikeMetaAudioController.SyncVolumesFromSave();
                SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Back);
                settingsModalRoot.gameObject.SetActive(false);
                return true;
            }
            return false;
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
            if (settingsModalRoot != null) settingsModalRoot.gameObject.SetActive(false);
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
            if (warningModalRoot != null) warningModalRoot.gameObject.SetActive(false);
        }

        public void ExecuteWarningPrimaryAction()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Primary);
            Action act = pendingWarningAction;
            pendingWarningAction = null;
            if (warningModalRoot != null) warningModalRoot.gameObject.SetActive(false);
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
            if (confirmModalRoot != null) confirmModalRoot.gameObject.SetActive(false);
        }

        public void ExecuteConfirmAction()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Primary);
            Action act = pendingConfirmAction;
            pendingConfirmAction = null;
            if (confirmModalRoot != null) confirmModalRoot.gameObject.SetActive(false);
            act?.Invoke();
        }

        public void ShowAccountLevelUpModal(int newLevel, int diamondsEarned)
        {
            if (levelUpModalRoot == null) return;
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Victory);
            if (levelUpTitleText != null) levelUpTitleText.text = $"LEVEL {newLevel:00}!";
            if (levelUpBodyText != null)
            {
                levelUpBodyText.text = $"<color=#67B7E8>+{diamondsEarned} ◆</color>";
            }
            levelUpModalRoot.SetAsLastSibling();
            levelUpModalRoot.gameObject.SetActive(true);
            levelUpModalAnimator?.PlayEntrance();
        }

        public void CloseLevelUpModal()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Primary);
            if (levelUpModalRoot != null) levelUpModalRoot.gameObject.SetActive(false);
        }
    }
}

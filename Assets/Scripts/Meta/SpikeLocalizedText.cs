using System;
using UnityEngine;
using UnityEngine.UI;

namespace Spike.Meta
{
    [DisallowMultipleComponent]
    public sealed class SpikeLocalizedText : MonoBehaviour
    {
        [SerializeField] private Text targetText;
        [TextArea(2, 5)] public string vietnameseText;
        [TextArea(2, 5)] public string englishText;

        private SpikeSettingsService subscribedSettings;

        public Text TargetText => targetText != null ? targetText : (targetText = GetComponent<Text>());

        private void Awake()
        {
            if (targetText == null)
            {
                targetText = GetComponent<Text>();
            }
        }

        private void OnEnable()
        {
            if (targetText == null)
            {
                targetText = GetComponent<Text>();
            }
            BindSettingsEvents();
            RefreshNow();
        }

        private void OnDisable()
        {
            UnbindSettingsEvents();
        }

        public void Configure(Text target, string vi, string en)
        {
            targetText = target != null ? target : GetComponent<Text>();
            vietnameseText = vi;
            englishText = en;
            if (isActiveAndEnabled)
            {
                BindSettingsEvents();
            }
            RefreshNow();
        }

        public string GetTextForLanguage(bool isEnglish)
        {
            if (isEnglish)
            {
                return !string.IsNullOrEmpty(englishText) ? englishText : (vietnameseText ?? string.Empty);
            }
            string rawVi = !string.IsNullOrEmpty(vietnameseText) ? vietnameseText : (englishText ?? string.Empty);
            return NormalizeVietnameseTutorialTerminology(rawVi);
        }

        private static string NormalizeVietnameseTutorialTerminology(string vi)
        {
            if (string.IsNullOrEmpty(vi))
            {
                return string.Empty;
            }

            // Fast exit when no mixed English control keywords appear in scene-baked Vietnamese tutorial strings
            if (vi.IndexOf("BUMP", StringComparison.Ordinal) < 0 &&
                vi.IndexOf("SLIDE", StringComparison.Ordinal) < 0 &&
                vi.IndexOf("Slide", StringComparison.Ordinal) < 0 &&
                vi.IndexOf("SPIKE", StringComparison.Ordinal) < 0 &&
                vi.IndexOf("Spike", StringComparison.Ordinal) < 0 &&
                vi.IndexOf("JUMP", StringComparison.Ordinal) < 0 &&
                vi.IndexOf("Jump", StringComparison.Ordinal) < 0 &&
                vi.IndexOf("LIGHT", StringComparison.Ordinal) < 0 &&
                vi.IndexOf("MED", StringComparison.Ordinal) < 0 &&
                vi.IndexOf("STRONG", StringComparison.Ordinal) < 0)
            {
                return vi;
            }

            return vi
                .Replace("(JUMP + SPIKE)", "(NHẢY + ĐẬP)")
                .Replace("SPIKE LIGHT", "ĐẬP NHẸ")
                .Replace("Spike Light", "Đập Nhẹ")
                .Replace("SPIKE MEDIUM", "ĐẬP VỪA")
                .Replace("Spike Medium", "Đập Vừa")
                .Replace("SPIKE STRONG", "ĐẬP MẠNH")
                .Replace("Spike Strong", "Đập Mạnh")
                .Replace("Net Jump Spike", "Nhảy Đập Sát Lưới")
                .Replace("[SPIKE!]", "[ĐẬP!]")
                .Replace("[SPIKE]", "[ĐẬP]")
                .Replace("nút SPIKE", "nút ĐẬP (VỪA)")
                .Replace("bấm SPIKE", "bấm ĐẬP")
                .Replace("BẤM SPIKE", "BẤM ĐẬP")
                .Replace("rồi SPIKE", "rồi ĐẬP")
                .Replace("sang LIGHT", "sang NHẸ")
                .Replace("sang MED", "sang VỪA")
                .Replace("sang STRONG", "sang MẠNH")
                .Replace("[BUMP]", "[ĐỠ BÓNG]")
                .Replace("(BUMP)", "(ĐỠ BÓNG)")
                .Replace("nút BUMP", "nút ĐỠ BÓNG")
                .Replace("GIỮ BUMP", "GIỮ ĐỠ BÓNG")
                .Replace("đỡ BUMP", "đỡ bóng")
                .Replace("giữ BUMP", "giữ ĐỠ BÓNG")
                .Replace("[SLIDE]", "[TRƯỢT]")
                .Replace("(SLIDE)", "(TRƯỢT)")
                .Replace("bấm SLIDE", "bấm TRƯỢT")
                .Replace("BẤM SLIDE", "BẤM TRƯỢT")
                .Replace("Lướt Slide", "Lướt Trượt")
                .Replace("[JUMP]", "[NHẢY]")
                .Replace("bấm JUMP", "bấm NHẢY")
                .Replace("BẤM JUMP", "BẤM NHẢY")
                .Replace("3 Quỹ đạo Spike", "3 Quỹ đạo Đập bóng")
                .Replace("& Slide", "& Trượt");
        }

        public void RefreshNow()
        {
            if (targetText == null)
            {
                targetText = GetComponent<Text>();
                if (targetText == null)
                {
                    return;
                }
            }

            SpikeSettingsService svc = SpikeSettingsService.Instance;
            if (isActiveAndEnabled && !ReferenceEquals(subscribedSettings, svc))
            {
                BindSettingsEvents();
            }

            bool isEnglish = svc == null || svc.IsEnglish;
            string resolved = GetTextForLanguage(isEnglish);
            if (!string.IsNullOrEmpty(resolved) && !string.Equals(targetText.text, resolved, StringComparison.Ordinal))
            {
                targetText.text = resolved;
            }
        }

        public static SpikeLocalizedText AttachOrConfigure(Text target, string vi, string en)
        {
            if (target == null)
            {
                return null;
            }

            SpikeLocalizedText loc = target.GetComponent<SpikeLocalizedText>();
            if (loc == null)
            {
                loc = target.gameObject.AddComponent<SpikeLocalizedText>();
            }
            loc.Configure(target, vi, en);
            return loc;
        }

        private void HandleLanguageChanged(string _)
        {
            RefreshNow();
        }

        private void HandleSettingsChanged(SpikeSettingsData _)
        {
            RefreshNow();
        }

        private void BindSettingsEvents()
        {
            SpikeSettingsService svc = SpikeSettingsService.Instance;
            if (ReferenceEquals(subscribedSettings, svc) && subscribedSettings != null)
            {
                return;
            }

            UnbindSettingsEvents();
            subscribedSettings = svc;
            if (subscribedSettings != null)
            {
                subscribedSettings.OnLanguageChanged += HandleLanguageChanged;
                subscribedSettings.OnSettingsChanged += HandleSettingsChanged;
            }
        }

        private void UnbindSettingsEvents()
        {
            if (subscribedSettings != null)
            {
                subscribedSettings.OnLanguageChanged -= HandleLanguageChanged;
                subscribedSettings.OnSettingsChanged -= HandleSettingsChanged;
                subscribedSettings = null;
            }
        }
    }
}

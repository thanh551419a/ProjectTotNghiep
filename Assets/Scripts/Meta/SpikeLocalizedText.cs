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
            return !string.IsNullOrEmpty(vietnameseText) ? vietnameseText : (englishText ?? string.Empty);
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

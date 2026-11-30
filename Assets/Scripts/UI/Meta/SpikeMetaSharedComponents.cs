using System;
using Spike.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Spike.UI.Meta
{
    [Serializable]
    public struct SerializedCharacterStageRig
    {
        public RectTransform root;
        public Text watermarkText;
        public Image skylightBeam;
        public Image radialHalo;
        public Image floorTapeLine;
        public Image groundShadow;
        public Image characterImage;

        public void Bind(string spritePose, string watermark, bool warmLighting = true, bool mirrorX = false)
        {
            if (characterImage != null)
            {
                characterImage.sprite = SpikeMetaVisualFactory.GetCharacterPoseSprite(spritePose);
                characterImage.rectTransform.localScale = new Vector3(mirrorX ? -1f : 1f, 1f, 1f);
            }
            if (watermarkText != null)
            {
                watermarkText.text = watermark ?? string.Empty;
            }
            if (radialHalo != null)
            {
                radialHalo.color = warmLighting ? SpikeMetaVisualFactory.WarmChalkHalo : SpikeMetaVisualFactory.CoolChalkHalo;
            }
            if (skylightBeam != null)
            {
                skylightBeam.color = warmLighting ? SpikeMetaVisualFactory.SkylightWarm : SpikeMetaVisualFactory.SkylightCool;
            }
        }
    }

    [Serializable]
    public struct SerializedRarityBadge
    {
        public Image background;
        public Image border;
        public Text label;

        public void Bind(BaseDataRoot baseData, string rarity)
        {
            Color c = SpikeMetaVisualFactory.ResolveRarityColor(baseData, rarity);
            if (background != null) background.color = new Color(c.r * 0.22f, c.g * 0.22f, c.b * 0.25f, 0.94f);
            if (border != null) border.color = new Color(c.r, c.g, c.b, 0.90f);
            if (label != null)
            {
                label.color = c;
                label.text = string.IsNullOrEmpty(rarity) ? "C" : rarity.ToUpperInvariant();
            }
        }
    }

    [Serializable]
    public struct SerializedStarRow
    {
        public Image[] stars;

        public void SetStars(int earnedStars)
        {
            if (stars == null) return;
            int clamped = Mathf.Clamp(earnedStars, 0, stars.Length);
            for (int i = 0; i < stars.Length; i++)
            {
                if (stars[i] == null) continue;
                bool filled = i < clamped;
                stars[i].sprite = SpikeMetaVisualFactory.GetIconSprite(filled ? MetaIconKind.StarFilled : MetaIconKind.StarEmpty);
                stars[i].color = filled ? SpikeMetaVisualFactory.Gold : new Color(0.54f, 0.58f, 0.64f, 0.42f);
            }
        }
    }

    [Serializable]
    public struct SerializedCircularPoolRing
    {
        public RectTransform root;
        public Image trackRing;
        public Image fillRing;
        public Text mainValueText;
        public Text subLabelText;

        public void BindPool(int spentPoints, int maxPoolPoints, Color tierColor, int pendingPoints = 0)
        {
            int effectiveSpent = Mathf.Clamp(spentPoints + Mathf.Max(0, pendingPoints), 0, Mathf.Max(1, maxPoolPoints));
            bool isMaxed = maxPoolPoints > 0 && effectiveSpent >= maxPoolPoints;
            float ratio = maxPoolPoints > 0 ? Mathf.Clamp01(effectiveSpent / (float)maxPoolPoints) : 1f;

            Color activeColor = isMaxed ? SpikeMetaVisualFactory.Gold : tierColor;
            if (fillRing != null)
            {
                fillRing.color = activeColor;
                fillRing.fillAmount = ratio;
            }
            if (trackRing != null)
            {
                trackRing.color = new Color(activeColor.r, activeColor.g, activeColor.b, 0.20f);
            }
            if (mainValueText != null)
            {
                mainValueText.text = isMaxed ? "MAX" : $"+{effectiveSpent}";
                mainValueText.color = activeColor;
            }
            if (subLabelText != null)
            {
                subLabelText.text = isMaxed ? $"{maxPoolPoints}" : $"/{maxPoolPoints}";
                subLabelText.color = isMaxed ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.TextSecondary;
            }
        }

        public void BindSymbolicRatio(float ratio, Color tierColor, bool mysteryLocked = false)
        {
            if (fillRing != null)
            {
                fillRing.fillAmount = mysteryLocked ? 0f : Mathf.Clamp01(ratio);
                fillRing.color = mysteryLocked ? SpikeMetaVisualFactory.TextMuted : tierColor;
            }
            if (trackRing != null)
            {
                trackRing.color = mysteryLocked
                    ? new Color(1f, 1f, 1f, 0.10f)
                    : new Color(tierColor.r, tierColor.g, tierColor.b, 0.22f);
            }
        }
    }

    [Serializable]
    public struct SerializedStatBarRow
    {
        public RectTransform root;
        public Text nameText;
        public Text valueText;
        public Image currentFill;
        public Image pendingFill;
        public Image lockedCeilingFill;
        public Image capMarkerTick;
        public Button minusStepBtn;
        public Button plusStepBtn;

        public void Bind(int currentVal, int maxCap, int pendingAdd = 0, int? compareBaseline = null, int scaleMax = SpikeMetaDataService.GlobalMaxUpgradeAttributeCap)
        {
            int effectiveScaleMax = scaleMax > 0 ? scaleMax : SpikeMetaDataService.GlobalMaxUpgradeAttributeCap;
            float denom = Mathf.Max(1f, effectiveScaleMax);
            int cleanPending = Mathf.Max(0, pendingAdd);
            int projectedVal = currentVal + cleanPending;

            float curRatio = Mathf.Clamp01(currentVal / denom);
            float projRatio = Mathf.Clamp01(projectedVal / denom);
            float capRatio = Mathf.Clamp01(maxCap / denom);

            if (currentFill != null) currentFill.rectTransform.anchorMax = new Vector2(curRatio, 1f);
            if (pendingFill != null) pendingFill.rectTransform.anchorMax = new Vector2(projRatio, 1f);

            if (lockedCeilingFill != null)
            {
                bool hasLocked = capRatio < 0.995f;
                lockedCeilingFill.gameObject.SetActive(hasLocked);
                if (hasLocked)
                {
                    lockedCeilingFill.rectTransform.anchorMin = new Vector2(capRatio, 0f);
                    lockedCeilingFill.rectTransform.anchorMax = Vector2.one;
                }
            }

            if (capMarkerTick != null)
            {
                capMarkerTick.rectTransform.anchorMin = new Vector2(capRatio, 0.5f);
                capMarkerTick.rectTransform.anchorMax = new Vector2(capRatio, 0.5f);
                capMarkerTick.color = maxCap >= effectiveScaleMax
                    ? SpikeMetaVisualFactory.Gold
                    : new Color(0.84f, 0.87f, 0.91f, 0.62f);
            }

            if (valueText != null)
            {
                if (cleanPending > 0)
                {
                    valueText.text = $"{currentVal} <color=#F0B64C>+{cleanPending}</color> <color=#8A919B>/ {maxCap}</color>";
                }
                else if (compareBaseline.HasValue)
                {
                    int diff = currentVal - compareBaseline.Value;
                    if (diff > 0) valueText.text = $"{currentVal} <color=#63D297>(+{diff})</color> <color=#8A919B>/ {maxCap}</color>";
                    else if (diff < 0) valueText.text = $"{currentVal} <color=#E45858>({diff})</color> <color=#8A919B>/ {maxCap}</color>";
                    else valueText.text = $"{currentVal} <color=#8A919B>/ {maxCap}</color>";
                }
                else
                {
                    valueText.text = $"{currentVal} <color=#8A919B>/ {maxCap}</color>";
                }
            }
        }
    }
}

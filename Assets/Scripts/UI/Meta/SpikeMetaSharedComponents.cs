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
            string cleanRar = string.IsNullOrEmpty(rarity) ? "C" : rarity.Trim().ToUpperInvariant();
            Color c = SpikeMetaVisualFactory.ResolveRarityColor(baseData, cleanRar);
            bool usesFiniPatch = background != null &&
                                 background.sprite != null &&
                                 (background.sprite.name.IndexOf("fini_gold_patch", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                  background.sprite.name.IndexOf("fini_mineral_badge", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                  (background.sprite.texture != null &&
                                   (background.sprite.texture.name.IndexOf("fini_gold_patch", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    background.sprite.texture.name.IndexOf("fini_mineral_badge", StringComparison.OrdinalIgnoreCase) >= 0)));

            if (usesFiniPatch)
            {
                bool isSRank = cleanRar.StartsWith("S", StringComparison.Ordinal);
                bool isMystery = cleanRar.StartsWith("?", StringComparison.Ordinal);
                background.sprite = isSRank
                    ? SpikeMetaVisualFactory.GetFiniGoldPatchSprite()
                    : SpikeMetaVisualFactory.GetFiniMineralBadgeSprite();
                background.type = Image.Type.Sliced;
                background.color = isSRank
                    ? Color.white
                    : (isMystery ? new Color32(62, 67, 76, 255) : c);
                if (border != null) border.color = new Color(1f, 1f, 1f, 0f);
                if (label != null)
                {
                    label.color = isMystery
                        ? new Color32(198, 204, 214, 255)
                        : new Color32(20, 18, 14, 255);
                    label.text = cleanRar;
                }
                return;
            }

            if (background != null) background.color = new Color(c.r * 0.22f, c.g * 0.22f, c.b * 0.25f, 0.94f);
            if (border != null) border.color = new Color(c.r, c.g, c.b, 0.90f);
            if (label != null)
            {
                label.color = c;
                label.text = cleanRar;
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
                stars[i].sprite = SpikeMetaVisualFactory.GetFiniTactileIconSprite(filled ? MetaIconKind.StarFilled : MetaIconKind.StarEmpty);
                stars[i].color = filled ? Color.white : new Color(0.85f, 0.88f, 0.92f, 0.72f);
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
            int cleanMax = Mathf.Max(0, maxPoolPoints);
            int effectiveSpent = cleanMax > 0
                ? Mathf.Clamp(spentPoints + Mathf.Max(0, pendingPoints), 0, cleanMax)
                : 0;
            float ratio = cleanMax > 0 ? Mathf.Clamp01(effectiveSpent / (float)cleanMax) : 0f;

            if (fillRing != null)
            {
                fillRing.color = tierColor;
                fillRing.fillAmount = ratio;
            }
            if (trackRing != null)
            {
                trackRing.color = new Color(tierColor.r, tierColor.g, tierColor.b, 0.28f);
            }
            if (mainValueText != null)
            {
                mainValueText.text = $"{effectiveSpent}";
                mainValueText.color = tierColor;
            }
            if (subLabelText != null)
            {
                subLabelText.text = $"/{cleanMax}";
                subLabelText.color = new Color(
                    Mathf.Lerp(tierColor.r, 0.88f, 0.18f),
                    Mathf.Lerp(tierColor.g, 0.90f, 0.18f),
                    Mathf.Lerp(tierColor.b, 0.94f, 0.18f),
                    0.86f);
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
                    valueText.text = $"{currentVal} <color=#F2B84B>+{cleanPending}</color> <color=#8A919B>/ {maxCap}</color>";
                }
                else if (compareBaseline.HasValue)
                {
                    int diff = currentVal - compareBaseline.Value;
                    if (diff > 0) valueText.text = $"{currentVal} <color=#52C97A>(+{diff})</color> <color=#8A919B>/ {maxCap}</color>";
                    else if (diff < 0) valueText.text = $"{currentVal} <color=#CE4E3E>({diff})</color> <color=#8A919B>/ {maxCap}</color>";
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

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
                stars[i].color = filled ? new Color32(255, 224, 118, 255) : new Color(0.68f, 0.72f, 0.80f, 0.54f);
                Shadow glow = stars[i].GetComponent<Shadow>();
                if (filled)
                {
                    if (glow == null) glow = stars[i].gameObject.AddComponent<Shadow>();
                    glow.enabled = true;
                    glow.effectColor = new Color(1.00f, 0.72f, 0.18f, 0.48f);
                    glow.effectDistance = new Vector2(0f, -1.5f);
                }
                else if (glow != null)
                {
                    glow.enabled = false;
                }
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
                ? Mathf.Clamp(spentPoints + pendingPoints, 0, cleanMax)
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
                mainValueText.resizeTextForBestFit = true;
                mainValueText.resizeTextMinSize = 11;
                mainValueText.resizeTextMaxSize = 24;
            }
            if (subLabelText != null)
            {
                subLabelText.text = $"/{cleanMax}";
                subLabelText.resizeTextForBestFit = true;
                subLabelText.resizeTextMinSize = 9;
                subLabelText.resizeTextMaxSize = 16;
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
        public static readonly Color StatUpgradeGoldColor = new Color32(240, 182, 76, 255);        // #F0B64C (Character Stat Gold)
        public static readonly Color StatDraftPlusGoldColor = new Color32(255, 226, 138, 255);     // #FFE28A (+Draft Highlight)
        public static readonly Color StatDraftMinusCoralColor = new Color(0.94f, 0.42f, 0.36f, 0.58f);
        public static readonly Color BreakthroughOrangeColor = new Color32(255, 120, 36, 255);     // #FF7824 (Distinct Breakthrough Orange)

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

            if (currentFill != null)
            {
                currentFill.rectTransform.anchorMin = Vector2.zero;
                currentFill.rectTransform.anchorMax = new Vector2(curRatio, 1f);
            }
            if (pendingFill != null)
            {
                pendingFill.rectTransform.anchorMin = Vector2.zero;
                pendingFill.rectTransform.anchorMax = new Vector2(projRatio, 1f);
            }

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
                bool isMaxed = projectedVal >= maxCap && maxCap > 0;
                string maxWord = SpikeLocalization.Tr("TỐI ĐA", "MAX");
                if (cleanPending > 0)
                {
                    valueText.text = isMaxed
                        ? $"<color=#FFE28A>{maxWord} (+{cleanPending})</color> <color=#8A919B>/ {maxCap}</color>"
                        : $"{currentVal} <color=#F2B84B>+{cleanPending}</color> <color=#8A919B>/ {maxCap}</color>";
                }
                else if (compareBaseline.HasValue)
                {
                    int diff = currentVal - compareBaseline.Value;
                    string head = isMaxed ? $"<color=#F0B64C>{maxWord}</color>" : currentVal.ToString();
                    if (diff > 0) valueText.text = $"{head} <color=#52C97A>(+{diff})</color> <color=#8A919B>/ {maxCap}</color>";
                    else if (diff < 0) valueText.text = $"{head} <color=#CE4E3E>({diff})</color> <color=#8A919B>/ {maxCap}</color>";
                    else valueText.text = $"{head} <color=#8A919B>/ {maxCap}</color>";
                }
                else
                {
                    valueText.text = isMaxed
                        ? $"<color=#F0B64C>{maxWord}</color> <color=#8A919B>/ {maxCap}</color>"
                        : $"{currentVal} <color=#8A919B>/ {maxCap}</color>";
                }
            }
        }

        /// <summary>
        /// Dedicated Growth Row Binder for PlayerUpgradeScenePresenter:
        /// - Character Base + Upgraded points rendered in Warm Gold (#F0B64C).
        /// - Breakthrough bonus rendered in its own distinct Breakthrough Orange (#FF7824) segment & "+BT" floor tag.
        /// - Supports both positive upgrade preview (+10) and negative downgrade preview (-10).
        /// - Displays "MAX / <effectiveCap>" when upgraded to full cap.
        /// - Displays exact per-attribute Gold & EXP cost for the next +10 step right above the bar.
        /// </summary>
        public void BindGrowthRow(
            string statShortName,
            int baseStat,
            int committedPointStat,
            int btBonus,
            int pointCap,
            int effectiveCap,
            int pendingDeltaPoints,
            int nextStepGold,
            int nextStepExp,
            bool canAddStep,
            bool isPoolExhausted,
            bool isOwned,
            int scaleMax = 215)
        {
            int cleanScaleMax = Mathf.Max(effectiveCap, scaleMax > 0 ? scaleMax : 215);
            float denom = Mathf.Max(1f, cleanScaleMax);

            int projectedPointStat = Mathf.Clamp(committedPointStat + pendingDeltaPoints, baseStat, pointCap);
            int currentTotal = committedPointStat + Mathf.Max(0, btBonus);
            int projectedTotal = projectedPointStat + Mathf.Max(0, btBonus);
            bool isStatAtMax = projectedPointStat >= pointCap && pointCap > 0;

            float committedPointRatio = Mathf.Clamp01(committedPointStat / denom);
            float projectedPointRatio = Mathf.Clamp01(projectedPointStat / denom);
            float projectedTotalRatio = Mathf.Clamp01(projectedTotal / denom);
            float capRatio = Mathf.Clamp01(effectiveCap / denom);

            // 1. Base + Upgraded Gold Fill vs Draft (+/-) Preview Fill
            if (currentFill != null)
            {
                currentFill.color = StatUpgradeGoldColor;
                float solidGoldEnd = pendingDeltaPoints >= 0 ? committedPointRatio : projectedPointRatio;
                currentFill.rectTransform.anchorMin = Vector2.zero;
                currentFill.rectTransform.anchorMax = new Vector2(solidGoldEnd, 1f);
            }

            if (pendingFill != null)
            {
                if (pendingDeltaPoints > 0)
                {
                    pendingFill.gameObject.SetActive(true);
                    pendingFill.color = StatDraftPlusGoldColor;
                    pendingFill.rectTransform.anchorMin = new Vector2(committedPointRatio, 0f);
                    pendingFill.rectTransform.anchorMax = new Vector2(projectedPointRatio, 1f);
                }
                else if (pendingDeltaPoints < 0)
                {
                    pendingFill.gameObject.SetActive(true);
                    pendingFill.color = StatDraftMinusCoralColor;
                    pendingFill.rectTransform.anchorMin = new Vector2(projectedPointRatio, 0f);
                    pendingFill.rectTransform.anchorMax = new Vector2(committedPointRatio, 1f);
                }
                else
                {
                    pendingFill.gameObject.SetActive(false);
                    pendingFill.rectTransform.anchorMin = Vector2.zero;
                    pendingFill.rectTransform.anchorMax = new Vector2(projectedPointRatio, 1f);
                }
            }

            // 2. Distinct Breakthrough Orange Segment (#FF7824) at tip of Character Stat
            Transform trackTf = currentFill != null ? currentFill.transform.parent : null;
            if (trackTf != null)
            {
                Transform btFillTf = trackTf.Find("BreakthroughOrangeFill");
                Image btFillImg;
                if (btFillTf == null)
                {
                    btFillImg = SpikeMetaVisualFactory.CreateImage(
                        "BreakthroughOrangeFill",
                        trackTf,
                        SpikeMetaVisualFactory.GetWhiteSprite(),
                        BreakthroughOrangeColor,
                        raycastTarget: false);
                    btFillImg.rectTransform.offsetMin = Vector2.zero;
                    btFillImg.rectTransform.offsetMax = Vector2.zero;
                    if (capMarkerTick != null)
                    {
                        capMarkerTick.transform.SetAsLastSibling();
                    }
                }
                else
                {
                    btFillImg = btFillTf.GetComponent<Image>();
                }

                if (btFillImg != null)
                {
                    bool showBt = btBonus > 0 && projectedTotalRatio > projectedPointRatio + 0.001f;
                    btFillImg.gameObject.SetActive(showBt);
                    if (showBt)
                    {
                        btFillImg.color = BreakthroughOrangeColor;
                        btFillImg.rectTransform.anchorMin = new Vector2(projectedPointRatio, 0f);
                        btFillImg.rectTransform.anchorMax = new Vector2(projectedTotalRatio, 1f);
                        btFillImg.rectTransform.offsetMin = Vector2.zero;
                        btFillImg.rectTransform.offsetMax = Vector2.zero;
                    }
                }
            }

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
                capMarkerTick.color = isStatAtMax
                    ? BreakthroughOrangeColor
                    : new Color(0.84f, 0.87f, 0.91f, 0.62f);
            }

            // 3. Left Name + Breakthrough Bonus Tag (clean typography, zero math/missing symbols)
            const float rightSteppersReserve = 164f;
            if (nameText != null)
            {
                nameText.supportRichText = true;
                nameText.horizontalOverflow = HorizontalWrapMode.Overflow;
                nameText.verticalOverflow = VerticalWrapMode.Overflow;
                nameText.resizeTextForBestFit = false;
                nameText.fontSize = 24;
                nameText.rectTransform.anchorMin = new Vector2(0f, 0.46f);
                nameText.rectTransform.anchorMax = new Vector2(0.46f, 1f);
                nameText.rectTransform.offsetMin = Vector2.zero;
                nameText.rectTransform.offsetMax = Vector2.zero;

                string btShort = SpikeLocalization.Tr("ĐP", "BT");
                nameText.text = btBonus > 0
                    ? $"{statShortName}  <color=#FF7824>+{btBonus} {btShort}</color>"
                    : statShortName;
            }

            // 4. Hide any legacy middle per-row cost hint so required resources display cleanly in the dedicated panel above UPGRADE
            if (root != null)
            {
                Transform costHintTf = root.Find("PerStatStepCostHint");
                if (costHintTf != null && costHintTf.gameObject.activeSelf)
                {
                    costHintTf.gameObject.SetActive(false);
                }
            }

            // 5. Right Value Readout ("MAX / 183" when full, or "150 / 160", or "+10 / -10" draft preview)
            if (valueText != null)
            {
                valueText.supportRichText = true;
                valueText.horizontalOverflow = HorizontalWrapMode.Overflow;
                valueText.verticalOverflow = VerticalWrapMode.Overflow;
                valueText.resizeTextForBestFit = false;
                valueText.fontSize = 24;
                valueText.rectTransform.anchorMin = new Vector2(0.46f, 0.46f);
                valueText.rectTransform.anchorMax = new Vector2(1f, 1f);
                valueText.rectTransform.offsetMin = Vector2.zero;
                valueText.rectTransform.offsetMax = new Vector2(-rightSteppersReserve, 0f);

                string maxWord = SpikeLocalization.Tr("TỐI ĐA", "MAX");
                if (pendingDeltaPoints > 0)
                {
                    valueText.text = isStatAtMax
                        ? $"<color=#FFE28A>{maxWord} (+{pendingDeltaPoints})</color> <color=#8A919B>/ {effectiveCap}</color>"
                        : $"{projectedTotal} <color=#FFE28A>(+{pendingDeltaPoints})</color> <color=#8A919B>/ {effectiveCap}</color>";
                }
                else if (pendingDeltaPoints < 0)
                {
                    valueText.text = $"{projectedTotal} <color=#F06A5B>({pendingDeltaPoints})</color> <color=#8A919B>/ {effectiveCap}</color>";
                }
                else if (isStatAtMax)
                {
                    string maxColorHex = btBonus > 0 ? "#FF7824" : "#F0B64C";
                    valueText.text = $"<color={maxColorHex}>{maxWord}</color> <color=#8A919B>/ {effectiveCap}</color>";
                }
                else
                {
                    valueText.text = $"{currentTotal} <color=#8A919B>/ {effectiveCap}</color>";
                }
            }
        }
    }
}

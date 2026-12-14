using UnityEngine;
using UnityEngine.UI;

namespace Spike.UI.Meta
{
    /// <summary>
    /// Full-bleed diagonal half-screen region for the shared anime-inspired Versus confrontation.
    /// Renders either the Player (left) or Opponent (right) territory derived from that character's
    /// global rarity color, with mirrored directional lighting when both sides share the same rarity.
    /// </summary>
    public sealed class DiagonalSplitRegionGraphic : MaskableGraphic
    {
        private bool isLeftSide = true;
        private float slantTan = 0.28f;
        private float splitNormalizedX = 0.5f;
        private Color baseRarityColor = Color.white;
        private bool sameRarityContrastActive;

        private Color outerTopColor = new Color32(18, 22, 30, 255);
        private Color outerBottomColor = new Color32(12, 15, 21, 255);
        private Color seamTopColor = new Color32(64, 52, 28, 255);
        private Color seamBottomColor = new Color32(42, 34, 18, 255);

        public bool IsLeftSide => isLeftSide;
        public Color BaseRarityColor => baseRarityColor;
        public bool IsSameRarityContrastActive => sameRarityContrastActive;
        public Color SeamTopColor => seamTopColor;
        public Color OuterBottomColor => outerBottomColor;
        public float AverageLuminance =>
            0.25f * (ComputeLum(outerTopColor) + ComputeLum(outerBottomColor) + ComputeLum(seamTopColor) + ComputeLum(seamBottomColor));

        public void ConfigureGeometry(bool leftSide, float diagonalSlantTan = 0.28f, float normalizedSplitX = 0.5f)
        {
            isLeftSide = leftSide;
            slantTan = diagonalSlantTan;
            splitNormalizedX = Mathf.Clamp(normalizedSplitX, 0.25f, 0.75f);
            SetVerticesDirty();
        }

        public void ApplyRarityTheme(Color rarityColor, bool leftSide, bool sameRarityMode)
        {
            isLeftSide = leftSide;
            baseRarityColor = new Color(rarityColor.r, rarityColor.g, rarityColor.b, 1f);
            sameRarityContrastActive = sameRarityMode;

            Color obsidian = SpikeMetaVisualFactory.BgObsidian;
            if (!sameRarityMode)
            {
                if (leftSide)
                {
                    outerTopColor = Color.Lerp(obsidian, baseRarityColor, 0.34f);
                    outerBottomColor = Color.Lerp(obsidian, baseRarityColor, 0.18f);
                    seamTopColor = Color.Lerp(obsidian, baseRarityColor, 0.62f);
                    seamBottomColor = Color.Lerp(obsidian, baseRarityColor, 0.44f);
                }
                else
                {
                    outerTopColor = Color.Lerp(obsidian, baseRarityColor, 0.20f);
                    outerBottomColor = Color.Lerp(obsidian, baseRarityColor, 0.36f);
                    seamTopColor = Color.Lerp(obsidian, baseRarityColor, 0.46f);
                    seamBottomColor = Color.Lerp(obsidian, baseRarityColor, 0.64f);
                }
            }
            else
            {
                // Same rarity on both characters: preserve the exact rarity hue semantics while using
                // mirrored directional lighting & distinct luminance range so left and right halves never merge.
                if (leftSide)
                {
                    Color keyLitRarity = Color.Lerp(baseRarityColor, SpikeMetaVisualFactory.TextPrimary, 0.18f);
                    outerTopColor = Color.Lerp(obsidian, keyLitRarity, 0.44f);
                    outerBottomColor = Color.Lerp(obsidian, baseRarityColor, 0.24f);
                    seamTopColor = Color.Lerp(obsidian, keyLitRarity, 0.74f);
                    seamBottomColor = Color.Lerp(obsidian, baseRarityColor, 0.50f);
                }
                else
                {
                    Color deepShadeRarity = Color.Lerp(baseRarityColor, obsidian, 0.26f);
                    outerTopColor = Color.Lerp(obsidian, deepShadeRarity, 0.18f);
                    outerBottomColor = Color.Lerp(obsidian, baseRarityColor, 0.32f);
                    seamTopColor = Color.Lerp(obsidian, deepShadeRarity, 0.36f);
                    seamBottomColor = Color.Lerp(obsidian, baseRarityColor, 0.54f);
                }
            }

            outerTopColor.a = 1f;
            outerBottomColor.a = 1f;
            seamTopColor.a = 1f;
            seamBottomColor.a = 1f;
            SetVerticesDirty();
        }

        private static float ComputeLum(Color c)
        {
            return 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            if (r.width <= 0.5f || r.height <= 0.5f)
            {
                return;
            }

            float splitCenterX = Mathf.Lerp(r.xMin, r.xMax, splitNormalizedX);
            float halfSkew = r.height * slantTan * 0.5f;
            float seamTopX = Mathf.Clamp(splitCenterX + halfSkew, r.xMin, r.xMax);
            float seamBotX = Mathf.Clamp(splitCenterX - halfSkew, r.xMin, r.xMax);

            Color cOuterTop = Multiply(color, outerTopColor);
            Color cOuterBot = Multiply(color, outerBottomColor);
            Color cSeamTop = Multiply(color, seamTopColor);
            Color cSeamBot = Multiply(color, seamBottomColor);

            if (isLeftSide)
            {
                vh.AddVert(new Vector3(r.xMin, r.yMin, 0f), cOuterBot, new Vector2(0f, 0f));
                vh.AddVert(new Vector3(r.xMin, r.yMax, 0f), cOuterTop, new Vector2(0f, 1f));
                vh.AddVert(new Vector3(seamTopX, r.yMax, 0f), cSeamTop, new Vector2(1f, 1f));
                vh.AddVert(new Vector3(seamBotX, r.yMin, 0f), cSeamBot, new Vector2(1f, 0f));
            }
            else
            {
                vh.AddVert(new Vector3(seamBotX, r.yMin, 0f), cSeamBot, new Vector2(0f, 0f));
                vh.AddVert(new Vector3(seamTopX, r.yMax, 0f), cSeamTop, new Vector2(0f, 1f));
                vh.AddVert(new Vector3(r.xMax, r.yMax, 0f), cOuterTop, new Vector2(1f, 1f));
                vh.AddVert(new Vector3(r.xMax, r.yMin, 0f), cOuterBot, new Vector2(1f, 0f));
            }

            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(0, 2, 3);
        }

        private static Color Multiply(Color a, Color b)
        {
            return new Color(a.r * b.r, a.g * b.g, a.b * b.b, a.a * b.a);
        }
    }

    /// <summary>
    /// Procedural vector anime diagonal lightning slash separating Player and Opponent territories.
    /// Draws a multi-layered outer energy aura, mid electric jagged arc, white-hot plasma core,
    /// and branching directional sparks with zero texture allocations.
    /// </summary>
    public sealed class DiagonalLightningSlashGraphic : MaskableGraphic
    {
        private const int SegmentCount = 18;
        private static readonly float[] BaseZigZagOffsets =
        {
            0.00f, -0.42f, 0.36f, -0.68f, 0.24f, 0.82f, -0.54f, 0.46f, -0.92f,
            0.76f, -0.38f, 0.64f, -0.74f, 0.48f, -0.30f, 0.56f, -0.24f, 0.14f, 0.00f
        };

        private float slantTan = 0.28f;
        private float revealProgress = 1f;
        private float intensity = 1f;
        private float jitterPhase;
        private Color leftEnergyColor = new Color32(240, 182, 76, 255);
        private Color rightEnergyColor = new Color32(206, 78, 62, 255);

        public float RevealProgress => revealProgress;
        public float Intensity => intensity;

        public void Configure(float diagonalSlantTan, Color leftAccent, Color rightAccent)
        {
            slantTan = diagonalSlantTan;
            leftEnergyColor = leftAccent;
            rightEnergyColor = rightAccent;
            SetVerticesDirty();
        }

        public void SetAnimationState(float progress01, float energyIntensity, float phase)
        {
            revealProgress = Mathf.Clamp01(progress01);
            intensity = Mathf.Clamp01(energyIntensity);
            jitterPhase = phase;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (revealProgress <= 0.005f || intensity <= 0.005f)
            {
                return;
            }

            Rect r = GetPixelAdjustedRect();
            if (r.width <= 1f || r.height <= 1f)
            {
                return;
            }

            float midX = (r.xMin + r.xMax) * 0.5f;
            float overscanY = 48f;
            float topY = r.yMax + overscanY;
            float botY = r.yMin - overscanY;
            float totalSpanY = topY - botY;
            float halfSkew = totalSpanY * slantTan * 0.5f;

            Vector2 topAnchor = new Vector2(midX + halfSkew, topY);
            Vector2 botAnchor = new Vector2(midX - halfSkew, botY);
            Vector2 axis = (botAnchor - topAnchor).normalized;
            Vector2 perp = new Vector2(-axis.y, axis.x);

            int activeSegments = Mathf.Max(1, Mathf.CeilToInt(SegmentCount * revealProgress));
            Color blendedAura = Color.Lerp(leftEnergyColor, rightEnergyColor, 0.5f);
            Color outerCol = new Color(blendedAura.r, blendedAura.g, blendedAura.b, 0.34f * intensity * color.a);
            Color midCol = new Color(
                Mathf.Lerp(blendedAura.r, 1f, 0.52f),
                Mathf.Lerp(blendedAura.g, 0.96f, 0.52f),
                Mathf.Lerp(blendedAura.b, 0.88f, 0.52f),
                0.86f * intensity * color.a);
            Color coreCol = new Color(1f, 0.99f, 0.96f, 0.98f * intensity * color.a);

            float zigAmp = Mathf.Lerp(10f, 24f, intensity);
            Vector2 prevPt = topAnchor;

            for (int s = 1; s <= activeSegments; s++)
            {
                float u = Mathf.Min(revealProgress, s / (float)SegmentCount);
                Vector2 basePt = Vector2.Lerp(topAnchor, botAnchor, u);
                float envelope = Mathf.Sin(Mathf.PI * Mathf.Clamp01(u));
                float shimmer = Mathf.Sin(jitterPhase * 19f + s * 2.35f) * 0.28f;
                float offset = (BaseZigZagOffsets[s] + shimmer) * zigAmp * envelope;
                Vector2 curPt = basePt + perp * offset;

                float taper = Mathf.Lerp(0.65f, 1.18f, envelope);
                AddRibbonSegment(vh, prevPt, curPt, perp, 44f * taper, outerCol, featherAlphaZero: true);
                AddRibbonSegment(vh, prevPt, curPt, perp, 15f * taper, midCol, featherAlphaZero: false);
                AddRibbonSegment(vh, prevPt, curPt, perp, 5.5f * taper, coreCol, featherAlphaZero: false);

                // Deterministic diagonal branch forks near center confrontation zone
                if ((s == 5 || s == 8 || s == 11 || s == 14) && u < revealProgress)
                {
                    float side = (s % 2 == 0) ? 1f : -1f;
                    Color forkCol = side < 0f
                        ? new Color(leftEnergyColor.r, leftEnergyColor.g, leftEnergyColor.b, 0.72f * intensity * color.a)
                        : new Color(rightEnergyColor.r, rightEnergyColor.g, rightEnergyColor.b, 0.72f * intensity * color.a);
                    Vector2 forkDir = (axis * 0.72f + perp * (side * 0.68f)).normalized;
                    Vector2 forkMid = curPt + forkDir * (58f * taper);
                    Vector2 forkTip = forkMid + (forkDir + perp * (side * 0.25f)).normalized * (46f * taper);
                    Vector2 forkPerp = new Vector2(-forkDir.y, forkDir.x);

                    AddRibbonSegment(vh, curPt, forkMid, forkPerp, 6.5f, forkCol, featherAlphaZero: true);
                    AddRibbonSegment(vh, curPt, forkMid, forkPerp, 2.4f, coreCol, featherAlphaZero: false);
                    AddRibbonSegment(vh, forkMid, forkTip, forkPerp, 3.5f, forkCol, featherAlphaZero: true);
                }

                prevPt = curPt;
            }
        }

        private static void AddRibbonSegment(
            VertexHelper vh,
            Vector2 p0,
            Vector2 p1,
            Vector2 perp,
            float halfWidth,
            Color centerColor,
            bool featherAlphaZero)
        {
            int idx = vh.currentVertCount;
            Vector2 off = perp * halfWidth;

            if (!featherAlphaZero)
            {
                vh.AddVert(p0 - off, centerColor, Vector2.zero);
                vh.AddVert(p0 + off, centerColor, Vector2.up);
                vh.AddVert(p1 + off, centerColor, Vector2.one);
                vh.AddVert(p1 - off, centerColor, Vector2.right);

                vh.AddTriangle(idx + 0, idx + 1, idx + 2);
                vh.AddTriangle(idx + 0, idx + 2, idx + 3);
                return;
            }

            Color edgeCol = new Color(centerColor.r, centerColor.g, centerColor.b, 0f);
            vh.AddVert(p0 - off, edgeCol, Vector2.zero);
            vh.AddVert(p0, centerColor, new Vector2(0f, 0.5f));
            vh.AddVert(p0 + off, edgeCol, Vector2.up);

            vh.AddVert(p1 - off, edgeCol, Vector2.right);
            vh.AddVert(p1, centerColor, new Vector2(1f, 0.5f));
            vh.AddVert(p1 + off, edgeCol, Vector2.one);

            vh.AddTriangle(idx + 0, idx + 1, idx + 4);
            vh.AddTriangle(idx + 0, idx + 4, idx + 3);
            vh.AddTriangle(idx + 1, idx + 2, idx + 5);
            vh.AddTriangle(idx + 1, idx + 5, idx + 4);
        }
    }

    /// <summary>
    /// Crisp angled light streak for directional energy movement during the Versus impact.
    /// </summary>
    public sealed class AngledEnergyStreakGraphic : MaskableGraphic
    {
        private float skewX = 48f;

        public void SetSkew(float horizontalSkewPx)
        {
            skewX = horizontalSkewPx;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            if (r.width <= 1f || r.height <= 0.5f)
            {
                return;
            }

            float midX = (r.xMin + r.xMax) * 0.5f;
            Color centerCol = color;
            Color tipCol = new Color(color.r, color.g, color.b, 0f);

            vh.AddVert(new Vector3(r.xMin, (r.yMin + r.yMax) * 0.5f - skewX * 0.15f, 0f), tipCol, Vector2.zero);
            vh.AddVert(new Vector3(midX, r.yMax, 0f), centerCol, new Vector2(0.5f, 1f));
            vh.AddVert(new Vector3(r.xMax, (r.yMin + r.yMax) * 0.5f + skewX * 0.15f, 0f), tipCol, Vector2.one);
            vh.AddVert(new Vector3(midX, r.yMin, 0f), centerCol, new Vector2(0.5f, 0f));

            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(0, 2, 3);
        }
    }
}

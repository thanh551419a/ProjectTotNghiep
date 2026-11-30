using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Spike.UI.Meta
{
    /// <summary>
    /// High-DPI 2x Super-Sampled uGUI Text component.
    /// Rasterizes dynamic font glyphs at exact 2.0x physical screen pixel density so GPU bilinear filtering
    /// performs clean 2x2 box-filter SSAA at every GameView / Device Simulator / mobile resolution,
    /// combined with PixelAdjustPoint integer vertex snapping.
    /// </summary>
    [AddComponentMenu("UI/Spike Crisp UI Text")]
    public sealed class CrispUiText : Text
    {
        private const float PhysicalPixelSuperSample = 2.0f;
        private const float MinRasterScale = 1.15f;
        private const float MaxRasterScale = 4.0f;
        private const float MaxRasterizedGlyphPixels = 380f;

        private readonly UIVertex[] quadVerts = new UIVertex[4];
        private float lastCanvasScaleFactor = -1f;

        private float ComputeSuperSampleScale()
        {
            float basePpu = pixelsPerUnit;
            if (basePpu <= 0.01f) basePpu = 1f;

            if (font != null && !font.dynamic)
            {
                return basePpu;
            }

            int reqSize = fontSize > 0 ? fontSize : 18;
            float maxSafeScale = Mathf.Max(1f, MaxRasterizedGlyphPixels / reqSize);
            float target = Mathf.Max(basePpu * PhysicalPixelSuperSample, MinRasterScale);
            return Mathf.Clamp(target, 1f, Mathf.Min(MaxRasterScale, maxSafeScale));
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            alignByGeometry = false;
            Canvas.willRenderCanvases -= CheckCanvasScaleChanged;
            Canvas.willRenderCanvases += CheckCanvasScaleChanged;
            lastCanvasScaleFactor = canvas != null ? canvas.scaleFactor : -1f;
            SetVerticesDirty();
        }

        protected override void OnDisable()
        {
            Canvas.willRenderCanvases -= CheckCanvasScaleChanged;
            base.OnDisable();
        }

        private void CheckCanvasScaleChanged()
        {
            if (canvas == null) return;
            float current = canvas.scaleFactor;
            if (Mathf.Abs(current - lastCanvasScaleFactor) > 0.002f)
            {
                lastCanvasScaleFactor = current;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper toFill)
        {
            if (font == null)
            {
                toFill.Clear();
                return;
            }

            m_DisableFontTextureRebuiltCallback = true;

            float renderScale = ComputeSuperSampleScale();
            Vector2 extents = rectTransform.rect.size;
            TextGenerationSettings settings = GetGenerationSettings(extents);
            settings.scaleFactor = renderScale;
            settings.alignByGeometry = false;

            cachedTextGenerator.PopulateWithErrors(text, settings, gameObject);

            IList<UIVertex> verts = cachedTextGenerator.verts;
            int vertCount = verts.Count;
            if (vertCount <= 0)
            {
                toFill.Clear();
                m_DisableFontTextureRebuiltCallback = false;
                return;
            }

            float invScale = 1f / renderScale;
            Vector2 roundingOffset = new Vector2(verts[0].position.x, verts[0].position.y) * invScale;
            roundingOffset = PixelAdjustPoint(roundingOffset) - roundingOffset;

            toFill.Clear();
            if (roundingOffset != Vector2.zero)
            {
                for (int i = 0; i < vertCount; i++)
                {
                    int idx = i & 3;
                    quadVerts[idx] = verts[i];
                    quadVerts[idx].position *= invScale;
                    quadVerts[idx].position.x += roundingOffset.x;
                    quadVerts[idx].position.y += roundingOffset.y;
                    if (idx == 3)
                    {
                        toFill.AddUIVertexQuad(quadVerts);
                    }
                }
            }
            else
            {
                for (int i = 0; i < vertCount; i++)
                {
                    int idx = i & 3;
                    quadVerts[idx] = verts[i];
                    quadVerts[idx].position *= invScale;
                    if (idx == 3)
                    {
                        toFill.AddUIVertexQuad(quadVerts);
                    }
                }
            }

            m_DisableFontTextureRebuiltCallback = false;
        }

        public override float preferredWidth
        {
            get
            {
                float s = ComputeSuperSampleScale();
                TextGenerationSettings settings = GetGenerationSettings(Vector2.zero);
                settings.scaleFactor = s;
                return cachedTextGeneratorForLayout.GetPreferredWidth(text, settings) / s;
            }
        }

        public override float preferredHeight
        {
            get
            {
                float s = ComputeSuperSampleScale();
                TextGenerationSettings settings = GetGenerationSettings(new Vector2(GetPixelAdjustedRect().size.x, 0f));
                settings.scaleFactor = s;
                return cachedTextGeneratorForLayout.GetPreferredHeight(text, settings) / s;
            }
        }
    }
}

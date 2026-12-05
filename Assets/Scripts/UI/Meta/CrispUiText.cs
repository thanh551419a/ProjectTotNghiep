using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Spike.UI.Meta
{
    /// <summary>
    /// Native 1:1 Smooth Anti-Aliased uGUI Text component.
    /// 1) Rasterizes dynamic font glyphs at exact 1.0x target RenderTexture pixel density (scaleFactor == pixelsPerUnit)
    ///    with FontRenderingMode.Smooth (full 8-bit 256-level anti-aliasing, zero 2.0x non-mipmapped downscale blur).
    /// 2) Suppresses synthetic faux-bold bitmap dilation whenever assigned a native SemiBold/Bold font asset.
    /// 3) Preserves exact FreeType inter-glyph kerning (never rounds individual glyphs independently).
    /// </summary>
    [ExecuteAlways]
    [AddComponentMenu("UI/Spike Crisp UI Text")]
    public sealed class CrispUiText : Text
    {
        private readonly UIVertex[] quadVerts = new UIVertex[4];
        private float lastCanvasScaleFactor = -1f;
        private Vector2Int lastScreenSize;

        private float ComputeNativePixelScale()
        {
            float basePpu = pixelsPerUnit;
            if (basePpu <= 0.01f)
            {
                basePpu = canvas != null && canvas.scaleFactor > 0.01f ? canvas.scaleFactor : 1f;
            }
            return Mathf.Clamp(basePpu, 0.25f, 4.0f);
        }

        private FontStyle ResolveCrispFontStyle(FontStyle style)
        {
            if (font != null)
            {
                string fname = font.name;
                if (!string.IsNullOrEmpty(fname) &&
                    (fname.IndexOf("semibold", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     fname.IndexOf("bold", StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    if (style == FontStyle.Bold) return FontStyle.Normal;
                    if (style == FontStyle.BoldAndItalic) return FontStyle.Italic;
                }
            }
            return style;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            alignByGeometry = false;
            Canvas.willRenderCanvases -= CheckViewportOrScaleChanged;
            Canvas.willRenderCanvases += CheckViewportOrScaleChanged;
            lastCanvasScaleFactor = canvas != null ? canvas.scaleFactor : -1f;
            lastScreenSize = new Vector2Int(Screen.width, Screen.height);
            SetVerticesDirty();
        }

        protected override void OnDisable()
        {
            Canvas.willRenderCanvases -= CheckViewportOrScaleChanged;
            base.OnDisable();
        }

        protected override void OnTransformParentChanged()
        {
            base.OnTransformParentChanged();
            SetVerticesDirty();
        }

        private void CheckViewportOrScaleChanged()
        {
            if (canvas == null) return;
            float currentScale = canvas.scaleFactor;
            int sw = Screen.width;
            int sh = Screen.height;
            if (Mathf.Abs(currentScale - lastCanvasScaleFactor) > 0.001f ||
                sw != lastScreenSize.x ||
                sh != lastScreenSize.y)
            {
                lastCanvasScaleFactor = currentScale;
                lastScreenSize = new Vector2Int(sw, sh);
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

            float renderScale = ComputeNativePixelScale();
            Vector2 extents = rectTransform.rect.size;
            TextGenerationSettings settings = GetGenerationSettings(extents);
            settings.scaleFactor = renderScale;
            settings.fontStyle = ResolveCrispFontStyle(settings.fontStyle);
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
            RectTransform rt = rectTransform;
            Canvas rootCanvas = canvas != null ? canvas.rootCanvas : null;
            Vector3 lossy = rt.lossyScale;
            float rootScale = rootCanvas != null && rootCanvas.scaleFactor > 0.01f ? rootCanvas.scaleFactor : 1f;

            float dxLocal = 0f;
            float dyLocal = 0f;

            // Snap the text block's local origin (0,0) once to integer screen pixels so all glyphs keep exact kerning!
            if (rootCanvas != null &&
                rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay &&
                Mathf.Abs(rt.right.y) < 0.001f &&
                Mathf.Abs(lossy.x) > 0.01f &&
                Mathf.Abs(lossy.y) > 0.01f &&
                Mathf.Abs(lossy.x - rootScale) < 0.005f &&
                Mathf.Abs(lossy.y - rootScale) < 0.005f)
            {
                Vector3 originScreen = rt.TransformPoint(Vector3.zero);
                dxLocal = (Mathf.Round(originScreen.x) - originScreen.x) / lossy.x;
                dyLocal = (Mathf.Round(originScreen.y) - originScreen.y) / lossy.y;
            }

            toFill.Clear();
            for (int i = 0; i < vertCount; i++)
            {
                int idx = i & 3;
                UIVertex v = verts[i];
                v.position *= invScale;
                v.position.x += dxLocal;
                v.position.y += dyLocal;
                quadVerts[idx] = v;

                if (idx == 3)
                {
                    toFill.AddUIVertexQuad(quadVerts);
                }
            }

            m_DisableFontTextureRebuiltCallback = false;
        }

        public override float preferredWidth
        {
            get
            {
                float s = ComputeNativePixelScale();
                TextGenerationSettings settings = GetGenerationSettings(Vector2.zero);
                settings.scaleFactor = s;
                settings.fontStyle = ResolveCrispFontStyle(settings.fontStyle);
                return cachedTextGeneratorForLayout.GetPreferredWidth(text, settings) / s;
            }
        }

        public override float preferredHeight
        {
            get
            {
                float s = ComputeNativePixelScale();
                TextGenerationSettings settings = GetGenerationSettings(new Vector2(GetPixelAdjustedRect().size.x, 0f));
                settings.scaleFactor = s;
                settings.fontStyle = ResolveCrispFontStyle(settings.fontStyle);
                return cachedTextGeneratorForLayout.GetPreferredHeight(text, settings) / s;
            }
        }
    }
}

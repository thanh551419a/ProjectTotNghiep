using UnityEngine;

namespace Simulation
{
    /// <summary>
    /// Procedural volleyball net for native entity 6 (NET). The SimulationEntityReader places this
    /// root at the native AABB bottom-centre and calls SetSize with the native AABB size, so the
    /// post height and position always match the authoritative collision box (8 x 224 px = 0.1 x 2.8 m).
    /// Visual: post (native width), 1 m deep mesh panel under the top tape, white top/bottom tapes.
    /// </summary>
    public class NetView : MonoBehaviour
    {
        [SerializeField] private Material lineMaterial;
        [SerializeField] private Color postColor = new Color(0.80f, 0.84f, 0.90f, 1f);
        [SerializeField] private Color meshColor = new Color(0.92f, 0.95f, 1f, 0.55f);
        [SerializeField] private Color tapeColor = Color.white;
        [SerializeField] private float panelHalfWidth = 0.22f;
        [SerializeField] private float panelDepth = 1.0f;

        public const int SortNet = 500;
        /// <summary>
        /// Foreground near-sideline padded stanchion sorts IN FRONT OF mid-court athletes (910/960)
        /// while the net mesh, tapes, antenna, and far-sideline post sort at SortNet (500..505),
        /// producing genuine 2.5D broadcast court depth!
        /// </summary>
        public const int SortForegroundNetPost = 1040;
        public const float NetRippleDurationSeconds = 0.20f;
        public const float NetRippleAmplitudeMeters = 0.075f;
        public const float NetRippleFrequencyHz = 22.0f;
        private const int NetRippleVerticalPointCount = 9;

        private Transform root;
        private Vector2 builtSize = new Vector2(-1f, -1f);
        private float builtBandHalfDepth = -1f;
        private LineRenderer[] meshVerticalRenderers;
        private float[] meshVerticalBaseX;
        private readonly Vector3[] meshVerticalScratchPts = new Vector3[NetRippleVerticalPointCount];
        private LineRenderer[] meshHorizontalRenderers;
        private float[] meshHorizontalLocalY;
        private LineRenderer topTapeRenderer;
        private LineRenderer bottomTapeRenderer;
        private float cachedBottomLocalY;
        private float cachedTopLocalY;
        private float cachedPanelHalfWidth;
        private float rippleElapsed = -1f;
        private float rippleLocalHitY;
        private float rippleDirectionSign = 1f;

        public Vector2 BuiltSize => builtSize;
        public int PartCount => root != null ? root.childCount : 0;
        public bool IsNetRippleActive => rippleElapsed >= 0f && rippleElapsed < NetRippleDurationSeconds;
        public float CurrentNetRippleOffsetMeters { get; private set; }
        public int NetRippleTriggerCount { get; private set; }

        public void SetSize(float widthWorld, float heightWorld)
        {
            if (Mathf.Approximately(builtSize.x, widthWorld) &&
                Mathf.Approximately(builtSize.y, heightWorld) &&
                Mathf.Abs(builtBandHalfDepth - CourtGeometry.CourtBandHalfDepth) <= 0.001f)
            {
                return;
            }
            Build(widthWorld, heightWorld);
        }

        /// <summary>
        /// Triggers a 0.20s zero-GC damped harmonic horizontal net bow (amp = 0.075m, 22 Hz cosine decay),
        /// returning all net vertices to exact rest alignment (x = 0.0m world) once complete.
        /// </summary>
        public void TriggerNetRipple(float hitWorldY, float directionSign)
        {
            if (builtSize.y <= 0f)
            {
                SetSize(0.10f, 2.80f);
            }

            rippleLocalHitY = hitWorldY - transform.position.y;
            rippleDirectionSign = directionSign < 0f ? -1f : 1f;
            rippleElapsed = 0f;
            NetRippleTriggerCount++;
            ApplyNetRippleAtElapsed(0f);
        }

        public void AdvanceNetRipple(float dt)
        {
            if (rippleElapsed < 0f) return;
            if (dt <= 0f) return;

            rippleElapsed += dt;
            if (rippleElapsed >= NetRippleDurationSeconds)
            {
                ResetNetRippleToRest();
                return;
            }

            ApplyNetRippleAtElapsed(rippleElapsed);
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying || rippleElapsed < 0f) return;
            if (Time.timeScale <= 0.0001f) return;
            AdvanceNetRipple(Time.deltaTime);
        }

        private void OnDisable()
        {
            if (rippleElapsed >= 0f || Mathf.Abs(CurrentNetRippleOffsetMeters) > 0.00001f)
            {
                ResetNetRippleToRest();
            }
        }

        private void ApplyNetRippleAtElapsed(float elapsed)
        {
            float u = Mathf.Clamp01(elapsed / NetRippleDurationSeconds);
            float decay = (1f - u) * (1f - u);
            float harmonic = Mathf.Cos(2f * Mathf.PI * NetRippleFrequencyHz * elapsed);
            float signedPeakOffset = rippleDirectionSign * NetRippleAmplitudeMeters * decay * harmonic;
            CurrentNetRippleOffsetMeters = signedPeakOffset;

            float spanY = Mathf.Max(0.05f, cachedTopLocalY - cachedBottomLocalY);
            float clampedHitY = Mathf.Clamp(rippleLocalHitY, cachedBottomLocalY, cachedTopLocalY);
            float sigma = Mathf.Max(0.18f, spanY * 0.42f);

            if (meshVerticalRenderers != null && meshVerticalBaseX != null)
            {
                int count = meshVerticalRenderers.Length;
                for (int i = 0; i < count; i++)
                {
                    LineRenderer lr = meshVerticalRenderers[i];
                    if (lr == null) continue;
                    float baseX = meshVerticalBaseX[i];
                    for (int k = 0; k < NetRippleVerticalPointCount; k++)
                    {
                        float vt = k / (float)(NetRippleVerticalPointCount - 1);
                        float y = Mathf.Lerp(cachedBottomLocalY, cachedTopLocalY, vt);
                        float dy = (y - clampedHitY) / sigma;
                        float profile = Mathf.Lerp(0.32f, 1.0f, Mathf.Exp(-0.5f * dy * dy));
                        meshVerticalScratchPts[k] = new Vector3(baseX + signedPeakOffset * profile, y, 0f);
                    }
                    lr.SetPositions(meshVerticalScratchPts);
                }
            }

            if (meshHorizontalRenderers != null && meshHorizontalLocalY != null)
            {
                int rows = meshHorizontalRenderers.Length;
                for (int j = 0; j < rows; j++)
                {
                    LineRenderer lr = meshHorizontalRenderers[j];
                    if (lr == null) continue;
                    float y = meshHorizontalLocalY[j];
                    float dy = (y - clampedHitY) / sigma;
                    float profile = Mathf.Lerp(0.32f, 1.0f, Mathf.Exp(-0.5f * dy * dy));
                    float bowX = signedPeakOffset * profile;
                    lr.SetPosition(0, new Vector3(-cachedPanelHalfWidth + bowX, y, 0f));
                    lr.SetPosition(1, new Vector3(cachedPanelHalfWidth + bowX, y, 0f));
                }
            }

            if (topTapeRenderer != null)
            {
                float dyTop = (cachedTopLocalY - clampedHitY) / sigma;
                float topBowX = signedPeakOffset * Mathf.Lerp(0.32f, 1.0f, Mathf.Exp(-0.5f * dyTop * dyTop));
                topTapeRenderer.SetPosition(0, new Vector3(-cachedPanelHalfWidth - 0.02f + topBowX, cachedTopLocalY, 0f));
                topTapeRenderer.SetPosition(1, new Vector3(cachedPanelHalfWidth + 0.02f + topBowX, cachedTopLocalY, 0f));
            }

            if (bottomTapeRenderer != null)
            {
                float dyBot = (cachedBottomLocalY - clampedHitY) / sigma;
                float botBowX = signedPeakOffset * Mathf.Lerp(0.32f, 1.0f, Mathf.Exp(-0.5f * dyBot * dyBot));
                bottomTapeRenderer.SetPosition(0, new Vector3(-cachedPanelHalfWidth + botBowX, cachedBottomLocalY, 0f));
                bottomTapeRenderer.SetPosition(1, new Vector3(cachedPanelHalfWidth + botBowX, cachedBottomLocalY, 0f));
            }
        }

        public void ResetNetRippleToRest()
        {
            rippleElapsed = -1f;
            CurrentNetRippleOffsetMeters = 0f;

            if (meshVerticalRenderers != null && meshVerticalBaseX != null)
            {
                int count = meshVerticalRenderers.Length;
                for (int i = 0; i < count; i++)
                {
                    LineRenderer lr = meshVerticalRenderers[i];
                    if (lr == null) continue;
                    float baseX = meshVerticalBaseX[i];
                    for (int k = 0; k < NetRippleVerticalPointCount; k++)
                    {
                        float vt = k / (float)(NetRippleVerticalPointCount - 1);
                        float y = Mathf.Lerp(cachedBottomLocalY, cachedTopLocalY, vt);
                        meshVerticalScratchPts[k] = new Vector3(baseX, y, 0f);
                    }
                    lr.SetPositions(meshVerticalScratchPts);
                }
            }

            if (meshHorizontalRenderers != null && meshHorizontalLocalY != null)
            {
                int rows = meshHorizontalRenderers.Length;
                for (int j = 0; j < rows; j++)
                {
                    LineRenderer lr = meshHorizontalRenderers[j];
                    if (lr == null) continue;
                    float y = meshHorizontalLocalY[j];
                    lr.SetPosition(0, new Vector3(-cachedPanelHalfWidth, y, 0f));
                    lr.SetPosition(1, new Vector3(cachedPanelHalfWidth, y, 0f));
                }
            }

            if (topTapeRenderer != null)
            {
                topTapeRenderer.SetPosition(0, new Vector3(-cachedPanelHalfWidth - 0.02f, cachedTopLocalY, 0f));
                topTapeRenderer.SetPosition(1, new Vector3(cachedPanelHalfWidth + 0.02f, cachedTopLocalY, 0f));
            }

            if (bottomTapeRenderer != null)
            {
                bottomTapeRenderer.SetPosition(0, new Vector3(-cachedPanelHalfWidth, cachedBottomLocalY, 0f));
                bottomTapeRenderer.SetPosition(1, new Vector3(cachedPanelHalfWidth, cachedBottomLocalY, 0f));
            }
        }

        private void Build(float w, float h)
        {
            if (root == null)
            {
                var existing = transform.Find("Generated");
                root = existing != null ? existing : new GameObject("Generated").transform;
                root.SetParent(transform, false);
            }
            LineGeometry.ClearChildren(root);
            builtSize = new Vector2(w, h);
            builtBandHalfDepth = CourtGeometry.CourtBandHalfDepth;
            rippleElapsed = -1f;
            CurrentNetRippleOffsetMeters = 0f;

            Material mat = LineGeometry.ResolveMaterial(lineMaterial);
            float postW = Mathf.Max(w, 0.06f);
            float top = h;
            float bottom = Mathf.Max(0f, h - panelDepth);
            float hw = panelHalfWidth;
            cachedBottomLocalY = bottom;
            cachedTopLocalY = top;
            cachedPanelHalfWidth = hw;
            float nearY = -CourtGeometry.CourtBandHalfDepth - 0.12f;
            float farY = CourtGeometry.CourtBandHalfDepth * 0.62f;
            // Near-sideline foreground stanchion stands at y = nearY (-1.47m) and rises ~2.85m up to +1.48m (below upper net mesh),
            // so mid-court athletes' legs pass BEHIND the foreground post while their jumping/blocking arms rise IN FRONT of the net mesh!
            float bluePostTop = Mathf.Clamp(top - CourtGeometry.CourtBandHalfDepth + 0.10f, 1.35f, bottom - 0.18f);
            float bluePostHalfW = Mathf.Max(0.135f, postW * 1.32f);
            float farPostHalfW = bluePostHalfW * 0.78f;

            // Far-sideline background stanchion + central tension spine (SortNet = 500, behind athletes!)
            Color farPostSlate = new Color(0.11f, 0.17f, 0.30f, 1f);
            Color farPostHighlight = new Color(0.20f, 0.30f, 0.48f, 1f);
            Color postGoldTrim = new Color(0.96f, 0.72f, 0.24f, 1f);
            LineGeometry.Quad(root, "FarNavyPost", mat, farPostSlate,
                Rect.MinMaxRect(-farPostHalfW, farY, farPostHalfW, top + 0.08f), SortNet - 2);
            LineGeometry.Quad(root, "FarNavyPostHighlight", mat, farPostHighlight,
                Rect.MinMaxRect(-farPostHalfW * 0.55f, farY, -farPostHalfW * 0.12f, top + 0.06f), SortNet - 1);
            LineGeometry.Quad(root, "FarNavyPostCap", mat, postGoldTrim,
                Rect.MinMaxRect(-farPostHalfW - 0.012f, top + 0.02f, farPostHalfW + 0.012f, top + 0.09f), SortNet - 1);

            var postLr = LineGeometry.Line(root, "Post", mat, new Color(0.22f, 0.26f, 0.33f, 0.92f), postW * 0.95f, SortNet, false, new Vector3(0f, 0f, 0f), new Vector3(0f, top, 0f));
            if (postLr != null) postLr.useWorldSpace = false;

            // Foreground Near-Sideline Padded Championship Stanchion (SortForegroundNetPost = 1040, IN FRONT of mid-court athletes!)
            Color frontPostShadow = new Color(0.05f, 0.09f, 0.19f, 1f);
            Color frontPostNavy = new Color(0.09f, 0.16f, 0.32f, 1f);
            Color frontPostHighlight = new Color(0.22f, 0.35f, 0.58f, 1f);
            Color basePlateSteel = new Color(0.18f, 0.22f, 0.30f, 0.96f);

            LineGeometry.Quad(root, "FrontPostFloorPlate", mat, basePlateSteel,
                Rect.MinMaxRect(-bluePostHalfW * 1.45f, nearY - 0.04f, bluePostHalfW * 1.45f, nearY + 0.05f), SortForegroundNetPost - 1);
            LineGeometry.Quad(root, "FrontBluePost", mat, frontPostNavy,
                Rect.MinMaxRect(-bluePostHalfW, nearY, bluePostHalfW, bluePostTop), SortForegroundNetPost);
            LineGeometry.Quad(root, "FrontBluePostRimShadow", mat, frontPostShadow,
                Rect.MinMaxRect(bluePostHalfW * 0.42f, nearY, bluePostHalfW, bluePostTop), SortForegroundNetPost + 1);
            LineGeometry.Quad(root, "FrontBluePostHighlight", mat, frontPostHighlight,
                Rect.MinMaxRect(-bluePostHalfW * 0.68f, nearY + 0.04f, -bluePostHalfW * 0.18f, bluePostTop - 0.04f), SortForegroundNetPost + 1);
            LineGeometry.Quad(root, "FrontBluePostCollarLow", mat, postGoldTrim,
                Rect.MinMaxRect(-bluePostHalfW - 0.01f, nearY + 0.22f, bluePostHalfW + 0.01f, nearY + 0.28f), SortForegroundNetPost + 2);
            LineGeometry.Quad(root, "FrontBluePostCap", mat, postGoldTrim,
                Rect.MinMaxRect(-bluePostHalfW - 0.016f, bluePostTop - 0.07f, bluePostHalfW + 0.016f, bluePostTop + 0.04f), SortForegroundNetPost + 2);

            // Tension guy-cable linking foreground stanchion cap up to the net bottom/top tape!
            var cableLr = LineGeometry.Line(root, "FrontTensionCable", mat, new Color(0.78f, 0.84f, 0.92f, 0.72f), 0.020f, SortNet + 2, false,
                new Vector3(0f, bluePostTop + 0.02f, 0f), new Vector3(0f, bottom + 0.02f, 0f));
            if (cableLr != null) cableLr.useWorldSpace = false;

            // Base plate on the center floor
            var baseLr = LineGeometry.Line(root, "Base", mat, postColor, 0.05f, SortNet, false, new Vector3(-0.16f, 0.025f, 0f), new Vector3(0.16f, 0.025f, 0f));
            if (baseLr != null) baseLr.useWorldSpace = false;

            // Mesh panel (crisp broadcast championship grid)
            int cols = 8;
            if (meshVerticalRenderers == null || meshVerticalRenderers.Length != cols + 1)
            {
                meshVerticalRenderers = new LineRenderer[cols + 1];
                meshVerticalBaseX = new float[cols + 1];
            }
            Color crispMeshColor = new Color(0.92f, 0.96f, 1.00f, 0.70f);
            for (int i = 0; i <= cols; i++)
            {
                float x = Mathf.Lerp(-hw, hw, i / (float)cols);
                for (int k = 0; k < NetRippleVerticalPointCount; k++)
                {
                    float vt = k / (float)(NetRippleVerticalPointCount - 1);
                    meshVerticalScratchPts[k] = new Vector3(x, Mathf.Lerp(bottom, top, vt), 0f);
                }
                var meshVLr = LineGeometry.Line(root, "MeshV" + i, mat, crispMeshColor, 0.018f, SortNet + 1, false, meshVerticalScratchPts);
                if (meshVLr != null) meshVLr.useWorldSpace = false;
                meshVerticalRenderers[i] = meshVLr;
                meshVerticalBaseX[i] = x;
            }
            int rows = Mathf.Max(3, Mathf.RoundToInt(panelDepth / 0.080f));
            if (meshHorizontalRenderers == null || meshHorizontalRenderers.Length != rows + 1)
            {
                meshHorizontalRenderers = new LineRenderer[rows + 1];
                meshHorizontalLocalY = new float[rows + 1];
            }
            for (int j = 0; j <= rows; j++)
            {
                float y = Mathf.Lerp(bottom, top, j / (float)rows);
                var meshHLr = LineGeometry.Line(root, "MeshH" + j, mat, crispMeshColor, 0.017f, SortNet + 1, false, new Vector3(-hw, y, 0f), new Vector3(hw, y, 0f));
                if (meshHLr != null) meshHLr.useWorldSpace = false;
                meshHorizontalRenderers[j] = meshHLr;
                meshHorizontalLocalY[j] = y;
            }
            // Top & bottom canvas tapes (crisp white canvas + subtle underside trim)
            var topTapeShadowLr = LineGeometry.Line(root, "TopTapeShadow", mat, new Color(0.14f, 0.20f, 0.32f, 0.55f), 0.024f, SortNet + 2, false,
                new Vector3(-hw - 0.02f, top - 0.045f, 0f), new Vector3(hw + 0.02f, top - 0.045f, 0f));
            if (topTapeShadowLr != null) topTapeShadowLr.useWorldSpace = false;

            var topTapeLr = LineGeometry.Line(root, "TopTape", mat, tapeColor, 0.092f, SortNet + 3, false, new Vector3(-hw - 0.02f, top, 0f), new Vector3(hw + 0.02f, top, 0f));
            if (topTapeLr != null) topTapeLr.useWorldSpace = false;
            topTapeRenderer = topTapeLr;
            var bottomTapeLr = LineGeometry.Line(root, "BottomTape", mat, tapeColor, 0.050f, SortNet + 3, false, new Vector3(-hw, bottom, 0f), new Vector3(hw, bottom, 0f));
            if (bottomTapeLr != null) bottomTapeLr.useWorldSpace = false;
            bottomTapeRenderer = bottomTapeLr;

            // Championship red-and-white striped side antenna extending above the top tape
            float antennaBottom = bottom;
            float antennaTop = top + 0.55f;
            int stripes = 6;
            Color antennaRed = new Color(0.92f, 0.18f, 0.18f, 1f);
            for (int s = 0; s < stripes; s++)
            {
                float sy0 = Mathf.Lerp(antennaBottom, antennaTop, s / (float)stripes);
                float sy1 = Mathf.Lerp(antennaBottom, antennaTop, (s + 1) / (float)stripes);
                Color sc = (s % 2 == 0) ? tapeColor : antennaRed;
                var antLr = LineGeometry.Line(root, "AntennaStripe_" + s, mat, sc, 0.028f, SortNet + 3, false,
                    new Vector3(0f, sy0, 0f), new Vector3(0f, sy1, 0f));
                if (antLr != null) antLr.useWorldSpace = false;
            }
        }
    }
}

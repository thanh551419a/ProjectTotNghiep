using System;
using System.Collections.Generic;
using Spike.UI.Meta;
using UnityEngine;

namespace Simulation
{
    public enum TutorialGhostPose
    {
        StandReady = 0,
        BumpReceive = 1,
        SlideDive = 2,
        JumpTakeoff = 3,
        AirborneSpike = 4
    }

    /// <summary>
    /// World-space hollow-line character contour guide and dual-stroke court floor target ring
    /// for TutorialStage1..3. Purely standalone coaching decor (never touches ECS entity Transforms).
    /// Renders immediately in Edit Mode ([ExecuteAlways]) and runs with 0 B GC at runtime.
    /// </summary>
    [ExecuteAlways]
    public sealed class TutorialCourtVisualGuides : MonoBehaviour
    {
        public const byte ContourAlphaThreshold = 64;
        public const int DefaultInnerLineThicknessPx = 3;
        public const int OuterShadowRadiusPx = 1;
        public const int ContourPaddingPx = 4;
        public const int FloorEllipseTexWidth = 256;
        public const int FloorEllipseTexHeight = 128;
        public const float DefaultFloorEllipsePpu = 100f;
        public const float DefaultCharacterHeightMeters = 2.0f;
        public const float DefaultMatchToleranceSimPx = 50f;
        public const float DefaultFloorRingWorldY = 0.02f;
        public const int DefaultHollowGhostSortingOrder = 12;
        public const int DefaultFloorRingSortingOrder = -5;

        private const float DefaultCharacterPpu = 100f;
        private const float FloorRingPulseFrequency = 3.6f;
        private const float FloorRingPulseMinScale = 1.00f;
        private const float FloorRingPulseMaxScale = 1.05f;
        private const float GhostHeadMarginWorldMeters = 0.16f;
        private const int PoseCount = 5;

        private static readonly Color32 TransparentPixel = new Color32(0, 0, 0, 0);
        private static readonly Color32 CoreWhitePixel = new Color32(255, 255, 255, 255);
        private static readonly Color32 OuterMicroShadowPixel = new Color32(12, 16, 24, 195);

        private readonly struct GhostCacheKey : IEquatable<GhostCacheKey>
        {
            public readonly Sprite sourceSprite;
            public readonly int innerThicknessPx;

            public GhostCacheKey(Sprite sourceSprite, int innerThicknessPx)
            {
                this.sourceSprite = sourceSprite;
                this.innerThicknessPx = innerThicknessPx;
            }

            public bool Equals(GhostCacheKey other) =>
                ReferenceEquals(sourceSprite, other.sourceSprite) && innerThicknessPx == other.innerThicknessPx;

            public override bool Equals(object obj) => obj is GhostCacheKey other && Equals(other);

            public override int GetHashCode() =>
                ((sourceSprite != null ? sourceSprite.GetHashCode() : 0) * 397) ^ innerThicknessPx;
        }

        private struct CachedHollowContour
        {
            public Texture2D texture;
            public Sprite sprite;
            public float opaqueHeightWorldAtScale1;
            public bool usesStickmanSheetScale;
            public float sourcePixelsPerUnit;
        }

        private static readonly Dictionary<GhostCacheKey, CachedHollowContour> HollowContourCache =
            new Dictionary<GhostCacheKey, CachedHollowContour>(16);

        private static readonly Sprite[] CachedStickmanPoseSprites = new Sprite[PoseCount];
        private static bool hasAttemptedStickmanPoseLookup;

        private static Texture2D cachedFloorEllipseTexture;
        private static Sprite cachedFloorEllipseSprite;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearStaticProceduralCaches()
        {
            foreach (KeyValuePair<GhostCacheKey, CachedHollowContour> kvp in HollowContourCache)
            {
                DestroyProceduralObject(kvp.Value.sprite);
                DestroyProceduralObject(kvp.Value.texture);
            }
            HollowContourCache.Clear();

            for (int i = 0; i < PoseCount; i++)
            {
                CachedStickmanPoseSprites[i] = null;
            }
            hasAttemptedStickmanPoseLookup = false;

            DestroyProceduralObject(cachedFloorEllipseSprite);
            DestroyProceduralObject(cachedFloorEllipseTexture);
            cachedFloorEllipseSprite = null;
            cachedFloorEllipseTexture = null;
        }

        private static void DestroyProceduralObject(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying)
            {
                Destroy(obj);
            }
            else
            {
                DestroyImmediate(obj);
            }
        }

        [Header("Child Renderers")]
        [SerializeField] private SpriteRenderer hollowGhostRenderer;
        [SerializeField] private SpriteRenderer floorRingRenderer;
        [SerializeField] private SpriteRenderer playerSpriteRenderer;

        [Header("Pose Source Overrides (Optional 0..4)")]
        [SerializeField] private Sprite[] poseOverrideSprites = new Sprite[PoseCount];

        [Header("Hollow Contour & Floor Ring Styling")]
        [SerializeField, Range(1, 6)] private int innerLineThicknessPx = DefaultInnerLineThicknessPx;
        [SerializeField] private float targetCharacterHeightMeters = DefaultCharacterHeightMeters;
        [SerializeField] private float matchToleranceSimPx = DefaultMatchToleranceSimPx;
        [SerializeField] private Color idleLineColor = new Color32(246, 242, 232, 238);
        [SerializeField] private Color matchedLineColor = new Color32(255, 208, 64, 255);
        [SerializeField] private Vector2 floorRingWorldSize = new Vector2(1.55f, 0.44f);
        [SerializeField] private float floorRingWorldY = DefaultFloorRingWorldY;
        [SerializeField] private int hollowGhostSortingOrder = DefaultHollowGhostSortingOrder;
        [SerializeField] private int floorRingSortingOrder = DefaultFloorRingSortingOrder;

        [Header("Edit-Mode Court Preview")]
        [SerializeField, Range(0, 2)] private int previewStageIndex = 0;
        [SerializeField] private float previewCenterSimX = 940f;
        [SerializeField] private float previewBottomSimY = 265f;
        [SerializeField] private TutorialGhostPose previewPose = TutorialGhostPose.BumpReceive;

        private bool isGuideVisible = true;
        private bool isFloorRingVisible = true;
        private bool isPlayerMatched;
        private float currentGhostCenterSimX = 940f;
        private float currentGhostBottomSimY = 265f;
        private float currentFloorRingSimX = 940f;
        private TutorialGhostPose currentPose = TutorialGhostPose.BumpReceive;
        private float currentAppliedGhostWorldHeight = DefaultCharacterHeightMeters;
        private Vector3 baseFloorRingLocalScale = Vector3.one;
        private bool hasRuntimeOverride;

        public SpriteRenderer HollowGhostRenderer => hollowGhostRenderer;
        public SpriteRenderer FloorRingRenderer => floorRingRenderer;
        public bool IsGuideVisible => isGuideVisible;
        public bool IsPlayerMatched => isPlayerMatched;
        public float MatchToleranceSimPx => matchToleranceSimPx;
        public float CurrentGhostCenterSimX => currentGhostCenterSimX;
        public float CurrentGhostBottomSimY => currentGhostBottomSimY;
        public float CurrentFloorRingSimX => currentFloorRingSimX;
        public TutorialGhostPose CurrentPose => currentPose;

        public Vector3 HollowGhostHeadWorldPosition
        {
            get
            {
                float worldX = CourtGeometry.ToWorldX(currentGhostCenterSimX);
                float worldY = CourtGeometry.ToWorldY(currentGhostBottomSimY) + currentAppliedGhostWorldHeight + GhostHeadMarginWorldMeters;
                return new Vector3(worldX, worldY, 0f);
            }
        }

        public void ConfigureBakedRenderers(
            SpriteRenderer bakedGhostRenderer,
            SpriteRenderer bakedFloorRingRenderer,
            SpriteRenderer bakedPlayerSpriteRenderer,
            int stageIndex,
            float stagePreviewSimX,
            float stagePreviewSimY,
            TutorialGhostPose stagePreviewPose)
        {
            hollowGhostRenderer = bakedGhostRenderer;
            floorRingRenderer = bakedFloorRingRenderer;
            playerSpriteRenderer = bakedPlayerSpriteRenderer;
            previewStageIndex = Mathf.Clamp(stageIndex, 0, 2);
            previewCenterSimX = stagePreviewSimX;
            previewBottomSimY = stagePreviewSimY;
            previewPose = stagePreviewPose;
            hasRuntimeOverride = false;
            ApplyEditModePreviewNow();
        }

        private void OnEnable()
        {
            EnsureChildRendererReferences();
            if (!Application.isPlaying || !hasRuntimeOverride)
            {
                ApplyEditModePreviewNow();
            }
            else
            {
                RefreshVisualRenderers();
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (Application.isPlaying) return;
            EnsureChildRendererReferences();
            ApplyEditModePreviewNow();
        }
#endif

        public void ApplyEditModePreviewNow()
        {
            isGuideVisible = true;
            isFloorRingVisible = true;
            isPlayerMatched = false;
            currentGhostCenterSimX = previewCenterSimX;
            currentGhostBottomSimY = previewBottomSimY;
            currentFloorRingSimX = previewCenterSimX;
            currentPose = previewPose;
            RefreshVisualRenderers();
        }

        public void SetGuideTarget(
            bool visible,
            float ghostCenterSimX,
            float ghostBottomSimY,
            TutorialGhostPose pose,
            float floorRingSimX,
            bool showFloorRing = true)
        {
            hasRuntimeOverride = true;

            bool stateChanged =
                isGuideVisible != visible ||
                isFloorRingVisible != showFloorRing ||
                currentPose != pose ||
                Mathf.Abs(currentGhostCenterSimX - ghostCenterSimX) > 0.01f ||
                Mathf.Abs(currentGhostBottomSimY - ghostBottomSimY) > 0.01f ||
                Mathf.Abs(currentFloorRingSimX - floorRingSimX) > 0.01f;

            isGuideVisible = visible;
            isFloorRingVisible = visible && showFloorRing;
            currentGhostCenterSimX = ghostCenterSimX;
            currentGhostBottomSimY = ghostBottomSimY;
            currentFloorRingSimX = floorRingSimX;
            currentPose = pose;

            if (!visible)
            {
                isPlayerMatched = false;
            }

            if (stateChanged)
            {
                RefreshVisualRenderers();
            }
        }

        public void UpdatePlayerMatchState(float playerCenterSimX, float playerBottomSimY)
        {
            _ = playerBottomSimY;
            if (!isGuideVisible)
            {
                if (isPlayerMatched)
                {
                    isPlayerMatched = false;
                    ApplyActiveTintColors();
                }
                return;
            }

            float compareX = isFloorRingVisible ? currentFloorRingSimX : currentGhostCenterSimX;
            bool matched = Mathf.Abs(playerCenterSimX - compareX) <= Mathf.Max(4f, matchToleranceSimPx);
            if (matched != isPlayerMatched)
            {
                isPlayerMatched = matched;
                ApplyActiveTintColors();
            }
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying || !isGuideVisible || !isFloorRingVisible || floorRingRenderer == null)
            {
                return;
            }

            float wave = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * FloorRingPulseFrequency);
            float pulse = Mathf.Lerp(FloorRingPulseMinScale, FloorRingPulseMaxScale, wave);
            floorRingRenderer.transform.localScale = new Vector3(
                baseFloorRingLocalScale.x * pulse,
                baseFloorRingLocalScale.y * pulse,
                1f);
        }

        private void EnsureChildRendererReferences()
        {
            if (hollowGhostRenderer == null)
            {
                Transform child = transform.Find("HollowLineGhost");
                if (child != null) hollowGhostRenderer = child.GetComponent<SpriteRenderer>();
            }
            if (floorRingRenderer == null)
            {
                Transform child = transform.Find("FloorTargetRing");
                if (child != null) floorRingRenderer = child.GetComponent<SpriteRenderer>();
            }
        }

        private void RefreshVisualRenderers()
        {
            EnsureChildRendererReferences();

            if (hollowGhostRenderer != null)
            {
                hollowGhostRenderer.enabled = isGuideVisible;
                hollowGhostRenderer.sortingOrder = hollowGhostSortingOrder;
                if (isGuideVisible)
                {
                    Sprite sourcePoseSprite = ResolveSourcePoseSprite(currentPose);
                    if (TryGetOrBuildHollowContour(sourcePoseSprite, Mathf.Clamp(innerLineThicknessPx, 1, 6), out CachedHollowContour contour) &&
                        contour.sprite != null)
                    {
                        hollowGhostRenderer.sprite = contour.sprite;
                        float desiredHeightMeters = Mathf.Max(0.5f, targetCharacterHeightMeters);
                        float uniformScale;
                        if (contour.usesStickmanSheetScale && contour.sourcePixelsPerUnit > 0f)
                        {
                            float idleBodyLocal = SimulationEntityReader.DefaultIdleRefBodyHeightPx / contour.sourcePixelsPerUnit;
                            uniformScale = idleBodyLocal > 0.001f ? (desiredHeightMeters / idleBodyLocal) : 1f;
                            currentAppliedGhostWorldHeight = contour.opaqueHeightWorldAtScale1 * uniformScale;
                        }
                        else
                        {
                            float hLocal = Mathf.Max(0.05f, contour.opaqueHeightWorldAtScale1);
                            uniformScale = desiredHeightMeters / hLocal;
                            currentAppliedGhostWorldHeight = desiredHeightMeters;
                        }

                        Transform ghostTr = hollowGhostRenderer.transform;
                        ghostTr.position = new Vector3(
                            CourtGeometry.ToWorldX(currentGhostCenterSimX),
                            CourtGeometry.ToWorldY(currentGhostBottomSimY),
                            0f);
                        ghostTr.rotation = Quaternion.identity;
                        ghostTr.localScale = new Vector3(uniformScale, uniformScale, 1f);
                    }
                }
            }

            if (floorRingRenderer != null)
            {
                floorRingRenderer.enabled = isGuideVisible && isFloorRingVisible;
                floorRingRenderer.sortingOrder = floorRingSortingOrder;
                if (isGuideVisible && isFloorRingVisible)
                {
                    Sprite ringSprite = GetOrCreateFloorEllipseSprite();
                    floorRingRenderer.sprite = ringSprite;
                    float spriteW = FloorEllipseTexWidth / DefaultFloorEllipsePpu;
                    float spriteH = FloorEllipseTexHeight / DefaultFloorEllipsePpu;
                    baseFloorRingLocalScale = new Vector3(
                        Mathf.Max(0.2f, floorRingWorldSize.x) / spriteW,
                        Mathf.Max(0.1f, floorRingWorldSize.y) / spriteH,
                        1f);

                    Transform ringTr = floorRingRenderer.transform;
                    ringTr.position = new Vector3(
                        CourtGeometry.ToWorldX(currentFloorRingSimX),
                        CourtGeometry.ToWorldY(CourtGeometry.FloorY) + floorRingWorldY,
                        0f);
                    ringTr.rotation = Quaternion.identity;
                    ringTr.localScale = baseFloorRingLocalScale;
                }
            }

            ApplyActiveTintColors();
        }

        private void ApplyActiveTintColors()
        {
            Color activeColor = isPlayerMatched ? matchedLineColor : idleLineColor;
            if (hollowGhostRenderer != null)
            {
                hollowGhostRenderer.color = activeColor;
            }
            if (floorRingRenderer != null)
            {
                floorRingRenderer.color = activeColor;
            }
        }

        private Sprite ResolveSourcePoseSprite(TutorialGhostPose pose)
        {
            int idx = Mathf.Clamp((int)pose, 0, PoseCount - 1);
            if (poseOverrideSprites != null && idx < poseOverrideSprites.Length && poseOverrideSprites[idx] != null)
            {
                return poseOverrideSprites[idx];
            }

            Sprite stickmanSprite = ResolveStickmanPoseSprite(pose);
            if (stickmanSprite != null)
            {
                return stickmanSprite;
            }

            string poseKey = MapGhostPoseToFactoryKey(pose);
            Sprite metaPoseSprite = SpikeMetaVisualFactory.GetCharacterPoseSprite(poseKey);
            if (metaPoseSprite != null)
            {
                return metaPoseSprite;
            }

            if (playerSpriteRenderer != null && playerSpriteRenderer.sprite != null)
            {
                return playerSpriteRenderer.sprite;
            }

            return null;
        }

        private static string MapGhostPoseToFactoryKey(TutorialGhostPose pose)
        {
            switch (pose)
            {
                case TutorialGhostPose.BumpReceive:
                    return "bump";
                case TutorialGhostPose.SlideDive:
                    return "slide";
                case TutorialGhostPose.JumpTakeoff:
                    return "jump";
                case TutorialGhostPose.AirborneSpike:
                    return "spike";
                default:
                    return "idle";
            }
        }

        private static Sprite ResolveStickmanPoseSprite(TutorialGhostPose pose)
        {
            if (!hasAttemptedStickmanPoseLookup)
            {
                hasAttemptedStickmanPoseLookup = true;
                CachedStickmanPoseSprites[(int)TutorialGhostPose.StandReady] = LoadStickmanFrame("Stickman/IDLE", 0.0f);
                CachedStickmanPoseSprites[(int)TutorialGhostPose.BumpReceive] =
                    LoadStickmanFrame("Stickman/Tossing", 0.15f) ?? LoadStickmanFrame("Stickman/IDLE", 0.0f);
                CachedStickmanPoseSprites[(int)TutorialGhostPose.SlideDive] = LoadStickmanFrame("Stickman/Slide", 0.45f);
                CachedStickmanPoseSprites[(int)TutorialGhostPose.JumpTakeoff] =
                    LoadStickmanFrame("Stickman/Jumping", 0.18f) ?? LoadStickmanFrame("Stickman/JUMP", 0.25f);
                CachedStickmanPoseSprites[(int)TutorialGhostPose.AirborneSpike] =
                    LoadStickmanFrame("Stickman/SPIKE_STRONG", 0.45f) ?? LoadStickmanFrame("Stickman/SPIKE_MEDIUM", 0.45f);
            }

            return CachedStickmanPoseSprites[Mathf.Clamp((int)pose, 0, PoseCount - 1)];
        }

        private static Sprite LoadStickmanFrame(string resourceSheetPath, float normalizedFrameIndex)
        {
            Sprite[] frames = Resources.LoadAll<Sprite>(resourceSheetPath);
            if (frames == null || frames.Length == 0)
            {
                return null;
            }
            int frameIdx = Mathf.Clamp(Mathf.RoundToInt((frames.Length - 1) * Mathf.Clamp01(normalizedFrameIndex)), 0, frames.Length - 1);
            return frames[frameIdx];
        }

        private static bool TryGetOrBuildHollowContour(
            Sprite sourceSprite,
            int innerLinePx,
            out CachedHollowContour result)
        {
            if (sourceSprite == null || sourceSprite.texture == null)
            {
                result = default;
                return false;
            }

            GhostCacheKey key = new GhostCacheKey(sourceSprite, innerLinePx);
            if (HollowContourCache.TryGetValue(key, out result) && result.sprite != null)
            {
                return true;
            }

            Texture2D srcTex = sourceSprite.texture;
            int texW = srcTex.width;
            int texH = srcTex.height;
            if (texW <= 0 || texH <= 0)
            {
                result = default;
                return false;
            }

            Color32[] fullTexPixels = ReadFullTextureViaBlit(srcTex);
            if (fullTexPixels == null || fullTexPixels.Length != texW * texH)
            {
                result = default;
                return false;
            }

            Rect scanRect = (!sourceSprite.packed && sourceSprite.rect.width > 0f && sourceSprite.rect.height > 0f)
                ? sourceSprite.rect
                : sourceSprite.textureRect;

            int x0 = Mathf.Clamp(Mathf.FloorToInt(scanRect.x), 0, texW - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(scanRect.y), 0, texH - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt(scanRect.xMax) - 1, x0, texW - 1);
            int y1 = Mathf.Clamp(Mathf.CeilToInt(scanRect.yMax) - 1, y0, texH - 1);

            int cropW = x1 - x0 + 1;
            int cropH = y1 - y0 + 1;
            int pad = ContourPaddingPx;
            int outW = cropW + pad * 2;
            int outH = cropH + pad * 2;

            bool[] opaqueMask = new bool[outW * outH];
            int minOpaqueX = int.MaxValue;
            int maxOpaqueX = int.MinValue;
            int minOpaqueY = int.MaxValue;
            int maxOpaqueY = int.MinValue;

            for (int cy = 0; cy < cropH; cy++)
            {
                int srcRow = (y0 + cy) * texW;
                int dstY = cy + pad;
                int dstRow = dstY * outW;
                for (int cx = 0; cx < cropW; cx++)
                {
                    if (fullTexPixels[srcRow + x0 + cx].a >= ContourAlphaThreshold)
                    {
                        int dstX = cx + pad;
                        opaqueMask[dstRow + dstX] = true;
                        if (dstX < minOpaqueX) minOpaqueX = dstX;
                        if (dstX > maxOpaqueX) maxOpaqueX = dstX;
                        if (dstY < minOpaqueY) minOpaqueY = dstY;
                        if (dstY > maxOpaqueY) maxOpaqueY = dstY;
                    }
                }
            }

            Color32[] outPixels = new Color32[outW * outH];
            int innerRSq = innerLinePx * innerLinePx;

            for (int oy = 0; oy < outH; oy++)
            {
                int rowOffset = oy * outW;
                for (int ox = 0; ox < outW; ox++)
                {
                    int idx = rowOffset + ox;
                    if (opaqueMask[idx])
                    {
                        bool allInnerNeighborsOpaque = true;
                        for (int dy = -innerLinePx; dy <= innerLinePx && allInnerNeighborsOpaque; dy++)
                        {
                            int ny = oy + dy;
                            for (int dx = -innerLinePx; dx <= innerLinePx; dx++)
                            {
                                if (dx * dx + dy * dy > innerRSq) continue;
                                int nx = ox + dx;
                                if (nx < 0 || nx >= outW || ny < 0 || ny >= outH || !opaqueMask[ny * outW + nx])
                                {
                                    allInnerNeighborsOpaque = false;
                                    break;
                                }
                            }
                        }

                        // 100% transparent interior (alpha = 0) vs pure white hollow contour core line
                        outPixels[idx] = allInnerNeighborsOpaque ? TransparentPixel : CoreWhitePixel;
                    }
                    else
                    {
                        bool nearOpaque = false;
                        for (int dy = -OuterShadowRadiusPx; dy <= OuterShadowRadiusPx && !nearOpaque; dy++)
                        {
                            int ny = oy + dy;
                            if (ny < 0 || ny >= outH) continue;
                            for (int dx = -OuterShadowRadiusPx; dx <= OuterShadowRadiusPx; dx++)
                            {
                                if (dx == 0 && dy == 0) continue;
                                int nx = ox + dx;
                                if (nx >= 0 && nx < outW && opaqueMask[ny * outW + nx])
                                {
                                    nearOpaque = true;
                                    break;
                                }
                            }
                        }

                        outPixels[idx] = nearOpaque ? OuterMicroShadowPixel : TransparentPixel;
                    }
                }
            }

            Texture2D contourTex = new Texture2D(outW, outH, TextureFormat.RGBA32, mipChain: false)
            {
                name = "HollowGhostContour_" + sourceSprite.name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            contourTex.SetPixels32(outPixels);
            contourTex.Apply(updateMipmaps: false, makeNoLongerReadable: true);

            bool usesStickmanScale = Mathf.Approximately(
                sourceSprite.pixelsPerUnit,
                SimulationEntityReader.DefaultPixelsPerUnit);
            float outPpu = sourceSprite.pixelsPerUnit > 0f ? sourceSprite.pixelsPerUnit : DefaultCharacterPpu;

            float pivotNormalizedX = 0.5f;
            float pivotNormalizedY = (float)pad / outH;
            int opaqueSpanHeightPx = cropH;

            if (minOpaqueX <= maxOpaqueX && minOpaqueY <= maxOpaqueY)
            {
                float opaqueCenterX = (minOpaqueX + maxOpaqueX + 1) * 0.5f;
                pivotNormalizedX = Mathf.Clamp01(opaqueCenterX / outW);
                pivotNormalizedY = Mathf.Clamp01((float)minOpaqueY / outH);
                opaqueSpanHeightPx = Mathf.Max(8, maxOpaqueY - minOpaqueY + 1);
            }

            Sprite contourSprite = Sprite.Create(
                contourTex,
                new Rect(0f, 0f, outW, outH),
                new Vector2(pivotNormalizedX, pivotNormalizedY),
                outPpu,
                0u,
                SpriteMeshType.FullRect);
            contourSprite.name = contourTex.name + "_Sprite";
            contourSprite.hideFlags = HideFlags.HideAndDontSave;

            result = new CachedHollowContour
            {
                texture = contourTex,
                sprite = contourSprite,
                opaqueHeightWorldAtScale1 = opaqueSpanHeightPx / outPpu,
                usesStickmanSheetScale = usesStickmanScale,
                sourcePixelsPerUnit = outPpu
            };

            HollowContourCache[key] = result;
            return true;
        }

        private static Color32[] ReadFullTextureViaBlit(Texture2D sourceTex)
        {
            RenderTexture prevActive = RenderTexture.active;
            RenderTexture tmpRt = RenderTexture.GetTemporary(
                sourceTex.width,
                sourceTex.height,
                0,
                RenderTextureFormat.ARGB32,
                RenderTextureReadWrite.Default);
            Texture2D readableTex = null;
            try
            {
                Graphics.Blit(sourceTex, tmpRt);
                RenderTexture.active = tmpRt;
                readableTex = new Texture2D(sourceTex.width, sourceTex.height, TextureFormat.RGBA32, mipChain: false)
                {
                    hideFlags = HideFlags.HideAndDontSave
                };
                readableTex.ReadPixels(new Rect(0f, 0f, sourceTex.width, sourceTex.height), 0, 0, recalculateMipMaps: false);
                return readableTex.GetPixels32();
            }
            catch
            {
                return sourceTex.isReadable ? sourceTex.GetPixels32() : null;
            }
            finally
            {
                RenderTexture.active = prevActive;
                RenderTexture.ReleaseTemporary(tmpRt);
                DestroyProceduralObject(readableTex);
            }
        }

        public static Sprite GetOrCreateFloorEllipseSprite()
        {
            if (cachedFloorEllipseSprite != null)
            {
                return cachedFloorEllipseSprite;
            }

            if (cachedFloorEllipseTexture == null)
            {
                cachedFloorEllipseTexture = BuildDualStrokeFloorEllipseTexture();
            }

            cachedFloorEllipseSprite = Sprite.Create(
                cachedFloorEllipseTexture,
                new Rect(0f, 0f, FloorEllipseTexWidth, FloorEllipseTexHeight),
                new Vector2(0.5f, 0.5f),
                DefaultFloorEllipsePpu,
                0u,
                SpriteMeshType.FullRect);
            cachedFloorEllipseSprite.name = "TutorialFloorTargetEllipse_Sprite";
            cachedFloorEllipseSprite.hideFlags = HideFlags.HideAndDontSave;
            return cachedFloorEllipseSprite;
        }

        private static Texture2D BuildDualStrokeFloorEllipseTexture()
        {
            const int w = FloorEllipseTexWidth;
            const int h = FloorEllipseTexHeight;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, mipChain: false)
            {
                name = "TutorialFloorTargetEllipse_Tex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };

            Color32[] pixels = new Color32[w * h];
            float cx = (w - 1) * 0.5f;
            float cy = (h - 1) * 0.5f;
            float rx = cx - 4.0f;
            float ry = cy - 4.0f;
            float invRxSq = 1f / (rx * rx);
            float invRySq = 1f / (ry * ry);
            float invRx4 = invRxSq * invRxSq;
            float invRy4 = invRySq * invRySq;

            const float coreStrokeWidthPx = 5.4f;
            const float outerShadowWidthPx = 1.6f;

            for (int y = 0; y < h; y++)
            {
                float dy = y - cy;
                int rowOffset = y * w;
                for (int x = 0; x < w; x++)
                {
                    float dx = x - cx;
                    float normR = Mathf.Sqrt(dx * dx * invRxSq + dy * dy * invRySq);
                    if (normR < 0.001f)
                    {
                        pixels[rowOffset + x] = new Color32(255, 255, 255, 28);
                        continue;
                    }

                    float gradLen = Mathf.Sqrt(dx * dx * invRx4 + dy * dy * invRy4) / normR;
                    float signedDistPx = (normR - 1f) / Mathf.Max(gradLen, 0.0001f);

                    if (signedDistPx >= -coreStrokeWidthPx && signedDistPx <= 0.15f)
                    {
                        float innerFade = Mathf.Clamp01((signedDistPx + coreStrokeWidthPx) * 1.25f);
                        float outerJoin = Mathf.Clamp01((0.35f - signedDistPx) * 1.7f);
                        byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(innerFade * outerJoin * 255f), 0, 255);
                        pixels[rowOffset + x] = new Color32(255, 255, 255, a);
                    }
                    else if (signedDistPx < -coreStrokeWidthPx)
                    {
                        // Crisp inner concentric target boundary + subtle translucent floor zone fill (UI-026)
                        bool onInnerSubRing = signedDistPx >= -10.8f && signedDistPx <= -9.1f;
                        byte innerAlpha = onInnerSubRing ? (byte)138 : (byte)28;
                        pixels[rowOffset + x] = new Color32(255, 255, 255, innerAlpha);
                    }
                    else if (signedDistPx > 0.15f && signedDistPx <= outerShadowWidthPx)
                    {
                        float shadowFade = Mathf.Clamp01((outerShadowWidthPx - signedDistPx) * 1.25f);
                        byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(shadowFade * OuterMicroShadowPixel.a), 0, 255);
                        pixels[rowOffset + x] = new Color32(
                            OuterMicroShadowPixel.r,
                            OuterMicroShadowPixel.g,
                            OuterMicroShadowPixel.b,
                            a);
                    }
                    else
                    {
                        pixels[rowOffset + x] = TransparentPixel;
                    }
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
            return tex;
        }
    }
}

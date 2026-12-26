using System.Collections.Generic;
using UnityEngine;

namespace Simulation
{
    [System.Serializable]
    internal sealed class CourtTrapezoidSceneConfig
    {
        public string scene;
        public CourtTrapezoidEntry[] entries;
    }

    [System.Serializable]
    internal sealed class CourtTrapezoidEntry
    {
        public string path;
        public string sourceGameObjectFileID;
        public string materialGuid;
        public Vector2 nearLeft;
        public Vector2 nearRight;
        public Vector2 farRight;
        public Vector2 farLeft;
        public Color tint;
        public int sortingOrder;
    }

    /// <summary>
    /// Draws the volleyball court and medieval/stadium arena backdrop procedurally.
    /// Every court coordinate comes from the native court configuration mirrored in CourtGeometry and is
    /// converted with the same origin/axis convention as the native snapshot (net centre on the floor).
    ///
    /// Side-view presentation: the floor line (native y = 265) is the centre of a shallow floor band
    /// (±CourtBandHalfDepth) so the court markings remain readable from the side camera:
    ///   near / far side lines, end lines (native 9 m lines x = 650 / 2090), attack lines
    ///   (3 m lines x = 1130 / 1610), centre line under the net (x = 1370), free zone up to the
    ///   BigRect edges (x = 10 / 2730) and the BigRect play-area outline (2720 x 1000).
    /// Building is idempotent: previously generated children are removed first.
    /// </summary>
    [ExecuteAlways]
    [DefaultExecutionOrder(-50)]
    public class CourtLineRenderer : MonoBehaviour
    {
        private const string TrapezoidConfigResourceFolder = "CourtTrapezoids/";
        private const string PreservedTrapezoidMaterialGuid = "9dfc825aed78fcd4ba02077103263b40";
        private const int PreservedTrapezoidCount = 9;
        public struct Segment
        {
            public string name;
            public Vector2 a, b;
        }

        [SerializeField] private Material lineMaterial;
        [SerializeField] private Sprite arenaBackgroundSprite;
        [SerializeField] private SpriteRenderer externalStageBackgroundRenderer;
        [SerializeField] private bool autoFitExternalBackgroundToArena = true;
        [Tooltip("When enabled, manual Scene View / Inspector edits to Court and any child court lines under Court/Generated are preserved across Edit Mode and Play Mode instead of being overwritten.")]
        [SerializeField] private bool preserveSceneTransforms = true;
        [SerializeField, HideInInspector] private Vector3 lastEditorCourtPosition;
        [SerializeField, HideInInspector] private bool hasLastEditorCourtPosition;
        [SerializeField] private float lineWidth = 0.14f;
        [SerializeField] private float perspectiveTaper = 0.065f;
        [SerializeField] private Color lineColor = new Color(0.97f, 0.98f, 0.99f, 1f);
        [SerializeField] private Color courtColor = new Color(0.48f, 0.73f, 0.49f, 0.42f);
        [SerializeField] private Color frontZoneColor = new Color(0.55f, 0.78f, 0.55f, 0.16f);
        [SerializeField] private Color freeZoneColor = new Color(0.14f, 0.27f, 0.38f, 0.0f);
        [SerializeField] private Color playAreaOutlineColor = new Color(0.55f, 0.80f, 1f, 0.0f);
        [SerializeField] private Color skyTop = new Color(0.09f, 0.08f, 0.07f, 1f);
        [SerializeField] private Color skyBottom = new Color(0.22f, 0.14f, 0.08f, 1f);

        private const string BackgroundResourcePath = "Overhaul/Arenas/arena_championship_main";
        private const string LegacyBackgroundResourcePath = "Background/volleyball-full-court-no-lines-5440x2720";
        private const string BackgroundAssetPath = "Assets/Art/Background/volleyball-full-court-no-lines-5440x2720.png";
        public const float BackgroundTargetWidthWorld = 48.0f;
        public const float BackgroundTargetHeightWorld = 26.0f;
        public const float BackgroundBottomWorldY = -8.80f;
        private const float BackgroundPixelsPerUnit = 160f;
        private const float DefaultSidelineWidth = 0.15f;
        private const float DefaultFarSidelineWidth = 0.135f;
        private const float DefaultAttackLineWidth = 0.13f;
        private const float MinVisibleColorAlpha = 0.001f;

        private static Sprite cachedArenaBackgroundSprite;
        private static Material cachedSpriteMaterial;
        private static SpriteRenderer cachedArenaBackgroundRenderer;
        private static CourtLineRenderer activeOffsetOwner;
        private static Rect cachedArenaBackgroundWorldBounds = new Rect(
            -BackgroundTargetWidthWorld * 0.5f,
            BackgroundBottomWorldY,
            BackgroundTargetWidthWorld,
            BackgroundTargetHeightWorld);

        public static Rect DefaultArenaBackgroundWorldBounds => new Rect(
            -BackgroundTargetWidthWorld * 0.5f,
            BackgroundBottomWorldY,
            BackgroundTargetWidthWorld,
            BackgroundTargetHeightWorld);

        public static Rect ArenaBackgroundWorldBounds => cachedArenaBackgroundWorldBounds;

        public const int SortBackground = -300, SortFreeZone = -200, SortCourt = -190, SortFrontZone = -185, SortOutline = -150, SortLines = -100;

        private readonly List<Segment> segments = new List<Segment>();
        private Transform root;
        private SpriteRenderer arenaBackgroundRenderer;
        private SpriteRenderer backdropRenderer;
        private LineRenderer centreLineRenderer;
        private NetView cachedSceneNetView;
        private bool netViewLookupAttempted;
        private float cachedNetRestX;
        private float cachedBandHalfDepth;
        private float netRippleElapsed = -1f;
        private float netRippleHitWorldY;
        private float netRippleDirectionSign = 1f;
        private readonly Vector3[] centreLineScratchPts = new Vector3[5];
        private readonly Vector3[] centreLineRestLocalPts = new Vector3[5];
        private bool hasCentreLineRestLocalPts;
        private bool isBuilt;
        private CourtTrapezoidSceneConfig preservedTrapezoids;
        private bool attemptedTrapezoidConfigLoad;

        public IReadOnlyList<Segment> Segments => segments;
        public int LineRendererCount { get; private set; }
        public bool IsNetRippleActive => netRippleElapsed >= 0f && netRippleElapsed < NetView.NetRippleDurationSeconds;
        public float CurrentNetRippleOffsetMeters { get; private set; }
        public int NetRippleTriggerCount { get; private set; }

        public SpriteRenderer ExternalStageBackgroundRenderer
        {
            get => externalStageBackgroundRenderer;
            set => externalStageBackgroundRenderer = value;
        }

        public bool AutoFitExternalBackgroundToArena
        {
            get => autoFitExternalBackgroundToArena;
            set => autoFitExternalBackgroundToArena = value;
        }

        public bool PreserveSceneTransforms
        {
            get => preserveSceneTransforms;
            set => preserveSceneTransforms = value;
        }

        public Material LineMaterial
        {
            get => lineMaterial;
            set => lineMaterial = value;
        }

        public static Material GetOrCreateUnlit2DSpriteMaterial(Material fallbackLineMaterial = null)
        {
            return ResolveUnlitSpriteMaterial(fallbackLineMaterial);
        }

        public void FitBackgroundRendererToArenaBounds(SpriteRenderer sr)
        {
            if (sr == null) return;

            float xRectL = (CourtGeometry.RectX - CourtGeometry.NetX) / CourtGeometry.PixelsPerMeter;
            float xRectR = (CourtGeometry.RectX + CourtGeometry.RectWidth - CourtGeometry.NetX) / CourtGeometry.PixelsPerMeter;
            float targetWidth = Mathf.Max(BackgroundTargetWidthWorld, xRectR - xRectL);
            float targetHeight = BackgroundTargetHeightWorld;
            float centerX = (xRectL + xRectR) * 0.5f;
            float centerY = BackgroundBottomWorldY + targetHeight * 0.5f;
            cachedArenaBackgroundWorldBounds = new Rect(
                centerX - targetWidth * 0.5f,
                centerY - targetHeight * 0.5f,
                targetWidth,
                targetHeight);

            Transform tr = sr.transform;
            tr.position = new Vector3(centerX, centerY, 0f);
            tr.rotation = Quaternion.identity;

            Sprite sp = sr.sprite;
            if (sp != null)
            {
                Vector2 spriteSize = sp.bounds.size;
                float scaleX = spriteSize.x > 0.001f ? targetWidth / spriteSize.x : 1f;
                float scaleY = spriteSize.y > 0.001f ? targetHeight / spriteSize.y : 1f;
                Vector3 parentLossy = tr.parent != null ? tr.parent.lossyScale : Vector3.one;
                float invParentX = Mathf.Abs(parentLossy.x) > 0.0001f ? 1f / parentLossy.x : 1f;
                float invParentY = Mathf.Abs(parentLossy.y) > 0.0001f ? 1f / parentLossy.y : 1f;
                tr.localScale = new Vector3(scaleX * invParentX, scaleY * invParentY, 1f);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticBackgroundCache()
        {
            cachedArenaBackgroundRenderer = null;
            cachedSpriteMaterial = null;
            cachedArenaBackgroundSprite = null;
            activeOffsetOwner = null;
            cachedArenaBackgroundWorldBounds = DefaultArenaBackgroundWorldBounds;
        }

        private bool IsSceneCourtAnchorCandidate()
        {
            return gameObject.scene.IsValid() && (gameObject.hideFlags & HideFlags.DontSave) == 0;
        }

        private void SyncCourtGeometryWorldOffset()
        {
            if (!IsSceneCourtAnchorCandidate())
            {
                return;
            }
            activeOffsetOwner = this;
            Vector3 pos = transform.position;
            CourtGeometry.WorldOffset = new Vector2(pos.x, pos.y);
        }

#if UNITY_EDITOR
        private void SyncEditModeSceneSiblingsWithCourtMove()
        {
            if (Application.isPlaying || !IsSceneCourtAnchorCandidate() || !gameObject.scene.isLoaded)
            {
                return;
            }

            Vector3 currentPos = transform.position;
            if (!hasLastEditorCourtPosition)
            {
                lastEditorCourtPosition = currentPos;
                hasLastEditorCourtPosition = true;
                return;
            }

            Vector3 delta = currentPos - lastEditorCourtPosition;
            if (delta.sqrMagnitude <= 1e-8f)
            {
                return;
            }

            lastEditorCourtPosition = currentPos;
            Vector3 delta2D = new Vector3(delta.x, delta.y, 0f);
            UnityEngine.SceneManagement.Scene activeScene = gameObject.scene;
            GameObject[] roots = activeScene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                GameObject rootGo = roots[r];
                if (rootGo == null) continue;

                SimulationEntityReader[] readers = rootGo.GetComponentsInChildren<SimulationEntityReader>(true);
                for (int i = 0; i < readers.Length; i++)
                {
                    SimulationEntityReader reader = readers[i];
                    if (reader == null || reader.transform.IsChildOf(transform)) continue;
                    reader.transform.position += delta2D;
                    UnityEditor.EditorUtility.SetDirty(reader.transform);
                }

                BallShadowView[] shadows = rootGo.GetComponentsInChildren<BallShadowView>(true);
                for (int i = 0; i < shadows.Length; i++)
                {
                    BallShadowView shadow = shadows[i];
                    if (shadow == null || shadow.transform.IsChildOf(transform)) continue;
                    shadow.transform.position += delta2D;
                    UnityEditor.EditorUtility.SetDirty(shadow.transform);
                }

                TutorialCourtVisualGuides[] guides = rootGo.GetComponentsInChildren<TutorialCourtVisualGuides>(true);
                for (int i = 0; i < guides.Length; i++)
                {
                    TutorialCourtVisualGuides guide = guides[i];
                    if (guide == null) continue;
                    guide.ApplyEditModePreviewNow();
                }
            }

            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif

#if UNITY_EDITOR
        private const string EditorUrpSpriteUnlitMatPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        private void EnsureEditorDefaultAssetsLoaded()
        {
            if (arenaBackgroundSprite == null)
            {
                arenaBackgroundSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundAssetPath);
            }
            if (lineMaterial == null)
            {
                lineMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(EditorUrpSpriteUnlitMatPath);
            }
        }

        private void Reset()
        {
            EnsureEditorDefaultAssetsLoaded();
        }

        private void OnValidate()
        {
            EnsureEditorDefaultAssetsLoaded();
        }
#endif

        [ContextMenu("Reset Court Lines To Default Geometry")]
        public void RebuildDefaultCourtLinesInScene()
        {
#if UNITY_EDITOR
            EnsureEditorDefaultAssetsLoaded();
#endif
            TryAutoLinkExternalStageBackground();
            Build();
            preserveSceneTransforms = true;
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
            if (gameObject.scene.IsValid())
            {
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
            }
#endif
        }

        private void TryAutoLinkExternalStageBackground()
        {
            if (externalStageBackgroundRenderer != null || !gameObject.scene.IsValid() || !gameObject.scene.isLoaded)
            {
                return;
            }

            GameObject[] roots = gameObject.scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                GameObject rootGo = roots[i];
                if (rootGo == null) continue;
                GameplayStageBackgroundController bgCtrl = rootGo.GetComponent<GameplayStageBackgroundController>();
                if (bgCtrl != null)
                {
                    SpriteRenderer targetSr = bgCtrl.TargetBackgroundRenderer != null
                        ? bgCtrl.TargetBackgroundRenderer
                        : rootGo.GetComponent<SpriteRenderer>();
                    if (targetSr != null)
                    {
                        externalStageBackgroundRenderer = targetSr;
                        return;
                    }
                }
                if (string.Equals(rootGo.name, "StageBackground", System.StringComparison.Ordinal))
                {
                    SpriteRenderer stageSr = rootGo.GetComponent<SpriteRenderer>();
                    if (stageSr != null)
                    {
                        externalStageBackgroundRenderer = stageSr;
                        return;
                    }
                }
            }
        }

        private Transform FindExistingGeneratedRoot()
        {
            if (root != null) return root;
            root = transform.Find("Generated");
            return root;
        }

        public bool HasExistingCourtLineChildren()
        {
            Transform gen = FindExistingGeneratedRoot();
            return gen != null &&
                   gen.Find("NearSideLine") != null &&
                   gen.Find("LeftEndLine") != null &&
                   gen.Find("CentreLine") != null;
        }

        private void RehydrateExistingHierarchy()
        {
            Transform gen = FindExistingGeneratedRoot();
            if (gen == null)
            {
                return;
            }

            gameObject.hideFlags = HideFlags.None;
            gen.gameObject.hideFlags = HideFlags.None;
            Material mat = LineGeometry.ResolveMaterial(lineMaterial);
            if (Application.isPlaying) ConfigurePreservedTrapezoids();

            if (externalStageBackgroundRenderer != null)
            {
                Transform dupBg = gen.Find("ArenaBackground");
                if (dupBg != null && dupBg != externalStageBackgroundRenderer.transform)
                {
                    if (Application.isPlaying) Destroy(dupBg.gameObject);
                    else DestroyImmediate(dupBg.gameObject);
                }
                Transform dupBackdrop = gen.Find("Backdrop");
                if (dupBackdrop != null)
                {
                    if (Application.isPlaying) Destroy(dupBackdrop.gameObject);
                    else DestroyImmediate(dupBackdrop.gameObject);
                }
            }

            CourtTrapezoidMesh[] trapezoids = gen.GetComponentsInChildren<CourtTrapezoidMesh>(true);
            for (int i = 0; i < trapezoids.Length; i++)
            {
                if (trapezoids[i] != null)
                {
                    trapezoids[i].EnsureRendered(mat);
                }
            }

            SpriteRenderer[] sprites = gen.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < sprites.Length; i++)
            {
                SpriteRenderer sr = sprites[i];
                if (sr == null) continue;
                sr.gameObject.hideFlags = HideFlags.None;
                string objName = sr.gameObject.name;
                if (objName == "ArenaBackground" || objName == "Backdrop")
                {
                    continue;
                }
                if (sr.sprite == null)
                {
                    sr.sprite = LineGeometry.WhiteSprite;
                }
                if (sr.sharedMaterial == null)
                {
                    sr.sharedMaterial = mat;
                }
            }

            segments.Clear();
            LineRendererCount = 0;
            centreLineRenderer = null;
            hasCentreLineRestLocalPts = false;

            LineRenderer[] lines = gen.GetComponentsInChildren<LineRenderer>(true);
            for (int i = 0; i < lines.Length; i++)
            {
                LineRenderer lr = lines[i];
                if (lr == null) continue;
                lr.gameObject.hideFlags = HideFlags.None;
                lr.useWorldSpace = false;
                if (lr.sharedMaterial == null)
                {
                    lr.sharedMaterial = mat;
                }
                LineRendererCount++;

                int ptCount = lr.positionCount;
                if (ptCount >= 2)
                {
                    Vector3 p0 = lr.transform.localPosition + lr.GetPosition(0);
                    Vector3 pLast = lr.transform.localPosition + lr.GetPosition(ptCount - 1);
                    segments.Add(new Segment
                    {
                        name = lr.gameObject.name,
                        a = new Vector2(p0.x, p0.y),
                        b = new Vector2(pLast.x, pLast.y)
                    });
                }

                if (lr.gameObject.name == "CentreLine")
                {
                    centreLineRenderer = lr;
                    if (lr.positionCount == centreLineRestLocalPts.Length)
                    {
                        lr.GetPositions(centreLineRestLocalPts);
                        hasCentreLineRestLocalPts = true;
                    }
                }
            }

            cachedNetRestX = 0f;
            cachedBandHalfDepth = CourtGeometry.CourtBandHalfDepth;
            float xRectL = (CourtGeometry.RectX - CourtGeometry.NetX) / CourtGeometry.PixelsPerMeter;
            float xRectR = (CourtGeometry.RectX + CourtGeometry.RectWidth - CourtGeometry.NetX) / CourtGeometry.PixelsPerMeter;
            UpdateCachedArenaBackgroundBounds(xRectL, xRectR);
            bool hasBg = BuildArenaBackgroundSprite(mat, xRectL, xRectR, forceCreateNew: false);
            SyncBackdropEnabledForCustomBackground(hasBg);
            EnsureV3CourtEdgeBevelApron(gen, mat);
            isBuilt = true;
        }

        private void EnsureV3CourtEdgeBevelApron(Transform gen, Material mat)
        {
            if (gen == null) return;

            // Hide legacy hard-edged rectangular quads now superseded by V3 smooth hardwood spotlight sheen & AO
            string[] legacyFlatQuads = { "FloorCenterSheen", "NetPostShadowFar", "NetPostShadowNear", "FloorNetShadow", "CourtsideAdBoard", "CourtsideAdBoardTrim" };
            for (int i = 0; i < legacyFlatQuads.Length; i++)
            {
                Transform legacyTr = gen.Find(legacyFlatQuads[i]);
                if (legacyTr != null && legacyTr.gameObject.activeSelf)
                {
                    legacyTr.gameObject.SetActive(false);
                }
            }

            // Clean foreshortened court-plane net contact shadow strictly inside [-d..+d] along x = 0 (zero back-wall artifacts!)
            float dShadow = CourtGeometry.CourtBandHalfDepth;
            Transform existingNetShadow = gen.Find("V3_CourtNetPlaneShadow");
            if (existingNetShadow == null)
            {
                LineGeometry.Quad(gen, "V3_CourtNetPlaneShadow", mat, new Color(0.08f, 0.05f, 0.02f, 0.17f),
                    Rect.MinMaxRect(-0.14f, -dShadow + 0.04f, 0.14f, dShadow - 0.04f), SortFrontZone + 2);
            }

            float d = CourtGeometry.CourtBandHalfDepth;
            float xEndL = (CourtGeometry.Left9mX - CourtGeometry.NetX) / CourtGeometry.PixelsPerMeter;
            float xEndR = (CourtGeometry.Right9mX - CourtGeometry.NetX) / CourtGeometry.PixelsPerMeter;
            float taper = Mathf.Clamp(perspectiveTaper, 0.02f, 0.14f);
            float xEndNearL = NearX(xEndL, 0f, taper);
            float xEndNearR = NearX(xEndR, 0f, taper);

            // Subtle 3D raised hardwood court front bevel + soft contact shadow onto the championship free-zone floor
            Transform existingBevel = gen.Find("V3_CourtFrontApronBevel");
            if (existingBevel == null)
            {
                LineGeometry.Quad(gen, "V3_CourtFrontApronBevel", mat, new Color(0.46f, 0.28f, 0.14f, 0.92f),
                    Rect.MinMaxRect(xEndNearL - 0.08f, -d - 0.09f, xEndNearR + 0.08f, -d), SortCourt - 1);
            }
            Transform existingShadow = gen.Find("V3_CourtFrontApronShadow");
            if (existingShadow == null)
            {
                LineGeometry.Quad(gen, "V3_CourtFrontApronShadow", mat, new Color(0.03f, 0.05f, 0.09f, 0.42f),
                    Rect.MinMaxRect(xEndNearL - 0.22f, -d - 0.22f, xEndNearR + 0.22f, -d - 0.09f), SortCourt - 2);
            }
        }

        private void ConfigurePreservedTrapezoids()
        {
            string sceneName = gameObject.scene.name;
            if (sceneName != "GameplayStage" && sceneName != "TutorialStage1" &&
                sceneName != "TutorialStage2" && sceneName != "TutorialStage3") return;

            if (!attemptedTrapezoidConfigLoad)
            {
                attemptedTrapezoidConfigLoad = true;
                TextAsset asset = Resources.Load<TextAsset>(TrapezoidConfigResourceFolder + sceneName);
                if (asset != null) preservedTrapezoids = JsonUtility.FromJson<CourtTrapezoidSceneConfig>(asset.text);
            }

            if (preservedTrapezoids == null || preservedTrapezoids.scene != sceneName ||
                preservedTrapezoids.entries == null || preservedTrapezoids.entries.Length != PreservedTrapezoidCount)
            {
                Debug.LogError("Court trapezoid configuration missing or incomplete for " + sceneName, this);
                return;
            }
            if (lineMaterial == null)
            {
                Debug.LogError("Court trapezoid material reference missing for " + sceneName, this);
                return;
            }

            for (int i = 0; i < preservedTrapezoids.entries.Length; i++)
            {
                CourtTrapezoidEntry entry = preservedTrapezoids.entries[i];
                if (entry.materialGuid != PreservedTrapezoidMaterialGuid)
                {
                    Debug.LogError("Court trapezoid material GUID mismatch: " + entry.path, this);
                    continue;
                }
                Transform target = transform.Find(entry.path);
                if (target == null)
                {
                    Debug.LogError("Court trapezoid target missing: " + entry.path, this);
                    continue;
                }

                MeshRenderer renderer = target.GetComponent<MeshRenderer>();
                if (renderer == null)
                {
                    Debug.LogError("Court trapezoid renderer missing: " + entry.path, this);
                    continue;
                }
                if (renderer.sharedMaterial != null && renderer.sharedMaterial != lineMaterial)
                {
                    Debug.LogError("Court trapezoid renderer material differs from the court material: " + entry.path, this);
                    continue;
                }
                if (renderer.sharedMaterial == null) renderer.sharedMaterial = lineMaterial;

                CourtTrapezoidMesh mesh = target.GetComponent<CourtTrapezoidMesh>();
                if (mesh == null) mesh = target.gameObject.AddComponent<CourtTrapezoidMesh>();
                if (!mesh.IsConfigured)
                {
                    mesh.Configure(entry.nearLeft, entry.nearRight, entry.farRight, entry.farLeft,
                        entry.tint, lineMaterial, entry.sortingOrder);
                }
            }
        }

        private bool HasPreservedTrapezoidConfigForScene()
        {
            string sceneName = gameObject.scene.name;
            return sceneName == "GameplayStage" || sceneName == "TutorialStage1" ||
                   sceneName == "TutorialStage2" || sceneName == "TutorialStage3";
        }

        private void EnsureInitializedRespectingSceneEdits()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                EnsureEditorDefaultAssetsLoaded();
            }
#endif
            TryAutoLinkExternalStageBackground();
            if (preserveSceneTransforms && HasPreservedTrapezoidConfigForScene() && HasExistingCourtLineChildren())
            {
                RehydrateExistingHierarchy();
                return;
            }
            Build();
        }

        private void Awake()
        {
            SyncCourtGeometryWorldOffset();
#if UNITY_EDITOR
            if (!Application.isPlaying && !hasLastEditorCourtPosition && IsSceneCourtAnchorCandidate())
            {
                lastEditorCourtPosition = transform.position;
                hasLastEditorCourtPosition = true;
            }
#endif
            EnsureInitializedRespectingSceneEdits();
        }

        private void OnEnable()
        {
            SyncCourtGeometryWorldOffset();
#if UNITY_EDITOR
            if (!Application.isPlaying && !hasLastEditorCourtPosition && IsSceneCourtAnchorCandidate())
            {
                lastEditorCourtPosition = transform.position;
                hasLastEditorCourtPosition = true;
            }
#endif
            EnsureInitializedRespectingSceneEdits();
        }

        private void Start()
        {
            SyncCourtGeometryWorldOffset();
            EnsureArenaBackgroundOverscan();
        }

        private void Update()
        {
            SyncCourtGeometryWorldOffset();
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                SyncEditModeSceneSiblingsWithCourtMove();
            }
#endif
        }

        private void LateUpdate()
        {
            SyncCourtGeometryWorldOffset();
            if (!Application.isPlaying || netRippleElapsed < 0f) return;
            if (Time.timeScale <= 0.0001f) return;
            AdvanceNetRipple(Time.deltaTime);
        }

        private void OnDisable()
        {
            if (activeOffsetOwner == this)
            {
                activeOffsetOwner = null;
                CourtGeometry.WorldOffset = Vector2.zero;
            }
            if (netRippleElapsed >= 0f || Mathf.Abs(CurrentNetRippleOffsetMeters) > 0.00001f)
            {
                ResetNetRippleToRest();
            }
        }

        public void TriggerNetRipple(float hitWorldY, float directionSign)
        {
            netRippleHitWorldY = hitWorldY;
            netRippleDirectionSign = directionSign < 0f ? -1f : 1f;
            netRippleElapsed = 0f;
            NetRippleTriggerCount++;
            ApplyCentreLineRipple(0f);

            if (cachedSceneNetView == null && !netViewLookupAttempted)
            {
                netViewLookupAttempted = true;
                cachedSceneNetView = FindAnyObjectByType<NetView>(FindObjectsInactive.Include);
            }
            if (cachedSceneNetView != null && cachedSceneNetView.gameObject.scene == gameObject.scene)
            {
                cachedSceneNetView.TriggerNetRipple(hitWorldY, directionSign);
            }
        }

        public void AdvanceNetRipple(float dt)
        {
            if (netRippleElapsed < 0f || dt <= 0f) return;
            netRippleElapsed += dt;
            if (netRippleElapsed >= NetView.NetRippleDurationSeconds)
            {
                ResetNetRippleToRest();
                return;
            }
            ApplyCentreLineRipple(netRippleElapsed);
        }

        public void ResetNetRippleToRest()
        {
            netRippleElapsed = -1f;
            CurrentNetRippleOffsetMeters = 0f;
            if (centreLineRenderer != null && centreLineRenderer.positionCount == centreLineScratchPts.Length)
            {
                for (int i = 0; i < centreLineScratchPts.Length; i++)
                {
                    if (hasCentreLineRestLocalPts)
                    {
                        centreLineScratchPts[i] = centreLineRestLocalPts[i];
                    }
                    else
                    {
                        float t = i / (float)(centreLineScratchPts.Length - 1);
                        centreLineScratchPts[i] = new Vector3(0f, Mathf.Lerp(-cachedBandHalfDepth, cachedBandHalfDepth, t), 0f);
                    }
                }
                centreLineRenderer.SetPositions(centreLineScratchPts);
            }
        }

        private void ApplyCentreLineRipple(float elapsed)
        {
            float u = Mathf.Clamp01(elapsed / NetView.NetRippleDurationSeconds);
            float decay = (1f - u) * (1f - u);
            float harmonic = Mathf.Cos(2f * Mathf.PI * NetView.NetRippleFrequencyHz * elapsed);
            float signedOffset = netRippleDirectionSign * NetView.NetRippleAmplitudeMeters * decay * harmonic;
            CurrentNetRippleOffsetMeters = signedOffset;

            if (centreLineRenderer != null && centreLineRenderer.positionCount == centreLineScratchPts.Length)
            {
                for (int i = 0; i < centreLineScratchPts.Length; i++)
                {
                    float t = i / (float)(centreLineScratchPts.Length - 1);
                    float arch = Mathf.Sin(Mathf.PI * t);
                    Vector3 restPt = hasCentreLineRestLocalPts
                        ? centreLineRestLocalPts[i]
                        : new Vector3(0f, Mathf.Lerp(-cachedBandHalfDepth, cachedBandHalfDepth, t), 0f);
                    centreLineScratchPts[i] = new Vector3(
                        restPt.x + signedOffset * 0.35f * arch,
                        restPt.y,
                        restPt.z);
                }
                centreLineRenderer.SetPositions(centreLineScratchPts);
            }
        }

        private void OnDestroy()
        {
            if (activeOffsetOwner == this)
            {
                activeOffsetOwner = null;
                CourtGeometry.WorldOffset = Vector2.zero;
            }
            if (cachedArenaBackgroundRenderer == arenaBackgroundRenderer)
            {
                cachedArenaBackgroundRenderer = null;
            }
            arenaBackgroundRenderer = null;
            backdropRenderer = null;
            centreLineRenderer = null;
            netRippleElapsed = -1f;
            CurrentNetRippleOffsetMeters = 0f;
            isBuilt = false;
        }

        public void Build()
        {
            if (root == null)
            {
                var existing = transform.Find("Generated");
                root = existing != null ? existing : new GameObject("Generated").transform;
                root.SetParent(transform, false);
            }
            root.gameObject.hideFlags = HideFlags.None;
            arenaBackgroundRenderer = null;
            backdropRenderer = null;
            centreLineRenderer = null;
            hasCentreLineRestLocalPts = false;
            netRippleElapsed = -1f;
            CurrentNetRippleOffsetMeters = 0f;
            isBuilt = false;
            DetachAndDestroyChildrenSafe(root);
            LineGeometry.ClearChildren(root);
            segments.Clear();
            LineRendererCount = 0;

            root.localPosition = Vector3.zero;
            root.localRotation = Quaternion.identity;
            root.localScale = Vector3.one;
            SyncCourtGeometryWorldOffset();

            TryAutoLinkExternalStageBackground();
            Material mat = LineGeometry.ResolveMaterial(lineMaterial);
            float d = CourtGeometry.CourtBandHalfDepth;
            float xRectL = (CourtGeometry.RectX - CourtGeometry.NetX) / CourtGeometry.PixelsPerMeter;
            float xRectR = (CourtGeometry.RectX + CourtGeometry.RectWidth - CourtGeometry.NetX) / CourtGeometry.PixelsPerMeter;
            float yTop = (CourtGeometry.RectY + CourtGeometry.RectHeight - CourtGeometry.FloorY) / CourtGeometry.PixelsPerMeter;
            float xEndL = (CourtGeometry.Left9mX - CourtGeometry.NetX) / CourtGeometry.PixelsPerMeter;
            float xEndR = (CourtGeometry.Right9mX - CourtGeometry.NetX) / CourtGeometry.PixelsPerMeter;
            float x3L = (CourtGeometry.Left3mX - CourtGeometry.NetX) / CourtGeometry.PixelsPerMeter;
            float x3R = (CourtGeometry.Right3mX - CourtGeometry.NetX) / CourtGeometry.PixelsPerMeter;
            float xNet = 0f;

            // Backdrop fallback + Full 5440x2720 Gymnasium Arena Background Sprite (skipped under Court when StageBackground exists in scene!)
            bool hasExternalStageBg = externalStageBackgroundRenderer != null;
            SpriteRenderer backdropSr = hasExternalStageBg
                ? null
                : BuildBackdrop(mat, new Rect(xRectL - 40f, -30f, (xRectR - xRectL) + 80f, yTop + 60f));
            bool hasCustomBackground = BuildArenaBackgroundSprite(mat, xRectL, xRectR, forceCreateNew: !hasExternalStageBg);
            if (backdropSr != null)
            {
                backdropSr.enabled = !hasCustomBackground;
            }
            if (!hasCustomBackground)
            {
                BuildArenaArchitecture(mat, xRectL, xRectR, xEndL, xEndR, xNet, yTop, d);
            }

            // Floor zone highlights + 2.5D Trapezoid court markings matching The Spike Cross
            Color activeFreeZoneColor = hasCustomBackground ? new Color(freeZoneColor.r, freeZoneColor.g, freeZoneColor.b, 0f) : freeZoneColor;
            Color activeCourtColor = hasCustomBackground ? new Color(0.48f, 0.73f, 0.49f, 0.42f) : courtColor;
            Color activeFrontColor = hasCustomBackground ? new Color(0.56f, 0.79f, 0.56f, 0.16f) : frontZoneColor;
            Color activeOutlineColor = hasCustomBackground ? new Color(playAreaOutlineColor.r, playAreaOutlineColor.g, playAreaOutlineColor.b, 0f) : playAreaOutlineColor;
            Color activeLineColor = new Color(0.97f, 0.985f, 0.995f, 1f);

            float taper = Mathf.Clamp(perspectiveTaper, 0.02f, 0.14f);
            float xEndNearL = NearX(xEndL, xNet, taper);
            float xEndNearR = NearX(xEndR, xNet, taper);
            float xEndFarL = FarX(xEndL, xNet, taper);
            float xEndFarR = FarX(xEndR, xNet, taper);
            float x3NearL = NearX(x3L, xNet, taper);
            float x3NearR = NearX(x3R, xNet, taper);
            float x3FarL = FarX(x3L, xNet, taper);
            float x3FarR = FarX(x3R, xNet, taper);

            SpriteRenderer freeZoneSr = LineGeometry.Quad(root, "FreeZoneFloor", mat, activeFreeZoneColor, Rect.MinMaxRect(xRectL, -d, xRectR, d), SortFreeZone);
            if (freeZoneSr != null && activeFreeZoneColor.a <= MinVisibleColorAlpha)
            {
                freeZoneSr.enabled = false;
            }
            BuildTrapezoidFloorQuad(root, "CourtFloor", mat, activeCourtColor, xEndNearL, xEndNearR, xEndFarL, xEndFarR, -d, d, SortCourt);
            BuildTrapezoidFloorQuad(root, "FrontZoneFloor", mat, activeFrontColor, x3NearL, x3NearR, x3FarL, x3FarR, -d, d, SortFrontZone);
            BuildHardwoodFloorDetailing(mat, xEndL, xEndR, x3L, x3R, xNet, d, hasCustomBackground);
            EnsureV3CourtEdgeBevelApron(root, mat);

            float sideW = Mathf.Max(lineWidth, DefaultSidelineWidth);
            float farSideW = Mathf.Max(lineWidth * 0.9f, DefaultFarSidelineWidth);
            float attackW = Mathf.Max(lineWidth * 0.88f, DefaultAttackLineWidth);
            float cornerPadX = sideW * 0.48f;

            // Play-area (BigRect) outline (preserves LineRendererCount == 10 contract)
            AddLine("PlayAreaOutline", activeOutlineColor, 0.02f, SortOutline, true,
                new Vector2(xRectL, 0f), new Vector2(xRectR, 0f), new Vector2(xRectR, yTop), new Vector2(xRectL, yTop));
            AddLine("FreeZoneNearEdge", activeOutlineColor, 0.02f, SortOutline, false, new Vector2(xRectL, -d), new Vector2(xRectR, -d));
            AddLine("FreeZoneFarEdge", activeOutlineColor, 0.02f, SortOutline, false, new Vector2(xRectL, d), new Vector2(xRectR, d));

            // 2.5D Trapezoid Court boundary & zone lines (each centered on its own local midpoint for direct Scene View gizmo manipulation!)
            Transform nearLineTr = AddTrapezoidCourtLine("NearSideLine", activeLineColor, sideW, SortLines,
                new Vector2(xEndNearL - cornerPadX, -d), new Vector2(xEndNearR + cornerPadX, -d),
                new Vector2(xEndL, -d), new Vector2(xEndR, -d));
            Transform farLineTr = AddTrapezoidCourtLine("FarSideLine", activeLineColor, farSideW, SortLines,
                new Vector2(xEndFarL - cornerPadX * 0.9f, d), new Vector2(xEndFarR + cornerPadX * 0.9f, d),
                new Vector2(xEndL, d), new Vector2(xEndR, d));
            Transform leftEndTr = AddTrapezoidCourtLine("LeftEndLine", activeLineColor, sideW, SortLines,
                new Vector2(xEndNearL, -d), new Vector2(xEndFarL, d),
                new Vector2(xEndL, -d), new Vector2(xEndL, d));
            Transform rightEndTr = AddTrapezoidCourtLine("RightEndLine", activeLineColor, sideW, SortLines,
                new Vector2(xEndNearR, -d), new Vector2(xEndFarR, d),
                new Vector2(xEndR, -d), new Vector2(xEndR, d));
            // Attack (3 m) lines (angled in 2.5D trapezoid) and vertical centre line under the net
            Transform leftAtkTr = AddTrapezoidCourtLine("LeftAttackLine", activeLineColor, attackW, SortLines,
                new Vector2(x3NearL, -d), new Vector2(x3FarL, d),
                new Vector2(x3L, -d), new Vector2(x3L, d));
            Transform rightAtkTr = AddTrapezoidCourtLine("RightAttackLine", activeLineColor, attackW, SortLines,
                new Vector2(x3NearR, -d), new Vector2(x3FarR, d),
                new Vector2(x3R, -d), new Vector2(x3R, d));
            cachedNetRestX = xNet;
            cachedBandHalfDepth = d;
            Transform centreTr = AddTrapezoidCourtLine("CentreLine", activeLineColor, attackW, SortLines,
                new Vector2(xNet, -d), new Vector2(xNet, d),
                new Vector2(xNet, -d), new Vector2(xNet, d));

            BuildChampionshipCourtMarkings(
                mat,
                nearLineTr,
                farLineTr,
                leftEndTr,
                rightEndTr,
                leftAtkTr,
                rightAtkTr,
                centreTr,
                xEndNearL,
                xEndNearR,
                xEndFarL,
                xEndFarR,
                x3NearL,
                x3NearR,
                x3FarL,
                x3FarR,
                xNet,
                d);

            if (centreTr != null)
            {
                centreLineRenderer = centreTr.GetComponent<LineRenderer>();
                if (centreLineRenderer != null)
                {
                    float midX = centreTr.localPosition.x;
                    float midY = centreTr.localPosition.y;
                    centreLineRenderer.positionCount = centreLineScratchPts.Length;
                    for (int i = 0; i < centreLineScratchPts.Length; i++)
                    {
                        float t = i / (float)(centreLineScratchPts.Length - 1);
                        Vector3 localPt = new Vector3(xNet - midX, Mathf.Lerp(-d, d, t) - midY, 0f);
                        centreLineScratchPts[i] = localPt;
                        centreLineRestLocalPts[i] = localPt;
                    }
                    hasCentreLineRestLocalPts = true;
                    centreLineRenderer.SetPositions(centreLineScratchPts);
                }
            }

            isBuilt = true;
        }

        private static void DetachAndDestroyChildrenSafe(Transform parent)
        {
            if (parent == null)
            {
                return;
            }

            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform child = parent.GetChild(i);
                if (child == null)
                {
                    continue;
                }

                GameObject childGo = child.gameObject;
                // Detach and deactivate synchronously before Destroy so Play-Mode deferred end-of-frame
                // destruction can never leave a condemned child discoverable via parent.Find(...).
                childGo.name = "_DestroyedGeneratedChild";
                childGo.SetActive(false);
                child.SetParent(null, false);
                if (Application.isPlaying)
                {
                    Destroy(childGo);
                }
                else
                {
                    DestroyImmediate(childGo);
                }
            }
        }

        private static float NearX(float x, float xNet, float taper) => xNet + (x - xNet) * (1f + taper);
        private static float FarX(float x, float xNet, float taper) => xNet + (x - xNet) * (1f - taper);

        public static Rect EnsureSceneArenaBackgroundOverscan(ref CourtLineRenderer cachedRenderer, ref bool lookupAttempted)
        {
            if (cachedRenderer == null && !lookupAttempted)
            {
                lookupAttempted = true;
                cachedRenderer = FindAnyObjectByType<CourtLineRenderer>(FindObjectsInactive.Include);
            }

            if (cachedRenderer != null)
            {
                cachedRenderer.EnsureArenaBackgroundOverscan();
            }

            return cachedArenaBackgroundWorldBounds;
        }

        public void EnsureArenaBackgroundOverscan()
        {
            TryAutoLinkExternalStageBackground();
            if (preserveSceneTransforms && HasPreservedTrapezoidConfigForScene() && HasExistingCourtLineChildren())
            {
                RehydrateExistingHierarchy();
                return;
            }

            float xRectL = (CourtGeometry.RectX - CourtGeometry.NetX) / CourtGeometry.PixelsPerMeter;
            float xRectR = (CourtGeometry.RectX + CourtGeometry.RectWidth - CourtGeometry.NetX) / CourtGeometry.PixelsPerMeter;

            if (!Application.isPlaying)
            {
                UpdateCachedArenaBackgroundBounds(xRectL, xRectR);
                if (root == null)
                {
                    root = transform.Find("Generated");
                }
                if (root != null)
                {
                    Material editMat = LineGeometry.ResolveMaterial(lineMaterial);
                    bool hasEditBg = BuildArenaBackgroundSprite(editMat, xRectL, xRectR, forceCreateNew: false);
                    SyncBackdropEnabledForCustomBackground(hasEditBg);
                }
                return;
            }

            if (!isBuilt || root == null || Mathf.Abs(cachedBandHalfDepth - CourtGeometry.CourtBandHalfDepth) > 0.001f)
            {
                Build();
                return;
            }

            Material mat = LineGeometry.ResolveMaterial(lineMaterial);
            bool hasRuntimeBg = BuildArenaBackgroundSprite(mat, xRectL, xRectR, forceCreateNew: false);
            SyncBackdropEnabledForCustomBackground(hasRuntimeBg);
        }

        private void SyncBackdropEnabledForCustomBackground(bool hasCustomBackground)
        {
            if (backdropRenderer == null && root != null)
            {
                Transform backdropTr = root.Find("Backdrop");
                if (backdropTr != null)
                {
                    backdropRenderer = backdropTr.GetComponent<SpriteRenderer>();
                }
            }
            if (backdropRenderer != null)
            {
                backdropRenderer.enabled = !hasCustomBackground;
            }
        }

        private static void UpdateCachedArenaBackgroundBounds(float xRectL, float xRectR)
        {
            float targetWidth = Mathf.Max(BackgroundTargetWidthWorld, xRectR - xRectL);
            float targetHeight = BackgroundTargetHeightWorld;
            float centerX = (xRectL + xRectR) * 0.5f;
            float centerY = BackgroundBottomWorldY + targetHeight * 0.5f;
            cachedArenaBackgroundWorldBounds = new Rect(
                centerX - targetWidth * 0.5f,
                centerY - targetHeight * 0.5f,
                targetWidth,
                targetHeight);
        }

        private static Material ResolveUnlitSpriteMaterial(Material resolvedLineMat)
        {
            if (cachedSpriteMaterial == null || cachedSpriteMaterial.shader == null)
            {
                // Active URP pipeline uses Renderer2D (Universal2D pass): prefer URP 2D Sprite-Unlit-Default first
                // (never Built-in "Sprites/Default" first, which lacks Universal2D pass and renders 0 pixels in Renderer2D).
                Shader urp2dUnlit = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (urp2dUnlit != null)
                {
                    cachedSpriteMaterial = new Material(urp2dUnlit)
                    {
                        name = "ArenaSpriteUnlit2DMaterial",
                        color = Color.white,
                        hideFlags = HideFlags.DontSave
                    };
                }
                else if (resolvedLineMat != null && resolvedLineMat.shader != null)
                {
                    cachedSpriteMaterial = new Material(resolvedLineMat)
                    {
                        name = "ArenaSpriteLineCloneMaterial",
                        hideFlags = HideFlags.DontSave
                    };
                    if (cachedSpriteMaterial.HasProperty("_Color"))
                    {
                        cachedSpriteMaterial.SetColor("_Color", Color.white);
                    }
                }
            }
            return cachedSpriteMaterial;
        }

        private bool BuildArenaBackgroundSprite(Material resolvedLineMat, float xRectL, float xRectR, bool forceCreateNew)
        {
            float targetWidth = Mathf.Max(BackgroundTargetWidthWorld, xRectR - xRectL);
            float targetHeight = BackgroundTargetHeightWorld;
            float centerX = (xRectL + xRectR) * 0.5f;
            float centerY = BackgroundBottomWorldY + targetHeight * 0.5f;
            cachedArenaBackgroundWorldBounds = new Rect(
                centerX - targetWidth * 0.5f,
                centerY - targetHeight * 0.5f,
                targetWidth,
                targetHeight);

            if (externalStageBackgroundRenderer != null)
            {
                if (root != null)
                {
                    Transform duplicateGeneratedBg = root.Find("ArenaBackground");
                    if (duplicateGeneratedBg != null && duplicateGeneratedBg != externalStageBackgroundRenderer.transform)
                    {
                        if (Application.isPlaying)
                        {
                            Destroy(duplicateGeneratedBg.gameObject);
                        }
                        else
                        {
                            DestroyImmediate(duplicateGeneratedBg.gameObject);
                        }
                    }
                }

                if (externalStageBackgroundRenderer.sprite == null)
                {
                    externalStageBackgroundRenderer.sprite = ResolveArenaBackgroundSprite();
                }
                if (externalStageBackgroundRenderer.sprite == null)
                {
                    return false;
                }

                GameObject extGo = externalStageBackgroundRenderer.gameObject;
                if (!extGo.activeSelf)
                {
                    extGo.SetActive(true);
                }

                externalStageBackgroundRenderer.enabled = true;
                externalStageBackgroundRenderer.drawMode = SpriteDrawMode.Simple;
                externalStageBackgroundRenderer.maskInteraction = SpriteMaskInteraction.None;

                Material currentMat = externalStageBackgroundRenderer.sharedMaterial;
                if (currentMat == null ||
                    currentMat.shader == null ||
                    currentMat.shader.name == "Sprites/Default")
                {
                    Material urpSpriteMat = ResolveUnlitSpriteMaterial(resolvedLineMat);
                    if (urpSpriteMat != null)
                    {
                        externalStageBackgroundRenderer.sharedMaterial = urpSpriteMat;
                    }
                }

                if (externalStageBackgroundRenderer.color.a <= MinVisibleColorAlpha)
                {
                    externalStageBackgroundRenderer.color = Color.white;
                }
                if (externalStageBackgroundRenderer.sortingOrder > SortFreeZone - 1)
                {
                    externalStageBackgroundRenderer.sortingOrder = SortFreeZone - 10;
                }
                if (autoFitExternalBackgroundToArena)
                {
                    FitBackgroundRendererToArenaBounds(externalStageBackgroundRenderer);
                }

                arenaBackgroundRenderer = externalStageBackgroundRenderer;
                cachedArenaBackgroundRenderer = externalStageBackgroundRenderer;
                return true;
            }

            Sprite bgSprite = ResolveArenaBackgroundSprite();
            if (bgSprite == null && arenaBackgroundRenderer != null && arenaBackgroundRenderer.sprite != null)
            {
                bgSprite = arenaBackgroundRenderer.sprite;
            }
            if (bgSprite == null)
            {
                return false;
            }

            GameObject go = null;
            SpriteRenderer sr = null;
            if (!forceCreateNew)
            {
                if (arenaBackgroundRenderer != null && arenaBackgroundRenderer.gameObject != null)
                {
                    sr = arenaBackgroundRenderer;
                    go = sr.gameObject;
                }
                else if (root != null)
                {
                    Transform existingBg = root.Find("ArenaBackground");
                    if (existingBg != null && existingBg.gameObject.activeSelf)
                    {
                        go = existingBg.gameObject;
                        sr = go.GetComponent<SpriteRenderer>();
                    }
                }
            }

            if (go == null)
            {
                go = new GameObject("ArenaBackground");
                go.transform.SetParent(root, false);
            }
            else if (root != null && go.transform.parent != root)
            {
                go.transform.SetParent(root, false);
            }

            go.layer = gameObject.layer;
            if (!go.activeSelf)
            {
                go.SetActive(true);
            }

            go.transform.localPosition = new Vector3(centerX, centerY, 0f);
            go.transform.localRotation = Quaternion.identity;

            Vector2 spriteSize = bgSprite.bounds.size;
            float scaleX = spriteSize.x > 0.001f ? targetWidth / spriteSize.x : 1f;
            float scaleY = spriteSize.y > 0.001f ? targetHeight / spriteSize.y : 1f;
            go.transform.localScale = new Vector3(scaleX, scaleY, 1f);

            if (sr == null)
            {
                sr = go.GetComponent<SpriteRenderer>();
                if (sr == null)
                {
                    sr = go.AddComponent<SpriteRenderer>();
                }
            }
            sr.enabled = true;
            sr.drawMode = SpriteDrawMode.Simple;
            sr.maskInteraction = SpriteMaskInteraction.None;
            sr.sprite = bgSprite;
            sr.color = Color.white;
            Material spriteMat = ResolveUnlitSpriteMaterial(resolvedLineMat);
            if (spriteMat != null)
            {
                sr.sharedMaterial = spriteMat;
            }
            sr.sortingLayerID = 0;
            sr.sortingOrder = SortFreeZone - 10;
            arenaBackgroundRenderer = sr;
            cachedArenaBackgroundRenderer = sr;
            return true;
        }

        private Sprite ResolveArenaBackgroundSprite()
        {
            if (arenaBackgroundSprite != null &&
                arenaBackgroundSprite.texture != null &&
                arenaBackgroundSprite.name.IndexOf("volleyball-full-court-no-lines", System.StringComparison.OrdinalIgnoreCase) < 0)
            {
                return arenaBackgroundSprite;
            }
            if (cachedArenaBackgroundSprite != null && cachedArenaBackgroundSprite.texture != null)
            {
                return cachedArenaBackgroundSprite;
            }
            cachedArenaBackgroundSprite = null;

            Sprite loadedSprite = Resources.Load<Sprite>(BackgroundResourcePath);
            if (loadedSprite != null)
            {
                cachedArenaBackgroundSprite = loadedSprite;
                return cachedArenaBackgroundSprite;
            }

            Texture2D loadedTex = Resources.Load<Texture2D>(BackgroundResourcePath);
#if UNITY_EDITOR
            if (loadedSprite == null)
            {
                loadedSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundAssetPath);
                if (loadedSprite != null)
                {
                    cachedArenaBackgroundSprite = loadedSprite;
                    return cachedArenaBackgroundSprite;
                }
            }
            if (loadedTex == null)
            {
                loadedTex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(BackgroundAssetPath);
            }
#endif
            if (loadedTex == null)
            {
                string streamingDiskPath = System.IO.Path.Combine(Application.streamingAssetsPath, "Background/volleyball-full-court-no-lines-5440x2720.png");
                string dataDiskPath = System.IO.Path.Combine(Application.dataPath, "Art/Background/volleyball-full-court-no-lines-5440x2720.png");
                string fullDiskPath = System.IO.File.Exists(streamingDiskPath) ? streamingDiskPath : dataDiskPath;
                if (System.IO.File.Exists(fullDiskPath))
                {
                    byte[] pngBytes = System.IO.File.ReadAllBytes(fullDiskPath);
                    var rawTex = new Texture2D(2, 2, TextureFormat.RGBA32, false)
                    {
                        name = "volleyball-full-court-no-lines-5440x2720",
                        hideFlags = HideFlags.DontUnloadUnusedAsset,
                        wrapMode = TextureWrapMode.Clamp,
                        filterMode = FilterMode.Bilinear
                    };
                    if (ImageConversion.LoadImage(rawTex, pngBytes, false))
                    {
                        loadedTex = rawTex;
                    }
                }
            }

            if (loadedTex != null)
            {
                cachedArenaBackgroundSprite = Sprite.Create(
                    loadedTex,
                    new Rect(0f, 0f, loadedTex.width, loadedTex.height),
                    new Vector2(0.5f, 0.5f),
                    BackgroundPixelsPerUnit);
                cachedArenaBackgroundSprite.name = "volleyball-full-court-no-lines-5440x2720_Sprite";
                cachedArenaBackgroundSprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
            }

            return cachedArenaBackgroundSprite;
        }

        private void BuildTrapezoidFloorQuad(
            Transform parent,
            string name,
            Material mat,
            Color color,
            float xNearL,
            float xNearR,
            float xFarL,
            float xFarR,
            float yNear,
            float yFar,
            int sortingOrder)
        {
            Transform targetParent = parent != null ? parent : root;
            var go = new GameObject(name);
            go.hideFlags = HideFlags.None;
            go.transform.SetParent(targetParent, false);

            Vector2 originOffset;
            if (targetParent != root)
            {
                Vector3 parentLocal = targetParent.localPosition;
                originOffset = new Vector2(parentLocal.x, parentLocal.y);
                go.transform.localPosition = Vector3.zero;
            }
            else
            {
                float midX = 0.25f * (xNearL + xNearR + xFarL + xFarR);
                float midY = 0.5f * (yNear + yFar);
                originOffset = new Vector2(midX, midY);
                go.transform.localPosition = new Vector3(midX, midY, 0f);
            }
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            var trap = go.AddComponent<CourtTrapezoidMesh>();
            trap.Configure(
                new Vector2(xNearL - originOffset.x, yNear - originOffset.y),
                new Vector2(xNearR - originOffset.x, yNear - originOffset.y),
                new Vector2(xFarR - originOffset.x, yFar - originOffset.y),
                new Vector2(xFarL - originOffset.x, yFar - originOffset.y),
                color,
                mat,
                sortingOrder);
        }

        private void BuildChampionshipCourtMarkings(
            Material mat,
            Transform nearLineTr,
            Transform farLineTr,
            Transform leftEndTr,
            Transform rightEndTr,
            Transform leftAtkTr,
            Transform rightAtkTr,
            Transform centreTr,
            float xEndNearL,
            float xEndNearR,
            float xEndFarL,
            float xEndFarR,
            float x3NearL,
            float x3NearR,
            float x3FarL,
            float x3FarR,
            float xNet,
            float d)
        {
            Color lineShadow = new Color(0.12f, 0.16f, 0.10f, 0.28f);
            float pad = 0.11f;

            // Subtle crisp underlay parented directly under each court line so moving/rotating/scaling a line in Scene View moves its shadow too!
            BuildTrapezoidFloorQuad(nearLineTr, "Shadow", mat, lineShadow,
                xEndNearL - pad, xEndNearR + pad, xEndNearL - pad, xEndNearR + pad, -d - pad, -d + pad, SortLines - 2);
            BuildTrapezoidFloorQuad(farLineTr, "Shadow", mat, lineShadow,
                xEndFarL - pad, xEndFarR + pad, xEndFarL - pad, xEndFarR + pad, d - pad, d + pad, SortLines - 2);
            BuildTrapezoidFloorQuad(leftEndTr, "Shadow", mat, lineShadow,
                xEndNearL - pad, xEndNearL + pad, xEndFarL - pad, xEndFarL + pad, -d - pad, d + pad, SortLines - 2);
            BuildTrapezoidFloorQuad(rightEndTr, "Shadow", mat, lineShadow,
                xEndNearR - pad, xEndNearR + pad, xEndFarR - pad, xEndFarR + pad, -d - pad, d + pad, SortLines - 2);
            BuildTrapezoidFloorQuad(leftAtkTr, "Shadow", mat, lineShadow,
                x3NearL - pad * 0.85f, x3NearL + pad * 0.85f, x3FarL - pad * 0.85f, x3FarL + pad * 0.85f, -d, d, SortLines - 2);
            BuildTrapezoidFloorQuad(rightAtkTr, "Shadow", mat, lineShadow,
                x3NearR - pad * 0.85f, x3NearR + pad * 0.85f, x3FarR - pad * 0.85f, x3FarR + pad * 0.85f, -d, d, SortLines - 2);
            BuildTrapezoidFloorQuad(centreTr, "Shadow", mat, lineShadow,
                xNet - pad * 0.85f, xNet + pad * 0.85f, xNet - pad * 0.85f, xNet + pad * 0.85f, -d, d, SortLines - 2);

            // Subtle court-plane net contact shadow strictly within [-d..+d] (never floating on the stadium wall above FarSideLine!)
            LineGeometry.Quad(root, "V3_CourtNetPlaneShadow", mat, new Color(0.08f, 0.05f, 0.02f, 0.17f),
                Rect.MinMaxRect(xNet - 0.14f, -d + 0.04f, xNet + 0.14f, d - 0.04f), SortFrontZone + 2);
        }

        private void BuildHardwoodFloorDetailing(Material mat, float xEndL, float xEndR, float x3L, float x3R, float xNet, float d, bool hasCustomBackground)
        {
            if (!hasCustomBackground)
            {
                Color plankLight = new Color(1f, 0.88f, 0.68f, 0.10f);
                Color plankDark = new Color(0.28f, 0.14f, 0.05f, 0.10f);
                int plankCount = 12;
                float bandH = (2f * d) / plankCount;
                for (int i = 0; i < plankCount; i++)
                {
                    float y0 = -d + i * bandH;
                    float y1 = y0 + bandH * 0.82f;
                    Color c = (i % 2 == 0) ? plankLight : plankDark;
                    LineGeometry.Quad(root, "FloorPlank_" + i, mat, c, Rect.MinMaxRect(xEndL, y0, xEndR, y1), SortFrontZone + 1);
                }
            }

            Color floorGloss = new Color(1f, 0.96f, 0.85f, hasCustomBackground ? 0.05f : 0.08f);
            // Stadium overhead light reflection sheen on the hardwood court
            LineGeometry.Quad(root, "FloorCenterSheen", mat, floorGloss,
                Rect.MinMaxRect(x3L - 1.2f, -d * 0.55f, x3R + 1.2f, d * 0.55f), SortFrontZone + 2);
            LineGeometry.Quad(root, "FloorNetShadow", mat, new Color(0.04f, 0.06f, 0.10f, 0.24f),
                Rect.MinMaxRect(xNet - 0.18f, -d, xNet + 0.18f, d), SortFrontZone + 3);
        }

        private void BuildArenaArchitecture(Material mat, float xRectL, float xRectR, float xEndL, float xEndR, float xNet, float yTop, float d)
        {
            Color deepStone = new Color(0.08f, 0.11f, 0.19f, 1f);
            Color midStone = new Color(0.12f, 0.16f, 0.26f, 1f);
            Color pillarStone = new Color(0.17f, 0.22f, 0.34f, 1f);
            Color trussSteel = new Color(0.14f, 0.19f, 0.29f, 1f);
            Color torchGlow = new Color(0.98f, 0.68f, 0.28f, 0.18f);
            Color spotlightCore = new Color(1.00f, 0.97f, 0.86f, 0.95f);
            Color spotlightBeam = new Color(0.76f, 0.90f, 1.00f, 0.055f);
            Color leftBanner = new Color(0.14f, 0.54f, 0.90f, 0.90f);
            Color rightBanner = new Color(0.86f, 0.22f, 0.20f, 0.90f);
            Color bannerTrim = new Color(0.98f, 0.78f, 0.30f, 0.94f);
            Color underFloor = new Color(0.06f, 0.08f, 0.14f, 1f);
            Color bleacherStep = new Color(0.10f, 0.14f, 0.23f, 0.96f);
            Color crowdSilhouette = new Color(0.05f, 0.07f, 0.13f, 0.92f);

            // Sub-floor foundation below the court band + apron trim
            LineGeometry.Quad(root, "SubFloorFoundation", mat, underFloor, Rect.MinMaxRect(xRectL - 10f, -12f, xRectR + 10f, -d), SortFreeZone - 5);
            LineGeometry.Quad(root, "SubFloorApronTrim", mat, new Color(0.22f, 0.34f, 0.50f, 0.55f), Rect.MinMaxRect(xRectL, -d - 0.14f, xRectR, -d), SortFreeZone - 2);

            // Distant stadium upper bowl & lower gallery
            float wallTop = yTop * 0.64f;
            LineGeometry.Quad(root, "ArenaFarWall", mat, deepStone, Rect.MinMaxRect(xRectL - 6f, d, xRectR + 6f, wallTop), SortBackground + 15);
            LineGeometry.Quad(root, "ArenaLowerGallery", mat, midStone, Rect.MinMaxRect(xRectL - 4f, d, xRectR + 4f, yTop * 0.36f), SortBackground + 25);

            // Tiered spectator bleachers & crowd silhouettes along the lower gallery
            int tierCount = 4;
            float tierBaseY = d + 0.25f;
            float tierStepH = (yTop * 0.32f - tierBaseY) / tierCount;
            for (int t = 0; t < tierCount; t++)
            {
                float ty0 = tierBaseY + t * tierStepH;
                float ty1 = ty0 + tierStepH * 0.65f;
                LineGeometry.Quad(root, "BleacherTier_" + t, mat, bleacherStep,
                    Rect.MinMaxRect(xEndL - 3.0f, ty0, xEndR + 3.0f, ty1), SortBackground + 27);
            }

            int spectatorCount = 36;
            for (int s = 0; s < spectatorCount; s++)
            {
                float st = s / (float)(spectatorCount - 1);
                float sx = Mathf.Lerp(xEndL - 2.6f, xEndR + 2.6f, st);
                int row = s % tierCount;
                float sy = tierBaseY + row * tierStepH + tierStepH * 0.35f;
                float headH = 0.28f + (s % 3) * 0.05f;
                LineGeometry.Quad(root, "Spectator_" + s, mat, crowdSilhouette,
                    Rect.MinMaxRect(sx - 0.14f, sy, sx + 0.14f, sy + headH), SortBackground + 28);
            }

            // Warm horizon court-side LED / torchlight glow above the court floor
            LineGeometry.Quad(root, "ArenaHorizonGlow", mat, torchGlow, Rect.MinMaxRect(xEndL - 2.5f, d, xEndR + 2.5f, d + 1.45f), SortBackground + 30);
            LineGeometry.Quad(root, "CourtsideAdBoard", mat, new Color(0.11f, 0.18f, 0.30f, 0.95f),
                Rect.MinMaxRect(xEndL - 1.5f, d, xEndR + 1.5f, d + 0.42f), SortBackground + 31);
            LineGeometry.Quad(root, "CourtsideAdBoardTrim", mat, bannerTrim,
                Rect.MinMaxRect(xEndL - 1.5f, d + 0.40f, xEndR + 1.5f, d + 0.45f), SortBackground + 32);

            // Stadium colonnade pillars & battlements
            int pillarCount = 9;
            for (int i = 0; i < pillarCount; i++)
            {
                float t = i / (float)(pillarCount - 1);
                float px = Mathf.Lerp(xEndL - 3.2f, xEndR + 3.2f, t);
                LineGeometry.Quad(root, "ArenaPillar_" + i, mat, pillarStone,
                    Rect.MinMaxRect(px - 0.28f, d, px + 0.28f, wallTop + 0.45f), SortBackground + 35);

                if (i < pillarCount - 1)
                {
                    float mx = (px + Mathf.Lerp(xEndL - 3.2f, xEndR + 3.2f, (i + 1) / (float)(pillarCount - 1))) * 0.5f;
                    LineGeometry.Quad(root, "Battlement_" + i, mat, deepStone,
                        Rect.MinMaxRect(mx - 0.45f, wallTop, mx + 0.45f, wallTop + 0.32f), SortBackground + 20);
                }
            }

            // Overhead stadium roof catwalk truss & volumetric spotlight rigs
            float roofY = yTop * 0.88f;
            LineGeometry.Quad(root, "StadiumRoofTruss", mat, trussSteel,
                Rect.MinMaxRect(xRectL - 4f, roofY - 0.22f, xRectR + 4f, roofY + 0.22f), SortBackground + 38);

            int lightCount = 6;
            for (int l = 0; l < lightCount; l++)
            {
                float lt = l / (float)(lightCount - 1);
                float lx = Mathf.Lerp(xEndL - 1.2f, xEndR + 1.2f, lt);
                // Volumetric light cone reaching down toward the court
                LineGeometry.Quad(root, "SpotlightBeamOuter_" + l, mat, spotlightBeam,
                    Rect.MinMaxRect(lx - 1.35f, d, lx + 1.35f, roofY - 0.22f), SortBackground + 36);
                LineGeometry.Quad(root, "SpotlightBeamInner_" + l, mat, spotlightBeam,
                    Rect.MinMaxRect(lx - 0.65f, d, lx + 0.65f, roofY - 0.22f), SortBackground + 37);
                // Lamp housing & bright LED core
                LineGeometry.Quad(root, "SpotlightHousing_" + l, mat, trussSteel,
                    Rect.MinMaxRect(lx - 0.48f, roofY - 0.38f, lx + 0.48f, roofY - 0.16f), SortBackground + 39);
                LineGeometry.Quad(root, "SpotlightLamp_" + l, mat, spotlightCore,
                    Rect.MinMaxRect(lx - 0.36f, roofY - 0.42f, lx + 0.36f, roofY - 0.34f), SortBackground + 40);
            }

            // Team heraldic banners flanking the centre net line
            float bannerTop = wallTop - 0.20f;
            float bannerBottom = yTop * 0.20f;
            float leftBx = Mathf.Lerp(xEndL, xNet, 0.52f);
            float rightBx = Mathf.Lerp(xNet, xEndR, 0.48f);
            LineGeometry.Quad(root, "LeftTeamBannerTrim", mat, bannerTrim, Rect.MinMaxRect(leftBx - 0.48f, bannerBottom - 0.06f, leftBx + 0.48f, bannerTop + 0.06f), SortBackground + 42);
            LineGeometry.Quad(root, "LeftTeamBanner", mat, leftBanner, Rect.MinMaxRect(leftBx - 0.40f, bannerBottom, leftBx + 0.40f, bannerTop), SortBackground + 45);
            LineGeometry.Quad(root, "RightTeamBannerTrim", mat, bannerTrim, Rect.MinMaxRect(rightBx - 0.48f, bannerBottom - 0.06f, rightBx + 0.48f, bannerTop + 0.06f), SortBackground + 42);
            LineGeometry.Quad(root, "RightTeamBanner", mat, rightBanner, Rect.MinMaxRect(rightBx - 0.40f, bannerBottom, rightBx + 0.40f, bannerTop), SortBackground + 45);
        }

        private Transform AddTrapezoidCourtLine(
            string name,
            Color color,
            float width,
            int order,
            Vector2 visualA,
            Vector2 visualB,
            Vector2 canonicalA,
            Vector2 canonicalB)
        {
            Vector2 mid = (visualA + visualB) * 0.5f;
            var p3 = new[]
            {
                new Vector3(visualA.x - mid.x, visualA.y - mid.y, 0f),
                new Vector3(visualB.x - mid.x, visualB.y - mid.y, 0f)
            };
            var lr = LineGeometry.Line(root, name, LineGeometry.ResolveMaterial(lineMaterial), color, width, order, false, p3);
            if (lr != null)
            {
                lr.gameObject.hideFlags = HideFlags.None;
                lr.transform.localPosition = new Vector3(mid.x, mid.y, 0f);
                lr.transform.localRotation = Quaternion.identity;
                lr.transform.localScale = Vector3.one;
                lr.useWorldSpace = false;
                if (color.a <= MinVisibleColorAlpha)
                {
                    lr.enabled = false;
                }
            }
            LineRendererCount++;
            segments.Add(new Segment { name = name, a = canonicalA, b = canonicalB });
            return lr != null ? lr.transform : null;
        }

        private void AddLine(string name, Color color, float width, int order, bool loop, params Vector2[] pts)
        {
            Vector2 min = pts.Length > 0 ? pts[0] : Vector2.zero;
            Vector2 max = min;
            for (int i = 1; i < pts.Length; i++)
            {
                min = Vector2.Min(min, pts[i]);
                max = Vector2.Max(max, pts[i]);
            }
            Vector2 mid = (min + max) * 0.5f;

            var p3 = new Vector3[pts.Length];
            for (int i = 0; i < pts.Length; i++)
            {
                p3[i] = new Vector3(pts[i].x - mid.x, pts[i].y - mid.y, 0f);
            }
            var lr = LineGeometry.Line(root, name, LineGeometry.ResolveMaterial(lineMaterial), color, width, order, loop, p3);
            if (lr != null)
            {
                lr.gameObject.hideFlags = HideFlags.None;
                lr.transform.localPosition = new Vector3(mid.x, mid.y, 0f);
                lr.transform.localRotation = Quaternion.identity;
                lr.transform.localScale = Vector3.one;
                lr.useWorldSpace = false;
                if (color.a <= MinVisibleColorAlpha)
                {
                    lr.enabled = false;
                }
            }
            LineRendererCount++;
            for (int i = 0; i + 1 < pts.Length; i++) segments.Add(new Segment { name = name, a = pts[i], b = pts[i + 1] });
            if (loop && pts.Length > 2) segments.Add(new Segment { name = name, a = pts[pts.Length - 1], b = pts[0] });
        }

        private SpriteRenderer BuildBackdrop(Material mat, Rect area)
        {
            const int h = 64;
            Color darkTop = skyTop.b > skyTop.r + 0.04f ? new Color(0.09f, 0.08f, 0.07f, 1f) : skyTop;
            Color darkBottom = skyBottom.b > skyBottom.r + 0.04f ? new Color(0.22f, 0.14f, 0.08f, 1f) : skyBottom;
            Color horizonWarm = new Color(0.16f, 0.12f, 0.10f, 1f);
            var tex = new Texture2D(1, h, TextureFormat.RGBA32, false) { name = "SkyGradient", hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < h; y++)
            {
                float t = y / (float)(h - 1);
                Color c = t < 0.35f
                    ? Color.Lerp(darkBottom, horizonWarm, Mathf.SmoothStep(0f, 1f, t / 0.35f))
                    : Color.Lerp(horizonWarm, darkTop, Mathf.SmoothStep(0f, 1f, (t - 0.35f) / 0.65f));
                tex.SetPixel(0, y, c);
            }
            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, 1, h), new Vector2(0.5f, 0.5f), 1f);
            sprite.hideFlags = HideFlags.DontSave;
            var go = new GameObject("Backdrop");
            go.layer = gameObject.layer;
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(area.center.x, area.center.y, 0f);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = new Vector3(area.width, area.height / h, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.drawMode = SpriteDrawMode.Simple;
            sr.maskInteraction = SpriteMaskInteraction.None;
            sr.sprite = sprite;
            sr.color = Color.white;
            Material spriteMat = ResolveUnlitSpriteMaterial(mat);
            if (spriteMat != null)
            {
                sr.sharedMaterial = spriteMat;
            }
            sr.sortingLayerID = 0;
            sr.sortingOrder = SortBackground;
            backdropRenderer = sr;
            return sr;
        }
    }
}

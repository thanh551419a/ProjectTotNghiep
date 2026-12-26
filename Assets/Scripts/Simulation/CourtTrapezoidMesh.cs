using UnityEngine;

namespace Simulation
{
    public sealed class CourtTrapezoidMesh : MonoBehaviour
    {
        private const int SubdivU = 24;
        private const int SubdivV = 12;
        private const string V3HardwoodResourcePath = "V3/Court/v3_championship_hardwood_court";

        private static Texture2D sCachedV3HardwoodTex;
        private static bool sProbedV3HardwoodTex;
        private static readonly int MainTexPropId = Shader.PropertyToID("_MainTex");
        private static readonly int BaseMapPropId = Shader.PropertyToID("_BaseMap");

        private Vector2 localNearLeft;
        private Vector2 localNearRight;
        private Vector2 localFarRight;
        private Vector2 localFarLeft;
        private Color vertexTint = Color.white;
        private Material fallbackMaterial;
        private int sortingOrder = CourtLineRenderer.SortCourt;

        private Mesh runtimeMesh;
        private MaterialPropertyBlock propBlock;
        private bool isConfigured;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticCourtTextureCache()
        {
            sCachedV3HardwoodTex = null;
            sProbedV3HardwoodTex = false;
        }

        private static Texture2D ResolveV3HardwoodTexture()
        {
            if (sCachedV3HardwoodTex != null) return sCachedV3HardwoodTex;
            if (!sProbedV3HardwoodTex || !Application.isPlaying)
            {
                sProbedV3HardwoodTex = true;
                sCachedV3HardwoodTex = Resources.Load<Texture2D>(V3HardwoodResourcePath);
                if (sCachedV3HardwoodTex == null)
                {
                    Sprite sp = Resources.Load<Sprite>(V3HardwoodResourcePath);
                    if (sp != null) sCachedV3HardwoodTex = sp.texture;
                }
            }
            return sCachedV3HardwoodTex;
        }

        public bool IsConfigured => isConfigured;

        public Color VertexTint
        {
            get => vertexTint;
            set
            {
                vertexTint = value;
                RebuildMesh();
            }
        }

        public void Configure(
            Vector2 nearLeft,
            Vector2 nearRight,
            Vector2 farRight,
            Vector2 farLeft,
            Color color,
            Material mat,
            int order)
        {
            localNearLeft = nearLeft;
            localNearRight = nearRight;
            localFarRight = farRight;
            localFarLeft = farLeft;
            vertexTint = ApplyV3CourtTintOverride(gameObject.name, color);
            fallbackMaterial = mat;
            sortingOrder = order;
            isConfigured = true;
            EnsureRendered(mat);
        }

        private static Color ApplyV3CourtTintOverride(string objName, Color requested)
        {
            Texture2D v3Tex = ResolveV3HardwoodTexture();
            if (v3Tex == null) return requested;

            if (string.Equals(objName, "CourtFloor", System.StringComparison.Ordinal))
            {
                // 100% opaque V3 championship golden-maple hardwood parquet (eliminates background bleed-through!)
                return Color.white;
            }
            if (string.Equals(objName, "FrontZoneFloor", System.StringComparison.Ordinal))
            {
                // 3m Front Attack Zone roasted-amber stain is seamlessly integrated into v3_championship_hardwood_court!
                return new Color(requested.r, requested.g, requested.b, 0f);
            }
            if (string.Equals(objName, "Shadow", System.StringComparison.Ordinal))
            {
                // Warm dark-oak drop shadow for crisp court lines over golden-maple hardwood
                return new Color(0.16f, 0.09f, 0.04f, 0.24f);
            }
            return requested;
        }

        private void OnEnable()
        {
            if (isConfigured) EnsureRendered(fallbackMaterial);
        }

        public void EnsureRendered(Material resolvedMat)
        {
            if (!isConfigured) return;
            gameObject.hideFlags = HideFlags.None;
            MeshFilter mf = GetComponent<MeshFilter>();
            if (mf == null) mf = gameObject.AddComponent<MeshFilter>();
            MeshRenderer mr = GetComponent<MeshRenderer>();
            if (mr == null) mr = gameObject.AddComponent<MeshRenderer>();

            if (resolvedMat != null && fallbackMaterial == null && (resolvedMat.hideFlags & HideFlags.DontSave) == 0)
            {
                fallbackMaterial = resolvedMat;
            }
            if (mr.sharedMaterial == null)
            {
                mr.sharedMaterial = LineGeometry.ResolveMaterial(fallbackMaterial != null ? fallbackMaterial : resolvedMat);
            }
            mr.sortingOrder = sortingOrder;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            Color desiredTint = ApplyV3CourtTintOverride(gameObject.name, vertexTint);
            bool tintChanged = desiredTint != vertexTint;
            vertexTint = desiredTint;

            if (mf.sharedMesh == null || runtimeMesh == null || tintChanged)
            {
                RebuildMesh();
            }
            ApplyHardwoodPropertyBlockIfApplicable(mr);
        }

        private void ApplyHardwoodPropertyBlockIfApplicable(MeshRenderer mr)
        {
            if (mr == null) return;
            if (!string.Equals(gameObject.name, "CourtFloor", System.StringComparison.Ordinal))
            {
                return;
            }

            Texture2D courtTex = ResolveV3HardwoodTexture();
            if (courtTex == null) return;

            if (propBlock == null) propBlock = new MaterialPropertyBlock();
            mr.GetPropertyBlock(propBlock);
            propBlock.SetTexture(MainTexPropId, courtTex);
            propBlock.SetTexture(BaseMapPropId, courtTex);
            mr.SetPropertyBlock(propBlock);
        }

        public void RebuildMesh()
        {
            if (!isConfigured) return;
            MeshFilter mf = GetComponent<MeshFilter>();
            if (mf == null) mf = gameObject.AddComponent<MeshFilter>();
            MeshRenderer mr = GetComponent<MeshRenderer>();
            if (mr == null) mr = gameObject.AddComponent<MeshRenderer>();

            if (runtimeMesh == null)
            {
                runtimeMesh = new Mesh
                {
                    name = gameObject.name + "_TrapezoidMesh",
                    hideFlags = HideFlags.HideAndDontSave
                };
            }

            bool isCourtFloor = string.Equals(gameObject.name, "CourtFloor", System.StringComparison.Ordinal);
            int gx = isCourtFloor ? SubdivU : 1;
            int gy = isCourtFloor ? SubdivV : 1;
            int cols = gx + 1;
            int rows = gy + 1;
            int vertCount = cols * rows;

            var verts = new Vector3[vertCount];
            var colsArr = new Color[vertCount];
            var uvs = new Vector2[vertCount];
            var tris = new int[gx * gy * 6];

            int vi = 0;
            for (int iy = 0; iy < rows; iy++)
            {
                float v = iy / (float)gy;
                Vector2 rowLeft = Vector2.Lerp(localNearLeft, localFarLeft, v);
                Vector2 rowRight = Vector2.Lerp(localNearRight, localFarRight, v);
                for (int ix = 0; ix < cols; ix++)
                {
                    float u = ix / (float)gx;
                    Vector2 p = Vector2.Lerp(rowLeft, rowRight, u);
                    verts[vi] = new Vector3(p.x, p.y, 0f);
                    colsArr[vi] = vertexTint;
                    uvs[vi] = new Vector2(u, v);
                    vi++;
                }
            }

            int ti = 0;
            for (int iy = 0; iy < gy; iy++)
            {
                int row0 = iy * cols;
                int row1 = (iy + 1) * cols;
                for (int ix = 0; ix < gx; ix++)
                {
                    int v00 = row0 + ix;
                    int v10 = row0 + ix + 1;
                    int v01 = row1 + ix;
                    int v11 = row1 + ix + 1;

                    tris[ti++] = v00;
                    tris[ti++] = v01;
                    tris[ti++] = v11;

                    tris[ti++] = v00;
                    tris[ti++] = v11;
                    tris[ti++] = v10;
                }
            }

            runtimeMesh.Clear();
            runtimeMesh.vertices = verts;
            runtimeMesh.colors = colsArr;
            runtimeMesh.uv = uvs;
            runtimeMesh.triangles = tris;
            runtimeMesh.RecalculateBounds();
            mf.sharedMesh = runtimeMesh;
            mr.sortingOrder = sortingOrder;
            mr.enabled = vertexTint.a > 0.001f;
            ApplyHardwoodPropertyBlockIfApplicable(mr);
        }

        private void OnDestroy()
        {
            if (runtimeMesh != null)
            {
                if (Application.isPlaying) Destroy(runtimeMesh);
                else DestroyImmediate(runtimeMesh);
                runtimeMesh = null;
            }
        }
    }
}

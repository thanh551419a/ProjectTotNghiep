using UnityEngine;

namespace Simulation
{
    public sealed class CourtTrapezoidMesh : MonoBehaviour
    {
        private Vector2 localNearLeft;
        private Vector2 localNearRight;
        private Vector2 localFarRight;
        private Vector2 localFarLeft;
        private Color vertexTint = Color.white;
        private Material fallbackMaterial;
        private int sortingOrder = CourtLineRenderer.SortCourt;

        private Mesh runtimeMesh;
        private bool isConfigured;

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
            vertexTint = color;
            fallbackMaterial = mat;
            sortingOrder = order;
            isConfigured = true;
            EnsureRendered(mat);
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

            if (mf.sharedMesh == null || runtimeMesh == null)
            {
                RebuildMesh();
            }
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

            runtimeMesh.Clear();
            runtimeMesh.vertices = new[]
            {
                new Vector3(localNearLeft.x, localNearLeft.y, 0f),
                new Vector3(localNearRight.x, localNearRight.y, 0f),
                new Vector3(localFarRight.x, localFarRight.y, 0f),
                new Vector3(localFarLeft.x, localFarLeft.y, 0f)
            };
            runtimeMesh.colors = new[] { vertexTint, vertexTint, vertexTint, vertexTint };
            runtimeMesh.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(1f, 1f),
                new Vector2(0f, 1f)
            };
            runtimeMesh.triangles = new[] { 0, 3, 2, 0, 2, 1 };
            runtimeMesh.RecalculateBounds();
            mf.sharedMesh = runtimeMesh;
            mr.sortingOrder = sortingOrder;
            mr.enabled = vertexTint.a > 0.001f;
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

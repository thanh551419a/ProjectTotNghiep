using UnityEngine;
using UnityEngine.UI;

namespace Spike.UI.Meta
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PremiumButtonPerimeterGraphic : MaskableGraphic
    {
        [SerializeField, Range(0.75f, 3f)] private float lineThickness = 1.4f;
        [SerializeField, Range(12f, 80f)] private float segmentLength = 34f;
        [SerializeField, Range(10f, 140f)] private float animationSpeed = 58f;
        [SerializeField, Range(0f, 1f)] private float opacity = 0.58f;
        [SerializeField, Range(0.5f, 3f)] private float fadeIntensity = 1.55f;
        [SerializeField] private Color lineColor = new Color32(240, 182, 76, 255);

        private const float CornerRadius = 7f;
        private const float EdgeInset = 3f;
        private const int SegmentSamples = 32;
        private bool animating;

        public void Configure(float thickness, float length, float speed, float alpha, Color tint, float fade)
        {
            lineThickness = Mathf.Clamp(thickness, 0.75f, 3f);
            segmentLength = Mathf.Clamp(length, 12f, 80f);
            animationSpeed = Mathf.Clamp(speed, 10f, 140f);
            opacity = Mathf.Clamp01(alpha);
            lineColor = tint;
            fadeIntensity = Mathf.Clamp(fade, 0.5f, 3f);
            raycastTarget = false;
            SetVerticesDirty();
        }

        public void SetAnimationActive(bool active)
        {
            if (animating == active && enabled == active) return;
            animating = active;
            enabled = active;
            SetVerticesDirty();
        }

        private void Update()
        {
            if (animating) SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (!animating || opacity <= 0f) return;
            Rect rect = rectTransform.rect;
            float width = rect.width - EdgeInset * 2f;
            float height = rect.height - EdgeInset * 2f;
            if (width <= 16f || height <= 16f) return;

            float radius = Mathf.Min(CornerRadius, width * 0.25f, height * 0.25f);
            float perimeter = 2f * (width + height - 4f * radius) + 2f * Mathf.PI * radius;
            float head = Mathf.Repeat(Time.unscaledTime * animationSpeed, perimeter);
            float length = Mathf.Min(segmentLength, perimeter * 0.28f);
            float halfThickness = lineThickness * 0.5f;

            for (int i = 0; i <= SegmentSamples; i++)
            {
                float u = i / (float)SegmentSamples;
                float distance = head - length * (1f - u);
                Vector2 point = PointOnPerimeter(rect, radius, distance);
                Vector2 tangent = (PointOnPerimeter(rect, radius, distance + 0.35f) -
                                   PointOnPerimeter(rect, radius, distance - 0.35f)).normalized;
                Vector2 normal = new Vector2(-tangent.y, tangent.x) * halfThickness;
                float tail = Mathf.Pow(Mathf.SmoothStep(0f, 1f, u), fadeIntensity);
                Color32 vertexColor = new Color(lineColor.r, lineColor.g, lineColor.b,
                    lineColor.a * opacity * tail);
                AddVertex(vh, point + normal, vertexColor);
                AddVertex(vh, point - normal, vertexColor);
                if (i == 0) continue;
                int previous = (i - 1) * 2;
                int current = i * 2;
                vh.AddTriangle(previous, current, previous + 1);
                vh.AddTriangle(previous + 1, current, current + 1);
            }
        }

        private static void AddVertex(VertexHelper vh, Vector2 position, Color32 tint)
        {
            var vertex = UIVertex.simpleVert;
            vertex.position = position;
            vertex.color = tint;
            vh.AddVert(vertex);
        }

        private static Vector2 PointOnPerimeter(Rect rect, float radius, float distance)
        {
            float left = rect.xMin + EdgeInset;
            float right = rect.xMax - EdgeInset;
            float bottom = rect.yMin + EdgeInset;
            float top = rect.yMax - EdgeInset;
            float horizontal = right - left - 2f * radius;
            float vertical = top - bottom - 2f * radius;
            float arc = Mathf.PI * radius * 0.5f;
            float perimeter = 2f * (horizontal + vertical + 2f * arc);
            float s = Mathf.Repeat(distance, perimeter);
            if (s < horizontal) return new Vector2(left + radius + s, top);
            s -= horizontal;
            if (s < arc) return Arc(right - radius, top - radius, radius, 90f - s / radius * Mathf.Rad2Deg);
            s -= arc;
            if (s < vertical) return new Vector2(right, top - radius - s);
            s -= vertical;
            if (s < arc) return Arc(right - radius, bottom + radius, radius, -s / radius * Mathf.Rad2Deg);
            s -= arc;
            if (s < horizontal) return new Vector2(right - radius - s, bottom);
            s -= horizontal;
            if (s < arc) return Arc(left + radius, bottom + radius, radius, -90f - s / radius * Mathf.Rad2Deg);
            s -= arc;
            if (s < vertical) return new Vector2(left, bottom + radius + s);
            s -= vertical;
            return Arc(left + radius, top - radius, radius, 180f - s / radius * Mathf.Rad2Deg);
        }

        private static Vector2 Arc(float x, float y, float radius, float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            return new Vector2(x + Mathf.Cos(radians) * radius, y + Mathf.Sin(radians) * radius);
        }
    }
}

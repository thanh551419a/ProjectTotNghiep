using UnityEngine;
using UnityEngine.UI;

namespace Spike.UI.Meta
{
    /// <summary>
    /// Keeps 1920x1080 (1.5x of 1280x720) CanvasScaler locked to height (1.0f) on 16:9..21:9 landscape
    /// phones so vertical proportions match web v0.2.0 1:1 while horizontal space expands cleanly,
    /// and switches to width-match (0.0f) on narrower aspect ratios (&lt; 1.75) to prevent clipping.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MetaAdaptiveCanvasScaler : MonoBehaviour
    {
        private CanvasScaler scaler;
        private Vector2Int lastSize;

        private void Awake()
        {
            ApplyNow();
        }

        private void OnEnable()
        {
            ApplyNow();
        }

        private void Update()
        {
            if (Screen.width != lastSize.x || Screen.height != lastSize.y)
            {
                ApplyNow();
            }
        }

        public void ApplyNow()
        {
            if (scaler == null) scaler = GetComponent<CanvasScaler>();
            if (scaler == null) return;

            int sw = Mathf.Max(1, Screen.width);
            int sh = Mathf.Max(1, Screen.height);
            lastSize = new Vector2Int(sw, sh);

            float aspect = sw / (float)sh;
            float desiredMatch = aspect >= 1.75f ? 1.0f : 0.0f;
            if (Mathf.Abs(scaler.matchWidthOrHeight - desiredMatch) > 0.001f)
            {
                scaler.matchWidthOrHeight = desiredMatch;
            }
        }
    }
}

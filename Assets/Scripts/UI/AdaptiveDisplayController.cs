using System;
using UnityEngine;

namespace GyroCue.UI
{
    public enum DisplayProfile
    {
        Compact,
        Expanded
    }

    [DisallowMultipleComponent]
    public sealed class AdaptiveDisplayController : MonoBehaviour
    {
        private const float ExpandedAspectThreshold = 0.65f;
        private Vector2Int lastScreenSize;

        public DisplayProfile CurrentProfile { get; private set; }

        public static DisplayProfile Classify(int width, int height)
        {
            if (width <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(width));
            }

            if (height <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(height));
            }

            float aspect = (float)Math.Min(width, height) / Math.Max(width, height);
            return aspect >= ExpandedAspectThreshold ? DisplayProfile.Expanded : DisplayProfile.Compact;
        }

        private void OnEnable()
        {
            Refresh();
        }

        private void Update()
        {
            if (Screen.width != lastScreenSize.x || Screen.height != lastScreenSize.y)
            {
                Refresh();
            }
        }

        private void Refresh()
        {
            int width = Screen.width;
            int height = Screen.height;
            if (width <= 0 || height <= 0)
            {
                return;
            }

            CurrentProfile = Classify(width, height);
            lastScreenSize = new Vector2Int(width, height);
        }
    }
}

using GyroCue.UI;
using UnityEngine;

namespace GyroCue.Practice
{
    /// <summary>
    /// Screen regions for the practice controls, in viewport coordinates so the HUD
    /// and the input router cannot drift apart.
    /// </summary>
    public static class PracticeControlLayout
    {
        /// <summary>Ball-face widget within the safe-area canvas: draw down, then stroke up.</summary>
        public static Rect StrokeWidgetInSafeArea => new Rect(0.30f, 0.02f, 0.40f, 0.34f);

        /// <summary>Vertical cue-elevation strip within the safe-area canvas.</summary>
        public static Rect ElevationStripInSafeArea => new Rect(0.88f, 0.15f, 0.10f, 0.55f);

        /// <summary>iOS logical points per inch; converts pixels to a density-independent size.</summary>
        public const float PointsPerInch = 163f;

        /// <summary>
        /// Expanded-display target sizes in points, matched to what the compact percentages
        /// produce on a landscape phone safe area (~790 x 372 pt) so the thumb reach is the same.
        /// </summary>
        public static readonly Vector2 ExpandedStrokeWidgetSizePoints = new Vector2(320f, 128f);

        public const float ExpandedStrokeWidgetBottomPoints = 8f;

        public static readonly Vector2 ExpandedElevationStripSizePoints = new Vector2(80f, 204f);

        public const float ExpandedElevationStripRightPoints = 16f;

        public const float ExpandedElevationStripBottomPoints = 56f;

        /// <summary>
        /// Stroke widget within the safe area for a display profile. Compact returns the
        /// original percentages unchanged; Expanded keeps a fixed size in points, bottom-centred,
        /// and never grows past the compact proportion.
        /// </summary>
        public static Rect StrokeWidgetInSafeAreaFor(DisplayProfile profile, Vector2 safeAreaPoints)
        {
            var compact = StrokeWidgetInSafeArea;
            if (profile != DisplayProfile.Expanded || !IsValidSize(safeAreaPoints))
            {
                return compact;
            }

            var size = FixedFraction(ExpandedStrokeWidgetSizePoints, compact.size, safeAreaPoints);
            var bottom = Mathf.Min(compact.yMin, ExpandedStrokeWidgetBottomPoints / safeAreaPoints.y);
            return new Rect(0.5f - (size.x * 0.5f), bottom, size.x, size.y);
        }

        /// <summary>
        /// Elevation strip within the safe area for a display profile, anchored to the
        /// bottom-right thumb zone on Expanded. Compact returns the original percentages.
        /// </summary>
        public static Rect ElevationStripInSafeAreaFor(DisplayProfile profile, Vector2 safeAreaPoints)
        {
            var compact = ElevationStripInSafeArea;
            if (profile != DisplayProfile.Expanded || !IsValidSize(safeAreaPoints))
            {
                return compact;
            }

            var size = FixedFraction(ExpandedElevationStripSizePoints, compact.size, safeAreaPoints);
            var right = Mathf.Min(1f - compact.xMax, ExpandedElevationStripRightPoints / safeAreaPoints.x);
            var bottom = Mathf.Min(compact.yMin, ExpandedElevationStripBottomPoints / safeAreaPoints.y);
            return new Rect(1f - right - size.x, bottom, size.x, size.y);
        }

        /// <summary>Converts a pixel size to points; unknown DPI (0) treats pixels as points.</summary>
        public static Vector2 PixelsToPoints(Vector2 pixels, float dpi)
        {
            return dpi > 0f ? pixels * (PointsPerInch / dpi) : pixels;
        }

        private static Vector2 FixedFraction(Vector2 targetPoints, Vector2 compactFraction, Vector2 safeAreaPoints)
        {
            return new Vector2(
                Mathf.Min(compactFraction.x, targetPoints.x / safeAreaPoints.x),
                Mathf.Min(compactFraction.y, targetPoints.y / safeAreaPoints.y));
        }

        private static bool IsValidSize(Vector2 size)
        {
            return size.x > 0f && size.y > 0f;
        }

        /// <summary>Screen viewport hit region that follows notches and home indicators.</summary>
        public static Rect StrokeWidget => SafeAreaLayout.MapLocalViewportRect(
            StrokeWidgetInSafeArea,
            Screen.safeArea,
            new Vector2(Screen.width, Screen.height));

        /// <summary>Screen viewport hit region that follows notches and home indicators.</summary>
        public static Rect ElevationStrip => SafeAreaLayout.MapLocalViewportRect(
            ElevationStripInSafeArea,
            Screen.safeArea,
            new Vector2(Screen.width, Screen.height));

        public const float MaximumElevationDegrees = 70f;

        /// <summary>Face y at the bottom of the stroke widget: backswing room.</summary>
        public const float FaceBottom = -2f;

        /// <summary>Face y at the top of the stroke widget: the top edge of the ball.</summary>
        public const float FaceTop = 1f;

        public static bool Contains(Rect viewportRect, Vector2 screenPosition)
        {
            var viewport = ToViewport(screenPosition);
            return viewportRect.Contains(viewport);
        }

        public static Vector2 ToViewport(Vector2 screenPosition)
        {
            return new Vector2(
                screenPosition.x / Mathf.Max(1, Screen.width),
                screenPosition.y / Mathf.Max(1, Screen.height));
        }

        /// <summary>
        /// Maps a screen point inside the stroke widget onto ball-face coordinates,
        /// where (0,0) is the centre of the cue ball and y = -1 is its bottom edge.
        /// </summary>
        public static Vector2 ToFacePosition(Vector2 screenPosition)
        {
            var rect = StrokeWidget;
            var viewport = ToViewport(screenPosition);
            var normalizedX = Mathf.InverseLerp(rect.xMin, rect.xMax, viewport.x);
            var normalizedY = Mathf.InverseLerp(rect.yMin, rect.yMax, viewport.y);

            return new Vector2(
                Mathf.Lerp(-1f, 1f, normalizedX),
                Mathf.Lerp(FaceBottom, FaceTop, normalizedY));
        }

        /// <summary>Maps a screen point inside the elevation strip to degrees.</summary>
        public static float ToElevationDegrees(Vector2 screenPosition)
        {
            var rect = ElevationStrip;
            var viewport = ToViewport(screenPosition);
            var normalized = Mathf.Clamp01(Mathf.InverseLerp(rect.yMin, rect.yMax, viewport.y));

            return normalized * MaximumElevationDegrees;
        }
    }
}

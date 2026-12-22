using GyroCue.Practice;
using GyroCue.UI;
using NUnit.Framework;
using UnityEngine;

namespace GyroCue.Tests.EditMode
{
    public sealed class PracticeControlLayoutTests
    {
        private static readonly Vector2 PhoneLandscapeSafeArea = new Vector2(790f, 372f);

        // Plausible unfolded logical safe areas in both orientations, plus a near-square window.
        private static readonly Vector2[] ExpandedSafeAreas =
        {
            new Vector2(1024f, 900f),
            new Vector2(900f, 1024f),
            new Vector2(1180f, 780f),
            new Vector2(1366f, 990f),
            new Vector2(420f, 400f)
        };

        [Test]
        public void CompactProfile_KeepsTheOriginalRects()
        {
            Assert.That(
                PracticeControlLayout.StrokeWidgetInSafeAreaFor(DisplayProfile.Compact, PhoneLandscapeSafeArea),
                Is.EqualTo(PracticeControlLayout.StrokeWidgetInSafeArea));
            Assert.That(
                PracticeControlLayout.ElevationStripInSafeAreaFor(DisplayProfile.Compact, PhoneLandscapeSafeArea),
                Is.EqualTo(PracticeControlLayout.ElevationStripInSafeArea));
        }

        [Test]
        public void ExpandedProfile_KeepsWidgetsAtAComfortableAbsoluteSize()
        {
            var compactStroke = Scale(PracticeControlLayout.StrokeWidgetInSafeArea, PhoneLandscapeSafeArea);
            var compactStrip = Scale(PracticeControlLayout.ElevationStripInSafeArea, PhoneLandscapeSafeArea);

            for (var i = 0; i < ExpandedSafeAreas.Length - 1; i++)
            {
                var safe = ExpandedSafeAreas[i];
                var stroke = Scale(PracticeControlLayout.StrokeWidgetInSafeAreaFor(DisplayProfile.Expanded, safe), safe);
                var strip = Scale(PracticeControlLayout.ElevationStripInSafeAreaFor(DisplayProfile.Expanded, safe), safe);

                Assert.That(stroke.width, Is.InRange(compactStroke.width * 0.8f, compactStroke.width * 1.2f), $"stroke width at {safe}");
                Assert.That(stroke.height, Is.InRange(compactStroke.height * 0.8f, compactStroke.height * 1.2f), $"stroke height at {safe}");
                Assert.That(strip.width, Is.InRange(compactStrip.width * 0.8f, compactStrip.width * 1.2f), $"strip width at {safe}");
                Assert.That(strip.height, Is.InRange(compactStrip.height * 0.8f, compactStrip.height * 1.2f), $"strip height at {safe}");
            }
        }

        [Test]
        public void ExpandedProfile_StaysInsideTheSafeAreaWithoutOverlap()
        {
            foreach (var safe in ExpandedSafeAreas)
            {
                var stroke = PracticeControlLayout.StrokeWidgetInSafeAreaFor(DisplayProfile.Expanded, safe);
                var strip = PracticeControlLayout.ElevationStripInSafeAreaFor(DisplayProfile.Expanded, safe);

                Assert.That(stroke.Overlaps(strip), Is.False, $"overlap at {safe}");
                AssertInsideUnitRect(stroke, safe);
                AssertInsideUnitRect(strip, safe);
                Assert.That(stroke.width, Is.LessThanOrEqualTo(PracticeControlLayout.StrokeWidgetInSafeArea.width));
                Assert.That(strip.height, Is.LessThanOrEqualTo(PracticeControlLayout.ElevationStripInSafeArea.height));
                Assert.That(stroke.center.x, Is.EqualTo(0.5f).Within(0.0001f), "stroke widget stays centred");
            }
        }

        [Test]
        public void ExpandedProfile_FallsBackToCompactForAnInvalidSafeArea()
        {
            Assert.That(
                PracticeControlLayout.StrokeWidgetInSafeAreaFor(DisplayProfile.Expanded, Vector2.zero),
                Is.EqualTo(PracticeControlLayout.StrokeWidgetInSafeArea));
        }

        [Test]
        public void PixelsToPoints_UsesDpiAndTreatsUnknownDpiAsPoints()
        {
            var points = PracticeControlLayout.PixelsToPoints(new Vector2(489f, 326f), 489f);
            Assert.That(points.x, Is.EqualTo(PracticeControlLayout.PointsPerInch).Within(0.01f));
            Assert.That(
                PracticeControlLayout.PixelsToPoints(new Vector2(100f, 50f), 0f),
                Is.EqualTo(new Vector2(100f, 50f)));
        }

        private static Rect Scale(Rect viewport, Vector2 size)
        {
            return new Rect(viewport.x * size.x, viewport.y * size.y, viewport.width * size.x, viewport.height * size.y);
        }

        private static void AssertInsideUnitRect(Rect rect, Vector2 safe)
        {
            Assert.That(rect.xMin, Is.GreaterThanOrEqualTo(0f), $"xMin at {safe}");
            Assert.That(rect.yMin, Is.GreaterThanOrEqualTo(0f), $"yMin at {safe}");
            Assert.That(rect.xMax, Is.LessThanOrEqualTo(1f), $"xMax at {safe}");
            Assert.That(rect.yMax, Is.LessThanOrEqualTo(1f), $"yMax at {safe}");
        }

        [Test]
        public void StrokeWidgetAndElevationStrip_DoNotOverlap()
        {
            Assert.That(
                PracticeControlLayout.StrokeWidget.Overlaps(PracticeControlLayout.ElevationStrip),
                Is.False,
                "A drag would be ambiguous where the two widgets overlap.");
        }

        [Test]
        public void TopOfTheStrokeWidget_MapsToTheTopOfTheBall()
        {
            var top = new Vector2(
                Screen.width * PracticeControlLayout.StrokeWidget.center.x,
                Screen.height * PracticeControlLayout.StrokeWidget.yMax);

            var face = PracticeControlLayout.ToFacePosition(top);

            Assert.That(face.y, Is.EqualTo(PracticeControlLayout.FaceTop).Within(0.02f));
            Assert.That(face.x, Is.EqualTo(0f).Within(0.02f));
        }

        [Test]
        public void BottomOfTheStrokeWidget_IsBackswingRoomBelowTheBall()
        {
            var bottom = new Vector2(
                Screen.width * PracticeControlLayout.StrokeWidget.center.x,
                Screen.height * PracticeControlLayout.StrokeWidget.yMin);

            var face = PracticeControlLayout.ToFacePosition(bottom);

            Assert.That(face.y, Is.EqualTo(PracticeControlLayout.FaceBottom).Within(0.02f));
            Assert.That(face.y, Is.LessThan(-1f), "There must be room below the ball to draw the cue back.");
        }

        [Test]
        public void ElevationStrip_RunsFromLevelCueToTheMaximum()
        {
            var strip = PracticeControlLayout.ElevationStrip;
            var low = new Vector2(Screen.width * strip.center.x, Screen.height * strip.yMin);
            var high = new Vector2(Screen.width * strip.center.x, Screen.height * strip.yMax);

            Assert.That(PracticeControlLayout.ToElevationDegrees(low), Is.EqualTo(0f).Within(0.5f));
            Assert.That(
                PracticeControlLayout.ToElevationDegrees(high),
                Is.EqualTo(PracticeControlLayout.MaximumElevationDegrees).Within(0.5f));
        }
    }
}

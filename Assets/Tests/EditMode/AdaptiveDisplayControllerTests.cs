using System;
using GyroCue.UI;
using NUnit.Framework;

namespace GyroCue.Tests.EditMode
{
    public sealed class AdaptiveDisplayControllerTests
    {
        [TestCase(375, 812, DisplayProfile.Compact)]
        [TestCase(390, 844, DisplayProfile.Compact)]
        [TestCase(844, 390, DisplayProfile.Compact)]
        [TestCase(820, 1180, DisplayProfile.Expanded)]
        [TestCase(1180, 820, DisplayProfile.Expanded)]
        [TestCase(800, 900, DisplayProfile.Expanded)]
        [TestCase(1600, 1800, DisplayProfile.Expanded)]
        public void Classify_UsesViewportShapeRatherThanDeviceOrPixelDensity(
            int width, int height, DisplayProfile expected)
        {
            Assert.That(AdaptiveDisplayController.Classify(width, height), Is.EqualTo(expected));
        }

        [TestCase(649, 1000, DisplayProfile.Compact)]
        [TestCase(650, 1000, DisplayProfile.Expanded)]
        public void Classify_UsesInclusiveExpandedThreshold(
            int width, int height, DisplayProfile expected)
        {
            Assert.That(AdaptiveDisplayController.Classify(width, height), Is.EqualTo(expected));
        }

        [TestCase(0, 100)]
        [TestCase(100, 0)]
        [TestCase(-1, 100)]
        [TestCase(100, -1)]
        public void Classify_RejectsInvalidViewport(int width, int height)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => AdaptiveDisplayController.Classify(width, height));
        }
    }
}

using GyroCue.Practice;
using GyroCue.UI;
using NUnit.Framework;
using UnityEngine;

namespace GyroCue.Tests.EditMode
{
    public sealed class OrbitCameraFramingTests
    {
        private static readonly Vector3 Focus = new Vector3(0.3f, 0.8f, -0.2f);

        [Test]
        public void CompactPose_MatchesTheExistingOrbitMath()
        {
            var framing = OrbitCameraFraming.Compact;
            const float yaw = 35f;
            const float pitch = 26f;

            var expected = framing.ResolvePivot(Focus) - (Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward * 1.15f);
            var actual = framing.ResolveCameraPosition(Focus, yaw, pitch);

            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(0.0001f));
            Assert.That(framing.ResolvePivot(Focus).y, Is.EqualTo(Focus.y + 0.05f).Within(0.0001f));
        }

        [Test]
        public void ExpandedPose_PullsBackAndWidensForTheSameAim()
        {
            const float yaw = -60f;
            const float pitch = 30f;
            var compact = OrbitCameraFraming.For(DisplayProfile.Compact);
            var expanded = OrbitCameraFraming.For(DisplayProfile.Expanded);

            var compactDistance = Vector3.Distance(compact.ResolveCameraPosition(Focus, yaw, pitch), compact.ResolvePivot(Focus));
            var expandedDistance = Vector3.Distance(expanded.ResolveCameraPosition(Focus, yaw, pitch), expanded.ResolvePivot(Focus));

            Assert.That(expandedDistance, Is.GreaterThan(compactDistance * 1.2f));
            Assert.That(expanded.FieldOfViewDegrees, Is.GreaterThan(compact.FieldOfViewDegrees));
            Assert.That(
                expanded.ResolveCameraPosition(Focus, yaw, pitch).y,
                Is.GreaterThan(compact.ResolveCameraPosition(Focus, yaw, pitch).y));
        }

        [Test]
        public void BothProfiles_LookAlongTheSameAimDirection()
        {
            const float yaw = 120f;
            foreach (var framing in new[] { OrbitCameraFraming.Compact, OrbitCameraFraming.Expanded })
            {
                var look = framing.ResolvePivot(Focus) - framing.ResolveCameraPosition(Focus, yaw, 30f);
                var horizontal = new Vector2(look.x, look.z).normalized;
                Assert.That(horizontal.x, Is.EqualTo(Mathf.Sin(yaw * Mathf.Deg2Rad)).Within(0.0001f));
                Assert.That(horizontal.y, Is.EqualTo(Mathf.Cos(yaw * Mathf.Deg2Rad)).Within(0.0001f));
            }
        }

        [Test]
        public void Pitch_IsClampedToEachProfilesRange()
        {
            var expanded = OrbitCameraFraming.Expanded;

            Assert.That(expanded.ClampPitch(0f), Is.EqualTo(expanded.MinimumPitchDegrees));
            Assert.That(expanded.ClampPitch(89f), Is.EqualTo(expanded.MaximumPitchDegrees));
            Assert.That(
                Vector3.Distance(
                    expanded.ResolveCameraPosition(Focus, 0f, -20f),
                    expanded.ResolveCameraPosition(Focus, 0f, expanded.MinimumPitchDegrees)),
                Is.LessThan(0.0001f));
        }

        [Test]
        public void Blend_GlidesToTheNewProfileInsteadOfCutting()
        {
            var blend = new OrbitCameraFramingBlend(DisplayProfile.Compact);
            blend.SetTarget(DisplayProfile.Expanded);

            var firstFrame = blend.Step(1f / 60f);
            Assert.That(blend.ExpandedAmount, Is.InRange(0.01f, 0.2f), "first frame must not jump");
            Assert.That(firstFrame.DistanceMetres, Is.GreaterThan(OrbitCameraFraming.Compact.DistanceMetres));
            Assert.That(firstFrame.DistanceMetres, Is.LessThan(OrbitCameraFraming.Expanded.DistanceMetres));

            var previous = blend.ExpandedAmount;
            for (var frame = 0; frame < 120; frame++)
            {
                blend.Step(1f / 60f);
                Assert.That(blend.ExpandedAmount, Is.GreaterThanOrEqualTo(previous), "blend must not overshoot back");
                previous = blend.ExpandedAmount;
            }

            Assert.That(blend.IsSettled, Is.True, "settles within two seconds");
            Assert.That(blend.Current.DistanceMetres, Is.EqualTo(OrbitCameraFraming.Expanded.DistanceMetres));
        }

        [Test]
        public void Blend_ReversesMidwayAndIgnoresZeroOrNegativeTime()
        {
            var blend = new OrbitCameraFramingBlend(DisplayProfile.Expanded);
            Assert.That(blend.ExpandedAmount, Is.EqualTo(1f));

            blend.SetTarget(DisplayProfile.Compact);
            blend.Step(0.1f);
            var midway = blend.ExpandedAmount;
            Assert.That(midway, Is.InRange(0.1f, 0.9f));

            blend.Step(0f);
            blend.Step(-1f);
            Assert.That(blend.ExpandedAmount, Is.EqualTo(midway));

            blend.SetTarget(DisplayProfile.Expanded);
            blend.Step(0.05f);
            Assert.That(blend.ExpandedAmount, Is.GreaterThan(midway));

            blend.Snap();
            Assert.That(blend.ExpandedAmount, Is.EqualTo(1f));
        }
    }
}

using GyroCue.UI;
using UnityEngine;

namespace GyroCue.Practice
{
    /// <summary>
    /// One camera tuning set for the practice orbit: how far back the camera sits, how wide
    /// it sees, and how low or high it may swing.
    /// </summary>
    public readonly struct OrbitCameraFraming
    {
        public OrbitCameraFraming(
            float distanceMetres,
            float fieldOfViewDegrees,
            float minimumPitchDegrees,
            float maximumPitchDegrees,
            float heightOffsetMetres)
        {
            DistanceMetres = distanceMetres;
            FieldOfViewDegrees = fieldOfViewDegrees;
            MinimumPitchDegrees = minimumPitchDegrees;
            MaximumPitchDegrees = maximumPitchDegrees;
            HeightOffsetMetres = heightOffsetMetres;
        }

        public float DistanceMetres { get; }

        public float FieldOfViewDegrees { get; }

        public float MinimumPitchDegrees { get; }

        public float MaximumPitchDegrees { get; }

        public float HeightOffsetMetres { get; }

        /// <summary>The current phone framing, matching OrbitAimController and PracticeTableBuilder.</summary>
        public static OrbitCameraFraming Compact => new OrbitCameraFraming(1.15f, 50f, 8f, 72f, 0.05f);

        /// <summary>
        /// Broadcast-style wide shot for unfolded or tablet-shaped displays: pulled back,
        /// slightly wider and a touch higher so more of the table and room is in frame.
        /// </summary>
        public static OrbitCameraFraming Expanded => new OrbitCameraFraming(1.6f, 58f, 14f, 72f, 0.08f);

        public static OrbitCameraFraming For(DisplayProfile profile)
        {
            return profile == DisplayProfile.Expanded ? Expanded : Compact;
        }

        public static OrbitCameraFraming Lerp(OrbitCameraFraming from, OrbitCameraFraming to, float t)
        {
            t = Mathf.Clamp01(t);
            return new OrbitCameraFraming(
                Mathf.Lerp(from.DistanceMetres, to.DistanceMetres, t),
                Mathf.Lerp(from.FieldOfViewDegrees, to.FieldOfViewDegrees, t),
                Mathf.Lerp(from.MinimumPitchDegrees, to.MinimumPitchDegrees, t),
                Mathf.Lerp(from.MaximumPitchDegrees, to.MaximumPitchDegrees, t),
                Mathf.Lerp(from.HeightOffsetMetres, to.HeightOffsetMetres, t));
        }

        public float ClampPitch(float pitchDegrees)
        {
            return Mathf.Clamp(pitchDegrees, MinimumPitchDegrees, MaximumPitchDegrees);
        }

        /// <summary>
        /// Camera position for an orbit around <paramref name="focus"/>. Matches
        /// <c>pivot - Quaternion.Euler(pitch, yaw, 0) * Vector3.forward * distance</c>, with the
        /// pitch clamped to this framing's range. The camera looks at <see cref="ResolvePivot"/>.
        /// </summary>
        public Vector3 ResolveCameraPosition(Vector3 focus, float yawDegrees, float pitchDegrees)
        {
            var pitch = ClampPitch(pitchDegrees) * Mathf.Deg2Rad;
            var yaw = yawDegrees * Mathf.Deg2Rad;
            var forward = new Vector3(
                Mathf.Cos(pitch) * Mathf.Sin(yaw),
                -Mathf.Sin(pitch),
                Mathf.Cos(pitch) * Mathf.Cos(yaw));
            return ResolvePivot(focus) - (forward * DistanceMetres);
        }

        public Vector3 ResolvePivot(Vector3 focus)
        {
            return focus + (Vector3.up * HeightOffsetMetres);
        }
    }

    /// <summary>
    /// Eases the camera between Compact and Expanded framing on unscaled time so a live
    /// fold or unfold glides instead of cutting.
    /// </summary>
    public sealed class OrbitCameraFramingBlend
    {
        /// <summary>Time for the blend to cover ~63% of the remaining distance.</summary>
        public const float TimeConstantSeconds = 0.18f;

        private const float SnapEpsilon = 0.001f;

        public OrbitCameraFramingBlend(DisplayProfile initialProfile)
        {
            TargetProfile = initialProfile;
            ExpandedAmount = TargetAmount;
        }

        public DisplayProfile TargetProfile { get; private set; }

        /// <summary>0 = fully Compact, 1 = fully Expanded.</summary>
        public float ExpandedAmount { get; private set; }

        public bool IsSettled => ExpandedAmount == TargetAmount;

        public OrbitCameraFraming Current =>
            OrbitCameraFraming.Lerp(OrbitCameraFraming.Compact, OrbitCameraFraming.Expanded, ExpandedAmount);

        private float TargetAmount => TargetProfile == DisplayProfile.Expanded ? 1f : 0f;

        public void SetTarget(DisplayProfile profile)
        {
            TargetProfile = profile;
        }

        /// <summary>Jumps straight to the target, e.g. on first frame or after a restart.</summary>
        public void Snap()
        {
            ExpandedAmount = TargetAmount;
        }

        public OrbitCameraFraming Step(float unscaledDeltaSeconds)
        {
            if (unscaledDeltaSeconds > 0f && !IsSettled)
            {
                var keep = Mathf.Exp(-unscaledDeltaSeconds / TimeConstantSeconds);
                var next = TargetAmount + ((ExpandedAmount - TargetAmount) * keep);
                ExpandedAmount = Mathf.Abs(next - TargetAmount) < SnapEpsilon ? TargetAmount : next;
            }

            return Current;
        }
    }
}

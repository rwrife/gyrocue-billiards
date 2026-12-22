using System;
using UnityEngine;

namespace GyroCue.Practice
{
    public enum PracticeFeedbackCue
    {
        CueStrike = 0,
        BallCollision = 1,
        CushionHit = 2,
        Pocket = 3,
        Miscue = 4,
        Landing = 5
    }

    /// <summary>Locally persisted, non-sensitive practice feedback choices.</summary>
    public readonly struct PracticeFeedbackOptions
    {
        public PracticeFeedbackOptions(bool soundEnabled, bool hapticsEnabled, bool reducedFeedback)
        {
            SoundEnabled = soundEnabled;
            HapticsEnabled = hapticsEnabled;
            ReducedFeedback = reducedFeedback;
        }

        public bool SoundEnabled { get; }

        /// <summary>The user's stored haptics preference, retained while reduced feedback is active.</summary>
        public bool HapticsEnabled { get; }

        public bool ReducedFeedback { get; }

        public bool HapticsAllowed => HapticsEnabled && !ReducedFeedback;

        public bool NonessentialVisualFeedbackAllowed => !ReducedFeedback;

        public PracticeFeedbackOptions WithSound(bool enabled)
        {
            return new PracticeFeedbackOptions(enabled, HapticsEnabled, ReducedFeedback);
        }

        public PracticeFeedbackOptions WithHaptics(bool enabled)
        {
            return new PracticeFeedbackOptions(SoundEnabled, enabled, ReducedFeedback);
        }

        public PracticeFeedbackOptions WithReducedFeedback(bool enabled)
        {
            return new PracticeFeedbackOptions(SoundEnabled, HapticsEnabled, enabled);
        }
    }

    public static class PracticeFeedbackPreferences
    {
        public const string SoundPreferenceKey = "gyrocue.feedback.sound";
        public const string HapticsPreferenceKey = "gyrocue.feedback.haptics";
        public const string ReducedFeedbackPreferenceKey = "gyrocue.feedback.reduced";

        public static PracticeFeedbackOptions Load()
        {
            return new PracticeFeedbackOptions(
                PlayerPrefs.GetInt(SoundPreferenceKey, 1) != 0,
                PlayerPrefs.GetInt(HapticsPreferenceKey, 1) != 0,
                PlayerPrefs.GetInt(ReducedFeedbackPreferenceKey, 0) != 0);
        }

        public static void Save(PracticeFeedbackOptions options)
        {
            PlayerPrefs.SetInt(SoundPreferenceKey, options.SoundEnabled ? 1 : 0);
            PlayerPrefs.SetInt(HapticsPreferenceKey, options.HapticsEnabled ? 1 : 0);
            PlayerPrefs.SetInt(ReducedFeedbackPreferenceKey, options.ReducedFeedback ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    public static class PracticeFeedbackMix
    {
        private const float StrikeShakeDurationSeconds = 0.16f;
        private const float MaximumStrikeShakeMetres = 0.012f;

        public static Vector2 ResolveStrikeShakeOffset(float power01, float elapsedSeconds)
        {
            if (power01 <= 0f || elapsedSeconds < 0f || elapsedSeconds >= StrikeShakeDurationSeconds)
            {
                return Vector2.zero;
            }

            var power = Mathf.Clamp01(power01);
            var remaining = 1f - elapsedSeconds / StrikeShakeDurationSeconds;
            var amplitude = MaximumStrikeShakeMetres * power * power * remaining * remaining;
            var phase = elapsedSeconds * (2f * Mathf.PI * 18f);
            return new Vector2(Mathf.Cos(phase), 0.5f * Mathf.Sin(phase)) * amplitude;
        }

        public static float ResolveVolume(PracticeFeedbackCue cue, float intensity01)
        {
            var intensity = Mathf.Clamp01(intensity01);
            switch (cue)
            {
                case PracticeFeedbackCue.CueStrike:
                    return Mathf.Lerp(0.18f, 0.78f, intensity);
                case PracticeFeedbackCue.BallCollision:
                    return Mathf.Lerp(0.08f, 0.42f, intensity);
                case PracticeFeedbackCue.CushionHit:
                    return Mathf.Lerp(0.06f, 0.34f, intensity);
                case PracticeFeedbackCue.Pocket:
                    return Mathf.Lerp(0.34f, 0.56f, intensity);
                case PracticeFeedbackCue.Miscue:
                    return Mathf.Lerp(0.32f, 0.52f, intensity);
                case PracticeFeedbackCue.Landing:
                    return Mathf.Lerp(0.06f, 0.28f, intensity);
                default:
                    return 0f;
            }
        }
    }

    /// <summary>
    /// Unity's portable vibration API has no intensity control, so importance is expressed
    /// as the number of short pulses in a pattern.
    /// </summary>
    public static class PracticeHapticRamp
    {
        public const int PocketPulses = 1;
        public const int MiscuePulses = 2;
        public const int RackClearedPulses = 3;
        public const float HardStrokeThreshold = 0.8f;

        public static int StrokePulses(float power01)
        {
            return Mathf.Clamp01(power01) >= HardStrokeThreshold ? 2 : 1;
        }
    }

    /// <summary>
    /// Plays a pulse pattern on unscaled time. A more important request extends the pending
    /// pattern, a less important one is ignored, and pulse spacing rate-limits every request.
    /// </summary>
    public sealed class PracticeHapticSequencer
    {
        public const float PulseSpacingSeconds = 0.18f;

        private float nextPulseTime;

        public int PendingPulses { get; private set; }

        public bool Request(int pulses, float timeSeconds)
        {
            if (pulses <= PendingPulses)
            {
                return false;
            }

            PendingPulses = pulses;
            nextPulseTime = Mathf.Max(nextPulseTime, timeSeconds);
            return true;
        }

        public bool TryConsumePulse(float timeSeconds)
        {
            if (PendingPulses <= 0 || timeSeconds < nextPulseTime)
            {
                return false;
            }

            PendingPulses--;
            nextPulseTime = timeSeconds + PulseSpacingSeconds;
            return true;
        }

        public void Cancel()
        {
            PendingPulses = 0;
        }
    }

    /// <summary>Per-cue debounce prevents dense breaks from becoming audio spam.</summary>
    public sealed class PracticeFeedbackDebouncer
    {
        private readonly float[] lastAcceptedTimes = new float[6];
        private readonly bool[] hasAccepted = new bool[6];

        public bool TryAccept(PracticeFeedbackCue cue, float timeSeconds)
        {
            var index = (int)cue;
            if (index < 0 || index >= lastAcceptedTimes.Length)
            {
                return false;
            }

            var interval = MinimumInterval(cue);
            if (hasAccepted[index] && timeSeconds - lastAcceptedTimes[index] < interval)
            {
                return false;
            }

            hasAccepted[index] = true;
            lastAcceptedTimes[index] = timeSeconds;
            return true;
        }

        private static float MinimumInterval(PracticeFeedbackCue cue)
        {
            switch (cue)
            {
                case PracticeFeedbackCue.BallCollision:
                    return 0.06f;
                case PracticeFeedbackCue.CushionHit:
                    return 0.08f;
                case PracticeFeedbackCue.Landing:
                    return 0.10f;
                default:
                    return 0.02f;
            }
        }
    }

    /// <summary>Tracks a real airborne interval and converts its fall speed into landing intensity.</summary>
    public sealed class LandingFeedbackState
    {
        private bool initialized;
        private bool wasGrounded;
        private float peakFallSpeed;

        public bool Observe(bool isGrounded, float verticalVelocity, out float intensity01)
        {
            intensity01 = 0f;
            if (!initialized)
            {
                initialized = true;
                wasGrounded = isGrounded;
                return false;
            }

            if (!isGrounded)
            {
                peakFallSpeed = Mathf.Max(peakFallSpeed, Mathf.Max(0f, -verticalVelocity));
                wasGrounded = false;
                return false;
            }

            if (wasGrounded)
            {
                return false;
            }

            wasGrounded = true;
            intensity01 = Mathf.Clamp01(peakFallSpeed / 3f);
            peakFallSpeed = 0f;
            return intensity01 > 0.05f;
        }
    }

    public static class PracticeContactClassifier
    {
        public static bool TryClassify(bool otherIsBall, string otherName, out PracticeFeedbackCue cue)
        {
            if (otherIsBall)
            {
                cue = PracticeFeedbackCue.BallCollision;
                return true;
            }

            if (!string.IsNullOrEmpty(otherName) && otherName.StartsWith("Rail", StringComparison.Ordinal))
            {
                cue = PracticeFeedbackCue.CushionHit;
                return true;
            }

            cue = default;
            return false;
        }
    }
}

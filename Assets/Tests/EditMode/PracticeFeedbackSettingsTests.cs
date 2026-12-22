using GyroCue.Practice;
using NUnit.Framework;
using UnityEngine;

namespace GyroCue.Tests.EditMode
{
    public sealed class PracticeFeedbackSettingsTests
    {
        [TearDown]
        public void ClearPreferences()
        {
            PlayerPrefs.DeleteKey(PracticeFeedbackPreferences.SoundPreferenceKey);
            PlayerPrefs.DeleteKey(PracticeFeedbackPreferences.HapticsPreferenceKey);
            PlayerPrefs.DeleteKey(PracticeFeedbackPreferences.ReducedFeedbackPreferenceKey);
        }

        [Test]
        public void ReducedFeedback_DisablesHapticsWithoutForgettingThePreference()
        {
            var options = new PracticeFeedbackOptions(
                soundEnabled: true,
                hapticsEnabled: true,
                reducedFeedback: true);

            Assert.That(options.HapticsEnabled, Is.True);
            Assert.That(options.HapticsAllowed, Is.False);
            Assert.That(options.NonessentialVisualFeedbackAllowed, Is.False);
            Assert.That(options.WithReducedFeedback(false).HapticsAllowed, Is.True);
        }

        [Test]
        public void Preferences_RoundTripAllThreeToggles()
        {
            var expected = new PracticeFeedbackOptions(
                soundEnabled: false,
                hapticsEnabled: true,
                reducedFeedback: true);

            PracticeFeedbackPreferences.Save(expected);
            var loaded = PracticeFeedbackPreferences.Load();

            Assert.That(loaded.SoundEnabled, Is.EqualTo(expected.SoundEnabled));
            Assert.That(loaded.HapticsEnabled, Is.EqualTo(expected.HapticsEnabled));
            Assert.That(loaded.ReducedFeedback, Is.EqualTo(expected.ReducedFeedback));
            Assert.That(loaded.HapticsAllowed, Is.False);
        }

        [Test]
        public void Mix_ScalesStrikeWithPowerAndKeepsContactFeedbackQuieter()
        {
            var softStrike = PracticeFeedbackMix.ResolveVolume(PracticeFeedbackCue.CueStrike, 0.1f);
            var hardStrike = PracticeFeedbackMix.ResolveVolume(PracticeFeedbackCue.CueStrike, 1f);
            var ballContact = PracticeFeedbackMix.ResolveVolume(PracticeFeedbackCue.BallCollision, 1f);
            var cushion = PracticeFeedbackMix.ResolveVolume(PracticeFeedbackCue.CushionHit, 1f);

            Assert.That(hardStrike, Is.GreaterThan(softStrike));
            Assert.That(hardStrike, Is.LessThanOrEqualTo(0.8f));
            Assert.That(ballContact, Is.LessThan(hardStrike));
            Assert.That(cushion, Is.LessThan(hardStrike));
        }

        [Test]
        public void StrikeShake_GrowsWithPowerAndRespectsMaximumOffset()
        {
            var soft = PracticeFeedbackMix.ResolveStrikeShakeOffset(0.2f, 0f);
            var hard = PracticeFeedbackMix.ResolveStrikeShakeOffset(1f, 0f);
            var overpowered = PracticeFeedbackMix.ResolveStrikeShakeOffset(2f, 0f);

            Assert.That(soft.magnitude, Is.GreaterThan(0f));
            Assert.That(hard.magnitude, Is.GreaterThan(soft.magnitude));
            Assert.That(hard.magnitude, Is.LessThanOrEqualTo(0.012f));
            Assert.That(overpowered, Is.EqualTo(hard));
            Assert.That(PracticeFeedbackMix.ResolveStrikeShakeOffset(0f, 0f), Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void StrikeShake_ReversesDirectionDecaysAndExpires()
        {
            var initial = PracticeFeedbackMix.ResolveStrikeShakeOffset(1f, 0f);
            var later = PracticeFeedbackMix.ResolveStrikeShakeOffset(1f, 0.08f);

            Assert.That(later.x, Is.LessThan(0f));
            Assert.That(later.magnitude, Is.LessThan(initial.magnitude));
            Assert.That(PracticeFeedbackMix.ResolveStrikeShakeOffset(1f, 0.16f), Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void Debouncer_RejectsBreakSpamButAllowsLaterContacts()
        {
            var debouncer = new PracticeFeedbackDebouncer();

            Assert.That(debouncer.TryAccept(PracticeFeedbackCue.BallCollision, 10f), Is.True);
            Assert.That(debouncer.TryAccept(PracticeFeedbackCue.BallCollision, 10.01f), Is.False);
            Assert.That(debouncer.TryAccept(PracticeFeedbackCue.CushionHit, 10.01f), Is.True);
            Assert.That(debouncer.TryAccept(PracticeFeedbackCue.BallCollision, 10.08f), Is.True);
        }

        [Test]
        public void HapticRamp_GivesHardStrokesALongerPattern()
        {
            Assert.That(PracticeHapticRamp.StrokePulses(0.2f), Is.EqualTo(1));
            Assert.That(PracticeHapticRamp.StrokePulses(0.79f), Is.EqualTo(1));
            Assert.That(PracticeHapticRamp.StrokePulses(0.8f), Is.EqualTo(2));
            Assert.That(PracticeHapticRamp.StrokePulses(5f), Is.EqualTo(2));
        }

        [Test]
        public void HapticSequencer_SpacesPulsesAndRateLimitsRapidPocketBursts()
        {
            var sequencer = new PracticeHapticSequencer();

            Assert.That(sequencer.Request(1, 20f), Is.True);
            Assert.That(sequencer.TryConsumePulse(20f), Is.True);
            Assert.That(sequencer.Request(1, 20.05f), Is.True);
            Assert.That(sequencer.TryConsumePulse(20.05f), Is.False);
            Assert.That(sequencer.TryConsumePulse(20f + PracticeHapticSequencer.PulseSpacingSeconds), Is.True);
            Assert.That(sequencer.PendingPulses, Is.Zero);
        }

        [Test]
        public void HapticSequencer_LetsImportantMomentsExtendButNotStackPatterns()
        {
            var sequencer = new PracticeHapticSequencer();

            Assert.That(sequencer.Request(PracticeHapticRamp.PocketPulses, 5f), Is.True);
            Assert.That(sequencer.Request(PracticeHapticRamp.RackClearedPulses, 5f), Is.True);
            Assert.That(sequencer.Request(PracticeHapticRamp.PocketPulses, 5f), Is.False);
            Assert.That(sequencer.PendingPulses, Is.EqualTo(PracticeHapticRamp.RackClearedPulses));

            var played = 0;
            for (var time = 5f; time < 6f; time += 0.01f)
            {
                if (sequencer.TryConsumePulse(time))
                {
                    played++;
                }
            }

            Assert.That(played, Is.EqualTo(PracticeHapticRamp.RackClearedPulses));
        }

        [Test]
        public void HapticSequencer_CancelDropsPendingPulses()
        {
            var sequencer = new PracticeHapticSequencer();
            sequencer.Request(PracticeHapticRamp.MiscuePulses, 1f);

            sequencer.Cancel();

            Assert.That(sequencer.PendingPulses, Is.Zero);
            Assert.That(sequencer.TryConsumePulse(2f), Is.False);
        }

        [Test]
        public void LandingState_ReportsOnlyAnAirborneToGroundedTransition()
        {
            var state = new LandingFeedbackState();

            Assert.That(state.Observe(isGrounded: true, verticalVelocity: 0f, out _), Is.False);
            Assert.That(state.Observe(isGrounded: false, verticalVelocity: -1.5f, out _), Is.False);
            Assert.That(state.Observe(isGrounded: false, verticalVelocity: -2.5f, out _), Is.False);
            Assert.That(state.Observe(isGrounded: true, verticalVelocity: -0.1f, out var intensity), Is.True);
            Assert.That(intensity, Is.GreaterThan(0.2f));
            Assert.That(state.Observe(isGrounded: true, verticalVelocity: 0f, out _), Is.False);
        }

        [TestCase(true, "Ball7", PracticeFeedbackCue.BallCollision, true)]
        [TestCase(false, "RailLongFarA", PracticeFeedbackCue.CushionHit, true)]
        [TestCase(false, "Slate", PracticeFeedbackCue.CushionHit, false)]
        public void ContactClassifier_DistinguishesBallsAndCushions(
            bool otherIsBall,
            string otherName,
            PracticeFeedbackCue expected,
            bool shouldClassify)
        {
            var classified = PracticeContactClassifier.TryClassify(otherIsBall, otherName, out var cue);

            Assert.That(classified, Is.EqualTo(shouldClassify));
            if (shouldClassify)
            {
                Assert.That(cue, Is.EqualTo(expected));
            }
        }
    }
}

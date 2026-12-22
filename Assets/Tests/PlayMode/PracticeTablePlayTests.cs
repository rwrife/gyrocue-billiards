using System.Collections;
using GyroCue.Input;
using GyroCue.Practice;
using GyroCue.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GyroCue.Tests.PlayMode
{
    /// <summary>
    /// End-to-end checks on the 3D practice table: it builds, a stroke drives the cue
    /// ball, spin behaves the way the cue applied it, and an elevated jump shot leaves
    /// the cloth.
    /// </summary>
    public sealed class PracticeTablePlayTests
    {
        private PracticeTableBuilder builder;
        private PracticeSessionController session;

        [UnitySetUp]
        public IEnumerator LoadPracticeScene()
        {
            SceneManager.LoadScene("Practice");
            yield return null;
            yield return new WaitForFixedUpdate();

            builder = Object.FindObjectOfType<PracticeTableBuilder>();
            session = builder != null ? builder.Session : null;
        }

        [UnityTearDown]
        public IEnumerator RestoreTimeScale()
        {
            Time.timeScale = 1f;
            yield return null;
        }

        [UnityTest]
        public IEnumerator PracticeScene_BuildsTableRackAndPockets()
        {
            Assert.That(builder, Is.Not.Null, "Practice scene is missing its table builder.");
            Assert.That(builder.CueBall, Is.Not.Null);
            Assert.That(builder.ObjectBalls.Count, Is.EqualTo(PracticeTableLayout.RackBallCount));
            Assert.That(builder.Pockets.Count, Is.EqualTo(6));
            Assert.That(session, Is.Not.Null);
            Assert.That(session.Phase, Is.EqualTo(PracticePhase.Aiming));
            Assert.That(Object.FindObjectOfType<RemoteCueUdpReceiver>(), Is.Not.Null);
            Assert.That(Object.FindObjectOfType<RemotePracticeCueController>(), Is.Not.Null);
            Assert.That(Object.FindObjectOfType<RemoteCueSetupPanel>(), Is.Not.Null);
            Assert.That(Object.FindObjectOfType<PracticeShellController>(), Is.Not.Null);

            var feedback = Object.FindObjectOfType<PracticeFeedbackController>();
            Assert.That(feedback, Is.Not.Null, "Practice feedback controller was not built.");
            Assert.That(feedback.AvailableCueCount, Is.EqualTo(6));
            Assert.That(
                Object.FindObjectsOfType<PracticeCollisionFeedbackReporter>().Length,
                Is.EqualTo(PracticeTableLayout.RackBallCount + 1),
                "Every ball should report ball/cushion contacts.");

            var feedbackCanvas = GameObject.Find("PracticeFeedbackVisual").GetComponent<Canvas>();
            var feedbackFlash = GameObject.Find("FeedbackFlash").GetComponent<UnityEngine.UI.Image>();
            Assert.That(feedbackCanvas.sortingOrder, Is.LessThan(0), "Feedback flash must render behind every control canvas.");
            Assert.That(feedbackFlash.raycastTarget, Is.False, "Feedback flash must not intercept touch input.");

            // Everything must start resting on the cloth, not intersecting it.
            Assert.That(
                builder.CueBall.position.y,
                Is.EqualTo(PracticeTableLayout.BallRestHeight).Within(0.002f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator PauseRejectsShots_AndRestartResetsThePracticeSession()
        {
            var shell = Object.FindObjectOfType<PracticeShellController>();
            var contactTracker = builder.CueBall.GetComponent<CueBallContactTracker>();
            Assert.That(shell, Is.Not.Null);
            Assert.That(session.TryTakeShot(new CueStrokeSample(0.5f, Vector2.zero, 8f)), Is.True);
            Assert.That(contactTracker.TryRecordContact(builder.ObjectBalls[0].GetComponent<BallIdentity>()), Is.True);
            Assert.That(session.FirstContactBallNumber, Is.EqualTo(1));
            Assert.That(session.ShotsTaken, Is.EqualTo(1));

            shell.Pause();
            yield return null;

            Assert.That(shell.IsPaused, Is.True);
            Assert.That(session.IsPaused, Is.True);
            Assert.That(RemotePracticeCueController.CanProcessFrame(session), Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(0f));
            Assert.That(session.TryTakeShot(new CueStrokeSample(0.5f, Vector2.zero, 8f)), Is.False);

            shell.RestartPractice();
            yield return null;

            Assert.That(shell.IsPaused, Is.False);
            Assert.That(session.IsPaused, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(session.Phase, Is.EqualTo(PracticePhase.Aiming));
            Assert.That(session.ShotsTaken, Is.Zero);
            Assert.That(session.BallsPocketed, Is.Zero);
            Assert.That(session.Scratches, Is.Zero);
            Assert.That(session.FirstContactBallNumber, Is.EqualTo(EightBallShotRecord.NoBall));
            Assert.That(session.BallsRemaining, Is.EqualTo(PracticeTableLayout.RackBallCount));
        }

        [UnityTest]
        public IEnumerator FeedbackSettings_PersistAndReducedModeSuppressesHaptics()
        {
            var feedback = Object.FindObjectOfType<PracticeFeedbackController>();
            var shell = Object.FindObjectOfType<PracticeShellController>();
            Assert.That(feedback, Is.Not.Null);
            Assert.That(shell, Is.Not.Null);

            feedback.SetSoundEnabled(true);
            feedback.SetHapticsEnabled(true);
            feedback.SetReducedFeedback(false);
            Assert.That(feedback.TryPulseVisual(PracticeFeedbackCue.Pocket, 1f), Is.True);
            Assert.That(feedback.CurrentVisualIntensity, Is.GreaterThan(0f));
            shell.Pause();
            shell.ToggleSound();
            shell.ToggleReducedFeedback();
            yield return null;

            Assert.That(feedback.Options.SoundEnabled, Is.False);
            Assert.That(feedback.Options.HapticsEnabled, Is.True);
            Assert.That(feedback.Options.HapticsAllowed, Is.False);
            Assert.That(feedback.CurrentVisualIntensity, Is.Zero);
            Assert.That(feedback.TryPulseVisual(PracticeFeedbackCue.Miscue, 1f), Is.False);
            Assert.That(PracticeFeedbackPreferences.Load().ReducedFeedback, Is.True);
            Assert.That(
                GameObject.Find("SoundButton").GetComponentInChildren<UnityEngine.UI.Text>().text,
                Is.EqualTo("SOUND: OFF"));
            Assert.That(
                GameObject.Find("HapticsButton").GetComponentInChildren<UnityEngine.UI.Text>().text,
                Is.EqualTo("HAPTICS: OFF (REDUCED)"));

            feedback.SetSoundEnabled(true);
            feedback.SetReducedFeedback(false);
            shell.Resume();
            yield return null;
        }

        [UnityTest]
        public IEnumerator HardStroke_PlaysATwoPulseHapticPattern()
        {
            var feedback = Object.FindObjectOfType<PracticeFeedbackController>();
            feedback.SetHapticsEnabled(true);
            feedback.SetReducedFeedback(false);
            var playedBefore = feedback.HapticPulsesPlayed;

            Assert.That(session.TryTakeShot(new CueStrokeSample(0.95f, Vector2.zero, 9f)), Is.True);
            Assert.That(feedback.PendingHapticPulses, Is.EqualTo(2));

            yield return null;
            Assert.That(feedback.HapticPulsesPlayed - playedBefore, Is.EqualTo(1));
            Assert.That(feedback.PendingHapticPulses, Is.EqualTo(1), "Second pulse must wait for spacing.");

            yield return new WaitForSecondsRealtime(PracticeHapticSequencer.PulseSpacingSeconds * 1.5f);

            // A fast break may pocket a ball and add its own pulse after the pattern.
            Assert.That(feedback.HapticPulsesPlayed - playedBefore, Is.GreaterThanOrEqualTo(2));
        }

        [UnityTest]
        public IEnumerator Pause_CancelsPendingHapticPulses()
        {
            var feedback = Object.FindObjectOfType<PracticeFeedbackController>();
            var shell = Object.FindObjectOfType<PracticeShellController>();
            feedback.SetHapticsEnabled(true);
            feedback.SetReducedFeedback(false);
            var playedBefore = feedback.HapticPulsesPlayed;

            Assert.That(session.TryTakeShot(new CueStrokeSample(0.95f, Vector2.zero, 9f)), Is.True);
            shell.Pause();
            yield return new WaitForSecondsRealtime(PracticeHapticSequencer.PulseSpacingSeconds * 3f);

            Assert.That(feedback.PendingHapticPulses, Is.Zero);
            Assert.That(feedback.HapticPulsesPlayed, Is.EqualTo(playedBefore));
            shell.Resume();
        }

        [UnityTest]
        public IEnumerator HitStop_OnlyPlaysForHardImpactsAndDoesNotOverridePauseOrReducedFeedback()
        {
            var feedback = builder.GetComponent<PracticeFeedbackController>();
            var shell = builder.GetComponent<PracticeShellController>();
            var reporter = builder.CueBall.GetComponent<PracticeCollisionFeedbackReporter>();
            var originalReduced = feedback.Options.ReducedFeedback;

            try
            {
                feedback.SetReducedFeedback(false);
                Assert.That(session.TryTakeShot(new CueStrokeSample(0.5f, Vector2.zero, 8f)), Is.True);
                reporter.TryReportContact(true, "Ball1", 1f, int.MaxValue);
                Assert.That(Time.timeScale, Is.EqualTo(1f));

                reporter.TryReportContact(true, "Ball1", 4f, int.MaxValue);
                Assert.That(Time.timeScale, Is.EqualTo(0.25f));
                feedback.SetReducedFeedback(true);
                Assert.That(Time.timeScale, Is.EqualTo(1f));
                yield return new WaitForSecondsRealtime(0.3f);

                session.RestartSession();
                Assert.That(session.TryTakeShot(new CueStrokeSample(0.5f, Vector2.zero, 8f)), Is.True);
                reporter.TryReportContact(true, "Ball1", 4f, int.MaxValue);
                Assert.That(Time.timeScale, Is.EqualTo(1f));

                feedback.SetReducedFeedback(false);
                reporter.TryReportContact(true, "Ball1", 4f, int.MaxValue);
                Assert.That(Time.timeScale, Is.EqualTo(0.25f));
                shell.Pause();
                yield return new WaitForSecondsRealtime(0.1f);
                Assert.That(Time.timeScale, Is.Zero);
            }
            finally
            {
                feedback.SetReducedFeedback(originalReduced);
                shell.Resume();
            }
        }

        [UnityTest]
        public IEnumerator HitStop_UsesPocketEntrySpeedAndExpiresInRealTime()
        {
            var feedback = builder.GetComponent<PracticeFeedbackController>();
            var originalReduced = feedback.Options.ReducedFeedback;
            var ball = builder.ObjectBalls[0];
            var pocket = builder.Pockets[0];

            try
            {
                feedback.SetReducedFeedback(false);
                Assert.That(session.TryTakeShot(new CueStrokeSample(0.1f, Vector2.zero, 2f)), Is.True);
                ball.velocity = Vector3.forward * 4f;
                pocket.SendMessage("OnTriggerEnter", ball.GetComponent<Collider>());
                Assert.That(ball.gameObject.activeSelf, Is.False);
                Assert.That(Time.timeScale, Is.EqualTo(0.25f));
                yield return new WaitForSecondsRealtime(0.12f);
                Assert.That(Time.timeScale, Is.EqualTo(1f));
            }
            finally
            {
                feedback.SetReducedFeedback(originalReduced);
            }
        }

        [UnityTest]
        public IEnumerator StrikeShake_LeavesAimUnchangedAndReducedFeedbackClearsAndSuppressesIt()
        {
            var feedback = builder.GetComponent<PracticeFeedbackController>();
            var orbit = builder.GetComponent<OrbitAimController>();
            var cameraTransform = Camera.main.transform;
            var originalOptions = feedback.Options;

            try
            {
                feedback.SetHapticsEnabled(false);
                feedback.SetReducedFeedback(false);
                yield return null;

                var basePosition = cameraTransform.position;
                var baseRotation = cameraTransform.rotation;
                var aim = orbit.AimDirection;
                var stroke = new CueStrokeSample(1f, Vector2.zero, 9f);

                Assert.That(session.TryTakeShot(stroke), Is.True);
                Assert.That(
                    Vector3.Dot(cameraTransform.position - basePosition, cameraTransform.right),
                    Is.GreaterThan(0.01f));
                Assert.That(Quaternion.Angle(cameraTransform.rotation, baseRotation), Is.LessThan(0.01f));
                Assert.That(orbit.AimDirection, Is.EqualTo(aim));

                feedback.SetReducedFeedback(true);
                Assert.That(Vector3.Distance(cameraTransform.position, basePosition), Is.LessThan(0.001f));

                session.RestartSession();
                yield return null;
                basePosition = cameraTransform.position;
                Assert.That(session.TryTakeShot(stroke), Is.True);
                Assert.That(Vector3.Distance(cameraTransform.position, basePosition), Is.LessThan(0.001f));
            }
            finally
            {
                feedback.SetReducedFeedback(originalOptions.ReducedFeedback);
                feedback.SetHapticsEnabled(originalOptions.HapticsEnabled);
            }
        }

        [UnityTest]
        public IEnumerator BallsStayOnTheTable_AndSettleAfterAShot()
        {
            var cueBall = builder.CueBall;

            Assert.That(session.TryTakeShot(new CueStrokeSample(0.9f, Vector2.zero, 9f)), Is.True);
            Assert.That(session.Phase, Is.EqualTo(PracticePhase.Simulating));

            var elapsed = 0f;
            while (elapsed < 25f && session.Phase == PracticePhase.Simulating)
            {
                elapsed += Time.deltaTime;

                Assert.That(
                    Mathf.Abs(cueBall.position.x),
                    Is.LessThan(PracticeTableLayout.HalfLength + 0.2f),
                    "Cue ball escaped down the length of the table.");
                Assert.That(
                    Mathf.Abs(cueBall.position.z),
                    Is.LessThan(PracticeTableLayout.HalfWidth + 0.2f),
                    "Cue ball escaped across the width of the table.");

                yield return null;
            }

            Assert.That(session.Phase, Is.EqualTo(PracticePhase.Aiming), $"Table never settled ({elapsed:F1}s).");
            Assert.That(session.ShotsTaken, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator DrawShot_PullsTheCueBallBackAfterContact()
        {
            // Clear the rack so only the struck ball matters. The shot runs along +X,
            // across the table's length, so the object ball does not run into a pocket
            // and re-rack the table mid-test.
            foreach (var ball in builder.ObjectBalls)
            {
                ball.gameObject.SetActive(false);
            }

            var target = builder.ObjectBalls[0];
            target.gameObject.SetActive(true);
            target.velocity = Vector3.zero;
            target.angularVelocity = Vector3.zero;
            target.position = new Vector3(0f, PracticeTableLayout.BallRestHeight, 0.15f);

            var cueBall = builder.CueBall;
            cueBall.position = new Vector3(-0.3f, PracticeTableLayout.BallRestHeight, 0.15f);
            cueBall.velocity = Vector3.zero;
            cueBall.angularVelocity = Vector3.zero;
            yield return new WaitForFixedUpdate();

            var targetStartX = target.position.x;
            var contactX = targetStartX - (PracticeTableLayout.BallRadiusMetres * 2f);

            // Hard and low on the ball: backspin should survive the short roll and pull
            // the cue ball back once it transfers its speed to the object ball.
            var strike = CueStrikeMath.Resolve(
                new CueStrike(Vector3.right, 0.85f, new Vector2(0f, -0.45f), 0f),
                PracticeTableLayout.BallRadiusMetres,
                5f);

            Assert.That(strike.AngularVelocity.z, Is.GreaterThan(0f), "Low tip should spin against the roll.");

            cueBall.velocity = strike.LinearVelocity;
            cueBall.angularVelocity = strike.AngularVelocity;

            var sawContact = false;
            var elapsed = 0f;
            while (elapsed < 5f)
            {
                elapsed += Time.deltaTime;

                if (!sawContact && target.velocity.magnitude > 0.05f)
                {
                    sawContact = true;
                }

                if (sawContact && cueBall.velocity.magnitude < 0.02f)
                {
                    break;
                }

                yield return null;
            }

            Assert.That(sawContact, Is.True, "The cue ball never reached the object ball.");
            Assert.That(
                target.position.x,
                Is.GreaterThan(targetStartX + 0.05f),
                "The object ball should have been driven forward.");
            Assert.That(
                cueBall.position.x,
                Is.LessThan(contactX),
                $"Draw failed: the cue ball settled at x={cueBall.position.x:F3}, ahead of contact at x={contactX:F3}.");
        }

        [UnityTest]
        public IEnumerator ElevatedHighStrike_LiftsTheCueBallOffTheCloth()
        {
            foreach (var ball in builder.ObjectBalls)
            {
                ball.gameObject.SetActive(false);
            }

            var cueBall = builder.CueBall;
            cueBall.position = new Vector3(-0.5f, PracticeTableLayout.BallRestHeight, 0f);
            cueBall.velocity = Vector3.zero;
            cueBall.angularVelocity = Vector3.zero;
            yield return new WaitForFixedUpdate();

            var strike = CueStrikeMath.Resolve(
                new CueStrike(Vector3.forward, 1f, new Vector2(0f, 0.45f), 50f),
                PracticeTableLayout.BallRadiusMetres,
                5f);
            Assert.That(strike.IsAirborne, Is.True);

            cueBall.velocity = strike.LinearVelocity;
            cueBall.angularVelocity = strike.AngularVelocity;

            var peakHeight = cueBall.position.y;
            var elapsed = 0f;
            while (elapsed < 2f)
            {
                elapsed += Time.deltaTime;
                peakHeight = Mathf.Max(peakHeight, cueBall.position.y);
                yield return null;
            }

            var clearance = peakHeight - PracticeTableLayout.BallRestHeight;
            Assert.That(
                clearance,
                Is.GreaterThan(PracticeTableLayout.BallRadiusMetres),
                $"Jump shot only cleared {clearance * 1000f:F0}mm; it should clear a ball radius.");
            Assert.That(
                cueBall.position.y,
                Is.LessThan(PracticeTableLayout.BallRestHeight + 0.01f),
                "The ball should have landed again.");
        }

        [UnityTest]
        public IEnumerator PocketingTheCueBall_CountsAScratchAndSpotsIt()
        {
            var cueBall = builder.CueBall;
            var pocket = PracticeTableLayout.PocketCentres()[0];

            cueBall.position = new Vector3(pocket.x + 0.25f, PracticeTableLayout.BallRestHeight, pocket.z + 0.25f);
            cueBall.velocity = Vector3.zero;
            yield return new WaitForFixedUpdate();

            cueBall.velocity = (new Vector3(pocket.x, PracticeTableLayout.BallRestHeight, pocket.z) - cueBall.position).normalized * 1.5f;

            var elapsed = 0f;
            while (elapsed < 4f && session.Scratches == 0)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            Assert.That(session.Scratches, Is.EqualTo(1), "The cue ball never dropped.");
            Assert.That(
                Vector3.Distance(cueBall.position, PracticeTableLayout.CueBallSpot),
                Is.LessThan(0.02f),
                "A scratch should spot the cue ball back on the head half.");
        }
    }
}

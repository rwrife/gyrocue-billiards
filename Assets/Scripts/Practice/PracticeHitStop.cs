using System.Collections.Generic;
using UnityEngine;

namespace GyroCue.Practice
{
    [DisallowMultipleComponent]
    public sealed class PracticeHitStop : MonoBehaviour
    {
        private const float ImpactThreshold = 0.8f;
        private const float Duration = 0.055f;
        private const float Cooldown = 0.25f;
        private const float ScaleMultiplier = 0.25f;

        private PracticeSessionController session;
        private PracticeFeedbackController feedback;
        private IReadOnlyList<Rigidbody> balls;
        private IReadOnlyList<PracticePocket> pockets;
        private float originalScale;
        private float appliedScale;
        private float endTime;
        private float nextAllowedTime;
        private bool active;

        internal void Configure(
            PracticeSessionController practiceSession,
            PracticeFeedbackController practiceFeedback,
            IReadOnlyList<Rigidbody> feedbackBalls,
            IReadOnlyList<PracticePocket> practicePockets)
        {
            session = practiceSession;
            feedback = practiceFeedback;
            balls = feedbackBalls;
            pockets = practicePockets;
            session.SessionStateChanged += CancelIfUnavailable;
            feedback.OptionsChanged += CancelIfUnavailable;

            foreach (var ball in balls)
            {
                ball.GetComponent<PracticeCollisionFeedbackReporter>().ContactFeedback += HandleContact;
            }

            foreach (var pocket in pockets)
            {
                pocket.BallPocketedAtSpeed += HandlePocket;
            }
        }

        private void HandleContact(PracticeFeedbackCue cue, float intensity)
        {
            if (cue == PracticeFeedbackCue.BallCollision)
            {
                TryStart(intensity);
            }
        }

        private void HandlePocket(float speed)
        {
            TryStart(speed / PracticeCollisionFeedbackReporter.FullIntensitySpeed);
        }

        private bool CanPlay => isActiveAndEnabled && feedback.Options.NonessentialVisualFeedbackAllowed &&
                                !session.IsPaused && session.Phase == PracticePhase.Simulating;

        private void TryStart(float intensity)
        {
            var now = Time.unscaledTime;
            if (intensity < ImpactThreshold || !CanPlay || active || now < nextAllowedTime ||
                Time.timeScale <= 0f)
            {
                return;
            }

            originalScale = Time.timeScale;
            appliedScale = originalScale * ScaleMultiplier;
            endTime = now + Duration;
            nextAllowedTime = now + Cooldown;
            active = true;
            Time.timeScale = appliedScale;
        }

        private void Update()
        {
            if (active && (Time.unscaledTime >= endTime || Time.timeScale != appliedScale))
            {
                Stop();
            }
        }

        private void CancelIfUnavailable()
        {
            if (!CanPlay)
            {
                Stop();
            }
        }

        private void Stop()
        {
            if (!active)
            {
                return;
            }

            active = false;
            if (Time.timeScale == appliedScale)
            {
                Time.timeScale = originalScale;
            }
        }

        private void OnDisable() => Stop();

        private void OnDestroy()
        {
            if (session != null)
            {
                session.SessionStateChanged -= CancelIfUnavailable;
            }

            if (feedback != null)
            {
                feedback.OptionsChanged -= CancelIfUnavailable;
            }
            if (balls != null)
            {
                foreach (var ball in balls)
                {
                    if (ball != null)
                    {
                        var reporter = ball.GetComponent<PracticeCollisionFeedbackReporter>();
                        if (reporter != null)
                        {
                            reporter.ContactFeedback -= HandleContact;
                        }
                    }
                }
            }

            if (pockets != null)
            {
                foreach (var pocket in pockets)
                {
                    if (pocket != null)
                    {
                        pocket.BallPocketedAtSpeed -= HandlePocket;
                    }
                }
            }
        }
    }
}

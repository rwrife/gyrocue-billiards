using System;
using UnityEngine;

namespace GyroCue.Practice
{
    /// <summary>
    /// A pocket mouth. Reports balls whose centre drops inside it.
    /// </summary>
    [RequireComponent(typeof(SphereCollider))]
    public sealed class PracticePocket : MonoBehaviour
    {
        public event Action<Rigidbody, PracticePocket> BallEntered;
        internal event Action<float> BallPocketedAtSpeed;

        private void OnTriggerEnter(Collider other)
        {
            var body = other.attachedRigidbody;
            if (body != null)
            {
                // Session listeners can stop or re-spot the ball.
                var speed = body.velocity.magnitude;
                BallEntered?.Invoke(body, this);
                BallPocketedAtSpeed?.Invoke(speed);
            }
        }
    }
}

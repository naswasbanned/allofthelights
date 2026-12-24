using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Uncanny backward-ticking wall clock for Act 5 Floor 26 (Endless Red Waiting Room).
    /// Smoothly ticks second, minute, and hour hands COUNTER-CLOCKWISE with subtle quartz jerks.
    /// Zero allocations, zero real-time lights.
    /// </summary>
    public class UncannyBackwardClock : MonoBehaviour
    {
        [SerializeField] private Transform hourHand;
        [SerializeField] private Transform minuteHand;
        [SerializeField] private Transform secondHand;
        [SerializeField] private float speedMultiplier = 1.6f;
        [SerializeField] private float phaseOffsetSeconds = 0f;

        private float _elapsed;

        public void Configure(Transform hour, Transform minute, Transform second, float speed = 1.6f, float phase = 0f)
        {
            hourHand = hour;
            minuteHand = minute;
            secondHand = second;
            speedMultiplier = speed;
            phaseOffsetSeconds = phase;
        }

        private void Start()
        {
            _elapsed = phaseOffsetSeconds;
        }

        private void Update()
        {
            _elapsed += Time.deltaTime * speedMultiplier;
            // Counter-clockwise tick in local Z (stepped second hand for unsettling mechanical pulse!)
            float secStep = Mathf.Floor(_elapsed) + Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((_elapsed - Mathf.Floor(_elapsed)) * 8f));
            float secAngle = secStep * 6f;       // +Z = counter-clockwise when viewing front (-Z)
            float minAngle = (_elapsed / 60f) * 6f;
            float hrAngle = (_elapsed / 720f) * 30f;

            if (secondHand != null) secondHand.localRotation = Quaternion.Euler(0f, 0f, secAngle);
            if (minuteHand != null) minuteHand.localRotation = Quaternion.Euler(0f, 0f, minAngle);
            if (hourHand != null) hourHand.localRotation = Quaternion.Euler(0f, 0f, hrAngle);
        }
    }
}

using System.Collections;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Act 3 (Floor 12 & Floor 13) Pulled Switch Twist:
    /// When the player tries to press [E] on an armed switch, an unseen force physically drags/slides
    /// the switch along its mounting wall 2-3 times (probing solid wall backing via raycasts so it
    /// never slides into doorways, open air, or props) before finally letting the player flip it OFF.
    /// </summary>
    [RequireComponent(typeof(LightSwitch))]
    public class PulledLightSwitch : MonoBehaviour
    {
        [SerializeField] private int pullsRemaining = 2;
        [SerializeField] private float minSlideDistance = 0.70f;
        [SerializeField] private float maxSlideDistance = 1.35f;
        [SerializeField] private float slideDuration = 0.28f;

        private LightSwitch _sw;
        private bool _isSliding;
        private int _lastDirSign = 1;
        private int _envMask = ~0;

        public bool HasPullsRemaining => pullsRemaining > 0;

        public void Configure(int pullCount)
        {
            pullsRemaining = Mathf.Clamp(pullCount, 1, 4);
            _lastDirSign = Random.value > 0.5f ? 1 : -1;
        }

        public void ForceClearPulls()
        {
            pullsRemaining = 0;
            StopAllCoroutines();
            _isSliding = false;
            if (_sw == null) _sw = GetComponent<LightSwitch>();
            _sw?.SetInteractLocked(false);
        }

        private void Awake()
        {
            _sw = GetComponent<LightSwitch>();
            int vmLayer = LayerMask.NameToLayer("Viewmodel");
            int playerLayer = LayerMask.NameToLayer("Player");
            if (vmLayer >= 0) _envMask &= ~(1 << vmLayer);
            if (playerLayer >= 0) _envMask &= ~(1 << playerLayer);
            _envMask &= ~(1 << 2); // Ignore Raycast
        }

        private void OnEnable()
        {
            if (_sw == null) _sw = GetComponent<LightSwitch>();
            if (_sw != null) _sw.OnBeforeInteract += HandleBeforeInteract;
        }

        private void OnDisable()
        {
            if (_sw != null) _sw.OnBeforeInteract -= HandleBeforeInteract;
        }

        private bool HandleBeforeInteract(LightSwitch sw)
        {
            if (_isSliding || pullsRemaining <= 0) return false;

            if (!TryFindWallSlideTarget(out Vector3 targetWorldPos))
            {
                // Safety fallback: if somehow completely boxed in, allow flipping instead of softlocking!
                pullsRemaining = 0;
                return false;
            }

            pullsRemaining--;
            StartCoroutine(SlideAlongWallRoutine(targetWorldPos));
            return true; // Intercept this press — player watches the switch get yanked away!
        }

        private bool TryFindWallSlideTarget(out Vector3 bestWorldPos)
        {
            Vector3 origin = transform.position;
            Vector3 outward = transform.forward;
            outward.y = 0f;
            if (outward.sqrMagnitude < 0.01f) outward = transform.forward;
            outward.Normalize();

            Vector3 tangent = Vector3.Cross(Vector3.up, outward).normalized;
            int firstSign = -_lastDirSign; // Alternate directions when possible for creepy tug-of-war feel

            // 1. Try horizontal wall slide along +tangent / -tangent (staying flush on solid wall backing!)
            for (int attempt = 0; attempt < 2; attempt++)
            {
                int sign = attempt == 0 ? firstSign : -firstSign;
                Vector3 dir = tangent * sign;
                float bestDist = ProbeValidSlideDistance(origin, outward, dir, maxSlideDistance);
                if (bestDist >= minSlideDistance)
                {
                    _lastDirSign = sign;
                    bestWorldPos = origin + dir * bestDist;
                    return true;
                }
            }

            // 2. Fallback for narrow pillars: pull vertically UP or DOWN within comfortable player reach [1.10m .. 1.82m]
            float curY = origin.y;
            float[] yCandidates = curY < 1.48f ? new[] { 1.76f, 1.14f } : new[] { 1.14f, 1.76f };
            foreach (float ty in yCandidates)
            {
                if (Mathf.Abs(ty - curY) < 0.25f) continue;
                Vector3 cand = new Vector3(origin.x, ty, origin.z);
                if (HasSolidWallBacking(cand, outward))
                {
                    bestWorldPos = cand;
                    return true;
                }
            }

            bestWorldPos = origin;
            return false;
        }

        private float ProbeValidSlideDistance(Vector3 origin, Vector3 outward, Vector3 slideDir, float maxDist)
        {
            float validDist = 0f;
            const float step = 0.22f;
            for (float d = step; d <= maxDist + 0.01f; d += step)
            {
                Vector3 cand = origin + slideDir * d;
                // Check continuous obstacle clearance in front of the wall along the slide path
                if (Physics.SphereCast(origin + outward * 0.09f, 0.11f, slideDir, out _, d, _envMask, QueryTriggerInteraction.Ignore))
                    break;
                // Ensure solid non-glass wall backing exists right behind this point
                if (!HasSolidWallBacking(cand, outward))
                    break;
                // Ensure walkable floor exists 0.80m in front so player can still walk up & reach it
                if (!Physics.Raycast(cand + outward * 0.80f + Vector3.up * 0.25f, Vector3.down, 2.4f, _envMask, QueryTriggerInteraction.Ignore))
                    break;

                validDist = d;
            }
            return validDist;
        }

        private bool HasSolidWallBacking(Vector3 switchPos, Vector3 outward)
        {
            if (!Physics.Raycast(switchPos + outward * 0.04f, -outward, out RaycastHit hit, 0.28f, _envMask, QueryTriggerInteraction.Ignore))
                return false;
            string n = hit.collider != null ? hit.collider.gameObject.name : "";
            if (n.Contains("Glass") || n.Contains("Door")) return false;
            return true;
        }

        private IEnumerator SlideAlongWallRoutine(Vector3 targetWorldPos)
        {
            _isSliding = true;
            _sw.SetInteractLocked(true);

            Vector3 startPos = transform.position;
            ProceduralAudioBank.PlaySwitchPullDrag(startPos);

            float elapsed = 0f;
            while (elapsed < slideDuration)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / slideDuration);
                // Sharp initial yank then gritty deceleration
                float ease = 1f - Mathf.Pow(1f - u, 3f);
                Vector3 pos = Vector3.Lerp(startPos, targetWorldPos, ease);
                // Subtle struggle jitter on the visual while sliding + flickering emerald LED
                float jitter = Mathf.Sin(elapsed * 75f) * 0.012f * (1f - u);
                transform.position = pos + Vector3.up * jitter;
                _sw.SetSubtlePulse(Vector3.zero, (Mathf.Sin(elapsed * 95f) > 0f) ? 1.55f : 0.25f);
                yield return null;
            }

            transform.position = targetWorldPos;
            _sw.SetSubtlePulse(Vector3.zero, 1.0f);
            yield return new WaitForSeconds(0.08f);
            _sw.SetInteractLocked(false);
            _isSliding = false;
        }
    }
}

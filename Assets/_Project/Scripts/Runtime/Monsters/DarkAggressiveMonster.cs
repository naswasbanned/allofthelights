using System.Collections.Generic;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// MON-02 (Dark-Aggressive Monster):
    /// Calm/dormant while the floor is brightly lit; grows increasingly restless and aggressive
    /// as the player turns off more light switches ("membawa feel tidak nyaman saat makin banyak lampu mati").
    /// Uses waypoint patrol + direct wall-aware pursuit, respects Elevator safe zone,
    /// and uses zero unshadowed lights (emissive eyes only -> 100% LightLeakAuditor compliant).
    /// </summary>
    public class DarkAggressiveMonster : MonoBehaviour
    {
        [Header("Behavior Mode")]
        [Tooltip("If true (Floor 6 tease), stalks silently at a distance and vanishes into dark corridors without killing.")]
        [SerializeField] private bool teaseOnly = false;
        [SerializeField] private float basePatrolSpeed = 1.6f;
        [SerializeField] private float maxHuntSpeed = 4.65f;
        [SerializeField] private float killDistance = 1.35f;
        [SerializeField] private float detectRadiusDark = 14.5f;
        [SerializeField] private float teaseRetreatDistance = 6.2f;

        [Header("Waypoints & Visuals")]
        [SerializeField] private List<Vector3> localWaypoints = new List<Vector3>();
        [SerializeField] private Transform headTransform;
        [SerializeField] private Renderer leftEye;
        [SerializeField] private Renderer rightEye;

        private int _wpIndex;
        private float _aggression; // 0 = lit/calm, 1 = pitch dark/relentless
        private float _stepAudioTimer;
        private bool _spottedNotified;
        private bool _teaseDismissed;
        private MaterialPropertyBlock _eyeMpb;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public float CurrentAggression => _aggression;

        public void Configure(List<Vector3> waypoints, Transform head, Renderer eyeL, Renderer eyeR, bool isTeaseOnly, float maxSpeed = 4.65f)
        {
            localWaypoints = waypoints ?? new List<Vector3>();
            headTransform = head;
            leftEye = eyeL;
            rightEye = eyeR;
            teaseOnly = isTeaseOnly;
            maxHuntSpeed = maxSpeed;
        }

        private void Awake()
        {
            _eyeMpb = new MaterialPropertyBlock();
            UpdateEyeGlow(0.35f);
        }

        private void Update()
        {
            var glm = GameLoopManager.Instance;
            if (glm == null || glm.Player == null) return;
            if (glm.CurrentPhase == FloorPhase.Dead || glm.CurrentPhase == FloorPhase.Escaped || glm.CurrentPhase == FloorPhase.Riding)
                return;

            // Darkness ratio directly drives aggression (0 -> 1 as lights turn off)
            float darkRatio = glm.TotalSwitches > 0
                ? Mathf.Clamp01(glm.SwitchedOffCount / (float)glm.TotalSwitches)
                : 0.5f;
            _aggression = Mathf.MoveTowards(_aggression, darkRatio, Time.deltaTime * 0.45f);

            UpdateEyeGlow(Mathf.Lerp(0.25f, 3.2f, _aggression));

            // Subtle uncanny head twitching that worsens as darkness grows
            if (headTransform != null)
            {
                float twitch = Mathf.Sin(Time.time * (2.5f + _aggression * 14f)) * (4f + _aggression * 14f);
                headTransform.localRotation = Quaternion.Euler(0f, 0f, twitch);
            }

            if (_teaseDismissed)
                return;

            // Stay dormant until at least 2 switches are flipped (so lit start feels deceptive)
            if (glm.SwitchedOffCount < 2)
                return;

            Vector3 playerPos = glm.Player.transform.position;
            Vector3 myPos = transform.position;
            Vector3 flatToPlayer = new Vector3(playerPos.x - myPos.x, 0f, playerPos.z - myPos.z);
            float distToPlayer = flatToPlayer.magnitude;

            // Notify narrator once when player catches sight of MON-02
            if (!_spottedNotified && distToPlayer < 13.5f && HasClearLineTo(playerPos))
            {
                _spottedNotified = true;
                glm.Narrator?.Trigger(NarratorTrigger.MonsterSpotted);
            }

            if (teaseOnly)
            {
                UpdateTeaseBehavior(playerPos, flatToPlayer, distToPlayer);
                return;
            }

            // Never enter the Elevator cabin safe zone (X < -13.4 near Z = -6)
            bool playerSafeInElevator = playerPos.x < -13.7f && Mathf.Abs(playerPos.z + 6.0f) < 2.2f;

            bool shouldHunt = !playerSafeInElevator && _aggression >= 0.32f &&
                (distToPlayer <= Mathf.Lerp(7.5f, detectRadiusDark, _aggression) && HasClearLineTo(playerPos)
                 || _aggression >= 0.78f);

            if (shouldHunt)
            {
                float speed = Mathf.Lerp(basePatrolSpeed + 0.8f, maxHuntSpeed, _aggression);
                MoveTowardsFlat(playerPos, speed, avoidElevatorCabin: true);

                if (distToPlayer <= killDistance && !playerSafeInElevator)
                {
                    ProceduralAudioBank.PlayVentRelease(transform.position);
                    glm.TriggerPlayerDeath();
                }
            }
            else
            {
                PatrolWaypoints(Mathf.Lerp(basePatrolSpeed, basePatrolSpeed * 1.65f, _aggression));
            }
        }

        private void UpdateTeaseBehavior(Vector3 playerPos, Vector3 flatToPlayer, float distToPlayer)
        {
            // Face the player menacingly from down the corridor; vanish into shadows if player gets close!
            if (flatToPlayer.sqrMagnitude > 0.05f)
            {
                Quaternion look = Quaternion.LookRotation(flatToPlayer.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, Time.deltaTime * 4f);
            }

            if (distToPlayer < teaseRetreatDistance)
            {
                // Retreat away from player then fade out into darkness
                MoveTowardsFlat(transform.position - flatToPlayer.normalized * 5f, 4.2f, avoidElevatorCabin: true);
                if (distToPlayer < 4.2f)
                {
                    _teaseDismissed = true;
                    gameObject.SetActive(false);
                }
            }
        }

        private void PatrolWaypoints(float speed)
        {
            if (localWaypoints == null || localWaypoints.Count == 0) return;

            Transform parent = transform.parent;
            Vector3 targetWorld = parent != null ? parent.TransformPoint(localWaypoints[_wpIndex]) : localWaypoints[_wpIndex];
            targetWorld.y = transform.position.y;

            if (Vector3.Distance(transform.position, targetWorld) < 0.65f)
            {
                _wpIndex = (_wpIndex + 1) % localWaypoints.Count;
                return;
            }

            MoveTowardsFlat(targetWorld, speed, avoidElevatorCabin: true);
        }

        private void MoveTowardsFlat(Vector3 targetWorld, float speed, bool avoidElevatorCabin)
        {
            Vector3 pos = transform.position;
            Vector3 dir = new Vector3(targetWorld.x - pos.x, 0f, targetWorld.z - pos.z);
            if (dir.sqrMagnitude < 0.002f) return;
            dir.Normalize();

            // Simple obstacle slide so MON-02 glides cleanly around office dividers/walls
            Vector3 origin = pos + Vector3.up * 1.1f;
            float probeDist = 0.72f;
            Vector3 moveDir = dir;

            if (Physics.Raycast(origin, dir, out RaycastHit hit, probeDist, ~0, QueryTriggerInteraction.Ignore))
            {
                // If hitting a closed door while highly aggressive, force it open slightly delayed; else slide along wall
                var door = hit.collider.GetComponentInParent<DoorController>();
                if (door != null && !door.IsOpen && _aggression >= 0.55f)
                {
                    door.Interact(gameObject);
                }
                else
                {
                    Vector3 slide = Vector3.ProjectOnPlane(dir, hit.normal);
                    if (slide.sqrMagnitude > 0.01f)
                        moveDir = slide.normalized;
                    else
                    {
                        // Advance waypoint if stuck during patrol
                        if (localWaypoints.Count > 0)
                            _wpIndex = (_wpIndex + 1) % localWaypoints.Count;
                        return;
                    }
                }
            }

            Vector3 nextPos = pos + moveDir * (speed * Time.deltaTime);
            if (avoidElevatorCabin && nextPos.x < -13.3f && Mathf.Abs(nextPos.z + 6.0f) < 2.2f)
                nextPos.x = -13.3f;

            transform.position = nextPos;
            Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 7f);

            // Subtle heavy footsteps as monster moves
            _stepAudioTimer -= Time.deltaTime;
            if (_stepAudioTimer <= 0f)
            {
                _stepAudioTimer = Mathf.Lerp(0.75f, 0.36f, _aggression);
                ProceduralAudioBank.PlayFootstep(transform.position, Mathf.Lerp(0.35f, 0.78f, _aggression), 0.72f);
            }
        }

        private bool HasClearLineTo(Vector3 playerPos)
        {
            Vector3 origin = transform.position + Vector3.up * 1.55f;
            Vector3 target = playerPos + Vector3.up * 1.45f;
            Vector3 delta = target - origin;
            float dist = delta.magnitude;
            if (dist < 0.2f) return true;

            if (Physics.Raycast(origin, delta / dist, out RaycastHit hit, dist, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.CompareTag("Player")) return true;
                return false;
            }
            return true;
        }

        private void UpdateEyeGlow(float intensity)
        {
            if (_eyeMpb == null) _eyeMpb = new MaterialPropertyBlock();
            _eyeMpb.SetColor(BaseColorId, ArtPalette.MonsterEyeGlow);
            _eyeMpb.SetColor(EmissionColorId, ArtPalette.MonsterEyeGlow * intensity);
            if (leftEye != null) leftEye.SetPropertyBlock(_eyeMpb);
            if (rightEye != null) rightEye.SetPropertyBlock(_eyeMpb);
        }
    }
}

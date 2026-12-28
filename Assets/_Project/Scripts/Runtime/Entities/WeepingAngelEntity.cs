using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Act 3 Gothic Weeping Angel Mannequin Entity ("The Dark" faction).
    /// Locked gameplay rules & cues (#1-#3):
    /// - 2B: Frozen whenever illuminated by a lit ceiling LightZone.
    /// - 2D: In darkened areas, ONLY frozen when inside player's camera frustum + unobstructed LOS
    ///       AND illuminated by the player's active Flashlight beam (turning off flashlight lets it move!).
    /// - Cue #1 (Movement): Rapid agile porcelain-slate taps + dry brass hinge creak + initial ceramic scrape while moving.
    /// - Cue #2 (Freeze Lock): Instant 0ms hard-cut of movement audio + crisp ceramic/brass lock "KLAK!" when frozen by light/flashlight.
    /// - Cue #3 (Visual): 2-Stage unobserved pose swap (Weeping covering face when far -> Open-hand predatory lunge when < 4.8m!)
    ///                    + subtle settling matte ash-dust puff at feet when caught stopping!
    /// - Elevator Cabin is 100% Safe Zone; supports closing-elevator-door dramatic approach.
    /// - Floor 11 Intro Beat: glides right->left in front of the lift as doors open, then hard-cut freezes.
    /// - 3A Death: snaps to Lunge pose + instant camera whip + head-twist/neck-snap ("kretek") roll & SFX -> "You looked away."
    /// </summary>
    public class WeepingAngelEntity : MonoBehaviour
    {
        [Header("Movement & Detection")]
        [SerializeField] private float patrolMoveSpeed = 3.9f;
        [SerializeField] private float escapeMoveSpeed = 4.7f;
        [SerializeField] private float killDistance = 1.35f;
        [SerializeField] private float bodyRadius = 0.34f;
        [SerializeField] private float doorPushDelay = 2.1f;

        [Header("2-Stage Pose & Dust Visual Cues (#3)")]
        [SerializeField] private GameObject visualWeeping;
        [SerializeField] private GameObject visualLunge;
        [SerializeField] private ParticleSystem footDustParticles;
        [SerializeField] private float lungeSwitchDistance = 4.8f;

        [Header("Floor 11 Opening Intro Beat")]
        [SerializeField] private bool playIntroGlideOnArrival;
        [SerializeField] private Vector3 introStartLocalPos;
        [SerializeField] private Vector3 introEndLocalPos;
        [SerializeField] private float introGlideDuration = 0.92f;

        private readonly List<LightZone> _floorLightZones = new List<LightZone>();
        private readonly List<Light> _cachedZoneLights = new List<Light>();
        private readonly Dictionary<Light, LightZone> _lightToZone = new Dictionary<Light, LightZone>();
        private readonly List<DoorController> _floorDoors = new List<DoorController>();
        private Collider[] _ownColliders;
        private AudioSource _moveAudioSource;
        private int _losMask = ~0;

        private bool _isFrozen = true;
        private bool _wasMoving;
        private bool _isInLungePose;
        private bool _isKilling;
        private bool _introActive;
        private bool _introDone;
        private float _introTimer;
        private float _dustTrailTimer;
        private float _doorPushTimer;
        private DoorController _pushingDoor;
        private bool _closingDramaTriggered;
        private float _closingDramaTimer;
        private bool _inCutsceneCameo;
        private bool _sealedBehindDoor;

        private static bool _anyAngelKilling;

        public bool IsFrozen => _isFrozen;
        public bool IsInLungePose => _isInLungePose;

        /// <summary>
        /// Floor 13 Exit Stairs Climax (Option A — Door-Slam Cameo):
        /// Temporarily hands movement/pose control to AbyssCutsceneTrigger so she charges through
        /// the boiling fog in Pose 2 right up to the slamming steel fire door with zero unfair death.
        /// </summary>
        public void BeginCutsceneCameo(Vector3 startWorldPos, Vector3 faceTargetWorldPos)
        {
            _inCutsceneCameo = true;
            _isFrozen = false;
            _wasMoving = false;
            _introActive = false;
            gameObject.SetActive(true);
            ApplyPoseImmediate(lunge: true);
            transform.position = startWorldPos;
            Vector3 look = faceTargetWorldPos - startWorldPos;
            look.y = 0f;
            if (look.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(look.normalized, Vector3.up);
        }

        public void UpdateCutsceneCameo(Vector3 worldPos, Vector3 faceTargetWorldPos, bool playStepAudio)
        {
            if (!_inCutsceneCameo) return;
            transform.position = worldPos;
            Vector3 look = faceTargetWorldPos - worldPos;
            look.y = 0f;
            if (look.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(look.normalized, Vector3.up);

            if (playStepAudio)
                StartOrUpdateMovementCues(isEscape: true, distToPlayer: 2.8f);
            else
                StopMovementAudioHardCut(playLockClick: false, emitStopDust: false);
        }

        public void EndCutsceneCameo(bool playFreezeLock = false, bool stayLockedOut = false)
        {
            _inCutsceneCameo = false;
            _sealedBehindDoor = stayLockedOut;
            _isFrozen = true;
            _wasMoving = false;
            StopMovementAudioHardCut(playLockClick: playFreezeLock, emitStopDust: true);
        }

        public void ConfigureIntroGlide(Vector3 startLocalPos, Vector3 endLocalPos, float duration = 0.92f)
        {
            playIntroGlideOnArrival = true;
            introStartLocalPos = startLocalPos;
            introEndLocalPos = endLocalPos;
            introGlideDuration = Mathf.Max(0.35f, duration);
        }

        public void ConfigureVisuals(GameObject weepingGo, GameObject lungeGo, ParticleSystem dustFx)
        {
            visualWeeping = weepingGo;
            visualLunge = lungeGo;
            footDustParticles = dustFx;
            ApplyPoseImmediate(lunge: false);
        }

        private void Awake()
        {
            _ownColliders = GetComponentsInChildren<Collider>(true);
            int vmLayer = LayerMask.NameToLayer("Viewmodel");
            int playerLayer = LayerMask.NameToLayer("Player");
            if (vmLayer >= 0) _losMask &= ~(1 << vmLayer);
            if (playerLayer >= 0) _losMask &= ~(1 << playerLayer);
            _losMask &= ~(1 << 2); // Ignore Raycast

            // Fallback lookup if instantiated before ConfigureVisuals
            if (visualWeeping == null)
            {
                var t = transform.Find("Visual_Weeping") ?? transform.Find("Visual");
                if (t != null) visualWeeping = t.gameObject;
            }
            if (visualLunge == null)
            {
                var t = transform.Find("Visual_Lunge");
                if (t != null) visualLunge = t.gameObject;
            }
            if (footDustParticles == null)
                footDustParticles = GetComponentInChildren<ParticleSystem>(true);

            // Dedicated spatial 3D movement AudioSource so we can execute an EXACT 0ms hard-cut on freeze!
            _moveAudioSource = gameObject.AddComponent<AudioSource>();
            _moveAudioSource.clip = ProceduralAudioBank.GetWeepingMoveLoopClip();
            _moveAudioSource.loop = true;
            _moveAudioSource.playOnAwake = false;
            _moveAudioSource.spatialBlend = 1f;
            _moveAudioSource.rolloffMode = AudioRolloffMode.Logarithmic;
            _moveAudioSource.minDistance = 1.6f;
            _moveAudioSource.maxDistance = 20f;
            _moveAudioSource.volume = 0f;

            ApplyPoseImmediate(lunge: false);
        }

        private void OnEnable()
        {
            _anyAngelKilling = false;
            _isKilling = false;
            _wasMoving = false;
            _inCutsceneCameo = false;
            _sealedBehindDoor = false;
            _closingDramaTriggered = false;
            _doorPushTimer = 0f;
            _pushingDoor = null;
            ApplyPoseImmediate(lunge: false);
            StopMovementAudioHardCut(playLockClick: false, emitStopDust: false);

            CacheFloorEnvironment();

            if (playIntroGlideOnArrival && !_introDone)
            {
                transform.localPosition = introStartLocalPos;
                Vector3 dir = introEndLocalPos - introStartLocalPos;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.001f)
                    transform.localRotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
                _introActive = true;
                _introTimer = 0f;
            }
        }

        private void OnDisable()
        {
            StopMovementAudioHardCut(playLockClick: false, emitStopDust: false);
            if (_isKilling)
            {
                _isKilling = false;
                _anyAngelKilling = false;
            }
        }

        private void CacheFloorEnvironment()
        {
            _floorLightZones.Clear();
            _cachedZoneLights.Clear();
            _lightToZone.Clear();
            _floorDoors.Clear();

            Transform floorRoot = transform.root;
            if (floorRoot == null) return;

            var zones = floorRoot.GetComponentsInChildren<LightZone>(true);
            for (int i = 0; i < zones.Length; i++)
            {
                var z = zones[i];
                if (z == null) continue;
                _floorLightZones.Add(z);
                var lights = z.GetComponentsInChildren<Light>(true);
                for (int j = 0; j < lights.Length; j++)
                {
                    var l = lights[j];
                    if (l == null) continue;
                    _cachedZoneLights.Add(l);
                    _lightToZone[l] = z;
                }
            }

            var doors = floorRoot.GetComponentsInChildren<DoorController>(true);
            for (int i = 0; i < doors.Length; i++)
                if (doors[i] != null) _floorDoors.Add(doors[i]);
        }

        private void Update()
        {
            if (_inCutsceneCameo || _sealedBehindDoor) return;

            if (_isKilling || _anyAngelKilling)
            {
                StopMovementAudioHardCut(playLockClick: false, emitStopDust: false);
                return;
            }

            var glm = GameLoopManager.Instance;
            if (glm == null || glm.IsInMainMenu || glm.Player == null || glm.Player.IsInCutscene)
            {
                StopMovementAudioHardCut(playLockClick: false, emitStopDust: false);
                _wasMoving = false;
                return;
            }

            // Floor 11 Opening Intro Reveal Beat: glides right->left in front of the lift then 0ms hard-cut freezes!
            if (_introActive)
            {
                UpdateIntroGlideBeat(glm);
                return;
            }

            // Dramatic presence outside closing exit elevator doors during floor departure
            if (glm.Elevator != null && glm.Elevator.IsClosing && glm.CurrentPhase == FloorPhase.Riding)
            {
                UpdateClosingElevatorDrama(glm);
                return;
            }

            if (glm.CurrentPhase != FloorPhase.Patrol && glm.CurrentPhase != FloorPhase.Escape)
            {
                SetFrozenState(true, playLockIfWasMoving: false);
                return;
            }

            // 1. Rule 2B: Frozen if illuminated by any lit ceiling LightZone
            if (IsIlluminatedByCeilingLight())
            {
                SetFrozenState(true, playLockIfWasMoving: true);
                _doorPushTimer = 0f;
                return;
            }

            // 2. Rule 2D: In darkness, frozen ONLY when inside player camera frustum + clear LOS + active Flashlight beam!
            if (IsFrozenByPlayerFlashlightGaze(glm))
            {
                SetFrozenState(true, playLockIfWasMoving: true);
                _doorPushTimer = 0f;
                return;
            }

            // Unobserved in the dark -> stalk toward the player!
            _isFrozen = false;
            UpdateUnobservedStalking(glm);
        }

        private void SetFrozenState(bool frozen, bool playLockIfWasMoving)
        {
            _isFrozen = frozen;
            if (frozen)
            {
                bool shouldLock = playLockIfWasMoving && _wasMoving;
                StopMovementAudioHardCut(playLockClick: shouldLock, emitStopDust: shouldLock);
                _wasMoving = false;
            }
        }

        private void StartOrUpdateMovementCues(bool isEscape, float distToPlayer)
        {
            if (!_wasMoving)
            {
                _wasMoving = true;
                // C0: Pure #383458 steps only (no separate start-scrape layer)
                EmitFootDust(4);
            }

            if (_moveAudioSource != null)
            {
                var desiredClip = ProceduralAudioBank.GetWeepingMoveLoopClip();
                if (_moveAudioSource.clip != desiredClip && desiredClip != null)
                    _moveAudioSource.clip = desiredClip;
                float sfxScale = GameSettingsManager.SfxVolumeScale;
                float proxBoost = distToPlayer < 4.5f ? 1.18f : 1.0f;
                _moveAudioSource.volume = Mathf.Clamp01(0.72f * proxBoost * sfxScale);
                // Subtle organic pitch drift so short step loop feels alive instead of robotic
                float organicDrift = 1f + Mathf.Sin(Time.time * 4.7f) * 0.045f;
                _moveAudioSource.pitch = (isEscape ? 1.12f : 1.0f) * (distToPlayer < 4.5f ? 1.06f : 1.0f) * organicDrift;
                if (!_moveAudioSource.isPlaying && _moveAudioSource.clip != null)
                {
                    _moveAudioSource.time = Random.Range(0f, Mathf.Max(0.05f, _moveAudioSource.clip.length - 0.1f));
                    _moveAudioSource.Play();
                }
            }

            _dustTrailTimer -= Time.deltaTime;
            if (_dustTrailTimer <= 0f)
            {
                _dustTrailTimer = 0.18f;
                EmitFootDust(2);
            }
        }

        /// <summary>
        /// Cue A0 + #3E: Pure instant 0ms hard-cut silence on movement audio (zero lock click) + settling foot dust!
        /// </summary>
        private void StopMovementAudioHardCut(bool playLockClick, bool emitStopDust)
        {
            if (_moveAudioSource != null && _moveAudioSource.isPlaying)
                _moveAudioSource.Stop();

            if (emitStopDust)
                EmitFootDust(7);
        }

        private void EmitFootDust(int count)
        {
            if (footDustParticles != null && count > 0)
                footDustParticles.Emit(count);
        }

        /// <summary>
        /// Cue #3D: 2-Stage Pose Swap strictly while unobserved in the dark!
        /// Far (> 4.8m): Weeping Pose (hands covering face). Close (< 4.8m): Open-Arms Predatory Lunge!
        /// </summary>
        public void ApplyPoseImmediate(bool lunge)
        {
            _isInLungePose = lunge;
            if (visualWeeping != null) visualWeeping.SetActive(!lunge);
            if (visualLunge != null) visualLunge.SetActive(lunge);
        }

        private void UpdateIntroGlideBeat(GameLoopManager glm)
        {
            if (glm.CurrentPhase == FloorPhase.Riding)
                return;

            _introTimer += Time.deltaTime;
            float u = Mathf.Clamp01(_introTimer / introGlideDuration);
            float eased = 1f - Mathf.Pow(1f - u, 2.2f);
            transform.localPosition = Vector3.Lerp(introStartLocalPos, introEndLocalPos, eased);

            if (u < 0.96f)
            {
                StartOrUpdateMovementCues(isEscape: false, distToPlayer: 5.7f);
            }
            else
            {
                _introActive = false;
                _introDone = true;
                SetFrozenState(true, playLockIfWasMoving: true);
                Vector3 toElev = new Vector3(-14.0f, 0f, -6.0f) - transform.position;
                toElev.y = 0f;
                if (toElev.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.LookRotation(toElev.normalized, Vector3.up);
            }
        }

        private void UpdateClosingElevatorDrama(GameLoopManager glm)
        {
            if (glm.Elevator == null) return;
            Vector3 doorOutside = glm.Elevator.transform.TransformPoint(new Vector3(2.85f, 0f, 0f));
            doorOutside.y = transform.position.y;

            float dist = Vector3.Distance(transform.position, doorOutside);
            if (!_closingDramaTriggered)
            {
                if (dist > 14.5f) return;
                _closingDramaTriggered = true;
                _closingDramaTimer = 0f;
            }

            _closingDramaTimer += Time.deltaTime;
            if (_closingDramaTimer > 1.05f)
            {
                StopMovementAudioHardCut(playLockClick: false, emitStopDust: false);
                return;
            }

            // Dramatic last-second open-hand lunge silhouette just outside the closing lift doors!
            ApplyPoseImmediate(lunge: true);
            Vector3 toTarget = doorOutside - transform.position;
            toTarget.y = 0f;
            if (toTarget.magnitude > 0.25f)
            {
                Vector3 stepDir = toTarget.normalized;
                if (TrySlideMove(stepDir, escapeMoveSpeed * 1.15f * Time.deltaTime, glm.Elevator))
                    StartOrUpdateMovementCues(isEscape: true, distToPlayer: 3.0f);
                Vector3 lookAtLift = glm.Elevator.transform.position - transform.position;
                lookAtLift.y = 0f;
                if (lookAtLift.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.LookRotation(lookAtLift.normalized, Vector3.up);
            }
            else
            {
                StopMovementAudioHardCut(playLockClick: true, emitStopDust: true);
            }
        }

        private bool IsIlluminatedByCeilingLight()
        {
            Vector3 probePos = transform.position + Vector3.up * 1.15f;
            for (int i = 0; i < _cachedZoneLights.Count; i++)
            {
                Light l = _cachedZoneLights[i];
                if (l == null || !l.enabled || !l.gameObject.activeInHierarchy || l.intensity < 0.08f)
                    continue;
                if (_lightToZone.TryGetValue(l, out LightZone zone) && zone != null && !zone.IsLit)
                    continue;

                Vector3 toProbe = probePos - l.transform.position;
                float dist = toProbe.magnitude;
                if (dist > l.range * 0.96f) continue;

                if (l.type == LightType.Spot)
                {
                    float angle = Vector3.Angle(l.transform.forward, toProbe);
                    if (angle > l.spotAngle * 0.52f) continue;
                }

                if (!HasSolidWallBetween(l.transform.position, probePos))
                    return true;
            }
            return false;
        }

        private bool IsFrozenByPlayerFlashlightGaze(GameLoopManager glm)
        {
            Camera cam = glm.Player.PlayerCamera != null ? glm.Player.PlayerCamera : Camera.main;
            if (cam == null) return false;

            bool flashlightOn = glm.Flashlight != null && glm.Flashlight.IsOn;
            if (!flashlightOn) return false;

            Vector3 camPos = cam.transform.position;
            Vector3 chestPos = transform.position + Vector3.up * 1.05f;
            Vector3 headPos = transform.position + Vector3.up * 1.48f;

            Vector3 toChest = chestPos - camPos;
            float dist = toChest.magnitude;
            float maxFlashRange = glm.Config != null ? glm.Config.flashlightRange + 1.5f : 25.5f;
            if (dist > maxFlashRange) return false;

            float coneHalf = glm.Config != null ? (glm.Config.flashlightSpotAngle * 0.58f) : 36f;
            float angleChest = Vector3.Angle(cam.transform.forward, toChest);
            float angleHead = Vector3.Angle(cam.transform.forward, headPos - camPos);
            if (Mathf.Min(angleChest, angleHead) > coneHalf) return false;

            Bounds b = new Bounds(transform.position + Vector3.up * 0.85f, new Vector3(0.68f, 1.70f, 0.68f));
            var planes = GeometryUtility.CalculateFrustumPlanes(cam);
            if (!GeometryUtility.TestPlanesAABB(planes, b)) return false;

            if (!HasSolidWallBetween(camPos, chestPos) || !HasSolidWallBetween(camPos, headPos))
                return true;

            return false;
        }

        private void UpdateUnobservedStalking(GameLoopManager glm)
        {
            Vector3 playerPos = glm.Player.transform.position;
            bool playerInElevatorSafeZone = glm.Elevator != null && glm.Elevator.IsInsideSafeZone(playerPos);

            Vector3 targetPos = playerPos;
            if (playerInElevatorSafeZone && glm.Elevator != null)
            {
                targetPos = glm.Elevator.transform.TransformPoint(new Vector3(2.85f, 0f, 0f));
            }

            Vector3 toTarget = targetPos - transform.position;
            toTarget.y = 0f;
            float flatDist = toTarget.magnitude;

            // Cue #3D: Silently switch between Weeping Pose (far) and Open-Hand Lunge Pose (close < 4.8m) while UNOBSERVED!
            if (visualLunge != null)
            {
                if (!_isInLungePose && flatDist <= lungeSwitchDistance)
                    ApplyPoseImmediate(lunge: true);
                else if (_isInLungePose && flatDist >= lungeSwitchDistance + 2.2f)
                    ApplyPoseImmediate(lunge: false);
            }

            // Rule 3A: Instant neck-snap death if unobserved & within killDistance outside elevator safe zone!
            if (!playerInElevatorSafeZone && flatDist <= killDistance)
            {
                Vector3 eyeA = transform.position + Vector3.up * 1.42f;
                Vector3 eyeB = playerPos + Vector3.up * 1.42f;
                if (!HasSolidWallBetween(eyeA, eyeB, ignoreChainLink: false))
                {
                    StartCoroutine(HeadTwistDeathSequence(glm));
                    return;
                }
            }

            if (flatDist < 0.35f)
            {
                StopMovementAudioHardCut(playLockClick: false, emitStopDust: false);
                _wasMoving = false;
                return;
            }

            Vector3 dir = toTarget / flatDist;
            bool isEscape = glm.CurrentPhase == FloorPhase.Escape;
            float speed = isEscape ? escapeMoveSpeed : patrolMoveSpeed;
            float step = speed * Time.deltaTime;

            transform.rotation = Quaternion.LookRotation(dir, Vector3.up);

            bool moved = TrySlideMove(dir, step, glm.Elevator);
            if (moved)
            {
                _doorPushTimer = 0f;
                _pushingDoor = null;
                StartOrUpdateMovementCues(isEscape, flatDist);
            }
            else
            {
                StopMovementAudioHardCut(playLockClick: false, emitStopDust: false);
                _wasMoving = false;
                TryPushBlockingDoor(dir);
            }
        }

        private bool TrySlideMove(Vector3 dir, float step, ElevatorController elevator)
        {
            Vector3 origin = transform.position + Vector3.up * 0.90f;
            Vector3[] candidates =
            {
                dir,
                Quaternion.Euler(0f, 35f, 0f) * dir,
                Quaternion.Euler(0f, -35f, 0f) * dir,
                Quaternion.Euler(0f, 70f, 0f) * dir,
                Quaternion.Euler(0f, -70f, 0f) * dir
            };

            for (int i = 0; i < candidates.Length; i++)
            {
                Vector3 d = candidates[i];
                d.y = 0f;
                if (d.sqrMagnitude < 0.001f) continue;
                d.Normalize();

                Vector3 nextPos = transform.position + d * step;
                if (IsInsideElevatorForbiddenZone(nextPos, elevator))
                    continue;

                float forwardPad = _isInLungePose ? 0.34f : 0.16f;
                if (!IsBlockedAlong(origin, d, step + forwardPad))
                {
                    transform.position = nextPos;
                    return true;
                }
            }
            return false;
        }

        private void TryPushBlockingDoor(Vector3 dir)
        {
            DoorController nearest = null;
            float bestD = 1.65f;
            for (int i = 0; i < _floorDoors.Count; i++)
            {
                var d = _floorDoors[i];
                if (d == null || d.IsOpen || d.IsLocked) continue;
                float dist = Vector3.Distance(transform.position, d.transform.position);
                if (dist < bestD)
                {
                    bestD = dist;
                    nearest = d;
                }
            }

            if (nearest != null)
            {
                if (_pushingDoor != nearest)
                {
                    _pushingDoor = nearest;
                    _doorPushTimer = 0f;
                }
                _doorPushTimer += Time.deltaTime;
                if (_doorPushTimer >= doorPushDelay)
                {
                    nearest.Interact(gameObject);
                    _doorPushTimer = 0f;
                    _pushingDoor = null;
                }
            }
        }

        private bool IsInsideElevatorForbiddenZone(Vector3 worldPos, ElevatorController elevator)
        {
            if (elevator != null && elevator.IsInsideSafeZone(worldPos))
                return true;
            if (worldPos.x < -13.15f && Mathf.Abs(worldPos.z - (-6.0f)) < 2.25f)
                return true;
            return false;
        }

        private bool IsBlockedAlong(Vector3 origin, Vector3 dir, float dist)
        {
            var hits = Physics.SphereCastAll(origin, bodyRadius, dir, dist, _losMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                var col = hits[i].collider;
                if (col == null || IsOwnCollider(col)) continue;
                return true;
            }
            return false;
        }

        private bool HasSolidWallBetween(Vector3 from, Vector3 to, bool ignoreChainLink = true)
        {
            Vector3 delta = to - from;
            float dist = delta.magnitude;
            if (dist < 0.05f) return false;

            var hits = Physics.RaycastAll(from, delta / dist, dist - 0.04f, _losMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                var col = hits[i].collider;
                if (col == null || IsOwnCollider(col)) continue;
                if (ignoreChainLink && IsTransparentBarrier(col)) continue;
                return true;
            }
            return false;
        }

        private static bool IsTransparentBarrier(Collider col)
        {
            string n = col.gameObject.name;
            return n.StartsWith("Fence_") || n.StartsWith("ChainLink") || n.Contains("Glass");
        }

        private bool IsOwnCollider(Collider col)
        {
            if (_ownColliders == null) return false;
            for (int i = 0; i < _ownColliders.Length; i++)
                if (_ownColliders[i] == col) return true;
            return false;
        }

        private IEnumerator HeadTwistDeathSequence(GameLoopManager glm)
        {
            _isKilling = true;
            _anyAngelKilling = true;
            _isFrozen = true;
            StopMovementAudioHardCut(playLockClick: false, emitStopDust: true);

            // Snap into terrifying Open-Hand Predatory Lunge pose right in front of the player!
            ApplyPoseImmediate(lunge: true);

            var player = glm.Player;
            var cam = player != null && player.PlayerCamera != null ? player.PlayerCamera : Camera.main;
            if (player == null || cam == null)
            {
                glm.TriggerPlayerDeath("You looked away.");
                yield break;
            }

            player.SetInputEnabled(false);
            glm.Interactor?.SetInteractionEnabled(false);
            glm.Flashlight?.SetInputEnabled(false);

            Vector3 pPos = player.transform.position;
            Vector3 dirFromPlayer = transform.position - pPos;
            dirFromPlayer.y = 0f;
            if (dirFromPlayer.sqrMagnitude < 0.001f) dirFromPlayer = player.transform.forward;
            dirFromPlayer.Normalize();

            transform.position = new Vector3(pPos.x + dirFromPlayer.x * 0.84f, transform.position.y, pPos.z + dirFromPlayer.z * 0.84f);
            transform.rotation = Quaternion.LookRotation(-dirFromPlayer, Vector3.up);

            if (glm.Flashlight != null && !glm.Flashlight.IsOn)
                glm.Flashlight.SetState(true, silent: true);

            Vector3 camStartPos = cam.transform.position;
            Quaternion camStartRot = cam.transform.rotation;
            float baseFov = player.DefaultFov > 1f ? player.DefaultFov : 72f;

            Vector3 headTarget = transform.position + Vector3.up * 1.48f;
            Quaternion lookAtAngel = Quaternion.LookRotation((headTarget - camStartPos).normalized, Vector3.up);

            ProceduralAudioBank.PlayJumpscareSting(headTarget, 0.92f);

            // Phase 1 (0.00 - 0.14s): Violent whip-turn to face her open-handed predatory lunge
            float t = 0f;
            const float whipDur = 0.14f;
            while (t < whipDur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / whipDur);
                float e = 1f - Mathf.Pow(1f - u, 3f);
                player.SetCutsceneCameraOverride(camStartPos, Quaternion.Slerp(camStartRot, lookAtAngel, e), Mathf.Lerp(baseFov, baseFov - 16f, e));
                glm.Flashlight?.SnapToFollowTargetNow();
                yield return null;
            }

            // Phase 2 (0.14 - 0.32s): CRISP NECK SNAP / HEAD TWIST ("KRETEK!")
            ProceduralAudioBank.PlayNeckSnapCrack(camStartPos, 1.0f);
            Quaternion twistTarget = lookAtAngel * Quaternion.Euler(14f, 34f, -78f);
            Vector3 dropPos = camStartPos + new Vector3(0f, -0.22f, 0f);

            t = 0f;
            const float snapDur = 0.18f;
            while (t < snapDur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / snapDur);
                float e = u < 0.45f ? (u / 0.45f) * (u / 0.45f) : 1f - Mathf.Pow(1f - u, 4f);
                Vector3 jitter = new Vector3(Mathf.Sin(u * 140f) * 0.025f * (1f - u), Mathf.Cos(u * 120f) * 0.02f * (1f - u), 0f);
                player.SetCutsceneCameraOverride(Vector3.Lerp(camStartPos, dropPos, e) + jitter, Quaternion.Slerp(lookAtAngel, twistTarget, e), baseFov - 18f);
                glm.Flashlight?.SnapToFollowTargetNow();
                yield return null;
            }

            // Phase 3 (0.32 - 0.54s): Quick black-out fade into Signal Lost
            if (CoreLoopHUD.Instance != null)
                yield return CoreLoopHUD.Instance.FadeScreenRoutine(1f, 0.22f);
            else
                yield return new WaitForSecondsRealtime(0.22f);

            glm.TriggerPlayerDeath("You looked away.");
            if (CoreLoopHUD.Instance != null)
                CoreLoopHUD.Instance.SetScreenFadeAlpha(0f);
        }
    }
}

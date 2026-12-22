using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AllOfTheLights
{
    /// <summary>
    /// Single Inspector-tunable director for the non-hostile psychological horror entity "The Watcher".
    /// Reads FloorDefinitionSO flags + LightSwitch/LightZone state (never modifies them!),
    /// enforces all 4 strict darkness/visibility spawn rules, manages cooldown & per-floor caps,
    /// orchestrates the one-shot Act 3 Floor 12 Spiral Intro, and provides Gizmos + debug overlay.
    /// </summary>
    [DisallowMultipleComponent]
    public class WatcherDirector : MonoBehaviour
    {
        public static WatcherDirector Instance { get; private set; }

        public const string PrefKeySpiralIntroDone = "AOTL_WatcherSpiralIntroDone";

        [Header("Asset References")]
        [SerializeField] private WatcherEyeUnit eyeUnitPrefab;
        [Tooltip("Placeholder slot for AUD-16 (subtle breathing / low organic hum loop).")]
        [SerializeField] private AudioClip ambientBreathClip;
        [Tooltip("Placeholder slot for AUD-17 (spiral intro single metallic clunk / creak 1-2s).")]
        [SerializeField] private AudioClip spiralCueClip;

        [Header("Spawn Rules & Distances")]
        [SerializeField] private float minSpawnDistance = 6.0f;
        [SerializeField] private float maxSpawnDistance = 25.0f;
        [SerializeField] private float playerLeftSpotMinDistance = 5.5f;
        [SerializeField] private float flashlightExclusionAngle = 22.0f;
        [SerializeField] private float flashlightExclusionRange = 22.0f;
        [SerializeField] private float litLightOverlapRangeMargin = 1.5f;

        [Header("Per-Floor Limits & Cooldown")]
        [SerializeField] private int minEyeCount = 6;
        [SerializeField] private int maxEyeCount = 8;
        [SerializeField] private float cooldownSeconds = 60.0f;
        [SerializeField] private int maxAppearancesPerFloor = 3;
        [SerializeField] private float evaluationInterval = 0.35f;

        [Header("Eye Visuals & Gaze Behavior")]
        [SerializeField] private float minEyeScale = 0.58f;
        [SerializeField] private float maxEyeScale = 1.40f;
        [SerializeField] private float maxPupilAngle = 32.0f;
        [SerializeField] private float baseEmissionIntensity = 0.88f;
        [SerializeField] private float fadeStartDistance = 14.0f;
        [SerializeField] private float fadeEndDistance = 28.0f;
        [SerializeField] private float gazeCenterConeDegrees = 22.0f;
        [SerializeField] private float gazeHoldToCloseSeconds = 0.50f;
        [SerializeField] private float eyeCloseStaggerMin = 0.10f;
        [SerializeField] private float eyeCloseStaggerMax = 0.30f;
        [SerializeField] private float eyeCloseAnimDuration = 0.35f;

        [Header("Audio Tuning")]
        [Range(0f, 1f)] [SerializeField] private float ambientBreathVolume = 0.11f;
        [Range(0f, 1f)] [SerializeField] private float spiralCueVolume = 0.62f;
        [SerializeField] private float spiralCuePreSilenceSeconds = 0.50f;

        [Header("Act 3 Floor 12 Spiral Intro (One-Shot)")]
        [SerializeField] private Vector3 spiralElevatorAnchor = new Vector3(-14.0f, 1.5f, -6.0f);
        [Tooltip("Player must have walked back within this distance of the elevator to trigger the spiral cue.")]
        [SerializeField] private float spiralTriggerRadiusFromElevator = 12.0f;
        [Tooltip("Minimum angle (deg) between player forward and direction to Watcher spot (must be behind player).")]
        [SerializeField] private float spiralMinAngleBehindDegrees = 120.0f;
        [SerializeField] private bool spiralIntroAllowRepeatOnCheckpoint = true;

        [Header("Debug Tools")]
        [SerializeField] private bool showDebugOverlay = false;
        [SerializeField] private Key toggleDebugOverlayKey = Key.F10;
        [SerializeField] private bool drawDebugGizmos = true;

        public struct SpotEvaluation
        {
            public LightSwitch lightSwitch;
            public LightZone zone;
            public Vector3 surfacePoint;
            public Vector3 surfaceNormal;
            public bool hasSurface;
            public bool eligible;
            public float distance;
            public float angleFromCamFwd;
            public string reason;
        }

        private WatcherGroup _group;
        private FloorDefinitionSO _floorDef;
        private FloorInstanceRoot _floorRoot;
        private PlayerController _player;
        private FlashlightController _flashlight;
        private Camera _mainCam;

        private readonly List<SpotEvaluation> _spotEvals = new List<SpotEvaluation>();
        private readonly Plane[] _frustumPlanes = new Plane[6];

        private bool _floorEnabled;
        private bool _isSpiralFloor;
        private int _appearancesThisFloor;
        private float _cooldownRemaining;
        private float _evalTimer;
        private float _gazeHoldTimer;
        private bool _wasActiveLastFrame;

        // Spiral intro state
        private bool _spiralIntroFiredThisFloor;
        private bool _spiralCuePending;
        private float _spiralCueTimer;
        private Vector3 _lastPlayerPos;
        private bool _spiralAnySwitchTurnedOff;
        private bool _spiralNoLightNoticeLogged;

        public WatcherGroup ActiveGroup => _group;
        public bool FloorEnabled => _floorEnabled;
        public bool IsSpiralFloor => _isSpiralFloor;
        public bool SpiralIntroFired => _spiralIntroFiredThisFloor;
        public bool SpiralIntroPendingCue => _spiralCuePending;
        public int AppearancesThisFloor => _appearancesThisFloor;
        public float CooldownRemaining => _cooldownRemaining;
        public IReadOnlyList<SpotEvaluation> SpotEvaluations => _spotEvals;

        public void SetEyePrefab(WatcherEyeUnit prefab)
        {
            eyeUnitPrefab = prefab;
            if (_group != null) _group.InitializePool(eyeUnitPrefab, ambientBreathClip, spiralCueClip);
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            EnsureGroupCreated();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void EnsureGroupCreated()
        {
            if (_group == null)
            {
                var go = new GameObject("WatcherGroup_Pool");
                go.transform.SetParent(transform, false);
                _group = go.AddComponent<WatcherGroup>();
            }
            _group.InitializePool(eyeUnitPrefab, ambientBreathClip, spiralCueClip);
        }

        public void ResetForFloor(FloorDefinitionSO floorDef, FloorInstanceRoot floorRoot, PlayerController player, FlashlightController flashlight)
        {
            EnsureGroupCreated();
            _group.HideImmediate();
            _group.UpdateAudioClips(ambientBreathClip, spiralCueClip);

            _floorDef = floorDef;
            _floorRoot = floorRoot;
            _player = player;
            _flashlight = flashlight;
            _mainCam = player != null ? player.PlayerCamera : Camera.main;

            _floorEnabled = floorDef != null && floorDef.enableWatcher;
            _isSpiralFloor = _floorEnabled && floorDef.watcherSpiralIntro;
            _appearancesThisFloor = 0;
            _cooldownRemaining = 0f;
            _evalTimer = 0f;
            _gazeHoldTimer = 0f;
            _wasActiveLastFrame = false;

            _spiralIntroFiredThisFloor = _isSpiralFloor && !spiralIntroAllowRepeatOnCheckpoint && PlayerPrefs.GetInt(PrefKeySpiralIntroDone, 0) == 1;
            if (_isSpiralFloor && PlayerPrefs.GetInt(PrefKeySpiralIntroDone, 0) == 1)
                _spiralIntroFiredThisFloor = true;

            _spiralCuePending = false;
            _spiralCueTimer = 0f;
            _spiralAnySwitchTurnedOff = false;
            _spiralNoLightNoticeLogged = false;
            _lastPlayerPos = player != null ? player.transform.position : Vector3.zero;
            _spotEvals.Clear();
        }

        public void ClearAndStop()
        {
            _floorEnabled = false;
            _isSpiralFloor = false;
            _spiralCuePending = false;
            _gazeHoldTimer = 0f;
            _spotEvals.Clear();
            _group?.HideImmediate();
        }

        public static void ResetSpiralIntroSaveFlag()
        {
            PlayerPrefs.DeleteKey(PrefKeySpiralIntroDone);
            PlayerPrefs.Save();
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb[toggleDebugOverlayKey].wasPressedThisFrame)
                showDebugOverlay = !showDebugOverlay;

            if (!_floorEnabled || _group == null || _floorRoot == null) return;

            if (_mainCam == null && _player != null) _mainCam = _player.PlayerCamera;
            if (_mainCam == null) _mainCam = Camera.main;
            if (_mainCam == null || _player == null) return;

            // Never operate during active cutscenes (e.g. Act 4 entrance cutscene)
            if (Act4EntranceCutscene.Instance != null && Act4EntranceCutscene.Instance.IsPlaying)
            {
                if (_group.IsVisible) _group.HideImmediate();
                return;
            }

            float dt = Time.deltaTime;
            bool isVisibleNow = _group.IsVisible;

            // Track transition from visible -> hidden to start cooldown cleanly
            if (_wasActiveLastFrame && !isVisibleNow)
            {
                _cooldownRemaining = cooldownSeconds;
                _gazeHoldTimer = 0f;
            }
            _wasActiveLastFrame = isVisibleNow;

            if (_cooldownRemaining > 0f && !isVisibleNow)
                _cooldownRemaining = Mathf.Max(0f, _cooldownRemaining - dt);

            // Handle Spiral Intro delayed 3D cue (0.5s subtle silence before ONE metallic sound)
            if (_spiralCuePending)
            {
                _spiralCueTimer -= dt;
                if (_spiralCueTimer <= 0f)
                {
                    _spiralCuePending = false;
                    if (_group.IsVisible)
                    {
                        // Note: keep normal watching behavior whether player turns around or ignores it!
                        _group.PlayOneShotCueFromCluster(spiralCueVolume);
                        Debug.Log("[WatcherDirector] Spiral Intro cue played from behind player.");
                    }
                }
            }

            // If currently active: check light turned back ON + direct gaze close sequence
            if (isVisibleNow)
            {
                if (_group.BoundZone != null && _group.BoundZone.IsLit)
                {
                    _group.BeginCloseOneByOne(eyeCloseStaggerMin, eyeCloseStaggerMax, eyeCloseAnimDuration);
                    return;
                }

                if (_group.State == WatcherGroup.GroupState.Watching)
                {
                    bool staringDirectly = IsPlayerLookingDirectlyAt(_group.AnchorCenter + _group.SurfaceNormal * 0.14f, gazeCenterConeDegrees);
                    if (staringDirectly)
                    {
                        _gazeHoldTimer += dt;
                        if (_gazeHoldTimer >= gazeHoldToCloseSeconds)
                        {
                            _group.BeginCloseOneByOne(eyeCloseStaggerMin, eyeCloseStaggerMax, eyeCloseAnimDuration);
                        }
                    }
                    else
                    {
                        _gazeHoldTimer = Mathf.Max(0f, _gazeHoldTimer - dt * 1.5f);
                    }
                }
                if (showDebugOverlay)
                {
                    Vector3 camP = _mainCam.transform.position;
                    Vector3 camF = _mainCam.transform.forward;
                    for (int i = 0; i < _spotEvals.Count; i++)
                    {
                        var ev = _spotEvals[i];
                        Vector3 tp = ev.hasSurface ? ev.surfacePoint + ev.surfaceNormal * 0.08f : ev.zone.transform.position;
                        Vector3 ts = tp - camP;
                        ev.distance = ts.magnitude;
                        ev.angleFromCamFwd = ts.sqrMagnitude > 0.001f ? Vector3.Angle(camF, ts.normalized) : 0f;
                        _spotEvals[i] = ev;
                    }
                }
                return;
            }

            // Periodic evaluation for general spawning & Spiral Intro trigger
            _evalTimer -= dt;
            if (_evalTimer <= 0f)
            {
                _evalTimer = evaluationInterval;
                EvaluateAllSpots();

                if (_isSpiralFloor && !_spiralIntroFiredThisFloor && _appearancesThisFloor == 0)
                {
                    TryTriggerSpiralIntro();
                }
                else if (_appearancesThisFloor < maxAppearancesPerFloor && _cooldownRemaining <= 0f)
                {
                    TrySpawnGeneral();
                }
            }

            _lastPlayerPos = _player.transform.position;
        }

        private void EvaluateAllSpots()
        {
            _spotEvals.Clear();
            if (_floorRoot == null || _mainCam == null) return;

            GeometryUtility.CalculateFrustumPlanes(_mainCam, _frustumPlanes);
            Vector3 camPos = _mainCam.transform.position;
            Vector3 camFwd = _mainCam.transform.forward;

            var switches = _floorRoot.Switches;
            bool flashOn = _flashlight != null && _flashlight.IsOn;

            for (int i = 0; i < switches.Count; i++)
            {
                var sw = switches[i];
                if (sw == null || sw.TargetZone == null) continue;
                var zone = sw.TargetZone;

                var eval = new SpotEvaluation
                {
                    lightSwitch = sw,
                    zone = zone,
                    eligible = false,
                    reason = ""
                };

                if (sw.IsSwitchedOff) _spiralAnySwitchTurnedOff = true;

                // Resolve a grounded wall/surface point near the switched-off zone's lamp/ceiling anchor
                eval.hasSurface = TryFindSurfaceNearZone(zone, out eval.surfacePoint, out eval.surfaceNormal);
                Vector3 testPos = eval.hasSurface ? eval.surfacePoint + eval.surfaceNormal * 0.08f : zone.transform.position;

                eval.distance = Vector3.Distance(camPos, testPos);
                Vector3 toSpot = (testPos - camPos);
                eval.angleFromCamFwd = toSpot.sqrMagnitude > 0.001f ? Vector3.Angle(camFwd, toSpot.normalized) : 0f;

                // Rule 1: Switch MUST be switched off by player & zone dark, and player left it
                if (!sw.IsSwitchedOff || zone.IsLit)
                {
                    eval.reason = "Light still ON";
                }
                else if (!eval.hasSurface)
                {
                    eval.reason = "No wall/ceiling surface found";
                }
                else if (eval.distance < playerLeftSpotMinDistance)
                {
                    eval.reason = $"Player too close ({eval.distance:F1}m < {playerLeftSpotMinDistance:F1}m)";
                }
                // Rule 4: Min / max spawn distance
                else if (eval.distance < minSpawnDistance || eval.distance > maxSpawnDistance)
                {
                    eval.reason = $"Distance out of range ({eval.distance:F1}m not in [{minSpawnDistance:F0},{maxSpawnDistance:F0}])";
                }
                // Rule 2: Truly dark (no other lit zone light illuminating spot + flashlight NOT aimed at it)
                else if (IsIlluminatedByOtherLitZone(testPos, zone))
                {
                    eval.reason = "Illuminated by another lit light";
                }
                else if (flashOn && IsFlashlightAimedAt(testPos))
                {
                    eval.reason = "Flashlight aimed at spot";
                }
                // Rule 3: NOT visible (outside frustum OR occluded by geometry raycast)
                else if (IsVisibleOnScreen(testPos, camPos))
                {
                    eval.reason = "In player view (visible)";
                }
                else
                {
                    eval.eligible = true;
                    eval.reason = "ELIGIBLE";
                }

                _spotEvals.Add(eval);
            }
        }

        private bool TrySpawnGeneral()
        {
            var eligible = new List<SpotEvaluation>();
            for (int i = 0; i < _spotEvals.Count; i++)
                if (_spotEvals[i].eligible) eligible.Add(_spotEvals[i]);

            if (eligible.Count == 0) return false;
            var pick = eligible[Random.Range(0, eligible.Count)];
            return SpawnAt(pick, isSpiralIntro: false);
        }

        private void TryTriggerSpiralIntro()
        {
            Vector3 playerPos = _player.transform.position;
            Vector3 moveDelta = playerPos - _lastPlayerPos;
            Vector3 toElev = spiralElevatorAnchor - playerPos;
            toElev.y = 0f;
            float distToElev = toElev.magnitude;

            // Player MUST have turned off at least one light on the spiral! NEVER force it!
            if (!_spiralAnySwitchTurnedOff)
            {
                if (distToElev <= spiralTriggerRadiusFromElevator && !_spiralNoLightNoticeLogged)
                {
                    _spiralNoLightNoticeLogged = true;
                    Debug.Log("[WatcherDirector] Spiral Intro skipped: player never switched off any light on Floor 12.");
                }
                return;
            }

            if (distToElev > spiralTriggerRadiusFromElevator) return;

            bool walkingTowardLift = moveDelta.sqrMagnitude < 0.0001f || Vector3.Dot(new Vector3(moveDelta.x, 0f, moveDelta.z).normalized, toElev.normalized) > 0.15f;
            if (!walkingTowardLift) return;

            // Choose an eligible darkened spot BEHIND the player (> spiralMinAngleBehindDegrees) with clean LOS for turn-around!
            SpotEvaluation? best = null;
            float bestScore = -999f;
            Vector3 camPos = _mainCam.transform.position;

            for (int i = 0; i < _spotEvals.Count; i++)
            {
                var e = _spotEvals[i];
                if (!e.eligible) continue;
                if (e.angleFromCamFwd < spiralMinAngleBehindDegrees) continue;
                if (!HasClearLineOfSight(camPos, e.surfacePoint + e.surfaceNormal * 0.15f)) continue;

                float score = e.angleFromCamFwd - Mathf.Abs(e.distance - 10f) * 2f;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = e;
                }
            }

            if (!best.HasValue) return;

            if (SpawnAt(best.Value, isSpiralIntro: true))
            {
                _spiralIntroFiredThisFloor = true;
                PlayerPrefs.SetInt(PrefKeySpiralIntroDone, 1);
                PlayerPrefs.Save();
                _spiralCuePending = true;
                _spiralCueTimer = Mathf.Max(0f, spiralCuePreSilenceSeconds);
                Debug.Log($"[WatcherDirector] Spiral Intro armed silently behind player at {best.Value.zone.ZoneName} (angle={best.Value.angleFromCamFwd:F0}°, dist={best.Value.distance:F1}m). Cue in {spiralCuePreSilenceSeconds:F2}s.");
            }
        }

        private bool SpawnAt(SpotEvaluation eval, bool isSpiralIntro)
        {
            int count = Random.Range(minEyeCount, maxEyeCount + 1);
            // Face the open corridor cluster toward the player!
            Vector3 toCam = _mainCam.transform.position - eval.surfacePoint;
            toCam.y = 0f;
            Vector3 facing = toCam.sqrMagnitude > 0.01f ? toCam.normalized : eval.surfaceNormal;

            bool ok = _group.SpawnClusterAtSurface(
                eval.surfacePoint,
                facing,
                eval.zone,
                count,
                minEyeScale,
                maxEyeScale,
                maxPupilAngle,
                baseEmissionIntensity,
                fadeStartDistance,
                fadeEndDistance,
                ambientBreathVolume,
                _mainCam.transform,
                corridorHalfWidth: 1.12f,
                corridorHalfHeight: 0.72f,
                wallOffset: 0.0f);

            if (ok)
            {
                _appearancesThisFloor++;
                _gazeHoldTimer = 0f;
            }
            return ok;
        }

        private bool TryFindSurfaceNearZone(LightZone zone, out Vector3 surfacePoint, out Vector3 surfaceNormal)
        {
            surfacePoint = zone.transform.position;
            surfaceNormal = Vector3.forward;

            // Anchor at the zone's light dropped to human eye height (~1.68m) — CENTERED across the open hallway!
            var light = zone.GetComponentInChildren<Light>(true);
            Vector3 origin = light != null ? light.transform.position : zone.transform.position;
            origin.y = 1.68f;

            // Measure opposing horizontal wall clearances to find the corridor's true CENTERLINE
            float distXP = MeasureWallDist(origin, Vector3.right, 6.0f);
            float distXN = MeasureWallDist(origin, Vector3.left, 6.0f);
            float distZP = MeasureWallDist(origin, Vector3.forward, 6.0f);
            float distZN = MeasureWallDist(origin, Vector3.back, 6.0f);

            float spanX = distXP + distXN;
            float spanZ = distZP + distZN;

            Vector3 centered = origin;
            Vector3 corridorAxis = Vector3.back;
            if (spanX <= spanZ)
            {
                // Corridor runs along Z (narrower across X) -> center X between flanking walls!
                float midX = origin.x + (distXP - distXN) * 0.5f;
                centered.x = midX;
                corridorAxis = distZP > distZN ? Vector3.back : Vector3.forward;
            }
            else
            {
                // Corridor runs along X (narrower across Z) -> center Z between flanking walls!
                float midZ = origin.z + (distZP - distZN) * 0.5f;
                centered.z = midZ;
                corridorAxis = distXP > distXN ? Vector3.left : Vector3.right;
            }

            // Never float directly in front of the persistent Elevator doorway or Locked Exit Stairs door
            if (centered.x < -12.0f && centered.z > -7.2f && centered.z < -2.0f)
            {
                // Nudge slightly out into the dark open corridor away from the elevator threshold
                centered.x = Mathf.Max(centered.x, -12.45f);
                if (centered.z >= -4.8f) centered.z = -1.2f;
                else centered.z = -8.0f;
            }

            surfacePoint = centered;
            surfaceNormal = corridorAxis;
            return true;
        }

        private float MeasureWallDist(Vector3 origin, Vector3 dir, float maxDist)
        {
            if (Physics.Raycast(origin, dir, out RaycastHit hit, maxDist, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider is CharacterController) return maxDist;
                return Mathf.Max(0.2f, hit.distance);
            }
            return maxDist;
        }

        public static bool IsValidWatcherSurfaceCollider(Collider col, Vector3 hitPoint)
        {
            if (col == null || col is CharacterController) return false;
            if (col.GetComponentInParent<DoorController>() != null) return false;
            if (col.GetComponentInParent<LightSwitch>() != null) return false;

            string n = col.gameObject.name;
            if (ContainsForbiddenSurfaceKeyword(n)) return false;
            if (col.transform.parent != null && ContainsForbiddenSurfaceKeyword(col.transform.parent.name)) return false;

            // Never place directly on persistent Elevator doorway (X=-14, Z=-6) or Locked Exit Stairs door (X=-14, Z=-3.1)
            if (hitPoint.x < -13.1f && hitPoint.z > -7.8f && hitPoint.z < -1.5f) return false;
            return true;
        }

        private static bool ContainsForbiddenSurfaceKeyword(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            string low = name.ToLowerInvariant();
            return low.Contains("door") || low.Contains("elevator") || low.Contains("cabin") ||
                   low.Contains("facade") || low.Contains("stair") || low.Contains("glass") ||
                   low.Contains("switch") || low.Contains("frame") || low.Contains("trim") ||
                   low.Contains("sign") || low.Contains("exit") || low.Contains("vent");
        }

        private bool IsIlluminatedByOtherLitZone(Vector3 worldPos, LightZone ignoredZone)
        {
            if (_floorRoot == null) return false;
            var switches = _floorRoot.Switches;
            for (int i = 0; i < switches.Count; i++)
            {
                var sw = switches[i];
                if (sw == null || sw.TargetZone == null || sw.TargetZone == ignoredZone) continue;
                if (!sw.TargetZone.IsLit) continue;
                foreach (var l in sw.TargetZone.GetComponentsInChildren<Light>(true))
                {
                    if (l == null || !l.enabled || l.intensity < 0.25f) continue;
                    float d = Vector3.Distance(worldPos, l.transform.position);
                    if (d <= l.range * 0.72f + litLightOverlapRangeMargin)
                    {
                        // Confirm unobstructed light path (wall blocks light cleanly!)
                        if (!Physics.Linecast(l.transform.position, worldPos, out RaycastHit h, ~0, QueryTriggerInteraction.Ignore) ||
                            h.distance > d - 0.35f)
                            return true;
                    }
                }
            }
            return false;
        }

        private bool IsFlashlightAimedAt(Vector3 worldPos)
        {
            if (_flashlight == null || !_flashlight.IsOn) return false;
            Vector3 fPos = _flashlight.transform.position;
            Vector3 fFwd = _flashlight.transform.forward;
            Vector3 toSpot = worldPos - fPos;
            float d = toSpot.magnitude;
            if (d > flashlightExclusionRange || d < 0.1f) return false;
            return Vector3.Angle(fFwd, toSpot / d) <= flashlightExclusionAngle;
        }

        private bool IsVisibleOnScreen(Vector3 worldPos, Vector3 camPos)
        {
            var bounds = new Bounds(worldPos, Vector3.one * 0.9f);
            if (!GeometryUtility.TestPlanesAABB(_frustumPlanes, bounds))
                return false;
            return HasClearLineOfSight(camPos, worldPos);
        }

        private bool HasClearLineOfSight(Vector3 from, Vector3 to)
        {
            Vector3 dir = to - from;
            float d = dir.magnitude;
            if (d < 0.1f) return true;
            if (Physics.Raycast(from, dir / d, out RaycastHit hit, d - 0.18f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider is CharacterController) return true;
                return false;
            }
            return true;
        }

        private bool IsPlayerLookingDirectlyAt(Vector3 targetPos, float coneDeg)
        {
            if (_mainCam == null) return false;
            Vector3 camPos = _mainCam.transform.position;
            Vector3 toTarget = targetPos - camPos;
            float d = toTarget.magnitude;
            if (d < 0.2f || d > maxSpawnDistance + 4f) return false;
            if (Vector3.Angle(_mainCam.transform.forward, toTarget / d) > coneDeg) return false;
            return HasClearLineOfSight(camPos, targetPos);
        }

        // ---------------- DEBUG TOOLS ----------------
        [ContextMenu("Debug: Force Spawn Nearest Eligible")]
        public bool ForceSpawnNearestEligible(bool ignoreViewAndDistance = true)
        {
            if (_floorRoot == null || _mainCam == null) return false;
            EvaluateAllSpots();

            SpotEvaluation? pick = null;
            float bestDist = 9999f;
            for (int i = 0; i < _spotEvals.Count; i++)
            {
                var e = _spotEvals[i];
                bool ok = ignoreViewAndDistance ? e.hasSurface : e.eligible;
                if (!ok) continue;
                if (e.distance < bestDist)
                {
                    bestDist = e.distance;
                    pick = e;
                }
            }
            if (!pick.HasValue) return false;
            return SpawnAt(pick.Value, isSpiralIntro: false);
        }

        [ContextMenu("Debug: Trigger Spiral Intro Now")]
        public bool TriggerSpiralIntroDebug()
        {
            _spiralAnySwitchTurnedOff = true;
            _spiralIntroFiredThisFloor = false;
            EvaluateAllSpots();
            if (!ForceSpawnNearestEligible(ignoreViewAndDistance: true)) return false;
            _spiralIntroFiredThisFloor = true;
            _spiralCuePending = true;
            _spiralCueTimer = Mathf.Max(0f, spiralCuePreSilenceSeconds);
            return true;
        }

        private void OnGUI()
        {
            if (!showDebugOverlay || !_floorEnabled) return;
            var sb = new StringBuilder();
            sb.AppendLine($"<b>THE WATCHER DEBUG</b> (F10) | Floor: {_floorDef?.floorId} | Spiral: {_isSpiralFloor}");
            sb.AppendLine($"State: {_group?.State} | Eyes: {_group?.ActiveEyeCount ?? 0} | Apps: {_appearancesThisFloor}/{maxAppearancesPerFloor} | CD: {_cooldownRemaining:F1}s | Gaze: {_gazeHoldTimer:F2}/{gazeHoldToCloseSeconds:F2}s");
            sb.AppendLine($"SpiralFired: {_spiralIntroFiredThisFloor} | AnySwOff: {_spiralAnySwitchTurnedOff} | PendingCue: {_spiralCuePending}");
            for (int i = 0; i < _spotEvals.Count; i++)
            {
                var e = _spotEvals[i];
                string col = e.eligible ? "#34F29E" : "#FF8888";
                sb.AppendLine($"<color={col}>[{e.zone?.ZoneName}] d={e.distance:F1}m a={e.angleFromCamFwd:F0}° — {e.reason}</color>");
            }
            GUI.Box(new Rect(14, 14, 520, 320), "");
            var style = new GUIStyle(GUI.skin.label) { richText = true, fontSize = 11 };
            GUI.Label(new Rect(22, 20, 504, 308), sb.ToString(), style);
        }

        private void OnDrawGizmos()
        {
            if (!drawDebugGizmos || !Application.isPlaying || !_floorEnabled) return;
            for (int i = 0; i < _spotEvals.Count; i++)
            {
                var e = _spotEvals[i];
                if (!e.hasSurface) continue;
                Gizmos.color = e.eligible ? Color.green : Color.red;
                Gizmos.DrawWireSphere(e.surfacePoint + e.surfaceNormal * 0.1f, 0.28f);
                Gizmos.DrawRay(e.surfacePoint, e.surfaceNormal * 0.65f);
            }
            if (_group != null && _group.IsVisible)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawWireSphere(_group.AnchorCenter, 0.45f);
            }
            if (_isSpiralFloor)
            {
                Gizmos.color = new Color(1f, 0.8f, 0.1f, 0.45f);
                Gizmos.DrawWireSphere(spiralElevatorAnchor, spiralTriggerRadiusFromElevator);
            }
        }
    }
}

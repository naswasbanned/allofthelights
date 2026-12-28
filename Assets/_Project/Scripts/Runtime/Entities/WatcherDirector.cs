using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AllOfTheLights
{
    /// <summary>
    /// Single Inspector-tunable director for The Watcher Roaming mode (Part B: Act 3 Floors 11-13).
    /// Reads FloorDefinitionSO.watcherMode (None / IntroRoom / Roaming).
    /// Floor 10 (IntroRoom) is handled solely by WatcherIntroRoom; old Spiral Intro is REMOVED.
    /// Zero real-time lights, zero shadows, GPU-instanced via shared WatcherEyeInstancePool.
    /// </summary>
    [DisallowMultipleComponent]
    public class WatcherDirector : MonoBehaviour
    {
        public static WatcherDirector Instance { get; private set; }

        [Header("Shared 2D Instanced Eye Assets")]
        [SerializeField] private Mesh eyeQuadMesh;
        [SerializeField] private Material eyeInstancedMaterial;
        [Tooltip("Placeholder slot for AUD-16 (subtle breathing / low organic hum loop).")]
        [SerializeField] private AudioClip ambientBreathClip;
        [Tooltip("Placeholder slot for AUD-18 (Floor 10 Intro Room layered breathing swarm).")]
        [SerializeField] private AudioClip introSwarmClip;

        [Header("Roaming Spawn Rules & Distances (Part B)")]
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
        [SerializeField] private float minEyeScale = 0.45f;
        [SerializeField] private float maxEyeScale = 1.38f;
        [SerializeField] private float maxPupilAngle = 32.0f;
        [SerializeField] private float baseEmissionIntensity = 0.88f;
        [SerializeField] private float fadeStartDistance = 14.0f;
        [SerializeField] private float fadeEndDistance = 28.0f;
        [SerializeField] private float gazeCenterConeDegrees = 22.0f;
        [SerializeField] private float gazeHoldToCloseSeconds = 0.50f;
        [SerializeField] private float eyeCloseStaggerMin = 0.10f;
        [SerializeField] private float eyeCloseStaggerMax = 0.30f;
        [SerializeField] private float eyeCloseAnimDuration = 0.40f;

        [Header("Audio Tuning")]
        [Range(0f, 1f)] [SerializeField] private float ambientBreathVolume = 0.11f;

        [Header("Debug Tools")]
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [SerializeField] private bool showDebugOverlay = false;
        [SerializeField] private Key toggleDebugOverlayKey = Key.F10;
#endif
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
        private WatcherIntroRoom _introRoom;
        private FloorDefinitionSO _floorDef;
        private FloorInstanceRoot _floorRoot;
        private PlayerController _player;
        private FlashlightController _flashlight;
        private Camera _mainCam;

        private readonly List<SpotEvaluation> _spotEvals = new List<SpotEvaluation>();
        private readonly Plane[] _frustumPlanes = new Plane[6];

        private WatcherMode _activeMode = WatcherMode.None;
        private int _appearancesThisFloor;
        private float _cooldownRemaining;
        private float _evalTimer;
        private float _gazeHoldTimer;
        private bool _wasActiveLastFrame;

        public WatcherGroup ActiveGroup => _group;
        public WatcherIntroRoom ActiveIntroRoom => _introRoom;
        public WatcherMode ActiveMode => _activeMode;
        public bool FloorEnabled => _activeMode == WatcherMode.Roaming;
        public int AppearancesThisFloor => _appearancesThisFloor;
        public float CooldownRemaining => _cooldownRemaining;
        public IReadOnlyList<SpotEvaluation> SpotEvaluations => _spotEvals;
        public Mesh SharedQuadMesh => eyeQuadMesh;
        public Material SharedEyeMaterial => eyeInstancedMaterial;
        public AudioClip IntroSwarmClip => introSwarmClip != null ? introSwarmClip : ProceduralAudioBank.WatcherIntroSwarmClip;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            if (eyeQuadMesh == null) eyeQuadMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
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
                var go = new GameObject("WatcherGroup_Instanced");
                go.transform.SetParent(transform, false);
                _group = go.AddComponent<WatcherGroup>();
            }
            _group.Initialize(eyeQuadMesh, eyeInstancedMaterial, ambientBreathClip);
        }

        public void ResetForFloor(FloorDefinitionSO floorDef, FloorInstanceRoot floorRoot, PlayerController player, FlashlightController flashlight)
        {
            EnsureGroupCreated();
            _group.HideImmediate();
            _introRoom?.AbortAndRestore();
            _introRoom = null;

            _floorDef = floorDef;
            _floorRoot = floorRoot;
            _player = player;
            _flashlight = flashlight;
            _mainCam = player != null ? player.PlayerCamera : Camera.main;

            _activeMode = floorDef != null ? floorDef.watcherMode : WatcherMode.None;
            _appearancesThisFloor = 0;
            _cooldownRemaining = 0f;
            _evalTimer = 0f;
            _gazeHoldTimer = 0f;
            _wasActiveLastFrame = false;
            _spotEvals.Clear();

            if (_activeMode == WatcherMode.IntroRoom && _floorRoot != null)
            {
                _introRoom = _floorRoot.GetComponentInChildren<WatcherIntroRoom>(true);
                if (_introRoom != null)
                {
                    _introRoom.InitializeForFloor(this, _player, _flashlight, _mainCam);
                }
            }
        }

        public void ClearAndStop()
        {
            _activeMode = WatcherMode.None;
            _gazeHoldTimer = 0f;
            _spotEvals.Clear();
            _group?.HideImmediate();
            _introRoom?.AbortAndRestore();
        }

        public void NotifyPlayerDiedOrReloading()
        {
            _group?.HideImmediate();
            _introRoom?.AbortAndRestore();
        }

        private void Update()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var kb = Keyboard.current;
            if (kb != null && kb[toggleDebugOverlayKey].wasPressedThisFrame)
                showDebugOverlay = !showDebugOverlay;
#endif

            if (_activeMode != WatcherMode.Roaming || _group == null || _floorRoot == null) return;

            if (_mainCam == null && _player != null) _mainCam = _player.PlayerCamera;
            if (_mainCam == null) _mainCam = Camera.main;
            if (_mainCam == null || _player == null) return;

            // Never operate during active cutscenes
            if (Act4EntranceCutscene.Instance != null && Act4EntranceCutscene.Instance.IsPlaying)
            {
                if (_group.IsVisible) _group.HideImmediate();
                return;
            }

            float dt = Time.deltaTime;
            bool isVisibleNow = _group.IsVisible;

            if (_wasActiveLastFrame && !isVisibleNow)
            {
                _cooldownRemaining = cooldownSeconds;
                _gazeHoldTimer = 0f;
            }
            _wasActiveLastFrame = isVisibleNow;

            if (_cooldownRemaining > 0f && !isVisibleNow)
                _cooldownRemaining = Mathf.Max(0f, _cooldownRemaining - dt);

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
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (showDebugOverlay)
                {
                    Vector3 camP = _mainCam.transform.position;
                    Vector3 camF = _mainCam.transform.forward;
                    for (int i = 0; i < _spotEvals.Count; i++)
                    {
                        var ev = _spotEvals[i];
                        Vector3 tp = ev.hasSurface ? ev.surfacePoint : ev.zone.transform.position;
                        Vector3 ts = tp - camP;
                        ev.distance = ts.magnitude;
                        ev.angleFromCamFwd = ts.sqrMagnitude > 0.001f ? Vector3.Angle(camF, ts.normalized) : 0f;
                        _spotEvals[i] = ev;
                    }
                }
#endif
                return;
            }

            _evalTimer -= dt;
            if (_evalTimer <= 0f)
            {
                _evalTimer = evaluationInterval;
                EvaluateAllSpots();

                if (_appearancesThisFloor < maxAppearancesPerFloor && _cooldownRemaining <= 0f)
                {
                    TrySpawnGeneral();
                }
            }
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

                eval.hasSurface = TryFindCorridorCenterNearZone(zone, out eval.surfacePoint, out eval.surfaceNormal);
                Vector3 testPos = eval.hasSurface ? eval.surfacePoint : zone.transform.position;

                eval.distance = Vector3.Distance(camPos, testPos);
                Vector3 toSpot = testPos - camPos;
                eval.angleFromCamFwd = toSpot.sqrMagnitude > 0.001f ? Vector3.Angle(camFwd, toSpot.normalized) : 0f;

                if (!sw.IsSwitchedOff || zone.IsLit)
                    eval.reason = "Light still ON";
                else if (!eval.hasSurface)
                    eval.reason = "No open dark spot found";
                else if (eval.distance < playerLeftSpotMinDistance)
                    eval.reason = $"Player too close ({eval.distance:F1}m < {playerLeftSpotMinDistance:F1}m)";
                else if (eval.distance < minSpawnDistance || eval.distance > maxSpawnDistance)
                    eval.reason = $"Distance out of range ({eval.distance:F1}m not in [{minSpawnDistance:F0},{maxSpawnDistance:F0}])";
                else if (IsIlluminatedByOtherLitZone(testPos, zone))
                    eval.reason = "Illuminated by another lit light";
                else if (flashOn && IsFlashlightAimedAt(testPos))
                    eval.reason = "Flashlight aimed at spot";
                else if (IsVisibleOnScreen(testPos, camPos))
                    eval.reason = "In player view (visible)";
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
            return SpawnAt(pick);
        }

        private bool SpawnAt(SpotEvaluation eval)
        {
            int count = Random.Range(minEyeCount, maxEyeCount + 1);
            Vector3 toCam = _mainCam.transform.position - eval.surfacePoint;
            toCam.y = 0f;
            Vector3 facing = toCam.sqrMagnitude > 0.01f ? toCam.normalized : eval.surfaceNormal;

            bool ok = _group.SpawnCluster(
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
                _mainCam,
                corridorHalfWidth: 1.12f,
                corridorHalfHeight: 0.72f);

            if (ok)
            {
                _appearancesThisFloor++;
                _gazeHoldTimer = 0f;
            }
            return ok;
        }

        private bool TryFindCorridorCenterNearZone(LightZone zone, out Vector3 centerPoint, out Vector3 axisNormal)
        {
            centerPoint = zone.transform.position;
            axisNormal = Vector3.forward;

            var light = zone.GetComponentInChildren<Light>(true);
            Vector3 origin = light != null ? light.transform.position : zone.transform.position;
            origin.y = 1.68f;

            float distXP = MeasureWallDist(origin, Vector3.right, 6.0f);
            float distXN = MeasureWallDist(origin, Vector3.left, 6.0f);
            float distZP = MeasureWallDist(origin, Vector3.forward, 6.0f);
            float distZN = MeasureWallDist(origin, Vector3.back, 6.0f);

            float spanX = distXP + distXN;
            float spanZ = distZP + distZN;

            Vector3 centered = origin;
            Vector3 axis = Vector3.back;
            if (spanX <= spanZ)
            {
                centered.x = origin.x + (distXP - distXN) * 0.5f;
                axis = distZP > distZN ? Vector3.back : Vector3.forward;
            }
            else
            {
                centered.z = origin.z + (distZP - distZN) * 0.5f;
                axis = distXP > distXN ? Vector3.left : Vector3.right;
            }

            // Never spawn directly in elevator / locked exit stairs threshold
            if (centered.x < -12.0f && centered.z > -7.2f && centered.z < -2.0f)
            {
                centered.x = Mathf.Max(centered.x, -12.45f);
                centered.z = centered.z >= -4.8f ? -1.2f : -8.0f;
            }

            centerPoint = centered;
            axisNormal = axis;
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

            string n = col.gameObject.name.ToLowerInvariant();
            if (n.Contains("door") || n.Contains("elevator") || n.Contains("cabin") || n.Contains("facade") ||
                n.Contains("stair") || n.Contains("glass") || n.Contains("switch") || n.Contains("sign") || n.Contains("vent"))
                return false;

            return true;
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
            return SpawnAt(pick.Value);
        }

        [ContextMenu("Debug: Start Floor 10 Intro From Beginning")]
        public void DebugStartIntroFromBeginning()
        {
            if (_introRoom != null) _introRoom.DebugStartFromBeginning();
        }

        [ContextMenu("Debug: Jump Intro To Waves")]
        public void DebugJumpIntroToWaves()
        {
            if (_introRoom != null) _introRoom.DebugJumpToStage(WatcherIntroRoom.IntroStage.WavesOpening);
        }

        [ContextMenu("Debug: Jump Intro To Hold All Open")]
        public void DebugJumpIntroToHoldOpen()
        {
            if (_introRoom != null) _introRoom.DebugJumpToStage(WatcherIntroRoom.IntroStage.HoldAllOpen);
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void OnGUI()
        {
            if (!showDebugOverlay || _activeMode == WatcherMode.None) return;
            var sb = new StringBuilder();
            sb.AppendLine($"<b>THE WATCHER DEBUG</b> (F10) | Floor: {_floorDef?.floorId} | Mode: {_activeMode}");

            if (_activeMode == WatcherMode.IntroRoom && _introRoom != null)
            {
                sb.AppendLine($"Intro Stage: {_introRoom.Stage} | t={_introRoom.StageElapsed:F2}s | Eyes: {_introRoom.OpenEyeCount}/{_introRoom.TotalPlannedEyes}");
                sb.AppendLine($"DoneFlag: {_introRoom.IsCompletedSaved} | DoorLocked: {_introRoom.IntroDoor?.IsLocked}");
            }
            else
            {
                sb.AppendLine($"State: {_group?.State} | Eyes: {_group?.ActiveEyeCount ?? 0} | Apps: {_appearancesThisFloor}/{maxAppearancesPerFloor} | CD: {_cooldownRemaining:F1}s | Gaze: {_gazeHoldTimer:F2}/{gazeHoldToCloseSeconds:F2}s");
                for (int i = 0; i < _spotEvals.Count; i++)
                {
                    var e = _spotEvals[i];
                    string col = e.eligible ? "#34F29E" : "#FF8888";
                    sb.AppendLine($"<color={col}>[{e.zone?.ZoneName}] d={e.distance:F1}m a={e.angleFromCamFwd:F0}° — {e.reason}</color>");
                }
            }
            GUI.Box(new Rect(14, 14, 540, 310), "");
            var style = new GUIStyle(GUI.skin.label) { richText = true, fontSize = 11 };
            GUI.Label(new Rect(22, 20, 524, 298), sb.ToString(), style);
        }
#endif

        private void OnDrawGizmos()
        {
            if (!drawDebugGizmos || !Application.isPlaying || _activeMode == WatcherMode.None) return;
            if (_activeMode == WatcherMode.Roaming)
            {
                for (int i = 0; i < _spotEvals.Count; i++)
                {
                    var e = _spotEvals[i];
                    if (!e.hasSurface) continue;
                    Gizmos.color = e.eligible ? Color.green : Color.red;
                    Gizmos.DrawWireSphere(e.surfacePoint, 0.30f);
                }
                if (_group != null && _group.IsVisible)
                {
                    Gizmos.color = Color.cyan;
                    Gizmos.DrawWireSphere(_group.AnchorCenter, 0.50f);
                }
            }
        }
    }
}

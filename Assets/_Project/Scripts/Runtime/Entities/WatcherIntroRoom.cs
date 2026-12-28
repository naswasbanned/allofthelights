using System.Collections.Generic;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Part A: Sealed Floor 10 Intro Room sequence ("West Cell", X=[-5,0], Z=[-4,+5], single door Door_F10_WestCell).
    /// Triggered by pressing the center standing switch inside the room.
    /// Locks door, kills room light & flashlight (cannot toggle F), drops ambient into silence,
    /// grows escalating waves of GPU-instanced 2D almond eyes across ALL inner walls & ceiling corners
    /// (~1 eye per 0.8m2, cap 300, ONE DrawMeshInstanced call!), holds all open tracking player,
    /// slams ALL eyes shut simultaneously (~0.1s) with TOTAL silence, then restores room light & unlocks door.
    /// Safe abort/restore on menu exit, floor reload, or death; NEVER saves checkpoint mid-sequence.
    /// </summary>
    public class WatcherIntroRoom : MonoBehaviour
    {
        public const string PrefKeyIntroRoomDone = "AOTL_WatcherIntroRoomDone";

        public enum IntroStage
        {
            Idle,
            ClosingDoorAndDark,
            WavesOpening,
            HoldAllOpen,
            SlamCloseAndSilence,
            PostSlamDark,
            Completed
        }

        [Header("Room References")]
        [SerializeField] private DoorController introDoor;
        [SerializeField] private LightZone introLightZone;
        [SerializeField] private LightSwitch centerStandingSwitch;
        [SerializeField] private BoxCollider roomInteriorBounds;

        [Header("Eye Density & Layout (All Tunable)")]
        [Tooltip("Target eyes per m2 of usable inner wall surface (with colossal/giant eyes eating larger patches).")]
        [SerializeField] private float eyeDensityPerSqM = 1.05f;
        [Range(20, 300)] [SerializeField] private int maxEyes = 300;
        [SerializeField] private float minWallHeight = 0.30f;
        [SerializeField] private float maxWallCeilingMargin = 0.25f;
        [SerializeField] private float minEyeWidth = 0.34f;
        [SerializeField] private float maxEyeWidth = 1.65f;
        [SerializeField] private float colossalHeroWidth = 3.15f;
        [SerializeField] private float giantEyeWidthMin = 1.80f;
        [SerializeField] private float giantEyeWidthMax = 2.30f;
        [SerializeField] private float wallOffsetMeters = 0.028f;
        [SerializeField] private bool includeCeilingEyes = true;
        [Range(0f, 0.55f)] [SerializeField] private float ceilingEyeRatio = 0.34f;

        [Header("Sequence Timing (Seconds) — Tight & Punchy")]
        [SerializeField] private float preDarkSilenceDuration = 1.8f;
        [SerializeField] private float waveTotalDuration = 15.0f;
        [SerializeField] private float eyeFadeInMin = 0.45f;
        [SerializeField] private float eyeFadeInMax = 0.85f;
        [SerializeField] private float holdAllOpenDuration = 4.2f;
        [SerializeField] private float slamCloseDuration = 0.28f;
        [SerializeField] private float postSlamDarkDuration = 1.25f;

        [Header("Visuals & Audio")]
        [SerializeField] private float maxPupilAngle = 48.0f;
        [SerializeField] private float introEmissionScale = 0.78f;
        [Range(0f, 1f)] [SerializeField] private float swarmAudioMaxVolume = 0.28f;
        [Range(0f, 1f)] [SerializeField] private float unlockBoltVolume = 0.78f;

        private WatcherDirector _director;
        private PlayerController _player;
        private FlashlightController _flashlight;
        private Camera _mainCam;
        private WatcherEyeInstancePool _pool;
        private AudioSource _swarmAudio;

        private IntroStage _stage = IntroStage.Idle;
        private float _stageTimer;
        private float _waveClock;
        private bool _sequenceActive;
        private bool _completedSaved;
        private bool _initialized;
        private bool _ambientSaved;
        private float _origAmbientIntensity = 1f;
        private float _origReflectionIntensity = 1f;

        // Cached original light intensities & fixture emissions so we restore cleanly without touching LightZone.cs
        private readonly List<Light> _roomLights = new List<Light>();
        private readonly List<float> _origIntensities = new List<float>();
        private readonly List<Renderer> _roomFixtures = new List<Renderer>();
        private readonly List<Color> _origFixtureEm = new List<Color>();
        private readonly List<Vector3> _placedPositions = new List<Vector3>();
        private readonly List<float> _placedRadii = new List<float>();

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        public IntroStage Stage => _stage;
        public float StageElapsed => _stageTimer;
        public bool IsSequenceActive => _sequenceActive;
        public bool IsCompletedSaved => _completedSaved;
        public DoorController IntroDoor => introDoor;
        public LightSwitch CenterSwitch => centerStandingSwitch;
        public int TotalPlannedEyes => _pool != null ? _pool.ActiveCount : 0;
        public int OpenEyeCount => _pool != null ? _pool.CountOpenOrOpening() : 0;
        public int FullyOpenEyeCount => _pool != null ? _pool.CountFullyOpen() : 0;

        public void ConfigureReferences(DoorController door, LightZone zone, LightSwitch sw, BoxCollider boundsCol)
        {
            introDoor = door;
            introLightZone = zone;
            centerStandingSwitch = sw;
            roomInteriorBounds = boundsCol;
        }

        public static void ResetIntroSaveFlag()
        {
            PlayerPrefs.DeleteKey(PrefKeyIntroRoomDone);
            PlayerPrefs.Save();
        }

        public void InitializeForFloor(WatcherDirector director, PlayerController player, FlashlightController flashlight, Camera mainCam)
        {
            _director = director;
            _player = player;
            _flashlight = flashlight;
            _mainCam = mainCam;

            if (_pool == null) _pool = new WatcherEyeInstancePool(300);

            if (_swarmAudio == null)
            {
                _swarmAudio = gameObject.AddComponent<AudioSource>();
                _swarmAudio.loop = true;
                _swarmAudio.playOnAwake = false;
                _swarmAudio.spatialBlend = 0.0f; // envelops the entire sealed dark room
                _swarmAudio.volume = 0f;
            }
            _swarmAudio.clip = _director != null ? _director.IntroSwarmClip : ProceduralAudioBank.WatcherIntroSwarmClip;

            CacheRoomLightsAndFixtures();
            // Always arm cleanly whenever Floor 10 is loaded/reloaded (built-in Floor 10 event — triggers once per visit!)
            _completedSaved = false;

            _stage = IntroStage.Idle;
            _sequenceActive = false;
            _stageTimer = 0f;
            _waveClock = 0f;
            _pool.Clear();
            _initialized = true;
        }

        private void CacheRoomLightsAndFixtures()
        {
            _roomLights.Clear();
            _origIntensities.Clear();
            _roomFixtures.Clear();
            _origFixtureEm.Clear();

            if (introLightZone == null) return;
            foreach (var l in introLightZone.GetComponentsInChildren<Light>(true))
            {
                if (l == null) continue;
                _roomLights.Add(l);
                _origIntensities.Add(l.intensity);
            }
            foreach (var r in introLightZone.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r == null) continue;
                _roomFixtures.Add(r);
                _origFixtureEm.Add(ArtPalette.LightUncannyGreen * 2.5f);
            }
        }

        private void OnDestroy()
        {
            if (_sequenceActive)
                AbortAndRestore();
        }

        private void Update()
        {
            // Read-only poll of LightSwitch state (never modifies LightSwitch.cs!)
            if (!_initialized || _completedSaved || _sequenceActive || _stage != IntroStage.Idle) return;
            if (centerStandingSwitch != null && centerStandingSwitch.IsSwitchedOff)
            {
                // If triggered remotely (e.g. [Tab] Trigger All Switches while standing outside EastAnnex),
                // do NOT lock the player's flashlight OFF out in the Floor 10 fog!
                if (roomInteriorBounds != null && _player != null)
                {
                    Bounds inside = roomInteriorBounds.bounds;
                    inside.Expand(0.6f);
                    if (!inside.Contains(_player.transform.position))
                    {
                        _completedSaved = true;
                        _stage = IntroStage.Completed;
                        if (_flashlight != null) _flashlight.SetInputEnabled(true);
                        return;
                    }
                }
                StartSequence();
            }
        }

        public void StartSequence()
        {
            if (_sequenceActive) return;
            _sequenceActive = true;
            _stage = IntroStage.ClosingDoorAndDark;
            _stageTimer = 0f;
            _waveClock = 0f;

            // Lock & close the single doorway with heavy door sound
            if (introDoor != null)
                introDoor.ForceCloseAndLock(playAudio: true, prompt: "Locked");

            // Pause fog drain if Switch_Head happened to be the last switch on Floor 10!
            GameLoopManager.Instance?.FogSystem?.SetCutscenePaused(true);

            // Kill room lights + force flashlight OFF & disabled until eyes slam shut!
            SetRoomLightsVisual(false);
            if (_flashlight != null)
            {
                _flashlight.SetState(false, silent: true);
                _flashlight.SetInputEnabled(false);
            }

            // Save baseline ambient & smoothly fade down during ClosingDoorAndDark (avoids jarring 1-frame door shading snap!)
            if (!_ambientSaved)
            {
                _ambientSaved = true;
                _origAmbientIntensity = RenderSettings.ambientIntensity;
                _origReflectionIntensity = RenderSettings.reflectionIntensity;
            }
            GameLoopManager.Instance?.SetRoomToneVolumeMultiplier(0.04f);
            if (_swarmAudio != null)
            {
                _swarmAudio.volume = 0f;
                if (_swarmAudio.isPlaying) _swarmAudio.Stop();
            }

            BuildWallAndCeilingEyeLayout();
        }

        public void AbortAndRestore()
        {
            if (!_initialized && !_sequenceActive) return;
            _sequenceActive = false;
            _pool?.Clear();
            if (_swarmAudio != null)
            {
                _swarmAudio.volume = 0f;
                if (_swarmAudio.isPlaying) _swarmAudio.Stop();
            }
            SetRoomLightsVisual(true);
            RestoreAmbient();
            if (introDoor != null) introDoor.SetLocked(false);
            if (_flashlight != null) _flashlight.SetInputEnabled(true);
            GameLoopManager.Instance?.FogSystem?.SetCutscenePaused(false);
            GameLoopManager.Instance?.SetRoomToneVolumeMultiplier(1.0f);
            _stage = _completedSaved ? IntroStage.Completed : IntroStage.Idle;
            _stageTimer = 0f;
            _waveClock = 0f;
        }

        private void RestoreAmbient()
        {
            if (!_ambientSaved) return;
            _ambientSaved = false;
            RenderSettings.ambientIntensity = _origAmbientIntensity;
            RenderSettings.reflectionIntensity = _origReflectionIntensity;
        }

        private void SetRoomLightsVisual(bool on)
        {
            for (int i = 0; i < _roomLights.Count; i++)
            {
                var l = _roomLights[i];
                if (l == null) continue;
                l.enabled = on;
                if (on && i < _origIntensities.Count) l.intensity = _origIntensities[i];
            }
            var mpb = new MaterialPropertyBlock();
            for (int i = 0; i < _roomFixtures.Count; i++)
            {
                var r = _roomFixtures[i];
                if (r == null) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetColor(EmissionColorId, on ? _origFixtureEm[i] : Color.black);
                r.SetPropertyBlock(mpb);
            }
        }

        /// <summary>
        /// Computes irregular, non-overlapping, raycast-snapped 2D eye slots across ALL 4 inner walls
        /// (0.3m up to ceiling - margin, skipping doorway) + optional ceiling/corner eyes.
        /// Density tuned by eyeDensityPerSqM (default ~1 eye per 0.8 m2, hard cap 300).
        /// </summary>
        private void BuildWallAndCeilingEyeLayout()
        {
            _pool.Clear();
            _placedPositions.Clear();
            _placedRadii.Clear();

            Bounds b = roomInteriorBounds != null
                ? roomInteriorBounds.bounds
                : new Bounds(new Vector3(-2.5f, 1.6f, 0.5f), new Vector3(4.65f, 3.1f, 8.65f));

            float w = b.size.x;
            float d = b.size.z;
            float hUsable = Mathf.Max(1.0f, b.size.y - minWallHeight - maxWallCeilingMargin);
            float perimeter = 2f * (w + d);
            float wallArea = Mathf.Max(10f, perimeter * hUsable - 3.3f); // minus single doorway

            int targetWallEyes = Mathf.Clamp(Mathf.RoundToInt(wallArea * eyeDensityPerSqM), 24, maxEyes);
            int targetCeilEyes = includeCeilingEyes ? Mathf.Min(maxEyes - targetWallEyes, Mathf.RoundToInt(targetWallEyes * ceilingEyeRatio)) : 0;

            Vector3 roomCenter = b.center;
            Vector3 doorCenter = introDoor != null ? introDoor.transform.position : new Vector3(-2.5f, 1.1f, b.max.z);

            // -----------------------------------------------------------------
            // STAGE 0: GUARANTEED INTIMIDATING HERO & GIANT ANCHOR EYES FIRST!
            // -----------------------------------------------------------------
            int placedSpecial = 0;
            // 0a. 1 COLOSSAL hero eye dead-center on the East back wall (space of ~3-4 normal eyes!)
            if (TryPlaceAnchorEye(new Vector3(roomCenter.x, 1.98f, roomCenter.z), Vector3.right, b, doorCenter, colossalHeroWidth, -3.0f, out int heroIdx))
                placedSpecial++;

            // 0b. 1 GIANT overhead ceiling eye directly above the standing switch looking straight down!
            int giantCeilIdx = -1;
            if (includeCeilingEyes && Physics.Raycast(new Vector3(roomCenter.x + 0.35f, roomCenter.y, roomCenter.z), Vector3.up, out RaycastHit ceilHit, 3.5f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!(ceilHit.collider is CharacterController) && ceilHit.normal.y < -0.75f)
                {
                    float gw = 2.45f;
                    Vector3 cp = ceilHit.point + ceilHit.normal * wallOffsetMeters;
                    _placedPositions.Add(cp);
                    _placedRadii.Add(gw * 0.36f);
                    giantCeilIdx = _pool.AddEye(cp, ceilHit.normal, gw, 7.0f, billboardBlend: 0.0f, 0f, Random.Range(0.75f, 1.05f), startVisibility: 0f, blinkMin: 3.6f, blinkMax: 9.5f);
                    placedSpecial++;
                }
            }

            // 0c. 3 GIANT flanking eyes (North wall, South wall, West wall above/beside doorway) for overwhelming surround presence
            var giantIdxList = new List<int>();
            if (giantCeilIdx >= 0) giantIdxList.Add(giantCeilIdx);
            Vector3[] gOrigins = {
                new Vector3(roomCenter.x + 1.2f, 2.05f, roomCenter.z), // North
                new Vector3(roomCenter.x - 0.8f, 1.85f, roomCenter.z), // South
                new Vector3(roomCenter.x,        2.82f, roomCenter.z), // West (above door!) -> fallback below
                new Vector3(roomCenter.x + 1.8f, 1.65f, roomCenter.z - 2.6f), // North secondary
                new Vector3(roomCenter.x - 1.5f, 1.95f, roomCenter.z + 2.4f), // South secondary
            };
            Vector3[] gDirs = { Vector3.forward, Vector3.back, Vector3.left, Vector3.forward, Vector3.back };
            for (int g = 0; g < gOrigins.Length; g++)
            {
                float gw = Random.Range(giantEyeWidthMin, giantEyeWidthMax);
                if (g == 2) gw = 1.55f; // fits cleanly on West wall above/beside door
                if (TryPlaceAnchorEye(gOrigins[g], gDirs[g], b, doorCenter, gw, Random.Range(-10f, 10f), out int gIdx))
                {
                    giantIdxList.Add(gIdx);
                    placedSpecial++;
                }
            }

            // -----------------------------------------------------------------
            // STAGE 1: HIGH-CONTRAST VARIED FILL ACROSS ALL 4 WALLS
            // -----------------------------------------------------------------
            int attempts = 0;
            int maxAttempts = targetWallEyes * 26;
            int placedWall = placedSpecial;

            while (placedWall < targetWallEyes && attempts < maxAttempts)
            {
                attempts++;
                float pick = Random.Range(0f, perimeter);
                Vector3 rayDir;
                Vector3 origin = roomCenter;
                float uY = Random.Range(b.min.y + minWallHeight, b.max.y - maxWallCeilingMargin);

                if (pick < w)
                {
                    origin = new Vector3(Random.Range(b.min.x + 0.25f, b.max.x - 0.25f), uY, roomCenter.z);
                    rayDir = Vector3.forward;
                }
                else if (pick < w * 2f)
                {
                    origin = new Vector3(Random.Range(b.min.x + 0.25f, b.max.x - 0.25f), uY, roomCenter.z);
                    rayDir = Vector3.back;
                }
                else if (pick < w * 2f + d)
                {
                    origin = new Vector3(roomCenter.x, uY, Random.Range(b.min.z + 0.25f, b.max.z - 0.25f));
                    rayDir = Vector3.right;
                }
                else
                {
                    origin = new Vector3(roomCenter.x, uY, Random.Range(b.min.z + 0.25f, b.max.z - 0.25f));
                    rayDir = Vector3.left;
                }

                if (!Physics.Raycast(origin, rayDir, out RaycastHit hit, Mathf.Max(w, d), ~0, QueryTriggerInteraction.Ignore))
                    continue;
                if (!IsCleanFlatWallHit(hit, b, doorCenter)) continue;

                // Dramatic bimodal size distribution: tiny watchers + mid + big intimidating eyes!
                float r = Random.value;
                float width = r < 0.36f
                    ? Random.Range(minEyeWidth, 0.56f)          // small eerie filler
                    : (r < 0.78f ? Random.Range(0.70f, 1.15f)   // medium-large
                                 : Random.Range(1.25f, maxEyeWidth)); // big intimidating!
                float radius = width * 0.34f;
                Vector3 pos = hit.point + hit.normal * wallOffsetMeters;

                if (OverlapsExisting(pos, radius)) continue;

                _placedPositions.Add(pos);
                _placedRadii.Add(radius);
                _pool.AddEye(pos, hit.normal, width, Random.Range(-13f, 13f), billboardBlend: 0.0f, 0f, Random.Range(eyeFadeInMin, eyeFadeInMax), startVisibility: 0f, blinkMin: 3.2f, blinkMax: 9.0f);
                placedWall++;
            }

            // -----------------------------------------------------------------
            // STAGE 2: DENSE CEILING EYES (more overhead presence!)
            // -----------------------------------------------------------------
            int placedCeil = 0;
            int ceilAttempts = 0;
            while (placedCeil < targetCeilEyes && ceilAttempts < targetCeilEyes * 22)
            {
                ceilAttempts++;
                Vector3 origin = new Vector3(
                    Random.Range(b.min.x + 0.45f, b.max.x - 0.45f),
                    roomCenter.y,
                    Random.Range(b.min.z + 0.45f, b.max.z - 0.45f));
                if (!Physics.Raycast(origin, Vector3.up, out RaycastHit hit, 3.5f, ~0, QueryTriggerInteraction.Ignore))
                    continue;
                if (hit.collider is CharacterController || hit.collider == roomInteriorBounds) continue;
                if (hit.normal.y > -0.75f) continue;

                // Avoid clipping the two dark overhead ceiling light fixture bars (X=17.0 & X=21.5, Z=1.0)
                if (Mathf.Abs(hit.point.z - 1.0f) < 0.72f &&
                    (Mathf.Abs(hit.point.x - 17.0f) < 1.15f || Mathf.Abs(hit.point.x - 21.5f) < 1.15f))
                    continue;

                float r = Random.value;
                float width = r < 0.35f ? Random.Range(minEyeWidth, 0.58f)
                            : (r < 0.80f ? Random.Range(0.72f, 1.20f) : Random.Range(1.25f, 1.72f));
                float radius = width * 0.34f;
                Vector3 pos = hit.point + hit.normal * wallOffsetMeters;
                if (OverlapsExisting(pos, radius)) continue;

                _placedPositions.Add(pos);
                _placedRadii.Add(radius);
                _pool.AddEye(pos, hit.normal, width, Random.Range(-28f, 28f), billboardBlend: 0.0f, 0f, Random.Range(eyeFadeInMin, eyeFadeInMax), startVisibility: 0f, blinkMin: 3.5f, blinkMax: 9.5f);
                placedCeil++;
            }

            // Assign escalating wave open-start timestamps while giving Hero & Giants unforgettable dramatic timing!
            AssignEscalatingWaveTimings(_pool.ActiveCount);
            if (heroIdx >= 0 && heroIdx < _pool.ActiveCount)
            {
                _pool.Eyes[heroIdx].openStartTime = 2.8f; // Colossal center eye slowly peels open early!
                _pool.Eyes[heroIdx].openDuration = 1.25f;
            }
            for (int k = 0; k < giantIdxList.Count; k++)
            {
                int gi = giantIdxList[k];
                if (gi >= 0 && gi < _pool.ActiveCount)
                {
                    _pool.Eyes[gi].openStartTime = Mathf.Clamp(4.0f + k * 1.45f, 2.0f, waveTotalDuration - 2.0f);
                    _pool.Eyes[gi].openDuration = 1.0f;
                }
            }
        }

        private bool TryPlaceAnchorEye(Vector3 origin, Vector3 dir, Bounds b, Vector3 doorCenter, float width, float roll, out int eyeIdx)
        {
            eyeIdx = -1;
            if (!Physics.Raycast(origin, dir, out RaycastHit hit, Mathf.Max(b.size.x, b.size.z), ~0, QueryTriggerInteraction.Ignore))
                return false;
            if (!IsCleanFlatWallHit(hit, b, doorCenter)) return false;

            float radius = width * 0.36f;
            Vector3 pos = hit.point + hit.normal * wallOffsetMeters;
            if (OverlapsExisting(pos, radius)) return false;

            _placedPositions.Add(pos);
            _placedRadii.Add(radius);
            eyeIdx = _pool.AddEye(pos, hit.normal, width, roll, billboardBlend: 0.0f, 0f, 1.05f, startVisibility: 0f, blinkMin: 3.8f, blinkMax: 10.0f);
            return eyeIdx >= 0;
        }

        private bool IsCleanFlatWallHit(RaycastHit hit, Bounds b, Vector3 doorCenter)
        {
            if (hit.collider is CharacterController || hit.collider == roomInteriorBounds) return false;
            if (Mathf.Abs(hit.normal.y) > 0.45f) return false;
            if (hit.collider.GetComponentInParent<DoorController>() != null) return false;
            if (hit.collider.GetComponentInParent<LightSwitch>() != null) return false;

            string colName = hit.collider.gameObject.name.ToLowerInvariant();
            if (colName.Contains("desk") || colName.Contains("chair") || colName.Contains("plank") ||
                colName.Contains("boarded") || colName.Contains("seal_") || colName.Contains("door") ||
                colName.Contains("frame") || colName.Contains("monitor") || colName.Contains("tower") ||
                colName.Contains("switch") || colName.Contains("pedestal") || colName.Contains("pc_"))
                return false;

            bool onOuterWall =
                Mathf.Abs(hit.point.x - b.min.x) < 0.25f ||
                Mathf.Abs(hit.point.x - b.max.x) < 0.25f ||
                Mathf.Abs(hit.point.z - b.min.z) < 0.25f ||
                Mathf.Abs(hit.point.z - b.max.z) < 0.25f;
            if (!onOuterWall) return false;

            Vector2 dh = new Vector2(hit.point.x - doorCenter.x, hit.point.z - doorCenter.z);
            if (dh.magnitude < 0.92f && hit.point.y < 2.38f) return false;
            if (hit.point.y < b.min.y + minWallHeight - 0.05f || hit.point.y > b.max.y - maxWallCeilingMargin + 0.05f) return false;
            return true;
        }

        private void AssignEscalatingWaveTimings(int count)
        {
            if (count <= 0) return;
            var order = new int[count];
            for (int i = 0; i < count; i++) order[i] = i;
            for (int i = count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }

            // Reserve final 1.2s of waveTotalDuration so last eye finishes fading cleanly before HoldAllOpen
            float span = Mathf.Max(4.0f, waveTotalDuration - eyeFadeInMax - 0.2f);
            int idx = 0;
            while (idx < count)
            {
                float progress = (float)idx / count;
                // Non-linear acceleration: slow eerie start, then surging clusters of 2-5!
                float tNormalized = Mathf.Pow(progress, 0.72f);
                float baseTime = tNormalized * span;
                int batchSize = progress < 0.18f ? 1 : (progress < 0.50f ? Random.Range(1, 3) : Random.Range(2, 6));
                for (int b = 0; b < batchSize && idx < count; b++)
                {
                    int eyeIdx = order[idx++];
                    _pool.Eyes[eyeIdx].openStartTime = Mathf.Max(0f, baseTime + Random.Range(0f, 0.22f));
                }
            }
        }

        private bool OverlapsExisting(Vector3 pos, float radius)
        {
            for (int i = 0; i < _placedPositions.Count; i++)
            {
                float minDist = radius + _placedRadii[i] + 0.02f;
                if ((_placedPositions[i] - pos).sqrMagnitude < minDist * minDist)
                    return true;
            }
            return false;
        }

        private void LateUpdate()
        {
            if (!_sequenceActive || _pool == null) return;

            float dt = Time.deltaTime;
            _stageTimer += dt;
            if (_mainCam == null) _mainCam = _player != null ? _player.PlayerCamera : Camera.main;

            switch (_stage)
            {
                case IntroStage.ClosingDoorAndDark:
                    if (_ambientSaved)
                    {
                        float fadeT = Mathf.Clamp01(_stageTimer / 0.55f);
                        RenderSettings.ambientIntensity = Mathf.Lerp(_origAmbientIntensity, 0.06f, fadeT);
                        RenderSettings.reflectionIntensity = Mathf.Lerp(_origReflectionIntensity, 0.08f, fadeT);
                    }
                    if (_stageTimer >= preDarkSilenceDuration)
                    {
                        _stage = IntroStage.WavesOpening;
                        _stageTimer = 0f;
                        _waveClock = 0f;
                        if (_swarmAudio != null && _swarmAudio.clip != null)
                        {
                            _swarmAudio.volume = 0f;
                            _swarmAudio.Play();
                        }
                    }
                    break;

                case IntroStage.WavesOpening:
                    _waveClock += dt;
                    if (_swarmAudio != null)
                    {
                        float p = Mathf.Clamp01(_waveClock / Mathf.Max(1f, waveTotalDuration));
                        _swarmAudio.volume = Mathf.Lerp(0.02f, swarmAudioMaxVolume, p * p) * GameSettingsManager.AmbienceVolumeScale;
                    }
                    if (_stageTimer >= waveTotalDuration)
                    {
                        _stage = IntroStage.HoldAllOpen;
                        _stageTimer = 0f;
                        _pool.ForceAllOpenImmediate();
                    }
                    break;

                case IntroStage.HoldAllOpen:
                    _waveClock += dt;
                    if (_swarmAudio != null)
                        _swarmAudio.volume = swarmAudioMaxVolume * GameSettingsManager.AmbienceVolumeScale;
                    if (_stageTimer >= holdAllOpenDuration)
                    {
                        // SIMULTANEOUS abrupt slam-shut (~0.1s) + TOTAL AUDIO CUT!
                        _stage = IntroStage.SlamCloseAndSilence;
                        _stageTimer = 0f;
                        _pool.TriggerSlamCloseAll(slamCloseDuration);
                        if (_swarmAudio != null)
                        {
                            _swarmAudio.volume = 0f;
                            _swarmAudio.Stop();
                        }
                        GameLoopManager.Instance?.SetRoomToneVolumeMultiplier(0.0f);
                    }
                    break;

                case IntroStage.SlamCloseAndSilence:
                    _waveClock += dt;
                    if (_stageTimer >= slamCloseDuration + 0.08f)
                    {
                        _stage = IntroStage.PostSlamDark;
                        _stageTimer = 0f;
                        _pool.Clear();
                    }
                    break;

                case IntroStage.PostSlamDark:
                    if (_stageTimer >= postSlamDarkDuration)
                    {
                        FinishSequence();
                    }
                    break;
            }

            // Draw all active eyes in ONE GPU-instanced call on Layer 0 / Main Camera ONLY!
            if (_pool.ActiveCount > 0 && _director != null && _stage >= IntroStage.WavesOpening && _stage <= IntroStage.SlamCloseAndSilence)
            {
                _pool.UpdateAndDraw(
                    _director.SharedQuadMesh,
                    _director.SharedEyeMaterial,
                    _mainCam,
                    dt,
                    _waveClock,
                    maxPupilAngle,
                    introEmissionScale,
                    fadeStartDist: 6.0f,
                    fadeEndDist: 16.0f,
                    lookSpeed: 5.5f,
                    minDistFade: 0.58f);
            }
        }

        private void FinishSequence()
        {
            _sequenceActive = false;
            _completedSaved = true;
            _stage = IntroStage.Completed;
            _stageTimer = 0f;
            _pool.Clear();

            // Leave room lights OFF after intro ends! Unlock AND open the door with bolt SFX + restore flashlight & ambient
            SetRoomLightsVisual(false);
            RestoreAmbient();
            if (introDoor != null)
            {
                introDoor.SetLocked(false);
                ProceduralAudioBank.PlayBoltUnlock(introDoor.transform.position, unlockBoltVolume);
                if (!introDoor.IsOpen)
                    introDoor.Interact(null);
            }
            if (_flashlight != null)
            {
                _flashlight.SetInputEnabled(true);
                // If Switch_Head was the final switch and fog phase already started, turn flashlight back ON automatically!
                if (GameLoopManager.Instance != null && GameLoopManager.Instance.CurrentPhase == FloorPhase.Escape && !_flashlight.IsOn)
                    _flashlight.SetState(true, silent: false);
            }
            GameLoopManager.Instance?.FogSystem?.SetCutscenePaused(false);
            GameLoopManager.Instance?.SetRoomToneVolumeMultiplier(1.0f);
        }

        // ---------------- DEBUG TOOLS ----------------
        public void DebugStartFromBeginning()
        {
            _completedSaved = false;
            ResetIntroSaveFlag();
            AbortAndRestore();
            StartSequence();
        }

        public void DebugJumpToStage(IntroStage target)
        {
            if (!_sequenceActive && target != IntroStage.Idle && target != IntroStage.Completed)
            {
                _completedSaved = false;
                StartSequence();
            }
            if (target == IntroStage.WavesOpening)
            {
                _stage = IntroStage.WavesOpening;
                _stageTimer = 0f;
                _waveClock = 0f;
            }
            else if (target == IntroStage.HoldAllOpen)
            {
                _stage = IntroStage.HoldAllOpen;
                _stageTimer = 0f;
                _waveClock = waveTotalDuration;
                _pool.ForceAllOpenImmediate();
            }
            else if (target == IntroStage.SlamCloseAndSilence)
            {
                _stage = IntroStage.SlamCloseAndSilence;
                _stageTimer = 0f;
                _pool.TriggerSlamCloseAll(slamCloseDuration);
                if (_swarmAudio != null) { _swarmAudio.volume = 0f; _swarmAudio.Stop(); }
                GameLoopManager.Instance?.SetRoomToneVolumeMultiplier(0f);
            }
            else if (target == IntroStage.Completed)
            {
                FinishSequence();
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Act 2 -> Act 3 Living Transition Setpiece (Lobby? / Floor_09B_FakeLobby):
    /// Begins as a warm, innocent Hotel Lobby right outside the Elevator. With every step the player
    /// takes away from the elevator, a world-space organic rot wave crawls across walls, floors,
    /// ceilings, columns, carpet, and trim — morphing clean Act 1 Hotel surfaces into weathered Act 3
    /// brutalist concrete & rusted steel. Running surges the decay wave forward faster.
    /// Side windows seal shut, headless mannequins materialize silently, the HOTEL sign flickers out,
    /// and reaching the East main exit slams it into SOLID BRICKS while rotting the lobby all the way
    /// back to the Elevator.
    /// </summary>
    public class Floor9BrickLobbyTwist : MonoBehaviour
    {
        private static readonly int MorphOriginId = Shader.PropertyToID("_LobbyMorphOrigin");
        private static readonly int MorphRadiusId = Shader.PropertyToID("_LobbyMorphRadius");
        private static readonly int MorphWidthId = Shader.PropertyToID("_LobbyMorphWidth");
        private static readonly int MorphBackfillId = Shader.PropertyToID("_LobbyMorphBackfill");

        [Header("Swappable Geometry")]
        [SerializeField] private List<GameObject> glassFacadeObjects = new List<GameObject>();
        [SerializeField] private List<GameObject> brickReplacementObjects = new List<GameObject>();
        [SerializeField] private List<GameObject> sideWindowGlassObjects = new List<GameObject>();
        [SerializeField] private List<GameObject> sideWindowShutterObjects = new List<GameObject>();
        [SerializeField] private List<GameObject> midStageHorrorObjects = new List<GameObject>();
        [SerializeField] private List<GameObject> lateStageHorrorObjects = new List<GameObject>();
        [SerializeField] private GameObject hotelSignObject;

        [Header("Lighting")]
        [SerializeField] private List<Light> lobbyLights = new List<Light>();
        [SerializeField] private List<Light> moonLights = new List<Light>();
        [SerializeField] private List<Renderer> fixtureRenderers = new List<Renderer>();

        [Header("Morph Tuning")]
        [SerializeField] private Vector3 elevatorOrigin = new Vector3(-13.8f, 0f, -6.0f);
        [SerializeField] private float morphWidth = 3.2f;
        [SerializeField] private float fullLobbyDistance = 17.5f;
        [SerializeField] private float brickTriggerX = 1.2f;

        private readonly List<float> _baseIntensities = new List<float>();
        private readonly List<Color> _baseColors = new List<Color>();
        private readonly List<float> _baseMoonIntensities = new List<float>();

        private float _maxDistReached;
        private float _morphRadius = -2.0f;
        private float _morphBackfill;
        private float _twistFactor;
        private bool _midHorrorShown;
        private bool _lateHorrorShown;
        private bool _signKilled;
        private bool _bricksTriggered;
        private bool _previewOverride;

        public bool BricksTriggered => _bricksTriggered;
        public float MorphRadius => _morphRadius;
        public float MorphProgress => _twistFactor;

        public void Configure(List<GameObject> glassObjs, List<GameObject> brickObjs, List<Light> lights)
        {
            glassFacadeObjects = glassObjs ?? new List<GameObject>();
            brickReplacementObjects = brickObjs ?? new List<GameObject>();
            lobbyLights = lights ?? new List<Light>();
        }

        public void ConfigureExtended(
            List<GameObject> sideGlass,
            List<GameObject> sideShutters,
            List<GameObject> midHorror,
            List<GameObject> lateHorror,
            List<Light> moons,
            List<Renderer> fixtures,
            GameObject hotelSign)
        {
            sideWindowGlassObjects = sideGlass ?? new List<GameObject>();
            sideWindowShutterObjects = sideShutters ?? new List<GameObject>();
            midStageHorrorObjects = midHorror ?? new List<GameObject>();
            lateStageHorrorObjects = lateHorror ?? new List<GameObject>();
            moonLights = moons ?? new List<Light>();
            fixtureRenderers = fixtures ?? new List<Renderer>();
            hotelSignObject = hotelSign;
        }

        public static void ResetGlobalMorph()
        {
            Shader.SetGlobalVector(MorphOriginId, new Vector4(-13.8f, 0f, -6.0f, 0f));
            Shader.SetGlobalFloat(MorphRadiusId, -50f);
            Shader.SetGlobalFloat(MorphWidthId, 3.2f);
            Shader.SetGlobalFloat(MorphBackfillId, 0f);
        }

        private void Awake()
        {
            _baseIntensities.Clear();
            _baseColors.Clear();
            foreach (var l in lobbyLights)
            {
                _baseIntensities.Add(l != null ? l.intensity : 18f);
                _baseColors.Add(l != null ? l.color : ArtPalette.LightOffice);
            }

            _baseMoonIntensities.Clear();
            foreach (var m in moonLights)
                _baseMoonIntensities.Add(m != null ? m.intensity : 5f);

            SetActiveList(glassFacadeObjects, true);
            SetActiveList(brickReplacementObjects, false);
            SetActiveList(sideWindowGlassObjects, true);
            SetActiveList(sideWindowShutterObjects, false);
            SetActiveList(midStageHorrorObjects, false);
            SetActiveList(lateStageHorrorObjects, false);
            if (hotelSignObject != null) hotelSignObject.SetActive(true);

            // Start 100% pristine right at the Elevator doorway (radius = -0.5 hides rot until player steps out!)
            _maxDistReached = 0f;
            _morphRadius = 0.0f;
            _morphBackfill = 0f;
            _twistFactor = 0f;
            ApplyGlobalShader();
        }

        private void Start()
        {
            var elev = FindFirstObjectByType<ElevatorController>();
            elev?.PrepareForFloor("L", unlockedAtStart: false, currentFloorIndex: 10);
        }

        private void OnDestroy()
        {
            ResetGlobalMorph();
        }

        public void SetMorphForPreview(float radius, float backfill, bool bricks, bool sideShutters, bool showMid, bool showLate, float twist)
        {
            _previewOverride = true;
            _morphRadius = radius;
            _morphBackfill = backfill;
            _bricksTriggered = bricks;
            _twistFactor = Mathf.Clamp01(twist);
            SetActiveList(glassFacadeObjects, !bricks);
            SetActiveList(brickReplacementObjects, bricks);
            SetActiveList(sideWindowGlassObjects, !sideShutters);
            SetActiveList(sideWindowShutterObjects, sideShutters);
            SetActiveList(midStageHorrorObjects, showMid);
            SetActiveList(lateStageHorrorObjects, showLate);
            if (hotelSignObject != null) hotelSignObject.SetActive(_twistFactor < 0.48f);
            ApplyGlobalShader();
            ApplyLightingAndAmbient(Time.time, 0f);
        }

        private void Update()
        {
            if (_previewOverride) return;

            var glm = GameLoopManager.Instance;
            if (glm == null || glm.Player == null) return;

            Vector3 pPos = glm.Player.transform.position;
            float distXZ = Vector2.Distance(new Vector2(pPos.x, pPos.z), new Vector2(elevatorOrigin.x, elevatorOrigin.z));

            // One-way ratchet: every step away permanently pulls the Act 3 decay further out from the Elevator!
            if (distXZ > _maxDistReached)
                _maxDistReached = distXZ;

            bool isSprinting = glm.Player.IsSprinting;
            bool isMoving = glm.Player.IsMoving;

            // Sprinting surges the rot wave faster with a wider forward lead right across your footsteps!
            float stepLead = _maxDistReached < 1.3f ? 0.0f : (_maxDistReached + (isSprinting ? 4.2f : 2.1f));
            float targetRadius = _bricksTriggered ? (fullLobbyDistance + 8.0f) : stepLead;
            float radiusRate = _bricksTriggered ? 9.5f : (isSprinting ? 6.4f : (isMoving ? 2.6f : 1.0f));
            _morphRadius = Mathf.MoveTowards(_morphRadius, targetRadius, Time.deltaTime * radiusRate);

            // Once bricks slam shut, backfill sweeps 0 -> 1 so turning around shows the entire lobby turned to Act 3!
            if (_bricksTriggered)
                _morphBackfill = Mathf.MoveTowards(_morphBackfill, 1f, Time.deltaTime * 0.55f);

            float desiredTwist = _bricksTriggered
                ? 1f
                : Mathf.Clamp01((_morphRadius + 1.0f) / (fullLobbyDistance * 0.92f));
            _twistFactor = Mathf.MoveTowards(_twistFactor, desiredTwist, Time.deltaTime * (_bricksTriggered ? 2.2f : (isSprinting ? 1.8f : 0.95f)));

            ApplyGlobalShader();
            ApplyLightingAndAmbient(Time.time, isSprinting ? 1f : 0f);

            // Subtle footstep-driven decay tension shake when sprinting into active rot
            if (isSprinting && _twistFactor > 0.15f && _twistFactor < 0.98f)
                glm.Player.SetRideShake(0.008f + _twistFactor * 0.009f);
            else if (glm.CurrentPhase != FloorPhase.Riding)
                glm.Player.SetRideShake(0f);

            // Progressive silent horror beats!
            if (!_midHorrorShown && _twistFactor >= 0.36f)
            {
                _midHorrorShown = true;
                SetActiveList(midStageHorrorObjects, true);
                ProceduralAudioBank.PlayPowerDown(new Vector3(-2.5f, 1.5f, -6f), 0.38f);
            }

            if (!_signKilled && _twistFactor >= 0.48f)
            {
                _signKilled = true;
                if (hotelSignObject != null) hotelSignObject.SetActive(false);
                ProceduralAudioBank.PlayFlashlightClick(new Vector3(-7.2f, 2.35f, 0.8f), false);
            }

            if (!_lateHorrorShown && _twistFactor >= 0.62f)
            {
                _lateHorrorShown = true;
                SetActiveList(sideWindowGlassObjects, false);
                SetActiveList(sideWindowShutterObjects, true);
                SetActiveList(lateStageHorrorObjects, true);
                ProceduralAudioBank.PlayDoor(new Vector3(-7f, 1.5f, -13f), opening: false);
                ProceduralAudioBank.PlayLockedRattle(new Vector3(-3f, 1.5f, 1f));
            }

            // Trigger East solid brick-wall seal once player pushes toward main hotel exit!
            if (!_bricksTriggered && pPos.x >= brickTriggerX)
            {
                _bricksTriggered = true;
                SetActiveList(glassFacadeObjects, false);
                SetActiveList(brickReplacementObjects, true);

                ProceduralAudioBank.PlayLockedRattle(new Vector3(6f, 1.5f, -6f));
                ProceduralAudioBank.PlayElevatorPanelExpand(new Vector3(5.8f, 1.6f, -6f));
                ProceduralAudioBank.PlayPowerDown(new Vector3(4.5f, 1.6f, -6f), 0.72f);

                var elev = FindFirstObjectByType<ElevatorController>();
                elev?.UnlockEscape();
                glm.Narrator?.Trigger(NarratorTrigger.BrickWallReveal);
            }
        }

        private void ApplyGlobalShader()
        {
            Shader.SetGlobalVector(MorphOriginId, new Vector4(elevatorOrigin.x, elevatorOrigin.y, elevatorOrigin.z, 0f));
            Shader.SetGlobalFloat(MorphRadiusId, _morphRadius);
            Shader.SetGlobalFloat(MorphWidthId, morphWidth);
            Shader.SetGlobalFloat(MorphBackfillId, _morphBackfill);
        }

        private void ApplyLightingAndAmbient(float timeNow, float sprintBoost)
        {
            // Clamp PerlinNoise strictly [0,1] before Pow (AGENTS.md Patch #3 — ZERO NaN bloom flashes!)
            Color midGreen = new Color(0.68f, 0.79f, 0.71f);
            Color act3Dread = Color.Lerp(new Color(0.76f, 0.80f, 0.79f), ArtPalette.SignalDanger, 0.24f);

            for (int i = 0; i < lobbyLights.Count; i++)
            {
                var l = lobbyLights[i];
                if (l == null) continue;

                Color targetCol = _twistFactor < 0.5f
                    ? Color.Lerp(_baseColors[i], midGreen, _twistFactor / 0.5f)
                    : Color.Lerp(midGreen, act3Dread, (_twistFactor - 0.5f) / 0.5f);
                l.color = targetCol;

                float nRaw = Mathf.Clamp01(Mathf.PerlinNoise(timeNow * (3.2f + i * 1.15f + sprintBoost * 2.5f), i * 17.3f));
                float flicker = _twistFactor > 0.22f
                    ? Mathf.Lerp(1f, 0.74f + 0.26f * Mathf.Pow(nRaw, 1.4f), Mathf.Clamp01((_twistFactor - 0.22f) / 0.55f))
                    : 1f;
                float dimCurve = Mathf.Lerp(1f, 0.92f, _twistFactor);
                l.intensity = _baseIntensities[i] * dimCurve * flicker;

                if (i < fixtureRenderers.Count && fixtureRenderers[i] != null)
                {
                    var mpb = new MaterialPropertyBlock();
                    fixtureRenderers[i].GetPropertyBlock(mpb);
                    mpb.SetColor("_BaseColor", targetCol);
                    mpb.SetColor("_EmissionColor", targetCol * Mathf.Lerp(2.0f, 1.35f, _twistFactor) * flicker);
                    fixtureRenderers[i].SetPropertyBlock(mpb);
                }
            }

            for (int m = 0; m < moonLights.Count; m++)
            {
                if (moonLights[m] != null)
                    moonLights[m].intensity = _baseMoonIntensities[m] * Mathf.Lerp(1f, 0.0f, Mathf.Clamp01((_twistFactor - 0.25f) / 0.37f));
            }

            // Keep alpha strictly 1.0 and keep decayed brutalist concrete vividly readable under flickering cold lamps!
            Color endSky = new Color(0.24f, 0.27f, 0.29f, 1f);
            Color endEq  = new Color(0.16f, 0.17f, 0.19f, 1f);
            Color endGnd = new Color(0.08f, 0.08f, 0.09f, 1f);
            RenderSettings.ambientSkyColor = Color.Lerp(ArtPalette.AmbientLitSky, endSky, _twistFactor);
            RenderSettings.ambientEquatorColor = Color.Lerp(ArtPalette.AmbientLitEquator, endEq, _twistFactor);
            RenderSettings.ambientGroundColor = Color.Lerp(ArtPalette.AmbientLitGround, endGnd, _twistFactor);
        }

        private static void SetActiveList(List<GameObject> list, bool active)
        {
            if (list == null) return;
            for (int i = 0; i < list.Count; i++)
                if (list[i] != null) list[i].SetActive(active);
        }
    }
}

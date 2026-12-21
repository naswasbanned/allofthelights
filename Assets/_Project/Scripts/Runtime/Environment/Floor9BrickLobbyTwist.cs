using System.Collections.Generic;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Act 2 -> Act 3 Living Transition Setpiece (Lobby? / Floor_09B_FakeLobby):
    /// ZERO change when the elevator doors open! Decay ONLY starts when the player physically
    /// steps onto the lobby floor (x > -13.55), stamping expanding organic Act 3 concrete/rust
    /// blooms strictly at each footstep (slow when walking, surging fast when sprinting).
    /// Side windows & the East main exit grow SOLID BRICKS course-by-course via LobbyBrickReveal.shader
    /// (zero sudden pop-in!) radiating directly from the player's touch point.
    /// </summary>
    public class Floor9BrickLobbyTwist : MonoBehaviour
    {
        private const int MaxTouchPoints = 32;

        private static readonly int TouchCountId = Shader.PropertyToID("_LobbyTouchCount");
        private static readonly int TouchPointsId = Shader.PropertyToID("_LobbyTouchPoints");
        private static readonly int MorphWidthId = Shader.PropertyToID("_LobbyMorphWidth");
        private static readonly int MorphBackfillId = Shader.PropertyToID("_LobbyMorphBackfill");
        private static readonly int EastBrickOriginId = Shader.PropertyToID("_EastBrickOrigin");
        private static readonly int EastBrickRadiusId = Shader.PropertyToID("_EastBrickRadius");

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

        [Header("Touch Morph Tuning")]
        [SerializeField] private float enterLobbyThresholdX = -13.55f;
        [SerializeField] private float stampSpacing = 0.72f;
        [SerializeField] private float morphWidth = 2.4f;
        [SerializeField] private float brickTriggerX = 2.2f;

        private readonly List<float> _baseIntensities = new List<float>();
        private readonly List<Color> _baseColors = new List<Color>();
        private readonly List<float> _baseMoonIntensities = new List<float>();

        private readonly Vector4[] _touchPoints = new Vector4[MaxTouchPoints];
        private int _touchCount;
        private Vector2 _lastStampXZ;
        private bool _hasEnteredLobby;
        private float _maxXReached = -16f;
        private float _morphBackfill;
        private float _twistFactor;

        private bool _eastBrickStarted;
        private Vector4 _eastBrickOrigin = new Vector4(6f, 1.2f, -6f, 0f);
        private float _eastBrickRadius = -1f;
        private bool _eastGlassHidden;
        private bool _sideGlassHidden;

        private bool _midHorrorShown;
        private bool _jumpscareShown;
        private bool _signKilled;
        private bool _bricksTriggered;
        private bool _previewOverride;
        private float _jumpscareFlashTimer;
        private Vector3 _jumpscareStartPos;
        private Vector3 _jumpscareTargetPos;
        private float _jumpscareLungeT = 1f;

        public bool BricksTriggered => _bricksTriggered;
        public bool HasEnteredLobby => _hasEnteredLobby;
        public int TouchCount => _touchCount;
        public float EastBrickRadius => _eastBrickRadius;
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
            Shader.SetGlobalInt(TouchCountId, 0);
            Shader.SetGlobalVectorArray(TouchPointsId, new Vector4[MaxTouchPoints]);
            Shader.SetGlobalFloat(MorphWidthId, 2.4f);
            Shader.SetGlobalFloat(MorphBackfillId, 0f);
            Shader.SetGlobalVector(EastBrickOriginId, new Vector4(6f, 1.2f, -6f, 0f));
            Shader.SetGlobalFloat(EastBrickRadiusId, -1f);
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

            // Keep BrickSeal objects active from frame 0 — LobbyBrickReveal.shader starts them 100% clipped (invisible + 0 shadow)
            // so individual brick courses grow organically with ZERO sudden pop-in!
            SetActiveList(glassFacadeObjects, true);
            SetActiveList(brickReplacementObjects, true);
            SetActiveList(sideWindowGlassObjects, true);
            SetActiveList(sideWindowShutterObjects, true);
            SetActiveList(midStageHorrorObjects, false);
            SetActiveList(lateStageHorrorObjects, false);
            if (hotelSignObject != null) hotelSignObject.SetActive(true);

            _touchCount = 0;
            System.Array.Clear(_touchPoints, 0, _touchPoints.Length);
            _hasEnteredLobby = false;
            _maxXReached = -16f;
            _morphBackfill = 0f;
            _twistFactor = 0f;
            _eastBrickStarted = false;
            _eastBrickRadius = -1f;
            _eastGlassHidden = false;
            _sideGlassHidden = false;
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

        public void SetTouchPreviewForCapture(
            Vector4[] stamps,
            float eastBrickRadius,
            Vector3 eastBrickOrigin,
            float backfill,
            bool showMid,
            bool showLate,
            float twist)
        {
            _previewOverride = true;
            System.Array.Clear(_touchPoints, 0, _touchPoints.Length);
            _touchCount = 0;
            if (stamps != null)
            {
                _touchCount = Mathf.Min(stamps.Length, MaxTouchPoints);
                for (int i = 0; i < _touchCount; i++) _touchPoints[i] = stamps[i];
            }
            _eastBrickOrigin = new Vector4(eastBrickOrigin.x, eastBrickOrigin.y, eastBrickOrigin.z, 0f);
            _eastBrickRadius = eastBrickRadius;
            _morphBackfill = backfill;
            _twistFactor = Mathf.Clamp01(twist);

            SetActiveList(glassFacadeObjects, eastBrickRadius < 8.5f);
            SetActiveList(brickReplacementObjects, true);
            SetActiveList(sideWindowGlassObjects, _twistFactor < 0.88f);
            SetActiveList(sideWindowShutterObjects, true);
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
            bool isSprinting = glm.Player.IsSprinting;

            // STRICT RULE: Zero change while player is still inside Elevator! Wait until they physically step onto Lobby? floor!
            if (!_hasEnteredLobby)
            {
                if (pPos.x > enterLobbyThresholdX)
                {
                    _hasEnteredLobby = true;
                    AddTouchStamp(pPos.x, pPos.z, 0.25f);
                }
                else
                {
                    return;
                }
            }

            if (pPos.x > _maxXReached)
                _maxXReached = pPos.x;

            // Drop a fresh decay stamp wherever the player's shoes actually step
            Vector2 pXZ = new Vector2(pPos.x, pPos.z);
            if (Vector2.Distance(pXZ, _lastStampXZ) >= stampSpacing)
            {
                AddTouchStamp(pPos.x, pPos.z, 0.25f);
            }

            // Expand existing touch blooms organically (slow when walking, surging fast when sprinting!)
            float growRate = _eastBrickStarted ? 2.8f : (isSprinting ? 1.25f : 0.34f);
            float maxRad = _eastBrickStarted ? 16.0f : (isSprinting ? 6.2f : 3.6f);
            for (int i = 0; i < _touchCount; i++)
            {
                Vector4 tp = _touchPoints[i];
                if (tp.z < maxRad)
                    tp.z = Mathf.Min(maxRad, tp.z + Time.deltaTime * growRate);
                _touchPoints[i] = tp;
            }

            // Progressive horror curve tied strictly to how deeply the player has walked across Lobby?
            float desiredTwist = _eastBrickStarted
                ? 1f
                : Mathf.Clamp01(Mathf.InverseLerp(enterLobbyThresholdX, brickTriggerX, _maxXReached));
            _twistFactor = Mathf.MoveTowards(_twistFactor, desiredTwist, Time.deltaTime * (_eastBrickStarted ? 1.2f : (isSprinting ? 1.4f : 0.65f)));

            // Start East Main Exit BRICK GROWTH smoothly right from the player's touch point!
            if (!_eastBrickStarted && pPos.x >= brickTriggerX)
            {
                _eastBrickStarted = true;
                _eastBrickOrigin = new Vector4(6f, Mathf.Clamp(pPos.y + 1.0f, 0.6f, 2.2f), pPos.z, 0f);
                _eastBrickRadius = 0.05f;
                ProceduralAudioBank.PlayLockedRattle(new Vector3(6f, 1.5f, pPos.z));
                ProceduralAudioBank.PlayPowerDown(new Vector3(4.5f, 1.6f, -6f), 0.58f);
            }

            if (_eastBrickStarted)
            {
                _eastBrickRadius = Mathf.MoveTowards(_eastBrickRadius, 10.5f, Time.deltaTime * 4.2f);
                _morphBackfill = Mathf.MoveTowards(_morphBackfill, 1f, Time.deltaTime * 0.44f);

                if (!_eastGlassHidden && _eastBrickRadius >= 8.8f)
                {
                    _eastGlassHidden = true;
                    SetActiveList(glassFacadeObjects, false);
                }

                if (!_bricksTriggered && _eastBrickRadius >= 5.0f)
                {
                    _bricksTriggered = true;
                    ProceduralAudioBank.PlayElevatorPanelExpand(new Vector3(5.8f, 1.6f, -6f));
                    var elev = FindFirstObjectByType<ElevatorController>();
                    elev?.UnlockEscape();
                    glm.Narrator?.Trigger(NarratorTrigger.BrickWallReveal);
                }
            }

            // Hide original side glass only after brick reveal has covered the window
            if (!_sideGlassHidden && _morphBackfill >= 0.88f)
            {
                _sideGlassHidden = true;
                SetActiveList(sideWindowGlassObjects, false);
            }

            ApplyGlobalShader();
            ApplyLightingAndAmbient(Time.time, isSprinting ? 1f : 0f);

            if (isSprinting && _twistFactor > 0.15f && _twistFactor < 0.98f)
                glm.Player.SetRideShake(0.008f + _twistFactor * 0.009f);
            else if (glm.CurrentPhase != FloorPhase.Riding)
                glm.Player.SetRideShake(0f);

            // Silent horror beats ONLY AFTER player has walked PAST them (columns at x=-1.3, desk at x=-6.2)!
            if (!_midHorrorShown && pPos.x >= 0.4f)
            {
                _midHorrorShown = true;
                SetActiveList(midStageHorrorObjects, true);
                ProceduralAudioBank.PlayPowerDown(new Vector3(-2.5f, 1.5f, -6f), 0.35f);
            }

            if (!_signKilled && _twistFactor >= 0.48f)
            {
                _signKilled = true;
                if (hotelSignObject != null) hotelSignObject.SetActive(false);
                ProceduralAudioBank.PlayFlashlightClick(new Vector3(-7.2f, 2.35f, 0.8f), false);
            }

            // FINAL JUMPSCARE mannequin right as the player gets close to the brick-morphing East exit!
            if (!_jumpscareShown && pPos.x >= 2.9f)
            {
                _jumpscareShown = true;
                _jumpscareFlashTimer = 0.65f;
                _jumpscareLungeT = 0f;

                if (lateStageHorrorObjects != null && lateStageHorrorObjects.Count > 0 && lateStageHorrorObjects[0] != null)
                {
                    var mGo = lateStageHorrorObjects[0];
                    float spawnX = Mathf.Min(5.25f, pPos.x + 1.95f);
                    float targetX = Mathf.Min(5.05f, pPos.x + 1.25f);
                    _jumpscareStartPos = new Vector3(spawnX, 0f, pPos.z);
                    _jumpscareTargetPos = new Vector3(targetX, 0f, pPos.z);
                    mGo.transform.position = _jumpscareStartPos;
                    mGo.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
                    mGo.SetActive(true);
                }
                else
                {
                    SetActiveList(lateStageHorrorObjects, true);
                }

                glm.Player.PlayJumpscareJolt();
                ProceduralAudioBank.PlayElevatorPanelExpand(pPos + Vector3.right * 1.3f);
                ProceduralAudioBank.PlayPowerDown(pPos + Vector3.right * 1.3f, 0.95f);
                ProceduralAudioBank.PlayLockedRattle(new Vector3(5.8f, 1.5f, pPos.z));
                ProceduralAudioBank.PlayVentRelease(pPos + Vector3.right * 1.5f);
            }

            if (_jumpscareLungeT < 1f && lateStageHorrorObjects != null && lateStageHorrorObjects.Count > 0 && lateStageHorrorObjects[0] != null)
            {
                _jumpscareLungeT = Mathf.Min(1f, _jumpscareLungeT + Time.deltaTime / 0.11f);
                float e = 1f - Mathf.Pow(1f - _jumpscareLungeT, 3f);
                lateStageHorrorObjects[0].transform.position = Vector3.Lerp(_jumpscareStartPos, _jumpscareTargetPos, e);
            }
            if (_jumpscareFlashTimer > 0f)
                _jumpscareFlashTimer = Mathf.Max(0f, _jumpscareFlashTimer - Time.deltaTime);
        }

        private void AddTouchStamp(float x, float z, float startRadius)
        {
            _lastStampXZ = new Vector2(x, z);
            if (_touchCount < MaxTouchPoints)
            {
                _touchPoints[_touchCount] = new Vector4(x, z, startRadius, 1f);
                _touchCount++;
            }
            else
            {
                // Replace oldest stamp while keeping its area already rotted via twist/backfill or shift
                int replaceIdx = 1 + (Time.frameCount % (MaxTouchPoints - 1));
                _touchPoints[replaceIdx] = new Vector4(x, z, startRadius, 1f);
            }
        }

        private void ApplyGlobalShader()
        {
            Shader.SetGlobalInt(TouchCountId, _touchCount);
            Shader.SetGlobalVectorArray(TouchPointsId, _touchPoints);
            Shader.SetGlobalFloat(MorphWidthId, morphWidth);
            Shader.SetGlobalFloat(MorphBackfillId, _morphBackfill);
            Shader.SetGlobalVector(EastBrickOriginId, _eastBrickOrigin);
            Shader.SetGlobalFloat(EastBrickRadiusId, _eastBrickRadius);
        }

        private void ApplyLightingAndAmbient(float timeNow, float sprintBoost)
        {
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
                float strobe = (_jumpscareFlashTimer > 0f && i == 3)
                    ? (1f + 0.85f * Mathf.Abs(Mathf.Sin(_jumpscareFlashTimer * 42f)))
                    : 1f;
                if (_jumpscareFlashTimer > 0f && i == 3)
                    targetCol = Color.Lerp(targetCol, ArtPalette.SignalDanger, 0.65f);
                l.color = targetCol;
                l.intensity = _baseIntensities[i] * dimCurve * flicker * strobe;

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
                    moonLights[m].intensity = _baseMoonIntensities[m] * Mathf.Lerp(1f, 0.0f, Mathf.Clamp01((_twistFactor - 0.35f) / 0.45f));
            }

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

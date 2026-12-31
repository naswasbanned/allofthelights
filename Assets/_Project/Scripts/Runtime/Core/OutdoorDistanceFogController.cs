using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace AllOfTheLights
{
    /// <summary>
    /// Single Inspector-tunable controller for native URP ExponentialSquared distance fog on outdoor floors.
    /// Keeps indoor floors (including Turbine Hall F17 and Outer Lobby F18) completely fog-free,
    /// syncs main camera farClipPlane/backgroundColor for zero-seam horizon blending, updates trilight
    /// ambient + reflections on mood changes, and leaves ViewmodelCamera completely untouched.
    /// </summary>
    [DisallowMultipleComponent]
    public class OutdoorDistanceFogController : MonoBehaviour
    {
        [Serializable]
        public struct FogMoodPreset
        {
            [Tooltip("Fog and horizon clear color. Match the sky color at the horizon to avoid seams.")]
            public Color fogColor;
            [Tooltip("ExponentialSquared fog density. ~0.020 reaches ~98% fog at 100m.")]
            [Range(0f, 0.08f)]
            public float fogDensity;
            [Tooltip("Trilight ambient sky color updated together with fog color.")]
            public Color ambientSky;
            [Tooltip("Trilight ambient equator color updated together with fog color.")]
            public Color ambientEquator;
            [Tooltip("Trilight ambient ground color updated together with fog color.")]
            public Color ambientGround;
            [Tooltip("Environment reflection intensity paired with this mood.")]
            [Range(0f, 1.5f)]
            public float reflectionIntensity;
        }

        [Header("Master Toggle & Live Preview")]
        [SerializeField] private bool enableDistanceFog = true;
        [Tooltip("Optional override to test Day / Dusk / Night directly in Play Mode. Leave None to follow each floor's outdoorFogMood (indoor floors stay off).")]
        [SerializeField] private OutdoorFogMood previewMoodOverride = OutdoorFogMood.None;

        [Header("Main Camera Clipping (ViewmodelCamera stays unaffected)")]
        [Tooltip("Main camera far clip plane on outdoor floors — just past where ExponentialSquared fog reaches ~99.8% opacity.")]
        [SerializeField] private float outdoorFarClipPlane = 125f;
        [Tooltip("Main camera far clip plane restored on indoor floors when distance fog is off.")]
        [SerializeField] private float indoorFarClipPlane = 380f;
        [Tooltip("Main camera clear color restored on indoor floors.")]
        [SerializeField] private Color indoorClearColor = new Color(0.0196f, 0.0314f, 0.0588f, 1f);
        [Tooltip("Reflection intensity restored on indoor floors.")]
        [SerializeField, Range(0f, 1.5f)] private float indoorReflectionIntensity = 1.0f;

        [Header("Time-of-Day Presets")]
        [SerializeField] private FogMoodPreset dayPreset = new FogMoodPreset
        {
            fogColor = new Color(0.7765f, 0.8196f, 0.8392f, 1f),       // #C6D1D6 cool-neutral mist (keeps yellow cranes warm!)
            fogDensity = 0.020f,
            ambientSky = new Color(0.8078f, 0.8392f, 0.8627f, 1f),     // #CED6DC neutral daylight sky
            ambientEquator = new Color(0.6588f, 0.6941f, 0.7216f, 1f), // #A8B1B8
            ambientGround = new Color(0.5059f, 0.5373f, 0.5647f, 1f),  // #818990
            reflectionIntensity = 1.0f
        };

        [SerializeField] private FogMoodPreset duskPreset = new FogMoodPreset
        {
            fogColor = new Color(0.2353f, 0.2078f, 0.2588f, 1f),       // #3C3542 dark gray with faint warm tint
            fogDensity = 0.023f,
            ambientSky = new Color(0.3569f, 0.4706f, 0.6392f, 1f),     // ArtPalette.AmbientAct4DuskSky (#5B78A3)
            ambientEquator = new Color(0.2471f, 0.3216f, 0.4392f, 1f), // ArtPalette.AmbientAct4DuskEquator (#3F5270)
            ambientGround = new Color(0.1647f, 0.2039f, 0.2667f, 1f),  // ArtPalette.AmbientAct4DuskGround (#2A3444)
            reflectionIntensity = 0.55f
        };

        [SerializeField] private FogMoodPreset nightPreset = new FogMoodPreset
        {
            fogColor = new Color(0.1098f, 0.1686f, 0.2588f, 1f),       // #1C2B42 deep blue-gray (stays visibly non-black post-ACES)
            fogDensity = 0.026f,
            ambientSky = new Color(0.1451f, 0.2157f, 0.3216f, 1f),     // #253752
            ambientEquator = new Color(0.0941f, 0.1451f, 0.2196f, 1f), // #182538
            ambientGround = new Color(0.0471f, 0.0745f, 0.1176f, 1f),  // #0C131E
            reflectionIntensity = 0.35f
        };

        [SerializeField] private FogMoodPreset goldenPreset = new FogMoodPreset
        {
            fogColor = new Color(0.8431f, 0.7255f, 0.5255f, 1f),       // #D7B986 warm golden-dawn horizon mist (Floor 18 Outer Lobby)
            fogDensity = 0.012f,
            ambientSky = new Color(0.9490f, 0.8235f, 0.6431f, 1f),     // Matches FloorConfig_Act4_F18 ambientLitSky
            ambientEquator = new Color(0.7882f, 0.6510f, 0.5098f, 1f),
            ambientGround = new Color(0.5569f, 0.4588f, 0.3765f, 1f),
            reflectionIntensity = 0.85f
        };

        [SerializeField] private FogMoodPreset pureWhitePreset = new FogMoodPreset
        {
            fogColor = new Color(0.9608f, 0.9686f, 0.9804f, 1f),       // #F5F7FA limitless pure-white clinical expanse (Act 6 / Act 7)
            fogDensity = 0.010f,
            ambientSky = new Color(0.9490f, 0.9608f, 0.9804f, 1f),
            ambientEquator = new Color(0.8784f, 0.8980f, 0.9255f, 1f),
            ambientGround = new Color(0.7961f, 0.8235f, 0.8588f, 1f),
            reflectionIntensity = 0.85f
        };

        private OutdoorFogMood _floorMood = OutdoorFogMood.None;
        private OutdoorFogMood _appliedMood = OutdoorFogMood.None;
        private bool _floorClearPlayerArea;
        private float _floorFogStartDist = 28f;
        private float _floorFogEndDist = 108f;
        private bool _appliedClearPlayerArea;
        private bool _appliedEnabled;
        private bool _hasAppliedOnce;
        private bool _pendingValidateApply;
        private Camera _cachedMainCam;

        public OutdoorFogMood FloorMood => _floorMood;
        public OutdoorFogMood PreviewMoodOverride => previewMoodOverride;
        public OutdoorFogMood EffectiveMood => ResolveEffectiveMood();
        public bool HasActiveOutdoorFog => enableDistanceFog && ResolveEffectiveMood() != OutdoorFogMood.None;

        /// <summary>
        /// Fired whenever ambient colors change due to mood application or live Inspector tweaking.
        /// Args: (isOutdoorActive, ambientSky, ambientEquator, ambientGround).
        /// </summary>
        public event Action<bool, Color, Color, Color> OnMoodApplied;

        private void Awake()
        {
            SyncPaletteDefaultsIfUninitialized();
        }

        private void OnValidate()
        {
            outdoorFarClipPlane = Mathf.Max(20f, outdoorFarClipPlane);
            indoorFarClipPlane = Mathf.Max(50f, indoorFarClipPlane);
            if (Application.isPlaying)
                _pendingValidateApply = true;
        }

        private void Update()
        {
            if (_pendingValidateApply)
            {
                _pendingValidateApply = false;
                ApplyCurrentState(forceRefreshGI: true);
            }
        }

        private void SyncPaletteDefaultsIfUninitialized()
        {
            if (indoorClearColor.a <= 0f)
                indoorClearColor = ArtPalette.CameraBackdropDark;
        }

        public OutdoorFogMood ResolveEffectiveMood()
        {
            if (!enableDistanceFog)
                return OutdoorFogMood.None;
            return previewMoodOverride != OutdoorFogMood.None ? previewMoodOverride : _floorMood;
        }

        public bool TryGetActiveAmbient(out Color sky, out Color equator, out Color ground)
        {
            OutdoorFogMood effective = ResolveEffectiveMood();
            if (effective == OutdoorFogMood.None)
            {
                sky = default;
                equator = default;
                ground = default;
                return false;
            }

            FogMoodPreset preset = GetPreset(effective);
            sky = preset.ambientSky;
            equator = preset.ambientEquator;
            ground = preset.ambientGround;
            return true;
        }

        public FogMoodPreset GetPreset(OutdoorFogMood mood)
        {
            switch (mood)
            {
                case OutdoorFogMood.Day:       return dayPreset;
                case OutdoorFogMood.Dusk:      return duskPreset;
                case OutdoorFogMood.Night:     return nightPreset;
                case OutdoorFogMood.Golden:    return goldenPreset;
                case OutdoorFogMood.PureWhite: return pureWhitePreset;
                default:                       return dayPreset;
            }
        }

        public void SetPreviewMood(OutdoorFogMood mood)
        {
            previewMoodOverride = mood;
            ApplyCurrentState(forceRefreshGI: true);
        }

        /// <summary>
        /// Applies outdoor distance fog settings for the loaded floor (or disables fog completely on indoor floors).
        /// Returns true when an outdoor mood preset is active and outputs its paired trilight ambient colors.
        /// </summary>
        public bool ApplyForFloor(
            OutdoorFogMood floorMood,
            Camera mainCam,
            out Color ambientSky,
            out Color ambientEquator,
            out Color ambientGround)
        {
            return ApplyForFloor(floorMood, mainCam, clearPlayerArea: false, fogStartDist: 28f, fogEndDist: 108f, out ambientSky, out ambientEquator, out ambientGround);
        }

        public bool ApplyForFloor(
            OutdoorFogMood floorMood,
            Camera mainCam,
            bool clearPlayerArea,
            float fogStartDist,
            float fogEndDist,
            out Color ambientSky,
            out Color ambientEquator,
            out Color ambientGround)
        {
            _floorMood = floorMood;
            _floorClearPlayerArea = clearPlayerArea;
            _floorFogStartDist = Mathf.Max(0f, fogStartDist);
            _floorFogEndDist = Mathf.Max(_floorFogStartDist + 5f, fogEndDist);
            if (mainCam != null)
                _cachedMainCam = mainCam;

            ApplyCurrentState(forceRefreshGI: false);
            return TryGetActiveAmbient(out ambientSky, out ambientEquator, out ambientGround);
        }

        private void ApplyCurrentState(bool forceRefreshGI)
        {
            Camera cam = _cachedMainCam;
            if (cam == null && GameLoopManager.Instance != null && GameLoopManager.Instance.Player != null)
            {
                cam = GameLoopManager.Instance.Player.PlayerCamera;
                _cachedMainCam = cam;
            }

            OutdoorFogMood effective = ResolveEffectiveMood();
            bool shouldEnable = enableDistanceFog && effective != OutdoorFogMood.None;
            bool useClearNear = _floorClearPlayerArea && previewMoodOverride == OutdoorFogMood.None;
            bool moodChanged = !_hasAppliedOnce || _appliedMood != effective || _appliedEnabled != shouldEnable || _appliedClearPlayerArea != useClearNear;

            if (shouldEnable)
            {
                FogMoodPreset preset = GetPreset(effective);
                RenderSettings.fog = true;
                RenderSettings.fogColor = preset.fogColor;
                if (useClearNear)
                {
                    // Floor 14 special: zero fog in the player area, ramping smoothly into far & bottom haze!
                    RenderSettings.fogMode = FogMode.Linear;
                    RenderSettings.fogStartDistance = _floorFogStartDist;
                    RenderSettings.fogEndDistance = _floorFogEndDist;
                }
                else
                {
                    RenderSettings.fogMode = FogMode.ExponentialSquared;
                    RenderSettings.fogDensity = preset.fogDensity;
                }

                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = preset.ambientSky;
                RenderSettings.ambientEquatorColor = preset.ambientEquator;
                RenderSettings.ambientGroundColor = preset.ambientGround;
                bool isLowTier = GameSettingsManager.Instance != null && GameSettingsManager.Instance.QualityTier == GraphicsQualityTier.Low;
                RenderSettings.reflectionIntensity = isLowTier ? 0f : preset.reflectionIntensity;

                if (cam != null)
                {
                    cam.farClipPlane = useClearNear ? Mathf.Max(outdoorFarClipPlane, _floorFogEndDist + 45f) : outdoorFarClipPlane;
                    cam.clearFlags = CameraClearFlags.SolidColor;
                    cam.backgroundColor = preset.fogColor;
                }

                _appliedMood = effective;
                _appliedEnabled = true;
                _appliedClearPlayerArea = useClearNear;
                _hasAppliedOnce = true;

                if (moodChanged || forceRefreshGI)
                    DynamicGI.UpdateEnvironment();

                OnMoodApplied?.Invoke(true, preset.ambientSky, preset.ambientEquator, preset.ambientGround);
            }
            else
            {
                RenderSettings.fog = false;
                RenderSettings.fogDensity = 0f;
                RenderSettings.reflectionIntensity = indoorReflectionIntensity;

                if (cam != null)
                {
                    cam.farClipPlane = indoorFarClipPlane;
                    cam.clearFlags = CameraClearFlags.SolidColor;
                    cam.backgroundColor = indoorClearColor;
                }

                _appliedMood = OutdoorFogMood.None;
                _appliedEnabled = false;
                _appliedClearPlayerArea = false;
                _hasAppliedOnce = true;

                if (moodChanged || forceRefreshGI)
                    DynamicGI.UpdateEnvironment();

                OnMoodApplied?.Invoke(false, Color.black, Color.black, Color.black);
            }
        }
    }
}

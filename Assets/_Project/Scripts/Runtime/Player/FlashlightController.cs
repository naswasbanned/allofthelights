using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AllOfTheLights
{
    public class FlashlightController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Light spotLight;
        [SerializeField] private Transform followTarget;
        [SerializeField] private FloorConfigSO config;
        [SerializeField] private AudioClip toggleClip;
        [SerializeField] private PlayerViewmodelController viewmodel;

        [Header("Feel & Optics")]
        [SerializeField] private float rotationSmoothSpeed = 16f;
        // Exact eye-center origin (Option 1 — Outlast / Amnesia / Half-Life 2 standard):
        // Shadows from objects directly in front stay cleanly tucked behind the objects themselves
        // with zero unanchored parallax sliding when strafing/turning, while walls & closed doors remain 100% light-tight.
        [SerializeField] private Vector3 localOffset = Vector3.zero;
        [SerializeField] private float closeAttenStartDist = 2.35f;
        [SerializeField] private float closeAttenMinDist = 0.45f;
        [SerializeField] private float closeAttenMinFactor = 0.16f;

        private InputAction _toggleAction;
        private bool _isOn;
        private bool _inputEnabled = true;

        private Texture2D _mainCookieTex;
        private float _baseIntensity = 42f;
        private float _baseRange = 24f;
        private float _baseSpotAngle = 60f;
        private float _currentCloseFactor = 1f;
        private int _raycastMask = ~0;

        public bool IsOn => _isOn;
        public bool IsUsingLightFlashlight => viewmodel != null && viewmodel.IsUsingLightFlashlight;
        public AudioClip ToggleClip => toggleClip;
        public event Action<bool> OnFlashlightToggled;

        public void SetViewmodel(PlayerViewmodelController vm) => viewmodel = vm;

        /// <summary>
        /// Swaps the held flashlight model between Guard Classic and The Light's Act 7 Designator
        /// (without altering the hand pose) and updates the spotlight tint accordingly.
        /// </summary>
        public void SetLightFlashlightVariant(bool useLight, bool playClickAnim = false)
        {
            if (viewmodel == null)
                viewmodel = transform.root.GetComponentInChildren<PlayerViewmodelController>(true);
            if (viewmodel != null)
                viewmodel.SetLightFlashlightVariant(useLight, playClickAnim);

            if (spotLight != null)
                spotLight.color = IsUsingLightFlashlight ? new Color(0.95f, 0.985f, 1.0f, 1f) : ArtPalette.LightFlashlight;
        }

        public void ToggleLightFlashlightVariant(bool playClickAnim = true)
        {
            SetLightFlashlightVariant(!IsUsingLightFlashlight, playClickAnim);
            ProceduralAudioBank.PlayFlashlightClick(transform.position, true, toggleClip);
        }

        public void SetConfig(FloorConfigSO floorConfig)
        {
            config = floorConfig;
            ApplyLightParameters();
        }

        public void SetInputEnabled(bool enabled)
        {
            _inputEnabled = enabled;
        }

        private void Awake()
        {
            if (spotLight == null)
                spotLight = GetComponent<Light>();

            int vmLayer = LayerMask.NameToLayer("Viewmodel");
            int playerLayer = LayerMask.NameToLayer("Player");
            if (vmLayer >= 0) _raycastMask &= ~(1 << vmLayer);
            if (playerLayer >= 0) _raycastMask &= ~(1 << playerLayer);

            if (spotLight != null)
            {
                if (vmLayer >= 0) spotLight.cullingMask &= ~(1 << vmLayer);
                // Exclude Layer 2 (Ignore Raycast — where PlayerBody_Shadow sits) so the player's own headless body/shoulders
                // NEVER cast jagged black polygon shadows onto the ceiling when looking up!
                spotLight.cullingMask &= ~(1 << 2);
                // Realistic LED reflector cookie: smooth center hotspot + silky outer falloff (zero harsh circle edge)
                _mainCookieTex = BuildFlashlightCookieTexture();
                spotLight.cookie = _mainCookieTex;
            }

            if (followTarget == null)
            {
                var cam = GetComponentInParent<Camera>();
                if (cam != null) followTarget = cam.transform;
            }
            if (viewmodel == null)
                viewmodel = transform.root.GetComponentInChildren<PlayerViewmodelController>(true);

            RebuildToggleBindings();
            GameSettingsManager.OnBindingsChanged += RebuildToggleBindings;

            ApplyLightParameters();
            // Starts OFF at floor start per GDD R7
            SetState(false, silent: true);
        }

        private void RebuildToggleBindings()
        {
            bool wasEnabled = _toggleAction != null && _toggleAction.enabled;
            _toggleAction?.Disable();
            _toggleAction?.Dispose();

            string kbPath = GameSettingsManager.Instance != null
                ? GameSettingsManager.Instance.GetBindingPath(ControlAction.Flashlight)
                : "<Keyboard>/f";
            if (string.IsNullOrEmpty(kbPath)) kbPath = "<Keyboard>/f";

            _toggleAction = new InputAction("Flashlight", InputActionType.Button);
            _toggleAction.AddBinding(kbPath);
            _toggleAction.AddBinding("<Gamepad>/rightShoulder");
            _toggleAction.AddBinding("<Gamepad>/buttonNorth");
            if (wasEnabled || isActiveAndEnabled) _toggleAction.Enable();
        }

        private void OnEnable() => _toggleAction?.Enable();
        private void OnDisable() => _toggleAction?.Disable();

        private void OnDestroy()
        {
            GameSettingsManager.OnBindingsChanged -= RebuildToggleBindings;
            _toggleAction?.Dispose();
            if (_mainCookieTex != null) Destroy(_mainCookieTex);
        }

        private void Update()
        {
            if (followTarget != null)
            {
                transform.position = followTarget.TransformPoint(localOffset);
                transform.rotation = Quaternion.Slerp(transform.rotation, followTarget.rotation, Time.deltaTime * rotationSmoothSpeed);

                if (_isOn)
                {
                    UpdateCloseRangeAttenuation(Time.deltaTime);
                }
            }

            var kb = Keyboard.current;
            bool shiftHeld = kb != null && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed);
            if (_inputEnabled && !shiftHeld && _toggleAction.WasPressedThisFrame())
            {
                SetState(!_isOn, silent: false);
            }
        }

        public void SnapToFollowTargetNow()
        {
            if (followTarget == null) return;
            transform.position = followTarget.TransformPoint(localOffset);
            transform.rotation = followTarget.rotation;
            UpdateCloseRangeAttenuation(10f);
        }

        private void UpdateCloseRangeAttenuation(float dt)
        {
            float targetFactor = 1f;
            if (followTarget != null)
            {
                Vector3 origin = followTarget.position;
                Vector3 fwd = followTarget.forward;
                if (Physics.SphereCast(origin, 0.22f, fwd, out RaycastHit hit, closeAttenStartDist + 0.15f, _raycastMask, QueryTriggerInteraction.Ignore))
                {
                    float u = Mathf.InverseLerp(closeAttenMinDist, closeAttenStartDist, hit.distance);
                    u = u * u * (3f - 2f * u);
                    targetFactor = Mathf.Lerp(closeAttenMinFactor, 1f, u);
                }
            }

            _currentCloseFactor = Mathf.Lerp(_currentCloseFactor, targetFactor, Mathf.Clamp01(dt * 14f));
            ApplyDynamicIntensities();
        }

        public void SetState(bool on, bool silent = false)
        {
            _isOn = on;
            if (_isOn)
                UpdateCloseRangeAttenuation(10f);

            ApplyDynamicIntensities();

            if (viewmodel != null)
                viewmodel.SetFlashlightState(_isOn, playClickAnim: !silent);

            if (!silent)
                ProceduralAudioBank.PlayFlashlightClick(transform.position, _isOn, toggleClip);

            OnFlashlightToggled?.Invoke(_isOn);
        }

        private void ApplyLightParameters()
        {
            if (config != null)
            {
                _baseIntensity = config.flashlightIntensity;
                _baseRange = config.flashlightRange;
                _baseSpotAngle = config.flashlightSpotAngle;
            }

            if (spotLight != null)
            {
                spotLight.range = _baseRange;
                spotLight.spotAngle = Mathf.Clamp(_baseSpotAngle + 6f, 30f, 110f);
                spotLight.innerSpotAngle = spotLight.spotAngle * 0.45f;
            }

            ApplyDynamicIntensities();
        }

        private void ApplyDynamicIntensities()
        {
            if (spotLight != null)
            {
                spotLight.enabled = _isOn;
                spotLight.intensity = _baseIntensity * _currentCloseFactor;
            }
        }

        private static Texture2D BuildFlashlightCookieTexture()
        {
            const int Size = 256;
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, mipChain: false, linear: true)
            {
                name = "Tex_FlashlightCookie_Main",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                anisoLevel = 1
            };

            var pixels = new Color[Size * Size];
            float invHalf = 2f / (Size - 1);

            for (int y = 0; y < Size; y++)
            {
                float ny = y * invHalf - 1f;
                for (int x = 0; x < Size; x++)
                {
                    float nx = x * invHalf - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float v;
                    if (r >= 0.96f)
                    {
                        v = 0f;
                    }
                    else
                    {
                        float hotspot = Mathf.Exp(-r * r * 5.2f) * 0.68f;
                        float spill = Mathf.Pow(Mathf.Clamp01(1f - r / 0.96f), 1.65f) * 0.42f;
                        float lensRing = Mathf.Exp(-Mathf.Pow((r - 0.54f) / 0.085f, 2f)) * 0.055f;
                        float edgeFade = Mathf.SmoothStep(0.96f, 0.78f, r);
                        v = Mathf.Clamp01((hotspot + spill + lensRing) * edgeFade);
                    }
                    pixels[y * Size + x] = new Color(v, v, v, v);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
            return tex;
        }
    }
}

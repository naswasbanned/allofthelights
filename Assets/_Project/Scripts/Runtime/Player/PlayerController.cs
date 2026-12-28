using Unity.Pipeline.MethodReload;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AllOfTheLights
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private FloorConfigSO config;

        [Header("Fallback Tuning (used if no FloorConfigSO assigned)")]
        [SerializeField] private float walkSpeed = 3.5f;
        [SerializeField] private float sprintSpeed = 6.3f;
        [SerializeField] private float crouchSpeed = 1.9f;
        [SerializeField] private float mouseSensitivity = 0.14f;
        [SerializeField] private float gravity = -18f;
        [SerializeField] private float crouchTransitionSpeed = 10f;

        [Header("Weight (set the times to 0 and the factors to 1 for the old instant movement)")]
        [Tooltip("Seconds from standing to full speed. A short tap becomes one small step.")]
        [SerializeField] private float startTime = 0.35f;
        [Tooltip("Seconds from walking speed to a stop.")]
        [SerializeField] private float stopTime = 0.14f;
        [Tooltip("Speed sideways / backwards compared with forwards. Slow enough to be done with steps instead of a run.")]
        [Range(0.4f, 1f)] [SerializeField] private float sideSpeed = 0.6f;
        [Range(0.4f, 1f)] [SerializeField] private float backSpeed = 0.6f;

        [Header("Head Bob")]
        [SerializeField] private float walkBobAmplitude = 0.032f;
        [SerializeField] private float sprintBobAmplitude = 0.058f;
        [SerializeField] private float crouchBobAmplitude = 0.018f;
        [SerializeField] private float walkBobFrequency = 8.5f;
        [SerializeField] private float sprintBobFrequency = 13.0f;
        [SerializeField] private float crouchBobFrequency = 5.5f;

        private CharacterController _cc;
        private Camera _playerCam;
        private InputAction _moveAction;
        private InputAction _lookAction;
        private InputAction _gamepadLookAction;
        private InputAction _sprintAction;
        private InputAction _crouchAction;

        private float _pitch;
        private float _verticalVelocity;
        private float _currentCameraY;
        private float _bobTimer;
        private float _stepCycle;
        private float _lastSin;
        private bool _isCrouching;
        private bool _inputEnabled = true;
        private bool _lookOnlyMode = false;
        private bool _cutsceneOverride;
        private bool _isKickAnimating;
        private Vector3 _kickPosOffset;
        private Quaternion _kickRotOffset = Quaternion.identity;
        private float _defaultFov = 72f;
        private Coroutine _kickCoroutine;
        private float _rideShakeIntensity;
        private float _fogShakeIntensity;
        private float _impactShakeAmp;
        private float _impactShakeTimer;
        private float _impactShakeDur;
        private Vector3 _cutsceneAdditivePos;
        private float _cutsceneAdditiveRoll;
        private float _cutsceneAdditiveFov;
        private Vector3 _baseCamLocalPos;
        private bool _hasBaseCamLocalPos;
        private float _moveSpeedMultiplier = 1.0f;
        private Vector3 _planarVelocity;
        private Vector3 _wishVelocity;
        private int _moveFrame = -10;
        private int _bodyStepsFrame = -10;

        public void SetMoveSpeedMultiplier(float multiplier)
        {
            _moveSpeedMultiplier = Mathf.Clamp(multiplier, 0.4f, 1.5f);
        }

        public static float MouseSensitivityScale { get; set; } = 1.0f;
        public static bool InvertYAxis { get; set; } = false;
        public static bool HeadBobEnabled { get; set; } = true;

        public void SetBaseFov(float fov)
        {
            _defaultFov = Mathf.Clamp(fov, 50f, 95f);
            if (_playerCam != null && !_cutsceneOverride && !_isKickAnimating)
                _playerCam.fieldOfView = _defaultFov;
        }

        public bool IsCrouching => _isCrouching;
        public bool IsSprinting { get; private set; }
        public bool IsMoving { get; private set; }
        public bool IsInCutscene => _cutsceneOverride;
        public Transform CameraPivot => cameraPivot;
        public Camera PlayerCamera => _playerCam;
        public float DefaultFov => _defaultFov;
        public float CurrentPitch => _pitch;

        /// <summary>Horizontal velocity the keys ask for (the real one follows it within a moment).</summary>
        public Vector3 WishVelocity => Time.frameCount - _moveFrame <= 1 ? _wishVelocity : Vector3.zero;

        /// <summary>Where the player will be in a moment if the keys stay as they are. The feet use it to land in the right place.</summary>
        public Vector3 PredictTravel(float seconds, out Vector3 endVelocity)
        {
            Vector3 v = _planarVelocity, wish = WishVelocity, moved = Vector3.zero;
            for (float t = 0f; t < seconds; t += 0.02f)
            {
                float dt = Mathf.Min(0.02f, seconds - t);
                v = NextVelocity(v, wish, dt);
                moved += v * dt;
            }
            endVelocity = v;
            return moved;
        }

        private Vector3 NextVelocity(Vector3 v, Vector3 wish, float dt)
        {
            float brake = stopTime > 0f ? Mathf.Max(3.5f, v.magnitude) / stopTime : 1000f;
            if (wish.sqrMagnitude < 0.01f) return Vector3.MoveTowards(v, Vector3.zero, brake * dt);
            if (startTime <= 0f) return wish;
            // movement against or across the wanted direction is braked quickly, speed in it is gathered gradually
            Vector3 dir = wish.normalized;
            float along = Vector3.Dot(v, dir), full = wish.magnitude;
            Vector3 across = Vector3.MoveTowards(v - dir * along, Vector3.zero, brake * 0.8f * dt);
            along = Mathf.MoveTowards(along, full, (along < 0f || along > full ? brake : Mathf.Max(4f, full / startTime)) * dt);
            return dir * along + across;
        }

        /// <summary>Called every frame by the visible body: footsteps then sound when a foot really lands, both feet.</summary>
        public void UseBodyFootsteps() => _bodyStepsFrame = Time.frameCount;

        public void BodyFootstep(float weight)
        {
            if (_cc != null && _cc.isGrounded) PlayFootstep(weight);
        }

        private void PlayFootstep(float weight)
        {
            float vol = _isCrouching ? 0.14f : (IsSprinting ? 0.36f : 0.24f);
            ProceduralAudioBank.PlayFootstepOnSurface(transform.position, vol * weight, IsSprinting ? 1.12f : (_isCrouching ? 0.82f : 1.0f), DetectFootstepSurface());
        }

        public void SetConfig(FloorConfigSO floorConfig)
        {
            config = floorConfig;
        }

        public void SetInputEnabled(bool enabled)
        {
            _inputEnabled = enabled;
            if (enabled)
                _lookOnlyMode = false;
            else
            {
                IsSprinting = false;
                IsMoving = false;
                _sprintToggled = false;
                _crouchToggled = false;
            }
        }

        /// <summary>
        /// Locks WASD movement & crouch while allowing free mouse-look from a fixed position
        /// (used in Act 4 -> Act 5 elevator fall cutscene so the player can look around without walking/clipping).
        /// </summary>
        public void SetLookOnlyMode(bool enabled)
        {
            _lookOnlyMode = enabled;
            if (enabled)
            {
                _inputEnabled = false;
                IsSprinting = false;
                IsMoving = false;
                _sprintToggled = false;
                _crouchToggled = false;
            }
        }

        public void SetRideShake(float intensity)
        {
            _rideShakeIntensity = Mathf.Max(0f, intensity);
        }

        public void SetFogDrainShake(float intensity)
        {
            _fogShakeIntensity = Mathf.Clamp(intensity, 0f, 0.03f);
        }

        public void TriggerCameraImpactShake(float intensity, float duration = 0.28f)
        {
            if (!HeadBobEnabled) return;
            _impactShakeAmp = Mathf.Max(_impactShakeAmp, Mathf.Clamp(intensity, 0f, 0.06f));
            _impactShakeDur = Mathf.Max(0.05f, duration);
            _impactShakeTimer = _impactShakeDur;
        }

        private Vector3 ComputeCombinedCameraShake(float dt)
        {
            Vector3 total = Vector3.zero;
            if (_rideShakeIntensity > 0.0001f)
            {
                total += new Vector3(
                    Mathf.Sin(Time.time * 43f) * _rideShakeIntensity,
                    Mathf.Cos(Time.time * 57f) * _rideShakeIntensity * 0.72f,
                    0f);
            }
            if (HeadBobEnabled && _fogShakeIntensity > 0.0001f)
            {
                total += new Vector3(
                    Mathf.Sin(Time.time * 29f) * _fogShakeIntensity,
                    Mathf.Cos(Time.time * 37f) * _fogShakeIntensity * 0.8f,
                    0f);
            }
            if (_impactShakeTimer > 0f)
            {
                _impactShakeTimer = Mathf.Max(0f, _impactShakeTimer - dt);
                float u = _impactShakeDur > 0.001f ? (_impactShakeTimer / _impactShakeDur) : 0f;
                float a = _impactShakeAmp * (u * u);
                total += new Vector3(
                    Mathf.Sin(Time.unscaledTime * 61f) * a,
                    Mathf.Cos(Time.unscaledTime * 73f) * a * 0.85f,
                    0f);
                if (_impactShakeTimer <= 0f) _impactShakeAmp = 0f;
            }
            return total;
        }

        /// <summary>
        /// Applies non-blocking additive camera shake, drift, roll & FOV offset while keeping
        /// full WASD movement and mouse-look freedom (used in Act 4->5 elevator shaft fall).
        /// </summary>
        public void SetCutsceneAdditiveFX(Vector3 localPosOffset, float rollDeg, float fovOffset)
        {
            _cutsceneAdditivePos = localPosOffset;
            _cutsceneAdditiveRoll = rollDeg;
            _cutsceneAdditiveFov = fovOffset;
        }

        public void ClearCutsceneAdditiveFX()
        {
            _cutsceneAdditivePos = Vector3.zero;
            _cutsceneAdditiveRoll = 0f;
            _cutsceneAdditiveFov = 0f;
            if (_playerCam != null && !_cutsceneOverride)
                _playerCam.fieldOfView = _defaultFov;
        }

        public Coroutine PlayDoorKickMotion(bool isBreakthrough)
        {
            if (_cutsceneOverride || cameraPivot == null) return null;
            if (_playerCam == null)
            {
                _playerCam = cameraPivot.GetComponent<Camera>() ?? GetComponentInChildren<Camera>();
                if (_playerCam != null) _defaultFov = _playerCam.fieldOfView;
            }
            if (_kickCoroutine != null) StopCoroutine(_kickCoroutine);
            _kickCoroutine = StartCoroutine(DoorKickRoutine(isBreakthrough));
            return _kickCoroutine;
        }

        public void PlayJumpscareJolt()
        {
            if (_cutsceneOverride || cameraPivot == null) return;
            if (_playerCam == null)
            {
                _playerCam = cameraPivot.GetComponent<Camera>() ?? GetComponentInChildren<Camera>();
                if (_playerCam != null) _defaultFov = _playerCam.fieldOfView;
            }
            if (_kickCoroutine != null) StopCoroutine(_kickCoroutine);
            _kickCoroutine = StartCoroutine(JumpscareJoltRoutine());
        }

        private System.Collections.IEnumerator JumpscareJoltRoutine()
        {
            _isKickAnimating = true;
            float baseFov = _defaultFov > 1f ? _defaultFov : 72f;
            float dur = 0.58f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                float decay = 1f - u;
                float snapFov = u < 0.14f
                    ? Mathf.Lerp(baseFov, baseFov - 14f, u / 0.14f)
                    : (u < 0.30f ? Mathf.Lerp(baseFov - 14f, baseFov + 9f, (u - 0.14f) / 0.16f) : Mathf.Lerp(baseFov + 9f, baseFov, (u - 0.30f) / 0.70f));
                if (_playerCam != null) _playerCam.fieldOfView = snapFov;

                _kickPosOffset = new Vector3(
                    Mathf.Sin(u * 92f) * 0.11f * decay,
                    Mathf.Cos(u * 78f) * 0.08f * decay,
                    -0.14f * Mathf.Sin(u * Mathf.PI) * decay);
                _kickRotOffset = Quaternion.Euler(
                    Mathf.Sin(u * 68f) * 4.5f * decay,
                    Mathf.Cos(u * 83f) * 3.8f * decay,
                    Mathf.Sin(u * 97f) * 6.5f * decay);
                yield return null;
            }
            _kickPosOffset = Vector3.zero;
            _kickRotOffset = Quaternion.identity;
            if (_playerCam != null) _playerCam.fieldOfView = baseFov;
            _isKickAnimating = false;
            _kickCoroutine = null;
        }

        private System.Collections.IEnumerator DoorKickRoutine(bool isBreakthrough)
        {
            _isKickAnimating = true;
            float baseFov = _defaultFov > 1f ? _defaultFov : 72f;

            float windDur = isBreakthrough ? 0.14f : 0.12f;
            float lungeDur = isBreakthrough ? 0.11f : 0.09f;
            float recDur = isBreakthrough ? 0.42f : 0.28f;

            Vector3 windPos = isBreakthrough ? new Vector3(0.03f, 0.06f, -0.22f) : new Vector3(0.02f, 0.04f, -0.14f);
            Vector3 windEuler = isBreakthrough ? new Vector3(-5.0f, 0f, 3.0f) : new Vector3(-3.5f, 0f, 2.0f);
            float windFov = baseFov - (isBreakthrough ? 3.5f : 2.0f);

            Vector3 lungePos = isBreakthrough ? new Vector3(-0.04f, -0.13f, 0.40f) : new Vector3(-0.025f, -0.08f, 0.25f);
            Vector3 lungeEuler = isBreakthrough ? new Vector3(10.0f, 0f, -9.0f) : new Vector3(6.5f, 0f, -5.5f);
            float lungeFov = baseFov + (isBreakthrough ? 15.0f : 8.5f);

            // 1. Heavy wind-up recoil
            float t = 0f;
            while (t < windDur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / windDur);
                float e = u * u;
                _kickPosOffset = Vector3.Lerp(Vector3.zero, windPos, e);
                _kickRotOffset = Quaternion.Euler(Vector3.Lerp(Vector3.zero, windEuler, e));
                if (_playerCam != null) _playerCam.fieldOfView = Mathf.Lerp(baseFov, windFov, e);
                yield return null;
            }

            // 2. Explosive boot-to-steel lunge
            t = 0f;
            while (t < lungeDur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / lungeDur);
                float e = 1f - Mathf.Pow(1f - u, 3f);
                _kickPosOffset = Vector3.Lerp(windPos, lungePos, e);
                _kickRotOffset = Quaternion.Euler(Vector3.Lerp(windEuler, lungeEuler, e));
                if (_playerCam != null) _playerCam.fieldOfView = Mathf.Lerp(windFov, lungeFov, e);
                yield return null;
            }

            // 3. Shockwave rattle & bounce-back recovery
            float shakeAmp = isBreakthrough ? 0.095f : 0.055f;
            float rollShakeAmp = isBreakthrough ? 4.5f : 2.5f;
            t = 0f;
            while (t < recDur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / recDur);
                float decay = 1f - u;
                float smoothBack = 1f - Mathf.Pow(decay, 2.2f);
                Vector3 jitter = new Vector3(
                    Mathf.Sin(u * 54f) * shakeAmp * decay,
                    Mathf.Cos(u * 67f) * shakeAmp * 0.85f * decay,
                    0f);
                _kickPosOffset = Vector3.Lerp(lungePos, Vector3.zero, smoothBack) + jitter;
                Vector3 baseE = Vector3.Lerp(lungeEuler, Vector3.zero, smoothBack);
                baseE.z += Mathf.Sin(u * 48f) * rollShakeAmp * decay;
                _kickRotOffset = Quaternion.Euler(baseE);
                if (_playerCam != null) _playerCam.fieldOfView = Mathf.Lerp(lungeFov, baseFov, smoothBack);
                yield return null;
            }

            _kickPosOffset = Vector3.zero;
            _kickRotOffset = Quaternion.identity;
            if (_playerCam != null) _playerCam.fieldOfView = baseFov;
            _isKickAnimating = false;
            _kickCoroutine = null;
        }

        public void SetCutsceneCameraOverride(Vector3 worldPos, Quaternion worldRot, float fov)
        {
            if (_kickCoroutine != null)
            {
                StopCoroutine(_kickCoroutine);
                _kickCoroutine = null;
            }
            _isKickAnimating = false;
            _kickPosOffset = Vector3.zero;
            _kickRotOffset = Quaternion.identity;

            if (!_cutsceneOverride)
            {
                _cutsceneOverride = true;
                _lookOnlyMode = false;
                SetInputEnabled(false);
                if (_cc != null) _cc.enabled = false;
            }

            if (cameraPivot != null)
            {
                cameraPivot.position = worldPos;
                cameraPivot.rotation = worldRot;
            }
            if (_playerCam == null && cameraPivot != null)
                _playerCam = cameraPivot.GetComponent<Camera>() ?? GetComponentInChildren<Camera>();
            if (_playerCam != null && fov > 1f)
                _playerCam.fieldOfView = fov;
        }

        public void ReleaseCutsceneCamera(Vector3 finalPlayerPos, float finalYaw, float finalPitch, float finalFov = -1f)
        {
            _cutsceneOverride = false;
            _verticalVelocity = 0f;
            _cutsceneAdditivePos = Vector3.zero;
            _cutsceneAdditiveRoll = 0f;
            _cutsceneAdditiveFov = 0f;
            _pitch = Mathf.Clamp(finalPitch, -82f, 82f);

            if (_cc != null) _cc.enabled = false;
            transform.position = finalPlayerPos;
            transform.rotation = Quaternion.Euler(0f, finalYaw, 0f);

            if (cameraPivot != null)
            {
                _baseCamLocalPos = new Vector3(0f, _currentCameraY, 0f);
                _hasBaseCamLocalPos = true;
                cameraPivot.localPosition = _baseCamLocalPos;
                cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }
            if (_playerCam != null)
                _playerCam.fieldOfView = finalFov > 1f ? finalFov : _defaultFov;

            if (_cc != null) _cc.enabled = true;
            SetInputEnabled(true);
            LockCursor(true);
        }

        public void Teleport(Vector3 position, float yawDegrees, float pitchDegrees = 0f)
        {
            bool wasEnabled = _cc != null && _cc.enabled;
            if (_cc != null) _cc.enabled = false;
            transform.position = position;
            transform.rotation = Quaternion.Euler(0f, yawDegrees, 0f);
            _pitch = Mathf.Clamp(pitchDegrees, -82f, 82f);
            _verticalVelocity = 0f;
            if (cameraPivot != null)
            {
                _baseCamLocalPos = new Vector3(0f, _currentCameraY, 0f);
                _hasBaseCamLocalPos = true;
                cameraPivot.localPosition = _baseCamLocalPos;
                cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }
            if (_cc != null && wasEnabled) _cc.enabled = true;
        }

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (cameraPivot == null)
            {
                var cam = GetComponentInChildren<Camera>();
                if (cam != null) cameraPivot = cam.transform;
            }
            _playerCam = cameraPivot != null ? cameraPivot.GetComponent<Camera>() : null;
            if (_playerCam == null) _playerCam = GetComponentInChildren<Camera>();
            if (_playerCam != null) _defaultFov = _playerCam.fieldOfView;

            _currentCameraY = GetStandCameraY();
            _baseCamLocalPos = new Vector3(0f, _currentCameraY, 0f);
            _hasBaseCamLocalPos = true;
            SetupInputActions();
        }

        private bool _crouchToggled;
        private bool _sprintToggled;

        private void Start()
        {
            var gm = GameSettingsManager.EnsureInstance();
            if (gm != null)
            {
                SetBaseFov(gm.FieldOfView);
                RebuildActionBindings();
            }
            GameSettingsManager.OnBindingsChanged += RebuildActionBindings;
        }

        private void OnEnable()
        {
            _moveAction?.Enable();
            _lookAction?.Enable();
            _gamepadLookAction?.Enable();
            _sprintAction?.Enable();
            _crouchAction?.Enable();
            LockCursor(true);
        }

        private void OnDisable()
        {
            _moveAction?.Disable();
            _lookAction?.Disable();
            _gamepadLookAction?.Disable();
            _sprintAction?.Disable();
            _crouchAction?.Disable();
        }

        private void OnDestroy()
        {
            GameSettingsManager.OnBindingsChanged -= RebuildActionBindings;
            _moveAction?.Dispose();
            _lookAction?.Dispose();
            _gamepadLookAction?.Dispose();
            _sprintAction?.Dispose();
            _crouchAction?.Dispose();
        }

        private void SetupInputActions()
        {
            _moveAction = new InputAction("Move", InputActionType.Value);
            _moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            _moveAction.AddBinding("<Gamepad>/leftStick");

            _lookAction = new InputAction("Look", InputActionType.Value, "<Mouse>/delta");
            _gamepadLookAction = new InputAction("GamepadLook", InputActionType.Value, "<Gamepad>/rightStick");

            RebuildActionBindings();
        }

        private void RebuildActionBindings()
        {
            bool sprintWasOn = _sprintAction != null && _sprintAction.enabled;
            bool crouchWasOn = _crouchAction != null && _crouchAction.enabled;
            _sprintAction?.Disable();
            _sprintAction?.Dispose();
            _crouchAction?.Disable();
            _crouchAction?.Dispose();

            var gm = GameSettingsManager.Instance;
            string sprintKb = gm != null ? gm.GetBindingPath(ControlAction.Sprint) : "<Keyboard>/leftShift";
            string crouchKb = gm != null ? gm.GetBindingPath(ControlAction.Crouch) : "<Keyboard>/leftCtrl";
            if (string.IsNullOrEmpty(sprintKb)) sprintKb = "<Keyboard>/leftShift";
            if (string.IsNullOrEmpty(crouchKb)) crouchKb = "<Keyboard>/leftCtrl";

            _sprintAction = new InputAction("Sprint", InputActionType.Button);
            _sprintAction.AddBinding(sprintKb);
            _sprintAction.AddBinding("<Gamepad>/leftStickPress");
            _sprintAction.AddBinding("<Gamepad>/leftTrigger");

            _crouchAction = new InputAction("Crouch", InputActionType.Button);
            _crouchAction.AddBinding(crouchKb);
            // Keep secondary C crouch only when no other action has been rebound to C
            bool cInUse = gm != null && (
                string.Equals(gm.InteractBindingPath, "<Keyboard>/c", System.StringComparison.OrdinalIgnoreCase) ||
                string.Equals(gm.FlashlightBindingPath, "<Keyboard>/c", System.StringComparison.OrdinalIgnoreCase) ||
                string.Equals(gm.SprintBindingPath, "<Keyboard>/c", System.StringComparison.OrdinalIgnoreCase) ||
                string.Equals(gm.CrouchBindingPath, "<Keyboard>/c", System.StringComparison.OrdinalIgnoreCase));
            if (!cInUse)
                _crouchAction.AddBinding("<Keyboard>/c");
            _crouchAction.AddBinding("<Gamepad>/buttonEast");
            _crouchAction.AddBinding("<Gamepad>/rightStickPress");

            if (sprintWasOn || isActiveAndEnabled) _sprintAction.Enable();
            if (crouchWasOn || isActiveAndEnabled) _crouchAction.Enable();
        }

        public static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        [MethodReload]
        public void Update()
        {
            if (_cutsceneOverride)
                return;

            HandleCursorToggle();

            if (cameraPivot != null)
            {
                if (!_hasBaseCamLocalPos)
                {
                    _baseCamLocalPos = new Vector3(0f, _currentCameraY, 0f);
                    _hasBaseCamLocalPos = true;
                }
                if (!_inputEnabled)
                {
                    // When input is locked (e.g., riding or paused), reset base cleanly so additive FX never accumulates
                    _baseCamLocalPos = new Vector3(0f, _currentCameraY, 0f);
                    cameraPivot.localPosition = _baseCamLocalPos;
                }
            }

            Vector3 activeShake = ComputeCombinedCameraShake(Time.unscaledDeltaTime);
            if (activeShake.sqrMagnitude > 1e-8f && cameraPivot != null)
            {
                cameraPivot.localPosition = _baseCamLocalPos + activeShake + _kickPosOffset;
            }
            else if (_isKickAnimating && cameraPivot != null)
            {
                cameraPivot.localPosition = _baseCamLocalPos + _kickPosOffset;
                cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f) * _kickRotOffset;
            }

            if (!_inputEnabled)
            {
                if (_lookOnlyMode)
                {
                    HandleLook();
                    if (cameraPivot != null)
                    {
                        Vector3 pos = _baseCamLocalPos + _cutsceneAdditivePos;
                        pos.y = Mathf.Clamp(pos.y, 0.20f, 2.55f);
                        cameraPivot.localPosition = pos;
                        cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, _cutsceneAdditiveRoll);
                        if (_playerCam != null)
                            _playerCam.fieldOfView = Mathf.Clamp((_defaultFov > 1f ? _defaultFov : 72f) + _cutsceneAdditiveFov, 45f, 100f);
                    }
                }
                return;
            }

            HandleLook();
            HandleCrouch();
            HandleMovement();

            if (_isKickAnimating && cameraPivot != null)
            {
                cameraPivot.localPosition = _baseCamLocalPos + _kickPosOffset;
                cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f) * _kickRotOffset;
            }

            // Apply elevator/fog/impact shake AFTER HandleMovement/UpdateHeadBobAndSteps so head-bob never overwrites it!
            if (activeShake.sqrMagnitude > 1e-8f && cameraPivot != null)
            {
                cameraPivot.localPosition = _baseCamLocalPos + (_isKickAnimating ? _kickPosOffset : Vector3.zero) + activeShake;
            }

            // Non-blocking additive cutscene FX applied on top of _baseCamLocalPos (NEVER accumulates across frames!)
            if (cameraPivot != null && (_cutsceneAdditivePos.sqrMagnitude > 1e-6f || Mathf.Abs(_cutsceneAdditiveRoll) > 0.001f || Mathf.Abs(_cutsceneAdditiveFov) > 0.001f))
            {
                Vector3 pos = _baseCamLocalPos + (_isKickAnimating ? _kickPosOffset : Vector3.zero) + _cutsceneAdditivePos;
                pos.y = Mathf.Clamp(pos.y, 0.20f, 2.55f);
                cameraPivot.localPosition = pos;
                cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, _cutsceneAdditiveRoll) * (_isKickAnimating ? _kickRotOffset : Quaternion.identity);
                if (_playerCam != null)
                    _playerCam.fieldOfView = Mathf.Clamp((_defaultFov > 1f ? _defaultFov : 72f) + _cutsceneAdditiveFov, 45f, 100f);
            }
        }

        private void HandleCursorToggle()
        {
            if (GameSettingsManager.IsGamePaused)
                return;

            if (!_inputEnabled && !_lookOnlyMode)
                return;

            if (Cursor.lockState != CursorLockMode.Locked &&
                Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                LockCursor(true);
            }
        }

        private void HandleLook()
        {
            if (GameSettingsManager.IsGamePaused || cameraPivot == null)
                return;

            float sensScale = Mathf.Clamp(MouseSensitivityScale, 0.25f, 3.0f);
            float ySign = InvertYAxis ? 1f : -1f;
            float yawDelta = 0f;
            float pitchDelta = 0f;

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 mouseDelta = _lookAction.ReadValue<Vector2>();
                float sens = (config != null ? config.mouseSensitivity : mouseSensitivity) * sensScale;
                yawDelta += mouseDelta.x * sens;
                pitchDelta += mouseDelta.y * sens * ySign;
            }

            if (_gamepadLookAction != null)
            {
                Vector2 stick = _gamepadLookAction.ReadValue<Vector2>();
                float mag = stick.magnitude;
                if (mag > 0.14f)
                {
                    float norm = Mathf.InverseLerp(0.14f, 1.0f, mag);
                    Vector2 curved = (stick / mag) * (norm * norm);
                    float padSpeed = 140f * sensScale * Time.unscaledDeltaTime;
                    yawDelta += curved.x * padSpeed;
                    pitchDelta += curved.y * padSpeed * ySign;
                }
            }

            if (Mathf.Abs(yawDelta) > 1e-5f || Mathf.Abs(pitchDelta) > 1e-5f)
            {
                transform.Rotate(Vector3.up, yawDelta);
                _pitch = Mathf.Clamp(_pitch + pitchDelta, -82f, 82f);
                cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }
        }

        private void HandleCrouch()
        {
            bool wantsCrouch;
            if (GameSettingsManager.CrouchToggleEnabled)
            {
                if (_crouchAction != null && _crouchAction.WasPressedThisFrame())
                    _crouchToggled = !_crouchToggled;
                // Pressing sprint while crouched naturally cancels toggle crouch when headroom allows
                if (_crouchToggled && _sprintAction != null && _sprintAction.WasPressedThisFrame() && CanStandUp())
                    _crouchToggled = false;
                wantsCrouch = _crouchToggled;
            }
            else
            {
                _crouchToggled = false;
                wantsCrouch = _crouchAction != null && _crouchAction.IsPressed();
            }

            if (!wantsCrouch && _isCrouching)
            {
                if (!CanStandUp())
                    wantsCrouch = true;
            }

            _isCrouching = wantsCrouch;

            float targetHeight = _isCrouching ? GetCrouchHeight() : GetStandHeight();
            float prevHeight = _cc.height;
            _cc.height = Mathf.Lerp(_cc.height, targetHeight, Time.deltaTime * crouchTransitionSpeed);
            _cc.center = new Vector3(0f, _cc.height * 0.5f, 0f);

            float targetCamY = _isCrouching ? GetCrouchCameraY() : GetStandCameraY();
            _currentCameraY = Mathf.Lerp(_currentCameraY, targetCamY, Time.deltaTime * crouchTransitionSpeed);

            if (Mathf.Abs(prevHeight - _cc.height) > 0.0001f && cameraPivot != null)
            {
                _baseCamLocalPos.y = _currentCameraY;
                cameraPivot.localPosition = _baseCamLocalPos;
            }
        }

        private bool CanStandUp()
        {
            float radius = _cc.radius * 0.9f;
            float standH = GetStandHeight();
            Vector3 bottom = transform.position + Vector3.up * radius;
            float castDistance = Mathf.Max(0.05f, standH - radius * 2f);
            return !Physics.SphereCast(bottom, radius, Vector3.up, out _, castDistance, ~0, QueryTriggerInteraction.Ignore);
        }

        private void HandleMovement()
        {
            Vector2 moveInput = _moveAction.ReadValue<Vector2>();
            Vector3 moveDir = (transform.right * moveInput.x + transform.forward * moveInput.y);
            if (moveDir.sqrMagnitude > 1f) moveDir.Normalize();

            IsMoving = moveDir.sqrMagnitude > 0.01f;
            if (GameSettingsManager.SprintToggleEnabled)
            {
                if (_sprintAction != null && _sprintAction.WasPressedThisFrame() && !_isCrouching)
                    _sprintToggled = !_sprintToggled;
                if (!IsMoving || _isCrouching || moveInput.y <= -0.1f)
                    _sprintToggled = false;
                IsSprinting = IsMoving && !_isCrouching && _sprintToggled && moveInput.y > -0.1f;
            }
            else
            {
                _sprintToggled = false;
                IsSprinting = IsMoving && !_isCrouching && _sprintAction != null && _sprintAction.IsPressed() && moveInput.y > -0.1f;
            }

            float speed = (_isCrouching
                ? (config != null ? config.crouchSpeed : crouchSpeed)
                : (IsSprinting
                    ? (config != null ? config.sprintSpeed : sprintSpeed)
                    : (config != null ? config.walkSpeed : walkSpeed))) * _moveSpeedMultiplier;

            if (_cc.isGrounded && _verticalVelocity < 0f)
                _verticalVelocity = -2f;

            _verticalVelocity += gravity * Time.deltaTime;

            if (IsMoving)
            {
                // full speed forwards, less sideways and backwards, smoothly in between
                Vector2 to = moveInput.normalized;
                float side = to.x / Mathf.Max(0.1f, sideSpeed), ahead = to.y / (to.y < 0f ? Mathf.Max(0.1f, backSpeed) : 1f);
                speed /= Mathf.Sqrt(side * side + ahead * ahead);
            }
            _wishVelocity = moveDir * speed;
            if (Time.frameCount - _moveFrame > 1) _planarVelocity = Vector3.zero;      // movement was switched off meanwhile
            _moveFrame = Time.frameCount;
            _planarVelocity = NextVelocity(_planarVelocity, _wishVelocity, Time.deltaTime);

            Vector3 velocity = _planarVelocity + Vector3.up * _verticalVelocity;
            _cc.Move(velocity * Time.deltaTime);

            UpdateHeadBobAndSteps(moveDir.magnitude);
        }

        private void UpdateHeadBobAndSteps(float moveMagnitude)
        {
            if (cameraPivot == null) return;

            Vector3 localPos = _baseCamLocalPos;
            if (moveMagnitude > 0.05f && _cc.isGrounded)
            {
                float freq = _isCrouching ? crouchBobFrequency : (IsSprinting ? sprintBobFrequency : walkBobFrequency);
                float amp = _isCrouching ? crouchBobAmplitude : (IsSprinting ? sprintBobAmplitude : walkBobAmplitude);

                _bobTimer += Time.deltaTime * freq;
                float sinVal = Mathf.Sin(_bobTimer);

                if (_lastSin >= 0f && sinVal < 0f && Time.frameCount - _bodyStepsFrame > 2)
                    PlayFootstep(1f);
                _lastSin = sinVal;

                if (HeadBobEnabled)
                {
                    localPos.y = _currentCameraY + sinVal * amp;
                    localPos.x = Mathf.Cos(_bobTimer * 0.5f) * amp * 0.45f;
                }
                else
                {
                    localPos.y = Mathf.Lerp(localPos.y, _currentCameraY, Time.deltaTime * 10f);
                    localPos.x = Mathf.Lerp(localPos.x, 0f, Time.deltaTime * 10f);
                }
            }
            else
            {
                _bobTimer = 0f;
                _lastSin = 0f;
                localPos.y = Mathf.Lerp(localPos.y, _currentCameraY, Time.deltaTime * 10f);
                localPos.x = Mathf.Lerp(localPos.x, 0f, Time.deltaTime * 10f);
            }

            _baseCamLocalPos = localPos;
            cameraPivot.localPosition = _baseCamLocalPos;
        }

        private FootstepSurface DetectFootstepSurface()
        {
            if (Physics.Raycast(transform.position + Vector3.up * 0.45f, Vector3.down, out RaycastHit hit, 1.35f, ~0, QueryTriggerInteraction.Ignore))
            {
                // Only play wet wading footsteps when genuinely standing in submerged basin water (below Y = -0.08m),
                // NEVER on raised dry walkways, decks, islands, or upper staircases!
                if (_moveSpeedMultiplier < 0.90f && hit.point.y < -0.28f)
                    return FootstepSurface.DeepWater;
                if (_moveSpeedMultiplier < 0.90f && hit.point.y < -0.08f)
                    return FootstepSurface.Water;

                string colName = hit.collider != null ? hit.collider.name.ToLowerInvariant() : string.Empty;
                var mr = hit.collider != null ? hit.collider.GetComponent<Renderer>() : null;
                string matName = (mr != null && mr.sharedMaterial != null) ? mr.sharedMaterial.name.ToLowerInvariant() : string.Empty;
                string k = colName + " " + matName;

                if (k.Contains("carpet") || k.Contains("rug")) return FootstepSurface.Carpet;
                if (k.Contains("grass") || k.Contains("turf") || k.Contains("astroturf") || k.Contains("moss") || k.Contains("lawn")) return FootstepSurface.Grass;
                if (k.Contains("wood") || k.Contains("oak") || k.Contains("plank") || k.Contains("stair_interior")) return FootstepSurface.Wood;
                if (k.Contains("grate") || k.Contains("catwalk") || k.Contains("metal") || k.Contains("steel") || k.Contains("truss") || k.Contains("walkway")) return FootstepSurface.Metal;
                if (k.Contains("concrete") || k.Contains("asphalt") || k.Contains("road") || k.Contains("sidewalk") || k.Contains("walk") || k.Contains("paver") || k.Contains("helipad") || k.Contains("roof") || k.Contains("plaza")) return FootstepSurface.Concrete;
            }
            else if (_moveSpeedMultiplier < 0.90f && transform.position.y < -0.28f)
            {
                return FootstepSurface.DeepWater;
            }
            else if (_moveSpeedMultiplier < 0.90f && transform.position.y < -0.08f)
            {
                return FootstepSurface.Water;
            }
            return FootstepSurface.Tile;
        }

        private float GetStandHeight() => config != null ? config.standHeight : 1.8f;
        private float GetCrouchHeight() => config != null ? config.crouchHeight : 1.05f;
        private float GetStandCameraY() => config != null ? config.standCameraY : 1.62f;
        private float GetCrouchCameraY() => config != null ? config.crouchCameraY : 0.90f;
    }
}

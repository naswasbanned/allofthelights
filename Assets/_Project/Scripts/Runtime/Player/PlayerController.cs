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

        [Header("Head Bob")]
        [SerializeField] private float walkBobAmplitude = 0.032f;
        [SerializeField] private float sprintBobAmplitude = 0.058f;
        [SerializeField] private float crouchBobAmplitude = 0.018f;
        [SerializeField] private float walkBobFrequency = 8.5f;
        [SerializeField] private float sprintBobFrequency = 13.0f;
        [SerializeField] private float crouchBobFrequency = 5.5f;

        private CharacterController _cc;
        private InputAction _moveAction;
        private InputAction _lookAction;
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
        private float _rideShakeIntensity;

        public bool IsCrouching => _isCrouching;
        public bool IsSprinting { get; private set; }
        public bool IsMoving { get; private set; }
        public Transform CameraPivot => cameraPivot;

        public void SetConfig(FloorConfigSO floorConfig)
        {
            config = floorConfig;
        }

        public void SetInputEnabled(bool enabled)
        {
            _inputEnabled = enabled;
            if (!enabled)
            {
                IsSprinting = false;
                IsMoving = false;
            }
        }

        public void SetRideShake(float intensity)
        {
            _rideShakeIntensity = Mathf.Max(0f, intensity);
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
                cameraPivot.localPosition = new Vector3(0f, _currentCameraY, 0f);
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

            _currentCameraY = GetStandCameraY();
            SetupInputActions();
        }

        private void OnEnable()
        {
            _moveAction?.Enable();
            _lookAction?.Enable();
            _sprintAction?.Enable();
            _crouchAction?.Enable();
            LockCursor(true);
        }

        private void OnDisable()
        {
            _moveAction?.Disable();
            _lookAction?.Disable();
            _sprintAction?.Disable();
            _crouchAction?.Disable();
        }

        private void OnDestroy()
        {
            _moveAction?.Dispose();
            _lookAction?.Dispose();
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

            _lookAction = new InputAction("Look", InputActionType.Value, "<Mouse>/delta");
            _sprintAction = new InputAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");

            _crouchAction = new InputAction("Crouch", InputActionType.Button);
            _crouchAction.AddBinding("<Keyboard>/leftCtrl");
            _crouchAction.AddBinding("<Keyboard>/c");
        }

        public static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        [MethodReload]
        public void Update()
        {
            HandleCursorToggle();

            if (_rideShakeIntensity > 0.0001f && cameraPivot != null)
            {
                Vector3 shake = new Vector3(
                    Mathf.Sin(Time.time * 43f) * _rideShakeIntensity,
                    Mathf.Cos(Time.time * 57f) * _rideShakeIntensity * 0.7f,
                    0f);
                cameraPivot.localPosition = new Vector3(0f, _currentCameraY, 0f) + shake;
            }

            if (!_inputEnabled)
                return;

            HandleLook();
            HandleCrouch();
            HandleMovement();
        }

        private void HandleCursorToggle()
        {
            if (!_inputEnabled)
                return;

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                bool shouldLock = Cursor.lockState != CursorLockMode.Locked;
                LockCursor(shouldLock);
            }
            else if (Cursor.lockState != CursorLockMode.Locked &&
                     Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                LockCursor(true);
            }
        }

        private void HandleLook()
        {
            if (Cursor.lockState != CursorLockMode.Locked || cameraPivot == null)
                return;

            Vector2 delta = _lookAction.ReadValue<Vector2>();
            float sens = config != null ? config.mouseSensitivity : mouseSensitivity;

            transform.Rotate(Vector3.up, delta.x * sens);
            _pitch = Mathf.Clamp(_pitch - delta.y * sens, -82f, 82f);
            cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        private void HandleCrouch()
        {
            bool wantsCrouch = _crouchAction.IsPressed();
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
                Vector3 lp = cameraPivot.localPosition;
                lp.y = _currentCameraY;
                cameraPivot.localPosition = lp;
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
            IsSprinting = IsMoving && !_isCrouching && _sprintAction.IsPressed() && moveInput.y > -0.1f;

            float speed = _isCrouching
                ? (config != null ? config.crouchSpeed : crouchSpeed)
                : (IsSprinting
                    ? (config != null ? config.sprintSpeed : sprintSpeed)
                    : (config != null ? config.walkSpeed : walkSpeed));

            if (_cc.isGrounded && _verticalVelocity < 0f)
                _verticalVelocity = -2f;

            _verticalVelocity += gravity * Time.deltaTime;

            Vector3 velocity = moveDir * speed + Vector3.up * _verticalVelocity;
            _cc.Move(velocity * Time.deltaTime);

            UpdateHeadBobAndSteps(moveDir.magnitude);
        }

        private void UpdateHeadBobAndSteps(float moveMagnitude)
        {
            if (cameraPivot == null) return;

            Vector3 localPos = cameraPivot.localPosition;
            if (moveMagnitude > 0.05f && _cc.isGrounded)
            {
                float freq = _isCrouching ? crouchBobFrequency : (IsSprinting ? sprintBobFrequency : walkBobFrequency);
                float amp = _isCrouching ? crouchBobAmplitude : (IsSprinting ? sprintBobAmplitude : walkBobAmplitude);

                _bobTimer += Time.deltaTime * freq;
                float sinVal = Mathf.Sin(_bobTimer);

                if (_lastSin >= 0f && sinVal < 0f)
                {
                    float vol = _isCrouching ? 0.14f : (IsSprinting ? 0.36f : 0.24f);
                    ProceduralAudioBank.PlayFootstep(transform.position, vol, IsSprinting ? 1.12f : (_isCrouching ? 0.82f : 1.0f));
                }
                _lastSin = sinVal;

                localPos.y = _currentCameraY + sinVal * amp;
                localPos.x = Mathf.Cos(_bobTimer * 0.5f) * amp * 0.45f;
            }
            else
            {
                _bobTimer = 0f;
                _lastSin = 0f;
                localPos.y = Mathf.Lerp(localPos.y, _currentCameraY, Time.deltaTime * 10f);
                localPos.x = Mathf.Lerp(localPos.x, 0f, Time.deltaTime * 10f);
            }

            cameraPivot.localPosition = localPos;
        }

        private float GetStandHeight() => config != null ? config.standHeight : 1.8f;
        private float GetCrouchHeight() => config != null ? config.crouchHeight : 1.05f;
        private float GetStandCameraY() => config != null ? config.standCameraY : 1.62f;
        private float GetCrouchCameraY() => config != null ? config.crouchCameraY : 0.90f;
    }
}

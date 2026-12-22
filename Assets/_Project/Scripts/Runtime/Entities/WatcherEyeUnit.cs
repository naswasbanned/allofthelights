using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Pooled single 2D billboard almond eye unit for The Watcher entity.
    /// Zero colliders, zero real-time lights, zero shadows; Main Camera layer only (Layer 0).
    /// Drives WatcherEye2D.shader properties via MaterialPropertyBlock for smooth GPU pupil
    /// tracking, micro-saccades, organic almond blinking, roll angle, and seamless fade vanish.
    /// </summary>
    public class WatcherEyeUnit : MonoBehaviour
    {
        [Header("2D Renderer Reference")]
        [SerializeField] private MeshRenderer quadRenderer;

        [Header("Tracking & Blink Defaults")]
        [SerializeField] private float lookSpeed = 5.5f;
        [SerializeField] private float maxSaccadeOffset = 0.08f;
        [SerializeField] private float saccadeIntervalMin = 1.4f;
        [SerializeField] private float saccadeIntervalMax = 4.2f;
        [SerializeField] private float blinkIntervalMin = 2.8f;
        [SerializeField] private float blinkIntervalMax = 7.5f;
        [SerializeField] private float blinkDuration = 0.18f;

        private Transform _target;
        private Vector3 _clusterForward = Vector3.forward;
        private Vector3 _baseWorldPos;
        private float _baseWidth = 0.6f;
        private float _rollDegrees;
        private float _maxPupilAngle = 32f;
        private float _baseEmission = 1.0f;
        private float _fadeStartDist = 14f;
        private float _fadeEndDist = 28f;

        private Vector2 _currentPupilOffset;
        private Vector2 _saccadeOffset;
        private float _nextSaccadeTime;
        private float _nextBlinkTime;
        private float _blinkTimer = -1f;
        private float _blinkWeight;

        // Smooth fade / sequential closing state (zero coroutine alloc!)
        private bool _isActive;
        private bool _isClosing;
        private float _closeDelayTimer;
        private float _closeDuration = 0.42f;
        private float _visibilityWeight; // 0 = closed/hidden, 1 = fully open

        private MaterialPropertyBlock _mpb;
        private static readonly int PupilOffsetId = Shader.PropertyToID("_PupilOffset");
        private static readonly int BlinkId = Shader.PropertyToID("_Blink");
        private static readonly int AlphaId = Shader.PropertyToID("_Alpha");
        private static readonly int EmissionScaleId = Shader.PropertyToID("_EmissionScale");

        public bool IsActive => _isActive;
        public bool IsFullyClosed => !_isActive || (_isClosing && _visibilityWeight <= 0.01f);
        public float VisibilityWeight => _visibilityWeight;

        public void ConfigureQuad(MeshRenderer renderer)
        {
            quadRenderer = renderer;
            EnsureLayerDefault();
        }

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            if (quadRenderer == null)
                quadRenderer = GetComponentInChildren<MeshRenderer>(true);
            EnsureLayerDefault();
            DeactivateImmediate();
        }

        private void EnsureLayerDefault()
        {
            // Keep strictly on Default layer (0) so ViewmodelCamera (Layer 8) NEVER renders The Watcher!
            gameObject.layer = 0;
            if (quadRenderer != null)
            {
                quadRenderer.gameObject.layer = 0;
                quadRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                quadRenderer.receiveShadows = false;
            }
        }

        public void Activate(
            Vector3 worldPos,
            Vector3 corridorForward,
            float eyeWidthMeters,
            Transform targetCam,
            float maxPupilDeg,
            float baseEmission,
            float fadeStartDist,
            float fadeEndDist,
            float rollDegrees = 0f,
            float startOpenWeight = 1f)
        {
            EnsureLayerDefault();
            _baseWorldPos = worldPos;
            transform.position = worldPos;
            _clusterForward = corridorForward.sqrMagnitude > 0.001f ? corridorForward.normalized : Vector3.forward;
            _baseWidth = Mathf.Max(0.18f, eyeWidthMeters);
            _rollDegrees = rollDegrees;
            _target = targetCam;
            _maxPupilAngle = Mathf.Clamp(maxPupilDeg, 8f, 65f);
            _baseEmission = Mathf.Max(0.1f, baseEmission);
            _fadeStartDist = fadeStartDist;
            _fadeEndDist = Mathf.Max(fadeStartDist + 1f, fadeEndDist);

            // 2:1 almond aspect ratio
            transform.localScale = new Vector3(_baseWidth, _baseWidth * 0.50f, 1f);
            UpdateBillboard();

            _isActive = true;
            _isClosing = false;
            _closeDelayTimer = 0f;
            _visibilityWeight = Mathf.Clamp01(startOpenWeight);
            _blinkWeight = 0f;
            _blinkTimer = -1f;
            _currentPupilOffset = Vector2.zero;
            _saccadeOffset = Vector2.zero;
            _nextBlinkTime = Time.time + Random.Range(0.8f, blinkIntervalMax);
            _nextSaccadeTime = Time.time + Random.Range(0.4f, saccadeIntervalMax);

            if (quadRenderer != null) quadRenderer.enabled = true;
            ApplyShaderProps();
            gameObject.SetActive(true);
        }

        public void BeginClose(float delaySeconds, float durationSeconds)
        {
            if (!_isActive || _isClosing) return;
            _isClosing = true;
            _closeDelayTimer = Mathf.Max(0f, delaySeconds);
            _closeDuration = Mathf.Max(0.18f, durationSeconds);
        }

        public void DeactivateImmediate()
        {
            _isActive = false;
            _isClosing = false;
            _visibilityWeight = 0f;
            _blinkWeight = 1f;
            _blinkTimer = -1f;
            ApplyShaderProps();
            if (quadRenderer != null) quadRenderer.enabled = false;
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!_isActive) return;
            float dt = Time.deltaTime;

            UpdateBillboard();

            // 1. Track player camera smoothly in 2D iris UV space (+ subtle saccades)
            if (_target != null)
            {
                if (!_isClosing && Time.time >= _nextSaccadeTime)
                {
                    _saccadeOffset = new Vector2(
                        Random.Range(-maxSaccadeOffset, maxSaccadeOffset),
                        Random.Range(-maxSaccadeOffset * 0.65f, maxSaccadeOffset * 0.65f)
                    );
                    _nextSaccadeTime = Time.time + Random.Range(saccadeIntervalMin, saccadeIntervalMax);
                }

                Vector3 toTarget = (_target.position - transform.position);
                if (toTarget.sqrMagnitude > 0.0001f)
                {
                    Vector3 localDir = Quaternion.Inverse(transform.rotation) * toTarget.normalized;
                    float maxSin = Mathf.Sin(_maxPupilAngle * Mathf.Deg2Rad);
                    Vector2 desired = new Vector2(
                        Mathf.Clamp(localDir.x / Mathf.Max(0.1f, maxSin), -1f, 1f),
                        Mathf.Clamp(localDir.y / Mathf.Max(0.1f, maxSin), -1f, 1f)
                    ) * 0.82f + _saccadeOffset;
                    _currentPupilOffset = Vector2.Lerp(_currentPupilOffset, desired, dt * lookSpeed);
                }
            }

            // 2. Async blinking (only while open & not closing)
            if (!_isClosing)
            {
                if (_visibilityWeight < 1f)
                    _visibilityWeight = Mathf.MoveTowards(_visibilityWeight, 1f, dt * 2.2f);

                if (_blinkTimer >= 0f)
                {
                    _blinkTimer += dt;
                    float half = Mathf.Max(0.05f, blinkDuration * 0.5f);
                    float hold = 0.04f;
                    if (_blinkTimer < half)
                        _blinkWeight = Mathf.Clamp01(_blinkTimer / half);
                    else if (_blinkTimer < half + hold)
                        _blinkWeight = 1f;
                    else if (_blinkTimer < half * 2f + hold)
                        _blinkWeight = 1f - Mathf.Clamp01((_blinkTimer - half - hold) / half);
                    else
                    {
                        _blinkWeight = 0f;
                        _blinkTimer = -1f;
                    }
                }
                else if (Time.time >= _nextBlinkTime)
                {
                    _blinkTimer = 0f;
                    _nextBlinkTime = Time.time + Random.Range(blinkIntervalMin, blinkIntervalMax);
                }
            }
            else
            {
                // 3. Smooth sequential eyelid close + fade vanish (zero pop!)
                if (_closeDelayTimer > 0f)
                {
                    _closeDelayTimer -= dt;
                }
                else
                {
                    _visibilityWeight = Mathf.MoveTowards(_visibilityWeight, 0f, dt / _closeDuration);
                    if (_visibilityWeight <= 0.005f)
                    {
                        DeactivateImmediate();
                        return;
                    }
                }
            }

            ApplyShaderProps();
        }

        private void UpdateBillboard()
        {
            Vector3 lookDir = _clusterForward;
            if (_target != null)
            {
                Vector3 toCam = _target.position - _baseWorldPos;
                toCam.y *= 0.35f; // mostly horizontal billboard so huge eyes don't skew weirdly
                if (toCam.sqrMagnitude > 0.01f)
                    lookDir = Vector3.Slerp(_clusterForward, toCam.normalized, 0.85f).normalized;
            }
            // Quad front faces -Z in Unity's default quad mesh -> invert forward or face LookRotation(-lookDir)
            transform.rotation = Quaternion.LookRotation(-lookDir, Vector3.up) * Quaternion.Euler(0f, 0f, _rollDegrees);
        }

        private void ApplyShaderProps()
        {
            if (quadRenderer == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            float distFade = 1f;
            if (_target != null)
            {
                float d = Vector3.Distance(_baseWorldPos, _target.position);
                distFade = 1f - Mathf.InverseLerp(_fadeStartDist, _fadeEndDist, d);
                distFade = Mathf.Lerp(0.45f, 1.0f, distFade);
            }

            float smoothVis = _visibilityWeight * _visibilityWeight * (3f - 2f * _visibilityWeight);
            float effectiveBlink = Mathf.Max(_blinkWeight, 1f - smoothVis);

            quadRenderer.GetPropertyBlock(_mpb);
            _mpb.SetVector(PupilOffsetId, new Vector4(_currentPupilOffset.x, _currentPupilOffset.y, 0f, 0f));
            _mpb.SetFloat(BlinkId, effectiveBlink);
            _mpb.SetFloat(AlphaId, smoothVis);
            _mpb.SetFloat(EmissionScaleId, distFade * _baseEmission);
            quadRenderer.SetPropertyBlock(_mpb);
        }
    }
}

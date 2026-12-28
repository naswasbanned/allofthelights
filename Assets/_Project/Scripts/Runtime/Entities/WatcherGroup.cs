using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Manages a single GPU-instanced Roaming cluster (6-8 eyes) of The Watcher (Part B).
    /// Shares the exact same WatcherEye2D.shader + WatcherEyeInstancePool as the Floor 10 Intro Room!
    /// Zero per-eye GameObjects, zero runtime Instantiate, zero lights/shadows/colliders.
    /// </summary>
    public class WatcherGroup : MonoBehaviour
    {
        public enum GroupState
        {
            Hidden,
            Watching,
            ClosingOneByOne
        }

        private const int MaxRoamingEyes = 8;

        private WatcherEyeInstancePool _pool;
        private Mesh _quadMesh;
        private Material _eyeMaterial;
        private Camera _mainCam;

        private AudioSource _breathSource;
        private float _breathTargetVolume;
        private bool _initialized;

        private GroupState _state = GroupState.Hidden;
        private Vector3 _anchorCenter;
        private Vector3 _surfaceNormal = Vector3.forward;
        private LightZone _boundZone;
        private float _elapsed;
        private float _closingElapsed;

        private float _maxPupilDeg = 32f;
        private float _baseEmission = 0.88f;
        private float _fadeStartDist = 14f;
        private float _fadeEndDist = 28f;

        public GroupState State => _state;
        public bool IsVisible => _state != GroupState.Hidden;
        public Vector3 AnchorCenter => _anchorCenter;
        public Vector3 SurfaceNormal => _surfaceNormal;
        public LightZone BoundZone => _boundZone;
        public int ActiveEyeCount => _pool != null ? _pool.ActiveCount : 0;
        public int OpenEyeCount => _pool != null ? _pool.CountOpenOrOpening() : 0;

        // Asymmetric horror cluster framing (1 hero eye + tilted center mid eye + outer depth-staggered eyes)
        private static readonly (float rx, float ry, float rz, float wMul, float roll)[] ClusterSlots =
        {
            (-0.22f,  0.14f,  0.00f, 0.92f,  -5f),
            ( 0.16f, -0.06f,  0.22f, 0.66f, -12f),
            ( 0.34f,  0.50f,  0.38f, 0.48f,   3f),
            ( 0.24f, -0.50f,  0.30f, 0.56f,  -2f),
            ( 0.62f,  0.16f,  0.55f, 0.42f,   7f),
            (-0.62f,  0.54f,  0.60f, 0.36f,   5f),
            (-0.56f, -0.34f,  0.48f, 0.40f,  -4f),
            ( 0.62f, -0.28f,  0.70f, 0.34f,  -6f),
        };

        public void Initialize(Mesh quadMesh, Material eyeMaterial, AudioClip breathClip)
        {
            if (_initialized)
            {
                if (quadMesh != null) _quadMesh = quadMesh;
                if (eyeMaterial != null) _eyeMaterial = eyeMaterial;
                UpdateAudioClip(breathClip);
                return;
            }
            _initialized = true;
            gameObject.layer = 0;

            _quadMesh = quadMesh != null ? quadMesh : Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            _eyeMaterial = eyeMaterial;
            _pool = new WatcherEyeInstancePool(MaxRoamingEyes);

            _breathSource = gameObject.AddComponent<AudioSource>();
            _breathSource.clip = breathClip != null ? breathClip : ProceduralAudioBank.WatcherBreathClip;
            _breathSource.loop = true;
            _breathSource.playOnAwake = false;
            _breathSource.spatialBlend = 1.0f;
            _breathSource.rolloffMode = AudioRolloffMode.Logarithmic;
            _breathSource.minDistance = 2.5f;
            _breathSource.maxDistance = 20.0f;
            _breathSource.volume = 0f;
        }

        public void UpdateAudioClip(AudioClip breathClip)
        {
            if (_breathSource != null)
                _breathSource.clip = breathClip != null ? breathClip : ProceduralAudioBank.WatcherBreathClip;
        }

        public bool SpawnCluster(
            Vector3 anchorCenter,
            Vector3 corridorForward,
            LightZone boundZone,
            int eyeCount,
            float minScale,
            float maxScale,
            float maxPupilDeg,
            float baseEmission,
            float fadeStartDist,
            float fadeEndDist,
            float breathVolume,
            Camera targetCam,
            float corridorHalfWidth = 1.12f,
            float corridorHalfHeight = 0.72f)
        {
            if (!_initialized || _pool == null || _quadMesh == null || _eyeMaterial == null) return false;

            HideImmediate();

            _mainCam = targetCam;
            _surfaceNormal = corridorForward.sqrMagnitude > 0.001f ? corridorForward.normalized : Vector3.forward;
            _anchorCenter = anchorCenter;
            _boundZone = boundZone;
            _breathTargetVolume = Mathf.Clamp01(breathVolume);
            _maxPupilDeg = maxPupilDeg;
            _baseEmission = baseEmission;
            _fadeStartDist = fadeStartDist;
            _fadeEndDist = fadeEndDist;

            transform.position = _anchorCenter;
            transform.rotation = Quaternion.LookRotation(_surfaceNormal, Vector3.up);

            Vector3 right = Vector3.Cross(Vector3.up, _surfaceNormal);
            if (right.sqrMagnitude < 0.001f) right = Vector3.right;
            else right.Normalize();

            float maxLeft = corridorHalfWidth;
            float maxRight = corridorHalfWidth;
            if (Physics.Raycast(_anchorCenter, -right, out RaycastHit hitL, corridorHalfWidth + 1.2f, ~0, QueryTriggerInteraction.Ignore))
                if (!(hitL.collider is CharacterController)) maxLeft = Mathf.Max(0.45f, hitL.distance - 0.18f);
            if (Physics.Raycast(_anchorCenter, right, out RaycastHit hitR, corridorHalfWidth + 1.2f, ~0, QueryTriggerInteraction.Ignore))
                if (!(hitR.collider is CharacterController)) maxRight = Mathf.Max(0.45f, hitR.distance - 0.18f);

            int desired = Mathf.Clamp(eyeCount, 1, MaxRoamingEyes);
            float heroWidth = Mathf.Clamp(Mathf.Lerp(0.76f, 1.02f, maxScale / 1.5f), 0.70f, 1.02f);

            for (int i = 0; i < desired; i++)
            {
                var slot = ClusterSlots[i % ClusterSlots.Length];
                float nx = Mathf.Clamp(slot.rx + Random.Range(-0.06f, 0.06f), -1f, 1f);
                float ny = Mathf.Clamp(slot.ry + Random.Range(-0.06f, 0.06f), -1f, 1f);

                float eyeWidth = Mathf.Clamp(heroWidth * slot.wMul * Random.Range(0.92f, 1.05f), 0.28f, 0.98f);
                float halfW = eyeWidth * 0.48f;
                float safeLeft = Mathf.Max(0.18f, maxLeft - halfW);
                float safeRight = Mathf.Max(0.18f, maxRight - halfW);
                float worldOffX = nx < 0f ? nx * safeLeft : nx * safeRight;
                float worldOffY = ny * corridorHalfHeight;
                float worldOffZ = -slot.rz * 0.85f;

                Vector3 eyePos = _anchorCenter + right * worldOffX + Vector3.up * worldOffY + _surfaceNormal * worldOffZ;
                eyePos.y = Mathf.Clamp(eyePos.y, 0.85f, 2.38f);

                _pool.AddEye(
                    eyePos,
                    _surfaceNormal,
                    eyeWidth,
                    slot.roll + Random.Range(-3.5f, 3.5f),
                    billboardBlend: 0.85f,
                    openStartTime: 0f,
                    openDuration: 0.35f,
                    startVisibility: 1f);
            }

            if (_pool.ActiveCount == 0) return false;

            _state = GroupState.Watching;
            _elapsed = 0f;
            _closingElapsed = 0f;

            if (_breathSource != null && _breathSource.clip != null)
            {
                _breathSource.volume = 0f;
                if (!_breathSource.isPlaying) _breathSource.Play();
            }

            return true;
        }

        public void BeginCloseOneByOne(float staggerMin, float staggerMax, float closeAnimDuration)
        {
            if (_state != GroupState.Watching || _pool == null) return;
            _state = GroupState.ClosingOneByOne;
            _closingElapsed = 0f;
            _pool.TriggerStaggeredClose(staggerMin, staggerMax, closeAnimDuration);
        }

        public void HideImmediate()
        {
            _pool?.Clear();
            _boundZone = null;
            _state = GroupState.Hidden;
            _elapsed = 0f;
            _closingElapsed = 0f;
            if (_breathSource != null)
            {
                _breathSource.volume = 0f;
                if (_breathSource.isPlaying) _breathSource.Stop();
            }
        }

        private void LateUpdate()
        {
            if (_state == GroupState.Hidden || _pool == null) return;
            float dt = Time.deltaTime;
            _elapsed += dt;

            if (_mainCam == null) _mainCam = Camera.main;

            if (_state == GroupState.Watching)
            {
                if (_breathSource != null)
                    _breathSource.volume = Mathf.MoveTowards(_breathSource.volume, _breathTargetVolume * GameSettingsManager.AmbienceVolumeScale, dt * 0.25f);
            }
            else if (_state == GroupState.ClosingOneByOne)
            {
                _closingElapsed += dt;
                if (_breathSource != null)
                    _breathSource.volume = Mathf.MoveTowards(_breathSource.volume, 0f, dt * 0.45f);

                if (_pool.AreAllClosed() || _closingElapsed > 5.0f)
                {
                    HideImmediate();
                    return;
                }
            }

            _pool.UpdateAndDraw(_quadMesh, _eyeMaterial, _mainCam, dt, _elapsed, _maxPupilDeg, _baseEmission, _fadeStartDist, _fadeEndDist);
        }
    }
}

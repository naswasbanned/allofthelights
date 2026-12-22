using System.Collections.Generic;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Manages a single pooled cluster (6-8 eyes) of the 2D almond-eye Watcher entity.
    /// Positions eyes organically RIGHT ACROSS the middle of dark open corridors (not glued
    /// to a side wall!) with dramatic size hierarchy (1 huge hero eye + mid + outer eyes)
    /// and depth stagger for haunting 2.5D hallway presence. Zero Instantiate at runtime!
    /// </summary>
    public class WatcherGroup : MonoBehaviour
    {
        public enum GroupState
        {
            Hidden,
            Watching,
            ClosingOneByOne
        }

        private const int MaxPoolSize = 8;

        private readonly List<WatcherEyeUnit> _pool = new List<WatcherEyeUnit>(MaxPoolSize);
        private readonly List<WatcherEyeUnit> _activeEyes = new List<WatcherEyeUnit>(MaxPoolSize);

        private AudioSource _breathSource;
        private AudioSource _cueSource;
        private float _breathTargetVolume;
        private bool _poolInitialized;

        private GroupState _state = GroupState.Hidden;
        private Vector3 _anchorCenter;
        private Vector3 _surfaceNormal = Vector3.forward;
        private LightZone _boundZone;
        private float _closingElapsed;

        public GroupState State => _state;
        public bool IsVisible => _state != GroupState.Hidden;
        public Vector3 AnchorCenter => _anchorCenter;
        public Vector3 SurfaceNormal => _surfaceNormal;
        public LightZone BoundZone => _boundZone;
        public int ActiveEyeCount => _activeEyes.Count;
        public IReadOnlyList<WatcherEyeUnit> ActiveEyes => _activeEyes;

        public void InitializePool(WatcherEyeUnit eyePrefab, AudioClip breathClip, AudioClip cueClip)
        {
            if (_poolInitialized) return;
            _poolInitialized = true;

            gameObject.layer = 0;

            _breathSource = gameObject.AddComponent<AudioSource>();
            _breathSource.clip = breathClip != null ? breathClip : ProceduralAudioBank.WatcherBreathClip;
            _breathSource.loop = true;
            _breathSource.playOnAwake = false;
            _breathSource.spatialBlend = 1.0f;
            _breathSource.rolloffMode = AudioRolloffMode.Logarithmic;
            _breathSource.minDistance = 2.5f;
            _breathSource.maxDistance = 20.0f;
            _breathSource.volume = 0f;

            _cueSource = gameObject.AddComponent<AudioSource>();
            _cueSource.clip = cueClip != null ? cueClip : ProceduralAudioBank.WatcherSpiralCueClip;
            _cueSource.loop = false;
            _cueSource.playOnAwake = false;
            _cueSource.spatialBlend = 1.0f;
            _cueSource.rolloffMode = AudioRolloffMode.Logarithmic;
            _cueSource.minDistance = 3.0f;
            _cueSource.maxDistance = 28.0f;
            _cueSource.volume = 0.65f;

            if (eyePrefab == null) return;
            for (int i = 0; i < MaxPoolSize; i++)
            {
                var eye = Instantiate(eyePrefab, transform);
                eye.name = $"WatcherEye2D_Pool_{i:00}";
                eye.gameObject.layer = 0;
                eye.DeactivateImmediate();
                _pool.Add(eye);
            }
        }

        public void UpdateAudioClips(AudioClip breathClip, AudioClip cueClip)
        {
            if (_breathSource != null)
                _breathSource.clip = breathClip != null ? breathClip : ProceduralAudioBank.WatcherBreathClip;
            if (_cueSource != null)
                _cueSource.clip = cueClip != null ? cueClip : ProceduralAudioBank.WatcherSpiralCueClip;
        }

        // Hand-tuned asymmetric composition slots (normalized width, height, depthOffset, widthScale, rollDeg)
        // Mirrors the iconic reference framing: 1 huge hero eye + tilted center mid eye + outer depth-staggered eyes!
        private static readonly (float rx, float ry, float rz, float wMul, float roll)[] ClusterSlots =
        {
            (-0.22f,  0.14f,  0.00f, 0.92f,  -5f),  // Hero large eye slightly off-center
            ( 0.16f, -0.06f,  0.22f, 0.66f, -12f),  // Iconic tilted mid-center eye
            ( 0.34f,  0.50f,  0.38f, 0.48f,   3f),  // Upper-right
            ( 0.24f, -0.50f,  0.30f, 0.56f,  -2f),  // Lower-right-center
            ( 0.62f,  0.16f,  0.55f, 0.42f,   7f),  // Far right upper
            (-0.62f,  0.54f,  0.60f, 0.36f,   5f),  // Far left upper (clear of hero!)
            (-0.56f, -0.34f,  0.48f, 0.40f,  -4f),  // Far left lower
            ( 0.62f, -0.28f,  0.70f, 0.34f,  -6f),  // Far right lower
        };

        /// <summary>
        /// Spawns an eerie 2D almond-eye curtain RIGHT IN THE MIDDLE of an open dark corridor
        /// centered at anchorCenter facing corridorForward toward the player.
        /// </summary>
        public bool SpawnClusterAtSurface(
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
            Transform targetCam,
            float corridorHalfWidth = 1.15f,
            float corridorHalfHeight = 0.78f,
            float wallOffset = 0.0f)
        {
            if (!_poolInitialized || _pool.Count == 0) return false;

            HideImmediate();

            _surfaceNormal = corridorForward.sqrMagnitude > 0.001f ? corridorForward.normalized : Vector3.forward;
            _anchorCenter = anchorCenter + _surfaceNormal * wallOffset;
            _boundZone = boundZone;
            _breathTargetVolume = Mathf.Clamp01(breathVolume);

            transform.position = _anchorCenter;
            transform.rotation = Quaternion.LookRotation(_surfaceNormal, Vector3.up);

            Vector3 right = Vector3.Cross(Vector3.up, _surfaceNormal);
            if (right.sqrMagnitude < 0.001f) right = Vector3.right;
            else right.Normalize();
            Vector3 up = Vector3.up;

            // Clamp horizontal span cleanly to the real flanking hallway walls so NO eye clips through walls!
            float maxLeft = corridorHalfWidth;
            float maxRight = corridorHalfWidth;
            if (Physics.Raycast(_anchorCenter, -right, out RaycastHit hitL, corridorHalfWidth + 1.2f, ~0, QueryTriggerInteraction.Ignore))
                if (!(hitL.collider is CharacterController)) maxLeft = Mathf.Max(0.45f, hitL.distance - 0.22f);
            if (Physics.Raycast(_anchorCenter, right, out RaycastHit hitR, corridorHalfWidth + 1.2f, ~0, QueryTriggerInteraction.Ignore))
                if (!(hitR.collider is CharacterController)) maxRight = Mathf.Max(0.45f, hitR.distance - 0.22f);

            int desired = Mathf.Clamp(eyeCount, 1, Mathf.Min(MaxPoolSize, _pool.Count));
            float heroWidth = Mathf.Clamp(Mathf.Lerp(0.76f, 1.08f, maxScale / 1.5f), 0.72f, 1.12f);

            for (int i = 0; i < desired; i++)
            {
                var slot = ClusterSlots[i % ClusterSlots.Length];
                // Subtle organic jitter so every spawn feels uniquely unsettling
                float jx = Random.Range(-0.07f, 0.07f);
                float jy = Random.Range(-0.07f, 0.07f);
                float nx = Mathf.Clamp(slot.rx + jx, -1f, 1f);
                float ny = Mathf.Clamp(slot.ry + jy, -1f, 1f);

                float eyeWidth = Mathf.Clamp(heroWidth * slot.wMul * Random.Range(0.92f, 1.05f), 0.28f, 0.98f);
                float roll = slot.roll + Random.Range(-3.5f, 3.5f);

                // Subtract eye half-width so even the HUGE hero eye NEVER clips into a side wall!
                float halfW = eyeWidth * 0.48f;
                float safeLeft = Mathf.Max(0.18f, maxLeft - halfW);
                float safeRight = Mathf.Max(0.18f, maxRight - halfW);
                float worldOffX = nx < 0f ? nx * safeLeft : nx * safeRight;
                float worldOffY = ny * corridorHalfHeight;
                float worldOffZ = -slot.rz * 0.85f; // deeper along corridor away from player

                Vector3 eyePos = _anchorCenter + right * worldOffX + up * worldOffY + _surfaceNormal * worldOffZ;
                eyePos.y = Mathf.Clamp(eyePos.y, 0.85f, 2.38f);

                var unit = _pool[i];
                unit.Activate(eyePos, _surfaceNormal, eyeWidth, targetCam, maxPupilDeg, baseEmission, fadeStartDist, fadeEndDist, roll, startOpenWeight: 1f);
                _activeEyes.Add(unit);
            }

            if (_activeEyes.Count == 0) return false;

            _state = GroupState.Watching;
            _closingElapsed = 0f;

            if (_breathSource != null && _breathSource.clip != null)
            {
                _breathSource.volume = 0f;
                if (!_breathSource.isPlaying) _breathSource.Play();
            }

            return true;
        }

        public void PlayOneShotCueFromCluster(float volume)
        {
            if (_cueSource == null || _cueSource.clip == null) return;
            _cueSource.transform.position = _anchorCenter;
            _cueSource.PlayOneShot(_cueSource.clip, Mathf.Clamp01(volume));
        }

        public void BeginCloseOneByOne(float staggerMin, float staggerMax, float closeAnimDuration)
        {
            if (_state != GroupState.Watching) return;
            _state = GroupState.ClosingOneByOne;
            _closingElapsed = 0f;

            var order = new List<int>(_activeEyes.Count);
            for (int i = 0; i < _activeEyes.Count; i++) order.Add(i);
            for (int i = order.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }

            float accumDelay = 0f;
            for (int k = 0; k < order.Count; k++)
            {
                var eye = _activeEyes[order[k]];
                if (eye != null)
                    eye.BeginClose(accumDelay, closeAnimDuration);
                accumDelay += Random.Range(staggerMin, staggerMax);
            }
        }

        public void HideImmediate()
        {
            for (int i = 0; i < _pool.Count; i++)
                if (_pool[i] != null) _pool[i].DeactivateImmediate();
            _activeEyes.Clear();
            _boundZone = null;
            _state = GroupState.Hidden;
            _closingElapsed = 0f;
            if (_breathSource != null)
            {
                _breathSource.volume = 0f;
                if (_breathSource.isPlaying) _breathSource.Stop();
            }
        }

        private void Update()
        {
            if (_state == GroupState.Hidden) return;
            float dt = Time.deltaTime;

            if (_state == GroupState.Watching)
            {
                if (_breathSource != null)
                    _breathSource.volume = Mathf.MoveTowards(_breathSource.volume, _breathTargetVolume, dt * 0.25f);
            }
            else if (_state == GroupState.ClosingOneByOne)
            {
                _closingElapsed += dt;
                if (_breathSource != null)
                    _breathSource.volume = Mathf.MoveTowards(_breathSource.volume, 0f, dt * 0.45f);

                bool allClosed = true;
                for (int i = 0; i < _activeEyes.Count; i++)
                {
                    if (_activeEyes[i] != null && !_activeEyes[i].IsFullyClosed)
                    {
                        allClosed = false;
                        break;
                    }
                }
                if (allClosed || _closingElapsed > 5.0f)
                {
                    HideImmediate();
                }
            }
        }
    }
}

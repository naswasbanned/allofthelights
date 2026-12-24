using System.Collections.Generic;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Floor 23 ("Poolrooms") signature twist controller:
    /// When BOTH light switches are flipped off, the drainage pumps engage and the main hall water
    /// smoothly drains from startWaterY (-0.05m) down to drainedWaterY (-2.28m) over drainDuration (22s),
    /// unblocking the previously submerged SE staircase & subterranean tunnel leading to the hidden ExitLift.
    /// </summary>
    public class PoolroomsDrainTwist : MonoBehaviour
    {
        [Header("Water & Reflection References")]
        [SerializeField] private List<Transform> waterPlanes = new List<Transform>();
        [SerializeField] private List<PoolWaterSlowZone> slowZones = new List<PoolWaterSlowZone>();
        [SerializeField] private PoolroomsPlanarReflection planarReflection;

        [Header("Submerged Passage Unblock")]
        [SerializeField] private GameObject drainBlocker;
        [SerializeField] private List<GameObject> revealOnDrainObjects = new List<GameObject>();
        [SerializeField] private AudioSource drainAudioSource;

        [Header("Drain Timing & Elevation")]
        [SerializeField] private float startWaterY = -0.05f;
        [SerializeField] private float drainedWaterY = -2.28f;
        [SerializeField] private float unblockThresholdY = -1.55f;
        [SerializeField] private float drainDuration = 22.0f;
        [SerializeField] private int requiredSwitches = 2;

        private bool _isDraining;
        private bool _isDrained;
        private float _elapsed;
        private float _currentWaterY = -0.05f;
        private List<LightSwitch> _trackedSwitches = new List<LightSwitch>();
        private static readonly int UseGlobalWaterLinePropID = Shader.PropertyToID("_PoolUseGlobalWaterLineY");
        private static readonly int GlobalWaterLinePropID = Shader.PropertyToID("_PoolGlobalWaterLineY");

        public bool IsDraining => _isDraining;
        public bool IsDrained => _isDrained;
        public float CurrentWaterY => _currentWaterY;
        public float DrainProgress => drainDuration > 0.01f ? Mathf.Clamp01(_elapsed / drainDuration) : 1f;

        public void Configure(List<Transform> planes, List<PoolWaterSlowZone> zones, PoolroomsPlanarReflection refl,
            GameObject blocker, List<GameObject> revealObjs, List<LightSwitch> switches, AudioSource audio = null)
        {
            waterPlanes = planes ?? new List<Transform>();
            slowZones = zones ?? new List<PoolWaterSlowZone>();
            planarReflection = refl;
            drainBlocker = blocker;
            revealOnDrainObjects = revealObjs ?? new List<GameObject>();
            _trackedSwitches = switches ?? new List<LightSwitch>();
            drainAudioSource = audio;
            requiredSwitches = Mathf.Max(1, _trackedSwitches.Count);
        }

        private void OnEnable()
        {
            _currentWaterY = startWaterY;
            _isDraining = false;
            _isDrained = false;
            _elapsed = 0f;
            ApplyWaterHeight(startWaterY);
            if (drainBlocker != null) drainBlocker.SetActive(true);
            SetRevealObjects(false);

            if (GameLoopManager.Instance != null)
                GameLoopManager.Instance.OnSwitchFlipped += HandleSwitchFlipped;
        }

        private void OnDisable()
        {
            if (GameLoopManager.Instance != null)
                GameLoopManager.Instance.OnSwitchFlipped -= HandleSwitchFlipped;
            Shader.SetGlobalFloat(UseGlobalWaterLinePropID, 0f);
        }

        private void OnDestroy()
        {
            Shader.SetGlobalFloat(UseGlobalWaterLinePropID, 0f);
        }

        private void HandleSwitchFlipped(int flipped, int total)
        {
            if (_isDraining || _isDrained) return;
            if (flipped >= Mathf.Min(requiredSwitches, total))
                BeginDrain();
        }

        private void Update()
        {
            // Fallback polling if floor loaded directly without GameLoopManager event hook
            if (!_isDraining && !_isDrained && _trackedSwitches.Count > 0)
            {
                int off = 0;
                for (int i = 0; i < _trackedSwitches.Count; i++)
                    if (_trackedSwitches[i] != null && _trackedSwitches[i].IsSwitchedOff) off++;
                if (off >= requiredSwitches) BeginDrain();
            }

            if (!_isDraining || _isDrained) return;

            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / Mathf.Max(0.1f, drainDuration));
            // Smooth cinematic ease-in-out drain curve
            float eased = t * t * (3f - 2f * t);
            _currentWaterY = Mathf.Lerp(startWaterY, drainedWaterY, eased);
            ApplyWaterHeight(_currentWaterY);

            if (drainBlocker != null && drainBlocker.activeSelf && _currentWaterY <= unblockThresholdY)
            {
                drainBlocker.SetActive(false);
                SetRevealObjects(true);
            }

            if (t >= 1f)
            {
                _isDraining = false;
                _isDrained = true;
                SetWaterActive(false);
                if (drainAudioSource != null && drainAudioSource.isPlaying)
                    drainAudioSource.Stop();
            }
        }

        public void BeginDrain()
        {
            if (_isDraining || _isDrained) return;
            _isDraining = true;
            _elapsed = 0f;
            SetWaterActive(true);
            if (drainAudioSource != null && !drainAudioSource.isPlaying)
                drainAudioSource.Play();
        }

        /// <summary>Instant helper for automated verification / playtesting.</summary>
        public void ForceDrainInstant()
        {
            _isDraining = false;
            _isDrained = true;
            _elapsed = drainDuration;
            _currentWaterY = drainedWaterY;
            ApplyWaterHeight(drainedWaterY);
            SetWaterActive(false);
            if (drainBlocker != null) drainBlocker.SetActive(false);
            SetRevealObjects(true);
        }

        public void ResetDrain()
        {
            _isDraining = false;
            _isDrained = false;
            _elapsed = 0f;
            _currentWaterY = startWaterY;
            SetWaterActive(true);
            ApplyWaterHeight(startWaterY);
            if (drainBlocker != null) drainBlocker.SetActive(true);
            SetRevealObjects(false);
        }

        private void SetWaterActive(bool active)
        {
            for (int i = 0; i < waterPlanes.Count; i++)
                if (waterPlanes[i] != null) waterPlanes[i].gameObject.SetActive(active);
            if (planarReflection != null) planarReflection.enabled = active;
        }

        private void ApplyWaterHeight(float y)
        {
            for (int i = 0; i < waterPlanes.Count; i++)
            {
                var wp = waterPlanes[i];
                if (wp == null) continue;
                var lp = wp.localPosition;
                lp.y = y;
                wp.localPosition = lp;
            }
            for (int i = 0; i < slowZones.Count; i++)
            {
                if (slowZones[i] != null)
                    slowZones[i].SetWaterSurfaceY(y + 0.01f);
            }
            if (planarReflection != null)
                planarReflection.SetWaterWorldY(y);
            // Keep shader underwater tint/caustics band synced with live draining surface (SRP Batcher safe)!
            Shader.SetGlobalFloat(UseGlobalWaterLinePropID, 1f);
            Shader.SetGlobalFloat(GlobalWaterLinePropID, y);
        }

        private void SetRevealObjects(bool active)
        {
            for (int i = 0; i < revealOnDrainObjects.Count; i++)
                if (revealOnDrainObjects[i] != null)
                    revealOnDrainObjects[i].SetActive(active);
        }
    }
}

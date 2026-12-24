using System.Collections.Generic;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Distance-based chapter light culler + smooth Bright/Dim ambient modulator for Act 5 Poolrooms.
    /// ONLY controls lights registered in its own clusters list (NEVER touches the player's flashlight).
    /// Keeps active shadowed lights minimal (<= 6-8 simultaneously) so the player's flashlight always
    /// has shadow-atlas headroom and bright vs. dim chapters maintain dramatic contrast.
    /// </summary>
    public class PoolroomsZoneLightCuller : MonoBehaviour
    {
        [System.Serializable]
        public class ChapterCluster
        {
            public string chapterName;
            public Vector3 center;
            public float activateRadius = 68f;
            public List<Light> lights = new List<Light>();
        }

        [System.Serializable]
        public struct DimZoneBox
        {
            public string name;
            public Bounds bounds;
        }

        [SerializeField] private List<ChapterCluster> clusters = new List<ChapterCluster>();
        [SerializeField] private List<DimZoneBox> dimZones = new List<DimZoneBox>();
        [SerializeField] private float checkInterval = 0.20f;

        [Header("Per-Chapter Ambient (Bright Window Halls vs. Dim Enclosed Chapters)")]
        [SerializeField] private Color brightSky = new Color(0.30f, 0.29f, 0.25f);
        [SerializeField] private Color brightEquator = new Color(0.24f, 0.23f, 0.20f);
        [SerializeField] private Color brightGround = new Color(0.17f, 0.16f, 0.14f);
        [SerializeField] private Color dimSky = new Color(0.06f, 0.06f, 0.055f);
        [SerializeField] private Color dimEquator = new Color(0.045f, 0.045f, 0.04f);
        [SerializeField] private Color dimGround = new Color(0.035f, 0.035f, 0.03f);
        [SerializeField] private float ambientBlendSpeed = 2.2f;

        private Transform _player;
        private float _timer;
        private float _currentBrightWeight = 1f;
        private float _targetBrightWeight = 1f;

        public void Configure(List<ChapterCluster> list, List<DimZoneBox> dims = null)
        {
            clusters = list ?? new List<ChapterCluster>();
            dimZones = dims ?? new List<DimZoneBox>();
        }

        private void OnEnable()
        {
            _timer = 0f;
            EvaluateNow(immediateAmbient: true);
        }

        private void Update()
        {
            if (Mathf.Abs(_currentBrightWeight - _targetBrightWeight) > 0.002f)
            {
                _currentBrightWeight = Mathf.MoveTowards(_currentBrightWeight, _targetBrightWeight, Time.deltaTime * ambientBlendSpeed);
                ApplyAmbient(_currentBrightWeight);
            }

            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            _timer = checkInterval;
            EvaluateNow(immediateAmbient: false);
        }

        public void EvaluateAt(Vector3 refPos, bool immediateAmbient = true)
        {
            for (int i = 0; i < clusters.Count; i++)
            {
                var c = clusters[i];
                if (c == null || c.lights == null) continue;
                float r2 = c.activateRadius * c.activateRadius;
                bool on = (refPos - c.center).sqrMagnitude <= r2;
                for (int j = 0; j < c.lights.Count; j++)
                {
                    if (c.lights[j] != null && c.lights[j].enabled != on)
                        c.lights[j].enabled = on;
                }
            }

            bool inDim = false;
            for (int i = 0; i < dimZones.Count; i++)
            {
                if (dimZones[i].bounds.Contains(refPos)) { inDim = true; break; }
            }
            _targetBrightWeight = inDim ? 0f : 1f;
            if (immediateAmbient)
            {
                _currentBrightWeight = _targetBrightWeight;
                ApplyAmbient(_currentBrightWeight);
            }
        }

        private void ApplyAmbient(float brightW)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(dimSky, brightSky, brightW);
            RenderSettings.ambientEquatorColor = Color.Lerp(dimEquator, brightEquator, brightW);
            RenderSettings.ambientGroundColor = Color.Lerp(dimGround, brightGround, brightW);
            DynamicGI.UpdateEnvironment();
        }

        private void EvaluateNow(bool immediateAmbient)
        {
            if (_player == null)
            {
                var pc = FindFirstObjectByType<PlayerController>();
                if (pc != null) _player = pc.transform;
                else if (Camera.main != null) _player = Camera.main.transform;
            }
            if (_player != null) EvaluateAt(_player.position, immediateAmbient);
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Represents a room or corridor zone controlled by a single LightSwitch.
    /// Tracks IsLit so future monsters (Lit-area safety) can query room lighting state.
    /// </summary>
    public class LightZone : MonoBehaviour
    {
        [SerializeField] private string zoneName = "Zone";
        [SerializeField] private List<Light> zoneLights = new List<Light>();
        [SerializeField] private List<Renderer> emissiveFixtures = new List<Renderer>();
        [SerializeField] private Color litEmissionColor = ArtPalette.LightOffice * 2.5f;
        [SerializeField] private Color unlitBaseColor = ArtPalette.WallTrimCharcoal;

        private readonly List<float> _baseIntensities = new List<float>();
        private MaterialPropertyBlock _mpb;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public string ZoneName => zoneName;
        public bool IsLit { get; private set; } = true;

        public void Configure(string name, List<Light> lights, List<Renderer> fixtures)
        {
            zoneName = name;
            zoneLights = lights ?? new List<Light>();
            emissiveFixtures = fixtures ?? new List<Renderer>();
        }

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            _baseIntensities.Clear();
            foreach (var l in zoneLights)
            {
                _baseIntensities.Add(l != null ? l.intensity : 1f);
            }
            ApplyVisualState(true, 1f);
        }

        public void TurnOffWithFlicker()
        {
            if (!IsLit) return;
            IsLit = false;
            StopAllCoroutines();
            StartCoroutine(FlickerOffRoutine());
        }

        /// <summary>
        /// Act 2 Floor 6 & 7 Re-Ignite Twist: switches an already-dark room back ON with an eerie fluorescent strike!
        /// </summary>
        public void TurnOnWithFlicker()
        {
            if (IsLit) return;
            IsLit = true;
            StopAllCoroutines();
            StartCoroutine(FlickerOnRoutine());
        }

        private IEnumerator FlickerOffRoutine()
        {
            // Snappy instant breaker cut on frame 0 + single subtle 25ms spark blink (zero sluggish lag!)
            ApplyVisualState(false, 0f);
            yield return new WaitForSeconds(0.025f);
            ApplyVisualState(true, 0.28f);
            yield return new WaitForSeconds(0.022f);
            ApplyVisualState(false, 0f);
        }

        private IEnumerator FlickerOnRoutine()
        {
            ApplyVisualState(true, 0.35f);
            yield return new WaitForSeconds(0.055f);
            ApplyVisualState(false, 0f);
            yield return new WaitForSeconds(0.045f);
            ApplyVisualState(true, 1.0f);
        }

        private void ApplyVisualState(bool lit, float intensityScale)
        {
            for (int i = 0; i < zoneLights.Count; i++)
            {
                var l = zoneLights[i];
                if (l == null) continue;
                l.enabled = lit;
                if (lit && i < _baseIntensities.Count)
                    l.intensity = _baseIntensities[i] * intensityScale;
            }

            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            foreach (var r in emissiveFixtures)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(EmissionColorId, lit ? litEmissionColor * intensityScale : Color.black);
                _mpb.SetColor(BaseColorId, lit ? Color.white : unlitBaseColor);
                r.SetPropertyBlock(_mpb);
            }
        }
    }
}

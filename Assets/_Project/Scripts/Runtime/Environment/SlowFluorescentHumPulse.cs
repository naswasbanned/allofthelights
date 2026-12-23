using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Very slow, gentle non-strobe fluorescent ceiling panel drift for Act 5 Floor 1.
    /// Strictly clamps Perlin noise to [0,1] before any curve shaping (AGENTS.md Patch #3).
    /// </summary>
    public class SlowFluorescentHumPulse : MonoBehaviour
    {
        [SerializeField] private Renderer targetRenderer;
        [SerializeField] private Color baseEmission = new Color(1.0f, 0.97f, 0.72f, 1f);
        [SerializeField] private float emissionStrength = 1.85f;
        [SerializeField] private float speed = 0.28f;
        [SerializeField] private float phaseOffset = 0f;
        [Range(0f, 0.45f)]
        [SerializeField] private float maxDip = 0.22f;

        private MaterialPropertyBlock _mpb;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            if (targetRenderer == null) targetRenderer = GetComponent<Renderer>();
            _mpb = new MaterialPropertyBlock();
        }

        private void Update()
        {
            if (targetRenderer == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            float n = Mathf.Clamp01(Mathf.PerlinNoise(Time.time * speed + phaseOffset, phaseOffset * 0.37f));
            float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * (speed * 2.1f) + phaseOffset * 1.7f);
            // Smooth gentle sag — never rapid strobe!
            float dip = Mathf.Pow(Mathf.Clamp01(n * 0.65f + wave * 0.35f), 1.6f) * maxDip;
            float intensity = emissionStrength * (1f - dip);

            targetRenderer.GetPropertyBlock(_mpb);
            _mpb.SetColor(EmissionColorId, baseEmission * intensity);
            targetRenderer.SetPropertyBlock(_mpb);
        }
    }
}

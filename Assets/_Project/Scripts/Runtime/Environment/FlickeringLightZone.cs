using System.Collections.Generic;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Adds organic fluorescent flicker to a LightZone while it remains lit.
    /// Used on Act 2 Floor 6 (sickly green flickering office) and Floor 9 (uncanny collapse).
    /// Respects LightZone.IsLit and never touches shadow settings.
    /// </summary>
    [RequireComponent(typeof(LightZone))]
    public class FlickeringLightZone : MonoBehaviour
    {
        [SerializeField] private LightZone zone;
        [SerializeField] private List<Light> targetLights = new List<Light>();
        [SerializeField] private float minScale = 0.25f;
        [SerializeField] private float maxScale = 1.08f;
        [SerializeField] private float flickerRate = 9.5f;
        [SerializeField] private float dropoutChance = 0.14f;

        private readonly List<float> _baseIntensities = new List<float>();
        private float _seed;
        private float _nextDropoutCheck;
        private float _dropoutUntil;

        public void Configure(LightZone z, List<Light> lights, float minS = 0.25f, float maxS = 1.08f, float rate = 9.5f, float dropChance = 0.14f)
        {
            zone = z;
            targetLights = lights ?? new List<Light>();
            minScale = minS;
            maxScale = maxS;
            flickerRate = rate;
            dropoutChance = dropChance;
        }

        private void Awake()
        {
            if (zone == null) zone = GetComponent<LightZone>();
            _seed = Random.Range(0f, 100f);
            _baseIntensities.Clear();
            foreach (var l in targetLights)
                _baseIntensities.Add(l != null ? l.intensity : 12f);
        }

        private void Update()
        {
            if (zone == null || !zone.IsLit) return;

            float t = Time.time;
            if (t >= _nextDropoutCheck)
            {
                _nextDropoutCheck = t + Random.Range(0.28f, 1.35f);
                if (Random.value < dropoutChance)
                    _dropoutUntil = t + Random.Range(0.05f, 0.14f);
            }

            float scale;
            if (t < _dropoutUntil)
            {
                scale = minScale * 0.35f;
            }
            else
            {
                // Clamp01 is MANDATORY: Unity's Mathf.PerlinNoise can return slightly negative values,
                // and Mathf.Pow(negative, 0.65f) produces NaN -> poisons URP HDR Bloom into a 1-frame white screen flash!
                float n = Mathf.Clamp01(Mathf.PerlinNoise(_seed, t * flickerRate));
                scale = Mathf.Lerp(minScale, maxScale, Mathf.Pow(n, 0.65f));
            }

            if (!float.IsFinite(scale))
                scale = 1f;
            scale = Mathf.Clamp(scale, 0.05f, 1.2f);

            for (int i = 0; i < targetLights.Count; i++)
            {
                var l = targetLights[i];
                if (l != null && l.enabled && i < _baseIntensities.Count)
                    l.intensity = _baseIntensities[i] * scale;
            }
        }
    }
}

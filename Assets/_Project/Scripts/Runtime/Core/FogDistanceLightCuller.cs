using System.Collections.Generic;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Distance-culls shadow-casting ceiling lights hidden deep inside dense indoor distance fog
    /// (e.g., Floor 20 Backrooms where indoorFogDensity ~0.046 hides everything past ~34m).
    /// Prevents 18+ simultaneous shadow maps from overflowing the 4096x4096 URP shadow atlas
    /// and reduces GPU frame spikes / TDR risk while keeping zero light leaks (active lights
    /// retain full shadows; lights whose LightZone is turned off are never re-enabled).
    /// </summary>
    public class FogDistanceLightCuller : MonoBehaviour
    {
        private struct TrackedLight
        {
            public Light light;
            public LightZone zone;
            public Vector3 position;
        }

        private readonly List<TrackedLight> _tracked = new List<TrackedLight>();
        private Transform _viewer;
        private float _cullDistSq;
        private float _enableDistSq;
        private float _timer;
        private const float UpdateInterval = 0.2f;

        public void Initialize(Transform viewer, float fogDensity)
        {
            _viewer = viewer;
            _tracked.Clear();

            // For Exp2 fog: transmittance = exp(-(d * density)^2).
            // At d * density = 1.60, fog opacity is ~92.3% (1.80 => ~96.1%).
            // Backrooms (density 0.046): cullDist ~= 35m, enableDist ~= 31.5m.
            float safeDensity = Mathf.Max(0.02f, fogDensity);
            float cullDist = Mathf.Clamp(1.62f / safeDensity, 24f, 48f);
            float enableDist = Mathf.Max(18f, cullDist - 3.5f);
            _cullDistSq = cullDist * cullDist;
            _enableDistSq = enableDist * enableDist;

            foreach (var l in GetComponentsInChildren<Light>(true))
            {
                if (l == null || l.type == LightType.Directional || l.shadows == LightShadows.None)
                    continue;
                if (l.GetComponentInParent<LightSwitch>() != null) continue;
                if (l.GetComponentInParent<ExitSignController>() != null) continue;
                if (l.GetComponentInParent<FogVent>() != null) continue;

                _tracked.Add(new TrackedLight
                {
                    light = l,
                    zone = l.GetComponentInParent<LightZone>(),
                    position = l.transform.position
                });
            }

            _timer = 0f;
            EvaluateNow();
        }

        private void Update()
        {
            if (_tracked.Count == 0) return;
            _timer += Time.deltaTime;
            if (_timer < UpdateInterval) return;
            _timer = 0f;
            EvaluateNow();
        }

        private void EvaluateNow()
        {
            if (_viewer == null)
            {
                var cam = Camera.main;
                if (cam != null) _viewer = cam.transform;
                else return;
            }

            Vector3 vp = _viewer.position;
            for (int i = 0; i < _tracked.Count; i++)
            {
                var t = _tracked[i];
                if (t.light == null) continue;

                // Never re-enable a light whose LightZone has already been switched off!
                if (t.zone != null && !t.zone.IsLit)
                {
                    if (t.light.enabled) t.light.enabled = false;
                    continue;
                }

                float dx = t.position.x - vp.x;
                float dz = t.position.z - vp.z;
                float distSq = dx * dx + dz * dz;

                if (t.light.enabled && distSq > _cullDistSq)
                    t.light.enabled = false;
                else if (!t.light.enabled && distSq < _enableDistSq)
                    t.light.enabled = true;
            }
        }
    }
}

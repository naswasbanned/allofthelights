using System.Collections.Generic;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Keeps the guard readable when the player's flashlight hits him at close range.
    /// Works like eye adaptation: past the comfortable brightness the surface colours are
    /// eased down, so face and shirt keep their detail. Lights and other objects are untouched.
    /// </summary>
    [DisallowMultipleComponent]
    public class GuardTorchExposure : MonoBehaviour
    {
        [Tooltip("Flashlight intensity / distance squared that still looks right (42 at 6 m = 1.2).")]
        [Min(0.05f)] public float comfortable = 1.2f;
        [Tooltip("0 = no correction, 1 = brightness never rises above the comfortable level.")]
        [Range(0f, 1f)] public float amount = 0.85f;
        [Range(0.05f, 1f)] public float darkest = 0.2f;
        [Min(0.02f)] public float adaptTime = 0.15f;
        public float aimHeight = 1.35f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
        private readonly List<Material> _materials = new List<Material>();
        private readonly List<Color> _baseColors = new List<Color>();
        private readonly List<float> _smoothness = new List<float>();
        private Light _torch;
        private float _nextSearch, _current = 1f, _applied = 1f;

        private void Start()
        {
            // one runtime copy per shared material, so the renderers still batch together
            var copies = new Dictionary<Material, Material>();
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            {
                Material[] shared = r.sharedMaterials;
                for (int i = 0; i < shared.Length; i++)
                {
                    Material source = shared[i];
                    if (source == null || !source.HasProperty(BaseColorId)) continue;
                    if (!copies.TryGetValue(source, out Material copy))
                    {
                        copy = new Material(source) { name = source.name };
                        copies.Add(source, copy);
                        _materials.Add(copy);
                        _baseColors.Add(source.GetColor(BaseColorId).linear);
                        _smoothness.Add(source.HasProperty(SmoothnessId) ? source.GetFloat(SmoothnessId) : 0f);
                    }
                    shared[i] = copy;
                }
                r.sharedMaterials = shared;
            }
        }

        private void OnDestroy()
        {
            foreach (Material m in _materials) if (m != null) Destroy(m);
        }

        private void LateUpdate()
        {
            if (_torch == null && Time.time >= _nextSearch)
            {
                _nextSearch = Time.time + 1f;
                FlashlightController controller = FindFirstObjectByType<FlashlightController>();
                if (controller != null) _torch = controller.GetComponentInChildren<Light>(true);
            }
            _current = Mathf.Lerp(_current, Target(), 1f - Mathf.Exp(-Time.deltaTime * 3f / adaptTime));
            if (Mathf.Abs(_current - _applied) < 0.004f) return;
            _applied = _current;
            for (int i = 0; i < _materials.Count; i++)
            {
                Color c = _baseColors[i] * _current;
                c.a = _baseColors[i].a;
                _materials[i].SetColor(BaseColorId, c.gamma);
                // highlights ignore the base colour, so soften them too (transparent eye gloss stays)
                if (c.a > 0.5f) _materials[i].SetFloat(SmoothnessId, _smoothness[i] * Mathf.Lerp(0.62f, 1f, _current));
            }
        }

        private float Target()
        {
            if (_torch == null || !_torch.isActiveAndEnabled) return 1f;
            Vector3 to = transform.position + Vector3.up * aimHeight - _torch.transform.position;
            float distance = Mathf.Max(0.6f, to.magnitude);
            if (distance > _torch.range) return 1f;
            float angle = Vector3.Angle(_torch.transform.forward, to);
            // his body is wide: count him as lit a little outside the exact aim point
            float cone = Mathf.InverseLerp(_torch.spotAngle * 0.5f + 6f, _torch.innerSpotAngle * 0.5f, angle);
            float light = _torch.intensity * cone / (distance * distance);
            if (light <= comfortable) return 1f;
            return Mathf.Max(darkest, Mathf.Pow(comfortable / light, amount));
        }
    }
}

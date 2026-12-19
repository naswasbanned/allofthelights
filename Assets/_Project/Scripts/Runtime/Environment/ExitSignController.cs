using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Overhead EXIT guidance sign along corridors pointing toward the elevator & locked Exit Stairs.
    /// Remains dim during normal patrol; illuminates brightly once the last switch is flipped.
    /// </summary>
    public class ExitSignController : MonoBehaviour
    {
        [SerializeField] private Renderer signFaceRenderer;
        [SerializeField] private Light signGlowLight;
        [SerializeField] private Color activeEmission = new Color(0.22f, 2.4f, 0.85f, 1f);
        [SerializeField] private Color idleEmission = new Color(0.03f, 0.12f, 0.05f, 1f);
        [SerializeField] private float activeLightIntensity = 3.2f;

        private MaterialPropertyBlock _mpb;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private bool _active;

        public void Configure(Renderer face, Light glow)
        {
            signFaceRenderer = face;
            signGlowLight = glow;
        }

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            SetEscapeActive(false);
        }

        private void Update()
        {
            if (!_active || signGlowLight == null) return;
            float pulse = 0.88f + 0.12f * Mathf.Sin(Time.time * 4.5f);
            signGlowLight.intensity = activeLightIntensity * pulse;
        }

        public void SetEscapeActive(bool active)
        {
            _active = active;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            if (signFaceRenderer != null)
            {
                signFaceRenderer.GetPropertyBlock(_mpb);
                _mpb.SetColor(BaseColorId, active ? new Color(0.2f, 0.95f, 0.45f) : new Color(0.08f, 0.14f, 0.1f));
                _mpb.SetColor(EmissionColorId, active ? activeEmission : idleEmission);
                signFaceRenderer.SetPropertyBlock(_mpb);
            }

            if (signGlowLight != null)
            {
                signGlowLight.enabled = active;
                signGlowLight.intensity = active ? activeLightIntensity : 0f;
            }
        }
    }
}

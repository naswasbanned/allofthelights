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
        [SerializeField] private Renderer signFaceBackRenderer;
        [SerializeField] private Light signGlowLight;
        [SerializeField] private Color activeEmission = ArtPalette.SignalSafeExit * 2.0f;
        [SerializeField] private Color idleEmission = ArtPalette.SignalSafeExitIdle * 0.45f;
        [SerializeField] private float activeLightIntensity = 2.4f;

        private MaterialPropertyBlock _mpb;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private bool _active;

        public void Configure(Renderer face, Light glow, Renderer faceBack = null)
        {
            signFaceRenderer = face;
            signFaceBackRenderer = faceBack;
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

            ApplyFaceState(signFaceRenderer, active);
            ApplyFaceState(signFaceBackRenderer, active);

            if (signGlowLight != null)
            {
                signGlowLight.enabled = active;
                signGlowLight.intensity = active ? activeLightIntensity : 0f;
            }
        }

        private void ApplyFaceState(Renderer faceRenderer, bool active)
        {
            if (faceRenderer == null) return;
            faceRenderer.GetPropertyBlock(_mpb);
            faceRenderer.enabled = true;
            _mpb.SetColor(BaseColorId, active ? ArtPalette.UiTextPrimary : ArtPalette.SignalSafeExitIdle);
            _mpb.SetColor(EmissionColorId, active ? activeEmission : idleEmission);
            faceRenderer.SetPropertyBlock(_mpb);
        }
    }
}

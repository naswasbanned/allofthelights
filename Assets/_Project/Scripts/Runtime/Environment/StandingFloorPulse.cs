using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Gentle breathing alpha/scale pulse for the glowing green floor highlight circle
    /// beneath Standing Switch pedestals. Automatically pauses when disabled on switch-off.
    /// </summary>
    public class StandingFloorPulse : MonoBehaviour
    {
        [SerializeField] private Renderer targetRenderer;
        [SerializeField] private Color baseColor = new Color(0.02f, 1.55f, 0.45f, 1.0f);
        [SerializeField] private float pulseSpeed = 2.4f;
        [SerializeField] private float scaleAmplitude = 0.055f;

        private Vector3 _baseScale;
        private MaterialPropertyBlock _mpb;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private void Awake()
        {
            _baseScale = transform.localScale;
            if (targetRenderer == null) targetRenderer = GetComponent<Renderer>();
            _mpb = new MaterialPropertyBlock();
        }

        private void Update()
        {
            if (_mpb == null)
            {
                _mpb = new MaterialPropertyBlock();
                _baseScale = transform.localScale;
                if (targetRenderer == null) targetRenderer = GetComponent<Renderer>();
            }

            float w = 0.5f + 0.5f * Mathf.Sin(Time.time * pulseSpeed);
            float s = 1f + (w - 0.5f) * 2f * scaleAmplitude;
            transform.localScale = new Vector3(_baseScale.x * s, _baseScale.y, _baseScale.z * s);

            if (targetRenderer != null)
            {
                Color c = baseColor;
                c.a = Mathf.Lerp(0.68f, 1.0f, w);
                targetRenderer.GetPropertyBlock(_mpb);
                _mpb.SetColor(BaseColorId, c);
                targetRenderer.SetPropertyBlock(_mpb);
            }
        }
    }
}

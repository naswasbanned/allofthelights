using System.Collections.Generic;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Interactive controller for Prop_Act7_ThermalSwitch (3D-32) driving SHD-03 (Act7_ThermalWhitening.shader).
    /// Press [E] to toggle a smooth radial Thermal Whitening wave (0 -> 1 or 1 -> 0) across all linked pavilion renderers.
    /// Also exposes an Inspector slider for live shader lookdev inspection in Play Mode.
    /// </summary>
    public class Act6ShaderTestSwitch : MonoBehaviour, IInteractable
    {
        [Header("Switch Animation")]
        [SerializeField] private Transform actuatorPivot;
        [SerializeField] private Renderer statusLensRenderer;
        [SerializeField] private Renderer leverGlowRenderer;
        [SerializeField] private AudioClip switchClickClip;
        [SerializeField] private float offLocalY = -0.026f;
        [SerializeField] private float onLocalY = 0.018f;

        [Header("Thermal Whitening Targets (SHD-03)")]
        [SerializeField] private List<Renderer> whiteningTargets = new List<Renderer>();
        [SerializeField] private float waveDuration = 2.6f;
        [SerializeField] private float waveMaxRadius = 15.0f;

        [Header("Live Inspector Testing")]
        [Range(0f, 1f)]
        [SerializeField] private float currentProgress = 0f;
        [SerializeField] private bool isWhitened = false;

        private MaterialPropertyBlock _targetMpb;
        private MaterialPropertyBlock _ledMpb;
        private Vector3 _actuatorBaseLocalPos;
        private bool _hasBasePos;

        private static readonly int WhiteningProgressId = Shader.PropertyToID("_WhiteningProgress");
        private static readonly int WaveOriginId        = Shader.PropertyToID("_WaveOrigin");
        private static readonly int WaveMaxRadiusId     = Shader.PropertyToID("_WaveMaxRadius");
        private static readonly int EmissionColorId     = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId         = Shader.PropertyToID("_BaseColor");

        public bool IsWhitened => isWhitened;
        public float CurrentProgress => currentProgress;

        public void Configure(Transform actuator, Renderer statusLens, Renderer leverGlow, List<Renderer> targets, float maxRadius = 15f, AudioClip clickClip = null)
        {
            actuatorPivot = actuator;
            statusLensRenderer = statusLens;
            leverGlowRenderer = leverGlow;
            whiteningTargets = targets ?? new List<Renderer>();
            waveMaxRadius = maxRadius;
            if (clickClip != null) switchClickClip = clickClip;
        }

        private void Awake()
        {
            _targetMpb = new MaterialPropertyBlock();
            _ledMpb = new MaterialPropertyBlock();
            if (actuatorPivot != null)
            {
                _actuatorBaseLocalPos = actuatorPivot.localPosition;
                _hasBasePos = true;
            }
            ApplyShaderState();
        }

        public string GetPromptText()
        {
            return isWhitened
                ? "[E] Reset Thermal Whitening (SHD-03)"
                : "[E] Activate Thermal Switch (M-01 Whitening)";
        }

        public bool CanInteract() => true;

        public void Interact(GameObject interactor)
        {
            isWhitened = !isWhitened;
            if (switchClickClip != null)
                AudioSource.PlayClipAtPoint(switchClickClip, transform.position, 0.72f);
        }

        public void SetWhitenedImmediate(bool whitened)
        {
            isWhitened = whitened;
            currentProgress = whitened ? 1f : 0f;
            ApplyShaderState();
        }

        private void Update()
        {
            float target = isWhitened ? 1f : 0f;
            if (!Mathf.Approximately(currentProgress, target))
            {
                float speed = 1f / Mathf.Max(0.2f, waveDuration);
                currentProgress = Mathf.MoveTowards(currentProgress, target, Time.deltaTime * speed);
                ApplyShaderState();
            }

            if (actuatorPivot != null && _hasBasePos)
            {
                // Move smoothly along Blender Z-up (stored inside -90 X wrapped FBX)
                Vector3 lp = actuatorPivot.localPosition;
                float targetZ = Mathf.Lerp(offLocalY, onLocalY, isWhitened ? 1f : 0f);
                lp.z = Mathf.Lerp(lp.z, targetZ, Time.deltaTime * 14f);
                actuatorPivot.localPosition = lp;
            }
        }

        private void ApplyShaderState()
        {
            if (_targetMpb == null) _targetMpb = new MaterialPropertyBlock();
            if (_ledMpb == null) _ledMpb = new MaterialPropertyBlock();

            Vector4 origin = new Vector4(transform.position.x, transform.position.y, transform.position.z, 1f);
            for (int i = 0; i < whiteningTargets.Count; i++)
            {
                Renderer r = whiteningTargets[i];
                if (r == null) continue;
                r.GetPropertyBlock(_targetMpb);
                _targetMpb.SetFloat(WhiteningProgressId, currentProgress);
                _targetMpb.SetVector(WaveOriginId, origin);
                _targetMpb.SetFloat(WaveMaxRadiusId, waveMaxRadius);
                r.SetPropertyBlock(_targetMpb);
            }

            Color statusEmit = Color.Lerp(new Color(0.55f, 0.72f, 0.85f) * 0.6f, new Color(0.95f, 0.99f, 1.0f) * 2.8f, currentProgress);
            if (statusLensRenderer != null)
            {
                statusLensRenderer.GetPropertyBlock(_ledMpb);
                _ledMpb.SetColor(EmissionColorId, statusEmit);
                _ledMpb.SetColor(BaseColorId, Color.Lerp(new Color(0.45f, 0.55f, 0.65f), Color.white, currentProgress));
                statusLensRenderer.SetPropertyBlock(_ledMpb);
            }

            Color heatEmit = Color.Lerp(new Color(0.40f, 0.52f, 0.62f) * 0.45f, new Color(1.0f, 0.84f, 0.48f) * 3.0f, currentProgress);
            if (leverGlowRenderer != null)
            {
                leverGlowRenderer.GetPropertyBlock(_ledMpb);
                _ledMpb.SetColor(EmissionColorId, heatEmit);
                leverGlowRenderer.SetPropertyBlock(_ledMpb);
            }
        }
    }
}

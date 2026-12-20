using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// One-way industrial wall toggle switch (per GDD R6): once turned off, stays off.
    /// Uses the uploaded beveled faceplate, recessed screws, hinged paddle lever & curved green LED lens.
    /// Routes indicator light strictly through an unscaled outward Spot (Patch #1 zero light leaks).
    /// </summary>
    public class LightSwitch : MonoBehaviour, IInteractable
    {
        [Header("References")]
        [SerializeField] private LightZone targetZone;
        [SerializeField] private Transform leverPivot;
        [SerializeField] private Renderer ledRenderer;
        [SerializeField] private Light localIndicatorLight;
        [SerializeField] private AudioClip switchToggleClip;

        [Header("Lever Animation (Local X Degrees)")]
        [SerializeField] private float onAngleX = -12f;  // Lever upright, glowing curved green lens fully visible!
        [SerializeField] private float offAngleX = 24f;  // Flipped down, lens completely dead smoked dark
        [SerializeField] private float flipSpeed = 16f;

        private bool _isSwitchedOff;
        private float _currentAngleX;
        private MaterialPropertyBlock _mpb;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        public bool IsSwitchedOff => _isSwitchedOff;
        public LightZone TargetZone => targetZone;
        public AudioClip SwitchToggleClip => switchToggleClip;

        public void Configure(LightZone zone, Transform lever, Renderer led, Light indicator, AudioClip customClip = null)
        {
            targetZone = zone;
            leverPivot = lever;
            ledRenderer = led;
            localIndicatorLight = indicator;
            if (customClip != null) switchToggleClip = customClip;
        }

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            _currentAngleX = _isSwitchedOff ? offAngleX : onAngleX;
            ApplyLeverRotationInstant();
            UpdateSwitchVisuals();
        }

        private void Update()
        {
            if (leverPivot == null) return;
            float target = _isSwitchedOff ? offAngleX : onAngleX;
            if (Mathf.Abs(_currentAngleX - target) > 0.05f)
            {
                _currentAngleX = Mathf.Lerp(_currentAngleX, target, Time.deltaTime * flipSpeed);
                leverPivot.localRotation = Quaternion.Euler(_currentAngleX, 0f, 0f);
            }
        }

        public string GetPromptText()
        {
            if (_isSwitchedOff) return string.Empty;
            string label = targetZone != null ? targetZone.ZoneName : "Lights";
            return $"[E] Switch Off — {label}";
        }

        public bool CanInteract() => !_isSwitchedOff;

        public void Interact(GameObject interactor)
        {
            if (_isSwitchedOff) return;
            _isSwitchedOff = true;

            ProceduralAudioBank.PlaySwitchOff(transform.position, switchToggleClip);
            UpdateSwitchVisuals();

            if (targetZone != null)
                targetZone.TurnOffWithFlicker();

            GameLoopManager.Instance?.NotifySwitchTurnedOff(this);
        }

        private void ApplyLeverRotationInstant()
        {
            if (leverPivot != null)
                leverPivot.localRotation = Quaternion.Euler(_currentAngleX, 0f, 0f);
        }

        private void UpdateSwitchVisuals()
        {
            if (ledRenderer != null)
            {
                if (_mpb == null) _mpb = new MaterialPropertyBlock();
                ledRenderer.GetPropertyBlock(_mpb);

                // ON: glowing emerald diffuser lens; OFF: 100% unlit smoked dark lens
                Color baseCol = _isSwitchedOff
                    ? new Color(0.05f, 0.08f, 0.06f, 1f)
                    : Color.Lerp(ArtPalette.SignalSafeExit, Color.black, 0.25f);
                Color emitCol = _isSwitchedOff
                    ? Color.black
                    : ArtPalette.SignalSafeExit * 3.0f;

                _mpb.SetColor(BaseColorId, baseCol);
                _mpb.SetColor(ColorId, baseCol);
                _mpb.SetColor(EmissionColorId, emitCol);
                ledRenderer.SetPropertyBlock(_mpb);
            }

            if (localIndicatorLight != null)
            {
                localIndicatorLight.enabled = !_isSwitchedOff;
            }
        }
    }
}

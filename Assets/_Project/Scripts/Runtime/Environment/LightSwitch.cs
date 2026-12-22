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
        [SerializeField] private Renderer pilotLedRenderer;
        [SerializeField] private Light localIndicatorLight;
        [SerializeField] private GameObject guideBeamObject;
        [SerializeField] private bool isStandingMount;
        [SerializeField] private AudioClip switchToggleClip;

        [Header("Lever Animation (Local X Degrees)")]
        [SerializeField] private float onAngleX = 0f;    // Matches spec sheet ON: paddle tilted 30deg down, green curved lens visible!
        [SerializeField] private float offAngleX = -58f; // Matches spec sheet OFF: paddle flipped up, smoked dark lens!
        [SerializeField] private float flipSpeed = 38f;

        private bool _isSwitchedOff;
        private float _currentAngleX;
        private MaterialPropertyBlock _mpb;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        public bool IsSwitchedOff => _isSwitchedOff;
        public bool IsStandingMount => isStandingMount;
        public LightZone TargetZone => targetZone;
        public AudioClip SwitchToggleClip => switchToggleClip;

        public void Configure(LightZone zone, Transform lever, Renderer led, Light indicator, AudioClip customClip = null, Renderer pilotLed = null, GameObject guideBeam = null, bool standingMount = false)
        {
            targetZone = zone;
            leverPivot = lever;
            ledRenderer = led;
            pilotLedRenderer = pilotLed;
            localIndicatorLight = indicator;
            if (guideBeam != null) guideBeamObject = guideBeam;
            isStandingMount = standingMount;
            if (customClip != null) switchToggleClip = customClip;
        }

        public void SetGuideBeam(GameObject beam, bool standingMount = true)
        {
            guideBeamObject = beam;
            isStandingMount = standingMount;
            if (guideBeamObject != null) guideBeamObject.SetActive(!_isSwitchedOff);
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
            // ON: pure #00E676 glowing emerald (zero ACES cyan shift); OFF: 100% unlit dark smoked acrylic lens
            Color baseCol = _isSwitchedOff
                ? new Color(0.08f, 0.09f, 0.09f, 1f)
                : new Color(0.02f, 0.72f, 0.14f, 1f);
            Color emitCol = _isSwitchedOff
                ? Color.black
                : ArtPalette.SwitchLedGreen * 2.1f;

            ApplyLedRenderer(ledRenderer, baseCol, emitCol);
            ApplyLedRenderer(pilotLedRenderer, baseCol, emitCol);

            if (localIndicatorLight != null)
            {
                localIndicatorLight.enabled = !_isSwitchedOff;
            }

            if (guideBeamObject != null)
            {
                guideBeamObject.SetActive(!_isSwitchedOff);
            }
        }

        private void ApplyLedRenderer(Renderer r, Color baseCol, Color emitCol)
        {
            if (r == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            r.GetPropertyBlock(_mpb);
            _mpb.SetColor(BaseColorId, baseCol);
            _mpb.SetColor(ColorId, baseCol);
            _mpb.SetColor(EmissionColorId, emitCol);
            r.SetPropertyBlock(_mpb);
        }
    }
}

using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// One-way wall switch (per GDD R6): once turned off, stays off.
    /// Controls an entire LightZone and reports to GameLoopManager.
    /// </summary>
    public class LightSwitch : MonoBehaviour, IInteractable
    {
        [SerializeField] private LightZone targetZone;
        [SerializeField] private Transform leverPivot;
        [SerializeField] private Renderer ledRenderer;
        [SerializeField] private Light localIndicatorLight;

        private bool _isSwitchedOff;
        private MaterialPropertyBlock _mpb;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public bool IsSwitchedOff => _isSwitchedOff;
        public LightZone TargetZone => targetZone;

        public void Configure(LightZone zone, Transform lever, Renderer led, Light indicator)
        {
            targetZone = zone;
            leverPivot = lever;
            ledRenderer = led;
            localIndicatorLight = indicator;
        }

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            UpdateSwitchVisuals();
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

            ProceduralAudioBank.PlaySwitchOff(transform.position);
            UpdateSwitchVisuals();

            if (targetZone != null)
                targetZone.TurnOffWithFlicker();

            GameLoopManager.Instance?.NotifySwitchTurnedOff(this);
        }

        private void UpdateSwitchVisuals()
        {
            if (leverPivot != null)
            {
                leverPivot.localRotation = Quaternion.Euler(_isSwitchedOff ? 32f : -32f, 0f, 0f);
            }

            if (ledRenderer != null)
            {
                if (_mpb == null) _mpb = new MaterialPropertyBlock();
                ledRenderer.GetPropertyBlock(_mpb);
                Color col = _isSwitchedOff ? ArtPalette.SwitchOffDark : ArtPalette.SignalSafeExit;
                Color emit = _isSwitchedOff ? ArtPalette.AmbientDarkGround : ArtPalette.SignalSafeExit * 2.2f;
                _mpb.SetColor(BaseColorId, col);
                _mpb.SetColor(EmissionColorId, emit);
                ledRenderer.SetPropertyBlock(_mpb);
            }

            if (localIndicatorLight != null)
            {
                localIndicatorLight.enabled = !_isSwitchedOff;
            }
        }
    }
}

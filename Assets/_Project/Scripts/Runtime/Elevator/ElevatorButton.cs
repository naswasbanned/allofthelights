using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Cabin close button inside the elevator. Requires all floor lights to be turned off (GDD R5).
    /// </summary>
    public class ElevatorButton : MonoBehaviour, IInteractable
    {
        [SerializeField] private ElevatorController elevator;
        [SerializeField] private Renderer buttonRenderer;

        private bool _unlocked;
        private MaterialPropertyBlock _mpb;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public void Configure(ElevatorController elev, Renderer btnRenderer)
        {
            elevator = elev;
            buttonRenderer = btnRenderer;
        }

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            UpdateVisuals();
        }

        public void SetUnlocked(bool unlocked)
        {
            _unlocked = unlocked;
            UpdateVisuals();
        }

        public string GetPromptText()
        {
            if (elevator != null && elevator.IsClosing) return "Closing doors...";
            if (!_unlocked)
            {
                int rem = GameLoopManager.Instance != null ? GameLoopManager.Instance.RemainingSwitches : 1;
                return $"Turn off all lights first ({rem} left)";
            }
            return "[E] Close Elevator & Escape";
        }

        public bool CanInteract() => elevator == null || !elevator.IsClosing;

        public void Interact(GameObject interactor)
        {
            elevator?.TryTriggerEscape(interactor);
        }

        private void UpdateVisuals()
        {
            if (buttonRenderer == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            buttonRenderer.GetPropertyBlock(_mpb);
            Color baseCol = _unlocked ? new Color(0.25f, 1f, 0.55f) : new Color(0.75f, 0.16f, 0.14f);
            Color emitCol = _unlocked ? new Color(0.3f, 2.5f, 0.85f) : new Color(0.9f, 0.12f, 0.1f);
            _mpb.SetColor(BaseColorId, baseCol);
            _mpb.SetColor(EmissionColorId, emitCol);
            buttonRenderer.SetPropertyBlock(_mpb);
        }
    }
}

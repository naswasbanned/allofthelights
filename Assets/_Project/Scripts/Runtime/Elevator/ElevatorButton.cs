using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Cabin button inside the elevator. Unlocks immediately on Hotel Lobby, and after all switches
    /// are turned off on shift floors (Floor 1, Floor 2, etc.).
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
            var glm = GameLoopManager.Instance;
            if (elevator != null && elevator.IsTransitioning)
                return glm != null && glm.HasNextFloor ? "Going up..." : "Closing doors...";

            if (!_unlocked)
            {
                int rem = glm != null ? glm.RemainingSwitches : 1;
                return $"Turn off all lights first ({rem} left)";
            }

            if (glm != null && glm.HasNextFloor)
            {
                return $"[E] Ride Up to {glm.NextFloorTitle} ▲";
            }

            return "[E] Close Elevator & Finish Shift";
        }

        public bool CanInteract() => elevator == null || !elevator.IsTransitioning;

        public void Interact(GameObject interactor)
        {
            elevator?.TryTriggerEscape(interactor);
        }

        private void UpdateVisuals()
        {
            if (buttonRenderer == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            buttonRenderer.GetPropertyBlock(_mpb);
            Color baseCol = _unlocked ? ArtPalette.SignalSafeExit : ArtPalette.SignalDanger;
            Color emitCol = _unlocked ? ArtPalette.SignalSafeExit * 2.4f : ArtPalette.SignalDanger * 1.4f;
            _mpb.SetColor(BaseColorId, baseCol);
            _mpb.SetColor(EmissionColorId, emitCol);
            buttonRenderer.SetPropertyBlock(_mpb);
        }
    }
}

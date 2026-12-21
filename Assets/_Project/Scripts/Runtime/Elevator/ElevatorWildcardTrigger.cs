using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Single large clickable trigger covering the entire elevator floor-button grid once
    /// the story switches all buttons to "?" (starting after Lobby? brick wall reveal).
    /// Lets players slam anywhere on the "?" panel to close doors quickly during fast-fog escapes.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class ElevatorWildcardTrigger : MonoBehaviour, IInteractable
    {
        [SerializeField] private ElevatorController elevator;
        [SerializeField] private ModularElevatorPanel panel;

        public void Configure(ElevatorController elev, ModularElevatorPanel copPanel)
        {
            elevator = elev;
            panel = copPanel;
        }

        public string GetPromptText()
        {
            if (elevator == null) return string.Empty;
            if (elevator.IsTransitioning) return "Elevator in motion...";
            if (elevator.IsJammed) return "[ERR] Elevator Jammed";
            if (!elevator.IsEscapeUnlocked)
            {
                int rem = GameLoopManager.Instance != null ? GameLoopManager.Instance.RemainingSwitches : 1;
                return $"[?] Turn off all lights first ({rem} left)";
            }
            return "[LMB / E] ? — Close Doors";
        }

        public bool CanInteract()
        {
            return elevator != null && !elevator.IsTransitioning;
        }

        public void Interact(GameObject interactor)
        {
            if (!CanInteract()) return;
            panel?.AnimateWildcardPressAll();
            elevator?.HandleWildcardPanelClicked(interactor);
        }
    }
}

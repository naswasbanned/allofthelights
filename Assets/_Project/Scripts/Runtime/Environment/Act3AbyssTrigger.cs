using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Placed on the Next-Floor Exit Door at the top landing of Floor 13's ascending Exit Stairs.
    /// Player finishes climbing the remaining steps after the abyss cutscene and enters/interacts
    /// with this Exit Door to proceed out of Act 3 into the next floor (Act 4).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Act3AbyssTrigger : MonoBehaviour, IInteractable
    {
        private bool _triggered;

        public string GetPromptText() => _triggered ? string.Empty : "[E] Open Exit Door — Next Floor";
        public bool CanInteract() => !_triggered;

        public void Interact(GameObject interactor)
        {
            CompleteAct3();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_triggered) return;
            if (!other.CompareTag("Player")) return;
            CompleteAct3();
        }

        private void CompleteAct3()
        {
            if (_triggered) return;
            _triggered = true;
            ProceduralAudioBank.PlayDoor(transform.position, opening: true);
            ProceduralAudioBank.PlayElevatorDing(transform.position);
            GameLoopManager.Instance?.ProceedToNextFloorOnFoot();
        }
    }
}

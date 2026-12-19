using UnityEngine;

namespace AllOfTheLights
{
    public class LockedDoorInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string lockedPrompt = "Exit Stairs — Locked";

        public void Configure(string prompt) => lockedPrompt = prompt;

        public string GetPromptText() => lockedPrompt;
        public bool CanInteract() => true;

        public void Interact(GameObject interactor)
        {
            ProceduralAudioBank.PlayLockedRattle(transform.position);
        }
    }
}

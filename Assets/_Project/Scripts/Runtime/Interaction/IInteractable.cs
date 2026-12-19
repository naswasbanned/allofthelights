using UnityEngine;

namespace AllOfTheLights
{
    public interface IInteractable
    {
        string GetPromptText();
        bool CanInteract();
        void Interact(GameObject interactor);
    }
}

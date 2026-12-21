using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Placed at the upper landing of Floor 13's Emergency Exit Stairs (Idea #3 Climax).
    /// Stepping onto the top landing completes Act 3 and teases Act 4 ("The Reveal").
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Act3AbyssTrigger : MonoBehaviour
    {
        private bool _triggered;

        private void OnTriggerEnter(Collider other)
        {
            if (_triggered) return;
            if (!other.CompareTag("Player")) return;
            _triggered = true;
            ProceduralAudioBank.PlayElevatorDing(transform.position);
            GameLoopManager.Instance?.TriggerAct3Complete();
        }
    }
}

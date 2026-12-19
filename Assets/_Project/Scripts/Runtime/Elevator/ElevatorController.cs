using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Controls the Elevator cabin safe zone, sliding doors, through-wall highlight (enabled after last switch),
    /// and escape completion sequence when the player presses the cabin close button.
    /// </summary>
    public class ElevatorController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform leftDoor;
        [SerializeField] private Transform rightDoor;
        [SerializeField] private BoxCollider safeZoneTrigger;
        [SerializeField] private ElevatorButton cabinButton;
        [SerializeField] private List<Renderer> throughWallHighlightRenderers = new List<Renderer>();
        [SerializeField] private Light cabinLight;
        [SerializeField] private FloorConfigSO config;

        [Header("Door Positions (Local)")]
        [SerializeField] private Vector3 leftDoorOpenPos;
        [SerializeField] private Vector3 leftDoorClosedPos;
        [SerializeField] private Vector3 rightDoorOpenPos;
        [SerializeField] private Vector3 rightDoorClosedPos;

        private bool _escapeUnlocked;
        private bool _isClosing;

        public bool IsEscapeUnlocked => _escapeUnlocked;
        public bool IsClosing => _isClosing;

        public void Configure(
            Transform left,
            Transform right,
            Vector3 leftOpen,
            Vector3 leftClosed,
            Vector3 rightOpen,
            Vector3 rightClosed,
            BoxCollider safeZone,
            ElevatorButton button,
            List<Renderer> highlightRenderers,
            Light lightCabin,
            FloorConfigSO floorConfig)
        {
            leftDoor = left;
            rightDoor = right;
            leftDoorOpenPos = leftOpen;
            leftDoorClosedPos = leftClosed;
            rightDoorOpenPos = rightOpen;
            rightDoorClosedPos = rightClosed;
            safeZoneTrigger = safeZone;
            cabinButton = button;
            throughWallHighlightRenderers = highlightRenderers ?? new List<Renderer>();
            cabinLight = lightCabin;
            config = floorConfig;
        }

        public void SetConfig(FloorConfigSO floorConfig) => config = floorConfig;

        private void Awake()
        {
            if (leftDoor != null) leftDoor.localPosition = leftDoorOpenPos;
            if (rightDoor != null) rightDoor.localPosition = rightDoorOpenPos;

            // Through-wall highlight starts OFF and activates after the last switch (GDD R6)
            SetThroughWallHighlight(false);
            if (cabinButton != null) cabinButton.SetUnlocked(false);
        }

        public void UnlockEscape()
        {
            _escapeUnlocked = true;
            SetThroughWallHighlight(true);
            if (cabinButton != null) cabinButton.SetUnlocked(true);
            ProceduralAudioBank.PlayElevatorDing(transform.position);
        }

        public void SetThroughWallHighlight(bool visible)
        {
            for (int i = 0; i < throughWallHighlightRenderers.Count; i++)
            {
                if (throughWallHighlightRenderers[i] != null)
                    throughWallHighlightRenderers[i].enabled = visible;
            }
        }

        public Bounds GetSafeZoneWorldBounds()
        {
            if (safeZoneTrigger != null)
                return safeZoneTrigger.bounds;
            return new Bounds(transform.position, new Vector3(2.8f, 3f, 2.8f));
        }

        public bool IsInsideSafeZone(Vector3 worldPos)
        {
            if (safeZoneTrigger == null) return false;
            return safeZoneTrigger.bounds.Contains(worldPos);
        }

        public void TryTriggerEscape(GameObject interactor)
        {
            if (_isClosing) return;

            if (!_escapeUnlocked)
            {
                ProceduralAudioBank.PlayElevatorLocked(cabinButton != null ? cabinButton.transform.position : transform.position);
                return;
            }

            StartCoroutine(CloseAndEscapeRoutine());
        }

        private IEnumerator CloseAndEscapeRoutine()
        {
            _isClosing = true;
            SetThroughWallHighlight(false);
            ProceduralAudioBank.PlayElevatorDing(transform.position);
            ProceduralAudioBank.PlayElevatorDoors(transform.position);

            float duration = config != null ? config.elevatorDoorCloseDuration : 1.4f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / Mathf.Max(0.05f, duration));
                if (leftDoor != null) leftDoor.localPosition = Vector3.Lerp(leftDoorOpenPos, leftDoorClosedPos, t);
                if (rightDoor != null) rightDoor.localPosition = Vector3.Lerp(rightDoorOpenPos, rightDoorClosedPos, t);
                yield return null;
            }

            if (leftDoor != null) leftDoor.localPosition = leftDoorClosedPos;
            if (rightDoor != null) rightDoor.localPosition = rightDoorClosedPos;

            GameLoopManager.Instance?.TriggerFloorEscaped();
        }
    }
}

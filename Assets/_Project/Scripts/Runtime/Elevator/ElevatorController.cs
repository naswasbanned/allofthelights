using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Persistent Elevator sanctuary cabin. Supports both:
    /// - Multi-floor ride sequence (doors close -> rumble + micro-shake + blinking floor indicator -> swap floor prefab -> doors open)
    /// - Final floor completion (doors close -> PROTOTYPE COMPLETE overlay)
    /// </summary>
    public class ElevatorController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform leftDoor;
        [SerializeField] private Transform rightDoor;
        [SerializeField] private BoxCollider safeZoneTrigger;
        [SerializeField] private ElevatorButton cabinButton;
        [SerializeField] private List<Renderer> throughWallHighlightRenderers = new List<Renderer>();
        [SerializeField] private List<ElevatorIndicatorDisplay> floorIndicators = new List<ElevatorIndicatorDisplay>();
        [SerializeField] private Light cabinLight;
        [SerializeField] private FloorConfigSO config;

        [Header("Door Positions (Local)")]
        [SerializeField] private Vector3 leftDoorOpenPos;
        [SerializeField] private Vector3 leftDoorClosedPos;
        [SerializeField] private Vector3 rightDoorOpenPos;
        [SerializeField] private Vector3 rightDoorClosedPos;

        [Header("Ride Feel")]
        [SerializeField] private float rideTravelDuration = 2.6f;

        private bool _escapeUnlocked;
        private bool _isTransitioning;
        private AudioSource _rideAudioSource;

        public bool IsEscapeUnlocked => _escapeUnlocked;
        public bool IsClosing => _isTransitioning;
        public bool IsTransitioning => _isTransitioning;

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
            List<ElevatorIndicatorDisplay> indicators,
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
            floorIndicators = indicators ?? new List<ElevatorIndicatorDisplay>();
            cabinLight = lightCabin;
            config = floorConfig;
        }

        public void SetConfig(FloorConfigSO floorConfig) => config = floorConfig;

        private void Awake()
        {
            _rideAudioSource = gameObject.AddComponent<AudioSource>();
            _rideAudioSource.clip = ProceduralAudioBank.ElevatorRideLoopClip;
            _rideAudioSource.loop = true;
            _rideAudioSource.spatialBlend = 0f;
            _rideAudioSource.volume = 0f;
            _rideAudioSource.playOnAwake = false;

            SetDoorsOpenInstant();
            SetThroughWallHighlight(false);
            if (cabinButton != null) cabinButton.SetUnlocked(false);
        }

        public void SetDoorsOpenInstant()
        {
            if (leftDoor != null) leftDoor.localPosition = leftDoorOpenPos;
            if (rightDoor != null) rightDoor.localPosition = rightDoorOpenPos;
        }

        public void SetDoorsClosedInstant()
        {
            if (leftDoor != null) leftDoor.localPosition = leftDoorClosedPos;
            if (rightDoor != null) rightDoor.localPosition = rightDoorClosedPos;
        }

        public void SetFloorDisplay(string code, Color? accent = null)
        {
            for (int i = 0; i < floorIndicators.Count; i++)
            {
                if (floorIndicators[i] != null)
                    floorIndicators[i].SetFloorCode(code, accent);
            }
        }

        public void PrepareForFloor(string floorCode, bool unlockedAtStart)
        {
            _isTransitioning = false;
            _escapeUnlocked = unlockedAtStart;
            SetThroughWallHighlight(false);
            if (cabinButton != null) cabinButton.SetUnlocked(unlockedAtStart);
            SetFloorDisplay(floorCode, unlockedAtStart ? ArtPalette.LightElevatorCabin : ArtPalette.UiTextMuted);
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
            if (_isTransitioning) return;

            var glm = GameLoopManager.Instance;
            if (!_escapeUnlocked)
            {
                ProceduralAudioBank.PlayElevatorLocked(cabinButton != null ? cabinButton.transform.position : transform.position);
                glm?.NotifyElevatorLockedPressed();
                return;
            }

            if (glm != null && glm.HasNextFloor)
            {
                StartCoroutine(RideToNextFloorRoutine(glm));
            }
            else
            {
                StartCoroutine(CloseAndCompleteRoutine(glm));
            }
        }

        private IEnumerator RideToNextFloorRoutine(GameLoopManager glm)
        {
            _isTransitioning = true;
            SetThroughWallHighlight(false);
            string nextCode = glm.NextFloorDisplayCode;

            glm.NotifyElevatorRideStarted();
            ProceduralAudioBank.PlayElevatorDing(transform.position);
            ProceduralAudioBank.PlayElevatorDoors(transform.position);

            yield return AnimateDoors(open: false, config != null ? config.elevatorDoorCloseDuration : 1.3f);

            // Start elevator ride hum & subtle cabin vibration while doors are sealed shut
            for (int i = 0; i < floorIndicators.Count; i++)
                floorIndicators[i]?.SetMoving(true, goingUp: true, targetCode: nextCode);

            if (_rideAudioSource != null)
            {
                _rideAudioSource.volume = 0.52f;
                _rideAudioSource.Play();
            }

            var player = glm.Player;
            float elapsed = 0f;
            bool swapped = false;

            while (elapsed < rideTravelDuration)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / Mathf.Max(0.2f, rideTravelDuration));
                float shake = Mathf.Sin(u * Mathf.PI) * 0.016f;
                player?.SetRideShake(shake);

                // Seamlessly swap the exterior floor prefab right at the midpoint while doors are shut!
                if (!swapped && u >= 0.45f)
                {
                    swapped = true;
                    glm.LoadNextFloorMidRide();
                }

                // Update digital indicator midway to preview arriving floor
                if (u >= 0.72f)
                {
                    for (int i = 0; i < floorIndicators.Count; i++)
                        floorIndicators[i]?.SetFloorCode(nextCode, ArtPalette.SignalSafeExit);
                }

                yield return null;
            }

            player?.SetRideShake(0f);
            if (_rideAudioSource != null)
            {
                _rideAudioSource.volume = 0f;
                _rideAudioSource.Stop();
            }

            // Ding + open doors onto the brand new floor!
            ProceduralAudioBank.PlayElevatorDing(transform.position);
            ProceduralAudioBank.PlayElevatorDoors(transform.position);
            yield return AnimateDoors(open: true, 1.15f);

            _isTransitioning = false;
            glm.NotifyFloorDoorsOpened();
        }

        private IEnumerator CloseAndCompleteRoutine(GameLoopManager glm)
        {
            _isTransitioning = true;
            SetThroughWallHighlight(false);
            ProceduralAudioBank.PlayElevatorDing(transform.position);
            ProceduralAudioBank.PlayElevatorDoors(transform.position);

            yield return AnimateDoors(open: false, config != null ? config.elevatorDoorCloseDuration : 1.4f);

            glm?.TriggerFloorEscaped();
        }

        private IEnumerator AnimateDoors(bool open, float duration)
        {
            Vector3 lFrom = leftDoor != null ? leftDoor.localPosition : Vector3.zero;
            Vector3 rFrom = rightDoor != null ? rightDoor.localPosition : Vector3.zero;
            Vector3 lTo = open ? leftDoorOpenPos : leftDoorClosedPos;
            Vector3 rTo = open ? rightDoorOpenPos : rightDoorClosedPos;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / Mathf.Max(0.05f, duration));
                if (leftDoor != null) leftDoor.localPosition = Vector3.Lerp(lFrom, lTo, t);
                if (rightDoor != null) rightDoor.localPosition = Vector3.Lerp(rFrom, rTo, t);
                yield return null;
            }

            if (leftDoor != null) leftDoor.localPosition = lTo;
            if (rightDoor != null) rightDoor.localPosition = rTo;
        }
    }
}

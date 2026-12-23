using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Bi-directional office/hotel door: always swings away from whichever side the player opens it from.
    /// When closed, temporarily delays flood-fill fog propagation (GDD R1).
    /// </summary>
    public class DoorController : MonoBehaviour, IInteractable
    {
        [SerializeField] private Transform hingePivot;
        [SerializeField] private float openAngle = 92f;
        [SerializeField] private float openSpeed = 16f;
        [SerializeField] private bool startsOpen = false;
        [SerializeField] private bool biDirectional = true;
        [SerializeField] private Vector3 doorwayCenterOffset = new Vector3(0f, 1.1f, 0f);
        [SerializeField] private Vector3 doorwaySize = new Vector3(1.35f, 2.2f, 0.65f);

        private bool _isOpen;
        private bool _isLocked;
        private string _lockedPrompt = "Locked";
        private float _targetOpenAngle;
        private float _currentAngle;
        private float _lastSeepAudioTime = -10f;

        public static event System.Action OnAnyDoorInteracted;

        public bool IsOpen => _isOpen;
        public bool IsLocked => _isLocked;
        public float TargetAngle => _isOpen ? _targetOpenAngle : 0f;
        public float CurrentAngle => _currentAngle;

        public void SetLocked(bool locked, string prompt = "Locked")
        {
            _isLocked = locked;
            _lockedPrompt = string.IsNullOrEmpty(prompt) ? "Locked" : prompt;
        }

        public void ForceCloseAndLock(bool playAudio = true, string prompt = "Locked")
        {
            bool wasOpen = _isOpen;
            _isOpen = false;
            _isLocked = true;
            _lockedPrompt = string.IsNullOrEmpty(prompt) ? "Locked" : prompt;
            if (playAudio && wasOpen)
                ProceduralAudioBank.PlayDoor(transform.position, false);
        }

        public void Configure(Transform hinge, float angle, bool startOpen, Vector3 centerOffset, Vector3 size)
        {
            hingePivot = hinge;
            openAngle = Mathf.Abs(angle);
            startsOpen = startOpen;
            biDirectional = true;
            doorwayCenterOffset = centerOffset;
            doorwaySize = size;
        }

        private void Awake()
        {
            _isOpen = startsOpen;
            _targetOpenAngle = Mathf.Abs(openAngle);
            _currentAngle = _isOpen ? _targetOpenAngle : 0f;
            if (hingePivot != null)
                hingePivot.localRotation = Quaternion.Euler(0f, _currentAngle, 0f);
        }

        private void Update()
        {
            if (hingePivot == null) return;
            float target = _isOpen ? _targetOpenAngle : 0f;
            if (Mathf.Approximately(_currentAngle, target)) return;

            if (Mathf.Abs(_currentAngle - target) <= 0.08f)
            {
                _currentAngle = target;
            }
            else
            {
                _currentAngle = Mathf.Lerp(_currentAngle, target, Time.deltaTime * openSpeed);
            }
            hingePivot.localRotation = Quaternion.Euler(0f, _currentAngle, 0f);
        }

        public string GetPromptText()
        {
            if (_isLocked) return _lockedPrompt;
            return _isOpen ? "[E] Close Door" : "[E] Open Door";
        }
        public bool CanInteract() => true;

        public void Interact(GameObject interactor)
        {
            if (_isLocked)
            {
                ProceduralAudioBank.PlayLockedRattle(transform.position);
                return;
            }
            if (!_isOpen)
            {
                float mag = Mathf.Abs(openAngle);
                if (biDirectional && interactor != null)
                {
                    // With hinge on local -X and leaf extending +X:
                    // +Y rotation swings leaf toward -Z (-forward); -Y rotation swings leaf toward +Z (+forward).
                    // Always swing AWAY from the interactor!
                    Vector3 toPlayer = interactor.transform.position - transform.position;
                    float side = Vector3.Dot(toPlayer, transform.forward);
                    _targetOpenAngle = side >= 0f ? mag : -mag;
                }
                else
                {
                    _targetOpenAngle = openAngle;
                }
                _isOpen = true;
            }
            else
            {
                _isOpen = false;
            }

            ProceduralAudioBank.PlayDoor(transform.position, _isOpen);
            OnAnyDoorInteracted?.Invoke();
        }

        public Bounds GetDoorwayWorldBounds()
        {
            Vector3 center = transform.TransformPoint(doorwayCenterOffset);
            Vector3 worldSize = new Vector3(
                Mathf.Abs(transform.right.x) * doorwaySize.x + Mathf.Abs(transform.forward.x) * doorwaySize.z,
                doorwaySize.y,
                Mathf.Abs(transform.right.z) * doorwaySize.x + Mathf.Abs(transform.forward.z) * doorwaySize.z
            );
            return new Bounds(center, worldSize);
        }

        public void NotifyFogPressing()
        {
            if (Time.time - _lastSeepAudioTime > 1.2f)
            {
                _lastSeepAudioTime = Time.time;
                ProceduralAudioBank.PlayDoorSeep(transform.TransformPoint(doorwayCenterOffset));
                GameLoopManager.Instance?.NotifyDoorHeldFog();
            }
        }
    }
}

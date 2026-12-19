using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Openable/closable office door. When closed, temporarily delays flood-fill fog propagation (GDD R1).
    /// </summary>
    public class DoorController : MonoBehaviour, IInteractable
    {
        [SerializeField] private Transform hingePivot;
        [SerializeField] private float openAngle = 92f;
        [SerializeField] private float openSpeed = 7.5f;
        [SerializeField] private bool startsOpen = false;
        [SerializeField] private Vector3 doorwayCenterOffset = new Vector3(0f, 1.1f, 0f);
        [SerializeField] private Vector3 doorwaySize = new Vector3(1.35f, 2.2f, 0.65f);

        private bool _isOpen;
        private float _currentAngle;
        private float _lastSeepAudioTime = -10f;

        public bool IsOpen => _isOpen;

        public void Configure(Transform hinge, float angle, bool startOpen, Vector3 centerOffset, Vector3 size)
        {
            hingePivot = hinge;
            openAngle = angle;
            startsOpen = startOpen;
            doorwayCenterOffset = centerOffset;
            doorwaySize = size;
        }

        private void Awake()
        {
            _isOpen = startsOpen;
            _currentAngle = _isOpen ? openAngle : 0f;
            if (hingePivot != null)
                hingePivot.localRotation = Quaternion.Euler(0f, _currentAngle, 0f);
        }

        private void Update()
        {
            if (hingePivot == null) return;
            float target = _isOpen ? openAngle : 0f;
            if (Mathf.Abs(_currentAngle - target) > 0.05f)
            {
                _currentAngle = Mathf.Lerp(_currentAngle, target, Time.deltaTime * openSpeed);
                hingePivot.localRotation = Quaternion.Euler(0f, _currentAngle, 0f);
            }
        }

        public string GetPromptText() => _isOpen ? "[E] Close Door" : "[E] Open Door";
        public bool CanInteract() => true;

        public void Interact(GameObject interactor)
        {
            _isOpen = !_isOpen;
            ProceduralAudioBank.PlayDoor(transform.position, _isOpen);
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

using System.Collections;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Floor 13 Climax Setpiece (UPD-008 / Idea #3):
    /// Emergency Exit Stairs door begins locked like every earlier floor. When the last light
    /// goes out and fast fog closes in, the elevator jams shut and THIS door unlocks for a
    /// dramatic kick-open interaction revealing the impossible downward abyss + stairs UP into Act 4.
    /// </summary>
    public class ExitStairsKickOpen : MonoBehaviour, IInteractable
    {
        [SerializeField] private Transform doorHingePivot;
        [SerializeField] private Collider blockingDoorCollider;
        [SerializeField] private Renderer signPlateRenderer;
        [SerializeField] private Renderer highlightShellRenderer;
        [SerializeField] private Light climaxBeaconLight;
        [SerializeField] private Material unlockedSignMaterial;
        [SerializeField] private float kickOpenAngleY = -108f;

        private bool _unlocked;
        private bool _kickedOpen;
        private float _currentAngleY;

        public bool IsUnlocked => _unlocked;
        public bool IsKickedOpen => _kickedOpen;

        public void Configure(
            Transform hinge,
            Collider doorCol,
            Renderer signPlate,
            Renderer highlightShell,
            Light beacon,
            Material unlockedSignMat,
            float openAngleY = -108f)
        {
            doorHingePivot = hinge;
            blockingDoorCollider = doorCol;
            signPlateRenderer = signPlate;
            highlightShellRenderer = highlightShell;
            climaxBeaconLight = beacon;
            unlockedSignMaterial = unlockedSignMat;
            kickOpenAngleY = openAngleY;
        }

        private void Awake()
        {
            if (highlightShellRenderer != null) highlightShellRenderer.enabled = false;
            if (climaxBeaconLight != null) climaxBeaconLight.enabled = false;
        }

        public void UnlockForClimax()
        {
            if (_unlocked) return;
            _unlocked = true;

            if (signPlateRenderer != null && unlockedSignMaterial != null)
                signPlateRenderer.sharedMaterial = unlockedSignMaterial;
            if (highlightShellRenderer != null)
                highlightShellRenderer.enabled = true;
            if (climaxBeaconLight != null)
                climaxBeaconLight.enabled = true;

            ProceduralAudioBank.PlayLockedRattle(transform.position);
        }

        public string GetPromptText()
        {
            if (_kickedOpen) return string.Empty;
            return _unlocked ? "[E] Break Open Exit Stairs" : "Exit Stairs — Locked";
        }

        public bool CanInteract() => !_kickedOpen;

        public void Interact(GameObject interactor)
        {
            if (_kickedOpen) return;

            if (!_unlocked)
            {
                ProceduralAudioBank.PlayLockedRattle(transform.position);
                return;
            }

            _kickedOpen = true;
            if (blockingDoorCollider != null) blockingDoorCollider.enabled = false;
            if (highlightShellRenderer != null) highlightShellRenderer.enabled = false;

            ProceduralAudioBank.PlayLockedRattle(transform.position);
            ProceduralAudioBank.PlayDoor(transform.position, opening: true);
            ProceduralAudioBank.PlayPowerDown(transform.position, 0.55f);

            StartCoroutine(KickOpenRoutine());
        }

        private IEnumerator KickOpenRoutine()
        {
            var player = GameLoopManager.Instance?.Player;
            float dur = 0.24f;
            float elapsed = 0f;
            float startY = _currentAngleY;

            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / dur);
                // Punchy ease-out slam
                float eased = 1f - Mathf.Pow(1f - u, 3f);
                _currentAngleY = Mathf.Lerp(startY, kickOpenAngleY, eased);
                if (doorHingePivot != null)
                    doorHingePivot.localRotation = Quaternion.Euler(0f, _currentAngleY, 0f);
                if (player != null)
                    player.SetRideShake(Mathf.Sin(u * Mathf.PI) * 0.045f);
                yield return null;
            }

            if (doorHingePivot != null)
                doorHingePivot.localRotation = Quaternion.Euler(0f, kickOpenAngleY, 0f);
            if (player != null)
                player.SetRideShake(0f);
        }
    }
}

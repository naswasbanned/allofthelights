using System.Collections;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Floor 13 Climax Setpiece (UPD-008 / Idea #3):
    /// Dramatic 2-kick Emergency Exit Stairs door:
    /// - Locked during patrol like every earlier floor.
    /// - Unlocks once the last switch goes out & the elevator jams shut.
    /// - Kick #1 FAILS with heavy shudder, door rattle, and violent camera bounce-back recoil.
    /// - Kick #2 BREAKS THROUGH, violently slamming the door open INTO the stairwell chamber
    ///   and arming the first-person endless atrium abyss cutscene.
    /// </summary>
    public class ExitStairsKickOpen : MonoBehaviour, IInteractable
    {
        [SerializeField] private Transform doorHingePivot;
        [SerializeField] private Collider blockingDoorCollider;
        [SerializeField] private Renderer signPlateRenderer;
        [SerializeField] private Renderer highlightShellRenderer;
        [SerializeField] private Light climaxBeaconLight;
        [SerializeField] private Material unlockedSignMaterial;
        [SerializeField] private AbyssCutsceneTrigger abyssCutsceneTrigger;
        [SerializeField] private float kickOpenAngleY = 112f; // +Y rotates -Z leaf toward -X (INWARD into stairwell!)

        private bool _unlocked;
        private bool _kickedOpen;
        private bool _isKicking;
        private int _kicksRemaining = 2;
        private float _currentAngleY;

        public bool IsUnlocked => _unlocked;
        public bool IsKickedOpen => _kickedOpen;
        public bool IsKicking => _isKicking;
        public int KicksRemaining => _kicksRemaining;
        public float CurrentAngleY => _currentAngleY;

        public void Configure(
            Transform hinge,
            Collider doorCol,
            Renderer signPlate,
            Renderer highlightShell,
            Light beacon,
            Material unlockedSignMat,
            float openAngleY = 112f,
            AbyssCutsceneTrigger cutsceneTrigger = null)
        {
            doorHingePivot = hinge;
            blockingDoorCollider = doorCol;
            signPlateRenderer = signPlate;
            highlightShellRenderer = highlightShell;
            climaxBeaconLight = beacon;
            unlockedSignMaterial = unlockedSignMat;
            kickOpenAngleY = openAngleY;
            abyssCutsceneTrigger = cutsceneTrigger;
        }

        private void Awake()
        {
            if (highlightShellRenderer != null) highlightShellRenderer.enabled = false;
            if (climaxBeaconLight != null) climaxBeaconLight.enabled = false;
            if (abyssCutsceneTrigger != null) abyssCutsceneTrigger.SetArmed(false);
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
            if (_kickedOpen || _isKicking) return string.Empty;
            if (!_unlocked) return "Exit Stairs — Locked";
            return _kicksRemaining >= 2 ? "[E] Kick Open Exit Stairs" : "[E] Kick Again — HARDER!";
        }

        public bool CanInteract() => !_kickedOpen && !_isKicking;

        public void Interact(GameObject interactor)
        {
            if (_kickedOpen || _isKicking) return;

            if (!_unlocked)
            {
                ProceduralAudioBank.PlayLockedRattle(transform.position);
                return;
            }

            if (_kicksRemaining >= 2)
            {
                _kicksRemaining = 1;
                StartCoroutine(KickFailRoutine());
            }
            else
            {
                _kicksRemaining = 0;
                _kickedOpen = true;
                StartCoroutine(KickBreakthroughRoutine());
            }
        }

        private IEnumerator KickFailRoutine()
        {
            _isKicking = true;
            var player = GameLoopManager.Instance?.Player;
            player?.PlayDoorKickMotion(isBreakthrough: false);

            // Sync steel slam with the forward apex of the boot lunge
            yield return new WaitForSeconds(0.12f);

            ProceduralAudioBank.PlayLockedRattle(transform.position);
            ProceduralAudioBank.PlayDoor(transform.position, opening: false);

            // Heavy rattle & tiny inward give before snapping hard back shut against the jammed latch
            float sign = Mathf.Sign(kickOpenAngleY == 0f ? 1f : kickOpenAngleY);
            float[] keys = { 0f, sign * 11f, sign * 1.5f, sign * 5f, 0f, sign * 1.8f, 0f };
            float[] durs = { 0.055f, 0.065f, 0.055f, 0.055f, 0.045f, 0.045f };

            for (int k = 0; k < durs.Length; k++)
            {
                float a = keys[k];
                float b = keys[k + 1];
                float t = 0f;
                while (t < durs[k])
                {
                    t += Time.deltaTime;
                    _currentAngleY = Mathf.Lerp(a, b, Mathf.Clamp01(t / durs[k]));
                    if (doorHingePivot != null)
                        doorHingePivot.localRotation = Quaternion.Euler(0f, _currentAngleY, 0f);
                    yield return null;
                }
            }

            _currentAngleY = 0f;
            if (doorHingePivot != null)
                doorHingePivot.localRotation = Quaternion.identity;
            _isKicking = false;
        }

        private IEnumerator KickBreakthroughRoutine()
        {
            _isKicking = true;
            var player = GameLoopManager.Instance?.Player;
            player?.PlayDoorKickMotion(isBreakthrough: true);

            // Wait for explosive impact frame
            yield return new WaitForSeconds(0.14f);

            if (blockingDoorCollider != null) blockingDoorCollider.enabled = false;
            if (highlightShellRenderer != null) highlightShellRenderer.enabled = false;

            ProceduralAudioBank.PlayLockedRattle(transform.position);
            ProceduralAudioBank.PlayDoor(transform.position, opening: true);
            ProceduralAudioBank.PlayElevatorPanelExpand(transform.position);
            ProceduralAudioBank.PlayPowerDown(transform.position, 0.72f);

            // Violent slam open inward with slight steel overshoot bounce
            float overshootY = kickOpenAngleY + Mathf.Sign(kickOpenAngleY) * 6f;
            float dur = 0.20f;
            float elapsed = 0f;
            float startY = _currentAngleY;

            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / dur);
                float eased = 1f - Mathf.Pow(1f - u, 3f);
                _currentAngleY = Mathf.Lerp(startY, overshootY, eased);
                if (doorHingePivot != null)
                    doorHingePivot.localRotation = Quaternion.Euler(0f, _currentAngleY, 0f);
                yield return null;
            }

            float settleDur = 0.14f;
            elapsed = 0f;
            while (elapsed < settleDur)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / settleDur);
                _currentAngleY = Mathf.Lerp(overshootY, kickOpenAngleY, u * u * (3f - 2f * u));
                if (doorHingePivot != null)
                    doorHingePivot.localRotation = Quaternion.Euler(0f, _currentAngleY, 0f);
                yield return null;
            }

            _currentAngleY = kickOpenAngleY;
            if (doorHingePivot != null)
                doorHingePivot.localRotation = Quaternion.Euler(0f, kickOpenAngleY, 0f);

            if (abyssCutsceneTrigger != null)
                abyssCutsceneTrigger.SetArmed(true);

            _isKicking = false;
        }
    }
}

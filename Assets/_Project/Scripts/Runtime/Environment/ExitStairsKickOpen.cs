using System.Collections;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Floor 13 Climax Setpiece (UPD-008 / Idea #3):
    /// Dramatic 2-kick Emergency Exit Stairs door:
    /// - Kick #1 (gameplay) FAILS with heavy shudder, door rattle, and violent camera bounce-back recoil.
    /// - Kick #2 IS THE START OF THE FULL CUTSCENE: seamlessly smashes the door open, lunges in to the
    ///   parapet edge, looks down into the endless LOWER abyss, tilts UP to the MIRRORED UPPER abyss,
    ///   and drops control mid-way up the ascending stairs facing the Next-Floor Exit Door!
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
        [SerializeField] private float kickOpenAngleY = -96f;

        private bool _unlocked;
        private bool _kickedOpen;
        private bool _sealedShut;
        private bool _isKicking;
        private int _kicksRemaining = 2;
        private float _currentAngleY;

        public bool IsUnlocked => _unlocked;
        public bool IsKickedOpen => _kickedOpen;
        public bool IsSealedShut => _sealedShut;
        public bool IsOpen => Mathf.Abs(_currentAngleY) > 12f;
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
            float openAngleY = -96f,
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
            if (_sealedShut) return "Sealed — Hold Back the Fog";
            if (_kickedOpen || _isKicking) return string.Empty;
            if (!_unlocked) return "Exit Stairs — Locked";
            return _kicksRemaining >= 2 ? "[E] Kick Open Exit Stairs" : "[E] Kick Again — HARDER!";
        }

        public bool CanInteract() => !_kickedOpen && !_sealedShut && !_isKicking;

        public void SetDoorAngleImmediate(float angleY)
        {
            _currentAngleY = angleY;
            if (doorHingePivot != null)
                doorHingePivot.localRotation = Quaternion.Euler(0f, angleY, 0f);
        }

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
                // Final kick IS part of the unbroken abyss cutscene -> lands player mid-stairs!
                _kicksRemaining = 0;
                _kickedOpen = true;
                _isKicking = true;
                if (abyssCutsceneTrigger != null)
                {
                    abyssCutsceneTrigger.BeginFromFinalKick(this, blockingDoorCollider, highlightShellRenderer, kickOpenAngleY);
                }
                else
                {
                    if (blockingDoorCollider != null) blockingDoorCollider.enabled = false;
                    if (highlightShellRenderer != null) highlightShellRenderer.enabled = false;
                    SetDoorAngleImmediate(kickOpenAngleY);
                    _isKicking = false;
                }
            }
        }

        public void MarkSealedShut()
        {
            _sealedShut = true;
            SetDoorAngleImmediate(0f);
            if (blockingDoorCollider != null) blockingDoorCollider.enabled = true;
            if (highlightShellRenderer != null) highlightShellRenderer.enabled = false;
            if (climaxBeaconLight != null) climaxBeaconLight.enabled = false;
        }

        public void MarkCutsceneFinished()
        {
            _isKicking = false;
        }

        private IEnumerator KickFailRoutine()
        {
            _isKicking = true;
            var player = GameLoopManager.Instance?.Player;
            player?.PlayDoorKickMotion(isBreakthrough: false);

            yield return new WaitForSeconds(0.12f);

            ProceduralAudioBank.PlayLockedRattle(transform.position);
            ProceduralAudioBank.PlayDoor(transform.position, opening: false);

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
                    SetDoorAngleImmediate(Mathf.Lerp(a, b, Mathf.Clamp01(t / durs[k])));
                    yield return null;
                }
            }

            SetDoorAngleImmediate(0f);
            _isKicking = false;
        }
    }
}

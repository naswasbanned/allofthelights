using System.Collections;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Floor 13 Climax Setpiece (UPD-008 / Idea #3):
    /// Dramatic 2-hit ("pukul / mendobrak") Emergency Exit Stairs door:
    /// - Hit #1 (MINI-CUTSCENE): locks movement/sprint, centers camera squarely on the steel door,
    ///   coils the guard's left fist & smashes into the door (shudder/rattle/recoil), then returns
    ///   control cleanly facing the door until the player presses [E] again.
    /// - Hit #2 (FULL ABYSS CUTSCENE): connects straight into AbyssCutsceneTrigger — heavy wind-up
    ///   smash breaks the door wide open -> burst out -> panic door slam sealing fog -> endless
    ///   lower/upper atrium abyss reveal -> lands cleanly on the bottom landing facing stairs UP.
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
            EnsureUnlockedIfEscapeActive();
            if (_sealedShut) return "Sealed — Hold Back the Fog";
            if (_kickedOpen || _isKicking) return string.Empty;
            if (!_unlocked) return "Exit Stairs — Locked";
            return _kicksRemaining >= 2 ? "[E] Break Open Exit Stairs" : "[E] Hit Harder";
        }

        private void EnsureUnlockedIfEscapeActive()
        {
            if (_unlocked || _kickedOpen || _sealedShut) return;
            var glm = GameLoopManager.Instance;
            if (glm != null && glm.CurrentPhase == FloorPhase.Escape &&
                glm.CurrentFloor != null && glm.CurrentFloor.unlockExitStairsOnEscape)
            {
                UnlockForClimax();
            }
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
            EnsureUnlockedIfEscapeActive();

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
            var glm = GameLoopManager.Instance;
            var player = glm?.Player;
            var vm = player != null ? player.GetComponentInChildren<PlayerViewmodelController>(true) : null;

            if (player == null)
            {
                _isKicking = false;
                yield break;
            }

            // Full mini-cutscene lock so players can't sprint past while bashing the door!
            if (highlightShellRenderer != null) highlightShellRenderer.enabled = false;
            glm?.FogSystem?.SetCutscenePaused(true);
            glm?.Interactor?.SetInteractionEnabled(false);
            glm?.Flashlight?.SetInputEnabled(false);

            Transform camTr = player.CameraPivot;
            Vector3 startPos = camTr != null ? camTr.position : player.transform.position + Vector3.up * 1.62f;
            Quaternion startRot = camTr != null ? camTr.rotation : player.transform.rotation;
            float baseFov = player.DefaultFov > 1f ? player.DefaultFov : 72f;

            Vector3 doorCenterWorld = transform.position + transform.right * 1.30f + Vector3.up * 1.60f;
            float faceYaw = transform.eulerAngles.y - 90f;
            Quaternion faceDoorRot = Quaternion.Euler(3f, faceYaw, 0f);
            Vector3 windPos = doorCenterWorld + transform.right * 0.22f + Vector3.up * 0.04f;
            Vector3 impactPos = doorCenterWorld - transform.right * 0.36f + Vector3.down * 0.05f;
            Vector3 restPlayerWorld = transform.position + transform.right * 1.38f + Vector3.up * 0.05f;
            Vector3 restCamWorld = restPlayerWorld + Vector3.up * 1.62f;

            // 1. Snappy align squarely in front of the locked steel door (0.14s)
            const float alignDur = 0.14f;
            float t = 0f;
            while (t < alignDur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / alignDur);
                float e = u * u * (3f - 2f * u);
                player.SetCutsceneCameraOverride(Vector3.Lerp(startPos, doorCenterWorld, e), Quaternion.Slerp(startRot, faceDoorRot, e), baseFov);
                yield return null;
            }

            // 2. Simple, tight wind-up matching Blender FPS_DoorBash_Fail frame 1..9 (0.17s + 0.09s = 0.26s)
            vm?.PlayDoorBash(isBreakthrough: false);
            const float windDur = 0.17f;
            t = 0f;
            while (t < windDur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / windDur);
                float e = u * u;
                player.SetCutsceneCameraOverride(
                    Vector3.Lerp(doorCenterWorld, windPos, e),
                    faceDoorRot * Quaternion.Euler(Mathf.Lerp(0f, -1.5f, e), 0f, 0f),
                    Mathf.Lerp(baseFov, baseFov - 2.0f, e));
                yield return null;
            }

            // 3. Direct hard punch forward into the steel door (0.09s)
            const float lungeDur = 0.09f;
            t = 0f;
            while (t < lungeDur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / lungeDur);
                float e = 1f - Mathf.Pow(1f - u, 3f);
                player.SetCutsceneCameraOverride(
                    Vector3.Lerp(windPos, impactPos, e),
                    faceDoorRot * Quaternion.Euler(Mathf.Lerp(-1.5f, 2.5f, e), 0f, Mathf.Lerp(0f, 1.4f, e)),
                    Mathf.Lerp(baseFov - 2.0f, baseFov + 5.0f, e));
                yield return null;
            }

            // 4. Crisp metallic slam SFX + tight door shudder & subtle grounded impact shake!
            ProceduralAudioBank.PlayLockedRattle(transform.position);
            ProceduralAudioBank.PlayDoor(transform.position, opening: false);
            ProceduralAudioBank.PlayPowerDown(transform.position, 0.35f);

            float sign = Mathf.Sign(kickOpenAngleY == 0f ? 1f : kickOpenAngleY);
            float[] keys = { 0f, sign * 9f, sign * 1.2f, sign * 3.5f, 0f };
            float[] durs = { 0.055f, 0.06f, 0.05f, 0.05f };
            float totalRattle = 0f;
            for (int k = 0; k < durs.Length; k++) totalRattle += durs[k];

            float elapsed = 0f;
            for (int k = 0; k < durs.Length; k++)
            {
                float a = keys[k];
                float b = keys[k + 1];
                t = 0f;
                while (t < durs[k])
                {
                    t += Time.deltaTime;
                    elapsed += Time.deltaTime;
                    float frac = Mathf.Clamp01(elapsed / totalRattle);
                    float decay = 1f - frac;
                    SetDoorAngleImmediate(Mathf.Lerp(a, b, Mathf.Clamp01(t / durs[k])));

                    Vector3 shake = new Vector3(
                        Mathf.Sin(frac * 56f) * 0.028f * decay,
                        Mathf.Cos(frac * 68f) * 0.024f * decay,
                        Mathf.Sin(frac * 49f) * 0.020f * decay);
                    player.SetCutsceneCameraOverride(
                        Vector3.Lerp(impactPos, restCamWorld, frac) + shake,
                        faceDoorRot * Quaternion.Euler(Mathf.Lerp(2.5f, 0f, frac), 0f, Mathf.Sin(frac * 48f) * 1.2f * decay),
                        Mathf.Lerp(baseFov + 5.0f, baseFov, frac));
                    yield return null;
                }
            }

            SetDoorAngleImmediate(0f);

            // 5. Return control cleanly right in front of the door until player presses [E] again!
            if (highlightShellRenderer != null && !_kickedOpen) highlightShellRenderer.enabled = true;
            player.ReleaseCutsceneCamera(restPlayerWorld, faceYaw, 0f, baseFov);
            glm?.Flashlight?.SetInputEnabled(true);
            glm?.Interactor?.SetInteractionEnabled(true);
            glm?.FogSystem?.SetCutscenePaused(false);
            _isKicking = false;
        }
    }
}

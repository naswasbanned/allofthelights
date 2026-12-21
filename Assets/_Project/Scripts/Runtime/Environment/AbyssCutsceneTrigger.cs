using System.Collections;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Floor 13 Climax First-Person Cutscene Trigger:
    /// Once the player kicks open the Exit Stairs door and steps into the stairwell vestibule,
    /// smoothly glides the camera to the cream concrete parapet ledge, looks straight down into
    /// the endless repeating yellow-ochre liminal hotel-atrium abyss (zero way down), lingers
    /// in vertigo dread, then pans right toward the bright ascending Act 4 concrete stairs.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class AbyssCutsceneTrigger : MonoBehaviour
    {
        [Header("Vantage Points (local to parent KickOpenExitStairs root if set, else world)")]
        [SerializeField] private Transform vantageRoot;
        [SerializeField] private Vector3 parapetLocalPos = new Vector3(-1.90f, 1.92f, 0.35f);
        [SerializeField] private float abyssYawDeg = -56f;
        [SerializeField] private float abyssPitchDeg = -58f;
        [SerializeField] private float abyssFov = 80f;

        [Header("Ending Release (facing straight UP ascending Act 4 stairs North +Z)")]
        [SerializeField] private Vector3 endPlayerLocalPos = new Vector3(-1.20f, 0.05f, 0.90f);
        [SerializeField] private float endYawDeg = 0f;
        [SerializeField] private float endPitchDeg = 14f;

        [Header("Timing")]
        [SerializeField] private float glideToLedgeDuration = 1.05f;
        [SerializeField] private float stareDownDuration = 2.35f;
        [SerializeField] private float panToStairsDuration = 1.25f;

        private bool _armed;
        private bool _played;
        private bool _playing;

        public bool IsArmed => _armed;
        public bool HasPlayed => _played;
        public bool IsPlaying => _playing;

        public Vector3 GetParapetWorldPos() => vantageRoot != null ? vantageRoot.TransformPoint(parapetLocalPos) : transform.TransformPoint(parapetLocalPos);
        public Quaternion GetAbyssWorldRot() => (vantageRoot != null ? vantageRoot.rotation : Quaternion.identity) * Quaternion.Euler(-abyssPitchDeg, abyssYawDeg, 0f);
        public Vector3 GetEndPlayerWorldPos() => vantageRoot != null ? vantageRoot.TransformPoint(endPlayerLocalPos) : transform.TransformPoint(endPlayerLocalPos);
        public float GetAbyssFov() => abyssFov;

        public void Configure(
            Transform root,
            Vector3 localParapet,
            float yawAbyss,
            float pitchAbyss,
            float fovAbyss,
            Vector3 localEndPlayer,
            float yawEnd,
            float pitchEnd)
        {
            vantageRoot = root;
            parapetLocalPos = localParapet;
            abyssYawDeg = yawAbyss;
            abyssPitchDeg = pitchAbyss;
            abyssFov = fovAbyss;
            endPlayerLocalPos = localEndPlayer;
            endYawDeg = yawEnd;
            endPitchDeg = pitchEnd;
        }

        public void SetArmed(bool armed)
        {
            _armed = armed;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_armed || _played || _playing) return;
            if (!other.CompareTag("Player")) return;

            var player = GameLoopManager.Instance?.Player ?? other.GetComponent<PlayerController>();
            if (player == null) return;

            StartCoroutine(PlayCutsceneRoutine(player));
        }

        private IEnumerator PlayCutsceneRoutine(PlayerController player)
        {
            _played = true;
            _playing = true;

            var glm = GameLoopManager.Instance;
            glm?.FogSystem?.SetCutscenePaused(true);
            glm?.Interactor?.SetInteractionEnabled(false);

            Transform camTr = player.CameraPivot;
            Vector3 startPos = camTr != null ? camTr.position : player.transform.position + Vector3.up * 1.62f;
            Quaternion startRot = camTr != null ? camTr.rotation : player.transform.rotation;
            float baseFov = player.DefaultFov > 1f ? player.DefaultFov : 72f;

            Vector3 ledgePos = GetParapetWorldPos();
            // Note: Unity +X Euler tilts camera DOWN, so passing -abyssPitchDeg converts negative pitch to downward rotation cleanly!
            Quaternion abyssRot = GetAbyssWorldRot();

            // Subtle dread audio sting
            ProceduralAudioBank.PlayPowerDown(ledgePos, 0.48f);

            // 1. Glide forward toward the cream parapet edge and peer over
            float t = 0f;
            while (t < glideToLedgeDuration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / glideToLedgeDuration);
                float e = u * u * (3f - 2f * u);
                Vector3 pos = Vector3.Lerp(startPos, ledgePos, e);
                Quaternion rot = Quaternion.Slerp(startRot, abyssRot, e);
                float fov = Mathf.Lerp(baseFov, abyssFov, e);
                player.SetCutsceneCameraOverride(pos, rot, fov);
                yield return null;
            }

            // 2. Lingering vertigo stare straight down into the endless repeating atrium abyss
            ProceduralAudioBank.PlayVentRelease(ledgePos + Vector3.down * 4f);
            t = 0f;
            while (t < stareDownDuration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / stareDownDuration);
                // Slow trembling drift & vertigo breathing zoom
                float breath = Mathf.Sin(u * Mathf.PI);
                Vector3 sway = new Vector3(
                    Mathf.Sin(t * 2.1f) * 0.025f,
                    Mathf.Sin(t * 1.4f) * 0.020f,
                    Mathf.Cos(t * 1.7f) * 0.018f);
                Quaternion vertigoTilt = Quaternion.Euler(
                    Mathf.Sin(t * 2.8f) * 1.2f + breath * 3.0f,
                    Mathf.Cos(t * 1.9f) * 2.2f,
                    Mathf.Sin(t * 2.3f) * 1.5f);
                float fov = abyssFov + breath * 4.5f;
                player.SetCutsceneCameraOverride(ledgePos + sway, abyssRot * vertigoTilt, fov);
                yield return null;
            }

            // 3. Pan right toward North (+Z) framing the bright ascending Act 4 concrete stairs
            Vector3 endPlayerWorld = GetEndPlayerWorldPos();
            Vector3 endCamPos = endPlayerWorld + Vector3.up * 1.57f;
            float worldEndYaw = (vantageRoot != null ? vantageRoot.eulerAngles.y : 0f) + endYawDeg;
            Quaternion endCamRot = Quaternion.Euler(-endPitchDeg, worldEndYaw, 0f);

            t = 0f;
            while (t < panToStairsDuration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / panToStairsDuration);
                float e = u * u * (3f - 2f * u);
                Vector3 pos = Vector3.Lerp(ledgePos, endCamPos, e);
                Quaternion rot = Quaternion.Slerp(abyssRot, endCamRot, e);
                float fov = Mathf.Lerp(abyssFov, baseFov, e);
                player.SetCutsceneCameraOverride(pos, rot, fov);
                yield return null;
            }

            // Restore control facing straight UP the lit stairs (negative pitch = look UP in PlayerController!)
            player.ReleaseCutsceneCamera(endPlayerWorld, worldEndYaw, -endPitchDeg, baseFov);
            glm?.Interactor?.SetInteractionEnabled(true);
            glm?.FogSystem?.SetCutscenePaused(false);
            _playing = false;
        }
    }
}

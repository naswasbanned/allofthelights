using System.Collections;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Floor 13 Full Unbroken Climax Cutscene:
    /// Starts directly from the player's FINAL kick on the Exit Stairs door:
    ///  1. Explosive boot wind-up & breakthrough slam (door crashes flat against South wall).
    ///  2. Camera surges through the smashed doorway to the cream parapet ledge.
    ///  3. Vertigo stare DOWN into the endless 18-tier LOWER yellow-ochre liminal atrium abyss.
    ///  4. Slow tilt UP revealing the MIRRORED 18-tier UPPER abyss soaring into pitch-black void.
    ///  5. Sweeps smoothly right onto the MID-STAIRS landing facing the remaining steps UP to the
    ///     Next-Floor Exit Door, handing control back cleanly so the player finishes the climb!
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class AbyssCutsceneTrigger : MonoBehaviour
    {
        [Header("Vantage Points (local to parent KickOpenExitStairs root)")]
        [SerializeField] private Transform vantageRoot;
        [SerializeField] private Vector3 parapetLocalPos = new Vector3(-2.46f, 1.98f, 1.00f);
        [SerializeField] private float abyssYawDeg = -50f;
        [SerializeField] private float abyssDownPitchDeg = -60f;
        [SerializeField] private float abyssUpPitchDeg = 60f;
        [SerializeField] private float abyssFov = 84f;

        [Header("Ending Release (mid-way UP ascending stairs facing Next-Floor Exit Door!)")]
        [SerializeField] private Vector3 endPlayerLocalPos = new Vector3(-1.15f, 1.25f, 3.35f);
        [SerializeField] private float endYawDeg = 0f;
        [SerializeField] private float endPitchDeg = 11f;

        [Header("Timing")]
        [SerializeField] private float kickBreakDuration = 0.56f;
        [SerializeField] private float glideToLedgeDuration = 0.95f;
        [SerializeField] private float stareDownDuration = 1.90f;
        [SerializeField] private float tiltUpDuration = 1.75f;
        [SerializeField] private float panToMidStairsDuration = 1.20f;

        private bool _armed;
        private bool _played;
        private bool _playing;

        public bool IsArmed => _armed;
        public bool HasPlayed => _played;
        public bool IsPlaying => _playing;

        public Vector3 GetParapetWorldPos() => vantageRoot != null ? vantageRoot.TransformPoint(parapetLocalPos) : transform.TransformPoint(parapetLocalPos);
        public Quaternion GetAbyssWorldRot() => (vantageRoot != null ? vantageRoot.rotation : Quaternion.identity) * Quaternion.Euler(-abyssDownPitchDeg, abyssYawDeg, 0f);
        public Quaternion GetUpperAbyssWorldRot() => (vantageRoot != null ? vantageRoot.rotation : Quaternion.identity) * Quaternion.Euler(-abyssUpPitchDeg, abyssYawDeg, 0f);
        public Vector3 GetEndPlayerWorldPos() => vantageRoot != null ? vantageRoot.TransformPoint(endPlayerLocalPos) : transform.TransformPoint(endPlayerLocalPos);
        public float GetAbyssFov() => abyssFov;

        public void Configure(
            Transform root,
            Vector3 localParapet,
            float yawAbyss,
            float pitchDownAbyss,
            float pitchUpAbyss,
            float fovAbyss,
            Vector3 localEndPlayer,
            float yawEnd,
            float pitchEnd)
        {
            vantageRoot = root;
            parapetLocalPos = localParapet;
            abyssYawDeg = yawAbyss;
            abyssDownPitchDeg = pitchDownAbyss;
            abyssUpPitchDeg = pitchUpAbyss;
            abyssFov = fovAbyss;
            endPlayerLocalPos = localEndPlayer;
            endYawDeg = yawEnd;
            endPitchDeg = pitchEnd;
        }

        public void SetArmed(bool armed)
        {
            _armed = armed;
        }

        public void BeginFromFinalKick(ExitStairsKickOpen kickDoor, Collider doorCol, Renderer hlShell, float targetAngleY)
        {
            if (_played || _playing) return;
            var player = GameLoopManager.Instance?.Player;
            if (player == null) return;
            StartCoroutine(FullKickAndAbyssRoutine(player, kickDoor, doorCol, hlShell, targetAngleY));
        }

        private void OnTriggerEnter(Collider other)
        {
            // Fallback only if player somehow bypassed the final kick trigger
            if (!_armed || _played || _playing) return;
            if (!other.CompareTag("Player")) return;
            var player = GameLoopManager.Instance?.Player ?? other.GetComponent<PlayerController>();
            if (player == null) return;
            StartCoroutine(FullKickAndAbyssRoutine(player, null, null, null, -96f));
        }

        private IEnumerator FullKickAndAbyssRoutine(
            PlayerController player,
            ExitStairsKickOpen kickDoor,
            Collider doorCol,
            Renderer hlShell,
            float targetAngleY)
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
            float rootYaw = vantageRoot != null ? vantageRoot.eulerAngles.y : 0f;

            // 1. FINAL KICK IS PART OF THE CUTSCENE: wind-up -> violent slam breaking door open!
            if (kickDoor != null)
            {
                Vector3 doorLookPos = vantageRoot != null
                    ? vantageRoot.TransformPoint(new Vector3(1.15f, 1.60f, 0.0f))
                    : startPos;
                Quaternion doorLookRot = Quaternion.Euler(4f, rootYaw - 90f, 0f);
                Vector3 windPos = doorLookPos + new Vector3(0.32f, 0.06f, 0.0f);
                Vector3 impactPos = doorLookPos + new Vector3(-0.55f, -0.10f, 0.0f);

                bool smashed = false;
                float tKick = 0f;
                while (tKick < kickBreakDuration)
                {
                    tKick += Time.deltaTime;
                    float u = Mathf.Clamp01(tKick / kickBreakDuration);
                    Vector3 p;
                    Quaternion r;
                    float f;

                    if (u < 0.25f)
                    {
                        float k = u / 0.25f;
                        p = Vector3.Lerp(startPos, windPos, k * k);
                        r = Quaternion.Slerp(startRot, doorLookRot * Quaternion.Euler(-5f, 0f, 3f), k);
                        f = Mathf.Lerp(baseFov, baseFov - 4f, k);
                    }
                    else if (u < 0.45f)
                    {
                        float k = (u - 0.25f) / 0.20f;
                        float e = 1f - Mathf.Pow(1f - k, 3f);
                        p = Vector3.Lerp(windPos, impactPos, e);
                        r = doorLookRot * Quaternion.Euler(Mathf.Lerp(-5f, 9f, e), 0f, Mathf.Lerp(3f, -8.5f, e));
                        f = Mathf.Lerp(baseFov - 4f, baseFov + 16f, e);
                    }
                    else
                    {
                        if (!smashed)
                        {
                            smashed = true;
                            if (doorCol != null) doorCol.enabled = false;
                            if (hlShell != null) hlShell.enabled = false;
                            ProceduralAudioBank.PlayLockedRattle(kickDoor.transform.position);
                            ProceduralAudioBank.PlayDoor(kickDoor.transform.position, opening: true);
                            ProceduralAudioBank.PlayElevatorPanelExpand(kickDoor.transform.position);
                            ProceduralAudioBank.PlayPowerDown(kickDoor.transform.position, 0.80f);
                        }
                        float k = (u - 0.45f) / 0.55f;
                        float decay = 1f - k;
                        float doorU = Mathf.Clamp01(k / 0.55f);
                        float overshoot = targetAngleY + Mathf.Sign(targetAngleY) * 6f;
                        float ang = doorU < 0.72f
                            ? Mathf.Lerp(0f, overshoot, 1f - Mathf.Pow(1f - doorU / 0.72f, 3f))
                            : Mathf.Lerp(overshoot, targetAngleY, (doorU - 0.72f) / 0.28f);
                        kickDoor.SetDoorAngleImmediate(ang);

                        Vector3 shake = new Vector3(
                            Mathf.Sin(k * 58f) * 0.08f * decay,
                            Mathf.Cos(k * 71f) * 0.07f * decay,
                            Mathf.Sin(k * 64f) * 0.06f * decay);
                        p = Vector3.Lerp(impactPos, doorLookPos + new Vector3(-0.9f, 0f, 0f), k) + shake;
                        r = doorLookRot * Quaternion.Euler(Mathf.Lerp(9f, 0f, k), 0f, Mathf.Lerp(-8.5f, 0f, k) + Mathf.Sin(k * 52f) * 4f * decay);
                        f = Mathf.Lerp(baseFov + 16f, baseFov + 4f, k);
                    }

                    player.SetCutsceneCameraOverride(p, r, f);
                    yield return null;
                }
                kickDoor.SetDoorAngleImmediate(targetAngleY);
                startPos = camTr != null ? camTr.position : doorLookPos;
                startRot = camTr != null ? camTr.rotation : doorLookRot;
            }

            Vector3 ledgePos = GetParapetWorldPos();
            Quaternion downRot = GetAbyssWorldRot();
            Quaternion upRot = GetUpperAbyssWorldRot();

            // 2. Glide onto the cream parapet ledge peering straight DOWN into the endless LOWER abyss
            float t = 0f;
            while (t < glideToLedgeDuration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / glideToLedgeDuration);
                float e = u * u * (3f - 2f * u);
                player.SetCutsceneCameraOverride(Vector3.Lerp(startPos, ledgePos, e), Quaternion.Slerp(startRot, downRot, e), Mathf.Lerp(baseFov + 4f, abyssFov, e));
                yield return null;
            }

            // 3. Lingering vertigo stare DOWN into pitch-black lower void
            ProceduralAudioBank.PlayVentRelease(ledgePos + Vector3.down * 4f);
            t = 0f;
            while (t < stareDownDuration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / stareDownDuration);
                float breath = Mathf.Sin(u * Mathf.PI);
                Vector3 sway = new Vector3(Mathf.Sin(t * 2.1f) * 0.025f, Mathf.Sin(t * 1.4f) * 0.020f, Mathf.Cos(t * 1.7f) * 0.018f);
                Quaternion tilt = Quaternion.Euler(Mathf.Sin(t * 2.8f) * 1.2f + breath * 2.8f, Mathf.Cos(t * 1.9f) * 2.2f, Mathf.Sin(t * 2.3f) * 1.5f);
                player.SetCutsceneCameraOverride(ledgePos + sway, downRot * tilt, abyssFov + breath * 4.0f);
                yield return null;
            }

            // 4. Slow dread tilt STRAIGHT UP revealing the MIRRORED UPPER ABYSS soaring into black void!
            ProceduralAudioBank.PlayPowerDown(ledgePos + Vector3.up * 6f, 0.55f);
            t = 0f;
            while (t < tiltUpDuration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / tiltUpDuration);
                float e = u * u * (3f - 2f * u);
                Vector3 sway = new Vector3(Mathf.Sin(t * 1.8f) * 0.022f, Mathf.Cos(t * 1.3f) * 0.018f, 0f);
                Quaternion rot = Quaternion.Slerp(downRot, upRot, e);
                player.SetCutsceneCameraOverride(ledgePos + sway, rot, Mathf.Lerp(abyssFov, abyssFov + 3f, Mathf.Sin(u * Mathf.PI)));
                yield return null;
            }

            // 5. Sweep smoothly onto MID-STAIRS landing so player ONLY climbs the remaining steps to the Next-Floor Exit Door!
            Vector3 endPlayerWorld = GetEndPlayerWorldPos();
            Vector3 endCamPos = endPlayerWorld + Vector3.up * 1.57f;
            float worldEndYaw = rootYaw + endYawDeg;
            Quaternion endCamRot = Quaternion.Euler(-endPitchDeg, worldEndYaw, 0f);

            t = 0f;
            while (t < panToMidStairsDuration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / panToMidStairsDuration);
                float e = u * u * (3f - 2f * u);
                player.SetCutsceneCameraOverride(
                    Vector3.Lerp(ledgePos, endCamPos, e),
                    Quaternion.Slerp(upRot, endCamRot, e),
                    Mathf.Lerp(abyssFov, baseFov, e));
                yield return null;
            }

            player.ReleaseCutsceneCamera(endPlayerWorld, worldEndYaw, -endPitchDeg, baseFov);
            glm?.Interactor?.SetInteractionEnabled(true);
            glm?.FogSystem?.SetCutscenePaused(false);
            kickDoor?.MarkCutsceneFinished();
            _playing = false;
        }
    }
}

using System.Collections;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Floor 13 Full Unbroken Climax Cutscene (dynamic panic -> slow dread pacing):
    ///  1. [FAST] Explosive Kick #2 smashes door wide open (-96 deg) against South wall.
    ///  2. [FAST] Player bursts through doorway onto the stairwell landing, catching a glimpse of open void.
    ///  3. [FAST] Player whips back toward the open doorway where dense fog surges right up to the threshold,
    ///     and violently SLAMS the steel Exit Door shut (0 deg, sealed) to hold back the fog!
    ///  4. [SLOW] Deliberate dread creep to the cream parapet peering straight DOWN into the endless LOWER abyss.
    ///  5. [SLOW] Hypnotic slow tilt UP revealing the MIRRORED 18-tier UPPER abyss rising into black void.
    ///  6. Smoothly settles eye-level right back onto the BOTTOM stairwell landing facing the ascending stairs
    ///     (zero upward drift!), handing control back cleanly so the player climbs to the Next-Floor Exit Door!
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

        [Header("Ending Release (stays solidly DOWN on bottom landing facing ascending stairs!)")]
        [SerializeField] private Vector3 endPlayerLocalPos = new Vector3(-1.45f, 0.05f, 0.90f);
        [SerializeField] private float endYawDeg = 10f;
        [SerializeField] private float endPitchDeg = 13f;

        [Header("Timing (FAST kick/slam panic -> SLOW abyss dread!)")]
        [SerializeField] private float kickBreakDuration = 0.62f;
        [SerializeField] private float burstOutDuration = 0.42f;
        [SerializeField] private float whipAndSlamDuration = 1.05f;
        [SerializeField] private float glideToLedgeDuration = 1.25f;
        [SerializeField] private float stareDownDuration = 3.10f;
        [SerializeField] private float tiltUpDuration = 3.20f;
        [SerializeField] private float stareUpHoldDuration = 0.85f;
        [SerializeField] private float panToLandingDuration = 1.05f;

        private bool _armed;
        private bool _played;
        private bool _playing;
        private Coroutine _doorPoundingRoutine;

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
            var vm = player.GetComponentInChildren<PlayerViewmodelController>(true);
            glm?.FogSystem?.SetCutscenePaused(true);
            glm?.Interactor?.SetInteractionEnabled(false);
            glm?.Flashlight?.SetInputEnabled(false);

            Transform camTr = player.CameraPivot;
            Vector3 startPos = camTr != null ? camTr.position : player.transform.position + Vector3.up * 1.62f;
            Quaternion startRot = camTr != null ? camTr.rotation : player.transform.rotation;
            float baseFov = player.DefaultFov > 1f ? player.DefaultFov : 72f;
            float rootYaw = vantageRoot != null ? vantageRoot.eulerAngles.y : 0f;

            // 1. [FAST] FINAL PUNCH-BASH IS PART OF THE CUTSCENE: guard arm coils -> violent smash breaking door open!
            Vector3 doorWorldPos = vantageRoot != null ? vantageRoot.position : transform.position;
            if (kickDoor != null)
            {
                if (hlShell != null) hlShell.enabled = false;
                vm?.PlayDoorBash(isBreakthrough: true);
                Vector3 doorLookPos = vantageRoot != null
                    ? vantageRoot.TransformPoint(new Vector3(1.15f, 1.60f, 0.0f))
                    : startPos;
                Quaternion doorLookRot = Quaternion.Euler(4f, rootYaw - 90f, 0f);
                Vector3 windPos = doorLookPos + new Vector3(0.32f, 0.06f, 0.0f);
                Vector3 impactPos = doorLookPos + new Vector3(-0.55f, -0.10f, 0.0f);

                bool smashed = false;
                float breakDur = Mathf.Max(kickBreakDuration, 0.62f);
                float tKick = 0f;
                while (tKick < breakDur)
                {
                    tKick += Time.deltaTime;
                    float u = Mathf.Clamp01(tKick / breakDur);
                    Vector3 p;
                    Quaternion r;
                    float f;

                    if (u < 0.34f)
                    {
                        float k = u / 0.34f;
                        p = Vector3.Lerp(startPos, windPos, k * k);
                        r = Quaternion.Slerp(startRot, doorLookRot * Quaternion.Euler(-2f, 0f, 0f), k);
                        f = Mathf.Lerp(baseFov, baseFov - 2.5f, k);
                    }
                    else if (u < 0.52f)
                    {
                        float k = (u - 0.34f) / 0.18f;
                        float e = 1f - Mathf.Pow(1f - k, 3f);
                        p = Vector3.Lerp(windPos, impactPos, e);
                        r = doorLookRot * Quaternion.Euler(Mathf.Lerp(-2f, 3.0f, e), 0f, Mathf.Lerp(0f, 1.8f, e));
                        f = Mathf.Lerp(baseFov - 2.5f, baseFov + 7.5f, e);
                    }
                    else
                    {
                        if (!smashed)
                        {
                            smashed = true;
                            if (doorCol != null) doorCol.enabled = false;
                            if (hlShell != null) hlShell.enabled = false;
                            glm?.FogSystem?.SurgeFogTowardDoorwayForClimax(doorWorldPos);
                            ProceduralAudioBank.PlayLockedRattle(kickDoor.transform.position);
                            ProceduralAudioBank.PlayDoor(kickDoor.transform.position, opening: true);
                            ProceduralAudioBank.PlayElevatorPanelExpand(kickDoor.transform.position);
                            ProceduralAudioBank.PlayPowerDown(kickDoor.transform.position, 0.80f);
                        }
                        float k = (u - 0.52f) / 0.48f;
                        float decay = 1f - k;
                        float doorU = Mathf.Clamp01(k / 0.52f);
                        float overshoot = targetAngleY + Mathf.Sign(targetAngleY) * 6f;
                        float ang = doorU < 0.72f
                            ? Mathf.Lerp(0f, overshoot, 1f - Mathf.Pow(1f - doorU / 0.72f, 3f))
                            : Mathf.Lerp(overshoot, targetAngleY, (doorU - 0.72f) / 0.28f);
                        kickDoor.SetDoorAngleImmediate(ang);
                        glm?.FogSystem?.ForceRefreshDensity();

                        Vector3 shake = new Vector3(
                            Mathf.Sin(k * 64f) * 0.045f * decay,
                            Mathf.Cos(k * 76f) * 0.036f * decay,
                            Mathf.Sin(k * 68f) * 0.030f * decay);
                        p = Vector3.Lerp(impactPos, doorLookPos + new Vector3(-0.95f, 0f, 0f), k) + shake;
                        r = doorLookRot * Quaternion.Euler(Mathf.Lerp(3.0f, 0f, k), 0f, Mathf.Lerp(1.8f, 0f, k) + Mathf.Sin(k * 52f) * 1.6f * decay);
                        f = Mathf.Lerp(baseFov + 7.5f, baseFov + 3f, k);
                    }

                    player.SetCutsceneCameraOverride(p, r, f);
                    yield return null;
                }
                kickDoor.SetDoorAngleImmediate(targetAngleY);
                glm?.FogSystem?.ForceRefreshDensity();
                startPos = camTr != null ? camTr.position : doorLookPos;
                startRot = camTr != null ? camTr.rotation : doorLookRot;
            }

            Vector3 landingPos = vantageRoot != null
                ? vantageRoot.TransformPoint(new Vector3(-1.58f, 1.63f, 0.28f))
                : startPos + Vector3.left * 2.5f;
            Quaternion landingGlimpseRot = Quaternion.Euler(14f, rootYaw - 62f, 0f);
            Quaternion doorBackRot = Quaternion.Euler(6f, rootYaw + 98f, 0f);
            Vector3 ledgePos = GetParapetWorldPos();
            Quaternion downRot = GetAbyssWorldRot();
            Quaternion upRot = GetUpperAbyssWorldRot();

            // Option A — The Door-Slam Cameo: stage Floor 13's Weeping Angel in Pose 2 (Predatory Lunge)
            // just inside the fog-filled dark corridor straight through the open Exit Stairs doorway!
            WeepingAngelEntity cameoAngel = glm?.ActiveFloorRoot != null
                ? glm.ActiveFloorRoot.GetComponentInChildren<WeepingAngelEntity>(true)
                : null;
            Vector3 cameoStartPos = vantageRoot != null
                ? vantageRoot.TransformPoint(new Vector3(4.15f, 0f, -0.32f))
                : doorWorldPos + new Vector3(4.15f, 0f, -0.32f);
            // Stop at X=+0.92m so her outstretched Pose 2 hands (reach ~0.54m) stay 100% clear behind the closed steel door!
            Vector3 cameoEndPos = vantageRoot != null
                ? vantageRoot.TransformPoint(new Vector3(0.92f, 0f, -0.08f))
                : doorWorldPos + new Vector3(0.92f, 0f, -0.08f);
            if (cameoAngel != null)
            {
                cameoAngel.BeginCutsceneCameo(cameoStartPos, landingPos);
            }

            // 2. [FAST] Urgent stumble/rush onto landing glancing briefly toward the chasm
            float t = 0f;
            while (t < burstOutDuration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / burstOutDuration);
                float e = 1f - Mathf.Pow(1f - u, 2.2f);
                Vector3 bob = new Vector3(0f, Mathf.Sin(u * Mathf.PI * 2f) * 0.06f, 0f);
                player.SetCutsceneCameraOverride(
                    Vector3.Lerp(startPos, landingPos, e) + bob,
                    Quaternion.Slerp(startRot, landingGlimpseRot, e),
                    Mathf.Lerp(baseFov + 6f, baseFov + 10f, u));
                glm?.Flashlight?.SnapToFollowTargetNow();
                if (cameoAngel != null)
                    cameoAngel.UpdateCutsceneCameo(Vector3.Lerp(cameoStartPos, cameoEndPos, u * 0.16f), landingPos, playStepAudio: true);
                yield return null;
            }

            // 3. [FAST] Whip back seeing boiling fog + Weeping Angel lunging straight for the open doorway -> SLAM Door shut!
            if (kickDoor != null)
            {
                glm?.FogSystem?.SurgeFogTowardDoorwayForClimax(doorWorldPos);
                bool slamAnimPlayed = false;
                bool slammedShut = false;
                bool angelHitDoorSfxPlayed = false;
                t = 0f;
                while (t < whipAndSlamDuration)
                {
                    t += Time.deltaTime;
                    float u = Mathf.Clamp01(t / whipAndSlamDuration);
                    Vector3 p = landingPos;
                    Quaternion r = doorBackRot;
                    float f = baseFov + 8f;

                    if (!slamAnimPlayed && u >= 0.25f)
                    {
                        slamAnimPlayed = true;
                        vm?.PlayDoorSlam();
                    }

                    // Advance Weeping Angel aggressively through the boiling fog right up to the slamming steel door!
                    if (cameoAngel != null && !slammedShut)
                    {
                        float chargeU = Mathf.Clamp01(0.16f + (u / 0.62f) * 0.84f);
                        float chargeEase = 1f - Mathf.Pow(1f - chargeU, 1.65f);
                        cameoAngel.UpdateCutsceneCameo(Vector3.Lerp(cameoStartPos, cameoEndPos, chargeEase), landingPos, playStepAudio: true);
                    }

                    if (u < 0.20f)
                    {
                        // Snappy panic whip-pan back toward the boiling fog & charging Weeping Angel in the doorway
                        float k = u / 0.20f;
                        float e = 1f - Mathf.Pow(1f - k, 3f);
                        p = landingPos + Vector3.right * Mathf.Lerp(0f, 0.08f, e);
                        r = Quaternion.Slerp(landingGlimpseRot, doorBackRot, e);
                        f = Mathf.Lerp(baseFov + 10f, baseFov + 6f, e);
                    }
                    else if (u < 0.40f)
                    {
                        // Brief terrifying glimpse of thick fog + Weeping Angel (Pose 2 Lunge) surging straight into the threshold!
                        float k = (u - 0.20f) / 0.20f;
                        p = landingPos + new Vector3(0.08f + Mathf.Sin(k * 28f) * 0.015f, Mathf.Cos(k * 34f) * 0.015f, 0f);
                        r = doorBackRot * Quaternion.Euler(Mathf.Sin(k * 18f) * 0.8f, Mathf.Cos(k * 22f) * 1.1f, 1.5f);
                        f = Mathf.Lerp(baseFov + 6f, baseFov + 2f, k);
                    }
                    else if (u < 0.62f)
                    {
                        // Fast accelerating SLAM shutting the steel fire door right in front of her outstretched hands!
                        float k = (u - 0.40f) / 0.22f;
                        float swingE = k * k * k;
                        float ang = Mathf.Lerp(targetAngleY, 0f, swingE);
                        kickDoor.SetDoorAngleImmediate(ang);
                        p = landingPos + Vector3.Lerp(new Vector3(0.08f, 0f, 0f), new Vector3(0.28f, -0.04f, -0.08f), swingE);
                        r = doorBackRot * Quaternion.Euler(Mathf.Lerp(0f, 6f, swingE), Mathf.Lerp(0f, -6f, swingE), Mathf.Lerp(1.5f, -5.5f, swingE));
                        f = Mathf.Lerp(baseFov + 2f, baseFov + 12f, swingE);
                    }
                    else if (u < 0.82f)
                    {
                        if (!slammedShut)
                        {
                            slammedShut = true;
                            kickDoor.MarkSealedShut();
                            glm?.FogSystem?.ForceRefreshDensity();
                            cameoAngel?.EndCutsceneCameo(playFreezeLock: false, stayLockedOut: true);
                            ProceduralAudioBank.PlayDoor(kickDoor.transform.position, opening: false);
                            ProceduralAudioBank.PlayLockedRattle(kickDoor.transform.position);
                            ProceduralAudioBank.PlayElevatorPanelExpand(kickDoor.transform.position);
                        }
                        // 0.10s after door seals shut -> Freesound #244421 + heavy door slam layer as she hits the steel door!
                        if (!angelHitDoorSfxPlayed && cameoAngel != null && u >= 0.72f)
                        {
                            angelHitDoorSfxPlayed = true;
                            ProceduralAudioBank.PlayDoorImpactCrash(doorWorldPos + Vector3.right * 0.35f, 0.90f);
                            ProceduralAudioBank.PlayDoor(doorWorldPos, opening: false);
                            ProceduralAudioBank.PlayLockedRattle(doorWorldPos);
                            if (_doorPoundingRoutine == null)
                                _doorPoundingRoutine = StartCoroutine(SealedDoorPoundingRoutine(kickDoor, doorWorldPos));
                        }
                        float k = (u - 0.62f) / 0.20f;
                        float decay = 1f - k;
                        float thudPulse = (angelHitDoorSfxPlayed && u < 0.80f) ? 1.45f : 1.0f;
                        Vector3 shake = new Vector3(
                            Mathf.Sin(k * 72f) * 0.085f * decay * thudPulse,
                            Mathf.Cos(k * 80f) * 0.068f * decay * thudPulse,
                            Mathf.Sin(k * 65f) * 0.055f * decay * thudPulse);
                        p = Vector3.Lerp(landingPos + new Vector3(0.28f, -0.04f, -0.08f), landingPos, k) + shake;
                        r = doorBackRot * Quaternion.Euler(Mathf.Lerp(6f, 0f, k), Mathf.Lerp(-6f, 0f, k), Mathf.Lerp(-5.5f, 0f, k) + Mathf.Sin(k * 60f) * 3.8f * decay * thudPulse);
                        f = Mathf.Lerp(baseFov - 4f, baseFov + 2f, k);
                    }
                    else
                    {
                        // Brisk breathless pivot away from the sealed door toward the chasm parapet
                        float k = (u - 0.82f) / 0.18f;
                        float e = k * k * (3f - 2f * k);
                        p = landingPos;
                        r = Quaternion.Slerp(doorBackRot, landingGlimpseRot, e);
                        f = Mathf.Lerp(baseFov + 2f, baseFov, e);
                    }

                    player.SetCutsceneCameraOverride(p, r, f);
                    glm?.Flashlight?.SnapToFollowTargetNow();
                    yield return null;
                }
                if (!slammedShut)
                {
                    kickDoor.MarkSealedShut();
                    glm?.FogSystem?.ForceRefreshDensity();
                    cameoAngel?.EndCutsceneCameo(playFreezeLock: false, stayLockedOut: true);
                }
                startPos = landingPos;
                startRot = landingGlimpseRot;
            }
            else
            {
                cameoAngel?.EndCutsceneCameo(playFreezeLock: false, stayLockedOut: true);
                startPos = landingPos;
                startRot = landingGlimpseRot;
            }

            // 4. [SLOW] Deliberate dread creep onto the cream parapet ledge peering DOWN into the LOWER abyss
            // Turn flashlight OFF during the abyss reveal so no white spot cone washes out the void!
            if (glm?.Flashlight != null && glm.Flashlight.IsOn)
                glm.Flashlight.SetState(false, silent: false);
            vm?.SetAbyssStarePose(true);
            t = 0f;
            while (t < glideToLedgeDuration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / glideToLedgeDuration);
                float e = u * u * (3f - 2f * u);
                player.SetCutsceneCameraOverride(Vector3.Lerp(startPos, ledgePos, e), Quaternion.Slerp(startRot, downRot, e), Mathf.Lerp(baseFov, abyssFov, e));
                yield return null;
            }

            // 5. [SLOW] Heavy lingering vertigo stare DOWN into pitch-black lower void
            ProceduralAudioBank.PlayVentRelease(ledgePos + Vector3.down * 4f);
            t = 0f;
            while (t < stareDownDuration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / stareDownDuration);
                float breath = Mathf.Sin(u * Mathf.PI);
                Vector3 sway = new Vector3(Mathf.Sin(t * 1.4f) * 0.022f, Mathf.Sin(t * 0.95f) * 0.018f, Mathf.Cos(t * 1.1f) * 0.016f);
                Quaternion tilt = Quaternion.Euler(Mathf.Sin(t * 1.7f) * 0.9f + breath * 2.6f, Mathf.Cos(t * 1.2f) * 1.8f, Mathf.Sin(t * 1.5f) * 1.2f);
                player.SetCutsceneCameraOverride(ledgePos + sway, downRot * tilt, abyssFov + breath * 5.0f);
                yield return null;
            }

            // 6. [SLOW] Hypnotic dread tilt STRAIGHT UP revealing the MIRRORED UPPER ABYSS!
            ProceduralAudioBank.PlayPowerDown(ledgePos + Vector3.up * 6f, 0.55f);
            t = 0f;
            while (t < tiltUpDuration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / tiltUpDuration);
                float e = u * u * (3f - 2f * u);
                Vector3 sway = new Vector3(Mathf.Sin(t * 1.25f) * 0.020f, Mathf.Cos(t * 0.9f) * 0.016f, 0f);
                Quaternion rot = Quaternion.Slerp(downRot, upRot, e);
                player.SetCutsceneCameraOverride(ledgePos + sway, rot, Mathf.Lerp(abyssFov, abyssFov + 4f, Mathf.Sin(u * Mathf.PI)));
                yield return null;
            }

            // Brief stunned hold staring straight up into the pitch-black upper shaft
            t = 0f;
            while (t < stareUpHoldDuration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / stareUpHoldDuration);
                Vector3 sway = new Vector3(Mathf.Sin(t * 1.1f) * 0.016f, Mathf.Cos(t * 0.85f) * 0.014f, 0f);
                player.SetCutsceneCameraOverride(ledgePos + sway, upRot, Mathf.Lerp(abyssFov + 4f, abyssFov + 2f, u));
                yield return null;
            }

            // 7. Smoothly return eye-level DOWN on the bottom stairwell landing facing the ascending stairs (no upward drift!)
            Vector3 endPlayerWorld = GetEndPlayerWorldPos();
            Vector3 endCamPos = endPlayerWorld + Vector3.up * 1.62f;
            float worldEndYaw = rootYaw + endYawDeg;
            Quaternion endCamRot = Quaternion.Euler(-endPitchDeg, worldEndYaw, 0f);

            t = 0f;
            while (t < panToLandingDuration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / panToLandingDuration);
                float e = u * u * (3f - 2f * u);
                player.SetCutsceneCameraOverride(
                    Vector3.Lerp(ledgePos, endCamPos, e),
                    Quaternion.Slerp(upRot, endCamRot, e),
                    Mathf.Lerp(abyssFov + 2f, baseFov, e));
                yield return null;
            }

            vm?.SetAbyssStarePose(false);
            player.ReleaseCutsceneCamera(endPlayerWorld, worldEndYaw, -endPitchDeg, baseFov);
            glm?.Flashlight?.SetInputEnabled(true);
            glm?.Interactor?.SetInteractionEnabled(true);
            glm?.FogSystem?.SetCutscenePaused(false);
            kickDoor?.MarkCutsceneFinished();
            _playing = false;
        }

        /// <summary>
        /// After the Floor 13 Exit Stairs fire door slams shut on the Weeping Angel, she pounds
        /// heavily on the sealed steel door several times at unsettling random 2-4 second intervals!
        /// </summary>
        private IEnumerator SealedDoorPoundingRoutine(ExitStairsKickOpen kickDoor, Vector3 doorWorldPos)
        {
            int poundCount = Random.Range(5, 8); // 5 to 7 heavy bangs
            Vector3 sfxPos = doorWorldPos + Vector3.right * 0.30f;

            for (int i = 0; i < poundCount; i++)
            {
                yield return new WaitForSeconds(Random.Range(2.0f, 4.0f));

                var glm = GameLoopManager.Instance;
                if (glm == null || glm.IsInMainMenu || glm.CurrentFloor == null || glm.CurrentFloor.floorId != "floor_13")
                    yield break;
                if (kickDoor == null || !kickDoor.IsSealedShut)
                    yield break;

                // Heavy pounding audio (Freesound #244421 + metallic slam + latch rattle)
                float vol = Random.Range(0.72f, 0.90f);
                ProceduralAudioBank.PlayDoorImpactCrash(sfxPos, vol);
                ProceduralAudioBank.PlayDoor(doorWorldPos, opening: false);
                ProceduralAudioBank.PlayLockedRattle(doorWorldPos);

                // Subtle distance-attenuated camera jolt if player is standing near the stairwell landing
                if (glm.Player != null && !glm.Player.IsInCutscene)
                {
                    float dist = Vector3.Distance(glm.Player.transform.position, doorWorldPos);
                    if (dist < 7.5f)
                    {
                        float jolt = Mathf.Lerp(0.022f, 0.006f, Mathf.Clamp01(dist / 7.5f));
                        glm.Player.TriggerCameraImpactShake(jolt, 0.18f);
                    }
                }

                // Quick physical shudder on the sealed steel door leaf (stays 100% locked/sealed!)
                float[] angles = { 0f, -2.6f, 0.4f, -1.1f, 0f };
                float[] segDurs = { 0.035f, 0.045f, 0.040f, 0.040f };
                for (int s = 0; s < segDurs.Length; s++)
                {
                    float t = 0f;
                    while (t < segDurs[s])
                    {
                        t += Time.deltaTime;
                        kickDoor.SetDoorAngleImmediate(Mathf.Lerp(angles[s], angles[s + 1], Mathf.Clamp01(t / segDurs[s])));
                        yield return null;
                    }
                }
                kickDoor.SetDoorAngleImmediate(0f);
            }

            _doorPoundingRoutine = null;
        }
    }
}

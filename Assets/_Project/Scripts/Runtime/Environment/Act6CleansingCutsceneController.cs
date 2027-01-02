using System.Collections;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// First-person Cleansing Beam Cutscene Controller on Floor_Act6_Cleansing:
    ///   Matches BlenderSource/Act6_Cutscene_CleansingBeam.blend beat-for-beat:
    ///     1. Triggered when player approaches the Cleansing Chamber concentric circle (Z >= 239.0m).
    ///     2. Locks movement, glides player into circle approach, pitches view upward toward Ceiling Purge Emitter.
    ///     3. Fires 4 glowing cyan-white relay laser beams from the 4 Relay Prisms into the overhead emitter
    ///        while raising the player's real left hand (Anim_FPS_CleansingShield_Raise) to shield their eyes.
    ///     4. Slams down the vertical Cleansing Purge Beam (core + SHD-04A sheath + 4 ascending energy rings +
    ///        zero-leak downward Spot + camera shake) and surges into pure-white flashout.
    ///     5. At full whiteout peak, seamlessly teleports the player to Floor_Act6_Farewell where the whiteout
    ///        clears and the left hand lowers to reveal Limbus beside the purified open LUX Light Elevator.
    /// </summary>
    public class Act6CleansingCutsceneController : MonoBehaviour
    {
        [Header("Trigger Zone (Local Space of Floor_Act6_Cleansing)")]
        [SerializeField] private float triggerRadius = 1.65f;
        [SerializeField] private Vector3 circleCenterLocal = new Vector3(0f, 0f, 241.5f);
        [SerializeField] private Vector3 playerHoldLocal = new Vector3(0f, 0.05f, 241.5f);
        [SerializeField] private string nextFarewellFloorId = "act6_farewell";

        [Header("Cleansing FX References")]
        [SerializeField] private Transform[] relayLasers;
        [SerializeField] private Transform beamCore;
        [SerializeField] private Transform beamSheath;
        [SerializeField] private Transform[] purgeRings;
        [SerializeField] private Light beamSpotLight;

        [Header("Audio (Optional)")]
        [SerializeField] private AudioClip chargeClip;
        [SerializeField] private AudioClip beamImpactClip;
        [SerializeField] private AudioClip chimeClip;

        public bool HasTriggered { get; private set; }
        public bool IsPlaying { get; private set; }
        public bool IsCompleted { get; private set; }

        private Coroutine _routine;
        private PlayerController _activePlayer;

        public void Configure(
            Transform[] lasers, Transform core, Transform sheath, Transform[] rings, Light spotLight,
            AudioClip charge, AudioClip impact, AudioClip chime)
        {
            relayLasers = lasers;
            beamCore = core;
            beamSheath = sheath;
            purgeRings = rings;
            beamSpotLight = spotLight;
            chargeClip = charge;
            beamImpactClip = impact;
            chimeClip = chime;
        }

        private void Awake()
        {
            SetAllFxHidden();
        }

        private void OnDisable()
        {
            if (_routine != null)
            {
                StopCoroutine(_routine);
                _routine = null;
            }
            if (IsPlaying && _activePlayer != null)
            {
                Vector3 pos = _activePlayer.transform.position;
                float yaw = _activePlayer.transform.eulerAngles.y;
                _activePlayer.ReleaseCutsceneCamera(pos, yaw, 0f);
                _activePlayer.SetInputEnabled(true);
                _activePlayer = null;
            }
            IsPlaying = false;
        }

        private void SetAllFxHidden()
        {
            if (relayLasers != null)
            {
                foreach (var l in relayLasers)
                    if (l != null) l.gameObject.SetActive(false);
            }
            if (beamCore != null) beamCore.gameObject.SetActive(false);
            if (beamSheath != null) beamSheath.gameObject.SetActive(false);
            if (purgeRings != null)
            {
                foreach (var r in purgeRings)
                    if (r != null) r.gameObject.SetActive(false);
            }
            if (beamSpotLight != null)
            {
                beamSpotLight.enabled = false;
                beamSpotLight.intensity = 0f;
            }
        }

        private void Update()
        {
            if (HasTriggered || IsPlaying) return;

            var glm = GameLoopManager.Instance;
            var player = glm != null ? glm.Player : null;
            if (player == null || player.IsInCutscene) return;

            Vector3 localPos = transform.InverseTransformPoint(player.transform.position);
            Vector2 deltaXZ = new Vector2(localPos.x - circleCenterLocal.x, localPos.z - circleCenterLocal.z);
            if (deltaXZ.sqrMagnitude <= triggerRadius * triggerRadius)
            {
                TriggerCutscene(player);
            }
        }

        public bool TriggerCutscene(PlayerController playerOverride = null)
        {
            if (HasTriggered) return false;
            var player = playerOverride ?? (GameLoopManager.Instance != null ? GameLoopManager.Instance.Player : null);
            if (player == null) return false;

            HasTriggered = true;
            IsPlaying = true;
            _activePlayer = player;
            _routine = StartCoroutine(CleansingCutsceneRoutine(player));
            return true;
        }

        private IEnumerator CleansingCutsceneRoutine(PlayerController player)
        {
            player.SetInputEnabled(false);

            Vector3 startPlayerPos = player.transform.position;
            Vector3 targetPlayerPos = transform.TransformPoint(playerHoldLocal);
            Vector3 camStartPos = player.PlayerCamera != null
                ? player.PlayerCamera.transform.position
                : startPlayerPos + Vector3.up * 1.62f;
            Quaternion camStartRot = player.PlayerCamera != null
                ? player.PlayerCamera.transform.rotation
                : player.transform.rotation;

            Vector3 camHoldPos = targetPlayerPos + Vector3.up * 1.62f;
            Vector3 emitterWorld = transform.TransformPoint(circleCenterLocal + Vector3.up * 5.65f);
            // Standing dead-center under the overhead emitter: look steeply upward (-58 deg -> -74 deg) facing +Z
            // so all 4 symmetric prism relays & the descending vertical Purge Beam surround the player cleanly!
            Quaternion camLookUpRot = transform.rotation * Quaternion.Euler(-58f, 0f, 0f);
            Quaternion camLookPeakRot = transform.rotation * Quaternion.Euler(-74f, 0f, 0f);

            // -----------------------------------------------------------------
            // PHASE 1 (0.00 - 0.85s): Center player on the pad & look straight up at overhead emitter
            // -----------------------------------------------------------------
            if (CoreLoopHUD.Instance != null)
            {
                CoreLoopHUD.Instance.ShowCutsceneSubtitle(
                    "LIMBUS",
                    "Hold still. I'll take it off you.",
                    new Color(0.96f, 0.99f, 1.0f, 1f));
            }
            PlayOneShotAt(chimeClip, emitterWorld, 0.58f, 0.92f);

            float p1Dur = 0.85f;
            float t = 0f;
            while (t < p1Dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / p1Dur);
                float e = u * u * (3f - 2f * u);
                Vector3 pos = Vector3.Lerp(camStartPos, camHoldPos, e);
                Quaternion rot = Quaternion.Slerp(camStartRot, camLookUpRot, e);
                player.SetCutsceneCameraOverride(pos, rot, Mathf.Lerp(player.DefaultFov, 64f, e));
                yield return null;
            }

            // -----------------------------------------------------------------
            // PHASE 2 (0.85 - 2.35s): 4 Prism Relay Lasers charge overhead emitter
            // -----------------------------------------------------------------
            PlayOneShotAt(chargeClip, emitterWorld, 0.62f, 1.08f);

            if (relayLasers != null)
            {
                foreach (var l in relayLasers)
                    if (l != null) l.gameObject.SetActive(true);
            }

            float p2Dur = 1.50f;
            t = 0f;
            while (t < p2Dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / p2Dur);
                float e = u * u * (3f - 2f * u);

                if (relayLasers != null)
                {
                    float width = Mathf.Lerp(0.012f, 0.055f, e);
                    foreach (var l in relayLasers)
                    {
                        if (l == null) continue;
                        Vector3 sc = l.localScale;
                        l.localScale = new Vector3(width, sc.y, width);
                    }
                }

                // Subtle anticipation tremor + tilt steeper up into the charging emitter overhead
                float microShake = u * 0.008f;
                Vector3 jitter = new Vector3(
                    Mathf.Sin(Time.time * 38f) * microShake,
                    Mathf.Cos(Time.time * 43f) * microShake,
                    0f);
                player.SetCutsceneCameraOverride(
                    camHoldPos + jitter,
                    Quaternion.Slerp(camLookUpRot, camLookPeakRot, e),
                    Mathf.Lerp(64f, 68f, e));
                yield return null;
            }

            // -----------------------------------------------------------------
            // PHASE 3 (2.35 - 4.55s): VERTICAL PURGE BEAM ENVELOPS PLAYER AT CENTER + WHITEOUT!
            // -----------------------------------------------------------------
            PlayOneShotAt(beamImpactClip, transform.TransformPoint(circleCenterLocal + Vector3.up * 2f), 0.78f, 0.90f);
            player.TriggerCameraImpactShake(0.032f, 0.75f);

            if (beamCore != null) beamCore.gameObject.SetActive(true);
            if (beamSheath != null) beamSheath.gameObject.SetActive(true);
            if (purgeRings != null)
            {
                foreach (var r in purgeRings)
                    if (r != null) r.gameObject.SetActive(true);
            }
            if (beamSpotLight != null) beamSpotLight.enabled = true;

            Quaternion impactLook = camLookPeakRot;
            float p3Dur = 2.20f;
            t = 0f;
            while (t < p3Dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / p3Dur);
                float slam = Mathf.Clamp01(u / 0.16f); // Fast 0.35s slam-in
                float slamEase = 1f - Mathf.Pow(1f - slam, 3f);

                // Beam column slams down & envelopes the player cleanly from inside (Cull Off SHD-04A!)
                float coreRadius = Mathf.Lerp(0.85f, 1.55f, slamEase) + Mathf.Pow(u, 2.0f) * 0.75f;
                if (beamCore != null)
                    beamCore.localScale = new Vector3(coreRadius, 3.05f, coreRadius);

                float sheathRadius = coreRadius * 1.65f;
                if (beamSheath != null)
                    beamSheath.localScale = new Vector3(sheathRadius, 3.05f, sheathRadius);

                // Radiant energy halo rings cascading rapidly around the player inside the beam
                if (purgeRings != null)
                {
                    for (int i = 0; i < purgeRings.Length; i++)
                    {
                        var r = purgeRings[i];
                        if (r == null) continue;
                        float phase = (u * 1.45f + i * 0.25f) % 1f;
                        float ry = Mathf.Lerp(5.20f, 0.25f, phase); // Slamming DOWN from overhead emitter!
                        float rr = Mathf.Lerp(1.35f, 2.45f, phase);
                        r.localPosition = new Vector3(circleCenterLocal.x, ry, circleCenterLocal.z);
                        r.localScale = new Vector3(rr, 0.08f, rr);
                    }
                }

                // Bright zero-leak downward Spot light pulsing with the beam
                if (beamSpotLight != null)
                    beamSpotLight.intensity = Mathf.Lerp(28f, 120f, slamEase) + Mathf.Sin(Time.time * 28f) * 12f;

                // Camera impact vibration tapering smoothly into weightless whiteout
                float shakeAmp = Mathf.Lerp(0.028f, 0.008f, u);
                Vector3 jitter = new Vector3(
                    Mathf.Sin(Time.time * 47f) * shakeAmp,
                    Mathf.Cos(Time.time * 53f) * shakeAmp,
                    0f);
                player.SetCutsceneCameraOverride(
                    camHoldPos + jitter,
                    impactLook,
                    Mathf.Lerp(67f, 74f, u));

                // Pure-white flashout ramp starting halfway through beam impact (u = 0.42 -> 0.94)
                if (CoreLoopHUD.Instance != null)
                {
                    float flashU = Mathf.Clamp01((u - 0.42f) / 0.52f);
                    float flashEase = flashU * flashU * (3f - 2f * flashU);
                    CoreLoopHUD.Instance.SetWhiteFlashAlpha(flashEase);
                }

                yield return null;
            }

            if (CoreLoopHUD.Instance != null)
            {
                CoreLoopHUD.Instance.SetWhiteFlashAlpha(1f);
                CoreLoopHUD.Instance.HideCutsceneSubtitle();
            }

            // -----------------------------------------------------------------
            // PHASE 4: SEAMLESS WHITEOUT TELEPORT SWAP TO ACT 6 FAREWELL FLOOR!
            // -----------------------------------------------------------------
            yield return new WaitForSeconds(0.18f);

            var glm = GameLoopManager.Instance;
            int farewellIdx = -1;
            if (glm != null && glm.FloorSequence != null)
            {
                for (int i = 0; i < glm.FloorSequence.Count; i++)
                {
                    var d = glm.FloorSequence[i];
                    if (d != null && d.floorId == nextFarewellFloorId)
                    {
                        farewellIdx = i;
                        break;
                    }
                }
            }

            IsPlaying = false;
            IsCompleted = true;
            _activePlayer = null;
            _routine = null;

            if (farewellIdx >= 0 && glm != null)
            {
                Act6FarewellController.PendingArrivalFromCleansingBeam = true;
                glm.JumpToFloorPreview(farewellIdx, keepCursorUnlocked: false);
            }
            else
            {
                // Safety fallback if Farewell floor is not wired yet
                player.ReleaseCutsceneCamera(targetPlayerPos, 0f, 0f, player.DefaultFov);
                player.SetInputEnabled(true);
                if (CoreLoopHUD.Instance != null)
                    StartCoroutine(CoreLoopHUD.Instance.FadeWhiteFlashRoutine(0f, 1.2f));
                SetAllFxHidden();
            }
        }

        private static void PlayOneShotAt(AudioClip clip, Vector3 pos, float volume, float pitch)
        {
            if (clip == null) return;
            var go = new GameObject("Act6_CleansingCutSFX");
            go.transform.position = pos;
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.volume = volume;
            src.pitch = pitch;
            src.spatialBlend = 0.2f;
            src.Play();
            Destroy(go, clip.length / Mathf.Max(0.1f, pitch) + 0.1f);
        }
    }
}

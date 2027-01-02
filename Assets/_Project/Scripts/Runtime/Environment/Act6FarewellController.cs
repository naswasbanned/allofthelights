using System.Collections;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Act 6 · F3 (Limbus Farewell & Purified Light Elevator Floor):
    ///   - Limitless pure-white horizon where the player arrives directly from the Cleansing Purge Beam whiteout.
    ///   - If arriving via Cleansing teleport (PendingArrivalFromCleansingBeam == true), seamlessly clears the
    ///     full-screen pure-white flash while lowering the player's left hand (Anim_FPS_CleansingShield_Lower)
    ///     to reveal Limbus standing calmly beside the unlocked, purified open Light Elevator (LUX).
    ///   - Plays Limbus's calm farewell dialogue, then lets the player step freely into the open Light Elevator.
    ///   - Stepping inside the Light Elevator slides the doors shut with elevator ding, subtle ride shake,
    ///     and cleanly concludes Act 6 (or hands off to the next floor in FloorSequence).
    /// </summary>
    public class Act6FarewellController : MonoBehaviour
    {
        public static bool PendingArrivalFromCleansingBeam;

        [Header("Purified Light Lift (LUX — Initially Wide Open)")]
        [SerializeField] private Transform lightDoorLeft;
        [SerializeField] private Transform lightDoorRight;
        [SerializeField] private Collider lightDoorLeftCollider;
        [SerializeField] private Collider lightDoorRightCollider;
        [SerializeField] private Light lightCabinLight;

        [Header("Limbus Farewell Actor")]
        [SerializeField] private GameObject limbusRoot;

        [Header("Audio (Optional)")]
        [SerializeField] private AudioClip liftDingClip;
        [SerializeField] private AudioClip doorSlideClip;
        [SerializeField] private AudioClip arrivalChimeClip;

        [Header("Boarding Zone (Local Space of Floor_Act6_Farewell)")]
        [SerializeField] private Vector3 liftCabinCenter = new Vector3(0.62f, 0f, 5.40f);
        [SerializeField] private float boardMinZ = 4.45f;
        [SerializeField] private float boardMaxZ = 6.90f;
        [SerializeField] private float boardHalfWidth = 1.25f;

        private const float DoorOpenZ = 1.26f;
        private const float DoorClosedZ = 0.505f;

        public bool IsArrivalSequencePlaying { get; private set; }
        public bool IsArrivalCompleted { get; private set; }
        public bool IsBoardingLightLift { get; private set; }
        public bool IsLightLiftOpen { get; private set; } = true;

        private Coroutine _activeRoutine;
        private PlayerController _activePlayer;

        public void Configure(
            Transform doorL, Transform doorR, Collider colL, Collider colR, Light cabinSpot,
            GameObject limbus, AudioClip dingClip, AudioClip slideClip, AudioClip chimeClip)
        {
            lightDoorLeft = doorL;
            lightDoorRight = doorR;
            lightDoorLeftCollider = colL;
            lightDoorRightCollider = colR;
            lightCabinLight = cabinSpot;
            limbusRoot = limbus;
            liftDingClip = dingClip;
            doorSlideClip = slideClip;
            arrivalChimeClip = chimeClip;
        }

        private void Awake()
        {
            // Light Lift (LUX) starts wide open, purified, warm-lit & ready for boarding!
            SetDoorPositions(DoorOpenZ);
            SetDoorColliders(false);
            if (lightCabinLight != null) lightCabinLight.enabled = true;
            IsLightLiftOpen = true;
            if (limbusRoot != null) limbusRoot.SetActive(true);
        }

        private void Start()
        {
            if (PendingArrivalFromCleansingBeam)
            {
                PendingArrivalFromCleansingBeam = false;
                var glm = GameLoopManager.Instance;
                var player = glm != null ? glm.Player : null;
                if (player != null)
                {
                    _activePlayer = player;
                    _activeRoutine = StartCoroutine(AwakenFromCleansingRoutine(player));
                    return;
                }
            }

            // Direct admin floor jump fallback: ensure no stale whiteout remains
            if (CoreLoopHUD.Instance != null)
                CoreLoopHUD.Instance.SetWhiteFlashAlpha(0f);
            IsArrivalCompleted = true;
        }

        private void OnDisable()
        {
            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
                _activeRoutine = null;
            }
            if (IsArrivalSequencePlaying && _activePlayer != null)
            {
                Vector3 pos = _activePlayer.transform.position;
                float yaw = _activePlayer.transform.eulerAngles.y;
                _activePlayer.ReleaseCutsceneCamera(pos, yaw, 0f);
                _activePlayer.SetInputEnabled(true);
                _activePlayer = null;
            }
            IsArrivalSequencePlaying = false;
            if (CoreLoopHUD.Instance != null)
            {
                CoreLoopHUD.Instance.SetWhiteFlashAlpha(0f);
                CoreLoopHUD.Instance.HideCutsceneSubtitle();
            }
        }

        private IEnumerator AwakenFromCleansingRoutine(PlayerController player)
        {
            IsArrivalSequencePlaying = true;
            player.SetInputEnabled(false);

            Vector3 spawnWorld = transform.TransformPoint(new Vector3(0f, 0.05f, 0f));
            Vector3 eyePos = spawnWorld + Vector3.up * 1.62f;

            // Keep camera steady on the exact reveal composition (Limbus left-third, open LUX Light Lift right-center)
            Quaternion startRot = Quaternion.Euler(-4f, 0f, 0f);
            Quaternion endRot = Quaternion.Euler(0f, 0f, 0f);
            player.SetCutsceneCameraOverride(eyePos, startRot, player.DefaultFov);

            if (CoreLoopHUD.Instance != null)
                CoreLoopHUD.Instance.SetWhiteFlashAlpha(1f);

            // Brief pure-white breath, then smoothly clear whiteout to reveal Limbus & open LUX Light Lift
            yield return new WaitForSeconds(0.22f);

            PlayOneShotAt(arrivalChimeClip, transform.TransformPoint(liftCabinCenter), 0.55f, 1.06f);

            float fadeDur = 1.45f;
            float elapsed = 0f;
            while (elapsed < fadeDur)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / fadeDur);
                float eased = u * u * (3f - 2f * u);
                if (CoreLoopHUD.Instance != null)
                    CoreLoopHUD.Instance.SetWhiteFlashAlpha(1f - eased);
                player.SetCutsceneCameraOverride(eyePos, Quaternion.Slerp(startRot, endRot, eased), player.DefaultFov);
                yield return null;
            }

            if (CoreLoopHUD.Instance != null)
                CoreLoopHUD.Instance.SetWhiteFlashAlpha(0f);

            // Hold briefly as the left hand finishes lowering onto Limbus + purified LUX Lift
            yield return new WaitForSeconds(0.55f);

            if (CoreLoopHUD.Instance != null)
            {
                CoreLoopHUD.Instance.ShowCutsceneSubtitle(
                    "LIMBUS",
                    "It's off you. Upstairs will take you now — step into the Light.",
                    new Color(0.95f, 0.99f, 1.0f, 1f));
            }

            // Smoothly release camera and input so the player can pause with Limbus or walk into the LUX Light Lift!
            player.ReleaseCutsceneCamera(spawnWorld, 0f, 0f, player.DefaultFov);
            player.SetInputEnabled(true);
            IsArrivalSequencePlaying = false;
            IsArrivalCompleted = true;
            _activePlayer = null;
            _activeRoutine = null;

            yield return new WaitForSeconds(5.2f);
            if (!IsBoardingLightLift && CoreLoopHUD.Instance != null)
            {
                CoreLoopHUD.Instance.ShowCutsceneSubtitle(
                    "LIMBUS",
                    "Don't look back when the doors close. Goodbye.",
                    new Color(0.90f, 0.96f, 1.0f, 1f));
                yield return new WaitForSeconds(4.2f);
                if (!IsBoardingLightLift && CoreLoopHUD.Instance != null)
                    CoreLoopHUD.Instance.HideCutsceneSubtitle();
            }
        }

        private void Update()
        {
            if (!IsArrivalCompleted || IsArrivalSequencePlaying || IsBoardingLightLift || !IsLightLiftOpen) return;

            var glm = GameLoopManager.Instance;
            var player = glm != null ? glm.Player : null;
            if (player == null || player.IsInCutscene) return;

            Vector3 localPos = transform.InverseTransformPoint(player.transform.position);
            if (localPos.z >= boardMinZ && localPos.z <= boardMaxZ &&
                Mathf.Abs(localPos.x - liftCabinCenter.x) <= boardHalfWidth)
            {
                IsBoardingLightLift = true;
                _activePlayer = player;
                _activeRoutine = StartCoroutine(BoardPurifiedLightLiftRoutine(player));
            }
        }

        private IEnumerator BoardPurifiedLightLiftRoutine(PlayerController player)
        {
            player.SetInputEnabled(false);

            Vector3 liftPos = transform.TransformPoint(liftCabinCenter + Vector3.up * 1.8f);
            PlayOneShotAt(liftDingClip, liftPos, 0.72f, 1.04f);
            PlayOneShotAt(doorSlideClip, liftPos, 0.62f, 0.98f);

            // Slide purified Light Lift doors smoothly shut
            float dur = 0.95f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                float eased = u * u * (3f - 2f * u);
                SetDoorPositions(Mathf.Lerp(DoorOpenZ, DoorClosedZ, eased));
                yield return null;
            }
            SetDoorPositions(DoorClosedZ);
            SetDoorColliders(true);
            IsLightLiftOpen = false;

            if (CoreLoopHUD.Instance != null)
            {
                CoreLoopHUD.Instance.ShowCutsceneSubtitle(
                    "LIMBUS",
                    "Ascend. Let the Light finish what I couldn't.",
                    new Color(0.95f, 0.99f, 1.0f, 1f));
            }

            player.SetRideShake(0.009f);
            yield return new WaitForSeconds(1.8f);

            if (CoreLoopHUD.Instance != null)
                yield return CoreLoopHUD.Instance.FadeWhiteFlashRoutine(1f, 1.15f);

            player.SetRideShake(0f);

            // Advance to next floor in sequence if present; otherwise gently release back on Farewell Floor
            var glm = GameLoopManager.Instance;
            int nextIdx = -1;
            if (glm != null && glm.FloorSequence != null)
            {
                for (int i = 0; i < glm.FloorSequence.Count; i++)
                {
                    var d = glm.FloorSequence[i];
                    if (d != null && d.floorId == "act6_farewell" && i + 1 < glm.FloorSequence.Count)
                    {
                        nextIdx = i + 1;
                        break;
                    }
                }
            }

            if (CoreLoopHUD.Instance != null)
                CoreLoopHUD.Instance.HideCutsceneSubtitle();

            _activePlayer = null;
            _activeRoutine = null;
            player.SetInputEnabled(true);

            if (nextIdx >= 0 && glm != null)
            {
                glm.JumpToFloorPreview(nextIdx, keepCursorUnlocked: false);
                if (CoreLoopHUD.Instance != null)
                    CoreLoopHUD.Instance.SetWhiteFlashAlpha(0f);
            }
            else
            {
                // Act 6 currently concludes at the Light Lift ascent — fade back smoothly & reopen doors for replayability
                if (CoreLoopHUD.Instance != null)
                {
                    CoreLoopHUD.Instance.ShowCutsceneSubtitle(
                        "ACT VI COMPLETE",
                        "You stepped into the Light Elevator. (Act VII coming next)",
                        new Color(0.65f, 1.0f, 0.85f, 1f));
                }
                yield return new WaitForSeconds(2.4f);
                if (CoreLoopHUD.Instance != null)
                {
                    yield return CoreLoopHUD.Instance.FadeWhiteFlashRoutine(0f, 0.9f);
                    CoreLoopHUD.Instance.HideCutsceneSubtitle();
                }
                SetDoorPositions(DoorOpenZ);
                SetDoorColliders(false);
                IsLightLiftOpen = true;
                IsBoardingLightLift = false;
            }
        }

        private void SetDoorPositions(float zOffset)
        {
            if (lightDoorLeft != null)
            {
                Vector3 p = lightDoorLeft.localPosition;
                p.z = -zOffset;
                lightDoorLeft.localPosition = p;
            }
            if (lightDoorRight != null)
            {
                Vector3 p = lightDoorRight.localPosition;
                p.z = zOffset;
                lightDoorRight.localPosition = p;
            }
        }

        private void SetDoorColliders(bool enabled)
        {
            if (lightDoorLeftCollider != null) lightDoorLeftCollider.enabled = enabled;
            if (lightDoorRightCollider != null) lightDoorRightCollider.enabled = enabled;
        }

        private static void PlayOneShotAt(AudioClip clip, Vector3 pos, float volume, float pitch)
        {
            if (clip == null) return;
            var go = new GameObject("Act6_FarewellSFX");
            go.transform.position = pos;
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.volume = volume;
            src.pitch = pitch;
            src.spatialBlend = 0.25f;
            src.Play();
            Destroy(go, clip.length / Mathf.Max(0.1f, pitch) + 0.1f);
        }
    }
}

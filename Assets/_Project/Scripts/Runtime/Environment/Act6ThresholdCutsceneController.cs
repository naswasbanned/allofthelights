using System.Collections;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Act 6 Threshold Cutscene & Dual-Lift State Controller:
    ///   - Initial state: ONLY Dark Lift (NOX) is open; Light Lift (LUX) is sealed behind red CONTAMINATED plate; Limbus is hidden.
    ///   - When the player approaches Dark Lift (NOX), a Dual-Polarity Vertical Seam tears open at the left jamb and Limbus
    ///     materializes to bar the doorway ("Stop. You spent all night feeding that door. At least see the other half first.").
    ///   - The player turns 180 deg to look back at Light Lift (LUX). While the player's back is turned, Limbus silently vanishes
    ///     and Dark Lift (NOX) slides shut.
    ///   - Light Lift (LUX) clears its CONTAMINATED plate, illuminates its cabin, and slides OPEN in front of the player.
    ///   - The player turns back 180 deg toward NOX, realizes Limbus is completely gone (double-take left/right), and regains
    ///     full control to cross into the unlocked Light Lift (LUX).
    /// </summary>
    public class Act6ThresholdCutsceneController : MonoBehaviour
    {
        [Header("Dark Lift (NOX — Initially Open, Closes Off-Camera)")]
        [SerializeField] private Transform darkDoorLeft;
        [SerializeField] private Transform darkDoorRight;
        [SerializeField] private Collider darkDoorLeftCollider;
        [SerializeField] private Collider darkDoorRightCollider;
        [SerializeField] private Light darkCabinLight;

        [Header("Light Lift (LUX — Initially Sealed, Opens After Limbus Appears)")]
        [SerializeField] private Transform lightDoorLeft;
        [SerializeField] private Transform lightDoorRight;
        [SerializeField] private Collider lightDoorLeftCollider;
        [SerializeField] private Collider lightDoorRightCollider;
        [SerializeField] private GameObject lightContaminatedPlate;
        [SerializeField] private Renderer lightLanternRenderer;
        [SerializeField] private Renderer lightCallRingRenderer;
        [SerializeField] private Material lightLanternOpenMaterial;
        [SerializeField] private Light lightCabinLight;

        [Header("Limbus & Dual-Polarity Vertical Seam VFX")]
        [SerializeField] private GameObject limbusRoot;
        [SerializeField] private GameObject seamDarkTear;
        [SerializeField] private GameObject seamLightCore;
        [SerializeField] private GameObject seamFloorPulse;

        [Header("Audio (Optional)")]
        [SerializeField] private AudioClip liftDingClip;
        [SerializeField] private AudioClip doorSlideClip;

        [Header("Trigger & Geometry")]
        [SerializeField] private Vector3 darkLiftApproachCenter = new Vector3(0f, 0f, 5.70f);
        [SerializeField] private float approachTriggerHalfWidth = 2.40f;
        [SerializeField] private float approachTriggerMinZ = 4.95f;
        [SerializeField] private float approachTriggerMaxZ = 8.40f;
        [SerializeField] private string nextCleansingFloorId = "act6_cleansing";

        private const float DoorOpenZ = 1.26f;
        private const float DoorClosedZ = 0.505f;

        public bool HasTriggered { get; private set; }
        public bool IsPlaying { get; private set; }
        public bool IsCompleted { get; private set; }
        public bool IsBoardingLightLift { get; private set; }
        public bool IsDarkLiftOpen { get; private set; }
        public bool IsLightLiftOpen { get; private set; }
        public bool IsLimbusVisible => limbusRoot != null && limbusRoot.activeInHierarchy;

        private Coroutine _cutsceneRoutine;
        private PlayerController _activePlayer;

        public void Configure(
            Transform darkL, Transform darkR, Collider darkColL, Collider darkColR, Light darkSpot,
            Transform lightL, Transform lightR, Collider lightColL, Collider lightColR,
            GameObject contaminatedPlate, Renderer lightLantern, Renderer lightCallRing, Material lightLanternOpenMat, Light lightSpot,
            GameObject limbus, GameObject darkTear, GameObject lightCore, GameObject floorPulse,
            AudioClip dingClip, AudioClip slideClip)
        {
            darkDoorLeft = darkL;
            darkDoorRight = darkR;
            darkDoorLeftCollider = darkColL;
            darkDoorRightCollider = darkColR;
            darkCabinLight = darkSpot;

            lightDoorLeft = lightL;
            lightDoorRight = lightR;
            lightDoorLeftCollider = lightColL;
            lightDoorRightCollider = lightColR;
            lightContaminatedPlate = contaminatedPlate;
            lightLanternRenderer = lightLantern;
            lightCallRingRenderer = lightCallRing;
            lightLanternOpenMaterial = lightLanternOpenMat;
            lightCabinLight = lightSpot;

            limbusRoot = limbus;
            seamDarkTear = darkTear;
            seamLightCore = lightCore;
            seamFloorPulse = floorPulse;

            liftDingClip = dingClip;
            doorSlideClip = slideClip;
        }

        private void Awake()
        {
            ApplyInitialState();
        }

        private void OnDisable()
        {
            if (_cutsceneRoutine != null)
            {
                StopCoroutine(_cutsceneRoutine);
                _cutsceneRoutine = null;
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
            if (CoreLoopHUD.Instance != null)
                CoreLoopHUD.Instance.HideCutsceneSubtitle();
        }

        private void ApplyInitialState()
        {
            HasTriggered = false;
            IsPlaying = false;
            IsCompleted = false;

            // Dark Lift (NOX): Initially OPEN so the player must walk toward it!
            SetDoorPositions(darkDoorLeft, darkDoorRight, DoorOpenZ);
            SetDoorColliders(darkDoorLeftCollider, darkDoorRightCollider, false);
            if (darkCabinLight != null) darkCabinLight.enabled = true;
            IsDarkLiftOpen = true;

            // Light Lift (LUX): Initially SEALED SHUT with red CONTAMINATED plate & cabin dark
            SetDoorPositions(lightDoorLeft, lightDoorRight, DoorClosedZ);
            SetDoorColliders(lightDoorLeftCollider, lightDoorRightCollider, true);
            if (lightContaminatedPlate != null) lightContaminatedPlate.SetActive(true);
            if (lightCabinLight != null) lightCabinLight.enabled = false;
            IsLightLiftOpen = false;

            // Limbus & Vertical Seam VFX: Hidden for pure element of surprise!
            if (limbusRoot != null)
            {
                limbusRoot.transform.localScale = Vector3.one;
                limbusRoot.SetActive(false);
            }
            SetSeamActive(false);
        }

        private void Update()
        {
            var glm = GameLoopManager.Instance;
            var player = glm != null ? glm.Player : null;
            if (player == null || player.IsInCutscene) return;

            Vector3 localPos = transform.InverseTransformPoint(player.transform.position);

            // 1. Before cutscene: trigger Limbus intercept when player approaches Dark Lift (NOX)
            if (!HasTriggered && !IsPlaying)
            {
                if (localPos.z >= approachTriggerMinZ && localPos.z <= approachTriggerMaxZ &&
                    Mathf.Abs(localPos.x - darkLiftApproachCenter.x) <= approachTriggerHalfWidth)
                {
                    TriggerCutscene(player);
                }
                return;
            }

            // 2. After cutscene: when player steps inside the unlocked Light Lift (LUX) cabin, ride to Act 6 F2 Cleansing!
            if (IsCompleted && IsLightLiftOpen && !IsBoardingLightLift)
            {
                if (localPos.z <= -7.60f && localPos.z >= -10.50f && Mathf.Abs(localPos.x) <= 1.45f)
                {
                    IsBoardingLightLift = true;
                    _activePlayer = player;
                    _cutsceneRoutine = StartCoroutine(BoardLightLiftToCleansingRoutine(player));
                }
            }
        }

        private IEnumerator BoardLightLiftToCleansingRoutine(PlayerController player)
        {
            player.SetInputEnabled(false);

            Vector3 liftPos = transform.TransformPoint(new Vector3(0f, 1.8f, -8.5f));
            PlayOneShotAt(liftDingClip, liftPos, 0.72f, 1.0f);
            PlayOneShotAt(doorSlideClip, liftPos, 0.60f, 0.96f);

            // Close Light Lift doors behind the player as the ride begins
            yield return AnimateDoors(lightDoorLeft, lightDoorRight, DoorOpenZ, DoorClosedZ, 0.95f, () =>
            {
                SetDoorColliders(lightDoorLeftCollider, lightDoorRightCollider, true);
                IsLightLiftOpen = false;
            });

            if (CoreLoopHUD.Instance != null)
            {
                CoreLoopHUD.Instance.ShowCutsceneSubtitle(
                    "LIMBUS",
                    "A broken breaker. So they sent one guy at midnight to flip every switch by hand. You really didn't question that?",
                    new Color(0.92f, 0.96f, 1.0f, 1f));
            }

            player.SetRideShake(0.008f);
            yield return new WaitForSeconds(1.85f);
            player.SetRideShake(0f);

            var glm = GameLoopManager.Instance;
            int targetIdx = -1;
            if (glm != null && glm.FloorSequence != null)
            {
                for (int i = 0; i < glm.FloorSequence.Count; i++)
                {
                    var d = glm.FloorSequence[i];
                    if (d != null && d.floorId == nextCleansingFloorId)
                    {
                        targetIdx = i;
                        break;
                    }
                }
            }

            _activePlayer = null;
            _cutsceneRoutine = null;
            player.SetInputEnabled(true);

            if (targetIdx >= 0 && glm != null)
            {
                glm.JumpToFloorPreview(targetIdx, keepCursorUnlocked: false);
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
            _cutsceneRoutine = StartCoroutine(CutsceneRoutine(player));
            return true;
        }

        private IEnumerator CutsceneRoutine(PlayerController player)
        {
            player.SetInputEnabled(false);

            Transform camTf = player.PlayerCamera != null ? player.PlayerCamera.transform : player.CameraPivot;
            Vector3 startCamPos = camTf != null ? camTf.position : player.transform.position + Vector3.up * 1.62f;
            Quaternion startCamRot = camTf != null ? camTf.rotation : player.transform.rotation;
            float baseFov = player.DefaultFov > 1f ? player.DefaultFov : 72f;

            Vector3 holdCamPos = transform.TransformPoint(new Vector3(-0.18f, 1.62f, 4.90f));
            Vector3 limbusFocus = transform.TransformPoint(new Vector3(-0.56f, 1.56f, 6.62f));
            Vector3 westMidTarget = transform.TransformPoint(new Vector3(-5.00f, 1.60f, 4.80f));
            Vector3 lightLiftFocus = transform.TransformPoint(new Vector3(0.00f, 1.72f, -8.50f));
            Vector3 lookLeftVoid = transform.TransformPoint(new Vector3(-3.00f, 1.56f, 6.40f));
            Vector3 lookRightVoid = transform.TransformPoint(new Vector3(2.40f, 1.56f, 6.40f));
            Vector3 darkCenterFocus = transform.TransformPoint(new Vector3(0.00f, 1.60f, 7.40f));

            Quaternion rotLimbus = Quaternion.LookRotation((limbusFocus - holdCamPos).normalized, Vector3.up);
            Quaternion rotWest = Quaternion.LookRotation((westMidTarget - holdCamPos).normalized, Vector3.up);
            Quaternion rotLight = Quaternion.LookRotation((lightLiftFocus - holdCamPos).normalized, Vector3.up);
            Quaternion rotLeftVoid = Quaternion.LookRotation((lookLeftVoid - holdCamPos).normalized, Vector3.up);
            Quaternion rotRightVoid = Quaternion.LookRotation((lookRightVoid - holdCamPos).normalized, Vector3.up);
            Quaternion rotDarkCenter = Quaternion.LookRotation((darkCenterFocus - holdCamPos).normalized, Vector3.up);

            // -----------------------------------------------------------------
            // BEAT 1 (0.00s - 0.58s): Vertical Seam tears open + Limbus materializes blocking NOX!
            // -----------------------------------------------------------------
            SetSeamActive(true);
            PlayOneShotAt(liftDingClip, transform.TransformPoint(new Vector3(-0.82f, 1.4f, 6.62f)), 0.45f, 0.72f);
            player.TriggerCameraImpactShake(0.016f, 0.24f);

            bool limbusSpawned = false;
            float t = 0f;
            const float entryDur = 0.58f;
            while (t < entryDur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / entryDur);
                float smooth = SmoothStep(u);

                // Animate Dual-Polarity Vertical Seam opening & snapping shut around Limbus
                UpdateSeamAnimation(u);

                // Limbus materializes cleanly out of the Vertical Seam slit at u >= 0.28
                if (!limbusSpawned && u >= 0.28f && limbusRoot != null)
                {
                    limbusSpawned = true;
                    limbusRoot.SetActive(true);
                    limbusRoot.transform.localScale = new Vector3(0.08f, 1f, 1f);
                    var limbusAnim = limbusRoot.GetComponentInChildren<Animator>(true);
                    if (limbusAnim != null)
                    {
                        limbusAnim.Rebind();
                        limbusAnim.Play("DoorwayBar", 0, 0f);
                        limbusAnim.Update(0f);
                    }
                }
                if (limbusSpawned && limbusRoot != null)
                {
                    float lu = Mathf.Clamp01((u - 0.28f) / 0.36f);
                    float sx = Mathf.Lerp(0.08f, 1f, SmoothStep(lu));
                    limbusRoot.transform.localScale = new Vector3(sx, 1f, 1f);
                }

                Vector3 camPos = Vector3.Lerp(startCamPos, holdCamPos, smooth);
                Quaternion camRot = Quaternion.Slerp(startCamRot, rotLimbus, smooth);
                float fov = Mathf.Lerp(baseFov, baseFov - 4f, Mathf.Sin(u * Mathf.PI));
                player.SetCutsceneCameraOverride(camPos, camRot, fov);
                yield return null;
            }

            if (limbusRoot != null)
            {
                limbusRoot.SetActive(true);
                limbusRoot.transform.localScale = Vector3.one;
            }
            SetSeamActive(false);

            // -----------------------------------------------------------------
            // BEAT 2 (0.58s - 3.18s): Cool Confrontation Hold (LIM-01)
            // -----------------------------------------------------------------
            if (CoreLoopHUD.Instance != null)
            {
                CoreLoopHUD.Instance.ShowCutsceneSubtitle(
                    "LIMBUS",
                    "Stop. You spent all night feeding that door. At least see the other half first.",
                    new Color(0.92f, 0.96f, 1.0f, 1f));
            }

            yield return HoldCamera(player, holdCamPos, rotLimbus, baseFov, 2.55f);

            // -----------------------------------------------------------------
            // BEAT 3 (3.18s - 4.48s): Player Turns 180 deg Over Left Shoulder to Look at Light Lift (LUX)
            //   OFF-CAMERA at mid-turn: Limbus silently vanishes & Dark Lift (NOX) slides SHUT!
            // -----------------------------------------------------------------
            yield return SlerpCamera(player, holdCamPos, rotLimbus, rotWest, baseFov, 0.62f);

            // Player is now facing West (-X) — Limbus is 100% off-camera behind player!
            if (limbusRoot != null) limbusRoot.SetActive(false);
            StartCoroutine(AnimateDoors(darkDoorLeft, darkDoorRight, DoorOpenZ, DoorClosedZ, 1.10f, () =>
            {
                SetDoorColliders(darkDoorLeftCollider, darkDoorRightCollider, true);
                IsDarkLiftOpen = false;
            }));
            PlayOneShotAt(doorSlideClip, transform.TransformPoint(new Vector3(0f, 1.5f, 7.2f)), 0.42f, 0.88f);

            yield return SlerpCamera(player, holdCamPos, rotWest, rotLight, baseFov, 0.66f);

            // -----------------------------------------------------------------
            // BEAT 4 (4.48s - 6.38s): Staring at Light Lift (LUX) -> CONTAMINATED Clears & LUX Opens!
            // -----------------------------------------------------------------
            yield return HoldCamera(player, holdCamPos, rotLight, baseFov, 0.32f);

            // Unlock & open Light Lift (LUX) right in front of the player's eyes!
            if (lightContaminatedPlate != null) lightContaminatedPlate.SetActive(false);
            if (lightLanternOpenMaterial != null)
            {
                if (lightLanternRenderer != null) lightLanternRenderer.sharedMaterial = lightLanternOpenMaterial;
                if (lightCallRingRenderer != null) lightCallRingRenderer.sharedMaterial = lightLanternOpenMaterial;
            }
            if (lightCabinLight != null) lightCabinLight.enabled = true;

            Vector3 lightLiftPos = transform.TransformPoint(new Vector3(0f, 1.8f, -7.2f));
            PlayOneShotAt(liftDingClip, lightLiftPos, 0.70f, 1.08f);
            PlayOneShotAt(doorSlideClip, lightLiftPos, 0.55f, 1.02f);

            yield return AnimateDoorsWithCameraHold(player, holdCamPos, rotLight, baseFov, lightDoorLeft, lightDoorRight, DoorClosedZ, DoorOpenZ, 1.15f);
            SetDoorColliders(lightDoorLeftCollider, lightDoorRightCollider, false);
            IsLightLiftOpen = true;

            yield return HoldCamera(player, holdCamPos, rotLight, baseFov, 0.40f);

            // -----------------------------------------------------------------
            // BEAT 5 (6.38s - 9.20s): Player Turns Back 180 deg -> Realizes Limbus is GONE!
            // -----------------------------------------------------------------
            if (CoreLoopHUD.Instance != null)
                CoreLoopHUD.Instance.HideCutsceneSubtitle();

            yield return SlerpCamera(player, holdCamPos, rotLight, rotWest, baseFov, 0.56f);
            yield return SlerpCamera(player, holdCamPos, rotWest, rotLimbus, baseFov, 0.56f);

            // Stunned pause on empty left jamb & sealed NOX doors
            yield return HoldCamera(player, holdCamPos, rotLimbus, baseFov, 0.34f);

            // Human realization double-take: check LEFT empty expanse, then RIGHT empty expanse, then center
            yield return SlerpCamera(player, holdCamPos, rotLimbus, rotLeftVoid, baseFov, 0.44f);
            yield return SlerpCamera(player, holdCamPos, rotLeftVoid, rotRightVoid, baseFov, 0.50f);
            yield return SlerpCamera(player, holdCamPos, rotRightVoid, rotDarkCenter, baseFov, 0.42f);

            // -----------------------------------------------------------------
            // BEAT 6: Seamless Handback + Recorder Voice Cue
            // -----------------------------------------------------------------
            Vector3 finalPlayerPos = transform.TransformPoint(new Vector3(-0.18f, 0.05f, 4.90f));
            float finalYaw = rotDarkCenter.eulerAngles.y;
            player.ReleaseCutsceneCamera(finalPlayerPos, finalYaw, 0f, baseFov);
            player.SetInputEnabled(true);

            IsPlaying = false;
            IsCompleted = true;
            _activePlayer = null;
            _cutsceneRoutine = null;

            if (CoreLoopHUD.Instance != null)
            {
                CoreLoopHUD.Instance.ShowCutsceneSubtitle(
                    "LIMBUS  ·  RECORDER",
                    "The other door is open now. Take your time.",
                    new Color(0.74f, 0.92f, 1.0f, 1f));
                StartCoroutine(HideSubtitleAfterDelay(4.2f));
            }
        }

        private IEnumerator HideSubtitleAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (CoreLoopHUD.Instance != null)
                CoreLoopHUD.Instance.HideCutsceneSubtitle();
        }

        private void SetSeamActive(bool active)
        {
            if (seamDarkTear != null) seamDarkTear.SetActive(active);
            if (seamLightCore != null) seamLightCore.SetActive(active);
            if (seamFloorPulse != null) seamFloorPulse.SetActive(active);
        }

        private void UpdateSeamAnimation(float u)
        {
            // Sharp snap open (0 -> 0.32), hold peak (0.32 -> 0.62), slice shut (0.62 -> 1.0)
            float openEnv = u < 0.32f
                ? SmoothStep(u / 0.32f)
                : (u < 0.62f ? 1f : 1f - SmoothStep((u - 0.62f) / 0.38f));

            if (seamDarkTear != null)
                seamDarkTear.transform.localScale = new Vector3(Mathf.Lerp(0.01f, 0.78f, openEnv), Mathf.Lerp(0.20f, 2.38f, Mathf.Min(1f, openEnv * 1.4f)), 0.04f);

            if (seamLightCore != null)
                seamLightCore.transform.localScale = new Vector3(Mathf.Lerp(0.005f, 0.24f, openEnv), Mathf.Lerp(0.25f, 2.48f, Mathf.Min(1f, openEnv * 1.5f)), 0.06f);

            if (seamFloorPulse != null)
            {
                float ringScale = Mathf.Lerp(0.18f, 1.75f, SmoothStep(u));
                seamFloorPulse.transform.localScale = new Vector3(ringScale, 0.012f, ringScale);
            }
        }

        private static IEnumerator HoldCamera(PlayerController player, Vector3 pos, Quaternion rot, float fov, float duration)
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                player.SetCutsceneCameraOverride(pos, rot, fov);
                yield return null;
            }
        }

        private static IEnumerator SlerpCamera(PlayerController player, Vector3 pos, Quaternion fromRot, Quaternion toRot, float fov, float duration)
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float u = SmoothStep(Mathf.Clamp01(t / duration));
                player.SetCutsceneCameraOverride(pos, Quaternion.Slerp(fromRot, toRot, u), fov);
                yield return null;
            }
            player.SetCutsceneCameraOverride(pos, toRot, fov);
        }

        private static IEnumerator AnimateDoors(Transform left, Transform right, float fromZ, float toZ, float duration, System.Action onComplete)
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float z = Mathf.Lerp(fromZ, toZ, SmoothStep(Mathf.Clamp01(t / duration)));
                SetDoorPositions(left, right, z);
                yield return null;
            }
            SetDoorPositions(left, right, toZ);
            onComplete?.Invoke();
        }

        private static IEnumerator AnimateDoorsWithCameraHold(PlayerController player, Vector3 pos, Quaternion rot, float fov,
            Transform left, Transform right, float fromZ, float toZ, float duration)
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float z = Mathf.Lerp(fromZ, toZ, SmoothStep(Mathf.Clamp01(t / duration)));
                SetDoorPositions(left, right, z);
                player.SetCutsceneCameraOverride(pos, rot, fov);
                yield return null;
            }
            SetDoorPositions(left, right, toZ);
            player.SetCutsceneCameraOverride(pos, rot, fov);
        }

        private static void SetDoorPositions(Transform left, Transform right, float absZ)
        {
            if (left != null)
            {
                var p = left.localPosition;
                p.z = -absZ;
                left.localPosition = p;
            }
            if (right != null)
            {
                var p = right.localPosition;
                p.z = absZ;
                right.localPosition = p;
            }
        }

        private static void SetDoorColliders(Collider leftCol, Collider rightCol, bool enabled)
        {
            if (leftCol != null) leftCol.enabled = enabled;
            if (rightCol != null) rightCol.enabled = enabled;
        }

        private static void PlayOneShotAt(AudioClip clip, Vector3 pos, float volume, float pitch)
        {
            if (clip == null) return;
            var go = new GameObject("Act6_CutsceneAudio");
            go.transform.position = pos;
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.volume = volume;
            src.pitch = pitch;
            src.spatialBlend = 0.65f;
            src.minDistance = 2f;
            src.maxDistance = 30f;
            src.Play();
            Destroy(go, clip.length / Mathf.Max(0.1f, pitch) + 0.1f);
        }

        private static float SmoothStep(float x) => x * x * (3f - 2f * x);
    }
}

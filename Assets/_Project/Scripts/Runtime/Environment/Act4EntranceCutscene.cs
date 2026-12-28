using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Debug = UnityEngine.Debug;

namespace AllOfTheLights
{
    public enum Act4CutsceneStage
    {
        Idle,
        Align,
        DoorOpen,
        Blinded,
        WhiteHoldLoad,
        Recovery,
        Completed
    }

    /// <summary>
    /// Persistent coroutine-driven entrance cutscene connecting Floor 13's top ascending
    /// NextFloorExitDoor (Act 3 finale) to Floor 14's sunlit reveal (Act 4 opener).
    /// Hosted on persistent CoreLoopSystems so destroying Floor_13 during the white-out
    /// never kills the active coroutine.
    ///
    /// Hand/flashlight note: The Blender FPS_GuardArms_Flashlight rig has no eyes-shield clip,
    /// so we use the safe zero-intersection fallback (lowering hand & flashlight out of view
    /// via PlayerViewmodelController.SetSunShieldPose) without altering armature or parenting.
    /// </summary>
    public class Act4EntranceCutscene : MonoBehaviour
    {
        public static Act4EntranceCutscene Instance { get; private set; }

        [Header("Accessibility & Debug")]
        [SerializeField] private bool reduceFlashIntensity = false;
        [SerializeField] private Color reducedFlashPeakColor = new Color(0.68f, 0.70f, 0.73f, 1f);
        [Range(1.0f, 2.5f)]
        [SerializeField] private float reducedFlashFadeMultiplier = 1.45f;
        [SerializeField] private float reducedPeakExposure = 1.8f;
        [SerializeField] private float reducedPeakBloom = 3.0f;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [SerializeField] private bool allowDebugTrigger = true;
        [SerializeField] private Key debugTriggerKey = Key.F9;
#endif

        [Header("Floor Indices")]
        [SerializeField] private int act3EndFloorIndex = 14;
        [SerializeField] private int act4StartFloorIndex = 15;

        [Header("Phase Durations (seconds, ~16s total)")]
        [SerializeField] private float alignDuration = 0.70f;
        [SerializeField] private float doorOpenDuration = 5.00f;
        [SerializeField] private float blindDuration = 2.10f;
        [SerializeField] private float whiteHoldMinDuration = 2.20f;
        [SerializeField] private float recoveryDuration = 6.00f;
        [Tooltip("Fraction of recovery elapsed when player control returns (while gentle glare still settles).")]
        [Range(0.25f, 1.0f)]
        [SerializeField] private float controlReturnNormalized = 0.56f;

        [Header("Easing Curves (every ramp >= 0.5s, zero strobe)")]
        [SerializeField] private AnimationCurve alignCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [SerializeField] private AnimationCurve doorOpenCurve = new AnimationCurve(
            new Keyframe(0f, 0f, 0f, 0.25f),
            new Keyframe(0.35f, 0.14f, 0.7f, 0.7f),
            new Keyframe(1f, 1f, 1.4f, 0f));
        [SerializeField] private AnimationCurve creepForwardCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [SerializeField] private AnimationCurve exposureCurve = new AnimationCurve(
            new Keyframe(0f, 0f, 0f, 0.2f),
            new Keyframe(0.6f, 0.35f, 1.1f, 1.1f),
            new Keyframe(1f, 1f, 1.6f, 0f));
        [SerializeField] private AnimationCurve bloomCurve = new AnimationCurve(
            new Keyframe(0f, 0f, 0f, 0.3f),
            new Keyframe(1f, 1f, 1.8f, 0f));
        [SerializeField] private AnimationCurve whiteOutCurve = new AnimationCurve(
            new Keyframe(0f, 0f, 0f, 0.15f),
            new Keyframe(0.45f, 0.32f, 1.1f, 1.1f),
            new Keyframe(1f, 1f, 1.8f, 0f));
        [SerializeField] private AnimationCurve recoveryCurve = new AnimationCurve(
            new Keyframe(0f, 0f, 0f, 0.4f),
            new Keyframe(0.45f, 0.55f, 1.3f, 1.3f),
            new Keyframe(1f, 1f, 0.2f, 0f));
        [SerializeField] private AnimationCurve handShieldCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Header("Camera & Door Geometry")]
        [SerializeField] private float standOffsetFromDoor = 1.42f;
        [SerializeField] private float doorEyeHeight = 1.56f;
        [SerializeField] private float creepForwardDistance = 0.68f;
        [SerializeField] private float doorOpenAngleY = -88f;
        [SerializeField] private float cutsceneFov = 70f;
        [SerializeField] private float arrivalLookPitchDeg = 4f;
        [Tooltip("Optional yaw offset applied at Act 4 arrival (0 = look straight out from the Exit Stairs door).")]
        [SerializeField] private float arrivalLookYawOffsetDeg = 0f;

        [Header("Doorway Sunlight & White-Out Post-Processing")]
        [SerializeField] private Color spillLightColor = new Color(1.00f, 0.96f, 0.86f, 1f);
        [SerializeField] private float spillLightIntensity = 185f;
        [SerializeField] private float spillLightRange = 18f;
        [SerializeField] private float spillLightSpotAngle = 62f;
        [SerializeField] private float spillLightInnerAngle = 36f;
        [SerializeField] private float whitePlaneDoorOpenMaxEmission = 2.9f;
        [SerializeField] private float whitePlanePeakEmission = 11.0f;
        [SerializeField] private float peakPostExposure = 5.0f;
        [SerializeField] private float peakBloomIntensity = 12.0f;
        [SerializeField] private float bloomThreshold = 0.72f;
        [SerializeField] private float bloomScatter = 0.78f;
        [SerializeField] private float peakVignetteIntensity = 0.22f;
        [SerializeField] private float recoveryDesaturation = -68f;
        [SerializeField] private float peakGainLift = 0.35f;
        [Range(0f, 1f)]
        [SerializeField] private float dimStairwellLightMultiplier = 0.03f;

        [Header("Audio (Optional overrides — runtime procedural placeholders used if empty)")]
        [SerializeField] private AudioClip doorCreakClip;
        [SerializeField] private AudioClip risingWindClip;
        [SerializeField] private AudioClip distantOutsideClip;
        [SerializeField] private AudioClip earRingClip;
        [SerializeField] private float muffledCutoffHz = 480f;
        [Range(0f, 0.25f)]
        [SerializeField] private float earRingVolume = 0.085f;
        [Range(0f, 1f)]
        [SerializeField] private float windMaxVolume = 0.58f;
        [Range(0f, 1f)]
        [SerializeField] private float outsideMaxVolume = 0.34f;

        // Public state & telemetry for Inspector / tests
        public bool IsPlaying => _isPlaying;
        public bool IsPaused => _isPaused;
        public Act4CutsceneStage CurrentStage => _stage;
        public float ElapsedCutsceneSeconds => _elapsed;
        public float OverlayAlpha => _overlayImage != null ? _overlayImage.color.a : 0f;
        public Color OverlayCurrentColor => _overlayImage != null ? _overlayImage.color : Color.clear;
        public float VolumeWeight => _volume != null ? _volume.weight : 0f;
        public double LastFloorLoadMs { get; private set; }
        public double LastUnloadAssetsMs { get; private set; }
        public double LastTotalHoldMs { get; private set; }
        public bool ReduceFlashIntensity
        {
            get => reduceFlashIntensity;
            set => reduceFlashIntensity = value;
        }

        private bool _isPlaying;
        private bool _isPaused;
        private float _elapsed;
        private Act4CutsceneStage _stage = Act4CutsceneStage.Idle;
        private Coroutine _activeRoutine;

        // Temporary scene objects & restored state
        private Act3AbyssTrigger _activeDoorTrigger;
        private Collider _activeDoorCollider;
        private GameObject _hiddenNorthWall;
        private Transform _shiftedAtrium;
        private Vector3 _atriumOriginalLocalPos;
        private readonly List<GameObject> _tempObjects = new List<GameObject>();
        private readonly List<Material> _tempMaterials = new List<Material>();
        private readonly List<(Light light, float originalIntensity)> _dimmedLights = new List<(Light, float)>();
        private Transform _hingePivot;
        private Transform _doorLeafOriginalParent;
        private Transform _doorBarOriginalParent;
        private Transform _doorLeaf;
        private Transform _doorBar;
        private Vector3 _doorLeafOriginalLocalPos;
        private Quaternion _doorLeafOriginalLocalRot;
        private Vector3 _doorBarOriginalLocalPos;
        private Quaternion _doorBarOriginalLocalRot;
        private bool _doorReparented;
        private bool _floorSwapCompleted;

        // Runtime Volume & Overlay Canvas
        private Volume _volume;
        private VolumeProfile _volumeProfile;
        private Bloom _bloom;
        private ColorAdjustments _colorAdjustments;
        private Vignette _vignette;
        private LiftGammaGain _liftGammaGain;

        private Canvas _overlayCanvas;
        private Image _overlayImage;
        private GameObject _pauseCard;

        // Runtime Audio
        private AudioSource _creakSource;
        private AudioSource _windSource;
        private AudioSource _outsideSource;
        private AudioSource _ringSource;
        private AudioLowPassFilter _lowPassFilter;
        private AudioClip _procCreakClip;
        private AudioClip _procWindClip;
        private AudioClip _procOutsideClip;
        private AudioClip _procRingClip;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            CancelAndRestore(restoreGameplayInput: false);
            if (_procCreakClip != null) Destroy(_procCreakClip);
            if (_procWindClip != null) Destroy(_procWindClip);
            if (_procOutsideClip != null) Destroy(_procOutsideClip);
            if (_procRingClip != null) Destroy(_procRingClip);
            if (_volumeProfile != null) Destroy(_volumeProfile);
            if (Instance == this) Instance = null;
        }

        private void OnDisable()
        {
            if (_isPlaying)
                CancelAndRestore(restoreGameplayInput: false);
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (_isPlaying)
            {
                _elapsed += _isPaused ? 0f : Time.unscaledDeltaTime;
                bool padStart = Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame;
                if ((kb != null && kb.escapeKey.wasPressedThisFrame) || padStart)
                {
                    TogglePause();
                }
                return;
            }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (allowDebugTrigger && kb[debugTriggerKey].wasPressedThisFrame)
            {
                var glm = GameLoopManager.Instance;
                if (glm != null && !glm.IsInMainMenu && glm.CurrentFloorIndex == act3EndFloorIndex)
                {
                    TriggerDebugFromCurrentFloor();
                }
            }
#endif
        }

        public bool TryBeginFromExitDoor(Act3AbyssTrigger doorTrigger)
        {
            if (_isPlaying) return true; // Ignore duplicate interacts cleanly
            if (doorTrigger == null) return false;
            var glm = GameLoopManager.Instance;
            if (glm == null || glm.CurrentFloorIndex != act3EndFloorIndex || glm.CurrentPhase == FloorPhase.Dead || glm.CurrentPhase == FloorPhase.Escaped)
                return false;

            BeginCutsceneInternal(doorTrigger, isDebugJump: false);
            return true;
        }

        public bool TriggerDebugFromCurrentFloor()
        {
            if (_isPlaying) return false;
            var glm = GameLoopManager.Instance;
            if (glm == null || glm.CurrentFloorIndex != act3EndFloorIndex)
                return false;

            var root = glm.ActiveFloorRoot;
            var trigger = root != null ? root.GetComponentInChildren<Act3AbyssTrigger>(true) : FindFirstObjectByType<Act3AbyssTrigger>();
            if (trigger == null)
            {
                Debug.LogWarning("[Act4EntranceCutscene] Could not locate NextFloorExitDoor / Act3AbyssTrigger on Floor 13.");
                return false;
            }

            BeginCutsceneInternal(trigger, isDebugJump: true);
            return true;
        }

        public void TogglePause()
        {
            if (!_isPlaying) return;
            SetPaused(!_isPaused);
        }

        public void SetPaused(bool paused)
        {
            if (!_isPlaying || _isPaused == paused) return;
            _isPaused = paused;
            Time.timeScale = paused ? 0f : 1f;

            if (_creakSource != null) { if (paused) _creakSource.Pause(); else _creakSource.UnPause(); }
            if (_windSource != null) { if (paused) _windSource.Pause(); else _windSource.UnPause(); }
            if (_outsideSource != null) { if (paused) _outsideSource.Pause(); else _outsideSource.UnPause(); }
            if (_ringSource != null) { if (paused) _ringSource.Pause(); else _ringSource.UnPause(); }

            if (_pauseCard != null) _pauseCard.SetActive(paused);
            PlayerController.LockCursor(!paused);
        }

        private void BeginCutsceneInternal(Act3AbyssTrigger doorTrigger, bool isDebugJump)
        {
            if (GameSettingsManager.Instance != null)
                reduceFlashIntensity = GameSettingsManager.Instance.ReduceFlash;
            _isPlaying = true;
            _isPaused = false;
            _elapsed = 0f;
            _floorSwapCompleted = false;
            _stage = Act4CutsceneStage.Align;
            _activeDoorTrigger = doorTrigger;
            _activeDoorCollider = doorTrigger.GetComponent<Collider>();
            if (_activeDoorCollider != null) _activeDoorCollider.enabled = false;

            LastFloorLoadMs = 0;
            LastUnloadAssetsMs = 0;
            LastTotalHoldMs = 0;

            _activeRoutine = StartCoroutine(CutsceneRoutine(doorTrigger.transform, isDebugJump));
        }

        private IEnumerator CutsceneRoutine(Transform doorRoot, bool isDebugJump)
        {
            var glm = GameLoopManager.Instance;
            var player = glm != null ? glm.Player : FindFirstObjectByType<PlayerController>();
            var interactor = glm != null ? glm.Interactor : FindFirstObjectByType<PlayerInteractor>();
            var flashlight = glm != null ? glm.Flashlight : FindFirstObjectByType<FlashlightController>();
            var fogSystem = glm != null ? glm.FogSystem : FindFirstObjectByType<FogFloodFillSystem>();
            var vm = player != null ? player.GetComponentInChildren<PlayerViewmodelController>(true) : null;

            // Lock movement, look, interact, flashlight toggle, and pause fog drain
            player?.SetInputEnabled(false);
            interactor?.SetInteractionEnabled(false);
            flashlight?.SetInputEnabled(false);
            fogSystem?.SetCutscenePaused(true);
            PlayerController.LockCursor(true);

            EnsureVolumeAndOverlay();
            EnsureAudioRig(player);

            // Set up doorway hinge, white sky plane, aperture mask, and hard-edged spill Spot light (zero map rebuild!)
            Light spillLight = null;
            Material whitePlaneMat = null;
            SetupDoorwayRig(doorRoot, out spillLight, out whitePlaneMat);
            CollectAndDimCandidateLights(doorRoot.parent);

            Vector3 doorStandPos = doorRoot.TransformPoint(new Vector3(0f, doorEyeHeight, -standOffsetFromDoor));
            Vector3 doorCreepPos = doorRoot.TransformPoint(new Vector3(0f, doorEyeHeight, -standOffsetFromDoor + creepForwardDistance));
            Vector3 lookTargetAtDoor = doorRoot.TransformPoint(new Vector3(0.14f, 1.02f, 0.25f));
            Quaternion doorFaceRot = Quaternion.LookRotation(lookTargetAtDoor - doorStandPos, Vector3.up);
            Vector3 creepLookTarget = doorRoot.TransformPoint(new Vector3(0.08f, 1.10f, 0.90f));
            Quaternion creepFaceRot = Quaternion.LookRotation(creepLookTarget - doorCreepPos, Vector3.up);

            Transform camTr = player != null ? player.CameraPivot : null;
            Vector3 startCamPos = isDebugJump
                ? doorRoot.TransformPoint(new Vector3(0f, doorEyeHeight, -standOffsetFromDoor - 0.35f))
                : (camTr != null ? camTr.position : doorStandPos);
            Quaternion startCamRot = isDebugJump
                ? Quaternion.LookRotation(lookTargetAtDoor - startCamPos, Vector3.up)
                : (camTr != null ? camTr.rotation : doorFaceRot);
            float startFov = (player != null && player.PlayerCamera != null) ? player.PlayerCamera.fieldOfView : cutsceneFov;

            // --- Stage 1: Interact & Align (0 -> 0.7s) ---
            _stage = Act4CutsceneStage.Align;
            float t = 0f;
            float safeAlignDur = Mathf.Max(0.5f, alignDuration);
            while (t < safeAlignDur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / safeAlignDur);
                float e = alignCurve.Evaluate(u);
                player?.SetCutsceneCameraOverride(
                    Vector3.Lerp(startCamPos, doorStandPos, e),
                    Quaternion.Slerp(startCamRot, doorFaceRot, e),
                    Mathf.Lerp(startFov, cutsceneFov, e));
                ApplyStairwellDim(e);
                yield return null;
            }
            player?.SetCutsceneCameraOverride(doorStandPos, doorFaceRot, cutsceneFov);
            ApplyStairwellDim(1f);

            // Switch flashlight off gently as the exit door opens toward daylight (keeps dark door & sliver crisp!)
            if (flashlight != null && flashlight.IsOn)
                flashlight.SetState(false, silent: true);

            // --- Stage 2: Door Opens slowly with hard-edged sliver + rising wind (0.7 -> 5.7s) ---
            _stage = Act4CutsceneStage.DoorOpen;
            ProceduralAudioBank.PlayDoor(doorRoot.position, opening: true);
            PlayOneShotCreak();
            StartAmbientCutsceneLoops();

            float targetPeakExp = reduceFlashIntensity ? reducedPeakExposure : peakPostExposure;
            float targetPeakBloom = reduceFlashIntensity ? reducedPeakBloom : peakBloomIntensity;
            Color targetOverlayColor = reduceFlashIntensity ? reducedFlashPeakColor : Color.white;

            t = 0f;
            float safeOpenDur = Mathf.Max(0.5f, doorOpenDuration);
            while (t < safeOpenDur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / safeOpenDur);

                // Swing door open slowly outward (+Z)
                float openE = doorOpenCurve.Evaluate(u);
                if (_hingePivot != null)
                    _hingePivot.localRotation = Quaternion.Euler(0f, doorOpenAngleY * openE, 0f);

                // Hard-edged sunlight beam & outside white emissive plane ramp cleanly without blowing out early frames
                if (spillLight != null)
                    spillLight.intensity = Mathf.Lerp(0f, spillLightIntensity, Mathf.Pow(openE, 0.65f));
                if (whitePlaneMat != null)
                {
                    float em = Mathf.Lerp(1.1f, whitePlaneDoorOpenMaxEmission, u);
                    whitePlaneMat.SetColor("_BaseColor", spillLightColor * em);
                }

                // Cut indoor room tone & fog loops as outdoor wind swells
                float roomMul = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u * 1.4f));
                glm?.SetRoomToneVolumeMultiplier(roomMul);
                fogSystem?.SetAudioVolumeMultiplier(roomMul);
                if (_windSource != null) _windSource.volume = Mathf.Lerp(0f, windMaxVolume * 0.75f, u) * GameSettingsManager.AmbienceVolumeScale;
                if (_outsideSource != null) _outsideSource.volume = Mathf.Lerp(0f, outsideMaxVolume * 0.65f, u) * GameSettingsManager.AmbienceVolumeScale;

                // Subtle forward creep toward the widening floor sliver & sunlit doorway
                float creepE = creepForwardCurve.Evaluate(Mathf.Clamp01((u - 0.14f) / 0.86f));
                player?.SetCutsceneCameraOverride(
                    Vector3.Lerp(doorStandPos, doorCreepPos, creepE),
                    Quaternion.Slerp(doorFaceRot, creepFaceRot, creepE),
                    Mathf.Lerp(cutsceneFov, cutsceneFov - 4f, creepE));

                // Gentle bloom + post-exposure buildup keeping t=2s & t=4s high-contrast and readable!
                float preExp = exposureCurve.Evaluate(Mathf.Clamp01((u - 0.25f) / 0.75f));
                float preBloom = bloomCurve.Evaluate(Mathf.Clamp01((u - 0.20f) / 0.80f));
                ApplyPostEffects(
                    weight: Mathf.Clamp01(u),
                    exposure: Mathf.Lerp(0f, targetPeakExp * 0.16f, preExp),
                    bloom: Mathf.Lerp(0f, targetPeakBloom * 0.18f, preBloom),
                    saturation: Mathf.Lerp(0f, recoveryDesaturation * 0.12f, u),
                    vignette: Mathf.Lerp(0f, peakVignetteIntensity * 0.45f, u),
                    gainLift: Mathf.Lerp(0f, peakGainLift * 0.12f, u));

                // Subtle hazy pre-glare only in final ~25% of door opening
                float haze = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u - 0.75f) / 0.25f)) * 0.08f;
                SetOverlay(targetOverlayColor, haze);
                yield return null;
            }

            // --- Stage 3: Blinded (5.7 -> 7.8s) ---
            _stage = Act4CutsceneStage.Blinded;
            float baseHaze = 0.08f;
            t = 0f;
            float safeBlindDur = Mathf.Max(0.6f, blindDuration);
            while (t < safeBlindDur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / safeBlindDur);
                float whiteE = whiteOutCurve.Evaluate(u);
                float handE = handShieldCurve.Evaluate(Mathf.Clamp01(u * 1.85f));

                // Ramp outside white emissive plane strongly right as player is blinded
                if (whitePlaneMat != null)
                {
                    float em = Mathf.Lerp(whitePlaneDoorOpenMaxEmission, whitePlanePeakEmission, whiteE);
                    whitePlaneMat.SetColor("_BaseColor", spillLightColor * em);
                }

                // Safe fallback: smoothly lower hand & flashlight completely out of view
                vm?.SetSunShieldPose(handE);
                if (flashlight != null && flashlight.IsOn)
                    flashlight.SetState(false, silent: true);

                ApplyPostEffects(
                    weight: 1f,
                    exposure: Mathf.Lerp(targetPeakExp * 0.16f, targetPeakExp, whiteE),
                    bloom: Mathf.Lerp(targetPeakBloom * 0.18f, targetPeakBloom, whiteE),
                    saturation: Mathf.Lerp(recoveryDesaturation * 0.12f, recoveryDesaturation, whiteE),
                    vignette: Mathf.Lerp(peakVignetteIntensity * 0.45f, peakVignetteIntensity, whiteE),
                    gainLift: Mathf.Lerp(peakGainLift * 0.12f, peakGainLift, whiteE));

                SetOverlay(targetOverlayColor, Mathf.Lerp(baseHaze, 1f, whiteE));

                // Muffle world audio & fade in soft clear high-pitched ear ringing
                if (_lowPassFilter != null)
                    _lowPassFilter.cutoffFrequency = Mathf.Lerp(22000f, muffledCutoffHz, Mathf.Pow(u, 0.75f));
                if (_ringSource != null)
                    _ringSource.volume = Mathf.Lerp(0f, earRingVolume, Mathf.SmoothStep(0f, 1f, u)) * GameSettingsManager.SfxVolumeScale;
                if (_windSource != null)
                    _windSource.volume = Mathf.Lerp(windMaxVolume * 0.75f, windMaxVolume, u) * GameSettingsManager.AmbienceVolumeScale;
                if (_outsideSource != null)
                    _outsideSource.volume = Mathf.Lerp(outsideMaxVolume * 0.65f, outsideMaxVolume, u) * GameSettingsManager.AmbienceVolumeScale;

                yield return null;
            }

            // Guarantee 100% opaque peak white (or light gray in Reduce Flash mode) BEFORE load starts!
            SetOverlay(targetOverlayColor, 1f);
            vm?.SetSunShieldPose(1f);
            if (flashlight != null && flashlight.IsOn)
                flashlight.SetState(false, silent: true);

            // Wait 2 rendered frames so GPU swap-chain is visibly solid white before any CPU hitch
            yield return null;
            yield return null;

            // --- Stage 4: Hold Full White & Load Act 4 First Floor (7.8 -> 10.0s+, extended if needed) ---
            _stage = Act4CutsceneStage.WhiteHoldLoad;
            Stopwatch holdSw = Stopwatch.StartNew();

            // Clean up Floor 13 temporary doorway lights/masks before destroying Floor 13
            CleanupTemporaryDoorRig();
            _dimmedLights.Clear();
            _hiddenNorthWall = null;
            _shiftedAtrium = null;

            // Measure synchronous prefab instantiation & Floor 14 config/fog setup hitch
            Stopwatch loadSw = Stopwatch.StartNew();
            if (glm != null)
            {
                glm.LoadFloor(act4StartFloorIndex, spawnInsideElevator: false);
                _floorSwapCompleted = true;

                // Immediately re-lock player controls & keep flashlight OFF (LoadFloor re-enables them!)
                player?.SetInputEnabled(false);
                interactor?.SetInteractionEnabled(false);
                flashlight?.SetInputEnabled(false);
                flashlight?.SetState(false, silent: true);
                glm.SetRoomToneVolumeMultiplier(0f);

                // Place camera squarely at Floor 14 spawn eye height facing out toward sunlit reveal
                var f14Def = glm.CurrentFloor;
                Vector3 spawnPos = (f14Def != null && f14Def.overrideSpawnPoint)
                    ? f14Def.spawnWorldPosition
                    : (player != null ? player.transform.position : Vector3.zero);
                float spawnYaw = ((f14Def != null && f14Def.overrideSpawnPoint)
                    ? f14Def.spawnYaw
                    : (player != null ? player.transform.eulerAngles.y : 68f)) + arrivalLookYawOffsetDeg;

                player?.SetCutsceneCameraOverride(
                    spawnPos + Vector3.up * doorEyeHeight,
                    Quaternion.Euler(arrivalLookPitchDeg, spawnYaw, 0f),
                    player.DefaultFov);
            }
            loadSw.Stop();
            LastFloorLoadMs = loadSw.Elapsed.TotalMilliseconds;

            yield return null;

            // True async unload of old Floor 13 textures/meshes behind solid white
            Stopwatch unloadSw = Stopwatch.StartNew();
            AsyncOperation unloadOp = Resources.UnloadUnusedAssets();
            while (unloadOp != null && !unloadOp.isDone)
                yield return null;
            unloadSw.Stop();
            LastUnloadAssetsMs = unloadSw.Elapsed.TotalMilliseconds;

            // Wait minimum hold duration AND at least 3 rendered post-load frames (automatically extending if load took longer!)
            int settledFrames = 0;
            float minHold = Mathf.Max(0.5f, whiteHoldMinDuration);
            while (holdSw.Elapsed.TotalSeconds < minHold || settledFrames < 3)
            {
                settledFrames++;
                SetOverlay(targetOverlayColor, 1f);
                yield return null;
            }
            holdSw.Stop();
            LastTotalHoldMs = holdSw.Elapsed.TotalMilliseconds;

            // Save checkpoint strictly AFTER Floor 14 has completely loaded & settled (never pre-load!)
            glm?.SaveCheckpointForCurrentFloor();

            Debug.Log($"[Act4EntranceCutscene] Floor 14 loaded cleanly behind white hold — LoadFloor: {LastFloorLoadMs:F1} ms, UnloadUnusedAssets: {LastUnloadAssetsMs:F1} ms, TotalWhiteHold: {LastTotalHoldMs:F1} ms.");

            // --- Stage 5: Slow Recovery into Sunlit Act 4 (10.0 -> 16.0s) ---
            _stage = Act4CutsceneStage.Recovery;
            float safeRecDur = Mathf.Max(1.0f, recoveryDuration) * (reduceFlashIntensity ? reducedFlashFadeMultiplier : 1f);
            bool controlReturned = false;
            var arrDef = glm != null ? glm.CurrentFloor : null;
            Vector3 finalSpawnPos = (arrDef != null && arrDef.overrideSpawnPoint)
                ? arrDef.spawnWorldPosition
                : (player != null ? player.transform.position : Vector3.zero);
            float finalSpawnYaw = ((arrDef != null && arrDef.overrideSpawnPoint)
                ? arrDef.spawnYaw
                : (player != null ? player.transform.eulerAngles.y : 68f)) + arrivalLookYawOffsetDeg;

            t = 0f;
            while (t < safeRecDur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / safeRecDur);
                float recE = recoveryCurve.Evaluate(u);

                // Overlay clears earlier than post-exposure so player emerges into a bright overexposed desaturated view
                float overlayFadeU = Mathf.Clamp01(u / 0.58f);
                float overlayAlpha = 1f - Mathf.SmoothStep(0f, 1f, overlayFadeU);
                SetOverlay(targetOverlayColor, overlayAlpha);

                ApplyPostEffects(
                    weight: 1f - recE,
                    exposure: Mathf.Lerp(targetPeakExp * 0.72f, 0f, recE),
                    bloom: Mathf.Lerp(targetPeakBloom * 0.65f, 0f, recE),
                    saturation: Mathf.Lerp(recoveryDesaturation, 0f, recE),
                    vignette: Mathf.Lerp(peakVignetteIntensity * 0.75f, 0f, recE),
                    gainLift: Mathf.Lerp(peakGainLift * 0.65f, 0f, recE));

                // Audio unmuffles, ear ringing fades, wind/outside ease down into natural Act 4 air
                if (_lowPassFilter != null)
                    _lowPassFilter.cutoffFrequency = Mathf.Lerp(muffledCutoffHz, 22000f, Mathf.Pow(recE, 1.15f));
                if (_ringSource != null)
                    _ringSource.volume = Mathf.Lerp(earRingVolume, 0f, Mathf.Clamp01(u / 0.72f)) * GameSettingsManager.SfxVolumeScale;
                if (_windSource != null)
                    _windSource.volume = Mathf.Lerp(windMaxVolume, 0f, Mathf.SmoothStep(0f, 1f, u)) * GameSettingsManager.AmbienceVolumeScale;
                if (_outsideSource != null)
                    _outsideSource.volume = Mathf.Lerp(outsideMaxVolume, 0f, Mathf.SmoothStep(0f, 1f, u)) * GameSettingsManager.AmbienceVolumeScale;

                // Slowly return hand to idle lowered-off grip as glare clears (flashlight stays OFF!)
                float handBack = 1f - handShieldCurve.Evaluate(Mathf.Clamp01((u - 0.18f) / 0.55f));
                vm?.SetSunShieldPose(handBack);

                // Restore subtle room tone only slightly (Act 4 is outdoor!)
                glm?.SetRoomToneVolumeMultiplier(Mathf.Lerp(0f, 0.25f, recE));

                // Return player control once glare is mostly gone (don't wait for image to be 100% crisp)
                if (!controlReturned && u >= controlReturnNormalized)
                {
                    controlReturned = true;
                    player?.ReleaseCutsceneCamera(finalSpawnPos, finalSpawnYaw, arrivalLookPitchDeg, player.DefaultFov);
                    interactor?.SetInteractionEnabled(true);
                    flashlight?.SetInputEnabled(true);
                    flashlight?.SetState(false, silent: true);
                    glm?.NotifyFloorArrivedUIOnly();
                    glm?.Elevator?.OpenDoorsWithDing(0.95f);
                    PlayerController.LockCursor(true);
                }

                yield return null;
            }

            if (!controlReturned)
            {
                player?.ReleaseCutsceneCamera(finalSpawnPos, finalSpawnYaw, arrivalLookPitchDeg, player.DefaultFov);
                interactor?.SetInteractionEnabled(true);
                flashlight?.SetInputEnabled(true);
                flashlight?.SetState(false, silent: true);
                glm?.NotifyFloorArrivedUIOnly();
                glm?.Elevator?.OpenDoorsWithDing(0.95f);
                PlayerController.LockCursor(true);
            }

            _stage = Act4CutsceneStage.Completed;
            CleanupAfterCompletion();
        }

        private void SetupDoorwayRig(Transform doorRoot, out Light spillLight, out Material whitePlaneMat)
        {
            // 1. Temporarily hide solid Wall_Stair_NorthEnd directly behind NextFloorExitDoor so real light passes through!
            var chamber = doorRoot.parent;
            if (chamber != null)
            {
                var northWall = chamber.Find("Wall_Stair_NorthEnd");
                if (northWall != null && northWall.gameObject.activeSelf)
                {
                    _hiddenNorthWall = northWall.gameObject;
                    _hiddenNorthWall.SetActive(false);
                }

                // Shift Abyss_AtriumShaft slightly West (-0.86m) during the doorway swing so its East concrete lip
                // (worldX = -15.00) clears the NextFloorExitDoor aperture (-15.84..-14.46) completely while remaining
                // visually unchanged over the left parapet! Restored in CancelAndRestore() if aborted pre-load.
                var atrium = chamber.Find("Abyss_AtriumShaft");
                if (atrium != null)
                {
                    _shiftedAtrium = atrium;
                    _atriumOriginalLocalPos = atrium.localPosition;
                    atrium.localPosition = _atriumOriginalLocalPos + new Vector3(-0.92f, 0f, 0f);
                }
            }

            // 2. Runtime hinge pivot on left edge of ExitDoorLeaf (-0.69, 0, 0.02) without editing prefab!
            _doorLeaf = doorRoot.Find("ExitDoorLeaf");
            _doorBar = doorRoot.Find("ExitDoorBar");
            if (_doorLeaf != null)
            {
                _doorLeafOriginalParent = _doorLeaf.parent;
                _doorLeafOriginalLocalPos = _doorLeaf.localPosition;
                _doorLeafOriginalLocalRot = _doorLeaf.localRotation;

                var hingeGo = new GameObject("RuntimeDoorHinge");
                hingeGo.transform.SetParent(doorRoot, false);
                hingeGo.transform.localPosition = new Vector3(-0.69f, 0f, 0.02f);
                hingeGo.transform.localRotation = Quaternion.identity;
                _hingePivot = hingeGo.transform;
                _tempObjects.Add(hingeGo);

                _doorLeaf.SetParent(_hingePivot, true);
                if (_doorBar != null)
                {
                    _doorBarOriginalParent = _doorBar.parent;
                    _doorBarOriginalLocalPos = _doorBar.localPosition;
                    _doorBarOriginalLocalRot = _doorBar.localRotation;
                    _doorBar.SetParent(_hingePivot, true);
                }
                _doorReparented = true;
            }

            // 3. Opaque aperture surround panels filling gaps left by hiding Wall_Stair_NorthEnd
            //    so sunlight leaks ONLY through the exact 1.38x2.24m doorway opening!
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var maskMat = new Material(litShader) { name = "Mat_CutsceneDoorMask_Temp" };
            maskMat.SetColor("_BaseColor", new Color(0.06f, 0.065f, 0.07f, 1f));
            maskMat.SetFloat("_Smoothness", 0.05f);
            _tempMaterials.Add(maskMat);
            AddApertureBlock(doorRoot, "TempMask_L", new Vector3(-1.02f, 2.2f, 0.16f), new Vector3(0.48f, 5.2f, 0.22f), maskMat);
            AddApertureBlock(doorRoot, "TempMask_R", new Vector3(1.02f, 2.2f, 0.16f), new Vector3(0.48f, 5.2f, 0.22f), maskMat);
            AddApertureBlock(doorRoot, "TempMask_Top", new Vector3(0f, 4.20f, 0.16f), new Vector3(2.60f, 3.72f, 0.22f), maskMat);
            AddApertureBlock(doorRoot, "TempMask_Floor", new Vector3(0f, -0.10f, 0.90f), new Vector3(2.60f, 0.20f, 1.80f), maskMat);
            AddApertureBlock(doorRoot, "TempMask_TunnelL", new Vector3(-0.84f, 1.25f, 0.86f), new Vector3(0.12f, 2.85f, 1.56f), maskMat);
            AddApertureBlock(doorRoot, "TempMask_TunnelR", new Vector3(0.84f, 1.25f, 0.86f), new Vector3(0.12f, 2.85f, 1.56f), maskMat);
            AddApertureBlock(doorRoot, "TempMask_TunnelCeil", new Vector3(0f, 2.48f, 0.86f), new Vector3(1.80f, 0.24f, 1.56f), maskMat);

            // 4. Soft blazing white emissive plane sized strictly for the doorway opening (never peeking past the left parapet!)
            var whitePlaneGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            whitePlaneGo.name = "TempCutscene_WhiteOutside";
            whitePlaneGo.transform.SetParent(doorRoot, false);
            whitePlaneGo.transform.localPosition = new Vector3(0f, 1.18f, 1.48f);
            whitePlaneGo.transform.localRotation = Quaternion.identity; // Faces -Z directly into doorway!
            whitePlaneGo.transform.localScale = new Vector3(2.15f, 2.75f, 1f);
            var wpCol = whitePlaneGo.GetComponent<Collider>();
            if (wpCol != null) Destroy(wpCol);
            var wpRend = whitePlaneGo.GetComponent<Renderer>();
            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            whitePlaneMat = new Material(unlitShader) { name = "Mat_CutsceneWhitePlane_Temp" };
            whitePlaneMat.SetColor("_BaseColor", spillLightColor * 1.1f);
            _tempMaterials.Add(whitePlaneMat);
            wpRend.sharedMaterial = whitePlaneMat;
            wpRend.shadowCastingMode = ShadowCastingMode.Off;
            wpRend.receiveShadows = false;
            _tempObjects.Add(whitePlaneGo);

            // 5. Hard-edged sunlight Spot light just past doorway (unscaled parent, Zero-Leak Patch #1 compliant!)
            var lightGo = new GameObject("TempCutscene_SunSpillSpot");
            lightGo.transform.SetParent(doorRoot, false);
            lightGo.transform.localPosition = new Vector3(0.0f, 1.38f, 2.35f);
            lightGo.transform.localRotation = Quaternion.Euler(14f, 180f, 0f);
            spillLight = lightGo.AddComponent<Light>();
            LightingStandards.ApplyZeroLeakSpot(
                spillLight,
                spillLightColor,
                0f,
                spillLightRange,
                spillLightSpotAngle,
                spillLightInnerAngle,
                LightShadows.Hard,
                UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierHigh,
                shadowBias: 0.004f,
                shadowNormalBias: 0.012f,
                shadowNearPlane: 0.10f);
            _tempObjects.Add(lightGo);
        }

        private void AddApertureBlock(Transform parent, string name, Vector3 localPos, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.TwoSided;
            mr.receiveShadows = true;
            _tempObjects.Add(go);
        }

        private void CollectAndDimCandidateLights(Transform chamber)
        {
            _dimmedLights.Clear();
            if (chamber == null) return;
            string[] names = { "StairsUp_DaylightBeacon", "StairsUp_StepFill", "NextFloorExitDoor_Glow" };
            for (int i = 0; i < names.Length; i++)
            {
                var tr = chamber.Find(names[i]);
                if (tr == null) continue;
                var l = tr.GetComponent<Light>();
                if (l != null) _dimmedLights.Add((l, l.intensity));
            }
        }

        private void ApplyStairwellDim(float blend01)
        {
            for (int i = 0; i < _dimmedLights.Count; i++)
            {
                var entry = _dimmedLights[i];
                if (entry.light != null)
                    entry.light.intensity = Mathf.Lerp(entry.originalIntensity, entry.originalIntensity * dimStairwellLightMultiplier, blend01);
            }
        }

        private void EnsureVolumeAndOverlay()
        {
            if (_volume == null)
            {
                var volGo = new GameObject("Act4Cutscene_PostVolume");
                volGo.transform.SetParent(transform, false);
                _volume = volGo.AddComponent<Volume>();
                _volume.isGlobal = true;
                _volume.priority = 120f;
                _volume.weight = 0f;

                _volumeProfile = ScriptableObject.CreateInstance<VolumeProfile>();
                _volumeProfile.name = "Act4Cutscene_RuntimeProfile";
                _bloom = _volumeProfile.Add<Bloom>(true);
                _bloom.threshold.Override(bloomThreshold);
                _bloom.scatter.Override(bloomScatter);
                _bloom.intensity.Override(0f);

                _colorAdjustments = _volumeProfile.Add<ColorAdjustments>(true);
                _colorAdjustments.postExposure.Override(0f);
                _colorAdjustments.saturation.Override(0f);

                _vignette = _volumeProfile.Add<Vignette>(true);
                _vignette.color.Override(new Color(0.95f, 0.94f, 0.88f));
                _vignette.intensity.Override(0f);

                _liftGammaGain = _volumeProfile.Add<LiftGammaGain>(true);
                _liftGammaGain.gain.Override(new Vector4(1f, 1f, 1f, 0f));

                _volume.sharedProfile = _volumeProfile;
            }
            _volume.weight = 0f;

            if (_overlayCanvas == null)
            {
                var cGo = new GameObject("Act4Cutscene_OverlayCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                cGo.transform.SetParent(transform, false);
                _overlayCanvas = cGo.GetComponent<Canvas>();
                _overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                _overlayCanvas.sortingOrder = 250; // Above CoreLoopHUD (50) and ViewmodelCamera overlay!

                var scaler = cGo.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);

                var imgGo = new GameObject("WhiteOutOverlay", typeof(RectTransform), typeof(Image));
                imgGo.transform.SetParent(cGo.transform, false);
                var rt = imgGo.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                _overlayImage = imgGo.GetComponent<Image>();
                _overlayImage.raycastTarget = false;
                _overlayImage.color = new Color(1f, 1f, 1f, 0f);

                BuildMinimalPauseCard(cGo.transform);
            }
            if (_pauseCard != null) _pauseCard.SetActive(false);
            SetOverlay(Color.white, 0f);
        }

        private void BuildMinimalPauseCard(Transform canvasRoot)
        {
            _pauseCard = new GameObject("CutscenePauseCard", typeof(RectTransform), typeof(Image));
            _pauseCard.transform.SetParent(canvasRoot, false);
            var bg = _pauseCard.GetComponent<Image>();
            bg.color = new Color(0.08f, 0.11f, 0.13f, 0.86f);
            var rt = _pauseCard.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(300f, 210f);

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var titleGo = new GameObject("Title", typeof(RectTransform), typeof(Text));
            titleGo.transform.SetParent(_pauseCard.transform, false);
            var titleRt = titleGo.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0f, 1f);
            titleRt.anchorMax = new Vector2(1f, 1f);
            titleRt.pivot = new Vector2(0.5f, 1f);
            titleRt.anchoredPosition = new Vector2(0f, -18f);
            titleRt.sizeDelta = new Vector2(0f, 34f);
            var tt = titleGo.GetComponent<Text>();
            tt.font = font;
            tt.fontSize = 20;
            tt.alignment = TextAnchor.MiddleCenter;
            tt.color = new Color(0.92f, 0.94f, 0.96f, 1f);
            tt.text = "Paused";

            CreatePauseBtn(_pauseCard.transform, font, "Resume", -66f, () => SetPaused(false));
            CreatePauseBtn(_pauseCard.transform, font, "Main Menu", -114f, () => GameLoopManager.Instance?.ReturnToMainMenu());
            CreatePauseBtn(_pauseCard.transform, font, "Restart", -162f, () => GameLoopManager.Instance?.RestartFullRun());
            _pauseCard.SetActive(false);
        }

        private static void CreatePauseBtn(Transform parent, Font font, string label, float yTop, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(label + "Btn", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, yTop);
            rt.sizeDelta = new Vector2(210f, 36f);
            var img = go.GetComponent<Image>();
            img.color = new Color(0.22f, 0.30f, 0.34f, 0.95f);
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);

            var tGo = new GameObject("Txt", typeof(RectTransform), typeof(Text));
            tGo.transform.SetParent(go.transform, false);
            var trt = tGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            var txt = tGo.GetComponent<Text>();
            txt.font = font;
            txt.fontSize = 15;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = Color.white;
            txt.text = label;
            txt.raycastTarget = false;
        }

        private void ApplyPostEffects(float weight, float exposure, float bloom, float saturation, float vignette, float gainLift)
        {
            if (_volume == null) return;
            _volume.weight = Mathf.Clamp01(weight);
            _colorAdjustments?.postExposure.Override(exposure);
            _colorAdjustments?.saturation.Override(saturation);
            _bloom?.intensity.Override(bloom);
            _bloom?.threshold.Override(bloomThreshold);
            _bloom?.scatter.Override(bloomScatter);
            _vignette?.intensity.Override(vignette);
            _liftGammaGain?.gain.Override(new Vector4(1f, 1f, 1f, gainLift));
        }

        private void SetOverlay(Color rgb, float alpha)
        {
            if (_overlayImage == null) return;
            _overlayImage.color = new Color(rgb.r, rgb.g, rgb.b, Mathf.Clamp01(alpha));
        }

        private void EnsureAudioRig(PlayerController player)
        {
            if (_creakSource == null) _creakSource = Create2DSource("Cutscene_DoorCreak", loop: false, bypassListenerEffects: false);
            if (_windSource == null) _windSource = Create2DSource("Cutscene_RisingWind", loop: true, bypassListenerEffects: false);
            if (_outsideSource == null) _outsideSource = Create2DSource("Cutscene_DistantOutside", loop: true, bypassListenerEffects: false);
            if (_ringSource == null) _ringSource = Create2DSource("Cutscene_EarRing", loop: true, bypassListenerEffects: true);

            if (doorCreakClip == null && _procCreakClip == null) _procCreakClip = BuildDoorCreakPlaceholder();
            if (risingWindClip == null && _procWindClip == null) _procWindClip = BuildRisingWindPlaceholder();
            if (distantOutsideClip == null && _procOutsideClip == null) _procOutsideClip = BuildDistantOutsidePlaceholder();
            if (earRingClip == null && _procRingClip == null) _procRingClip = BuildEarRingPlaceholder();

            AudioListener listener = player != null && player.PlayerCamera != null
                ? player.PlayerCamera.GetComponent<AudioListener>()
                : FindFirstObjectByType<AudioListener>();
            if (listener != null)
            {
                _lowPassFilter = listener.GetComponent<AudioLowPassFilter>();
                if (_lowPassFilter == null)
                    _lowPassFilter = listener.gameObject.AddComponent<AudioLowPassFilter>();
                _lowPassFilter.enabled = true;
                _lowPassFilter.cutoffFrequency = 22000f;
            }
        }

        private AudioSource Create2DSource(string name, bool loop, bool bypassListenerEffects)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 0f;
            src.volume = 0f;
            src.bypassListenerEffects = bypassListenerEffects;
            return src;
        }

        private void PlayOneShotCreak()
        {
            if (_creakSource == null) return;
            _creakSource.clip = doorCreakClip != null ? doorCreakClip : _procCreakClip;
            _creakSource.volume = 0.72f * GameSettingsManager.SfxVolumeScale;
            _creakSource.Play();
        }

        private void StartAmbientCutsceneLoops()
        {
            if (_windSource != null)
            {
                _windSource.clip = risingWindClip != null ? risingWindClip : _procWindClip;
                _windSource.volume = 0f;
                _windSource.Play();
            }
            if (_outsideSource != null)
            {
                _outsideSource.clip = distantOutsideClip != null ? distantOutsideClip : _procOutsideClip;
                _outsideSource.volume = 0f;
                _outsideSource.Play();
            }
            if (_ringSource != null)
            {
                _ringSource.clip = earRingClip != null ? earRingClip : _procRingClip;
                _ringSource.volume = 0f;
                _ringSource.Play();
            }
        }

        private void CleanupTemporaryDoorRig()
        {
            if (_doorReparented)
            {
                if (_doorLeaf != null && _doorLeafOriginalParent != null)
                {
                    _doorLeaf.SetParent(_doorLeafOriginalParent, false);
                    _doorLeaf.localPosition = _doorLeafOriginalLocalPos;
                    _doorLeaf.localRotation = _doorLeafOriginalLocalRot;
                }
                if (_doorBar != null && _doorBarOriginalParent != null)
                {
                    _doorBar.SetParent(_doorBarOriginalParent, false);
                    _doorBar.localPosition = _doorBarOriginalLocalPos;
                    _doorBar.localRotation = _doorBarOriginalLocalRot;
                }
                _doorReparented = false;
            }
            _hingePivot = null;
            _doorLeaf = null;
            _doorBar = null;

            for (int i = 0; i < _tempObjects.Count; i++)
            {
                if (_tempObjects[i] != null)
                    Destroy(_tempObjects[i]);
            }
            _tempObjects.Clear();
            for (int i = 0; i < _tempMaterials.Count; i++)
            {
                if (_tempMaterials[i] != null)
                    Destroy(_tempMaterials[i]);
            }
            _tempMaterials.Clear();
        }

        private void CleanupAfterCompletion()
        {
            StopAndResetAudio();
            if (_volume != null) _volume.weight = 0f;
            SetOverlay(Color.white, 0f);
            if (_pauseCard != null) _pauseCard.SetActive(false);

            var glm = GameLoopManager.Instance;
            glm?.SetRoomToneVolumeMultiplier(1f);
            glm?.FogSystem?.SetAudioVolumeMultiplier(1f);
            glm?.FogSystem?.SetCutscenePaused(false);
            var vm = glm?.Player != null ? glm.Player.GetComponentInChildren<PlayerViewmodelController>(true) : null;
            vm?.SetSunShieldPose(0f);

            _isPlaying = false;
            _isPaused = false;
            _activeRoutine = null;
            _activeDoorTrigger = null;
            _activeDoorCollider = null;
            _stage = Act4CutsceneStage.Idle;
        }

        public void CancelAndRestore()
        {
            CancelAndRestore(restoreGameplayInput: true);
        }

        private void CancelAndRestore(bool restoreGameplayInput)
        {
            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
                _activeRoutine = null;
            }

            if (_isPaused)
            {
                Time.timeScale = 1f;
                _isPaused = false;
            }
            else if (Time.timeScale == 0f)
            {
                Time.timeScale = 1f;
            }

            if (_pauseCard != null) _pauseCard.SetActive(false);
            if (_volume != null) _volume.weight = 0f;
            SetOverlay(Color.white, 0f);
            StopAndResetAudio();

            if (!_floorSwapCompleted)
            {
                if (_hiddenNorthWall != null) _hiddenNorthWall.SetActive(true);
                if (_shiftedAtrium != null) _shiftedAtrium.localPosition = _atriumOriginalLocalPos;
                for (int i = 0; i < _dimmedLights.Count; i++)
                {
                    var e = _dimmedLights[i];
                    if (e.light != null) e.light.intensity = e.originalIntensity;
                }
                CleanupTemporaryDoorRig();
                if (_activeDoorCollider != null) _activeDoorCollider.enabled = true;
                if (_activeDoorTrigger != null) _activeDoorTrigger.ResetTrigger();
            }
            else
            {
                _tempObjects.Clear();
            }
            _hiddenNorthWall = null;
            _shiftedAtrium = null;
            _dimmedLights.Clear();

            var glm = GameLoopManager.Instance;
            glm?.SetRoomToneVolumeMultiplier(1f);
            glm?.FogSystem?.SetAudioVolumeMultiplier(1f);
            glm?.FogSystem?.SetCutscenePaused(false);

            var player = glm != null ? glm.Player : null;
            var vm = player != null ? player.GetComponentInChildren<PlayerViewmodelController>(true) : null;
            vm?.SetSunShieldPose(0f);

            if (restoreGameplayInput && _isPlaying && glm != null && !glm.IsInMainMenu && player != null)
            {
                if (player.IsInCutscene)
                    player.ReleaseCutsceneCamera(player.transform.position, player.transform.eulerAngles.y, 0f, player.DefaultFov);
                else
                    player.SetInputEnabled(true);
                glm.Interactor?.SetInteractionEnabled(true);
                glm.Flashlight?.SetInputEnabled(true);
            }

            _isPlaying = false;
            _stage = Act4CutsceneStage.Idle;
            _activeDoorTrigger = null;
            _activeDoorCollider = null;
            _floorSwapCompleted = false;
        }

        private void StopAndResetAudio()
        {
            if (_creakSource != null) { _creakSource.Stop(); _creakSource.volume = 0f; }
            if (_windSource != null) { _windSource.Stop(); _windSource.volume = 0f; }
            if (_outsideSource != null) { _outsideSource.Stop(); _outsideSource.volume = 0f; }
            if (_ringSource != null) { _ringSource.Stop(); _ringSource.volume = 0f; }
            if (_lowPassFilter != null)
            {
                _lowPassFilter.cutoffFrequency = 22000f;
                _lowPassFilter.enabled = false;
            }
        }

        // --- Lightweight procedural placeholder generators (replaced seamlessly if Inspector clip is assigned) ---
        private static AudioClip BuildDoorCreakPlaceholder()
        {
            const int sr = 22050;
            const float dur = 4.6f;
            int n = Mathf.RoundToInt(sr * dur);
            float[] data = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float u = i / (float)n;
                float env = Mathf.Sin(Mathf.Clamp01(u / 0.08f) * Mathf.PI * 0.5f) * Mathf.Clamp01((1f - u) / 0.14f);
                float stickSlip = 0.6f + 0.4f * Mathf.Sin(t * 9.5f + Mathf.Sin(t * 3.1f) * 2.2f);
                float freq = 115f + 58f * Mathf.Sin(t * 1.45f) + 22f * Mathf.Sin(t * 7.2f);
                phase += 2f * Mathf.PI * freq / sr;
                float metalGroan = Mathf.Sin(phase) * 0.55f + Mathf.Sin(phase * 2.03f) * 0.25f + Mathf.Sin(phase * 3.11f) * 0.12f;
                float grit = HashNoise(i) * 0.08f;
                data[i] = Mathf.Clamp((metalGroan * stickSlip + grit) * env * 0.42f, -1f, 1f);
            }
            var clip = AudioClip.Create("Placeholder_HeavyDoorCreak", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildRisingWindPlaceholder()
        {
            const int sr = 22050;
            const float dur = 6.0f;
            int n = Mathf.RoundToInt(sr * dur);
            float[] data = new float[n];
            float lp = 0f;
            float lp2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)n;
                float x = HashNoise(i + 111);
                float gust = 0.045f + 0.035f * Mathf.Sin(u * Mathf.PI * 2f * 2f);
                lp += (x - lp) * gust;
                lp2 += (lp - lp2) * 0.08f;
                float fade = Mathf.Sin(u * Mathf.PI); // seamless-ish swell
                data[i] = Mathf.Clamp(lp2 * 2.4f * (0.65f + 0.35f * fade), -1f, 1f);
            }
            var clip = AudioClip.Create("Placeholder_RisingWind", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildDistantOutsidePlaceholder()
        {
            const int sr = 22050;
            const float dur = 6.0f;
            int n = Mathf.RoundToInt(sr * dur);
            float[] data = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                lp += (HashNoise(i + 777) - lp) * 0.025f;
                float hum = Mathf.Sin(2f * Mathf.PI * 62f * t) * 0.08f + Mathf.Sin(2f * Mathf.PI * 124f * t) * 0.03f;
                data[i] = Mathf.Clamp((lp * 1.15f + hum) * 0.65f, -1f, 1f);
            }
            var clip = AudioClip.Create("Placeholder_DistantOutside", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildEarRingPlaceholder()
        {
            const int sr = 22050;
            const float dur = 2.0f;
            int n = Mathf.RoundToInt(sr * dur);
            float[] data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                // Gentle 2.4 kHz tone with subtle harmonic (seamless integer-cycle loop)
                data[i] = Mathf.Sin(2f * Mathf.PI * 2400f * t) * 0.72f + Mathf.Sin(2f * Mathf.PI * 3600f * t) * 0.18f;
            }
            var clip = AudioClip.Create("Placeholder_EarRing", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float HashNoise(int s)
        {
            s = (s << 13) ^ s;
            return 1f - ((s * (s * s * 15731 + 789221) + 1376312589) & 0x7fffffff) / 1073741824f;
        }
    }
}

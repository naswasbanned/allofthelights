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
    public enum Act4to5Stage
    {
        Idle,
        CrackAndJolt,
        RumbleStart,
        AccelerateScroll,
        Freefall,
        ImpactBlack,
        LoadAct5,
        WakeUp,
        Completed
    }

    /// <summary>
    /// Persistent cutscene controller for the Act 4 -> Act 5 elevator fall & yellow-corridor wake-up.
    /// - Keeps FULL player WASD + mouse-look freedom inside the elevator cabin during Stages 1-4
    ///   (ZERO jarring teleport on pressing the elevator button!), guarded by an invisible doorway blocker.
    /// - Streams TWO high-res 1024x4096 strips (StripA + StripB = 1024x512 HD per frame!) + parallax layer,
    ///   loaded strictly during the cutscene and unloaded immediately afterward.
    /// - Smoothly collapses the player down to the floor with drowsy closing eyelids & Gaussian DOF blur
    ///   right before impact black, making the yellow-carpet eyelid wake-up feel like one unbroken drop.
    /// </summary>
    public class Act4to5TransitionCutscene : MonoBehaviour
    {
        public static Act4to5TransitionCutscene Instance { get; private set; }

        [Header("Accessibility & Debug")]
        [SerializeField] private bool reduceFlashIntensity = false;
        [Range(0.4f, 1.0f)] [SerializeField] private float reducedScrollSpeedMultiplier = 0.65f;
        [Range(0.2f, 1.0f)] [SerializeField] private float reducedShakeMultiplier = 0.38f;
        [Range(0.2f, 1.0f)] [SerializeField] private float reducedContrastClamp = 0.62f;
        [Range(1.0f, 1.8f)] [SerializeField] private float reducedFadeMultiplier = 1.35f;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [SerializeField] private bool allowDebugHotkey = true;
        [SerializeField] private Key debugStartKey = Key.F8;
#endif

        [Header("Floor Indices & Dual HD Strip Resources")]
        [SerializeField] private int act4EndFloorIndex = 20;
        [SerializeField] private int act5StartFloorIndex = 21;
        [SerializeField] private string stripAResourcePath = "Cutscenes/Act4to5/Act4to5_StripA";
        [SerializeField] private string stripBResourcePath = "Cutscenes/Act4to5/Act4to5_StripB";
        [SerializeField] private string parallaxStripResourcePath = "Cutscenes/Act4to5/Act4to5_ParallaxStrip";
        [SerializeField] private Act4to5StripData stripData;
        [Tooltip("True = newest->oldest (Act 4 first, Hotel Lobby last).")]
        [SerializeField] private bool reverseOrderNewestFirst = true;

        [Header("Phase Durations (~17.0s total)")]
        [SerializeField] private float crackAndJoltDuration = 2.0f;
        [SerializeField] private float rumbleStartDuration = 2.2f;
        [SerializeField] private float accelerateScrollDuration = 5.4f;
        [SerializeField] private float freefallDuration = 1.45f;
        [SerializeField] private float rollerCoasterPlungeDuration = 0.55f;
        [SerializeField] private float impactBlackHoldDuration = 0.18f;
        [SerializeField] private float minLoadBlackHold = 1.25f;
        [SerializeField] private float wakeUpDuration = 4.6f;
        [Range(0.55f, 0.98f)] [SerializeField] private float controlReturnNormalized = 0.80f;

        [Header("Elevator Crack & Shake FX")]
        [Range(0.25f, 0.40f)] [SerializeField] private float doorCrackGapMeters = 0.33f;
        [SerializeField] private float freefallFovAdd = 7.5f;
        [SerializeField] private float slowScrollCyclesPerSec = 0.11f;
        [SerializeField] private float peakScrollCyclesPerSec = 3.8f;
        [SerializeField] private AnimationCurve scrollSpeedCurve = new AnimationCurve(
            new Keyframe(0f, 0f, 0f, 0.15f),
            new Keyframe(0.35f, 0.16f, 0.7f, 0.7f),
            new Keyframe(0.75f, 0.56f, 1.5f, 1.5f),
            new Keyframe(1f, 1f, 2.2f, 0f));
        [SerializeField] private float peakShakeMeters = 0.050f;
        [SerializeField] private float peakShakeRollDeg = 2.6f;

        [Header("Roller-Coaster Plunge & Act 5 Wake-Up Pose")]
        [SerializeField] private float plungeDropMeters = 0.24f;
        [SerializeField] private float plungePitchDeg = 11f;
        [SerializeField] private float plungeRollDeg = -10f;
        [SerializeField] private float wakeEyeHeight = 0.115f;
        [SerializeField] private float wakeRollDeg = -40f;
        [SerializeField] private float wakePitchDeg = -11f;
        [SerializeField] private float wakeYawOffsetDeg = 4f;
        [SerializeField] private float wakeStartFov = 68f;
        [SerializeField] private float wakePeakBlurRadius = 1.0f;

        [Header("Audio (CC0 clips — ProceduralAudioBank overrides used if empty)")]
        [SerializeField] private AudioClip slamCrackClip;
        [SerializeField] private AudioClip cableCreakLoopClip;
        [SerializeField] private AudioClip windRoarLoopClip;
        [SerializeField] private AudioClip fallWhooshLoopClip;
        [SerializeField] private AudioClip elevRailLoopClip;
        [SerializeField] private AudioClip railScrapeClip;
        [SerializeField] private AudioClip impactThudClip;
        [SerializeField] private AudioClip wakeBreathClip;
        [SerializeField] private AudioClip earRingClip;
        [Range(0f, 1f)] [SerializeField] private float slamVolume = 0.92f;
        [Range(0f, 1f)] [SerializeField] private float creakMaxVolume = 0.80f;
        [Range(0f, 1f)] [SerializeField] private float windMaxVolume = 0.52f;
        [Range(0f, 1f)] [SerializeField] private float fallWhooshMaxVolume = 0.62f;
        [Range(0f, 1f)] [SerializeField] private float elevRailMaxVolume = 0.76f;
        [Range(0f, 1f)] [SerializeField] private float railScrapeVolume = 0.72f;
        [Range(0f, 1f)] [SerializeField] private float impactVolume = 0.96f;
        [Range(0f, 1f)] [SerializeField] private float wakeBreathVolume = 0.58f;
        [Range(0f, 0.2f)] [SerializeField] private float earRingVolume = 0.065f;
        [SerializeField] private float freefallLowPassHz = 380f;
        [SerializeField] private float impactLowPassHz = 260f;

        // Public telemetry
        public bool IsPlaying => _isPlaying;
        public bool IsPaused => _isPaused;
        public Act4to5Stage CurrentStage => _stage;
        public float ElapsedSeconds => _elapsed;
        public float CurrentScrollV => _scrollV;
        public float CurrentBlur => _blur;
        public bool ReduceFlashIntensity { get => reduceFlashIntensity; set => reduceFlashIntensity = value; }
        public double LastLoadMs { get; private set; }
        public double LastUnloadMs { get; private set; }
        public long LoadedStripBytesEstimate { get; private set; }

        private bool _isPlaying;
        private bool _isPaused;
        private bool _floorSwapped;
        private float _elapsed;
        private float _scrollV;
        private float _parallaxV;
        private float _blur;
        private Act4to5Stage _stage = Act4to5Stage.Idle;
        private Coroutine _activeRoutine;

        private ElevatorController _activeElevator;
        private float _origCabinLightIntensity;
        private Color _origCabinLightColor;
        private Quaternion _origCabinLightRot;
        private bool _savedCabinLight;
        private readonly List<GameObject> _shaftObjects = new List<GameObject>();
        private GameObject _shaftVisualGroup;
        private Transform _lipCurtain;
        private Material _scrollMat;
        private Material _shaftDarkMat;
        private Light _sweepLight;
        private Texture2D _loadedStripA;
        private Texture2D _loadedStripB;
        private Texture2D _loadedParallaxStrip;

        private Volume _volume;
        private VolumeProfile _volumeProfile;
        private DepthOfField _dof;
        private Vignette _vignette;

        private Canvas _overlayCanvas;
        private Image _blackOverlay;
        private RectTransform _eyelidTop;
        private RectTransform _eyelidBottom;
        private GameObject _pauseCard;

        private AudioSource _sfxSource;
        private AudioSource _creakSource;
        private AudioSource _windSource;
        private AudioSource _whooshSource;
        private AudioSource _railSource;
        private AudioSource _scrapeSource;
        private AudioSource _breathSource;
        private AudioSource _ringSource;
        private AudioLowPassFilter _lowPass;
        private AudioClip _procRingClip;

        private static readonly int StripAId = Shader.PropertyToID("_StripA");
        private static readonly int StripBId = Shader.PropertyToID("_StripB");
        private static readonly int ParallaxTexId = Shader.PropertyToID("_ParallaxTex");
        private static readonly int ScrollOffsetId = Shader.PropertyToID("_ScrollOffset");
        private static readonly int ParallaxOffsetId = Shader.PropertyToID("_ParallaxOffset");
        private static readonly int BlurAmountId = Shader.PropertyToID("_BlurAmount");
        private static readonly int ParallaxAmountId = Shader.PropertyToID("_ParallaxAmount");
        private static readonly int ExposureId = Shader.PropertyToID("_Exposure");
        private static readonly int ContrastLimitId = Shader.PropertyToID("_ContrastLimit");
        private static readonly int FadeBlackId = Shader.PropertyToID("_FadeBlack");
        private static readonly int StreakBoostId = Shader.PropertyToID("_StreakBoost");

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        private void OnDestroy()
        {
            CancelAndRestore(restoreGameplayInput: false);
            if (_procRingClip != null) Destroy(_procRingClip);
            if (_volumeProfile != null) Destroy(_volumeProfile);
            if (Instance == this) Instance = null;
        }

        private void OnDisable()
        {
            if (_isPlaying) CancelAndRestore(restoreGameplayInput: false);
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (_isPlaying)
            {
                if (!_isPaused) _elapsed += Time.unscaledDeltaTime;
                if (kb.escapeKey.wasPressedThisFrame) TogglePause();
                return;
            }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (allowDebugHotkey && kb[debugStartKey].wasPressedThisFrame)
            {
                var glm = GameLoopManager.Instance;
                if (glm != null && !glm.IsInMainMenu) DebugStartFromBeginning();
            }
#endif
        }

        public bool TryBeginFromElevator(ElevatorController elev)
        {
            if (_isPlaying) return true;
            var glm = GameLoopManager.Instance;
            if (glm == null || glm.CurrentFloor == null) return false;
            if (glm.CurrentFloorIndex != act4EndFloorIndex && !glm.CurrentFloor.freeFallClimaxOnCloses) return false;
            BeginInternal(elev ?? glm.Elevator, startStage: Act4to5Stage.CrackAndJolt);
            return true;
        }

        [ContextMenu("Debug: Trigger Transition From Start")]
        public void DebugStartFromBeginning()
        {
            if (_isPlaying) return;
            var glm = GameLoopManager.Instance;
            if (glm == null) return;
            if (glm.CurrentFloorIndex != act4EndFloorIndex)
                glm.JumpToFloorPreview(act4EndFloorIndex, keepCursorUnlocked: false);
            BeginInternal(glm.Elevator, startStage: Act4to5Stage.CrackAndJolt);
        }

        [ContextMenu("Debug: Trigger Act 5 Wake-Up Only")]
        public void DebugTriggerWakeUpOnly()
        {
            if (_isPlaying) CancelAndRestore(restoreGameplayInput: false);
            var glm = GameLoopManager.Instance;
            if (glm == null) return;
            BeginInternal(glm.Elevator, startStage: Act4to5Stage.LoadAct5);
        }

        public void DebugJumpToStage(Act4to5Stage targetStage)
        {
            var glm = GameLoopManager.Instance;
            if (glm == null) return;
            CancelAndRestore(restoreGameplayInput: false);
            if (targetStage < Act4to5Stage.LoadAct5 && glm.CurrentFloorIndex != act4EndFloorIndex)
                glm.JumpToFloorPreview(act4EndFloorIndex, keepCursorUnlocked: false);
            BeginInternal(glm.Elevator, startStage: targetStage);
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
            if (_sfxSource != null) { if (paused) _sfxSource.Pause(); else _sfxSource.UnPause(); }
            if (_creakSource != null) { if (paused) _creakSource.Pause(); else _creakSource.UnPause(); }
            if (_windSource != null) { if (paused) _windSource.Pause(); else _windSource.UnPause(); }
            if (_whooshSource != null) { if (paused) _whooshSource.Pause(); else _whooshSource.UnPause(); }
            if (_railSource != null) { if (paused) _railSource.Pause(); else _railSource.UnPause(); }
            if (_scrapeSource != null) { if (paused) _scrapeSource.Pause(); else _scrapeSource.UnPause(); }
            if (_breathSource != null) { if (paused) _breathSource.Pause(); else _breathSource.UnPause(); }
            if (_ringSource != null) { if (paused) _ringSource.Pause(); else _ringSource.UnPause(); }
            if (_pauseCard != null) _pauseCard.SetActive(paused);
            PlayerController.LockCursor(!paused);
        }

        private void BeginInternal(ElevatorController elev, Act4to5Stage startStage)
        {
            _isPlaying = true;
            _isPaused = false;
            _floorSwapped = false;
            _elapsed = 0f;
            // Start strip at slice 1 (f16_skybridges) so after LIVE Floor 19 drops away, the next floor up flashes past!
            _scrollV = reverseOrderNewestFirst ? (1f - 1.5f / 16f) : (1.5f / 16f);
            _parallaxV = _scrollV;
            _blur = 0f;
            _stage = startStage;
            _activeElevator = elev;
            _activeElevator?.SetTransitionLock(true);

            _activeRoutine = StartCoroutine(TransitionRoutine(startStage));
        }

        private IEnumerator TransitionRoutine(Act4to5Stage startStage)
        {
            var glm = GameLoopManager.Instance;
            var player = glm != null ? glm.Player : FindFirstObjectByType<PlayerController>();
            var interactor = glm != null ? glm.Interactor : FindFirstObjectByType<PlayerInteractor>();
            var flashlight = glm != null ? glm.Flashlight : FindFirstObjectByType<FlashlightController>();
            var vm = player != null ? player.GetComponentInChildren<PlayerViewmodelController>(true) : null;

            // LOCK WASD movement, interact & flashlight strictly inside the cabin during the fall,
            // while KEEPING FREE MOUSE-LOOK so the player can look around the cracking cabin & shaft!
            interactor?.SetInteractionEnabled(false);
            flashlight?.SetInputEnabled(false);
            if (flashlight != null && flashlight.IsOn) flashlight.SetState(false, silent: false);
            player?.ClearCutsceneAdditiveFX();
            PlayerController.LockCursor(true);

            EnsureOverlayAndVolume();
            EnsureAudioRig(player);

            float fadeMul = reduceFlashIntensity ? reducedFadeMultiplier : 1.0f;
            float shakeMul = reduceFlashIntensity ? reducedShakeMultiplier : 1.0f;
            float speedMul = reduceFlashIntensity ? reducedScrollSpeedMultiplier : 1.0f;
            float contrastCap = reduceFlashIntensity ? reducedContrastClamp : 1.0f;

            Vector3 elevPos = _activeElevator != null ? _activeElevator.transform.position : new Vector3(-15.50f, 0f, -6.00f);
            Transform elevTr = _activeElevator != null ? _activeElevator.transform : null;
            float baseFov = (player != null && player.DefaultFov > 1f) ? player.DefaultFov : 72f;
            float standY = glm != null && glm.Config != null ? glm.Config.standCameraY : 1.62f;

            // Keep FULL WASD movement + mouse-look freedom during CrackAndJolt, RumbleStart & AccelerateScroll
            // (guarded inside the cabin). Movement locks ONLY once Freefall begins (floating/falling)!
            if (startStage <= Act4to5Stage.AccelerateScroll && player != null)
            {
                float startYaw = elevTr != null ? (elevTr.eulerAngles.y + 90f) : player.transform.eulerAngles.y;
                float startPitch = player.CurrentPitch;
                player.SetLookOnlyMode(false);
                player.SetInputEnabled(true);
                if (startStage == Act4to5Stage.AccelerateScroll)
                {
                    Vector3 centerWorld = elevTr != null
                        ? elevTr.TransformPoint(new Vector3(-0.22f, 0.05f, 0.0f))
                        : (elevPos + new Vector3(-0.22f, 0.05f, 0.0f));
                    player.ReleaseCutsceneCamera(centerWorld, startYaw, startPitch, baseFov);
                }
            }
            else if (startStage == Act4to5Stage.Freefall && player != null)
            {
                Vector3 centerWorld = elevTr != null
                    ? elevTr.TransformPoint(new Vector3(-0.22f, 0.05f, 0.0f))
                    : (elevPos + new Vector3(-0.22f, 0.05f, 0.0f));
                float startYaw = elevTr != null ? (elevTr.eulerAngles.y + 90f) : player.transform.eulerAngles.y;
                player.ReleaseCutsceneCamera(centerWorld, startYaw, player.CurrentPitch, baseFov);
                player.SetLookOnlyMode(true);
            }
            else
            {
                player?.SetInputEnabled(false);
            }

            void ApplyLockedCabinCam(Vector3 localOffset, float pitchOffsetDeg, float rollDeg, float fovOffset)
            {
                if (player == null) return;
                // Strictly clamp inside cabin bounds so player NEVER clips through the 3.06m ceiling or floor!
                // Note: cameraPivot is local to player (who faces +X when yaw = elevYaw+90).
                Vector3 clamped = new Vector3(
                    Mathf.Clamp(localOffset.z, -0.35f, 0.35f),
                    Mathf.Clamp(localOffset.y, -0.45f, 0.45f),
                    Mathf.Clamp(localOffset.x, -0.45f, 0.45f));
                player.SetCutsceneAdditiveFX(clamped, rollDeg, fovOffset);
            }
            if (startStage <= Act4to5Stage.Freefall)
                ApplyLockedCabinCam(Vector3.zero, 0f, 0f, 0f);

            Light cabLight = _activeElevator != null ? _activeElevator.CabinLight : null;
            if (cabLight != null)
            {
                _origCabinLightIntensity = cabLight.intensity;
                _origCabinLightColor = cabLight.color;
                _origCabinLightRot = cabLight.transform.localRotation;
                _savedCabinLight = true;
            }

            if (startStage <= Act4to5Stage.Freefall)
            {
                LoadStripTextures();
                BuildShaftRig();
                // Keep shaft walls & strip HIDDEN initially so Stage 1 & early Stage 2 show LIVE real Floor 19!
                SetShaftVisualActive(startStage >= Act4to5Stage.AccelerateScroll);
                if (_lipCurtain != null)
                {
                    _lipCurtain.gameObject.SetActive(false);
                    _lipCurtain.localPosition = new Vector3(1.88f, 3.60f, 0f);
                }
                SetShaftShader(0f, 0f, 0f, 0f);
                SetBlackOverlay(0f);
                SetEyelids(0f);
                ApplyWakePostEffects(0f, 0f, 0f);
            }

            float crackLerp = 0.22f;
            if (_activeElevator != null)
            {
                float fullGap = Mathf.Abs(_activeElevator.RightDoorOpenPos.z - _activeElevator.LeftDoorOpenPos.z)
                              - Mathf.Abs(_activeElevator.RightDoorClosedPos.z - _activeElevator.LeftDoorClosedPos.z);
                if (fullGap > 0.05f)
                    crackLerp = Mathf.Clamp(doorCrackGapMeters / fullGap, 0.14f, 0.34f);
            }

            // --- STAGE 1: CrackAndJolt (0 - 2.0s) — Player moves freely, ZERO teleport! ---
            if (startStage <= Act4to5Stage.CrackAndJolt)
            {
                _stage = Act4to5Stage.CrackAndJolt;
                glm?.NotifyElevatorRideStarted();
                glm?.SetRoomToneVolumeMultiplier(0.25f);

                Transform lDoor = _activeElevator != null ? _activeElevator.LeftDoor : null;
                Transform rDoor = _activeElevator != null ? _activeElevator.RightDoor : null;
                Vector3 lClosed = _activeElevator != null ? _activeElevator.LeftDoorClosedPos : Vector3.zero;
                Vector3 rClosed = _activeElevator != null ? _activeElevator.RightDoorClosedPos : Vector3.zero;
                Vector3 lCrack = _activeElevator != null ? Vector3.Lerp(lClosed, _activeElevator.LeftDoorOpenPos, crackLerp) : lClosed;
                Vector3 rCrack = _activeElevator != null ? Vector3.Lerp(rClosed, _activeElevator.RightDoorOpenPos, crackLerp) : rClosed;
                Vector3 lStart = lDoor != null ? lDoor.localPosition : lClosed;
                Vector3 rStart = rDoor != null ? rDoor.localPosition : rClosed;

                ProceduralAudioBank.PlayElevatorDoors(elevPos);
                bool slammed = false;
                float t = 0f;
                float dur = crackAndJoltDuration;
                while (t < dur)
                {
                    t += Time.deltaTime;
                    float u = Mathf.Clamp01(t / dur);
                    if (u < 0.32f)
                    {
                        float k = Mathf.SmoothStep(0f, 1f, u / 0.32f);
                        if (lDoor != null) lDoor.localPosition = Vector3.Lerp(lStart, lClosed, k);
                        if (rDoor != null) rDoor.localPosition = Vector3.Lerp(rStart, rClosed, k);
                    }
                    else if (u < 0.62f)
                    {
                        float k = 1f - Mathf.Pow(1f - Mathf.Clamp01((u - 0.32f) / 0.30f), 2.4f);
                        if (lDoor != null) lDoor.localPosition = Vector3.Lerp(lClosed, lCrack, k);
                        if (rDoor != null) rDoor.localPosition = Vector3.Lerp(rClosed, rCrack, k);
                    }
                    else if (!slammed)
                    {
                        slammed = true;
                        if (lDoor != null) lDoor.localPosition = lCrack;
                        if (rDoor != null) rDoor.localPosition = rCrack;
                        PlayOneShot(_sfxSource, slamCrackClip != null ? slamCrackClip : ProceduralAudioBank.ElevatorSlamCrackClip, slamVolume);
                    }

                    float jolt = 0f;
                    if (slammed)
                    {
                        float jt = (u - 0.62f) / 0.38f;
                        jolt = Mathf.Exp(-jt * 5.2f) * Mathf.Sin(jt * 36f) * 0.048f * shakeMul;
                    }
                    ApplyLockedCabinCam(new Vector3(jolt * 0.35f, jolt, 0f), 0f, jolt * 42f, 0f);
                    yield return null;
                }
                if (lDoor != null) lDoor.localPosition = lCrack;
                if (rDoor != null) rDoor.localPosition = rCrack;
            }
            else if (startStage <= Act4to5Stage.Freefall && _activeElevator != null)
            {
                if (_activeElevator.LeftDoor != null)
                    _activeElevator.LeftDoor.localPosition = Vector3.Lerp(_activeElevator.LeftDoorClosedPos, _activeElevator.LeftDoorOpenPos, crackLerp);
                if (_activeElevator.RightDoor != null)
                    _activeElevator.RightDoor.localPosition = Vector3.Lerp(_activeElevator.RightDoorClosedPos, _activeElevator.RightDoorOpenPos, crackLerp);
            }

            // --- STAGE 2: RumbleStart (2.0 - 4.2s) — Live Floor 19 drops behind concrete slab -> seamless strip reveal! ---
            if (startStage <= Act4to5Stage.RumbleStart)
            {
                _stage = Act4to5Stage.RumbleStart;
                StartLoop(_creakSource, cableCreakLoopClip != null ? cableCreakLoopClip : ProceduralAudioBank.CableCreakLoopClip, 0f);
                StartLoop(_windSource, windRoarLoopClip != null ? windRoarLoopClip : ProceduralAudioBank.ShaftWindRoarLoopClip, 0f);
                StartLoop(_railSource, elevRailLoopClip != null ? elevRailLoopClip : ProceduralAudioBank.ElevRailLoopClip, 0f);
                StartLoop(_whooshSource, fallWhooshLoopClip != null ? fallWhooshLoopClip : ProceduralAudioBank.FallWhooshClip, 0f);

                bool stripSwappedIn = false;
                float t = 0f;
                float dur = rumbleStartDuration;
                float dir = reverseOrderNewestFirst ? -1f : 1f;
                if (_lipCurtain != null) _lipCurtain.gameObject.SetActive(true);

                while (t < dur)
                {
                    t += Time.deltaTime;
                    float u = Mathf.Clamp01(t / dur);

                    // Physical concrete shaft floor-lip sweeps upward across doorway (Y: -2.0 -> +4.2 -> mimics cabin dropping BELOW F19!)
                    // Wait on live F19 until u=0.22, wipe smoothly across opening u=0.22..0.72, reveal already-moving shaft strip behind it!
                    if (_lipCurtain != null)
                    {
                        float wipeU = Mathf.Clamp01((u - 0.22f) / 0.50f);
                        float curtainY = Mathf.Lerp(-2.15f, 4.35f, wipeU);
                        _lipCurtain.localPosition = new Vector3(1.88f, curtainY, 0f);
                        _lipCurtain.gameObject.SetActive(wipeU > 0.001f && wipeU < 0.999f);
                    }

                    // At u=0.48 the concrete slab covers the 33cm crack cleanly -> swap in moving HD strip with zero pop!
                    if (!stripSwappedIn && u >= 0.48f)
                    {
                        stripSwappedIn = true;
                        SetShaftVisualActive(true);
                    }

                    if (stripSwappedIn)
                    {
                        float su = Mathf.Clamp01((u - 0.48f) / 0.52f);
                        float speed = Mathf.Lerp(slowScrollCyclesPerSec * 1.4f, slowScrollCyclesPerSec * 2.2f, su) * speedMul;
                        _scrollV = Mathf.Repeat(_scrollV + dir * speed * Time.deltaTime, 1f);
                        _parallaxV = Mathf.Repeat(_parallaxV + dir * speed * 0.56f * Time.deltaTime, 1f);
                        _blur = Mathf.Lerp(0.24f, 0.28f, su);
                        SetShaftShader(_blur, 0f, 0f, 0f);
                        UpdateSweepLight(_scrollV, Mathf.Lerp(10f, 16f, su), su);
                    }
                    else
                    {
                        // Subtle drop sensation while viewing live real Floor 19 through doorway crack
                        UpdateSweepLight(_scrollV, 0f, 0f);
                    }

                    if (cabLight != null)
                    {
                        cabLight.intensity = Mathf.Lerp(_origCabinLightIntensity, _origCabinLightIntensity * 0.48f, u);
                        float sway = Mathf.Sin(t * 2.1f) * 6.5f * u;
                        cabLight.transform.localRotation = _origCabinLightRot * Quaternion.Euler(sway, 0f, sway * 0.6f);
                    }
                    float ambScale = GameSettingsManager.AmbienceVolumeScale;
                    if (_creakSource != null) _creakSource.volume = Mathf.Lerp(0.08f, creakMaxVolume * 0.85f, u) * ambScale;
                    if (_railSource != null) _railSource.volume = Mathf.Lerp(0.10f, elevRailMaxVolume * 0.72f, u) * ambScale;
                    if (_windSource != null) _windSource.volume = Mathf.Lerp(0f, windMaxVolume * 0.34f, u) * ambScale;
                    if (_whooshSource != null) _whooshSource.volume = Mathf.Lerp(0f, fallWhooshMaxVolume * 0.28f, u) * ambScale;

                    float sh = Mathf.Lerp(0.004f, 0.015f, u) * shakeMul;
                    ApplyLockedCabinCam(
                        new Vector3(Mathf.Sin(t * 23f) * sh * 0.6f, Mathf.Cos(t * 37f) * sh, Mathf.Sin(t * 29f) * sh * 0.5f),
                        0f,
                        Mathf.Sin(t * 17f) * 0.55f * u * shakeMul,
                        0f);
                    yield return null;
                }

                if (!stripSwappedIn) SetShaftVisualActive(true);
                if (_lipCurtain != null) _lipCurtain.gameObject.SetActive(false);
            }

            // --- STAGE 3: AccelerateScroll (4.0 - 10.0s) — Free movement + ease-in HD shaft fall ---
            if (startStage <= Act4to5Stage.AccelerateScroll)
            {
                _stage = Act4to5Stage.AccelerateScroll;
                if (_creakSource != null && !_creakSource.isPlaying)
                    StartLoop(_creakSource, cableCreakLoopClip != null ? cableCreakLoopClip : ProceduralAudioBank.CableCreakLoopClip, creakMaxVolume * 0.85f);
                if (_windSource != null && !_windSource.isPlaying)
                    StartLoop(_windSource, windRoarLoopClip != null ? windRoarLoopClip : ProceduralAudioBank.ShaftWindRoarLoopClip, windMaxVolume * 0.34f);
                if (_railSource != null && !_railSource.isPlaying)
                    StartLoop(_railSource, elevRailLoopClip != null ? elevRailLoopClip : ProceduralAudioBank.ElevRailLoopClip, elevRailMaxVolume * 0.72f);
                if (_whooshSource != null && !_whooshSource.isPlaying)
                    StartLoop(_whooshSource, fallWhooshLoopClip != null ? fallWhooshLoopClip : ProceduralAudioBank.FallWhooshClip, fallWhooshMaxVolume * 0.28f);

                bool scrape1 = false, scrape2 = false;

                float t = 0f;
                float dur = accelerateScrollDuration;
                float dir = reverseOrderNewestFirst ? -1f : 1f;
                string[] spinCodes = { "19", "16", "14", "12", "10", "7", "3", "L", "??" };
                if (startStage == Act4to5Stage.AccelerateScroll)
                    _scrollV = reverseOrderNewestFirst ? 0.92f : 0.08f;

                int lastCode = -1;
                while (t < dur)
                {
                    t += Time.deltaTime;
                    float u = Mathf.Clamp01(t / dur);
                    float curve = scrollSpeedCurve.Evaluate(u);
                    float speed = Mathf.Lerp(slowScrollCyclesPerSec, peakScrollCyclesPerSec, curve) * speedMul;
                    _scrollV = Mathf.Repeat(_scrollV + dir * speed * Time.deltaTime, 1f);
                    _parallaxV = Mathf.Repeat(_parallaxV + dir * speed * 0.55f * Time.deltaTime, 1f);

                    _blur = Mathf.Lerp(0.14f, 0.92f, Mathf.Pow(u, 0.92f));
                    float contrast = Mathf.Lerp(0f, contrastCap, Mathf.SmoothStep(0.35f, 1.0f, u));
                    float streak = Mathf.SmoothStep(0.45f, 1.0f, u);
                    SetShaftShader(_blur, contrast, 0f, streak);
                    UpdateSweepLight(_scrollV, Mathf.Lerp(14f, 34f, u), u);

                    if (cabLight != null)
                    {
                        float sway = Mathf.Sin(t * (2.5f + u * 2.5f)) * Mathf.Lerp(6.5f, 14f, u);
                        cabLight.intensity = Mathf.Lerp(_origCabinLightIntensity * 0.48f, _origCabinLightIntensity * 0.24f, u);
                        cabLight.transform.localRotation = _origCabinLightRot * Quaternion.Euler(sway, 0f, sway * 0.8f);
                    }
                    float ambScale = GameSettingsManager.AmbienceVolumeScale;
                    if (_windSource != null) { _windSource.volume = Mathf.Lerp(windMaxVolume * 0.34f, windMaxVolume, u) * ambScale; _windSource.pitch = Mathf.Lerp(0.92f, 1.24f, u); }
                    if (_whooshSource != null) { _whooshSource.volume = Mathf.Lerp(fallWhooshMaxVolume * 0.28f, fallWhooshMaxVolume, u) * ambScale; _whooshSource.pitch = Mathf.Lerp(0.88f, 1.18f, u); }
                    if (_railSource != null) { _railSource.volume = Mathf.Lerp(elevRailMaxVolume * 0.72f, elevRailMaxVolume, u) * ambScale; _railSource.pitch = Mathf.Lerp(0.95f, 1.38f, u); }
                    if (_creakSource != null) { _creakSource.volume = Mathf.Lerp(creakMaxVolume * 0.85f, creakMaxVolume, u) * ambScale; _creakSource.pitch = Mathf.Lerp(0.92f, 1.12f, u); }
                    if (!scrape1 && u >= 0.28f)
                    {
                        scrape1 = true;
                        PlayOneShot(_scrapeSource, railScrapeClip != null ? railScrapeClip : ProceduralAudioBank.RailScrapeClip, railScrapeVolume);
                    }
                    if (!scrape2 && u >= 0.72f)
                    {
                        scrape2 = true;
                        if (_scrapeSource != null) _scrapeSource.pitch = 1.16f;
                        PlayOneShot(_scrapeSource, railScrapeClip != null ? railScrapeClip : ProceduralAudioBank.RailScrapeClip, railScrapeVolume * 0.92f);
                    }

                    int ci = Mathf.FloorToInt(t * (3f + u * 9f)) % spinCodes.Length;
                    if (ci != lastCode && _activeElevator != null)
                    {
                        lastCode = ci;
                        _activeElevator.SetFloorDisplay(spinCodes[ci], Color.Lerp(ArtPalette.LightElevatorCabin, ArtPalette.SignalDanger, u));
                    }

                    float sh = Mathf.Lerp(0.014f, peakShakeMeters, u) * shakeMul;
                    float rollSh = Mathf.Sin(t * (22f + u * 26f)) * Mathf.Lerp(0.55f, peakShakeRollDeg, u) * shakeMul;
                    ApplyLockedCabinCam(
                        new Vector3(Mathf.Sin(t * 37f) * sh * 0.7f, Mathf.Cos(t * 53f) * sh, Mathf.Sin(t * 41f) * sh * 0.45f),
                        Mathf.Lerp(0f, 3.0f, u),
                        rollSh,
                        Mathf.Lerp(0f, 2.0f, u));
                    yield return null;
                }
            }

            // --- STAGE 4: Freefall (Weightless Apex, ~1.45s) — NOW lock WASD movement while floating (keep free mouse-look!) ---
            if (startStage <= Act4to5Stage.Freefall)
            {
                _stage = Act4to5Stage.Freefall;
                player?.SetLookOnlyMode(true);
                SetShaftVisualActive(true);
                float t = 0f;
                float dur = freefallDuration;
                float dir = reverseOrderNewestFirst ? -1f : 1f;
                while (t < dur)
                {
                    t += Time.deltaTime;
                    float u = Mathf.Clamp01(t / dur);
                    // Slow down cleanly at the crest of floating weightlessness so player feels suspended & conscious!
                    float floatCurve = Mathf.Lerp(0.85f, 0.28f, Mathf.SmoothStep(0f, 0.72f, u));
                    float speed = peakScrollCyclesPerSec * speedMul * floatCurve;
                    _scrollV = Mathf.Repeat(_scrollV + dir * speed * Time.deltaTime, 1f);
                    _parallaxV = Mathf.Repeat(_parallaxV + dir * speed * 0.55f * Time.deltaTime, 1f);

                    // Stay fully VISIBLE while floating (zero premature fade-out!)
                    _blur = Mathf.Lerp(0.92f, 0.58f, u);
                    SetShaftShader(_blur, contrastCap * 0.85f, 0.0f, Mathf.Lerp(1.0f, 0.55f, u));
                    UpdateSweepLight(_scrollV, Mathf.Lerp(30f, 18f, u), 0.75f);

                    // Sudden hushed weightless silence (like hitting zero-G at a coaster crest)
                    if (_lowPass != null)
                        _lowPass.cutoffFrequency = Mathf.Lerp(22000f, freefallLowPassHz, Mathf.Pow(u, 0.35f));
                    float ambScale = GameSettingsManager.AmbienceVolumeScale;
                    if (_windSource != null) _windSource.volume = Mathf.Lerp(windMaxVolume, windMaxVolume * 0.14f, Mathf.SmoothStep(0f, 0.55f, u)) * ambScale;
                    if (_whooshSource != null) _whooshSource.volume = Mathf.Lerp(fallWhooshMaxVolume, fallWhooshMaxVolume * 0.10f, Mathf.SmoothStep(0f, 0.50f, u)) * ambScale;
                    if (_railSource != null) _railSource.volume = Mathf.Lerp(elevRailMaxVolume, elevRailMaxVolume * 0.08f, Mathf.SmoothStep(0f, 0.45f, u)) * ambScale;
                    if (_creakSource != null) _creakSource.volume = Mathf.Lerp(creakMaxVolume, creakMaxVolume * 0.12f, u) * ambScale;

                    // Smooth controlled zero-G weightless float (strictly capped at +0.20m — NEVER hits ceiling!)
                    float lift = Mathf.Sin(u * Mathf.PI * 0.65f) * 0.20f;
                    float fovOff = Mathf.Lerp(2.0f, freefallFovAdd, Mathf.SmoothStep(0f, 0.75f, u));
                    ApplyLockedCabinCam(new Vector3(0f, lift, 0f), Mathf.Lerp(3f, 6f, u), Mathf.Sin(t * 5.2f) * 1.1f * shakeMul, fovOff);
                    yield return null;
                }
            }

            // --- STAGE 5: Sudden Roller-Coaster Plunge (0.26s) -> INSTANT 100% BLACKOUT (ZERO delay, unconscious on impact!) ---
            if (startStage <= Act4to5Stage.ImpactBlack)
            {
                _stage = Act4to5Stage.ImpactBlack;
                float dir = reverseOrderNewestFirst ? -1f : 1f;
                float t = 0f;
                float dur = Mathf.Max(0.50f, rollerCoasterPlungeDuration);

                // Brief violent drop surge right into the floor — still fully conscious until the exact frame of impact!
                float ambScale = GameSettingsManager.AmbienceVolumeScale;
                if (_lowPass != null) _lowPass.cutoffFrequency = 2600f;
                if (_windSource != null) { _windSource.volume = windMaxVolume * ambScale; _windSource.pitch = 1.32f; }
                if (_whooshSource != null) { _whooshSource.volume = fallWhooshMaxVolume * ambScale; _whooshSource.pitch = 1.28f; }
                if (_railSource != null) { _railSource.volume = elevRailMaxVolume * ambScale; _railSource.pitch = 1.48f; }

                while (t < dur)
                {
                    t += Time.deltaTime;
                    float u = Mathf.Clamp01(t / dur);
                    float plunge = u * u * u; // whip-fast roller-coaster drop acceleration!

                    float speed = peakScrollCyclesPerSec * speedMul * Mathf.Lerp(0.6f, 2.2f, plunge);
                    _scrollV = Mathf.Repeat(_scrollV + dir * speed * Time.deltaTime, 1f);
                    _parallaxV = Mathf.Repeat(_parallaxV + dir * speed * 0.55f * Time.deltaTime, 1f);
                    _blur = 1.0f;
                    SetShaftShader(1.0f, contrastCap, 0.0f, 1.0f);
                    UpdateSweepLight(_scrollV, Mathf.Lerp(22f, 40f, plunge), 1.0f);

                    float dropY = Mathf.Lerp(0.18f, -Mathf.Max(0.26f, plungeDropMeters), plunge);
                    float pitchOff = Mathf.Lerp(6f, plungePitchDeg, plunge);
                    float roll = Mathf.Lerp(0f, plungeRollDeg, plunge) * shakeMul;
                    float fovOff = Mathf.Lerp(freefallFovAdd, freefallFovAdd + 5.5f, plunge);
                    ApplyLockedCabinCam(new Vector3(plunge * 0.08f, dropY, 0f), pitchOff, roll, fovOff);
                    yield return null;
                }

                // INSTANT HARD CUT TO BLACK (NO eyelid droop delay, NO white flash — instant unconsciousness!)
                if (_windSource != null) { _windSource.Stop(); _windSource.volume = 0f; _windSource.pitch = 1f; }
                if (_whooshSource != null) { _whooshSource.Stop(); _whooshSource.volume = 0f; _whooshSource.pitch = 1f; }
                if (_railSource != null) { _railSource.Stop(); _railSource.volume = 0f; _railSource.pitch = 1f; }
                if (_scrapeSource != null) { _scrapeSource.Stop(); _scrapeSource.volume = 0f; _scrapeSource.pitch = 1f; }
                if (_creakSource != null) { _creakSource.Stop(); _creakSource.volume = 0f; _creakSource.pitch = 1f; }
                if (_lowPass != null) _lowPass.cutoffFrequency = impactLowPassHz;
                if (vm != null) vm.SetCutsceneHidden(true);
                player?.SetLookOnlyMode(false);
                player?.SetInputEnabled(false);
                player?.ClearCutsceneAdditiveFX();
                SetBlackOverlay(1f);
                SetEyelids(1f);
                PlayOneShot(_sfxSource, impactThudClip != null ? impactThudClip : ProceduralAudioBank.FallImpactThudClip, impactVolume);

                yield return null;
                float bt = 0f;
                while (bt < impactBlackHoldDuration * fadeMul)
                {
                    bt += Time.deltaTime;
                    SetBlackOverlay(1f);
                    yield return null;
                }
            }

            // --- STAGE 6: LoadAct5 behind 100% closed black eyelids ---
            _stage = Act4to5Stage.LoadAct5;
            SetBlackOverlay(1f);
            SetEyelids(1f);
            yield return null;

            CleanupShaftRigAndUnloadStrips();
            RestoreCabinLight();

            Stopwatch holdSw = Stopwatch.StartNew();
            Stopwatch loadSw = Stopwatch.StartNew();
            if (glm != null)
            {
                glm.LoadFloor(act5StartFloorIndex, spawnInsideElevator: false);
                _floorSwapped = true;

                player?.SetInputEnabled(false);
                interactor?.SetInteractionEnabled(false);
                flashlight?.SetInputEnabled(false);
                flashlight?.SetState(false, silent: true);
                vm?.SetCutsceneHidden(true);
                glm.SetRoomToneVolumeMultiplier(0f);
            }
            loadSw.Stop();
            LastLoadMs = loadSw.Elapsed.TotalMilliseconds;

            var fDef = glm != null ? glm.CurrentFloor : null;
            Vector3 spawnPos = (fDef != null && fDef.overrideSpawnPoint) ? fDef.spawnWorldPosition : new Vector3(-0.35f, 0.05f, -5.0f);
            float spawnYaw = (fDef != null && fDef.overrideSpawnPoint ? fDef.spawnYaw : 2f) + wakeYawOffsetDeg;
            float standEyeY = glm != null && glm.Config != null ? glm.Config.standCameraY : 1.62f;

            var cc = player != null ? player.GetComponent<CharacterController>() : null;
            if (cc != null) cc.enabled = false;
            Vector3 wakeCamPos = spawnPos + Vector3.up * wakeEyeHeight;
            Quaternion wakeCamRot = Quaternion.Euler(wakePitchDeg, spawnYaw, wakeRollDeg);
            player?.SetCutsceneCameraOverride(wakeCamPos, wakeCamRot, wakeStartFov);

            yield return null;

            Stopwatch unloadSw = Stopwatch.StartNew();
            AsyncOperation unloadOp = Resources.UnloadUnusedAssets();
            while (unloadOp != null && !unloadOp.isDone) yield return null;
            unloadSw.Stop();
            LastUnloadMs = unloadSw.Elapsed.TotalMilliseconds;

            int settled = 0;
            float holdMin = minLoadBlackHold * fadeMul;
            while ((startStage < Act4to5Stage.WakeUp && holdSw.Elapsed.TotalSeconds < holdMin) || settled < 3)
            {
                settled++;
                SetBlackOverlay(1f);
                yield return null;
            }
            holdSw.Stop();
            Debug.Log($"[Act4to5Transition] Act 5 loaded — LoadFloor: {LastLoadMs:F1}ms, Unload: {LastUnloadMs:F1}ms, Hold: {holdSw.Elapsed.TotalMilliseconds:F1}ms, HD StripVRAM: {LoadedStripBytesEstimate / 1024}KB");

            // --- STAGE 7: WakeUp (~4.6s) — Eyelids part smoothly onto fibrous yellow carpet! ---
            _stage = Act4to5Stage.WakeUp;
            float durWake = wakeUpDuration * fadeMul;
            bool controlReturned = false;
            Vector3 standCamPos = spawnPos + Vector3.up * standEyeY;
            float endFov = player != null ? player.DefaultFov : 72f;

            StartLoop(_breathSource, wakeBreathClip != null ? wakeBreathClip : ProceduralAudioBank.WakeUpBreathClip, wakeBreathVolume, loop: false);
            AudioClip activeRing = earRingClip != null ? earRingClip : (ProceduralAudioBank.EarRingLoopClip != null ? ProceduralAudioBank.EarRingLoopClip : _procRingClip);
            StartLoop(_ringSource, activeRing, earRingVolume * 0.7f, loop: true);

            float wt = 0f;
            while (wt < durWake)
            {
                wt += Time.deltaTime;
                float u = Mathf.Clamp01(wt / durWake);

                float lidOpen = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.56f));
                float blackFade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.24f));
                SetBlackOverlay(blackFade);
                SetEyelids(1f - lidOpen);

                float blurClear = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.78f));
                ApplyWakePostEffects(1f - blurClear, Mathf.Lerp(wakePeakBlurRadius, 0f, blurClear), Mathf.Lerp(0.42f, 0f, blurClear));

                if (_lowPass != null) _lowPass.cutoffFrequency = Mathf.Lerp(impactLowPassHz, 22000f, Mathf.Pow(u, 0.9f));
                if (_ringSource != null) _ringSource.volume = Mathf.Lerp(earRingVolume * 0.7f, 0f, Mathf.Clamp01(u / 0.80f)) * GameSettingsManager.SfxVolumeScale;

                float riseU = Mathf.Clamp01((u - 0.14f) / 0.86f);
                float riseEase = riseU * riseU * (3f - 2f * riseU);
                float pitchEase = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u - 0.10f) / 0.75f));
                float rollEase = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u - 0.18f) / 0.78f));

                if (!controlReturned)
                {
                    Vector3 pos = Vector3.Lerp(wakeCamPos, standCamPos, riseEase);
                    Quaternion rot = Quaternion.Euler(
                        Mathf.Lerp(wakePitchDeg, 0f, pitchEase),
                        spawnYaw,
                        Mathf.Lerp(wakeRollDeg, 0f, rollEase));
                    float fov = Mathf.Lerp(wakeStartFov, endFov, riseEase);
                    player?.SetCutsceneCameraOverride(pos, rot, fov);
                }

                if (u >= 0.72f && vm != null) vm.SetCutsceneHidden(false);

                if (!controlReturned && u >= controlReturnNormalized)
                {
                    controlReturned = true;
                    vm?.SetCutsceneHidden(false);
                    player?.ReleaseCutsceneCamera(spawnPos, spawnYaw, 0f, endFov);
                    interactor?.SetInteractionEnabled(true);
                    flashlight?.SetInputEnabled(true);
                    flashlight?.SetState(false, silent: true);
                    glm?.NotifyFloorArrivedUIOnly();
                    PlayerController.LockCursor(true);
                }
                yield return null;
            }

            if (!controlReturned)
            {
                vm?.SetCutsceneHidden(false);
                player?.ReleaseCutsceneCamera(spawnPos, spawnYaw, 0f, endFov);
                interactor?.SetInteractionEnabled(true);
                flashlight?.SetInputEnabled(true);
                flashlight?.SetState(false, silent: true);
                glm?.NotifyFloorArrivedUIOnly();
                PlayerController.LockCursor(true);
            }

            // --- STAGE 8: Completed — Save checkpoint strictly AFTER standing ---
            _stage = Act4to5Stage.Completed;
            glm?.SaveCheckpointForCurrentFloor();
            CleanupAfterCompletion();
        }

        private void LoadStripTextures()
        {
            UnloadStripTextures();
            _loadedStripA = Resources.Load<Texture2D>(stripAResourcePath);
            _loadedStripB = Resources.Load<Texture2D>(stripBResourcePath);
            _loadedParallaxStrip = Resources.Load<Texture2D>(parallaxStripResourcePath);
            long b = 0;
            if (_loadedStripA != null) b += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(_loadedStripA);
            if (_loadedStripB != null) b += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(_loadedStripB);
            if (_loadedParallaxStrip != null) b += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(_loadedParallaxStrip);
            LoadedStripBytesEstimate = b;
        }

        private void UnloadStripTextures()
        {
            if (_loadedStripA != null) { Resources.UnloadAsset(_loadedStripA); _loadedStripA = null; }
            if (_loadedStripB != null) { Resources.UnloadAsset(_loadedStripB); _loadedStripB = null; }
            if (_loadedParallaxStrip != null) { Resources.UnloadAsset(_loadedParallaxStrip); _loadedParallaxStrip = null; }
        }

        private void BuildShaftRig()
        {
            CleanupShaftRigOnly();
            Transform parent = _activeElevator != null ? _activeElevator.transform : transform;
            Vector3 origin = _activeElevator != null ? Vector3.zero : new Vector3(-15.50f, 0f, -6.00f);

            var root = new GameObject("TempAct4to5_ShaftRig");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = origin;
            _shaftObjects.Add(root);

            // Invisible solid doorway barrier so free-moving player CANNOT walk out through the 33cm crack!
            var blocker = new GameObject("CabinDoorway_SafetyBlocker");
            blocker.transform.SetParent(root.transform, false);
            blocker.transform.localPosition = new Vector3(1.36f, 1.40f, 0f);
            var bc = blocker.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.14f, 3.0f, 2.8f);
            bc.isTrigger = false;
            _shaftObjects.Add(blocker);

            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            _shaftDarkMat = new Material(unlit) { name = "Mat_ShaftDark_Temp" };
            _shaftDarkMat.SetColor("_BaseColor", new Color(0.015f, 0.018f, 0.022f, 1f));

            // Concrete floor-lip curtain that physically wipes upward past the crack as the cabin drops below live Floor 19!
            var lipGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lipGo.name = "Shaft_LipCurtain";
            lipGo.transform.SetParent(root.transform, false);
            lipGo.transform.localPosition = new Vector3(1.88f, -2.15f, 0f);
            lipGo.transform.localScale = new Vector3(0.42f, 1.85f, 3.60f);
            var lipCol = lipGo.GetComponent<Collider>();
            if (lipCol != null) Destroy(lipCol);
            var lipMr = lipGo.GetComponent<Renderer>();
            lipMr.sharedMaterial = _shaftDarkMat;
            lipMr.shadowCastingMode = ShadowCastingMode.Off;
            lipMr.receiveShadows = false;
            lipGo.SetActive(false);
            _lipCurtain = lipGo.transform;
            _shaftObjects.Add(lipGo);

            // Toggleable group holding shaft walls + scrolling HD strip + sweep light (stays OFF during live Floor 19 view!)
            _shaftVisualGroup = new GameObject("ShaftVisualGroup");
            _shaftVisualGroup.transform.SetParent(root.transform, false);
            _shaftObjects.Add(_shaftVisualGroup);

            // Tight airtight pitch-dark shaft walls sealing behind the crack from EVERY position inside the cabin
            AddBox(_shaftVisualGroup.transform, "Shaft_L", new Vector3(1.94f, 1.8f, -2.55f), new Vector3(1.05f, 5.6f, 0.16f), _shaftDarkMat);
            AddBox(_shaftVisualGroup.transform, "Shaft_R", new Vector3(1.94f, 1.8f,  2.55f), new Vector3(1.05f, 5.6f, 0.16f), _shaftDarkMat);
            AddBox(_shaftVisualGroup.transform, "Shaft_Top", new Vector3(1.94f, 4.55f, 0f), new Vector3(1.05f, 0.16f, 5.26f), _shaftDarkMat);
            AddBox(_shaftVisualGroup.transform, "Shaft_Bot", new Vector3(1.94f, -0.95f, 0f), new Vector3(1.05f, 0.16f, 5.26f), _shaftDarkMat);
            AddBox(_shaftVisualGroup.transform, "Shaft_Back", new Vector3(2.42f, 1.8f, 0f), new Vector3(0.10f, 5.6f, 5.26f), _shaftDarkMat);

            // Large HD unlit vertical scroll quad inside dark shaft facing -X
            Shader scrollShader = Shader.Find("AllOfTheLights/ShaftScrollBlur") ?? unlit;
            _scrollMat = new Material(scrollShader) { name = "Mat_ShaftScroll_Temp" };
            if (_loadedStripA != null) _scrollMat.SetTexture(StripAId, _loadedStripA);
            if (_loadedStripB != null) _scrollMat.SetTexture(StripBId, _loadedStripB);
            if (_loadedParallaxStrip != null) _scrollMat.SetTexture(ParallaxTexId, _loadedParallaxStrip);
            _scrollMat.SetFloat(ParallaxAmountId, 0.22f);
            _scrollMat.SetFloat(ExposureId, 1.08f);

            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "ShaftScrollQuad";
            quad.transform.SetParent(_shaftVisualGroup.transform, false);
            quad.transform.localPosition = new Vector3(2.14f, 1.50f, 0f);
            quad.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            quad.transform.localScale = new Vector3(4.90f, 5.30f, 1f);
            var col = quad.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var mr = quad.GetComponent<Renderer>();
            mr.sharedMaterial = _scrollMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            _shaftObjects.Add(quad);

            // Single cabin sweep Spot light (Patch #1 compliant: Soft shadows + tight thin-wall bias!)
            var lightGo = new GameObject("TempShaft_SweepLight");
            lightGo.transform.SetParent(_shaftVisualGroup.transform, false);
            lightGo.transform.localPosition = new Vector3(1.26f, 1.35f, 0f);
            lightGo.transform.localRotation = Quaternion.Euler(10f, -90f, 0f);
            _sweepLight = lightGo.AddComponent<Light>();
            LightingStandards.ApplyZeroLeakSpot(
                _sweepLight, new Color(0.65f, 0.68f, 0.72f, 1f), 0f, 6.0f, 138f, 68f,
                LightShadows.Soft,
                UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow,
                shadowBias: 0.005f, shadowNormalBias: 0.015f, shadowNearPlane: 0.12f);
            _shaftObjects.Add(lightGo);
        }

        private void SetShaftVisualActive(bool active)
        {
            if (_shaftVisualGroup != null && _shaftVisualGroup.activeSelf != active)
                _shaftVisualGroup.SetActive(active);
        }

        private void AddBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var mr = go.GetComponent<Renderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            _shaftObjects.Add(go);
        }

        private void SetShaftShader(float blur, float contrastLimit, float fadeBlack, float streak)
        {
            if (_scrollMat == null) return;
            _scrollMat.SetFloat(ScrollOffsetId, _scrollV);
            _scrollMat.SetFloat(ParallaxOffsetId, _parallaxV);
            _scrollMat.SetFloat(BlurAmountId, blur);
            _scrollMat.SetFloat(ContrastLimitId, contrastLimit);
            _scrollMat.SetFloat(FadeBlackId, fadeBlack);
            _scrollMat.SetFloat(StreakBoostId, streak);
        }

        private void UpdateSweepLight(float scrollV, float intensity, float sweepFactor)
        {
            if (_sweepLight == null) return;
            Color c = stripData != null ? stripData.SampleColor(scrollV) : new Color(0.65f, 0.68f, 0.72f, 1f);
            _sweepLight.color = Color.Lerp(new Color(0.55f, 0.58f, 0.64f), c * 1.45f, 0.75f);
            _sweepLight.intensity = intensity;
            float y = 1.35f + Mathf.Sin(scrollV * Mathf.PI * 16f) * 0.42f * sweepFactor;
            _sweepLight.transform.localPosition = new Vector3(1.26f, y, 0f);
            _sweepLight.transform.localRotation = Quaternion.Euler(Mathf.Sin(scrollV * Mathf.PI * 12f) * 26f * sweepFactor, -90f, 0f);
        }

        private void RestoreCabinLight()
        {
            if (_savedCabinLight && _activeElevator != null && _activeElevator.CabinLight != null)
            {
                var l = _activeElevator.CabinLight;
                l.intensity = _origCabinLightIntensity;
                l.color = _origCabinLightColor;
                l.transform.localRotation = _origCabinLightRot;
                _savedCabinLight = false;
            }
        }

        private void CleanupShaftRigOnly()
        {
            for (int i = 0; i < _shaftObjects.Count; i++)
                if (_shaftObjects[i] != null) Destroy(_shaftObjects[i]);
            _shaftObjects.Clear();
            _shaftVisualGroup = null;
            _lipCurtain = null;
            _sweepLight = null;
            if (_scrollMat != null) { Destroy(_scrollMat); _scrollMat = null; }
            if (_shaftDarkMat != null) { Destroy(_shaftDarkMat); _shaftDarkMat = null; }
        }

        private void CleanupShaftRigAndUnloadStrips()
        {
            CleanupShaftRigOnly();
            UnloadStripTextures();
        }

        private void EnsureOverlayAndVolume()
        {
            if (_volume == null)
            {
                var vGo = new GameObject("Act4to5_PostVolume");
                vGo.transform.SetParent(transform, false);
                _volume = vGo.AddComponent<Volume>();
                _volume.isGlobal = true;
                _volume.priority = 125f;
                _volume.weight = 0f;

                _volumeProfile = ScriptableObject.CreateInstance<VolumeProfile>();
                _volumeProfile.name = "Act4to5_RuntimeProfile";

                _dof = _volumeProfile.Add<DepthOfField>(true);
                _dof.mode.Override(DepthOfFieldMode.Gaussian);
                _dof.gaussianStart.Override(0.4f);
                _dof.gaussianEnd.Override(3.2f);
                _dof.gaussianMaxRadius.Override(0f);

                _vignette = _volumeProfile.Add<Vignette>(true);
                _vignette.color.Override(Color.black);
                _vignette.intensity.Override(0f);
                _vignette.smoothness.Override(0.65f);

                _volume.sharedProfile = _volumeProfile;
            }
            _volume.weight = 0f;

            if (_overlayCanvas == null)
            {
                var cGo = new GameObject("Act4to5_OverlayCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                cGo.transform.SetParent(transform, false);
                _overlayCanvas = cGo.GetComponent<Canvas>();
                _overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                _overlayCanvas.sortingOrder = 260;

                var scaler = cGo.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);

                _blackOverlay = CreateFullImg(cGo.transform, "BlackOverlay", new Color(0f, 0f, 0f, 0f));

                var topGo = new GameObject("EyelidTop", typeof(RectTransform), typeof(Image));
                topGo.transform.SetParent(cGo.transform, false);
                _eyelidTop = topGo.GetComponent<RectTransform>();
                _eyelidTop.anchorMin = new Vector2(0f, 0.5f);
                _eyelidTop.anchorMax = new Vector2(1f, 1f);
                _eyelidTop.offsetMin = Vector2.zero;
                _eyelidTop.offsetMax = Vector2.zero;
                topGo.GetComponent<Image>().color = Color.black;
                topGo.GetComponent<Image>().raycastTarget = false;

                var botGo = new GameObject("EyelidBottom", typeof(RectTransform), typeof(Image));
                botGo.transform.SetParent(cGo.transform, false);
                _eyelidBottom = botGo.GetComponent<RectTransform>();
                _eyelidBottom.anchorMin = new Vector2(0f, 0f);
                _eyelidBottom.anchorMax = new Vector2(1f, 0.5f);
                _eyelidBottom.offsetMin = Vector2.zero;
                _eyelidBottom.offsetMax = Vector2.zero;
                botGo.GetComponent<Image>().color = Color.black;
                botGo.GetComponent<Image>().raycastTarget = false;

                BuildPauseCard(cGo.transform);
            }
            if (_pauseCard != null) _pauseCard.SetActive(false);
            SetBlackOverlay(0f);
            SetEyelids(0f);
        }

        private static Image CreateFullImg(Transform parent, string name, Color col)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.color = col;
            img.raycastTarget = false;
            return img;
        }

        private void BuildPauseCard(Transform canvasRoot)
        {
            _pauseCard = new GameObject("CutscenePauseCard", typeof(RectTransform), typeof(Image));
            _pauseCard.transform.SetParent(canvasRoot, false);
            _pauseCard.GetComponent<Image>().color = new Color(0.08f, 0.11f, 0.13f, 0.88f);
            var rt = _pauseCard.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f); rt.sizeDelta = new Vector2(300f, 210f);

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var titleGo = new GameObject("Title", typeof(RectTransform), typeof(Text));
            titleGo.transform.SetParent(_pauseCard.transform, false);
            var trt = titleGo.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0f, 1f); trt.anchorMax = new Vector2(1f, 1f); trt.pivot = new Vector2(0.5f, 1f);
            trt.anchoredPosition = new Vector2(0f, -18f); trt.sizeDelta = new Vector2(0f, 34f);
            var tt = titleGo.GetComponent<Text>();
            tt.font = font; tt.fontSize = 20; tt.alignment = TextAnchor.MiddleCenter; tt.color = Color.white; tt.text = "Paused";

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
            rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f); rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, yTop); rt.sizeDelta = new Vector2(210f, 36f);
            var img = go.GetComponent<Image>(); img.color = new Color(0.22f, 0.30f, 0.34f, 0.95f);
            var btn = go.GetComponent<Button>(); btn.targetGraphic = img; btn.onClick.AddListener(onClick);

            var tGo = new GameObject("Txt", typeof(RectTransform), typeof(Text));
            tGo.transform.SetParent(go.transform, false);
            var trt = tGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
            var txt = tGo.GetComponent<Text>();
            txt.font = font; txt.fontSize = 15; txt.alignment = TextAnchor.MiddleCenter; txt.color = Color.white; txt.text = label; txt.raycastTarget = false;
        }

        private void SetBlackOverlay(float alpha)
        {
            if (_blackOverlay != null) _blackOverlay.color = new Color(0f, 0f, 0f, Mathf.Clamp01(alpha));
        }

        private void SetEyelids(float closed01)
        {
            closed01 = Mathf.Clamp01(closed01);
            if (_eyelidTop != null)
            {
                _eyelidTop.gameObject.SetActive(closed01 > 0.005f);
                _eyelidTop.anchorMin = new Vector2(0f, Mathf.Lerp(1f, 0.49f, closed01));
                _eyelidTop.anchorMax = new Vector2(1f, 1f);
            }
            if (_eyelidBottom != null)
            {
                _eyelidBottom.gameObject.SetActive(closed01 > 0.005f);
                _eyelidBottom.anchorMin = new Vector2(0f, 0f);
                _eyelidBottom.anchorMax = new Vector2(1f, Mathf.Lerp(0f, 0.51f, closed01));
            }
        }

        private void ApplyWakePostEffects(float weight, float blurRadius, float vignette)
        {
            if (_volume == null) return;
            _volume.weight = Mathf.Clamp01(weight);
            _dof?.gaussianMaxRadius.Override(Mathf.Clamp(blurRadius, 0f, 1.5f));
            _vignette?.intensity.Override(Mathf.Clamp01(vignette));
        }

        private void EnsureAudioRig(PlayerController player)
        {
            if (_sfxSource == null) _sfxSource = Make2DSrc("Act4to5_SFX", false, false);
            if (_creakSource == null) _creakSource = Make2DSrc("Act4to5_Creak", true, false);
            if (_windSource == null) _windSource = Make2DSrc("Act4to5_Wind", true, false);
            if (_whooshSource == null) _whooshSource = Make2DSrc("Act4to5_FallWhoosh", true, false);
            if (_railSource == null) _railSource = Make2DSrc("Act4to5_ElevRail", true, false);
            if (_scrapeSource == null) _scrapeSource = Make2DSrc("Act4to5_RailScrape", false, false);
            if (_breathSource == null) _breathSource = Make2DSrc("Act4to5_Breath", false, true);
            if (_ringSource == null) _ringSource = Make2DSrc("Act4to5_EarRing", true, true);
            if (earRingClip == null && ProceduralAudioBank.EarRingLoopClip == null && _procRingClip == null) _procRingClip = BuildEarRingClip();

            AudioListener listener = player != null && player.PlayerCamera != null
                ? player.PlayerCamera.GetComponent<AudioListener>()
                : FindFirstObjectByType<AudioListener>();
            if (listener != null)
            {
                _lowPass = listener.GetComponent<AudioLowPassFilter>();
                if (_lowPass == null) _lowPass = listener.gameObject.AddComponent<AudioLowPassFilter>();
                _lowPass.enabled = true;
                _lowPass.cutoffFrequency = 22000f;
            }
        }

        private AudioSource Make2DSrc(string name, bool loop, bool bypassLp)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false; s.loop = loop; s.spatialBlend = 0f; s.volume = 0f; s.bypassListenerEffects = bypassLp;
            return s;
        }

        private static void PlayOneShot(AudioSource src, AudioClip clip, float vol)
        {
            if (src == null || clip == null) return;
            src.clip = clip; src.volume = vol * GameSettingsManager.SfxVolumeScale; src.loop = false; src.Play();
        }

        private static void StartLoop(AudioSource src, AudioClip clip, float vol, bool loop = true)
        {
            if (src == null || clip == null) return;
            float scale = loop ? GameSettingsManager.AmbienceVolumeScale : GameSettingsManager.SfxVolumeScale;
            src.clip = clip; src.volume = vol * scale; src.loop = loop; src.Play();
        }

        private static AudioClip BuildEarRingClip()
        {
            const int sr = 22050; const float dur = 2.0f; int n = Mathf.RoundToInt(sr * dur);
            float[] data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                data[i] = Mathf.Sin(2f * Mathf.PI * 2400f * t) * 0.72f + Mathf.Sin(2f * Mathf.PI * 3600f * t) * 0.18f;
            }
            var c = AudioClip.Create("Act4to5_EarRingPlaceholder", n, 1, sr, false); c.SetData(data, 0); return c;
        }

        private void StopAllAudio()
        {
            if (_sfxSource != null) { _sfxSource.Stop(); _sfxSource.volume = 0f; }
            if (_creakSource != null) { _creakSource.Stop(); _creakSource.volume = 0f; _creakSource.pitch = 1f; }
            if (_windSource != null) { _windSource.Stop(); _windSource.volume = 0f; _windSource.pitch = 1f; }
            if (_whooshSource != null) { _whooshSource.Stop(); _whooshSource.volume = 0f; _whooshSource.pitch = 1f; }
            if (_railSource != null) { _railSource.Stop(); _railSource.volume = 0f; _railSource.pitch = 1f; }
            if (_scrapeSource != null) { _scrapeSource.Stop(); _scrapeSource.volume = 0f; _scrapeSource.pitch = 1f; }
            if (_breathSource != null) { _breathSource.Stop(); _breathSource.volume = 0f; }
            if (_ringSource != null) { _ringSource.Stop(); _ringSource.volume = 0f; }
            if (_lowPass != null) { _lowPass.cutoffFrequency = 22000f; _lowPass.enabled = false; }
        }

        private void CleanupAfterCompletion()
        {
            StopAllAudio();
            if (_volume != null) _volume.weight = 0f;
            SetBlackOverlay(0f); SetEyelids(0f);
            if (_pauseCard != null) _pauseCard.SetActive(false);
            var glm = GameLoopManager.Instance;
            glm?.SetRoomToneVolumeMultiplier(0.45f);
            var vm = glm?.Player != null ? glm.Player.GetComponentInChildren<PlayerViewmodelController>(true) : null;
            vm?.SetCutsceneHidden(false);
            _isPlaying = false; _isPaused = false; _activeRoutine = null; _activeElevator = null; _stage = Act4to5Stage.Idle;
        }

        public void CancelAndRestore() => CancelAndRestore(restoreGameplayInput: true);

        private void CancelAndRestore(bool restoreGameplayInput)
        {
            if (_activeRoutine != null) { StopCoroutine(_activeRoutine); _activeRoutine = null; }
            if (_isPaused || Time.timeScale == 0f) { Time.timeScale = 1f; _isPaused = false; }
            if (_pauseCard != null) _pauseCard.SetActive(false);
            if (_volume != null) _volume.weight = 0f;
            SetBlackOverlay(0f); SetEyelids(0f);
            StopAllAudio();
            CleanupShaftRigAndUnloadStrips();
            RestoreCabinLight();

            if (_activeElevator != null)
            {
                _activeElevator.SetTransitionLock(false);
                if (!_floorSwapped) { _activeElevator.gameObject.SetActive(true); _activeElevator.SetDoorsOpenInstant(); }
            }

            var glm = GameLoopManager.Instance;
            if (glm != null)
            {
                glm.SetRoomToneVolumeMultiplier(1f);
                var player = glm.Player;
                player?.ClearCutsceneAdditiveFX();
                var vm = player != null ? player.GetComponentInChildren<PlayerViewmodelController>(true) : null;
                vm?.SetCutsceneHidden(false);

                if (restoreGameplayInput && _isPlaying && !glm.IsInMainMenu && player != null)
                {
                    if (player.IsInCutscene)
                        player.ReleaseCutsceneCamera(player.transform.position, player.transform.eulerAngles.y, 0f, player.DefaultFov);
                    else
                        player.SetInputEnabled(true);
                    glm.Interactor?.SetInteractionEnabled(true);
                    glm.Flashlight?.SetInputEnabled(true);
                }
            }
            _isPlaying = false; _floorSwapped = false; _activeElevator = null; _stage = Act4to5Stage.Idle;
        }
    }
}

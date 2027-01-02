using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Persistent hero Elevator sanctuary cabin with modular Car Operating Panel (COP).
    /// Supports:
    /// - Individual clickable floor buttons ([LMB] / [E]) with physical plunger travel & LED rings
    /// - Restricted/wrong-floor rejection buzz + Narrator hook
    /// - Dynamic runtime panel expansion (new story floors like "?" suddenly appearing on the panel!)
    /// - Story auto-press (a floor button depressing itself right in front of the player!)
    /// - Seamless multi-floor ride transition (doors close -> rumble + shake + blinking indicator -> swap -> doors open)
    /// </summary>
    public class ElevatorController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform leftDoor;
        [SerializeField] private Transform rightDoor;
        [SerializeField] private BoxCollider safeZoneTrigger;
        [SerializeField] private ModularElevatorPanel buttonPanel;
        [SerializeField] private List<Renderer> throughWallHighlightRenderers = new List<Renderer>();
        [SerializeField] private List<ElevatorIndicatorDisplay> floorIndicators = new List<ElevatorIndicatorDisplay>();
        [SerializeField] private Renderer hallLanternRenderer;
        [SerializeField] private Light cabinLight;
        [SerializeField] private FloorConfigSO config;

        [Header("Door Positions (Local)")]
        [SerializeField] private Vector3 leftDoorOpenPos;
        [SerializeField] private Vector3 leftDoorClosedPos;
        [SerializeField] private Vector3 rightDoorOpenPos;
        [SerializeField] private Vector3 rightDoorClosedPos;

        [Header("Ride Feel")]
        [SerializeField] private float rideTravelDuration = 2.6f;

        private bool _escapeUnlocked;
        private bool _highlightRequested;
        private bool _isJammed;
        private bool _isTransitioning;
        private int _currentFloorIndex;
        private int _targetFloorIndex = -1;
        private bool _targetUsesAnomaly;
        private bool _autoSelectArmed;
        private bool _wasInsideSafeZone;
        private bool _relocateArmed;
        private bool _relocateDoorsReady;
        private bool _relocateAtExit = true;
        private Vector3 _defaultWorldPos;
        private Quaternion _defaultWorldRot;
        private Vector3 _relocateExitPos;
        private float _relocateExitYaw;
        private GameObject _relocateEntryPlug;
        private Coroutine _autoSelectRoutine;
        private Coroutine _displayFlashRoutine;
        private AudioSource _rideAudioSource;
        private MaterialPropertyBlock _lanternMpb;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public bool IsEscapeUnlocked => _escapeUnlocked;
        public bool IsJammed => _isJammed;
        public bool IsClosing => _isTransitioning;
        public bool IsTransitioning => _isTransitioning;
        public bool IsRelocateAtExit => _relocateAtExit;
        public bool IsRelocateArmed => _relocateArmed;
        public int TargetFloorIndex => _targetFloorIndex;
        public ModularElevatorPanel ButtonPanel => buttonPanel;
        public Transform LeftDoor => leftDoor;
        public Transform RightDoor => rightDoor;
        public Light CabinLight => cabinLight;
        public Vector3 LeftDoorOpenPos => leftDoorOpenPos;
        public Vector3 LeftDoorClosedPos => leftDoorClosedPos;
        public Vector3 RightDoorOpenPos => rightDoorOpenPos;
        public Vector3 RightDoorClosedPos => rightDoorClosedPos;

        public void SetTransitionLock(bool locked)
        {
            _isTransitioning = locked;
            if (locked)
            {
                StopAutoSelect();
                SetThroughWallHighlight(false);
            }
        }

        public void Configure(
            Transform left,
            Transform right,
            Vector3 leftOpen,
            Vector3 leftClosed,
            Vector3 rightOpen,
            Vector3 rightClosed,
            BoxCollider safeZone,
            ModularElevatorPanel panel,
            List<Renderer> highlightRenderers,
            List<ElevatorIndicatorDisplay> indicators,
            Renderer hallLantern,
            Light lightCabin,
            FloorConfigSO floorConfig)
        {
            leftDoor = left;
            rightDoor = right;
            leftDoorOpenPos = leftOpen;
            leftDoorClosedPos = leftClosed;
            rightDoorOpenPos = rightOpen;
            rightDoorClosedPos = rightClosed;
            safeZoneTrigger = safeZone;
            buttonPanel = panel;
            throughWallHighlightRenderers = highlightRenderers ?? new List<Renderer>();
            floorIndicators = indicators ?? new List<ElevatorIndicatorDisplay>();
            hallLanternRenderer = hallLantern;
            cabinLight = lightCabin;
            config = floorConfig;
        }

        public void SetConfig(FloorConfigSO floorConfig) => config = floorConfig;

        public void RefreshAudioClips()
        {
            if (_rideAudioSource != null)
                _rideAudioSource.clip = ProceduralAudioBank.ElevatorRideLoopClip;
        }

        private void Awake()
        {
            _defaultWorldPos = new Vector3(-15.5f, 0f, -6.0f);
            _defaultWorldRot = Quaternion.identity;
            _lanternMpb = new MaterialPropertyBlock();
            _rideAudioSource = gameObject.AddComponent<AudioSource>();
            _rideAudioSource.clip = ProceduralAudioBank.ElevatorRideLoopClip;
            _rideAudioSource.loop = true;
            _rideAudioSource.spatialBlend = 0f;
            _rideAudioSource.volume = 0f;
            _rideAudioSource.playOnAwake = false;

            SetDoorsOpenInstant();
            SetThroughWallHighlight(false);
            UpdateHallLantern(unlocked: false, anomaly: false);
        }

        private void Update()
        {
            SyncHighlightVisibility();

            var glm = GameLoopManager.Instance;
            if (glm != null && glm.Player != null && !_isTransitioning)
            {
                bool insideNow = IsInsideSafeZone(glm.Player.transform.position);
                if (insideNow && !_wasInsideSafeZone)
                {
                    // Auto-turn flashlight OFF when player returns back into the lit elevator cabin
                    if (glm.Flashlight != null && glm.Flashlight.IsOn)
                        glm.Flashlight.SetState(false, silent: false);
                }
                _wasInsideSafeZone = insideNow;

                // Story twist: wait until player actually steps inside the elevator cabin so they WATCH the button click itself!
                if (_autoSelectArmed && _autoSelectRoutine == null && insideNow)
                {
                    _autoSelectArmed = false;
                    float delay = glm.CurrentFloor != null ? glm.CurrentFloor.autoSelectDelay : 0.75f;
                    _autoSelectRoutine = StartCoroutine(AutoPressTargetRoutine(delay));
                }

                // Act 5 Relocating Persistent Elevator:
                // Exact moment player exits the cabin AND stops looking back at the entry doorway,
                // seal the South entry wall plug & relocate this SAME persistent Elevator to ExitAnchor!
                if (_relocateArmed && _relocateDoorsReady && !_relocateAtExit)
                {
                    Vector3 doorWorld = transform.TransformPoint(new Vector3(1.50f, 0f, 0f));
                    Vector3 flat = glm.Player.transform.position - doorWorld;
                    flat.y = 0f;
                    Camera cam = glm.Player.PlayerCamera != null ? glm.Player.PlayerCamera : Camera.main;
                    if (!insideNow && flat.magnitude >= 2.2f && (cam == null || !IsDoorwayVisibleToCamera(cam, doorWorld + Vector3.up * 1.35f)))
                    {
                        RelocateToExitNow(playDistantShift: true);
                    }
                }
            }
        }

        private bool IsDoorwayVisibleToCamera(Camera cam, Vector3 center)
        {
            Vector3 toDoor = center - cam.transform.position;
            if (toDoor.sqrMagnitude < 0.01f) return true;
            if (Vector3.Dot(cam.transform.forward, toDoor.normalized) < 0.12f) return false;
            Bounds b = new Bounds(center, new Vector3(2.8f, 3.0f, 2.8f));
            var planes = GeometryUtility.CalculateFrustumPlanes(cam);
            return GeometryUtility.TestPlanesAABB(planes, b);
        }

        public void ConfigureRelocationForFloor(FloorDefinitionSO def, bool placeAtEntry, GameObject entryWallPlug)
        {
            _relocateArmed = false;
            _relocateDoorsReady = false;
            _relocateEntryPlug = entryWallPlug;

            if (def == null || !def.useRelocatingElevator)
            {
                _relocateAtExit = true;
                _relocateEntryPlug = null;
                transform.SetPositionAndRotation(_defaultWorldPos, _defaultWorldRot);
                return;
            }

            _relocateExitPos = def.elevatorExitWorldPos;
            _relocateExitYaw = def.elevatorExitWorldYaw;

            if (placeAtEntry && def.elevatorHasEntryAnchor)
            {
                _relocateAtExit = false;
                _relocateArmed = true;
                if (_relocateEntryPlug != null) _relocateEntryPlug.SetActive(false);
                transform.SetPositionAndRotation(def.elevatorEntryWorldPos, Quaternion.Euler(0f, def.elevatorEntryWorldYaw, 0f));
                UpdateHallLantern(unlocked: true, anomaly: false);
            }
            else
            {
                _relocateAtExit = true;
                if (_relocateEntryPlug != null) _relocateEntryPlug.SetActive(true);
                transform.SetPositionAndRotation(def.elevatorExitWorldPos, Quaternion.Euler(0f, def.elevatorExitWorldYaw, 0f));
                if (!_escapeUnlocked) SetDoorsClosedInstant();
            }
        }

        public void ArmRelocationAfterDoorsOpen()
        {
            if (_relocateArmed)
                _relocateDoorsReady = true;
        }

        public void RelocateToExitNow(bool playDistantShift)
        {
            _relocateArmed = false;
            _relocateDoorsReady = false;
            _relocateAtExit = true;
            if (_relocateEntryPlug != null) _relocateEntryPlug.SetActive(true);
            transform.SetPositionAndRotation(_relocateExitPos, Quaternion.Euler(0f, _relocateExitYaw, 0f));
            if (!_escapeUnlocked)
                SetDoorsClosedInstant();
            else
                SetDoorsOpenInstant();
            UpdateHallLantern(_escapeUnlocked, _targetUsesAnomaly);
            if (playDistantShift)
                ProceduralAudioBank.PlayElevatorDoors(transform.position);
        }

        public void SetDoorsOpenInstant()
        {
            if (leftDoor != null) leftDoor.localPosition = leftDoorOpenPos;
            if (rightDoor != null) rightDoor.localPosition = rightDoorOpenPos;
        }

        public void SetDoorsClosedInstant()
        {
            if (leftDoor != null) leftDoor.localPosition = leftDoorClosedPos;
            if (rightDoor != null) rightDoor.localPosition = rightDoorClosedPos;
        }

        public Coroutine PlayMenuDoorClose(float duration = 0.78f)
        {
            ProceduralAudioBank.PlayElevatorDoors(transform.position);
            return StartCoroutine(AnimateDoors(open: false, duration));
        }

        public Coroutine PlayMenuDoorOpen(float duration = 0.85f)
        {
            ProceduralAudioBank.PlayElevatorDing(transform.position);
            ProceduralAudioBank.PlayElevatorDoors(transform.position);
            return StartCoroutine(AnimateDoors(open: true, duration));
        }

        public Coroutine OpenDoorsWithDing(float duration = 0.95f)
        {
            if (leftDoor != null && Vector3.Distance(leftDoor.localPosition, leftDoorOpenPos) <= 0.02f)
                return null;
            ProceduralAudioBank.PlayElevatorDing(transform.position);
            ProceduralAudioBank.PlayElevatorDoors(transform.position);
            return StartCoroutine(AnimateDoors(open: true, duration));
        }

        public void SetFloorDisplay(string code, Color? accent = null)
        {
            for (int i = 0; i < floorIndicators.Count; i++)
            {
                if (floorIndicators[i] != null)
                    floorIndicators[i].SetFloorCode(code, accent);
            }
        }

        public void PrepareForFloor(string floorCode, bool unlockedAtStart, int currentFloorIndex = -1)
        {
            StopAutoSelect();
            if (_displayFlashRoutine != null) { StopCoroutine(_displayFlashRoutine); _displayFlashRoutine = null; }
            _isTransitioning = false;
            _isJammed = false;
            _escapeUnlocked = unlockedAtStart;
            if (currentFloorIndex >= 0) _currentFloorIndex = currentFloorIndex;
            LiftArm.KeepFor(this, _currentFloorIndex);            // what is left in the cabin after the end of Act 2

            buttonPanel?.ResetDynamicButtons();
            SetThroughWallHighlight(false);

            var glm = GameLoopManager.Instance;
            _wasInsideSafeZone = glm != null && glm.Player != null && IsInsideSafeZone(glm.Player.transform.position);
            ResolveNextTarget(glm);

            // On Floors 10–13 (NOT Lobby? before the brick reveal!), buttons stay "?" right from floor arrival.
            var cur = glm != null ? glm.CurrentFloor : null;
            bool startWildcard = cur != null && cur.useWildcardQuestionPanel && !cur.isSafeLobby;
            buttonPanel?.SetWildcardQuestionMode(startWildcard, unlockedAtStart, jammed: false);

            // On Floor 14 (on-foot entry immediately after Floor 13 jammed the lift shut), start doors closed until last switch opens them!
            bool startClosed = cur != null && cur.floorId == "floor_14" && !unlockedAtStart;
            if (startClosed)
                SetDoorsClosedInstant();

            RefreshPanelButtonStates();
            UpdateHallLantern(unlockedAtStart, _targetUsesAnomaly);
            SetFloorDisplay(startWildcard ? "?" : floorCode, unlockedAtStart ? ArtPalette.LightElevatorCabin : ArtPalette.UiTextMuted);
        }

        /// <summary>
        /// Floor 13 Climax (UPD-008 / Idea #3): slams elevator doors shut and permanently jams them closed
        /// while the Emergency Exit Stairs door unlocks for kick-open escape!
        /// </summary>
        public void JamClosedForClimax()
        {
            StopAutoSelect();
            _isJammed = true;
            _escapeUnlocked = false;
            SetThroughWallHighlight(false);
            buttonPanel?.SetWildcardQuestionMode(true, unlocked: false, jammed: true);
            buttonPanel?.SetPanelUnlockedVisual(false, anomalyMode: true);
            UpdateHallLantern(true, anomaly: true);
            SetFloorDisplay("ERR", ArtPalette.SignalDanger);
            ProceduralAudioBank.PlayElevatorLocked(transform.position);
            ProceduralAudioBank.PlayElevatorAlarm(transform.position);
            StartCoroutine(AnimateDoors(open: false, 0.35f));
        }

        private void FlashIndicatorRejected(string msg)
        {
            if (_displayFlashRoutine != null) StopCoroutine(_displayFlashRoutine);
            _displayFlashRoutine = StartCoroutine(FlashIndicatorRoutine(msg));
        }

        private IEnumerator FlashIndicatorRoutine(string msg)
        {
            var glm = GameLoopManager.Instance;
            string restore = glm?.CurrentFloor != null ? glm.CurrentFloor.floorDisplayCode : "L";
            SetFloorDisplay(msg, ArtPalette.SignalDanger);
            yield return new WaitForSeconds(0.95f);
            if (_isJammed)
                SetFloorDisplay("ERR", ArtPalette.SignalDanger);
            else
                SetFloorDisplay(restore, _escapeUnlocked ? ArtPalette.LightElevatorCabin : ArtPalette.UiTextMuted);
            _displayFlashRoutine = null;
        }

        public void UnlockEscape()
        {
            _escapeUnlocked = true;
            SetThroughWallHighlight(true);

            // Guarantee doors actually open if this floor started with the lift closed (e.g. Floor 14 after Floor 13's jammed lift!)
            if (leftDoor != null && Vector3.Distance(leftDoor.localPosition, leftDoorOpenPos) > 0.02f)
            {
                ProceduralAudioBank.PlayElevatorDoors(transform.position);
                StartCoroutine(AnimateDoors(open: true, 0.90f));
            }

            var glm = GameLoopManager.Instance;
            _wasInsideSafeZone = glm != null && glm.Player != null && IsInsideSafeZone(glm.Player.transform.position);
            ResolveNextTarget(glm);

            var cur = glm != null ? glm.CurrentFloor : null;
            bool wildcardMode = cur != null && cur.useWildcardQuestionPanel;
            if (!wildcardMode && glm != null && _targetFloorIndex >= 0 && glm.FloorSequence != null && _targetFloorIndex < glm.FloorSequence.Count)
            {
                var targetDef = glm.FloorSequence[_targetFloorIndex];
                if (targetDef != null && targetDef.useWildcardQuestionPanel)
                    wildcardMode = true;
            }

            if (wildcardMode && buttonPanel != null)
            {
                // User revision: NEVER add extra buttons/rows after Lobby? — morph ALL 10 existing buttons into "?" with ONE big trigger!
                buttonPanel.SetWildcardQuestionMode(true, unlocked: true, jammed: false);
                _targetUsesAnomaly = true;
                SetFloorDisplay("?", ArtPalette.ElevatorButtonAlert);
                ProceduralAudioBank.PlayElevatorPanelExpand(transform.position);
                UpdateHallLantern(true, true);
                ProceduralAudioBank.PlayElevatorDing(transform.position);
                return;
            }

            // If destination floor is a hidden story button (non-wildcard), expand panel normally
            bool spawnedDynamic = false;
            if (glm != null && _targetFloorIndex >= 0 && glm.FloorSequence != null && _targetFloorIndex < glm.FloorSequence.Count)
            {
                var targetDef = glm.FloorSequence[_targetFloorIndex];
                if (targetDef != null && targetDef.hiddenUntilUnlocked && buttonPanel != null)
                {
                    buttonPanel.AddDynamicFloorButton(_targetFloorIndex, targetDef.panelButtonLabel, anomalyPulse: targetDef.panelAnomalyPulse, playSfx: true);
                    spawnedDynamic = true;
                }
            }
            else if (glm != null && !glm.HasNextFloor && buttonPanel != null)
            {
                buttonPanel.AddDynamicFloorButton(999, "?", anomalyPulse: true, playSfx: true);
                _targetFloorIndex = 999;
                _targetUsesAnomaly = true;
                spawnedDynamic = true;
            }

            RefreshPanelButtonStates();
            UpdateHallLantern(true, _targetUsesAnomaly || spawnedDynamic);

            // Arm story auto-press (e.g. Floor 9 presses "L" automatically once player steps back in the lift!)
            if (cur != null && cur.autoSelectNextFloor)
            {
                _autoSelectArmed = true;
            }

            ProceduralAudioBank.PlayElevatorDing(transform.position);
        }

        public void HandleWildcardPanelClicked(GameObject interactor)
        {
            if (_isTransitioning) return;
            var glm = GameLoopManager.Instance;

            if (_isJammed)
            {
                ProceduralAudioBank.PlayElevatorLocked(transform.position);
                FlashIndicatorRejected("ERR");
                return;
            }

            if (!_escapeUnlocked)
            {
                ProceduralAudioBank.PlayElevatorLocked(transform.position);
                glm?.NotifyElevatorLockedPressed();
                return;
            }

            StopAutoSelect();
            StartRideOrComplete(glm, _targetFloorIndex, null);
        }

        /// <summary>
        /// Public hook so story scripts or preview tools can dynamically spawn a new button onto the modular steel panel.
        /// </summary>
        public ElevatorButton SpawnStoryFloorButton(int targetFloorIndex, string label, bool anomalyPulse = true)
        {
            if (buttonPanel == null) return null;
            var btn = buttonPanel.AddDynamicFloorButton(targetFloorIndex, label, anomalyPulse, playSfx: true);
            _targetFloorIndex = targetFloorIndex;
            _targetUsesAnomaly = anomalyPulse;
            RefreshPanelButtonStates();
            return btn;
        }

        /// <summary>
        /// Public hook so story scripts or preview tools can trigger a button pressing itself dramatically.
        /// </summary>
        public void TriggerAutoPressStoryButton(float delaySeconds = 0.55f)
        {
            if (_isTransitioning) return;
            StopAutoSelect();
            _escapeUnlocked = true;
            _autoSelectRoutine = StartCoroutine(AutoPressTargetRoutine(delaySeconds));
        }

        private void ResolveNextTarget(GameLoopManager glm)
        {
            _targetFloorIndex = -1;
            _targetUsesAnomaly = false;
            if (glm == null) return;

            var cur = glm.CurrentFloor;
            if (cur != null && cur.overrideTargetFloorIndex >= 0)
            {
                _targetFloorIndex = cur.overrideTargetFloorIndex;
                _targetUsesAnomaly = cur.panelAnomalyPulse;
                return;
            }

            if (glm.HasNextFloor)
            {
                _targetFloorIndex = glm.CurrentFloorIndex + 1;
                var nextDef = glm.FloorSequence[_targetFloorIndex];
                _targetUsesAnomaly = (cur != null && cur.panelAnomalyPulse) || (nextDef != null && nextDef.panelAnomalyPulse);
            }
            else if (cur != null && cur.panelAnomalyPulse)
            {
                _targetUsesAnomaly = true;
            }
        }

        private void RefreshPanelButtonStates()
        {
            if (buttonPanel == null) return;

            buttonPanel.SetPanelUnlockedVisual(_escapeUnlocked, _targetUsesAnomaly);
            if (buttonPanel.IsWildcardActive) return;

            var floorBtns = buttonPanel.FloorButtons;
            for (int i = 0; i < floorBtns.Count; i++)
            {
                var btn = floorBtns[i];
                if (btn == null) continue;

                // Floor 9 -> Lobby? story twist highlights "L" button (index 0) as the button that presses itself!
                bool isVisualTarget = _escapeUnlocked && (
                    btn.FloorIndex == _targetFloorIndex ||
                    (_targetFloorIndex == 10 && btn.FloorIndex == 0));

                if (isVisualTarget)
                {
                    btn.SetButtonState(_targetUsesAnomaly ? ElevatorButtonState.TargetAnomaly : ElevatorButtonState.TargetReady);
                }
                else if (btn.FloorIndex == _currentFloorIndex || (_currentFloorIndex == 10 && btn.FloorIndex == 0))
                {
                    btn.SetButtonState(ElevatorButtonState.CurrentFloor);
                }
                else
                {
                    btn.SetButtonState(ElevatorButtonState.Idle);
                }
            }

            var serviceBtns = buttonPanel.ServiceButtons;
            for (int i = 0; i < serviceBtns.Count; i++)
            {
                var btn = serviceBtns[i];
                if (btn == null) continue;
                if (btn.Role == ElevatorButtonRole.DoorClose)
                    btn.SetButtonState(_escapeUnlocked ? ElevatorButtonState.CurrentFloor : ElevatorButtonState.Idle);
                else
                    btn.SetButtonState(ElevatorButtonState.Idle);
            }
        }

        private IEnumerator AutoPressTargetRoutine(float delaySeconds)
        {
            yield return new WaitForSeconds(Mathf.Max(0.15f, delaySeconds));

            var glm = GameLoopManager.Instance;
            if (_isTransitioning || !_escapeUnlocked || glm == null)
            {
                _autoSelectRoutine = null;
                yield break;
            }

            // Visually press the target button ("L" when Floor 9 tricks player back to Fake Lobby!)
            ElevatorButton btn = buttonPanel != null ? buttonPanel.FindButtonForFloor(_targetFloorIndex) : null;
            if (btn == null && _targetFloorIndex == 10 && buttonPanel != null)
                btn = buttonPanel.FindButtonForFloor(0);

            if (btn != null)
            {
                btn.SetButtonState(ElevatorButtonState.Pressed, latchedDown: true);
                btn.AnimatePress(holdDown: true, isAutoPress: true);
            }
            else
            {
                ProceduralAudioBank.PlayElevatorButtonClick(transform.position, heavy: true);
            }

            yield return new WaitForSeconds(0.85f);
            _autoSelectRoutine = null;
            StartRideOrComplete(glm, _targetFloorIndex, btn);
        }

        private void StopAutoSelect()
        {
            _autoSelectArmed = false;
            if (_autoSelectRoutine != null)
            {
                StopCoroutine(_autoSelectRoutine);
                _autoSelectRoutine = null;
            }
        }

        public void HandleButtonClicked(ElevatorButton btn, GameObject interactor)
        {
            if (_isTransitioning || btn == null) return;

            var glm = GameLoopManager.Instance;

            switch (btn.Role)
            {
                case ElevatorButtonRole.Alarm:
                    btn.AnimatePress(false, false);
                    ProceduralAudioBank.PlayElevatorAlarm(btn.transform.position);
                    return;

                case ElevatorButtonRole.DoorOpen:
                    if (_isJammed)
                    {
                        btn.FlashRejected();
                        ProceduralAudioBank.PlayElevatorLocked(btn.transform.position);
                        FlashIndicatorRejected("ERR");
                        return;
                    }
                    btn.AnimatePress(false, false);
                    ProceduralAudioBank.PlayElevatorDing(btn.transform.position);
                    return;

                case ElevatorButtonRole.DoorClose:
                    if (_isJammed || !_escapeUnlocked)
                    {
                        btn.FlashRejected();
                        ProceduralAudioBank.PlayElevatorLocked(btn.transform.position);
                        if (_isJammed) FlashIndicatorRejected("ERR");
                        glm?.NotifyElevatorLockedPressed();
                        return;
                    }
                    StopAutoSelect();
                    btn.AnimatePress(false, false);
                    StartRideOrComplete(glm, _targetFloorIndex, buttonPanel?.FindButtonForFloor(_targetFloorIndex));
                    return;

                case ElevatorButtonRole.FloorSelect:
                default:
                    if (_isJammed)
                    {
                        btn.FlashRejected();
                        ProceduralAudioBank.PlayElevatorLocked(btn.transform.position);
                        FlashIndicatorRejected("ERR");
                        return;
                    }

                    // UPD-004: Act 3 Lobby 'L' button lockout (flashes crimson red, refuses & shows "NO"!)
                    if (btn.FloorIndex == 0 && glm?.CurrentFloor != null && glm.CurrentFloor.lockOutLobbyButton)
                    {
                        btn.FlashRejected();
                        ProceduralAudioBank.PlayElevatorLocked(btn.transform.position);
                        FlashIndicatorRejected("NO");
                        return;
                    }

                    if (!_escapeUnlocked)
                    {
                        btn.FlashRejected();
                        ProceduralAudioBank.PlayElevatorLocked(btn.transform.position);
                        glm?.NotifyElevatorLockedPressed();
                        return;
                    }

                    bool isAllowedTarget =
                        btn.FloorIndex == _targetFloorIndex ||
                        (_targetFloorIndex == 10 && btn.FloorIndex == 0) ||
                        (btn.FloorIndex == 999 && glm != null && (!glm.HasNextFloor || (glm.CurrentFloor != null && glm.CurrentFloor.freeFallClimaxOnCloses)));

                    if (!isAllowedTarget)
                    {
                        // Player clicked a restricted/other floor button -> tactile depression, red flash & narrator line NAR-008!
                        btn.FlashRejected();
                        ProceduralAudioBank.PlayElevatorLocked(btn.transform.position);
                        glm?.NotifyElevatorLockedPressed();
                        return;
                    }

                    StopAutoSelect();
                    btn.SetButtonState(ElevatorButtonState.Pressed, latchedDown: true);
                    btn.AnimatePress(holdDown: true, isAutoPress: false);
                    StartRideOrComplete(glm, _targetFloorIndex, btn);
                    return;
            }
        }

        private void StartRideOrComplete(GameLoopManager glm, int destFloorIndex, ElevatorButton pressedBtn)
        {
            if (_isTransitioning) return;

            // Floor 19 Climax (Act 4 -> Act 5): ALWAYS play the shaft fall & wake-up cutscene instead of a normal ride!
            if (glm?.CurrentFloor != null && glm.CurrentFloor.freeFallClimaxOnCloses)
            {
                StartCoroutine(CloseAndCompleteRoutine(glm));
                return;
            }

            if (glm != null && destFloorIndex >= 0 && glm.FloorSequence != null && destFloorIndex < glm.FloorSequence.Count)
            {
                StartCoroutine(RideToFloorRoutine(glm, destFloorIndex, pressedBtn));
            }
            else if (glm != null && glm.HasNextFloor && destFloorIndex < 900)
            {
                StartCoroutine(RideToFloorRoutine(glm, glm.CurrentFloorIndex + 1, pressedBtn));
            }
            else
            {
                StartCoroutine(CloseAndCompleteRoutine(glm));
            }
        }

        public void TryTriggerEscape(GameObject interactor)
        {
            if (_isTransitioning) return;

            var glm = GameLoopManager.Instance;
            if (_isJammed)
            {
                ProceduralAudioBank.PlayElevatorLocked(transform.position);
                FlashIndicatorRejected("ERR");
                return;
            }
            if (!_escapeUnlocked)
            {
                ProceduralAudioBank.PlayElevatorLocked(transform.position);
                glm?.NotifyElevatorLockedPressed();
                return;
            }

            StartRideOrComplete(glm, _targetFloorIndex, buttonPanel?.FindButtonForFloor(_targetFloorIndex));
        }

        public void SetThroughWallHighlight(bool visible)
        {
            _highlightRequested = visible;
            SyncHighlightVisibility();
        }

        private void SyncHighlightVisibility()
        {
            bool show = _highlightRequested;
            if (show)
            {
                var glm = GameLoopManager.Instance;
                var cam = glm?.Player?.PlayerCamera;
                Vector3 checkPos = cam != null ? cam.transform.position : (glm?.Player != null ? glm.Player.transform.position : Vector3.one * 9999f);
                // Hide the through-wall beacon when player is inside (or right inside the mouth of) the Elevator cabin
                // so the green ZTest-Always box never paints over the cabin frame, COP buttons, or billowing smoke!
                Bounds hideBounds = GetSafeZoneWorldBounds();
                hideBounds.Expand(0.85f);
                if (hideBounds.Contains(checkPos))
                    show = false;
            }
            for (int i = 0; i < throughWallHighlightRenderers.Count; i++)
            {
                if (throughWallHighlightRenderers[i] != null && throughWallHighlightRenderers[i].enabled != show)
                    throughWallHighlightRenderers[i].enabled = show;
            }
        }

        private void UpdateHallLantern(bool unlocked, bool anomaly)
        {
            if (hallLanternRenderer == null) return;
            if (_lanternMpb == null) _lanternMpb = new MaterialPropertyBlock();

            Color col = !unlocked
                ? ArtPalette.LightElevatorCabin * 0.45f
                : (anomaly ? ArtPalette.ElevatorButtonAlert : ArtPalette.SignalSafeExit);
            hallLanternRenderer.GetPropertyBlock(_lanternMpb);
            _lanternMpb.SetColor(BaseColorId, col);
            _lanternMpb.SetColor(EmissionColorId, col * (unlocked ? 2.4f : 0.6f));
            hallLanternRenderer.SetPropertyBlock(_lanternMpb);
        }

        public Bounds GetSafeZoneWorldBounds()
        {
            if (safeZoneTrigger != null)
                return safeZoneTrigger.bounds;
            return new Bounds(transform.position, new Vector3(2.8f, 3f, 2.8f));
        }

        public bool IsInsideSafeZone(Vector3 worldPos)
        {
            if (safeZoneTrigger == null) return false;
            return safeZoneTrigger.bounds.Contains(worldPos);
        }

        private IEnumerator RideToFloorRoutine(GameLoopManager glm, int targetFloorIndex, ElevatorButton pressedBtn)
        {
            _isTransitioning = true;
            SetThroughWallHighlight(false);

            var targetDef = (glm.FloorSequence != null && targetFloorIndex >= 0 && targetFloorIndex < glm.FloorSequence.Count)
                ? glm.FloorSequence[targetFloorIndex]
                : null;
            string nextCode = targetDef != null ? targetDef.floorDisplayCode : glm.NextFloorDisplayCode;
            // Acts 3-4: the lift never says where it is going. Without this the number showed for a moment before the doors opened
            if (targetDef != null && targetDef.useWildcardQuestionPanel && !targetDef.isSafeLobby && !targetDef.useRelocatingElevator) nextCode = "?";
            bool goingUp = targetFloorIndex >= _currentFloorIndex && targetFloorIndex != 10;

            glm.NotifyElevatorRideStarted();
            // after the end of Act 2 (LobbyChase) the doors are shut already and the lift is moving
            if (leftDoor == null || Vector3.Distance(leftDoor.localPosition, leftDoorClosedPos) > 0.01f)
            {
                ProceduralAudioBank.PlayElevatorDing(transform.position);
                ProceduralAudioBank.PlayElevatorDoors(transform.position);
                yield return AnimateDoors(open: false, config != null ? config.elevatorDoorCloseDuration : 1.3f);
            }
            glm.NotifyElevatorDoorsClosedForRide();

            for (int i = 0; i < floorIndicators.Count; i++)
                floorIndicators[i]?.SetMoving(true, goingUp: goingUp, targetCode: nextCode);

            if (_rideAudioSource != null)
            {
                _rideAudioSource.volume = 0.52f * GameSettingsManager.SfxVolumeScale;
                _rideAudioSource.Play();
            }

            // Smoothly crossfade the per-floor post-processing filter across the ride + door-opening!
            if (targetDef != null)
                glm.BeginFilterCrossfade(targetDef.postFilterPreset, Mathf.Max(1.0f, rideTravelDuration + 0.9f));

            var player = glm.Player;
            float elapsed = 0f;
            bool swapped = false;

            while (elapsed < rideTravelDuration)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / Mathf.Max(0.2f, rideTravelDuration));
                float shake = Mathf.Sin(u * Mathf.PI) * 0.016f;
                player?.SetRideShake(shake);

                if (!swapped && u >= 0.45f)
                {
                    swapped = true;
                    // Keep the in-progress filter crossfade running smoothly instead of snapping on swap!
                    glm.SkipNextPostFilterUpdate();
                    glm.LoadFloorByIndexMidRide(targetFloorIndex);
                }

                if (u >= 0.72f)
                {
                    for (int i = 0; i < floorIndicators.Count; i++)
                        floorIndicators[i]?.SetFloorCode(nextCode, _targetUsesAnomaly ? ArtPalette.ElevatorButtonAlert : ArtPalette.SignalSafeExit);
                }

                yield return null;
            }

            player?.SetRideShake(0f);
            if (_rideAudioSource != null)
            {
                _rideAudioSource.volume = 0f;
                _rideAudioSource.Stop();
            }

            if (pressedBtn != null)
                pressedBtn.SetButtonState(ElevatorButtonState.CurrentFloor, latchedDown: false);

            ProceduralAudioBank.PlayElevatorDing(transform.position);
            ProceduralAudioBank.PlayElevatorDoors(transform.position);
            yield return AnimateDoors(open: true, 1.15f);

            _isTransitioning = false;
            glm.NotifyFloorDoorsOpened();
        }

        private IEnumerator CloseAndCompleteRoutine(GameLoopManager glm)
        {
            // Floor 19 Climax (Idea #7): False Ground-Floor 'G' Ding -> doors crack to blackness -> cables snap -> Freefall into Act 5!
            if (glm?.CurrentFloor != null && glm.CurrentFloor.freeFallClimaxOnCloses)
            {
                yield return FreefallClimaxRoutine(glm);
                yield break;
            }

            _isTransitioning = true;
            SetThroughWallHighlight(false);
            if (glm?.Flashlight != null && glm.Flashlight.IsOn)
                glm.Flashlight.SetState(false, silent: false);
            ProceduralAudioBank.PlayElevatorDing(transform.position);
            ProceduralAudioBank.PlayElevatorDoors(transform.position);

            yield return AnimateDoors(open: false, config != null ? config.elevatorDoorCloseDuration : 1.4f);
            glm?.NotifyElevatorDoorsClosedForRide();

            glm?.TriggerFloorEscaped();
        }

        private IEnumerator FreefallClimaxRoutine(GameLoopManager glm)
        {
            // Act 4 -> Act 5 full shaft fall & wake-up transition cutscene (replaces placeholder drop!)
            if (Act4to5TransitionCutscene.Instance != null && Act4to5TransitionCutscene.Instance.TryBeginFromElevator(this))
                yield break;

            _isTransitioning = true;
            SetThroughWallHighlight(false);
            if (glm?.Flashlight != null && glm.Flashlight.IsOn)
                glm.Flashlight.SetState(false, silent: false);

            var player = glm?.Player;
            glm?.NotifyElevatorRideStarted();
            PlayerController.LockCursor(true);

            // 1. Doors close smoothly in the "lone" elevator.
            ProceduralAudioBank.PlayElevatorDoors(transform.position);
            yield return AnimateDoors(open: false, 0.85f);
            glm?.NotifyElevatorDoorsClosedForRide();

            // 2. False Ground-Floor ding: display softly chimes 'G'.
            SetFloorDisplay("G", ArtPalette.LightElevatorCabin);
            ProceduralAudioBank.PlayElevatorDing(transform.position);
            yield return new WaitForSeconds(0.95f);

            // 3. Doors crack open to sheer blackness (just a sliver of void).
            ProceduralAudioBank.PlayElevatorDoors(transform.position);
            Vector3 lClosed = leftDoor != null ? leftDoorClosedPos : Vector3.zero;
            Vector3 rClosed = rightDoor != null ? rightDoorClosedPos : Vector3.zero;
            Vector3 lCrack = leftDoor != null ? Vector3.Lerp(leftDoorClosedPos, leftDoorOpenPos, 0.13f) : lClosed;
            Vector3 rCrack = rightDoor != null ? Vector3.Lerp(rightDoorClosedPos, rightDoorOpenPos, 0.13f) : rClosed;
            float crackT = 0f;
            while (crackT < 0.32f)
            {
                crackT += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(crackT / 0.32f));
                if (leftDoor != null) leftDoor.localPosition = Vector3.Lerp(lClosed, lCrack, k);
                if (rightDoor != null) rightDoor.localPosition = Vector3.Lerp(rClosed, rCrack, k);
                yield return null;
            }
            yield return new WaitForSeconds(0.75f);

            // 4. CABLES SNAP -> doors slam shut, cabin drops violently!
            ProceduralAudioBank.PlayPowerDown(transform.position, 1.0f);
            ProceduralAudioBank.PlayElevatorLocked(transform.position);
            ProceduralAudioBank.PlayElevatorAlarm(transform.position);
            ProceduralAudioBank.PlayElevatorDoors(transform.position);

            float slamT = 0f;
            while (slamT < 0.14f)
            {
                slamT += Time.deltaTime;
                float k = Mathf.Clamp01(slamT / 0.14f);
                if (leftDoor != null) leftDoor.localPosition = Vector3.Lerp(lCrack, lClosed, k);
                if (rightDoor != null) rightDoor.localPosition = Vector3.Lerp(rCrack, rClosed, k);
                yield return null;
            }
            if (leftDoor != null) leftDoor.localPosition = leftDoorClosedPos;
            if (rightDoor != null) rightDoor.localPosition = rightDoorClosedPos;

            if (_rideAudioSource != null)
            {
                _rideAudioSource.pitch = 0.55f;
                _rideAudioSource.volume = 0.85f * GameSettingsManager.SfxVolumeScale;
                _rideAudioSource.Play();
            }

            string[] spinCodes = { "G", "19", "14", "404", "999", "-0", "??", "666" };
            Color[] spinColors = { ArtPalette.LightElevatorCabin, ArtPalette.SignalDanger, ArtPalette.ElevatorButtonAmber, ArtPalette.SignalDanger };

            float dropT = 0f;
            const float dropDur = 2.8f;
            int lastCode = -1;
            while (dropT < dropDur)
            {
                dropT += Time.deltaTime;
                float u = Mathf.Clamp01(dropT / dropDur);
                float intensity = Mathf.Lerp(0.02f, 0.16f, u) + Mathf.Sin(dropT * 38f) * 0.045f * u;
                player?.SetRideShake(Mathf.Abs(intensity));
                if (_rideAudioSource != null) _rideAudioSource.pitch = Mathf.Lerp(0.6f, 1.5f, u);

                int codeIdx = Mathf.FloorToInt(dropT / 0.085f) % spinCodes.Length;
                if (codeIdx != lastCode)
                {
                    lastCode = codeIdx;
                    SetFloorDisplay(spinCodes[codeIdx], spinColors[Mathf.FloorToInt(dropT / 0.17f) % spinColors.Length]);
                }
                yield return null;
            }

            player?.SetRideShake(0f);
            if (_rideAudioSource != null)
            {
                _rideAudioSource.volume = 0f;
                _rideAudioSource.Stop();
                _rideAudioSource.pitch = 1f;
            }
            SetFloorDisplay("?", ArtPalette.SignalDanger);
            yield return new WaitForSeconds(0.35f);

            glm?.TriggerFloorEscaped();
        }

        private IEnumerator AnimateDoors(bool open, float duration)
        {
            Vector3 lFrom = leftDoor != null ? leftDoor.localPosition : Vector3.zero;
            Vector3 rFrom = rightDoor != null ? rightDoor.localPosition : Vector3.zero;
            Vector3 lTo = open ? leftDoorOpenPos : leftDoorClosedPos;
            Vector3 rTo = open ? rightDoorOpenPos : rightDoorClosedPos;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / Mathf.Max(0.05f, duration));
                if (leftDoor != null) leftDoor.localPosition = Vector3.Lerp(lFrom, lTo, t);
                if (rightDoor != null) rightDoor.localPosition = Vector3.Lerp(rFrom, rTo, t);
                yield return null;
            }

            if (leftDoor != null) leftDoor.localPosition = lTo;
            if (rightDoor != null) rightDoor.localPosition = rTo;
        }
    }
}

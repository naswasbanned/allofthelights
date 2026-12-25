using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace AllOfTheLights
{
    public enum FloorPhase
    {
        SafeLobby,
        Patrol,
        Escape,
        Riding,
        Escaped,
        Dead
    }

    /// <summary>
    /// Orchestrates the persistent multi-floor story progression:
    /// Hotel Lobby (L) -> Ride Up -> Floor 1 (1, slow fog) -> Ride Up -> Floor 2 (2, faster fog) -> Shift Complete.
    /// Swaps FloorInstanceRoot prefabs seamlessly while the Elevator doors are closed.
    /// </summary>
    public class GameLoopManager : MonoBehaviour
    {
        public static GameLoopManager Instance { get; private set; }

        [Header("Floor Sequence (Lobby -> Floor 1 -> Floor 2)")]
        [SerializeField] private List<FloorDefinitionSO> floorSequence = new List<FloorDefinitionSO>();
        [SerializeField] private Transform floorContainer;

        [Header("Persistent Scene Systems")]
        [SerializeField] private PlayerController player;
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private FlashlightController flashlight;
        [SerializeField] private FogFloodFillSystem fogSystem;
        [SerializeField] private ElevatorController elevator;
        [SerializeField] private NarratorController narrator;
        [SerializeField] private OutdoorDistanceFogController outdoorFog;
        [SerializeField] private WatcherDirector watcherDirector;

        [Header("Custom Recorded SFX Clips")]
        [SerializeField] private AudioClip[] footstepClips;
        [SerializeField] private AudioClip doorClip;
        [SerializeField] private AudioClip gasReleaseClip;
        [SerializeField] private AudioClip powerDownClip;
        [SerializeField] private AudioClip elevatorDingClip;
        [SerializeField] private AudioClip elevatorRideLoopClip;
        [SerializeField] private AudioClip fogHissLoopClip;
        [SerializeField] private AudioClip quietOfficeLoopClip;
        [SerializeField] private AudioClip heartbeatLoopClip;
        [SerializeField] private AudioClip elevatorDoorsClip;
        [SerializeField] private AudioClip elevatorSlamCrackClip;
        [SerializeField] private AudioClip cableCreakLoopClip;
        [SerializeField] private AudioClip shaftWindRoarLoopClip;
        [SerializeField] private AudioClip fallImpactThudClip;
        [SerializeField] private AudioClip wakeUpBreathClip;
        [SerializeField] private AudioClip earRingLoopClip;
        [SerializeField] private AudioClip fluorescentHumLoopClip;
        [SerializeField] private AudioClip fallWhooshClip;
        [SerializeField] private AudioClip elevRailLoopClip;
        [SerializeField] private AudioClip railScrapeClip;

        [Header("Surface Footstep Clips (CC0 — Auto-sliced into 1-shots)")]
        [SerializeField] private AudioClip stepCarpetClip;
        [SerializeField] private AudioClip stepConcreteClip;
        [SerializeField] private AudioClip stepGrassClip;
        [SerializeField] private AudioClip stepWoodClip;
        [SerializeField] private AudioClip stepWaterClip;
        [SerializeField] private AudioClip stepDeepWaterClip;
        [SerializeField] private AudioClip stepMetalClip;
        [SerializeField] private AudioClip disturbingVoicesClip;

        [Header("Flow")]
        [SerializeField] private bool showMainMenuOnStart = true;

        private const string SaveKeyFloor = "AOTL_SavedFloor";
        private const float BaseRoomToneVolume = 0.14f;

        private AudioSource _roomToneSource;
        private float _roomToneVolumeMultiplier = 1f;
        private bool _isInMainMenu;
        private bool _isMenuTransitioning;
        private Coroutine _menuTransitionRoutine;

        private FloorInstanceRoot _activeFloorRoot;
        private int _currentFloorIndex;
        private FloorDefinitionSO _currentFloorDef;
        private FloorConfigSO _activeConfig;

        private List<LightSwitch> _switches = new List<LightSwitch>();
        private List<ExitSignController> _exitSigns = new List<ExitSignController>();
        private List<Light> _moonlightLights = new List<Light>();

        private FloorPhase _phase = FloorPhase.SafeLobby;
        private int _switchedOffCount;
        private float _totalRunTime;
        private float _floorElapsedTime;
        private float _escapeStartTime;
        private bool _skipNextPostFilterUpdate;
        private Color _targetSkyAmbient;
        private Color _targetEquatorAmbient;
        private Color _targetGroundAmbient;

        public FloorConfigSO Config => _activeConfig;
        public FloorDefinitionSO CurrentFloor => _currentFloorDef;
        public int CurrentFloorIndex => _currentFloorIndex;
        public IReadOnlyList<FloorDefinitionSO> FloorSequence => floorSequence;
        public bool HasNextFloor => floorSequence != null && _currentFloorIndex + 1 < floorSequence.Count;
        public string NextFloorTitle => HasNextFloor ? floorSequence[_currentFloorIndex + 1].floorTitle : string.Empty;
        public string NextFloorDisplayCode => HasNextFloor ? floorSequence[_currentFloorIndex + 1].floorDisplayCode : string.Empty;

        public FloorPhase CurrentPhase => _phase;
        public int TotalSwitches => _switches.Count;
        public int SwitchedOffCount => _switchedOffCount;
        public int RemainingSwitches => Mathf.Max(0, _switches.Count - _switchedOffCount);
        public float ElapsedTime => _floorElapsedTime;
        public float TotalRunTime => _totalRunTime;
        public float EscapeDuration => (_phase == FloorPhase.Escaped || _phase == FloorPhase.Dead || _phase == FloorPhase.Escape)
            ? (_escapeStartTime > 0f ? Mathf.Max(0f, _floorElapsedTime - _escapeStartTime) : 0f)
            : 0f;

        public PlayerController Player => player;
        public FogFloodFillSystem FogSystem => fogSystem;
        public ElevatorController Elevator => elevator;
        public FlashlightController Flashlight => flashlight;
        public PlayerInteractor Interactor => interactor;
        public NarratorController Narrator => narrator;
        public FloorInstanceRoot ActiveFloorRoot => _activeFloorRoot;

        public void SetRoomToneVolumeMultiplier(float multiplier)
        {
            _roomToneVolumeMultiplier = Mathf.Clamp01(multiplier);
            if (_roomToneSource != null)
                _roomToneSource.volume = BaseRoomToneVolume * _roomToneVolumeMultiplier * GameSettingsManager.AmbienceVolumeScale;
        }

        public bool IsInMainMenu => _isInMainMenu;
        public int SavedFloorIndex => Mathf.Clamp(PlayerPrefs.GetInt(SaveKeyFloor, 0), 0, Mathf.Max(0, (floorSequence != null ? floorSequence.Count : 1) - 1));
        public bool HasSavedProgress => SavedFloorIndex > 0;

        public event Action<FloorDefinitionSO> OnFloorArrived;
        public event Action<int, int> OnSwitchFlipped;
        public event Action OnLastSwitchTriggered;
        public event Action<float, bool> OnPlayerDrainChanged;
        public event Action<FloorPhase> OnPhaseChanged;
        public event Action<bool> OnMainMenuStateChanged;

        public void ConfigureMultiFloor(
            List<FloorDefinitionSO> sequence,
            Transform container,
            PlayerController pc,
            PlayerInteractor pi,
            FlashlightController fc,
            FogFloodFillSystem fog,
            ElevatorController elev,
            NarratorController narr)
        {
            floorSequence = sequence ?? new List<FloorDefinitionSO>();
            floorContainer = container;
            player = pc;
            interactor = pi;
            flashlight = fc;
            fogSystem = fog;
            elevator = elev;
            narrator = narr;
        }

        public void ConfigureCustomAudio(
            AudioClip[] footsteps,
            AudioClip door,
            AudioClip gasRelease,
            AudioClip powerDown = null,
            AudioClip elevatorDing = null,
            AudioClip elevatorRideLoop = null,
            AudioClip fogHissLoop = null,
            AudioClip quietOfficeLoop = null,
            AudioClip heartbeatLoop = null)
        {
            footstepClips = footsteps;
            doorClip = door;
            gasReleaseClip = gasRelease;
            powerDownClip = powerDown;
            elevatorDingClip = elevatorDing;
            elevatorRideLoopClip = elevatorRideLoop;
            fogHissLoopClip = fogHissLoop;
            quietOfficeLoopClip = quietOfficeLoop;
            heartbeatLoopClip = heartbeatLoop;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            ProceduralAudioBank.RegisterCustomClips(
                footstepClips, doorClip, gasReleaseClip,
                powerDownClip, elevatorDingClip, elevatorRideLoopClip,
                fogHissLoopClip, quietOfficeLoopClip, heartbeatLoopClip,
                elevatorDoorsClip, elevatorSlamCrackClip, cableCreakLoopClip,
                shaftWindRoarLoopClip, fallImpactThudClip, wakeUpBreathClip,
                earRingLoopClip, fluorescentHumLoopClip,
                fallWhooshClip, elevRailLoopClip, railScrapeClip);
            ProceduralAudioBank.RegisterSurfaceFootsteps(
                stepCarpetClip, stepConcreteClip, stepGrassClip,
                stepWoodClip, stepWaterClip, stepMetalClip);
            ProceduralAudioBank.RegisterExtraAudio(stepDeepWaterClip, disturbingVoicesClip);

            if (ProceduralAudioBank.QuietOfficeLoopClip != null)
            {
                _roomToneSource = gameObject.AddComponent<AudioSource>();
                _roomToneSource.clip = ProceduralAudioBank.QuietOfficeLoopClip;
                _roomToneSource.loop = true;
                _roomToneSource.spatialBlend = 0f;
                _roomToneSource.volume = BaseRoomToneVolume * _roomToneVolumeMultiplier * GameSettingsManager.AmbienceVolumeScale;
                _roomToneSource.playOnAwake = false;
                _roomToneSource.Play();
            }

#if UNITY_EDITOR
            // Safety guard: destroy any leftover Editor Floor Preview root before runtime loads floor 0
            foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (go != null && go.name == "__EDITOR_FLOOR_PREVIEW__" && go.transform.parent == null && !UnityEditor.EditorUtility.IsPersistent(go))
                {
                    go.SetActive(false);
                    Destroy(go);
                }
            }
#endif

            if (player == null) player = FindFirstObjectByType<PlayerController>();
            if (interactor == null) interactor = FindFirstObjectByType<PlayerInteractor>();
            if (flashlight == null) flashlight = FindFirstObjectByType<FlashlightController>();
            if (fogSystem == null) fogSystem = FindFirstObjectByType<FogFloodFillSystem>();
            if (elevator == null) elevator = FindFirstObjectByType<ElevatorController>();
            if (narrator == null) narrator = FindFirstObjectByType<NarratorController>();
            if (outdoorFog == null) outdoorFog = GetComponent<OutdoorDistanceFogController>();
            if (outdoorFog != null) outdoorFog.OnMoodApplied += HandleOutdoorFogMoodApplied;
            elevator?.RefreshAudioClips();
            fogSystem?.RefreshAudioClips();
            narrator?.SetEnabled(false); // UPD-002: self-driven story pivot (no narrator PA/subtitles)
            if (floorContainer == null)
            {
                var go = new GameObject("ActiveFloorContainer");
                floorContainer = go.transform;
            }
            if (GetComponent<Act4EntranceCutscene>() == null)
                gameObject.AddComponent<Act4EntranceCutscene>();
            if (GetComponent<Act4to5TransitionCutscene>() == null)
                gameObject.AddComponent<Act4to5TransitionCutscene>();
            if (watcherDirector == null)
                watcherDirector = GetComponent<WatcherDirector>();

            GameSettingsManager.EnsureInstance();
            GameSettingsManager.OnGraphicsTierChanged -= HandleGraphicsTierChanged;
            GameSettingsManager.OnGraphicsTierChanged += HandleGraphicsTierChanged;
            GameSettingsManager.OnSettingsApplied -= HandleSettingsApplied;
            GameSettingsManager.OnSettingsApplied += HandleSettingsApplied;
        }

        private void HandleSettingsApplied()
        {
            if (_roomToneSource != null)
                _roomToneSource.volume = BaseRoomToneVolume * _roomToneVolumeMultiplier * GameSettingsManager.AmbienceVolumeScale;
        }

        private void HandleGraphicsTierChanged(GraphicsQualityTier newTier)
        {
            if (_isInMainMenu || _currentFloorDef == null) return;
            SyncAmbientFromTierProfile(newTier);
        }

        private void SyncAmbientFromTierProfile(GraphicsQualityTier tier)
        {
            if (_activeFloorRoot == null) return;
            var tierProf = _activeFloorRoot.GetComponent<FloorGraphicsTierProfile>();
            if (tierProf != null && tierProf.overrideAmbientOnHighTiers)
            {
                UpdateTargetAmbient();
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = _targetSkyAmbient;
                RenderSettings.ambientEquatorColor = _targetEquatorAmbient;
                RenderSettings.ambientGroundColor = _targetGroundAmbient;
            }
        }

        private void Start()
        {
            if (floorSequence != null && floorSequence.Count > 0)
            {
                if (showMainMenuOnStart)
                {
                    EnterMainMenu();
                }
                else
                {
                    LoadFloor(0, spawnInsideElevator: false);
                    NotifyFloorDoorsOpened();
                }
            }
            else
            {
                Debug.LogWarning("[GameLoopManager] floorSequence is empty.");
            }
        }

        public void EnterMainMenu()
        {
            if (floorSequence == null || floorSequence.Count == 0) return;
            Act4EntranceCutscene.Instance?.CancelAndRestore();
            Act4to5TransitionCutscene.Instance?.CancelAndRestore();
            if (_menuTransitionRoutine != null) { StopCoroutine(_menuTransitionRoutine); _menuTransitionRoutine = null; }
            _isMenuTransitioning = false;
            _isInMainMenu = true;
            watcherDirector?.ClearAndStop();
            LoadFloor(0, spawnInsideElevator: false);
            elevator?.SetDoorsOpenInstant();
            flashlight?.SetState(false, silent: true);
            flashlight?.SetInputEnabled(false);
            interactor?.SetInteractionEnabled(false);
            player?.SetInputEnabled(false);

            // Dead-center straight-on hero Elevator mascot framing (matches Figma UI Design — Aero Satin v2!)
            Vector3 menuCamPos = new Vector3(-8.80f, 1.44f, -6.00f);
            Vector3 lookTarget = new Vector3(-14.20f, 1.38f, -6.00f);
            player?.SetCutsceneCameraOverride(menuCamPos, Quaternion.LookRotation(lookTarget - menuCamPos), 48f);
            PlayerController.LockCursor(false);
            OnMainMenuStateChanged?.Invoke(true);
        }

        public void StartFromMenu()
        {
            if (!_isInMainMenu || _isMenuTransitioning) return;
            _menuTransitionRoutine = StartCoroutine(MenuDoorCloseTransitionRoutine(targetIndex: 0));
        }

        public void ContinueFromMenu()
        {
            if (!_isInMainMenu || _isMenuTransitioning) return;
            int target = SavedFloorIndex;
            _menuTransitionRoutine = StartCoroutine(MenuDoorCloseTransitionRoutine(targetIndex: Mathf.Max(0, target)));
        }

        private System.Collections.IEnumerator MenuDoorCloseTransitionRoutine(int targetIndex)
        {
            _isMenuTransitioning = true;
            OnMainMenuStateChanged?.Invoke(false);

            Vector3 startCam = new Vector3(-8.80f, 1.44f, -6.00f);
            Vector3 endCam = new Vector3(-9.35f, 1.44f, -6.00f);
            Vector3 lookTarget = new Vector3(-14.20f, 1.38f, -6.00f);
            Quaternion lookRot = Quaternion.LookRotation(lookTarget - startCam);

            // Physically close the live 3D Elevator double doors with subtle forward push-in!
            const float closeDur = 0.85f;
            if (elevator != null)
                elevator.PlayMenuDoorClose(closeDur);

            float t = 0f;
            while (t < closeDur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / closeDur);
                float e = u * u * (3f - 2f * u);
                player?.SetCutsceneCameraOverride(Vector3.Lerp(startCam, endCam, e), lookRot, Mathf.Lerp(48f, 45f, e));
                yield return null;
            }

            yield return new WaitForSeconds(0.22f);

            _isInMainMenu = false;
            _totalRunTime = 0f;

            if (targetIndex <= 0)
            {
                Vector3 spawnPos = (_currentFloorDef != null && _currentFloorDef.overrideSpawnPoint)
                    ? _currentFloorDef.spawnWorldPosition
                    : (_activeFloorRoot != null && _activeFloorRoot.CustomSpawnPoint != null
                        ? _activeFloorRoot.CustomSpawnPoint.position
                        : new Vector3(-4.0f, 0.05f, -6.0f));
                float spawnYaw = (_currentFloorDef != null && _currentFloorDef.overrideSpawnPoint)
                    ? _currentFloorDef.spawnYaw
                    : (_activeFloorRoot != null && _activeFloorRoot.CustomSpawnPoint != null
                        ? _activeFloorRoot.CustomSpawnPoint.eulerAngles.y
                        : -90f);

                player?.ReleaseCutsceneCamera(spawnPos, spawnYaw, 0f, player.DefaultFov);
                elevator?.SetDoorsOpenInstant();
                flashlight?.SetInputEnabled(true);
                interactor?.SetInteractionEnabled(true);
                NotifyFloorDoorsOpened();
            }
            else
            {
                player?.ReleaseCutsceneCamera(new Vector3(-15.2f, 0.05f, -6.0f), 90f, 0f, player.DefaultFov);
                LoadFloor(targetIndex, spawnInsideElevator: true);
                elevator?.SetDoorsClosedInstant();
                if (elevator != null)
                    yield return elevator.PlayMenuDoorOpen(0.85f);
                NotifyFloorDoorsOpened();
            }

            _isMenuTransitioning = false;
            _menuTransitionRoutine = null;
        }

        public void ReturnToMainMenu()
        {
            EnterMainMenu();
        }

        private void OnDestroy()
        {
            GameSettingsManager.OnGraphicsTierChanged -= HandleGraphicsTierChanged;
            GameSettingsManager.OnSettingsApplied -= HandleSettingsApplied;
            if (outdoorFog != null)
                outdoorFog.OnMoodApplied -= HandleOutdoorFogMoodApplied;
            if (Instance == this)
                Instance = null;
        }

        private void HandleOutdoorFogMoodApplied(bool isOutdoorActive, Color sky, Color equator, Color ground)
        {
            if (isOutdoorActive)
            {
                _targetSkyAmbient = sky;
                _targetEquatorAmbient = equator;
                _targetGroundAmbient = ground;
            }
            else if (_activeConfig != null)
            {
                UpdateTargetAmbient();
                RenderSettings.ambientSkyColor = _targetSkyAmbient;
                RenderSettings.ambientEquatorColor = _targetEquatorAmbient;
                RenderSettings.ambientGroundColor = _targetGroundAmbient;
            }
        }

        private void Update()
        {
            if (_phase == FloorPhase.SafeLobby || _phase == FloorPhase.Patrol || _phase == FloorPhase.Escape)
            {
                _totalRunTime += Time.deltaTime;
                _floorElapsedTime += Time.deltaTime;
                float t = Time.deltaTime * 2.5f;
                RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, _targetSkyAmbient, t);
                RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, _targetEquatorAmbient, t);
                RenderSettings.ambientGroundColor = Color.Lerp(RenderSettings.ambientGroundColor, _targetGroundAmbient, t);
            }

            HandleRestartInput();
        }

        private void HandleRestartInput()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.rKey.wasPressedThisFrame && kb.leftShiftKey.isPressed)
            {
                // Shift+R always reloads full prototype from Hotel Lobby
                RestartFullRun();
                return;
            }

            if (!kb.rKey.wasPressedThisFrame) return;

            if (_phase == FloorPhase.Dead)
            {
                RetryCurrentFloor();
            }
            else if (_phase == FloorPhase.Escaped)
            {
                RestartFullRun();
            }
        }

        public void LoadFloor(int index, bool spawnInsideElevator) => LoadFloorInternal(index, spawnInsideElevator, isMidRideSwap: false);

        private void LoadFloorInternal(int index, bool spawnInsideElevator, bool isMidRideSwap)
        {
            if (floorSequence == null || index < 0 || index >= floorSequence.Count)
                return;

            // Destroy previous floor layout cleanly
            if (_activeFloorRoot != null)
            {
                _activeFloorRoot.gameObject.SetActive(false);
                Destroy(_activeFloorRoot.gameObject);
                _activeFloorRoot = null;
            }

            _currentFloorIndex = index;
            _currentFloorDef = floorSequence[index];
            _activeConfig = _currentFloorDef.floorConfig;
            _switchedOffCount = 0;
            _floorElapsedTime = 0f;
            _escapeStartTime = 0f;

            var curTier = GameSettingsManager.EnsureInstance().QualityTier;
            if (_currentFloorDef.layoutPrefab != null)
            {
                var inst = Instantiate(_currentFloorDef.layoutPrefab, floorContainer);
                inst.name = $"Floor_{_currentFloorDef.floorId}";
                _activeFloorRoot = inst.GetComponent<FloorInstanceRoot>();
                if (_activeFloorRoot == null)
                    _activeFloorRoot = inst.AddComponent<FloorInstanceRoot>();
                _activeFloorRoot.AutoCollectIfEmpty();
            }

            _switches = _activeFloorRoot != null ? _activeFloorRoot.Switches : new List<LightSwitch>();
            _exitSigns = _activeFloorRoot != null ? _activeFloorRoot.ExitSigns : new List<ExitSignController>();
            _moonlightLights = _activeFloorRoot != null ? _activeFloorRoot.MoonlightLights : new List<Light>();

            ApplyFloorConfig();

            // Apply FloorGraphicsTierProfile AFTER ApplyFloorConfig so tier ambient & PBR overrides take precedence!
            if (_activeFloorRoot != null)
            {
                var tierProf = _activeFloorRoot.GetComponent<FloorGraphicsTierProfile>();
                if (tierProf != null)
                {
                    tierProf.SetFloorDark(false);
                    tierProf.ApplyTier(curTier);
                }
                SyncAmbientFromTierProfile(curTier);
            }
            GameSettingsManager.Instance?.RefreshFloorBindings();

            bool isSafe = _currentFloorDef.isSafeLobby || _switches.Count == 0;
            _phase = isSafe ? FloorPhase.SafeLobby : FloorPhase.Patrol;

            // Re-bake volumetric flood-fill fog ONLY on floors that enable fog (saves CPU/GPU on Lobby & Tutorial Floors 1-2!)
            if (!isSafe && _currentFloorDef.enableFog)
                fogSystem?.ResetAndRebakeForFloor(_currentFloorDef, _activeFloorRoot);
            else
                fogSystem?.StopFogAndClearVolume();

            // Initialize / reset The Watcher passive darkness entity for this floor
            watcherDirector?.ResetForFloor(_currentFloorDef, _activeFloorRoot, player, flashlight);

            // Reset flashlight OFF on every new lit floor (story rule: turn it on when lights go out!)
            flashlight?.SetState(false, silent: true);
            flashlight?.SetInputEnabled(true);
            interactor?.SetInteractionEnabled(true);
            player?.SetInputEnabled(true);

            // Reset elevator state for new floor (Act 5 uses real persistent Elevator relocated to entry/exit wall pockets!)
            if (elevator != null)
            {
                bool hideElevator = _currentFloorDef != null && _currentFloorDef.hidePersistentElevator && !_currentFloorDef.useRelocatingElevator;
                if (elevator.gameObject.activeSelf == hideElevator)
                    elevator.gameObject.SetActive(!hideElevator);
                if (!hideElevator)
                {
                    GameObject entryPlug = null;
                    if (_activeFloorRoot != null)
                    {
                        var plugTr = _activeFloorRoot.transform.Find("Geometry/Walls/Wall_EntryPlug");
                        if (plugTr != null) entryPlug = plugTr.gameObject;
                    }
                    bool placeAtEntry = _currentFloorDef.useRelocatingElevator && _currentFloorDef.elevatorHasEntryAnchor && (isMidRideSwap || spawnInsideElevator);
                    elevator.PrepareForFloor(_currentFloorDef.floorDisplayCode, unlockedAtStart: isSafe, currentFloorIndex: _currentFloorIndex);
                    elevator.ConfigureRelocationForFloor(_currentFloorDef, placeAtEntry, entryPlug);
                }
            }

            // Place player only on initial load / death retry (mid-ride swap preserves player inside closed cabin!)
            if (isMidRideSwap)
            {
                // Handled in LoadFloorByIndexMidRide so player keeps exact local pose inside moving cabin!
            }
            else if (spawnInsideElevator && elevator != null && elevator.gameObject.activeSelf)
            {
                elevator.SetDoorsOpenInstant();
                if (_currentFloorDef.useRelocatingElevator)
                {
                    Vector3 insidePos = elevator.transform.TransformPoint(new Vector3(0.30f, 0.05f, 0f));
                    player?.Teleport(insidePos, elevator.transform.eulerAngles.y + 90f, 0f);
                    elevator.ArmRelocationAfterDoorsOpen();
                }
                else
                {
                    player?.Teleport(new Vector3(-15.2f, 0.05f, -6.0f), 90f, 0f);
                }
            }
            else if (!isSafe || _activeFloorRoot == null || _activeFloorRoot.CustomSpawnPoint == null)
            {
                if (_currentFloorDef.overrideSpawnPoint)
                    player?.Teleport(_currentFloorDef.spawnWorldPosition, _currentFloorDef.spawnYaw, 0f);
                else if (_activeFloorRoot != null && _activeFloorRoot.CustomSpawnPoint != null)
                    player?.Teleport(_activeFloorRoot.CustomSpawnPoint.position, _activeFloorRoot.CustomSpawnPoint.eulerAngles.y, 0f);
            }
            else
            {
                player?.Teleport(_activeFloorRoot.CustomSpawnPoint.position, _activeFloorRoot.CustomSpawnPoint.eulerAngles.y, 0f);
            }

            PlayerController.LockCursor(true);
            OnPhaseChanged?.Invoke(_phase);
        }

        public void BeginFilterCrossfade(FloorPostFilterPreset targetPreset, float duration)
        {
            var postFilter = GetComponent<FloorPostFilterVolume>();
            if (postFilter == null) postFilter = gameObject.AddComponent<FloorPostFilterVolume>();
            postFilter.TransitionToPreset(targetPreset, duration);
        }

        public void SkipNextPostFilterUpdate()
        {
            _skipNextPostFilterUpdate = true;
        }

        public void LoadNextFloorMidRide()
        {
            if (!HasNextFloor) return;
            LoadFloorByIndexMidRide(_currentFloorIndex + 1);
        }

        public void LoadFloorByIndexMidRide(int targetIndex)
        {
            if (floorSequence == null || targetIndex < 0 || targetIndex >= floorSequence.Count) return;

            // Preserve player's exact local standing pose inside the real persistent Elevator across rotation/relocation!
            bool hasLift = elevator != null && player != null && elevator.gameObject.activeSelf;
            Vector3 localPos = hasLift ? elevator.transform.InverseTransformPoint(player.transform.position) : Vector3.zero;
            float oldElevYaw = hasLift ? elevator.transform.eulerAngles.y : 0f;

            LoadFloorInternal(targetIndex, spawnInsideElevator: false, isMidRideSwap: true);

            if (hasLift && elevator.gameObject.activeSelf)
            {
                elevator.SetDoorsClosedInstant();
                float deltaYaw = Mathf.DeltaAngle(oldElevYaw, elevator.transform.eulerAngles.y);
                // Keep player safely seated at CabinFloor height (never sunken under slab after relocation)
                localPos.y = Mathf.Max(0.05f, localPos.y);
                Vector3 newWorldPos = elevator.transform.TransformPoint(localPos);
                float newYaw = player.transform.eulerAngles.y + deltaYaw;
                // FIX: Use signed player.CurrentPitch (-82..+82), NEVER localEulerAngles.x (which wraps -5° to 355° -> clamps to +82° straight down!)
                player.Teleport(newWorldPos, newYaw, player.CurrentPitch);
            }
            _phase = FloorPhase.Riding;
        }

        public void NotifyElevatorRideStarted()
        {
            _phase = FloorPhase.Riding;
            if (flashlight != null && flashlight.IsOn)
                flashlight.SetState(false, silent: false);
            // Keep fog rendered right outside the lift while the doors visibly slide shut!
            // Pause simulation/drain so player doesn't lose health in the closing doorway.
            fogSystem?.SetCutscenePaused(true);
            narrator?.Trigger(NarratorTrigger.ElevatorRideStart);
            OnPhaseChanged?.Invoke(_phase);
        }

        public void NotifyElevatorDoorsClosedForRide()
        {
            fogSystem?.SetCutscenePaused(false);
            fogSystem?.StopFogAndClearVolume();
        }

        public void NotifyFloorDoorsOpened()
        {
            if (_currentFloorDef == null) return;
            bool isSafe = _currentFloorDef.isSafeLobby || _switches.Count == 0;
            _phase = isSafe ? FloorPhase.SafeLobby : FloorPhase.Patrol;

            elevator?.ArmRelocationAfterDoorsOpen();
            SaveCheckpointForCurrentFloor();
            NotifyFloorArrivedUIOnly();
        }

        public void SaveCheckpointForCurrentFloor()
        {
            if (_currentFloorDef == null) return;
            // Never save checkpoint mid-sequence during Floor 10 Watcher Intro Room!
            if (watcherDirector?.ActiveIntroRoom != null && watcherDirector.ActiveIntroRoom.IsSequenceActive) return;
            if (_currentFloorIndex > PlayerPrefs.GetInt(SaveKeyFloor, 0))
            {
                PlayerPrefs.SetInt(SaveKeyFloor, _currentFloorIndex);
                PlayerPrefs.Save();
            }
        }

        public void NotifyFloorArrivedUIOnly()
        {
            if (_currentFloorDef == null) return;
            bool isSafe = _currentFloorDef.isSafeLobby || _switches.Count == 0;
            _phase = isSafe ? FloorPhase.SafeLobby : FloorPhase.Patrol;

            OnFloorArrived?.Invoke(_currentFloorDef);
            OnPhaseChanged?.Invoke(_phase);
            narrator?.NotifyFloorEntered(_currentFloorDef.floorId);
        }

        private void ApplyFloorConfig()
        {
            if (_activeConfig == null) return;

            player?.SetConfig(_activeConfig);
            flashlight?.SetConfig(_activeConfig);
            fogSystem?.SetConfig(_activeConfig);
            elevator?.SetConfig(_activeConfig);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            _targetSkyAmbient = _activeConfig.ambientLitSky;
            _targetEquatorAmbient = _activeConfig.ambientLitEquator;
            _targetGroundAmbient = _activeConfig.ambientLitGround;

            OutdoorFogMood floorMood = _currentFloorDef != null ? _currentFloorDef.outdoorFogMood : OutdoorFogMood.None;
            bool clearNear = _currentFloorDef != null && _currentFloorDef.clearPlayerAreaOutdoorFog;
            float fogStart = _currentFloorDef != null ? _currentFloorDef.outdoorFogStartDistance : 28f;
            float fogEnd = _currentFloorDef != null ? _currentFloorDef.outdoorFogEndDistance : 108f;
            if (outdoorFog != null && outdoorFog.ApplyForFloor(floorMood, player != null ? player.PlayerCamera : null, clearNear, fogStart, fogEnd, out Color fogSky, out Color fogEq, out Color fogGnd))
            {
                _targetSkyAmbient = fogSky;
                _targetEquatorAmbient = fogEq;
                _targetGroundAmbient = fogGnd;
            }
            else if (_currentFloorDef != null && _currentFloorDef.useIndoorDistanceFog)
            {
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = _currentFloorDef.indoorFogColor;
                RenderSettings.fogDensity = _currentFloorDef.indoorFogDensity;
                var cam = player != null ? player.PlayerCamera : null;
                if (cam != null)
                {
                    cam.backgroundColor = _currentFloorDef.indoorFogColor;
                    cam.farClipPlane = 110f;
                }
            }

            RenderSettings.ambientSkyColor = _targetSkyAmbient;
            RenderSettings.ambientEquatorColor = _targetEquatorAmbient;
            RenderSettings.ambientGroundColor = _targetGroundAmbient;

            if (_skipNextPostFilterUpdate)
            {
                _skipNextPostFilterUpdate = false;
            }
            else
            {
                var postFilter = GetComponent<FloorPostFilterVolume>();
                if (postFilter == null) postFilter = gameObject.AddComponent<FloorPostFilterVolume>();
                postFilter.ApplyPreset(_currentFloorDef != null ? _currentFloorDef.postFilterPreset : FloorPostFilterPreset.None);
            }

            for (int i = 0; i < _moonlightLights.Count; i++)
            {
                if (_moonlightLights[i] != null)
                    _moonlightLights[i].intensity = _activeConfig.moonlightIntensity;
            }
        }

        public void NotifySwitchTurnedOff(LightSwitch lightSwitch)
        {
            if (_phase != FloorPhase.Patrol) return;

            _switchedOffCount++;
            UpdateTargetAmbient();
            OnSwitchFlipped?.Invoke(_switchedOffCount, TotalSwitches);
            narrator?.NotifySwitchProgress(_switchedOffCount, TotalSwitches);

            if (_switchedOffCount >= TotalSwitches)
            {
                TriggerLastSwitchTurn();
            }
        }

        private void UpdateTargetAmbient()
        {
            if (_activeConfig == null) return;
            Color fogSky = default, fogEq = default, fogGnd = default;
            bool hasOutdoorFog = outdoorFog != null && outdoorFog.TryGetActiveAmbient(out fogSky, out fogEq, out fogGnd);
            if (hasOutdoorFog && outdoorFog.PreviewMoodOverride != OutdoorFogMood.None)
            {
                _targetSkyAmbient = fogSky;
                _targetEquatorAmbient = fogEq;
                _targetGroundAmbient = fogGnd;
                return;
            }

            Color litSky = hasOutdoorFog ? fogSky : _activeConfig.ambientLitSky;
            Color litEq = hasOutdoorFog ? fogEq : _activeConfig.ambientLitEquator;
            Color litGnd = hasOutdoorFog ? fogGnd : _activeConfig.ambientLitGround;

            if (!hasOutdoorFog && _activeFloorRoot != null)
            {
                var tierProf = _activeFloorRoot.GetComponent<FloorGraphicsTierProfile>();
                var gm = GameSettingsManager.Instance;
                if (tierProf != null && tierProf.TryGetTierAmbient(gm != null ? gm.QualityTier : GraphicsQualityTier.Recommended, out Color tSky, out Color tEq, out Color tGnd))
                {
                    litSky = tSky; litEq = tEq; litGnd = tGnd;
                }
            }

            if (TotalSwitches <= 0 || (_currentFloorDef != null && _currentFloorDef.preserveDaylightOnEscape))
            {
                _targetSkyAmbient = litSky;
                _targetEquatorAmbient = litEq;
                _targetGroundAmbient = litGnd;
                return;
            }
            float progress = Mathf.Clamp01(_switchedOffCount / (float)TotalSwitches);
            _targetSkyAmbient = Color.Lerp(litSky, _activeConfig.ambientDarkSky, progress);
            _targetEquatorAmbient = Color.Lerp(litEq, _activeConfig.ambientDarkEquator, progress);
            _targetGroundAmbient = Color.Lerp(litGnd, _activeConfig.ambientDarkGround, progress);
        }

        private void TriggerLastSwitchTurn()
        {
            _phase = FloorPhase.Escape;
            _escapeStartTime = _floorElapsedTime;

            // Auto-switch flashlight ON immediately when the last light goes out — UNLESS outdoor sunlight stays bright!
            bool keepDaylight = _currentFloorDef != null && _currentFloorDef.preserveDaylightOnEscape;
            if (!keepDaylight && flashlight != null && !flashlight.IsOn)
            {
                flashlight.SetState(true, silent: false);
            }

            for (int i = 0; i < _exitSigns.Count; i++)
            {
                if (_exitSigns[i] != null)
                    _exitSigns[i].SetEscapeActive(true);
            }

            ProceduralAudioBank.PlayPowerDown(player != null ? player.transform.position : Vector3.zero, 0.72f);

            // Floor 13 Climax (UPD-008 / Idea #3): jam elevator shut & unlock Emergency Exit Stairs kick-open!
            if (_currentFloorDef != null && _currentFloorDef.jamElevatorOnEscape)
            {
                elevator?.JamClosedForClimax();
            }
            else
            {
                elevator?.UnlockEscape();
            }

            if (_currentFloorDef != null && _currentFloorDef.unlockExitStairsOnEscape && _activeFloorRoot != null)
            {
                var kickStairs = _activeFloorRoot.GetComponentInChildren<ExitStairsKickOpen>(true);
                kickStairs?.UnlockForClimax();
            }

            if (_currentFloorDef != null && _currentFloorDef.enableFog)
            {
                fogSystem?.ActivateFog();
            }

            if (!keepDaylight && _activeFloorRoot != null)
            {
                foreach (var afl in _activeFloorRoot.GetComponentsInChildren<AccentFillLight>(true))
                    if (afl != null) afl.SetFloorDark(true);
                var tierProf = _activeFloorRoot.GetComponent<FloorGraphicsTierProfile>();
                if (tierProf != null) tierProf.SetFloorDark(true);
            }

            narrator?.Trigger(NarratorTrigger.LastSwitch);
            OnLastSwitchTriggered?.Invoke();
            OnPhaseChanged?.Invoke(_phase);
        }

        public void NotifyDoorHeldFog()
        {
            narrator?.NotifyDoorHeldFog();
        }

        public void NotifyElevatorLockedPressed()
        {
            narrator?.Trigger(NarratorTrigger.ElevatorLocked);
        }

        public void NotifyPlayerInFog(float normalizedHealth)
        {
            narrator?.NotifyPlayerInFog(normalizedHealth);
        }

        public void NotifyPlayerDrainChanged(float normalizedHealth, bool inFog)
        {
            OnPlayerDrainChanged?.Invoke(normalizedHealth, inFog);
        }

        public void TriggerFloorEscaped()
        {
            if (_phase == FloorPhase.Dead || _phase == FloorPhase.Escaped) return;
            _phase = FloorPhase.Escaped;
            narrator?.Trigger(NarratorTrigger.ElevatorEscape);
            LockPlayerForEndScreen();
            OnPhaseChanged?.Invoke(_phase);
        }

        public void TriggerAct3Complete()
        {
            if (_phase == FloorPhase.Dead || _phase == FloorPhase.Escaped) return;
            _phase = FloorPhase.Escaped;
            fogSystem?.StopFogAndClearVolume();
            LockPlayerForEndScreen();
            OnPhaseChanged?.Invoke(_phase);
        }

        /// <summary>
        /// Seamless on-foot transition (e.g. Floor 13 ascending Exit Stairs door -> Floor 14 Act 4 Reveal).
        /// Loads the next floor in sequence at its spawn point without going through the elevator.
        /// </summary>
        public void ProceedToNextFloorOnFoot()
        {
            if (_phase == FloorPhase.Dead || _phase == FloorPhase.Escaped) return;
            if (!HasNextFloor)
            {
                TriggerAct3Complete();
                return;
            }
            LoadFloor(_currentFloorIndex + 1, spawnInsideElevator: false);
            NotifyFloorDoorsOpened();
        }

        public void TriggerPlayerDeath()
        {
            if (_phase == FloorPhase.Dead || _phase == FloorPhase.Escaped) return;
            _phase = FloorPhase.Dead;
            watcherDirector?.NotifyPlayerDiedOrReloading();
            narrator?.Trigger(NarratorTrigger.PlayerDeath);
            LockPlayerForEndScreen();
            OnPhaseChanged?.Invoke(_phase);
        }

        private void LockPlayerForEndScreen()
        {
            player?.SetInputEnabled(false);
            interactor?.SetInteractionEnabled(false);
            flashlight?.SetInputEnabled(false);
            PlayerController.LockCursor(false);
        }

        public void RetryCurrentFloor()
        {
            LoadFloor(_currentFloorIndex, spawnInsideElevator: true);
            NotifyFloorDoorsOpened();
        }

        public void JumpToFloorPreview(int index, bool keepCursorUnlocked = false)
        {
            if (floorSequence == null || index < 0 || index >= floorSequence.Count)
                return;

            Act4EntranceCutscene.Instance?.CancelAndRestore();
            Act4to5TransitionCutscene.Instance?.CancelAndRestore();

            if (_isInMainMenu || _isMenuTransitioning)
            {
                if (_menuTransitionRoutine != null) { StopCoroutine(_menuTransitionRoutine); _menuTransitionRoutine = null; }
                _isMenuTransitioning = false;
                _isInMainMenu = false;
                player?.ReleaseCutsceneCamera(new Vector3(-15.2f, 0.05f, -6.0f), 90f, 0f, player.DefaultFov);
                OnMainMenuStateChanged?.Invoke(false);
            }

            var def = floorSequence[index];
            bool insideElev = def != null && !def.isSafeLobby && !def.overrideSpawnPoint;
            LoadFloor(index, spawnInsideElevator: insideElev);
            NotifyFloorDoorsOpened();

            if (keepCursorUnlocked)
            {
                player?.SetInputEnabled(false);
                interactor?.SetInteractionEnabled(false);
                PlayerController.LockCursor(false);
            }
        }

        public void TriggerAllSwitchesForPreview()
        {
            if (_phase != FloorPhase.Patrol || _switches == null) return;
            for (int i = 0; i < _switches.Count; i++)
            {
                var sw = _switches[i];
                if (sw != null && sw.CanInteract())
                    sw.Interact(null);
            }
        }

        public void RestartFullRun()
        {
            Act4EntranceCutscene.Instance?.CancelAndRestore();
            Act4to5TransitionCutscene.Instance?.CancelAndRestore();
            WatcherIntroRoom.ResetIntroSaveFlag();
            watcherDirector?.ClearAndStop();
            PlayerController.LockCursor(true);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}

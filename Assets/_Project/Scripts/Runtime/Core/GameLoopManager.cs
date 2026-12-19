using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace AllOfTheLights
{
    public enum FloorPhase
    {
        Patrol,
        Escape,
        Escaped,
        Dead
    }

    /// <summary>
    /// Orchestrates the single-floor core loop:
    /// Patrol (switch off all zones) -> Last Switch Turn (fog release + EXIT signs + elevator highlight)
    /// -> Rush Back -> Elevator Escape or Fog Death -> Instant Restart.
    /// </summary>
    public class GameLoopManager : MonoBehaviour
    {
        public static GameLoopManager Instance { get; private set; }

        [Header("Floor Preset (Swap in 1 click to test speeds)")]
        [SerializeField] private FloorConfigSO floorConfig;

        [Header("Scene References")]
        [SerializeField] private PlayerController player;
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private FlashlightController flashlight;
        [SerializeField] private FogFloodFillSystem fogSystem;
        [SerializeField] private ElevatorController elevator;
        [SerializeField] private List<LightSwitch> switches = new List<LightSwitch>();
        [SerializeField] private List<ExitSignController> exitSigns = new List<ExitSignController>();
        [SerializeField] private List<Light> moonlightLights = new List<Light>();

        private FloorPhase _phase = FloorPhase.Patrol;
        private int _switchedOffCount;
        private float _elapsedTime;
        private float _escapeStartTime;
        private Color _targetSkyAmbient;
        private Color _targetEquatorAmbient;
        private Color _targetGroundAmbient;

        public FloorConfigSO Config => floorConfig;
        public FloorPhase CurrentPhase => _phase;
        public int TotalSwitches => switches.Count;
        public int SwitchedOffCount => _switchedOffCount;
        public int RemainingSwitches => Mathf.Max(0, switches.Count - _switchedOffCount);
        public float ElapsedTime => _elapsedTime;
        public float EscapeDuration => _phase == FloorPhase.Escaped || _phase == FloorPhase.Dead
            ? Mathf.Max(0f, _elapsedTime - _escapeStartTime)
            : (_phase == FloorPhase.Escape ? Mathf.Max(0f, _elapsedTime - _escapeStartTime) : 0f);
        public FogFloodFillSystem FogSystem => fogSystem;
        public FlashlightController Flashlight => flashlight;
        public PlayerInteractor Interactor => interactor;

        public event Action<int, int> OnSwitchFlipped;
        public event Action OnLastSwitchTriggered;
        public event Action<float, bool> OnPlayerDrainChanged;
        public event Action<FloorPhase> OnPhaseChanged;

        public void Configure(
            FloorConfigSO config,
            PlayerController pc,
            PlayerInteractor pi,
            FlashlightController fc,
            FogFloodFillSystem fog,
            ElevatorController elev,
            List<LightSwitch> switchList,
            List<ExitSignController> exitSignList,
            List<Light> moonLights)
        {
            floorConfig = config;
            player = pc;
            interactor = pi;
            flashlight = fc;
            fogSystem = fog;
            elevator = elev;
            switches = switchList ?? new List<LightSwitch>();
            exitSigns = exitSignList ?? new List<ExitSignController>();
            moonlightLights = moonLights ?? new List<Light>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            AutoDiscoverMissingReferences();
            ApplyFloorConfig();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        private void AutoDiscoverMissingReferences()
        {
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            if (interactor == null) interactor = FindFirstObjectByType<PlayerInteractor>();
            if (flashlight == null) flashlight = FindFirstObjectByType<FlashlightController>();
            if (fogSystem == null) fogSystem = FindFirstObjectByType<FogFloodFillSystem>();
            if (elevator == null) elevator = FindFirstObjectByType<ElevatorController>();
            if (switches.Count == 0) switches.AddRange(FindObjectsByType<LightSwitch>(FindObjectsSortMode.None));
            if (exitSigns.Count == 0) exitSigns.AddRange(FindObjectsByType<ExitSignController>(FindObjectsSortMode.None));
        }

        private void ApplyFloorConfig()
        {
            if (floorConfig == null) return;

            player?.SetConfig(floorConfig);
            flashlight?.SetConfig(floorConfig);
            fogSystem?.SetConfig(floorConfig);
            elevator?.SetConfig(floorConfig);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            _targetSkyAmbient = floorConfig.ambientLitSky;
            _targetEquatorAmbient = floorConfig.ambientLitEquator;
            _targetGroundAmbient = floorConfig.ambientLitGround;
            RenderSettings.ambientSkyColor = _targetSkyAmbient;
            RenderSettings.ambientEquatorColor = _targetEquatorAmbient;
            RenderSettings.ambientGroundColor = _targetGroundAmbient;

            for (int i = 0; i < moonlightLights.Count; i++)
            {
                if (moonlightLights[i] != null)
                    moonlightLights[i].intensity = floorConfig.moonlightIntensity;
            }
        }

        private void Update()
        {
            if (_phase == FloorPhase.Patrol || _phase == FloorPhase.Escape)
            {
                _elapsedTime += Time.deltaTime;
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

            bool finished = _phase == FloorPhase.Dead || _phase == FloorPhase.Escaped;
            bool quickRestart = kb.rKey.wasPressedThisFrame && (finished || kb.leftShiftKey.isPressed);
            if (quickRestart)
            {
                RestartFloor();
            }
        }

        public void NotifySwitchTurnedOff(LightSwitch lightSwitch)
        {
            if (_phase != FloorPhase.Patrol) return;

            _switchedOffCount++;
            UpdateTargetAmbient();
            OnSwitchFlipped?.Invoke(_switchedOffCount, TotalSwitches);

            if (_switchedOffCount >= TotalSwitches)
            {
                TriggerLastSwitchTurn();
            }
        }

        private void UpdateTargetAmbient()
        {
            if (floorConfig == null || TotalSwitches <= 0) return;
            float progress = Mathf.Clamp01(_switchedOffCount / (float)TotalSwitches);
            _targetSkyAmbient = Color.Lerp(floorConfig.ambientLitSky, floorConfig.ambientDarkSky, progress);
            _targetEquatorAmbient = Color.Lerp(floorConfig.ambientLitEquator, floorConfig.ambientDarkEquator, progress);
            _targetGroundAmbient = Color.Lerp(floorConfig.ambientLitGround, floorConfig.ambientDarkGround, progress);
        }

        private void TriggerLastSwitchTurn()
        {
            _phase = FloorPhase.Escape;
            _escapeStartTime = _elapsedTime;

            for (int i = 0; i < exitSigns.Count; i++)
            {
                if (exitSigns[i] != null)
                    exitSigns[i].SetEscapeActive(true);
            }

            elevator?.UnlockEscape();
            fogSystem?.ActivateFog();

            OnLastSwitchTriggered?.Invoke();
            OnPhaseChanged?.Invoke(_phase);
        }

        public void NotifyPlayerDrainChanged(float normalizedHealth, bool inFog)
        {
            OnPlayerDrainChanged?.Invoke(normalizedHealth, inFog);
        }

        public void TriggerFloorEscaped()
        {
            if (_phase == FloorPhase.Dead || _phase == FloorPhase.Escaped) return;
            _phase = FloorPhase.Escaped;
            LockPlayerForEndScreen();
            OnPhaseChanged?.Invoke(_phase);
        }

        public void TriggerPlayerDeath()
        {
            if (_phase == FloorPhase.Dead || _phase == FloorPhase.Escaped) return;
            _phase = FloorPhase.Dead;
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

        public void RestartFloor()
        {
            PlayerController.LockCursor(true);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}

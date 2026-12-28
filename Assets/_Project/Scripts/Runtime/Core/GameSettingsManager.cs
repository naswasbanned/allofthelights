using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AllOfTheLights
{
    public enum GraphicsQualityTier
    {
        Low = 0,          // Matte finish, lightweight shadows/textures
        Recommended = 1   // Real-time enhanced PBR, reflections, SSAO
    }

    public enum ControlAction
    {
        Move,
        Interact,
        Flashlight,
        Sprint,
        Crouch,
        Pause
    }

    /// <summary>
    /// Central persistent settings manager for All of the Lights.
    /// Shared seamlessly between Title Screen Options and In-Game Escape Pause Menu.
    /// </summary>
    public class GameSettingsManager : MonoBehaviour
    {
        public static GameSettingsManager Instance { get; private set; }
        public static bool IsGamePaused { get; set; }
        public static float SfxVolumeScale => Instance != null ? Instance.SfxVolume : 1f;
        public static float AmbienceVolumeScale => Instance != null ? Instance.AmbienceVolume : 1f;
        public static bool CrouchToggleEnabled => Instance != null && Instance.CrouchToggle;
        public static bool SprintToggleEnabled => Instance != null && Instance.SprintToggle;
        public static bool IsUsingGamepad { get; private set; }

        public static event Action<GraphicsQualityTier> OnGraphicsTierChanged;
        public static event Action OnSettingsApplied;
        public static event Action OnBindingsChanged;
        public static event Action<bool> OnInputDeviceChanged;

        // Keys
        private const string K_Quality     = "AOTL_Gfx_Quality";
        private const string K_DisplayMode = "AOTL_Gfx_DisplayMode";
        private const string K_ResW        = "AOTL_Gfx_ResW";
        private const string K_ResH        = "AOTL_Gfx_ResH";
        private const string K_VSync       = "AOTL_Gfx_VSync";
        private const string K_FpsLimit    = "AOTL_Gfx_FpsLimit";
        private const string K_Brightness  = "AOTL_Gfx_Brightness";
        private const string K_GraphicsApi = "AOTL_Gfx_Api";
        private const string K_MasterVol   = "AOTL_Aud_Master";
        private const string K_SfxVol      = "AOTL_Aud_Sfx";
        private const string K_AmbVol      = "AOTL_Aud_Ambience";
        private const string K_Sens        = "AOTL_Ctl_Sensitivity";
        private const string K_InvertY     = "AOTL_Ctl_InvertY";
        private const string K_CrouchTgl   = "AOTL_Ctl_CrouchToggle";
        private const string K_SprintTgl   = "AOTL_Ctl_SprintToggle";
        private const string K_BindInteract   = "AOTL_Bind_Interact";
        private const string K_BindFlashlight = "AOTL_Bind_Flashlight";
        private const string K_BindSprint     = "AOTL_Bind_Sprint";
        private const string K_BindCrouch     = "AOTL_Bind_Crouch";
        private const string K_ReduceFlash = "AOTL_Acc_ReduceFlash";
        private const string K_Fov         = "AOTL_Acc_Fov";
        private const string K_HeadBob     = "AOTL_Acc_HeadBob";

        private const string DefaultBindInteract   = "<Keyboard>/e";
        private const string DefaultBindFlashlight = "<Keyboard>/f";
        private const string DefaultBindSprint     = "<Keyboard>/leftShift";
        private const string DefaultBindCrouch     = "<Keyboard>/leftCtrl";
        private const string RelaunchGuardArg      = "-aotl-api-relaunch";

        public static readonly int[] FpsOptions = { 30, 60, 120, 144, -1 };

        // Current Settings State
        public GraphicsQualityTier QualityTier { get; private set; } = GraphicsQualityTier.Recommended;
        public int DisplayModeIndex { get; private set; } = 0; // 0=Borderless, 1=Fullscreen, 2=Windowed
        public int ResolutionIndex { get; private set; } = 0;
        public bool VSyncEnabled { get; private set; } = true;
        public int FpsLimitIndex { get; private set; } = 4; // Unlimited default (index 4)
        public float Brightness { get; private set; } = 0f; // -0.5 .. +0.5 EV
        public int GraphicsApiIndex { get; private set; } = 0; // 0 = DirectX 11 (Default), 1 = DirectX 12

        public bool IsGraphicsApiRestartPending
        {
            get
            {
                int activeIdx = SystemInfo.graphicsDeviceType == GraphicsDeviceType.Direct3D12 ? 1 : 0;
                return GraphicsApiIndex != activeIdx;
            }
        }

        public float MasterVolume { get; private set; } = 1f;
        public float SfxVolume { get; private set; } = 1f;
        public float AmbienceVolume { get; private set; } = 1f;

        public float MouseSensitivity { get; private set; } = 1f;
        public bool InvertYAxis { get; private set; } = false;
        public bool CrouchToggle { get; private set; } = false;
        public bool SprintToggle { get; private set; } = false;

        public string InteractBindingPath { get; private set; } = DefaultBindInteract;
        public string FlashlightBindingPath { get; private set; } = DefaultBindFlashlight;
        public string SprintBindingPath { get; private set; } = DefaultBindSprint;
        public string CrouchBindingPath { get; private set; } = DefaultBindCrouch;

        public bool ReduceFlash { get; private set; } = false;
        public float FieldOfView { get; private set; } = 62f;
        public bool HeadBobEnabled { get; private set; } = true;

        public IReadOnlyList<Resolution> AvailableResolutions => _resolutions;

        private readonly List<Resolution> _resolutions = new List<Resolution>();
        private Volume _brightnessVolume;
        private ColorAdjustments _brightnessColorAdj;

        public static GameSettingsManager EnsureInstance()
        {
            if (Instance != null) return Instance;
            var existing = FindFirstObjectByType<GameSettingsManager>();
            if (existing != null) { Instance = existing; return existing; }

            var go = new GameObject("GameSettingsManager");
            if (Application.isPlaying) DontDestroyOnLoad(go);
            Instance = go.AddComponent<GameSettingsManager>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            if (Application.isPlaying) DontDestroyOnLoad(gameObject);

            BuildResolutionList();
            SetupBrightnessVolume();
            LoadFromPrefs();
            if (EnsurePreferredGraphicsApiOnBoot())
                return;
            ApplyAll(applyDisplay: false);
        }

        private void Update()
        {
            PollActiveInputDevice();
        }

        private static void PollActiveInputDevice()
        {
            bool switchToPad = false;
            var pad = Gamepad.current;
            if (pad != null)
            {
                if (pad.leftStick.ReadValue().sqrMagnitude > 0.08f ||
                    pad.rightStick.ReadValue().sqrMagnitude > 0.08f ||
                    pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame ||
                    pad.buttonWest.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame ||
                    pad.leftShoulder.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame ||
                    pad.leftTrigger.ReadValue() > 0.35f || pad.rightTrigger.ReadValue() > 0.35f ||
                    pad.startButton.wasPressedThisFrame || pad.dpad.ReadValue().sqrMagnitude > 0.1f)
                {
                    switchToPad = true;
                }
            }

            bool switchToKb = false;
            var kb = Keyboard.current;
            if (kb != null && kb.anyKey.wasPressedThisFrame)
                switchToKb = true;
            var mouse = Mouse.current;
            if (!switchToKb && mouse != null)
            {
                if (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame ||
                    mouse.delta.ReadValue().sqrMagnitude > 9f)
                {
                    switchToKb = true;
                }
            }

            if (switchToPad && !IsUsingGamepad)
            {
                IsUsingGamepad = true;
                OnInputDeviceChanged?.Invoke(true);
            }
            else if (switchToKb && IsUsingGamepad)
            {
                IsUsingGamepad = false;
                OnInputDeviceChanged?.Invoke(false);
            }
        }

        private bool EnsurePreferredGraphicsApiOnBoot()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            int activeIdx = SystemInfo.graphicsDeviceType == GraphicsDeviceType.Direct3D12 ? 1 : 0;
            if (GraphicsApiIndex == activeIdx) return false;

            bool hasForceFlag = false;
            bool hasGuard = false;
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 1; i < args.Length; i++)
            {
                string a = args[i] ?? string.Empty;
                if (a.Equals("-force-d3d11", StringComparison.OrdinalIgnoreCase) ||
                    a.Equals("-force-d3d12", StringComparison.OrdinalIgnoreCase))
                    hasForceFlag = true;
                else if (a.Equals(RelaunchGuardArg, StringComparison.OrdinalIgnoreCase))
                    hasGuard = true;
            }

            // If we already relaunched once and Unity still fell back (e.g., GPU lacks D3D12), sync cleanly without looping.
            if (hasGuard || hasForceFlag)
            {
                if (hasGuard)
                {
                    Debug.LogWarning($"[GameSettings] Preferred Graphics API ({GetGraphicsApiLabel(GraphicsApiIndex)}) was unavailable; staying on {GetGraphicsApiLabel(activeIdx)}.");
                    GraphicsApiIndex = activeIdx;
                    SaveToPrefs();
                }
                return false;
            }

            if (RelaunchWithApi(GraphicsApiIndex))
                return true;
#endif
            return false;
        }

        private void BuildResolutionList()
        {
            _resolutions.Clear();
            var seen = new HashSet<long>();
            foreach (var r in Screen.resolutions)
            {
                if (r.width < 1024 || r.height < 600) continue;
                long key = ((long)r.width << 32) | (uint)r.height;
                if (seen.Add(key))
                    _resolutions.Add(r);
            }
            if (_resolutions.Count == 0)
            {
                _resolutions.Add(new Resolution { width = 1280, height = 720 });
                _resolutions.Add(new Resolution { width = 1920, height = 1080 });
            }
        }

        private void SetupBrightnessVolume()
        {
            var volGo = new GameObject("SettingsBrightnessVolume");
            volGo.transform.SetParent(transform, false);
            _brightnessVolume = volGo.AddComponent<Volume>();
            _brightnessVolume.isGlobal = true;
            _brightnessVolume.priority = 50f;
            _brightnessVolume.weight = 0f;
            var prof = ScriptableObject.CreateInstance<VolumeProfile>();
            _brightnessColorAdj = prof.Add<ColorAdjustments>(true);
            _brightnessColorAdj.postExposure.Override(0f);
            _brightnessVolume.sharedProfile = prof;
        }

        public void LoadFromPrefs()
        {
            QualityTier      = (GraphicsQualityTier)Mathf.Clamp(PlayerPrefs.GetInt(K_Quality, (int)GraphicsQualityTier.Recommended), 0, 1);
            DisplayModeIndex = Mathf.Clamp(PlayerPrefs.GetInt(K_DisplayMode, 0), 0, 2);
            VSyncEnabled     = PlayerPrefs.GetInt(K_VSync, 1) != 0;
            FpsLimitIndex    = Mathf.Clamp(PlayerPrefs.GetInt(K_FpsLimit, 4), 0, FpsOptions.Length - 1);
            Brightness       = Mathf.Clamp(PlayerPrefs.GetFloat(K_Brightness, 0f), -0.5f, 0.5f);
            int defaultApi   = SystemInfo.graphicsDeviceType == GraphicsDeviceType.Direct3D12 ? 1 : 0;
            GraphicsApiIndex = Mathf.Clamp(PlayerPrefs.GetInt(K_GraphicsApi, defaultApi), 0, 1);

            MasterVolume     = Mathf.Clamp01(PlayerPrefs.GetFloat(K_MasterVol, 1f));
            SfxVolume        = Mathf.Clamp01(PlayerPrefs.GetFloat(K_SfxVol, 1f));
            AmbienceVolume   = Mathf.Clamp01(PlayerPrefs.GetFloat(K_AmbVol, 1f));

            MouseSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(K_Sens, 1f), 0.4f, 2.0f);
            InvertYAxis      = PlayerPrefs.GetInt(K_InvertY, 0) != 0;
            CrouchToggle     = PlayerPrefs.GetInt(K_CrouchTgl, 0) != 0;
            SprintToggle     = PlayerPrefs.GetInt(K_SprintTgl, 0) != 0;

            InteractBindingPath   = SanitizeBindingPath(PlayerPrefs.GetString(K_BindInteract, DefaultBindInteract), DefaultBindInteract);
            FlashlightBindingPath = SanitizeBindingPath(PlayerPrefs.GetString(K_BindFlashlight, DefaultBindFlashlight), DefaultBindFlashlight);
            SprintBindingPath     = SanitizeBindingPath(PlayerPrefs.GetString(K_BindSprint, DefaultBindSprint), DefaultBindSprint);
            CrouchBindingPath     = SanitizeBindingPath(PlayerPrefs.GetString(K_BindCrouch, DefaultBindCrouch), DefaultBindCrouch);

            ReduceFlash      = PlayerPrefs.GetInt(K_ReduceFlash, 0) != 0;
            FieldOfView      = Mathf.Clamp(PlayerPrefs.GetFloat(K_Fov, 62f), 55f, 80f);
            HeadBobEnabled   = PlayerPrefs.GetInt(K_HeadBob, 1) != 0;

            int savedW = PlayerPrefs.GetInt(K_ResW, Screen.currentResolution.width);
            int savedH = PlayerPrefs.GetInt(K_ResH, Screen.currentResolution.height);
            ResolutionIndex = _resolutions.Count - 1;
            for (int i = 0; i < _resolutions.Count; i++)
            {
                if (_resolutions[i].width == savedW && _resolutions[i].height == savedH)
                {
                    ResolutionIndex = i;
                    break;
                }
            }
        }

        public void SaveToPrefs()
        {
            PlayerPrefs.SetInt(K_Quality, (int)QualityTier);
            PlayerPrefs.SetInt(K_DisplayMode, DisplayModeIndex);
            if (ResolutionIndex >= 0 && ResolutionIndex < _resolutions.Count)
            {
                PlayerPrefs.SetInt(K_ResW, _resolutions[ResolutionIndex].width);
                PlayerPrefs.SetInt(K_ResH, _resolutions[ResolutionIndex].height);
            }
            PlayerPrefs.SetInt(K_VSync, VSyncEnabled ? 1 : 0);
            PlayerPrefs.SetInt(K_FpsLimit, FpsLimitIndex);
            PlayerPrefs.SetFloat(K_Brightness, Brightness);
            PlayerPrefs.SetInt(K_GraphicsApi, GraphicsApiIndex);

            PlayerPrefs.SetFloat(K_MasterVol, MasterVolume);
            PlayerPrefs.SetFloat(K_SfxVol, SfxVolume);
            PlayerPrefs.SetFloat(K_AmbVol, AmbienceVolume);

            PlayerPrefs.SetFloat(K_Sens, MouseSensitivity);
            PlayerPrefs.SetInt(K_InvertY, InvertYAxis ? 1 : 0);
            PlayerPrefs.SetInt(K_CrouchTgl, CrouchToggle ? 1 : 0);
            PlayerPrefs.SetInt(K_SprintTgl, SprintToggle ? 1 : 0);
            PlayerPrefs.SetString(K_BindInteract, InteractBindingPath);
            PlayerPrefs.SetString(K_BindFlashlight, FlashlightBindingPath);
            PlayerPrefs.SetString(K_BindSprint, SprintBindingPath);
            PlayerPrefs.SetString(K_BindCrouch, CrouchBindingPath);

            PlayerPrefs.SetInt(K_ReduceFlash, ReduceFlash ? 1 : 0);
            PlayerPrefs.SetFloat(K_Fov, FieldOfView);
            PlayerPrefs.SetInt(K_HeadBob, HeadBobEnabled ? 1 : 0);
            PlayerPrefs.Save();
        }

        public void ResetToDefaults()
        {
            QualityTier      = GraphicsQualityTier.Recommended;
            DisplayModeIndex = 0;
            ResolutionIndex  = Mathf.Max(0, _resolutions.Count - 1);
            VSyncEnabled     = true;
            FpsLimitIndex    = 4; // Unlimited
            Brightness       = 0f;
            GraphicsApiIndex = 0; // DirectX 11 (Recommended)

            MasterVolume     = 1f;
            SfxVolume        = 1f;
            AmbienceVolume   = 1f;

            MouseSensitivity = 1f;
            InvertYAxis      = false;
            CrouchToggle     = false;
            SprintToggle     = false;
            InteractBindingPath   = DefaultBindInteract;
            FlashlightBindingPath = DefaultBindFlashlight;
            SprintBindingPath     = DefaultBindSprint;
            CrouchBindingPath     = DefaultBindCrouch;

            ReduceFlash      = false;
            FieldOfView      = 62f;
            HeadBobEnabled   = true;

            ApplyAll(applyDisplay: false);
            SaveToPrefs();
            OnBindingsChanged?.Invoke();
        }

        // --- Setters ---
        public void SetQualityTier(GraphicsQualityTier tier)
        {
            QualityTier = (GraphicsQualityTier)Mathf.Clamp((int)tier, 0, 1);
            ApplyGraphicsTier();
            SaveToPrefs();
            OnGraphicsTierChanged?.Invoke(QualityTier);
            SyncBrightnessVolume();
            OnSettingsApplied?.Invoke();
        }

        public void SetDisplayMode(int modeIdx)
        {
            DisplayModeIndex = Mathf.Clamp(modeIdx, 0, 2);
            ApplyDisplay();
            SaveToPrefs();
            OnSettingsApplied?.Invoke();
        }

        public void SetResolution(int resIdx)
        {
            if (_resolutions.Count == 0) return;
            ResolutionIndex = ((resIdx % _resolutions.Count) + _resolutions.Count) % _resolutions.Count;
            ApplyDisplay();
            SaveToPrefs();
            OnSettingsApplied?.Invoke();
        }

        public void SetVSync(bool enabled)
        {
            VSyncEnabled = enabled;
            QualitySettings.vSyncCount = enabled ? 1 : 0;
            SaveToPrefs();
            OnSettingsApplied?.Invoke();
        }

        public void SetFpsLimit(int idx)
        {
            FpsLimitIndex = ((idx % FpsOptions.Length) + FpsOptions.Length) % FpsOptions.Length;
            Application.targetFrameRate = FpsOptions[FpsLimitIndex];
            SaveToPrefs();
            OnSettingsApplied?.Invoke();
        }

        public void SetBrightness(float ev)
        {
            Brightness = Mathf.Clamp(ev, -0.5f, 0.5f);
            SyncBrightnessVolume();
            SaveToPrefs();
            OnSettingsApplied?.Invoke();
        }

        public void SetGraphicsApi(int apiIndex)
        {
            GraphicsApiIndex = Mathf.Clamp(apiIndex, 0, 1);
            SaveToPrefs();
            OnSettingsApplied?.Invoke();
        }

        public void RestartWithPreferredGraphicsApi()
        {
            GameLoopManager.Instance?.SaveCheckpointForCurrentFloor();
            SaveToPrefs();

            string apiFlag = GraphicsApiIndex == 1 ? "-force-d3d12" : "-force-d3d11";
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            RelaunchWithApi(GraphicsApiIndex);
#else
            Debug.Log($"[GameSettings] Preferred Graphics API saved ({GetGraphicsApiLabel(GraphicsApiIndex)}, flag={apiFlag}). Auto-restart applies in standalone Windows builds.");
#endif
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        private static bool RelaunchWithApi(int apiIndex)
        {
            string apiFlag = apiIndex == 1 ? "-force-d3d12" : "-force-d3d11";
            try
            {
                string exePath = System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName;
                if (!string.IsNullOrEmpty(exePath) && System.IO.File.Exists(exePath))
                {
                    var psi = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = exePath,
                        Arguments = $"{apiFlag} {RelaunchGuardArg}",
                        WorkingDirectory = System.IO.Path.GetDirectoryName(exePath) ?? string.Empty,
                        UseShellExecute = true
                    };
                    System.Diagnostics.Process.Start(psi);
                    Application.Quit();
                    return true;
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[GameSettings] Failed to relaunch with {apiFlag}: {ex.Message}");
            }
            return false;
        }
#endif

        public void SetMasterVolume(float v)
        {
            MasterVolume = Mathf.Clamp01(v);
            AudioListener.volume = MasterVolume;
            SaveToPrefs();
            OnSettingsApplied?.Invoke();
        }

        public void SetSfxVolume(float v)
        {
            SfxVolume = Mathf.Clamp01(v);
            SaveToPrefs();
            OnSettingsApplied?.Invoke();
        }

        public void SetAmbienceVolume(float v)
        {
            AmbienceVolume = Mathf.Clamp01(v);
            ApplyAmbienceVolume();
            SaveToPrefs();
            OnSettingsApplied?.Invoke();
        }

        public void SetMouseSensitivity(float v)
        {
            MouseSensitivity = Mathf.Clamp(v, 0.4f, 2.0f);
            PlayerController.MouseSensitivityScale = MouseSensitivity;
            SaveToPrefs();
            OnSettingsApplied?.Invoke();
        }

        public void SetInvertY(bool inv)
        {
            InvertYAxis = inv;
            PlayerController.InvertYAxis = InvertYAxis;
            SaveToPrefs();
            OnSettingsApplied?.Invoke();
        }

        public void SetCrouchToggle(bool toggle)
        {
            CrouchToggle = toggle;
            SaveToPrefs();
            OnSettingsApplied?.Invoke();
        }

        public void SetSprintToggle(bool toggle)
        {
            SprintToggle = toggle;
            SaveToPrefs();
            OnSettingsApplied?.Invoke();
        }

        public string GetBindingPath(ControlAction action) => action switch
        {
            ControlAction.Interact   => InteractBindingPath,
            ControlAction.Flashlight => FlashlightBindingPath,
            ControlAction.Sprint     => SprintBindingPath,
            ControlAction.Crouch     => CrouchBindingPath,
            _                        => string.Empty
        };

        public static bool IsKeyAllowedForRebind(Key key)
        {
            if (key == Key.None || key == Key.Escape || key == Key.PrintScreen || key == Key.Pause ||
                key == Key.LeftMeta || key == Key.RightMeta || key == Key.ContextMenu ||
                key == Key.CapsLock || key == Key.NumLock || key == Key.ScrollLock)
                return false;
            if (key >= Key.F1 && key <= Key.F12)
                return false;
            // Reserve WASD for movement so the player cannot accidentally lock movement keys
            if (key == Key.W || key == Key.A || key == Key.S || key == Key.D)
                return false;
            return true;
        }

        public bool TrySetBindingKey(ControlAction action, Key key)
        {
            if (!IsKeyAllowedForRebind(key)) return false;
            var kb = Keyboard.current;
            if (kb == null) return false;
            var ctrl = kb[key];
            if (ctrl == null || string.IsNullOrEmpty(ctrl.name)) return false;

            string newPath = "<Keyboard>/" + ctrl.name;
            string oldPath = GetBindingPath(action);
            if (string.Equals(newPath, oldPath, StringComparison.OrdinalIgnoreCase))
                return true;

            // Swap cleanly if another rebindable action already owns this key
            if (action != ControlAction.Interact && string.Equals(InteractBindingPath, newPath, StringComparison.OrdinalIgnoreCase))
                InteractBindingPath = oldPath;
            else if (action != ControlAction.Flashlight && string.Equals(FlashlightBindingPath, newPath, StringComparison.OrdinalIgnoreCase))
                FlashlightBindingPath = oldPath;
            else if (action != ControlAction.Sprint && string.Equals(SprintBindingPath, newPath, StringComparison.OrdinalIgnoreCase))
                SprintBindingPath = oldPath;
            else if (action != ControlAction.Crouch && string.Equals(CrouchBindingPath, newPath, StringComparison.OrdinalIgnoreCase))
                CrouchBindingPath = oldPath;

            switch (action)
            {
                case ControlAction.Interact:   InteractBindingPath = newPath; break;
                case ControlAction.Flashlight: FlashlightBindingPath = newPath; break;
                case ControlAction.Sprint:     SprintBindingPath = newPath; break;
                case ControlAction.Crouch:     CrouchBindingPath = newPath; break;
                default: return false;
            }

            SaveToPrefs();
            OnBindingsChanged?.Invoke();
            OnSettingsApplied?.Invoke();
            return true;
        }

        private static string SanitizeBindingPath(string raw, string fallback)
        {
            if (string.IsNullOrWhiteSpace(raw) || !raw.StartsWith("<Keyboard>/", StringComparison.Ordinal))
                return fallback;
            return raw;
        }

        public static string FormatKeyLabelFromPath(string bindingPath)
        {
            if (string.IsNullOrEmpty(bindingPath)) return "?";
            const string prefix = "<Keyboard>/";
            string k = bindingPath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                ? bindingPath.Substring(prefix.Length)
                : bindingPath;
            string low = k.ToLowerInvariant();
            return low switch
            {
                "leftshift"  => "Shift",
                "rightshift" => "R-Shift",
                "leftctrl"   => "Ctrl",
                "rightctrl"  => "R-Ctrl",
                "leftalt"    => "Alt",
                "rightalt"   => "R-Alt",
                "space"      => "Space",
                "tab"        => "Tab",
                "enter"      => "Enter",
                "backspace"  => "Bksp",
                "uparrow"    => "Up",
                "downarrow"  => "Down",
                "leftarrow"  => "Left",
                "rightarrow" => "Right",
                _ when low.StartsWith("digit") && low.Length == 6 => low.Substring(5),
                _ when low.StartsWith("numpad") => "Num" + k.Substring(6),
                _ => k.Length == 1 ? k.ToUpperInvariant() : char.ToUpperInvariant(k[0]) + k.Substring(1)
            };
        }

        public static string GetActionPromptLabel(ControlAction action)
        {
            if (IsUsingGamepad)
            {
                return action switch
                {
                    ControlAction.Move       => "LS",
                    ControlAction.Interact   => "A",
                    ControlAction.Flashlight => "RB",
                    ControlAction.Sprint     => "LT",
                    ControlAction.Crouch     => "B",
                    ControlAction.Pause      => "Menu",
                    _                        => "A"
                };
            }

            var gm = Instance;
            return action switch
            {
                ControlAction.Move       => "WASD",
                ControlAction.Pause      => "Esc",
                ControlAction.Interact   => FormatKeyLabelFromPath(gm != null ? gm.InteractBindingPath : DefaultBindInteract),
                ControlAction.Flashlight => FormatKeyLabelFromPath(gm != null ? gm.FlashlightBindingPath : DefaultBindFlashlight),
                ControlAction.Sprint     => FormatKeyLabelFromPath(gm != null ? gm.SprintBindingPath : DefaultBindSprint),
                ControlAction.Crouch     => FormatKeyLabelFromPath(gm != null ? gm.CrouchBindingPath : DefaultBindCrouch),
                _                        => "E"
            };
        }

        public void SetReduceFlash(bool reduce)
        {
            ReduceFlash = reduce;
            ApplyReduceFlash();
            SaveToPrefs();
            OnSettingsApplied?.Invoke();
        }

        public void SetFieldOfView(float fov)
        {
            FieldOfView = Mathf.Clamp(fov, 55f, 80f);
            ApplyFov();
            SaveToPrefs();
            OnSettingsApplied?.Invoke();
        }

        public void SetHeadBob(bool enabled)
        {
            HeadBobEnabled = enabled;
            PlayerController.HeadBobEnabled = HeadBobEnabled;
            SaveToPrefs();
            OnSettingsApplied?.Invoke();
        }

        public void RefreshFloorBindings()
        {
            SyncBrightnessVolume();
            ApplyAmbienceVolume();
            ApplyFov();
            ApplyReduceFlash();
            OnSettingsApplied?.Invoke();
        }

        public void ApplyAll(bool applyDisplay)
        {
            ApplyGraphicsTier();
            if (applyDisplay) ApplyDisplay();

            QualitySettings.vSyncCount = VSyncEnabled ? 1 : 0;
            Application.targetFrameRate = FpsOptions[Mathf.Clamp(FpsLimitIndex, 0, FpsOptions.Length - 1)];
            SyncBrightnessVolume();

            AudioListener.volume = MasterVolume;
            ApplyAmbienceVolume();

            PlayerController.MouseSensitivityScale = MouseSensitivity;
            PlayerController.InvertYAxis = InvertYAxis;
            PlayerController.HeadBobEnabled = HeadBobEnabled;
            ApplyFov();
            ApplyReduceFlash();

            OnSettingsApplied?.Invoke();
        }

        private void ApplyGraphicsTier()
        {
            // Switch active URP Pipeline Asset (Low = Matte/SSAO Off/2048, Recommended = 8 lights/SSAO Med/4096)
            string assetName = QualityTier == GraphicsQualityTier.Low
                ? "GraphicsTiers/PC_RPAsset_Low"
                : "GraphicsTiers/PC_RPAsset_Recommended";
            var tierRp = Resources.Load<UniversalRenderPipelineAsset>(assetName);
            if (tierRp != null)
            {
                QualitySettings.renderPipeline = tierRp;
                GraphicsSettings.defaultRenderPipeline = tierRp;
            }
            QualitySettings.realtimeReflectionProbes = (QualityTier != GraphicsQualityTier.Low);

            if (QualityTier == GraphicsQualityTier.Low)
            {
                QualitySettings.globalTextureMipmapLimit = 1;
                QualitySettings.lodBias = 0.85f;
            }
            else
            {
                QualitySettings.globalTextureMipmapLimit = 0;
                QualitySettings.lodBias = 1.0f;
            }

            var cam = Camera.main;
            if (cam != null)
            {
                var uac = cam.GetComponent<UniversalAdditionalCameraData>();
                if (uac != null)
                {
                    uac.antialiasing = QualityTier == GraphicsQualityTier.Low
                        ? AntialiasingMode.FastApproximateAntialiasing
                        : AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                    uac.antialiasingQuality = AntialiasingQuality.Medium;
                }
            }

            // Keep ViewmodelCamera on shared Renderer 0 (required for URP Forward+ camera stacking — zero cyan/uninitialized buffers!)
            foreach (var c in FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (c != null && c.name == "ViewmodelCamera")
                {
                    var vmUac = c.GetComponent<UniversalAdditionalCameraData>();
                    if (vmUac != null) vmUac.SetRenderer(0);
                }
            }

            // Also sync VolumetricHorrorFog quality preset if active
            var fog = FindFirstObjectByType<FogFloodFillSystem>();
            if (fog != null)
            {
                var m = fog.GetType().GetMethod("ApplyQualityPreset", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                if (m != null)
                {
                    var pType = m.GetParameters()[0].ParameterType;
                    if (pType.IsEnum)
                        m.Invoke(fog, new object[] { Enum.ToObject(pType, (int)QualityTier) });
                }
            }
        }

        private void ApplyDisplay()
        {
#if !UNITY_EDITOR
            if (ResolutionIndex < 0 || ResolutionIndex >= _resolutions.Count) return;
            var res = _resolutions[ResolutionIndex];
            var mode = DisplayModeIndex switch
            {
                1 => FullScreenMode.ExclusiveFullScreen,
                2 => FullScreenMode.Windowed,
                _ => FullScreenMode.FullScreenWindow
            };
            Screen.SetResolution(res.width, res.height, mode);
#endif
        }

        private void ApplyFov()
        {
            var pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) pc.SetBaseFov(FieldOfView);
        }

        private void ApplyReduceFlash()
        {
            foreach (var cs in FindObjectsByType<Act4EntranceCutscene>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                cs.ReduceFlashIntensity = ReduceFlash;
        }

        private void SyncBrightnessVolume()
        {
            if (_brightnessVolume == null || _brightnessColorAdj == null) return;

            // Strictly additive exposure offset on top of the active floor's calibrated postExposure!
            // At default 0%, disable weight completely so per-floor PostProfiles stay 100% untouched.
            if (Mathf.Abs(Brightness) < 0.001f)
            {
                _brightnessVolume.weight = 0f;
                return;
            }

            float baseFloorExposure = 0f;
            float bestPriority = float.NegativeInfinity;
            foreach (var v in FindObjectsByType<Volume>(FindObjectsSortMode.None))
            {
                if (v == null || v == _brightnessVolume || !v.enabled || !v.gameObject.activeInHierarchy) continue;
                if (!v.isGlobal || v.weight <= 0.01f || v.priority >= _brightnessVolume.priority) continue;
                if (v.sharedProfile != null && v.sharedProfile.TryGet<ColorAdjustments>(out var ca) && ca.active && ca.postExposure.overrideState)
                {
                    if (v.priority >= bestPriority)
                    {
                        bestPriority = v.priority;
                        baseFloorExposure = ca.postExposure.value;
                    }
                }
            }

            // Map -0.5 .. +0.5 slider smoothly to -1.0 EV .. +1.0 EV around the active floor baseline
            _brightnessColorAdj.postExposure.Override(baseFloorExposure + Brightness * 2.0f);
            _brightnessVolume.weight = 1f;
        }

        private void ApplyAmbienceVolume()
        {
            foreach (var amb in FindObjectsByType<Act5FluorescentAudio>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                amb.RefreshVolume();
            foreach (var hum in FindObjectsByType<AmbientHumSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                hum.RefreshVolume();
        }

        public static string GetDisplayModeLabel(int idx) => idx switch
        {
            1 => "Fullscreen",
            2 => "Windowed",
            _ => "Borderless"
        };

        public static string GetFpsLabel(int idx)
        {
            int v = FpsOptions[Mathf.Clamp(idx, 0, FpsOptions.Length - 1)];
            return v < 0 ? "Unlimited" : $"{v} FPS";
        }

        public static string GetGraphicsApiLabel(int idx) => idx == 1 ? "DirectX 12" : "DirectX 11";

        public static string GetTierDescription(GraphicsQualityTier tier) => tier switch
        {
            GraphicsQualityTier.Low => "Matte finish  ·  Lightweight shadows & highest FPS.",
            _                       => "Real-time wet PBR, reflections, SSAO & crisp shadows."
        };
    }
}

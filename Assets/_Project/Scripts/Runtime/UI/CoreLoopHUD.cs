using System.Collections;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace AllOfTheLights
{
    /// <summary>
    /// Aero Satin UI (Rusty Windows 7 × Old iPhone × PSP/PS3 XMB) implementing our approved
    /// Figma "UI Design — Aero Satin (v2)" kit:
    /// - Main Menu: left frosted Win7 card over unobstructed live 3D Elevator mascot (NO top bar / bottom dock)
    /// - Act Transition Overlay: spoiler-free translucent glass banner (ACT I / ACT II / ACT III + 1 quiet line)
    /// - Signal Lost (Lose Screen) & Shift Complete: aged Win7 System Notice dialog with Retry & Menu
    /// - Capsule Interaction Prompts: minimal 1–3 word pills with tactile silver keycaps
    /// - Interactive Act I Checklist: compact top-left Shift Guide ticking off live as player plays
    /// </summary>
    public class CoreLoopHUD : MonoBehaviour
    {
        public static CoreLoopHUD Instance { get; private set; }

        private static readonly Color WarmPlaster = Hex("#ECE8DF");
        private static readonly Color MutedPlaster = Hex("#C6C2B8");
        private static readonly Color DimPlaster = Hex("#8D9294");
        private static readonly Color InkDark = Hex("#1A2226");
        private static readonly Color AquaLight = Hex("#8BB7C2");
        private static readonly Color SageIos = Hex("#6E8A63");
        private static readonly Color PatinaBrass = Hex("#B09464");
        private static readonly Color RustBrick = Hex("#8F4337");

        private Canvas _canvas;
        private Font _fontLight;
        private Font _fontRegular;
        private Font _fontMedium;
        private Font _fontSemiBold;

        // Main Menu & Escape Pause Menu + Shared 4-Tab Options Window
        private GameObject _mainMenuRoot;
        private GameObject _newShiftConfirmDialog;
        private GameObject _restartApiConfirmDialog;
        private Text _restartApiBodyText;
        private Text _graphicsApiValText;
        private GameObject _pauseMenuRoot;
        private GameObject _optionsWindow;
        private Text _playButtonLabel;
        private Button _continueButton;
        private Text _continueBadgeText;
        private bool _isPaused;
        private int _activeOptionsTab;
        private GameObject[] _optionsTabPages;
        private Image[] _optionsTabImages;
        private Text[] _optionsTabLabels;

        // Options Controls (synced live with GameSettingsManager)
        private Image[] _qualityTierImages;
        private Text[] _qualityTierLabels;
        private Text _qualityDescText;
        private Text _displayModeValText;
        private Text _resolutionValText;
        private Text _vsyncValText;
        private Image _vsyncBtnImage;
        private Text _fpsLimitValText;
        private Slider _brightnessSlider;
        private Text _brightnessValText;

        private Slider _volumeSlider;
        private Text _volValueText;
        private Slider _sfxSlider;
        private Text _sfxValueText;
        private Slider _ambSlider;
        private Text _ambValueText;

        private Slider _sensSlider;
        private Text _sensValueText;
        private Text _invertYValText;
        private Image _invertYBtnImage;
        private Text _crouchModeValText;
        private Image _crouchModeBtnImage;
        private Text _sprintModeValText;
        private Image _sprintModeBtnImage;
        private Text _rebindHintText;
        private Text _rebindFooterText;
        private readonly System.Collections.Generic.Dictionary<ControlAction, Text> _keybindCapTexts =
            new System.Collections.Generic.Dictionary<ControlAction, Text>();
        private readonly System.Collections.Generic.Dictionary<ControlAction, Image> _keybindCapImages =
            new System.Collections.Generic.Dictionary<ControlAction, Image>();
        private ControlAction? _listeningRebindAction;
        private Text _pauseEscHintText;
        private Text _flashlightHintKeyText;
        private RectTransform _flashlightHintKeyRect;
        private string _lastRawPrompt = string.Empty;
        private bool _lastRawCanInteract;

        private Text _reduceFlashValText;
        private Image _reduceFlashBtnImage;
        private Slider _fovSlider;
        private Text _fovValText;
        private Text _headBobValText;
        private Image _headBobBtnImage;

        // HUD Gameplay
        private GameObject _gameplayHudRoot;
        private Image _fogVignetteImage;
        private Image _reticle;
        private Image _reticleRing;
        private bool _reticleActive;
        private float _reticleHoverLerp;
        private float _currentDrainNormalized = 1f;
        private bool _currentlyInFog;

        // Smooth full-screen transition fade (Menu -> Continue, Death -> Retry)
        private CanvasGroup _screenFadeGroup;
        // Full-screen pure-white flash overlay (Act 6 Cleansing Purge Beam whiteout teleport)
        private CanvasGroup _whiteFlashGroup;

        // Capsule Interaction Prompt
        private GameObject _promptCapsule;
        private Image _promptBg;
        private GameObject _promptKeycapObj;
        private Text _promptKeyText;
        private Image _promptDot;
        private Text _promptLabelText;

        // Switch Counter Pill (top-right, brief reveal)
        private CanvasGroup _switchCounterGroup;
        private Text _switchCounterText;
        private Coroutine _switchFadeRoutine;

        // Subtle Floor Arrival Pill (when NOT showing Act Overlay)
        private CanvasGroup _floorBannerGroup;
        private Text _floorBannerTitle;
        private Coroutine _floorBannerRoutine;

        // Translucent Act / Welcome Transition Overlay (NO act dots, ZERO plot spoilers!)
        private CanvasGroup _actOverlayGroup;
        private Image _actOrbImage;
        private Text _actOrbText;
        private Text _actTitleText;
        private Text _actSubText;
        private Coroutine _actOverlayRoutine;
        private int _lastShownAct = -1;

        // Quiet Flashlight Hint Capsule (auto-hides 1.0s after turning flashlight off!)
        private CanvasGroup _flashlightHintGroup;
        private bool _flashPrevOn;
        private float _flashTurnedOffTime = -10f;

        // Interactive Act I Shift Guide Checklist (top-left)
        private CanvasGroup _tutorialGroup;
        private Text _tutProgressText;
        private bool[] _tutDone = new bool[5];
        private Image[] _tutRowBg = new Image[5];
        private Image[] _tutDot = new Image[5];
        private Image[] _tutCheck = new Image[5];
        private Text[] _tutLabel = new Text[5];
        private CanvasGroup[] _tutKeyGroup = new CanvasGroup[5];
        private Vector3 _lastPlayerPos;
        private float _movedDistAccum;
        private bool _tutorialActive;
        private bool _tutorialHiding;
        private Floor1InteractiveTutorial _floor1Tutorial;
        private Coroutine _tutorialFadeRoutine;

        // Intercom / Backup Recording Subtitle
        private CanvasGroup _subtitleGroup;
        private Image _subtitleSpeakerDot;
        private Text _subtitleSpeakerText;
        private Text _subtitleText;
        private Coroutine _subtitleFadeRoutine;

        // Pause Menu Backup Recordings Window
        private GameObject _recordingsWindow;
        private Transform _recordingsListContent;
        private Text _recordingsBadgeText;
        private Text _recordingsEmptyText;
        private Text _recPreviewHeaderText;
        private Text _recPreviewBodyText;
        private BackupRecordingSO _selectedRecording;

        // Aged Win7 System Notice (Lose / Shift Complete)
        private GameObject _endScreenRoot;
        private Text _endWindowTitleText;
        private Image _endWindowDot;
        private Image _endOrbImage;
        private Image _endOrbGlyph;
        private Text _endTitleText;
        private Text _endSubtitleText;
        private Text _endStatsText;
        private Text _endPrimaryBtnLabel;

        private void Awake()
        {
            Instance = this;
            EnsureEventSystem();
            LoadFonts();
            GameSettingsManager.EnsureInstance();
        }

        private void Start()
        {
            BuildUI();
            BindEvents();

            var glm = GameLoopManager.Instance;
            if (glm != null)
            {
                SetMainMenuVisible(glm.IsInMainMenu);
                if (glm.Player != null) _lastPlayerPos = glm.Player.transform.position;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_isPaused)
            {
                _isPaused = false;
                GameSettingsManager.IsGamePaused = false;
                Time.timeScale = 1f;
                AudioListener.pause = false;
            }
            UnbindEvents();
        }

        private static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            DontDestroyOnLoad(es);
        }

        private void LoadFonts()
        {
            _fontLight = Resources.Load<Font>("Fonts/IBMPlexSans-Light");
            _fontRegular = Resources.Load<Font>("Fonts/IBMPlexSans-Regular");
            _fontMedium = Resources.Load<Font>("Fonts/IBMPlexSans-Medium");
            _fontSemiBold = Resources.Load<Font>("Fonts/IBMPlexSans-SemiBold");

            var fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_fontRegular == null) _fontRegular = fallback;
            if (_fontLight == null) _fontLight = _fontRegular;
            if (_fontMedium == null) _fontMedium = _fontRegular;
            if (_fontSemiBold == null) _fontSemiBold = _fontMedium;
        }

        private void BindEvents()
        {
            var glm = GameLoopManager.Instance;
            if (glm == null) return;

            glm.OnMainMenuStateChanged += SetMainMenuVisible;
            glm.OnFloorArrived += HandleFloorArrived;
            glm.OnSwitchFlipped += HandleSwitchFlipped;
            glm.OnPlayerDrainChanged += HandleDrainChanged;
            glm.OnPhaseChanged += HandlePhaseChanged;
            DoorController.OnAnyDoorInteracted += HandleDoorInteracted;
            SwitchWallGallerySystem.OnAnyCounterChanged += HandleGalleryCounterChanged;
            GameSettingsManager.OnBindingsChanged += HandleBindingsOrDeviceChanged;
            GameSettingsManager.OnInputDeviceChanged += HandleInputDeviceChanged;

            if (glm.Interactor != null)
                glm.Interactor.OnPromptChanged += HandlePromptChanged;

            if (glm.Narrator != null)
            {
                glm.Narrator.OnSubtitleShow += HandleSubtitleShow;
                glm.Narrator.OnSubtitleHide += HandleSubtitleHide;
            }

            if (glm.Recordings != null)
            {
                glm.Recordings.OnRecordingStarted += HandleBackupRecordingStarted;
                glm.Recordings.OnRecordingFinished += HandleBackupRecordingFinished;
                glm.Recordings.OnUnlockedListChanged += RefreshRecordingsUI;
            }
        }

        private void UnbindEvents()
        {
            var glm = GameLoopManager.Instance;
            DoorController.OnAnyDoorInteracted -= HandleDoorInteracted;
            SwitchWallGallerySystem.OnAnyCounterChanged -= HandleGalleryCounterChanged;
            GameSettingsManager.OnBindingsChanged -= HandleBindingsOrDeviceChanged;
            GameSettingsManager.OnInputDeviceChanged -= HandleInputDeviceChanged;
            if (glm == null) return;

            glm.OnMainMenuStateChanged -= SetMainMenuVisible;
            glm.OnFloorArrived -= HandleFloorArrived;
            glm.OnSwitchFlipped -= HandleSwitchFlipped;
            glm.OnPlayerDrainChanged -= HandleDrainChanged;
            glm.OnPhaseChanged -= HandlePhaseChanged;

            if (glm.Interactor != null)
                glm.Interactor.OnPromptChanged -= HandlePromptChanged;

            if (glm.Narrator != null)
            {
                glm.Narrator.OnSubtitleShow -= HandleSubtitleShow;
                glm.Narrator.OnSubtitleHide -= HandleSubtitleHide;
            }

            if (glm.Recordings != null)
            {
                glm.Recordings.OnRecordingStarted -= HandleBackupRecordingStarted;
                glm.Recordings.OnRecordingFinished -= HandleBackupRecordingFinished;
                glm.Recordings.OnUnlockedListChanged -= RefreshRecordingsUI;
            }
        }

        private void HandleInputDeviceChanged(bool _) => HandleBindingsOrDeviceChanged();

        private void HandleBindingsOrDeviceChanged()
        {
            RefreshDynamicPromptLabels();
            if (_optionsWindow != null && _optionsWindow.activeSelf)
                RefreshOptionsUI();
            if (_promptCapsule != null && _promptCapsule.activeSelf && !string.IsNullOrEmpty(_lastRawPrompt))
                HandlePromptChanged(_lastRawPrompt, _lastRawCanInteract);
        }

        private void RefreshDynamicPromptLabels()
        {
            if (_flashlightHintKeyText != null)
            {
                string fk = GameSettingsManager.GetActionPromptLabel(ControlAction.Flashlight);
                _flashlightHintKeyText.text = fk;
                if (_flashlightHintKeyRect != null)
                {
                    float kw = fk.Length >= 4 ? 50f : (fk.Length >= 2 ? 36f : 28f);
                    _flashlightHintKeyRect.sizeDelta = new Vector2(kw, 26f);
                }
            }
            if (_pauseEscHintText != null)
            {
                string pk = GameSettingsManager.GetActionPromptLabel(ControlAction.Pause);
                _pauseEscHintText.text = $"Press {pk} to resume";
            }
        }

        private bool HandleRebindCapture()
        {
            if (!_listeningRebindAction.HasValue) return false;
            if (_optionsWindow == null || !_optionsWindow.activeSelf || _activeOptionsTab != 2)
            {
                _listeningRebindAction = null;
                return false;
            }

            var kb = Keyboard.current;
            if (kb == null) return true;

            if (kb.escapeKey.wasPressedThisFrame)
            {
                _listeningRebindAction = null;
                RefreshOptionsUI();
                return true;
            }

            var allKeys = kb.allKeys;
            for (int i = 0; i < allKeys.Count; i++)
            {
                var k = allKeys[i];
                if (k == null || !k.wasPressedThisFrame) continue;

                if (GameSettingsManager.EnsureInstance().TrySetBindingKey(_listeningRebindAction.Value, k.keyCode))
                {
                    _listeningRebindAction = null;
                    RefreshOptionsUI();
                }
                else if (_rebindFooterText != null)
                {
                    _rebindFooterText.text = "Key reserved — press another key (Esc to cancel)";
                    _rebindFooterText.color = PatinaBrass;
                }
                return true;
            }
            return true;
        }

        private void Update()
        {
            if (HandleRebindCapture()) return;
            HandleEscapePauseInput();
            if (_isPaused) return;

            UpdateReticleAnimation();
            UpdateFogVignette();
            UpdateFlashlightHint();
            UpdateInteractiveTutorial();
        }

        public float WhiteFlashAlpha => _whiteFlashGroup != null ? _whiteFlashGroup.alpha : 0f;

        public void SetWhiteFlashAlpha(float alpha)
        {
            if (_whiteFlashGroup == null) return;
            _whiteFlashGroup.alpha = Mathf.Clamp01(alpha);
            _whiteFlashGroup.blocksRaycasts = _whiteFlashGroup.alpha > 0.02f;
        }

        public IEnumerator FadeWhiteFlashRoutine(float targetAlpha, float duration)
        {
            if (_whiteFlashGroup == null) yield break;
            float start = _whiteFlashGroup.alpha;
            targetAlpha = Mathf.Clamp01(targetAlpha);
            if (duration <= 0.001f)
            {
                SetWhiteFlashAlpha(targetAlpha);
                yield break;
            }
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / duration);
                float eased = u * u * (3f - 2f * u);
                SetWhiteFlashAlpha(Mathf.Lerp(start, targetAlpha, eased));
                yield return null;
            }
            SetWhiteFlashAlpha(targetAlpha);
        }

        public void SetScreenFadeAlpha(float alpha)
        {
            if (_screenFadeGroup == null) return;
            _screenFadeGroup.alpha = Mathf.Clamp01(alpha);
            _screenFadeGroup.blocksRaycasts = _screenFadeGroup.alpha > 0.02f;
        }

        public IEnumerator FadeScreenRoutine(float targetAlpha, float duration)
        {
            if (_screenFadeGroup == null) yield break;
            float start = _screenFadeGroup.alpha;
            targetAlpha = Mathf.Clamp01(targetAlpha);
            if (duration <= 0.001f)
            {
                SetScreenFadeAlpha(targetAlpha);
                yield break;
            }
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / duration);
                float eased = u * u * (3f - 2f * u);
                SetScreenFadeAlpha(Mathf.Lerp(start, targetAlpha, eased));
                yield return null;
            }
            SetScreenFadeAlpha(targetAlpha);
        }

        private void UpdateReticleAnimation()
        {
            if (_reticle == null) return;
            float target = _reticleActive ? 1f : 0f;
            _reticleHoverLerp = Mathf.MoveTowards(_reticleHoverLerp, target, Time.unscaledDeltaTime * 9.5f);
            float e = _reticleHoverLerp * _reticleHoverLerp * (3f - 2f * _reticleHoverLerp);

            float dotSize = Mathf.Lerp(5.5f, 8.5f, e);
            _reticle.rectTransform.sizeDelta = new Vector2(dotSize, dotSize);
            _reticle.color = Color.Lerp(
                new Color(WarmPlaster.r, WarmPlaster.g, WarmPlaster.b, 0.76f),
                new Color(AquaLight.r, AquaLight.g, AquaLight.b, 0.96f),
                e);

            if (_reticleRing != null)
            {
                _reticleRing.enabled = _reticle.enabled && e > 0.01f;
                float ringSize = Mathf.Lerp(14f, 24f, e);
                _reticleRing.rectTransform.sizeDelta = new Vector2(ringSize, ringSize);
                _reticleRing.color = new Color(AquaLight.r, AquaLight.g, AquaLight.b, e * 0.72f);
            }
        }

        private void HandleEscapePauseInput()
        {
            bool escPressed = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
            bool padStart   = Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame;
            bool padCancel  = Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame;

            if (!escPressed && !padStart && !padCancel)
                return;

            // In Main Menu: Esc or Gamepad B closes New Shift confirmation or Options window if open
            if (_mainMenuRoot != null && _mainMenuRoot.activeSelf)
            {
                if (escPressed || padCancel)
                {
                    if (_restartApiConfirmDialog != null && _restartApiConfirmDialog.activeSelf)
            {
                _restartApiConfirmDialog.SetActive(false);
                return;
            }
            if (_newShiftConfirmDialog != null && _newShiftConfirmDialog.activeSelf)
                    {
                        _newShiftConfirmDialog.SetActive(false);
                        FocusFirstSelectable(_mainMenuRoot);
                        return;
                    }
                    if (_optionsWindow != null && _optionsWindow.activeSelf)
                    {
                        _optionsWindow.SetActive(false);
                        FocusFirstSelectable(_mainMenuRoot);
                    }
                }
                return;
            }

            // Don't pause over Signal Lost / Shift Complete dialog
            if (_endScreenRoot != null && _endScreenRoot.activeSelf)
                return;

            // Let Act4EntranceCutscene manage its own cutscene pause
            var act4Cut = FindFirstObjectByType<Act4EntranceCutscene>();
            if (act4Cut != null && act4Cut.IsPlaying)
                return;

            if (_isPaused && (escPressed || padCancel) && _recordingsWindow != null && _recordingsWindow.activeSelf)
            {
                _recordingsWindow.SetActive(false);
                FocusFirstSelectable(_pauseMenuRoot);
                return;
            }

            if (_isPaused && (escPressed || padCancel) && _optionsWindow != null && _optionsWindow.activeSelf)
            {
                _optionsWindow.SetActive(false);
                FocusFirstSelectable(_pauseMenuRoot);
                return;
            }

            if (escPressed || padStart || (_isPaused && padCancel))
                SetPaused(!_isPaused);
        }

        private static void FocusFirstSelectable(GameObject root)
        {
            if (root == null || EventSystem.current == null) return;
            var sel = root.GetComponentInChildren<Button>(false);
            if (sel != null && sel.interactable)
                EventSystem.current.SetSelectedGameObject(sel.gameObject);
        }

        public void SetPaused(bool paused)
        {
            if (paused && _mainMenuRoot != null && _mainMenuRoot.activeSelf) return;
            if (_isPaused == paused) return;
            _isPaused = paused;
            GameSettingsManager.IsGamePaused = paused;
            Time.timeScale = paused ? 0f : 1f;
            AudioListener.pause = paused;

            if (_pauseMenuRoot != null) _pauseMenuRoot.SetActive(paused);
            if (!paused)
            {
                _listeningRebindAction = null;
                if (_optionsWindow != null) _optionsWindow.SetActive(false);
                if (_recordingsWindow != null) _recordingsWindow.SetActive(false);
            }

            if (_reticle != null) _reticle.enabled = !paused;
            if (_reticleRing != null && paused) _reticleRing.enabled = false;
            if (_promptCapsule != null && paused) _promptCapsule.SetActive(false);

            if (paused)
            {
                RefreshOptionsUI();
                RefreshRecordingsUI();
                PlayerController.LockCursor(false);
                FocusFirstSelectable(_pauseMenuRoot);
            }
            else
            {
                GameSettingsManager.Instance?.SaveToPrefs();
                bool inMenu = _mainMenuRoot != null && _mainMenuRoot.activeSelf;
                bool inEnd = _endScreenRoot != null && _endScreenRoot.activeSelf;
                if (!inMenu && !inEnd)
                    PlayerController.LockCursor(true);
            }
        }

        public void SetMainMenuVisible(bool show)
        {
            if (show && _isPaused) SetPaused(false);
            if (_mainMenuRoot != null) _mainMenuRoot.SetActive(show);
            if (_pauseMenuRoot != null && show) _pauseMenuRoot.SetActive(false);
            if (_optionsWindow != null && !show) _optionsWindow.SetActive(false);
            if (_recordingsWindow != null && show) _recordingsWindow.SetActive(false);
            if (_gameplayHudRoot != null) _gameplayHudRoot.SetActive(!show);
            if (_endScreenRoot != null && show) _endScreenRoot.SetActive(false);

            if (show)
            {
                _lastShownAct = -1;
                _reticleActive = false;
                if (_newShiftConfirmDialog != null) _newShiftConfirmDialog.SetActive(false);
                if (_actOverlayGroup != null) _actOverlayGroup.alpha = 0f;
                if (_tutorialGroup != null) _tutorialGroup.alpha = 0f;
                _tutorialActive = false;

                var glm = GameLoopManager.Instance;
                bool hasSave = glm != null && glm.HasSavedProgress;
                if (_playButtonLabel != null)
                    _playButtonLabel.text = hasSave ? "New Shift" : "Play";

                if (_continueButton != null)
                {
                    _continueButton.interactable = hasSave;
                    var cg = _continueButton.GetComponent<CanvasGroup>();
                    if (cg != null) cg.alpha = hasSave ? 1f : 0.44f;
                }
                if (_continueBadgeText != null)
                {
                    string badge = hasSave ? glm.GetContinueBadgeText() : string.Empty;
                    _continueBadgeText.text = badge;
                    _continueBadgeText.gameObject.SetActive(!string.IsNullOrEmpty(badge));
                }
                FocusFirstSelectable(_mainMenuRoot);
            }
        }

        private void HandleFloorArrived(FloorDefinitionSO floor)
        {
            if (floor == null) return;

            if (_endScreenRoot != null && _endScreenRoot.activeSelf)
            {
                _endScreenRoot.SetActive(false);
                if (_reticle != null) _reticle.enabled = true;
            }
            _currentDrainNormalized = 1f;
            _currentlyInFog = false;

            var glm = GameLoopManager.Instance;
            int idx = glm != null ? glm.CurrentFloorIndex : 0;

            // Floor 1 uses our dedicated proximity-triggered interactive tutorial (approach -> keycap popup)
            // instead of the legacy static top-left checklist!
            _floor1Tutorial?.OnFloorArrived(floor);

            if (idx == 1 && !floor.isSafeLobby)
            {
                _tutorialActive = false;
                if (_tutorialGroup != null) _tutorialGroup.alpha = 0f;
            }
            else if (idx >= 5)
            {
                _tutorialActive = false;
                if (_tutorialGroup != null && _tutorialGroup.alpha > 0f)
                {
                    if (_tutorialFadeRoutine != null) StopCoroutine(_tutorialFadeRoutine);
                    _tutorialFadeRoutine = StartCoroutine(FadeCanvasGroup(_tutorialGroup, _tutorialGroup.alpha, 0f, 0.35f));
                }
            }

            // Welcome & Act Transition Overlays (ZERO plot spoilers, ZERO total-act dots!)
            if (idx == 0 && floor.isSafeLobby && _lastShownAct < 0)
            {
                _lastShownAct = 0;
                ShowActOverlay("WELCOME", "Hotel Lobby.", "L", AeroUiSprites.OrbAqua);
                return;
            }
            if (idx == 1 && _lastShownAct < 1)
            {
                _lastShownAct = 1;
                ShowActOverlay("ACT I", "First shift.", "I", AeroUiSprites.OrbAqua);
                return;
            }
            if (idx == 5 && _lastShownAct < 2)
            {
                _lastShownAct = 2;
                ShowActOverlay("ACT II", "Shift continues.", "II", AeroUiSprites.OrbSage);
                return;
            }
            if (idx == 11 && _lastShownAct < 3)
            {
                _lastShownAct = 3;
                ShowActOverlay("ACT III", "—", "III", AeroUiSprites.OrbBrass);
                return;
            }
            if (idx == 15 && _lastShownAct < 4)
            {
                _lastShownAct = 4;
                ShowActOverlay("ACT IV", "—", "IV", AeroUiSprites.OrbSage);
                return;
            }
            if (idx == 21 && _lastShownAct < 5)
            {
                _lastShownAct = 5;
                ShowActOverlay("ACT V", "—", "V", AeroUiSprites.OrbRust);
                return;
            }

            // Minimal quiet floor pill for normal numbered floors ONLY (NEVER leak numbers on "?" floors!)
            bool isWildcard = floor.useWildcardQuestionPanel || floor.floorId == "lobby_return";
            if (_floorBannerTitle != null && !floor.isSafeLobby && !isWildcard)
            {
                _floorBannerTitle.text = $"Floor {floor.floorDisplayCode}";
                if (_floorBannerRoutine != null) StopCoroutine(_floorBannerRoutine);
                _floorBannerRoutine = StartCoroutine(ShowFloorBannerRoutine());
            }
        }

        private void ShowActOverlay(string actTitle, string tinyLine, string roman, Sprite orbSprite)
        {
            if (_actOverlayGroup == null) return;
            _actTitleText.text = actTitle;
            _actSubText.text = tinyLine;
            _actOrbImage.sprite = orbSprite;
            _actOrbText.text = roman;

            if (_actOverlayRoutine != null) StopCoroutine(_actOverlayRoutine);
            _actOverlayRoutine = StartCoroutine(ActOverlayRoutine());
        }

        private IEnumerator ActOverlayRoutine()
        {
            yield return FadeCanvasGroup(_actOverlayGroup, _actOverlayGroup.alpha, 1f, 0.48f);
            yield return new WaitForSeconds(2.35f);
            yield return FadeCanvasGroup(_actOverlayGroup, 1f, 0f, 0.85f);
        }

        private IEnumerator ShowFloorBannerRoutine()
        {
            yield return FadeCanvasGroup(_floorBannerGroup, _floorBannerGroup.alpha, 1f, 0.35f);
            yield return new WaitForSeconds(2.1f);
            yield return FadeCanvasGroup(_floorBannerGroup, 1f, 0f, 0.65f);
        }

        private void HandleSubtitleShow(string text, NarratorStage stage, float duration)
        {
            if (_subtitleText == null || _subtitleGroup == null) return;
            if (_subtitleSpeakerText != null) _subtitleSpeakerText.text = "INTERCOM";
            if (_subtitleSpeakerDot != null) _subtitleSpeakerDot.color = AquaLight;
            _subtitleText.text = text;
            if (_subtitleFadeRoutine != null) StopCoroutine(_subtitleFadeRoutine);
            _subtitleFadeRoutine = StartCoroutine(FadeCanvasGroup(_subtitleGroup, _subtitleGroup.alpha, 1f, 0.22f));
        }

        private void HandleSubtitleHide()
        {
            if (_subtitleGroup == null) return;
            if (_subtitleFadeRoutine != null) StopCoroutine(_subtitleFadeRoutine);
            _subtitleFadeRoutine = StartCoroutine(FadeCanvasGroup(_subtitleGroup, _subtitleGroup.alpha, 0f, 0.45f));
        }

        public void ShowCutsceneSubtitle(string speakerLabel, string text, Color dotColor)
        {
            if (_subtitleText == null || _subtitleGroup == null) return;
            if (_subtitleSpeakerText != null) _subtitleSpeakerText.text = speakerLabel;
            if (_subtitleSpeakerDot != null) _subtitleSpeakerDot.color = dotColor;
            _subtitleText.text = text;
            if (_subtitleFadeRoutine != null) StopCoroutine(_subtitleFadeRoutine);
            _subtitleFadeRoutine = StartCoroutine(FadeCanvasGroup(_subtitleGroup, _subtitleGroup.alpha, 1f, 0.22f));
        }

        public void HideCutsceneSubtitle()
        {
            HandleSubtitleHide();
        }

        private void HandleBackupRecordingStarted(BackupRecordingSO rec)
        {
            if (rec == null) return;
            _selectedRecording = rec;
            if (_recordingsWindow != null && _recordingsWindow.activeSelf)
                RefreshRecordingsUI();

            if (_subtitleText == null || _subtitleGroup == null || _isPaused) return;
            if (_subtitleSpeakerText != null)
                _subtitleSpeakerText.text = $"{rec.GetSpeakerDisplayName()}  ·  {rec.GetFilterLabel()}";
            if (_subtitleSpeakerDot != null)
                _subtitleSpeakerDot.color = GetSpeakerColor(rec.speaker);
            _subtitleText.text = rec.subtitleText;
            if (_subtitleFadeRoutine != null) StopCoroutine(_subtitleFadeRoutine);
            _subtitleFadeRoutine = StartCoroutine(FadeCanvasGroup(_subtitleGroup, _subtitleGroup.alpha, 1f, 0.24f));
        }

        private void HandleBackupRecordingFinished()
        {
            if (_recordingsWindow != null && _recordingsWindow.activeSelf)
                RefreshRecordingsUI();
            HandleSubtitleHide();
        }

        private static Color GetSpeakerColor(RecordingSpeaker speaker) => speaker switch
        {
            RecordingSpeaker.NarratorDispatchTTS => AquaLight,
            RecordingSpeaker.Engineer1           => PatinaBrass,
            RecordingSpeaker.Guard1              => SageIos,
            RecordingSpeaker.Guard2              => new Color(0.84f, 0.72f, 0.45f, 1f),
            RecordingSpeaker.Engineer2           => RustBrick,
            _                                    => WarmPlaster
        };

        private void HandlePromptChanged(string rawPrompt, bool canInteract)
        {
            _lastRawPrompt = rawPrompt ?? string.Empty;
            _lastRawCanInteract = canInteract;
            if (_promptCapsule == null) return;
            var glm = GameLoopManager.Instance;
            bool suppress = string.IsNullOrEmpty(rawPrompt)
                || (glm != null && (glm.IsInMainMenu || glm.CurrentPhase == FloorPhase.Riding))
                || rawPrompt.ToLowerInvariant().Contains("in motion");
            bool show = !suppress;
            _promptCapsule.SetActive(show);

            if (show)
            {
                FormatCapsulePrompt(rawPrompt, out string keyBadge, out string label, out Sprite bgSprite, out bool isLockedTone);
                _promptBg.sprite = bgSprite;
                _promptLabelText.text = label;

                bool hasKey = !string.IsNullOrEmpty(keyBadge) && !isLockedTone;
                _promptKeycapObj.SetActive(hasKey);
                _promptDot.gameObject.SetActive(!hasKey);

                float leftPad;
                if (hasKey)
                {
                    _promptKeyText.text = keyBadge;
                    float kW = keyBadge.Length >= 5 ? 74f : (keyBadge.Length >= 3 ? 54f : (keyBadge.Length == 2 ? 40f : 32f));
                    _promptKeycapObj.GetComponent<RectTransform>().sizeDelta = new Vector2(kW, 28f);
                    leftPad = 9f + kW + 12f;
                }
                else
                {
                    _promptDot.color = isLockedTone ? RustBrick : WarmPlaster;
                    leftPad = 34f;
                }

                _promptLabelText.rectTransform.offsetMin = new Vector2(leftPad, 0f);
                _promptLabelText.rectTransform.offsetMax = new Vector2(-20f, 0f);

                float textW = Mathf.Ceil(_promptLabelText.preferredWidth) + 8f;
                _promptCapsule.GetComponent<RectTransform>().sizeDelta = new Vector2(Mathf.Max(120f, leftPad + textW + 24f), 44f);
            }

            _reticleActive = show && canInteract;
        }

        private static void FormatCapsulePrompt(string raw, out string keyBadge, out string label, out Sprite bg, out bool isLocked)
        {
            keyBadge = string.Empty;
            label = raw.Trim();
            bg = AeroUiSprites.CapsuleFrost;
            isLocked = false;

            var m = Regex.Match(label, @"^\[([^\]]+)\]\s*(.*)$");
            if (m.Success)
            {
                keyBadge = MapPromptKeyBadge(m.Groups[1].Value.Trim());
                label = m.Groups[2].Value.Trim();
            }

            string low = raw.ToLowerInvariant();
            if (low.Contains("hold back the fog"))
            {
                isLocked = true;
                bg = AeroUiSprites.CapsuleRust;
                label = "Sealed · Hold Fog";
                return;
            }
            if (low.Contains("sealed") || low.Contains("boarded"))
            {
                isLocked = true;
                bg = AeroUiSprites.CapsuleRust;
                label = low.Contains("boarded") ? "Boarded" : "Sealed";
                return;
            }
            if (low.Contains("locked") || low.Contains("jammed"))
            {
                isLocked = true;
                bg = AeroUiSprites.CapsuleRust;
                label = low.Contains("jammed") ? "Jammed" : "Locked";
                return;
            }
            if (low.Contains("kick") || low.Contains("break") || low.Contains("hit") || low.Contains("punch") || low.Contains("pukul") || low.Contains("bash"))
            {
                bg = AeroUiSprites.CapsulePatina;
                label = low.Contains("again") || low.Contains("harder") ? "Hit Harder" : "Break Door";
                return;
            }
            if (low.Contains("switch") || low.Contains("light"))
            {
                bg = AeroUiSprites.CapsuleAero;
                label = low.Contains("first") || low.Contains("left") ? "Lights Still On" : "Lights Off";
                if (low.Contains("first") || low.Contains("left")) isLocked = true;
                return;
            }
            if (low.Contains("exit door") || low.Contains("next floor"))
            {
                bg = AeroUiSprites.CapsuleAero;
                label = "Exit";
                return;
            }
            if (low.Contains("select floor") || low.Contains("press floor") || low.Contains("close doors") || low.Contains("hold doors"))
            {
                bg = AeroUiSprites.CapsuleAero;
                if (low.Contains("hold doors")) label = "Hold Open";
                else if (low.Contains("close doors")) label = "Close Doors";
                else label = "Select Floor";
                return;
            }
            if (low.Contains("flashlight"))
            {
                bg = AeroUiSprites.CapsuleFrost;
                label = "Flashlight";
                return;
            }
            if (low.Contains("open door"))
            {
                bg = AeroUiSprites.CapsuleFrost;
                label = "Open Door";
                return;
            }
            if (low.Contains("close door"))
            {
                bg = AeroUiSprites.CapsuleFrost;
                label = "Close Door";
            }
        }

        private static string MapPromptKeyBadge(string rawKey)
        {
            if (string.IsNullOrEmpty(rawKey)) return string.Empty;
            string low = rawKey.Trim().ToLowerInvariant();
            if (low == "e") return GameSettingsManager.GetActionPromptLabel(ControlAction.Interact);
            if (low == "f") return GameSettingsManager.GetActionPromptLabel(ControlAction.Flashlight);
            if (low == "shift" || low == "lshift") return GameSettingsManager.GetActionPromptLabel(ControlAction.Sprint);
            if (low == "ctrl" || low == "c" || low == "lctrl") return GameSettingsManager.GetActionPromptLabel(ControlAction.Crouch);
            if (low == "wasd") return GameSettingsManager.GetActionPromptLabel(ControlAction.Move);
            if (low == "esc") return GameSettingsManager.GetActionPromptLabel(ControlAction.Pause);
            return rawKey;
        }

        private void HandleSwitchFlipped(int switchedOff, int total)
        {
            // When Floor 22's GPU-instanced wall gallery is active, SwitchWallGallerySystem drives
            // the live X / Total counter and the completion glitch to Total / Total.
            if (SwitchWallGallerySystem.ActiveInstance != null)
            {
                if (_tutorialActive && switchedOff >= 1) CompleteTutorialStep(1);
                return;
            }

            if (_switchCounterText != null)
            {
                var floor = GameLoopManager.Instance?.CurrentFloor;
                int fakeTotal = floor != null ? floor.fakeSwitchTotalOverride : 0;
                int shownTotal = (fakeTotal > 0 && switchedOff < total) ? fakeTotal : total;
                _switchCounterText.text = $"{switchedOff} / {shownTotal}";
                _switchCounterText.color = switchedOff >= total ? new Color(0.84f, 0.48f, 0.42f, 1f) : WarmPlaster;
                ResizeSwitchCounterPill();
            }

            if (_switchFadeRoutine != null) StopCoroutine(_switchFadeRoutine);
            float hold = GameLoopManager.Instance?.Config != null ? GameLoopManager.Instance.Config.switchHudRevealSeconds : 2.3f;
            _switchFadeRoutine = StartCoroutine(RevealSwitchCounterRoutine(hold));

            if (_tutorialActive && switchedOff >= 1) CompleteTutorialStep(1);
        }

        private void HandleGalleryCounterChanged(int flipped, int total, bool isGlitchComplete)
        {
            if (_switchCounterText == null || _switchCounterGroup == null) return;
            if (_switchFadeRoutine != null) StopCoroutine(_switchFadeRoutine);

            if (isGlitchComplete)
            {
                _switchFadeRoutine = StartCoroutine(GlitchGalleryCounterCompleteRoutine(total));
            }
            else
            {
                _switchCounterText.text = $"{flipped} / {total}";
                _switchCounterText.color = WarmPlaster;
                ResizeSwitchCounterPill();
                float hold = GameLoopManager.Instance?.Config != null ? GameLoopManager.Instance.Config.switchHudRevealSeconds : 2.4f;
                _switchFadeRoutine = StartCoroutine(RevealSwitchCounterRoutine(hold));
            }
        }

        private void ResizeSwitchCounterPill()
        {
            if (_switchCounterGroup == null || _switchCounterText == null) return;
            var rt = _switchCounterGroup.GetComponent<RectTransform>();
            if (rt == null) return;
            // "Lights" label + gap + dynamic number width + generous right/left padding
            float valW = Mathf.Ceil(_switchCounterText.preferredWidth);
            float targetW = Mathf.Max(166f, 18f + 48f + 18f + valW + 22f);
            rt.sizeDelta = new Vector2(targetW, rt.sizeDelta.y);
        }

        private IEnumerator GlitchGalleryCounterCompleteRoutine(int total)
        {
            Color crimson = new Color(0.86f, 0.44f, 0.38f, 1f);
            yield return FadeCanvasGroup(_switchCounterGroup, _switchCounterGroup.alpha, 1f, 0.14f);

            // Rapidly race/glitch the counter up to Total / Total over exact ~0.95s when the 3rd real master flips!
            float dur = 0.95f;
            float startTime = Time.time;
            while (Time.time - startTime < dur)
            {
                float u = Mathf.Clamp01((Time.time - startTime) / dur);
                float eased = u * u;
                int val = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(3f, total, eased)) + UnityEngine.Random.Range(-190, 290), 1, total);
                int denomJitter = u < 0.72f ? total : (UnityEngine.Random.value < 0.25f ? total + UnityEngine.Random.Range(-99, 99) : total);
                _switchCounterText.text = $"{val} / {denomJitter}";
                _switchCounterText.color = (UnityEngine.Random.value < 0.45f) ? crimson : WarmPlaster;
                ResizeSwitchCounterPill();
                yield return new WaitForSeconds(0.042f);
            }

            _switchCounterText.text = $"{total} / {total}";
            _switchCounterText.color = crimson;
            ResizeSwitchCounterPill();
            yield return new WaitForSeconds(3.6f);
            yield return FadeCanvasGroup(_switchCounterGroup, 1f, 0f, 0.75f);
        }

        private void HandleDoorInteracted()
        {
            if (_tutorialActive) CompleteTutorialStep(2);
        }

        private IEnumerator RevealSwitchCounterRoutine(float holdSeconds)
        {
            yield return FadeCanvasGroup(_switchCounterGroup, _switchCounterGroup.alpha, 1f, 0.22f);
            yield return new WaitForSeconds(holdSeconds);
            yield return FadeCanvasGroup(_switchCounterGroup, 1f, 0f, 0.60f);
        }

        private void ResetInteractiveTutorial()
        {
            _movedDistAccum = 0f;
            for (int i = 0; i < _tutDone.Length; i++) _tutDone[i] = false;
            RefreshTutorialVisuals();
        }

        private void CompleteTutorialStep(int idx)
        {
            if (!_tutorialActive || idx < 0 || idx >= _tutDone.Length || _tutDone[idx]) return;
            _tutDone[idx] = true;
            RefreshTutorialVisuals();

            bool allDone = true;
            for (int i = 0; i < _tutDone.Length; i++) if (!_tutDone[i]) { allDone = false; break; }
            if (allDone && !_tutorialHiding)
            {
                _tutorialHiding = true;
                if (_tutorialFadeRoutine != null) StopCoroutine(_tutorialFadeRoutine);
                _tutorialFadeRoutine = StartCoroutine(HideTutorialAfterDelay());
            }
        }

        private IEnumerator HideTutorialAfterDelay()
        {
            yield return new WaitForSeconds(1.5f);
            yield return FadeCanvasGroup(_tutorialGroup, _tutorialGroup.alpha, 0f, 0.65f);
            _tutorialActive = false;
        }

        private void UpdateInteractiveTutorial()
        {
            if (!_tutorialActive) return;
            var glm = GameLoopManager.Instance;
            if (glm == null || glm.IsInMainMenu || glm.Player == null) return;

            if (!_tutDone[0])
            {
                Vector3 p = glm.Player.transform.position;
                float d = Vector3.Distance(new Vector3(p.x, 0f, p.z), new Vector3(_lastPlayerPos.x, 0f, _lastPlayerPos.z));
                if (d < 4f) _movedDistAccum += d;
                _lastPlayerPos = p;
                if (_movedDistAccum >= 1.5f) CompleteTutorialStep(0);
            }
            if (!_tutDone[3] && glm.Flashlight != null && glm.Flashlight.IsOn)
                CompleteTutorialStep(3);
            if (!_tutDone[4] && (glm.CurrentPhase == FloorPhase.Riding || glm.CurrentPhase == FloorPhase.Escaped))
                CompleteTutorialStep(4);
        }

        private void RefreshTutorialVisuals()
        {
            if (_tutProgressText == null) return;
            int doneCount = 0;
            int activeIdx = -1;
            for (int i = 0; i < _tutDone.Length; i++)
            {
                if (_tutDone[i]) doneCount++;
                else if (activeIdx < 0) activeIdx = i;
            }
            _tutProgressText.text = $"{doneCount} / {_tutDone.Length}";

            for (int i = 0; i < _tutDone.Length; i++)
            {
                bool done = _tutDone[i];
                bool active = i == activeIdx;
                _tutRowBg[i].enabled = active;
                _tutDot[i].color = done ? SageIos : (active ? AquaLight : new Color(DimPlaster.r, DimPlaster.g, DimPlaster.b, 0.45f));
                _tutCheck[i].enabled = done;
                _tutLabel[i].color = active ? WarmPlaster : (done ? DimPlaster : MutedPlaster);
                _tutLabel[i].font = active ? _fontMedium : _fontRegular;
                if (_tutKeyGroup[i] != null) _tutKeyGroup[i].alpha = done ? 0.42f : (active ? 1f : 0.65f);
            }
        }

        private static IEnumerator FadeCanvasGroup(CanvasGroup group, float from, float to, float duration)
        {
            if (group == null) yield break;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / duration));
                yield return null;
            }
            group.alpha = to;
        }

        private void HandleDrainChanged(float normalizedHealth, bool inFog)
        {
            _currentDrainNormalized = normalizedHealth;
            _currentlyInFog = inFog;
        }

        private void UpdateFogVignette()
        {
            if (_fogVignetteImage == null) return;
            float damage = 1f - _currentDrainNormalized;
            float pulse = _currentlyInFog ? (0.16f + 0.12f * Mathf.Sin(Time.time * 7.5f)) : 0f;
            float targetAlpha = Mathf.Clamp01(damage * 0.88f + pulse);
            Color c = Color.Lerp(ArtPalette.UiVignetteFogLight, ArtPalette.UiVignetteFogDeep, damage * 0.75f);
            c.a = targetAlpha;
            _fogVignetteImage.color = Color.Lerp(_fogVignetteImage.color, c, Time.deltaTime * 8f);

            var pc = GameLoopManager.Instance?.Player;
            if (pc != null)
            {
                float shake = _currentlyInFog ? Mathf.Lerp(0.004f, 0.018f, damage) : 0f;
                pc.SetFogDrainShake(shake);
            }
        }

        private void UpdateFlashlightHint()
        {
            if (_flashlightHintGroup == null) return;
            var glm = GameLoopManager.Instance;
            if (glm == null || glm.IsInMainMenu || glm.Flashlight == null)
            {
                _flashlightHintGroup.alpha = 0f;
                return;
            }
            bool isOn = glm.Flashlight.IsOn;
            if (_flashPrevOn && !isOn)
            {
                _flashTurnedOffTime = Time.time;
            }
            _flashPrevOn = isOn;

            // Show briefly for 1.0s right after turning flashlight OFF, then auto-hide cleanly!
            bool shouldShow = !isOn && (Time.time - _flashTurnedOffTime) < 1.0f;
            float speed = shouldShow ? 8f : 4f;
            _flashlightHintGroup.alpha = Mathf.MoveTowards(_flashlightHintGroup.alpha, shouldShow ? 0.90f : 0f, Time.deltaTime * speed);
        }

        private void HandlePhaseChanged(FloorPhase phase)
        {
            if (phase == FloorPhase.Riding)
            {
                if (_promptCapsule != null) _promptCapsule.SetActive(false);
                return;
            }
            if (phase != FloorPhase.Escaped && phase != FloorPhase.Dead) return;
            if (_endScreenRoot == null) return;

            _endScreenRoot.SetActive(true);
            if (_promptCapsule != null) _promptCapsule.SetActive(false);
            if (_reticle != null) _reticle.enabled = false;

            var glm = GameLoopManager.Instance;
            bool hideNum = glm?.CurrentFloor != null && (glm.CurrentFloor.useWildcardQuestionPanel || glm.CurrentFloor.floorId == "lobby_return");
            string floorTag = hideNum ? "?" : (glm?.CurrentFloor != null ? $"Floor {glm.CurrentFloor.floorDisplayCode}" : "?");
            float totalRun = glm != null ? glm.TotalRunTime : 0f;
            int mins = Mathf.FloorToInt(totalRun / 60f);
            int secs = Mathf.FloorToInt(totalRun % 60f);

            if (phase == FloorPhase.Escaped)
            {
                _endWindowTitleText.text = $"System Notice  —  {floorTag}";
                _endWindowDot.color = AquaLight;
                _endOrbImage.sprite = AeroUiSprites.OrbAqua;
                _endOrbGlyph.sprite = AeroUiSprites.CheckGlyph;
                _endTitleText.text = "Shift Complete";
                _endSubtitleText.text = "—";
                _endStatsText.text = $"{glm?.SwitchedOffCount ?? 0} / {glm?.TotalSwitches ?? 0} Switches   ·   {mins:00}:{secs:00}";
                _endPrimaryBtnLabel.text = "Replay";
            }
            else
            {
                _endWindowTitleText.text = $"System Notice  —  {floorTag}";
                _endWindowDot.color = RustBrick;
                _endOrbImage.sprite = AeroUiSprites.OrbRust;
                _endOrbGlyph.sprite = AeroUiSprites.ExclamGlyph;
                _endTitleText.text = "Signal Lost";
                _endSubtitleText.text = glm != null ? glm.LastDeathReason : "The fog reached you first.";
                _endStatsText.text = $"{glm?.SwitchedOffCount ?? 0} / {glm?.TotalSwitches ?? 0} Switches   ·   {mins:00}:{secs:00}";
                _endPrimaryBtnLabel.text = "Retry";
            }
        }

        // =====================================================================
        // UI CONSTRUCTION (1920x1080 Reference — Aero Satin v2)
        // =====================================================================
        private void BuildUI()
        {
            // Defensive cleanup in case an older canvas was left attached in the scene
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var ch = transform.GetChild(i);
                if (ch.name == "CoreLoopHUD_Canvas")
                    Destroy(ch.gameObject);
            }

            var canvasGo = new GameObject("CoreLoopHUD_Canvas");
            canvasGo.transform.SetParent(transform, false);

            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 50;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            // Gameplay HUD layer
            _gameplayHudRoot = new GameObject("GameplayHUD", typeof(RectTransform));
            _gameplayHudRoot.transform.SetParent(canvasGo.transform, false);
            StretchFull(_gameplayHudRoot.GetComponent<RectTransform>());

            BuildGameplayHud(_gameplayHudRoot.transform);
            BuildActOverlay(canvasGo.transform);
            BuildEndScreen(canvasGo.transform);
            BuildScreenFade(canvasGo.transform);
            BuildMainMenu(canvasGo.transform);
            BuildPauseMenu(canvasGo.transform);
            BuildOptionsWindow(canvasGo.transform);
            BuildRecordingsWindow(canvasGo.transform);
        }

        private void BuildScreenFade(Transform parent)
        {
            var fadeGo = new GameObject("ScreenFade", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            fadeGo.transform.SetParent(parent, false);
            var img = fadeGo.GetComponent<Image>();
            img.color = new Color(0.03f, 0.04f, 0.05f, 1f);
            img.raycastTarget = true;
            StretchFull(img.rectTransform);
            _screenFadeGroup = fadeGo.GetComponent<CanvasGroup>();
            _screenFadeGroup.alpha = 0f;
            _screenFadeGroup.blocksRaycasts = false;

            var whiteGo = new GameObject("WhiteFlashFade", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            whiteGo.transform.SetParent(parent, false);
            var wImg = whiteGo.GetComponent<Image>();
            wImg.color = Color.white;
            wImg.raycastTarget = false;
            StretchFull(wImg.rectTransform);
            _whiteFlashGroup = whiteGo.GetComponent<CanvasGroup>();
            _whiteFlashGroup.alpha = 0f;
            _whiteFlashGroup.blocksRaycasts = false;
        }

        private void BuildMainMenu(Transform parent)
        {
            _mainMenuRoot = new GameObject("MainMenu", typeof(RectTransform));
            _mainMenuRoot.transform.SetParent(parent, false);
            StretchFull(_mainMenuRoot.GetComponent<RectTransform>());

            // Soft muted vignette (zero heavy black box — keeps dead-center live 3D Elevator clear!)
            var vig = CreateImg("MenuScrim", _mainMenuRoot.transform, AeroUiSprites.ScrimVertical, false);
            StretchFull(vig.rectTransform);
            vig.raycastTarget = false;

            // Airy PSP/XMB Title floating cleanly inside dark ceiling strip above Elevator transom
            var title = CreateTxt("TitleMain", _mainMenuRoot.transform, "All of the Lights", _fontLight, 74, WarmPlaster, TextAnchor.MiddleCenter);
            SetAnchorTopCenter(title.rectTransform, 0f, -44f, 820f, 92f);
            var sub = CreateTxt("TitleSub", _mainMenuRoot.transform, "Building B  ·  Night Shift", _fontRegular, 17, MutedPlaster, TextAnchor.MiddleCenter);
            SetAnchorTopCenter(sub.rectTransform, 0f, -124f, 480f, 28f);

            // LEFT FROSTED WIN7 MENU WINDOW (matches user's exact example position x=169, y=398!)
            var card = CreateImg("LeftAeroMenu", _mainMenuRoot.transform, AeroUiSprites.GlassPanel, true);
            card.rectTransform.anchorMin = new Vector2(0f, 1f);
            card.rectTransform.anchorMax = new Vector2(0f, 1f);
            card.rectTransform.pivot = new Vector2(0f, 1f);
            card.rectTransform.anchoredPosition = new Vector2(169f, -392f);
            card.rectTransform.sizeDelta = new Vector2(344f, 294f);
            card.raycastTarget = true;

            // Win7 frosted header strip ("Floor L")
            var hBar = CreateImg("MenuHeader", card.transform, AeroUiSprites.GlassHeaderBar, true);
            hBar.rectTransform.anchorMin = new Vector2(0f, 1f);
            hBar.rectTransform.anchorMax = new Vector2(1f, 1f);
            hBar.rectTransform.pivot = new Vector2(0.5f, 1f);
            hBar.rectTransform.anchoredPosition = Vector2.zero;
            hBar.rectTransform.sizeDelta = new Vector2(0f, 38f);
            hBar.raycastTarget = false;

            var hDot = CreateImg("Dot", hBar.transform, AeroUiSprites.SoftCircle, false);
            hDot.color = AquaLight;
            hDot.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            hDot.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            hDot.rectTransform.anchoredPosition = new Vector2(20f, 0f);
            hDot.rectTransform.sizeDelta = new Vector2(8f, 8f);
            hDot.raycastTarget = false;

            var hLbl = CreateTxt("HeaderLabel", hBar.transform, "Floor L", _fontMedium, 13, WarmPlaster, TextAnchor.MiddleLeft);
            hLbl.rectTransform.anchorMin = new Vector2(0f, 0f);
            hLbl.rectTransform.anchorMax = new Vector2(1f, 1f);
            hLbl.rectTransform.offsetMin = new Vector2(34f, 0f);
            hLbl.rectTransform.offsetMax = new Vector2(-14f, 0f);

            // Stacked vertical Aero Satin buttons
            var playBtn = CreateAeroButton("PlayButton", card.transform, "Play", isPrimary: true, withOrb: true, yTop: -56f, width: 308f, height: 52f);
            _playButtonLabel = playBtn.transform.Find("Label")?.GetComponent<Text>();
            playBtn.onClick.AddListener(HandlePlayOrNewShiftClicked);

            _continueButton = CreateAeroButton("ContinueButton", card.transform, "Continue", isPrimary: false, withOrb: false, yTop: -120f, width: 308f, height: 46f);
            _continueButton.gameObject.AddComponent<CanvasGroup>();
            _continueButton.onClick.AddListener(() => GameLoopManager.Instance?.ContinueFromMenu());

            // Spoiler-free right-aligned checkpoint badge inside Continue pill ("Floor 03", "Act IV", etc.)
            var contLbl = _continueButton.transform.Find("Label")?.GetComponent<Text>();
            if (contLbl != null)
            {
                contLbl.alignment = TextAnchor.MiddleLeft;
                contLbl.rectTransform.offsetMin = new Vector2(22f, 0f);
                contLbl.rectTransform.offsetMax = new Vector2(-112f, 0f);
            }
            _continueBadgeText = CreateTxt("ContinueBadge", _continueButton.transform, "", _fontMedium, 12, AquaLight, TextAnchor.MiddleRight);
            StretchFull(_continueBadgeText.rectTransform);
            _continueBadgeText.rectTransform.offsetMin = new Vector2(130f, 0f);
            _continueBadgeText.rectTransform.offsetMax = new Vector2(-18f, 0f);
            _continueBadgeText.gameObject.SetActive(false);

            var optBtn = CreateAeroButton("OptionsButton", card.transform, "Options", isPrimary: false, withOrb: false, yTop: -177f, width: 308f, height: 46f);
            optBtn.onClick.AddListener(ToggleOptionsWindow);

            var quitBtn = CreateAeroButton("QuitButton", card.transform, "Quit", isPrimary: false, withOrb: false, yTop: -234f, width: 308f, height: 46f);
            quitBtn.onClick.AddListener(QuitGame);

            // Subtle corner footnotes
            var fL = CreateTxt("FootL", _mainMenuRoot.transform, "Headphones recommended.", _fontRegular, 14, MutedPlaster, TextAnchor.LowerLeft);
            fL.rectTransform.anchorMin = new Vector2(0f, 0f); fL.rectTransform.anchorMax = new Vector2(0f, 0f);
            fL.rectTransform.pivot = new Vector2(0f, 0f); fL.rectTransform.anchoredPosition = new Vector2(80f, 36f);
            fL.rectTransform.sizeDelta = new Vector2(320f, 24f);

            var fR = CreateTxt("FootR", _mainMenuRoot.transform, "v0.9.9", _fontRegular, 14, DimPlaster, TextAnchor.LowerRight);
            fR.rectTransform.anchorMin = new Vector2(1f, 0f); fR.rectTransform.anchorMax = new Vector2(1f, 0f);
            fR.rectTransform.pivot = new Vector2(1f, 0f); fR.rectTransform.anchoredPosition = new Vector2(-80f, 36f);
            fR.rectTransform.sizeDelta = new Vector2(160f, 24f);

            BuildNewShiftConfirmDialog(_mainMenuRoot.transform);
            _mainMenuRoot.SetActive(false);
        }

        private void HandlePlayOrNewShiftClicked()
        {
            var glm = GameLoopManager.Instance;
            if (glm == null) return;
            if (glm.HasSavedProgress && _newShiftConfirmDialog != null)
            {
                if (_optionsWindow != null) _optionsWindow.SetActive(false);
                _newShiftConfirmDialog.SetActive(true);
            }
            else
            {
                glm.StartFromMenu();
            }
        }

        private void BuildNewShiftConfirmDialog(Transform parent)
        {
            _newShiftConfirmDialog = new GameObject("NewShiftConfirmDialog", typeof(RectTransform));
            _newShiftConfirmDialog.transform.SetParent(parent, false);
            StretchFull(_newShiftConfirmDialog.GetComponent<RectTransform>());

            var dim = CreateImg("ConfirmDim", _newShiftConfirmDialog.transform, AeroUiSprites.ScrimLose, false);
            StretchFull(dim.rectTransform);
            dim.color = new Color(0.04f, 0.05f, 0.06f, 0.58f);
            dim.raycastTarget = true;

            var win = CreateImg("ConfirmWin", _newShiftConfirmDialog.transform, AeroUiSprites.GlassPanel, true);
            win.rectTransform.anchorMin = new Vector2(0.5f, 0.5f); win.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            win.rectTransform.sizeDelta = new Vector2(490f, 236f);
            win.raycastTarget = true;

            var tb = CreateImg("TitleBar", win.transform, AeroUiSprites.GlassHeaderBar, true);
            tb.rectTransform.anchorMin = new Vector2(0f, 1f); tb.rectTransform.anchorMax = new Vector2(1f, 1f);
            tb.rectTransform.pivot = new Vector2(0.5f, 1f); tb.rectTransform.anchoredPosition = Vector2.zero;
            tb.rectTransform.sizeDelta = new Vector2(0f, 38f);
            var dot = CreateImg("Dot", tb.transform, AeroUiSprites.SoftCircle, false);
            dot.color = PatinaBrass;
            dot.rectTransform.anchorMin = new Vector2(0f, 0.5f); dot.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            dot.rectTransform.anchoredPosition = new Vector2(18f, 0f); dot.rectTransform.sizeDelta = new Vector2(8f, 8f);
            var tl = CreateTxt("Title", tb.transform, "New Shift", _fontMedium, 13, WarmPlaster, TextAnchor.MiddleLeft);
            StretchFull(tl.rectTransform); tl.rectTransform.offsetMin = new Vector2(34f, 0f); tl.rectTransform.offsetMax = new Vector2(-14f, 0f);

            var body = CreateTxt("Body", win.transform, "Start a new shift from Hotel Lobby?", _fontMedium, 20, WarmPlaster, TextAnchor.MiddleLeft);
            body.rectTransform.anchorMin = new Vector2(0f, 0.5f); body.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            body.rectTransform.offsetMin = new Vector2(28f, 12f); body.rectTransform.offsetMax = new Vector2(-28f, 48f);

            var note = CreateTxt("Note", win.transform, "Your current checkpoint will be overwritten.", _fontRegular, 14, MutedPlaster, TextAnchor.UpperLeft);
            note.rectTransform.anchorMin = new Vector2(0f, 0.5f); note.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            note.rectTransform.offsetMin = new Vector2(28f, -20f); note.rectTransform.offsetMax = new Vector2(-28f, 8f);

            var foot = CreateImg("Footer", win.transform, AeroUiSprites.GlassFooterBar, true);
            foot.rectTransform.anchorMin = new Vector2(0f, 0f); foot.rectTransform.anchorMax = new Vector2(1f, 0f);
            foot.rectTransform.pivot = new Vector2(0.5f, 0f); foot.rectTransform.anchoredPosition = Vector2.zero;
            foot.rectTransform.sizeDelta = new Vector2(0f, 68f);

            var cancelBtn = CreateFooterButton("CancelBtn", foot.transform, "Cancel", false, -186f, 124f, out _);
            cancelBtn.onClick.AddListener(() => _newShiftConfirmDialog.SetActive(false));

            var confirmBtn = CreateFooterButton("ConfirmBtn", foot.transform, "Start Fresh", true, -24f, 148f, out _);
            confirmBtn.onClick.AddListener(() =>
            {
                _newShiftConfirmDialog.SetActive(false);
                GameLoopManager.Instance?.StartFromMenu();
            });

            _newShiftConfirmDialog.SetActive(false);
        }

        private void ToggleOptionsWindow()
        {
            if (_optionsWindow == null) return;
            bool next = !_optionsWindow.activeSelf;
            if (!next) _listeningRebindAction = null;
            if (next && _recordingsWindow != null) _recordingsWindow.SetActive(false);
            _optionsWindow.SetActive(next);
            if (next) RefreshOptionsUI();
        }

        private void ToggleRecordingsWindow()
        {
            if (_recordingsWindow == null) return;
            bool next = !_recordingsWindow.activeSelf;
            if (next && _optionsWindow != null)
            {
                _listeningRebindAction = null;
                _optionsWindow.SetActive(false);
            }
            _recordingsWindow.SetActive(next);
            if (next) RefreshRecordingsUI();
        }

        private void BuildPauseMenu(Transform parent)
        {
            _pauseMenuRoot = new GameObject("PauseMenu", typeof(RectTransform));
            _pauseMenuRoot.transform.SetParent(parent, false);
            StretchFull(_pauseMenuRoot.GetComponent<RectTransform>());

            // Dark translucent scrim keeping 3D scene softly visible behind frosted Aero glass
            var dim = CreateImg("PauseDim", _pauseMenuRoot.transform, AeroUiSprites.ScrimVertical, false);
            StretchFull(dim.rectTransform);
            dim.color = new Color(0.05f, 0.07f, 0.09f, 0.62f);
            dim.raycastTarget = true;

            // Left frosted Aero Satin Pause Window (exact match to Main Menu card!)
            var card = CreateImg("LeftPauseMenu", _pauseMenuRoot.transform, AeroUiSprites.GlassPanel, true);
            card.rectTransform.anchorMin = new Vector2(0f, 1f);
            card.rectTransform.anchorMax = new Vector2(0f, 1f);
            card.rectTransform.pivot = new Vector2(0f, 1f);
            card.rectTransform.anchoredPosition = new Vector2(169f, -312f);
            card.rectTransform.sizeDelta = new Vector2(344f, 413f);
            card.raycastTarget = true;

            // Win7 frosted header strip ("Paused" — zero floor numbers or spoilers!)
            var hBar = CreateImg("PauseHeader", card.transform, AeroUiSprites.GlassHeaderBar, true);
            hBar.rectTransform.anchorMin = new Vector2(0f, 1f);
            hBar.rectTransform.anchorMax = new Vector2(1f, 1f);
            hBar.rectTransform.pivot = new Vector2(0.5f, 1f);
            hBar.rectTransform.anchoredPosition = Vector2.zero;
            hBar.rectTransform.sizeDelta = new Vector2(0f, 38f);
            hBar.raycastTarget = false;

            var hDot = CreateImg("Dot", hBar.transform, AeroUiSprites.SoftCircle, false);
            hDot.color = AquaLight;
            hDot.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            hDot.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            hDot.rectTransform.anchoredPosition = new Vector2(20f, 0f);
            hDot.rectTransform.sizeDelta = new Vector2(8f, 8f);
            hDot.raycastTarget = false;

            var hLbl = CreateTxt("HeaderLabel", hBar.transform, "Paused", _fontMedium, 13, WarmPlaster, TextAnchor.MiddleLeft);
            hLbl.rectTransform.anchorMin = new Vector2(0f, 0f);
            hLbl.rectTransform.anchorMax = new Vector2(1f, 1f);
            hLbl.rectTransform.offsetMin = new Vector2(34f, 0f);
            hLbl.rectTransform.offsetMax = new Vector2(-14f, 0f);

            var resumeBtn = CreateAeroButton("ResumeButton", card.transform, "Resume", isPrimary: true, withOrb: true, yTop: -56f, width: 308f, height: 52f);
            resumeBtn.onClick.AddListener(() => SetPaused(false));

            var recBtn = CreateAeroButton("PauseRecordingsButton", card.transform, "Recordings", isPrimary: false, withOrb: false, yTop: -120f, width: 308f, height: 46f);
            recBtn.onClick.AddListener(ToggleRecordingsWindow);
            var recLbl = recBtn.transform.Find("Label")?.GetComponent<Text>();
            if (recLbl != null)
            {
                recLbl.alignment = TextAnchor.MiddleLeft;
                recLbl.rectTransform.offsetMin = new Vector2(22f, 0f);
                recLbl.rectTransform.offsetMax = new Vector2(-92f, 0f);
            }
            _recordingsBadgeText = CreateTxt("RecBadge", recBtn.transform, "0 / 0", _fontMedium, 12, AquaLight, TextAnchor.MiddleRight);
            StretchFull(_recordingsBadgeText.rectTransform);
            _recordingsBadgeText.rectTransform.offsetMin = new Vector2(180f, 0f);
            _recordingsBadgeText.rectTransform.offsetMax = new Vector2(-18f, 0f);

            var optBtn = CreateAeroButton("PauseOptionsButton", card.transform, "Options", isPrimary: false, withOrb: false, yTop: -177f, width: 308f, height: 46f);
            optBtn.onClick.AddListener(ToggleOptionsWindow);

            var restartBtn = CreateAeroButton("RestartFloorButton", card.transform, "Restart Floor", isPrimary: false, withOrb: false, yTop: -234f, width: 308f, height: 46f);
            restartBtn.onClick.AddListener(() =>
            {
                SetPaused(false);
                GameLoopManager.Instance?.RetryCurrentFloor();
            });

            var menuBtn = CreateAeroButton("ReturnMenuButton", card.transform, "Main Menu", isPrimary: false, withOrb: false, yTop: -291f, width: 308f, height: 46f);
            menuBtn.onClick.AddListener(() =>
            {
                SetPaused(false);
                GameLoopManager.Instance?.ReturnToMainMenu();
            });

            var quitBtn = CreateAeroButton("PauseQuitButton", card.transform, "Quit", isPrimary: false, withOrb: false, yTop: -348f, width: 308f, height: 46f);
            quitBtn.onClick.AddListener(QuitGame);

            var escHint = CreateTxt("EscHint", _pauseMenuRoot.transform, "Press Esc to resume", _fontRegular, 14, MutedPlaster, TextAnchor.LowerLeft);
            _pauseEscHintText = escHint;
            escHint.rectTransform.anchorMin = new Vector2(0f, 0f); escHint.rectTransform.anchorMax = new Vector2(0f, 0f);
            escHint.rectTransform.pivot = new Vector2(0f, 0f); escHint.rectTransform.anchoredPosition = new Vector2(80f, 36f);
            escHint.rectTransform.sizeDelta = new Vector2(320f, 24f);

            _pauseMenuRoot.SetActive(false);
        }

        private void BuildOptionsWindow(Transform parent)
        {
            var win = CreateImg("OptionsWindow", parent, AeroUiSprites.GlassPanel, true);
            _optionsWindow = win.gameObject;
            win.rectTransform.anchorMin = new Vector2(0f, 1f);
            win.rectTransform.anchorMax = new Vector2(0f, 1f);
            win.rectTransform.pivot = new Vector2(0f, 1f);
            win.rectTransform.anchoredPosition = new Vector2(540f, -238f);
            win.rectTransform.sizeDelta = new Vector2(536f, 566f);
            win.raycastTarget = true;

            // Header bar
            var hb = CreateImg("OptHeader", win.transform, AeroUiSprites.GlassHeaderBar, true);
            hb.rectTransform.anchorMin = new Vector2(0f, 1f); hb.rectTransform.anchorMax = new Vector2(1f, 1f);
            hb.rectTransform.pivot = new Vector2(0.5f, 1f);
            hb.rectTransform.anchoredPosition = Vector2.zero;
            hb.rectTransform.sizeDelta = new Vector2(0f, 38f);

            var hDot = CreateImg("OptDot", hb.transform, AeroUiSprites.SoftCircle, false);
            hDot.color = AquaLight;
            hDot.rectTransform.anchorMin = new Vector2(0f, 0.5f); hDot.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            hDot.rectTransform.anchoredPosition = new Vector2(20f, 0f); hDot.rectTransform.sizeDelta = new Vector2(8f, 8f);

            var hl = CreateTxt("OptTitle", hb.transform, "Options", _fontMedium, 13, WarmPlaster, TextAnchor.MiddleLeft);
            StretchFull(hl.rectTransform); hl.rectTransform.offsetMin = new Vector2(34f, 0f); hl.rectTransform.offsetMax = new Vector2(-18f, 0f);

            // 4 Aero Tab Pills (Graphics | Audio | Controls | Comfort)
            string[] tabNames = { "Graphics", "Audio", "Controls", "Comfort" };
            _optionsTabPages = new GameObject[4];
            _optionsTabImages = new Image[4];
            _optionsTabLabels = new Text[4];

            float tabW = 118f;
            float tabGap = 8f;
            float tabStartX = 20f;
            for (int i = 0; i < 4; i++)
            {
                int tabIdx = i;
                var tImg = CreateImg($"Tab_{tabNames[i]}", win.transform, i == 0 ? AeroUiSprites.PlayPillActive : AeroUiSprites.PillIdle, true);
                tImg.rectTransform.anchorMin = new Vector2(0f, 1f); tImg.rectTransform.anchorMax = new Vector2(0f, 1f);
                tImg.rectTransform.pivot = new Vector2(0f, 1f);
                tImg.rectTransform.anchoredPosition = new Vector2(tabStartX + i * (tabW + tabGap), -50f);
                tImg.rectTransform.sizeDelta = new Vector2(tabW, 34f);
                tImg.raycastTarget = true;

                var tBtn = tImg.gameObject.AddComponent<Button>();
                tBtn.targetGraphic = tImg;
                tBtn.onClick.AddListener(() => SelectOptionsTab(tabIdx));

                var tLbl = CreateTxt("Label", tImg.transform, tabNames[i], _fontMedium, 13, i == 0 ? WarmPlaster : MutedPlaster, TextAnchor.MiddleCenter);
                StretchFull(tLbl.rectTransform);

                _optionsTabImages[i] = tImg;
                _optionsTabLabels[i] = tLbl;

                var page = new GameObject($"Page_{tabNames[i]}", typeof(RectTransform));
                page.transform.SetParent(win.transform, false);
                var prt = page.GetComponent<RectTransform>();
                prt.anchorMin = new Vector2(0f, 0f); prt.anchorMax = new Vector2(1f, 1f);
                prt.offsetMin = new Vector2(0f, 68f); prt.offsetMax = new Vector2(0f, -94f);
                page.SetActive(i == 0);
                _optionsTabPages[i] = page;
            }

            BuildGraphicsTab(_optionsTabPages[0].transform);
            BuildAudioTab(_optionsTabPages[1].transform);
            BuildControlsTab(_optionsTabPages[2].transform);
            BuildComfortTab(_optionsTabPages[3].transform);

            // Footer bar (Reset | Close)
            var foot = CreateImg("OptFooter", win.transform, AeroUiSprites.GlassFooterBar, true);
            foot.rectTransform.anchorMin = new Vector2(0f, 0f); foot.rectTransform.anchorMax = new Vector2(1f, 0f);
            foot.rectTransform.pivot = new Vector2(0.5f, 0f);
            foot.rectTransform.anchoredPosition = Vector2.zero;
            foot.rectTransform.sizeDelta = new Vector2(0f, 64f);

            var resetBtn = CreateFooterButton("ResetDefaultsBtn", foot.transform, "Reset", false, -178f, 118f, out _);
            resetBtn.onClick.AddListener(() =>
            {
                GameSettingsManager.EnsureInstance().ResetToDefaults();
                RefreshOptionsUI();
            });

            var closeBtn = CreateFooterButton("CloseOptionsBtn", foot.transform, "Close", true, -20f, 142f, out _);
            closeBtn.onClick.AddListener(() => _optionsWindow.SetActive(false));

            RefreshOptionsUI();
            _optionsWindow.SetActive(false);
            BuildRestartApiConfirmDialog(parent);
        }

        private void BuildRestartApiConfirmDialog(Transform parent)
        {
            _restartApiConfirmDialog = new GameObject("RestartApiConfirmDialog", typeof(RectTransform));
            _restartApiConfirmDialog.transform.SetParent(parent, false);
            StretchFull(_restartApiConfirmDialog.GetComponent<RectTransform>());

            var dim = CreateImg("ApiConfirmDim", _restartApiConfirmDialog.transform, AeroUiSprites.ScrimLose, false);
            StretchFull(dim.rectTransform);
            dim.color = new Color(0.04f, 0.05f, 0.06f, 0.62f);
            dim.raycastTarget = true;

            var win = CreateImg("ApiConfirmWin", _restartApiConfirmDialog.transform, AeroUiSprites.GlassPanel, true);
            win.rectTransform.anchorMin = new Vector2(0.5f, 0.5f); win.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            win.rectTransform.sizeDelta = new Vector2(510f, 240f);
            win.raycastTarget = true;

            var tb = CreateImg("TitleBar", win.transform, AeroUiSprites.GlassHeaderBar, true);
            tb.rectTransform.anchorMin = new Vector2(0f, 1f); tb.rectTransform.anchorMax = new Vector2(1f, 1f);
            tb.rectTransform.pivot = new Vector2(0.5f, 1f); tb.rectTransform.anchoredPosition = Vector2.zero;
            tb.rectTransform.sizeDelta = new Vector2(0f, 38f);
            var dot = CreateImg("Dot", tb.transform, AeroUiSprites.SoftCircle, false);
            dot.color = AquaLight;
            dot.rectTransform.anchorMin = new Vector2(0f, 0.5f); dot.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            dot.rectTransform.anchoredPosition = new Vector2(18f, 0f); dot.rectTransform.sizeDelta = new Vector2(8f, 8f);
            var tl = CreateTxt("Title", tb.transform, "Restart Required", _fontMedium, 13, WarmPlaster, TextAnchor.MiddleLeft);
            StretchFull(tl.rectTransform); tl.rectTransform.offsetMin = new Vector2(34f, 0f); tl.rectTransform.offsetMax = new Vector2(-14f, 0f);

            _restartApiBodyText = CreateTxt("Body", win.transform, "Restart now to switch Graphics API?", _fontMedium, 19, WarmPlaster, TextAnchor.MiddleLeft);
            _restartApiBodyText.rectTransform.anchorMin = new Vector2(0f, 0.5f); _restartApiBodyText.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            _restartApiBodyText.rectTransform.offsetMin = new Vector2(28f, 12f); _restartApiBodyText.rectTransform.offsetMax = new Vector2(-28f, 48f);

            var note = CreateTxt("Note", win.transform, "Changing DirectX version requires restarting the game. Your progress is saved.", _fontRegular, 13, MutedPlaster, TextAnchor.UpperLeft);
            note.rectTransform.anchorMin = new Vector2(0f, 0.5f); note.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            note.rectTransform.offsetMin = new Vector2(28f, -24f); note.rectTransform.offsetMax = new Vector2(-28f, 8f);

            var foot = CreateImg("Footer", win.transform, AeroUiSprites.GlassFooterBar, true);
            foot.rectTransform.anchorMin = new Vector2(0f, 0f); foot.rectTransform.anchorMax = new Vector2(1f, 0f);
            foot.rectTransform.pivot = new Vector2(0.5f, 0f); foot.rectTransform.anchoredPosition = Vector2.zero;
            foot.rectTransform.sizeDelta = new Vector2(0f, 68f);

            var laterBtn = CreateFooterButton("LaterBtn", foot.transform, "Later", false, -186f, 124f, out _);
            laterBtn.onClick.AddListener(() => _restartApiConfirmDialog.SetActive(false));

            var restartBtn = CreateFooterButton("RestartNowBtn", foot.transform, "Restart Now", true, -24f, 148f, out _);
            restartBtn.onClick.AddListener(() =>
            {
                _restartApiConfirmDialog.SetActive(false);
                GameSettingsManager.EnsureInstance().RestartWithPreferredGraphicsApi();
            });

            _restartApiConfirmDialog.SetActive(false);
        }

        private void PromptGraphicsApiRestartIfNeeded()
        {
            var gm = GameSettingsManager.EnsureInstance();
            if (!gm.IsGraphicsApiRestartPending || _restartApiConfirmDialog == null) return;
            if (_restartApiBodyText != null)
                _restartApiBodyText.text = $"Restart now to switch to {GameSettingsManager.GetGraphicsApiLabel(gm.GraphicsApiIndex)}?";
            _restartApiConfirmDialog.transform.SetAsLastSibling();
            _restartApiConfirmDialog.SetActive(true);
            FocusFirstSelectable(_restartApiConfirmDialog);
        }

        private void SelectOptionsTab(int idx)
        {
            _listeningRebindAction = null;
            _activeOptionsTab = Mathf.Clamp(idx, 0, 3);
            for (int i = 0; i < 4; i++)
            {
                bool active = i == _activeOptionsTab;
                if (_optionsTabPages[i] != null) _optionsTabPages[i].SetActive(active);
                if (_optionsTabImages[i] != null) _optionsTabImages[i].sprite = active ? AeroUiSprites.PlayPillActive : AeroUiSprites.PillIdle;
                if (_optionsTabLabels[i] != null) _optionsTabLabels[i].color = active ? WarmPlaster : MutedPlaster;
            }
            RefreshOptionsUI();
        }

        private void BuildGraphicsTab(Transform page)
        {
            var s = GameSettingsManager.EnsureInstance();

            // Quality segmented selector: Low | Recommended
            var qLbl = CreateTxt("QualityLbl", page, "Quality", _fontRegular, 14, WarmPlaster, TextAnchor.UpperLeft);
            qLbl.rectTransform.anchorMin = new Vector2(0f, 1f); qLbl.rectTransform.anchorMax = new Vector2(1f, 1f);
            qLbl.rectTransform.pivot = new Vector2(0.5f, 1f); qLbl.rectTransform.anchoredPosition = new Vector2(0f, -8f);
            qLbl.rectTransform.offsetMin = new Vector2(22f, qLbl.rectTransform.offsetMin.y);
            qLbl.rectTransform.offsetMax = new Vector2(-22f, qLbl.rectTransform.offsetMax.y);
            qLbl.rectTransform.sizeDelta = new Vector2(qLbl.rectTransform.sizeDelta.x, 22f);

            string[] tierNames = { "Low", "Recommended" };
            _qualityTierImages = new Image[2];
            _qualityTierLabels = new Text[2];
            float qW = 241f;
            float qGap = 10f;
            for (int i = 0; i < 2; i++)
            {
                int tierIdx = i;
                var img = CreateImg($"Tier_{tierNames[i]}", page, AeroUiSprites.PillIdle, true);
                img.rectTransform.anchorMin = new Vector2(0f, 1f); img.rectTransform.anchorMax = new Vector2(0f, 1f);
                img.rectTransform.pivot = new Vector2(0f, 1f);
                img.rectTransform.anchoredPosition = new Vector2(22f + i * (qW + qGap), -34f);
                img.rectTransform.sizeDelta = new Vector2(qW, 34f);
                img.raycastTarget = true;

                var btn = img.gameObject.AddComponent<Button>();
                btn.targetGraphic = img;
                btn.onClick.AddListener(() =>
                {
                    GameSettingsManager.EnsureInstance().SetQualityTier((GraphicsQualityTier)tierIdx);
                    RefreshOptionsUI();
                });

                var tl = CreateTxt("Lbl", img.transform, tierNames[i], _fontMedium, 13, WarmPlaster, TextAnchor.MiddleCenter);
                StretchFull(tl.rectTransform);
                _qualityTierImages[i] = img;
                _qualityTierLabels[i] = tl;
            }

            _qualityDescText = CreateTxt("QualityDesc", page, GameSettingsManager.GetTierDescription(s.QualityTier), _fontRegular, 12, AquaLight, TextAnchor.UpperLeft);
            _qualityDescText.rectTransform.anchorMin = new Vector2(0f, 1f); _qualityDescText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _qualityDescText.rectTransform.pivot = new Vector2(0.5f, 1f); _qualityDescText.rectTransform.anchoredPosition = new Vector2(0f, -74f);
            _qualityDescText.rectTransform.offsetMin = new Vector2(22f, _qualityDescText.rectTransform.offsetMin.y);
            _qualityDescText.rectTransform.offsetMax = new Vector2(-22f, _qualityDescText.rectTransform.offsetMax.y);
            _qualityDescText.rectTransform.sizeDelta = new Vector2(_qualityDescText.rectTransform.sizeDelta.x, 18f);

            // Display Mode stepper
            _displayModeValText = CreateStepperRow(page, "Display Mode", -106f,
                () => { var gm = GameSettingsManager.EnsureInstance(); gm.SetDisplayMode((gm.DisplayModeIndex + 2) % 3); RefreshOptionsUI(); },
                () => { var gm = GameSettingsManager.EnsureInstance(); gm.SetDisplayMode((gm.DisplayModeIndex + 1) % 3); RefreshOptionsUI(); });

            // Resolution stepper
            _resolutionValText = CreateStepperRow(page, "Resolution", -152f,
                () => { var gm = GameSettingsManager.EnsureInstance(); gm.SetResolution(gm.ResolutionIndex - 1); RefreshOptionsUI(); },
                () => { var gm = GameSettingsManager.EnsureInstance(); gm.SetResolution(gm.ResolutionIndex + 1); RefreshOptionsUI(); });

            // VSync toggle
            _vsyncValText = CreateToggleRow(page, "VSync", -198f, () =>
            {
                var gm = GameSettingsManager.EnsureInstance();
                gm.SetVSync(!gm.VSyncEnabled);
                RefreshOptionsUI();
            }, out _vsyncBtnImage);

            // FPS Limit stepper
            _fpsLimitValText = CreateStepperRow(page, "FPS Limit", -244f,
                () => { var gm = GameSettingsManager.EnsureInstance(); gm.SetFpsLimit(gm.FpsLimitIndex - 1); RefreshOptionsUI(); },
                () => { var gm = GameSettingsManager.EnsureInstance(); gm.SetFpsLimit(gm.FpsLimitIndex + 1); RefreshOptionsUI(); });

            // Brightness slider
            _brightnessValText = CreateSliderRow(page, "Brightness", -294f, -0.5f, 0.5f, s.Brightness, val =>
            {
                GameSettingsManager.EnsureInstance().SetBrightness(val);
                if (_brightnessValText != null) _brightnessValText.text = $"{Mathf.RoundToInt(val * 100f):+0;-0;0}%";
            }, out _brightnessSlider);

            // Graphics API stepper (DirectX 11 default / DirectX 12, prompts Restart Now)
            _graphicsApiValText = CreateStepperRow(page, "Graphics API", -356f,
                () => { var gm = GameSettingsManager.EnsureInstance(); gm.SetGraphicsApi((gm.GraphicsApiIndex + 1) % 2); RefreshOptionsUI(); PromptGraphicsApiRestartIfNeeded(); },
                () => { var gm = GameSettingsManager.EnsureInstance(); gm.SetGraphicsApi((gm.GraphicsApiIndex + 1) % 2); RefreshOptionsUI(); PromptGraphicsApiRestartIfNeeded(); });
        }

        private void BuildAudioTab(Transform page)
        {
            var s = GameSettingsManager.EnsureInstance();

            _volValueText = CreateSliderRow(page, "Master Volume", -16f, 0f, 1f, s.MasterVolume, val =>
            {
                GameSettingsManager.EnsureInstance().SetMasterVolume(val);
                if (_volValueText != null) _volValueText.text = $"{Mathf.RoundToInt(val * 100f)}%";
            }, out _volumeSlider);

            _sfxValueText = CreateSliderRow(page, "SFX Volume", -88f, 0f, 1f, s.SfxVolume, val =>
            {
                GameSettingsManager.EnsureInstance().SetSfxVolume(val);
                if (_sfxValueText != null) _sfxValueText.text = $"{Mathf.RoundToInt(val * 100f)}%";
            }, out _sfxSlider);

            _ambValueText = CreateSliderRow(page, "Ambience Volume", -160f, 0f, 1f, s.AmbienceVolume, val =>
            {
                GameSettingsManager.EnsureInstance().SetAmbienceVolume(val);
                if (_ambValueText != null) _ambValueText.text = $"{Mathf.RoundToInt(val * 100f)}%";
            }, out _ambSlider);
        }

        private void BuildControlsTab(Transform page)
        {
            var s = GameSettingsManager.EnsureInstance();

            _sensValueText = CreateSliderRow(page, "Look Sensitivity", -10f, 0.4f, 2.0f, s.MouseSensitivity, val =>
            {
                GameSettingsManager.EnsureInstance().SetMouseSensitivity(val);
                if (_sensValueText != null) _sensValueText.text = $"{val:F1}x";
            }, out _sensSlider);

            _invertYValText = CreateToggleRow(page, "Invert Y-Axis", -72f, () =>
            {
                var gm = GameSettingsManager.EnsureInstance();
                gm.SetInvertY(!gm.InvertYAxis);
                RefreshOptionsUI();
            }, out _invertYBtnImage);

            _crouchModeValText = CreateToggleRow(page, "Crouch Mode", -114f, () =>
            {
                var gm = GameSettingsManager.EnsureInstance();
                gm.SetCrouchToggle(!gm.CrouchToggle);
                RefreshOptionsUI();
            }, out _crouchModeBtnImage);

            _sprintModeValText = CreateToggleRow(page, "Sprint Mode", -156f, () =>
            {
                var gm = GameSettingsManager.EnsureInstance();
                gm.SetSprintToggle(!gm.SprintToggle);
                RefreshOptionsUI();
            }, out _sprintModeBtnImage);

            // Interactive keybinds card (click Interact / Flashlight / Sprint / Crouch to rebind live)
            var kbCard = CreateImg("KeybindsCard", page, AeroUiSprites.CapsuleFrost, true);
            kbCard.rectTransform.anchorMin = new Vector2(0f, 1f); kbCard.rectTransform.anchorMax = new Vector2(1f, 1f);
            kbCard.rectTransform.pivot = new Vector2(0.5f, 1f);
            kbCard.rectTransform.anchoredPosition = new Vector2(0f, -204f);
            kbCard.rectTransform.offsetMin = new Vector2(22f, kbCard.rectTransform.offsetMin.y);
            kbCard.rectTransform.offsetMax = new Vector2(-22f, kbCard.rectTransform.offsetMax.y);
            kbCard.rectTransform.sizeDelta = new Vector2(kbCard.rectTransform.sizeDelta.x, 188f);

            var kbTitle = CreateTxt("KbTitle", kbCard.transform, "Keybindings", _fontMedium, 12, AquaLight, TextAnchor.UpperLeft);
            kbTitle.rectTransform.anchorMin = new Vector2(0f, 1f); kbTitle.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            kbTitle.rectTransform.pivot = new Vector2(0f, 1f); kbTitle.rectTransform.anchoredPosition = new Vector2(16f, -10f);
            kbTitle.rectTransform.sizeDelta = new Vector2(180f, 18f);

            _rebindHintText = CreateTxt("KbHint", kbCard.transform, "Click a key to rebind", _fontRegular, 11, DimPlaster, TextAnchor.UpperRight);
            _rebindHintText.rectTransform.anchorMin = new Vector2(0.5f, 1f); _rebindHintText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _rebindHintText.rectTransform.pivot = new Vector2(1f, 1f); _rebindHintText.rectTransform.anchoredPosition = new Vector2(-16f, -10f);
            _rebindHintText.rectTransform.sizeDelta = new Vector2(210f, 18f);

            _keybindCapTexts.Clear();
            _keybindCapImages.Clear();

            (ControlAction action, string label, bool rebindable)[] binds =
            {
                (ControlAction.Move,       "Move",       false), (ControlAction.Interact,   "Interact",   true),
                (ControlAction.Sprint,     "Sprint",     true),  (ControlAction.Flashlight, "Flashlight", true),
                (ControlAction.Crouch,     "Crouch",     true),  (ControlAction.Pause,      "Pause",      false)
            };
            for (int i = 0; i < binds.Length; i++)
            {
                var entry = binds[i];
                int col = i % 2;
                int row = i / 2;
                float x = 16f + col * 238f;
                float y = -36f - row * 40f;

                var cap = CreateImg($"KbCap_{entry.action}", kbCard.transform, entry.rebindable ? AeroUiSprites.PillIdle : AeroUiSprites.Keycap, true);
                cap.rectTransform.anchorMin = new Vector2(0f, 1f); cap.rectTransform.anchorMax = new Vector2(0f, 1f);
                cap.rectTransform.pivot = new Vector2(0f, 1f);
                cap.rectTransform.anchoredPosition = new Vector2(x, y);
                cap.rectTransform.sizeDelta = new Vector2(72f, 28f);

                var kt = CreateTxt("K", cap.transform, GameSettingsManager.GetActionPromptLabel(entry.action), _fontSemiBold, 11, entry.rebindable ? WarmPlaster : InkDark, TextAnchor.MiddleCenter);
                StretchFull(kt.rectTransform);
                if (!entry.rebindable)
                {
                    var kSh = kt.GetComponent<Shadow>();
                    if (kSh != null) Destroy(kSh);
                }
                else
                {
                    cap.raycastTarget = true;
                    var btn = cap.gameObject.AddComponent<Button>();
                    btn.targetGraphic = cap;
                    ControlAction captured = entry.action;
                    btn.onClick.AddListener(() =>
                    {
                        _listeningRebindAction = (_listeningRebindAction == captured) ? (ControlAction?)null : captured;
                        RefreshOptionsUI();
                    });
                }

                _keybindCapTexts[entry.action] = kt;
                _keybindCapImages[entry.action] = cap;

                var act = CreateTxt($"KbAct_{entry.action}", kbCard.transform, entry.label, _fontRegular, 13, WarmPlaster, TextAnchor.MiddleLeft);
                act.rectTransform.anchorMin = new Vector2(0f, 1f); act.rectTransform.anchorMax = new Vector2(0f, 1f);
                act.rectTransform.pivot = new Vector2(0f, 1f);
                act.rectTransform.anchoredPosition = new Vector2(x + 82f, y);
                act.rectTransform.sizeDelta = new Vector2(142f, 28f);
            }

            _rebindFooterText = CreateTxt("KbFooter", kbCard.transform, "Defaults: E · F · Shift · Ctrl   ·   Gamepad auto-detected", _fontRegular, 11, DimPlaster, TextAnchor.LowerLeft);
            _rebindFooterText.rectTransform.anchorMin = new Vector2(0f, 0f); _rebindFooterText.rectTransform.anchorMax = new Vector2(1f, 0f);
            _rebindFooterText.rectTransform.pivot = new Vector2(0.5f, 0f); _rebindFooterText.rectTransform.anchoredPosition = new Vector2(0f, 10f);
            _rebindFooterText.rectTransform.offsetMin = new Vector2(16f, _rebindFooterText.rectTransform.offsetMin.y);
            _rebindFooterText.rectTransform.offsetMax = new Vector2(-16f, _rebindFooterText.rectTransform.offsetMax.y);
            _rebindFooterText.rectTransform.sizeDelta = new Vector2(_rebindFooterText.rectTransform.sizeDelta.x, 18f);
        }

        private void BuildComfortTab(Transform page)
        {
            var s = GameSettingsManager.EnsureInstance();

            _reduceFlashValText = CreateToggleRow(page, "Reduce Flash", -16f, () =>
            {
                var gm = GameSettingsManager.EnsureInstance();
                gm.SetReduceFlash(!gm.ReduceFlash);
                RefreshOptionsUI();
            }, out _reduceFlashBtnImage);

            var rfSub = CreateTxt("ReduceFlashSub", page, "Softens bright screen transitions.", _fontRegular, 12, DimPlaster, TextAnchor.UpperLeft);
            rfSub.rectTransform.anchorMin = new Vector2(0f, 1f); rfSub.rectTransform.anchorMax = new Vector2(1f, 1f);
            rfSub.rectTransform.pivot = new Vector2(0.5f, 1f); rfSub.rectTransform.anchoredPosition = new Vector2(0f, -54f);
            rfSub.rectTransform.offsetMin = new Vector2(22f, rfSub.rectTransform.offsetMin.y);
            rfSub.rectTransform.offsetMax = new Vector2(-22f, rfSub.rectTransform.offsetMax.y);
            rfSub.rectTransform.sizeDelta = new Vector2(rfSub.rectTransform.sizeDelta.x, 18f);

            _fovValText = CreateSliderRow(page, "Field of View", -90f, 55f, 80f, s.FieldOfView, val =>
            {
                float rounded = Mathf.Round(val);
                GameSettingsManager.EnsureInstance().SetFieldOfView(rounded);
                if (_fovValText != null) _fovValText.text = $"{rounded:0}°";
            }, out _fovSlider);

            _headBobValText = CreateToggleRow(page, "Head Bob", -168f, () =>
            {
                var gm = GameSettingsManager.EnsureInstance();
                gm.SetHeadBob(!gm.HeadBobEnabled);
                RefreshOptionsUI();
            }, out _headBobBtnImage);
        }

        private Text CreateToggleRow(Transform parent, string label, float yTop, UnityEngine.Events.UnityAction onToggle, out Image btnImg)
        {
            var lbl = CreateTxt(label + "_Lbl", parent, label, _fontRegular, 14, WarmPlaster, TextAnchor.MiddleLeft);
            lbl.rectTransform.anchorMin = new Vector2(0f, 1f); lbl.rectTransform.anchorMax = new Vector2(1f, 1f);
            lbl.rectTransform.pivot = new Vector2(0.5f, 1f); lbl.rectTransform.anchoredPosition = new Vector2(0f, yTop);
            lbl.rectTransform.offsetMin = new Vector2(22f, lbl.rectTransform.offsetMin.y);
            lbl.rectTransform.offsetMax = new Vector2(-150f, lbl.rectTransform.offsetMax.y);
            lbl.rectTransform.sizeDelta = new Vector2(lbl.rectTransform.sizeDelta.x, 34f);

            btnImg = CreateImg(label + "_Toggle", parent, AeroUiSprites.PillIdle, true);
            btnImg.rectTransform.anchorMin = new Vector2(1f, 1f); btnImg.rectTransform.anchorMax = new Vector2(1f, 1f);
            btnImg.rectTransform.pivot = new Vector2(1f, 1f);
            btnImg.rectTransform.anchoredPosition = new Vector2(-22f, yTop);
            btnImg.rectTransform.sizeDelta = new Vector2(114f, 34f);
            btnImg.raycastTarget = true;

            var btn = btnImg.gameObject.AddComponent<Button>();
            btn.targetGraphic = btnImg;
            btn.onClick.AddListener(onToggle);

            var valTxt = CreateTxt("Val", btnImg.transform, "Off", _fontMedium, 13, WarmPlaster, TextAnchor.MiddleCenter);
            StretchFull(valTxt.rectTransform);
            return valTxt;
        }

        private Text CreateStepperRow(Transform parent, string label, float yTop, UnityEngine.Events.UnityAction onPrev, UnityEngine.Events.UnityAction onNext)
        {
            var lbl = CreateTxt(label + "_Lbl", parent, label, _fontRegular, 14, WarmPlaster, TextAnchor.MiddleLeft);
            lbl.rectTransform.anchorMin = new Vector2(0f, 1f); lbl.rectTransform.anchorMax = new Vector2(1f, 1f);
            lbl.rectTransform.pivot = new Vector2(0.5f, 1f); lbl.rectTransform.anchoredPosition = new Vector2(0f, yTop);
            lbl.rectTransform.offsetMin = new Vector2(22f, lbl.rectTransform.offsetMin.y);
            lbl.rectTransform.offsetMax = new Vector2(-240f, lbl.rectTransform.offsetMax.y);
            lbl.rectTransform.sizeDelta = new Vector2(lbl.rectTransform.sizeDelta.x, 34f);

            var prevImg = CreateImg(label + "_Prev", parent, AeroUiSprites.PillIdle, true);
            prevImg.rectTransform.anchorMin = new Vector2(1f, 1f); prevImg.rectTransform.anchorMax = new Vector2(1f, 1f);
            prevImg.rectTransform.pivot = new Vector2(1f, 1f);
            prevImg.rectTransform.anchoredPosition = new Vector2(-202f, yTop);
            prevImg.rectTransform.sizeDelta = new Vector2(32f, 34f);
            prevImg.raycastTarget = true;
            var pb = prevImg.gameObject.AddComponent<Button>(); pb.targetGraphic = prevImg; pb.onClick.AddListener(onPrev);
            var pt = CreateTxt("L", prevImg.transform, "<", _fontSemiBold, 14, WarmPlaster, TextAnchor.MiddleCenter);
            StretchFull(pt.rectTransform);

            var valBox = CreateImg(label + "_ValBox", parent, AeroUiSprites.CapsuleFrost, true);
            valBox.rectTransform.anchorMin = new Vector2(1f, 1f); valBox.rectTransform.anchorMax = new Vector2(1f, 1f);
            valBox.rectTransform.pivot = new Vector2(1f, 1f);
            valBox.rectTransform.anchoredPosition = new Vector2(-58f, yTop);
            valBox.rectTransform.sizeDelta = new Vector2(138f, 34f);
            var valTxt = CreateTxt("Val", valBox.transform, "", _fontMedium, 13, AquaLight, TextAnchor.MiddleCenter);
            StretchFull(valTxt.rectTransform);

            var nextImg = CreateImg(label + "_Next", parent, AeroUiSprites.PillIdle, true);
            nextImg.rectTransform.anchorMin = new Vector2(1f, 1f); nextImg.rectTransform.anchorMax = new Vector2(1f, 1f);
            nextImg.rectTransform.pivot = new Vector2(1f, 1f);
            nextImg.rectTransform.anchoredPosition = new Vector2(-22f, yTop);
            nextImg.rectTransform.sizeDelta = new Vector2(32f, 34f);
            nextImg.raycastTarget = true;
            var nb = nextImg.gameObject.AddComponent<Button>(); nb.targetGraphic = nextImg; nb.onClick.AddListener(onNext);
            var nt = CreateTxt("R", nextImg.transform, ">", _fontSemiBold, 14, WarmPlaster, TextAnchor.MiddleCenter);
            StretchFull(nt.rectTransform);

            return valTxt;
        }

        private void RefreshOptionsUI()
        {
            var s = GameSettingsManager.EnsureInstance();

            if (_qualityTierImages != null)
            {
                for (int i = 0; i < _qualityTierImages.Length; i++)
                {
                    bool sel = (int)s.QualityTier == i;
                    _qualityTierImages[i].sprite = sel ? AeroUiSprites.PlayPillActive : AeroUiSprites.PillIdle;
                    _qualityTierLabels[i].color = sel ? WarmPlaster : MutedPlaster;
                }
            }
            if (_qualityDescText != null) _qualityDescText.text = GameSettingsManager.GetTierDescription(s.QualityTier);
            if (_displayModeValText != null) _displayModeValText.text = GameSettingsManager.GetDisplayModeLabel(s.DisplayModeIndex);
            if (_resolutionValText != null && s.AvailableResolutions.Count > 0)
            {
                var r = s.AvailableResolutions[Mathf.Clamp(s.ResolutionIndex, 0, s.AvailableResolutions.Count - 1)];
                _resolutionValText.text = $"{r.width} × {r.height}";
            }
            SetToggleVisual(_vsyncBtnImage, _vsyncValText, s.VSyncEnabled);
            if (_fpsLimitValText != null) _fpsLimitValText.text = GameSettingsManager.GetFpsLabel(s.FpsLimitIndex);
            if (_brightnessSlider != null) _brightnessSlider.SetValueWithoutNotify(s.Brightness);
            if (_brightnessValText != null) _brightnessValText.text = $"{Mathf.RoundToInt(s.Brightness * 100f):+0;-0;0}%";
            if (_graphicsApiValText != null)
            {
                string apiLbl = GameSettingsManager.GetGraphicsApiLabel(s.GraphicsApiIndex);
                _graphicsApiValText.text = s.IsGraphicsApiRestartPending ? $"{apiLbl} *" : apiLbl;
            }

            if (_volumeSlider != null) _volumeSlider.SetValueWithoutNotify(s.MasterVolume);
            if (_volValueText != null) _volValueText.text = $"{Mathf.RoundToInt(s.MasterVolume * 100f)}%";
            if (_sfxSlider != null) _sfxSlider.SetValueWithoutNotify(s.SfxVolume);
            if (_sfxValueText != null) _sfxValueText.text = $"{Mathf.RoundToInt(s.SfxVolume * 100f)}%";
            if (_ambSlider != null) _ambSlider.SetValueWithoutNotify(s.AmbienceVolume);
            if (_ambValueText != null) _ambValueText.text = $"{Mathf.RoundToInt(s.AmbienceVolume * 100f)}%";

            if (_sensSlider != null) _sensSlider.SetValueWithoutNotify(s.MouseSensitivity);
            if (_sensValueText != null) _sensValueText.text = $"{s.MouseSensitivity:F1}x";
            SetToggleVisual(_invertYBtnImage, _invertYValText, s.InvertYAxis);
            SetModeToggleVisual(_crouchModeBtnImage, _crouchModeValText, s.CrouchToggle);
            SetModeToggleVisual(_sprintModeBtnImage, _sprintModeValText, s.SprintToggle);

            foreach (var kv in _keybindCapTexts)
            {
                var action = kv.Key;
                bool isListening = _listeningRebindAction.HasValue && _listeningRebindAction.Value == action;
                bool rebindable = action == ControlAction.Interact || action == ControlAction.Flashlight ||
                                  action == ControlAction.Sprint || action == ControlAction.Crouch;
                if (kv.Value != null)
                {
                    kv.Value.text = isListening ? "Press..." : GameSettingsManager.GetActionPromptLabel(action);
                    if (rebindable)
                        kv.Value.color = isListening ? WarmPlaster : (GameSettingsManager.IsUsingGamepad ? AquaLight : WarmPlaster);
                }
                if (rebindable && _keybindCapImages.TryGetValue(action, out var capImg) && capImg != null)
                {
                    capImg.sprite = isListening ? AeroUiSprites.PlayPillActive : AeroUiSprites.PillIdle;
                }
            }
            if (_rebindHintText != null)
                _rebindHintText.text = GameSettingsManager.IsUsingGamepad ? "Gamepad active" : "Click a key to rebind";
            if (_rebindFooterText != null)
            {
                if (_listeningRebindAction.HasValue)
                {
                    _rebindFooterText.text = $"Press any key for {_listeningRebindAction.Value}... (Esc to cancel)";
                    _rebindFooterText.color = AquaLight;
                }
                else
                {
                    _rebindFooterText.text = "Defaults: E · F · Shift · Ctrl   ·   Gamepad auto-detected";
                    _rebindFooterText.color = DimPlaster;
                }
            }
            RefreshDynamicPromptLabels();

            SetToggleVisual(_reduceFlashBtnImage, _reduceFlashValText, s.ReduceFlash);
            if (_fovSlider != null) _fovSlider.SetValueWithoutNotify(s.FieldOfView);
            if (_fovValText != null) _fovValText.text = $"{s.FieldOfView:0}°";
            SetToggleVisual(_headBobBtnImage, _headBobValText, s.HeadBobEnabled);
        }

        private void SetToggleVisual(Image img, Text txt, bool isOn)
        {
            if (img != null) img.sprite = isOn ? AeroUiSprites.PlayPillActive : AeroUiSprites.PillIdle;
            if (txt != null)
            {
                txt.text = isOn ? "On" : "Off";
                txt.color = isOn ? WarmPlaster : MutedPlaster;
            }
        }

        private void SetModeToggleVisual(Image img, Text txt, bool isToggle)
        {
            if (img != null) img.sprite = isToggle ? AeroUiSprites.PlayPillActive : AeroUiSprites.PillIdle;
            if (txt != null)
            {
                txt.text = isToggle ? "Toggle" : "Hold";
                txt.color = isToggle ? WarmPlaster : MutedPlaster;
            }
        }

        private Text CreateSliderRow(Transform parent, string label, float yTop, float min, float max, float startVal, UnityEngine.Events.UnityAction<float> onChanged, out Slider slider)
        {
            var lbl = CreateTxt(label + "_Lbl", parent, label, _fontRegular, 14, WarmPlaster, TextAnchor.UpperLeft);
            lbl.rectTransform.anchorMin = new Vector2(0f, 1f); lbl.rectTransform.anchorMax = new Vector2(1f, 1f);
            lbl.rectTransform.pivot = new Vector2(0.5f, 1f); lbl.rectTransform.anchoredPosition = new Vector2(0f, yTop);
            lbl.rectTransform.offsetMin = new Vector2(22f, lbl.rectTransform.offsetMin.y);
            lbl.rectTransform.offsetMax = new Vector2(-80f, lbl.rectTransform.offsetMax.y);
            lbl.rectTransform.sizeDelta = new Vector2(lbl.rectTransform.sizeDelta.x, 22f);

            var valTxt = CreateTxt(label + "_Val", parent, max <= 1f ? $"{Mathf.RoundToInt(startVal * 100f)}%" : $"{startVal:F1}x", _fontMedium, 13, AquaLight, TextAnchor.UpperRight);
            valTxt.rectTransform.anchorMin = new Vector2(1f, 1f); valTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            valTxt.rectTransform.pivot = new Vector2(1f, 1f); valTxt.rectTransform.anchoredPosition = new Vector2(-22f, yTop);
            valTxt.rectTransform.sizeDelta = new Vector2(64f, 22f);

            var sGo = new GameObject(label + "_Slider", typeof(RectTransform), typeof(Image), typeof(Slider));
            sGo.transform.SetParent(parent, false);
            var hitArea = sGo.GetComponent<Image>();
            hitArea.color = new Color(1f, 1f, 1f, 0f);
            hitArea.raycastTarget = true; // Full-row invisible hitbox so clicking/dragging anywhere on the slider works!

            var srt = sGo.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0f, 1f); srt.anchorMax = new Vector2(1f, 1f);
            srt.pivot = new Vector2(0.5f, 1f); srt.anchoredPosition = new Vector2(0f, yTop - 22f);
            srt.offsetMin = new Vector2(22f, srt.offsetMin.y); srt.offsetMax = new Vector2(-22f, srt.offsetMax.y);
            srt.sizeDelta = new Vector2(srt.sizeDelta.x, 28f);

            var bg = CreateImg("Bg", sGo.transform, AeroUiSprites.CapsuleFrost, true);
            StretchFull(bg.rectTransform);
            bg.rectTransform.offsetMin = new Vector2(0f, 9f);
            bg.rectTransform.offsetMax = new Vector2(0f, -9f);
            bg.raycastTarget = true;

            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(sGo.transform, false);
            StretchFull(fillArea.GetComponent<RectTransform>());
            fillArea.GetComponent<RectTransform>().offsetMin = new Vector2(0f, 9f);
            fillArea.GetComponent<RectTransform>().offsetMax = new Vector2(0f, -9f);
            var fill = CreateImg("Fill", fillArea.transform, AeroUiSprites.CapsuleAero, true);
            StretchFull(fill.rectTransform);
            fill.raycastTarget = false;

            var handleArea = new GameObject("Handle Area", typeof(RectTransform));
            handleArea.transform.SetParent(sGo.transform, false);
            var hart = handleArea.GetComponent<RectTransform>();
            StretchFull(hart);
            // Exactly 18px tall (28 - 5 - 5 = 18) so Unity Slider's vertical stretch keeps the 18x18 orb perfectly circular!
            hart.offsetMin = new Vector2(9f, 5f);
            hart.offsetMax = new Vector2(-9f, -5f);
            var handle = CreateImg("Handle", handleArea.transform, AeroUiSprites.OrbAqua, false);
            handle.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            handle.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            handle.rectTransform.sizeDelta = new Vector2(18f, 0f);
            handle.raycastTarget = true;

            slider = sGo.GetComponent<Slider>();
            slider.interactable = true;
            slider.direction = Slider.Direction.LeftToRight;
            slider.transition = Selectable.Transition.ColorTint;
            slider.minValue = min; slider.maxValue = max;
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.SetValueWithoutNotify(startVal);
            slider.onValueChanged.AddListener(onChanged);
            return valTxt;
        }

        private void BuildGameplayHud(Transform parent)
        {
            // Fog drain vignette
            _fogVignetteImage = CreateImg("FogVignette", parent, AeroUiSprites.FogVignette, false);
            StretchFull(_fogVignetteImage.rectTransform);
            _fogVignetteImage.color = new Color(ArtPalette.UiVignetteFogLight.r, ArtPalette.UiVignetteFogLight.g, ArtPalette.UiVignetteFogLight.b, 0f);
            _fogVignetteImage.raycastTarget = false;

            // Soft frosted dot reticle + subtle expanding aqua hover ring (zero harsh neon!)
            _reticleRing = CreateImg("ReticleRing", parent, AeroUiSprites.SoftRing, false);
            _reticleRing.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            _reticleRing.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _reticleRing.rectTransform.sizeDelta = new Vector2(14f, 14f);
            _reticleRing.color = new Color(AquaLight.r, AquaLight.g, AquaLight.b, 0f);
            _reticleRing.raycastTarget = false;
            _reticleRing.enabled = false;

            _reticle = CreateImg("Reticle", parent, AeroUiSprites.SoftCircle, false);
            _reticle.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            _reticle.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _reticle.rectTransform.sizeDelta = new Vector2(5.5f, 5.5f);
            _reticle.color = new Color(WarmPlaster.r, WarmPlaster.g, WarmPlaster.b, 0.76f);
            _reticle.raycastTarget = false;

            // Capsule Interaction Prompt (bottom-center matching Figma!)
            _promptBg = CreateImg("InteractPromptCapsule", parent, AeroUiSprites.CapsuleAero, true);
            _promptCapsule = _promptBg.gameObject;
            _promptBg.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            _promptBg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            _promptBg.rectTransform.pivot = new Vector2(0.5f, 0f);
            _promptBg.rectTransform.anchoredPosition = new Vector2(0f, 154f);
            _promptBg.rectTransform.sizeDelta = new Vector2(180f, 44f);
            _promptBg.raycastTarget = false;

            var keyImg = CreateImg("Keycap", _promptCapsule.transform, AeroUiSprites.Keycap, true);
            _promptKeycapObj = keyImg.gameObject;
            keyImg.rectTransform.anchorMin = new Vector2(0f, 0.5f); keyImg.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            keyImg.rectTransform.pivot = new Vector2(0f, 0.5f); keyImg.rectTransform.anchoredPosition = new Vector2(9f, 0f);
            keyImg.rectTransform.sizeDelta = new Vector2(36f, 28f);
            keyImg.raycastTarget = false;
            _promptKeyText = CreateTxt("Key", keyImg.transform, "E", _fontSemiBold, 14, InkDark, TextAnchor.MiddleCenter);
            StretchFull(_promptKeyText.rectTransform);
            _promptKeyText.GetComponent<Shadow>().enabled = false;

            _promptDot = CreateImg("StatusDot", _promptCapsule.transform, AeroUiSprites.SoftCircle, false);
            _promptDot.rectTransform.anchorMin = new Vector2(0f, 0.5f); _promptDot.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            _promptDot.rectTransform.anchoredPosition = new Vector2(20f, 0f);
            _promptDot.rectTransform.sizeDelta = new Vector2(9f, 9f);
            _promptDot.raycastTarget = false;
            _promptDot.gameObject.SetActive(false);

            _promptLabelText = CreateTxt("Label", _promptCapsule.transform, "Lights Off", _fontMedium, 16, WarmPlaster, TextAnchor.MiddleLeft);
            _promptLabelText.rectTransform.anchorMin = new Vector2(0f, 0f); _promptLabelText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _promptLabelText.rectTransform.offsetMin = new Vector2(54f, 0f); _promptLabelText.rectTransform.offsetMax = new Vector2(-16f, 0f);
            _promptCapsule.SetActive(false);

            // Top-right frosted Switch Counter Capsule ("Lights 4 / 8")
            var cImg = CreateImg("SwitchCounter", parent, AeroUiSprites.CapsuleFrost, true);
            _switchCounterGroup = cImg.gameObject.AddComponent<CanvasGroup>();
            _switchCounterGroup.alpha = 0f;
            cImg.raycastTarget = false;
            cImg.rectTransform.anchorMin = new Vector2(1f, 1f); cImg.rectTransform.anchorMax = new Vector2(1f, 1f);
            cImg.rectTransform.pivot = new Vector2(1f, 1f); cImg.rectTransform.anchoredPosition = new Vector2(-46f, -38f);
            cImg.rectTransform.sizeDelta = new Vector2(166f, 44f);
            var cLbl = CreateTxt("LightsWord", cImg.transform, "Lights", _fontRegular, 14, MutedPlaster, TextAnchor.MiddleLeft);
            StretchFull(cLbl.rectTransform);
            cLbl.rectTransform.offsetMin = new Vector2(18f, 0f);
            cLbl.rectTransform.offsetMax = new Vector2(-72f, 0f);
            _switchCounterText = CreateTxt("CounterVal", cImg.transform, "0 / 0", _fontSemiBold, 21, WarmPlaster, TextAnchor.MiddleRight);
            StretchFull(_switchCounterText.rectTransform);
            _switchCounterText.rectTransform.offsetMin = new Vector2(76f, 0f);
            _switchCounterText.rectTransform.offsetMax = new Vector2(-18f, 0f);

            // Quiet Floor Arrival Pill (top-center subtle)
            var bImg = CreateImg("FloorBanner", parent, AeroUiSprites.CapsuleFrost, true);
            _floorBannerGroup = bImg.gameObject.AddComponent<CanvasGroup>();
            _floorBannerGroup.alpha = 0f;
            bImg.raycastTarget = false;
            SetAnchorTopCenter(bImg.rectTransform, 0f, -38f, 152f, 40f);
            _floorBannerTitle = CreateTxt("FloorTitle", bImg.transform, "Floor 1", _fontMedium, 16, WarmPlaster, TextAnchor.MiddleCenter);
            StretchFull(_floorBannerTitle.rectTransform);

            // Quiet Flashlight Hint Capsule
            var fHint = CreateImg("FlashlightHint", parent, AeroUiSprites.CapsuleFrost, true);
            _flashlightHintGroup = fHint.gameObject.AddComponent<CanvasGroup>();
            _flashlightHintGroup.alpha = 0f;
            fHint.raycastTarget = false;
            fHint.rectTransform.anchorMin = new Vector2(0.5f, 0f); fHint.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            fHint.rectTransform.pivot = new Vector2(0.5f, 0f); fHint.rectTransform.anchoredPosition = new Vector2(0f, 96f);
            fHint.rectTransform.sizeDelta = new Vector2(158f, 40f);
            var fk = CreateImg("Key", fHint.transform, AeroUiSprites.Keycap, true);
            _flashlightHintKeyRect = fk.rectTransform;
            fk.rectTransform.anchorMin = new Vector2(0f, 0.5f); fk.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            fk.rectTransform.anchoredPosition = new Vector2(24f, 0f); fk.rectTransform.sizeDelta = new Vector2(28f, 26f);
            var fkt = CreateTxt("KeyTxt", fk.transform, GameSettingsManager.GetActionPromptLabel(ControlAction.Flashlight), _fontSemiBold, 13, InkDark, TextAnchor.MiddleCenter);
            _flashlightHintKeyText = fkt;
            StretchFull(fkt.rectTransform); fkt.GetComponent<Shadow>().enabled = false;
            var fl = CreateTxt("HintLbl", fHint.transform, "Flashlight", _fontMedium, 15, WarmPlaster, TextAnchor.MiddleLeft);
            StretchFull(fl.rectTransform);
            fl.rectTransform.offsetMin = new Vector2(48f, 0f);
            fl.rectTransform.offsetMax = new Vector2(-14f, 0f);

            // Backup Recording / Intercom Subtitle Strip (speaker badge + wrapped readable text)
            var subImg = CreateImg("NarratorSubtitle", parent, AeroUiSprites.GlassPanel, true);
            _subtitleGroup = subImg.gameObject.AddComponent<CanvasGroup>();
            _subtitleGroup.alpha = 0f; subImg.raycastTarget = false;
            subImg.rectTransform.anchorMin = new Vector2(0.5f, 0f); subImg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            subImg.rectTransform.pivot = new Vector2(0.5f, 0f); subImg.rectTransform.anchoredPosition = new Vector2(0f, 26f);
            subImg.rectTransform.sizeDelta = new Vector2(920f, 84f);

            _subtitleSpeakerDot = CreateImg("SpeakerDot", subImg.transform, AeroUiSprites.SoftCircle, false);
            _subtitleSpeakerDot.color = AquaLight;
            _subtitleSpeakerDot.rectTransform.anchorMin = new Vector2(0f, 1f); _subtitleSpeakerDot.rectTransform.anchorMax = new Vector2(0f, 1f);
            _subtitleSpeakerDot.rectTransform.anchoredPosition = new Vector2(22f, -17f);
            _subtitleSpeakerDot.rectTransform.sizeDelta = new Vector2(8f, 8f);

            _subtitleSpeakerText = CreateTxt("SpeakerLabel", subImg.transform, "BUILDING DISPATCH", _fontSemiBold, 11, AquaLight, TextAnchor.MiddleLeft);
            _subtitleSpeakerText.rectTransform.anchorMin = new Vector2(0f, 1f); _subtitleSpeakerText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _subtitleSpeakerText.rectTransform.pivot = new Vector2(0.5f, 1f);
            _subtitleSpeakerText.rectTransform.anchoredPosition = new Vector2(0f, -8f);
            _subtitleSpeakerText.rectTransform.offsetMin = new Vector2(34f, _subtitleSpeakerText.rectTransform.offsetMin.y);
            _subtitleSpeakerText.rectTransform.offsetMax = new Vector2(-22f, _subtitleSpeakerText.rectTransform.offsetMax.y);
            _subtitleSpeakerText.rectTransform.sizeDelta = new Vector2(_subtitleSpeakerText.rectTransform.sizeDelta.x, 18f);

            _subtitleText = CreateTxt("SubtitleText", subImg.transform, "", _fontRegular, 16, WarmPlaster, TextAnchor.UpperLeft);
            _subtitleText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _subtitleText.verticalOverflow = VerticalWrapMode.Truncate;
            StretchFull(_subtitleText.rectTransform);
            _subtitleText.rectTransform.offsetMin = new Vector2(22f, 8f);
            _subtitleText.rectTransform.offsetMax = new Vector2(-22f, -28f);

            // Interactive Act I Shift Guide Checklist (top-left compact frosted card!)
            BuildInteractiveTutorial(parent);
            if (_floor1Tutorial == null && _canvas != null)
            {
                _floor1Tutorial = gameObject.AddComponent<Floor1InteractiveTutorial>();
                _floor1Tutorial.Initialize(_canvas, parent, _fontRegular, _fontMedium, _fontSemiBold);
            }
        }

        private void BuildInteractiveTutorial(Transform parent)
        {
            var card = CreateImg("InteractiveChecklist", parent, AeroUiSprites.GlassPanel, true);
            _tutorialGroup = card.gameObject.AddComponent<CanvasGroup>();
            _tutorialGroup.alpha = 0f;
            card.raycastTarget = false;
            card.rectTransform.anchorMin = new Vector2(0f, 1f); card.rectTransform.anchorMax = new Vector2(0f, 1f);
            card.rectTransform.pivot = new Vector2(0f, 1f); card.rectTransform.anchoredPosition = new Vector2(46f, -42f);
            card.rectTransform.sizeDelta = new Vector2(328f, 268f);

            var hb = CreateImg("HeaderBar", card.transform, AeroUiSprites.GlassHeaderBar, true);
            hb.rectTransform.anchorMin = new Vector2(0f, 1f); hb.rectTransform.anchorMax = new Vector2(1f, 1f);
            hb.rectTransform.pivot = new Vector2(0.5f, 1f);
            hb.rectTransform.anchoredPosition = Vector2.zero;
            hb.rectTransform.sizeDelta = new Vector2(0f, 38f);
            hb.raycastTarget = false;

            var hd = CreateImg("Dot", hb.transform, AeroUiSprites.SoftCircle, false);
            hd.color = AquaLight; hd.raycastTarget = false;
            hd.rectTransform.anchorMin = new Vector2(0f, 0.5f); hd.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            hd.rectTransform.anchoredPosition = new Vector2(18f, 0f); hd.rectTransform.sizeDelta = new Vector2(8f, 8f);

            var ht = CreateTxt("Title", hb.transform, "Shift Guide  ·  Act I", _fontMedium, 13, WarmPlaster, TextAnchor.MiddleLeft);
            StretchFull(ht.rectTransform);
            ht.rectTransform.offsetMin = new Vector2(32f, 0f);
            ht.rectTransform.offsetMax = new Vector2(-62f, 0f);
            _tutProgressText = CreateTxt("Progress", hb.transform, "0 / 5", _fontRegular, 12, MutedPlaster, TextAnchor.MiddleRight);
            StretchFull(_tutProgressText.rectTransform);
            _tutProgressText.rectTransform.offsetMin = new Vector2(180f, 0f);
            _tutProgressText.rectTransform.offsetMax = new Vector2(-16f, 0f);

            (string label, string key)[] steps =
            {
                ("Move", "WASD"),
                ("Turn off light", "E"),
                ("Open door", "E"),
                ("Flashlight", "F"),
                ("Return to lift", "")
            };

            for (int i = 0; i < steps.Length; i++)
            {
                var row = CreateImg($"Step_{i}", card.transform, AeroUiSprites.ActiveStepRow, true);
                row.rectTransform.anchorMin = new Vector2(0f, 1f); row.rectTransform.anchorMax = new Vector2(1f, 1f);
                row.rectTransform.pivot = new Vector2(0.5f, 1f);
                row.rectTransform.anchoredPosition = new Vector2(0f, -50f - i * 42f);
                row.rectTransform.offsetMin = new Vector2(14f, row.rectTransform.offsetMin.y);
                row.rectTransform.offsetMax = new Vector2(-14f, row.rectTransform.offsetMax.y);
                row.rectTransform.sizeDelta = new Vector2(row.rectTransform.sizeDelta.x, 36f);
                row.raycastTarget = false;
                _tutRowBg[i] = row;

                var dot = CreateImg("Dot", row.transform, AeroUiSprites.SoftCircle, false);
                dot.raycastTarget = false;
                dot.rectTransform.anchorMin = new Vector2(0f, 0.5f); dot.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                dot.rectTransform.anchoredPosition = new Vector2(18f, 0f); dot.rectTransform.sizeDelta = new Vector2(14f, 14f);
                _tutDot[i] = dot;

                var chk = CreateImg("Check", dot.transform, AeroUiSprites.CheckGlyph, false);
                StretchFull(chk.rectTransform); chk.rectTransform.offsetMin = new Vector2(2f, 2f); chk.rectTransform.offsetMax = new Vector2(-2f, -2f);
                chk.enabled = false; chk.raycastTarget = false;
                _tutCheck[i] = chk;

                var lbl = CreateTxt("Lbl", row.transform, steps[i].label, _fontRegular, 14, MutedPlaster, TextAnchor.MiddleLeft);
                StretchFull(lbl.rectTransform);
                lbl.rectTransform.offsetMin = new Vector2(36f, 0f);
                lbl.rectTransform.offsetMax = new Vector2(-68f, 0f);
                _tutLabel[i] = lbl;

                if (!string.IsNullOrEmpty(steps[i].key))
                {
                    var kc = CreateImg("Key", row.transform, AeroUiSprites.Keycap, true);
                    kc.raycastTarget = false;
                    kc.rectTransform.anchorMin = new Vector2(1f, 0.5f); kc.rectTransform.anchorMax = new Vector2(1f, 0.5f);
                    kc.rectTransform.pivot = new Vector2(1f, 0.5f); kc.rectTransform.anchoredPosition = new Vector2(-8f, 0f);
                    kc.rectTransform.sizeDelta = new Vector2(steps[i].key.Length >= 4 ? 54f : 28f, 24f);
                    var kt = CreateTxt("KT", kc.transform, steps[i].key, _fontSemiBold, 11, InkDark, TextAnchor.MiddleCenter);
                    StretchFull(kt.rectTransform); kt.GetComponent<Shadow>().enabled = false;
                    _tutKeyGroup[i] = kc.gameObject.AddComponent<CanvasGroup>();
                }
            }
            RefreshTutorialVisuals();
        }

        private void BuildRecordingsWindow(Transform parent)
        {
            var win = CreateImg("RecordingsWindow", parent, AeroUiSprites.GlassPanel, true);
            _recordingsWindow = win.gameObject;
            win.rectTransform.anchorMin = new Vector2(0f, 1f);
            win.rectTransform.anchorMax = new Vector2(0f, 1f);
            win.rectTransform.pivot = new Vector2(0f, 1f);
            win.rectTransform.anchoredPosition = new Vector2(540f, -238f);
            win.rectTransform.sizeDelta = new Vector2(560f, 566f);
            win.raycastTarget = true;

            var hb = CreateImg("RecHeader", win.transform, AeroUiSprites.GlassHeaderBar, true);
            hb.rectTransform.anchorMin = new Vector2(0f, 1f); hb.rectTransform.anchorMax = new Vector2(1f, 1f);
            hb.rectTransform.pivot = new Vector2(0.5f, 1f); hb.rectTransform.anchoredPosition = Vector2.zero;
            hb.rectTransform.sizeDelta = new Vector2(0f, 38f);
            var dot = CreateImg("RecDot", hb.transform, AeroUiSprites.SoftCircle, false);
            dot.color = PatinaBrass;
            dot.rectTransform.anchorMin = new Vector2(0f, 0.5f); dot.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            dot.rectTransform.anchoredPosition = new Vector2(20f, 0f); dot.rectTransform.sizeDelta = new Vector2(8f, 8f);
            var hl = CreateTxt("RecTitle", hb.transform, "Backup Recordings", _fontMedium, 13, WarmPlaster, TextAnchor.MiddleLeft);
            StretchFull(hl.rectTransform); hl.rectTransform.offsetMin = new Vector2(34f, 0f); hl.rectTransform.offsetMax = new Vector2(-18f, 0f);

            // Scrollable unlocked list
            var scrollGo = new GameObject("RecScroll", typeof(RectTransform), typeof(Image), typeof(Mask), typeof(ScrollRect));
            scrollGo.transform.SetParent(win.transform, false);
            var sImg = scrollGo.GetComponent<Image>();
            sImg.color = new Color(0.05f, 0.07f, 0.09f, 0.25f);
            scrollGo.GetComponent<Mask>().showMaskGraphic = true;
            var srt = scrollGo.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0f, 0f); srt.anchorMax = new Vector2(1f, 1f);
            srt.offsetMin = new Vector2(18f, 198f); srt.offsetMax = new Vector2(-18f, -50f);

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(scrollGo.transform, false);
            var crt = contentGo.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0f, 1f); crt.anchorMax = new Vector2(1f, 1f);
            crt.pivot = new Vector2(0.5f, 1f); crt.anchoredPosition = Vector2.zero;
            crt.sizeDelta = new Vector2(0f, 0f);
            var vlg = contentGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.padding = new RectOffset(8, 8, 8, 8);
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            contentGo.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var sr = scrollGo.GetComponent<ScrollRect>();
            sr.content = crt;
            sr.viewport = srt;
            sr.horizontal = false;
            sr.vertical = true;
            sr.scrollSensitivity = 28f;
            _recordingsListContent = crt;

            _recordingsEmptyText = CreateTxt("EmptyMsg", scrollGo.transform, "No backup recordings recovered yet.\nComplete floors to recover tapes.", _fontRegular, 14, DimPlaster, TextAnchor.MiddleCenter);
            _recordingsEmptyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            StretchFull(_recordingsEmptyText.rectTransform);
            _recordingsEmptyText.rectTransform.offsetMin = new Vector2(24f, 24f);
            _recordingsEmptyText.rectTransform.offsetMax = new Vector2(-24f, -24f);

            // Bottom transcript preview card
            var prev = CreateImg("TranscriptCard", win.transform, AeroUiSprites.CapsuleFrost, true);
            prev.rectTransform.anchorMin = new Vector2(0f, 0f); prev.rectTransform.anchorMax = new Vector2(1f, 0f);
            prev.rectTransform.pivot = new Vector2(0.5f, 0f); prev.rectTransform.anchoredPosition = new Vector2(0f, 74f);
            prev.rectTransform.offsetMin = new Vector2(18f, prev.rectTransform.offsetMin.y);
            prev.rectTransform.offsetMax = new Vector2(-18f, prev.rectTransform.offsetMax.y);
            prev.rectTransform.sizeDelta = new Vector2(prev.rectTransform.sizeDelta.x, 114f);

            _recPreviewHeaderText = CreateTxt("PrevHdr", prev.transform, "Select a recording to play", _fontSemiBold, 12, AquaLight, TextAnchor.UpperLeft);
            _recPreviewHeaderText.rectTransform.anchorMin = new Vector2(0f, 1f); _recPreviewHeaderText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _recPreviewHeaderText.rectTransform.pivot = new Vector2(0.5f, 1f); _recPreviewHeaderText.rectTransform.anchoredPosition = new Vector2(0f, -10f);
            _recPreviewHeaderText.rectTransform.offsetMin = new Vector2(14f, _recPreviewHeaderText.rectTransform.offsetMin.y);
            _recPreviewHeaderText.rectTransform.offsetMax = new Vector2(-14f, _recPreviewHeaderText.rectTransform.offsetMax.y);
            _recPreviewHeaderText.rectTransform.sizeDelta = new Vector2(_recPreviewHeaderText.rectTransform.sizeDelta.x, 18f);

            _recPreviewBodyText = CreateTxt("PrevBody", prev.transform, "", _fontRegular, 13, WarmPlaster, TextAnchor.UpperLeft);
            _recPreviewBodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _recPreviewBodyText.verticalOverflow = VerticalWrapMode.Truncate;
            StretchFull(_recPreviewBodyText.rectTransform);
            _recPreviewBodyText.rectTransform.offsetMin = new Vector2(14f, 10f);
            _recPreviewBodyText.rectTransform.offsetMax = new Vector2(-14f, -30f);

            // Footer bar (Stop | Close)
            var foot = CreateImg("RecFooter", win.transform, AeroUiSprites.GlassFooterBar, true);
            foot.rectTransform.anchorMin = new Vector2(0f, 0f); foot.rectTransform.anchorMax = new Vector2(1f, 0f);
            foot.rectTransform.pivot = new Vector2(0.5f, 0f); foot.rectTransform.anchoredPosition = Vector2.zero;
            foot.rectTransform.sizeDelta = new Vector2(0f, 64f);

            var stopBtn = CreateFooterButton("StopRecBtn", foot.transform, "Stop", false, -178f, 118f, out _);
            stopBtn.onClick.AddListener(() =>
            {
                BackupRecordingManager.Instance?.StopRecording();
                RefreshRecordingsUI();
            });

            var closeBtn = CreateFooterButton("CloseRecBtn", foot.transform, "Close", true, -20f, 142f, out _);
            closeBtn.onClick.AddListener(() => _recordingsWindow.SetActive(false));

            _recordingsWindow.SetActive(false);
        }

        private void RefreshRecordingsUI()
        {
            var mgr = BackupRecordingManager.Instance;
            int unlocked = mgr != null ? mgr.UnlockedCount : 0;
            int total = mgr != null ? mgr.TotalCount : 0;
            if (_recordingsBadgeText != null)
                _recordingsBadgeText.text = $"{unlocked} / {total}";

            if (_recordingsListContent == null) return;
            for (int i = _recordingsListContent.childCount - 1; i >= 0; i--)
                Destroy(_recordingsListContent.GetChild(i).gameObject);

            var list = mgr != null ? mgr.GetUnlockedRecordings() : null;
            bool empty = list == null || list.Count == 0;
            if (_recordingsEmptyText != null) _recordingsEmptyText.gameObject.SetActive(empty);

            if (!empty)
            {
                var active = mgr.ActiveRecording;
                for (int i = 0; i < list.Count; i++)
                {
                    var rec = list[i];
                    bool isPlayingThis = active == rec;
                    var row = CreateImg($"RecRow_{rec.recordingId}", _recordingsListContent, isPlayingThis ? AeroUiSprites.PlayPillActive : AeroUiSprites.PillIdle, true);
                    row.rectTransform.sizeDelta = new Vector2(0f, 44f);
                    row.raycastTarget = true;

                    var btn = row.gameObject.AddComponent<Button>();
                    btn.targetGraphic = row;
                    BackupRecordingSO captured = rec;
                    btn.onClick.AddListener(() =>
                    {
                        _selectedRecording = captured;
                        var m = BackupRecordingManager.Instance;
                        if (m != null)
                        {
                            if (m.ActiveRecording == captured) m.StopRecording();
                            else m.PlayRecording(captured, allowWhilePaused: true, delaySeconds: 0f);
                        }
                        RefreshRecordingsUI();
                    });

                    var dot = CreateImg("Dot", row.transform, AeroUiSprites.SoftCircle, false);
                    dot.color = GetSpeakerColor(rec.speaker);
                    dot.rectTransform.anchorMin = new Vector2(0f, 0.5f); dot.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                    dot.rectTransform.anchoredPosition = new Vector2(16f, 0f); dot.rectTransform.sizeDelta = new Vector2(8f, 8f);

                    var lbl = CreateTxt("Title", row.transform, $"{rec.recordingId}  ·  {rec.displayTitle}", _fontMedium, 13, WarmPlaster, TextAnchor.MiddleLeft);
                    StretchFull(lbl.rectTransform);
                    lbl.rectTransform.offsetMin = new Vector2(32f, 0f); lbl.rectTransform.offsetMax = new Vector2(-118f, 0f);

                    string statusLbl = isPlayingThis ? "■ Playing" : "▶ Play";
                    var st = CreateTxt("Status", row.transform, statusLbl, _fontSemiBold, 12, isPlayingThis ? WarmPlaster : AquaLight, TextAnchor.MiddleRight);
                    StretchFull(st.rectTransform);
                    st.rectTransform.offsetMin = new Vector2(200f, 0f); st.rectTransform.offsetMax = new Vector2(-14f, 0f);
                }
            }

            var shown = (mgr != null && mgr.ActiveRecording != null) ? mgr.ActiveRecording : _selectedRecording;
            if (_recPreviewHeaderText != null && _recPreviewBodyText != null)
            {
                if (shown != null)
                {
                    _recPreviewHeaderText.text = $"{shown.recordingId}  ·  {shown.GetSpeakerDisplayName()}  ({shown.GetFilterLabel()})";
                    _recPreviewBodyText.text = shown.subtitleText;
                }
                else
                {
                    _recPreviewHeaderText.text = "Select a recording to play";
                    _recPreviewBodyText.text = empty ? "" : "Click any recovered tape above to replay with its radio/intercom filter.";
                }
            }
        }

        private void BuildActOverlay(Transform parent)
        {
            var root = new GameObject("ActOverlay", typeof(RectTransform), typeof(CanvasGroup));
            root.transform.SetParent(parent, false);
            StretchFull(root.GetComponent<RectTransform>());
            _actOverlayGroup = root.GetComponent<CanvasGroup>();
            _actOverlayGroup.alpha = 0f;
            _actOverlayGroup.blocksRaycasts = false;

            var scrim = CreateImg("ActScrim", root.transform, AeroUiSprites.ScrimActOverlay, false);
            StretchFull(scrim.rectTransform); scrim.raycastTarget = false;

            var card = CreateImg("ActCard", root.transform, AeroUiSprites.GlassPanel, true);
            card.rectTransform.anchorMin = new Vector2(0.5f, 0.5f); card.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            card.rectTransform.sizeDelta = new Vector2(440f, 148f);
            card.raycastTarget = false;

            _actOrbImage = CreateImg("ActOrb", card.transform, AeroUiSprites.OrbAqua, false);
            _actOrbImage.rectTransform.anchorMin = new Vector2(0f, 0.5f); _actOrbImage.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            _actOrbImage.rectTransform.anchoredPosition = new Vector2(78f, 0f);
            _actOrbImage.rectTransform.sizeDelta = new Vector2(86f, 86f);
            _actOrbImage.raycastTarget = false;

            _actOrbText = CreateTxt("Roman", _actOrbImage.transform, "I", _fontMedium, 28, WarmPlaster, TextAnchor.MiddleCenter);
            StretchFull(_actOrbText.rectTransform);

            _actTitleText = CreateTxt("ActTitle", card.transform, "ACT I", _fontLight, 50, WarmPlaster, TextAnchor.MiddleLeft);
            _actTitleText.rectTransform.anchorMin = new Vector2(0f, 0.42f); _actTitleText.rectTransform.anchorMax = new Vector2(1f, 0.88f);
            _actTitleText.rectTransform.offsetMin = new Vector2(146f, 0f); _actTitleText.rectTransform.offsetMax = new Vector2(-28f, 0f);

            _actSubText = CreateTxt("ActSub", card.transform, "First shift.", _fontRegular, 17, MutedPlaster, TextAnchor.UpperLeft);
            _actSubText.rectTransform.anchorMin = new Vector2(0f, 0.14f); _actSubText.rectTransform.anchorMax = new Vector2(1f, 0.44f);
            _actSubText.rectTransform.offsetMin = new Vector2(148f, 0f); _actSubText.rectTransform.offsetMax = new Vector2(-28f, 0f);
        }

        private void BuildEndScreen(Transform parent)
        {
            _endScreenRoot = new GameObject("EndScreen", typeof(RectTransform));
            _endScreenRoot.transform.SetParent(parent, false);
            StretchFull(_endScreenRoot.GetComponent<RectTransform>());

            var bg = CreateImg("LoseScrim", _endScreenRoot.transform, AeroUiSprites.ScrimLose, false);
            StretchFull(bg.rectTransform);

            // Aged Dusty Windows 7 System Notice Dialog (exact match to loved Figma Signal Lost!)
            var win = CreateImg("Win7NoticeWindow", _endScreenRoot.transform, AeroUiSprites.GlassPanel, true);
            win.rectTransform.anchorMin = new Vector2(0.5f, 0.5f); win.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            win.rectTransform.sizeDelta = new Vector2(620f, 326f);

            var tb = CreateImg("TitleBar", win.transform, AeroUiSprites.GlassHeaderBar, true);
            tb.rectTransform.anchorMin = new Vector2(0f, 1f); tb.rectTransform.anchorMax = new Vector2(1f, 1f);
            tb.rectTransform.pivot = new Vector2(0.5f, 1f);
            tb.rectTransform.anchoredPosition = Vector2.zero;
            tb.rectTransform.sizeDelta = new Vector2(0f, 40f);
            _endWindowDot = CreateImg("TitleDot", tb.transform, AeroUiSprites.SoftCircle, false);
            _endWindowDot.color = RustBrick;
            _endWindowDot.rectTransform.anchorMin = new Vector2(0f, 0.5f); _endWindowDot.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            _endWindowDot.rectTransform.anchoredPosition = new Vector2(20f, 0f); _endWindowDot.rectTransform.sizeDelta = new Vector2(9f, 9f);
            _endWindowTitleText = CreateTxt("WinTitle", tb.transform, "System Notice  —  Floor 03", _fontMedium, 13, WarmPlaster, TextAnchor.MiddleLeft);
            StretchFull(_endWindowTitleText.rectTransform); _endWindowTitleText.rectTransform.offsetMin = new Vector2(36f, 0f); _endWindowTitleText.rectTransform.offsetMax = new Vector2(-16f, 0f);

            // Center Content
            _endOrbImage = CreateImg("StatusOrb", win.transform, AeroUiSprites.OrbRust, false);
            _endOrbImage.rectTransform.anchorMin = new Vector2(0f, 0.5f); _endOrbImage.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            _endOrbImage.rectTransform.anchoredPosition = new Vector2(80f, 8f); _endOrbImage.rectTransform.sizeDelta = new Vector2(78f, 78f);
            _endOrbGlyph = CreateImg("OrbGlyph", _endOrbImage.transform, AeroUiSprites.ExclamGlyph, false);
            StretchFull(_endOrbGlyph.rectTransform); _endOrbGlyph.rectTransform.offsetMin = new Vector2(12f, 12f); _endOrbGlyph.rectTransform.offsetMax = new Vector2(-12f, -12f);

            _endTitleText = CreateTxt("EndTitle", win.transform, "Signal Lost", _fontLight, 48, WarmPlaster, TextAnchor.LowerLeft);
            _endTitleText.rectTransform.anchorMin = new Vector2(0f, 0.5f); _endTitleText.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            _endTitleText.rectTransform.offsetMin = new Vector2(146f, 18f); _endTitleText.rectTransform.offsetMax = new Vector2(-36f, 74f);

            _endSubtitleText = CreateTxt("EndSub", win.transform, "The fog reached you first.", _fontRegular, 18, MutedPlaster, TextAnchor.UpperLeft);
            _endSubtitleText.rectTransform.anchorMin = new Vector2(0f, 0.5f); _endSubtitleText.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            _endSubtitleText.rectTransform.offsetMin = new Vector2(148f, -18f); _endSubtitleText.rectTransform.offsetMax = new Vector2(-36f, 14f);

            _endStatsText = CreateTxt("EndStats", win.transform, "0 / 0 Switches   ·   00:00", _fontMedium, 13, DimPlaster, TextAnchor.UpperLeft);
            _endStatsText.rectTransform.anchorMin = new Vector2(0f, 0.5f); _endStatsText.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            _endStatsText.rectTransform.offsetMin = new Vector2(148f, -48f); _endStatsText.rectTransform.offsetMax = new Vector2(-36f, -20f);

            // Footer button strip
            var foot = CreateImg("NoticeFooter", win.transform, AeroUiSprites.GlassFooterBar, true);
            foot.rectTransform.anchorMin = new Vector2(0f, 0f); foot.rectTransform.anchorMax = new Vector2(1f, 0f);
            foot.rectTransform.pivot = new Vector2(0.5f, 0f);
            foot.rectTransform.anchoredPosition = Vector2.zero;
            foot.rectTransform.sizeDelta = new Vector2(0f, 76f);

            var menuBtn = CreateFooterButton("MenuButton", foot.transform, "Menu", false, -196f, 138f, out _);
            menuBtn.onClick.AddListener(() => GameLoopManager.Instance?.ReturnToMainMenu());

            var retryBtn = CreateFooterButton("RetryButton", foot.transform, "Retry", true, -24f, 154f, out _endPrimaryBtnLabel);
            retryBtn.onClick.AddListener(() =>
            {
                var glm = GameLoopManager.Instance;
                if (glm == null) return;
                if (glm.CurrentPhase == FloorPhase.Escaped) glm.RestartFullRun();
                else glm.RetryCurrentFloor();
            });

            _endScreenRoot.SetActive(false);
        }

        private Button CreateAeroButton(string name, Transform parent, string label, bool isPrimary, bool withOrb, float yTop, float width, float height)
        {
            var img = CreateImg(name, parent, isPrimary ? AeroUiSprites.PlayPillActive : AeroUiSprites.PillIdle, true);
            img.rectTransform.anchorMin = new Vector2(0.5f, 1f); img.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            img.rectTransform.pivot = new Vector2(0.5f, 1f); img.rectTransform.anchoredPosition = new Vector2(0f, yTop);
            img.rectTransform.sizeDelta = new Vector2(width, height);
            img.raycastTarget = true;

            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.SpriteSwap;
            btn.spriteState = new SpriteState
            {
                highlightedSprite = isPrimary ? AeroUiSprites.PlayPillHover : AeroUiSprites.PillHover,
                selectedSprite = isPrimary ? AeroUiSprites.PlayPillHover : AeroUiSprites.PillHover,
                pressedSprite = isPrimary ? AeroUiSprites.PlayPillActive : AeroUiSprites.PillIdle
            };

            if (withOrb)
            {
                var orb = CreateImg("Orb", img.transform, AeroUiSprites.OrbAqua, false);
                orb.raycastTarget = false;
                orb.rectTransform.anchorMin = new Vector2(0f, 0.5f); orb.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                orb.rectTransform.anchoredPosition = new Vector2(28f, 0f); orb.rectTransform.sizeDelta = new Vector2(34f, 34f);
                var pg = CreateImg("Glyph", orb.transform, AeroUiSprites.PlayGlyph, false);
                StretchFull(pg.rectTransform); pg.rectTransform.offsetMin = new Vector2(7f, 7f); pg.rectTransform.offsetMax = new Vector2(-7f, -7f);
                pg.raycastTarget = false;
            }

            var txt = CreateTxt("Label", img.transform, label, isPrimary ? _fontSemiBold : _fontRegular, isPrimary ? 17 : 16, WarmPlaster, withOrb ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter);
            StretchFull(txt.rectTransform);
            if (withOrb) txt.rectTransform.offsetMin = new Vector2(56f, 0f);
            return btn;
        }

        private Button CreateFooterButton(string name, Transform parent, string label, bool isPrimary, float xRightOffset, float width, out Text labelOut)
        {
            var img = CreateImg(name, parent, isPrimary ? AeroUiSprites.PlayPillActive : AeroUiSprites.PillIdle, true);
            img.rectTransform.anchorMin = new Vector2(1f, 0.5f); img.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            img.rectTransform.pivot = new Vector2(1f, 0.5f); img.rectTransform.anchoredPosition = new Vector2(xRightOffset, 0f);
            img.rectTransform.sizeDelta = new Vector2(width, 42f);
            img.raycastTarget = true;

            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.SpriteSwap;
            btn.spriteState = new SpriteState
            {
                highlightedSprite = isPrimary ? AeroUiSprites.PlayPillHover : AeroUiSprites.PillHover,
                selectedSprite = isPrimary ? AeroUiSprites.PlayPillHover : AeroUiSprites.PillHover,
                pressedSprite = isPrimary ? AeroUiSprites.PlayPillActive : AeroUiSprites.PillIdle
            };

            labelOut = CreateTxt("Label", img.transform, label, isPrimary ? _fontSemiBold : _fontRegular, 15, WarmPlaster, TextAnchor.MiddleCenter);
            StretchFull(labelOut.rectTransform);
            return btn;
        }

        private static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private Image CreateImg(string name, Transform parent, Sprite sprite, bool sliced)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            img.raycastTarget = false;
            return img;
        }

        private Text CreateTxt(string name, Transform parent, string chars, Font font, int size, Color col, TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.text = chars;
            t.color = col;
            t.alignment = align;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;

            var sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0.03f, 0.04f, 0.05f, 0.65f);
            sh.effectDistance = new Vector2(1f, -1.5f);
            return t;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void SetAnchorTopCenter(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }

        private static Color Hex(string hex, float a = 1f)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color c)) { c.a = a; return c; }
            return new Color(1f, 0f, 1f, a);
        }
    }
}
